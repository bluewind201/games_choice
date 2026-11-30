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
open('trail.js','w',encoding='utf-8').write(s)
