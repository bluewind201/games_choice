/* 3-3 계단 오르기 경주: Z·C를 번갈아 눌러 한 칸씩 오른다. 누를수록 숨이 차고, 숨이 가득 차면 헐떡이며 멈춘다. X는 심호흡. 아저씨는 앞서가다 낮잠을 잔다(토끼와 거북이). */
const KP={idle:'%%K_IDLE%%',climb:'%%K_CLIMB%%',gasp:'%%K_GASP%%',breath:'%%K_BREATH%%',win:'%%K_WIN%%'},CP={proud:'%%C_PROUD%%',run:'%%C_RUN%%',nap:'%%C_NAP%%',shock:'%%C_SHOCK%%'};
const STEPS=120,STAGE=40,A=[14,104],B=[86,24.5],SPD=[3.2,3.6,4.1],NAPAT=[18,62,100],NAPLEN=[5,4.2,3],COST=[.085,.1,.115];
let ks,cs,last,lock,breath,cnap,napI,cAcc,lvl,cPose,kPose,woke;
function at(p,lane){const u=(p-.34*p*p)/.66,s=1-.66*p;return [A[0]+(B[0]-A[0])*u+lane*7.5*s,A[1]+(B[1]-A[1])*u+lane*3.2*s,s]}
function put(id,p,lane){const [x,y,s]=at(p,lane),e=$(id);e.style.left=x+'%';e.style.top=y+'%';e.style.height=(52*s)+'%';e.style.zIndex=Math.round(100-p*60+(lane>0?2:0));return [x,y,s]}
function kp(p){if(kPose!==p){kPose=p;$('kim').src=KP[p]}}function cp(p){if(cPose!==p){cPose=p;$('cb').src=CP[p]}}
function hop(id){const e=$(id);e.classList.remove('hop','wob');void e.offsetWidth;e.classList.add('hop')}
function dust(x,y){const d=document.createElement('div');d.className='dust';d.style.left=x+'%';d.style.top=y+'%';$('game').appendChild(d);setTimeout(()=>d.remove(),420)}
function draw(){const k=put('kim',ks/STEPS,1),c=put('cb',cs/STEPS,-1);$('lv').style.height=Math.min(100,breath*100)+'%';$('lung').classList.toggle('hot',breath>.8);
  $('tK').style.left=(ks/STEPS*100)+'%';$('tC').style.left=(cs/STEPS*100)+'%';$('bK').textContent='나 '+Math.floor(ks)+'칸';$('bC').textContent='아저씨 '+Math.floor(cs)+'칸';
  const z=$('zz');z.style.display=cnap>0&&!woke?'block':'none';z.style.left=(c[0]+4*c[2])+'%';z.style.top=(c[1]-34*c[2])+'%';return k}
function begin(){ks=0;cs=0;last='';lock=0;breath=0;cnap=0;napI=0;cAcc=0;lvl=0;kPose=cPose='';woke=0;G.ks=0;G.cs=0;G.breath=0;G.lock=0;G.last='';G.nap=0;kp('idle');cp('proud');draw();
  hud('1단계');countdown(['준비','시작!'],()=>{Music.start(.4,{tune:[523,659,784,659,587,698,880,698,523,659,784,1047,880,784,659,587]});kp('climb');cp('run');play(loop)})}
function end(win){G.state='ending';if(win){G.score+=Math.round((STEPS-cs)*40)+G.hearts*100;kp('win');cp('shock');later(()=>finish(true,'아저씨보다 '+Math.max(1,Math.round(STEPS-cs))+'칸 먼저 도착 · '+G.score+'점','추월 성공!'),700)}
  else{kp('gasp');cp('proud');later(()=>finish(false,'정자까지 '+Math.round(STEPS-ks)+'칸 남았어요 · '+G.score+'점',null,'체면만 세워 줬다...'),700)}}
function loop(dt){
  if(lock>0){lock-=dt;if(lock<=0&&G.state==='play')kp('climb')}
  breath=Math.max(0,breath-dt*(kPose==='breath'?.75:.2));
  /* rival */
  if(cnap>0){cnap-=dt;if(ks>cs+.5&&!woke&&cnap>.5){woke=1;cnap=Math.min(cnap,.5);cp('shock');fx('어? 언제 지나갔어!',62,30,'#c8f03c',false);snd.wrong()}if(cnap<=0){cp('run');woke=0}}
  else{cAcc+=dt*SPD[lvl]*(cs>ks+10?.8:1);while(cAcc>=1){cAcc-=1;cs++;hop('cb');if(napI<NAPAT.length&&cs>=NAPAT[napI]){cnap=NAPLEN[napI];napI++;cp('nap');talk('잠깐 눈 좀 붙여도 이기겠네~',1300);break}}}
  G.ks=ks;G.cs=cs;G.breath=breath;G.lock=lock;G.nap=cnap;
  const st=Math.min(2,Math.floor(Math.max(ks,cs)/STAGE));if(st>lvl){lvl=st;hud((lvl+1)+'단계');Music.T=[.4,.34,.29][lvl];talk(['','계단이 가팔라진다!','정자가 보인다! 마지막이다!'][lvl],1300)}
  draw();if(cs>=STEPS&&G.state==='play')end(false)}
function down(k){if(G.state!=='play')return;
  if(k==='x'){if(lock>0&&kPose==='gasp')return;lock=.55;kp('breath');snd.ok();fx('후우~',26,52,'#9bd0ff',false);return}
  if(lock>0){snd.step();return}
  if(k===last){lock=.4;const e=$('kim');e.classList.remove('hop','wob');void e.offsetWidth;e.classList.add('wob');fx('발이 꼬였다!',30,50,'#ff8a8a',false);snd.wrong();return}
  last=k;G.last=k;ks++;G.score+=10;breath+=COST[lvl];hop('kim');snd.step();const p=draw();dust(p[0]-2*p[2],p[1]-1);hud();
  if(ks>=STEPS){end(true);return}
  if(breath>=1){breath=.5;lock=1.5;kp('gasp');G.hearts=Math.max(1,G.hearts-1);hud();fx('헉헉... 숨이 차!',30,46,'#ff6b6b');shake();snd.bad()}
  else if(breath>.8&&Math.random()<.3)fx('X로 심호흡!',16,40,'#ffe14d',false)}
Duel({title:'계단 오르기 경주',hint:'Z·C 번갈아 오르고, 숨이 차면 X로 심호흡!',keys:{z:{icon:'footL',label:'왼발'},x:{icon:'cheer',label:'심호흡'},c:{icon:'footR',label:'오른발'}},begin,down});
