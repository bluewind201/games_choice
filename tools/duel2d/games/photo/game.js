/* 1-3 단체 사진 타이밍: 모두 눈 뜬 순간에 X로 셔터. 사진 5장. */
const MO=['%%M0O%%','%%M1O%%','%%M2O%%','%%M3O%%'],MS=['%%M0S%%','%%M1S%%','%%M2S%%','%%M3S%%'];
const MK={worry:'%%K_WORRY%%',whistle:'%%K_WHISTLE%%',joy:'%%K_JOY%%',palm:'%%K_PALM%%'};
const SHOTS=[{n:3,win:.75,chaos:[1.2,2.0],blink:.42},{n:3,win:.62,chaos:[1.3,2.4],blink:.36},{n:4,win:.58,chaos:[1.4,2.6],blink:.33},{n:4,win:.5,chaos:[1.5,3.0],blink:.29},{n:4,win:.45,chaos:[1.6,3.2],blink:.26},{n:4,win:.41,chaos:[1.6,3.4],blink:.23},{n:4,win:.38,chaos:[1.8,3.6],blink:.2}];
const POS={3:[34,52,70],4:[28,44,60,76]},LIMIT=9;
let mem,shot,phase,pt,pdur,tleft,good,busy;
const rnd=(a,b)=>a+Math.random()*(b-a);
function mk(p){$('mk').src=MK[p]}
function setEye(i,open){const m=mem[i];if(m.open===open)return;m.open=open;const e=$('m'+i);e.src=open?MO[i]:MS[i];e.classList.remove('blink');void e.offsetWidth;e.classList.add('blink')}
function allOpen(){return mem.every(m=>m.open)}
function setup(){const s=SHOTS[shot],xs=POS[s.n];mem=[];[0,1,2,3].forEach(i=>{const e=$('m'+i);e.classList.toggle('in',i<s.n);e.classList.remove('caught');if(i<s.n){e.style.left=xs[i]+'%';e.style.animationDelay=(-i*.17)+'s';e.classList.add('bob');mem.push({open:true,t:0});e.src=MO[i]}});
  phase='chaos';pt=0;pdur=rnd(.9,1.5);tleft=LIMIT;busy=false;mem.forEach((m,i)=>{m.t=rnd(.05,.5)});G.allOpen=false;G.shot=shot;$('game').classList.remove('frozen');$('photo').classList.remove('on');mk('worry');hud('사진 '+(shot+1)+'/'+SHOTS.length)}
function begin(){shot=0;good=0;setup();mem.forEach((m,i)=>setEye(i,true));countdown(['하나','둘','지금!'],()=>{Music.start(.5,{bass:[131,131,196,131,175,175,196,147],tune:[659,0,784,659,0,523,587,0,698,0,880,698,0,587,659,0]});play(loop)},500)}
function loop(dt){if(busy)return;const s=SHOTS[shot];pt+=dt;tleft-=dt;$('barI').style.transform='scaleX('+Math.max(0,tleft/LIMIT)+')';
  if(tleft<=0){miss('늦었어요!');return}
  if(phase==='chaos'){
    mem.forEach((m,i)=>{m.t-=dt;if(m.t>0)return;
      if(m.open){setEye(i,false);m.t=rnd(s.blink*.7,s.blink*1.5)}
      else{const others=mem.filter((o,j)=>j!==i&&!o.open).length;if(others>0){setEye(i,true);m.t=rnd(s.blink*.8,s.blink*2.2)}else m.t=rnd(.08,.2)}});
    if(!mem.some(m=>!m.open)){const i=Math.floor(Math.random()*mem.length);setEye(i,false);mem[i].t=rnd(s.blink*.7,s.blink*1.4)}
    if(pt>=pdur){phase='win';pt=0;mem.forEach((m,i)=>setEye(i,true))}
  }else if(pt>=s.win){phase='chaos';pt=0;pdur=rnd(s.chaos[0],s.chaos[1]);const i=Math.floor(Math.random()*mem.length);setEye(i,false);mem[i].t=rnd(s.blink*.7,s.blink*1.4);mem.forEach((m,j)=>{if(j!==i)m.t=rnd(.1,s.blink*1.5)})}
  G.allOpen=allOpen();G.winT=phase==='win'?pt:-1}
function freeze(){busy=true;$('game').classList.add('frozen');flash();snd.shutter();$('photo').classList.add('on')}
function next(ok){later(()=>{if(G.state!=='play')return;if(G.hearts<=0){mk('palm');finish(false,'건진 사진 '+good+'장 · '+G.score+'점',null,'망했다...');return}
    if(ok)shot++;if(ok&&shot===4){$('game').classList.remove('frozen');$('photo').classList.remove('on');mash({type:'single',key:'x',title:'회원들이 흩어졌다!',sub:'X를 연타해서 호루라기로 불러 모아라!',icon:'cheer',start:.45,rival:.135,time:6,win:'다 모였다!',lose:'안 모인다!'},win=>{if(!win){G.hearts--;hud();if(G.hearts<=0){mk('palm');finish(false,'건진 사진 '+good+'장 · '+G.score+'점',null,'망했다...');return}}setup();play(loop)});return}
    if(shot>=SHOTS.length){$('game').classList.remove('frozen');$('photo').classList.remove('on');finale({type:'alt',title:'단체 점프샷!',sub:'Z와 C를 번갈아 연타해서 모두 뛰게 하라!',icon:'cheer',rival:.14,win:'점프!'},()=>'사진 '+good+'장 성공 · '+G.score+'점','찰칵 성공!','망했다...');return}setup()},1100)}
function miss(msg){busy=true;G.hearts--;hud();mk('whistle');bump($('mk'),'ouch');fx(msg,50,24,'#ff6b6b',false);snd.bad();shake();next(false)}
function down(k){if(G.state!=='play'||busy||k!=='x')return;const ok=allOpen();freeze();
  if(ok){const quick=phase==='win'&&pt<SHOTS[shot].win*.5;good++;G.score+=(quick?300:200)+Math.round(tleft*10);hud();mk('joy');bump($('mk'));later(()=>{fx(quick?'완벽한 한 장!':'찰칵!',50,30,'#ffe14d');quick?snd.great():snd.ok()},120);next(true)}
  else{mem.forEach((m,i)=>{if(!m.open)$('m'+i).classList.add('caught')});G.hearts--;hud();mk('whistle');later(()=>{fx('눈 감았잖아요!',50,24,'#ff6b6b',false);snd.bad();shake();bump($('mk'),'ouch')},150);next(false)}}
Duel({title:'단체 사진 타이밍',hint:'모두 눈을 뜬 순간에 찰칵!',keys:{z:null,x:{icon:'camera',label:'셔터'},c:null},begin,down});
