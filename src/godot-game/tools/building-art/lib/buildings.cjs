'use strict';

// The drawings of the barracks and the workshop, the site markers, and the list of all parts (the sawmill with its
// saw bay is drawn in sawmill.cjs). The ground line is the bottom row of every picture, and the site x is
// the middle of the picture.
//
// The barracks stands left of the main building, so its door is on its right side. The workshop and the sawmill
// stand right of it, so the workbench and the saw bay are on their left side. No picture is mirrored by the game.

const {Canvas, numbers} = require('./canvas.cjs');
const {
  P, RAMPS, beam, bricks, bunks, door, eaveShadow, glowOn, groundShadow, lantern, logEnds, logs, pane, planks, post,
  roof, shade, sign, signSize, stamp, stones,
} = require('./pieces.cjs');
const {SAWMILLS, WORKING_FRAMES, sawBay, sawmill} = require('./sawmill.cjs');
const {damagedFrame, frame, heavyDamage, lightDamage, ruin} = require('./states.cjs');

const W = RAMPS.wood, S = RAMPS.stone, M = RAMPS.metal, F = RAMPS.fresh;
const LEVELS = {barracks: 3, sawmill: 3, workshop: 1};

const box = (x, y, w, h) => ({x, y, w, h});

// The barracks: a log cabin where people sleep. A wide opening shows a bunk bed with pillows and blankets, and a
// board with a bed stands over the door. Level 1 is low. Level 2 is wider, with a stone footing, a chimney and a
// lantern. Level 3 has a second floor of planks and metal on the door and the ridge.
function barracks(level) {
  const random = numbers(0xba77ac00 + level);
  const width = [52, 60, 64][level - 1], [signWide, signTall] = signSize('barracks');
  const roofTop = level === 3 ? 4 : signTall - 2, thick = [8, 10, 11][level - 1], foot = level >= 2 ? 5 : 0;
  const wallTop = roofTop + thick, wallHeight = [32, 29, 40][level - 1], height = wallTop + wallHeight + foot;
  const canvas = new Canvas(width, height);
  const top = (x) => roofTop + Math.max(0, 3 - x, 3 - (width - 1 - x));
  const eave = () => wallTop - 1;
  const doorTall = [30, 32, 31][level - 1], doorBox = box(width - 22, height - doorTall, 13, doorTall);
  const floor = level === 3 ? doorBox.y - 2 : null, logTop = floor === null ? wallTop : floor + 2;

  logs(canvas, random, 6, logTop, width - 12, wallTop + wallHeight - logTop);
  for (const x of [2, width - 6]) logEnds(canvas, x, logTop, wallTop + wallHeight - logTop);
  if (floor !== null) {
    planks(canvas, random, 4, wallTop, width - 8, floor - wallTop);
    for (const x of [3, width - 6]) post(canvas, random, x, wallTop, 3, floor - wallTop);
    beam(canvas, 2, floor - 1, width - 4);
  }
  groundShadow(canvas, 2, wallTop + wallHeight, width - 4);
  if (foot > 0) stones(canvas, random, 1, height - foot, width - 2, foot);
  const signBox = box(doorBox.x - 2, level === 3 ? wallTop - 2 : 0, signWide, signTall);
  if (level < 3) sign(canvas, signBox.x, signBox.y, 'barracks');
  roof(canvas, 0, width - 1, top, eave, S, (width - 1) / 2);
  eaveShadow(canvas, 2, width - 3, eave);
  if (level === 3) {
    canvas.rect(3, roofTop, width - 6, 3, M[4]);
    canvas.rect(3, roofTop + 1, width - 6, 1, M[6]);
    for (let rivet = 6; rivet < width - 6; rivet += 8) canvas.set(rivet, roofTop + 2, M[1]);
    for (const x of [2, width - 6]) {
      for (const y of [wallTop + 4, floor + 8, height - foot - 7]) {
        canvas.rect(x, y, 4, 3, M[4]);
        canvas.rect(x, y, 4, 1, M[6]);
        canvas.set(x + 1, y + 1, M[1]);
      }
    }
  }
  const stackBox = box(8, roofTop - 4, 8, 8);
  if (level >= 2) {
    canvas.rect(stackBox.x + 1, roofTop - 2, 6, 6, S[4]);
    canvas.rect(stackBox.x + 1, roofTop - 2, 1, 6, S[6]);
    canvas.rect(stackBox.x + 6, roofTop - 2, 1, 6, S[2]);
    canvas.rect(stackBox.x + 1, roofTop + 1, 6, 1, S[1]);
    canvas.rect(stackBox.x + 4, roofTop - 2, 1, 3, S[2]);
    canvas.rect(stackBox.x, roofTop - 4, 8, 2, S[6]);
    canvas.rect(stackBox.x, roofTop - 4, 8, 1, S[7]);
  }

  const windows = [], avoid = [doorBox];
  const opening = (x, y, w, h) => {
    bunks(canvas, x, y, w, h);
    avoid.push(box(x - 3, y - 4, w + 6, h + 8));
  };
  const glass = (x, y, w, h) => {
    pane(canvas, x, y, w, h);
    windows.push(box(x, y, w, h));
    avoid.push(box(x - 3, y - 4, w + 6, h + 8));
  };
  if (level === 1) opening(9, wallTop + 7, 16, 13);
  if (level === 2) opening(8, wallTop + 6, 18, 13);
  if (level === 3) {
    opening(8, floor + 7, 18, 13);
    [9, 20].forEach((x) => glass(x, wallTop + 3, 5, 6));
  }
  door(canvas, doorBox.x, doorBox.y, doorBox.w, doorBox.h, level === 3);
  if (level === 3) {
    sign(canvas, signBox.x, signBox.y, 'barracks');
    avoid.push(signBox);
  }
  if (level >= 2) {
    const lamp = box(doorBox.x - 7, doorBox.y + 4, 5, 8);
    glowOn(canvas, lamp.x + 2, lamp.y + 4, 6);
    lantern(canvas, lamp.x, lamp.y);
    avoid.push(lamp);
  }
  canvas.rim(P.outline);

  return {
    canvas,
    facts: {
      kind: 'barracks', width, height, top, eave, windows, avoid, keep: null, floors: floor === null ? [] : [floor],
      walls: [{...box(7, logTop + 1, width - 14, wallTop + wallHeight - logTop - 2), grain: 'h'}],
      roofAvoid: [...(level >= 2 ? [stackBox] : []), signBox], posts: [3, Math.round(width / 2) - 6, width - 7],
      ladder: 12, fallen: 1, stumps: [4, width - 12], signAt: doorBox.x - 2, lean: doorBox.x + 1,
      ruin: [16, 20, 24][level - 1], breaks: 3 + level, holes: 2 + (level > 1 ? 1 : 0), rubble: foot > 0 ? [S[3], S[6]] : [],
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
  groundShadow(canvas, split, height, width - 2 - split);
  for (let x = 4; x < split; x++) canvas.rect(x, 0, 1, height, (x - 4) % 5 === 0 ? P.inside : W[1]);
  roof(canvas, 0, width - 1, top, eave, S, split);
  for (let x = 0; x < width; x++) {
    canvas.clear(x, 0, 1, top(x));
    if (x < 1 || x > width - 3) canvas.clear(x, eave(x) + 1, 1, height);
  }
  eaveShadow(canvas, 1, width - 3, eave);
  post(canvas, random, 1, eave(1) + 1, 3, height - eave(1) - 1);
  post(canvas, random, split, roofEave + 1, 3, height - roofEave - 1);
  post(canvas, random, width - 5, roofEave + 1, 3, height - roofEave - 1);
  for (const x of [split, width - 5]) shade(canvas, x, roofEave + 1, 3, 2, -2);

  bricks(canvas, random, chimney.x, 3, chimney.w, height - 3);
  shade(canvas, chimney.x, 3, 1, height - 3, 1);
  shade(canvas, chimney.x + chimney.w - 2, 3, 2, height - 3, -1);
  shade(canvas, chimney.x, roofEave + 1, chimney.w, 2, -1);
  canvas.rect(chimney.x - 1, 0, chimney.w + 2, 3, S[5]);
  canvas.rect(chimney.x - 1, 0, chimney.w + 2, 1, S[7]);
  canvas.rect(chimney.x - 1, 2, chimney.w + 2, 1, S[2]);
  glowOn(canvas, chimney.x + 6, height - 8, 9);
  stamp(canvas, chimney.x + 2, height - 14, [
    '..####..', '.#iiii#.', '#iiiiii#', '#iiiiii#', '#iiEEii#', '#iEeeEi#', '#EegGeE#', '#egGGge#', '#eGGGGe#',
    '#gGgGgg#', '########',
  ]);
  canvas.rect(chimney.x, height - 3, chimney.w, 3, S[3]);
  canvas.rect(chimney.x, height - 3, chimney.w, 1, S[6]);
  canvas.rect(chimney.x, height - 1, chimney.w, 1, S[1]);

  const [signWide, signTall] = signSize('workshop');
  const signBox = box(split + 3, roofEave + 3, signWide, signTall);
  sign(canvas, signBox.x, signBox.y, 'workshop');
  const anvil = box(split + 4, height - 13, 13, 13);
  stamp(canvas, anvil.x, anvil.y, [
    '.###########.', '#HHLLLLLLLLL#', '.##MMMMMMMM#.', '...##MMD###..', '....#MDD#....', '...#LMMMD#...',
    '..#MMMMDDD#..', '..#########..', '...#blblb#...', '...#wdwdw#...', '...#wwwww#...', '...#wdwdw#...',
    '...#sssss#...',
  ]);

  stamp(canvas, 6, 29, [
    '################', '#ssssssssssssss#', '#sooosHHHssssbs#', '#osssoLMLssssbs#', '#osssosbsssMLbs#',
    '#osssosbsssHLbs#', '#sooossbssssMbs#', '#ssssssssssssss#', '################',
  ]);
  canvas.rect(4, 40, split - 4, 1, W[10]);
  canvas.rect(4, 41, split - 4, 1, W[7]);
  canvas.rect(4, 42, split - 4, 1, W[3]);
  canvas.rect(4, 43, split - 4, 1, P.outline);
  for (const x of [5, split - 4]) post(canvas, random, x, 44, 3, height - 44);
  canvas.rect(8, 47, split - 12, 1, W[4]);
  canvas.rect(7, 39, 9, 1, F[5]);
  canvas.rect(7, 38, 7, 1, F[4]);
  stamp(canvas, 17, 36, ['.HL.', 'LMMM', 'MDDM', '#MM#']);
  canvas.rim(P.outline);

  // The ruin keeps the stump of the chimney with a broken top.
  const relic = (heap, tall) => {
    const stump = tall - 5;
    heap.rect(chimney.x - 1, tall - stump - 1, chimney.w + 2, stump + 1, P.outline);
    bricks(heap, numbers(0x3077c6), chimney.x, tall - stump, chimney.w, stump);
    heap.clear(chimney.x - 1, tall - stump - 1, 5, 4);
    heap.rect(chimney.x - 1, tall - stump + 2, 5, 1, P.outline);
    heap.rect(chimney.x + 3, tall - stump - 1, 1, 4, P.outline);
    heap.clear(chimney.x + chimney.w - 2, tall - stump - 1, 3, 2);
    heap.rect(chimney.x + chimney.w - 2, tall - stump, 3, 1, P.outline);
  };

  return {
    canvas,
    facts: {
      kind: 'workshop', width, height, top, eave, windows: [], avoid: [signBox, anvil], keep: null, floors: [],
      walls: [{...box(split + 3, roofEave + 2, chimney.x - split - 3, height - roofEave - 4), grain: 'v'},
        {...box(chimney.x, 4, chimney.w, height - 20), grain: 'h'}],
      roofAvoid: [box(0, 0, split + 2, height), box(chimney.x - 2, 0, width, height)],
      posts: [1, split, width - 5], ladder: split + 8, fallen: 1, stumps: [3, split + 1], signAt: split + 1,
      lean: 8, relic, ruin: 22, breaks: 5, holes: 2, rubble: [RAMPS.brick[3], RAMPS.brick[1], S[3]],
    },
  };
}

// The marker of an unbuilt site: a plot as wide as level 1 of the kind, with corner stakes that carry a red rag, a
// rope and a post with the sign board of the kind.
function marker(kind, width) {
  const [signWide, signTall] = signSize(kind), height = signTall + 6;
  const canvas = new Canvas(width, height), middle = Math.floor(width / 2);
  canvas.rect(3, height - 1, width - 6, 1, W[2]);
  for (let x = 6; x < width - 8; x += 7) canvas.rect(x, height - 1, 3, 1, W[4]);
  for (const x of [9, width - 12]) {
    canvas.rect(x, height - 6, 3, 6, F[2]);
    canvas.rect(x, height - 6, 1, 6, F[4]);
  }
  for (const x of [1, width - 4]) {
    canvas.rect(x, height - 10, 3, 10, F[4]);
    canvas.rect(x, height - 10, 1, 10, F[6]);
    canvas.rect(x + 2, height - 10, 1, 10, F[1]);
  }
  canvas.rect(middle - 1, signTall - 1, 3, height - signTall + 1, F[3]);
  canvas.rect(middle - 1, signTall - 1, 1, height - signTall + 1, F[5]);
  canvas.rim(P.outline);
  for (let x = 4; x < width - 4; x++) {
    const sag = x > width / 4 && x < width * 3 / 4 ? 1 : 0;
    if (canvas.get(x, height - 6 + sag) === null) canvas.set(x, height - 6 + sag, x % 3 === 0 ? P.ropeDark : P.rope);
  }
  for (const x of [0, width - 4]) {
    canvas.rect(x + 1, height - 11, 3, 3, RAMPS.red[1]);
    canvas.rect(x + 1, height - 11, 3, 1, RAMPS.red[2]);
    canvas.set(x + 3, height - 9, RAMPS.red[0]);
  }
  sign(canvas, middle - Math.floor(signWide / 2), 0, kind);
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
    if (facts.finish) [light, heavy].forEach(facts.finish);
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

module.exports = {LEVELS, SAWMILLS, WORKING_FRAMES, build};
