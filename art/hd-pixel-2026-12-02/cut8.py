# 쓰는 법: python3 cut8.py <그림> <m|g> <이름> <장수> <출력폴더>  — 한 줄 N포즈 시트를 같은 칸 크기로 정리
import sys,numpy as np
from PIL import Image
src=open(__file__.replace('cut8.py','cut2.py')).read().split("F='../flow5/'")[0];exec(src)
def crop(A):
    m=A[...,3]>0;rows=np.where(m.sum(axis=1)>2)[0];cols=np.where(m.sum(axis=0)>2)[0]
    return Image.fromarray(A[rows[0]:rows[-1]+1,cols[0]:cols[-1]+1],'RGBA')
f,mode,nm,n,out=sys.argv[1],sys.argv[2],sys.argv[3],int(sys.argv[4]),sys.argv[5]
A=key(Image.open(f),mode=='m');sg=segs(A[...,3]>0,mingap=3,minw=20);print(len(sg),sg)
if len(sg)!=n:
    W=A.shape[1];sg=[(i*W//n,(i+1)*W//n) for i in range(n)];print('강제 등분')
fr=[crop(A[:,a:b]) for a,b in sg];W=max(x.width for x in fr)+4;H=max(x.height for x in fr)+4;o=Image.new('RGBA',(W*n,H))
for j,x in enumerate(fr):o.paste(x,(j*W+(W-x.width)//2,H-2-x.height))
o.save(out+'/'+nm+'.png');print(nm,'cell',W,H,'body',[x.height for x in fr])
