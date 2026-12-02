const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
const D=process.argv[2];const p=await b.newPage({viewport:{width:1280,height:720}});p.on('pageerror',e=>console.log('PE '+e.message));
await p.route('**/cdnjs.cloudflare.com/**',r=>r.fulfill({path:D+'/three.min.js',contentType:'text/javascript'}));
const st=encodeURIComponent(JSON.stringify({pt:20,life:3,won:{},own:[],hat:-1,name:'워누',clock:10}));
// 9: 낙석. 봇: 가장 가까운 위험한 돌에서 옆으로 피함
await p.goto('http://localhost:8767/index.html?x='+Date.now()+'#p5duel2&s='+st);await p.waitForFunction(()=>window.__dbg&&__dbg.duel);
let shot=0;for(let i=0;i<4000;i++){const q=await p.evaluate(()=>{const d=__dbg.duel;if(!d)return null;const k=__dbg.kim;let dir=0;if(d.rocks){let best=null;for(const o of d.rocks){if(o.z<k.z+1&&Math.abs(o.x-k.x)<o.r+1.1){if(!best||o.z>best.z)best=o}}if(best)dir=(k.x>=best.x?1:-1);if(Math.abs(k.x)>9)dir=k.x>0?-1:1}return {st:d.state,hp:d.hp,sc:d.score,dir,t:d.t}});
  if(!q)break;if(q.st==='end'){console.log('duel9',JSON.stringify(q),await p.evaluate(()=>document.getElementById('big').textContent));break}
  if(q.st==='play'&&q.t>12&&!shot){shot=1;await p.screenshot({path:D+'/x_9.png'})}
  await p.keyboard[q.dir>0?'down':'up']('ArrowRight');await p.keyboard[q.dir<0?'down':'up']('ArrowLeft');await p.waitForTimeout(60)}
await p.keyboard.up('ArrowRight');await p.keyboard.up('ArrowLeft');
// 10: 핫팩. 봇: 0.62 아래면 번갈아 누름
await p.goto('http://localhost:8767/index.html?x='+Date.now()+'#p6duel2&s='+st);await p.waitForFunction(()=>window.__dbg&&__dbg.duel);
shot=0;let alt=0;for(let i=0;i<1500;i++){const q=await p.evaluate(()=>{const d=__dbg.duel;return d?{st:d.state,hp:d.hp,sc:d.score,h:d.heat,t:d.t}:null});if(!q)break;
  if(q.st==='end'){console.log('duel10',JSON.stringify(q),await p.evaluate(()=>document.getElementById('big').textContent));break}
  if(q.st==='play'&&q.t>8&&!shot){shot=1;await p.screenshot({path:D+'/x_10.png'})}
  if(q.st==='play'&&q.h<.62){await p.keyboard.press((alt^=1)?'z':'x')}await p.waitForTimeout(40)}
await p.waitForFunction(()=>!__dbg.duel,null,{timeout:60000});await p.waitForTimeout(500);console.log('after',await p.evaluate(()=>document.getElementById('st').textContent+' big='+document.getElementById('big').textContent));
await b.close()})();
