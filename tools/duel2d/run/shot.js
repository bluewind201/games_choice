const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--autoplay-policy=no-user-gesture-required']});const p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1});
const errs=[];p.on('console',m=>{if(m.type()==='error')errs.push(m.text())});p.on('pageerror',e=>errs.push(String(e)));const D=__dirname+'/';
await p.goto('file://'+D+'kr-run-2d.html');await p.waitForTimeout(600);await p.screenshot({path:D+'r1_start.jpg'});
const force=async win=>{await p.waitForFunction(()=>window.__g&&window.__g.state==='intro',null,{timeout:10000});const name=p.url().split('/').pop().split('#')[0];
  await p.keyboard.press('Space');await p.waitForFunction(()=>['play','demo','count'].includes(window.__g.state),null,{timeout:20000});await p.waitForTimeout(300);
  await p.evaluate(w=>{window.__g.score=window.__g.score||500;if(typeof end==='function'&&typeof _def==='undefined')end(w);else if(typeof _def==='undefined')finish(w);else finish(w,'테스트')},win);
  await p.waitForTimeout(400);const lbl=await p.evaluate(()=>document.getElementById('again').textContent);await p.keyboard.press('Space');await p.waitForFunction(()=>!!window.__run,null,{timeout:10000});await p.waitForTimeout(500);return name+':'+lbl};
const log=[];
// lose twice at the first duel, then win through
await p.keyboard.press('Space');log.push(await force(false));await p.screenshot({path:D+'r2_lose.jpg'});
for(let i=0;i<40;i++){const r=await p.evaluate(()=>window.__run);if(r.end)break;if(i===5)await p.screenshot({path:D+'r3_mid.jpg'});await p.keyboard.press('Space');log.push(await force(true))}
await p.waitForTimeout(1200);await p.screenshot({path:D+'r4_end.jpg'});
console.log(log.join(' | '));console.log(JSON.stringify(await p.evaluate(()=>window.__run)),errs);
// lives out path
await p.keyboard.press('Space');await p.waitForTimeout(300);for(let i=0;i<3;i++){await p.keyboard.press('Space');await force(false)}
await p.screenshot({path:D+'r5_out.jpg'});console.log(JSON.stringify(await p.evaluate(()=>window.__run)),errs);
await b.close()})();
