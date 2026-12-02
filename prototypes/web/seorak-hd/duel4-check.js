const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
const D=process.argv[2];const p=await b.newPage({viewport:{width:1280,height:720}});p.on('pageerror',e=>console.log('PE '+e.message));
await p.route('**/cdnjs.cloudflare.com/**',r=>r.fulfill({path:D+'/three.min.js',contentType:'text/javascript'}));
const st=encodeURIComponent(JSON.stringify({pt:20,life:3,won:{},own:[],hat:-1,name:'워누',clock:10}));
const open=async h=>{await p.goto('http://localhost:8767/index.html?x='+Date.now()+'#'+h+'&s='+st);await p.waitForFunction(()=>window.__dbg&&__dbg.duel)};
const D0=()=>p.evaluate(()=>{const d=__dbg.duel;return d?{st:d.state,hp:d.hp,sc:d.score,t:d.t,seq:d.seq,ph:d.ph,i:d.i,b:d.b,bv:d.bv,p:d.p}:null});
const fin=async n=>{console.log(n,JSON.stringify(await D0()),await p.evaluate(()=>document.getElementById('big').textContent))};
await open('p3duel2');let shot=0;for(let i=0;i<6000;i++){const q=await D0();if(!q||q.st==='end'){await fin('duel14');break}if(q.st==='play'){if(q.ph==='show'&&q.i>0&&!shot){shot=1;await p.screenshot({path:D+'/z_14.png'})}if(q.ph==='in'&&q.seq.length)await p.keyboard.press(['z','x','c'][q.seq[q.i]])}await p.waitForTimeout(40)}
await open('p4duel2');shot=0;for(let i=0;i<6000;i++){const q=await D0();if(!q||q.st==='end'){await fin('duel15');break}if(q.st==='play'){if(q.t>6&&!shot){shot=1;await p.screenshot({path:D+'/z_15.png'})}const e=q.b+q.bv*.35;if(e>.18)await p.keyboard.press('z');else if(e<-.18)await p.keyboard.press('c')}await p.waitForTimeout(30)}
await b.close()})();
