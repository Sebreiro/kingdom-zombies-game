'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const {randomUUID} = require('node:crypto');
const EventEmitter = require('node:events');
const workspace = require('../workspace-paths.cjs');
const {run} = require('../lan-checks/processes.cjs');
const lan = require('../lan-checks/evidence.cjs');
const {fixture} = require('../lan-checks/runner-fixture.cjs');
const runMenu = require('../gameplay-checks/run-menu.cjs');
const {exact, reconcile, writeJson} = require('./report.cjs');

function scratch(t) {
  const base = workspace.locations().temp('game-tests', 'controls');
  fs.mkdirSync(base, {recursive: true});
  const directory = fs.mkdtempSync(path.join(base, 'run-'));
  t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
  return directory;
}

test('missing dependency, actual assertion failure and timeout are rejected after a clean child', async t => {
  const cwd = scratch(t);
  const clean = await run(process.execPath, ['-e', 'console.log("clean control")'], {cwd});
  assert.equal(clean.stdout.trim(), 'clean control');
  await assert.rejects(run(path.join(cwd, 'missing-executable'), [], {cwd}), /ENOENT/);
  await assert.rejects(run(process.execPath, ['-e', 'require("node:assert").equal(1, 2)'], {cwd}),
    error => error.record?.code === 1 && error.record.stderr.includes('AssertionError'));
  await assert.rejects(run(process.execPath, ['-e', 'console.log("started"); setInterval(()=>{},1000)'], {cwd}, 800),
    error => error.record?.timedOut && error.record.stdout.includes('started'));
});

test('the shared leave path presses the menu keys in order and stops at the first missing state', async () => {
  const pressed = [];
  const tap = code => pressed.push(code);
  const {escape, up, enter} = runMenu.WINDOWS_KEYS;
  assert.equal(typeof await runMenu.leaveRun({keys: runMenu.WINDOWS_KEYS, tap,
    confirm: code => pressed.push('held ' + code)}), 'number');
  assert.deepEqual(pressed, [escape, up, up, enter, up, 'held ' + enter]);
  pressed.length = 0;
  const main = {Open: true, Page: 'Main', Focused: 'Resume'};
  await assert.rejects(runMenu.leaveRun({keys: runMenu.WINDOWS_KEYS, tap, seen(reached, description) {
    if (!reached(main)) throw new Error(description);
  }}), /^Error: in-run menu Main\/Quit$/);
  assert.deepEqual(pressed, [escape, up]);
});

test('the shared leave path leaves a scene that cannot be saved only through the page of the failed save', async () => {
  const pressed = [];
  const {escape, up, down, enter} = runMenu.WINDOWS_KEYS;
  const pages = [['Main', 'Resume'], ['Main', 'Quit'], ['Main', 'Leave'], ['Leave', 'Stay'], ['Leave', 'Confirm'],
    ['ExitFailed', 'Retry'], ['ExitFailed', 'ReturnToPlay'], ['ExitFailed', 'LeaveUnsaved']];
  const leave = (unsaved, shown) => {
    pressed.length = 0;
    return runMenu.leaveRun({keys: runMenu.WINDOWS_KEYS, unsaved: () => unsaved, tap: code => pressed.push(code),
      seen(reached, description) {
        const [Page, Focused] = shown[pressed.length - 1] ?? [];
        if (!reached({Open: Page !== undefined, Page, Focused})) throw new Error(description);
      }});
  };
  await leave(true, pages);
  assert.deepEqual(pressed, [escape, up, up, enter, up, enter, down, down, enter]);
  await leave(false, pages.slice(0, 5));
  await assert.rejects(leave(false, pages), /^Error: in-run menu closed$/);
  await assert.rejects(leave(true, pages.slice(0, 5)), /^Error: in-run menu ExitFailed\/Retry$/);
  const record = (FixtureName, Role) => ({survivors: {FixtureName}, runMenu: {Role}});
  assert.deepEqual([record('fight-group', 'Solo'), record('fight-club', 'Host'), record('fight-group', 'Guest'),
    record('fight-group', null), record('camp-siege', 'Solo'), record(null, 'Host'), undefined].map(runMenu.cannotSave),
  [true, true, false, false, false, false, false]);
});

test('zero discovery, skipped required result and deleted evidence are rejected', t => {
  const directory = scratch(t);
  const selected = [{id: 'scenario'}];
  const result = () => [{id: 'scenario', status: 'pass', artifacts: ['scene.log']}];
  const log = path.join(directory, 'scene.log');
  fs.writeFileSync(log, 'clean control\n');
  assert.equal(reconcile(directory, selected, result())[0].status, 'pass');
  assert.throws(() => exact(['scenario'], []), /membership mismatch/);
  const skipped = result();
  skipped[0].status = 'skip';
  assert.equal(reconcile(directory, selected, skipped)[0].status, 'fail');
  fs.unlinkSync(log);
  assert.equal(reconcile(directory, selected, result())[0].status, 'fail');
});

test('the rendered LAN reconciliation rejects a missing peer in otherwise valid evidence', t => {
  const directory = scratch(t);
  const {context, selected, results} = fixture(directory);
  assert.deepEqual(lan.reconcile(selected, results, context), results);
  results[0].peers.pop();
  assert.throws(() => lan.reconcile(selected, results, context), /EXACT_MEMBERSHIP peers/);
});

test('later outcomes cannot overwrite an original run report', t => {
  const directory = scratch(t);
  const original = writeJson(directory, 'summary.json', {status: 'fail'});
  assert.throws(() => writeJson(directory, 'summary.json', {status: 'pass'}), /EEXIST/);
  assert.equal(JSON.parse(fs.readFileSync(original, 'utf8')).status, 'fail');
});

test('new scenario rows share one driver and reset between ordered cases', async t => {
  const {runScenarios} = require('./scenario-group.cjs');
  const context = {directory: scratch(t)};
  const rows = [{id: 'later.second', order: 2}, {id: 'later.first', order: 1}];
  const events = [];
  const driver = {
    open() { events.push('open'); return {value: 0}; },
    cases: {
      'later.first'(state) { events.push('first'); state.value++; return ['first.json']; },
      'later.second'(state) { events.push('second'); assert.equal(state.value, 0); return ['second.json']; }
    },
    reset(state) { events.push('reset'); state.value = 0; },
    close() { events.push('close'); }
  };
  const results = await runScenarios(context, rows, driver);
  assert.deepEqual(events, ['open', 'first', 'reset', 'second', 'close']);
  assert.deepEqual(results.map(row => [row.id, row.status]), [['later.first', 'pass'], ['later.second', 'pass']]);
});

function nativeScratch(t) {
  const root = workspace.checkoutRoot();
  return {root, directory: scratch(t), nonce: randomUUID(), platform: process.platform + '-' + process.arch,
    env: require('../lan-checks/check.cjs').environment(root)};
}

function assertCleanImport(context, project) {
  assert.equal(path.dirname(project), context.directory);
  assert(fs.readdirSync(path.join(project, '.godot/imported'))
    .some(name => /^donor-kit\.png-[0-9a-f]{32}\.ctex$/.test(name)), 'imported donor-kit atlas');
  assert.equal(fs.readFileSync(path.join(context.directory, 'game-import.stderr.log'), 'utf8').trim(), '');
  assert.doesNotMatch(fs.readFileSync(path.join(context.directory, 'game-import.stdout.log'), 'utf8'),
    /ERROR:|Failed to load|Error importing/);
}

function recordedChild() {
  const child = new EventEmitter();
  child.stdout = new EventEmitter();
  child.stderr = new EventEmitter();
  return child;
}

test('PreparedProject_InheritedRendered_LoadsImportedAtlases', async t => {
  const {nativeContext} = require('../gameplay-checks/check.cjs');
  const {createSession} = require('../gameplay-checks/rendered.cjs');
  const context = nativeScratch(t);
  const native = await nativeContext(context);
  assertCleanImport(context, native.project);
  assert.deepEqual(native.preparedProject.assemblies.map(row => row.name), ['KingdomZombies.dll', 'KingdomZombies.Core.dll']);
  const launches = [];
  const directory = path.join(context.directory, 'session');
  fs.mkdirSync(directory);
  const session = createSession({...native, directory, engine: 'recorded-engine'}, (executable, args, options) => {
    launches.push({executable, args, cwd: options.cwd});
    return recordedChild();
  });
  await session.close();
  assert.equal(launches.length, 1);
  const {args} = launches[0];
  assert.equal(args[args.indexOf('--path') + 1], native.project);
  assert.notEqual(args[args.indexOf('--path') + 1], path.join(context.root, 'src/godot-game/game'));
});

test('PreparedProject_RenderedLanSuite_UsesOneCopy', async t => {
  const network = require('../lan-checks/network.cjs');
  const native = require('../lan-checks/rendered.cjs');
  const scenarios = require('../lan-checks/scenarios.cjs');
  const suite = {...nativeScratch(t), ownsDesktopLock: true};
  const launched = [];
  t.mock.method(network, 'launch', (context, role) => {
    const directory = path.join(context.directory, role);
    fs.mkdirSync(directory);
    launched.push({role, project: context.project, rendered: context.rendered});
    return {role, directory, pid: 40_000 + launched.length, profile: 'profile-' + role, exit: {code: 0}};
  });
  t.mock.method(network, 'cleanup', async () => {});
  t.mock.method(native, 'until', async () => true);
  t.mock.method(native, 'driver', () => ({start: async () => {}, close: async () => {},
    send: async () => { throw new Error('RECORDED_DRIVER_ONLY'); }}));
  const {results, launches} = await scenarios.run(suite, [{id: 'rendered.recorded-launch', runGroup: 'G3', order: 1,
    roles: ['host', 'guest1']}]);
  const project = path.join(suite.directory, 'imported-game');
  assertCleanImport(suite, project);
  assert.deepEqual(launched.map(row => row.role), ['host', 'guest1']);
  assert(launched.every(row => row.project === project && row.rendered === true), 'every role launches the prepared copy');
  assert.deepEqual(launches.map(row => row.role), ['host', 'guest1']);
  assert.equal(results.length, 1);
  assert.equal(results[0].status, 'fail');
  assert.match(results[0].message, /RECORDED_DRIVER_ONLY/);
  assert.equal(results[0].preparedProject.path, 'imported-game');
  assert.deepEqual(results[0].preparedProject.assemblies.map(row => row.name), ['KingdomZombies.dll', 'KingdomZombies.Core.dll']);
});

test('RenderedLanRun_TwoRoleSetsInOneGroup_QuitsTheFirstSetBeforeLaunchingTheSecond', async t => {
  const network = require('../lan-checks/network.cjs');
  const native = require('../lan-checks/rendered.cjs');
  const scenarios = require('../lan-checks/scenarios.cjs');
  const suite = {...nativeScratch(t), ownsDesktopLock: true};
  t.mock.method(require('../gameplay-checks/rendered.cjs'), 'prepareRenderedProject',
    async context => ({project: path.join(context.directory, 'imported-game'), assemblies: []}));
  const events = [];
  t.mock.method(network, 'launch', (context, role) => {
    const directory = path.join(context.directory, role);
    fs.mkdirSync(directory, {recursive: true});
    events.push('launch ' + path.basename(context.directory) + '/' + role);
    return {role, directory, pid: 41_000 + events.length, profile: 'profile-' + events.length, exit: {code: 0}};
  });
  t.mock.method(network, 'cleanup', async peer => { events.push('cleanup ' + peer.role); });
  t.mock.method(native, 'until', async () => true);
  t.mock.method(native, 'driver', () => ({start: async () => {}, close: async () => {},
    send: async () => { throw new Error('RECORDED_DRIVER_ONLY'); }}));
  const four = ['host', 'guest1', 'guest2', 'guest3'];
  const {results} = await scenarios.run(suite, [{id: 'rendered.four', runGroup: 'G3', order: 2, roles: four},
    {id: 'rendered.pair', runGroup: 'G3', order: 1, roles: ['host', 'guest1']}]);
  assert.deepEqual(events, ['launch G3/host', 'launch G3/guest1', 'cleanup host', 'cleanup guest1',
    ...four.map(role => 'launch G3-4-peer/' + role), ...four.map(role => 'cleanup ' + role)]);
  assert.deepEqual(results.map(row => row.id), ['rendered.pair', 'rendered.four']);
  await assert.rejects(scenarios.run(suite, [{id: 'rendered.unnamed', runGroup: 'G3', order: 1}]), /GROUP_ROLES rendered\.unnamed/);
});

test('RenderedLanRun_FourPlayerVariantSelected_LaunchesItsFourRolesUnderItsOwnId', async t => {
  const network = require('../lan-checks/network.cjs');
  const native = require('../lan-checks/rendered.cjs');
  const scenarios = require('../lan-checks/scenarios.cjs');
  const suite = {...nativeScratch(t), ownsDesktopLock: true};
  t.mock.method(require('../gameplay-checks/rendered.cjs'), 'prepareRenderedProject',
    async context => ({project: path.join(context.directory, 'imported-game'), assemblies: []}));
  const launched = [];
  t.mock.method(network, 'launch', (context, role) => {
    const directory = path.join(context.directory, role);
    fs.mkdirSync(directory, {recursive: true});
    launched.push(path.basename(context.directory) + '/' + role);
    return {role, directory, pid: 42_000 + launched.length, profile: 'profile-' + launched.length, exit: {code: 0}};
  });
  t.mock.method(network, 'cleanup', async () => {});
  t.mock.method(native, 'until', async () => true);
  t.mock.method(native, 'driver', () => ({start: async () => {}, close: async () => {},
    send: async () => { throw new Error('RECORDED_DRIVER_ONLY'); }}));
  const manifest = require('../lan-checks/required-cases.json');
  const {selected} = require('../lan-checks/check.cjs').select(manifest, ['--case', 'rendered.focus,rendered.focus.four-player'],
    {planned: true});
  const {results} = await scenarios.run(suite, selected);
  assert.deepEqual(launched, ['G3/host', 'G3/guest1',
    ...['host', 'guest1', 'guest2', 'guest3'].map(role => 'G3-4-peer/' + role)]);
  assert.deepEqual(results.map(row => row.id), ['rendered.focus', 'rendered.focus.four-player']);
});

test('RunScenarios_MockDriver_RecordsDurationsAndLaunches', async t => {
  const {runScenarios} = require('./scenario-group.cjs');
  const context = {directory: scratch(t)};
  const rows = [{id: 'mock.first', order: 1}, {id: 'mock.second', order: 2}, {id: 'mock.third', order: 3}];
  const peer = state => state.peers.push({role: 'peer-' + state.peers.length, pid: 50_000 + state.peers.length});
  const driver = {
    open() { return {peers: []}; },
    cases: {
      async 'mock.first'(state) { peer(state); await new Promise(resolve => setTimeout(resolve, 25)); return ['first.json']; },
      'mock.second'(state) { peer(state); throw new Error('mock failure'); },
      'mock.third'() { throw new Error('a blocked case must not run'); }
    },
    reset(state) { if (state.peers.length === 2) throw new Error('mock reset'); },
    close() {}
  };
  const results = await runScenarios(context, rows, driver);
  assert.deepEqual(results.map(row => row.status), ['pass', 'fail', 'blocked']);
  for (const result of results) {
    assert(Number.isSafeInteger(result.durationMs) && result.durationMs >= 0, result.id + ' durationMs');
    assert.equal(result.launchCount, 2, result.id + ' launchCount');
  }
  assert(results[0].durationMs >= 20, 'measured wall time');
  assert.equal(results[2].durationMs, 0);
  assert.equal(results[2].message, 'Scenario reset failed: mock reset');
});

// A group with a case that never ends, in the real child process of the runner. The limit of the group passes when the
// case hangs and not after some seconds, so a busy PC has all the time that it needs to come so far.
async function killedGroup(t, cases, rows) {
  const basic = require('./basic.cjs');
  const groups = require('./scenario-group.cjs');
  const processes = require('../lan-checks/processes.cjs');
  const root = scratch(t);
  const context = {root, directory: path.join(root, 'invocation'), invocation: randomUUID(), revision: 'c'.repeat(40)};
  fs.mkdirSync(context.directory);
  const scenarios = path.join(root, 'src/godot-game/tests/scenarios');
  fs.mkdirSync(scenarios, {recursive: true});
  fs.writeFileSync(path.join(scenarios, 'mock.cjs'), `const fs = require('node:fs'), path = require('node:path');
const hang = () => { fs.writeFileSync(process.env.KZ_TEST_HANGS, ''); return new Promise(done => setTimeout(done, 600_000)); };
module.exports = {budgetMs: () => 1000, reset: ${cases.reset ?? '() => {}'}, close: ${cases.close ?? '() => {}'},
  endFiles: [/^cleanup\\.json$/],
  open(context) { fs.writeFileSync(path.join(context.directory, 'scene.log'), 'seen'); return {}; },
  cases: {${cases.body}}};`);
  t.mock.method(basic, 'executeBasic', async () => ({results: [], prepared: true}));
  const run = processes.run;
  const hangs = path.join(root, 'hangs');
  t.mock.method(processes, 'run', async (executable, args, options) => {
    const limit = {};
    const passed = t.mock.method(globalThis, 'setTimeout', done => {
      limit.passes ??= done;
      return setImmediate(() => {});
    });
    const ended = run(executable, [path.join(__dirname, path.basename(args[0])), ...args.slice(1)],
      {...options, env: {...options.env, KZ_TEST_HANGS: hangs}}, 1);
    passed.mock.restore();
    const watch = setInterval(() => { if (fs.existsSync(hangs)) { clearInterval(watch); limit.passes(); } }, 20);
    try { return await ended; } finally { clearInterval(watch); }
  });
  assert.equal(typeof groups.finishedName, 'string');
  const {results} = await require('./suites.cjs').runGroups(context, rows.map((id, order) => ({id, order, tier: 1,
    adapter: 'scenario', runGroup: 'mock.killed', driver: 'src/godot-game/tests/scenarios/mock.cjs'})));
  for (const {artifacts} of results) {
    for (const file of artifacts) assert(fs.existsSync(path.join(context.directory, file)), file);
  }
  return results;
}

test('RunGroups_GroupKilledInACase_KeepsTheFinishedOnes', async t => {
  const results = await killedGroup(t, {body: `
    'mock.first': () => ['scene.log', 'cleanup.json'],
    'mock.second': () => { throw new Error('mock failure'); },
    'mock.third': hang,
    'mock.fourth': () => ['scene.log']`}, ['mock.first', 'mock.second', 'mock.third', 'mock.fourth']);
  assert.deepEqual(results.map(row => row.status), ['pass', 'fail', 'blocked', 'blocked']);
  assert.match(results[0].message, /^Scenario group timed out after this case and before it wrote [^ ]+\/cleanup\.json$/,
    'the file that the driver declares');
  assert.equal(results[0].artifacts.length, 2, 'the evidence that is there and the log of the child');
  assert.equal(results[1].message, 'mock failure');
  assert.equal(results[2].message, 'Scenario group timed out');
});

test('RunGroups_GroupKilledInItsCleanup_IsNotGreen', async t => {
  const results = await killedGroup(t, {close: 'hang', body: `
    'mock.first': () => ['scene.log'], 'mock.second': () => ['scene.log']`}, ['mock.first', 'mock.second']);
  assert.deepEqual(results.map(row => row.status), ['pass', 'fail']);
  assert.equal(results[1].message, 'Scenario group timed out');
});

test('RunGroups_FinishedCaseWithoutEvidence_IsRefused', async t => {
  const results = await killedGroup(t, {body: `
    'mock.first': () => ['scene.log', 'cleanup.json', 'never-taken.png'], 'mock.second': () => ['cleanup.json'],
    'mock.third': () => [], 'mock.fourth': hang`}, ['mock.first', 'mock.second', 'mock.third', 'mock.fourth']);
  assert.match(results[0].message, /^Scenario evidence missing: [^ ,]+\/never-taken\.png$/);
  assert.deepEqual(outcomes(results).slice(1), ['fail: Scenario evidence missing.', 'fail: Scenario evidence missing.',
    'blocked: Scenario group timed out']);
  assert.equal(results[0].status, 'fail');
});

test('RunGroups_ResetFailsAndTheCleanupHangs_KeepsTheReason', async t => {
  const results = await killedGroup(t, {close: 'hang', reset: "() => { throw new Error('mock reset broke'); }", body: `
    'mock.first': () => ['scene.log'], 'mock.second': hang, 'mock.third': hang`},
  ['mock.first', 'mock.second', 'mock.third']);
  assert.deepEqual(outcomes(results), ['pass', 'blocked: Scenario reset failed: mock reset broke',
    'fail: Scenario reset failed: mock reset broke\nScenario group timed out']);
});

// Every row of a killed game group names files that are written at the end, so its driver must declare exactly them. The
// inspection drivers do the same for the end of their one session. A packaged driver declares nothing: its only row ends
// its games itself and names their records after that, and its `close` writes nothing.
test('EndFiles_EachDriverOfAGame_DeclaresTheLastRecords', () => {
  const {endFiles} = require('./scenario-group.cjs');
  const {loadCatalog} = require('./catalog.cjs');
  const root = path.resolve(__dirname, '../../../..');
  const drivers = [...new Set(loadCatalog(root).cases.map(row => row.driver).filter(Boolean))];
  const ofKind = kind => drivers.filter(file => file.endsWith('-' + kind + '.cjs'));
  const [inspections, packaged] = [ofKind('inspection'), ofKind('packaged')];
  const games = drivers.filter(file => ![...inspections, ...packaged].includes(file));
  assert(games.length >= 10 && inspections.length >= 3 && packaged.length === 1, 'the drivers of the catalog');
  for (const file of games) {
    const atEnd = endFiles(require(path.join(root, file)));
    for (const name of ['ordinary-cleanup.json', 'terminal.json', 'console.log']) assert(atEnd(name), file + ' ' + name);
    assert.equal(atEnd('native-input-4242.json'), /-(?:solo|lan)\.cjs$/.test(file) && !file.includes('headless'), file);
    for (const name of ['launch.json', 'frames.ndjson', 'draw-1.png', 'campaign.solo.map.json', 'campaign-audit.ndjson']) {
      assert(!atEnd(name), file + ' ' + name);
    }
  }
  for (const file of inspections) {
    const atEnd = endFiles(require(path.join(root, file)));
    for (const name of ['inspection-cleanup.json', 'terminal.json']) assert(atEnd(name), file + ' ' + name);
    for (const name of ['launch.json', 'asset-pipeline.edge.UI-16.empty.json', 'input-1.json', 'draw-1.json',
      'draw-1.png', 'asset-pipeline.edge.UI-16.empty-reset.json']) assert(!atEnd(name), file + ' ' + name);
  }
  for (const file of packaged) assert.equal(require(path.join(root, file)).endFiles, undefined, file);
  assert.throws(() => endFiles({endFiles: ['cleanup.json']}), /Invalid scenario driver end files/);
  assert.equal(endFiles({})('cleanup.json'), false);
});

test('WriteFinished_FileThatNobodyCanReplace_EndsNothing', t => {
  const {writeFinished, finishedName} = require('./scenario-group.cjs');
  const directory = scratch(t);
  writeFinished(directory, [{id: 'mock.first'}]);
  assert.deepEqual(JSON.parse(fs.readFileSync(path.join(directory, finishedName), 'utf8')), [{id: 'mock.first'}]);
  const said = t.mock.method(console, 'error', () => {});
  writeFinished(path.join(directory, 'nowhere'), []);
  assert.match(said.mock.calls[0].arguments[0], /^The finished rows are not saved: /);
});

// The lock of the desktop in a shared folder of its own.
function desktop(t) {
  const lock = require('../gameplay-checks/desktop-lock.cjs');
  const root = path.resolve(__dirname, '../../../..');
  const previous = process.env.KZ_SHARED_LOCAL;
  process.env.KZ_SHARED_LOCAL = path.join(scratch(t), 'shared');
  t.after(() => {
    if (previous === undefined) delete process.env.KZ_SHARED_LOCAL; else process.env.KZ_SHARED_LOCAL = previous;
  });
  const file = workspace.locations(root).locks.desktop;
  assert(file.startsWith(process.env.KZ_SHARED_LOCAL), 'not the lock of this PC');
  fs.mkdirSync(path.dirname(file), {recursive: true});
  const owner = {pid: 4242, nonce: 'other', at: '2026-01-01T12:00:00.000Z', host: lock.host()};
  const write = (change = {}) => fs.writeFileSync(file, JSON.stringify({...owner, ...change}));
  return {...lock, root, file, write, read: () => JSON.parse(fs.readFileSync(file, 'utf8'))};
}
const written = Date.parse('2026-01-01T12:00:00.000Z');
const gone = {runs: () => false, startOf: () => null};
const living = {runs: () => true, startOf: () => written - 1000};

test('DesktopLock_LivingOwner_IsNeverTaken', t => {
  const {acquireLock, clearLock, root, file, write, read, NewerMs} = desktop(t);
  const refused = (processes, change, label) => {
    write(change);
    const before = fs.readFileSync(file, 'utf8');
    assert.throws(() => acquireLock(root, 'mine', processes), /^Error: DESKTOP_LOCKED/, label);
    assert.equal(clearLock(root, 'other', processes), false, label);
    assert.equal(fs.readFileSync(file, 'utf8'), before, label);
  };
  refused(living, {}, 'a living owner');
  refused({runs: () => true, startOf: () => null}, {}, 'an owner whose start nobody knows');
  refused({runs: () => true, startOf: () => written + NewerMs}, {}, 'a start that a corrected clock explains');
  refused(gone, {host: 'linux another-pc'}, 'an owner on another system');
  refused(gone, {host: undefined}, 'a lock of an older runner');
  refused(gone, {pid: 'x'}, 'an owner without a process');
  refused(undefined, {pid: process.pid, at: new Date().toISOString()}, 'this process, asked from the system');
  fs.writeFileSync(file, '');
  assert.throws(() => acquireLock(root, 'mine', gone), /DESKTOP_LOCKED/, 'a lock that is being written');
  // Another run takes the old lock at the same moment.
  write();
  fs.writeFileSync(file + '.takeover', '');
  assert.throws(() => acquireLock(root, 'mine', gone), error => error.message.endsWith(' '
    + path.basename(file) + ' and ' + path.basename(file) + '.takeover'));
  assert.equal(read().nonce, 'other');
  fs.unlinkSync(file + '.takeover');
  // The old lock was replaced by a new one between the first look and the removal.
  const faster = {runs() { write({nonce: 'faster'}); return false; }, startOf: () => null};
  write();
  assert.throws(() => acquireLock(root, 'mine', faster), /DESKTOP_LOCKED/);
  assert.equal(read().nonce, 'faster');
  assert.equal(fs.existsSync(file + '.takeover'), false);
});

// Without this answer a new process with the ID of a dead owner would keep the desktop for ever.
test('DesktopLock_StartOfARealProcess_IsReadFromTheSystem', {skip: process.platform !== 'win32'}, () => {
  const {startOf} = require('../gameplay-checks/desktop-lock.cjs');
  const started = Date.now() - process.uptime() * 1000;
  assert(Math.abs(startOf(process.pid) - started) < 5000, 'the start of this process');
  assert.equal(startOf(2 ** 30 + 1), null, 'nobody has this ID');
});

test('DesktopLock_OwnerThatIsGone_IsReplaced', async t => {
  const {acquireLock, clearLock, root, file, write, read, NewerMs} = desktop(t);
  const taken = (processes, label) => {
    const unlock = acquireLock(root, 'mine', processes);
    assert.deepEqual([read().nonce, read().pid], ['mine', process.pid], label);
    unlock();
    assert.equal(fs.existsSync(file), false, label);
  };
  write();
  taken(gone, 'a process that is gone');
  write();
  taken({runs: () => true, startOf: () => written + NewerMs + 1}, 'a new process with the old ID');
  // A real process that takes the lock and ends without its cleanup.
  const modulePath = path.join(__dirname, '../gameplay-checks/desktop-lock.cjs');
  await run(process.execPath, ['-e', 'require(process.argv[1]).acquireLock(process.argv[2], "killed"); process.exit()',
    modulePath, root], {cwd: root, env: process.env});
  assert.equal(read().nonce, 'killed');
  assert.equal(clearLock(root, 'mine'), false, 'the lock of another run stays');
  assert.equal(clearLock(root, 'killed'), true);
  assert.equal(fs.existsSync(file), false);
  taken(undefined, 'a free desktop');
});

test('GroupLimit_UndeclaredBudget_UsesDefault', () => {
  const {groupLimit, defaultLimitMs} = require('./scenario-group.cjs');
  assert.equal(defaultLimitMs, 20 * 60_000);
  assert.equal(groupLimit({cases: {}}, ['mock.first']), defaultLimitMs);
});

test('GroupLimit_DeclaredBudget_AddsMarginForSelectedCases', () => {
  const {groupLimit, limitMarginMs} = require('./scenario-group.cjs');
  const seen = [];
  const driver = {budgetMs(ids) { seen.push(ids); return ids.length * 90_000; }};
  assert.equal(groupLimit(driver, ['mock.first']), 90_000 + limitMarginMs);
  assert.equal(groupLimit(driver, ['mock.first', 'mock.second', 'mock.third']), 270_000 + limitMarginMs);
  assert.deepEqual(seen, [['mock.first'], ['mock.first', 'mock.second', 'mock.third']]);
  assert(groupLimit(driver, Array(30).fill('mock.case')) > 20 * 60_000, 'a long group exceeds the default');
});

test('GroupLimit_InvalidBudget_FailsClosed', () => {
  const {groupLimit, maximumBudgetMs, limitMarginMs} = require('./scenario-group.cjs');
  assert.equal(groupLimit({budgetMs: () => maximumBudgetMs}, ['mock']), maximumBudgetMs + limitMarginMs);
  for (const budget of [0, -1, 1.5, NaN, Infinity, '600000', undefined, maximumBudgetMs + 1]) {
    assert.throws(() => groupLimit({budgetMs: () => budget}, ['mock']), /^Error: Invalid scenario driver budget: /,
      String(budget));
  }
  assert.throws(() => groupLimit({budgetMs: 600_000}, ['mock']), /Invalid scenario driver budget declaration/);
  assert.throws(() => groupLimit({budgetMs() { throw new Error('unknown case'); }}, ['mock']), /unknown case/);
});

test('LoadDriver_SharedDriverPath_RequiresOneDriverInsideScenarios', () => {
  const {loadDriver} = require('./scenario-group.cjs');
  const root = path.resolve(__dirname, '../../../..');
  const driver = 'src/godot-game/tests/scenarios/survivors-solo.cjs';
  assert.equal(typeof loadDriver(root, [{driver}, {driver}]).open, 'function');
  assert.throws(() => loadDriver(root, [{driver}, {driver: 'src/godot-game/tests/scenarios/survivors-lan.cjs'}]),
    /Invalid scenario driver path/);
  assert.throws(() => loadDriver(root, [{driver: 'src/godot-game/tools/game-tests/suites.cjs'}]),
    /Invalid scenario driver path/);
  assert.throws(() => loadDriver(root, []), /Invalid scenario driver path/);
});

test('RunScenarios_SelectedRows_OpenContextCarriesOrderedIdsOnly', async t => {
  const {runScenarios} = require('./scenario-group.cjs');
  const rows = [{id: 'mock.second', order: 2}, {id: 'mock.first', order: 1}];
  const context = {directory: scratch(t)};
  let opened;
  const driver = {open(...args) { opened = args; return {}; }, reset() {}, close() {},
    cases: {'mock.first': () => ['first.json'], 'mock.second': () => ['second.json']}};
  await runScenarios(context, rows, driver);
  // A driver's own open options, such as the headless driver's rendered flag, stay at their defaults.
  assert.equal(opened.length, 1);
  assert.deepEqual(opened[0], {...context, selectedCases: ['mock.first', 'mock.second']});
  assert.equal(context.selectedCases, undefined);
});

// A row that does not pass shows its reason, so a failed status assertion explains itself.
const outcomes = results => results.map(row => row.status === 'pass' ? 'pass' : row.status + ': ' + row.message);

// One mocked gameplay-checks child that publishes a passing report. ageMs moves the report's file time back.
function legacyRun(t, ageMs = 0) {
  const processes = require('../lan-checks/processes.cjs');
  const root = scratch(t);
  const context = {root, directory: path.join(root, 'invocation'), revision: 'b'.repeat(40)};
  fs.mkdirSync(context.directory);
  t.mock.method(require('./basic.cjs'), 'executeBasic', async () => ({results: [], prepared: true}));
  t.mock.method(processes, 'run', async () => {
    const directory = workspace.locations(root).runs('gameplay-checks');
    fs.mkdirSync(directory, {recursive: true});
    const file = path.join(directory, 'summary.json');
    fs.writeFileSync(file, JSON.stringify({revision: context.revision, status: 'pass', selected: ['core.fresh'],
      results: [{id: 'core.fresh', status: 'pass', durationMilliseconds: 5}]}));
    if (ageMs) {
      const written = new Date(fs.statSync(file).mtimeMs - ageMs);
      fs.utimesSync(file, written, written);
    }
    return {streamsClosed: true, code: 0, stdout: 'PASS 1/1 selected obligations; ' + path.relative(root, file) + '\n'};
  });
  const row = {id: 'gameplay-checks.core.fresh', adapter: 'gameplay-checks', tier: 1, legacyId: 'core.fresh'};
  return {context, rows: [row]};
}

test('RunGroups_WallClockAheadOfFileClock_AcceptsReportWrittenAfterStart', async t => {
  const {runGroups} = require('./suites.cjs');
  const {context, rows} = legacyRun(t);
  // Linux stamps files from a coarse clock that can trail Date.now(). Here the wall clock leads by a minute.
  t.mock.timers.enable({apis: ['Date'], now: Date.now() + 60_000});
  const {results} = await runGroups(context, rows);
  assert.deepEqual(outcomes(results), ['pass']);
  // The start-time probe leaves nothing in the invocation directory.
  assert.deepEqual(fs.readdirSync(context.directory).filter(name => !name.startsWith('child-')), []);
});

test('RunGroups_LegacyReportWrittenBeforeStart_BlocksAsStale', async t => {
  const {runGroups} = require('./suites.cjs');
  const {context, rows} = legacyRun(t, 60 * 60_000);
  const {results} = await runGroups(context, rows);
  assert.equal(results[0].status, 'blocked');
  assert.match(results[0].message, /^Legacy report predates shared run: /);
});

test('RunGroups_LegacyAdapters_ReportNumericTiming', async t => {
  const basic = require('./basic.cjs');
  const processes = require('../lan-checks/processes.cjs');
  const {runGroups} = require('./suites.cjs');
  const root = scratch(t);
  const context = {root, directory: path.join(root, 'invocation'), revision: 'a'.repeat(40)};
  fs.mkdirSync(context.directory);
  const runs = adapter => workspace.locations(root).runs(adapter);
  // The parent reads the driver's declared budget to bound the scenario subprocess.
  const scenarios = path.join(root, 'src/godot-game/tests/scenarios');
  fs.mkdirSync(scenarios, {recursive: true});
  fs.writeFileSync(path.join(scenarios, 'mock.cjs'), 'module.exports = {budgetMs: ids => ids.length * 30000};\n');
  const timeouts = {};
  t.mock.method(basic, 'executeBasic', async () => ({results: [], prepared: true}));
  t.mock.method(processes, 'run', async (executable, args, options, timeout) => {
    const tool = args[0];
    timeouts[tool.split('/').slice(-2).join('/')] = timeout;
    if (tool.endsWith('gameplay-checks/check.cjs')) {
      const directory = runs('gameplay-checks', 'recorded');
      fs.mkdirSync(directory, {recursive: true});
      const file = path.join(directory, 'summary.json');
      fs.writeFileSync(file, JSON.stringify({revision: context.revision, status: 'pass', selected: ['core.timed'],
        results: [{id: 'core.timed', status: 'pass', durationMilliseconds: 1234.4}]}));
      return {streamsClosed: true, code: 0, stdout: 'PASS 1/1 selected obligations; ' + path.relative(root, file) + '\n'};
    }
    if (tool.endsWith('asset-pipeline/check.cjs')) {
      const directory = runs('asset-pipeline', 'recorded');
      fs.mkdirSync(directory, {recursive: true});
      fs.writeFileSync(path.join(directory, 'result.json'), JSON.stringify({id: 'source.untimed', revision: context.revision,
        status: 'pass'}));
      return {streamsClosed: true, code: 0, stdout: 'PASS source.untimed ' + path.relative(root, directory) + '\n'};
    }
    const plan = JSON.parse(fs.readFileSync(args[1], 'utf8'));
    fs.writeFileSync(path.join(plan.context.directory, 'scenario.json'), '{}');
    fs.writeFileSync(path.join(plan.context.directory, 'results.json'), JSON.stringify(plan.rows.map(row => ({id: row.id,
      status: 'pass', artifacts: ['scenario.json'], durationMs: 7, launchCount: 2}))));
    return {streamsClosed: true, code: 0, stdout: ''};
  });
  const selected = [
    {id: 'gameplay-checks.core.timed', adapter: 'gameplay-checks', tier: 1, legacyId: 'core.timed'},
    {id: 'asset-pipeline.source.untimed', adapter: 'asset-pipeline', tier: 1, legacyId: 'source.untimed'},
    {id: 'mock.scenario.first', adapter: 'scenario', tier: 1, runGroup: 'mock.scenario', order: 1,
      driver: 'src/godot-game/tests/scenarios/mock.cjs'},
    {id: 'mock.scenario.second', adapter: 'scenario', tier: 1, runGroup: 'mock.scenario', order: 2,
      driver: 'src/godot-game/tests/scenarios/mock.cjs'}
  ];
  const {results, groups} = await runGroups(context, selected);
  assert.deepEqual(outcomes(results), ['pass', 'pass', 'pass', 'pass']);
  for (const result of results) {
    assert(Number.isSafeInteger(result.durationMs) && result.durationMs >= 0, result.id + ' durationMs');
    assert(Number.isSafeInteger(result.launchCount) && result.launchCount >= 0, result.id + ' launchCount');
  }
  const byId = Object.fromEntries(results.map(row => [row.id, row]));
  assert.equal(byId['gameplay-checks.core.timed'].durationMs, 1234);
  assert.equal(byId['gameplay-checks.core.timed'].timing, undefined);
  assert.equal(byId['asset-pipeline.source.untimed'].durationMs, 0);
  assert.equal(byId['asset-pipeline.source.untimed'].timing, 'not-recorded');
  assert.equal(byId['asset-pipeline.source.untimed'].launchRecord, 'not-recorded');
  assert.equal(groups.find(group => group.id === 'mock.scenario').launchCount, 2);
  const {limitMarginMs} = require('./scenario-group.cjs');
  assert.equal(timeouts['game-tests/scenario-group.cjs'], 2 * 30_000 + limitMarginMs);
  assert.equal(timeouts['gameplay-checks/check.cjs'], 70 * 60_000);
});

// A gameplay-checks child's limit covers the deadlines its selected cases carry, so a slow case fails on its own
// deadline before the whole child times out. The expectations come from the live gameplay catalog.
test('ChildLimit_GameplayChecks_CoversSelectedCaseDeadlines', () => {
  const {childLimit, limits, gameplayStartMs} = require('./suites.cjs');
  const {caseDeadlineMs, CaseCommandMs} = require('../gameplay-checks/check.cjs');
  const {loadCatalog} = require('./catalog.cjs');
  const required = require('../gameplay-checks/required-cases.json').cases;
  const repository = path.resolve(__dirname, '../../../..');
  const rows = loadCatalog(repository).cases.filter(row => row.adapter === 'gameplay-checks');
  const headless = rows.filter(row => Number(row.tier) !== 3), rendered = rows.filter(row => Number(row.tier) === 3);
  assert.equal(caseDeadlineMs(required.find(item => item.id === 'core.authority')), CaseCommandMs);
  assert.equal(caseDeadlineMs(required.find(item => item.id === 'rendered.tracer')), 0);
  const plain = required.filter(item => item.implementation === 'csharp');
  const deadlines = headless.map(row => caseDeadlineMs(required.find(item => item.id === row.legacyId)));
  assert.equal(deadlines.length, plain.length);
  assert(deadlines.every(value => value === CaseCommandMs));
  const sum = deadlines.reduce((total, value) => total + value, 0);
  // The headless batch: every plain case at its command limit plus the start margin, never below the base limit.
  assert.equal(childLimit('gameplay-checks', headless), Math.max(limits['gameplay-checks'], sum + gameplayStartMs));
  assert(childLimit('gameplay-checks', headless) >= sum);
  // Rendered rows carry no deadline and keep the base limit; other adapters keep theirs.
  assert.equal(childLimit('gameplay-checks', rendered), limits['gameplay-checks']);
  assert.equal(childLimit('lan-checks', headless), limits['lan-checks']);
});
