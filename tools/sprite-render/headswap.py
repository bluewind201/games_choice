from PIL import Image
import numpy as np, sys
from scipy import ndimage as ndi
def cells(f,n=12):
    im=np.asarray(Image.open(f)).copy(); cw=im.shape[1]//n
    return [im[:,k*cw:(k+1)*cw].copy() for k in range(n)]
def headmask(c):
    r,g,b,a=[c[...,i].astype(int) for i in range(4)]; al=a>0
    ys=np.where(al.any(1))[0]; top=ys.min(); H=ys.max()-top
    hair=al&(r<75)&(g<75)&(b<85); hair[top+int(H*.45):]=False
    lab,n=ndi.label(ndi.binary_closing(hair,iterations=2))
    sz=ndi.sum(lab>0,lab,range(1,n+1)); hair=lab==(1+int(np.argmax(sz)))
    hy,hx=np.where(hair); box=np.zeros_like(hair); y1=hy.max()+int((hy.max()-hy.min())*.75)
    box[hy.min():y1,hx.min():hx.max()+1]=True
    skin=al&(r>185)&(g>135)&(g<215)&(b>100)&(b<185)&(r>b+30)&box
    m=ndi.binary_closing(hair|skin,iterations=4)&box; lab,n=ndi.label(m)
    sz=ndi.sum(m,lab,range(1,n+1)); m=lab==(1+int(np.argmax(sz)))
    return ndi.binary_fill_holes(m)
def swap(src,frames):
    hm=headmask(src); ys,xs=np.where(hm); hy0,hx=ys.min(),xs.mean(); out=[]
    P=60; wp=np.pad(src,((P,P),(P,P),(0,0))); mp=np.pad(hm,((P,P),(P,P)))
    for c in frames:
        m=headmask(c); ys,xs=np.where(m); dy=int(ys.min()-hy0); dx=int(round(xs.mean()-hx))
        c2=c.copy(); c2[ndi.binary_dilation(m,iterations=1)]=0; hh,ww=c2.shape[:2]
        s2=np.roll(np.roll(wp,dy,0),dx,1)[P:P+hh,P:P+src.shape[1]]; sh=np.roll(np.roll(mp,dy,0),dx,1)[P:P+hh,P:P+src.shape[1]]
        w=min(ww,s2.shape[1]); c2[:,:w][sh[:,:w]]=s2[:,:w][sh[:,:w]]; out.append(c2)
    return out
if __name__=='__main__':
    W=cells('site/img/f_walk12.png'); R=cells('site/img/f_run12.png'); out=swap(W[3],R)
    row1=np.concatenate(R[:6],1); row2=np.concatenate(out[:6],1)
    im=Image.new('RGBA',(row1.shape[1],row1.shape[0]*2),(200,180,140,255)); im.alpha_composite(Image.fromarray(row1),(0,0)); im.alpha_composite(Image.fromarray(row2),(0,row1.shape[0])); im.convert('RGB').save('headswap_test.png')
