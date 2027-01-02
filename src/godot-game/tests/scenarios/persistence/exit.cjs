'use strict';

// Every way out of a run: a full exit save behind another one, a save that fails with its three choices, a closed
// window, and a defeat that writes nothing. A guest stays until the host has decided.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const network = require('../../../tools/lan-checks/network.cjs');
const {GODOT_KEYS, LEAVE_STEPS} = require('../../../tools/gameplay-checks/run-menu.cjs');
const {helpers: native} = require('../survivors-headless.cjs');
const {helpers: camp} = require('../camp-headless.cjs');
const {helpers: campaign} = require('../campaign-headless.cjs');
const session = require('../persistence-session.cjs');
const {hashes, readSave, savesIn} = require('../persistence-records.cjs');
const {addresses, paths} = require('../persistence-prohibitions.cjs');
const {nearlyLost, fall} = require('./list.cjs');

const id = 'persistence.headless.exit';
const allowanceMs = 60_000;
// How long a save is held and how long the choices show, in real time and on the clock of the run.
const WaitMs = 1000;
const PlayMs = 2000;
// How long the choices after a failed exit save take no press of the mouse. The keyboard does not wait.
const GuardMs = 500;
const {down, enter} = session.keys;
const exitFile = /-exit\.kzsave$/;

const elapsedOf = row => row.survivors.World.Elapsed;

// Reads only the names, because the game holds the file of a save that it still writes.
const exitNames = (folder, runId) => fs.readdirSync(path.join(folder, runId)).filter(name => exitFile.test(name));
const isPage = page => row => row.runMenu?.Open === true && row.runMenu.Page === page;
const exitIs = (...states) => row => states.includes(row.persistence.Exit.State);
const inMenu = row => row.persistence.Screen === 'Menu' && !row.ready && !row.survivors && !row.runMenu?.Open;

/**
 * What is wrong with one full way out, or null. `rows` are the records from the question to the menu or to the end of
 * the process, `before` and `after` the check sums of the save folder with the saves of all runs, `added` the number of
 * other saves that the row wrote meanwhile, and `role` the player who left the run `runId`.
 */
function wayFault({name, runId, rows, before, after, added = 0, role}) {
  if (!name || !runId || !rows?.length || !before || !after || !role) return 'a way out has no whole record';
  // The end of the way out before stays in the records until somebody asks again.
  const asked = rows.findIndex(({persistence: {Exit}}) => Exit.State !== rows[0].persistence.Exit.State);
  const left = rows.findIndex((row, index) => index >= asked && exitIs('Leaving', 'Done')(row));
  if (asked < 0 || left < 0 || !rows.some(exitIs('Saving'))) return name + ' shows no save and no end';
  const saved = rows.findIndex(({persistence: {Save}}) => Save.Type === 'Exit' && Save.Progress === 'Done');
  if (saved < asked || saved > left) return name + ' closed the run before its save was complete';
  const pages = rows.filter(isPage('Saving'));
  if (!pages.length) return name + ' never showed the page of the save';
  const other = pages.find(row => row.runMenu.Role !== role);
  if (other) return name + ' named the role ' + other.runMenu.Role + ' and not ' + role;
  const isOwnExit = file => file.startsWith(runId + '/') && exitFile.test(file);
  const exits = Object.keys(after).filter(isOwnExit);
  if (exits.length !== 1) return name + ' left ' + exits.length + ' exit saves';
  if (Object.hasOwn(before, exits[0])) return name + ' wrote no new exit save';
  const kept = Object.keys(before).filter(file => !isOwnExit(file));
  const changed = kept.find(file => after[file] !== before[file]);
  if (changed) return name + ' changed ' + changed;
  const others = Object.keys(after).length - kept.length - 1;
  return others === added ? null : name + ' added ' + others + ' other saves';
}

// The exit save waits behind a manual one and is held itself. Each look has read the folder before the guest.
function heldFault({rows, looks}) {
  if (!rows?.length || !looks?.length) return 'no save was held';
  if (!rows.some(({persistence: {Save, Exit}}) => Exit.State === 'Saving' && Save.Type === 'Manual'
    && Save.Progress === 'Saving')) return 'the exit save never waited behind the manual save';
  const held = looks.filter(look => look.held);
  if (!(held.at(-1)?.now - held[0]?.now >= WaitMs)) return 'the exit save was not held';
  if (held.some(({saved, state, kind}) => saved || state !== 'Saving' || kind !== 'Exit')) {
    return 'the run went on its way while its save was held';
  }
  if (!(held.at(-1).clock > held[0].clock)) return 'the clock of the guest stood';
  if (looks.some(({saved, guest}) => !saved && !guest)) return 'the guest was gone before the exit save was complete';
  return looks.some(({saved}) => saved) ? null : 'no look saw the exit save';
}

// The choices showed, the run went on and stayed open, and no file changed.
function failureFault({reason, ran, taken, before, after}) {
  if (!reason || reason === 'None') return 'a failed save has no reason';
  if (!(ran >= WaitMs)) return 'the clock stood while the choices showed';
  if (taken !== true) return 'the port was closed while the choices showed';
  if (!before || !after || !Object.keys(before).length) return 'a failure has no saves to compare';
  return JSON.stringify(before) === JSON.stringify(after) ? null : 'a failed save changed the folder';
}

function defeatFault({way, before, after}) {
  if (!way || !before || !after) return 'a defeat has no whole record';
  const added = Object.keys(after).find(file => !Object.hasOwn(before, file));
  if (added) return 'the defeat with ' + way + ' wrote ' + added;
  return JSON.stringify(before) === JSON.stringify(after) ? null : 'the defeat with ' + way + ' changed a save';
}

/** Null when every way out did what it must, else what is wrong. A part without a sample is wrong too. */
function waysOut({ways, held, failures, closed, defeats}) {
  if (!ways?.length) return 'there is no full way out';
  if (!held) return 'no save was held';
  if (!failures?.length) return 'no save failed';
  if (!closed) return 'no window was closed';
  if (!(defeats?.length === 2)) return 'there are ' + defeats?.length + ' defeats';
  for (const fault of [...ways, closed].map(wayFault)) if (fault) return fault;
  const fault = heldFault(held) ?? failures.map(failureFault).find(Boolean) ?? defeats.map(defeatFault).find(Boolean);
  if (fault) return fault;
  return closed.later > 0 ? null : 'the closed window saved no later moment';
}

// Writes a request or an answer of a held save under another name first, so that the game never reads half of it.
function tell(peer, name, text = '') {
  const file = path.join(peer.directory, name);
  fs.writeFileSync(file + '.new', text);
  fs.renameSync(file + '.new', file);
}
const answered = peer => fs.existsSync(path.join(peer.directory, 'save.held'));
// Lets a held save go on. A request that the game has not answered yet is taken back, or the next save of this process
// would wait for it, and a good row after a failed one would fail too.
function release(peer) {
  fs.rmSync(path.join(peer.directory, 'save.hold'), {force: true});
  if (!peer.exit && answered(peer)) tell(peer, 'save.go');
}

// Walks through the menu to the question and says yes. It does not wait for the end of the run. With other steps it
// stops at the last one.
async function ask(state, peer, steps = LEAVE_STEPS) {
  for (const step of steps) {
    await session.press(state, peer, GODOT_KEYS[step.key]);
    if (step !== LEAVE_STEPS.at(-1)) await session.seen(state, peer, row => step.reached(row.runMenu), step.state);
  }
}

// Presses a choice of the page after a failure. The focus starts on Retry.
async function choose(state, peer, entry) {
  const order = ['Retry', 'ReturnToPlay', 'LeaveUnsaved'];
  for (const name of order.slice(1, order.indexOf(entry) + 1)) {
    await session.press(state, peer, down);
    await session.seen(state, peer, row => row.runMenu.Focused === name, 'the choice ' + name);
  }
  await session.press(state, peer, enter);
}

const failed = (state, peer, number) => session.seen(state, peer, row => exitIs('Failed')(row)
  && isPage('ExitFailed')(row) && row.persistence.Save.Number > number, 'the choices after a failed exit save');

// Tells when the choices take the mouse. Ask for it when they show.
function mouseWaits() {
  const from = Date.now();
  return () => Date.now() - from > GuardMs;
}

// Leaves with a save folder that cannot be made, and looks at the run while the choices show.
async function leaveBroken(state, peer, kept) {
  const {Number: number} = session.newest(peer).persistence.Save;
  const before = hashes(kept);
  await ask(state, peer);
  const first = await failed(state, peer, number);
  assert.deepEqual([first.runMenu.Focused, first.runMenu.Role], ['Retry', 'Host'], 'the first choice');
  const last = await session.seen(state, peer, row => elapsedOf(row) >= elapsedOf(first) + WaitMs,
    'the run goes on behind the choices');
  assert(isPage('ExitFailed')(last), 'the choices stay');
  return {reason: first.persistence.Exit.Reason, ran: elapsedOf(last) - elapsedOf(first),
    taken: await session.portTaken(state.port), before, after: hashes(kept), number: first.persistence.Save.Number};
}

// Puts a file in the place of the save folder while `run` goes on. `mend` puts the folder back before the end.
async function withBrokenFolder(folder, run) {
  const kept = folder + '.kept';
  fs.renameSync(folder, kept);
  fs.writeFileSync(folder, '');
  const mend = () => {
    if (!fs.existsSync(kept)) return;
    fs.rmSync(folder, {force: true});
    fs.renameSync(kept, folder);
  };
  try {
    return await run(kept, mend);
  } finally {
    mend();
  }
}

// The one exit save of the run, whose content has no address of a player.
function exitSave(state, folder, runId) {
  const saves = savesIn(path.join(folder, runId)).filter(({kind}) => kind === 'exit');
  assert.equal(saves.length, 1, 'one exit save');
  const {header, body} = readSave(saves[0].file);
  assert.equal(addresses(JSON.stringify({header, body}), ['127.0.0.1:' + state.port, ':' + state.port]), null,
    'no address in the exit save');
  return {runId, ...saves[0], header, body};
}

async function loadHosted(state, peer, save) {
  await session.openLoad(state, peer);
  const first = await session.loadRun(state, peer, {hosted: save.header.kind === 'exit', runId: save.runId,
    sequence: save.sequence});
  const late = elapsedOf(first) - save.body.run.Elapsed;
  assert(late >= 0 && late <= WaitMs, 'the loaded run is ' + late + ' ms late');
  return first;
}

// Leaves while a manual save is held, so the exit save waits for its turn. Then holds that one too. The guest plays on
// until the file is complete, and then reads that the host ended the session.
async function leaveBehindASave(state, peer, folder) {
  const {RunId: runId} = session.newest(peer).persistence;
  const before = hashes(folder);
  const guest = await native.join(state, 'guest-1');
  const guestRows = native.recordsAfter(guest, null);
  await session.press(state, peer, session.keys.escape);
  await session.seen(state, peer, isPage('Main'), 'the run menu');
  await session.press(state, peer, down);
  tell(peer, 'save.hold', 'half');
  await session.press(state, peer, enter);
  await session.seen(state, peer, () => answered(peer), 'the held manual save');
  try {
    tell(peer, 'save.hold', 'half');
    await session.press(state, peer, session.keys.escape);
    await session.seen(state, peer, row => !row.runMenu.Open, 'the closed run menu');
    const read = native.recordsAfter(peer, session.newest(peer));
    await ask(state, peer);
    await session.seen(state, peer, exitIs('Saving'), 'the exit save waits');
    assert.equal(session.newest(peer).persistence.Save.Type, 'Manual', 'the manual save is still held');
    tell(peer, 'save.go');
    await session.seen(state, peer, row => row.persistence.Save.Type === 'Exit' && answered(peer), 'the held exit save');
    const looks = [];
    const look = held => {
      const saved = exitNames(folder, runId).length > 0;
      const {persistence: {Exit, Save}} = session.newest(peer);
      const row = session.newest(guest);
      looks.push({held, saved, state: Exit.State, kind: Save.Type, guest: row.ready === true && !row.error,
        clock: row.survivors?.World?.Elapsed ?? null, now: Date.now()});
      return looks.at(-1);
    };
    await session.seen(state, peer, () => look(true).now - looks[0].now >= WaitMs, 'the exit save stays held');
    assert.equal(await session.portTaken(state.port), true, 'the port is open while the save is held');
    tell(peer, 'save.go');
    await session.seen(state, peer, () => look(false).saved, 'the complete exit save');
    await session.seen(state, peer, row => exitIs('Done')(row) && inMenu(row), 'the main menu');
    const told = await session.seen(state, guest, row => row.error === 'HostEnded', 'the end of the host');
    const rows = read();
    const shown = guestRows().map(({error, persistence, runMenu}) => ({error, persistence, runMenu}));
    assert.equal(paths(JSON.stringify(shown), [state.directory, path.dirname(folder)]), null, 'a guest reads no path');
    await network.stop(guest, state, Date.now() + 7000);
    await session.gone(state, guest);
    return {guest, told: told.error, held: {rows, looks}, way: {name: 'leave', runId, role: 'Host', rows, before,
      after: hashes(folder), added: 1}, save: exitSave(state, folder, runId)};
  } finally {
    release(peer);
  }
}

// Presses three times at once, first the button that leaves and then the one that tries again, while the save folder is
// broken. The second and the third press come when the choices show, and one of them can lie below the pointer. They
// reach nothing, and a click after half a second counts. Every choice gets a second press. Only Retry gets the third one:
// on a busy PC it can come after the half second, and then the same page shows again and the row tries once more.
async function doubleClicks(state, peer, folder) {
  const button = name => 'RunMenu/Center/Card/Backing/Column/' + name;
  await withBrokenFolder(folder, async () => {
    await ask(state, peer, LEAVE_STEPS.slice(0, -2));
    for (const name of ['LeavePage/Confirm', 'ExitPage/Retry']) {
      const {Number: number} = session.newest(peer).persistence.Save;
      await campaign.clickOn(state, peer, button(name));
      let {persistence: {Save}} = await failed(state, peer, number);
      for (let tries = 1; ; tries++) {
        const third = await campaign.pressAgain(state, peer, button('ExitPage/Retry'), [true, false]);
        if (third.persistence.Save.Number === Save.Number) break;
        assert(tries < 3, 'a third press after ' + name + ' chose Retry');
        ({persistence: {Save}} = await failed(state, peer, Save.Number));
      }
      const isOpen = mouseWaits();
      for (const choice of ['LeaveUnsaved', 'ReturnToPlay', 'Retry']) {
        const row = await campaign.pressAgain(state, peer, button('ExitPage/' + choice));
        assert.deepEqual([row.ready, row.persistence.Exit.State, row.persistence.Save.Number, row.runMenu.Page],
          [true, 'Failed', Save.Number, 'ExitFailed'], 'a double click on ' + name + ' chose ' + choice);
      }
      await session.seen(state, peer, isOpen, 'the choices take the mouse');
    }
    await campaign.clickOn(state, peer, button('ExitPage/ReturnToPlay'));
    await session.seen(state, peer, row => !row.runMenu.Open && row.persistence.Exit.State === 'Idle',
      'a single click plays on');
  });
}

// Fails, tries again, plays on, and leaves in the end with the folder put back.
async function failAndRepair(state, peer, folder, runId) {
  const failures = [];
  const before = hashes(folder);
  await withBrokenFolder(folder, async (kept, mend) => {
    const first = await leaveBroken(state, peer, kept);
    await choose(state, peer, 'Retry');
    const again = await failed(state, peer, first.number);
    assert.equal(again.persistence.Exit.Reason, first.reason, 'Retry fails with the same reason');
    await native.inject(state, peer, {action: 'close-window'});
    const still = await session.seen(state, peer, row => row.frame > again.frame + 10, 'frames after a close request');
    assert.deepEqual([still.persistence.Exit, still.persistence.Save.Number, still.runMenu.Page],
      [again.persistence.Exit, again.persistence.Save.Number, 'ExitFailed'], 'a close request changes nothing');
    await choose(state, peer, 'ReturnToPlay');
    await session.seen(state, peer, row => !row.runMenu.Open && row.persistence.Exit.State === 'Idle', 'play goes on');
    const from = native.actor(session.newest(peer)).X;
    await camp.move(state, peer, native.key.right, row => native.actor(row).X > from, 'a step after the return');
    failures.push(first, await leaveBroken(state, peer, kept));
    mend();
  });
  const read = native.recordsAfter(peer, session.newest(peer));
  await choose(state, peer, 'Retry');
  await session.seen(state, peer, row => exitIs('Done')(row) && inMenu(row), 'the main menu after Retry');
  return {failures, way: {name: 'retry', runId, role: 'Host', rows: read(), before, after: hashes(folder)},
    save: exitSave(state, folder, runId)};
}

async function leaveUnsaved(state, peer, folder) {
  const before = hashes(folder);
  const failure = await withBrokenFolder(folder, async kept => {
    const found = await leaveBroken(state, peer, kept);
    await choose(state, peer, 'LeaveUnsaved');
    await session.seen(state, peer, inMenu, 'the main menu without a save');
    return found;
  });
  assert.deepEqual(hashes(folder), before, 'leaving without a save changes no file');
  return failure;
}

async function closeInRun(state, peer, folder, save) {
  const first = await loadHosted(state, peer, save);
  await session.seen(state, peer, row => elapsedOf(row) >= elapsedOf(first) + PlayMs, 'play before the window closes');
  const before = hashes(folder);
  const read = native.recordsAfter(peer, session.newest(peer));
  await session.closeWindow(state, peer);
  const next = exitSave(state, folder, save.runId);
  return {save: next, closed: {name: 'the closed window', runId: save.runId, role: 'Host', rows: read(), before,
    after: hashes(folder), later: next.body.run.Elapsed - save.body.run.Elapsed}};
}

// Clicks the first button of the defeat screen and waits for the frames after it.
async function pressMainMenu(state, peer) {
  for (const pressed of [true, false]) {
    await native.inject(state, peer, {action: 'click-control', control: 'DefeatScreen/MainMenu', pressed});
  }
  const {frame} = session.newest(peer);
  return session.seen(state, peer, row => row.frame > frame + 5, 'frames after Main menu');
}

// The camp falls while the exit save of the moment before is written.
async function fallDuringTheSave(state, folder) {
  const peer = await nearlyLost(state);
  const {RunId: runId} = session.newest(peer).persistence;
  try {
    tell(peer, 'save.hold', 'half');
    await ask(state, peer);
    await session.seen(state, peer, row => exitIs('Saving')(row) && answered(peer),
      'the held exit save before the fall');
    await fall(state, peer);
    const closed = await pressMainMenu(state, peer);
    assert.deepEqual([closed.persistence.Screen, closed.persistence.Save.Progress, exitNames(folder, runId).length,
      answered(peer)], ['Defeat', 'Saving', 0, true], 'the buttons wait for the file');
    tell(peer, 'save.go');
    await session.seen(state, peer, row => row.persistence.Save.Progress !== 'Saving', 'the end of the held save');
    const {header, body} = exitSave(state, folder, runId);
    assert.deepEqual([header.result, body.run.Campaign.Outcome.DefeatAt], ['in-progress', null],
      'the save is from before the defeat');
    const before = hashes(folder);
    await pressMainMenu(state, peer);
    await session.seen(state, peer, inMenu, 'the main menu after the defeat');
    return {way: 'a held save', before, after: hashes(folder)};
  } finally {
    release(peer);
  }
}

async function closeAfterTheFall(state, folder) {
  const peer = await nearlyLost(state);
  await fall(state, peer);
  const before = hashes(folder);
  await session.closeWindow(state, peer);
  return {way: 'a closed window', before, after: hashes(folder)};
}

async function run(state) {
  const peer = await native.launch(state, 'solo');
  await network.startGame(peer, state, Date.now() + 15_000, {hosted: true});
  const first = await session.seen(state, peer, row => row.ready && row.survivors?.World, 'the hosted run');
  const {runId} = await session.saveGame(state, peer);
  const folder = session.savesOf(state, 'solo');

  const {guest, told, held, way, save} = await leaveBehindASave(state, peer, folder);
  await loadHosted(state, peer, save);
  await doubleClicks(state, peer, folder);
  const repaired = await failAndRepair(state, peer, folder, runId);
  await loadHosted(state, peer, repaired.save);
  const unsaved = await leaveUnsaved(state, peer, folder);
  const {closed, save: last} = await closeInRun(state, peer, folder, repaired.save);

  const fresh = await session.again(state, 'solo');
  await session.openLoad(state, fresh);
  const alone = await session.loadRun(state, fresh, {runId: last.runId, sequence: last.sequence});
  assert.equal(await session.roleOf(state, fresh), 'Solo', 'the loaded run is alone');
  await native.endRun(state, fresh);
  const defeats = [await fallDuringTheSave(state, folder), await closeAfterTheFall(state, folder)];
  await session.again(state, 'solo');

  const sample = {ways: [way, repaired.way], held, failures: [...repaired.failures, unsaved], closed, defeats};
  assert.equal(waysOut(sample), null, 'every way out');
  const brief = ({rows, ...rest}) => ({...rest, frames: rows.length});
  return native.evidence(state, id, [peer, guest, fresh], {first, told, looks: held.looks, ways: sample.ways.map(brief),
    failures: sample.failures, closed: brief(closed), alone: elapsedOf(alone), defeats});
}

module.exports = {run, allowanceMs, waysOut, tell, answered, release, withBrokenFolder, mouseWaits};
