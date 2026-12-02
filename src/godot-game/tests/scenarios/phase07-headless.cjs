'use strict';

// Phase 7 solo headless scenarios (07-27): fresh camp-fixture runs driven through production input in one owned
// process, with every host-time step bounded by nextStep (research Pitfall 4). Shared helpers serve the four-peer
// driver phase07-headless-lan.cjs.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const network = require('../../tools/lan-checks/network.cjs');
const {lines} = require('../../tools/lan-checks/rendered.cjs');
const native = require('./phase06-headless.cjs');

const {key, current, actor, own, nearby, external, item, wait, observe, launch, seed, evidence, inject, receipt,
  framesAfter, begin} = native.helpers;

const NearStepMs = 1000;
const MeleeStepMs = 300;
const FarStepMs = 180_000;
const EdgeWindowMs = 5000;
const sessionAllowanceMs = 60_000;
const resetAllowanceMs = 10_000;
const caseAllowanceMs = {
  'phase07.headless.clock': 180_000,
};

const stash = {TargetKind: 'Stash', TargetId: 'foundation.stash'};
const SubunitsPerUnit = 1000;

// ---------------------------------------------------------------------------------------------------------------
// Step discipline.

// The size of the next fixture-step from `elapsed` towards `target`: at most `far`, never past the target, ending no
// later than (edge - window) when it starts before that point, and at most `near` while it starts within
// [edge - window, edge + window]. Larger bounds than the discipline allows throw STEP_BOUNDS before any request.
function nextStep(elapsed, target, edges = [], options = {}) {
  const {near = NearStepMs, far = FarStepMs, window = EdgeWindowMs} = options;
  if (!Number.isSafeInteger(near) || near <= 0 || near > NearStepMs) throw new Error('STEP_BOUNDS near ' + near);
  if (!Number.isSafeInteger(far) || far <= 0 || far > FarStepMs) throw new Error('STEP_BOUNDS far ' + far);
  if (!Number.isSafeInteger(window) || window < 0) throw new Error('STEP_BOUNDS window ' + window);
  if (!Number.isSafeInteger(elapsed) || !Number.isSafeInteger(target)) {
    throw new Error('STEP_BOUNDS span ' + elapsed + '..' + target);
  }
  const span = target - elapsed;
  if (span <= 0) throw new Error('STEP_BOUNDS span ' + span);
  let size = Math.min(span, far);
  for (const edge of edges) {
    if (elapsed >= edge - window && elapsed <= edge + window) size = Math.min(size, near);
    else if (elapsed < edge - window) size = Math.min(size, edge - window - elapsed);
  }
  return size;
}

// Every committed frame of a peer after `before`, consumed in order and reduced as it arrives, so a long span keeps
// only what its judge needs. A frame number missing between reads fails closed with FRAME_SPAN_GAP.
function stream(state, peer, before, reduce = row => row) {
  let next = (before?.frame ?? 0) + 1;
  const rows = [];
  const pull = () => {
    for (const row of lines(path.join(peer.directory, 'frames.ndjson'))) {
      if (row.frame < next) continue;
      if (row.frame !== next) throw new Error('FRAME_SPAN_GAP frame ' + next + ' missing before ' + row.frame);
      next += 1;
      if (!row.phase06?.World) continue;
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

// Pulls every open stream, so no stream misses frames while the driver waits on something else.
function pullAll(state) {
  for (const pull of state.streams ?? []) pull();
}

// The newest committed world frame of a peer, read while every open stream keeps pulling.
function sample(state, peer, predicate, label, ms = 15_000) {
  return wait(state, () => {
    pullAll(state);
    const row = lines(path.join(peer.directory, 'frames.ndjson')).findLast(entry => entry.phase06?.World);
    if (!row || !predicate(row)) return null;
    assert.equal(row.pid, peer.pid, label);
    assert.equal(row.nonce, state.nonce, label);
    assert.equal(row.provenance, 'read-only-state-observation');
    return row;
  }, label, ms);
}

const elapsedOf = row => row.phase06.World.Elapsed;

// One bounded fixture-step, recorded in the case evidence, then a committed frame at least that far ahead.
async function step(state, host, size, reason) {
  const before = elapsedOf(await sample(state, host, () => true, 'step base'));
  if (!Number.isSafeInteger(size) || size <= 0 || size > FarStepMs) throw new Error('STEP_BOUNDS size ' + size);
  (state.steps ??= []).push({before, size, reason});
  await inject(state, host, {action: 'fixture-step', Elapsed: size});
  return sample(state, host, row => elapsedOf(row) >= before + size, 'fixture-step ' + size + ' from ' + before);
}

// Advances host time to `target` through nextStep, so every step obeys the bounds around the given edges.
async function advance(state, host, target, edges = [], options = {}) {
  for (;;) {
    const elapsed = elapsedOf(await sample(state, host, () => true, 'advance base'));
    if (elapsed >= target) return;
    const size = nextStep(elapsed, target, edges, options);
    const near = edges.some(edge => elapsed >= edge - (options.window ?? EdgeWindowMs)
      && elapsed <= edge + (options.window ?? EdgeWindowMs));
    await step(state, host, size, options.reason ?? (near ? 'edge' : size === target - elapsed ? 'target' : 'far'));
  }
}

// Steps by `near` host time until `predicate` holds on a committed frame of `peer` (each frame is judged), or fails
// with CAMP_WAIT and the last observation after `limitMs` of host time.
async function waitCamp(state, peer, predicate, label, options = {}) {
  const {near = NearStepMs, limitMs = 120_000, host = peer, reason = label} = options;
  nextStep(0, 1, [], {near});
  const base = await sample(state, peer, () => true, label + ' base');
  const frames = stream(state, peer, base, row => row);
  try {
    let judged = 0;
    for (;;) {
      const rows = frames();
      for (; judged < rows.length; judged++) {
        if (predicate(rows[judged], rows, judged)) return rows[judged];
      }
      rows.splice(0, Math.max(0, rows.length - 8));
      judged = rows.length;
      const last = rows.at(-1) ?? base;
      if (elapsedOf(last) - elapsedOf(base) > limitMs) {
        throw new Error('CAMP_WAIT ' + label + ' ' + JSON.stringify(summary(last)).slice(0, 2400));
      }
      await step(state, host, near, reason);
    }
  } finally {
    frames.stop();
  }
}

function summary(row) {
  const world = row.phase06.World;
  return {frame: row.frame, Elapsed: world.Elapsed, Clock: world.Clock, People: world.People,
    Sites: world.Sites.filter(site => site.Order || site.State !== 'Unbuilt'), CampEvents: world.CampEvents,
    campWindow: row.campWindow, runAction: row.runAction};
}

// ---------------------------------------------------------------------------------------------------------------
// Readers.

const world = row => row.phase06.World;
const camp = row => {
  const {Clock, Sites, Portals, Plants, Wildlife, People, Guards, CampEvents} = world(row);
  return {Clock, Sites, Portals, Plants, Wildlife, People, Guards, CampEvents};
};
const person = (row, id) => world(row).People.find(entry => entry.Id === id);
const site = (row, id) => world(row).Sites.find(entry => entry.Id === id);
const money = row => row.phase06.Views.status?.Header?.Hud?.Money ?? null;
const campView = row => row.phase06.Views.camp ?? null;

// CampEvents by Id across frames; one Id showing two different contents fails with CAMP_EVENT_CONFLICT.
function ledger(frames) {
  const events = new Map();
  for (const row of frames) {
    const list = row.phase06?.World?.CampEvents ?? row.CampEvents ?? [];
    for (const event of list) {
      const text = JSON.stringify(event);
      const known = events.get(event.Id);
      if (known !== undefined && JSON.stringify(known) !== text) {
        throw new Error('CAMP_EVENT_CONFLICT ' + event.Id + ' ' + JSON.stringify(known) + ' ' + text);
      }
      events.set(event.Id, event);
    }
  }
  return events;
}

// The distinct campCues entries across frames, in first-seen order.
function cueEntries(frames) {
  const entries = [];
  for (const row of frames) {
    for (const entry of row.campCues ?? []) if (!entries.includes(entry)) entries.push(entry);
  }
  return entries;
}

const members = ['Clock', 'Sites', 'Portals', 'Plants', 'Wildlife', 'People', 'Guards'];

// The newest host Elapsed that every role has a frame for, with the public camp collections compared there. The
// CampEvents compare by Id. The first difference fails with CAMP_CONVERGENCE <member>.
function convergence(framesByRole) {
  const roles = Object.keys(framesByRole);
  assert(roles.length >= 2, 'convergence needs at least two roles');
  const byElapsed = roles.map(role => new Map(framesByRole[role].filter(row => row.phase06?.World)
    .map(row => [elapsedOf(row), row])));
  const common = [...byElapsed[0].keys()].filter(elapsed => byElapsed.every(map => map.has(elapsed)));
  if (!common.length) throw new Error('CAMP_CONVERGENCE Elapsed');
  const elapsed = Math.max(...common);
  const rows = byElapsed.map(map => map.get(elapsed));
  for (const member of members) {
    const first = JSON.stringify(world(rows[0])[member]);
    if (rows.some(row => JSON.stringify(world(row)[member]) !== first)) throw new Error('CAMP_CONVERGENCE ' + member);
  }
  const events = row => JSON.stringify([...world(row).CampEvents].sort((a, b) => a.Id - b.Id));
  if (rows.some(row => events(row) !== events(rows[0]))) throw new Error('CAMP_CONVERGENCE CampEvents');
  return {elapsed, frames: Object.fromEntries(roles.map((role, index) => [role, rows[index].frame]))};
}

function content(root) {
  const read = name => JSON.parse(fs.readFileSync(path.join(root, 'src/godot-game/game/content/config', name),
    'utf8'));
  return {time: read('time.json'), map: read('map-sites.json'), food: read('food-wildlife.json'), run: read('run.json'),
    survivors: read('survivors.json'), structures: read('structures.json'), jobs: read('jobs.json'),
    combat: read('combat.json'), towers: read('towers.json')};
}

// ---------------------------------------------------------------------------------------------------------------
// Production input (the Phase 6 bodies).

const activate = (state, peer, control) => network.activate(peer, state, Date.now() + 5000, control);
const hold = (state, peer, code, pressed) => network.key(peer, state, Date.now() + 5000, code, pressed);

async function tap(state, peer, code) {
  await hold(state, peer, code, true);
  await hold(state, peer, code, false);
}

async function move(state, peer, code, predicate, label) {
  await hold(state, peer, code, true);
  try { return await sample(state, peer, predicate, label, 60_000); }
  finally { await hold(state, peer, code, false); }
}

async function enter(state, role, mode = null) {
  const peer = await launch(state, role);
  seed(peer, mode);
  await activate(state, peer, role === 'host' ? 'Menu/Host' : 'Menu/Start');
  const first = await observe(state, peer, row => row.ready && row.phase06.FixtureName === mode,
    role + ' current initial authority');
  assert(!fs.existsSync(path.join(peer.directory, 'fixture.request')), 'owned fixture request was consumed');
  return {peer, first};
}

async function join(state, role) {
  const peer = await launch(state, role);
  await activate(state, peer, 'Menu/Join');
  await inject(state, peer, {action: 'address', address: '127.0.0.1:' + state.port});
  await activate(state, peer, 'Browser/JoinAddress');
  await observe(state, peer, row => row.ready && row.phase06.control, role + ' installed public and private state');
  return peer;
}

// Phase 6's action: a phase06-action request (Phase 6 item kinds or a camp kind) and its exact-sequence receipt.
async function campAction(state, peer, kind, request, expected) {
  const before = current(peer);
  const submitted = await inject(state, peer, {action: 'phase06-action', kind, request});
  assert(Number.isSafeInteger(submitted) && submitted > (before.runAction?.sequence ?? 0),
    kind + ' input ack names the submitted sequence: ' + submitted);
  const result = await receipt(state, peer, kind, before, kind + ' receipt', {submitted});
  if (expected) assert.equal(result.runAction.status, expected, kind);
  return result;
}

// Withdraws `count` 100-money stacks from the stash through Phase 6 select and quick, lowest Id first.
async function withdraw(state, peer, count) {
  const start = await sample(state, peer, row => money(row) !== null, 'carried money before withdrawal');
  const opening = money(start);
  await campAction(state, peer, 'select', stash, 'Ready');
  let carried = opening;
  for (let index = 0; index < count; index++) {
    const open = await sample(state, peer, row => external(row)?.Header.TargetId === stash.TargetId
      && external(row).Rows.some(entry => entry.DefinitionId === 'IT-01'), 'stash view with money');
    const stack = external(open).Rows.filter(entry => entry.DefinitionId === 'IT-01')
      .sort((a, b) => a.Id - b.Id)[0];
    await campAction(state, peer, 'quick', {Item: {Id: stack.Id, Stamp: stack.Stamp}, Token: external(open).Token,
      Deposit: false}, 'Applied');
    const target = carried + stack.Quantity;
    await sample(state, peer, row => money(row) === target, 'carried money rose by the withdrawn stack');
    carried = target;
  }
  await campAction(state, peer, 'close', {Token: external(current(peer))?.Token ?? 0});
  return {opening, carried};
}

// ---------------------------------------------------------------------------------------------------------------
// Cases.

const clockEdges = (dayMs, nightMs, until) => {
  const edges = [];
  for (let start = 0, night = false; start < until + dayMs + nightMs;) {
    const end = start + (night ? nightMs : dayMs);
    if (!night) edges.push(end - 30_000);
    edges.push(end);
    start = end;
    night = !night;
  }
  return edges;
};

function zoneOf(map, id) {
  const match = /^(.+)\.d(\d+)\.([a-z]+)\.(\d+)$/.exec(id);
  assert(match, 'wildlife id ' + id);
  const zone = map.wildlifeZones.find(entry => entry.id === match[1]);
  assert(zone, 'wildlife zone of ' + id);
  return {zone, day: Number(match[2]), species: match[3]};
}

async function clock(state) {
  const {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  const dayMs = config.time.daylightSeconds * 1000;
  const nightMs = config.time.nightSeconds * 1000;
  const target = dayMs + nightMs + EdgeWindowMs;
  const reduce = row => ({frame: row.frame, Elapsed: world(row).Elapsed, Clock: world(row).Clock,
    campClock: row.campClock, campCues: row.campCues, CampEvents: world(row).CampEvents,
    Wildlife: world(row).Wildlife.map(entry => entry.Id), Plants: world(row).Plants});
  const frames = stream(state, peer, {frame: first.frame - 1}, reduce);
  let opening;
  try {
    opening = await sample(state, peer, row => world(row).Clock?.PhaseEndsAt !== null
      && world(row).Wildlife.length > 0, 'opening dawn');
    await advance(state, peer, target, clockEdges(dayMs, nightMs, target));
    frames();
  } finally {
    frames.stop();
  }
  const rows = frames.rows;
  const openingWorld = world(opening);
  assert.deepEqual([openingWorld.Clock.Day, openingWorld.Clock.Night, openingWorld.Clock.PhaseEndsAt], [1, false, dayMs],
    'opening clock');
  const zones = config.map.wildlifeZones;
  const batch = zones.reduce((total, zone) => total + Object.values(zone.batch).reduce((a, b) => a + b, 0), 0);
  assert.equal(openingWorld.Wildlife.length, batch, 'opening wildlife batch');
  for (const zone of zones) {
    const animals = openingWorld.Wildlife.filter(entry => zoneOf(config.map, entry.Id).zone === zone);
    for (const [species, count] of Object.entries(zone.batch)) {
      assert.equal(animals.filter(entry => entry.Species === species).length, count, zone.id + ' ' + species);
    }
    for (const animal of animals) {
      assert.equal(zoneOf(config.map, animal.Id).day, 1, animal.Id);
      assert(Math.abs(animal.X - zone.center * SubunitsPerUnit) <= zone.width * SubunitsPerUnit / 2,
        animal.Id + ' inside ' + zone.id);
    }
  }
  const wildlifeIds = new Set(openingWorld.Wildlife.map(entry => entry.Id));
  for (const row of [opening]) {
    assert(!world(row).People.some(entry => wildlifeIds.has(entry.Id)), 'no wildlife in People');
    assert(!world(row).Actors.some(entry => wildlifeIds.has(entry.Id)), 'no wildlife in Actors');
  }
  const dawnStock = new Map(config.map.plants.map(plant => [plant.id, plant.dawnStock]));
  assert.equal(openingWorld.Plants.length, config.map.plants.length);
  for (const plant of openingWorld.Plants) assert.equal(plant.Stock, dawnStock.get(plant.Id), plant.Id);
  // The warning is a pure function of the committed clock, and it appears in the last 30 s of daylight.
  let warned = 0;
  for (const row of rows.filter(entry => entry.campClock)) {
    const {Night, RemainingMilliseconds, Warning} = row.campClock;
    assert.equal(Warning, !Night && RemainingMilliseconds > 0 && RemainingMilliseconds <= 30_000,
      'warning at frame ' + row.frame);
    if (Warning) warned++;
  }
  assert(warned > 0, 'the night warning was shown');
  const events = [...ledger(rows).values()];
  const nightfalls = events.filter(event => event.Kind === 'Nightfall');
  const dawns = events.filter(event => event.Kind === 'Dawn');
  assert.deepEqual(nightfalls.map(event => [event.Subject, event.At]), [['night.1', dayMs]], 'one nightfall');
  // The opening dawn is processed by the first host step (its plants and animals above) without a Dawn CampEvent
  // (07-09), so the only Dawn event of the span is day 2's.
  assert.deepEqual(dawns.map(event => [event.Subject, event.At]), [['dawn.2', dayMs + nightMs]], 'one day-2 dawn');
  const cues = cueEntries(rows);
  const routes = {Dawn: 'warning.day-night-retaliation-assault.day', Nightfall: 'warning.day-night-retaliation-assault.night'};
  for (const event of [...dawns, ...nightfalls]) {
    const played = cues.filter(entry => entry.startsWith(event.Id + ':'));
    assert.equal(played.length, 1, 'one AU-20 cue for event ' + event.Id + ' ' + JSON.stringify(cues));
    assert.equal(played[0], event.Id + ':' + event.Kind + ':' + routes[event.Kind]);
  }
  assert.equal(cues.filter(entry => /:warning\.day-night-retaliation-assault\./.test(entry)).length,
    dawns.length + nightfalls.length, 'no AU-20 cue without its event');
  const after = rows.find(row => row.Clock.Day === 2 && !row.Clock.Night);
  const last = rows.at(-1);
  assert(after && last.Clock.Day === 2, 'day 2 reached');
  assert.equal(last.Wildlife.length, config.run.livingWildlifeCap, 'wildlife raised to the living cap');
  for (const id of wildlifeIds) assert(last.Wildlife.includes(id), 'day-1 animal kept ' + id);
  for (const plant of last.Plants) assert.equal(plant.Stock, dawnStock.get(plant.Id), 'refilled ' + plant.Id);
  const warning = rows.filter(row => row.campClock?.Warning).map(row => row.campClock.RemainingMilliseconds);
  return evidence(state, 'phase07.headless.clock', [peer], {first, opening, warning: {frames: warning.length,
    first: warning[0], last: warning.at(-1)}, nightfall: nightfalls[0], dawn2: dawns[0], ledger: events, cues,
  wildlife: {day1: [...wildlifeIds], day2: last.Wildlife}, steps: state.steps});
}

// ---------------------------------------------------------------------------------------------------------------
// Group lifecycle.

async function reset(state) {
  state.interleaved = [];
  for (const pull of state.streams ?? []) pull.stop();
  const peer = state.peers.find(entry => entry.role === 'solo');
  if (!peer) return;
  for (let attempt = 0; attempt < 4; attempt++) {
    const row = current(peer);
    if (!row?.ready && !row?.phase06) return;
    await tap(state, peer, key.escape);
    try {
      await wait(state, () => !current(peer)?.ready && !current(peer)?.phase06, 'ordinary solo reset', 2000);
      return;
    } catch (error) {
      if (!/SUBJECT_TIMEOUT/.test(error.message)) throw error;
    }
  }
  throw new Error('CAMP_RESET solo did not return to the ordinary menu');
}

function budgetMs(ids) {
  if (!Array.isArray(ids) || !ids.length) throw new Error('HEADLESS_BUDGET_SELECTION');
  let total = sessionAllowanceMs;
  for (const id of ids) {
    if (!Object.hasOwn(caseAllowanceMs, id)) throw new Error('HEADLESS_BUDGET_CASE ' + id);
    total += caseAllowanceMs[id] + resetAllowanceMs;
  }
  return total;
}

// Each case starts with an empty step log and its own receipt record.
const tracked = cases => Object.fromEntries(Object.entries(cases).map(([id, run]) => [id, (state, context) => {
  state.steps = [];
  begin(state, id);
  return run(state, context);
}]));

module.exports = {
  open: native.open, reset, close: state => native.close(state), budgetMs,
  cases: tracked({
    'phase07.headless.clock': clock,
  }),
  NearStepMs, MeleeStepMs, FarStepMs, EdgeWindowMs, caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs,
  helpers: {nextStep, advance, waitCamp, ledger, cueEntries, convergence, enter, join, campAction, withdraw, activate,
    tap, hold, move, camp, person, site, money, campView, stream, sample, step, content, world, tracked, stash,
    elapsedOf, summary},
};
