// Scene kit: cut the front occluder (front.png) out of the plate using a traced mask.
// usage: node make-front.mjs <sceneDir> <maskModule.js>
// The mask module exports drawFrontMask(ctx) that fills white where the plate is IN FRONT of the hero.
import fs from 'node:fs';
import path from 'node:path';
import { launch } from './pw.mjs';
const [sceneDir, maskMod] = process.argv.slice(2).map(p => path.resolve(p));
const scene = JSON.parse(fs.readFileSync(path.join(sceneDir, 'scene.json'), 'utf8'));
const [W, H] = scene.size;
const plate = 'data:image/jpeg;base64,' + fs.readFileSync(path.join(sceneDir, scene.plate)).toString('base64');
const mask = fs.readFileSync(maskMod, 'utf8').replace(/export /g, '');
const b = await launch(); const p = await b.newPage();
const png = await p.evaluate(async ({ plate, mask, W, H }) => {
  // the mask module is our own traced geometry (tools/bridge3d), evaluated only in this throwaway page
  const drawFrontMask = new Function(mask + '; return drawFrontMask;')();
  const im = new Image(); im.src = plate; await im.decode();
  const m = document.createElement('canvas'); m.width = W; m.height = H; const mg = m.getContext('2d');
  mg.filter = 'blur(0.8px)'; drawFrontMask(mg);
  const c = document.createElement('canvas'); c.width = W; c.height = H; const g = c.getContext('2d');
  g.drawImage(im, 0, 0, W, H); g.globalCompositeOperation = 'destination-in'; g.drawImage(m, 0, 0);
  return c.toDataURL('image/png');
}, { plate, mask, W, H });
fs.writeFileSync(path.join(sceneDir, scene.front), Buffer.from(png.split(',')[1], 'base64'));
console.log('front ->', path.join(sceneDir, scene.front));
await b.close();
