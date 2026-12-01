const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']});const D=__dirname+'/shots/';
const p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1.5});const errs=[];p.on('pageerror',e=>errs.push(String(e).slice(0,300)));p.on('console',m=>{if(m.type()==='error')errs.push(m.text().slice(0,200))});
await p.goto('http://127.0.0.1:8123/trail-3d.html#noblur');await p.waitForFunction(()=>window.__t&&window.__t.mode!=='load',null,{timeout:90000});
await p.evaluate(()=>{__cam.mapOn=false;__cam.map=0;const b=document.getElementById('banner');if(b)b.style.visibility='hidden'});await p.waitForTimeout(1500);
const key=(t,k)=>p.evaluate(([t,k])=>window.dispatchEvent(new KeyboardEvent(t,{key:k,code:'Key'+k.toUpperCase(),bubbles:true})),[t,k]);
await p.screenshot({path:D+'n_idle.jpg'});
for(let i=0;i<14;i++){const k=i%2?'c':'z';await key('keydown',k);await key('keyup',k);await p.waitForTimeout(90)}
await p.screenshot({path:D+'n_run.jpg'});
await p.evaluate(()=>{__t.s=10.9});for(let i=0;i<10;i++){const k=i%2?'c':'z';await key('keydown',k);await key('keyup',k);await p.waitForTimeout(90)}
await p.evaluate(()=>{for(const k of ['z','c'])window.dispatchEvent(new KeyboardEvent('keydown',{key:k,bubbles:true}));for(const k of ['z','c'])window.dispatchEvent(new KeyboardEvent('keyup',{key:k,bubbles:true}))});
await p.waitForTimeout(700);console.log(await p.evaluate(()=>__t.anim));await p.screenshot({path:D+'n_slide.jpg'});await p.waitForTimeout(600);await p.screenshot({path:D+'n_slide2.jpg'});
await key('keydown','x');await key('keyup','x');await p.waitForTimeout(900);await p.screenshot({path:D+'n_jump.jpg'});
console.log(errs);await b.close()})();
