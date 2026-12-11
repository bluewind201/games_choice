// Scene kit source for kr_s1_pine_duel: FRONT occluder of the plate (1376x768 plate pixels).
// Only things nearer to the camera than the two actors: the big foreground pine on the left, the right tree trunk,
// and the low leaves/rocks along the bottom edge. The clearing where the actors stand stays empty.
// Build: node make-front.mjs ../../prototypes/web/scenes/kr_s1_pine_duel scenes-src/kr_s1_pine_duel.front.js
export const FRONT_POLYS = [
  // left foreground pine (needle mass + trunk), from the left edge
  [[0, 250], [70, 300], [150, 380], [215, 470], [260, 560], [290, 640], [330, 700], [360, 768], [0, 768]],
  // right foreground trunk + its low branch
  [[1268, 150], [1300, 120], [1376, 90], [1376, 768], [1226, 768], [1238, 640], [1250, 520], [1262, 400], [1180, 395], [1190, 375], [1265, 360]],
  // bottom-right rocks / leaves
  [[880, 768], [905, 720], [960, 690], [1040, 650], [1110, 600], [1170, 600], [1226, 640], [1226, 768]],
];
export function drawFrontMask(g) {
  g.fillStyle = '#fff';
  for (const poly of FRONT_POLYS) { g.beginPath(); poly.forEach((p, i) => i ? g.lineTo(...p) : g.moveTo(...p)); g.closePath(); g.fill(); }
}
