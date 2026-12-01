const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--autoplay-policy=no-user-gesture-required']});const p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1});
const errs=[];p.on('console',m=>{if(m.type()==='error')errs.push(m.text())});p.on('pageerror',e=>errs.push(String(e)));const D=__dirname+'/';const K=['z','x','c'];
await p.goto('file://'+D+'axe-2d-duel.html');await p.waitForTimeout(400);await p.screenshot({path:D+'o1_intro.jpg'});
await p.keyboard.press('Space');await p.waitForTimeout(2300);await p.screenshot({path:D+'o3_card.jpg'});
async function run(good,tag){await p.waitForFunction(()=>window.__g.state==='play',null,{timeout:15000});const sh={};
 const shot=async(n,w)=>{if(tag!=='w'||sh[n])return;sh[n]=1;if(w)await p.waitForTimeout(w);await p.screenshot({path:D+n+'.jpg'})};
 while(true){const s=await p.evaluate(()=>({st:window.__g.state,ph:window.__g.phase,h:window.__g.hook,a:window.__g.axY,i:window.__g.ironAt,r:window.__g.round}));if(s.st==='result')break;if(s.st==='mash'){if(typeof good==='undefined'||good)await p.keyboard.press(await p.evaluate(()=>window.__g.mashKey));if(!global.mshot){global.mshot=1;await p.waitForTimeout(500);await p.screenshot({path:D+'oM_mash.jpg'})}await p.waitForTimeout(22);continue}if(s.st.startsWith('mash')){await p.waitForTimeout(30);continue}
  if(s.ph==='fish'){await shot('o4_fish',300);if(good?Math.abs(s.h-s.a)<5:Math.abs(s.h-s.a)>25){await p.keyboard.press('x');await p.waitForTimeout(good?900:300);await shot('o5_sansin',600)}}
  if(s.ph==='show')await shot('o6_show',500);
  if(s.ph==='shuffle'&&s.r===1)await shot('o7_shuffle',700);
  if(s.ph==='pick'){await p.waitForTimeout(250);const i=await p.evaluate(()=>window.__g.ironAt);await shot('o8_pick',0);await p.keyboard.press(K[good?i:(i+1)%3]);await p.waitForTimeout(500);await shot('o9_right',0);await p.waitForTimeout(300)}
  await p.waitForTimeout(16)}
 await p.waitForTimeout(500);await p.screenshot({path:D+'oR_'+tag+'.jpg'});
 console.log(tag,JSON.stringify(await p.evaluate(()=>({h:window.__g.hearts,stamp:document.getElementById('stamp').textContent,sum:document.getElementById('rsum').textContent}))),errs)}
await run(true,'w');await p.keyboard.press('Space');
// fail path 2: fish ok then pick wrong
await p.waitForFunction(()=>window.__g.state==='play',null,{timeout:15000});let wr=0;
while(true){const s=await p.evaluate(()=>({st:window.__g.state,ph:window.__g.phase,h:window.__g.hook,a:window.__g.axY}));if(s.st==='result')break;if(s.st==='mash'){if(typeof good==='undefined'||good)await p.keyboard.press(await p.evaluate(()=>window.__g.mashKey));if(!global.mshot){global.mshot=1;await p.waitForTimeout(500);await p.screenshot({path:D+'oM_mash.jpg'})}await p.waitForTimeout(22);continue}if(s.st.startsWith('mash')){await p.waitForTimeout(30);continue}
 if(s.ph==='fish'&&Math.abs(s.h-s.a)<5){await p.keyboard.press('x');await p.waitForTimeout(900)}
 if(s.ph==='pick'){await p.waitForTimeout(250);const i=await p.evaluate(()=>window.__g.ironAt);await p.keyboard.press(K[(i+1)%3]);await p.waitForTimeout(500);if(!wr){wr=1;await p.screenshot({path:D+'oW_wrong.jpg'})}await p.waitForTimeout(300)}
 await p.waitForTimeout(16)}
await p.waitForTimeout(500);await p.screenshot({path:D+'oR_f.jpg'});
console.log('f',JSON.stringify(await p.evaluate(()=>({h:window.__g.hearts,stamp:document.getElementById('stamp').textContent,sum:document.getElementById('rsum').textContent}))),errs);
await b.close()})();
