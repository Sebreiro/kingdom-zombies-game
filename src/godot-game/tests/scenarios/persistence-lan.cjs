'use strict';

// What the rows with guests share: the LAN screen as a player reads it, a named hosted run, and every text that a guest
// got. Importing this file starts no process.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const network = require('../../tools/lan-checks/network.cjs');
const {helpers: native} = require('./survivors-headless.cjs');
const session = require('./persistence-session.cjs');
const {paths} = require('./persistence-prohibitions.cjs');
const {pieces: {first}} = require('./campaign-prohibitions.cjs');

const {seen, newest} = session;
const browserOf = row => row.persistence.Browser;
/** Presses a button of the game by its path. */
const activate = (state, peer, control) => network.activate(peer, state, Date.now() + 5000, control);

/** Opens the LAN screen from the main menu. */
async function openBrowser(state, peer) {
  await activate(state, peer, 'Menu/Join');
  return seen(state, peer, row => browserOf(row), 'the LAN screen');
}

/** The hosted run of this group in the list of a player, with the number of its row, or null. */
function ownRow(row, port) {
  const index = (row.discoveryRows ?? []).findIndex(entry => entry.Port === port);
  return index < 0 || !browserOf(row)?.Rows[index] ? null
    : {index, ...row.persistence.Sessions[index], texts: browserOf(row).Rows[index]};
}

/**
 * Starts one more player beside the four roles of the group, with a profile of its own, and opens its LAN screen. A row
 * ends it with `dismiss`, so no later row can meet it.
 */
async function extra(state, role, project = state.project) {
  const peer = network.launch({...state, project}, role, state.port);
  state.peers.push(peer);
  await seen(state, peer, row => row.pid === peer.pid && row.profile?.PlayerId === peer.profile, 'the menu');
  return {peer, screen: await openBrowser(state, peer)};
}

/**
 * Starts a second game with the profile of a role that runs. Its files go to the folder `second`. A row ends it with
 * `dismiss`.
 */
async function second(state, role) {
  const directory = path.join(state.directory, 'second');
  fs.mkdirSync(directory);
  const peer = network.launch({...state, directory}, role, state.port, path.dirname(session.savesOf(state, role)));
  state.peers.push(peer);
  try {
    await seen(state, peer, row => row.pid === peer.pid && row.profile?.PlayerId === peer.profile, 'the menu');
  } catch (error) {
    await dismiss(state, peer).catch(() => {});
    throw error;
  }
  return peer;
}

async function dismiss(state, peer) {
  await network.stop(peer, state, Date.now() + 7000);
  await session.gone(state, peer);
}

/** Waits until the list of a player shows the hosted run of this group in a way that `wanted` accepts. */
async function listed(state, peer, wanted, label) {
  let found = null;
  await seen(state, peer, row => (found = ownRow(row, state.port)) && wanted(found), label);
  return found;
}

/** Puts the focus on the row of the hosted run and gives the LAN screen after it. */
async function choose(state, peer) {
  const {index} = await listed(state, peer, () => true, 'the row of the host');
  const name = 'Session' + index;
  await native.inject(state, peer, {action: 'focus', control: 'Browser/Scroll/Rows/' + name});
  const {frame} = newest(peer);
  return browserOf(await seen(state, peer, row => row.frame > frame + 1 && browserOf(row)?.Focused === name,
    'the focus on the row of the host'));
}

/** Types an address and presses Join address. */
async function askAddress(state, peer, address) {
  await native.inject(state, peer, {action: 'address', address});
  await activate(state, peer, 'Browser/JoinAddress');
}

/** Hosts a run with a name. */
async function host(state, name) {
  const {peer} = await native.enter(state, 'host', null,
    async () => session.fill(state, state.peers.find(entry => entry.role === 'host'), 'Setup/Name', name));
  assert.equal(newest(peer).persistence.RunName, name, 'the name of the run');
  return peer;
}

/** The addresses that no save may hold: the ones of this computer and the one that the players type. */
const knownAddresses = port => ['127.0.0.1:' + port, ':' + port, ...Object.values(os.networkInterfaces()).flat()
  .map(entry => entry.address)];

// The first line of every engine log. Its web address reads like the letter of a drive.
const engineLine = /^Godot Engine v\S+ - https:\/\/godotengine\.org$/;

/**
 * Null when no record and no line of the log of a guest shows a path of the host, else the first one. It also gives how
 * many lines it read, because a check of nothing would pass too.
 */
function guestTexts(peer, roots) {
  let count = 0;
  for (const name of ['frames.ndjson', 'console.log']) {
    const file = path.join(peer.directory, name);
    const text = name === 'console.log' && !fs.existsSync(file) ? peer.output : fs.readFileSync(file, 'utf8');
    for (const line of text.split('\n').filter(entry => entry.trim() && !engineLine.test(entry.trim()))) {
      count++;
      const fault = paths(line, roots);
      if (fault) return {count, fault: peer.role + ' ' + name + ' line ' + count + ': ' + fault};
    }
  }
  return {count, fault: null};
}

const nameOf = peer => newest(peer).profile.DisplayName;
const aboutPlayers = ['Joined', 'Left', 'Lost'];
const readsOf = row => (row.persistence?.Notices ?? []).filter(({Type}) => aboutPlayers.includes(Type))
  .map(({Text}) => Text);

/**
 * Follows what a player reads about the other players from now on. Each call gives all of it, in the order in which it
 * came to the screen. A text that stands already counts too, so a row waits for `quiet` first where that matters.
 */
function listen(peer) {
  const read = native.recordsAfter(peer, newest(peer));
  const heard = [];
  return () => {
    for (const row of read()) {
      for (const text of readsOf(row)) if (!heard.includes(text)) heard.push(text);
    }
    return [...heard];
  };
}

/** Waits until no notice about a player stands on the screen of a player. */
const quiet = (state, peer) => seen(state, peer, row => !readsOf(row).length, 'no notice about a player');

/** Waits until a player has read a text and gives everything that it read since `listen`. */
async function heardBy(state, peer, listener, text) {
  let all = [];
  await seen(state, peer, () => (all = listener()).includes(text), 'the notice "' + text + '"');
  return all;
}

/**
 * Null when every guest read exactly what the host read after the guest came in, without anything about itself. Else
 * what is wrong. `host` is what the host read, in order.
 */
const agreeOn = (host, guests) => first(guests, ({role, name, heard}) => {
  const came = host.indexOf(name + ' joined');
  if (came < 0) return 'the host did not read that ' + name + ' joined';
  const wanted = host.slice(came + 1).filter(text => text !== name + ' left');
  return JSON.stringify(heard) === JSON.stringify(wanted) ? null
    : role + ' read "' + heard.join('", "') + '" and not "' + wanted.join('", "') + '"';
});

module.exports = {nameOf, listen, quiet, heardBy, agreeOn, activate, browserOf, openBrowser, extra, second, dismiss, ownRow, listed, choose, askAddress, host,
  knownAddresses, guestTexts};
