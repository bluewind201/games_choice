/* 3-4 등산객 비켜주기: 좁은 길에서 내려오는 사람을 보고 Z=왼쪽, X=가운데 멈춤, C=오른쪽으로 비킨다. 빈 자리는 늘 한 곳뿐이다. */
const IM={lady:'%%H_LADY%%',run:'%%H_RUN%%',group:'%%H_GROUP%%',gramps:'%%H_GRAMPS%%'},KX=[33,50,67],VP=[50,47];
/* kinds: lady/gramps take one lane; group takes two side by side; runner zigzags between the two sides, so only the centre is safe */
const STAGES=[{n:8,t:2.6,gap:2.3,kinds:['lady','gramps','lady']},{n:10,t:2.1,gap:1.8,kinds:['lady','group','gramps','group']},{n:12,t:1.7,gap:1.45,kinds:['group','run','lady','group','run']},{n:14,t:1.4,gap:1.2,kinds:['group','run','group','lady','run']}];
let hs,st,left,spT,lane,passed,id,lastSafe;
function setLane(l){lane=l;G.lane=l;$('kim').style.left=KX[l]+'%';[...$('lanes').children].forEach((e,i)=>e.classList.toggle('on',i===l))}
function spawn(){const S=STAGES[st],k=S.kinds[Math.floor(Math.random()*S.kinds.length)];let occ,safe;
  if(k==='run'){occ=[0,2]}else if(k==='group'){occ=Math.random()<.5?[0,1]:[1,2]}else{/* single: two singles come together so one lane stays free */const f=Math.floor(Math.random()*3);occ=[0,1,2].filter(i=>i!==f)}
  safe=[0,1,2].find(i=>!occ.includes(i));if(safe===lastSafe&&Math.random()<.7){return spawn()}lastSafe=safe;
  const mk=(kind,lanes,zig)=>{const e=document.createElement('img');e.className='hk';e.src=IM[kind];$('hk').appendChild(e);return {e,kind,lanes,zig}};
  const parts=k==='run'?[mk('run',[0,2],1)]:k==='group'?[mk('group',occ,0)]:occ.map((l,i)=>mk(i?(k==='lady'?'gramps':'lady'):k,[l],0));
  hs.push({id:id++,p:0,T:S.t,occ,safe,parts,k})}
function begin(){$('hk').innerHTML='';hs=[];G.hs=hs;st=0;left=STAGES[0].n;spT=.8;passed=0;id=0;lastSafe=-1;setLane(1);hud('1단계');countdown(['준비','시작!'],()=>{Music.start(.42,{tune:[523,587,659,523,659,698,784,0,784,698,659,587,523,0,392,0]});play(loop)})}
function loop(dt,now){
  for(const h of hs){h.p+=dt/h.T;const p=Math.min(1.15,h.p),s=.12+.88*p*p;
    h.parts.forEach(q=>{let cx=q.lanes.reduce((a,l)=>a+KX[l],0)/q.lanes.length;if(q.zig)cx=50+17*Math.sin(now/170);const x=VP[0]+(cx-VP[0])*s,y=VP[1]+(100-VP[1])*s;q.e.style.left=x+'%';q.e.style.top=y+'%';q.e.style.height=(q.kind==="group"?44:48)*s+'%';q.e.style.zIndex=Math.round(10+p*40);q.e.style.opacity=p>1?Math.max(0,1-(p-1)*7):1});
    if(!h.done&&h.p>=.93){h.done=1;if(h.occ.includes(lane)){G.hearts--;hud();fx(h.k==='run'?'쿵! 급한 분이었다!':'쿵! 죄송합니다!',KX[lane],70,'#ff8a8a');shake();snd.bad();const k=$('kim');k.classList.remove('hit');void k.offsetWidth;k.classList.add('hit')}else{passed++;G.score+=100+st*20;fx(['실례합니다~','먼저 가세요~','안녕하세요~'][passed%3],KX[lane],66,'#ffe14d',false);snd.ok();hud()}}
    if(h.p>1.15){h.parts.forEach(q=>q.e.remove());h.dead=1}}
  hs=hs.filter(h=>!h.dead);G.hs=hs;
  if(G.hearts<=0){G.state='ending';later(()=>finish(false,passed+'팀과 인사 · '+G.score+'점',null,'민폐 등산객...'),400);return}
  if(left>0){spT-=dt;if(spT<=0){spawn();left--;spT=STAGES[st].gap*(.85+Math.random()*.3)}}
  else if(!hs.length){if(st===STAGES.length-1){finish(true,passed+'팀과 인사 · '+G.score+'점','매너 등산객!');return}st++;left=STAGES[st].n;spT=1.2;hud((st+1)+'단계');Music.T=[.42,.38,.34,.3][st];talk(['','단체 손님이 내려온다!','급한 사람은 가운데서 멈춰서 보내기!','하산 시간이다! 정신 바짝!'][st],1400)}}
function down(k){if(G.state!=='play')return;setLane(k==='z'?0:k==='x'?1:2);snd.step()}
Duel({title:'등산객 비켜주기',hint:'빈 자리로 비키기! Z 왼쪽 · X 가운데 멈춤 · C 오른쪽',keys:{z:{icon:'footL',label:'왼쪽'},x:{icon:'stop',label:'가운데'},c:{icon:'footR',label:'오른쪽'}},begin,down});
