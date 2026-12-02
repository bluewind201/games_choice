const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
const D=process.argv[2];const p=await b.newPage({viewport:{width:1280,height:720}});p.on('pageerror',e=>console.log('PE '+e.message));
await p.route('**/cdnjs.cloudflare.com/**',r=>r.fulfill({path:D+'/three.min.js',contentType:'text/javascript'}));
const st=encodeURIComponent(JSON.stringify({pt:20,life:3,won:{},own:[],hat:-1,name:'워누',clock:10}));
for(let i=0;i<7;i++){await p.goto('http://localhost:8767/index.html?x='+Date.now()+'#p'+i+'&s='+st);await p.waitForFunction(()=>window.__dbg);await p.waitForTimeout(800);
const ex=await p.evaluate(()=>{const e=__dbg.EX;if(!e)return null;__dbg.kim.x=e.x0-e.dx*2;__dbg.kim.z=e.z0-e.dz*2;return {x0:e.x0,z0:e.z0,dx:e.dx,dz:e.dz}});console.log('p'+i,JSON.stringify(ex));if(!ex)continue;await p.waitForTimeout(1500);await p.screenshot({path:D+'/ex_'+i+'.png'});
if(i===0||i===3){const k=Math.abs(ex.dx)>Math.abs(ex.dz)?(ex.dx>0?'ArrowRight':'ArrowLeft'):(ex.dz>0?'ArrowDown':'ArrowUp');await p.keyboard.down(k);try{await p.waitForFunction(()=>location.hash.startsWith('#t'),null,{timeout:120000});console.log(' walked to',await p.evaluate(()=>location.hash.slice(0,3)))}catch(e){console.log(' NOT reached',await p.evaluate(()=>location.hash.slice(0,4)+(window.__dbg?__dbg.kim.x+','+__dbg.kim.z:'')))}await p.keyboard.up(k)}}
// jump while Z+C held on trail
await p.goto('http://localhost:8767/index.html?x='+Date.now()+'#t1&s='+st);await p.waitForTimeout(6000);
await b.close()})();
