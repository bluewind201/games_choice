// usage: node belly.mjs <out.png> '<json list of {glb, clip, t, label}>'
import fs from 'node:fs';
import { execFileSync } from 'node:child_process';
import { launch } from './pw.mjs';
const here = new URL('.', import.meta.url).pathname.replace(/^\/([A-Z]:)/, '$1');
const [out, list] = process.argv.slice(2);
const models = JSON.parse(fs.existsSync(list) ? fs.readFileSync(list, 'utf8').replace(/^\uFEFF/, '') : list).map(m => ({ ...m, b64: fs.readFileSync(m.glb).toString('base64') }));
execFileSync('npx', ['esbuild', 'belly-app.js', '--bundle', '--format=iife', '--minify', '--outfile=work/belly-bundle.js'], { cwd: here, stdio: 'inherit', shell: true });
const html = `<!doctype html><meta charset="utf-8"><body style="margin:0"><canvas id="c"></canvas><script>window.__BELLY=${JSON.stringify({ models })};</script><script>${fs.readFileSync(here + 'work/belly-bundle.js', 'utf8')}</script>`;
fs.writeFileSync(here + 'work/belly.html', html);
const b = await launch(); const p = await b.newPage({ viewport: { width: 600 * models.length, height: 360 } });
const errs = []; p.on('pageerror', e => errs.push(e.message));
await p.goto('file:///' + (here + 'work/belly.html').replace(/\\/g, '/'));
await p.waitForFunction(() => window.__ready, null, { timeout: 180000 });
await p.screenshot({ path: out });
console.log('belly', out, 'errors', errs.length ? errs : 0);
await b.close();
