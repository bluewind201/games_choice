const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
const D=process.argv[2];const p=await b.newPage({viewport:{width:1280,height:720}});p.on('pageerror',e=>console.log('PE '+e.message));
await p.route('**/cdnjs.cloudflare.com/**',r=>r.fulfill({path:D+'/three.min.js',contentType:'text/javascript'}));
const st=encodeURIComponent(JSON.stringify({pt:20,life:3,won:{},own:[],hat:-1,name:'워누',clock:10}));
await p.goto('http://localhost:8767/index.html?x='+Date.now()+'#t3&s='+st);await p.waitForFunction(()=>window.__dbg&&__dbg.trail&&__dbg.trail.st==='run',null,{timeout:90000});
await p.keyboard.down('z');await p.keyboard.down('c');await p.waitForTimeout(1500);await p.keyboard.press('x');let mx=0;for(let i=0;i<20;i++){mx=Math.max(mx,await p.evaluate(()=>__dbg.trail.jy));await p.waitForTimeout(30)}console.log('jump while Z+C held, max jy',mx);await p.keyboard.up('z');await p.keyboard.up('c');
// fast mash for 25s: breath never triggers
let wind=0;const t0=Date.now();while(Date.now()-t0<25000){await p.keyboard.press('z');await p.keyboard.press('c');wind=Math.max(wind,await p.evaluate(()=>__dbg.trail.wind))}
console.log('wind',wind,JSON.stringify(await p.evaluate(()=>({x:__dbg.trail.x,v:__dbg.trail.v,hp:__dbg.trail.hp}))));await p.screenshot({path:D+'/j.png'});await b.close()})();
