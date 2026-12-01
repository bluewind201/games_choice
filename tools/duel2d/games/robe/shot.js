const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--autoplay-policy=no-user-gesture-required']});const p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1});
const errs=[];p.on('console',m=>{if(m.type()==='error')errs.push(m.text())});p.on('pageerror',e=>errs.push(String(e)));const D=__dirname+'/';const K=['z','x','c'];
await p.goto('file://'+D+'robe-2d-duel.html');await p.waitForTimeout(400);await p.screenshot({path:D+'o1_intro.jpg'});
await p.keyboard.press('Space');await p.waitForTimeout(2300);await p.screenshot({path:D+'o3_card.jpg'});
async function run(good,tag){await p.waitForFunction(()=>window.__g.state==='play',null,{timeout:15000});const sh={};let nshot=0;
 const shot=async(n,w)=>{if(tag!=='w'||sh[n])return;sh[n]=1;if(w)await p.waitForTimeout(w);await p.screenshot({path:D+n+'.jpg'})};
 while(true){const s=await p.evaluate(()=>({st:window.__g.state,ph:window.__g.phase,a:window.__g.ans,up:[0,1,2].map(i=>document.getElementById('p'+i).classList.contains('up')?(document.getElementById('p'+i).querySelector('img')?'d':'r'):'')}));if(s.st==='result')break;if(s.st==='mash'){if(typeof good==='undefined'||good)await p.keyboard.press(await p.evaluate(()=>window.__g.mashKey));if(!global.mshot){global.mshot=1;await p.waitForTimeout(500);await p.screenshot({path:D+'oM_mash.jpg'})}await p.waitForTimeout(22);continue}if(s.st.startsWith('mash')){await p.waitForTimeout(30);continue}
  if(s.ph==='watch'){if(s.up.includes('r'))await shot('o4_robe',60);if(s.up.includes('d'))await shot('o5_doto',60)}
  if(s.ph==='pick'){await shot('o6_pick',200);await p.keyboard.press(K[good?s.a:(s.a+1)%3]);await p.waitForTimeout(350);await shot('o7_found',0);if(!good&&!sh.w){sh.w=1;await p.screenshot({path:D+'o8_wrong.jpg'})}await p.waitForTimeout(400)}
  await p.waitForTimeout(25)}
 await p.waitForTimeout(500);await p.screenshot({path:D+'oR_'+tag+'.jpg'});
 console.log(tag,JSON.stringify(await p.evaluate(()=>({h:window.__g.hearts,stamp:document.getElementById('stamp').textContent,sum:document.getElementById('rsum').textContent}))),errs)}
await run(true,'w');await p.keyboard.press('Space');await run(false,'f');await b.close()})();
