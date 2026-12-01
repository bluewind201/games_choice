/* 4-4 모자 날아간다: 억새밭에 강풍이 불어 등산객 모자가 날아온다. 땅 그림자가 떨어질 자리. 모자가 점선 칸에 들어올 때 그 자리 키로 뛰어 잡는다.
   돌풍이 불면 그림자가 옆 칸으로 옮겨 간다. 비닐봉지·까마귀는 잡으면 안 된다. "돌풍 경보!"엔 X 연타로 내 모자를 붙잡는다. 22개 잡으면 승리. */
const LX=[25,50,75],KEYS=['z','x','c'],GOAL=42,DUR=90,HAT=['%%H_RED%%','%%H_BUCKET%%','%%H_CAP%%','%%H_STRAW%%','%%H_BEANIE%%'],BAD=[{f:'%%T_BAG%%',n:'비닐봉지'},{f:'%%T_CROW%%',n:'까마귀'}],MINE='%%H_MINE%%',KP={idle:'%%K_IDLE%%',catch:'%%K_CATCH%%',ouch:'%%K_OUCH%%',win:'%%K_WIN%%'};
const ST=[{gap:1.25,fall:2.7,shift:0,bad:.1},{gap:1,fall:2.4,shift:.3,bad:.18},{gap:.8,fall:2.1,shift:.45,bad:.24}];
let items,t,spawnT,lane,got,missed,lvl,gustT,mineGone,kpT;
function kp(p,ms){$('kim').src=KP[p];clearTimeout(kpT);if(ms)kpT=setTimeout(()=>{if(G.state==='play')$('kim').src=KP.idle},ms)}
function begin(){$('field').innerHTML='';LX.forEach(x=>{const z=document.createElement('div');z.className='lanez';z.style.left=x+'%';$('field').appendChild(z)});items=[];t=0;spawnT=.8;lane=1;got=0;missed=0;lvl=0;gustT=22;mineGone=0;$('gotN').textContent=0;$('gotG').textContent='/'+GOAL+'개';moveKim();kp('idle');sync();hud('1단계');
 countdown(['준비','시작!'],()=>{Music.start(.42,{tune:[587,0,659,0,698,0,784,0,698,0,659,0,587,0,523,0]});play(loop)})}
function moveKim(){$('kim').style.left=LX[lane]+'%';$('myhat').style.left=LX[lane]+'%';$('myhat').style.top='56%';$('myhat').style.display=mineGone?'none':'block'}
function spawn(){const S=ST[lvl],bad=Math.random()<S.bad,special=mineGone===1&&!items.some(i=>i.mine)&&Math.random()<.5;const to=Math.floor(Math.random()*3);
 const it={from:-6,to,T:S.fall*(.9+Math.random()*.2),age:0,bad:bad&&!special,mine:special};if(it.mine)mineGone=2;
 if(!it.bad&&!it.mine&&Math.random()<S.shift)it.shiftAt=.45+Math.random()*.2;
 it.el=document.createElement('div');it.el.className='ht';it.el.innerHTML='<img src="'+(it.mine?MINE:it.bad?BAD[Math.floor(Math.random()*2)].f:HAT[Math.floor(Math.random()*HAT.length)])+'">';$('field').appendChild(it.el);
 it.sh=document.createElement('div');it.sh.className='sh'+(it.bad?' bad':'');it.sh.style.left=LX[to]+'%';it.sh.style.opacity=0;$('field').appendChild(it.sh);items.push(it)}
function pos(it){const k=it.age/it.T,x0=it.from,x1=LX[it.to],ox=it.ox!=null?it.ox:x0;const x=ox+(x1-ox)*Math.min(1,(k-(it.ok||0))/(1-(it.ok||0))),y=8+k*80-Math.sin(k*Math.PI)*6;return [x,y,k]}
function sync(){G.t=t;G.lane=lane;G.items=items.map(i=>{const p=pos(i);return {to:i.to,y:p[1],bad:i.bad,k:p[2]}});let k=null;for(const i of items){const p=pos(i);if(!i.bad&&p[1]>58&&p[1]<74&&!i.done){k=KEYS[i.to];break}}G.bot={k,wait:50}}
function loop(dt){t+=dt;
 const st=t<DUR*.3?0:t<DUR*.62?1:2;if(st>lvl){lvl=st;hud((lvl+1)+'단계');Music.T=[.42,.37,.32][lvl];talk(['','바람이 갈팡질팡! 그림자를 잘 봐!','억새밭 대폭풍! 까마귀도 날아온다!'][lvl],1500,50,24);if(G.hearts<3){G.hearts++;hud()}}
 spawnT-=dt;if(spawnT<=0){spawnT=ST[lvl].gap*(.8+Math.random()*.4);spawn()}
 gustT-=dt;if(gustT<=0&&!mineGone&&lvl>0){gustT=99;$('windT').className='gust';$('windT').textContent='돌풍 경보!';later(()=>{if(G.state!=='play')return;$('myhat').classList.add('wob');
   mash({type:lvl===2?'switch':'single',key:'x',time:4.5,title:'내 모자 붙잡아!',sub:lvl===2?undefined:'X 키를 마구 연타!',icon:'hand',per:.04,rival:.2,win:'꽉 잡았다!',lose:'모자가 날아갔다!',rimg:MINE},(win)=>{$('myhat').classList.remove('wob');$('windT').className='';$('windT').textContent='바람 ▶';
     if(win){G.score+=300;hud()}else{mineGone=1;G.hearts--;hud();moveKim();talk('내 모자! 저기 날아온다! 꼭 잡아!',1500,50,24);if(G.hearts<=0){end(false,'모자도 체면도 날아갔다...');return}}gustT=24;play(loop)})},500)}
 for(const it of items){if(it.done)continue;it.age+=dt;let [x,y,k]=pos(it);
  if(it.shiftAt&&k>=it.shiftAt){it.shiftAt=0;it.ox=x;it.ok=k;const d=it.to===0?1:it.to===2?-1:(Math.random()<.5?-1:1);it.to+=d;it.sh.style.left=LX[it.to]+'%';fx('휘익!',x,y-6,'#cfe8ff',false);snd.whoosh();[x,y,k]=pos(it)}
  it.el.style.left=x+'%';it.el.style.top=y+'%';it.el.style.transform='translate(-50%,-50%) rotate('+(it.age*(it.bad?200:420))+'deg)';it.sh.style.opacity=Math.min(1,k*1.6);
  if(y>80){it.done=1;it.el.remove();it.sh.remove();if(!it.bad){missed++;G.score=Math.max(0,G.score-30);hud();fx(it.mine?'내 모자...':'놓쳤다',LX[it.to],80,'#ddd',false);if(it.mine)mineGone=1}}}
 items=items.filter(i=>!i.done);sync();
 if(got>=GOAL){end(true);return}if(t>=DUR){end(false,'모자 '+got+'개밖에 못 잡았다...')}}
function end(win,msg){G.state='ending';items.forEach(i=>{i.el.remove();i.sh.remove()});items=[];if(win){G.score+=G.hearts*200+(mineGone?0:300);kp('win');later(()=>finish(true,'모자 '+got+'개 · 놓침 '+missed+'개 · '+G.score+'점','모자 수집왕!'),700)}else{kp('ouch');later(()=>finish(false,'모자 '+got+'개 · '+G.score+'점',null,msg),700)}}
function down(k){if(G.state!=='play')return;const i=KEYS.indexOf(k);lane=i;moveKim();const e=$('kim');e.classList.remove('jump','ouch');void e.offsetWidth;e.classList.add('jump');
 const c=items.filter(it=>!it.done&&it.to===i).map(it=>[it,pos(it)[1]]).filter(a=>a[1]>56&&a[1]<76).sort((a,b)=>b[1]-a[1])[0];
 if(!c){snd.step();return}const it=c[0];it.done=1;it.el.remove();it.sh.remove();
 if(it.bad){G.hearts--;hud();kp('ouch',700);e.classList.remove('jump');void e.offsetWidth;e.classList.add('ouch');fx('으악! 이건 아니야!',LX[i],50,'#ff8a8a');shake();snd.bad();if(G.hearts<=0)end(false,'까마귀한테 쪼였다...');return}
 const perf=Math.abs(c[1]-66)<4;got++;$('gotN').textContent=got;G.score+=it.mine?500:perf?120:80;hud();kp('catch',400);
 if(it.mine){mineGone=0;moveKim();fx('내 모자 찾았다!',LX[i],46,'#ffe14d');snd.win()}else{fx(perf?'나이스 캐치!':'잡았다!',LX[i],46,perf?'#ffe14d':'#fff',false);perf?snd.great():snd.ok()}}
Duel({title:'모자 날아간다',hint:'그림자 자리로 가서 모자가 점선 칸에 오면 그 키! 봉지·까마귀는 잡지 마세요',keys:{z:{icon:'cheer',label:'왼쪽'},x:{icon:'cheer',label:'가운데'},c:{icon:'cheer',label:'오른쪽'}},begin,down});
