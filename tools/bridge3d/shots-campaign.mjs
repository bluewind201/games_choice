// Walk through kr-slice.html and capture each beat of the run. usage: node shots-campaign.mjs <outDir>
import fs from 'node:fs';
import path from 'node:path';
import { launch } from './pw.mjs';
const outDir = path.resolve(process.argv[2] || 'work/camp'); fs.mkdirSync(outDir, { recursive: true });
const b = await launch(); const page = await b.newPage({ viewport: { width: 1376, height: 768 } }); page.setDefaultTimeout(240000);
const errs = [];
page.on('console', m => { if ((m.type() === 'error' || m.type() === 'warning') && !/GL Driver Message|GPU stall|AudioContext/.test(m.text())) errs.push(m.type() + ': ' + m.text()); });
page.on('pageerror', e => errs.push('pageerror: ' + e.message));
await page.goto("file:///D:/Dev_project/Let's_Go_MiniGame/prototypes/web/kr-slice.html");
await page.waitForFunction(() => window.__kr && window.__bridgeReset && window.__frames > 3, null, { timeout: 240000 });
const frames = async n => { const f0 = await page.evaluate(() => window.__frames || 0); await page.waitForFunction(x => (window.__frames || 0) >= x, f0 + n); };
const ev = (fn, a) => page.evaluate(fn, a);
const shot = n => page.screenshot({ path: `${outDir}/${n}.png` });
await frames(6); await shot('01_title');
await page.click('#startBtn'); await frames(8); await shot('02_dialog_sunja');
// 1-1: skip dialog, freeze mid-demo
await ev(() => { const K = window.__kr; while (document.getElementById('dlg').style.display === 'flex') K.nextLine(); });
await ev(() => { const K = window.__kr, R = K.G.R; K.freeze(R.demo0 + R.beat + 0.02); });
await frames(10); await ev(() => window.__kr.gesture('sunja', 'clap')); await frames(12); await shot('03_clap_demo');
await ev(() => { const K = window.__kr; K.release('sunja'); const R = K.G.R; K.freeze(R.play0); K.press(R.pat[0]); K.freeze(R.play0 + R.beat + 0.11); K.press(R.pat[1]); K.gesture('kim', 'clap'); });
await frames(12); await ev(() => { const p = document.getElementById('p_pop'); p.textContent = '좋음'; p.className = 'pop good'; p.style.display = 'block'; }); await frames(2); await shot('04_clap_judge');
// finish 1-1 → result
await ev(() => { const K = window.__kr; K.release('kim'); K.G.score = 1950; K.G.counts = { perfect: 13, good: 5, miss: 0 }; K.finishGame(); });
await frames(6); await shot('05_clap_result');
// → 1-4 dialog → game
await page.click('#resNext'); await frames(6); await shot('06_pine_dialog');
await ev(() => { const K = window.__kr; while (document.getElementById('dlg').style.display === 'flex') K.nextLine(); });
await ev(() => { const K = window.__kr; K.freeze(K.G.t0 + 6); K.G.state = 'play'; for (let i = 0; i < 22; i++) K.press('zxc'[i % 3]); K.gesture('kim', 'pick'); });
await frames(12); await shot('07_pine_play');
await ev(() => { const K = window.__kr; K.release('kim'); K.press('c'); K.press('c'); }); await frames(8); await shot('08_pine_slip');
await ev(() => { const K = window.__kr; K.release('kim'); K.G.n = 38; K.G.state = 'done'; K.finishGame(); }); await frames(6); await shot('09_pine_result');
await page.click('#resNext'); await frames(4); await shot('10_spring');
await page.click('#springGo'); await page.waitForFunction(() => document.getElementById('bridgeScene').style.display === 'block'); await frames(10); await shot('11_bridge_dialog');
await ev(() => { while (document.getElementById('dlg').style.display === 'flex') window.__kr.nextLine(); window.__game.set({ t: 0.45, wind: 0, windT: 999, vel: 0, tilt: 0 }); });
await frames(20); await shot('12_bridge_play');
await ev(() => window.__game.set({ t: 0.99, tilt: 0, vel: 0 })); await page.waitForFunction(() => document.getElementById('endCard').style.display === 'flex', null, { timeout: 240000 }); await frames(4); await shot('13_end');
console.log('errors/warnings:', errs.length ? '\n' + errs.join('\n') : 0);
await b.close();
