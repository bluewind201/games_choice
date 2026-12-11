// 한국 산 체험판 (kr-slice): 1구간 솔숲 대결 무대 → 약수터 → 2구간 출렁다리, 목숨·포인트가 이어지는 한 판.
// This module drives the pine-duel scene (1-1 박수 체조, 1-4 솔방울 연타 줍기) and the campaign glue;
// the bridge scene is the existing app.js bundle, controlled through window.__camp.
// DOM ids of the pine scene are prefixed with "p_" so both scenes can live on one page.
import { createStage, makeGestures } from './stage.js';

const SC = window.__PINE_SCENE || window.__SCENE;
const $ = id => document.getElementById('p_' + id);
const $$ = id => document.getElementById(id);
const stage = createStage(SC, $('gl'), $('plate'), $('front'));
const { THREE } = stage;

// ---------- clock ----------
let frozen = null, base = performance.now();
const now = () => frozen != null ? frozen : (performance.now() - base) / 1000;

// ---------- audio (WebAudio only) ----------
let ac = null;
function audio() { if (!ac) { try { ac = new (window.AudioContext || window.webkitAudioContext)(); } catch (e) { ac = null; } } if (ac && ac.state === 'suspended') ac.resume(); return ac; }
function tone(type, f0, f1, dur, vol) { const a = audio(); if (!a) return; const o = a.createOscillator(), g = a.createGain(), t = a.currentTime; o.type = type; o.frequency.setValueAtTime(f0, t); if (f1) o.frequency.exponentialRampToValueAtTime(f1, t + dur * 0.8); g.gain.setValueAtTime(vol, t); g.gain.exponentialRampToValueAtTime(0.001, t + dur); o.connect(g).connect(a.destination); o.start(t); o.stop(t + dur + 0.02); }
function noise(dur, freq, vol) { const a = audio(); if (!a) return; const b = a.createBuffer(1, Math.ceil(a.sampleRate * dur), a.sampleRate), d = b.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = (Math.random() * 2 - 1) * Math.pow(1 - i / d.length, 3); const s = a.createBufferSource(), f = a.createBiquadFilter(), g = a.createGain(); s.buffer = b; f.type = 'bandpass'; f.frequency.value = freq; g.gain.value = vol; s.connect(f).connect(g).connect(a.destination); s.start(); }
const SFX = {
  tick: () => tone('square', 1300, 0, 0.05, 0.12), clap: () => noise(0.09, 1700, 0.9), stomp: () => tone('sine', 110, 45, 0.2, 0.9),
  hurray: () => tone('triangle', 420, 980, 0.22, 0.25), good: () => tone('sine', 1568, 0, 0.12, 0.08), miss: () => tone('sawtooth', 140, 0, 0.18, 0.08),
  pick: () => tone('triangle', 660 + Math.random() * 200, 0, 0.07, 0.12), slip: () => tone('sawtooth', 300, 120, 0.25, 0.1), fanfare: () => { [523, 659, 784, 1047].forEach((f, i) => setTimeout(() => tone('triangle', f, 0, 0.25, 0.15), i * 110)); },
};

// ---------- campaign state (shared with the bridge bundle via window.__camp) ----------
const STEPS = ['title', 'clap', 'pine', 'spring', 'bridge', 'end'];
const camp = window.__camp = { scene: 'pine', step: 'title', lives: 3, points: 0, log: [], bridge: null };
function hud() {
  const l = Math.max(0, camp.lives);
  $$('c_lives').textContent = '♥'.repeat(l) + '♡'.repeat(Math.max(0, 3 - l));
  $$('c_points').textContent = camp.points + 'P';
  $$('c_where').textContent = { title: '1구간 · 솔숲 둘레길', clap: '1구간 · 솔숲 대결', pine: '1구간 · 솔숲 대결', spring: '1구간 · 약수터 쉼터', bridge: '2구간 · 계곡 다리길', end: '2구간 · 계곡 다리길' }[camp.step];
}
function loseLife(retry) {
  camp.lives--; hud();
  if (camp.lives > 0) return false;
  // GDD 8-2: lives 0 → back to the last shelter, lose half of this stretch's points
  const lost = Math.floor(camp.points / 2); camp.points -= lost; camp.lives = 3; hud();
  dialog([['순자 할머니', '어이쿠, 숨 넘어가겠네! 약수터에서 숨 좀 고르고 와.'], ['', `목숨이 모두 떨어져 약수터 쉼터로 돌아갔다. 포인트 ${lost}P를 잃고 목숨이 다시 3개가 됐다.`]], retry);
  return true;
}
function showScene(which) {
  camp.scene = which;
  $$('pineScene').style.display = which === 'pine' ? 'block' : 'none';
  $$('bridgeScene').style.display = which === 'bridge' ? 'block' : 'none';
}

// ---------- dialog / story cards ----------
let dlgQ = [], dlgDone = null;
function dialog(lines, done) { dlgQ = lines.slice(); dlgDone = done; nextLine(); $$('dlg').style.display = 'flex'; }
function nextLine() {
  if (!dlgQ.length) { $$('dlg').style.display = 'none'; const d = dlgDone; dlgDone = null; d && d(); return; }
  const [who, text] = dlgQ.shift(); $$('dlgWho').textContent = who; $$('dlgWho').style.display = who ? 'inline-block' : 'none'; $$('dlgText').textContent = text;
}
$$('dlgNext').onclick = () => { audio(); nextLine(); };

// ---------- actors ----------
let kim, sunja, gK, gS;
const ready = stage.ready.then(async () => {
  kim = await stage.addActor({ b64: window.__HERO_GLB, spot: SC.spots.hero, equip: ['backpack_brown'] });
  sunja = await stage.addActor({ b64: window.__NPC_GLB, spot: SC.spots.npc });
  gK = makeGestures(stage, kim, now); gS = makeGestures(stage, sunja, now);
  for (const a of [kim, sunja]) a.post.unshift(x => { const h = x.bones.Head; if (h) stage.rotateBoneWorld(h, new THREE.Vector3(1, 0, 0).applyQuaternion(x.root.quaternion), -0.16); });
});

function say(el, text, ms) { const b = $(el); b.textContent = text; b.style.display = text ? 'block' : 'none'; clearTimeout(b._t); if (ms) b._t = setTimeout(() => (b.style.display = 'none'), ms); }

// =====================================================================
// 1-1 박수 체조
// =====================================================================
const MOVES = { z: { key: 'Z', name: '박수', call: '짝!', sfx: 'clap', g: 'clap' }, x: { key: 'X', name: '발 구르기', call: '쿵!', sfx: 'stomp', g: 'stomp' }, c: { key: 'C', name: '만세', call: '만세!', sfx: 'hurray', g: 'hurray' } };
const ROUNDS = [{ bpm: 88, n: 4, pool: 'zzx' }, { bpm: 100, n: 6, pool: 'zzxc' }, { bpm: 114, n: 8, pool: 'zxc' }];
const COUNT = ['하나', '둘'];
const WIN_PERFECT = 0.075, WIN_GOOD = 0.16;
let G = null;
function makePattern(r) { const p = []; for (let i = 0; i < r.n; i++) { let m; do { m = r.pool[Math.floor(Math.random() * r.pool.length)]; } while (i >= 2 && p[i - 1] === m && p[i - 2] === m); p.push(m); } if (!p.includes('z')) p[0] = 'z'; return p; }
function startClap() { G = { mode: 'clap', state: 'round', round: 0, score: 0, counts: { perfect: 0, good: 0, miss: 0 }, R: null }; $('keys').dataset.mode = 'clap'; setKeyLabels(['박수', '발 구르기', '만세']); startRound(0); }
function startRound(i) {
  const r = ROUNDS[i], beat = 60 / r.bpm, t0 = now() + 0.6, pat = makePattern(r);
  const demo0 = t0 + 2 * beat, turn0 = demo0 + r.n * beat + beat, play0 = turn0 + 2 * beat;
  G.R = { i, r, beat, pat, t0, demo0, turn0, play0, end: play0 + (r.n - 1) * beat + WIN_GOOD + 0.25, judged: pat.map(() => null), fired: new Set() };
  G.state = 'round'; G.round = i; buildCues(); $('game').textContent = `1-1 박수 체조 · 라운드 ${i + 1}/3 · ${r.n}박`;
}
function buildCues() {
  const box = $('cues'); box.replaceChildren();
  G.R.pat.forEach((m, i) => { const d = document.createElement('div'); d.className = 'cue hidden k' + m; d.id = 'p_cue' + i; const b = document.createElement('b'); b.textContent = MOVES[m].key; const s = document.createElement('small'); s.textContent = MOVES[m].name; d.append(b, s); box.appendChild(d); });
  box.style.display = 'flex';
}
function judge(i, kind) {
  const R = G.R; if (R.judged[i]) return; R.judged[i] = kind; G.counts[kind]++;
  const el = $('cue' + i); el.classList.remove('now'); el.classList.add(kind);
  popJudge(kind === 'perfect' ? '완벽!' : kind === 'good' ? '좋음' : '놓침', kind);
  if (kind === 'perfect') { G.score += 100; SFX.good(); } else if (kind === 'good') { G.score += 50; SFX.good(); } else { SFX.miss(); if (loseLife(() => startRound(G.round))) { G.state = 'paused'; $('cues').style.display = 'none'; } }
}
function popJudge(text, kind) { const p = $('pop'); p.textContent = text; p.className = 'pop ' + kind; say('pop', text, 560); }
function stepClap() {
  const R = G.R, t = now(), b = R.beat;
  const once = (k, fn) => { if (!R.fired.has(k)) { R.fired.add(k); fn(); } };
  for (let i = 0; i < 2; i++) if (t >= R.t0 + i * b) once('c1' + i, () => { SFX.tick(); say('call', COUNT[i] + (i ? '!' : ',')); });
  R.pat.forEach((m, i) => { if (t >= R.demo0 + i * b) once('d' + i, () => { gS.trigger(MOVES[m].g); SFX[MOVES[m].sfx](); say('call', MOVES[m].call); const el = $('cue' + i); el.classList.remove('hidden'); el.classList.add('demo'); setTimeout(() => el.classList.remove('demo'), 260); }); });
  if (t >= R.demo0 + R.pat.length * b) once('bub', () => say('bubble', '자, 이제 너 차례!', 1600));
  for (let i = 0; i < 2; i++) if (t >= R.turn0 + i * b) once('c2' + i, () => { SFX.tick(); say('call', COUNT[i] + (i ? '!' : ',')); });
  R.pat.forEach((m, i) => {
    const tb = R.play0 + i * b;
    if (t >= tb - b * 0.45 && !R.judged[i]) { const el = $('cue' + i); if (!el.classList.contains('now')) { document.querySelectorAll('#p_cues .cue.now').forEach(x => x.classList.remove('now')); el.classList.add('now'); } }
    if (t >= tb) once('p' + i, () => { say('call', ''); SFX.tick(); });
    if (!R.judged[i] && t > tb + WIN_GOOD + 0.02 && G.state === 'round') judge(i, 'miss');
  });
  if (G.state === 'round' && t >= R.end) {
    G.state = 'between'; const last = R.i === ROUNDS.length - 1;
    say('bubble', last ? '끝까지 따라왔네?' : ['좋아, 조금 빨라진다!', '이번엔 더 길게 간다!'][R.i], 1400);
    setTimeout(() => { if (G.state !== 'between') return; if (last) finishGame(); else startRound(R.i + 1); }, 1500);
  }
}

// =====================================================================
// 1-4 솔방울 연타 줍기 : alternate Z/X/C; pressing the same key twice slips
// =====================================================================
const PINE = { time: 15, goal: 36 };
function startPine() {
  G = { mode: 'pine', state: 'count', score: 0, n: 0, last: '', slipUntil: 0, t0: now() + 3, end: now() + 3 + PINE.time, fired: new Set(), slips: 0 };
  setKeyLabels(['줍기', '줍기', '줍기']); $('cues').style.display = 'none'; $('basket').style.display = 'flex'; updBasket();
  $('game').textContent = '1-4 솔방울 연타 줍기';
}
function updBasket() { $('bnum').textContent = `${G.n} / ${PINE.goal}`; $('bbar').style.width = Math.min(100, G.n / PINE.goal * 100) + '%'; const left = Math.max(0, G.end - Math.max(now(), G.t0)); $('btime').textContent = G.state === 'count' ? '' : left.toFixed(1) + '초'; }
function pressPine(k) {
  const t = now(); if (G.state !== 'play' || t < G.slipUntil) return;
  if (k === G.last) { G.slipUntil = t + 0.55; G.slips++; gK.trigger('slip', 0.5); SFX.slip(); popJudge('미끄러짐!', 'miss'); if (G.n > 0) G.n--; G.last = ''; updBasket(); return; }
  G.last = k; G.n++; gK.trigger('pick', 0.16); SFX.pick(); updBasket();
  if (G.n % 6 === 0) popJudge('+' + G.n, 'good');
}
function stepPine() {
  const t = now();
  const once = (key, fn) => { if (!G.fired.has(key)) { G.fired.add(key); fn(); } };
  if (G.state === 'count') { const c = Math.ceil(G.t0 - t); if (c >= 1 && c <= 3) once('c' + c, () => { SFX.tick(); say('call', String(c)); }); if (t >= G.t0) { G.state = 'play'; say('call', '시작!'); setTimeout(() => say('call', ''), 600); } }
  if (G.state === 'play') { updBasket(); if (Math.random() < 0.01) gS.trigger('clap', 0.2); if (t >= G.end) { G.state = 'done'; say('call', '그만!'); setTimeout(() => say('call', ''), 800); finishGame(); } }
}

// =====================================================================
// shared: input, results, flow
// =====================================================================
function setKeyLabels(l) { ['z', 'x', 'c'].forEach((k, i) => { $('k' + k).querySelector('small').textContent = l[i]; }); }
function press(k) {
  if (camp.scene !== 'pine' || !G || !kim) return;
  const el = $('k' + k); el.classList.add('on'); setTimeout(() => el.classList.remove('on'), 110);
  if (G.mode === 'pine') return pressPine(k);
  if (G.state !== 'round') return;
  const m = MOVES[k]; gK.trigger(m.g); SFX[m.sfx]();
  const R = G.R, t = now(); if (t < R.play0 - R.beat * 0.5) return;
  let best = -1, bd = 1e9; R.pat.forEach((_, i) => { if (R.judged[i]) return; const d = Math.abs(t - (R.play0 + i * R.beat)); if (d < bd) { bd = d; best = i; } });
  if (best < 0 || bd > R.beat * 0.5) return;
  judge(best, R.pat[best] !== k ? 'miss' : bd <= WIN_PERFECT ? 'perfect' : bd <= WIN_GOOD ? 'good' : 'miss');
}
addEventListener('keydown', e => { if (camp.scene !== 'pine') return; const k = e.key.toLowerCase(); if ('zxc'.includes(k) && k.length === 1 && !e.repeat) press(k); if ((k === 'enter' || k === ' ') && $$('dlg').style.display === 'flex') { e.preventDefault(); nextLine(); } });
for (const k of 'zxc') $('k' + k).addEventListener('pointerdown', e => { e.preventDefault(); press(k); });

function finishGame() {
  G.state = 'result'; $('cues').style.display = 'none'; $('pop').style.display = 'none';
  let title, detail, earned, clear, line;
  if (G.mode === 'clap') {
    const c = G.counts, tot = c.perfect + c.good + c.miss, acc = tot ? Math.round((c.perfect + c.good * 0.5) / tot * 100) : 0;
    clear = true; earned = Math.round(G.score / 10) + (acc >= 70 ? 40 : 0);
    title = '박수 체조 완주!'; detail = `완벽 ${c.perfect} · 좋음 ${c.good} · 놓침 ${c.miss} · 정확도 ${acc}%`;
    line = acc >= 70 ? '제법인데? 내 맨발 기록은… 아직 안전하겠지?' : '박자가 좀 엉성해도 끝까지 했네!';
    camp.log.push({ game: '1-1 박수 체조', result: `정확도 ${acc}%`, points: earned });
  } else {
    clear = G.n >= PINE.goal; earned = G.n * 3 + (clear ? 50 : 0);
    title = clear ? '바구니 가득!' : '조금 모자라…'; detail = `솔방울 ${G.n}개 (목표 ${PINE.goal}) · 미끄러짐 ${G.slips}번`;
    line = clear ? '어머, 손이 빠르네! 이건 산장 가서 팔아 먹어.' : '한 손만 쓰니까 미끄러지지! 번갈아 눌러 봐.';
    camp.log.push({ game: '1-4 솔방울 줍기', result: `${G.n}개`, points: earned });
  }
  camp.points += earned; hud();
  $('basket').style.display = 'none';
  $$('resTitle').textContent = title; $$('resScore').textContent = '+' + earned + 'P'; $$('resDetail').textContent = detail; say('bubble', line);
  $$('resNext').textContent = (G.mode === 'pine' && !clear) ? '다시 도전 (목숨 1 사용)' : '다음';
  $$('result').style.display = 'flex'; SFX.fanfare();
  $$('resNext').onclick = () => {
    $$('result').style.display = 'none'; say('bubble', '');
    if (G.mode === 'pine' && !clear) { if (!loseLife(() => go('pine'))) go('pine'); return; }
    go(G.mode === 'clap' ? 'pine' : 'spring');
  };
}

function go(step) {
  camp.step = step; hud();
  if (step === 'title') { showScene('pine'); $$('title').style.display = 'flex'; return; }
  if (step === 'clap') { showScene('pine'); dialog([['순자 할머니', '젊은 사람이 나보다 앞서 가면 내 맨발 기록이 무너져!'], ['순자 할머니', '나를 앞질러 가고 싶으면 내 박수 체조부터 따라 해 봐. 하나 둘, 짝!'], ['', 'Z 박수 · X 발 구르기 · C 만세. 할머니 시범을 보고 같은 박자로 따라 하자.']], startClap); return; }
  if (step === 'pine') { showScene('pine'); dialog([['순자 할머니', '체조했으니 이제 일 좀 하자. 솔방울을 이 바구니에 가득 채워 줘!'], ['순자 할머니', '한 손만 쓰면 미끄러져. Z·X·C를 번갈아 눌러야 빨리 줍는다!'], ['', `15초 안에 솔방울 ${PINE.goal}개. 같은 버튼을 두 번 연속 누르면 미끄러진다.`]], startPine); return; }
  if (step === 'spring') {
    const heal = camp.lives < 3 ? 1 : 0; camp.lives = Math.min(3, camp.lives + 1); hud();
    $$('springCard').style.display = 'flex';
    $$('springText').textContent = heal ? '시원한 약수 한 모금. 목숨이 1개 회복됐다.' : '시원한 약수 한 모금. 목숨이 가득 찬 채로 다음 구간으로!';
    $$('springGo').onclick = () => { $$('springCard').style.display = 'none'; go('bridge'); };
    return;
  }
  if (step === 'bridge') {
    showScene('bridge');
    camp.bridge = {
      onFall() { if (loseLife(() => window.__bridgeReset())) {} },
      onWin(p) { camp.points += p; camp.log.push({ game: '2-4 출렁다리 건너기', result: '건넘', points: p }); hud(); setTimeout(() => go('end'), 2200); },
    };
    if (window.__equip) window.__equip('hat_bucket', false);
    dialog([['', '2구간 계곡 다리길. 바람 부는 출렁다리 한가운데서 누가 셀카를 찍고 있다…'], ['', 'Z·C로 균형을 잡고 X로 한 걸음. 떨어지면 목숨 1개.']], () => { window.__bridgeReset(); });
    return;
  }
  if (step === 'end') {
    showScene('bridge');
    const list = $$('endList'); list.replaceChildren();
    for (const r of camp.log) { const li = document.createElement('li'); li.textContent = `${r.game} — ${r.result} · +${r.points}P`; list.appendChild(li); }
    $$('endPoints').textContent = camp.points + 'P';
    $$('endCard').style.display = 'flex'; SFX.fanfare();
  }
}
$$('startBtn').onclick = () => { audio(); $$('title').style.display = 'none'; go('clap'); };
$$('againBtn').onclick = () => { $$('endCard').style.display = 'none'; camp.lives = 3; camp.points = 0; camp.log = []; showScene('pine'); go('clap'); };

// ---------- loop ----------
function placeBubbles() {
  const head = a => { const p = a.bones.Head.getWorldPosition(new THREE.Vector3()); p.y += a.scale * a.heroH * 0.32; return stage.projectPx(p); };
  const st = $$('pineStage'), sx = st.clientWidth / stage.W, sy = st.clientHeight / stage.H;
  if (sunja) { const [x, y] = head(sunja); $('bubble').style.left = (x * sx) + 'px'; $('bubble').style.top = (y * sy) + 'px'; $('call').style.left = (x * sx) + 'px'; $('call').style.top = ((y + 150) * sy) + 'px'; }
  if (kim) { const [x, y] = head(kim); $('pop').style.left = (x * sx) + 'px'; $('pop').style.top = ((y + 30) * sy) + 'px'; }
}
let last = performance.now();
function loop(t) {
  const dt = Math.min(0.05, (t - last) / 1000); last = t;
  if (camp.scene === 'pine') {
    if (G && G.mode === 'clap' && G.state === 'round') stepClap();
    if (G && G.mode === 'pine') stepPine();
    stage.update(dt); stage.render(); placeBubbles();
  }
  window.__frames = (window.__frames || 0) + 1;
  requestAnimationFrame(loop);
}
ready.then(() => { hud(); go('title'); window.__ready = true; requestAnimationFrame(loop); }).catch(e => { console.error(e); });

// test hooks for screenshots (no effect unless called)
window.__stage = stage;
window.__kr = { camp, get G() { return G; }, go, press, freeze(t) { frozen = t; }, now, nextLine, finishGame, gesture(who, g) { (who === 'kim' ? gK : gS).trigger(g, 9999); }, release(who) { const x = who === 'kim' ? gK : gS; for (const k in x.w) x.trigger(k, -1); }, startClap, startPine };
