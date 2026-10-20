"""Prepare a small author-sourced CC0 selection for Studio's glTF importer.

No executable content is extracted. The source archives remain intact. Quaternius
trim textures are sampled into vertex colours, keeping this Boot Camp art pass
free of large PBR maps. Geometry is not simplified or replaced with primitives.
"""
from pathlib import Path
import base64
import io
import json
import struct
import zipfile
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'assets/import'
OUT.mkdir(parents=True, exist_ok=True)
report = []

def prepare(name, data, reader, author, source):
    buffers = [reader(b['uri']) for b in data['buffers']]
    def accessor(index):
        a = data['accessors'][index]; v = data['bufferViews'][a['bufferView']]
        width = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
        fmt = {5126:'f',5125:'I',5123:'H',5121:'B'}[a['componentType']]
        stride = v.get('byteStride', struct.calcsize(fmt) * width)
        start = v.get('byteOffset', 0) + a.get('byteOffset', 0)
        return [struct.unpack_from('<'+fmt*width, buffers[v['buffer']], start+i*stride) for i in range(a['count'])]
    triangles = 0
    for mesh in data['meshes']:
        for primitive in mesh['primitives']:
            assert primitive.get('mode',4)==4, 'Triangle meshes required'
            indices = data['accessors'][primitive['indices']]['count']
            triangles += indices // 3
            mat = data.get('materials',[])[primitive.get('material',0)]
            pbr = mat.get('pbrMetallicRoughness',{})
            base = pbr.get('baseColorFactor',[1,1,1,1])
            attrs = primitive['attributes']; count = data['accessors'][attrs['POSITION']]['count']
            colors = [base] * count
            if 'baseColorTexture' in pbr:
                img = data['images'][data['textures'][pbr['baseColorTexture']['index']]['source']]
                image = Image.open(io.BytesIO(reader(img['uri']))).convert('RGB')
                colors=[]
                for u,v in accessor(attrs['TEXCOORD_0']):
                    rgb=image.getpixel((int((u%1)*(image.width-1)),int((v%1)*(image.height-1))))
                    colors.append([*(channel/255 for channel in rgb),1])
            raw = b''.join(struct.pack('<4f', *color) for color in colors)
            bi=len(buffers); buffers.append(raw)
            vi=len(data['bufferViews']); data['bufferViews'].append({'buffer':bi,'byteLength':len(raw)})
            ai=len(data['accessors']); data['accessors'].append({'bufferView':vi,'componentType':5126,'count':count,'type':'VEC4'})
            attrs['COLOR_0']=ai
            primitive['material']=0
    data['materials']=[{'name':'VertexPalette','pbrMetallicRoughness':{'baseColorFactor':[1,1,1,1],'metallicFactor':0,'roughnessFactor':0.8},'doubleSided':False}]
    for key in ('images','textures','samplers','animations','extensions','extensionsUsed','extensionsRequired'):
        data.pop(key,None)
    data['buffers']=[{'byteLength':len(b),'uri':'data:application/octet-stream;base64,'+base64.b64encode(b).decode()} for b in buffers]
    # Names survive the importer as template grouping nodes.
    scene=data['scenes'][data.get('scene',0)]
    parent={'name':name,'children':scene['nodes']}
    scene['nodes']=[len(data['nodes'])];data['nodes'].append(parent)
    vertices=[]; faces=[]
    def rotate(v, q):
        x,y,z,w=q; a,b,c=v
        return [(1-2*(y*y+z*z))*a+2*(x*y-z*w)*b+2*(x*z+y*w)*c,
                2*(x*y+z*w)*a+(1-2*(x*x+z*z))*b+2*(y*z-x*w)*c,
                2*(x*z-y*w)*a+2*(y*z+x*w)*b+(1-2*(x*x+y*y))*c]
    def visit(index, transforms):
        node=data['nodes'][index]
        assert 'matrix' not in node, 'Matrix transforms require explicit conversion'
        transforms=[node]+transforms
        if 'mesh' in node:
            for primitive in data['meshes'][node['mesh']]['primitives']:
                attrs=primitive['attributes']; positions=accessor(attrs['POSITION'])
                normals=accessor(attrs['NORMAL']) if 'NORMAL' in attrs else [(0,1,0)]*len(positions)
                colors=accessor(attrs['COLOR_0']); start=len(vertices)
                for position,normal,color in zip(positions,normals,colors):
                    for t in transforms:
                        scale=t.get('scale',[1,1,1]);q=t.get('rotation',[0,0,0,1]);offset=t.get('translation',[0,0,0])
                        position=[a+b for a,b in zip(rotate([a*b for a,b in zip(position,scale)],q),offset)]
                        normal=rotate([a/b for a,b in zip(normal,scale)],q)
                    vertices.append([*[round(v,6) for v in position],*[round(v,6) for v in normal],*[round(v,5) for v in color[:3]]])
                indices=[i[0] for i in accessor(primitive['indices'])]
                faces.extend([[start+i+1 for i in indices[j:j+3]] for j in range(0,len(indices),3)])
        for child in node.get('children',[]):visit(child,transforms)
    for index in scene['nodes']:visit(index,[])
    low=[min(v[i] for v in vertices) for i in range(3)];high=[max(v[i] for v in vertices) for i in range(3)]
    center=[(a+b)/2 for a,b in zip(low,high)];size=[b-a for a,b in zip(low,high)]
    for v in vertices:
        for i in range(3):v[i]=round(v[i]-center[i],6)
    (OUT/(name+'.mesh.json')).write_text(json.dumps({'name':name,'size':size,'vertices':vertices,'faces':faces},separators=(',',':')),encoding='utf8')
    target=OUT / (name+'.gltf')
    target.write_text(json.dumps(data,separators=(',',':')),encoding='utf8')
    report.append({'template':name,'author':author,'source':source,'license':'CC0-1.0','triangles':triangles,'meshPrimitives':sum(len(m['primitives']) for m in data['meshes']),'size':size,'file':str(target.relative_to(ROOT))})

def kenney(name, archive, entry, source):
    with zipfile.ZipFile(ROOT / 'assets/vendor' / archive) as z:
        b=z.read(entry); length=struct.unpack_from('<I',b,12)[0]
        data=json.loads(b[20:20+length]); binary=b[28+length:]
        data['buffers'][0]['uri']='embedded.bin'
        prepare(name,data,lambda uri:binary if uri=='embedded.bin' else z.read(str(Path(entry).parent / uri).replace('\\','/')),'Kenney',source)

kenney('PilotSpeeder','kenney_space-kit.zip','Models/GLTF format/craft_speederD.glb','https://kenney.nl/assets/space-kit')
kenney('ReactorGenerator','kenney_space-kit.zip','Models/GLTF format/machine_generatorLarge.glb','https://kenney.nl/assets/space-kit')
kenney('StationDisplay','kenney_space-station-kit.zip','Models/GLB format/display-wall.glb','https://kenney.nl/assets/space-station-kit')
with zipfile.ZipFile(Path.home() / 'Downloads/Modular SciFi MegaKit[Standard].zip') as z:
    prefix='Modular SciFi MegaKit[Standard]/'
    for name, entry in [('AstraPanel','Walls/WallAstra_Straight_Flat.gltf'),('Vent','Props/Prop_Vent_Small.gltf'),('CargoCrate','Props/Prop_Crate3.gltf')]:
        path=prefix+'glTF/'+entry
        data=json.loads(z.read(path))
        def read_quaternius(uri, path=path):
            local=str(Path(path).parent / uri).replace('\\','/')
            return z.read(local if local in z.namelist() else prefix+'Textures/'+uri)
        prepare(name,data,read_quaternius,'Quaternius','https://quaternius.com/packs/modularscifimegakit.html')
    (OUT / 'QUATERNIUS_LICENSE.txt').write_bytes(z.read(prefix+'License_Standard.txt'))
with zipfile.ZipFile(ROOT / 'assets/vendor/kenney_space-kit.zip') as z:
    (OUT / 'KENNEY_LICENSE.txt').write_bytes(z.read('License.txt'))
(OUT/'manifest.json').write_text(json.dumps(report,indent=2),encoding='utf8')
server_assets=ROOT/'src/server/Assets'
server_assets.mkdir(parents=True,exist_ok=True)
encoded=['--!strict\n-- Generated by tools/PrepareCC0Assets.py; edit licensed source data instead.\nreturn {\n']
for entry in report:
    mesh=(OUT/(entry['template']+'.mesh.json')).read_text(encoding='utf8')
    encoded.append('\t'+entry['template']+' = [====['+mesh+']====],\n')
encoded.append('}\n')
(server_assets/'CC0MeshData.luau').write_text(''.join(encoded),encoding='utf8')
print(json.dumps(report,indent=2))
