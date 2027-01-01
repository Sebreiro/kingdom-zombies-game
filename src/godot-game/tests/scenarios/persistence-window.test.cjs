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
const solo = require('./persistence-solo.cjs');
const surfaces = require('./persistence-surfaces.cjs');
const run = require('./survivors-rendered.cjs');
const steps = require('./persistence-steps.cjs');
const lan = require('./persistence-lan.cjs');
const dgram = require('node:dgram');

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
  const undrawn = sample('setup');
  for (const entry of undrawn.controls) entry.drawn = null;
  assert.equal(whole(undrawn, paths.setup), 'Setup draws nothing');
  assert.equal(whole(null, paths.setup), 'Setup does not show');
  assert.equal(broken(of => { delete of('Setup/Title').clipped; }), 'Setup/Title has no clipped');
  assert.equal(broken(of => { delete of(paths.setupBack).bounds; }), 'Setup/Back has no bounds');
});

// ---------------------------------------------------------------------------------------------------------------
// The judges of the two rows on normal screens.

const bent = (value, change) => { const copy = structuredClone(value); change(copy); return copy; };
const {clockWent, escapeStep, sixFacts, threeLooks, looksOf, selectorRows, openOf} = window;

test('clockWent takes a clock that went on and refuses a pause, another run and a half record', () => {
  const good = {before: {Run: 'one', Real: 10_000, World: 4000}, after: {Run: 'one', Real: 12_100, World: 6050}};
  assert.equal(clockWent(good), null);
  assert.equal(clockWent(bent(good, ({after}) => { after.World = 5400; })), 'the clock went on by 1400 ms only');
  assert.equal(clockWent(bent(good, ({after}) => { after.World = 4000; })), 'the clock went on by 0 ms only');
  assert.equal(clockWent(bent(good, ({after}) => { after.Real = 11_900; })), 'the surface was open for 1900 ms only');
  assert.equal(clockWent(bent(good, ({after}) => { after.Run = 'two'; })), 'another run is open');
  for (const name of ['Run', 'Real', 'World']) {
    assert.notEqual(clockWent(bent(good, ({after}) => { delete after[name]; })), null, 'a record without ' + name);
  }
  assert.notEqual(clockWent({before: good.before}), null);
});

const world = {persistence: {Screen: 'World', Load: null}, runMenu: {Open: false, Page: 'Main'}, inventoryOpen: false,
  campWindow: {Open: false, Site: null}, campaign: {Map: {Open: false}, Targets: {Open: false},
    Outcome: {Card: false, Screen: false}}};
const playing = change => openOf(bent(world, change));
test('escapeStep follows the table of the panels', () => {
  const plain = playing(() => {});
  const main = playing(row => { row.runMenu.Open = true; });
  const steps = [
    ['play opens the menu', plain, main],
    ['the menu closes', main, plain],
    ['a page goes back', playing(row => { row.runMenu = {Open: true, Page: 'Sound'}; }), main],
    ['a running exit save stays', playing(row => { row.runMenu = {Open: true, Page: 'Saving'}; }), null],
    ['a failed exit returns to play', playing(row => { row.runMenu = {Open: true, Page: 'ExitFailed'}; }), plain],
    ['the list of targets closes', playing(row => { row.campaign.Targets.Open = true; }), plain],
    ['the map closes', playing(row => { row.campaign.Map.Open = true; }), plain],
    ['the inventory closes', playing(row => { row.inventoryOpen = true; }), plain],
    ['the camp window closes', playing(row => { row.campWindow.Open = true; }), plain],
    ['a defeat stays', playing(row => { row.campaign.Outcome.Screen = true; }), null],
    ['the card gives the menu', playing(row => { row.campaign.Outcome.Card = true; }),
      playing(row => { row.campaign.Outcome.Card = true; row.runMenu.Open = true; })],
    ['the question of Load closes', playing(row => { row.persistence = {Screen: 'Load', Load: {Question: 'Save'}}; }),
      playing(row => { row.persistence = {Screen: 'Load', Load: {Question: 'None'}}; })],
    ['the main menu never quits', playing(row => { row.persistence.Screen = 'Menu'; }), null],
    ['a page of the settings card goes back', playing(row => { row.persistence.Screen = 'Menu';
      row.runMenu = {Open: true, Page: 'Picture'}; }), playing(row => { row.persistence.Screen = 'Menu';
      row.runMenu = {Open: true, Page: 'Settings'}; })],
  ];
  for (const [name, before, after] of steps) assert.equal(escapeStep({before, after: after ?? before}), null, name);
  const inventory = playing(row => { row.inventoryOpen = true; });
  assert.equal(escapeStep({before: inventory, after: inventory}), 'after Escape Panel is inventory and not none');
  assert.equal(escapeStep({before: inventory, after: main}), 'after Escape Menu is Main and not none',
    'Escape on a panel opens no menu');
  assert.notEqual(escapeStep({before: main, after: bent(plain, open => { delete open.Map; })}), null);
  assert.notEqual(escapeStep({before: plain}), null);
});

test('sixFacts needs the kind, the day, the time, the run, the result and the state of a save', () => {
  const rows = ['Manual save · Day 1 | 2026-12-31 05:34 | Camp · In progress · Compatible',
    'Autosave · Day 12 | 2026-12-31 05:34 | Camp · night | Victory · Victory · Damaged',
    'Exit save · Day 3 night | 2026-12-31 05:34 | \u5e9f\u571f · In progress · Incompatible'];
  assert.deepEqual(rows.map(sixFacts), [null, null, null]);
  assert.equal(sixFacts(sample('load').input.persistence.Load.Row), null, 'the row of a real save');
  const [row] = rows;
  for (const [fact, broken] of [['kind', row.replace('Manual save', 'Save')], ['day', row.replace('Day 1', '')],
    ['time', row.replace(' 05:34', '')], ['run', row.replace('Camp · ', '')], ['result', row.replace(' In progress ·',
      '')], ['state', row.replace(' · Compatible', '')]]) {
    assert.match(sixFacts(broken) ?? 'null', /has not its six facts/, 'a row without its ' + fact);
  }
  assert.equal(sixFacts(row.replace('Camp', '  ')), 'the row names no run');
  assert.equal(sixFacts(undefined), 'there is no row');
});

test('threeLooks needs the focus, the main button and the selected row at three places', () => {
  assert.equal(threeLooks(sample('load')), null);
  assert.equal(threeLooks(sample('setup')), null);
  assert.deepEqual(Object.keys(looksOf(sample('load'))), ['focus', 'main', 'selected']);
  const broken = change => {
    const draw = sample('load');
    change(draw);
    return threeLooks(draw);
  };
  const focusOn = (draw, name) => {
    for (const entry of draw.controls) entry.focused = entry.path === name;
  };
  assert.equal(broken(draw => focusOn(draw, 'nothing')), 'the screen shows no focus');
  assert.equal(broken(draw => { control(draw, paths.loadSolo).visible = false; }), 'the screen shows no main');
  assert.equal(broken(draw => { draw.input.persistence.Load.Row = null; }), 'the screen shows no selected');
  assert.equal(broken(draw => focusOn(draw, paths.loadSolo)), 'focus has the place of another look');
  assert.equal(broken(draw => focusOn(draw, paths.loadSaves + '0')), 'focus has the place of another look');
  assert.equal(threeLooks({controls: []}), 'the screen shows no focus');
});

test('selectorRows needs the rows of the record in their order beside the survivor', () => {
  assert.equal(selectorRows(sample('targets')), null);
  const broken = change => {
    const draw = sample('targets');
    change(draw, draw.input.campaign.Targets);
    return selectorRows(draw);
  };
  assert.match(broken((draw, list) => { list.Rows.reverse(); }), /^the list shows /);
  assert.match(broken((draw, list) => { list.Rows.pop(); }), /^the list shows /);
  assert.match(broken(draw => { control(draw, paths.targetRows + '1/Text').visible = false; }), /^the list shows /);
  assert.equal(broken((draw, list) => { list.Open = false; }), 'the record has no open list');
  assert.equal(broken((draw, list) => { delete list.Rows; }), 'the record has no open list');
  assert.equal(broken(draw => { draw.actors[0].screenX = 360; }), 'the list covers the own survivor');
  assert.equal(broken(draw => { draw.actors = []; }), 'the draw has no own survivor');
});

test('play goes on behind each surface that R20 names', () => {
  const {surfacesOfPlay, caseAllowanceMs} = solo.helpers;
  assert.deepEqual([...new Set(surfacesOfPlay.map(({part}) => part))].sort(), ['in-run menu', 'inventory',
    'running save', 'settings pages', 'victory card']);
  assert.deepEqual(surfacesOfPlay.map(({name}) => name), ['inventory', 'camp', 'map', 'menu', 'sound', 'controls',
    'save', 'card']);
  const known = Object.keys(openOf(world));
  for (const surface of surfacesOfPlay) {
    assert.equal(typeof surface.open, 'function', surface.name + ' has no way in');
    assert(Object.keys(surface.step).length && Object.keys(surface.step).every(name => known.includes(name)),
      surface.name + ' has no step of Escape');
    assert(listed('Run').includes(surface.layer), surface.layer + ' is not observed');
  }
  assert.deepEqual(Object.keys(solo.cases).sort(), Object.keys(caseAllowanceMs).sort(), 'each row has an allowance');
  assert.equal(solo.budgetMs(['persistence.solo.screens', 'persistence.solo.play-on']), 880_000);
  assert.throws(() => solo.budgetMs(['persistence.solo.nothing']), /PERSISTENCE_BUDGET_CASE/);
  assert.throws(() => solo.budgetMs([]), /PERSISTENCE_BUDGET_SELECTION/);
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

// The input driver with a recorded process in the place of the script. The driver starts on Windows only, and no script
// runs here, so each system gives the name of Windows while the test runs and proves the same on all of them.
async function typed(t, windowSize, requests) {
  const platform = Object.getOwnPropertyDescriptor(process, 'platform');
  Object.defineProperty(process, 'platform', {...platform, value: 'win32'});
  t.after(() => Object.defineProperty(process, 'platform', platform));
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

// ---------------------------------------------------------------------------------------------------------------
// The walk over all screens.

// A draw record has no colours. So each writer of a label of the start scene must say whether its text is an error.
// Three lines never tell a failure: the name of the player, the address of a session and the offer to load a run.
test('MessageLines_EachWriter_SaysWhetherItIsAnError', () => {
  const line = /GetNode<Label>\(path: "([^"]+)"\)\.Text = (?!"";)/g;
  const folders = ['menu', 'setup'].map(name => path.join(gameRoot, 'foundation', name));
  const texts = folders.flatMap(folder => fs.readdirSync(folder).filter(name => name.endsWith('.cs'))
    .map(name => [name, fs.readFileSync(path.join(folder, name), 'utf8')]));
  const plain = texts.flatMap(([name, text]) => [...text.matchAll(line)].map(match => `${name} ${match[1]}`)).sort();
  assert.deepEqual(plain, ['FoundationMenu.cs Browser/Summary', 'MenuBrowserPane.cs Browser/Detail',
    'MenuRecoveryPane.cs Recovery/Text']);
  const told = texts.filter(([, text]) => /StartLook\.Tell\(/.test(text)).map(([name]) => name).sort();
  assert.deepEqual(told, ['FoundationMenu.cs', 'LoadScreen.cs', 'MenuBrowserPane.cs', 'MenuHomePane.cs',
    'MenuProfilePane.cs', 'RunJoin.cs']);
});

const catalog = file => JSON.parse(fs.readFileSync(path.join(gameRoot, 'content/text', file), 'utf8')).rows;
const wanted = {
  'Main menu': ['menu', 'settings', 'sound', 'picture', 'controls'],
  'Run settings and hosting': ['setup-solo', 'setup-wrong', 'setup-locked'],
  HUD: ['play', 'save-notice'],
  'Main-building people menu': ['people'],
  'Food-sale menu': ['food'],
  Inventory: ['inventory'],
  'Shared stash': ['stash'],
  'Nearby NPC / corpse / loot pile': ['corpse'],
  'Construction site / structure': ['site-built', 'site-empty'],
  'Rally point': ['rally'],
  Minimap: ['strip', 'map', 'map-note'],
  Spectator: ['spectator'],
  'Save/load': ['load-empty', 'load', 'load-foreign', 'load-damaged', 'question'],
  'Victory / defeat': ['victory', 'victory-inventory', 'defeat'],
  'LAN list': ['lan-empty', 'joining'],
  'In-run menu': ['run-menu', 'run-menu-end', 'leave', 'exit-failed'],
  'Target selector': ['targets'],
};

/** The names of the table of section 13.1, as the specification has them. */
function requiredSurfaces() {
  const text = fs.readFileSync(path.resolve(gameRoot, '../../../specs/0.1/initial-spec.md'), 'utf8');
  const [section] = text.split(/^### 13\.1 /m)[1].split(/^### /m);
  return section.split('\n').filter(line => line.startsWith('| ')).slice(2).map(line => line.split('|')[1].trim());
}

test('the walk has each surface of section 13.1 of the specification, by its name', () => {
  const lacks = table => {
    for (const surface of new Set([...requiredSurfaces(), ...Object.keys(wanted)])) {
      const names = table.filter(view => view.surface === surface).map(({name}) => name);
      const missing = (wanted[surface] ?? ['?']).find(name => !names.includes(name));
      if (missing) return surface + ' has no view ' + missing;
    }
    return table.find(({surface}) => !Object.hasOwn(wanted, surface))?.surface ?? null;
  };
  assert.equal(requiredSurfaces().length, 14);
  assert.equal(lacks(surfaces.views), null);
  for (const [index, view] of surfaces.views.entries()) {
    assert.equal(lacks(surfaces.views.toSpliced(index, 1)), view.surface + ' has no view ' + view.name);
  }
});

test('each view of the walk has a way in and texts that both catalogs have', () => {
  const texts = {short: catalog('en.json'), long: catalog('expanded.json')};
  const names = surfaces.views.map(({name}) => name);
  assert.equal(new Set(names).size, names.length, 'two views share a name');
  const known = ['Start', 'Run', 'Controls'].flatMap(listed);
  for (const view of surfaces.views) {
    assert.equal(typeof view.open, 'function', view.name + ' has no way in');
    assert(view.texts.length || view.name === 'strip', view.name + ' proves no text');
    for (const id of view.texts) {
      for (const rows of Object.values(texts)) assert(rows.some(entry => entry.id === id), view.name + ': no text ' + id);
    }
    for (const layer of [view.layer, view.behind ?? []].flat()) {
      assert(known.some(name => layer === name || layer.startsWith(name + '/') || name.startsWith(layer + '/')), view.name + ': ' + layer
        + ' is not observed');
    }
  }
});

// The label of a step button has no room in 48 px. Its sign stands first and stays in view (U-168).
test('the step buttons of the settings may end a long text with an ellipsis, and nothing else there may', () => {
  const long = '+ — Extended inspection label: +';
  const cut = (name, changes = {}) => {
    const draw = sample('setup');
    Object.assign(control(draw, name), {text: long, clipped: true, shortened: true, ...changes});
    return whole(draw, paths.setup);
  };
  for (const name of ['NightLength/Plus', 'NightLength/Minus', 'StartNight/Plus']) {
    const button = paths.setupRows + name;
    assert.equal(cut(button), null, name);
    assert.equal(cut(button, {shortened: false}), button + ' is cut', name + ' without an ellipsis');
    assert.equal(cut(button, {text: '+'}), button + ' is cut', name + ' with the delivered sign');
  }
  for (const name of [paths.setupRows + 'NightLength/Label', paths.setupRows + 'NightLength/Field',
    paths.setupRows + 'NightLength/Lines/Range', paths.setupStart, paths.setupReset, 'Setup/Title']) {
    assert.equal(cut(name), name + ' is cut');
  }
});

// The list of targets is 320 px wide, and its title has one line (U-176). The rows are higher instead.
test('the title of the list of targets may end a long text with an ellipsis, and its rows may not', () => {
  const long = 'Choose what to use - Extended inspection label: Choose what to use';
  const cut = (name, changes = {}) => {
    const draw = sample('targets');
    Object.assign(control(draw, name), {text: long, clipped: true, shortened: true, ...changes});
    return whole(draw, 'TargetSelector');
  };
  const title = 'TargetSelector/Title', row = 'TargetSelector/Rows/0/Text';
  assert.equal(cut(title), null);
  assert.equal(cut(title, {shortened: false}), title + ' is cut');
  assert.equal(cut(title, {text: 'Choose what to use'}), title + ' is cut', 'the delivered title');
  assert.equal(cut(row), row + ' is cut');
});

test('a panel of the camp or the bags may end a long text with an ellipsis, and no delivered text may', () => {
  const draw = sample('load');
  const heading = control(draw, 'Load/SavesTitle');
  heading.clipped = heading.shortened = true;
  const delivered = heading.text;
  heading.text += ' - Extended inspection label';
  assert.equal(whole(draw, paths.load), 'Load/SavesTitle is cut');
  for (const entry of draw.controls) entry.path = entry.path.replace(/^Load(?=\/|$)/, 'CampWindow');
  assert.equal(whole(draw, 'CampWindow'), null);
  const long = heading.text;
  heading.text = long.toUpperCase();
  assert.equal(whole(draw, 'CampWindow'), null, 'a tab of the camp has its text in capitals');
  for (const text of [delivered, delivered.toUpperCase()]) {
    heading.text = text;
    assert.equal(whole(draw, 'CampWindow'), 'CampWindow/SavesTitle is cut', 'a delivered text: ' + text);
  }
  heading.text = long;
  heading.shortened = false;
  assert.equal(whole(draw, 'CampWindow'), 'CampWindow/SavesTitle is cut');
});

test('Escape goes from the settings of a save back to the saves', () => {
  const before = {...openOf(world), Screen: 'Setup', Locked: true};
  assert.equal(escapeStep({before, after: {...before, Screen: 'Load', Locked: false}}), null);
  assert.match(escapeStep({before, after: {...before, Screen: 'Menu', Locked: false}}), /^after Escape Screen is Menu/);
});

test('says finds the text of the catalog that the game reads', () => {
  const rows = catalog('en.json'), long = catalog('expanded.json');
  const draw = sample('load');
  assert.equal(window.says(draw, paths.load, 'load.title', rows), null);
  assert.equal(window.says(draw, paths.load, 'load.saves', rows), null, 'a text with a name in it');
  assert.equal(window.says(draw, paths.load, 'load.title', long), 'Load does not say load.title',
    'the short text is not the long one');
  assert.equal(window.says(draw, paths.load, 'join.title', rows), 'Load does not say join.title');
  assert.equal(window.says(draw, 'Menu', 'load.title', rows), 'Menu does not say load.title', 'another layer has it');
  control(draw, 'Load/Title').visible = false;
  assert.equal(window.says(draw, paths.load, 'load.title', rows), 'Load does not say load.title');
  assert.throws(() => window.says(draw, paths.load, 'load.nothing', rows), /the catalog has no load.nothing/);
  assert.throws(() => window.says(draw, paths.load, 'camp.people.name-suffix', rows), /has no words/);
});

test('a view needs its texts and one button of each name that can be pressed', () => {
  const rows = catalog('en.json');
  const view = {name: 'load', layer: paths.load, texts: ['load.title', 'load.back'], buttons: ['Back', 'Solo']};
  const fault = (change, other = {}) => {
    const draw = sample('load');
    change(draw);
    return surfaces.viewFault(draw, {...view, ...other}, rows);
  };
  assert.equal(fault(() => {}), null);
  assert.equal(fault(() => {}, {texts: ['join.title']}), 'load does not say join.title');
  assert.equal(fault(() => {}, {buttons: ['Retry']}), 'load has 0 buttons Retry');
  assert.equal(fault(draw => { draw.controls.push({...control(draw, 'Load/Back'), path: 'Load/Other/Back'}); }),
    'load has 2 buttons Back');
  assert.match(fault(draw => { control(draw, 'Load/Back').disabled = true; }), /^Load\/Back is disabled/);
  assert.equal(fault(draw => { control(draw, 'Load/Back').text = ' '; }, {texts: ['load.title']}),
    'Load/Back has no text');
  const scrolled = missing => fault(draw => {
    const button = control(draw, 'Load/Back');
    const [left, top] = [button.x - button.width / 2, button.y - button.height / 2];
    button.drawn = {left, top: top + missing, right: left + button.width, bottom: top + button.height};
  });
  assert.equal(scrolled(1), null);
  assert.equal(scrolled(2), 'Load/Back is not drawn whole');
});

// The game takes one letter with each draw, as on a slow frame.
test('write waits until the field with the focus shows the whole text', async t => {
  const peer = {role: 'host'};
  const typing = (text, letters = text.length) => {
    const shown = [...Array(letters)].map((_, index) => text.slice(0, index + 1));
    const draws = (shown.length ? shown : ['']).map((part, index) => ({drawFrame: index + 2, input: {}, controls: [
      {path: 'Browser/Other', visible: true, focused: false, text},
      {path: 'Browser/Address', visible: true, focused: true, text: part}]}));
    const sent = [];
    t.mock.method(run, 'last', () => ({drawFrame: 1}));
    t.mock.method(run, 'press', async () => {});
    t.mock.method(run, 'tap', async (state, who, code) => { sent.push(code); });
    t.mock.method(run, 'send', async (state, who, request) => { sent.push(request); });
    t.mock.method(run, 'after', async (who, rule, label, before) => {
      const draw = draws.find(next => next.drawFrame > before && rule(next));
      if (!draw) throw new Error('RENDERED_DEADLINE ' + label);
      sent.push('shown ' + draw.drawFrame);
      return draw;
    });
    return steps.write({}, peer, text).then(() => sent);
  };
  assert.deepEqual(await typing('127.0.0.1:60123'), [65, {action: 'text', text: '127.0.0.1:60123'}, 'shown 16']);
  assert.deepEqual(await typing(''), [65, 46, 'shown 2'], 'an empty text');
  await assert.rejects(typing('127.0.0.1:60123', 12), /RENDERED_DEADLINE the field shows its text/);
});

test('the picture of the large window shows the same units, only larger', () => {
  const {sameUnits} = solo.helpers;
  const draw = sample('load');
  control(draw, 'Load/Back').path = paths.menuStart;
  Object.assign(draw, {width: 1280, height: 720, imageWidth: 1920, imageHeight: 1080});
  const [left, right, top, bottom] = [32, 632, 264, 328];
  Object.assign(control(draw, paths.menuStart), {x: (left + right) / 2, y: (top + bottom) / 2, width: right - left,
    height: bottom - top});
  const bad = change => { const other = structuredClone(draw); change(other); return sameUnits(other, sizes.large); };
  assert.equal(sameUnits(draw, sizes.large), null);
  assert.equal(sameUnits(draw, sizes.small), 'the picture has 1920x1080 pixels');
  assert.equal(bad(other => { other.width = 1920; }), 'the game does not count in 1280x720');
  assert.equal(bad(other => { control(other, paths.menuStart).x += 3; }), 'the left edge of New solo run is at 35');
  assert.equal(bad(other => { control(other, paths.menuStart).visible = false; }), 'New solo run does not show');
});

test('each row of the walk runs alone, and the two differ only in the size of the window', () => {
  const {preparation, surfacesId, largeId, caseAllowanceMs, walkSizes} = solo.helpers;
  const [small, large] = [preparation([surfacesId]), preparation([largeId])];
  assert.equal(small.windowSize, undefined);
  assert.deepEqual(large.windowSize, sizes.large);
  assert.equal(typeof small.prepare, 'function');
  assert.equal(typeof large.prepare, 'function');
  assert.deepEqual(preparation(['persistence.solo.screens']), {windowSize: undefined, prepare: null});
  for (const list of [[surfacesId, largeId], [surfacesId, 'persistence.solo.screens'], ['persistence.solo.play-on',
    largeId]]) assert.throws(() => preparation(list), /^Error: PERSISTENCE_SELECTION /);
  assert.equal(caseAllowanceMs[surfacesId], caseAllowanceMs[largeId]);
  assert.deepEqual(walkSizes, {[surfacesId]: sizes.small, [largeId]: sizes.large});
});

// ---------------------------------------------------------------------------------------------------------------
// The rows on the LAN.

const {warned, stillQuiet, labelled, addressLine, joinLook, joinShown, hostLost} = window;
const lanRows = catalog('en.json');
const runName = '\u5e9f\u571f'.repeat(20);
const guestName = 'Anna \u0410\u043d\u043d\u0430 \u68ee\u6797';
const changed = (name, change) => { const draw = sample(name); change(draw); return draw; };
const clock = 'RunHud/ClockBackplate/Clock';

test('warned needs each of the three warnings over an open inventory', () => {
  const lostName = 'Guest 2';
  const cases = {
    hit: [draw => put(draw, 'DamageTint/HealthPulse', 150, 40), {}],
    dusk: [() => {}, {}],
    lost: [() => {}, {name: lostName}],
  };
  const drawOf = kind => changed(kind === 'lost' ? 'lost' : 'dusk', cases[kind][0]);
  for (const [kind, [, {name}]] of Object.entries(cases)) {
    assert.equal(warned(drawOf(kind), kind, lanRows, name), null, kind);
    const closed = drawOf(kind);
    closed.input.inventoryOpen = false;
    assert.equal(warned(closed, kind, lanRows, name), 'the inventory is not open', kind);
  }
  assert.equal(warned(sample('dusk'), 'hit', lanRows), 'no edge of the view and no health meter shows the hit');
  assert.match(warned(changed('dusk', draw => { control(draw, clock).text = 'Day 1 · Daylight 2:00 · Stage 1'; }), 'dusk',
    lanRows), /^the clock says Day 1/);
  assert.equal(warned(changed('dusk', draw => { control(draw, clock).clipped = true; }), 'dusk', lanRows),
    'the clock is cut');
  assert.equal(warned(changed('dusk', draw => { place(control(draw, clock), 640, 40); }), 'dusk', lanRows),
    'the clock is not in the bottom row');
  assert.equal(warned(changed('dusk', draw => { control(draw, clock).visible = false; }), 'dusk', lanRows),
    'no clock shows');
  assert.equal(warned(sample('dusk'), 'lost', lanRows, lostName), 'nobody reads "Guest 2 lost connection"');
  assert.equal(warned(sample('lost'), 'lost', lanRows, 'Guest 3'), 'nobody reads "Guest 3 lost connection"');
  assert.equal(warned(sample('lost'), 'lost', lanRows), 'no name is given');
  const notice = draw => draw.controls.find(entry => entry.text === lostName + ' lost connection');
  assert.equal(warned(changed('lost', draw => { notice(draw).clipped = true; }), 'lost', lanRows, lostName),
    'the notice is cut');
  assert.equal(warned(changed('lost', draw => { place(notice(draw), 1100, 200); }), 'lost', lanRows, lostName),
    'the notice is not in the bottom row');
  assert.throws(() => warned(sample('dusk'), 'portal', lanRows), /PERSISTENCE_WARNING portal/);
});

test('a destroyed portal gives no notice, no other clock and no sign of an alarm', () => {
  const before = sample('dusk');
  assert.equal(stillQuiet(before, [sample('dusk'), sample('dusk')]), null);
  const loud = change => stillQuiet(before, [sample('dusk'), changed('dusk', change)]);
  assert.equal(loud(draw => put(draw, 'Notices/Box0/Text', 300, 672, {text: 'A portal fell'})),
    'the player reads "A portal fell"');
  assert.equal(loud(draw => { control(draw, clock).text = 'Day 1 · Portal destroyed'; }),
    'the player reads "Day 1 · Portal destroyed"');
  assert.equal(loud(draw => put(draw, 'AlarmSign/Text', 640, 672, {text: 'Attack from the left'})),
    'the player reads "Attack from the left"');
  assert.equal(stillQuiet(before, []), 'no draw was judged');
  assert.equal(stillQuiet(null, [before]), 'no draw was judged');
});

test('labelled needs the whole name over another player in the view', () => {
  assert.equal(labelled(sample('label'), guestName), null);
  const other = draw => draw.actors.find(actor => actor.nameText.endsWith(guestName));
  const broken = change => labelled(changed('label', draw => change(other(draw))), guestName);
  assert.equal(labelled(sample('label'), 'Anna'), 'nobody has the name Anna', 'a part of a name is not the name');
  assert.match(broken(actor => { actor.nameText = 'P2 · Anna …'; }), /^nobody has the name/);
  assert.match(broken(actor => { delete actor.nameText; }), /^nobody has the name/);
  assert.match(broken(actor => { actor.local = true; }), /^nobody has the name/, 'the own label does not count');
  assert.match(broken(actor => { actor.insideCamera = false; }), /is not in the view$/);
  assert.match(broken(actor => { actor.nameX += 30; }), /^the name is not over/);
});

test('addressLine shows the name and an address to the host only', () => {
  const [host, guest] = [sample('host-menu'), sample('guest-menu')];
  assert.equal(addressLine(host, runName, true), null);
  assert.equal(addressLine(guest, runName, false), null);
  assert.match(addressLine(host, runName, false), /^a guest reads the address /);
  assert.equal(addressLine(host, runName.slice(0, -1), true), 'the run menu does not name the run');
  assert.equal(addressLine(guest, runName, true), 'the run menu does not name the run');
  const note = draw => draw.controls.find(entry => entry.text.includes('Address for manual join'));
  assert.equal(addressLine(changed('host-menu', draw => { note(draw).text = runName; }), runName, true),
    'no address shows');
  assert.equal(addressLine(changed('host-menu', draw => { note(draw).text = runName + '\nAddress for manual join: '; }),
    runName, true), 'no address shows');
  assert.equal(addressLine({controls: []}, runName, false), 'the run menu does not show');
});

test('joinShown needs the name, Cancel and the steps in their order', () => {
  const look = joinLook(sample('loading'));
  assert.equal(joinShown([look], runName, 1), null);
  assert.equal(joinShown([look], runName), 'only the step Connecting shows');
  const steps = (...names) => joinShown(names.map(progress => ({...look, progress})), runName);
  assert.equal(steps('Connecting', 'Connecting', 'Receiving', 'Ready'), null);
  assert.equal(steps('Connecting', 'Ready'), null, 'one step can be over between two draws');
  assert.equal(steps('Connecting', 'Ready', 'Receiving'), 'a step comes again');
  assert.equal(steps('Connecting', 'None'), 'the step is None');
  assert.equal(joinShown([{...look, cancel: false}], runName, 1), 'the loading screen has no Cancel');
  assert.equal(joinShown([{...look, texts: ['Joining']}], runName, 1), 'the loading screen does not name the run');
  assert.equal(joinShown([{...look, fault: 'a text is cut'}], runName, 1), 'a text is cut');
  assert.equal(joinShown([], runName), 'no loading screen was drawn');
  const noCancel = changed('loading', draw => { control(draw, paths.joinCancel).disabled = true; });
  assert.equal(joinLook(noCancel).cancel, false);
});

test('hostLost needs the notice, then closed panels and one message in the main menu', () => {
  const {text} = lanRows.find(({id}) => id === 'join.host-lost');
  const play = {screen: 'World', inventory: true, told: false, message: ''};
  const silent = {...play, told: true}, menu = {screen: 'Menu', inventory: false, told: false, message: text};
  assert.equal(hostLost([play, silent, silent, menu, menu], lanRows), null);
  assert.equal(hostLost([play, menu], lanRows), 'the guest never reads that its host is silent');
  assert.equal(hostLost([play, silent], lanRows), 'the guest never comes to the main menu');
  assert.equal(hostLost([menu, silent, menu], lanRows), 'the menu comes before the notice');
  assert.equal(hostLost([silent, {...menu, inventory: true}], lanRows), 'a panel is open in the main menu');
  assert.equal(hostLost([silent, menu, {...menu, message: 'x'}], lanRows), 'the main menu says "x"');
  assert.equal(hostLost([silent, menu, {...play, inventory: false}], lanRows), 'the main menu says ""');
  assert.equal(hostLost([silent, {...menu, told: true}], lanRows), 'the notice stands in the main menu too');
  assert.equal(hostLost([], lanRows), 'the guest never reads that its host is silent');
});

test('the LAN rows have a host and one guest, and a limit for each row', () => {
  const {rolesFor, caseAllowanceMs, lanGroup} = lan.helpers;
  const rows = ['join', 'return', 'loss'].map(name => 'persistence.lan.' + name);
  assert.deepEqual(Object.keys(lan.cases), [...rows, ...rows.map(id => id + '.four-player')]);
  assert.deepEqual(Object.keys(caseAllowanceMs), Object.keys(lan.cases));
  assert.deepEqual(rolesFor(rows), ['host', 'guest-1']);
  assert.deepEqual(rolesFor([rows[0] + '.four-player']), ['host', 'guest-1', 'guest-2', 'guest-3']);
  assert.throws(() => rolesFor([rows[0], rows[1] + '.four-player']));
  assert.equal(lan.budgetMs(rows), 1_350_000);
  assert.throws(() => lan.budgetMs(['persistence.lan.nothing']), /PERSISTENCE_BUDGET_CASE/);
  assert.throws(() => lan.budgetMs([]), /PERSISTENCE_BUDGET_SELECTION/);
  const source = sourceOf('MulticastSocket.cs');
  assert(source.includes('Port = ' + lanGroup.port) && source.includes('"' + lanGroup.address + '"'),
    'the driver speaks to the group of the game');
});

test('a player without a window has a folder of its own and stays in the count of the group', async t => {
  const directory = fs.mkdtempSync(path.join(require('node:os').tmpdir(), 'kz-quiet-'));
  t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
  const state = {directory, project: 'game', port: 1, rendered: true, windowSize: sizes.small, peers: ['host']};
  const quiet = window.quietOf(state, {project: 'other', port: 2});
  assert.deepEqual([quiet.directory, quiet.project, quiet.port, quiet.rendered, quiet.windowSize],
    [path.join(directory, 'quiet'), 'other', 2, false, undefined]);
  quiet.peers.push('guest');
  assert.deepEqual([state.peers, window.quietOf(state).peers], [['host'], ['guest']], 'the windows stay alone');
  quiet.peers = [];
  quiet.launches.push('guest');
  await window.dismissQuiet(state);
  assert.deepEqual([state.launches, state.quiet.peers, state.quiet.launches], [['guest'], [], []]);
  await window.dismissQuiet({directory});
});

// A socket of the silent run that fails must close both sockets, and a later fault must not end the runner.
test('SilentRun_SocketFails_ClosesBothAndTellsIt', async t => {
  const {silentRun} = lan.helpers;
  const places = [];
  const open = async address => {
    const place = await require('./persistence-surfaces.cjs').silentPlace(address);
    places.push(place);
    return place;
  };
  const closed = place => assert.throws(() => place.socket.address(), /EBADF|not running/i);
  await t.test('a good one closes without a word', async () => {
    const run = await silentRun(1, open);
    assert.equal(run.port, places.at(-1).port);
    await run.close();
    closed(places.at(-1));
  });
  await t.test('later faults are told at the end', async () => {
    const run = await silentRun(1, open);
    run.ear.emit('error', new Error('first'));
    run.ear.emit('error', new Error('second'));
    await assert.rejects(run.close(), /^Error: SILENT_RUN first$/);
    closed(places.at(-1));
  });
  await t.test('a start that fails leaves no socket open', async () => {
    const {addMembership} = dgram.Socket.prototype;
    dgram.Socket.prototype.addMembership = () => { throw new Error('no such network'); };
    try { await assert.rejects(silentRun(1, open), /^Error: SILENT_RUN no such network$/); }
    finally { dgram.Socket.prototype.addMembership = addMembership; }
    closed(places.at(-1));
  });
});

test('PanelFor_EachKind_NamesWhatOpens', () => {
  const {panelFor} = solo.helpers;
  assert.deepEqual(['Camp', 'Site', 'Nearby', 'Rally'].map(Kind => panelFor({Kind, Id: 'left.wall.1'})),
    ['camp', 'left.wall.1', 'inventory', 'none']);
});
