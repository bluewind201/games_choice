/* 4-1 무릎 보호대 감기: 오른쪽에서 오는 음표가 원에 닿을 때 그 키. 긴 음표는 꾹 누르고 끝에서 뗀다(꽉 조이기).
   헛누름·틀린 키·너무 오래 누르기는 아픔이 쌓인다. 부하 직원이 지나갈 땐 손을 떼고 가만히(누르면 들킨다). 보호대 75% 이상 감으면 승리. */
const BJ={sit:'%%BJ_SIT%%',ouch:'%%BJ_OUCH%%',proud:'%%BJ_PROUD%%'},KP={wrap:'%%K_WRAP%%',win:'%%K_WIN%%',panic:'%%K_PANIC%%'};
const HIT=.13,PERF=.06,LEAD=2.1,HX=12,KEYS=['z','x','c'];
let notes,hides,t,pain,holdN,hits,total,lvl,shown,caught,endT;
function rnd(n){return Math.floor(Math.random()*n)}
function chart(){notes=[];hides=[];let tm=1.4;const S=[{T:.56,n:22,half:0,hold:.1,hideAt:[]},{T:.46,n:26,half:.25,hold:.2,hideAt:[10]},{T:.39,n:30,half:.35,hold:.2,hideAt:[8,20]}];let prev='';
 S.forEach((s,si)=>{notes.push({mark:si,t:tm-.6});for(let b=0;b<s.n;b++){if(s.hideAt.includes(b)){hides.push({t:tm,d:2.6,si});tm+=2.6+s.T;continue}
   let k=KEYS[rnd(3)];if(k===prev&&Math.random()<.5)k=KEYS[(KEYS.indexOf(k)+1)%3];prev=k;
   if(Math.random()<s.hold&&b<s.n-1){const len=s.T*(2+rnd(2));notes.push({t:tm,k,len,si});tm+=len+s.T;continue}
   notes.push({t:tm,k,si});if(Math.random()<s.half){tm+=s.T/2;notes.push({t:tm,k:KEYS[(KEYS.indexOf(k)+1+rnd(2))%3],si})}
   tm+=s.T*(Math.random()<.25&&si<2?2:1)}tm+=1.2});
 total=notes.filter(n=>n.k).length;endT=tm}
function x(n){return HX+(n.t-t)/LEAD*(96-HX)}
function bjp(p){$('bj').src=BJ[p]}function kp(p){$('kim').src=KP[p]}
function begin(){chart();t=0;pain=0;holdN=null;hits=0;lvl=0;caught={};$('notes').innerHTML='';notes.forEach(n=>{if(!n.k)return;n.el=document.createElement('div');n.el.className='nt '+n.k;n.el.innerHTML=(n.len?'<i class="tail" style="width:'+(n.len/LEAD*(96-HX)/0.74*100/12*1.0)+'%"></i>':'')+n.k.toUpperCase();n.el.style.display='none';$('notes').appendChild(n.el)});
 bjp('sit');kp('wrap');$('sub').style.left='-20%';draw();sync();hud('1단계');countdown(['준비','시작!'],()=>{Music.start(.56,{tune:[392,0,440,0,494,0,440,0,392,0,330,0,294,0,330,0]});play(loop)})}
function draw(){$('painI').style.height=Math.min(100,pain*100)+'%';const w=hits/total;$('bandI').style.width=Math.min(100,w*100)+'%';$('bandT').textContent='보호대 '+Math.floor(w*100)+'%'}
function hurt(msg,amt){pain+=amt;fx(msg,60,40,'#ff8a8a',false);snd.wrong();if(pain>=1){pain=.35;G.hearts--;hud();bjp('ouch');const e=$('bj');e.classList.remove('ouch');void e.offsetWidth;e.classList.add('ouch');talk('아야야야! 살살 좀 해!',1200,60,40);shake();snd.bad();later(()=>bjp('sit'),800);if(G.hearts<=0)end(false,'부장님이 비명을 질렀다...')}draw()}
function hideAt(){return hides.find(h=>t>=h.t-.9&&t<h.t+h.d)}
function sync(){G.t=t;G.pain=pain;let k=null,hold=holdN?holdN.k:null,h=hideAt();
 if(holdN&&t>=holdN.t+holdN.len-.03)hold=null;
 if(!h){const n=notes.find(n=>n.k&&!n.done&&Math.abs(n.t-t)<.045);if(n){if(n.len)hold=n.k;else k=n.k}}else hold=null;G.bot={k,hold,wait:15}}
function loop(dt){t+=dt;pain=Math.max(0,pain-dt*.22);
 for(const n of notes){if(n.mark!=null){if(!n.seen&&t>=n.t){n.seen=1;if(n.mark>lvl){lvl=n.mark;hud((lvl+1)+'단계');Music.T=[.56,.46,.39][lvl];talk(['','부장님 무릎이 떨린다! 빨라진다!','부하 직원들이 줄줄이 온다!'][lvl],1400,50,30);if(G.hearts<3){G.hearts++;hud()}}}continue}
  if(n.done)continue;const px=x(n);if(px<100+((n.len||0)/LEAD*84)){n.el.style.display='flex';n.el.style.left=px+'%'}
  if(n===holdN){n.el.style.left=HX+'%';const tl=n.el.querySelector('.tail');if(tl){const rem=Math.max(0,n.t+n.len-t);tl.style.width=(rem/LEAD*84/.74*100/12)+'%'}if(t>n.t+n.len+.3){hurt('너무 세게 조였다!',.35);n.done=1;n.el.remove();holdN=null}continue}
  if(t>n.t+HIT){n.done=1;n.el.style.opacity=.25;later(()=>n.el.remove(),200);fx('놓쳤다',HX+4,22,'#ddd',false);G.score=Math.max(0,G.score-10);hud()}}
 /* subordinate walk-by */
 const h=hideAt();$('hush').classList.toggle('on',!!h);$('lane').classList.toggle('hide',!!h);
 if(h){if(!h.warned){h.warned=1;snd.warn();bjp('proud')}const k=(t-(h.t-.9))/(h.d+.9);$('sub').style.left=(-15+k*130)+'%'}else if(hides.some(q=>q.warned&&!q.over&&t>=q.t+q.d)){hides.forEach(q=>{if(q.warned&&t>=q.t+q.d&&!q.over){q.over=1;if(!q.caught){G.score+=200;fx('안 들켰다!',50,50,'#3ddc84');snd.great()}}});bjp('sit')}
 draw();sync();
 if(t>endT){const w=hits/total;end(w>=.75,w>=.75?'':'보호대가 헐렁하다...')}}
function end(win,msg){G.state='ending';const pct=Math.floor(hits/total*100);if(win){G.score+=G.hearts*200;kp('win');bjp('proud');later(()=>finish(true,'보호대 '+pct+'% · '+G.score+'점','꽉 감았다!'),700)}else{kp('panic');bjp('ouch');later(()=>finish(false,'보호대 '+pct+'% · '+G.score+'점',null,msg),700)}}
function down(k){if(G.state!=='play')return;const e=$('kim');e.classList.remove('tug');void e.offsetWidth;e.classList.add('tug');
 const h=hideAt();if(h&&t>=h.t-.35){if(!h.caught){h.caught=1;G.hearts--;hud();fx('부장님 들켰다!',50,50,'#ff8a8a');talk('부장님, 무릎 아프세요?',1300,30,40);shake();snd.bad();if(G.hearts<=0)end(false,'부하 직원한테 다 들켰다...')}return}
 const n=notes.filter(n=>n.k&&!n.done&&n!==holdN&&Math.abs(n.t-t)<=HIT).sort((a,b)=>Math.abs(a.t-t)-Math.abs(b.t-t))[0];
 if(!n){hurt('헛손질! 아파!',.22);$('hitL').className='bad';return}
 if(n.k!==k){hurt('거기 아니야!',.18);n.done=1;n.el.remove();$('hitL').className='bad';return}
 const perf=Math.abs(n.t-t)<PERF;$('hitL').className='ok';
 if(n.len){holdN=n;n.el.classList.add('held');snd.ok();fx('꾹!',HX+6,22,'#ffe14d',false);return}
 n.done=1;n.el.remove();hits++;G.score+=perf?60:40;hud();fx(perf?'착!':'슥',HX+6,22,perf?'#ffe14d':'#fff',false);perf?snd.clap():snd.step();draw()}
function up(k){if(!holdN||holdN.k!==k||G.state!=='play')return;const n=holdN,endt=n.t+n.len,d=endt-t;holdN=null;n.done=1;n.el.remove();
 if(d>.25){fx('덜 조였다',HX+6,22,'#ddd',false);G.score+=10;hits+=.5}else{hits+=2;G.score+=120;fx('꽉!',HX+6,22,'#3ddc84');snd.great();total+=1}hud();draw()}
Duel({title:'무릎 보호대 감기',hint:'음표가 원에 닿을 때 그 키! 긴 음표는 꾹 눌렀다 끝에서 떼기. 부하 직원이 오면 손 떼!',keys:{z:{icon:'cloth',label:'감기'},x:{icon:'cloth',label:'돌리기'},c:{icon:'cloth',label:'조이기'}},begin,down,up});
