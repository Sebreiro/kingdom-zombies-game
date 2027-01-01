'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const Module = require('node:module');
const network = require('../../tools/lan-checks/network.cjs');
const terminal = require('../../tools/lan-checks/terminal.cjs');
const runMenu = require('../../tools/gameplay-checks/run-menu.cjs');
const run = require('./survivors-rendered.cjs');
const {helpers: native} = require('./survivors-headless.cjs');

const nonce = '00000000-0000-4000-8000-000000000621';
const soloFile = path.join(__dirname, 'survivors-solo.cjs');
const lanFile = path.join(__dirname, 'survivors-lan.cjs');
const gameProject = path.resolve(__dirname, '../../game');

// The shared line reader keeps only the newest 256 records. A driver that was away while more came still gets them all.
test('FramesAfter_ManyRecordsAtOnce_AreAllRead', t => {
  const peer = {directory: scratch(t)};
  const file = path.join(peer.directory, 'frames.ndjson');
  const write = (from, to) => fs.appendFileSync(file, Array.from({length: to - from + 1}, (_, index) =>
    JSON.stringify({frame: from + index}) + '\n').join(''));
  write(1, 5);
  const frames = native.framesAfter(peer, {frame: 5});
  assert.deepEqual(frames(), []);
  write(6, 705);
  assert.deepEqual(frames().map(row => row.frame), Array.from({length: 700}, (_, index) => index + 6));
  fs.appendFileSync(file, '{"frame":706');
  assert.equal(frames().length, 700, 'a line that is still written waits');
  fs.appendFileSync(file, '}\n{"frame":708}\n');
  assert.throws(frames, /FRAME_SPAN_GAP frame 707 missing before 708/);
});

// Reads the one runtime source with this exact file name anywhere under the game project (Godot and build output
// skipped), so moving a file into a feature folder changes no assertion; an unknown or repeated name fails the test.
function sourceFile(name) {
  const found = [];
  const walk = directory => {
    for (const entry of fs.readdirSync(directory, {withFileTypes: true})) {
      if (entry.isDirectory() && !['.godot', 'bin', 'obj'].includes(entry.name)) walk(path.join(directory, entry.name));
      else if (entry.isFile() && entry.name === name) found.push(path.join(directory, entry.name));
    }
  };
  walk(gameProject);
  assert.ok(found.length > 0, 'RUNTIME_FILE_UNKNOWN ' + name);
  assert.equal(found.length, 1, 'RUNTIME_FILE_AMBIGUOUS ' + name + ': ' + found.join(', '));
  return fs.readFileSync(found[0], 'utf8');
}

function scratch(t) {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-survivors-drivers-'));
  t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
  return directory;
}

// A launched peer owns the files written at launch; terminal.json and console.log come from its cleanup.
function fakePeer(directory, role, pid) {
  const peer = {role, pid, profile: 'profile-' + role, nonce, directory: path.join(directory, role), output: '',
    sequence: 0, frame: 0, budget: () => 400};
  fs.mkdirSync(peer.directory);
  for (const name of ['launch.json', 'frames.ndjson']) fs.writeFileSync(path.join(peer.directory, name), '{}\n');
  return peer;
}

function writeDraw(peer, input, controls) {
  peer.frame += 1;
  const row = {nonce, pid: peer.pid, role: peer.role, profile: peer.profile, drawn: true, drawFrame: peer.frame,
    focused: true, input, controls};
  fs.appendFileSync(path.join(peer.directory, 'draws.ndjson'), JSON.stringify(row) + '\n');
  return row;
}

function control(pathName, text = '', extra = {}) {
  return {path: pathName, text, x: 640, y: 360, width: 120, height: 40, visible: true, disabled: false,
    clipped: false, interactive: false, bounds: null, ...extra};
}

const menuControls = () => [control('Menu/Start', 'Start'), control('Menu/Quit', 'Quit')];

// A live peer draws every frame, so a focus request is followed by new draws of the current scene: run.focus waits
// for a focused draw at least two past the last draw on disk once the request is acknowledged (07-31 repair-12 review
// repair12R-WR-01, repair-13 review repair13R-IN-02).
function redraw(peer) {
  const file = path.join(peer.directory, 'draws.ndjson');
  const rows = fs.existsSync(file) ? fs.readFileSync(file, 'utf8').trim().split('\n').filter(Boolean) : [];
  if (!rows.length) return;
  peer.frame += 1;
  fs.appendFileSync(file, JSON.stringify({...JSON.parse(rows.at(-1)), drawFrame: peer.frame}) + '\n');
}

function fakeInput(directory, react = () => {}) {
  const records = [];
  const file = path.join(directory, 'native-input-1.json');
  return {records, file,
    async send(peer, request) {
      const row = {...request, ok: true, pid: peer.pid, focused: true};
      records.push(row);
      if (request.action === 'focus') setTimeout(() => { redraw(peer); redraw(peer); }, 0);
      react(peer, request);
      return row;
    },
    async close() { fs.writeFileSync(file, JSON.stringify({records}), {flag: 'wx'}); }};
}

// Mirrors terminal.cleanup: it writes the terminal record and console log, then validates the ordinary Quit.
function fakeCleanup(code) {
  return async peer => {
    peer.exit = {code: code(peer), signal: null, observedAt: String(process.hrtime.bigint())};
    const record = {nonce: peer.nonce, pid: peer.pid, role: peer.role, exit: peer.exit, streamsClosed: true,
      quitRequested: peer.quitRequested, quitAck: {action: 'ordinary-Quit', pid: peer.pid, nonce: peer.nonce,
        role: peer.role}, intentionalKill: false, cleanupKill: false};
    fs.writeFileSync(path.join(peer.directory, 'console.log'), peer.output);
    fs.writeFileSync(path.join(peer.directory, 'terminal.json'), JSON.stringify(record, null, 2), {flag: 'wx'});
    return terminal.validate(record);
  };
}

function renderedGroup(t, exitCode = () => 0) {
  const directory = scratch(t);
  const peers = [fakePeer(directory, 'host', 4101), fakePeer(directory, 'guest-1', 4102)];
  for (const peer of peers) writeDraw(peer, {inputEvents: 0}, menuControls());
  const state = {directory, nonce, revision: 'test', rendered: true, peers, input: fakeInput(directory)};
  const original = network.cleanup;
  network.cleanup = fakeCleanup(exitCode);
  t.after(() => { network.cleanup = original; });
  return state;
}

const cleanupRecord = state => path.join(state.directory, 'ordinary-cleanup.json');

// A survivor walks against its look only at the backward speed, so every shared walk first moves the pointer.
test('MoveUntil_EachDirection_PointerRestsOnTheTravelSideBeforeTheKey', async t => {
  const directory = scratch(t), peer = fakePeer(directory, 'solo', 4100);
  let events = 0;
  writeDraw(peer, {inputEvents: events}, []);
  const input = fakeInput(directory, (target, request) => {
    if (request.action !== 'key') return;
    events += 1;
    writeDraw(target, {inputEvents: events, lastInput: {key: request.key, pressed: request.pressed},
      survivors: {World: {}}}, []);
  });
  const state = {directory, nonce, peers: [peer], input};
  for (const [code, x] of [[run.key.right, 1279], [run.key.left, 0]]) {
    input.records.length = 0;
    await run.moveUntil(state, peer, code, () => true, 'a committed draw');
    assert.deepEqual(input.records.map(({action, x: column, key, pressed}) => ({action, column, key, pressed})), [
      {action: 'pointer', column: x, key: undefined, pressed: undefined},
      {action: 'key', column: undefined, key: code, pressed: true},
      {action: 'key', column: undefined, key: code, pressed: false}]);
  }
});

// Both kinds of driver compare the committed backward interval with the walking interval of the same load.
test('CheckBackward_SpeedRatio_OnlyTwoThirdsPasses', () => {
  for (const [walking, back] of [[3, 2], [2.4, 1.6]]) {
    assert.doesNotThrow(() => native.checkBackward({speed: walking}, {speed: back}));
  }
  for (const back of [3, 2.1, 1.9, 5]) {
    assert.throws(() => native.checkBackward({speed: 3}, {speed: back}), /two thirds of the walking speed/);
  }
});

test('SoundsStarted_CountedStarts_ReturnOnlyTheNewNames', () => {
  const row = (Started, ...Played) => ({sounds: {Started, Played}});
  const {soundsStarted} = native;
  assert.deepEqual(soundsStarted([]), []);
  assert.deepEqual(soundsStarted([row(2, 'a:1', 'b:1')]), [], 'the base row is not news');
  assert.deepEqual(soundsStarted([row(2, 'a:1', 'b:1'), row(2, 'a:1', 'b:1'), row(3, 'a:1', 'b:1', 'a:1')]), ['a:1'],
    'a repeated name counts by its start');
  assert.deepEqual(soundsStarted([row(1, 'a:1'), {}, row(3, 'a:1', 'b:1', 'c:1')]), ['b:1', 'c:1'],
    'a row without sounds loses nothing');
  assert.deepEqual(soundsStarted([row(9, 'x:1', 'y:1'), row(0), row(1, 'a:2')]), ['a:2'], 'a new run counts from zero');
});

test('Evidence_RenderedClose_ListsOnlyWrittenFiles', async t => {
  await t.test('successful rendered close writes every listed file', async t => {
    const state = renderedGroup(t);
    const listed = native.evidence(state, 'survivors.test.case', state.peers, {probe: true}, [state.input.file]);
    assert(listed.includes(cleanupRecord(state)), 'every case cites the ordinary cleanup record');
    await run.close(state);
    for (const file of listed) assert(fs.existsSync(file), 'listed evidence exists after close: ' + file);
    const record = JSON.parse(fs.readFileSync(cleanupRecord(state), 'utf8'));
    assert.deepEqual(record, {nonce, roles: [{role: 'host', pid: 4101}, {role: 'guest-1', pid: 4102}]});
  });

  await t.test('a role without an ordinary exit leaves the record absent', async t => {
    const state = renderedGroup(t, peer => peer.role === 'host' ? 1 : 0);
    await assert.rejects(run.close(state), /TERMINAL_NORMAL_QUIT host/);
    assert(!fs.existsSync(cleanupRecord(state)), 'failed close must not write the ordinary cleanup record');
  });

  await t.test('a failed ordinary Quit step leaves the record absent', async t => {
    const state = renderedGroup(t);
    writeDraw(state.peers[1], {inputEvents: 0}, [control('Menu/Start', 'Start')]);
    await assert.rejects(run.close(state), /RENDERED_DEADLINE|Menu\/Quit|visible native control/);
    assert(!fs.existsSync(cleanupRecord(state)), 'failed close must not write the ordinary cleanup record');
  });

  await t.test('the writer itself refuses a terminal record without exit 0', async t => {
    const state = renderedGroup(t, () => 3);
    for (const peer of state.peers) {
      terminal.requestQuit(peer);
      await assert.rejects(network.cleanup(peer), /TERMINAL_NORMAL_QUIT/);
    }
    assert.throws(() => native.ended(state), /TERMINAL_NORMAL_QUIT/);
    assert(!fs.existsSync(cleanupRecord(state)));
  });

  await t.test('headless close writes the same record after ordinary Quit', async t => {
    const state = renderedGroup(t);
    state.rendered = false;
    await native.close(state, async peer => terminal.requestQuit(peer));
    assert.deepEqual(JSON.parse(fs.readFileSync(cleanupRecord(state), 'utf8')).roles.map(row => row.pid), [4101, 4102]);
  });
});

function stripped(source) {
  return source.replace(/^\s*\/\/.*$/gm, '')
    .replace(/'(?:\\.|[^'\\\n])*'|"(?:\\.|[^"\\\n])*"|`(?:\\.|[^`\\])*`/g, "''")
    .replace(/\/(?![*/])(?:\\.|[^/\\\n])+\/[gimsuy]*(?=\s*[.,);])/g, '/x/');
}

function declaredNames(source) {
  const names = new Set();
  const add = text => text.split(',').map(part => part.split(':').pop().split('=')[0].replace(/[{}[\]().]/g, '').trim())
    .filter(Boolean).forEach(name => names.add(name));
  for (const [, name] of source.matchAll(/\b(?:function\s*\*?\s*|(?:const|let|var)\s+)([A-Za-z_$][\w$]*)/g)) names.add(name);
  for (const [, list] of source.matchAll(/\b(?:const|let|var)\s*\{([^}]*)\}\s*=/g)) add(list);
  for (const [, list] of source.matchAll(/\blet\s+([\w$\s,]+);/g)) add(list);
  for (const [, name] of source.matchAll(/,\s*([A-Za-z_$][\w$]*)\s*=(?![=>])/g)) names.add(name);
  for (const [, list] of source.matchAll(/function\s*[\w$]*\s*\(([^)]*)\)/g)) add(list);
  for (const [, list] of source.matchAll(/\(([^()]*)\)\s*=>/g)) add(list);
  for (const [, name] of source.matchAll(/([A-Za-z_$][\w$]*)\s*=>/g)) names.add(name);
  for (const [, name] of source.matchAll(/catch\s*\(\s*([\w$]+)\s*\)/g)) names.add(name);
  return names;
}

const keywords = new Set(['if', 'for', 'while', 'switch', 'catch', 'function', 'return', 'typeof', 'await', 'async',
  'new', 'super', 'import', 'delete', 'void', 'in', 'of', 'do', 'else', 'try', 'finally', 'throw', 'case']);

test('SoloDriver_AllCases_ReferenceDefinedHelpers', async t => {
  const source = stripped(fs.readFileSync(soloFile, 'utf8'));
  const exported = new Set(Object.keys(run));

  await t.test('every free call names a declared helper', () => {
    const declared = declaredNames(source);
    const called = [...source.matchAll(/(?<![\w$.])([A-Za-z_$][\w$]*)\s*\(/g)].map(match => match[1])
      .filter(name => !keywords.has(name));
    const undefinedCalls = [...new Set(called)]
      .filter(name => !declared.has(name) && !(name in globalThis) && name !== 'require');
    assert.deepEqual(undefinedCalls, [], 'survivors-solo.cjs calls undefined helpers');
  });

  await t.test('every run member and destructured helper is a rendered export', () => {
    const members = [...source.matchAll(/(?<![\w$.])run\.([A-Za-z_$][\w$]*)/g)].map(match => match[1]);
    const [, list] = source.match(/const\s*\{([^}]*)\}\s*=\s*run\s*;/);
    const unpacked = list.split(',').map(name => name.trim()).filter(Boolean);
    assert.deepEqual([...new Set([...members, ...unpacked])].filter(name => !exported.has(name)), []);
    assert(members.includes('moveUntil'), 'the world walk uses the shared native-input helper');
  });

  await t.test('every case reaches a defined helper and stops at the first wait', async () => {
    const calls = [];
    const stop = new Error('STUB_WAIT');
    const pure = new Set(['named', 'title', 'within', 'actor', 'own', 'nearby', 'external', 'item', 'motionInterval']);
    const stub = Object.fromEntries([...exported].map(name => [name, typeof run[name] !== 'function' ? run[name]
      : (...args) => {
        calls.push(name);
        return pure.has(name) ? run[name](...args) : Promise.reject(stop);
      }]));
    const solo = loadWith(soloFile, {'./survivors-rendered.cjs': stub});
    assert.deepEqual(Object.keys(solo.cases).sort(), ['survivors.solo.combat', 'survivors.solo.fight',
      'survivors.solo.inventory',
      'survivors.solo.life', 'survivors.solo.movement', 'survivors.solo.stash', 'survivors.solo.world']);
    for (const [id, invoke] of Object.entries(solo.cases)) {
      calls.length = 0;
      await assert.rejects(invoke({peers: [{role: 'solo'}], input: {records: []}}), error => error === stop, id);
      assert(calls.length > 0 && calls.every(name => exported.has(name)), id + ' ' + calls.join(','));
    }
  });
});

// Shapes recorded in run-1 solo draws 914 (three carried grids still loading) and 927 (installed boards).
const hud = () => [control('RunHud/Health/Value', 'Health 100 / 100'), control('RunHud/CarriedLoad',
  'Load 8.02 kg · Normal'), control('RunHud/Actions/Slot1/Value', 'Empty'), control(
  'InventoryWorkspace/InventoryPanels/CloseInventory', 'Close inventory')];
const carried = name => 'InventoryWorkspace/InventoryPanels/CarriedStorage/Rows/' + name;
const equipped = [{Id: 1, DefinitionId: 'IT-11', StorageWidth: 2}, {Id: 2, DefinitionId: 'IT-12', StorageWidth: 2},
  {Id: 3, DefinitionId: 'IT-17', StorageWidth: null}, {Id: 58, DefinitionId: 'IT-23', StorageWidth: 4}];
const grid = (id, rows) => ({Header: {ContainerId: id}, Rows: rows.map(Id => ({Id}))});

function pendingDraw() {
  return {drawFrame: 914, input: {inventoryOpen: true, inventorySlots: 12, survivors: {Views: {own: {Rows: equipped},
    'own.2': grid(2, []), 'own.1': grid(1, []), 'own.3': grid(58, [63, 65, 66])}}},
  controls: [...hud(), control(carried('@Label@56'), 'Basic shirt'), control(carried('@Label@57'), 'Opening inventory…'),
    control(carried('@Label@58'), 'Trousers'), control(carried('@Label@59'), 'Opening inventory…'),
    control(carried('@Label@60'), 'Small backpack'), control(carried('@Label@61'), 'Opening inventory…')]};
}

function installedDraw() {
  return {drawFrame: 927, input: {inventoryOpen: true, inventorySlots: 12, survivors: {Views: {own: {Rows: equipped},
    'own.2': grid(63, [64]), 'own.1': grid(58, [63, 65, 66]), 'own.4': grid(2, []), 'own.3': grid(1, [])}}},
  controls: [...hud(), control(carried('@Label@101'), 'Basic shirt'), control(carried('ItemCells')),
    control(carried('@Label@102'), 'Trousers'), control(carried('@Label@104'), 'Small backpack'),
    ...[63, 65, 66].map(id => control(carried('@Control@105/Item_' + id))),
    control(carried('@Control@105/Item_65/@Label@106'), '9')]};
}

test('SettledView_PendingOrClipped_Rejected', async t => {
  await t.test('run-1 draw 914 with pending carried grids is rejected', () => {
    assert.equal(run.settledView(pendingDraw()), false);
  });

  await t.test('draw 927 with a clipped HUD or workspace text is rejected', () => {
    for (const target of ['RunHud/CarriedLoad', carried('@Label@104')]) {
      const draw = installedDraw();
      draw.controls.find(entry => entry.path === target).clipped = true;
      assert.equal(run.settledView(draw), false, target);
    }
  });

  await t.test('draw 927 with installed boards and unclipped text is accepted', () => {
    assert.equal(run.settledView(installedDraw()), true);
  });

  await t.test('an unreported clip state, a missing grid or an undrawn item is rejected', () => {
    const unreported = installedDraw();
    delete unreported.controls[0].clipped;
    const missing = installedDraw();
    delete missing.input.survivors.Views['own.4'];
    const undrawn = installedDraw();
    undrawn.controls = undrawn.controls.filter(entry => !entry.path.endsWith('/Item_66'));
    for (const draw of [unreported, missing, undrawn]) assert.equal(run.settledView(draw), false);
  });

  await t.test('a closed inventory needs only settled, unclipped text', () => {
    const world = {input: {inventoryOpen: false}, controls: hud()};
    assert.equal(run.settledView(world), true);
    world.controls.push(control('InventoryWorkspace/Feedback', 'Opening stash page…'));
    assert.equal(run.settledView(world), false);
  });

  await t.test('a clipped world help, roster row, spectator card label or transfer notice is rejected', () => {
    const layered = () => ({input: {inventoryOpen: false}, controls: [...hud(),
      control('Hint', 'A/D move · Space jump · E interact · I inventory · Rest is unsafe with an enemy nearby'),
      control('Roster/Header', 'Connected · 4/4 players'), control('Roster/Player1', 'P1 (You) · Host'),
      control('SpectatorCard/Heading', 'Spectating', {y: 100}),
      control('SpectatorCard/FollowStatus', 'Following P2 · Guest 1', {y: 200}),
      control('SpectatorCard/Respawn', 'Respawn', {y: 300}),
      control('ControlTransferred', 'You now control Survivor 4.', {y: 400})]});
    assert.equal(run.settledView(layered()), true);
    for (const target of ['Hint', 'Roster/Header', 'Roster/Player1', 'SpectatorCard/FollowStatus',
      'SpectatorCard/Respawn', 'ControlTransferred']) {
      const draw = layered();
      draw.controls.find(entry => entry.path === target).clipped = true;
      assert.equal(run.settledView(draw), false, target);
    }
  });

  await t.test('only a long text of a place that the decisions name may end with an ellipsis', () => {
    const long = 'Health — Extended inspection label: Health';
    const cut = (name, more) => ({input: {inventoryOpen: false}, controls: [...hud(),
      control(name, long, {x: 900, y: 400, clipped: true, shortened: true, ...more})]});
    for (const name of ['RunHud/More/Title', 'InventoryWorkspace/Header', 'CampWindow/Panel/Title', 'SitePanel/Title']) {
      assert.equal(run.settledView(cut(name)), true, name);
      assert.equal(run.settledView(cut(name, {text: long.toUpperCase()})), true, name + ' in capitals');
      assert.equal(run.settledView(cut(name, {shortened: false})), false, name + ' without an ellipsis');
      assert.equal(run.settledView(cut(name, {shortened: undefined})), false, name + ' that says nothing');
      for (const text of ['Health', 'HEALTH']) {
        assert.equal(run.settledView(cut(name, {text})), false, name + ' with the delivered text ' + text);
      }
    }
    for (const name of ['Hint', 'RunMenu/Title', 'OutcomeCard/Title', 'ControlTransferred', 'CampaignMap/Title']) {
      assert.equal(run.settledView(cut(name)), false, name);
    }
  });

  await t.test('a clipped sign of the camp alarm is rejected', () => {
    const alarm = clipped => ({input: {inventoryOpen: false}, controls: [...hud(), control('AlarmSign/Warning', '!',
      {x: 30, y: 400}), control('AlarmSign/Text', 'Alarm is on', {x: 90, y: 400, clipped})]});
    assert.equal(run.settledView(alarm(false)), true);
    assert.equal(run.settledView(alarm(true)), false);
  });

  await t.test('a carried item that its scroll area cuts or hides is rejected until it is scrolled into view', () => {
    const item = draw => draw.controls.find(entry => entry.path.endsWith('/Item_66'));
    const at = drawn => {
      const draw = installedDraw();
      Object.assign(item(draw), {x: 446, y: 560, width: 44, height: 88, drawn});
      return draw;
    };
    assert.equal(run.settledView(at({left: 424, top: 516, right: 468, bottom: 604})), true, 'wholly drawn');
    assert.equal(run.settledView(at({left: 424, top: 516, right: 468, bottom: 584})), false, 'cut at y 584');
    assert.equal(run.settledView(at(null)), false, 'scrolled away');
  });

  await t.test('every solo picture uses the settled predicate and the kept screen', () => {
    const source = fs.readFileSync(soloFile, 'utf8');
    assert.equal(source.match(/run\.picture\(/g).length, 1, 'only the settled wrapper calls run.picture');
    assert.match(source,
      /const shot = [^;]*run\.picture\([^;]*run\.settledView\(draw\) && screenKept\(row, draw\) && predicate\(row, draw\)/s);
    assert(source.match(/await shot\(/g).length >= 20, 'solo images go through the settled wrapper');
  });

  await t.test('every LAN picture uses the settled predicate', () => {
    const source = fs.readFileSync(lanFile, 'utf8');
    assert.equal(source.match(/run\.picture\(/g).length, 1, 'only the settled wrapper calls run.picture');
    assert.match(source, /const shot = [^;]*run\.picture\([^;]*run\.settledView\(draw\) && predicate\(row, draw\)/s);
    assert.match(source, /function allPictures\([^)]*\) \{\s*return Promise\.all\(state\.peers\.map\(peer => shot\(/);
    for (const label of ['conflict-revoked', 'succession-death', 'succession-next', 'succession-previous',
      'succession-chosen', 'succession-lost', 'succession-transfer']) {
      assert.match(source, new RegExp("await shot\\(state, (?:host|second), '" + label + "'"), label);
    }
  });
});

// Spec 17.6: while the inventory is open, health and stamina stay in the top row with the numbers of the HUD state.
test('SoloScreen_InventoryOpen_KeepsVitals', async t => {
  const {screenKept, hudBack} = require(soloFile).helpers;
  const text = (pathName, value, left, top, right, bottom) => control(pathName, value, {x: (left + right) / 2,
    y: (top + bottom) / 2, width: right - left, height: bottom - top});
  const sample = () => ({input: {inventoryOpen: true, hud: {Health: 100, Stamina: 84.204}, survivors: {Views: {
    status: {Header: {MaximumHealth: 100, MaximumStamina: 100}}}}}, controls: [
    text('RunHud/Health/Title', 'Health', 516, 16, 563, 38), text('RunHud/Health/Value', '100 / 100', 593, 16, 660, 38),
    text('RunHud/Stamina/Title', 'Stamina', 678, 16, 737, 38),
    text('RunHud/Stamina/Value', '84 / 100', 764, 16, 836, 38),
    text('RunHud/Load/Title', 'Load · Normal', 854, 16, 956, 38),
    text('RunHud/Load/Value', '8.02 / 20 kg', 1018, 16, 1102, 38)]});
  const spoiled = (name, change) => {
    const draw = sample();
    Object.assign(draw.controls.find(entry => entry.path === name), change);
    return draw;
  };
  const kept = draw => screenKept(draw.input, draw);
  await t.test('both vitals with the current numbers are accepted', () => assert.equal(kept(sample()), true));
  await t.test('a missing, clipped, moved or old vital is rejected', () => {
    for (const name of ['RunHud/Health/Value', 'RunHud/Stamina/Value']) {
      const missing = sample();
      missing.controls = missing.controls.filter(entry => entry.path !== name);
      assert.equal(kept(missing), false, name + ' missing');
      assert.equal(kept(spoiled(name, {clipped: true})), false, name + ' clipped');
      assert.equal(kept(spoiled(name, {y: 45})), false, name + ' below the top row');
      for (const old of ['70 / 100', '84 / 120', '100', '', '84 / 100 / 100', '84.2 / 100', '85 / 100']) {
        assert.equal(kept(spoiled(name, {text: old})), false, name + ' shows ' + old);
      }
    }
  });
  await t.test('health and stamina are whole numbers, cut down, and 1 is the least of the living', () => {
    const shows = (value, label) => {
      const draw = spoiled('RunHud/Health/Value', {text: label});
      draw.input.hud.Health = value;
      return kept(draw);
    };
    for (const [value, label] of [[92.5, '92 / 100'], [0, '0 / 100'], [-1, '0 / 100'], [0.01, '1 / 100'],
      [0.99, '1 / 100'], [1.99, '1 / 100'], [99.6, '99 / 100'], [100, '100 / 100']]) {
      assert.equal(shows(value, label), true, value + ' shows ' + label);
    }
    for (const [value, label] of [[92.5, '93 / 100'], [92.5, '92.5 / 100'], [0.01, '0 / 100'], [92.5, '92 / 100.0']]) {
      assert.equal(shows(value, label), false, value + ' shows ' + label);
    }
  });
  await t.test('a title that crosses its numbers is rejected for health, stamina and load', () => {
    for (const name of ['Health', 'Stamina', 'Load']) {
      const draw = sample();
      const title = draw.controls.find(entry => entry.path === 'RunHud/' + name + '/Title');
      title.x = draw.controls.find(entry => entry.path === 'RunHud/' + name + '/Value').x;
      assert.equal(kept(draw), false, name);
    }
  });
  await t.test('a workspace control outside its band is rejected', () => {
    const draw = sample();
    draw.controls.push(text('InventoryWorkspace/InventoryPanels/equipment_belt/Label', 'Belt', 294, 640, 378, 654));
    assert.equal(kept(draw), false);
  });
  await t.test('the world without an open inventory is not judged by it', () => {
    assert.equal(screenKept({inventoryOpen: false}, {input: {inventoryOpen: false}, controls: []}), true);
  });
  await t.test('the closed inventory shows Open inventory and the vitals at their old place', () => {
    const world = () => ({controls: [text('RunHud/Actions/OpenInventory', 'Open inventory', 660, 648, 830, 696),
      text('RunHud/Health/Value', 'Health 100 / 100', 26, 26, 286, 48),
      text('RunHud/Stamina/Value', 'Stamina 84 / 100', 26, 58, 286, 80)]});
    assert.equal(hudBack(world()), true);
    const changes = [[0, {visible: false}], [0, {clipped: true}], [1, {x: 600, y: 27}], [2, {y: 27}],
      [1, {text: '100 / 100'}], [2, {clipped: true}]];
    for (const [index, change] of changes) {
      const draw = world();
      Object.assign(draw.controls[index], change);
      assert.equal(hudBack(draw), false, index + ' ' + JSON.stringify(change));
    }
  });
});

// The 1280×720 screen and the inventory workspace panel of the recorded runs. Those runs are older than spec 17.6, which
// removed that panel and moved the header; their rects stay, because the overlap and bounds rules they document do not
// depend on the frame. The new frame is judged by bandsKept (camp-drivers.test.cjs).
const screen = {left: 0, top: 0, right: 1280, bottom: 720};
const workspacePanel = {left: 24, top: 112, right: 1256, bottom: 640};
// An interactive control placed by its rect edges, as FoundationDrawObserver reports it (center and size), with the
// region it must stay inside (FoundationDrawObserver.Enclosure): by default the workspace panel.
const placed = (pathName, text, left, top, right, bottom, bounds = workspacePanel) => control(pathName, text,
  {interactive: true, x: (left + right) / 2, y: (top + bottom) / 2, width: right - left, height: bottom - top,
    bounds});
const panels = name => 'InventoryWorkspace/InventoryPanels/' + name;
// Run 3 (31e62718, solo 52d77d2c) draw-stash-first-10: the drawn rects of the stash header controls.
const run3Pager = () => [placed(panels('CloseInventory'), 'Close inventory', 1090, 116, 1260, 160),
  placed(panels('NearbyTarget'), 'Stash · foundation.stash', 824, 155, 1238, 195),
  placed(panels('PreviousStashPage'), 'Previous', 824, 200, 934, 240),
  placed(panels('StashPage'), '1', 912, 200, 1004.4375, 235),
  placed(panels('GoToStashPage'), 'Go to page', 1046, 200, 1177, 240),
  placed(panels('NextStashPage'), 'Next', 1154, 200, 1238, 240)];
// The same controls laid out from their minimum sizes, side by side inside the panel.
const repairedPager = () => [placed(panels('CloseInventory'), 'Close inventory', 1078, 116, 1248, 156),
  placed(panels('NearbyTarget'), 'Stash · foundation.stash', 824, 158, 1238, 198),
  placed(panels('PreviousStashPage'), 'Previous', 824, 201, 918, 241),
  placed(panels('StashPage'), '1', 926, 201, 985, 241),
  placed(panels('GoToStashPage'), 'Go to page', 1037, 201, 1152, 241),
  placed(panels('NextStashPage'), 'Next', 1178, 201, 1238, 241)];
// Run 3 draw-life-ready-19: the drawn rects of the spectator card buttons, inside the 400 px card at y 392–696.
const run3Card = {left: 24, top: 392, right: 424, bottom: 696};
const run3Follow = () => [placed('SpectatorCard/Respawn', 'Respawn', 38, 446, 214, 492, run3Card),
  placed('SpectatorCard/PreviousTeammate', 'Previous teammate', 38, 500, 273, 542, run3Card),
  placed('SpectatorCard/NextTeammate', 'Next teammate', 228, 500, 418, 542, run3Card)];
// The same row side by side; the card widens to x 487 to fit it.
const repairedCard = {left: 24, top: 392, right: 487, bottom: 696};
const repairedFollow = () => [placed('SpectatorCard/Respawn', 'Respawn', 38, 446, 214, 492, repairedCard),
  placed('SpectatorCard/PreviousTeammate', 'Previous teammate', 38, 500, 273, 542, repairedCard),
  placed('SpectatorCard/NextTeammate', 'Next teammate', 281, 500, 471, 542, repairedCard)];
const worldDraw = controls => ({input: {inventoryOpen: false}, controls: [...hud(), ...controls]});

// Run 3 bow session: eleven world actors; the authored layer built one subject per frame and stayed hidden until all
// eleven existed. combat-ready-14 (frame 396) had three built and combat-fired-15 (frame 400) seven.
const bowActors = ['survivor-01', 'survivor-02', 'survivor-03', 'survivor-04', 'survivor-05', 'survivor-06',
  'survivor-07', 'survivor-08', 'fixture.melee-a', 'fixture.melee-b', 'fixture.bow'];
function bowDraw(built, visible, corpses = []) {
  return {input: {inventoryOpen: false, survivors: {World: {Actors: bowActors.map(Id => ({Id})),
    Corpses: corpses.map(Id => ({Id}))}}}, controls: hud(),
  appearance: bowActors.slice(0, built).map(id => ({id, kind: 'Actors', visible}))};
}

test('SettledView_OverlappingOrPlaceholder_Rejected', async t => {
  await t.test('the Run 3 stash pager, with covered Previous and Go to page, is rejected', () => {
    assert.equal(run.settledView(worldDraw(run3Pager())), false);
  });

  await t.test('each Run 3 overlapping pair alone is rejected', () => {
    // The Run 3 Close inventory also left the panel (x 1260 past 1256); within the screen bounds only the overlap of
    // each pair is under test.
    const pager = run3Pager().map(entry => ({...entry, bounds: screen}));
    for (const [one, other] of [[2, 3], [4, 5], [0, 1]]) {
      const draw = worldDraw(repairedPager());
      draw.controls.splice(draw.controls.length - 6 + one, 1, pager[one]);
      draw.controls.splice(draw.controls.length - 6 + other, 1, pager[other]);
      assert.equal(run.settledView(draw), false, pager[one].path + ' x ' + pager[other].path);
    }
  });

  await t.test('the Run 3 spectator row, with Next teammate over Previous teammate, is rejected', () => {
    assert.equal(run.settledView(worldDraw(run3Follow())), false);
  });

  await t.test('the repaired pager and spectator rows are accepted', () => {
    assert.equal(run.settledView(worldDraw(repairedPager())), true);
    assert.equal(run.settledView(worldDraw(repairedFollow())), true);
  });

  await t.test('controls of different parents and non-interactive labels may overlap', () => {
    const bag = placed(panels('Bag_58/CloseBag_58'), 'Close bag', 900, 200, 1000, 240);
    const label = control(panels('@Label@481'), 'of 2', {x: 960, y: 220, width: 200, height: 40});
    assert.equal(run.settledView(worldDraw([...repairedPager(), bag, label])), true);
  });

  await t.test('an observed run text that does not report whether it is interactive is rejected', () => {
    const draw = worldDraw(repairedFollow());
    delete draw.controls.at(-1).interactive;
    assert.equal(run.settledView(draw), false);
  });

  await t.test('the Run 3 bow captures taken while the authored layer was still being built are rejected', () => {
    assert.equal(run.settledView(bowDraw(3, false)), false);
    assert.equal(run.settledView(bowDraw(7, false)), false);
    assert.equal(run.settledView(bowDraw(10, true)), false);
  });

  await t.test('every subject built while the authored layer is still hidden is rejected', () => {
    assert.equal(run.settledView(bowDraw(11, false)), false);
    const corpse = bowDraw(11, true, ['corpse-1']);
    corpse.appearance.push({id: 'corpse-1', kind: 'Corpses', visible: false});
    assert.equal(run.settledView(corpse), false);
  });

  await t.test('a fully built and visible appearance is accepted; a missing corpse is rejected', () => {
    assert.equal(run.settledView(bowDraw(11, true)), true);
    assert.equal(run.settledView(bowDraw(11, true, ['corpse-1'])), false);
    const corpse = bowDraw(11, true, ['corpse-1']);
    corpse.appearance.push({id: 'corpse-1', kind: 'Corpses', visible: true});
    assert.equal(run.settledView(corpse), true);
  });
});

// Only characters near the camera have a figure. The view ends 16 u from the camera, so a figure that is missing 27 u or
// farther away is no flaw of a picture. A row without a place counts as near.
test('SettledView_FarActor', async t => {
  const cameraX = 0;
  const draw = (kind, X) => ({...bowDraw(11, true), cameraX,
    input: {inventoryOpen: false, survivors: {World: {OriginX: 5000, Actors: [], Corpses: [],
      [kind]: [{Id: 'far', X: 5000 + X}]}}}});
  await t.test('a missing figure 26.9 u from the camera is rejected', () => {
    assert.equal(run.settledView(draw('Actors', 26_900)), false);
    assert.equal(run.settledView(draw('Actors', -26_900)), false);
  });
  await t.test('a missing figure 27 u from the camera is accepted, wherever the camera is', () => {
    assert.equal(run.settledView(draw('Actors', 27_000)), true);
    assert.equal(run.settledView(draw('Actors', -27_000)), true);
    assert.equal(run.settledView({...draw('Actors', 27_000), cameraX: 16}), false);
  });
  await t.test('the same holds for a corpse', () => {
    assert.equal(run.settledView(draw('Corpses', 26_900)), false);
    assert.equal(run.settledView(draw('Corpses', 27_000)), true);
  });
});

// FoundationSpectatorPanel.Arrange at 1280×720. The theme gives 36 px follow and teammate rows, 8 px apart in the list,
// and its follow buttons keep their least widths of 176 and 180 px, so the card is 24–424 wide. listHeight is the height
// the layout gives the teammate list; each teammate row draws its full height whatever the list is given.
const lastCampTheme = {row: 36, separation: 8, previous: 176, next: 180};
// The theme of the recorded run 44c26c6b: succession-next-5 drew Teammate_2 at y 590–632 and the card 24–487 wide.
const recordedTheme = {row: 42, separation: 4, previous: 235, next: 190};
function spectatorCard(listHeight, {row, separation, previous, next} = lastCampTheme) {
  const followTop = 108 + row + 4;
  const top = 720 - 24 - (followTop + 58 + listHeight + 8);
  const nextLeft = 38 + previous + 8;
  const card = {left: 24, top, right: Math.max(424, nextLeft + next + 16), bottom: 696};
  const rows = Array.from({length: 3}, (_, index) => {
    const rowTop = top + followTop + 58 + index * (row + separation);
    return placed('SpectatorCard/Teammates/Teammate_' + (index + 2), 'P' + (index + 2) + ' · Guest ' + (index + 1),
      38, rowTop, card.right - 16, rowTop + row, card);
  });
  return {card, controls: [placed('SpectatorCard/Respawn', 'Respawn', 38, top + 54, 214, top + 100, card),
    placed('SpectatorCard/PreviousTeammate', 'Previous teammate', 38, top + 108, 38 + previous, top + 108 + row,
      card),
    placed('SpectatorCard/NextTeammate', 'Next teammate', nextLeft, top + 108, nextLeft + next,
      top + 108 + row, card), ...rows]};
}
// The 06-26 layout gave the list 98 px (three 30 px rows, 4 px apart); the repaired one gives it three real rows.
const gapClosureList = 98;
const repairedList = 3 * 36 + 2 * 8;

// The status beside Respawn and the transfer message, as labels with the lines they really draw. Their rects may be
// larger than their text, as the centred status is.
const lettered = (pathName, text, left, top, right, bottom, drawn) => ({...placed(pathName, text, left, top, right,
  bottom), interactive: false, bounds: null, drawn});
const status = bottom => lettered('SpectatorCard/RespawnStatus', 'Respawn available shortly', 228, 446, 408, bottom,
  {left: 228, top: 446, right: 408, bottom});
const worldHelp = bottom => lettered('Hint', 'Move: A / D or Left / Right arrows.', 636, 36, 926, bottom,
  {left: 640, top: 39, right: 922, bottom: bottom - 3});
const transferred = top => lettered('ControlTransferred', 'You now control Survivor 4.', 424, top, 856, top + 42,
  {left: 424, top: top + 12, right: 856, bottom: top + 30});

test('SettledView_CoveredNotice_Rejected', async t => {
  await t.test('a respawn status whose second line is behind the follow buttons is rejected', () => {
    assert.equal(run.settledView(worldDraw([...repairedFollow(), status(508)])), false);
    assert.equal(run.settledView(worldDraw([...repairedFollow(), status(492)])), true);
  });

  await t.test('a transfer message over the world help is rejected, also when the help has grown', () => {
    assert.equal(run.settledView(worldDraw([worldHelp(133), transferred(112)])), false);
    assert.equal(run.settledView(worldDraw([worldHelp(133), transferred(141)])), true);
    assert.equal(run.settledView(worldDraw([worldHelp(160), transferred(141)])), false);
  });
});

test('SettledView_EscapingControl_Rejected', async t => {
  await t.test('the 06-26 spectator card with three teammates, its third row past the card and screen, is rejected',
    () => {
      const {card, controls} = spectatorCard(gapClosureList, recordedTheme);
      assert.deepEqual([card.top, controls.at(-1).y + controls.at(-1).height / 2], [378, 724]);
      assert.equal(run.settledView(worldDraw(controls)), false);
      assert.equal(run.settledView(worldDraw(controls.slice(0, -1))), true, 'two teammates fit the 06-26 card');
    });

  await t.test('today a list of that height leaves the third row on screen but past the card, and it is rejected', () => {
    const {card, controls} = spectatorCard(gapClosureList);
    assert.deepEqual([card.top, controls.at(-1).y + controls.at(-1).height / 2], [384, 714]);
    assert.equal(run.settledView(worldDraw(controls)), false);
    assert.equal(run.settledView(worldDraw(controls.slice(0, -1))), true, 'two teammates fit that card');
  });

  await t.test('the repaired spectator card holds three teammates inside the card and the screen', () => {
    const {card, controls} = spectatorCard(repairedList);
    assert.deepEqual([card.top, controls.at(-1).y + controls.at(-1).height / 2], [358, 688]);
    assert.equal(run.settledView(worldDraw(controls)), true);
  });

  await t.test('the spectator layout sizes its list from the real row height and the list separation', () => {
    const source = sourceFile('FoundationSpectatorPanel.cs');
    assert.match(source, new RegExp(String.raw`choicesHeight = MaximumTeammates \* row\s+`
      + String.raw`\+ \(MaximumTeammates - 1\) \* choices\.GetThemeConstant\(name: "separation"\);`));
    assert.match(source, /CustomMinimumSize = new Vector2\(x: 0, y: _choiceHeight\)/);
    assert.match(source, /private const int MaximumTeammates = 3;/);
    assert.doesNotMatch(source, /ChoicesHeight = 98|y: 30\)/);
  });

  await t.test('an interactive control past the screen edge is rejected, whatever its reported bounds', () => {
    const below = placed('RunHud/Actions/OpenInventory', 'Open inventory', 660, 690, 830, 730, screen);
    assert.equal(run.settledView(worldDraw([below])), false);
    below.bounds = {left: 0, top: 0, right: 1280, bottom: 800};
    assert.equal(run.settledView(worldDraw([below])), false);
    const right = placed(panels('CloseInventory'), 'Close inventory', 1112, 116, 1282, 156, screen);
    assert.equal(run.settledView(worldDraw([right])), false);
    const inside = placed('RunHud/Actions/OpenInventory', 'Open inventory', 660, 654, 830, 696, screen);
    assert.equal(run.settledView(worldDraw([inside])), true);
  });
});

// The outside-panel half of FoundationDrawObserver.Obstructed, mirrored on the recorded bounds: a control that
// leaves its panel without touching a sibling or the screen edge.
test('SettledView_OutsidePanel_Rejected', async t => {
  await t.test('the Run 3 Close inventory alone, past the panel edge at 1256 but on screen, is rejected', () => {
    const close = () => run3Pager()[0];
    assert.equal(run.settledView(worldDraw([close()])), false);
    assert.equal(run.settledView(worldDraw([{...close(), bounds: screen}])), true, 'only the panel half rejects it');
  });

  await t.test('a teammate row inside a container is checked against the card, not only a direct panel child', () => {
    const {controls} = spectatorCard(repairedList);
    const shorter = {...controls[0].bounds, bottom: 680};
    const draw = worldDraw(controls.map(entry => ({...entry, bounds: shorter})));
    assert.equal(run.settledView(draw), false, 'Teammate_4 at 652–688 leaves a card ending at 680');
  });

  await t.test('half a pixel past the panel is tolerated, one pixel is not', () => {
    const edge = right => placed(panels('CloseInventory'), 'Close inventory', right - 170, 116, right, 156);
    assert.equal(run.settledView(worldDraw([edge(1256.5)])), true);
    assert.equal(run.settledView(worldDraw([edge(1257)])), false);
  });

  await t.test('a scroll container row past the panel edge (bounds null) is accepted', () => {
    const row = placed(panels('NearbyChoices/Rows/NearbyChoice_Pile_1'), 'Pile', 824, 629, 1206, 669, null);
    assert.equal(run.settledView(worldDraw([row])), true, '44c26c6b: a scrolled nearby row below the panel at 640');
  });

  await t.test('an interactive control with unreported or malformed bounds is rejected', () => {
    const unreported = placed(panels('CloseInventory'), 'Close inventory', 1078, 116, 1248, 156);
    delete unreported.bounds;
    const malformed = placed(panels('CloseInventory'), 'Close inventory', 1078, 116, 1248, 156,
      {left: 24, top: 112, right: 1256});
    for (const entry of [unreported, malformed]) assert.equal(run.settledView(worldDraw([entry])), false);
  });

  await t.test('the observer clips against later siblings and the enclosure it records, as mirrored here', () => {
    const source = sourceFile('FoundationDrawObserver.cs');
    const obstructed = source.slice(source.indexOf('private bool Obstructed('), source.indexOf('private static bool'));
    const enclosure = source.slice(source.indexOf('private Rect2? Enclosure('), source.indexOf('/// <summary>',
      source.indexOf('private Rect2? Enclosure(')));
    const pattern = (...parts) => new RegExp(parts.join(String.raw`\s+`));
    assert.match(source, /bool covered = Obstructed\(control: control, rect: rect, enclosure: enclosure\);/);
    assert.match(source, /clipped = cut \|\| covered,/);
    assert.match(source, pattern(String.raw`bounds = Edges\(edges: enclosure is \{ \} box`,
      String.raw`\? \(box\.Position\.X, box\.Position\.Y, box\.End\.X, box\.End\.Y\) : null\),`));
    assert.match(source, pattern(String.raw`private static object\? Edges\(\(float Left, float Top, float Right, float Bottom\)\? edges\)`,
      String.raw`\{`, String.raw`return edges is \{ \} extent`,
      String.raw`\? new \{ left = extent\.Left, top = extent\.Top, right = extent\.Right, bottom = extent\.Bottom \} : null;`));
    // D-32: the drawn extent (text band, then every clipping ancestor) is recorded beside the full rect. The band and
    // clip arithmetic is FoundationPresentation.TextBand and Clipped, executed by CampWorldCueTests
    // (repair1R-IN-01); these pins hold the observer to calling them with the label's own values.
    assert.match(source, pattern(String.raw`drawn = Edges\(edges: drawn\)`, String.raw`\}\);`));
    assert.match(source, pattern(String.raw`if \(control is Label words && words\.GetThemeStylebox\(name: "normal"\) is StyleBoxEmpty style\)`,
      String.raw`\{`, String.raw`band = FoundationPresentation\.TextBand\(top: rect\.Position\.Y, height: rect\.Size\.Y,`,
      String.raw`alignment: words\.VerticalAlignment switch`, String.raw`\{`,
      String.raw`VerticalAlignment\.Center => PresentationTextAlignment\.Center,`,
      String.raw`VerticalAlignment\.Bottom => PresentationTextAlignment\.Bottom,`,
      String.raw`VerticalAlignment\.Fill => PresentationTextAlignment\.Fill,`,
      String.raw`_ => PresentationTextAlignment\.Top,`,
      String.raw`\}, lines: words\.GetVisibleLineCount\(\), lineHeight: words\.GetLineHeight\(\),`,
      String.raw`lineSpacing: words\.GetThemeConstant\(name: "line_spacing"\),`,
      String.raw`marginTop: style\.GetMargin\(margin: Side\.Top\), marginBottom: style\.GetMargin\(margin: Side\.Bottom\)\);`));
    assert.match(source, pattern(String.raw`for \(Node\? node = control\.GetParent\(\); node is Control parent; node = parent\.GetParent\(\)\)`,
      String.raw`\{`, String.raw`Rect2 clip = parent\.GetGlobalRect\(\);`,
      String.raw`if \(parent\.ClipContents\) \{ clips\.Add\(item: \(clip\.Position\.X, clip\.Position\.Y, clip\.End\.X, clip\.End\.Y\)\); \}`));
    assert.match(source, pattern(String.raw`drawn = FoundationPresentation\.Clipped\(`,
      String.raw`extent: \(rect\.Position\.X, band\.Top, rect\.End\.X, band\.Top \+ band\.Height\), clips: clips\);`));
    assert.match(obstructed, pattern(String.raw`Rect2 inner = rect\.Grow\(by: -0\.5f\);`,
      String.raw`if \(enclosure is \{ \} region && !region\.Encloses\(b: inner\)\)`, String.raw`\{`, 'return true;'));
    assert.match(obstructed, pattern(String.raw`for \(int index = control\.GetIndex\(\) \+ 1;`,
      String.raw`index < parent\.GetChildCount\(\); index\+\+\)`));
    assert.match(obstructed, pattern(String.raw`later\.GetGlobalRect\(\)\.Intersects\(b: inner\)\)`, String.raw`\{`,
      'return true;'));
    assert.match(enclosure, /new Rect2\(x: 0, y: 0, width: 1280, height: 720\)/);
    assert.match(enclosure, /node = control\.GetParent\(\); node is not null; node = node\.GetParent\(\)/);
    assert.match(enclosure, pattern(String.raw`if \(node is ScrollContainer\)`, String.raw`\{`, 'return null;',
      String.raw`\}`, String.raw`if \(node is Panel panel\)`, String.raw`\{`,
      String.raw`return panel\.GetGlobalRect\(\)\.Intersection\(b: screen\);`));
  });
});

// InventoryPaneLayout.Flow gives a control the larger of its current and minimum widths. A control placed
// from its minimum alone passes its right margin whenever it was created wider (06-26 GC-04: Close inventory was
// created 156 px wide, Close bag 82 px). InventoryPaneScreen places Close inventory. bandsKept also judges the drawn
// button: every solo picture and every camp picture with an open inventory requires its right edge at x 1 256.
test('WorkspaceLayout_RightAligned_UsesFlowWidth', () => {
  const sources = ['FoundationInventoryWorkspace.cs', 'InventoryPaneScreen.cs', 'InventoryPaneBags.cs',
    'InventoryPaneNearby.cs', 'InventoryPaneStash.cs', 'InventoryPaneLayout.cs'].map(name => sourceFile(name)).join('\n');
  const used = [...sources.matchAll(/- Math\.Max\(val1: (\w+)\.Size\.X, val2: (\w+)\.GetCombinedMinimumSize\(\)\.X\)/g)];
  assert.deepEqual(used.map(([, size, minimum]) => size === minimum ? size : size + '/' + minimum),
    ['close', 'close', 'next', 'next'], 'Close inventory, Close bag and both pager Next buttons');
  assert.doesNotMatch(sources, /- \w+\.GetCombinedMinimumSize\(\)\.X/, 'no right edge from the minimum alone');
  assert.match(sources, /internal void Flow\(float left, float top, float height, Control\[\] controls\)/);
  assert.doesNotMatch(sources, /_ = Flow\(/);
});

// Spec 17.6 has 11 px texts. In a window larger than 1280x720 the Nearest filter drops pixel rows of small letters, and
// every text inherits the filter of its layer. Pictures in these layers set their own filter.
test('RunScreens_LayerFilter_KeepsSmallTextWhole', () => {
  for (const name of ['FoundationInventoryWorkspace.cs', 'CampTabLayer.cs', 'FoundationSitePanel.cs']) {
    assert.deepEqual(sourceFile(name).match(/TextureFilterEnum\.\w+/g), ['TextureFilterEnum.Linear'], name);
  }
});

// The camp header (07-13, UA-2) right-aligns Close camp and the four tabs from measured Flow widths in the one shared
// layout helper. The CloseInventory settled-view fixtures in this file stay valid: the own-inventory workspace opened
// with I still builds Close inventory; only the camp window's Stash tab replaces it with the camp header.
test('CampHeader_RightAligned_UsesFlowWidth', () => {
  const read = name => sourceFile(name);
  const layout = read('FoundationCampLayout.cs');
  const window = read('FoundationCampWindow.cs');
  const workspace = read('InventoryPaneLayout.cs');
  assert.ok(layout.includes('Math.Max(val1: control.Size.X, val2: control.GetCombinedMinimumSize().X)'),
    'the shared Width rule is the Flow width');
  for (const [name, source] of [['FoundationCampLayout.cs', layout], ['FoundationCampWindow.cs', window]]) {
    assert.doesNotMatch(source, /- \w+\.GetCombinedMinimumSize\(\)\.X/, name + ': no right edge from the minimum alone');
  }
  assert.match(window, /_layout\.Width\(/, 'the camp header measures with the shared Width');
  assert.match(window, /using Model = KingdomZombies\.Foundation\.Camp\.FoundationCampInteraction;/);
  assert.match(window, /\bCampWindowChrome\.Layout\(/,
    'the camp header places through the engine-free CampWindowChrome.Layout');
  assert.match(workspace, /internal void Flow\(float left, float top, float height, Control\[\] controls\)\s*\{\s*_gateway\.RequireThread\(\);\s*_layout\.Flow\(/,
    'the workspace Flow delegates to the shared layout');
});

const escapeKey = 4194305;
const nativeKeys = new Map(Object.keys(runMenu.WINDOWS_KEYS).map(name =>
  [runMenu.WINDOWS_KEYS[name], runMenu.GODOT_KEYS[name]]));

// The scripted game applies one effect per acknowledged key press and acknowledges every delivered key.
function scriptedEscapes(t, scenes, {acknowledge = () => true, apply = () => true} = {}) {
  const directory = scratch(t);
  const peer = fakePeer(directory, 'solo', 4201);
  let scene = 0, events = 0;
  const show = (lastInput) => writeDraw(peer, {inputEvents: events, lastInput, ...scenes[scene].input},
    scenes[scene].controls);
  show(null);
  const input = fakeInput(directory, (target, request) => {
    if (request.action !== 'key' || !acknowledge(request)) return;
    if (request.pressed && apply(scene)) scene = Math.min(scene + 1, scenes.length - 1);
    events += 1;
    show({key: nativeKeys.get(request.key) ?? request.key, pressed: request.pressed, echo: false});
  });
  return {state: {directory, nonce, peers: [peer], input}, peer, sent: input.records};
}

const workspace = name => 'InventoryWorkspace/' + name;
const inRun = (controls, open = true) => ({input: {inventoryOpen: open, survivors: {Views: {}}},
  controls: [control('Menu/Start', 'Start', {visible: false}), ...controls]});
// The states of the in-run menu on its way to the main menu, one per key of the shared path.
const leaveScenes = () => [
  ...[['Main', 'Resume'], ['Main', 'Quit'], ['Main', 'Leave'], ['Leave', 'Stay'], ['Leave', 'Confirm']]
    .map(([Page, Focused]) => ({input: {inventoryOpen: false, survivors: {Views: {}}, runMenu: {Open: true, Page, Focused}},
      controls: [control('Menu/Start', 'Start', {visible: false})]})),
  {input: {inventoryOpen: false, runMenu: {Open: false}}, controls: menuControls()},
];
const d14Scenes = () => [
  inRun([control(workspace('ItemMenu/Options/QuantityToMove'), '3'), control(workspace('InventoryPanels/Bag_58/CloseBag_58')),
    control(workspace('InventoryPanels/Bag_63/CloseBag_63'))]),
  inRun([control(workspace('InventoryPanels/Bag_58/CloseBag_58')), control(workspace('InventoryPanels/Bag_63/CloseBag_63'))]),
  inRun([control(workspace('InventoryPanels/Bag_58/CloseBag_58'))]),
  inRun([]),
  inRun([], false),
  ...leaveScenes(),
];

test('Menu_EscapeEffects_FollowD14Order', async t => {
  await t.test('each acknowledged Escape shows the next D-14 effect until the in-run menu leaves the run', async t => {
    const {state, peer, sent} = scriptedEscapes(t, d14Scenes());
    const steps = await run.menu(state, peer);
    assert.deepEqual(steps, ['cancel drag or split preview', 'close bag window', 'close bag window',
      'close inventory window', 'leave through the in-run menu']);
    const keys = sent.filter(row => row.action === 'key');
    assert.deepEqual(keys.filter(row => row.pressed).map(row => row.key), [27, 27, 27, 27, 27, 38, 38, 13, 38, 13]);
    assert(keys.every((row, index) => row.key === keys[index - index % 2].key && row.pressed === (index % 2 === 0)));
  });

  await t.test('an open in-run menu steps back before anything under it', async t => {
    const [opened, , , confirming] = leaveScenes();
    const {state, peer} = scriptedEscapes(t, [confirming, opened, inRun([], false), ...leaveScenes()]);
    assert.deepEqual(await run.menu(state, peer), ['step back in the in-run menu', 'step back in the in-run menu',
      'leave through the in-run menu']);
  });

  await t.test('a menu key without its state fails with that state and presses nothing more', async t => {
    const {state, peer, sent} = scriptedEscapes(t, d14Scenes(), {apply: scene => scene !== 7});
    await assert.rejects(run.menu(state, peer), /RENDERED_DEADLINE solo in-run menu Leave\/Stay/);
    assert.deepEqual(sent.filter(row => row.action === 'key' && row.pressed).slice(4).map(row => row.key), [27, 38, 38, 13]);
  });

  await t.test('an acknowledged Escape without its effect fails with the step name', async t => {
    const {state, peer} = scriptedEscapes(t, d14Scenes(), {apply: scene => scene !== 2});
    await assert.rejects(run.menu(state, peer), /solo Escape acknowledged without its D-14 effect "close bag window"/);
  });

  await t.test('an open item menu closes before the bag windows', async t => {
    const scenes = d14Scenes().slice(2);
    scenes.unshift(inRun([control(workspace('ItemMenu/Options/@Label@116'), 'Berries'),
      control(workspace('InventoryPanels/Bag_58/CloseBag_58'))]));
    const {state, peer} = scriptedEscapes(t, scenes);
    assert.deepEqual((await run.menu(state, peer)).slice(0, 2), ['close item menu', 'close bag window']);
  });

  await t.test('an unacknowledged press still releases the key and reports the receipt', async t => {
    const {state, peer, sent} = scriptedEscapes(t, d14Scenes(), {acknowledge: request => !request.pressed});
    await assert.rejects(run.menu(state, peer), /RENDERED_DEADLINE native event solo\/27\/true/);
    assert.deepEqual(sent.filter(row => row.action === 'key').map(row => row.pressed), [true, false]);
  });

  await t.test('the menu already shown needs no Escape', async t => {
    const {state, peer, sent} = scriptedEscapes(t, leaveScenes().slice(-1));
    assert.deepEqual(await run.menu(state, peer), []);
    assert.equal(sent.filter(row => row.action === 'key').length, 0);
  });
});

// 07-28 (07-13 hand-off, research Pitfall 2): E at the main building opens the camp window on Stash, so the shared
// stash helper waits for the camp scope's main-building signal before it sends E.
test('CampStash_MainBuildingReach_OpensCampOnStash', async t => {
  const directory = scratch(t);
  const peer = fakePeer(directory, 'solo', 4301);
  // The scene below changes by a real timer, so a busy machine needs more than the usual 400 ms. The budget is only
  // the longest wait: a run that works ends as soon as the last scene is drawn.
  peer.budget = () => 5000;
  const world = () => ({World: {Elapsed: 0}, Views: {}});
  const away = {inventoryOpen: false, survivors: world(), nearby: null,
    campWindow: {Open: false, Tab: 'Stash', Pending: false, AtMainBuilding: false}};
  const reach = {...away, campWindow: {...away.campWindow, AtMainBuilding: true}};
  const stashTab = {inventoryOpen: true, nearby: {kind: 'Stash', page: 1},
    survivors: {World: {Elapsed: 0}, Views: {external: {Header: {Kind: 'Stash', TargetId: 'foundation.stash'},
      Rows: []}}}, campWindow: {Open: true, Tab: 'Stash', Pending: false, AtMainBuilding: true}};
  let scene = away, events = 0;
  const show = lastInput => writeDraw(peer, {inputEvents: events, lastInput, ...scene}, []);
  show(null);
  const input = fakeInput(directory, (target, request) => {
    if (request.action !== 'key') return;
    if (request.key === 69 && request.pressed && scene === reach) scene = stashTab;
    events += 1;
    show({key: request.key, pressed: request.pressed, echo: false});
  });
  const keysWhileAway = [];
  const timer = setTimeout(() => {
    keysWhileAway.push(input.records.filter(row => row.action === 'key').length);
    scene = reach;
    show(null);
  }, 300);
  t.after(() => clearTimeout(timer));
  const opened = await run.stash({directory, nonce, peers: [peer], input}, peer);
  assert.deepEqual(keysWhileAway, [0], 'no key is sent while the main building is out of reach');
  assert.deepEqual(input.records.filter(row => row.action === 'key').map(row => [row.key, row.pressed]),
    [[69, true], [69, false]]);
  assert.equal(opened.input.campWindow.Open, true);
  assert.equal(opened.input.campWindow.Tab, 'Stash');
  assert.equal(opened.input.survivors.Views.external.Header.Kind, 'Stash');
  assert.equal(opened.input.nearby.kind, 'Stash');
});

// R21: with two or more targets in reach E opens a list. The driver clicks the row of the target that it names. The row of
// a rally waits for a second after a change, and the driver waits with it.
test('UseTarget_OpenList_ClicksTheNamedRow', async t => {
  const rowsOf = usable => [{Kind: 'Rally', Id: 'left.rally', Text: 'Send squad · 25 money', Enabled: usable},
    {Kind: 'Site', Id: 'left.tower.1', Text: 'Tower 1 (left)', Enabled: true}];
  const world = (t, {found = 2, usable = true} = {}) => {
    const directory = scratch(t);
    const peer = fakePeer(directory, 'solo', 4303);
    let events = 0;
    const show = (open, lastInput, ready = usable) => writeDraw(peer, {inputEvents: events, lastInput, campaign: {Targets:
      {Open: open, Focus: 0, Count: found, Still: open, Refused: 0, Rows: open ? rowsOf(ready) : []}}}, open ? [0, 1].map(index =>
      control('TargetSelector/Rows/' + index + '/Text', rowsOf(ready)[index].Text, {x: 360, y: 500 + 44 * index})) : []);
    show(false, null);
    let open = false;
    const input = fakeInput(directory, (target, request) => {
      if (request.action === 'click') show(open = false, null);
      if (request.action !== 'key') return;
      open ||= request.pressed && found > 1;
      events += 1;
      show(open, {key: request.key, pressed: request.pressed, echo: false});
      if (!usable && !request.pressed) setTimeout(() => show(true, null, true), 60);
    });
    return {peer, state: {directory, nonce, peers: [peer], input}, clicks: () => input.records.filter(row =>
      row.action === 'click').map(({x, y}) => [x, y])};
  };
  await t.test('each row has its own place', async t => {
    for (const [kind, id, y] of [['Rally', 'left.rally', 500], ['Site', 'left.tower.1', 544]]) {
      const {state, peer, clicks} = world(t);
      assert.deepEqual(await run.useTarget(state, peer, kind, id), rowsOf(true));
      assert.deepEqual(clicks(), [[360, y]]);
    }
  });
  await t.test('one target needs no click', async t => {
    const {state, peer, clicks} = world(t, {found: 1});
    assert.deepEqual(await run.useTarget(state, peer, 'Site', 'left.tower.1'), []);
    assert.deepEqual(clicks(), []);
    await assert.rejects(run.openTargets(state, peer), /TARGET_LIST_CLOSED solo/);
  });
  await t.test('a row that waits is clicked when it is ready', async t => {
    const {state, peer, clicks} = world(t, {usable: false});
    await run.useTarget(state, peer, 'Rally', 'left.rally');
    assert.deepEqual(clicks(), [[360, 500]]);
  });
  await t.test('a target that is not in the list is an error and gets no click', async t => {
    const {state, peer, clicks} = world(t);
    await assert.rejects(run.useTarget(state, peer, 'Camp', 'main'), /TARGET_MISSING Camp main among Rally left\.rally/);
    assert.deepEqual(clicks(), []);
  });
  await t.test('the hint counts two targets and names one', () => {
    const hint = Count => run.reachHint({input: {campaign: {Targets: {Count}}}}, 'one line');
    assert.deepEqual([hint(1), hint(2), hint(3)], ['one line', '2 things in reach (E).', '3 things in reach (E).']);
  });
});

// The nodes of the open list as the game draws them: its frame ends at 596, and each row is 44 px high.
const listControls = rows => rows.length ? [control('TargetSelector', '', {x: 360, y: 562 - 22 * rows.length, width: 320,
  height: 68 + 44 * rows.length}), ...rows.map((row, index) => control('TargetSelector/Rows/' + index + '/Text', row.Text,
  {x: 360, y: 558 - 44 * (rows.length - 1 - index), width: 264, height: 44}))] : [];

// The list keeps its lower edge, so a row that goes moves the others. In run 65a68009 somebody left the reach between
// the draw that the driver had read and its click, and the click met the frame of the list, which does nothing.
test('TakeTarget_RowMovedBeforeTheClick_ClicksItsNewPlace', async t => {
  const main = {Kind: 'Camp', Id: 'main', Text: 'Main building', Enabled: true};
  const ignored = /RENDERED_DEADLINE solo the row of Camp main is taken/;
  const near = {Kind: 'Nearby', Id: 'nearby', Text: 'People and items nearby (1)', Enabled: true};
  const unusable = {...near, Enabled: false};
  // A game that loses its last row before the first `moves` clicks, and then takes a click only on the row itself. That
  // row cannot be used, so a click on it does nothing. The clicks come late: when the game works one off, the row has been away for `late` milliseconds.
  const world = (t, {moves = 1, deaf = false, late = 500} = {}) => {
    const directory = scratch(t);
    const peer = fakePeer(directory, 'solo', 4304);
    let rows = [main, near], clicks = 0, now = 0;
    const top = index => 558 - 44 * (rows.length - 1 - index);
    const show = () => writeDraw(peer, {inputEvents: 0, lastInput: null, nowMilliseconds: now, campaign: {Targets: {
      Open: rows.length > 0, Focus: 0, Count: 2, Still: rows.length > 0, Refused: 0, Rows: rows}}},
    listControls(rows));
    show();
    const timers = [];
    t.after(() => timers.forEach(clearTimeout));
    const input = fakeInput(directory, (target, request) => {
      if (request.action !== 'click') return;
      clicks += 1;
      if (clicks <= moves) {
        rows = rows.length === 2 ? [main] : [main, unusable];
        show();
        now += late;
      }
      const hit = rows.findIndex((row, index) => Math.abs(request.y - top(index)) < 22);
      if (hit >= 0 && !deaf) rows = [];
      for (let draw = 0; draw < 4; draw++) timers.push(setTimeout(show, 15 * draw));
    });
    return {peer, state: {directory, nonce, peers: [peer], input}, clicks: () => input.records.filter(row =>
      row.action === 'click').map(({x, y}) => [x, y])};
  };
  await t.test('a click that missed is made again where the row is now', async t => {
    const {state, peer, clicks} = world(t);
    assert.deepEqual(await run.takeTarget(state, peer, 'Camp', 'main'), [main]);
    assert.deepEqual(clicks(), [[360, 514], [360, 558]]);
  });
  await t.test('a row that stays gets one click, and a click that the game ignores is a fault', async t => {
    const {state, peer, clicks} = world(t, {moves: 0, deaf: true});
    await assert.rejects(run.takeTarget(state, peer, 'Camp', 'main'), ignored);
    assert.deepEqual(clicks(), [[360, 514]]);
  });
  await t.test('a click that the game ignores is a fault on the new place too', async t => {
    const {state, peer, clicks} = world(t, {deaf: true});
    await assert.rejects(run.takeTarget(state, peer, 'Camp', 'main'), ignored);
    assert.deepEqual(clicks(), [[360, 514], [360, 558]]);
  });
  // Half a second after a move the game refuses a click. So a click that it neither took nor refused was ignored.
  await t.test('a click that the game does not refuse just after a move is a fault', async t => {
    const {state, peer, clicks} = world(t, {deaf: true, late: 484});
    await assert.rejects(run.takeTarget(state, peer, 'Camp', 'main'), ignored);
    assert.deepEqual(clicks(), [[360, 514]]);
  });
  await t.test('a row that never comes to rest gets three clicks', async t => {
    const {state, peer, clicks} = world(t, {moves: 9, deaf: true});
    await assert.rejects(run.takeTarget(state, peer, 'Camp', 'main'), ignored);
    assert.deepEqual(clicks(), [[360, 514], [360, 558], [360, 514]]);
  });
});

// The game takes no press where something has just moved and counts it in `Refused`. So a press can do nothing although
// the row stands where the driver clicked it: the row went away and came back in between.
test('TakeTarget_PressThatTheGameRefuses_WaitsUntilTheRowsStand', async t => {
  const main = {Kind: 'Camp', Id: 'main', Text: 'Main building', Enabled: true};
  const near = {Kind: 'Nearby', Id: 'nearby', Text: 'People and items nearby (1)', Enabled: true};
  // A game that shows its steps one after the other, those of `start` at once, those of `during` before the first click
  // is over and the others after it. The second click takes the row.
  const world = (t, start, steps, during = []) => {
    const directory = scratch(t);
    const peer = fakePeer(directory, 'solo', 4305);
    const clicks = [], timers = [];
    let now, time = 0;
    const show = step => {
      const {Ms = 16, bare = false, ...shown} = step;
      now = {Still: true, Refused: 0, Rows: [main], ...shown};
      time += Ms;
      writeDraw(peer, {inputEvents: 0, lastInput: null, nowMilliseconds: time, campaign: {Targets: {
        Open: now.Rows.length > 0, Focus: 0, Count: 2, ...now}}}, bare ? [] : listControls(now.Rows));
    };
    // A list of steps among the steps is drawn at once. A bare step draws no row yet.
    const play = list => list.forEach((step, index) => timers.push(setTimeout(() => [step].flat().forEach(show),
      20 * (index + 1))));
    t.after(() => timers.forEach(clearTimeout));
    show(start[0]);
    play(start.slice(1));
    const input = fakeInput(directory, (target, request) => {
      if (request.action !== 'click') return;
      clicks.push([request.x, request.y, now.Still]);
      if (clicks.length === 1) during.forEach(show);
      play(clicks.length === 1 ? steps : [{Rows: []}]);
    });
    return {peer, state: {directory, nonce, peers: [peer], input}, clicks};
  };
  const taken = [{Rows: []}];
  await t.test('rows that have just moved are not clicked yet', async t => {
    const {state, peer, clicks} = world(t, [{Still: false}, {Still: false}, {Still: false}, {}], taken);
    await run.takeTarget(state, peer, 'Camp', 'main');
    assert.deepEqual(clicks, [[360, 558, true]]);
  });
  await t.test('the number of the row and its place come from one draw', async t => {
    const {state, peer, clicks} = world(t, [{Rows: [main, near], bare: true}, {Rows: [near, main]}], taken);
    await run.takeTarget(state, peer, 'Camp', 'main');
    assert.deepEqual(clicks, [[360, 558, true]]);
  });
  await t.test('a refused press on a row that is back in its place is made again', async t => {
    const Refused = 1;
    const {state, peer, clicks} = world(t, [{}], [{Still: false, Rows: [main, near]}, {Still: false, Refused},
      {Still: false, Refused}, {Still: false, Refused}, {Refused}]);
    await run.takeTarget(state, peer, 'Camp', 'main');
    assert.deepEqual(clicks, [[360, 558, true], [360, 558, true]]);
  });
  await t.test('a target that went is an error and gets no second click', async t => {
    const Refused = 1;
    const {state, peer, clicks} = world(t, [{Rows: [main, near]}], [{Still: false}, {Still: false, Refused},
      {Still: false, Refused}, {Refused}]);
    await assert.rejects(run.takeTarget(state, peer, 'Nearby', 'nearby'), /TARGET_MISSING Nearby nearby among Camp/);
    assert.deepEqual(clicks, [[360, 558, true]]);
  });
  await t.test('a refused press on rows that never moved is a fault', async t => {
    const Refused = 1;
    const {state, peer, clicks} = world(t, [{}], [{Refused}, {Refused}, {Refused}, {Refused}]);
    await assert.rejects(run.takeTarget(state, peer, 'Camp', 'main'),
      /RENDERED_DEADLINE solo the row of Camp main is taken/);
    assert.deepEqual(clicks, [[360, 558, true]]);
  });
  // Each of these games has a fault, and something moves near it. The move excuses nothing, so no second click follows.
  const Refused = 1, moved = {Still: false, Rows: [main, near]};
  for (const [name, steps] of Object.entries({
    'a press that the game ignores while the rows move': [moved, {Still: false}, {}, {}],
    'a press that the game ignores on a row that moves later': [{}, {}, {}, moved, moved, {...moved, Still: true}],
    'a press that the game refuses before anything moves': [{Refused}, {...moved, Refused}, {...moved, Refused},
      {...moved, Refused, Still: true}],
    'a press that the game refuses for a move that only its own word knows': [{Still: false}, {Still: false, Refused},
      {Still: false, Refused}, {Refused}],
    'a press that the game refuses for a move that comes later': [{Still: false, Refused}, {Still: false, Refused},
      {Still: false, Refused}, {...moved, Refused}, {...moved, Still: true, Refused}],
    'a press that the game refuses in the frame that shows the move': [{...moved, Refused}, {...moved, Refused},
      {...moved, Refused}, {...moved, Still: true, Refused}],
    'a press that the game ignores between two moves': [moved, {Still: false, Rows: [main, near, near], Ms: 600},
      {Rows: [main, near, near]}, {Rows: [main, near, near]}],
    'a press that the game refuses because a row came above': [{Still: false, Rows: [near, main]},
      {Still: false, Rows: [near, main], Refused}, {Still: false, Rows: [near, main], Refused},
      {Rows: [near, main], Refused}],
    'a press that the game ignores on the row that came to the place': [moved, {...moved, Ms: 500},
      {...moved, Still: true}, {...moved, Still: true}],
  })) {
    await t.test(name + ' is a fault', async t => {
      const {state, peer, clicks} = world(t, [{}], steps);
      await assert.rejects(run.takeTarget(state, peer, 'Camp', 'main'),
        /RENDERED_DEADLINE solo the row of Camp main is taken/);
      assert.deepEqual(clicks, [[360, 558, true]]);
    });
  }
  // The reader of the draws keeps only the newest 256. When the move has left them, a later answer would see the first
  // draw that is left as the move.
  await t.test('a click is judged once, and not again when the draws of the move are gone', async t => {
    const still = {...moved, Still: true};
    const {state, peer, clicks} = world(t, [{}], [{...still, Refused}, {...still, Refused},
      Array(235).fill({...still, Refused})], [moved, ...Array(40).fill(still)]);
    await assert.rejects(run.takeTarget(state, peer, 'Camp', 'main'),
      /RENDERED_DEADLINE solo the row of Camp main is taken/);
    assert.equal(clicks.length, 1);
  });
  await t.test('a press is refused for half a second after a move and not longer', async t => {
    for (const [Ms, count] of [[499, 2], [500, 1]]) {
      const {state, peer, clicks} = world(t, [{}], [{...moved, Refused}, {...moved, Refused},
        {...moved, Still: true, Refused}], [moved, {...moved, Ms}]);
      const taking = run.takeTarget(state, peer, 'Camp', 'main');
      if (count === 2) await taking;
      else await assert.rejects(taking, /RENDERED_DEADLINE solo the row of Camp main is taken/);
      assert.equal(clicks.length, count, Ms + ' ms');
    }
  });
});

// Without a window the keys lead the focus to the row. When the focus moves just after the targets changed, by itself or
// with an arrow, no key chooses for the rest of half a second. The record says so in `Steady` and counts such keys.
test('UseTarget_ByKeys_WaitsForTheFocusAndBlamesAnIgnoredKey', async t => {
  const rowOf = Id => ({Kind: 'Site', Id, Text: Id, Enabled: true});
  // A game without a window that answers the keys of the list. `before` is what happens when Enter goes down, and
  // `slips` when the list has opened. `wait` counts the frames after a change in which a moved focus takes no key.
  const world = (t, {slips = null, before = () => {}, wait = 4} = {}) => {
    const directory = scratch(t);
    const peer = {role: 'solo', directory, pid: 4306, sequence: 0, output: '', exit: null, error: null};
    fs.writeFileSync(path.join(directory, 'launch.json'), JSON.stringify({role: 'solo', pid: peer.pid}));
    const file = path.join(directory, 'input.request');
    const list = {Open: false, Focus: 0, Rows: [], Count: 2, Steady: false, RefusedKeys: 0};
    const keys = [];
    let frame = 0, inputEvents = 0, lastInput = null, held = 0;
    // The focus stays on its target. When this one goes, the next row takes the focus, or the last one.
    list.go = id => {
      const focused = list.Rows[list.Focus].Id;
      list.Rows = list.Rows.filter(row => row.Id !== id);
      held = wait;
      if (focused === id) Object.assign(list, {Focus: Math.min(list.Focus, list.Rows.length - 1), Steady: false});
      else list.Focus = list.Rows.findIndex(row => row.Id === focused);
    };
    const act = code => {
      if (code === native.key.interact && !list.Open) {
        Object.assign(list, {Open: true, Rows: ['a', 'b', 'c'].map(rowOf), Steady: true});
      } else if (code === native.key.down) {
        Object.assign(list, {Focus: (list.Focus + 1) % list.Rows.length, Steady: held === 0});
      } else if (code === native.key.enter) {
        keys.push([list.Rows[list.Focus].Id, list.Steady]);
        before(list);
        if (list.Steady && !list.deaf) Object.assign(list, {Open: false, Rows: [], Focus: 0, Steady: false});
        else if (!list.Steady) list.RefusedKeys += 1;
      }
    };
    const write = () => {
      const {go, deaf, ...Targets} = list;
      fs.appendFileSync(path.join(directory, 'frames.ndjson'), JSON.stringify({pid: peer.pid, nonce,
        provenance: 'read-only-state-observation', frame: ++frame, ready: true, inputEvents, lastInput,
        survivors: {World: {Elapsed: frame}}, campaign: {Targets}}) + '\n');
    };
    write();
    const timer = setInterval(() => {
      if (fs.existsSync(file)) {
        const request = JSON.parse(fs.readFileSync(file, 'utf8'));
        fs.rmSync(file);
        inputEvents += 1;
        lastInput = {key: request.key, pressed: request.pressed};
        if (request.pressed) act(request.key);
        if (request.pressed && request.key === native.key.interact) slips?.(list);
        fs.writeFileSync(path.join(directory, 'input.ack'), request.sequence + '\n');
      } else if (list.Open && held > 0 && --held === 0) list.Steady = true;
      write();
    }, 2);
    t.after(() => clearInterval(timer));
    return {peer, state: {peers: [peer], nonce}, keys, list};
  };
  const use = ({state, peer}, id) => native.useTarget(state, peer, 'Site', id);
  await t.test('Down leads to the row and Enter takes it at once', async t => {
    const game = world(t);
    assert.deepEqual((await use(game, 'b')).map(row => row.Id), ['a', 'b', 'c']);
    assert.deepEqual(game.keys, [['b', true]]);
  });
  await t.test('a focus that has just come to the row by itself gets no key yet', async t => {
    for (const aim of [use, ({state, peer}, id) => native.aimTarget(state, peer, 'Site', id)]) {
      const game = world(t, {slips: list => list.go('a')});
      await aim(game, 'b');
      assert.deepEqual(game.keys, aim === use ? [['b', true]] : []);
      assert.equal(game.list.Steady, aim !== use, 'the key that is left to the caller counts');
    }
  });
  await t.test('an arrow just after the targets changed gets no key yet', async t => {
    const game = world(t, {slips: list => list.go('c'), wait: 60});
    await use(game, 'b');
    assert.deepEqual(game.keys, [['b', true]]);
  });
  await t.test('a key that the game ignores on a focus that stands is a fault', async t => {
    const game = world(t, {before: list => { list.deaf = true; }});
    await assert.rejects(use(game, 'b'), /TARGET_NOT_TAKEN Site b: the game ignored the key/);
    assert.deepEqual(game.keys, [['b', true]]);
  });
  await t.test('a key that the game refuses without a reason is a fault', async t => {
    const game = world(t, {before: list => { list.Steady = false; }});
    await assert.rejects(use(game, 'b'), /TARGET_NOT_TAKEN Site b: the game refused the key with the focus on Site b/);
    assert.deepEqual(game.keys, [['b', true]]);
  });
  await t.test('a target that goes just before the key is not taken, and nothing else is', async t => {
    const game = world(t, {before: list => list.go('b')});
    await assert.rejects(use(game, 'b'), /TARGET_NOT_TAKEN Site b: the game refused the key with the focus on Site c/);
    assert.deepEqual(game.keys, [['b', true]]);
  });
});

test('Menu_OpenTargetList_ClosesFirst', async t => {
  const listed = inRun([control('TargetSelector/Rows/0/Text', 'Main building')], false);
  listed.input.campaign = {Targets: {Open: true, Focus: 0, Count: 2, Rows: []}};
  const {state, peer} = scriptedEscapes(t, [listed, inRun([], false), ...leaveScenes()]);
  assert.deepEqual(await run.menu(state, peer), ['close target list', 'leave through the in-run menu']);
});

// The tooltip of a hovered choice can repeat its text, in the coordinates of its own popup window. Only the option
// itself is pressed.
test('Control_HoveredOptionTooltip_IsNoCandidate', async t => {
  const peer = fakePeer(scratch(t), 'solo', 4302);
  const option = control(workspace('ItemMenu/Options/Open'), 'Open', {interactive: true, x: 590, y: 352});
  const label = parent => control(workspace('ItemMenu/Options/Open' + parent + '@Label@670'), 'Open', {x: 37, y: 17});
  writeDraw(peer, {inputEvents: 0, survivors: {Views: {}}}, [label('/@PopupPanel@671/'), option]);
  const point = await run.control(peer, run.title('Open'));
  assert.deepEqual([point.x, point.y], [590, 352]);
  writeDraw(peer, {inputEvents: 0, survivors: {Views: {}}}, [label('/'), option]);
  await assert.rejects(run.control(peer, run.title('Open')), /ItemMenu\/Options\/Open/, 'a second real control');
});

const campInput = (campWindow, open = false) => ({inventoryOpen: open, survivors: {Views: {}}, campWindow});
const campScene = (controls, campWindow, open = false) => ({input: campInput(campWindow, open),
  controls: [control('Menu/Start', 'Start', {visible: false}), ...controls]});
const campOpen = (tab, extra = {}) => ({Open: true, Tab: tab, Pending: false, AtMainBuilding: true, ...extra});
const campClosed = () => ({Open: false, Tab: 'Stash', Pending: false, AtMainBuilding: true});
const sitePanel = name => 'SitePanel/SitePanels/' + name;
const e168Scenes = () => [
  campScene([control('CampWindow/CampPanels/CampContent/QuantityField', '3', {focused: true, interactive: true})],
    campOpen('Food')),
  campScene([control(sitePanel('SiteChoices/Rows/SiteChoice_left_wall_1'), 'Left wall 1'),
    control(sitePanel('CloseSite'), 'Close site')], campClosed()),
  campScene([control(sitePanel('CloseSite'), 'Close site')], campClosed()),
  campScene([control('CampWindow/CampPanels/CloseCamp', 'Close camp')], campOpen('People')),
  inRun([], false),
  ...leaveScenes(),
];

test('Menu_CampEscapeEffects_FollowE168Order', async t => {
  await t.test('field, site list, site panel and camp window close before the menu', async t => {
    const {state, peer} = scriptedEscapes(t, e168Scenes());
    assert.deepEqual(await run.menu(state, peer), ['leave editing field', 'close site list', 'close site panel',
      'close camp window', 'leave through the in-run menu']);
  });
  await t.test('the camp Stash tab closes as the camp window with its inventory', async t => {
    const {state, peer} = scriptedEscapes(t, [campScene([control('InventoryWorkspace/InventoryPanels/CloseCamp',
      'Close camp')], campOpen('Stash'), true), inRun([], false), ...leaveScenes()]);
    assert.deepEqual(await run.menu(state, peer), ['close camp window', 'leave through the in-run menu']);
  });
  for (const [scene, step] of [[0, 'leave editing field'], [1, 'close site list'], [2, 'close site panel'],
    [3, 'close camp window']]) {
    await t.test('a missing ' + step + ' effect fails with its name', async t => {
      const {state, peer} = scriptedEscapes(t, e168Scenes(), {apply: index => index !== scene});
      await assert.rejects(run.menu(state, peer), new RegExp('Escape acknowledged without its D-14 effect "' + step + '"'));
    });
  }
  await t.test('the delivered D-14 scenes keep exactly the delivered steps', async t => {
    const {state, peer} = scriptedEscapes(t, d14Scenes());
    assert.deepEqual(await run.menu(state, peer), ['cancel drag or split preview', 'close bag window',
      'close bag window', 'close inventory window', 'leave through the in-run menu']);
  });
});

// 07-08 hand-off: the LAN driver's spectator center clamp is FoundationSpectator.CameraLimitPixels.
test('SpectatorCenter_CameraLimit_MatchesFoundationSpectator', () => {
  const spectator = sourceFile('FoundationSpectator.cs');
  const constant = name => Number(spectator.match(new RegExp('const \\w+ ' + name + ' = ([\\d_]+);'))[1]
    .replaceAll('_', ''));
  // The world is drawn enlarged (WorldCamera.Zoom), so the half viewport covers fewer world pixels.
  // The zoom shows the units of presentation.json on a screen of 1280 px.
  const view = JSON.parse(fs.readFileSync(path.join(gameProject, 'content/config/presentation.json'), 'utf8'));
  assert(sourceFile('WorldCamera.cs').replace(/\s+/g, ' ').includes('return 2 * FoundationSpectator.HalfViewportPixels'
    + ' / (settings.HorizontalUnits * FoundationSpectator.PixelsPerUnit);'), 'the zoom follows from the width');
  const zoom = 2 * constant('HalfViewportPixels') / (view.camera.horizontalUnits * constant('PixelsPerUnit'));
  assert.equal(zoom, 2.5);
  const limit = constant('TravelLimitSubunits') * constant('PixelsPerUnit') / 1000
    - constant('HalfViewportPixels') / zoom;
  assert(spectator.replace(/\s+/g, ' ').includes('CameraLimitPixels => (TravelLimitSubunits * PixelsPerUnit / 1000)'
    + ' - (HalfViewportPixels / WorldCamera.Zoom);'), 'the limit is the travel limit minus the zoomed half viewport');
  const source = fs.readFileSync(lanFile, 'utf8');
  const clamp = Number(source.match(/const cameraLimitPixels = (\d+);/)?.[1]);
  assert.equal(clamp, limit);
  assert.equal(clamp, 4864);
  assert.match(source, /Math\.max\(-cameraLimitPixels, Math\.min\(cameraLimitPixels,/);
  // The quarter-span handover rule and the body width read the same zoom: the 1280 px screen shows 1280 / Zoom world
  // pixels, and 1 u (16 world px) is 16 * Zoom screen px.
  assert.equal(Number(source.match(/const cameraSpanPixels = 1280 \/ ([\d.]+);/)?.[1]), zoom);
  assert.match(source, /Math\.abs\(target - held\) <= cameraSpanPixels \/ 4 \? 'smooth' : 'cut'/);
  assert.equal(Number(source.match(/const bodyWidth = (\d+);/)?.[1]), constant('PixelsPerUnit') * zoom);
});

// 07-28 changed regressions: the Phase 6 stash cases reach the stash through the camp window and close it with Close
// camp; the own inventory opened with I keeps Close inventory.
test('SurvivorsRendered_StashCases_UseCampWindow', () => {
  const body = (source, name) => {
    const start = source.indexOf('async function ' + name + '(');
    assert(start >= 0, name);
    const end = source.indexOf('\n}\n', start);
    return source.slice(start, end);
  };
  const soloSource = fs.readFileSync(soloFile, 'utf8');
  const lanSource = fs.readFileSync(lanFile, 'utf8');
  for (const name of ['stash', 'overlappingSelection']) {
    assert.match(body(soloSource, name), /named\('CloseCamp'\)/, name);
    assert.doesNotMatch(body(soloSource, name), /named\('CloseInventory'\)/, name);
  }
  assert.match(body(soloSource, 'inventory'), /named\('CloseInventory'\)/);
  const selection = body(soloSource, 'overlappingSelection');
  const target = selection.indexOf("named('NearbyTarget')");
  assert(target >= 0 && target < selection.indexOf('NearbyChoice_Npc_'), 'NearbyTarget before the first NPC choice');
  assert.doesNotMatch(selection, /if \(index\) await run\.choose\(state, peer, named\('NearbyTarget'\)\)/);
  assert.match(selection, /AtMainBuilding/);
  assert.match(body(lanSource, 'conflicts'), /named\('CloseCamp'\)/);
  assert.doesNotMatch(body(lanSource, 'conflicts'), /named\('CloseInventory'\)/);
});

function loadWith(file, stubs) {
  const loaded = new Module(file, module);
  loaded.filename = file;
  loaded.paths = Module._nodeModulePaths(path.dirname(file));
  const original = loaded.require.bind(loaded);
  loaded.require = id => stubs[id] ?? original(id);
  loaded._compile(fs.readFileSync(file, 'utf8'), file);
  return loaded.exports;
}

// The reproduced F13 stream (game-tests 069f23d0, guest-3 frames 701-757): the place receipt is the latest for 45 ms,
// then the workspace's own window request replaces it. Diagnostics write every frame, so each listed receipt stays
// the latest in the unlisted frames up to the next one; `skip` drops frames to simulate rows lost between reads.
function receiptFrames(t, rows, skip = []) {
  const directory = scratch(t);
  const peer = {role: 'guest-3', pid: 7, directory, quitRequested: false};
  const state = {nonce, peers: [peer]};
  const frame = (number, [, sequence, kind, status, replayed = false]) => ({frame: number, pid: 7, nonce,
    provenance: 'read-only-state-observation', survivors: {World: {}}, runAction: {sequence, kind, status, replayed}});
  const written = rows.flatMap((row, index) => Array.from({length: (rows[index + 1]?.[0] ?? row[0] + 1) - row[0]},
    (_, offset) => frame(row[0] + offset, row))).filter(entry => !skip.includes(entry.frame));
  fs.writeFileSync(path.join(directory, 'frames.ndjson'), written.map(row => JSON.stringify(row) + '\n').join(''));
  return {state, peer, before: frame(rows[0][0], rows[0])};
}

test('Receipt_ExactKind_IgnoresInterleaved', async t => {
  await t.test('the replacing workspace receipt is recorded, and the place receipt is the one accepted', async t => {
    const {state, peer, before} = receiptFrames(t, [[701, 15, 'external-items-page', 'Ready'],
      [754, 16, 'place', 'Applied'], [757, 17, 'workspace', 'Ready']]);
    const row = await native.receipt(state, peer, 'place', before, 'place receipt');
    assert.deepEqual([row.frame, row.runAction.status], [754, 'Applied']);
    assert.deepEqual(state.interleaved.map(entry => [entry.sequence, entry.kind, entry.status, entry.relation]),
      [[17, 'workspace', 'Ready', 'after']]);
  });
  await t.test('receipts of other kinds before the match are recorded, never accepted', async t => {
    const {state, peer, before} = receiptFrames(t, [[1, 3, 'select', 'Ready'], [2, 4, 'workspace', 'Ready'],
      [3, 5, 'place', 'Applied']]);
    const row = await native.receipt(state, peer, 'place', before, 'place receipt');
    assert.equal(row.runAction.sequence, 5);
    assert.deepEqual(state.interleaved.map(entry => [entry.sequence, entry.kind, entry.awaiting, entry.relation]),
      [[4, 'workspace', 'place', 'before']]);
  });
  await t.test('a receipt that a newer one hid in the same frame is found among the last receipts', async t => {
    const {state, peer, before} = receiptFrames(t, [[1, 6, 'move', 'Accepted'], [2, 6, 'move', 'Accepted'],
      [3, 8, 'move', 'Accepted']]);
    const file = path.join(peer.directory, 'frames.ndjson');
    const entry = (sequence, kind, status) => ({sequence, kind, status, replayed: false});
    const list = [entry(6, 'move', 'Accepted'), entry(7, 'attack', 'EmptyAmmo'), entry(8, 'move', 'Accepted')];
    fs.writeFileSync(file, fs.readFileSync(file, 'utf8').trim().split('\n').map(line => JSON.parse(line))
      .map(row => JSON.stringify({...row, runActions: row.frame < 3 ? list.slice(0, 1) : list}) + '\n').join(''));
    const row = await native.receipt(state, peer, 'attack', before, 'attack receipt');
    assert.deepEqual([row.frame, row.runAction], [3, list[1]]);
    assert.deepEqual(state.interleaved.map(noted => [noted.sequence, noted.relation]), [[8, 'after']]);
    await assert.rejects(native.receipt(state, peer, 'attack', row, 'next receipt', {ms: 300}), /SUBJECT_TIMEOUT/,
      'the found row does not offer its own receipts again');
  });
  await t.test('a replayed result or an earlier sequence is never the submitted request\'s receipt', async t => {
    const {state, peer, before} = receiptFrames(t, [[1, 4, 'select', 'Ready'], [2, 5, 'place', 'Applied', true],
      [3, 3, 'place', 'Applied']]);
    await assert.rejects(native.receipt(state, peer, 'place', before, 'place receipt', {ms: 300}),
      /SUBJECT_TIMEOUT place receipt/);
    assert.deepEqual(state.interleaved.map(entry => [entry.sequence, entry.replayed]), [[5, true]]);
  });
  await t.test('a known submitted sequence accepts only its own receipt, not an earlier same-kind one', async t => {
    const {state, peer, before} = receiptFrames(t, [[40, 8, 'select', 'Ready'], [41, 9, 'quick', 'Applied'],
      [44, 10, 'workspace', 'Ready'], [46, 11, 'quick', 'AccessLost']]);
    const row = await native.receipt(state, peer, 'quick', before, 'quick receipt', {submitted: 11});
    assert.deepEqual([row.frame, row.runAction.sequence, row.runAction.status], [46, 11, 'AccessLost']);
    assert.deepEqual(state.interleaved.map(entry => [entry.sequence, entry.kind, entry.submitted, entry.relation]),
      [[9, 'quick', 11, 'before'], [10, 'workspace', 11, 'before']]);
    const other = receiptFrames(t, [[40, 8, 'select', 'Ready'], [41, 9, 'quick', 'Applied']]);
    await assert.rejects(native.receipt(other.state, other.peer, 'quick', other.before, 'quick receipt',
      {ms: 300, submitted: 12}), /SUBJECT_TIMEOUT quick receipt/);
  });
  await t.test('frames dropped between reads fail the receipt closed instead of skipping its rows', async t => {
    const {state, peer, before} = receiptFrames(t, [[701, 15, 'external-items-page', 'Ready'],
      [754, 16, 'place', 'Applied'], [757, 17, 'workspace', 'Ready']], [720]);
    await assert.rejects(native.receipt(state, peer, 'place', before, 'place receipt', {ms: 300}),
      /FRAME_SPAN_GAP frame 720 missing before 721/);
  });
});

test('ExplainPress_FailedWait_NamesLastItemPress', async t => {
  const peer = fakePeer(scratch(t), 'solo', 4100);
  const press = {Sequence: 3, Item: 25, External: true, Button: 'left', CtrlFlag: false, CtrlHeld: true,
    ShiftFlag: false, ShiftHeld: false, DrawnToken: 4, ExternalToken: 4, Pending: null, ExternalPending: false,
    ExternalKind: 'Stash', FreeSlot: null, Equipped: false, Branch: 'quick'};
  assert.equal(run.pressMark(peer), 0);
  const draw = writeDraw(peer, {survivors: {World: {}, ItemPress: press}}, []);
  assert.deepEqual(run.itemPress(draw), press);
  assert.equal(run.itemPress({input: {survivors: {World: {}}}}), null);
  assert.equal(await run.explainPress(peer, 2, Promise.resolve(draw)), draw);
  await assert.rejects(run.explainPress(peer, 2, Promise.reject(new Error('RENDERED_DEADLINE solo stash-withdrawal'))),
    error => error.message === 'RENDERED_DEADLINE solo stash-withdrawal itemPress=' + JSON.stringify(press));
  const source = fs.readFileSync(soloFile, 'utf8') + fs.readFileSync(lanFile, 'utf8');
  for (const label of ['stash-withdrawal', 'one authority withdrawal', 'contested withdrawal denial']) {
    assert.match(source, new RegExp('explainPress\\(\\w+, \\w+, [^;]*\'' + label + '\''),
      label + ' names the item press since its mark');
  }
});

test('PressSince_StalePressAfterReopen_ReportsNoneSinceClick', async t => {
  const peer = fakePeer(scratch(t), 'solo', 4101);
  const press = sequence => ({Sequence: sequence, Item: 25, External: true, Button: 'left', CtrlFlag: false,
    CtrlHeld: true, ShiftFlag: false, ShiftHeld: false, DrawnToken: 4, ExternalToken: 4, Pending: null,
    ExternalPending: false, ExternalKind: 'Stash', FreeSlot: null, Equipped: false, Branch: 'quick'});
  writeDraw(peer, {survivors: {World: {}, ItemPress: press(1)}}, []);
  writeDraw(peer, {survivors: {World: {}}}, []);
  const mark = run.pressMark(peer);
  assert.equal(mark, 1, 'the mark is the highest press seen, even when the latest draw shows none');
  writeDraw(peer, {survivors: {World: {}, ItemPress: press(1)}}, []);
  assert.equal(run.pressSince(peer, mark), 'none-since-click', 'a reopened earlier press is not the awaited one');
  await assert.rejects(run.explainPress(peer, mark, Promise.reject(new Error('RENDERED_DEADLINE solo stash'))),
    error => error.message === 'RENDERED_DEADLINE solo stash itemPress=none-since-click');
  writeDraw(peer, {survivors: {World: {}, ItemPress: press(2)}}, []);
  writeDraw(peer, {survivors: {World: {}}}, []);
  assert.deepEqual(run.pressSince(peer, mark), press(2), 'a newer press is found even after the record is hidden');
  const solo = fs.readFileSync(soloFile, 'utf8');
  const lan = fs.readFileSync(lanFile, 'utf8');
  assert.match(solo, /const mark = run\.pressMark\(peer\);\n\s+await run\.press\(state, peer, key\.control, true\);/,
    'the solo mark is read before the Ctrl-click');
  assert.match(solo, /const press = run\.pressSince\(peer, mark\);/);
  assert.match(lan, /const winnerMark = run\.pressMark\(first\);\n\s+await withdraw\(state, first,/);
  assert.match(lan, /const winnerPress = run\.pressSince\(first, winnerMark\);/);
  assert.match(lan, /const loserMark = run\.pressMark\(second\);\n[^]*?const resting = await withdraw\(state, second,/);
  assert.match(lan, /const loserPress = run\.pressSince\(second, loserMark\);/);
  assert.doesNotMatch(solo + lan, /run\.itemPress\(/, 'no saved press reads only the latest draw');
});

test('Conflicts_LosingClick_EndsWithADenialOrAnEmptyCell', async t => {
  const {losingEnd} = require('./survivors-lan.cjs').helpers;
  const {within} = run;
  const {draws} = require('../../tools/lan-checks/rendered.cjs');
  const [Item, Mark] = [25, 3];
  // One losing click: the draws after it, each with the cell shown or not and the last item press, and the receipts.
  const ending = async (t, rows, receipts = []) => {
    const peer = fakePeer(scratch(t), 'guest-1', 4102);
    const press = Branch => ({Sequence: Branch ? Mark + 1 : Mark, Item, External: true, Branch: Branch ?? 'quick'});
    const draw = ([shown, branch]) => writeDraw(peer, {survivors: {World: {}, ItemPress: press(branch),
      Views: {external: {Rows: shown ? [{Id: Item}] : []}}}},
    shown ? [control('Run/NearbyStorage/Item_' + Item)] : []);
    draw([true]);
    fs.writeFileSync(path.join(peer.directory, 'frames.ndjson'), receipts.map(([kind, status], index) =>
      JSON.stringify({frame: index + 2, pid: peer.pid, nonce, provenance: 'read-only-state-observation',
        survivors: {World: {}}, runAction: {sequence: index + 6, kind, status, replayed: false}}) + '\n').join(''));
    const before = {frame: 1, runAction: {sequence: 5}};
    const later = native.contiguous(() => draws(peer), 'drawFrame', peer.frame + 1);
    rows.forEach(draw);
    return run.explainPress(peer, Mark, losingEnd({nonce, peers: [peer]}, peer, {before,
      frames: native.framesAfter(peer, before), mark: Mark, later, cell: within('/NearbyStorage/', 'Item_' + Item),
      item: Item}, 'contested withdrawal denial'));
  };
  const [Shown, Gone] = [true, false];
  await t.test('a sent request is denied', async t => {
    const row = await ending(t, [[Shown, 'quick'], [Gone, 'quick']], [['workspace', 'Ready'], ['quick', 'StaleItem']]);
    assert.deepEqual([row.runAction.sequence, row.runAction.status], [7, 'StaleItem']);
  });
  await t.test('an applied request is returned, and the case refuses it', async t => {
    assert.equal((await ending(t, [[Gone, 'quick']], [['quick', 'Applied']])).runAction.status, 'Applied');
  });
  await t.test('the cell was gone before the click', async t => assert.equal(await ending(t, [[Gone], [Gone]]), null));
  await t.test('the press met a cell of an older view', async t => {
    assert.equal(await ending(t, [[Shown, 'token'], [Gone, 'token']]), null);
  });
  const lost = {
    'a sent request without an answer': [[[Shown, 'quick'], [Gone, 'quick']], /"Branch":"quick"/],
    'a sent request with the answer to another one': [[[Gone, 'quick']], /"Branch":"quick"/, [['workspace', 'Ready']]],
    'a click on a cell that still shows, without a press': [[[Shown], [Gone]], /itemPress=none-since-click/],
    'a press without Ctrl': [[[Shown, 'drag'], [Gone, 'drag']], /"Branch":"drag"/],
    'a cell that stays': [[[Shown, 'token'], [Shown, 'token']], /"Branch":"token"/],
  };
  for (const [name, [rows, message, receipts]] of Object.entries(lost)) {
    await t.test(name, async t => assert.rejects(ending(t, rows, receipts), error =>
      /contested withdrawal denial/.test(error.message) && message.test(error.message)));
  }
  const source = fs.readFileSync(lanFile, 'utf8');
  assert.match(source, /await withdraw\(state, second, [^;]*;[^]*?const later = [^;]*;[^]*?losingEnd\(state, second,/,
    'only draws after the released Ctrl count');
  assert.match(source, /assert\(!laterReceipts\.some\(entry => entry\.status === 'Applied'\)/);
  assert.match(source, /assert\(observedStale \|\| sentNothing\(loserPress\)/);
});

test('OthersUnchanged_LoserTotalChangedAfterConflict_IsRejected', () => {
  const {othersUnchanged} = require('./survivors-lan.cjs').helpers;
  const picture = Money => ({draw: {input: {survivors: {Views: {status: {Header: {Hud: {Money}}}}}}}});
  const [host, guest] = [{role: 'host'}, {role: 'guest-1'}];
  const before = [picture(10), picture(4)];
  assert.equal(othersUnchanged([host, guest], host, before, [picture(13), picture(4)]), true,
    'the winner alone gains the withdrawn quantity');
  assert.equal(othersUnchanged([host, guest], host, before, [picture(13), picture(7)]), false,
    'a loser whose withdrawal also applied is caught against its own total before the conflict');
  assert.equal(othersUnchanged([host, guest], guest, before, [picture(10), picture(7)]), true);
  const source = fs.readFileSync(lanFile, 'utf8');
  assert.match(source, /assert\(othersUnchanged\(state\.peers, first, originals, final\),/);
  assert.doesNotMatch(source, /committed\.get\(peer\) === money\(at\(peer\)/, 'the old check compared a total with itself');
});

test('SoloHandover_Spans_ReadWithoutGaps', () => {
  const source = fs.readFileSync(soloFile, 'utf8');
  assert.match(source, new RegExp(String.raw`function since\(peer, previousDraw\) \{\s*const span = `
    + String.raw`native\.contiguous\(\(\) => draws\(peer\), 'drawFrame', previousDraw\.drawFrame \+ 1\);`
    + String.raw`\s*span\(\);\s*return span;`), 'the handover span is a gap-free reader anchored after its reference');
  assert.match(source,
    /function handover\(span, lastDraw\) \{\s*return span\(\)\.filter\(draw => draw\.drawFrame <= lastDraw\.drawFrame/);
  const spans = [['nearSpan', 'gate', 'life-transfer'], ['farSpan', 'dead', 'life-distant-cut']];
  for (const [name, reference, label] of spans) {
    assert.match(source, new RegExp('const ' + name + ' = since\\(peer, ' + reference + '\\.draw\\);\\s*'
      + "await run\\.choose\\(state, peer, named\\('Respawn'\\)\\);\\s*const \\w+ = await shot\\(state, peer, '"
      + label + "', row => " + name + '\\(\\)\\.length > 0\\s+&& '), label + ' polls its span before Respawn');
    assert.match(source, new RegExp('= handover\\(' + name + ', '), label + ' judges the polled span');
  }
  assert.doesNotMatch(source, /draws\(peer\)\.filter/, 'no handover reads the rolling buffer once');
});

test('FrameSpan_DroppedRows_FailClosed', async t => {
  await t.test('rows collected across reads stay contiguous from the reference on', () => {
    let rows = [{drawFrame: 9}, {drawFrame: 10}, {drawFrame: 11}];
    const span = native.contiguous(() => rows, 'drawFrame', 10);
    assert.deepEqual(span().map(row => row.drawFrame), [10, 11]);
    rows = [{drawFrame: 12}, {drawFrame: 13}];
    assert.deepEqual(span().map(row => row.drawFrame), [10, 11, 12, 13], 'earlier reads are kept');
    rows = [{drawFrame: 15}];
    assert.throws(span, /FRAME_SPAN_GAP drawFrame 14 missing before 15/);
  });
  await t.test('a span whose first row was already dropped fails', () => {
    assert.throws(native.contiguous(() => [{frame: 6}, {frame: 7}], 'frame', 5), /FRAME_SPAN_GAP frame 5/);
  });
});

test('Interleaved_Receipts_BelongToTheirCase', async t => {
  await t.test('a new case starts empty and its evidence lists only its own receipts', async t => {
    const {state, peer, before} = receiptFrames(t, [[1, 3, 'select', 'Ready'], [2, 4, 'workspace', 'Ready'],
      [3, 5, 'place', 'Applied']]);
    Object.assign(state, {directory: scratch(t), revision: 'test', rendered: false});
    const order = [];
    const cases = native.tracked({
      'case.failed': async current => {
        order.push(current.case);
        await native.receipt(current, peer, 'place', before, 'place receipt');
        throw new Error('failed before its evidence');
      },
      'case.next': async current => {
        order.push(current.case, current.interleaved.length);
        current.interleaved.push({case: 'case.other', sequence: 99});
        current.interleaved.push({case: 'case.next', sequence: 7});
        return native.evidence(current, 'case.next', [peer], {checked: true});
      }});
    await assert.rejects(cases['case.failed'](state), /failed before its evidence/);
    assert.deepEqual(state.interleaved.map(entry => [entry.case, entry.sequence]), [['case.failed', 4]]);
    await cases['case.next'](state);
    assert.deepEqual(order, ['case.failed', 'case.next', 0]);
    const written = JSON.parse(fs.readFileSync(path.join(state.directory, 'case.next.json'), 'utf8'));
    assert.deepEqual(written.interleaved, [{case: 'case.next', sequence: 7}]);
  });
});

// A game whose frame stands still while it starts a run: it acks the press, and nothing more until the run is there.
function startingGame(t, stallMs) {
  const directory = scratch(t);
  const peer = {role: 'host', pid: 7, directory, sequence: 0, quitRequested: false,
    budget: (left, message) => message.startsWith('RUN_START_SLOW') ? Math.min(left, 400) : left};
  const requests = [];
  const file = path.join(directory, 'input.request');
  let busyUntil = 0, frame = 0, started = false;
  const timer = setInterval(() => {
    if (Date.now() < busyUntil) return;
    fs.appendFileSync(path.join(directory, 'frames.ndjson'), JSON.stringify({frame: ++frame, ready: started}) + '\n');
    if (!fs.existsSync(file)) return;
    const request = JSON.parse(fs.readFileSync(file, 'utf8'));
    fs.rmSync(file);
    requests.push([request.action, request.control ?? request.pressed, started]);
    fs.writeFileSync(path.join(directory, 'input.ack'), request.sequence + '\n');
    if (request.pressed) [busyUntil, started] = [Date.now() + stallMs, true];
  }, 2);
  t.after(() => clearInterval(timer));
  return {state: {nonce, peers: [peer]}, peer, requests};
}

test('RunStart_FrameStandsStill_IsJudgedByItsOwnLimit', async t => {
  await t.test('the key is released when the run is there, and the time of the start is recorded', async t => {
    const {state, peer, requests} = startingGame(t, 150);
    await native.startRun(state, peer, 'Menu/Host');
    assert.deepEqual(requests, [['focus', 'Menu/Host', false], ['key', true, false], ['key', false, true]]);
    const [{role, control: button, milliseconds, limit}] = state.starts;
    assert.deepEqual([role, button, limit], ['host', 'Menu/Host', 12_000]);
    assert(milliseconds >= 100, 'the start took its time: ' + milliseconds);
  });
  await t.test('a slow start fails with its name and not as a key without an answer', async t => {
    const {state, peer} = startingGame(t, 60_000);
    await assert.rejects(native.startRun(state, peer, 'Menu/Host'), {message:
      'SUBJECT_TIMEOUT RUN_START_SLOW host has no run 12000 ms after Menu/Host'});
    assert.equal(state.starts, undefined);
  });
});

test('FightPicture_WithoutBlood_IsRejected', () => {
  const {bloody} = require(soloFile).helpers;
  const draw = extra => ({appearance: [{id: 'zombie-000001', kind: 'Hostiles', visible: true},
    {id: 'fight', kind: 'FightEffects', visible: true, drops: 0, spots: 0, ...extra}]});
  assert.equal(bloody(draw({drops: 3})), true, 'drops in the air');
  assert.equal(bloody(draw({spots: 2})), true, 'spots on the ground');
  assert.equal(bloody(draw()), false, 'only dust and sparks');
  assert.equal(bloody(draw({drops: 3, visible: false})), false, 'a hidden layer');
  assert.equal(bloody(draw({drops: undefined})), false, 'a record without counts');
  assert.equal(bloody({appearance: []}), false, 'no layer');
  const members = ['id', 'kind', 'visible', 'drops', 'spots'];
  const source = fs.readFileSync(path.join(__dirname, '../../game/foundation/automation/FoundationDrawFigures.cs'), 'utf8');
  const [, record] = source.match(/new\s*\{([^}]*"FightEffects"[^}]*)\}/);
  assert.deepEqual(record.split(',').map(part => part.trim().split(' ')[0]), members, 'the game writes these members');
});

test('FightRounds_Late_AreRepeatedAndNamed', async t => {
  const {Late, rounds} = require('./survivors-fights.cjs');
  const printed = t.mock.method(console, 'log', () => {});
  const play = (...ends) => async () => {
    const end = ends.shift();
    if (end instanceof Error) throw end;
    return end;
  };
  const left = [];
  const run = (state, ...ends) => rounds(state, async () => { left.push(state.case); }, play(...ends));
  await t.test('a late round is left, named in the output and in the evidence, and played again', async () => {
    const state = {case: 'a'};
    assert.equal(await run(state, new Late('STEP_OUT_LATE 710 for 700'), 'in time'), 'in time');
    assert.deepEqual([left.splice(0), state.late], [['a'], [{round: 1, reason: 'STEP_OUT_LATE 710 for 700'}]]);
    assert.equal(printed.mock.calls.at(-1).arguments[0], 'LATE ROUND 1 of 3 in a: STEP_OUT_LATE 710 for 700');
  });
  await t.test('the third late round fails the case', async () => {
    const state = {case: 'b'};
    await assert.rejects(run(state, new Late('one'), new Late('two'), new Late('three'), 'never'), {message: 'three'});
    assert.deepEqual([left.splice(0).length, state.late.length], [2, 3]);
  });
  await t.test('a wrong game is never played again', async () => {
    const state = {case: 'c'};
    await assert.rejects(run(state, new assert.AssertionError({message: 'the blow missed'}), 'never'), /the blow missed/);
    assert.deepEqual([left, state.late], [[], undefined]);
  });
});

const lan = require('./survivors-lan.cjs').helpers;
const people = [['local', 'Host'], ['b1', 'Guest 1'], ['b2', 'Guest 2'], ['b3', 'Guest 3']];

// A receiver's draw: the snapshot's ready participants and the four roster rows FoundationHud.Project draws.
function rosterDraw(binding, texts = null) {
  const Participants = people.map(([BindingId, Label], index) => ({BindingId, Label, Slot: index + 1, Ready: true,
    Actor: {PlayerId: 'player-' + index}}));
  const rows = texts ?? Participants.map(entry => 'P' + entry.Slot + (entry.BindingId === binding ? ' (You)' : '')
    + ' · ' + entry.Label);
  return {bindingId: binding, snapshot: {Participants},
    controls: [control('Roster/Header', 'Connected · 4/4 players'), ...rows.map((text, index) =>
      control('Roster/Player' + (index + 1), text))]};
}

test('Roster_DistinctNames_MatchSnapshotSlots', async t => {
  await t.test('every receiver accepts its own correct roster', () => {
    for (const [binding] of people) assert.equal(lan.rosterMatches(rosterDraw(binding), 4), true, binding);
  });
  await t.test('swapped names are rejected', () => {
    assert.equal(lan.rosterMatches(rosterDraw('b1', ['P1 · Guest 1', 'P2 (You) · Host', 'P3 · Guest 2',
      'P4 · Guest 3']), 4), false);
  });
  await t.test('a duplicated (You) marker is rejected', () => {
    assert.equal(lan.rosterMatches(rosterDraw('b1', ['P1 (You) · Host', 'P2 (You) · Guest 1', 'P3 · Guest 2',
      'P4 · Guest 3']), 4), false);
  });
  await t.test('the marker on another player\'s row is rejected', () => {
    assert.equal(lan.rosterMatches(rosterDraw('b2', ['P1 · Host', 'P2 (You) · Guest 1', 'P3 · Guest 2',
      'P4 · Guest 3']), 4), false);
  });
  await t.test('equal names cannot prove distinct identities', () => {
    const draw = rosterDraw('b1', ['P1 · Player 1', 'P2 (You) · Player 1', 'P3 · Player 1', 'P4 · Player 1']);
    for (const entry of draw.snapshot.Participants) entry.Label = 'Player 1';
    assert.equal(lan.rosterMatches(draw, 4), false);
  });
  await t.test('a hidden or missing row is rejected', () => {
    const hidden = rosterDraw('local');
    hidden.controls[4].visible = false;
    assert.equal(lan.rosterMatches(hidden, 4), false);
    const missing = rosterDraw('local');
    missing.controls.pop();
    assert.equal(lan.rosterMatches(missing, 4), false);
  });
  await t.test('the four controlled bodies must stand one body width apart', () => {
    const bodies = xs => ({actors: xs.map(screenX => ({screenX, visible: true}))});
    // Screen px at WorldCamera.Zoom 2.5: 1 u is 40 px, so bodies 1.5 u apart stand 60 px apart.
    assert.equal(lan.spread(bodies([640, 700, 760, 820]), 4), true);
    assert.equal(lan.spread(bodies([640, 680, 720, 760]), 4), true, 'exactly one body width apart');
    assert.equal(lan.spread(bodies([640, 664, 760, 820]), 4), false, 'run-1 bodies 0.6 u (24 px) apart');
    assert.equal(lan.spread(bodies([640, 679, 760, 820]), 4), false, 'under one body width (40 px)');
    assert.equal(lan.spread(bodies([640, 640, 760, 820]), 4), false);
    assert.equal(lan.spread(bodies([640, 700, 760]), 4), false);
  });
});

// Specification 17.9, Start: a new run has the survivors that run.json names, the players among them.
test('StartingSurvivors_OfRunJson_AreTheCountTheDriversWaitFor', async t => {
  const {startingSurvivors} = JSON.parse(fs.readFileSync(path.join(__dirname,
    '../../game/content/config/run.json'), 'utf8'));
  await t.test('the population of a session is complete at that number and not below it', () => {
    const row = people => ({snapshot: {SessionId: 's', Participants: [{Ready: true}, {Ready: true}]},
      survivors: {World: {Actors: Array.from({length: people}, (_, index) => ({Id: 'survivor-0' + index}))}}});
    assert.equal(lan.formed(row(startingSurvivors), 's', 2), true);
    assert.equal(lan.formed(row(startingSurvivors - 1), 's', 2), false);
    assert.equal(lan.formed(row(startingSurvivors), 's', 4), false, 'two of four players');
  });
  await t.test('the packaged game is asked for one rig of each, one of them with the crown', () => {
    const packaged = require('./survivors-packaged.cjs').helpers;
    const state = {root: path.join(__dirname, '../../../..')};
    const art = packaged.expectedArt(state);
    assert.deepEqual([art.actors, art.rigs.length, art.crowned.length], [startingSurvivors, startingSurvivors, 1]);
    assert(packaged.gameplayProbe.includes('get_child_count() != ' + startingSurvivors + ':'));
    packaged.verifyArt(state, structuredClone(art));
    // The engine keeps the places on the sheet as 32-bit numbers. Another place is refused all the same.
    const moved = by => {
      const live = structuredClone(art);
      const [rig] = live.crowned;
      for (const [name, region] of Object.entries(rig.regions)) rig.regions[name] = region.map(value => Math.fround(value));
      rig.regions.IT19_ArmBack[1] += by;
      return live;
    };
    packaged.verifyArt(state, moved(0));
    assert.throws(() => packaged.verifyArt(state, moved(0.01)), {code: 'ERR_ASSERTION'});
  });
  // Godot writes the import and remap files, so a fresh clone does not hold all of them.
  await t.test('every source file the package must hold is a file of the project', () => {
    const packaged = require('./survivors-packaged.cjs').helpers;
    for (const file of [...packaged.assetPaths, ...Object.keys(packaged.expectedConfig)]) {
      if (/\.(?:import|remap)$/.test(file)) continue;
      assert(fs.existsSync(path.join(__dirname, '../../game', file)), file);
    }
  });
});

test('Names_OfWalkingPlayers_StayOverTheirFigures', async t => {
  // A guest's draw at 40 px per u: its own actor is at 652 px and its figure is still at 623 px.
  const guest = (nameX, extra = {}) => ({input: {survivors: {World: {Actors: [{Id: 'survivor-01', BindingId: 'local'},
    {Id: 'survivor-02', BindingId: 'b1'}, {Id: 'survivor-03', BindingId: null}]}}},
    actors: [{bindingId: 'local', screenX: 510, nameX: 510, visible: true},
      {bindingId: 'b1', screenX: 652, nameX, visible: true}],
    appearance: [{id: 'survivor-01', kind: 'Actors', screenX: 510, visible: true},
      {id: 'survivor-02', kind: 'Actors', screenX: 623, visible: true},
      {id: 'survivor-03', kind: 'Actors', screenX: 672, visible: true}], ...extra});
  const walk = nameX => Array.from({length: 12}, () => guest(nameX));
  await t.test('a name over its figure is kept', () => {
    assert.deepEqual(lan.nameGaps(guest(623)), [0, 0]);
    assert.equal(lan.namesKept(lan.namesOver(walk(623.4))), true);
  });
  await t.test('a name that runs ahead with its actor is rejected', () => {
    assert.deepEqual(lan.nameGaps(guest(652)), [0, 29]);
    assert.equal(lan.namesKept(lan.namesOver(walk(652))), false);
  });
  await t.test('one draw with a name away from its figure is enough', () => {
    assert.equal(lan.namesKept(lan.namesOver([...walk(623), guest(626)])), false);
  });
  await t.test('a draw that does not tell the place of the name is rejected', () => {
    assert.equal(lan.namesKept(lan.namesOver(walk(undefined))), false);
  });
  await t.test('no draws, a few draws or draws without figures prove nothing', () => {
    assert.equal(lan.namesKept(lan.namesOver([])), false);
    assert.equal(lan.namesKept(lan.namesOver(walk(623).slice(0, 9))), false);
    assert.equal(lan.namesKept(lan.namesOver(walk(623).map(draw => ({...draw, appearance: []})))), false);
  });
});

test('LanRoles_DevelopmentPcAndFourPlayerVariants_SelectHostAndGuestOrFourRoles', async t => {
  await t.test('the saved cases run a host and one guest', () => {
    assert.deepEqual(lan.rolesFor(['survivors.lan.population', 'survivors.lan.succession']), ['host', 'guest-1']);
  });
  await t.test('the Phase 11 variants run the four roles', () => {
    assert.deepEqual(lan.rolesFor(['survivors.lan.conflicts.four-player']), ['host', 'guest-1', 'guest-2', 'guest-3']);
  });
  await t.test('one group never mixes both forms or runs without a case', () => {
    assert.throws(() => lan.rolesFor(['survivors.lan.population', 'survivors.lan.population.four-player']));
    assert.throws(() => lan.rolesFor([]));
  });
  await t.test('a host and guest roster and two bodies are judged at their own count', () => {
    const two = rosterDraw('b1');
    two.snapshot.Participants.splice(2);
    two.controls.splice(3);
    assert.equal(lan.rosterMatches(two, 2), true);
    assert.equal(lan.rosterMatches(two, 4), false);
    assert.equal(lan.rosterMatches(rosterDraw('b1'), 2), false);
    const bodies = xs => ({actors: xs.map(screenX => ({screenX, visible: true}))});
    assert.equal(lan.spread(bodies([640, 700]), 2), true);
    assert.equal(lan.spread(bodies([640, 664]), 2), false);
  });
  await t.test('every saved case and variant has a driver entry', () => {
    const {cases} = require('./survivors-lan.cjs');
    assert.deepEqual(Object.keys(cases), ['population', 'conflicts', 'succession', 'population.four-player',
      'conflicts.four-player', 'succession.four-player'].map(name => 'survivors.lan.' + name));
  });
});

// A dead host's committed draw: the spectator camera, the drawn camera center and one teammate's position.
function heldDraw(drawFrame, cameraX, teammateX, extra = {}) {
  return {drawFrame, cameraX, input: {spectator: {Visible: true, Followed: null, Camera: -128, ...extra},
    survivors: {World: {Actors: [{Id: 'survivor-02', X: teammateX}]}}}};
}

// The same draw with the clock of the machine in milliseconds, which also numbers it. The game time is 14,848 ms
// behind that clock unless it is given, as in the stored run of the death at 753.
function clockDraw(now, cameraX, teammateX = -8000, elapsed = now - 14848) {
  const draw = heldDraw(now, cameraX, teammateX);
  draw.input.nowMilliseconds = now;
  draw.input.survivors.World.Elapsed = elapsed;
  return draw;
}

// Where the camera stands at `now` when a kick of `from` px starts at `start`: the law of CameraKick.
function kickedTo(start, from, now, length = 150) {
  const left = 1 - (now - start) / length;
  return -128 + (left > 0 && left <= 1 ? from * left * left : 0);
}

test('Succession_CameraHold_AllowsOnlyTheKickOfTheKillingBlow', async t => {
  // The death is at 753 and the drawn blow touches at 803, so the frame at 15,650 is the last one before the touch
  // and the kick starts at 15,700 at the latest. The stand-in stands to the right, so the picture goes to the left.
  const blow = {way: -1, contact: 803};
  const still = [clockDraw(16300, -128, -7400), clockDraw(16700, -128, -6850)];
  const hold = (draws, by = blow) => lan.cameraHold([...draws, ...still], 'survivor-02', 1150, by);
  // Frames of 16 ms with the camera where `place` puts it.
  const frames = (place, to = 15890) => Array.from({length: Math.floor((to - 15650) / 16) + 1},
    (_, index) => clockDraw(15650 + (16 * index), place(15650 + (16 * index))));
  const measured = [clockDraw(15697, -129.24178, -8000, 845), clockDraw(15776, -128.14497, -8000, 923),
    clockDraw(15822, -128, -8000, 969)];
  const shown = clockDraw(15617, -128, -8000, 769);

  await t.test('the kick of the stored run is a hold, from its first moved draw and from the draw before', () => {
    assert.equal(hold(measured), true);
    assert.equal(hold([shown, ...measured]), true);
  });
  await t.test('a whole kick in frames of 16 ms is a hold, and so is no kick at all', () => {
    assert.equal(hold(frames(now => kickedTo(15667, -1.94, now))), true);
    assert.equal(hold(frames(() => -128)), true);
  });
  await t.test('the same pictures in a hold that no blow begins are no hold', () => {
    assert.equal(hold(measured, null), false);
    assert.equal(lan.cameraHold([...measured, ...still], 'survivor-02', 1150), false);
  });
  await t.test('a kick is 2 px of the world at most', () => {
    assert.equal(hold(frames(now => kickedTo(15667, -2, now))), true);
    assert.equal(hold(frames(now => kickedTo(15667, -2.05, now))), false);
    assert.equal(hold(frames(now => kickedTo(15667, -5, now))), false);
  });
  await t.test('a kick goes away from the one who struck', () => {
    assert.equal(hold(frames(now => kickedTo(15667, 1.94, now))), false);
    assert.equal(hold(frames(now => kickedTo(15667, 1.94, now)), {...blow, way: 1}), true);
  });
  await t.test('a kick starts within a long frame after the last frame before the touch', () => {
    assert.equal(hold(frames(now => kickedTo(15700, -1.94, now))), true);
    assert.equal(hold(frames(now => kickedTo(15730, -1.94, now))), false);
    assert.equal(hold(frames(now => kickedTo(15900, -1.94, now), 16100)), false);
  });
  await t.test('the frame at the touch is not a frame before it', () => {
    const draws = frames(now => kickedTo(15714, -1.94, now));
    draws[1].input.survivors.World.Elapsed = blow.contact;
    assert.equal(hold(draws), false);
  });
  await t.test('a kick starts 50 ms after the frame before the touch at the latest, and not 51 ms', () => {
    const times = [15650, 15700, 15716, 15732, 15748, 15764, 15780, 15796, 15812, 15828, 15844, 15860];
    assert.equal(hold(times.map(now => clockDraw(now, kickedTo(15700, -1.94, now)))), true);
    assert.equal(hold(times.map(now => clockDraw(now, kickedTo(15701, -1.94, now)))), false);
  });
  await t.test('a kick does not start before the frame before the touch', () => {
    assert.equal(hold(frames(now => kickedTo(15667, -1.94, now)), {...blow, contact: 900}), false);
  });
  await t.test('a kick starts 1 ms after the frame before the touch at the earliest, and not in that frame', () => {
    const times = [15650, 15651, 15667, 15683, 15699, 15715, 15731, 15747, 15763, 15779, 15795, 15811];
    assert.equal(hold(times.map(now => clockDraw(now, kickedTo(15651, -1.94, now)))), true);
    assert.equal(hold(times.map(now => clockDraw(now, kickedTo(15650, -1.94, now)))), false);
  });
  await t.test('a hold that begins late in the kick is a hold', () => {
    assert.equal(hold(frames(now => kickedTo(15667, -1.94, now)).filter(draw => draw.drawFrame >= 15767)), true);
  });
  await t.test('a hold that begins after the touch gets its kick within a long frame', () => {
    const late = place => frames(place).filter(draw => draw.drawFrame >= 15698);
    assert.equal(hold(late(now => kickedTo(15746, -1.94, now))), true);
    assert.equal(hold(late(now => kickedTo(15762, -1.94, now))), false);
  });
  await t.test('a picture that fades faster or slower than a kick is no hold', () => {
    assert.equal(hold(frames(now => kickedTo(15667, -1, now, 135))), false);
    assert.equal(hold(frames(now => kickedTo(15680, -1.9, now, 165))), false);
  });
  await t.test('a picture that waits beside its place and jumps back is no hold', () => {
    assert.equal(hold(frames(now => now >= 15667 && now < 15800 ? -129.5 : -128)), false);
  });
  await t.test('a picture that slides back evenly is no hold', () => {
    assert.equal(hold(frames(now => now >= 15667 && now < 15817 ? -128 - (1.94 * (15817 - now) / 150) : -128)),
      false);
  });
  await t.test('a kick that ends early is no hold', () => {
    assert.equal(hold(frames(now => now < 15720 ? kickedTo(15667, -1.94, now) : -128)), false);
  });
  await t.test('a second kick is no hold', () => {
    assert.equal(hold(frames(now => kickedTo(15667, -1.94, now) + kickedTo(15850, -1, now) + 128, 16100)), false);
  });
  await t.test('a camera that moves during the kick is no hold', () => {
    const draws = frames(now => kickedTo(15667, -1.94, now));
    draws[3].input.spectator.Camera = -118.4;
    assert.equal(hold(draws), false);
  });
  await t.test('a moved picture without the clock of every draw is no hold', () => {
    const draws = frames(now => kickedTo(15667, -1.94, now));
    delete draws[12].input.nowMilliseconds;
    assert.equal(hold(draws), false);
    assert.equal(hold([heldDraw(10, -129, -8000)]), false);
  });
  await t.test('a picture that rests beside the camera is no hold', () => {
    const beside = draws => draws.map(draw => ({...draw, cameraX: draw.cameraX + 500}));
    assert.equal(lan.cameraHold(beside([...measured, ...still]), 'survivor-02', 1150, blow), false);
    assert.equal(lan.cameraHold(beside([heldDraw(10, -128, -8000), heldDraw(20, -128, -6850)]), 'survivor-02', 1150),
      false);
  });
  await t.test('one still draw after the kick is no hold', () => {
    assert.equal(lan.cameraHold([...measured.slice(0, 2), clockDraw(16700, -128, -6850)], 'survivor-02', 1150, blow),
      false);
    assert.equal(lan.cameraHold([...measured.slice(0, 2), clockDraw(16300, -128, -7400),
      clockDraw(16700, -128, -6850)], 'survivor-02', 1150, blow), true);
  });
});

// The check of the death hold copies two numbers of the game's code and the zoom, which follows from the presentation
// file by the rule of WorldCamera.ZoomOf. Only that hold gets the blow.
test('Succession_DeathHold_UsesTheNumbersOfTheGameAndTheKillingBlow', () => {
  const source = fs.readFileSync(lanFile, 'utf8');
  // A number that is not found would be equal to another one that is not found.
  const number = (text, pattern) => {
    const found = text.match(pattern);
    assert(found, 'a number is written as ' + pattern);
    return Number(found[1]);
  };
  assert.equal(number(source, /const strikeLeadMilliseconds = (\d+);/),
    number(sourceFile('SoundHands.cs'), /const double LeadMilliseconds = (\d+);/));
  assert.equal(number(source, /const kickFrameMilliseconds = (\d+);/),
    number(sourceFile('CameraKick.cs'), /const double FrameMilliseconds = (\d+);/));
  const view = JSON.parse(fs.readFileSync(path.join(gameProject, 'content/config/presentation.json'), 'utf8'));
  const zoom = 2 * number(sourceFile('FoundationSpectator.cs'), /const int HalfViewportPixels = (\d+);/)
    / (view.camera.horizontalUnits * number(sourceFile('FoundationSpectator.cs'), /const int PixelsPerUnit = (\d+);/));
  assert(sourceFile('WorldCamera.cs').replace(/\s+/g, ' ').includes('return 2 * FoundationSpectator.HalfViewportPixels '
    + '/ (settings.HorizontalUnits * FoundationSpectator.PixelsPerUnit);'));
  assert.equal(number(source, /const kickPixels = cameraKick\.pixels \/ ([\d.]+);/), zoom);
  const calls = [...source.replace(/\s+/g, ' ').matchAll(/cameraHold\(([^{};]*?)\), '/g)].map(match => match[1]);
  assert.deepEqual(calls, ['afterDeath(draw), identities[1].actor, 1150, killing',
    'afterLoss(draw), identities[3].actor, 300', 'afterLoss(draw), null, 0']);
  assert.match(source, /const killing = killingBlow\(death\.draw\.input, previous\.actor, 'fixture\.melee-a'\);/);
});

test('Succession_KillingBlow_TellsTheSideAndTheTouch', async t => {
  const row = (struckX, facing) => ({survivors: {World: {
    Corpses: [{Id: 'run.corpse.1', SurvivorId: 'survivor-01', X: -8000, At: 753}],
    Actors: [{Id: 'survivor-02', X: -8000}, {Id: 'fixture.melee-a', X: struckX, Facing: facing}]}}});
  await t.test('the picture goes away from the one who struck, and the blow touches 50 ms after the death', () => {
    assert.deepEqual(lan.killingBlow(row(-7110, -1), 'survivor-01', 'fixture.melee-a'), {way: -1, contact: 803});
    assert.deepEqual(lan.killingBlow(row(-8890, 1), 'survivor-01', 'fixture.melee-a'), {way: 1, contact: 803});
  });
  await t.test('at one place the picture goes the way the one who struck faces', () => {
    assert.equal(lan.killingBlow(row(-8000, -1), 'survivor-01', 'fixture.melee-a').way, -1);
    assert.equal(lan.killingBlow(row(-8000, 1), 'survivor-01', 'fixture.melee-a').way, 1);
  });
  await t.test('a body or a striker that is not there is refused', () => {
    assert.throws(() => lan.killingBlow(row(-7110, -1), 'survivor-03', 'fixture.melee-a'));
    assert.throws(() => lan.killingBlow(row(-7110, -1), 'survivor-01', 'fixture.melee-b'));
  });
});

test('Succession_CameraHold_RequiresDistinctDraws', async t => {
  await t.test('one pose over two distinct draws while the teammate travels is a hold', () => {
    assert.equal(lan.cameraHold([heldDraw(10, -128, -8000), heldDraw(11, -128, -7400),
      heldDraw(40, -128, -6850)], 'survivor-02', 1150), true);
  });
  await t.test('a single draw is rejected', () => {
    assert.equal(lan.cameraHold([heldDraw(10, -128, -6850)], 'survivor-02', 0), false);
  });
  await t.test('the same draw twice is not two committed draws', () => {
    assert.equal(lan.cameraHold([heldDraw(10, -128, -8000), heldDraw(10, -128, -6850)], 'survivor-02', 1150), false);
  });
  await t.test('a moving camera is rejected', () => {
    assert.equal(lan.cameraHold([heldDraw(10, -128, -8000), heldDraw(20, -118.4, -6850)], 'survivor-02', 1150),
      false);
    assert.equal(lan.cameraHold([heldDraw(10, -128, -8000), heldDraw(20, -128, -6850, {Camera: -118.4})],
      'survivor-02', 1150), false);
  });
  await t.test('a teammate that did not travel cannot separate the poses', () => {
    assert.equal(lan.cameraHold([heldDraw(10, -128, -8000), heldDraw(20, -128, -7900)], 'survivor-02', 1150), false);
  });
  await t.test('a followed or hidden spectator is not a hold', () => {
    assert.equal(lan.cameraHold([heldDraw(10, -128, -8000), heldDraw(20, -128, -6850,
      {Followed: {Survivor: 'survivor-02'}})], 'survivor-02', 1150), false);
    assert.equal(lan.cameraHold([heldDraw(10, -128, -8000), heldDraw(20, -128, -6850, {Visible: false})],
      'survivor-02', 1150), false);
  });
  await t.test('with no other teammate the pose alone is judged over distinct draws', () => {
    assert.equal(lan.cameraHold([heldDraw(10, -128, -8000), heldDraw(40, -128, -8000)], null, 0), true);
    assert.equal(lan.cameraHold([heldDraw(10, -128, -8000)], null, 0), false);
    assert.equal(lan.cameraHold([heldDraw(10, -128, -8000), heldDraw(40, -118.4, -8000)], null, 0), false);
    assert.equal(lan.cameraHold([heldDraw(10, -128, -8000), heldDraw(40, -128, -8000,
      {Followed: {Survivor: 'survivor-02'}})], null, 0), false);
  });
});

test('SuccessionFollowControls_TargetAlreadyFollowed_CannotBeClicked', async t => {
  const spectating = Followed => ({input: {spectator: {Visible: true, Followed}}});
  await t.test('only a draw that does not follow the target lets a follow click act', () => {
    assert.equal(lan.awaitsFollow(spectating(null), 'survivor-02'), true);
    assert.equal(lan.awaitsFollow(spectating({Survivor: 'survivor-03'}), 'survivor-02'), true);
    assert.equal(lan.awaitsFollow(spectating({Survivor: 'survivor-02'}), 'survivor-02'), false);
    assert.equal(lan.awaitsFollow({input: {spectator: {Visible: false, Followed: null}}}, 'survivor-02'), false);
    assert.equal(lan.awaitsFollow(undefined, 'survivor-02'), false);
  });
  await t.test('every follow click is guarded and its picture waits for a draw after the click', () => {
    const source = fs.readFileSync(lanFile, 'utf8');
    assert.doesNotMatch(source, /run\.choose\(state, host, named\('(?:Next|Previous)Teammate'\)\)/);
    assert.doesNotMatch(source, /run\.choose\(state, host, named\('Teammate_'/);
    assert.match(source, /assert\(awaitsFollow\(run\.last\(host\), survivor\)[^;]*;\s*return run\.choose\(state, host, named\(control\)\);/);
    for (const control of ['NextTeammate', 'PreviousTeammate', 'Teammate_']) {
      assert.match(source, new RegExp("chooseFollow\\(state, host, '" + control), control);
    }
    for (const label of ['succession-previous', 'succession-chosen']) {
      assert.match(source, new RegExp("await shot\\(state, host, '" + label + "', [^;]*, clicked\\);"), label);
    }
  });
  await t.test('with one teammate Previous and the list each start after it rejoins unfollowed', () => {
    const source = fs.readFileSync(lanFile, 'utf8');
    assert.match(source, /awaitsFollow\(draw, target\)[^;]*'rejoined teammate not yet followed'[^;]*;\s*prior = await previousTo\(target\);/);
    assert.match(source, /prior = await previousTo\(target\);\s*await run\.menu\(state, followed\);[^]*?'followed teammate lost again'/);
    assert.match(source, /awaitsFollow\(draw, target\)[^;]*'teammate rejoined again'[^;]*;\s*chosen = await chosenFrom\(/);
  });
});

// Committed frames of a dead host: its status view times and the corpse recording the death.
function deadFrame(frame, rootTime, canRespawn, opensAt = 1115, deathAt = 115) {
  return {frame, spectator: {Visible: true, CanRespawn: canRespawn}, survivors: {Views: {status: {Header:
    {OpensAt: opensAt, RootTime: rootTime}}}, World: {Corpses: [{SurvivorId: 'survivor-01', At: deathAt}]}}};
}

test('Succession_RespawnGateAndHandover_FollowTheirRules', async t => {
  await t.test('disabled before the authoritative second and enabled after it', () => {
    const gate = lan.respawnGate([deadFrame(1, 152, false), deadFrame(2, 1100, false), deadFrame(3, 1137, true)],
      'survivor-01');
    assert.deepEqual(gate, {deathAt: 115, opens: 1115, disabledFrames: 2, enabledFrame: 3});
  });
  await t.test('an early enabled button or a gate other than one second is rejected', () => {
    assert.equal(lan.respawnGate([deadFrame(1, 152, false), deadFrame(2, 900, true)], 'survivor-01'), null);
    assert.equal(lan.respawnGate([deadFrame(1, 152, false, 615), deadFrame(2, 700, true, 615)], 'survivor-01'),
      null);
    assert.equal(lan.respawnGate([deadFrame(1, 1200, true)], 'survivor-01'), null, 'no disabled frame observed');
  });
  const notice = (frame, Camera, Smoothing) => ({frame, spectator: {TransferNotice: 'You now control Survivor 5.',
    Camera, Smoothing}});
  await t.test('a successor within a quarter span hands over smoothly', () => {
    assert.deepEqual(lan.handover([notice(1, -110, true), notice(2, -119, true), notice(3, null, false)], -110, -128),
      {held: -110, target: -128, expected: 'smooth', observed: 'smooth'});
  });
  await t.test('a distant successor cuts, and a near cut does not meet the rule', () => {
    assert.equal(lan.handover([notice(1, 300, false)], -128, 300).observed, 'cut');
    assert.equal(lan.handover([notice(1, 300, false)], -128, 300).expected, 'cut');
    const near = lan.handover([notice(1, -128, false)], -110, -128);
    assert.notEqual(near.observed, near.expected);
  });
  await t.test('the quarter span is 128 world px at the 2.5 world zoom', () => {
    assert.equal(lan.handover([notice(1, 0, false)], -128, 0).expected, 'smooth');
    assert.equal(lan.handover([notice(1, 0.5, false)], -128, 0.5).expected, 'cut');
    assert.equal(lan.handover([notice(1, 72, false)], -128, 72).expected, 'cut', '200 world px, beyond the quarter');
  });
});

const inspectionFile = path.join(__dirname, 'survivors-inspection.cjs');
const inspection = require('./survivors-inspection.cjs');
const gameRoot = path.resolve(__dirname, '../../game');
const sha256 = data => require('node:crypto').createHash('sha256').update(data).digest('hex');

// A prepared project copy holding the named authored files, as open() prepares it.
function preparedProject(t, files) {
  const root = scratch(t);
  for (const file of files) {
    fs.mkdirSync(path.dirname(path.join(root, 'project', file)), {recursive: true});
    fs.copyFileSync(path.join(gameRoot, file), path.join(root, 'project', file));
  }
  return {root, build: {sourceProject: {path: 'project'}}};
}

test('InspectionDriver_FixtureIdentity_UsesExportedHash', async t => {
  await t.test('the driver binds the content.cjs hash, and evidence.cjs still has none (run-1 F10)', () => {
    assert.equal(typeof require('../../tools/asset-pipeline/content.cjs').hash, 'function');
    assert.equal(require('../../tools/asset-pipeline/evidence.cjs').hash, undefined);
    const source = stripped(fs.readFileSync(inspectionFile, 'utf8'));
    assert.match(source, /const\s*\{\s*hash\s*\}\s*=\s*require\(''\)/);
    assert.doesNotMatch(source, /evidence\.hash\b/);
  });
  await t.test('H14 builds its recipe with the original and prepared stimulus hashes', async () => {
    const state = preparedProject(t, ['content/fixtures/crowds.json']);
    const file = path.join(state.root, 'project/content/fixtures/crowds.json');
    const original = fs.readFileSync(file);
    const recipe = await inspection.recipes.get('heldout.H14')(state);
    const authored = JSON.parse(original);
    authored.actors.find(row => row.id === 'corpse-000').equipment = {};
    assert.deepEqual(recipe.stimulus, {path: 'content/fixtures/crowds.json', original: sha256(original),
      prepared: sha256(Buffer.from(JSON.stringify(authored)))});
    assert.notEqual(recipe.stimulus.prepared, recipe.stimulus.original);
    assert.deepEqual(fs.readFileSync(file), original, 'building the recipe edits nothing');
    assert.equal(typeof recipe.cleanup, 'function');
  });
  await t.test('an edit stays in the prepared copy and restore writes the original bytes back', () => {
    const state = preparedProject(t, ['content/packs/bodies-c.json']);
    const file = path.join(state.root, 'project/content/packs/bodies-c.json');
    const original = fs.readFileSync(file);
    const removed = inspection.fixture(state, 'content/packs/bodies-c.json', () => null);
    assert.deepEqual(removed.identity, {path: 'content/packs/bodies-c.json', original: sha256(original),
      prepared: null});
    removed.edit();
    assert.equal(fs.existsSync(file), false);
    removed.restore();
    assert.deepEqual(fs.readFileSync(file), original);
    assert.throws(() => inspection.fixture(state, '../outside.json', () => null));
  });
});

test('H16Expectations_AuthoredLocomotion_MatchSteps', async t => {
  const definition = JSON.parse(fs.readFileSync(path.join(gameRoot, 'content/animation/locomotion-melee.json'), 'utf8'));
  const {steps} = await inspection.recipes.get('heldout.H16')({root: path.resolve(gameRoot, '../../..')});
  const posed = step => Object.fromEntries(step.checks.filter(check => /^metadata\/(clip|time)$/.test(check.property))
    .map(check => [check.property.slice('metadata/'.length), check.value]));
  // A press of Step shows the clip 0.05 s later; the press after the clip end shows the clip start again. AN-03
  // opens the jump clip at 0.4 s and Reset returns to it.
  const jump = definition.clips.jump.seconds;
  const plan = {'authored-walk': ['walk', 0], 'exact-second-frame': ['walk', 0.05], 'exact-third-frame': ['walk', 0.1],
    'start-jump': ['jump', 0.4], 'step-jump': ['jump', 0.45], 'jump-clip-end': ['jump', jump],
    'jump-loop-start': ['jump', 0], 'reset-authored-time': ['jump', 0.4]};

  await t.test('the H16 step identities and order are kept', () => {
    assert.deepEqual(steps.map(step => step.id), Object.keys(plan));
  });
  await t.test('every step expects the authored clip and its stepped time', () => {
    for (const [id, [clip, time]] of Object.entries(plan)) {
      assert.deepEqual(posed(steps.find(step => step.id === id)), {clip, time}, id);
    }
  });
  await t.test('the delivered clips fit the plan', () => {
    assert.deepEqual(definition.clips.walk, {seconds: 1, loop: true});
    assert.deepEqual(definition.clips.jump, {seconds: 0.8, loop: false});
  });
  await t.test('the clip end is reached by whole presses of Step, one checkpoint after the last', async () => {
    const end = steps.find(step => step.id === 'jump-clip-end');
    const clicks = [];
    await end.drive({click: async (node, options) => clicks.push([node, options.scroll])});
    assert.equal(clicks.length, Math.round((jump - 0.45) / 0.05));
    assert(clicks.every(([node, scroll]) => node === end.control && node.endsWith('/Slots/Step')
      && scroll === node.slice(0, -'/Slots/Step'.length)));
    assert(Math.abs(0.45 + clicks.length * 0.05 - jump) < 1e-9);
  });
});

// A Godot remote debugger stand-in: frames are a little-endian u32 length and an encoded [message, thread, payload].
function fakeDebugger(port) {
  const {encode} = require('../../tools/asset-pipeline/native-observer.cjs');
  const frame = value => {
    const body = encode(value), header = Buffer.alloc(4);
    header.writeUInt32LE(body.length);
    return Buffer.concat([header, body]);
  };
  const socket = require('node:net').connect(port, '127.0.0.1');
  let buffer = Buffer.alloc(0), requests = 0;
  socket.on('data', chunk => {
    buffer = Buffer.concat([buffer, chunk]);
    while (buffer.length >= 4 && buffer.length >= buffer.readUInt32LE() + 4) {
      buffer = buffer.subarray(buffer.readUInt32LE() + 4);
      requests++;
    }
  });
  return {socket, frame, get requests() { return requests; },
    tree: id => frame(['scene:scene_tree', 7, [0, 'root', 'Window', id, '', 0]])};
}

async function until(test, limit = 5000) {
  const end = Date.now() + limit;
  while (!test()) {
    assert(Date.now() < end, 'condition not reached');
    await new Promise(resolve => setTimeout(resolve, 5));
  }
}

// The run-1 inspection state when H16 failed: a failed step, the hub alive and a fixture possibly edited.
function failedInspection(t, session, files = ['content/animation/locomotion-melee.json']) {
  const state = {...preparedProject(t, files), relative: 'inspection-run', revision: 'test', invocation: 'test',
    budget: () => 1000, evidence: [], resets: [], session};
  return state;
}

function mockedSession(events, {checkpoint, release, restore} = {}) {
  return {usable: true, events,
    async release() { events.push('release'); await release?.(); },
    async checkpoint(item, step) {
      events.push('checkpoint ' + step.id);
      if (checkpoint) return checkpoint(item, step);
      throw new Error('RENDERED_NATIVE_SETTLE mocked');
    },
    async inspect() { throw new Error('RENDERED_NATIVE_DEADLINE mocked'); },
    async restore(item, steps, invocation, lifetime) {
      events.push('restore ' + item.id + ' ' + steps.map(step => step.id).join(',') + ' ' + lifetime);
      await restore?.();
      return {checkpoints: [], baseline: {path: 'baseline.json'}};
    }};
}

test('InspectionReset_AfterFailedStep_RestoresFixtureAndBaseline', async t => {
  const scenarios = require('../../tools/asset-pipeline/scenarios.cjs');

  await t.test('a late response to an abandoned native request is discarded, not a second answer (run-1 cause)',
    async () => {
      const controller = new AbortController();
      const observer = await scenarios.nativeObserver((ms = 40) => ms, controller.signal);
      const fake = fakeDebugger(Number(observer.endpoint.split(':').at(-1)));
      try {
        fake.socket.write(fake.frame(['set_pid', 7, [4242]]));
        // The short limit starts only when the stand-in is known. Before that no request would go out.
        await until(() => observer.pidPacket);
        // The settle deadline expires with the scene-tree request in flight, as it did after H16 step-held-jump.
        await assert.rejects(observer.snapshot(4242, [], Date.now() + 150), /RENDERED_NATIVE_DEADLINE/);
        const reset = observer.snapshot(4242, [], Date.now() + 5000);
        await until(() => fake.requests === 2);
        fake.socket.write(Buffer.concat([fake.tree(1), fake.tree(2)]));
        const observed = await reset;
        assert.equal(observed.tree.payload[3], 2, 'the reset request receives its own response');
      } finally {
        fake.socket.destroy();
        await observer.close();
      }
    });

  await t.test('reset after a failed step releases input, restores the fixture, then the baseline', async () => {
    const events = [];
    const state = failedInspection(t, mockedSession(events, {checkpoint: async (item, step) => {
      // The error step edits locomotion-melee.json in the prepared copy, then its selection fails.
      await step.drive.call(step, {click: async () => {}, tap: async () => {}, hold: async () => {},
        release: async () => {}});
    }}));
    const file = path.join(state.root, 'project/content/animation/locomotion-melee.json');
    const original = fs.readFileSync(file);
    const id = 'asset-pipeline.UIH.CHARACTER-PREVIEW.error';
    // The case's own cleanup fails once, as a locked file would, so only the reset can restore the bytes.
    const recipe = inspection.recipes.get('UIH.CHARACTER-PREVIEW.error');
    let failures = 1;
    inspection.recipes.set('UIH.CHARACTER-PREVIEW.error', async current => {
      const built = await recipe(current);
      return {...built, cleanup() {
        if (failures-- > 0) throw new Error('EBUSY mocked fixture restore');
        return built.cleanup();
      }};
    });
    t.after(() => inspection.recipes.set('UIH.CHARACTER-PREVIEW.error', recipe));
    await assert.rejects(inspection.cases[id](state), /EBUSY mocked/);
    assert.notDeepEqual(fs.readFileSync(file), original, 'the failed case left its fixture edit');
    await inspection.reset(state);
    assert.deepEqual(fs.readFileSync(file), original);
    assert.deepEqual(events, ['checkpoint failed-character', 'release',
      'restore ' + id + ' reset-2 2']);
    assert.equal(state.currentItem, null);
    const record = JSON.parse(fs.readFileSync(path.join(state.root, state.resets[0].path), 'utf8'));
    assert.deepEqual([record.id, record.completed, record.failures], [id, ['RELEASE', 'FIXTURE', 'BASELINE'], []]);
  });

  await t.test('a failed release still restores the fixture and names the failing stage', async () => {
    const events = [];
    const state = failedInspection(t, mockedSession(events, {release: async () => {
      throw new Error('RENDERED_PROCESS_LOST inspection-hub');
    }}));
    const variant = inspection.fixture(state, 'content/animation/locomotion-melee.json', () => Buffer.from('{}'));
    variant.edit();
    Object.assign(state, {currentItem: {id: 'asset-pipeline.heldout.H16'}, cleanup: variant.restore});
    await assert.rejects(inspection.reset(state),
      /^Error: INSPECTION_RESET_RELEASE asset-pipeline\.heldout\.H16: RENDERED_PROCESS_LOST inspection-hub$/);
    assert.equal(fs.readFileSync(path.join(state.root, 'project', variant.identity.path), 'utf8')[0], '{');
    assert.notEqual(fs.readFileSync(path.join(state.root, 'project', variant.identity.path), 'utf8'), '{}');
    assert.deepEqual(events, ['release'], 'an unusable hub gets no baseline restore');
  });

  await t.test('a baseline restore failure names its stage and native cause', async () => {
    const state = failedInspection(t, mockedSession([], {restore: async () => {
      throw new Error('RENDERED_NATIVE_SETTLE baseline');
    }}));
    state.currentItem = {id: 'asset-pipeline.heldout.H17'};
    await assert.rejects(inspection.reset(state),
      /INSPECTION_RESET_BASELINE asset-pipeline\.heldout\.H17: RENDERED_NATIVE_SETTLE baseline/);
  });
});

test('UiCollections_ControllerCheck_ReadsLibrarySurface', async t => {
  const root = path.resolve(gameRoot, '../../..');
  const kit = sourceFile('ResourceView.cs');
  const library = sourceFile('ResourceLibrary.cs');

  await t.test('InventoryLayouts is named only in the library surface metadata (run 2a R2a-11)', () => {
    assert.match(library, /Surface\.SetMeta\(name: "ui_library"[\s\S]{0,400}controller = _inventory is not null/);
    assert.match(kit, /controller = UiHandles\(id: _id\) \? "Source-bound UI presenter"/);
  });
  await t.test('collection steps read the controller from the library surface, the state from the view', async () => {
    for (const scope of ['empty', 'loading', 'error', 'populated', 'partial', 'overflow', 'long-text']) {
      const {steps} = await inspection.recipes.get('UIH.UI-COLLECTIONS.' + scope)({root});
      for (const step of steps.slice(0, 2)) {
        const controller = step.checks.filter(check => check.key === 'controller');
        assert.equal(controller.length, 1, scope + ' ' + step.id);
        assert.match(controller[0].node, /\/ResourcePreview\/Art\/LibraryScroll\/Surface$/);
        assert.equal(controller[0].property, 'metadata/ui_library');
        assert.equal(controller[0].value, 'InventoryLayouts');
        assert(step.checks.some(check => check.key === 'state' && check.property === 'metadata/resource_view'),
          scope + ' ' + step.id);
      }
    }
  });
});

test('WindowSlot_RenderedPeers_TileWithoutOverlap', async t => {
  const caption = 120, frame = 24;
  const outer = slot => {
    const [x, y] = network.windowPosition(slot).split(',').map(Number);
    return {left: x - frame, top: y - caption, right: x + 1280 + frame, bottom: y + 720 + frame};
  };

  await t.test('the four slots keep each scaled window frame apart and inside a 2700x1780 desktop', () => {
    const rects = network.WINDOW_SLOTS.map((_, slot) => outer(slot));
    assert.equal(rects.length, 4);
    for (const rect of rects) {
      assert(rect.left >= 0 && rect.top >= 0 && rect.right <= 2700 && rect.bottom <= 1780, JSON.stringify(rect));
    }
    for (let a = 0; a < rects.length; a++) for (let b = a + 1; b < rects.length; b++) {
      const overlap = rects[a].left < rects[b].right && rects[b].left < rects[a].right
        && rects[a].top < rects[b].bottom && rects[b].top < rects[a].bottom;
      assert(!overlap, 'slots ' + a + ' and ' + b + ' overlap');
    }
  });
  await t.test('a launch takes the lowest free slot and a fifth peer must name the slot it covers (R2b-6)', () => {
    assert.equal(network.windowSlot(new Set()), 0);
    assert.equal(network.windowSlot(new Set([0, 1])), 2);
    assert.equal(network.windowSlot(new Set([1, 3])), 0);
    assert.equal(network.windowSlot(new Set([0, 1]), 4, 3), 2, 'a free slot wins over a named cover');
    assert.throws(() => network.windowSlot(new Set([0, 1, 2, 3])), {message: 'WINDOW_SLOT_EXHAUSTED occupied=0,1,2,3'});
    assert.equal(network.windowSlot(new Set([0, 1, 2, 3]), 4, 2), 2);
    for (const cover of [4, -1, 1.5, '1']) {
      assert.throws(() => network.windowSlot(new Set([0, 1, 2, 3]), 4, cover), {message: 'WINDOW_SLOT_COVER ' + cover});
    }
    assert.throws(() => network.windowPosition(4), /WINDOW_SLOT 4/);
  });
  await t.test('a covered slot is never covered twice and releases free it again', () => {
    const claims = [0, 1, 2, 3].map(() => network.claimWindowSlot());
    const extra = [];
    try {
      assert.deepEqual(claims.map(claim => claim.slot), [0, 1, 2, 3]);
      assert.throws(() => network.claimWindowSlot(), {message: /^WINDOW_SLOT_EXHAUSTED /});
      extra.push(network.claimWindowSlot(0));
      assert.equal(extra[0].slot, 0);
      assert.throws(() => network.claimWindowSlot(0), {message: 'WINDOW_SLOT_COVERED_TWICE 0'});
      extra.push(network.claimWindowSlot(1));
      assert.equal(extra[1].slot, 1);
      extra[0].release();
      extra.push(network.claimWindowSlot(0));
      assert.equal(extra[2].slot, 0, 'a retired challenger frees the slot it covered');
      claims[2].release();
      const replacement = network.claimWindowSlot(0);
      extra.push(replacement);
      assert.equal(replacement.slot, 2, 'a freed slot is taken before any cover');
    } finally {
      for (const claim of [...claims, ...extra]) claim.release();
    }
  });
  await t.test('a released claim frees its slot for the next launch', () => {
    const first = network.claimWindowSlot(), second = network.claimWindowSlot();
    try {
      assert.notEqual(first.slot, second.slot);
      first.release();
      const third = network.claimWindowSlot();
      assert.equal(third.slot, first.slot);
      third.release();
    } finally {
      first.release();
      second.release();
    }
  });
  await t.test('a desktop too small for a used slot fails by name before input (RR3-03)', () => {
    assert.deepEqual(network.WINDOW_DESKTOP, [2700, 1780]);
    for (const slot of [0, 1, 2, 3]) assert.deepEqual(network.slotBounds(slot), outer(slot));
    network.requireSlotsFit([0, 0, 3840, 2160], [0, 1, 2, 3]);
    network.requireSlotsFit([0, 0, ...network.WINDOW_DESKTOP], [0, 1, 2, 3]);
    network.requireSlotsFit([0, 0, 1920, 1080], [0, 0]);
    network.requireSlotsFit([-1920, 0, 4620, 1780], [0, 1, 2, 3]);
    assert.throws(() => network.requireSlotsFit([0, 0, 2560, 1440], [0, 1]), error => error.message
      === 'WINDOW_SLOT_DESKTOP required=2700x1780 actual=2560x1440 origin=0,0 slot=1 needs=1352,0,2680,864');
    assert.throws(() => network.requireSlotsFit([0, 0, 1920, 1080], [0, 2]),
      {message: /^WINDOW_SLOT_DESKTOP required=2700x1780 actual=1920x1080 origin=0,0 slot=2 needs=8,880,1336,1744$/});
    assert.throws(() => network.requireSlotsFit([0, 60, 3840, 2160], [0]),
      {message: /^WINDOW_SLOT_DESKTOP .* slot=0 /});
    for (const desktop of [undefined, [0, 0, 0, 0], [0, 0, 3840], [0, 0, '3840', 2160]]) {
      assert.throws(() => network.requireSlotsFit(desktop, []), {message: /^WINDOW_SLOT_DESKTOP_UNREAD /});
    }
  });
  await t.test('the driver reports its physical desktop and the harness checks every peer slot against it', () => {
    const tools = path.resolve(__dirname, '../../tools/lan-checks');
    const script = fs.readFileSync(path.join(tools, 'windows-input.ps1'), 'utf8');
    assert.match(script, /public static extern int GetSystemMetrics\(int index\);/);
    assert.match(script, /\$desktop=@\(76,77,78,79 \| ForEach-Object \{ \[LanDesktop\]::GetSystemMetrics\(\$_\) \}\)/);
    assert.match(script, /\[LanDesktop\]::PhysicalCoordinates\(\)\r?\n\$allowed = @\{\}/);
    assert.match(script, /@\{ready=\$true;[^}]*desktop=\$desktop;/);
    const rendered = fs.readFileSync(path.join(tools, 'rendered.cjs'), 'utf8');
    assert.match(rendered, /requireSlotsFit\(row\.desktop,peers\.map\(peer=>peer\.windowSlot\)/);
    const launch = fs.readFileSync(path.join(tools, 'network.cjs'), 'utf8');
    assert.match(launch, /const peer=\{[^}]*windowSlot:window\?\.slot\?\?null,/);
  });
});

test('LanScenarios_RepairRound4_KeepDrivenPeersUncoveredAndFocused', async t => {
  const tools = path.resolve(__dirname, '../../tools/lan-checks');
  const scenarios = fs.readFileSync(path.join(tools, 'scenarios.cjs'), 'utf8');
  const branch = id => scenarios.slice(scenarios.indexOf("item.id==='" + id + "'"),
    scenarios.indexOf('\n  }\n', scenarios.indexOf("item.id==='" + id + "'")));

  await t.test('admission challengers cover undriven participants and quit before later cases (R2b-6)', () => {
    const admission = branch('rendered.admission');
    const covers = [...admission.matchAll(/await extra\(state,'([\w-]+)',[^;]*,null,'(\w+)'\);?/g)]
      .map(match => match[1] + '>' + match[2]);
    assert.deepEqual(covers, ['capacity-challenger>host', 'race-challenger>guest1', 'duplicate-identity>guest2']);
    assert.match(admission, /for\(const value of \[duplicate,sixth,fifth\]\)await retire\(value\);\s*return \{peers,/);
    assert.match(scenarios, /index===4\?'browser-host2':null\);/, 'the fourth discovery host covers an undriven host');
    assert.match(scenarios, /\[\.\.\.new Set\(\[\.\.\.\[\.\.\.state\.extra\]\.reverse\(\),\.\.\.state\.peers\]\)\]/,
      'cleanup quits the latest additional peers first');
  });
  await t.test('the moving host keeps the foreground while each guest joins by window message (R2b-3)', () => {
    const moving = branch('rendered.moving-join');
    const order = ["click(state.input,peer,'Browser/Address')", 'await focus(state.input,state.host)',
      'await synthetic(state,state.host,68,true)', "'focused host holds movement'",
      "r.nativeKey(state.outer,state.input,peer,13,true,'window-message')", "'moving admission'",
      "'EXISTING_ACTOR_STALLED '"];
    const at = order.map(text => moving.indexOf(text));
    assert(at.every(index => index >= 0), JSON.stringify(at));
    assert.deepEqual([...at].sort((a, b) => a - b), at);
    assert(!moving.includes("click(state.input,peer,'Browser/JoinAddress')"), 'a join click would take the foreground');
    assert.match(moving, /joinDelivery:\{method:'window-message',physicalInputCredit:false,joins\}/);
  });
  await t.test('walkers walk in turns by focused physical input while the others observe (R2b-4, D-49)', () => {
    const walk = scenarios.slice(scenarios.indexOf('async function walkers('), scenarios.indexOf('async function timed('));
    const order = ['for(const walker of state.peers)', 'await focus(state.input,walker)',
      'await r.look(state.input,walker,68)', 'r.nativeKey(state.outer,state.input,walker,68,true)', "'focused walker holds movement '",
      "'one second walk '", 'r.nativeKey(state.outer,state.input,walker,68,false)', "'WALK_TURN_SPEED '",
      "'WALK_TURN_OTHER_MOVED '", "'host accepted the stop of '", "'every peer sees '"];
    const at = order.map(text => walk.indexOf(text));
    assert(at.every(index => index >= 0), JSON.stringify(at));
    assert.deepEqual([...at].sort((a, b) => a - b), at);
    assert(!/window-message|synthetic\(/.test(walk), 'turns use physical input on the focused walker only');
    assert.match(walk, /walking:'turns',physicalInputCredit:true\}\],\s*simultaneousPhysicalInputCredit:false/);
    assert.match(walk, /catch\(error\)\{if\(held\)try\{await state\.input\.send\(walker,\{action:'key',method:'physical-SendInput',key:68,pressed:false\}\);\}catch\{\}throw error;\}/);
  });
  await t.test('a timing row records when the observer received each revision (R2b-5)', () => {
    const lan = require('../../tools/lan-checks/rendered.cjs');
    const peer = fakePeer(scratch(t), 'guest1', 4200);
    for (const [revision, now] of [[92, 10777], [92, 10793], [125, 10827], [125, 10844], [139, 11060], [140, 11078]]) {
      peer.frame += 1;
      fs.appendFileSync(path.join(peer.directory, 'draws.ndjson'), JSON.stringify({drawFrame: peer.frame,
        snapshot: {Revision: revision}, input: {nowMilliseconds: now}}) + '\n');
    }
    assert.deepEqual(lan.arrival(peer, 2, 5), [[2, 10793, 92], [3, 10827, 125], [5, 11060, 139]]);
    assert.deepEqual(lan.arrival(peer, 7, 9), []);
    const source = fs.readFileSync(path.join(tools, 'rendered.cjs'), 'utf8');
    assert.match(source, /observerArrival:arrival\(observer,baselines\.get\(observer\.role\)\.drawFrame,picture\.state\.drawFrame\)/);
    assert.match(source, /try\{e\.timing\(sample\);\}catch\(error\)\{error\.message\+=[^}]*observerArrival\);throw error;\}/);
  });
});

test('TerminalValidate_GuestLifecycleLoss_AcceptsTheLostGuestOfEitherForm', () => {
  const terminal = require('../../tools/lan-checks/terminal.cjs');
  const record = (role, caseId = 'rendered.guest-lifecycle') => ({nonce: 'n', pid: 7, role, streamsClosed: true,
    exit: {code: null, signal: 'SIGTERM', observedAt: '20'}, intentionalKill: true, cleanupKill: false,
    expectedLoss: {caseId, reason: 'Deliberate guest loss before replacement', declaredBefore: '10', pid: 7, nonce: 'n'}});
  for (const role of ['guest1', 'guest2']) assert.equal(terminal.validate(record(role), true).role, role);
  for (const role of ['host', 'guest3']) assert.throws(() => terminal.validate(record(role), true), /TERMINAL_EXPECTED_LOSS/);
  assert.equal(terminal.validate(record('host', 'rendered.host-loss'), true).role, 'host');
  assert.throws(() => terminal.validate(record('guest1', 'rendered.host-loss'), true), /TERMINAL_EXPECTED_LOSS/);
});

test('GameplayFocusSink_HiddenStart_ConsumesFirstShowWindowBeforeShow', () => {
  const script = fs.readFileSync(path.resolve(__dirname, '../../tools/gameplay-checks/windows-input.ps1'), 'utf8');
  const cycle = script.slice(script.indexOf("'focus-cycle'"));
  const hide = cycle.indexOf('[void][FoundationDesktop]::ShowWindow($sink.Handle, 0)');
  assert(cycle.indexOf('[void]$sink.Handle') >= 0 && cycle.indexOf('[void]$sink.Handle') < hide, 'handle before hide');
  assert(hide > 0 && hide < cycle.indexOf('$sink.Show()'), 'the first ShowWindow call hides before the sink is shown');
  assert.match(script, /public static extern bool ShowWindow\(IntPtr window, int command\);/);
  assert.match(cycle, /SINK_POINT_NOT_OWNED sink=\$\(\$sink\.Handle\) visible=\$\(\[FoundationDesktop\]::IsWindowVisible/);
});

test('SoloInventory_AmmunitionDrag_ClosesPouchAndWaitsForPreview', () => {
  const source = fs.readFileSync(soloFile, 'utf8');
  const step = source.slice(source.indexOf("named('CloseBag_' + pouch.Id)"), source.indexOf("'inventory-rotated'"));
  assert(step.length > 0 && step.indexOf("'physically closed pouch window'") < step.indexOf('run.drag('),
    'the pouch window closes before the ammunition press');
  assert.match(step, /return !!shown && \(wide \? shown\.width > shown\.height : shown\.height > shown\.width\);/);
  assert.match(step, /await run\.explainPress\(peer, mark, run\.drag\(/);
  const scenarios = path.resolve(__dirname);
  const tools = path.resolve(__dirname, '../../tools');
  const files = [scenarios, ...['game-tests', 'lan-checks', 'gameplay-checks'].map(name => path.join(tools, name))]
    .flatMap(directory => fs.readdirSync(directory).filter(name => name.endsWith('.cjs') && !name.endsWith('.test.cjs'))
      .map(name => path.join(directory, name)));
  const unsafe = /(\b\w+\([^()]*\))\?\.\w+ *(?:>=?|<=?|===|!==|[-+*\/]) *\1\.\w/;
  assert.deepEqual(files.filter(file => unsafe.test(fs.readFileSync(file, 'utf8'))).map(file => path.basename(file)), [],
    'a guarded left operand must not leave the same lookup unguarded on the right');
});

test('RevealPage_PageOfViewHeight_ConvergesWithoutOscillation', async t => {
  const {revealPage, visibleSpan} = require('../../tools/asset-pipeline/scenarios.cjs');
  const view = {origin: [949, 294], height: 290};
  const at = (center, height = 48) => ({origin: [949, view.origin[1] + center - height / 2], height});
  const decide = (center, height) => revealPage(at(center, height), view, visibleSpan(at(center, height), [view]));

  await t.test('the Run 2a R2a-9 centre 287 is revealed instead of paged down to -3', () => {
    assert.equal(decide(287), 0);
    assert.equal(decide(-3), 0);
    assert.equal(decide(1157), 1);
    assert.equal(decide(-200), -1);
  });
  await t.test('a page of the view height reaches every target from either side', () => {
    for (const height of [12, 32, 48, 80]) for (let start = -3000; start <= 3000; start++) {
      let center = start, pages = 0;
      for (let page = decide(center, height); page !== 0; page = decide(center, height)) {
        center -= page * view.height;
        pages++;
        assert(pages <= 12, 'height ' + height + ' start ' + start + ' did not converge');
      }
    }
  });
  await t.test('a bar beside a wide library view is paged right into view, then its bottom band down', () => {
    const {revealColumn, visibleColumns, edgeBand} = require('../../tools/asset-pipeline/scenarios.cjs');
    // Diagnostic run 905d4778: UI-COLLECTIONS.overflow clicked the inventory bar about 1440 px right of the client.
    const library = {origin: [839, 302], width: 405, height: 270};
    const bar = scrolled => ({origin: [839 + 1156 - scrolled, 382], width: 12, height: 600});
    const decide = scrolled => revealColumn(bar(scrolled), library, visibleColumns(bar(scrolled), [library]));
    let scrolled = 0, pages = 0;
    for (let page = decide(scrolled); page !== 0; page = decide(scrolled)) {
      scrolled = Math.min(1280 - 405, scrolled + page * 405);
      assert(++pages <= 4);
    }
    assert.deepEqual([scrolled, pages], [810, 2]);
    const columns = visibleColumns(bar(scrolled), [library]);
    assert(columns.right - columns.left >= 6 && columns.left >= library.origin[0]);
    assert.equal(decide(0), 1);
    assert.equal(revealColumn({origin: [600, 0], width: 12}, library, {left: 600, right: 600}), -1);
    assert.deepEqual(edgeBand(bar(0), 1), {...bar(0), origin: [bar(0).origin[0], 382 + 600 - 32], height: 32});
    assert.deepEqual(edgeBand(bar(0), -1), {...bar(0), height: 32});
    assert.deepEqual(edgeBand(bar(0), 0), bar(0));
    assert.deepEqual(edgeBand(at(10, 24), 1), at(10, 24));
  });
  await t.test('a click point stays inside the visible part of a partly clipped control', () => {
    const span = visibleSpan(at(287), [view]);
    assert.deepEqual(span, {top: 557, bottom: 584});
    const y = Math.floor((span.top + span.bottom) / 2);
    assert(y >= view.origin[1] && y < view.origin[1] + view.height);
  });
});

test('Choose_MissedMenuTaps_WalksTheMenuOnceMore', async t => {
  const {steps} = await inspection.recipes.get('heldout.H17')({root: path.resolve(gameRoot, '../../..')});
  const restoreStep = steps.find(step => step.id === 'restore-silent-corpse');
  const items = ['persistent corpse', 'current death', 'loot pile'];
  const run = async outcomes => {
    const actions = [];
    let reads = 0;
    const owner = {async inspect(checks) {
      if (checks[0].property === 'selected') return {values: [{value: outcomes[reads++]}]};
      return {values: checks.map((_, index) => ({value: items[index] ?? null}))};
    }};
    const driver = {click: async node => actions.push('click ' + node.split('/').pop()),
      tap: async key => actions.push(key)};
    await restoreStep.drive.call({...restoreStep, owner}, driver);
    return {actions, reads};
  };

  await t.test('a menu that chose the target row is walked once', async () => {
    assert.deepEqual(await run([0]), {actions: ['click State', 40, 13], reads: 1});
  });
  await t.test('a menu that missed taps is walked once more and no further', async () => {
    assert.deepEqual(await run([1, 0]), {actions: ['click State', 40, 13, 'click State', 40, 13], reads: 2});
  });
  await t.test('a menu that misses on both walks fails with the observed selection (RR3-01)', async () => {
    // A third walk would read the 0 and pass, so the rejection also proves that the retry stops after two walks.
    await assert.rejects(run([2, 2, 0]), error => error.message === 'INSPECTION_MENU_SELECTION '
      + restoreStep.control + ' expected=0 persistent corpse selected=2');
    await assert.rejects(run([1, null]), error => /^INSPECTION_MENU_SELECTION .* selected=null$/.test(error.message));
  });
  await t.test('the H14 broken preview falls back to the fist strike with empty hands (RR3-01)', async inner => {
    // The rig page has no item condition: a broken bow is a bow that left the hands.
    assert.doesNotMatch(sourceFile('RigPanel.cs'), /Condition/);
    const h14 = await inspection.recipes.get('heldout.H14')(preparedProject(inner, ['content/fixtures/crowds.json']));
    const page = '/root/Inspection/Shell/Workspace/Preview/Surface/Current/Character';
    const meta = (key, value) => ({node: page, property: 'metadata/' + key, value, match: 'equal'});
    const broken = h14.steps.find(step => step.id === 'broken-equipped-preview');
    assert(broken.control.endsWith('/Slots/Animation/Select'));
    assert.deepEqual(broken.checks, [meta('clip', 'strike_right_punch_a'), meta('time', 0), meta('layers', '')]);
    const before = h14.steps[h14.steps.indexOf(broken) - 1];
    assert.deepEqual(before.checks[0], meta('layers', ''), 'both hands are empty before the fallback strike');
    const guard = h14.steps.find(step => step.id === 'intrinsic-guard');
    assert.deepEqual(guard.checks.filter(check => check.key === 'loot').map(check => check.value), [false]);
    assert(guard.checks.some(check => check.node === page && check.match === 'absent'));
  });
  await t.test('the silent restore keeps the one explicit death in eventCount (run 905d4778)', () => {
    const counts = name => steps.find(step => step.id === name).checks
      .filter(check => check.key === 'eventCount').map(check => check.value);
    assert.deepEqual(['persistent-corpse', 'explicit-death', 'restore-silent-corpse', 'step-restored-corpse']
      .map(counts), [[0], [1], [1], [1]]);
  });
});

test('ColumnLayout_ControlColumnAt1280x720_InsideSurfaceAndClearOfArt', async t => {
  const kit = sourceFile('ResourceView.cs');
  const library = sourceFile('ResourceLibrary.cs');
  const scenes = sourceFile('ResourceScenes.cs');
  const constant = (name, source = kit) => Number(new RegExp('private const float ' + name + ' = (\\d+);')
    .exec(source)?.[1]);
  const gutter = constant('Gutter'), column = constant('ColumnWidth');
  const names = ['Identity', 'State', 'Time', 'Play', 'Step'];
  // The 1280x720 preview surface measured by the diagnostic runs 65c84b6a and b8b51394 (cause E).
  const surface = {x: 559, y: 294, width: 697, height: 290};
  const stack = (left, heights) => {
    let y = surface.y + gutter;
    return Object.fromEntries(names.map((name, index) => {
      const rect = {x: left, y, width: column, height: heights[index]};
      y += heights[index] + 4;
      return [name, rect];
    }));
  };
  const heights = [69, 48, 32, 31, 31];
  const art = surface.x + gutter + column + gutter;
  const libraryRect = {x: art, y: surface.y + gutter, width: surface.x + surface.width - art,
    height: surface.height - gutter};

  await t.test('the column of the source constants fits the surface left of the art and library', () => {
    assert.equal(gutter, 8);
    assert.equal(column, 264);
    assert.match(kit, /Name = "Controls",\s+Position = new Vector2\(x: Gutter, y: Gutter\),/);
    assert.match(kit, /_library\.BuildUi\(art: Art, artLeft: ArtLeft, gutter: Gutter\)/);
    assert.match(library, /art\.Position = new Vector2\(x: artLeft, y: gutter\);/);
    assert.deepEqual(inspection.columnFaults({surface, controls: stack(surface.x + gutter, heights), art,
      libraryRect}), []);
    const tallest = [surface.height - 2 * gutter - 4 * 4 - 48 - 32 - 31 - 31, 48, 32, 31, 31];
    assert.deepEqual(inspection.columnFaults({surface, controls: stack(surface.x + gutter, tallest), art}), []);
  });
  await t.test('the clipped cause E layout and an overlapping library are rejected', () => {
    const old = stack(surface.x + 8, heights);
    for (const rect of Object.values(old)) rect.y += 300 - gutter;
    const faults = inspection.columnFaults({surface, controls: old, art: surface.x + 280,
      libraryRect: {x: surface.x + 8, y: surface.y + 8, width: 700, height: 280}});
    for (const name of names) assert(faults.includes(name + ' outside surface'), name);
    assert(faults.includes('library outside surface'));
    const crowded = inspection.columnFaults({surface, controls: stack(surface.x + gutter, heights),
      art: surface.x + 200, libraryRect: {x: surface.x + 200, y: surface.y + 8, width: 400, height: 200}});
    assert(crowded.includes('State reaches the art at x=' + (surface.x + 200)));
    assert(crowded.includes('State overlaps the library'));
  });
  await t.test('the rendered check reads the surface, the five controls, the library and the art', async () => {
    // The live inspector has no global_position (diagnostic run 2633a81c), so every origin is summed from /root.
    const short = node => node.replace(/^.*\/Surface\/Current\/ResourcePreview/, 'R')
      .replace(/^.*\/Preview\/Surface/, 'S');
    const column = stack(gutter, heights);
    const scene = top => ({
      'S position': [surface.x - 40, surface.y - 60], '/root/Inspection position': [40, 60],
      'S size': [surface.width, surface.height], 'R/Controls position': [gutter, top],
      'R/Art position': [art - surface.x, gutter], 'R/Art/LibraryScroll size': [libraryRect.width, libraryRect.height],
      ...Object.fromEntries(names.flatMap(name => [['R/Controls/' + name + ' position',
        [0, column[name].y - surface.y - gutter]], ['R/Controls/' + name + ' size',
        [column[name].width, column[name].height]]])),
    });
    const read = [];
    const owner = top => ({async inspect(checks) {
      read.push(checks.map(check => short(check.node) + ' ' + check.property));
      return {values: read.at(-1).map(key => ({value: {type: 5,
        values: scene(top)[key] ?? (key.endsWith(' position') ? [0, 0] : null)}}))};
    }});
    await inspection.requireColumn(owner(gutter), {library: true});
    assert.deepEqual(read[0].slice(0, names.length + 2), ['S size', ...names.map(name => 'R/Controls/' + name
      + ' size'), 'R/Art/LibraryScroll size']);
    const positions = read[0].slice(names.length + 2);
    assert(positions.every(key => key.endsWith(' position')));
    assert.equal(positions.length, new Set(positions).size);
    for (const key of ['/root/Inspection', '/root/Inspection/Shell', 'S', 'S/Current', 'R', 'R/Controls',
      ...names.map(name => 'R/Controls/' + name), 'R/Art', 'R/Art/LibraryScroll']) {
      assert(positions.includes(key + ' position'), key);
    }
    await assert.rejects(inspection.requireColumn(owner(300), {library: true}),
      error => /^INSPECTION_COLUMN_LAYOUT Identity outside surface/.test(error.message));
    await assert.rejects(inspection.requireColumn({inspect: async checks => ({values: checks.map(() =>
      ({value: null}))})}), error => /^INSPECTION_COLUMN_GEOMETRY \/root\/Inspection position$/
      .test(error.message));
  });
  await t.test('the H17 corpse view is measured from where the corpse draws, not from Art (RR3-02)', async () => {
    const inset = constant('BodyInset', scenes), companion = constant('CompanionOffset', scenes);
    assert.equal(inspection.bodyInset, inset);
    assert.equal(companion, 120);
    assert.match(scenes, /_art\.Position = new Vector2\(x: _artLeft \+ CompanionOffset \+ BodyInset, y: 150\);/);
    const artLeft = gutter + column + gutter;
    const column0 = stack(gutter, heights);
    const items = ['persistent corpse', 'current death', 'loot pile'];
    // Art sits at artX inside the resource view; the corpse is the Art/Corpse child at its origin.
    const owner = artX => ({async inspect(checks) {
      if (checks[0].property === 'selected') return {values: [{value: 1}]};
      if (checks[0].property.startsWith('popup/')) return {values: checks.map((_, index) => ({value: items[index]}))};
      const key = check => check.node.replace(/^.*\/Surface\/Current\/ResourcePreview/, 'R')
        .replace(/^.*\/Preview\/Surface$/, 'S') + ' ' + check.property;
      const scene = {'S position': [surface.x, surface.y], 'S size': [surface.width, surface.height],
        'R/Controls position': [gutter, gutter], 'R/Art position': [artX, 150],
        ...Object.fromEntries(names.flatMap(name => [['R/Controls/' + name + ' position',
          [0, column0[name].y - surface.y - gutter]], ['R/Controls/' + name + ' size',
          [column0[name].width, column0[name].height]]]))};
      return {values: checks.map(check => ({value: {type: 5,
        values: scene[key(check)] ?? (check.property === 'position' ? [0, 0] : null)}}))};
    }});
    const {steps} = await inspection.recipes.get('heldout.H17')({root: path.resolve(gameRoot, '../../..')});
    const death = steps.find(step => step.id === 'explicit-death');
    const driver = {click: async () => {}, tap: async () => {}};
    const drive = artX => death.drive.call({...death, owner: owner(artX)}, driver);
    await drive(artLeft + companion + inset);
    // The regressed placement before 8f0b9d1: Art at ArtLeft, so the corpse draws from 256 over a column ending at 272.
    await assert.rejects(drive(artLeft), error => error.message.startsWith('INSPECTION_COLUMN_LAYOUT ')
      && error.message.includes('Identity reaches the art at x=' + (surface.x + artLeft - inset)));
    // Measured from the Art origin alone, as before RR3-02, the regressed placement passed.
    await inspection.requireColumn(owner(artLeft));
  });
});

test('InspectionDriver_Budget_SumsSelectedCaseAllowances', async t => {
  const {groupLimit, limitMarginMs, maximumBudgetMs} = require('../../tools/game-tests/scenario-group.cjs');
  const ids = require('../../tools/asset-pipeline/handoff.json')['6'].map(id => 'asset-pipeline.' + id);
  await t.test('every handoff case has an allowance and the whole group fits under the cap', () => {
    assert.equal(ids.length, 18);
    const whole = inspection.budgetMs(ids);
    assert.equal(whole, 2_660_000);
    // The slowest measured full-step runs of the 18 cases total about 1632 s (repair round 3d).
    assert(whole >= 1.4 * 1_632_000);
    assert(whole <= maximumBudgetMs);
    assert.equal(groupLimit(inspection, ids), whole + limitMarginMs);
  });
  await t.test('a focused selection keeps a tight budget', () => {
    assert.equal(inspection.budgetMs(['asset-pipeline.heldout.H18']), 60_000 + 470_000 + 10_000);
    assert.equal(inspection.budgetMs(['asset-pipeline.UIH.UI-COLLECTIONS.empty',
      'asset-pipeline.UIH.CHARACTER-PREVIEW.error']), 60_000 + 85_000 + 80_000 + 2 * 10_000);
  });
  await t.test('an unknown or empty selection is rejected', () => {
    assert.throws(() => inspection.budgetMs(['asset-pipeline.heldout.H99']), /INSPECTION_BUDGET_CASE/);
    assert.throws(() => inspection.budgetMs(['survivors.solo.world']), /INSPECTION_BUDGET_CASE/);
    assert.throws(() => inspection.budgetMs([]), /INSPECTION_BUDGET_SELECTION/);
  });
  await t.test('the driver times its session from the selected cases', () => {
    const source = stripped(fs.readFileSync(inspectionFile, 'utf8'));
    assert.match(source, /async function open\(context\)/);
    assert.match(source, /processes\.timeBudget\(budgetMs\(context\.selectedCases\), controller\.signal\)/);
    assert.doesNotMatch(source, /17 \* 60_000/);
  });
});

// 07-31 Run 1 F11 to F13: a site's Health is public camp state (UA-13 bars), so it is excused from the scan.
test('Privacy_PublicSiteHealth_OnlyMemberExcused', () => {
  const row = world => ({survivors: {World: world}});
  const scan = world => /"(?:Stamp|Quantity|ItemId|RootTime|Quick|Health|Stamina)"/
    .test(JSON.stringify(native.publicWorld(row(world))));
  assert.equal(scan({Actors: [{Id: 'a'}], Sites: [{Id: 'right.wall.1', Health: 250, Maximum: 250}]}), false);
  assert.equal(scan({Actors: [{Id: 'a'}], Sites: [{Id: 'right.wall.1', Health: null}]}), false);
  assert.equal(scan({Actors: [{Id: 'a', Health: 100}], Sites: []}), true, 'actor health stays private');
  assert.equal(scan({Actors: [{Id: 'a', Stamina: 50}], Sites: []}), true, 'actor stamina stays private');
  assert.equal(scan({Actors: [{Id: 'a', Fatigue: 50}], Sites: []}), false, 'actor fatigue is public');
  assert.equal(scan({Actors: [], Sites: [{Id: 'right.wall.1', Health: 250, Stamp: 3}]}), true,
    'another private member inside a site is still found');
  assert.equal(scan({Actors: [], Loot: [{Health: 1}]}), true, 'a world without Sites is scanned whole');
});

// The health of a known portal is public in the same way: every peer sees its bar.
test('Privacy_PublicPortalHealth_OnlyMemberExcused', () => {
  const row = world => ({survivors: {World: world}});
  const scan = world => /"(?:Stamp|Quantity|ItemId|RootTime|Quick|Health|Stamina)"/
    .test(JSON.stringify(native.publicWorld(row(world))));
  assert.equal(scan({Actors: [{Id: 'a'}], Sites: [], Portals: [{Id: 'left.portal.1', Health: 2500, Maximum: 2500}]}),
    false);
  assert.equal(scan({Actors: [{Id: 'a', Health: 100}], Sites: [], Portals: []}), true, 'actor health stays private');
  assert.equal(scan({Actors: [], Sites: [], Portals: [{Id: 'left.portal.1', Health: 2500, Stamp: 3}]}), true,
    'another private member inside a portal is still found');
  assert.equal(scan({Actors: [], Sites: [], Loot: [{Health: 1}]}), true, 'a world without Portals is scanned whole');
  assert.equal(scan({Actors: [], Portals: [{Id: 'left.portal.1', Health: 0}]}), false, 'Portals need no Sites');
});

// 07-31 Run 1 F24, F26: the guest's Phase 7 spawn (-4544) already lies east of the old absolute -7700 line, so
// movement is judged from the guest's own position when the hold began.
test('Tracer_GuestMovement_JudgedFromHoldStart', t => {
  const directory = scratch(t);
  const [host, guest] = [fakePeer(directory, 'host', 1), fakePeer(directory, 'guest', 2)];
  const snapshot = (revision, east) => ({Revision: revision, Participants: [
    {Actor: {PlayerId: host.profile, PositionSubunits: -8000}},
    {Actor: {PlayerId: guest.profile, PositionSubunits: east}}]});
  const row = (revision, east) => ({nonce, provenance: 'read-only-state-observation', ready: true, nativeActors: 2,
    snapshot: snapshot(revision, east)});
  const write = (peer, rows) => fs.writeFileSync(path.join(peer.directory, 'frames.ndjson'),
    rows.map(entry => JSON.stringify(entry) + '\n').join(''));
  const context = {nonce};
  write(host, [row(5, -4544)]);
  write(guest, [row(5, -4544)]);
  assert.equal(network.coherent([host, guest], context, -4544), null, 'the spawn itself is no movement');
  write(host, [row(5, -4544), row(6, -4300)]);
  write(guest, [row(5, -4544), row(6, -4300)]);
  assert.equal(network.coherent([host, guest], context, -4544), null, '244 subunits is within the 300 margin');
  write(host, [row(5, -4544), row(7, -4200)]);
  write(guest, [row(5, -4544), row(7, -4200)]);
  assert.equal(network.coherent([host, guest], context, -4544).guest.snapshot.Revision, 7);
  // repair1R-IN-04: the 300-subunit margin's edges and a westward hold.
  for (const [delta, expected, label] of [[300, null, 'exactly 300 is no movement'], [301, 9, '301 is movement'],
    [-400, null, 'a westward hold is no eastward movement']]) {
    write(host, [row(9, -4544 + delta)]);
    write(guest, [row(9, -4544 + delta)]);
    assert.equal(network.coherent([host, guest], context, -4544)?.guest.snapshot.Revision ?? null, expected, label);
  }
  write(guest, [row(7, -4200)]);
  write(host, [row(7, -4100)]);
  assert.equal(network.coherent([host, guest], context, -4544), null, 'peers disagreeing at a revision');
  write(host, [row(8, -7600)]);
  write(guest, [row(8, -7600)]);
  assert.equal(network.coherent([host, guest], context).guest.snapshot.Revision, 8, 'the Phase 6 lane default');
});

// repair1R-IN-02, IN-03: both baselines come from the guest's ready snapshot, and a missing actor is a diagnostic.
test('Tracer_HoldStart_BothPeersRelative_MissingActorCoded', () => {
  const ready = {snapshot: {Participants: [{Actor: {PlayerId: 'host-profile', PositionSubunits: -6200}},
    {Actor: {PlayerId: 'guest-profile', PositionSubunits: -4544}}]}};
  assert.deepEqual(network.holdStart(ready, 'guest-profile', 'host-profile'), {from: -4544, hostFrom: -6200},
    'a host spawn off the Phase 6 -8000 lane is its own baseline');
  assert.throws(() => network.holdStart(ready, 'other-profile', 'host-profile'), /^Error: GUEST_ACTOR_REQUIRED$/);
  assert.throws(() => network.holdStart(ready, 'guest-profile', 'other-profile'), /^Error: HOST_ACTOR_REQUIRED$/);
  assert.throws(() => network.holdStart({}, 'guest-profile', 'host-profile'), /^Error: GUEST_ACTOR_REQUIRED$/);
});

// D-33: the idle window starts at the first full frame after Host ready; that frame's cost is evidence, and a stall
// anywhere after it still fails.
test('IdlePoll_WindowFromFirstFullFrame_LaterStallFails', () => {
  const rows = (gaps, readyAt = 3) => {
    let now = 1000;
    return [8, 8, 8, ...gaps].map((gap, index) => ({frame: index + 1, nowMilliseconds: (now += gap), ready: index >= readyAt - 1}));
  };
  const steady = Array.from({length: 120}, () => 20);
  const hitch = rows([320, ...steady]);
  const window = network.idleWindow(hitch);
  assert.equal(window.firstFrameMilliseconds, 320, 'the first-frame hitch is recorded');
  assert.equal(window.readyFrame, 3);
  assert.equal(window.firstFrame, 4);
  assert.equal(window.maximumUpdateGapMilliseconds, 20, 'the hitch is outside the judged gaps');
  assert.equal(window.frames, 121);
  assert.equal(network.idleWindow(rows([320, ...steady.slice(0, 50)])), null, 'under 2 s is still waiting');
  assert.equal(network.idleWindow(rows(steady, 200)), null, 'no ready frame yet');
  assert.throws(() => network.idleWindow(rows([320, 251, ...steady])), /^Error: IDLE_POLL_STALLED_UPDATES$/,
    'a stall on the frame after the first full frame');
  assert.throws(() => network.idleWindow(rows([20, ...steady.slice(0, 60), 251, ...steady.slice(0, 60)])),
    /^Error: IDLE_POLL_STALLED_UPDATES$/, 'a stall mid-window');
  assert.equal(network.idleWindow(rows([20, 250, ...steady])).maximumUpdateGapMilliseconds, 250, '250 ms is the limit');
  assert.throws(() => network.idleWindow(rows([20, ...Array.from({length: 20}, () => 110)])),
    /^Error: IDLE_POLL_STALLED_UPDATES$/, 'fewer than 60 frames over 2 s');
});

// 07-29 1E-IN-08: copy() truncates hundredths from the received number's own decimal spelling, as
// FoundationCampCopy.Hundredths does, so a binary rounding step never moves a digit up.
test('SurvivorsRendered_CopyHundredths_TruncateLikeFoundationCampCopy', () => {
  assert.equal(run.copy('camp.site.health', {current: 0.999999999, maximum: 249.999999996}), 'Health 0.99 / 249.99');
  assert.equal(run.copy('camp.site.health', {current: 62.5, maximum: 250}), 'Health 62.5 / 250');
  assert.equal(run.copy('camp.site.health', {current: 0.0000001, maximum: 1.009}), 'Health 0 / 1');
});

// Every driver starts a run through run-start.cjs. The window driver clicks what the draw observer lists, so its run
// starts with one click as long as a run opens at once, and with a second one on the settings of the run.
test('Enter_SettingsOfTheRun_AreChangedBetweenTwoClicks', async t => {
  const group = renderedGroup(t);
  const [peer] = group.peers;
  const steps = [];
  const draw = (screen, ready, controls) => {
    const row = writeDraw(peer, {ready, persistence: {Screen: screen},
      survivors: ready ? {World: {}, FixtureName: null} : null}, controls);
    // The same record once more, now with the session that the driver compares.
    peer.frame += 1;
    fs.appendFileSync(path.join(peer.directory, 'draws.ndjson'),
      JSON.stringify({...row, drawFrame: peer.frame, snapshot: ready ? {SessionId: 'first'} : null}) + '\n');
  };
  const setup = control('Setup/Start', 'Start', {x: 900});
  const input = fakeInput(group.directory, (_, request) => {
    if (request.action !== 'click') return;
    steps.push('click ' + request.x);
    if (request.x === 900) draw('World', true, []);
    else draw('Setup', false, [setup]);
  });
  const state = {...group, input};
  writeDraw(peer, {inputEvents: 0}, [control('Menu/Host', 'Host', {x: 300}), control('Menu/Start', 'Start')]);
  const current = await run.enter(state, peer, null, async driver => {
    assert.equal(await driver.record().persistence.Screen, 'Setup');
    steps.push('before');
  });
  assert.deepEqual(steps, ['click 300', 'before', 'click 900']);
  assert.equal(current.snapshot.SessionId, 'first');
});

// The packaged probe sends signals inside one frame, so the picture after them stays the first one of the world.
test('PackagedProbe_SettingsOfTheRun_StartInTheSameFrame', () => {
  const {gameplayProbe} = require('./survivors-packaged.cjs').helpers;
  const first = gameplayProbe.indexOf('menu.get_node("Start").pressed.emit()');
  const found = gameplayProbe.indexOf('scene.get_node_or_null("Setup/Start")');
  const second = gameplayProbe.indexOf('settings_start.pressed.emit()');
  const picture = gameplayProbe.indexOf('await first_picture(scene)');
  assert(first > 0 && first < found && found < second && second < picture, [first, found, second, picture].join(' '));
  const between = gameplayProbe.slice(first, second);
  assert.match(between, /if settings_start and settings_start\.is_visible_in_tree\(\):/);
  assert.doesNotMatch(between, /await|timer/);
});

// A build without debug code saves on the way out and loads that save. The probe looks at the folder only after the
// menu shows, because the save ends before it.
test('PackagedProbe_Leave_WaitsForTheMenuAndLoadsTheExitSave', () => {
  const {gameplayProbe, exitSaves} = require('./survivors-packaged.cjs').helpers;
  const leave = gameplayProbe.slice(gameplayProbe.indexOf('func leave_run('), gameplayProbe.indexOf('func load_run('));
  assert(leave.includes('[' + runMenu.LEAVE_STEPS.map(step => 'KEY_' + step.key.toUpperCase()).join(', ') + ']'));
  assert(leave.indexOf('shows(scene, "Menu"), 5_000') < leave.indexOf('var saves := exit_saves()'));
  assert.match(leave, /return saves\.size\(\) == 1/);
  const steps = gameplayProbe.slice(gameplayProbe.indexOf('func run_probe('));
  const order = [...steps.matchAll(/await (leave_run|load_run)\(scene\)/g)].map(([, name]) => name);
  assert.deepEqual(order, ['leave_run', 'load_run', 'leave_run']);
  assert(!steps.includes('KEY_ESCAPE'), 'only leave_run leaves');
  assert.deepEqual(exitSaves('x\r\nPACKAGED_EXIT_SAVES ["a"]\nPACKAGED_EXIT_SAVES []\n'), [['a'], []]);
});

// The record can show the menu before the output of the probe has the line of the second leave.
test('PackagedProbe_SecondLeave_NeedsTheMenuAndBothLines', () => {
  const {exitSaves, leftAgain} = require('./survivors-packaged.cjs').helpers;
  const row = {frame: 9, profile: {PlayerId: 'p'}, ready: false};
  const first = 'PACKAGED_EXIT_SAVES ["1"]\n', second = 'PACKAGED_EXIT_SAVES ["2"]';
  const ends = (output, change = {}) => leftAgain({output}, {frame: 8})({...row, ...change});
  assert.equal(ends(first), false);
  assert.equal(ends(first + second), false, 'half a line is no answer');
  assert.deepEqual(exitSaves(first + second), [['1']]);
  assert.equal(ends(first + second + '\n'), true);
  assert.equal(ends(first + second + '\n', {ready: true}), false);
  assert.equal(ends(first + second + '\n', {frame: 8}), false);
});

// A failed start stays on the settings of the run. The probe leaves them with Back, and only then the main menu can
// take the Quit of the driver. A load shows the locked settings before its world.
test('PackagedProbe_FailedStartAndLoad_GoThroughTheSettings', () => {
  const {gameplayProbe} = require('./survivors-packaged.cjs').helpers;
  const part = (from, to) => gameplayProbe.slice(gameplayProbe.indexOf(from), gameplayProbe.indexOf(to));
  const inOrder = (text, steps) => steps.reduce((after, step) => {
    const at = text.indexOf(step, after);
    assert(at >= after, 'missing or too early: ' + step);
    return at + step.length;
  }, 0);
  inOrder(part('func load_run(', 'func leave_failed_start('), ['solo.pressed.emit()', 'shows(scene, "Setup/Start"), 5_000',
    '(scene.get_node("Setup/Start") as Button).pressed.emit()', 'shows_world(scene), 5_000']);
  const failed = part('func leave_failed_start(', 'func shows_world(');
  inOrder(failed, ['await get_tree().process_frame', 'shows(scene, "Setup/Side/Error")',
    'not (scene.get_node("Setup/Start") as Button).disabled', 'scene.has_node("World")',
    '(scene.get_node("Setup/Back") as Button).pressed.emit()', 'shows(scene, "Menu") and not shows(scene, "Setup")']);
  const probe = gameplayProbe.slice(gameplayProbe.indexOf('func run_probe('));
  inOrder(probe, ['elif not await leave_failed_start(scene):', 'fail("required resource rejection was not visible")',
    'menu.get_node("Quit").pressed.emit()']);
  assert(!gameplayProbe.includes('menu.get_node("Error")'), 'the main menu shows no failed start');
});

// The window driver of one player: a picture of the game for each capture, one after the other.
function pictures(...states) {
  const menu = {actors: 0, startFocused: true, focusedControl: 'Start', menuVisible: true, errorVisible: false};
  const queue = states.map(state => ({...menu, ...state}));
  const session = {captures: 0, async capture() {
    session.captures++;
    return {state: queue.length > 1 ? queue.shift() : queue[0]};
  }};
  return session;
}
const settingsShown = {startFocused: false, menuVisible: false};

test('RenderedStart_Settings_GetOnePressAndTheRunIsWaitedFor', async () => {
  const {starter} = require('../../tools/gameplay-checks/rendered.cjs');
  const steps = [];
  const session = pictures({}, settingsShown, settingsShown, {...settingsShown, actors: 1, focusedControl: null});
  await starter({}, session).start(() => steps.push('menu'), () => steps.push('settings'));
  assert.deepEqual([steps, session.captures], [['menu', 'settings'], 4]);

  const failed = [];
  const broken = pictures(settingsShown, settingsShown, {...settingsShown, errorVisible: true});
  await starter({}, broken).start(() => failed.push('menu'), () => failed.push('settings'), state => state.errorVisible);
  assert.deepEqual([failed, broken.captures], [['menu', 'settings'], 3]);

  await assert.rejects(starter({budget: () => 20}, pictures(settingsShown)).settled(), /^Error: RUN_START the end of the start$/);
});

test('RenderedMenu_FailedStart_StaysOnTheSettingsWithTheFocusOnStart', () => {
  const {recoverable} = require('../../tools/gameplay-checks/rendered.cjs');
  const good = {actors: 0, errorVisible: true, focusedControl: 'Start', startFocused: false, menuVisible: false};
  assert.equal(recoverable(good), true);
  for (const change of [{actors: 1}, {errorVisible: false}, {focusedControl: 'Back'}, {startFocused: true},
    {menuVisible: true}, {menuVisible: undefined}]) {
    assert.equal(recoverable({...good, ...change}), false, JSON.stringify(change));
  }
});

// One failed scenario must not take the later ones with it, wherever it stopped.
test('BackToMenu_FromEachPlace_EndsAtTheMenu', async () => {
  const {backToMenu} = require('../../tools/gameplay-checks/rendered.cjs');
  const menu = {actors: 0, menuVisible: true}, settings = {actors: 0, menuVisible: false};
  const play = {actors: 1, menuVisible: false, focusedControl: 'None'}, page = {...play, focusedControl: 'ControlsRow'};
  const walk = async (states, leaves = true) => {
    const steps = [];
    let at = 0;
    const next = name => async () => { steps.push(name); at = Math.min(at + 1, states.length - 1); };
    await backToMenu({see: async () => states[at], escape: next('escape'), leaveRun: leaves ? next('leave') : async () => {}});
    return steps;
  };
  assert.deepEqual(await walk([menu]), []);
  assert.deepEqual(await walk([play, menu]), ['leave']);
  assert.deepEqual(await walk([settings, menu]), ['escape'], 'a start that failed');
  assert.deepEqual(await walk([settings, settings, menu]), ['escape', 'escape'], 'the first one ends the typing');
  await assert.rejects(walk([settings]), /RESET_MENU/);
  await assert.rejects(walk([page], false), /RESET_MENU/);
});

// A guest that reads "The host does not answer" is a fault of the connection, unless the row stopped the host.
test('HostSilent_NobodyStoppedTheHost_FailsTheRow', async t => {
  const silent = {Notices: [{Type: 'HostSilent', Text: 'x', Place: 'x'}]};
  const write = (peer, frame, persistence = {Notices: []}, more = {}) => fs.appendFileSync(path.join(peer.directory,
    'frames.ndjson'), JSON.stringify({frame, persistence, ...more}) + '\n');
  const row = async (body, role = 'guest-1') => {
    const peer = {role, directory: scratch(t)};
    const state = {peers: [{role: 'host', directory: scratch(t)}, peer]};
    write(peer, 1, silent);
    write(peer, 2);
    const cases = native.tracked({row: current => body(peer, current)});
    return cases.row(state).then(result => result, error => error.message);
  };
  assert.equal(await row(peer => { write(peer, 3); return 'evidence'; }), 'evidence', 'a silence before the row');
  assert.equal(await row(peer => { write(peer, 3, silent); write(peer, 4); }), 'HOST_SILENT guest-1 frame 3');
  assert.equal(await row(peer => { write(peer, 3, silent); throw new Error('SUBJECT_TIMEOUT'); }),
    'HOST_SILENT guest-1 frame 3: SUBJECT_TIMEOUT');
  assert.equal(await row(() => { throw new Error('SUBJECT_TIMEOUT'); }), 'SUBJECT_TIMEOUT');
  assert.equal(await row(peer => { write(peer, 3, undefined, {typed: 'HostSilent'}); return 'other'; }), 'other');
  assert.equal(await row(peer => { write(peer, 3, undefined, {typed: 'HostSilent'}); write(peer, 4, silent); }),
    'HOST_SILENT guest-1 frame 4');
  assert.equal(await row(peer => { write(peer, 3, silent); return 'host'; }, 'host'), 'host');
  assert.equal(await row(peer => { native.silenceExpected(peer); write(peer, 3, silent); return 'stopped'; }), 'stopped');
  assert.equal(await row(peer => { write(peer, 3, silent); write(peer, 4); native.silenceExpected(peer); }),
    'HOST_SILENT guest-1 frame 3', 'a silence before the stop');
  const stopped = (peer, last) => { native.silenceExpected(peer); write(peer, 3, silent); write(peer, 4);
    native.silenceOver(peer); write(peer, 5, last); write(peer, 6); };
  assert.equal(await row(peer => { stopped(peer); return 'back'; }), 'back', 'the host is there again');
  assert.equal(await row(peer => stopped(peer, silent)), 'HOST_SILENT guest-1 frame 5', 'a silence after the return');
  assert.equal(await row(peer => { stopped(peer); stopped(peer); return 'twice'; }), 'twice', 'the host stops twice');
  const kept = {role: 'guest-1', directory: scratch(t)};
  write(kept, 1);
  const rows = native.tracked({stopped: () => { native.silenceExpected(kept); write(kept, 2, silent); }, next: () => write(kept, 3, silent)});
  await rows.stopped({peers: [kept]});
  await assert.rejects(rows.next({peers: [kept]}), /^Error: HOST_SILENT guest-1 frame 3$/, 'the next row expects none');
  assert.match(await row(peer => native.silenceOver(peer)), /nobody expected a silence of guest-1/);
  for (const place of ['launches', 'quiet']) {
    const away = {role: 'guest-2', directory: scratch(t)};
    const state = {peers: [], ...place === 'quiet' ? {quiet: {peers: [away]}} : {launches: [away]}};
    write(away, 1, silent);
    const cases = native.tracked({row: () => write(away, 2, silent)});
    await assert.rejects(cases.row(state), /^Error: HOST_SILENT guest-2 frame 2$/, place);
  }
  const half = JSON.stringify({frame: 3, persistence: silent});
  const cut = async rest => {
    const peer = {role: 'guest-1', directory: scratch(t)}, file = path.join(peer.directory, 'frames.ndjson');
    fs.writeFileSync(file, JSON.stringify({frame: 2}) + '\n' + half.slice(0, 20));
    const cases = native.tracked({row: () => fs.appendFileSync(file, half.slice(20) + '\n' + rest)});
    return cases.row({peers: [peer]}).then(() => null, error => error.message);
  };
  assert.equal(await cut(''), null, 'a record that began before the row');
  assert.equal(await cut(JSON.stringify({frame: 4, persistence: silent}) + '\n'), 'HOST_SILENT guest-1 frame 4');
  const late = await row((peer, state) => {
    const next = {role: 'guest-2', directory: scratch(t)};
    state.peers.push(next);
    write(next, 1, silent);
    write(peer, 3, silent);
  });
  assert.equal(late, 'HOST_SILENT guest-1 frame 3, HOST_SILENT guest-2 frame 1', 'a guest of this row');
});
