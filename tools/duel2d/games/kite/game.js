/* 4-2 바람 읽기 (연 날리기): 판마다 ① 깃발로 바람을 읽어 맞바람이 꾸준할 때만 X로 연을 띄우고(뒷바람·가짜 돌풍엔 추락)
   ② 15초 동안 Z·C로 연을 바람길 칸에 두고 까마귀를 피하며, 상승 기류엔 X 연타. 세 판 높이 합이 나그네 연보다 높으면 승리. */
const LX=[23,50,77],KP={idle:'%%K_IDLE%%',pull:'%%K_PULL%%',fail:'%%K_FAIL%%',win:'%%K_WIN%%'},CROW='%%CROW%%',FLY=15;
const ST=[{wchg:3.4,crow:0,up:5,fake:0,rv:7.4},{wchg:2.6,crow:2.6,up:4.5,fake:.25,rv:8.2},{wchg:2,crow:1.7,up:4,fake:.4,rv:9}];
const WIND={calm:{tf:'rotate(0deg) scale(.5,1)',txt:'잠잠'},head:{tf:'scaleX(-1)',txt:'맞바람'},back:{tf:'scaleX(1)',txt:'뒷바람'},side:{tf:'scaleX(-1) rotate(35deg) scale(.8)',txt:'옆바람'}};
let round,phase,t,pt,wind,windT,stable,col,alt,rAlt,total,rTotal,strm,soonT,nextStrm,crows,crowT,upT,upOn,upN,launchT,fakeT;
function setWind(w){wind=w;stable=0;$('flag').style.transform='translate(-8%,-100%) '+WIND[w].tf;$('wtag').textContent=WIND[w].txt;$('wtag').className=w==='head'?'ok':''}
function kp(p){$('kim').src=KP[p]}
function begin(){round=0;total=0;rTotal=0;kp('idle');startRound();sync()}
function startRound(){upOn=0;$('up').classList.remove('on');phase='launch';pt=0;t=0;alt=0;rAlt=0;col=1;crows=[];document.querySelectorAll('.crow').forEach(e=>e.remove());setWind('calm');windT=1.2;launchT=9;fakeT=0;['lz0','lz1','lz2'].forEach(i=>$(i).className='lanez');
 $('kite').classList.remove('fall','hit');$('kite').style.left='30%';$('kite').style.top='80%';$('rkite').style.left='72%';$('rkite').style.top='80%';draw();sync();
 hud((round+1)+'번째 판');const go=()=>{Music.start(.44,{tune:[659,0,784,0,880,0,784,659,587,0,659,0,523,0,0,0]});play(loop);talk('깃발이 내 쪽으로 꾸준히 날릴 때(맞바람) X로 띄워!',1800,50,24)};
 if(round===0)countdown(['준비','시작!'],go);else{G.state='count';later(()=>countdown(['준비','시작!'],go),300)}}
function draw(){const kx=LX[col],ky=58-Math.min(46,alt/25*46);if(phase==='fly'){$('kite').style.left=kx+'%';$('kite').style.top=Math.max(12,ky)+'%'}
 const rx=74,ry=Math.max(12,58-Math.min(46,rAlt/25*46));if(phase!=='launch'){$('rkite').style.left=rx+'%';$('rkite').style.top=ry+'%'}
 const k=$('kite').getBoundingClientRect(),s=$('stage').getBoundingClientRect();const px=(k.left+k.width/2-s.left)/s.width*100,py=(k.top+k.height/2-s.top)/s.height*100;$('strP').setAttribute('d','M30 70 Q'+((30+px)/2)+' '+((70+py)/2+8)+' '+px+' '+py);
 const r=$('rkite').getBoundingClientRect(),rx2=(r.left+r.width/2-s.left)/s.width*100,ry2=(r.top+r.height/2-s.top)/s.height*100;$('strR').setAttribute('d','M72 70 Q'+((72+rx2)/2)+' '+((70+ry2)/2+8)+' '+rx2+' '+ry2);
 const mx=25*3;$('aK').style.height=Math.min(100,(total+alt)/mx*100)+'%';$('aR').style.height=Math.min(100,(rTotal+rAlt)/mx*100)+'%'}
function sync(){G.phase=phase;G.wind=wind;G.stable=stable;G.col=col;G.strm=strm;G.t=t;let k=null;
 if(phase==='launch'&&wind==='head'&&stable>.7)k='x';
 if(phase==='fly'){if(upOn)k='x';else{let want=strm;const c=crows.find(c=>!c.done&&c.lane===want&&c.y>-5&&c.y<40);if(c)want=[0,1,2].find(l=>l!==c.lane&&Math.abs(l-strm)===1)??want;if(want!=null&&want!==col)k=want<col?'z':'c'}}
 G.bot={k,wait:k==='x'&&upOn?45:90}}
function loop(dt){t+=dt;const S=ST[round];
 if(phase==='launch'){stable+=dt;windT-=dt;launchT-=dt;
  if(fakeT>0){fakeT-=dt;if(fakeT<=0){fakeT=0;setWind(Math.random()<.5?'back':'side');windT=1+Math.random()*.6}}
  if(windT<=0){const opts=['calm','head','back','side'].filter(w=>w!==wind);const w=Math.random()<.4?'head':opts[Math.floor(Math.random()*opts.length)];setWind(w);windT=w==='head'?1.6+Math.random():1.1+Math.random()*.8;if(w==='head'&&Math.random()<S.fake){fakeT=.45;windT=99}}
  if(launchT<=0){crash('해가 기운다! 늦었다!');return}
  /* rival launches after a while */
  draw();sync();return}
 /* flight */
 pt+=dt;nextStrm-=dt;if(nextStrm<=.9&&soonT==null){soonT=1;let n;do{n=Math.floor(Math.random()*3)}while(n===strm);G.next=n;$('lz'+n).className='lanez soon'}
 if(nextStrm<=0){strm=G.next;soonT=null;['lz0','lz1','lz2'].forEach((id,i)=>$(id).className='lanez'+(i===strm?' wind':''));nextStrm=S.wchg*(.8+Math.random()*.4)}
 alt+=(col===strm?1.9:-1.1)*dt;alt=Math.max(0,alt);rAlt+=dt*(S.rv/FLY)*(1.6+.5*Math.sin(t*1.3));
 if(S.crow){crowT-=dt;if(crowT<=0){crowT=S.crow*(.7+Math.random()*.6);const l=Math.floor(Math.random()*3),e=document.createElement('img');e.className='crow';e.src=CROW;$('game').appendChild(e);crows.push({lane:l,y:-14,el:e});snd.tick()}}
 for(const c of crows){if(c.done)continue;c.y+=dt*42;c.el.style.left=(10+LX[c.lane]*.8)+'%';c.el.style.top=(12+c.y*.46)+'%';const ky=58-Math.min(46,alt/25*46);if(c.lane===col&&Math.abs((12+c.y*.46)-Math.max(12,ky))<6){c.done=1;c.el.remove();alt=Math.max(0,alt-4);G.score=Math.max(0,G.score-80);const k=$('kite');k.classList.remove('hit');void k.offsetWidth;k.classList.add('hit');fx('까악! 연이 휘청!',LX[col],40,'#ff8a8a');shake();snd.bad();hud()}if(c.y>120){c.done=1;c.el.remove()}}
 crows=crows.filter(c=>!c.done);
 upT-=dt;if(upT<=0&&!upOn){upOn=2;upN=0;$('up').classList.add('on');snd.warn()}if(upOn){upOn-=dt;if(upOn<=0){upOn=0;$('up').classList.remove('on');upT=S.up*(.8+Math.random()*.4);if(upN>=8){fx('쭉쭉 올라간다!',50,40,'#3ddc84');snd.great()}}}
 G.score+=Math.round(dt*(col===strm?20:0));if(Math.floor(pt*4)%4===0)hud();
 draw();sync();
 if(pt>=FLY){phase='done';total+=alt;rTotal+=rAlt;G.score+=Math.round(alt*30);hud();const lead=total-rTotal;talk(lead>=0?'나그네 연보다 '+lead.toFixed(1)+'m 높다!':'나그네 연이 '+(-lead).toFixed(1)+'m 앞선다!',1500,50,24);round++;
  if(round>=3){end(total>rTotal,'나그네 연이 더 높이 날았다...');return}G.state='between';Music.stop();later(()=>{if(G.hearts<3){G.hearts++;hud()}startRound()},1700)}}
function crash(msg){launchT=99;G.hearts--;hud();kp('fail');const k=$('kite');k.style.left='30%';k.style.top='70%';k.classList.add('fall');k.style.top='95%';fx(msg,40,40,'#ff8a8a');shake();snd.bad();
 if(G.hearts<=0){end(false,'연이 다 부서졌다...');return}later(()=>{if(G.state!=='play')return;k.classList.remove('fall');k.style.top='80%';kp('idle');launchT=9;setWind('calm');windT=1},1100)}
function launch(){phase='fly';pt=0;strm=Math.floor(Math.random()*3);nextStrm=ST[round].wchg;soonT=null;crowT=2;upT=ST[round].up;upOn=0;['lz0','lz1','lz2'].forEach((id,i)=>$(id).className='lanez'+(i===strm?' wind':''));col=1;alt=2;
 kp('pull');fx('이륙!',30,50,'#ffe14d');snd.great();G.score+=Math.round(150+Math.max(0,launchT)*20);hud();$('rkite').style.top='50%'}
function end(win,msg){G.state='ending';Music.stop();$('up').classList.remove('on');if(win){G.score+=G.hearts*200;kp('win');later(()=>finish(true,'내 연 '+total.toFixed(1)+'m · 나그네 '+rTotal.toFixed(1)+'m · '+G.score+'점','하늘 높이!'),700)}else{kp('fail');later(()=>finish(false,'내 연 '+total.toFixed(1)+'m · 나그네 '+rTotal.toFixed(1)+'m · '+G.score+'점',null,msg),700)}}
function down(k){if(G.state!=='play')return;
 if(phase==='launch'){if(k!=='x')return;if(wind==='head'&&stable>.35&&fakeT<=0)launch();else crash(wind==='head'?'너무 성급했다!':WIND[wind].txt+'에 띄우면 안 돼!');return}
 if(phase!=='fly')return;
 if(k==='x'){if(upOn){upN++;alt+=.32;G.score+=10;const e=$('kim');e.classList.remove('jump');void e.offsetWidth;e.classList.add('jump');snd.step()}else snd.wrong();return}
 col=Math.max(0,Math.min(2,col+(k==='z'?-1:1)));snd.tick()}
Duel({title:'바람 읽기 · 연 날리기',hint:'깃발이 내 쪽(왼쪽)으로 꾸준히 날리면 맞바람, X로 이륙! 날면 Z·C로 바람길 칸 따라가기',keys:{z:{icon:'cheer',label:'왼쪽'},x:{icon:'hand',label:'이륙·연타'},c:{icon:'cheer',label:'오른쪽'}},begin,down});
