// node t2.js "<hash>" "go:x,z;shot:name;key:x;wait:ms;..." [w h touch]
const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']});
const w=+(process.argv[4]||1280),h=+(process.argv[5]||720),touch=!!process.argv[6];
const p=await b.newPage({viewport:{width:w,height:h},hasTouch:touch,isMobile:touch});const errs=[];p.on('pageerror',e=>errs.push(String(e).slice(0,300)));p.on('console',m=>{if(m.type()==='error')errs.push(m.text().slice(0,200))});
const st=()=>p.evaluate(()=>window.__h?({m:__h.mode,p:__h.place,x:+__h.x.toFixed(1),z:+__h.z.toFixed(1),near:__h.near&&__h.near.id,dlg:__h.dlg&&__h.dlg.lines[__h.dlg.i]}):({url:location.href.slice(0,160),t:window.T&&{mode:T.mode,s:T.s}}));
const ready=()=>p.waitForFunction(()=>window.__h&&window.__h.mode==='walk',null,{timeout:150000}).catch(e=>errs.push('timeout'));
await p.goto('http://127.0.0.1:8124/hub.html'+(process.argv[2]||''));await ready();await p.waitForTimeout(1500);
for(const s of (process.argv[3]||'').split(';').filter(Boolean)){const [c,a]=s.split(':');
 if(c==='go'){const [x,z]=a.split(',').map(Number);await p.evaluate(([x,z])=>{__h.go=[x,z]},[x,z]);await p.waitForFunction(()=>!__h.go,null,{timeout:40000}).catch(()=>errs.push('stuck '+a));}
 else if(c==='shot'){await p.waitForTimeout(700);await p.screenshot({path:__dirname+'/s_'+a+'.jpg',type:'jpeg',quality:82})}
 else if(c==='key'){await p.keyboard.press(a);await p.waitForTimeout(500)}
 else if(c==='hold'){const [k,ms]=a.split(',');await p.keyboard.down(k);await p.waitForTimeout(+ms);await p.keyboard.up(k)}
 else if(c==='wait')await p.waitForTimeout(+a);
 else if(c==='ready'){await p.waitForTimeout(800);await ready();await p.waitForTimeout(1200)}
 else if(c==='url'){await p.waitForURL(u=>String(u).includes(a),{timeout:60000}).catch(()=>errs.push('nourl '+a))}
 console.log(s,JSON.stringify(await st().catch(e=>String(e).slice(0,80))))}
console.log(errs);await b.close()})();
