"""Placeholder art until the Meshy sheets arrive. usage: ph.py <gamedir> NAME:kind:color[:label] ...
kind: char (A-pose blob, 300x520 RGBA), prop (220x220), bg (1376x768 RGB)"""
import sys,os
from PIL import Image,ImageDraw
gd=sys.argv[1]
for spec in sys.argv[2:]:
    p=spec.split(':');name,kind,col=p[0],p[1],p[2];lab=p[3] if len(p)>3 else name
    if kind=='bg':
        im=Image.new('RGB',(1376,768),col);d=ImageDraw.Draw(im)
        for y in range(768):d.line([(0,y),(1376,y)],fill=tuple(int(int(col[i:i+2],16)*(0.75+0.35*y/768)) for i in (1,3,5)))
        d.polygon([(0,520),(300,300),(600,460),(900,260),(1376,500),(1376,768),(0,768)],fill='#8a7a55',outline='#2a1608')
        d.text((20,20),'PLACEHOLDER '+lab,fill='#2a1608')
    elif kind=='char':
        im=Image.new('RGBA',(300,520),(0,0,0,0));d=ImageDraw.Draw(im)
        d.rounded_rectangle([70,200,230,470],50,fill=col,outline='#2a1608',width=8);d.ellipse([60,20,240,210],fill='#f2c9a0',outline='#2a1608',width=8)
        d.ellipse([110,100,130,125],fill='#2a1608');d.ellipse([170,100,190,125],fill='#2a1608');d.rectangle([95,470,135,515],fill='#2a1608');d.rectangle([165,470,205,515],fill='#2a1608');d.text((80,300),lab,fill='#000')
    else:
        im=Image.new('RGBA',(220,220),(0,0,0,0));d=ImageDraw.Draw(im);d.ellipse([10,30,210,200],fill=col,outline='#2a1608',width=8);d.text((40,100),lab,fill='#000')
    ext='.webp' if kind=='bg' else '.png'
    im.save(os.path.join(gd,name+ext));print(name+ext)
