'use strict';

const assert = require('node:assert/strict');
const {spawnSync} = require('node:child_process');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const test = require('node:test');
const {REGIONS, RESOURCE_DIR, SHEET, outputs} = require('./generate.cjs');

const GAME = path.resolve(__dirname, '..', '..', 'game');
const SVG = 'last-camp.svg';

const built = outputs();
const svg = built.get(SVG);

function run(...args) {
  return spawnSync(process.execPath, [path.join(__dirname, 'generate.cjs'), ...args], {encoding: 'utf8'});
}

// The shapes of one region: the text between its group tags, one entry per drawn element.
function shapes(name) {
  const group = new RegExp('<g id="' + name + '"[^>]*>([\\s\\S]*?)</g>').exec(svg);
  assert.ok(group, 'group ' + name);
  return [...group[1].matchAll(/<(\w+) ([^>]*?)\/>/g)].map(([, tag, attributes]) => ({tag, attributes}));
}

function value(shape, name) {
  const found = new RegExp('(?:^| )' + name + '="([^"]*)"').exec(shape.attributes);
  assert.ok(found, shape.tag + ' ' + name);
  return found[1];
}

// The box around a shape [left, top, right, bottom]. A path curve stays inside the box of its control points.
function box(shape) {
  const number = (name) => Number(value(shape, name));
  if (shape.tag === 'rect') {
    return [number('x'), number('y'), number('x') + number('width'), number('y') + number('height')];
  }
  if (shape.tag === 'ellipse') {
    return [number('cx') - number('rx'), number('cy') - number('ry'), number('cx') + number('rx'),
      number('cy') + number('ry')];
  }
  assert.equal(shape.tag, 'path', 'a known shape');
  const drawn = value(shape, 'd');
  assert.match(drawn, /^[MLQCZ0-9 .]+$/, 'absolute commands and positive numbers only');
  const points = drawn.match(/[0-9.]+/g).map(Number);
  const xs = points.filter((_, index) => index % 2 === 0);
  const ys = points.filter((_, index) => index % 2 === 1);
  return [Math.min(...xs), Math.min(...ys), Math.max(...xs), Math.max(...ys)];
}

test('the generator is deterministic and the game holds its current output', () => {
  assert.deepEqual([...outputs()], [...built]);
  assert.deepEqual([...built.keys()], [SVG, SVG + '.import']);
  for (const [name, text] of built) {
    assert.equal(fs.readFileSync(path.join(GAME, RESOURCE_DIR, name), 'utf8'), text, 'INTERFACE_ART_STALE ' + name);
  }
  const check = run('--check');
  assert.equal(check.status, 0, check.stderr);
});

test('the check names a file with one changed byte', () => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'interface-art-'));
  try {
    assert.equal(run('--out', folder).status, 0);
    assert.equal(run('--check', '--out', folder).status, 0);
    fs.writeFileSync(path.join(folder, SVG), svg.replace('<svg', '<svG'));
    const stale = run('--check', '--out', folder);
    assert.equal(stale.status, 1);
    assert.equal(stale.stderr, 'INTERFACE_ART_STALE ' + SVG + '\n');
  } finally {
    fs.rmSync(folder, {recursive: true, force: true});
  }
});

test('every generated file follows the repository text format', () => {
  for (const [name, text] of built) {
    assert.ok(text.endsWith('\n') && !text.endsWith('\n\n'), 'final newline ' + name);
    assert.ok(!text.includes('\r') && !text.includes('\t'), 'LF and no tabs ' + name);
    assert.ok(!/[ ]\n/.test(text), 'no trailing whitespace ' + name);
  }
});

test('the sheet draws only plain shapes from itself', () => {
  assert.ok(svg.startsWith('<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="640"'));
  assert.deepEqual(SHEET, [1024, 640]);
  assert.ok(!/<(?:filter|image|script|text|tspan|use|style|foreignObject)\b|href/i.test(svg));
  const tags = new Set([...svg.matchAll(/<(\w+)/g)].map(([, tag]) => tag));
  assert.deepEqual([...tags].sort(),
    ['defs', 'ellipse', 'g', 'linearGradient', 'path', 'radialGradient', 'rect', 'stop', 'svg']);
  assert.ok(!/ stroke/.test(svg), 'a stroke would draw outside the box of its shape');
});

test('every shape stays inside its own region', () => {
  assert.deepEqual(REGIONS, {
    rust: [0, 0, 640, 640], 'blood-a': [656, 0, 176, 176], 'blood-b': [848, 0, 176, 144], smear: [656, 192, 352, 96],
  });
  for (const [name, [x, y, width, height]] of Object.entries(REGIONS)) {
    const drawn = shapes(name);
    assert.ok(drawn.length >= 5, name + ' is drawn');
    for (const shape of drawn) {
      const [left, top, right, bottom] = box(shape);
      assert.ok(left >= x && top >= y && right <= x + width && bottom <= y + height && right > left && bottom > top,
        name + ' ' + shape.tag + ' ' + shape.attributes);
    }
  }
  const all = Object.keys(REGIONS).reduce((sum, name) => sum + shapes(name).length, 0);
  assert.equal([...svg.matchAll(/<(?:rect|ellipse|path)\b/g)].length, all, 'no shape outside a region');
});

test('the game draws the rust and the splash from the regions of the sheet', () => {
  const painter = fs.readFileSync(path.join(GAME, 'foundation', 'style', 'StylePainter.cs'), 'utf8');
  const drawn = [...painter.matchAll(
    /Rect2 (\w+) = new\(x: (\d+), y: (\d+), width: (\d+), height: (\d+)\);/g)]
    .map(([, name, ...numbers]) => [name, numbers.map(Number)]);
  assert.deepEqual(drawn, [['_rust', REGIONS.rust], ['_splash', REGIONS['blood-a']]]);
});

test('the rust holds 40 to 60 soft patches and about 20 streaks', () => {
  const rust = shapes('rust');
  const patches = rust.filter((shape) => /patch/.test(value(shape, 'fill')));
  const streaks = rust.filter((shape) => /streak/.test(value(shape, 'fill')));
  assert.equal(patches.length + streaks.length, rust.length);
  assert.ok(patches.length >= 40 && patches.length <= 60, 'patches ' + patches.length);
  assert.ok(streaks.length >= 18 && streaks.length <= 22, 'streaks ' + streaks.length);
});
