/* 도깨비 씨름: X 연타로 밀고, 도깨비가 기술을 걸면(왼쪽 Z / 오른쪽 C) 빨리 되치기. 두 판 먼저 이기면 승리. */
const KP={idle:'%%K_IDLE%%',push:'%%K_PUSH%%',gasp:'%%K_GASP%%',win:'%%K_WIN%%'},DP={idle:'%%D_IDLE%%',push:'%%D_PUSH%%',tl:'%%D_TL%%',tr:'%%D_TR%%',ouch:'%%D_OUCH%%',down:'%%D_DOWN%%'};
/* per round: dokkaebi push (per s), seconds between tricks, reaction window, round time */
const RD=[{rival:.08,gap:[3,4.2],win:1.25,T:24},{rival:.1,gap:[2.5,3.5],win:1.05,T:24},{rival:.12,gap:[2,2.9],win:.9,T:24}];
const PER=.016,TRICK={z:['왼쪽 다리걸기!','◀ Z'],c:['오른쪽 들배지기!','C ▶']};
let pos,rd,won,lost,tt,trick,tw,rt,phase,nPush;
function R(){return RD[Math.min(rd,RD.length-1)]}
function place(){const c=50+(pos-.5)*44;$('kim').style.left=(c-9)+'%';$('dk').style.left=(c+9)+'%';$('barI').style.width=(pos*100)+'%';G.pos=pos}
function begin(){rd=0;won=0;lost=0;G.won=0;nPush=0;round()}
function round(){pos=.5;phase='wait';G.phase=phase;trick=null;$('arrow').className='';$('kim').src=KP.idle;$('dk').src=DP.idle;place();hud((rd+1)+'판');$('wins').textContent='나 '+won+' : '+lost+' 도깨비';$('tleft').textContent='';
  countdown([(rd+1)+'판','3','2','1','시작!'],()=>{tt=rnd(R().gap);rt=R().T;phase='push';G.phase=phase;$('dk').src=DP.push;keyEl('x').classList.add('hint');if(!Music.on)Music.start(.4,{bass:[98,98,147,98,131,131,147,110]});play(loop)})}
function rnd([a,b]){return a+Math.random()*(b-a)}
function loop(dt){if(phase==='push'){const r=R();pos-=r.rival*(1+.4*(1-rt/r.T))*dt;rt-=dt;tt-=dt;$('tleft').textContent=Math.max(0,rt).toFixed(1)+'초';
    if(tt<=0)startTrick()}
  else if(phase==='trick'){tw-=dt;$('arrow').style.opacity=.5+.5*Math.abs(Math.sin(tw*12));if(tw<=0)trickRes(false,'늦었다!')}
  place();
  if(phase==='push'||phase==='trick'){if(pos>=1)endRound(true);else if(pos<=0)endRound(false);else if(rt<=0)endRound(pos>=.5)}}
function startTrick(){phase='trick';G.phase=phase;trick=Math.random()<.5?'z':'c';G.trick=trick;tw=R().win;const a=$('arrow');a.textContent=TRICK[trick][0]+' '+TRICK[trick][1];a.style.left=trick==='z'?'30%':'70%';a.style.color=trick==='z'?'#ff8a8d':'#6ee7b7';a.className='';void a.offsetWidth;a.className='on';
  $('dk').src=trick==='z'?DP.tl:DP.tr;bump($('dk'));snd.warn();keyEl('x').classList.remove('hint');keyEl(trick).classList.add('big')}
function trickRes(ok,msg){['z','c'].forEach(k=>keyEl(k).classList.remove('big'));$('arrow').className='';trick=null;G.trick=null;
  if(ok){pos+=.15;G.score+=150+Math.round(tw*150);hud();fx(msg||'되치기!',60,40,'#ffe14d');snd.great();shake();$('dk').src=DP.ouch;$('kim').src=KP.push}
  else{pos-=.17;fx(msg||'넘어갈 뻔!',38,40,'#9bd0ff');snd.bad();shake();$('kim').src=KP.gasp;$('dk').src=DP.push}
  phase='push';G.phase=phase;tt=rnd(R().gap);keyEl('x').classList.add('hint');later(()=>{if(phase==='push'){$('dk').src=DP.push;$('kim').src=KP.idle}},450)}
function endRound(win){phase='end';G.phase=phase;keyEl('x').classList.remove('hint');['z','c'].forEach(k=>keyEl(k).classList.remove('big'));$('arrow').className='';$('tleft').textContent='';G.state='roundend';
  if(win){won++;G.won=won;G.score+=500;$('dk').src=DP.down;$('kim').src=KP.win;fx('이겼다!',50,40,'#ffe14d');snd.great()}else{lost++;G.hearts--;$('kim').src=KP.gasp;$('dk').src=DP.idle;fx('밀려났다!',50,40,'#9bd0ff');snd.bad()}
  hud();$('wins').textContent='나 '+won+' : '+lost+' 도깨비';shake();flash();
  if(won>=2)return later(()=>{G.state='play';finish(true,'씨름 '+won+' : '+lost+' · '+G.score+'점','장사 등극!')},1200);
  if(G.hearts<=0)return later(()=>{G.state='play';finish(false,'씨름 '+won+' : '+lost+' · '+G.score+'점',null,'모래판에 누웠다...')},1200);
  rd++;later(()=>{G.state='play';talk(win?'한 판 더! 이번엔 안 봐준다!':'흐흐, 아직 멀었어!',1300,72,8);later(round,900)},1100)}
function down(k){if(G.state!=='play')return;
  if(phase==='push'&&k==='x'){pos+=PER;nPush++;bump($('kim'));if(nPush%2)$('kim').src=KP.push;snd.step();tone(260+pos*400,.04,'square',.05)}
  else if(phase==='trick'){if(k===trick)trickRes(true);else if(k!=='x')trickRes(false,'반대쪽!')}}
Duel({title:'도깨비 씨름',hint:'X 연타로 밀어붙여라! 도깨비가 기술을 걸면 화살표 쪽 키(Z 왼쪽 · C 오른쪽)로 되치기',keys:{z:{icon:'footL',label:'왼쪽 되치기'},x:{icon:'hand',label:'밀기 연타'},c:{icon:'footR',label:'오른쪽 되치기'}},begin,down});
