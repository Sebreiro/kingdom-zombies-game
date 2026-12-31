'use strict';

// What the drivers of the saves decide without a game.

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const network = require('../../tools/lan-checks/network.cjs');
const terminal = require('../../tools/lan-checks/terminal.cjs');
const {helpers: native} = require('./survivors-headless.cjs');
const session = require('./persistence-session.cjs');
const {loadCatalog} = require('../../tools/game-tests/catalog.cjs');
const solo = require('./persistence-headless.cjs');
const {readSave, writeSave, unlike, saveRow, runRow, timeText, hashes} = require('./persistence-records.cjs');
const {resumed, sameBattle} = require('./persistence/battle.cjs');
const {listed, removed} = require('./persistence/list.cjs');
const {fiveDawns} = require('./persistence/saves.cjs');
const {waysOut} = require('./persistence/exit.cjs');
const {firstWave, lockedForm, fourParts, silent, clockFits} = require('./persistence/settings.cjs');
const killed = require('./persistence/killed.cjs');
const menuNavigation = require('../../tools/gameplay-checks/menu-navigation.cjs');
const {refused, open} = require('./persistence/compatibility.cjs');
const {counted, onlyHostSaves} = require('./persistence/host.cjs');
const {returned, secondRefused} = require('./persistence/return.cjs');
const {joinedLate, fewer, countsOf} = require('./persistence/join.cjs');
const {helpers: {hiddenNames, hiddenFacts}} = require('./campaign-headless-lan.cjs');
const loss = require('./persistence/loss.cjs');
const {guestTexts, linesFrom, ownRow} = require('./persistence-guests.cjs');
const {entryText, isControlText} = require('../../tools/lan-checks/entry-text.cjs');
const lan = require('./persistence-headless-lan.cjs');
const {again, gone, restart, lose, fill, savesOf} = session;

// A group with one or more running roles whose processes only write down what happens to them.
function group(t, roles, {exit = {code: 0, signal: null}, output = ''} = {}) {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-persistence-drivers-'));
  t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
  const calls = [];
  const state = {directory, runRoot: directory, nonce: 'nonce', port: 4242, peers: []};
  let pid = 100;
  const fakeProcess = (context, role, port, profileRoot) => {
    const peer = {role, pid: ++pid, profile: 'profile-' + role, profileRoot, output,
      directory: path.join(context.directory, role), exit: null};
    fs.mkdirSync(peer.directory);
    fs.writeFileSync(path.join(peer.directory, 'frames.ndjson'),
      JSON.stringify({pid: peer.pid, profile: {PlayerId: peer.profile}}) + '\n');
    return peer;
  };
  const place = peer => path.relative(directory, peer.directory).split(path.sep).join('/');
  const note = (name, peer) => calls.push(name + ' ' + place(peer));
  for (const role of roles) {
    state.peers.push(fakeProcess(state, role, state.port, path.join(directory, 'profiles', role)));
  }
  t.mock.method(network, 'launch', (context, role, port, profileRoot) => {
    assert.deepEqual([context.runRoot, context.nonce, port], [directory, 'nonce', 4242]);
    const peer = fakeProcess(context, role, port, profileRoot);
    note('launch', peer);
    return peer;
  });
  t.mock.method(native, 'endRun', async (given, peer) => note('leave', peer));
  t.mock.method(network, 'stop', async peer => {
    note('quit', peer);
    peer.quitRequested = {};
    if (exit) setTimeout(() => { peer.exit = exit; }, 30);
  });
  t.mock.method(network, 'cleanup', async peer => {
    assert(peer.exit, 'a running process is not cleaned up');
    note('cleanup', peer);
  });
  return {state, calls};
}

test('SavesOf_Role_IsTheFolderInItsProfile', () => {
  const state = {directory: path.join('run', 'group')};
  assert.equal(savesOf(state, 'host'), path.join('run', 'group', 'profiles', 'host', 'saves'));
});

test('Fill_Field_SendsOneTextRequest', async t => {
  const sent = [];
  t.mock.method(network, 'input', async (peer, state, deadline, request) => { sent.push([peer, request]); });
  await fill({}, 'peer', 'Menu/Name', 'Zoë 2');
  assert.deepEqual(sent, [['peer', {action: 'text', control: 'Menu/Name', text: 'Zoë 2'}]]);
});

test('Restart_Twice_KeepsTheProfileAndNumbersTheFolders', async t => {
  const {state, calls} = group(t, ['host', 'guest-1']);
  const [first, guest] = state.peers;
  const second = await restart(state, 'host');
  const third = await restart(state, 'host');
  assert.deepEqual(calls, ['leave host', 'quit host', 'cleanup host', 'launch restart-1/host',
    'leave restart-1/host', 'quit restart-1/host', 'cleanup restart-1/host', 'launch restart-2/host']);
  assert.deepEqual(state.peers, [guest, third]);
  assert.deepEqual(state.launches, [first, second]);
  assert.equal(new Set([first, second, third].map(peer => peer.pid)).size, 3);
  assert.deepEqual([second, third].map(peer => peer.profileRoot), Array(2).fill(path.dirname(savesOf(state, 'host'))));
  assert.equal(first.profileRoot, third.profileRoot);
});

test('Restart_ProcessThatDoesNotEnd_FailsAndStaysAPeer', async t => {
  const {state, calls} = group(t, ['solo'], {exit: null});
  const [peer] = state.peers;
  await assert.rejects(restart(state, 'solo', 60), /RESTART_EXIT solo did not end within 60 ms/);
  assert.deepEqual(calls, ['leave solo', 'quit solo']);
  assert.deepEqual([state.peers, state.launches], [[peer], undefined]);
});

test('Restart_ProcessThatEndsWithAnError_Fails', async t => {
  const {state, calls} = group(t, ['solo'], {exit: {code: 3, signal: null}});
  await assert.rejects(restart(state, 'solo'), /RESTART_EXIT solo \{"code":3/);
  assert(!calls.some(call => call.startsWith('launch')));
  await assert.rejects(restart(state, 'host'), /host does not run/);
});

test('Restart_NativeErrorOfTheEndedProcess_IsNotLost', async t => {
  const {state} = group(t, ['solo'], {output: 'SCRIPT ERROR: broken'});
  await assert.rejects(restart(state, 'solo'), /solo native error SCRIPT ERROR: broken/);
});

test('NativeError_NamedLine_CountsOnceAndEveryOtherOneIsAnError', () => {
  const line = "ERROR: Couldn't create an ENet host.";
  const found = (output, ...expectedErrors) => native.nativeError({role: 'solo', output, expectedErrors});
  assert.equal(native.nativeError({role: 'solo', output: 'Godot Engine\r\n'}), null);
  assert.equal(found('Godot Engine\r\n' + line + '\r\n   at: _create\r\n', line), null);
  assert.equal(found('Godot Engine\r\n' + line + '\n'), 'solo native error ' + line + '\n');
  assert.equal(found([line, line].join('\r\n'), line), 'solo native error ' + line);
  assert.equal(found([line, 'SCRIPT ERROR: broken'].join('\r\n'), line), 'solo native error SCRIPT ERROR: broken');
  assert.equal(found('Godot Engine', line), 'solo never wrote ' + line);
});

test('Lose_KilledProcess_IsNoPeerAndCanStartAgain', async t => {
  const {state, calls} = group(t, ['host', 'guest-1']);
  const [host, guest] = state.peers;
  await assert.rejects(again(state, 'host'), /host still runs/);
  await lose(state, host, 'persistence.case', 'a crash', async (peer, caseId, reason) => {
    calls.push(['kill', peer.role, caseId, reason].join(' '));
    peer.exit = {code: null, signal: 'SIGTERM'};
  });
  assert.deepEqual(calls, ['kill host persistence.case a crash', 'cleanup host']);
  assert.deepEqual([state.peers, state.launches], [[guest], [host]]);
  const next = await again(state, 'host');
  assert.equal(calls.at(-1), 'launch restart-1/host');
  assert.deepEqual(state.peers, [guest, next]);
});

test('Lose_CaseThatNobodyNamed_IsRefused', async t => {
  const {state} = group(t, ['solo']);
  const [peer] = state.peers;
  peer.child = {exitCode: null, signalCode: null, kill() { throw new Error('killed'); }};
  peer.nonce = 'nonce';
  assert.throws(() => terminal.validate({exit: {observedAt: '2'}, streamsClosed: true, pid: 1, nonce: 'nonce',
    role: 'solo', intentionalKill: true, expectedLoss: {caseId: 'no.such.case', reason: 'x', pid: 1, nonce: 'nonce',
      declaredBefore: '1'}}), /TERMINAL_EXPECTED_LOSS/);
  await assert.rejects(lose(state, peer, 'no.such.case', ''), /EXPECTED_TERMINATION_BEFORE_EXIT/);
  assert.deepEqual(state.peers, [peer]);
});

test('Lose_HostAndSecondGuestOfTheLossRows_AreAcceptedAndNobodyElse', () => {
  const record = (role, caseId = 'persistence.headless.lan.loss') => ({nonce: 'n', pid: 7, role, streamsClosed: true,
    exit: {code: null, signal: 'SIGTERM', observedAt: '20'}, intentionalKill: true, cleanupKill: false,
    expectedLoss: {caseId, reason: 'a crash', declaredBefore: '10', pid: 7, nonce: 'n'}});
  for (const role of ['host', 'guest-2']) assert.equal(terminal.validate(record(role)).role, role);
  for (const role of ['guest-1', 'guest-3', 'solo', 'guest1', 'guest2']) {
    assert.throws(() => terminal.validate(record(role)), /TERMINAL_EXPECTED_LOSS/, role);
  }
  for (const role of ['host', 'guest-1', 'guest-2']) {
    assert.throws(() => terminal.validate(record(role), true), /TERMINAL_EXPECTED_LOSS/, 'production ' + role);
  }
  assert.throws(() => terminal.validate({...record('host'), intentionalKill: false}), /TERMINAL_EXPECTED_LOSS/);
  const inWindows = 'persistence.lan.loss';
  for (const role of ['host', 'guest-2']) {
    assert.equal(terminal.validate(record(role, inWindows)).role, role);
    assert.throws(() => terminal.validate(record(role, inWindows), true), /TERMINAL_EXPECTED_LOSS/, 'production ' + role);
  }
  for (const role of ['guest-1', 'guest-3', 'solo']) {
    assert.throws(() => terminal.validate(record(role, inWindows)), /TERMINAL_EXPECTED_LOSS/, role);
  }
  const alone = 'persistence.headless.killed';
  assert.equal(terminal.validate(record('solo', alone)).role, 'solo');
  assert.throws(() => terminal.validate(record('solo', alone), true), /TERMINAL_EXPECTED_LOSS/, 'production');
  for (const role of ['host', 'guest-2', 'constructor']) {
    assert.throws(() => terminal.validate(record(role, alone)), /TERMINAL_EXPECTED_LOSS/, role);
  }
  assert.throws(() => terminal.validate(record('solo')), /TERMINAL_EXPECTED_LOSS/);
  assert.equal(terminal.validate(record('life-guest1', 'network.lifecycle')).role, 'life-guest1');
});

const minute = 60_000;
const drivers = {'persistence.headless': solo, 'persistence.headless.lan': lan};

// Everything that is wrong with the finished rows of the drivers: `required` are the rows of each run group that the
// catalog runs, and `files` are the names of the files in persistence/.
function driverFaults(given, required, files) {
  const faults = [];
  for (const [group, driver] of Object.entries(given)) {
    const ids = Object.keys(driver.cases);
    if (JSON.stringify(ids) !== JSON.stringify(required[group])) faults.push(group + ' has other rows than the catalog');
    for (const id of ids) {
      const allowance = driver.caseAllowanceMs[id];
      if (!Number.isSafeInteger(allowance) || allowance < minute || allowance % 10_000) faults.push(id + ' allowance');
    }
    if (ids.length && !(driver.budgetMs(ids) < 60 * minute)) faults.push(group + ' needs an hour or more');
  }
  const names = Object.values(given).flatMap(driver => driver.active);
  for (const name of new Set(names.filter((entry, index) => names.indexOf(entry) !== index))) {
    faults.push(name + ' has two drivers');
  }
  for (const name of files.filter(entry => !names.includes(entry))) faults.push(name + ' has no driver');
  return faults;
}

const row = (allowanceMs = minute, run = () => 'ran') => ({run, allowanceMs});
const built = (prefix, rows) => ({active: Object.keys(rows), ...solo.helpers.build({prefix, names: Object.keys(rows),
  sessionMs: minute, resetMs: 20_000}, name => rows[name])});

test('Drivers_FinishedRows_AreTheRequiredOnesOfTheCatalog', () => {
  const {cases} = loadCatalog(path.resolve(__dirname, '../../../..'));
  const required = Object.fromEntries(Object.keys(drivers).map(group => [group, cases.filter(entry =>
    entry.runGroup === group && entry.status === 'required').sort((a, b) => a.order - b.order).map(entry => entry.id)]));
  const folder = path.join(__dirname, 'persistence');
  const files = fs.existsSync(folder) ? fs.readdirSync(folder).map(name => path.basename(name, '.cjs')) : [];
  assert.deepEqual(driverFaults(drivers, required, files), []);
  for (const driver of Object.values(drivers)) {
    for (const run of Object.values(driver.cases)) assert.equal(typeof run, 'function');
  }
});

test('Drivers_BrokenRows_AreFound', () => {
  const required = {a: ['a.one', 'a.two'], b: ['b.three']};
  const good = () => ({a: built('a.', {one: row(), two: row(70_000)}), b: built('b.', {three: row()})});
  const files = ['one', 'two', 'three'];
  assert.deepEqual(driverFaults(good(), required, files), []);
  assert.deepEqual(driverFaults(good(), {...required, a: ['a.one']}, files), ['a has other rows than the catalog']);
  assert.deepEqual(driverFaults(good(), required, [...files, 'four']), ['four has no driver']);
  for (const allowance of [50_000, 65_000, undefined]) {
    const wrong = {...good(), b: built('b.', {three: {...row(), allowanceMs: allowance}})};
    assert.equal(driverFaults(wrong, required, files)[0], 'b.three allowance');
  }
  assert.deepEqual(driverFaults({...good(), b: built('b.', {three: row(59 * minute)})}, required, files),
    ['b needs an hour or more']);
  assert.deepEqual(driverFaults({...good(), b: built('b.', {one: row()})}, {...required, b: ['b.one']}, files),
    ['one has two drivers', 'three has no driver']);
});

test('Build_Budget_SumsSessionCasesAndResets', async () => {
  const driver = built('a.', {one: row(), two: row(70_000, async (state, context) => [state.case, context])});
  assert.equal(driver.budgetMs(['a.one', 'a.two']), minute + minute + 70_000 + 2 * 20_000);
  assert.throws(() => driver.budgetMs([]), /^Error: HEADLESS_BUDGET_SELECTION$/);
  assert.throws(() => driver.budgetMs(['a.three']), /^Error: HEADLESS_BUDGET_CASE a\.three$/);
  assert.deepEqual(await driver.cases['a.two']({}, 'context'), ['a.two', 'context']);
});

test('Drivers_Contract_IsTheOneOfTheRunner', () => {
  assert.deepEqual([solo.sessionAllowanceMs, solo.resetAllowanceMs, solo.roles], [60_000, 20_000, ['solo', 'guest-1']]);
  assert.deepEqual([lan.sessionAllowanceMs, lan.resetAllowanceMs, lan.roles],
    [120_000, 40_000, ['host', 'guest-1', 'guest-2', 'guest-3']]);
  for (const driver of Object.values(drivers)) {
    for (const name of ['open', 'reset', 'close', 'budgetMs']) assert.equal(typeof driver[name], 'function', name);
    assert(driver.endFiles.length > 0 && driver.endFiles.every(entry => entry instanceof RegExp));
  }
});

const header = {format: 1, compatibility: 1, release: '0.1.0', runId: 'a'.repeat(32), runName: "Ann's \u5e9f camp",
  kind: 'manual', sequence: 7, day: 2, night: true, result: 'in-progress', savedAt: 1_790_000_000};

function folder(t) {
  const made = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-saves-'));
  t.after(() => fs.rmSync(made, {recursive: true, force: true}));
  return made;
}

test('WriteSave_FactsAndRun_ComeBackFromReadSave', t => {
  const file = path.join(folder(t), 'save');
  const body = {run: {Elapsed: 12, Name: 'one "quoted" name'}, documents: {}};
  fs.writeFileSync(file, writeSave(header, body));
  const read = readSave(file);
  assert.deepEqual(read.body, body);
  assert.deepEqual({...read.header, bodyLength: 0, bodyLimit: 0, bodySha256: ''},
    {...header, bodyLength: 0, bodyLimit: 0, bodySha256: ''});
  assert.equal(read.header.bodyLimit, Buffer.byteLength(JSON.stringify(body)));
  assert.equal(unlike(file), null);
});

test('ReadSave_ChangedOrCutFile_NamesTheWrongPart', t => {
  const file = path.join(folder(t), 'save');
  const whole = writeSave(header, {run: {Elapsed: 12}});
  const changed = at => {
    const bytes = Buffer.from(whole);
    bytes[at < 0 ? bytes.length + at : at] ^= 1;
    return bytes;
  };
  for (const [bytes, part] of [[changed(0), /SAVE_MARK/], [changed(20), /SAVE_HEADER/], [changed(-1), /SAVE_BODY/],
    [whole.subarray(0, -1), /SAVE_LENGTH/], [Buffer.alloc(0), /SAVE_MARK/]]) {
    fs.writeFileSync(file, bytes);
    assert.throws(() => readSave(file), part);
  }
});

test('Unlike_FileWithOtherSpacing_NamesTheBody', t => {
  const file = path.join(folder(t), 'save');
  const zlib = require('node:zlib');
  const crypto = require('node:crypto');
  const digest = bytes => crypto.createHash('sha256').update(bytes).digest();
  const packed = zlib.gzipSync('{"run": 1}');
  const text = Buffer.from(JSON.stringify({...header, bodyLength: packed.length, bodyLimit: 10,
    bodySha256: digest(packed).toString('hex')}));
  const length = Buffer.alloc(4);
  length.writeUInt32LE(text.length);
  fs.writeFileSync(file, Buffer.concat([Buffer.from('KZSAVE01'), length, text, digest(text), packed]));
  assert.equal(unlike(file), 'body');
});

test('Rows_Header_TellTheSixFacts', () => {
  assert.equal(saveRow(header), 'Manual save · Day 2 night | ' + timeText(header.savedAt)
    + " | Ann's \u5e9f camp · In progress · Compatible");
  assert.equal(saveRow({...header, kind: 'dawn', result: 'victory'}, 'Damaged'), 'Autosave · Day 2 | '
    + timeText(header.savedAt) + " | Ann's \u5e9f camp · Victory · Damaged");
  assert.equal(runRow(header, 1), "Ann's \u5e9f camp |  | Day 2 · 1 save · " + timeText(header.savedAt));
  assert.match(timeText(header.savedAt), /^2026-09-2[12] \d\d:\d\d$/);
});

function loaded() {
  const save = {header, body: {run: {Elapsed: 3000, Population: {Leases: [{BindingId: 'local', SurvivorId: 's1'}],
    Survivors: [{Id: 's1', Position: -8000, Health: 90}]}}}};
  const first = {persistence: {RunId: header.runId}, hud: {Health: 90}, survivors: {control: 's1',
    World: {Elapsed: 3010, Actors: [{Id: 's1', X: -8000}]}}};
  return {save, first};
}

test('Resumed_SavedMoment_PassesAndEachOtherOneIsNamed', () => {
  assert.equal(resumed(loaded()), null);
  for (const [spoil, fault] of [[row => { row.first.survivors.World.Elapsed = 2999; }, /time/],
    [row => { row.first.survivors.World.Elapsed = 4001; }, /time/], [row => { row.first.hud.Health = 91; }, /health/],
    [row => { row.first.survivors.World.Actors[0].X = 0; }, /stands/],
    [row => { row.first.persistence.RunId = 'b'; }, /run/],
    [row => { row.save.body.run.Population.Survivors = []; }, /no own survivor/]]) {
    const row = loaded();
    spoil(row);
    assert.match(resumed(row), fault);
  }
  assert.match(resumed({}), /no own survivor/);
});

function fight() {
  const body = (Elapsed, X) => ({run: {SessionId: 'one', Revision: Elapsed, Elapsed,
    Participants: [{ActorId: 'a', Label: 'x', Position: 1}], World: {Hostiles: [{Id: 'z1', X}]},
    Population: {Survivors: [{Id: 's1', Health: 80}], Leases: [{SessionId: 'one'}]}, Inventory: {Items: []},
    Camp: {Sites: {main: 900}, People: []}, Campaign: {Waves: [], Zombies: [{Id: 'z1'}], Outcome: {DefeatAt: null}},
    Loot: {Deaths: [{SurvivorId: 'z0'}]}, Intents: [{Sequence: 1}]}});
  const came = body(6000, 40);
  Object.assign(came.run, {SessionId: 'two', Revision: 1, Intents: [{Sequence: 2}]});
  Object.assign(came.run.Participants[0], {ActorId: 'b', Label: 'y'});
  came.run.Population.Leases[0].SessionId = 'two';
  return {saved: body(1000, 90), went: body(6000, 40), came, wounded: {zombies: ['z1'], people: ['s1']}, span: 5000};
}

test('SameBattle_SameWorld_PassesAndEachDifferenceIsNamed', () => {
  assert.equal(sameBattle(fight()), null, 'only the session and the player differ');
  for (const [spoil, fault] of [
    [row => { row.came.run.Population.Survivors[0].Health = 81; }, /Survivors\.0\.Health is 80 and 81/],
    [row => { row.came.run.World.Hostiles[0].X = 41; }, /Hostiles\.0\.X/],
    [row => { row.came.run.Camp.Sites.main = 899; }, /Sites\.main/],
    [row => { row.came.run.Inventory.Items.push({Id: 1}); }, /Items\.0/],
    [row => { row.came.run.Participants[0].Position = 2; }, /Position/],
    [row => { row.came.run.Elapsed = 6001; }, /Elapsed/]]) {
    const row = fight();
    spoil(row);
    assert.match(sameBattle(row), fault);
  }
});

test('SameBattle_NoBattle_IsRefused', () => {
  for (const [spoil, fault] of [[row => { row.wounded.zombies = []; }, /no wounded zombies/],
    [row => { row.wounded.people = []; }, /no wounded people/],
    [row => { row.saved.run.Loot.Deaths = []; }, /no corpse/],
    [row => { row.saved.run.World.Hostiles = []; }, /saved is not a whole battle/],
    [row => { delete row.came; }, /came is not a whole battle/],
    [row => { row.saved.run.World = row.went.run.World; }, /nothing happened/],
    [row => { row.went.run.Elapsed = 5999; }, /did not take the steps/]]) {
    const row = fight();
    spoil(row);
    assert.match(sameBattle(row), fault);
  }
});

test('Listed_Rows_PassInTheirOrderAndNothingElse', () => {
  const row = (Sequence, more = {}) => ({RunId: 'a', Sequence, Run: 'r', Row: 'w' + Sequence, Loadable: true,
    Reason: 'None', Message: '', ...more});
  const expected = [row(2), row(1)];
  assert.equal(listed({rows: [row(2), row(1)], expected}), null);
  for (const [rows, fault] of [[[row(1), row(2)], /Sequence/], [[row(2)], /1 rows/], [[], /no row/],
    [[row(2), row(1, {Loadable: false})], /Loadable/], [[row(2), row(1, {Message: undefined})], /has no Message/]]) {
    assert.match(listed({rows, expected}), fault);
  }
  assert.match(listed({rows: expected, expected: []}), /no row/);
});

test('Removed_NamedFiles_AreGoneAndTheRestIsUntouched', t => {
  const before = {a: '1', b: '2', c: '3'};
  assert.equal(removed({before, after: {b: '2', c: '3'}, gone: ['a']}), null);
  for (const [after, gone, fault] of [[{b: '2'}, ['a'], /c is gone too/], [before, ['a'], /a is still there/],
    [{b: '9', c: '3'}, ['a'], /b has changed/], [{...before, d: '4'}, [], /d has changed/], [{}, ['x'], /x was not/]]) {
    assert.match(removed({before, after, gone}), fault);
  }
  assert.match(removed({before: {}, after: {}, gone: []}), /no file/);
  assert.deepEqual(hashes(path.join(folder(t), 'none')), {});
});

function week() {
  const name = (number, kind) => String(number).padStart(8, '0') + '-' + kind + '.kzsave';
  const dawns = [2, 4, 5, 6, 7].map((number, index) => ({day: index + 2, at: (index + 1) * 120_000,
    shown: (index + 1) * 120_000 + 40, saved: (index + 1) * 120_000 + 40, name: name(number, 'dawn')}));
  const manuals = {[name(1, 'manual')]: 'one', [name(3, 'manual')]: 'two'};
  const files = {...manuals, ...Object.fromEntries(dawns.slice(-3).map(dawn => [dawn.name, 'sum']))};
  const hold = {pressed: 220_000, released: 242_000, busy: 'Saving in progress. Try again in a moment.',
    order: [name(3, 'manual'), name(4, 'dawn')]};
  return {dawns, manuals, files, hold};
}

test('FiveDawns_ThreeAutosavesAndBothManual_PassAndEachOtherRecordIsNamed', () => {
  assert.equal(fiveDawns(week()), null);
  for (const [spoil, fault] of [
    [row => { row.files['00000004-dawn.kzsave'] = 'sum'; }, /the folder has .*00000004-dawn/],
    [row => { row.files['save.tmp'] = 'sum'; }, /the folder has .*save\.tmp/],
    [row => { delete row.files['00000001-manual.kzsave']; }, /the folder has/],
    [row => { row.files['00000001-manual.kzsave'] = 'other'; }, /00000001-manual\.kzsave has changed/],
    [row => { row.dawns[1].saved += 4000; }, /dawn 2 has the time 244040 and not 240040/],
    [row => { row.dawns[1].shown = row.dawns[1].saved = 239_999; }, /dawn 2 was seen at 239999/],
    [row => { row.dawns[2].day = 3; }, /dawn 3 has day 3/],
    [row => { delete row.dawns[0].shown; }, /dawn 1 has no whole record/],
    [row => { row.dawns.pop(); }, /there are 4 dawns/],
    [row => { delete row.hold; }, /no save was held/],
    [row => { row.hold.released = row.hold.pressed + 999; }, /the clock stood/],
    [row => { row.hold.busy = 'Saving'; }, /the second press showed Saving/],
    [row => { row.hold.order.reverse(); }, /the held saves came as/],
    [row => { row.manuals = {}; }, /there are 0 manual saves/]]) {
    const row = week();
    spoil(row);
    assert.match(fiveDawns(row), fault);
  }
  assert.match(fiveDawns({}), /there are undefined dawns/);
});

// A whole row of ways out: one save behind another with a guest, one Retry, a closed window and two defeats.
function waysOutSample() {
  const row = (State, Type, Progress, menu = {}) => ({persistence: {Exit: {State}, Save: {Type, Progress}},
    runMenu: {Open: State === 'Saving', Page: 'Saving', Role: 'Host', ...menu}});
  const rows = () => [row('Idle', null, 'Idle'), row('Saving', 'Manual', 'Saving'), row('Saving', 'Exit', 'Saving'),
    row('Leaving', 'Exit', 'Done'), row('Done', null, 'Idle')];
  const other = {'b/00000001-exit.kzsave': 'another run'};
  const old = {...other, 'a/00000001-manual.kzsave': 'one', 'a/00000002-exit.kzsave': 'two'};
  const left = {...other, 'a/00000001-manual.kzsave': 'one', 'a/00000003-exit.kzsave': 'three'};
  const way = name => ({name, runId: 'a', role: 'Host', rows: rows(), before: {...old}, after: {...left}});
  const look = (held, saved, now) => ({held, saved, now, state: 'Saving', kind: 'Exit', guest: !saved, clock: now});
  const failure = () => ({reason: 'Folder', ran: 1000, taken: true, before: {...old}, after: {...old}});
  const defeat = name => ({way: name, before: {...left}, after: {...left}});
  return {ways: [way('leave'), way('retry')], failures: [failure(), failure()], closed: {...way('window'), later: 2000},
    held: {rows: rows(), looks: [look(true, false, 0), look(true, false, 1000), look(false, false, 1020),
      look(false, true, 1040)]}, defeats: [defeat('a held save'), defeat('a closed window')]};
}

test('WaysOut_EveryWayInItsOrder_PassesAndEachOtherRecordIsNamed', () => {
  assert.equal(waysOut(waysOutSample()), null);
  const second = waysOutSample();
  second.closed.rows[0].persistence.Exit.State = 'Done';
  assert.equal(waysOut(second), null, 'the end of the way out before still stands in the first record');
  for (const [spoil, fault] of [
    [row => { row.closed.rows = row.closed.rows.slice(4); }, /window shows no save and no end/],
    [row => { row.ways[0].rows[2].persistence.Exit.State = 'Leaving'; }, /leave closed the run before its save/],
    [row => { row.ways[1].rows[1].persistence.Exit.State = 'Done'; }, /retry closed the run before its save/],
    [row => { row.ways[0].rows[3].persistence.Save.Progress = 'Failed'; }, /leave closed the run before its save/],
    [row => { row.closed.after['a/00000002-exit.kzsave'] = 'two'; }, /window left 2 exit saves/],
    [row => { row.closed.after = {...row.closed.before}; }, /window wrote no new exit save/],
    [row => { row.closed.rows[1].runMenu.Role = 'Guest'; }, /window named the role Guest and not Host/],
    [row => { for (const {runMenu} of row.closed.rows) runMenu.Open = false; }, /window never showed the page/],
    [row => { row.closed.later = 0; }, /saved no later moment/],
    [row => { row.ways[0].after['a/00000001-manual.kzsave'] = 'other'; }, /leave changed a\/00000001-manual/],
    [row => { delete row.ways[0].after['b/00000001-exit.kzsave']; }, /leave changed b\/00000001-exit/],
    [row => { row.ways[0].added = 1; }, /leave added 0 other saves/],
    [row => { row.held.looks[2].guest = false; }, /the guest was gone before the exit save was complete/],
    [row => { row.held.rows[1].persistence.Save.Type = 'Exit'; }, /never waited behind the manual save/],
    [row => { row.held.looks[1].now = 999; }, /the exit save was not held/],
    [row => { row.held.looks[1].saved = true; }, /went on its way while its save was held/],
    [row => { row.held.looks[1].state = 'Leaving'; }, /went on its way while its save was held/],
    [row => { row.held.looks[1].clock = 0; }, /the clock of the guest stood/],
    [row => { row.held.looks.pop(); }, /no look saw the exit save/],
    [row => { row.failures[1].reason = 'None'; }, /a failed save has no reason/],
    [row => { row.failures[1].ran = 999; }, /the clock stood while the choices showed/],
    [row => { row.failures[0].taken = false; }, /the port was closed/],
    [row => { row.failures[0].after = {}; }, /a failed save changed the folder/],
    [row => { row.defeats[1].after['a/00000004-exit.kzsave'] = 'four'; }, /a closed window wrote a\/00000004-exit/],
    [row => { row.defeats.pop(); }, /there are 1 defeats/],
    [row => { row.failures = []; }, /no save failed/],
    [row => { delete row.closed; }, /no window was closed/],
    [row => { delete row.held; }, /no save was held/],
    [row => { row.ways = []; }, /there is no full way out/]]) {
    const row = waysOutSample();
    spoil(row);
    assert.match(waysOut(row) ?? 'null', fault);
  }
});

test('Gone_ProcessThatWasAskedToEnd_IsNoPeerWithoutANewStart', async t => {
  const {state, calls} = group(t, ['solo', 'guest-1']);
  const [host, guest] = state.peers;
  await assert.rejects(gone(state, guest, 60), /RESTART_EXIT guest-1 did not end within 60 ms/);
  guest.exit = {code: 0, signal: null};
  await gone(state, guest);
  assert.deepEqual([calls, state.peers, state.launches], [['cleanup guest-1'], [host], [guest]]);
});

// A game that only shows a Load screen with one run of two saves, the newer one selected, and writes a record every few
// milliseconds. `form` is what the settings say after a press on Load.
function loadScreen(t, form = {Locked: true, CanStart: true}) {
  const runId = 'b'.repeat(32);
  const directory = folder(t);
  const peer = {role: 'solo', directory, exit: null, error: null};
  const presses = [];
  let frame = 0;
  let sequence = 2;
  let screen = 'Load';
  const record = () => ({frame: ++frame, ready: screen === 'World',
    survivors: screen === 'World' ? {World: {Elapsed: 1}} : null, persistence: {Screen: screen,
      RunId: screen === 'World' ? runId : null, Setup: screen === 'Setup' ? form : null,
      Load: screen === 'Load' ? {Runs: 1, Saves: 2, Selected: {RunId: runId, Sequence: sequence}} : null}});
  const write = () => fs.appendFileSync(path.join(directory, 'frames.ndjson'), JSON.stringify(record()) + '\n');
  write();
  const timer = setInterval(write, 5);
  t.after(() => clearInterval(timer));
  const {keys} = session;
  t.mock.method(network, 'key', async (given, state, deadline, code, pressed) => {
    if (pressed && code === keys.down) sequence = 1;
    if (pressed && code === 4194320) sequence = 2;
  });
  t.mock.method(network, 'activate', async (given, state, deadline, control) => {
    presses.push(control + ' ' + sequence);
    screen = control === 'Setup/Start' ? 'World' : 'Setup';
  });
  return {state: {peers: [peer]}, peer, runId, presses};
}

test('LoadRun_NamedSave_PressesLoadAndStartOnce', async t => {
  for (const [hosted, sequence, button] of [[false, 1, 'Load/Solo'], [true, 2, 'Load/Hosted'],
    [undefined, 1, 'Load/Solo']]) {
    const {state, peer, runId, presses} = loadScreen(t);
    const first = await session.loadRun(state, peer, {hosted, runId, sequence});
    assert.deepEqual(presses, [button + ' ' + sequence, 'Setup/Start ' + sequence]);
    assert.deepEqual([first.ready, first.persistence.RunId], [true, runId]);
    t.mock.restoreAll();
  }
});

test('LoadRun_FormThatIsNotLocked_IsAnError', async t => {
  for (const form of [{Locked: false, CanStart: true}, {Locked: true, CanStart: false}]) {
    const {state, peer, runId, presses} = loadScreen(t, form);
    await assert.rejects(session.loadRun(state, peer, {runId, sequence: 2}), /^Error: LOAD_RUN_FORM /);
    assert.deepEqual(presses, ['Load/Solo 2']);
    t.mock.restoreAll();
  }
});

test('LoadRun_NoNamedSave_IsAnErrorBeforeAnyPress', async t => {
  const {state, peer, runId, presses} = loadScreen(t);
  for (const save of [undefined, {}, {runId}, {sequence: 1}, {runId: '', sequence: 1}, {runId, sequence: '1'}]) {
    await assert.rejects(session.loadRun(state, peer, save), /^Error: LOAD_RUN_SAVE /);
  }
  assert.deepEqual(presses, []);
});

const sixValues = {StartNight: '4', DayLength: '10', NightLength: '5', StageDays: '3', NightWaves: '10',
  RetaliationWaves: '100'};

test('FirstWave_ChosenNight_PassesAndEachOtherRunIsNamed', () => {
  const portals = [{Id: 'left', X: -9, DestroyedAt: null}, {Id: 'right', X: 9, DestroyedAt: null}];
  const wave = (day, side, at) => ({Id: 'wave.regular.' + day + '.' + side, Kind: 'Regular', SourceId: side,
    TriggeredAt: at, Inputs: {Count: 1, Stage: 0, WindowMs: 90_000}});
  const night = day => ({day, firstNight: 4, nightfall: day * 1000, from: day * 1000 - 100, to: day * 1000 + 100,
    expected: {Count: 1, Stage: 0, WindowMs: 90_000}, portals,
    waves: day < 4 ? [] : ['left', 'right'].map(side => wave(day, side, day * 1000))});
  const good = () => ({firstNight: 4, nights: [1, 2, 3, 4].map(night),
    zombies: ['left', 'right'].map(side => ({Id: 'zombie-' + side, WaveId: 'wave.regular.4.' + side}))});
  assert.equal(firstWave(good()), null);
  const bad = change => { const sample = good(); change(sample); return firstWave(sample); };
  assert.equal(bad(run => { run.nights[2].waves = [wave(3, 'left', 3000)]; }), 'night 3 has wave.regular.3.left');
  assert.equal(bad(run => { run.nights[3].waves = []; }), 'night 4 has 0 waves at left');
  assert.equal(bad(run => { run.nights.splice(2, 1); }), 'the nights are 1,2,4 and not 1,2,3,4');
  assert.equal(bad(run => { run.nights[1].to = 1990; }), 'seen from 1900 to 1990, without night 2');
  assert.equal(bad(run => { run.nights[2].firstNight = 2; }), 'night 3 is judged for a first wave in night 2');
  assert.equal(bad(run => { run.zombies.push({Id: 'zombie-3', WaveId: 'wave.regular.4.left'}); }),
    'wave.regular.4.left has 2 zombies');
  assert.equal(bad(run => { run.zombies.push({Id: 'zombie-3', WaveId: 'wave.regular.3.left'}); }),
    'zombie-3 came with wave.regular.3.left');
  assert.equal(bad(run => { run.zombies = []; }), 'sample.zombies is empty');
});

test('LockedForm_SavedValues_PassAndEachOtherFormIsNamed', () => {
  const save = {header: {runName: 'Case camp'}, body: {settings: {startNight: 4, daySeconds: 600, nightSeconds: 300,
    stageDays: 3, nightWavePercent: 10, retaliationPercent: 100}}};
  const setup = {Locked: true, CanStart: true, Name: 'Case camp', Values: sixValues};
  assert.equal(lockedForm({setup, save}), null);
  assert.equal(lockedForm({setup: {...setup, Values: {...sixValues, DayLength: '5'}}, save}),
    'DayLength is 5 and not 10');
  assert.equal(lockedForm({setup: {...setup, Locked: false}, save}), 'the form is not locked');
  assert.equal(lockedForm({setup: {...setup, CanStart: false}, save}), 'the save cannot start');
  assert.equal(lockedForm({setup: {...setup, Name: 'Other'}, save}), 'the name is Other');
  assert.equal(lockedForm({setup: {...setup, Values: {}}, save}), 'sample.setup.Values.StartNight is missing');
});

test('FourParts_FileFieldValueReason_PassAndAFolderIsRefused', () => {
  const wanted = {file: 'time.json', field: 'daylightSeconds', label: 'daylightSeconds', value: 'five',
    reason: 'config.reason.number', text: 'Must be a number.'};
  const roots = ['D:\\runs\\one'];
  const side = ['File: time.json', 'Field: daylightSeconds', 'Value: five', 'Reason: Must be a number.', 'A note.'];
  const errors = [{File: 'time.json', Field: 'daylightSeconds', Value: 'five', Reason: 'config.reason.number'}];
  const good = {side, errors, roots, wanted};
  assert.equal(fourParts(good), null);
  assert.match(fourParts({...good, side: ['File: D:/runs/one/time.json', ...side.slice(1)]}),
    /^the text shows the path/);
  assert.match(fourParts({...good, side: [...side, 'See /home/me/time.json']}), /^the text shows the path/);
  assert.equal(fourParts({...good, side: side.slice(0, 3)}),
    'line 3 is undefined and not Reason: Must be a number.');
  assert.equal(fourParts({...good, errors: [{...errors[0], Value: 'six'}]}),
    'the error is time.json | daylightSeconds | six | config.reason.number and not '
    + 'time.json | daylightSeconds | five | config.reason.number');
  assert.equal(fourParts({...good, errors: []}), 'sample.errors is empty');
});

test('Silent_NoSession_PassesAndAnAnnouncedOneIsRefused', () => {
  const other = {Port: 9, SessionName: 'Another camp'};
  const heard = (nowMilliseconds, ...discoveryRows) => ({nowMilliseconds, ready: false, discoveryRows});
  const good = [heard(0, other), heard(1000), heard(2500, other)];
  const judge = rows => silent({port: 7, ms: 2500, rows});
  assert.equal(judge(good), null);
  assert.equal(judge([good[0], heard(1000, other, {Port: 7, SessionName: 'Case camp'}), good[2]]),
    'the session Case camp is announced');
  assert.equal(judge(good.slice(0, 2)), 'heard only for 1000 ms');
  assert.equal(judge([good[0], {...good[1], ready: true}, good[2]]), 'a run opened');
  assert.equal(judge([]), 'sample.rows is empty');
});

test('ClockFits_LengthsOfTheSave_PassAndThoseOfTheFileDoNot', () => {
  const sample = {elapsed: 3_400_000, dayMs: 600_000, nightMs: 300_000, clock: {Day: 4, Night: true}};
  assert.equal(clockFits(sample), null);
  assert.equal(clockFits({...sample, dayMs: 300_000}), 'day 4 night and not 6 night');
  assert.equal(clockFits({...sample, clock: {Day: 4, Night: false}}), 'day 4 and not 4 night');
});

// Changes one copy of a good sample and judges it.
const changed = (judge, good) => change => {
  const sample = structuredClone(good);
  change(sample);
  return judge(sample);
};

test('Refused_OtherContent_PassesAndEachLeakIsNamed', () => {
  const text = 'The host has different game content. Use the same game build as the host.';
  const good = {row: {State: 'Content', texts: ['Case camp', 'Incompatible: other game content']},
    screen: {Feedback: text, CanJoin: false}, end: {Reason: 'Content', HostProtocol: 11, HostRelease: '0.1.0'},
    after: {Feedback: text, Focused: 'Address'}, frames: 100, got: 0, hosts: [1],
    noted: ['admission-rejected:content']};
  assert.equal(refused(good), null);
  const bad = changed(refused, good);
  assert.equal(bad(sample => { sample.row.State = 'Release'; }), 'the list says Release');
  assert.equal(bad(sample => { sample.row.texts.pop(); }), 'the row reads Case camp');
  assert.equal(bad(sample => { sample.screen.CanJoin = true; }), 'Join session works');
  assert.equal(bad(sample => { sample.end.Reason = 'Release'; }), 'the join ended with Release of version 11');
  assert.equal(bad(sample => { sample.end.HostProtocol = 10; }), 'the join ended with Content of version 10');
  assert.equal(bad(sample => { sample.after.Feedback = 'Failed.'; }), 'after the join the player reads Failed.');
  assert.equal(bad(sample => { sample.after.Focused = 'Cancel'; }), 'after the join the focus is on Cancel');
  assert.equal(bad(sample => { sample.got = 1; }), '1 records of the guest have a part of the run');
  assert.equal(bad(sample => { sample.frames = 0; }), 'no record of the guest was read');
  assert.equal(bad(sample => { sample.hosts.push(2); }), 'the host had 2 players');
  assert.equal(bad(sample => { sample.noted = ['admission-rejected:release']; }),
    'the host did not note the part that differs');
});

test('Open_FiveFactsOfASession_PassAndEachOtherOneIsNamed', () => {
  const good = {row: {Name: 'Case camp', Host: 'Host', Address: '10.0.0.2', Players: 1, Limit: 4, State: '',
    texts: ['Case camp', 'Host: Host · 10.0.0.2:4242', '1/4 players · In progress', 'Can join']},
  screen: {CanJoin: true, Whole: true}, name: 'Case camp', host: 'Host'};
  assert.equal(open(good), null);
  const bad = changed(open, good);
  assert.equal(bad(sample => { sample.row.State = 'Content'; }), 'the list says Content');
  assert.equal(bad(sample => { sample.row.Name = 'Other'; }), 'the row names Other of Host');
  assert.equal(bad(sample => { sample.row.Limit = 3; }), 'the row counts 1 of 3');
  assert.equal(bad(sample => { sample.row.texts[1] = 'Host'; }), 'line 2 reads Host');
  assert.equal(bad(sample => { sample.row.texts[2] = '1/4 players'; }), 'line 3 reads 1/4 players');
  assert.equal(bad(sample => { sample.screen.Whole = false; }), 'a text of the list is cut');
  assert.equal(bad(sample => { sample.screen.CanJoin = false; }), 'Join session is off');
});

test('Counted_OneThreeAndFour_PassAndEachWrongRowIsNamed', () => {
  const look = (Players, State, last, CanJoin) => ({Players, Limit: 4, State, CanJoin,
    texts: ['Case camp', Players + '/4 players · In progress', last]});
  const good = {looks: [look(1, '', 'Can join', true), look(3, '', 'Can join', true), look(4, 'Full', 'Full', false)]};
  assert.equal(counted(good), null);
  const bad = changed(counted, good);
  assert.equal(bad(sample => { sample.looks.splice(1, 1); }), 'the list counted 1,4');
  assert.equal(bad(sample => { sample.looks[2].State = ''; }),
    '4 players say open: Case camp | 4/4 players · In progress | Full');
  assert.equal(bad(sample => { sample.looks[2].CanJoin = true; }), 'Join session is on with 4 players');
  assert.equal(bad(sample => { sample.looks[0].CanJoin = false; }), 'Join session is off with 1 players');
  assert.equal(bad(sample => { sample.looks[1].texts[1] = '2/4 players · In progress'; }),
    'the row reads Case camp | 2/4 players · In progress | Can join');
});

test('OnlyHostSaves_OneNewFile_PassesAndEachOtherChangeIsNamed', () => {
  const clock = (role, walked) => ({role, from: 1000, to: 1100, walked});
  const good = {start: {'run/00000001-exit.kzsave': 'a'}, before: {'run/00000001-exit.kzsave': 'a'},
    after: {'run/00000001-exit.kzsave': 'a', 'run/00000002-manual.kzsave': 'b'}, added: 'run/00000002-manual.kzsave',
    entries: ['Resume', 'Sound', 'Picture', 'Controls', 'Leave', 'Quit'], refused: 6,
    clocks: [clock('host', 0), clock('guest-1', 40), clock('guest-2', 40), clock('guest-3', 40)]};
  assert.equal(onlyHostSaves(good), null);
  const bad = changed(onlyHostSaves, good);
  assert.equal(bad(sample => { sample.refused = 5; }), 'the host refused 5 crafted requests');
  assert.equal(bad(sample => { sample.before['run/00000003-manual.kzsave'] = 'c'; }),
    'the save folder changed before the host saved');
  assert.equal(bad(sample => { sample.entries.splice(1, 0, 'Save'); }),
    'the menu of a guest has Resume,Save,Sound,Picture,Controls,Leave,Quit');
  assert.equal(bad(sample => { sample.after['run/00000001-exit.kzsave'] = 'z'; }),
    'the save of the host changed run/00000001-exit.kzsave');
  assert.equal(bad(sample => { sample.after['run/00000003-manual.kzsave'] = 'c'; }), 'the host added '
    + 'run/00000002-manual.kzsave,run/00000003-manual.kzsave and not run/00000002-manual.kzsave');
  assert.equal(bad(sample => { sample.clocks[2].to = 1000; }), 'the clock of guest-2 stood');
  assert.equal(bad(sample => { sample.clocks[3].walked = 0; }), 'guest-3 did not walk');
  assert.equal(bad(sample => { sample.clocks.pop(); }), 'there are 3 clocks');
});

const roles = ['host', 'guest-1', 'guest-2', 'guest-3'];
const holding = (role, entry = 'Returned') => ({role, survivor: 'survivor-0' + (roles.indexOf(role) + 1),
  items: [10 + roles.indexOf(role), 20 + roles.indexOf(role)], entry, shown: 'You are back.', wanted: 'You are back.'});

test('Returned_SameSurvivorAndItems_PassAndEachLossIsNamed', () => {
  const away = () => ({records: 30, roles: ['Laborer'], driven: 0});
  const good = {before: roles.map(role => ({...holding(role, role === 'host' ? '' : 'Assigned'), shown: '',
    wanted: ''})), returns: [1, 2, 3].map(() => ({...holding('guest-1'), away: away(), name: 'Ann', own: [],
    others: ['host', 'guest-2', 'guest-3'].map(role => ({role, heard: ['Ann left', 'Ann joined']}))})),
  after: roles.map(role => holding(role))};
  assert.equal(returned(good), null);
  const bad = changed(returned, good);
  assert.equal(bad(sample => { sample.before[2].survivor = 'survivor-01'; }),
    'the four players do not have four survivors');
  assert.equal(bad(sample => { sample.before[0].entry = 'Assigned'; }),
    'the players came in first as Assigned,Assigned,Assigned,Assigned');
  assert.equal(bad(sample => { sample.returns.pop(); }), 'there are 2 returns');
  assert.equal(bad(sample => { sample.returns[1].survivor = 'survivor-05'; }),
    'guest-1 got survivor-05 and not survivor-02');
  assert.equal(bad(sample => { sample.returns[2].items = [11]; }), 'guest-1 has the items 11 and not 11,21');
  assert.equal(bad(sample => { sample.returns[0].entry = 'Assigned'; }), 'guest-1 came in as Assigned');
  assert.equal(bad(sample => { sample.returns[0].away.records = 0; }), 'the host has no record of absence 1');
  assert.equal(bad(sample => { sample.returns[1].away.roles.push('Defender'); }),
    'the survivor changed its role in absence 2: Laborer,Defender');
  assert.equal(bad(sample => { sample.returns[2].away.driven = 1; }),
    'somebody controlled the free survivor in absence 3');
  assert.equal(bad(sample => { sample.returns[0].others[1].heard = ['Ann joined']; }),
    'guest-2 read "Ann joined" and not "Ann left", "Ann joined"');
  assert.equal(bad(sample => { sample.returns[1].others[0].heard.reverse(); }),
    'host read "Ann joined", "Ann left" and not "Ann left", "Ann joined"');
  assert.equal(bad(sample => { sample.returns[2].own = ['Ann joined']; }), 'guest-1 read "Ann joined" about itself');
  assert.equal(bad(sample => { sample.returns[2].others.pop(); }), '2 players could read about guest-1');
  assert.equal(bad(sample => { sample.after[0].entry = ''; }), 'host came in as nobody');
  assert.equal(bad(sample => { sample.after[3].shown = 'You now control Survivor 4.'; }),
    'guest-3 reads "You now control Survivor 4." and not "You are back."');
  assert.equal(bad(sample => { Object.assign(sample.after[3], {shown: '', wanted: ''}); }),
    'guest-3 reads "" and not ""');
  assert.equal(bad(sample => { sample.after.pop(); }), 'after the load there are host,guest-1,guest-2');
});

const watchingRow = role => ({role, entry: 'Waiting', shown: 'No free survivor. You are spectating.', visible: true,
  canRespawn: false, control: '', camera: 0, main: 0});

test('JoinedLate_GoodRecord_PassesAndEachChangeIsNamed', () => {
  const good = {first: {entry: 'Assigned', shown: 'You now control Survivor 2.', wanted: 'You now control Survivor 2.',
    survivor: 'survivor-02', free: 'survivor-02'}, watchers: ['guest-2', 'guest-3'].map(watchingRow),
  counts: {before: {survivors: 2, 'IT-01': 500}, after: {survivors: 2, 'IT-01': 500}}, clock: [100, 200, 300],
  heir: {role: 'guest-2', due: 'guest-2', survivor: 'survivor-02', shown: 'You now control Survivor 2.',
    wanted: 'You now control Survivor 2.'}, still: [watchingRow('guest-3')],
  loaded: {elapsed: 900_100, saved: 900_100, survivors: ['survivor-01', 'survivor-02'], waiting: ['guest-3']},
  notices: {host: ['Ann joined', 'Cat joined', 'Bob joined', 'Ann left'], guests: [
    {role: 'guest-1', name: 'Ann', heard: ['Cat joined', 'Bob joined']},
    {role: 'guest-2', name: 'Bob', heard: ['Ann left']},
    {role: 'guest-3', name: 'Cat', heard: ['Bob joined', 'Ann left']}]}};
  assert.equal(joinedLate(good), null);
  const bad = changed(joinedLate, good);
  assert.match(bad(sample => { sample.first.entry = 'Returned'; }), /^guest-1 came in as Returned/);
  assert.equal(bad(sample => { sample.first.survivor = 'survivor-01'; }), 'guest-1 got survivor-01 and not survivor-02');
  assert.equal(bad(sample => { sample.watchers.pop(); }), '1 players watch');
  assert.match(bad(sample => { sample.watchers[1].entry = 'Assigned'; }), /^guest-3 came in as Assigned/);
  assert.equal(bad(sample => { sample.watchers[0].canRespawn = true; }), 'guest-2 can press Respawn');
  assert.equal(bad(sample => { sample.watchers[0].visible = false; }), 'guest-2 does not spectate');
  assert.equal(bad(sample => { sample.watchers[0].control = 'survivor-02'; }), 'guest-2 controls survivor-02');
  assert.equal(bad(sample => { sample.watchers[1].camera = 200; }),
    'guest-3 looks at 200 and not at the main building');
  assert.equal(bad(sample => { sample.counts.after.survivors = 3; }), 'the run had 2 of survivors and has 3');
  assert.equal(bad(sample => { sample.counts.after['IT-01'] = 499; }), 'the run had 500 of IT-01 and has 499');
  assert.equal(bad(sample => { sample.clock[2] = 200; }), 'the clock stood in join 2');
  assert.equal(bad(sample => { sample.heir.role = 'guest-3'; }), 'guest-3 got the free survivor and not guest-2');
  assert.equal(bad(sample => { sample.heir.survivor = 'survivor-01'; }), 'guest-2 got survivor-01 and not survivor-02');
  assert.match(bad(sample => { sample.heir.shown = 'You are back.'; }), /^guest-2 reads "You are back\."/);
  assert.equal(bad(sample => { sample.still[0].control = 'survivor-02'; }), 'guest-3 does not wait any more');
  assert.equal(bad(sample => { sample.loaded.elapsed = 1; }), 'the loaded run is older than the dawn save');
  assert.equal(bad(sample => { sample.loaded.survivors[1] = 'survivor-01'; }),
    'after the load the players control survivor-01,survivor-01');
  assert.equal(bad(sample => { sample.loaded.waiting.push('guest-2'); }), 'after the load 2 players wait');
  assert.equal(bad(sample => { sample.notices.host.pop(); }), 'the host read "Ann joined", "Cat joined", "Bob joined"');
  assert.equal(bad(sample => { sample.notices.host.splice(1, 1); }), 'the host read "Ann joined", "Bob joined", "Ann left"');
  assert.equal(bad(sample => { sample.notices.guests[1].name = 'Ann'; }), 'the names of the guests are Ann,Ann,Cat');
  assert.equal(bad(sample => { sample.notices.guests[1].heard.unshift('Ann joined'); }),
    'guest-2 read "Ann joined", "Ann left" and not "Ann left"');
  assert.equal(bad(sample => { sample.notices.guests[2].heard.pop(); }),
    'guest-3 read "Bob joined" and not "Bob joined", "Ann left"');
  assert.equal(bad(sample => { sample.notices.guests[0].heard.push('Ann left'); }),
    'guest-1 read "Cat joined", "Bob joined", "Ann left" and not "Cat joined", "Bob joined"');
});

test('Fewer_SaveOfARun_KeepsTheHostAndOneOtherWithTheirThings', () => {
  const ids = ['survivor-01', 'survivor-02', 'survivor-03'];
  const body = {settings: {}, run: {Elapsed: 5, Population: {Leases: [{BindingId: 'local', SurvivorId: ids[0]}],
    Survivors: ids.map(Id => ({Id, Health: 100, Hostile: false}))},
  Inventory: {Items: [...ids.map(TargetId => ({DefinitionId: 'IT-11', Quantity: 1, Location: {TargetId}})),
    {DefinitionId: 'IT-01', Quantity: 500, Location: {TargetId: null}}]},
  Camp: {People: {Activities: ids.slice(1).map(SurvivorId => ({SurvivorId})),
    Intents: ids.slice(1).map(SurvivorId => ({SurvivorId, Direction: 1})), Reservations: [{SurvivorId: ids[2]}],
    JobChanges: [ids[2]]}}}};
  assert.deepEqual(countsOf(body), {survivors: 3, 'IT-11': 3, 'IT-01': 500});
  const small = fewer(body);
  assert.equal(small.free, ids[1]);
  assert.deepEqual(countsOf(small.body), {survivors: 2, 'IT-11': 2, 'IT-01': 500});
  assert.deepEqual(small.body.run.Camp.People, {Activities: [{SurvivorId: ids[1]}],
    Intents: [{SurvivorId: ids[1], Direction: 1}], Reservations: [], JobChanges: []});
  assert.throws(() => fewer({...body, run: {...body.run, Loot: {Owner: ids[2]}}}), /SMALL_CAMP .* survivor-03$/);
  assert.equal(body.run.Population.Survivors.length, 3, 'the read save is unchanged');
});

test('SearchForHiddenFacts_PlantedNameInTheRecordOfAWatcher_IsFound', () => {
  const names = hiddenNames([{Secret: 'A1', Waves: [], Zombies: [], NextTrigger: 4}]);
  const row = {frame: 4, ready: true, survivors: null, campaign: null, spectator: {Visible: true}};
  assert.doesNotThrow(() => hiddenFacts('guest-3', row, names, ['A1B2', 'wave.']));
  assert.throws(() => hiddenFacts('guest-3', {...row, spectator: {Visible: true, NextTrigger: 4}}, names), /CAMPAIGN_LEAK/);
  assert.throws(() => hiddenFacts('guest-3', {...row, note: 'wave.4'}, names, ['wave.']), /CAMPAIGN_LEAK guest-3 wave\./);
});

test('SecondRefused_ConnectedPlayer_PlaysOnAndEachOtherEndIsNamed', () => {
  const good = {reason: 'Connected', text: 'This profile is still connected to the session. Try again in a few seconds,'
    + ' or choose another profile.', focused: 'JoinAddress', got: 0, players: [4], survivors: ['survivor-03'],
  bindings: ['p2'], from: 100, to: 200, walked: 40};
  assert.equal(secondRefused(good), null);
  const bad = changed(secondRefused, good);
  assert.match(bad(sample => { sample.reason = 'Full'; }), /^the second game reads Full: /);
  assert.equal(bad(sample => { sample.focused = 'Address'; }), 'the focus is on Address');
  assert.equal(bad(sample => { sample.got = 2; }), 'the second game got 2 records of the run');
  assert.equal(bad(sample => { sample.players = [4, 3]; }), 'the host counted 4,3 players');
  const lost = 'the first game lost its survivor or its connection';
  assert.equal(bad(sample => { sample.survivors.push('nobody'); }), lost);
  assert.equal(bad(sample => { sample.bindings.push('p9'); }), lost);
  assert.equal(bad(sample => { sample.to = 100; }), 'the clock of the first game stood');
  assert.equal(bad(sample => { sample.walked = 0; }), 'the first game did not walk');
});

test('EntryText_Record_NamesTheSurvivorByItsNumber', () => {
  const row = {survivors: {control: 'survivor-07', World: {People: [{Id: 'survivor-07', Ordinal: 7}]}}};
  assert.equal(entryText(row), 'You now control Survivor 7.');
  assert.equal(entryText(row, 'Returned'), 'You are back as Survivor 7.');
  assert.equal(entryText({survivors: {control: 'survivor-08', World: row.survivors.World}}), null);
  assert.equal(entryText({survivors: null, spectator: {survivor: 'survivor-03'}}), 'You now control Survivor 3.');
  assert.equal(entryText({survivors: null, spectator: {survivor: ''}}), null);
  assert.throws(() => entryText(row, 'Other'), /ENTRY_KIND Other/);
  for (const [text, wanted] of [['You now control Survivor 12.', true], ['You now control survivor-07.', false],
    ['You are back as Survivor 7.', false], ['', false], [undefined, false]]) assert.equal(isControlText(text), wanted);
});

test('GuestTexts_PathOfTheHost_IsFoundInARecordAndInTheLog', t => {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-persistence-drivers-'));
  t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
  const peer = {role: 'guest-1', directory};
  const write = (record, log) => {
    fs.writeFileSync(path.join(directory, 'frames.ndjson'), JSON.stringify(record) + '\n');
    fs.writeFileSync(path.join(directory, 'console.log'),
      'Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org\n\n' + log + '\n');
    return guestTexts(peer, ['D:\\runs\\one\\host']);
  };
  assert.deepEqual(write({error: ''}, 'ready'), {count: 2, fault: null});
  assert.match(write({error: 'D:\\runs\\one\\host\\saves'}, 'ready').fault, /^guest-1 frames\.ndjson line 1: /);
  assert.match(write({error: ''}, 'ERROR: D:/runs/one/host/saves').fault, /^guest-1 console\.log line 2: /);
});

test('LinesFrom_SmallParts_GiveWholeLinesFromTheAskedPlace', t => {
  const file = path.join(folder(t), 'frames.ndjson');
  fs.writeFileSync(file, 'one\nZoë\nthree\nlast');
  assert.deepEqual([...linesFrom(file, 4, 3)].filter(Boolean), ['Zoë', 'three', 'last']);
  assert.deepEqual([...linesFrom(file)], ['one', 'Zoë', 'three', '', 'last']);
});

// The records of a guest before and after its host went: 30 while it plays, the silence from 2 s on, then the menu.
function lossRows(change = () => {}) {
  const rows = [];
  for (let at = 100; at <= 12_000; at += 100) {
    const gone = at > 10_000;
    rows.push({frame: 10 + at / 100, now: 5000 + at, ready: !gone, world: at < 7000, drawn: !gone,
      screen: gone ? 'Menu' : 'World',
      progress: 'None', reason: gone ? 'HostLost' : '', message: gone ? loss.Texts.HostLost : '',
      notices: at > 2000 && !gone ? [{Type: 'HostSilent', Text: 'x'}] : []});
  }
  change(rows);
  return rows;
}

const lossNoted = {frame: 10, now: 5000, ready: true, world: true, drawn: true, progress: 'None'};
const lossEnd = (role, change, noted = lossNoted) => loss.ending(role, noted, lossRows(change), 'HostLost', 125);

test('Ending_RowsOfAGuest_TellWhenAndHowOftenItReadTheEnd', () => {
  assert.deepEqual(lossEnd('guest-1'), {role: 'guest-1', reason: 'HostLost',
    noted: {ready: true, world: true, progress: 'None', frame: 10}, silentAt: 2100, withoutWorld: 0, endedAt: 10_100,
    reasons: 1, messages: 1, others: [], worlds: 0, screen: 'Menu'});
  const twice = lossEnd('guest-1', rows => { Object.assign(rows[110], {message: ''}); });
  assert.deepEqual([twice.reasons, twice.messages], [1, 2]);
  assert.equal(loss.stretches([1, 1, 0, 1, 0, 0, 1], Boolean), 3);
});

test('StepTimes_Join_GivesTheTimeOfEachStep', () => {
  const rows = [['None', 0], ['Connecting', 10], ['Connecting', 20], ['Receiving', 40], ['Ready', 100], ['None', 130]]
    .map(([progress, now]) => ({progress, now}));
  assert.deepEqual(loss.stepTimes(rows), {Connecting: 30, Receiving: 60, Ready: 30});
  assert.deepEqual(loss.stepTimes(rows.filter(({progress}) => progress !== 'Ready')), {Connecting: 30, Receiving: 90});
  assert.deepEqual(loss.stepTimes(rows.slice(0, 3)), {});
});

test('Heard_NoticesAboutTheKilledGuest_AreCountedInStretches', () => {
  const row = (now, Type, Text) => ({now, notices: Type ? [{Type, Text}] : []});
  const rows = [row(5100), row(15_000, 'Lost', 'Ann lost connection'), row(15_100, 'Lost', 'Ann lost connection'),
    row(15_200), row(16_000, 'Joined', 'Ann joined'), row(16_100)];
  assert.deepEqual(loss.heard('host', {now: 5000}, rows, 'Ann'),
    {role: 'host', lostAt: 10_000, lost: 1, lostOthers: 0, left: 0, joined: 1});
  const wrong = loss.heard('host', {now: 5000}, [...rows, row(17_000, 'Lost', 'Ann lost connection'),
    row(17_100, 'Left', 'Ann left'), row(17_200, 'Lost', 'Bob lost connection')], 'Ann');
  assert.deepEqual([wrong.lost, wrong.left, wrong.lostOthers], [2, 1, 1]);
});

test('WentOn_BothLosses_PassAndEachOtherRecordIsNamed', () => {
  const club = (list, text) => list.map(role => ({role, when: 'after the first join', club: text}));
  const had = role => ({...holding(role), entry: 'Assigned', shown: '', wanted: ''});
  const about = role => ({role, lostAt: 10_050, lost: 1, lostOthers: 0, left: 0, joined: 1});
  const left = role => ({...lossEnd(role), reason: 'HostEnded', silentAt: -1, endedAt: 60});
  const good = {limit: 10_000, clubs: {own: 'Damage 18', host: 'Damage 40',
    alone: club(['guest-2', 'guest-1'], 'Damage 18'), together: club(['host', 'guest-1', 'guest-2'], 'Damage 40')},
  guest: {name: 'Ann', others: ['host', 'guest-1'].map(about), had: had('guest-2'), has: holding('guest-2')},
  lost: ['guest-1', 'guest-2'].map(role => lossEnd(role)),
  save: {kind: 'dawn', before: {'1-dawn.kzsave': 'a'}, after: {'1-dawn.kzsave': 'a'}, elapsed: 900, loaded: 900},
  returns: ['guest-2', 'guest-1'].map(role => ({had: had(role), has: holding(role)})),
  left: ['guest-1', 'guest-2'].map(left)};
  assert.equal(loss.wentOn(good), null);
  const bad = changed(loss.wentOn, good);
  const end = (index, change, noted) => bad(sample => {
    sample.lost[index] = lossEnd(sample.lost[index].role, change, noted);
  });
  assert.equal(end(0, rows => { Object.assign(rows[110], {message: ''}); }),
    'guest-1 got HostLost 1 times and read it 2 times');
  assert.equal(end(1, rows => { Object.assign(rows[110], {reason: ''}); }),
    'guest-2 got HostLost 2 times and read it 1 times');
  assert.equal(end(0, rows => { Object.assign(rows[80], {reason: 'HostLost', message: loss.Texts.HostLost}); }),
    'guest-1 was sent away after 8100 ms');
  assert.equal(end(0, undefined, {...lossNoted, ready: false}), 'guest-1 did not play when the host went');
  assert.equal(end(1, undefined, {...lossNoted, progress: 'Receiving'}), 'guest-2 did not play when the host went');
  assert.equal(end(0, rows => { for (const row of rows) row.notices = []; }),
    'guest-1 did not read first that the host is silent');
  for (const member of ['world', 'drawn']) {
    assert.equal(end(0, undefined, {...lossNoted, [member]: false}), 'guest-1 did not play when the host went');
    assert.equal(end(0, rows => { rows[105][member] = true; }), 'guest-1 still had a world after the end');
  }
  assert.equal(end(0, rows => { rows[50].drawn = false; }), 'guest-1 lost its world before the end');
  assert.equal(end(0, rows => { rows[112].reason = 'Timeout'; }), 'guest-1 also read "Timeout"');
  assert.equal(end(1, rows => { rows.at(-6).screen = 'Browser'; }), 'guest-2 stands on Browser');
  assert.equal(end(0, rows => rows.splice(100)), 'guest-1 never read HostLost');
  assert.equal(bad(sample => { sample.lost[0].endedAt = 13_001; }), 'guest-1 was sent away only after 13001 ms');
  assert.equal(bad(sample => { sample.lost.pop(); }), 'not both guests ended with HostLost');
  assert.equal(bad(sample => { sample.left[1].silentAt = 40; }), 'guest-2 read that the host is silent');
  assert.equal(bad(sample => { sample.left[0].endedAt = 4000; }), 'guest-1 read the farewell only after 4000 ms');
  assert.equal(bad(sample => { sample.guest.others[0].left = 1; }), 'host read that a player left');
  assert.equal(bad(sample => { sample.guest.others[1].lost = 2; }), 'guest-1 read 2 times that Ann lost connection');
  assert.equal(bad(sample => { sample.guest.others[1].lost = 0; }), 'guest-1 read 0 times that Ann lost connection');
  assert.equal(bad(sample => { sample.guest.others[0].lostOthers = 3; }),
    'host read that another player lost connection');
  assert.equal(bad(sample => { sample.guest.others[0].lostAt = 8999; }), 'host read after 8999 ms that Ann is lost');
  assert.equal(bad(sample => { sample.lost[1].endedAt = 8999; }), 'guest-2 was sent away after 8999 ms');
  assert.equal(bad(sample => { sample.guest.others[0].joined = 2; }), 'host read 2 times that Ann joined');
  assert.equal(bad(sample => { sample.guest.others.pop(); }), 'not everybody could read of the guest');
  assert.equal(bad(sample => { sample.guest.has.survivor = 'survivor-09'; }),
    'guest-2 got survivor-09 and not ' + good.guest.had.survivor);
  assert.equal(bad(sample => { sample.clubs.together[1].club = 'Damage 18'; }),
    'guest-1 shows "Damage 18" after the first join');
  assert.equal(bad(sample => { sample.clubs.alone[0].club = 'Damage 40'; }),
    'guest-2 shows "Damage 40" in its own run');
  assert.equal(bad(sample => { sample.clubs.host = 'Damage 18'; }), 'the files of the host are the ones of the guests');
  assert.equal(bad(sample => { sample.save.kind = 'exit'; }), 'the newest save after the kill is of the kind exit');
  assert.equal(bad(sample => { sample.save.after['1-dawn.kzsave'] = 'b'; }), 'the kill changed the saves');
  assert.equal(bad(sample => { sample.save.loaded = 899; }), 'the loaded run is older than the dawn save');
  assert.equal(bad(sample => { sample.returns[1].has.survivor = 'survivor-09'; }),
    'guest-1 got survivor-09 and not ' + good.returns[1].had.survivor);
  assert.equal(bad(sample => { sample.returns[0].has.items = [11]; }), 'guest-2 has the items 11 and not '
    + good.returns[0].had.items.join());
  assert.equal(bad(sample => { sample.returns.pop(); }), 'not both guests came back');
});

test('OwnRow_OtherSessionsInTheList_AreNotTheHost', () => {
  const row = {discoveryRows: [{Port: 9}, {Port: 7}], persistence: {Sessions: [{Name: 'Other'}, {Name: 'Case camp'}],
    Browser: {Rows: [['Other'], ['Case camp']]}}};
  assert.deepEqual(ownRow(row, 7), {index: 1, Name: 'Case camp', texts: ['Case camp']});
  assert.equal(ownRow(row, 8), null);
  assert.equal(ownRow({discoveryRows: [], persistence: {Sessions: [], Browser: null}}, 7), null);
});

test('Killed_Judges_RefuseEachWrongEnd', () => {
  const before = {'1-dawn.kzsave': 'a', '2-manual.kzsave': 'b'};
  assert.equal(killed.kept({before, after: {...before, 'rest.tmp': 'c'}}), null);
  assert.equal(killed.kept({before, after: {...before, '2-manual.kzsave': 'c'}}), '2-manual.kzsave has changed');
  assert.equal(killed.kept({before, after: {'2-manual.kzsave': 'b'}}), '1-dawn.kzsave is gone');
  for (const sample of [{}, {before}, {before: {}, after: {}}]) {
    assert.equal(killed.kept(sample), 'no file to judge');
  }

  const save = (Sequence, Row, more = {}) => ({RunId: 'run', Sequence, Row, Reason: 'None', Message: '', ...more});
  const wanted = [{sequence: 1, kind: 'dawn'}, {sequence: 2, kind: 'manual'}];
  const rows = [save(2, 'Manual save · Day 2 | x'), save(1, 'Autosave · Day 2 | x'),
    save(1, 'Exit save · Day 1 | x', {RunId: 'other'})];
  const list = more => killed.listedRun({rows, runId: 'run', wanted, ...more});
  assert.equal(list(), null);
  assert.equal(list({rows: [...rows, save(3, 'Manual save', {Reason: 'Cut'})]}), 'save 3 is shown as wrong: Cut');
  assert.equal(list({rows: [...rows, save(3, 'Manual save · Day 2 | x')]}),
    'the list has 1 dawn, 2 manual, 3 manual and not 1 dawn, 2 manual');
  assert.equal(list({rows: rows.slice(1)}), 'the list has 1 dawn and not 1 dawn, 2 manual');
  assert.equal(list({runId: 'third', wanted: []}), null);
  assert.equal(list({wanted: []}), 'the list has 1 dawn, 2 manual and not nothing');
  assert.equal(list({runId: undefined}), 'no list to judge');

  const line = {Run: 'First camp', SavedDay: 2, Sequence: 2, Hosted: false};
  const menu = (Recovery, wanted, keys = ['New run', 'Load']) => killed.offered({
    row: {persistence: {Screen: 'Menu', Recovery}}, wanted, keys});
  assert.equal(menu(line, line), null);
  assert.equal(menu(null, null), null);
  assert.equal(menu(line, null), 'the menu offers "First camp" after an ordinary end');
  assert.equal(menu(null, line), 'the menu offers nothing after a kill');
  assert.equal(menu({...line, Run: 'Other'}, line), 'Run of the line is Other and not First camp');
  assert.equal(menu({...line, Hosted: true}, line), 'Hosted of the line is true and not false');
  assert.equal(menu(line, line, ['Setup']), 'the focus is not on New solo run: Setup');
  assert.equal(menu(line, line, ['New run', 'Browser']), 'the focus is not on New solo run: New run,Browser');
  assert.equal(killed.offered({row: {persistence: {Screen: 'Load', Recovery: line}}, wanted: line}),
    'the main menu does not show');
});

// The way of Tab through the scene. The menu changes two ends of it while the line shows.
test('Navigation_WithRecovery', async () => {
  const scene = fs.readFileSync(path.resolve(__dirname, '../../game/foundation/Foundation.tscn'), 'utf8');
  const nodes = [...scene.matchAll(/\[node name="(\w+)"[^\]]*parent="(Menu(?:\/\w+)?)"\]([\s\S]*?)(?=\[node|$)/g)];
  const walk = async (shown, asked) => {
    const ways = new Map(nodes.map(([, name, parent, text]) => [parent + '/' + name, new Map([...text.matchAll(
      /^(focus_\w+) = NodePath\("([^"]+)"\)$/gm)].map(([, key, target]) => [key, path.posix.join(parent, name, target)]))]));
    if (shown) {
      ways.get('Menu/Quit').set('focus_next', 'Menu/Recovery/Load');
      ways.get('Menu/Profiles').set('focus_previous', 'Menu/Recovery/Dismiss');
    }
    let [current, shift] = ['Menu/Start', false];
    const seen = [];
    const send = async (action, key) => {
      if (key === 'Shift_L') { shift = action === 'down'; return; }
      current = ways.get(current).get(key === 'Tab' ? (shift ? 'focus_previous' : 'focus_next')
        : 'focus_neighbor_' + {Up: 'top', Down: 'bottom', Left: 'left', Right: 'right'}[key]);
      seen.push(current);
    };
    await menuNavigation.check(send, async () => ({focusedControl: path.posix.basename(current)}),
      (value, label) => assert.ok(value, label), asked);
    assert.equal(current, 'Menu/Start');
    return seen;
  };
  const line = ['Menu/Recovery/Load', 'Menu/Recovery/Dismiss'];
  const plain = await walk(false);
  assert.deepEqual([plain.length, plain.filter(name => line.includes(name))], [31, []]);
  const longer = await walk(true, {recovery: true});
  assert.deepEqual([longer.length, longer.filter(name => line.includes(name))], [35, [...line, ...line.toReversed()]]);
  await assert.rejects(walk(true), /TAB_FOCUS Profiles/);
  await assert.rejects(walk(false, {recovery: true}), /TAB_FOCUS Load/);
});

test('Release_AnyRequest_LeavesNothingForTheNextSave', t => {
  const {release, tell} = require('./persistence/exit.cjs');
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-hold-'));
  t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
  const names = () => fs.readdirSync(directory).sort();
  const peer = {directory};
  release(peer);
  assert.deepEqual(names(), []);
  tell(peer, 'save.hold', 'half');
  release(peer);
  assert.deepEqual(names(), [], 'the game has not answered yet, so the request goes');
  tell(peer, 'save.held');
  release(peer);
  assert.deepEqual(names(), ['save.go', 'save.held']);
  fs.rmSync(path.join(directory, 'save.go'));
  release({...peer, exit: {code: 1}});
  assert.deepEqual(names(), ['save.held'], 'an ended game reads nothing');
});

test('WholeLines_AfterAKill_LeaveOutTheHalfLine', () => {
  const {wholeLines} = require('./persistence/killed.cjs');
  assert.deepEqual(wholeLines('{"a":1}\n\n{"b":2}\n{"c'), ['{"a":1}', '{"b":2}']);
  assert.deepEqual(wholeLines('{"a":1}\n'), ['{"a":1}']);
  assert.deepEqual(wholeLines('{"a'), []);
});
