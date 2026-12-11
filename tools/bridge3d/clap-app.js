// 1-1 박수 체조 (rhythm duel) on the kr_s1_pine_duel scene kit.
// 순자 할머니 shows a pattern ("하나 둘, 짝!"), the player repeats it: Z 박수 / X 발 구르기 / C 만세.
// 3 rounds: 4, 6, 8 beats, faster each round. Judgement: 완벽 / 좋음 / 놓침. 3 lives.
import { createStage, makeGestures } from './stage.js';

const SC = window.__SCENE;
const $ = id => document.getElementById(id);
const stage = createStage(SC, $('gl'), $('plate'), $('front'));
const { THREE } = stage;

// ---------- clock (real time; screenshot hooks can freeze it) ----------
let frozen = null, base = performance.now();
const now = () => frozen != null ? frozen : (performance.now() - base) / 1000;

// ---------- audio (WebAudio, generated, no files) ----------
let ac = null;
function audio() { if (!ac) { try { ac = new (window.AudioContext || window.webkitAudioContext)(); } catch (e) { ac = null; } } if (ac && ac.state === 'suspended') ac.resume(); return ac; }
function noise(dur) { const a = ac, b = a.createBuffer(1, Math.ceil(a.sampleRate * dur), a.sampleRate), d = b.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = (Math.random() * 2 - 1) * Math.pow(1 - i / d.length, 3); const s = a.createBufferSource(); s.buffer = b; return s; }
const SFX = {
  tick() { const a = audio(); if (!a) return; const o = a.createOscillator(), g = a.createGain(); o.type = 'square'; o.frequency.value = 1300; g.gain.setValueAtTime(0.12, a.currentTime); g.gain.exponentialRampToValueAtTime(0.001, a.currentTime + 0.05); o.connect(g).connect(a.destination); o.start(); o.stop(a.currentTime + 0.06); },
  clap() { const a = audio(); if (!a) return; const s = noise(0.09), f = a.createBiquadFilter(), g = a.createGain(); f.type = 'bandpass'; f.frequency.value = 1700; f.Q.value = 0.8; g.gain.value = 0.9; s.connect(f).connect(g).connect(a.destination); s.start(); },
  stomp() { const a = audio(); if (!a) return; const o = a.createOscillator(), g = a.createGain(), t = a.currentTime; o.type = 'sine'; o.frequency.setValueAtTime(110, t); o.frequency.exponentialRampToValueAtTime(45, t + 0.16); g.gain.setValueAtTime(0.9, t); g.gain.exponentialRampToValueAtTime(0.001, t + 0.2); o.connect(g).connect(a.destination); o.start(t); o.stop(t + 0.22); },
  hurray() { const a = audio(); if (!a) return; const o = a.createOscillator(), g = a.createGain(), t = a.currentTime; o.type = 'triangle'; o.frequency.setValueAtTime(420, t); o.frequency.exponentialRampToValueAtTime(980, t + 0.16); g.gain.setValueAtTime(0.25, t); g.gain.exponentialRampToValueAtTime(0.001, t + 0.22); o.connect(g).connect(a.destination); o.start(t); o.stop(t + 0.24); },
  good() { const a = audio(); if (!a) return; const o = a.createOscillator(), g = a.createGain(), t = a.currentTime; o.type = 'sine'; o.frequency.value = 1568; g.gain.setValueAtTime(0.08, t); g.gain.exponentialRampToValueAtTime(0.001, t + 0.12); o.connect(g).connect(a.destination); o.start(t); o.stop(t + 0.13); },
  miss() { const a = audio(); if (!a) return; const o = a.createOscillator(), g = a.createGain(), t = a.currentTime; o.type = 'sawtooth'; o.frequency.value = 140; g.gain.setValueAtTime(0.08, t); g.gain.exponentialRampToValueAtTime(0.001, t + 0.18); o.connect(g).connect(a.destination); o.start(t); o.stop(t + 0.2); },
};

// ---------- game data ----------
const MOVES = { z: { key: 'Z', name: '박수', call: '짝!', sfx: 'clap', g: 'clap' }, x: { key: 'X', name: '발 구르기', call: '쿵!', sfx: 'stomp', g: 'stomp' }, c: { key: 'C', name: '만세', call: '만세!', sfx: 'hurray', g: 'hurray' } };
const ROUNDS = [{ bpm: 88, n: 4, pool: 'zzx' }, { bpm: 100, n: 6, pool: 'zzxc' }, { bpm: 114, n: 8, pool: 'zxc' }];
const COUNT = ['하나', '둘'];
const WIN_PERFECT = 0.075, WIN_GOOD = 0.16;
let G = null;
function makePattern(r) {
  const p = []; for (let i = 0; i < r.n; i++) { let m; do { m = r.pool[Math.floor(Math.random() * r.pool.length)]; } while (i >= 2 && p[i - 1] === m && p[i - 2] === m); p.push(m); }
  if (!p.includes('z')) p[0] = 'z';
  return p;
}
function newGame() { G = { state: 'intro', round: 0, score: 0, lives: 3, counts: { perfect: 0, good: 0, miss: 0 }, R: null }; showIntro(); renderHud(); }
function startRound(i) {
  const r = ROUNDS[i], beat = 60 / r.bpm, t0 = now() + 0.6, pat = makePattern(r);
  // timeline (beats): 2 count-in, n demo, 2 count-in, n play
  const demo0 = t0 + 2 * beat, turn0 = demo0 + r.n * beat + beat, play0 = turn0 + 2 * beat;
  G.R = { i, r, beat, pat, t0, demo0, turn0, play0, end: play0 + (r.n - 1) * beat + WIN_GOOD + 0.25, judged: pat.map(() => null), fired: new Set() };
  G.state = 'round'; G.round = i; buildCues(); renderHud();
}

// ---------- actors ----------
let kim, sunja, gK, gS;
const ready = stage.ready.then(async () => {
  kim = await stage.addActor({ b64: window.__HERO_GLB, spot: SC.spots.hero, equip: ['backpack_brown'] });
  sunja = await stage.addActor({ b64: window.__NPC_GLB, spot: SC.spots.npc });
  gK = makeGestures(stage, kim, now); gS = makeGestures(stage, sunja, now);
  // lift the chin a little so faces read from the camera height
  for (const a of [kim, sunja]) a.post.unshift(x => { const h = x.bones.Head; if (h) stage.rotateBoneWorld(h, new THREE.Vector3(1, 0, 0).applyQuaternion(x.root.quaternion), -0.16); });
});

// ---------- UI ----------
function say(el, text, ms) { const b = $(el); b.textContent = text; b.style.display = text ? 'block' : 'none'; if (ms) { clearTimeout(b._t); b._t = setTimeout(() => (b.style.display = 'none'), ms); } }
function renderHud() {
  $('lives').textContent = '♥'.repeat(Math.max(0, G.lives)) + '♡'.repeat(3 - Math.max(0, G.lives));
  $('score').textContent = String(G.score).padStart(4, '0') + '점';
  $('round').textContent = G.state === 'intro' ? '1-1 박수 체조' : `라운드 ${G.round + 1}/3 · ${ROUNDS[G.round].n}박`;
}
function buildCues() {
  const box = $('cues'); box.innerHTML = '';
  G.R.pat.forEach((m, i) => { const d = document.createElement('div'); d.className = 'cue hidden k' + m; d.id = 'cue' + i; d.innerHTML = `<b>${MOVES[m].key}</b><small>${MOVES[m].name}</small>`; box.appendChild(d); });
  box.style.display = 'flex';
}
function showIntro() {
  $('cues').style.display = 'none'; $('result').style.display = 'none'; $('startPanel').style.display = 'flex';
  say('bubble', '젊은 사람이 나보다 앞서 가면 내 맨발 기록이 무너져!');
  say('call', '');
}
function judge(i, kind) {
  const R = G.R; if (R.judged[i]) return; R.judged[i] = kind; G.counts[kind]++;
  const el = $('cue' + i); el.classList.remove('now'); el.classList.add(kind);
  if (kind === 'perfect') { G.score += 100; say('pop', '완벽!', 520); SFX.good(); }
  else if (kind === 'good') { G.score += 50; say('pop', '좋음', 520); SFX.good(); }
  else { G.lives--; say('pop', '놓침', 620); SFX.miss(); }
  $('pop').className = 'pop ' + kind;
  renderHud();
  if (G.lives <= 0) { G.state = 'ending'; setTimeout(() => showResult(false), 900); }
}
function showResult(clear) {
  G.state = 'result'; $('cues').style.display = 'none'; $('pop').style.display = 'none';
  const c = G.counts, tot = c.perfect + c.good + c.miss, acc = tot ? Math.round((c.perfect + c.good * 0.5) / tot * 100) : 0;
  const grade = !clear ? '다음엔 꼭!' : acc >= 90 ? '체조왕' : acc >= 70 ? '박수 장인' : '체조 새내기';
  $('resTitle').textContent = clear ? '체조 완주!' : '숨이 찼다…';
  $('resScore').textContent = G.score + '점';
  $('resDetail').textContent = `완벽 ${c.perfect} · 좋음 ${c.good} · 놓침 ${c.miss} · 정확도 ${acc}%`;
  $('resGrade').textContent = grade;
  $('result').style.display = 'flex';
  say('bubble', clear ? (acc >= 70 ? '제법인데? 내 맨발 기록은… 아직 안전하겠지?' : '박자가 좀 엉성해도 끝까지 했네!') : '젊은 사람이 벌써 지쳤어? 약수 한 모금 하고 와!');
  say('call', '');
}

// ---------- input ----------
function press(k) {
  if (!G || G.state !== 'round' || !kim) return;
  const m = MOVES[k]; gK.trigger(m.g); SFX[m.sfx]();
  const R = G.R, t = now(); const el = $('k' + k); el.classList.add('on'); setTimeout(() => el.classList.remove('on'), 110);
  if (t < R.play0 - R.beat * 0.5) return;           // free practice before the turn
  // nearest open beat
  let best = -1, bd = 1e9; R.pat.forEach((_, i) => { if (R.judged[i]) return; const d = Math.abs(t - (R.play0 + i * R.beat)); if (d < bd) { bd = d; best = i; } });
  if (best < 0 || bd > R.beat * 0.5) return;
  judge(best, R.pat[best] !== k ? 'miss' : bd <= WIN_PERFECT ? 'perfect' : bd <= WIN_GOOD ? 'good' : 'miss');
}
addEventListener('keydown', e => { const k = e.key.toLowerCase(); if ('zxc'.includes(k) && k.length === 1 && !e.repeat) press(k); if ((k === 'enter' || k === ' ') && G && (G.state === 'intro' || G.state === 'result')) start(); });
for (const k of 'zxc') $('k' + k).addEventListener('pointerdown', e => { e.preventDefault(); press(k); });
function start() { audio(); G.score = 0; G.lives = 3; G.counts = { perfect: 0, good: 0, miss: 0 }; $('startPanel').style.display = 'none'; $('result').style.display = 'none'; say('bubble', '자, 잘 보고 따라 해! 하나 둘, 짝!', 1800); startRound(0); }
$('startBtn').onclick = start; $('againBtn').onclick = () => { newGame(); start(); };

// ---------- timeline ----------
function fireOnce(key, fn) { if (!G.R.fired.has(key)) { G.R.fired.add(key); fn(); } }
function step() {
  if (!G || G.state !== 'round') return;
  const R = G.R, t = now(), b = R.beat;
  // count-in before demo
  for (let i = 0; i < 2; i++) if (t >= R.t0 + i * b) fireOnce('c1' + i, () => { SFX.tick(); say('call', COUNT[i] + (i === 1 ? '!' : ',')); });
  // grandma demo
  R.pat.forEach((m, i) => { if (t >= R.demo0 + i * b) fireOnce('d' + i, () => { gS.trigger(MOVES[m].g); SFX[MOVES[m].sfx](); say('call', MOVES[m].call); const el = $('cue' + i); el.classList.remove('hidden'); el.classList.add('demo'); setTimeout(() => el.classList.remove('demo'), 260); }); });
  if (t >= R.demo0 + R.pat.length * b) fireOnce('bub', () => say('bubble', '자, 이제 너 차례!', 1600));
  // count-in before player's turn
  for (let i = 0; i < 2; i++) if (t >= R.turn0 + i * b) fireOnce('c2' + i, () => { SFX.tick(); say('call', COUNT[i] + (i === 1 ? '!' : ',')); });
  // player's turn: highlight current beat, auto-miss late beats
  R.pat.forEach((m, i) => {
    const tb = R.play0 + i * b;
    if (t >= tb - b * 0.45 && !R.judged[i]) { const el = $('cue' + i); if (!el.classList.contains('now')) { document.querySelectorAll('.cue.now').forEach(x => x.classList.remove('now')); el.classList.add('now'); } }
    if (t >= tb) fireOnce('p' + i, () => { say('call', ''); SFX.tick(); });
    if (!R.judged[i] && t > tb + WIN_GOOD + 0.02 && G.state === 'round') judge(i, 'miss');
  });
  if (G.state === 'round' && t >= R.end) {
    G.state = 'between';
    const last = R.i === ROUNDS.length - 1;
    say('bubble', last ? '끝까지 따라왔네?' : ['좋아, 조금 빨라진다!', '이번엔 더 길게 간다!'][R.i], 1400);
    setTimeout(() => { if (G.state !== 'between') return; if (last) showResult(true); else startRound(R.i + 1); }, 1500);
  }
}

// ---------- loop ----------
function placeBubbles() {
  const head = a => { const p = a.bones.Head.getWorldPosition(new THREE.Vector3()); p.y += a.scale * a.heroH * 0.32; return stage.projectPx(p); };
  const stageEl = $('stage'), sx = stageEl.clientWidth / stage.W, sy = stageEl.clientHeight / stage.H;
  if (sunja) { const [x, y] = head(sunja); for (const id of ['bubble']) { const b = $(id); b.style.left = (x * sx) + 'px'; b.style.top = (y * sy) + 'px'; } const [cx, cy] = head(sunja); $('call').style.left = (cx * sx) + 'px'; $('call').style.top = ((cy + 150) * sy) + 'px'; }
  if (kim) { const [x, y] = head(kim); $('pop').style.left = (x * sx) + 'px'; $('pop').style.top = ((y + 30) * sy) + 'px'; }
}
let last = performance.now();
function loop(t) {
  const dt = Math.min(0.05, (t - last) / 1000); last = t;
  step(); stage.update(dt); stage.render(); placeBubbles();
  window.__frames = (window.__frames || 0) + 1;
  requestAnimationFrame(loop);
}
ready.then(() => { newGame(); window.__ready = true; requestAnimationFrame(loop); }).catch(e => { console.error(e); say('bubble', '모델 로딩 실패'); });

// test hooks for automated screenshots (no effect unless called)
window.__stage = stage;
window.__clap = {
  get G() { return G; }, start, press, freeze(t) { frozen = t; }, unfreeze() { if (frozen != null) { base = performance.now() - frozen * 1000; frozen = null; } }, now,
  gesture(who, g) { (who === 'kim' ? gK : gS).trigger(g, 9999); }, release(who) { const x = who === 'kim' ? gK : gS; for (const k in x.w) x.trigger(k, -1); },
  judge, showResult, setPattern(p) { G.R.pat = p; G.R.judged = p.map(() => null); buildCues(); },
};
