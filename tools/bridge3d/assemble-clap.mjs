// Build prototypes/web/pine-duel-clap.html: scene kit kr_s1_pine_duel + 김대리 + 순자 할머니 + 1-1 박수 체조.
// usage: node assemble-clap.mjs
import fs from 'node:fs';
import { execFileSync } from 'node:child_process';
const repo = "D:/Dev_project/Let's_Go_MiniGame";
const here = new URL('.', import.meta.url).pathname.replace(/^\/([A-Z]:)/, '$1');
const sceneDir = `${repo}/prototypes/web/scenes/kr_s1_pine_duel`, eqDir = `${repo}/prototypes/web/equipment`;
const out = `${repo}/prototypes/web/pine-duel-clap.html`;
execFileSync('npx', ['esbuild', 'clap-app.js', '--bundle', '--format=iife', '--minify', '--target=es2020', '--outfile=work/bundle-clap.js'], { cwd: here, stdio: 'inherit', shell: true });
const scene = JSON.parse(fs.readFileSync(`${sceneDir}/scene.json`, 'utf8'));
const uri = (p, m) => `data:${m};base64,${fs.readFileSync(p).toString('base64')}`;
const items = JSON.parse(fs.readFileSync(`${eqDir}/equipment.json`, 'utf8')).items.filter(i => i.id === 'backpack_brown');
const glbs = Object.fromEntries(items.map(i => [i.id, fs.readFileSync(`${eqDir}/${i.glb}`).toString('base64')]));
const js = s => JSON.stringify(s).replace(/</g, '\\u003c');
const bundle = fs.readFileSync(here + 'work/bundle-clap.js', 'utf8').replace(/<\/script/gi, '<\\/script');
const css = `
:root{--ink:#3a2a20;--paper:#fbf4e8;--z:#e2574c;--x:#f0b43c;--c:#3bb08f;--bg:#1d1712;--perfect:#2f9e6e;--good:#d9952b;--miss:#c4463b}
@media (prefers-color-scheme: dark){:root:not([data-theme="light"]){--bg:#1d1712}}
:root[data-theme="dark"]{--bg:#1d1712}
html,body{margin:0;height:100%;background:var(--bg);font-family:"Jua","Apple SD Gothic Neo","Malgun Gothic",sans-serif;color:var(--ink);overflow:hidden}
#wrap{position:relative;width:100%;height:100%;display:flex;align-items:center;justify-content:center}
#stage{position:relative;aspect-ratio:1376/768;width:min(100%,calc(100vh*1376/768))}
#plate,#gl{position:absolute;inset:0;width:100%;height:100%;display:block;border-radius:6px}#plate,#front{display:none}
.hud{position:absolute;left:2%;top:3%;display:flex;gap:10px;align-items:center}
.pill{background:var(--paper);border-radius:999px;padding:6px 14px;font-size:clamp(12px,1.4vw,18px);box-shadow:0 3px 0 rgba(0,0,0,.25)}
#lives{color:#d0433a;letter-spacing:2px}
.bub{position:absolute;transform:translate(-50%,-100%);background:var(--paper);padding:10px 16px;border-radius:16px;font-size:clamp(13px,1.6vw,22px);box-shadow:0 4px 0 rgba(0,0,0,.25);max-width:34%;text-align:center;display:none;pointer-events:none}
.bub:after{content:"";position:absolute;left:50%;bottom:-10px;margin-left:-8px;border:8px solid transparent;border-top-color:var(--paper);border-bottom:0}
#call{position:absolute;transform:translate(-50%,-50%);font-size:clamp(22px,3.6vw,52px);color:#fff;text-shadow:0 3px 0 rgba(0,0,0,.45),0 0 12px rgba(0,0,0,.25);display:none;pointer-events:none;white-space:nowrap}
.pop{position:absolute;transform:translate(-50%,-100%);font-size:clamp(18px,2.6vw,36px);color:#fff;padding:4px 14px;border-radius:12px;display:none;pointer-events:none;box-shadow:0 3px 0 rgba(0,0,0,.3)}
.pop.perfect{background:var(--perfect)}.pop.good{background:var(--good)}.pop.miss{background:var(--miss)}
#cues{position:absolute;left:50%;top:15%;transform:translateX(-50%);display:none;gap:8px}
.cue{width:clamp(38px,4.6vw,62px);height:clamp(38px,4.6vw,62px);border-radius:14px;background:var(--paper);display:flex;flex-direction:column;align-items:center;justify-content:center;box-shadow:0 3px 0 rgba(0,0,0,.25);border:3px solid transparent;transition:transform .08s}
.cue b{font-size:clamp(14px,1.8vw,24px);line-height:1}.cue small{font-size:clamp(8px,.8vw,11px)}
.cue.kz b{color:var(--z)}.cue.kx b{color:#b97d10}.cue.kc b{color:var(--c)}
.cue.hidden{opacity:.35}.cue.hidden b,.cue.hidden small{visibility:hidden}
.cue.demo{transform:scale(1.18)}.cue.now{border-color:var(--ink);transform:scale(1.12)}
.cue.perfect{background:var(--perfect);color:#fff}.cue.good{background:var(--good);color:#fff}.cue.miss{background:var(--miss);color:#fff}
.cue.perfect b,.cue.good b,.cue.miss b{color:#fff}
#keys{position:absolute;left:50%;bottom:4%;transform:translateX(-50%);display:flex;gap:14px}
.key{width:clamp(48px,6.4vw,82px);height:clamp(48px,6.4vw,82px);border-radius:16px;border:none;color:#fff;font:inherit;font-size:clamp(18px,2.6vw,34px);box-shadow:0 5px 0 rgba(0,0,0,.35);cursor:pointer;display:flex;flex-direction:column;align-items:center;justify-content:center;line-height:1}
.key small{font-size:clamp(9px,.9vw,12px);opacity:.92;margin-top:3px}.key.on{transform:translateY(3px);box-shadow:0 2px 0 rgba(0,0,0,.35)}
#kz{background:var(--z)}#kx{background:var(--x)}#kc{background:var(--c)}
.panel{position:absolute;inset:0;display:none;align-items:center;justify-content:center;background:rgba(29,23,18,.28);border-radius:6px}
.card{background:var(--paper);border-radius:20px;padding:22px 30px;text-align:center;box-shadow:0 6px 0 rgba(0,0,0,.3);min-width:min(320px,70%)}
.card h2{margin:0 0 6px;font-size:clamp(20px,2.6vw,34px)}.card p{margin:6px 0;font-size:clamp(13px,1.4vw,18px)}
.card button{margin-top:12px;font:inherit;font-size:clamp(14px,1.6vw,20px);border:none;border-radius:12px;padding:10px 22px;background:var(--ink);color:var(--paper);cursor:pointer;box-shadow:0 4px 0 rgba(0,0,0,.3)}
#startPanel,#result{align-items:flex-start;padding-top:2.5%;background:none}#result .card{padding:14px 26px}#resScore{margin:0!important}
#resScore{font-size:clamp(28px,4vw,54px);margin:4px 0}#resGrade{display:inline-block;background:#f0b43c;color:#fff;border-radius:999px;padding:4px 14px}
`;
const html = `<!doctype html>
<html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>솔숲 박수 체조</title>
<!-- three.js r160 (MIT, (c) 2010-2023 three.js authors) bundled inline -->
<style>${css}</style></head><body>
<div id="wrap"><div id="stage">
<img id="plate" alt="" src="${uri(`${sceneDir}/${scene.plate}`, 'image/jpeg')}">
<img id="front" alt="" src="${uri(`${sceneDir}/${scene.front}`, 'image/png')}">
<canvas id="gl" width="${scene.size[0]}" height="${scene.size[1]}"></canvas>
<div class="hud"><span class="pill" id="lives">♥♥♥</span><span class="pill" id="score">0000점</span><span class="pill" id="round">1-1 박수 체조</span></div>
<div id="cues"></div>
<div class="bub" id="bubble"></div><div id="call"></div><div class="pop" id="pop"></div>
<div id="keys"><button class="key" id="kz">Z<small>박수</small></button><button class="key" id="kx">X<small>발 구르기</small></button><button class="key" id="kc">C<small>만세</small></button></div>
<div class="panel" id="startPanel"><div class="card"><h2>1-1 박수 체조</h2><p>할머니 시범을 보고 박자에 맞춰 따라 하기</p><p>Z 박수 · X 발 구르기 · C 만세</p><button id="startBtn">시작</button></div></div>
<div class="panel" id="result"><div class="card"><h2 id="resTitle">결과</h2><div id="resScore">0점</div><p id="resDetail"></p><span id="resGrade"></span><br><button id="againBtn">다시 하기</button></div></div>
</div></div>
<script>window.__SCENE=${js(scene)};window.__EQUIP=${js(items)};window.__EQUIP_GLB=${js(glbs)};window.__HERO_GLB="${fs.readFileSync(here + 'hero.glb').toString('base64')}";window.__NPC_GLB="${fs.readFileSync(here + 'npc_sunja.glb').toString('base64')}";</script>
<script>${bundle}</script>
</body></html>`;
fs.writeFileSync(out, html);
console.log(out, (fs.statSync(out).size / 1e6).toFixed(2), 'MB');
