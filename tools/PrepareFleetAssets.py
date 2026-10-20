"""CPU-only preparation of the owner's TRELLIS.2 exports on PC 122.

Run with the existing Comfy Python (numpy/Pillow). No GPU/model service is used.
Only derived resources are written; originals stay in their export folders.
"""
from pathlib import Path
import argparse, base64, ctypes, ctypes.util, hashlib, io, json, math, struct
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path('/home/user/ai/trellis2/exports')
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--ship', choices=['Striker', 'BroodTalon'])
parser.add_argument('--source', type=Path, help='Replacement Roblox GLB for --ship')
parser.add_argument('--output', type=Path, default=ROOT / 'RobloxFleetBundle')
args = parser.parse_args()
if args.source and not args.ship:
    parser.error('--source requires --ship')
OUT = args.output
OUT.mkdir(parents=True, exist_ok=True)
zstd = ctypes.CDLL(ctypes.util.find_library('zstd'))
zstd.ZSTD_compressBound.argtypes = [ctypes.c_size_t]
zstd.ZSTD_compressBound.restype = ctypes.c_size_t
zstd.ZSTD_compress.argtypes = [ctypes.c_void_p,ctypes.c_size_t,ctypes.c_void_p,ctypes.c_size_t,ctypes.c_int]
zstd.ZSTD_compress.restype = ctypes.c_size_t
zstd.ZSTD_isError.argtypes = [ctypes.c_size_t]
zstd.ZSTD_isError.restype = ctypes.c_uint
def compress(data):
    dest = ctypes.create_string_buffer(zstd.ZSTD_compressBound(len(data)))
    size = zstd.ZSTD_compress(dest,len(dest),data,len(data),9)
    assert not zstd.ZSTD_isError(size)
    return dest.raw[:size]

def pack(folder,key,data):
    target=folder / key
    target.mkdir(exist_ok=True)
    encoded=base64.b64encode(compress(data)).decode('ascii')
    for i,at in enumerate(range(0,len(encoded),180000),1):
        (target / f'Chunk{i:03d}.luau').write_text('--!strict\n-- Generated from owner-supplied TRELLIS.2 export.\nreturn [====['+encoded[at:at+180000]+']====]\n')
    return len(encoded)

def render(folder,pos,norm,uv,faces,atlas,direction,name):
    direction=np.array(direction,dtype=float); direction/=np.linalg.norm(direction)
    right=np.cross([0,1,0],direction)
    if np.linalg.norm(right)<.01: right=np.array([1,0,0],dtype=float)
    right/=np.linalg.norm(right); up=np.cross(direction,right)
    coords=np.column_stack([pos@right, pos@up])
    scale=min(680/np.ptp(coords[:,0]),420/np.ptp(coords[:,1]))
    coords=coords*scale*np.array([1,-1])+[360,250]
    centers=pos[faces].mean(axis=1); order=np.argsort(centers@direction)
    texture=np.asarray(atlas.convert('RGB')); h,w=texture.shape[:2]
    pixels=(uv[faces].mean(axis=1)*[w-1,h-1]).astype(int)
    pixels[:,0]=np.clip(pixels[:,0],0,w-1);pixels[:,1]=np.clip(pixels[:,1],0,h-1)
    colors=texture[pixels[:,1],pixels[:,0]].astype(float)
    lighting=np.array([-.5,1,-.6]);lighting/=np.linalg.norm(lighting)
    shade=.45+.55*np.maximum(0,norm[faces].mean(axis=1)@lighting)
    colors=(colors*shade[:,None]).clip(0,255).astype('uint8')
    im=Image.new('RGB',(720,500),(22,30,40)); draw=ImageDraw.Draw(im)
    for index in order:
        draw.polygon([tuple(v) for v in coords[faces[index]]],fill=tuple(colors[index]))
    draw.text((12,12),folder.name+' / '+name,fill=(220,230,240))
    im.save(folder/(name+'.png'))

for ship, directory, stem in [('Striker','Striker','Striker'),('BroodTalon','Brood_Talon','Brood_Talon')]:
    if args.ship and ship != args.ship:
        continue
    path=args.source if args.source else ROOT/directory/(stem+'_TRELLIS2_Roblox.glb')
    raw=path.read_bytes()
    assert raw[:4]==b'glTF' and struct.unpack_from('<I',raw,4)[0]==2
    json_size=struct.unpack_from('<I',raw,12)[0]
    doc=json.loads(raw[20:20+json_size]); binary=raw[28+json_size:]
    def accessor(index):
        a=doc['accessors'][index];v=doc['bufferViews'][a['bufferView']]
        assert 'sparse' not in a
        channels={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
        dtype={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']]
        start=v.get('byteOffset',0)+a.get('byteOffset',0)
        stride=v.get('byteStride',np.dtype(dtype).itemsize*channels)
        return np.ndarray((a['count'],channels),dtype=dtype,buffer=binary,offset=start,strides=(stride,np.dtype(dtype).itemsize)).copy()
    assert len(doc['nodes'])==1 and len(doc['meshes'])==1
    assert not any(k in doc['nodes'][0] for k in ('translation','rotation','scale','matrix','skin'))
    primitives=doc['meshes'][0]['primitives'];assert len(primitives)==1
    primitive=primitives[0];assert primitive.get('mode',4)==4
    attr=primitive['attributes'];pos=accessor(attr['POSITION']);norm=accessor(attr['NORMAL']);uv=accessor(attr['TEXCOORD_0'])
    faces=accessor(primitive['indices']).reshape(-1,3)
    assert len(pos)<65536 and len(faces)<20000
    low=pos.min(axis=0);high=pos.max(axis=0);center=(low+high)/2
    # Normalize an original static template to a 5.5-stud horizontal span.
    # ShipService later fits its complete bounding box into the unchanged hull.
    scale=5.5/max((high-low)[0],(high-low)[2]);pos=(pos-center)*scale
    norm/=np.maximum(np.linalg.norm(norm,axis=1,keepdims=True),1e-8)
    material=doc['materials'][primitive.get('material',0)]
    tex=doc['textures'][material['pbrMetallicRoughness']['baseColorTexture']['index']]
    image=doc['images'][tex['source']];view=doc['bufferViews'][image['bufferView']]
    offset=view.get('byteOffset',0);blob=binary[offset:offset+view['byteLength']]
    source_atlas=Image.open(io.BytesIO(blob)).convert('RGBA')
    atlas=source_atlas.resize((512,512),Image.Resampling.LANCZOS)
    folder=OUT/ship;folder.mkdir(exist_ok=True)
    packed_vertices=np.column_stack((pos,norm,uv)).astype('<f4')
    data={'vertexCount':len(pos),'faceCount':len(faces),'size':(pos.max(axis=0)-pos.min(axis=0)).tolist(),
          'vertices':base64.b64encode(packed_vertices.tobytes()).decode(),
          'indices':base64.b64encode(faces.astype('<u2').tobytes()).decode()}
    geometry_size=pack(folder,'Geometry',json.dumps(data,separators=(',',':')).encode())
    image_size=pack(folder,'Albedo',atlas.tobytes())
    atlas.save(folder/'albedo.png')
    manifest={'id':ship,'source':str(path),'sourceSha256':hashlib.sha256(raw).hexdigest(),
              'sourceBytes':len(raw),'vertices':len(pos),'triangles':len(faces),'templateSize':data['size'],
              'sourceCenter':center.tolist(),'sourceScale':float(scale),'sourceAtlasSize':list(source_atlas.size),
              'runtimeAtlasSize':[512,512],'packedCharacters':{'Geometry':geometry_size,'Albedo':image_size},
              'modifications':'All triangles, UVs and vertex normals retained; centered and uniformly scaled; albedo resized to 512. Normal and ORM maps retained in the original GLB, not applied by this local static-content pipeline.'}
    (folder/'manifest.json').write_text(json.dumps(manifest,indent=2))
    for direction,name in [((-1,.65,-1),'hero'),((0,.3,-1),'front-minus-z'),((0,.3,1),'rear-plus-z'),((0,1,.001),'top')]:
        render(folder,pos,norm,uv,faces,atlas,direction,name)
    print(json.dumps(manifest))
