/* 4-6 바람과 햇빛 (북풍과 해님): C를 꾹 누르면 햇빛, 떼면 식는다. 더위 바늘을 초록 땀 구간에 두면 나그네가 외투를 조금씩 벗는다.
   Z는 바람(급히 식히지만 나그네가 외투를 여민다). 구름이 해를 가리면 X 연타로 치운다. 북풍 신의 돌풍이 오면 햇빛을 세게 버틴다. */
const SUN={idle:'%%SUN_IDLE%%',shine:'%%SUN_SHINE%%'},WD={idle:'%%WIND_IDLE%%',blow:'%%WIND_BLOW%%'},TR=['%%TR_0%%','%%TR_1%%','%%TR_2%%','%%TR_3%%'],TLIM=110;
const ST=[{w:.28,mv:.05,cloud:0,gust:0},{w:.22,mv:.09,cloud:9,gust:8},{w:.16,mv:.13,cloud:7,gust:5.5}];
let T,prog,grip,t,lvl,cl,cloudT,gustT,gust,hot,cold,trI,holding,ph;
function begin(){T=.25;prog=0;grip=0;t=0;lvl=0;cl=null;cloudT=4;gustT=6;gust=null;hot=0;cold=0;trI=-1;holding=false;ph=0;$('cloud').style.left='-30%';$('gust').className='';setTr(0);$('sunG').src=SUN.idle;$('wind').src=WD.idle;draw(.5,.28);sync();hud('1단계');
 countdown(['준비','시작!'],()=>{Music.start(.5,{tune:[659,0,587,0,523,0,587,659,659,0,0,0,587,587,0,0]});play(loop)})}
function setTr(i){if(i!==trI){trI=i;$('tr').src=TR[i]}}
function band(){const S=ST[lvl];return {c:.5+Math.sin(ph)*(.26-S.w/2)*Math.min(1,S.mv*12),w:S.w}}
function draw(c,w){$('bandZ').style.top=((1-(c+w/2))*100)+'%';$('bandZ').style.height=(w*100)+'%';$('tNeedle').style.top=((1-T)*100)+'%';$('coatI').style.width=Math.min(100,prog*100)+'%';$('timerI').style.width=Math.max(0,(1-t/TLIM)*100)+'%'}
function sync(){const b=band();G.T=T;G.prog=prog;G.t=t;G.cloud=!!cl;const k=cl&&cl.on?'x':null;G.bot={k,hold:(!cl||!cl.on)&&T<b.c+(gust&&gust.on?.06:-.01)?'c':null,wait:k?70:40}}
function loop(dt){t+=dt;const S=ST[lvl];ph+=dt*S.mv*6;const b=band();
 const sunOK=holding&&!(cl&&cl.on);$('rays').classList.toggle('on',sunOK);$('sunG').classList.toggle('hot',sunOK);$('sunG').src=sunOK?SUN.shine:SUN.idle;
 T+=(sunOK?.34:-.11)*dt;
 /* gusts */
 if(S.gust){gustT-=dt;if(!gust&&gustT<=0){gust={w:.9,on:0,d:1.8};$('gust').className='warn';$('wind').src=WD.blow;$('wind').classList.add('blow');talk('북풍 신: 후우우우~!',1000,80,24);snd.warn()}
  if(gust){if(!gust.on){gust.w-=dt;if(gust.w<=0){gust.on=1;$('gust').className='on';snd.whoosh()}}else{gust.d-=dt;T-=.34*dt;grip=Math.min(1,grip+.15*dt);if(gust.d<=0){gust=null;gustT=S.gust*(.8+Math.random()*.5);$('gust').className='';$('wind').src=WD.idle;$('wind').classList.remove('blow')}}}}
 /* clouds */
 if(S.cloud){if(!cl){cloudT-=dt;if(cloudT<=0){cl={x:-30,hp:6+lvl*2,on:0};snd.tick()}}
  if(cl){if(!cl.on){cl.x+=dt*(cl.gone?90:60);if(!cl.gone&&cl.x>=17){cl.x=17;cl.on=1;fx('구름이 해를 가렸다! X 연타!',40,30,'#9bd0ff',false);snd.warn()}}$('cloud').style.left=cl.x+'%';if(cl.x>100){cl=null;cloudT=S.cloud*(.8+Math.random()*.5);$('cloud').style.left='-30%'}}}
 T=Math.max(0,Math.min(1,T));grip=Math.max(0,grip-.25*dt);
 const inB=Math.abs(T-b.c)<=b.w/2;
 if(inB){prog+=dt*(.019-.025*grip);G.score+=Math.round(dt*40)}
 prog=Math.max(0,Math.min(1,prog));
 if(T>b.c+b.w/2+.06){hot+=dt;if(hot>1.3){hot=0;T=.42;G.hearts--;hud();talk('나그네: 아이고 더워서 쓰러지겠네!',1300,50,36);fx('너무 덥다!',50,50,'#ff8a8a');shake();snd.bad();if(G.hearts<=0){end(false,'나그네가 더위 먹었다...');return}}}else hot=Math.max(0,hot-dt);
 if(T<b.c-b.w/2-.08){cold+=dt;if(cold>2.2){cold=0;prog=Math.max(0,prog-.08);talk('나그네: 으슬으슬... 외투 더 여며야겠다',1200,50,36);snd.wrong()}}else cold=Math.max(0,cold-dt);
 $('tr').className='spr'+(T<b.c-b.w/2?' shiver':T>b.c+b.w/2?' sweat':'');
 setTr(Math.min(3,Math.floor(prog*3.2)));
 const st=prog<.34?0:prog<.67?1:2;if(st>lvl){lvl=st;hud((lvl+1)+'단계');Music.T=[.5,.43,.37][lvl];talk(['','외투 단추가 풀렸다! 북풍 신이 화났다!','거의 다 벗었다! 구름까지 몰려온다!'][lvl],1500,50,24);if(G.hearts<3){G.hearts++;hud()}}
 draw(b.c,b.w);sync();
 if(prog>=1){end(true);return}if(t>=TLIM)end(false,'해가 져 버렸다...')}
function end(win,msg){G.state='ending';holding=false;$('rays').classList.remove('on');if(win){G.score+=Math.round((TLIM-t)*15)+G.hearts*200;setTr(3);$('sunG').src=SUN.shine;later(()=>finish(true,'외투 벗기기 '+Math.round(t)+'초 · '+G.score+'점','해님 승!'),700)}else{$('wind').src=WD.blow;later(()=>finish(false,'외투 '+Math.floor(prog*100)+'% · '+G.score+'점',null,msg),700)}}
function down(k){if(G.state!=='play')return;
 if(k==='c'){holding=true;return}
 if(k==='z'){T=Math.max(0,T-.12);grip=Math.min(1,grip+.35);fx('휘잉~',50,40,'#cfe8ff',false);snd.whoosh();talk('나그네: 어이 추워, 꽁꽁 여며야지',900,50,36);return}
 if(k==='x'){if(cl&&cl.on){cl.hp--;const c=$('cloud');c.classList.remove('puff');void c.offsetWidth;c.classList.add('puff');snd.step();G.score+=15;hud();if(cl.hp<=0){cl.on=0;cl.gone=1;cl.x=30;fx('구름 치웠다!',30,30,'#ffe14d',false);snd.ok()}}else{snd.wrong()}}}
function up(k){if(k==='c')holding=false}
Duel({title:'바람과 햇빛',hint:'C 꾹 = 햇빛, 떼면 식어요. 바늘을 초록 땀 구간에! Z 바람은 급할 때만, 구름은 X 연타',keys:{z:{icon:'cloth',label:'바람'},x:{icon:'hand',label:'구름 치우기'},c:{icon:'cheer',label:'햇빛 꾹'}},begin,down,up});
