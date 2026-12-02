const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
const D=process.argv[2];const errs=[];const p=await b.newPage({viewport:{width:1280,height:720}});p.on('pageerror',e=>errs.push('PE '+e.message));p.on('console',m=>{if(m.type()=='error')errs.push(m.text())});
await p.route('**/cdnjs.cloudflare.com/**',r=>r.fulfill({path:D+'/three.min.js',contentType:'text/javascript'}));
for(const t of (process.argv[3]||'1,2,3,4,5,6,7').split(',')){await p.goto('http://localhost:8767/index.html?x='+Date.now()+'#t'+t);await p.waitForFunction(()=>window.__dbg&&__dbg.trail,null,{timeout:60000});
 // 60fps 가상 플레이: 눈앞 장애물에 맞춰 조작
 const r=await p.evaluate(()=>{const d=__dbg,s=d.trail,K=d.K;let n=0,shots=[];const press=c=>{K[c]=false;window.dispatchEvent(new KeyboardEvent('keydown',{code:c}));window.dispatchEvent(new KeyboardEvent('keyup',{code:c}))};
  for(let f=0;f<60*200&&s.st!=='end'&&s.st!=='gone';f++){if(s.st==='run'){const nx=d.obs.filter(o=>o.x+o.len>s.x-.7).sort((a,b)=>a.x-b.x)[0],dx=nx?nx.x-s.x:99;let hold=false,slow=false;
     const acts=s.act;const hat=acts.find(a=>a.k==='hat'&&a.x-s.x<2.2&&a.x-s.x>-.8),roll=acts.find(a=>a.k==='roll'&&a.x-s.x<4.2&&a.x-s.x>1.2),hk=acts.find(a=>a.k==='hiker'&&a.x-s.x<7&&a.x-s.x>-1),fl=acts.find(a=>a.k==='fall'&&!a.land);
     if(nx&&nx.k==='branch'&&dx<2.5&&dx>-.6)hold=true;if(hat&&!(nx&&['log','rock','leaf'].includes(nx.k)&&dx<1.6&&dx>0))hold=true;if(s.gust)hold=true;
     if(nx&&nx.k==='slip'&&dx<5)slow=true;if(hk)slow=true;if(fl&&fl.x-s.x>1.4)slow='stop';if(s.b<.3)slow=true;
     K.KeyZ=K.KeyC=hold;
     if(hold&&s.v<1.5&&!s.gust&&f%8===0){K.KeyZ=K.KeyC=false;press(f%16===0?'KeyZ':'KeyC');K.KeyZ=K.KeyC=true}
     if(!hold){if(slow==='stop'){}else if(f%(slow?16:6)===0&&!(slow&&s.v>4))press(f%(slow?32:12)===0?'KeyZ':'KeyC');
      const br=d.obs.some(o=>o.k==='branch'&&o.x-s.x<5&&o.x-s.x>-.5);const jmp=!br&&((nx&&['log','rock','leaf'].includes(nx.k)&&dx<1.5&&dx>.3)||(nx&&nx.k==='gap'&&dx<.9&&dx>-.1)||roll);if(jmp&&s.jy===0)press('KeyX')}}
   d.step(1/60);n++}
  return {st:s.st,win:s.win,x:s.x.toFixed(0),L:d.L,log:s.log.join(' | '),hp:s.hp,t:s.t.toFixed(1),kinds:[...new Set(d.obs.map(o=>o.k))].join(',')}});
 console.log('t'+t,JSON.stringify(r))}
console.log(JSON.stringify(errs));await b.close()})();
