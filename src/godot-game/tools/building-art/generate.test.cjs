'use strict';

const assert = require('node:assert/strict');
const {spawnSync} = require('node:child_process');
const crypto = require('node:crypto');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const test = require('node:test');
const {GAME, GAP, IMPORT, PACK, PACK_ID, PIXELS_PER_UNIT, SHEET, outputs} = require('./generate.cjs');
const {P} = require('./lib/pieces.cjs');
const {neighbours} = require('./lib/preview.cjs');
const {SAWMILLS, WORKING_FRAMES, stroke} = require('./lib/sawmill.cjs');

const STATES = ['intact', 'damage-light', 'damage-heavy', 'destroyed'];
const SHEET_BUDGET = 700000;
// The widest picture of each kind in sheet pixels (16 per world unit): 4.0 u for the barracks and the workshop,
// 3.5 u for the sawmill.
const WIDEST = {barracks: 64, sawmill: 58, workshop: 64};
// The count of working frames of a sawmill, and the least way of its saw between top and bottom in sheet pixels.
const FRAMES = 8;
const LEAST_STROKE = 10;
// A level picture must be painted with at least this many colours, so that it does not look flat beside the main
// building.
const LEAST_COLOURS = 30;
const DARK = [P.inside, P.outline];
const HIGHEST = 72;
const RUIN_HIGHEST = 24;
// The free ground around the three sites in world units, measured from the pack rectangles of main-buildings.json,
// defenses.json and world.json, the positions of content/world/map.json and the factors of CampArtScale.cs: the
// main building with its crates and chest reaches from -4.6125 to +4.34687, a berry bush at 10 from 8.82813 to
// 11.17188 on each side, and a tower of level 3 at 21 starts at 15.
const FREE_GROUND = {barracks: [-8.82813, -4.6125], workshop: [4.34687, 8.82813], sawmill: [11.17188, 15]};

const built = outputs();
const svg = built.get(SHEET);
const pack = JSON.parse(built.get(PACK));
const buildings = JSON.parse(fs.readFileSync(path.join(GAME, 'content/config/buildings.json'), 'utf8'));
const parts = new Map(pack.parts.map((part) => [part.key, part]));

function run(...args) {
  return spawnSync(process.execPath, [path.join(__dirname, 'generate.cjs'), ...args], {encoding: 'utf8'});
}

// The sheet as a grid of colours, read back from the path data: null where no shape covers a pixel.
const grid = (() => {
  const cells = new Array(pack.atlas.width * pack.atlas.height).fill(null);
  for (const [, fill, data] of svg.matchAll(/<path fill="([^"]+)" d="([^"]+)"\/>/g)) {
    for (const [, x, y, width, height, back] of data.matchAll(/M(\d+) (\d+)h(\d+)v(\d+)h-(\d+)z/g)) {
      assert.equal(width, back, 'a rectangle closes on its own left edge');
      for (let row = Number(y); row < Number(y) + Number(height); row++) {
        for (let column = Number(x); column < Number(x) + Number(width); column++) {
          cells[row * pack.atlas.width + column] = fill;
        }
      }
    }
  }
  return cells;
})();

// The pixels of one part, row by row.
function pixels(key) {
  const [x, y, width, height] = parts.get(key).atlasRect;
  return Array.from({length: height}, (_, row) =>
    Array.from({length: width}, (_, column) => grid[(y + row) * pack.atlas.width + x + column]));
}

const same = (one, other) => JSON.stringify(one) === JSON.stringify(other);

test('the generator is deterministic and the game holds its current output', () => {
  assert.deepEqual([...outputs()], [...built]);
  assert.deepEqual([...built.keys()], [SHEET, IMPORT, PACK]);
  for (const [name, text] of built) {
    assert.equal(fs.readFileSync(path.join(GAME, name), 'utf8'), text, 'BUILDING_ART_STALE ' + name);
    assert.ok(!text.includes('\r'), name + ' ends its lines with a line feed');
  }
  const check = run('--check');
  assert.equal(check.status, 0, check.stderr);
  assert.match(check.stdout, /^building art: 3 files current\n$/);
});

test('the commands write below another folder and report a stale file', () => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'building-art-'));
  try {
    assert.equal(run('--out', folder).status, 0);
    for (const [name, text] of built) assert.equal(fs.readFileSync(path.join(folder, name), 'utf8'), text);
    fs.appendFileSync(path.join(folder, PACK), ' ');
    const stale = run('--check', '--out', folder);
    assert.equal(stale.status, 1);
    assert.match(stale.stderr, /^BUILDING_ART_STALE content\/packs\/camp-buildings\.json\n$/);
    assert.equal(run().status, 2);
  } finally {
    fs.rmSync(folder, {recursive: true, force: true});
  }
});

test('the sheet passes the rules of the content index for a vector sheet', () => {
  assert.ok(svg.startsWith('<svg '), 'the sheet starts with the svg tag');
  assert.ok(Buffer.byteLength(svg) <= SHEET_BUDGET, 'the sheet has ' + Buffer.byteLength(svg) + ' bytes');
  const lower = svg.toLowerCase();
  for (const token of ['<script', '<image', 'href', 'foreignobject', '@import', '<!', '&#', '\\']) {
    assert.ok(!lower.includes(token), 'refused token ' + token);
  }
  assert.doesNotMatch(lower, /url\((?!#)/);
  const lines = svg.split('\n');
  assert.match(lines[0], /^<svg xmlns="http:\/\/www\.w3\.org\/2000\/svg" width="\d+" height="\d+" viewBox="0 0 \d+ \d+" shape-rendering="crispEdges">$/);
  assert.deepEqual(lines.slice(-2), ['</svg>', '']);
  for (const line of lines.slice(1, -2)) {
    assert.match(line, /^<path fill="#[0-9a-f]{6}" d="(M\d+ \d+h\d+v\d+h-\d+z)+"\/>$/, 'only whole-pixel rectangles');
  }
});

test('the pack names the sheet with its size and hash, and every rectangle is inside it and apart', () => {
  assert.deepEqual(Object.keys(pack), ['schemaVersion', 'id', 'version', 'kind', 'generator', 'pixelsPerUnit',
    'atlas', 'tiers', 'markers', 'parts']);
  assert.deepEqual([pack.schemaVersion, pack.id, pack.version, pack.pixelsPerUnit], [1, PACK_ID, 1, PIXELS_PER_UNIT]);
  assert.ok(fs.existsSync(path.join(GAME, '..', '..', '..', pack.generator)), 'the generator path exists');
  assert.deepEqual(Object.keys(pack.atlas), ['path', 'width', 'height', 'sha256']);
  assert.equal(pack.atlas.path, SHEET);
  assert.equal(pack.atlas.sha256, crypto.createHash('sha256').update(svg, 'utf8').digest('hex'));
  const [, width, height] = /^<svg [^>]*width="(\d+)" height="(\d+)"/.exec(svg);
  assert.deepEqual([pack.atlas.width, pack.atlas.height], [Number(width), Number(height)]);
  assert.equal(parts.size, pack.parts.length, 'every part key is there once');
  for (const part of pack.parts) {
    const [x, y, wide, tall] = part.atlasRect;
    assert.ok([x, y, wide, tall, ...part.anchor].every(Number.isInteger), part.key + ' has whole numbers');
    assert.ok(x >= GAP && y >= GAP && wide > 0 && tall > 0 && x + wide + GAP <= pack.atlas.width
      && y + tall + GAP <= pack.atlas.height, part.key + ' lies inside the sheet');
    for (const other of pack.parts) {
      if (other === part) continue;
      const [left, top, across, down] = other.atlasRect;
      assert.ok(x + wide + GAP <= left || left + across + GAP <= x || y + tall + GAP <= top || top + down + GAP <= y,
        part.key + ' is too close to ' + other.key);
    }
  }
  const covered = new Array(grid.length).fill(false);
  for (const {atlasRect: [x, y, wide, tall]} of pack.parts) {
    for (let row = y; row < y + tall; row++) covered.fill(true, row * pack.atlas.width + x, row * pack.atlas.width + x + wide);
  }
  assert.ok(grid.every((colour, index) => colour === null || covered[index]), 'no stray pixel lies between parts');
});

test('the pack holds every level of buildings.json in every state, the markers and the working frames', () => {
  assert.deepEqual(pack.tiers.map((tier) => [tier.id, tier.kind, tier.tier]),
    buildings.tiers.map((tier) => [tier.structureId, tier.kind, tier.tier]));
  const named = new Set();
  for (const tier of pack.tiers) {
    assert.deepEqual(Object.keys(tier), ['id', 'kind', 'tier', 'states', 'frame', 'damagedFrame', 'working']);
    assert.deepEqual(Object.keys(tier.states), STATES);
    assert.deepEqual(Object.values(tier.states),
      [tier.id, tier.id + '-damage-light', tier.id + '-damage-heavy', tier.id + '-destroyed']);
    assert.deepEqual([tier.frame, tier.damagedFrame], [tier.id + '-frame', tier.id + '-frame-damaged']);
    assert.deepEqual(tier.working, tier.kind === 'sawmill'
      ? Array.from({length: FRAMES}, (_, index) => tier.id + '-working-' + index) : []);
    [...Object.values(tier.states), tier.frame, tier.damagedFrame, ...tier.working].forEach((key) => named.add(key));
  }
  assert.deepEqual(pack.markers, [...new Set(buildings.tiers.map((tier) => tier.kind))]
    .map((kind) => ({kind, part: 'site-' + kind})));
  pack.markers.forEach((marker) => named.add(marker.part));
  assert.deepEqual([...named].sort(), [...parts.keys()].sort(), 'every named key is a part and every part is named');
  assert.equal(WORKING_FRAMES, FRAMES);
  assert.equal(parts.size, 69);
});

test('the pictures keep their sizes: width limits, growth by level, low ruins, the anchor at the ground middle', () => {
  const before = new Map();
  for (const tier of pack.tiers) {
    const [, , width, height] = parts.get(tier.id).atlasRect;
    assert.ok(width <= WIDEST[tier.kind] && width % 2 === 0, tier.id + ' is ' + width + ' wide');
    const last = before.get(tier.kind);
    if (last) assert.ok(width >= last[0] && height >= last[1], tier.id + ' is not smaller than the level before');
    before.set(tier.kind, [width, height]);
    for (const key of [...Object.values(tier.states), tier.frame, tier.damagedFrame]) {
      const part = parts.get(key), [, , wide, tall] = part.atlasRect;
      assert.ok(tall <= HIGHEST, key + ' is ' + tall + ' high');
      assert.deepEqual(part.anchor, [wide / 2, tall], key + ' has its anchor at the bottom middle');
      if (key !== tier.states.destroyed) assert.deepEqual([wide, tall], [width, height], key + ' has the level size');
    }
    const [, , wide, tall] = parts.get(tier.states.destroyed).atlasRect;
    assert.ok(wide === width && tall <= RUIN_HIGHEST, tier.id + ' ruin is ' + wide + ' by ' + tall);
  }
  for (const marker of pack.markers) {
    const part = parts.get(marker.part), [, , wide, tall] = part.atlasRect;
    assert.equal(wide, parts.get(marker.kind + '-1').atlasRect[2], marker.part + ' is as wide as level 1');
    assert.ok(tall >= 14 && tall <= 20, marker.part + ' is ' + tall + ' high');
    assert.deepEqual(part.anchor, [wide / 2, tall]);
  }
});

test('a working frame fills the saw bay, and damage leaves the bay alone', () => {
  for (const tier of pack.tiers.filter((row) => row.working.length > 0)) {
    const level = parts.get(tier.id), [, , width, height] = level.atlasRect;
    const frames = tier.working.map((key) => pixels(key));
    const first = parts.get(tier.working[0]);
    const left = level.anchor[0] - first.anchor[0], top = level.anchor[1] - first.anchor[1];
    const [, , wide, tall] = first.atlasRect;
    assert.ok(left >= 0 && top >= 0 && left + wide <= width && top + tall <= height, tier.id + ' bay is inside');
    assert.ok(left + wide / 2 < width / 2, tier.id + ' bay is on the left side');
    for (const key of tier.working) {
      const part = parts.get(key);
      assert.deepEqual([part.atlasRect[2], part.atlasRect[3], ...part.anchor], [wide, tall, ...first.anchor]);
      assert.ok(pixels(key).every((row) => row.every((colour) => colour !== null)), key + ' has no empty pixel');
    }
    const under = (key) => pixels(key).slice(top, top + tall).map((row) => row.slice(left, left + wide));
    assert.ok(same(under(tier.states.intact), under(tier.states['damage-light'])), tier.id + ' light damage bay');
    assert.ok(same(under(tier.states.intact), under(tier.states['damage-heavy'])), tier.id + ' heavy damage bay');
    frames.forEach((frame, index) => {
      assert.ok(!same(frame, under(tier.states.intact)), tier.working[index] + ' differs from the saw at rest');
      frames.slice(index + 1).forEach((other) => assert.ok(!same(frame, other), tier.id + ' frames differ'));
    });
  }
});

test('the saw moves far enough to be seen, and one pass through the working frames is a loop', () => {
  for (const tier of pack.tiers.filter((row) => row.working.length > 0)) {
    const frames = tier.working.map((key) => pixels(key));
    // The top bar of the saw frame: the highest row under the head beam where the eleven pixels around the blade
    // have one colour that is not the dark of the bay.
    const cut = SAWMILLS[tier.tier - 1].bay.w - 8;
    const bar = (frame) => frame.findIndex((row, index) => index > 0 && !DARK.includes(row[cut - 5])
      && row.slice(cut - 5, cut + 6).every((colour) => colour === row[cut - 5]));
    const places = frames.map(bar);
    assert.ok(places.every((place) => place > 0), tier.id + ' shows the bar of its saw in every frame: ' + places);
    const way = Math.max(...places) - Math.min(...places);
    assert.equal(way, stroke(tier.tier), tier.id + ' saw travels ' + way);
    assert.ok(way >= LEAST_STROKE, tier.id + ' saw travels ' + way + ' pixels');
    assert.equal(places[0], Math.min(...places), tier.id + ' frame 0 is the top of the stroke');
    assert.equal(places[FRAMES / 2], Math.max(...places), tier.id + ' the middle frame is the bottom of the stroke');
    // Down and up are mirror halves, so the pass ends where it began: no jump from the last frame to the first.
    for (let index = 1; index < FRAMES / 2; index++) assert.equal(places[index], places[FRAMES - index], tier.id);
    for (let index = 0; index < FRAMES; index++) {
      const step = Math.abs(places[(index + 1) % FRAMES] - places[index]);
      assert.ok(step <= Math.ceil(way / 2), tier.id + ' frame ' + index + ' jumps ' + step);
    }
    // More than the saw moves: the dust and the drive wheel change from frame to frame left of the saw.
    const wheel = (frame) => JSON.stringify(frame.slice(2, 14).map((row) => row.slice(0, 12)));
    assert.ok(new Set(frames.map(wheel)).size === FRAMES, tier.id + ' drive wheel stands differently in every frame');
  }
});

test('a level picture is painted with many shades', () => {
  for (const tier of pack.tiers) {
    const colours = new Set(pixels(tier.id).flat().filter((colour) => colour !== null));
    assert.ok(colours.size >= LEAST_COLOURS, tier.id + ' has ' + colours.size + ' colours');
  }
});

test('the camp line page reads the real neighbours from their packs', () => {
  const list = neighbours(GAME);
  for (const sheet of ['main', 'defenses', 'world']) {
    assert.ok(list.some((item) => item.sheet === sheet), 'a neighbour from the sheet ' + sheet);
  }
  assert.ok(list.every((item) => item.box.length === 4 && Number.isFinite(item.x) && Number.isFinite(item.y)));
  assert.deepEqual(list.map((item) => item.z), list.map((item) => item.z).sort((one, other) => one - other));
});

test('the watch platforms of the camp line stand on the ground on both sides', () => {
  const sheet = JSON.parse(fs.readFileSync(path.join(GAME, 'content/packs/defenses.json'), 'utf8'));
  const [left, top, width, height] = sheet.parts.find((part) => part.key === 'tower-1').atlasRect;
  const rows = neighbours(GAME).filter((item) => item.sheet === 'defenses' && item.box[0] === left && item.box[1] >= top
    && item.box[1] < top + height);
  for (const mirrored of [true, false]) {
    const side = rows.filter((item) => item.mirrored === mirrored);
    assert.deepEqual(side.map((item) => [item.y, item.box[3]]), [[-height * 2, height], [-2, 1], [-4, 1]]);
    assert.ok(side.every((item) => item.box[2] === width));
  }
});

test('every neighbour of the camp line stands behind the layer of the three buildings', () => {
  const source = fs.readFileSync(path.join(GAME, 'foundation/camp/cues/CampWorldLayer.cs'), 'utf8');
  const buildings = Number(/int Buildings = (\d+);/.exec(source)[1]);
  for (const level of [1, 2, 3]) {
    assert.ok(neighbours(GAME, level).every((item) => item.z < buildings), 'main building of level ' + level);
  }
});

test('every picture stands on the ground, and the six pictures of a level differ', () => {
  for (const key of parts.keys()) {
    assert.ok(pixels(key).at(-1).some((colour) => colour !== null), key + ' has filled pixels in its bottom row');
  }
  for (const tier of pack.tiers) {
    const six = [...Object.values(tier.states), tier.frame, tier.damagedFrame].map((key) => pixels(key));
    six.forEach((one, index) => six.slice(index + 1).forEach((other) => assert.ok(!same(one, other), tier.id)));
  }
});

test('the widest level of each building stands inside the free ground of its site', () => {
  assert.deepEqual(buildings.sites.map((site) => site.kind).sort(), Object.keys(FREE_GROUND).sort());
  for (const site of buildings.sites) {
    const widest = Math.max(...pack.tiers.filter((tier) => tier.kind === site.kind)
      .map((tier) => parts.get(tier.id).atlasRect[2])) / PIXELS_PER_UNIT;
    const [from, to] = FREE_GROUND[site.kind];
    assert.ok(site.x - widest / 2 >= from && site.x + widest / 2 <= to,
      site.id + ' reaches from ' + (site.x - widest / 2) + ' to ' + (site.x + widest / 2));
  }
});
