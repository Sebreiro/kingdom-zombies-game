'use strict';

const assert = require('node:assert/strict');
const {spawnSync} = require('node:child_process');
const crypto = require('node:crypto');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const test = require('node:test');
const {DOCUMENT, GAME, GAP, IMPORT, PIXELS_PER_UNIT, SHEET, outputs, variantAt} = require('./generate.cjs');
const {ABOVE, BELOW, DEEP, HEIGHT, KINDS, PALETTE, VARIANTS, WIDTH} = require('./lib/kinds.cjs');

const SHEET_BUDGET = 700000;
// The least width of a stretch in world units: room for the halves of two joints and some ground of its own.
const LEAST_WIDTH = 5;

const built = outputs();
const svg = built.get(SHEET);
const ground = JSON.parse(built.get(DOCUMENT));

function run(...args) {
  return spawnSync(process.execPath, [path.join(__dirname, 'generate.cjs'), ...args], {encoding: 'utf8'});
}

// The sheet as a grid of colours, read back from the path data: null where no shape covers a pixel.
const grid = (() => {
  const cells = new Array(ground.atlas.width * ground.atlas.height).fill(null);
  for (const [, fill, data] of svg.matchAll(/<path fill="([^"]+)" d="([^"]+)"\/>/g)) {
    for (const [, x, y, width, height] of data.matchAll(/M(\d+) (\d+)h(\d+)v(\d+)h-\d+z/g)) {
      for (let row = Number(y); row < Number(y) + Number(height); row++) {
        cells.fill(fill, row * ground.atlas.width + Number(x), row * ground.atlas.width + Number(x) + Number(width));
      }
    }
  }
  return cells;
})();
const pixels = ([x, y, width, height]) => Array.from({length: height}, (_, row) =>
  grid.slice((y + row) * ground.atlas.width + x, (y + row) * ground.atlas.width + x + width));
const pictures = [...ground.kinds.flatMap(({id, tiles}) => tiles.map((rect, index) => ({key: id + '-' + index, rect}))),
  ...ground.joints.map(({left, right, atlasRect}) => ({key: left + '-to-' + right, rect: atlasRect}))];

test('the generator is deterministic and the game holds its current output', () => {
  assert.deepEqual([...outputs()], [...built]);
  assert.deepEqual([...built.keys()], [SHEET, IMPORT, DOCUMENT]);
  for (const [name, text] of built) {
    assert.equal(fs.readFileSync(path.join(GAME, name), 'utf8'), text, 'GROUND_ART_STALE ' + name);
    assert.ok(!text.includes('\r'), name + ' ends its lines with a line feed');
  }
  const check = run('--check');
  assert.equal(check.status, 0, check.stderr);
  assert.match(check.stdout, /^ground art: 3 files current\n$/);
});

test('the commands write below another folder and report a stale file', () => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'ground-art-'));
  try {
    assert.equal(run('--out', folder).status, 0);
    for (const [name, text] of built) assert.equal(fs.readFileSync(path.join(folder, name), 'utf8'), text);
    fs.appendFileSync(path.join(folder, DOCUMENT), ' ');
    const stale = run('--check', '--out', folder);
    assert.equal(stale.status, 1);
    assert.match(stale.stderr, /^GROUND_ART_STALE content\/world\/ground\.json\n$/);
    assert.equal(run().status, 2);
  } finally {
    fs.rmSync(folder, {recursive: true, force: true});
  }
});

test('the sheet holds only whole-pixel rectangles in colours of the palette', () => {
  assert.ok(Buffer.byteLength(svg) <= SHEET_BUDGET, 'the sheet has ' + Buffer.byteLength(svg) + ' bytes');
  const lines = svg.split('\n');
  assert.match(lines[0], /^<svg xmlns="http:\/\/www\.w3\.org\/2000\/svg" width="\d+" height="\d+" viewBox="0 0 \d+ \d+" shape-rendering="crispEdges">$/);
  assert.deepEqual(lines.slice(-2), ['</svg>', '']);
  for (const line of lines.slice(1, -2)) {
    assert.match(line, /^<path fill="#[0-9a-f]{6}" d="(M\d+ \d+h\d+v\d+h-\d+z)+"\/>$/);
  }
  const palette = new Set(PALETTE);
  for (const colour of new Set(grid.filter(Boolean))) assert.ok(palette.has(colour), colour + ' is not in the palette');
  assert.ok(palette.has(DEEP), 'the deep earth has a colour of the palette');
});

test('the document names the sheet and its pictures, each inside the sheet and apart from the others', () => {
  assert.deepEqual([ground.schemaVersion, ground.id, ground.version, ground.pixelsPerUnit], [1, 'world-ground', 1,
    PIXELS_PER_UNIT]);
  assert.ok(fs.existsSync(path.join(GAME, '..', '..', '..', ground.generator)), 'the generator path exists');
  assert.equal(ground.atlas.path, SHEET);
  assert.equal(ground.atlas.sha256, crypto.createHash('sha256').update(svg, 'utf8').digest('hex'));
  assert.deepEqual(ground.tile, {width: WIDTH, above: ABOVE, below: BELOW, joint: WIDTH / 2});
  assert.equal(ground.deep, DEEP);
  assert.deepEqual(ground.kinds.map(({id, step}) => [id, step]), KINDS.map(({id, step}) => [id, step]));
  assert.equal(new Set(pictures.map(({key}) => key)).size, pictures.length, 'every picture is there once');
  for (const {id, tiles} of ground.kinds) {
    assert.deepEqual(tiles.map(([, , width, height]) => [width, height]), Array(VARIANTS).fill([WIDTH, HEIGHT]), id);
  }
  for (const {atlasRect: [, , width, height]} of ground.joints) assert.deepEqual([width, height], [WIDTH / 2, HEIGHT]);
  for (const {key, rect: [x, y, width, height]} of pictures) {
    assert.ok(x >= GAP && y >= GAP && x + width + GAP <= ground.atlas.width && y + height + GAP <= ground.atlas.height, key);
    for (const {key: other, rect: [left, top, across, down]} of pictures) {
      assert.ok(other === key || x + width + GAP <= left || left + across + GAP <= x || y + height + GAP <= top
        || top + down + GAP <= y, key + ' is too close to ' + other);
    }
  }
});

test('every picture is whole below the ground line, and the variants of a kind differ', () => {
  for (const {key, rect} of pictures) {
    const rows = pixels(rect);
    assert.ok(rows.slice(ABOVE).every((row) => row.every(Boolean)), key + ' has a hole in the ground');
    assert.ok(rows[0].some((colour) => colour === null), key + ' leaves room above what grows on it');
  }
  for (const {id, tiles} of ground.kinds) {
    assert.equal(new Set(tiles.map((rect) => JSON.stringify(pixels(rect)))).size, VARIANTS, id);
  }
});

test('the stretches cover the map from edge to edge, and every two that meet have a joint', () => {
  assert.deepEqual(ground.edges, [-320, 320]);
  assert.equal(ground.stretches[0].from, ground.edges[0]);
  assert.equal(ground.stretches.at(-1).to, ground.edges[1]);
  const met = new Set();
  for (const [index, {from, to, kind}] of ground.stretches.entries()) {
    assert.ok([from, to].every(Number.isInteger) && to - from >= LEAST_WIDTH, kind + ' from ' + from + ' to ' + to);
    assert.ok(ground.kinds.some(({id}) => id === kind), kind + ' is a kind');
    if (!index) continue;
    const before = ground.stretches[index - 1];
    assert.equal(from, before.to, 'no gap at ' + from);
    assert.notEqual(kind, before.kind, 'a border at ' + from);
    met.add(before.kind + '-to-' + kind);
  }
  assert.deepEqual(ground.joints.map(({left, right}) => left + '-to-' + right).sort(), [...met].sort());
  assert.deepEqual([...new Set(ground.stretches.map(({kind}) => kind))].sort(), ground.kinds.map(({id}) => id).sort(),
    'every kind lies somewhere on the map');
});

test('the variant of a tile is one of the three for every start and number', () => {
  for (let start = -320; start < 320; start++) {
    const row = Array.from({length: 12}, (_, index) => variantAt(start, index));
    assert.ok(row.every((variant) => [0, 1, 2].includes(variant)), start + ': ' + row);
    assert.equal(new Set(row).size, VARIANTS, 'a long stretch from ' + start + ' shows every variant');
  }
});
