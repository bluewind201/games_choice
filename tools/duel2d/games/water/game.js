/* 덕만 씨의 생수 나눠주기: 옷 색깔(빨강·노랑·초록) 등산객이 오면 같은 색 키(Z·X·C)로 생수를 건넨다. 점점 빨리 온다. */
const KP={idle:'%%K_IDLE%%',throw:'%%K_THROW%%',win:'%%K_WIN%%',gasp:'%%K_GASP%%'},DP={smug:'%%D_SMUG%%',bottle:'%%D_BOTTLE%%',shock:'%%D_SHOCK%%'};
const HK={r:['%%H_LADY_R%%','%%H_RUN_R%%','%%H_GRAMPS_R%%'],y:['%%H_LADY_Y%%','%%H_RUN_Y%%','%%H_GRAMPS_Y%%'],g:['%%H_LADY_G%%','%%H_RUN_G%%','%%H_GRAMPS_G%%']};
const KC={z:'r',x:'y',c:'g'},CC={r:'#e5484d',y:'#f0a11a',g:'#1fa37a'},CN={r:'빨강',y:'노랑',g:'초록'};
/* stage: hikers, walk speed (% per s), gap between arrivals (s), patience at the counter (s) */
const ST=[{n:10,v:13,gap:2.5,pat:3.4},{n:12,v:17,gap:1.7,pat:2.7},{n:14,v:22,gap:1.15,pat:2.1}];
const SPOT=55,QGAP=10.5,START=-10;
const BOT=c=>'<svg viewBox="0 0 64 64"><g stroke="#2a1608" stroke-width="3" stroke-linejoin="round"><rect x="25" y="4" width="14" height="8" rx="2" fill="#fff"/><path d="M23 14 H41 L45 25 V56 Q45 60 41 60 H23 Q19 60 19 56 V25 Z" fill="#dff3ff"/><rect x="19" y="30" width="26" height="15" fill="'+c+'"/></g></svg>';
let hs,si,sent,spawnT,served,combo,best,last,miss,lane;
function stg(){return ST[si]}
function begin(){hs=[];si=0;sent=0;spawnT=0;served=0;combo=0;best=0;last='';miss=0;G.hs=hs;lane=$('lane');lane.innerHTML='';
  $('kim').src=KP.idle;$('dm').src=DP.bottle;hud('1단계');left();
  countdown(['준비','3','2','1','시작!'],()=>{$('dm').src=DP.smug;Music.start(.46,{bass:[110,110,165,110,147,147,165,131],tune:[440,0,523,587,659,0,587,523,494,0,587,659,784,0,659,587]});play(loop)})}
function total(){return ST.reduce((a,s)=>a+s.n,0)}
function left(){$('left').textContent='남은 등산객 '+(total()-served-miss)}
function spawn(){const s=stg();let c;do{c='ryg'[Math.floor(Math.random()*3)]}while(c===last&&Math.random()<.5);last=c;
  const el=document.createElement('div');el.className='hk walk';el.style.setProperty('--c',CC[c]);
  el.innerHTML='<img src="'+HK[c][Math.floor(Math.random()*3)]+'" alt=""><div class="bub"><div class="ring"></div>'+BOT(CC[c])+'</div><i class="tag"></i>';
  lane.appendChild(el);hs.push({c,x:START,el,pat:s.pat,P:s.pat,state:'walk'});sent++}
function front(){return hs.find(h=>h.state!=='gone')}
function loop(dt){const s=stg();
  /* ramp inside a stage: up to 25% faster by its end */
  const done=served+miss-ST.slice(0,si).reduce((a,t)=>a+t.n,0),k=1+.25*Math.min(1,done/s.n);
  spawnT-=dt;const stSent=sent-ST.slice(0,si).reduce((a,t)=>a+t.n,0);
  if(spawnT<=0&&stSent<s.n){spawn();spawnT=s.gap/k*(.8+Math.random()*.4)}
  let lim=SPOT;
  for(const h of hs){if(h.state==='gone')continue;
    if(h.state==='leave'){h.x+=dt*30;h.el.style.left=h.x+'%';continue}
    const tx=lim;if(h.x<tx){h.x=Math.min(tx,h.x+s.v*k*dt);h.el.classList.add('walk')}else h.el.classList.remove('walk');
    h.el.style.left=h.x+'%';
    if(h.state==='walk'&&h.x>=SPOT-.01&&lim===SPOT){h.state='ask';h.el.classList.add('ask');tone(1050,.06,'triangle',.08)}
    if(h.state==='ask'){h.pat-=dt;h.el.style.setProperty('--p',Math.max(0,h.pat/h.P*100));if(h.pat<=0){bye(h,false);fx('목말라!',SPOT,30,'#ff6b6b',false);hurt()}}
    lim=Math.min(h.x,lim)-QGAP}
  G.front=(front()||{}).c;G.ask=!!(front()&&front().state==='ask');
  const prev=ST.slice(0,si+1).reduce((a,t)=>a+t.n,0);
  if(served+miss>=prev&&!hs.some(h=>h.state==='walk'||h.state==='ask')){if(si<ST.length-1){si++;hud((si+1)+'단계');spawnT=1.2;$('dm').src=DP.bottle;later(()=>$('dm').src=DP.smug,1200)}else win()}}
function bye(h,ok){h.state='leave';h.el.classList.remove('ask','walk');h.el.classList.add(ok?'happy':'mad');h.el.style.opacity=0;later(()=>{h.state='gone';h.el.remove()},420);if(!ok){miss++;left()}}
function hurt(){combo=0;G.hearts--;hud();snd.bad();shake();$('kim').src=KP.gasp;later(()=>{if(G.state==='play')$('kim').src=KP.idle},500);
  if(G.hearts<=0){G.state='end';later(()=>finish(false,served+'명에게 전달 · '+G.score+'점',null,'매점 문 닫았다...'),500)}}
function throwBottle(c,tx){const b=document.createElement('div');b.className='btl';b.innerHTML=BOT(CC[c]);$('game').appendChild(b);const x0=70,y0=55,t0=performance.now();
  const f=()=>{const p=Math.min(1,(performance.now()-t0)/180);b.style.left=(x0+(tx-x0)*p)+'%';b.style.top=(y0-22*Math.sin(p*Math.PI)+(-12)*p)+'%';b.style.transform='translate(-50%,-50%) rotate('+(p*-540)+'deg)';p<1?requestAnimationFrame(f):b.remove()};f()}
function down(k){if(G.state!=='play')return;const c=KC[k];$('kim').src=KP.throw;bump($('kim'));clearTimeout(G._kt);G._kt=setTimeout(()=>{if(G.state==='play')$('kim').src=KP.idle},220);
  const h=front();if(!h||h.x<SPOT-8){tone(300,.05,'triangle',.05);return}/* nobody close: no penalty */
  throwBottle(c,h.x);
  if(h.c===c){served++;combo++;best=Math.max(best,combo);const q=h.state==='ask'?h.pat/h.P:1;G.score+=100+Math.round(q*100)+Math.min(combo,20)*10;hud();left();snd.ok();
    fx(combo>=5?combo+'연속!':['고마워요!','시원하다!','살았다!'][served%3],h.x,30,combo>=5?'#ffe14d':'#fff',false);bye(h,true);if(combo===10||combo===20){$('dm').src=DP.shock;talk('이 친구, 손이 빠르네?!',1200,78,8);later(()=>$('dm').src=DP.smug,1200)}}
  else{fx(CN[h.c]+' 주세요!',h.x,30,CC[h.c],false);snd.wrong();h.el.classList.remove('mad');void h.el.offsetWidth;h.el.classList.add('mad');hurt()}}
function win(){G.state='end';$('kim').src=KP.win;$('dm').src=DP.shock;later(()=>finish(true,served+'명에게 전달 · 최고 '+best+'연속 · '+G.score+'점','장사 끝!'),500)}
Duel({title:'생수 나눠주기',hint:'옷 색깔과 같은 생수를 건네라! 빨강 Z · 노랑 X · 초록 C. 점점 빨리 온다',keys:{z:{icon:'bottle',label:'빨강'},x:{icon:'bottle',label:'노랑'},c:{icon:'bottle',label:'초록'}},begin,down});
