// Build prototypes/web/kr-slice.html: one continuous run through 1구간 솔숲 대결(1-1, 1-4) → 약수터 → 2구간 출렁다리(2-4),
// lives and points carried across. Two scene bundles share the page: pine-app.js (scene kit kr_s1_pine_duel) and app.js (kr_s2_rope_bridge).
import fs from 'node:fs';
import { execFileSync } from 'node:child_process';
const repo = "D:/Dev_project/Let's_Go_MiniGame";
const here = new URL('.', import.meta.url).pathname.replace(/^\/([A-Z]:)/, '$1');
const out = process.argv[2] || `${repo}/prototypes/web/kr-slice.html`;
const sc = id => `${repo}/prototypes/web/scenes/${id}`, eqDir = `${repo}/prototypes/web/equipment`;
const esb = (src, dst) => execFileSync('npx', ['esbuild', src, '--bundle', '--format=iife', '--minify', '--target=es2020', '--outfile=' + dst], { cwd: here, stdio: 'inherit', shell: true });
esb('pine-app.js', 'work/bundle-pine.js'); esb('app.js', 'work/bundle-bridge.js');
const pineScene = JSON.parse(fs.readFileSync(sc('kr_s1_pine_duel') + '/scene.json', 'utf8'));
const bridgeScene = JSON.parse(fs.readFileSync(sc('kr_s2_rope_bridge') + '/scene.json', 'utf8'));
const uri = (p, m) => `data:${m};base64,${fs.readFileSync(p).toString('base64')}`;
const items = JSON.parse(fs.readFileSync(`${eqDir}/equipment.json`, 'utf8')).items;
const glbs = Object.fromEntries(items.map(i => [i.id, fs.readFileSync(`${eqDir}/${i.glb}`).toString('base64')]));
const js = s => JSON.stringify(s).replace(/</g, '\\u003c');
const bundle = f => fs.readFileSync(here + f, 'utf8').replace(/<\/script/gi, '<\\/script');
const css = `
:root{--ink:#3a2a20;--paper:#fbf4e8;--z:#e2574c;--x:#f0b43c;--c:#3bb08f;--bg:#1d1712;--perfect:#2f9e6e;--good:#d9952b;--miss:#c4463b}
@media (prefers-color-scheme: dark){:root:not([data-theme="light"]){--bg:#1d1712}}
:root[data-theme="dark"]{--bg:#1d1712}
html,body{margin:0;height:100%;background:var(--bg);font-family:"Jua","Apple SD Gothic Neo","Malgun Gothic",sans-serif;color:var(--ink);overflow:hidden}
#app{position:relative;width:100%;height:100%;display:flex;align-items:center;justify-content:center}
#frame{position:relative;aspect-ratio:1376/768;width:min(100%,calc(100vh*1376/768))}
.scene{position:absolute;inset:0}
#wrap,#stage,#pineStage{position:absolute;inset:0}
#plate,#gl,#p_gl{position:absolute;inset:0;width:100%;height:100%;display:block;border-radius:6px}#plate,#front,#p_plate,#p_front{display:none}
.pill{background:var(--paper);border-radius:999px;padding:6px 14px;font-size:clamp(12px,1.4vw,18px);box-shadow:0 3px 0 rgba(0,0,0,.25)}
#chud{position:absolute;left:2%;top:3%;display:flex;gap:10px;align-items:center;z-index:5}#c_lives{color:#d0433a;letter-spacing:2px}
#bridgeScene .hud{left:auto;right:28%;top:3%}#bridgeScene .hud .pill:first-child,#bridgeScene .hud .pill:last-child{display:none}
.hud{position:absolute;display:flex;gap:10px}
#keys,#p_keys{position:absolute;left:50%;bottom:4%;transform:translateX(-50%);display:flex;gap:14px}
.key{width:clamp(48px,6.4vw,82px);height:clamp(48px,6.4vw,82px);border-radius:16px;border:none;color:#fff;font:inherit;font-size:clamp(18px,2.6vw,34px);box-shadow:0 5px 0 rgba(0,0,0,.35);cursor:pointer;display:flex;flex-direction:column;align-items:center;justify-content:center;line-height:1}
.key small{font-size:clamp(9px,.9vw,12px);opacity:.92;margin-top:3px}.key.on{transform:translateY(3px);box-shadow:0 2px 0 rgba(0,0,0,.35)}
#kz,#p_kz{background:var(--z)}#kx,#p_kx{background:var(--x)}#kc,#p_kc{background:var(--c)}
#msg{position:absolute;left:50%;top:14%;transform:translateX(-50%);background:var(--paper);padding:10px 20px;border-radius:14px;font-size:clamp(14px,1.8vw,24px);box-shadow:0 4px 0 rgba(0,0,0,.25);text-align:center;max-width:80%}
#gauge{position:absolute;right:3%;top:3%;width:22%;height:16px;background:rgba(251,244,232,.85);border-radius:10px;overflow:hidden;box-shadow:0 3px 0 rgba(0,0,0,.25)}
#gauge i{position:absolute;top:0;bottom:0;width:6px;margin-left:-3px;background:var(--ink);left:50%;border-radius:3px}#gauge b{position:absolute;top:0;bottom:0;left:32.5%;right:32.5%;background:rgba(59,176,143,.35)}
#again{position:absolute;right:3%;bottom:5%;background:var(--paper);border:none;border-radius:12px;padding:8px 14px;font:inherit;cursor:pointer;box-shadow:0 3px 0 rgba(0,0,0,.25)}
#equip{position:absolute;left:2%;bottom:5%;display:none}
#p_game{position:absolute;right:2%;top:3%}
.bub{position:absolute;transform:translate(-50%,-100%);background:var(--paper);padding:10px 16px;border-radius:16px;font-size:clamp(13px,1.6vw,22px);box-shadow:0 4px 0 rgba(0,0,0,.25);max-width:34%;text-align:center;display:none;pointer-events:none}
.bub:after{content:"";position:absolute;left:50%;bottom:-10px;margin-left:-8px;border:8px solid transparent;border-top-color:var(--paper);border-bottom:0}
#p_call{position:absolute;transform:translate(-50%,-50%);font-size:clamp(22px,3.6vw,52px);color:#fff;text-shadow:0 3px 0 rgba(0,0,0,.45),0 0 12px rgba(0,0,0,.25);display:none;pointer-events:none;white-space:nowrap}
.pop{position:absolute;transform:translate(-50%,-100%);font-size:clamp(18px,2.6vw,36px);color:#fff;padding:4px 14px;border-radius:12px;display:none;pointer-events:none;box-shadow:0 3px 0 rgba(0,0,0,.3)}
.pop.perfect{background:var(--perfect)}.pop.good{background:var(--good)}.pop.miss{background:var(--miss)}
#p_cues{position:absolute;left:50%;top:15%;transform:translateX(-50%);display:none;gap:8px}
.cue{width:clamp(38px,4.6vw,62px);height:clamp(38px,4.6vw,62px);border-radius:14px;background:var(--paper);display:flex;flex-direction:column;align-items:center;justify-content:center;box-shadow:0 3px 0 rgba(0,0,0,.25);border:3px solid transparent;transition:transform .08s}
.cue b{font-size:clamp(14px,1.8vw,24px);line-height:1}.cue small{font-size:clamp(8px,.8vw,11px)}
.cue.kz b{color:var(--z)}.cue.kx b{color:#b97d10}.cue.kc b{color:var(--c)}
.cue.hidden{opacity:.35}.cue.hidden b,.cue.hidden small{visibility:hidden}.cue.demo{transform:scale(1.18)}.cue.now{border-color:var(--ink);transform:scale(1.12)}
.cue.perfect,.cue.good,.cue.miss{color:#fff}.cue.perfect{background:var(--perfect)}.cue.good{background:var(--good)}.cue.miss{background:var(--miss)}.cue.perfect b,.cue.good b,.cue.miss b{color:#fff}
#p_basket{position:absolute;left:50%;top:14%;transform:translateX(-50%);display:none;flex-direction:column;align-items:center;gap:6px;background:var(--paper);border-radius:16px;padding:10px 18px;box-shadow:0 4px 0 rgba(0,0,0,.25);min-width:240px}
#p_bnum{font-size:clamp(18px,2.4vw,30px)}#p_btrack{width:100%;height:12px;background:#e8dcc8;border-radius:8px;overflow:hidden}#p_bbar{height:100%;width:0;background:#8a5a2b}#p_btime{font-size:clamp(12px,1.3vw,16px);opacity:.8}
.panel{position:absolute;inset:0;display:none;align-items:center;justify-content:center;z-index:10}
.card{background:var(--paper);border-radius:20px;padding:20px 28px;text-align:center;box-shadow:0 6px 0 rgba(0,0,0,.3);min-width:min(320px,70%);max-width:80%}
.card h2{margin:0 0 6px;font-size:clamp(20px,2.6vw,34px)}.card p{margin:6px 0;font-size:clamp(13px,1.4vw,18px)}
.card button{margin-top:12px;font:inherit;font-size:clamp(14px,1.6vw,20px);border:none;border-radius:12px;padding:10px 22px;background:var(--ink);color:var(--paper);cursor:pointer;box-shadow:0 4px 0 rgba(0,0,0,.3)}
#result{align-items:flex-start;padding-top:2.5%}#resScore{font-size:clamp(26px,3.6vw,48px)}
#title{background:rgba(29,23,18,.35)}#title h1{margin:0;font-size:clamp(26px,4vw,56px)}
#dlg{align-items:flex-start;padding-top:9%;pointer-events:none}#dlg .card{pointer-events:auto;text-align:left;min-width:min(560px,80%)}
#dlgWho{display:inline-block;background:var(--ink);color:var(--paper);border-radius:999px;padding:2px 12px;font-size:clamp(12px,1.3vw,16px);margin-bottom:6px}
#dlgText{font-size:clamp(15px,1.8vw,24px);margin:4px 0}#dlg button{float:right;margin-top:6px}
#endCard ul{text-align:left;margin:8px 0;padding-left:20px;font-size:clamp(13px,1.4vw,18px)}#endPoints{font-size:clamp(26px,3.6vw,48px)}
`;
const html = `<!doctype html>
<html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>렛츠고 체험판</title>
<!-- three.js r160 (MIT, (c) 2010-2023 three.js authors) bundled inline -->
<style>${css}</style></head><body>
<div id="app"><div id="frame">
<div class="scene" id="pineScene"><div id="pineStage">
  <img id="p_plate" alt="" src="${uri(sc('kr_s1_pine_duel') + '/' + pineScene.plate, 'image/jpeg')}">
  <img id="p_front" alt="" src="${uri(sc('kr_s1_pine_duel') + '/' + pineScene.front, 'image/png')}">
  <canvas id="p_gl" width="1376" height="768"></canvas>
  <span class="pill" id="p_game">1구간 · 솔숲 대결</span>
  <div id="p_cues"></div>
  <div id="p_basket"><div id="p_bnum">0 / 36</div><div id="p_btrack"><div id="p_bbar"></div></div><div id="p_btime"></div></div>
  <div class="bub" id="p_bubble"></div><div id="p_call"></div><div class="pop" id="p_pop"></div>
  <div id="p_keys"><button class="key" id="p_kz">Z<small>박수</small></button><button class="key" id="p_kx">X<small>발 구르기</small></button><button class="key" id="p_kc">C<small>만세</small></button></div>
</div></div>
<div class="scene" id="bridgeScene" style="display:none"><div id="wrap"><div id="stage">
  <img id="plate" alt="" src="${uri(sc('kr_s2_rope_bridge') + '/' + bridgeScene.plate, 'image/jpeg')}">
  <img id="front" alt="" src="${uri(sc('kr_s2_rope_bridge') + '/' + bridgeScene.front, 'image/png')}">
  <canvas id="gl" width="1376" height="768"></canvas>
  <div class="hud"><span class="pill">♥</span><span class="pill" id="time">00:30</span><span class="pill">-</span></div>
  <div id="gauge"><b></b><i id="needle"></i></div>
  <div id="msg">불러오는 중…</div>
  <div id="keys"><button class="key" id="kz">Z<small>왼쪽</small></button><button class="key" id="kx">X<small>한 걸음</small></button><button class="key" id="kc">C<small>오른쪽</small></button></div>
  <div id="equip"></div><button id="again">다시</button>
</div></div></div>
<div id="chud"><span class="pill" id="c_lives">♥♥♥</span><span class="pill" id="c_points">0P</span><span class="pill" id="c_where">1구간</span></div>
<div class="panel" id="title" style="display:flex"><div class="card"><h1>렛츠고! 정상까지</h1><p>한국 산 체험판 · 1구간 솔숲 → 약수터 → 2구간 출렁다리</p><p>Z · X · C 세 버튼으로 해요</p><button id="startBtn">시작</button></div></div>
<div class="panel" id="dlg"><div class="card"><span id="dlgWho"></span><p id="dlgText"></p><button id="dlgNext">다음 ▶</button></div></div>
<div class="panel" id="result"><div class="card"><h2 id="resTitle"></h2><div id="resScore"></div><p id="resDetail"></p><button id="resNext">다음</button></div></div>
<div class="panel" id="springCard"><div class="card"><h2>약수터 쉼터</h2><p id="springText"></p><button id="springGo">계곡 다리길로 ▶</button></div></div>
<div class="panel" id="endCard"><div class="card"><h2>2구간 출렁다리까지 완주!</h2><div id="endPoints"></div><ul id="endList"></ul><p>다음: 계곡 대결 무대 (나무꾼 아저씨·선녀 언니) — 준비 중</p><button id="againBtn">처음부터 다시</button></div></div>
</div></div>
<script>window.__PINE_SCENE=${js(pineScene)};window.__SCENE=${js(bridgeScene)};window.__EQUIP=${js(items)};window.__EQUIP_GLB=${js(glbs)};window.__HERO_GLB="${fs.readFileSync(here + 'hero.glb').toString('base64')}";window.__NPC_GLB="${fs.readFileSync(here + 'npc_sunja.glb').toString('base64')}";window.__camp={scene:'pine'};</script>
<script>${bundle('work/bundle-pine.js')}</script>
<script>${bundle('work/bundle-bridge.js')}</script>
</body></html>`;
fs.writeFileSync(out, html);
console.log(out, (fs.statSync(out).size / 1e6).toFixed(2), 'MB');
