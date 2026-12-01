const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']});const D=__dirname+'/shots/';
const p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1.5});p.on('pageerror',e=>console.log(String(e).slice(0,300)));
await p.goto('http://127.0.0.1:8123/trail-3d.html');await p.waitForFunction(()=>window.__t&&window.__t.mode!=='load',null,{timeout:90000});
await p.evaluate(()=>{__cam.mapOn=false;__cam.map=0;const b=document.getElementById('banner');if(b)b.style.visibility='hidden'});
for(const [n,s,w] of [['o_puddle',-.6,5000],['o_log',5.6,5000],['o_branch',10.6,5000],['o_rock',14.2,3200]]){await p.evaluate(s=>{__t.s=s},s);await p.waitForTimeout(w);await p.screenshot({path:D+n+'.jpg'})}
await b.close()})();
