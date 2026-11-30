const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--autoplay-policy=no-user-gesture-required']});const p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1});
const errs=[];p.on('console',m=>{if(m.type()==='error')errs.push(m.text())});p.on('pageerror',e=>errs.push(String(e)));const D=__dirname+'/';const K=['z','x','c'];
await p.goto('file://'+D+'pajeon-2d-duel.html');await p.waitForTimeout(400);await p.screenshot({path:D+'o1_intro.jpg'});
await p.keyboard.press('Space');await p.waitForTimeout(2300);await p.screenshot({path:D+'o3_card.jpg'});
await p.waitForFunction(()=>window.__g.state==='play',null,{timeout:15000});const sh={};let early=0;
const shot=async(n,w)=>{if(sh[n])return;sh[n]=1;if(w)await p.waitForTimeout(w);await p.screenshot({path:D+n+'.jpg'})};
while(true){const s=await p.evaluate(()=>({st:window.__g.state,l:window.__g.lanes.map(L=>({st:L.st,p:L.p})),w:document.getElementById('info').textContent}));if(s.st==='result')break;if(s.st==='mash'){if(typeof good==='undefined'||good)await p.keyboard.press(await p.evaluate(()=>window.__g.mashKey));if(!global.mshot){global.mshot=1;await p.waitForTimeout(500);await p.screenshot({path:D+'oM_mash.jpg'})}await p.waitForTimeout(22);continue}if(s.st.startsWith('mash')){await p.waitForTimeout(30);continue}
 for(let i=0;i<3;i++){const L=s.l[i];if(L.st!=='cook')continue;if(L.p>.3&&L.p<.5)await shot('o4_raw',0);
  if(!early&&s.w==='2단계'&&L.p>.3&&L.p<.6){early=1;await p.keyboard.press(K[i]);await shot('o6_early',80)}
  else if(L.p>=.82){if(s.w==='3단계')await shot('o7_three',0);else await shot('o5_gold',0);await p.keyboard.press(K[i]);await shot('o5b_flip',150)}}
 await p.waitForTimeout(25)}
await p.waitForTimeout(500);await p.screenshot({path:D+'oR_w.jpg'});
console.log('w',JSON.stringify(await p.evaluate(()=>({h:window.__g.hearts,stamp:document.getElementById('stamp').textContent,sum:document.getElementById('rsum').textContent}))),errs);
await p.keyboard.press('Space');let sb=0;while(true){const s=await p.evaluate(()=>({st:window.__g.state,h:window.__g.hearts}));if(s.st==='result')break;if(s.st==='mash'){if(typeof good==='undefined'||good)await p.keyboard.press(await p.evaluate(()=>window.__g.mashKey));if(!global.mshot){global.mshot=1;await p.waitForTimeout(500);await p.screenshot({path:D+'oM_mash.jpg'})}await p.waitForTimeout(22);continue}if(s.st.startsWith('mash')){await p.waitForTimeout(30);continue}if(!sb&&s.h<3){sb=1;await p.screenshot({path:D+'o8_burnt.jpg'})}await p.waitForTimeout(40)}
await p.waitForTimeout(500);await p.screenshot({path:D+'oR_f.jpg'});
console.log('f',JSON.stringify(await p.evaluate(()=>({h:window.__g.hearts,stamp:document.getElementById('stamp').textContent,sum:document.getElementById('rsum').textContent}))),errs);
await b.close()})();
