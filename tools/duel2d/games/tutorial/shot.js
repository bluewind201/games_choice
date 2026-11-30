const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--autoplay-policy=no-user-gesture-required']});const p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1});
const errs=[];p.on('console',m=>{if(m.type()==='error')errs.push(m.text())});p.on('pageerror',e=>errs.push(String(e)));const D=__dirname+'/';const K=['z','x','c'];
await p.goto('file://'+D+'tutorial-2d-duel.html');await p.waitForTimeout(400);await p.screenshot({path:D+'o1_intro.jpg'});
await p.keyboard.press('Space');await p.waitForTimeout(2300);await p.screenshot({path:D+'o3_card.jpg'});
async function run(good,tag){await p.waitForFunction(()=>window.__g.state==='play',null,{timeout:15000});const sh={};let n=0;
 const shot=async(nm,w)=>{if(require('fs').existsSync(D+nm+'.jpg')||sh[nm])return;sh[nm]=1;if(w)await p.waitForTimeout(w);await p.screenshot({path:D+nm+'.jpg'})};
 while(true){const s=await p.evaluate(()=>({st:window.__g.state,ph:window.__g.phase,lit:window.__g.lit,go:window.__g.go,sg:window.__g.stage,w:document.getElementById('word').textContent}));if(s.st==='result')break;if(s.st==='mash'){if(typeof good==='undefined'||good)await p.keyboard.press(await p.evaluate(()=>window.__g.mashKey));if(!global.mshot){global.mshot=1;await p.waitForTimeout(500);await p.screenshot({path:D+'oM_mash.jpg'})}await p.waitForTimeout(22);continue}if(s.st.startsWith('mash')){await p.waitForTimeout(30);continue}
  if(s.ph==='wait'&&s.sg===1)await shot('o4_t1title',300);
  if(s.ph==='mash'){if(true){await p.keyboard.press('z');n++;if(n===14)await shot('o5_mash',0)}}
  if(s.ph==='pick'){await shot('o6_pick',80);await p.keyboard.press(K[s.lit]);await shot('o6b_ok',120)}
  if(s.ph==='sig'){if(s.go){await shot('o8_go',60);if(good)await p.keyboard.press('x')}else{await shot('o7_fake',60);if(!good)await p.keyboard.press('x')}await p.waitForTimeout(150)}
  await p.waitForTimeout(good?40:25)}
 await p.waitForTimeout(500);await p.screenshot({path:D+'oR_'+tag+'.jpg'});
 console.log(tag,JSON.stringify(await p.evaluate(()=>({h:window.__g.hearts,stamp:document.getElementById('stamp').textContent,sum:document.getElementById('rsum').textContent}))),errs)}
await run(true,'w');await p.keyboard.press('Space');await run(false,'f');await b.close()})();
