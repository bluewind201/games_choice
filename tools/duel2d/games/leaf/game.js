/* 3-2 단풍잎 받기: 좌·중·우 바구니. 빨간 단풍잎이 점선 아래로 내려오면 그 바구니 키로 받는다. 노란 잎·갈색 잎은 받으면 감점, 벌레는 기운이 깎인다. */
const IMG={red:'%%RED%%',gink:'%%GINK%%',oak:'%%OAK%%',bug:'%%BUG%%'},BK='%%BK%%',BKF='%%BKFULL%%',JP={ok:'%%J_OK%%',cry:'%%J_CRY%%'};
const LX=[22.8,50,77],KEYS=['z','x','c'],CY=72,WIN=11;
const WAVES=[{n:12,sp:34,gap:.95,red:.75,bug:0},{n:16,sp:42,gap:.75,red:.6,bug:.1},{n:20,sp:50,gap:.6,red:.55,bug:.15},{n:24,sp:58,gap:.5,red:.5,bug:.2}];
let items,wave,left,spT,got,missed,id;
function mk(lane,t,sp){const e=document.createElement('img');e.className='lf';e.src=IMG[t];e.style.left=LX[lane]+'%';$('game').appendChild(e);const it={id:id++,lane,t,y:-8,sp,e,rot:Math.random()*360,rs:(Math.random()-.5)*160,sw:Math.random()*6};items.push(it)}
function bkAnim(i,c){const b=$('b'+i);b.classList.remove('hit','bad');void b.offsetWidth;b.classList.add(c)}
function begin(){document.querySelectorAll('.lf').forEach(e=>e.remove());items=[];G.items=items;wave=0;left=WAVES[0].n;spT=.5;got=0;missed=0;id=0;[0,1,2].forEach(i=>$('b'+i).src=BK);$('jp').src=JP.ok;hud('1단계');countdown(['준비','시작!'],()=>{Music.start(.42,{tune:[784,0,659,784,880,0,784,0,659,587,523,587,659,0,523,0]});play(loop)})}
function loop(dt){const w=WAVES[wave];
  for(const it of items){it.y+=it.sp*dt;it.rot+=it.rs*dt;it.e.style.top=it.y+'%';it.e.style.transform='translate(-50%,-50%) translateX('+Math.sin(it.y/9+it.sw)*18+'%) rotate('+it.rot+'deg)';
    if(it.y>CY+WIN&&!it.gone){it.gone=1;if(it.t==='red'){missed++;fx('놓쳤다!',LX[it.lane],80,'#ffb3b3',false);snd.wrong();if(missed%3===0){G.hearts--;hud();shake();$('jp').src=JP.cry;later(()=>$('jp').src=JP.ok,700)}}}
    if(it.y>104){it.e.remove();it.dead=1}}
  items=items.filter(i=>!i.dead);G.items=items;
  if(G.hearts<=0){G.state='ending';later(()=>finish(false,'빨간 단풍잎 '+got+'장 · '+G.score+'점',null,'썸네일 실패...'),400);return}
  if(left>0){spT-=dt;if(spT<=0){const r=Math.random(),t=r<w.red?'red':r<w.red+w.bug?'bug':Math.random()<.5?'gink':'oak';mk(Math.floor(Math.random()*3),t,w.sp*(.9+Math.random()*.25));left--;spT=w.gap*(.75+Math.random()*.5)}}
  else if(!items.length){if(wave===WAVES.length-1){finish(true,'빨간 단풍잎 '+got+'장 · '+G.score+'점','썸네일 완성!');return}wave++;left=WAVES[wave].n;spT=1.2;hud((wave+1)+'단계');Music.T=[.42,.38,.34,.3][wave];if(G.hearts<3){G.hearts++;hud()}}}
function down(k){if(G.state!=='play')return;const i=KEYS.indexOf(k),c=items.filter(it=>it.lane===i&&!it.gone&&Math.abs(it.y-CY)<=WIN).sort((a,b)=>b.y-a.y)[0];
  if(!c){bkAnim(i,'hit');snd.step();return}c.gone=1;c.dead=1;c.e.remove();
  if(c.t==='red'){got++;const sweet=Math.abs(c.y-CY)<4;G.score+=sweet?150:100;bkAnim(i,'hit');fx(sweet?'딱 좋아!':'받았다!',LX[i],58,sweet?'#ffe14d':'#fff',false);snd.clap();if(got>=8)[0,1,2].forEach(j=>$('b'+j).src=BKF)}
  else if(c.t==='bug'){G.hearts--;bkAnim(i,'bad');fx('으악 벌레!',LX[i],58,'#b6ff7a');snd.bad();shake();$('jp').src=JP.cry;later(()=>$('jp').src=JP.ok,700)}
  else{G.score=Math.max(0,G.score-50);bkAnim(i,'bad');fx('빨간 것만!',LX[i],58,'#ffd24d',false);snd.wrong()}hud()}
Duel({title:'단풍잎 받기',hint:'빨간 단풍잎만 받기! 노란 잎과 벌레는 그냥 보내기',keys:{z:{icon:'hand',label:'왼쪽'},x:{icon:'hand',label:'가운데'},c:{icon:'hand',label:'오른쪽'}},begin,down});
