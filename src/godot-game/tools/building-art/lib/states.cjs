'use strict';

// The states of a building level, made by rule from its intact picture and the facts of its drawing, so that the six
// pictures of a level belong together: light damage, heavy damage, the ruin, the frame and the damaged frame.
//
// The facts of a drawing (`facts`): width, height; top(x) and eave(x), the upper and lower edge of the roof;
// walls (boxes that may break, with the grain 'h' for logs and 'v' for planks); avoid (boxes that damage leaves
// alone: doors, windows, signs, props); keep (a box that no state may change: the saw bay); roofAvoid (boxes of the
// roof that stay whole); windows (the glass boxes); posts (the x of each frame post); floors (the y of each floor
// beam); lean (the x of the post that leans under heavy damage); ruin (the height of the ruin); relic (draws what
// the ruin keeps of the building: the drive wheel of the sawmill, the chimney stump of the workshop); kind.

const {Canvas} = require('./canvas.cjs');
const {P, sign, signSize} = require('./pieces.cjs');

const grown = (box, by) => ({x: box.x - by, y: box.y - by, w: box.w + by * 2, h: box.h + by * 2});
const meets = (one, other) => one.x < other.x + other.w && other.x < one.x + one.w
  && one.y < other.y + other.h && other.y < one.y + one.h;
const clear = (box, taken, margin) => !taken.some((other) => meets(grown(box, margin), other));

// The boxes that damage may not touch: the avoided boxes and the kept box with three pixels around it.
function shielded(facts) {
  return [...facts.avoid, ...(facts.keep ? [grown(facts.keep, 3)] : [])];
}

// Looks for a free box of the given size inside one of the walls. Gives null when none is found.
function place(facts, random, taken, size) {
  for (let attempt = 0; attempt < 80; attempt++) {
    const wall = random.pick(facts.walls), [w, h] = size(wall);
    if (wall.w < w + 2 || wall.h < h + 2) continue;
    const box = {x: wall.x + random.whole(1, wall.w - w - 1), y: wall.y + random.whole(1, wall.h - h - 1), w, h};
    if (clear(box, taken, 1)) return box;
  }
  return null;
}

// A board that lies on the ground in front of the building.
function fallenBoards(canvas, facts, random, count) {
  const taken = facts.keep ? [grown(facts.keep, 1)] : [];
  for (let attempt = 0, made = 0; attempt < 40 && made < count; attempt++) {
    const wide = random.whole(6, 9);
    const box = {x: random.whole(3, facts.width - wide - 3), y: facts.height - 3, w: wide, h: 3};
    if (!clear(box, taken, 1)) continue;
    canvas.rect(box.x, box.y, box.w, 3, P.outline);
    canvas.rect(box.x + 1, box.y + 1, box.w - 2, 1, random.pick([P.woodBright, P.fresh]));
    taken.push(box);
    made++;
  }
}

function crack(canvas, glass) {
  canvas.line(glass.x, glass.y + 1, glass.x + glass.w - 1, glass.y + glass.h - 2, P.glass);
  canvas.line(glass.x + Math.floor(glass.w / 2), glass.y + Math.floor(glass.h / 2), glass.x + glass.w - 1, glass.y,
    P.glass);
}

// Light damage: broken planks, holes in the roof, a bite out of one roof end, the marks of claws, one cracked window
// and boards at the foot. The breaks are
// given back, so that heavy damage keeps them and adds to them.
function lightDamage(canvas, facts, random) {
  const taken = shielded(facts), breaks = [];
  for (let made = 0; made < facts.breaks; made++) {
    const box = place(facts, random, [...taken, ...breaks],
      (wall) => (wall.grain === 'h' ? [random.whole(7, 10), 3] : [3, random.whole(8, 12)]));
    if (!box) break;
    canvas.rect(box.x, box.y, box.w, box.h, P.inside);
    canvas.set(box.x, box.y, P.woodShade);
    canvas.set(box.x + box.w - 1, box.y + box.h - 1, P.woodShade);
    canvas.set(box.x + 1, box.y + box.h - 1, P.woodBright);
    breaks.push(box);
  }
  // Holes in the roof sheets, and a bite out of one end of the roof, so that the damage shows in the outline.
  for (let patch = 0, tries = 0; patch < 3 && tries < 16; tries++) {
    const x = random.whole(4, facts.width - 10), y = facts.top(x) + 2, tall = Math.min(3, facts.eave(x) - y);
    if (tall < 2 || !clear({x, y, w: 5, h: tall}, facts.roofAvoid, 1)) continue;
    const top = y + random.whole(0, facts.eave(x) - y - tall);
    canvas.rect(x, top, 5, tall, P.outline);
    canvas.rect(x + 1, top + 1, 3, tall - 1, P.inside);
    patch++;
  }
  for (const from of [0, facts.width - 1]) {
    const step = from === 0 ? 1 : -1, corner = {x: Math.min(from, from + step * 5), y: 0, w: 6, h: facts.height};
    if (!clear(corner, facts.roofAvoid, 0)) continue;
    for (let across = 0; across < 5; across++) {
      const x = from + step * across;
      canvas.clear(x, facts.top(x), 1, Math.min(5 - across, facts.eave(x) - facts.top(x) + 1));
    }
    canvas.rim(P.outline);
    break;
  }
  // The marks of claws: three short slanted cuts beside each other.
  const claws = place(facts, random, [...taken, ...breaks], () => [8, 7]);
  if (claws) {
    for (const across of [0, 3, 6]) {
      canvas.line(claws.x + across + 1, claws.y, claws.x + across, claws.y + 6, P.outline);
      canvas.set(claws.x + across + 2, claws.y + 1, P.woodShade);
    }
    breaks.push(claws);
  }
  if (facts.windows.length > 0) crack(canvas, facts.windows[0]);
  fallenBoards(canvas, facts, random, 2);
  return breaks;
}

// A hole that shows the dark inside: a box with bites at its sides and a rough rim.
function hole(canvas, random, box) {
  canvas.rect(box.x + 1, box.y, box.w - 2, box.h, P.inside);
  canvas.rect(box.x, box.y + 1, box.w, box.h - 2, P.inside);
  for (let x = box.x; x < box.x + box.w; x += 2) {
    canvas.set(x, box.y + (random.chance(0.5) ? 0 : 1), P.woodShade);
    canvas.set(x + 1, box.y + box.h - (random.chance(0.5) ? 1 : 2), P.woodShade);
  }
}

// Takes a part of the roof away: a notch that is deepest in its middle, with the dark loft under it. It gives back
// the columns of the two rafters that stay in the gap.
function roofGap(canvas, facts, random) {
  for (let attempt = 0; attempt < 600; attempt++) {
    const wide = random.whole(attempt < 300 ? 12 : 9, attempt < 300 ? 16 : 11);
    const left = random.whole(4, facts.width - wide - 4);
    const tall = facts.eave(left) - facts.top(left) + 3;
    if (!clear({x: left, y: facts.top(left), w: wide, h: tall}, [...facts.roofAvoid, ...shielded(facts)], 0)) continue;
    for (let across = 0; across < wide; across++) {
      const x = left + across, thick = facts.eave(x) - facts.top(x) + 1;
      const share = 1 - Math.abs(across * 2 / (wide - 1) - 1);
      const cut = Math.min(thick, Math.round(thick * share * 1.7) + random.whole(0, 1));
      canvas.clear(x, facts.top(x), 1, cut);
      if (cut === thick) canvas.rect(x, facts.eave(x) + 1, 1, 2, P.inside);
    }
    return [left + Math.floor(wide / 3), left + Math.floor(wide * 2 / 3)];
  }
  return [];
}

// A post that has come loose and leans across the wall.
function leaningPost(canvas, facts) {
  const top = facts.eave(facts.lean) + 3, bottom = facts.height - 1;
  for (let y = top; y <= bottom; y++) {
    const x = facts.lean + Math.round((y - top) * 7 / (bottom - top));
    [P.outline, P.woodBright, P.woodLight, P.outline].forEach((tone, across) => canvas.set(x + across, y, tone));
  }
  canvas.rect(facts.lean, top - 1, 4, 1, P.outline);
}

// Heavy damage, drawn over the light damage: holes, a part of the roof gone with its rafters bare, a leaning post,
// every window cracked and more boards on the ground. The outline is drawn again around the gap in the roof.
function heavyDamage(canvas, facts, random, breaks) {
  const taken = [...shielded(facts), ...breaks];
  for (let made = 0; made < facts.holes; made++) {
    const box = place(facts, random, taken, () => [random.whole(6, 9), random.whole(6, 9)]);
    if (!box) break;
    hole(canvas, random, box);
    taken.push(box);
  }
  const rafters = roofGap(canvas, facts, random);
  canvas.rim(P.outline);
  for (const x of rafters) {
    for (let y = facts.top(x) + 1; y <= facts.eave(x); y++) if (canvas.get(x, y) === null) canvas.set(x, y, P.woodDark);
  }
  facts.windows.forEach((glass) => crack(canvas, glass));
  if (facts.lean !== null) leaningPost(canvas, facts);
  fallenBoards(canvas, facts, random, 4);
}

// The ruin: a heap as wide as the level with boards, stumps of posts and the fallen sign.
function ruin(facts, random) {
  const width = facts.width, height = facts.ruin, canvas = new Canvas(width, height);
  const humps = [[0.22, 0.16, 0.4], [0.58, 0.2, 0.5], [0.86, 0.1, 0.3]];
  const profile = Array.from({length: width}, (_, x) => {
    const lift = humps.reduce((sum, [middle, spread, tall]) =>
      sum + height * tall * Math.exp(-((((x / width) - middle) / spread) ** 2)), 0);
    return Math.max(2, Math.min(3 + Math.round(lift) + random.whole(0, 1), height - 5, x + 2, width - x + 1));
  });
  profile.forEach((tall, x) => canvas.rect(x, height - tall, 1, tall, P.woodShade));
  const tones = [P.wood, P.woodDark, P.woodLight, P.woodBright, P.roof, P.roofLight, ...(facts.rubble || [])];
  for (let board = 0; board < Math.floor(width / 2); board++) {
    const long = random.whole(5, 10), x = random.whole(1, width - long - 1);
    const room = Math.min(...profile.slice(x, x + long));
    if (room < 4) continue;
    const y = height - random.whole(3, room - 1);
    canvas.rect(x, y, long, 1, random.pick(tones));
    canvas.rect(x, y + 1, long, 1, P.outline);
  }
  for (const x of facts.stumps) {
    const tall = random.whole(height - 9, height - 2);
    canvas.rect(x, height - tall, 4, tall, P.wood);
    canvas.rect(x + 1, height - tall, 1, tall, P.woodBright);
    canvas.clear(x, height - tall, 1, 2);
    canvas.clear(x + 3, height - tall, 1, 1);
  }
  const [signWide, signTall] = signSize(facts.kind);
  const boardX = Math.min(Math.max(facts.signAt, 1), width - signWide - 1);
  canvas.rim(P.outline);
  if (facts.relic) facts.relic(canvas, height);
  sign(canvas, boardX, height - signTall - 1, facts.kind);
  canvas.rect(boardX, height - 1, signWide, 1, P.outline);
  for (let stick = 0; stick < 4; stick++) {
    const x = random.whole(4, width - 8), y = height - profile[x];
    canvas.line(x, y, x + random.pick([-3, 3]), y - random.whole(2, 4), P.woodDark);
  }
  return canvas;
}

// The frame: the posts and beams of the level in fresh wood, with the roof line, a ladder and no walls.
function frame(facts) {
  const canvas = new Canvas(facts.width, facts.height), tones = [P.freshLight, P.fresh, P.freshDark];
  const beam = (x, y, wide) => tones.forEach((tone, row) => canvas.rect(x, y + row, wide, 1, tone));
  const first = facts.posts[0], last = facts.posts.at(-1) + 2;
  const low = Math.max(...facts.posts.map((x) => facts.eave(x)));
  const middle = Math.round((low + facts.height) / 2);
  for (let x = 4; x < facts.width - 4; x += 6) {
    canvas.rect(x, facts.top(x) + 2, 1, facts.eave(x) - facts.top(x), P.freshMid);
  }
  for (let x = 0; x < facts.width; x++) {
    tones.forEach((tone, row) => canvas.set(x, facts.top(x) + row, tone));
    if (x >= first && x <= last) tones.forEach((tone, row) => canvas.set(x, facts.eave(x) + row, tone));
  }
  facts.posts.slice(0, -1).forEach((x, index) => {
    const next = facts.posts[index + 1];
    canvas.line(x + 3, middle - 1, next - 1, facts.eave(next) + 3, P.freshMid);
  });
  for (const y of [middle, ...facts.floors]) beam(first, y, last - first + 1);
  for (const x of facts.posts) {
    tones.forEach((tone, column) => canvas.rect(x + column, facts.eave(x) + 1, 1, facts.height - facts.eave(x) - 1,
      tone));
  }
  const ladder = facts.ladder;
  for (let y = facts.eave(ladder) + 4; y < facts.height; y++) {
    canvas.set(ladder, y, P.freshDark);
    canvas.set(ladder + 5, y, P.freshDark);
    if ((facts.height - y) % 3 === 2) canvas.rect(ladder + 1, y, 4, 1, P.freshMid);
  }
  return {canvas, middle};
}

// The damaged frame: the frame with snapped beams, a gap in the roof line and one fallen post.
function damagedFrame(facts, random) {
  const {canvas, middle} = frame(facts);
  const fallen = facts.posts[facts.fallen], top = facts.eave(fallen) + 4;
  canvas.clear(fallen, top, 3, facts.height - top - 5);
  canvas.set(fallen, facts.height - 5, null);
  const lying = fallen + 5 + 14 < facts.width ? fallen + 5 : fallen - 17;
  [P.freshLight, P.fresh, P.freshDark].forEach((tone, row) => canvas.rect(lying, facts.height - 3 + row, 14, 1, tone));
  for (const share of [0.3, 0.7]) {
    const x = Math.round(facts.posts[0] + (facts.posts.at(-1) - facts.posts[0]) * share) + random.whole(-2, 2);
    canvas.clear(x, middle, 4, 3);
    canvas.line(x - 1, middle + 3, x - 3, middle + 6, P.freshMid);
  }
  const gap = Math.round(facts.width * 0.55) + random.whole(-3, 3);
  for (let x = gap; x < gap + 10; x++) canvas.clear(x, facts.top(x), 1, 3);
  canvas.line(gap - 1, facts.top(gap) + 3, gap + 3, facts.top(gap) + 8, P.freshMid);
  return canvas;
}

module.exports = {damagedFrame, frame, heavyDamage, lightDamage, ruin};
