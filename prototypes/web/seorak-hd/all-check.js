const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
const D=process.argv[2];const p=await b.newPage({viewport:{width:1280,height:720}});let errs=[];p.on('pageerror',e=>errs.push(e.message));p.on('console',m=>{if(m.type()==='error')errs.push('C '+m.text())});
await p.route('**/cdnjs.cloudflare.com/**',r=>r.fulfill({path:D+'/three.min.js',contentType:'text/javascript'}));
const st=encodeURIComponent(JSON.stringify({pt:20,life:3,won:{},own:[],hat:-1,name:'워누',clock:10}));
const hs=[];for(let i=0;i<8;i++)hs.push('p'+i);for(let i=1;i<8;i++)hs.push('t'+i);for(let i=0;i<8;i++)hs.push('p'+i+'duel');for(let i=0;i<7;i++)hs.push('p'+i+'duel2');
let bad=0;for(const h of hs){errs=[];await p.goto('http://localhost:8767/index.html?x='+Date.now()+'#'+h+'&s='+st);let ok=true;try{await p.waitForFunction(h.includes('duel')?()=>window.__dbg&&__dbg.duel:()=>window.__dbg,null,{timeout:30000})}catch(e){ok=false}await p.waitForTimeout(1500);const k=h.includes('duel')?await p.evaluate(()=>__dbg.duel&&(__dbg.duel.kind||1)):'';if(!ok||errs.length){bad++}console.log(h,ok?'ok':'FAIL',k,errs.join(' | ').slice(0,200))}
// after-duel line
await p.goto('http://localhost:8767/index.html?x='+Date.now()+'#p3duel2&s='+st);await p.waitForFunction(()=>window.__dbg&&__dbg.duel);
for(let i=0;i<6000;i++){const q=await p.evaluate(()=>{const d=__dbg.duel;return d?{st:d.state,seq:d.seq,ph:d.ph,i:d.i}:null});if(!q)break;if(q.st==='play'&&q.ph==='in'&&q.seq.length)await p.keyboard.press(['z','x','c'][q.seq[q.i]]);await p.waitForTimeout(40)}
for(let i=0;i<40;i++){const t=await p.evaluate(()=>document.getElementById('say').textContent);if(t.includes('아주머니')){console.log('AFTER',t);await p.screenshot({path:D+'/after.png'});break}await p.waitForTimeout(150)}
console.log('bad',bad);await b.close()})();
