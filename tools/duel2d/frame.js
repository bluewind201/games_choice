/* Shared frame for 2D duel minigames: intro -> cut-in -> rule card -> game -> result stamp. */
const $=id=>document.getElementById(id),stage=$('stage');
const SV=p=>'<svg viewBox="0 0 64 64" aria-hidden="true"><g fill="#fff" stroke="#2a1608" stroke-width="3" stroke-linejoin="round" stroke-linecap="round">'+p+'</g></svg>';
const _FOOT='<ellipse cx="34" cy="40" rx="15" ry="20" transform="rotate(12 34 40)"/><circle cx="16" cy="18" r="6.5"/><circle cx="28" cy="10" r="5.2"/><circle cx="38" cy="9" r="4.6"/><circle cx="47" cy="12" r="4.1"/><circle cx="54" cy="18" r="3.6"/>';
const ICONS={
 hand:SV('<rect x="13" y="13" width="9" height="26" rx="4.5"/><rect x="23" y="6" width="9" height="30" rx="4.5"/><rect x="33" y="8" width="9" height="30" rx="4.5"/><rect x="43" y="15" width="9" height="24" rx="4.5"/><rect x="2" y="30" width="10" height="22" rx="5" transform="rotate(-38 7 41)"/><rect x="12" y="29" width="41" height="29" rx="13"/>'),
 footL:SV(_FOOT),footR:SV('<g transform="translate(64 0) scale(-1 1)">'+_FOOT+'</g>'),
 cheer:SV('<path d="M24 32 L12 8 M40 32 L52 8 M27 48 L24 60 M37 48 L40 60" fill="none" stroke="#2a1608" stroke-width="13"/><rect x="23" y="26" width="18" height="26" rx="7"/><path d="M24 32 L12 8 M40 32 L52 8 M27 48 L24 60 M37 48 L40 60" fill="none" stroke="#fff" stroke-width="7"/><rect x="24.5" y="27.5" width="15" height="23" rx="6" stroke="none"/><circle cx="32" cy="15" r="9"/>'),
 crouch:SV('<circle cx="32" cy="17" r="10"/><path d="M14 54 Q14 30 32 30 Q50 30 50 54 Z"/><path d="M20 44 Q32 52 44 44" fill="none"/><rect x="12" y="52" width="16" height="8" rx="4"/><rect x="36" y="52" width="16" height="8" rx="4"/>'),
 camera:SV('<rect x="6" y="18" width="52" height="36" rx="7"/><rect x="22" y="10" width="20" height="10" rx="3"/><circle cx="32" cy="36" r="12"/><circle cx="32" cy="36" r="5" fill="#2a1608"/><circle cx="50" cy="26" r="2.5" fill="#2a1608"/>'),
 cone:SV('<path d="M32 6 C50 14 54 40 32 60 C10 40 14 14 32 6 Z"/><path d="M20 22 Q32 30 44 22 M16 34 Q32 44 48 34 M21 46 Q32 54 43 46" fill="none"/>'),
 stone:SV('<ellipse cx="32" cy="34" rx="26" ry="13"/><path d="M14 30 Q30 22 46 27" fill="none"/>'),
 stop:SV('<circle cx="32" cy="32" r="25"/><rect x="21" y="21" width="22" height="22" rx="4" fill="#2a1608"/>'),
 noteLo:SV('<ellipse cx="24" cy="50" rx="11" ry="8"/><path d="M35 50 V14" fill="none" stroke-width="5"/>'),
 noteMid:SV('<ellipse cx="24" cy="40" rx="11" ry="8"/><path d="M35 40 V8" fill="none" stroke-width="5"/><path d="M35 8 Q50 12 48 26" fill="none" stroke-width="5"/>'),
 noteHi:SV('<ellipse cx="18" cy="30" rx="10" ry="7"/><ellipse cx="44" cy="24" rx="10" ry="7"/><path d="M28 30 V6 L54 2 V24" fill="none" stroke-width="5"/>'),
 spatula:SV('<rect x="18" y="4" width="28" height="30" rx="6"/><path d="M26 12 V26 M32 12 V26 M38 12 V26" fill="none"/><rect x="28" y="34" width="8" height="26" rx="4"/>'),
 bottle:SV('<rect x="24" y="4" width="16" height="8" rx="2"/><path d="M22 14 H42 L46 26 V56 Q46 60 42 60 H22 Q18 60 18 56 V26 Z"/><rect x="18" y="32" width="28" height="14" fill="#2a1608" stroke="none" opacity=".25"/>'),
 shoe:SV('<path d="M6 44 V28 Q6 22 14 22 H26 L34 32 Q52 34 58 44 V50 Q58 54 54 54 H10 Q6 54 6 50 Z"/><path d="M26 26 L32 22 M30 31 L36 27" fill="none"/><path d="M6 46 H58" fill="none"/>'),
 axe:SV('<rect x="29" y="6" width="7" height="54" rx="3.5" transform="rotate(20 32 32)"/><path d="M27 7 L44 3 Q63 12 60 38 Q47 30 29 29 Z"/>'),
 cloth:SV('<path d="M20 8 L32 14 L44 8 L58 22 L48 30 L46 26 V58 H18 V26 L16 30 L6 22 Z"/><path d="M26 11 Q32 20 38 11" fill="none"/>')
};
const COL={z:'#e5484d',x:'#f0a11a',c:'#1fa37a'},LBL={z:'Z',x:'X',c:'C'};
function fit(){const w=Math.min(innerWidth,innerHeight*16/9);stage.style.width=w+'px';stage.style.height=w*9/16+'px';stage.style.setProperty('--u',w/100+'px')}
addEventListener('resize',fit);fit();
let ac,master,noiseBuf;
function initAudio(){try{ac=ac||new (window.AudioContext||window.webkitAudioContext)();ac.resume();if(!master){master=ac.createGain();master.gain.value=.9;master.connect(ac.destination);noiseBuf=ac.createBuffer(1,ac.sampleRate,ac.sampleRate);const d=noiseBuf.getChannelData(0);for(let i=0;i<d.length;i++)d[i]=Math.random()*2-1}}catch(e){ac=null}}
function tone(f,d,type='square',v=.12,slide=0,at=0){if(!ac||!master)return;const t=at||ac.currentTime,o=ac.createOscillator(),g=ac.createGain();o.type=type;o.frequency.setValueAtTime(f,t);if(slide)o.frequency.exponentialRampToValueAtTime(slide,t+d);g.gain.setValueAtTime(v,t);g.gain.exponentialRampToValueAtTime(.001,t+d);o.connect(g).connect(master);o.start(t);o.stop(t+d+.02)}
function noise(d,v,hp,at=0,type='highpass'){if(!ac||!master)return;const t=at||ac.currentTime,s=ac.createBufferSource(),g=ac.createGain(),f=ac.createBiquadFilter();s.buffer=noiseBuf;f.type=type;f.frequency.value=hp;g.gain.setValueAtTime(v,t);g.gain.exponentialRampToValueAtTime(.001,t+d);s.connect(f).connect(g).connect(master);s.start(t);s.stop(t+d+.02)}
const aNow=()=>ac?ac.currentTime:0;
const snd={clap:()=>{noise(.09,.5,1800);tone(1100,.05,'triangle',.12)},thud:()=>{tone(150,.2,'sine',.5,50);noise(.05,.2,300)},step:()=>{tone(220,.07,'triangle',.25,150);noise(.04,.15,900)},ok:()=>{tone(784,.08,'square',.09);tone(1175,.14,'square',.09,0,aNow()+.07)},great:()=>{tone(660,.08,'square',.1);tone(990,.1,'square',.1,0,aNow()+.07);tone(1320,.16,'square',.1,0,aNow()+.14)},wrong:()=>tone(130,.12,'sawtooth',.12,90),bad:()=>{tone(160,.3,'sawtooth',.14,70);noise(.2,.2,400)},tick:()=>tone(880,.05,'triangle',.1),warn:()=>{tone(1200,.09,'square',.1);tone(1200,.09,'square',.1,0,aNow()+.14)},whoosh:()=>noise(.5,.4,700,0,'bandpass'),shutter:()=>{noise(.03,.5,3000);noise(.05,.4,2000,aNow()+.08)},splash:()=>noise(.25,.35,1200,0,'bandpass'),sizzle:()=>noise(.3,.18,5000),win:()=>[523,659,784,1047].forEach((f,i)=>tone(f,.2,'square',.1,0,aNow()+i*.11)),slam:()=>{tone(90,.35,'sawtooth',.25,40);noise(.2,.3,200)}};
/* background beat: kick, snare, hats, bass line, optional tune. Scheduled a little ahead on the audio clock. */
const Music={on:false,T:.5,next:0,beat:0,bass:[110,110,165,110,147,147,196,165],tune:null,
 start(T,opt={}){this.T=T;this.bass=opt.bass||this.bass;this.tune=opt.tune||null;this.beat=0;this.next=aNow()+(opt.delay||.05);this.t0=this.next;this.on=true},
 stop(){this.on=false},
 tick(){if(!this.on||!ac||ac.state!=='running')return;while(this.next<ac.currentTime+.5){const t=Math.max(this.next,ac.currentTime+.02),b=this.beat,T=this.T;tone(115,.13,'sine',.5,45,t);if(b%2)noise(.1,.24,1600,t);noise(.03,.09,7000,t+T/2);const bf=this.bass[b%this.bass.length];tone(bf,T*.42,'triangle',.2,0,t);tone(bf*2,T*.2,'triangle',.11,0,t+T/2);if(this.tune){const m1=this.tune[(b*2)%this.tune.length],m2=this.tune[(b*2+1)%this.tune.length];if(m1)tone(m1,T*.3,'square',.035,0,t);if(m2)tone(m2,T*.3,'square',.035,0,t+T/2)}this.next=t+T;this.beat++}}};
function show(id){document.querySelectorAll('#stage>.layer').forEach(l=>l.classList.toggle('on',l.id===id))}
function shake(){stage.classList.remove('shake');void stage.offsetWidth;stage.classList.add('shake')}
function flash(){const f=$('flash');f.classList.remove('on');void f.offsetWidth;f.classList.add('on')}
function fx(text,x,y,color,burst=true){const g=$('game');const els=[];if(burst){const b=document.createElement('div');b.className='burst';b.style.left=x+'%';b.style.top=y+'%';g.appendChild(b);els.push(b)}const d=document.createElement('div');d.className='fx out';d.textContent=text;d.style.left=x+'%';d.style.top=y+'%';d.style.color=color||'#fff';g.appendChild(d);els.push(d);setTimeout(()=>els.forEach(e=>e.remove()),650)}
function say(s,col){const c=$('count');c.textContent=s;c.style.color=col||'#ffe14d';c.classList.remove('pop');void c.offsetWidth;c.classList.add('pop')}
function talk(text,ms=1400,x=50,y=5){const d=document.createElement('div');d.className='talk';d.textContent=text;d.style.left=x+'%';d.style.top=y+'%';$('game').appendChild(d);setTimeout(()=>d.remove(),ms)}
function bump(el,cls='act'){el.classList.remove('act','ouch','step');void el.offsetWidth;el.classList.add(cls)}
const G=window.__g={state:'intro',score:0,hearts:3};
/* run mode: opened from the chained run page as game.html#run&back=<url>&st=<state>; the result goes back in the hash */
const _hp=new URLSearchParams(location.hash.slice(1)),RUN=_hp.has('run')&&!!_hp.get('back');
function _leave(){location.href=_hp.get('back')+'#st='+encodeURIComponent(_hp.get('st')||'')+'&res='+(G.win?'w':'l')+'&sc='+G.score}
let _timers=[],_raf=0,_last=0,_def=null;
const later=(f,ms)=>_timers.push(setTimeout(f,ms));
function hud(info){$('hearts').textContent='♥'.repeat(Math.max(0,G.hearts))+'♡'.repeat(3-Math.max(0,G.hearts));$('score').textContent=G.score+'점';if(info!==undefined){$('info').textContent=info;if(typeof info==='string'&&info!==_lastInfo&&/단계|판|번째/.test(info)){if(_lastInfo&&G.state!=='count'&&G.state!=='result')cue(info+' 시작!');_lastInfo=info}}}
function keyEl(k){return document.querySelector('#keys [data-k="'+k+'"]')}
function tapKey(k){const e=keyEl(k);if(e){e.classList.add('hit');setTimeout(()=>e.classList.remove('hit'),110)}}
function cue(text,ms=1100){let e=$('cue');if(!e){e=document.createElement('div');e.id='cue';$('game').appendChild(e)}e.textContent=text;e.classList.remove('on');void e.offsetWidth;e.classList.add('on');clearTimeout(e._t);e._t=setTimeout(()=>e.classList.remove('on'),ms)}
let _lastInfo='';
function countdown(words,done,step=800){step=Math.max(step,800);G.state='count';words.forEach((s,i)=>later(()=>{say(s);i<words.length-1?snd.tick():snd.ok()},i*step));later(()=>{$('count').textContent='';done()},words.length*step+100)}
function play(loopFn){G.state='play';_last=performance.now();cancelAnimationFrame(_raf);const f=()=>{if(G.state!=='play')return;const now=performance.now(),dt=Math.min(.05,(now-_last)/1000);_last=now;Music.tick();loopFn(dt,now);if(G.state==='play')_raf=requestAnimationFrame(f)};_raf=requestAnimationFrame(f)}
function finish(win,summary,winText,loseText){if(G.state==='result')return;G.state='result';G.win=!!win;if(RUN)$('again').textContent='다음으로';Music.stop();cancelAnimationFrame(_raf);$('count').textContent='';const s=$('stamp');s.textContent=win?(winText||'성공!'):(loseText||'실패...');s.style.color=win?'#e5484d':'#3b5bdb';$('rsum').textContent=summary;hud();$('result').classList.add('on');shake();flash();win?snd.win():snd.bad()}
/* mash showdown: tug-of-war against the rival. type: single (one key), alt (Z<->C), roll (Z->X->C), switch (the lit key keeps changing) */
let _m=null;
function _mashHint(){['z','x','c'].forEach(k=>keyEl(k).classList.toggle('hint',k===_m.cur));G.mashKey=_m.cur}
function _mashKey(k){if(G.state==='mashwait'||G.state==='mashend')return true;if(G.state!=='mash')return !!G.finale&&G.state==='play';const m=_m;if(!m.keys.includes(k))return true;tapKey(k);
  if(k===m.cur){m.pos+=m.per;m.n++;snd.step();tone(300+m.pos*500,.04,'square',.05);bump($('mashL'),'act');if(m.type==='alt'||m.type==='roll'){m.i=(m.i+1)%m.keys.length;m.cur=m.keys[m.i];_mashHint()}}
  else if(m.type!=='single'){m.pos-=m.per*1.5;snd.wrong()}
  return true}
function _mashLoop(){if(G.state!=='mash')return;const now=performance.now(),dt=Math.min(.05,(now-_last)/1000);_last=now;Music.tick();const m=_m;m.t-=dt;m.pos-=m.rival*(1+.45*(1-m.t/m.T))*dt;
  if(m.type==='switch'){m.sw-=dt;if(m.sw<=0){m.sw=.8+Math.random()*.6;let k;do{k=m.keys[Math.floor(Math.random()*3)]}while(k===m.cur);m.cur=k;snd.tick();_mashHint()}}
  const p=Math.max(0,Math.min(1,m.pos));$('mashI').style.width=(p*100)+'%';$('mashN').textContent=Math.max(0,m.t).toFixed(1);$('mashL').style.left=(6+p*8)+'%';$('mashR').style.right=(14-p*8)+'%';G.mashPos=m.pos;
  if(m.pos>=1)return _mashEnd(true);if(m.pos<=0)return _mashEnd(false);if(m.t<=0)return _mashEnd(m.pos>=.5);
  _raf=requestAnimationFrame(_mashLoop)}
function _mashEnd(win){const m=_m;G.state='mashend';Music.T=m.mT;['z','x','c'].forEach((k,i)=>{const e=keyEl(k);e.className=m.saved[i][0];e.innerHTML=m.saved[i][1]});
  bump($(win?'mashR':'mashL'),'ouch');fx(win?(m.o.win||'이겼다!'):(m.o.lose||'밀렸다!'),50,60,win?'#ffe14d':'#9bd0ff');win?snd.great():snd.bad();shake();flash();
  later(()=>{$('mash').classList.remove('on');$('game').classList.remove('mashing');G.state='play';m.done(win,m)},800)}
function mash(o,done){const type=o.type||'single',keys=type==='alt'?['z','c']:type==='single'?[o.key||'x']:['z','x','c'],T=o.time||7;
  _m={o,type,keys,i:0,cur:keys[0],pos:o.start==null?.5:o.start,t:T,T,per:o.per||(type==='single'?.03:type==='switch'?.034:.02),rival:o.rival||.15,n:0,sw:1.1,done,mT:Music.T,saved:['z','x','c'].map(k=>[keyEl(k).className,keyEl(k).innerHTML])};
  if(type==='switch')_m.cur=keys[Math.floor(Math.random()*3)];
  cancelAnimationFrame(_raf);G.state='mashwait';G.mashType=type;$('count').textContent='';
  $('mashT').textContent=o.title||'마무리 연타!';$('mashS').textContent=o.sub||({single:LBL[keys[0]]+' 키를 마구 연타!',alt:'Z와 C를 번갈아 연타!',roll:'Z → X → C 순서로 연타!',switch:'불 켜진 키를 따라가며 연타!'})[type];
  $('mashL').src=document.querySelector('#cut .l .face').src;$('mashR').src=o.rimg||document.querySelector('#cut .r .face').src;$('mashI').style.width=(_m.pos*100)+'%';$('mashN').textContent=T.toFixed(1);
  ['z','x','c'].forEach(k=>{const e=keyEl(k);e.className='key k'+k.toUpperCase()+(keys.includes(k)?'':' off');e.innerHTML=(keys.includes(k)?ICONS[o.icon||'hand']:'')+'<small>'+LBL[k]+'</small>'});
  const ov=$('mash');ov.classList.remove('on');void ov.offsetWidth;ov.classList.add('on');$('game').classList.add('mashing');snd.slam();flash();shake();
  later(()=>{if(G.state!=='mashwait')return;Music.T=Math.min(Music.T,.3);_mashHint();snd.warn();G.state='mash';_last=performance.now();_raf=requestAnimationFrame(_mashLoop)},1300)}
/* finale: a won game ends with a mash showdown. A lost showdown costs a heart and is retried; the start line depends on hearts left. */
function finale(o,sumFn,winText,loseText){G.finale=true;const go=()=>{if(G.state==='result')return;mash(Object.assign({start:.3+.1*Math.max(1,G.hearts)},o),(win,m)=>{
    if(win){G.score+=300+Math.round(Math.max(0,m.t)*60);hud();finish(true,sumFn(),winText)}
    else{G.hearts--;hud();if(G.hearts<=0)finish(false,sumFn(),null,loseText||'밀렸다...');else{talk('한 번 더!',900);later(go,1000)}}})};go()}
function _begin(){_lastInfo='';_timers.forEach(clearTimeout);_timers=[];G.finale=false;$('mash').classList.remove('on');$('game').classList.remove('mashing');G.score=0;G.hearts=3;$('result').classList.remove('on');$('count').textContent='';hud('');_def.begin()}
function _start(){if(G.state!=='intro')return;G.state='cut';initAudio();flash();show('cut');const c=$('cut');c.classList.remove('go');void c.offsetWidth;c.classList.add('go');snd.slam();later(()=>{snd.slam();shake()},450);later(()=>{flash();show('card');snd.ok()},1500);later(()=>{flash();show('game');_begin()},_def.cardMs||4000)}
/* temporary test helper (remove before release): P key or the corner button ends the duel as a win */
function skipWin(){if(G.state==='result')return;_timers.forEach(clearTimeout);_timers=[];cancelAnimationFrame(_raf);$('mash').classList.remove('on');$('game').classList.remove('mashing');if(G.state==='intro'||G.state==='cut'){initAudio();show('game')}G.state='play';finish(true,'건너뛰기로 통과 (테스트용)','통과!')}
function Duel(def){_def=def;$('cardTitle').textContent=def.title;$('cardHint').textContent=def.hint;
  ['z','x','c'].forEach(k=>{const kd=def.keys[k],ce=document.querySelector('#card [data-k="'+k+'"]'),ge=keyEl(k);if(!kd){ce.style.display='none';ge.classList.add('off');ge.innerHTML='<small>'+LBL[k]+'</small>';return}ce.innerHTML=ICONS[kd.icon]+'<small>'+LBL[k]+' · '+kd.label+'</small>';ge.innerHTML=ICONS[kd.icon]+'<small>'+LBL[k]+'</small>'});
  addEventListener('keydown',e=>{if(e.repeat)return;const k=e.key.toLowerCase();if(k==='p'){skipWin();return}if(k===' '||k==='enter'){e.preventDefault();if(G.state==='intro')_start();else if(G.state==='result'){RUN?_leave():_begin()}return}if(k.length!==1||!'zxc'.includes(k))return;if(G.state==='intro'){_start();return}if(_mashKey(k))return;if(!def.keys[k])return;tapKey(k);if(def.down)def.down(k)});
  addEventListener('keyup',e=>{const k=e.key.toLowerCase();if(k.length===1&&'zxc'.includes(k)&&def.up)def.up(k)});
  document.querySelectorAll('#keys .key').forEach(el=>{const k=el.dataset.k;el.addEventListener('pointerdown',e=>{e.preventDefault();if(_mashKey(k))return;if(!def.keys[k])return;tapKey(k);if(def.down)def.down(k)});const u=()=>{if(def.up)def.up(k)};el.addEventListener('pointerup',u);el.addEventListener('pointerleave',u)});
  $('startBtn').addEventListener('click',_start);$('skipWin').addEventListener('click',e=>{e.stopPropagation();skipWin()});$('again').addEventListener('click',()=>RUN?_leave():_begin())}
