import sys,json
from PIL import Image
import numpy as np
def key(im):
    a=np.asarray(im.convert('RGB')).astype(np.int32); r,g,b=a[...,0],a[...,1],a[...,2]
    k=g-np.maximum(r,b); al=np.clip(1-(k-50)/50,0,1)
    g2=np.where(k>0,np.minimum(g,np.maximum(r,b)+6),g)
    al=np.where(al>0.5,255,0)
    return np.dstack([r,g2,b,al]).astype(np.uint8)
def segs(mask,mingap=6,minw=8):
    cols=mask.any(axis=0); out=[]; s=None; gap=0
    for x,c in enumerate(cols):
        if c:
            if s is None: s=x
            e=x; gap=0
        elif s is not None:
            gap+=1
            if gap>mingap: out.append((s,e+1)); s=None
    if s is not None: out.append((s,e+1))
    return [o for o in out if o[1]-o[0]>=minw]
def cut(src,dst,expect):
    A=key(Image.open(src)); m=A[...,3]>0
    ss=segs(m); print(src,len(ss),'segs',[b-a for a,b in ss])
    fr=[]
    for a,b in ss:
        sub=A[:,a:b]; rows=np.where(sub[...,3].any(axis=1))[0]
        fr.append(Image.fromarray(sub[rows[0]:rows[-1]+1],'RGBA'))
    return fr
def strip(fr,dst):
    W=max(f.width for f in fr)+4; H=max(f.height for f in fr)+4
    out=Image.new('RGBA',(W*len(fr),H))
    for i,f in enumerate(fr): out.paste(f,(i*W+(W-f.width)//2,H-2-f.height))
    out.save(dst); return {'n':len(fr),'w':W,'h':H}
F='../flow4/'
meta={}
w=cut(F+'skw0.webp',0,6); meta['walk']=strip(w,'kim_walk.png')
p=cut(F+'skp0.webp',0,6); meta['pose']=strip(p,'kim_pose.png')
g=cut(F+'sgr0.webp',0,7); meta['gran']=strip(g[:4],'gran.png'); meta['item']=strip(g[4:],'item.png')
json.dump(meta,open('sprites.json','w')); print(meta)
