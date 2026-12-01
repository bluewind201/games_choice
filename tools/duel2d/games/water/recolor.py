import numpy as np,sys
from PIL import Image
import colorsys
src={'lady':('dodge/hk_lady.png',(250,345),.22),'run':('dodge/hk_run.png',(338,14),.5),'gramps':('dodge/hk_gramps.png',(55,115),.15)}
tgt={'r':(356,.8,None),'y':(44,.9,.92),'g':(150,.75,None)}
def rgb2hsv(a):
    r,g,b=[a[...,i]/255. for i in range(3)];mx=np.max([r,g,b],0);mn=np.min([r,g,b],0);d=mx-mn+1e-9
    h=np.where(mx==r,((g-b)/d)%6,np.where(mx==g,(b-r)/d+2,(r-g)/d+4))*60;s=np.where(mx>0,(mx-mn)/(mx+1e-9),0);return h,s,mx
def hsv2rgb(h,s,v):
    c=v*s;x=c*(1-np.abs((h/60)%2-1));m=v-c;z=np.zeros_like(h);i=(h//60).astype(int)%6
    r=np.choose(i,[c,x,z,z,x,c]);g=np.choose(i,[x,c,c,x,z,z]);b=np.choose(i,[z,z,x,c,c,x]);return np.stack([(r+m),(g+m),(b+m)],-1)*255
for nm,(f,(h0,h1),smin) in src.items():
    im=np.array(Image.open(f).convert('RGBA')).astype(float);h,s,v=rgb2hsv(im)
    inr=(h>=h0)&(h<=h1) if h0<h1 else (h>=h0)|(h<=h1)
    H=im.shape[0];yy=np.arange(H)[:,None]*np.ones(im.shape[1])[None,:]/H
    mask=inr&(s>smin)&(im[...,3]>0)&(v>.12)
    if nm=='run':mask&=yy>.34
    if nm=='lady':mask&=(yy<.6)|((yy<.655)&(v>.36))
    for k,(th,ts,tv) in tgt.items():
        nh=np.where(mask,th,h);ns=np.where(mask,np.clip(ts*(0.6+0.4*s/ (s.max()+1e-9)),0,1),s)
        nv=v.copy()
        if tv: nv=np.where(mask,np.clip(v*0.35+tv*0.75,0,1),v)
        else: nv=np.where(mask,np.clip(v*1.05+.05,0,1),v)
        out=im.copy();out[...,:3]=hsv2rgb(nh,ns,nv);Image.fromarray(out.clip(0,255).astype('uint8')).save(f'water/h_{nm}_{k}.png')
print('ok')
