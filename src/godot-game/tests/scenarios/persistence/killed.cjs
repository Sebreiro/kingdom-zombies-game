'use strict';

// The game is killed while it writes a save. The saves of before stay, no list shows the unfinished one, and the main
// menu offers the last good one once. Volumes and keys belong to the profile, also after a kill.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const network = require('../../../tools/lan-checks/network.cjs');
const {startRun} = require('../../../tools/lan-checks/run-start.cjs');
const {helpers: native} = require('../survivors-headless.cjs');
const {helpers: camp} = require('../camp-headless.cjs');
const {helpers: campaign} = require('../campaign-headless.cjs');
const session = require('../persistence-session.cjs');
const {hashes, readSave, savesIn} = require('../persistence-records.cjs');
const {addresses, paths} = require('../persistence-prohibitions.cjs');
const {readRows} = require('./list.cjs');
const {withShortDays, DayMs} = require('./saves.cjs');

const id = 'persistence.headless.killed';
const allowanceMs = 60_000;
const role = 'solo';
const SharedMaster = 40;
const OwnMaster = 85;
const OtherMaster = 50;
const VolumeStep = 5;
const JumpKey = 74;
const RunName = 'First camp';
const HostName = 'Second camp';
const NextDawnMs = 2000;
// The world goes on for a few frames between the load and the first record of it.
const LateMs = 1000;
const codes = {...session.keys, up: 4194320, right: 4194321};
const record = 'open-run.json';
const elapsedOf = row => row.survivors.World.Elapsed;

/** The lines of a file that are complete. A game that was killed can leave half of a line at the end. */
const wholeLines = text => text.split('\n').slice(0, -1).filter(Boolean);

/** Null when every file of before is there and unchanged, else the first one that is not. More files may be there. */
function kept({before, after}) {
  if (!before || !after || !Object.keys(before).length) return 'no file to judge';
  const lost = Object.keys(before).find(name => before[name] !== after[name]);
  return lost ? lost + (Object.hasOwn(after, lost) ? ' has changed' : ' is gone') : null;
}

const kindOf = {Manual: 'manual', Autosave: 'dawn', Exit: 'exit'};

/**
 * Null when the list has exactly the wanted saves of one run, each of them good. `rows` are all rows of the list and
 * `wanted` has the number and the kind of each save. A row of another run says nothing here.
 */
function listedRun({rows, runId, wanted}) {
  if (!Array.isArray(rows) || typeof runId !== 'string' || !runId || !Array.isArray(wanted)) return 'no list to judge';
  const found = rows.filter(row => row.RunId === runId);
  const bad = found.find(row => row.Reason !== 'None' || row.Message);
  if (bad) return 'save ' + bad.Sequence + ' is shown as wrong: ' + bad.Reason;
  const text = saves => saves.map(({sequence, kind}) => sequence + ' ' + kind).sort().join(', ') || 'nothing';
  const shown = text(found.map(row => ({sequence: row.Sequence, kind: kindOf[row.Row.split(' ')[0]] ?? row.Row})));
  return shown === text(wanted) ? null : 'the list has ' + shown + ' and not ' + text(wanted);
}

/**
 * Null when the main menu offers what it must. `wanted` is null after an ordinary end, else it has the name of the run,
 * the day and the number of the save, and the mode. `keys` are the screens that Enter alone, and Down with Enter, opened
 * from there: only New solo run leads to the settings of a new run with Load game below it.
 */
function offered({row, wanted, keys}) {
  if (row?.persistence?.Screen !== 'Menu') return 'the main menu does not show';
  const {persistence: {Recovery: line}} = row;
  if (keys?.join() !== 'New run,Load') return 'the focus is not on New solo run: ' + keys;
  if (!wanted) return line ? 'the menu offers "' + line.Run + '" after an ordinary end' : null;
  if (!line) return 'the menu offers nothing after a kill';
  const {Run, SavedDay, Sequence, Hosted} = line;
  const wrong = Object.entries({Run, SavedDay, Sequence, Hosted}).find(([name, value]) => value !== wanted[name]);
  return wrong ? wrong[0] + ' of the line is ' + wrong[1] + ' and not ' + wanted[wrong[0]] : null;
}

const activate = (state, peer, control) => network.activate(peer, state, Date.now() + 5000, control);
const press = (state, peer, code) => session.press(state, peer, code);
const isMenu = row => row.persistence?.Screen === 'Menu' && !row.ready && !row.survivors && !row.runMenu?.Open;
const menu = (state, peer) => session.seen(state, peer, isMenu, 'the main menu');
const profileRoot = state => path.dirname(session.savesOf(state, role));
const recordOf = (state, peer) => path.join(profileRoot(state), peer.profile, record);

function tell(peer, name, text = '') {
  const file = path.join(peer.directory, name);
  fs.writeFileSync(file + '.new', text);
  fs.renameSync(file + '.new', file);
}

// A profile folder without any run and with the settings that all profiles shared before. The group may have used it.
async function fresh(state) {
  const running = state.peers.find(peer => peer.role === role);
  if (running) {
    await native.endRun(state, running);
    await network.stop(running, state, Date.now() + 7000);
    await session.gone(state, running);
  }
  const root = profileRoot(state);
  fs.mkdirSync(root, {recursive: true});
  for (const name of fs.readdirSync(root)) {
    if (name !== 'profiles.json') fs.rmSync(path.join(root, name), {recursive: true});
  }
  fs.writeFileSync(path.join(root, 'preferences.json'),
    JSON.stringify({schema: 1, sound: {masterPercent: SharedMaster}}));
  const peer = running ? await session.again(state, role) : await native.launch(state, role);
  await menu(state, peer);
  return peer;
}

const settingsOf = row => ({master: row.runMenu.Master, jump: row.runMenu.Bindings.Jump[0]});

// Changes the master volume, and the key for a jump when one is given, on the pages of the main menu.
async function change(state, peer, master, jump = null) {
  await activate(state, peer, 'Menu/Settings');
  const page = (name, focused) => session.seen(state, peer,
    row => row.runMenu.Page === name && row.runMenu.Focused === focused, name + ' with ' + focused);
  await page('Settings', 'Sound');
  await press(state, peer, codes.enter);
  let {runMenu} = await page('Sound', 'Master');
  assert.equal((master - runMenu.Master) % VolumeStep, 0, 'the steps of the volume');
  for (let steps = (master - runMenu.Master) / VolumeStep; steps > 0; steps--) await press(state, peer, codes.right);
  assert.equal(session.newest(peer).runMenu.Master, master, 'the chosen volume');
  await press(state, peer, codes.escape);
  await page('Settings', 'Sound');
  if (jump !== null) {
    for (const entry of ['Picture', 'Controls']) {
      await press(state, peer, codes.down);
      await page('Settings', entry);
    }
    await press(state, peer, codes.enter);
    ({runMenu} = await page('Controls', 'Binding'));
    for (let rows = 0; runMenu.BindingAction !== 'Jump'; rows++) {
      assert(rows < 40, 'the row of the jump');
      await press(state, peer, codes.down);
      ({runMenu} = session.newest(peer));
    }
    assert.equal(runMenu.BindingField, 'Primary');
    await press(state, peer, codes.enter);
    await session.seen(state, peer, row => row.runMenu.Listening, 'the field that waits for a key');
    await press(state, peer, jump);
    await session.seen(state, peer, row => !row.runMenu.Listening && row.runMenu.Bindings.Jump[0] === jump,
      'the new key');
    await press(state, peer, codes.escape);
    await page('Settings', 'Controls');
  }
  await press(state, peer, codes.escape);
  await menu(state, peer);
}

const profileIs = (state, peer, wanted, label) => session.seen(state, peer,
  row => isMenu(row) && wanted(row.profile?.PlayerId), label);

// Two profiles with their own volumes and keys. Both began with the values that all profiles shared before.
async function twoProfiles(state, peer) {
  const start = settingsOf(await menu(state, peer));
  assert.equal(start.master, SharedMaster, 'the first profile takes the shared volume');
  await change(state, peer, OwnMaster, JumpKey);
  const own = settingsOf(session.newest(peer));
  assert.deepEqual(own, {master: OwnMaster, jump: JumpKey});
  await activate(state, peer, 'Menu/NewProfile');
  await profileIs(state, peer, playerId => playerId && playerId !== peer.profile, 'the new profile');
  const other = await session.seen(state, peer, row => row.runMenu.Master === SharedMaster, 'the volume of the new one');
  assert.deepEqual(settingsOf(other), start, 'the second profile takes the shared values too');
  await change(state, peer, OtherMaster);
  await activate(state, peer, 'Menu/Profiles');
  await press(state, peer, codes.up);
  await press(state, peer, codes.enter);
  await profileIs(state, peer, playerId => playerId === peer.profile, 'the first profile again');
  const back = await session.seen(state, peer, row => row.runMenu.Master === OwnMaster, 'the volume of the first one');
  assert.deepEqual(settingsOf(back), own, 'the first profile has its own values');
  return {start, own, other: OtherMaster};
}

async function begin(state, peer, name, hosted = false) {
  await startRun({activate: control => activate(state, peer, control), record: () => session.newest(peer),
    wait: (check, label) => network.waitFor([peer], Date.now() + 15_000, check, 'solo ' + label)},
  {hosted, before: () => session.fill(state, peer, 'Setup/Name', name)});
  const row = await session.seen(state, peer, entry => entry.ready && entry.survivors?.World
    && entry.persistence.Screen === 'World', 'the run ' + name);
  assert.deepEqual([row.persistence.RunName, row.persistence.Recovery], [name, null], 'a run and no line');
  return row.persistence.RunId;
}

// Presses Save game, waits until the game stands in the middle of the file, and kills it there.
async function killInSave(state, peer, form) {
  tell(peer, 'save.hold', form);
  await press(state, peer, codes.escape);
  await session.seen(state, peer, row => row.runMenu?.Page === 'Main', 'the run menu');
  await press(state, peer, codes.down);
  await session.seen(state, peer, row => row.runMenu.Focused === 'Save', 'Save game');
  await press(state, peer, codes.enter);
  await session.seen(state, peer, () => fs.existsSync(path.join(peer.directory, 'save.held')), 'the held save');
  assert.equal(session.newest(peer).persistence.Save.Progress, 'Saving', 'the save is not done');
  return kill(state, peer, 'the game dies while it writes a save, ' + form);
}

async function kill(state, peer, reason) {
  assert(fs.existsSync(recordOf(state, peer)), 'an open run has its record');
  await session.lose(state, peer, id, reason);
  assert(fs.existsSync(recordOf(state, peer)), 'the record outlives the process');
  return session.again(state, role);
}

// Finds the focus of the main menu with keys that name no control, and ends on the Load screen.
async function byKeys(state, peer) {
  const opened = async () => {
    await press(state, peer, codes.enter);
    const {persistence: {Screen, Setup}} = await session.seen(state, peer, row => row.persistence.Screen !== 'Menu',
      'the screen after Enter');
    return Screen === 'Setup' && !Setup.Locked ? 'New run' : Screen;
  };
  const first = await opened();
  if (first !== 'New run') return [first];
  await activate(state, peer, 'Setup/Back');
  await menu(state, peer);
  await press(state, peer, codes.down);
  return [first, await opened()];
}

// Reads the list, which the game answers after the question for the line. So a line that comes has come by then.
async function look(state, peer, wanted) {
  const first = await session.seen(state, peer, row => isMenu(row) && (!wanted || row.persistence.Recovery),
    wanted ? 'the line of the main menu' : 'the main menu');
  const keys = await byKeys(state, peer);
  assert.equal(offered({row: first, wanted, keys}), null, 'the main menu');
  await session.seen(state, peer, row => row.persistence.Load?.Reading === false, 'the list of the saves');
  const rows = session.newest(peer).persistence.Load.Runs ? await readRows(state, peer) : [];
  await press(state, peer, codes.escape);
  const after = await menu(state, peer);
  assert.equal(offered({row: after, wanted, keys}), null, 'the main menu after the list');
  assert.equal(after.persistence.Message, '', 'no error');
  if (!wanted) assert(!fs.existsSync(recordOf(state, peer)), 'no record is left');
  return {rows, line: first.persistence.Recovery};
}

// Load last save: the locked form in the mode of the run, Back once, and then the run.
async function goOn(state, peer, save, hosted) {
  const open = async act => {
    await act();
    const {persistence: {Setup: setup}} = await session.seen(state, peer, row => row.persistence.Screen === 'Setup',
      'the locked form of the last save');
    assert.deepEqual([setup.Locked, setup.CanStart, setup.Name], [true, true, save.header.runName], 'the locked form');
    return setup;
  };
  await open(() => activate(state, peer, 'Menu/Recovery/Load'));
  await activate(state, peer, 'Setup/Back');
  const back = await menu(state, peer);
  assert.equal(back.persistence.Recovery?.Sequence, save.sequence, 'the line is still there after Back');
  // Enter without a named control reaches the button that opened the form.
  const setup = await open(() => press(state, peer, codes.enter));
  await activate(state, peer, 'Setup/Start');
  const row = await session.seen(state, peer, entry => entry.ready && entry.survivors?.World, 'the loaded run');
  assert.deepEqual([row.persistence.RunId, row.persistence.Recovery], [save.header.runId, null], 'the line is gone');
  const late = elapsedOf(row) - save.body.run.Elapsed;
  assert(late >= 0 && late <= LateMs, 'the loaded run is ' + late + ' ms late');
  assert.equal(await session.roleOf(state, peer), hosted ? 'Host' : 'Solo', 'the mode of the loaded run');
  return {late, side: setup.Side};
}

const wantedOf = saves => saves.map(({sequence, kind}) => ({sequence, kind}));
const lineOf = (save, hosted) => ({Run: save.header.runName, SavedDay: save.header.day, Sequence: save.sequence,
  Hosted: hosted});

// The first run: one dawn, one Save game, a kill in the middle of a file, and a kill before its last move.
async function firstRun(state, peer, own) {
  const runId = await begin(state, peer, RunName);
  const folder = path.join(session.savesOf(state, role), runId);
  await camp.advance(state, peer, DayMs - NextDawnMs);
  await camp.step(state, peer, NextDawnMs, 'over the first dawn');
  await session.seen(state, peer, () => savesIn(folder).length === 1, 'the autosave of the dawn');
  await session.seen(state, peer, row => row.persistence.Save.Progress === 'Done', 'the end of the autosave');
  const save = await session.saveGame(state, peer);
  const saves = savesIn(folder);
  assert.deepEqual(saves.map(({kind}) => kind), ['dawn', 'manual'], 'the saves of the run');
  const before = hashes(folder);
  const line = lineOf(save, false);
  const check = async label => {
    const {rows} = await look(state, peer, line);
    assert.equal(kept({before, after: hashes(folder)}), null, 'the saves of before, ' + label);
    assert.equal(listedRun({rows, runId, wanted: wantedOf(saves)}), null, 'the list, ' + label);
    assert.deepEqual(settingsOf(session.newest(peer)), own, 'the settings of the profile, ' + label);
  };

  peer = await killInSave(state, peer, 'half');
  await check('half a file');
  const loaded = await goOn(state, peer, save, false);
  peer = await killInSave(state, peer, 'whole');
  await check('a file before its move');
  await campaign.clickOn(state, peer, 'Menu/Recovery/Dismiss');
  const gone = await session.seen(state, peer, row => isMenu(row) && !row.persistence.Recovery, 'the line is gone');
  assert.equal(offered({row: gone, wanted: null, keys: await byKeys(state, peer)}), null, 'the menu after Dismiss');
  await press(state, peer, codes.escape);
  await menu(state, peer);
  peer = await session.restart(state, role);
  const {rows} = await look(state, peer, null);
  assert.equal(listedRun({rows, runId, wanted: wantedOf(saves)}), null, 'the list after Dismiss');
  return {peer, before, line, loaded};
}

// A run that was never saved leaves nothing behind.
async function neverSaved(state, peer) {
  const runId = await begin(state, peer, RunName);
  peer = await kill(state, peer, 'the game dies before the first save of the run');
  const {rows} = await look(state, peer, null);
  assert.equal(listedRun({rows, runId, wanted: []}), null, 'the list has no such run');
  return peer;
}

// An ordinary end writes the exit save and leaves no line.
async function ordinary(state, peer) {
  const runId = await begin(state, peer, RunName);
  await session.saveGame(state, peer);
  await native.endRun(state, peer);
  await menu(state, peer);
  const saves = savesIn(path.join(session.savesOf(state, role), runId));
  assert.deepEqual(saves.map(({kind}) => kind), ['manual', 'exit'], 'the saves of the run that was left');
  assert(!fs.existsSync(recordOf(state, peer)), 'the record goes with the run');
  peer = await session.restart(state, role);
  const {rows} = await look(state, peer, null);
  assert.equal(listedRun({rows, runId, wanted: wantedOf(saves)}), null, 'the list after an ordinary end');
  return peer;
}

// The line loads a hosted run as a hosted one, and the network hears of it again.
async function hostedRun(state, peer) {
  await begin(state, peer, HostName, true);
  const save = await session.saveGame(state, peer);
  peer = await kill(state, peer, 'the game of a host dies');
  const line = lineOf(save, true);
  const {rows} = await look(state, peer, line);
  assert.equal(listedRun({rows, runId: save.runId, wanted: wantedOf([save])}), null, 'the list of the host');
  await goOn(state, peer, save, true);
  const told = await session.seen(state, peer,
    row => row.discoveryRows?.find(({Port}) => Port === state.port), 'the session in the network');
  assert.equal(told.discoveryRows.find(({Port}) => Port === state.port).SessionName, HostName);
  const {header, body} = readSave(save.file);
  assert.equal(addresses(JSON.stringify({header, body}), ['127.0.0.1:' + state.port, ':' + state.port]), null,
    'no address in the save of a host');
  await native.endRun(state, peer);
  await menu(state, peer);
  assert(!fs.existsSync(recordOf(state, peer)), 'the record goes with the hosted run');
  return {peer, line};
}

async function run(state) {
  return withShortDays(state, async () => {
    const texts = [];
    let peer = await fresh(state);
    const profiles = await twoProfiles(state, peer);
    const first = await firstRun(state, peer, profiles.own);
    peer = await neverSaved(state, first.peer);
    peer = await ordinary(state, peer);
    const host = await hostedRun(state, peer);
    ({peer} = host);
    for (const file of fs.readdirSync(state.directory).filter(name => name.startsWith('restart-'))) {
      const frames = path.join(state.directory, file, role, 'frames.ndjson');
      if (!fs.existsSync(frames)) continue;
      for (const row of wholeLines(fs.readFileSync(frames, 'utf8')).map(line => JSON.parse(line))) {
        const {Message, Recovery} = row.persistence ?? {};
        const text = JSON.stringify([Message, Recovery]);
        if ((Message || Recovery) && !texts.includes(text)) texts.push(text);
      }
    }
    assert(texts.length >= 2, 'the texts of both lines');
    assert.equal(paths(texts.join('\n'), [state.directory, session.savesOf(state, role)]), null,
      'no text of the menu shows a path');
    return native.evidence(state, id, [peer], {profiles, saves: first.before, lines: [first.line, host.line],
      loaded: first.loaded, texts, steps: campaign.allSteps(state)});
  });
}

module.exports = {wholeLines, run, allowanceMs, kept, listedRun, offered};
