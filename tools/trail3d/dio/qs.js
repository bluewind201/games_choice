const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']});const D=__dirname+'/shots/';const tag=process.argv[2]||'q',ex=process.argv[3]||'';
for(const [n,h,js] of [['walk','#noblur'+ex,()=>{__cam.mapOn=false;__cam.map=0}],['meet','#res=w&noblur'+ex,()=>{}]]){const p=await b.newPage({viewport:{width:1280,height:720}});p.on('pageerror',e=>console.log(String(e).slice(0,300)));
await p.goto('http://127.0.0.1:8123/trail-3d.html'+h);await p.waitForFunction(()=>window.__t&&window.__t.mode!=='load',null,{timeout:90000});await p.evaluate(js);await p.waitForTimeout(6000);await p.evaluate(()=>{const b=document.getElementById('banner');if(b)b.style.display='none'});await p.screenshot({path:D+tag+'_'+n+'.jpg'});await p.close()}
await b.close()})();
