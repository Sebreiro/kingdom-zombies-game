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

const {wait, inject, receipt, publicWorld} = native.helpers;
const {join, stream, sample, tracked} = camp.helpers;
const {newest, reading, seen, freshAudit, enterCampaign, walk, watchTo, portalHit, portalOf, waveOf, silence,
  requireTime, requireRule, resetRun, closeCampaign, placeRow} = solo.helpers;
const {rules} = solo;

const guestRoles = ['guest-1', 'guest-2', 'guest-3'];
const roles = ['host', ...guestRoles];
const auditFile = 'campaign-audit.ndjson';
const attackKind = 'fixture-portal-attack';
const lethal = 10_000;

const sessionAllowanceMs = 120_000;
const resetAllowanceMs = 40_000;
const caseAllowanceMs = {
  'campaign.headless.lan.waves': 60_000,
};

// ---------------------------------------------------------------------------------------------------------------
// What a guest may not know.

// Members of the hidden campaign state, and members of private rows that no public row has.
const hiddenMembers = new Set(['Seed', 'RuntimeContract', 'Waves', 'ReadyAt', 'TriggeredAt', 'Released',
  'LastDefenseAt', 'NextTrigger', 'Zombies', 'PortalHits', 'StashFunds']);
const privateMembers = new Set([...hiddenMembers, 'Items', 'Stamp', 'StashMoney', 'Foods', 'ItemId', 'Quick',
  'Quantity', 'RootTime', 'Health', 'Stamina']);

function memberIn(value, names) {
  if (value === null || typeof value !== 'object') return null;
  for (const [name, inner] of Object.entries(value)) {
    if (!Array.isArray(value) && names.has(name)) return name;
    const found = memberIn(inner, names);
    if (found) return found;
  }
  return null;
}

// Fails when a record of a guest, complete or short, has a hidden fact. The health of a known portal and of a site is
// public. `secrets` are texts that must stand nowhere in the record, such as the seed of the run.
function hiddenFacts(role, row, secrets = []) {
  const {survivors, campaign} = row;
  const word = memberIn(survivors ? publicWorld(row) : null, privateMembers)
    ?? memberIn(survivors?.Views, hiddenMembers) ?? memberIn(campaign, hiddenMembers);
  if (word) throw new Error('CAMPAIGN_LEAK ' + role + ' ' + word);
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

const publicMembers = ['Clock', 'Outcome', 'Explored', 'Portals', 'Rallies', 'Sites', 'Plants', 'Wildlife', 'People',
  'Guards', 'Hostiles', 'Bodies', 'Spits', 'Impacts', 'CampEvents'];
const mapKinds = ['border', 'camp', 'tower', 'wall', 'portal', 'ruin'];

// What every player sees of the campaign and the camp in a complete record, and the fixed marks on his map.
function publicRow(row) {
  const {world, now} = reading.of(row);
  if (!world) return undefined;
  const {Explored, Markers} = row.campaign.Map;
  return {frame: row.frame, Elapsed: now, Ground: Explored, Markers: Markers.filter(({Kind}) => mapKinds.includes(Kind)),
    ...Object.fromEntries(publicMembers.map(name => [name, world[name]]))};
}

// The newest host time that every role has a record of, or null. The first member that differs there, or that a role
// lacks, fails.
function agreement(rowsByRole) {
  const names = Object.keys(rowsByRole);
  if (names.length < 2) throw new Error('CAMPAIGN_CONVERGE_ROLES ' + names.join());
  const known = names.map(role => new Map(rowsByRole[role].map(row => [row.Elapsed, row])));
  const common = [...known[0].keys()].filter(at => known.every(rows => rows.has(at)));
  if (!common.length) return null;
  const Elapsed = Math.max(...common);
  const rows = known.map(entry => entry.get(Elapsed));
  for (const member of [...publicMembers, 'Ground', 'Markers']) {
    const first = JSON.stringify(rows[0][member]);
    const other = names.find((role, index) => rows[index][member] === undefined
      || JSON.stringify(rows[index][member]) !== first);
    if (other) {
      throw new Error('CAMPAIGN_CONVERGE ' + member + ' ' + other + ' at ' + Elapsed + ': '
        + JSON.stringify(rows[names.indexOf(other)][member])?.slice(0, 600) + ' | ' + first?.slice(0, 600));
    }
  }
  return {Elapsed, frames: Object.fromEntries(names.map((role, index) => [role, rows[index].frame])),
    zombies: rows[0].Hostiles.flatMap(chunk => chunk.Ids), bodies: rows[0].Bodies.flatMap(chunk => chunk.Ids),
    portals: rows[0].Portals.map(portal => portal.Id), explored: rows[0].Ground, outcome: rows[0].Outcome};
}

// Above this number most records are short, and the complete ones of four processes rarely share one host time.
const CompleteBodies = 64;
const ConvergeMs = 15_000;

async function converge(state, peers, label) {
  const {now, brief} = reading(peers[0]);
  const bodies = brief.People + brief.Zombies + brief.Bodies;
  if (bodies > CompleteBodies) throw new Error('CAMPAIGN_CONVERGE_BODIES ' + bodies);
  const streams = peers.map(peer => stream(state, peer, newest(peer), publicRow));
  try {
    const result = await wait(state, () => {
      const rows = streams.map(pull => pull().filter(row => row.Elapsed > now));
      return rows.every(list => list.length)
        && agreement(Object.fromEntries(peers.map((peer, index) => [peer.role, rows[index]])));
    }, 'one host time on all peers: ' + label, ConvergeMs);
    return {label, ...result};
  } finally {
    for (const pull of streams) pull.stop();
  }
}

// The host opens a run and the guests join one after the other. Each peer is its own process with its own survivor.
async function session(state, mode, guests = guestRoles) {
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

// Ends a row: every record of a guest is searched for hidden facts, and every peer is judged for places outside the
// known ground. Then the evidence is written.
async function finish(state, id, peers, observations) {
  const [host] = peers;
  const {Seed, Portals} = await freshAudit(state, host);
  const portals = Portals.map(({Id, X}) => ({Id, X}));
  const searched = {};
  for (const peer of peers) {
    const places = [];
    const zombies = new Set();
    let records = 0;
    for (const row of recordsFrom(peer, state.marks.get(peer.role) ?? 0)) {
      records++;
      if (peer !== host) hiddenFacts(peer.role, row, [String(Seed), 'wave.']);
      const place = row.survivors ? placeRow(peer.role, row) : null;
      if (!place) continue;
      for (const shown of place.zombies) zombies.add(shown);
      if (place.Elapsed === places.at(-1)?.Elapsed) places.pop();
      places.push(place);
    }
    requireRule('hiddenPlace', rules.hiddenPlace({portals, frames: places}));
    searched[peer.role] = {records, places: places.length, zombies: [...zombies]};
  }
  noGuestAudit(peers);
  return [...native.helpers.evidence(state, id, peers, {...observations, searched, steps: state.steps}),
    path.join(host.directory, auditFile)];
}

// ---------------------------------------------------------------------------------------------------------------
// Cases.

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

  const quiet = peers.map(peer => ({peer, ...silence(state, peer)}));
  const blow = await portalHit(state, host, left, lethal);
  const T0 = portalOf(blow.audit, left).DestroyedAt;
  const called = [hidden, right].map(source => waveOf(blow.audit, 'wave.retaliation.' + left + '.' + source));
  assert.deepEqual(called.map(wave => [wave?.Kind, wave?.TriggeredAt, wave?.ReadyAt, wave?.StartedAt]),
    Array(2).fill(['Retaliation', T0, T0, T0]), 'one wave from each side, at once');
  await walk(state, scout, 45_000, 'away from the portal', null, {host, near: 500, watch: true});
  await watchTo(state, host, T0 + 12_000, {near: 500});
  const notices = {};
  for (const {peer, before, span} of quiet) {
    const during = span();
    span.stop();
    const own = reading(peer).brief.Survivor.X;
    const near = Math.abs(own - portalOf(blow.audit, left).X) <= HearSubunits;
    requireRule('retaliationNotice', rules.retaliationNotice({destroyedAt: T0, near, before, during,
      waves: called.map(({Id, TriggeredAt, ReadyAt}) => ({Id, TriggeredAt, ReadyAt}))}));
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
  const end = requireTime(reading(host).now, T0, T0 + 40_000, 'the last check');
  requireTime(end, 0, 200_000, 'the end');
  const files = await finish(state, 'campaign.headless.lan.waves', peers, {first: first.frame, identity, T0,
    waves: called, notices, silent, shown, refused: refused.runAction, convergences, end});
  return files;
}

// ---------------------------------------------------------------------------------------------------------------
// Group lifecycle.

const cases = tracked({
  'campaign.headless.lan.waves': waves,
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

module.exports = {
  open: native.open, reset: state => resetRun(state), close: state => closeCampaign(state), budgetMs, cases,
  caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs, roles,
  helpers: {session, identities, converge, agreement, publicRow, hiddenFacts, noGuestAudit, recordsFrom, finish},
};
