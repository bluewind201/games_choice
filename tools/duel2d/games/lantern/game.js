/* 달걀귀신 손전등: 왼쪽(Z)·가운데(X)·오른쪽(C)에서 다가오는 귀신에게 손전등을 비춰 쫓는다.
   길 잃은 등산객에게 비추면 안 된다. 귀신이 코앞까지 오면 Z·X·C 아무 키나 연타해 떨쳐낸다. */
const KP={idle:'%%K_IDLE%%',point:'%%K_POINT%%',gasp:'%%K_GASP%%',win:'%%K_WIN%%'},GI={f:'%%G_F%%',l:'%%G_L%%',r:'%%G_R%%',flee:'%%G_FLEE%%'},HI=['%%H_LADY%%','%%H_GRAMPS%%'];
const LX=[24,50,76],KI={z:0,x:1,c:2};
/* wave: ghosts, approach time (s), gap between spawns (s), chance a spawn is a lost hiker */
const WV=[{n:10,app:3.4,gap:[1.6,2.2],hk:0},{n:12,app:2.7,gap:[1.1,1.6],hk:.22},{n:14,app:2.1,gap:[.7,1.2],hk:.28}];
const NEEDS=[14,18,22],GRABT=2.2,CD=.22;let NEED=14;
let ws,wi,spawned,gt,got,cd,grab,gm,gtime,combo;
function begin(){ws=[];wi=0;spawned=0;gt=1;got=0;cd=0;grab=null;combo=0;G.ws=ws;$('field').innerHTML='';$('grab').classList.remove('on');$('kim').src=KP.idle;hud('1단계');left();
  countdown(['준비','3','2','1','시작!'],()=>{Music.start(.5,{bass:[98,0,92,0,87,0,82,0],tune:[0,0,740,0,0,698,0,0,659,0,0,0,622,0,0,0]});play(loop)})}
function total(){return WV.reduce((a,w)=>a+w.n,0)}
function left(){$('left').textContent='쫓은 귀신 '+got+' / '+total()}
function spawn(){const w=WV[wi];let lane;const busy=ws.filter(o=>!o.gone).map(o=>o.lane);const free=[0,1,2].filter(l=>!busy.includes(l));if(!free.length)return false;lane=free[Math.floor(Math.random()*free.length)];
  const hk=Math.random()<w.hk,el=document.createElement('div');el.className='gh '+(hk?'hiker':'ghost');
  el.innerHTML='<img src="'+(hk?HI[Math.floor(Math.random()*2)]:[GI.l,GI.f,GI.r][lane])+'" alt="">'+(hk?'<i class="lamp"></i>':'');el.style.left=LX[lane]+'%';$('field').appendChild(el);
  const o={lane,hk,el,p:0,app:w.app*(hk?1.2:1)*(.9+Math.random()*.2)};ws.push(o);if(!hk){spawned++;tone(180,.4,'sine',.12,120)}return true}
function draw(o){const s=.32+.68*o.p;o.el.style.setProperty('--s',s);o.el.style.setProperty('--b',(46-30*o.p)+'%');o.el.style.zIndex=1+Math.round(o.p*10);o.el.style.opacity=Math.min(1,o.p*4)}
function loop(dt){cd-=dt;G.live=ws.filter(o=>!o.gone).map(o=>({lane:o.lane,hk:o.hk,p:o.p}));
  if(grab){gtime-=dt;$('grabI').style.width=Math.min(100,gm/NEED*100)+'%';if(gtime<=0){const o=grab;grab=null;$('grab').classList.remove('on');gone(o,false);hurt('얼굴을 봐 버렸다!')}return}
  const w=WV[wi];gt-=dt;if(gt<=0&&spawned<w.n){if(spawn())gt=w.gap[0]+Math.random()*(w.gap[1]-w.gap[0]);else gt=.2}
  for(const o of ws){if(o.gone)continue;o.p+=dt/o.app;draw(o);
    if(o.p>=1){if(o.hk){gone(o,true);G.score+=50;hud();fx('무사히 지나갔다',LX[o.lane],40,'#cfe',false)}else{startGrab(o);return}}}
  if(spawned>=w.n&&!ws.some(o=>!o.gone&&!o.hk)){ws.filter(o=>!o.gone).forEach(o=>gone(o,true));if(wi<WV.length-1){wi++;spawned=0;gt=1.6;hud((wi+1)+'단계')}else win()}}
function gone(o,quiet){o.gone=true;o.el.style.opacity=0;setTimeout(()=>o.el.remove(),320)}
function startGrab(o){$('grab').appendChild(o.el);o.el.style.setProperty('--s',1.35);o.el.style.setProperty('--b','8%');NEED=NEEDS[wi];$('grabT').textContent='떨쳐내! '+NEED+'번 연타';grab=o;gm=0;gtime=GRABT;G.grab=true;o.el.style.zIndex=20;$('grab').classList.add('on');$('kim').src=KP.gasp;snd.warn();shake();combo=0;['z','x','c'].forEach(k=>keyEl(k).classList.add('hint'))}
function hurt(msg){G.hearts--;hud();snd.bad();shake();fx(msg,50,40,'#ff6b6b',false);$('kim').src=KP.gasp;G.grab=false;['z','x','c'].forEach(k=>keyEl(k).classList.remove('hint'));later(()=>{if(G.state==='play')$('kim').src=KP.idle},600);
  if(G.hearts<=0){G.state='end';later(()=>finish(false,got+'마리 쫓음 · '+G.score+'점',null,'기절했다...'),500)}}
function beam(lane){const b=$('beam'),x=LX[lane];b.style.background='linear-gradient(#0000,#0000),conic-gradient(from 0deg at 50% 100%,#0000 0deg,#0000 0deg)';
  b.style.background='radial-gradient(ellipse at '+x+'% 45%,#fff8d0cc 0 9%,#fff8d055 18%,#0000 30%)';b.style.clipPath='polygon(13% 80%,'+(x-14)+'% 10%,'+(x+14)+'% 10%)';b.classList.remove('on');void b.offsetWidth;b.classList.add('on')}
function down(k){if(G.state!=='play')return;
  if(grab){gm++;bump($('kim'));snd.step();tone(500+gm*40,.04,'square',.06);if(gm>=NEED){const o=grab;grab=null;G.grab=false;$('grab').classList.remove('on');['z','x','c'].forEach(q=>keyEl(q).classList.remove('hint'));o.el.querySelector('img').src=GI.flee;gone(o);got++;G.score+=80;hud();left();fx('떨쳐냈다!',50,40,'#ffe14d');snd.great();$('kim').src=KP.idle}return}
  if(cd>0)return;cd=CD;const lane=KI[k];beam(lane);$('kim').src=KP.point;bump($('kim'));clearTimeout(G._kt);G._kt=setTimeout(()=>{if(G.state==='play'&&!grab)$('kim').src=KP.idle},250);tone(1400,.05,'triangle',.06);
  const o=ws.filter(o=>!o.gone&&o.lane===lane&&o.p>.08).sort((a,b)=>b.p-a.p)[0];
  if(!o){combo=0;return}
  if(o.hk){gone(o);fx('눈부셔요!',LX[lane],38,'#ffb347',false);hurt('등산객을 놀라게 했다')}
  else{o.el.querySelector('img').src=GI.flee;gone(o);got++;combo++;G.score+=100+Math.round((1-o.p)*100)+Math.min(combo,15)*10;hud();left();fx(combo>=4?combo+'연속!':'꺄악!',LX[lane],36,combo>=4?'#ffe14d':'#bfe0ff');snd.ok()}}
function win(){G.state='end';$('kim').src=KP.win;later(()=>finish(true,got+'마리 쫓음 · '+G.score+'점','아침이 왔다!'),500)}
ICONS.flash=SV('<path d="M8 24 L30 18 V46 L8 40 Z"/><rect x="30" y="20" width="26" height="24" rx="4"/><path d="M2 14 L8 20 M0 32 H6 M2 50 L8 44" fill="none"/>');
Duel({title:'달걀귀신 손전등',hint:'다가오는 귀신 쪽으로 손전등! 왼쪽 Z · 가운데 X · 오른쪽 C. 등산객은 비추지 마라. 붙잡히면 아무 키나 연타',keys:{z:{icon:'flash',label:'왼쪽 비추기'},x:{icon:'flash',label:'가운데 비추기'},c:{icon:'flash',label:'오른쪽 비추기'}},begin,down});
