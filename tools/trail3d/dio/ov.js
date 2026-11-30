const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']});const p=await b.newPage({viewport:{width:1280,height:720}});
p.on('pageerror',e=>console.log(String(e).slice(0,300)));
await p.goto('http://127.0.0.1:8123/trail-3d.html#noblur');await p.waitForFunction(()=>window.__t&&window.__t.mode!=='load',null,{timeout:90000});
const cams=JSON.parse(process.argv[2]);let i=0;for(const c of cams){await p.evaluate(c=>{window.DBGCAM=c},c);await p.waitForTimeout(2500);await p.screenshot({path:__dirname+'/shots/ov'+(i++)+'.jpg'})}
await b.close()})();
