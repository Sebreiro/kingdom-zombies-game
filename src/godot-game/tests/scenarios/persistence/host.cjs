'use strict';

// Only the host saves. The list counts the players up to the full run, a fifth one is refused, and the guests act and
// walk while the host saves.

const assert = require('node:assert/strict');
const path = require('node:path');
const network = require('../../../tools/lan-checks/network.cjs');
const {helpers: native} = require('../survivors-headless.cjs');
const {helpers: camp} = require('../camp-headless.cjs');
const session = require('../persistence-session.cjs');
const {hashes, highest, readSave, savesIn} = require('../persistence-records.cjs');
const {addresses} = require('../persistence-prohibitions.cjs');
const {pieces: {judge, first}} = require('../campaign-prohibitions.cjs');
const lan = require('../persistence-guests.cjs');

const id = 'persistence.headless.lan.host';
const allowanceMs = 60_000;
const RunName = 'Case camp';
const FullText = 'This session is full.';
const Outsider = 'guest-4';
const guestRoles = ['guest-1', 'guest-2', 'guest-3'];
// The entries of the run menu of a guest, from the first one down.
const GuestEntries = ['Resume', 'Sound', 'Picture', 'Controls', 'Leave', 'Quit'];
// What a changed guest asks for. The host knows no such request.
const Crafted = ['save', 'load', 'settings'];
const elapsedOf = row => row.survivors.World.Elapsed;

/** Null when the list counted one, three and four of four players and closed only the full run, else what is wrong. */
const counted = judge({looks: [{Players: 'number', Limit: 'number', State: 'anyText', texts: ['text'],
  CanJoin: 'flag'}]}, ({looks}) => {
  const players = looks.map(look => look.Players).join();
  if (players !== '1,3,4') return 'the list counted ' + players;
  return first(looks, ({Players, Limit, State, texts, CanJoin}) => {
    const full = Players === 4;
    if (Limit !== 4 || !texts.includes(Players + '/4 players · In progress')) {
      return 'the row reads ' + texts.join(' | ');
    }
    if (State !== (full ? 'Full' : '') || !texts.includes(full ? 'Full' : 'Can join')) {
      return Players + ' players say ' + (State || 'open') + ': ' + texts.join(' | ');
    }
    return CanJoin === !full ? null : 'Join session is ' + (CanJoin ? 'on' : 'off') + ' with ' + Players + ' players';
  });
});

/** Null when only the save of the host changed its folder and every clock went on meanwhile, else what is wrong. */
const onlyHostSaves = judge({start: {}, before: {}, after: {}, added: 'text', entries: ['text'],
  refused: 'number', clocks: [{role: 'text', from: 'number', to: 'number', walked: 'number'}]},
({start, before, after, added, entries, refused, clocks}) => {
  if (refused !== 2 * Crafted.length) return 'the host refused ' + refused + ' crafted requests';
  if (JSON.stringify(start) !== JSON.stringify(before)) return 'the save folder changed before the host saved';
  if (entries.join() !== GuestEntries.join()) return 'the menu of a guest has ' + entries.join();
  const wrong = Object.keys(before).find(file => after[file] !== before[file]);
  if (wrong) return 'the save of the host changed ' + wrong;
  const more = Object.keys(after).filter(file => !Object.hasOwn(before, file));
  if (more.join() !== added) return 'the host added ' + more.join() + ' and not ' + added;
  if (clocks.length !== 4) return 'there are ' + clocks.length + ' clocks';
  return first(clocks, ({role, from, to, walked}) => !(to > from) ? 'the clock of ' + role + ' stood'
    : role !== 'host' && walked === 0 ? role + ' did not walk' : null);
});

// Goes down through the open run menu once and gives the entries it stops at.
async function menuEntries(state, peer) {
  await session.press(state, peer, session.keys.escape);
  const {runMenu} = await session.seen(state, peer, row => row.runMenu?.Page === 'Main', 'the run menu of a guest');
  assert.equal(runMenu.Role, 'Guest', 'the role in the run menu');
  const entries = [runMenu.Focused];
  for (let step = 0; step < 10; step++) {
    await session.press(state, peer, session.keys.down);
    const {Focused} = session.newest(peer).runMenu;
    if (Focused === entries[0]) break;
    entries.push(Focused);
  }
  await session.press(state, peer, session.keys.escape);
  await session.seen(state, peer, row => !row.runMenu.Open, 'the closed run menu');
  return entries;
}

async function look(state, peer, players) {
  const row = await lan.listed(state, peer, entry => entry.Players === players, players + ' players in the list');
  const {CanJoin} = await lan.choose(state, peer);
  return {...row, CanJoin};
}

// Sends every crafted request twice from the guest and gives how many the host refused.
async function craft(state, guest, host) {
  const count = row => (row.events ?? []).filter(note => note === 'packet-rejected:invalid').length;
  const known = count(session.newest(host));
  for (const kind of [...Crafted, ...Crafted]) {
    await native.inject(state, guest, {action: 'survivors-action', kind, request: {}});
  }
  const row = await session.seen(state, host, entry => count(entry) >= known + 2 * Crafted.length,
    'every crafted request is refused');
  return count(row) - known;
}

// Rings the bell of the main building with a request of the guest, and the host hears it.
async function ringBell(state, guest, host) {
  await camp.toMain(state, guest);
  await camp.openCamp(state, guest);
  const result = await camp.campAction(state, guest, 'camp-bell', {}, 'Accepted');
  await session.seen(state, host, row => camp.workOf(row, 'main')?.Alarm === true, 'the bell of the guest');
  await camp.closeCamp(state, guest);
  return result.runAction.status;
}

const cleanSave = (file, known) => {
  const {header, body} = readSave(file);
  assert.equal(addresses(JSON.stringify({header, body}), known), null, 'no address in ' + path.basename(file));
  return header;
};

// The host saves while each guest holds a key to walk.
async function saveWhileTheyWalk(state, host, guests) {
  const place = peer => native.actor(session.newest(peer)).X;
  const starts = guests.map(place);
  for (const guest of guests) await network.key(guest, state, Date.now() + 5000, native.key.right, true);
  const from = [host, ...guests].map(peer => elapsedOf(session.newest(peer)));
  try {
    const save = await session.saveGame(state, host);
    for (const [index, peer] of [host, ...guests].entries()) {
      await session.seen(state, peer, row => elapsedOf(row) > from[index]
        && (peer === host || native.actor(row).X !== starts[index - 1]), 'play goes on during the save');
    }
    return {save, clocks: [host, ...guests].map((peer, index) => ({role: peer.role, from: from[index],
      to: elapsedOf(session.newest(peer)), walked: peer === host ? 0 : place(peer) - starts[index - 1]}))};
  } finally {
    for (const guest of guests) await network.key(guest, state, Date.now() + 5000, native.key.right, false);
  }
}

async function run(state) {
  const {peer: waiting} = await lan.extra(state, Outsider);
  const host = await lan.host(state, RunName);
  const folder = session.savesOf(state, 'host');
  const start = hashes(folder);
  const looks = [await look(state, waiting, 1)];
  const guests = [];
  for (const role of guestRoles) {
    guests.push(await native.join(state, role));
    if (guests.length > 1) looks.push(await look(state, waiting, guests.length + 1));
  }
  assert.equal(counted({looks}), null, 'the count of the players');

  await lan.askAddress(state, waiting, '127.0.0.1:' + state.port);
  const end = await session.seen(state, waiting, row => row.persistence.End.Reason
    && lan.browserOf(row)?.Focused === 'Address', 'the answer to the fifth player');
  assert.deepEqual([end.persistence.End.Reason, lan.browserOf(end).Feedback, end.snapshot ?? null],
    ['Full', FullText, null], 'the fifth player');
  assert.equal(session.newest(host).snapshot.Participants.length, 4, 'four players');

  const [guest] = guests;
  const entries = await menuEntries(state, guest);
  const refused = await craft(state, guest, host);
  const bell = await ringBell(state, guest, host);
  const before = hashes(folder);
  const {save, clocks} = await saveWhileTheyWalk(state, host, guests);
  const known = lan.knownAddresses(state.port);
  assert.equal(save.sequence, highest(path.join(folder, save.runId)), 'the newest save has the highest number');
  cleanSave(save.file, known);
  const added = save.runId + '/' + path.basename(save.file);
  const sample = {start, before, after: hashes(folder), added, entries, refused, clocks};
  assert.equal(onlyHostSaves(sample), null, 'only the host saves');

  await native.endRun(state, host);
  const exits = savesIn(path.join(folder, save.runId)).filter(({kind}) => kind === 'exit');
  assert.equal(exits.length, 1, 'one exit save');
  cleanSave(exits[0].file, known);
  for (const peer of guests) {
    await session.seen(state, peer, row => row.persistence.Screen === 'Menu'
      && row.persistence.End.Reason === 'HostEnded', 'the end of the host');
  }
  const roots = [path.join(state.directory, 'host'), path.dirname(folder)];
  const texts = [...guests, waiting].map(peer => lan.guestTexts(peer, roots));
  assert.deepEqual(texts.map(entry => entry.fault), texts.map(() => null), 'no guest reads a path of the host');
  await lan.dismiss(state, waiting);
  return native.evidence(state, id, [host, ...guests, waiting], {looks, fifth: end.persistence.End, bell, ...sample,
    header: save.header, textLines: texts.map(entry => entry.count)});
}

module.exports = {run, allowanceMs, counted, onlyHostSaves};
