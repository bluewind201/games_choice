// Combine walk.glb (mesh+skin+walk) + idle animation into one slim GLB; drop normal/MR maps, resize basecolor.
import fs from 'node:fs';
import { createRequire } from 'node:module';
process.env.PLAYWRIGHT_BROWSERS_PATH ||= 'D:\\BuildToolset\\ms-playwright';
const require = createRequire('D:\\BuildToolset\\web-inspect\\package.json');
const { chromium } = require('playwright');

const dir = process.argv[2], out = process.argv[3], texSize = +(process.argv[4] || 1024), slug = process.argv[5] || 'hero_male_clay', despeckle = process.argv[6] === 'despeckle';
function readGlb(p) {
  const b = fs.readFileSync(p); const len = b.readUInt32LE(12);
  const json = JSON.parse(b.slice(20, 20 + len).toString());
  const binLen = b.readUInt32LE(20 + len); const bin = b.slice(20 + len + 8, 20 + len + 8 + binLen);
  return { json, bin };
}
const W = readGlb(dir + '/' + slug + '_walk.glb');
const I = readGlb(dir + '/' + slug + '_idle.glb');
const j = W.json;

// resize base color via chromium canvas
const baseImg = j.images[j.textures[j.materials[0].pbrMetallicRoughness.baseColorTexture.index].source];
const bvI = j.bufferViews[baseImg.bufferView];
const srcB64 = W.bin.slice(bvI.byteOffset || 0, (bvI.byteOffset || 0) + bvI.byteLength).toString('base64');
// UV triangles (for seam padding: texels outside every UV island get the nearest island colour,
// so mip/linear filtering never pulls in the light gaps between islands — those showed up as specks in the hair)
function readAcc(src, ai) {
  const a = src.json.accessors[ai], v = src.json.bufferViews[a.bufferView];
  const nComp = { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4 }[a.type];
  const T = { 5126: Float32Array, 5125: Uint32Array, 5123: Uint16Array, 5121: Uint8Array }[a.componentType];
  const stride = v.byteStride || nComp * T.BYTES_PER_ELEMENT, base = (v.byteOffset || 0) + (a.byteOffset || 0);
  const out = new Array(a.count * nComp), buf = src.bin;
  for (let i = 0; i < a.count; i++) for (let c = 0; c < nComp; c++) {
    const o = base + i * stride + c * T.BYTES_PER_ELEMENT;
    out[i * nComp + c] = T === Float32Array ? buf.readFloatLE(o) : T === Uint32Array ? buf.readUInt32LE(o) : T === Uint16Array ? buf.readUInt16LE(o) : buf.readUInt8(o);
  }
  return out;
}
const uvTris = [];
for (const m of j.meshes) for (const p of m.primitives) {
  if (p.attributes.TEXCOORD_0 == null) continue;
  const uv = readAcc(W, p.attributes.TEXCOORD_0), idx = p.indices != null ? readAcc(W, p.indices) : [...Array(uv.length / 2).keys()];
  for (let t = 0; t < idx.length; t += 3) for (let k = 0; k < 3; k++) uvTris.push(uv[idx[t + k] * 2], uv[idx[t + k] * 2 + 1]);
}
const browser = await chromium.launch();
const page = await browser.newPage();
const jpgB64 = await page.evaluate(async ({ src, mime, size, despeckle, uvTris }) => {
  const im = new Image(); im.src = `data:${mime};base64,${src}`; await im.decode();
  const c = document.createElement('canvas'); c.width = c.height = size;
  const g = c.getContext('2d'); g.drawImage(im, 0, 0, size, size);
  if (uvTris.length) {
    const mc = document.createElement('canvas'); mc.width = mc.height = size; const mg = mc.getContext('2d');
    mg.fillStyle = '#fff'; mg.strokeStyle = '#fff'; mg.lineWidth = 1.5; mg.lineJoin = 'round';
    for (let i = 0; i < uvTris.length; i += 6) { mg.beginPath(); mg.moveTo(uvTris[i] * size, uvTris[i + 1] * size); mg.lineTo(uvTris[i + 2] * size, uvTris[i + 3] * size); mg.lineTo(uvTris[i + 4] * size, uvTris[i + 5] * size); mg.closePath(); mg.fill(); mg.stroke(); }
    const md = mg.getImageData(0, 0, size, size).data, cov = new Uint8Array(size * size);
    for (let i = 0; i < size * size; i++) cov[i] = md[i * 4] > 127 ? 1 : 0;
    const id0 = g.getImageData(0, 0, size, size), d0 = id0.data;
    for (let it = 0; it < 24; it++) {
      const add = [];
      for (let y = 1; y < size - 1; y++) for (let x = 1; x < size - 1; x++) { const k = y * size + x; if (cov[k]) continue;
        let r = 0, gg = 0, b = 0, n = 0;
        for (const q of [k - 1, k + 1, k - size, k + size]) if (cov[q]) { r += d0[q * 4]; gg += d0[q * 4 + 1]; b += d0[q * 4 + 2]; n++; }
        if (n) add.push(k, r / n, gg / n, b / n); }
      if (!add.length) break;
      for (let i = 0; i < add.length; i += 4) { const k = add[i]; d0[k * 4] = add[i + 1]; d0[k * 4 + 1] = add[i + 2]; d0[k * 4 + 2] = add[i + 3]; cov[k] = 1; }
    }
    g.putImageData(id0, 0, 0);
  }
  // despeckle: Meshy bakes bright flecks into dark areas (hair, suit) that read as smudges in game.
  // A pixel much brighter than its 5x5 neighbourhood median, in a darkish area, takes the mean of its darker neighbours.
  const id = g.getImageData(0, 0, size, size), d = id.data, L = new Float32Array(size * size);
  for (let i = 0; i < size * size; i++) L[i] = (0.3 * d[i * 4] + 0.59 * d[i * 4 + 1] + 0.11 * d[i * 4 + 2]) / 255;
  const R = 3, MID = ((2 * R + 1) ** 2 - 1) >> 1;
  for (let pass = 0; pass < (despeckle ? 2 : 0); pass++) {
    const src = new Uint8ClampedArray(d), nb = [];
    for (let y = R; y < size - R; y++) for (let x = R; x < size - R; x++) {
      const k = y * size + x; nb.length = 0;
      for (let dy = -R; dy <= R; dy++) for (let dx = -R; dx <= R; dx++) if (dx || dy) nb.push(L[k + dy * size + dx]);
      const sorted = nb.slice().sort((a, b) => a - b), med = sorted[MID];
      if ((med < 0.3 && L[k] > med + 0.035) || (med < 0.45 && L[k] > med + 0.08)) {
        let r = 0, gg = 0, b = 0, n = 0;
        for (let dy = -R; dy <= R; dy++) for (let dx = -R; dx <= R; dx++) { const q = k + dy * size + dx; if (L[q] <= med + 0.03) { r += src[q * 4]; gg += src[q * 4 + 1]; b += src[q * 4 + 2]; n++; } }
        if (n) { d[k * 4] = r / n; d[k * 4 + 1] = gg / n; d[k * 4 + 2] = b / n; L[k] = (0.3 * d[k * 4] + 0.59 * d[k * 4 + 1] + 0.11 * d[k * 4 + 2]) / 255; }
      }
    }
  }
  g.putImageData(id, 0, 0);
  return { b64: c.toDataURL('image/jpeg', 0.94).split(',')[1], w: im.width, h: im.height };
}, { src: srcB64, mime: baseImg.mimeType, size: texSize, despeckle, uvTris });
// normal map: re-encode as high-quality JPEG (PNG normal maps were ~half the page size)
let normalJpg = null;
{ const nt = j.materials[0].normalTexture; if (nt) { const im = j.images[j.textures[nt.index].source]; const v = j.bufferViews[im.bufferView];
  const nb64 = W.bin.slice(v.byteOffset || 0, (v.byteOffset || 0) + v.byteLength).toString('base64');
  normalJpg = Buffer.from(await page.evaluate(async ({ src, mime }) => { const i = new Image(); i.src = `data:${mime};base64,${src}`; await i.decode();
    const c = document.createElement('canvas'); c.width = i.width; c.height = i.height; c.getContext('2d').drawImage(i, 0, 0); return c.toDataURL('image/jpeg', 0.9).split(',')[1]; }, { src: nb64, mime: im.mimeType }), 'base64'); } }
await browser.close();
console.log('basecolor src', jpgB64.w, 'x', jpgB64.h, '->', texSize);
const jpg = Buffer.from(jpgB64.b64, 'base64');

// new buffer assembly
const chunks = []; let off = 0; const newViews = [];
function addView(buf, extra = {}) {
  const pad = (4 - (off % 4)) % 4; if (pad) { chunks.push(Buffer.alloc(pad)); off += pad; }
  newViews.push({ buffer: 0, byteOffset: off, byteLength: buf.length, ...extra }); chunks.push(buf); off += buf.length;
  return newViews.length - 1;
}
function viewBytes(src, vi) { const v = src.json.bufferViews[vi]; return src.bin.slice(v.byteOffset || 0, (v.byteOffset || 0) + v.byteLength); }
const viewMap = new Map();
function copyAccessor(src, ai, key) {
  const a = { ...src.json.accessors[ai] };
  const mk = key + ':' + a.bufferView;
  if (!viewMap.has(mk)) { const v = src.json.bufferViews[a.bufferView]; const extra = {}; if (v.byteStride) extra.byteStride = v.byteStride; if (v.target) extra.target = v.target; viewMap.set(mk, addView(viewBytes(src, a.bufferView), extra)); }
  a.bufferView = viewMap.get(mk); return a;
}
const accessors = [];
function acc(src, ai, key) { accessors.push(copyAccessor(src, ai, key)); return accessors.length - 1; }

const accMapW = new Map(); const mapW = ai => { if (!accMapW.has(ai)) accMapW.set(ai, acc(W, ai, 'W')); return accMapW.get(ai); };
// meshes
const meshes = j.meshes.map(m => ({ ...m, primitives: m.primitives.map(p => {
  const attributes = {}; for (const k in p.attributes) attributes[k] = mapW(p.attributes[k]);
  return { ...p, attributes, indices: p.indices != null ? mapW(p.indices) : undefined };
}) }));
const skins = j.skins.map(s => ({ ...s, inverseBindMatrices: mapW(s.inverseBindMatrices) }));
const nameToNode = new Map(j.nodes.map((n, i) => [n.name, i]));
function anim(src, key, name) {
  const a = src.json.animations[0]; const m = new Map(); const mp = ai => { if (!m.has(ai)) m.set(ai, acc(src, ai, key)); return m.get(ai); };
  return { name, samplers: a.samplers.map(s => ({ ...s, input: mp(s.input), output: mp(s.output) })),
    channels: a.channels.map(c => ({ sampler: c.sampler, target: { path: c.target.path, node: nameToNode.get(src.json.nodes[c.target.node].name) } })) };
}
// Meshy's idle swings the hips ±45..80° around the vertical axis (the actor turns its back to the camera).
// Remove the twist about the hips' local up axis from every idle key; keep the small sway/tilt.
{ const a = I.json.animations[0];
  for (const ch of a.channels) {
    if (ch.target.path !== 'rotation' || I.json.nodes[ch.target.node].name !== 'Hips') continue;
    const acc = I.json.accessors[a.samplers[ch.sampler].output], v = I.json.bufferViews[acc.bufferView], base = (v.byteOffset || 0) + (acc.byteOffset || 0);
    const rest = I.json.nodes[ch.target.node].rotation || [0, 0, 0, 1];
    const mul = (p, q) => [p[3] * q[0] + p[0] * q[3] + p[1] * q[2] - p[2] * q[1], p[3] * q[1] - p[0] * q[2] + p[1] * q[3] + p[2] * q[0], p[3] * q[2] + p[0] * q[1] - p[1] * q[0] + p[2] * q[3], p[3] * q[3] - p[0] * q[0] - p[1] * q[1] - p[2] * q[2]];
    const inv = q => [-q[0], -q[1], -q[2], q[3]];
    for (let i = 0; i < acc.count; i++) {
      const q = [0, 1, 2, 3].map(c => I.bin.readFloatLE(base + (i * 4 + c) * 4));
      const d = mul(inv(rest), q);                       // delta from rest, in rest space
      const l = Math.hypot(d[1], d[3]) || 1, tw = [0, d[1] / l, 0, d[3] / l];
      const out = mul(rest, mul(inv(tw), d));            // drop twist about up
      out.forEach((x, c) => I.bin.writeFloatLE(x, base + (i * 4 + c) * 4));
    }
  } }
const animations = [anim(W, 'W', 'walk'), anim(I, 'I', 'idle')];
const imgView = addView(jpg);
// keep Meshy's normal map: it carries the real sculpted thumb-print relief
const nTex = j.materials[0].normalTexture; let nImg = null;
if (nTex) { const im = j.images[j.textures[nTex.index].source]; nImg = normalJpg ? { bufferView: addView(normalJpg), mimeType: 'image/jpeg' } : { bufferView: addView(viewBytes(W, im.bufferView)), mimeType: im.mimeType }; }
const json = {
  asset: { version: '2.0', generator: 'lgm-build-glb' }, scene: 0, scenes: j.scenes, nodes: j.nodes,
  meshes, skins, animations, accessors, bufferViews: newViews,
  images: [{ bufferView: imgView, mimeType: 'image/jpeg' }, ...(nImg ? [nImg] : [])], samplers: j.samplers || [{}], textures: [{ source: 0, sampler: 0 }, ...(nImg ? [{ source: 1, sampler: 0 }] : [])],
  materials: [{ name: 'clay', pbrMetallicRoughness: { baseColorTexture: { index: 0 }, metallicFactor: 0, roughnessFactor: 0.85 }, ...(nImg ? { normalTexture: { index: 1, scale: nTex.scale ?? 1 } } : {}), doubleSided: false }],
};
if (!j.samplers) json.textures[0].sampler = 0;
const bin = Buffer.concat(chunks); json.buffers = [{ byteLength: bin.length }];
let js = Buffer.from(JSON.stringify(json)); js = Buffer.concat([js, Buffer.alloc((4 - js.length % 4) % 4, 0x20)]);
const binP = Buffer.concat([bin, Buffer.alloc((4 - bin.length % 4) % 4)]);
const hdr = Buffer.alloc(12); hdr.write('glTF', 0); hdr.writeUInt32LE(2, 4); hdr.writeUInt32LE(12 + 8 + js.length + 8 + binP.length, 8);
const ch = (len, type) => { const b = Buffer.alloc(8); b.writeUInt32LE(len, 0); b.write(type, 4); return b; };
fs.writeFileSync(out, Buffer.concat([hdr, ch(js.length, 'JSON'), js, ch(binP.length, 'BIN\0'), binP]));
console.log('wrote', out, (fs.statSync(out).size / 1e6).toFixed(2), 'MB; jpg', (jpg.length / 1e3).toFixed(0), 'KB');
