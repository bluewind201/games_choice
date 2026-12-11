// Screenshot the 3D bridge prototype: full frames + 600x400 crops around the hero.
// usage: node shots.mjs <outDir> [htmlPath]
// Waits on rendered frames (not wall time) so it also works on slow software GL.
import fs from 'node:fs';
import path from 'node:path';
import { launch } from './pw.mjs';
const outDir = path.resolve(process.argv[2] || 'work/shots');
const html = path.resolve(process.argv[3] || "D:/Dev_project/Let's_Go_MiniGame/prototypes/web/bridge-hybrid-3d.html");
fs.mkdirSync(outDir, { recursive: true });
const browser = await launch();
const page = await browser.newPage({ viewport: { width: 1376, height: 768 } });
const errs = [];
page.on('console', m => { if ((m.type() === 'error' || m.type() === 'warning') && !/GL Driver Message|GPU stall/.test(m.text())) errs.push(m.type() + ': ' + m.text()); });
page.on('pageerror', e => errs.push('pageerror: ' + e.message));
await page.goto('file:///' + html.replace(/\\/g, '/'));
await page.waitForFunction(() => window.__ready, null, { timeout: 90000 });
const frames = async n => { const f0 = await page.evaluate(() => window.__frames || 0); await page.waitForFunction(x => (window.__frames || 0) >= x, f0 + n, { timeout: 180000 }); };
const set = o => page.evaluate(o => window.__game.set(o), o);
const play = { state: 'play', fall: 0, winT: 0, wind: 0, windT: 999, vel: 0, time: 30, tilt: 0, step: 0 };
async function shot(name) {
  await page.screenshot({ path: `${outDir}/${name}.png` });
  const [fx, fy] = await page.evaluate(() => window.__game.feet());
  const x = Math.max(0, Math.min(1376 - 600, Math.round(fx - 300))), y = Math.max(0, Math.min(768 - 400, Math.round(fy - 290)));
  await page.screenshot({ path: `${outDir}/${name}_crop.png`, clip: { x, y, width: 600, height: 400 } });
}
await set(play); await frames(20); await shot('1_start');
await set({ ...play, t: 0.42 }); await frames(15);
for (let i = 0; i < 2; i++) { await set({ step: 0.45, t: 0.42 + 0.028 * (i + 1) }); await frames(4); }
await shot('2_walk_mid');
await set({ ...play, t: 0.6 }); await frames(12);
for (let i = 0; i < 6; i++) { await set({ tilt: 0.88, vel: 0 }); await frames(2); }
await shot('3_big_tilt');
await set({ tilt: 1.05, vel: 0.5 }); await page.waitForFunction(() => window.__game.s.state === 'fall' && window.__game.s.fall > 0.35, null, { timeout: 60000 }); await shot('4_fall');
await set({ ...play, t: 0.9, msgT: 0.01 }); await frames(20); await shot('5_right_end');
await set({ ...play, t: 0.99 }); await page.waitForFunction(() => window.__game.s.winT > 0.9, null, { timeout: 60000 }); await shot('6_win');
console.log('errors/warnings:', errs.length ? '\n' + errs.join('\n') : 0);
await browser.close();
