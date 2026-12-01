// node play.js <game> [skill 0..1] : generic bot for the five section-3 duels; saves shots, prints result
const {chromium}=require('playwright');const g=process.argv[2],skill=+(process.argv[3]||1),D=__dirname+'/out/';
(async()=>{const b=await chromium.launch({args:['--autoplay-policy=no-user-gesture-required']});const p=await b.newPage({viewport:{width:1280,height:720}});const errs=[];p.on('console',m=>{if(m.type()==='error')errs.push(m.text().slice(0,200))});p.on('pageerror',e=>errs.push(String(e).slice(0,300)));
await p.goto('file://'+D+g+'-2d-duel.html');await p.waitForTimeout(500);await p.screenshot({path:D+g+'_0.jpg',type:'jpeg',quality:80});await p.keyboard.press('Space');
await p.waitForFunction(()=>window.__g&&__g.state==='play',null,{timeout:20000}).catch(()=>errs.push('noplay'));const t0=Date.now();let n=0,shots=0,lastShot=0;const K=['z','x','c'];
while(Date.now()-t0<150000){const s=await p.evaluate(()=>{const G=__g;return {st:G.state,ok:G.ok,fx:G.fx,c:G.c,vel:G.vel,items:(G.items||[]).map(i=>({l:i.lane,t:i.t,y:i.y,g:i.gone})),hs:(G.hs||[]).map(h=>({p:h.p,safe:h.safe,d:h.done})),lane:G.lane,phase:G.phase,cur:G.cur,want:G.want,t:G.t,ev:(G.ev||[]).filter(e=>e.lane!=null&&!e.done).slice(0,4).map(e=>({t:e.t,l:e.lane}))}});
 if(s.st==='result')break;if(s.st!=='play'){await p.waitForTimeout(40);continue}
 if(Date.now()-lastShot>6000&&shots<6){lastShot=Date.now();shots++;await p.screenshot({path:D+g+'_'+shots+'.jpg',type:'jpeg',quality:80})}
 const dumb=Math.random()>skill;
 if(g==='selfie'){if(s.ok&&!dumb){await p.keyboard.press('x');await p.waitForTimeout(950)}else{const pred=s.fx+s.vel*.25;if(pred<s.c-1.2)await p.keyboard.press('c');else if(pred>s.c+1.2)await p.keyboard.press('z');else if(dumb)await p.keyboard.press('x')}await p.waitForTimeout(70)}
 else if(g==='leaf'){for(const it of s.items){if(it.g||Math.abs(it.y-72)>7)continue;if(it.t==='red'?!dumb:dumb)await p.keyboard.press(K[it.l])}await p.waitForTimeout(35)}
 else if(g==='dodge'){const h=s.hs.filter(h=>!h.d).sort((a,b)=>b.p-a.p)[0];if(h&&h.p>.45&&s.lane!==h.safe&&!dumb)await p.keyboard.press(K[h.safe]);await p.waitForTimeout(60)}
 else if(g==='lunch'){if(s.phase==='serve'){await p.waitForTimeout(350);const i=dumb?Math.floor(Math.random()*3):s.want.findIndex(w=>w.includes(s.cur));await p.keyboard.press(K[i]);await p.waitForTimeout(200)}else await p.waitForTimeout(60)}
 else if(g==='tteok'){for(const e of s.ev){if(Math.abs(e.t-s.t)<.06&&!dumb)await p.keyboard.press(K[e.l])}await p.waitForTimeout(18)}
 n++}
await p.waitForTimeout(900);await p.screenshot({path:D+g+'_9.jpg',type:'jpeg',quality:80});console.log(g,skill,JSON.stringify(await p.evaluate(()=>({st:__g.state,win:__g.win,score:__g.score,hearts:__g.hearts}))),'sec',((Date.now()-t0)/1000).toFixed(0),errs.slice(0,3));await b.close()})();
