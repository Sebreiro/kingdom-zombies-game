'use strict';

// Proves the judges of the window rows of the saves with samples, and their names against the source of the game. It
// starts no process and opens no window. The samples in persistence-window/draws.json are records of the real game,
// taken in a run without a window. They prove the judges and are no evidence for a row.

const test = require('node:test');
const assert = require('node:assert/strict');
const {EventEmitter} = require('node:events');
const fs = require('node:fs');
const path = require('node:path');
const network = require('../../tools/lan-checks/network.cjs');
const render = require('../../tools/lan-checks/rendered.cjs');
const window = require('./persistence-window.cjs');

const {paths, sources, sizes, whole} = window;
const gameRoot = path.resolve(__dirname, '../../game');
const samples = JSON.parse(fs.readFileSync(path.join(__dirname, 'persistence-window/draws.json'), 'utf8'));
const sample = name => structuredClone(samples[name] ?? assert.fail('no sample ' + name));
const control = (draw, name) => draw.controls.find(entry => entry.path === name) ?? assert.fail('no control ' + name);

// Moves a control to another place, with everything that the record says about its place.
function place(entry, x, y = entry.y) {
  const [across, down] = [x - entry.x, y - entry.y];
  if (entry.drawn) {
    entry.drawn = {left: entry.drawn.left + across, right: entry.drawn.right + across, top: entry.drawn.top + down,
      bottom: entry.drawn.bottom + down};
  }
  return Object.assign(entry, {x, y});
}

// Puts one more text into a draw, 200 px wide and 40 px high.
function put(draw, name, x, y, changes = {}) {
  draw.controls.push({path: name, x, y, width: 200, height: 40, z: 58, layer: 30, visible: true, focused: false,
    disabled: false, interactive: false, text: 'A text', clipped: false, bounds: null,
    drawn: {left: x - 100, right: x + 100, top: y - 20, bottom: y + 20}, ...changes});
  return draw;
}

const files = new Map();
(function collect(folder) {
  for (const entry of fs.readdirSync(folder, {withFileTypes: true})) {
    const file = path.join(folder, entry.name);
    if (entry.isDirectory()) collect(file);
    else if (/\.(?:cs|tscn)$/.test(entry.name)) files.set(entry.name, file);
  }
})(path.join(gameRoot, 'foundation'));
const sourceOf = name => fs.readFileSync(files.get(name) ?? assert.fail('no source ' + name), 'utf8');

// The names of one list in DrawLayers.cs.
function listed(name) {
  const [, body] = new RegExp('> ' + name + ' \\{ get; \\} = \\[([^\\]]*)\\]').exec(sourceOf('DrawLayers.cs'))
    ?? assert.fail('DrawLayers has no ' + name);
  return [...body.matchAll(/"([^"]+)"/g)].map(([, text]) => text);
}

test('each screen of the drivers is in a list of the observer', () => {
  const known = [...listed('Start'), ...listed('Run'), ...listed('Controls')];
  for (const [name, control] of Object.entries(paths)) {
    assert(known.some(entry => control === entry || control.startsWith(entry + '/')), name + ' ' + control
      + ' is not observed');
  }
});

test('each name of a control stands in the source file that gives it', () => {
  const used = new Map();
  for (const [name, control] of Object.entries(paths)) {
    const parts = control.split('/').filter(Boolean);
    for (const part of parts) {
      const place = sources[parts[0]]?.[part];
      assert(place, name + ' has no source for ' + part);
      assert(sourceOf(place[0]).includes(place[1]), place[0] + ' does not name ' + part);
      used.set(parts[0] + ' ' + part, true);
    }
  }
  for (const [layer, parts] of Object.entries(sources)) {
    for (const part of Object.keys(parts)) assert(used.has(layer + ' ' + part), layer + ' ' + part + ' is not used');
  }
});

test('whole takes a complete screen and names what is wrong with a broken one', () => {
  assert.equal(whole(sample('setup'), paths.setup), null);
  const broken = change => {
    const draw = sample('setup');
    change(name => control(draw, name), draw);
    return whole(draw, paths.setup);
  };
  assert.equal(broken(of => { of('Setup/Title').clipped = true; }), 'Setup/Title is cut');
  assert.equal(broken(of => { place(of(paths.setupBack), 1260); }), 'Setup/Back lies outside');
  assert.equal(broken(of => { place(of(paths.setupReset), 300); }), 'Setup/Reset overlaps Setup/Start');
  assert.equal(broken((of, draw) => {
    put(draw, 'Notices/Box0/Text', 200, 672);
  }), 'Notices/Box0/Text lies over Setup/Start');
  assert.equal(broken((of, draw) => {
    put(draw, 'DamageTint', 200, 672);
  }), null, 'the red edge of a hit covers nothing');
  assert.equal(whole(sample('setup'), 'Load'), 'Load does not show');
  assert.equal(whole({controls: []}, paths.setup), 'Setup does not show');
  assert.equal(whole(null, paths.setup), 'Setup does not show');
  assert.equal(broken(of => { delete of('Setup/Title').clipped; }), 'Setup/Title has no clipped');
  assert.equal(broken(of => { delete of(paths.setupBack).bounds; }), 'Setup/Back has no bounds');
});

// ---------------------------------------------------------------------------------------------------------------
// The size of a window.

const {nonce} = {nonce: '00000000-0000-4000-8000-000000000921'};
function launched(t, options) {
  const directory = fs.mkdtempSync(path.join(require('node:os').tmpdir(), 'kz-window-size-'));
  t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
  let asked = null;
  const child = Object.assign(new EventEmitter(), {pid: 4242, stdout: new EventEmitter(), stderr: new EventEmitter()});
  t.mock.method(require('../../tools/godot-engine.cjs'), 'locate', () => ({native: 'godot', console: 'godot',
    version: 'test'}));
  const context = {root: directory, directory, nonce, env: {}, project: 'game', ...options,
    startGame(engine, args) {
      asked = args;
      return child;
    }};
  const peer = network.launch(context, 'solo', 1234);
  return {peer, args: asked, end: () => child.emit('exit', 0)};
}

test('a start without a size has the same arguments as before, and a large window lives alone', t => {
  const small = launched(t, {rendered: true});
  assert.deepEqual(small.args, ['--path', 'game', '--rendering-method', 'gl_compatibility', '--resolution', '1280x720',
    '--position', '32,120']);
  assert.deepEqual(small.peer.windowSize, sizes.small);
  assert.throws(() => launched(t, {rendered: true, windowSize: [1920, 1080]}), /^Error: WINDOW_SIZE_ALONE$/);
  const quiet = launched(t, {rendered: false, windowSize: [1920, 1080]});
  assert.deepEqual(quiet.args, ['--headless', '--path', 'game'], 'a game without a window has no size');
  small.end();
  const large = launched(t, {rendered: true, windowSize: [1920, 1080]});
  assert.deepEqual(large.args.slice(4, 6), ['--resolution', '1920x1080']);
  assert.throws(() => launched(t, {rendered: true}), /^Error: WINDOW_SIZE_ALONE$/);
  large.end();
  for (const windowSize of [[1920, 720], [1280], 'large', [1920, 1080, 1]]) {
    assert.throws(() => launched(t, {rendered: true, windowSize}), /^Error: WINDOW_SIZE /);
  }
});

test('the slot of a large window must fit the desktop', () => {
  const desktop = [0, 0, 1900, 1780];
  assert.doesNotThrow(() => network.requireSlotsFit(desktop, [0]));
  assert.throws(() => network.requireSlotsFit(desktop, [0], sizes.large), /WINDOW_SLOT_DESKTOP/);
  assert.deepEqual(network.slotBounds(0, sizes.large), {left: 8, top: 0, right: 1976, bottom: 1224});
});

// The input driver with a recorded process in the place of the script.
async function typed(t, windowSize, requests) {
  const directory = fs.mkdtempSync(path.join(require('node:os').tmpdir(), 'kz-window-input-'));
  t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
  const root = path.resolve(__dirname, '../../../..');
  const child = Object.assign(new EventEmitter(), {pid: 77, stdout: new EventEmitter(), stderr: new EventEmitter()});
  const [sent, peer] = [[], {pid: 4242, role: 'solo', windowSlot: 0, windowSize}];
  let args = null;
  const say = row => child.stdout.emit('data', JSON.stringify(row) + '\n');
  child.stdin = {end: () => setImmediate(() => child.emit('exit', 0)), write(line) {
    const row = JSON.parse(line);
    sent.push(row);
    setImmediate(() => say({...row, ok: true, driverPid: child.pid}));
  }};
  const driver = render.driver({root, directory, nonce, env: {}, startInput(command, list) {
    args = list;
    setImmediate(() => say({ready: true, nonce, pid: child.pid, owned: [peer.pid], desktop: [0, 0, 3840, 2160]}));
    return child;
  }}, [peer]);
  await driver.start();
  for (const request of requests) await driver.send(peer, {method: 'physical-SendInput', ...request});
  await driver.close();
  return {args, sent};
}

test('the points of a large window are scaled, and the script gets its size', async t => {
  const requests = [{action: 'click', x: 640, y: 360}, {action: 'pointer', x: 1279, y: 719}, {action: 'pointer', x: 1,
    y: 0}, {action: 'key', key: 13, pressed: true}];
  const points = ({sent}) => sent.filter(row => 'x' in row).map(({x, y}) => [x, y]);
  const large = await typed(t, sizes.large, requests);
  assert.deepEqual(points(large), [[960, 540], [1919, 1079], [2, 0]]);
  assert.deepEqual(large.args.slice(-4), ['-Width', '1920', '-Height', '1080']);
  const small = await typed(t, sizes.small, requests);
  assert.deepEqual(points(small), [[640, 360], [1279, 719], [1, 0]]);
  assert.deepEqual(small.args.slice(-4), ['-OwnedPids', '4242', '-Nonce', nonce], 'no new argument for the normal size');
  const older = await typed(t, undefined, requests);
  assert.deepEqual([points(older), older.args], [points(small), small.args], 'a peer of an older driver has no size');
});
