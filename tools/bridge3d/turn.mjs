// Render front/side/back of hero.glb (+ equipment) to a PNG.
// usage: node turn.mjs <out.png> [turnJson] [glb]
//   turnJson e.g. '{"equip":["hat_bucket"],"cols":[0,90,180,270],"zoomHead":true,"pose":"walk","t":0.4}'
import fs from 'node:fs';
import { execFileSync } from 'node:child_process';
import { launch } from './pw.mjs';
const here = new URL('.', import.meta.url).pathname.replace(/^\/([A-Z]:)/, '$1');
const repo = "D:/Dev_project/Let's_Go_MiniGame", eqDir = repo + '/prototypes/web/equipment';
const [out, turnJson = '{}', glb = here + 'hero.glb'] = process.argv.slice(2);
const turn = JSON.parse(turnJson);
execFileSync(process.platform === 'win32' ? 'npx.cmd' : 'npx', ['esbuild', 'turn-app.js', '--bundle', '--format=iife', '--minify', '--outfile=work/turn-bundle.js'], { cwd: here, stdio: 'inherit', shell: process.platform === 'win32' });
const items = fs.existsSync(eqDir + '/equipment.json') ? JSON.parse(fs.readFileSync(eqDir + '/equipment.json', 'utf8')).items : [];
const glbs = {}; for (const it of items) if ((turn.equip || []).includes(it.id)) glbs[it.id] = fs.readFileSync(`${eqDir}/${it.glb}`).toString('base64');
const W = 500 * (turn.cols || [0, 90, 180]).length;
const html = `<!doctype html><meta charset="utf-8"><body style="margin:0"><canvas id="c"></canvas>
<script>window.__TURN=${JSON.stringify(turn)};window.__EQUIP=${JSON.stringify(items)};window.__EQUIP_GLB=${JSON.stringify(glbs)};window.__HERO_GLB="${fs.readFileSync(glb).toString('base64')}";</script><script>${fs.readFileSync(here + 'work/turn-bundle.js', 'utf8').replace(/<\/script/gi, '<\\/script')}</script>`;
fs.writeFileSync(here + 'work/turn.html', html);
const b = await launch(); const p = await b.newPage({ viewport: { width: W, height: 640 } });
const errs = []; p.on('pageerror', e => errs.push(e.message)); p.on('console', m => { if (m.type() === 'error' || m.type() === 'warning') errs.push(m.text()); });
await p.goto('file:///' + (here + 'work/turn.html').replace(/\\/g, '/'));
await p.waitForFunction(() => window.__ready, null, { timeout: 120000 });
await p.screenshot({ path: out });
console.log('turn', out, 'errors', errs.filter(e => !/GPU stall|GL Driver/.test(e)).length ? errs : 0);
await b.close();
