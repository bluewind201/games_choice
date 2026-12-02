const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
const D=process.argv[2];const p=await b.newPage({viewport:{width:1280,height:720}});p.on('pageerror',e=>console.log('PE '+e.message));
await p.route('**/cdnjs.cloudflare.com/**',r=>r.fulfill({path:D+'/three.min.js',contentType:'text/javascript'}));
const st=encodeURIComponent(JSON.stringify({pt:20,life:3,won:{},own:[],hat:-1,name:'워누',clock:21}));
await p.goto('http://localhost:8767/index.html?x='+Date.now()+'#p1&s='+st);await p.waitForFunction(()=>window.__dbg);
await p.waitForFunction(()=>__dbg.wisps.length>=1,null,{timeout:90000});await p.waitForTimeout(1500);await p.screenshot({path:D+'/n_1.png'});
let r=[];for(let i=0;i<120;i++){const q=await p.evaluate(()=>{const w=__dbg.wisps,k=__dbg.kim;return {n:w.length,d:w.length?Math.min(...w.map(a=>Math.hypot(a.x-k.x,a.z-k.z))):9,pt:JSON.parse(localStorage.seorakhd||'{}').pt,ask:document.getElementById('ask').textContent,big:document.getElementById('big').textContent}});if(q.d<2.2){await p.keyboard.press('Space');await p.waitForTimeout(150);r.push('shoo '+(await p.evaluate(()=>document.getElementById('big').textContent+' '+document.getElementById('st').textContent)));break}await p.waitForTimeout(150)}
console.log(JSON.stringify(r),await p.evaluate(()=>document.getElementById('clk').textContent+' duel='+(!!__dbg.duel)));
await p.goto('http://localhost:8767/index.html?x='+Date.now()+'#t2&s='+st);await p.waitForFunction(()=>window.__dbg);await p.waitForTimeout(1500);await p.screenshot({path:D+'/n_2.png'});
await b.close()})();
