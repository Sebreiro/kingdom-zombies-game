'use strict';

// A player who comes back has the same survivor with the same items, also after a save and a load, and reads it. A
// second game with the profile of a connected player is refused, and that player plays on.

const assert = require('node:assert/strict');
const path = require('node:path');
const network = require('../../../tools/lan-checks/network.cjs');
const {entryText} = require('../../../tools/lan-checks/entry-text.cjs');
const {helpers: native} = require('../survivors-headless.cjs');
const session = require('../persistence-session.cjs');
const {highest, readSave, savesIn} = require('../persistence-records.cjs');
const {addresses} = require('../persistence-prohibitions.cjs');
const {pieces: {judge, first, maybeEmpty}} = require('../campaign-prohibitions.cjs');
const lan = require('../persistence-lan.cjs');

const id = 'persistence.headless.lan.return';
const allowanceMs = 80_000;
const RunName = 'Case camp';
const guestRoles = ['guest-1', 'guest-2', 'guest-3'];
const Returns = 3;
const AwayMs = 500;
const ConnectedText = 'This profile is still connected to the session. Try again in a few seconds, or choose another'
  + ' profile.';
const elapsedOf = row => row.survivors.World.Elapsed;

const holding = {role: 'text', survivor: 'text', items: ['number'], entry: 'anyText', shown: 'anyText',
  wanted: 'anyText'};
const same = (one, other) => JSON.stringify(one) === JSON.stringify(other);

// What is wrong with a player who should be back with what it had.
function lost(had, has) {
  if (has.survivor !== had.survivor) return has.role + ' got ' + has.survivor + ' and not ' + had.survivor;
  if (!same(has.items, had.items)) return has.role + ' has the items ' + has.items.join() + ' and not '
    + had.items.join();
  if (has.entry !== 'Returned') return has.role + ' came in as ' + (has.entry || 'nobody');
  return has.shown === has.wanted && has.wanted ? null : has.role + ' reads "' + has.shown + '" and not "'
    + has.wanted + '"';
}

// What is wrong with the notices of one return: all others read both, in this order, and the player reads neither.
function noticed({role, name, own, others}) {
  const wanted = [name + ' left', name + ' joined'];
  if (own.length) return role + ' read "' + own.join('", "') + '" about itself';
  if (others.length !== 3) return others.length + ' players could read about ' + role;
  return first(others, entry => same(entry.heard, wanted) ? null : entry.role + ' read "' + entry.heard.join('", "')
    + '" and not "' + wanted.join('", "') + '"');
}

/** Null when every return gave the same survivor and items and nobody had two of them, else what is wrong. */
const returned = judge({before: [holding], returns: [{...holding,
  away: {records: 'number', roles: ['text'], driven: 'number'}, name: 'text', own: maybeEmpty('text'),
  others: [{role: 'text', heard: maybeEmpty('text')}]}], after: [holding]},
({before, returns, after}) => {
  if (before.length !== 4 || new Set(before.map(entry => entry.survivor)).size !== 4) {
    return 'the four players do not have four survivors';
  }
  const entries = before.map(entry => entry.entry).join();
  if (entries !== ',Assigned,Assigned,Assigned') return 'the players came in first as ' + entries;
  if (returns.length !== Returns) return 'there are ' + returns.length + ' returns';
  const had = role => before.find(entry => entry.role === role);
  const wrong = first(returns, (entry, index) => {
    const {records, roles, driven} = entry.away;
    if (!(records > 0)) return 'the host has no record of absence ' + (index + 1);
    if (driven > 0) return 'somebody controlled the free survivor in absence ' + (index + 1);
    if (roles.length !== 1) return 'the survivor changed its role in absence ' + (index + 1) + ': ' + roles.join();
    return lost(had(entry.role), entry) ?? noticed(entry);
  });
  if (wrong) return wrong;
  if (after.map(entry => entry.role).join() !== before.map(entry => entry.role).join()) {
    return 'after the load there are ' + after.map(entry => entry.role).join();
  }
  return first(after, entry => lost(had(entry.role), entry));
});

/** Null when the second game was refused and the first one played on, else what is wrong. */
const secondRefused = judge({reason: 'text', text: 'text', focused: 'text', got: 'number', players: ['number'],
  survivors: ['text'], bindings: ['text'], from: 'number', to: 'number', walked: 'number'},
({reason, text, focused, got, players, survivors, bindings, from, to, walked}) => {
  if (reason !== 'Connected' || text !== ConnectedText) return 'the second game reads ' + reason + ': ' + text;
  if (focused !== 'JoinAddress') return 'the focus is on ' + focused;
  if (got > 0) return 'the second game got ' + got + ' records of the run';
  if (players.join() !== '4') return 'the host counted ' + players.join() + ' players';
  if (survivors.length !== 1 || bindings.length !== 1) return 'the first game lost its survivor or its connection';
  if (!(to > from)) return 'the clock of the first game stood';
  return walked === 0 ? 'the first game did not walk' : null;
});

/** What a player has now: its survivor, the IDs of its items, and how it came in. */
const holds = (row, role, shown) => ({role, survivor: row.survivors.control,
  items: native.own(row).Rows.map(({Id}) => Id).sort((a, b) => a - b), entry: row.persistence.Entry.Type,
  shown: shown?.persistence.Entry.Text ?? '', wanted: shown && entryText(shown, 'Returned') || ''});

/** Waits until a player who came back has read its sentence, from its records after `read` began. */
async function back(state, peer, read) {
  const rows = [];
  await session.seen(state, peer, () => rows.push(...read()) && rows.some(row => row.persistence.Entry?.Text),
    'the sentence about its survivor');
  const shown = rows.find(row => row.persistence.Entry?.Text);
  return holds(await native.observe(state, peer, row => row.ready && native.own(row)?.Rows.length, 'its items'),
    peer.role, shown);
}

async function joinAgain(state, role) {
  const read = native.recordsAfter(state.peers.find(peer => peer.role === role), session.newest(
    state.peers.find(peer => peer.role === role)));
  return back(state, await native.join(state, role), read);
}

const seat = (row, peer) => row.snapshot?.Participants.find(entry => entry.Actor.PlayerId === peer.profile);

// One return of a guest, with what the records of the host say about its survivor. Its role counts from before the
// leaving to after the return.
async function leaveAndReturn(state, host, peer, others) {
  for (const entry of others) await lan.quiet(state, entry);
  const [name, listeners] = [lan.nameOf(peer), others.map(lan.listen)];
  const survivor = session.newest(peer).survivors.control;
  const read = native.framesAfter(host, session.newest(host));
  await native.endRun(state, peer);
  const gone = await session.seen(state, host, row => !seat(row, peer), peer.role + ' has left');
  await session.seen(state, host, row => elapsedOf(row) >= elapsedOf(gone) + AwayMs, 'time without ' + peer.role);
  const has = await joinAgain(state, peer.role);
  const itself = lan.listen(peer);
  await session.seen(state, host, row => seat(row, peer), peer.role + ' is back');
  const told = [];
  for (const [index, entry] of others.entries()) {
    told.push({role: entry.role, heard: await lan.heardBy(state, entry, listeners[index], name + ' joined')});
  }
  const rows = read().filter(row => row.survivors?.World);
  const away = rows.filter(row => !seat(row, peer));
  const person = row => row.survivors.World.People.find(entry => entry.Id === survivor);
  return {...has, name, own: itself(), others: told, away: {records: away.length, roles: [...new Set(rows.map(row => person(row)?.Role ?? 'gone'))],
    driven: away.filter(row => native.actor(row, survivor)?.BindingId || person(row)?.ControllerSlot != null).length}};
}

/** Runs `body` with a second game of a role, and ends that game also when the body fails. */
async function withSecond(state, role, body) {
  const peer = await lan.second(state, role);
  let fault = null;
  let result = null;
  try {
    result = await body(peer);
  } catch (error) {
    fault = error;
  }
  try {
    await lan.dismiss(state, peer);
  } catch (error) {
    fault ??= error;
  }
  if (fault) throw fault;
  return result;
}

const secondGame = (state, host, first) => withSecond(state, first.role, async second => {
  const start = await native.observe(state, first, row => row.ready, 'plays');
  const [hosts, plays] = [host, first].map(peer => native.framesAfter(peer, session.newest(peer)));
  await lan.openBrowser(state, second);
  await lan.askAddress(state, second, '127.0.0.1:' + state.port);
  const end = await session.seen(state, second, row => row.persistence.End.Reason
    && lan.browserOf(row)?.Focused === 'JoinAddress', 'the answer to the second game');
  await network.key(first, state, Date.now() + 5000, native.key.right, true);
  let last = null;
  try {
    last = await native.observe(state, first, row => elapsedOf(row) > elapsedOf(start)
      && native.actor(row).X !== native.actor(start).X, 'plays on');
  } finally {
    await network.key(first, state, Date.now() + 5000, native.key.right, false);
  }
  const rows = plays();
  const all = native.framesAfter(second, {frame: 0})();
  return {reason: end.persistence.End.Reason, text: lan.browserOf(end).Feedback, focused: lan.browserOf(end).Focused,
    got: all.filter(row => row.snapshot || row.survivors || row.ready).length,
    players: [...new Set(hosts().map(row => row.snapshot.Participants.length))],
    survivors: [...new Set(rows.map(row => row.survivors?.control ?? 'nobody'))],
    bindings: [...new Set(rows.map(row => row.bindingId ?? 'none'))],
    from: elapsedOf(start), to: elapsedOf(last), walked: native.actor(last).X - native.actor(start).X};
});

// The host saves, leaves and loads exactly this save. The newest file is then the one that the leaving wrote.
async function saveAndLoad(state, host, guests) {
  const save = await session.saveGame(state, host);
  const folder = path.join(session.savesOf(state, 'host'), save.runId);
  assert.equal(save.sequence, highest(folder), 'the newest save has the highest number');
  await native.endRun(state, host);
  for (const peer of guests) {
    await session.seen(state, peer, row => row.persistence.Screen === 'Menu'
      && row.persistence.End.Reason === 'HostEnded', 'the end of the host');
  }
  const exit = savesIn(folder).at(-1);
  assert.deepEqual([exit.kind, exit.sequence > save.sequence], ['exit', true], 'the leaving wrote the newest save');
  const known = lan.knownAddresses(state.port);
  for (const {file} of [save, exit]) {
    assert.equal(addresses(JSON.stringify(readSave(file)), known), null, 'no address in ' + path.basename(file));
  }
  const {persistence: {Load}} = await session.openLoad(state, host);
  assert.equal(Load.Selected.Sequence, exit.sequence, 'the list begins with the newest save');
  const read = native.recordsAfter(host, session.newest(host));
  await session.loadRun(state, host, {hosted: true, runId: save.runId, sequence: save.sequence});
  return {runId: save.runId, manual: save.sequence, exit: exit.sequence, host: await back(state, host, read)};
}

async function run(state) {
  const host = await lan.host(state, RunName);
  const guests = [];
  for (const role of guestRoles) {
    const peer = await native.join(state, role);
    await session.seen(state, peer, row => row.persistence.Entry.Text
      && row.persistence.Entry.Text === entryText(row), 'the sentence about its first survivor');
    guests.push(peer);
  }
  const before = [];
  for (const peer of [host, ...guests]) {
    before.push(holds(await native.observe(state, peer, row => row.ready && native.own(row)?.Rows.length, 'its items'),
      peer.role, null));
  }

  const returns = [];
  for (let turn = 0; turn < Returns; turn++) {
    returns.push(await leaveAndReturn(state, host, guests[0], [host, ...guests.slice(1)]));
  }
  const second = await secondGame(state, host, guests[1]);
  assert.equal(secondRefused(second), null, 'the second game with one profile');

  const {host: first, ...loaded} = await saveAndLoad(state, host, guests);
  // The last guest comes first. Without its link it would get the first free survivor, the one of guest-1.
  const after = [];
  for (const role of guestRoles.toReversed()) after.unshift(await joinAgain(state, role));
  after.unshift(first);
  const sample = {before, returns, after};
  assert.equal(returned(sample), null, 'the return of the players');
  await session.seen(state, host, row => row.snapshot?.Participants.length === 4, 'four players after the load');
  return native.evidence(state, id, [host, ...guests], {...sample, second, loaded});
}

module.exports = {run, allowanceMs, returned, secondRefused};
