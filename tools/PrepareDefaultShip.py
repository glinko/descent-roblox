"""Read the supplied GLB and retain its full geometry and albedo UV atlas.

Use bundled Python with numpy/Pillow, then PackDefaultShip.cjs with Node >=24.
No downloaded executable content runs. Original GLB and atlas are preserved.
"""
from pathlib import Path
import base64, hashlib, io, json, shutil, struct, sys
import numpy as np
from PIL import Image

root = Path(__file__).resolve().parents[1]
source = Path(sys.argv[1])
raw = source.read_bytes()
assert raw[:4] == b'glTF' and struct.unpack_from('<I', raw, 4)[0] == 2
length = struct.unpack_from('<I', raw, 12)[0]
doc = json.loads(raw[20:20+length]); binary = raw[28+length:]
meta = doc['asset']['extras']
assert 'Darren' in meta['author'] and 'CC-BY-4.0' in meta['license']
output = root / 'assets/ship'; output.mkdir(parents=True, exist_ok=True)
if source.resolve() != (output/'spaceship.glb').resolve():
    shutil.copyfile(source, output/'spaceship.glb')

def accessor(index):
    a=doc['accessors'][index]; view=doc['bufferViews'][a['bufferView']]
    assert 'sparse' not in a
    dimensions={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
    dtype={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']]
    start=view.get('byteOffset',0)+a.get('byteOffset',0)
    stride=view.get('byteStride',np.dtype(dtype).itemsize*dimensions)
    return np.ndarray((a['count'],dimensions),dtype=dtype,buffer=binary,offset=start,strides=(stride,np.dtype(dtype).itemsize)).copy()

vertices=[]; normals=[]; uvs=[]; faces=[]; groups=[]
def visit(index,parent,label=''):
    node=doc['nodes'][index]
    assert 'matrix' in node or not any(k in node for k in ('translation','rotation','scale')), 'Unexpected TRS'
    local=np.array(node.get('matrix',np.eye(4).flatten().tolist())).reshape(4,4).T
    world=parent@local
    label=node.get('name',label) if 'mesh' not in node else label
    if 'mesh' in node:
        for primitive in doc['meshes'][node['mesh']]['primitives']:
            assert primitive.get('mode',4)==4 and primitive['material']==0
            attr=primitive['attributes']
            pos=accessor(attr['POSITION'])@world[:3,:3].T+world[:3,3]
            norm=accessor(attr['NORMAL'])@np.linalg.inv(world[:3,:3])
            norm/=np.maximum(np.linalg.norm(norm,axis=1,keepdims=True),1e-10)
            start=sum(len(v) for v in vertices)
            vertices.append(pos);normals.append(norm);uvs.append(accessor(attr['TEXCOORD_0']))
            faces.append(accessor(primitive['indices']).reshape(-1,3)+start)
            groups.append({'name':label,'center':pos.mean(axis=0).tolist(), 'min':pos.min(axis=0).tolist(), 'max':pos.max(axis=0).tolist()})
    for child in node.get('children',[]):visit(child,world,label)
for index in doc['scenes'][doc.get('scene',0)]['nodes']:visit(index,np.eye(4))
positions=np.vstack(vertices);normal=np.vstack(normals);uv=np.vstack(uvs);indices=np.vstack(faces)
low=positions.min(axis=0);high=positions.max(axis=0);center=(low+high)/2
positions-=center
# Preserve UVs and full vertex normals, concatenate all 29 static components.
values=np.column_stack((positions,normal,uv)).astype('<f4')
payload={'name':'DefaultSpaceship','vertexCount':len(values),'faceCount':len(indices),
         'size':(high-low).tolist(),'vertices':base64.b64encode(values.tobytes()).decode(),
         'indices':base64.b64encode(indices.astype('<u2').tobytes()).decode()}
assert len(values)<65536
(output/'geometry.json').write_text(json.dumps(payload,separators=(',',':')),encoding='utf8')
material=doc['materials'][0]
image=doc['images'][doc['textures'][material['pbrMetallicRoughness']['baseColorTexture']['index']]['source']]
view=doc['bufferViews'][image['bufferView']];at=view.get('byteOffset',0)
image_bytes=binary[at:at+view['byteLength']]
(output/'albedo-source.png').write_bytes(image_bytes)
with Image.open(io.BytesIO(image_bytes)) as atlas:
    pixels=atlas.convert('RGBA').resize((512,512),Image.Resampling.LANCZOS)
    (output/'albedo.rgba').write_bytes(pixels.tobytes())
    atlas_size=list(atlas.size)
manifest={'model':meta,'sourceSha256':hashlib.sha256(raw).hexdigest(),'triangles':len(indices),'vertices':len(values),
          'sourceBounds':(high-low).tolist(),'sourceCenter':center.tolist(),'groups':groups,
          'atlasOriginalSize':atlas_size,'atlasRuntimeSize':[512,512],
          'modifications':'Node transforms applied; recentered and scaled inside the existing flight hull; 29 components merged into one mesh, all triangles and UVs retained; albedo resampled to 512 pixels; PBR/emissive maps omitted.'}
(output/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
(output/'ATTRIBUTION.txt').write_text(meta['title']+' by '+meta['author']+'\n'+meta['source']+'\nCC BY 4.0: https://creativecommons.org/licenses/by/4.0/\n'+manifest['modifications']+'\n',encoding='utf8')
print(json.dumps({k:v for k,v in manifest.items() if k!='groups'},indent=2))
print(json.dumps([g for g in groups if g['name'] in ('CockPit_low','MainJet_low','JetRight_low','Base_low')],indent=2))
