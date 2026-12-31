'use strict';

// The settings of a run: a new run with changed values, Load game without a name, the save with the locked form after a
// file was edited, broken files, a host whose port another program holds, and the settings after a defeat.

const assert = require('node:assert/strict');
const crypto = require('node:crypto');
const dgram = require('node:dgram');
const fs = require('node:fs');
const path = require('node:path');
const network = require('../../../tools/lan-checks/network.cjs');
const {openStart} = require('../../../tools/lan-checks/run-start.cjs');
const {helpers: native} = require('../survivors-headless.cjs');
const {helpers: camp} = require('../camp-headless.cjs');
const {helpers: campaign, nightWaves} = require('../campaign-headless.cjs');
const {pieces: {judge, maybeEmpty, first}} = require('../campaign-prohibitions.cjs');
const {copy} = require('../survivors-rendered.cjs');
const session = require('../persistence-session.cjs');
const {hashes, highest, readSave, savesIn} = require('../persistence-records.cjs');
const {addresses, paths} = require('../persistence-prohibitions.cjs');
const {nearlyLost, fall} = require('./list.cjs');

const id = 'persistence.headless.settings';
const allowanceMs = 60_000;
const settingNames = ['StartNight', 'DayLength', 'NightLength', 'StageDays', 'NightWaves', 'RetaliationWaves'];
const Shipped = {StartNight: '2', DayLength: '10', NightLength: '5', StageDays: '3', NightWaves: '100',
  RetaliationWaves: '100'};
const FirstNight = 4;
const NightWaves = 10;
const RunName = 'Case camp';
const HostName = 'Case camp for all';
const EditedSeconds = 300;
const WrongLength = 'five';
const NoName = 'Enter a display name to continue.';
// 10 percent of the 6 or 12 zombies of a wave, rounded to a whole number.
const Smallest = 1;
// A host tells its session once a second, so this is long enough to hear one that should not be there.
const SilentMs = 2500;
// What the engine and then the game write when the port of a host cannot be opened.
const PortErrors = ["ERROR: Couldn't create an ENet host.", 'Recoverable scene entry: ENET_ERROR:CantCreate'];
const field = name => 'Setup/Rows/List/' + name + '/Field';
const elapsedOf = row => row.survivors.World.Elapsed;

/**
 * Null when the run had no regular wave before its first night, and in that night one wave at each side with the
 * expected number of zombies. `nights` are the nights of `nightOf`, and `zombies` has each zombie that the run showed.
 */
const firstWave = judge({firstNight: 'number', nights: [{day: 'number', firstNight: 'number'}],
  zombies: [{Id: 'text', WaveId: 'text'}]}, ({firstNight, nights, zombies}) => {
  const days = nights.map(night => night.day).join();
  const wanted = Array.from({length: firstNight}, (_, index) => index + 1).join();
  if (days !== wanted) return 'the nights are ' + days + ' and not ' + wanted;
  const wrong = first(nights, night => night.firstNight === firstNight ? nightWaves(night)
    : 'night ' + night.day + ' is judged for a first wave in night ' + night.firstNight);
  if (wrong) return wrong;
  const last = nights.at(-1);
  const waves = last.waves.filter(wave => wave.Kind === 'Regular');
  if (!waves.length) return 'night ' + firstNight + ' has no wave';
  const stranger = zombies.find(zombie => zombie.WaveId.startsWith('wave.regular.')
    && !waves.some(wave => wave.Id === zombie.WaveId));
  if (stranger) return stranger.Id + ' came with ' + stranger.WaveId;
  return first(waves, wave => {
    const {length} = zombies.filter(zombie => zombie.WaveId === wave.Id);
    return length === last.expected.Count ? null : wave.Id + ' has ' + length + ' zombies';
  });
});

const formShape = {Locked: 'flag', CanStart: 'flag', Name: 'text',
  Values: Object.fromEntries(settingNames.map(name => [name, 'text']))};

/** Null when the locked form shows exactly the settings that its save holds, else the first difference. */
const lockedForm = judge({setup: formShape, save: {header: {runName: 'text'}, body: {settings: {startNight: 'number',
  daySeconds: 'number', nightSeconds: 'number', stageDays: 'number', nightWavePercent: 'number',
  retaliationPercent: 'number'}}}}, ({setup, save: {header, body: {settings}}}) => {
  if (!setup.Locked) return 'the form is not locked';
  if (!setup.CanStart) return 'the save cannot start';
  if (setup.Name !== header.runName) return 'the name is ' + setup.Name;
  const saved = {StartNight: settings.startNight, DayLength: settings.daySeconds / 60,
    NightLength: settings.nightSeconds / 60, StageDays: settings.stageDays, NightWaves: settings.nightWavePercent,
    RetaliationWaves: settings.retaliationPercent};
  const wrong = settingNames.find(name => setup.Values[name] !== String(saved[name]));
  return wrong ? wrong + ' is ' + setup.Values[wrong] + ' and not ' + saved[wrong] : null;
});

/**
 * Null when the panel shows the file, the field, the value and the reason of the first wrong value, and no folder.
 * `label` is the word of the screen for the field.
 */
const fourParts = judge({side: ['text'], errors: [{File: 'text', Field: 'text', Value: 'text', Reason: 'text'}],
  roots: ['text'], wanted: {file: 'text', field: 'text', label: 'text', value: 'text', reason: 'text', text: 'text'}},
({side, errors: [error], roots, wanted}) => {
  const {File, Field, Value, Reason} = error;
  const found = [File, Field, Value, Reason].join(' | ');
  const right = [wanted.file, wanted.field, wanted.value, wanted.reason].join(' | ');
  if (found !== right) return 'the error is ' + found + ' and not ' + right;
  const shown = paths(side.join('\n'), roots);
  if (shown) return shown;
  const lines = [['file', wanted.file], ['field', wanted.label], ['value', wanted.value], ['reason', wanted.text]]
    .map(([name, value]) => copy('config.error.' + name) + ': ' + value);
  const missing = lines.findIndex((line, index) => side[index] !== line);
  return missing < 0 ? null : 'line ' + missing + ' is ' + side[missing] + ' and not ' + lines[missing];
});

/**
 * Null when no session of this port was announced for long enough after a start that failed. `rows` are the records
 * with what this computer heard from the network.
 */
const silent = judge({port: 'number', ms: 'number', rows: [{nowMilliseconds: 'number', ready: 'flag',
  discoveryRows: maybeEmpty({Port: 'number', SessionName: 'text'})}]}, ({port, ms, rows}) => {
  const span = rows.at(-1).nowMilliseconds - rows[0].nowMilliseconds;
  if (span < ms) return 'heard only for ' + span + ' ms';
  if (rows.some(row => row.ready)) return 'a run opened';
  const told = rows.flatMap(row => row.discoveryRows).find(row => row.Port === port);
  return told ? 'the session ' + told.SessionName + ' is announced' : null;
});

/** Null when the clock of a run stands where days and nights of these lengths put it. */
const clockFits = judge({elapsed: 'number', dayMs: 'number', nightMs: 'number', clock: {Day: 'number', Night: 'flag'}},
  ({elapsed, dayMs, nightMs, clock}) => {
    const day = Math.floor(elapsed / (dayMs + nightMs)) + 1;
    const night = elapsed % (dayMs + nightMs) >= dayMs;
    return clock.Day === day && clock.Night === night ? null
      : 'day ' + clock.Day + (clock.Night ? ' night' : '') + ' and not ' + day + (night ? ' night' : '');
  });

const setupOf = peer => session.newest(peer).persistence.Setup;
const click = (state, peer, control) => campaign.clickOn(state, peer, control);
const activate = (state, peer, control) => network.activate(peer, state, Date.now() + 5000, control);
const form = (state, peer, predicate, label) => session.seen(state, peer,
  row => row.persistence.Screen === 'Setup' && predicate(row.persistence.Setup), label);
const menu = (state, peer) => session.seen(state, peer,
  row => row.persistence.Screen === 'Menu' && !row.ready && !row.survivors, 'the main menu');

async function openNew(state, peer, hosted = false) {
  const {found} = await openStart({activate: control => activate(state, peer, control),
    record: () => session.newest(peer),
    wait: (check, name) => network.waitFor([peer], Date.now() + 15_000, check, 'solo ' + name)}, {hosted});
  assert.equal(found, 'settings', 'a new run shows its settings first');
  const row = await form(state, peer, setup => !setup.Starting, 'the settings of a new run');
  assert.deepEqual([row.persistence.Setup.Locked, row.persistence.Setup.Focused], [false, 'Start'], 'a new form');
  return row.persistence.Setup;
}

const world = (state, peer, label) => session.seen(state, peer,
  row => row.persistence.Screen === 'World' && row.ready && row.survivors?.World, label);

const reasonText = (reason, values = {}) => copy('config.reason.' + reason, values);

// A double click on a button that opens the settings changes none of them: the buttons of a value can lie below the
// pointer now. The next click counts.
async function openTwice(state, peer, control, label) {
  await click(state, peer, control);
  const row = await form(state, peer, setup => !setup.Starting, label);
  for (const name of ['DayLength', 'StageDays']) {
    const {persistence: {Setup}} = await campaign.pressAgain(state, peer, 'Setup/Rows/List/' + name + '/Plus');
    assert.deepEqual(Setup?.Values, row.persistence.Setup.Values, 'a double click on ' + control + ' changed a value');
  }
  return row;
}

async function doubleClick(state, peer) {
  await openTwice(state, peer, 'Menu/Start', 'the settings after a double click');
  await click(state, peer, 'Setup/Rows/List/DayLength/Plus');
  await form(state, peer, setup => Number(setup.Values.DayLength) > Number(Shipped.DayLength),
    'a single click counts');
  await click(state, peer, 'Setup/Back');
  await menu(state, peer);
}

// The form of a new run: the shipped values, what it refuses, and the corrected values.
async function fillForm(state, peer, roots) {
  const shipped = await openNew(state, peer);
  assert.deepEqual([shipped.Values, shipped.Errors, shipped.Side, shipped.CanStart], [Shipped, [], [], true],
    'the shipped values');
  await session.fill(state, peer, field('StartNight'), '31');
  const {persistence: {Setup: wrong}} = await form(state, peer, setup => setup.Errors.length > 0, 'the wrong night');
  const reason = 'config.reason.whole-range';
  const text = reasonText('whole-range', {minimum: '1', maximum: '30'});
  assert.equal(fourParts({side: wrong.Side, errors: wrong.Errors, roots, wanted: {file: 'time.json',
    field: 'StartNight', label: copy('run-settings.start-night'), value: '31', reason, text}}), null, 'four parts');
  assert.equal(wrong.CanStart, false, 'Start is off with a wrong night');
  await click(state, peer, 'Setup/Start');
  assert.deepEqual([session.newest(peer).persistence.Screen, setupOf(peer).Starting], ['Setup', false],
    'Start does nothing');
  await session.fill(state, peer, field('StartNight'), String(FirstNight));
  await form(state, peer, setup => setup.CanStart, 'the corrected night');

  await session.fill(state, peer, 'Setup/Name', '');
  const {persistence: {Setup: empty}} = await form(state, peer, setup => setup.Errors.length > 0, 'the empty name');
  assert.deepEqual([empty.Errors.map(({Row, Reason}) => [Row, Reason]), empty.CanStart],
    [[['Name', 'config.reason.name-empty']], false], 'a run needs a name');
  assert(empty.Side.some(line => line.endsWith(': ' + reasonText('name-empty'))), 'the reason of the empty name');
  await session.fill(state, peer, 'Setup/Name', RunName);
  await session.fill(state, peer, field('NightWaves'), String(NightWaves));
  const {persistence: {Setup: ready}} = await form(state, peer, setup => setup.CanStart
    && setup.Values.NightWaves === String(NightWaves), 'the corrected form');
  assert.deepEqual([ready.Values, ready.Name], [{...Shipped, StartNight: String(FirstNight),
    NightWaves: String(NightWaves)}, RunName], 'the values of the host');
  return {shipped: shipped.Values, wrong: wrong.Side, empty: empty.Side, chosen: ready.Values};
}

// Passes the nights up to the first wave and gives what each one had.
async function passNights(state, peer) {
  const content = campaign.campaignContent(state.root);
  content.time.firstScheduledNight = FirstNight;
  const [dayMs, nightMs] = [content.time.daylightSeconds * 1000, content.time.nightSeconds * 1000];
  const regular = {Count: Smallest, WindowMs: content.progression.regular.releaseSeconds * 1000};
  const duskOf = day => (day - 1) * (dayMs + nightMs) + dayMs;
  const nights = [];
  for (let day = 1; day <= FirstNight; day++) {
    const dusk = duskOf(day);
    await campaign.passTo(state, peer, dusk - 30_000, [dusk]);
    await campaign.freshAudit(state, peer);
    const after = day < FirstNight ? nightMs + 1000 : regular.WindowMs + 5000;
    await campaign.passTo(state, peer, dusk + after, [dusk, dusk + nightMs]);
    await campaign.freshAudit(state, peer);
    const Stage = Math.floor((day - 1) / content.time.escalationIntervalDays);
    nights.push(campaign.nightOf(content, campaign.auditRows(peer), day, {...regular, Stage}));
  }
  const zombies = campaign.spawnsOf(campaign.auditRows(peer)).map(({Id, WaveId}) => ({Id, WaveId}));
  assert.equal(firstWave({firstNight: FirstNight, nights, zombies}), null, 'the first wave of the run');
  return {nights: nights.map(({day, waves}) => ({day, waves: waves.map(wave => wave.Id)})), zombies};
}

// The file of the day length in the private copy of the game.
function timeFile(state) {
  const file = path.join(state.project, 'content/config/time.json');
  const shipped = fs.readFileSync(file);
  const sum = () => crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
  const before = sum();
  return {
    write: daylightSeconds => fs.writeFileSync(file,
      JSON.stringify({...JSON.parse(shipped), daylightSeconds}, null, 2)),
    restore() {
      fs.writeFileSync(file, shipped);
      assert.equal(sum(), before, 'the shipped file is back');
    },
  };
}

// The save of the run in its locked form, which nothing changes, and then the run itself.
async function loadLocked(state, peer, save) {
  await session.openLoad(state, peer);
  await session.select(state, peer, save);
  const pressed = session.newest(peer);
  const read = native.recordsAfter(peer, pressed);
  const loaded = await session.loadRun(state, peer, {runId: save.runId, sequence: save.sequence});
  const setups = read().map(row => row.persistence.Setup).filter(Boolean);
  for (const setup of setups.filter(entry => !entry.Starting)) {
    assert.equal(lockedForm({setup, save}), null, 'the locked form');
  }
  assert(setups.length, 'the locked form was shown');
  const {daySeconds, nightSeconds} = save.body.settings;
  const later = await session.seen(state, peer, row => elapsedOf(row) > elapsedOf(loaded), 'the loaded run goes on');
  for (const row of [loaded, later]) {
    assert.equal(clockFits({elapsed: elapsedOf(row), dayMs: daySeconds * 1000, nightMs: nightSeconds * 1000,
      clock: row.survivors.World.Clock}), null, 'the clock of the loaded run');
  }
  return {values: setups[0].Values, clock: loaded.survivors.World.Clock, elapsed: elapsedOf(loaded)};
}

// Shows the locked form of a save and leaves it with Back. It has no field and no button for a value, and the keys that
// change a value in a new form change none here. Two presses of Tab lead round Start and Back.
async function lookLocked(state, peer, save) {
  await session.openLoad(state, peer);
  const setup = await session.openLocked(state, peer, save);
  assert.equal(lockedForm({setup, save}), null, 'the locked form');
  const {up, down, tab, five} = {...campaign.menuCodes, tab: 4194306, five: 53};
  for (const code of [up, down, five, tab, up, down, five, tab]) await session.press(state, peer, code);
  assert.deepEqual([setupOf(peer).Values, setupOf(peer).Focused], [setup.Values, 'Start'], 'nothing can be changed');
  await activate(state, peer, 'Setup/Back');
  await session.seen(state, peer, row => row.persistence.Screen === 'Load', 'the list after Back');
  await session.press(state, peer, session.keys.escape);
  await menu(state, peer);
}

// Load game asks for a name like New run and Join. Without one the main menu stays and says so, and no save is blamed.
async function emptyName(state, peer) {
  const {profile} = session.newest(peer);
  await session.fill(state, peer, 'Menu/Name', '');
  await activate(state, peer, 'Menu/Load');
  const {frame} = session.newest(peer);
  const row = await session.seen(state, peer, entry => entry.frame > frame + 1, 'frames after Load game');
  assert.deepEqual([row.persistence.Screen, row.profileError], ['Menu', NoName], 'Load game without a name');
  await session.fill(state, peer, 'Menu/Name', profile.DisplayName);
  await session.openLoad(state, peer);
  await session.press(state, peer, session.keys.escape);
  await menu(state, peer);
}

// The session file of this computer is wrong. A host reads that and not that the save is bad, and with the corrected
// file the next press of Start opens the save. The file is not part of a save.
async function brokenSession(state, peer, save, roots) {
  const file = path.join(state.project, 'content/config/session-save.json');
  const shipped = fs.readFileSync(file, 'utf8');
  const wrong = JSON.parse(shipped);
  wrong.session.connectionLossSeconds = WrongLength;
  const own = path.join(roots[1], save.runId);
  const before = hashes(own);
  await session.openLoad(state, peer);
  await session.openLocked(state, peer, {...save, hosted: true});
  let shown;
  try {
    fs.writeFileSync(file, JSON.stringify(wrong, null, 2));
    await activate(state, peer, 'Setup/Start');
    const field = 'session.connectionLossSeconds';
    ({persistence: {Setup: shown}} = await form(state, peer, setup => !setup.Starting && setup.Errors.length > 0,
      'the wrong session file'));
    assert.equal(fourParts({side: shown.Side, errors: shown.Errors, roots, wanted: {file: 'session-save.json', field,
      label: field, value: WrongLength, reason: 'config.reason.number', text: reasonText('number')}}), null,
    'the parts of the session file');
    assert.deepEqual([shown.Locked, shown.CanStart, shown.Focused], [true, true, 'Start'], 'the form stays');
    assert.deepEqual(hashes(own), before, 'the save stays as it is');
  } finally {
    fs.writeFileSync(file, shipped);
  }
  await activate(state, peer, 'Setup/Start');
  await world(state, peer, 'the hosted run after the correction');
  await native.endRun(state, peer);
  await menu(state, peer);
  return shown.Side;
}

// A text in the place of the day length. The press of Start reads the files again, so the corrected one opens the run.
async function brokenFile(state, peer, time, roots) {
  time.write(WrongLength);
  const broken = await openNew(state, peer, true);
  assert.equal(fourParts({side: broken.Side, errors: broken.Errors, roots, wanted: {file: 'time.json',
    field: 'daylightSeconds', label: 'daylightSeconds', value: WrongLength, reason: 'config.reason.number',
    text: reasonText('number')}}), null, 'the parts of the wrong file');
  assert.deepEqual(broken.Values, {...Shipped, DayLength: ''}, 'five rows show their values');
  await click(state, peer, 'Setup/Rows/List/DayLength/Plus');
  await click(state, peer, field('DayLength'));
  assert.deepEqual([setupOf(peer).Values.DayLength, setupOf(peer).Focused], ['', 'Start'], 'the empty row is off');
  time.write(EditedSeconds);
  await activate(state, peer, 'Setup/Start');
  await world(state, peer, 'the run with the corrected file');
  await campaign.passTo(state, peer, EditedSeconds * 1000 + 1000);
  const row = session.newest(peer);
  assert.equal(clockFits({elapsed: elapsedOf(row), dayMs: EditedSeconds * 1000, nightMs: 300_000,
    clock: row.survivors.World.Clock}), null, 'the clock of the edited day');
  await native.endRun(state, peer);
  await menu(state, peer);
  return broken.Side;
}

// Holds a port as another program would. The game listens on both kinds of addresses.
async function holdPort(port) {
  const take = (type, address) => new Promise((resolve, reject) => {
    const socket = dgram.createSocket(type);
    socket.once('error', reject);
    socket.bind({port, address, exclusive: true}, () => resolve(socket));
  });
  const socket = await take('udp6', '::').catch(() => take('udp4', '0.0.0.0'));
  return () => new Promise(resolve => socket.close(resolve));
}

const ownRows = (state, row) => row.discoveryRows.filter(entry => entry.Port === state.port);

// A host whose port is taken stays on the settings with a reason, and nobody hears of a session.
async function heldPort(state, peer) {
  await session.seen(state, peer, row => !ownRows(state, row).length, 'the end of the last session in the network');
  const release = await holdPort(state.port);
  let failed;
  try {
    await openNew(state, peer, true);
    await session.fill(state, peer, 'Setup/Name', HostName);
    await session.fill(state, peer, field('StageDays'), '5');
    const {persistence: {Setup: before}} = await form(state, peer, setup => setup.Values.StageDays === '5'
      && setup.Name === HostName, 'the values of the host');
    const read = native.recordsAfter(peer, session.newest(peer));
    (peer.expectedErrors ??= []).push(...PortErrors);
    await activate(state, peer, 'Setup/Start');
    const {nowMilliseconds: from, persistence: {Setup: after}} = await form(state, peer,
      setup => !setup.Starting && setup.Side.length > 0, 'the reason of the failed start');
    assert.deepEqual(after.Side, [copy('run-settings.error.network')], 'the reason of the failed start');
    assert.deepEqual([after.Values, after.Name, after.Focused, after.CanStart],
      [before.Values, HostName, 'Start', true], 'the values stay');
    await session.seen(state, peer, row => row.nowMilliseconds >= from + SilentMs, 'time to hear a session');
    const rows = read().map(({nowMilliseconds, ready, discoveryRows}) => ({nowMilliseconds, ready, discoveryRows}));
    assert.equal(silent({port: state.port, ms: SilentMs, rows}), null, 'nobody hears of a session');
    failed = after.Side;
  } finally {
    await release();
  }
  await activate(state, peer, 'Setup/Start');
  await world(state, peer, 'the hosted run on the free port');
  const told = await session.seen(state, peer, row => ownRows(state, row).length > 0, 'the session in the network');
  assert.equal(ownRows(state, told)[0].SessionName, HostName, 'the session has the name of the run');
  await native.endRun(state, peer);
  await menu(state, peer);
  return {failed, session: HostName};
}

// New run on the defeat screen opens the settings too. Back leads to the main menu, and no run opens.
async function afterDefeat(state, peer) {
  await fall(state, await nearlyLost(state));
  const {ready, survivors, persistence: {Setup: setup}} = await openTwice(state, peer, 'DefeatScreen/NewRun',
    'the settings after a defeat');
  assert.deepEqual([ready, survivors, setup.Locked, setup.Focused, setup.CanStart], [false, null, false, 'Start', true],
    'a new form after a defeat');
  await activate(state, peer, 'Setup/Back');
  await menu(state, peer);
  return setup.Values;
}

async function run(state) {
  const peer = await native.launch(state, 'solo');
  const folder = session.savesOf(state, 'solo');
  const roots = [state.directory, folder];
  const all = native.recordsAfter(peer, session.newest(peer));
  const errors = [];
  // Reads what came since the last call, so that no long list of records stays in memory.
  const collect = () => {
    for (const {persistence} of all()) {
      const text = JSON.stringify(persistence.Setup?.Side ?? []);
      if (persistence.Setup?.Side.length && !errors.includes(text)) errors.push(text);
    }
  };
  const time = timeFile(state);
  try {
    // The process can have the audit of an earlier run, which says nothing about this one.
    peer.auditFrom = 0;
    peer.auditFrom = fs.existsSync(path.join(peer.directory, 'campaign-audit.ndjson'))
      ? campaign.auditRows(peer).length : 0;
    await doubleClick(state, peer);
    const filled = await fillForm(state, peer, roots);
    await activate(state, peer, 'Setup/Start');
    const opened = await world(state, peer, 'the run with the values of the host');
    collect();
    const nights = await passNights(state, peer);
    const {runId} = await session.saveGame(state, peer);
    const own = path.join(folder, runId);
    const sequence = highest(own);
    await native.endRun(state, peer);
    await menu(state, peer);
    const kept = savesIn(own).filter(({kind}) => kind !== 'dawn').map(({kind, sequence: number}) => [kind, number]);
    assert.deepEqual(kept.sort(([, a], [, b]) => a - b), [['manual', sequence], ['exit', sequence + 1]],
      'one manual save and one of the exit');
    const {file} = savesIn(own).find(entry => entry.sequence === sequence);
    const save = {runId, sequence, ...readSave(file)};
    assert.equal(save.header.runName, RunName, 'the save has the name of the run');

    time.write(EditedSeconds);
    const files = hashes(folder);
    await emptyName(state, peer);
    await lookLocked(state, peer, save);
    assert.deepEqual(hashes(folder), files, 'looking at a save writes nothing');
    const loaded = await loadLocked(state, peer, save);
    await native.endRun(state, peer);
    await menu(state, peer);
    const wrongSession = await brokenSession(state, peer, save, roots);
    const edited = await openNew(state, peer);
    assert.deepEqual(edited.Values, {...Shipped, DayLength: String(EditedSeconds / 60)}, 'a new run takes the edit');
    await activate(state, peer, 'Setup/Back');
    await menu(state, peer);
    collect();

    const broken = await brokenFile(state, peer, time, roots);
    const host = await heldPort(state, peer);
    const defeat = await afterDefeat(state, peer);
    collect();
    assert(errors.length >= 4, 'the errors of the case: ' + errors.length);
    assert.equal(paths(errors.join('\n'), roots), null, 'no error shows a path');
    assert.equal(addresses(JSON.stringify({header: save.header, body: save.body}),
      ['127.0.0.1:' + state.port, ':' + state.port]), null, 'no address in the save');
    return native.evidence(state, id, [peer], {first: opened, filled, nights, sequence, loaded, wrongSession,
      edited: edited.Values, broken, host, defeat, errors, steps: campaign.allSteps(state)});
  } finally {
    time.restore();
  }
}

module.exports = {run, allowanceMs, firstWave, lockedForm, fourParts, silent, clockFits};
