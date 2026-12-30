'use strict';

// What the rows of the saves share: the folder of the saves, a text in a field of the game, and the end and the new
// start of one process in the middle of a row. Importing this file starts no process.

const assert = require('node:assert/strict');
const dgram = require('node:dgram');
const fs = require('node:fs');
const path = require('node:path');
const network = require('../../tools/lan-checks/network.cjs');
const terminal = require('../../tools/lan-checks/terminal.cjs');
const {lines} = require('../../tools/lan-checks/rendered.cjs');
const {helpers: native} = require('./survivors-headless.cjs');
const {readSave, savesIn, selectSave} = require('./persistence-records.cjs');

const delay = ms => new Promise(resolve => setTimeout(resolve, ms));
const newest = peer => lines(path.join(peer.directory, 'frames.ndjson')).at(-1);

/** The folder of the saves of a role. The game makes it with the first save. */
const savesOf = (state, role) => path.join(state.directory, 'profiles', role, 'saves');

/** Writes a text into a field of the game, by the path of the field, and waits until the game has done it. */
const fill = (state, peer, control, text) => network.input(peer, state, Date.now() + 5000,
  {action: 'text', control, text});

// An ended process stays in the records of the group, but the end of the group asks only the peers for a Quit. It
// reads only their last words too, so the words of this one are read here.
function retire(state, peer) {
  state.peers = state.peers.filter(entry => entry !== peer);
  (state.launches ??= []).push(peer);
  const error = native.nativeError(peer);
  assert(!error, error);
}

/**
 * Starts a role whose process has ended once more, on the same port and the same profile folder, and waits for its
 * profile. Its files go to a folder of their own, `restart-<n>` in the folder of the run. The run root stays the same,
 * because the game takes no other one. `project` is another copy of the game than the one of the group.
 */
async function again(state, role, project = state.project) {
  assert(!state.peers.some(peer => peer.role === role), role + ' still runs');
  state.restarts = (state.restarts ?? 0) + 1;
  const directory = path.join(state.directory, 'restart-' + state.restarts);
  fs.mkdirSync(directory);
  const peer = network.launch({...state, directory, project}, role, state.port, path.dirname(savesOf(state, role)));
  state.peers.push(peer);
  await network.waitFor(state.peers.filter(entry => !entry.quitRequested), Date.now() + 15_000, () => {
    const record = newest(peer);
    return record?.pid === peer.pid && record.profile?.PlayerId === peer.profile;
  }, role + ' profile and menu after a restart');
  return peer;
}

/** Waits until a process that was asked to end has ended with code 0, and takes it out of the running ones. */
async function gone(state, peer, exitMs = 10_000) {
  const deadline = Date.now() + exitMs;
  while (!peer.exit && Date.now() < deadline) await delay(25);
  assert(peer.exit, 'RESTART_EXIT ' + peer.role + ' did not end within ' + exitMs + ' ms');
  assert.equal(peer.exit.code, 0, 'RESTART_EXIT ' + peer.role + ' ' + JSON.stringify(peer.exit));
  await network.cleanup(peer);
  retire(state, peer);
}

/** Leaves an open run, ends the process of a role with an ordinary Quit and starts it again. `quit` presses the button. */
async function restart(state, role, exitMs = 10_000, quit = network.stop) {
  const peer = state.peers.find(entry => entry.role === role);
  assert(peer, role + ' does not run');
  await native.endRun(state, peer);
  await quit(peer, state, Date.now() + 7000);
  await gone(state, peer, exitMs);
  return again(state, role);
}

// The last request to a process. It can end inside that request, so nobody waits for its answer.
function lastInput(peer, state, request) {
  terminal.requestQuit(peer);
  const file = path.join(peer.directory, 'input.request');
  fs.writeFileSync(file + '.tmp', JSON.stringify({nonce: state.nonce, sequence: ++peer.sequence, ...request}));
  fs.renameSync(file + '.tmp', file);
}

/** Presses Quit of the main menu with the mouse. */
async function quitByMouse(peer, state, deadline) {
  const click = {action: 'click-control', control: 'Menu/Quit'};
  await network.input(peer, state, deadline, {...click, pressed: true});
  lastInput(peer, state, {...click, pressed: false});
}

/** Closes the window of a game, as a player does with its cross, and waits until the process has ended by itself. */
async function closeWindow(state, peer) {
  lastInput(peer, state, {action: 'close-window'});
  await gone(state, peer);
}

/**
 * Kills a process on purpose, as a crash or a power cut would end it. terminal.cjs accepts only the cases it names.
 * After it `again` starts the same role.
 */
async function lose(state, peer, caseId, reason, end = terminal.terminateExpected) {
  await end(peer, caseId, reason);
  await network.cleanup(peer);
  retire(state, peer);
}

const keys = {escape: 4194305, enter: 4194309, down: 4194322};

// Waits for a record of one role. Any process that ends on the way fails at once.
const seen = (state, peer, predicate, label, ms = 15_000) => network.waitFor(
  state.peers.filter(entry => !entry.quitRequested), Date.now() + ms, () => {
    const row = newest(peer);
    return row && predicate(row) ? row : null;
  }, peer.role + ' ' + label);

/** Presses and releases a key and waits until the game has drawn its effect. */
async function press(state, peer, code) {
  for (const pressed of [true, false]) await network.key(peer, state, Date.now() + 5000, code, pressed);
  const {frame} = newest(peer);
  return seen(state, peer, row => row.frame > frame + 1, 'frames after a key');
}

/**
 * Saves with Save game of the run menu while the world goes on, and closes the menu again. Gives the record before the
 * press, the one that said Saved, and the new file with its content.
 */
async function saveGame(state, peer) {
  const {RunId: runId} = newest(peer).persistence;
  const folder = path.join(savesOf(state, peer.role), runId);
  const known = savesIn(folder).map(entry => entry.sequence);
  await press(state, peer, keys.escape);
  await seen(state, peer, row => row.runMenu?.Page === 'Main' && row.runMenu.Focused === 'Resume', 'the run menu');
  await press(state, peer, keys.down);
  const before = await seen(state, peer, row => row.runMenu.Focused === 'Save', 'Save game');
  await press(state, peer, keys.enter);
  const done = await seen(state, peer, row => row.persistence.Save.Number > before.persistence.Save.Number
    && row.persistence.Save.Progress !== 'Saving', 'the end of the save');
  assert.deepEqual([done.persistence.Save.Progress, done.persistence.Save.Type], ['Done', 'Manual'], 'SAVE_GAME');
  await press(state, peer, keys.escape);
  await seen(state, peer, row => !row.runMenu.Open, 'the closed run menu');
  const added = savesIn(folder).filter(entry => entry.kind === 'manual' && !known.includes(entry.sequence));
  assert.equal(added.length, 1, 'SAVE_GAME wrote ' + added.length + ' manual saves');
  return {runId, before, done, ...added[0], ...readSave(added[0].file)};
}

/**
 * Stops the time of the frames, or lets it go on. While it stands, only `fixture-step` moves the world, so two runs
 * can take exactly the same steps. The game keeps this over the end of a run, so a row lets the time go on at its end.
 */
const holdTime = (state, peer, held) => native.inject(state, peer, {action: 'fixture-hold', Held: held});

/** The role of a player in its run. Only the open run menu tells it. */
async function roleOf(state, peer) {
  await press(state, peer, keys.escape);
  const {runMenu} = await seen(state, peer, row => row.runMenu?.Open, 'the run menu');
  await press(state, peer, keys.escape);
  await seen(state, peer, row => !row.runMenu.Open, 'the closed run menu');
  return runMenu.Role;
}

/** Opens the Load screen from the main menu and waits until its list is read. */
async function openLoad(state, peer) {
  await network.activate(peer, state, Date.now() + 5000, 'Menu/Load');
  return seen(state, peer, row => row.persistence.Screen === 'Load' && row.persistence.Load.Reading === false,
    'the list of the saves');
}

/** Moves the selection of the open Load screen to a named save. */
const select = (state, peer, save) => selectSave(code => press(state, peer, code), () => newest(peer),
  {runId: save.runId, sequence: save.sequence});

/**
 * Opens the locked settings of a named save of the open Load screen and gives them. It never takes the selected row,
 * because after a Leave the newest save is the one of the exit.
 */
async function openLocked(state, peer, {hosted = false, runId, sequence} = {}) {
  if (typeof runId !== 'string' || !runId || !Number.isSafeInteger(sequence)) {
    throw new Error('LOAD_RUN_SAVE ' + runId + ' ' + sequence);
  }
  await select(state, peer, {runId, sequence});
  await network.activate(peer, state, Date.now() + 5000, hosted ? 'Load/Hosted' : 'Load/Solo');
  const form = await seen(state, peer, row => row.persistence.Screen === 'Setup', 'the locked settings of the save');
  const {Locked, CanStart} = form.persistence.Setup;
  if (Locked !== true || CanStart !== true) throw new Error('LOAD_RUN_FORM ' + JSON.stringify({Locked, CanStart}));
  return form.persistence.Setup;
}

/** Loads a named save of the open Load screen through its locked settings and gives the first record of its world. */
async function loadRun(state, peer, save) {
  await openLocked(state, peer, save);
  const read = native.recordsAfter(peer, newest(peer));
  await network.activate(peer, state, Date.now() + 5000, 'Setup/Start');
  let first = null;
  await seen(state, peer, () => first ??= read().find(row => row.ready && row.survivors?.World), 'the loaded world');
  assert.equal(first.persistence.Screen, 'World', 'LOAD_SCREEN');
  assert.equal(first.persistence.RunId, save.runId, 'LOAD_RUN');
  return first;
}

// Whether a program holds a port. The game listens on both kinds of addresses, and Windows tells that only to a socket
// that wants both too. A PC without the newer kind is asked for the older one.
const bound = (type, address, port) => new Promise(resolve => {
  const socket = dgram.createSocket(type);
  socket.once('error', error => resolve(error.code));
  socket.bind({port, address, exclusive: true}, () => socket.close(() => resolve('free')));
});

async function portTaken(port) {
  let answer = await bound('udp6', '::', port);
  if (answer !== 'free' && answer !== 'EADDRINUSE') answer = await bound('udp4', '0.0.0.0', port);
  assert(answer === 'free' || answer === 'EADDRINUSE', 'PORT_PROBE ' + answer);
  return answer === 'EADDRINUSE';
}

module.exports = {newest, again, gone, restart, quitByMouse, closeWindow, lose, fill, savesOf, seen, press, keys,
  saveGame, holdTime, roleOf, openLoad, select, openLocked, loadRun, portTaken};
