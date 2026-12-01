/* 3-6 떡 던지기: 호랑이 등산객이 바위 뒤에서 올라온다. 노란 고리가 줄어들어 호랑이에 딱 맞을 때 그 자리 키로 떡을 던진다. 박자를 놓치면 호랑이가 화낸다. 떡은 한정. */
const TG={beg:'%%T_BEG%%',eat:'%%T_EAT%%',angry:'%%T_ANGRY%%'},TT='%%TTEOK%%',LX=[19,50,81.5],KEYS=['z','x','c'],HITW=.17;
/* patterns per stage: beat steps, each a string of lanes ('' = rest, '02' = two at once) */
const ST=[{T:.62,p:['0','','1','','2','','1','','0','','2','','1','','0','2']},{T:.54,p:['0','1','2','','2','1','0','','1','','02','','1','0','2','1']},{T:.47,p:['0','2','1','','02','','1','1','','0','12','','2','0','1','02','','1']},{T:.41,p:['1','0','2','1','','02','1','','01','2','','12','0','','0','1','2','1','02','1']}];
let ev,t,si,fed,stock,evI,stT0;
function build(){ev=[];let tm=1.2;si=0;ST.forEach((S,s)=>{S.p.forEach(c=>{[...c].forEach(l=>ev.push({t:tm,lane:+l,s,lead:S.T*2}));tm+=S.T});tm+=1.6;ev.push({t:tm-1.5,mark:s+1})})}
function tg(i,p){$('t'+i).src=TG[p]}
function throwAt(i){const e=document.createElement('img');e.className='fly';e.src=TT;$('game').appendChild(e);const t0=performance.now();const f=()=>{const p=Math.min(1,(performance.now()-t0)/160);e.style.left=(10+(LX[i]-10)*p)+'%';e.style.top=(78+(52-78)*p-Math.sin(p*Math.PI)*14)+'%';p<1?requestAnimationFrame(f):e.remove()};f()}
function begin(){build();t=0;fed=0;stock=ev.filter(e=>e.lane!=null).length+10;evI=0;[0,1,2].forEach(i=>{$('t'+i).classList.remove('up','eat','mad');tg(i,'beg');$('r'+i).style.opacity=0});$('stN').textContent=stock;G.ev=ev;G.t=0;hud('1단계');countdown(['준비','시작!'],()=>{Music.start(ST[0].T/2,{tune:[392,0,523,0,587,0,523,0,659,0,587,0,523,0,440,0]});play(loop)})}
function lose(msg){G.state='ending';later(()=>finish(false,'호랑이 '+fed+'마리 달램 · '+G.score+'점',null,msg),500)}
function loop(dt){t+=dt;G.t=t;const live={};
  for(const e of ev){if(e.mark){if(!e.done&&t>=e.t){e.done=1;if(e.mark<ST.length){hud((e.mark+1)+'단계');Music.T=ST[e.mark].T/2;if(G.hearts<3){G.hearts++;hud()}}}continue}
    if(e.done)continue;const d=e.t-t;
    if(d<e.lead&&!e.up){e.up=1;tg(e.lane,'beg');$('t'+e.lane).classList.remove('eat','mad');$('t'+e.lane).classList.add('up');snd.tick()}
    if(e.up){live[e.lane]=Math.max(live[e.lane]||0,0)+1;const r=$('r'+e.lane),k=Math.max(0,d/e.lead);r.style.opacity=d>-HITW?1-k*.5:0;r.style.transform='translate(-50%,-50%) scale('+(1+k*1.3)+')';r.style.borderColor=Math.abs(d)<HITW?'#3ddc84':'#ffe14d'}
    if(d<-HITW){e.done=1;G.hearts--;hud();tg(e.lane,'angry');const el=$('t'+e.lane);el.classList.add('mad');fx('어흥! 떡 안 줘?',LX[e.lane],36,'#ff8a8a');shake();snd.bad();$('r'+e.lane).style.opacity=0;const L=e.lane;later(()=>{if(!ev.some(q=>q.lane===L&&q.up&&!q.done))$('t'+L).classList.remove('up','mad')},420);if(G.hearts<=0){lose('호랑이한테 쫓겨났다...');return}}}
  if(ev.every(e=>e.done)&&G.state==='play'){finish(true,'호랑이 '+fed+'마리 달램 · '+G.score+'점','고개 통과!')}}
function down(k){if(G.state!=='play')return;const i=KEYS.indexOf(k);if(stock<=0){snd.wrong();return}stock--;$('stN').textContent=stock;throwAt(i);
  const e=ev.filter(q=>q.lane===i&&!q.done&&q.up&&Math.abs(q.t-t)<=HITW).sort((a,b)=>a.t-b.t)[0];
  if(e){e.done=1;fed++;const d=Math.abs(e.t-t),perf=d<.07;G.score+=perf?150:100;hud();later(()=>{tg(i,'eat');const el=$('t'+i);el.classList.remove('eat');void el.offsetWidth;el.classList.add('eat')},150);fx(perf?'꿀떡!':'냠!',LX[i],36,perf?'#ffe14d':'#fff',false);perf?snd.great():snd.ok();$('r'+i).style.opacity=0;later(()=>{if(!ev.some(q=>q.lane===i&&q.up&&!q.done))$('t'+i).classList.remove('up','eat')},480)}
  else{snd.step();fx('아까운 떡...',LX[i],60,'#ddd',false);if(stock<=0&&ev.some(q=>q.lane!=null&&!q.done)){lose('떡이 다 떨어졌다...')}}}
Duel({title:'떡 던지기',hint:'고리가 호랑이에 딱 맞을 때 떡 던지기! 헛던지면 떡이 모자라요',keys:{z:{icon:'stone',label:'왼쪽'},x:{icon:'stone',label:'가운데'},c:{icon:'stone',label:'오른쪽'}},begin,down});
