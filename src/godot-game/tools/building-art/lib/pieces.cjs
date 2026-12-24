'use strict';

// The palette and the small pieces that the building pictures share: walls, roofs, doors, windows, signs and props.
// The colours are taken from the main building and the defense sheet, so the new pictures belong to that family:
// a dark warm outline, orange-brown wood, a grey-brown roof and stone, blue-grey metal and pale fresh wood for frames.

const P = {
  outline: '#2b2222', inside: '#1e1a1a',
  woodShade: '#573528', woodDark: '#78442d', wood: '#9a5a34', woodLight: '#b46b37', woodBright: '#cb8d55',
  roofDark: '#463c34', roof: '#61554c', roofLight: '#83776c',
  metalDark: '#3c424d', metal: '#5c616d', metalLight: '#7d8493',
  freshDark: '#7d6951', freshMid: '#998163', fresh: '#c4a780', freshLight: '#e5c395',
  glow: '#f4c36a', ember: '#d9742b', brick: '#8a4a35', brickDark: '#5c2f26', glass: '#8fa3ad', rope: '#c28e4a',
};
const PALETTE = Object.values(P);

const ROOF = [P.roofDark, P.roof, P.roofLight];
const METAL_ROOF = [P.metalDark, P.metal, P.metalLight];

// The letters of the small drawings below. A dot leaves the pixel as it is.
const LEGEND = {
  '#': P.outline, i: P.inside, s: P.woodShade, d: P.woodDark, w: P.wood, l: P.woodLight, b: P.woodBright,
  D: P.metalDark, M: P.metal, L: P.metalLight, f: P.fresh, F: P.freshLight, m: P.freshMid, g: P.glow, e: P.ember,
  r: P.brick, R: P.brickDark, G: P.glass, o: P.rope, t: P.roof, T: P.roofLight,
};

// Draws a small drawing given as rows of letters.
function stamp(canvas, x, y, rows) {
  rows.forEach((row, down) => [...row].forEach((letter, across) => {
    if (letter === '.') return;
    if (!LEGEND[letter]) throw new Error('BUILDING_ART_LETTER ' + letter);
    canvas.set(x + across, y + down, LEGEND[letter]);
  }));
}

// The sign of each kind: a bed, a saw and a hammer.
const ICONS = {
  barracks: ['#......', '#Grrrr#', '#######', '#.....#'],
  sawmill: ['dd.....', 'ddDDDDD', 'ddD.D.D', '.......'],
  workshop: ['.#####.', '.#####.', '...d...', '...d...'],
};

const SIGN = [11, 8];

// A sign board with the sign of a kind. The board is 11 by 8 pixels.
function sign(canvas, x, y, kind) {
  canvas.rect(x, y, SIGN[0], SIGN[1], P.outline);
  canvas.rect(x + 1, y + 1, SIGN[0] - 2, SIGN[1] - 2, P.fresh);
  canvas.rect(x + 1, y + 1, SIGN[0] - 2, 1, P.freshLight);
  stamp(canvas, x + 2, y + 2, ICONS[kind]);
}

// A wall of upright planks with seams, a few knots and a shadow under the eave.
function planks(canvas, random, x, y, width, height) {
  for (let left = x; left < x + width;) {
    const wide = Math.min(random.whole(4, 6), x + width - left);
    canvas.rect(left, y, wide, height, random.pick([P.wood, P.wood, P.woodLight, P.woodDark]));
    canvas.rect(left, y, 1, height, P.woodShade);
    if (wide > 2 && height > 6 && random.chance(0.4)) {
      canvas.set(left + 2, y + random.whole(2, height - 3), P.woodShade);
    }
    left += wide;
  }
}

// A wall of lying logs, four pixels each, counted from the ground up.
function logs(canvas, random, x, y, width, height) {
  for (let bottom = y + height; bottom > y; bottom -= 4) {
    const top = Math.max(y, bottom - 4);
    canvas.rect(x, top, width, bottom - top, random.pick([P.wood, P.wood, P.woodLight]));
    if (bottom - top === 4) canvas.rect(x, top, width, 1, P.woodBright);
    canvas.rect(x, bottom - 1, width, 1, P.woodShade);
    for (let mark = 0; mark < Math.floor(width / 12); mark++) {
      canvas.rect(x + random.whole(2, width - 4), bottom - 3, 2, 1, P.woodDark);
    }
  }
}

// A footing of two rows of stones.
function stones(canvas, random, x, y, width, height) {
  const half = Math.floor(height / 2);
  for (const [top, tall, shift] of [[y, half, 0], [y + half, height - half, 3]]) {
    canvas.rect(x, top, width, tall, P.roof);
    canvas.rect(x, top, width, 1, P.roofLight);
    for (let left = x + shift; left < x + width; left += random.whole(5, 8)) canvas.rect(left, top, 1, tall, P.roofDark);
  }
}

// A wall of bricks: rows of three pixels with shifted joints.
function bricks(canvas, x, y, width, height) {
  canvas.rect(x, y, width, height, P.brick);
  for (let row = 0; row * 3 < height; row++) {
    canvas.rect(x, y + row * 3 + 2, width, 1, P.brickDark);
    for (let left = x + (row % 2 === 0 ? 2 : 5); left < x + width; left += 6) {
      canvas.rect(left, y + row * 3, 1, Math.min(2, height - row * 3), P.brickDark);
    }
  }
}

// A corrugated roof slab between top(x) and bottom(x): a light upper edge, stripes, a dark lower edge.
function roof(canvas, left, right, top, bottom, tones = ROOF) {
  canvas.columns(left, right, top, bottom, (x, y, depth) => {
    if (y === bottom(x)) return tones[0];
    if (depth <= 1) return tones[2];
    return x % 4 === 0 ? tones[0] : x % 4 === 2 ? tones[2] : tones[1];
  });
}

// A closed plank door with its frame, two battens (metal bands when asked) and a handle.
function door(canvas, x, y, width, height, metal) {
  canvas.rect(x, y, width, height, P.outline);
  canvas.rect(x + 1, y + 1, width - 2, height - 1, P.woodDark);
  for (let seam = x + 4; seam < x + width - 1; seam += 3) canvas.rect(seam, y + 1, 1, height - 1, P.woodShade);
  for (const band of [y + 5, y + height - 8]) {
    canvas.rect(x + 1, band, width - 2, 2, metal ? P.metal : P.wood);
    canvas.rect(x + 1, band, width - 2, 1, metal ? P.metalLight : P.woodBright);
  }
  canvas.rect(x + width - 4, y + Math.floor(height / 2), 2, 2, metal ? P.metalLight : P.glow);
}

// A window: x, y, width and height are those of the glass. With shutters it is four pixels wider on each side.
function pane(canvas, x, y, width, height, shutters) {
  canvas.rect(x - 1, y - 1, width + 2, height + 2, P.outline);
  canvas.rect(x, y, width, height, P.inside);
  canvas.rect(x + Math.floor(width / 2), y, 1, height, P.woodDark);
  stamp(canvas, x + 1, y + 1, ['GG', 'G.']);
  canvas.rect(x - 2, y + height + 1, width + 4, 1, P.woodBright);
  if (!shutters) return;
  for (const left of [x - 5, x + width + 1]) {
    canvas.rect(left, y - 1, 4, height + 2, P.outline);
    for (let row = 0; row < height; row++) {
      canvas.rect(left === x - 5 ? left + 1 : left, y + row, 3, 1, row % 2 === 0 ? P.woodBright : P.woodDark);
    }
  }
}

// A lit lantern, three pixels wide and five high.
function lantern(canvas, x, y) {
  stamp(canvas, x, y, ['.#.', '###', 'ggg', 'geg', '###']);
}

// A stack of fresh boards with its outline. `bottom` is the lowest row of the stack.
function boardStack(canvas, x, bottom, width, layers) {
  canvas.rect(x - 1, bottom - layers * 2, width + 2, layers * 2 + 1, P.outline);
  for (let layer = 0; layer < layers; layer++) {
    const top = bottom - layer * 2 - 1, inset = layer % 2;
    canvas.rect(x + inset, top, width - inset * 2, 1, P.freshLight);
    canvas.rect(x + inset, top + 1, width - inset * 2, 1, P.freshMid);
  }
}

// A pile of logs seen from their cut ends. `base` is the number of logs in the lowest row.
function logPile(canvas, x, bottom, base) {
  for (let row = 0; row < base; row++) {
    for (let log = 0; log < base - row; log++) {
      stamp(canvas, x + row * 2 + log * 4, bottom - 4 - row * 4, ['.###.', '#bbb#', '#bdb#', '#bbb#', '.###.']);
    }
  }
}

module.exports = {
  ICONS, METAL_ROOF, P, PALETTE, ROOF, SIGN, boardStack, bricks, door, lantern, logPile, logs, pane, planks, roof,
  sign, stamp, stones,
};
