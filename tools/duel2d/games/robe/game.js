/* 2-6 날개옷 찾기: 날개옷이 바위 뒤에서 잠깐씩 고개를 내민다. 마지막으로 숨은 바위를 Z·X·C로 고른다. 도토는 방해꾼. */
const KP={idle:'%%K_IDLE%%',point:'%%K_POINT%%',win:'%%K_WIN%%'},FP={watch:'%%F_WATCH%%',listen:'%%F_LISTEN%%',joy:'%%F_JOY%%'},DOTO='%%DOTO%%';
const KEYS=['z','x','c'],RX=[29.8,50.4,71],ROUNDS=[{n:4,show:.5,gap:.24,decoy:.3},{n:5,show:.42,gap:.2,decoy:.4},{n:6,show:.36,gap:.18,decoy:.45},{n:7,show:.31,gap:.16,decoy:.45},{n:8,show:.27,gap:.14,decoy:.5},{n:9,show:.24,gap:.12,decoy:.5}],NEED=5;
let rd,found,ans,phase;
const ROBE='<div class="robe">'+ICONS.cloth+'</div>',DIMG='<img src="'+DOTO+'" alt="">';
function setPhase(p){phase=p;G.phase=p;G.ans=ans}
function pop(i,html,ms){const e=$('p'+i);e.className='peek';e.innerHTML=html;void e.offsetWidth;e.classList.add('up');if(ms)later(()=>e.classList.remove('up'),ms)}
function round(){const r=ROUNDS[Math.min(rd,ROUNDS.length-1)];G.round=rd;hud((rd+1)+'번째');setPhase('watch');$('kim').src=KP.idle;$('fy').src=FP.listen;KEYS.forEach(k=>keyEl(k).classList.add('off'));[0,1,2].forEach(i=>{$('p'+i).className='peek'});
  const ev=[];let last=-1,robeAt=-1;for(let i=0;i<r.n;i++){let at;do{at=Math.floor(Math.random()*3)}while(at===last);last=at;const robe=i===0||Math.random()>r.decoy;if(robe)robeAt=at;ev.push({at,robe})}
  if(ev.filter(e=>e.robe).length<2){ev[ev.length-2].robe=true}robeAt=-1;ev.forEach(e=>{if(e.robe)robeAt=e.at});ans=robeAt;G.ans=ans;
  talk('잘 봐!',700);const step=(r.show+r.gap)*1000;
  ev.forEach((e,i)=>later(()=>{if(G.state!=='play')return;pop(e.at,e.robe?ROBE:DIMG,r.show*1000);e.robe?tone(880,.1,'sine',.15):snd.tick()},900+i*step));
  later(()=>{if(G.state!=='play')return;setPhase('pick');KEYS.forEach(k=>keyEl(k).classList.remove('off'));$('kim').src=KP.point;talk('어느 바위?',900);snd.warn()},900+ev.length*step+150)}
function begin(){rd=0;found=0;ans=-1;$('found').textContent='날개옷 0/'+NEED;$('kim').src=KP.idle;$('fy').src=FP.watch;setPhase('wait');KEYS.forEach(k=>keyEl(k).classList.add('off'));
  countdown(['준비','찾아라!'],()=>{Music.start(.46,{bass:[131,131,196,131,175,175,196,165],tune:[523,0,0,659,0,523,0,0,587,0,0,698,0,587,0,0]});play(()=>{});round()})}
function down(k){if(G.state!=='play'||phase!=='pick')return;const i=KEYS.indexOf(k);setPhase('wait');
  if(i===ans){found++;G.score+=300+rd*100;hud();$('found').textContent='날개옷 '+found+'/'+NEED;pop(i,ROBE,0);later(()=>$('p'+i).classList.add('fly'),450);fx('찾았다!',RX[i],40,'#ffe14d');snd.great();$('fy').src=FP.joy;bump($('fy'));$('kim').src=KP.win;bump($('kim'));
    later(()=>{rd++;if(found>=NEED)finale({type:'alt',title:'날개옷 줄다리기!',sub:'Z와 C를 번갈아 연타해서 도토에게서 뺏어라!',icon:'cloth',rival:.15,rimg:DOTO,win:'뺏었다!'},()=>'날개옷 '+NEED+'벌 찾음 · '+G.score+'점','막차 탑승!','지각이다...');else round()},1500)}
  else{G.hearts--;hud();pop(i,DIMG,900);pop(ans,ROBE,900);fx('여긴 내 집이야!',RX[i],36,'#ff6b6b',false);snd.bad();shake();$('fy').src=FP.watch;bump($('fy'),'ouch');$('kim').src=KP.idle;
    later(()=>{if(G.hearts<=0)finish(false,'찾은 날개옷 '+found+'벌 · '+G.score+'점',null,'지각이다...');else{rd++;round()}},1500)}}
Duel({title:'날개옷 찾기',hint:'날개옷이 마지막으로 숨은 바위를 골라라!',keys:{z:{icon:'cloth',label:'왼쪽 바위'},x:{icon:'cloth',label:'가운데 바위'},c:{icon:'cloth',label:'오른쪽 바위'}},begin,down});
