const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--autoplay-policy=no-user-gesture-required']});const p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1});
const errs=[];p.on('console',m=>{if(m.type()==='error')errs.push(m.text())});p.on('pageerror',e=>errs.push(String(e)));const D=__dirname+'/';
await p.goto('file://'+D+'echo-2d-duel.html');await p.waitForTimeout(400);await p.screenshot({path:D+'o1_intro.jpg'});
await p.keyboard.press('Space');await p.waitForTimeout(2300);await p.screenshot({path:D+'o3_card.jpg'});
async function run(good,tag){await p.waitForFunction(()=>window.__g.state==='play',null,{timeout:15000});const sh={};
 const shot=async(n,w)=>{if(tag!=='w'||sh[n])return;sh[n]=1;if(w)await p.waitForTimeout(w);await p.screenshot({path:D+n+'.jpg'})};
 while(true){const s=await p.evaluate(()=>({st:window.__g.state,ph:window.__g.phase,seq:window.__g.seq,i:window.__g.idx}));if(s.st==='result')break;if(s.st==='mash'){if(typeof good==='undefined'||good)await p.keyboard.press(await p.evaluate(()=>window.__g.mashKey));if(!global.mshot){global.mshot=1;await p.waitForTimeout(500);await p.screenshot({path:D+'oM_mash.jpg'})}await p.waitForTimeout(22);continue}if(s.st.startsWith('mash')){await p.waitForTimeout(30);continue}
  if(s.ph==='demo')await shot('o4_demo',1200);
  if(s.ph==='echo'){await shot('o5_echo',100);const k=s.seq[s.i];await p.keyboard.press(good?k:(k==='z'?'x':'z'));await p.waitForTimeout(220);if(s.i===1)await shot('o6_sing',0);if(s.i===s.seq.length-1&&good)await shot('o7_ok',500)}
  await p.waitForTimeout(30)}
 await p.waitForTimeout(500);await p.screenshot({path:D+'oR_'+tag+'.jpg'});
 console.log(tag,JSON.stringify(await p.evaluate(()=>({h:window.__g.hearts,stamp:document.getElementById('stamp').textContent,sum:document.getElementById('rsum').textContent}))),errs)}
await run(true,'w');await p.keyboard.press('Space');await run(false,'f');await b.close()})();
