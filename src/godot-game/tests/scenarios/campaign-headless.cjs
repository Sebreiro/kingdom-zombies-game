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
  'campaign.headless.retaliation': 240_000,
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

// Every record of a run after `before`, also the short ones. The returned reader fails on a gap. It is an open stream
// of the state, so the shared waits keep pulling it; `stop` ends it.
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
// Judges. Each one takes plain data and returns null or the first violation as text.

const nullable = shape => ({nullable: shape});
const maybeEmpty = shape => ({maybeEmpty: shape});
const kinds = {number: value => Number.isFinite(value), text: value => typeof value === 'string' && value.length > 0,
  flag: value => typeof value === 'boolean', anyText: value => typeof value === 'string'};

// The first thing that a sample lacks: a member, an entry of a list or a value of the right kind. So an empty log or a
// field that the game stopped writing is a violation, and never "nothing wrong found".
function lacks(value, shape, at = 'sample') {
  if (shape.nullable) return value === null ? null : lacks(value, shape.nullable, at);
  if (value === undefined || value === null) return at + ' is missing';
  if (typeof shape === 'string') return kinds[shape](value) ? null : at + ' is no ' + shape;
  if (typeof value !== 'object') return at + ' is no record';
  const entry = shape.maybeEmpty ?? (Array.isArray(shape) ? shape[0] : null);
  if (entry) {
    if (!Array.isArray(value)) return at + ' is no list';
    if (!value.length && !shape.maybeEmpty) return at + ' is empty';
    for (const [index, item] of value.entries()) {
      const missing = lacks(item, entry, at + '[' + index + ']');
      if (missing) return missing;
    }
    return null;
  }
  for (const [name, inner] of Object.entries(shape)) {
    const missing = lacks(value[name], inner, at + '.' + name);
    if (missing) return missing;
  }
  return null;
}

const judge = (shape, rule) => subject => lacks(subject, shape) ?? rule(subject) ?? null;
const first = (list, violation) => {
  for (const [index, entry] of list.entries()) {
    const found = violation(entry, index);
    if (found) return found;
  }
  return null;
};

// A spawn is seen in the first audit row after it: up to one near step and two reads of the audit later.
const SeenWithinMs = 1500;
const due = (index, windowMs, count) => Math.floor(index * windowMs / count);
const lateSpawn = (at, index, windowMs, count) => at >= due(index, windowMs, count)
  && at <= due(index, windowMs, count) + SeenWithinMs ? null
  : 'spawn ' + (index + 1) + ' of ' + count + ' came ' + at + ' ms after the start, due at '
    + due(index, windowMs, count);

const quietShape = {cues: maybeEmpty('text'), music: 'anyText', notices: maybeEmpty('text'), hud: ['text']};
const momentShape = {Elapsed: 'number', ...quietShape};

// What is new in a span: cues by their name, so that a work sound that already ran is not new.
const newTexts = (before, row, member, name = text => text) => {
  const known = new Set(before[member].map(name));
  return row[member].filter(text => !known.has(name(text)));
};
// Whether the records reach over a span of host time: the first and the last one are at most a near step inside it.
const covers = (rows, from, to) => rows[0].Elapsed <= from + NearStepMs && rows.at(-1).Elapsed >= to - NearStepMs ? null
  : 'the records cover ' + rows[0].Elapsed + ' to ' + rows.at(-1).Elapsed + ', not ' + from + ' to ' + to;

const danger = 'music.tension';
const rules = {
  // Between a hit and the first defender a player hears, reads and sees nothing new.
  defenderCue: judge({hitAt: 'number', firstSpawnAt: 'number', before: momentShape, during: [momentShape]},
    ({hitAt, firstSpawnAt, before, during}) => {
      if (before.Elapsed > hitAt) return 'the record before the hit is from ' + before.Elapsed;
      if (firstSpawnAt <= hitAt) return 'the first defender came at ' + firstSpawnAt + ', the hit at ' + hitAt;
      return covers(during, hitAt, firstSpawnAt) ?? first(during.filter(row => row.Elapsed < firstSpawnAt), row => {
        const cue = newTexts(before, row, 'cues', cueName)[0];
        const text = [...newTexts(before, row, 'notices'), ...newTexts(before, row, 'hud')][0];
        if (cue) return 'cue ' + cue + ' at ' + row.Elapsed;
        if (text) return 'text ' + text + ' at ' + row.Elapsed;
        return row.music === danger && before.music !== danger ? 'danger music at ' + row.Elapsed : null;
      });
    }),

  // A retaliation is ready when it is triggered. Only a survivor near the portal hears it fall, once.
  retaliationNotice: judge({destroyedAt: 'number', near: 'flag',
    waves: [{Id: 'text', TriggeredAt: 'number', ReadyAt: 'number'}], before: momentShape, during: [momentShape]},
  ({destroyedAt, near, waves, before, during}) => first(waves, wave => wave.TriggeredAt !== destroyedAt
    ? wave.Id + ' was triggered at ' + wave.TriggeredAt + ', the portal fell at ' + destroyedAt
    : wave.ReadyAt === wave.TriggeredAt ? null
      : wave.Id + ' is ready ' + (wave.ReadyAt - wave.TriggeredAt) + ' ms later')
    ?? (before.Elapsed > destroyedAt ? 'the record before the destruction is from ' + before.Elapsed : null)
    ?? (during[0].Elapsed > destroyedAt + NearStepMs ? 'the records start at ' + during[0].Elapsed : null)
    ?? first(during, row => {
      const cues = newTexts(before, row, 'cues', cueName);
      const allowed = cues.filter(cue => near && cueName(cue) === 'Campaign:portal.destroy.permanent-destruction');
      const text = [...newTexts(before, row, 'notices'), ...newTexts(before, row, 'hud')][0];
      if (cues.length > allowed.length) return 'cue ' + cues.find(cue => !allowed.includes(cue)) + ' at ' + row.Elapsed;
      if (new Set(allowed).size > 1) return 'the portal was heard ' + new Set(allowed).size + ' times';
      return text ? 'text ' + text + ' at ' + row.Elapsed : null;
    })),

  // Living zombies neither delay a release nor disappear for it. `spawnAt` counts from the start of the release.
  livingCount: judge({releases: [{living: 'number', windowMs: 'number', count: 'number', spawnAt: ['number']}],
    kept: {before: [{Id: 'text', Items: [itemShape()]}], after: maybeEmpty({Id: 'text', Items: [itemShape()]}),
      died: maybeEmpty('text')}},
  ({releases, kept}) => {
    if (new Set(releases.map(release => release.living)).size < 2) return 'no two different living counts';
    return first(releases, release => release.spawnAt.length !== release.count
      ? release.spawnAt.length + ' of ' + release.count + ' spawns with ' + release.living + ' living zombies'
      : first(release.spawnAt, (at, index) => lateSpawn(at, index, release.windowMs, release.count)))
      ?? first(kept.before.filter(zombie => !kept.died.includes(zombie.Id)), zombie => {
        const later = kept.after.find(entry => entry.Id === zombie.Id);
        return later ? itemsChanged(zombie, later) : zombie.Id + ' is gone and did not die';
      });
  }),
};

function itemShape() {
  return {Id: 'number', Definition: 'text', Quantity: 'number', Durability: nullable('number')};
}

// A living zombie keeps its items. A fight can wear them out and use arrows up, but nothing is added or restored.
function itemsChanged(before, after) {
  const names = zombie => zombie.Items.map(item => item.Id + ' ' + item.Definition).sort().join();
  if (names(before) !== names(after)) return before.Id + ' has other items: ' + names(before) + ' | ' + names(after);
  return first(after.Items, item => {
    const old = before.Items.find(entry => entry.Id === item.Id);
    return item.Quantity > old.Quantity || item.Durability > old.Durability
      ? before.Id + ' item ' + item.Id + ' is better than before' : null;
  });
}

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

const quietSample = (Elapsed, more = {}) => ({Elapsed, cues: ['7:Dawn:day'], music: 'music.day',
  notices: ['Work ends'], hud: ['Day 1'], ...more});
const itemSample = (Id, more = {}) => ({Id, Definition: 'IT-01', Quantity: 2, Durability: 100, ...more});

// Every judge with a good sample. `mayBeEmpty` names the lists that are rightly empty in some runs. The self-test
// empties every other list and removes every field of the sample, and each time the judge must find a violation.
const judges = {
  defenderCue: {judge: rules.defenderCue,
    mayBeEmpty: ['before.cues', 'before.notices', 'during.cues', 'during.notices'],
    good: {hitAt: 1000, firstSpawnAt: 3000, before: quietSample(900), during: [quietSample(1000), quietSample(2000),
      quietSample(3010, {music: 'music.tension'})]}},
  retaliationNotice: {judge: rules.retaliationNotice,
    mayBeEmpty: ['before.cues', 'before.notices', 'during.cues', 'during.notices'],
    good: {destroyedAt: 1000, near: true, waves: [{Id: 'wave.retaliation.a.b', TriggeredAt: 1000, ReadyAt: 1000}],
      before: quietSample(900), during: [quietSample(1000), quietSample(2000,
        {cues: ['7:Dawn:day', '1000:Campaign:portal.destroy.permanent-destruction']})]}},
  livingCount: {judge: rules.livingCount, mayBeEmpty: ['kept.after'],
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
};

// Fails a row with the violation of its judge.
function requireRule(name, violation) {
  if (violation !== null) throw new Error('CAMPAIGN_RULE ' + name + ': ' + violation);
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
// `row(peer)` gives the newest record, `mainMenu` presses the button of the defeat screen, `escape` presses Escape
// once, and `leave` closes the panels and leaves through the in-run menu.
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
// survivor stops where it should. `done` can end the walk early, and `watch` reads the audit after each step.
async function walk(state, peer, x, label, done = null, options = {}) {
  const {near = NearStepMs, watch = false} = options;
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
        await step(state, peer, size, 'walk');
        if (watch) await freshAudit(state, peer);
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
  if (missing > 0 && carried < missing * price) {
    await withdraw(state, peer, Math.ceil((missing * price - carried) / 500));
  }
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
  const pull = camp.helpers.stream(state, peer, before, row => {
    for (const chunk of reading.of(row).world.Bodies) for (const id of chunk.Ids) fallen.add(id);
    return undefined;
  });
  return {ids: () => { pull(); return [...fallen]; }, stop: pull.stop};
}

// The newest record as the state before an event, with an open span of everything after it.
function silence(state, peer) {
  const row = newest(peer);
  return {before: quietRow(row), span: quietSpan(state, peer, row)};
}

// ---------------------------------------------------------------------------------------------------------------
// Cases.

// The evidence of a row: its observations, the logs of the process and the audit file.
const campaignEvidence = (state, id, peer, observations) => [...native.helpers.evidence(state, id, [peer],
  {...observations, steps: state.steps}), path.join(peer.directory, auditFile)];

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
  const cueSubject = {hitAt: T, firstSpawnAt, before: quiet.before, during: heard};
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
  return campaignEvidence(state, 'campaign.headless.defenders', peer, {first: opening.frame, arrived, T,
    refused: refused.status, wave: released, spawns, silence: cueSubject, soon: soon.at, second, farther, end});
}

async function retaliation(state) {
  const {peer, first: opening} = await enterCampaign(state, 'solo', 'camp-siege');
  const camped = await moreDefenders(state, peer, 16);
  const fallen = fallenSpan(state, peer, newest(peer));
  const id = (destroyed, source) => 'wave.retaliation.' + destroyed + '.' + source;
  const [one, two, three, right] = ['left.portal.1', 'left.portal.2', 'left.portal.3', 'right.portal.1'];

  const quiet = silence(state, peer);
  const blow = await portalHit(state, peer, one, lethal);
  const T0 = portalOf(blow.audit, one).DestroyedAt;
  assert.deepEqual(blow.audit.Waves.map(wave => [wave.Id, wave.Kind, wave.ReadyAt, wave.StartedAt, wave.Inputs.Count,
    wave.Inputs.WindowMs]), [two, right].map(source => [id(one, source), 'Retaliation', T0, T0, 6, 60_000]),
  'one wave at the nearest living portal of each side, at once');
  await watchTo(state, peer, T0 + 10_000);
  const heard = quiet.span();
  quiet.span.stop();
  const noticeSubject = {destroyedAt: T0, near: false, waves: blow.audit.Waves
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
  const end = requireTime(reading(peer).now, 0, 400_000, 'the end');
  return campaignEvidence(state, 'campaign.headless.retaliation', peer, {first: opening.frame, camped, T0, T1,
    silence: noticeSubject, waves, freeAt: T0 + 60_000, repeated: repeated.status, spawns, living, end});
}

// ---------------------------------------------------------------------------------------------------------------
// Group lifecycle.

const cases = tracked({
  'campaign.headless.defenders': defenders,
  'campaign.headless.retaliation': retaliation,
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
  helpers: {reading, quietRow, quietSpan, auditRows, audit, freshAudit, seen, campaignContent, requireRunning, pass,
    passTo, watchTo, waitAudit, requireTime, clockEdges, campaignEdges, enterCampaign, surfaceOf, headlessIo,
    resetRun, closeCampaign, walk, portalHit, armed, moreDefenders, portalOf, waveOf, wavesOf, spawnsOf, fallenSpan,
    silence, requireRule, lacks, campaignEvidence},
  rules, judges,
};
