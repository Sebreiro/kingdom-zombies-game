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
const {again, gone, restart, lose, fill, savesOf} = require('./persistence-session.cjs');
const {loadCatalog} = require('../../tools/game-tests/catalog.cjs');
const solo = require('./persistence-headless.cjs');
const {readSave, writeSave, unlike, saveRow, runRow, timeText, hashes} = require('./persistence-records.cjs');
const {resumed, sameBattle} = require('./persistence/battle.cjs');
const {listed, removed} = require('./persistence/list.cjs');
const {fiveDawns} = require('./persistence/saves.cjs');
const {waysOut} = require('./persistence/exit.cjs');
const lan = require('./persistence-headless-lan.cjs');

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
  const row = (State, Kind, Stage, menu = {}) => ({persistence: {Exit: {State}, Save: {Kind, Stage}},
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
    [row => { row.ways[0].rows[3].persistence.Save.Stage = 'Failed'; }, /leave closed the run before its save/],
    [row => { row.closed.after['a/00000002-exit.kzsave'] = 'two'; }, /window left 2 exit saves/],
    [row => { row.closed.after = {...row.closed.before}; }, /window wrote no new exit save/],
    [row => { row.closed.rows[1].runMenu.Role = 'Guest'; }, /window named the role Guest and not Host/],
    [row => { for (const {runMenu} of row.closed.rows) runMenu.Open = false; }, /window never showed the page/],
    [row => { row.closed.later = 0; }, /saved no later moment/],
    [row => { row.ways[0].after['a/00000001-manual.kzsave'] = 'other'; }, /leave changed a\/00000001-manual/],
    [row => { delete row.ways[0].after['b/00000001-exit.kzsave']; }, /leave changed b\/00000001-exit/],
    [row => { row.ways[0].added = 1; }, /leave added 0 other saves/],
    [row => { row.held.looks[2].guest = false; }, /the guest was gone before the exit save was complete/],
    [row => { row.held.rows[1].persistence.Save.Kind = 'Exit'; }, /never waited behind the manual save/],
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
