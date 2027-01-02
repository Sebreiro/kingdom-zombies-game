'use strict';

// The run saves itself at each dawn. The clock goes on during a save, a failure stays on the screen, and a loaded
// autosave repeats nothing.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const network = require('../../../tools/lan-checks/network.cjs');
const {helpers: native} = require('../survivors-headless.cjs');
const {helpers: camp} = require('../camp-headless.cjs');
const session = require('../persistence-session.cjs');
const {hashes, readSave, savesIn} = require('../persistence-records.cjs');

const id = 'persistence.headless.saves';
const allowanceMs = 60_000;
// The days of this row in the private copy of the game: no attack before night 9, so none ends the run.
const Times = {daylightSeconds: 90, nightSeconds: 30, openingWaveFreeDays: 8, firstScheduledNight: 9};
const DayMs = (Times.daylightSeconds + Times.nightSeconds) * 1000;
const BeforeMs = 2000;
// Before the held dawn there is more time, because the game must stop the save first.
const HeldBeforeMs = 20_000;
const HeldForMs = 1000;
const FailedForMs = 10_000;
// Longer than each notice that goes away by itself.
const ReadMs = 4500;
const Dawns = 5;
const Kept = 3;

const {escape, enter, down} = {escape: 4194305, enter: 4194309, down: 4194322};
const elapsedOf = row => row.survivors.World.Elapsed;
const folderOf = (state, peer) => path.join(session.savesOf(state, peer.role),
  session.newest(peer).persistence.RunId);
const nameOf = save => path.basename(save.file);
const kinds = row => row.persistence.Notices.map(({Type}) => Type);

/**
 * Null when five dawns left what they must, else what is wrong. A dawn has its `day`, the time `at` which it comes, the
 * time of the first frame that `shown` it, the time in its file and the name of the file. `manuals` and `files` are the
 * check sums by name, and `files` has everything in the folder. `hold` tells of the dawn that came during a save.
 */
function fiveDawns({dawns, manuals, files, hold}) {
  if (dawns?.length !== Dawns) return 'there are ' + dawns?.length + ' dawns';
  for (const [index, {day, at, shown, saved, name}] of dawns.entries()) {
    if (![day, at, shown, saved].every(Number.isFinite) || !name) return 'dawn ' + (index + 1) + ' has no whole record';
    if (day !== index + 2) return 'dawn ' + (index + 1) + ' has day ' + day;
    if (shown < at || shown >= at + BeforeMs) return 'dawn ' + (index + 1) + ' was seen at ' + shown;
    if (saved !== shown) return 'dawn ' + (index + 1) + ' has the time ' + saved + ' and not ' + shown;
  }
  const names = Object.keys(manuals ?? {});
  if (names.length !== 2) return 'there are ' + names.length + ' manual saves';
  if (!hold || !Number.isFinite(hold.pressed) || !Number.isFinite(hold.released)) return 'no save was held';
  if (hold.released - hold.pressed < HeldForMs) return 'the clock stood while the save was held';
  if (hold.busy !== 'Saving in progress. Try again in a moment.') return 'the second press showed ' + hold.busy;
  if (hold.order?.join() !== [names[1], dawns[1].name].join()) return 'the held saves came as ' + hold.order;
  const wanted = [...names, ...dawns.slice(-Kept).map(({name}) => name)].sort();
  const found = Object.keys(files ?? {}).sort();
  if (found.join() !== wanted.join()) return 'the folder has ' + found + ' and not ' + wanted;
  const changed = names.find(name => files[name] !== manuals[name]);
  return changed ? changed + ' has changed' : null;
}

// Runs with the short days and puts the old file back, because all rows of the group share the copy.
async function withShortDays(state, run) {
  const file = path.join(state.project, 'content/config/time.json');
  const before = fs.readFileSync(file);
  fs.writeFileSync(file, JSON.stringify({...JSON.parse(before), ...Times}, null, 2));
  try {
    return await run();
  } finally {
    fs.writeFileSync(file, before);
  }
}

// The record of one autosave: its file, and the first of the frames that were already in the new day.
function told(dawn, rows, save) {
  const {header, body} = readSave(save.file);
  const at = dawn * DayMs;
  const shown = rows.find(row => elapsedOf(row) >= at);
  assert.equal(header.kind, 'dawn', 'the kind of the autosave');
  return {day: header.day, at, shown: shown && elapsedOf(shown), saved: body.run.Elapsed, name: nameOf(save)};
}

// How long the player reads that the game saves, and how long the save itself takes.
function lengths(rows) {
  const first = rows.findIndex(row => row.persistence.Save.Progress === 'Saving');
  const done = rows.findIndex((row, index) => index > first && row.persistence.Save.Progress !== 'Saving');
  const shown = rows.findIndex(row => kinds(row).includes('Saved'));
  const time = index => rows[index]?.nowMilliseconds - rows[first]?.nowMilliseconds;
  return {saveMs: time(done), noticeMs: time(shown)};
}

// Steps over a dawn and waits for its autosave.
async function crossDawn(state, peer, dawn) {
  const folder = folderOf(state, peer);
  // The world goes on in real time, so this wait comes first. After the step there is no time to lose.
  await session.seen(state, peer, row => kinds(row).length === 0, 'no notice before dawn ' + dawn);
  await camp.advance(state, peer, dawn * DayMs - BeforeMs);
  const known = savesIn(folder).map(nameOf);
  const read = native.recordsAfter(peer, session.newest(peer));
  const rows = [];
  await camp.step(state, peer, BeforeMs, 'over dawn ' + dawn);
  await session.seen(state, peer, () => {
    rows.push(...read());
    return rows.some(row => kinds(row).includes('Saved'));
  }, 'the notice of autosave ' + dawn);
  const added = savesIn(folder).filter(save => !known.includes(nameOf(save)));
  assert.equal(added.length, 1, 'dawn ' + dawn + ' wrote ' + added.length + ' saves');
  const notices = rows.flatMap(row => row.persistence.Notices).map(({Type, Text, Place}) => [Type, Text, Place].join());
  assert.deepEqual([...new Set(notices)], ['Saving,Saving…,Stack', 'Saved,Autosaved,Stack'], 'the notices of dawn '
    + dawn);
  return {...told(dawn, rows, added[0]), ...lengths(rows)};
}

async function openMenu(state, peer) {
  await session.press(state, peer, escape);
  return session.seen(state, peer, row => row.runMenu?.Page === 'Main', 'the run menu');
}

async function closeMenu(state, peer) {
  await session.press(state, peer, escape);
  return session.seen(state, peer, row => !row.runMenu.Open, 'the closed run menu');
}

// Presses Save game, stops that save after half of its bytes, and lets a dawn come before it goes on.
async function heldDawn(state, peer, dawn) {
  const folder = folderOf(state, peer);
  const answer = path.join(peer.directory, 'save.held');
  const known = savesIn(folder).map(nameOf);
  const before = hashes(folder);
  await camp.advance(state, peer, dawn * DayMs - HeldBeforeMs);
  await openMenu(state, peer);
  await session.press(state, peer, down);
  const request = path.join(peer.directory, 'save.hold');
  const read = native.recordsAfter(peer, session.newest(peer));
  try {
    fs.writeFileSync(request + '.new', 'half');
    fs.renameSync(request + '.new', request);
    await session.press(state, peer, enter);
    await session.seen(state, peer, () => fs.existsSync(answer), 'the held save');
    const pressed = elapsedOf(session.newest(peer));
    await camp.step(state, peer, HeldForMs, 'while the save is held');
    await session.press(state, peer, enter);
    const {runMenu} = session.newest(peer);
    await camp.advance(state, peer, dawn * DayMs - BeforeMs);
    await camp.step(state, peer, BeforeMs, 'over dawn ' + dawn + ' while the save is held');
    await camp.step(state, peer, BeforeMs, 'the time after the dawn');
    const released = elapsedOf(session.newest(peer));
    assert(fs.existsSync(answer), 'SAVE_HELD the save went on by itself');
    assert.deepEqual(savesIn(folder).map(nameOf), known, 'no new save while one is held');
    const {Save} = session.newest(peer).persistence;
    fs.writeFileSync(path.join(peer.directory, 'save.go'), '');
    await session.seen(state, peer, row => row.persistence.Save.Number === Save.Number + 2, 'both saves');
    const added = savesIn(folder).filter(save => !known.includes(nameOf(save)));
    assert.deepEqual(added.map(({kind}) => kind), ['manual', 'dawn'], 'the saves after the hold');
    const after = hashes(folder);
    for (const [name, sum] of Object.entries(before)) assert.equal(after[name], sum, name + ' is unchanged');
    await closeMenu(state, peer);
    return {hold: {pressed, released, busy: runMenu.SaveLine, order: added.map(nameOf)}, manual: added[0],
      dawn: told(dawn, read(), added[1])};
  } finally {
    // The worker of a failed row must not wait for a minute, and no later save may take a request without an answer.
    fs.rmSync(request, {force: true});
    if (fs.existsSync(answer)) fs.writeFileSync(path.join(peer.directory, 'save.go'), '');
  }
}

// Crosses a dawn whose autosave cannot be written, and gives its notice after the time in which others go away.
async function failedDawn(state, peer, dawn) {
  await camp.advance(state, peer, dawn * DayMs - BeforeMs);
  await camp.step(state, peer, BeforeMs, 'over dawn ' + dawn + ' without a folder');
  const first = await session.seen(state, peer, row => kinds(row).includes('SaveFailed'), 'the failed autosave');
  const read = native.recordsAfter(peer, first);
  await camp.step(state, peer, FailedForMs, 'the failure stays');
  const last = await session.seen(state, peer, row => row.nowMilliseconds >= first.nowMilliseconds + ReadMs,
    'the failure after its time');
  assert(elapsedOf(last) - elapsedOf(first) >= FailedForMs, 'the failure did not see the steps');
  const rows = read();
  assert(rows.length > 0 && rows.every(row => kinds(row).includes('SaveFailed')), 'the failure went away');
  const [{Text, Place}] = last.persistence.Notices;
  assert.deepEqual([kinds(last), Place], [['SaveFailed'], 'Stack'], 'only the failure is left');
  assert.match(Text, /^Autosave failed: .+\.$/, 'the text of the failure');
  return Text;
}

// Two autosaves fail while a file stands in the place of the folder. The first failure goes away with the menu that
// shows it, the second one with Dismiss.
async function failures(state, peer) {
  const folder = folderOf(state, peer);
  const aside = path.join(state.directory, 'saves-aside');
  const kept = hashes(folder);
  fs.renameSync(folder, aside);
  try {
    fs.writeFileSync(folder, '');
    const first = await failedDawn(state, peer, Dawns + 1);
    const menu = await openMenu(state, peer);
    assert.equal(menu.runMenu.SaveLine, first, 'the line of the menu and the notice');
    assert.deepEqual(kinds(menu), ['SaveFailed'], 'the notice over the menu');
    const closed = await closeMenu(state, peer);
    assert.deepEqual(kinds(closed), [], 'the failure goes away with the menu');

    const second = await failedDawn(state, peer, Dawns + 2);
    const before = session.newest(peer);
    const clicked = native.recordsAfter(peer, before);
    for (const pressed of [true, false]) {
      await network.input(peer, state, Date.now() + 5000, {action: 'click-control', control: 'Notices/Dismiss',
        pressed});
    }
    const gone = await session.seen(state, peer, row => kinds(row).length === 0, 'the dismissed failure');
    await session.seen(state, peer, row => row.frame > gone.frame + 5, 'frames after Dismiss');
    // The survivor may turn to the pointer, which is a move. A blow has an aim and an action of its own.
    const after = clicked();
    assert(after.length > 5 && after.every(row => row.runAction?.kind !== 'attack'), 'Dismiss is no blow');
    assert.deepEqual(after.at(-1).aim, before.aim, 'Dismiss gives no aim');
    return {first, second};
  } finally {
    fs.rmSync(folder, {force: true});
    fs.renameSync(aside, folder);
    assert.deepEqual(hashes(folder), kept, 'the saves of before the failures');
  }
}

// Loads the newest autosave and plays on. Its dawn is over, so no save may come.
async function loadDawn(state, peer) {
  const folder = folderOf(state, peer);
  const {RunId: runId} = session.newest(peer).persistence;
  const newest = savesIn(folder).findLast(({kind}) => kind === 'dawn');
  const {header, body} = readSave(newest.file);
  await native.endRun(state, peer);
  const before = hashes(folder);
  await session.openLoad(state, peer);
  const first = await session.loadRun(state, peer, {runId, sequence: newest.sequence});
  assert.equal(first.survivors.World.Clock.Day, header.day, 'the day of the loaded autosave');
  const late = elapsedOf(first) - body.run.Elapsed;
  assert(late >= 0 && late <= HeldForMs, 'the loaded run is ' + late + ' ms late');
  const last = await session.seen(state, peer, row => elapsedOf(row) >= elapsedOf(first) + HeldForMs,
    'play after the load');
  assert.deepEqual([last.persistence.Save.Progress, kinds(last)], ['Idle', []], 'no save after the load');
  assert.deepEqual(hashes(folder), before, 'a loaded autosave writes nothing');
  return {day: header.day, sequence: newest.sequence, late};
}

async function run(state) {
  return withShortDays(state, async () => {
    const {peer, first} = await native.enter(state, 'solo');
    const one = await session.saveGame(state, peer);
    const folder = folderOf(state, peer);
    const manuals = {[nameOf(one)]: hashes(folder)[nameOf(one)]};
    const dawns = [await crossDawn(state, peer, 1)];
    const {hold, manual, dawn} = await heldDawn(state, peer, 2);
    dawns.push(dawn);
    manuals[nameOf(manual)] = hashes(folder)[nameOf(manual)];
    for (let next = 3; next <= Dawns; next++) dawns.push(await crossDawn(state, peer, next));
    const files = hashes(folder);
    assert.equal(fiveDawns({dawns, manuals, files, hold}), null, 'the folder after five dawns');
    const failed = await failures(state, peer);
    const again = await session.saveGame(state, peer);
    assert.equal(again.kind, 'manual', 'the save after the failures');
    const loaded = await loadDawn(state, peer);
    return native.evidence(state, id, [peer], {first, dawns, hold, files, failed, loaded});
  });
}

module.exports = {run, allowanceMs, fiveDawns, withShortDays, DayMs};
