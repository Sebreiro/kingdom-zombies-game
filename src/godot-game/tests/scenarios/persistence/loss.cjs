'use strict';

// Two real processes are killed: first a guest, later the host. Everybody who plays on reads the one true reason once,
// nobody is sent away before the loss limit, and the run goes on from its dawn save with the same people and things.
// The files of the host differ from those of the guests all the time, so each of them must follow the host. This row
// says nothing about a guest who was still joining when the host went. A unit test proves that (Phase09_E038).

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const network = require('../../../tools/lan-checks/network.cjs');
const {helpers: native} = require('../survivors-headless.cjs');
const {helpers: campaign} = require('../campaign-headless.cjs');
const session = require('../persistence-session.cjs');
const {hashes, readSave, savesIn} = require('../persistence-records.cjs');
const {addresses} = require('../persistence-prohibitions.cjs');
const {pieces: {judge, first, maybeEmpty}} = require('../campaign-prohibitions.cjs');
const lan = require('../persistence-guests.cjs');

const id = 'persistence.headless.lan.loss';
const allowanceMs = 80_000;
const RunName = 'Loss camp';
const HostDamage = 40;
const Dusk = 600_000;
const Dawn = 900_000;
// A guest that does nothing says every 500 ms that it is there. So its last message came up to that long before its
// end, and one frame more. This is the bound of lan-checks.network.lifecycle, 9 s to 13 s for a limit of 10 s.
const EarlyMs = 1000;
const LateMs = 3000;
// So many frames a message must stand and an ended guest must stay in the menu before the row goes on.
const StillFrames = 30;
const Texts = {HostLost: 'The connection to the host was lost.', HostEnded: 'The host ended the session.'};
const steps = ['Connecting', 'Receiving', 'Ready'];

/**
 * What this row reads in a record of a player. The records are large, so only this is kept. `world` is the data of the
 * run and `drawn` is what the player sees. When a connection breaks, the data goes and the last picture stays.
 */
const brief = row => ({frame: row.frame, now: row.nowMilliseconds, ready: row.ready, world: !!row.survivors?.World,
  drawn: row.persistence.Screen === 'World' && row.nativeActors > 0,
  screen: row.persistence.Screen, progress: row.persistence.Join.Progress, reason: row.persistence.End.Reason,
  message: row.persistence.Message, notices: row.persistence.Notices.map(({Type, Text}) => ({Type, Text}))});

/** Collects the records of a player from now on. Each call gives all of them. */
function follow(peer) {
  const read = native.recordsAfter(peer, session.newest(peer));
  const rows = [];
  return () => {
    for (const row of read()) rows.push(brief(row));
    return rows;
  };
}

/** In how many unbroken stretches of records something shows. */
const stretches = (rows, shows) => rows.filter((row, index) => shows(row)
  && !(index && shows(rows[index - 1]))).length;

const notice = (type, text) => row => row.notices.some(({Type, Text}) => Type === type && (!text || Text === text));

// The time from the noted record to the first one that shows something, on the clock of this player, or -1.
function after(noted, rows, shows) {
  const found = rows.find(shows);
  return found ? found.now - noted.now : -1;
}

/** How long each step of a join stood on the loading screen, in ms. A step that no record caught has no time. */
function stepTimes(rows) {
  const times = {};
  for (const step of steps) {
    const from = rows.findIndex(row => row.progress === step);
    const next = from < 0 ? null : rows.slice(from).find(row => row.progress !== step);
    if (next) times[step] = next.now - rows[from].now;
  }
  return times;
}

/**
 * What a guest showed after its host went. `noted` is its last record before that, `rows` are all later ones, and the
 * ones up to the frame `until` belong to the way into the main menu.
 */
function ending(role, noted, rows, reason, until) {
  const gone = row => row.reason === reason || row.message === Texts[reason];
  const way = rows.filter(row => row.frame <= until);
  const before = way.slice(0, Math.max(0, way.findIndex(gone)));
  const others = way.flatMap(row => [row.reason === reason ? '' : row.reason,
    row.message === Texts[reason] ? '' : row.message]).filter(text => text && text !== 'None');
  return {role, reason, noted: {ready: noted.ready, world: noted.world && noted.drawn, progress: noted.progress,
    frame: noted.frame},
    silentAt: after(noted, way, notice('HostSilent')), withoutWorld: before.filter(row => !row.drawn).length,
    endedAt: after(noted, way, gone), reasons: stretches(rows, row => row.reason === reason),
    messages: stretches(rows, row => row.message === Texts[reason]), others: [...new Set(others)],
    worlds: way.slice(before.length).filter(row => row.world || row.drawn || row.ready).length,
    screen: way.at(-1)?.screen ?? ''};
}

const ended = {role: 'text', reason: 'text', noted: {ready: 'flag', world: 'flag', progress: 'text', frame: 'number'},
  silentAt: 'number', withoutWorld: 'number', endedAt: 'number', reasons: 'number', messages: 'number',
  others: maybeEmpty('text'), worlds: 'number', screen: 'text'};

// What is wrong with the end of a guest. A host that leaves says so at once. A killed one is silent up to the limit.
function endFault(one, limit) {
  const {role, reason, noted, silentAt, endedAt} = one;
  if (!noted.ready || !noted.world || noted.progress !== 'None') return role + ' did not play when the host went';
  if (endedAt < 0) return role + ' never read ' + reason;
  if (one.withoutWorld) return role + ' lost its world before the end';
  if (reason === 'HostLost') {
    if (silentAt < 0 || silentAt >= endedAt) return role + ' did not read first that the host is silent';
    if (endedAt < limit - EarlyMs) return role + ' was sent away after ' + endedAt + ' ms';
    if (endedAt > limit + LateMs) return role + ' was sent away only after ' + endedAt + ' ms';
  } else {
    if (silentAt >= 0) return role + ' read that the host is silent';
    if (endedAt > LateMs) return role + ' read the farewell only after ' + endedAt + ' ms';
  }
  if (one.others.length) return role + ' also read "' + one.others.join('", "') + '"';
  if (one.reasons !== 1 || one.messages !== 1) {
    return role + ' got ' + reason + ' ' + one.reasons + ' times and read it ' + one.messages + ' times';
  }
  if (one.worlds) return role + ' still had a world after the end';
  return one.screen === 'Menu' ? null : role + ' stands on ' + one.screen;
}

/** What a player read about a killed guest, from its last record before that on. */
const heard = (role, noted, rows, name) => ({role,
  lostAt: after(noted, rows, notice('Lost', name + ' lost connection')),
  lost: stretches(rows, notice('Lost', name + ' lost connection')),
  lostOthers: rows.filter(row => row.notices.some(({Type, Text}) => Type === 'Lost'
    && Text !== name + ' lost connection')).length,
  left: rows.filter(notice('Left')).length, joined: stretches(rows, notice('Joined', name + ' joined'))});

function heardFault({role, lostAt, lost, lostOthers, left, joined}, name, limit) {
  if (left) return role + ' read that a player left';
  if (lost !== 1) return role + ' read ' + lost + ' times that ' + name + ' lost connection';
  if (lostOthers) return role + ' read that another player lost connection';
  if (lostAt < limit - EarlyMs) return role + ' read after ' + lostAt + ' ms that ' + name + ' is lost';
  if (lostAt > limit + LateMs) return role + ' read only after ' + lostAt + ' ms that ' + name + ' is lost';
  return joined === 1 ? null : role + ' read ' + joined + ' times that ' + name + ' joined';
}

/** Null when both losses were told once and truly and the run went on from the dawn save, else what is wrong. */
const wentOn = judge({
  limit: 'number', clubs: {own: 'text', host: 'text', alone: [{role: 'text', club: 'text'}],
    together: [{role: 'text', when: 'text', club: 'text'}]},
  guest: {name: 'text', others: [{role: 'text', lostAt: 'number', lost: 'number', lostOthers: 'number', left: 'number',
    joined: 'number'}], had: lan.holding, has: lan.holding},
  lost: [ended], save: {kind: 'text', before: {}, after: {}, elapsed: 'number', loaded: 'number'},
  returns: [{had: lan.holding, has: lan.holding}], left: [ended],
}, ({limit, clubs, guest, lost, save, returns, left}) => {
  if (clubs.own === clubs.host) return 'the files of the host are the ones of the guests';
  const alone = clubs.alone.find(entry => entry.club !== clubs.own);
  if (alone) return alone.role + ' shows "' + alone.club + '" in its own run';
  const other = clubs.together.find(entry => entry.club !== clubs.host);
  if (other) return other.role + ' shows "' + other.club + '" ' + other.when;
  if (guest.others.map(entry => entry.role).join() !== 'host,guest-1') return 'not everybody could read of the guest';
  const wrong = first(guest.others, entry => heardFault(entry, guest.name, limit)) ?? lan.lost(guest.had, guest.has);
  if (wrong) return wrong;
  for (const [list, reason] of [[lost, 'HostLost'], [left, 'HostEnded']]) {
    if (list.map(entry => entry.role + ' ' + entry.reason).join() !== 'guest-1 ' + reason + ',guest-2 ' + reason) {
      return 'not both guests ended with ' + reason;
    }
    const fault = first(list, entry => endFault(entry, limit));
    if (fault) return fault;
  }
  if (save.kind !== 'dawn') return 'the newest save after the kill is of the kind ' + save.kind;
  if (!Object.keys(save.before).length || !lan.same(save.before, save.after)) return 'the kill changed the saves';
  if (save.loaded < save.elapsed) return 'the loaded run is older than the dawn save';
  if (returns.map(({has}) => has.role).toSorted().join() !== 'guest-1,guest-2') return 'not both guests came back';
  return first(returns, ({had, has}) => lan.lost(had, has));
});

/** A copy of the game for the host in which the club does other damage. `restore` puts the shipped file back. */
function hostFiles(state) {
  const project = network.copyProject(state, 'game-loss', () => {});
  const file = path.join(project, 'content/config/combat.json');
  const shipped = fs.readFileSync(file);
  const before = hashes(path.dirname(file));
  const rules = JSON.parse(shipped);
  const club = rules.attacks.find(({itemRef}) => itemRef === 'IT-04');
  const own = 'Damage ' + club.damage;
  club.damage = HostDamage;
  fs.writeFileSync(file, JSON.stringify(rules, null, 2));
  return {project, own, host: 'Damage ' + HostDamage, restore() {
    fs.writeFileSync(file, shipped);
    assert.deepEqual(hashes(path.dirname(file)), before, 'the shipped files are back');
  }};
}

/** Starts the host with other files. A host that runs from an earlier row ends first. */
async function startHost(state, project) {
  const running = state.peers.find(peer => peer.role === 'host');
  if (!running) return native.launch({...state, project}, 'host');
  await network.stop(running, state, Date.now() + 7000);
  await session.gone(state, running);
  return session.again(state, 'host', project);
}

/** The club in a run of a player's own. It leaves the run again. */
async function alone(state, role) {
  const {peer, first: row} = await native.enter(state, role);
  await native.endRun(state, peer);
  await session.seen(state, peer, entry => entry.persistence.Screen === 'Menu', 'the main menu');
  return {role, club: row.persistence.Rules.Club ?? 'nothing'};
}

const clubs = (peers, when) => peers.map(peer => ({role: peer.role, when,
  club: session.newest(peer).persistence.Rules.Club ?? 'nothing'}));

/** Lets a guest join with `enter` and also notes how long each step of the join stood. */
async function timed(state, role, times, enter) {
  const read = follow(await native.launch(state, role));
  const result = await enter(state, role);
  times.push({role, ...stepTimes(read())});
  return result;
}

const holdsNow = async (state, peer) => lan.holds(await native.observe(state, peer,
  row => row.ready && native.own(row)?.Rows.length, 'its items'), peer.role, null);

/** The autosave of the dawn, with the hashes of all saves of the run. It has no address of a player. */
async function dawnSave(state, host) {
  const {RunId: runId} = session.newest(host).persistence;
  const folder = path.join(session.savesOf(state, 'host'), runId);
  const newest = () => savesIn(folder).findLast(({kind}) => kind === 'dawn');
  await session.seen(state, host, row => row.persistence.Save.Progress === 'Done' && newest(), 'the save of the dawn');
  const save = newest();
  const read = readSave(save.file);
  assert.equal(addresses(JSON.stringify(read), lan.knownAddresses(state.port)), null, 'no address in the dawn save');
  return {...save, runId, folder, elapsed: read.body.run.Elapsed, hashes: hashes(folder)};
}

// Follows some players from their newest record on, which is noted.
const watch = peers => peers.map(peer => ({peer, noted: brief(session.newest(peer)), read: follow(peer)}));

/** Kills a guest while the others play, and starts it again on its own profile. */
async function loseGuest(state, others, guest, limit, times) {
  for (const peer of others) await lan.quiet(state, peer);
  const [name, had] = [lan.nameOf(guest), await holdsNow(state, guest)];
  const watched = watch(others);
  await session.lose(state, guest, id, 'A guest whose game breaks off while everybody plays');
  for (const {peer, read} of watched) {
    await session.seen(state, peer, () => read().some(notice('Lost')), 'reads that a player is lost', limit + 10_000);
  }
  await session.again(state, guest.role);
  const has = await timed(state, guest.role, times, lan.joinAgain);
  for (const {peer, read} of watched) {
    await session.seen(state, peer, () => read().some(notice('Joined')), 'reads that the player is back');
    await lan.quiet(state, peer);
  }
  return {name, had, has, others: watched.map(({peer, noted, read}) => heard(peer.role, noted, read(), name))};
}

/** Waits until all watched guests stand in the main menu with a text, and gives the frame at which each has it. */
async function untilMenu(state, watched, reason, ms) {
  const ends = [];
  for (const {peer, read} of watched) {
    const row = await session.seen(state, peer, entry => read() && entry.persistence.Screen === 'Menu'
      && entry.persistence.Message === Texts[reason], 'reads ' + reason + ' in the main menu', ms);
    ends.push((await session.seen(state, peer, entry => entry.frame > row.frame + StillFrames, 'stays there')).frame);
  }
  return ends;
}

const endings = (watched, reason, ends) => watched.map(({peer, noted, read}, index) =>
  ending(peer.role, noted, read(), reason, ends[index]));

async function play(state, files) {
  const {session: {connectionLossSeconds}} = JSON.parse(fs.readFileSync(
    path.join(files.project, 'content/config/session-save.json'), 'utf8'));
  const limit = connectionLossSeconds * 1000;
  // A guest of an earlier row goes on with the same file of records. Only what this row adds is searched.
  const begun = new Map(state.peers.map(peer => [peer,
    fs.statSync(path.join(peer.directory, 'frames.ndjson')).size]));
  const own = [await alone(state, 'guest-2')];
  await startHost(state, files.project);
  const host = await lan.host(state, RunName);
  const times = [];
  const one = await timed(state, 'guest-1', times, native.join);
  const killedGuest = await timed(state, 'guest-2', times, native.join);
  const together = clubs([host, one, killedGuest], 'after the first join');

  state.mode = null;
  await campaign.fightTo(state, host, Dawn + 100, [Dusk, Dawn]);
  const dawn = await dawnSave(state, host);
  const guest = await loseGuest(state, [host, one], killedGuest, limit, times);
  const two = state.peers.find(peer => peer.role === 'guest-2');
  together.push(...clubs([host, one, two], 'after the killed guest came back'));
  const guests = [one, two];
  const had = [await holdsNow(state, one), await holdsNow(state, two)];

  for (const peer of guests) {
    await session.seen(state, peer, row => row.ready && row.survivors?.World
      && row.persistence.Join.Progress === 'None', 'plays');
    native.silenceExpected(peer);
  }
  const atKill = watch(guests);
  await session.lose(state, host, id, 'A host whose game breaks off while its guests play');
  const ends = await untilMenu(state, atKill, 'HostLost', limit + 10_000);
  own.push(await alone(state, 'guest-1'));
  const lost = endings(atKill, 'HostLost', ends);

  const {kind} = savesIn(dawn.folder).at(-1);
  const after = hashes(dawn.folder);
  const next = await session.again(state, 'host', files.project);
  await session.openLoad(state, next);
  const opened = await session.loadRun(state, next, {hosted: true, runId: dawn.runId, sequence: dawn.sequence});
  // The second guest comes first. Without its link it would get the first free survivor, the one of guest-1.
  const returns = [];
  for (const index of [1, 0]) {
    returns.push({had: had[index], has: await timed(state, guests[index].role, times, lan.joinAgain)});
  }
  together.push(...clubs([next, ...guests], 'after the load'));
  guests.forEach(native.silenceOver);

  const atLeave = watch(guests);
  await native.endRun(state, next);
  const left = endings(atLeave, 'HostEnded', await untilMenu(state, atLeave, 'HostEnded', 15_000));

  const sample = {limit, clubs: {own: files.own, host: files.host, alone: own, together}, guest, lost,
    save: {kind, before: dawn.hashes, after, elapsed: dawn.elapsed, loaded: opened.survivors.World.Elapsed},
    returns, left};
  assert.equal(wentOn(sample), null, 'the two losses');
  const roots = [host.directory, next.directory, files.project, path.dirname(session.savesOf(state, 'host'))];
  const texts = [killedGuest, ...guests].map(peer => ({role: peer.role, pid: peer.pid,
    ...lan.guestTexts(peer, roots, begun.get(peer))}));
  assert.deepEqual(texts.map(({fault}) => fault), [null, null, null], 'no path of the host in a text of a guest');
  assert(texts.every(({count}) => count > StillFrames), 'the texts of the guests were read');
  return native.evidence(state, id, [host, killedGuest, next, ...guests], {...sample, times, texts,
    killed: [killedGuest, host].map(({role, pid}) => ({role, pid})), dawn: {sequence: dawn.sequence, kind: dawn.kind},
    steps: campaign.allSteps(state)});
}

async function run(state) {
  const files = hostFiles(state);
  try {
    return await play(state, files);
  } finally {
    files.restore();
  }
}

module.exports = {run, allowanceMs, wentOn, stretches, stepTimes, ending, heard, Texts};
