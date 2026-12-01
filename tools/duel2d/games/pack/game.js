/* 4-5 배낭 짐 싸기: 물건이 하나씩 나오면 무게대로 Z(아래·무거운 것) X(가운데) C(위·가벼운 것)에 넣는다. 한 판에 무거운·보통·가벼운 것이 하나씩.
   2단계부터 부장님 특명("소주는 맨 위!")을 기억해야 하고, 3단계엔 "허리 아프니 거꾸로!" 판이 섞인다. 단계 끝마다 지퍼 잠그기 연타. */
const IT=[{n:'물 2리터',w:0,f:'%%I_WATER%%'},{n:'버너',w:0,f:'%%I_BURNER%%'},{n:'코펠 냄비',w:0,f:'%%I_POT%%'},{n:'수박 한 통',w:0,f:'%%I_MELON%%'},{n:'부장님 아령',w:0,f:'%%I_DUMBBELL%%'},
 {n:'김밥',w:1,f:'%%I_GIMBAP%%'},{n:'보온병',w:1,f:'%%I_THERMOS%%'},{n:'사과 봉지',w:1,f:'%%I_APPLE%%'},{n:'라면 묶음',w:1,f:'%%I_RAMEN%%'},
 {n:'과자 봉지',w:2,f:'%%I_SNACK%%'},{n:'수건',w:2,f:'%%I_TOWEL%%'},{n:'우비',w:2,f:'%%I_RAINCOAT%%'},{n:'부채',w:2,f:'%%I_FAN%%'}];
const SOJU={n:'소주',w:1,f:'%%I_SOJU%%'},PAD={n:'파스',w:2,f:'%%I_PATCH%%'};
const KEYS=['z','x','c'],SL=['아래','가운데','위'],STG=[{r:5,time:3},{r:5,time:2.4,sp:.6},{r:6,time:1.8,sp:.5,rev:.45}],BJP={point:'%%BJ_POINT%%',angry:'%%BJ_ANGRY%%',happy:'%%BJ_HAPPY%%'},KP={pack:'%%K_PACK%%',panic:'%%K_PANIC%%',win:'%%K_WIN%%'};
let si,ri,queue,cur,tLeft,rev,spec,ok,miss,t,waitT,stTotal;
function pick3(){const by=[0,1,2].map(w=>IT.filter(i=>i.w===w));return by.map(a=>a[Math.floor(Math.random()*a.length)])}
function bjp(p){$('bj').src=BJP[p]}function kp(p){$('kim').src=KP[p]}
function yell(){const e=$('bj');e.classList.remove('yell');void e.offsetWidth;e.classList.add('yell')}
function clearBag(){[0,1,2].forEach(i=>{$('s'+i).innerHTML='<small>'+SL[i]+' · '+'ZXC'[i]+'</small>'})}
function begin(){si=0;ri=0;ok=0;miss=0;t=0;cur=null;waitT=0;stTotal=STG.reduce((a,s)=>a+s.r,0);clearBag();bjp('point');kp('pack');$('item').classList.remove('on');$('order').classList.remove('on');sync();hud('1단계');
 countdown(['준비','시작!'],()=>{Music.start(.45,{tune:[523,587,659,0,523,0,440,0,494,523,587,0,494,0,392,0]});newRound()})}
function rndTxt(){$('rnd').textContent=(ri+1)+'/'+STG[si].r+'판'}
function newRound(){const S=STG[si];clearBag();queue=pick3();rev=!!(S.rev&&Math.random()<S.rev&&ri>0);spec=null;
 if(S.sp&&Math.random()<S.sp){const sp=Math.random()<.5?SOJU:PAD,slot=Math.floor(Math.random()*3);spec={it:sp,slot};
  /* the special item replaces the item that would normally go to that slot */
  const normal=rev?2-slot:slot;queue=queue.filter(q=>q.w!==normal);queue.push(sp);}
 queue.sort(()=>Math.random()-.5);rndTxt();
 let msg='';if(rev)msg+='허리 아프니까 <em>거꾸로!</em><br><small>가벼운 걸 아래에</small>';if(spec)msg+=(msg?'<br>':'')+'<em>'+spec.it.n+'</em>는 맨 <em>'+SL[spec.slot]+'</em>에!';
 if(msg){$('order').innerHTML=msg;$('order').classList.add('on');yell();snd.warn();G.state='play';waitT=rev&&spec?2.4:1.7;G.order=1;if(G.state==='play')play(loop);later(()=>{$('order').classList.remove('on');G.order=0;nextItem()},waitT*1000)}
 else{play(loop);nextItem()}}
function slotFor(it){if(spec&&it===spec.it)return spec.slot;return rev?2-it.w:it.w}
function nextItem(){if(G.state!=='play')return;cur=queue.shift();if(!cur){roundDone();return}tLeft=STG[si].time;$('itI').src=cur.f;$('itN').textContent=cur.n;const e=$('item');e.classList.remove('on');void e.offsetWidth;e.classList.add('on');snd.tick()}
function roundDone(){cur=null;$('item').classList.remove('on');ri++;G.score+=100;hud();
 if(ri>=STG[si].r){/* stage end: zip it */later(()=>{if(G.state!=='play')return;mash({type:si===2?'switch':si===1?'alt':'single',key:'x',time:si===2?6:5,title:'지퍼 잠그기!',sub:si===0?'X 키를 마구 연타!':undefined,icon:'cloth',per:.034,rival:.16+si*.03,win:'지퍼 잠갔다!',lose:'짐이 터졌다!',rimg:BJP.happy},(win)=>{
   if(!win){G.hearts--;hud();$('bag').classList.add('wob');if(G.hearts<=0){end(false,'짐이 와르르 쏟아졌다...');return}}else{G.score+=250;hud()}
   si++;ri=0;if(si>=STG.length){end(true);return}hud((si+1)+'단계');Music.T=[.45,.4,.35][si];talk(['','부장님 특명이 내려온다! 잘 기억해!','거꾸로 판도 나온다! 정신 차려!'][si],1500,50,30);if(G.hearts<3){G.hearts++;hud()}later(newRound,1500)})},500)}
 else later(newRound,450)}
function sync(){G.cur=cur?slotFor(cur):null;G.tLeft=tLeft;G.bot={k:cur&&!G.order&&tLeft<STG[si].time-.35?KEYS[slotFor(cur)]:null,wait:90}}
function loop(dt){t+=dt;if(cur&&!G.order){tLeft-=dt;$('itTI').style.width=Math.max(0,tLeft/STG[si].time*100)+'%';$('itTI').style.background=tLeft<.8?'#ff4d4d':'#3ddc84';if(tLeft<=0){wrong('시간 초과!');}}sync()}
function wrong(msg){miss++;G.hearts--;hud();$('bag').classList.remove('wob');void $('bag').offsetWidth;$('bag').classList.add('wob');bjp('angry');yell();talk(msg==='시간 초과!'?'뭐 해! 해 떨어진다!':'아이고 허리야! 그게 왜 거기 들어가!',1100,70,30);fx(msg,50,40,'#ff8a8a');shake();snd.bad();kp('panic');later(()=>{if(G.state==='play'){bjp('point');kp('pack')}},800);
 if(G.hearts<=0){end(false,'부장님 허리가 나갔다...');return}/* put the item where it belongs and move on */const s=slotFor(cur);place(cur,s);nextItem()}
function place(it,s){const im=document.createElement('img');im.src=it.f;$('s'+s).appendChild(im)}
function end(win,msg){G.state='ending';cur=null;$('item').classList.remove('on');if(win){G.score+=G.hearts*200;bjp('happy');kp('win');later(()=>finish(true,'짐 '+ok+'개 제자리 · 실수 '+miss+'번 · '+G.score+'점','배낭 완성!'),700)}else{bjp('angry');kp('panic');later(()=>finish(false,'짐 '+ok+'개 제자리 · '+G.score+'점',null,msg),700)}}
function down(k){if(G.state!=='play'||!cur||G.order)return;const s=KEYS.indexOf(k),want=slotFor(cur);const e=$('kim');e.classList.remove('put');void e.offsetWidth;e.classList.add('put');
 if($('s'+s).querySelector('img')&&s!==want){wrong('자리가 찼어!');return}
 if(s!==want){wrong(SL[s]+' 아니야!');return}
 ok++;const fast=tLeft>STG[si].time*.5;G.score+=fast?80:50;hud();place(cur,s);fx(fast?'척!':'쏙',50,30,fast?'#ffe14d':'#fff',false);fast?snd.great():snd.ok();nextItem()}
Duel({title:'배낭 짐 싸기',hint:'무거운 건 Z 아래, 보통은 X 가운데, 가벼운 건 C 위! 부장님 특명은 꼭 기억',keys:{z:{icon:'stone',label:'아래'},x:{icon:'bottle',label:'가운데'},c:{icon:'cloth',label:'위'}},begin,down});
