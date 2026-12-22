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
