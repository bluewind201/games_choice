from PIL import Image
import numpy as np, json
def key(im,mag):
    a=np.asarray(im.convert('RGB')).astype(np.int32); r,g,b=a[...,0],a[...,1],a[...,2]
    if mag:
        k=np.minimum(r,b)-g; al=np.where(k>70,0,255)
        # despill: pull r,b toward g where magenta-ish
        m=k>10; r2=np.where(m,np.minimum(r,g+ (r-g)//3+10),r); b2=np.where(m,np.minimum(b,g+(b-g)//3+10),b)
        return np.dstack([r2,g,b2,al]).astype(np.uint8)
    k=g-np.maximum(r,b); al=np.where(k>50,0,255); g2=np.where(k>0,np.minimum(g,np.maximum(r,b)+6),g)
    return np.dstack([r,g2,b,al]).astype(np.uint8)
def segs(mask,mingap=3,minw=30):
    cols=mask.sum(axis=0)>4; out=[]; s=None; gap=0
    for x,c in enumerate(cols):
        if c:
            if s is None: s=x
            e=x; gap=0
        elif s is not None:
            gap+=1
            if gap>mingap: out.append((s,e+1)); s=None
    if s is not None: out.append((s,e+1))
    return [o for o in out if o[1]-o[0]>=minw]
def frames(src,mag):
    A=key(Image.open(src),mag); fr=[]
    for a,b in segs(A[...,3]>0):
        sub=A[:,a:b]; rows=np.where((sub[...,3]>0).sum(axis=1)>1)[0]
        fr.append(Image.fromarray(sub[rows[0]:rows[-1]+1],'RGBA'))
    print(src,[f.size for f in fr]); return fr
F='../flow5/'; meta={}
for src,names in [('tr0',['maple_r','maple_o','maple_y','pine','bush']),('st0',['pav0','bench0','tower0','rock0','fence0']),('st1',['pav1','bench1','tower1','rock1','fence1'])]:
    fr=frames(F+src+'.webp',True)
    for n,f in zip(names,fr): f.save('site/img/'+n+'.png'); meta[n]=f.size
fr=frames(F+'kfb.webp',False)
W=max(f.width for f in fr)+4; H=max(f.height for f in fr)+4
out=Image.new('RGBA',(W*len(fr),H))
for i,f in enumerate(fr): out.paste(f,(i*W+(W-f.width)//2,H-2-f.height))
out.save('site/img/kim_fb.png'); meta['kim_fb']={'n':len(fr),'w':W,'h':H,'hs':[f.height for f in fr]}
json.dump(meta,open('meta.json','w')); print(meta)
