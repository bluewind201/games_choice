/* 3-5 도시락 나눠 담기: 세 사람이 먹고 싶은 반찬을 잠깐 보여 준다. 기억했다가 나오는 반찬을 Z·X·C로 주인에게 담아 준다. */
const F=['%%F0%%','%%F1%%','%%F2%%','%%F3%%','%%F4%%','%%F5%%','%%F6%%'],KEYS=['z','x','c'],MX=[22,50,78];
const RDS=[{each:1,show:2.4,t:3.2},{each:1,show:1.5,t:2.6},{each:2,show:3.2,t:2.8},{each:2,show:2.4,t:2.3},{each:3,show:3.6,t:2.2}];
let rd,want,queue,cur,tLeft,phase,served;
function anim(i,c){const m=$('m'+i);m.classList.remove('yes','no');void m.offsetWidth;m.classList.add(c)}
function startRound(){const R=RDS[rd],pool=[...F.keys()].sort(()=>Math.random()-.5).slice(0,R.each*3);want=[0,1,2].map(i=>pool.slice(i*R.each,(i+1)*R.each));G.want=want;queue=pool.slice().sort(()=>Math.random()-.5);
  [0,1,2].forEach(i=>{$('w'+i).innerHTML=want[i].map(f=>'<img src="'+F[f]+'">').join('');$('w'+i).classList.add('on');$('x'+i).innerHTML=''});$('serve').classList.remove('on');phase='show';G.phase='show';hud((rd+1)+'번째 판');snd.warn();
  later(()=>{if(G.state!=='play')return;[0,1,2].forEach(i=>$('w'+i).classList.remove('on'));later(()=>{if(G.state==='play')serve()},350)},R.show*1000)}
function serve(){if(!queue.length){rd++;if(rd>=RDS.length){finish(true,'반찬 '+served+'개 배달 · '+G.score+'점','총무 합격!');return}if(G.hearts<3){G.hearts++;hud()}phase='gap';G.phase='gap';$('serve').classList.remove('on');later(()=>{if(G.state==='play')startRound()},700);return}
  cur=queue.shift();G.cur=cur;$('sv').src=F[cur];$('serve').classList.add('on');tLeft=RDS[rd].t;phase='serve';G.phase='serve'}
function begin(){rd=0;served=0;phase='';G.phase='';[0,1,2].forEach(i=>{$('w'+i).classList.remove('on');$('x'+i).innerHTML=''});$('serve').classList.remove('on');countdown(['준비','시작!'],()=>{Music.start(.46,{tune:[523,0,659,0,784,659,523,0,587,0,698,0,880,698,587,0]});play(loop);startRound()})}
function miss(i,txt){G.hearts--;hud();fx(txt,i<0?50:MX[i],40,'#ff8a8a');snd.bad();shake();if(i>=0)anim(i,'no');if(G.hearts<=0){G.state='ending';$('serve').classList.remove('on');later(()=>finish(false,'반찬 '+served+'개 배달 · '+G.score+'점',null,'도시락 대참사...'),500);return true}return false}
function loop(dt){if(phase!=='serve')return;tLeft-=dt;$('sti').style.width=Math.max(0,tLeft/RDS[rd].t*100)+'%';if(tLeft<=0){phase='';if(!miss(-1,'늦었어요!'))later(()=>{if(G.state==='play')serve()},500)}}
function down(k){if(G.state!=='play'||phase!=='serve')return;const i=KEYS.indexOf(k);phase='';G.phase='';
  if(want[i].includes(cur)){served++;const quick=tLeft>RDS[rd].t*.55;G.score+=quick?150:100;hud();anim(i,'yes');$('x'+i).insertAdjacentHTML('beforeend','<img src="'+F[cur]+'">');fx(quick?'바로 그거야!':'고마워요!',MX[i],34,'#ffe14d',false);snd.ok();later(()=>{if(G.state==='play')serve()},380)}
  else{if(!miss(i,'그건 내 거 아닌데!'))later(()=>{if(G.state==='play')serve()},600)}}
Duel({title:'도시락 나눠 담기',hint:'누가 뭘 원했는지 기억하고, 반찬을 주인에게 담아 주기!',keys:{z:{icon:'hand',label:'왼쪽 분'},x:{icon:'hand',label:'가운데 분'},c:{icon:'hand',label:'오른쪽 분'}},begin,down});
