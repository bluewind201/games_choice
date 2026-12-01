const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--autoplay-policy=no-user-gesture-required']});const p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1});
const errs=[];p.on('console',m=>{if(m.type()==='error')errs.push(m.text())});p.on('pageerror',e=>errs.push(String(e)));const D=__dirname+'/';
await p.goto('file://'+D+'photo-2d-duel.html');await p.waitForTimeout(400);await p.screenshot({path:D+'o1_intro.jpg'});
await p.keyboard.press('Space');await p.waitForTimeout(900);await p.screenshot({path:D+'o2_cut.jpg'});await p.waitForTimeout(1400);await p.screenshot({path:D+'o3_card.jpg'});
await p.waitForFunction(()=>window.__g.state==='play',null,{timeout:15000});
let sh=0,sc=0;const t0=Date.now();
while(true){const s=await p.evaluate(()=>({st:window.__g.state,a:window.__g.allOpen,w:window.__g.winT,shot:window.__g.shot}));if(s.st==='result')break;if(s.st==='mash'){if(typeof good==='undefined'||good)await p.keyboard.press(await p.evaluate(()=>window.__g.mashKey));if(!global.mshot){global.mshot=1;await p.waitForTimeout(500);await p.screenshot({path:D+'oM_mash.jpg'})}await p.waitForTimeout(22);continue}if(s.st.startsWith('mash')){await p.waitForTimeout(30);continue}
 if(!sc&&!s.a&&s.shot===2){sc=1;await p.screenshot({path:D+'o4_chaos.jpg'})}
 if(s.a&&s.w>.05){await p.keyboard.press('x');if(!sh&&s.shot===2){sh=1;await p.waitForTimeout(450);await p.screenshot({path:D+'o5_shot.jpg'})}await p.waitForTimeout(300)}
 await p.waitForTimeout(25)}
await p.waitForTimeout(500);await p.screenshot({path:D+'o7_win.jpg'});
console.log('win',(Date.now()-t0)/1000,JSON.stringify(await p.evaluate(()=>({s:window.__g.score,h:window.__g.hearts,stamp:document.getElementById('stamp').textContent,sum:document.getElementById('rsum').textContent}))),errs);
await p.keyboard.press('Space');await p.waitForFunction(()=>window.__g.state==='play',null,{timeout:15000});let sf=0;
while(true){const s=await p.evaluate(()=>({st:window.__g.state,a:window.__g.allOpen}));if(s.st==='result')break;if(s.st==='mash'){if(typeof good==='undefined'||good)await p.keyboard.press(await p.evaluate(()=>window.__g.mashKey));if(!global.mshot){global.mshot=1;await p.waitForTimeout(500);await p.screenshot({path:D+'oM_mash.jpg'})}await p.waitForTimeout(22);continue}if(s.st.startsWith('mash')){await p.waitForTimeout(30);continue}if(s.a===false){await p.keyboard.press('x');if(!sf){sf=1;await p.waitForTimeout(500);await p.screenshot({path:D+'o8_bad.jpg'})}await p.waitForTimeout(1300)}await p.waitForTimeout(40)}
await p.waitForTimeout(500);await p.screenshot({path:D+'o9_fail.jpg'});
console.log('fail',JSON.stringify(await p.evaluate(()=>({h:window.__g.hearts,stamp:document.getElementById('stamp').textContent,sum:document.getElementById('rsum').textContent}))),errs);
await b.close()})();
