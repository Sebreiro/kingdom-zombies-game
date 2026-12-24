'use strict';

// The drawings: one function per kind that draws a level, the saw bay of the sawmill with its working frames, the
// site markers, and the list of all parts. The ground line is the bottom row of every picture, and the site x is
// the middle of the picture.
//
// The barracks stands left of the main building, so its door is on its right side. The workshop and the sawmill
// stand right of it, so the workbench and the saw bay are on their left side. No picture is mirrored by the game.

const {Canvas, numbers} = require('./canvas.cjs');
const {
  METAL_ROOF, P, ROOF, SIGN, boardStack, bricks, door, lantern, logPile, logs, pane, planks, roof, sign, stamp, stones,
} = require('./pieces.cjs');
const {damagedFrame, frame, heavyDamage, lightDamage, ruin} = require('./states.cjs');

const LEVELS = {barracks: 3, sawmill: 3, workshop: 1};
const WORKING_FRAMES = 4;
const MARKER_HEIGHT = 12;

const box = (x, y, w, h) => ({x, y, w, h});

// Empties every pixel above the roof line and, outside the body, below the roof.
function trim(canvas, top, eave, left, right) {
  for (let x = 0; x < canvas.width; x++) {
    canvas.clear(x, 0, 1, top(x));
    if (x < left || x > right) canvas.clear(x, eave(x) + 1, 1, canvas.height);
  }
}

// A post of the given width: bright at its left, dark at its right.
function post(canvas, x, y, width, height) {
  canvas.rect(x, y, width, height, P.woodLight);
  canvas.rect(x, y, 1, height, P.woodBright);
  canvas.rect(x + width - 1, y, 1, height, P.woodShade);
}

// The barracks: a log cabin where people sleep. Level 1 is low with one shuttered window. Level 2 is wider, with two
// windows, a stone footing, a chimney and a lantern. Level 3 has a second floor and metal on the door and the ridge.
function barracks(level) {
  const random = numbers(0xba77ac00 + level);
  const [width, height] = [[52, 40], [60, 48], [64, 60]][level - 1];
  const canvas = new Canvas(width, height);
  const stack = level >= 2 ? 4 : 0, thick = [8, 10, 11][level - 1], foot = level >= 2 ? 5 : 0;
  const top = (x) => stack + Math.max(0, 3 - x, 3 - (width - 1 - x));
  const eave = () => stack + thick - 1;
  const wallTop = stack + thick, wallHeight = height - wallTop - foot;
  const doorBox = box(width - 22, height - [30, 32, 31][level - 1], 13, [30, 32, 31][level - 1]);
  const floor = level === 3 ? doorBox.y - 2 : null;

  logs(canvas, random, 3, wallTop, width - 6, wallHeight);
  if (floor !== null) {
    planks(canvas, random, 3, wallTop, width - 6, floor - wallTop);
    canvas.rect(2, floor, width - 4, 1, P.woodBright);
    canvas.rect(2, floor + 1, width - 4, 1, P.woodShade);
  }
  canvas.rect(3, wallTop, width - 6, 1, P.woodShade);
  post(canvas, 3, wallTop, 4, wallHeight);
  post(canvas, width - 7, wallTop, 4, wallHeight);
  if (foot > 0) stones(canvas, random, 2, height - foot, width - 4, foot);
  roof(canvas, 0, width - 1, top, eave);
  if (level === 3) {
    canvas.rect(3, stack, width - 6, 3, P.metal);
    canvas.rect(3, stack + 1, width - 6, 1, P.metalLight);
    for (let rivet = 6; rivet < width - 6; rivet += 8) canvas.set(rivet, stack + 2, P.metalDark);
    for (const x of [3, width - 7]) {
      for (const y of [wallTop + 4, floor + 6, height - foot - 6]) canvas.rect(x, y, 4, 2, P.metal);
    }
  }
  const stackBox = box(8, 0, 8, stack + 4);
  if (stack > 0) {
    canvas.rect(stackBox.x + 1, 2, 6, stack + 2, P.roof);
    canvas.rect(stackBox.x + 1, 4, 6, 1, P.roofDark);
    canvas.rect(stackBox.x + 4, 2, 1, 2, P.roofDark);
    canvas.rect(stackBox.x, 0, 8, 2, P.roofLight);
  }

  const windows = [], avoid = [doorBox];
  const window = (x, y, w, h, shutters) => {
    pane(canvas, x, y, w, h, shutters);
    windows.push(box(x, y, w, h));
    avoid.push(shutters ? box(x - 5, y - 1, w + 10, h + 3) : box(x - 2, y - 1, w + 4, h + 3));
  };
  if (level === 1) window(15, 17, 8, 8, true);
  if (level === 2) [9, 23].forEach((x) => window(x, 23, 8, 8, false));
  if (level === 3) {
    [10, 25].forEach((x) => window(x, 36, 8, 8, false));
    [11, 26].forEach((x) => window(x, wallTop + 3, 6, 6, false));
  }
  door(canvas, doorBox.x, doorBox.y, doorBox.w, doorBox.h, level === 3);
  const signBox = box(doorBox.x + 1, level === 3 ? wallTop + 2 : doorBox.y - SIGN[1] - 1, SIGN[0], SIGN[1]);
  sign(canvas, signBox.x, signBox.y, 'barracks');
  avoid.push(signBox);
  if (level >= 2) {
    const lamp = box(doorBox.x - 5, doorBox.y + 5, 3, 5);
    lantern(canvas, lamp.x, lamp.y);
    avoid.push(lamp);
  }
  canvas.rim(P.outline);

  return {
    canvas,
    facts: {
      kind: 'barracks', width, height, top, eave, windows, avoid, keep: null, floors: floor === null ? [] : [floor],
      walls: [{...box(7, wallTop + 1, width - 14, wallHeight - 2), grain: 'h'}],
      roofAvoid: [...(stack > 0 ? [stackBox] : []), signBox], posts: [3, Math.round(width / 2) - 6, width - 7],
      ladder: 12, fallen: 1, stumps: [4, width - 12], signAt: doorBox.x, lean: 9, ruin: [16, 20, 24][level - 1],
      breaks: 3 + level, holes: 2 + (level > 1 ? 1 : 0), rubble: foot > 0 ? [P.roof, P.roofLight] : [],
    },
  };
}

// The sizes of the sawmill by level: the picture, the saw bay, the left edge of the body and the travel of the saw.
const SAWMILLS = [
  {size: [48, 40], body: 1, bay: box(4, 14, 20, 26), step: 3},
  {size: [54, 46], body: 1, bay: box(4, 18, 22, 28), step: 4},
  {size: [56, 56], body: 5, bay: box(8, 24, 24, 32), step: 5},
];

// The dust of each working frame as [across, down] from the place where the blade meets the top of the log.
const DUST = [
  [[-1, -1], [2, -2]],
  [[-1, -1], [2, -1], [3, -3], [-3, -2], [-2, -4], [4, -1], [1, 9], [-1, 10]],
  [[-2, -1], [2, -1], [3, -2], [-3, -3], [4, -4], [-4, -1], [5, -2], [-1, -5], [2, 9], [-2, 10], [3, 11], [-3, 12],
    [1, 12], [0, 10]],
  [[-2, 10], [3, 11], [-4, 12], [2, 12], [-1, 11], [4, 12], [5, 10]],
];

// The saw bay with its left top corner at (left, top): the dark shed, the bench with the log, the guides and the
// frame saw. `phase` is null for the saw at rest, or the number of the working frame: the blade at the top with the
// first dust, in the middle, at the bottom with the most dust and a higher dust pile, and on its way up.
function sawBay(canvas, left, top, level, phase) {
  const {bay, step} = SAWMILLS[level - 1], metal = level === 3;
  const floor = top + bay.h - 1, bench = top + bay.h - 9, logTall = metal ? 7 : 6, logTop = bench - logTall;
  const cut = left + Math.floor(bay.w / 2) + 1;
  const at = phase === null ? 0 : [0, 1, 2, 1][phase];
  const sashTop = top + 2 + step * at, sashTall = bay.h - 4 - step * 2;
  const guide = metal ? P.metal : P.woodDark, bar = metal ? P.metalLight : P.fresh;

  canvas.rect(left, top, bay.w, bay.h, P.inside);
  canvas.rect(left, floor, bay.w, 1, P.roofDark);
  canvas.rect(cut - 3, floor - 1, 7, 1, P.fresh);
  if (phase !== null && phase >= 2) canvas.rect(cut - 2, floor - 2, 5, 1, P.freshLight);
  canvas.rect(cut - 6, top, 13, 1, guide);
  for (const x of [cut - 6, cut + 6]) canvas.rect(x, top, 1, bench - top, guide);
  for (const x of [left + 2, left + bay.w - 4]) canvas.rect(x, bench + 2, 2, 6, P.woodDark);
  canvas.rect(left + 1, bench, bay.w - 2, 1, P.woodBright);
  canvas.rect(left + 1, bench + 1, bay.w - 2, 1, P.woodDark);
  canvas.rect(left + 2, logTop, bay.w - 4, logTall, P.wood);
  canvas.rect(left + 2, logTop, bay.w - 4, 1, P.woodBright);
  canvas.rect(left + 2, logTop + logTall - 1, bay.w - 4, 1, P.woodShade);
  canvas.rect(left + 2, logTop, 2, logTall, P.fresh);
  canvas.rect(left + 2, logTop + 2, 1, logTall - 4, P.freshDark);
  for (const x of [left + 2, left + bay.w - 3]) {
    canvas.set(x, logTop, P.inside);
    canvas.set(x, logTop + logTall - 1, P.inside);
  }
  for (let mark = left + 7; mark < left + bay.w - 4; mark += 5) canvas.rect(mark, logTop + 3, 2, 1, P.woodDark);
  canvas.rect(cut - 4, sashTop, 9, 2, bar);
  canvas.rect(cut - 4, sashTop + sashTall, 9, 1, bar);
  for (const x of [cut - 4, cut + 4]) canvas.rect(x, sashTop, 1, sashTall, bar);
  for (let y = sashTop + 2; y < sashTop + sashTall; y++) {
    canvas.set(cut, y, P.metalLight);
    canvas.set(cut + 1, y, (y - sashTop) % 2 === 0 ? P.glass : P.metal);
  }
  if (phase !== null) {
    DUST[phase].forEach(([across, down], index) =>
      canvas.set(cut + across, logTop + down, index % 2 === 0 ? P.freshLight : P.fresh));
  }
}

// The sawmill: an open shed with the saw bay on its left side and a plank wall with stacked boards on its right.
// Level 1 has a lean-to roof. Level 2 has a gable roof, a loft vent and a log pile. Level 3 has a metal roof, a
// metal saw frame and a hoist beam with a hook.
function sawmill(level) {
  const random = numbers(0x5a77a100 + level);
  const {size: [width, height], body, bay} = SAWMILLS[level - 1];
  const canvas = new Canvas(width, height);
  const thick = level === 3 ? 6 : 5, right = width - 2, peak = (body + right) / 2;
  const top = level === 1 ? (x) => Math.round(x * 6 / (width - 1))
    : (x) => Math.round(Math.abs(x - peak) * (level === 3 ? 7 : 6) / (peak - body + 1));
  const eave = (x) => top(x) + thick - 1;
  const middle = bay.x + bay.w, wall = box(middle + 3, 0, right - 3 - middle - 3 + 1, height);

  planks(canvas, random, body, 0, right - body + 1, height);
  roof(canvas, body - 1, width - 1, top, eave, level === 3 ? METAL_ROOF : ROOF);
  trim(canvas, top, eave, body, right);
  for (let x = body; x <= right; x++) canvas.set(x, eave(x) + 1, P.woodShade);
  canvas.rect(bay.x - 1, bay.y - 2, bay.w + 2, 1, P.woodBright);
  canvas.rect(bay.x - 1, bay.y - 1, bay.w + 2, 1, P.woodShade);
  for (const x of [body, middle, right - 2]) post(canvas, x, eave(x) + 2, 3, height - eave(x) - 2);
  if (level >= 2) {
    const vent = Math.round(peak) - 2;
    canvas.rect(vent, eave(vent) + 3, 5, 5, P.outline);
    for (let slat = 0; slat < 3; slat++) canvas.rect(vent + 1, eave(vent) + 4 + slat, 3, 1, slat === 1 ? P.woodDark : P.inside);
  }
  const avoid = [];
  const signBox = box(wall.x + 2, bay.y + 1, SIGN[0], SIGN[1]);
  sign(canvas, signBox.x, signBox.y, 'sawmill');
  avoid.push(signBox);
  const boards = box(wall.x + 1, height - 2 - level * 2, level === 1 ? 14 : 9, level * 2 + 2);
  boardStack(canvas, boards.x, height - 2, boards.w, level + 1);
  avoid.push(box(boards.x - 1, height - 4 - level * 2, boards.w + 2, level * 2 + 4));
  if (level >= 2) {
    const pile = box(wall.x + wall.w - 9, height - 9, 9, 9);
    logPile(canvas, pile.x, height, 2);
    avoid.push(pile);
  }
  if (level === 3) {
    canvas.rect(0, bay.y - 8, body + 1, 4, P.woodBright);
    canvas.rect(0, bay.y - 6, body + 1, 1, P.woodDark);
    for (const x of [body, middle, right - 2]) canvas.rect(x, bay.y + 6, 3, 2, P.metal);
  }
  // The thin things that an outline pass would swallow, and the bay, are drawn after it.
  const finish = (picture) => {
    if (level === 3) stamp(picture, 0, bay.y - 4, ['..D', '..L', '..D', '..L', '..D', 'D.D', 'D.D', '.D.']);
    sawBay(picture, bay.x, bay.y, level, null);
  };
  canvas.rim(P.outline);
  finish(canvas);

  const free = box(wall.x, bay.y, wall.w, height - bay.y);
  return {
    canvas,
    facts: {
      kind: 'sawmill', width, height, top, eave, windows: [], avoid, keep: bay, floors: [], finish,
      walls: [{...free, grain: 'v'}], roofAvoid: [box(0, 0, middle + 4, height)], posts: [body, middle, right - 2],
      ladder: wall.x + 4, fallen: 1, stumps: [body + 1, right - 6], signAt: wall.x, lean: wall.x + 1,
      ruin: [16, 20, 24][level - 1], breaks: 2 + level, holes: 1 + (level > 1 ? 1 : 0), rubble: [P.fresh, P.freshMid],
    },
  };
}

// The workshop: a workbench with a tool rack under an awning on its left side, a plank wall with the hammer sign
// and an anvil in front of it, and a brick chimney with a lit forge mouth on its right side.
function workshop() {
  const random = numbers(0x3077c5);
  const [width, height] = [60, 50], canvas = new Canvas(width, height);
  const split = 24, roofTop = 8, roofEave = 16;
  const awning = (x) => 25 - Math.round(x * 6 / (split - 1));
  const top = (x) => (x < split - 3 ? awning(x) : roofTop + Math.max(0, 3 - (width - 1 - x)));
  const eave = (x) => (x < split - 3 ? awning(x) + 3 : roofEave);
  const chimney = box(42, 0, 12, height);

  planks(canvas, random, split, 0, width - 2 - split, height);
  for (let x = 4; x < split; x++) canvas.rect(x, 0, 1, height, (x - 4) % 4 === 0 ? P.inside : P.woodShade);
  roof(canvas, 0, width - 1, top, eave);
  trim(canvas, top, eave, 1, width - 3);
  canvas.rect(split, roofEave + 1, width - 2 - split, 1, P.woodShade);
  post(canvas, 1, eave(1) + 1, 3, height - eave(1) - 1);
  post(canvas, split, roofEave + 1, 3, height - roofEave - 1);
  post(canvas, width - 5, roofEave + 1, 3, height - roofEave - 1);

  bricks(canvas, chimney.x, 3, chimney.w, height - 3);
  canvas.rect(chimney.x - 1, 0, chimney.w + 2, 3, P.roofLight);
  canvas.rect(chimney.x - 1, 2, chimney.w + 2, 1, P.roofDark);
  stamp(canvas, chimney.x + 2, height - 14, [
    '..####..', '.#iiii#.', '#iiiiii#', '#iiiiii#', '#iiiiii#', '#iigiii#', '#igegii#', '#geeegi#', '#eegeeg#',
    '#gegege#', '########',
  ]);
  canvas.rect(chimney.x, height - 3, chimney.w, 3, P.roof);
  canvas.rect(chimney.x, height - 3, chimney.w, 1, P.roofLight);

  const signBox = box(split + 5, roofEave + 4, SIGN[0], SIGN[1]);
  sign(canvas, signBox.x, signBox.y, 'workshop');
  const anvil = box(split + 4, height - 13, 13, 13);
  stamp(canvas, anvil.x, anvil.y, [
    '.###########.', '#LLLLLLLLLLL#', '.##MMMMMMMM#.', '...##MMM###..', '....#DDD#....', '...#MMMMM#...',
    '..#DDDDDDD#..', '..#########..', '...#bbbbb#...', '...#wdwdw#...', '...#wwwww#...', '...#wdwdw#...',
    '...#wwwww#...',
  ]);

  stamp(canvas, 6, 30, [
    '################', '#dddddddddddddd#', '#dLLLddLLLLdLdL#', '#ddbdddLdLddLLd#', '#ddbdddbbdddLdL#',
    '#ddbddddddddbdb#', '#dddddddddddddd#', '################',
  ]);
  canvas.rect(4, 40, split - 4, 1, P.woodBright);
  canvas.rect(4, 41, split - 4, 1, P.woodDark);
  canvas.rect(4, 42, split - 4, 1, P.outline);
  for (const x of [5, split - 4]) post(canvas, x, 43, 3, height - 43);
  canvas.rect(8, 46, split - 12, 1, P.woodDark);
  canvas.rect(7, 39, 9, 1, P.freshLight);
  stamp(canvas, 17, 36, ['.LL.', 'LMML', 'MDDM', '#MM#']);
  stamp(canvas, 9, 44, ['######', '#lblb#', '#lblb#', '#lblb#', '#lblb#', '######']);
  canvas.rim(P.outline);

  return {
    canvas,
    facts: {
      kind: 'workshop', width, height, top, eave, windows: [], avoid: [signBox, anvil], keep: null, floors: [],
      walls: [{...box(split + 3, roofEave + 2, chimney.x - split - 3, height - roofEave - 4), grain: 'v'}],
      roofAvoid: [box(0, 0, split + 2, height), box(chimney.x - 2, 0, width, height)],
      posts: [1, split, width - 5], ladder: split + 8, fallen: 1, stumps: [3, split + 1], signAt: split + 6,
      lean: split + 4, ruin: 22, breaks: 5, holes: 2, rubble: [P.brick, P.brickDark, P.roof],
    },
  };
}

// The marker of an unbuilt site: a plot as wide as level 1 of the kind, with corner stakes, a rope and a sign post
// with the sign of the kind.
function marker(kind, width) {
  const canvas = new Canvas(width, MARKER_HEIGHT), middle = Math.floor(width / 2);
  canvas.rect(3, MARKER_HEIGHT - 1, width - 6, 1, P.woodShade);
  for (const x of [8, width - 11]) canvas.rect(x, 7, 3, 5, P.freshMid);
  for (const x of [1, width - 4]) canvas.rect(x, 5, 3, 7, P.freshLight);
  canvas.rect(middle - 2, SIGN[1], 3, MARKER_HEIGHT - SIGN[1], P.fresh);
  canvas.rim(P.outline);
  for (let x = 4; x < width - 4; x++) {
    const sag = x > width / 4 && x < width * 3 / 4 ? 1 : 0;
    if (canvas.get(x, 7 + sag) === null || x < 8 || x > width - 9) canvas.set(x, 7 + sag, P.rope);
  }
  sign(canvas, middle - 6, 0, kind);
  return canvas;
}

const DRAW = {barracks, sawmill, workshop};

// Every part of one kind: for each level the six state pictures and, for a sawmill, the working frames; then the
// marker. Each part has its key, its canvas and its anchor: the ground middle of the level picture, counted from the
// left and top edge of the part.
function kindParts(kind) {
  const parts = [], tiers = [];
  let first = null;
  for (let level = 1; level <= LEVELS[kind]; level++) {
    const {canvas: intact, facts} = DRAW[kind](level), id = kind + '-' + level;
    const random = numbers(0xda3a6e00 + level * 16 + kind.length);
    first = first || facts;
    const light = intact.clone(), breaks = lightDamage(light, facts, random);
    const heavy = light.clone();
    heavyDamage(heavy, facts, random, breaks);
    if (facts.finish) facts.finish(heavy);
    if (facts.keep) {
      const {x, y, w, h} = facts.keep;
      light.copy(intact.crop(x, y, w, h), x, y, true);
      heavy.copy(intact.crop(x, y, w, h), x, y, true);
    }
    const pictures = {
      intact, 'damage-light': light, 'damage-heavy': heavy, destroyed: ruin(facts, random),
      frame: frame(facts).canvas, 'frame-damaged': damagedFrame(facts, random),
    };
    const key = (state) => (state === 'intact' ? id : id + '-' + state);
    for (const [state, canvas] of Object.entries(pictures)) {
      parts.push({key: key(state), canvas, anchor: [facts.width / 2, canvas.height]});
    }
    const working = [];
    if (kind === 'sawmill') {
      const {bay} = SAWMILLS[level - 1];
      for (let phase = 0; phase < WORKING_FRAMES; phase++) {
        const canvas = new Canvas(bay.w, bay.h);
        sawBay(canvas, 0, 0, level, phase);
        working.push(id + '-working-' + phase);
        parts.push({key: working.at(-1), canvas, anchor: [facts.width / 2 - bay.x, facts.height - bay.y]});
      }
    }
    tiers.push({
      id, kind, tier: level,
      states: {
        intact: key('intact'), 'damage-light': key('damage-light'), 'damage-heavy': key('damage-heavy'),
        destroyed: key('destroyed'),
      },
      frame: key('frame'), damagedFrame: key('frame-damaged'), working,
    });
  }
  const plot = marker(kind, first.width);
  parts.push({key: 'site-' + kind, canvas: plot, anchor: [first.width / 2, plot.height]});
  return {parts, tiers, marker: {kind, part: 'site-' + kind}};
}

// All parts, level rows and marker rows of the pack, in the order barracks, sawmill, workshop.
function build() {
  const made = Object.keys(LEVELS).map(kindParts);
  return {
    parts: made.flatMap((kind) => kind.parts), tiers: made.flatMap((kind) => kind.tiers),
    markers: made.map((kind) => kind.marker),
  };
}

module.exports = {LEVELS, MARKER_HEIGHT, SAWMILLS, WORKING_FRAMES, build};
