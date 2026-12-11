// Build a single-file playable page from a scene kit + hero + equipment library.
// usage: node assemble.mjs [sceneId=kr_s2_rope_bridge] [out=prototypes/web/bridge-hybrid-3d.html]
// Inlines: scene.json, plate, front, hero.glb, equipment.json + equipment GLBs, bundled app (three r160, MIT).
import fs from 'node:fs';
import path from 'node:path';
import { execSync } from 'node:child_process';
const repo = "D:/Dev_project/Let's_Go_MiniGame";
const here = new URL('.', import.meta.url).pathname.replace(/^\/([A-Z]:)/, '$1');
const sceneId = process.argv[2] || 'kr_s2_rope_bridge';
const out = process.argv[3] || repo + '/prototypes/web/bridge-hybrid-3d.html';
const sceneDir = `${repo}/prototypes/web/scenes/${sceneId}`;
const eqDir = `${repo}/prototypes/web/equipment`;

execSync('npx esbuild app.js --bundle --format=iife --minify --target=es2020 --outfile=bundle.js', { cwd: here, stdio: 'inherit' });
const scene = JSON.parse(fs.readFileSync(`${sceneDir}/scene.json`, 'utf8'));
const dataUri = (p, mime) => `data:${mime};base64,${fs.readFileSync(p).toString('base64')}`;
const plate = dataUri(`${sceneDir}/${scene.plate}`, 'image/jpeg');
const front = dataUri(`${sceneDir}/${scene.front}`, 'image/png');
const hero = fs.readFileSync(here + '/hero.glb').toString('base64');
let equip = [], equipGlb = {};
if (fs.existsSync(`${eqDir}/equipment.json`)) {
  equip = JSON.parse(fs.readFileSync(`${eqDir}/equipment.json`, 'utf8')).items.filter(it => fs.existsSync(`${eqDir}/${it.glb}`));
  for (const it of equip) equipGlb[it.id] = fs.readFileSync(`${eqDir}/${it.glb}`).toString('base64');
}
const bundle = fs.readFileSync(here + '/bundle.js', 'utf8').replace(/<\/script/gi, '<\\/script');
const v1 = fs.readFileSync(repo + '/prototypes/web/bridge-hybrid.html', 'utf8');
const css = v1.match(/<style>([\s\S]*?)<\/style>/)[1]
  .replace('canvas{width:100%;height:100%;display:block;border-radius:6px}',
    '#plate,#gl{position:absolute;inset:0;width:100%;height:100%;display:block;border-radius:6px}#plate{object-fit:cover}#front{display:none}')
  + '#equip{position:absolute;left:2%;bottom:5%;display:flex;gap:8px}#equip button{background:var(--paper);border:none;border-radius:12px;padding:8px 12px;font:inherit;cursor:pointer;box-shadow:0 3px 0 rgba(0,0,0,.25);opacity:.6}#equip button.on{opacity:1;outline:2px solid var(--ink)}';
const js = s => JSON.stringify(s).replace(/</g, '\\u003c');
const html = `<!doctype html>
<html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>출렁다리 3D 점토 시제품</title>
<!-- three.js r160 (MIT, (c) 2010-2023 three.js authors) bundled inline -->
<style>${css}</style></head><body>
<div id="wrap"><div id="stage">
<img id="plate" alt="" src="${plate}">
<img id="front" alt="" src="${front}">
<canvas id="gl" width="${scene.size[0]}" height="${scene.size[1]}"></canvas>
<div class="hud"><span class="pill">♥♥♥♥♥</span><span class="pill" id="time">00:30</span><span class="pill">${scene.title}</span></div>
<div id="gauge"><b></b><i id="needle"></i></div>
<div id="msg">불러오는 중…</div>
<div id="keys"><button class="key" id="kz">Z<small>왼쪽</small></button><button class="key" id="kx">X<small>한 걸음</small></button><button class="key" id="kc">C<small>오른쪽</small></button></div>
<div id="equip"></div>
<button id="again">다시</button>
</div></div>
<script>window.__SCENE=${js(scene)};window.__EQUIP=${js(equip)};window.__EQUIP_GLB=${js(equipGlb)};window.__HERO_GLB="${hero}";</script>
<script>${bundle}</script>
</body></html>`;
fs.writeFileSync(out, html);
console.log(out, (fs.statSync(out).size / 1e6).toFixed(2), 'MB', 'equip', equip.map(e => e.id).join(',') || '-');
