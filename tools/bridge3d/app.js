import * as THREE from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';
import { loadEquipment, attachEquipment, addHatClip, updateHatClip } from './equip.js';


// 2.5D hybrid: Flow plate (background) + clay 3D hero, composited in one pass so the hero
// shares the plate's light, tone, softness and grain, stands between the railings, and presses the planks.
// Scene kit (art-direction 0-H): everything scene-specific comes from window.__SCENE (scene.json) + plate + front images.
const SC = window.__SCENE;
const [W, H] = SC.size, PATH = SC.path.points, CHAR_PX = SC.path.charPx, DECK_UP = SC.deck.up, DECK_DOWN = SC.deck.down;
const col3 = c => new THREE.Color(c), v3 = a => new THREE.Vector3(...a);
function along(t) { const n = PATH.length - 1, f = Math.max(0, Math.min(t, 0.9999)) * n, i = Math.floor(f), u = f - i; return [PATH[i][0] + (PATH[i + 1][0] - PATH[i][0]) * u, PATH[i][1] + (PATH[i + 1][1] - PATH[i][1]) * u]; }

// ---------- renderer ----------
const canvas = document.getElementById('gl');
const plateImg = document.getElementById('plate');
const renderer = new THREE.WebGLRenderer({ canvas, alpha: false, antialias: false });
renderer.setPixelRatio(Math.min(2, window.devicePixelRatio || 1));
renderer.setSize(W, H, false);
renderer.outputColorSpace = THREE.SRGBColorSpace;
renderer.shadowMap.enabled = false;
renderer.shadowMap.type = THREE.PCFShadowMap;
const buf = renderer.getDrawingBufferSize(new THREE.Vector2());
// hero is supersampled 2x and box-filtered in the composite: the clay texture atlas packs hair/skin/suit islands
// side by side, so plain mip filtering at this small on-screen size bleeds them into specks.
const SS = Math.min(2, 4096 / buf.x);
const mkRT = (ss = 1) => new THREE.WebGLRenderTarget(Math.round(buf.x * ss), Math.round(buf.y * ss), { samples: 4, type: THREE.HalfFloatType });
const rtChar = mkRT(SS), rtShadow = mkRT();

// ---------- 3D scene (hero on layer 1, ground shadow on layer 2) ----------
const L_CHAR = 1, L_SHADOW = 2; let HEAD_LIFT = -0.32;
const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(SC.camera.fov, W / H, 0.5, 200);
{ const D = SC.camera.dist, a = THREE.MathUtils.degToRad(SC.camera.pitchDeg); camera.position.set(0, D * Math.sin(a), D * Math.cos(a)); camera.lookAt(0, 0, 0); camera.updateMatrixWorld(); }

// Plate light: low warm sun from the upper-left, slightly behind (shadows fall right/front),
// soft warm sky, orange bounce off the planks and autumn leaves, cool-free.
const lights = [];
const L = SC.light;
const hemi = new THREE.HemisphereLight(col3(L.hemi.sky), col3(L.hemi.ground), L.hemi.intensity); lights.push(hemi);
const sun = new THREE.DirectionalLight(col3(L.sun.color), L.sun.intensity);
sun.castShadow = true; sun.shadow.mapSize.set(1024, 1024); sun.shadow.bias = -0.0008; sun.shadow.normalBias = 0.02; sun.shadow.radius = 5;
const fill = new THREE.DirectionalLight(col3(L.fill.color), L.fill.intensity);
const bounce = new THREE.DirectionalLight(col3(L.bounce.color), L.bounce.intensity);
const rim = new THREE.DirectionalLight(col3(L.rim.color), L.rim.intensity);
lights.push(sun, fill, bounce, rim);
for (const l of lights) { l.layers.enableAll(); scene.add(l); if (l.target) scene.add(l.target); }
sun.shadow.camera.layers.enableAll();
const SUN_OFF = v3(L.sun.offset), FILL_OFF = v3(L.fill.offset), BOUNCE_OFF = v3(L.bounce.offset), RIM_OFF = v3(L.rim.offset);

// screen (plate px) -> world: the deck lies in a vertical plane through the two landings,
// so the sagging middle goes DOWN instead of coming toward the camera.
const ray = new THREE.Raycaster(), ndc = new THREE.Vector2();
const floor = new THREE.Plane(new THREE.Vector3(0, 1, 0), 0);
function rayAt(px, py) { ndc.set(px / W * 2 - 1, -(py / H * 2 - 1)); ray.setFromCamera(ndc, camera); return ray.ray; }
const endA = rayAt(...PATH[0]).intersectPlane(floor, new THREE.Vector3());
const endB = rayAt(...PATH[PATH.length - 1]).intersectPlane(floor, new THREE.Vector3());
const deckPlane = new THREE.Plane().setFromNormalAndCoplanarPoint(new THREE.Vector3().subVectors(endB, endA).cross(new THREE.Vector3(0, 1, 0)).normalize(), endA);
function worldAt(t, out) { const [x, y] = along(t); return rayAt(x, y).intersectPlane(deckPlane, out) || out.copy(endA); }
function projectPx(v) { const p = v.clone().project(camera); return [(p.x + 1) / 2 * W, (1 - p.y) / 2 * H]; }

// contact shadow + plank occlusion (warm brown, soft), drawn into its own layer
const shadowMat = new THREE.ShadowMaterial({ color: 0x3a1e0a, opacity: 0.38 });
const catcher = new THREE.Mesh(new THREE.PlaneGeometry(2.2, 2.2), shadowMat);
catcher.rotation.x = -Math.PI / 2; catcher.receiveShadow = true; catcher.layers.set(L_SHADOW); // not added: soft blobs read closer to the plate's shadows
const blobTex = (() => { const c = document.createElement('canvas'); c.width = c.height = 64; const g = c.getContext('2d');
  const gr = g.createRadialGradient(32, 32, 1, 32, 32, 32); gr.addColorStop(0, 'rgba(255,255,255,1)'); gr.addColorStop(0.4, 'rgba(255,255,255,.6)'); gr.addColorStop(1, 'rgba(255,255,255,0)');
  g.fillStyle = gr; g.fillRect(0, 0, 64, 64); return new THREE.CanvasTexture(c); })();
const blobMat = new THREE.MeshBasicMaterial({ map: blobTex, transparent: true, depthWrite: false, depthTest: false, color: col3(SC.shadow.color) });
const blob = new THREE.Mesh(new THREE.PlaneGeometry(1, 1), blobMat);
blob.rotation.x = -Math.PI / 2; blob.layers.set(L_SHADOW); scene.add(blob);
// soft cast shadow stretched away from the sun (matches the plate's shadows falling right)
const castMat = blobMat.clone(); const cast = new THREE.Mesh(blob.geometry, castMat); cast.rotation.x = -Math.PI / 2; cast.layers.set(L_SHADOW); scene.add(cast);

// matte clay: no gloss, soft warm wrap at the silhouette (subsurface feel)
function clayMaterial(map, normalMap) {
  if (map) { map.anisotropy = renderer.capabilities.getMaxAnisotropy(); map.needsUpdate = true; }
  // real sculpted relief comes from Meshy's normal map; no fake noise on top
  const m = new THREE.MeshStandardMaterial({ map, normalMap: normalMap || null, roughness: 1, metalness: 0 });
  if (normalMap) m.normalScale.set(1, 1);
  m.onBeforeCompile = sh => {
    sh.uniforms.uRim = { value: new THREE.Color(0xff9a50) };
    sh.fragmentShader = 'uniform vec3 uRim;\n' + sh.fragmentShader
      .replace('#include <map_fragment>', '#ifdef USE_MAP\n diffuseColor *= texture2D( map, vMapUv, -0.5 );\n#endif\n diffuseColor.a = opacity; // texture alpha is not coverage')
      .replace('#include <opaque_fragment>',
      `{ float fr = pow(1.0 - clamp(dot(normalize(normal), normalize(vViewPosition)), 0.0, 1.0), 2.5);
         outgoingLight += uRim * fr * 0.05 * (0.4 + 0.6 * diffuseColor.rgb); }
       #include <opaque_fragment>`);
  };
  return m;
}

// ---------- hero ----------
const root = new THREE.Group(); scene.add(root);
let model, mixer, acts = {}, bones = {}, mats = [], armSign = { L: 1, R: 1 }, charScale = 1;
function b64ToBuf(b64) { const s = atob(b64), u = new Uint8Array(s.length); for (let i = 0; i < s.length; i++) u[i] = s.charCodeAt(i); return u.buffer; }
const ready = new Promise((res, rej) => new GLTFLoader().parse(b64ToBuf(window.__HERO_GLB), '', g => {
  model = g.scene;
  model.traverse(o => {
    o.layers.set(L_CHAR);
    if (o.isBone) bones[o.name] = o;
    if (o.isMesh) { o.castShadow = true; o.frustumCulled = false; o.material = addHatClip(clayMaterial(o.material.map, o.material.normalMap)); mats.push(o.material); }
  });
  root.add(model);
  mixer = new THREE.AnimationMixer(model);
  for (const c of g.animations) { const a = mixer.clipAction(c); a.play(); acts[c.name] = a; }
  acts.walk.setEffectiveWeight(0); acts.idle.setEffectiveWeight(1);
  armSign.L = probeArm('LeftArm', 'LeftHand'); armSign.R = probeArm('RightArm', 'RightHand');
  res();
}, rej)).then(setupEquipment);

// ---------- equipment (art-direction 0-I): props on bone sockets, toggled from the HUD ----------
let eqLib = {}, eqPivots = {}, heroH = 1;
async function setupEquipment() {
  root.updateMatrixWorld(true);
  heroH = new THREE.Box3().setFromObject(model, true).getSize(new THREE.Vector3()).y;
  eqLib = await loadEquipment(window.__EQUIP || [], window.__EQUIP_GLB || {}, (map, nrm) => { const m = clayMaterial(map, nrm); mats.push(m); return m; });
  eqPivots = attachEquipment(root, bones, eqLib, heroH, L_CHAR, (map, nrm) => { const m = clayMaterial(map, nrm); mats.push(m); return m; });
  const bar = document.getElementById('equip');
  for (const id in eqLib) {
    const b = document.createElement('button'); b.textContent = eqLib[id].item.label; b.className = 'on'; b.id = 'eq_' + id;
    b.onclick = () => setEquip(id, !eqPivots[id].visible); bar && bar.appendChild(b);
  }
}
function setEquip(id, on) { if (!eqPivots[id]) return; eqPivots[id].visible = on; const b = document.getElementById('eq_' + id); if (b) b.classList.toggle('on', on); }

const _q = new THREE.Quaternion(), _q2 = new THREE.Quaternion(), _v = new THREE.Vector3();
function rotateBoneWorld(bone, axisWorld, ang) {
  bone.parent.getWorldQuaternion(_q2); _q.setFromAxisAngle(axisWorld, ang);
  bone.quaternion.premultiply(_q2.clone().invert().multiply(_q).multiply(_q2));
}
const fwdAxis = () => new THREE.Vector3(0, 0, 1).applyQuaternion(root.getWorldQuaternion(new THREE.Quaternion()));
function probeArm(arm, hand) {
  const a = bones[arm], h = bones[hand]; if (!a || !h) return 1;
  root.updateMatrixWorld(true); const y0 = h.getWorldPosition(_v).y; const q0 = a.quaternion.clone();
  rotateBoneWorld(a, fwdAxis(), 0.6); root.updateMatrixWorld(true); const y1 = h.getWorldPosition(_v).y;
  a.quaternion.copy(q0); return y1 > y0 ? 1 : -1;
}
function spreadArms(amount) {
  if (amount <= 0.001) return;
  root.updateMatrixWorld(true); const ax = fwdAxis();
  if (bones.LeftArm) rotateBoneWorld(bones.LeftArm, ax, armSign.L * amount);
  if (bones.RightArm) rotateBoneWorld(bones.RightArm, ax, armSign.R * amount);
}
// world units per plate pixel (vertical) at a world point
function unitsPerPx(p) { const a = projectPx(p)[1], b = projectPx(p.clone().add(new THREE.Vector3(0, 1, 0)))[1]; return 1 / Math.abs(a - b); }
function calibrateScale() {
  const base = worldAt(SC.path.charPxAt, new THREE.Vector3());
  charScale = CHAR_PX * unitsPerPx(base) / 1.45; root.scale.setScalar(charScale);
  const e = 1.6 * charScale; Object.assign(sun.shadow.camera, { left: -e, right: e, top: e, bottom: -e, near: 0.1, far: 40 * charScale }); sun.shadow.camera.updateProjectionMatrix();
  catcher.scale.setScalar(charScale);
}

// ---------- composite (plate + shadow + hero + front railing + grain) ----------
const plateTex = new THREE.Texture(plateImg); plateTex.colorSpace = THREE.SRGBColorSpace; plateTex.minFilter = THREE.LinearFilter; plateTex.generateMipmaps = false;
const frontImg = document.getElementById('front');
const fgTex = new THREE.Texture(frontImg); fgTex.colorSpace = THREE.SRGBColorSpace; fgTex.minFilter = THREE.LinearFilter; fgTex.generateMipmaps = false;
const U = {
  tPlate: { value: plateTex }, tFg: { value: fgTex }, tChar: { value: rtChar.texture }, tShadow: { value: rtShadow.texture },
  uRes: { value: new THREE.Vector2(W, H) },
  uPath: { value: PATH.map(p => new THREE.Vector2(p[0], p[1])) }, uDeck: { value: new THREE.Vector2(DECK_UP, DECK_DOWN) },
  uPress: { value: new THREE.Vector4(0, 0, SC.deck.pressSigma, 0) },   // x, y, sigma(px), depth(px)
  uCharOverFg: { value: 0 },
  // look-dev: tone match of the hero to the plate (sRGB space)
  uWarm: { value: v3(SC.grade.warm) }, uLift: { value: v3(SC.grade.lift) },
  uSat: { value: SC.grade.sat }, uGain: { value: SC.grade.gain }, uSoft: { value: 0.0 }, uShadowTint: { value: v3(SC.shadow.tint) },
  uGrain: { value: SC.grade.grain }, uPxScale: { value: buf.x / W }, uLayers: { value: 1 }, uDbg: { value: 0 },
};
const compMat = new THREE.ShaderMaterial({
  uniforms: U, depthTest: false, depthWrite: false, toneMapped: false,
  vertexShader: 'varying vec2 vUv; void main(){ vUv = uv; gl_Position = vec4(position.xy, 0.0, 1.0); }',
  fragmentShader: /* glsl */`
    uniform sampler2D tPlate, tFg, tChar, tShadow; uniform vec2 uRes; uniform vec2 uPath[${PATH.length}]; uniform vec2 uDeck;
    uniform vec4 uPress; uniform float uPxScale; uniform float uDbg, uCharOverFg, uSat, uGain, uSoft, uGrain, uLayers; uniform vec3 uWarm, uLift, uShadowTint;
    varying vec2 vUv;
    float deckY(float x){ float y = uPath[0].y;
      for (int i = 0; i < ${PATH.length - 1}; i++) { vec2 a = uPath[i], b = uPath[i + 1]; if (x >= a.x && x <= b.x) y = mix(a.y, b.y, (x - a.x) / (b.x - a.x)); }
      if (x > uPath[${PATH.length - 1}].x) y = uPath[${PATH.length - 1}].y; return y; }
    float hash(vec2 p){ p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
    vec3 toS(vec3 c){ return pow(max(c, 0.0), vec3(1.0 / 2.2)); } vec3 toL(vec3 c){ return pow(max(c, 0.0), vec3(2.2)); }
    void main(){
      vec2 px = vec2(vUv.x * uRes.x, (1.0 - vUv.y) * uRes.y);
      // planks press down around the hero's feet
      float dy = deckY(px.x);
      float band = smoothstep(dy - uDeck.x - 12.0, dy - uDeck.x + 4.0, px.y) * (1.0 - smoothstep(dy + uDeck.y - 4.0, dy + uDeck.y + 12.0, px.y));
      float g = exp(-pow((px.x - uPress.x) / uPress.z, 2.0));
      vec2 uvW = vUv + vec2(0.0, uPress.w * g * band / uRes.y);
      vec3 plate = mix(texture2D(tPlate, uvW).rgb, vec3(0.0, 0.5, 0.0), uDbg);
      vec2 o = 1.0 / uRes;
      vec4 front = texture2D(tFg, uvW);   // front.png: plate pixels in front of the hero, soft alpha
      float fgA = front.a * uLayers;
      float sh = texture2D(tShadow, vUv).a;
      vec3 col = plate * mix(vec3(1.0), uShadowTint, sh);
      // hero: slightly softened edge to match the plate's focus, then tone-matched
      vec2 s = o * uSoft;
      vec2 q = 0.25 / (uRes * uPxScale);
      vec4 c = 0.25 * (texture2D(tChar, vUv + vec2(q.x, q.y)) + texture2D(tChar, vUv + vec2(-q.x, q.y)) + texture2D(tChar, vUv + vec2(q.x, -q.y)) + texture2D(tChar, vUv - q));
      vec3 hero = vec3(0.0);
      if (c.a > 0.001) {
        vec3 h = toS(c.rgb / c.a) * uGain * uWarm;
        float l = dot(h, vec3(0.299, 0.587, 0.114)); h = mix(vec3(l), h, uSat);
        h = uLift + h * (1.0 - uLift);
        hero = toL(h);
      }
      if (uCharOverFg > 0.5) { col = mix(col, front.rgb, fgA); col = mix(col, hero, c.a); }
      else { col = mix(col, hero, c.a); col = mix(col, front.rgb, fgA); }
      gl_FragColor = vec4(col, 1.0);
      #include <colorspace_fragment>
      gl_FragColor.rgb += (hash(floor(px) + 0.5) - 0.5) * uGrain * (1.0 - 0.7 * c.a);
    }`,
});
const compScene = new THREE.Scene(); const compCam = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1);
const quad = new THREE.Mesh(new THREE.PlaneGeometry(2, 2), compMat); quad.frustumCulled = false; compScene.add(quad);

// ---------- game (same rules as v1) ----------
const msg = document.getElementById('msg');
let s, vis = { t: 0.02, yaw: 0, walkW: 0, spread: 0, cheerArm: 0 };
function say(t) { msg.textContent = t; msg.style.display = 'block'; s && (s.msgT = 2.2); }
function reset() { s = { t: 0.02, tilt: 0, vel: 0, wind: 0, windT: 0, step: 0, state: 'play', time: 30, fall: 0, msgT: 0, winT: 0 }; vis.t = s.t; say('바람 부는 출렁다리! Z·C로 균형, X로 한 걸음'); }
const gags = ['앞사람이 다리 한가운데서 셀카 찍는 중…', '"회사보다 여기가 덜 흔들리네"', '다람쥐가 난간을 흔들고 도망갔다', '"부장님 전화… 아니다, 안 받는다"'];
const keys = {};
function press(k) {
  if (!s || s.state !== 'play') return;
  if (k === 'z') s.vel -= 0.9; if (k === 'c') s.vel += 0.9;
  if (k === 'x') { if (Math.abs(s.tilt) < 0.35) { s.t += 0.028; s.step = 0.45; if (Math.random() < 0.18) say(gags[Math.floor(Math.random() * gags.length)]); } else { s.vel += Math.sign(s.tilt || 1) * 0.6; say('기울어진 채로 걸으면 더 흔들려요!'); } }
  const el = document.getElementById('k' + k); el.classList.add('on'); setTimeout(() => el.classList.remove('on'), 110);
}
// campaign hooks (kr-slice): window.__camp = { active(), onFall(), onWin(points) } — absent in the standalone page
const CAMP = () => window.__camp && window.__camp.bridge;
const bridgeActive = () => !window.__camp || window.__camp.scene === 'bridge';
addEventListener('keydown', e => { if (!bridgeActive()) return; const k = e.key.toLowerCase(); if (k.length === 1 && 'zxc'.includes(k) && !keys[k]) { keys[k] = 1; press(k); } });
addEventListener('keyup', e => { keys[e.key.toLowerCase()] = 0; });
for (const k of 'zxc') document.getElementById('k' + k).addEventListener('pointerdown', e => { e.preventDefault(); press(k); });
document.getElementById('again').onclick = reset;

function update(dt) {
  if (s.msgT > 0) { s.msgT -= dt; if (s.msgT <= 0 && s.state === 'play') msg.style.display = 'none'; }
  if (s.state === 'play') {
    s.time -= dt; if (s.time <= 0) { s.state = 'fall'; s.fall = 0; say('시간 초과! 다리 앞에서 다시 출발'); CAMP() && CAMP().onFall(); }
    s.windT -= dt; if (s.windT <= 0) { s.wind = (Math.random() * 2 - 1) * (0.35 + s.t * 0.55); s.windT = 1 + Math.random() * 1.6; }
    s.vel += (s.wind + s.tilt * 0.9) * dt; s.vel *= Math.pow(0.35, dt); s.tilt += s.vel * dt;
    s.step = Math.max(0, s.step - dt);
    if (Math.abs(s.tilt) > 1) { s.state = 'fall'; s.fall = 0; say('으악! 출발점으로 데굴데굴…'); CAMP() && CAMP().onFall(); }
    if (s.t >= 0.98) { s.state = 'win'; s.winT = 0; say('건넜다! 포인트 +' + (120 + Math.ceil(Math.max(0, s.time)) * 4)); CAMP() && CAMP().onWin(120 + Math.ceil(Math.max(0, s.time)) * 4); }
  } else if (s.state === 'fall') { s.fall += dt; if (s.fall > 1.4) { const keep = s.time > 0 ? s.time : 30; reset(); s.time = keep > 0 ? keep : 30; } }
  else if (s.state === 'win') s.winT += dt;
  document.getElementById('time').textContent = '00:' + String(Math.max(0, Math.ceil(s.time))).padStart(2, '0');
  document.getElementById('needle').style.left = (50 + Math.max(-1, Math.min(1, s.tilt)) * 50) + '%';
}

const pA = new THREE.Vector3(), pB = new THREE.Vector3(), camDir = new THREE.Vector3();
function lerpAngle(a, b, k) { let d = ((b - a + Math.PI) % (Math.PI * 2) + Math.PI * 2) % (Math.PI * 2) - Math.PI; return a + d * k; }
function render3d(T, dt) {
  if (!model || !s) return;
  const moving = Math.abs(s.t - vis.t) > 0.0008 || s.step > 0;
  vis.t += (s.t - vis.t) * Math.min(1, dt * 5);
  worldAt(vis.t, pA); worldAt(Math.min(1, vis.t + 0.01), pB);
  const dir = pB.clone().sub(pA).setY(0).normalize();
  const pathYaw = Math.atan2(dir.x, dir.z);
  camDir.copy(camera.position).sub(pA).setY(0).normalize();
  const camYaw = Math.atan2(camDir.x, camDir.z);
  let targetYaw = moving ? lerpAngle(pathYaw, camYaw, 0.55) : lerpAngle(pathYaw, camYaw, 0.7);
  if (s.state === 'win') targetYaw = lerpAngle(pathYaw, camYaw, 0.8);
  vis.yaw = lerpAngle(vis.yaw, targetYaw, Math.min(1, dt * 8));

  // planks give under the feet: deeper mid-span, extra on each step, slow sway
  const mid = Math.sin(Math.PI * Math.max(0, Math.min(1, (vis.t - 0.08) / 0.84)));
  let press = mid * (1.6 + 0.6 * Math.sin(T * 3)) + (moving ? mid * 1.4 * Math.abs(Math.sin(T * 9)) : 0);
  if (s.state === 'fall') press *= Math.max(0, 1 - s.fall * 3);
  press = Math.max(0, Math.min(SC.deck.pressMax, press));
  const upp = unitsPerPx(pA);
  root.position.copy(pA); root.position.y -= press * upp;

  vis.walkW += ((moving && s.state === 'play' ? 1 : 0) - vis.walkW) * Math.min(1, dt * 8);
  acts.walk.setEffectiveWeight(vis.walkW); acts.idle.setEffectiveWeight(1 - vis.walkW);
  acts.walk.timeScale = 1.15;
  mixer.update(dt);

  let rollAng = -s.tilt * 0.5, dy = 0, spread = Math.min(1, Math.abs(s.tilt) / 0.8) * 1.1, lift = 0, alpha = 1;
  if (s.state === 'fall') {
    const f = s.fall; rollAng = -(s.tilt * 0.5 + Math.sign(s.tilt || 1) * f * 3.4);
    dy = -f * f * 3.2 * charScale; alpha = Math.max(0, 1 - f / 1.3); spread = 1.4;
    const camRight = new THREE.Vector3(1, 0, 0).applyQuaternion(camera.quaternion).setY(0).normalize();
    root.position.addScaledVector(camRight, Math.sign(s.tilt || 1) * f * 0.9 * charScale).addScaledVector(camDir, f * 0.8 * charScale);
  }
  if (s.state === 'win') { const w = s.winT; lift = Math.abs(Math.sin(w * 6)) * 0.35 * charScale * Math.exp(-w * 0.15); rollAng = 0; spread = 0; }
  vis.cheerArm += ((s.state === 'win' ? 1 : 0) - vis.cheerArm) * Math.min(1, dt * 6);
  vis.spread += (spread - vis.spread) * Math.min(1, dt * 10);
  const fwdW = new THREE.Vector3(Math.sin(vis.yaw), 0, Math.cos(vis.yaw));
  root.quaternion.setFromAxisAngle(fwdW, rollAng).multiply(new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(0, 1, 0), vis.yaw));
  root.position.y += dy + lift;
  spreadArms(vis.spread + vis.cheerArm * 2.2);
  // lift the chin a little so the face reads from the high camera (the clay hair fringe otherwise hides the eyes)
  const hb = bones.Head || bones.head; if (hb) { root.updateMatrixWorld(true); rotateBoneWorld(hb, new THREE.Vector3(1, 0, 0).applyQuaternion(root.quaternion), HEAD_LIFT); }
  updateHatClip(eqPivots, eqLib, heroH);
  for (const m of mats) { const tr = alpha < 1; if (m.transparent !== tr) { m.transparent = tr; m.depthWrite = !tr; m.needsUpdate = true; } m.opacity = alpha; }

  // ground contact: on the plank surface under the feet, stretched toward the sun's shadow side
  const ground = pA.clone(); ground.y -= press * upp;
  catcher.position.copy(ground).y += 0.002 * charScale;
  const lifted = Math.min(0.6, lift / charScale * 0.8);
  blob.position.copy(ground).y += 0.004 * charScale;
  const toShadow = new THREE.Vector3(-SUN_OFF.x, 0, -SUN_OFF.z).normalize();
  blob.position.addScaledVector(toShadow, 0.16 * charScale);
  blob.scale.set(0.95 * charScale * (1 - lifted), 1.15 * charScale * (1 - lifted), 1);
  cast.position.copy(ground).addScaledVector(toShadow, 0.6 * charScale); cast.position.y += 0.003 * charScale;
  cast.scale.set(1.9 * charScale * (1 - lifted), 1.1 * charScale * (1 - lifted), 1); cast.rotation.z = blob.rotation.z;
  blob.rotation.z = -Math.atan2(toShadow.z, toShadow.x) * 0.3;
  const fade = s.state === 'fall' ? Math.max(0, 1 - s.fall * 2) : 1;
  blobMat.opacity = SC.shadow.blob * fade; castMat.opacity = SC.shadow.cast * fade * (1 - lifted); shadowMat.opacity = 0.6 * fade;
  sun.position.copy(pA).addScaledVector(SUN_OFF, charScale); sun.target.position.copy(pA);
  fill.position.copy(pA).addScaledVector(FILL_OFF, charScale); fill.target.position.copy(pA);
  bounce.position.copy(pA).addScaledVector(BOUNCE_OFF, charScale); bounce.target.position.copy(pA);
  rim.position.copy(pA).addScaledVector(RIM_OFF, charScale); rim.target.position.copy(pA);

  const [fx, fy] = projectPx(pA);
  U.uPress.value.set(fx, fy, SC.deck.pressSigma, press);
  U.uCharOverFg.value = s.state === 'fall' && s.fall > 0.15 ? 1 : 0;
}

function renderAll() {
  renderer.setClearColor(0x000000, 0);
  camera.layers.set(L_SHADOW); renderer.setRenderTarget(rtShadow); renderer.clear(); renderer.render(scene, camera);
  camera.layers.set(L_CHAR); renderer.setRenderTarget(rtChar); renderer.clear(); renderer.render(scene, camera);
  renderer.setRenderTarget(null); renderer.render(compScene, compCam);
}

let last = performance.now();
function loop(now) {
  if (!bridgeActive()) { last = now; requestAnimationFrame(loop); return; }
  const dt = Math.min(0.05, (now - last) / 1000); last = now;
  if (s) update(dt);
  render3d(now / 1000, dt);
  renderAll();
  window.__frames = (window.__frames || 0) + 1;
  requestAnimationFrame(loop);
}
const imgReady = im => im.complete && im.naturalWidth ? Promise.resolve() : new Promise(r => im.addEventListener('load', r, { once: true }));
const plateReady = Promise.all([imgReady(plateImg), imgReady(frontImg)]);
Promise.all([ready, plateReady]).then(() => { plateTex.needsUpdate = true; fgTex.needsUpdate = true; calibrateScale(); reset(); window.__ready = true; requestAnimationFrame(loop); })
  .catch(e => { console.error(e); msg.textContent = '모델 로딩 실패'; });

// test hooks for automated screenshots (no gameplay effect unless called)
window.__bridgeReset = reset;
window.__game = { get s() { return s; }, press, set(o) { Object.assign(s, o); if ('t' in o) vis.t = o.t; }, feet() { return projectPx(root.position); } };
window.__look = U; window.__equip = setEquip; window.__head = v => { HEAD_LIFT = v; }; window.__mats = mats; window.__bones = () => Object.keys(bones); window.__dbg = { renderer, rtChar, rtShadow }; window.__lights = { hemi, sun, fill, bounce, rim, shadowMat, blobMat, sunOff: SUN_OFF, fillOff: FILL_OFF };
