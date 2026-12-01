/* 4-7 깨진 항아리 막기 (콩쥐팥쥐): 콩쥐 사장님이 항아리 세 개에 물을 붓는다. 구멍이 나면 그 항아리 키로 두꺼비를 보내 막는다.
   금(크랙)은 여러 번 눌러야 막히고, 팥쥐가 던지는 돌은 두꺼비가 미리 그 항아리에 가 있어야 튕겨 낸다. 해 지기 전에 세 항아리를 다 채우면 승리. */
const JX=[23,50,77],KEYS=['z','x','c'],TLIM=100,KJP={pour:'%%KJ_POUR%%',panic:'%%KJ_PANIC%%',cheer:'%%KJ_CHEER%%'},PJP={peek:'%%PJ_PEEK%%',throw:'%%PJ_THROW%%',sulk:'%%PJ_SULK%%'};
const STG=[{gap:2.3,crack:0,peb:0,dbl:0,lead:1.2},{gap:1.7,crack:.3,peb:5.5,dbl:.1,lead:1.05},{gap:1.25,crack:.4,peb:3.6,dbl:.25,lead:.85,feint:.4}];
const POUR=.056,BURST=3;
let lv,holes,pebs,t,toad,daze,spawnT,pebT,lvl,pourJ,pourT,hopCd,nPlug,nBlock;
function jarSVG(i){return '<svg viewBox="0 0 100 120"><defs><clipPath id="cl'+i+'"><path d="M30 8 H70 Q74 20 86 34 Q98 56 90 86 Q84 112 50 116 Q16 112 10 86 Q2 56 14 34 Q26 20 30 8Z"/></clipPath></defs>'+
 '<path d="M30 8 H70 Q74 20 86 34 Q98 56 90 86 Q84 112 50 116 Q16 112 10 86 Q2 56 14 34 Q26 20 30 8Z" fill="#8a4b25" stroke="#2a1608" stroke-width="3.5"/>'+
 '<g clip-path="url(#cl'+i+')"><rect id="w'+i+'" x="0" y="116" width="100" height="0" fill="#5fb8ff" opacity=".85"/><path d="M14 40 Q50 50 86 40" stroke="#6b3518" stroke-width="3" fill="none"/></g>'+
 '<path d="M24 30 Q20 60 26 90" stroke="#b8703c" stroke-width="5" fill="none" stroke-linecap="round" opacity=".7"/>'+
 '<rect x="27" y="2" width="46" height="9" rx="4" fill="#6b3518" stroke="#2a1608" stroke-width="3"/></svg><b class="lv" id="l'+i+'">0%</b>'}
function build(){const J=$('jars');J.innerHTML='';JX.forEach((x,i)=>{const d=document.createElement('div');d.className='jar';d.id='j'+i;d.style.left=x+'%';d.innerHTML=jarSVG(i);J.appendChild(d)})}
function drawLv(i){const h=Math.max(0,Math.min(1,lv[i]))*104;$('w'+i).setAttribute('y',116-h);$('w'+i).setAttribute('height',h);$('l'+i).textContent=Math.floor(Math.min(1,lv[i])*100)+'%';$('j'+i).classList.toggle('full',lv[i]>=1)}
function holeY(h){return 12+h.y*80}
function addHole(i,crack){const open=holes.filter(h=>h.j===i);if(open.length>=3)return;const h={j:i,y:.12+Math.random()*.62,x:Math.random()<.5?24+Math.random()*12:64+Math.random()*12,hp:crack?3:1,crack:!!crack,age:0};
 h.el=document.createElement('div');h.el.className='hole'+(crack?' crack':'')+(h.x<50?' left':'');h.el.style.left=h.x+'%';h.el.style.top=(100-holeY(h))+'%';h.el.innerHTML='<i></i><b>'+(crack?'×'+h.hp:'')+'</b>';$('j'+i).appendChild(h.el);holes.push(h);snd.wrong();fx(crack?'쩌억!':'퐁!',JX[i]+(h.x-50)*.2,60,crack?'#ff8a8a':'#cfe8ff',false)}
function kjp(p){$('kj').src=KJP[p]}function pjp(p){$('pj').src=PJP[p]}
function begin(){build();lv=[0,0,0];holes=[];pebs=[];t=0;toad=1;daze=0;spawnT=1.5;pebT=3;lvl=0;pourJ=0;pourT=0;hopCd=0;nPlug=0;nBlock=0;[0,1,2].forEach(drawLv);document.querySelectorAll('.peb,.aim').forEach(e=>e.remove());
 $('toad').style.left=JX[1]+'%';kjp('pour');pjp('peek');$('pj').classList.add('hide');G.t=0;sync();hud('1단계');
 countdown(['준비','시작!'],()=>{Music.start(.42,{tune:[440,0,523,587,659,0,587,523,494,0,440,494,523,0,494,0]});$('kj').classList.add('pour');play(loop)})}
function sync(){G.lv=lv.slice();G.holes=holes.map(h=>({j:h.j,hp:h.hp,leak:lv[h.j]>h.y,age:h.age}));G.pebs=pebs.map(p=>({j:p.j,land:p.land-t,real:p.real}));G.toad=toad;G.daze=daze;G.t=t}
function end(win,msg){G.state='ending';$('kj').classList.remove('pour');if(win){G.score+=Math.round((TLIM-t)*20)+G.hearts*200;kjp('cheer');pjp('sulk');later(()=>finish(true,'구멍 '+nPlug+'개 막음 · 돌 '+nBlock+'개 튕김 · '+G.score+'점','물 가득!'),700)}
 else{kjp('panic');later(()=>finish(false,'항아리 '+lv.filter(v=>v>=1).length+'개 채움 · '+G.score+'점',null,msg),700)}}
function loop(dt){t+=dt;hopCd=Math.max(0,hopCd-dt);if(daze>0){daze-=dt}
 const avg=lv.reduce((a,b)=>a+Math.min(1,b),0)/3,st=avg<.3?0:avg<.64?1:2;
 if(st>lvl){lvl=st;hud((lvl+1)+'단계');Music.T=[.42,.36,.31][lvl];talk(['','팥쥐가 돌을 던지기 시작했다!','팥쥐가 약이 올랐다! 구멍이 마구 난다!'][lvl],1500);if(G.hearts<3){G.hearts++;hud()}}
 const S=STG[lvl];
 /* 콩쥐 pours into a jar that is not full, moving every few seconds */
 pourT-=dt;if(pourT<=0||lv[pourJ]>=1){const cand=[0,1,2].filter(i=>lv[i]<1);if(cand.length){pourJ=cand.sort((a,b)=>lv[a]-lv[b])[Math.random()<.7?0:Math.floor(Math.random()*cand.length)];pourT=2.6+Math.random()*1.5;$('kj').style.left=(JX[pourJ]-11)+'%'}}
 if(lv[pourJ]<1.05)lv[pourJ]+=POUR*dt*(lvl===2?1.15:1);
 /* leaks */
 for(const h of holes){const leak=lv[h.j]>h.y;h.el.classList.toggle('leak',leak);if(leak){lv[h.j]=Math.max(0,lv[h.j]-(h.crack?.07:.04)*dt);h.age+=dt;if(h.age>BURST&&!h.burst){h.burst=1;G.hearts--;hud();lv[h.j]=Math.max(0,lv[h.j]-.12);fx('콸콸콸!',JX[h.j],40,'#5fb8ff');shake();snd.bad();kjp('panic');later(()=>kjp('pour'),900);if(!h.crack){h.crack=true;h.hp=3;h.el.classList.add('crack');h.el.querySelector('b').textContent='×3'}h.age=0;if(G.hearts<=0){end(false,'항아리가 텅 비었다...');return}}}}
 $('jars').querySelectorAll('.jar').forEach((e,i)=>e.classList.toggle('warn',holes.some(h=>h.j===i&&h.age>BURST*.6)));
 /* new holes */
 spawnT-=dt;if(spawnT<=0){spawnT=S.gap*(.8+Math.random()*.4);const i=Math.floor(Math.random()*3);addHole(i,Math.random()<S.crack);if(Math.random()<S.dbl)addHole((i+1+Math.floor(Math.random()*2))%3,false)}
 /* pebbles from 팥쥐 */
 if(S.peb){pebT-=dt;if(pebT<=0){pebT=S.peb*(.8+Math.random()*.4);throwPeb(S)}}
 for(const p of pebs){if(p.done)continue;const k=1-(p.land-t)/p.fly;if(p.feintAt&&t>=p.feintAt){p.feintAt=0;p.j=p.to;p.aim.style.left=JX[p.j]+'%';snd.warn();fx('어? 바꿨다!',JX[p.j],18,'#ffb3b3',false)}
  if(k>=0){p.el.style.display='block';const sx=95,sy=40,ex=JX[p.j],ey=62;p.el.style.left=(sx+(ex-sx)*k)+'%';p.el.style.top=(sy+(ey-sy)*k-Math.sin(k*Math.PI)*22)+'%'}
  if(t>=p.land){p.done=1;p.el.remove();p.aim.remove();if(toad===p.j&&daze<=0){nBlock++;G.score+=150;hud();fx('튕!',JX[p.j],50,'#ffe14d');snd.great();bumpToad('hop')}else{addHole(p.j,true);shake()}}}
 pebs=pebs.filter(p=>!p.done);
 [0,1,2].forEach(drawLv);
 $('sunI').style.width=Math.max(0,(1-t/TLIM)*100)+'%';
 sync();
 if(lv.every(v=>v>=1)){end(true);return}
 if(t>=TLIM){end(false,'해가 져 버렸다...')}}
function throwPeb(S){const j=Math.floor(Math.random()*3),fly=S.lead,el=document.createElement('div');el.className='peb';el.style.display='none';$('game').appendChild(el);const aim=document.createElement('div');aim.className='aim';aim.textContent='!';aim.style.left=JX[j]+'%';$('game').appendChild(aim);
 const p={j,land:t+fly+.45,fly,el,aim};if(S.feint&&Math.random()<S.feint){p.to=(j+1+Math.floor(Math.random()*2))%3;p.feintAt=t+.35+fly*.3}pebs.push(p);
 $('pj').classList.remove('hide');pjp('throw');const e=$('pj');e.classList.remove('throw');void e.offsetWidth;e.classList.add('throw');snd.whoosh();later(()=>{pjp('peek');$('pj').classList.add('hide')},900)}
function bumpToad(c){const e=$('toad');e.classList.remove('hop','daze');void e.offsetWidth;e.classList.add(c)}
function down(k){if(G.state!=='play'||daze>0||hopCd>0)return;const i=KEYS.indexOf(k);hopCd=.11;
 if(toad!==i){toad=i;$('toad').style.left=JX[i]+'%';bumpToad('hop');snd.step()}
 const mine=holes.filter(h=>h.j===i).sort((a,b)=>(lv[b.j]>b.y)-(lv[a.j]>a.y)||b.age-a.age);
 if(!mine.length){if(!pebs.some(p=>p.j===i)){daze=.45;bumpToad('daze');fx('개굴?',JX[i],70,'#c8f03c',false);snd.wrong()}return}
 const h=mine[0];h.hp--;snd.clap();bumpToad('hop');
 if(h.hp<=0){holes.splice(holes.indexOf(h),1);const p=document.createElement('div');p.className='patch';p.style.left=h.x+'%';p.style.top=(100-holeY(h))+'%';h.el.replaceWith(p);nPlug++;G.score+=h.crack?120:50;fx(h.crack?'꽉!':'쏙!',JX[i],56,'#ffe14d',false);snd.ok();hud()}
 else{h.el.querySelector('b').textContent='×'+h.hp;fx('영차!',JX[i],56,'#fff',false)}}
Duel({title:'깨진 항아리 막기',hint:'구멍 난 항아리 키로 두꺼비 보내기! 금은 여러 번, 팥쥐 돌은 미리 가서 튕기기',keys:{z:{icon:'hand',label:'왼쪽 항아리'},x:{icon:'hand',label:'가운데'},c:{icon:'hand',label:'오른쪽'}},begin,down});
