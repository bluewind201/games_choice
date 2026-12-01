# builds dio/trail.js from m3d/trail.js: scenery comes from Meshy diorama tiles, parts (cliff, rope, holds, logs) stay
import re,sys,json
s=open('../m3d/trail.js',encoding='utf-8').read()
CFG=json.load(open('cfg.json'))
def cut(a,b,new=''):
    global s
    i=s.index(a);j=s.index(b,i);s=s[:i]+new+s[j:]
def rep(a,b):
    global s
    assert s.count(a)==1,(a,s.count(a));s=s.replace(a,b)
cut("const GMAT=","/* stepping-stone path","""const GMAT=(()=>{const m=mat('#7a5236'),b=CLAY.bump.clone();b.needsUpdate=true;b.repeat.set(6,3);m.bumpMap=b;m.bumpScale=.06;return m})();
{const t=new THREE.Mesh(new THREE.PlaneGeometry(400,400),new THREE.MeshStandardMaterial({color:lin('#6e4c32'),roughness:.9,metalness:0}));t.rotation.x=-Math.PI/2;t.position.y=BASE0-5.9;t.receiveShadow=true;scene.add(t)}
""")
cut("/* stepping-stone path","/* rope */")
rep("const groundY=x=>x<WALL1?0:x<WALL2?TOP1:TOP2;","const groundY=x=>x<WALL1?0:x<WALL2?TOP1:TOP2;const TCFG=%s,SC=TCFG.scale,BASE0=-TCFG.forest.gy*TCFG.forest.h*SC;"%json.dumps(CFG))
rep("scene.fog=new THREE.Fog(lin('#ead9c2'),30,80);","scene.background=new THREE.Color('#d8c6ac');scene.fog=new THREE.Fog(lin('#d8c6ac'),38,120);")
rep("new THREE.HemisphereLight('#fff1dc','#c98a55',.42)","new THREE.HemisphereLight('#fff1dc','#c98a55',.3)")
rep("new THREE.DirectionalLight('#ffe2b8',.95)","new THREE.DirectionalLight('#ffe2b8',.72)")
cut("  const P=prep(pine,1)","  start();","""  const CL=prep(cliff,1),RA=prep(rockA,1);if(RA)RA.traverse(m=>{if(m.isMesh)m.material.color.setRGB(.74,.7,.68)});
  renderer.localClippingEnabled=true;
  const loadU=u=>new Promise((res,rej)=>loader.load(u,res,undefined,rej));
  const [tf,tr,tl]=await Promise.all([loadU(window.__TILES.forest),loadU(window.__TILES.rest),loadU(window.__TILES.low)]);
  /* one diorama tile: scaled, turned so its path lies on z=0, its ground at height y */
  function tile(g,c,o){const m=g.scene.clone(true);m.traverse(n=>{if(n.isMesh){n.castShadow=true;n.receiveShadow=true;n.material=n.material.clone();n.material.metalness=0;n.material.roughness=.72;n.material.envMapIntensity=.22;n.material.color.multiplyScalar(.66);if(o.clip!=null)n.material.clippingPlanes=[new THREE.Plane(new THREE.Vector3(-1,0,0),o.clip)]}});
    const w=new THREE.Group();w.add(m);w.rotation.y=(c.rot||0)+(o.flip?Math.PI:0);w.scale.setScalar(SC);w.updateMatrixWorld(true);const b=new THREE.Box3().setFromObject(w),sz=b.getSize(new THREE.Vector3()),pz=o.flip?1-c.pz:c.pz,zo=-(b.min.z+pz*sz.z);
    w.position.set(o.x0-b.min.x,o.y-(b.min.y+c.gy*sz.y),zo+(o.dz||0));scene.add(w);return {x0:o.x0,x1:o.x0+sz.x,z0:b.min.z+zo+(o.dz||0),z1:b.max.z+zo+(o.dz||0),base:o.y-c.gy*sz.y}}
  const LEN=TCFG.forest.len*SC*.985;
  const fill=(x0,x1,y1,z0,z1)=>{const m=new THREE.Mesh(new THREE.BoxGeometry(x1-x0,y1-BASE0+6,z1-z0),GMAT);m.position.set((x0+x1)/2,(y1+BASE0-6)/2,(z0+z1)/2);m.castShadow=m.receiveShadow=true;scene.add(m)};
  for(let i=0;i<4;i++)tile(tf,TCFG.forest,{x0:WALL1-(i+1)*LEN,y:0,flip:i%2===1});
  const t1=tile(tf,TCFG.forest,{x0:WALL1,y:TOP1,clip:WALL2,flip:true});for(let x=WALL1+LEN;x<WALL2;x+=LEN)tile(tf,TCFG.forest,{x0:x,y:TOP1,clip:WALL2});
  const t2=tile(tr,TCFG.rest,{x0:WALL2,y:TOP2});
  fill(WALL1+.3,WALL2,t1.base+.1,t1.z0+.3,t1.z1-.3);fill(WALL2+.3,t2.x1-.3,t2.base+.1,t2.z0+.3,t2.z1-.3);
  /* the mountainside around the trail: terraces of the same clay forest, stepping down toward the camera and up behind */
  const W=t1.z1-t1.z0,STEP=[[1,-2.7],[2,-5.2],[-1,2.3],[-2,4.5],[-3,6.6]];
  const terr=(xa,xb,y,clip,zf,zn)=>STEP.forEach(([r,dy],k)=>{const dz=r>0?zn+(r-1)*W*.96:zf+(r+1)*W*.96,off=xa<WALL1?((k*7)%5)*.21*LEN:0;let first=null;for(let x=xa-off,i=0;x<xb;x+=LEN,i++){const t=tile(tl,TCFG.forest,{x0:x,y:y+dy,clip,flip:(i+k)%2===0,dz});first=first||t}
    fill(xa-off+.3,clip!=null?clip:xb,first.base+.1,first.z0+.3,first.z1-.3)});
  fill(WALL1-4*LEN,WALL1,BASE0+.1,t1.z0+.3,t1.z1-.3);
  terr(WALL1-4*LEN,WALL1,0,WALL1,-W*.96,W*.96);terr(WALL1,WALL2,TOP1,WALL2,-W*.96,W*.96);terr(WALL2,t2.x1+LEN,TOP2,null,t2.z0-t1.z1,t2.z1-t1.z0);
  /* cliff faces: Meshy clay stone-wall pillars across the width of the upper tile */
  if(CL){const bb=new THREE.Box3().setFromObject(CL),sz=bb.getSize(new THREE.Vector3());[[WALL1,0,TOP1,t1],[WALL2,TOP1,TOP2,t2]].forEach(([wx,y0,y1,t])=>{const R=y1-y0>9?3:2,H=(y1-y0+.25)/R*1.04,w=sz.z*H,d=sz.x*H;for(let r=0;r<R;r++)for(let z=t.z0+w*.4+(r%2)*w*.3;z<t.z1-w*.2;z+=w*.84){const g=new THREE.Group();g.add(CL.clone(true));g.scale.setScalar(H);g.rotation.y=Math.floor(rnd()*4)*Math.PI/2;g.position.set(wx+d/2-.42-(R-1-r)*.1+(rnd()-.5)*.08,y0-.1+r*(y1-y0+.25)/R,z);scene.add(g)}})}
""")
rep("let cx=7.6,cy=11.6,cz=13.8,lx=1.2,ly=.4;","let cx=7.4,cy=12.8,cz=8.2,lx=1.3,ly=.4;")
rep("else if(T.mode==='meet'){cx=5.6;cy=9.6;cz=11.4;lx=1;ly=.5;","else if(T.mode==='meet'){cx=5.2;cy=9.2;cz=10.6;lx=.9;ly=.5;")
rep("cam.position.copy(camPos);cam.lookAt(camLook);","cam.position.copy(camPos);cam.lookAt(camLook);if(window.DBGCAM){cam.position.set(...window.DBGCAM.slice(0,3));cam.lookAt(...window.DBGCAM.slice(3))}")
rep("const WALL1=30,TOP1=8,WALL2=48,TOP2=18,NPCX=60,","const WALL1=30,TOP1=8,WALL2=48,TOP2=18,NPCX=%s,"%CFG['npcx'])

# --- glossy coated clay + deeper contrast
rep("n.material=n.material.clone();n.material.metalness=0;n.material.roughness=.72;n.material.envMapIntensity=.22;n.material.color.multiplyScalar(.66);","n.material=new THREE.MeshPhysicalMaterial({map:n.material.map,metalness:0,roughness:.55,clearcoat:.38,clearcoatRoughness:.3,envMapIntensity:.2});n.material.color.multiplyScalar(.62);")
rep("new THREE.HemisphereLight('#fff1dc','#c98a55',.3)","new THREE.HemisphereLight('#ffe9cf','#8a4a2a',.1)")
rep("new THREE.DirectionalLight('#ffe2b8',.72)","new THREE.DirectionalLight('#ffdcae',1.25)")
rep("m.material.metalness=0;m.material.roughness=.7;m.material.envMapIntensity=.5}","m.material.metalness=0;m.material.roughness=.5;m.material.envMapIntensity=.42}")
# --- player camera (turn, zoom) and the whole-mountain map
rep("function hint(k){","""const CAMV=window.__cam={yaw:0,ty:0,zoom:1,tz:1,map:1,mapOn:true,dir:0},MAPP=new THREE.Vector3(21,47,86),MAPL=new THREE.Vector3(27,8.5,0);let ROUTE=null;
const MARKS=[[-4,1.2,'출발'],[12,1.2,'① 숲길'],[30,5,'② 밧줄'],[39,9.2,'③ 능선길'],[48,14,'④ 암벽'],[56.5,20,'⑤ 순자 할머니']];
(()=>{const st=$('stage'),c=document.createElement('div');c.id='mapui';c.style.cssText='position:absolute;inset:0;pointer-events:none;z-index:6';
 c.innerHTML='<div id="mapT" style="position:absolute;left:50%;top:21%;transform:translateX(-50%);font:900 calc(var(--u)*3.4)/1.2 sans-serif;color:#fff;text-shadow:0 calc(var(--u)*.3) 0 #2a1608,0 0 calc(var(--u)*1.2) #2a1608;white-space:nowrap">설악산 1구간</div>'+MARKS.map((m,i)=>'<div class="mk" data-i="'+i+'" style="position:absolute;transform:translate(-50%,-120%);padding:calc(var(--u)*.5) calc(var(--u)*1.1);border-radius:calc(var(--u)*1.2);background:#fff7e6;color:#2a1608;border:calc(var(--u)*.3) solid #2a1608;font:800 calc(var(--u)*1.7)/1.2 sans-serif;white-space:nowrap">'+m[2]+'</div>').join('');st.appendChild(c);
 const h=document.createElement('div');h.id='camhint';h.style.cssText='position:absolute;right:2.6%;top:14.5%;z-index:6;padding:calc(var(--u)*.45) calc(var(--u)*1);border-radius:calc(var(--u)*1);background:rgba(42,22,8,.72);color:#fff7e6;font:700 calc(var(--u)*1.25)/1.3 sans-serif;pointer-events:none';h.textContent='Q·E 화면 돌리기 · 휠 확대 · M 지도';st.appendChild(h);
 addEventListener('keydown',e=>{const k=e.key.toLowerCase();if(k==='q'||k==='arrowleft')CAMV.dir=-1;if(k==='e'||k==='arrowright')CAMV.dir=1;if(k==='m'&&!e.repeat)CAMV.mapOn=!CAMV.mapOn;if(k==='r'&&!e.repeat){CAMV.ty=0;CAMV.tz=1}});
 addEventListener('keyup',e=>{const k=e.key.toLowerCase();if('qe'.includes(k)||k.startsWith('arrow'))CAMV.dir=0});
 addEventListener('wheel',e=>{CAMV.tz=Math.max(.55,Math.min(1.8,CAMV.tz*(e.deltaY>0?1.1:.91)))},{passive:true});
 let drag=null;const gl=$('gl');gl.addEventListener('pointerdown',e=>{drag={x:e.clientX,y:CAMV.ty};gl.setPointerCapture(e.pointerId)});gl.addEventListener('pointermove',e=>{if(drag)CAMV.ty=Math.max(-1.35,Math.min(1.35,drag.y-(e.clientX-drag.x)/innerWidth*3.2))});gl.addEventListener('pointerup',()=>drag=null);gl.addEventListener('pointercancel',()=>drag=null)})();
function camUI(dt){if(!ROUTE){const P=(x,y)=>new THREE.Vector3(x,y+.6,.6),pts=[P(-6,0),P(WALL1-.8,0),P(WALL1-.8,TOP1),P(WALL2-.8,TOP1),P(WALL2-.8,TOP2),P(NPCX,TOP2)],cp=new THREE.CurvePath();for(let i=0;i<pts.length-1;i++)cp.add(new THREE.LineCurve3(pts[i],pts[i+1]));ROUTE=new THREE.Mesh(new THREE.TubeGeometry(cp,240,.32,8),new THREE.MeshBasicMaterial({color:'#ffe14d',fog:false,depthTest:false,transparent:true}));ROUTE.renderOrder=99;scene.add(ROUTE)}ROUTE.visible=CAMV.map>.03;ROUTE.material.opacity=Math.min(.95,CAMV.map*1.4);if(scene.fog){scene.fog.near=38+CAMV.map*400;scene.fog.far=120+CAMV.map*800}CAMV.ty=Math.max(-1.35,Math.min(1.35,CAMV.ty+CAMV.dir*dt*1.5));CAMV.yaw+=(CAMV.ty-CAMV.yaw)*Math.min(1,dt*7);CAMV.zoom+=(CAMV.tz-CAMV.zoom)*Math.min(1,dt*7);CAMV.map+=((CAMV.mapOn?1:0)-CAMV.map)*Math.min(1,dt*2.4);
 const ui=$('mapui'),on=CAMV.map>.03;ui.style.display=on?'block':'none';$('camhint').style.opacity=1-CAMV.map;if(on){ui.style.opacity=Math.min(1,CAMV.map*1.6-.3);cam.updateMatrixWorld();const v=new THREE.Vector3();ui.querySelectorAll('.mk').forEach(el=>{const m=MARKS[+el.dataset.i];v.set(m[0],m[1],0).project(cam);el.style.left=((v.x+1)*50)+'%';el.style.top=((1-v.y)*50)+'%'})}}
function hint(k){""")
rep("const tp=new THREE.Vector3(hp.x+cx,hp.y+cy,cz),tl=new THREE.Vector3(hp.x+lx,hp.y+ly,0);","const ox=cx-lx,cs=Math.cos(CAMV.yaw),sn=Math.sin(CAMV.yaw),zm=CAMV.zoom;const tp=new THREE.Vector3(hp.x+lx+(ox*cs+cz*sn)*zm,hp.y+ly+(cy-ly)*zm,(cz*cs-ox*sn)*zm),tl=new THREE.Vector3(hp.x+lx,hp.y+ly,0);")
rep("cam.position.copy(camPos);cam.lookAt(camLook);if(window.DBGCAM)","cam.position.copy(camPos);cam.lookAt(camLook);if(CAMV.map>.002){const e=CAMV.map*CAMV.map*(3-2*CAMV.map);cam.position.lerp(MAPP,e);cam.lookAt(camLook.clone().lerp(MAPL,e))}if(window.DBGCAM)")
rep("while(acc>=1/60&&n<30){step(1/60,now);acc-=1/60;n++}","while(acc>=1/60&&n<30){step(CAMV.mapOn?0:1/60,now);camUI(1/60);acc-=1/60;n++}")
rep("function down(k){","function down(k){if(CAMV.mapOn){CAMV.mapOn=false;return}")
rep("hint(['z','c']);last=performance.now();requestAnimationFrame(loop)}","hint(['z','c']);setTimeout(()=>{CAMV.mapOn=false},location.hash.includes('auto')?1500:3200);last=performance.now();requestAnimationFrame(loop)}")
rep("$('meet').classList.add('on');hint('x');last=performance.now()","$('meet').classList.add('on');hint('x');CAMV.mapOn=false;CAMV.map=0;last=performance.now()")
# --- v7: golden side sun, filmic tone curve, deeper shade
rep("renderer.outputEncoding=THREE.sRGBEncoding;","renderer.outputEncoding=THREE.sRGBEncoding;renderer.toneMapping=THREE.ACESFilmicToneMapping;renderer.toneMappingExposure=+(new URLSearchParams(location.hash.slice(1)).get('ex')||1.05);")
rep("sun.position.set(hp.x+7,hp.y+20,13);","sun.position.set(hp.x-11,hp.y+17,12);")
open('trail.js','w',encoding='utf-8').write(s)
