from PIL import Image,ImageDraw,ImageFont
F=lambda z:ImageFont.truetype('/usr/share/fonts/truetype/wqy/wqy-zenhei.ttc',z)
m=Image.open('map.png').convert('RGB');k=1.5;m=m.resize((int(896*k),int(1200*k)))
W,H=2400,1900;c=Image.new('RGB',(W,H),'#f6f0e0');ox=(W-m.width)//2;oy=90;c.paste(m,(ox,oy));d=ImageDraw.Draw(c)
d.text((40,22),'설악산 전체 지도: 자유 이동 장소 8곳과 그 사이 달리기 길 7개',font=F(46),fill='#2a2420')
P=[(460,960,'0 들머리 마을','덕만 씨 · 튜토리얼 3종','R'),(525,840,'1 약수터 쉼터','순자 할머니, 도토, 미경 씨 · 4종','R'),(290,720,'2 계곡 산장','나무꾼, 선녀 언니, 봉순 이모 · 6종','L'),(555,620,'3 단풍 정자','준표, 철봉 아저씨, 오누이 · 6종','R'),(365,470,'4 능선 산장','강 부장님, 나그네, 콩쥐 사장님 · 7종','L'),(540,360,'5 바위 그늘 쉼터','민트, 노래방 할아버지, 강철 대원 · 6종','R'),(395,270,'6 구름 대피소','수상한 등산객 · 보스 연속전 4종','L'),(460,95,'7 정상 구름바위','산신령 · 최종 메들리, 정상 사진','R')]
R=['솔숲 달리기 (통나무, 웅덩이, 나뭇가지)','계곡 달리기 (징검다리, 미끄러운 바위)','단풍 오르막 달리기 (계단, 마주 오는 등산객)','능선 달리기 (돌풍 버티기, 날아오는 깃발)','너덜길 달리기 (바위 건너뛰기, 낙석, 밧줄)','깔딱고개 달리기 (안개, 가파른 계단, 암벽)','정상길 달리기 (구름 사이 암릉)']
pts=[]
for i,(x,y,t,s,side) in enumerate(P):
    px,py=ox+x*k,oy+y*k;pts.append((px,py));lx=ox-470 if side=='L' else ox+m.width+30;ly=py-40
    d.line([(px,py),(lx+ (440 if side=='L' else 0),ly+40)],fill='#2a2420',width=3)
    d.rounded_rectangle([lx,ly,lx+440,ly+86],16,fill='#2a2420');d.text((lx+16,ly+8),t,font=F(32),fill='#ffd84a');d.text((lx+16,ly+50),s,font=F(22),fill='#fff')
    d.ellipse([px-22,py-22,px+22,py+22],fill='#ffd84a',outline='#fff',width=4);d.text((px-9,py-20),str(i),font=F(32),fill='#2a2420')
for i,t in enumerate(R):
    (x0,y0),(x1,y1)=pts[i],pts[i+1];side=P[i+1][4];lx=ox-530 if side=='R' else ox+m.width+10;ly=(y0+y1)/2-22+(34 if abs((y0+y1)/2-y1)<70 else 0)
    d.rounded_rectangle([lx,ly,lx+520,ly+46],14,fill='#c9482b');d.text((lx+12,ly+9),'길 %d  '%(i+1)+t,font=F(21),fill='#fff')
d.text((40,H-60),'노란 번호 = 방향키로 돌아다니는 장소 (미니게임은 여기서) · 빨간 띠 = 장소 사이를 잇는 장애물 달리기 구간',font=F(28),fill='#6a5d50')
c.save('/mnt/project-files/mountain/mockups/seorak_map.jpg',quality=90);c.save('mapsheet.jpg',quality=80)
