/* 4-3 산장 라면: 화구 세 개(Z·X·C). 주문표 순서대로 물 → 면 → 스프 (→ 계란·파) → 불 끄기.
   재료마다 끓는 시간을 기다렸다가 고리가 초록일 때 그 화구 키를 누른다. 너무 일찍 누르면 "아직!", 늦으면 넘친다.
   손님이 늘어 화구를 동시에 돌려야 한다. 9그릇을 내면 승리. */
const PX=[26,50,74],KEYS=['z','x','c'],GOAL=10,KJP={order:'%%KJ_ORDER%%',panic:'%%KJ_PANIC%%',cheer:'%%KJ_CHEER%%'},KP={cook:'%%K_COOK%%',panic:'%%K_PANIC%%',win:'%%K_WIN%%'};
const ST=[{max:1,win:1.3,gap:1.2,extra:.2},{max:2,win:1.05,gap:1.4,extra:.6},{max:3,win:.85,gap:1,extra:.85}];
const WAIT={물:0,면:2.6,스프:2.2,계란:1.2,파:.9,'불 끄기':1.4},CLS={물:'w',면:'n',스프:'s',계란:'e',파:'s','불 끄기':''};
const NAMES=['할아버지','등산 동호회','강 부장님','나그네','준표','봉순 이모','순자 할머니','오누이','철봉 아저씨','나무꾼','선녀 언니','덕만 씨'];
let pots,served,lost,lvl,tq,t,nextT,nOrd;
function potHTML(i){return '<div class="burner"></div><div class="fire"></div><div class="body"><div class="soup"></div></div><div class="over"></div><div class="need"><span id="nd'+i+'">-</span></div>'}
function build(){const P=$('pots');P.innerHTML='';PX.forEach((x,i)=>{const d=document.createElement('div');d.className='pot idle';d.id='p'+i;d.style.left=x+'%';d.innerHTML=potHTML(i);P.appendChild(d)})}
function mkOrder(){const S=ST[lvl],steps=['물','면','스프'];let kodeul=0;if(Math.random()<S.extra){const r=Math.random();if(r<.4)steps.push('계란');else if(r<.7)steps.push('파');else{steps.push('계란','파')}}if(lvl>0&&Math.random()<.35)kodeul=1;steps.push('불 끄기');return {who:NAMES[nOrd++%NAMES.length],steps,kodeul}}
function tkHTML(o){return '<b>'+o.who+'</b>'+o.steps.map((s,i)=>'<i class="'+(i<o.i?'done':(s==='계란'||s==='파'?'sp':''))+'">'+s+(s==='면'&&o.kodeul?'(꼬들)':'')+'</i>').join('')}
function drawTk(){$('tickets').innerHTML=pots.filter(p=>p.o).map(p=>'<div class="tk">'+['Z','X','C'][p.i]+' '+tkHTML(p.o)+'</div>').join('')}
function kp(p){$('kim').src=KP[p]}function kjp(p){$('kj').src=KJP[p]}
function begin(){build();pots=[0,1,2].map(i=>({i,o:null}));served=0;lost=0;lvl=0;t=0;nextT=.6;nOrd=Math.floor(Math.random()*NAMES.length);$('bN').textContent=0;kp('cook');kjp('order');drawTk();sync();hud('1단계');
 countdown(['준비','시작!'],()=>{Music.start(.4,{tune:[523,0,659,0,784,659,523,0,587,0,698,0,880,698,587,0]});play(loop)})}
function assign(){const free=pots.filter(p=>!p.o),busy=pots.length-free.length;if(!free.length||busy>=ST[lvl].max)return;const p=free[Math.floor(Math.random()*free.length)];p.o=mkOrder();p.o.i=0;p.w=0;p.need=0;p.el=$('p'+p.i);p.el.className='pot';setNeed(p);drawTk();const e=$('kj');e.classList.remove('yell');void e.offsetWidth;e.classList.add('yell');talk(p.o.who+': '+(p.o.kodeul?'면은 꼬들꼬들하게!':p.o.steps.length>4?'계란 하나 넣어 줘요!':'라면 하나요!'),1200,50,24);snd.tick()}
function setNeed(p){const s=p.o.steps[p.o.i];let w=WAIT[s];if(s==='스프'&&p.o.kodeul)w=1.3;p.wait=w;p.w=0;p.win=s==='물'?3:ST[lvl].win;$('nd'+p.i).textContent=s;p.el.classList.toggle('on',p.o.i>0)}
function sync(){G.pots=pots.map(p=>p.o?{step:p.o.steps[p.o.i],w:p.w,wait:p.wait,win:p.win}:null);G.t=t;
 let k=null;for(const p of pots){if(p.o&&p.w>=p.wait+.12&&p.w<p.wait+p.win-.05){k=KEYS[p.i];break}}G.bot={k,wait:60}}
function loop(dt){t+=dt;
 const st=served<3?0:served<6?1:2;if(st>lvl){lvl=st;hud((lvl+1)+'단계');Music.T=[.4,.35,.3][lvl];talk(['','손님이 몰려온다! 화구 두 개!','점심시간이다! 화구 세 개 다 돌려!'][lvl],1500,50,30);if(G.hearts<3){G.hearts++;hud()}}
 nextT-=dt;if(nextT<=0){assign();nextT=ST[lvl].gap}
 for(const p of pots){if(!p.o)continue;p.w+=dt;const prog=Math.min(1,p.w/Math.max(.01,p.wait)),ready=p.w>=p.wait,late=p.w>p.wait+p.win*.7;
  p.el.style.setProperty('--p',ready?1-(p.w-p.wait)/p.win:prog);p.el.classList.toggle('ready',ready&&!late);p.el.classList.toggle('late',late);p.el.classList.toggle('boil',p.o.i>0&&ready);
  if(p.w>p.wait+p.win){spill(p);if(G.state!=='play')return}}
 sync()}
function spill(p){const s=p.o.steps[p.o.i];G.hearts--;lost++;hud();p.el.classList.remove('spill');void p.el.offsetWidth;p.el.classList.add('spill');fx(s==='물'?'손님 화났다!':'넘친다!',PX[p.i],40,'#ff8a8a');shake();snd.bad();kp('panic');kjp('panic');later(()=>{if(G.state==='play'){kp('cook');kjp('order')}},900);
 p.o=null;p.el.className='pot idle';p.el.style.setProperty('--p',0);$('nd'+p.i).textContent='-';drawTk();if(G.hearts<=0){end(false)}}
function end(win){G.state='ending';if(win){G.score+=G.hearts*300;kp('win');kjp('cheer');later(()=>finish(true,'라면 '+served+'그릇 · 넘친 냄비 '+lost+'개 · '+G.score+'점','완판!'),700)}
 else{kp('panic');kjp('panic');later(()=>finish(false,'라면 '+served+'그릇에서 멈췄다 · '+G.score+'점',null,'부엌이 난장판...'),700)}}
function down(k){if(G.state!=='play')return;const i=KEYS.indexOf(k),p=pots[i];const e=$('kim');e.classList.remove('stir');void e.offsetWidth;e.classList.add('stir');
 if(!p.o){snd.wrong();fx('빈 화구',PX[i],60,'#ddd',false);return}
 if(p.w<p.wait){p.w=Math.max(0,p.w-.5);G.score=Math.max(0,G.score-20);hud();fx('아직!',PX[i],50,'#9bd0ff',false);snd.wrong();return}
 const s=p.o.steps[p.o.i],d=p.w-p.wait,perf=d<p.win*.4;G.score+=perf?60:35;hud();p.el.classList.add(CLS[s]||'x');fx(s==='불 끄기'?'완성!':s+(perf?' 딱!':' 넣고!'),PX[i],50,perf?'#ffe14d':'#fff',false);perf?snd.great():snd.ok();if(s==='물')snd.splash();
 p.o.i++;if(p.o.i>=p.o.steps.length){served++;G.score+=150;$('bN').textContent=served;fx('후루룩!',PX[i],30,'#3ddc84');p.o=null;p.el.className='pot idle';p.el.style.setProperty('--p',0);$('nd'+i).textContent='-';drawTk();if(served>=GOAL){end(true)}return}
 setNeed(p);drawTk()}
Duel({title:'산장 라면',hint:'주문표 순서대로! 고리가 초록일 때 그 화구 키. 일찍 누르면 아직, 늦으면 넘쳐요',keys:{z:{icon:'spatula',label:'왼쪽 화구'},x:{icon:'spatula',label:'가운데'},c:{icon:'spatula',label:'오른쪽'}},begin,down});
