const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--autoplay-policy=no-user-gesture-required']});const p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1});
const errs=[];p.on('console',m=>{if(m.type()==='error')errs.push(m.text())});p.on('pageerror',e=>errs.push(String(e)));const D=__dirname+'/';
await p.goto('file://'+D+'pinecone-2d-duel.html');await p.waitForTimeout(400);await p.screenshot({path:D+'o1_intro.jpg'});
await p.keyboard.press('Space');await p.waitForTimeout(2300);await p.screenshot({path:D+'o3_card.jpg'});
await p.waitForFunction(()=>window.__g.state==='play',null,{timeout:15000});
let n=0;
while(true){const s=await p.evaluate(()=>({st:window.__g.state,k:window.__g.next,stun:window.__g.stun,brk:window.__g.brk}));if(s.st==='result')break;
 n++;if(n===40){await p.keyboard.press(s.k);await p.keyboard.press(s.k==='z'?'c':'z');await p.waitForTimeout(150);await p.screenshot({path:D+'o5_slip.jpg'})}
 else if(s.stun<=0&&s.brk<=0)await p.keyboard.press(s.k);
 if(n===25)await p.screenshot({path:D+'o4_play.jpg'});
 await p.waitForTimeout(125)}
await p.waitForTimeout(500);await p.screenshot({path:D+'o7_win.jpg'});
console.log('win',JSON.stringify(await p.evaluate(()=>({m:window.__g.mine,h:window.__g.his,stamp:document.getElementById('stamp').textContent,sum:document.getElementById('rsum').textContent}))),errs);
await p.keyboard.press('Space');await p.waitForFunction(()=>window.__g.state==='result',null,{timeout:60000});await p.waitForTimeout(500);await p.screenshot({path:D+'o9_fail.jpg'});
console.log('fail',JSON.stringify(await p.evaluate(()=>({stamp:document.getElementById('stamp').textContent,sum:document.getElementById('rsum').textContent}))),errs);
await b.close()})();
