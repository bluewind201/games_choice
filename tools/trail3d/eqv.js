// usage: node eqv.js '<hat json>' '<bag json>' -> eq.jpg (front, 3/4, side, back)
const {chromium}=require('playwright');
(async()=>{const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']});const p=await b.newPage({viewport:{width:1280,height:720}});
p.on('pageerror',e=>console.log('ERR',String(e).slice(0,400)));
await p.goto('file://'+__dirname+'/trail-3d.html#noblur&res=l');await p.waitForFunction(()=>window.__t&&window.__t.mode!=='load',null,{timeout:60000});await p.waitForTimeout(1500);
await p.evaluate(([h,g])=>{window.requestAnimationFrame=()=>0;document.querySelectorAll('#stage>div').forEach(e=>e.style.display='none');scene.children.forEach(c=>{if(!c.isLight&&c!==hero)c.visible=false});scene.fog=null;scene.background=new THREE.Color('#777');if(h)T.reEq(0,h);if(g)T.reEq(1,g);const c=acts.idle3;c.reset();c.setEffectiveWeight(1);c.play();mixer.update(.5);hero.rotation.y=0},[JSON.parse(process.argv[2]||'null'),JSON.parse(process.argv[3]||'null')]);await p.waitForTimeout(300);
for(const [i,a] of [0,.8,1.57,3.14,-1.57].entries()){await p.evaluate(a=>{const h=hero.position;cam.position.set(h.x+Math.sin(a)*5.5,h.y+1.3,h.z+Math.cos(a)*5.5);cam.lookAt(h.x,h.y+.8,h.z);renderer.render(scene,cam)},a);await p.screenshot({path:__dirname+'/e'+i+'.png',clip:{x:440,y:160,width:400,height:400}})}
await b.close();
require('child_process').execSync(`python3 -c "
from PIL import Image
im=Image.new('RGB',(1500,300))
for i in range(5): im.paste(Image.open('${__dirname}/e%d.png'%i).resize((300,300)),(i*300,0))
im.save('${__dirname}/eq.jpg',quality=88)"`)})();
