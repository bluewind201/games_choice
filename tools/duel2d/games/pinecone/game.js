/* 1-4 솔방울 연타 줍기: Z→X→C 순서로 번갈아 연타. 같은 키를 또 누르면 미끄덩. 도토보다 많이 주우면 승리. */
const KP={idle:'%%K_IDLE%%',a:'%%K_A%%',b:'%%K_B%%',win:'%%K_WIN%%'},DP={sneak:'%%D_SNEAK%%',smug:'%%D_SMUG%%',ouch:'%%D_OUCH%%',laugh:'%%D_LAUGH%%'};
const ORDER=['z','x','c'],TIME=15;
let mine,his,hisF,nextI,tleft,stun,streak,lastWarn;
function setCnt(id,n,l){const e=$(id);e.firstChild.nodeValue=n;e.classList.remove('pop');void e.offsetWidth;e.classList.add('pop')}
function pile(id,n){const p=$(id),want=Math.min(30,Math.floor(n/3));while(p.children.length<want)p.insertAdjacentHTML('beforeend',ICONS.cone);while(p.children.length>want)p.lastChild.remove()}
function fly(x){const f=document.createElement('div');f.className='fly';f.style.left=x+'%';f.style.bottom='26%';f.innerHTML=ICONS.cone;$('game').appendChild(f);setTimeout(()=>f.remove(),300)}
function hint(){ORDER.forEach((k,i)=>keyEl(k).classList.toggle('hint',i===nextI&&stun<=0))}
function tug(){const t=mine+his;$('tugI').style.width=(t?Math.max(6,Math.min(94,50+(mine-his)*2.2)):50)+'%'}
function begin(){mine=0;his=0;hisF=0;nextI=0;tleft=TIME;stun=0;streak=0;lastWarn=9;G.mine=0;G.his=0;G.next='z';G.stun=0;
  $('kim').src=KP.idle;$('doto').src=DP.sneak;$('kim').classList.remove('slip');setCnt('cK',0);setCnt('cD',0);pile('pK',0);pile('pD',0);tug();$('time').textContent=TIME.toFixed(1);ORDER.forEach(k=>keyEl(k).classList.remove('hint','off'));hud();$('info').style.display='none';
  countdown(['준비','주워라!'],()=>{Music.start(.3,{bass:[110,110,131,110,147,147,131,98],tune:[440,523,659,523,587,659,784,659,523,587,659,587,494,523,587,0]});hint();play(loop)})}
function loop(dt){tleft-=dt;$('time').textContent=Math.max(0,tleft).toFixed(1);
  if(stun>0){stun-=dt;G.stun=stun;if(stun<=0){ORDER.forEach(k=>keyEl(k).classList.remove('off'));hint()}}
  const prog=1-tleft/TIME,rate=3.4+prog*2.8+Math.sin(tleft*2.1)*.6;hisF+=rate*dt;
  if(hisF>=1){const n=Math.floor(hisF);hisF-=n;his+=n;G.his=his;setCnt('cD',his);pile('pD',his);tug();bump($('doto'));$('doto').src=his>mine?DP.laugh:DP.sneak}
  if(tleft<3.05&&Math.ceil(tleft)<lastWarn&&tleft>0){lastWarn=Math.ceil(tleft);say(String(lastWarn),'#fff');snd.tick()}
  if(tleft<=0){const win=mine>his;$('kim').src=win?KP.win:KP.idle;$('doto').src=win?DP.ouch:DP.laugh;G.score=mine*20+(win?(mine-his)*30:0);ORDER.forEach(k=>keyEl(k).classList.remove('hint'));
    finish(win,'나 '+mine+'개 · 도토 '+his+'개 · '+G.score+'점',mine===his?null:'내가 1등!',mine===his?'비겼다...':'졌다...')}}
function down(k){if(G.state!=='play'||stun>0)return;const i=ORDER.indexOf(k);
  if(i===nextI){mine++;streak++;G.mine=mine;nextI=(nextI+1)%3;G.next=ORDER[nextI];setCnt('cK',mine);pile('pK',mine);tug();fly(24+Math.random()*8);$('kim').src=mine%2?KP.a:KP.b;bump($('kim'));snd.step();if(streak%15===0){fx(streak+'연속!',30,42,'#ffe14d');snd.great()}G.score=mine*20;hud();hint()}
  else{stun=.5;G.stun=stun;streak=0;$('kim').src=KP.idle;const e=$('kim');e.classList.remove('slip','act');void e.offsetWidth;e.classList.add('slip');fx('미끄덩!',26,40,'#9bd0ff',false);snd.wrong();ORDER.forEach(q=>keyEl(q).classList.add('off'));hint()}}
Duel({title:'솔방울 연타 줍기',hint:'Z → X → C 순서로 번갈아 연타!',keys:{z:{icon:'cone',label:'하나'},x:{icon:'cone',label:'둘'},c:{icon:'cone',label:'셋'}},begin,down});
