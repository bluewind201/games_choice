"""cut2.py sheet outprefix green|magenta N name1..nameN : like cut.py but forces N sprites by splitting the widest runs at their thinnest column"""
import sys
from PIL import Image
import numpy as np
src,out,key,N,*names=sys.argv[1:]; N=int(N)
im=np.array(Image.open(src).convert('RGB')).astype(int); r,g,b=im[...,0],im[...,1],im[...,2]
if key=='green': bgm=(g>150)&(g-r>60)&(g-b>60)&(r<140)&(b<140)
else: bgm=(r>170)&(b>170)&(r-g>80)&(b-g>80)
fg=~bgm; cs=fg.sum(0); cols=cs>3; runs=[];s=None
for x,c in enumerate(cols):
    if c and s is None: s=x
    if not c and s is not None:
        if x-s>40: runs.append((s,x))
        s=None
if s is not None: runs.append((s,len(cols)))
while len(runs)<N:
    i=max(range(len(runs)),key=lambda i:runs[i][1]-runs[i][0]); a,z=runs[i]; w=z-a
    lo,hi=a+int(w*.25),z-int(w*.25); m=lo+int(np.argmin(cs[lo:hi])); runs[i:i+1]=[(a,m),(m,z)]
near=np.zeros_like(bgm)
for dy in range(-2,3):
    for dx in range(-2,3): near|=np.roll(np.roll(bgm,dy,0),dx,1)
rgb=im.copy(); edge=fg&near
if key=='green': rgb[...,1]=np.where(edge&(g>np.maximum(r,b)),np.maximum(r,b),g)
else:
    m=edge&(np.minimum(r,b)>g+30); rgb[...,0]=np.where(m,g+20,r); rgb[...,2]=np.where(m,g+20,b)
rgba=np.dstack([np.clip(rgb,0,255).astype(np.uint8),np.where(bgm,0,255).astype(np.uint8)])
rows=np.where(rgba[...,3].sum(1)>0)[0]; y0,y1=max(0,rows[0]-4),rows[-1]+4
print(runs)
for (x0,x1),n in zip(runs,names):
    o=Image.fromarray(rgba[y0:y1,max(0,x0-2):x1+2],'RGBA'); o.save(f'{out}_{n}.png'); print(n,o.size)
