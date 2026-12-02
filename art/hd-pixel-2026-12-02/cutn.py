# 쓰는 법: python3 cutn.py <그림> <m|g> 이름1,이름2,...  (이름 뒤 +는 다음 조각과 합침, 이름 x는 버림)  /  npc: python3 cutn.py <그림> g npc:이름A,이름B (2포즈씩)
import sys,numpy as np
from PIL import Image
src=open(__file__.replace('cutn.py','cut2.py')).read().split("F='../flow5/'")[0];exec(src)
def crop(A):
    m=A[...,3]>0;rows=np.where(m.sum(axis=1)>2)[0];cols=np.where(m.sum(axis=0)>2)[0]
    return Image.fromarray(A[rows[0]:rows[-1]+1,cols[0]:cols[-1]+1],'RGBA')
f,mode,names=sys.argv[1],sys.argv[2],sys.argv[3]
A=key(Image.open(f),mode=='m');sg=segs(A[...,3]>0,mingap=3,minw=20);print(sg)
if names.startswith('npc:'):
    names=names[4:].split(',');fr=[crop(A[:,a:b]) for a,b in sg]
    for i,nm in enumerate(names):
        ff=fr[i*2:i*2+2];W=max(x.width for x in ff)+4;H=max(x.height for x in ff)+4;out=Image.new('RGBA',(W*2,H))
        for j,x in enumerate(ff): out.paste(x,(j*W+(W-x.width)//2,H-2-x.height))
        out.save('site/img/'+nm+'.png');print(nm,'cell',H,'body',[x.height for x in ff])
else:
    names=names.split(',');i=0
    for nm in names:
        a,b=sg[i]
        while nm.endswith('+'): i+=1;b=sg[i][1];nm=nm[:-1]
        i+=1
        if nm!='x': im=crop(A[:,a:b]);im.save('site/img/'+nm+'.png');print(nm,im.size)
