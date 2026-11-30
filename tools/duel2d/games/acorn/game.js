/* 1-2 도토리 지키기: 바구니 셋, 도토가 솟아오르면 그 바구니 키로 찰싹. 팔짱 낀 도토는 함정. */
const POSE={sneak:'%%D_SNEAK%%',smug:'%%D_SMUG%%',ouch:'%%D_OUCH%%',laugh:'%%D_LAUGH%%'};
const LX=[22.8,50,77],KEYS=['z','x','c'];
const WAVES=[{len:8,reach:1.05,gap:1.0,fake:0,dbl:0},{len:8,reach:.85,gap:.78,fake:.3,dbl:.2},{len:9,reach:.66,gap:.6,fake:.3,dbl:.4}];
let lanes,wave,wt,spawnT,saved,stolen;
function setPose(i,p){$('d'+i).src=POSE[p]}
function duck(i,ms){const L=lanes[i];L.st='down';later(()=>{$('d'+i).classList.remove('up','grab');later(()=>{if(L.st==='down')L.st='idle'},200)},ms)}
function spawn(i,w){const L=lanes[i],fake=Math.random()<w.fake;L.st='up';L.t=0;L.dur=fake?w.reach*.8:w.reach;L.fake=fake;setPose(i,fake?'smug':'sneak');const d=$('d'+i);d.classList.remove('grab','hitd');d.classList.add('up');snd.tick()}
function slapFx(i){const s=document.createElement('div');s.className='slap';s.style.left=LX[i]+'%';s.innerHTML=ICONS.hand;$('game').appendChild(s);setTimeout(()=>s.remove(),300)}
function stun(i,ms){const L=lanes[i];L.stun=ms/1000;$('s'+i).classList.add('on');keyEl(KEYS[i]).classList.add('off')}
function begin(){lanes=[0,1,2].map(()=>({st:'idle',t:0,dur:1,fake:false,stun:0}));G.lanes=lanes;wave=0;G.wave=0;wt=0;spawnT=.6;saved=0;stolen=0;
  [0,1,2].forEach(i=>{$('d'+i).classList.remove('up','grab','hitd');setPose(i,'sneak');$('s'+i).classList.remove('on');keyEl(KEYS[i]).classList.remove('off')});
  hud('1단계');countdown(['준비','시작!'],()=>{Music.start(.44,{tune:[523,0,659,523,784,0,659,0,587,0,698,587,880,0,784,0]});play(loop)})}
function loop(dt){const w=WAVES[wave];wt+=dt;
  lanes.forEach((L,i)=>{if(L.stun>0){L.stun-=dt;if(L.stun<=0){$('s'+i).classList.remove('on');keyEl(KEYS[i]).classList.remove('off')}}
    if(L.st!=='up')return;L.t+=dt;G.lanes=lanes;
    if(L.t>=L.dur){if(L.fake){duck(i,0)}else{stolen++;G.hearts--;setPose(i,'laugh');$('d'+i).classList.add('grab');fx('도둑이야!',LX[i],40,'#ff6b6b');shake();snd.bad();hud();duck(i,550);if(G.hearts<=0){later(()=>finish(false,'도토리를 '+stolen+'번 털렸어요 · '+G.score+'점',null,'털렸다...'),500);G.state='ending'}}}});
  if(G.state!=='play')return;
  if(wt>=w.len){if(lanes.some(L=>L.st!=='idle'))return;
    if(wave===WAVES.length-1){finish(true,'도토리 '+saved+'번 지킴 · '+G.score+'점','지켰다!');return}
    wave++;G.wave=wave;wt=0;spawnT=1.1;hud((wave+1)+'단계');say(wave===1?'팔짱 낀 도토는 함정!':'더 빠르게!','#fff');later(()=>{$('count').textContent=''},900);snd.warn();Music.T=wave===1?.4:.36;return}
  spawnT-=dt;if(spawnT<=0){const free=[0,1,2].filter(i=>lanes[i].st==='idle');if(free.length){const a=free.splice(Math.floor(Math.random()*free.length),1)[0];spawn(a,w);if(free.length&&Math.random()<w.dbl){const b=free[Math.floor(Math.random()*free.length)];later(()=>{if(G.state==='play'&&lanes[b].st==='idle')spawn(b,w)},180)}}spawnT=w.gap*(.8+Math.random()*.4)}
}
function down(k){if(G.state!=='play')return;const i=KEYS.indexOf(k),L=lanes[i];if(L.stun>0){snd.wrong();return}slapFx(i);
  if(L.st==='up'&&L.t>.08){const d=$('d'+i);
    if(L.fake){setPose(i,'laugh');fx('속았지!',LX[i],34,'#c9a0ff',false);snd.wrong();stun(i,900);G.score=Math.max(0,G.score-50);hud();duck(i,450)}
    else{const quick=L.t<L.dur*.5;saved++;G.score+=quick?150:100;setPose(i,'ouch');d.classList.add('hitd');fx(quick?'번개 손!':'찰싹!',LX[i],40,quick?'#ffe14d':'#fff');snd.clap();quick?snd.great():snd.ok();hud();duck(i,330)}}
  else{snd.step();stun(i,350)}
}
Duel({title:'도토리 지키기',hint:'도토가 솟아오르면 그 바구니를 찰싹!',keys:{z:{icon:'hand',label:'왼쪽'},x:{icon:'hand',label:'가운데'},c:{icon:'hand',label:'오른쪽'}},begin,down});
