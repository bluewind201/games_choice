const {chromium}=require('playwright');(async()=>{const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']});const p=await b.newPage({viewport:{width:960,height:540}});const errs=[];p.on('pageerror',e=>errs.push(String(e).slice(0,300)));
await p.goto('http://127.0.0.1:8124/trail3-3d.html#auto&next='+encodeURIComponent('http://127.0.0.1:8124/hub.html#test&p=p3'));
let last=null,sh={};for(let i=0;i<900;i++){await p.waitForTimeout(500);const r=await p.evaluate(()=>typeof T!=='undefined'?[+T.s.toFixed(1),T.falls,T.mode]:null).catch(()=>null);if(!r)break;last=r;
 for(const [n,x] of [['a',.3],['b',4.2],['c',9],['d',21.5]])if(!sh[n]&&r[0]>=x){sh[n]=1;await p.screenshot({path:__dirname+'/s_t3'+n+'.jpg',type:'jpeg',quality:85})}
 if(i%60===0)console.log(r)}
console.log('last',last);await p.waitForFunction(()=>window.__h&&__h.mode==='walk',null,{timeout:60000}).catch(()=>errs.push('no arrive'));console.log(p.url().slice(0,60),errs);await b.close()})();
