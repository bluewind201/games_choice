"""Assemble one self-contained minigame HTML. usage: build.py <gamedir> <out.html>
gamedir has game.json {title, enc, encAlt, bubble, cutL, cutR, images:{KEY:{file, pad:[W,H]|null, scale, fmt}}}, game.css, game.html, game.js"""
import base64,io,json,sys,os
from PIL import Image
E=os.path.dirname(os.path.abspath(__file__)); gd=sys.argv[1]; out=sys.argv[2]
def b64(im,fmt,**kw):
    b=io.BytesIO(); im.save(b,fmt,**kw); return f"data:image/{fmt.lower()};base64,"+base64.b64encode(b.getvalue()).decode()
def img(spec):
    im=Image.open(os.path.join(gd,spec['file']))
    if spec.get('pad'):
        W,H=spec['pad']; im=im.convert('RGBA'); c=Image.new('RGBA',(W,H),(0,0,0,0)); c.paste(im,((W-im.width)//2,H-im.height)); im=c
    if spec.get('size'): im=im.resize(tuple(spec['size']),Image.LANCZOS)
    elif spec.get('scale'): im=im.resize((int(im.width*spec['scale']),int(im.height*spec['scale'])),Image.LANCZOS)
    if im.mode=='RGBA': return b64(im,'WEBP',quality=88)
    return b64(im.convert('RGB'),'JPEG',quality=84)
cfg=json.load(open(os.path.join(gd,'game.json')))
rd=lambda p:open(p,encoding='utf-8').read()
t=rd(os.path.join(E,'shell.html'))
t=t.replace('%%FRAMECSS%%',rd(os.path.join(E,'frame.css'))).replace('%%GAMECSS%%',rd(os.path.join(gd,'game.css'))).replace('%%GAMEHTML%%',rd(os.path.join(gd,'game.html'))).replace('%%FRAMEJS%%',rd(os.path.join(E,'frame.js'))).replace('%%GAMEJS%%',rd(os.path.join(gd,'game.js')))
for k in ['title','encAlt','bubble']: t=t.replace('%%'+k.upper()+'%%',cfg[k])
for k,spec in cfg['images'].items(): t=t.replace('%%'+k+'%%',img(spec))
import re
left=set(re.findall(r'%%[A-Z_0-9]+%%',t)); assert not left,left
open(out,'w',encoding='utf-8').write(t); print(out,len(t))
