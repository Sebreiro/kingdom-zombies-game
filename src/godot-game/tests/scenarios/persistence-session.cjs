'use strict';

// What the rows of the saves share: the folder of the saves, a text in a field of the game, and the end and the new
// start of one process in the middle of a row. Importing this file starts no process.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const network = require('../../tools/lan-checks/network.cjs');
const terminal = require('../../tools/lan-checks/terminal.cjs');
const {lines} = require('../../tools/lan-checks/rendered.cjs');
const {helpers: native} = require('./survivors-headless.cjs');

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
  assert(!/(?:SCRIPT ERROR:|ERROR:|Unhandled exception|FATAL)/.test(peer.output),
    peer.role + ' native error ' + peer.output.slice(0, 1600));
}

/**
 * Starts a role whose process has ended once more, on the same port and the same profile folder, and waits for its
 * profile. Its files go to a folder of their own, `restart-<n>` in the folder of the run. The run root stays the same,
 * because the game takes no other one.
 */
async function again(state, role) {
  assert(!state.peers.some(peer => peer.role === role), role + ' still runs');
  state.restarts = (state.restarts ?? 0) + 1;
  const directory = path.join(state.directory, 'restart-' + state.restarts);
  fs.mkdirSync(directory);
  const peer = network.launch({...state, directory}, role, state.port, path.dirname(savesOf(state, role)));
  state.peers.push(peer);
  await network.waitFor(state.peers.filter(entry => !entry.quitRequested), Date.now() + 15_000, () => {
    const record = newest(peer);
    return record?.pid === peer.pid && record.profile?.PlayerId === peer.profile;
  }, role + ' profile and menu after a restart');
  return peer;
}

/** Leaves an open run, ends the process of a role with an ordinary Quit and starts the role again. */
async function restart(state, role, exitMs = 10_000) {
  const peer = state.peers.find(entry => entry.role === role);
  assert(peer, role + ' does not run');
  await native.endRun(state, peer);
  await network.stop(peer, state, Date.now() + 7000);
  const deadline = Date.now() + exitMs;
  while (!peer.exit && Date.now() < deadline) await delay(25);
  assert(peer.exit, 'RESTART_EXIT ' + role + ' did not end within ' + exitMs + ' ms');
  assert.equal(peer.exit.code, 0, 'RESTART_EXIT ' + role + ' ' + JSON.stringify(peer.exit));
  await network.cleanup(peer);
  retire(state, peer);
  return again(state, role);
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

module.exports = {again, restart, lose, fill, savesOf};
