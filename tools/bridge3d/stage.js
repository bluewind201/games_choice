// Shared 2.5D stage for fixed-camera scenes (art-direction 0-H):
// Flow plate + clay 3D actors + front occluder, composited in one pass with the plate's light and tone.
// Scene data comes from scene.json (window.__SCENE); actors are GLBs (hero/NPC) with optional bone-socket equipment.
import * as THREE from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';
import { loadEquipment, attachEquipment, addHatClip, updateHatClip } from './equip.js';

export function createStage(SC, canvas, plateImg, frontImg) {
  const [W, H] = SC.size;
  const col3 = c => new THREE.Color(c), v3 = a => new THREE.Vector3(...a);
  const renderer = new THREE.WebGLRenderer({ canvas, alpha: false, antialias: false });
  renderer.setPixelRatio(Math.min(2, window.devicePixelRatio || 1));
  renderer.setSize(W, H, false);
  renderer.outputColorSpace = THREE.SRGBColorSpace;
  const buf = renderer.getDrawingBufferSize(new THREE.Vector2());
  // actors are supersampled 2x and box-filtered in the composite (texture atlas islands bleed when mip-mapped small)
  const SS = Math.min(2, 4096 / buf.x);
  const mkRT = (ss = 1) => new THREE.WebGLRenderTarget(Math.round(buf.x * ss), Math.round(buf.y * ss), { samples: 4, type: THREE.HalfFloatType });
  const rtChar = mkRT(SS), rtShadow = mkRT();
  const L_CHAR = 1, L_SHADOW = 2;
  const scene = new THREE.Scene();
  const camera = new THREE.PerspectiveCamera(SC.camera.fov, W / H, 0.5, 200);
  { const D = SC.camera.dist, a = THREE.MathUtils.degToRad(SC.camera.pitchDeg); camera.position.set(0, D * Math.sin(a), D * Math.cos(a)); camera.lookAt(0, 0, 0); camera.updateMatrixWorld(); }
  const L = SC.light, lights = {};
  lights.hemi = new THREE.HemisphereLight(col3(L.hemi.sky), col3(L.hemi.ground), L.hemi.intensity);
  for (const k of ['sun', 'fill', 'bounce', 'rim']) lights[k] = new THREE.DirectionalLight(col3(L[k].color), L[k].intensity);
  for (const l of Object.values(lights)) { l.layers.enableAll(); scene.add(l); if (l.target) scene.add(l.target); }
  const offs = { sun: v3(L.sun.offset), fill: v3(L.fill.offset), bounce: v3(L.bounce.offset), rim: v3(L.rim.offset) };

  // plate px -> floor point (y = 0)
  const ray = new THREE.Raycaster(), ndc = new THREE.Vector2(), floor = new THREE.Plane(new THREE.Vector3(0, 1, 0), 0);
  const floorAt = (px, py, out = new THREE.Vector3()) => { ndc.set(px / W * 2 - 1, -(py / H * 2 - 1)); ray.setFromCamera(ndc, camera); return ray.ray.intersectPlane(floor, out) || out.set(0, 0, 0); };
  const projectPx = v => { const p = v.clone().project(camera); return [(p.x + 1) / 2 * W, (1 - p.y) / 2 * H]; };
  const unitsPerPx = p => 1 / Math.abs(projectPx(p)[1] - projectPx(p.clone().add(new THREE.Vector3(0, 1, 0)))[1]);
  const worldH = SC.ground.charPx * unitsPerPx(floorAt(...SC.ground.refPx));   // world height of a standard actor

  // soft contact + cast shadow per actor
  const blobTex = (() => { const c = document.createElement('canvas'); c.width = c.height = 64; const g = c.getContext('2d');
    const gr = g.createRadialGradient(32, 32, 1, 32, 32, 32); gr.addColorStop(0, 'rgba(255,255,255,1)'); gr.addColorStop(0.4, 'rgba(255,255,255,.6)'); gr.addColorStop(1, 'rgba(255,255,255,0)');
    g.fillStyle = gr; g.fillRect(0, 0, 64, 64); return new THREE.CanvasTexture(c); })();
  const blobMat = new THREE.MeshBasicMaterial({ map: blobTex, transparent: true, depthWrite: false, depthTest: false, color: col3(SC.shadow.color) });
  const plane = new THREE.PlaneGeometry(1, 1);

  function clayMaterial(map, normalMap) {
    if (map) { map.anisotropy = renderer.capabilities.getMaxAnisotropy(); map.needsUpdate = true; }
    const m = new THREE.MeshStandardMaterial({ map, normalMap: normalMap || null, roughness: 1, metalness: 0 });
    m.onBeforeCompile = sh => {
      sh.fragmentShader = sh.fragmentShader.replace('#include <map_fragment>', '#ifdef USE_MAP\n diffuseColor *= texture2D( map, vMapUv, -0.5 );\n#endif\n diffuseColor.a = opacity;');
    };
    return m;
  }

  const b64ToBuf = b64 => { const s = atob(b64), u = new Uint8Array(s.length); for (let i = 0; i < s.length; i++) u[i] = s.charCodeAt(i); return u.buffer; };
  const _q = new THREE.Quaternion(), _q2 = new THREE.Quaternion(), _v = new THREE.Vector3();
  function rotateBoneWorld(bone, axisWorld, ang) {
    bone.parent.getWorldQuaternion(_q2); _q.setFromAxisAngle(axisWorld, ang);
    bone.quaternion.premultiply(_q2.clone().invert().multiply(_q).multiply(_q2));
  }

  const actors = [];
  async function addActor({ b64, spot, equip = [], equipOn = {} }) {
    const g = await new Promise((res, rej) => new GLTFLoader().parse(b64ToBuf(b64), '', res, rej));
    const root = new THREE.Group(), model = g.scene, bones = {}, mats = [];
    root.add(model); scene.add(root);
    model.traverse(o => { o.layers.set(L_CHAR); if (o.isBone) bones[o.name] = o;
      if (o.isMesh) { o.frustumCulled = false; o.material = addHatClip(clayMaterial(o.material.map, o.material.normalMap)); mats.push(o.material); } });
    root.updateMatrixWorld(true);
    const heroH = new THREE.Box3().setFromObject(model, true).getSize(new THREE.Vector3()).y;
    const lib = await loadEquipment(window.__EQUIP || [], window.__EQUIP_GLB || {}, (m, n) => { const x = clayMaterial(m, n); mats.push(x); return x; });
    const want = {}; for (const id of equip) if (lib[id]) want[id] = lib[id];
    const pivots = attachEquipment(root, bones, want, heroH, L_CHAR, (m, n) => { const x = clayMaterial(m, n); mats.push(x); return x; });
    for (const id in pivots) pivots[id].visible = equipOn[id] !== false;
    const mixer = new THREE.AnimationMixer(model), acts = {};
    for (const c of g.animations) { const a = mixer.clipAction(c); a.play(); a.setEffectiveWeight(0); acts[c.name] = a; }
    if (acts.idle) acts.idle.setEffectiveWeight(1);
    const scale = worldH * (spot.heightScale || 1) / heroH;
    root.scale.setScalar(scale);
    const feet = floorAt(...spot.px);
    root.position.copy(feet);
    const blob = new THREE.Mesh(plane, blobMat.clone()); blob.rotation.x = -Math.PI / 2; blob.layers.set(L_SHADOW); scene.add(blob);
    const cast = new THREE.Mesh(plane, blobMat.clone()); cast.rotation.x = -Math.PI / 2; cast.layers.set(L_SHADOW); scene.add(cast);
    const actor = { root, model, bones, mats, mixer, acts, pivots, lib: want, heroH, scale, feet, spot, blob, cast, yaw: THREE.MathUtils.degToRad(spot.yawDeg || 0), lift: 0,
      post: [] };   // post: functions(actor, dt) that add bone rotations after the clip pose
    root.quaternion.setFromAxisAngle(new THREE.Vector3(0, 1, 0), actor.yaw);
    actors.push(actor);
    return actor;
  }

  // composite
  const plateTex = new THREE.Texture(plateImg); plateTex.colorSpace = THREE.SRGBColorSpace; plateTex.minFilter = THREE.LinearFilter; plateTex.generateMipmaps = false;
  const fgTex = new THREE.Texture(frontImg); fgTex.colorSpace = THREE.SRGBColorSpace; fgTex.minFilter = THREE.LinearFilter; fgTex.generateMipmaps = false;
  const U = {
    tPlate: { value: plateTex }, tFg: { value: fgTex }, tChar: { value: rtChar.texture }, tShadow: { value: rtShadow.texture },
    uRes: { value: new THREE.Vector2(W, H) }, uPxScale: { value: buf.x / W },
    uWarm: { value: v3(SC.grade.warm) }, uLift: { value: v3(SC.grade.lift) }, uSat: { value: SC.grade.sat }, uGain: { value: SC.grade.gain },
    uShadowTint: { value: v3(SC.shadow.tint) }, uGrain: { value: SC.grade.grain }, uCharOverFg: { value: 0 },
  };
  const compMat = new THREE.ShaderMaterial({
    uniforms: U, depthTest: false, depthWrite: false, toneMapped: false,
    vertexShader: 'varying vec2 vUv; void main(){ vUv = uv; gl_Position = vec4(position.xy, 0.0, 1.0); }',
    fragmentShader: /* glsl */`
      uniform sampler2D tPlate, tFg, tChar, tShadow; uniform vec2 uRes; uniform float uPxScale, uSat, uGain, uGrain, uCharOverFg; uniform vec3 uWarm, uLift, uShadowTint;
      varying vec2 vUv;
      float hash(vec2 p){ p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
      vec3 toS(vec3 c){ return pow(max(c, 0.0), vec3(1.0 / 2.2)); } vec3 toL(vec3 c){ return pow(max(c, 0.0), vec3(2.2)); }
      void main(){
        vec2 px = vec2(vUv.x * uRes.x, (1.0 - vUv.y) * uRes.y);
        vec3 plate = texture2D(tPlate, vUv).rgb;
        vec4 front = texture2D(tFg, vUv);
        float sh = texture2D(tShadow, vUv).a;
        vec3 col = plate * mix(vec3(1.0), uShadowTint, sh);
        vec2 q = 0.25 / (uRes * uPxScale);
        vec4 c = 0.25 * (texture2D(tChar, vUv + vec2(q.x, q.y)) + texture2D(tChar, vUv + vec2(-q.x, q.y)) + texture2D(tChar, vUv + vec2(q.x, -q.y)) + texture2D(tChar, vUv - q));
        vec3 hero = vec3(0.0);
        if (c.a > 0.001) { vec3 h = toS(c.rgb / c.a) * uGain * uWarm; float l = dot(h, vec3(0.299, 0.587, 0.114)); h = mix(vec3(l), h, uSat); h = uLift + h * (1.0 - uLift); hero = toL(h); }
        if (uCharOverFg > 0.5) { col = mix(col, front.rgb, front.a); col = mix(col, hero, c.a); }
        else { col = mix(col, hero, c.a); col = mix(col, front.rgb, front.a); }
        gl_FragColor = vec4(col, 1.0);
        #include <colorspace_fragment>
        gl_FragColor.rgb += (hash(floor(px) + 0.5) - 0.5) * uGrain * (1.0 - c.a);
      }`,
  });
  const compScene = new THREE.Scene(), compCam = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1);
  const quad = new THREE.Mesh(new THREE.PlaneGeometry(2, 2), compMat); quad.frustumCulled = false; compScene.add(quad);

  const up = new THREE.Vector3(0, 1, 0);
  const sunDir = new THREE.Vector3(-offs.sun.x, 0, -offs.sun.z).normalize();
  function update(dt) {
    for (const a of actors) {
      a.mixer.update(dt);
      a.root.position.copy(a.feet); a.root.position.y += a.lift * a.scale * a.heroH;
      a.root.quaternion.setFromAxisAngle(up, a.yaw);
      a.root.updateMatrixWorld(true);
      for (const f of a.post) f(a, dt);
      updateHatClip(a.pivots, a.lib, a.heroH);
      // shadows on the floor, stretched away from the sun
      const s = a.scale * a.heroH, lifted = Math.min(0.6, a.lift * 1.6);
      a.blob.position.copy(a.feet).addScaledVector(sunDir, 0.08 * s); a.blob.position.y = 0.003;
      a.blob.scale.set(0.62 * s * (1 - lifted), 0.42 * s * (1 - lifted), 1); a.blob.material.opacity = SC.shadow.blob;
      a.cast.position.copy(a.feet).addScaledVector(sunDir, 0.42 * s); a.cast.position.y = 0.002;
      a.cast.scale.set(0.55 * s * (1 - lifted), 1.1 * s * (1 - lifted), 1); a.cast.rotation.z = -Math.atan2(sunDir.x, sunDir.z);
      a.cast.material.opacity = SC.shadow.cast * (1 - lifted);
    }
    // lights follow the middle of the actors
    const c = new THREE.Vector3(); for (const a of actors) c.add(a.feet); if (actors.length) c.divideScalar(actors.length);
    for (const k in offs) { lights[k].position.copy(c).addScaledVector(offs[k], worldH); lights[k].target.position.copy(c); }
  }
  function render() {
    renderer.setClearColor(0x000000, 0);
    camera.layers.set(L_SHADOW); renderer.setRenderTarget(rtShadow); renderer.clear(); renderer.render(scene, camera);
    camera.layers.set(L_CHAR); renderer.setRenderTarget(rtChar); renderer.clear(); renderer.render(scene, camera);
    renderer.setRenderTarget(null); renderer.render(compScene, compCam);
  }
  const imgReady = im => im.complete && im.naturalWidth ? Promise.resolve() : new Promise(r => im.addEventListener('load', r, { once: true }));
  const ready = Promise.all([imgReady(plateImg), imgReady(frontImg)]).then(() => { plateTex.needsUpdate = true; fgTex.needsUpdate = true; });
  return { THREE, W, H, scene, camera, renderer, actors, addActor, update, render, ready, projectPx, floorAt, rotateBoneWorld, U, lights };
}

// ---------- simple additive gestures on top of the clip pose ----------
// Sign of each rotation is probed once on the rest pose, so it works for any Meshy rig with the same bone names.
export function makeGestures(stage, actor, nowFn = () => performance.now() / 1000) {
  const { THREE, rotateBoneWorld } = stage, B = actor.bones;
  const _v = new THREE.Vector3();
  const axes = () => { const q = actor.root.getWorldQuaternion(new THREE.Quaternion());
    return { fwd: new THREE.Vector3(0, 0, 1).applyQuaternion(q), right: new THREE.Vector3(1, 0, 0).applyQuaternion(q), up: new THREE.Vector3(0, 1, 0) }; };
  function probe(bone, tip, axisName, testFn) {
    if (!B[bone] || !B[tip]) return 1;
    actor.root.updateMatrixWorld(true); const a = axes()[axisName], q0 = B[bone].quaternion.clone();
    const p0 = B[tip].getWorldPosition(new THREE.Vector3()); rotateBoneWorld(B[bone], a, 0.5); actor.root.updateMatrixWorld(true);
    const p1 = B[tip].getWorldPosition(new THREE.Vector3()); B[bone].quaternion.copy(q0); actor.root.updateMatrixWorld(true);
    return testFn(p1.clone().sub(p0)) ? 1 : -1;
  }
  const ax0 = axes();
  // raise arm sideways (about forward axis): hand goes up
  const sideL = probe('LeftArm', 'LeftHand', 'fwd', d => d.y > 0), sideR = probe('RightArm', 'RightHand', 'fwd', d => d.y > 0);
  // swing arm forward (about right axis): hand goes forward
  const fwdL = probe('LeftArm', 'LeftHand', 'right', d => d.dot(ax0.fwd) > 0), fwdR = probe('RightArm', 'RightHand', 'right', d => d.dot(ax0.fwd) > 0);
  const elbL = probe('LeftForeArm', 'LeftHand', 'right', d => d.dot(ax0.fwd) > 0), elbR = probe('RightForeArm', 'RightHand', 'right', d => d.dot(ax0.fwd) > 0);
  // swing arm across the chest (about up axis): left hand moves toward -right (inward)
  // swing arm inward (about up axis), probed with the arm already raised forward: the two hands must approach each other
  function probeIn(side) {
    const arm = B[side + 'Arm'], fa = B[side + 'ForeArm'], other = B[(side === 'Left' ? 'Right' : 'Left') + 'Hand'], hand = B[side + 'Hand'];
    if (!arm || !other) return 1;
    const qa = arm.quaternion.clone(), qf = fa ? fa.quaternion.clone() : null;
    const a = axes(); rotateBoneWorld(arm, a.right, (side === 'Left' ? fwdL : fwdR) * 1.15); actor.root.updateMatrixWorld(true);
    const d0 = hand.getWorldPosition(new THREE.Vector3()).distanceTo(other.getWorldPosition(new THREE.Vector3()));
    rotateBoneWorld(arm, a.up, 0.4); actor.root.updateMatrixWorld(true);
    const d1 = hand.getWorldPosition(new THREE.Vector3()).distanceTo(other.getWorldPosition(new THREE.Vector3()));
    arm.quaternion.copy(qa); if (qf) fa.quaternion.copy(qf); actor.root.updateMatrixWorld(true);
    return d1 < d0 ? 1 : -1;
  }
  const inL = probeIn('Left'), inR = probeIn('Right');
  // lift thigh forward
  const legL = probe('LeftUpLeg', 'LeftFoot', 'right', d => d.dot(ax0.fwd) > 0), legR = probe('RightUpLeg', 'RightFoot', 'right', d => d.dot(ax0.fwd) > 0);
  const kneeL = probe('LeftLeg', 'LeftFoot', 'right', d => d.dot(ax0.fwd) < 0), kneeR = probe('RightLeg', 'RightFoot', 'right', d => d.dot(ax0.fwd) < 0);
  const rot = (b, axis, a) => { if (B[b] && a) rotateBoneWorld(B[b], axis, a); };
  // rotate bone so the direction bone->tip turns toward dir (world), by fraction k
  const _a = new THREE.Vector3(), _b = new THREE.Vector3(), _qa = new THREE.Quaternion(), _qi = new THREE.Quaternion(), _qp = new THREE.Quaternion();
  function aim(bn, tn, dir, k) { const bo = B[bn], tp = B[tn]; if (!bo || !tp) return; actor.root.updateMatrixWorld(true);
    _a.copy(tp.getWorldPosition(_b)).sub(bo.getWorldPosition(new THREE.Vector3())).normalize();
    _qa.setFromUnitVectors(_a, dir.clone().normalize()); _qa.slerp(_qi.identity(), 1 - k);
    bo.parent.getWorldQuaternion(_qp); bo.quaternion.premultiply(_qp.clone().invert().multiply(_qa).multiply(_qp)); bo.updateMatrixWorld(true); }
  // weights 0..1 per gesture, eased toward targets
  const spineF = probe('Spine01', 'Head', 'right', d => d.dot(ax0.fwd) > 0);
  const w = { clap: 0, stomp: 0, hurray: 0, bow: 0, pick: 0, slip: 0 }, target = { clap: 0, stomp: 0, hurray: 0, bow: 0, pick: 0, slip: 0 };
  let stompSide = 1, clapT = 0;
  function trigger(kind, hold = 0.22) { target[kind] = 1; actor['_until_' + kind] = nowFn() + hold; if (kind === 'stomp') stompSide = -stompSide; if (kind === 'clap') clapT = 0; }
  actor.post.push((a, dt) => {
    const now = nowFn();
    for (const k in w) { if (now > (a['_until_' + k] || 0)) target[k] = 0; const sp = target[k] > w[k] ? 18 : 7; w[k] += (target[k] - w[k]) * Math.min(1, dt * sp); }
    clapT += dt;
    a.root.updateMatrixWorld(true); const { fwd, up } = axes(); const right0 = axes().right, right = right0.clone().negate().negate(); // object +X is the actor's LEFT; formulas below use it as 'toward own left'
    // 박수: upper arms aim forward-in at chest height so the hands meet in front; forearms bend a little
    if (w.clap > 0.01) { const k = w.clap;
      aim('LeftArm', 'LeftForeArm', fwd.clone().multiplyScalar(0.85).addScaledVector(right, -0.45).addScaledVector(up, -0.25), k);
      aim('RightArm', 'RightForeArm', fwd.clone().multiplyScalar(0.85).addScaledVector(right, 0.45).addScaledVector(up, -0.25), k);
      aim('LeftForeArm', 'LeftHand', fwd.clone().multiplyScalar(0.7).addScaledVector(right, -0.75).addScaledVector(up, 0.15), k);
      aim('RightForeArm', 'RightHand', fwd.clone().multiplyScalar(0.7).addScaledVector(right, 0.75).addScaledVector(up, 0.15), k); }
    // 만세: both arms straight up, a little outward
    if (w.hurray > 0.01) { const k = w.hurray;
      aim('LeftArm', 'LeftForeArm', up.clone().addScaledVector(right, 0.3), k); aim('RightArm', 'RightForeArm', up.clone().addScaledVector(right, -0.3), k);
      aim('LeftForeArm', 'LeftHand', up.clone().addScaledVector(right, 0.15), k); aim('RightForeArm', 'RightHand', up.clone().addScaledVector(right, -0.15), k); }
    // 발 구르기: one knee up, small arm swing; body dips handled by lift
    if (w.stomp > 0.01) { const k = w.stomp, L = stompSide > 0;
      rot(L ? 'LeftUpLeg' : 'RightUpLeg', right0, (L ? legL : legR) * 1.0 * k);
      rot(L ? 'LeftLeg' : 'RightLeg', right0, (L ? kneeL : kneeR) * 1.1 * k);
      rot('LeftArm', fwd, sideL * 0.5 * k); rot('RightArm', fwd, sideR * 0.5 * k); }
    // 줍기: bend forward, both hands reach down in front
    if (w.pick > 0.01) { const k = w.pick; rot('Spine01', right0, spineF * 0.55 * k); rot('Spine02', right0, spineF * 0.25 * k);
      aim('LeftArm', 'LeftForeArm', fwd.clone().multiplyScalar(0.55).addScaledVector(up, -1).addScaledVector(right, 0.1), k);
      aim('RightArm', 'RightForeArm', fwd.clone().multiplyScalar(0.55).addScaledVector(up, -1).addScaledVector(right, -0.1), k); }
    // 미끄러짐: wobble sideways, arms flail
    if (w.slip > 0.01) { const k = w.slip, wob = Math.sin(now * 28) * 0.18 * k; rot('Hips', fwd, wob); aim('LeftArm', 'LeftForeArm', up.clone().addScaledVector(right, 1.2), k * 0.7); aim('RightArm', 'RightForeArm', up.clone().addScaledVector(right, -1.2), k * 0.7); }
    // stomp hop: up while the knee rises, thump down
    a.lift = w.stomp * 0.02 + w.hurray * 0.015;
  });
  return { trigger, w };
}
