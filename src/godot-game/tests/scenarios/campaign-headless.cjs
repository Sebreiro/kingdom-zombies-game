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
const {copy} = require('./survivors-rendered.cjs');
const {rules, pieces} = require('./campaign-prohibitions.cjs');
const {contains, textsOf, newsSince, placesOf: placesInRecord, HalfStep} = require('./campaign-records.cjs');

const {key, wait, inject, receipt, endRun, recordsAfter, framesAfter} = native.helpers;
const {NearStepMs, FarStepMs} = camp;
const {nextStep, step, advance, sample, enter, campAction, withdraw, hold, toMain, header, money, rolePrice,
  recruitPrice, unassigned, tracked} = camp.helpers;
const {arrows, cueName, nullable, maybeEmpty, lacks, judge, first, SeenWithinMs, lateSpawn, spanShape, HiddenFrames,
  arrowsIn, itemShape, Rounding} = pieces;

const sessionAllowanceMs = 60_000;
const resetAllowanceMs = 20_000;
// 1.4 times the slowest measured pass, rounded up to 10 s, at least 60 s. The scenario page holds the measured seconds.
const caseAllowanceMs = {
  'campaign.headless.nights': 200_000,
  'campaign.headless.sources': 130_000,
  'campaign.headless.defenders': 70_000,
  'campaign.headless.retaliation': 60_000,
  'campaign.headless.archetypes': 320_000,
  'campaign.headless.belongings': 270_000,
  'campaign.headless.retreat': 420_000,
  'campaign.headless.barriers': 130_000,
  'campaign.headless.assault': 150_000,
  'campaign.headless.returns': 80_000,
  'campaign.headless.defeat': 80_000,
  'campaign.headless.victory': 60_000,
  'campaign.headless.exploration': 60_000,
};

const SubunitsPerUnit = 1000;
const auditFile = 'campaign-audit.ndjson';
// The game reads the hidden facts at most once per this time of its process (CampaignAuditFile).
const AuditReadMs = 100;
const attackKind = 'fixture-portal-attack';
const bow = 'IT-07';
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

// What a player hears and reads in one record, for the judges of silence.
function quietRow(row) {
  const {spectator, campWindow, campaign, campClock} = row;
  const texts = list => list.filter(text => typeof text === 'string' && text.length > 0);
  return {Elapsed: row.survivors.Brief.Elapsed, cues: row.campCues ?? [], music: row.sounds?.Piece ?? '',
    notices: texts([row.error, spectator?.TransferNotice, spectator?.FollowNotice, campWindow?.Feedback,
      campaign?.Rally?.Message]),
    hud: texts([campClock?.Text, campClock?.Warning ? 'warning' : null])};
}

// Whether danger music would be right in a record: a zombie or a stand-in is within the distance at which it can start
// (MusicDanger), or it is at the camp. A short record names no places, so there every zombie counts.
const DangerSubunits = 16_000;
const CampMargin = 4000;
function threatened(row) {
  const {brief, world} = reading.of(row);
  if (!world) return brief.Zombies > 0;
  const place = brief.Survivor?.X ?? (row.spectator?.Camera ?? 0) * SubunitsPerUnit;
  return [...world.Hostiles.flatMap(chunk => chunk.X.map(x => x * 10)), ...world.Actors.filter(actor => actor.Hostile)
    .map(actor => actor.X)].some(x => Math.abs(x - place) <= DangerSubunits
    || x >= world.CampLeft - CampMargin && x <= world.CampRight + CampMargin);
}

// The complete records of a peer after `before`, reduced as they come. It is an open stream of the state, so the
// shared waits keep pulling it; `stop` ends it.
function stream(state, peer, before, reduce = row => row) {
  const read = recordsAfter(peer, before);
  const rows = [];
  const pull = () => {
    for (const row of read()) {
      if (!row.survivors || !reading.of(row).world) continue;
      assert.equal(row.pid, peer.pid, 'frame pid');
      assert.equal(row.nonce, state.nonce, 'frame nonce');
      assert.equal(row.provenance, 'read-only-state-observation');
      const value = reduce(row);
      if (value !== undefined) rows.push(value);
    }
    return rows;
  };
  pull.rows = rows;
  (state.streams ??= new Set()).add(pull);
  pull.stop = () => state.streams.delete(pull);
  return pull;
}

// Every record of a run after `before`, also the short ones. The returned reader fails on a gap. It is an open stream
// of the state, so the shared waits keep pulling it; `stop` ends it.
function quietSpan(state, peer, before, reduce = quietRow) {
  const frames = framesAfter(peer, before);
  const pull = () => frames().filter(row => row.survivors?.Brief).map(row => reduce(row));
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

// Also reads the peers that nobody waits for. Otherwise the next look at one of them reads minutes at once.
function pullAll(state) {
  for (const pull of state.streams ?? []) pull();
  for (const peer of state.peers ?? []) if (peer.directory) newest(peer);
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
    progression: read('zombie-progression.json'), portals: read('portals-assaults.json'),
    items: read('items.json')};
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
const passTo = (state, host, target, edges = [], options = {}) => running(host,
  () => advance(state, host, target, edges, options));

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

// Host time up to a target in near steps, with the audit read after each one, so no row of it is missing. A step needs
// less real time than the game waits between two reads, so plain steps skip most of what happens in between.
async function watchTo(state, host, target, options = {}) {
  const {near = NearStepMs} = options;
  for (;;) {
    const left = target - reading(host).now;
    if (left <= 0) return freshAudit(state, host);
    await pass(state, host, Math.min(near, left), 'watched');
    await freshAudit(state, host);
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
  for (let start = 0; start <= until; start += day + night) {
    edges.push(start + day - 30_000, start + day, start + day + night);
  }
  return edges;
}

// Near steps are needed around these times: the given edges, the ready, start and end time of each open wave, the end
// of each portal's cooldown and the next time the camp shares out its warriors.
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
// Judges. Each one takes plain data and returns null or the first violation as text. The eight rules about what must
// never happen are in campaign-prohibitions.cjs.

// At most six zombies strike one structure and three strike one survivor at the same time (specification section 8).
// `Targets` names everything that a strike could reach, the chosen target of the zombie first. So a record breaks the
// limit when its strikes cannot be shared out within it.
const contactLimit = target => target.startsWith('survivor-') ? 3 : 6;

// The strikes of a record shared out over their targets within the limits, or the strike that finds no place.
function shareOut(strikes) {
  const taken = new Map();
  const place = (strike, tried) => strike.Targets.some(target => {
    if (tried.has(target)) return false;
    tried.add(target);
    if (!taken.has(target)) taken.set(target, []);
    const list = taken.get(target);
    if (list.length < contactLimit(target)) return list.push(strike) > 0;
    const moved = list.findIndex(other => place(other, tried));
    if (moved < 0) return false;
    list[moved] = strike;
    return true;
  });
  const left = strikes.find(strike => !place(strike, new Set()));
  return {left: left ?? null, counts: Object.fromEntries([...taken].map(([target, list]) => [target, list.length]))};
}

// The highest number of attackers that one structure and one survivor had at once.
const kindOf = target => contactLimit(target) === 3 ? 'survivor' : 'structure';
function mostAttackers(rows) {
  const most = {structure: 0, survivor: 0};
  for (const {strikes} of rows) {
    for (const [target, attackers] of Object.entries(shareOut(strikes).counts)) {
      most[kindOf(target)] = Math.max(most[kindOf(target)], attackers);
    }
  }
  return most;
}

// The longest time that a zombie had to wait at a survivor: it stood in reach of him and did not strike, while as many
// others struck him as may. Without the limit it would strike in the next step of the game, so ten steps of the row are
// more than it can need. Between two rows of one wait there may be a few steps without a record of a strike.
const WaitGapMs = 250;
const HeldMs = 1000;
function longestWait(rows) {
  let waits = new Map();
  let longest = {Waited: 0};
  let last = -Infinity;
  for (const {Elapsed, Until, strikes, around} of rows) {
    const {counts} = shareOut(strikes);
    const now = new Map();
    for (const [target, ids] of Object.entries(around)) {
      if (kindOf(target) !== 'survivor' || counts[target] !== contactLimit(target)) continue;
      for (const Id of ids.filter(id => !strikes.some(strike => strike.Id === id))) {
        const From = Elapsed - last <= WaitGapMs && waits.get(Id + ' ' + target) || Elapsed;
        now.set(Id + ' ' + target, From);
        if (Until - From > longest.Waited) longest = {Id, Target: target, From, Waited: Until - From};
      }
    }
    [waits, last] = [now, Until];
  }
  return longest;
}
const limitHolds = rows => longestWait(rows).Waited >= HeldMs;
// A row tells what holds from `Elapsed` to `Until`. `around` names the zombies that could strike each target, whether
// they do or not. A limit is seen at work only when a zombie waits at a survivor, longer than it can need for anything
// else. `needs` names what the row must have seen: 'survivor' for that, or 'structure' for two attackers at one
// structure.
const contactLimits = judge({needs: 'text', rows: [{Elapsed: 'number', Until: 'number',
  strikes: [{Id: 'text', Targets: ['text']}], around: {}}]}, ({needs, rows}) => {
  const broken = first(rows, ({Elapsed, strikes}) => {
    if (new Set(strikes.map(strike => strike.Id)).size < strikes.length) return 'a zombie strikes twice at ' + Elapsed;
    const {left} = shareOut(strikes);
    return left && strikes.length + ' strikes at ' + Elapsed + ', and ' + left.Id + ' is one too many at '
      + left.Targets.join(' or ');
  });
  if (broken) return broken;
  const lone = first(rows, ({Elapsed, strikes, around}) => {
    const target = strikes.flatMap(({Targets}) => Targets).find(id => !around[id]?.length);
    return target ? 'nobody counted the zombies around ' + target + ' at ' + Elapsed : null;
  });
  if (lone) return lone;
  if (needs === 'structure') return mostAttackers(rows).structure >= 2 ? null : 'no structure had two attackers at once';
  if (needs !== 'survivor') return 'nobody knows the need ' + needs;
  const {Waited} = longestWait(rows);
  return Waited >= HeldMs ? null : 'no zombie had to wait ' + HeldMs + ' ms at a survivor, only ' + Waited;
});

// An impact stays in many records. One end of a shot is its shot, its time and its victim, so a shot that hits two in
// one moment has two ends.
const endKey = ({Id, At, Kind, TargetId}) => [Id, At, Kind, TargetId].join(' ');
// A spit ends at most once, at a survivor, a defense or terrain. It can also end in the air, so a missing impact is no
// fault.
const spitEnds = ['Survivor', 'Defense', 'Terrain'];
const oneHitPerSpit = judge({spits: ['text'], impacts: [{Id: 'text', At: 'number', Type: 'text', Kind: 'text',
  TargetId: 'text'}]}, ({spits, impacts}) => {
  const ends = new Map();
  for (const impact of impacts.filter(entry => entry.Type === 'Spit')) ends.set(endKey(impact), impact);
  const seen = new Set();
  const wrong = first([...ends.values()], ({Id, Kind, TargetId}) => {
    if (seen.has(Id)) return 'spit ' + Id + ' ended twice';
    seen.add(Id);
    if (!spits.includes(Id)) return 'spit ' + Id + ' ended and never flew';
    return spitEnds.includes(Kind) && !TargetId.startsWith('zombie-') ? null
      : 'spit ' + Id + ' ended at ' + Kind + ' ' + TargetId;
  });
  return wrong ?? ([...ends.values()].some(({Kind}) => Kind !== 'Terrain') ? null
    : 'no spit hit a survivor or a defense');
});

// The counts of the drawn effects agree with the public rows in every record, and every kind was drawn. A splash is
// drawn for 240 ms, a burst for 600 ms and a stain for 20,000 ms, and at most four of each.
const effectLife = {Splashes: 240, Bursts: 600, Stains: 20_000};
const effectCounts = judge({rows: [{Elapsed: 'number', Effect: {Spits: 'number', Splashes: 'number', Bursts: 'number',
  Stains: 'number'}, Spits: 'number'}], splashes: ['number'], bursts: ['number']}, ({rows, splashes, bursts}) => {
  const starts = {Splashes: splashes, Bursts: bursts, Stains: bursts};
  const wrong = first(rows, ({Elapsed, Effect, Spits}) => {
    if (Effect.Spits !== Spits) return Effect.Spits + ' spits are drawn at ' + Elapsed + ', ' + Spits + ' fly';
    return first(Object.entries(effectLife), ([kind, life]) => {
      const expected = Math.min(4, starts[kind].filter(at => at <= Elapsed && Elapsed < at + life).length);
      return Effect[kind] === expected ? null : Effect[kind] + ' ' + kind + ' at ' + Elapsed + ', not ' + expected;
    });
  });
  const idle = ['Spits', ...Object.keys(effectLife)].find(kind => !rows.some(row => row.Effect[kind] > 0));
  return wrong ?? (idle ? 'no ' + idle + ' were ever drawn'
    : rows.at(-1).Elapsed >= Math.min(...bursts) + effectLife.Stains ? null : 'no stain was seen to its end');
});

// While a living zombie attacks a side of the camp on explored ground, no warrior of this side is on its way to loot
// (specification section 7.3). Only a warrior with cargo still walks, to the stash. The audit rows around a record tell
// what its step knew: a zombie that attacks a side in the last row before it and in the first row at or after it did so
// all the time. `trips` names in each complete record everybody who walks to a corpse or a pile.
const attackersOf = row => row.Zombies.filter(({Mode, X}) => Mode === 'Attack'
  && row.Explored.some(({From, To}) => X >= From && X <= To));
const onSide = (x, side) => side === 'Left' ? x <= 0 : x >= 0;
function heldSides(before, after) {
  const still = new Map(attackersOf(after).map(zombie => [zombie.Id, zombie.X]));
  return ['Left', 'Right'].filter(side => attackersOf(before).some(({Id, X}) => still.has(Id) && onSide(X, side)
    && onSide(still.get(Id), side)));
}
const warriorsHold = judge({rows: [{Elapsed: 'number', Zombies: maybeEmpty({Id: 'text', Mode: 'text', X: 'number'}),
  Explored: [{From: 'number', To: 'number'}], Warriors: [{SurvivorId: 'text', Side: 'text'}]}],
trips: [{at: 'number', Ids: maybeEmpty('text')}]}, ({rows, trips}) => {
  let after = 0;
  let watched = 0;
  const wrong = first(trips, ({at, Ids}) => {
    while (after < rows.length && rows[after].Elapsed < at) after++;
    if (after === 0 || after === rows.length) return null;
    const [last, next] = [rows[after - 1], rows[after]];
    const held = heldSides(last, next);
    const guards = next.Warriors.filter(({SurvivorId, Side}) => held.includes(Side)
      && last.Warriors.some(row => row.SurvivorId === SurvivorId && row.Side === Side));
    watched += guards.length > 0;
    const gone = guards.find(({SurvivorId}) => Ids.includes(SurvivorId));
    return gone && gone.SurvivorId + ' walks to loot at ' + at + ' while its side ' + gone.Side + ' is attacked';
  });
  if (wrong) return wrong;
  if (!watched) return 'no side with a warrior was attacked';
  return trips.some(({Ids}) => Ids.length) ? null : 'nobody ever walked to loot';
});

const kilogramsOf = (items, table) => items.reduce((total, item) => total + item.Quantity
  * table.definitions.find(entry => entry.id === item.Definition).weightKilograms, 0);

// The speed of a load above the soft limit falls in a line to the severe limit.
function loadFactor(kilograms, load) {
  const over = (kilograms - load.softKilograms) / (load.severeKilograms - load.softKilograms);
  return 1 - (1 - load.minimumSpeedMultiplier) * Math.max(0, Math.min(1, over));
}

// The walk of a zombie on open ground, in units per second, from the audit rows. `content` holds the item and survivor
// tables. A zombie above the soft load is slower by rule and gives null, unless `heavy` asks for it. Closer than 110 u
// an archer stops for a shot at the tower of the second place.
const OpenGround = 110_000;
const LeastWalkMs = 10_000;
function speedOf(rows, id, content, heavy = false) {
  const places = rows.map(row => ({Elapsed: row.Elapsed, zombie: row.Zombies.find(entry => entry.Id === id)}))
    .filter(({zombie}) => zombie && Math.abs(zombie.X) > OpenGround).slice(1);
  if (!places.length) return null;
  const Kilograms = kilogramsOf(places[0].zombie.Items, content.items);
  if (!heavy && Kilograms > content.survivors.load.softKilograms) return null;
  const Ms = places.at(-1).Elapsed - places[0].Elapsed;
  if (Ms < LeastWalkMs) return null;
  return {Kilograms, Ms, Speed: Math.abs(places.at(-1).zombie.X - places[0].zombie.X) / Ms};
}

// Each archetype was there with the maximum health and the walking speed of its table row, within 2 percent.
const variantTraits = judge({table: [{archetypeId: 'text', health: 'number', walkSpeedUnitsPerSecond: 'number'}],
  seen: [{Archetype: 'text', Id: 'text', WaveId: 'text', Maximum: 'number', Kilograms: 'number', Factor: 'number',
    Speed: 'number'}]}, ({table, seen}) => first(table, ({archetypeId, health, walkSpeedUnitsPerSecond}) => {
  const zombie = seen.find(entry => entry.Archetype === archetypeId);
  if (!zombie) return archetypeId + ' was never measured';
  if (zombie.Maximum !== health) return zombie.Id + ', ' + archetypeId + ', has maximum health ' + zombie.Maximum;
  const speed = walkSpeedUnitsPerSecond * zombie.Factor;
  return Math.abs(zombie.Speed - speed) <= speed * 0.02 ? null
    : zombie.Id + ', ' + archetypeId + ', walks at ' + zombie.Speed + ', not at ' + speed;
}));

// The arrows of a living archer: one less for each shot, whatever it aimed at, and never one more. Each row holds the
// arrows at its time. A strike begins with the shot, so a shot at the time of a row is already paid in it.
const arrowsFall = judge({Id: 'text', start: 'number', shots: [{At: 'number', Target: 'text'}],
  rows: [{Elapsed: 'number', Arrows: 'number'}]}, ({Id, start, shots, rows}) => {
  if (rows.at(-1).Elapsed < shots[0].At) return Id + ' was not seen after its first shot';
  return first(rows, (row, index) => {
    if (index && row.Arrows > rows[index - 1].Arrows) return Id + ' got arrows at ' + row.Elapsed;
    const fired = shots.filter(shot => shot.At <= row.Elapsed);
    return start - row.Arrows === fired.length ? null : Id + ' used ' + (start - row.Arrows) + ' arrows for '
      + fired.length + ' shots until ' + row.Elapsed + ', the last one at ' + (fired.at(-1)?.Target ?? 'nothing');
  });
});

// What every zombie carries from its first moment on: money and trousers, and the promise of its type.
const spawnLoot = judge({zombie: {Id: 'text', Archetype: 'text', Items: [itemShape()]}, loot: {
  generation: {moneyItemRef: 'text', clothingItemRef: 'text', minimumMoney: 'number'},
  guarantees: {archer: {weaponItemRef: 'text', arrowsItemRef: 'text', arrows: ['number']},
    armored: {armorItemRefs: ['text']}}}}, ({zombie, loot: {generation, guarantees: {archer, armored}}}) => {
  const usable = ids => zombie.Items.some(item => ids.includes(item.Definition) && item.Durability !== 0);
  const total = id => zombie.Items.filter(item => item.Definition === id).reduce((sum, item) => sum + item.Quantity, 0);
  const lacking = what => zombie.Id + ', ' + zombie.Archetype + ', has no ' + what;
  if (total(generation.moneyItemRef) < generation.minimumMoney) return lacking('money');
  if (!usable([generation.clothingItemRef])) return lacking('trousers');
  if (zombie.Archetype === 'armored' && !usable(armored.armorItemRefs)) return lacking('usable body armor');
  if (zombie.Archetype !== 'archer') return null;
  if (!usable([archer.weaponItemRef])) return lacking('usable bow');
  const [least, most] = archer.arrows;
  // An archer may find some more arrows by chance, so only the smaller number is a promise about the total.
  return total(archer.arrowsItemRef) >= least && most >= least ? null
    : lacking(least + ' arrows but ' + total(archer.arrowsItemRef));
});

// No zombie takes anything from the stash: its items never have an ID of the stash and never become more, and what is
// new in the stash was on a zombie or a person before. What left the stash is with a person of the camp. Only
// food and arrows can be used up: a person adds the last of a stack to a stack of their own, or eats the last piece
// between two audit rows, and then its ID ends. So `ever`, the items that any zombie had in any row, holds none of
// the stash either.
const stashKept = judge({before: ['number'], supplies: ['number'], after: ['number'], people: ['number'],
  ever: ['number'], zombies: [{Id: 'text', first: [itemShape()], last: maybeEmpty(itemShape())}]},
({before, supplies, after, people, ever, zombies}) => {
  const worn = new Set(zombies.flatMap(zombie => zombie.first.map(item => item.Id)));
  const held = new Set(people);
  return first(zombies, zombie => first(zombie.last, item => {
    const old = zombie.first.find(entry => entry.Id === item.Id);
    if (before.includes(item.Id)) return zombie.Id + ' holds item ' + item.Id + ' of the stash';
    return old && item.Quantity <= old.Quantity ? null : zombie.Id + ' got item ' + item.Id;
  })) ?? first([...worn], id => before.includes(id) ? 'item ' + id + ' of the stash came with a zombie' : null)
    ?? first(ever, id => before.includes(id) ? 'a zombie held item ' + id + ' of the stash' : null)
    ?? first(after, id => before.includes(id) || worn.has(id) || held.has(id) ? null
      : 'item ' + id + ' came into the stash from nowhere')
    ?? first(before, id => after.includes(id) || held.has(id) || supplies.includes(id) ? null
      : 'item ' + id + ' left the stash to nobody');
});

// One wave: as many spawns as it promised, each at its place in the window, and no other wave of that source meanwhile.
const releaseSpan = judge({wave: {Id: 'text', SourceId: 'text', StartedAt: 'number',
  Inputs: {Count: 'number', WindowMs: 'number'}},
spawns: [{Id: 'text', WaveId: 'text', SourceId: 'text', At: 'number'}]},
({wave, spawns}) => {
  const {Count, WindowMs} = wave.Inputs;
  const own = spawns.filter(spawn => spawn.WaveId === wave.Id).sort((a, b) => a.At - b.At);
  if (own.length !== Count) return wave.Id + ' released ' + own.length + ' of ' + Count;
  if (new Set(own.map(spawn => spawn.Id)).size !== Count) return wave.Id + ' released one zombie twice';
  const wrong = own.find(spawn => spawn.SourceId !== wave.SourceId || spawn.At > wave.StartedAt + WindowMs);
  if (wrong) return wrong.Id + ' came from ' + wrong.SourceId + ' at ' + wrong.At;
  const late = first(own, (spawn, index) => lateSpawn(spawn.At - wave.StartedAt, index, WindowMs, Count));
  if (late) return wave.Id + ' ' + late;
  const other = spawns.find(spawn => spawn.SourceId === wave.SourceId && spawn.WaveId !== wave.Id
    && spawn.At > wave.StartedAt + SeenWithinMs && spawn.At < wave.StartedAt + WindowMs);
  return other ? wave.SourceId + ' released ' + other.WaveId + ' during ' + wave.Id : null;
});

const kindOrder = ['Defense', 'Retaliation', 'Regular'];
const describe = wave => wave.Id + ' (ready ' + wave.ReadyAt + ', started ' + wave.StartedAt + ')';

// At each source the ready wave with the lowest kind and then the lowest trigger number starts, at the first moment at
// which the source is free. The sample must hold a case that a plain first-in queue would decide the other way.
const waveOrder = judge([{Id: 'text', Kind: 'text', SourceId: 'text', Trigger: 'number', ReadyAt: 'number',
  StartedAt: 'number', WindowMs: 'number'}], waves => {
  let proven = false;
  for (const source of new Set(waves.map(wave => wave.SourceId))) {
    const line = waves.filter(wave => wave.SourceId === source).sort((a, b) => a.StartedAt - b.StartedAt);
    let free = 0;
    for (const [index, wave] of line.entries()) {
      if (!kindOrder.includes(wave.Kind)) return wave.Id + ' has the unknown kind ' + wave.Kind;
      const open = line.slice(index);
      const at = Math.max(free, Math.min(...open.map(entry => entry.ReadyAt)));
      const next = open.filter(entry => entry.ReadyAt <= at)
        .sort((a, b) => kindOrder.indexOf(a.Kind) - kindOrder.indexOf(b.Kind) || a.Trigger - b.Trigger)[0];
      if (next !== wave) return describe(wave) + ' started before ' + describe(next);
      if (wave.StartedAt !== at) return describe(wave) + ' started not at ' + at;
      proven ||= wave.Kind === 'Defense' && wave.ReadyAt < at
        && open.some(entry => entry.Kind === 'Retaliation' && entry.ReadyAt < wave.ReadyAt);
      free = wave.StartedAt + wave.WindowMs;
    }
  }
  return proven ? null : 'no priority case';
});

// A night: one Regular wave at the nearest living portal of each side, of the size that the stage of the day says, and
// none before the first scheduled night. The audit rows must reach over the nightfall, or nothing was observed.
const nightWaves = judge({day: 'number', firstNight: 'number', nightfall: 'number', from: 'number', to: 'number',
  expected: {Count: 'number', Stage: 'number', WindowMs: 'number'},
  portals: [{Id: 'text', X: 'number', DestroyedAt: nullable('number')}],
  waves: maybeEmpty({Id: 'text', Kind: 'text', SourceId: 'text', TriggeredAt: 'number',
    Inputs: {Count: 'number', Stage: 'number', WindowMs: 'number'}})},
({day, firstNight, nightfall, from, to, expected, portals, waves}) => {
  if (from >= nightfall || to <= nightfall) return 'seen from ' + from + ' to ' + to + ', without night ' + day;
  const living = portals.filter(portal => portal.DestroyedAt === null || portal.DestroyedAt > nightfall);
  const nearest = side => living.filter(portal => Math.sign(portal.X) === side)
    .sort((a, b) => Math.abs(a.X) - Math.abs(b.X))[0]?.Id;
  const sources = day < firstNight ? [] : [nearest(-1), nearest(1)].filter(Boolean);
  const regular = waves.filter(wave => wave.Kind === 'Regular' && wave.TriggeredAt >= from && wave.TriggeredAt <= to);
  const wrong = regular.find(wave => !sources.includes(wave.SourceId));
  if (wrong) return 'night ' + day + ' has ' + wrong.Id;
  return first(sources, source => {
    const own = regular.filter(wave => wave.SourceId === source);
    if (own.length !== 1) return 'night ' + day + ' has ' + own.length + ' waves at ' + source;
    const [wave] = own;
    if (wave.Id !== 'wave.regular.' + day + '.' + source) return wave.Id + ' came in night ' + day;
    if (wave.TriggeredAt !== nightfall) return wave.Id + ' was triggered at ' + wave.TriggeredAt;
    const other = Object.keys(expected).find(name => wave.Inputs[name] !== expected[name]);
    return other ? wave.Id + ' has ' + other + ' ' + wave.Inputs[other] + ', not ' + expected[other] : null;
  });
});

// One Dawn event for each later dawn, none for the opening one, and none again in the 10 s after the last.
const dawnOnce = judge({until: 'number', events: [{Id: 'number', Kind: 'text', Subject: 'text', At: 'number'}],
  days: [{Day: 'number', At: 'number'}]}, ({until, events, days}) => {
  const dawns = events.filter(event => event.Kind === 'Dawn');
  if (until < Math.max(...days.map(day => day.At)) + 10_000) return 'seen only until ' + until;
  const wrong = dawns.find(event => !days.some(day => event.Subject === 'dawn.' + day.Day && event.At === day.At));
  if (wrong) return wrong.Subject + ' came at ' + wrong.At;
  return first(days, day => {
    const count = dawns.filter(event => event.At === day.At).length;
    return count === 1 ? null : 'day ' + day.Day + ' has ' + count + ' Dawn events';
  });
});

// A dawn fills up every plant. That is seen only when somebody took something from one before. A row holds the stock of
// all plants from its time on.
const plantsRefilled = judge({dawn: 'number', full: [{Id: 'text', Stock: 'number'}], rows: [{Elapsed: 'number',
  Plants: [{Id: 'text', Stock: 'number'}]}]}, ({dawn, full, rows}) => {
  const [evening, morning] = [rows.findLast(row => row.Elapsed < dawn), rows.find(row => row.Elapsed >= dawn)];
  const stockOf = (row, id) => row.Plants.find(plant => plant.Id === id)?.Stock;
  if (!evening) return 'the plants were not seen before the dawn at ' + dawn;
  if (full.every(({Id, Stock}) => stockOf(evening, Id) === Stock)) {
    return 'nobody took anything before the dawn at ' + dawn;
  }
  if (!morning || morning.Elapsed > dawn + SeenWithinMs) return 'no plant changed at the dawn at ' + dawn;
  const other = full.find(({Id, Stock}) => stockOf(morning, Id) !== Stock);
  return other ? other.Id + ' has ' + stockOf(morning, other.Id) + ' after the dawn, not ' + other.Stock : null;
});

const AtTargetSubunits = 2000;
const HarmWithinMs = 20_000;
// The places of an audit row and its time are of one moment, so only rounding is left.
const PlaceSlack = 100;

// The step of a zombie between two points of its trail as text, when it is longer than its walk and the pushes of that
// time explain. A push goes to one side, so it explains no way to the other side. A point without a push stands between
// two that have one: it can lie before, after or in the middle of the pushes between them. Of two points after the last
// audit row only the hits between them count, because the pushes before the first of them moved both.
function strayed(last, point, speed) {
  const later = last.Reach === undefined || point.Reach === undefined ? null : point.Reach - last.Reach;
  const [least, most] = later === null ? [point.Least - last.Most, point.Most - last.Least] : [0 - later, later];
  const [way, time] = [point.X - last.X, point.Elapsed - last.Elapsed];
  return Math.max(least - way, 0, way - most) <= speed * time + PlaceSlack ? null : ' moved from ' + last.X + ' to '
    + point.X + ' in ' + time + ' ms, pushed ' + (least === most ? least : least + ' to ' + most);
}

// The push of a zombie between two audit rows as text, when its hits do not explain it. A hit pushes at most
// `pushMost`, and nothing else pushes.
function overPushed(last, point, pushMost) {
  const [way, hits] = [Math.abs(point.Pushed - last.Pushed), point.Hits - last.Hits];
  return way <= pushMost * hits + Rounding ? null : ' was pushed ' + way + ' by ' + hits + ' hits until ' + point.Elapsed;
}

// How far pushes can carry a zombie beyond both ends of their whole way and back again. Some of the hits push it out,
// and the others push it back over that way too. A single hit has nothing left for a way back.
function pushedBeyond(way, hits, pushMost) {
  return Math.max(0, ...Array.from({length: Math.max(0, hits)}, (_, out) =>
    Math.min(out * pushMost, (hits - out) * pushMost - way)));
}

// The points of a trail with the least and the most that the pushes before them can have moved the zombie. After the
// last audit row only the number of its hits in the public record tells of more pushes, and not their side.
function pushedTrail(trail, pushMost) {
  const told = ({Pushed}) => Pushed !== null;
  return trail.map((point, index) => {
    if (told(point)) return {...point, Least: point.Pushed, Most: point.Pushed};
    const before = trail.slice(0, index).findLast(told);
    const after = trail.slice(index).find(told);
    if (!after) {
      const known = trail.slice(trail.indexOf(before), index + 1).map(({Hits}) => Hits ?? before.Hits);
      const reach = (Math.max(...known) - before.Hits) * pushMost;
      return {...point, Reach: reach, Least: before.Pushed - reach, Most: before.Pushed + reach};
    }
    const [least, most] = [Math.min(before.Pushed, after.Pushed), Math.max(before.Pushed, after.Pushed)];
    const beyond = pushedBeyond(most - least, after.Hits - before.Hits, pushMost);
    return {...point, Least: least - beyond, Most: most + beyond};
  });
}

// The zombies of a wave come out of its portal, walk at their own speed at most, reach the wall or a defender, and then
// one of them harms somebody or dies. A blow can push a zombie faster than it walks (specification 17.15): `Pushed` is
// the sum of all its pushes so far, to the right above zero, and exactly this way is taken off. `Hits` counts its hits,
// and each of them explains a push of `pushMost` at most. A point from the public records has no `Pushed`, and its
// `Hits` is null when the record shows no hit. `Guard` is the place of the nearest defender at that time. `By` names
// the zombies whose blow can have done a harm, and the zombie itself for its death.
const waveWalks = judge({wave: 'text', spawnX: 'number', faceX: 'number', pushMost: 'number', speeds: {}, zombies: [{Id: 'text',
  Archetype: 'text', trail: [{Elapsed: 'number', X: 'number', Pushed: nullable('number'), Hits: nullable('number'),
    Health: 'number', Guard: nullable('number')}]}],
harm: [{Subject: 'text', At: 'number', By: maybeEmpty('text')}]}, ({wave, spawnX, faceX, pushMost, speeds, zombies, harm}) => {
  const moved = first(zombies, ({Id, Archetype, trail}) => {
    const speed = speeds[Archetype];
    if (!Number.isFinite(speed)) return Id + ' has no speed for ' + Archetype;
    if (trail[0].Pushed === null) return Id + ' has no push at its beginning';
    const odd = trail.find(({Pushed, Hits}) => Pushed !== null && Hits === null);
    if (odd) return Id + ' has a push without its hits at ' + odd.Elapsed;
    const told = trail.filter(({Pushed}) => Pushed !== null);
    const thrown = first(told, (point, index) => overPushed(told[index - 1] ?? {Pushed: 0, Hits: 0}, point, pushMost));
    if (thrown) return Id + thrown;
    if (Math.abs(trail[0].X - trail[0].Pushed - spawnX) > speed * SeenWithinMs + PlaceSlack) {
      return Id + ' began at ' + trail[0].X;
    }
    const points = pushedTrail(trail, pushMost);
    const jump = steps => first(steps.slice(1), (point, index) => strayed(steps[index], point, speed));
    const far = jump(points.filter(({Pushed}) => Pushed !== null)) ?? jump(points);
    return far && Id + far;
  });
  if (moved) return moved;
  const there = point => Math.abs(point.X) <= Math.abs(faceX) + AtTargetSubunits
    || point.Guard !== null && Math.abs(point.X - point.Guard) <= AtTargetSubunits;
  const arrivals = zombies.flatMap(zombie => zombie.trail.filter(there).slice(0, 1).map(point => point.Elapsed));
  if (!arrivals.length) return wave + ' never arrived';
  const arrival = Math.min(...arrivals);
  return harm.some(entry => entry.At >= arrival && entry.At <= arrival + HarmWithinMs
    && entry.By.some(id => zombies.some(zombie => zombie.Id === id))) ? null
    : wave + ' arrived at ' + arrival + ' and harmed nobody until ' + (arrival + HarmWithinMs);
});

const quietSample = (Elapsed, more = {}) => ({Elapsed, cues: ['7:Dawn:day'], music: 'music.day',
  notices: ['Work ends'], hud: ['Day 1'], ...more});
const spanSample = (Elapsed, more = {}) => ({...quietSample(Elapsed), threat: false, news: [], ...more});
const silentSamples = (from, to, more = {}) => Array.from({length: (to - from) / 500 + 1}, (_, index) =>
  spanSample(from + index * 500, structuredClone(more)));
const itemSample = (Id, more = {}) => ({Id, Definition: 'IT-01', Quantity: 2, Durability: 100, ...more});

const zombieSample = (Id, more = {}) => ({Id, Archetype: 'shambler', Maximum: 65, Health: 65,
  Items: [itemSample(1)], ...more});

// Every judge with a good sample. `mayBeEmpty` names the lists that are rightly empty in some runs. The self-test
// empties every other list and removes every field of the sample, and each time the judge must find a violation.
const judges = {
  defenderCue: {judge: rules.defenderCue,
    mayBeEmpty: ['before.cues', 'before.notices', 'during.cues', 'during.notices', 'during.news'],
    good: {portal: 'right.portal.1', hitAt: 1000, firstSpawnAt: 3000, before: quietSample(900), during: [
      ...silentSamples(1000, 2500, {news: ['World.Portals[right.portal.1].Health=2490']}),
      spanSample(3010, {music: 'music.tension'})]}},
  retaliationNotice: {judge: rules.retaliationNotice,
    mayBeEmpty: ['before.cues', 'before.notices', 'during.cues', 'during.notices', 'during.news'],
    good: {portal: 'left.portal.1', known: true, near: true, destroyedAt: 1000, until: 11_000,
      waves: [{Id: 'wave.retaliation.a.b', TriggeredAt: 1000, ReadyAt: 1000}], before: quietSample(900),
      during: silentSamples(1000, 11_000, {cues: ['7:Dawn:day', '1000:Campaign:portal.destroy.permanent-destruction'],
        news: ['campaign.Map.Markers[left.portal.1].Kind=ruin', 'Brief.Zombies=1']})}},
  livingCount: {judge: rules.livingCount, mayBeEmpty: [],
    good: {releases: [{living: 0, windowMs: 6000, count: 2, spawnAt: [300, 3900]},
      {living: 4, windowMs: 6000, count: 2, spawnAt: [900, 3000]}],
    kept: {before: [{Id: 'zombie-1', Items: [itemSample(1)]}, {Id: 'zombie-2', Items: [itemSample(2)]}],
      after: [{Id: 'zombie-1', Items: [itemSample(1, {Durability: 90})]}], died: ['zombie-2']}}},
  releaseSpan: {judge: releaseSpan, mayBeEmpty: [],
    good: {wave: {Id: 'wave.a', SourceId: 'portal', StartedAt: 1000, Inputs: {Count: 2, WindowMs: 6000}},
      spawns: [{Id: 'zombie-1', WaveId: 'wave.a', SourceId: 'portal', At: 1200},
        {Id: 'zombie-2', WaveId: 'wave.a', SourceId: 'portal', At: 4100}]}},
  waveOrder: {judge: waveOrder, mayBeEmpty: [],
    good: [{Id: 'regular', Kind: 'Regular', Trigger: 1, ReadyAt: 0, StartedAt: 0, WindowMs: 90},
      {Id: 'defense', Kind: 'Defense', Trigger: 3, ReadyAt: 40, StartedAt: 90, WindowMs: 10},
      {Id: 'retaliation', Kind: 'Retaliation', Trigger: 2, ReadyAt: 20, StartedAt: 100, WindowMs: 60}]
      .map(wave => ({...wave, SourceId: 'portal'}))},
  difficulty: {judge: rules.difficulty, mayBeEmpty: [],
    good: {runs: [1, 4].map(players => ({players, secret: 'A7', waves: [{Id: 'wave.a', Count: 6, Stage: 0,
      Weights: [75, 25], Quality: 'Q0'}]})),
    stage: {from: 0, to: 1, damage: {'zombie-2': 5}, before: [zombieSample('zombie-1'), zombieSample('zombie-2')],
      after: [zombieSample('zombie-1'), zombieSample('zombie-2', {Health: 60})]}}},
  nightWaves: {judge: nightWaves, mayBeEmpty: [],
    good: {day: 2, firstNight: 2, nightfall: 5000, from: 4000, to: 9000, expected: {Count: 6, Stage: 0, WindowMs: 90},
      portals: [-190, -100, 100, 190].map((X, index) => ({Id: 'portal.' + index, X,
        DestroyedAt: index === 1 ? 10 : null})),
      waves: ['portal.0', 'portal.2'].map(SourceId => ({Id: 'wave.regular.2.' + SourceId, Kind: 'Regular', SourceId,
        TriggeredAt: 5000, Inputs: {Count: 6, Stage: 0, WindowMs: 90}}))}},
  dawnOnce: {judge: dawnOnce, mayBeEmpty: [],
    good: {until: 30_000, events: [{Id: 1, Kind: 'Dawn', Subject: 'dawn.2', At: 9000},
      {Id: 2, Kind: 'Dawn', Subject: 'dawn.3', At: 18_000}],
    days: [{Day: 2, At: 9000}, {Day: 3, At: 18_000}]}},
  plantsRefilled: {judge: plantsRefilled, mayBeEmpty: [], good: {dawn: 5000, full: [{Id: 'left.berry.1', Stock: 8},
    {Id: 'left.mushroom.1', Stock: 4}], rows: [[1000, 8, 4], [2000, 5, 4], [5100, 8, 4]].map(([Elapsed, ...stock]) => ({
    Elapsed, Plants: ['left.berry.1', 'left.mushroom.1'].map((Id, index) => ({Id, Stock: stock[index]}))}))}},
  waveWalks: {judge: waveWalks, mayBeEmpty: [],
    good: {wave: 'wave.a', spawnX: 102_000, faceX: 28_000, pushMost: 2000, speeds: {shambler: 1.5}, zombies: [{Id: 'zombie-1',
      Archetype: 'shambler', trail: [[1000, 101_000], [26_000, 63_500], [50_000, 29_500]]
        .map(([Elapsed, X]) => ({Elapsed, X, Pushed: 0, Hits: 0, Health: 65, Guard: null}))}],
    harm: [{Subject: 'zombie-1', At: 55_000, By: ['zombie-1']}]}},
};

// The zombies that an audit row before the dawn already names must retreat in the first row at or after it. One that
// came at the dawn itself keeps its attack until the next dawn, so it is not judged.
function atDawn(rows, dawn) {
  const known = new Map(rows.filter(row => row.Elapsed < dawn).flatMap(row => row.Zombies)
    .map(zombie => [zombie.Id, zombie]));
  const row = rows.find(entry => entry.Elapsed >= dawn);
  return {row, older: row?.Zombies.filter(zombie => known.has(zombie.Id)) ?? [],
    younger: row?.Zombies.filter(zombie => !known.has(zombie.Id)) ?? []};
}

const retreatSet = judge({dawn: 'number', rows: [{Elapsed: 'number', Zombies: maybeEmpty({Id: 'text',
  Mode: 'text'})}]}, ({dawn, rows}) => {
  const before = rows.findLast(row => row.Elapsed < dawn);
  const {row, older} = atDawn(rows, dawn);
  if (!before || !row) return 'no rows on both sides of the dawn at ' + dawn;
  if (row.Elapsed > dawn + SeenWithinMs) return 'the first row after the dawn is from ' + row.Elapsed;
  if (!older.length) return 'no zombie lived over the dawn';
  const idle = before.Zombies.find(zombie => zombie.Mode !== 'Attack');
  if (idle) return idle.Id + ' has mode ' + idle.Mode + ' before the dawn';
  const still = older.find(zombie => zombie.Mode !== 'Retreat');
  return still ? still.Id + ' has mode ' + still.Mode + ' after the dawn' : null;
});

// The way out of a retreating zombie: the nearest living portal of its side, else the nearest one at all. Two equally
// far ones go by their ID.
function wayOut({X}, portals) {
  const living = portals.filter(portal => portal.DestroyedAt === null);
  const own = living.filter(portal => Math.sign(portal.X) === Math.sign(X));
  return (own.length ? own : living).toSorted((a, b) => Math.abs(a.X - X) - Math.abs(b.X - X)
    || (a.Id < b.Id ? -1 : 1))[0]?.Id ?? null;
}

const retreatTarget = judge({zombie: {Id: 'text', X: 'number', DestinationId: 'text'}, portals: [{Id: 'text',
  X: 'number', DestroyedAt: nullable('number')}]}, ({zombie, portals}) => {
  const expected = wayOut(zombie, portals);
  if (expected === null) return zombie.Id + ' goes to ' + zombie.DestinationId + ' and no portal lives';
  return zombie.DestinationId === expected ? null : zombie.Id + ' goes to ' + zombie.DestinationId + ', not to '
    + expected;
});

// A zombie that left through a portal is nowhere: no living row, no body, no corpse, and nobody holds its items.
const exitClean = judge({zombie: {Id: 'text', Items: [itemShape()]}, before: {living: ['text']},
  after: {living: maybeEmpty('text'), bodies: maybeEmpty('text'), items: ['number']}}, ({zombie, before, after}) => {
  if (!before.living.includes(zombie.Id)) return zombie.Id + ' did not live before its exit';
  if (after.living.includes(zombie.Id)) return zombie.Id + ' still lives';
  if (after.bodies.includes(zombie.Id)) return zombie.Id + ' left a corpse';
  const kept = zombie.Items.find(item => after.items.includes(item.Id));
  return kept ? 'item ' + kept.Id + ' of ' + zombie.Id + ' is still there' : null;
});

const noJump = judge({Id: 'text', speed: 'number', series: [{Elapsed: 'number', X: 'number'}]},
  ({Id, speed, series}) => series.length < 2 ? Id + ' was seen once' : first(series.slice(1), (point, index) => {
    const last = series[index];
    const way = Math.abs(point.X - last.X);
    return way > speed * (point.Elapsed - last.Elapsed) + PlaceSlack ? Id + ' moved ' + way + ' in '
      + (point.Elapsed - last.Elapsed) + ' ms' : null;
  }));

// The time that one zombie needs for the given walls, one after the other, with its strongest usable weapon. The way
// between two walls and the wear of the weapon only add to it.
function holdTime(zombie, walls, content) {
  const kind = content.zombies.archetypes.find(entry => entry.archetypeId === zombie.Archetype);
  const armed = content.combat.attacks.filter(attack => attack.itemRef && attack.projectile !== 'spit'
    && zombie.Items.some(item => item.Definition === attack.itemRef && item.Durability !== 0));
  const blows = [{damage: kind.unarmedDamage, seconds: kind.unarmedIntervalSeconds},
    ...armed.map(attack => ({damage: attack.damage * kind.weaponDamageMultiplier, seconds: attack.intervalSeconds}))];
  return Math.min(...blows.map(({damage, seconds}) => walls.reduce((total, health) => total
    + (Math.ceil(health / damage) - 1) * seconds * 1000, 0)));
}

// At nightfall a zombie that is still on its way out attacks again from its place, with its health and its items.
const duskChange = judge({dusk: 'number', speed: 'number', portals: ['number'], before: duskRow(), after: duskRow()},
  ({dusk, speed, portals, before, after}) => {
    const {Id} = before;
    if (before.Elapsed >= dusk || after.Elapsed < dusk) return 'the rows are from ' + before.Elapsed + ' and '
      + after.Elapsed;
    if (after.Id !== Id) return Id + ' became ' + after.Id;
    if (before.Mode !== 'Retreat' || before.DestinationId === null) return Id + ' was in ' + before.Mode + ' to '
      + before.DestinationId + ' before dusk';
    if (portals.some(x => Math.abs(before.X - x) <= SubunitsPerUnit)) return Id + ' stood in a portal';
    if (after.Mode !== 'Attack' || after.DestinationId !== null) return Id + ' is in ' + after.Mode + ' to '
      + after.DestinationId + ' after dusk';
    if (after.Health !== before.Health) return Id + ' has health ' + after.Health + ', not ' + before.Health;
    const names = row => row.Items.map(item => [item.Id, item.Definition, item.Quantity].join(' ')).sort().join();
    if (names(before) !== names(after)) return Id + ' has other items: ' + names(after);
    return Math.abs(after.X - before.X) <= speed * (after.Elapsed - before.Elapsed) + PlaceSlack ? null
      : Id + ' moved from ' + before.X + ' to ' + after.X;
  });

function duskRow() {
  return {Elapsed: 'number', Id: 'text', Mode: 'text', DestinationId: nullable('text'), X: 'number', Health: 'number',
    Items: [itemShape()]};
}

// No place of a survivor lies in or beyond the blocker of a living portal, although he stood at its face, jumped there
// and ran against it.
const RunUp = 2000;
const behindBarrier = judge({portal: 'text', portalX: 'number', halfWidth: 'number',
  rows: [{X: 'number', Height: 'number', Movement: 'text'}]}, ({portal, portalX, halfWidth, rows}) => {
  const side = Math.sign(portalX);
  const face = Math.abs(portalX) - halfWidth;
  const past = rows.find(({X}) => X * side > face);
  if (past) return 'a survivor stood at ' + past.X + ', beyond ' + face * side + ' at ' + portal;
  const at = rows.map(({X}) => X * side === face);
  if (!at.includes(true)) return 'nobody came to ' + face * side + ' at ' + portal;
  if (!rows.some(({Height}, index) => at[index] && Height > 0)) return 'nobody jumped at ' + portal;
  const running = rows.findIndex(({X, Movement}) => Movement === 'faster' && X * side < face
    && X * side >= face - RunUp);
  return running >= 0 && at.includes(true, running) ? null : 'nobody ran against ' + portal;
});

const memberSample = (Id, more = {}) => ({Id, Health: 90, Status: 'living', X: 24_000, Speed: 3, Durability: 150,
  Collides: true, ...more});

const duskSample = (Elapsed, more = {}) => ({Elapsed, Id: 'zombie-1', Mode: 'Attack', DestinationId: null,
  X: -78_000, Health: 65, Items: [itemSample(1)], ...more});

Object.assign(judges, {
  retreatSet: {judge: retreatSet, mayBeEmpty: [],
    good: {dawn: 5000, rows: [{Elapsed: 4900, Zombies: [{Id: 'zombie-1', Mode: 'Attack'}]},
      {Elapsed: 5000, Zombies: [{Id: 'zombie-1', Mode: 'Retreat'}, {Id: 'zombie-2', Mode: 'Attack'}]}]}},
  retreatTarget: {judge: retreatTarget, mayBeEmpty: [],
    good: {zombie: {Id: 'zombie-1', X: 60_000, DestinationId: 'right.portal.2'}, portals: [
      ['left.portal.1', -100_000, null], ['right.portal.1', 100_000, 10], ['right.portal.2', 190_000, null],
      ['right.portal.3', 280_000, null]].map(([Id, X, DestroyedAt]) => ({Id, X, DestroyedAt}))}},
  exitClean: {judge: exitClean, mayBeEmpty: ['after.living', 'after.bodies'],
    good: {zombie: {Id: 'zombie-1', Items: [itemSample(1)]}, before: {living: ['zombie-1', 'zombie-2']},
      after: {living: ['zombie-2'], bodies: ['zombie-3'], items: [2, 3]}}},
  noJump: {judge: noJump, mayBeEmpty: [],
    good: {Id: 'zombie-1', speed: 1.5, series: [{Elapsed: 1000, X: 50_000}, {Elapsed: 2000, X: 51_500}]}},
  duskChange: {judge: duskChange, mayBeEmpty: [],
    good: {dusk: 5000, speed: 1.5, portals: [100_000], before: duskSample(4900, {Mode: 'Retreat',
      DestinationId: 'right.portal.1'}), after: duskSample(5000)}},
  behindBarrier: {judge: behindBarrier, mayBeEmpty: [],
    good: {portal: 'left.portal.1', portalX: -100_000, halfWidth: 1000, rows: [[-50_000, 0, 'walk'], [-99_000, 0, 'idle'],
      [-99_000, 700, 'jump'], [-98_200, 0, 'faster'], [-99_000, 0, 'idle']]
      .map(([X, Height, Movement]) => ({X, Height, Movement}))}},
  contactLimits: {judge: contactLimits, mayBeEmpty: [],
    good: {needs: 'survivor', rows: [{Elapsed: 1000, Until: 2000, strikes: [...[1, 2, 3, 4, 5, 6].map(index => ({
      Id: 'zombie-' + index, Targets: ['right.wall.1']})), ...[7, 8, 9, 10].map(index => ({Id: 'zombie-' + index,
      Targets: ['survivor-01', 'survivor-02']}))], around: {'right.wall.1': ['zombie-1'],
      'survivor-01': [7, 8, 9, 10, 11].map(index => 'zombie-' + index), 'survivor-02': ['zombie-10']}}]}},
  oneHitPerSpit: {judge: oneHitPerSpit, mayBeEmpty: [],
    good: {spits: ['a', 'b', 'c'], impacts: [...Array(10).fill({Id: 'a', At: 5000, Type: 'Spit', Kind: 'Defense',
      TargetId: 'right.wall.1'}), {Id: 'b', At: 6000, Type: 'Spit', Kind: 'Terrain', TargetId: 'ground'},
    {Id: 'd', At: 6000, Type: 'Arrow', Kind: 'Survivor', TargetId: 'zombie-1'}]}},
  acidEffect: {judge: rules.acidEffect, mayBeEmpty: ['explained'],
    good: {exposed: {before: [memberSample('survivor-01'), memberSample('right.wall.1', {Speed: null, Durability: 0})],
      after: [memberSample('survivor-01', {Health: 82, Durability: 149}), memberSample('right.wall.1',
        {Speed: null, Durability: 0})]},
    control: {before: [memberSample('survivor-02')], after: [memberSample('survivor-02')]},
    explained: [{Id: 'survivor-01', Health: 8, Wear: 1}]}},
  warriorsHold: {judge: warriorsHold, mayBeEmpty: ['rows.Zombies', 'trips.Ids'],
    good: {rows: [1000, 2000].map(Elapsed => ({Elapsed, Explored: [{From: -90_000, To: 90_000}],
      Zombies: [{Id: 'zombie-1', Mode: 'Attack', X: 60_000 - Elapsed}],
      Warriors: [{SurvivorId: 'survivor-01', Side: 'Left'}, {SurvivorId: 'survivor-02', Side: 'Right'}]})),
    trips: [{at: 1000, Ids: ['survivor-02']}, {at: 1500, Ids: ['survivor-01', 'survivor-03']}]}},
  effectCounts: {judge: effectCounts, mayBeEmpty: [],
    good: {splashes: [2000], bursts: [3000], rows: [[1000, 1, 0, 0, 0], [2100, 0, 1, 0, 0], [3100, 0, 0, 1, 1],
      [9000, 0, 0, 0, 1], [23_000, 0, 0, 0, 0]].map(([Elapsed, Spits, Splashes, Bursts, Stains]) => ({Elapsed, Spits,
      Effect: {Spits, Splashes, Bursts, Stains}}))}},
  variantTraits: {judge: variantTraits, mayBeEmpty: [],
    good: {table: [{archetypeId: 'shambler', health: 65, walkSpeedUnitsPerSecond: 1.5}], seen: [{Archetype: 'shambler',
      Id: 'zombie-1', WaveId: 'wave.a', Maximum: 65, Kilograms: 3, Factor: 1, Speed: 1.49}]}},
  deathLoot: {judge: rules.deathLoot, mayBeEmpty: [],
    good: {wear: [{Definition: 'IT-01', Most: 1}],
      living: {Id: 'zombie-1', Items: [itemSample(1), itemSample(2, {Definition: arrows, Quantity: 30})]},
      corpse: {Id: 'zombie-1', Items: [itemSample(1), itemSample(2, {Definition: arrows, Quantity: 30})]},
      arrows: {start: 32, shot: 2}}},
  arrowsFall: {judge: arrowsFall, mayBeEmpty: [],
    good: {Id: 'zombie-1', start: 30, shots: [{At: 2000, Target: 'right.wall.1'}, {At: 3000, Target: 'survivor-01'}],
      rows: [{Elapsed: 1000, Arrows: 30}, {Elapsed: 2000, Arrows: 29}, {Elapsed: 3300, Arrows: 28}]}},
  spawnLoot: {judge: spawnLoot, mayBeEmpty: [],
    good: {zombie: {Id: 'zombie-1', Archetype: 'archer', Items: [itemSample(1), itemSample(2, {Definition: 'IT-12'}),
      itemSample(3, {Definition: bow}), itemSample(4, {Definition: arrows, Quantity: 30})]},
    loot: {generation: {moneyItemRef: 'IT-01', clothingItemRef: 'IT-12', minimumMoney: 1}, guarantees: {
      archer: {weaponItemRef: bow, arrowsItemRef: arrows, arrows: [24, 48]}, armored: {armorItemRefs: ['IT-19']}}}}},
  stashKept: {judge: stashKept, mayBeEmpty: ['zombies.last'],
    good: {before: [1, 2, 3], supplies: [3], after: [1, 11], people: [2, 11], ever: [11, 12],
      zombies: [{Id: 'zombie-1', first: [itemSample(11)], last: [itemSample(11, {Quantity: 1})]},
        {Id: 'zombie-2', first: [itemSample(12)], last: []}]}},
});

// Fails a row with the violation of its judge.
function requireRule(name, violation) {
  if (violation !== null) throw new Error('CAMPAIGN_RULE ' + name + ': ' + violation);
}

// ---------------------------------------------------------------------------------------------------------------
// Entering and leaving a run.

// The people and the seven kinds of zombies each have a body. All are loaded with the first picture of a run, because the
// load of one body stops the game for up to 0.1 s, and the first wave would bring several at once.
const BodyCount = 8;
function requireBodies(row) {
  const loaded = row.campaign?.Crowd?.Bodies;
  if (loaded !== BodyCount) throw new Error('CAMPAIGN_BODIES ' + loaded + ' of ' + BodyCount + ' loaded at the start');
}

async function enterCampaign(state, role, mode) {
  const known = state.peers.find(peer => peer.role === role);
  const before = known ? settledRead(() => auditLines(known))?.length ?? 0 : 0;
  const {peer, first} = await enter(state, role, mode);
  requireBodies(first);
  peer.auditFrom = before;
  const row = await wait(state, () => settledRead(() => audit(peer)), role + ' first audit row');
  return {peer, first, audit: row};
}

// What a player sees now. The menu comes first: a run that is left may keep nothing of it. A page over the start menu,
// for example the controls, is not the menu: the next row would press its keys into that page.
function surfaceOf(row) {
  const {Outcome, Map: map} = row?.campaign ?? {};
  if (Outcome?.Screen) return 'screen';
  if (!row || (!row.ready && !row.survivors)) return row?.runMenu?.Open ? 'menu page' : 'menu';
  if (map?.Open) return 'map';
  if (row.runMenu?.Open) return 'run menu';
  if (row.inventoryOpen || row.campWindow?.Open || row.campWindow?.Site) return 'panel';
  return Outcome?.Card ? 'card' : 'play';
}

// How a driver without a window presses the three ways out. A window driver passes its own object with these members:
// `row(peer)` gives the newest record, `mainMenu` presses the button of the defeat screen, `escape` presses Escape
// once, `leave` closes the panels and leaves through the in-run menu, and `shipKeys` gives the shipped buttons back.
const headlessIo = {
  row: newest,
  mainMenu: (peer, state) => network.activate(peer, state, Date.now() + 5000, 'DefeatScreen/MainMenu'),
  escape: async (peer, state) => {
    for (const pressed of [true, false]) await hold(state, peer, key.escape, pressed);
  },
  leave: (peer, state) => endRun(state, peer, 8000),
  shipKeys: (peer, state) => setKeys(state, peer),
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
      else if (before === 'map' || before === 'menu page') await io.escape(peer, state);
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

// The steps of host time of every run of a row. A reset begins a new list and keeps the old one.
const allSteps = state => [...state.earlierSteps ?? [], ...state.steps ?? []];

// The only way out of a run in all campaign drivers. Guests leave first, so a host never waits for them.
async function resetRun(state, peers = state.peers, io = headlessIo) {
  for (const pull of [...state.streams ?? []]) pull.stop();
  state.interleaved = [];
  state.earlierSteps = allSteps(state);
  state.steps = [];
  const live = peers.filter(peer => !peer.quitRequested && !peer.exit);
  const owns = peer => peer.role === 'host' || peer.role === 'solo';
  for (const peer of [...live.filter(entry => !owns(entry)).reverse(), ...live.filter(owns)]) {
    await leaveOne(state, peer, io);
  }
}

// Clicks a button with the mouse, the only way for the buttons of the victory card.
async function clickOn(state, peer, control) {
  for (const pressed of [true, false]) {
    await inject(state, peer, {action: 'click-control', control, pressed});
    const {frame} = newest(peer);
    await seen(state, peer, row => row.frame > frame, 'the mouse on ' + control);
  }
}

// The second press of a double click whose first press has just opened another screen. `control` is what lies there now.
// The next records show what it did. More presses can follow at once: `marks` says for each one whether the system calls
// it a second one. It calls the third press of quick clicks a first one again.
async function pressAgain(state, peer, control, marks = [true]) {
  for (const second of marks) {
    for (const pressed of [true, false]) {
      await inject(state, peer, {action: 'click-control', control, pressed, double: pressed && second});
    }
  }
  const {frame} = newest(peer);
  return seen(state, peer, row => row.frame > frame + 5, 'frames after a second press on ' + control);
}

// Leaves a run with the button of the victory card. It asks first, with the focus on Stay. The answer that leaves lies
// where the button of the card was, so the second press of a double click there must not give it.
const UpKey = 4194320;
async function leaveByCard(state, peer) {
  await seen(state, peer, row => surfaceOf(row) === 'card', 'the victory card');
  await clickOn(state, peer, 'OutcomeCard/MainMenu');
  const asked = await seen(state, peer, row => row.runMenu?.Open, 'the question of the card');
  assert.deepEqual([asked.runMenu.Page, asked.runMenu.Focused], ['Leave', 'Stay'], 'the card asks first');
  const still = await pressAgain(state, peer, 'RunMenu/Center/Card/Backing/Column/LeavePage/Confirm');
  assert.deepEqual([still.ready, still.runMenu.Page], [true, 'Leave'], 'a double click on the card leaves nothing');
  await camp.helpers.tap(state, peer, UpKey);
  await seen(state, peer, row => row.runMenu?.Focused === 'Confirm', 'the other answer');
  await camp.helpers.tap(state, peer, key.enter);
  return seen(state, peer, row => surfaceOf(row) === 'menu', 'the menu after the card');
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
// survivor stops where it should. `done` can end the walk early, and `watch` reads the audit after each step. For the
// survivor of a guest, `host` is the peer that has the host time.
async function walk(state, peer, x, label, done = null, options = {}) {
  const {near = NearStepMs, watch = false, host = peer} = options;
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
      if (size >= 100) {
        const moved = reading.of(await step(state, host, size, 'walk')).now;
        if (host !== peer) await seen(state, peer, row => row.survivors?.Brief?.Elapsed >= moved, label + ' on a guest');
        if (watch) await freshAudit(state, host);
      } else {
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

// ---------------------------------------------------------------------------------------------------------------
// The shot of the player.

const ReleaseHeight = 1.6;
const BodyHeight = 0.9;
const PixelsPerUnit = 8;
const ReleasePixel = 560;

// How high the pointer must be above the ground at the distance of a target, so that a full shot passes the target at
// `height`. The arrow leaves at 1.6 u straight towards the pointer and falls on its way. The lower one of the two
// possible arcs is taken.
function aimHeight(distance, height, combat) {
  const {speedUnitsPerSecond: speed, gravityUnitsPerSecondSquared: gravity} = combat.projectiles
    .find(entry => entry.projectileId === 'arrow');
  const fall = gravity * distance * distance / (2 * speed * speed);
  const root = distance * distance - 4 * fall * (fall + height - ReleaseHeight);
  if (root < 0) throw new Error('CAMPAIGN_SHOT ' + distance + ' u is out of range');
  return ReleaseHeight + distance * (distance - Math.sqrt(root)) / (2 * fall);
}

// One full shot of the player's bow at a place: the button goes down over the aim, the draw runs to its end and the
// button goes up. The game answers with the receipt `attack`. Own walls do not stop an own arrow. The player holds the
// bow in the left hand, whose button is the right mouse button.
async function shootAt(state, peer, x, height = BodyHeight) {
  const {combat} = campaignContent(state.root);
  const from = reading(peer);
  const own = from.brief.Survivor;
  const distance = Math.abs(x - own.X) / SubunitsPerUnit;
  const point = {x: 640 + (x - own.X) / SubunitsPerUnit * PixelsPerUnit,
    y: ReleasePixel - (aimHeight(distance, height, combat) - ReleaseHeight) * PixelsPerUnit};
  const mine = row => reading.of(row).world?.Actors.find(actor => actor.Id === own.Id);
  await inject(state, peer, {action: 'click-world', ...point, pressed: true, button: 'right'});
  await seen(state, peer, row => mine(row)?.DrawUntil && reading.of(row).now >= mine(row).DrawUntil, 'the full draw');
  const before = newest(peer);
  await inject(state, peer, {action: 'click-world', ...point, pressed: false, button: 'right'});
  const result = await receipt(state, peer, 'attack', before, 'shot at ' + x);
  return {status: result.runAction.status, at: reading.of(result).now, from: own.X, x};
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
const gathererRole = 'gatherer';
const archerRole = 'warrior-archer';

// Whether a survivor of a complete record carries what its warrior role needs.
function armed(view, id, content) {
  const role = view.world.People.find(person => person.Id === id)?.Role;
  const held = (view.world.Actors.find(actor => actor.Id === id)?.Equipment ?? []).map(item => item.DefinitionId);
  const blades = content.combat.attacks.map(attack => attack.itemRef).filter(item => item && item !== bow);
  return role === archerRole ? held.includes(bow) && held.includes(arrows)
    : role === meleeRole && held.some(item => blades.includes(item));
}

// Gives a job at the main fire. The request names the job that the player saw, so a change in between is refused. It is
// read from the newest complete record, because in a large fight most records have no world.
const assignJob = (state, peer, content, id, role) => campAction(state, peer, 'camp-role', {Survivor: id,
  From: reading(peer).world.People.find(person => person.Id === id).Role, Role: role,
  Price: rolePrice(content, role)}, 'Accepted');

// Makes workers of the lowest unemployed survivors and waits until each holds a hammer. Nobody else builds, repairs or
// clears. The player stands at the main fire and carries the wages.
async function hireWorkers(state, peer, content, count = content.jobs.work.maximumWorkers) {
  const ids = unassigned(reading(peer).row).slice(0, count).map(({Id}) => Id);
  assert.equal(ids.length, count, 'enough unemployed survivors for the work');
  for (const id of ids) await assignJob(state, peer, content, id, content.jobs.work.workerRole);
  const hammer = camp.helpers.hammerOf(content);
  const holds = (world, id) => world.Actors.find(actor => actor.Id === id)?.Equipment
    ?.some(item => item.DefinitionId === hammer) ?? false;
  await settle(state, peer, 'every worker holds a hammer', ({world}) => ids.every(id => holds(world, id)), 60_000, 500);
  return ids;
}

// Buys recruits and warrior jobs at the main fire until the camp has `count` living warriors and each has its weapon.
// Two of each role in turn: new warriors go to the two sides in turn, so one side would else get only archers. A row in
// which zombies must reach the camp passes `roles` without archers, because a few of them kill a small wave outside.
const mixedRoles = [meleeRole, meleeRole, archerRole, archerRole];
async function moreDefenders(state, peer, count, roles = mixedRoles) {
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
  if (missing > 0 && carried < missing * price) {
    await withdraw(state, peer, Math.ceil((missing * price - carried) / 500));
  }
  for (let index = 0; index < missing; index++) {
    const waiting = unassigned(reading(peer).row).find(person => person.AtMainBuilding && person.Activity === 'Idle');
    const id = waiting?.Id ?? await recruitOne(state, peer, content);
    const role = roles[index % roles.length];
    await assignJob(state, peer, content, id, role);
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

// Walks to a site and gives one paid order with the ordinary panel. The panel closes again, because a held key would
// else belong to it.
async function orderSite(state, peer, content, id, kind) {
  const X = camp.helpers.siteX(content, id);
  const from = reading(peer).brief.Survivor.X;
  await walk(state, peer, X - Math.sign(X - from) * SubunitsPerUnit, id);
  await camp.helpers.openSite(state, peer, id);
  const {result, charged} = await camp.helpers.siteOrder(state, peer, kind);
  await camp.helpers.closeSite(state, peer);
  return {Id: id, Kind: kind, at: reading.of(result).now, charged};
}

// Takes an item out of the stash into a hand or a slot of the player, at the main building.
async function equip(state, peer, definition, slot) {
  const {stash} = camp.helpers;
  const listed = row => {
    const view = row.survivors.Views?.external;
    return view?.Header.TargetId === stash.TargetId ? view : null;
  };
  await campAction(state, peer, 'select', stash, 'Ready');
  let view = listed(await sample(state, peer, row => listed(row)?.Header.Page === 1, 'the stash'));
  while (!view.Rows.some(entry => entry.DefinitionId === definition)) {
    const {Page, PageCount} = view.Header;
    assert(Page < PageCount, 'the stash holds ' + definition);
    await campAction(state, peer, 'browse', {Token: view.Token, Page: Page + 1}, 'Ready');
    view = listed(await sample(state, peer, row => listed(row)?.Header.Page === Page + 1, 'the next page'));
  }
  const {Id, Stamp} = view.Rows.find(entry => entry.DefinitionId === definition);
  await campAction(state, peer, 'place', {Item: {Id, Stamp}, Token: view.Token, Container: null, Amount: null,
    Destination: {Kind: 'equipment', TargetId: reading(peer).brief.Survivor.Id, Slot: slot, GridId: null, X: null,
      Y: null, Rotated: null}}, 'Applied');
}

// Orders the next tier of the main building beside it.
async function orderMain(state, peer, content, tier) {
  await toMain(state, peer);
  const Price = camp.helpers.tierOf(content, 'main-' + tier).price;
  const result = await campAction(state, peer, 'camp-upgrade', {Site: 'main', Price}, 'Accepted');
  return {Id: 'main', Kind: 'camp-upgrade', at: reading.of(result).now, charged: Price};
}

// Waits in host time until each of the ordered sites is finished.
async function waitWorks(state, peer, orders, until, edges = []) {
  for (;;) {
    const {world, now} = reading(peer);
    const open = orders.filter(order => {
      const site = world.Sites.find(entry => entry.Id === order.Id);
      return site.Order !== null || site.State !== 'Completed';
    });
    if (!open.length) return now;
    if (now >= until) throw new Error('CAMPAIGN_WORKS ' + open.map(order => order.Id).join());
    await pass(state, peer, nextStep(now, until, edges, {near: NearStepMs, far: NearStepMs}), 'works');
  }
}

// ---------------------------------------------------------------------------------------------------------------
// Facts of a run, read from its audit rows and its world.

const lethal = 10_000;
const portalOf = (row, id) => row.Portals.find(portal => portal.Id === id);
const waveOf = (row, id) => row.Waves.find(wave => wave.Id === id) ?? null;

// Every wave that the audit rows show, once, as it was last seen. A wave keeps its start for its whole window.
function wavesOf(rows) {
  const waves = new Map();
  for (const row of rows) {
    for (const wave of row.Waves) waves.set(wave.Id, {...wave, WindowMs: wave.Inputs.WindowMs});
  }
  return [...waves.values()];
}

// Every zombie of the audit rows with the host time of the first row that shows it.
function spawnsOf(rows) {
  const spawns = new Map();
  for (const row of rows) {
    for (const zombie of row.Zombies) {
      if (!spawns.has(zombie.Id)) {
        const {Id, WaveId, SourceId, Archetype, X} = zombie;
        spawns.set(Id, {Id, WaveId, SourceId, Archetype, X, At: row.Elapsed});
      }
    }
  }
  return [...spawns.values()];
}

// Collects the IDs of all zombie corpses that the public world ever shows, because a looted corpse disappears.
function fallenSpan(state, peer, before) {
  const fallen = new Set();
  const pull = stream(state, peer, before, row => {
    for (const chunk of reading.of(row).world.Bodies) for (const id of chunk.Ids) fallen.add(id);
    return undefined;
  });
  return {ids: () => { pull(); return [...fallen]; }, stop: pull.stop};
}

const nearestTo = (places, x) => places.length
  ? places.reduce((best, place) => Math.abs(place - x) < Math.abs(best - x) ? place : best) : null;

// The landing time of the blow of a zombie, or null for a shot, a spit and a cancelled blow. `since` is the beginning
// of the strike. A blow hurts only in the moment in which it lands (specification 17.15).
const landingOf = ({WindUps}, index, since) => WindUps?.find(([own, begun]) => own === index && begun === since)?.[2]
  ?? null;

// What is known about the melee blows of the zombies. A blow is named by its zombie and its beginning. `show` takes one
// from a complete record with its planned landing, or null for a cancelled one and for a shot. `shaken` takes a hit that made a
// zombie stagger or fall, and `gone` the end of a zombie. The audit tells the target, the interval and the landing, and
// that a blow was cancelled. Its rows and the records come in any order, so `landing` weighs all facts when it is asked.
// It gives the time at which the blow landed or will land, or null for a cancelled one. A blow in the air is cancelled
// by a stagger, a fall and the death of its zombie, and no zombie begins a blow while another one is in the air.
// The audit is read at most each 100 ms, so two cases stay in doubt, and then the planned landing counts. A zombie is
// hit in the air and begins its next blow or shot after the planned landing, or it dies after it, before the audit is
// read again, and no complete record shows that hit.
// A third doubt is one step long: a zombie that is killed in the step of its landing, before the blows land, counts
// as if its blow had landed.
function blowBook(peer) {
  const blows = new Map();
  const shakes = new Map();
  const ends = new Map();
  const known = new Map();
  let read = 0;
  const own = (map, Id, empty) => map.get(Id) ?? map.set(Id, empty).get(Id);
  const show = (Id, Since, lands, fact = null) => {
    const mine = own(blows, Id, new Map());
    const blow = mine.get(Since) ?? {Lands: lands, Fact: null};
    mine.set(Since, {Lands: blow.Lands === null ? null : lands, Fact: fact ?? blow.Fact});
  };
  return {
    known, show,
    learn: () => {
      const rows = auditRows(peer);
      for (; read < rows.length; read++) {
        for (const zombie of rows[read].Zombies) {
          known.set(zombie.Id, zombie);
          const {Strike} = zombie;
          if (Strike) show(zombie.Id, Strike.At, Strike.LandedAt ?? Strike.LandsAt, Strike);
        }
      }
    },
    shaken: ({Ids, Hits}) => {
      for (const [index, at, look] of Hits ?? []) if (look >> 5 > 0) own(shakes, Ids[index], new Set()).add(at);
    },
    gone: (Id, at) => ends.set(Id, Math.min(at, ends.get(Id) ?? Infinity)),
    fact: (Id, Since) => blows.get(Id)?.get(Since)?.Fact ?? null,
    landing: (Id, Since) => {
      const lands = blows.get(Id)?.get(Since)?.Lands ?? null;
      if (lands === null || lands > (ends.get(Id) ?? Infinity)) return null;
      // A zombie that staggers begins nothing, so a stagger of the same moment as the beginning came after it.
      const shaken = [...shakes.get(Id) ?? []].some(at => at >= Since && at < lands);
      return shaken || [...blows.get(Id).keys()].some(at => at > Since && at < lands) ? null : lands;
    },
  };
}

// What the complete records of a run tell: the camp events, the first moment at which each zombie stood beside a
// person, the structures that lost health with the zombies that can have done it, the zombies that died, and the stock of
// the plants each time it changed.
function chronicle(state, peer, before, content) {
  const events = new Map();
  const harm = [];
  const guards = [];
  const health = new Map();
  const dead = new Set();
  const contacts = new Map();
  const plants = [];
  // Only a blow that landed since the last record can have done a harm of this one. The record after the landing can
  // come so late that it does not show the blow any more, so the blows in the air of the last record count too. Whether
  // one of them was cancelled is asked at the end, because the audit can tell it later than the record of the harm.
  const book = blowBook(peer);
  let last = -Infinity;
  let air = [];
  const strikers = (blows, id, now) => {
    const box = boxOf(content, id);
    return blows.filter(({X, Lands}) => Lands > last && Lands <= now && wayTo(box, X) <= AtTargetSubunits);
  };
  const pull = stream(state, peer, before, row => {
    const {world, now} = reading.of(row);
    for (const {Id, Kind, Subject, At} of world.CampEvents) events.set(Id, {Id, Kind, Subject, At});
    const strikes = world.Hostiles.flatMap(chunk => chunk.Strikes.filter(([, , , aim]) => aim === null)
      .map(([index, Since]) => ({Id: chunk.Ids[index], Since, X: chunk.X[index] * 10,
        Lands: landingOf(chunk, index, Since)})));
    for (const {Id, Since, Lands} of strikes) book.show(Id, Since, Lands);
    for (const chunk of world.Hostiles) {
      book.shaken(chunk);
      for (const [index, since, , aim] of chunk.Strikes) if (aim !== null) book.show(chunk.Ids[index], since, null);
    }
    const shown = strikes.filter(({Lands}) => Lands !== null);
    const blows = [...shown, ...air.filter(({Id, Since}) => !strikes.some(entry => entry.Id === Id
      && entry.Since === Since))];
    air = shown.filter(({Lands}) => Lands > now);
    for (const site of world.Sites) {
      if (site.Health === null) continue;
      if (site.Health < (health.get(site.Id) ?? site.Health)) {
        harm.push({Subject: site.Id, At: now, blows: strikers(blows, site.Id, now)});
      }
      health.set(site.Id, site.Health);
    }
    for (const chunk of world.Bodies) {
      chunk.Ids.forEach((id, index) => {
        if (!dead.has(id)) harm.push({Subject: id, At: chunk.Died[index], By: [id]});
        dead.add(id);
        book.gone(id, chunk.Died[index]);
      });
    }
    const places = world.Actors.filter(actor => !actor.Hostile).map(actor => actor.X);
    if (places.length && now !== guards.at(-1)?.at) guards.push({at: now, places});
    for (const chunk of world.Hostiles) {
      chunk.Ids.forEach((id, index) => {
        const X = chunk.X[index] * 10;
        const Guard = nearestTo(places, X);
        if (Guard === null || contacts.has(id) || Math.abs(Guard - X) > AtTargetSubunits) return;
        const hit = (chunk.Hits ?? []).find(([own]) => own === index);
        contacts.set(id, {Elapsed: now, X, Guard, Hits: hit?.[4] ?? null});
      });
    }
    const stock = world.Plants.map(({Id, Stock}) => ({Id, Stock}));
    if (JSON.stringify(stock) !== JSON.stringify(plants.at(-1)?.Plants)) plants.push({Elapsed: now, Plants: stock});
    last = now;
    return undefined;
  });
  return {events: () => { pull(); return [...events.values()]; }, dead: () => { pull(); return [...dead]; },
    harm: () => {
      pull();
      book.learn();
      return harm.map(({Subject, At, By, blows}) => ({Subject, At, By: By ?? [...new Set(blows
        .filter(({Id, Since}) => book.landing(Id, Since) !== null).map(({Id}) => Id))]}));
    }, plants: () => { pull(); return plants; },
    guards: () => { pull(); return guards; },
    contacts: () => { pull(); return contacts; }, stop: pull.stop};
}

// What the complete records tell about the dead zombies and the shots: the corpse of each zombie with its place and
// time, the first moment at which a helper was beside a corpse or left it with items, and the start of every shot of a
// zombie. A strike with an aim is a shot or a spit. `count` is the number of complete records.
const HelperReach = 3000;
function remains(state, peer, before) {
  const bodies = new Map();
  const shots = new Map();
  const touched = new Map();
  const helpers = new Map();
  let count = 0;
  const pull = stream(state, peer, before, row => {
    const {world, now} = reading.of(row);
    count++;
    for (const {Ids, Targets, X, Died} of world.Bodies) {
      Ids.forEach((id, index) => bodies.has(id) || bodies.set(id, {Id: id, Corpse: Targets[index],
        X: X[index] * 10, Died: Died[index]}));
    }
    for (const {Id, Activity, TargetId} of world.People) {
      const goal = Activity === 'Hauling' ? TargetId : null;
      const last = helpers.get(Id) ?? null;
      helpers.set(Id, goal);
      if (goal !== null && last !== null && goal !== last && !touched.has(last)) touched.set(last, now);
      const body = [...bodies.values()].find(entry => entry.Corpse === goal);
      const helper = body && world.Actors.find(actor => actor.Id === Id);
      if (helper && !touched.has(goal) && Math.abs(helper.X - body.X) <= HelperReach) touched.set(goal, now);
    }
    for (const {Ids, Strikes} of world.Hostiles) {
      for (const [index, since, , aim] of Strikes) {
        if (aim === null) continue;
        if (!shots.has(Ids[index])) shots.set(Ids[index], new Set());
        shots.get(Ids[index]).add(since);
      }
    }
    return undefined;
  });
  return {read: () => { pull(); return {bodies, shots, touched, count}; }, stop: pull.stop};
}

// The outer edges of a structure, from the content files.
const MainHalfWidth = 250;
function boxOf(content, id) {
  const site = [...content.map.walls, ...content.map.towers].find(entry => entry.id === id);
  if (!site) return {Id: id, left: -MainHalfWidth, right: MainHalfWidth};
  const [left, , width] = site.collisionRect;
  return {Id: id, left: (site.x + left) * SubunitsPerUnit, right: (site.x + left + width) * SubunitsPerUnit};
}

const wayTo = (box, x) => Math.max(box.left - x, 0, x - box.right);
const splashReach = 3000;

// What the complete records and the audit tell about a fight: the strikes in progress with everything they can reach,
// the spits and impacts, the drawn effects, the bursts, and the places of all people. A strike without an aim is a
// melee strike. It takes one of the places at its target until its interval is over and it has landed, also when one of
// the two walks away (U-92). The public row shows a strike longer, until 400 ms after the landing, and it names no
// target. So both come from the audit, which knows every strike soon after its beginning. For a strike that it does not
// know yet, everything in its reach counts as its target, until its public end.
// The first record of a strike can come after the death of its victim or the fall of its wall. So a corpse with the
// time of the strike and a structure that stood in the last record count as reached too. A strike that can have been at
// somebody who is gone counts no more. `Lands` is the moment in which the strike hurts, or null when it was cancelled:
// `blowBook` tells it when the fight is read, from all that is known then.
// The first record of a strike comes a little later than the strike. The slack is the way of both in that time.
const ReachSlack = 300;
function combatSpan(state, peer, before, content) {
  const kinds = content.zombies.archetypes.map(entry => entry.archetypeId);
  const blades = content.combat.attacks.filter(attack => attack.itemRef && attack.projectile === null);
  const fists = content.zombies.common.unarmedReachUnits;
  const told = {strikes: new Map(), unseen: [], contacts: [], spits: new Set(), fired: new Map(), lost: [],
    impacts: new Map(), effects: [], bursts: [], places: [], trips: [], count: 0};
  const book = blowBook(peer);
  const {known} = book;
  const dead = new Set();
  const windUps = content.zombies.archetypes.map(entry => entry.windUpSeconds * 1000);
  const shaken = content.combat.impact.staggerMaximumSeconds * 1000;
  // Who staggers or lies cannot strike, so it does not wait for a place.
  const helpless = ({Hits, Falls}, index, now) => (Falls ?? []).some(([own]) => own === index)
    || (Hits ?? []).some(([own, at, look]) => own === index && look >> 5 > 0 && now - at < shaken);
  // The first moment at which a zombie can begin its next strike.
  const readyAt = (Id, [, since, until, aim], lands) => {
    const fact = aim === null ? book.fact(Id, since) : null;
    return fact ? Math.max(fact.ReadyAt, lands ?? 0) : until;
  };
  const reachOf = id => Math.max(fists, ...blades.filter(blade => known.get(id)?.Items
    .some(item => item.Definition === blade.itemRef)).map(blade => blade.reachUnits)) * SubunitsPerUnit;
  let shown = '';
  let stood = [];
  // The place of each spitter in the last record and the first moment at which it could spit again.
  let ready = new Map();
  // The same for everybody and a strike with fists or a blade, with what it could reach from a place.
  let fighters = [];
  const pull = stream(state, peer, before, row => {
    book.learn();
    const {world, now} = reading.of(row);
    told.count++;
    const people = world.Actors.filter(actor => !actor.Hostile);
    const boxes = world.Defenses.filter(defense => defense.Living).map(defense => boxOf(content, defense.Id));
    const gone = stood.filter(({Id}) => !boxes.some(box => box.Id === Id));
    stood = boxes;
    const inReach = (x, reach, at = null) => [...people.map(actor => ({Id: actor.Id, way: Math.abs(actor.X - x)})),
      ...at === null ? [] : world.Corpses.filter(corpse => !corpse.Hostile && Math.abs(corpse.At - at) < 1)
        .map(corpse => ({Id: corpse.SurvivorId, way: Math.abs(corpse.X - x)})),
      ...[...boxes, ...at === null ? [] : gone].map(box => ({Id: box.Id, way: wayTo(box, x)}))].filter(({way}) => way <= reach)
      .sort((a, b) => a.way - b.way).map(entry => entry.Id);
    const there = new Set([...people, ...boxes].map(({Id}) => Id));
    const active = [];
    const around = {};
    const spitters = new Map();
    for (const chunk of world.Hostiles) {
      const {Ids, X, Bits, Strikes} = chunk;
      book.shaken(chunk);
      Ids.forEach((id, index) => {
        if (kinds[Bits[index] >> 3 & 7] === 'spitter') spitters.set(id, {X: X[index] * 10,
          From: Math.max(now, ...Strikes.filter(([own]) => own === index).map(([, , until]) => until))});
      });
      for (const strike of Strikes) {
        const [index, since, , aim] = strike;
        const Id = Ids[index];
        const key = Id + ' ' + since;
        if (aim !== null) {
          book.show(Id, since, null);
          // It can walk on while the strike still runs, so only the first record tells from where it spat.
          if (kinds[Bits[index] >> 3 & 7] === 'spitter' && !told.fired.has(key)) told.fired.set(key,
            {Since: since, X: X[index] * 10});
          continue;
        }
        if (!told.strikes.has(key)) {
          const own = known.get(Id)?.TargetId;
          const met = inReach(X[index] * 10, reachOf(Id) + ReachSlack, since);
          told.strikes.set(key, {Id, Since: since, Targets: met.includes(own)
            ? [own, ...met.filter(target => target !== own)] : met});
        }
        const entry = told.strikes.get(key);
        const fact = book.fact(Id, since);
        if (fact) entry.Targets = [fact.TargetId];
        const {Targets} = entry;
        // Whether it keeps its place now is a question of this record, so a later cancel does not count here.
        const lands = landingOf(chunk, index, since);
        book.show(Id, since, lands);
        if (now < readyAt(Id, strike, lands) && Targets.length && Targets.every(target => there.has(target))) active.push({Id, Targets});
      }
    }
    for (const [id, last] of ready) if (!spitters.has(id) && last.From < now) told.lost.push({...last, Until: now});
    ready = spitters;
    const alive = new Set(world.Hostiles.flatMap(({Ids}) => Ids));
    const fallen = new Map(world.Bodies.flatMap(({Ids, X, Died}) => Ids.map((id, index) => [id,
      {fell: X[index] * 10, Until: Died[index]}])));
    for (const {Id, X, From, reached} of fighters.filter(fighter => !alive.has(fighter.Id))) {
      const {fell, Until} = fallen.get(Id) ?? {fell: X, Until: now};
      // The blow in the air of a zombie that died before it landed hurts nobody.
      book.gone(Id, Until);
      // Its victims can have come to it in the gap as well, so the places of both records count.
      const met = [X, fell].flatMap(x => [...reached(x), ...inReach(x, reachOf(Id) + ReachSlack)]);
      if (From < Until) told.unseen.push({Id, From, Until, Targets: [...new Set(met)]});
    }
    // The next strike of a zombie hurts only after its wind-up.
    fighters = world.Hostiles.flatMap(chunk => chunk.Ids.map((Id, index) => ({Id, X: chunk.X[index] * 10,
      From: Math.max(now, ...chunk.Strikes.filter(([own]) => own === index).map(strike => readyAt(Id, strike,
        landingOf(chunk, index, strike[1])))) + windUps[chunk.Bits[index] >> 3 & 7],
      reached: x => inReach(x, reachOf(Id) + ReachSlack)})));
    // Everybody who strikes, and everybody whose fists or blade reach somebody: he could strike him, whether a place is
    // free or not. A zombie stops as soon as it has the reach, and its row gives that place rounded, so half a step is
    // allowed. A zombie that shoots or spits comes no nearer to strike.
    if (active.length) for (const chunk of world.Hostiles) {
      const {Ids, X, Bits} = chunk;
      Ids.forEach((id, index) => {
        const strike = active.find(({Id}) => Id === id);
        if (!strike && helpless(chunk, index, now)) return;
        if (['archer', 'spitter'].includes(kinds[Bits[index] >> 3 & 7]) && !strike) return;
        for (const target of strike?.Targets ?? inReach(X[index] * 10, reachOf(id) + HalfStep)) (around[target] ??= []).push(id);
      });
    }
    const text = JSON.stringify([active, around]);
    if (active.length && text === shown) told.contacts.at(-1).Until = now;
    else if (active.length) told.contacts.push({Elapsed: now, Until: now, strikes: active, around});
    shown = text;
    for (const spit of world.Spits) told.spits.add(String(spit.Id));
    for (const {Id, X, At, Type, Kind, TargetId} of world.Impacts) {
      const end = {Id: String(Id), X, At, Type, Kind, TargetId: TargetId ?? Kind};
      told.impacts.set(endKey(end), end);
    }
    for (const {Ids, X, Bits, Died} of world.Bodies) {
      Ids.forEach((id, index) => {
        if (dead.has(id)) return;
        dead.add(id);
        if (kinds[Bits[index] >> 3 & 7] === 'bloater') told.bursts.push({Id: id, X: X[index] * 10, At: Died[index]});
      });
    }
    told.effects.push({Elapsed: now, Effect: row.campaign.Effect, Spits: world.Spits.length});
    told.places.push({at: now, people: people.map(({Id, X, Movement, StrikeAt}) => ({Id, X, Movement, StrikeAt})),
      sites: world.Sites.filter(site => site.Health !== null).map(({Id, Health}) => ({Id, Health}))});
    told.trips.push({at: now, Ids: world.People.filter(({Activity, TargetId}) => Activity === 'Hauling'
      && TargetId !== 'foundation.stash').map(({Id}) => Id)});
    return undefined;
  });
  return {read: () => {
    pull();
    book.learn();
    for (const entry of told.strikes.values()) {
      const fact = book.fact(entry.Id, entry.Since);
      if (fact) entry.Targets = [fact.TargetId];
      entry.Lands = book.landing(entry.Id, entry.Since);
    }
    return told;
  }, stop: pull.stop};
}

// The spits that flew. One at a target close by starts and ends within one step, so no record shows it in the air. Then
// the shot of a spitter shows its flight: it began just before the impact, as far away as a spit gets in this time.
// Each shot explains one spit. The spits that a record shows take their shots first, so a second spit of the same shot
// finds none. A spitter that died between two records can have spat once more in that gap, and no record shows it.
function flownSpits({spits, fired, lost = [], impacts}, content) {
  const {speedUnitsPerSecond: speed} = content.combat.projectiles.find(entry => entry.projectileId === 'spit');
  const flown = new Set(spits);
  const shots = [...fired.values()].sort((a, b) => a.Since - b.Since);
  const takeShot = ({X, At}, longest) => {
    const shot = shots.findIndex(({Since, X: from}) => At >= Since && At - Since <= longest
      && Math.abs(Math.abs(X - from) - speed * (At - Since)) <= SubunitsPerUnit);
    if (shot >= 0) shots.splice(shot, 1);
    return shot >= 0;
  };
  const ends = [...new Map([...impacts.values()].filter(({Type}) => Type === 'Spit').map(end => [end.Id, end]))
    .values()];
  for (const end of ends.filter(({Id}) => spits.has(Id))) takeShot(end, Infinity);
  const gaps = [...lost];
  const takeGap = ({X, At}) => {
    const gap = gaps.findIndex(({From, Until, X: from}) => {
      const since = At - Math.abs(X - from) / speed;
      return since >= From && since <= Until;
    });
    if (gap >= 0) gaps.splice(gap, 1);
    return gap >= 0;
  };
  for (const end of ends) if (!flown.has(end.Id) && (takeShot(end, NearStepMs) || takeGap(end))) flown.add(end.Id);
  return [...flown];
}

// The most that strikes and impacts can have taken from a target in a span of host time. A strike hurts when it lands,
// with the weapons that the zombie carries, or with its fists. An arrow that hits a survivor comes from a zombie. A
// zombie that died between two records can have struck once more in that gap, and no record shows it.
function hitsOn(content, told, zombies, id, from, to) {
  const {attacks} = content.combat;
  const kindOf = zombie => content.zombies.archetypes.find(entry => entry.archetypeId === zombie.Archetype);
  const strongest = Math.max(...content.zombies.archetypes.map(entry => entry.weaponDamageMultiplier));
  const damageOf = item => attacks.find(attack => attack.itemRef === item)?.damage ?? 0;
  const shots = [...told.impacts.values()].filter(entry => entry.TargetId === id && entry.At > from && entry.At <= to)
    .reduce((sum, entry) => sum + (entry.Type === 'Spit' ? attacks.find(attack => attack.projectile === 'spit').damage
      : damageOf(bow)) * strongest, 0);
  const blows = [...[...told.strikes.values()].filter(({Lands}) => Lands !== null && Lands > from && Lands <= to),
    ...(told.unseen ?? []).filter(({From, Until}) => Until > from && From < to)];
  return shots + blows.filter(({Targets}) => Targets.includes(id)).reduce((sum, entry) => {
    const zombie = zombies.get(entry.Id);
    return sum + zombie.Items.reduce((all, item) => all + damageOf(item.Definition), kindOf(zombie).unarmedDamage)
      * strongest;
  }, 0);
}

// How much of a gain of health is explained: a rest in safety, or one meal, which can be a little less after a hit of
// the same moment or at full health. A survivor can take food from the stash and eat it between two rows, so its items
// do not show each meal. A gain that no meal of the food table gives is not explained.
function healedBy(gain, {rest, raw, meals, full}) {
  if (gain <= rest + Rounding) return gain;
  const meal = meals.some(health => gain <= health + rest + Rounding && (full || gain >= health - raw - Rounding));
  return meal ? gain : rest;
}

// The two groups around a burst for `acidEffect`: from the last audit row before it to the last one of its stain. Who
// was within 3 u of the burst at any time of the stain is exposed, everybody else is the control group. A loss counts
// as explained only as far as a hit of the same moment can cause it: a blow, a spit or an arrow for health, a hit or
// an own strike for the condition of an item. A gain is explained by rest or food. `speeds` gives the walking speed
// before and in the stain, if measured.
function acidSample(content, rows, told, burst, speeds = {}) {
  const until = burst.At + effectLife.Stains;
  const span = rows.filter((row, index) => row.Elapsed <= until && (rows[index + 1]?.Elapsed ?? Infinity) >= burst.At);
  // The first audit row can lie between two records. Then the places begin with the record before it.
  const opening = told.places.findLastIndex(row => row.at <= span[0].Elapsed);
  const places = told.places.slice(Math.max(0, opening)).filter(row => row.at <= until);
  const zombies = new Map(rows.flatMap(row => row.Zombies.map(zombie => [zombie.Id, zombie])));
  const inside = new Set(places.filter(row => row.at >= burst.At).flatMap(row => row.people
    .filter(person => Math.abs(person.X - burst.X) <= splashReach).map(person => person.Id)));
  const placeOf = (id, at) => places.findLast(row => row.at <= at && row.people.some(person => person.Id === id))
    ?.people.find(person => person.Id === id).X;
  const series = new Map();
  for (const {Id} of span[0].People) {
    series.set(Id, span.map(row => ({at: row.Elapsed, row: row.People.find(person => person.Id === Id)}))
      .map(({at, row}) => ({at, Health: row?.Health ?? 0, Items: row?.Items ?? [], X: placeOf(Id, at)})));
  }
  for (const {Id} of places[0].sites) {
    const box = boxOf(content, Id);
    if (wayTo(box, burst.X) <= splashReach) inside.add(Id);
    series.set(Id, places.map(row => ({at: row.at, Health: row.sites.find(site => site.Id === Id)?.Health ?? 0,
      Items: [], X: (box.left + box.right) / 2})));
  }
  // Every own strike by its moment. The first record that shows one can come after the audit row with its wear.
  const struck = new Map();
  for (const {Id, StrikeAt} of told.places.flatMap(row => row.people)) {
    if (StrikeAt !== null) struck.set(Id, (struck.get(Id) ?? new Set()).add(StrikeAt));
  }
  const armor = new Map(content.combat.armor.map(piece => [piece.itemRef, piece.rawDamageWearFraction]));
  const meals = content.food.food.map(food => food.health);
  const groups = {exposed: {before: [], after: []}, control: {before: [], after: []}};
  const explained = [];
  for (const [Id, points] of series) {
    if (points[0].Health <= 0) continue;
    const cause = {Id, Health: 0, Wear: 0};
    const condition = points[0].Items.reduce((sum, item) => sum + (item.Durability ?? 0), 0);
    let worn = 0;
    for (const [index, point] of points.slice(1).entries()) {
      const last = points[index];
      const raw = hitsOn(content, told, zombies, Id, last.at, point.at);
      const lostHealth = last.Health - point.Health;
      const rest = (point.at - last.at) / 1000 * content.survivors.safeHealthRegenerationPerSecond;
      cause.Health += lostHealth > 0 ? Math.min(lostHealth, raw)
        : -healedBy(-lostHealth, {rest, raw, meals, full: point.Health >= content.survivors.maximumHealth});
      if (point.Health <= 0) break;
      const lost = point.Items.reduce((sum, item) => sum + ((last.Items.find(entry => entry.Id === item.Id)
        ?.Durability ?? item.Durability) - item.Durability), 0);
      const strikes = [...struck.get(Id) ?? []].filter(at => at > last.at && at <= point.at).length;
      worn += lost;
      // Each piece of armor wears by its own share of the same hit.
      const share = last.Items.reduce((sum, item) => sum + (armor.get(item.Definition) ?? 0), 0);
      cause.Wear += Math.min(lost, strikes * 2 + raw * share);
    }
    const fell = points.findIndex(point => point.Health <= 0);
    const end = points.at(fell);
    const structure = !Id.startsWith('survivor-');
    const member = (point, Durability, Speed) => ({Id, Health: point.Health, Status: point.Health <= 0 ? 'dead'
      : structure ? 'standing' : 'living', X: point.X ?? points[0].X, Speed, Durability,
      Collides: point.Health > 0});
    const group = groups[inside.has(Id) ? 'exposed' : 'control'];
    group.before.push(member(points[0], condition, speeds[Id]?.before ?? null));
    group.after.push(member(end, condition - worn, speeds[Id]?.after ?? null));
    if (cause.Health !== 0 || cause.Wear > 0) explained.push(cause);
  }
  return {...groups, explained};
}

// How fast the player walked beside a stain and in it, from the complete records of one walk through it.
const LeastStainMs = 500;
function speedsAt(told, id, burst, from) {
  const walked = told.places.filter(row => row.at >= from && row.at <= burst.At + effectLife.Stains)
    .map(row => ({at: row.at, ...row.people.find(person => person.Id === id)}));
  const mean = inside => {
    let [way, ms] = [0, 0];
    for (const [index, point] of walked.slice(1).entries()) {
      const last = walked[index];
      const there = [last, point].every(({X, Movement}) => Movement !== 'idle' && Movement === point.Movement
        && Math.abs(X - burst.X) <= splashReach === inside);
      if (!there) continue;
      way += Math.abs(point.X - last.X);
      ms += point.at - last.at;
    }
    return ms < LeastStainMs ? null : way / ms;
  };
  return {[id]: {before: mean(false), after: mean(true)}};
}

// Host time up to a target. While a zombie lives, a wave is open or an edge is near, the time goes in near steps, so
// people and zombies choose and strike as in a real run. A quiet day goes in far steps. `close` is the size of a step
// while a zombie is near the walls: a warrior meets and kills a zombie within one longer step, and no record shows it.
const CloseX = 45_000;

async function fightTo(state, host, target, edges = [], options = {}) {
  const {near = NearStepMs, close = near} = options;
  for (;;) {
    const row = await freshAudit(state, host);
    const now = reading(host).now;
    if (now >= target) return row;
    const busy = row.Zombies.length > 0 || row.Waves.some(wave => wave.ReadyAt <= now + FarStepMs);
    const most = row.Zombies.some(zombie => Math.abs(zombie.X) < CloseX) ? close : near;
    const size = nextStep(now, target, campaignEdges(row, edges).filter(edge => edges.includes(edge) || busy),
      {near: most, far: busy ? most : FarStepMs});
    await pass(state, host, size, busy ? 'fight' : 'quiet');
  }
}

// The judged trail of each zombie of a wave: its places from the audit with the nearest defender at that time, and the
// moment from the public records at which it first stood beside a person. The audit is too coarse for that moment.
function trailsOf(rows, wave, guards, contacts) {
  const zombies = new Map();
  let index = 0;
  for (const row of rows) {
    while (index + 1 < guards.length && guards[index + 1].at <= row.Elapsed) index++;
    for (const {Id, Archetype, WaveId, X, Pushed, Hits, Health} of row.Zombies) {
      if (WaveId !== wave) continue;
      const Guard = nearestTo(guards[index].places, X);
      if (!zombies.has(Id)) zombies.set(Id, {Id, Archetype, trail: []});
      zombies.get(Id).trail.push({Elapsed: row.Elapsed, X, Pushed, Hits, Health, Guard});
    }
  }
  for (const [id, zombie] of zombies) {
    const met = contacts.get(id);
    if (!met) continue;
    const at = zombie.trail.findLastIndex(point => point.Elapsed <= met.Elapsed);
    if (at >= 0) zombie.trail.splice(at + 1, 0, {...met, Pushed: null, Health: zombie.trail[at].Health});
  }
  return [...zombies.values()];
}

const SpawnBehind = 2000;
const WallFace = 28_000;

// One wave on its way to the camp, ready for `waveWalks`. Harm counts at the main building, on the side of the wave
// and to its own zombies.
function walkOf(content, rows, wave, told) {
  const zombies = trailsOf(rows, wave.Id, told.guards(), told.contacts());
  const own = new Set(zombies.map(zombie => zombie.Id));
  const {X} = portalOf(rows.at(-1), wave.SourceId);
  const side = Math.sign(X);
  const speeds = Object.fromEntries(content.zombies.archetypes.map(entry => [entry.archetypeId,
    entry.walkSpeedUnitsPerSecond]));
  const pushMost = content.combat.impact.pushMaximumUnits * SubunitsPerUnit;
  return {wave: wave.Id, spawnX: X + side * SpawnBehind, faceX: side * WallFace, pushMost, speeds, zombies,
    harm: told.harm().filter(({Subject}) => own.has(Subject) || Subject === 'main'
      || Subject.startsWith(side < 0 ? 'left.' : 'right.'))};
}

// The night of a day as `nightWaves` reads it, from the audit rows of the run.
function nightOf(content, rows, day, expected) {
  const cycle = (content.time.daylightSeconds + content.time.nightSeconds) * 1000;
  const nightfall = (day - 1) * cycle + content.time.daylightSeconds * 1000;
  const near = rows.filter(row => row.Elapsed >= nightfall - 60_000 && row.Elapsed <= nightfall + 300_000);
  return {day, firstNight: content.time.firstScheduledNight, nightfall, from: near[0]?.Elapsed,
    to: near.at(-1)?.Elapsed, expected, waves: wavesOf(near),
    portals: near[0]?.Portals.map(({Id, X}) => ({Id, X, DestroyedAt: portalOf(rows.at(-1), Id).DestroyedAt}))};
}

// The last fight must be over for the ears too: danger music leaves only after some calm seconds.
async function calm(state, peer) {
  await seen(state, peer, row => row.sounds?.Piece && row.sounds.Piece !== 'music.tension', peer.role
    + ' hears no danger music');
}

// The newest record as the state before an event, with an open span of everything after it.
function silence(state, peer) {
  const {row} = reading(peer);
  const news = newsSince(row);
  return {before: quietRow(row), span: quietSpan(state, peer, row, entry => ({...quietRow(entry),
    threat: threatened(entry), news: news(entry)}))};
}

// ---------------------------------------------------------------------------------------------------------------
// Cases.

// The evidence of a row: its observations, the logs of the process and the audit file.
const campaignEvidence = (state, id, peer, observations) => [...native.helpers.evidence(state, id, [peer],
  {...observations, steps: allSteps(state)}), path.join(peer.directory, auditFile)];

// Six zombies of the first stage within 90 s from each source.
function firstStage(content) {
  const [stage] = content.progression.stages;
  return {Count: stage.regularPerPortal, Stage: stage.stageId,
    WindowMs: content.progression.regular.releaseSeconds * 1000};
}

// A shambler of the second portal needs about 100 s to the place where the warriors meet it, one of the
// first about 40 s.
const CrowdLeadMs = 70_000;

// The zombies of the row before a dawn that left through a living portal before the row after it. Such a zombie was
// near enough to reach the portal in this time, and it left no body. In a long gap every zombie could be near enough, so
// both rows must be close together. Measured: 911 ms.
const HomeGapMs = 3000;
function wentHome(content, before, after, dead) {
  const gap = after.Elapsed - before.Elapsed;
  if (gap > HomeGapMs) throw new Error('CAMPAIGN_HOME_GAP ' + gap + ' ms between the rows around the dawn');
  const speeds = Object.fromEntries(content.zombies.archetypes.map(entry => [entry.archetypeId,
    entry.walkSpeedUnitsPerSecond]));
  const reach = zombie => speeds[zombie.Archetype] * gap + PlaceSlack;
  return before.Zombies.filter(zombie => !dead.includes(zombie.Id)
    && !after.Zombies.some(entry => entry.Id === zombie.Id)
    && after.Portals.some(portal => portal.DestroyedAt === null && Math.abs(portal.X - zombie.X) <= reach(zombie)))
    .map(zombie => zombie.Id);
}

async function nights(state) {
  const {peer, first: opening} = await enterCampaign(state, 'solo', 'camp-siege');
  const content = campaignContent(state.root);
  const [Day, Night] = [content.time.daylightSeconds * 1000, content.time.nightSeconds * 1000];
  const dawnOf = day => (day - 1) * (Day + Night);
  const expected = firstStage(content);
  const told = chronicle(state, peer, newest(peer), content);
  const edges = clockEdges(content, dawnOf(4));
  // The clock line, the sky and the public clock say the same.
  const shown = async (day, night, stage, label) => {
    const row = await sample(state, peer,
      entry => entry.campClock?.Day === day && entry.campClock.Night === night, label);
    assert.deepEqual([row.campClock.Stage, row.campaign.Sky.Body, reading.of(row).world.Clock.Stage],
      [stage, night ? 'moon' : 'sun', stage], label);
    return {at: reading.of(row).now, text: row.campClock.Text};
  };
  const camped = await moreDefenders(state, peer, 16, [meleeRole]);
  await withdraw(state, peer, 1);
  const gatherer = await recruitOne(state, peer, content);
  await assignJob(state, peer, content, gatherer, gathererRole);
  // A quiet day goes in steps of minutes, and a walk goes past its plant in one of them. So the gatherer takes
  // something before the first long step.
  const full = content.map.plants.map(({id, dawnStock}) => ({Id: id, Stock: dawnStock}));
  await settle(state, peer, 'the gatherer takes something from a plant', ({world}) => full.some(({Id, Stock}) =>
    world.Plants.find(plant => plant.Id === Id)?.Stock < Stock), 60_000, 500);

  await fightTo(state, peer, Day + 1000, edges);
  const looks = [await shown(1, true, 0, 'night 1')];
  await fightTo(state, peer, dawnOf(2) - 1000, edges);
  const wild = reading(peer).world.Wildlife.map(entry => entry.Id);
  await fightTo(state, peer, dawnOf(2) + 10_500, edges);
  looks.push(await shown(2, false, 0, 'dawn of day 2'));
  requireRule('nightWaves', nightWaves(nightOf(content, auditRows(peer), 1, expected)));
  requireRule('dawnOnce', dawnOnce({until: reading(peer).now, events: told.events(), days: [{Day: 2, At: dawnOf(2)}]}));
  const morning = reading(peer).world;
  const plants = {dawn: dawnOf(2), full,
    rows: told.plants().filter(row => row.Elapsed <= dawnOf(2) + 10_500)};
  requireRule('plantsRefilled', plantsRefilled(plants));
  assert(morning.Wildlife.some(entry => !wild.includes(entry.Id)), 'the dawn brings wildlife');
  assert(morning.Wildlife.length <= content.run.livingWildlifeCap, 'wildlife stays below its limit');

  // One zombie each 15 s dies by arrows before it meets anybody. So the defenders of the second portals come at the
  // same time as the first zombies of the night, and the archers have more than one target.
  const N = dawnOf(2) + Day;
  await fightTo(state, peer, N - CrowdLeadMs, [...edges, N - CrowdLeadMs]);
  for (const id of ['left.portal.2', 'right.portal.2']) {
    const {audit: row} = await portalHit(state, peer, id, 1);
    requireTime(waveOf(row, 'wave.defense.' + id + '.1')?.TriggeredAt ?? null, N - CrowdLeadMs, N - CrowdLeadMs + 3000,
      'the hit on ' + id);
  }
  await fightTo(state, peer, N + 92_000, edges, {near: 500, close: 150});
  looks.push(await shown(2, true, 0, 'night 2'));
  const evening = auditRows(peer);
  const second = nightOf(content, evening, 2, expected);
  requireRule('nightWaves', nightWaves(second));
  const regular = second.waves.filter(wave => wave.Kind === 'Regular');
  const spawns = spawnsOf(evening);
  for (const wave of regular) requireRule('releaseSpan', releaseSpan({wave, spawns}));
  const walks = regular.map(wave => walkOf(content, evening, wave, told));
  for (const walked of walks) requireRule('waveWalks', waveWalks(walked));

  const dawn = dawnOf(4);
  const hitAt = dawn - 6000;
  await fightTo(state, peer, dawn - Night + 92_000, edges);
  requireRule('nightWaves', nightWaves(nightOf(content, auditRows(peer), 3, expected)));
  // Reading the audit takes host time too, so the last step ends just before the hit and nothing is read between them.
  await fightTo(state, peer, hitAt - 2000, [...edges, hitAt]);
  await pass(state, peer, hitAt - 100 - reading(peer).now, 'until the hit');
  const provoked = await portalHit(state, peer, 'left.portal.1', 1);
  const defense = waveOf(provoked.audit, 'wave.defense.left.portal.1.1');
  requireTime(defense?.TriggeredAt ?? null, hitAt - 300, hitAt + 300, 'the hit before the dawn');
  assert.deepEqual([defense.Inputs.Count, defense.Inputs.Stage, defense.ReadyAt], [6, 0, defense.TriggeredAt + 2000],
    'the defense of the old stage');
  await fightTo(state, peer, dawn + 15_000, [...edges, dawn + 1], {near: 300});
  looks.push(await shown(4, false, 1, 'dawn of day 4'));

  const rows = auditRows(peer);
  const called = spawnsOf(rows).filter(spawn => spawn.WaveId === defense.Id);
  const released = wavesOf(rows).find(wave => wave.Id === defense.Id);
  assert.deepEqual(released.Inputs, defense.Inputs, 'the waiting wave keeps its stage and quality');
  requireRule('releaseSpan', releaseSpan({wave: released, spawns: called}));
  const [old, young] = [called.filter(spawn => spawn.At < dawn), called.filter(spawn => spawn.At >= dawn)];
  assert(old.length >= 2 && young.length >= 2,
    'spawns on both sides of the dawn: ' + old.length + ' and ' + young.length);
  const [before, after] = [rows.findLast(row => row.Elapsed < dawn), rows.find(row => row.Elapsed >= dawn)];
  if (!before.Zombies.length) throw new Error('CAMPAIGN_NO_LIVING_ZOMBIE at ' + before.Elapsed);
  const living = row => row.Zombies.map(({Id, Archetype, Maximum, Health, Items}) => ({Id, Archetype, Maximum, Health,
    Items}));
  // A runner that came just before the dawn stands beside its portal, so it can be home before the next row.
  const home = wentHome(content, before, after, told.dead());
  const stayed = {...before, Zombies: before.Zombies.filter(zombie => !home.includes(zombie.Id))};
  if (!stayed.Zombies.length) throw new Error('CAMPAIGN_NO_LIVING_ZOMBIE at ' + before.Elapsed);
  const change = {runs: [{players: 1, secret: after.Secret, waves: wavesOf(rows).map(({Id, Inputs}) => ({Id, Count:
    Inputs.Count, Stage: Inputs.Stage, Weights: Inputs.Weights, Quality: Inputs.Quality}))}],
  stage: {from: 0, to: 1, before: living(stayed), after: living(after), damage: {}}};
  requireRule('difficulty', rules.difficulty(change));
  const events = told.events();
  told.stop();
  requireRule('dawnOnce', dawnOnce({until: reading(peer).now, events,
    days: [2, 3, 4].map(day => ({Day: day, At: dawnOf(day)}))}));
  const end = requireTime(reading(peer).now, dawn, dawn + 20_000, 'the end');
  return campaignEvidence(state, 'campaign.headless.nights', peer, {first: opening.frame, camped, looks, second, walks,
    plants: {...plants, rows: plants.rows.slice(-3)}, defense: released, spawns: called,
    compared: {before: before.Elapsed, after: after.Elapsed, home}, change,
    events, end});
}

async function sources(state) {
  const {peer, first: opening} = await enterCampaign(state, 'solo', 'camp-siege');
  const content = campaignContent(state.root);
  const [Day, Night] = [content.time.daylightSeconds * 1000, content.time.nightSeconds * 1000];
  const N = 2 * Day + Night;
  const dawn = N + Night;
  const edges = clockEdges(content, dawn);
  const [one, two, three, right] = ['left.portal.1', 'left.portal.2', 'left.portal.3', 'right.portal.1'];
  const retaliation = (destroyed, source) => 'wave.retaliation.' + destroyed + '.' + source;
  const defense = number => 'wave.defense.' + right + '.' + number;
  const camped = await moreDefenders(state, peer, 16);

  await fightTo(state, peer, N - 100_000, [...edges, N - 100_000]);
  const blow = await portalHit(state, peer, one, lethal);
  requireTime(portalOf(blow.audit, one).DestroyedAt, N - 100_000, N - 95_000, 'the first destruction');
  assert.deepEqual(blow.audit.Waves.map(wave => wave.Id), [retaliation(one, two), retaliation(one, right)]);

  await fightTo(state, peer, N + 20_000, edges);
  const midnight = await portalHit(state, peer, two, lethal);
  const T = requireTime(portalOf(midnight.audit, two).DestroyedAt, N + 20_000, N + 25_000, 'the second destruction');
  const cut = 'wave.regular.2.' + two;
  const last = auditRows(peer).findLast(row => waveOf(row, cut));
  assert(waveOf(last, cut).Released >= 1 && waveOf(last, cut).Released < 6, 'the portal falls while it releases');
  assert.equal(waveOf(midnight.audit, cut), null, 'the rest of the destroyed source is cancelled');
  assert.deepEqual([three, right].map(source => waveOf(midnight.audit, retaliation(two, source))?.StartedAt),
    [T, null], 'the busy portal lets its retaliation wait');
  const survivors = row => row.Zombies.filter(zombie => zombie.WaveId === cut).map(({Id, Items}) => ({Id, Items}));
  assert(survivors(last).length > 0, 'a zombie of the destroyed source lives');
  assert.deepEqual(survivors(midnight.audit), survivors(last), 'the living zombies stay as they are');

  await fightTo(state, peer, N + 40_000, edges);
  const provoked = await portalHit(state, peer, right, 1);
  const waiting = waveOf(provoked.audit, defense(1));
  requireTime(waiting?.TriggeredAt ?? null, N + 40_000, N + 45_000, 'the hit on the busy portal');
  assert.equal(waiting.StartedAt, null, 'the busy portal lets its defense wait');
  await fightTo(state, peer, N + 101_000, edges);
  const waves = wavesOf(auditRows(peer));
  requireRule('waveOrder', waveOrder(waves.filter(wave => wave.SourceId === right)));
  assert.deepEqual([defense(1), retaliation(two, right)].map(id => waves.find(wave => wave.Id === id).StartedAt),
    [N + 90_000, N + 100_000], 'the free moments');

  await fightTo(state, peer, dawn - 5000, [...edges, dawn - 5000]);
  const late = await portalHit(state, peer, right, 1);
  requireTime(waveOf(late.audit, defense(2))?.TriggeredAt ?? null, dawn - 5000, dawn - 4000, 'the hit before the dawn');
  await fightTo(state, peer, dawn + 15_000, edges, {near: 500});

  const rows = auditRows(peer);
  const night = nightOf(content, rows, 2, firstStage(content));
  requireRule('nightWaves', nightWaves(night));
  const all = wavesOf(rows);
  const spawns = spawnsOf(rows);
  assert.equal(spawns.filter(spawn => spawn.WaveId === cut).length, waveOf(last, cut).Released, 'the rest never came');
  for (const id of ['wave.regular.2.' + right, defense(1), retaliation(two, right), defense(2)]) {
    requireRule('releaseSpan', releaseSpan({wave: all.find(wave => wave.Id === id), spawns}));
  }
  const morning = rows.find(row => row.Elapsed >= dawn);
  assert.deepEqual(morning.Waves.map(wave => wave.Id), [defense(2)], 'only the defense goes on after the dawn');
  const ofMorning = spawns.filter(spawn => spawn.WaveId === defense(2) && spawn.At >= dawn);
  assert(ofMorning.length >= 2, 'it spawns after the dawn');
  const end = requireTime(reading(peer).now, dawn, dawn + 20_000, 'the end');
  return campaignEvidence(state, 'campaign.headless.sources', peer, {first: opening.frame, camped, night,
    destroyed: rows.at(-1).Portals.filter(portal => portal.DestroyedAt !== null), cut: survivors(last), waves: all,
    spawns, end});
}

// A second run in which the player waits for the defenders that his hit calls. He stands so far away that all six are
// outside before the first one reaches him. Then he walks between them, so they come from both sides, and more stand
// around him than may strike him. The row watches until one of them has waited there for a second while three strike:
// in a game without the limit it would strike at once. With a bow and blades the first ones can kill him before that.
// Then they have gathered at his body and come to the camp close together. The next survivor puts on the armor and walks into their middle, so
// they all reach him in the same moment. An archer stops 11 u away, so it does not help to wait for them.
async function crowdAround(state) {
  const {peer} = await enterCampaign(state, 'solo', 'camp');
  const content = campaignContent(state.root);
  const portal = 'right.portal.1';
  await walk(state, peer, 85_000, 'the place in front of the portal');
  const {Id} = reading(peer).brief.Survivor;
  const combat = combatSpan(state, peer, newest(peer), content);
  const {audit: row} = await portalHit(state, peer, portal, 10);
  const called = row.Waves[0].TriggeredAt;
  await waitAudit(state, peer, entry => entry.Waves[0]?.Released === entry.Waves[0]?.Inputs.Count, 'all six are outside',
    {near: 250});
  const places = () => reading(peer).world.Hostiles.flatMap(chunk => chunk.X.map(x => x * 10)).sort((a, b) => a - b);
  const middle = () => places()[Math.floor((places().length - 1) / 2)];
  const between = () => walk(state, peer, 100_000, 'between the defenders', ({brief}) => !brief.Survivor
    || brief.Survivor.X >= middle(), {near: 100});
  await between();
  let next = null;
  while (!limitHolds(combat.read().contacts)) {
    requireTime(reading(peer).now, called, called + 60_000, 'a zombie that has to wait at the player');
    if (reading(peer).brief.Survivor) {
      await watchTo(state, peer, reading(peer).now + 100, {near: 100});
      continue;
    }
    // In a game without the limit nobody waits, and the judge can name the fourth striker.
    if (next) requireRule('contactLimits', contactLimits({needs: 'survivor', rows: combat.read().contacts}));
    if (next) throw new Error('CAMPAIGN_CROWD ' + Id + ' and ' + next + ' died before a zombie had to wait at one of them');
    await pass(state, peer, 1000, 'the respawn delay');
    await seen(state, peer, entry => entry.spectator?.CanRespawn, 'Respawn is offered');
    await camp.helpers.activate(state, peer, 'SpectatorCard/Respawn');
    await seen(state, peer, entry => entry.survivors?.Brief?.Survivor, 'the next survivor');
    next = reading(peer).brief.Survivor.Id;
    await toMain(state, peer);
    await equip(state, peer, 'IT-20', 'body-armor');
    await equip(state, peer, 'IT-18', 'headwear');
    await between();
  }
  const {contacts} = combat.read();
  combat.stop();
  requireRule('contactLimits', contactLimits({needs: 'survivor', rows: contacts}));
  return {called, next, wait: longestWait(contacts), records: contacts.length, end: requireTime(reading(peer).now, 0,
    120_000, 'the end of the second run')};
}

async function defenders(state) {
  const {peer, first: opening} = await enterCampaign(state, 'solo', 'camp');
  const portal = 'right.portal.1';
  const waveId = 'wave.defense.' + portal + '.';
  const near = {near: 500, watch: true};
  await walk(state, peer, 76_000, 'the first right portal');
  await sample(state, peer, row => reading.of(row).world.Portals.some(entry => entry.Id === portal),
    'the explored portal is public');
  const arrived = reading(peer).now;
  await watchTo(state, peer, arrived + 5000);
  const calm = await freshAudit(state, peer);
  assert.deepEqual(calm.Waves, [], 'nearness calls nobody');
  const refused = await portalHit(state, peer, portal, 0, 'InvalidAction');
  await pass(state, peer, 1000, 'after a hit without damage');
  const unhurt = await freshAudit(state, peer);
  assert.deepEqual([unhurt.Waves, portalOf(unhurt, portal).Health, portalOf(unhurt, portal).LastDefenseAt,
    unhurt.NextTrigger], [[], 2500, null, calm.NextTrigger], 'a hit without damage changes nothing');

  const quiet = silence(state, peer);
  const hit = await portalHit(state, peer, portal, 10);
  const wave = waveOf(hit.audit, waveId + 1);
  assert(wave, 'the hit calls defenders');
  const T = wave.TriggeredAt;
  assert.deepEqual([hit.audit.Waves.length, wave.Kind, wave.Inputs.Count, wave.Inputs.Stage, wave.ReadyAt - T,
    wave.Inputs.WindowMs, portalOf(hit.audit, portal).Health], [1, 'Defense', 6, 0, 2000, 10_000, 2490], 'the wave');
  const arriving = await waitAudit(state, peer, row => row.Zombies.length > 0, 'the first defender', near);
  const firstSpawnAt = waveOf(arriving, waveId + 1).StartedAt;
  const heard = quiet.span();
  quiet.span.stop();
  assert.equal(firstSpawnAt, T + 2000, 'two silent seconds');
  const cueSubject = {portal, hitAt: T, firstSpawnAt, before: quiet.before, during: heard};
  requireRule('defenderCue', rules.defenderCue(cueSubject));

  await walk(state, peer, 6000, 'home', null, near);
  await watchTo(state, peer, T + 20_500, {near: 500});
  const soon = await portalHit(state, peer, portal, 10);
  requireTime(soon.at, T + 20_000, T + 28_000, 'the hit within the cooldown');
  assert.deepEqual([soon.audit.Waves.filter(entry => entry.Id !== wave.Id), portalOf(soon.audit, portal).Defenses,
    portalOf(soon.audit, portal).Health], [[], 1, 2480], 'a second hit within 30 s calls nobody');
  const spawns = spawnsOf(auditRows(peer));
  const released = waveOf(auditRows(peer).findLast(row => waveOf(row, wave.Id)), wave.Id);
  requireRule('releaseSpan', releaseSpan({wave: released, spawns}));
  await watchTo(state, peer, T + 30_700, {near: 500});
  const again = await portalHit(state, peer, portal, 10);
  const second = waveOf(again.audit, waveId + 2);
  requireTime(second?.TriggeredAt ?? null, T + 30_500, T + 33_000, 'the hit after the cooldown');

  const farther = {};
  for (const [id, count, stage, maximum] of [['left.portal.2', 10, 1, 5000], ['left.portal.3', 14, 2, 8000]]) {
    const {audit: row} = await portalHit(state, peer, id, 1);
    const called = waveOf(row, 'wave.defense.' + id + '.1');
    requireTime(called?.TriggeredAt ?? null, T + 30_500, T + 36_000, 'the hit on ' + id);
    assert.deepEqual([called.Inputs.Count, called.Inputs.Stage, portalOf(row, id).Maximum, portalOf(row, id).Health,
      portalOf(row, 'left.portal.1').DestroyedAt], [count, stage, maximum, maximum - 1, null], id);
    farther[id] = called;
  }
  const end = requireTime(reading(peer).now, T, T + 40_000, 'the last check');
  requireTime(end, 0, 120_000, 'the end');
  await resetRun(state);
  const crowd = await crowdAround(state);
  return campaignEvidence(state, 'campaign.headless.defenders', peer, {first: opening.frame, arrived, T, crowd,
    refused: refused.status, wave: released, spawns, silence: cueSubject, soon: soon.at, second, farther, end});
}

// Only characters within 28 u of the camera have a figure, and one is kept up to 30 u. Beyond that the game moves only
// the legs of everybody up to 48 u, so that his steps are heard. Between the limits the record is not exact enough.
const [FigureFrom, FigureTo, HearFrom, HearTo] = [27_000, 31_000, 47_000, 49_000];
// The step of a zombie ends at about 38 u.
const HeardWay = 38_000;
const walksInHearing = way => way >= FigureTo && way <= HeardWay;
const zombieStep = id => 'zombie.step:' + id;
// `Far` holds everybody alive without a figure for sure or perhaps, with his way to the camera. `Heard` is how many the
// game followed, and `Steps` the zombies whose steps are among the newest sounds.
const heardFar = rows => rows.some(({Far, Steps}) => Far.some(({Id, Way}) => Way >= FigureTo && Steps.includes(Id)));
// The first zombie that came nearer by SilentWay in small steps of the game, while no step of it was among the newest
// sounds. The longest measured way without one was 1,040. A foot that comes down in a longer step of the game
// than SteadyMs makes no sound (RigMotion.Since), so such a zombie, or one that dies earlier, proves nothing.
const [SilentWay, SteadyMs] = [3000, 250];
function silentWalker(rows) {
  const walks = new Map();
  for (const {Elapsed, Far, Steps} of rows) {
    for (const {Id, Way} of Far.filter(({Id}) => Id.startsWith('zombie-'))) {
      const walk = walks.get(Id);
      if (!walk || !walksInHearing(Way) || Steps.includes(Id) || Elapsed - walk.at > SteadyMs) {
        walks.set(Id, {from: Math.min(Way, HeardWay), at: Elapsed});
      } else if (walk.from - Way >= SilentWay) return Id + ' came near without a step at ' + Elapsed;
      else walk.at = Elapsed;
    }
  }
  return null;
}
const farSteps = judge({rows: [{Elapsed: 'number', Heard: 'number', Far: maybeEmpty({Id: 'text', Way: 'number'}),
  Steps: maybeEmpty('text')}]}, ({rows}) => {
  // A long step of the game can bring several into view at once. Each frame builds at least one figure
  // (CrowdBudget.Builds), and the others are followed until their turn.
  let waiting = 0;
  const wrong = first(rows, ({Elapsed, Heard, Far}, index) => {
    const gone = (rows[index - 1]?.Far ?? []).filter(({Id}) => !Far.some(entry => entry.Id === Id)).length;
    waiting = Math.max(0, waiting + gone - 1);
    const least = Far.filter(({Way}) => Way >= FigureTo && Way <= HearFrom).length;
    const most = Far.length + waiting;
    return Heard < least || Heard > most
      ? Heard + ' far characters were followed at ' + Elapsed + ', not ' + least + ' to ' + most : null;
  });
  if (wrong) return wrong;
  return silentWalker(rows) ?? (heardFar(rows) ? null : 'no zombie without a figure was heard');
});
// Follows the zombies of both sides through the ground where they are heard and have no figure, until a step was heard or
// the time is over. Archers can kill one before its first step ends; then the next one counts. A step can also be heard
// while no audit row shows anybody there, so the wait asks for it too. Whether one of them was silent, farSteps says.
// `wait` gives the first audit row that fits, `watch` the next one.
async function followSteps({own, wait, watch, heard, open}) {
  const over = () => heard() || !open();
  const near = ({Zombies}) => Zombies.some(({X}) => walksInHearing(Math.abs(X - own)));
  while (!over()) {
    let row = await wait(entry => over() || near(entry));
    while (!over() && near(row)) row = await watch();
  }
}
// Every carcass on the ground is drawn, and in a layer above the one of a stain (EffectLedger.StainLayer).
const StainLayer = 0;
const carcassLayer = judge({rows: [{Elapsed: 'number', Lying: ['text'], Drawn: maybeEmpty('text')}]}, ({rows}) =>
  first(rows, ({Elapsed, Lying, Drawn}) => {
    const id = Lying.find(name => !(Number(Drawn.find(entry => entry.startsWith(name + ':'))
      ?.match(/:layer-(-?\d+)$/)?.[1]) > StainLayer));
    return id ? id + ' is not drawn in front of a stain at ' + Elapsed : null;
  }));
Object.assign(judges, {
  farSteps: {judge: farSteps, mayBeEmpty: ['rows.Far', 'rows.Steps'], good: {rows: [
    {Elapsed: 1000, Heard: 0, Far: [], Steps: []},
    {Elapsed: 1100, Heard: 1, Far: [{Id: 'zombie-000001', Way: 36_000}, {Id: 'zombie-000002', Way: 48_000}],
      Steps: ['zombie-000001']}]}},
  carcassLayer: {judge: carcassLayer, mayBeEmpty: ['rows.Drawn'], good: {rows: [{Elapsed: 1000,
    Lying: ['carcass.left.wildlife.1.d1.deer.1'], Drawn: ['carcass.left.wildlife.1.d1.deer.1:deer:layer-4']}]}},
});

// What the complete records tell about both, while the picture shows the time of the world.
function pictureSpan(state, peer) {
  const told = {steps: [], carcasses: []};
  const pull = stream(state, peer, newest(peer), row => {
    const {world, now, brief} = reading.of(row);
    const Lying = world.Loot.filter(({Id, Kind}) => Kind === 'Pile' && Id.startsWith('carcass.')).map(({Id}) => Id);
    if (row.campaign.Crowd?.Elapsed !== world.Elapsed) return undefined;
    if (Lying.length) told.carcasses.push({Elapsed: now, Lying, Drawn: row.campArt});
    if (!brief.Survivor) return undefined;
    const Far = [...world.Actors, ...world.Hostiles.flatMap(({Ids, X}) => Ids.map((Id, index) =>
      ({Id, X: X[index] * 10})))].map(({Id, X}) => ({Id, Way: Math.abs(X - brief.Survivor.X)}))
      .filter(({Way}) => Way >= FigureFrom && Way <= HearTo);
    told.steps.push({Elapsed: now, Heard: row.campaign.Crowd.Heard, Far, Steps: Far.map(({Id}) => Id)
      .filter(id => row.sounds.Played.includes(zombieStep(id)))});
    return undefined;
  });
  return {read: () => { pull(); return told; }, stop: pull.stop};
}

async function retaliation(state) {
  const {peer, first: opening} = await enterCampaign(state, 'solo', 'camp-siege');
  const camped = await moreDefenders(state, peer, 16);
  const fallen = fallenSpan(state, peer, newest(peer));
  const id = (destroyed, source) => 'wave.retaliation.' + destroyed + '.' + source;
  const [one, two, three, right] = ['left.portal.1', 'left.portal.2', 'left.portal.3', 'right.portal.1'];

  // Nobody knows the portal when it falls. Whoever asks after the fall takes a leak for his knowledge.
  assert(!reading(peer).world.Portals.some(portal => portal.Id === one), 'nobody knows the first portal');
  const quiet = silence(state, peer);
  const places = placeSpan(state, peer, newest(peer));
  const picture = pictureSpan(state, peer);
  const blow = await portalHit(state, peer, one, lethal);
  const T0 = portalOf(blow.audit, one).DestroyedAt;
  assert.deepEqual(blow.audit.Waves.map(wave => [wave.Id, wave.Kind, wave.ReadyAt, wave.StartedAt, wave.Inputs.Count,
    wave.Inputs.WindowMs]), [two, right].map(source => [id(one, source), 'Retaliation', T0, T0, 6, 60_000]),
  'one wave at the nearest living portal of each side, at once');
  await watchTo(state, peer, T0 + 10_000, {near: 500});
  const heard = quiet.span();
  quiet.span.stop();
  const noticeSubject = {portal: one, known: false, near: false, destroyedAt: T0, until: T0 + 10_000, waves: blow.audit.Waves
    .map(({Id, TriggeredAt, ReadyAt}) => ({Id, TriggeredAt, ReadyAt})), before: quiet.before, during: heard};
  requireRule('retaliationNotice', rules.retaliationNotice(noticeSubject));

  const early = await freshAudit(state, peer);
  const next = await portalHit(state, peer, two, lethal);
  const T1 = requireTime(portalOf(next.audit, two).DestroyedAt, T0 + 10_000, T0 + 15_000, 'the second destruction');
  const cut = waveOf(early, id(one, two));
  assert(cut.Released >= 1 && cut.Released < 6, 'the second portal falls while it releases: ' + cut.Released);
  assert.equal(waveOf(next.audit, cut.Id), null, 'the rest of the destroyed source is cancelled');
  assert.deepEqual([three, right].map(source => waveOf(next.audit, id(two, source))).map(wave => [wave?.ReadyAt,
    wave?.StartedAt]), [[T1, T1], [T1, null]], 'the free source starts at once, the busy one lets it wait');

  await watchTo(state, peer, T0 + 20_500);
  const provoked = await portalHit(state, peer, right, 1);
  const defense = waveOf(provoked.audit, 'wave.defense.' + right + '.1');
  requireTime(defense?.TriggeredAt ?? null, T0 + 20_000, T0 + 40_000, 'the hit on the busy source');
  assert.equal(defense.StartedAt, null, 'the busy source lets the defense wait');

  const before = await freshAudit(state, peer);
  const repeated = await portalHit(state, peer, one, lethal, 'InvalidAction');
  assert.deepEqual([repeated.audit.NextTrigger, repeated.audit.Waves.map(wave => wave.Id)],
    [before.NextTrigger, before.Waves.map(wave => wave.Id)], 'a repeated destruction commits nothing');

  // The first zombie comes into hearing long before it has a figure. Its steps need small steps of the game.
  const own = reading(peer).brief.Survivor.X;
  let since = null;
  await followSteps({own, heard: () => heardFar(picture.read().steps), open: () => reading(peer).now < T0 + 100_000,
    wait: async fits => {
      const row = await waitAudit(state, peer, fits, 'a zombie in hearing', {near: 500});
      since ??= reading(peer).now;
      return row;
    },
    watch: () => watchTo(state, peer, reading(peer).now + 100, {near: 100})});
  if (since !== null) await watchTo(state, peer, since + 3000, {near: 100});
  const {steps, carcasses} = picture.read();
  requireRule('farSteps', farSteps({rows: steps}));

  const ordered = await waitAudit(state, peer, row => waveOf(row, id(two, right))?.StartedAt != null,
    'the waiting retaliation starts');
  const waves = wavesOf(auditRows(peer));
  requireRule('waveOrder', waveOrder(waves.filter(wave => wave.SourceId === right)));
  assert.deepEqual([defense.Id, id(two, right)].map(name => waves.find(wave => wave.Id === name).StartedAt),
    [T0 + 60_000, T0 + 70_000], 'the free moments');
  await watchTo(state, peer, T0 + 130_500);
  const last = await freshAudit(state, peer);

  const rows = auditRows(peer);
  const spawns = spawnsOf(rows);
  const releases = [id(one, right), id(two, right)].map(name => {
    const wave = waves.find(entry => entry.Id === name);
    requireRule('releaseSpan', releaseSpan({wave, spawns}));
    const start = rows.findLast(row => row.Elapsed < wave.StartedAt) ?? rows[0];
    return {wave: name, living: start.Zombies.length, windowMs: wave.WindowMs, count: wave.Inputs.Count,
      spawnAt: spawns.filter(spawn => spawn.WaveId === name).map(spawn => spawn.At - wave.StartedAt)};
  });
  assert(spawns.filter(spawn => spawn.WaveId === cut.Id).length < 6, 'the cancelled rest never came');
  const belongings = row => row.Zombies.map(({Id, Items}) => ({Id, Items}));
  const living = {releases, kept: {before: belongings(ordered), after: belongings(last), died: fallen.ids()}};
  fallen.stop();
  requireRule('livingCount', rules.livingCount(living));
  picture.read();
  requireRule('carcassLayer', carcassLayer({rows: carcasses}));
  picture.stop();
  const portals = rows[0].Portals.map(({Id, X}) => ({Id, X}));
  const frames = places.rows();
  places.stop();
  requireRule('hiddenPlace', rules.hiddenPlace({portals, frames}));
  const end = requireTime(reading(peer).now, 0, 400_000, 'the end');
  return campaignEvidence(state, 'campaign.headless.retaliation', peer, {first: opening.frame, camped, T0, T1,
    silence: noticeSubject, places: frames.length, heard: steps.findLast(row => row.Steps.length),
    carcasses: {records: carcasses.length, last: carcasses.at(-1)}, waves, freeAt: T0 + 60_000, repeated: repeated.status, spawns, living, end});
}

// A zombie farther away than this does not turn to a person on the way to a corpse.
const QuietSubunits = 14_000;

// The life of each zombie in the audit rows: its first and its last row, and what its shots cost.
function livesOf(rows, shots) {
  const lives = new Map();
  for (const row of rows) {
    for (const zombie of row.Zombies) {
      const Arrows = arrowsIn(zombie.Items);
      if (!lives.has(zombie.Id)) lives.set(zombie.Id, {first: zombie, start: Arrows, rows: [], targets: []});
      const life = lives.get(zombie.Id);
      life.last = zombie;
      life.rows.push({Elapsed: row.Elapsed, Arrows});
      life.targets.push(zombie.TargetId ?? 'nothing');
    }
  }
  for (const [id, life] of lives) {
    life.shots = life.start === 0 ? [] : [...shots.get(id) ?? []].sort((a, b) => a - b).map(At => ({At,
      Target: life.targets[Math.max(0, life.rows.findLastIndex(row => row.Elapsed <= At))]}));
  }
  return lives;
}

// No living zombie stands within reach of the way between two places.
function clearWay(row, from, to, keep = QuietSubunits) {
  const [low, high] = [Math.min(from, to), Math.max(from, to)];
  return row.Zombies.every(zombie => zombie.X < low - keep || zombie.X > high + keep);
}

// Whether a zombie can hit somebody from far away: with a spit, or with a bow that still has arrows.
const shoots = zombie => zombie.Archetype === 'spitter' || zombie.Items.some(item => item.Definition === bow)
  && arrowsIn(zombie.Items) > 0;

// Where the player waits on the right side: behind the warriors, out of reach of the first zombie, and with the fight
// when it goes away. A wall can fall at any moment, so he does not rely on it: from everybody who shoots he keeps
// farther away.
function postBehind(row) {
  const places = row.Zombies.filter(zombie => zombie.X > 0)
    .map(zombie => zombie.X - (shoots(zombie) ? ArrowsEnd : QuietSubunits + 3000));
  return Math.max(4000, Math.min(22_000, ...places));
}

// The place between both fights where the player waits: out of the way of every arrow. A shot at the wall or at the
// main building flies on, so he keeps farther away than the reach of a bow. Of these places he takes the one nearest to
// the main building: from there he reaches the stain of a bloater that bursts before a wall while it is there.
const ArrowsEnd = 26_000;
function postBetween(row) {
  const places = row.Zombies.map(zombie => zombie.X);
  const right = Math.min(...places.filter(x => x > 0), 100_000);
  const left = Math.max(...places.filter(x => x <= 0), -100_000);
  const [from, to] = [left + ArrowsEnd, right - ArrowsEnd];
  return Math.round(from <= to ? Math.max(from, Math.min(to, 0)) : (left + right) / 2);
}

// Nobody can shoot at the player on his way, and no other zombie is close enough to reach him.
const ArmSubunits = 5000;
function boldWay(row, from, to) {
  return clearWay({Zombies: row.Zombies.filter(shoots)}, from, to)
    && clearWay({Zombies: row.Zombies.filter(zombie => !shoots(zombie))}, from, to, ArmSubunits);
}

// Everything that `archetypes` proves, from the audit rows and the complete records of the fight.
function siegeFacts(content, rows, told, {walked, outpost, player}) {
  const table = content.zombies.archetypes;
  const {contacts, impacts, effects, bursts, count, strikes} = told;
  const spawns = spawnsOf(rows);
  const seenKinds = table.map(({archetypeId}) => {
    const own = spawns.filter(spawn => spawn.Archetype === archetypeId);
    const light = own.map(spawn => [spawn, speedOf(rows, spawn.Id, content)]).find(([, walkedAt]) => walkedAt);
    const [spawn, measured] = light ?? own.map(entry => [entry, speedOf(rows, entry.Id, content, true)])
      .find(([, walkedAt]) => walkedAt);
    return {Archetype: archetypeId, Id: spawn.Id, WaveId: spawn.WaveId, Maximum: rows.flatMap(row => row.Zombies)
      .find(zombie => zombie.Id === spawn.Id).Maximum, Factor: loadFactor(measured.Kilograms, content.survivors.load),
      ...measured};
  });
  requireRule('variantTraits', variantTraits({table, seen: seenKinds}));
  requireRule('contactLimits', contactLimits({needs: 'structure', rows: contacts}));
  requireRule('warriorsHold', warriorsHold({rows, trips: told.trips}));
  const ends = [...impacts.values()];
  const flown = flownSpits(told, content);
  requireRule('oneHitPerSpit', oneHitPerSpit({spits: flown, impacts: ends}));
  requireRule('effectCounts', effectCounts({rows: effects, bursts: bursts.map(burst => burst.At),
    splashes: ends.filter(end => end.Type === 'Spit').map(end => end.At)}));
  const judgedBursts = [];
  for (const burst of bursts) {
    const from = walked.get(burst.Id);
    const sample = acidSample(content, rows, told, burst, from ? speedsAt(told, player, burst, from) : {});
    if (!sample.exposed.before.some(member => member.Id.startsWith('survivor-'))) continue;
    requireRule('acidEffect', rules.acidEffect(sample));
    judgedBursts.push({burst, sample});
  }
  assert(judgedBursts.length > 0, 'a burst with a survivor beside it was judged: ' + JSON.stringify(bursts));
  assert(judgedBursts.some(({sample}) => sample.exposed.after.some(member => member.Speed !== null)),
    'the speed of a survivor in a stain was measured: ' + JSON.stringify([...walked]));
  const fought = target => new Set([...[...strikes.values()].filter(strike => strike.Targets[0] === target)
    .map(strike => strike.Id), ...ends.filter(end => end.TargetId === target).map(end => end.Id)]).size;
  const hurt = {wall: fought('left.wall.1') + fought('right.wall.1'), tower: fought(outpost),
    survivors: ends.filter(end => end.TargetId.startsWith('survivor-')).length};
  for (const [what, times] of Object.entries(hurt)) assert(times > 0, 'the zombies fought a ' + what);
  return {variants: seenKinds, waves: Object.fromEntries(wavesOf(rows).map(wave => [wave.Id, spawns
    .filter(spawn => spawn.WaveId === wave.Id).map(spawn => spawn.Archetype)])), most: mostAttackers(contacts), hurt,
  bursts: judgedBursts,
  spits: {flown: flown.length, ended: ends.filter(entry => entry.Type === 'Spit').length, at: ends
    .filter(entry => entry.Type === 'Spit').map(entry => entry.TargetId)}, records: count};
}

// The place from which the player shoots at a zombie: in the range of his bow, farther away than a spit flies.
const BowPost = 22_000;
const bowPost = ({X}) => X - Math.sign(X) * BowPost;

// The living zombies, if none of them has moved for a while. A spitter hits a wall from 16 u, and a warrior goes only
// for a zombie within 12 u, so both can stand there for minutes. While others still walk, only the standing ones who
// shoot, if nobody who walks comes near the player's way to his place.
const StandMs = 15_000;
function standing(rows, now, me) {
  const [then, last] = [rows.findLast(row => row.Elapsed <= now - StandMs), rows.at(-1)];
  if (!then || !last.Zombies.length || last.Waves.length) return [];
  const stands = ({Id, X}) => then.Zombies.some(zombie => zombie.Id === Id && zombie.X === X);
  const still = last.Zombies.filter(stands);
  if (still.length === last.Zombies.length) return still;
  const others = {Zombies: last.Zombies.filter(zombie => !stands(zombie))};
  return still.filter(zombie => shoots(zombie) && clearWay(others, me, bowPost(zombie), QuietSubunits + 3000));
}

// Whether a zombie that has moved since `from`, or a new one, is near the way between two places.
function crossed(from, row, me, to) {
  const places = new Map(from.Zombies.map(({Id, X}) => [Id, X]));
  return !clearWay({Zombies: row.Zombies.filter(({Id, X}) => places.get(Id) !== X)}, me, to);
}

// The player goes to that place and shoots once. The walk can take 20 s, and a zombie that was far away at its start can
// come near the way in that time. Then the player stops, and the result is null. So it is when `called` says that the
// player is needed elsewhere.
async function finishOff(state, peer, target, called = () => false) {
  const post = bowPost(target);
  const away = () => Math.abs(reading(peer).brief.Survivor.X - post) > 1000;
  if (away()) {
    const from = audit(peer);
    await walk(state, peer, post, 'bow post', ({brief: {Survivor}}) => Survivor !== null
      && (called() || crossed(from, audit(peer), Survivor.X, post)), {near: 300, watch: true});
    if (away()) return null;
  }
  const shot = await shootAt(state, peer, target.X);
  // Others fight in this time, as in `fightTo`.
  await watchTo(state, peer, reading(peer).now + NearStepMs, {near: 300});
  return {...shot, Id: target.Id};
}

// In daylight the idle warriors of a side that nobody attacks go out together to carry the belongings of the dead home.
// They turn back when a zombie comes to explored ground on their side, and until they are there nobody guards the wall.
// So the walls and the main building get their highest tier. The second tier of the outpost keeps it standing until the
// slow zombies come, whatever a runner with a bow does to it.
async function stronghold(state, peer, content, outpost) {
  await withdraw(state, peer, 3);
  await equip(state, peer, bow, 'left-hand');
  await equip(state, peer, arrows, 'right-hand');
  for (let index = 0; index < 6; index++) await recruitOne(state, peer, content);
  await hireWorkers(state, peer, content, 6);
  const Until = 280_000;
  const works = [await orderMain(state, peer, content, 2)];
  const ready = () => waitWorks(state, peer, works, Until);
  const order = async (id, kind) => { works.push(await orderSite(state, peer, content, id, kind)); };
  await order('left.clearing.1', 'camp-clear');
  await ready();
  works.push(await orderMain(state, peer, content, 3));
  await order(outpost, 'camp-build');
  await waitWorks(state, peer, works.slice(-1), Until);
  await order(outpost, 'camp-upgrade');
  const walls = ['left.wall.1', 'right.wall.1'];
  for (const wall of walls) await order(wall, 'camp-upgrade');
  await ready();
  for (const wall of walls.toReversed()) await order(wall, 'camp-upgrade');
  await ready();
  return works;
}

async function archetypes(state) {
  const {peer, first: opening} = await enterCampaign(state, 'solo', 'camp-siege');
  const content = campaignContent(state.root);
  const table = content.zombies.archetypes;
  const [left, right] = ['left.portal.3', 'right.portal.3'];
  // The camp is ready at about 239 s, or at 252 s when the last order goes to workers who come from the other wall. The
  // second call follows 30.5 s later in both cases. A bloater of a call at 290 s comes out after 2 to 12 s and walks 254 u
  // at 1 u/s, so it is at the wall by 556 s. That is 34 s before the end, and its stain lasts 20 s.
  const [LastCall, Calls, Crowd, Cooldown, End] = [290_000, 6, 60, 30_500, 590_000];
  // The warriors stand at the walls and meet nearly every zombie before it reaches one. The tower of the second place
  // has no wall beside it, so nobody guards it, and the zombies strike it on their way.
  const outpost = 'left.tower.2';
  const camped = await moreDefenders(state, peer, 24);
  const works = await stronghold(state, peer, content, outpost);
  await walk(state, peer, 0, 'home');
  const told = combatSpan(state, peer, newest(peer), content);
  const calledAt = {};
  const call = async id => { calledAt[id] = (await portalHit(state, peer, id, 1)).at; };
  await call(left);
  await call(right);
  const T = calledAt[left];
  // A shambler of the far portal needs 140 s to the tower, one of the near portal 20 s.
  const [close, CrowdMs, LastCrowd, crowds] = ['left.portal.1', 118_000, 480_000, []];
  calledAt[close] = T;
  const me = () => {
    const survivor = reading(peer).brief.Survivor;
    if (!survivor) throw new Error('CAMPAIGN_PLAYER_DIED at ' + reading(peer).now);
    return survivor.X;
  };
  const near = {near: 300, watch: true};
  const missing = () => {
    const kinds = new Set(spawnsOf(auditRows(peer)).map(spawn => spawn.Archetype));
    return table.map(entry => entry.archetypeId).filter(id => !kinds.has(id));
  };
  let calls = 0;
  let next = left;
  const shots = [];
  const walked = new Map();
  for (;;) {
    const row = await freshAudit(state, peer);
    const now = reading(peer).now;
    const {bursts} = told.read();
    const fresh = bursts.at(-1);
    // A stain lasts 20 s, so the player stops on every other way when a bloater bursts. Measured: a way home that began
    // 40 ms before a burst took him so far from it that he could not reach the stain in its time.
    const burst = () => told.read().bursts.at(-1)?.Id !== fresh?.Id;
    const quiet = !row.Zombies.length && !row.Waves.length;
    if (quiet && !missing().length && now > (fresh?.At ?? 0) + effectLife.Stains) break;
    if (now >= End) throw new Error(missing().length ? 'CAMPAIGN_ARCHETYPE_MISSING ' + missing().join()
      : 'CAMPAIGN_TIME the fight goes on at ' + now);
    if (missing().length > 0 && !row.Waves.length && calls < Calls && now >= calledAt[next] + Cooldown
      && now <= LastCall && row.Zombies.length <= Crowd) {
      await call(next);
      calls++;
      next = next === left ? right : left;
      continue;
    }
    // The shamblers of the far portal come to the tower one by one. The defenders of the near portal come with them, so
    // two strike it at once. While that did not happen, the portal is hit again.
    if (now >= calledAt[close] + (calledAt[close] === T ? CrowdMs : Cooldown) && crowds.length < Calls
      && now <= LastCrowd && row.Zombies.length <= Crowd && !row.Zombies.some(zombie => zombie.SourceId === close)
      && reading(peer).world.Sites.find(site => site.Id === outpost).State === 'Completed'
      && mostAttackers(told.read().contacts).structure < 2) {
      await call(close);
      crowds.push(calledAt[close]);
      continue;
    }
    // The player walks through a stain, if no zombie is near his way, so his speed in it is measured.
    if (fresh && !walked.has(fresh.Id)) {
      const goal = fresh.X + Math.sign(fresh.X - me()) * (splashReach + 1000);
      const time = Math.abs(goal - me()) / WalkSpeed;
      if (now + time > fresh.At + effectLife.Stains) walked.set(fresh.Id, null);
      else if (boldWay(row, me(), goal)) {
        walked.set(fresh.Id, now);
        await walk(state, peer, goal, 'through the stain', null, near);
        continue;
      }
    }
    const [idle] = standing(auditRows(peer), now, me())
      .toSorted((a, b) => Math.abs(a.X - me()) - Math.abs(b.X - me()));
    if (idle) {
      const shot = await finishOff(state, peer, idle, burst);
      if (shot) shots.push(shot);
      continue;
    }
    const post = postBetween(row);
    if (Math.abs(me() - post) > 2000) {
      await walk(state, peer, post, 'behind the warriors', burst, near);
    } else {
      // The game shows the end of an arrow for a second, and a knife strikes twice in a second. So a record must come
      // sooner while the losses beside a stain are counted.
      const stain = fresh && now < fresh.At + effectLife.Stains;
      await fightTo(state, peer, Math.min(End, now + 800), [], {near: stain ? 300 : 800, close: 300});
    }
  }

  const facts = siegeFacts(content, auditRows(peer), told.read(), {walked, outpost,
    player: reading(peer).brief.Survivor.Id});
  told.stop();
  const end = requireTime(reading(peer).now, T, End, 'the end');
  return campaignEvidence(state, 'campaign.headless.archetypes', peer, {first: opening.frame, camped, works, T, calls,
    crowds, shots, ...facts, end});
}

// The most condition that the last blows can take from an item after the last audit row with the living zombie. It can
// strike once more, which costs a weapon one point. Armor wears by its share of the raw damage: of blows that take less
// than the last health, also through the best armor, and of the strongest blow at the end.
function lastWear(content, health) {
  const {armor, attacks, durability, maximumReductionFraction} = content.combat;
  const raw = health / (1 - maximumReductionFraction) + Math.max(...attacks.map(({damage}) => damage));
  const weapons = [...new Set(attacks.map(({itemRef}) => itemRef).filter(Boolean))];
  return [...weapons.map(Definition => ({Definition, Most: Math.max(durability.meleeLossPerSuccessfulStrike,
    durability.bowLossPerShot)})), ...armor.map(({itemRef, rawDamageWearFraction}) => ({Definition: itemRef,
    Most: raw * rawDamageWearFraction}))];
}

async function belongings(state) {
  const {peer, first: opening} = await enterCampaign(state, 'solo', 'camp-siege');
  const content = campaignContent(state.root);
  const [one, three] = ['right.portal.1', 'right.portal.3'];
  const [Needed, LastCall, Calls, End] = [3, 330_000, 6, 590_000];
  const camped = await moreDefenders(state, peer, 16);
  await toMain(state, peer);
  const stored = await camp.helpers.stashIds(state, peer);
  const before = stored.map(item => item.Id);
  const used = [content.loot.guarantees.archer.arrowsItemRef, ...content.food.food.map(({itemRef}) => itemRef)];
  const supplies = stored.filter(item => used.includes(item.DefinitionId)).map(item => item.Id);
  const told = remains(state, peer, newest(peer));
  await portalHit(state, peer, one, 1);
  let called = (await portalHit(state, peer, three, 1)).at;
  let calls = 1;
  const judged = [];
  const skipped = new Map();
  const isArcher = zombie => zombie.Archetype === 'archer';
  const shooter = () => judged.some(entry => isArcher(entry) && entry.shots > 0);
  const me = () => {
    const survivor = reading(peer).brief.Survivor;
    if (!survivor) throw new Error('CAMPAIGN_PLAYER_DIED at ' + reading(peer).now);
    return survivor.X;
  };
  const near = {near: 300, watch: true};
  const clear = (row, x) => clearWay(row, me(), x);
  const open = (id, corpse) => !judged.some(entry => entry.Id === id) && !skipped.has(id)
    && !told.read().touched.has(corpse);

  const loot = async body => {
    const beside = body.X - Math.sign(body.X - me()) * SubunitsPerUnit;
    await walk(state, peer, beside, 'corpse of ' + body.Id, () => !open(body.Id, body.Corpse)
      || !clear(audit(peer), body.X), near);
    if (Math.abs(me() - body.X) > 1500 || !open(body.Id, body.Corpse)) return;
    const items = await camp.helpers.inventoryIds(state, peer, {TargetKind: 'Corpse', TargetId: body.Corpse});
    const readAt = reading(peer).now;
    const {touched, shots} = told.read();
    if (touched.has(body.Corpse)) {
      skipped.set(body.Id, 'a helper came at ' + touched.get(body.Corpse));
      return;
    }
    const life = livesOf(auditRows(peer), shots).get(body.Id);
    const living = {Id: body.Id, Items: life.last.Items};
    const corpse = {Id: body.Id, Items: items.map(({Id, DefinitionId, Quantity, Condition}) => ({Id,
      Definition: DefinitionId, Quantity, Durability: Condition}))};
    const subject = {living, corpse, arrows: {start: life.start, shot: life.shots.length},
      wear: lastWear(content, life.last.Health)};
    requireRule('deathLoot', rules.deathLoot(subject));
    judged.push({Id: body.Id, Archetype: life.last.Archetype, WaveId: life.last.WaveId, X: body.X, died: body.Died,
      readAt, shots: life.shots.length, subject});
  };

  for (;;) {
    const row = await freshAudit(state, peer);
    const now = reading(peer).now;
    if (judged.length >= Needed && shooter()) break;
    if (now >= End) {
      throw new Error(shooter() ? 'CAMPAIGN_CORPSES ' + judged.length + ' of ' + Needed
        : 'CAMPAIGN_NO_ARCHER ' + calls);
    }
    const coming = row.Zombies.some(isArcher) || row.Waves.some(wave => wave.SourceId === three);
    if (!shooter() && !coming && calls < Calls && now >= called + 30_500 && now <= LastCall) {
      called = (await portalHit(state, peer, three, 1)).at;
      calls++;
      continue;
    }
    // An archer that has shot comes first, as long as none was judged, and then the nearest corpse.
    const {bodies, shots} = told.read();
    const wanted = id => !shooter() && shots.has(id) && spawnsOf(auditRows(peer)).some(entry => entry.Id === id
      && isArcher(entry));
    const body = [...bodies.values()].filter(entry => open(entry.Id, entry.Corpse) && clear(row, entry.X))
      .sort((a, b) => wanted(b.Id) - wanted(a.Id) || Math.abs(a.X - me()) - Math.abs(b.X - me()))[0];
    if (body) {
      await loot(body);
      continue;
    }
    const post = postBehind(row);
    if (Math.abs(me() - post) > 2000) await walk(state, peer, post, 'behind the warriors', null, near);
    else await fightTo(state, peer, Math.min(End, now + 1000), [], {near: 1000, close: 300});
  }

  await walk(state, peer, 500, 'home', null, near);
  await toMain(state, peer);
  const after = (await camp.helpers.stashIds(state, peer)).map(item => item.Id);
  await freshAudit(state, peer);
  const rows = auditRows(peer);
  const {shots, count} = told.read();
  told.stop();
  const lives = [...livesOf(rows, shots).values()];
  for (const life of lives) requireRule('spawnLoot', spawnLoot({zombie: life.first, loot: content.loot}));
  const archers = lives.filter(life => isArcher(life.first)).map(life => ({Id: life.first.Id, start: life.start,
    shots: life.shots, rows: life.rows}));
  const shooters = archers.filter(archer => archer.shots.length);
  assert(shooters.length > 0, 'an archer has shot');
  for (const archer of shooters) requireRule('arrowsFall', arrowsFall(archer));
  for (const archer of archers.filter(entry => !entry.shots.length)) {
    assert(archer.rows.every(row => row.Arrows === archer.start), archer.Id + ' lost arrows without a shot');
  }
  const people = [...new Set(rows.flatMap(row => row.People.flatMap(person => person.Items.map(item => item.Id))))];
  const ever = [...new Set(rows.flatMap(row => row.Zombies.flatMap(zombie => zombie.Items.map(item => item.Id))))];
  requireRule('stashKept', stashKept({before, supplies, after, people, ever, zombies: lives.map(({first: born, last}) =>
    ({Id: born.Id, first: born.Items, last: last.Items}))}));
  const end = requireTime(reading(peer).now, 0, End, 'the end');
  return campaignEvidence(state, 'campaign.headless.belongings', peer, {first: opening.frame, camped, calls, judged,
    skipped: [...skipped], archers: shooters.map(({Id, start, shots: fired}) => ({Id, start, shots: fired})),
    zombies: lives.map(life => [life.first.Id, life.first.WaveId, life.first.Archetype]), records: count,
    stash: {before: before.length, after: after.length, gained: after.filter(id => !before.includes(id)),
      gone: before.filter(id => !after.includes(id))}, end});
}

// Where each retreating zombie ended, judged over the audit rows: it left through its portal without a trace, it was
// killed, or it still lives. An ID that left never comes back.
const AtGate = 3000;
function endsOf(content, rows, told, older) {
  const speeds = Object.fromEntries(content.zombies.archetypes.map(entry => [entry.archetypeId,
    entry.walkSpeedUnitsPerSecond]));
  const {bodies} = told.read();
  return older.map(({Id}) => {
    const lived = rows.flatMap((row, index) => row.Zombies.some(zombie => zombie.Id === Id) ? [index] : []);
    const points = lived.map(index => ({Elapsed: rows[index].Elapsed,
      ...rows[index].Zombies.find(zombie => zombie.Id === Id)}));
    const last = points.at(-1);
    const speed = speeds[last.Archetype];
    requireRule('noJump', noJump({Id, speed, series: points.map(({Elapsed, X}) => ({Elapsed, X}))}));
    const ways = [...new Set(points.filter(point => point.Mode === 'Retreat').map(point => point.DestinationId))];
    const end = {Id, Archetype: last.Archetype, side: points[0].X < 0 ? 'left' : 'right', ways, at: last.Elapsed,
      X: last.X};
    const after = rows[lived.at(-1) + 1];
    if (!after) return {...end, end: 'alive'};
    // Nobody fights at a portal by day, so a body there would be one that an exit left behind.
    const gateX = last.Mode === 'Retreat' ? portalOf(after, last.DestinationId).X : Infinity;
    if (bodies.has(Id) && Math.abs(bodies.get(Id).X - gateX) > AtGate) return {...end, end: 'killed'};
    assert.equal(lived.length, lived.at(-1) - lived[0] + 1, Id + ' came back');
    requireRule('exitClean', exitClean({zombie: last, before: {living: rows[lived.at(-1)].Zombies
      .map(zombie => zombie.Id)}, after: {living: rows.slice(lived.at(-1) + 1).flatMap(row => row.Zombies
      .map(zombie => zombie.Id)), bodies: [...bodies.keys()], items: [...after.People, ...after.Zombies]
      .flatMap(entry => entry.Items.map(item => item.Id))}}));
    const portal = portalOf(after, last.DestinationId);
    assert(portal.DestroyedAt === null && Math.abs(last.X - portal.X) <= speed * (after.Elapsed - last.Elapsed)
      + SubunitsPerUnit * 2, Id + ' left ' + Math.abs(last.X - portal.X) + ' before ' + portal.Id);
    return {...end, end: 'left', through: portal.Id};
  });
}

const requireTargets = (row, zombies) => {
  for (const {Id, X, DestinationId} of zombies) {
    requireRule('retreatTarget', retreatTarget({zombie: {Id, X, DestinationId}, portals: row.Portals}));
  }
};

const livingFrom = (row, source) => row.Zombies.filter(zombie => zombie.SourceId === source);

// The dawn finds zombies on both sides, the left one without a living portal.
async function dawnRun(state) {
  const {peer} = await enterCampaign(state, 'solo', 'camp-siege');
  const content = campaignContent(state.root);
  const D = (content.time.daylightSeconds + content.time.nightSeconds) * 1000;
  const edges = clockEdges(content, D + 1000);
  const gate = 'right.portal.1';
  await fightTo(state, peer, D - 60_000, edges);
  const told = remains(state, peer, newest(peer));
  await portalHit(state, peer, 'left.portal.1', lethal);
  for (const id of ['left.portal.2', 'left.portal.3']) {
    await waitAudit(state, peer, row => livingFrom(row, id).length >= 2, 'two zombies of ' + id, {limitMs: 20_000});
    await portalHit(state, peer, id, lethal);
  }
  requireTime(reading(peer).now, D - 45_000, D - 5000, 'the last left portal');
  await fightTo(state, peer, D - 1000, edges);
  await watchTo(state, peer, D + 500, {near: 250});
  const rows = () => auditRows(peer);
  requireRule('retreatSet', retreatSet({dawn: D, rows: rows().filter(row => row.Elapsed > D - 60_000)}));
  const {row: dawn, older, younger} = atDawn(rows(), D);
  requireTargets(dawn, older);
  for (const [side, sign] of [['left', -1], ['right', 1]]) {
    assert(older.some(zombie => Math.sign(zombie.X) === sign), 'a zombie of the ' + side + ' side retreats');
  }
  assert(older.every(zombie => zombie.DestinationId === gate), 'everybody goes to ' + gate);
  assert(younger.every(zombie => zombie.Mode === 'Attack'), 'who comes at the dawn attacks');
  const left = (row, zombie) => !row.Zombies.some(entry => entry.Id === zombie.Id)
    && !told.read().bodies.has(zombie.Id);
  const gone = await waitAudit(state, peer, row => older.some(zombie => left(row, zombie)), 'an exit',
    {near: 500, limitMs: 40_000});
  const {X: gateX} = portalOf(gone, gate);
  assert(gone.Zombies.some(zombie => zombie.Mode === 'Retreat' && Math.abs(zombie.X - gateX) > 40_000),
    'a zombie is still more than 40 u away');
  const blow = await portalHit(state, peer, gate, lethal);
  const moved = blow.audit.Zombies.filter(zombie => zombie.Mode === 'Retreat');
  assert(moved.length > 0 && moved.every(zombie => zombie.DestinationId === 'right.portal.2'),
    'the way out is now right.portal.2: ' + JSON.stringify(moved.map(zombie => [zombie.Id, zombie.DestinationId])));
  requireTargets(blow.audit, moved);
  await fightTo(state, peer, D + 90_000, edges, {near: 1000});
  const last = await freshAudit(state, peer);
  const born = spawnsOf(rows()).filter(spawn => spawn.At > D);
  const wrong = last.Zombies.find(zombie => zombie.Mode !== (born.some(spawn => spawn.Id === zombie.Id)
    || younger.some(entry => entry.Id === zombie.Id) ? 'Attack' : 'Retreat'));
  assert.equal(wrong, undefined, 'who came after the dawn attacks, the others go: ' + JSON.stringify(wrong));
  const ends = endsOf(content, rows(), told, older);
  told.stop();
  assert(ends.some(entry => entry.end === 'left'), 'an exit was judged');
  return {peer, D, younger: younger.map(zombie => zombie.Id), blowAt: blow.at, ends, born: born.length,
    end: requireTime(reading(peer).now, D, D + 100_000, 'the end of the first run')};
}

// Everything that keeps one zombie outside until dusk: walls on the left without anybody behind them, and enough
// towers on the right. The orders go along the way of the player.
async function longWalls(state, peer, content) {
  await toMain(state, peer);
  await withdraw(state, peer, 3);
  await equip(state, peer, bow, 'left-hand');
  await equip(state, peer, arrows, 'right-hand');
  await hireWorkers(state, peer, content, unassigned(reading(peer).row).length);
  const Until = 590_000;
  const orders = [await orderMain(state, peer, content, 2)];
  const order = async (id, kind) => { orders.push(await orderSite(state, peer, content, id, kind)); };
  const ready = ids => waitWorks(state, peer, orders.filter(entry => ids.includes(entry.Id)), Until);
  await order('right.wall.1', 'camp-build');
  await order('right.tower.1', 'camp-build');
  await order('left.clearing.1', 'camp-clear');
  await order('left.clearing.2', 'camp-clear');
  await ready(['left.clearing.2']);
  await order('left.wall.3', 'camp-build');
  await ready(['left.wall.3', 'main']);
  await order('left.wall.3', 'camp-upgrade');
  await ready(['left.clearing.1']);
  await order('left.wall.2', 'camp-build');
  await ready(['left.wall.2']);
  await order('left.wall.2', 'camp-upgrade');
  orders.push(await orderMain(state, peer, content, 3));
  await ready(['main', 'left.wall.2']);
  await order('left.wall.2', 'camp-upgrade');
  const at = await ready(orders.map(entry => entry.Id));
  const tiers = Object.fromEntries(reading(peer).world.Sites.map(site => [site.Id, site.Tier]));
  assert.deepEqual(['main', 'left.wall.2', 'left.wall.3', 'right.wall.1', 'right.tower.1'].map(id => tiers[id]),
    [3, 3, 2, 1, 1], 'the works');
  return {at: requireTime(at, 0, Until, 'the works'), paid: orders.reduce((sum, entry) => sum + entry.charged, 0)};
}

const wallHealth = [900, 2200];
const RetreatWaitMs = 700;
// One step for each blow: a longer one would let a zombie strike less often than in a real run.
const BlowMs = 1200;

async function duskRun(state) {
  const {peer} = await enterCampaign(state, 'solo', 'camp-portal');
  const content = campaignContent(state.root);
  const [Day, Cycle] = [content.time.daylightSeconds * 1000,
    (content.time.daylightSeconds + content.time.nightSeconds) * 1000];
  const [D, Dusk, Next] = [Cycle, Cycle + Day, 2 * Cycle];
  const edges = clockEdges(content, Next);
  const [near, far, gate] = ['left.portal.2', 'left.portal.3', 'right.portal.1'];
  const works = await longWalls(state, peer, content);
  await walk(state, peer, -145_000, 'behind the outer wall');
  await passTo(state, peer, D - 85_000, edges);
  const told = remains(state, peer, newest(peer));
  const rows = () => auditRows(peer);
  const T = (await portalHit(state, peer, near, lethal)).at;
  requireTime(T, D - 85_000, D - 83_000, 'the destruction of ' + near);

  // The first of the line reaches the wall just before the dawn. It must need longer than the day for both walls.
  const walks = 152_000 + 53_000;
  const fits = zombie => walks + holdTime(zombie, wallHealth, content) >= 630_000;
  const line = row => livingFrom(row, far).toSorted((a, b) => b.X - a.X);
  const shots = [];
  await fightTo(state, peer, D - 30_000, edges);
  for (;;) {
    const row = await freshAudit(state, peer);
    const own = line(row);
    if (!own.some(fits)) {
      throw new Error('CAMPAIGN_NO_LONG_RETREAT ' + spawnsOf(rows()).filter(spawn => spawn.SourceId === far)
        .map(spawn => spawn.Id + ' ' + spawn.Archetype).join());
    }
    if (fits(own[0])) break;
    const me = reading(peer).brief.Survivor.X;
    if (Math.abs(own[0].X - me) > 25_000) await watchTo(state, peer, reading(peer).now + 1000);
    else shots.push(await shootAt(state, peer, own[0].X));
  }
  await fightTo(state, peer, D - 1000, edges);
  await watchTo(state, peer, D + 500, {near: 250});
  requireRule('retreatSet', retreatSet({dawn: D, rows: rows().filter(row => row.Elapsed >= T)}));
  const {row: dawn, older} = atDawn(rows(), D);
  requireTargets(dawn, older);
  const [first] = line(dawn);
  const kept = {Id: first.Id, Archetype: first.Archetype, Items: first.Items,
    holdsMs: holdTime(first, wallHealth, content)};
  const find = row => {
    const zombie = row.Zombies.find(entry => entry.Id === kept.Id);
    if (!zombie) {
      const last = rows().findLast(entry => entry.Zombies.some(other => other.Id === kept.Id));
      throw new Error('CAMPAIGN_KEPT_ZOMBIE_DIED ' + last.Elapsed + ' ' + last.Zombies
        .find(entry => entry.Id === kept.Id).X);
    }
    return zombie;
  };
  const watched = async predicate => {
    for (;;) {
      const row = await freshAudit(state, peer);
      const zombie = find(row);
      if (predicate(zombie, row)) return {at: row.Elapsed, X: zombie.X, row};
      if (reading(peer).now > D + 700_000) throw new Error('CAMPAIGN_TIME the kept zombie at ' + zombie.X);
      await pass(state, peer, BlowMs, 'the kept zombie');
    }
  };
  const portals = Object.fromEntries(dawn.Portals.map(portal => [portal.Id, portal.X]));
  const alone = await watched((zombie, row) => line(row).length === 1);
  assert(alone.X - portals[far] >= SubunitsPerUnit, 'the kept zombie is still before its portal: ' + alone.X);
  const turned = await portalHit(state, peer, far, lethal);
  assert.equal(find(turned.audit).DestinationId, gate, 'the other side is the only way out');
  requireTargets(turned.audit, turned.audit.Zombies.filter(zombie => zombie.Mode === 'Retreat'));

  // The player goes out past the zombie while it works on the outer wall, because it strikes only who touches it.
  const outer = await watched(zombie => zombie.X >= -158_500);
  await walk(state, peer, -180_000, 'outside', null, {near: 300, watch: true});
  const broken = await watched(zombie => zombie.X > -155_000);
  const inner = await watched(zombie => zombie.X >= -78_500);
  await walk(state, peer, -95_000, 'behind the kept zombie', null, {near: 1000});
  // Time also goes on between two reads, so what is left is read once for each step.
  const blows = async (until, reason) => {
    for (;;) {
      find(await freshAudit(state, peer));
      const left = until - reading(peer).now;
      if (left <= 0) return;
      await pass(state, peer, Math.min(BlowMs, left), reason);
    }
  };
  await blows(Dusk - 3000, 'the day');
  await watchTo(state, peer, Dusk + 1000, {near: 250});
  const point = row => {
    const {Id, Mode, DestinationId, X, Health, Items} = find(row);
    return {Elapsed: row.Elapsed, Id, Mode, DestinationId, X, Health, Items};
  };
  const speeds = Object.fromEntries(content.zombies.archetypes.map(entry => [entry.archetypeId,
    entry.walkSpeedUnitsPerSecond]));
  const dusk = {dusk: Dusk, speed: speeds[kept.Archetype], portals: Object.values(portals),
    before: point(rows().findLast(row => row.Elapsed < Dusk)), after: point(rows().find(row => row.Elapsed >= Dusk))};
  requireRule('duskChange', duskChange(dusk));
  const wallAtDusk = reading(peer).world.Sites.find(site => site.Id === 'left.wall.2').Health;

  // Nobody else is on this side, so it follows the player away from the wall, which would fall before the dawn.
  await walk(state, peer, dusk.after.X - 9000, 'in sight of the kept zombie', null, {near: 300, watch: true});
  for (;;) {
    const zombie = find(await freshAudit(state, peer));
    const me = reading(peer).brief.Survivor.X;
    if (me <= -314_000) break;
    requireTime(reading(peer).now, Dusk, Next - 100_000, 'the way out');
    if (zombie.X - me > 6500) await pass(state, peer, RetreatWaitMs, 'it follows');
    else await walk(state, peer, Math.max(-315_000, me - 5000), 'ahead of the kept zombie');
  }
  const farthest = {at: reading(peer).now, X: find(await freshAudit(state, peer)).X};
  await walk(state, peer, -40_000, 'home past the kept zombie');
  await blows(Next - 1000, 'the night');
  await watchTo(state, peer, Next + 1000, {near: 250});
  const morning = {before: point(rows().findLast(row => row.Elapsed < Next)), after: point(rows()
    .find(row => row.Elapsed >= Next))};
  assert.deepEqual([morning.before.Mode, morning.after.Mode, morning.after.DestinationId], ['Attack', 'Retreat', gate],
    'the next dawn sends it away again');
  assert.deepEqual(morning.after.Items.map(item => item.Id).sort(), kept.Items.map(item => item.Id).sort(),
    'the same items');
  const nightWave = wavesOf(rows()).filter(wave => wave.Kind === 'Regular');
  assert.deepEqual(nightWave.map(wave => wave.SourceId), [gate], 'the second night comes from the right');
  const ends = endsOf(content, rows(), told, older);
  told.stop();
  assert(ends.filter(entry => entry.side === 'left' && entry.end === 'left' && entry.through === far).length >= 1,
    'an exit on the left was judged');
  const from = (at, step) => ({at, afterDawn: at - D, calculated: step});
  return {peer, works, shots, kept: {...kept, times: {turned: from(turned.at, 76_000), outer: from(outer.at, 152_000),
    broken: from(broken.at, 287_000), inner: from(inner.at, 340_000)}, wallAtDusk, farthest}, dusk, morning, ends,
    end: requireTime(reading(peer).now, Next, Next + 5000, 'the end of the second run')};
}

async function retreat(state) {
  const {peer, ...first} = await dawnRun(state);
  await resetRun(state);
  const {peer: again, ...second} = await duskRun(state);
  assert.equal(again, peer, 'one process');
  return campaignEvidence(state, 'campaign.headless.retreat', peer, {first, second});
}

// Every place of the player in the complete records, with the height of his jump and how he moves.
function placesOf(state, peer, before) {
  const id = reading(peer).brief.Survivor.Id;
  return stream(state, peer, before, row => {
    const actor = reading.of(row).world.Actors.find(entry => entry.Id === id);
    return actor && {X: actor.X, Height: row.runPose?.Height ?? 0, Movement: actor.Movement};
  });
}
const xOf = place => place.X;

// The survivor runs the last units to a portal. Then the key stays down against it: he stands, jumps, sprints and takes
// one long step, and stays there.
async function pushAgainst(state, peer, portal, action) {
  const code = portal.x < 0 ? key.left : key.right;
  await inject(state, peer, {action: 'point-world', x: portal.x < 0 ? 0 : 1279, y: 360});
  await hold(state, peer, key.shift, true);
  await hold(state, peer, code, true);
  try {
    let still = 0;
    let last = null;
    const stopped = await seen(state, peer, row => {
      const {X} = reading.of(row).brief.Survivor;
      if (row.frame !== last?.frame) still = X === last?.X ? still + 1 : 0;
      last = {frame: row.frame, X};
      return still >= 10;
    }, 'stopped at ' + portal.id);
    await hold(state, peer, key.shift, false);
    const settledAt = async (frames, label) => {
      const {frame} = newest(peer);
      await seen(state, peer, row => row.frame >= frame + frames, label);
    };
    for (const pressed of [true, false]) await hold(state, peer, key.jump, pressed);
    await settledAt(60, 'the jump is over');
    await hold(state, peer, key.shift, true);
    await settledAt(30, 'the sprint');
    await hold(state, peer, key.shift, false);
    await pass(state, peer, 60_000, 'one long step');
    await settledAt(3, 'after the long step');
    return await action(reading.of(stopped).brief.Survivor.X);
  } finally {
    await hold(state, peer, code, false);
  }
}

async function axisRun(state) {
  const {peer} = await enterCampaign(state, 'solo', 'camp-last-portal');
  const content = campaignContent(state.root);
  const {edges, portals, walls, towers, clearings, plants} = content.map;
  const portal = portals.find(entry => entry.id === 'right.portal.1');
  const [low, high] = edges.map(x => x * SubunitsPerUnit);
  const {world} = reading(peer);
  const places = list => Object.fromEntries(list.map(entry => [entry.Id ?? entry.id, entry.X
    ?? entry.x * SubunitsPerUnit]).toSorted());
  assert.deepEqual(places(world.Sites.filter(site => site.Id !== 'main')), places([...walls, ...towers, ...clearings,
    ...content.buildings.sites]), 'every site stands at its place');
  assert.deepEqual(places(world.Plants), places(plants), 'every plant');
  const row = await freshAudit(state, peer);
  assert.deepEqual(places(row.Portals), places(portals), 'every portal');
  assert.deepEqual(row.Portals.filter(entry => entry.DestroyedAt === null).map(entry => entry.Id), [portal.id],
    'one portal lives');
  const positions = placesOf(state, peer, newest(peer));
  await walk(state, peer, low, 'the open edge');
  assert.equal(reading(peer).brief.Survivor.X, low, 'the open side reaches to its edge');
  await walk(state, peer, portal.x * SubunitsPerUnit - 8000, 'the last living portal');
  const halfWidth = portal.blocker.rect[2] / 2 * SubunitsPerUnit;
  const barrier = {portal: portal.id, portalX: portal.x * SubunitsPerUnit, halfWidth};
  const found = await pushAgainst(state, peer, portal, async stoppedAt => {
    const before = [...positions()];
    requireRule('behindBarrier', behindBarrier({...barrier, rows: before}));
    const blow = await portalHit(state, peer, portal.id, lethal);
    assert(blow.audit.Portals.every(entry => entry.DestroyedAt !== null), 'no portal lives');
    // The key is still down, so nothing but the portal held the survivor.
    while (reading(peer).brief.Survivor.X < high) {
      requireTime(reading(peer).now, blow.at, blow.at + 100_000, 'the way to the other edge');
      await pass(state, peer, NearStepMs, 'past the ruin');
    }
    return {stoppedAt, farthest: Math.max(...before.map(xOf)), records: before.length, blowAt: blow.at};
  });
  const all = positions().map(xOf);
  positions.stop();
  assert.deepEqual([Math.min(...all), Math.max(...all)], [low, high], 'the whole axis was walked');
  return {peer, barrier, ...found, reached: Math.max(...all), end: requireTime(reading(peer).now, 0, 590_000,
    'the end of the first run')};
}

async function siteRun(state) {
  const {peer} = await enterCampaign(state, 'solo', 'camp-siege');
  const content = campaignContent(state.root);
  const [gate, clearing] = ['left.portal.1', 'left.clearing.2'];
  const pair = ['left.wall.3', 'left.tower.3'];
  const Price = content.structures.clearingPrices.find(entry => entry.structureId === clearing)?.price
    ?? content.structures.clearingPrices[1].price;
  const kinds = async () => new Set((await camp.helpers.stashIds(state, peer)).map(item => item.DefinitionId));
  await toMain(state, peer);
  const known = await kinds();
  // Back to the first page, because the reader ends on the last one and a withdrawal only goes forward.
  await campAction(state, peer, 'select', camp.helpers.stash, 'Ready');
  await moreDefenders(state, peer, 16);
  await withdraw(state, peer, 1);
  for (let index = 0; index < 2; index++) await recruitOne(state, peer, content);
  await hireWorkers(state, peer, content, 2);
  const berries = reading(peer).world.Plants.map(plant => plant.Id);
  const positions = placesOf(state, peer, newest(peer));
  await walk(state, peer, -98_000, 'the barrier');
  const refused = await campAction(state, peer, 'camp-clear', {Site: clearing, Price}, 'OutOfReach');
  // The left barrier holds like the right one of the first run.
  const portal = content.map.portals.find(entry => entry.id === gate);
  const barrier = {portal: gate, portalX: portal.x * SubunitsPerUnit, halfWidth: portal.blocker.rect[2] / 2
    * SubunitsPerUnit};
  const stoppedAt = await pushAgainst(state, peer, portal, async at => at);
  requireRule('behindBarrier', behindBarrier({...barrier, rows: [...positions()]}));
  const blow = await portalHit(state, peer, gate, lethal);
  const T0 = requireTime(portalOf(blow.audit, gate).DestroyedAt, 0, 140_000, 'the destruction of ' + gate);
  await walk(state, peer, -5000, 'behind the warriors');
  let quiet;
  for (;;) {
    quiet = await freshAudit(state, peer);
    if (!quiet.Zombies.length && !quiet.Waves.length) break;
    if (reading(peer).now > T0 + 240_000) {
      throw new Error('CAMPAIGN_ROUTE_DANGER ' + quiet.Zombies.map(zombie => zombie.Id).join());
    }
    await fightTo(state, peer, reading(peer).now + 5000);
  }
  const offers = async status => {
    const row = await sample(state, peer, entry => pair.every(id => camp.helpers.eligibility(entry, 'camp-build', id)
      ?.Status === status), pair.join() + ' ' + status);
    return Object.fromEntries(pair.map(id => [id, camp.helpers.eligibility(row, 'camp-build', id).Status]));
  };
  const between = -153_000;
  await walk(state, peer, between, 'past the ruin');
  const blocked = await offers('TreesBlock');
  const order = await orderSite(state, peer, content, clearing, 'camp-clear');
  const clearedAt = requireTime(await waitWorks(state, peer, [order], order.at + 150_000), T0, 580_000,
    clearing + ' cleared');
  await walk(state, peer, between, 'back at the second pair');
  const open = await offers('Accepted');
  assert.deepEqual(reading(peer).world.Plants.map(plant => plant.Id), berries, 'the plants stay');
  await pass(state, peer, 10_000, 'one more step');
  const again = await portalHit(state, peer, gate, lethal, 'InvalidAction');
  const facts = row => [row.NextTrigger, row.Portals, row.Waves.map(wave => wave.Id)];
  assert.deepEqual(facts(again.audit), facts(await freshAudit(state, peer)), 'the second blow changes nothing');
  assert.equal(portalOf(again.audit, gate).DestroyedAt, T0, 'the portal stays destroyed');
  await walk(state, peer, -500, 'home through the ruin');
  await toMain(state, peer);
  // The helpers also bring the belongings of the dead into the stash.
  for (const row of auditRows(peer)) {
    for (const item of [...row.Zombies, ...row.People].flatMap(entry => entry.Items)) known.add(item.Definition);
  }
  const added = [...await kinds()].filter(id => !known.has(id));
  assert.deepEqual(added, [], 'a clearing gives no new kind of item');
  const places = positions().map(xOf);
  positions.stop();
  return {peer, stoppedAt, refused: refused.runAction.status, T0, quietAt: quiet.Elapsed, blocked, order, clearedAt, open,
    repeated: again.status, reached: Math.min(...places), end: requireTime(reading(peer).now, 0, 590_000,
      'the end of the second run')};
}

async function barriers(state) {
  const {peer, ...axis} = await axisRun(state);
  await resetRun(state);
  const {peer: again, ...sites} = await siteRun(state);
  assert.equal(again, peer, 'one process');
  return campaignEvidence(state, 'campaign.headless.barriers', peer, {axis, sites});
}

// ---------------------------------------------------------------------------------------------------------------
// Squads. A survivor of a sample has its place and the longest reach of the weapons in its hands.

const RallyPrice = 25;
const SquadSize = 8;
const WallToRally = 5000;
const RefugePost = 9000;
const RefugeBorder = 12_000;
const TowerRange = 41_000;
const leftRally = 'left.rally';
const rightRally = 'right.rally';
const RebalanceMs = 20_000;
// An arrow needs less than this from the bow to a target within 16 u, and its archer can have died or moved since.
const FlightMs = 1000;

// The first row at or after each mark: the sides differ by at most one, or the fuller one has nobody who is free.
const sidesBalanced = judge([{Elapsed: 'number', Warriors: [{Id: 'text', Side: 'text', State: 'text'}]}], rows =>
  first(rows, ({Elapsed, Warriors}) => {
    const stationed = side => Warriors.filter(warrior => warrior.Side === side && warrior.State !== 'squad');
    const [left, right] = [stationed('Left'), stationed('Right')];
    const fuller = left.length > right.length ? left : right;
    return Math.abs(left.length - right.length) <= 1 || fuller.every(warrior => warrior.State === 'combat') ? null
      : left.length + ' left and ' + right.length + ' right after the mark before ' + Elapsed;
  }));

// Nobody joins a squad after its start. The public count is the number of its living members, and on the way home only
// of those that are not back yet.
const squadKept = judge([{Elapsed: 'number', Id: 'text', Members: ['text'], Shown: 'number', Living: ['text'],
  Home: maybeEmpty('text')}], rows => first(rows, ({Elapsed, Id, Members, Shown, Living, Home}, index) => {
    const last = rows.slice(0, index).findLast(row => row.Id === Id);
    const added = last && Members.find(member => !last.Members.includes(member));
    if (added) return added + ' joined ' + Id + ' at ' + Elapsed;
    const away = Members.filter(member => Living.includes(member) && !Home.includes(member)).length;
    return Shown === away ? null : Id + ' shows ' + Shown + ' of ' + away + ' living members at ' + Elapsed;
  }));

const placed = () => [{Id: 'text', X: 'number', Reach: 'number'}];
// Everybody who could have hit something between two rows, with a weapon in reach or an arrow that was in the air.
const strikers = (rows, index, box) => new Set(rows.filter((row, at) => at <= index
  && row.Elapsed >= rows[index - 1].Elapsed - FlightMs).flatMap(row => row.People)
  .filter(person => wayTo(box, person.X) <= person.Reach + ReachSlack).map(person => person.Id));

// The portal falls by the hands of the squad only, and the squad turns back after that and not before.
const squadDestroys = judge({box: {left: 'number', right: 'number'}, members: ['text'], rows: [{Elapsed: 'number',
  Health: 'number', Phase: 'text', People: placed()}]}, ({box, members, rows}) => {
  let losses = 0;
  for (let index = 1; index < rows.length; index++) {
    const [last, row] = [rows[index - 1], rows[index]];
    if (row.Phase !== 'Out' && row.Health > 0) return 'the squad turned back at ' + row.Elapsed
      + ' before the portal fell';
    if (row.Health >= last.Health) continue;
    losses++;
    const near = strikers(rows, index, box);
    if (!members.some(id => near.has(id))) return 'a loss at ' + row.Elapsed + ' with no member in reach';
    const other = [...near].find(id => !members.includes(id));
    if (other) return 'a loss at ' + row.Elapsed + ' with ' + other + ' in reach';
  }
  if (!losses) return 'the portal lost no health';
  if (rows.at(-1).Health > 0) return 'the portal stands with ' + rows.at(-1).Health;
  return rows.at(-1).Phase === 'Out' ? 'the squad did not turn back' : null;
});

// The first zombie that only the squad can have hurt loses its health before the portal does.
const threatsFirst = judge({members: ['text'], rows: [{Elapsed: 'number', Health: 'number', Zombies: maybeEmpty(
  {Id: 'text', X: 'number', Health: 'number'}), People: placed()}]}, ({members, rows}) => {
  const {portalAt, met} = firstThreat({members, rows});
  if (!met) return 'no zombie was hit by the squad';
  if (portalAt === null) return 'the portal lost no health';
  return met.at < portalAt ? null : 'the portal lost health at ' + portalAt + ', the first zombie at ' + met.at;
});

function firstThreat({members, rows}) {
  const portalAt = rows.find((row, index) => index > 0 && row.Health < rows[index - 1].Health)?.Elapsed ?? null;
  for (let index = 1; index < rows.length; index++) {
    for (const zombie of rows[index - 1].Zombies) {
      const now = rows[index].Zombies.find(entry => entry.Id === zombie.Id);
      if (now && now.Health >= zombie.Health || Math.abs(zombie.X) <= TowerRange) continue;
      const box = {left: Math.min(zombie.X, now?.X ?? zombie.X), right: Math.max(zombie.X, now?.X ?? zombie.X)};
      const near = [...strikers(rows, index, box)];
      if (near.length && near.every(id => members.includes(id))) {
        return {portalAt, met: {at: rows[index].Elapsed, Id: zombie.Id, X: zombie.X, by: near}};
      }
    }
  }
  return {portalAt, met: null};
}

// One order is on its way out from well before the nightfall to well after it.
const AroundDuskMs = 5000;
const throughDusk = judge({nightfall: 'number', orders: [{Elapsed: 'number', Id: nullable('text'), Phase: 'text'}]},
  ({nightfall, orders}) => {
    const from = orders.findLastIndex(row => row.Elapsed <= nightfall - AroundDuskMs);
    const to = orders.findIndex(row => row.Elapsed >= nightfall + AroundDuskMs);
    if (from < 0 || to < 0) return 'no record ' + AroundDuskMs + ' ms ' + (from < 0 ? 'before' : 'after')
      + ' nightfall';
    const {Id} = orders[from];
    return first(orders.slice(from, to + 1), row => row.Id !== null && row.Id === Id && row.Phase === 'Out' ? null
      : 'the squad ' + Id + ' is ' + row.Phase + ' at ' + row.Elapsed);
  });

// The outermost wall of a side that stands and is complete.
const outerWall = (sites, side) => sites.filter(site => site.Kind === 'Wall' && site.Side === side
  && site.State === 'Completed').toSorted((a, b) => Math.abs(b.X) - Math.abs(a.X))[0] ?? null;

const rallyPlace = judge({rallies: [{Id: 'text', Side: 'text', X: 'number'}], sites: [{Id: 'text', Kind: 'text',
  Side: 'text', X: 'number', State: 'text'}]}, ({rallies, sites}) => first(rallies, ({Id, Side, X}) => {
  const outward = Side === 'Left' ? -1 : 1;
  const wall = outerWall(sites, Side);
  const expected = wall ? wall.X - outward * WallToRally : outward * RefugePost;
  return X === expected ? null : Id + ' is at ' + X + ', not at ' + expected;
}));

const warriorSample = (Id, Side, State = 'free') => ({Id, Side, State});
const personSample = (Id, X, Reach = 1400) => ({Id, X, Reach});
const siteSample = (Id, X, more = {}) => ({Id, Kind: Id.includes('tower') ? 'Tower' : 'Wall',
  Side: X < 0 ? 'Left' : 'Right', X, State: 'Completed', ...more});
const orderSample = (more = {}) => ({kind: 'send', status: 'Accepted', price: 25, payer: 'solo',
  before: {carried: {solo: 500}, stash: 900}, after: {carried: {solo: 475}, stash: 900}, ...more});

Object.assign(judges, {
  rallyCharge: {judge: rules.rallyCharge, mayBeEmpty: [], good: {orders: [orderSample(),
    orderSample({status: 'SquadOut', after: {carried: {solo: 500}, stash: 900}}),
    orderSample({kind: 'recall', price: 0, after: {carried: {solo: 500}, stash: 900}})]}},
  sidesBalanced: {judge: sidesBalanced, mayBeEmpty: [], good: [{Elapsed: 20_100, Warriors: [
    warriorSample('a', 'Left'), warriorSample('b', 'Left'), warriorSample('c', 'Right')]},
  {Elapsed: 40_100, Warriors: [warriorSample('a', 'Left', 'combat'), warriorSample('b', 'Left', 'combat'),
    warriorSample('c', 'Right', 'squad')]}]},
  squadKept: {judge: squadKept, mayBeEmpty: ['Home'], good: [{Elapsed: 1000, Id: 'assault.left.1',
    Members: ['a', 'b'], Shown: 2, Living: ['a', 'b', 'c'], Home: []}, {Elapsed: 2000, Id: 'assault.left.1',
    Members: ['a'], Shown: 1, Living: ['a', 'c'], Home: ['c']}]},
  squadDestroys: {judge: squadDestroys, mayBeEmpty: [], good: {box: {left: -101_000, right: -99_000}, members: ['a'],
    rows: [[1000, 20, 'Out'], [2000, 2, 'Out'], [2500, 0, 'Returning']].map(([Elapsed, Health, Phase]) => ({Elapsed,
      Health, Phase, People: [personSample('a', -98_000), personSample('b', -20_000)]}))}},
  threatsFirst: {judge: threatsFirst, mayBeEmpty: ['rows.Zombies'], good: {members: ['a'], rows: [[1000, 65, 2500],
    [2000, 40, 2500], [3000, 40, 2482]].map(([Elapsed, health, Health]) => ({Elapsed, Health,
    Zombies: [{Id: 'zombie-1', X: -60_000, Health: health}], People: [personSample('a', -59_000),
      personSample('b', -20_000)]}))}},
  throughDusk: {judge: throughDusk, mayBeEmpty: [], good: {nightfall: 10_000, orders: [1000, 5000, 9000, 11_000,
    15_000].map(Elapsed => ({Elapsed, Id: 'assault.left.1', Phase: 'Out'}))}},
  rallyPlace: {judge: rallyPlace, mayBeEmpty: [], good: {rallies: [{Id: leftRally, Side: 'Left', X: -20_000},
    {Id: rightRally, Side: 'Right', X: 9000}], sites: [siteSample('left.wall.1', -25_000),
    siteSample('left.wall.2', -75_000, {State: 'Destroyed'}), siteSample('left.tower.1', -21_000),
    siteSample('right.tower.1', 21_000)]}},
});

// The longest way at which the weapons in the hands of a survivor hit.
function reachWith(gear, content) {
  const held = (gear ?? []).map(item => item.DefinitionId);
  const {attacks} = content.combat;
  if (held.includes(bow) && held.includes(arrows)) return content.portals.rally.archerFiringUnits * SubunitsPerUnit;
  const blades = attacks.filter(attack => attack.itemRef && attack.projectile === null
    && held.includes(attack.itemRef));
  return Math.max(...(blades.length ? blades : attacks.filter(attack => attack.attackId === 'survivor.fists'))
    .map(attack => attack.reachUnits)) * SubunitsPerUnit;
}

// What the complete records tell about the camp's own people, their orders and the borders, one row for each record in
// which host time went on.
function armySpan(state, peer, before, content) {
  const rows = [];
  const pull = stream(state, peer, before, row => {
    const {world, now} = reading.of(row);
    if (now === rows.at(-1)?.Elapsed) rows.pop();
    const roles = new Map(world.People.map(person => [person.Id, person]));
    rows.push({Elapsed: now, Border: {Left: world.CampLeft, Right: world.CampRight},
      People: world.Actors.filter(actor => !actor.Hostile).map(({Id, X, Equipment}) => ({Id, X,
        Reach: reachWith(Equipment, content), Role: roles.get(Id)?.Role ?? null,
        Activity: roles.get(Id)?.Activity ?? null, TargetId: roles.get(Id)?.TargetId ?? null})),
      Zombies: world.Hostiles.flatMap(chunk => chunk.X.map(X => X * 10)),
      Rallies: world.Rallies, Sites: world.Sites.filter(site => site.Kind === 'Wall' || site.Kind === 'Tower')
        .map(({Id, Kind, Side, X, State, Health}) => ({Id, Kind, Side, X, State, Health})),
      Portals: world.Portals.map(({Id, Health}) => ({Id, Health}))});
    return undefined;
  });
  return {rows: () => { pull(); return rows; }, stop: pull.stop};
}

const rallyOf = (row, id) => row.Rallies.find(rally => rally.Id === id);
const at = (rows, elapsed) => rows.findLast(row => row.Elapsed <= elapsed) ?? null;

// The sample of each mark for `sidesBalanced`: the first audit row after it, unless the set of the warriors or of the
// orders changed since the row before. Then nobody can say which came first, the mark or the change.
function marksOf(rows, records) {
  const marks = [];
  const members = row => row.Orders.flatMap(order => order.Members);
  const set = row => JSON.stringify([row.Warriors.map(warrior => warrior.SurvivorId).sort(), members(row)]);
  for (let index = 1; index < rows.length; index++) {
    const [last, row] = [rows[index - 1], rows[index]];
    const record = at(records, row.Elapsed);
    if (row.LastMark === last.LastMark || set(last) !== set(row) || !record) continue;
    marks.push({Elapsed: row.Elapsed, Warriors: row.Warriors.map(({SurvivorId, Side}) => ({Id: SurvivorId, Side,
      State: members(row).includes(SurvivorId) ? 'squad' : record.People.find(person => person.Id === SurvivorId)
        ?.Activity === 'Defending' ? 'combat' : 'free'}))});
  }
  return marks;
}

// A member of a squad is away while he is outside the border of his side or in a fight.
const isAway = (record, side, person) => (side === 'Left' ? -1 : 1) * person.X > Math.abs(record.Border[side])
  || person.Activity === 'Defending';

// The rows of all orders for `squadKept`, where an audit row and a complete record are of the same moment.
function keptOf(rows, records) {
  const known = new Map(records.map(row => [row.Elapsed, row]));
  return rows.flatMap(row => row.Orders.flatMap(({Id, Side, Members}) => {
    const record = known.get(row.Elapsed);
    const rally = record?.Rallies.find(entry => entry.Side === Side && entry.Order === Id);
    return rally ? [{Elapsed: row.Elapsed, Id, Members, Shown: rally.Out + rally.OnTheWay,
      Living: row.People.map(person => person.Id), Home: rally.State !== 'Returning' ? []
        : record.People.filter(person => !isAway(record, Side, person)).map(person => person.Id)}] : [];
  }));
}

// The audit rows from a moment on with the places of the people at that moment, for `threatsFirst`.
function threatRows(rows, records, portal, from) {
  return rows.filter(row => row.Elapsed >= from).flatMap(row => {
    const record = at(records, row.Elapsed);
    return record ? [{Elapsed: row.Elapsed, Health: portalOf(row, portal).Health, Zombies: row.Zombies
      .map(({Id, X, Health}) => ({Id, X, Health})), People: record.People}] : [];
  });
}

// The hit box of a portal, from the content files.
function portalBox(content, id) {
  const portal = content.map.portals.find(entry => entry.id === id);
  const [left, , width] = portal.projectileRect;
  return {left: (portal.x + left) * SubunitsPerUnit, right: (portal.x + left + width) * SubunitsPerUnit};
}

// The roles of the next warriors, so that each side gets as many archers as melee warriors. The rule of the camp gives
// a new warrior to the side with fewer, and the left one comes first.
function nextRoles(view, warriors, count) {
  const roles = new Map(view.world.People.map(person => [person.Id, person.Role]));
  const sides = {Left: [], Right: []};
  for (const {SurvivorId, Side} of warriors) sides[Side].push(roles.get(SurvivorId));
  return Array.from({length: count}, () => {
    const side = sides.Left.length <= sides.Right.length ? sides.Left : sides.Right;
    const archers = side.filter(role => role === archerRole).length;
    side.push(archers * 2 < side.length ? archerRole : meleeRole);
    return side.at(-1);
  });
}

// Buys ordinary recruits and warrior jobs until a side has `count` warriors who can leave with a squad. A warrior whom
// a player controls belongs to his side but never leaves with a squad, so the side needs one more for each of them.
const ReadyLimitMs = 300_000;
async function readySide(state, peer, side, count) {
  const content = campaignContent(state.root);
  const id = side === 'Left' ? leftRally : rightRally;
  const started = reading(peer).now;
  const Shares = 2;
  for (;;) {
    const row = await freshAudit(state, peer);
    const view = reading(peer);
    const rally = rallyOf(view.world, id);
    if (rally.Ready >= count) return {side, ready: rally.Ready, warriors: row.Warriors.length, at: view.now};
    if (view.now - started > ReadyLimitMs) {
      throw new Error('CAMPAIGN_READY ' + side + ' ' + rally.Ready + ' of ' + count);
    }
    const played = new Set(view.world.People.filter(person => person.ControllerSlot !== null).map(({Id}) => Id));
    const full = count + row.Warriors.filter(({Side, SurvivorId}) => Side === side && played.has(SurvivorId)).length;
    const wanted = Math.max(row.Warriors.length, Shares * full - (side === 'Left' ? 1 : 0));
    const target = wanted > row.Warriors.length ? wanted : rally.Stationed < full && !row.Orders.length
      && Math.abs(rally.Stationed - (row.Warriors.length - rally.Stationed)) <= 1 ? wanted + 1 : wanted;
    if (target > row.Warriors.length) {
      await moreDefenders(state, peer, target, nextRoles(view, row.Warriors, target - row.Warriors.length));
    } else {
      await pass(state, peer, NearStepMs, 'the side gets ready');
    }
  }
}

// The money of the player and of the stash. Only the audit shows the stash away from the main building.
async function purseOf(state, peer) {
  const {StashFunds} = await freshAudit(state, peer);
  return {carried: {[peer.role]: money(reading(peer).row)}, stash: StashFunds};
}

// One command of a rally with the money before and after it. `byKey` uses E at the rally, as a player does. Beside a
// tower E opens the list, and the row of the rally sends the offer.
const sendTerms = (Rally, Target, Price = RallyPrice) => ({Rally, Price, Target});
async function rallyCommand(state, peer, orders, kind, request, expected, byKey = false) {
  const before = await purseOf(state, peer);
  const result = byKey ? await pressRally(state, peer, kind, request.Rally)
    : await campAction(state, peer, kind, request, expected);
  assert.equal(result.runAction.status, expected, kind + ' at ' + request.Rally);
  const order = {kind: kind === 'camp-recall' ? 'recall' : 'send', status: expected, price: request.Price ?? 0,
    payer: peer.role, before, after: await purseOf(state, peer), at: reading.of(result).now, byKey, request};
  orders.push(order);
  return order;
}

// The prompt of a rally takes no key for a second after its offer changed, so the shown line must stay for longer.
const PromptWaitMs = 1100;
async function readyPrompt(state, peer, kind, rally) {
  const line = row => {
    const shown = row.campaign.Rally;
    return shown?.Id === rally && shown.Reason === null && shown.Action === (kind === 'camp-recall' ? 'Recall' : 'Send')
      ? JSON.stringify([shown.Id, shown.Action, shown.State, shown.Order]) : null;
  };
  let since = null;
  return seen(state, peer, row => {
    const text = line(row);
    if (text === null || text !== since?.text) since = text === null ? null : {text, at: row.nowMilliseconds};
    return since !== null && row.nowMilliseconds - since.at >= PromptWaitMs;
  }, 'the prompt of ' + rally);
}

async function pressRally(state, peer, kind, rally) {
  const ready = await readyPrompt(state, peer, kind, rally);
  await camp.helpers.useTarget(state, peer, 'Rally', rally);
  return receipt(state, peer, kind, ready, 'E at ' + rally);
}

// Puts carried money back into the stash, whole stacks, until less than the given amount is left. Money lies in a
// pocket, so the containers of the player are opened as the inventory window does it.
async function depositMoney(state, peer, below) {
  const {stash} = camp.helpers;
  await toMain(state, peer);
  await campAction(state, peer, 'select', stash, 'Ready');
  const purses = row => Object.entries(row.survivors.Views).filter(([name]) => name === 'own'
    || name.startsWith('own.')).flatMap(([, view]) => view.Rows).filter(item => item.DefinitionId === 'IT-01');
  const shown = await sample(state, peer, row => row.survivors.Views.own
    && row.survivors.Views.external?.Header.TargetId === stash.TargetId, 'the own inventory');
  const pockets = shown.survivors.Views.own.Rows.filter(item => item.StorageWidth > 0).map(item => item.Id);
  await inject(state, peer, {action: 'survivors-workspace', own: pockets, external: []});
  for (;;) {
    const carried = money(reading(peer).row);
    if (carried < below) break;
    const open = await sample(state, peer, row => purses(row).reduce((sum, item) => sum + item.Quantity, 0) === carried,
      'the carried money');
    const {Id, Stamp, Quantity} = purses(open)[0];
    await campAction(state, peer, 'quick', {Item: {Id, Stamp}, Token: open.survivors.Views.external.Token,
      Deposit: true}, 'Applied');
    await sample(state, peer, row => money(row) === carried - Quantity, 'the money went into the stash');
  }
  await inject(state, peer, {action: 'survivors-workspace', own: [], external: []});
  return money(reading(peer).row);
}

// Stands beside a rally. A tower is in reach there too, so the key E asks which of the two.
const atRally = async (state, peer, id) => {
  const {X} = rallyOf(reading(peer).world, id);
  await walk(state, peer, X, id);
  await camp.helpers.standAt(state, peer, X - 400, X + 400, id);
  return X;
};

// The list at the rally beside a tower. The first E only opens it: no money goes and nothing is asked of the host. The
// row of the rally names the price, and Down with Enter opens the tower in place of the squad.
async function listAtRally(state, peer, rally, tower) {
  const before = await readyPrompt(state, peer, 'camp-assault', rally);
  await camp.helpers.tap(state, peer, key.interact);
  const open = await seen(state, peer, row => row.campaign.Targets.Open, 'E opens the list at ' + rally);
  const later = await seen(state, peer, row => row.nowMilliseconds >= open.nowMilliseconds + 500, 'nothing follows');
  const {Rows: rows, Focus: focus} = later.campaign.Targets;
  assert.deepEqual(rows.filter(row => row.Kind !== 'Nearby').map(row => [row.Kind, row.Id]),
    [['Rally', rally], ['Site', tower]], 'the rally and the tower');
  assert.deepEqual([rows[0].Text, rows[0].Enabled, focus], [copy('campaign.rally.send-blocked',
    {price: before.campaign.Rally.Price}), true, 0], 'the row shows the offer of the rally');
  assert.deepEqual([money(later), later.runAction?.sequence, later.campWindow?.Site ?? null],
    [money(before), before.runAction?.sequence, null], 'the first E only opens the list');
  assert.equal(rallyOf(reading(peer).world, rally).State, 'None', 'no squad goes');
  // The next E would choose the first row, so the list closes before the tower is chosen by name.
  await camp.helpers.closeTargets(state, peer);
  await camp.helpers.useTarget(state, peer, 'Site', tower);
  const panel = await sample(state, peer, row => row.campWindow?.Site, 'the row of the tower opens a site');
  assert.equal(panel.campWindow.Site, tower, 'Down and Enter open the tower');
  await camp.helpers.closeSite(state, peer);
  assert.equal(rallyOf(reading(peer).world, rally).State, 'None', 'still no squad goes');
  return {rows, money: money(before), openFrame: open.frame, panelFrame: panel.frame};
}

async function firstSquad(state) {
  const {peer, first: opening} = await enterCampaign(state, 'solo', 'camp-siege');
  const content = campaignContent(state.root);
  const [portal, next] = ['left.portal.1', 'left.portal.2'];
  const Nightfall = content.time.daylightSeconds * 1000;
  const [HitAt, SendAt, TurnBy, End] = [585_000, 590_000, 720_000, 760_000];
  const {world} = reading(peer);
  const places = {rallies: world.Rallies.map(({Id, Side, X}) => ({Id, Side, X})), sites: world.Sites
    .filter(site => site.Kind === 'Wall' || site.Kind === 'Tower').map(({Id, Kind, Side, X, State}) => ({Id, Kind,
      Side, X, State}))};
  requireRule('rallyPlace', rallyPlace(places));
  const span = armySpan(state, peer, newest(peer), content);
  const orders = [];
  const command = (request, expected, byKey) => rallyCommand(state, peer, orders, 'camp-assault', request, expected,
    byKey);

  const seven = await readySide(state, peer, 'Left', SquadSize - 1);
  assert.equal(rallyOf(reading(peer).world, leftRally).Ready, SquadSize - 1, 'exactly seven are ready');
  await atRally(state, peer, leftRally);
  await command(sendTerms(leftRally, null), 'NoTarget');
  await walk(state, peer, -76_500, 'the first left portal');
  await sample(state, peer, row => rallyOf(reading.of(row).world, leftRally).Next === portal, 'the portal is known');
  await atRally(state, peer, leftRally);
  assert.equal(rallyOf(reading(peer).world, leftRally).Ready, SquadSize - 1, 'still seven are ready');
  await command(sendTerms(leftRally, portal), 'NotEnoughReady');

  const eight = await readySide(state, peer, 'Left', SquadSize);
  await depositMoney(state, peer, RallyPrice);
  await atRally(state, peer, leftRally);
  const poor = await command(sendTerms(leftRally, portal), 'InsufficientMoney');
  assert(poor.before.carried.solo < RallyPrice && poor.before.stash > 500, 'the stash could pay');
  await toMain(state, peer);
  await withdraw(state, peer, 1);
  await atRally(state, peer, rightRally);
  await command(sendTerms(leftRally, portal), 'OutOfReach');
  await atRally(state, peer, leftRally);
  await command(sendTerms(leftRally, portal, RallyPrice - 1), 'StaleQuote');
  await command(sendTerms(leftRally, next), 'StaleQuote');
  const listed = await listAtRally(state, peer, leftRally, 'left.tower.1');
  requireTime(reading(peer).now, 0, 580_000, 'the squad is ready');

  await passTo(state, peer, HitAt - 200, [HitAt]);
  const {at: hitAt} = await portalHit(state, peer, portal, 1);
  requireTime(hitAt, HitAt - 500, HitAt + 500, 'the only hit of the fixture');
  await watchTo(state, peer, SendAt - 1500);
  const before = reading(peer);
  const stationed = rallyOf(before.world, leftRally);
  const sent = await command(sendTerms(leftRally, portal), 'Accepted', true);
  requireTime(sent.at, SendAt - 1000, SendAt + 1000, 'the send');
  await command(sendTerms(leftRally, portal), 'SquadOut');
  requireRule('rallyCharge', rules.rallyCharge({orders}));

  const {Orders: [order]} = await freshAudit(state, peer);
  assert.deepEqual([order.Side, order.PortalId, order.Phase, order.Members.length],
    ['Left', portal, 'Outbound', SquadSize], 'the order');
  const roleOf = id => before.world.People.find(person => person.Id === id).Role;
  const planned = order.Members.map(roleOf);
  const {preferredMelee, preferredArchers} = content.portals.rally;
  assert.deepEqual([meleeRole, archerRole].map(role => planned.filter(name => name === role).length),
    [preferredMelee, preferredArchers], 'four of each role');
  const assaulting = reading(peer).world.People.filter(person => person.Activity === 'Assaulting').map(({Id}) => Id);
  assert.deepEqual(assaulting.filter(id => !order.Members.includes(id)), [], 'nobody else goes');

  const rally = () => rallyOf(reading(peer).world, leftRally);
  await watchTo(state, peer, Nightfall + AroundDuskMs + 500, {near: 500});
  for (;;) {
    const now = reading(peer).now;
    if (rally().State !== 'Out' && now >= Nightfall + AroundDuskMs) break;
    requireTime(now, 0, TurnBy, 'the squad still fights');
    await watchTo(state, peer, now + 300, {near: 300});
  }
  const turnedAt = reading(peer).now;
  while (rally().State === 'Returning') {
    requireTime(reading(peer).now, 0, End, 'the way home');
    await watchTo(state, peer, reading(peer).now + 500, {near: 500});
  }
  const records = span.rows();
  span.stop();
  const rows = auditRows(peer);
  const after = records.filter(row => row.Elapsed >= sent.at);
  const dusk = {nightfall: Nightfall, orders: after.map(row => {
    const {Order, State} = rallyOf(row, leftRally);
    return {Elapsed: row.Elapsed, Id: Order, Phase: State};
  })};
  requireRule('throughDusk', throughDusk(dusk));
  const last = after.findIndex(row => rallyOf(row, leftRally).State !== 'Out');
  const assault = {box: portalBox(content, portal), members: order.Members, rows: after.slice(0, last + 1).map(row => ({
    Elapsed: row.Elapsed, Health: row.Portals.find(entry => entry.Id === portal).Health,
    Phase: rallyOf(row, leftRally).State, People: row.People}))};
  requireRule('squadDestroys', squadDestroys(assault));
  const threats = {members: order.Members, rows: threatRows(rows, records, portal, sent.at)};
  requireRule('threatsFirst', threatsFirst(threats));
  const marks = marksOf(rows, records);
  requireRule('sidesBalanced', sidesBalanced(marks));
  const kept = keptOf(rows, records);
  requireRule('squadKept', squadKept(kept));
  const final = await freshAudit(state, peer);
  assert.equal(portalOf(final, next).Health, portalOf(final, next).Maximum, 'nobody attacks the next portal');
  const {portalAt, met} = firstThreat(threats);
  const arrowsOfMembers = rows.flatMap(row => row.PortalHits).filter(hit => hit.TargetId === portal
    && order.Members.includes(hit.SourceId)).length;
  return {peer, opening: opening.frame, places, seven, eight, listed, hitAt, sent: sent.at, stationed, orders, order,
    planned, dusk: [at(after, Nightfall - AroundDuskMs), at(after, Nightfall), at(after, Nightfall + AroundDuskMs)]
      .map(row => ({Elapsed: row.Elapsed, ...rallyOf(row, leftRally)})), met, portalAt,
    destroyedAt: portalOf(final, portal).DestroyedAt, turnedAt, arrowsOfMembers, marks: marks.length,
    records: kept.length, lost: order.Members.filter(id => !final.People.some(person => person.Id === id)),
    end: requireTime(reading(peer).now, 0, End, 'the end of the first run')};
}

// ---------------------------------------------------------------------------------------------------------------
// Fallback, mixed squads and returns.

const FistsReach = 1000;
// A squad of the only eight who could go: seven healthy ones with their weapons and one wounded one without a weapon.
const squadMakeup = judge({side: 'text', members: ['text'], full: 'number', people: [{Id: 'text', Side: 'text',
  Health: 'number', Reach: 'number', Before: 'number', After: 'number'}]}, ({side, members, full, people}) => {
  if (new Set(members).size !== SquadSize) return new Set(members).size + ' different members';
  const squad = members.map(id => people.find(person => person.Id === id));
  const unknown = squad.findIndex(person => !person);
  if (unknown >= 0) return members[unknown] + ' is unknown';
  const stranger = squad.find(person => person.Side !== side);
  if (stranger) return stranger.Id + ' belongs to the side ' + stranger.Side;
  const hurt = squad.filter(person => person.Health < full);
  if (hurt.length !== 1) return hurt.length + ' wounded members';
  if (hurt[0].Reach > FistsReach) return hurt[0].Id + ' is wounded and has a weapon';
  const bare = squad.find(person => person !== hurt[0] && person.Reach <= FistsReach);
  if (bare) return bare.Id + ' is healthy and has no weapon';
  const outward = side === 'Left' ? -1 : 1;
  const idle = squad.find(person => outward * (person.After - person.Before) <= 0);
  return idle ? idle.Id + ' did not leave' : null;
});

// The border, the post and the rally of a side follow its outermost standing wall. The public border and rally change
// in the record of the change. The post is known by the places that the guards take, so it follows with their next
// decision. `states` names the expected walls one after the other, 'refuge' for none.
const PostToBorder = 3000;
const PostWithinMs = 1000;
const borderFallback = judge({side: 'text', states: ['text'], rows: [{Elapsed: 'number', Border: 'number',
  Rally: 'number', Posts: maybeEmpty('number'), Sites: [{Id: 'text', Kind: 'text', Side: 'text', X: 'number',
    State: 'text'}], Warriors: [{Id: 'text', X: 'number'}]}]}, ({side, states, rows}) => {
  const outward = side === 'Left' ? -1 : 1;
  const wallOf = row => outerWall(row.Sites, side);
  const nameOf = row => (wallOf(row)?.Id ?? 'refuge') + (row.Sites.some(site => site.Kind === 'Tower'
    && site.Side === side && site.State === 'Completed') ? ' with a tower' : '');
  const passed = rows.map(nameOf).filter((name, index, all) => name !== all[index - 1]);
  if (passed.join() !== states.join()) return 'the walls were ' + passed.join(', ') + ', not ' + states.join(', ');
  const ids = row => row.Warriors.map(warrior => warrior.Id).sort().join();
  let since = rows[0].Elapsed;
  let guarded = null;
  // A post that stands for longer than the guards need to take it has a guard.
  const empty = until => (guarded === null || guarded < since) && until - since > PostWithinMs
    ? 'nobody guards the post from ' + since + ' to ' + until : null;
  return first(rows, (row, index) => {
    const wall = wallOf(row);
    const border = wall ? Math.abs(wall.X) : RefugeBorder;
    const rally = wall ? border - WallToRally : RefugePost;
    const last = rows[index - 1];
    if (row.Border !== outward * border) return 'the border is at ' + row.Border + ' at ' + row.Elapsed;
    if (row.Rally !== outward * rally) return 'the rally is at ' + row.Rally + ' at ' + row.Elapsed;
    if (last && wallOf(last)?.Id !== wall?.Id) {
      const alone = empty(last.Elapsed);
      if (alone) return alone;
      since = row.Elapsed;
    }
    const post = outward * (border - PostToBorder);
    const wrong = row.Posts.find(place => place !== post);
    if (wrong !== undefined && row.Elapsed > since + PostWithinMs) return 'a guard goes to ' + wrong + ' at '
      + row.Elapsed + ', the post is at ' + post;
    guarded = row.Posts.includes(post) ? row.Elapsed : guarded;
    if (!last) return null;
    if (ids(last) !== ids(row)) return 'the side has other warriors at ' + row.Elapsed;
    const jumped = row.Warriors.find(warrior => Math.abs(warrior.X - last.Warriors.find(entry => entry.Id
      === warrior.Id).X) > WalkSpeed * (row.Elapsed - last.Elapsed) + PlaceSlack);
    return jumped ? jumped.Id + ' jumped to ' + jumped.X + ' at ' + row.Elapsed : null;
  }) ?? (guarded === null || guarded < since ? 'nobody guards the last post' : null);
});

// A guard answers a zombie in the step in which it comes within his reach. In one step of 250 ms with its real time the
// fastest zombie walks less than 0.9 u, so 15 and 16 u can be told apart.
const StepWay = 900;
const engageRange = judge({melee: 'number', archer: 'number', guards: [{Id: 'text', Archer: 'flag', trail: [{
  Elapsed: 'number', X: 'number', Activity: 'text', Nearest: nullable('number')}]}]}, ({melee, archer, guards}) => {
  const answered = {true: 0, false: 0};
  return first(guards, ({Id, Archer, trail}) => {
    const range = Archer ? archer : melee;
    const index = trail.findIndex((point, place) => place > 0 && point.Activity === 'Defending');
    const seen = index < 0 ? trail : trail.slice(0, index);
    const late = seen.find(point => point.Nearest !== null && point.Nearest <= range - StepWay);
    if (late) return Id + ' did not answer at ' + late.Nearest + ' at ' + late.Elapsed;
    if (index < 0) return null;
    const [last, point] = [trail[index - 1], trail[index]];
    if (last.Activity !== 'Guarding') return Id + ' was ' + last.Activity + ' before the fight';
    if (point.Nearest === null || point.Nearest > range + PlaceSlack) return Id + ' answered at ' + point.Nearest
      + ', not at ' + range;
    answered[Archer]++;
    if (!Archer) return null;
    const over = trail.findIndex((entry, place) => place > index && entry.Activity !== 'Defending');
    const closer = trail.slice(index, over < 0 ? trail.length : over)
      .findLast(entry => Math.abs(entry.X - point.X) > PlaceSlack);
    return closer ? 'the archer ' + Id + ' walked from ' + point.X + ' to ' + closer.X : null;
  }) ?? (answered.true && answered.false ? null : 'answered: ' + answered.false + ' melee warriors, ' + answered.true
    + ' archers');
});

// Each order turns back once, and its side takes no new squad until every living member can be allocated again. `Away`
// counts the members who cannot. `returned` names the orders that turned back outside the border.
const returnOnce = judge({returned: ['text'], rows: [{Elapsed: 'number', Order: nullable('text'), State: 'text',
  Away: 'number'}]}, ({returned, rows}) => {
  const turned = [];
  return first(rows, (row, index) => {
    const last = rows[index - 1];
    if (!last || last.Order === row.Order && last.State === row.State) return null;
    const what = ' at ' + row.Elapsed;
    if (row.State === 'Returning') {
      if (last.Order !== row.Order) return 'the unknown order ' + row.Order + ' returns' + what;
      if (turned.includes(row.Order)) return row.Order + ' turned back again' + what;
      turned.push(row.Order);
      return null;
    }
    if (last.State !== 'Returning') return null;
    if (row.Order !== null) return row.Order === last.Order ? row.Order + ' left again' + what
      : row.Order + ' left while ' + last.Order + ' was on its way home' + what;
    return row.Away > 0 ? last.Order + ' ended with ' + row.Away + ' members away' + what : null;
  }) ?? (turned.join() === returned.join() ? null : 'turned back: ' + turned.join() + ', not ' + returned.join());
});

// An order that is called back before any member was outside the border or in a fight. It ends with the recall itself.
const endedInside = judge({order: 'text', recalledAt: 'number', rows: [{Elapsed: 'number',
  Order: nullable('text'), State: 'text', Away: 'number'}]}, ({order, recalledAt, rows}) => {
  const own = rows.filter(row => row.Order === order);
  if (own.length === 0) return order + ' was never seen';
  const out = own.find(row => row.Away > 0);
  if (out) return order + ' had ' + out.Away + ' members away at ' + out.Elapsed;
  const other = own.find(row => row.State !== 'Out');
  if (other) return order + ' was ' + other.State + ' at ' + other.Elapsed;
  const end = rows[rows.indexOf(own.at(-1)) + 1];
  if (end?.Order !== null || end.State !== 'None') return order + ' has not ended';
  if (end.Away > 0) return order + ' ended with ' + end.Away + ' members away';
  return end.Elapsed <= recalledAt ? null : order + ' ended at ' + end.Elapsed + ', after the recall at ' + recalledAt;
});

const memberOf = (Id, more = {}) => ({Id, Side: 'Right', Health: 100, Reach: 1400, Before: 9000, After: 15_000,
  ...more});
const crew = [1, 2, 3, 4, 5, 6, 7, 8].map(index => 'survivor-0' + index);
const fallbackSample = (Elapsed, State, border, more = {}) => ({Elapsed, Border: -border, Rally: State === 'Completed'
  ? 5000 - border : 3000 - border, Posts: [3000 - border], Sites: [siteSample('left.wall.1', -25_000, {State})],
Warriors: [{Id: 'a', X: -10_000}], ...more});

Object.assign(judges, {
  squadMakeup: {judge: squadMakeup, mayBeEmpty: [], good: {side: 'Right', members: crew, full: 100, people:
    crew.map(id => memberOf(id, id === 'survivor-02' ? {Health: 80, Reach: 1000} : {}))}},
  borderFallback: {judge: borderFallback, mayBeEmpty: ['rows.Posts'], good: {side: 'Left', states: ['left.wall.1',
    'refuge', 'left.wall.1'], rows: [fallbackSample(1000, 'Completed', 25_000), fallbackSample(2000, 'Destroyed',
    12_000, {Posts: [-22_000]}), fallbackSample(4000, 'Frame', 12_000), fallbackSample(5000, 'Completed', 25_000)]}},
  engageRange: {judge: engageRange, mayBeEmpty: [], good: {melee: 15_000, archer: 16_000, guards: [
    {Id: 'a', Archer: false, trail: [[1000, 'Guarding', 15_600], [1250, 'Guarding', 15_050], [1500, 'Defending',
      14_500]]}, {Id: 'b', Archer: true, trail: [[1000, 'Guarding', 16_300], [1250, 'Defending', 15_800],
      [1500, 'Defending', 15_100]]}].map(guard => ({...guard, trail: guard.trail.map(([Elapsed, Activity,
    Nearest]) => ({Elapsed, X: 9000, Activity, Nearest}))}))}},
  returnOnce: {judge: returnOnce, mayBeEmpty: [], good: {returned: ['one', 'three'], rows: [[null, 'None', 0],
    ['one', 'Out', 8], ['one', 'Returning', 8], [null, 'None', 0], ['two', 'Out', 0], [null, 'None', 0],
    ['three', 'Out', 3], ['three', 'Returning', 3], [null, 'None', 0]].map(([Order, State, Away], index) => ({
    Elapsed: index * 1000, Order, State, Away}))}},
  endedInside: {judge: endedInside, mayBeEmpty: [], good: {order: 'one', recalledAt: 3000, rows: [[null, 'None'],
    ['one', 'Out'], ['one', 'Out'], [null, 'None']].map(([Order, State], index) => ({Elapsed: index * 1000, Order,
    State, Away: 0}))}},
});

// The rows of a side for `borderFallback`: its public border and rally, its warriors, and the posts that its guards
// have taken. A guard names the wall of his post, and no wall for the refuge.
function fallbackRows(rows, records, side, from, to) {
  const outward = side === 'Left' ? -1 : 1;
  const rally = side === 'Left' ? leftRally : rightRally;
  return records.filter(row => row.Elapsed >= from && row.Elapsed <= to).map(row => {
    const known = at(rows, row.Elapsed).Warriors.filter(warrior => warrior.Side === side).map(entry =>
      entry.SurvivorId);
    const own = row.People.filter(person => known.includes(person.Id));
    const posts = own.filter(person => person.Activity === 'Guarding').map(person => person.TargetId === null
      ? RefugeBorder : Math.abs(row.Sites.find(site => site.Id === person.TargetId).X));
    return {Elapsed: row.Elapsed, Border: row.Border[side], Rally: rallyOf(row, rally).X, Posts: [...new Set(posts)]
      .map(border => outward * (border - PostToBorder)), Sites: row.Sites, Warriors: own.map(({Id, X}) => ({Id, X}))};
  });
}

// The way of each guard of a side with the distance of the nearest living zombie, for `engageRange`.
function guardTrails(rows, records, side, from) {
  const known = at(rows, from).Warriors.filter(warrior => warrior.Side === side).map(entry => entry.SurvivorId);
  return known.map(Id => ({Id, Archer: at(records, from).People.find(person => person.Id === Id)?.Reach > 2000,
    trail: records.filter(row => row.Elapsed >= from).flatMap(row => {
      const own = row.People.find(person => person.Id === Id);
      if (!own) return [];
      const ways = row.Zombies.map(X => Math.abs(X - own.X));
      return [{Elapsed: row.Elapsed, X: own.X, Activity: own.Activity, Nearest: ways.length ? Math.min(...ways)
        : null}];
    })}));
}

// The rows of a side for `returnOnce` and `endedInside`.
function returnRows(rows, records, side) {
  const rally = side === 'Left' ? leftRally : rightRally;
  const members = new Map(rows.flatMap(row => row.Orders.map(order => [order.Id, order.Members])));
  let last = null;
  return records.map(row => {
    const {Order, State} = rallyOf(row, rally);
    last = Order ?? last;
    const away = row.People.filter(person => members.get(last)?.includes(person.Id) && isAway(row, side, person));
    return {Elapsed: row.Elapsed, Order, State, Away: away.length};
  });
}

// One arrow of the stand-in at a site or at a person, without a step of host time. With `mayEnd` the run may be lost
// just before the arrow: host time goes on while the driver reads. The refusal then says so.
async function strikeSite(state, peer, target, mayEnd = false) {
  const kind = 'fixture-structure-attack';
  const before = newest(peer);
  await inject(state, peer, {action: kind, Attacker: 'fixture.camp.ranged', Target: target});
  const result = await receipt(state, peer, kind, before, 'arrow at ' + target);
  if (mayEnd && result.runAction.status === 'AccessLost') {
    const {Outcome} = await freshAudit(state, peer);
    assert(Outcome.DefeatAt !== null, 'only a lost run refuses the arrow');
    return result;
  }
  assert.equal(result.runAction.status, 'Accepted', 'arrow at ' + target);
  return result;
}

const siteOf = (world, id) => world.Sites.find(site => site.Id === id);
const ownPeople = world => world.Actors.filter(actor => !actor.Hostile);
const settle = async (state, peer, label, done, limitMs, near = NearStepMs) => {
  const started = reading(peer).now;
  for (;;) {
    await freshAudit(state, peer);
    const view = reading(peer);
    if (done(view)) return view;
    if (view.now - started > limitMs) throw new Error('CAMPAIGN_TIME ' + label + ' at ' + view.now);
    await pass(state, peer, near, label);
  }
};

// An arrow hurts one of the seventeen who wait at the fire. Three of them were workers and wear armor, which takes about
// half of a hit. If the arrow hits one of these, a second one makes the wound as deep as one arrow makes it without
// armor. Fifteen of the others get their jobs and their weapons, and the wounded one gets the job of an archer when no
// arrows are left. The builder keeps the job of a worker, unless the arrow hurts the builder.
// The stash has 240 arrows and an archer takes 60. It has 30 melee weapons with the axes and a warrior takes two. So it
// arms four archers and the eleven others. The left side gets eight of them and the right side seven, and the wounded
// one goes right.
const ArmedArchers = 4;
const ArmedWarriors = 15;
const HealedMs = 10_500;
async function woundedSquad(state, peer, content, orders) {
  const free = () => ownPeople(reading(peer).world).filter(({Id}) => Id !== reading(peer).brief.Survivor.Id);
  const [lowest] = free().map(({Id}) => Id).sort();
  const newestHit = () => reading(peer).world.Impacts.at(-1)?.Id ?? 0;
  const hit = async () => {
    const known = newestHit();
    await camp.helpers.shoot(state, peer, lowest);
    const shotAt = reading(peer).now;
    await pass(state, peer, NearStepMs, 'the arrow flies');
    while (newestHit() <= known) {
      requireTime(reading(peer).now, shotAt, shotAt + 3000, 'the wound');
      await pass(state, peer, 200, 'the arrow flies');
    }
    return (await freshAudit(state, peer)).People.filter(person => person.Health < 100);
  };
  const reduction = new Map(content.combat.armor.map(({itemRef, reductionFraction}) => [itemRef, reductionFraction]));
  const damageTo = ({Items}) => camp.helpers.bowDamage(content) * Items.reduce((part, {Definition}) => part
    * (1 - (reduction.get(Definition) ?? 0)), 1);
  let hurt = await hit();
  let taken = hurt.length === 1 ? damageTo(hurt[0]) : 0;
  if (taken < camp.helpers.bowDamage(content)) {
    await pass(state, peer, 500, 'the next arrow is on the bow');
    hurt = await hit();
    taken *= 2;
  }
  // He has rested for a long time, so he heals from the first moment on and is healthy again after 11 s.
  const [{Id: wounded, Health}] = hurt;
  const H = reading(peer).world.Impacts.findLast(impact => impact.TargetId === wounded).At;
  const wound = 100 - camp.helpers.bowDamage(content);
  assert(hurt.length === 1 && Health >= 100 - taken && Health < wound + 5, 'one wound: ' + JSON.stringify(hurt));
  const chosen = unassigned(reading(peer).row).map(({Id}) => Id).filter(id => id !== wounded).sort()
    .slice(0, ArmedWarriors);
  assert.equal(chosen.length, ArmedWarriors, 'enough healthy survivors without a job');
  for (const [index, id] of chosen.entries()) {
    await assignJob(state, peer, content, id, index < ArmedArchers ? archerRole : meleeRole);
  }
  const fighters = () => reading(peer).world.People.filter(person => [meleeRole, archerRole].includes(person.Role));
  await settle(state, peer, 'fifteen armed warriors', view => fighters().length === ArmedWarriors
    && fighters().every(person => armed(view, person.Id, content)), 8000, 300);
  await assignJob(state, peer, content, wounded, archerRole);
  await atRally(state, peer, rightRally);
  const before = await freshAudit(state, peer);
  const world = reading(peer).world;
  const offer = rallyOf(world, rightRally);
  assert.deepEqual([offer.Ready, offer.Unarmed], [SquadSize, 1], 'the offer names the one without a weapon');
  const sent = await rallyCommand(state, peer, orders, 'camp-assault', sendTerms(rightRally, 'right.portal.1'),
    'Accepted');
  requireTime(sent.at, H, H + HealedMs, 'the send with the wound of ' + H);
  const {Orders: [order]} = await freshAudit(state, peer);
  const later = await settle(state, peer, 'the squad leaves', view => view.now >= sent.at + 3000, 4000, 500);
  const makeup = {side: 'Right', members: order.Members, full: 100, people: before.People.flatMap(person => {
    const [from, to] = [world, later.world].map(entry => entry.Actors.find(actor => actor.Id === person.Id));
    const Side = before.Warriors.find(warrior => warrior.SurvivorId === person.Id)?.Side;
    return Side && to ? [{Id: person.Id, Side, Health: person.Health, Reach: reachWith(from.Equipment, content),
      Before: from.X, After: to.X, Items: person.Items.map(item => item.Definition)}] : [];
  })};
  requireRule('squadMakeup', squadMakeup(makeup));
  const outside = ownPeople(later.world).some(({Id, X}) => order.Members.includes(Id) && X > later.world.CampRight);
  await rallyCommand(state, peer, orders, 'camp-recall', {Rally: rightRally, Order: order.Id}, 'Accepted', true);
  const turned = rallyOf(reading(peer).world, rightRally).State;
  if (outside) assert.equal(turned, 'Returning', 'members outside the border walk home');
  const home = await settle(state, peer, 'the squad is home', view => rallyOf(view.world, rightRally).State === 'None',
    20_000);
  return {wounded, H, sentAfter: sent.at - H, offer, makeup, outside, turned, homeAt: home.now};
}

// The squad needs 16 warriors, and a new camp has six places. So three workers raise the main building and build the
// barracks while the player explores. Then two of them wait without a job like the others, and the recruits come.
// An arrow from the west would hit the barracks before it comes down to somebody at the fire. So the stand-in shoots the
// barracks down first. Nobody leaves the camp because of it.
async function fullCamp(state, peer, content, explore) {
  const {barracksId, tierOf, bowDamage, siteX, volley} = camp.helpers;
  const {jobs: {work: {maximumWorkers}}} = content;
  const [, ...others] = await hireWorkers(state, peer, content, maximumWorkers);
  const works = [await orderMain(state, peer, content, 2),
    await orderSite(state, peer, content, barracksId, 'camp-build')];
  await explore();
  await waitWorks(state, peer, works, works[0].at + 150_000);
  for (const id of others) await assignJob(state, peer, content, id, 'unassigned');
  // The player, the builder and the wounded one come on top of the armed warriors.
  const Everybody = ArmedWarriors + 3;
  while (reading(peer).world.People.length < Everybody) await recruitOne(state, peer, content);
  const barracks = () => siteOf(reading(peer).world, barracksId);
  const shots = await volley(state, peer, barracksId, Math.ceil(tierOf(content, 'barracks-1').maximumHealth
    / bowDamage(content)) + 2, row => ownPeople(reading.of(row).world).every(({X}) => X > siteX(content, barracksId)
      + 200), 'the barracks', () => barracks().State === 'Destroyed');
  await settle(state, peer, 'the barracks falls', () => barracks().State === 'Destroyed', 3000, 250);
  assert.equal(reading(peer).world.People.length, Everybody, 'nobody leaves with the barracks');
  return {works, people: Everybody, shots: shots.length};
}

// The second run: fallback and rebuild of the outer wall, the ranges of the guards and a squad with a wounded fighter.
async function fallbackRun(state) {
  const {peer} = await enterCampaign(state, 'solo', 'camp');
  const content = campaignContent(state.root);
  const [portal, wall, tower] = ['right.portal.1', 'left.wall.1', 'right.tower.1'];
  const orders = [];
  await toMain(state, peer);
  await withdraw(state, peer, 2);
  const full = await fullCamp(state, peer, content, async () => {
    await walk(state, peer, 76_500, 'the first right portal');
    await walk(state, peer, 3000, 'the fire');
  });
  const free = () => reading(peer).world.People.filter(person => !person.ControllerSlot);
  await settle(state, peer, 'everybody waits at the fire', () => free().every(person => person.AtMainBuilding), 120_000);
  const span = armySpan(state, peer, newest(peer), content);
  const squad = await woundedSquad(state, peer, content, orders);
  await toMain(state, peer);
  await rallyCommand(state, peer, orders, 'camp-assault', sendTerms(rightRally, portal), 'OutOfReach');
  requireRule('rallyCharge', rules.rallyCharge({orders}));

  // Six zombies walk to the post of the right side, which has no wall.
  const {at: hitAt} = await portalHit(state, peer, portal, 1);
  const Near = 35_000;
  await waitAudit(state, peer, row => row.Zombies.some(zombie => zombie.X < Near), 'the first zombie is near');
  const watchedFrom = reading(peer).now;
  await waitAudit(state, peer, row => row.Zombies.length === 0 && row.Waves.length === 0, 'the six zombies are dead',
    {near: 250});
  const ranges = {melee: content.portals.rally.threatEngagementUnits * SubunitsPerUnit,
    archer: content.portals.rally.archerFiringUnits * SubunitsPerUnit, guards: guardTrails(auditRows(peer),
      span.rows(), 'Right', watchedFrom)};
  requireRule('engageRange', engageRange(ranges));
  const answers = ranges.guards.flatMap(({Id, Archer, trail}) => {
    const point = trail.find(entry => entry.Activity === 'Defending');
    return point ? [{Id, Archer, at: point.Elapsed, distance: point.Nearest}] : [];
  });

  await toMain(state, peer);
  // The builder is an archer now if the arrow hurt the builder.
  const {workerRole} = content.jobs.work;
  if (!reading(peer).world.People.some(({Role}) => Role === workerRole)) await hireWorkers(state, peer, content, 1);
  const towerFrom = reading(peer).now;
  const raised = await orderSite(state, peer, content, tower, 'camp-build');
  await waitWorks(state, peer, [raised], raised.at + 60_000);
  await pass(state, peer, 1000, 'after the tower');
  const towerRows = fallbackRows(auditRows(peer), span.rows(), 'Right', towerFrom, reading(peer).now);
  requireRule('borderFallback', borderFallback({side: 'Right', states: ['refuge', 'refuge with a tower'],
    rows: towerRows}));

  const built = await orderSite(state, peer, content, wall, 'camp-build');
  await waitWorks(state, peer, [built], built.at + 60_000);
  const settled = () => settle(state, peer, 'the left warriors guard the wall', ({world}) => {
    const own = audit(peer).Warriors.filter(warrior => warrior.Side === 'Left').map(entry => entry.SurvivorId);
    return own.every(id => Math.abs(world.Actors.find(actor => actor.Id === id).X + 22_000) <= PostToBorder);
  }, 40_000);
  await settled();
  const wallFrom = reading(peer).now;
  // The whole flight to the wall is low, so nobody may stand between the stand-in and the outer face of the wall.
  const clear = row => ownPeople(reading.of(row).world).every(actor => actor.X > -WallFace + 1000);
  const shots = await camp.helpers.volley(state, peer, wall, 11, clear, 'the outer wall');
  const damage = camp.helpers.bowDamage(content);
  assert.equal(siteOf(reading(peer).world, wall).Health, 250 - 11 * damage, 'eleven arrows hit the wall');
  await strikeSite(state, peer, wall);
  const fallen = await settle(state, peer, 'the wall falls', view => siteOf(view.world, wall).State === 'Destroyed',
    3000, 250);
  const again = await campAction(state, peer, 'camp-rebuild', {Site: wall, Price: camp.helpers.tierOf(content, 'wall-1')
    .rebuildPrice}, 'Accepted');
  const orderedAt = reading.of(again).now;
  await waitWorks(state, peer, [{Id: wall}], orderedAt + 60_000);
  await settled();
  const records = span.rows();
  const fallback = fallbackRows(auditRows(peer), records, 'Left', wallFrom, reading(peer).now);
  requireRule('borderFallback', borderFallback({side: 'Left', states: [wall, 'refuge', wall], rows: fallback}));
  requireRule('squadKept', squadKept(keptOf(auditRows(peer), records)));
  span.stop();
  const brief = row => ({Elapsed: row.Elapsed, Border: row.Border, Rally: row.Rally, Posts: row.Posts});
  const fell = fallback.findIndex(row => outerWall(row.Sites, 'Left') === null);
  return {peer, full, squad, orders, hitAt, watchedFrom, answers, tower: {rows: towerRows.length, last: brief(
    towerRows.at(-1))}, wall: {shots: shots.length + 1, fallenAt: fallen.now, orderedAt, before: brief(
    fallback[fell - 1]), fall: brief(fallback[fell]), after: brief(fallback.at(-1)), rows: fallback.length},
  end: requireTime(reading(peer).now, 0, 400_000, 'the end of the second run')};
}

async function assault(state) {
  const {peer, ...first} = await firstSquad(state);
  await resetRun(state);
  const {peer: again, ...second} = await fallbackRun(state);
  assert.equal(again, peer, 'one process');
  return campaignEvidence(state, 'campaign.headless.assault', peer, {first, second});
}

// The side can send another eight as soon as the free warriors are shared out again, so a refusal is not for want of
// warriors.
const DoubleCrew = 24;
async function returns(state) {
  const {peer, first: opening} = await enterCampaign(state, 'solo', 'camp-siege');
  const content = campaignContent(state.root);
  const [portal, next] = ['left.portal.1', 'left.portal.2'];
  const orders = [];
  const crewed = await moreDefenders(state, peer, DoubleCrew, nextRoles(reading(peer),
    (await freshAudit(state, peer)).Warriors, DoubleCrew));
  await withdraw(state, peer, 1);
  await walk(state, peer, -76_500, 'the first left portal');
  await sample(state, peer, row => rallyOf(reading.of(row).world, leftRally).Next === portal, 'the portal is known');
  await atRally(state, peer, leftRally);
  const ready = await readySide(state, peer, 'Left', SquadSize);
  const span = armySpan(state, peer, newest(peer), content);
  const rally = () => rallyOf(reading(peer).world, leftRally);
  const send = (expected, byKey) => rallyCommand(state, peer, orders, 'camp-assault', sendTerms(leftRally, portal),
    expected, byKey);
  const recall = (Order, expected, byKey) => rallyCommand(state, peer, orders, 'camp-recall', {Rally: leftRally, Order},
    expected, byKey);
  const near = {near: 500};
  const membersOf = () => {
    const [{Members}] = audit(peer).Orders;
    return ownPeople(reading(peer).world).filter(({Id}) => Members.includes(Id));
  };
  // This order comes before anybody was outside. An archer who comes home stops right beside the border, and a squad
  // with him is outside after one step. The squad walks from the send on, so the judge reads every record up to the
  // recall and not one place at one moment.
  const early = await send('Accepted');
  const short = rally().Order;
  const called = await recall(short, 'Accepted');
  requireRule('endedInside', endedInside({order: short, recalledAt: called.at,
    rows: returnRows(auditRows(peer), span.rows(), 'Left')}));
  assert.deepEqual([rally().State, rally().Order], ['None', null], 'an order that ends inside the border is gone');

  // The next share of the free warriors comes while the squad is on its way home.
  const [HalfWay, HomeWay] = [13_000, 12_000];
  const mark = () => RebalanceMs - reading(peer).now % RebalanceMs;
  await watchTo(state, peer, reading(peer).now + (mark() + RebalanceMs - HalfWay - 3000) % RebalanceMs, near);

  const one = await send('Accepted');
  const Order = rally().Order;
  await watchTo(state, peer, one.at + HalfWay, near);
  assert(membersOf().every(({X}) => X < reading(peer).world.CampLeft), 'the whole squad is outside the border');
  const back = await recall(Order, 'Accepted', true);
  assert.deepEqual([rally().State, rally().OnTheWay], ['Returning', SquadSize], 'all eight are on their way home');
  await recall(Order, 'SquadReturning');
  await waitAudit(state, peer, () => rally().Ready >= SquadSize || rally().State === 'None', 'eight others are ready',
    {near: 300, limitMs: HomeWay});
  const others = rally();
  assert.deepEqual([others.State, others.Ready >= SquadSize], ['Returning', true], 'eight others are ready');
  await send('SquadReturning');
  const home = await settle(state, peer, 'the squad is home', ({world}) => rallyOf(world, leftRally).State
    === 'None', 25_000, 300);

  const three = await send('Accepted');
  const third = rally().Order;
  await watchTo(state, peer, three.at + 15_000, near);
  const blow = await portalHit(state, peer, portal, lethal);
  const T0 = requireTime(portalOf(blow.audit, portal).DestroyedAt, three.at, three.at + 20_000, 'the destruction');
  await recall(third, 'SquadReturning');
  const free = await settle(state, peer, 'the third squad is home', ({world}) => rallyOf(world, leftRally).State
    === 'None', 40_000, 500);
  const records = span.rows();
  span.stop();
  const rows = auditRows(peer);
  requireRule('rallyCharge', rules.rallyCharge({orders}));
  const turns = {returned: [Order, third], rows: returnRows(rows, records, 'Left')};
  requireRule('returnOnce', returnOnce(turns));
  assert(!turns.rows.some(row => row.Order === short && row.State !== 'Out'), 'the short order never returned');
  const kept = keptOf(rows, records);
  assert.deepEqual([...new Set(kept.map(row => row.Id))], [short, Order, third], 'all three orders were judged');
  requireRule('squadKept', squadKept(kept));
  const members = new Set(rows.flatMap(row => row.Orders.flatMap(order => order.Members)));
  for (const Id of members) {
    requireRule('noJump', noJump({Id, speed: WalkSpeed, series: records.flatMap(({Elapsed, People}) => {
      const person = People.find(entry => entry.Id === Id);
      return person ? [{Elapsed, X: person.X}] : [];
    })}));
  }
  const last = await freshAudit(state, peer);
  assert.deepEqual([portalOf(last, next).Health, last.Orders], [portalOf(last, next).Maximum, []],
    'nobody goes on to the next portal');
  const farthest = Math.min(...records.filter(row => row.Elapsed >= T0).flatMap(row => row.People)
    .filter(person => members.has(person.Id)).map(person => person.X));
  assert(farthest > -100_000, 'nobody passes the ruin: ' + farthest);
  // The run is left with the inventory open, so the way out through a panel is seen in the running game.
  await camp.helpers.tap(state, peer, key.inventory);
  const left = await leaveFrom(state, peer, 'panel');
  return campaignEvidence(state, 'campaign.headless.returns', peer, {opening: opening.frame,
    warriors: crewed.warriors.length, ready, orders, first: {Order: short, sentAt: early.at, reason:
      'recall inside the border'}, second: {Order, sentAt: one.at, reason: 'recall', recalledAt: back.at, others,
      freeAt: home.now},
    third: {Order: third, sentAt: three.at, reason: 'the portal was destroyed', destroyedAt: T0, freeAt: free.now},
    farthest, judged: kept.length, left, end: requireTime(last.Elapsed, 0, 590_000, 'the end')});
}

// Leaves a run from the surface that the row wants to prove. `resetRun` fails when it cannot leave.
async function leaveFrom(state, peer, surface) {
  await seen(state, peer, row => surfaceOf(row) === surface, 'the surface ' + surface);
  await resetRun(state);
  assert.equal(surfaceOf(newest(peer)), 'menu', 'the run was left from the ' + surface);
  return surface;
}

// ---------------------------------------------------------------------------------------------------------------
// The two ends of a run.

const endOf = () => ({At: nullable('number'), Day: nullable('number')});
// Each end comes at most once, keeps its time and day, and never shares its moment with the other one. The cues say
// the same: one for each end.
const outcomeOnce = judge({rows: [{Elapsed: 'number', Victory: endOf(), Defeat: endOf()}], cues: ['text']},
  ({rows, cues}) => {
    const last = rows.at(-1);
    const broken = first(rows, (row, index) => first(['Victory', 'Defeat'], name => {
      const [now, before] = [row[name], index ? rows[index - 1][name] : null];
      if ((now.At === null) !== (now.Day === null)) return name + ' at ' + now.At + ' on day ' + now.Day;
      return before && before.At !== null && (before.At !== now.At || before.Day !== now.Day)
        ? name + ' changed from ' + before.At + ', day ' + before.Day + ', to ' + now.At + ', day ' + now.Day : null;
    }) ?? (row.Victory.At !== null && row.Victory.At === row.Defeat.At ? 'both ends came at ' + row.Victory.At
      : row.Defeat.At !== null && row.Victory.At > row.Defeat.At ? 'the victory at ' + row.Victory.At
        + ' came after the defeat at ' + row.Defeat.At : null));
    if (broken) return broken;
    const named = [['Victory', 'outcome.victory'], ['Defeat', 'outcome.defeat']];
    const count = named.find(([name, route]) => cues.filter(cue => cueName(cue) === 'Campaign:' + route).length
      !== Number(last[name].At !== null));
    if (count) return cues.length + ' cues do not fit the end ' + count[0] + ' at ' + last[count[0]].At;
    return last.Victory.At === null && last.Defeat.At === null ? 'no end came' : null;
  });

// A stand-in has no public health. The buildings are here too, so somebody stays to be compared after the last death.
const bodies = () => ({Id: 'text', X: 'number', Health: nullable('number')});
// Nothing moves, heals, earns or grows older after the end of a run. The records show places, buildings and money.
// The health of a person or a zombie is not public, so it comes from the audit: `facts` holds the row of the defeat and
// every row after it. The game writes a new one as soon as a health changes.
const StillRecords = 20;
const frozen = judge({from: 'number', rows: [{Elapsed: 'number', Money: 'number', Bodies: [bodies()]}],
  facts: [{Elapsed: 'number', Health: {}}]},
  ({from, rows, facts}) => {
    const [end] = facts;
    const changed = first(facts, ({Elapsed, Health}) => {
      const other = [...new Set([...Object.keys(end.Health), ...Object.keys(Health)])]
        .find(id => Health[id] !== end.Health[id]);
      return other ? other + ' has health ' + Health[other] + ' at ' + Elapsed + ', and ' + end.Health[other]
        + ' at the defeat' : null;
    });
    if (changed) return changed;
    const still = rows.slice(from);
    if (from < 0 || still.length < StillRecords) return Math.max(0, still.length) + ' records after the end';
    const [start] = still;
    return first(still.slice(1), row => {
      if (row.Elapsed !== start.Elapsed) return 'host time went on from ' + start.Elapsed + ' to ' + row.Elapsed;
      if (row.Money !== start.Money) return 'the money went from ' + start.Money + ' to ' + row.Money;
      const ids = list => list.map(body => body.Id).sort().join();
      if (ids(row.Bodies) !== ids(start.Bodies)) return 'somebody came or went at ' + row.Elapsed;
      const other = row.Bodies.find(body => {
        const old = start.Bodies.find(entry => entry.Id === body.Id);
        return old.X !== body.X || old.Health !== body.Health;
      });
      return other ? other.Id + ' changed to ' + other.X + ' with health ' + other.Health : null;
    });
  });

const ownState = () => ({Elapsed: 'number', Dismissed: 'flag', VictoryAt: 'number', VictoryDay: 'number', X: 'number',
  Health: 'number', Money: 'number', Items: [itemShape()]});
// Continue closes the card. The player keeps his place, his health, his things and his money, and time only goes on.
const onlyDismissed = judge({before: ownState(), after: ownState()}, ({before, after}) => {
  if (before.Dismissed) return 'the card was closed before';
  if (!after.Dismissed) return 'the card is still open';
  if (after.Elapsed < before.Elapsed) return 'host time went back to ' + after.Elapsed;
  const other = ['VictoryAt', 'VictoryDay', 'X', 'Health', 'Money'].find(name => before[name] !== after[name]);
  return other ? other + ' changed from ' + before[other] + ' to ' + after[other]
    : JSON.stringify(before.Items) !== JSON.stringify(after.Items) ? 'the items changed' : null;
});

const endSample = (Elapsed, victory, defeat) => ({Elapsed, Victory: {At: victory, Day: victory && 1},
  Defeat: {At: defeat, Day: defeat && 2}});
const stateSample = (Elapsed, Dismissed) => ({Elapsed, Dismissed, VictoryAt: 900, VictoryDay: 1, X: 3000, Health: 100,
  Money: 0, Items: [itemSample(1)]});

Object.assign(judges, {
  outcomeOnce: {judge: outcomeOnce, mayBeEmpty: [], good: {rows: [endSample(800, null, null), endSample(900, 900, null),
    endSample(2000, 900, 2000)], cues: ['7:Campaign:outcome.victory', '9:Campaign:outcome.defeat']}},
  frozen: {judge: frozen, mayBeEmpty: [], good: {from: 1, rows: Array.from({length: StillRecords + 1}, (_, index) => ({
    Elapsed: index ? 2000 : 1000, Money: 5, Bodies: [{Id: 'zombie-1', X: index ? 700 : 500, Health: 65}]})),
    facts: [2000, 2000].map(Elapsed => ({Elapsed, Health: {'zombie-1': 65}}))}},
  onlyDismissed: {judge: onlyDismissed, mayBeEmpty: [], good: {before: stateSample(1000, false),
    after: stateSample(1100, true)}},
});

// Nobody is where an arrow from the stand-in at -40 u can meet him before the main building. The arrow comes down over
// the last 2 u, and it is low only beside the bow. People who wait at -3 u do not stop it.
const StandIn = -40_000;
function clearForMain(row) {
  return ownPeople(reading.of(row).world).every(({X}) => !(X > -2500 && X <= 0)
    && Math.abs(X - StandIn) >= 2000);
}

const endRows = rows => rows.map(({Elapsed, Outcome}) => ({Elapsed, Victory: {At: Outcome.VictoryAt,
  Day: Outcome.VictoryDay}, Defeat: {At: Outcome.DefeatAt, Day: Outcome.DefeatDay}}));

// The cues of the two ends in all records of a run, each once.
function outcomeCues(state, peer, before) {
  const cues = new Set();
  const span = quietSpan(state, peer, before);
  return {read: () => {
    for (const row of span()) for (const cue of row.cues) if (/:outcome\.(?:victory|defeat)$/.test(cue)) cues.add(cue);
    return [...cues];
  }, stop: span.stop};
}

// One step of host time that may end the run. Time stands still after the end, so the step waits for either of both.
async function stepToEnd(state, peer, size) {
  const ended = () => settledRead(() => audit(peer))?.Outcome.DefeatAt != null;
  if (ended()) return true;
  const before = reading(peer).now;
  (state.steps ??= []).push({before, size, reason: 'towards the end'});
  await inject(state, peer, {action: 'fixture-step', Elapsed: size});
  await seen(state, peer, row => row.survivors?.Brief.Elapsed >= before + size || ended(), 'the step or the end');
  await freshAudit(state, peer);
  return ended();
}

// The lost run for `frozen`: the places of everybody, the buildings and the money of each complete record, and the health
// of everybody in every audit row from the defeat on.
async function stillRecords(state, peer, from) {
  const frames = framesAfter(peer, from);
  await seen(state, peer, row => row.frame > from.frame + 2 * StillRecords, 'the records after the end');
  await freshAudit(state, peer);
  const lost = auditRows(peer).filter(row => row.Outcome.DefeatAt !== null);
  const rows = frames().filter(entry => entry.survivors && reading.of(entry).world).map(entry => {
    const {world, now} = reading.of(entry);
    return {Elapsed: now, Money: money(entry) ?? 0, Bodies: [...[...world.Actors.map(({Id, X}) => ({Id, X})),
      ...world.Hostiles.flatMap(chunk => chunk.Ids.map((Id, index) => ({Id, X: chunk.X[index] * 10})))]
      .map(body => ({...body, Health: null})),
      ...world.Sites.map(({Id, X, Health}) => ({Id, X, Health}))]};
  });
  return {from: 0, rows, facts: lost.map(({Elapsed, People, Zombies}) => ({Elapsed,
    Health: Object.fromEntries([...People, ...Zombies].map(({Id, Health}) => [Id, Health]))}))};
}

// Three requests that a player can give in a living run: a job, a recruit and a squad. `livingRun` proves that the game
// takes each of them, so after a defeat only the end of the run refuses them.
const lostOrders = (state, peer) => {
  const content = campaignContent(state.root);
  const {row, world} = reading(peer);
  const [{Id: Survivor, Role: From}] = [...unassigned(row), ...world.People];
  return [['camp-role', {Survivor, From, Role: gathererRole, Price: rolePrice(content, gathererRole)}],
    ['camp-recruit', {Price: recruitPrice(content)}], ['camp-assault', sendTerms(leftRally, 'left.portal.1')]];
};

// The lost run shows its screen and nothing else, and it answers no order and no key.
// `more` are the other keys that the player gave to an action.
async function requireLost(state, peer, expected, more = []) {
  const shown = await seen(state, peer, row => row.campaign?.Outcome?.Screen === true, 'the defeat screen');
  const {Day, Causes, EarlierVictoryDay} = shown.campaign.Outcome;
  assert.deepEqual({Day, Causes, EarlierVictoryDay}, expected, 'the defeat screen');
  const still = await stillRecords(state, peer, shown);
  requireRule('frozen', frozen(still));
  const refused = {};
  // After the last death the player has no survivor who could give an order. He can only ask for a new one.
  const [orders, answer] = reading(peer).brief.Survivor ? [lostOrders(state, peer), 'AccessLost'] : [[['respawn', {}]],
    'Defeated'];
  for (const [kind, request] of orders) {
    const {runAction: {status}} = await campAction(state, peer, kind, request);
    assert.equal(status, answer, kind + ' after the end');
    refused[kind] = status;
  }
  const before = newest(peer);
  for (const [name, code] of [['E', key.interact], ['I', key.inventory], ['M', MapKey], ...more,
    ['Escape', key.escape]]) {
    const {frame} = newest(peer);
    await camp.helpers.tap(state, peer, code);
    const after = await seen(state, peer, row => row.frame > frame + 3, 'after ' + name);
    assert.deepEqual([surfaceOf(after), after.runMenu.Open, after.campaign.Map.Open, after.campWindow?.Open ?? false,
      after.campWindow?.Site ?? null, after.inventoryOpen], ['screen', false, false, false, null, false],
    name + ' opens nothing');
  }
  const later = await stillRecords(state, peer, before);
  requireRule('frozen', frozen({...later, rows: [...still.rows, ...later.rows]}));
  return {Day, Causes, EarlierVictoryDay, refused, still: still.rows.length + later.rows.length,
    at: still.rows[0].Elapsed};
}

const MapKey = 77;
// The keys that work inside menus. The row gives them to two actions of the world, and its screens still get them.
const [TabKey, KeypadEnter, LeftKey, RightKey, DownKey] = [4194306, 4194310, 4194319, 4194321, 4194322];
const menuKeys = [['Map', 'Secondary', key.enter], ['Inventory', 'Secondary', KeypadEnter]];
const menuCodes = {tab: TabKey, left: LeftKey, right: RightKey, up: UpKey, down: DownKey};
const fields = ['Primary', 'Secondary'];

// Uses the controls page of the start menu as a player does: Up from the first row goes over Back and Reset to the last
// action. `keys` names the action, its field and the new key; without them the shipped buttons come back. Until then
// `changedKeys` tells the reset who has other buttons, also when a step of this function fails.
async function setKeys(state, peer, keys = null) {
  if (keys) state.changedKeys = peer;
  const menu = (predicate, label) => seen(state, peer, row => row.runMenu && predicate(row.runMenu), label);
  await network.activate(peer, state, Date.now() + 5000, 'Menu/Settings');
  await menu(({Page, Focused}) => Page === 'Settings' && Focused === 'Sound', 'the settings page');
  for (const entry of ['Picture', 'Controls']) {
    await camp.helpers.tap(state, peer, DownKey);
    await menu(({Focused}) => Focused === entry, 'the way to the controls over ' + entry);
  }
  await camp.helpers.tap(state, peer, key.enter);
  await menu(({Page}) => Page === 'Controls', 'the controls page');
  const upTo = async (at, label) => {
    for (let step = 0; step < 20 && !at(newest(peer).runMenu); step++) {
      const {frame} = newest(peer);
      await camp.helpers.tap(state, peer, UpKey);
      await seen(state, peer, row => row.frame > frame + 1, 'one row up');
    }
    await menu(at, label);
  };
  for (const [action, field, code] of keys ?? []) {
    await upTo(({BindingAction}) => BindingAction === action, 'the row of ' + action);
    if (newest(peer).runMenu.BindingField !== field) {
      await camp.helpers.tap(state, peer, field === 'Primary' ? LeftKey : RightKey);
    }
    await menu(({BindingField}) => BindingField === field, field + ' of ' + action);
    await camp.helpers.tap(state, peer, key.enter);
    await menu(({Listening}) => Listening, action + ' waits for a key');
    await camp.helpers.tap(state, peer, code);
    await menu(({Bindings}) => Bindings[action][fields.indexOf(field)] === code, 'the new key of ' + action);
  }
  if (keys === null) {
    await upTo(({Focused}) => Focused === 'Reset', 'Reset');
    await camp.helpers.tap(state, peer, key.enter);
    await menu(({Bindings}) => Bindings.Map[0] === MapKey
      && menuKeys.every(([action]) => Bindings[action][1] === null), 'the shipped buttons');
  }
  const {runMenu: {Bindings}} = newest(peer);
  await camp.helpers.tap(state, peer, key.escape);
  await menu(({Page, Focused}) => Page === 'Settings' && Focused === 'Controls', 'the settings again');
  await camp.helpers.tap(state, peer, key.escape);
  await menu(({Open}) => !Open, 'the start menu');
  if (!keys) state.changedKeys = null;
  return Object.fromEntries(menuKeys.map(([action]) => [action, Bindings[action]]));
}

// With a menu key on Inventory the button of the open map still gets that key. The key of the map closes the map too.
async function menuKeysOnTheMap(state, peer) {
  const closed = [];
  for (const [name, code] of [['Close', KeypadEnter], ['Map', key.enter]]) {
    await camp.helpers.tap(state, peer, MapKey);
    const {frame} = await seen(state, peer, row => surfaceOf(row) === 'map', 'the map before ' + name);
    await seen(state, peer, row => row.frame > frame + 3, 'the focus on the button');
    await camp.helpers.tap(state, peer, code);
    await seen(state, peer, row => surfaceOf(row) === 'play', 'no map after ' + name);
    closed.push(name);
  }
  return closed;
}

// A dead player takes the next survivor with the keyboard alone. The driver never asks for the focus, so the keys
// of `way` must lead from the card to Respawn, also when the player gave them to an action.
async function respawnByKeys(state, peer, way, codes) {
  for (const code of codes) await camp.helpers.tap(state, peer, code);
  const {frame} = newest(peer);
  const after = await seen(state, peer, row => row.frame > frame + 3, 'after ' + way);
  assert.deepEqual([surfaceOf(after), after.spectator?.Visible], ['play', true], way + ' stays on the card');
  await camp.helpers.tap(state, peer, key.enter);
  await seen(state, peer, row => reading.of(row).brief?.Survivor && !row.spectator?.Visible,
    'the successor after ' + way + ' and Enter');
}

// The others stop 4 u from the fire. A near step of 1,000 ms would carry them 3 u on, into the way of the arrows, so
// they come home in short steps.
async function gather(state, peer) {
  const waits = person => person.ControllerSlot !== null || person.AtMainBuilding;
  await settle(state, peer, 'everybody is at the fire', ({world}) => world.People.every(waits), 20_000, 250);
}

async function fallenMain(state) {
  const {peer, first: opening} = await enterCampaign(state, 'solo', 'camp');
  const content = campaignContent(state.root);
  const heard = outcomeCues(state, peer, newest(peer));
  await gather(state, peer);
  const mapClosedBy = await menuKeysOnTheMap(state, peer);
  await walk(state, peer, 3000, 'behind the main building');
  const damage = camp.helpers.bowDamage(content);
  const {maximumHealth: full} = camp.helpers.tierOf(content, 'main-1');
  const [Needed, Arrows] = [Math.ceil(full / damage), 30];
  const shots = await camp.helpers.volley(state, peer, 'main', Needed - 1, clearForMain, 'the main building');
  await pass(state, peer, 500, 'the last arrows fly');
  const standing = siteOf(reading(peer).world, 'main').Health;
  let count = shots.length;
  let ended = false;
  while (!ended && count < Arrows) {
    await camp.helpers.waitCamp(state, peer, clearForMain, 'nobody before the main building', {limitMs: 30_000});
    await strikeSite(state, peer, 'main', true);
    count++;
    for (const size of [1000, 800]) ended ||= await stepToEnd(state, peer, size);
  }
  if (!ended) throw new Error('CAMPAIGN_ARROWS ' + siteOf(reading(peer).world, 'main').Health + ' left');
  const {Outcome, People} = await freshAudit(state, peer);
  assert.deepEqual([Outcome.MainDestroyed, Outcome.NoSurvivors, Outcome.DefeatDay, People.length], [true, false, 1,
    content.run.startingSurvivors], 'the main building fell and everybody lives');
  const lost = await requireLost(state, peer, {Day: 1, Causes: ['MainDestroyed'], EarlierVictoryDay: null});
  const once = {rows: endRows(auditRows(peer)), cues: heard.read()};
  heard.stop();
  requireRule('outcomeOnce', outcomeOnce(once));
  requireTime(lost.at, 0, 300_000, 'the end of the first run');
  return {peer, opening: opening.frame, mapClosedBy, shots: count, standing, Outcome, lost, cues: once.cues,
    left: await leaveFrom(state, peer, 'screen')};
}

// Eight survivors, so that a dead player can take each way to Respawn once. A new camp has six people and no place for
// more, so three of them build the barracks first.
async function eightPeople(state, peer, content, count) {
  await toMain(state, peer);
  await withdraw(state, peer, 1);
  await hireWorkers(state, peer, content);
  const built = await orderSite(state, peer, content, camp.helpers.barracksId, 'camp-build');
  await waitWorks(state, peer, [built], built.at + 60_000);
  await toMain(state, peer);
  while (reading(peer).world.People.length < count) await recruitOne(state, peer, content);
}

// The stand-in looks east, to the camp, and strikes only what stands there within its reach.
const struckAt = (gap, reach) => gap > 0 && gap <= reach;

// On a busy computer the key goes up late, and the survivor walks past its place. It walks again until it stands right.
async function standBefore(state, peer, enemy, reach) {
  const ended = () => (settledRead(() => audit(peer))?.Outcome.DefeatAt ?? null) !== null;
  let gap = null;
  for (let tries = 0; tries < 6; tries++) {
    const {X} = reading(peer).world.Actors.find(actor => actor.Id === enemy);
    const {brief} = await walk(state, peer, X + 900, 'the stand-in', ended);
    if (ended()) return;
    gap = brief.Survivor.X - X;
    if (struckAt(gap, reach)) return;
  }
  throw new Error('CAMPAIGN_STAND_IN the survivor stands ' + gap + ' from ' + enemy);
}

// The place of a survivor from the stand-in. A blow of its club pushes him 0.4 u away (specification 17.15).
const gapTo = (peer, enemy) => reading(peer).brief.Survivor.X
  - reading(peer).world.Actors.find(actor => actor.Id === enemy).X;

async function lastDeath(state) {
  const {peer} = await enterCampaign(state, 'solo', 'camp');
  const content = campaignContent(state.root);
  const heard = outcomeCues(state, peer, newest(peer));
  const [Lives, Until] = [8, 280_000];
  await eightPeople(state, peer, content, Lives);
  const club = content.combat.attacks.find(attack => attack.attackId === 'weapon.club');
  // Three buttons lie on the card. Once round leads back to Respawn and never to the card itself.
  const ways = [['Tab', [TabKey]], ['Down', [DownKey]], ['Up', [UpKey]], ['Left', [LeftKey]], ['Right', [RightKey]],
    ['Tab once round', Array(4).fill(TabKey)], ['the arrows once round', [DownKey, DownKey, RightKey, LeftKey, UpKey]]];
  const lives = [];
  let ended = false;
  while (!ended) {
    const living = (await freshAudit(state, peer)).People.length;
    if (lives.length >= Lives || reading(peer).now > Until) {
      throw new Error('CAMPAIGN_DEFEAT_LIVES ' + living + ' left');
    }
    const {Id} = reading(peer).brief.Survivor;
    const [enemy, reach] = ['fixture.camp.melee', club.reachUnits * SubunitsPerUnit];
    let blows = 0;
    const alive = () => audit(peer).People.some(person => person.Id === Id);
    while (alive()) {
      if (!struckAt(gapTo(peer, enemy), reach)) await standBefore(state, peer, enemy, reach);
      const before = newest(peer);
      await inject(state, peer, {action: 'fixture-attack', Target: 'fixture.camp.melee'});
      const result = await receipt(state, peer, 'fixture-attack', before, 'a blow');
      assert.equal(result.runAction.status, 'Accepted', 'a blow at ' + Id);
      blows++;
      if (blows > 12) throw new Error('CAMPAIGN_DEFEAT_LIVES ' + Id + ' stands after ' + blows + ' blows');
      ended = await stepToEnd(state, peer, club.intervalSeconds * 1000);
    }
    lives.push({Id, blows, at: reading(peer).now});
    if (ended) break;
    const row = await freshAudit(state, peer);
    assert.deepEqual([row.Outcome.DefeatAt, row.People.length], [null, living - 1], 'the run goes on without ' + Id);
    await pass(state, peer, 1000, 'the respawn delay');
    await seen(state, peer, entry => entry.spectator?.CanRespawn, 'Respawn is offered');
    const [way, codes] = ways[(lives.length - 1) % ways.length];
    await respawnByKeys(state, peer, way, codes);
    lives.at(-1).way = way;
  }
  const {Outcome, People} = await freshAudit(state, peer);
  assert.deepEqual([Outcome.MainDestroyed, Outcome.NoSurvivors, Outcome.DefeatDay, People.length], [false, true, 1, 0],
    'nobody lives and the main building stands');
  const lost = await requireLost(state, peer, {Day: 1, Causes: ['NoSurvivors'], EarlierVictoryDay: null},
    [['Tab', TabKey]]);
  assert.equal(newest(peer).spectator?.CanRespawn ?? false, false, 'no Respawn after the end');
  const once = {rows: endRows(auditRows(peer)), cues: heard.read()};
  heard.stop();
  requireRule('outcomeOnce', outcomeOnce(once));
  requireTime(lost.at, 0, 300_000, 'the end of the second run');
  assert.deepEqual(lives.map(({way}) => way), [...ways.map(([way]) => way), undefined], 'every way to Respawn');
  return {peer, lives, Outcome, main: siteOf(reading(peer).world, 'main').Health, lost, cues: once.cues,
    left: await leaveFrom(state, peer, 'screen')};
}

// The same three requests in a run that goes on, where the game takes every one.
async function livingRun(state) {
  const {peer} = await enterCampaign(state, 'solo', 'camp-siege');
  const [role, recruit, assault] = lostOrders(state, peer);
  const taken = {};
  const send = async ([kind, request]) => {
    taken[kind] = (await campAction(state, peer, kind, request, 'Accepted')).runAction.status;
  };
  await toMain(state, peer);
  await withdraw(state, peer, 1);
  await send(role);
  await send(recruit);
  await readySide(state, peer, 'Left', SquadSize);
  await walk(state, peer, -76_500, 'the first left portal');
  await sample(state, peer, row => rallyOf(reading.of(row).world, leftRally).Next === assault[1].Target,
    'the portal is known');
  await atRally(state, peer, leftRally);
  await send(assault);
  const {Orders} = await freshAudit(state, peer);
  assert.deepEqual(Orders.map(order => order.PortalId), [assault[1].Target], 'the squad is out');
  return {taken, end: requireTime(reading(peer).now, 0, 300_000, 'the end of the living run')};
}

async function defeat(state) {
  const living = await livingRun(state);
  await resetRun(state);
  // From here Enter also belongs to Map and the keypad Enter to Inventory. Enter still presses Respawn and the buttons
  // of both defeat screens, which is how the driver leaves them.
  const keys = await setKeys(state, state.peers[0], menuKeys);
  const {peer, ...first} = await fallenMain(state);
  // In the second run Map has Tab too, so both keys that lead a dead player to his next survivor are keys of the map.
  const onTab = await setKeys(state, peer, [['Map', 'Primary', TabKey]]);
  const {peer: again, ...second} = await lastDeath(state);
  assert.equal(again, peer, 'one process');
  const shipped = await setKeys(state, peer);
  return campaignEvidence(state, 'campaign.headless.defeat', peer, {living, keys, first, onTab, second, shipped});
}

// The state of the player for `onlyDismissed`.
async function ownStateOf(state, peer) {
  const row = await freshAudit(state, peer);
  const {brief, now, row: record} = reading(peer);
  const own = row.People.find(person => person.Id === brief.Survivor.Id);
  return {Elapsed: now, Dismissed: row.Outcome.Dismissed, VictoryAt: row.Outcome.VictoryAt,
    VictoryDay: row.Outcome.VictoryDay, X: brief.Survivor.X, Health: own.Health, Money: money(record),
    Items: own.Items};
}

// Closes the card with the method behind its button and gives the answer of the game.
async function continueRun(state, peer) {
  const submitted = await inject(state, peer, {action: 'campaign-continue'});
  const last = newest(peer).campaignContinue?.sequence ?? 0;
  const row = await seen(state, peer, entry => (entry.campaignContinue?.sequence ?? 0) > 0
    && entry.campaignContinue.sequence >= Math.max(last, submitted ?? 0), 'the answer to Continue');
  return row.campaignContinue;
}

const WaitingPlace = -30_000;
async function victoryRun(state) {
  const {peer, first: opening} = await enterCampaign(state, 'solo', 'camp-last-portal');
  const content = campaignContent(state.root);
  const portal = 'right.portal.1';
  const [HitAt, Dawn, End] = [840_000, (content.time.daylightSeconds + content.time.nightSeconds) * 1000, 1_100_000];
  const heard = outcomeCues(state, peer, newest(peer));
  assert.equal(auditRows(peer)[0].Portals.filter(entry => entry.DestroyedAt !== null).length, 5, 'five portals fell');
  await passTo(state, peer, HitAt, clockEdges(content, End));
  const quiet = await freshAudit(state, peer);
  assert.deepEqual([quiet.Outcome.VictoryAt, quiet.Outcome.DefeatAt, quiet.Waves.length], [null, null, 0],
    'five destroyed portals are no victory');
  await portalHit(state, peer, portal, 1);
  const crowd = await waitAudit(state, peer, row => row.Zombies.length >= 3, 'three living zombies', {near: 500});
  const release = crowd.Waves[0];
  assert(release.Released >= 3 && release.Released < release.Inputs.Count, 'the release still runs');

  const silent = silence(state, peer);
  const blow = await portalHit(state, peer, portal, lethal);
  const {Outcome: won} = blow.audit;
  assert.deepEqual([won.VictoryAt, won.VictoryDay, won.Dismissed, won.DefeatAt, portalOf(blow.audit, portal)
    .DestroyedAt], [won.VictoryAt, 1, false, null, won.VictoryAt], 'the sixth portal brings the victory');
  assert.deepEqual(blow.audit.Waves, [], 'the rest never comes and nobody retaliates');
  const last = auditRows(peer).findLast(row => row.Elapsed < won.VictoryAt);
  const belongings = row => row.Zombies.map(({Id, Items}) => ({Id, Items}));
  assert.deepEqual(belongings(blow.audit).slice(0, last.Zombies.length), belongings(last), 'every zombie keeps all');
  const card = await seen(state, peer, row => row.campaign.Outcome?.Card === true, 'the victory card');
  assert.deepEqual([card.campaign.Outcome.Day, card.campaign.Outcome.Screen], [1, false], 'the card names day 1');

  // Play goes on around the card. One Escape closes the camp window and leaves the card where it is.
  const from = reading(peer);
  await walk(state, peer, from.brief.Survivor.X + 1500, 'beside the card');
  await toMain(state, peer);
  await camp.helpers.openCamp(state, peer);
  await camp.helpers.closeCamp(state, peer);
  const beside = await seen(state, peer, row => surfaceOf(row) === 'card', 'the card after the window');
  assert.equal(beside.runMenu.Open, false, 'one Escape opens no menu');
  assert(reading(peer).now > from.now, 'host time runs on');
  const texts = silent.span();
  silent.span.stop();
  const extra = texts.flatMap(row => row.notices.filter(text => !silent.before.notices.includes(text)));
  assert.deepEqual([...new Set(extra)], [], 'no notice of a destruction');

  const before = await ownStateOf(state, peer);
  const closed = await continueRun(state, peer);
  await seen(state, peer, row => surfaceOf(row) === 'play', 'the card is gone');
  const after = await ownStateOf(state, peer);
  assert.equal(closed.closed, true, 'Continue closes the card');
  requireRule('onlyDismissed', onlyDismissed({before, after}));
  const again = await continueRun(state, peer);
  const same = await ownStateOf(state, peer);
  assert.deepEqual([again.closed, again.sequence > closed.sequence, {...same, Elapsed: 0}], [false, true,
    {...after, Elapsed: 0}], 'a second Continue changes nothing');

  // The zombies need more than 30 s to the main building. The player waits so far on the other side of it that nobody
  // who fights there sees him.
  await walk(state, peer, WaitingPlace, 'away from the zombies');
  await watchTo(state, peer, Dawn - 2000);
  await watchTo(state, peer, Dawn + 2000, {near: 300});
  const morning = auditRows(peer).find(row => row.Elapsed >= Dawn);
  const evening = auditRows(peer).findLast(row => row.Elapsed < Dawn);
  assert(evening.Zombies.length > 0 && morning.Zombies.length > 0, 'zombies live over the dawn');
  assert.deepEqual([...evening.Zombies, ...morning.Zombies].filter(zombie => zombie.Mode !== 'Attack'), [],
    'nobody goes home');
  assert.equal(heard.read().length, 1, 'one victory cue and no second one');

  let shots = 0;
  let ended = false;
  while (!ended) {
    requireTime(reading(peer).now, 0, End, 'the defeat after the victory');
    const {row} = reading(peer);
    if (shots < 30 && clearForMain(row)) {
      await strikeSite(state, peer, 'main', true);
      shots++;
    }
    for (const size of [1000, 300]) ended ||= await stepToEnd(state, peer, size);
  }
  const {Outcome} = await freshAudit(state, peer);
  assert.deepEqual([Outcome.VictoryAt, Outcome.VictoryDay, Outcome.DefeatDay, Outcome.MainDestroyed],
    [won.VictoryAt, 1, 2, true], 'the defeat comes later and the victory stays');
  const lost = await requireLost(state, peer, {Day: 2, Causes: causesOf(Outcome).split('+'), EarlierVictoryDay: 1});
  const once = {rows: endRows(auditRows(peer)), cues: heard.read()};
  heard.stop();
  requireRule('outcomeOnce', outcomeOnce(once));
  return {peer, opening: opening.frame, quietUntil: quiet.Elapsed, release, won, zombies: belongings(blow.audit),
    dismissal: {before, after, closed, again}, dawn: {before: evening.Elapsed, after: morning.Elapsed,
      zombies: morning.Zombies.map(({Id, Mode, X}) => ({Id, Mode, X}))}, shots, Outcome, lost, cues: once.cues,
    left: await leaveFrom(state, peer, 'screen')};
}

// A second short run is left from the open card, as the button of the card for the main menu does it.
async function cardRun(state) {
  const {peer} = await enterCampaign(state, 'solo', 'camp-last-portal');
  const blow = await portalHit(state, peer, 'right.portal.1', lethal);
  assert.equal(blow.audit.Outcome.VictoryAt === null, false, 'the victory of the second run');
  return {peer, VictoryAt: blow.audit.Outcome.VictoryAt, left: await leaveFrom(state, peer, 'card')};
}

async function victory(state) {
  const {peer, ...first} = await victoryRun(state);
  const {peer: again, ...second} = await cardRun(state);
  assert.equal(again, peer, 'one process');
  return campaignEvidence(state, 'campaign.headless.victory', peer, {first, second});
}

// ---------------------------------------------------------------------------------------------------------------
// Exploration.

const RevealUnits = 24_000;
const pairsOf = spans => spans.flatMap((from, index) => index % 2 === 0 ? [[from, spans[index + 1]]] : []);

// The last row is one in which everybody stands: the ground then ends 24 u behind the farthest place that somebody
// has visited, or at the edge of the map. Known ground is never lost.
const revealed = judge({edges: ['number'], rows: [{Elapsed: 'number', Spans: spanShape(),
  People: [{Id: 'text', X: 'number'}]}]}, ({edges, rows}) => {
  const lost = first(rows, ({Elapsed, Spans}, index) => {
    if (Spans.length % 2) return 'an open span at ' + Elapsed;
    const gone = index && pairsOf(rows[index - 1].Spans).find(([from, to]) => !pairsOf(Spans)
      .some(([low, high]) => low <= from && high >= to));
    return gone ? 'the ground ' + gone.join(' to ') + ' shrank at ' + Elapsed : null;
  });
  if (lost) return lost;
  const places = rows.flatMap(row => row.People.map(person => person.X));
  const ends = [Math.max(edges[0], Math.ceil(places.reduce((low, x) => Math.min(low, x)) - RevealUnits)),
    Math.min(edges[1], Math.floor(places.reduce((high, x) => Math.max(high, x)) + RevealUnits))];
  const {Spans} = rows.at(-1);
  // Everybody walks, so the ground has no hole in any record. Somebody who walks over one later would hide it.
  const hole = rows.find(row => row.Spans.length !== 2);
  if (hole) return 'the ground has a hole from ' + hole.Spans[1] + ' to ' + hole.Spans[2] + ' at ' + hole.Elapsed;
  return Spans[0] !== ends[0] || Spans[1] !== ends[1]
    ? 'the ground goes from ' + Spans[0] + ' to ' + Spans[1] + ', not from ' + ends.join(' to ') : null;
});

const groundSample = (Elapsed, X, to) => ({Elapsed, Spans: [-32_000, to], People: [{Id: 'survivor-01', X: -8000},
  {Id: 'survivor-02', X}]});
Object.assign(judges, {
  revealed: {judge: revealed, mayBeEmpty: [], good: {edges: [-300_000, 300_000], rows: [
    groundSample(1000, -8000, 16_000), groundSample(2000, 23_000, 47_000), groundSample(3000, 20_000, 47_000)]}},
  hiddenPlace: {judge: rules.hiddenPlace,
    mayBeEmpty: ['strange', 'shown', 'named', 'heard', 'early'].map(name => 'frames.' + name),
    good: {portals: [{Id: 'right.portal.1', X: 100_000}, {Id: 'left.portal.3', X: -280_000}],
      frames: Array.from({length: HiddenFrames + 1}, (_, index) => ({role: 'solo', revision: index, early: [], explored: [-32_000, 101_000],
        markers: [{Kind: 'portal', Id: 'right.portal.1', X: 100_000}], map: [-32_000, 101_000],
        places: [{Member: 'Portals', Id: 'right.portal.1', X: 100_000},
          {Member: 'Hostiles', Id: 'zombie-000001', X: 90_000}],
        strange: [], shown: ['zombie-000001'], named: ['zombie-000001'], heard: ['zombie-000001'],
        texts: ['right.portal.1', 'Next: Portal 1 (right)']}))}},
});

// What a player gets about places in one complete record, or null for a short one.
function placeRow(role, row) {
  const {world, now} = reading.of(row);
  return world && {Elapsed: now, role, People: ownPeople(world).map(({Id, X}) => ({Id, X})),
    markers: row.campaign.Map.Markers, zombies: [...world.Hostiles, ...world.Bodies].flatMap(chunk => chunk.Ids),
    ...placesInRecord(row, world)};
}

// The same in each complete record. One reader serves a role of any driver.
function placeSpan(state, peer, before) {
  const rows = [];
  const pull = stream(state, peer, before, row => {
    rows.push(placeRow(peer.role, row));
    return undefined;
  });
  return {rows: () => { pull(); return rows; }, stop: pull.stop};
}

// The retaliation waves for one portal, as `retaliationNotice` reads them.
const calledBy = (row, portal) => row.Waves.filter(wave => wave.Id.startsWith('wave.retaliation.' + portal + '.'))
  .map(({Id, TriggeredAt, ReadyAt}) => ({Id, TriggeredAt, ReadyAt}));

const hunterRole = 'hunter';
async function exploration(state) {
  const {peer, first: opening} = await enterCampaign(state, 'solo', 'camp');
  const content = campaignContent(state.root);
  const [near, far] = ['right.portal.1', 'left.portal.3'];
  const portals = auditRows(peer)[0].Portals.map(({Id, X}) => ({Id, X}));
  const edges = content.map.edges.map(edge => edge * SubunitsPerUnit);
  const span = placeSpan(state, peer, {frame: opening.frame - 1});
  const ground = () => ({edges, rows: span.rows().map(({Elapsed, explored, People}) =>
    ({Elapsed, Spans: explored, People}))});
  const known = () => reading(peer).world.Portals.map(portal => portal.Id);
  const markersOf = kind => newest(peer).campaign.Map.Markers.filter(marker => marker.Kind === kind)
    .map(marker => marker.Id);
  assert.deepEqual([known(), markersOf('portal')], [[], []], 'no portal is known at the start');
  await gather(state, peer);
  await toMain(state, peer);
  await withdraw(state, peer, 1);
  const owner = reading(peer).brief.Survivor.Id;
  const hunter = ownPeople(reading(peer).world).map(({Id}) => Id).filter(id => id !== owner).sort()[0];
  await assignJob(state, peer, content, hunter, hunterRole);

  // The hunter goes ahead alone.
  const placeOf = id => ownPeople(reading(peer).world).find(person => person.Id === id)?.X;
  const started = reading(peer).now;
  let still = 0;
  while (still < 2) {
    const before = placeOf(hunter);
    await pass(state, peer, before > 8000 ? 250 : NearStepMs, 'the hunter goes to the animals');
    still = placeOf(hunter) >= 20_000 && placeOf(hunter) === before ? still + 1 : 0;
    if (reading(peer).now - started > 120_000) {
      throw new Error('CAMPAIGN_HUNTER_REVEAL ' + placeOf(hunter) + ' ' + ground().rows.at(-1).Spans.at(-1));
    }
  }
  await freshAudit(state, peer);
  requireRule('revealed', revealed(ground()));
  const edge = ground().rows.at(-1).Spans.at(-1);
  const others = Math.max(...ground().rows.flatMap(row => row.People).filter(({Id}) => Id !== hunter).map(({X}) => X));
  if (!(edge >= 44_000 && edge > others + RevealUnits + 3000)) {
    throw new Error('CAMPAIGN_HUNTER_REVEAL ' + placeOf(hunter) + ' ' + edge);
  }
  assert.deepEqual(known(), [], 'the hunter sees no portal');
  const byHunter = {hunter, at: reading(peer).now, X: placeOf(hunter), edge, others,
    player: reading(peer).brief.Survivor.X};

  // The player sees as far as the hunter.
  const stops = [];
  for (const [X, seenPortals] of [[75_000, []], [77_000, [near]]]) {
    await walk(state, peer, X, 'to ' + X);
    await freshAudit(state, peer);
    requireRule('revealed', revealed(ground()));
    assert.deepEqual([known(), markersOf('portal')], [seenPortals, seenPortals], 'the known portals at ' + X);
    stops.push({X: placeOf(owner), edge: ground().rows.at(-1).Spans.at(-1), known: known()});
  }

  // A dead player adds nothing.
  const west = () => ownPeople(reading(peer).world).filter(({Id}) => Id !== owner).map(({X}) => X)
    .reduce((low, x) => Math.min(low, x));
  await walk(state, peer, -10_000, 'west of the main building');
  if (west() < placeOf(owner) + 300) await walk(state, peer, Math.max(-20_000, west() - 1000), 'past the others');
  let shots = 0;
  while (placeOf(owner) !== undefined) {
    if (shots >= 8) throw new Error('CAMPAIGN_ARROWS ' + owner + ' lives after ' + shots);
    assert(west() > placeOf(owner), 'nobody stands before the player');
    await camp.helpers.shoot(state, peer, owner);
    shots++;
    for (const size of [NearStepMs, 300]) await pass(state, peer, size, 'the arrow flies');
  }
  const watching = await seen(state, peer, row => row.spectator?.Visible, 'the player watches');
  const deadAt = reading(peer).now;
  const followed = new Set();
  while (reading(peer).now < deadAt + 10_000) {
    await pass(state, peer, NearStepMs, 'the player watches');
    followed.add(newest(peer).spectator.Followed ?? 'nobody');
  }
  await freshAudit(state, peer);
  requireRule('revealed', revealed(ground()));
  const watched = {shots, deadAt, until: reading(peer).now, camera: watching.spectator.Camera, followed: [...followed]};
  await seen(state, peer, row => row.spectator?.CanRespawn, 'Respawn is offered');
  // With the shipped buttons M opens and closes the map also for a dead player, and the card waits behind it.
  for (const shown of ['map', 'play']) {
    await camp.helpers.tap(state, peer, MapKey);
    await seen(state, peer, row => surfaceOf(row) === shown && row.spectator?.Visible, shown + ' after M');
  }
  await respawnByKeys(state, peer, 'Down', [DownKey]);

  // A known portal becomes a ruin. An unknown one falls in silence, so the known one must have fallen down first.
  await portalHit(state, peer, near, lethal);
  await seen(state, peer, row => row.campaign.Map.Markers.some(marker => marker.Kind === 'ruin' && marker.Id === near),
    'the ruin on the map');
  assert.deepEqual([known(), markersOf('portal')], [[near], []], 'one ruin and no portal');
  const fallenAt = reading(peer).now;
  while (newest(peer).campaign.Portal.find(({Id}) => Id === near)?.Stage !== 'Ruin') {
    requireTime(reading(peer).now, fallenAt, fallenAt + 10_000, 'the known portal has fallen down');
    await pass(state, peer, 500, 'the known portal falls down');
  }
  await pass(state, peer, 500, 'the sound of the ruin ends');
  await calm(state, peer);
  const quiet = silence(state, peer);
  const blow = await portalHit(state, peer, far, lethal);
  assert(portalOf(blow.audit, far).DestroyedAt !== null, 'the far portal is destroyed');
  const fallAt = portalOf(blow.audit, far).DestroyedAt;
  await watchTo(state, peer, fallAt + 10_000, {near: 500});
  const heard = quiet.span();
  quiet.span.stop();
  const unheard = {portal: far, known: false, near: false, destroyedAt: fallAt, until: fallAt + 10_000,
    waves: calledBy(blow.audit, far), before: quiet.before, during: heard};
  requireRule('retaliationNotice', rules.retaliationNotice(unheard));
  assert.deepEqual([known(), markersOf('portal'), markersOf('ruin')], [[near], [], [near]], 'nothing new on the map');
  requireRule('revealed', revealed(ground()));
  const last = await freshAudit(state, peer);
  const rows = span.rows();
  // The retaliation for the two portals walks towards the camp outside the known ground.
  const beyond = last.Zombies.filter(({X}) => !contains(rows.at(-1).explored, X)).map(({Id, X}) => ({Id, X}));
  assert(beyond.length > 0, 'zombies live outside the known ground');
  assert.deepEqual(rows.at(-1).explored, last.Explored.flatMap(({From, To}) => [From, To]),
    'the shown ground is the real one');
  requireRule('hiddenPlace', rules.hiddenPlace({portals, frames: rows}));
  span.stop();
  await camp.helpers.tap(state, peer, MapKey);
  const left = await leaveFrom(state, peer, 'map');
  return campaignEvidence(state, 'campaign.headless.exploration', peer, {opening: opening.frame, byHunter, stops,
    watched, unheard: {fallAt, records: heard.length}, ground: rows.at(-1).explored, beyond, records: rows.length, left,
    end: requireTime(last.Elapsed, 0, 400_000, 'the end')});
}

// ---------------------------------------------------------------------------------------------------------------
// Group lifecycle.

// The next row begins without the steps of this one and with the shipped buttons, also after a row that failed half
// way.
async function resetRow(state, io = headlessIo) {
  await resetRun(state, state.peers, io);
  state.earlierSteps = [];
  if (state.changedKeys) await io.shipKeys(state.changedKeys, state);
}

const cases = tracked({
  'campaign.headless.nights': nights,
  'campaign.headless.sources': sources,
  'campaign.headless.defenders': defenders,
  'campaign.headless.retaliation': retaliation,
  'campaign.headless.archetypes': archetypes,
  'campaign.headless.belongings': belongings,
  'campaign.headless.retreat': retreat,
  'campaign.headless.barriers': barriers,
  'campaign.headless.assault': assault,
  'campaign.headless.returns': returns,
  'campaign.headless.defeat': defeat,
  'campaign.headless.victory': victory,
  'campaign.headless.exploration': exploration,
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
  open: native.open, reset: state => resetRow(state), close: state => closeCampaign(state), budgetMs, cases,
  endFiles: native.endFiles,
  caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs,
  helpers: {newest, reading, stream, framesAfter, gather, quietRow, quietSpan, auditRows, audit, freshAudit, seen,
    campaignContent, requireRunning, pass, assignJob, hireWorkers,
    passTo, watchTo, waitAudit, requireTime, clockEdges, campaignEdges, requireBodies, enterCampaign, surfaceOf, headlessIo,
    resetRun, closeCampaign, walk, portalHit, armed, moreDefenders, equip, orderSite, orderMain, waitWorks, shootAt,
    portalOf, waveOf, wavesOf, spawnsOf, endsOf, wentHome, standing, crossed, finishOff, fallenSpan, chronicle, remains,
    livesOf, blowBook, combatSpan, mostAttackers, flownSpits, speedsAt, healedBy, hitsOn, acidSample, siegeFacts, boxOf, clearWay,
    postBehind, postBetween, boldWay, fightTo, trailsOf, walkOf, firstStage, nightOf, silence, calm, requireRule, lacks,
    campaignEvidence, reachWith, armySpan, marksOf, keptOf, threatRows, portalBox, nextRoles, readySide, purseOf,
    rallyCommand, readyPrompt, pressRally, depositMoney, atRally, strikeSite, fallbackRows, guardTrails, returnRows, settle,
    calledBy, lastWear, allSteps, setKeys, resetRow, leaveFrom, clickOn, pressAgain, leaveByCard, clearForMain, endRows, outcomeCues,
    struckAt, stepToEnd, requireLost, ownStateOf, respawnByKeys, recruitOne, menuCodes, MapKey,
    continueRun, siteOf, rallyOf, sendTerms, ownPeople, textsOf, placeRow, placeSpan},
  rules, judges, plantsRefilled, releaseSpan, waveOrder, nightWaves, dawnOnce, waveWalks, arrowsFall, spawnLoot,
  stashKept, contactLimits, warriorsHold, oneHitPerSpit, effectCounts, variantTraits, speedOf, shareOut, longestWait, farSteps, followSteps, carcassLayer, atDawn,
  retreatSet, retreatTarget, wayOut, exitClean, noJump, holdTime, duskChange, behindBarrier, aimHeight,
  sidesBalanced, squadKept, squadDestroys, threatsFirst, firstThreat, throughDusk, rallyPlace,
  squadMakeup, borderFallback, engageRange, returnOnce, endedInside, outcomeOnce, frozen, onlyDismissed, revealed,
};
