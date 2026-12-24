'use strict';

// The sawmill: an open shed with the saw bay on its left side and a plank wall with the saw sign and stacked boards
// on its right. Level 1 has a lean-to roof. Level 2 has a gable roof, a loft vent and a log pile. Level 3 has a
// metal roof, a metal saw and a hoist beam with a hook.
//
// The saw bay is the part of the picture that moves while the sawmill works. In it stand a drive wheel with a crank
// pin, a rod from the pin to the saw frame, the guides, the saw frame with its blade, the log on the bench and the
// dust pile under it.

const {Canvas, numbers} = require('./canvas.cjs');
const {
  P, RAMPS, beam, boardStack, eaveShadow, groundShadow, logPile, planks, post, roof, shade, sign, signSize, stamp,
} = require('./pieces.cjs');

const W = RAMPS.wood, M = RAMPS.metal, F = RAMPS.fresh, S = RAMPS.stone;
const box = (x, y, w, h) => ({x, y, w, h});

// One pass through the working frames is one turn of the drive wheel and one stroke of the saw down and up.
const WORKING_FRAMES = 8;

// The sizes of the sawmill by level: the picture, the left edge of the body, the saw bay and the height of the log.
const SAWMILLS = [
  {size: [54, 40], body: 1, bay: box(4, 10, 26, 30), log: 6},
  {size: [58, 46], body: 1, bay: box(4, 14, 28, 32), log: 6},
  {size: [58, 56], body: 3, bay: box(6, 22, 28, 34), log: 7},
];

// The way of the saw frame from its highest to its lowest place, in sheet pixels.
function stroke(level) {
  const {bay, log} = SAWMILLS[level - 1];
  return bay.h - 9 - log - 3;
}

// The dust in the air above the log, by working frame, as [across, up] from the place where the blade enters the
// log: nothing at the top of the stroke, a spray that widens while the blade comes down, and dust that sinks and
// lies on the log while the blade goes up.
const SPRAY = [
  [],
  [[-1, 1], [2, 2]],
  [[-2, 2], [2, 3], [-1, 4], [3, 1], [-3, 1]],
  [[-3, 3], [3, 4], [-2, 6], [4, 2], [-4, 2], [1, 6], [2, 1], [-5, 4], [5, 5]],
  [[-4, 3], [4, 5], [-3, 7], [5, 3], [-5, 1], [2, 7], [-1, 5], [-6, 5], [3, 2], [-2, 1]],
  [[-5, 2], [5, 3], [-4, 5], [3, 5], [-6, 3], [-3, 1], [2, 1], [4, 1]],
  [[-5, 1], [5, 1], [-4, 2], [-2, 1], [3, 1]],
  [[-4, 1], [4, 1]],
];

// The dust that falls under the bench, by working frame, as [across, down] from the under side of the bench.
const FALL = [
  [], [], [[0, 1]], [[-1, 1], [1, 2], [0, 3]], [[-2, 2], [1, 1], [2, 3], [-1, 4], [0, 5]],
  [[-2, 4], [2, 5], [1, 3], [-1, 5]], [[-1, 5], [2, 5]], [],
];

// A wheel of 11 pixels with four spokes and a crank pin. `turn` counts eighths of a turn: the spokes stand upright
// on even counts and slanted on odd counts, and the pin goes once around.
function wheel(canvas, x, y, turn, metal) {
  const rim = metal ? M[5] : W[7], lit = metal ? M[7] : W[10], dark = metal ? M[3] : W[4];
  const spoke = metal ? M[6] : F[3];
  for (let down = -5; down <= 5; down++) {
    for (let across = -5; across <= 5; across++) {
      const far = Math.hypot(across, down);
      if (far > 5.4) continue;
      if (far >= 4.3) canvas.set(x + across, y + down, down < -1 ? lit : down > 2 ? dark : rim);
      else if (far < 1.5) canvas.set(x + across, y + down, rim);
      else if (turn % 2 === 0 ? across === 0 || down === 0 : Math.abs(across) === Math.abs(down)) {
        canvas.set(x + across, y + down, spoke);
      }
    }
  }
  canvas.set(x, y, metal ? M[7] : P.outline);
  const angle = turn * Math.PI / 4;
  const pin = [x + Math.round(Math.sin(angle) * 3.2), y - Math.round(Math.cos(angle) * 3.2)];
  canvas.rect(pin[0] - 1, pin[1] - 1, 3, 3, P.outline);
  canvas.set(pin[0], pin[1], P.glow);
  return pin;
}

// The saw bay with its left top corner at (left, top). `phase` is null for the saw at rest, or the number of the
// working frame. The saw at rest stands as in working frame 1, with no dust in the air.
function sawBay(canvas, left, top, level, phase) {
  const {bay, log} = SAWMILLS[level - 1], metal = level === 3, travel = stroke(level);
  const floor = top + bay.h - 1, bench = top + bay.h - 9, logTop = bench - log, cut = left + bay.w - 8;
  const turn = phase === null ? 1 : phase;
  // The way down and the way up pass the same places, so the pass through the frames is a loop.
  const sunk = Math.round(travel * (1 - [1, Math.SQRT1_2, 0, -Math.SQRT1_2, -1][turn <= 4 ? turn : 8 - turn]) / 2);
  const bar = top + 1 + sunk;
  const guide = metal ? M[3] : W[4], guideLit = metal ? M[5] : W[6];
  const frame = metal ? M[6] : F[4], frameLit = metal ? M[7] : F[6], frameDark = metal ? M[4] : F[1];

  canvas.rect(left, top, bay.w, bay.h, P.inside);
  for (let x = left + 1; x < left + bay.w; x += 5) canvas.rect(x, top, 1, bench - top, P.outline);
  canvas.rect(left, top, bay.w, 2, P.outline);
  canvas.rect(left, floor, bay.w, 1, S[2]);
  canvas.rect(cut - 1, floor, 4, 1, P.outline);

  // The wheel on the back wall, its bearing and the rod from the crank pin to the saw frame.
  const hub = [left + 6, top + 8];
  canvas.rect(hub[0] - 1, top + 2, 3, 6, metal ? M[2] : W[3]);
  const pin = wheel(canvas, hub[0], hub[1], turn, metal);
  canvas.line(pin[0] + 1, pin[1], cut - 5, bar + 1, metal ? M[7] : F[5]);

  // The guides and the head beam.
  for (const x of [cut - 6, cut + 6]) {
    canvas.rect(x, top, 1, floor - top, guide);
    canvas.rect(x, top, 1, 4, guideLit);
  }
  canvas.rect(cut - 6, top, 13, 1, guideLit);

  // The saw frame: the top bar, the two rails and the blade with its teeth. It goes down into the pit.
  for (const x of [cut - 4, cut + 4]) canvas.rect(x, bar, 1, floor - bar, frame);
  for (let y = bar + 3; y < floor; y++) {
    canvas.set(cut, y, M[6]);
    canvas.set(cut + 1, y, (y - bar) % 2 === 0 ? P.glass : M[3]);
  }
  canvas.rect(cut - 5, bar, 11, 3, frame);
  canvas.rect(cut - 5, bar, 11, 1, frameLit);
  canvas.rect(cut - 5, bar + 2, 11, 1, frameDark);
  for (const bolt of [cut - 4, cut + 4]) canvas.set(bolt, bar + 1, P.outline);
  if (bench + 3 + sunk < floor - 1) canvas.rect(cut - 4, bench + 3 + sunk, 9, 1, frame);

  // The bench with its legs, and the log with its bark, its pale cut end and the cut of the blade.
  for (const x of [left + 2, left + bay.w - 4]) {
    canvas.rect(x, bench + 2, 2, floor - bench - 2, W[5]);
    canvas.rect(x, bench + 2, 1, floor - bench - 2, W[7]);
  }
  canvas.rect(left + 1, bench, bay.w - 2, 1, W[9]);
  canvas.rect(left + 1, bench + 1, bay.w - 2, 1, W[3]);
  canvas.rect(left + 2, logTop, bay.w - 4, log, W[6]);
  canvas.rect(left + 2, logTop, bay.w - 4, 1, W[9]);
  canvas.rect(left + 2, logTop + 1, bay.w - 4, 1, W[7]);
  canvas.rect(left + 2, logTop + log - 2, bay.w - 4, 1, W[4]);
  canvas.rect(left + 2, logTop + log - 1, bay.w - 4, 1, W[2]);
  for (let mark = left + 7; mark < left + bay.w - 5; mark += 5) {
    if (Math.abs(mark - cut) > 2) canvas.rect(mark, logTop + 2 + (mark % 2), 2, 1, W[4]);
  }
  canvas.rect(left + 2, logTop, 3, log, F[4]);
  canvas.rect(left + 2, logTop, 3, 1, F[6]);
  canvas.rect(left + 3, logTop + 2, 1, log - 4, F[1]);
  canvas.rect(left + 2, logTop + log - 1, 3, 1, F[1]);
  for (const x of [left + 2, left + bay.w - 3]) {
    canvas.set(x, logTop, P.inside);
    canvas.set(x, logTop + log - 1, P.inside);
  }
  canvas.rect(cut, logTop, 1, log, P.outline);
  canvas.rect(cut + 1, logTop, 1, log, M[5]);
  canvas.set(cut - 1, logTop, F[5]);
  canvas.set(cut + 2, logTop, F[5]);

  // The dust pile under the bench, and the dust in the air while the saw works.
  canvas.rect(cut - 5, floor - 1, 11, 1, F[2]);
  canvas.rect(cut - 3, floor - 2, 7, 1, F[4]);
  canvas.rect(cut - 1, floor - 3, 3, 1, F[5]);
  if (phase === null) return;
  if (phase >= 4 && phase <= 6) canvas.rect(cut - 2, floor - 3, 5, 1, F[6]);
  if (phase === 5) canvas.rect(cut - 1, floor - 4, 3, 1, F[6]);
  const dust = (x, y, tone) => {
    if (canvas.get(x, y) === P.inside || canvas.get(x, y) === P.outline) canvas.set(x, y, tone);
  };
  SPRAY[phase].forEach(([across, up], index) => {
    dust(cut + across, logTop - up, index % 3 === 0 ? F[6] : F[4]);
    if (index % 2 === 0) dust(cut + across + Math.sign(across), logTop - up, F[3]);
  });
  if (phase >= 2 && phase <= 5) {
    for (const x of [cut - 3, cut - 2, cut + 2, cut + 3]) dust(x, logTop - 1, F[6]);
  }
  FALL[phase].forEach(([across, down], index) =>
    canvas.set(cut + across, bench + 1 + down, index % 2 === 0 ? F[6] : F[4]));
}

function sawmill(level) {
  const random = numbers(0x5a77a100 + level);
  const {size: [width, height], body, bay} = SAWMILLS[level - 1];
  const canvas = new Canvas(width, height);
  const thick = level === 3 ? 6 : 5, right = width - 2, peak = (body + right) / 2;
  const top = level === 1 ? (x) => Math.round(x * 6 / (width - 1))
    : (x) => Math.round(Math.abs(x - peak) * (level === 3 ? 7 : 6) / (peak - body + 1));
  const eave = (x) => top(x) + thick - 1;
  const middle = bay.x + bay.w, wall = box(middle + 3, 0, right - 3 - middle - 3 + 1, height);
  const tones = level === 3 ? M : S;

  planks(canvas, random, body, 0, right - body + 1, height);
  groundShadow(canvas, body, height, right - body + 1);
  roof(canvas, body - 1, width - 1, top, eave, tones, level === 1 ? width * 2 : peak);
  for (let x = 0; x < width; x++) {
    canvas.clear(x, 0, 1, top(x));
    if (x < body || x > right) canvas.clear(x, eave(x) + 1, 1, height);
  }
  eaveShadow(canvas, body, right, eave);
  for (const x of [body, middle, right - 2]) post(canvas, random, x, eave(x) + 1, 3, height - eave(x) - 1);
  beam(canvas, bay.x - 1, bay.y - 2, bay.w + 2, 2);
  for (const x of [body, middle, right - 2]) shade(canvas, x, eave(x) + 1, 3, 2, -2);
  if (level >= 2) {
    const vent = Math.round(peak) - 3;
    canvas.rect(vent, eave(vent) + 2, 7, 5, P.outline);
    for (const slat of [3, 5]) canvas.rect(vent + 1, eave(vent) + slat, 5, 1, W[5]);
    canvas.rect(vent + 1, eave(vent) + 4, 5, 1, P.inside);
  }
  const avoid = [], [signWide, signTall] = signSize('sawmill');
  const signBox = box(wall.x + Math.floor((wall.w - signWide) / 2), bay.y + 2, signWide, signTall);
  sign(canvas, signBox.x, signBox.y, 'sawmill');
  shade(canvas, signBox.x, signBox.y + signTall, signWide, 1, -2, 'wood');
  avoid.push(signBox);
  const layers = level + 2, boards = box(wall.x + 1, height - 1 - layers * 2, level === 1 ? 14 : 9, layers * 2);
  boardStack(canvas, boards.x, height - 2, boards.w, layers);
  avoid.push(box(boards.x - 1, boards.y - 1, boards.w + 2, boards.h + 2));
  if (level >= 2) {
    const pile = box(wall.x + wall.w - 9, height - 9, 9, 9);
    logPile(canvas, pile.x, height, 2);
    avoid.push(pile);
  }
  if (level === 3) {
    canvas.rect(0, bay.y - 9, body + 1, 4, W[8]);
    canvas.rect(0, bay.y - 9, body + 1, 1, W[10]);
    canvas.rect(0, bay.y - 6, body + 1, 1, W[4]);
    for (const x of [body, middle, right - 2]) {
      canvas.rect(x, bay.y + 8, 3, 3, M[4]);
      canvas.rect(x, bay.y + 8, 3, 1, M[6]);
      canvas.set(x + 1, bay.y + 9, M[1]);
    }
  }
  // The thin things that an outline pass would swallow, and the bay, are drawn after it.
  const finish = (picture) => {
    if (level === 3) stamp(picture, 0, bay.y - 5, ['.D.', '.L.', '.D.', '.L.', '.D.', 'D.D', 'D.D', '.D.']);
    sawBay(picture, bay.x, bay.y, level, null);
  };
  canvas.rim(P.outline);
  finish(canvas);

  // The ruin keeps the drive wheel: it lies in the heap.
  const relic = (heap, tall) => {
    for (let down = -6; down <= 6; down++) {
      for (let across = -6; across <= 6; across++) {
        if (Math.hypot(across, down) <= 6.4) heap.set(bay.x + 8 + across, tall - 7 + down, P.outline);
      }
    }
    wheel(heap, bay.x + 8, tall - 7, 1, level === 3);
  };

  const free = box(wall.x, bay.y, wall.w, height - bay.y);
  return {
    canvas,
    facts: {
      kind: 'sawmill', width, height, top, eave, windows: [], avoid, keep: bay, floors: [], finish,
      walls: [{...free, grain: 'v'}], roofAvoid: [box(0, 0, middle + 4, height)], posts: [body, middle, right - 2],
      ladder: wall.x + 4, fallen: 1, stumps: [body + 1, right - 6], signAt: wall.x, lean: wall.x + 1, relic,
      ruin: [16, 20, 24][level - 1], breaks: 2 + level, holes: 1 + (level > 1 ? 1 : 0), rubble: [F[3], F[1]],
    },
  };
}

module.exports = {SAWMILLS, WORKING_FRAMES, sawBay, sawmill, stroke};
