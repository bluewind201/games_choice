// Slim a static Meshy prop GLB for the web: keep geometry, base color + normal map (re-encoded JPEG), drop other maps.
// usage: node slim-prop.mjs <in.glb> <out.glb> [texSize=1024]
import fs from 'node:fs';
import { launch } from './pw.mjs';
const [inp, out, size = '1024'] = process.argv.slice(2);
const b = fs.readFileSync(inp); const jl = b.readUInt32LE(12);
const j = JSON.parse(b.slice(20, 20 + jl).toString()); const bin = b.slice(20 + jl + 8, 20 + jl + 8 + b.readUInt32LE(20 + jl));
const viewBytes = vi => { const v = j.bufferViews[vi]; return bin.slice(v.byteOffset || 0, (v.byteOffset || 0) + v.byteLength); };
const mat = j.materials[0];
const keep = { base: mat.pbrMetallicRoughness?.baseColorTexture?.index, normal: mat.normalTexture?.index };
const br = await launch(); const page = await br.newPage();
async function reencode(texIdx, q) {
  const im = j.images[j.textures[texIdx].source];
  const src = viewBytes(im.bufferView).toString('base64');
  const r = await page.evaluate(async ({ src, mime, size, q }) => {
    const i = new Image(); i.src = `data:${mime};base64,${src}`; await i.decode();
    const c = document.createElement('canvas'); c.width = c.height = size; c.getContext('2d').drawImage(i, 0, 0, size, size);
    return c.toDataURL('image/jpeg', q).split(',')[1];
  }, { src, mime: im.mimeType, size: +size, q });
  return Buffer.from(r, 'base64');
}
const baseJpg = keep.base != null ? await reencode(keep.base, 0.92) : null;
const normJpg = keep.normal != null ? await reencode(keep.normal, 0.95) : null;
await br.close();
// rebuild: copy every non-image bufferView, append new images
const chunks = []; let off = 0; const views = [];
const add = (buf, extra = {}) => { const pad = (4 - off % 4) % 4; if (pad) { chunks.push(Buffer.alloc(pad)); off += pad; } views.push({ buffer: 0, byteOffset: off, byteLength: buf.length, ...extra }); chunks.push(buf); off += buf.length; return views.length - 1; };
const imageViews = new Set(j.images.map(i => i.bufferView));
const remap = {};
j.bufferViews.forEach((v, i) => { if (!imageViews.has(i)) { const e = {}; if (v.byteStride) e.byteStride = v.byteStride; if (v.target) e.target = v.target; remap[i] = add(viewBytes(i), e); } });
const accessors = j.accessors.map(a => ({ ...a, bufferView: remap[a.bufferView] }));
const images = [], textures = [];
if (baseJpg) { images.push({ bufferView: add(baseJpg), mimeType: 'image/jpeg' }); textures.push({ source: images.length - 1, sampler: 0 }); }
if (normJpg) { images.push({ bufferView: add(normJpg), mimeType: 'image/jpeg' }); textures.push({ source: images.length - 1, sampler: 0 }); }
const material = { name: 'clay', pbrMetallicRoughness: { metallicFactor: 0, roughnessFactor: 1, ...(baseJpg ? { baseColorTexture: { index: 0 } } : {}) },
  ...(normJpg ? { normalTexture: { index: baseJpg ? 1 : 0, scale: mat.normalTexture.scale ?? 1 } } : {}) };
const meshes = j.meshes.map(m => ({ ...m, primitives: m.primitives.map(p => { const at = { ...p.attributes }; return { ...p, attributes: at, material: 0 }; }) }));
const json = { asset: { version: '2.0', generator: 'lgm-slim-prop' }, scene: j.scene || 0, scenes: j.scenes, nodes: j.nodes, meshes, accessors, bufferViews: views,
  images, textures, samplers: [{ magFilter: 9729, minFilter: 9987 }], materials: [material] };
const binOut = Buffer.concat(chunks); json.buffers = [{ byteLength: binOut.length }];
let js = Buffer.from(JSON.stringify(json)); js = Buffer.concat([js, Buffer.alloc((4 - js.length % 4) % 4, 0x20)]);
const binP = Buffer.concat([binOut, Buffer.alloc((4 - binOut.length % 4) % 4)]);
const hdr = Buffer.alloc(12); hdr.write('glTF', 0); hdr.writeUInt32LE(2, 4); hdr.writeUInt32LE(12 + 8 + js.length + 8 + binP.length, 8);
const ch = (len, t) => { const x = Buffer.alloc(8); x.writeUInt32LE(len, 0); x.write(t, 4); return x; };
fs.writeFileSync(out, Buffer.concat([hdr, ch(js.length, 'JSON'), js, ch(binP.length, 'BIN\0'), binP]));
console.log('wrote', out, (fs.statSync(out).size / 1e6).toFixed(2), 'MB');
