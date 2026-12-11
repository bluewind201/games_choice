// Equipment sockets (art-direction 0-I): small clay props attached to the shared skeleton's bones.
// equipment.json item:
//   { id, label, slot, bone, glb,
//     anchor: [ax, ay, az]  point of the prop's bounding box (0..1 per axis) that sits on the socket,
//     fit:    { axis: 'x'|'y'|'z', size }   prop size along that axis, as a fraction of hero height,
//     offset: [x, y, z]     socket position relative to the bone's rest position, fraction of hero height (hero space: +y up, +z forward),
//     rot:    [x, y, z]     degrees, applied to the prop before placing (hero space) }
// Offsets are authored in hero space at rest pose, then converted into the bone's local space once,
// so the prop follows every animation (walk, tilt, fall, jump) without per-frame work.
import * as THREE from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';

const b64ToBuf = b64 => { const s = atob(b64), u = new Uint8Array(s.length); for (let i = 0; i < s.length; i++) u[i] = s.charCodeAt(i); return u.buffer; };
const parse = b64 => new Promise((res, rej) => new GLTFLoader().parse(b64ToBuf(b64), '', res, rej));

export async function loadEquipment(items, glbs, makeMat) {
  const out = {};
  for (const it of items) {
    if (!glbs[it.id]) continue;
    const g = await parse(glbs[it.id]);
    const inner = g.scene;
    inner.traverse(o => { if (o.isMesh) { o.frustumCulled = false; o.material = makeMat(o.material.map, o.material.normalMap); } });
    out[it.id] = { item: it, proto: inner };
  }
  return out;
}

// Hat clip: while a head item with "clip" is worn, hero fragments above its brim plane (inside the brim radius)
// are discarded, so the clay hair spikes never poke through the crown. item.clip = { y, r } in hero-height fractions,
// measured from the item's socket point along the item's up axis.
export const clipU = { uClipOn: { value: 0 }, uClipP: { value: new THREE.Vector3() }, uClipN: { value: new THREE.Vector3(0, 1, 0) }, uClipR: { value: 1 } };
export function addHatClip(m) {
  const prev = m.onBeforeCompile;
  m.onBeforeCompile = (sh, r) => {
    if (prev) prev.call(m, sh, r);
    Object.assign(sh.uniforms, clipU);
    sh.vertexShader = 'varying vec3 vClipW;\n' + sh.vertexShader.replace('#include <skinning_vertex>', '#include <skinning_vertex>\n vClipW = (modelMatrix * vec4(transformed, 1.0)).xyz;');
    sh.fragmentShader = 'varying vec3 vClipW; uniform float uClipOn, uClipR; uniform vec3 uClipP, uClipN;\n' + sh.fragmentShader.replace('#include <clipping_planes_fragment>',
      '#include <clipping_planes_fragment>\n if (uClipOn > 0.5) { vec3 d = vClipW - uClipP; float h = dot(d, uClipN); if (h > 0.0 && length(d - h * uClipN) < uClipR) discard; }');
  };
  m.customProgramCacheKey = () => 'hatclip';
  return m;
}
const _p = new THREE.Vector3(), _s = new THREE.Vector3();
export function updateHatClip(pivots, lib, heroH) {
  clipU.uClipOn.value = 0;
  for (const id in pivots) {
    const pv = pivots[id], c = lib[id].item.clip; if (!c || !pv.visible) continue;
    pv.updateWorldMatrix(true, false);
    clipU.uClipP.value.copy(pv.localToWorld(_p.set(0, c.y * heroH, 0)));
    clipU.uClipN.value.set(0, 1, 0).transformDirection(pv.matrixWorld);
    clipU.uClipR.value = c.r * heroH * pv.getWorldScale(_s).x;
    clipU.uClipOn.value = 1;
  }
}

// heroRoot must be at identity (rest pose, before scaling) when this runs.
export function attachEquipment(heroRoot, bones, lib, heroH, layer, makeMat) {
  const pivots = {};
  heroRoot.updateMatrixWorld(true);
  const inv = new THREE.Matrix4().copy(heroRoot.matrixWorld).invert();
  for (const id in lib) {
    const { item, proto } = lib[id];
    const bone = bones[item.bone]; if (!bone) { console.warn('no bone', item.bone); continue; }
    const inner = proto.clone(true);
    inner.updateMatrixWorld(true);
    const box = new THREE.Box3().setFromObject(inner, true), size = box.getSize(new THREE.Vector3());
    const k = (item.fit.size * heroH) / size[item.fit.axis];
    const a = item.anchor, anchor = new THREE.Vector3(box.min.x + size.x * a[0], box.min.y + size.y * a[1], box.min.z + size.z * a[2]);
    const holder = new THREE.Group();          // prop scaled + anchored at origin
    inner.position.sub(anchor); holder.add(inner); holder.scale.setScalar(k);
    const pivot = new THREE.Group();           // lives in bone space
    pivot.add(holder);
    // desired transform in hero space
    const boneInHero = new THREE.Matrix4().multiplyMatrices(inv, bone.matrixWorld);
    const bonePos = new THREE.Vector3().setFromMatrixPosition(boneInHero);
    const D = new THREE.Matrix4().compose(
      bonePos.clone().add(new THREE.Vector3(...item.offset).multiplyScalar(heroH)),
      new THREE.Quaternion().setFromEuler(new THREE.Euler(...item.rot.map(THREE.MathUtils.degToRad))),
      new THREE.Vector3(1, 1, 1));
    const local = new THREE.Matrix4().copy(boneInHero).invert().multiply(D);
    local.decompose(pivot.position, pivot.quaternion, pivot.scale);
    // optional clay straps (e.g. backpack shoulder straps): tubes through points given relative to the socket,
    // in hero space (fractions of hero height); mirrored left/right.
    if (item.straps && makeMat) {
      const sg = new THREE.Group();
      // straps are authored in hero space: undo the item rotation so +z is hero-forward again
      sg.quaternion.setFromEuler(new THREE.Euler(...item.rot.map(THREE.MathUtils.degToRad))).invert();
      const m = makeMat(null, null); m.color = new THREE.Color(item.straps.color || '#5b3a26');
      for (const side of [1, -1]) {
        // strap points are relative to the bone (body centre), not to the off-centre socket
        const pts = item.straps.points.map(p => new THREE.Vector3(p[0] * side - item.offset[0], p[1] - item.offset[1], p[2] - item.offset[2]).multiplyScalar(heroH));
        const tube = new THREE.Mesh(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts), 48, item.straps.radius * heroH, 8, false), m);
        tube.frustumCulled = false; sg.add(tube);
      }
      pivot.add(sg);
    }
    pivot.traverse(o => o.layers.set(layer));
    bone.add(pivot);
    pivots[id] = pivot;
  }
  return pivots;
}
