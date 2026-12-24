'use strict';

// Solo headless scenarios of the zombie campaign: fresh runs in the camp setups, driven through production input in one
// owned process. Every host-time step obeys nextStep, every wait has a limit and a name, and every rule is judged by a
// function that refuses an empty or incomplete sample. The saved procedures are in 08-SCENARIOS.md. The other campaign
// drivers import `helpers`, `rules` and `judges` from here.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const network = require('../../tools/lan-checks/network.cjs');
const {lines} = require('../../tools/lan-checks/rendered.cjs');
const native = require('./survivors-headless.cjs');
const camp = require('./camp-headless.cjs');

const {key, wait, inject, receipt, framesAfter, endRun} = native.helpers;
const {NearStepMs, FarStepMs} = camp;
const {step, advance, sample, enter, campAction, withdraw, hold, toMain, header, money, rolePrice, recruitPrice,
  unassigned, tracked} = camp.helpers;

const sessionAllowanceMs = 60_000;
const resetAllowanceMs = 20_000;
const caseAllowanceMs = {
  'campaign.headless.defenders': 240_000,
};

const SubunitsPerUnit = 1000;
const auditFile = 'campaign-audit.ndjson';
// The game reads the hidden facts at most once per this time of its process (CampaignAuditFile).
const AuditReadMs = 100;
const attackKind = 'fixture-portal-attack';
const newest = peer => lines(path.join(peer.directory, 'frames.ndjson')).at(-1) ?? null;

// ---------------------------------------------------------------------------------------------------------------
// Readers.

// The only place of the campaign drivers that opens the world of a record. `now` is the host time of the newest record
// and `brief` its short facts; `row` is the newest complete record, `world` its world, and `behind` how much older that
// world is. In a large fight most records are short, so the newest record alone may have no world.
function reading(peer) {
  const rows = lines(path.join(peer.directory, 'frames.ndjson'));
  const last = rows.at(-1);
  const row = rows.findLast(entry => entry.survivors?.World);
  if (!row || !last.survivors) throw new Error('CAMPAIGN_NO_WORLD ' + peer.role);
  assert.equal(last.pid, peer.pid, peer.role + ' frame pid');
  assert.equal(last.provenance, 'read-only-state-observation');
  const {world} = reading.of(row);
  const brief = last.survivors.Brief;
  return {now: brief.Elapsed, brief, row, world, behind: brief.Elapsed - world.Elapsed};
}

// The same for one record of a stream; `world` is null in a short record.
reading.of = row => ({now: row.survivors.Brief.Elapsed, brief: row.survivors.Brief, row,
  world: row.survivors.World ?? null, behind: 0});

const cueName = entry => entry.split(':').slice(1).join(':');

// What a player hears and reads in one record, for the judges of silence.
function quietRow(row) {
  const {spectator, campWindow, campaign, campClock} = row;
  const texts = list => list.filter(text => typeof text === 'string' && text.length > 0);
  return {Elapsed: row.survivors.Brief.Elapsed, cues: row.campCues ?? [], music: row.sounds?.Piece ?? '',
    notices: texts([row.error, spectator?.TransferNotice, spectator?.FollowNotice, campWindow?.Feedback,
      campaign?.Rally?.Message]),
    hud: texts([campClock?.Text, campClock?.Warning ? 'warning' : null])};
}

// Every record of a run after `before`, also the short ones. The returned reader fails on a gap. It is an open stream of
// the state, so the shared waits keep pulling it; `stop` ends it.
function quietSpan(state, peer, before) {
  const frames = framesAfter(peer, before);
  const pull = () => frames().filter(row => row.survivors?.Brief).map(quietRow);
  (state.streams ??= new Set()).add(frames);
  pull.stop = () => state.streams.delete(frames);
  frames.stop = pull.stop;
  return pull;
}

// The audit rows of one file, read as they arrive. A torn last line waits for its rest.
const audits = new Map();
function auditLines(peer) {
  const file = path.join(peer.directory, auditFile);
  if (!fs.existsSync(file)) throw new Error('CAMPAIGN_AUDIT_MISSING ' + peer.role);
  let stream = audits.get(file);
  if (!stream) {
    const launched = JSON.parse(fs.readFileSync(path.join(peer.directory, 'launch.json'), 'utf8'));
    assert.deepEqual([launched.role, launched.pid], [peer.role, peer.pid], 'the audit belongs to another process');
    audits.set(file, stream = {offset: 0, carry: Buffer.alloc(0), rows: []});
  }
  const size = fs.statSync(file).size;
  assert(size >= stream.offset, 'CAMPAIGN_AUDIT_REPLACED ' + peer.role);
  if (size === stream.offset) return stream.rows;
  const added = Buffer.alloc(size - stream.offset);
  const descriptor = fs.openSync(file, 'r');
  try {
    const read = fs.readSync(descriptor, added, 0, added.length, stream.offset);
    stream.offset += read;
    stream.carry = Buffer.concat([stream.carry, added.subarray(0, read)]);
  } finally {
    fs.closeSync(descriptor);
  }
  const end = stream.carry.lastIndexOf(10) + 1;
  for (const line of stream.carry.subarray(0, end).toString('utf8').split('\n')) {
    if (line) stream.rows.push(JSON.parse(line));
  }
  stream.carry = stream.carry.subarray(end);
  return stream.rows;
}

// Every audit row of the present run, and the newest one. `enterCampaign` marks where a run begins.
const auditRows = peer => auditLines(peer).slice(peer.auditFrom ?? 0);
const audit = peer => auditRows(peer).at(-1) ?? null;

// A poll reads a file that the game may be writing or has not made yet. Windows refuses to open it then, so the poll
// sees nothing and asks again.
function settledRead(read) {
  try {
    return read();
  } catch (error) {
    if (['EBUSY', 'EPERM', 'EACCES', 'ENOENT'].includes(error.code)) return null;
    if (/^CAMPAIGN_AUDIT_MISSING /.test(error.message)) return null;
    throw error;
  }
}

function pullAll(state) {
  for (const pull of state.streams ?? []) pull();
}

// Waits on the newest record of a peer, complete or short, while every open stream keeps pulling.
function seen(state, peer, predicate, label, ms = 15_000) {
  return wait(state, () => {
    pullAll(state);
    const row = newest(peer);
    return row && predicate(row) ? row : null;
  }, label, ms);
}

// The newest audit row, once the game has surely read the facts after the newest record. Without this a row that is
// still missing could be taken for a fact that did not happen.
async function freshAudit(state, peer) {
  const from = newest(peer);
  const read = await seen(state, peer, row => row.nowMilliseconds >= from.nowMilliseconds + AuditReadMs,
    peer.role + ' audit read');
  await seen(state, peer, row => row.frame > read.frame, peer.role + ' audit written');
  return wait(state, () => settledRead(() => audit(peer)), peer.role + ' audit row');
}

function campaignContent(root) {
  const read = name => JSON.parse(fs.readFileSync(path.join(root, 'src/godot-game/game/content/config', name),
    'utf8'));
  return {...camp.helpers.content(root), zombies: read('zombies.json'), loot: read('zombie-loot.json'),
    progression: read('zombie-progression.json'), portals: read('portals-assaults.json')};
}

// ---------------------------------------------------------------------------------------------------------------
// Bounded waits in host time.

const causesOf = outcome => [outcome.MainDestroyed && 'MainDestroyed', outcome.NoSurvivors && 'NoSurvivors']
  .filter(Boolean).join('+');

// A lost run stands still, so a step would only run into its time limit. Say what happened instead.
function requireRunning(host) {
  const row = settledRead(() => audit(host));
  if (row && row.Outcome.DefeatAt !== null) {
    throw new Error('CAMPAIGN_RUN_ENDED ' + causesOf(row.Outcome) + ' at ' + row.Outcome.DefeatAt);
  }
}

async function running(host, action) {
  requireRunning(host);
  try {
    return await action();
  } catch (error) {
    requireRunning(host);
    throw error;
  }
}

// One step of host time, and host time up to a target, in a run that must not end.
const pass = (state, host, size, reason) => running(host, () => step(state, host, size, reason));
const passTo = (state, host, target, edges = [], options = {}) => running(host, () => advance(state, host, target, edges,
  options));

const auditSummary = row => JSON.stringify({Elapsed: row.Elapsed, NextTrigger: row.NextTrigger,
  Waves: row.Waves.map(({Id, StartedAt, Released}) => [Id, StartedAt, Released].join(' ')),
  Living: row.Zombies.length});

// Steps host time until the predicate holds on an audit row, starting with the newest one, and returns that row. Every
// row that arrives is judged once.
async function waitAudit(state, host, predicate, label, options = {}) {
  const {near = NearStepMs, limitMs = 120_000, reason = label} = options;
  let row = await freshAudit(state, host);
  let judged = auditRows(host).length - 1;
  const started = reading(host).now;
  for (;;) {
    const rows = auditRows(host);
    for (; judged < rows.length; judged++) if (predicate(rows[judged])) return rows[judged];
    const passed = reading(host).now - started;
    if (passed > limitMs) {
      throw new Error('CAMPAIGN_WAIT ' + label + ' after ' + passed + ' ms of host time ' + auditSummary(row));
    }
    await pass(state, host, near, reason);
    row = await freshAudit(state, host);
  }
}

// Fails a row that is outside its calculated times instead of letting it go on.
function requireTime(at, from, to, what) {
  if (!Number.isFinite(at) || at < from || at > to) throw new Error('CAMPAIGN_TIME ' + what + ' at ' + at);
  return at;
}

// The ends of daylight and night, each day's warning included, up to a host time.
function clockEdges(content, until) {
  const edges = [];
  const day = content.time.daylightSeconds * 1000;
  const night = content.time.nightSeconds * 1000;
  for (let start = 0; start <= until; start += day + night) edges.push(start + day - 30_000, start + day, start + day + night);
  return edges;
}

// Near steps are needed around these times: the given edges, the ready, start and end time of each open wave, the end of
// each portal's cooldown and the next time the camp shares out its warriors.
function campaignEdges(row, edges = []) {
  const CooldownMs = 30_000;
  const RebalanceMs = 20_000;
  const waves = row.Waves.flatMap(wave => [wave.ReadyAt, ...(wave.StartedAt === null ? []
    : [wave.StartedAt, wave.StartedAt + wave.Inputs.WindowMs])]);
  const cooldowns = row.Portals.filter(portal => portal.LastDefenseAt !== null)
    .map(portal => portal.LastDefenseAt + CooldownMs);
  const mark = (Math.floor(row.Elapsed / RebalanceMs) + 1) * RebalanceMs;
  return [...new Set([...edges, ...waves, ...cooldowns, mark])].sort((a, b) => a - b);
}

// ---------------------------------------------------------------------------------------------------------------
// Entering and leaving a run.

async function enterCampaign(state, role, mode) {
  const known = state.peers.find(peer => peer.role === role);
  const before = known ? settledRead(() => auditLines(known))?.length ?? 0 : 0;
  const {peer, first} = await enter(state, role, mode);
  peer.auditFrom = before;
  const row = await wait(state, () => settledRead(() => audit(peer)), role + ' first audit row');
  return {peer, first, audit: row};
}

// What a player sees now. The menu comes first: a run that is left may keep nothing of it.
function surfaceOf(row) {
  const {Outcome, Map: map} = row?.campaign ?? {};
  if (Outcome?.Screen) return 'screen';
  if (!row || (!row.ready && !row.survivors)) return 'menu';
  if (map?.Open) return 'map';
  if (row.runMenu?.Open) return 'run menu';
  if (row.inventoryOpen || row.campWindow?.Open || row.campWindow?.Site) return 'panel';
  return Outcome?.Card ? 'card' : 'play';
}

// How a driver without a window presses the three ways out. A window driver passes its own object with these members:
// `row(peer)` gives the newest record, `mainMenu` presses the button of the defeat screen, `escape` presses Escape once,
// and `leave` closes the panels and leaves through the in-run menu.
const headlessIo = {
  row: newest,
  mainMenu: (peer, state) => network.activate(peer, state, Date.now() + 5000, 'DefeatScreen/MainMenu'),
  escape: async (peer, state) => {
    for (const pressed of [true, false]) await hold(state, peer, key.escape, pressed);
  },
  leave: (peer, state) => endRun(state, peer, 8000),
};

const ResetRounds = 8;
const ResetWaitMs = 2000;

async function leaveOne(state, peer, io) {
  let failure = null;
  for (let round = 0; round < ResetRounds; round++) {
    const before = surfaceOf(io.row(peer));
    if (before === 'menu') return;
    try {
      if (before === 'screen') await io.mainMenu(peer, state);
      else if (before === 'map') await io.escape(peer, state);
      else await io.leave(peer, state);
    } catch (error) {
      if (peer.error || peer.exit) throw error;
      failure = error;
    }
    try {
      await network.waitFor([peer], Date.now() + (io.waitMs ?? ResetWaitMs),
        () => surfaceOf(io.row(peer)) !== before, 'another surface');
    } catch (error) {
      if (!/^SUBJECT_TIMEOUT /.test(error.message)) throw error;
    }
  }
  const last = surfaceOf(io.row(peer));
  if (last === 'menu') return;
  throw new Error('CAMPAIGN_RESET ' + peer.role + ' stayed in ' + last + (failure ? ': ' + failure.message : ''));
}

// The only way out of a run in all campaign drivers. Guests leave first, so a host never waits for them.
async function resetRun(state, peers = state.peers, io = headlessIo) {
  for (const pull of [...state.streams ?? []]) pull.stop();
  state.interleaved = [];
  state.steps = [];
  const live = peers.filter(peer => !peer.quitRequested && !peer.exit);
  const owns = peer => peer.role === 'host' || peer.role === 'solo';
  for (const peer of [...live.filter(entry => !owns(entry)).reverse(), ...live.filter(owns)]) {
    await leaveOne(state, peer, io);
  }
}

// The group runner resets only between two rows, so the last row may end on the map or on the defeat screen, which the
// shared close does not know. The game is closed also after a failed reset, and the first error is reported.
async function closeCampaign(state, io = headlessIo, close = native.helpers.close) {
  const errors = [];
  for (const action of [() => resetRun(state, state.peers, io), () => close(state)]) {
    try { await action(); }
    catch (error) { errors.push(error); }
  }
  if (errors.length) throw errors[0];
}

// ---------------------------------------------------------------------------------------------------------------
// Actions.

const WalkSpeed = 3;

// The only walk of the campaign drivers. The pointer goes to the side of the travel first, because a survivor who looks
// back walks slower. While the way is long, host time goes on in near steps; the last part runs in real time, so the
// survivor stops where it should. `done` can end the walk early.
async function walk(state, peer, x, label, done = null, options = {}) {
  const {near = NearStepMs} = options;
  const from = reading(peer);
  const survivor = from.brief.Survivor;
  if (!survivor) throw new Error('CAMPAIGN_WALK ' + label + ' has no survivor');
  const direction = Math.sign(x - survivor.X);
  const place = () => {
    const now = reading(peer).brief.Survivor;
    if (now?.Id !== survivor.Id) throw new Error('CAMPAIGN_WALK ' + label + ' lost ' + survivor.Id);
    return now.X;
  };
  const arrived = () => (done?.(reading(peer)) ?? false) || direction * (place() - x) >= 0;
  if (direction === 0 || arrived()) return reading(peer);
  const limitMs = Math.abs(x - survivor.X) / WalkSpeed * 2 + 10_000;
  await inject(state, peer, {action: 'point-world', x: direction < 0 ? 0 : 1279, y: 360});
  const code = direction < 0 ? key.left : key.right;
  await hold(state, peer, code, true);
  try {
    while (!arrived()) {
      if (reading(peer).now - from.now > limitMs) throw new Error('CAMPAIGN_WALK ' + label + ' stopped at ' + place());
      const size = Math.min(near, Math.floor((Math.abs(x - place()) - SubunitsPerUnit) / WalkSpeed));
      if (size >= 100) await step(state, peer, size, 'walk');
      else {
        const {frame} = newest(peer);
        await seen(state, peer, row => row.frame > frame, label);
      }
    }
  } finally {
    await hold(state, peer, code, false);
  }
  await seen(state, peer, row => row.direction === 0, label + ' stopped');
  return reading(peer);
}

// One hit of the fixture on a portal, with the answer of the game. `at` is the host time of the record that shows the
// answer and `audit` the audit after it.
async function portalHit(state, host, target, damage, expected = 'Accepted') {
  const before = newest(host);
  await inject(state, host, {action: attackKind, Target: target, Damage: damage});
  const result = await receipt(state, host, attackKind, before, 'hit on ' + target);
  assert.equal(result.runAction.status, expected, 'hit of ' + damage + ' on ' + target);
  return {status: result.runAction.status, at: reading.of(result).now, before, audit: await freshAudit(state, host)};
}

const meleeRole = 'melee-warrior';
const archerRole = 'warrior-archer';
const bow = 'IT-07';
const arrows = 'IT-02';

// Whether a survivor of a complete record carries what its warrior role needs.
function armed(view, id, content) {
  const role = view.world.People.find(person => person.Id === id)?.Role;
  const held = (view.world.Actors.find(actor => actor.Id === id)?.Equipment ?? []).map(item => item.DefinitionId);
  const blades = content.combat.attacks.map(attack => attack.itemRef).filter(item => item && item !== bow);
  return role === archerRole ? held.includes(bow) && held.includes(arrows)
    : role === meleeRole && held.some(item => blades.includes(item));
}

// Buys recruits and warrior jobs at the main fire until the camp has `count` living warriors and each has its weapon.
async function moreDefenders(state, peer, count) {
  const content = campaignContent(state.root);
  const LimitMs = 180_000;
  const started = reading(peer).now;
  const atMain = view => view.row.campWindow?.AtMainBuilding === true && header(view.row)?.AtMainBuilding === true;
  const place = reading(peer).brief.Survivor?.X ?? 0;
  if (!atMain(reading(peer))) await walk(state, peer, place > 0 ? -500 : 500, 'main building', atMain);
  await toMain(state, peer);
  const price = recruitPrice(content) + Math.max(rolePrice(content, meleeRole), rolePrice(content, archerRole));
  const warriors = async () => (await freshAudit(state, peer)).Warriors.map(row => row.SurvivorId);
  const missing = count - (await warriors()).length;
  const carried = money(reading(peer).row);
  if (missing > 0 && carried < missing * price) await withdraw(state, peer, Math.ceil((missing * price - carried) / 500));
  for (let index = 0; index < missing; index++) {
    const waiting = unassigned(reading(peer).row).find(person => person.AtMainBuilding && person.Activity === 'Idle');
    const id = waiting?.Id ?? await recruitOne(state, peer, content);
    const role = index % 2 === 0 ? meleeRole : archerRole;
    await campAction(state, peer, 'camp-role', {Survivor: id, Role: role, Price: rolePrice(content, role)}, 'Accepted');
  }
  for (;;) {
    const names = await warriors();
    const view = reading(peer);
    const ready = names.filter(id => armed(view, id, content));
    if (names.length >= count && ready.length === names.length) return {warriors: names, at: view.now};
    if (view.now - started > LimitMs) throw new Error('CAMPAIGN_DEFENDERS ' + ready.length + ' of ' + count);
    await pass(state, peer, NearStepMs, 'defenders get their weapons');
  }
}

async function recruitOne(state, peer, content) {
  const known = new Set(reading(peer).world.People.map(person => person.Id));
  const result = await campAction(state, peer, 'camp-recruit', {Price: recruitPrice(content)}, 'Accepted');
  const added = row => reading.of(row).world.People.find(person => !known.has(person.Id));
  return added(await sample(state, peer, row => row.frame >= result.frame && added(row), 'the recruit appears')).Id;
}

// ---------------------------------------------------------------------------------------------------------------
// Cases.

// The evidence of a row: its observations, the logs of the process and the audit file.
const campaignEvidence = (state, id, peer, observations) => [...native.helpers.evidence(state, id, [peer],
  {...observations, steps: state.steps}), path.join(peer.directory, auditFile)];

async function defenders(state) {
  const {peer, first} = await enterCampaign(state, 'solo', 'camp');
  const hit = await portalHit(state, peer, 'right.portal.1', 10);
  const wave = await waitAudit(state, peer, row => row.Waves.some(entry => entry.Id === 'wave.defense.right.portal.1.1'),
    'the defense wave', {limitMs: 5000});
  return campaignEvidence(state, 'campaign.headless.defenders', peer, {first: first.frame, hit, wave});
}

// ---------------------------------------------------------------------------------------------------------------
// Group lifecycle.

const cases = tracked({
  'campaign.headless.defenders': defenders,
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
  caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs,
  helpers: {reading, quietRow, quietSpan, auditRows, audit, freshAudit, seen, campaignContent, requireRunning, pass, passTo,
    waitAudit, requireTime, clockEdges, campaignEdges, enterCampaign, surfaceOf, headlessIo, resetRun, closeCampaign,
    walk, portalHit, armed, moreDefenders, campaignEvidence},
};
