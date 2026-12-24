'use strict';

// The palette and the small pieces that the building pictures share: walls, roofs, doors, windows, signs and props.
// The colours are taken from the main building and the defense sheet, so the new pictures belong to that family:
// a dark warm outline, orange-brown wood, a grey-brown roof and stone, blue-grey metal and pale fresh wood for frames.
//
// Most colours stand in a ramp from dark to light. A piece is first drawn in the middle tones of its ramp; shadow,
// light and grain then move single pixels along the ramp. That is how the main building is painted: many near
// shades of one material and no flat area.

const RAMPS = {
  wood: ['#362622', '#462c23', '#573528', '#663d2c', '#78442d', '#864d31', '#9a5a34', '#a96739', '#b46b37', '#c27b46',
    '#cb8d55'],
  stone: ['#37302b', '#463c34', '#554a42', '#61554c', '#6d6258', '#796d62', '#83776c', '#958a7e'],
  metal: ['#2f333b', '#3c424d', '#434a55', '#4d5664', '#5c616d', '#6c7484', '#7d8493', '#99a0ad'],
  fresh: ['#7d6951', '#998163', '#b0946f', '#c4a780', '#d5b58a', '#e5c395', '#f1d9b0'],
  brick: ['#4a2620', '#5c2f26', '#73392c', '#8a4a35', '#9c5a40', '#ad6a4c'],
  red: ['#6e2a28', '#96392f', '#b85243'],
  blue: ['#2f4862', '#44688a', '#6690b0'],
  linen: ['#b9ad96', '#d9cfba', '#f0e8d6'],
};
const W = RAMPS.wood, S = RAMPS.stone, M = RAMPS.metal, F = RAMPS.fresh, B = RAMPS.brick;

const P = {
  outline: '#2b2222', inside: '#1e1a1a', room: '#30231f',
  woodShade: W[2], woodDark: W[4], wood: W[6], woodLight: W[8], woodBright: W[10],
  roofDark: S[1], roof: S[3], roofLight: S[6],
  metalDark: M[1], metal: M[4], metalLight: M[6],
  freshDark: F[0], freshMid: F[1], fresh: F[3], freshLight: F[5],
  glow: '#f4c36a', glowBright: '#ffe7a3', ember: '#d9742b', emberDark: '#a8481f',
  brick: B[3], brickDark: B[1], glass: '#8fa3ad', rope: '#c28e4a', ropeDark: '#8f6532',
};
const PALETTE = [...new Set([...Object.values(P), ...Object.values(RAMPS).flat()])];

// The place of every ramp colour: its ramp and its step.
const TONES = new Map(Object.entries(RAMPS).flatMap(([name, ramp]) =>
  ramp.map((colour, index) => [colour, {name, ramp, index}])));

// Moves every pixel of a box along its ramp: `by` steps to the light, or to the dark when it is below 0. A pixel
// that is empty or stands in no ramp stays. With `family`, only pixels of that ramp move.
function shade(canvas, x, y, width, height, by, family = null) {
  for (let row = y; row < y + height; row++) {
    for (let column = x; column < x + width; column++) {
      const at = TONES.get(canvas.get(column, row));
      if (!at || (family && at.name !== family)) continue;
      canvas.set(column, row, at.ramp[Math.max(0, Math.min(at.ramp.length - 1, at.index + by))]);
    }
  }
}

// The letters of the small drawings below. A dot leaves the pixel as it is.
const LEGEND = {
  '#': P.outline, i: P.inside, s: W[2], d: W[4], w: W[6], l: W[8], b: W[10], x: W[0],
  D: M[1], M: M[4], L: M[6], H: M[7], f: F[3], F: F[5], m: F[1], n: F[0], g: P.glow, G: P.glowBright, e: P.ember,
  E: P.emberDark, r: B[3], R: B[1], a: P.glass, o: P.rope, O: P.ropeDark, t: S[3], T: S[6],
  p: RAMPS.linen[2], q: RAMPS.linen[1], c: RAMPS.red[1], C: RAMPS.red[2], k: RAMPS.red[0],
  u: RAMPS.blue[1], U: RAMPS.blue[2], v: RAMPS.blue[0],
};

// Draws a small drawing given as rows of letters.
function stamp(canvas, x, y, rows) {
  rows.forEach((row, down) => [...row].forEach((letter, across) => {
    if (letter === '.') return;
    if (!LEGEND[letter]) throw new Error('BUILDING_ART_LETTER ' + letter);
    canvas.set(x + across, y + down, LEGEND[letter]);
  }));
}

// The sign of each kind: a bed with a pillow and a blanket, a hand saw with a handle and teeth, and a hammer drawn
// at a slant with a heavy head.
const ICONS = {
  barracks: [
    '.##..........', '.##ppp.......', '.##pppCCCCC##', '.##qqpccccc##', '.##kkkkkkkk##', '.###########.',
    '.##.......##.', '.##.......##.',
  ],
  sawmill: [
    '###..........', '#b#HHHHHHHHHH', '#.#LLLLLLLLLL', '#b#MMMMMMMMD.', '###MDMDMDMD..', '...D.D.D.D...',
  ],
  workshop: [
    '......HH...', '.....HLLH..', '....DMLLLH.', '.....DMMLLH', '.....w#DMMD', '....wd..DD.', '...wd......',
    '..wd.......', '.wd........', 'wd.........',
  ],
};

// The size of the sign board of a kind: its drawing with one free pixel and the rim around it.
function signSize(kind) {
  return [ICONS[kind][0].length + 4, ICONS[kind].length + 4];
}

// A sign board with the sign of a kind.
function sign(canvas, x, y, kind) {
  const [width, height] = signSize(kind);
  canvas.rect(x, y, width, height, P.outline);
  canvas.rect(x + 1, y + 1, width - 2, height - 2, F[4]);
  canvas.rect(x + 1, y + 1, width - 2, 1, F[6]);
  canvas.rect(x + 1, y + height - 2, width - 2, 1, F[2]);
  canvas.rect(x + width - 2, y + 2, 1, height - 3, F[3]);
  for (const [across, down] of [[1, 1], [width - 2, 1], [1, height - 2], [width - 2, height - 2]]) {
    canvas.set(x + across, y + down, F[1]);
  }
  stamp(canvas, x + 2, y + 2, ICONS[kind]);
}

// Grain: short streaks one pixel wide, a step darker or lighter than the wood they lie on. `upright` streaks run
// down a plank, the others along a log. Seams and edges (the dark steps of the ramp) are left alone.
function grain(canvas, random, x, y, width, height, upright, count) {
  for (let streak = 0; streak < count; streak++) {
    const long = random.whole(3, 8), by = random.chance(0.6) ? -1 : 1;
    const [wide, tall] = upright ? [1, Math.min(long, height)] : [Math.min(long, width), 1];
    const left = x + random.whole(0, width - wide), top = y + random.whole(0, height - tall);
    for (let row = top; row < top + tall; row++) {
      for (let column = left; column < left + wide; column++) {
        const at = TONES.get(canvas.get(column, row));
        if (at && at.name === 'wood' && at.index >= 4 && at.index <= 9) canvas.set(column, row, W[at.index + by]);
      }
    }
  }
}

// A wall of upright planks: each plank has its own tone, a dark seam, a lit left edge, a shaded right edge, grain
// and now and then a knot.
function planks(canvas, random, x, y, width, height) {
  for (let left = x; left < x + width;) {
    let wide = Math.min(random.whole(5, 8), x + width - left);
    if (x + width - left - wide < 4) wide = x + width - left;
    const base = random.pick([5, 6, 6, 7]);
    canvas.rect(left, y, wide, height, W[base]);
    canvas.rect(left, y, 1, height, W[2]);
    if (wide > 3) {
      canvas.rect(left + 1, y, 1, height, W[base + 1]);
      canvas.rect(left + wide - 1, y, 1, height, W[base - 1]);
      grain(canvas, random, left + 2, y, wide - 3, height, true, Math.max(1, Math.round((wide - 3) * height / 22)));
    }
    if (wide > 4 && height > 8 && random.chance(0.45)) {
      const knot = y + random.whole(3, height - 4);
      canvas.rect(left + 2, knot, 2, 1, W[3]);
      canvas.set(left + 2, knot + 1, W[4]);
    }
    left += wide;
  }
}

// A wall of lying logs, four pixels each, counted from the ground up: a lit top, a round body, a dark underside,
// grain along the log and a few knots.
function logs(canvas, random, x, y, width, height) {
  for (let bottom = y + height; bottom > y; bottom -= 4) {
    const top = Math.max(y, bottom - 4), tall = bottom - top, base = random.pick([6, 6, 7]);
    canvas.rect(x, top, width, tall, W[base]);
    if (tall === 4) {
      canvas.rect(x, top, width, 1, W[base + 2]);
      canvas.rect(x, top + 2, width, 1, W[base - 1]);
      grain(canvas, random, x, top + 1, width, 2, false, Math.round(width / 6));
      for (let gap = 0; gap < Math.round(width / 14); gap++) {
        canvas.rect(x + random.whole(0, width - 4), top, random.whole(2, 4), 1, W[base + 1]);
      }
      if (random.chance(0.5)) canvas.rect(x + random.whole(3, width - 6), top + 1, 2, 2, W[3]);
    }
    canvas.rect(x, bottom - 1, width, 1, W[2]);
  }
}

// The cut ends of the logs at a corner of a log wall: every second log shows its end, four pixels wide.
function logEnds(canvas, x, y, height) {
  for (let bottom = y + height, row = 0; bottom - 4 >= y; bottom -= 4, row++) {
    if (row % 2 === 1) {
      canvas.rect(x, bottom - 4, 4, 4, W[4]);
      canvas.rect(x, bottom - 4, 4, 1, W[6]);
      canvas.rect(x, bottom - 1, 4, 1, W[1]);
      continue;
    }
    canvas.rect(x, bottom - 4, 4, 4, W[9]);
    canvas.rect(x + 1, bottom - 4, 2, 1, W[10]);
    canvas.rect(x + 1, bottom - 3, 2, 2, W[8]);
    canvas.set(x + 2, bottom - 2, W[5]);
    canvas.rect(x, bottom - 1, 4, 1, W[3]);
  }
}

// A footing of field stones: each stone has its own tone, a lit top, a dark foot and dark joints. A wide stone may
// be split into two flat ones.
function stones(canvas, random, x, y, width, height) {
  canvas.rect(x, y, width, height, S[0]);
  for (let left = x; left < x + width;) {
    let wide = random.whole(5, 9);
    if (x + width - left - wide < 4) wide = x + width - left;
    const base = random.pick([3, 4, 4, 5]), face = Math.min(wide - 1, x + width - left);
    const half = height >= 5 && wide >= 7 && random.chance(0.4) ? Math.floor(height / 2) : 0;
    for (const [top, tall] of half ? [[y, half], [y + half + 1, height - half - 1]] : [[y, height]]) {
      canvas.rect(left, top, face, tall, S[base]);
      canvas.rect(left, top, face, 1, S[base + 2]);
      if (tall > 2) {
        canvas.rect(left, top + 1, Math.ceil(face / 2), 1, S[base + 1]);
        canvas.rect(left, top + tall - 1, face, 1, S[base - 1]);
        canvas.rect(left + face - 1, top + 1, 1, tall - 1, S[base - 1]);
      }
    }
    left += wide;
  }
}

// A wall of bricks: rows of three pixels with shifted joints, each brick with its own tone and a lit upper edge.
function bricks(canvas, random, x, y, width, height) {
  canvas.rect(x, y, width, height, B[0]);
  for (let row = 0; row * 3 < height; row++) {
    for (let left = x - (row % 2 === 0 ? 0 : 3); left < x + width; left += 6) {
      const from = Math.max(left, x), to = Math.min(left + 5, x + width), tall = Math.min(2, height - row * 3);
      if (to <= from) continue;
      const base = random.pick([2, 3, 3, 3, 4]);
      canvas.rect(from, y + row * 3, to - from, tall, B[base]);
      canvas.rect(from, y + row * 3, to - from - 1, 1, B[base + 1]);
    }
  }
}

// A corrugated roof slab between top(x) and bottom(x). Under the outline of its upper edge lies a lit line, then
// sheets with a groove, a rise, a ridge and a fall; the sheets lean away from `centre` as they come down, the row
// over the lower edge is in shadow, and the lower edge is the outline.
function roof(canvas, left, right, top, bottom, tones, centre) {
  const reach = Math.max(centre - left, right - centre, 1), last = tones.length - 1;
  canvas.columns(left, right, top, bottom, (x, y, depth) => {
    const under = bottom(x) - y;
    if (under === 0) return P.outline;
    const lean = Math.round((x - centre) * depth * 0.45 / reach);
    const step = [1, 3, 5, 5, 3][(((x - lean) % 5) + 5) % 5];
    const light = depth <= 1 ? 2 : depth === 2 ? 1 : under === 1 ? -1 : 0;
    return tones[Math.max(0, Math.min(last, step + light))];
  });
}

// The shadow that a roof or an awning throws on the wall under it: three rows from dark to less dark.
function eaveShadow(canvas, left, right, eave) {
  for (let x = left; x <= right; x++) {
    shade(canvas, x, eave(x) + 1, 1, 1, -3);
    shade(canvas, x, eave(x) + 2, 1, 1, -2);
    shade(canvas, x, eave(x) + 3, 1, 2, -1);
  }
}

// Wood stands darker near the ground: the lowest rows of a wall lose light.
function groundShadow(canvas, x, bottom, width) {
  shade(canvas, x, bottom - 6, width, 3, -1, 'wood');
  shade(canvas, x, bottom - 3, width, 2, -2, 'wood');
  shade(canvas, x, bottom - 1, width, 1, -3, 'wood');
}

// The light of a lamp or a fire on what is around it: two steps near the middle and one step further out.
function glowOn(canvas, x, y, reach) {
  for (let down = -reach; down <= reach; down++) {
    for (let across = -reach; across <= reach; across++) {
      const far = Math.hypot(across, down);
      if (far <= reach) shade(canvas, x + across, y + down, 1, 1, far <= reach / 2 ? 2 : 1);
    }
  }
}

// A post of the given width: bright at its left, dark at its right, with grain.
function post(canvas, random, x, y, width, height) {
  canvas.rect(x, y, width, height, W[7]);
  canvas.rect(x, y, 1, height, W[9]);
  canvas.rect(x + width - 1, y, 1, height, W[3]);
  if (width > 2) grain(canvas, random, x + 1, y, width - 2, height, true, Math.round(height / 9));
}

// A lying beam: bright on top, dark below, with bolts at its ends when it is long enough.
function beam(canvas, x, y, width, tall = 3) {
  canvas.rect(x, y, width, tall, W[7]);
  canvas.rect(x, y, width, 1, W[9]);
  canvas.rect(x, y + tall - 1, width, 1, W[3]);
  if (width >= 12 && tall >= 3) for (const bolt of [x + 2, x + width - 3]) canvas.set(bolt, y + 1, P.outline);
}

// A closed plank door with its frame, two battens (metal bands when asked) with bolts and a handle.
function door(canvas, x, y, width, height, metal) {
  canvas.rect(x, y, width, height, P.outline);
  canvas.rect(x + 1, y + 1, width - 2, height - 1, W[7]);
  canvas.rect(x + 1, y + 1, 1, height - 1, W[9]);
  canvas.rect(x + width - 2, y + 1, 1, height - 1, W[4]);
  canvas.rect(x + 2, y + 2, width - 4, height - 2, P.outline);
  for (let left = x + 3, plank = 0; left < x + width - 3; left += 3, plank++) {
    const wide = Math.min(3, x + width - 3 - left);
    canvas.rect(left, y + 3, wide, height - 3, W[plank % 2 === 0 ? 4 : 5]);
    canvas.rect(left, y + 3, 1, height - 3, W[2]);
  }
  shade(canvas, x + 3, y + 3, width - 6, 3, -1);
  shade(canvas, x + 3, y + height - 4, width - 6, 4, -1);
  for (const band of [y + 8, y + height - 9]) {
    canvas.rect(x + 3, band, width - 6, 3, metal ? M[4] : W[7]);
    canvas.rect(x + 3, band, width - 6, 1, metal ? M[6] : W[9]);
    canvas.rect(x + 3, band + 2, width - 6, 1, metal ? M[2] : W[3]);
    for (const bolt of [x + 4, x + width - 5]) canvas.set(bolt, band + 1, P.outline);
  }
  const handle = y + Math.floor(height / 2);
  canvas.rect(x + width - 6, handle, 2, 3, metal ? M[7] : P.glow);
  canvas.set(x + width - 6, handle + 2, metal ? M[3] : P.ember);
}

// The boards over and under an opening, as on the windows of the main building: pale boards with a bolt at each end.
function boards(canvas, x, y, width, rows) {
  for (const top of rows) {
    canvas.rect(x - 1, top - 1, width + 2, 4, P.outline);
    canvas.rect(x, top, width, 2, W[9]);
    canvas.rect(x, top, width, 1, W[10]);
    for (const bolt of [x + 1, x + width - 2]) canvas.set(bolt, top + 1, P.outline);
  }
}

// A small window: x, y, width and height are those of the glass. The room behind it is lit.
function pane(canvas, x, y, width, height) {
  canvas.rect(x - 1, y - 1, width + 2, height + 2, P.outline);
  canvas.rect(x, y, width, height, P.room);
  canvas.rect(x, y, width, 1, P.inside);
  canvas.set(x + width - 1, y + height - 1, P.emberDark);
  canvas.rect(x + Math.floor(width / 2), y, 1, height, W[4]);
  stamp(canvas, x, y + 1, ['a.', 'a.']);
  canvas.set(x + Math.floor(width / 2) + 1, y + 1, P.glass);
  boards(canvas, x - 2, y, width + 4, [y - 3, y + height + 1]);
}

// A wide opening that shows a bunk bed in the room: two beds over each other, each with a pillow and a blanket.
// x, y, width and height are those of the opening.
function bunks(canvas, x, y, width, height) {
  canvas.rect(x - 1, y - 1, width + 2, height + 2, P.outline);
  canvas.rect(x, y, width, height, P.room);
  canvas.rect(x, y, width, 2, P.inside);
  const low = y + height - 1, high = low - 6;
  for (const [rail, ramp] of [[high, RAMPS.red], [low, RAMPS.blue]]) {
    canvas.rect(x + 1, rail, width - 2, 1, F[1]);
    canvas.rect(x + 5, rail - 3, width - 7, 3, ramp[1]);
    canvas.rect(x + 5, rail - 3, width - 7, 1, ramp[2]);
    canvas.rect(x + 5, rail - 1, width - 7, 1, ramp[0]);
    canvas.rect(x + 7, rail - 2, 1, 2, ramp[2]);
    canvas.rect(x + 2, rail - 3, 3, 3, RAMPS.linen[2]);
    canvas.rect(x + 2, rail - 1, 3, 1, RAMPS.linen[0]);
    canvas.set(x + 4, rail - 3, RAMPS.linen[1]);
  }
  for (const side of [x + 1, x + width - 2]) {
    canvas.rect(side, high - 4, 1, low - high + 5, F[3]);
    canvas.set(side, high - 4, F[5]);
  }
  boards(canvas, x - 2, y, width + 4, [y - 3, y + height + 1]);
}

// A lit lantern on a hook, five pixels wide and eight high.
function lantern(canvas, x, y) {
  stamp(canvas, x, y, ['..#..', '.###.', '#GGG#', '#GgG#', '#geg#', '#ggg#', '.###.', '..#..']);
}

// A stack of fresh boards with its outline. `bottom` is the lowest row of the stack.
function boardStack(canvas, x, bottom, width, layers) {
  canvas.rect(x - 1, bottom - layers * 2, width + 2, layers * 2 + 1, P.outline);
  for (let layer = 0; layer < layers; layer++) {
    const top = bottom - layer * 2 - 1, inset = layer % 2;
    canvas.rect(x + inset, top, width - inset * 2, 1, layer % 2 === 0 ? F[5] : F[6]);
    canvas.rect(x + inset, top + 1, width - inset * 2, 1, F[2]);
    canvas.set(x + inset, top + 1, F[0]);
    canvas.set(x + width - inset - 1, top, F[3]);
  }
}

// A pile of logs seen from their cut ends. `base` is the number of logs in the lowest row.
function logPile(canvas, x, bottom, base) {
  for (let row = 0; row < base; row++) {
    for (let log = 0; log < base - row; log++) {
      stamp(canvas, x + row * 2 + log * 4, bottom - 4 - row * 4, ['.###.', '#blb#', '#ldw#', '#www#', '.###.']);
    }
  }
}

module.exports = {
  ICONS, P, PALETTE, RAMPS, beam, boardStack, boards, bricks, bunks, door, eaveShadow, glowOn, grain, groundShadow,
  lantern, logEnds, logPile, logs, pane, planks, post, roof, shade, sign, signSize, stamp, stones,
};
