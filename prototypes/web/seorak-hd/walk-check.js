const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
const D=process.argv[2];const errs=[];const p=await b.newPage({viewport:{width:1280,height:720}});p.on('pageerror',e=>errs.push('PE '+e.message));
await p.route('**/cdnjs.cloudflare.com/**',r=>r.fulfill({path:D+'/three.min.js',contentType:'text/javascript'}));
for(const h of ['p0','p1','p2','p3','p4','p5','p6','p7']){await p.goto('http://localhost:8767/index.html?x='+Date.now()+'#'+h);await p.waitForFunction(()=>window.__dbg);
 const r=await p.evaluate(()=>{const d=__dbg,k=d.kim,out=[];const sim=(keys,n,dt)=>{for(const q of keys)d.K[q]=true;for(let i=0;i<n;i++)d.move(dt);for(const q of keys)d.K[q]=false;return [k.x.toFixed(2),k.z.toFixed(2)]};
  const s0=[k.x,k.z];out.push('start ok '+d.inYard(k.x,k.z,.04));
  for(const dt of [1/60,1/120,1/30]){k.x=s0[0];k.z=s0[1];out.push('up@'+Math.round(1/dt)+' '+sim(['ArrowUp'],Math.round(4/dt),dt))}
  for(const keys of [['ArrowUp','ArrowLeft'],['ArrowUp','ArrowRight']]){k.x=s0[0];k.z=s0[1];out.push(keys.join('+')+' '+sim(keys,300,1/60))}
  // 가장자리 밖에 걸린 상태에서 탈출
  k.x=-4;k.z=6.9;out.push('stuck-escape '+sim(['ArrowUp'],120,1/60));k.x=14.9;k.z=0;out.push('edge-right '+sim(['ArrowLeft'],60,1/60));
  return out});
 console.log(h,JSON.stringify(r))}
console.log(JSON.stringify(errs));await b.close()})();
