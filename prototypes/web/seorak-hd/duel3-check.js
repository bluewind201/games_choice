const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
const D=process.argv[2];const p=await b.newPage({viewport:{width:1280,height:720}});p.on('pageerror',e=>console.log('PE '+e.message));
await p.route('**/cdnjs.cloudflare.com/**',r=>r.fulfill({path:D+'/three.min.js',contentType:'text/javascript'}));
const st=encodeURIComponent(JSON.stringify({pt:20,life:3,won:{},own:[],hat:-1,name:'워누',clock:10}));
const open=async h=>{await p.goto('http://localhost:8767/index.html?x='+Date.now()+'#'+h+'&s='+st);await p.waitForFunction(()=>window.__dbg&&__dbg.duel)};
const D0=()=>p.evaluate(()=>{const d=__dbg.duel;return d?{st:d.state,hp:d.hp,sc:d.score,t:d.t,seq:d.seq,ph:d.ph,g:d.g,real:d.real,him:d.him,slip:d.slip}:null});
const fin=async n=>{console.log(n,JSON.stringify(await D0()),await p.evaluate(()=>document.getElementById('big').textContent))};
await open('p1duel2');let shot=0;for(let i=0;i<3000;i++){const q=await D0();if(!q||q.st==='end'){await fin('duel11');break}if(q.st==='play'){if(q.t>3&&!shot){shot=1;await p.screenshot({path:D+'/y_11.png'})}await p.keyboard.press(['z','x','c'][q.seq])}await p.waitForTimeout(30)}
await open('p2duel2');shot=0;for(let i=0;i<4000;i++){const q=await D0();if(!q||q.st==='end'){await fin('duel12');break}if(q.st==='play'){if(q.ph==='ang'&&Math.abs(q.g-.5)<.1)await p.keyboard.press('z');else if(q.ph==='pow'&&q.g>.74&&q.g<.9)await p.keyboard.press('x');else if(q.ph==='fly'&&!shot){shot=1;await p.waitForTimeout(300);await p.screenshot({path:D+'/y_12.png'})}}await p.waitForTimeout(25)}
await open('p0duel2');shot=0;for(let i=0;i<4000;i++){const q=await D0();if(!q||q.st==='end'){await fin('duel13');break}if(q.st==='play'&&q.ph==='word'){if(!shot){shot=1;await p.screenshot({path:D+'/y_13.png'})}if(q.real)await p.keyboard.press('x')}await p.waitForTimeout(25)}
await b.close()})();
