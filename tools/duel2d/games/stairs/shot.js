// node shot.js <built.html> [rate=6] : plays the race with an alternating tapper that breathes at 75% and saves screenshots next to the html
const {chromium}=require('playwright');const path=require('path');
(async()=>{const b=await chromium.launch({args:['--autoplay-policy=no-user-gesture-required']});const p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1});
const errs=[];p.on('console',m=>{if(m.type()==='error')errs.push(m.text())});p.on('pageerror',e=>errs.push(String(e)));const f=path.resolve(process.argv[2]),D=path.dirname(f)+'/',rate=+(process.argv[3]||6);
await p.goto('file://'+f);await p.waitForTimeout(400);await p.screenshot({path:D+'st1_intro.jpg'});
await p.keyboard.press('Space');await p.waitForTimeout(2300);await p.screenshot({path:D+'st2_card.jpg'});
await p.waitForFunction(()=>window.__g.state==='count',null,{timeout:15000});await p.waitForTimeout(300);await p.screenshot({path:D+'st3_ready.jpg'});
await p.waitForFunction(()=>window.__g.state==='play',null,{timeout:15000});const t0=Date.now();let k='z',sh={};
const shot=async n=>{if(sh[n])return;sh[n]=1;await p.screenshot({path:D+n+'.jpg'})};
while(true){const s=await p.evaluate(()=>({st:__g.state,ks:__g.ks,cs:__g.cs,br:__g.breath,lock:__g.lock,nap:__g.nap}));if(s.st==='result')break;if(s.st!=='play'){await p.waitForTimeout(50);continue}
 if(s.nap>0&&s.ks>8)await shot('st4_nap');if(s.ks>70)await shot('st5_mid');if(s.ks>108)await shot('st6_top');
 if(s.lock>0){await p.waitForTimeout(30);continue}
 if(s.br>.75){await p.keyboard.press('x');await p.waitForTimeout(120);await shot('st7_breath');await p.waitForTimeout(460);continue}
 await p.keyboard.press(k);k=k==='z'?'c':'z';await p.waitForTimeout(1000/rate-12)}
await p.waitForTimeout(900);await p.screenshot({path:D+'st8_result.jpg'});
console.log(JSON.stringify(await p.evaluate(()=>({win:__g.win,score:__g.score,ks:__g.ks,cs:__g.cs,hearts:__g.hearts}))),'sec',((Date.now()-t0)/1000).toFixed(1),errs);await b.close()})();
