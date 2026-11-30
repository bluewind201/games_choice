/* 2-2 계곡 메아리: 선녀가 부른 음(Z 낮은 음, X 가운데 음, C 높은 음)을 순서대로 따라 부른다. 소절 4개. */
const KP={idle:'%%K_IDLE%%',sing:'%%K_SING%%',win:'%%K_WIN%%'},FP={sing:'%%F_SING%%',watch:'%%F_WATCH%%',listen:'%%F_LISTEN%%',joy:'%%F_JOY%%'};
const KEYS=['z','x','c'],FREQ={z:392,x:494,c:587},NIC={z:'noteLo',x:'noteMid',c:'noteHi'},PHR=[{n:3,T:.55},{n:4,T:.48},{n:5,T:.43},{n:6,T:.39},{n:7,T:.35},{n:8,T:.32},{n:9,T:.3}];
let ph,seq,idx,phase,cells;
function sing(k,who){const f=FREQ[k];tone(f,.34,'triangle',.26);tone(f*2,.2,'sine',.06);tone(f,.3,'triangle',.07,0,aNow()+.28);tone(f,.25,'triangle',.03,0,aNow()+.56);
  const n=document.createElement('div');n.className='note';n.innerHTML=ICONS[NIC[k]];n.querySelector('g').setAttribute('fill',COL[k]);n.style.left=(who==='k'?20:80)+'%';n.style.top='52%';n.style.setProperty('--dx',(who==='k'?'340%':'-340%'));$('game').appendChild(n);setTimeout(()=>n.remove(),900);
  later(()=>{const e=document.createElement('div');e.className='echo';e.style.borderColor=COL[k];$('game').appendChild(e);setTimeout(()=>e.remove(),700)},260)}
function build(){const t=$('track');t.innerHTML='';cells=seq.map(k=>{const c=document.createElement('div');c.className='cell';c.style.background=COL[k];c.innerHTML=ICONS[NIC[k]]+'<small>'+LBL[k]+'</small>';t.appendChild(c);return c})}
function setPhase(p){phase=p;G.phase=p;G.seq=seq;G.idx=idx}
function demo(fresh){const P=PHR[ph];if(fresh){seq=[];for(let i=0;i<P.n;i++){let k;do{k=KEYS[Math.floor(Math.random()*3)]}while(i>1&&k===seq[i-1]&&k===seq[i-2]);seq.push(k)}}
  idx=0;build();setPhase('demo');hud((ph+1)+'/'+PHR.length+'소절');$('turn').textContent='선녀 언니가 부른다';$('turn').style.color='#ffb3d1';$('kim').src=KP.idle;$('kim').classList.add('dim');$('fy').classList.remove('dim');KEYS.forEach(k=>keyEl(k).classList.add('off'));
  seq.forEach((k,i)=>later(()=>{if(G.state!=='play')return;cells.forEach((c,j)=>c.classList.toggle('now',j===i));$('fy').src=FP.sing;bump($('fy'));sing(k,'f')},500+i*P.T*1000));
  later(()=>{if(G.state!=='play')return;cells.forEach(c=>{c.classList.remove('now');c.classList.add('hide')});$('fy').src=FP.listen;$('fy').classList.add('dim');$('kim').classList.remove('dim');$('turn').textContent='따라 불러라!';$('turn').style.color='#ffe14d';KEYS.forEach(k=>keyEl(k).classList.remove('off'));snd.tick();setPhase('echo')},500+seq.length*P.T*1000+250)}
function begin(){ph=0;seq=[];idx=0;$('kim').src=KP.idle;$('fy').src=FP.watch;$('track').innerHTML='';$('turn').textContent='';setPhase('wait');
  countdown(['준비','들어 봐!'],()=>{Music.start(.5,{bass:[1]});play(()=>{});demo(true)})}
function down(k){if(G.state!=='play'||phase!=='echo')return;const c=cells[idx];
  if(k===seq[idx]){c.classList.remove('hide');c.classList.add('ok','now');later(()=>c.classList.remove('now'),160);$('kim').src=KP.sing;bump($('kim'));sing(k,'k');G.score+=100;hud();idx++;G.idx=idx;
    if(idx>=seq.length){setPhase('wait');G.score+=100*(ph+1);hud();later(()=>{fx('메아리 성공!',50,40,'#ffe14d');snd.great();$('fy').src=FP.sing;$('fy').classList.remove('dim');bump($('fy'));$('kim').src=KP.win},350);
      later(()=>{ph++;if(ph>=PHR.length){$('turn').textContent='';finale({type:'switch',title:'야호 메아리 대결!',sub:'불 켜진 음을 따라가며 연타!',icon:'noteHi',rival:.15,win:'야호!'},()=>'소절 '+PHR.length+'개 성공 · '+G.score+'점','메아리 성공!','음치다...')}else{Music.T=PHR[ph].T;demo(true)}},1500)}}
  else{setPhase('wait');c.classList.remove('hide');c.classList.add('bad');G.hearts--;hud();snd.wrong();snd.bad();shake();fx('삑!',20,40,'#ff6b6b',false);$('kim').src=KP.idle;$('fy').src=FP.watch;$('fy').classList.remove('dim');bump($('fy'),'ouch');
    later(()=>{if(G.hearts<=0)finish(false,'성공한 소절 '+ph+'개 · '+G.score+'점',null,'음치다...');else{talk('다시 들어 봐!',900);demo(false)}},1100)}}
Duel({title:'계곡 메아리',hint:'선녀 언니의 노래를 듣고 그대로 따라 불러라!',keys:{z:{icon:'noteLo',label:'낮은 음'},x:{icon:'noteMid',label:'가운데 음'},c:{icon:'noteHi',label:'높은 음'}},begin,down});
