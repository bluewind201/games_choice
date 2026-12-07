# bagmask.py body.glb out.txt  -- triangle numbers (glTF index order) of the baked-in backpack
import sys, json, struct, io, numpy as np
from PIL import Image
b=open(sys.argv[1],'rb').read()
jl=struct.unpack_from('<I',b,12)[0]; J=json.loads(b[20:20+jl]); bo=20+jl; bl=struct.unpack_from('<I',b,bo)[0]; BIN=b[bo+8:bo+8+bl]
def acc(i):
    a=J['accessors'][i]; v=J['bufferViews'][a['bufferView']]; off=v.get('byteOffset',0)+a.get('byteOffset',0)
    dt={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']]; n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
    st=v.get('byteStride',0); isz=np.dtype(dt).itemsize*n
    if st and st!=isz:
        raw=np.frombuffer(BIN,np.uint8,count=st*a['count'],offset=off).reshape(a['count'],st)[:,:isz].copy()
        return np.frombuffer(raw.tobytes(),dt).reshape(a['count'],n)
    return np.frombuffer(BIN,dt,count=a['count']*n,offset=off).reshape(a['count'],n)
prims=J['meshes'][0]['primitives']; print('prims',len(prims))
p=prims[0]; P=acc(p['attributes']['POSITION']); UV=acc(p['attributes']['TEXCOORD_0']); I=acc(p['indices']).reshape(-1,3)
P=P/(P[:,1].max()-P[:,1].min())*1.45; P[:,1]-=P[:,1].min()
mat=J['materials'][p['material']]; ti=mat['pbrMetallicRoughness']['baseColorTexture']['index']; im=J['images'][J['textures'][ti]['source']]
v=J['bufferViews'][im['bufferView']]; tex=np.asarray(Image.open(io.BytesIO(BIN[v.get('byteOffset',0):v.get('byteOffset',0)+v['byteLength']])).convert('RGB')); th,tw=tex.shape[:2]
c=P[I].mean(1); uv=UV[I].mean(1)
col=tex[np.clip((uv[:,1]%1*th).astype(int),0,th-1),np.clip((uv[:,0]%1*tw).astype(int),0,tw-1)].astype(int); lum=col.mean(1)
zmin=P[:,2].min(); print('z range',P[:,2].min(),P[:,2].max(),'tris',len(I))
sel=(c[:,2]<-0.09)&(c[:,1]>0.55)&(c[:,1]<0.9)&(np.abs(c[:,0])<0.3)&(lum<70)
print('sel',sel.sum())
np.savetxt(sys.argv[2],np.nonzero(sel)[0],fmt='%d')
# check render: back view, selected red
from PIL import ImageDraw
S=600; img=Image.new('RGB',(S*2,S),(235,230,220)); d=ImageDraw.Draw(img)
for view in (0,1):
  key=c[:,0] if view==0 else -c[:,2]
  for i in np.argsort(key):
    pts=[((S/2+(P[j,2] if view==0 else P[j,0])*500)+view*S, S-40-P[j,1]*380) for j in I[i]]
    (None if sel[i] else d.polygon(pts, fill=tuple(col[i])))
img.save('/tmp/bagmask.png')
# vertices of the bag pressed flat onto the back: index, raw z, raw target z (glTF units)
raw=acc(p['attributes']['POSITION']); sc=1.45/(raw[:,1].max()-raw[:,1].min())
vs=np.unique(I[sel].ravel()); vs=vs[P[vs,2]<-0.09]
tz=-0.09+(P[vs,2]+0.09)*0.12
with open(sys.argv[3],'w') as f:
    f.write('# hero_female_body: backpack vertices pressed onto the back (vertex index, glTF z, target z) - bagmask.py 2026-12-07\n')
    for v_,t in zip(vs,tz): f.write(f'{v_} {raw[v_,2]:.6f} {t/sc:.6f}\n')
print('verts',len(vs),'scale',sc)
P2=P.copy(); P2[vs,2]=tz
S=600; img=Image.new('RGB',(S*2,S),(235,230,220)); d=ImageDraw.Draw(img); c2=P2[I].mean(1)
for view in (0,1):
  key=c2[:,0] if view==0 else -c2[:,2]
  for i in np.argsort(key):
    pts=[((S/2+(P2[j,2] if view==0 else P2[j,0])*500)+view*S, S-40-P2[j,1]*380) for j in I[i]]
    d.polygon(pts, fill=tuple(col[i]))
img.save('/tmp/bagflat.png')
