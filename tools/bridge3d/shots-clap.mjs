// Screenshots of pine-duel-clap.html: intro line, grandma demo, judgement during play, result.
// Uses the frozen game clock so it works on slow software GL.  usage: node shots-clap.mjs <outDir>
import fs from 'node:fs';
import path from 'node:path';
import { launch } from './pw.mjs';
const outDir = path.resolve(process.argv[2] || 'work/clap'); fs.mkdirSync(outDir, { recursive: true });
const b = await launch(); const page = await b.newPage({ viewport: { width: 1376, height: 768 } }); page.setDefaultTimeout(180000);
const errs = [];
page.on('console', m => { if ((m.type() === 'error' || m.type() === 'warning') && !/GL Driver Message|GPU stall|AudioContext/.test(m.text())) errs.push(m.type() + ': ' + m.text()); });
page.on('pageerror', e => errs.push('pageerror: ' + e.message));
await page.goto("file:///D:/Dev_project/Let's_Go_MiniGame/prototypes/web/pine-duel-clap.html");
await page.waitForFunction(() => window.__ready, null, { timeout: 180000 });
const frames = async n => { const f0 = await page.evaluate(() => window.__frames || 0); await page.waitForFunction(x => (window.__frames || 0) >= x, f0 + n, { timeout: 240000 }); };
const ev = (fn, arg) => page.evaluate(fn, arg);
const shot = async (name, crop) => { await page.screenshot({ path: `${outDir}/${name}.png` }); if (crop) await page.screenshot({ path: `${outDir}/${name}_crop.png`, clip: crop }); };
const CROP = { x: 440, y: 230, width: 500, height: 360 };
const call = t => ev(t => { const c = document.getElementById('call'); c.textContent = t; c.style.display = t ? 'block' : 'none'; }, t);
await frames(15); await shot('1_intro', CROP);
// start, freeze at grandma's 3rd demo beat
await ev(() => { const C = window.__clap; C.start(); C.setPattern(['z', 'x', 'c', 'z']); const R = C.G.R; C.freeze(R.demo0 + 2 * R.beat + 0.02); });
await frames(4); await ev(() => window.__clap.gesture('sunja', 'hurray')); await call('만세!'); await frames(14); await shot('2_demo_hurray', CROP);
await ev(() => { window.__clap.release('sunja'); const R = window.__clap.G.R; window.__clap.freeze(R.demo0 + 0.02); window.__clap.gesture('sunja', 'clap'); }); await call('짝!');
await frames(14); await shot('2b_demo_clap', CROP);
await ev(() => { window.__clap.release('sunja'); const R = window.__clap.G.R; window.__clap.freeze(R.demo0 + R.beat + 0.02); window.__clap.gesture('sunja', 'stomp'); }); await call('쿵!');
await frames(14); await shot('2c_demo_stomp', CROP);
// player's turn: perfect clap on beat 0, good stomp on beat 1, then the hurray
await ev(() => { const C = window.__clap; C.release('sunja'); const R = C.G.R; C.freeze(R.play0); C.press('z'); C.freeze(R.play0 + R.beat + 0.12); C.press('x'); C.freeze(R.play0 + 2 * R.beat - 0.03); C.press('c'); C.gesture('kim', 'hurray'); }); await call('');
await frames(14); await ev(() => { const p = document.getElementById('pop'); p.textContent = '완벽!'; p.className = 'pop perfect'; p.style.display = 'block'; }); await frames(2); await shot('3_play_judge', CROP);
await ev(() => { const C = window.__clap; C.release('kim'); C.gesture('kim', 'clap'); });
await frames(12); await shot('3b_kim_clap', CROP);
await ev(() => { const C = window.__clap; C.release('kim'); C.G.score = 2350; C.G.counts = { perfect: 15, good: 3, miss: 0 }; C.showResult(true); });
await frames(8); await shot('4_result');
console.log('errors/warnings:', errs.length ? '\n' + errs.join('\n') : 0);
await b.close();
