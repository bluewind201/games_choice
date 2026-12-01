// node play4.js <game> [skill 0..1] [dir]: bot for the section-4 duels; saves shots to out/, prints result
const {chromium}=require('playwright');const g=process.argv[2],skill=+(process.argv[3]||1),DIR=process.argv[4]||'/tmp/claude-0/duelout/',D=__dirname+'/out/';require('fs').mkdirSync(D,{recursive:true});
(async()=>{const b=await chromium.launch({args:['--autoplay-policy=no-user-gesture-required']});const p=await b.newPage({viewport:{width:1280,height:720}});const errs=[];p.on('console',m=>{if(m.text().startsWith('CRASH'))console.log(m.text());if(m.type()==='error')errs.push(m.text().slice(0,200))});p.on('pageerror',e=>errs.push(String(e).slice(0,300)));
await p.goto('file://'+DIR+g+'-2d-duel.html');await p.waitForTimeout(500);await p.screenshot({path:D+g+'_0.jpg',type:'jpeg',quality:80});await p.keyboard.press('Space');
await p.waitForFunction(()=>window.__g&&__g.state==='play',null,{timeout:20000}).catch(()=>errs.push('noplay'));const t0=Date.now();let shots=0,lastShot=0,held=null;const K=['z','x','c'];
const press=async k=>{await p.keyboard.press(k)};
while(Date.now()-t0<170000){const s=await p.evaluate(()=>{const G=__g;const o={};for(const k in G){const v=G[k];if(typeof v!=='function'&&!(v instanceof Element))o[k]=v}return JSON.parse(JSON.stringify(o))});
 if(s.state==='result')break;
 if(s.state==='mash'){const k=s.mashKey||'x';if(Math.random()<skill)await press(k);await p.waitForTimeout(45);continue}
 if(s.state!=='play'){await p.waitForTimeout(40);continue}
 if(Date.now()-lastShot>7000&&shots<7){lastShot=Date.now();shots++;await p.screenshot({path:D+g+'_'+shots+'.jpg',type:'jpeg',quality:80})}
 const dumb=Math.random()>skill;
 if(g==='jar'){let k=null;if(s.daze>0){await p.waitForTimeout(60);continue}
  const pb=(s.pebs||[]).sort((a,b)=>a.land-b.land)[0];
  if(pb&&pb.land<.45&&s.toad!==pb.j)k=pb.j;
  else{const hs=(s.holes||[]).filter(h=>h.leak).sort((a,b)=>b.age-a.age);const h=hs[0]||(s.holes||[])[0];if(h&&!(pb&&pb.land<.6&&s.toad===pb.j&&h.j!==pb.j))k=h.j}
  if(k!=null&&!dumb)await press(K[k]);await p.waitForTimeout(dumb?260:120)}
 else if(s.bot){/* games that publish a direct hint: {k:'z'|'x'|'c', hold:'z'|null, release:1} */
  const h=s.bot;if(h.hold&&held!==h.hold&&!dumb){held=h.hold;await p.keyboard.down(h.hold)}if(!h.hold&&held){await p.keyboard.up(held);held=null}
  if(h.k&&!dumb)await press(h.k);else if(dumb&&h.k&&Math.random()<.3)await press(K[(K.indexOf(h.k)+1)%3]);await p.waitForTimeout(h.wait||40)}
 else await p.waitForTimeout(50)}
if(held)await p.keyboard.up(held);
await p.waitForTimeout(900);await p.screenshot({path:D+g+'_9.jpg',type:'jpeg',quality:80});console.log(g,skill,JSON.stringify(await p.evaluate(()=>({st:__g.state,win:__g.win,score:__g.score,hearts:__g.hearts}))),'sec',((Date.now()-t0)/1000).toFixed(0),errs.slice(0,3));await b.close()})();
