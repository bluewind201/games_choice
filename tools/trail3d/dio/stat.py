import sys,colorsys,numpy as np
from PIL import Image
def st(f,crop=None):
    im=Image.open(f).convert('RGB')
    if crop: w,h=im.size; im=im.crop((int(w*crop[0]),int(h*crop[1]),int(w*crop[2]),int(h*crop[3])))
    a=np.asarray(im.resize((320,180)))/255.; p=a.reshape(-1,3)
    L=p@[.2126,.7152,.0722]; mx=p.max(1);mn=p.min(1);S=np.where(mx>0,(mx-mn)/np.maximum(mx,1e-6),0)
    hsv=np.array([colorsys.rgb_to_hsv(*q) for q in p]);h=hsv[:,0]*360
    bins=[('red',(h<14)|(h>345)),('orange',(h>=14)&(h<32)),('yellow',(h>=32)&(h<62)),('green',(h>=62)&(h<170)),('other',(h>=170)&(h<=345))]
    sat=S>.35
    print(f.split('/')[-1],'L p5/25/50/75/95',*[round(float(np.percentile(L,q)),2) for q in (5,25,50,75,95)],'S',round(float(S.mean()),2))
    print('   ',' '.join('%s %.2f(%d,%d,%d)'%(n,(m&sat).mean(),*((p[m&sat].mean(0)*255) if (m&sat).any() else (0,0,0))) for n,m in bins),'lowsat %.2f'%(~sat).mean())
for f in sys.argv[1:]: st(f,(0,.12,1,.85))
