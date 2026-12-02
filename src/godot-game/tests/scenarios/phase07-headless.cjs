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
  'phase07.headless.sales': 180_000,
  'phase07.headless.roles': 180_000,
  'phase07.headless.gathering': 180_000,
  'phase07.headless.hunting': 180_000,
  'phase07.headless.safety': 180_000,
  'phase07.headless.hauling': 180_000,
  'phase07.headless.walls': 180_000,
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
  if (external(start)?.Header.TargetId !== stash.TargetId) await campAction(state, peer, 'select', stash, 'Ready');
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
  return {opening, carried};
}

// ---------------------------------------------------------------------------------------------------------------
// Camp window and world helpers.

const campContent = 'CampWindow/CampPanels/CampContent/';
const siteBody = 'SitePanel/SitePanels/';
const xOf = (row, id) => actor(row, id)?.X;
const eventList = row => row.phase06?.World?.CampEvents ?? row.CampEvents ?? [];

// The CampEvents committed after the frame `before`: first seen in a later frame, with an Id above every Id seen up
// to and including `before`. Event Ids only grow, so expired earlier events cannot reappear as new ones.
function eventsAfter(rows, before, kind) {
  let floor = Math.max(0, ...eventList(before).map(event => event.Id));
  for (const row of rows) {
    if (row.frame <= before.frame) floor = Math.max(floor, ...eventList(row).map(event => event.Id));
  }
  return [...ledger(rows.filter(row => row.frame > before.frame)).values()]
    .filter(event => event.Id > floor && (!kind || event.Kind === kind));
}
const header = row => campView(row)?.Header ?? null;
const foodStock = (row, food) => header(row)?.Foods?.find(entry => entry.DefinitionId === food)?.Stock;
const eligibility = (row, kind, target = null) => campView(row)?.Rows.find(entry => entry.Kind === kind
  && entry.TargetId === target);
const ordinary = row => world(row).People.filter(entry => !entry.ControllerSlot);
const holds = (row, id, definition) => (row.Actors ?? world(row).Actors).find(entry => entry.Id === id)?.Equipment
  ?.some(entry => entry.DefinitionId === definition) ?? false;

// Walks the controlled survivor until `predicate` holds, then releases the key.
function walkTo(state, peer, x, predicate = row => Math.abs(xOf(row) - x) <= 500, label = 'walk to ' + x) {
  const here = xOf(current(peer));
  if (predicate(current(peer))) return sample(state, peer, () => true, label);
  return move(state, peer, x > here ? key.right : key.left, predicate, label);
}

const toMain = (state, peer) => walkTo(state, peer, 0, row => row.campWindow?.AtMainBuilding === true
  && header(row)?.AtMainBuilding === true, 'main building in reach');

async function openCamp(state, peer) {
  await tap(state, peer, key.interact);
  return sample(state, peer, row => row.campWindow?.Open && row.campWindow.Tab === 'Stash'
    && external(row)?.Header.TargetId === stash.TargetId, 'E opens the camp window on Stash');
}

async function campTab(state, peer, tab) {
  const from = current(peer).campWindow?.Tab;
  await activate(state, peer, (from === 'Stash' ? 'InventoryWorkspace/InventoryPanels/' : 'CampWindow/CampPanels/')
    + 'CampTab_' + tab);
  return sample(state, peer, row => row.campWindow?.Open && row.campWindow.Tab === tab, 'camp tab ' + tab);
}

// Activates a window control that submits one camp request and returns its receipt frame. The window allocates the
// sequence itself, so the receipt is the next one of that kind after the frame seen before the press.
async function press(state, peer, control, kind, label = control) {
  const before = current(peer);
  await activate(state, peer, control);
  const result = await receipt(state, peer, kind, before, label + ' receipt');
  const settled = await sample(state, peer, row => row.frame >= result.frame && !row.campWindow?.InFlight,
    label + ' settled');
  return {before, result, settled, status: result.runAction.status};
}

// Waits on committed frames only (no host-time step) for `predicate`, judging every frame of the span.
async function until(state, peer, predicate, label, ms = 15_000) {
  const base = current(peer);
  const frames = stream(state, peer, base, row => row);
  try {
    return await wait(state, () => {
      pullAll(state);
      const rows = frames.rows;
      const found = rows.find(predicate);
      rows.splice(0, Math.max(0, rows.length - 4));
      return found ?? null;
    }, label, ms);
  } finally {
    frames.stop();
  }
}

// A compact per-frame record for long spans.
const compact = row => ({frame: row.frame, Elapsed: world(row).Elapsed, Clock: world(row).Clock,
  People: world(row).People, Actors: world(row).Actors.map(({Id, X, Hostile, Equipment, StrikeAt}) => ({Id, X, Hostile, Equipment, StrikeAt})),
  CampEvents: world(row).CampEvents, Sites: world(row).Sites, Plants: world(row).Plants,
  Wildlife: world(row).Wildlife, Loot: world(row).Loot.map(({Id, X}) => ({Id, X})),
  Corpses: world(row).Corpses.map(({Id, SurvivorId}) => ({Id, SurvivorId})), Guards: world(row).Guards,
  Arrows: world(row).Arrows, CampLeft: world(row).CampLeft, CampRight: world(row).CampRight, campWindow: row.campWindow,
  camp: header(row), money: money(row), runAction: row.runAction, campCues: row.campCues});

// Two consecutive committed frames of one survivor never move it faster than `speed` (u/s) plus 0.1 u.
function noTeleport(rows, id, speed, label) {
  let previous = null;
  for (const row of rows) {
    const x = row.Actors.find(entry => entry.Id === id)?.X;
    if (x === undefined) { previous = null; continue; }
    if (previous) {
      const dt = row.Elapsed - previous.Elapsed;
      assert(Math.abs(x - previous.x) <= speed * dt + 100, label + ' moved ' + (x - previous.x) + ' in ' + dt + ' ms');
    }
    previous = {x, Elapsed: row.Elapsed};
  }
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

// Every stash row on every page, read through the Phase 6 select and browse (the stash must be in reach).
async function stashContents(state, peer) {
  await campAction(state, peer, 'select', stash, 'Ready');
  const first = await sample(state, peer, row => external(row)?.Header.TargetId === stash.TargetId
    && external(row).Header.Page === 1, 'stash page 1');
  const rows = [...external(first).Rows];
  let token = external(first).Token;
  for (let page = 2; page <= external(first).Header.PageCount; page++) {
    await campAction(state, peer, 'browse', {Token: token, Page: page}, 'Ready');
    const next = await sample(state, peer, row => external(row)?.Header.Page === page, 'stash page ' + page);
    rows.push(...external(next).Rows);
    token = external(next).Token;
  }
  return rows;
}

const stashCount = (rows, definition) => rows.filter(entry => entry.DefinitionId === definition)
  .reduce((total, entry) => total + entry.Quantity, 0);
const rolePrice = (config, role) => config.jobs.roles.find(entry => entry.roleId === role).price;
const recruitPrice = config => config.jobs.recruitment?.price ?? 12;
const unassigned = row => ordinary(row).filter(entry => entry.Role === 'unassigned')
  .sort((a, b) => a.Ordinal - b.Ordinal);

// Recruits one survivor through the camp-recruit wire kind and returns its ID; it stands at the stash anchor.
async function recruitAtMain(state, peer, config) {
  const before = await sample(state, peer, row => header(row)?.Population !== undefined, 'population before recruit');
  const result = await campAction(state, peer, 'camp-recruit', {Price: recruitPrice(config)}, 'Accepted');
  const after = await sample(state, peer, row => row.frame >= result.frame
    && world(row).People.length === world(before).People.length + 1, 'recruit appears');
  const known = new Set(world(before).People.map(entry => entry.Id));
  const recruit = world(after).People.find(entry => !known.has(entry.Id));
  assert(recruit.AtMainBuilding, 'the recruit stands at the main building');
  return recruit.Id;
}

// Selects a survivor in the People roster and presses its job button; returns the press record.
async function job(state, peer, id, role) {
  await activate(state, peer, campContent + 'Roster/RosterRows/Survivor_' + id);
  await sample(state, peer, row => row.campWindow?.Selected === id, 'roster selects ' + id);
  return press(state, peer, campContent + 'Detail/DetailBody/Job_' + role, 'camp-role', 'job ' + role + ' ' + id);
}

// Sells one food through Food sales: select it, set the quantity (+n presses or Max) and press Sell.
async function sellFood(state, peer, frames, food, quantity, price) {
  await activate(state, peer, campContent + 'Food_' + food);
  const chosen = await sample(state, peer, row => row.campWindow?.Food === food && row.campWindow.Quantity > 0,
    'food ' + food + ' selected');
  let expected = chosen.campWindow.Quantity;
  if (quantity === 'max') {
    expected = foodStock(chosen, food);
    await activate(state, peer, campContent + 'QuantityMax');
    await sample(state, peer, row => row.campWindow?.Quantity === expected, food + ' Max quantity');
  } else {
    for (let index = 0; index < quantity; index++) {
      expected += 1;
      await activate(state, peer, campContent + 'QuantityIncrease');
      await sample(state, peer, row => row.campWindow?.Quantity === expected, food + ' quantity ' + expected);
    }
  }
  const quoted = await sample(state, peer, row => row.campWindow?.Quantity === expected, food + ' quoted');
  const sold = await press(state, peer, campContent + 'SellButton', 'camp-sell', 'sell ' + food);
  assert.equal(sold.status, 'Accepted', 'sell ' + food);
  const after = await sample(state, peer, row => row.campWindow?.Feedback === 'camp.food.sold'
    && foodStock(row, food) === foodStock(quoted, food) - expected, food + ' sale settled');
  assert.equal(header(after).StashMoney, header(quoted).StashMoney + expected * price, food + ' proceeds');
  assert.equal(money(after), money(quoted), food + ' carried money unchanged');
  frames();
  const proceeds = eventsAfter(frames.rows, quoted, 'SaleProceeds');
  assert.equal(proceeds.length, 1, food + ' one SaleProceeds event');
  return {food, quantity: expected, stock: [foodStock(quoted, food), foodStock(after, food)],
    stashMoney: [header(quoted).StashMoney, header(after).StashMoney], carried: money(after), proceeds,
    feedback: after.campWindow.Feedback};
}

async function sales(state) {
  const {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  const prices = Object.fromEntries(config.food.food.map(entry => [entry.itemRef, entry.salePrice]));
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  const opened = await openCamp(state, peer);
  assert.equal(opened.campWindow.AtMainBuilding, true);
  await campTab(state, peer, 'Food');
  const sold = [];
  sold.push(await sellFood(state, peer, frames, 'IT-08', 2, prices['IT-08']));
  sold.push(await sellFood(state, peer, frames, 'IT-09', 'max', prices['IT-09']));
  sold.push(await sellFood(state, peer, frames, 'IT-10', 'max', prices['IT-10']));
  sold.push(await sellFood(state, peer, frames, 'IT-08', 'max', prices['IT-08']));
  const empty = await sample(state, peer, row => header(row)?.Foods?.length > 0
    && header(row).Foods.every(entry => entry.Stock === 0) && row.campWindow?.Quantity === 0
    && row.campWindow.Feedback === 'camp.food.empty.selected', 'all-stock-zero view');
  await campTab(state, peer, 'Stash');
  const withdrawn = await withdraw(state, peer, 1);
  const afterWithdraw = await sample(state, peer, row => money(row) === withdrawn.carried, 'withdrawal settled');
  assert.equal(withdrawn.carried - withdrawn.opening, 100);
  assert.equal(header(afterWithdraw).StashMoney, header(empty).StashMoney - 100, 'stash money moved to carried');
  await campTab(state, peer, 'People');
  const price = eligibility(current(peer), 'camp-recruit')?.Price ?? recruitPrice(config);
  const beforeRecruit = await sample(state, peer, row => header(row)?.Fireside !== undefined, 'people header');
  const recruit = await press(state, peer, campContent + 'RecruitButton', 'camp-recruit', 'recruit');
  assert.equal(recruit.status, 'Accepted');
  const recruited = await sample(state, peer, row => header(row)?.Population === header(beforeRecruit).Population + 1
    && money(row) === money(beforeRecruit) - price, 'recruit committed');
  frames();
  const recruitEvents = eventsAfter(frames.rows, beforeRecruit);
  assert.deepEqual(recruitEvents.map(event => event.Kind).sort(), ['Payment', 'Recruited']);
  const newcomer = world(recruited).People.find(entry => entry.Id === recruitEvents
    .find(event => event.Kind === 'Recruited').Subject);
  assert.equal(newcomer.Ordinal, Math.max(...world(beforeRecruit).People.map(entry => entry.Ordinal)) + 1);
  assert.equal(newcomer.Role, 'unassigned');
  assert.deepEqual([header(recruited).Fireside, header(recruited).FiresideLimit, header(recruited).Population],
    [header(recruited).FiresideLimit, 8, 9]);
  const full = await campAction(state, peer, 'camp-recruit', {Price: price}, 'FiresideFull');
  const fullAfter = await sample(state, peer, row => row.frame > full.frame, 'after the refused recruit');
  frames();
  assert.equal(money(fullAfter), money(recruited), 'refused recruit charges nothing');
  assert.deepEqual(eventsAfter(frames.rows, recruited), [], 'refused recruit commits no event');
  const worker = unassigned(current(peer)).find(entry => entry.AtMainBuilding) ?? newcomer;
  const roleChange = await job(state, peer, worker.Id, 'gatherer');
  assert.equal(roleChange.status, 'Accepted');
  const assigned = await sample(state, peer, row => person(row, worker.Id)?.Role === 'gatherer'
    && money(row) === money(fullAfter) - rolePrice(config, 'gatherer'), 'job committed');
  frames();
  assert.deepEqual(eventsAfter(frames.rows, fullAfter).map(event => event.Kind).sort(), ['JobAssigned', 'Payment']);
  assert.equal(header(assigned).Fireside, header(recruited).Fireside - 1, 'role change frees a fireside place');
  const third = await press(state, peer, campContent + 'RecruitButton', 'camp-recruit', 'third recruit');
  assert.equal(third.status, 'Accepted');
  const thirdAfter = await sample(state, peer, row => header(row)?.Population === 10, 'third recruit committed');
  frames.stop();
  return evidence(state, 'phase07.headless.sales', [peer], {first, opened: opened.campWindow, sold,
    empty: {campWindow: empty.campWindow, camp: header(empty)}, withdrawn, recruit: {status: recruit.status,
      feedback: recruited.campWindow, camp: header(recruited), carried: [money(beforeRecruit), money(recruited)],
      events: recruitEvents, newcomer}, full: {status: full.runAction.status, carried: money(fullAfter)},
    job: {worker: worker.Id, status: roleChange.status, camp: header(assigned), carried: money(assigned)},
    third: {status: third.status, camp: header(thirdAfter), carried: money(thirdAfter)}, steps: state.steps});
}

// Steps host time by `near` until every check in `checks` has held on some committed frame of `peer`.
async function waitAll(state, peer, checks, label, options = {}) {
  const pending = new Map(Object.entries(checks));
  const found = {};
  await waitCamp(state, peer, (row, rows, index) => {
    for (const [name, check] of pending) {
      if (check(row, rows, index)) {
        found[name] = row;
        pending.delete(name);
      }
    }
    return pending.size === 0;
  }, label + ' (' + [...pending.keys()].join(', ') + ')', options);
  return found;
}

async function roles(state) {
  const {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  const withdrawn = await withdraw(state, peer, 2);
  const opening = await stashContents(state, peer);
  const bows = stashCount(opening, 'IT-07');
  const clubs = stashCount(opening, 'IT-04');
  const startMoney = money(current(peer));
  // D-25: idle opening survivors walk from their start (-8 u) to the fire and wait inside the main-building reach,
  // so the warrior's job goes to the lowest opening survivor waiting there. Each hunter's job goes to a fresh recruit
  // standing at the stash: recruit, assign (freeing the fireside place), recruit again.
  const openingIds = new Set(unassigned(first).map(entry => entry.Id));
  const accepted = [];
  let recruits = 0;
  const assign = async (role, opening) => {
    const id = opening ?? await recruitAtMain(state, peer, config);
    recruits += opening ? 0 : 1;
    const result = await campAction(state, peer, 'camp-role', {Survivor: id, Role: role,
      Price: rolePrice(config, role)}, 'Accepted');
    accepted.push({id, role, frame: result.frame, opening: Boolean(opening)});
    return id;
  };
  const fireside = await waitCamp(state, peer, row => unassigned(row).some(entry => openingIds.has(entry.Id)
    && entry.AtMainBuilding && entry.Activity === 'Idle'), 'an opening survivor waits at the fire',
  {limitMs: 30_000});
  const veteran = unassigned(fireside).find(entry => openingIds.has(entry.Id) && entry.AtMainBuilding
    && entry.Activity === 'Idle');
  const warrior = await assign('melee-warrior', veteran.Id);
  const hunters = [];
  for (let index = 0; index <= bows; index++) hunters.push(await assign('hunter'));
  const waiting = hunters.at(-1);
  const armed = hunters.slice(0, bows);
  const trip = kind => kind === 'CollectingEquipment' || kind === 'RestockingArrows';
  const hunting = await waitAll(state, peer, Object.fromEntries([
    ...armed.map(id => [id, row => holds(row, id, 'IT-07') && holds(row, id, 'IT-02')]),
    ['hunting', row => armed.some(id => person(row, id)?.Activity === 'Hunting')],
    ['waiting', row => person(row, waiting)?.Activity === 'WaitingForEquipment'],
    ['guarding', row => person(row, warrior)?.Activity === 'Guarding' && holds(row, warrior, 'IT-04')],
  ]), 'hunters equipped', {limitMs: 120_000});
  frames();
  const activities = id => frames.rows.map(row => row.People.find(entry => entry.Id === id)?.Activity);
  for (const id of armed) {
    const seen = activities(id);
    const hunted = seen.indexOf('Hunting');
    assert(seen.findIndex(trip) >= 0 && (hunted < 0 || seen.findIndex(trip) < hunted),
      id + ' took its equipment at the stash before hunting: ' + [...new Set(seen)].join());
  }
  assert(!activities(waiting).some(kind => kind === 'Hunting'), 'the waiting hunter has no bow to hunt with');
  assert.equal(person(hunting.guarding, warrior).TargetId, null, 'warrior guards the refuge');
  const equipped = await stashContents(state, peer);
  assert.equal(stashCount(equipped, 'IT-07'), 0, 'no stash bow left');
  // Automatic gear upgrades (07-15) may hand further stash clubs to other survivors: every club that left the stash
  // is held by an ordinary survivor, the warrior's among them.
  const heldClubs = world(current(peer)).Actors.filter(entry => !entry.Hostile)
    .flatMap(entry => entry.Equipment ?? []).filter(entry => entry.DefinitionId === 'IT-04').length;
  assert(stashCount(equipped, 'IT-04') < clubs, 'the warrior took a stash club');
  assert.equal(clubs - stashCount(equipped, 'IT-04'), heldClubs, 'every stash club is held, none created');
  const allBows = world(current(peer)).Actors.flatMap(entry => entry.Equipment ?? [])
    .filter(entry => entry.DefinitionId === 'IT-07').length;
  assert.equal(allBows, bows + 1, 'no bow was created (four hunters and the ranged stand-in)');
  const away = await waitCamp(state, peer, row => armed.some(id => !person(row, id).AtMainBuilding
    && person(row, id).Activity === 'Hunting'), 'a hunter away', {limitMs: 60_000});
  const awayId = armed.find(id => !person(away, id).AtMainBuilding && person(away, id).Activity === 'Hunting');
  const before = money(current(peer));
  const notAt = await campAction(state, peer, 'camp-role', {Survivor: awayId, Role: 'gatherer',
    Price: rolePrice(config, 'gatherer')}, 'NotAtMainBuilding');
  const same = await campAction(state, peer, 'camp-role', {Survivor: waiting, Role: 'hunter', Price: 0},
    'NotEligible');
  assert.equal(money(await sample(state, peer, row => row.frame > same.frame, 'after refusals')), before,
    'refused role changes charge nothing');
  // A bow-holding hunter at the main building (hunters leave carcasses to the haulers, 07-19).
  const returned = await waitCamp(state, peer, row => armed.some(id => person(row, id).AtMainBuilding
    && holds(row, id, 'IT-07')), 'a bow-holding hunter at the main building', {limitMs: 300_000});
  const returner = armed.find(id => person(returned, id).AtMainBuilding && holds(returned, id, 'IT-07'));
  const preReturn = await stashContents(state, peer);
  const unassign = await campAction(state, peer, 'camp-role', {Survivor: returner, Role: 'unassigned',
    Price: rolePrice(config, 'unassigned')}, 'Accepted');
  const afterUnassign = await waitAll(state, peer, {
    deposited: row => person(row, returner)?.Role === 'unassigned' && !holds(row, returner, 'IT-07'),
    collected: row => holds(row, waiting, 'IT-07'),
  }, 'returned bow re-equips the waiting hunter', {limitMs: 120_000, near: MeleeStepMs});
  frames();
  const span = frames.rows.filter(row => row.frame > unassign.frame).map(row => row.People
    .find(entry => entry.Id === returner)?.Activity);
  const deposit = span.indexOf('Depositing');
  const firstOther = span.findIndex(kind => !['Depositing', 'Delivering', 'Returning', 'Hunting'].includes(kind));
  const released = frames.rows.findIndex(row => row.frame > unassign.frame
    && !row.Actors.find(entry => entry.Id === returner)?.Equipment?.some(item => item.DefinitionId === 'IT-07'));
  const waitingSpan = frames.rows.filter(row => row.frame > unassign.frame).map(row => row.People
    .find(entry => entry.Id === waiting)?.Activity);
  const finalStash = await stashContents(state, peer);
  assert.equal(stashCount(finalStash, 'IT-07'), 0, 'the returned bow went to the waiting hunter');
  const spent = startMoney - money(current(peer));
  assert.equal(spent, recruits * recruitPrice(config) + hunters.length * rolePrice(config, 'hunter')
    + rolePrice(config, 'melee-warrior') + rolePrice(config, 'unassigned'), 'exact charges');
  frames.stop();
  return evidence(state, 'phase07.headless.roles', [peer], {first, withdrawn, accepted, bows, allBows,
    waiting, warrior, veteran, recruits, guarding: person(hunting.guarding, warrior), awayId, notAt: notAt.runAction,
    same: same.runAction, returner, preReturn: {bows: stashCount(preReturn, 'IT-07'),
      arrows: stashCount(preReturn, 'IT-02'), meat: stashCount(preReturn, 'IT-10')},
    afterUnassign: Object.fromEntries(Object.entries(afterUnassign).map(([name, row]) => [name, row.frame])),
    returnerSpan: [...new Set(span)], deposit, firstOther, released, waitingSpan: [...new Set(waitingSpan)],
    finalStash: {bows: stashCount(finalStash, 'IT-07'), arrows: stashCount(finalStash, 'IT-02'),
      meat: stashCount(finalStash, 'IT-10'), clubs: stashCount(finalStash, 'IT-04')}, spent, steps: state.steps});
}

// Recruits through the People tab and assigns the lowest-ordinal unassigned survivor at the main building (a fresh
// recruit: the opening survivors idle outside the main-building reach) to `role` with its Job button.
async function recruitAndJob(state, peer, role) {
  await campTab(state, peer, 'People');
  const recruit = await press(state, peer, campContent + 'RecruitButton', 'camp-recruit', 'recruit');
  assert.equal(recruit.status, 'Accepted', 'recruit');
  const ready = await sample(state, peer, row => row.frame >= recruit.result.frame
    && unassigned(row).some(entry => entry.AtMainBuilding), 'an unassigned survivor at the main building');
  const id = unassigned(ready).find(entry => entry.AtMainBuilding).Id;
  const change = await job(state, peer, id, role);
  assert.equal(change.status, 'Accepted', 'job ' + role);
  await sample(state, peer, row => person(row, id)?.Role === role, id + ' is a ' + role);
  return id;
}

async function closeCamp(state, peer) {
  await tap(state, peer, key.escape);
  return sample(state, peer, row => !row.campWindow?.Open && !row.inventoryOpen, 'camp window closed');
}

// Fires the ranged stand-in at a named survivor and returns the accepted receipt frame.
async function shoot(state, peer, survivor) {
  const before = current(peer);
  await inject(state, peer, {action: 'fixture-attack', Target: 'fixture.camp.ranged',
    ...(survivor ? {Survivor: survivor} : {})});
  const result = await receipt(state, peer, 'fixture-attack', before, 'fixture-attack receipt');
  assert.equal(result.runAction.status, 'Accepted', 'fixture-attack');
  return result;
}

// The named survivor is the westmost living ordinary survivor, so a stand-in arrow from the west reaches it first.
const westmost = (row, id) => {
  const x = xOf(row, id);
  return x !== undefined && world(row).Actors.filter(entry => !entry.Hostile && entry.Id !== id)
    .every(entry => entry.X > x + 300);
};

async function gathering(state) {
  const {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  const withdrawn = await withdraw(state, peer, 1);
  await openCamp(state, peer);
  const gatherer = await recruitAndJob(state, peer, 'gatherer');
  const plants = new Map(config.map.plants.map(plant => [plant.id, plant]));
  // The gatherer empties every reachable plant before its first delivery (07-16), so it is hit while it works at a
  // left plant and is the westmost survivor, then followed to that delivery.
  const atPlant = row => {
    const entry = person(row, gatherer);
    const plant = plants.get(entry?.TargetId);
    return entry?.Activity === 'Gathering' && plant?.side === 'left'
      && Math.abs(xOf(row, gatherer) - plant.x * SubunitsPerUnit) <= 3000;
  };
  const regathered = await waitCamp(state, peer, row => atPlant(row) && westmost(row, gatherer),
    'gathering at a left plant as the westmost survivor', {limitMs: 120_000});
  // The gatherer rests safely inside the camp while it works and heals 2 HP/s through hits from beyond 12 u, so two
  // 22-point arrows leave it above the 60 % threshold by its next decision (07-27 finding 3, Tier-1
  // Upkeep_ArrowHurtGatherer_EatsOnlyBelowThreshold); the third puts it below and it eats. Shots 3 s apart keep the
  // second hit clearly above the threshold whichever step it lands in.
  const shots = [await shoot(state, peer, gatherer)];
  for (const label of ['second', 'third']) {
    for (let index = 0; index < 3; index++) await step(state, peer, NearStepMs, 'bow interval and regeneration');
    assert(westmost(current(peer), gatherer), 'still westmost before the ' + label + ' shot');
    assert.equal(person(current(peer), gatherer)?.Activity, 'Gathering', 'gathering before the ' + label + ' shot');
    shots.push(await shoot(state, peer, gatherer));
  }
  const firstHit = world(shots[0]).Elapsed;
  const delivered = await waitCamp(state, peer, row => person(row, gatherer)?.Activity === 'Delivering',
    'first delivery', {limitMs: 300_000});
  const unloaded = await waitCamp(state, peer, row => person(row, gatherer)?.Activity !== 'Delivering',
    'delivery finished', {limitMs: 60_000});
  frames();
  frames.stop();
  const rows = frames.rows;
  const activity = row => row.People.find(entry => entry.Id === gatherer);
  // Gathering: target plant contact and one item per >= 3 s of gathering there (within one step of slack).
  const maxStep = Math.max(...state.steps.map(entry => entry.size));
  const harvest = [];
  let spent = new Map();
  for (let index = 1; index < rows.length; index++) {
    const previous = rows[index - 1], row = rows[index];
    const was = activity(previous);
    if (was?.Activity === 'Gathering') {
      const plant = plants.get(was.TargetId);
      assert(plant, 'gathering targets a Plants row: ' + was.TargetId);
      const reach = Math.abs(previous.Actors.find(entry => entry.Id === gatherer).X - plant.x * SubunitsPerUnit);
      if (reach <= 3000) spent.set(plant.id, (spent.get(plant.id) ?? 0) + row.Elapsed - previous.Elapsed);
    }
    for (const plant of row.Plants) {
      const old = previous.Plants.find(entry => entry.Id === plant.Id);
      assert(plant.Stock >= 0, plant.Id + ' stock never below 0');
      if (old && plant.Stock < old.Stock) {
        harvest.push({plant: plant.Id, at: row.Elapsed, frame: row.frame, spent: spent.get(plant.Id) ?? 0,
          count: old.Stock - plant.Stock});
        assert.equal(old.Stock - plant.Stock, 1, plant.Id + ' one item at a time');
        const x = previous.Actors.find(entry => entry.Id === gatherer).X;
        assert(Math.abs(x - plants.get(plant.Id).x * SubunitsPerUnit) <= 3000, 'harvested within 3 u of ' + plant.Id);
        assert(spent.get(plant.Id) + maxStep >= 3000, plant.Id + ' one item per 3 s of gathering: ' + spent.get(plant.Id));
        spent.set(plant.Id, (spent.get(plant.Id) ?? 0) - 3000);
      }
    }
  }
  assert(harvest.length > 0, 'the gatherer harvested');
  // Delivery: the stash food stock rises by at most the items harvested before the first delivery.
  const deliveryStart = rows.findIndex(row => row.frame >= delivered.frame);
  const deliveryEnd = rows.findIndex(row => row.frame >= unloaded.frame);
  const carried = new Map();
  for (const entry of harvest.filter(item => item.frame <= rows[deliveryEnd].frame)) {
    const food = plants.get(entry.plant).kind === 'berry' ? 'IT-08' : 'IT-09';
    carried.set(food, (carried.get(food) ?? 0) + entry.count);
  }
  const stock = (row, food) => row.camp?.Foods?.find(entry => entry.DefinitionId === food)?.Stock;
  // The hurt gatherer eats a harvested cargo item in place; it is still below the threshold after that bite, so the
  // Eating row is published until it has healed above it (07-15). It has no reserve before its first delivery, so
  // every meal consumes harvested food. At that delivery a calm gatherer also tops its reserve up from the stash
  // (at most npcReserveItems), so per food stash gain = harvested - eaten - withdrawn.
  const opening = rows.find(row => row.camp?.Foods);
  const deliveries = {};
  let lost = 0;
  for (const [food, count] of carried) {
    deliveries[food] = {count, before: stock(opening, food), after: stock(rows[deliveryEnd], food)};
    const gain = deliveries[food].after - deliveries[food].before;
    assert(gain <= count, food + ' stash gain at most what was harvested: ' + gain + '/' + count);
    lost += count - gain;
  }
  const hitAt = world(shots.at(-1)).Elapsed;
  const eatingStarts = rows.filter((row, index) => index > 0 && activity(row)?.Activity === 'Eating'
    && activity(rows[index - 1])?.Activity !== 'Eating').map(row => row.Elapsed);
  const spanMs = world(delivered).Elapsed - firstHit;
  const mealsMax = 1 + Math.floor(spanMs / 6000);
  const reserve = config.food.consumption.npcReserveItems;
  assert(eatingStarts.length >= 1, 'the gatherer below the threshold eats before its first delivery');
  assert(eatingStarts[0] >= hitAt && eatingStarts[0] <= world(delivered).Elapsed,
    'the meal follows the third shot: ' + eatingStarts[0] + ' after ' + hitAt);
  assert(eatingStarts.length <= mealsMax, 'meals at least 6 s apart: ' + eatingStarts.length + ' in ' + spanMs);
  assert(lost >= eatingStarts.length && lost <= mealsMax + reserve,
    'harvested food is delivered, eaten or offset by the reserve top-up: ' + lost);
  for (let index = 1; index < eatingStarts.length; index++) {
    assert(eatingStarts[index] - eatingStarts[index - 1] >= 6000, 'meals at least 6 s apart');
  }
  return evidence(state, 'phase07.headless.gathering', [peer], {first, withdrawn, gatherer, harvest, deliveries,
    lost, delivered: delivered.frame, regathered: {frame: regathered.frame,
      target: person(regathered, gatherer).TargetId}, shots: shots.map(shot => shot.runAction), hitAt,
    eatingStarts, steps: state.steps});
}

async function hunting(state) {
  const {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  const withdrawn = await withdraw(state, peer, 1);
  const opening = await stashContents(state, peer);
  await openCamp(state, peer);
  const hunter = await recruitAndJob(state, peer, 'hunter');
  await closeCamp(state, peer);
  const species = Object.fromEntries(config.food.wildlife.prey.map(prey => [prey.preyId, prey.meat]));
  const equipped = await waitCamp(state, peer, row => holds(row, hunter, 'IT-07') && holds(row, hunter, 'IT-02'),
    'hunter equipped', {limitMs: 60_000});
  const afterTrip = await stashContents(state, peer);
  assert.equal(stashCount(opening, 'IT-07') - stashCount(afterTrip, 'IT-07'), 1, 'one stash bow taken');
  const arrowsTaken = stashCount(opening, 'IT-02') - stashCount(afterTrip, 'IT-02');
  assert(arrowsTaken > 0 && arrowsTaken <= 30, 'up to 30 arrows taken: ' + arrowsTaken);
  const kill = await waitCamp(state, peer, row => world(row).Loot.some(entry => entry.Id.startsWith('carcass.')),
    'a carcass appears', {limitMs: 180_000});
  const carcass = world(kill).Loot.find(entry => entry.Id.startsWith('carcass.')).Id;
  const animal = carcass.slice('carcass.'.length);
  const prey = zoneOf(config.map, animal).species;
  const meatBefore = await sample(state, peer, row => foodStock(row, 'IT-10') !== undefined, 'meat stock');
  const emptied = await waitCamp(state, peer, row => !world(row).Loot.some(entry => entry.Id === carcass),
    'the carcass empties', {limitMs: 240_000});
  // Hunters leave their kills to the haulers (07-19); every carcass of the hunt empties into the stash.
  const cleared = await waitCamp(state, peer, row => !world(row).Loot.some(entry => entry.Id.startsWith('carcass.'))
    && world(row).People.every(entry => entry.Activity !== 'Hauling'), 'every carcass emptied', {limitMs: 240_000});
  const afterRestock = await stashContents(state, peer);
  frames();
  frames.stop();
  const rows = frames.rows;
  const border = rows[0].CampRight;
  const portal = config.map.portals.find(entry => entry.id === 'right.portal.1').x * SubunitsPerUnit;
  const beyond = config.food.wildlife.hunterBeyondBorderUnits * SubunitsPerUnit;
  const hunted = rows.filter(row => row.People.find(entry => entry.Id === hunter)?.Activity === 'Hunting');
  assert(hunted.length > 0, 'the hunter hunted');
  for (const row of hunted) {
    const target = row.People.find(entry => entry.Id === hunter).TargetId;
    const x = row.Actors.find(entry => entry.Id === hunter).X;
    assert(!target || target.startsWith('right.'), 'hunts the right side only: ' + target);
    assert(x >= -4000 && x <= border + beyond && x < portal, 'hunter within its range: ' + x);
  }
  assert(!rows.at(-1).Wildlife.some(entry => entry.Id === animal), 'the animal is gone');
  const strikes = [...new Set(rows.map(row => row.Actors.find(entry => entry.Id === hunter)?.StrikeAt)
    .filter(at => at !== null && at !== undefined))];
  assert(strikes.length > 0, 'the hunter shot');
  const killed = [...new Set(rows.flatMap(row => row.Loot.filter(entry => entry.Id.startsWith('carcass.'))
    .map(entry => entry.Id.slice('carcass.'.length))))];
  for (const id of killed) assert(!rows.at(-1).Wildlife.some(entry => entry.Id === id), id + ' is gone');
  const expectedMeat = killed.reduce((total, id) => total + species[zoneOf(config.map, id).species], 0);
  const meat = stashCount(afterRestock, 'IT-10') - stashCount(afterTrip, 'IT-10');
  assert.equal(meat, expectedMeat, 'the stash gains each killed species meat');
  return evidence(state, 'phase07.headless.hunting', [peer], {first, withdrawn, hunter, equipped: equipped.frame,
    arrowsTaken, carcass, prey, killed, meatPerPrey: species, meatBefore: foodStock(meatBefore, 'IT-10'),
    emptied: {frame: emptied.frame, meat: foodStock(emptied, 'IT-10')}, cleared: cleared.frame, meat, expectedMeat,
    shots: strikes, arrows: [stashCount(afterTrip, 'IT-02'), stashCount(afterRestock, 'IT-02')], steps: state.steps});
}

const standIns = ['fixture.camp.melee', 'fixture.camp.ranged'];
const corpseOf = (row, survivor) => (row.Corpses ?? world(row).Corpses).find(entry => entry.SurvivorId === survivor);

async function safety(state) {
  const {peer, first} = await enter(state, 'solo', 'camp-breach');
  const config = content(state.root);
  const sprint = config.survivors.sprintSpeedUnitsPerSecond;
  const danger = config.survivors.safeEnemyDistanceUnits * SubunitsPerUnit;
  const refuge = config.survivors.refugeDistanceUnits * SubunitsPerUnit;
  const pairX = xOf(first, standIns[1]);
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  const withdrawn = await withdraw(state, peer, 1);
  await openCamp(state, peer);
  await campTab(state, peer, 'People');
  // The warrior is assigned at once, while the recruit still stands at the stash; the fireside place it frees takes
  // the second recruit, which flees and later hunts.
  const warrior = await recruitAndJob(state, peer, 'melee-warrior');
  const beforeRecruit = await sample(state, peer, row => person(row, warrior)?.Role === 'melee-warrior', 'warrior set');
  const recruitPress = await press(state, peer, campContent + 'RecruitButton', 'camp-recruit', 'recruit in danger');
  assert.equal(recruitPress.status, 'Accepted');
  const known = new Set(world(beforeRecruit).People.map(entry => entry.Id));
  const spawned = await sample(state, peer, row => world(row).People.some(entry => !known.has(entry.Id)),
    'the recruit appears');
  const recruit = world(spawned).People.find(entry => !known.has(entry.Id)).Id;
  assert(Math.abs(xOf(spawned, recruit) - pairX) <= danger, 'the recruit spawns within the danger reach');
  const hunterPress = await job(state, peer, recruit, 'hunter');
  assert.equal(hunterPress.status, 'Accepted', 'the recruit is assigned to hunt while it can');
  await closeCamp(state, peer);
  const fled = await waitCamp(state, peer, row => Math.abs(xOf(row, recruit) - pairX) > danger,
    'the recruit leaves the danger reach', {near: MeleeStepMs, limitMs: 30_000});
  const dead = await waitCamp(state, peer, row => standIns.every(id => world(row).Corpses
    .some(entry => entry.SurvivorId === id)), 'both stand-ins are corpses', {near: MeleeStepMs, limitMs: 120_000});
  const guarding = await waitCamp(state, peer, row => person(row, warrior)?.Activity === 'Guarding',
    'the warrior guards again', {limitMs: 30_000});
  const clock = world(current(peer)).Clock;
  const dusk = clock.PhaseEndsAt;
  await advance(state, peer, dusk - EdgeWindowMs, [dusk - 30_000, dusk], {reason: 'into the evening'});
  const night = await waitCamp(state, peer, row => world(row).Clock.Night, 'nightfall', {limitMs: 30_000});
  const home = await waitCamp(state, peer, row => world(row).Clock.Night
    && Math.abs(xOf(row, recruit)) <= refuge && person(row, recruit).Activity !== 'Retreating'
    && person(row, recruit).Activity !== 'Returning', 'the hunter is home', {limitMs: 120_000});
  frames();
  frames.stop();
  const rows = frames.rows;
  const at = (row, id) => row.People.find(entry => entry.Id === id);
  // The recruit flees with reason Danger and one InterruptedDanger event, without teleporting.
  const fleeing = rows.filter(row => row.frame >= spawned.frame && row.frame <= fled.frame);
  assert(fleeing.some(row => at(row, recruit)?.Activity === 'Fleeing' && at(row, recruit).Reason === 'Danger'),
    'the recruit flees with reason Danger');
  noTeleport(fleeing, recruit, sprint, 'fleeing recruit');
  const interrupted = [...ledger(rows).values()].filter(event => event.Kind === 'InterruptedDanger'
    && event.Subject === recruit);
  assert.equal(interrupted.length, 1, 'one InterruptedDanger event for the recruit');
  // While the pair lives, no work target lies within the danger reach of the pair.
  const plants = new Map(config.map.plants.map(plant => [plant.id, plant.x * SubunitsPerUnit]));
  for (const row of rows.filter(entry => entry.frame < dead.frame)) {
    for (const entry of row.People) {
      if (!['Gathering', 'Building', 'Repairing', 'Clearing'].includes(entry.Activity) || !entry.TargetId) continue;
      const x = plants.get(entry.TargetId) ?? row.Sites.find(site => site.Id === entry.TargetId)?.X;
      assert(x === undefined || Math.abs(x - pairX) > danger, entry.Id + ' works inside the danger reach');
    }
  }
  // The warrior defends with ≤ 300 ms steps and real equipment until both stand-ins are corpses.
  const defending = rows.filter(row => at(row, warrior)?.Activity === 'Defending');
  assert(defending.length > 0, 'the warrior defended');
  const defendSteps = state.steps.filter(entry => defending.some(row => Math.abs(row.Elapsed - entry.before) <= 50));
  assert(defendSteps.every(entry => entry.size <= MeleeStepMs), 'melee steps at most 300 ms');
  const weapons = defending.map(row => row.Actors.find(entry => entry.Id === warrior)?.Equipment
    ?.filter(item => item.Slot.endsWith('hand')).map(item => item.DefinitionId) ?? []);
  // At nightfall the exterior hunter retreats with reason Nightfall, once, and walks home without a jump.
  const evening = rows.filter(row => row.frame >= night.frame);
  assert(evening.some(row => ['Retreating', 'Returning'].includes(at(row, recruit)?.Activity)
    && at(row, recruit).Reason === 'Nightfall'), 'the hunter retreats at nightfall');
  const exterior = rows.find(row => row.frame >= night.frame);
  assert(Math.abs(exterior.Actors.find(entry => entry.Id === recruit).X) > refuge, 'the hunter was exterior');
  noTeleport(evening.filter(row => row.frame <= home.frame), recruit, sprint, 'retreating hunter');
  assert.equal([...ledger(rows).values()].filter(event => event.Kind === 'InterruptedNightfall'
    && event.Subject === recruit).length, 1, 'one InterruptedNightfall event');
  assert(evening.every(row => at(row, warrior)?.Activity === 'Guarding'), 'the warrior keeps guarding');
  return evidence(state, 'phase07.headless.safety', [peer], {first, withdrawn, warrior, recruit, pairX,
    spawned: {frame: spawned.frame, x: xOf(spawned, recruit)}, fled: fled.frame, interrupted,
    defending: {frames: defending.length, from: defending[0].Elapsed, to: defending.at(-1).Elapsed,
      weapons: [...new Set(weapons.map(list => list.join('+')))]}, defendSteps: defendSteps.length,
    dead: dead.frame, guarding: guarding.frame, night: night.frame, home: {frame: home.frame, x: xOf(home, recruit)},
    steps: state.steps});
}

// Every item Id inside a selected external target (or the own inventory), nested windows included.
async function inventoryIds(state, peer, target) {
  const scope = target ? 'external' : 'own';
  let base;
  if (target) {
    await campAction(state, peer, 'select', target, 'Ready');
    base = await sample(state, peer, row => external(row)?.Header.TargetId === target.TargetId,
      'contents of ' + target.TargetId);
  } else {
    base = await sample(state, peer, row => own(row), 'own inventory');
  }
  return nestedIds(state, peer, scope, base.phase06.Views[scope].Rows);
}

// Every stash item Id on every page, nested windows included. A stash selection covers one page and its descendants,
// so each page is browsed before its containers open (07-27 finding 2: hauled boots arrived in the pocket of a hauled
// shirt on stash page 2, which a page-1 census never opened).
async function stashIds(state, peer) {
  await campAction(state, peer, 'select', stash, 'Ready');
  let view = external(await sample(state, peer, row => external(row)?.Header.TargetId === stash.TargetId
    && external(row).Header.Page === 1, 'stash page 1'));
  const ids = [];
  for (let page = 1; ; page++) {
    for (const entry of await nestedIds(state, peer, 'external', view.Rows)) {
      if (!ids.some(known => known.Id === entry.Id)) ids.push(entry);
    }
    if (page >= view.Header.PageCount) return ids;
    await campAction(state, peer, 'browse', {Token: view.Token, Page: page + 1}, 'Ready');
    view = external(await sample(state, peer, row => external(row)?.Header.Page === page + 1,
      'stash page ' + (page + 1)));
  }
}

// The rows plus every item up to three container levels below them, read through workspace windows of `scope`.
async function nestedIds(state, peer, scope, top) {
  const rows = [...top];
  let opened = [];
  for (let depth = 0; depth < 3; depth++) {
    const containers = rows.filter(entry => entry.StorageWidth > 0).map(entry => entry.Id)
      .filter(id => !opened.includes(id));
    if (!containers.length) break;
    opened = [...opened, ...containers];
    const own = scope === 'own';
    await inject(state, peer, {action: 'phase06-workspace', own: own ? opened : [], external: own ? [] : opened});
    const windows = await sample(state, peer, row => opened.every(id => Object.entries(row.phase06.Views)
      .some(([name, view]) => name.startsWith(scope + '.') && view.Header.ContainerId === id)), 'nested ' + scope);
    for (const [name, view] of Object.entries(windows.phase06.Views)) {
      if (!name.startsWith(scope + '.')) continue;
      for (const entry of view.Rows) if (!rows.some(known => known.Id === entry.Id)) rows.push(entry);
    }
  }
  await inject(state, peer, {action: 'phase06-workspace', own: [], external: []});
  return rows.map(({Id, DefinitionId, Quantity}) => ({Id, DefinitionId, Quantity}));
}

async function hauling(state) {
  const {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  const withdrawn = await withdraw(state, peer, 1);
  const owner = first.phase06.control;
  const original = await inventoryIds(state, peer, null);
  const wall = config.map.walls.find(entry => entry.id === 'left.wall.1');
  const station = (wall.x - 2) * SubunitsPerUnit;
  await walkTo(state, peer, station, row => Math.abs(xOf(row) - station) <= 500, 'walk to left.wall.1');
  await tap(state, peer, key.interact);
  const panel = await sample(state, peer, row => row.campWindow?.Site === wall.id, 'site panel of ' + wall.id);
  let alive = panel;
  const shots = [];
  while (!(alive.spectator?.Visible || alive.phase06.deathEpoch > 0)) {
    assert(shots.length < 10, 'the player dies within ten arrows');
    shots.push((await shoot(state, peer, null)).runAction);
    await step(state, peer, NearStepMs, 'arrow flight');
    alive = await step(state, peer, MeleeStepMs, 'bow interval');
  }
  const died = alive;
  frames();
  const deathFrame = frames.rows.find(row => row.frame >= panel.frame && (row.Corpses ?? [])
    .some(entry => entry.SurvivorId === owner));
  assert(deathFrame, 'a corpse row for the old survivor');
  assert.equal(deathFrame.campWindow?.Site ?? null, null, 'the site panel closes with access');
  const corpse = corpseOf(deathFrame, owner).Id;
  const ready = await sample(state, peer, row => row.spectator?.CanRespawn, 'respawn gate');
  await activate(state, peer, 'SpectatorCard/Respawn');
  const successor = await sample(state, peer, row => row.phase06.epoch > 0 && row.phase06.control
    && row.phase06.control !== owner, 'explicit respawn');
  const heir = successor.phase06.control;
  // The haulers walk to the corpse together and carry its items east. A stand-in arrow reaches a hauler only while it
  // stands or walks toward the stand-ins: arrows aimed at a receding hauler fall short (07-27 measurement), so the
  // carrier's death mid-delivery stays a Tier-1 proof (07-19). This row follows the hauling itself.
  const hauled = await waitCamp(state, peer, row => world(row).People.some(entry => entry.Activity === 'Hauling'
    && entry.TargetId === corpse), 'haulers head for the corpse', {limitMs: 60_000});
  const haulers = world(hauled).People.filter(entry => entry.Activity === 'Hauling').map(entry => entry.Id);
  const loaded = await waitCamp(state, peer, row => world(row).People.some(entry => entry.Activity === 'Hauling'
    && entry.TargetId === stash.TargetId), 'a hauler carries corpse items to the stash', {limitMs: 60_000});
  const settled = await waitCamp(state, peer, row => world(row).People.every(entry => entry.Activity !== 'Hauling'),
    'every hauler idle', {limitMs: 240_000});
  frames();
  const carriers = [...new Set(frames.rows.flatMap(row => row.People.filter(entry => entry.Activity === 'Hauling')
    .map(entry => entry.Id)))];
  const census = {
    source: await walkAndList(state, peer, corpse, world(settled).Corpses.find(entry => entry.Id === corpse)?.X),
    own: await inventoryIds(state, peer, null),
  };
  await toMain(state, peer);
  census.stash = await stashIds(state, peer);
  for (const id of carriers) {
    const x = xOf(current(peer), id);
    await walkTo(state, peer, x, row => Math.abs(xOf(row) - xOf(row, id)) <= 1500, 'walk to hauler ' + id);
    census['npc:' + id] = await inventoryIds(state, peer, {TargetKind: 'Npc', TargetId: id});
  }
  frames.stop();
  const places = Object.fromEntries(original.map(item => [item.Id, Object.entries(census)
    .filter(([, list]) => list.some(entry => entry.Id === item.Id)).map(([place]) => place)]));
  for (const [id, where] of Object.entries(places)) {
    assert.equal(where.length, 1, 'item ' + id + ' is in exactly one place: ' + where.join() + ' '
      + JSON.stringify({original, census}).slice(0, 3000));
  }
  // Every corpse item, the boots included (Tier-1 HaulCorpse_EquippedBoots_EveryItemReachesTheStash), is in the stash
  // at some depth.
  const boots = original.find(entry => entry.DefinitionId === 'IT-17');
  assert(boots, 'the old survivor wore boots');
  for (const item of original) assert.deepEqual(places[item.Id], ['stash'], 'corpse item ' + item.Id + ' in the stash');
  const sum = list => list.filter(entry => entry.DefinitionId === 'IT-01').reduce((total, entry) => total
    + entry.Quantity, 0);
  const final = await sample(state, peer, row => header(row)?.StashMoney !== undefined, 'final stash money');
  const total = header(final).StashMoney + money(final) + sum(census.source);
  const opening = config.run.initialStash.find(entry => entry.item === 'IT-01').quantity;
  assert.equal(total, opening, 'stash, carried and corpse money');
  return evidence(state, 'phase07.headless.hauling', [peer], {first, withdrawn, original, panel: panel.campWindow,
    shots, died: died.frame, corpse, ready: ready.frame, heir, haulers, carriers, loaded: loaded.frame, census,
    places, money: {stash: header(final).StashMoney, carried: money(final), source: sum(census.source), total},
    steps: state.steps});
}

async function walkAndList(state, peer, corpse, x) {
  if (x === undefined) return [];
  await walkTo(state, peer, x, row => Math.abs(xOf(row) - x) <= 1500, 'walk to ' + corpse);
  return inventoryIds(state, peer, {TargetKind: 'Corpse', TargetId: corpse});
}

// ---------------------------------------------------------------------------------------------------------------
// Structure rows (walls, repairs, main-tiers, guards, clearing).

const siteX = (config, id) => [...config.map.walls, ...config.map.towers, ...config.map.clearings,
  ...config.map.portals].find(entry => entry.id === id).x * SubunitsPerUnit;
const tierOf = (config, id) => config.structures.tiers.find(entry => entry.structureId === id);
const bowDamage = config => config.combat.attacks.find(entry => entry.itemRef === 'IT-07').damage;
const orderControl = kind => siteBody + 'SiteBody/SiteColumn/Order_' + kind;
// Godot replaces the characters a node name cannot hold (the dots of site IDs) with underscores.
const nodeName = id => id.replace(/[.:@/"%]/g, '_');
const living = row => world(row).Actors.filter(entry => !entry.Hostile && !world(row).Corpses
  .some(corpse => corpse.SurvivorId === entry.Id));
// Every living non-hostile survivor (the player included) stands on the far side of `x` from the stand-ins, so a
// stand-in arrow reaches the structure contact at `x` first.
const allWest = x => row => living(row).every(entry => entry.X < x);
const allEast = x => row => living(row).every(entry => entry.X > x);
const eventsOf = (rows, kind, subject) => [...ledger(rows).values()].filter(entry => entry.Kind === kind
  && (subject === undefined || entry.Subject === subject));

// Walks the controlled survivor into [lo, hi] (subunits), correcting any overshoot after the key is released.
async function standAt(state, peer, lo, hi, label) {
  const inside = row => xOf(row) >= lo && xOf(row) <= hi;
  for (let attempt = 0; attempt < 4; attempt++) {
    const x = xOf(current(peer));
    if (!inside(current(peer))) await move(state, peer, x < lo ? key.right : key.left, inside, label);
    const still = await sample(state, peer, row => actor(row)?.Movement === 'idle', label + ' settled');
    if (inside(still)) return still;
  }
  throw new Error('CAMP_WAIT ' + label + ' x ' + xOf(current(peer)));
}

// Opens the site panel with E and, when the nearest site is another one, chooses `id` through the selector.
async function openSite(state, peer, id) {
  await sample(state, peer, row => row.campWindow?.Reach?.includes(id), id + ' in reach');
  if (!current(peer).campWindow?.Site) {
    await tap(state, peer, key.interact);
    await sample(state, peer, row => row.campWindow?.Site, 'E opens a site panel');
  }
  if (current(peer).campWindow.Site !== id) return chooseSite(state, peer, id);
  return sample(state, peer, row => row.campWindow?.Site === id && row.campWindow.SiteList === false,
    'site panel of ' + id);
}

// The panel builds its selector and list on the frames after the model changes, so a control is activated only a
// few committed frames after the observation that makes it appear.
async function settled(state, peer, label) {
  const base = current(peer).frame;
  return sample(state, peer, row => row.frame >= base + 3, label + ' built');
}

async function toggleList(state, peer, open) {
  await settled(state, peer, 'site selector');
  await activate(state, peer, siteBody + 'SiteSelector');
  const row = await sample(state, peer, entry => entry.campWindow?.SiteList === open, 'site list ' + open);
  await settled(state, peer, 'site list');
  return row;
}

async function chooseSite(state, peer, id) {
  await toggleList(state, peer, true);
  await activate(state, peer, siteBody + 'SiteChoices/Rows/SiteChoice_' + nodeName(id));
  const chosen = await sample(state, peer, row => row.campWindow?.Site === id && row.campWindow.SiteList === false,
    'site panel of ' + id);
  await settled(state, peer, 'site panel ' + id);
  return chosen;
}

async function closeSite(state, peer) {
  if (!current(peer).campWindow?.Site) return current(peer);
  await activate(state, peer, siteBody + 'CloseSite');
  return sample(state, peer, row => !row.campWindow?.Site, 'site panel closed');
}

// Presses one priced order button of the open site panel; returns the press with the charged money.
async function siteOrder(state, peer, kind, expected = 'Accepted') {
  const before = money(current(peer));
  const pressed = await press(state, peer, orderControl(kind), kind, 'site order ' + kind);
  assert.equal(pressed.status, expected, 'site order ' + kind);
  const after = await sample(state, peer, row => row.frame >= pressed.result.frame
    && (expected !== 'Accepted' || row.campWindow?.Feedback === 'camp.success.order'), kind + ' settled');
  return {...pressed, feedback: after.campWindow?.Feedback, charged: before - money(after)};
}

// Presses one Main building tab order with the camp window open at the main building.
async function mainOrder(state, peer, kind) {
  if (current(peer).campWindow?.Tab !== 'Main') await campTab(state, peer, 'Main');
  const before = money(current(peer));
  const pressed = await press(state, peer, campContent + 'MainOrder_' + kind, kind, 'main order ' + kind);
  assert.equal(pressed.status, 'Accepted', 'main order ' + kind);
  const after = await sample(state, peer, row => row.frame >= pressed.result.frame, kind + ' settled');
  return {...pressed, charged: before - money(after)};
}

// One production arrow from the ranged stand-in at a structure, through fixture-structure-attack.
async function strike(state, peer, target) {
  const before = current(peer);
  await inject(state, peer, {action: 'fixture-structure-attack', Attacker: 'fixture.camp.ranged', Target: target});
  const result = await receipt(state, peer, 'fixture-structure-attack', before, 'structure attack receipt');
  assert.equal(result.runAction.status, 'Accepted', 'fixture-structure-attack ' + target);
  return result;
}

// Fires up to `count` arrows at a structure (or until `stop` holds), each only once `clear` holds on a committed
// frame (no ordinary survivor between the stand-in and the target), stepping through flight and the bow interval.
async function volley(state, peer, target, count, clear, label, stop = () => false) {
  const shots = [];
  for (let index = 0; index < count && !stop(current(peer)); index++) {
    const ready = await waitCamp(state, peer, clear, label + ': nobody between the stand-in and ' + target,
      {limitMs: 30_000});
    shots.push({frame: ready.frame, Elapsed: elapsedOf(ready), health: site(ready, target)?.Health,
      status: (await strike(state, peer, target)).runAction.status});
    await step(state, peer, NearStepMs, 'arrow flight');
    await step(state, peer, MeleeStepMs, 'bow interval');
  }
  return shots;
}

// Equips one stash backpack (IT-23) in the controlled survivor's backpack slot through Phase 6 place.
async function equipBackpack(state, peer) {
  if (own(current(peer))?.Rows.some(entry => entry.DefinitionId === 'IT-23')) return;
  await campAction(state, peer, 'select', stash, 'Ready');
  const open = await sample(state, peer, row => external(row)?.Header.TargetId === stash.TargetId
    && external(row).Rows.some(entry => entry.DefinitionId === 'IT-23'), 'stash backpack');
  const bag = external(open).Rows.find(entry => entry.DefinitionId === 'IT-23');
  await campAction(state, peer, 'place', {Item: {Id: bag.Id, Stamp: bag.Stamp}, Token: external(open).Token,
    Container: null, Amount: null, Destination: {Kind: 'equipment', TargetId: open.phase06.control,
      Slot: 'backpack', GridId: null, X: null, Y: null, Rotated: null}}, 'Applied');
  await sample(state, peer, row => own(row)?.Rows.some(entry => entry.Id === bag.Id), 'backpack equipped');
}

// The health series of one site across frames, one entry per change.
function healthSeries(rows, id) {
  const series = [];
  for (const row of rows) {
    const entry = row.Sites.find(item => item.Id === id);
    const value = entry ? [entry.State, entry.Health] : null;
    if (JSON.stringify(series.at(-1)?.value) !== JSON.stringify(value)) {
      series.push({Elapsed: row.Elapsed, frame: row.frame, value});
    }
  }
  return series;
}

// The distinct consecutive (Activity, TargetId) pairs of one survivor.
function trail(rows, id) {
  const pairs = [];
  for (const row of rows) {
    const entry = row.People.find(item => item.Id === id);
    const pair = entry ? entry.Activity + ':' + entry.TargetId : 'absent';
    if (pairs.at(-1) !== pair) pairs.push(pair);
  }
  return pairs;
}

async function walls(state) {
  const {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  const wallId = 'left.wall.1';
  const towerId = 'left.tower.1';
  const wall = siteX(config, wallId);
  const tier = tierOf(config, 'wall-1');
  const frameHealth = config.structures.construction.unfinishedHealthFraction * tier.maximumHealth;
  const damage = bowDamage(config);
  const walk = config.survivors.walkSpeedUnitsPerSecond;
  const refuge = config.survivors.refugeDistanceUnits * SubunitsPerUnit;
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  const withdrawn = await withdraw(state, peer, 1);
  // The frame is ordered from X in [-28, -24): within 3 u of the wall and out of the tower's reach.
  await standAt(state, peer, wall - 1500, wall - 500, 'stand west of ' + wallId);
  const reach = current(peer).campWindow.Reach;
  await openSite(state, peer, wallId);
  const build = await siteOrder(state, peer, 'camp-build');
  assert.equal(build.charged, tier.price, 'construction price');
  const framed = await waitCamp(state, peer, row => site(row, wallId)?.State === 'Frame', 'frame appears',
    {limitMs: 10_000});
  assert.deepEqual([site(framed, wallId).Health, site(framed, wallId).Maximum], [frameHealth, tier.maximumHealth],
    'the frame starts at the unfinished fraction');
  const completed = await waitCamp(state, peer, row => site(row, wallId)?.State === 'Completed', 'wall completed',
    {limitMs: 120_000});
  assert.deepEqual([site(completed, wallId).Tier, site(completed, wallId).Health], [1, tier.maximumHealth]);
  const bordered = await waitCamp(state, peer, row => world(row).CampLeft === wall, 'border at the wall',
    {limitMs: 5000});
  // The warrior: recruit and assign at the main building, then guard the completed wall.
  await closeSite(state, peer);
  await toMain(state, peer);
  await openCamp(state, peer);
  const warrior = await recruitAndJob(state, peer, 'melee-warrior');
  await closeCamp(state, peer);
  const guarding = await waitCamp(state, peer, row => person(row, warrior)?.Activity === 'Guarding'
    && person(row, warrior).TargetId === wallId, 'the warrior guards ' + wallId, {limitMs: 120_000});
  // The player waits east of the wall contact and within its reach for the shots and the rebuild.
  await standAt(state, peer, wall + 1500, wall + 2500, 'stand east of ' + wallId);
  const shots = await volley(state, peer, wallId, 20, allEast(wall + 250), 'wall shots',
    row => site(row, wallId)?.State === 'Destroyed');
  const destroyed = await waitCamp(state, peer, row => site(row, wallId)?.State === 'Destroyed', 'wall destroyed',
    {limitMs: 10_000});
  const fallen = await waitCamp(state, peer, row => world(row).CampLeft === -refuge
    && person(row, warrior)?.TargetId === null, 'border and guard fall back', {limitMs: 10_000});
  const walked = await waitCamp(state, peer, row => person(row, warrior)?.Activity === 'Guarding'
    && actor(row, warrior)?.Movement === 'idle', 'the warrior settles', {limitMs: 60_000});
  await openSite(state, peer, wallId);
  const rebuild = await siteOrder(state, peer, 'camp-rebuild');
  assert.equal(rebuild.charged, tier.rebuildPrice, 'rebuild price');
  const reframed = await waitCamp(state, peer, row => site(row, wallId)?.State === 'Frame', 'rebuild frame',
    {limitMs: 10_000});
  assert.equal(site(reframed, wallId).Health, frameHealth, 'the rebuild frame starts at the unfinished fraction');
  const rebuilt = await waitCamp(state, peer, row => site(row, wallId)?.State === 'Completed'
    && world(row).CampLeft === wall && person(row, warrior)?.TargetId === wallId, 'rebuilt and guarded',
  {limitMs: 120_000});
  assert.deepEqual([site(rebuilt, wallId).Tier, site(rebuilt, wallId).Health], [1, tier.maximumHealth]);
  // The selector at -23 u and the Escape order: list, then panel, then the menu.
  await closeSite(state, peer);
  await standAt(state, peer, -23_300, -22_700, 'stand between the wall and the tower');
  const both = await sample(state, peer, row => [wallId, towerId].every(id => row.campWindow?.Reach?.includes(id)),
    'both sites in reach');
  await tap(state, peer, key.interact);
  const nearest = (await sample(state, peer, row => row.campWindow?.Site, 'E opens the nearest site')).campWindow.Site;
  const other = nearest === wallId ? towerId : wallId;
  const listed = await toggleList(state, peer, true);
  await activate(state, peer, siteBody + 'SiteChoices/Rows/SiteChoice_' + nodeName(other));
  const chosen = await sample(state, peer, row => row.campWindow?.Site === other && !row.campWindow.SiteList,
    'the other site chosen');
  await toggleList(state, peer, true);
  frames();
  const rows = frames.rows;
  // Judgments over every committed frame.
  const order = rows.filter(row => row.frame >= build.result.frame && row.frame <= completed.frame)
    .map(row => row.Sites.find(entry => entry.Id === wallId)).filter(entry => entry.Order === 'Construction');
  assert(order.length > 0 && order.every(entry => entry.Workers <= config.jobs.work.maximumWorkers),
    'at most the maximum workers');
  for (let index = 1; index < order.length; index++) assert(order[index].WorkDone >= order[index - 1].WorkDone);
  assert(order.some(entry => entry.Workers > 0 && entry.WorkDone > 0), 'work done rises with workers');
  assert.equal(eventsOf(rows.filter(row => row.frame <= destroyed.frame), 'OrderCompleted', wallId).length, 1,
    'one OrderCompleted for the construction');
  const assigned = rows.filter(row => row.frame >= guarding.frame);
  assert(assigned.every(row => row.People.find(entry => entry.Id === warrior)?.Activity !== 'Defending'),
    'the guarding warrior never engages the pair beyond the wall');
  const series = healthSeries(rows.filter(row => row.frame >= completed.frame && row.frame <= destroyed.frame),
    wallId);
  for (let index = 1; index < series.length; index++) {
    const [state0, before] = series[index - 1].value;
    const [state1, after] = series[index].value;
    if (state1 === 'Destroyed') { assert.equal(before <= damage, true, 'the last arrow destroys'); continue; }
    assert.equal(state0, 'Completed');
    assert.equal(before - after, damage, 'each arrow costs the bow damage');
  }
  noTeleport(rows.filter(row => row.frame >= destroyed.frame && row.frame <= walked.frame), warrior, walk,
    'the warrior walks back from the destroyed wall');
  const payments = eventsOf(rows.filter(row => row.frame > rebuild.before.frame && row.frame <= rebuilt.frame),
    'Payment');
  assert.equal(payments.length, 1, 'one rebuild payment');
  frames.stop();
  const evidenceRecord = {first, withdrawn, reach, build: {status: build.status, feedback: build.feedback,
    charged: build.charged}, frame: site(framed, wallId), completed: site(completed, wallId),
  border: world(bordered).CampLeft, warrior, guarding: person(guarding, warrior), shots,
  destroyed: site(destroyed, wallId), fallen: {CampLeft: world(fallen).CampLeft, guard: person(fallen, warrior)},
  rebuild: {status: rebuild.status, charged: rebuild.charged, payments}, reframed: site(reframed, wallId),
  rebuilt: site(rebuilt, wallId), selector: {reach: both.campWindow.Reach, listed: listed.campWindow,
    chosen: chosen.campWindow}, health: series};
  // Escape: the list closes, then the panel, then the run returns to the menu.
  await tap(state, peer, key.escape);
  const unlisted = await sample(state, peer, row => row.campWindow?.Site === other && !row.campWindow.SiteList,
    'Escape closes the site list');
  await tap(state, peer, key.escape);
  const unpanelled = await sample(state, peer, row => row.ready && !row.campWindow?.Site, 'Escape closes the panel');
  await tap(state, peer, key.escape);
  await wait(state, () => !current(peer)?.ready && !current(peer)?.phase06, 'Escape returns to the menu', 5000);
  return evidence(state, 'phase07.headless.walls', [peer], {...evidenceRecord, escape: {list: unlisted.frame,
    panel: unpanelled.frame}, steps: state.steps});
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
    'phase07.headless.sales': sales,
    'phase07.headless.roles': roles,
    'phase07.headless.gathering': gathering,
    'phase07.headless.hunting': hunting,
    'phase07.headless.safety': safety,
    'phase07.headless.hauling': hauling,
    'phase07.headless.walls': walls,
  }),
  NearStepMs, MeleeStepMs, FarStepMs, EdgeWindowMs, caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs,
  helpers: {nextStep, advance, waitCamp, ledger, cueEntries, convergence, enter, join, campAction, withdraw, activate,
    tap, hold, move, camp, person, site, money, campView, stream, sample, step, content, world, tracked, stash,
    elapsedOf, summary},
};
