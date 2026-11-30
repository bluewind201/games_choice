/* 1-4 솔방울 연타 줍기: Z→X→C 순서로 번갈아 연타. 같은 키를 또 누르면 미끄덩. 도토보다 많이 주우면 승리. */
const KP={idle:'%%K_IDLE%%',a:'%%K_A%%',b:'%%K_B%%',win:'%%K_WIN%%'},DP={sneak:'%%D_SNEAK%%',smug:'%%D_SMUG%%',ouch:'%%D_OUCH%%',laugh:'%%D_LAUGH%%'};
const ORDER=['z','x','c'],RDS=[{t:10,dir:1,flip:0,msg:'1판! Z → X → C'},{t:10,dir:-1,flip:0,msg:'2판! 거꾸로 C → X → Z'},{t:12,dir:1,flip:1,msg:'3판! 방향이 자꾸 바뀐다'}];
let mine,his,hisF,nextI,tleft,stun,streak,lastWarn,rd,dir,flipT,brk;
function setCnt(id,n,l){const e=$(id);e.firstChild.nodeValue=n;e.classList.remove('pop');void e.offsetWidth;e.classList.add('pop')}
function pile(id,n){const p=$(id),want=Math.min(30,Math.floor(n/3));while(p.children.length<want)p.insertAdjacentHTML('beforeend',ICONS.cone);while(p.children.length>want)p.lastChild.remove()}
function fly(x){const f=document.createElement('div');f.className='fly';f.style.left=x+'%';f.style.bottom='26%';f.innerHTML=ICONS.cone;$('game').appendChild(f);setTimeout(()=>f.remove(),300)}
function hint(){ORDER.forEach((k,i)=>keyEl(k).classList.toggle('hint',i===nextI&&stun<=0&&brk<=0))}
function tug(){const t=mine+his;$('tugI').style.width=(t?Math.max(6,Math.min(94,50+(mine-his)*2.2)):50)+'%'}
function setDir(d){dir=d;G.dir=d;const e=$('dir');e.textContent=d>0?'Z → X → C':'C → X → Z';e.style.color=d>0?'#ffe14d':'#9bd0ff';e.classList.remove('pop');void e.offsetWidth;e.classList.add('pop')}
function startRound(){const r=RDS[rd];G.round=rd;tleft=r.t;lastWarn=9;flipT=r.flip?2.5+Math.random()*1.5:99;setDir(r.dir);nextI=r.dir>0?0:2;G.next=ORDER[nextI];stun=0;G.stun=0;brk=1.7;G.brk=brk;ORDER.forEach(k=>keyEl(k).classList.remove('off','hint'));hud((rd+1)+'/3판');talk(r.msg,1500);snd.warn();$('time').textContent=r.t.toFixed(1)}
function begin(){mine=0;his=0;hisF=0;streak=0;rd=0;G.mine=0;G.his=0;
  $('kim').src=KP.idle;$('doto').src=DP.sneak;$('kim').classList.remove('slip');setCnt('cK',0);setCnt('cD',0);pile('pK',0);pile('pD',0);tug();ORDER.forEach(k=>keyEl(k).classList.remove('hint','off'));$('dir').textContent='';
  countdown(['준비','주워라!'],()=>{Music.start(.3,{bass:[110,110,131,110,147,147,131,98],tune:[440,523,659,523,587,659,784,659,523,587,659,587,494,523,587,0]});startRound();play(loop)})}
function loop(dt){if(brk>0){brk-=dt;G.brk=brk;if(brk<=0){say('시작!','#fff');later(()=>{$('count').textContent=''},400);snd.ok();hint()}return}
  const r=RDS[rd];tleft-=dt;$('time').textContent=Math.max(0,tleft).toFixed(1);
  if(stun>0){stun-=dt;G.stun=stun;if(stun<=0){ORDER.forEach(k=>keyEl(k).classList.remove('off'));hint()}}
  if(r.flip){flipT-=dt;if(flipT<=0&&tleft>1.2){flipT=2.2+Math.random()*1.6;setDir(-dir);fx('방향 바꿔!',50,30,'#fff',false);snd.warn();hint()}}
  const prog=1-tleft/r.t,rate=4.3+rd*.6+prog*2+Math.sin(tleft*2.1)*.6;hisF+=rate*dt;
  if(hisF>=1){const n=Math.floor(hisF);hisF-=n;his+=n;G.his=his;setCnt('cD',his);pile('pD',his);tug();bump($('doto'));$('doto').src=his>mine?DP.laugh:DP.sneak}
  if(tleft<3.05&&Math.ceil(tleft)<lastWarn&&tleft>0){lastWarn=Math.ceil(tleft);say(String(lastWarn),'#fff');snd.tick()}
  if(tleft<=0){$('count').textContent='';rd++;if(rd<RDS.length){Music.T=rd===1?.28:.26;startRound();return}
    const win=mine>his;$('kim').src=win?KP.win:KP.idle;$('doto').src=win?DP.ouch:DP.laugh;G.score=mine*20+(win?(mine-his)*30:0);ORDER.forEach(k=>keyEl(k).classList.remove('hint'));
    finish(win,'나 '+mine+'개 · 도토 '+his+'개 · '+G.score+'점',mine===his?null:'내가 1등!',mine===his?'비겼다...':'졌다...')}}
function down(k){if(G.state!=='play'||stun>0||brk>0)return;const i=ORDER.indexOf(k);
  if(i===nextI){mine++;streak++;G.mine=mine;nextI=(nextI+dir+3)%3;G.next=ORDER[nextI];setCnt('cK',mine);pile('pK',mine);tug();fly(24+Math.random()*8);$('kim').src=mine%2?KP.a:KP.b;bump($('kim'));snd.step();if(streak%20===0){fx(streak+'연속!',30,42,'#ffe14d');snd.great()}G.score=mine*20;hud();hint()}
  else{stun=.55;G.stun=stun;streak=0;$('kim').src=KP.idle;const e=$('kim');e.classList.remove('slip','act');void e.offsetWidth;e.classList.add('slip');fx('미끄덩!',26,40,'#9bd0ff',false);snd.wrong();ORDER.forEach(q=>keyEl(q).classList.add('off'));hint()}}
Duel({title:'솔방울 연타 줍기',hint:'화살표 순서대로 번갈아 연타! 3판 합계로 승부',keys:{z:{icon:'cone',label:'하나'},x:{icon:'cone',label:'둘'},c:{icon:'cone',label:'셋'}},begin,down});
