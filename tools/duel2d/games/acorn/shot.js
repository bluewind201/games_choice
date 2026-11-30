const T0=Date.now();const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--autoplay-policy=no-user-gesture-required']});const p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1});
const errs=[];p.on('console',m=>{if(m.type()==='error')errs.push(m.text())});p.on('pageerror',e=>errs.push(String(e)));
await p.goto('file://'+__dirname+'/acorn-2d-duel.html');await p.waitForTimeout(400);await p.screenshot({path:__dirname+'/o1_intro.jpg'});
await p.keyboard.press('Space');await p.waitForTimeout(900);await p.screenshot({path:__dirname+'/o2_cut.jpg'});await p.waitForTimeout(1400);await p.screenshot({path:__dirname+'/o3_card.jpg'});
await p.waitForFunction(()=>window.__g.state==='play',null,{timeout:15000});
let shots=0,shotF=0;const K=['z','x','c'];
while(true){const s=await p.evaluate(()=>({st:window.__g.state,big:window.__g.lanes.some(L=>L.big&&L.st==='up'),w:window.__g.wave,l:window.__g.lanes.map(L=>({st:L.st,t:L.t,f:L.fake,d:L.dur}))}));
 if(s.st==='result')break;
 if(s.st==='mash'||s.st==='mashwait'||s.st==='mashend'){if(s.st==='mash'){await p.keyboard.press(await p.evaluate(()=>window.__g.mashKey));if(!global.ms){global.ms=1;await p.waitForTimeout(600);await p.screenshot({path:__dirname+'/oM_mash.jpg'})}}await p.waitForTimeout(25);continue}
 for(let i=0;i<3;i++){const L=s.l[i];if(L.st==='up'&&!L.f&&L.t>.25){if(shots<1){shots++;await p.screenshot({path:__dirname+'/o4_up.jpg'})}await p.keyboard.press(K[i]);if(shots===1){shots++;await p.waitForTimeout(90);await p.screenshot({path:__dirname+'/o5_slap.jpg'})}}
  if(s.big&&!global.bg){global.bg=1;await p.screenshot({path:__dirname+'/oB_big.jpg'})}
  if(L.st==='up'&&L.f&&L.t>.3&&!shotF){shotF=1;await p.screenshot({path:__dirname+'/o6_fake.jpg'})}}
 await p.waitForTimeout(30)}
await p.waitForTimeout(500);await p.screenshot({path:__dirname+'/o7_win.jpg'});
console.log('sec',(Date.now()-T0)/1000);console.log('win',JSON.stringify(await p.evaluate(()=>({s:window.__g.score,h:window.__g.hearts,stamp:document.getElementById('stamp').textContent,sum:document.getElementById('rsum').textContent}))),errs);
await p.keyboard.press('Space');let sf=0;
while(true){const st=await p.evaluate(()=>window.__g.state);if(st==='result')break;if(!sf&&await p.evaluate(()=>window.__g.hearts<3)){sf=1;await p.screenshot({path:__dirname+'/o8_steal.jpg'})}await p.waitForTimeout(60)}
await p.waitForTimeout(500);await p.screenshot({path:__dirname+'/o9_fail.jpg'});
console.log('fail',JSON.stringify(await p.evaluate(()=>({h:window.__g.hearts,stamp:document.getElementById('stamp').textContent,sum:document.getElementById('rsum').textContent}))),errs);
await b.close()})();
