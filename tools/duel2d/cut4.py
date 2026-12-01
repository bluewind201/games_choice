"""cut4.py sheet.png outprefix name1 name2 ... -> one PNG per figure when figures in a row touch each other:
cuts at the emptiest columns between them (N names = N-1 cuts). '-' skips a figure."""
import sys
from PIL import Image
import numpy as np
src,out,*names=sys.argv[1:]; N=len(names)
im=np.array(Image.open(src).convert('RGB')).astype(int); r,g,b=im[...,0],im[...,1],im[...,2]
bg=(g>150)&(g-r>60)&(g-b>60)&(r<140)&(b<140); fg=~bg; H,W=fg.shape
col=np.convolve(fg.sum(0),np.ones(9)/9,'same'); xs=np.where(fg.sum(0)>0)[0]; x0,x1=xs[0],xs[-1]; gap=(x1-x0)/N*.45; cuts=[]
order=np.argsort(col[x0:x1])+x0
for x in order:
    if x-x0<gap or x1-x<gap or any(abs(x-c)<gap for c in cuts): continue
    cuts.append(int(x))
    if len(cuts)==N-1: break
cuts=sorted(cuts); edges=[0]+cuts+[W]
near=np.zeros_like(bg)
for dy in range(-2,3):
    for dx in range(-2,3): near|=np.roll(np.roll(bg,dy,0),dx,1)
rgb=im.copy(); mx=np.maximum(r,b); rgb[...,1]=np.where(fg&near&(g>mx),mx,g)
print('cuts',cuts,[int(col[c]) for c in cuts])
for i,nm in enumerate(names):
    if nm=='-': continue
    m=fg[:,edges[i]:edges[i+1]]; ys,xx=np.where(m); y0,y1,a,bb=ys.min(),ys.max()+1,xx.min(),xx.max()+1
    o=np.dstack([rgb[y0:y1,edges[i]+a:edges[i]+bb].astype(np.uint8),np.where(m[y0:y1,a:bb],255,0).astype(np.uint8)]); Image.fromarray(o,'RGBA').save(f'{out}{nm}.png'); print(nm,o.shape[1],o.shape[0])
