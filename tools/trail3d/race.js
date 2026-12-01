/* Action duel prototype: hurdle race. Meshy 3D characters run on a 2D backdrop. Z/C alternate = run (mash), X = jump. */
const $=id=>document.getElementById(id);
const R=window.__r={state:'load',x:0,rx:0,v:0,next:'z',hurdle:false,time:0,win:null};
const LEN=120,HURD=[14,24,33,43,52,60,69,77,86,94,102,110],RH=[19,38,57,74,90,106];
const renderer=new THREE.WebGLRenderer({canvas:$('gl'),antialias:true,alpha:true});renderer.outputEncoding=THREE.sRGBEncoding;renderer.shadowMap.enabled=!location.hash.includes('auto');renderer.shadowMap.type=THREE.PCFSoftShadowMap;
const scene=new THREE.Scene(),cam=new THREE.PerspectiveCamera(34,16/9,.1,200);
scene.add(new THREE.HemisphereLight('#eef6ff','#8a7a55',.7));const sun=new THREE.DirectionalLight('#fff1d6',.75);sun.castShadow=true;sun.shadow.mapSize.set(1024,1024);Object.assign(sun.shadow.camera,{left:-9,right:9,top:9,bottom:-9,near:1,far:50});scene.add(sun,sun.target);
function fit(){const w=Math.min(innerWidth,innerHeight*16/9),h=w*9/16,st=$('stage');st.style.width=w+'px';st.style.height=h+'px';st.style.setProperty('--u',w/100+'px');renderer.setPixelRatio(Math.min(2,devicePixelRatio||1));renderer.setSize(w,h,false)}
addEventListener('resize',fit);fit();
const mat=c=>new THREE.MeshStandardMaterial({color:c,roughness:.95,metalness:0});
const ground=new THREE.Mesh(new THREE.PlaneGeometry(400,26),mat('#c9a877'));ground.rotation.x=-Math.PI/2;ground.position.set(60,0,9);ground.receiveShadow=true;scene.add(ground);
const grass=new THREE.Mesh(new THREE.PlaneGeometry(400,30),mat('#86a85c'));grass.rotation.x=-Math.PI/2;grass.position.set(60,-.01,-18);grass.receiveShadow=true;scene.add(grass);
for(let x=0;x<=LEN;x+=10){const l=new THREE.Mesh(new THREE.PlaneGeometry(.12,7),new THREE.MeshBasicMaterial({color:'#fff7e6',transparent:true,opacity:.6}));l.rotation.x=-Math.PI/2;l.position.set(x,.01,-.4);scene.add(l)}
function hurdle(x,z){const g=new THREE.Group();const bar=new THREE.Mesh(new THREE.CylinderGeometry(.11,.11,1.5,10),mat('#7a5230'));bar.rotation.x=Math.PI/2;bar.position.y=.42;g.add(bar);[-.7,.7].forEach(s=>{const p=new THREE.Mesh(new THREE.CylinderGeometry(.07,.09,.5,8),mat('#5c3d22'));p.position.set(0,.22,s);g.add(p)});g.traverse(m=>{if(m.isMesh)m.castShadow=true});g.position.set(x,0,z);scene.add(g);return g}
const hk=HURD.map(x=>({x,g:hurdle(x,1.1),hit:false})),hr=RH.map(x=>({x,g:hurdle(x,-1.9),hit:false}));
const gate=new THREE.Group();[[-3.2],[2.4]].forEach(([z])=>{const p=new THREE.Mesh(new THREE.CylinderGeometry(.1,.1,3,8),mat('#e5484d'));p.position.set(LEN,1.5,z);gate.add(p)});const tape=new THREE.Mesh(new THREE.BoxGeometry(.06,.3,5.6),mat('#ffe14d'));tape.position.set(LEN,2.6,-.4);gate.add(tape);scene.add(gate);
const b2ab=s=>{const b=atob(s),u=new Uint8Array(b.length);for(let i=0;i<b.length;i++)u[i]=b.charCodeAt(i);return u.buffer};
const loader=new THREE.GLTFLoader();const load=k=>new Promise((res,rej)=>window.__GLB[k]?loader.parse(b2ab(window.__GLB[k]),'',res,rej):res(null));
function fixClip(c,loop){c.tracks.forEach(t=>{if(!t.name.endsWith('.position'))return;const v=t.values,n=t.times.length;if(n<2)return;let mx=0;for(let a=0;a<3;a++)for(let i=0;i<n;i++)mx=Math.max(mx,Math.abs(v[i*3+a]-v[a]));if(mx<1e-4)return;const T0=t.times[0],T1=t.times[n-1];for(let a=0;a<3;a++){const d=v[(n-1)*3+a]-v[a];for(let i=0;i<n;i++){const p=(t.times[i]-T0)/(T1-T0||1);if(loop)v[i*3+a]-=d*p;else if(a!==1)v[i*3+a]=v[a]}}});return c}
function actor(gltf,h){const g=new THREE.Group(),s=gltf.scene;s.traverse(m=>{if(m.isMesh){m.castShadow=true;m.frustumCulled=false;if(m.material)m.material.metalness=0}});g.add(s);scene.add(g);const mixer=new THREE.AnimationMixer(s);const A={g,mixer,acts:{},cur:null};
  A.add=(n,c,loop=true)=>{if(!c)return;A.acts[n]=mixer.clipAction(fixClip(c,loop));if(!loop){A.acts[n].setLoop(THREE.LoopOnce,1);A.acts[n].clampWhenFinished=true}};
  A.play=(n,fade=.15,ts=1)=>{const a=A.acts[n]||A.acts.run||A.acts.idle;if(!a)return;a.timeScale=ts;if(A.cur===a)return;a.reset();a.fadeIn(fade);a.play();if(A.cur)A.cur.fadeOut(fade);A.cur=a};
  A.size=()=>{mixer.update(0);g.updateMatrixWorld(true);const b=new THREE.Box3(),v=new THREE.Vector3();s.traverse(m=>{if(m.isSkinnedMesh){const p=m.geometry.attributes.position;for(let i=0;i<p.count;i+=7){v.fromBufferAttribute(p,i);m.boneTransform(i,v);v.applyMatrix4(m.matrixWorld);b.expandByPoint(v)}}});s.scale.multiplyScalar(h/(b.max.y-b.min.y))};return A}
let K,N,ANI=['rope','wall','hang','balance','jump','cheer','fall','ladder','runfast','grab'],ONE={jump:1,cheer:1,fall:1};
(async()=>{try{const [kim,ar,aa,sunja,sr]=await Promise.all(['kim','a_run','a_all','sunja','s_run'].map(load));
  K=actor(kim,1.5);K.add('idle',kim.animations[0]);K.add('run',ar.animations[0]);aa.animations.forEach((c,i)=>K.add(ANI[i],c,!ONE[ANI[i]]));K.size();K.g.rotation.y=Math.PI/2;K.play('idle');
  N=actor(sunja,1.4);N.add('idle',sunja.animations[0]);if(sr)N.add('run',sr.animations[0]);N.size();N.g.rotation.y=Math.PI/2;N.play('idle');
  $('load').style.display='none';R.state='ready';last=performance.now();requestAnimationFrame(loop);$('start').classList.add('on');if(AUTO)begin()}catch(e){console.error(e);$('load').textContent='불러오기 실패: '+e.message}})();
let ac;function tone(f,d,type='square',v=.08,slide=0){try{ac=ac||new (window.AudioContext||window.webkitAudioContext)();const t=ac.currentTime,o=ac.createOscillator(),g=ac.createGain();o.type=type;o.frequency.setValueAtTime(f,t);if(slide)o.frequency.exponentialRampToValueAtTime(slide,t+d);g.gain.setValueAtTime(v,t);g.gain.exponentialRampToValueAtTime(.001,t+d);o.connect(g).connect(ac.destination);o.start(t);o.stop(t+d+.02)}catch(e){}}
function pop(t,col){const p=$('pop');p.textContent=t;p.style.color=col||'#fff';p.classList.remove('on');void p.offsetWidth;p.classList.add('on')}
function shake(){const s=$('stage');s.classList.remove('shake');void s.offsetWidth;s.classList.add('shake')}
let v=0,lastKey='',jumpT=0,tripT=0,rv=0,rjump=0,rtrip=0,cd=0,last=0,acc=0,beatT=0;const AUTO=location.hash.includes('auto');let autoT=0;
function begin(){if(R.state!=='ready'&&R.state!=='done')return;$('start').classList.remove('on');$('result').classList.remove('on');R.x=0;R.rx=0;v=0;rv=0;jumpT=tripT=rjump=rtrip=0;R.time=0;lastKey='';hk.forEach(h=>h.hit=false);hr.forEach(h=>h.hit=false);K.play('idle');N.play('idle');R.state='count';cd=2.4;tone(880,.08)}
function down(k){if(R.state==='ready'||R.state==='done'){if(k==='x')begin();return}if(R.state!=='run'||tripT>0)return;
  if(k==='x'){if(jumpT<=0){jumpT=.62;K.play('jump',.06,1.7);K.acts.jump.reset();tone(520,.12,'square',.07,900)}return}
  if(k!==lastKey){lastKey=k;v=Math.min(9.5,v+.72);tone(170,.04,'triangle',.1,110);R.next=k==='z'?'c':'z'}else v=Math.max(0,v-.5)}
addEventListener('keydown',e=>{if(e.repeat)return;const k=e.key.toLowerCase();if(k===' '||k==='enter'){e.preventDefault();begin();return}if(k.length===1&&'zxc'.includes(k)){const el=document.querySelector('#keys [data-k="'+k+'"]');el.classList.add('hit');setTimeout(()=>el.classList.remove('hit'),100);down(k)}});
document.querySelectorAll('#keys .key').forEach(el=>el.addEventListener('pointerdown',e=>{e.preventDefault();down(el.dataset.k)}));$('start').addEventListener('click',begin);$('again').addEventListener('click',begin);
function step(dt){
  if(R.state==='count'){const b=Math.ceil(cd/.8);cd-=dt;const n=Math.ceil(cd/.8);if(n!==b){tone(n>0?880:1320,.1)}$('count').textContent=cd>0?['출발!','준비','제자리에'][Math.min(2,Math.max(0,n))]:'';if(cd<=0){R.state='run';$('count').textContent='';K.play('run');N.play('run')}}
  if(R.state==='run'){R.time+=dt;
    if(AUTO){autoT-=dt;if(autoT<=0){autoT=.085;if(R.hurdle&&jumpT<=0)down('x');else down(R.next)}}
    if(tripT>0){tripT-=dt;v=0;if(tripT<=0)K.play('run')}else{v=Math.max(0,v-(v*.85+.6)*dt);R.x+=v*dt;if(jumpT>0){jumpT-=dt;if(jumpT<=0)K.play(v>7?'runfast':'run',.1)}else{K.play(v>7?'runfast':'run',.2,.5+v/8)}}
    for(const h of hk){if(!h.hit&&Math.abs(R.x-h.x)<.35){h.hit=true;if(jumpT>.08){pop('폴짝!','#ffe14d');tone(784,.08)}else{tripT=1.1;K.play('fall',.06,1.6);K.acts.fall.reset();pop('꽈당!','#ff8a8a');shake();tone(140,.3,'sawtooth',.12,60)}}}
    R.hurdle=hk.some(h=>!h.hit&&h.x-R.x>0&&h.x-R.x<Math.max(1.1,v*.3));
    /* rival: steady runner that speeds up near the end and trips now and then */
    if(rtrip>0){rtrip-=dt;rv=0;if(rtrip<=0)N.play('run')}else{const target=5.2+R.rx/LEN*1.6+Math.sin(R.time*1.3)*.5;rv+=(target-rv)*Math.min(1,dt*2.5);R.rx+=rv*dt;if(N.cur)N.cur.timeScale=.6+rv/7}
    if(rjump>0)rjump-=dt;for(const h of hr){if(!h.hit&&h.x-R.rx<1.2){h.hit=true;if(Math.random()<.22){rtrip=1.0;N.play('idle',.1);pop('할머니 꽈당!','#fff')}else rjump=.6}}
    document.querySelector('#keys [data-k="x"]').classList.toggle('hint',R.hurdle);['z','c'].forEach(k=>document.querySelector('#keys [data-k="'+k+'"]').classList.toggle('hint',!R.hurdle&&k===R.next));
    if(R.x>=LEN||R.rx>=LEN){R.win=R.x>=LEN&&R.x>=R.rx;R.state='done';K.play(R.win?'cheer':'idle',.2);N.play('idle');$('stamp').textContent=R.win?'1등!':'졌다...';$('stamp').style.color=R.win?'#e5484d':'#3b5bdb';$('rsum').textContent='기록 '+R.time.toFixed(2)+'초 · 할머니와 '+Math.abs(R.x-R.rx).toFixed(1)+'m 차이';$('result').classList.add('on');shake();R.win?[523,659,784,1047].forEach((f,i)=>setTimeout(()=>tone(f,.2),i*110)):tone(160,.4,'sawtooth',.12,70)}}
  const jy=jumpT>0?Math.sin((1-jumpT/.62)*Math.PI)*.75:0;K.g.position.set(R.x,jy,1.1);N.g.position.set(R.rx,rjump>0?Math.sin((1-rjump/.6)*Math.PI)*.6:0,-1.9);
  K.mixer.update(dt);N.mixer.update(dt);R.v=v}
function loop(){const now=performance.now();acc+=Math.min(.5,(now-last)/1000);last=now;let n=0;while(acc>=1/60&&n<30){if(K&&N)step(1/60);acc-=1/60;n++}
  const cx=R.x+2.2+Math.min(2,v*.12);cam.position.set(cx,1.7,9.2);cam.lookAt(cx,1.05,0);sun.position.set(cx-8,16,10);sun.target.position.set(cx,0,0);
  const st=$('stage');st.style.setProperty('--px',(-cx*14)+'px');st.style.setProperty('--px2',(-cx*30)+'px');
  $('barK').style.left=(Math.min(1,R.x/LEN)*100)+'%';$('barN').style.left=(Math.min(1,R.rx/LEN)*100)+'%';$('spd').style.width=(v/9.5*100)+'%';$('time').textContent=R.time.toFixed(1)+'초';
  renderer.render(scene,cam);requestAnimationFrame(loop)}
