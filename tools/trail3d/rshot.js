const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']});const p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1});
const errs=[];p.on('console',m=>{if(m.type()==='error')errs.push(m.text().slice(0,300))});p.on('pageerror',e=>errs.push(String(e).slice(0,300)));const D=__dirname+'/';
await p.goto('file://'+D+'../race/race-duel.html#auto');await p.waitForFunction(()=>window.__r&&window.__r.state!=='load',null,{timeout:60000});
const sh={};const shot=async n=>{if(sh[n])return;sh[n]=1;await p.screenshot({path:D+n+'.jpg'})};const t0=Date.now();
while(Date.now()-t0<90000){const s=await p.evaluate(()=>({st:__r.state,x:__r.x,rx:__r.rx,h:__r.hurdle,v:__r.v}));if(s.st==='count')await shot('r0_count');if(s.x>8)await shot('r1_run');if(s.x>20&&s.h)await shot('r2_hurdle');if(s.x>60&&s.v>7)await shot('r3_fast');if(s.st==='done'){await p.waitForTimeout(1200);await shot('r4_done');break}await p.waitForTimeout(100)}
console.log(JSON.stringify(await p.evaluate(()=>({st:__r.state,x:__r.x,rx:__r.rx,t:__r.time,win:__r.win}))),errs);await b.close()})();
