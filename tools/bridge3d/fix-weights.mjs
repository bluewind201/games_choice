// Fix Meshy auto-rig skin weights that bleed from the arm chain into the torso (jacket front, tie).
// In an A-pose with arms close to the body, Meshy often gives jacket/tie vertices some Shoulder/Arm/ForeArm/Hand
// weight; when the arms swing in idle/walk/run, the belly gets dragged sideways.
// Rule (bind pose, mesh space): a vertex medial to the shoulder joints is torso. For torso vertices, arm-chain
// weight moves to the nearest spine joint. A soft ramp near the shoulder line keeps the armpit seam smooth.
// usage: node fix-weights.mjs <in.glb> <out.glb> [inner=0.78] [outer=0.98]
import fs from 'node:fs';
import { Matrix4, Vector3 } from 'three';
const [inp, out, innerS = '0.5', outerS = '0.62'] = process.argv.slice(2);
const INNER = +innerS, OUTER = +outerS;
const b = fs.readFileSync(inp); const jl = b.readUInt32LE(12);
const json = JSON.parse(b.slice(20, 20 + jl).toString());
const binStart = 20 + jl + 8, bin = b.slice(binStart, binStart + b.readUInt32LE(20 + jl));   // view into b: edits land in b
const CT = { 5126: ['Float', 4], 5125: ['UInt32', 4], 5123: ['UInt16', 2], 5121: ['UInt8', 1] };
function acc(ai) {
  const a = json.accessors[ai], v = json.bufferViews[a.bufferView], n = { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4, MAT4: 16 }[a.type];
  const [t, sz] = CT[a.componentType], stride = v.byteStride || n * sz, base = (v.byteOffset || 0) + (a.byteOffset || 0);
  const norm = a.normalized ? { UInt8: 255, UInt16: 65535 }[t] : 0;
  const off = (i, c) => base + i * stride + c * sz;
  return {
    count: a.count, n,
    get: (i, c) => { const x = t === 'Float' ? bin.readFloatLE(off(i, c)) : bin[`read${t}LE`] ? bin[`read${t}LE`](off(i, c)) : bin.readUInt8(off(i, c)); return norm ? x / norm : x; },
    set: (i, c, x) => { if (t === 'Float') bin.writeFloatLE(x, off(i, c)); else if (t === 'UInt8') bin.writeUInt8(norm ? Math.round(x * norm) : x, off(i, c)); else bin[`write${t}LE`](norm ? Math.round(x * norm) : x, off(i, c)); },
  };
}
const skin = json.skins[0], names = skin.joints.map(ji => json.nodes[ji].name);
const ibm = acc(skin.inverseBindMatrices);
const jpos = names.map((_, k) => { const m = new Matrix4().fromArray(Array.from({ length: 16 }, (_, e) => ibm.get(k, e))).invert(); return new Vector3().setFromMatrixPosition(m); });
const idx = n => names.indexOf(n);
const armSet = new Set(['LeftArm', 'LeftForeArm', 'LeftHand', 'RightArm', 'RightForeArm', 'RightHand'].map(idx).filter(k => k >= 0));
const clavSet = new Set(['LeftShoulder', 'RightShoulder'].map(idx).filter(k => k >= 0));
const headSet = new Set(['Head', 'headfront', 'head_end'].map(idx).filter(k => k >= 0));
const neckY = jpos[idx('neck')].y, midX = jpos[idx('Hips')].x;
const ramp = (v, a, b) => v <= a ? 1 : v >= b ? 0 : 1 - (v - a) / (b - a);
const spines = ['Spine', 'Spine01', 'Spine02'].map(idx).filter(k => k >= 0);
// distance from a point to a polyline of joints
const segD = (p, a, c) => { const ab = c.clone().sub(a), t = Math.max(0, Math.min(1, p.clone().sub(a).dot(ab) / ab.lengthSq())); return p.distanceTo(a.clone().addScaledVector(ab, t)); };
const lineD = (p, ks) => { let d = 1e9; for (let k = 0; k < ks.length - 1; k++) d = Math.min(d, segD(p, jpos[ks[k]], jpos[ks[k + 1]])); return d; };
const spineLine = ['Hips', 'Spine', 'Spine01', 'Spine02', 'neck', 'Head'].map(idx).filter(k => k >= 0);
const armLine = side => { const ks = [`${side}Arm`, `${side}ForeArm`, `${side}Hand`].map(idx); const h = jpos[ks[2]], fa = jpos[ks[1]]; return { ks, tip: h.clone().addScaledVector(h.clone().sub(fa), 0.6) }; };
const arms = ['Left', 'Right'].map(armLine);
const armD = p => Math.min(...arms.map(a => Math.min(lineD(p, a.ks), segD(p, jpos[a.ks[2]], a.tip))));
let moved = 0, touched = 0;
const P3 = new Vector3();
for (const mesh of json.meshes) for (const p of mesh.primitives) {
  if (p.attributes.JOINTS_0 == null) continue;
  const P = acc(p.attributes.POSITION), J = acc(p.attributes.JOINTS_0), Wt = acc(p.attributes.WEIGHTS_0);
  for (let i = 0; i < P.count; i++) {
    P3.set(P.get(i, 0), P.get(i, 1), P.get(i, 2));
    const da = armD(P3), ds = lineD(P3, spineLine), q = da / (da + ds);   // q→1: belongs to the torso
    const fArm = q <= INNER ? 0 : q >= OUTER ? 1 : (q - INNER) / (OUTER - INNER);
    // big chibi head: Meshy binds the collar, tie and upper jacket to Head; head turns then drag the chest
    const fHead = ramp(P3.y, neckY - 0.005, neckY + 0.04);
    // clavicles may keep the shoulder caps but not the middle of the chest
    const fClav = ramp(Math.abs(P3.x - midX), 0.07, 0.13) * (1 - ramp(P3.y, neckY + 0.01, neckY + 0.04) * 0 );
    const frac = jn => armSet.has(jn) ? fArm : headSet.has(jn) ? fHead : clavSet.has(jn) ? fClav : 0;
    const y = P3.y;    // target: spine joint nearest in height
    let tgt = spines[0], best = 1e9; for (const s of spines) { const d = Math.abs(jpos[s].y - y); if (d < best) { best = d; tgt = s; } }
    let movedW = 0;
    for (let c = 0; c < 4; c++) { const jn = J.get(i, c), w = Wt.get(i, c); const fr = frac(jn); if (w > 0 && fr > 0) { const mv = w * fr; Wt.set(i, c, w - mv); movedW += mv; } }
    if (movedW <= 1e-6) continue;
    touched++; moved += movedW;
    let slot = -1; for (let c = 0; c < 4; c++) if (J.get(i, c) === tgt && Wt.get(i, c) > 0) slot = c;
    if (slot < 0) { let mi = 0; for (let c = 1; c < 4; c++) if (Wt.get(i, c) < Wt.get(i, mi)) mi = c; slot = mi; if (Wt.get(i, slot) > 0) { movedW += Wt.get(i, slot); } J.set(i, slot, tgt); Wt.set(i, slot, 0); }
    Wt.set(i, slot, Wt.get(i, slot) + movedW);
    let sum = 0; for (let c = 0; c < 4; c++) sum += Wt.get(i, c); for (let c = 0; c < 4; c++) Wt.set(i, c, Wt.get(i, c) / sum);
  }
}
// optional: damp spine rotations of the clip toward rest (Meshy idle twists the upper spine, which swings the tie)
const damp = +(process.env.SPINE_DAMP || 0);
if (damp > 0 && json.animations) {
  const spineNodes = new Set(['Spine', 'Spine01', 'Spine02'].map(n => json.nodes.findIndex(x => x.name === n)));
  for (const an of json.animations) for (const ch of an.channels) {
    if (ch.target.path !== 'rotation' || !spineNodes.has(ch.target.node)) continue;
    const rest = json.nodes[ch.target.node].rotation || [0, 0, 0, 1], O = acc(an.samplers[ch.sampler].output);
    for (let i = 0; i < O.count; i++) {
      let q = [0, 1, 2, 3].map(c => O.get(i, c)); if (q[0] * rest[0] + q[1] * rest[1] + q[2] * rest[2] + q[3] * rest[3] < 0) q = q.map(x => -x);
      const m = q.map((x, c) => x * (1 - damp) + rest[c] * damp), l = Math.hypot(...m);
      for (let c = 0; c < 4; c++) O.set(i, c, m[c] / l);
    }
  }
  console.log('spine rotations damped by', damp);
}
fs.writeFileSync(out, b);
console.log(`fix-weights ${inp.split(/[\\/]/).pop()}: ${touched} torso vertices re-weighted (arm weight moved ${moved.toFixed(1)})`);
