'use strict';

// The Load screen with a prepared folder: what each row says, what is refused, and what each delete takes. Then the
// entries of the main menu and the way from a lost run to the list.

const assert = require('node:assert/strict');
const {spawn} = require('node:child_process');
const fs = require('node:fs');
const path = require('node:path');
const network = require('../../../tools/lan-checks/network.cjs');
const {startRun} = require('../../../tools/lan-checks/run-start.cjs');
const {helpers: native} = require('../survivors-headless.cjs');
const {helpers: camp} = require('../camp-headless.cjs');
const {helpers: campaign} = require('../campaign-headless.cjs');
const session = require('../persistence-session.cjs');
const records = require('../persistence-records.cjs');
const {paths} = require('../persistence-prohibitions.cjs');

const id = 'persistence.headless.list';
const allowanceMs = 60_000;
const keys = {...campaign.menuCodes, enter: 4194309, escape: 4194305};
const Answers = 'Load/Question/Middle/Card/Lines/Answers/';
const UnknownItem = 'IT-999';
const Base = 1_790_000_000;
// The defeat screen takes no press in its first half second, so that nobody leaves it with a blow of the fight.
const GuardMs = 500;
// New solo run and New hosted run, each once with the keys and once with the mouse.
const EntryRuns = 4;

const [first, twin, long] = ['a', 'b', 'c'].map(letter => letter.repeat(32));
const longName = '\u5e9f\u571f'.repeat(20);
const damaged = text => ({status: 'Damaged', Message: 'This save is damaged: ' + text});
const faults = {
  Cut: damaged('The file is incomplete.'),
  Empty: damaged('The file is empty.'),
  Changed: damaged('The content of the file is wrong.'),
  Release: {status: 'Incompatible', Message: 'This save is from release 1.0.0. This game cannot load it.'},
};

// The prepared saves in the order in which the lists must show them: the newest run and the newest save first.
const plan = [
  {runId: twin, sequence: 1, at: 2000, day: 5},
  {runId: first, sequence: 4, at: 1000, day: 4, night: true, fault: 'Cut'},
  {runId: first, sequence: 3, at: 900, day: 4, night: true},
  {runId: first, sequence: 5, at: 800, fault: 'Empty'},
  {runId: first, sequence: 6, at: 700, day: 3, fault: 'Changed'},
  {runId: first, sequence: 2, at: 600, day: 3, kind: 'dawn'},
  {runId: first, sequence: 7, at: 500, day: 2, fault: 'Release'},
  {runId: first, sequence: 8, at: 400, day: 2, unknown: true},
  {runId: first, sequence: 1, at: 300, day: 1, result: 'victory'},
  {runId: long, sequence: 3, at: 200, day: 2, kind: 'exit'},
  {runId: long, sequence: 2, at: 100, day: 1},
  {runId: long, sequence: 1, at: 0, day: 1},
];

const nameOf = runId => runId === long ? longName : 'Twin camp';
const fileOf = (folder, {runId, sequence, kind = 'manual'}) => path.join(folder, runId,
  String(sequence).padStart(8, '0') + '-' + kind + '.kzsave');

// Writes one prepared save and gives what its row must tell.
function prepare(folder, base, entry) {
  const {runId, sequence, at, day = 1, night = false, kind = 'manual', result = 'in-progress', fault, unknown} = entry;
  const header = {...base.header, runId, sequence, kind, day, night, result, runName: nameOf(runId),
    savedAt: Base + at, ...(fault === 'Release' ? {compatibility: 2, release: '1.0.0'} : {})};
  const body = structuredClone(base.body);
  if (unknown) body.run.Inventory.Items[0].DefinitionId = UnknownItem;
  let bytes = records.writeSave(header, body);
  if (fault === 'Cut') bytes = bytes.subarray(0, Math.floor(bytes.length / 2));
  if (fault === 'Empty') bytes = Buffer.alloc(0);
  if (fault === 'Changed') bytes[bytes.length - 100] ^= 1;
  const file = fileOf(folder, entry);
  fs.mkdirSync(path.dirname(file), {recursive: true});
  fs.writeFileSync(file, bytes, {flag: 'wx'});
  fs.utimesSync(file, Base + at, Base + at);
  const status = faults[fault]?.status ?? 'Compatible';
  const Row = fault === 'Empty' ? ['Damaged save', records.timeText(Base + at),
    nameOf(runId) + ' · Result unknown · Damaged'].join(' | ') : records.saveRow(header, status);
  return {RunId: runId, Sequence: sequence, header, Row, Loadable: !fault, Reason: fault ?? 'None',
    Message: faults[fault]?.Message ?? ''};
}

// The rows that the lists must show for these saves.
function expectedRows(saves) {
  return saves.map(({header, ...row}) => {
    const run = saves.filter(entry => entry.RunId === row.RunId);
    return {...row, Run: records.runRow(run[0].header, run.length)};
  });
}

/** Null when the lists showed exactly the expected rows in their order, else the first difference. */
function listed({rows, expected}) {
  if (!Array.isArray(rows) || !rows.length || !Array.isArray(expected) || !expected.length) return 'no row to judge';
  if (rows.length !== expected.length) return rows.length + ' rows and not ' + expected.length;
  for (const [index, row] of rows.entries()) {
    const want = expected[index];
    for (const name of ['RunId', 'Sequence', 'Run', 'Row', 'Loadable', 'Reason', 'Message']) {
      if (row[name] === undefined || want[name] === undefined) return 'row ' + index + ' has no ' + name;
      if (row[name] !== want[name]) {
        return name + ' of row ' + index + ' is ' + JSON.stringify(row[name]) + ', not ' + JSON.stringify(want[name]);
      }
    }
  }
  return null;
}

/**
 * Null when exactly the named files are gone and every other one has its old bytes, else what differs. Both sides are
 * the check sums of the folder.
 */
function removed({before, after, gone}) {
  if (!before || !after || !Array.isArray(gone) || !Object.keys(before).length) return 'no file to judge';
  const unknown = gone.find(name => !Object.hasOwn(before, name));
  if (unknown) return unknown + ' was not there before';
  for (const name of new Set([...Object.keys(before), ...Object.keys(after)])) {
    if (gone.includes(name)) {
      if (Object.hasOwn(after, name)) return name + ' is still there';
    } else if (before[name] !== after[name]) {
      return name + (Object.hasOwn(after, name) ? ' has changed' : ' is gone too');
    }
  }
  return null;
}

const loadOf = peer => session.newest(peer).persistence.Load;
const press = (state, peer, name) => session.press(state, peer, keys[name]);
const onList = (state, peer, predicate, label) => session.seen(state, peer,
  row => row.persistence.Load && predicate(row.persistence.Load), label);

// Reads every row of both lists with the arrow keys alone.
async function readRows(state, peer) {
  const rows = [];
  await press(state, peer, 'left');
  const {Runs} = loadOf(peer);
  for (let step = 0; step < Runs; step++) await press(state, peer, 'up');
  for (let run = 0; run < Runs; run++) {
    if (run) await press(state, peer, 'down');
    await press(state, peer, 'right');
    const {Saves} = loadOf(peer);
    for (let step = 0; step < Saves; step++) await press(state, peer, 'up');
    for (let save = 0; save < Saves; save++) {
      if (save) await press(state, peer, 'down');
      const {Selected, Run, Row, Reason, Message} = loadOf(peer);
      rows.push({...Selected, Run, Row, Reason, Message});
    }
    await press(state, peer, 'left');
  }
  return rows;
}

const stays = row => assert.deepEqual([row.persistence.Screen, row.ready, row.persistence.RunId, row.survivors],
  ['Load', false, null, null], 'no run opens');

// Neither Enter nor the mouse loads a save that the list calls bad.
async function refuseBad(state, peer, saves) {
  const bad = saves.filter(entry => !entry.Loadable);
  for (const {RunId: runId, Sequence: sequence, Message} of bad) {
    await session.select(state, peer, {runId, sequence});
    for (const name of ['enter', 'enter']) await press(state, peer, name);
    stays(session.newest(peer));
    assert.deepEqual([loadOf(peer).Selected.Sequence, loadOf(peer).Message], [sequence, Message], 'a refused save');
  }
  return bad.length;
}

async function refuseUnknown(state, peer, entry) {
  await session.select(state, peer, {runId: entry.RunId, sequence: entry.Sequence});
  await press(state, peer, 'enter');
  assert.equal(loadOf(peer).Focused, 'Solo', 'Enter on a good row leads to Load solo');
  await press(state, peer, 'enter');
  const row = await onList(state, peer, load => load.Reason === 'UnknownContent', 'the refused save');
  stays(row);
  assert.equal(row.persistence.Load.Message, records.labelOf(entry.header)
    + ' was not loaded: It needs content that this game does not have.');
  return row.persistence.Load.Message;
}

const click = (state, peer, control) => campaign.clickOn(state, peer, control);

// Asks for a delete with the mouse, says Keep first when `keep` is set, and then deletes.
async function remove(state, peer, what, keep = false) {
  const settled = load => load.Question === 'None';
  for (const answer of keep ? ['Keep', 'Delete'] : ['Delete']) {
    const before = loadOf(peer);
    await click(state, peer, 'Load/Delete' + what);
    await onList(state, peer, load => load.Question === what && load.Focused === 'Keep', 'the question');
    await click(state, peer, Answers + answer);
    const {persistence: {Load: after}} = await onList(state, peer, settled, 'the answer ' + answer);
    if (answer === 'Keep') assert.deepEqual([after.Saves, after.Row], [before.Saves, before.Row], 'Keep keeps');
  }
}

// Holds a file as another program would, so that it can be read and not deleted. Windows needs an open handle, which
// node cannot give without the right to delete. Elsewhere the folder decides, so nothing in it can go.
async function holdFile(file) {
  if (process.platform !== 'win32') {
    const folder = path.dirname(file);
    fs.chmodSync(folder, 0o555);
    return {others: false, release: async () => fs.chmodSync(folder, 0o755)};
  }
  const script = "$f=[IO.File]::Open($env:KZ_HELD_FILE,'Open','Read','Read');[Console]::Out.WriteLine('held');"
    + '[Console]::In.ReadLine()|Out-Null;$f.Close()';
  const child = spawn('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command', script],
    {env: {...process.env, KZ_HELD_FILE: file}, stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true});
  const ended = new Promise(resolve => child.once('exit', resolve));
  await new Promise((resolve, reject) => {
    const limit = setTimeout(() => reject(new Error('HOLD_FILE no answer')), 20_000);
    child.stdout.once('data', () => { clearTimeout(limit); resolve(); });
    child.once('error', reject);
    child.once('exit', code => reject(new Error('HOLD_FILE ' + code)));
  }).catch(error => { child.kill(); throw error; });
  return {others: true, release: async () => { child.stdin.end('\n'); await ended; }};
}

// Every delete with the mouse alone. `left` follows the files that must still be there.
async function deletes(state, peer, folder) {
  let left = records.hashes(folder);
  const check = (gone, label) => {
    const after = records.hashes(folder);
    assert.equal(removed({before: left, after, gone}), null, label);
    left = after;
  };
  const name = entry => path.relative(folder, fileOf(folder, entry)).split(path.sep).join('/');
  const at = sequence => plan.filter(entry => entry.runId === first).findIndex(entry => entry.sequence === sequence);
  const of = (runId, sequence) => plan.find(entry => entry.runId === runId && entry.sequence === sequence);
  const selected = async (control, runId, sequence) => {
    await click(state, peer, control);
    await onList(state, peer, ({Selected}) => Selected?.RunId === runId && Selected.Sequence === sequence, control);
  };

  await selected('Load/Runs/Rows/0', twin, 1);
  await selected('Load/Runs/Rows/1', first, 4);
  await click(state, peer, 'Load/Solo');
  await click(state, peer, 'Load/Hosted');
  stays(session.newest(peer));
  await selected('Load/Saves/Rows/' + at(3), first, 3);
  await remove(state, peer, 'Save', true);
  await onList(state, peer, load => load.Saves === 7, 'the list without the deleted save');
  check([name(of(first, 3))], 'the delete of one save');

  // The player deletes this file outside the game while the list shows it.
  fs.unlinkSync(fileOf(folder, of(first, 2)));
  check([name(of(first, 2))], 'the file is gone');
  await selected('Load/Saves/Rows/' + (at(2) - 1), first, 2);
  await remove(state, peer, 'Save');
  // The next row takes the selection and tells its own reason. The lost file is no failure of the delete.
  await onList(state, peer, load => load.Saves === 6 && load.Selected.Sequence === 7 && load.Reason === 'Release',
    'the row of the lost file is gone');
  check([], 'the delete of a lost file takes no other one');

  await selected('Load/Runs/Rows/2', long, 3);
  const held = await holdFile(fileOf(folder, of(long, 2)));
  let refused;
  try {
    await remove(state, peer, 'Run');
    refused = await onList(state, peer, load => load.Reason === 'Delete' && load.Saves === (held.others ? 1 : 3)
      && load.Selected?.RunId === long, 'the held file stays with its reason');
    assert.equal(refused.persistence.Load.Message, 'Not deleted: The file is in use or protected.');
    check(held.others ? [name(of(long, 3)), name(of(long, 1))] : [], 'the rest of the run goes');
    // The old reason goes with the selection, so the next one belongs to the next delete.
    await selected('Load/Runs/Rows/0', twin, 1);
    await selected('Load/Runs/Rows/2', long, held.others ? 2 : 3);
    assert.equal(loadOf(peer).Reason, 'None', 'another row has no old reason');
    await remove(state, peer, 'Save');
    await onList(state, peer, load => load.Reason === 'Delete' && load.Saves > 0, 'one held save stays');
    check([], 'a held save stays');
  } finally {
    await held.release();
  }
  await remove(state, peer, 'Run');
  await onList(state, peer, load => load.Runs === 2, 'the run is gone after the release');
  check(Object.keys(left).filter(file => file.startsWith(long)), 'the rest of the held run');

  await click(state, peer, 'Load/Runs/Rows/1');
  await onList(state, peer, load => load.Selected?.RunId === first, 'the big run');
  await remove(state, peer, 'Run');
  await onList(state, peer, load => load.Runs === 1 && load.Selected?.RunId === twin, 'only its twin is left');
  check(Object.keys(left).filter(file => file.startsWith(first)), 'the delete of a run');
  await remove(state, peer, 'Save');
  const empty = await onList(state, peer, load => load.Runs === 0, 'the empty list');
  check([name(of(twin, 1))], 'the last save');
  const {Saves, Selected, Focused, Reason} = empty.persistence.Load;
  assert.deepEqual({Saves, Selected, Focused, Reason}, {Saves: 0, Selected: null, Focused: 'Back', Reason: 'None'});
  await click(state, peer, 'Load/Solo');
  stays(session.newest(peer));
  assert.equal(loadOf(peer).Focused, 'Back', 'Load solo is off');
  return refused.persistence.Load.Message;
}

const menu = (state, peer) => session.seen(state, peer,
  row => row.persistence.Screen === 'Menu' && !row.ready && !row.survivors && !row.runMenu?.Open, 'the main menu');
const opened = {
  Load: row => row.persistence.Screen === 'Load',
  Join: row => row.persistence.Screen === 'Browser',
  Settings: row => row.runMenu?.Open === true && row.runMenu.Page === 'Settings',
  Start: row => row.ready && row.survivors?.World,
  Host: row => row.ready && row.survivors?.World,
};

// Each entry of the main menu, once with the keys alone and once with the mouse. The focus comes back to the entry that
// opened a screen, so the keys go on from there, at first from Load game. A run leads back to New solo run. Its settings
// open with the focus on Start, so Enter alone starts it. Quit comes last.
async function entries(state, peer) {
  const used = [];
  const check = async (entry, way, act, onStart) => {
    if (entry === 'Start' || entry === 'Host') {
      await startRun({activate: control => control === 'Setup/Start' ? onStart() : act(),
        record: () => session.newest(peer), wait: (reached, name) => network.waitFor([peer], Date.now() + 15_000,
          reached, 'solo ' + name)}, {hosted: entry === 'Host'});
    } else await act();
    await session.seen(state, peer, opened[entry], entry + ' by ' + way);
    if (entry === 'Start' || entry === 'Host') {
      assert.equal(await session.roleOf(state, peer), entry === 'Host' ? 'Host' : 'Solo', entry);
      await native.endRun(state, peer);
    } else await press(state, peer, 'escape');
    await menu(state, peer);
    used.push(entry + ' by ' + way);
  };
  for (const [entry, way] of [['Start', ['up']], ['Load', ['down']], ['Join', ['right']],
    ['Settings', ['left', 'down']], ['Host', ['up', 'up', 'right']]]) {
    const enter = () => press(state, peer, 'enter');
    await check(entry, 'keys', async () => {
      for (const name of way) await press(state, peer, name);
      await enter();
    }, async () => {
      assert.equal(session.newest(peer).persistence.Setup.Focused, 'Start', 'the focus of the settings');
      await enter();
    });
  }
  for (const entry of Object.keys(opened)) {
    await check(entry, 'mouse', () => click(state, peer, 'Menu/' + entry), () => click(state, peer, 'Setup/Start'));
  }
  return used;
}

/** Starts a run whose main building stands only for one more arrow. */
async function nearlyLost(state) {
  const {peer} = await campaign.enterCampaign(state, 'solo', 'camp');
  const content = campaign.campaignContent(state.root);
  await campaign.gather(state, peer);
  await campaign.walk(state, peer, 3000, 'behind the main building');
  const needed = Math.ceil(camp.tierOf(content, 'main-1').maximumHealth / camp.bowDamage(content));
  await camp.volley(state, peer, 'main', needed - 1, campaign.clearForMain, 'the main building');
  await campaign.pass(state, peer, 500, 'the last arrows fly');
  return peer;
}

/** Takes the main building. That ends the run, and the defeat screen shows with the time of its guard over. */
async function fall(state, peer) {
  let ended = false;
  for (let shot = 0; !ended && shot < 5; shot++) {
    await camp.waitCamp(state, peer, campaign.clearForMain, 'nobody before the main building', {limitMs: 30_000});
    await campaign.strikeSite(state, peer, 'main', true);
    for (const size of [1000, 800]) ended ||= await campaign.stepToEnd(state, peer, size);
  }
  assert(ended, 'LOST_RUN the main building stands');
  const {nowMilliseconds: shown} = await session.seen(state, peer,
    row => row.persistence.Screen === 'Defeat' && row.campaign?.Outcome?.Screen, 'the defeat screen');
  await session.seen(state, peer, row => row.nowMilliseconds > shown + GuardMs, 'the buttons of the defeat screen');
}

// A lost main building ends the run. The arrows of the stand-in are those of the campaign row.
const lostRun = async state => fall(state, await nearlyLost(state));

async function run(state) {
  const {peer} = await native.enter(state, 'solo');
  const base = await session.saveGame(state, peer);
  await native.endRun(state, peer);
  assert.equal(records.unlike(base.file), null, 'the driver writes a save as the game does');
  const folder = session.savesOf(state, 'solo');
  fs.rmSync(folder, {recursive: true});
  const saves = plan.map(entry => prepare(folder, base, entry));
  const before = records.hashes(folder);
  assert.equal(Object.keys(before).length, plan.length, 'every prepared save');

  const from = session.newest(peer);
  const seen = native.recordsAfter(peer, from);
  const started = Date.now();
  await session.openLoad(state, peer);
  const listMs = Date.now() - started;
  assert.deepEqual([loadOf(peer).Selected.RunId, loadOf(peer).Selected.Sequence], [twin, 1], 'the newest save first');
  const rows = await readRows(state, peer);
  assert.equal(listed({rows, expected: expectedRows(saves)}), null, 'the rows of the lists');
  const refusedRows = await refuseBad(state, peer, saves);
  const unknown = await refuseUnknown(state, peer, saves.find(entry => entry.Sequence === 8));
  const text = JSON.stringify(seen());
  assert(text.includes('UnknownContent') && !text.includes(UnknownItem), 'no record names the unknown item');
  assert.equal(paths(JSON.stringify(seen().map(row => row.persistence)), [state.directory, folder]), null,
    'the list shows no path');
  assert.equal(removed({before, after: records.hashes(folder), gone: []}), null, 'reading changes no file');

  const held = await deletes(state, peer, folder);
  await press(state, peer, 'escape');
  await menu(state, peer);
  const used = await entries(state, peer);
  // The list was empty, so these are the exit saves of the runs that the entries started: two alone and two hosted.
  const left = records.hashes(folder);
  assert(Object.keys(left).length === EntryRuns && Object.keys(left).every(file => file.endsWith('/00000001-exit.kzsave')),
    'each left run wrote one exit save: ' + Object.keys(left));

  await lostRun(state);
  await click(state, peer, 'DefeatScreen/LoadSave');
  const lost = await session.seen(state, peer, row => row.persistence.Load?.Reading === false,
    'the list after the defeat');
  assert.deepEqual([lost.persistence.Load.Runs, records.hashes(folder)], [EntryRuns, left], 'a lost run writes no save');
  await press(state, peer, 'escape');
  await menu(state, peer);
  await session.restart(state, 'solo', undefined, session.quitByMouse);
  return native.evidence(state, id, [peer], {rows, listMs, refusedRows, unknown, held,
    entries: [...used, 'Quit by mouse']});
}

module.exports = {run, allowanceMs, listed, removed, nearlyLost, fall, readRows};
