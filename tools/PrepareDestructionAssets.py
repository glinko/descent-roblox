"""CPU-only packing of the owner's Blender release for the local Studio pipeline."""
from pathlib import Path
import base64, ctypes, ctypes.util, hashlib, json, struct
import numpy as np
from PIL import Image

ROOT = Path('/home/user/ai/trellis2/exports/Descent_Destruction_Blender')
OUT = Path('/home/user/ai/trellis2/exports/RobloxDestructionBundle')
OUT.mkdir(exist_ok=True)
lib = ctypes.CDLL(ctypes.util.find_library('zstd'))
lib.ZSTD_compressBound.argtypes=[ctypes.c_size_t];lib.ZSTD_compressBound.restype=ctypes.c_size_t
lib.ZSTD_compress.argtypes=[ctypes.c_void_p,ctypes.c_size_t,ctypes.c_void_p,ctypes.c_size_t,ctypes.c_int];lib.ZSTD_compress.restype=ctypes.c_size_t
lib.ZSTD_isError.argtypes=[ctypes.c_size_t];lib.ZSTD_isError.restype=ctypes.c_uint
index=[]
def pack(path, data):
    path.mkdir(parents=True,exist_ok=True)
    for old in path.glob('Chunk*.luau'):
        assert old.resolve().is_relative_to(OUT.resolve())
        assert old.read_text().startswith('--!strict\n-- Generated owner-supplied Blender release data.\n')
        old.unlink()
    target=ctypes.create_string_buffer(lib.ZSTD_compressBound(len(data)))
    size=lib.ZSTD_compress(target,len(target),data,len(data),9);assert not lib.ZSTD_isError(size)
    encoded=base64.b64encode(target.raw[:size]).decode()
    for i,at in enumerate(range(0,len(encoded),180000),1):
        p=path/f'Chunk{i:03d}.luau';p.write_text('--!strict\n-- Generated owner-supplied Blender release data.\nreturn [====['+encoded[at:at+180000]+']====]\n')
        index.append({'path':str(p.relative_to(OUT)), 'bytes':p.stat().st_size,'sha256':hashlib.sha256(p.read_bytes()).hexdigest()})
class GLB:
    def __init__(self,path):
        self.raw=path.read_bytes();assert self.raw[:4]==b'glTF'
        n=struct.unpack_from('<I',self.raw,12)[0];self.doc=json.loads(self.raw[20:20+n]);self.binary=self.raw[28+n:]
    def accessor(self,index):
        a=self.doc['accessors'][index];v=self.doc['bufferViews'][a['bufferView']]
        c={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']];dtype={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']]
        return np.ndarray((a['count'],c),dtype=dtype,buffer=self.binary,offset=v.get('byteOffset',0)+a.get('byteOffset',0),strides=(v.get('byteStride',np.dtype(dtype).itemsize*c),np.dtype(dtype).itemsize)).copy()
    def mesh(self,node=0):
        n=self.doc['nodes'][node];assert not any(k in n for k in ('scale','rotation','matrix','skin'))
        ps=self.doc['meshes'][n['mesh']]['primitives'];assert len(ps)==1
        p=ps[0];a=p['attributes'];pos=self.accessor(a['POSITION']);faces=self.accessor(p['indices']).reshape(-1,3)
        assert len(pos)<65536 and len(faces)<20000
        if 'NORMAL' in a:norm=self.accessor(a['NORMAL'])
        else:
            norm=np.zeros_like(pos);normal=np.cross(pos[faces[:,1]]-pos[faces[:,0]],pos[faces[:,2]]-pos[faces[:,0]])
            for k in range(3):np.add.at(norm,faces[:,k],normal)
        norm/=np.maximum(np.linalg.norm(norm,axis=1,keepdims=True),1e-8)
        uv=self.accessor(a['TEXCOORD_0']) if 'TEXCOORD_0' in a else np.zeros((len(pos),2))
        return pos,norm,uv,faces,np.array(n.get('translation',[0,0,0]))
def geometry(path,mesh,scale,origin):
    pos,norm,uv,faces,node_offset=mesh
    middle=(pos.min(axis=0)+pos.max(axis=0))/2
    offset=(middle+node_offset-origin)*scale
    pos=(pos-middle)*scale
    data={'vertexCount':len(pos),'faceCount':len(faces),'size':np.ptp(pos,axis=0).tolist(),'offset':offset.tolist(),
          'vertices':base64.b64encode(np.column_stack((pos,norm,uv)).astype('<f4').tobytes()).decode(),
          'indices':base64.b64encode(faces.astype('<u2').tobytes()).decode()}
    pack(path/'Geometry',json.dumps(data,separators=(',',':')).encode())
    return {k:data[k] for k in ['vertexCount','faceCount','size','offset']}
manifest={'ships':{},'effects':{},'revision':'BlenderDestruction.20261014'}
for ident in ['Striker','BroodTalon','TideborneHunter','VenomCrest','AetherSphere']:
    folder=ROOT/ident;m=json.loads((folder/'manifest.json').read_text());intact=GLB(folder/(ident+'_Intact_REFERENCE.glb'))
    mesh=intact.mesh();pos=mesh[0];center=(pos.min(axis=0)+pos.max(axis=0))/2;scale=float(5.5/max(np.ptp(pos,axis=0)[[0,2]]))
    meta=geometry(OUT/'Intact'/ident,mesh,scale,center)
    albedo=Image.open(folder/'textures/Color.png').convert('RGBA').resize((512,512),Image.Resampling.LANCZOS)
    pack(OUT/'Intact'/ident/'Albedo',albedo.tobytes())
    meta.update({'id':ident,'style':m['effectStyle'],'sourceSha256':hashlib.sha256(intact.raw).hexdigest(),'source':str(folder/(ident+'_Intact_REFERENCE.glb')),'sourceScale':float(scale),'sourceCenter':center.tolist(),'fragments':[]})
    proxy=GLB(folder/(ident+'_CollisionProxies.glb'));nodes={n['name']:i for i,n in enumerate(proxy.doc['nodes'])}
    for f in m['fragments']:
        item=GLB(folder/f['file']);data=list(item.mesh());data[4]=np.array(f['offsetSource'])
        g=geometry(OUT/'Wreckage'/ident/f['name'],data,scale,center)
        g.update({k:f[k]for k in ['name','massFraction','physicsRecommended','collapseInsteadOfScatter']})
        if f['physicsRecommended']:g['collision']=geometry(OUT/'Collision'/ident/f['name'],proxy.mesh(nodes[f['collisionMesh']]),scale,center)
        meta['fragments'].append(g)
    offset=(np.array(m['vfxCoreOffsetSource'])-center)*scale;meta['coreOffset']=offset.tolist()
    if m.get('optionalEnergyCoreFX'):meta['coreRadius']=m['optionalEnergyCoreFX']['radiusSource']*scale
    manifest['ships'][ident]=meta
    print(ident,meta['faceCount'],'triangles /',len(meta['fragments']),'fragments',flush=True)
for effect in json.loads((ROOT/'VFX/EffectCatalog.json').read_text()):
    image=Image.open(ROOT/'VFX'/effect['atlas']).convert('RGBA')
    assert image.size==(1024,1024), 'Studio flipbooks require 1024 square atlases'
    pack(OUT/'VFX'/effect['id']/'Albedo',image.tobytes())
    manifest['effects'][effect['id']]={'duration':effect['durationSeconds'],'size':1024,'frames':16,'source':str(ROOT/'VFX'/effect['atlas'])}
data=json.dumps(manifest,separators=(',',':'));p=OUT/'Manifest.luau';p.write_text('--!strict\nreturn [====['+data+']====]\n');index.append({'path':'Manifest.luau','bytes':p.stat().st_size,'sha256':hashlib.sha256(p.read_bytes()).hexdigest()})
(OUT/'manifest.json').write_text(json.dumps(manifest,indent=2));(OUT/'payload-index.json').write_text(json.dumps(index,indent=2))
print('Packed',len(index),'modules,',sum(x['bytes']for x in index),'bytes',flush=True)
