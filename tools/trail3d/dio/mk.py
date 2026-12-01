# builds dio/trail.js from m3d/trail.js: scenery comes from Meshy diorama tiles, parts (cliff, rope, holds, logs) stay
import re,sys,json
s=open('../m3d/trail.js',encoding='utf-8').read()
CFG=json.load(open('cfg.json'))
import os
VAR=os.environ.get('TRAIL_VARIANT','')
if VAR:CFG['forest']=CFG[VAR]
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
cut("  const P=prep(pine,1)","  start();","""  const CL=prep(cliff,1),RA=prep(rockA,1);if(CL)CL.traverse(m=>{if(m.isMesh&&m.material)seeThru(m.material)});if(RA)RA.traverse(m=>{if(m.isMesh)m.material.color.setRGB(.74,.7,.68)});
  renderer.localClippingEnabled=true;
  const loadU=u=>new Promise((res,rej)=>loader.load(u,res,undefined,rej));
  const [tf,tr,tl]=await Promise.all([loadU(window.__TILES.forest),loadU(window.__TILES.rest),loadU(window.__TILES.low)]);
  /* one diorama tile: scaled, turned so its path lies on z=0, its ground at height y */
  function tile(g,c,o){const m=g.scene.clone(true);m.traverse(n=>{if(n.isMesh){n.castShadow=true;n.receiveShadow=true;n.material=n.material.clone();n.material.metalness=0;n.material.roughness=.72;n.material.envMapIntensity=.22;n.material.color.multiplyScalar(.66);if(o.clip!=null)n.material.clippingPlanes=[new THREE.Plane(new THREE.Vector3(-1,0,0),o.clip)]}});
    const w=new THREE.Group();w.add(m);w.rotation.y=(c.rot||0)+(o.flip?Math.PI:0);w.scale.setScalar(SC);w.updateMatrixWorld(true);const b=new THREE.Box3().setFromObject(w),sz=b.getSize(new THREE.Vector3()),pz=o.flip?1-c.pz:c.pz,zo=-(b.min.z+pz*sz.z);
    w.position.set(o.x0-b.min.x,o.y-(b.min.y+c.gy*sz.y),zo+(o.dz||0));scene.add(w);if(o.at){const G=new THREE.Group();G.add(w);G.position.set(o.at[0],0,o.at[1]);G.rotation.y=-o.at[2];scene.add(G)}return {x0:o.x0,x1:o.x0+sz.x,z0:b.min.z+zo+(o.dz||0),z1:b.max.z+zo+(o.dz||0),base:o.y-c.gy*sz.y}}
  const LEN=TCFG.forest.len*SC*.985;
  const fill=(x0,x1,y1,z0,z1)=>{const m=new THREE.Mesh(new THREE.BoxGeometry(x1-x0,y1-BASE0+6,z1-z0),GMAT);m.position.set((x0+x1)/2,(y1+BASE0-6)/2,(z0+z1)/2);m.castShadow=m.receiveShadow=true;scene.add(m)};
  /* the lower trail bends: tiles are laid end to end along a polyline, the walker follows it */
  {const A=[0,.27,-.22,.12];let ex=WALL1,ez=0;const pts=[[ex,ez]];for(let i=0;i<4;i++){const a=A[i],sx=ex-LEN*Math.cos(a),sz=ez-LEN*Math.sin(a);tile(tf,TCFG.forest,{x0:0,y:-(i%2)*.035,flip:i%2===1,at:[sx,sz,a]});ex=sx;ez=sz;pts.unshift([ex,ez])}
   zcRaw=x=>{if(x>=WALL1)return 0;if(x<=pts[0][0])return pts[0][1]+(x-pts[0][0])*Math.tan(A[3]);for(let i=0;i<pts.length-1;i++)if(x<=pts[i+1][0]){const t=(x-pts[i][0])/(pts[i+1][0]-pts[i][0]);return pts[i][1]+(pts[i+1][1]-pts[i][1])*t}return 0}}
  const t1=tile(tf,TCFG.forest,{x0:WALL1,y:TOP1,clip:WALL2,flip:true});for(let x=WALL1+LEN;x<WALL2;x+=LEN)tile(tf,TCFG.forest,{x0:x,y:TOP1,clip:WALL2});
  const t2=tile(tr,TCFG.rest,{x0:WALL2,y:TOP2});
  fill(WALL1+.3,WALL2,t1.base+.1,t1.z0+.3,t1.z1-.3);fill(WALL2+.3,t2.x1-.3,t2.base+.1,t2.z0+.3,t2.z1-.3);
  /* the mountainside around the trail: one continuous clay slope (rises behind the path, falls away in front), dressed with Meshy trees, rocks and bushes */
  fill(WALL1-4*LEN,WALL1,BASE0+.1,t1.z0+.3,t1.z1-.3);
  const ZB=t1.z0+.45,ZF=t1.z1-.45,ss=(a,b,x)=>{const t=Math.max(0,Math.min(1,(x-a)/(b-a)));return t*t*(3-2*t)};
  const nz=(x,z)=>Math.sin(x*.31+1.7)*Math.cos(z*.27+.4)*1.1+Math.sin(x*.83+z*.61)*.35+Math.sin(x*.17-z*.4+2)*.9;
  const lvS=x=>x<WALL1+.6?0:x<WALL2+.6?TOP1:TOP2,lvG=x=>TOP1*ss(WALL1-5,WALL1+6,x)+(TOP2-TOP1)*ss(WALL2-5,WALL2+6,x);
  const hillY=window.__hillY=(x,z0)=>{const z=z0-zc(x),d=z<ZB?ZB-z:z>ZF?z-ZF:0;if(d===0)return lvS(x)-.45;const e=ss(0,5,d),base=lvS(x)*(1-e)+lvG(x)*e;return base-.07+(z<ZB?d*.4:-d*.46)+nz(x,z0)*Math.min(1,d/3.5)*.85};
  {const X0=-42,X1=102,Z0=-44,Z1=30,NX=230,NZ=120,g=new THREE.PlaneGeometry(X1-X0,Z1-Z0,NX,NZ);g.rotateX(-Math.PI/2);const p=g.attributes.position,col=new Float32Array(p.count*3);
    for(let i=0;i<p.count;i++){const x=p.getX(i)+(X0+X1)/2,z=p.getZ(i)+(Z0+Z1)/2;p.setXYZ(i,x,hillY(x,z),z)}g.computeVertexNormals();
    const cA=new THREE.Color(lin('#cf7a3c')),cB=new THREE.Color(lin('#b9642e')),cC=new THREE.Color(lin('#d9914a')),cR=new THREE.Color(lin('#7a6250')),c=new THREE.Color(),n=g.attributes.normal;
    for(let i=0;i<p.count;i++){const x=p.getX(i),z=p.getZ(i),k=.5+.5*Math.sin(x*.9+z*1.3)*Math.sin(x*.37-z*.71+1.2);c.copy(cA).lerp(k<.5?cB:cC,Math.abs(k-.5)*1.5);const st=1-ss(.62,.86,n.getY(i));c.lerp(cR,st);col.set([c.r,c.g,c.b],i*3)}
    g.setAttribute('color',new THREE.BufferAttribute(col,3));const bm=CLAY.bump.clone();bm.needsUpdate=true;bm.repeat.set(46,24);
    const hm=new THREE.MeshPhysicalMaterial({vertexColors:true,metalness:0,roughness:.6,clearcoat:.3,clearcoatRoughness:.35,envMapIntensity:.2,bumpMap:bm,bumpScale:.05});hm.color.setScalar(.66);const h=new THREE.Mesh(g,hm);h.receiveShadow=true;h.castShadow=true;scene.add(h)}
  const P=prep(pine,1),BU=prep(bush,1),RB=prep(rockB,1),LN=prep(lantern,1),M2=prep(maple2,1);[RB].forEach(R=>R&&R.traverse(m=>{if(m.isMesh)m.material.color.setRGB(.74,.7,.68)}));if(LN)LN.traverse(m=>{if(m.isMesh)m.material.color.setScalar(.62)});
  const MV=[];{const c0=prep(maple,1);if(c0){const shift=(tex,k)=>{const im=tex.image,c=document.createElement('canvas');c.width=im.width;c.height=im.height;const g=c.getContext('2d');g.drawImage(im,0,0);const d=g.getImageData(0,0,c.width,c.height),a=d.data;for(let i=0;i<a.length;i+=4){const r=a[i],gr=a[i+1],b=a[i+2];if(r>gr*1.5&&r>b*1.5){a[i]=Math.min(255,r*(1+k*.12));a[i+1]=gr+(r-gr)*k;a[i+2]=b*(1-k*.4)}}g.putImageData(d,0,0);const t=new THREE.CanvasTexture(c);t.flipY=tex.flipY;t.encoding=THREE.sRGBEncoding;return t};
    [0,.42,.62,.14,.3].forEach(k=>{const g=new THREE.Group(),c=c0.clone(true);if(k)c.traverse(m=>{if(m.isMesh){m.material=m.material.clone();m.material.map=shift(m.material.map,k)}});c.scale.setScalar(.74);c.position.y=.27;g.add(c);const t=mesh(new THREE.CylinderGeometry(.045,.075,.42,9),MAT.trunk);t.position.y=.2;g.add(t);MV.push(g)})}}
  [P,BU,RB,RA,M2,LN,...MV].forEach(o=>o&&o.traverse(m=>{if(m.isMesh&&m.material){m.material.color.multiplyScalar(.8);seeThru(m.material)}}));[RA,RB].forEach(o=>o&&o.traverse(m=>{if(m.isMesh)m.material.color.setRGB(.5,.44,.42)}));if(BU)BU.traverse(m=>{if(m.isMesh)m.material.color.setRGB(.52,.46,.36)});
  const place=(proto,x,z,h,ry)=>{if(!proto)return null;const g=new THREE.Group();g.add(proto.clone(true));g.scale.setScalar(h);g.rotation.y=ry==null?rnd()*6.28:ry;g.position.set(x,hillY(x,z+zc(x))-.06,z+zc(x));scene.add(g);return g};
  const okx=x=>Math.abs(x-WALL1-.6)>1.1&&Math.abs(x-WALL2-.6)>1.1;
  const tree=(x,z,h)=>{const t=rnd();if(t<.56)place(MV[Math.floor(rnd()*MV.length)]||M2,x,z,h*1.1);else if(t<.66)place(M2||MV[0],x,z,h*.95);else if(t<.92)place(P,x,z,h);else place(BU,x,z,h*.42)};
  const rock=(x,z,r)=>{const g=place(rnd()<.6?RA:RB,x,z,r*1.15);if(g)g.position.y-=r*.14;return g};
  for(let x=-40;x<100;x+=1.75)for(let z=ZB-1.3;z>-42;z-=1.9){if(!okx(x)||rnd()<.22)continue;tree(x+(rnd()-.5)*1.3,z+(rnd()-.5)*1.3,1.9+rnd()*1.1+(ZB-z)*.045)}
  for(let x=-40;x<100;x+=1.9)for(let z=ZF+4.5;z<28;z+=2){if(!okx(x)||rnd()<.3)continue;tree(x+(rnd()-.5)*1.4,z+(rnd()-.5)*1.3,1.7+rnd()*1)}
  /* the rim of the path tiles disappears under rocks, bushes and low growth; nothing tall close to the camera side */
  for(let x=-30;x<t2.x1+4;x+=1.25){if(!okx(x))continue;[[ZB,-1],[ZF,1]].forEach(([ze,sd])=>{const q=rnd();if(q<.18)return;const z=ze+sd*(.25+rnd()*.9);if(q<.6)rock(x+(rnd()-.5),z,.5+rnd()*.7);else place(BU,x+(rnd()-.5),z,.7+rnd()*.6)});
    if(rnd()<.5)place(BU,x,ZF+1.6+rnd()*3.2,.6+rnd()*.5);if(rnd()<.35)rock(x,ZF+1.8+rnd()*3,.4+rnd()*.5)}
  [[-3,1],[6,-1],[15,1],[23,-1],[34,1],[42,-1],[52,1]].forEach(([x,sd],i)=>{const zr=sd>0?ZF+.7:ZB-.7,g=place(LN,x,zr,1.05,0);if(!g)return;const z=zr+zc(x),y=hillY(x,z);const glow=new THREE.Mesh(new THREE.BoxGeometry(.19,.15,.19),new THREE.MeshBasicMaterial({color:'#ffd98a'}));glow.position.set(x,y+.6,z);scene.add(glow);if(i%2===0){const l=new THREE.PointLight('#ffb65a',1.5,9,2);l.position.set(x,y+1.1,z-sd*.5);scene.add(l)}});
  {const l=new THREE.PointLight('#ffb65a',1.3,8,2);l.position.set(NPCX+2.2,TOP2+1.3,1.4);scene.add(l)}
  const OBS=[[2,'puddle'],[8,'log'],[13,'branch'],[19,'rock'],[25,'log'],[35.5,'branch'],[41,'log']];
  logs=OBS.map(([x,t])=>{const y=groundY(x),g=new THREE.Group();g.position.set(x,y,zc(x));g.rotation.y=-hdg(x);let m=g;
    if(t==='log'){const c=mesh(new THREE.CylinderGeometry(.28,.28,3.2,14),mat('#7a5230'));c.rotation.x=Math.PI/2;c.position.y=.28;g.add(c)}
    else if(t==='puddle'){const c=new THREE.Mesh(new THREE.CircleGeometry(.8,28),new THREE.MeshPhysicalMaterial({color:lin('#3d86c4'),roughness:.08,metalness:0,clearcoat:1,clearcoatRoughness:.05,envMapIntensity:1.2,transparent:true,opacity:.92}));c.rotation.x=-Math.PI/2;c.scale.set(.95,1.5,1);c.position.y=.1;c.receiveShadow=true;g.add(c);const rim=mesh(new THREE.TorusGeometry(.8,.07,6,28),mat('#8a5a34'),false);rim.rotation.x=-Math.PI/2;rim.scale.set(.95,1.5,1);rim.position.y=.08;g.add(rim)}
    else if(t==='branch'){[-1.55,1.55].forEach(zz=>{const p=mesh(new THREE.CylinderGeometry(.11,.14,1.3,10),mat('#6b4426'));p.position.set(0,.65,zz);g.add(p)});const b=mesh(new THREE.CylinderGeometry(.1,.12,3.5,10),mat('#7a5230'));b.rotation.x=Math.PI/2;b.position.y=1.22;g.add(b);for(let i=0;i<7;i++){const l=mesh(new THREE.SphereGeometry(.2+rnd()*.12,10,8),mat(['#d9482b','#e8862e','#e8b02e'][i%3]));l.scale.y=.6;l.position.set((rnd()-.5)*.3,1.16-rnd()*.1,-1.3+i*.43);g.add(l)}}
    else{const pv=new THREE.Group();pv.position.y=.47;const rr=RA?RA.clone(true):mesh(new THREE.IcosahedronGeometry(.45,1),mat('#8f8a83'));rr.scale.setScalar(.95);rr.position.y=-.47;pv.add(rr);g.add(pv);g.visible=false;m=pv}
    scene.add(g);return {x,t,g,m,hit:false,on:false,pass:false,rx:x}});
  /* cliff faces: Meshy clay stone-wall pillars across the width of the upper tile */
  if(CL){const bb=new THREE.Box3().setFromObject(CL),sz=bb.getSize(new THREE.Vector3());[[WALL1,0,TOP1,t1],[WALL2,TOP1,TOP2,t2]].forEach(([wx,y0,y1,t])=>{const R=y1-y0>9?3:2,H=(y1-y0+.25)/R*1.04,w=sz.z*H,d=sz.x*H;for(let r=0;r<R;r++)for(let z=t.z0-w*.9+(r%2)*w*.3;z<t.z1+w*.7;z+=w*.84){const g=new THREE.Group();g.add(CL.clone(true));g.scale.setScalar(H);g.rotation.y=Math.floor(rnd()*4)*Math.PI/2;g.position.set(wx+d/2-.42-(R-1-r)*.1+(rnd()-.5)*.08,y0-.1+r*(y1-y0+.25)/R,z);scene.add(g)}})}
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
# --- v8: see-through circle around the hero, behind-the-shoulder walk camera, longer run-up after a trip, softer shadows
rep("function hint(k){['z'","""const SEE={hs:{value:new THREE.Vector2()},hd:{value:1e9},r:{value:0},gy:{value:0}};
function seeThru(m){if(m.userData.see)return;m.userData.see=1;m.onBeforeCompile=sh=>{sh.uniforms.uHS=SEE.hs;sh.uniforms.uHD=SEE.hd;sh.uniforms.uHR=SEE.r;sh.uniforms.uGY=SEE.gy;
 sh.vertexShader='varying float vWY;\\n'+sh.vertexShader.replace('#include <project_vertex>','#include <project_vertex>\\nvWY=(modelMatrix*vec4(transformed,1.)).y;');
 sh.fragmentShader='uniform vec2 uHS;uniform float uHD;uniform float uHR;uniform float uGY;varying float vWY;\\n'+sh.fragmentShader.replace('#include <clipping_planes_fragment>','#include <clipping_planes_fragment>\\n{float dd=distance(gl_FragCoord.xy,uHS);if(vWY>uGY+.75&&vViewPosition.z<uHD-.9&&dd<uHR){if(dd<uHR*.7||mod(floor(gl_FragCoord.x)+floor(gl_FragCoord.y),2.)<1.)discard;}}')}}
function seeUpd(){cam.updateMatrixWorld();const v=new THREE.Vector3(hero.position.x,hero.position.y+.8,hero.position.z),w=v.clone().applyMatrix4(cam.matrixWorldInverse),sz=renderer.getDrawingBufferSize(new THREE.Vector2());v.project(cam);SEE.hs.value.set((v.x+1)/2*sz.x,(v.y+1)/2*sz.y);SEE.hd.value=CAMV.map>.3?-1e9:-w.z;SEE.r.value=sz.y*.15;SEE.gy.value=hero.position.y}
function hint(k){['z'""")
rep("clearcoatRoughness:.3,envMapIntensity:.2});n.material.color.multiplyScalar(.62);","clearcoatRoughness:.3,envMapIntensity:.2});n.material.color.multiplyScalar(.62);seeThru(n.material);")
rep("n++}if(composer)","n++}seeUpd();if(composer)")
rep("let cx=7.4,cy=12.8,cz=8.2,lx=1.3,ly=.4;","let cx=-4.6,cy=9.6,cz=10.4,lx=3.4,ly=.3;")
rep("later(()=>{L.hit=false;T.s=L.x-1.6},1400)","T.s=L.x-.95;later(()=>{L.hit=false;T.s=L.x-5.2},1400)")
rep("renderer.shadowMap.type=THREE.PCFSoftShadowMap;","renderer.shadowMap.type=THREE.PCFShadowMap;")
rep("sun.shadow.bias=-.0006;","sun.shadow.bias=-.0012;sun.shadow.radius=3.2;")
# --- v9: bending path, more obstacle kinds (puddle, rolling rock, low branch = duck with Z+C), dust and leaves, speed camera, characters lit like the scenery
cut("const logs=LOGS.map","\n","let logs=[];")
rep("const SEE={hs:","""let zcRaw=x=>0;const zc=x=>(zcRaw(x-.9)+2*zcRaw(x)+zcRaw(x+.9))/4,hdg=x=>Math.atan2(zc(x+.4)-zc(x-.4),.8);
const HELD={};let duckT=0,squashT=0,wasAir=false,dustT=0,camSp=0;
const FX=[],FXG=new THREE.SphereGeometry(1,6,5);
function puff(x,y,z,col,n,sp){for(let i=0;i<n;i++){let p=FX.find(q=>q.t<=0);if(!p){if(FX.length>70)return;p={m:new THREE.Mesh(FXG,new THREE.MeshBasicMaterial({transparent:true,depthWrite:false})),t:0};scene.add(p.m);FX.push(p)}p.m.material.color.set(col);p.t=p.T=.45+Math.random()*.3;p.s=.07+Math.random()*.09;p.m.position.set(x+(Math.random()-.5)*.3,y+.08,z+(Math.random()-.5)*.4);p.vx=(Math.random()-.5)*sp-sp*.4;p.vy=.6+Math.random()*1.2;p.vz=(Math.random()-.5)*sp;p.m.visible=true}}
function fxUpd(dt){for(const p of FX){if(p.t<=0)continue;p.t-=dt;if(p.t<=0){p.m.visible=false;continue}const k=p.t/p.T;p.m.position.x+=p.vx*dt;p.m.position.y+=p.vy*dt;p.m.position.z+=p.vz*dt;p.vy-=2.2*dt;p.m.scale.setScalar(p.s*(1.6-k*.6));p.m.material.opacity=k*.75}}
const charMat=m=>{const n=new THREE.MeshPhysicalMaterial({map:m.map,skinning:true,metalness:0,roughness:.55,clearcoat:.3,clearcoatRoughness:.3,envMapIntensity:.2});n.color.setScalar(.8);return n};
const SEE={hs:""")
rep("if(m.material){m.material.metalness=0}}if(m.isBone)bones[m.name]=m});hero.add(k);","if(m.material)m.material=charMat(m.material);m.receiveShadow=true}if(m.isBone)bones[m.name]=m});hero.add(k);")
rep("m.frustumCulled=false;if(m.material)m.material.metalness=0}});npc=new THREE.Group()","m.frustumCulled=false;if(m.material)m.material=charMat(m.material);m.receiveShadow=true}});npc=new THREE.Group()")
i=s.index("      for(const L of logs){if(!L.hit&&Math.abs(T.s-L.x)<.38");j=s.index("      const gy=groundY(T.s);",i)
s=s[:i]+"""      const same=L=>groundY(T.s)===groundY(L.x);
      for(const L of logs){if(!same(L))continue;
        if(L.t==='rock'){if(!L.on&&!L.hit&&L.x-T.s<9&&L.x-T.s>0){L.on=true;L.rx=L.x+3;L.g.visible=true;pop('돌이 굴러온다!','#ffb37a');tone(160,.3,'sawtooth',.08,90)}
          if(L.on){L.rx-=dt*3.4;L.g.position.set(L.rx,groundY(L.x),zc(L.rx));L.m.rotation.z+=dt*7;if(L.rx<T.s-7||L.rx<L.x-16){L.on=false;L.hit=true;L.g.visible=false}}}
        const ox=L.t==='rock'?L.rx:L.x,live=L.t==='rock'?L.on&&!L.pass:!L.hit;if(!live||tripT>0)continue;
        const w=L.t==='puddle'?.85:L.t==='rock'?.62:.5;if(Math.abs(T.s-ox)>=w)continue;
        const jyN=jumpT>0?Math.sin((1-jumpT/.75)*Math.PI):0,ok=L.t==='branch'?duckT>0&&jumpT<=0:jyN>(L.t==='puddle'?.12:.42);
        if(ok){if(Math.abs(T.s-ox)<.2){if(L.t==='rock')L.pass=true;else L.hit=true;pop(L.t==='branch'?'쓱!':'폴짝!','#ffe14d');tone(784,.1,'square',.07)}}
        else if(L.t==='puddle'){L.hit=true;v*=.25;pop('첨벙!','#9bd0ff');puff(T.s,groundY(T.s)+.1,zc(T.s),'#9fd0f5',14,2.4);tone(300,.2,'sine',.1,120)}
        else{if(L.t==='rock')L.pass=true;else L.hit=true;tripT=1.5;jumpT=0;duckT=0;T.falls++;loseHeart();play('fall',.08,1.3);if(acts.fall)acts.fall.reset();pop(L.t==='branch'?'쿵!':'꽈당!','#ff8a8a');shake();tone(140,.3,'sawtooth',.12,60);T.s=ox-(w+.55);puff(T.s,groundY(T.s),zc(T.s),'#c9a06a',10,2);later(()=>{if(L.t!=='rock')L.hit=false;T.s=L.x-5.5},1400)}}
      {const N=logs.find(L=>same(L)&&(L.t==='rock'?L.on&&!L.pass&&L.rx>T.s:!L.hit&&L.x>T.s)&&((L.t==='rock'?L.rx:L.x)-T.s)<(L.t==='rock'?3.4:2.1));T.log=!!N&&N.t!=='branch';T.duck=!!N&&N.t==='branch';
        if(T.duck){hint(['z','c']);if(!T.duckSaid){T.duckSaid=1;banner('낮은 나뭇가지!','Z와 C를 같이 눌러 숙이기',1800)}}else if(T.log)hint('x');else if(jumpT<=0&&tripT<=0)hint(T.next||['z','c'])}
"""+s[j:]
rep("const jy=jumpT>0?Math.sin((1-jumpT/.75)*Math.PI)*.85:0;hero.position.set(T.s,groundY(T.s)+jy,0);T.v=v}","""const jy=jumpT>0?Math.sin((1-jumpT/.75)*Math.PI):0;if(duckT>0)duckT-=dt;if(squashT>0)squashT-=dt;const gz=zc(T.s),gyy=groundY(T.s);
    if(wasAir&&jumpT<=0){squashT=.16;puff(T.s,gyy,gz,'#c9a06a',8,1.8);puff(T.s,gyy,gz,Math.random()<.5?'#d9482b':'#e8a52e',3,2.2)}wasAir=jumpT>0;
    const ty=duckT>0?.55:squashT>0?.92:1;hero.scale.y+=(ty-hero.scale.y)*Math.min(1,dt*20);hero.scale.x=hero.scale.z=1+(1-hero.scale.y)*.12;
    dustT-=dt;if(v>3&&jumpT<=0&&dustT<=0){dustT=.09;puff(T.s-.25,gyy,gz,'#c9a06a',1,1.2);if(Math.random()<.25)puff(T.s-.2,gyy,gz,['#d9482b','#e8a52e','#e8862e'][Math.floor(Math.random()*3)],1,2)}
    hero.position.set(T.s,gyy+jy,gz);hero.rotation.y=Math.PI/2-hdg(T.s);T.v=v}""")
rep("function setMode(m){T.mode=m;","function setMode(m){T.mode=m;hero.scale.set(1,1,1);")
rep("function step(dt,now){","function step(dt,now){fxUpd(dt);camSp+=((T.mode==='walk'?Math.min(1,(T.v||0)/5.4):0)-camSp)*Math.min(1,dt*2.5);")
rep("zm=CAMV.zoom;const tp=new THREE.Vector3(hp.x+lx+(ox*cs+cz*sn)*zm,hp.y+ly+(cy-ly)*zm,(cz*cs-ox*sn)*zm),tl=new THREE.Vector3(hp.x+lx,hp.y+ly,0);","zm=CAMV.zoom*(1+camSp*.16);const tp=new THREE.Vector3(hp.x+lx+(ox*cs+cz*sn)*zm,hp.y+ly+(cy-ly-camSp*1.9)*zm,hp.z+(cz*cs-ox*sn)*zm),tl=new THREE.Vector3(hp.x+lx,hp.y+ly,hp.z);")
rep("function down(k){if(CAMV.mapOn){CAMV.mapOn=false;return}","function down(k){if(CAMV.mapOn){CAMV.mapOn=false;return}HELD[k]=performance.now();if(T.mode==='walk'&&tripT<=0&&jumpT<=0&&(k==='z'||k==='c')&&HELD[k==='z'?'c':'z']&&HELD[k]-HELD[k==='z'?'c':'z']<45){duckT=.8;tone(260,.08,'triangle',.08,160)}")
rep("function up(k){","function up(k){HELD[k]=0;")
rep("if(T.log&&jumpT<=0)down('x');else down(T.next||'z')}","if(T.duck){if(duckT<=0){down('z');down('c')}up('z');up('c')}else if(T.log&&jumpT<=0){down('x');up('x')}else{down(T.next||'z');up('z');up('c')}}")
s=s.replace("Z·C를 번갈아 눌러 걷고 달리기, 통나무는 X로 점프","Z·C 번갈아 달리기, 통나무·웅덩이·돌은 X 점프, 나뭇가지는 Z+C로 숙이기")
# --- v9b: tall things on the camera side of the path tiles are drawn half see-through, so the trail stays readable
rep("function seeThru(m){if(m.userData.see)return;m.userData.see=1;m.onBeforeCompile=sh=>{","function seeThru(m,ln){if(m.userData.see)return;m.userData.see=1;const uL={value:new THREE.Vector4(ln?ln[0]:0,ln?ln[1]:0,ln?Math.cos(ln[2]):1,ln?Math.sin(ln[2]):0)},uC={value:new THREE.Vector2(ln?1.15:1e9,ln?ln[3]:0)};m.onBeforeCompile=sh=>{sh.uniforms.uLane=uL;sh.uniforms.uCut=uC;")
rep("sh.vertexShader='varying float vWY;\\n'+sh.vertexShader.replace('#include <project_vertex>','#include <project_vertex>\\nvWY=(modelMatrix*vec4(transformed,1.)).y;');","sh.vertexShader='varying float vWY;varying vec3 vWP;\\n'+sh.vertexShader.replace('#include <project_vertex>','#include <project_vertex>\\nvWP=(modelMatrix*vec4(transformed,1.)).xyz;vWY=vWP.y;');")
rep("sh.fragmentShader='uniform vec2 uHS;uniform float uHD;uniform float uHR;uniform float uGY;varying float vWY;\\n'","sh.fragmentShader='uniform vec2 uHS;uniform float uHD;uniform float uHR;uniform float uGY;uniform vec4 uLane;uniform vec2 uCut;varying float vWY;varying vec3 vWP;\\n'")
rep("if(dd<uHR*.7||mod(floor(gl_FragCoord.x)+floor(gl_FragCoord.y),2.)<1.)discard;}}')}}","if(dd<uHR*.7||mod(floor(gl_FragCoord.x)+floor(gl_FragCoord.y),2.)<1.)discard;}float lat=(vWP.z-uLane.y)*uLane.z-(vWP.x-uLane.x)*uLane.w;if(lat>uCut.x&&vWY>uCut.y+.55&&mod(floor(gl_FragCoord.x)+floor(gl_FragCoord.y),2.)<1.)discard;}')}}")
rep("multiplyScalar(.62);seeThru(n.material);","multiplyScalar(.62);seeThru(n.material,o.at?[o.at[0],o.at[1],o.at[2],o.y]:[o.x0,o.dz||0,0,o.y]);")
# v11: new Kim (draft B, backpack built in) with a real slide motion for ducking
rep("['idle','idle2','idle3'][i],c))","['idle','idle2','idle3','slide','roll'][i],c))")
rep("if(bag)equip.bag=attach(EQUIP[1],bag.scene,HERO_H);","")
rep("if(jumpT<=0){if(v<.25){idleT+=dt;","if(duckT>0&&acts.slide){idleT=0;play('slide',.08,1.25)}else if(jumpT<=0){if(v<.25){idleT+=dt;")
rep("const ty=duckT>0?.55:","const ty=duckT>0?(acts.slide?1:.55):")
# v12: opened from the free-roam hub with #next=<url> -> no duel at the end, arrive and go to the next place
rep("function setMode(m){","const NEXT=new URLSearchParams(location.hash.slice(1)).get('next');function setMode(m){")
rep("T.done=true;setMode('meet');play('cheer',.2);later(()=>{if(T.mode==='meet')play('idle',.4)},2400);nplay('wave');","T.done=true;setMode('meet');play('cheer',.2);if(NEXT){banner('약수터 쉼터 도착!','길 1 · 솔숲 달리기를 통과했다',6000);later(()=>{location.href=NEXT},2600);return}later(()=>{if(T.mode==='meet')play('idle',.4)},2400);nplay('wave');")
rep("blob.visible=T.mode==='walk'||T.mode==='meet';","blob.visible=T.mode==='walk'||T.mode==='meet';if(NEXT&&npc)npc.visible=false;")
# v13: big "ready / go" signal before the run starts; nothing moves until "go"
rep("function setMode(m){","let HOLD=false,cdOn=false;function big(t,c){let e=$('rg');if(!e){e=document.createElement('div');e.id='rg';e.style.cssText='position:absolute;left:50%;top:42%;transform:translate(-50%,-50%);font-weight:900;font-size:calc(var(--u)*13);color:#ffe14d;-webkit-text-stroke:calc(var(--u)*.9) #2a1608;paint-order:stroke fill;text-shadow:0 calc(var(--u)*.9) 0 #2a1608;pointer-events:none;z-index:9;white-space:nowrap;transition:transform .18s cubic-bezier(.2,1.8,.4,1),opacity .2s';($('banner').parentNode).appendChild(e)}e.textContent=t;e.style.color=c||'#ffe14d';e.style.opacity=t?1:0;e.style.transform='translate(-50%,-50%) scale(.4)';void e.offsetWidth;e.style.transform='translate(-50%,-50%) scale(1)'}function readyGo(){if(cdOn||!HOLD)return;cdOn=true;big('준비');tone(440,.12,'square',.09);setTimeout(()=>{big('시작!','#7CFC8A');tone(880,.25,'square',.1);HOLD=false;setTimeout(()=>big(''),700)},1000)}function setMode(m){")
rep("T.s=-6;T.h=0;T.time=0;v=0;hero.rotation.y=Math.PI/2;setMode('walk');","HOLD=true;T.s=-6;T.h=0;T.time=0;v=0;hero.rotation.y=Math.PI/2;setMode('walk');")
rep("setTimeout(()=>{CAMV.mapOn=false},location.hash.includes('auto')?1500:3200);","setTimeout(()=>{CAMV.mapOn=false;readyGo()},location.hash.includes('auto')?1500:3200);")
rep("function down(k){if(CAMV.mapOn){CAMV.mapOn=false;return}","function down(k){if(CAMV.mapOn){CAMV.mapOn=false;readyGo();return}if(HOLD)return;")
rep("step(CAMV.mapOn?0:1/60,now)","step((CAMV.mapOn||HOLD)?0:1/60,now)")
# v14: announce rope and wall sections with the same big signal
rep("function setMode(m){T.mode=m;","function setMode(m){T.mode=m;if(m==='rope'||m==='wall'){big(m==='rope'?'밧줄 시작!':'암벽 시작!','#7CFC8A');setTimeout(()=>big(''),1000)}")
# variant texts (path 2: valley run)
if VAR=='valley':
    for a,b in [("약수터 쉼터 도착!","계곡 산장 도착!"),("길 1 · 솔숲 달리기를 통과했다","길 2 · 계곡 달리기를 통과했다"),("① 숲길","① 계곡길"),("banner('숲길 걷기',","banner('계곡 달리기',"),("walk:'숲길 걷기'","walk:'계곡 달리기'")]:
        assert a in s,a
        s=s.replace(a,b)
if VAR in ('valley','maple'):
    # valley obstacles: runs of stream crossings to hop (stepping stones) and slick rocks that need a slow walk
    rep("const OBS=[[2,'puddle'],[8,'log'],[13,'branch'],[19,'rock'],[25,'log'],[35.5,'branch'],[41,'log']];","const OBS=[[1,'puddle'],[5.6,'puddle'],[10.2,'puddle'],[15,'slick'],[19,'rock'],[23.5,'puddle'],[35.5,'branch'],[40,'slick'],[44.5,'puddle']];")
    rep("    else if(t==='branch'){[-1.55,1.55]","    else if(t==='slick'){const c=new THREE.Mesh(new THREE.CircleGeometry(1,30),new THREE.MeshPhysicalMaterial({color:lin('#4f6f6c'),roughness:.12,metalness:0,clearcoat:1,clearcoatRoughness:.03,envMapIntensity:.7}));c.rotation.x=-Math.PI/2;c.scale.set(1.5,1.7,1);c.position.y=.11;c.receiveShadow=true;g.add(c);for(let i=0;i<5;i++){const b=mesh(new THREE.SphereGeometry(.34+rnd()*.2,12,8),mat('#7d9590'));b.scale.y=.22;b.position.set(-1+i*.5+(rnd()-.5)*.2,.1,(rnd()-.5)*2);g.add(b)}}\n    else if(t==='branch'){[-1.55,1.55]")
    rep("const w=L.t==='puddle'?.85:L.t==='rock'?.62:.5;","const w=L.t==='puddle'?.85:L.t==='slick'?1.4:L.t==='rock'?.62:.5;")
    rep("ok=L.t==='branch'?duckT>0&&jumpT<=0:jyN>","ok=L.t==='slick'?v<3.2:L.t==='branch'?duckT>0&&jumpT<=0:jyN>")
    rep("pop(L.t==='branch'?'쓱!':'폴짝!','#ffe14d')","pop(L.t==='slick'?'살금살금!':L.t==='branch'?'쓱!':'폴짝!','#ffe14d')")
    rep("pop(L.t==='branch'?'쿵!':'꽈당!','#ff8a8a')","pop(L.t==='slick'?'미끄덩!':L.t==='branch'?'쿵!':'꽈당!','#ff8a8a')")
    rep("T.log=!!N&&N.t!=='branch';","T.log=!!N&&N.t!=='branch'&&N.t!=='slick';{const K=logs.find(L=>same(L)&&L.t==='slick'&&!L.hit&&L.x>T.s&&L.x-T.s<6.5);T.slick=!!K;if(K&&!K.said){K.said=1;banner('미끄러운 바위!','버튼에서 손을 떼고 천천히 지나가기',2000)}}")
    rep("if(T.mode==='walk'){if(T.duck){if(duckT<=0)","if(T.mode==='walk'){if(T.slick&&!T.duck&&!T.log&&v>2.4){}else if(T.duck){if(duckT<=0)")
    rep("'Z·C 번갈아 달리기, 통나무·웅덩이·돌은 X 점프, 나뭇가지는 Z+C로 숙이기'","'Z·C 번갈아 달리기, 물줄기와 돌은 X 점프, 미끄러운 바위는 천천히'")
# path 3: maple climb. leaf piles to hop, oncoming hikers to pass slowly (same rule as the slick rock)
if VAR=='maple':
    for a,b in [("약수터 쉼터 도착!","단풍 정자 도착!"),("길 1 · 솔숲 달리기를 통과했다","길 3 · 단풍 오르막을 통과했다"),("① 숲길","① 단풍길"),("banner('숲길 걷기',","banner('단풍 오르막',"),("walk:'숲길 걷기'","walk:'단풍 오르막'"),
      ("'Z·C 번갈아 달리기, 물줄기와 돌은 X 점프, 미끄러운 바위는 천천히'","'Z·C 번갈아 달리기, 낙엽 더미와 돌은 X 점프, 내려오는 등산객은 천천히 비켜 가기'"),
      ("banner('미끄러운 바위!','버튼에서 손을 떼고 천천히 지나가기',2000)","banner('등산객이 내려온다!','버튼에서 손을 떼고 천천히 비켜 가기',2000)"),
      ("pop(L.t==='slick'?'살금살금!'","pop(L.t==='slick'?'먼저 가세요~'"),("pop(L.t==='slick'?'미끄덩!'","pop(L.t==='slick'?'아이쿠!'"),
      ("pop('첨벙!','#9bd0ff');puff(T.s,groundY(T.s)+.1,zc(T.s),'#9fd0f5',14,2.4)","pop('푹!','#ffb07a');puff(T.s,groundY(T.s)+.1,zc(T.s),'#e0552b',18,2.6)"),
      ("[[1,'puddle'],[5.6,'puddle'],[10.2,'puddle'],[15,'slick'],[19,'rock'],[23.5,'puddle'],[35.5,'branch'],[40,'slick'],[44.5,'puddle']]","[[1.5,'puddle'],[6.5,'slick'],[11,'puddle'],[14.5,'branch'],[19,'rock'],[23.5,'slick'],[35,'puddle'],[39.5,'slick'],[44.5,'puddle']]")]:
        assert a in s,a
        s=s.replace(a,b)
    # hiker model arrives with the tiles
    rep("const [tf,tr,tl]=await Promise.all([loadU(window.__TILES.forest),loadU(window.__TILES.rest),loadU(window.__TILES.low)]);","const [tf,tr,tl]=await Promise.all([loadU(window.__TILES.forest),loadU(window.__TILES.rest),loadU(window.__TILES.low)]);const HK=window.__TILES.hiker?await loadU(window.__TILES.hiker).catch(()=>null):null;if(HK){const o=HK.scene,bb=new THREE.Box3().setFromObject(o),h=bb.max.y-bb.min.y;o.scale.setScalar(1.55/h);o.position.y=-bb.min.y*1.55/h;o.traverse(m=>{if(m.isMesh){m.castShadow=true;const n=charMat(m.material);n.skinning=false;m.material=n}})}")
    # slick rock look -> hiker standing on the path
    i=s.index("    else if(t==='slick'){");j=s.index("    else if(t==='branch'){[-1.55,1.55]")
    s=s[:i]+"    else if(t==='slick'){const pv=new THREE.Group();if(HK){const o=new THREE.Group();o.add(HK.scene.clone(true));o.rotation.y=-Math.PI/2;pv.add(o)}pv.position.z=.15;g.add(pv);m=pv}\n"+s[j:]
    # leaf pile instead of water
    i=s.index("    else if(t==='puddle'){");j=s.index("    else if(t==='slick'){")
    s=s[:i]+"    else if(t==='puddle'){for(let i=0;i<26;i++){const a=rnd()*6.283,r=Math.sqrt(rnd())*.8,b=mesh(new THREE.SphereGeometry(.2+rnd()*.14,9,7),mat(['#d9482b','#e8862e','#c8321f','#e8b02e'][i%4]));b.scale.y=.45;b.position.set(Math.cos(a)*r*.9,.1+(.8-r)*.32*rnd()+.04,Math.sin(a)*r*1.5);g.add(b)}}\n"+s[j:]
    # hikers shuffle from foot to foot
    rep("T.slick=!!K;","T.slick=!!K;logs.forEach(L=>{if(L.t==='slick'&&Math.abs(L.x-T.s)<16){L.m.position.y=Math.abs(Math.sin(now/170+L.x))*.07;L.m.rotation.z=Math.sin(now/340+L.x)*.05}});")
open('trail.js','w',encoding='utf-8').write(s)
