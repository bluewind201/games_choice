"""enc4.py: build encounter (만남) pictures for the section-4 duels by placing cut-out sprites on the background plates.
usage: python3 enc4.py  -> games/<g>/enc0.webp"""
from PIL import Image,ImageFilter
A='../../art/duel-section4-2026-12-01/';G='games/'
def put(c,f,x,b,h,flip=False,rot=0):
    s=Image.open(f).convert('RGBA');H=int(c.height*h);s=s.resize((int(s.width*H/s.height),H),Image.LANCZOS)
    if flip:s=s.transpose(Image.FLIP_LEFT_RIGHT)
    if rot:s=s.rotate(rot,expand=True,resample=Image.BICUBIC)
    sh=Image.new('RGBA',(int(s.width*.8),int(H*.07)),(0,0,0,0));from PIL import ImageDraw;ImageDraw.Draw(sh).ellipse([0,0,sh.width-1,sh.height-1],fill=(0,0,0,70));sh=sh.filter(ImageFilter.GaussianBlur(4))
    X=int(c.width*x-s.width/2);Y=int(c.height*b-s.height)
    if not rot:c.alpha_composite(sh,(int(c.width*x-sh.width/2),int(c.height*b-sh.height*.6)))
    c.alpha_composite(s,(X,Y))
K='games/tteok/kim_idle.png'
S={
 'knee':('bg_bench3',[(G+'knee/sub_walk.png',.12,.72,.3,True),(G+'knee/bj_sit.png',.6,.95,.6),(K,.32,.97,.52)]),
 'jar':('bg_yard2',[(G+'jar/pj_peek.png',.9,.7,.36,True),(G+'jar/toad.png',.62,.95,.16),(G+'jar/kj_panic.png',.48,.95,.55),(K,.22,.97,.52)]),
 'ramen':('bg_kitchen',[(G+'jar/kj_order.png',.64,.98,.6),(K,.3,.99,.55)]),
 'pack':('bg_porch',[(G+'pack/i_water.png',.45,.93,.14),(G+'pack/i_melon.png',.52,.95,.12),(G+'pack/i_soju.png',.83,.95,.15),(G+'pack/i_dumbbell.png',.42,.98,.08),(G+'knee/bj_ouch.png',.66,.97,.6),(K,.25,.98,.52)]),
 'sunwind':('bg_cliff',[(G+'sunwind/sun_idle.png',.14,.36,.26),(G+'sunwind/wind_idle.png',.86,.36,.26),(G+'sunwind/tr_0.png',.6,.97,.58),(K,.3,.98,.52)]),
 'kite':('bg_cliff',[(G+'kite/kite.png',.82,.5,.2,False,15),(G+'sunwind/tr_3.png',.65,.97,.58),(K,.3,.98,.52)]),
 'hat':('bg_grass',[(G+'hat/h_red.png',.2,.25,.1,False,30),(G+'hat/h_cap.png',.45,.18,.09,False,-25),(G+'hat/h_straw.png',.7,.3,.11,False,40),(G+'hat/h_beanie.png',.88,.15,.09,False,-15),(G+'hat/h_mine.png',.52,.62,.08,False,10),(K,.5,.98,.52)]),
}
for g,(bg,L) in S.items():
    c=Image.open(A+bg+'.png').convert('RGBA')
    for it in L:put(c,*it)
    c.convert('RGB').save(G+g+'/enc0.webp',quality=82);print(g)
