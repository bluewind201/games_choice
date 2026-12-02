const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
const D=process.argv[2];const p=await b.newPage({viewport:{width:1280,height:720}});p.on('pageerror',e=>console.log('PE '+e.message));
await p.route('**/cdnjs.cloudflare.com/**',r=>r.fulfill({path:D+'/three.min.js',contentType:'text/javascript'}));
await p.goto('http://localhost:8767/index.html?x='+Date.now());await p.waitForFunction(()=>window.__dbg);await p.waitForTimeout(800);
await p.screenshot({path:D+'/e_title.png'});
await p.fill('#nm','워누');await p.click('#bNew');await p.waitForTimeout(300);await p.screenshot({path:D+'/e_story.png'});
for(let i=0;i<2;i++){await p.keyboard.press('Space');await p.waitForTimeout(200)}
await p.screenshot({path:D+'/e_story3.png'});
await p.click('#ov');await p.waitForTimeout(200);await p.click('#ov');
await p.waitForFunction(()=>location.hash.startsWith('#p0')&&window.__dbg,null,{timeout:20000});await p.waitForTimeout(1200);
console.log('after story',await p.evaluate(()=>location.hash.slice(0,4)+' ov='+getComputedStyle(document.getElementById('ov')).display+' name='+JSON.parse(localStorage.seorakhd).name));
await p.keyboard.down('ArrowRight');await p.waitForTimeout(500);await p.keyboard.up('ArrowRight');
console.log('moved x',await p.evaluate(()=>__dbg.kim.x.toFixed(2)));
await p.goto('http://localhost:8767/index.html?x='+Date.now()+'#p7');await p.waitForFunction(()=>window.__dbg);await p.waitForTimeout(1500);
await p.evaluate(()=>ending());await p.waitForTimeout(500);await p.screenshot({path:D+'/e_end.png'});
await p.click('#bAgain');await p.waitForTimeout(2500);await p.waitForFunction(()=>window.__dbg);await p.screenshot({path:D+'/e_title2.png'});
console.log('title2',await p.evaluate(()=>!!document.getElementById('bCont')));
await b.close()})();
