const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--autoplay-policy=no-user-gesture-required']});const p=await b.newPage({viewport:{width:1280,height:720},deviceScaleFactor:1});
const errs=[];p.on('console',m=>{if(m.type()==='error')errs.push(m.text())});p.on('pageerror',e=>errs.push(String(e)));const D=__dirname+'/';
await p.goto('file://'+D+'skip-2d-duel.html');await p.waitForTimeout(400);await p.screenshot({path:D+'o1_intro.jpg'});
await p.keyboard.press('Space');await p.waitForTimeout(2300);await p.screenshot({path:D+'o3_card.jpg'});
async function run(good,tag){await p.waitForFunction(()=>window.__g.state==='play',null,{timeout:15000});let sA=0,sP=0,sF=0,sW=0,sX=0;
 while(true){const s=await p.evaluate(()=>({st:window.__g.state,ph:window.__g.phase,a:window.__g.ang,pw:window.__g.pw,r:window.__g.round}));if(s.st==='result')break;if(s.st==='mash'){if(typeof good==='undefined'||good)await p.keyboard.press(await p.evaluate(()=>window.__g.mashKey));if(!global.mshot){global.mshot=1;await p.waitForTimeout(500);await p.screenshot({path:D+'oM_mash.jpg'})}await p.waitForTimeout(22);continue}if(s.st.startsWith('mash')){await p.waitForTimeout(30);continue}
  if(s.ph==='fly'&&!sW&&tag==='w'){await p.waitForTimeout(700);sW=1;await p.screenshot({path:D+'o4_npc.jpg'})}
  if(s.ph==='fly'&&s.r===4&&!sX&&tag==='w'){sX=1;await p.waitForTimeout(350);await p.screenshot({path:D+'o6b_axe.jpg'})}
  if(s.ph==='wind'&&good){await p.keyboard.press('c')}
  if(s.ph==='angle'){if(!sA&&tag==='w'){sA=1;await p.waitForTimeout(200);await p.screenshot({path:D+'o5_angle.jpg'})}if(good?Math.abs(s.a-21)<5:s.a>70){await p.keyboard.press('z')}}
  if(s.ph==='power'){if(!sP&&tag==='w'){sP=1;await p.waitForTimeout(150);await p.screenshot({path:D+'o6_power.jpg'})}if(good?Math.abs(s.pw-.81)<.06:s.pw<.1){await p.keyboard.press('x');if(!sF&&tag==='w'){sF=1;await p.waitForTimeout(1300);await p.screenshot({path:D+'o7_fly.jpg'})}}}
  await p.waitForTimeout(16)}
 await p.waitForTimeout(500);await p.screenshot({path:D+'o8_'+tag+'.jpg'});
 console.log(tag,JSON.stringify(await p.evaluate(()=>({stamp:document.getElementById('stamp').textContent,sum:document.getElementById('rsum').textContent}))),errs)}
await run(true,'w');await p.keyboard.press('Space');await run(false,'f');await b.close()})();
