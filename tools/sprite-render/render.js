const {chromium}=require('playwright');const fs=require('fs');
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});const p=await b.newPage();p.on('pageerror',e=>console.log('PE',e.message));p.on('console',m=>{if(m.type()=='error')console.log(m.text())});
await p.goto('http://localhost:8768/render.html');await p.waitForFunction(()=>window.ready,null,{timeout:120000});console.log(JSON.stringify(await p.evaluate(()=>[window.info,window.clips])));
for(const [n,nf] of [['walk',12],['run',10],['idle',6],['jump',8]]){const u=await p.evaluate(([n,nf])=>window.sheet(n,nf,8),[n,nf]);fs.writeFileSync(process.argv[2]+'/raw_'+n+'.png',Buffer.from(u.split(',')[1],'base64'));console.log(n)}
await b.close()})();
