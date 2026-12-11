// Equipment check shots: 4 combos (none / hat / backpack / both) close-up on the bridge,
// plus both-equipped close-ups while walking, tilting, falling and jumping, plus a full frame.
// usage: node shots-equip.mjs <outDir>
import fs from 'node:fs';
import path from 'node:path';
import { launch } from './pw.mjs';
const outDir = path.resolve(process.argv[2] || 'work/eqshots');
fs.mkdirSync(outDir, { recursive: true });
const b = await launch();
const page = await b.newPage({ viewport: { width: 1376, height: 768 }, deviceScaleFactor: 1 }); page.setDefaultTimeout(180000);
const errs = [];
page.on('console', m => { if ((m.type() === 'error' || m.type() === 'warning') && !/GL Driver Message|GPU stall/.test(m.text())) errs.push(m.type() + ': ' + m.text()); });
page.on('pageerror', e => errs.push('pageerror: ' + e.message));
await page.goto("file:///D:/Dev_project/Let's_Go_MiniGame/prototypes/web/bridge-hybrid-3d.html");
await page.waitForFunction(() => window.__ready && document.querySelectorAll('#equip button').length >= 2, null, { timeout: 120000 });
const frames = async n => { const f0 = await page.evaluate(() => window.__frames || 0); await page.waitForFunction(x => (window.__frames || 0) >= x, f0 + n, { timeout: 240000 }); };
const set = o => page.evaluate(o => window.__game.set(o), o);
const eq = (hat, bag) => page.evaluate(([h, g]) => { window.__equip('hat_bucket', h); window.__equip('backpack_brown', g); }, [hat, bag]);
const play = { state: 'play', fall: 0, winT: 0, wind: 0, windT: 999, vel: 0, time: 30, tilt: 0, step: 0, msgT: 0.01 };
async function crop(name, w = 300, h = 260, up = 205) {
  const [fx, fy] = await page.evaluate(() => window.__game.feet());
  const x = Math.max(0, Math.min(1376 - w, Math.round(fx - w / 2))), y = Math.max(0, Math.min(768 - h, Math.round(fy - up)));
  await page.screenshot({ path: `${outDir}/${name}.png`, clip: { x, y, width: w, height: h } });
}
await set({ ...play, t: 0.45 }); await frames(20);
for (const [name, h, g] of [['eq_none', false, false], ['eq_hat', true, false], ['eq_bag', false, true], ['eq_both', true, true]]) { await eq(h, g); await frames(6); await crop(name); }
await page.screenshot({ path: `${outDir}/full_both.png` });
// motion checks with both equipped
await set({ ...play, t: 0.5 }); await frames(10);
for (let i = 0; i < 2; i++) { await set({ step: 0.45, t: 0.5 + 0.028 * (i + 1) }); await frames(3); }
await crop('mv_walk');
await set({ ...play, t: 0.6 }); await frames(8); for (let i = 0; i < 6; i++) { await set({ tilt: -0.9, vel: 0 }); await frames(2); } await crop('mv_tilt');
await set({ tilt: -1.05, vel: -0.5 }); await page.waitForFunction(() => window.__game.s.state === 'fall' && window.__game.s.fall > 0.3, null, { timeout: 60000 }); await crop('mv_fall', 360, 320, 230);
await set({ ...play, t: 0.99 }); await page.waitForFunction(() => window.__game.s.winT > 0.25, null, { timeout: 60000 }); await crop('mv_jump', 320, 300, 250);
console.log('errors/warnings:', errs.length ? '\n' + errs.join('\n') : 0);
await b.close();
