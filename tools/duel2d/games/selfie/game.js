/* 3-1 셀카봉 앵글: 흔들리는 화면을 Z·C로 붙잡아 준표 얼굴과 단풍 가지가 함께 들어올 때 X로 찰칵. 눈 감았을 때나 등산객이 가릴 때 찍으면 실패. */
const JP={v:'%%J_V%%',blink:'%%J_BLINK%%',cry:'%%J_CRY%%'},HK=['%%H_LADY%%','%%H_GRAMPS%%'];
const ROUNDS=7,FACE=36,LEAF=74,VW=50,TOL=[5.5,5,4.5,4,3.6,3.2,2.8],WIND=[16,20,25,30,35,40,46],TLIM=[9,9,8,8,7,7,6.5];
let rd,fxp,vel,wt,wph,blinkT,nextBlink,passX,passDir,passOn,tLeft,goodN,busy;
function jp(p){$('jp').src=JP[p]}
function okNow(){const c=(FACE+LEAF)/2;return Math.abs(fxp-c)<=TOL[rd]+((VW-(LEAF-FACE))/2-6)}
function blocked(){return passOn&&Math.abs(passX-FACE)<9}
function startRound(){busy=false;tLeft=TLIM[rd];fxp=rd%2?78:32;vel=0;blinkT=0;nextBlink=1.2+Math.random()*1.5;passOn=rd>=2;if(passOn){passDir=Math.random()<.5?1:-1;passX=passDir>0?-12:112;$('pass').src=HK[rd%2];$('pass').style.display='block';$('pass').style.transform='translateX(-50%) scaleX('+(passDir>0?-1:1)+')'}else $('pass').style.display='none';jp('v');hud((rd+1)+'번째 사진')}
function begin(){rd=0;goodN=0;wt=0;wph=Math.random()*9;G.rd=0;$('album').innerHTML=Array(ROUNDS).fill('<span></span>').join('');startRound();draw();countdown(['준비','시작!'],()=>{Music.start(.42,{tune:[659,784,880,784,659,587,523,587,659,784,1047,880,784,659,587,523]});play(loop)})}
function draw(){$('vf').style.left=fxp+'%';$('vf').classList.toggle('ok',okNow()&&blinkT<=0&&!blocked());$('tfill').style.width=Math.max(0,tLeft/TLIM[rd]*100)+'%';if(passOn)$('pass').style.left=passX+'%';G.fx=fxp;G.ok=okNow()&&blinkT<=0&&!blocked();G.vel=vel;G.c=(FACE+LEAF)/2}
function mark(good){$('album').children[rd].className=good?'g':'b';$('album').children[rd].textContent=good?'O':'X'}
function next(good,why){busy=true;mark(good);if(good){goodN++;const near=Math.abs(fxp-(FACE+LEAF)/2)<1.6;G.score+=near?300:200;fx(near?'인생샷!':'찰칵! 좋아요!',50,40,'#ffe14d');near?snd.great():snd.ok();flash()}else{G.hearts--;fx(why,50,40,'#ff8a8a');jp('cry');snd.bad();shake()}hud();
  later(()=>{if(G.state!=='play')return;if(G.hearts<=0){finish(false,'건진 사진 '+goodN+'장 · '+G.score+'점',null,'조회수 폭망...');return}rd++;G.rd=rd;if(rd>=ROUNDS){finish(true,'인생샷 '+goodN+'장 · '+G.score+'점','떡상!');return}startRound()},900)}
function loop(dt){if(busy)return;wt+=dt;const W=WIND[rd];vel+=(Math.sin(wt*1.7+wph)*W+Math.sin(wt*3.1+wph*2)*W*.6)*dt;vel*=Math.pow(.25,dt);fxp+=vel*dt;if(fxp<26){fxp=26;vel=Math.abs(vel)*.4}if(fxp>84){fxp=84;vel=-Math.abs(vel)*.4}
  if(blinkT>0){blinkT-=dt;if(blinkT<=0)jp('v')}else{nextBlink-=dt;if(nextBlink<=0){blinkT=.55+rd*.05;nextBlink=1.3+Math.random()*(2.6-rd*.2);jp('blink')}}
  if(passOn){passX+=passDir*(9+rd*1.6)*dt;if(passX>114||passX<-14){passDir*=-1}}
  tLeft-=dt;draw();if(tLeft<=0)next(false,'시간 초과!')}
function down(k){if(G.state!=='play'||busy)return;if(k==='z'){vel-=13;snd.step()}else if(k==='c'){vel+=13;snd.step()}else{snd.clap();const c=(FACE+LEAF)/2;if(blocked())next(false,'등산객이 가렸어요!');else if(blinkT>0)next(false,'눈을 감았어요!');else if(!okNow())next(false,fxp<c?'단풍이 잘렸어요!':'얼굴이 잘렸어요!');else next(true)}}
Duel({title:'셀카봉 앵글',hint:'Z·C로 화면을 붙잡고, 준표와 단풍이 다 들어오면 X로 찰칵!',keys:{z:{icon:'hand',label:'왼쪽'},x:{icon:'camera',label:'찰칵'},c:{icon:'hand',label:'오른쪽'}},begin,down});
