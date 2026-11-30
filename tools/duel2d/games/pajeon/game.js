/* 2-3 파전 뒤집기: 불판 세 칸의 파전이 노릇해진 순간(초록 테) 그 칸 키로 뒤집는다. 너무 빠르면 덜 익고, 늦으면 탄다. */
const BP={hips:'%%B_HIPS%%',spat:'%%B_SPAT%%',angry:'%%B_ANGRY%%',thumb:'%%B_THUMB%%'};
const KEYS=['z','x','c'],PX=[30,49,67],PY=[77,71,65],G0=.72,G1=1.0,BURN=1.32;
const WAVES=[{len:10,cook:2.1,gap:1.0,max:2},{len:11,cook:1.8,gap:.75,max:2},{len:12,cook:1.5,gap:.55,max:3},{len:12,cook:1.3,gap:.45,max:3},{len:13,cook:1.15,gap:.38,max:3}],MSG=['','더 센 불이다!','세 장 한꺼번에!','손님이 몰려온다!','마지막 주문이다!'];
let lanes,wave,wt,spawnT,served,burnt;
function bs(p,cls){const e=$('bs');e.src=BP[p];if(cls)bump(e,cls)}
function start(i,w){const L=lanes[i];L.st='cook';L.p=0;L.dur=w.cook*(.85+Math.random()*.3);const e=$('j'+i);e.className='pj in';snd.sizzle()}
function clear(i,cls,ms){const L=lanes[i];L.st='gone';$('j'+i).classList.add(cls);$('j'+i).classList.remove('gold','hot');later(()=>{$('j'+i).className='pj';L.st='empty'},ms)}
function begin(){lanes=[0,1,2].map(()=>({st:'empty',p:0,dur:2}));G.lanes=lanes;wave=0;wt=0;spawnT=.3;served=0;burnt=0;[0,1,2].forEach(i=>$('j'+i).className='pj');$('plate').textContent='파전 0장';bs('hips');hud('1단계');
  countdown(['준비','부쳐라!'],()=>{Music.start(.46,{bass:[98,98,147,98,131,131,147,123],tune:[392,494,587,0,494,392,0,0,440,523,659,0,523,440,0,0]});play(loop)})}
function loop(dt){const w=WAVES[wave];wt+=dt;
  lanes.forEach((L,i)=>{if(L.st!=='cook')return;L.p+=dt/L.dur;const e=$('j'+i);e.querySelector('.raw').style.opacity=Math.max(0,1-L.p/G0);e.querySelector('.burn').style.opacity=Math.max(0,Math.min(1,(L.p-G1)/(BURN-G1)));
    e.classList.toggle('gold',L.p>=G0&&L.p<=G1);e.classList.toggle('hot',L.p>G1);
    if(L.p>=BURN){burnt++;G.hearts--;hud();fx('탔다!',PX[i],PY[i]-12,'#ff6b6b',false);const s=document.createElement('div');s.className='smoke';s.style.left=PX[i]+'%';s.style.top=PY[i]+'%';$('game').appendChild(s);setTimeout(()=>s.remove(),800);snd.bad();shake();bs('angry','ouch');clear(i,'burnt',500);
      if(G.hearts<=0){G.state='ending';later(()=>finish(false,'파전 '+served+'장 · 태운 것 '+burnt+'장 · '+G.score+'점',null,'탔다...'),600)}}});
  if(G.state!=='play')return;
  if(wt>=w.len){if(lanes.some(L=>L.st!=='empty'))return;if(wave===WAVES.length-1){bs('thumb','act');finale({type:'roll',title:'파전 탑 쌓기!',sub:'Z → X → C 순서로 연타해서 접시에 쌓아라!',icon:'spatula',rival:.15,win:'다 쌓았다!'},()=>'파전 '+served+'장 완성 · '+G.score+'점','맛있다!','탔다...');return}
    wave++;wt=0;spawnT=1;hud((wave+1)+'단계');talk(MSG[wave],1100);snd.warn();if(G.hearts<3){G.hearts++;hud()}Music.T=[.46,.42,.38,.35,.32][wave];return}
  spawnT-=dt;if(spawnT<=0){const free=[0,1,2].filter(i=>lanes[i].st==='empty'),busy=lanes.filter(L=>L.st==='cook').length;if(free.length&&busy<w.max)start(free[Math.floor(Math.random()*free.length)],w);spawnT=w.gap*(.8+Math.random()*.4)}}
function down(k){if(G.state!=='play')return;const i=KEYS.indexOf(k),L=lanes[i];if(L.st!=='cook'){snd.step();return}
  if(L.p<G0){fx('덜 익었어!',PX[i],PY[i]-12,'#fff',false);snd.wrong();bs('hips');clear(i,'toss',400)}
  else if(L.p<=G1){const perfect=L.p>=.8&&L.p<=.94;served++;G.score+=perfect?150:100;hud();$('plate').textContent='파전 '+served+'장';fx(perfect?'노릇노릇!':'뒤집기!',PX[i],PY[i]-12,perfect?'#ffe14d':'#fff');snd.whoosh();perfect?snd.great():snd.ok();bs(perfect?'thumb':'spat','act');clear(i,'flip',420)}
  else{served++;G.score+=40;hud();$('plate').textContent='파전 '+served+'장';fx('아슬아슬!',PX[i],PY[i]-12,'#ffb347',false);snd.ok();bs('spat');clear(i,'flip',420)}}
Duel({title:'파전 뒤집기',hint:'초록 테가 뜨는 노릇한 순간에 뒤집어라!',keys:{z:{icon:'spatula',label:'왼쪽'},x:{icon:'spatula',label:'가운데'},c:{icon:'spatula',label:'오른쪽'}},begin,down});
