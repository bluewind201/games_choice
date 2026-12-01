/* 2-1 물수제비: Z로 각도, X로 힘을 멈춰 돌을 던진다. 세 번 던져 아저씨보다 많이 튀기면 승리. 아저씨는 마지막에 도끼를 던져 버린다(2-5로 이어짐). */
const KP={idle:'%%K_IDLE%%',thr:'%%K_THROW%%',win:'%%K_WIN%%'},WP={proud:'%%W_PROUD%%',thr:'%%W_THROW%%',shock:'%%W_SHOCK%%',laugh:'%%W_LAUGH%%'};
const ROUNDS=[{npc:7,aT:1.2,pT:.8},{npc:9,aT:1.0,pT:.68},{npc:10,aT:.85,pT:.58},{npc:12,aT:.74,pT:.5},{npc:-1,aT:.66,pT:.45}],NR=ROUNDS.length,WIND=1.6;
let rd,phase,t,ang,pw,mine,his,fl,wn,qn;
const WY=70;
function board(){$('bW').textContent='아저씨 '+his;$('bK').textContent='나 '+mine}
function ring(x,y){const r=document.createElement('div');r.className='ring';r.style.left=x+'%';r.style.top=y+'%';$('game').appendChild(r);setTimeout(()=>r.remove(),520)}
function num(n,x,y,c){const d=document.createElement('div');d.className='num out';d.textContent=n;d.style.left=x+'%';d.style.top=y+'%';d.style.color=c||'#fff';$('game').appendChild(d);setTimeout(()=>d.remove(),620)}
function turn(who){$('kim').classList.toggle('dim',who!=='k');$('wd').classList.toggle('dim',who!=='w')}
/* fl: flight of the stone as a list of hops */
function launch(who,n,axe){const x0=who==='k'?27:13,y0=who==='k'?58:54;const st=$('stone');st.className=axe?'axe':'';st.innerHTML=axe?ICONS.axe:ICONS.stone;st.style.display='block';
  const hops=[];let x=x0,gap=axe?16:Math.min(15,(92-x0)/(n*.62+1.2));const first=axe?20:gap*1.5;hops.push({x0:x,y0:y0,x1:x+first,h:axe?22:6,d:axe?.7:.32});x+=first;
  for(let i=0;i<n;i++){const g=gap*Math.pow(.9,i);hops.push({x0:x,y0:WY,x1:x+g,h:5*Math.pow(.86,i)+1,d:.26*Math.pow(.95,i)+.06});x+=g}
  fl={who,n,axe,hops,i:0,t:0,cnt:0};phase='fly';snd.whoosh()}
function flyStep(dt){const h=fl.hops[fl.i];fl.t+=dt;const p=Math.min(1,fl.t/h.d),x=h.x0+(h.x1-h.x0)*p,yb=h.y0+(WY-h.y0)*p,y=yb-Math.sin(p*Math.PI)*h.h,st=$('stone');st.style.left=x+'%';st.style.top=y+'%';st.style.transform='translate(-50%,-50%) rotate('+(fl.axe?fl.t*700:0)+'deg)';
  if(p<1)return;fl.i++;fl.t=0;
  if(fl.i<fl.hops.length){fl.cnt++;ring(h.x1,WY);num(fl.cnt,h.x1,WY-6,fl.who==='k'?'#ffe14d':'#fff');snd.splash();tone(500+fl.cnt*70,.08,'triangle',.14);return}
  ring(h.x1,WY);snd.splash();tone(140,.25,'sine',.3,60);st.style.display='none';landed()}
function landed(){const n=fl.n;
  if(fl.who==='w'){if(fl.axe){$('wd').src=WP.shock;bump($('wd'),'ouch');fx('풍덩!',fl.hops[0].x1,58,'#9bd0ff');shake();say('도끼를 던졌다!','#fff');later(()=>{$('count').textContent=''},1100);phase='wait';later(()=>startAngle(),1500)}
    else{his+=n;board();$('wd').src=WP.laugh;bump($('wd'));say(n+'번!','#fff');later(()=>{$('count').textContent=''},800);phase='wait';later(()=>startAngle(),1100)}}
  else{mine+=n;G.score=mine*100;hud();board();const good=n>=9;$('kim').src=good?KP.win:KP.idle;if(good){bump($('kim'));snd.great()}say(n?n+'번!':'퐁당...',n>=9?'#ffe14d':'#fff');later(()=>{$('count').textContent=''},800);phase='wait';
    later(()=>{rd++;if(rd>=ROUNDS.length){const win=mine>his;$('kim').src=win?KP.win:KP.idle;if(!win)$('wd').src=WP.laugh;finish(win,'나 '+mine+'번 · 아저씨 '+his+'번 · '+G.score+'점','이겼다!',mine===his?'비겼다...':'졌다...')}else npcTurn()},1200)}}
function npcTurn(){G.round=rd;hud((rd+1)+'/'+NR+'번째');turn('w');$('kim').src=KP.idle;$('wd').src=WP.proud;phase='wait';G.phase=phase;later(()=>{$('wd').src=WP.thr;bump($('wd'));const r=ROUNDS[rd];if(r.npc<0)launch('w',0,true);else launch('w',r.npc+(Math.random()<.5?0:1)-(Math.random()<.3?1:0),false)},700)}
function startAngle(){turn('k');if(rd<NR-1)$('wd').src=WP.proud;$('kim').src=KP.idle;phase='angle';t=0;$('dial').style.display='block';$('pow').style.display='none';keyEl('z').classList.add('hint');keyEl('x').classList.remove('hint')}
function begin(){rd=0;mine=0;his=0;board();$('kim').src=KP.idle;$('wd').src=WP.proud;$('dial').style.display='none';$('pow').style.display='none';$('wind').style.display='none';$('stone').style.display='none';['z','x','c'].forEach(k=>keyEl(k).classList.remove('hint'));phase='wait';
  countdown(['준비','던져라!'],()=>{Music.start(.5,{bass:[98,98,147,98,131,131,147,110],tune:[392,0,494,0,587,494,0,392,440,0,523,0,659,523,0,440]});play(loop);npcTurn()})}
function loop(dt){G.phase=phase;const r=ROUNDS[Math.min(rd,NR-1)];
  if(phase==='angle'){t+=dt;ang=40-40*Math.cos(t/r.aT*Math.PI*2);G.ang=ang;$('needle').style.transform='rotate('+(-ang)+'deg)'}
  else if(phase==='power'){t+=dt;pw=.5-.5*Math.cos(t/r.pT*Math.PI*2);G.pw=pw;$('mark').style.bottom=(pw*100)+'%'}
  else if(phase==='wind'){t+=dt;$('windI').style.width=Math.min(100,wn/16*100)+'%';if(t>=WIND){const bonus=Math.min(4,Math.floor(wn/4));$('wind').style.display='none';keyEl('c').classList.remove('hint');$('count').textContent='';if(bonus)fx('팔 힘 +'+bonus,34,30,'#ffe14d',false);$('kim').src=KP.thr;bump($('kim'));launch('k',qn+bonus,false)}}
  else if(phase==='fly')flyStep(dt)}
function quality(){const qa=Math.max(0,1-Math.max(0,Math.abs(ang-21)-6)/26),qp=pw>.905?.25:Math.max(0,1-Math.max(0,Math.abs(pw-.81)-.05)/.5);return{qa,qp,n:Math.round(10*qa*qp)}}
function down(k){if(G.state!=='play')return;
  if(phase==='angle'&&k==='z'){phase='power';t=0;snd.tick();$('pow').style.display='block';keyEl('z').classList.remove('hint');keyEl('x').classList.add('hint');const ok=Math.abs(ang-21)<=11;fx(ok?'좋은 각도!':ang>32?'너무 높아!':'너무 낮아!',34,34,ok?'#3ddc84':'#fff',false)}
  else if(phase==='power'&&k==='x'){const q=quality();keyEl('x').classList.remove('hint');$('dial').style.display='none';$('pow').style.display='none';if(pw>.905)fx('너무 셌다!',34,30,'#ff6b6b',false);if(q.n<=0){$('kim').src=KP.thr;bump($('kim'));launch('k',0,false);return}
    qn=q.n;wn=0;t=0;phase='wind';G.phase=phase;$('wind').style.display='block';$('windI').style.width='0';keyEl('c').classList.add('hint');talk('팔을 돌려라! C 연타!',1300,34,14);snd.warn()}
  else if(phase==='wind'&&k==='c'){wn++;bump($('kim'));snd.step();tone(300+wn*30,.04,'square',.05)}}
Duel({title:'물수제비',hint:'각도와 힘을 맞추고, 연타로 팔을 돌려 던져라!',keys:{z:{icon:'stone',label:'각도 멈춤'},x:{icon:'hand',label:'힘 멈춤'},c:{icon:'cheer',label:'팔 돌리기 연타'}},begin,down});
