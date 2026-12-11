// Front / side / back check render of the hero GLB (+ optional equipment) on a light backdrop, neutral soft light.
// window.__TURN = { equip: [ids], pose: 'idle'|'walk', t: seconds, cols: [yawDeg...], zoomHead: bool }
import * as THREE from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';
import { loadEquipment, attachEquipment, addHatClip, updateHatClip } from './equip.js';
const T = window.__TURN || {}, COLS = T.cols || [0, 90, 180];
const W = 500 * COLS.length, H = 640;
const canvas = document.getElementById('c'); canvas.width = W; canvas.height = H;
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true });
renderer.setSize(W, H, false); renderer.outputColorSpace = THREE.SRGBColorSpace; renderer.setClearColor(0xf4f1ec, 1);
const scene = new THREE.Scene();
scene.add(new THREE.HemisphereLight(0xffffff, 0xb8a890, 1.6));
const key = new THREE.DirectionalLight(0xffffff, 2.2); key.position.set(-2, 4, 5); scene.add(key);
const fill = new THREE.DirectionalLight(0xffffff, 0.8); fill.position.set(3, 2, 3); scene.add(fill);
const cam = new THREE.PerspectiveCamera(22, (W / COLS.length) / H, 0.01, 50);
const mat = (map, normalMap) => new THREE.MeshStandardMaterial({ map, normalMap: normalMap || null, roughness: 1, metalness: 0 });
const b64 = window.__HERO_GLB, s = atob(b64), u = new Uint8Array(s.length); for (let i = 0; i < s.length; i++) u[i] = s.charCodeAt(i);
new GLTFLoader().parse(u.buffer, '', async g => {
  const root = new THREE.Group(); scene.add(root);
  const m = g.scene; root.add(m); const bones = {};
  m.traverse(o => { if (o.isBone) bones[o.name] = o; if (o.isMesh) { o.frustumCulled = false; o.material = addHatClip(mat(o.material.map, o.material.normalMap)); } });
  root.updateMatrixWorld(true);
  const heroH = new THREE.Box3().setFromObject(m, true).getSize(new THREE.Vector3()).y;
  const want = new Set(T.equip || []);
  const lib = await loadEquipment((window.__EQUIP || []).filter(e => want.has(e.id)), window.__EQUIP_GLB || {}, mat);
  const pivots = attachEquipment(root, bones, lib, heroH, 0, mat);
  const mixer = new THREE.AnimationMixer(m); const clip = g.animations.find(a => a.name === (T.pose || 'idle')) || g.animations[0];
  mixer.clipAction(clip).play(); mixer.update(T.t || 0.01);
  root.updateMatrixWorld(true);
  const box = new THREE.Box3().setFromObject(root, true), c = box.getCenter(new THREE.Vector3()), h = box.max.y - box.min.y;
  if (T.zoomHead) { const hp = bones.Head.getWorldPosition(new THREE.Vector3()); cam.position.set(hp.x, hp.y + h * 0.12, hp.z + h * 1.3); cam.lookAt(hp.x, hp.y + h * 0.12, hp.z); }
  else { cam.position.set(c.x, c.y + h * 0.05, c.z + h * 3.1); cam.lookAt(c.x, c.y, c.z); }
  renderer.setScissorTest(true);
  COLS.forEach((yaw, i) => {
    root.rotation.y = THREE.MathUtils.degToRad(yaw); root.updateMatrixWorld(true); updateHatClip(pivots, lib, heroH);
    const cw = W / COLS.length; renderer.setViewport(i * cw, 0, cw, H); renderer.setScissor(i * cw, 0, cw, H); renderer.render(scene, cam);
  });
  window.__ready = true;
});
