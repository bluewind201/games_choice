/* 3D trail prototype: walk (Z/C alternate, X jump) -> rope climb (Z/C mash, X hold on) -> wall climb (press the key of the next hold) -> meet the NPC.
   Character, motions and props come from Meshy; the ground is simple boxes for now. */
const $=id=>document.getElementById(id);
const T=window.__t={mode:'load',s:0,h:0,v:0,next:'z',warn:false,hold:false,nextHold:'',time:0,falls:0,log:false,done:false};
const ICON={foot:'<svg viewBox="0 0 64 64"><g fill="#fff" stroke="#2a1608" stroke-width="3"><ellipse cx="34" cy="40" rx="15" ry="20" transform="rotate(12 34 40)"/><circle cx="16" cy="18" r="6.5"/><circle cx="28" cy="10" r="5.2"/><circle cx="38" cy="9" r="4.6"/><circle cx="47" cy="12" r="4.1"/><circle cx="54" cy="18" r="3.6"/></g></svg>',
 footR:'<svg viewBox="0 0 64 64"><g transform="translate(64 0) scale(-1 1)" fill="#fff" stroke="#2a1608" stroke-width="3"><ellipse cx="34" cy="40" rx="15" ry="20" transform="rotate(12 34 40)"/><circle cx="16" cy="18" r="6.5"/><circle cx="28" cy="10" r="5.2"/><circle cx="38" cy="9" r="4.6"/><circle cx="47" cy="12" r="4.1"/><circle cx="54" cy="18" r="3.6"/></g></svg>',
 jump:'<svg viewBox="0 0 64 64"><g fill="#fff" stroke="#2a1608" stroke-width="3" stroke-linejoin="round"><path d="M32 6 L52 30 H40 V56 H24 V30 H12 Z"/></g></svg>',
 grip:'<svg viewBox="0 0 64 64"><g fill="#fff" stroke="#2a1608" stroke-width="3" stroke-linejoin="round"><rect x="27" y="2" width="10" height="60" rx="4"/><rect x="12" y="20" width="40" height="26" rx="12"/><path d="M20 28 H44 M20 36 H44" fill="none"/></g></svg>',
 hold:'<svg viewBox="0 0 64 64"><g fill="#fff" stroke="#2a1608" stroke-width="3"><path d="M10 40 Q8 18 30 14 Q54 10 56 34 Q58 52 34 54 Q12 56 10 40 Z"/><path d="M20 34 Q32 24 46 32" fill="none"/></g></svg>'};
const KEYSETS={walk:{z:['foot','왼발'],x:['jump','점프'],c:['footR','오른발']},rope:{z:['grip','왼손'],x:['hold','꽉 잡기'],c:['grip','오른손']},wall:{z:['hold','빨강'],x:['hold','노랑'],c:['hold','초록']},meet:{z:null,x:['jump','대결 시작'],c:null}};
function setKeys(m){const ks=KEYSETS[m];['z','x','c'].forEach(k=>{const e=document.querySelector('#keys [data-k="'+k+'"]'),d=ks[k];e.classList.toggle('off',!d);e.innerHTML=(d?ICON[d[0]]:'')+'<small>'+k.toUpperCase()+(d?' · '+d[1]:'')+'</small>'})}
function hint(k){['z','x','c'].forEach(q=>document.querySelector('#keys [data-k="'+q+'"]').classList.toggle('hint',q===k||(Array.isArray(k)&&k.includes(q))))}
function banner(t,sub,ms=2200){const b=$('banner');b.innerHTML='<b>'+t+'</b><span>'+sub+'</span>';b.classList.remove('on');void b.offsetWidth;b.classList.add('on');clearTimeout(b._t);b._t=setTimeout(()=>b.classList.remove('on'),ms)}
function pop(t,col){const p=$('pop');p.textContent=t;p.style.color=col||'#fff';p.classList.remove('on');void p.offsetWidth;p.classList.add('on')}
let ac;function tone(f,d,type='square',v=.08,slide=0){try{ac=ac||new (window.AudioContext||window.webkitAudioContext)();const t=ac.currentTime,o=ac.createOscillator(),g=ac.createGain();o.type=type;o.frequency.setValueAtTime(f,t);if(slide)o.frequency.exponentialRampToValueAtTime(slide,t+d);g.gain.setValueAtTime(v,t);g.gain.exponentialRampToValueAtTime(.001,t+d);o.connect(g).connect(ac.destination);o.start(t);o.stop(t+d+.02)}catch(e){}}

/* ---------- world layout (metres). The trail runs along +X. ---------- */
const WALL1=30,TOP1=8,WALL2=48,TOP2=18,NPCX=60,LOGS=[11,19,25,40];
const groundY=x=>x<WALL1?0:x<WALL2?TOP1:TOP2;
const lin=c=>new THREE.Color(c).convertSRGBToLinear();
const renderer=new THREE.WebGLRenderer({canvas:$('gl'),antialias:true});renderer.outputEncoding=THREE.sRGBEncoding;renderer.shadowMap.enabled=true;renderer.shadowMap.type=THREE.PCFSoftShadowMap;
const scene=new THREE.Scene();scene.background=new THREE.Color('#ead9c2');scene.fog=new THREE.Fog(lin('#ead9c2'),30,80);
const cam=new THREE.PerspectiveCamera(27,16/9,.1,400);
scene.add(new THREE.HemisphereLight('#fff1dc','#c98a55',.42));
const sun=new THREE.DirectionalLight('#ffe2b8',.95);sun.castShadow=true;sun.shadow.mapSize.set(2048,2048);Object.assign(sun.shadow.camera,{left:-16,right:16,top:16,bottom:-16,near:1,far:80});sun.shadow.bias=-.0006;scene.add(sun,sun.target);
const LITE=!location.hash.includes('dof');let composer=null,bokeh=null;
try{const pm=new THREE.PMREMGenerator(renderer);scene.environment=pm.fromScene(new THREE.RoomEnvironment(),.04).texture;pm.dispose()}catch(e){console.warn(e)}
function fit(){const w=Math.min(innerWidth,innerHeight*16/9),h=w*9/16,st=$('stage');st.style.width=w+'px';st.style.height=h+'px';st.style.setProperty('--u',w/100+'px');const pr=Math.min(2,devicePixelRatio||1);renderer.setPixelRatio(pr);renderer.setSize(w,h,false);
  if(!LITE){try{const W=Math.round(w*pr),H=Math.round(h*pr),rt=renderer.capabilities.isWebGL2?new THREE.WebGLMultisampleRenderTarget(W,H,{format:THREE.RGBAFormat}):undefined;composer=new THREE.EffectComposer(renderer,rt);composer.setPixelRatio(1);composer.setSize(W,H);composer.addPass(new THREE.RenderPass(scene,cam));
    bokeh=new THREE.BokehPass(scene,cam,{focus:14,aperture:.00007,maxblur:.006,width:W,height:H});bokeh.materialDepth.skinning=true;composer.addPass(bokeh);composer.addPass(new THREE.ShaderPass(THREE.GammaCorrectionShader))}catch(e){console.warn(e);composer=null}}}
addEventListener('resize',fit);fit();if(location.hash.includes('bot')){renderer.shadowMap.enabled=false}
/* clay surface: soft blotches for colour, smeared dents for the bump */
function clayTex(){const mk=(bump)=>{const c=document.createElement('canvas');c.width=c.height=256;const g=c.getContext('2d');g.fillStyle=bump?'#808080':'#ffffff';g.fillRect(0,0,256,256);let r=7;const R=()=>{r=(r*16807)%2147483647;return r/2147483647};
    for(let i=0;i<(bump?260:120);i++){const x=R()*256,y=R()*256,rad=6+R()*(bump?26:46),d=R()<.5,a=bump?.16:.07;for(const ox of[-256,0,256])for(const oy of[-256,0,256]){const gr=g.createRadialGradient(x+ox,y+oy,0,x+ox,y+oy,rad);gr.addColorStop(0,d?'rgba(0,0,0,'+a+')':'rgba(255,255,255,'+a+')');gr.addColorStop(1,'rgba(128,128,128,0)');g.fillStyle=gr;g.save();g.translate(x+ox,y+oy);g.rotate(R()*3);g.scale(1,.45+R()*.5);g.translate(-x-ox,-y-oy);g.beginPath();g.arc(x+ox,y+oy,rad,0,7);g.fill();g.restore()}}
    const t=new THREE.CanvasTexture(c);t.wrapS=t.wrapT=THREE.RepeatWrapping;if(!bump)t.encoding=THREE.sRGBEncoding;return t};return {map:mk(false),bump:mk(true)}}
const CLAY=clayTex();
const mat=c=>new THREE.MeshStandardMaterial({color:lin(c),roughness:.62,metalness:0,bumpMap:CLAY.bump,bumpScale:.012,envMapIntensity:.55});
function box(x0,x1,y0,y1,z0,z1,c,rec=true){const m=new THREE.Mesh(new THREE.BoxGeometry(x1-x0,y1-y0,z1-z0),mat(c));m.position.set((x0+x1)/2,(y0+y1)/2,(z0+z1)/2);m.receiveShadow=rec;scene.add(m);return m}
/* clay pieces: lumpy hand-rolled shapes */
let _sd=11;const rnd=()=>{_sd=(_sd*16807)%2147483647;return _sd/2147483647};
function lumpGeo(r,amp,seg=20,th=Math.PI){const g=new THREE.SphereGeometry(r,seg,Math.max(6,Math.round(seg*.7*th/Math.PI)),0,Math.PI*2,0,th),p=g.attributes.position,v=new THREE.Vector3(),o=rnd()*50;
  for(let i=0;i<p.count;i++){v.fromBufferAttribute(p,i);const n=Math.sin(v.x*3.1/r+o)*Math.cos(v.y*2.7/r+o*1.7)+Math.sin(v.z*3.7/r+o*.6)*.6;v.multiplyScalar(1+n*amp);p.setXYZ(i,v.x,v.y,v.z)}g.computeVertexNormals();return g}
const GEO={rock:[0,1,2].map(()=>lumpGeo(1,.07)),moss:[0,1,2].map(()=>lumpGeo(1.04,.05,20,Math.PI*.4)),leaf:[0,1,2].map(()=>lumpGeo(1,.1,16)),stone:(()=>{const g=lumpGeo(1,.035,16),p=g.attributes.position;for(let i=0;i<p.count;i++){const x=p.getX(i),z=p.getZ(i),y=p.getY(i);p.setXYZ(i,Math.sign(x)*Math.pow(Math.abs(x),.45),Math.sign(y)*Math.pow(Math.abs(y),.6),Math.sign(z)*Math.pow(Math.abs(z),.45))}g.computeVertexNormals();return g})(),tuft:new THREE.ConeGeometry(.035,.3,5)};
const MAT={tuft:['#d9a520','#c98a1c','#8fae3a'].map(mat),rock:['#8f8a83','#827d77','#9a958e'].map(mat),moss:['#7fa436','#6f9630','#8fb040'].map(mat),stone:['#77736f','#6c6864','#827e79'].map(mat),dirt:mat('#c8843c'),mound:['#b8702f','#c98338','#ad6529'].map(mat),cliff:mat('#b06f38'),trunk:mat('#6a4127'),leaf:['#e2562f','#ee7a2c','#f2a033','#d8452d'].map(mat)};
function mesh(g,m,sh=true){const o=new THREE.Mesh(g,m);o.castShadow=sh;o.receiveShadow=true;return o}
function boulder(x,y,z,r,mossy=true,sx=1,par=scene){const g=new THREE.Group(),k=Math.floor(rnd()*3);g.add(mesh(GEO.rock[k],MAT.rock[Math.floor(rnd()*3)]));if(mossy){const m=mesh(GEO.moss[k],MAT.moss[Math.floor(rnd()*3)]);m.rotation.x=(rnd()-.5)*.5;m.rotation.z=(rnd()-.5)*.5;g.add(m)}g.scale.set(r*sx,r*.82,r);g.rotation.y=rnd()*6.28;g.position.set(x,y+r*.45,z);par.add(g);return g}
/* clay maple: a trunk carrying layered leaf pads with scalloped, drooping petals */
function padGeo(pet,ph){const g=new THREE.SphereGeometry(1,28,8,0,Math.PI*2,0,Math.PI*.56),p=g.attributes.position;for(let i=0;i<p.count;i++){const x=p.getX(i),y=p.getY(i),z=p.getZ(i),t=Math.min(1,Math.hypot(x,z)),a=Math.atan2(z,x),sc=Math.cos(a*pet+ph),k=1+.2*t*t*sc;p.setXYZ(i,x*k,y*.62-t*t*.22+.05*t*sc,z*k)}g.computeVertexNormals();return g}
const PAD=[padGeo(7,0),padGeo(6,1.3),padGeo(8,2.1)],MLEAF=[['#d8402a','#c93524','#e2502f'],['#ec6f27','#de5c22','#f2832e'],['#f09a2b','#e98524','#f4ad3a'],['#cf3a2b','#e0532c','#bf3026']].map(a=>a.map(mat));
function mapleTree(x,y,z,h,ci){const g=new THREE.Group(),col=MLEAF[ci!=null?ci:Math.floor(rnd()*4)],t=mesh(new THREE.CylinderGeometry(.07*h,.11*h,h*.55,8),MAT.trunk);t.position.y=h*.27;g.add(t);
  const clump=(cx,cy,cz,r)=>{for(let j=0;j<2;j++){const m=mesh(PAD[Math.floor(rnd()*3)],col[Math.floor(rnd()*3)]);m.scale.setScalar(r*(j?.66:1));m.position.set(cx,cy+j*r*.3,cz);m.rotation.set((rnd()-.5)*.35,rnd()*6.28,(rnd()-.5)*.35);g.add(m)}};
  const n=3+Math.floor(rnd()*2),a0=rnd()*6.28;for(let i=0;i<n;i++){const a=a0+i*6.28/n;clump(Math.cos(a)*h*.23,h*(.42+rnd()*.06),Math.sin(a)*h*.23,h*(.25+rnd()*.04))}
  for(let i=0;i<2;i++){const a=a0+1+i*3.14;clump(Math.cos(a)*h*.13,h*(.63+rnd()*.04),Math.sin(a)*h*.13,h*(.23+rnd()*.03))}clump(0,h*.82,0,h*.2);
  g.position.set(x,y,z);g.rotation.y=rnd()*6.28;scene.add(g);return g}
function ballTree(x,y,z,h,ci){const g=new THREE.Group(),t=mesh(new THREE.CylinderGeometry(.09*h,.13*h,h*.5,8),MAT.trunk);t.position.y=h*.25;g.add(t);const n=2+Math.floor(rnd()*2);for(let i=0;i<n;i++){const b=mesh(GEO.leaf[Math.floor(rnd()*3)],MAT.leaf[ci!=null?ci:Math.floor(rnd()*4)]),r=h*(.3+rnd()*.12);b.scale.setScalar(r);b.position.set((rnd()-.5)*h*.35,h*.55+i*h*.16,(rnd()-.5)*h*.35);g.add(b)}g.position.set(x,y,z);scene.add(g)}
const GMAT=(()=>{const m=mat('#c47a34'),a=CLAY.map.clone(),b=CLAY.bump.clone();a.needsUpdate=b.needsUpdate=true;a.repeat.set(12,14);b.repeat.set(12,14);m.map=a;m.bumpMap=b;m.bumpScale=.05;m.roughness=.7;return m})();
[[-40,WALL1,0],[WALL1,WALL2,TOP1],[WALL2,120,TOP2]].forEach(([x0,x1,y])=>{const m=new THREE.Mesh(new THREE.BoxGeometry(x1-x0,y+6,90),GMAT);m.position.set((x0+x1)/2,(y-6)/2,0);m.receiveShadow=true;scene.add(m)});
for(let i=0;i<110;i++){const x=-20+rnd()*96,z=(rnd()-.5)*30;if(Math.abs(z)<1.3||Math.abs(x-WALL1)<2||Math.abs(x-WALL2)<2)continue;const m=mesh(GEO.rock[Math.floor(rnd()*3)],MAT.mound[Math.floor(rnd()*3)],false),r=1+rnd()*2.2;m.scale.set(r,.16+rnd()*.14,r*(.6+rnd()*.5));m.rotation.y=rnd()*3;m.position.set(x,groundY(x)-.02,z);scene.add(m)}
/* stepping-stone path: rounded clay slabs, three across, laid a little crooked */
for(let x=-12,row=0;x<NPCX+6;x+=.6,row++){if((x>WALL1-1.3&&x<WALL1+.6)||(x>WALL2-1.3&&x<WALL2+.6))continue;const y=groundY(x),off=row%2?.24:0;[-.52,0,.52].forEach(zc=>{if(rnd()<.07)return;const st=mesh(GEO.stone,MAT.stone[Math.floor(rnd()*3)],false);st.scale.set(.25+rnd()*.03,.075,.22+rnd()*.03);st.rotation.y=(rnd()-.5)*.28;st.position.set(x+(rnd()-.5)*.06,y+.035,zc+off-.12+(rnd()-.5)*.05);scene.add(st)})}
function tuft(x,z){const g=new THREE.Group(),m=MAT.tuft[Math.floor(rnd()*3)];for(let i=0;i<3;i++){const c=mesh(GEO.tuft,m,false);c.rotation.z=(i-1)*.5;c.rotation.y=rnd()*3;c.position.set((i-1)*.05,.13,0);g.add(c)}g.scale.setScalar(.8+rnd()*.8);g.position.set(x,groundY(x),z);scene.add(g)}
for(let i=0;i<150;i++){const x=-16+rnd()*90,z=(rnd()<.5?1:-1)*(1.1+rnd()*5);if(Math.abs(x-WALL1)<1.5||Math.abs(x-WALL2)<1.5)continue;tuft(x,z)}
/* rope */
const rope=new THREE.Mesh(new THREE.CylinderGeometry(.045,.045,TOP1+1.2,8),mat('#c9a05a'));rope.position.set(WALL1-.75,(TOP1+1.2)/2-.1,0);rope.castShadow=true;scene.add(rope);
for(let y=.8;y<TOP1;y+=1.1){const k=new THREE.Mesh(new THREE.SphereGeometry(.09,8,8),mat('#9a733a'));k.position.set(WALL1-.75,y,0);scene.add(k)}
const post=new THREE.Mesh(new THREE.CylinderGeometry(.12,.14,1.1,8),mat('#6b4a2a'));post.position.set(WALL1+.5,TOP1+.5,0);post.castShadow=true;scene.add(post);
/* climbing holds on the second wall */
const HCOL={z:'#e5484d',x:'#f0a11a',c:'#1fa37a'},HZ={z:-.75,x:0,c:.75},holds=[];
(function(){let last='';for(let i=0;i<20;i++){let k;do{k='zxc'[Math.floor(Math.random()*3)]}while(k===last);last=k;const y=TOP1+.9+i*((TOP2-TOP1-1.1)/19);const m=new THREE.Mesh(new THREE.SphereGeometry(.17,12,10),new THREE.MeshStandardMaterial({color:lin(HCOL[k]),roughness:.6,emissive:lin(HCOL[k]),emissiveIntensity:0}));m.scale.set(.7,1,1.2);m.position.set(WALL2-.78,y,HZ[k]);m.castShadow=true;scene.add(m);holds.push({k,y,m})}})();
/* logs to jump over */
const logs=LOGS.map(x=>{const m=new THREE.Mesh(new THREE.CylinderGeometry(.28,.28,3.2,12),mat('#7a5230'));m.rotation.x=Math.PI/2;m.position.set(x,groundY(x)+.28,0);m.castShadow=true;m.receiveShadow=true;scene.add(m);return {x,hit:false}});
/* falling rock for the rope section */
const rock=new THREE.Mesh(new THREE.DodecahedronGeometry(.42,0),mat('#77726a'));rock.castShadow=true;rock.visible=false;scene.add(rock);
const blob=new THREE.Mesh(new THREE.CircleGeometry(.5,20),new THREE.MeshBasicMaterial({color:'#000',transparent:true,opacity:.22,depthWrite:false}));blob.rotation.x=-Math.PI/2;scene.add(blob);

/* ---------- assets ---------- */
const b2ab=s=>{const b=atob(s),u=new Uint8Array(b.length);for(let i=0;i<b.length;i++)u[i]=b.charCodeAt(i);return u.buffer};
const loader=new THREE.GLTFLoader();const load=k=>new Promise((res,rej)=>window.__GLB[k]?loader.parse(b2ab(window.__GLB[k]),'',res,rej):res(null));
const hero=new THREE.Group();scene.add(hero);let mixer,acts={},cur=null,bones={},npc=null,npcMixer=null,equip={},nActs={},nCur=null;
function nplay(n){const a=nActs[n];if(!a||a===nCur)return;a.reset();a.fadeIn(.3);a.play();if(nCur)nCur.fadeOut(.3);nCur=a}
function fixClip(c,loop){ /* keep motions in place: remove the root bone's net travel so loops do not drift */
  c.tracks.forEach(t=>{if(!t.name.endsWith('.position'))return;const v=t.values,n=t.times.length;if(n<2)return;const T0=t.times[0],T1=t.times[n-1];let mx=0;for(let a=0;a<3;a++){for(let i=0;i<n;i++)mx=Math.max(mx,Math.abs(v[i*3+a]-v[a]))}
    if(mx<1e-4)return; /* only the root really moves */
    for(let a=0;a<3;a++){const d=v[(n-1)*3+a]-v[a];for(let i=0;i<n;i++){const p=(t.times[i]-T0)/(T1-T0||1);if(loop)v[i*3+a]-=d*p;else if(a!==1)v[i*3+a]=v[a]}}});return c}
function play(name,fade=.18,ts=1){const a=acts[name]||acts.walk||acts.idle;if(!a)return;a.timeScale=ts;if(cur===a)return;a.reset();a.enabled=true;a.setEffectiveWeight(1);a.fadeIn(fade);a.play();if(cur)cur.fadeOut(fade);cur=a;T.anim=name}
const ANIMS=['rope','wall','hang','balance','jump','cheer','fall','ladder','runfast','grab'],ONESHOT={jump:1,cheer:1,fall:1,grab:1};
function normalize(obj,h){obj.updateMatrixWorld(true);const b=new THREE.Box3();obj.traverse(o=>{if(o.isMesh){o.geometry.computeBoundingBox();const g=o.geometry.boundingBox.clone();g.applyMatrix4(o.matrixWorld);b.union(g)}});const s=h/(b.max.y-b.min.y);obj.scale.multiplyScalar(s);obj.position.y-=b.min.y*s;return {s,b}}
function scatter(proto,n,hRange,zMin,seed,nearP=0,nearH=1){if(!proto)return;let r=seed;const rnd=()=>{r=(r*16807)%2147483647;return r/2147483647};
  for(let i=0;i<n;i++){const x=-18+rnd()*100,near=rnd()<nearP,z=near?(2+rnd()*2.2):-(zMin+rnd()*26);if(Math.abs(x-WALL1)<2.5||Math.abs(x-WALL2)<2.5)continue;const o=proto.clone(true),g=new THREE.Group();g.add(o);const h=near?nearH*(.6+rnd()*.5):hRange[0]+rnd()*(hRange[1]-hRange[0]);g.scale.setScalar(h);g.rotation.y=rnd()*6.28;g.position.set(x,groundY(x),z);scene.add(g)}}
function prep(g,h){if(!g)return null;const o=g.scene;o.traverse(m=>{if(m.isMesh){m.castShadow=true;m.receiveShadow=true;if(m.material){m.material.metalness=0;m.material.roughness=.7;m.material.envMapIntensity=.5}}});const w=new THREE.Group();w.add(o);normalize(o,1);return w}
function attach(item,proto,n){const bone=bones[item.bone];if(!bone||!proto)return null;const d=proto.clone(true);d.updateMatrixWorld(true);const f=new THREE.Box3().setFromObject(d),g=f.getSize(new THREE.Vector3()),sc=item.fit.size*n/g[item.fit.axis],m=item.anchor,p=new THREE.Vector3(f.min.x+g.x*m[0],f.min.y+g.y*m[1],f.min.z+g.z*m[2]);
  const b=new THREE.Group();d.position.sub(p);b.add(d);b.scale.setScalar(sc);const x=new THREE.Group();x.add(b);hero.updateMatrixWorld(true);const inv=new THREE.Matrix4().copy(hero.matrixWorld).invert(),E=new THREE.Matrix4().multiplyMatrices(inv,bone.matrixWorld),P=new THREE.Vector3().setFromMatrixPosition(E);
  const R=new THREE.Matrix4().compose(P.clone().add(new THREE.Vector3(...item.offset).multiplyScalar(n)),new THREE.Quaternion().setFromEuler(new THREE.Euler(...item.rot.map(THREE.MathUtils.degToRad))),new THREE.Vector3(1,1,1));
  new THREE.Matrix4().copy(E).invert().multiply(R).decompose(x.position,x.quaternion,x.scale);bone.add(x);return x}
const EQUIP=[{id:'hat',bone:'Head',anchor:[.5,0,.5],fit:{axis:'x',size:.82},offset:[0,.17,.05],rot:[-3,0,0]},{id:'bag',bone:'Spine02',anchor:[.5,.55,.3],fit:{axis:'y',size:.3},offset:[0,0,-.02],rot:[0,180,0]}];
const HERO_H=1.5;
(async()=>{try{
  const [kim,aw,ar,aa,sunja,pine,maple,lantern,cabin,hat,bag,ai,sa]=await Promise.all(['kim','a_walk','a_run','a_all','sunja','pine','maple','lantern','cabin','hat','bag','a_idle','s_anim'].map(load));
  const [maple2,bush,rockA,rockB,cliff]=await Promise.all(['maple2','bush','rockA','rockB','cliff'].map(load));
  const k=kim.scene;k.traverse(m=>{if(m.isMesh){m.castShadow=true;m.frustumCulled=false;if(m.material){m.material.metalness=0}}if(m.isBone)bones[m.name]=m});hero.add(k);
  mixer=new THREE.AnimationMixer(k);const add=(n,c,loop=true)=>{if(!c)return;acts[n]=mixer.clipAction(fixClip(c,loop));if(!loop){acts[n].setLoop(THREE.LoopOnce,1);acts[n].clampWhenFinished=true}};
  add('idle0',kim.animations[0]);if(ai){ai.animations.forEach((c,i)=>add(['idle','idle2','idle3'][i],c))}else add('idle',kim.animations[0]);if(aw)add('walk',aw.animations[0]);if(ar)add('run',ar.animations[0]);if(aa)aa.animations.forEach((c,i)=>add(ANIMS[i],c,!ONESHOT[ANIMS[i]]));
  T.clips=Object.keys(acts);T.bones=Object.keys(bones).slice(0,40);
  /* scale the hero: measure the skinned mesh in its idle pose */
  mixer.update(0);hero.updateMatrixWorld(true);const hb=new THREE.Box3();const v=new THREE.Vector3();k.traverse(m=>{if(m.isSkinnedMesh){const p=m.geometry.attributes.position;for(let i=0;i<p.count;i+=7){v.fromBufferAttribute(p,i);m.boneTransform(i,v);v.applyMatrix4(m.matrixWorld);hb.expandByPoint(v)}}});
  const hh=hb.max.y-hb.min.y;T.rawH=hh;k.scale.multiplyScalar(HERO_H/hh);hero.updateMatrixWorld(true);
  const n=1.45*(hh/HERO_H)/1.45; /* equipment offsets were tuned for a 1.45-unit hero in model space */
  if(hat)equip.hat=attach(EQUIP[0],hat.scene,HERO_H);if(bag)equip.bag=attach(EQUIP[1],bag.scene,HERO_H);if(equip.hat)equip.hat.visible=false;T.reEq=(i,o)=>{const id=EQUIP[i].id,pr=[hat,bag][i];if(equip[id])equip[id].parent.remove(equip[id]);mixer.stopAllAction();k.updateMatrixWorld(true);equip[id]=attach(Object.assign({},EQUIP[i],o),pr.scene,HERO_H)};
  if(sunja){const s=sunja.scene;s.traverse(m=>{if(m.isMesh){m.castShadow=true;m.frustumCulled=false;if(m.material)m.material.metalness=0}});npc=new THREE.Group();npc.add(s);scene.add(npc);npcMixer=new THREE.AnimationMixer(s);{const cs=sa?sa.animations:[sunja.animations[0]];['idle','wave','cheer'].forEach((n,i)=>{if(cs[i])nActs[n]=npcMixer.clipAction(fixClip(cs[i],true))});if(nActs.idle)nActs.idle.play();nCur=nActs.idle}npcMixer.update(0);
    npc.updateMatrixWorld(true);const nb=new THREE.Box3(),w=new THREE.Vector3();s.traverse(m=>{if(m.isSkinnedMesh){const p=m.geometry.attributes.position;for(let i=0;i<p.count;i+=7){w.fromBufferAttribute(p,i);m.boneTransform(i,w);w.applyMatrix4(m.matrixWorld);nb.expandByPoint(w)}}});s.scale.multiplyScalar(1.4/(nb.max.y-nb.min.y));npc.position.set(NPCX,TOP2,0);npc.rotation.y=-Math.PI/2}
  const P=prep(pine,1),M=prep(maple,1),LN=prep(lantern,1),CB=prep(cabin,1);const LNY=.62;if(LN)LN.traverse(m=>{if(m.isMesh)m.material.color.setScalar(.62)});
  const place=(proto,x,z,h,ry)=>{if(!proto)return;const g=new THREE.Group();g.add(proto.clone(true));g.scale.setScalar(h);g.rotation.y=ry==null?rnd()*6.28:ry;g.position.set(x,groundY(x),z);scene.add(g);return g};
  const okx=x=>Math.abs(x-WALL1)>3&&Math.abs(x-WALL2)>3;
  /* maple from the reference picture: canopy model on a clay trunk, in red, orange and yellow-orange */
  const MV=[];{const c0=prep(maple,1);if(c0){const shift=(tex,k)=>{const im=tex.image,c=document.createElement('canvas');c.width=im.width;c.height=im.height;const g=c.getContext('2d');g.drawImage(im,0,0);const d=g.getImageData(0,0,c.width,c.height),a=d.data;for(let i=0;i<a.length;i+=4){const r=a[i],gr=a[i+1],b=a[i+2];if(r>gr*1.5&&r>b*1.5){a[i]=Math.min(255,r*(1+k*.12));a[i+1]=gr+(r-gr)*k;a[i+2]=b*(1-k*.4)}}g.putImageData(d,0,0);const t=new THREE.CanvasTexture(c);t.flipY=tex.flipY;t.encoding=THREE.sRGBEncoding;return t};
    [0,.42,.62,.12].forEach(k=>{const g=new THREE.Group(),c=c0.clone(true);if(k)c.traverse(m=>{if(m.isMesh){m.material=m.material.clone();m.material.map=shift(m.material.map,k)}});c.scale.setScalar(.74);c.position.y=.27;g.add(c);const t=mesh(new THREE.CylinderGeometry(.045,.075,.42,9),MAT.trunk);t.position.y=.2;g.add(t);MV.push(g)})}}
  const M1=MV[0],M2=prep(maple2,1),BU=prep(bush,1),RA=prep(rockA,1),RB=prep(rockB,1),CL=prep(cliff,1);
  [RA,RB].forEach(R=>R&&R.traverse(m=>{if(m.isMesh)m.material.color.setRGB(.74,.7,.68)}));
  const tree=(x,z,h)=>{const t=rnd();if(t<.5)place(MV[Math.floor(rnd()*MV.length)]||M2,x,z,h*1.1);else if(t<.62)place(M2||M1,x,z,h*.95);else if(t<.9)place(P,x,z,h);else place(BU,x,z,h*.42)};
  const rock=(x,z,r)=>{const g=place(rnd()<.75?RA:RB,x,z,r*1.15);if(g)g.position.y-=r*.12;return g};
  /* cliff faces: Meshy clay stone-wall pillars set side by side, their mossy tops lipping over the edge */
  if(CL){const bb=new THREE.Box3().setFromObject(CL),sz=bb.getSize(new THREE.Vector3());[[WALL1,0,TOP1],[WALL2,TOP1,TOP2]].forEach(([wx,y0,y1])=>{const R=y1-y0>9?3:2,H=(y1-y0+.25)/R*1.04,w=sz.z*H,d=sz.x*H;for(let r=0;r<R;r++)for(let z=-38+(r%2)*w*.4;z<20;z+=w*.84){const g=new THREE.Group();g.add(CL.clone(true));g.scale.setScalar(H);g.rotation.y=Math.floor(rnd()*4)*Math.PI/2;g.position.set(wx+d/2-.42-(R-1-r)*.1+(rnd()-.5)*.08,y0-.1+r*(y1-y0+.25)/R,z);scene.add(g)}
    for(let z=-30;z<14;z+=3.4){if(Math.abs(z)<2.5)continue;rock(wx-1.4-rnd()*1.6,z,1+rnd()*.9).position.y+=y0-groundY(wx-2)}})}
  /* far side: a thick clay forest right up to the path; near side: low trees that frame the bottom of the picture */
  for(let x=-26;x<86;x+=2.2)for(let z=-3.4;z>-21;z-=2.6){if(!okx(x)||rnd()<.22)continue;tree(x+(rnd()-.5)*1.5,z+(rnd()-.5)*1.4,3+rnd()*1.7+(-z)*.08)}
  for(let x=-26;x<86;x+=2.6)for(let z=4.6;z<13;z+=2.6){if(!okx(x)||rnd()<.3)continue;tree(x+(rnd()-.5)*1.6,z+(rnd()-.5),2+(z-4.6)*.28+rnd()*.8)}
  for(let x=-16;x<NPCX+10;x+=1.6){if(!okx(x))continue;[-1,1].forEach(sd=>{if(rnd()<.4)return;const r=.45+rnd()*.55;rock(x+(rnd()-.5),sd*(1.55+r*.7+rnd()*1.2),r)})}
  for(let i=0;i<26;i++){const x=-16+rnd()*90;if(!okx(x))continue;place(BU,x,(rnd()<.5?-1:1)*(1.9+rnd()*2),.7+rnd()*.5)}
  [[-4,1],[4,-1],[12,1],[21,-1],[27,1],[33,-1],[41,1],[45,-1],[51,1],[57,-1]].forEach(([x,sd])=>{const g=place(LN,x,sd*1.25,.9,0);if(g){const glow=new THREE.Mesh(new THREE.BoxGeometry(.15,.12,.15),new THREE.MeshBasicMaterial({color:"#ffe9a8"}));glow.position.set(x,groundY(x)+.9*LNY,sd*1.25);scene.add(glow)}});
  [[4,1],[41,1],[57,-1]].forEach(([x,sd])=>{const l=new THREE.PointLight('#ffcf7a',.9,7,2);l.position.set(x,groundY(x)+.9,sd*1.25);scene.add(l)});
  if(CB){const c=place(CB,NPCX+3.5,-5.5,4.2,-.5);const wl=new THREE.PointLight('#ffc060',1.1,9,2);wl.position.set(NPCX+3,TOP2+1.5,-3.6);scene.add(wl)}
  start();
}catch(e){console.error(e);$('load').textContent='불러오기 실패: '+e.message}})();

/* ---------- game ---------- */
let idleT=0,v=0,lastKey='',jumpT=0,tripT=0,rockT=3.5,rockY=0,rockOn=false,holdX=false,hi=0,stam=1,pullT=0,camPos=new THREE.Vector3(),camLook=new THREE.Vector3(),pressT=0,moveT=0,fromY=0,toY=0,toZ=0,fromZ=0;
const HEART='<svg viewBox="0 0 32 30"><path d="M16 28 C4 19 1 13 1 8.5 C1 4 4.5 1 8.5 1 C11.5 1 14.5 2.8 16 5.5 C17.5 2.8 20.5 1 23.5 1 C27.5 1 31 4 31 8.5 C31 13 28 19 16 28 Z" fill="#ef3a45" stroke="#7a1420" stroke-width="2"/><ellipse cx="9.5" cy="8" rx="3.6" ry="2.4" fill="#ff9aa0" transform="rotate(-25 9.5 8)"/></svg>';
const MAXH=8;let hearts=MAXH,winded=false;T.hearts=hearts;
function drawHearts(){const e=$('hearts');if(!e.children.length)e.innerHTML=Array(MAXH).fill('<i>'+HEART+'</i>').join('');[...e.children].forEach((h,i)=>h.classList.toggle('off',i>=hearts))}
function loseHeart(){hearts--;T.hearts=hearts;drawHearts();const h=$('hearts').children[Math.max(0,hearts)];h.classList.add('pop');setTimeout(()=>h.classList.remove('pop'),220);
  if(hearts<=0){hearts=MAXH;T.hearts=hearts;later(()=>{drawHearts();const gy=groundY(T.s);T.s=gy===0?-6:gy===TOP1?WALL1+1:WALL2+1;T.h=0;v=0;hi=0;stam=1;tripT=0;pullT=0;rockOn=false;rock.visible=false;T.warn=false;$('warn').classList.remove('on');hero.position.z=0;setMode('walk');play('idle');banner('기운이 다 빠졌다','이 구간 처음부터 다시 걷는다',2600);hint(['z','c'])},900)}}
function setMode(m){T.mode=m;$('sec').textContent={walk:'숲길 걷기',rope:'밧줄 구간',wall:'암벽 구간',meet:'만남',pull:''}[m]||$('sec').textContent;if(KEYSETS[m])setKeys(m);}
function start(){$('load').style.display='none';drawHearts();if(composer||location.hash.includes('noblur'))$('stage').classList.add('noblur');const hp=new URLSearchParams(location.hash.slice(1));
  if(hp.has('res')){const win=hp.get('res')==='w';T.s=NPCX-1.9;T.done=true;hero.rotation.y=Math.PI/2;hero.position.set(T.s,TOP2,0);setMode('meet');play(win?'cheer':'idle');if(win)later(()=>play('idle',.4),2600);nplay(win?'idle':'cheer');banner(win?'대결 승리!':'대결 패배...',win?'순자 할머니가 길을 비켜 준다. 다음 구간으로!':'X를 눌러 다시 도전',60000);$('meet').classList.add('on');hint('x');last=performance.now();requestAnimationFrame(loop);return}
T.s=-6;T.h=0;T.time=0;v=0;hero.rotation.y=Math.PI/2;setMode('walk');play('idle');banner('숲길 걷기','Z·C를 번갈아 눌러 걷고 달리기, 통나무는 X로 점프');hint(['z','c']);last=performance.now();requestAnimationFrame(loop)}
function toggleEq(id){const e=equip[id];if(e){e.visible=!e.visible;$('eq_'+id).classList.toggle('on',e.visible)}}
['hat','bag'].forEach(id=>$('eq_'+id).addEventListener('click',()=>toggleEq(id)));
function down(k){if(T.mode==='walk'){if(tripT>0)return;
    if(k==='x'){if(jumpT<=0){jumpT=.75;play('jump',.08,1.5);if(acts.jump)acts.jump.reset();tone(520,.12,'square',.07,900)}return}
    if(k!==lastKey){lastKey=k;v=Math.min(5.4,v+.62);tone(180,.05,'triangle',.12,120);T.next=k==='z'?'c':'z';hint(T.next)}else{v=Math.max(0,v-.4)}}
  else if(T.mode==='rope'){if(k==='x'){holdX=true;T.hold=true;document.querySelector('#keys [data-k="x"]').classList.add('held');return}
    if(holdX||pullT>0)return;if(k!==lastKey){lastKey=k;T.h+=.17;pressT=.28;tone(240+T.h*30,.05,'triangle',.1);T.next=k==='z'?'c':'z';hint(T.warn?'x':T.next)}}
  else if(T.mode==='wall'){if(moveT>0||pullT>0)return;const h=holds[hi];if(!h)return;
    if(k===h.k){fromY=T.h;toY=h.y-TOP1-.95;fromZ=hero.position.z;toZ=HZ[h.k]*.45;moveT=.26;hi++;stam=Math.min(1,stam+.05);tone(330+hi*40,.07,'square',.07);play('wall',.08,1.6);markHold()}
    else{stam-=.17;pop('미끄덩!','#9bd0ff');tone(130,.15,'sawtooth',.1,80);shake();if(hi>0){hi--;fromY=T.h;toY=hi>0?holds[hi-1].y-TOP1-.95:0;fromZ=hero.position.z;toZ=hi>0?HZ[holds[hi-1].k]*.45:0;moveT=.3;markHold()}}}
  else if(T.mode==='meet'&&k==='x'){if(window.__DUEL){location.href=window.__DUEL+'#run&back='+encodeURIComponent(location.href.split('#')[0])+'&st='}else pop('여기서 2D 대결 화면으로!','#ffe14d')}}
function up(k){if(k==='x'){holdX=false;T.hold=false;document.querySelector('#keys [data-k="x"]').classList.remove('held')}}
function markHold(){holds.forEach((h,i)=>{h.m.material.emissiveIntensity=i===hi?.7:0;h.m.scale.set(.7,1,1.2).multiplyScalar(i===hi?1.35:1)});T.nextHold=holds[hi]?holds[hi].k:'';hint(T.nextHold)}
function shake(){const s=$('stage');s.classList.remove('shake');void s.offsetWidth;s.classList.add('shake')}
addEventListener('keydown',e=>{if(e.repeat)return;const k=e.key.toLowerCase();if(k==='1')toggleEq('hat');if(k==='2')toggleEq('bag');if(k.length===1&&'zxc'.includes(k)){const el=document.querySelector('#keys [data-k="'+k+'"]');el.classList.add('hit');setTimeout(()=>el.classList.remove('hit'),100);down(k)}});
addEventListener('keyup',e=>up(e.key.toLowerCase()));
document.querySelectorAll('#keys .key').forEach(el=>{const k=el.dataset.k;el.addEventListener('pointerdown',e=>{e.preventDefault();down(k)});el.addEventListener('pointerup',()=>up(k));el.addEventListener('pointerleave',()=>up(k))});
let last=0;
let acc=0;
function loop(){const now=performance.now();acc+=Math.min(.5,(now-last)/1000);last=now;let n=0;while(acc>=1/60&&n<30){step(1/60,now);acc-=1/60;n++}if(composer){if(bokeh)bokeh.uniforms.focus.value=cam.position.distanceTo(camLook);composer.render()}else renderer.render(scene,cam);requestAnimationFrame(loop)}
/* self-play for automated checks: open with #auto */
const AUTO=location.hash.includes('auto');let autoT=0,autoHold=0;
function autoplay(dt){autoT-=dt;if(autoHold>0){autoHold-=dt;if(autoHold<=0)up('x')}if(autoT>0)return;autoT=.1;
  if(T.mode==='walk'){if(T.log&&jumpT<=0)down('x');else down(T.next||'z')}
  else if(T.mode==='rope'){if(T.warn){if(!holdX){down('x');autoHold=1.3}}else if(!holdX)down(T.next||'z')}
  else if(T.mode==='wall'){autoT=.34;if(T.nextHold)down(T.nextHold)}}
function step(dt,now){if(AUTO)autoplay(dt);if(!T.done)T.time+=dt;$('time').textContent=String(Math.floor(T.time/60)).padStart(2,'0')+':'+String(Math.floor(T.time%60)).padStart(2,'0');
  let cx=7.6,cy=11.6,cz=13.8,lx=1.2,ly=.4;
  if(T.mode==='walk'){
    if(tripT>0){tripT-=dt;v=0;if(tripT<=0){play('idle');hint(['z','c'])}}
    else{v=Math.max(0,v-2.4*dt);if(v>3.4)stam-=dt*.085;else stam=Math.min(1,stam+dt*(v<.3?.3:.14));if(stam<=0&&!winded){winded=true;stam=0;pop('헉헉!','#9bd0ff');tone(200,.25,'sine',.1,120)}if(winded){v=Math.min(v,1.5);if(stam>.45)winded=false}T.s+=v*dt;if(jumpT>0)jumpT-=dt;
      if(jumpT<=0){if(v<.25){idleT+=dt;const L=acts.idle2?acts.idle2.getClip().duration:0;play(L&&idleT>5&&idleT<5+L?'idle2':'idle',.35);if(idleT>=5+L)idleT=0}else{idleT=0}if(v<.25){}else if(v<3.2)play('walk',.2,.7+v/2.6);else play(acts.runfast&&v>4.6?'runfast':'run',.2,.75+v/7)}
      for(const L of logs){if(!L.hit&&Math.abs(T.s-L.x)<.38&&groundY(T.s)===groundY(L.x)){if(jumpT>.12){L.hit=true;pop('폴짝!','#ffe14d');tone(784,.1,'square',.07)}else{L.hit=true;tripT=1.5;T.falls++;loseHeart();play('fall',.08,1.3);if(acts.fall)acts.fall.reset();pop('꽈당!','#ff8a8a');shake();tone(140,.3,'sawtooth',.12,60);later(()=>{L.hit=false;T.s=L.x-1.6},1400)}}}
      T.log=logs.some(L=>!L.hit&&L.x-T.s>0&&L.x-T.s<1.9&&groundY(T.s)===groundY(L.x));if(T.log)hint('x');else if(jumpT<=0&&tripT<=0)hint(T.next||['z','c']);
      const gy=groundY(T.s);
      if(gy===0&&T.s>=WALL1-1.05){T.s=WALL1-1.05;T.h=0;v=0;lastKey='';setMode('rope');play('rope',.25,0);banner('밧줄 구간','Z·C 번갈아 연타로 오르기, 돌이 떨어지면 X를 꾹 눌러 버티기');rockT=3}
      else if(gy===TOP1&&T.s>=WALL2-1.0){T.s=WALL2-1.0;T.h=0;v=0;hi=0;stam=1;setMode('wall');play('wall',.25,0);banner('암벽 구간','빛나는 손잡이 색의 키를 눌러라. 힘이 다 떨어지기 전에!');markHold()}
      else if(gy===TOP2&&T.s>=NPCX-1.9){T.s=NPCX-1.9;v=0;T.done=true;setMode('meet');play('cheer',.2);later(()=>{if(T.mode==='meet')play('idle',.4)},2400);nplay('wave');later(()=>nplay('idle'),3200);hint('x');banner('순자 할머니를 만났다!','"젊은 사람이 박수도 못 쳐? 나랑 한판 붙어!"',6000);$('meet').classList.add('on')}}
    const jy=jumpT>0?Math.sin((1-jumpT/.75)*Math.PI)*.85:0;hero.position.set(T.s,groundY(T.s)+jy,0);T.v=v}
  else if(T.mode==='rope'){cx=-11;cy=8;cz=13;lx=.2;ly=1.4;stam=Math.min(1,stam+dt*(holdX?.25:.05));
    if(pullT>0){pullT-=dt;const p=1-pullT/.7;hero.position.set(WALL1-1.05+p*1.9,TOP1-1.5+Math.min(1,p*1.6)*1.5+Math.sin(p*Math.PI)*.4,0);if(pullT<=0){T.s=WALL1+.9;v=1.5;lastKey='';setMode('walk');play('walk');banner('숲길 걷기','다음은 암벽이다',1400);hint(['z','c'])}}
    else{pressT-=dt;if(!holdX)T.h=Math.max(0,T.h-.22*dt);if(cur)cur.timeScale=holdX?0:pressT>0?1.7:0;
      rockT-=dt;if(!rockOn&&rockT<=.9&&!T.warn){T.warn=true;$('warn').classList.add('on');tone(1200,.09);setTimeout(()=>tone(1200,.09),140);hint('x')}
      if(!rockOn&&rockT<=0){rockOn=true;rockY=TOP1+3;rock.visible=true}
      if(rockOn){rockY-=13*dt;rock.position.set(WALL1-.8,rockY,.05);rock.rotation.x+=dt*7;const hy=T.h+1.2;
        if(rockY<hy+.5&&rockY>hy-.6&&T.warn){T.warn=false;$('warn').classList.remove('on');if(holdX){pop('버텼다!','#ffe14d');tone(784,.08);tone(1175,.12)}else{T.h=Math.max(0,T.h-2.6);T.falls++;loseHeart();pop('으악!','#ff8a8a');shake();tone(150,.3,'sawtooth',.12,60)}hint(T.next||'z')}
        if(rockY<-1){rockOn=false;rock.visible=false;rockT=2.6+Math.random()*2.4}}
      hero.position.set(WALL1-1.05,T.h,0);
      if(T.h>=TOP1-1.5){T.warn=false;$('warn').classList.remove('on');rockOn=false;rock.visible=false;pullT=.7;play('jump',.1,1.2);pop('올라왔다!','#ffe14d');tone(660,.1);setTimeout(()=>tone(990,.15),90)}}}
  else if(T.mode==='wall'){cx=-11;cy=8;cz=12.5;lx=.2;ly=1.5;
    if(pullT>0){pullT-=dt;const p=1-pullT/.7;hero.position.set(WALL2-1.0+p*1.6,TOP2-1.5+Math.min(1,p*1.6)*1.5+Math.sin(p*Math.PI)*.4,0);if(pullT<=0){T.s=WALL2+1;v=1.5;lastKey='';setMode('walk');play('walk');banner('정상 능선','누가 기다리고 있다',1400);hint(['z','c'])}}
    else{stam-=dt*(.075+hi*.004);if(moveT>0){moveT-=dt;const p=1-Math.max(0,moveT)/.26;T.h=fromY+(toY-fromY)*Math.min(1,p);hero.position.z=fromZ+(toZ-fromZ)*Math.min(1,p)}else if(cur)cur.timeScale=0;
      
      if(stam<=0){stam=1;hi=0;T.h=0;T.falls++;loseHeart();hero.position.z=0;pop('힘이 다 빠졌다!','#ff8a8a');shake();tone(150,.4,'sawtooth',.12,50);markHold()}
      hero.position.set(WALL2-1.0,TOP1+T.h,hero.position.z);
      if(hi>=holds.length&&moveT<=0){pullT=.7;play('jump',.1,1.2);pop('정복!','#ffe14d');holds.forEach(h=>h.m.material.emissiveIntensity=0);hint('')}}}
  else if(T.mode==='meet'){cx=5.6;cy=9.6;cz=11.4;lx=1;ly=.5;stam=Math.min(1,stam+dt*.3);hero.position.set(T.s,TOP2,0);hero.rotation.y+=(Math.PI/2-.55-hero.rotation.y)*Math.min(1,dt*4);if(npc)npc.rotation.y+=(-Math.PI/2+.55-npc.rotation.y)*Math.min(1,dt*4)}
  for(const t of timers)if(!t.done&&now>=t.at){t.done=true;t.f()}
  if(mixer)mixer.update(dt);if(npcMixer)npcMixer.update(dt);
  const hp=hero.position;blob.position.set(hp.x,groundY(hp.x)+.05,hp.z);blob.visible=T.mode==='walk'||T.mode==='meet';
  const tp=new THREE.Vector3(hp.x+cx,hp.y+cy,cz),tl=new THREE.Vector3(hp.x+lx,hp.y+ly,0);if(camPos.lengthSq()===0){camPos.copy(tp);camLook.copy(tl)}camPos.lerp(tp,1-Math.pow(.02,dt));camLook.lerp(tl,1-Math.pow(.01,dt));cam.position.copy(camPos);cam.lookAt(camLook);
  sun.position.set(hp.x+7,hp.y+20,13);sun.target.position.copy(hp);
  const total=NPCX-1.9+6,prog=Math.max(0,Math.min(1,((T.mode==='rope'?WALL1:T.mode==='wall'?WALL2:T.s)+6+(T.mode==='rope'?T.h/TOP1*2:0))/total));$('progI').style.width=(prog*100)+'%';$('progH').style.left=(prog*100)+'%';$('stamI').style.width=Math.max(0,stam*86)+'%';const low=stam<.3||winded;$('stam').classList.toggle('low',low);$('lung').classList.toggle('low',low);T.stam=stam;
}
const timers=[];function later(f,ms){timers.push({at:performance.now()+ms,f,done:false})}
