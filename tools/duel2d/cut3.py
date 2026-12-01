"""cut3.py sheet.png outprefix name1 name2 ...  -> transparent PNGs, one per figure on a green chroma sheet.
Figures are found as connected blobs (so they may overlap in x); small loose bits join the nearest figure. Names go left to right; '-' skips one."""
import sys
from PIL import Image
import numpy as np
src,out,*names=sys.argv[1:]
im=np.array(Image.open(src).convert('RGB')).astype(int); r,g,b=im[...,0],im[...,1],im[...,2]
bg=(g>150)&(g-r>60)&(g-b>60)&(r<140)&(b<140); fg=~bg; H,W=fg.shape
def dil(m,k=1):
    o=m.copy()
    for _ in range(k):
        p=np.pad(o,1); o=p[1:-1,1:-1]|p[:-2,1:-1]|p[2:,1:-1]|p[1:-1,:-2]|p[1:-1,2:]|p[:-2,:-2]|p[2:,2:]|p[:-2,2:]|p[2:,:-2]
    return o
S=4; sm=fg[:H//S*S,:W//S*S].reshape(H//S,S,W//S,S).any((1,3)); sm=dil(sm,1); lab=np.zeros(sm.shape,int); n=0
while True:
    free=sm&(lab==0)
    if not free.any(): break
    n+=1; y,x=np.argwhere(free)[0]; cur=np.zeros_like(sm); cur[y,x]=True
    while True:
        nx=dil(cur)&sm
        if (nx==cur).all(): break
        cur=nx
    lab[cur]=n
comps=[]
for i in range(1,n+1):
    ys,xs=np.where(lab==i); comps.append(dict(i=i,a=len(ys),x0=xs.min(),x1=xs.max(),y0=ys.min(),y1=ys.max(),cx=xs.mean(),cy=ys.mean()))
big=[c for c in comps if c['a']>=max(c2['a'] for c2 in comps)*.06]; small=[c for c in comps if c not in big]
for c in small:
    if c['a']<6: lab[lab==c['i']]=0; continue
    d=lambda q:max(q['x0']-c['x1'],c['x0']-q['x1'],0)+max(q['y0']-c['y1'],c['y0']-q['y1'],0)
    t=min(big,key=d); lab[lab==c['i']]=t['i']
big.sort(key=lambda c:c['cx']); full=np.kron(lab,np.ones((S,S),int)); full=np.pad(full,((0,H-full.shape[0]),(0,W-full.shape[1])))
near=dil(bg,2); rgb=im.copy(); mx=np.maximum(r,b); rgb[...,1]=np.where(fg&near&(g>mx),mx,g)
print(len(big),'figures')
for c,nm in zip(big,names):
    if nm=='-': continue
    m=fg&(full==c['i']); ys,xs=np.where(m); y0,y1,x0,x1=ys.min(),ys.max()+1,xs.min(),xs.max()+1
    o=np.dstack([rgb[y0:y1,x0:x1].astype(np.uint8),np.where(m[y0:y1,x0:x1],255,0).astype(np.uint8)]); Image.fromarray(o,'RGBA').save(f'{out}{nm}.png'); print(nm,o.shape[1],o.shape[0])
