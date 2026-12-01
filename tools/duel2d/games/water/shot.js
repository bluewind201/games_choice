// node shot.js <html> <outdir> : auto-play once well (win) and once badly (lose); screenshots + summary
const {chromium}=require('playwright');const [,,F,O]=process.argv;
(async()=>{const b=await chromium.launch({args:['--autoplay-policy=no-user-gesture-required']});const p=await b.newPage({viewport:{width:1280,height:720}});
const errs=[];p.on('pageerror',e=>errs.push(String(e)));await p.goto('file://'+require('path').resolve(F));await p.waitForTimeout(400);await p.screenshot({path:O+'/w1_intro.jpg'});
await p.keyboard.press('Space');await p.waitForTimeout(2300);await p.screenshot({path:O+'/w2_card.jpg'});await p.waitForTimeout(2200);await p.screenshot({path:O+'/w3_count.jpg'});
async function run(good,tag){await p.waitForFunction(()=>window.__g.state==='play',null,{timeout:20000});const t0=Date.now();let shots=0;
 while(true){const s=await p.evaluate(()=>({st:window.__g.state,f:window.__g.front,a:window.__g.ask,n:window.__g.hs.filter(h=>h.state!=='gone').length}));if(s.st!=='play'&&s.st!=='count')break;
  if(good&&s.a){await p.waitForTimeout(250);await p.keyboard.press({r:'z',y:'x',g:'c'}[s.f])}
  if(s.n>=3&&shots<3&&Date.now()-t0>(shots+1)*12000){shots++;await p.screenshot({path:O+'/w4_play'+shots+'_'+tag+'.jpg'})}
  await p.waitForTimeout(60)}
 await p.waitForTimeout(800);await p.screenshot({path:O+'/w5_res_'+tag+'.jpg'});console.log(tag,(Date.now()-t0)/1000+'s',await p.evaluate(()=>document.getElementById('rsum').textContent+' / '+document.getElementById('stamp').textContent),errs)}
await run(true,'win');await p.keyboard.press('Space');await run(false,'lose');await b.close()})();
