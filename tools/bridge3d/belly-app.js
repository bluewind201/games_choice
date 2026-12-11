// Belly check: renders several GLBs (raw mesh / rigged clip frames) side by side, front + side, cropped to the torso.
// window.__BELLY = { models: [{ b64, clip, t, label }], zoom: true }
import * as THREE from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';
const CFG = window.__BELLY, N = CFG.models.length, CW = 300, H = 360;
const canvas = document.getElementById('c'); canvas.width = CW * N * 2; canvas.height = H;
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, preserveDrawingBuffer: true });
renderer.setSize(canvas.width, H, false); renderer.outputColorSpace = THREE.SRGBColorSpace; renderer.setClearColor(0xf4f1ec, 1); renderer.autoClear = false;
const scene = new THREE.Scene();
scene.add(new THREE.HemisphereLight(0xffffff, 0xb8a890, 1.6));
const key = new THREE.DirectionalLight(0xffffff, 2.0); key.position.set(-2, 4, 5); scene.add(key);
const fill = new THREE.DirectionalLight(0xffffff, 0.9); fill.position.set(3, 2, 3); scene.add(fill);
const cam = new THREE.PerspectiveCamera(20, CW / H, 0.01, 50);
const parse = b64 => new Promise((res, rej) => { const s = atob(b64), u = new Uint8Array(s.length); for (let i = 0; i < s.length; i++) u[i] = s.charCodeAt(i); new GLTFLoader().parse(u.buffer, '', res, rej); });
(async () => {
  renderer.clear(); renderer.setScissorTest(true);
  for (let i = 0; i < N; i++) {
    const md = CFG.models[i], g = await parse(md.b64), m = g.scene;
    m.traverse(o => { if (o.isMesh) { o.frustumCulled = false; o.material = new THREE.MeshStandardMaterial({ map: o.material.map, normalMap: o.material.normalMap, roughness: 1, metalness: 0 }); } });
    if (md.clip && g.animations.length) { const mx = new THREE.AnimationMixer(m); const c = g.animations.find(a => a.name === md.clip) || g.animations[0]; mx.clipAction(c).play(); mx.update(md.t || 0.01); }
    const root = new THREE.Group(); root.add(m); scene.add(root); root.updateMatrixWorld(true);
    const box = new THREE.Box3().setFromObject(m, true), c = box.getCenter(new THREE.Vector3()), h = box.max.y - box.min.y;
    const by = box.min.y + h * 0.36;   // belly height
    [0, 90].forEach((yaw, j) => {
      root.rotation.y = THREE.MathUtils.degToRad(yaw); root.updateMatrixWorld(true);
      cam.position.set(c.x, by + h * 0.03, c.z + h * 1.25); cam.lookAt(c.x, by, c.z);
      const x = (i * 2 + j) * CW; renderer.setViewport(x, 0, CW, H); renderer.setScissor(x, 0, CW, H); renderer.render(scene, cam);
    });
    scene.remove(root);
  }
  window.__ready = true;
})();
