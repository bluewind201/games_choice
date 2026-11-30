/* 들머리 튜토리얼 3종 연속: ① 신발 끈 묶기(Z 연타) ② 생수 고르기(불 켜진 진열대 Z·X·C) ③ 출발 신호("출발!"에만 X) */
const KP={idle:'%%K_IDLE%%',crouch:'%%K_CROUCH%%',point:'%%K_POINT%%',win:'%%K_WIN%%'},DP={smug:'%%D_SMUG%%',bottle:'%%D_BOTTLE%%',flag:'%%D_FLAG%%',shock:'%%D_SHOCK%%'};
const KEYS=['z','x','c'],SX=[25.2,50.6,81.1],NEED=36,T1=6,NSIG=5,PICKS=[1.2,1.05,.95,.85,.78,.72,.66,.6,.56,.52],FAKES=['출… 근!','출… 장!','출… 발냄새!','출… 석 체크!','출… 구는 저쪽!'];
let stg,t,cnt,pi,lit,pT,go,goT,sig,phase;
function setKeys(spec){KEYS.forEach(k=>{const e=keyEl(k),s=spec[k];e.classList.toggle('off',!s);e.innerHTML=(s?ICONS[s]:'')+'<small>'+LBL[k]+'</small>'})}
function setPhase(p){phase=p;G.phase=p}
function title(s,sub,next){setPhase('wait');$('word').textContent='';say(s,'#ffe14d');snd.slam();flash();talk(sub,1500,50,62);later(()=>{$('count').textContent='';next()},1500)}
function s1(){stg=1;G.stage=1;$('stageT').textContent='1/3';$('game').classList.remove('pick');setKeys({z:'shoe'});$('kim').src=KP.crouch;$('dm').src=DP.smug;
  title('신발 끈 묶기!','Z를 연타해서 끈을 꽉 묶어라',()=>{cnt=0;t=T1;$('gauge').style.display='block';$('gI').style.width='0';keyEl('z').classList.add('hint');setPhase('mash')})}
function s2(){stg=2;G.stage=2;$('stageT').textContent='2/3';$('gauge').style.display='none';keyEl('z').classList.remove('hint');$('game').classList.add('pick');setKeys({z:'bottle',x:'bottle',c:'bottle'});$('kim').src=KP.idle;$('dm').src=DP.bottle;
  title('생수 고르기!','불이 켜진 진열대를 빨리 눌러라',()=>{pi=0;nextPick()})}
function nextPick(){[0,1,2].forEach(i=>{$('l'+i).classList.remove('on');$('h'+i).className='shelf'});if(pi>=PICKS.length){later(s3,500);setPhase('wait');return}
  setPhase('wait');later(()=>{if(G.state!=='play')return;let n;do{n=Math.floor(Math.random()*3)}while(n===lit);lit=n;G.lit=lit;$('l'+lit).classList.add('on');$('h'+lit).classList.add('on');snd.tick();pT=PICKS[pi];$('kim').src=KP.point;setPhase('pick')},350+Math.random()*450)}
function s3(){stg=3;G.stage=3;$('stageT').textContent='3/3';$('game').classList.remove('pick');[0,1,2].forEach(i=>{$('l'+i).classList.remove('on');$('h'+i).className='shelf'});setKeys({x:'cheer'});$('kim').src=KP.idle;$('dm').src=DP.smug;
  title('출발 신호!','"출발!"이 나올 때만 X를 눌러라',()=>{sig=0;nextSig()})}
function word(s,col){const w=$('word');w.textContent=s;w.style.color=col||'#fff';w.classList.remove('pop');void w.offsetWidth;w.classList.add('pop')}
function nextSig(){if(sig>=NSIG){$('word').textContent='';$('kim').src=KP.win;$('dm').src=DP.shock;setPhase('wait');finale({type:'single',key:'x',title:'마지막은 연타 결판!',sub:'X를 마구 연타해서 덕만 씨를 밀어내라!',icon:'cheer',rival:.125,win:'밀어냈다!'},()=>'시험 3종과 연타 결판 통과 · '+G.score+'점','통과!','탈락...');return}
  setPhase('wait');$('dm').src=DP.smug;word('');later(()=>{if(G.state!=='play')return;const fake=Math.random()<.55&&G.fakeRun<2;
    if(fake){G.fakeRun++;word('출…');snd.tick();later(()=>{if(G.state!=='play')return;word(FAKES[Math.floor(Math.random()*FAKES.length)],'#9bd0ff');$('dm').src=DP.smug;bump($('dm'));tone(300,.15,'square',.1);go=false;goT=.9;setPhase('sig')},500)}
    else{G.fakeRun=0;word('출…');snd.tick();later(()=>{if(G.state!=='play')return;word('출발!','#ffe14d');$('dm').src=DP.flag;bump($('dm'));snd.warn();go=true;goT=Math.max(.42,.75-sig*.07);setPhase('sig')},500)}},600+Math.random()*900)}
function hurt(msg,x,y,after){G.hearts--;hud();fx(msg,x,y,'#ff6b6b',false);snd.bad();shake();if(G.hearts<=0){setPhase('wait');later(()=>finish(false,stg+'번째 시험에서 탈락 · '+G.score+'점',null,'탈락...'),600)}else after()}
function begin(){G.fakeRun=0;lit=-1;$('gauge').style.display='none';$('word').textContent='';[0,1,2].forEach(i=>{$('l'+i).classList.remove('on');$('h'+i).className='shelf'});$('kim').src=KP.idle;$('dm').src=DP.smug;setPhase('wait');setKeys({z:'shoe',x:'cheer',c:'bottle'});
  countdown(['준비','시험 시작!'],()=>{Music.start(.42,{bass:[110,110,165,110,147,147,165,131],tune:[440,0,523,587,659,0,587,523,494,0,587,659,784,0,659,587]});play(loop);s1()})}
function loop(dt){G.go=go;
  if(phase==='mash'){t-=dt;$('gT').textContent=Math.max(0,t).toFixed(1)+'초';if(t<=0){setPhase('wait');hurt('끈이 풀렸다!',36,50,()=>later(s2,700))}}
  else if(phase==='pick'){pT-=dt;if(pT<=0){setPhase('wait');$('h'+lit).className='shelf no';hurt('늦었다!',SX[lit],46,()=>{pi++;later(nextPick,500)})}}
  else if(phase==='sig'){goT-=dt;if(goT<=0){setPhase('wait');if(go){hurt('놓쳤다!',50,44,()=>later(nextSig,500))}else{G.score+=50;hud();later(nextSig,200)}}}}
function down(k){if(G.state!=='play')return;
  if(phase==='mash'&&k==='z'){cnt++;$('gI').style.width=Math.min(100,cnt/NEED*100)+'%';bump($('kim'));snd.step();if(cnt>=NEED){setPhase('wait');G.score+=300+Math.round(t*50);hud();fx('꽉 묶었다!',36,46,'#ffe14d');snd.great();$('kim').src=KP.win;$('dm').src=DP.shock;later(s2,900)}}
  else if(phase==='pick'){const i=KEYS.indexOf(k);setPhase('wait');if(i===lit){G.score+=100+Math.round(pT*100);hud();$('h'+i).className='shelf ok';fx('딩동!',SX[i],46,'#3ddc84');snd.ok();pi++;later(nextPick,350)}else{$('h'+i).className='shelf no';hurt('거기 아니야!',SX[i],46,()=>{pi++;later(nextPick,500)})}}
  else if(phase==='sig'&&k==='x'){setPhase('wait');if(go){sig++;G.score+=200+Math.round(goT*300);hud();fx('출발!',36,46,'#ffe14d');snd.great();$('kim').src=KP.win;bump($('kim'));$('dm').src=DP.shock;later(()=>{$('kim').src=KP.idle;nextSig()},800)}else{$('dm').src=DP.smug;hurt('속았지!',50,44,()=>later(nextSig,600))}}
  else if(phase==="wait"&&stg===3&&k==='x'&&$('word').textContent==='출…'){hurt('성급해!',50,44,()=>{})}}
Duel({title:'덕만 씨의 시험',hint:'세 가지 시험을 연달아! 화면 지시를 따라라',keys:{z:{icon:'shoe',label:'끈 묶기'},x:{icon:'cheer',label:'출발 신호'},c:{icon:'bottle',label:'생수 고르기'}},begin,down});
