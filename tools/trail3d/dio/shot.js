const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']});const p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1.5});
const errs=[];p.on('console',m=>{if(m.type()==='error')errs.push(m.text().slice(0,300))});p.on('pageerror',e=>errs.push(String(e).slice(0,300)));const D=__dirname+'/shots/';
await p.goto('http://127.0.0.1:8123/trail-3d.html#auto'+(process.argv[2]||''));await p.waitForFunction(()=>window.__t&&window.__t.mode!=='load',null,{timeout:60000});
const sh={};const shot=async n=>{if(sh[n])return;sh[n]=1;await p.screenshot({path:D+n+'.jpg'})};const t0=Date.now();let lm='';
while(Date.now()-t0<260000){const s=await p.evaluate(()=>({m:__t.mode,s:__t.s,h:__t.h,warn:__t.warn,log:__t.log,t:__t.time}));
 if(s.m!==lm){console.log(s.t.toFixed(1),s.m,s.s.toFixed(1));lm=s.m}
 if(s.m==='meet'){await p.waitForTimeout(4000);await shot('s9_meet');break}
 if(s.m==='walk'){if(s.s>.6&&s.s<2)await shot('o_puddle');if(s.s>11.4&&s.s<12.9)await shot('o_branch');if(s.s>15.5&&s.s<18.6)await shot('o_rock');if(s.s>-2&&s.s<5)await shot('s1_walk');if(s.log)await shot('s2_jump');if(s.s>36)await shot('s5_walk2');if(s.s>53)await shot('s8_walk3')}
 if(s.m==='rope'){if(s.h>3&&!s.warn)await shot('s3_rope');if(s.warn)await shot('s4_rock')}
 if(s.m==='wall'){if(s.h>1)await shot('s6_wall0');if(s.h>5)await shot('s7_wall')}
 await p.waitForTimeout(120)}
console.log(JSON.stringify(await p.evaluate(()=>({m:__t.mode,time:__t.time,falls:__t.falls}))),errs);await b.close()})();
