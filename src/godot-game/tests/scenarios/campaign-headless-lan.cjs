'use strict';

// Four-player headless scenarios of the zombie campaign: one host and three guests with their own profiles on one owned
// loopback port, reused between the rows. The players act through production input. Every comparison takes the records
// of all peers at one host time, and every record of a guest is searched for facts that only the host may know. The
// saved procedures are in 08-SCENARIOS.md. Four processes on one computer prove the network path only.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const native = require('./survivors-headless.cjs');
const camp = require('./camp-headless.cjs');
const solo = require('./campaign-headless.cjs');

const {key, wait, inject, receipt, endRun} = native.helpers;
const {join, sample, tracked, hold, tap, aimTarget, closeTargets, activate, money, standAt, shoot, volley, toMain,
  withdraw, openCamp, closeCamp, campAction,
  stash, stashIds} = camp.helpers;
const {newest, reading, stream, framesAfter, gather, seen, freshAudit, auditRows, campaignContent, clockEdges,
  enterCampaign, walk, fightTo,
  firstStage, nightOf, portalHit, portalOf, waveOf, wavesOf, silence, calm, requireTime, requireRule, resetRun, closeCampaign,
  placeRow, placeSpan, surfaceOf, readySide, moreDefenders, readyPrompt, pressRally, rallyOf, sendTerms, ownPeople, pass,
  waitAudit, clearForMain, strikeSite, stepToEnd, requireLost, endRows, outcomeCues, ownStateOf, continueRun,
  leaveByCard, siteOf, calledBy, allSteps, resetRow, respawnByKeys, recruitOne, menuCodes, MapKey} = solo.helpers;
const {rules, nightWaves, revealed, outcomeOnce, onlyDismissed} = solo;
const {unequalWaves, pieces: {judge, first, waveInputs}} = require('./campaign-prohibitions.cjs');
const {secretNames, secretMember} = require('./campaign-records.cjs');
const {judgeRace, concurrently} = require('./camp-headless-lan.cjs').helpers;

const guestRoles = ['guest-1', 'guest-2', 'guest-3'];
const roles = ['host', ...guestRoles];
const auditFile = 'campaign-audit.ndjson';
const attackKind = 'fixture-portal-attack';
const lethal = 10_000;

const sessionAllowanceMs = 120_000;
const resetAllowanceMs = 40_000;
const caseAllowanceMs = {
  'campaign.headless.lan.start': 160_000,
  'campaign.headless.lan.waves': 100_000,
  'campaign.headless.lan.orders': 110_000,
  'campaign.headless.lan.outcomes': 80_000,
  'campaign.headless.lan.exploration': 130_000,
};

// ---------------------------------------------------------------------------------------------------------------
// Judges. Each one takes plain data and returns null or the first violation as text, as in the solo driver.

const startShape = () => ({players: 'number', controlled: ['text'], survivors: ['text'], kit: {},
  main: {Tier: 'number', State: 'text'}, sites: [{Id: 'text', State: 'text'}], portals: [{Id: 'text', Health: 'number',
    Maximum: 'number'}]});
// A run of four begins like a run of one. `expected` comes from the content files: the number of survivors and portals
// and how many of each item the camp has, with the clothes that the survivors wear.
const sameStart = judge({expected: {survivors: 'number', portals: 'number', kit: {}}, one: startShape(),
  four: startShape()}, ({expected, one, four}) => first([one, four], start => {
  const who = start.players + ' players ';
  const controlled = new Set(start.controlled);
  if (start.survivors.length !== expected.survivors) return who + 'begin with ' + start.survivors.length + ' survivors';
  if (controlled.size !== start.players || start.controlled.length !== start.players
    || start.controlled.some(id => !start.survivors.includes(id))) {
    return who + 'control ' + start.controlled.join();
  }
  const item = [...new Set([...Object.keys(expected.kit), ...Object.keys(start.kit)])].sort()
    .find(id => expected.kit[id] !== start.kit[id]);
  if (item) return who + 'have ' + start.kit[item] + ' of ' + item + ', not ' + expected.kit[item];
  if (start.main.Tier !== 1 || start.main.State !== 'Completed') {
    return who + 'have main tier ' + start.main.Tier + ' ' + start.main.State;
  }
  const site = start.sites.find(({State}) => State !== 'Unbuilt');
  if (site) return who + 'begin with ' + site.Id + ' ' + site.State;
  if (start.portals.length !== expected.portals) return who + 'have ' + start.portals.length + ' portals';
  const portal = start.portals.find(({Health, Maximum}) => Health !== Maximum);
  return portal ? who + 'begin with ' + portal.Id + ' at ' + portal.Health : null;
}) ?? (one.players !== 1 || four.players !== 4 ? 'the runs have ' + one.players + ' and ' + four.players + ' players'
  : null) ?? first(['survivors', 'sites', 'portals'], name => JSON.stringify(one[name]) === JSON.stringify(four[name])
  ? null : 'the ' + name + ' of both runs differ'));

// Two runs with one secret, one player against four, have the same waves. The rule for stages is judged in the solo row
// of the nights, where a stage begins.
const sameWaves = judge({runs: [{players: 'number', secret: 'text', waves: [waveInputs()]}]}, ({runs}) =>
  runs.map(run => run.players).join() !== '1,4' ? 'the runs have ' + runs.map(run => run.players).join(' and ') + ' players'
    : runs[0].secret !== runs[1].secret ? 'the runs have two secrets' : unequalWaves(runs));

// All peers show a change together. The host comes first in the list. A guest may show it neither before the last
// moment in which the host did not, nor later than in the second world that he got since the host did. Nobody goes back.
const together = judge({peers: [{role: 'text', rows: [{Elapsed: 'number', Shown: 'flag'}]}]}, ({peers}) => {
  if (peers.length < 2) return 'only ' + peers.length + ' peer';
  const host = peers[0].rows;
  const index = host.findIndex(row => row.Shown);
  if (index < 1) return peers[0].role + (index < 0 ? ' never changes' : ' has no record before the change');
  const [from, to] = [host[index - 1].Elapsed, host[index].Elapsed];
  return first(peers, ({role, rows}) => {
    const at = rows.findIndex(row => row.Shown);
    if (at < 0) return role + ' never changes';
    if (at === 0) return role + ' has no record before the change';
    if (rows[at].Elapsed < to && rows[at].Elapsed <= from) return role + ' changes at ' + rows[at].Elapsed
      + ', before the host at ' + to;
    const later = new Set(rows.slice(0, at).filter(row => row.Elapsed >= to && row.Elapsed !== rows[at].Elapsed)
      .map(row => row.Elapsed));
    if (later.size > 1) return role + ' changes at ' + rows[at].Elapsed + ', the host at ' + to;
    const back = rows.slice(at).find(row => !row.Shown);
    return back ? role + ' changes back at ' + back.Elapsed : null;
  });
});

// A player takes a member out of a squad: the other seven stay with their things and nobody comes in his place.
const SquadSize = 8;
const takenOver = judge({taken: 'text', before: ['text'], rows: [{Elapsed: 'number', Members: ['text']}],
  kept: [{Id: 'text', Before: ['text'], After: ['text']}]}, ({taken, before, rows, kept}) => {
  if (new Set(before).size !== SquadSize || !before.includes(taken)) return 'the squad was ' + before.join();
  const others = before.filter(id => id !== taken).sort();
  const wrong = first(rows, ({Elapsed, Members}) => {
    if (Members.includes(taken)) return 'the order still names ' + taken + ' at ' + Elapsed;
    const stranger = Members.find(id => !others.includes(id));
    if (stranger) return stranger + ' came into the squad at ' + Elapsed;
    return [...Members].sort().join() === others.join() ? null : 'the squad is ' + Members.join() + ' at ' + Elapsed;
  });
  if (wrong) return wrong;
  if (kept.map(entry => entry.Id).sort().join() !== others.join()) return 'the things of ' + kept.map(({Id}) => Id).join();
  const poorer = kept.find(({Before, After}) => Before.join() !== After.join());
  return poorer ? poorer.Id + ' had ' + poorer.Before.join() + ' and has ' + poorer.After.join() : null;
});

// ---------------------------------------------------------------------------------------------------------------
// What a guest may not know.

// Members of the hidden campaign state. They stand here so that a run without a wave searches for the members of a wave
// too, and so that a changed audit file cannot make the list shorter.
const alwaysThere = ['Secret', 'Waves', 'Zombies', 'NextTrigger'];
const hiddenMembers = ['Secret', 'RuntimeContract', 'Waves', 'ReadyAt', 'TriggeredAt', 'Released', 'LastDefenseAt',
  'NextTrigger', 'Zombies', 'PortalHits', 'StashFunds'];

// The names of all hidden facts of a run: every member that the audit of the host has.
function hiddenNames(rows) {
  const names = secretNames(rows);
  const missing = alwaysThere.find(name => !names.has(name));
  if (missing) throw new Error('CAMPAIGN_SECRETS the audit has no ' + missing);
  return new Set([...names, ...hiddenMembers]);
}

// Fails when a record of a guest, complete or short, has a hidden fact. In the world, the short facts and the campaign
// block every member needs a decision (campaign-records.cjs), and nowhere else may a member have the name of a hidden
// fact. `secrets` are texts that must stand nowhere in the record, such as the secret of the campaign.
function hiddenFacts(role, row, names, secrets = []) {
  const place = secretMember(row, names);
  if (place) throw new Error('CAMPAIGN_LEAK ' + role + ' ' + place);
  const text = secrets.length ? JSON.stringify(row) : '';
  const secret = secrets.find(entry => text.includes(entry));
  if (secret) throw new Error('CAMPAIGN_LEAK ' + role + ' ' + secret);
}

function noGuestAudit(peers) {
  for (const peer of peers) {
    const has = fs.existsSync(path.join(peer.directory, auditFile));
    if (peer.role === 'host' && !has) throw new Error('CAMPAIGN_AUDIT_MISSING host');
    if (peer.role !== 'host' && has) throw new Error('CAMPAIGN_AUDIT_LEAK ' + peer.role);
  }
}

const framesOf = peer => path.join(peer.directory, 'frames.ndjson');

// Every record of a peer from a place of its file on, read once at the end of a row. The shared reader keeps only the
// newest records, and a guest that leaves and joins again writes on in the same file.
const ReadBytes = 8 * 1024 * 1024;
function* recordsFrom(peer, offset) {
  const descriptor = fs.openSync(framesOf(peer), 'r');
  try {
    const buffer = Buffer.alloc(ReadBytes);
    let carry = Buffer.alloc(0);
    for (let at = offset; ;) {
      const read = fs.readSync(descriptor, buffer, 0, ReadBytes, at);
      if (!read) return;
      at += read;
      const text = Buffer.concat([carry, buffer.subarray(0, read)]);
      const end = text.lastIndexOf(10) + 1;
      carry = text.subarray(end);
      for (const line of text.subarray(0, end).toString('utf8').split('\n')) if (line) yield JSON.parse(line);
    }
  } finally {
    fs.closeSync(descriptor);
  }
}

// ---------------------------------------------------------------------------------------------------------------
// One run on four peers.

const mapKinds = ['border', 'camp', 'tower', 'wall', 'portal', 'ruin'];

// The whole public world of a complete record, and the known ground and the fixed marks on the map of the player.
function publicRow(row) {
  const {world, now} = reading.of(row);
  if (!world) return undefined;
  const {Explored, Markers} = row.campaign.Map;
  return {frame: row.frame, Elapsed: now, Revision: row.survivors.Revision, World: world,
    Map: {Ground: Explored, Markers: Markers.filter(({Kind}) => mapKinds.includes(Kind))}};
}

// The newest state of the run that every role has a record of, or null. The world can change twice at one host time, so
// a state is a time with its revision. Every member of the world is compared, whatever its name. The first one that
// differs, or that a role lacks, fails.
const momentOf = ({Elapsed, Revision}) => Elapsed + ' ' + Revision;
function agreement(rowsByRole) {
  const names = Object.keys(rowsByRole);
  if (names.length < 2) throw new Error('CAMPAIGN_CONVERGE_ROLES ' + names.join());
  const known = names.map(role => new Map(rowsByRole[role].map(row => [momentOf(row), row])));
  const moment = rowsByRole[names[0]].map(momentOf).findLast(at => known.every(rows => rows.has(at)));
  if (moment === undefined) return null;
  const rows = known.map(entry => entry.get(moment));
  const {Elapsed, Revision, World, Map: {Ground}} = rows[0];
  for (const block of ['World', 'Map']) {
    for (const member of new Set(rows.flatMap(row => Object.keys(row[block])))) {
      const texts = rows.map(row => JSON.stringify(row[block][member]));
      const index = texts.findIndex(text => text === undefined || text !== texts[0]);
      if (index >= 0) {
        throw new Error('CAMPAIGN_CONVERGE ' + member + ' ' + names[index] + ' at ' + Elapsed + ': '
          + texts[index]?.slice(0, 600) + ' | ' + texts[0]?.slice(0, 600));
      }
    }
  }
  return {Elapsed, Revision, frames: Object.fromEntries(names.map((role, index) => [role, rows[index].frame])),
    zombies: World.Hostiles.flatMap(chunk => chunk.Ids), bodies: World.Bodies.flatMap(chunk => chunk.Ids),
    portals: World.Portals.map(portal => portal.Id), explored: Ground, outcome: World.Outcome};
}

// Above this number most records are short, and the complete ones of four processes rarely share one state.
const CompleteBodies = 64;
const ConvergeMs = 15_000;

async function converge(state, peers, label) {
  const {now, brief} = reading(peers[0]);
  const bodies = brief.People + brief.Zombies + brief.Bodies;
  if (bodies > CompleteBodies) throw new Error('CAMPAIGN_CONVERGE_BODIES ' + bodies);
  // A lost run stands still, so its peers can only agree on its last moment.
  const {Outcome: {DefeatAt}} = await freshAudit(state, peers[0]);
  const streams = peers.map(peer => stream(state, peer, newest(peer), publicRow));
  try {
    const result = await wait(state, () => {
      const rows = streams.map(pull => pull().filter(row => row.Elapsed > now || DefeatAt !== null));
      return rows.every(list => list.length)
        && agreement(Object.fromEntries(peers.map((peer, index) => [peer.role, rows[index]])));
    }, 'one state on all peers: ' + label, ConvergeMs);
    return {label, ...result};
  } finally {
    for (const pull of streams) pull.stop();
  }
}

// The host opens a run and the guests join one after the other. Each peer is its own process with its own survivor.
async function session(state, mode, guests = guestRoles) {
  state.mode = mode;
  state.marks = new Map(state.peers.map(peer => [peer.role, fs.statSync(framesOf(peer)).size]));
  const {peer: host, first, audit} = await enterCampaign(state, 'host', mode);
  const peers = [host];
  for (const role of guests) peers.push(await join(state, role));
  const identity = await identities(state, peers);
  return {peers, host, byRole: Object.fromEntries(peers.map(peer => [peer.role, peer])), first, audit, identity};
}

async function identities(state, peers) {
  const rows = await wait(state, () => {
    const latest = peers.map(newest);
    return latest.every(row => row?.ready && row.survivors?.control
      && row.snapshot?.Participants.length === peers.length
      && row.snapshot.Participants.every(entry => entry.Ready)) && latest;
  }, peers.length + ' ready peers');
  const identity = peers.map((peer, index) => ({role: peer.role, pid: peer.pid, binding: rows[index].bindingId,
    survivor: rows[index].survivors.control}));
  for (const member of ['pid', 'binding', 'survivor']) {
    assert.equal(new Set(identity.map(entry => entry[member])).size, peers.length, 'one ' + member + ' for each peer');
  }
  return identity;
}

// Ends a run: every record of a guest is searched for hidden facts, and every peer is judged for places outside the
// known ground.
//
// The walls of `camp-siege` stand from the first moment on, on ground that nobody has seen. No player can come to that:
// who builds a wall stands beside it. So in this mode the marks of the own camp are not judged as hidden places.
const ownCampKinds = ['border', 'tower', 'wall'];
async function searchRun(state, peers) {
  const [host] = peers;
  const judged = row => state.mode === 'camp-siege'
    ? {...row, markers: row.markers.filter(({Kind}) => !ownCampKinds.includes(Kind))} : row;
  const {Secret, Portals} = await freshAudit(state, host);
  const portals = Portals.map(({Id, X}) => ({Id, X}));
  const names = hiddenNames(auditRows(host));
  const searched = {};
  for (const peer of peers) {
    const places = [];
    const zombies = new Set();
    let records = 0;
    for (const row of recordsFrom(peer, state.marks.get(peer.role) ?? 0)) {
      records++;
      if (peer !== host) hiddenFacts(peer.role, row, names, [Secret, 'wave.']);
      const place = row.survivors ? placeRow(peer.role, row) : null;
      if (!place) continue;
      for (const shown of place.zombies) zombies.add(shown);
      places.push(judged(place));
    }
    requireRule('hiddenPlace', rules.hiddenPlace({portals, frames: places}));
    searched[peer.role] = {records, places: places.length, zombies: [...zombies]};
  }
  noGuestAudit(peers);
  return searched;
}

// Searches the last run of a row and writes the evidence.
async function finish(state, id, peers, observations) {
  const searched = await searchRun(state, peers);
  return [...native.helpers.evidence(state, id, peers, {...observations, searched, steps: allSteps(state)}),
    path.join(peers[0].directory, auditFile)];
}

// How the held button of a tab looks in the records: which items the stash shows and which tab is open.
const EnterKey = 4194309;
const stashRows = row => {
  const view = row.survivors?.Views?.external;
  return view && JSON.stringify(view.Rows.map(({Id, Quantity}) => [Id, Quantity]));
};
// The player holds Enter on a tab of the camp window while `change` brings new items to the window, and lets go only
// after his own records show them. The tab then opens, and it opens once.
async function heldTab(state, peer, tab, change) {
  await inject(state, peer, {action: 'focus', control: 'InventoryWorkspace/InventoryPanels/CampTab_' + tab});
  const from = newest(peer);
  const frames = framesAfter(peer, from);
  const old = stashRows(from);
  assert(old, 'the window shows the stash');
  await hold(state, peer, EnterKey, true);
  let arrived;
  try {
    await change();
    arrived = await seen(state, peer, row => ![undefined, null, old].includes(stashRows(row)), 'new items under a held tab');
    await seen(state, peer, row => row.frame > arrived.frame + 3, 'the window had time to draw them');
    assert.equal(newest(peer).campWindow.Tab, 'Stash', 'a held button opens nothing');
  } finally {
    await hold(state, peer, EnterKey, false);
  }
  const opened = await seen(state, peer, row => row.campWindow?.Tab === tab, 'the held tab opens');
  await seen(state, peer, row => row.frame > opened.frame + 10, 'the tab stays');
  const tabs = frames().map(row => row.campWindow?.Tab).filter((entry, index, list) => entry !== list[index - 1]);
  assert.deepEqual(tabs, ['Stash', tab], 'the tab opens once');
  return {tab, heldFrom: from.frame, arrivedAt: arrived.frame, openedAt: opened.frame, tabs};
}

// ---------------------------------------------------------------------------------------------------------------
// Cases.

const totals = items => {
  const kit = {};
  for (const {definition, quantity} of items) kit[definition] = (kit[definition] ?? 0) + quantity;
  return kit;
};

// How a run begins, for `sameStart`: the stash is read page by page, the rest is public or in the audit.
async function startOf(state, peers) {
  const [host] = peers;
  const audit = await freshAudit(state, host);
  await toMain(state, host);
  const kept = await stashIds(state, host);
  // The census ends on the last page. The next reader of the stash begins on the first one.
  await campAction(state, host, 'select', stash, 'Ready');
  await sample(state, host, row => row.survivors.Views.external?.Header.Page === 1, 'the first page of the stash');
  const {world} = reading(host);
  const main = world.Sites.find(site => site.Id === 'main');
  const worn = audit.People.flatMap(person => person.Items);
  return {players: peers.length, controlled: peers.map(peer => newest(peer).survivors.control),
    survivors: audit.People.map(person => person.Id).sort(), kit: totals([...kept.map(({DefinitionId, Quantity}) =>
      ({definition: DefinitionId, quantity: Quantity})), ...worn.map(({Definition, Quantity}) => ({definition: Definition,
      quantity: Quantity}))]), main: {Tier: main.Tier, State: main.State},
    sites: world.Sites.filter(site => site.Id !== 'main').map(({Id, State}) => ({Id, State})),
    portals: audit.Portals.map(({Id, Health, Maximum}) => ({Id, Health, Maximum}))};
}

function expectedStart({run, map}) {
  const worn = Array(run.startingSurvivors).fill(run.startingOutfit).flat();
  return {survivors: run.startingSurvivors, portals: map.portals.length, kit: totals([
    ...run.initialStash.map(({item, quantity}) => ({definition: item, quantity})),
    ...worn.map(definition => ({definition, quantity: 1}))])};
}

// Host time from the start of a run to the second night, and the waves that came until then.
const SecondNight = 1_595_000;
async function twoNights(state, host, content, players) {
  const edges = clockEdges(content, SecondNight);
  const last = await fightTo(state, host, SecondNight, edges);
  const rows = auditRows(host);
  for (const day of [1, 2]) requireRule('nightWaves', nightWaves(nightOf(content, rows, day, firstStage(content))));
  const waves = wavesOf(rows).map(({Id, Inputs: {Count, Stage, Weights, Quality}}) => ({Id, Count, Stage, Weights, Quality}));
  return {players, secret: last.Secret, waves, end: requireTime(reading(host).now, SecondNight, SecondNight + 10_000, 'the end'),
    people: last.People.length, steps: state.steps.map(step => step.size)};
}

async function start(state) {
  const content = campaignContent(state.root);
  const alone = await enterCampaign(state, 'host');
  const one = await startOf(state, [alone.peer]);
  await resetRun(state);
  const {peers, host, byRole, identity} = await session(state);
  const looks = {};
  for (const peer of peers) {
    const row = await sample(state, peer, entry => entry.campClock?.Text && entry.campaign?.Sky, peer.role + ' has a clock');
    const {Day, Night, Stage} = row.campClock;
    assert.deepEqual([Day, Night, Stage, row.campaign.Sky.Body, reading.of(row).world.Clock.Stage], [1, false, 0, 'sun', 0],
      peer.role + ' begins on day 1 in daylight');
    looks[peer.role] = row.campClock.Text;
  }
  const four = await startOf(state, peers);
  const begin = {expected: expectedStart(content), one, four};
  requireRule('sameStart', sameStart(begin));
  const convergences = [await converge(state, peers, 'the start of four players')];

  // The stash of a guest changes because the host takes money out of it.
  const guest = byRole['guest-1'];
  await toMain(state, guest);
  await openCamp(state, guest);
  const held = await heldTab(state, guest, 'People', () => withdraw(state, host, 1));
  await closeCamp(state, guest);
  convergences.push(await converge(state, peers, 'after the stash changed'));
  const searchedStart = await searchRun(state, peers);
  await resetRun(state);

  // The same setup and the same steps, first with one player and then with four.
  const siege = await enterCampaign(state, 'host', 'camp-siege');
  assert.equal(siege.peer, host, 'one host process');
  const solo1 = await twoNights(state, host, content, 1);
  await resetRun(state);
  const second = await session(state, 'camp-siege');
  const solo4 = await twoNights(state, host, content, 4);
  const difficulty = {runs: [solo1, solo4]};
  requireRule('sameWaves', sameWaves(difficulty));
  convergences.push(await converge(state, second.peers, 'the second night'));
  return finish(state, 'campaign.headless.lan.start', second.peers, {identity, second: second.identity, begin, looks, held,
    searchedStart, difficulty, convergences});
}

// A sound of a portal is heard from this distance on.
const HearSubunits = 40_000;

async function waves(state) {
  const {peers, host, byRole, first, identity} = await session(state, 'camp');
  const [left, hidden, right] = ['left.portal.1', 'left.portal.2', 'right.portal.1'];
  const scout = byRole['guest-1'];
  await walk(state, scout, 76_500, 'the first right portal', null, {host});
  for (const peer of peers) {
    await sample(state, peer, row => reading.of(row).world.Portals.some(portal => portal.Id === right),
      peer.role + ' knows the portal');
  }
  const convergences = [await converge(state, peers, 'one known portal')];
  assert.deepEqual(convergences[0].portals, [right], 'only this portal is known');
  // At the main building no zombie of the wave can reach him before the end of the row, not even a runner.
  await walk(state, scout, 0, 'home again', null, {host});

  await caughtPicture(state, peers);
  for (const peer of peers) await calm(state, peer);
  const quiet = peers.map(peer => ({peer, ...silence(state, peer)}));
  const blow = await portalHit(state, host, left, lethal);
  const T0 = portalOf(blow.audit, left).DestroyedAt;
  const called = [hidden, right].map(source => waveOf(blow.audit, 'wave.retaliation.' + left + '.' + source));
  assert.deepEqual(called.map(wave => [wave?.Kind, wave?.TriggeredAt, wave?.ReadyAt, wave?.StartedAt]),
    Array(2).fill(['Retaliation', T0, T0, T0]), 'one wave from each side, at once');
  const until = T0 + 12_000;
  await realTime(state, host, until);
  const delays = pictureDelays(peers);
  await caughtPicture(state, peers, LiveDelayMs);
  const notices = {};
  for (const {peer, before, span} of quiet) {
    const during = span();
    span.stop();
    const own = reading(peer).brief.Survivor.X;
    const near = Math.abs(own - portalOf(blow.audit, left).X) <= HearSubunits;
    requireRule('retaliationNotice', rules.retaliationNotice({portal: left, known: false, near, destroyedAt: T0,
      until, before, during, waves: called.map(({Id, TriggeredAt, ReadyAt}) => ({Id, TriggeredAt, ReadyAt}))}));
    notices[peer.role] = {near, own, records: during.length};
  }

  const from = (row, source) => row.Zombies.filter(zombie => zombie.SourceId === source).map(zombie => zombie.Id);
  const living = await freshAudit(state, host);
  const [silent, shown] = [from(living, hidden), from(living, right)];
  assert(silent.length > 0 && shown.length > 0, 'zombies of both waves live');
  convergences.push(await converge(state, peers, 'a living wave'));
  const together = convergences.at(-1).zombies;
  assert(shown.every(id => together.includes(id)), 'all peers show the zombies of ' + right);
  assert(silent.every(id => !together.includes(id)), 'no peer shows a zombie of ' + hidden);

  const before = newest(scout);
  await inject(state, scout, {action: attackKind, Target: right, Damage: 100});
  const refused = await receipt(state, scout, attackKind, before, 'the hit of a guest');
  assert.equal(refused.runAction.status, 'AccessLost', 'the host refuses the hit of a guest');
  const unhurt = await freshAudit(state, host);
  assert.deepEqual([unhurt.Portals, unhurt.NextTrigger], [living.Portals, living.NextTrigger], 'the hit changes nothing');

  convergences.push(await converge(state, peers, 'the end'));
  const end = requireTime(reading(host).now, T0, T0 + 35_000, 'the last check');
  requireTime(end, 0, 200_000, 'the end');
  const files = await finish(state, 'campaign.headless.lan.waves', peers, {first: first.frame, identity, T0,
    waves: called, delays, notices, silent, shown, refused: refused.runAction, convergences, end});
  return files;
}

// ---------------------------------------------------------------------------------------------------------------
// Group lifecycle.

// Waits until every peer has a record from the present of the host or later.
async function caughtUp(state, peers) {
  const {now} = reading(peers[0]);
  for (const peer of peers) {
    await seen(state, peer, row => row.survivors?.Brief?.Elapsed >= now, peer.role + ' has the time ' + now);
  }
}

// A guest draws and hears a moment a little later than the host. After steps that go faster than real time his picture
// is many seconds behind, and he still hears an old fight. When the steps stop it comes to the present. After real time
// there is nothing to catch up with, so `ms` is short then: a guest who stays behind fails the row.
const LiveDelayMs = 2000;
async function caughtPicture(state, peers, ms) {
  const {now} = reading(peers[0]);
  for (const peer of peers) {
    await seen(state, peer, row => row.campaign?.Crowd?.Elapsed >= now, peer.role + ' draws the time ' + now, ms);
  }
}

// How much older than the present of the host the picture of each player is, in milliseconds. A picture that is ahead
// of the last record of the host has none.
const pictureDelays = peers => {
  const {now} = reading(peers[0]);
  return Object.fromEntries(peers.map(peer => [peer.role, Math.max(0, now - newest(peer).campaign.Crowd.Elapsed)]));
};

// Host time without steps. So the guests see and hear all of it.
async function realTime(state, host, until) {
  while (reading(host).now < until) {
    const next = Math.min(until, reading(host).now + 2000);
    await seen(state, host, row => row.survivors?.Brief?.Elapsed >= next, 'real time until ' + next);
  }
  await caughtUp(state, [host]);
}

// The money of all players and of the stash at one time.
async function purses(state, peers) {
  await caughtUp(state, peers);
  const {StashFunds} = await freshAudit(state, peers[0]);
  return {carried: Object.fromEntries(peers.map(peer => [peer.role, money(newest(peer))])), stash: StashFunds};
}

// Two players send a squad from one rally in the same moment. A tower is in reach too, so both open the list first and
// press the last key together. Each sees the offer of the other's squad only after its own request is on the way. If the
// offer changed before the second press, the game sends nothing for it. Then the first one calls his squad back and both
// begin again.
const AnswerMs = 2000;
async function raceToSend(state, peers, pair, rally, orders) {
  const host = peers[0];
  const kind = 'camp-assault';
  for (let round = 1; round <= 3; round++) {
    const ready = await concurrently(pair.map(peer => () => readyPrompt(state, peer, kind, rally)));
    const before = await purses(state, peers);
    const last = ready.map(row => row.runAction?.sequence ?? 0);
    const keys = await concurrently(pair.map(peer => () => aimTarget(state, peer, 'Rally', rally)));
    await concurrently(pair.map((peer, index) => () => tap(state, peer, keys[index])));
    const pressed = Date.now();
    const answers = await wait(state, () => {
      const rows = pair.map((peer, index) => {
        const {runAction} = newest(peer);
        return runAction?.kind === kind && runAction.sequence > last[index] ? runAction : null;
      });
      return rows.every(Boolean) || rows.some(Boolean) && Date.now() - pressed > AnswerMs ? rows : null;
    }, 'the answers to two sends');
    for (const peer of pair) await closeTargets(state, peer);
    const at = reading(host).now;
    await pass(state, host, 250, 'the money of both');
    const after = await purses(state, peers);
    const outcomes = pair.map((peer, index) => ({role: peer.role, status: answers[index]?.status ?? 'NoRequest'}));
    const own = (purse, role, status) => status === 'Accepted' ? purse
      : {carried: {[role]: purse.carried[role]}, stash: purse.stash};
    for (const {role, status} of outcomes) {
      orders.push({kind: 'send', status, price: RallyPrice, payer: role, before: own(before, role, status),
        after: own(after, role, status)});
    }
    if (answers.every(Boolean)) {
      const race = judgeRace({name: 'one rally', win: ['Accepted'], lose: ['SquadOut'], price: RallyPrice}, outcomes,
        before.carried, after.carried);
      const by = Object.fromEntries(pair.map(peer => [peer.role, peer]));
      return {...race, round, at, before, after, winner: by[race.winner],
        loser: pair.find(peer => peer.role !== race.winner)};
    }
    await pressRally(state, pair[answers.findIndex(Boolean)], 'camp-recall', rally);
    await waitHome(state, host, rally);
  }
  throw new Error('CAMPAIGN_RACE no two requests met');
}

async function waitHome(state, host, rally) {
  while (rallyOf(reading(host).world, rally).State !== 'None'
    || rallyOf(reading(host).world, rally).Ready < SquadSize) {
    requireTime(reading(host).now, 0, 560_000, 'the squad is home');
    await pass(state, host, 1000, 'the squad comes home');
  }
}

const RallyPrice = 25;
const MeleeRole = 'melee-warrior';
const things = person => person.Items.map(({Id, Definition}) => Definition + ' ' + Id);
async function orders(state) {
  const {peers: all, host, byRole, identity} = await session(state, 'camp-siege');
  // Each guest gets any of the free survivors, and only one of them is no warrior. The last guest with a warrior leaves
  // again. The run remembers its survivor, so that one comes back exactly for it.
  const {Warriors} = await freshAudit(state, host);
  const sideOf = role => Warriors.find(row => row.SurvivorId === identity.find(entry => entry.role === role).survivor)?.Side;
  const late = byRole[guestRoles.findLast(sideOf)];
  const side = sideOf(late.role);
  const taken = identity.find(({role}) => role === late.role).survivor;
  const peers = all.filter(peer => peer !== late);
  const pair = peers.slice(1);
  await endRun(state, late);
  await seen(state, host, row => row.snapshot?.Participants.length === peers.length, late.role + ' has left');
  const outward = side === 'Left' ? -1 : 1;
  const [rally, portal] = side === 'Left' ? ['left.rally', 'left.portal.1'] : ['right.rally', 'right.portal.1'];
  await walk(state, pair[0], outward * 76_500, 'the next portal', null, {host});
  for (const peer of peers) {
    await sample(state, peer, row => rallyOf(reading.of(row).world, rally).Next === portal, peer.role + ' knows it');
  }
  const ready = await readySide(state, host, side, SquadSize);
  assert.equal(ready.ready, SquadSize, 'exactly eight are ready');
  for (const peer of pair) {
    await walk(state, peer, 0, 'the main building', null, {host});
    await toMain(state, peer);
    await withdraw(state, peer, 1);
    const {X} = rallyOf(reading(peer).world, rally);
    await walk(state, peer, X, rally, null, {host});
    await standAt(state, peer, X - 400, X + 400, rally);
  }
  await waitHome(state, host, rally);

  // The host takes no other target from a guest than the one that the rally shows.
  const sent = [];
  const [asker] = pair;
  const full = await purses(state, peers);
  const refusedTarget = await campAction(state, asker, 'camp-assault', sendTerms(rally, portal.replace(/1$/, '2')),
    'StaleQuote');
  sent.push({kind: 'send', status: refusedTarget.runAction.status, price: RallyPrice, payer: asker.role, before: full,
    after: await purses(state, peers)});
  assert.deepEqual((await freshAudit(state, host)).Orders, [], 'no squad leaves for a wrong target');
  const {winner, loser, ...race} = await raceToSend(state, peers, pair, rally, sent);
  // A record has the ID of the message. RallyPromptTests holds the sentence with the reason that belongs to it.
  const refusal = await seen(state, loser, row => row.campaign.Rally?.Message, 'the refused player reads why');
  assert.deepEqual([refusal.campaign.Rally.Message, refusal.runAction.status], ['campaign.rally.send-failed', 'SquadOut'],
    'the message of the refusal');
  requireRule('rallyCharge', rules.rallyCharge({orders: sent}));
  const {Orders: [order, ...rest]} = await freshAudit(state, host);
  assert.deepEqual([order.Side, order.PortalId, order.Phase, rest.length], [side, portal, 'Outbound', 0], 'one squad');
  assert(order.Payer, 'the order has a payer');

  // Two new warriors stand ready in the camp when a player takes one of the eight.
  await moreDefenders(state, host, ready.warriors + 2, [MeleeRole]);
  const outbound = await freshAudit(state, host);
  requireTime(outbound.Orders[0]?.Phase === 'Outbound' ? 0 : NaN, 0, 0, 'the squad is on its way');
  const four = [...peers, await join(state, late.role)];
  const joinedAt = reading(host).now;
  const everybody = await identities(state, four);
  assert.equal(everybody.at(-1).survivor, taken, 'the player comes back to the survivor it had');
  const joined = await freshAudit(state, host);
  assert.equal(joined.Orders[0]?.Phase, 'Outbound', 'CAMPAIGN_TIME the squad is still on its way');
  const spare = reading(host).world.Rallies.map(({Id, Ready}) => ({Id, Ready}));
  assert(spare.find(({Id}) => Id === rally).Ready > 0, 'a ready warrior stands at the camp');

  // Somebody else than the payer calls the squad back.
  const border = side === 'Left' ? 'CampLeft' : 'CampRight';
  const outside = () => {
    const {world} = reading(host);
    return ownPeople(world).filter(({Id, X}) => joined.Orders[0].Members.includes(Id)
      && outward * X > Math.abs(world[border])).map(({Id}) => Id);
  };
  while (!outside().length) await pass(state, host, 500, 'the squad leaves the camp');
  const away = outside();
  const before = await purses(state, four);
  const prompts = pair.map(peer => ({peer, pull: stream(state, peer, newest(peer), row => row.campaign.Rally
    && {Elapsed: reading.of(row).now, ...row.campaign.Rally})}));
  const recalled = await pressRally(state, loser, 'camp-recall', rally);
  assert.equal(recalled.runAction.status, 'Accepted', 'everybody may call a squad back');
  const shown = await wait(state, () => {
    const [one, two] = prompts.map(({pull}) => new Map(pull().filter(row => row.State === 'Returning')
      .map(row => [row.Elapsed, row])));
    const at = [...one.keys()].filter(time => two.has(time)).at(-1);
    return at === undefined ? null : [one.get(at), two.get(at)];
  }, 'both players at the rally read Returning');
  for (const {pull} of prompts) pull.stop();
  assert.deepEqual(shown[0].OnTheWay, shown[1].OnTheWay, 'both read the same number');
  assert(shown[0].OnTheWay > 0, 'somebody is on his way home');
  sent.push({kind: 'recall', status: 'Accepted', price: 0, payer: loser.role, before, after: await purses(state, four)});
  requireRule('rallyCharge', rules.rallyCharge({orders: sent}));
  const convergences = [await converge(state, four, 'the squad returns')];
  await waitAudit(state, host, row => !row.Orders.length, 'the squad is home', {near: 500});
  convergences.push(await converge(state, four, 'the squad is home'));

  // From the first row without him on, and at the latest from the time at which he had his player.
  const rows = auditRows(host).filter(row => row.Elapsed >= race.at && row.Orders.length)
    .map(row => ({Elapsed: row.Elapsed, Members: row.Orders[0].Members}))
    .filter((row, index, all) => row.Elapsed >= joinedAt
      || all.slice(0, index + 1).some(({Members}) => !Members.includes(taken)));
  const kept = order.Members.filter(id => id !== taken).map(Id => ({Id,
    Before: things(outbound.People.find(person => person.Id === Id)),
    After: things(joined.People.find(person => person.Id === Id))}));
  const change = {taken, before: outbound.Orders[0].Members, rows, kept};
  requireRule('takenOver', takenOver(change));
  const end = requireTime(reading(host).now, 0, 590_000, 'the end');
  return finish(state, 'campaign.headless.lan.orders', four, {identity: everybody, first: identity, side, ready,
    race: {...race, winner: winner.role, loser: loser.role}, refusal: refusal.campaign.Rally, orders: sent, change, spare,
    away, shown, convergences, end});
}

// Reads on all peers whether something is shown, one row for each change of the time or of the answer.
function watchAll(state, peers, shown) {
  const spans = peers.map(peer => {
    const frames = framesAfter(peer, {frame: newest(peer).frame - 1});
    const pull = () => frames().filter(row => row.survivors?.Brief)
      .map(row => ({Elapsed: row.survivors.Brief.Elapsed, Shown: shown(row)}));
    (state.streams ??= new Set()).add(pull);
    pull.stop = () => state.streams.delete(pull);
    return {role: peer.role, pull};
  });
  const compact = rows => rows.filter((row, index) => !index || row.Elapsed !== rows[index - 1].Elapsed
    || row.Shown !== rows[index - 1].Shown);
  return {read: async () => {
    await caughtUp(state, peers);
    await wait(state, () => {
      for (const pull of state.streams) pull();
      return spans.every(({pull}) => pull().at(-1)?.Shown);
    }, 'all peers change', 5000).catch(() => null);
    const sample = {peers: spans.map(({role, pull}) => ({role, rows: compact(pull())}))};
    requireRule('together', together(sample));
    for (const {pull} of spans) pull.stop();
    return Object.fromEntries(sample.peers.map(({role, rows}) => {
      const at = rows.findIndex(row => row.Shown);
      return [role, {before: rows[at - 1].Elapsed, at: rows[at].Elapsed, records: rows.length}];
    }));
  }};
}

const cardOf = row => row.campaign?.Outcome?.Card === true;
const screenOf = row => row.campaign?.Outcome?.Screen === true;
async function outcomes(state) {
  const {peers, host, byRole, identity} = await session(state, 'camp-last-portal');
  const [asker, , leaver] = guestRoles.map(role => byRole[role]);
  const portal = 'right.portal.1';
  // The others come home in short steps, so they stop beside the way of the arrows. The zombies come from the right.
  // The players wait so far behind the main building that no zombie beside it turns to them, and the arrows pass high
  // over them. So no player dies before the end.
  await gather(state, host);
  const goAway = peer => walk(state, peer, -30_000 + peers.indexOf(peer) * 500, 'away from the zombies', null, {host});
  for (const peer of peers) await goAway(peer);
  await portalHit(state, host, portal, 1);
  const crowd = await waitAudit(state, host, row => row.Zombies.length >= 3, 'three living zombies', {near: 500});
  const cues = Object.fromEntries(peers.map(peer => [peer.role, outcomeCues(state, peer, newest(peer))]));

  const cards = watchAll(state, peers, cardOf);
  const {audit: won} = await portalHit(state, host, portal, lethal);
  assert.deepEqual([won.Outcome.VictoryDay, won.Outcome.Dismissed], [1, false], 'the victory');
  const cardShown = await cards.read();
  const days = Object.fromEntries(peers.map(peer => [peer.role, newest(peer).campaign.Outcome.Day]));
  assert.deepEqual(Object.values(days), [1, 1, 1, 1], 'the same day on all cards');
  assert.deepEqual(peers.map(peer => newest(peer).campaign.Outcome.MayContinue), [true, false, false, false],
    'only the host may continue');
  const convergences = [await converge(state, peers, 'the victory')];

  // A guest cannot close the card.
  const refused = await continueRun(state, asker);
  await caughtUp(state, peers);
  assert.equal(refused.closed, false, 'a guest cannot continue');
  assert.equal((await freshAudit(state, host)).Outcome.Dismissed, false, 'the card stays open');
  for (const peer of peers) {
    assert.deepEqual([cardOf(newest(peer)), reading(peer).world.Outcome.Dismissed], [true, false], peer.role
      + ' keeps the card');
  }

  // One guest leaves from his card. The others play on.
  cues[leaver.role].stop();
  const heardByLeaver = cues[leaver.role].read();
  await leaveByCard(state, leaver);
  const three = peers.filter(peer => peer !== leaver);
  await identities(state, three);
  assert(three.every(peer => surfaceOf(newest(peer)) === 'card'), 'the others keep their cards');

  const before = await ownStateOf(state, host);
  const living = (await freshAudit(state, host)).Zombies.map(({Id}) => Id);
  const closing = watchAll(state, three, row => !cardOf(row));
  const closed = await continueRun(state, host);
  assert.equal(closed.closed, true, 'the host continues');
  const cardClosed = await closing.read();
  const after = await ownStateOf(state, host);
  requireRule('onlyDismissed', onlyDismissed({before, after}));
  assert.deepEqual((await freshAudit(state, host)).Zombies.map(({Id}) => Id), living, 'the same zombies live on');
  convergences.push(await converge(state, three, 'after Continue'));

  await join(state, leaver.role);
  const again = await identities(state, peers);
  assert.deepEqual([surfaceOf(newest(leaver)), reading(leaver).world.Outcome.VictoryDay,
    reading(leaver).world.Outcome.Dismissed], ['play', 1, true], 'the returned player sees no card');
  cues[leaver.role] = outcomeCues(state, leaver, newest(leaver));
  convergences.push(await converge(state, peers, 'the player is back'));
  // His survivor went to the fire while he was away.
  await goAway(leaver);

  // The stand-in destroys the main building.
  const screens = watchAll(state, peers, screenOf);
  let shots = 0;
  let ended = false;
  while (!ended) {
    requireTime(reading(host).now, 0, 590_000, 'the defeat');
    if (shots < 30 && clearForMain(reading(host).row)) {
      await strikeSite(state, host, 'main', true);
      shots++;
    }
    for (const size of [1000, 300]) ended ||= await stepToEnd(state, host, size);
  }
  const {Outcome} = await freshAudit(state, host);
  assert.deepEqual([Outcome.VictoryAt, Outcome.VictoryDay, Outcome.DefeatDay, Outcome.MainDestroyed,
    Outcome.NoSurvivors], [won.Outcome.VictoryAt, 1, 1, true, false], 'the main building fell after the victory');
  const screenShown = await screens.read();
  const defeats = Object.fromEntries(peers.map(peer => {
    const {Day, Causes, EarlierVictoryDay} = newest(peer).campaign.Outcome;
    return [peer.role, {Day, Causes, EarlierVictoryDay}];
  }));
  for (const peer of peers) {
    assert.deepEqual(defeats[peer.role], {Day: 1, Causes: ['MainDestroyed'], EarlierVictoryDay: 1}, peer.role);
  }
  const lost = await requireLost(state, host, {Day: 1, Causes: ['MainDestroyed'], EarlierVictoryDay: 1});
  convergences.push(await converge(state, peers, 'the defeat'));
  const heard = Object.fromEntries(peers.map(peer => [peer.role, cues[peer.role].read()]));
  for (const {stop} of Object.values(cues)) stop();
  const rows = endRows(auditRows(host));
  heard[leaver.role] = [...heardByLeaver, ...heard[leaver.role]];
  for (const peer of peers) requireRule('outcomeOnce', outcomeOnce({rows, cues: heard[peer.role]}));

  // After the defeat nobody joins this run again.
  await resetRun(state, [leaver]);
  assert.equal(surfaceOf(newest(leaver)), 'menu', 'the defeat screen leads to the menu');
  await identities(state, three);
  await askToJoin(state, leaver);
  const rejected = await seen(state, leaver, row => row.error, 'the answer to the join');
  assert.equal(rejected.error, 'Ended', 'the host refuses the join');
  await seen(state, leaver, row => row.frame > rejected.frame + 30, 'the menu stays');
  assert.equal(surfaceOf(newest(leaver)), 'menu', 'the refused player stays in the menu');
  await identities(state, three);
  for (const peer of three) {
    const {Day, Causes, EarlierVictoryDay, Screen} = newest(peer).campaign.Outcome;
    assert.deepEqual([{Day, Causes, EarlierVictoryDay}, Screen], [defeats[peer.role], true], peer.role + ' is unchanged');
  }
  return finish(state, 'campaign.headless.lan.outcomes', peers, {identity, again, zombies: crowd.Zombies.length, cardShown,
    days, refused, closed, cardClosed, dismissal: {before, after}, shots, Outcome, screenShown, defeats, lost, heard,
    rejected: rejected.error, convergences});
}

// The three steps of an ordinary join by address, without the wait for an answer.
async function askToJoin(state, peer) {
  await activate(state, peer, 'Menu/Join');
  await inject(state, peer, {action: 'address', address: '127.0.0.1:' + state.port});
  await activate(state, peer, 'Browser/JoinAddress');
}

// The stand-in shoots from the west, so the player first walks past all others. `open` runs before the first arrow.
async function shootPlayer(state, host, peer, open = null) {
  const victim = reading(peer).brief.Survivor.Id;
  const placeOf = id => ownPeople(reading(host).world).find(person => person.Id === id)?.X;
  const westmost = () => Math.min(...ownPeople(reading(host).world).filter(({Id}) => Id !== victim).map(({X}) => X));
  await walk(state, peer, -10_000, 'west of the main building', null, {host});
  if (westmost() < placeOf(victim) + 300) {
    await walk(state, peer, Math.max(-20_000, westmost() - 1000), 'past the others', null, {host});
  }
  await open?.();
  let shots = 0;
  while (placeOf(victim) !== undefined) {
    if (shots >= 8) throw new Error('CAMPAIGN_ARROWS ' + victim + ' lives after ' + shots);
    assert(westmost() > placeOf(victim), 'nobody stands before the player');
    await shoot(state, host, victim);
    shots++;
    for (const size of [1000, 300]) await pass(state, host, size, 'the arrow flies');
  }
  await seen(state, peer, row => row.spectator?.Visible, 'the player watches');
  return {victim, shots};
}

// The card of a dead player has the focus in every state: after a death with an open inventory, map or in-run menu, and
// when a teammate dies or takes a new survivor, also while the in-run menu covers the card. Enter shows where the focus
// is: on the row of a teammate it follows him, on Next teammate it follows the first one after a loss, and on Respawn it
// would take a survivor. After the one `focus` request the driver sends keys only. At the end guest-2 is dead.
async function cardKeepsTheFocus(state, {host, east, west, watcher}) {
  const survivorOf = peer => reading(peer).brief.Survivor.Id;
  const opened = async (peer, code, surface) => {
    await tap(state, peer, code);
    await seen(state, peer, row => surfaceOf(row) === surface, peer.role + ' sees ' + surface);
  };
  const settled = async (peer, label) => {
    const {frame} = newest(peer);
    await seen(state, peer, row => row.frame > frame + 3, label);
  };
  // The player of the card knows that the survivor is dead, and he could take a new one himself.
  const lost = (peer, victim) => seen(state, peer, row => row.spectator?.CanRespawn
    && !ownPeople(reading.of(row).world).some(({Id}) => Id === victim), peer.role + ' knows the death of ' + victim);
  const enterFollows = async (peer, survivor, label) => {
    await settled(peer, label);
    await tap(state, peer, key.enter);
    const row = await seen(state, peer, entry => entry.spectator?.Followed?.Survivor === survivor
      || !entry.spectator?.Visible, label + ', then Enter');
    assert.equal(row.spectator.Followed?.Survivor, survivor, label + ' follows ' + survivor);
    assert.equal(row.spectator.CanRespawn, true, label + ' leaves Respawn alone');
  };
  const toRespawn = [menuCodes.left, menuCodes.up];

  // His own row stays, although another teammate dies behind the menu.
  assert.equal(newest(watcher).spectator.Followed.Survivor, survivorOf(west), 'the player follows guest-2');
  const slot = reading(host).world.People.find(({Id}) => Id === survivorOf(east)).ControllerSlot;
  await inject(state, watcher, {action: 'focus', control: 'SpectatorCard/Teammates/Teammate_' + slot});
  await opened(watcher, key.escape, 'run menu');
  const deaths = [await shootPlayer(state, host, west, () => opened(west, key.inventory, 'panel'))];
  await lost(watcher, deaths[0].victim);
  await opened(watcher, key.escape, 'play');
  await enterFollows(watcher, survivorOf(east), 'the row of guest-1 behind the menu');

  // His own row goes away behind the menu, while another teammate comes back.
  await opened(watcher, key.escape, 'run menu');
  await lost(west, deaths[0].victim);
  await enterFollows(west, survivorOf(host), 'the death with an open inventory');
  await respawnByKeys(state, west, 'Left and Up', toRespawn);
  deaths.push(await shootPlayer(state, host, east, () => opened(east, MapKey, 'map')));
  await lost(watcher, deaths[1].victim);
  await opened(watcher, key.escape, 'play');
  await enterFollows(watcher, survivorOf(host), 'the lost row of guest-1 behind the menu');
  await lost(east, deaths[1].victim);
  await enterFollows(east, survivorOf(host), 'the death with an open map');

  // His own row goes away before his eyes.
  for (const code of [menuCodes.down, menuCodes.down]) await tap(state, watcher, code);
  await enterFollows(watcher, survivorOf(west), 'the row of guest-2');
  deaths.push(await shootPlayer(state, host, west, () => opened(west, key.escape, 'run menu')));
  await lost(watcher, deaths[2].victim);
  await enterFollows(watcher, survivorOf(host), 'the lost row of guest-2');
  await lost(west, deaths[2].victim);
  await opened(west, key.escape, 'play');
  await enterFollows(west, survivorOf(host), 'the death with an open menu');
  for (const peer of [watcher, east]) await respawnByKeys(state, peer, 'Left and Up', toRespawn);
  return {deaths, survivors: [watcher, east].map(survivorOf)};
}

async function exploration(state) {
  const {peers, host, byRole, identity} = await session(state, 'camp');
  const [east, west, watcher] = guestRoles.map(role => byRole[role]);
  const [near, far] = [['left.portal.1', 'right.portal.1'], 'right.portal.3'];
  const edges = campaignContent(state.root).map.edges.map(edge => edge * 1000);
  const spans = peers.map(peer => placeSpan(state, peer, {frame: newest(peer).frame - 1}));
  const grounds = async () => {
    await caughtUp(state, peers);
    return Object.fromEntries(peers.map((peer, index) => {
      const rows = spans[index].rows().map(({Elapsed, explored, People}) => ({Elapsed, Spans: explored, People}));
      requireRule('revealed ' + peer.role, revealed({edges, rows}));
      return [peer.role, rows.at(-1).Spans];
    }));
  };
  const markers = peer => newest(peer).campaign.Map.Markers.filter(({Kind}) => Kind === 'portal' || Kind === 'ruin')
    .map(({Id, Kind}) => Kind + ' ' + Id).sort();
  const requireNear = label => peers.forEach(peer => assert.deepEqual(markers(peer), near.map(id => 'portal ' + id),
    peer.role + ' marks ' + label));

  await walk(state, east, 77_000, 'past the first right portal', null, {host});
  await walk(state, west, -77_000, 'past the first left portal', null, {host});
  for (const peer of peers) await seen(state, peer, row => row.campaign?.Map.Markers.filter(({Kind}) => Kind
    === 'portal').length === near.length, peer.role + ' knows both portals');
  const convergences = [await converge(state, peers, 'two known sides')];
  assert.deepEqual(convergences[0].portals, near, 'both portals on all peers');
  requireNear('both portals');
  const wide = await grounds();
  await walk(state, east, 2000, 'back to the camp', null, {host});
  await walk(state, west, 2000, 'back to the camp', null, {host});
  assert.deepEqual(await grounds(), wide, 'the ground stays known');
  requireNear('both portals after the way back');

  // A dead player reveals nothing, whoever he watches.
  const {victim, shots} = await shootPlayer(state, host, watcher);
  const deadAt = reading(host).now;
  const followed = [];
  for (const peer of peers.filter(entry => entry !== watcher)) {
    await activate(state, watcher, 'SpectatorCard/NextTeammate');
    const choice = await seen(state, watcher, row => row.spectator.Followed
      && !followed.includes(row.spectator.Followed.Survivor), 'the next teammate');
    followed.push(choice.spectator.Followed.Survivor);
    for (let index = 0; index < 4; index++) await pass(state, host, 1000, 'the player follows ' + peer.role);
  }
  assert.deepEqual([...followed].sort(), identity.map(({survivor}) => survivor).filter(id => id !== victim).sort(),
    'the player watched all others');
  assert.deepEqual(await grounds(), wide, 'the death and the watching reveal nothing');
  requireNear('nothing new for a spectator');
  // The four players need seven survivors, and a new camp has six. The place of the dead one is free for a recruit.
  await toMain(state, host);
  await withdraw(state, host, 1);
  const recruit = await recruitOne(state, host, campaignContent(state.root));
  const focus = await cardKeepsTheFocus(state, {host, east, west, watcher});

  // Nobody learns that an unknown portal fell.
  await caughtPicture(state, peers);
  for (const peer of peers) await calm(state, peer);
  const quiet = peers.map(peer => ({peer, ...silence(state, peer)}));
  const blow = await portalHit(state, host, far, lethal);
  const T0 = portalOf(blow.audit, far).DestroyedAt;
  assert(T0 !== null, 'the far portal is destroyed');
  const until = T0 + 10_000;
  await realTime(state, host, until);
  const delays = pictureDelays(peers);
  await caughtPicture(state, peers, LiveDelayMs);
  const told = {};
  for (const {peer, before, span} of quiet) {
    const rows = span();
    span.stop();
    requireRule('retaliationNotice ' + peer.role, rules.retaliationNotice({portal: far, known: false, near: false,
      destroyedAt: T0, until, waves: calledBy(blow.audit, far), before, during: rows}));
    told[peer.role] = {records: rows.length};
  }
  requireNear('no far portal');
  const last = await freshAudit(state, host);
  assert.deepEqual(await grounds(), wide, 'the ground at the end');
  assert.deepEqual(wide.host, last.Explored.flatMap(({From, To}) => [From, To]), 'the shown ground is the real one');
  const hidden = last.Zombies.map(({Id, X}) => ({Id, X}));
  assert(hidden.length > 0, 'the fall of the far portal calls zombies');
  convergences.push(await converge(state, peers, 'the end'));
  for (const span of spans) span.stop();
  const end = requireTime(reading(host).now, 0, 300_000, 'the end');
  return finish(state, 'campaign.headless.lan.exploration', peers, {identity, wide, victim, shots, deadAt,
    followed, recruit, T0, delays, told, hidden, convergences, focus, end});
}

const cases = tracked({
  'campaign.headless.lan.start': start,
  'campaign.headless.lan.waves': waves,
  'campaign.headless.lan.orders': orders,
  'campaign.headless.lan.outcomes': outcomes,
  'campaign.headless.lan.exploration': exploration,
});

function budgetMs(ids) {
  if (!Array.isArray(ids) || !ids.length) throw new Error('HEADLESS_BUDGET_SELECTION');
  let total = sessionAllowanceMs;
  for (const id of ids) {
    if (!Object.hasOwn(caseAllowanceMs, id)) throw new Error('HEADLESS_BUDGET_CASE ' + id);
    total += caseAllowanceMs[id] + resetAllowanceMs;
  }
  return total;
}

// The samples share no object, so a test can change one place of them.
const startSample = (players, controlled) => ({players, controlled, survivors: ['survivor-01', 'survivor-02', 'survivor-03',
  'survivor-04'], kit: {'IT-01': 2000, 'IT-12': 13}, main: {Tier: 1, State: 'Completed'}, sites: [{Id: 'left.wall.1', State: 'Unbuilt'}],
portals: [{Id: 'left.portal.1', Health: 2500, Maximum: 2500}]});
const waveSample = () => ({Id: 'wave.regular.2.left.portal.1', Count: 6, Stage: 0, Weights: [75, 25], Quality: 'Q0'});
const squadSample = Array.from({length: SquadSize}, (_, index) => 'survivor-' + String(index + 4).padStart(2, '0'));
const sevenSample = squadSample.slice(1);
// Every judge with a good sample, as in the solo driver.
const judges = {
  sameStart: {judge: sameStart, mayBeEmpty: [], good: {expected: {survivors: 4, portals: 1,
    kit: {'IT-01': 2000, 'IT-12': 13}}, one: startSample(1, ['survivor-01']),
  four: startSample(4, ['survivor-01', 'survivor-02', 'survivor-03', 'survivor-04'])}},
  sameWaves: {judge: sameWaves, mayBeEmpty: [], good: {runs: [1, 4].map(players => ({players, secret: 'A7',
    waves: [waveSample()]}))}},
  together: {judge: together, mayBeEmpty: [], good: {peers: [{role: 'host', rows: [{Elapsed: 1000, Shown: false},
    {Elapsed: 1016, Shown: true}, {Elapsed: 1033, Shown: true}]}, {role: 'guest-1', rows: [{Elapsed: 990, Shown: false},
    {Elapsed: 1050, Shown: true}]}]}},
  takenOver: {judge: takenOver, mayBeEmpty: [], good: {taken: 'survivor-04', before: squadSample,
    rows: [1000, 1500].map(Elapsed => ({Elapsed, Members: [...sevenSample]})),
    kept: sevenSample.map(Id => ({Id, Before: ['IT-07 12'], After: ['IT-07 12']}))}},
};

module.exports = {
  open: native.open, reset: state => resetRow(state), close: state => closeCampaign(state), budgetMs, cases,
  endFiles: native.endFiles,
  caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs, roles, judges,
  helpers: {session, identities, converge, agreement, publicRow, hiddenNames, hiddenFacts, noGuestAudit, recordsFrom,
    searchRun, finish, caughtUp, purses, watchAll, heldTab, askToJoin, together, takenOver},
};
