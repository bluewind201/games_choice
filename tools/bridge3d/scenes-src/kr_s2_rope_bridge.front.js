// Scene kit source for kr_s2_rope_bridge: hand-traced FRONT occluder of the plate (1376x768 plate pixels).
// Build front.png with: node make-front.mjs ../../prototypes/web/scenes/kr_s2_rope_bridge scenes-src/kr_s2_rope_bridge.front.js
// The feet path and plank band live in scene.json.
// Front railing = the LOWER rope + the ties that hang from it down to the front plank edge + the two front posts.
// The upper rope and its ties end at the back plank edge, so they stay behind the character.
export const FRONT_ROPE = { pts: [[344,270],[350,272],[375,281],[400,290],[425,297],[450,302],[475,307],[500,310],[540,316],[600,317],[650,319],[700,319],[750,314],[790,309],[830,301],[877,292],[915,282],[952,272],[990,260],[1027,248],[1065,234],[1092,224]], w0: 6.5, w1: 5 };
export const FRONT_TIES = [
  [[427,286],[428,364]], [[531,307],[532,378]], [[655,316],[656,385]],
  [[771,308],[772,371]], [[882,289],[884,354]], [[990,253],[991,320]],
];
export const TIE_W = 5.5;
export const FRONT_POSTS = [
  [[322,254],[346,253],[347,344],[356,350],[354,360],[320,362],[314,352],[322,344]],
  [[1093,206],[1113,204],[1114,292],[1120,298],[1118,308],[1088,308],[1086,298],[1092,292]],
];

export function drawFrontMask(g, scale = 1) {
  g.save(); g.scale(scale, scale);
  g.strokeStyle = '#fff'; g.fillStyle = '#fff'; g.lineCap = 'round'; g.lineJoin = 'round';
  const r = FRONT_ROPE.pts;
  for (let i = 0; i < r.length - 1; i++) {
    const u = i / (r.length - 2); g.lineWidth = FRONT_ROPE.w0 + (FRONT_ROPE.w1 - FRONT_ROPE.w0) * u;
    g.beginPath(); g.moveTo(...r[i]); g.lineTo(...r[i + 1]); g.stroke();
  }
  g.lineWidth = TIE_W;
  for (const [a, b] of FRONT_TIES) { g.beginPath(); g.moveTo(...a); g.lineTo(...b); g.stroke(); }
  for (const poly of FRONT_POSTS) { g.beginPath(); poly.forEach((p, i) => i ? g.lineTo(...p) : g.moveTo(...p)); g.closePath(); g.fill(); }
  g.restore();
}
