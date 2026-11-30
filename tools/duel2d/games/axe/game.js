/* 2-5 내 도끼 찾기: ① X로 낚싯바늘을 도끼 깊이에 맞춰 건지기 ② 산신령이 금·은·쇠 도끼를 섞는다. 내 쇠도끼를 Z·X·C로 고르기. */
const KP={idle:'%%K_IDLE%%',fish:'%%K_FISH%%',point:'%%K_POINT%%',win:'%%K_WIN%%'},WP={shock:'%%W_SHOCK%%',laugh:'%%W_LAUGH%%'},SP={open:'%%S_OPEN%%',shuf:'%%S_SHUF%%',angry:'%%S_ANGRY%%',clap:'%%S_CLAP%%'};
const XS=[28,50,72],KEYS=['z','x','c'],KIND=['gold','silver','iron'],ROUNDS=[{n:4,sw:.44},{n:6,sw:.36},{n:8,sw:.3},{n:10,sw:.26},{n:12,sw:.23}],NR=5;
let phase,t,axY,hook,rd,pos,found,tries;
function san(p,cls){const s=$('san');s.src=SP[p];if(cls)bump(s,cls)}
function place(i,instant){const e=$('sl'+i);e.style.left=XS[pos[i]]+'%'}
function setPhase(p){phase=p;G.phase=p;G.ironAt=pos?pos[2]:-1}
function fishStart(){setPhase('fish');t=Math.random();axY=45+Math.random()*38;G.axY=axY;$('depth').style.display='block';$('dax').style.top=axY+'%';$('dax').innerHTML=ICONS.axe;$('dz').style.top=axY+'%';$('dz').style.height='14%';$('kim').src=KP.fish;keyEl('x').classList.add('hint');hud('낚시')}
function begin(){rd=0;found=0;tries=0;pos=[0,1,2];$('game').classList.remove('pickmode');$('san').classList.remove('in');[0,1,2].forEach(i=>{const e=$('sl'+i);e.className='slot '+KIND[i];e.querySelector('.ax').innerHTML=ICONS.axe;e.style.setProperty('--sw','.4s');place(i)});
  $('kim').src=KP.idle;$('wd').src=WP.shock;$('depth').style.display='none';KEYS.forEach(k=>keyEl(k).classList.remove('hint','off'));keyEl('z').classList.add('off');keyEl('c').classList.add('off');setPhase('wait');
  countdown(['준비','건져라!'],()=>{Music.start(.48,{bass:[110,110,165,110,98,98,147,123],tune:[440,0,523,0,659,0,523,440,392,0,494,0,587,0,494,392]});play(loop);fishStart()})}
function loop(dt){if(phase==='fish'){t+=dt;const p=.5-.5*Math.cos(t/.95*Math.PI*2);hook=8+p*86;G.hook=hook;$('dhook').style.top=hook+'%';$('dline').style.height=hook+'%'}}
function sansinIn(){$('depth').style.display='none';keyEl('x').classList.remove('hint');setPhase('wait');shake();flash();snd.splash();snd.slam();const s=$('san');s.src=SP.open;s.classList.add('in');fx('첨벙!',50,40,'#9bd0ff');$('wd').src=WP.shock;bump($('wd'),'ouch');$('kim').src=KP.idle;
  later(()=>talk('이 중에 네 도끼가 어느 것이냐?',1500,70,12),500);later(()=>{$('game').classList.add('pickmode');KEYS.forEach(k=>keyEl(k).classList.remove('off'));round()},2000)}
function round(){const r=ROUNDS[rd];G.round=rd;hud((rd+1)+'/'+NR+'판');setPhase('show');san('open');$('kim').src=KP.idle;[0,1,2].forEach(i=>{const e=$('sl'+i);e.classList.add('in');e.classList.remove('covd','pick');e.style.setProperty('--sw',r.sw+'s');place(i)});
  later(()=>{[0,1,2].forEach(i=>$('sl'+i).classList.add('covd'));snd.whoosh();san('shuf','act')},1100);
  later(()=>{setPhase('shuffle');let k=0;const step=()=>{if(G.state!=='play')return;if(k>=r.n){setPhase('pick');san('open');$('kim').src=KP.point;talk('골라라!',900,70,12);return}
      const a=Math.floor(Math.random()*3);let b=(a+1+Math.floor(Math.random()*2))%3;const ia=pos.indexOf(a),ib=pos.indexOf(b);pos[ia]=b;pos[ib]=a;G.ironAt=pos[2];
      [[ia,'hop'],[ib,'hop2']].forEach(([i,c])=>{const e=$('sl'+i);e.classList.remove('hop','hop2');void e.offsetWidth;e.classList.add(c);place(i)});snd.tick();bump($('san'),'act');k++;later(step,r.sw*1000+60)};step()},1500)}
function reveal(){[0,1,2].forEach(i=>$('sl'+i).classList.remove('covd'))}
function down(k){if(G.state!=='play')return;
  if(phase==='fish'&&k==='x'){tries++;if(Math.abs(hook-axY)<=7){G.score+=tries===1?300:150;hud();snd.great();fx('걸렸다!',50,30,'#ffe14d');bump($('kim'));setPhase('wait');keyEl('x').classList.remove('hint');
      later(()=>mash({type:'single',key:'x',title:'끌어올려라!',sub:'X를 마구 연타해서 도끼를 건져라!',icon:'axe',start:.4,rival:.14,time:6,win:'건졌다!',lose:'줄이 풀렸다!'},win=>{play(loop);if(win){found=1;sansinIn()}else{G.hearts--;hud();if(G.hearts<=0){setPhase('wait');later(()=>finish(false,'도끼를 못 건졌어요 · '+G.score+'점',null,'놓쳤다...'),400)}else{talk('다시 낚아라!',900);fishStart()}}}),500)}
    else{G.hearts--;hud();snd.wrong();fx('헛챔질!',50,30,'#fff',false);shake();if(G.hearts<=0){setPhase('wait');later(()=>finish(false,'도끼를 못 건졌어요 · '+G.score+'점',null,'놓쳤다...'),500)}}}
  else if(phase==='pick'){const slot=KEYS.indexOf(k),i=pos.indexOf(slot);setPhase('wait');reveal();const e=$('sl'+i);e.classList.add('pick');
    if(i===2){G.score+=300+rd*100;hud();san('clap','act');$('kim').src=KP.win;bump($('kim'));$('wd').src=WP.laugh;fx('정직하구나!',50,34,'#ffe14d');snd.great();rd++;
      later(()=>{if(rd>=ROUNDS.length){finish(true,'내 쇠도끼를 '+NR+'번 다 찾음 · '+G.score+'점','찾았다!')}else round()},1500)}
    else{G.hearts--;hud();san('angry','ouch');$('wd').src=WP.shock;fx(i===0?'욕심쟁이!':'그건 은도끼다!',50,34,'#ff6b6b',false);snd.bad();shake();
      later(()=>{if(G.hearts<=0)finish(false,'찾은 횟수 '+rd+'번 · '+G.score+'점',null,'틀렸다...');else round()},1500)}}}
Duel({title:'내 도끼 찾기',hint:'도끼를 건지고, 내 쇠도끼를 골라라!',keys:{z:{icon:'axe',label:'왼쪽'},x:{icon:'axe',label:'가운데'},c:{icon:'axe',label:'오른쪽'}},begin,down});
