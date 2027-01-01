'use strict';

// Phase 7 solo headless scenarios (07-27): fresh camp-fixture runs driven through production input in one owned
// process, with every host-time step bounded by nextStep (research Pitfall 4). Shared helpers serve the two-peer
// driver camp-headless-lan.cjs (the host and guest-1, D-27).

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const network = require('../../tools/lan-checks/network.cjs');
const {lines} = require('../../tools/lan-checks/rendered.cjs');
const native = require('./survivors-headless.cjs');
const {copy} = require('./survivors-rendered.cjs');
const {rowPoint} = require('../../tools/gameplay-checks/target-choice.cjs');

const {key, current, actor, own, nearby, external, item, wait, observe, launch, seed, evidence, inject, receipt,
  recordsAfter, framesAfter, endRun, activate, startGame} = native.helpers;

const NearStepMs = 1000;
const MeleeStepMs = 300;
const FarStepMs = 180_000;
const EdgeWindowMs = 5000;
const sessionAllowanceMs = 60_000;
const resetAllowanceMs = 10_000;
// Recalibrated by 07-27 Task 3: 1.4 x the slower of two measured solo runs (3793371a, 92515557), rounded up to
// 10 000 ms with a 60 000 ms floor. Row 37 of 261223-m4l measured `repairs` again: 66.5 s, the walls take more hits.
// Plan 09-17 measured `main-tiers` again: 44.1 s with the list of targets.
const caseAllowanceMs = {
  'camp.headless.clock': 60_000,
  'camp.headless.sales': 60_000,
  'camp.headless.roles': 60_000,
  'camp.headless.gathering': 60_000,
  'camp.headless.hunting': 60_000,
  'camp.headless.safety': 60_000,
  'camp.headless.hauling': 60_000,
  'camp.headless.walls': 60_000,
  'camp.headless.repairs': 100_000,
  'camp.headless.main-tiers': 70_000,
  'camp.headless.guards': 60_000,
  'camp.headless.clearing': 200_000,
  // Set by row 37 of 261223-m4l with the same rule, from the slowest of four runs of the whole group (0b81d732,
  // 7dc912e3, 82dda3d8, 5795c3a8): `workers` took 43.9 s, the next longest 39.3 s.
  'camp.headless.places': 60_000,
  'camp.headless.night-inside': 60_000,
  // 49.3 s in the run of 2026-12-26 on the merged game, beside the rows with a window.
  'camp.headless.bell': 70_000,
  'camp.headless.sawmill': 60_000,
  'camp.headless.workshop': 60_000,
  'camp.headless.workers': 70_000,
  'camp.headless.foraging': 60_000,
  'camp.headless.jobs': 60_000,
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
  const read = recordsAfter(peer, before);
  const rows = [];
  const pull = () => {
    for (const row of read()) {
      if (!row.survivors?.World) continue;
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
    const row = lines(path.join(peer.directory, 'frames.ndjson')).findLast(entry => entry.survivors?.World);
    if (!row || !predicate(row)) return null;
    assert.equal(row.pid, peer.pid, label);
    assert.equal(row.nonce, state.nonce, label);
    assert.equal(row.provenance, 'read-only-state-observation');
    return row;
  }, label, ms);
}

const elapsedOf = row => row.survivors.World.Elapsed;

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
  const world = row.survivors.World;
  return {frame: row.frame, Elapsed: world.Elapsed, Clock: world.Clock, People: world.People,
    Sites: world.Sites.filter(site => site.Order || site.State !== 'Unbuilt'), CampEvents: world.CampEvents,
    campWindow: row.campWindow, runAction: row.runAction};
}

// ---------------------------------------------------------------------------------------------------------------
// Readers.

const world = row => row.survivors.World;
const camp = row => {
  const {Clock, Outcome, Explored, Portals, Rallies, Sites, Plants, Wildlife, People, Guards, CampEvents, Works}
    = world(row);
  return {Clock, Outcome, Explored, Portals, Rallies, Sites, Plants, Wildlife, People, Guards, CampEvents, Works};
};
const person = (row, id) => world(row).People.find(entry => entry.Id === id);
const site = (row, id) => world(row).Sites.find(entry => entry.Id === id);
const money = row => row.survivors.Views.status?.Header?.Hud?.Money ?? null;
const campView = row => row.survivors.Views.camp ?? null;

// CampEvents by Id across frames; one Id showing two different contents fails with CAMP_EVENT_CONFLICT.
function ledger(frames) {
  const events = new Map();
  for (const row of frames) {
    const list = row.survivors?.World?.CampEvents ?? row.CampEvents ?? [];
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

const members = ['Clock', 'Outcome', 'Explored', 'Portals', 'Rallies', 'Sites', 'Plants', 'Wildlife', 'People',
  'Guards', 'Works'];

// The newest host Elapsed that every role has a frame for, with the public camp collections compared there. The
// CampEvents compare by Id. The first difference, or a member that no frame has, fails with CAMP_CONVERGENCE <member>.
function convergence(framesByRole) {
  const roles = Object.keys(framesByRole);
  assert(roles.length >= 2, 'convergence needs at least two roles');
  const byElapsed = roles.map(role => new Map(framesByRole[role].filter(row => row.survivors?.World)
    .map(row => [elapsedOf(row), row])));
  const common = [...byElapsed[0].keys()].filter(elapsed => byElapsed.every(map => map.has(elapsed)));
  if (!common.length) throw new Error('CAMP_CONVERGENCE Elapsed');
  const elapsed = Math.max(...common);
  const rows = byElapsed.map(map => map.get(elapsed));
  for (const member of members) {
    const first = JSON.stringify(world(rows[0])[member]);
    if (first === undefined || rows.some(row => JSON.stringify(world(row)[member]) !== first)) {
      throw new Error('CAMP_CONVERGENCE ' + member);
    }
  }
  const events = row => JSON.stringify([...world(row).CampEvents].sort((a, b) => a.Id - b.Id));
  if (rows.some(row => events(row) !== events(rows[0]))) throw new Error('CAMP_CONVERGENCE CampEvents');
  return {elapsed, frames: Object.fromEntries(roles.map((role, index) => [role, rows[index].frame]))};
}

function content(root) {
  const read = name => JSON.parse(fs.readFileSync(path.join(root, 'src/godot-game/game/content/config', name),
    'utf8'));
  return {time: read('time.json'), map: read('map-sites.json'), food: read('food-wildlife.json'), run: read('run.json'),
    survivors: read('survivors.json'), structures: read('structures.json'), buildings: read('buildings.json'),
    jobs: read('jobs.json'), inventory: read('inventory.json'),
    combat: read('combat.json'), towers: read('towers.json')};
}

// ---------------------------------------------------------------------------------------------------------------
// Production input (the Phase 6 bodies).

const hold = (state, peer, code, pressed) => network.key(peer, state, Date.now() + 5000, code, pressed);

async function tap(state, peer, code) {
  await hold(state, peer, code, true);
  await hold(state, peer, code, false);
}

// The stop after a released key is a request of its own, and the game shows only the newest receipt. A request given in
// the same frame would lose its receipt to the stop, so a walk ends only when the game has sent it.
const stopped = (state, peer, label) => sample(state, peer, row => row.direction === 0, label + ' stopped');

async function move(state, peer, code, predicate, label) {
  await hold(state, peer, code, true);
  let reached;
  try { reached = await sample(state, peer, predicate, label, 60_000); }
  finally { await hold(state, peer, code, false); }
  await stopped(state, peer, label);
  return reached;
}

async function enter(state, role, mode = null, before = null) {
  const peer = await launch(state, role);
  seed(peer, mode);
  await startGame(state, peer, {hosted: role === 'host', before});
  const first = await observe(state, peer, row => row.ready && row.survivors.FixtureName === mode,
    role + ' current initial authority');
  assert(!fs.existsSync(path.join(peer.directory, 'fixture.request')), 'owned fixture request was consumed');
  return {peer, first};
}

async function join(state, role) {
  const peer = await launch(state, role);
  await activate(state, peer, 'Menu/Join');
  await inject(state, peer, {action: 'address', address: '127.0.0.1:' + state.port});
  await activate(state, peer, 'Browser/JoinAddress');
  await observe(state, peer, row => row.ready && row.survivors.control, role + ' installed public and private state');
  return peer;
}

// Phase 6's action: a survivors-action request (Phase 6 item kinds or a camp kind) and its exact-sequence receipt.
async function campAction(state, peer, kind, request, expected) {
  const before = current(peer);
  const submitted = await inject(state, peer, {action: 'survivors-action', kind, request});
  assert(Number.isSafeInteger(submitted) && submitted > (before.runAction?.sequence ?? 0),
    kind + ' input ack names the submitted sequence: ' + submitted);
  const result = await receipt(state, peer, kind, before, kind + ' receipt', {submitted});
  if (expected) assert.equal(result.runAction.status, expected, kind);
  return result;
}

// Withdraws `count` money stacks from the stash through Phase 6 select and quick, lowest Id first.
async function withdraw(state, peer, count) {
  const start = await sample(state, peer, row => money(row) !== null, 'carried money before withdrawal');
  const opening = money(start);
  if (external(start)?.Header.TargetId !== stash.TargetId) await campAction(state, peer, 'select', stash, 'Ready');
  let carried = opening;
  for (let index = 0; index < count; index++) {
    // camp-works mints its extra stacks on later pages: browse on while the shown page holds no money.
    for (;;) {
      const view = external(await sample(state, peer, row => external(row)?.Header.TargetId === stash.TargetId,
        'stash view'));
      if (view.Rows.some(entry => entry.DefinitionId === 'IT-01')) break;
      assert(view.Header.Page < view.Header.PageCount, 'the stash holds no money stack to withdraw');
      const page = view.Header.Page + 1;
      await campAction(state, peer, 'browse', {Token: view.Token, Page: page}, 'Ready');
      await sample(state, peer, row => external(row)?.Header.Page === page, 'stash page ' + page);
    }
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
const eventList = row => row.survivors?.World?.CampEvents ?? row.CampEvents ?? [];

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
// A survivor inside a building has no Actors row, so only one in the open can show that it holds an item no more.
const lacks = (row, id, definition) => actor(row, id) !== undefined && !holds(row, id, definition);

// Walks the controlled survivor until `predicate` holds, then releases the key.
function walkTo(state, peer, x, predicate = row => Math.abs(xOf(row) - x) <= 500, label = 'walk to ' + x) {
  const here = xOf(current(peer));
  if (predicate(current(peer))) return sample(state, peer, () => true, label);
  return move(state, peer, x > here ? key.right : key.left, predicate, label);
}

const toMain = (state, peer) => walkTo(state, peer, 0, row => row.campWindow?.AtMainBuilding === true
  && header(row)?.AtMainBuilding === true, 'main building in reach');

// Uses one target with E and keeps the open streams alive. With several in reach it chooses the row of the wanted one.
const useTarget = (state, peer, kind, id) => native.helpers.useTarget(state, peer, kind, id, sample);
const aimTarget = (state, peer, kind, id) => native.helpers.aimTarget(state, peer, kind, id, sample);
const closeTargets = (state, peer) => native.helpers.closeTargets(state, peer, sample);

async function openCamp(state, peer) {
  await useTarget(state, peer, 'Camp', 'main');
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
  People: world(row).People, Actors: world(row).Actors.map(({Id, X, Y, Hostile, Movement, Equipment, StrikeAt, EatAt}) =>
    ({Id, X, Y, Hostile, Movement, Equipment, StrikeAt, EatAt})),
  CampEvents: world(row).CampEvents, Sites: world(row).Sites, Plants: world(row).Plants,
  Wildlife: world(row).Wildlife, Loot: world(row).Loot.map(({Id, X}) => ({Id, X})),
  Corpses: world(row).Corpses.map(({Id, SurvivorId, X, Equipment}) => ({Id, SurvivorId, X, Equipment})),
  Guards: world(row).Guards, Works: world(row).Works,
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
  // The text and the warning are pure functions of the committed clock: the warning appears in the last 30 s of
  // daylight, and no text names a remaining time.
  const remaining = row => row.Clock.PhaseEndsAt - row.Elapsed;
  const shownTexts = new Set();
  for (const row of rows.filter(entry => entry.campClock)) {
    const {Day, Night, Stage} = row.Clock;
    const warning = !Night && remaining(row) > 0 && remaining(row) <= 30_000;
    const id = Night ? 'camp.clock.night' : warning ? 'campaign.clock.night-close' : 'camp.clock.day';
    assert.deepEqual(row.campClock, {Day, Night, Stage, Warning: warning, Text: copy(id, {day: Day, stage: Stage})},
      'clock at frame ' + row.frame);
    shownTexts.add(id);
  }
  assert.deepEqual([...shownTexts].sort(), ['camp.clock.day', 'camp.clock.night', 'campaign.clock.night-close'],
    'daylight, the night warning and the night were shown');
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
  const warning = rows.filter(row => row.campClock?.Warning).map(remaining);
  return evidence(state, 'camp.headless.clock', [peer], {first, opening, warning: {frames: warning.length,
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
// The DT-07 recruitment price, read strictly: a renamed or missing key fails as CAMP_PRECONDITION (07-29 1E-IN-05).
const recruitPrice = config => {
  const price = config.jobs.recruitment?.price;
  if (!Number.isSafeInteger(price) || price < 1) throw new Error('CAMP_PRECONDITION jobs.json recruitment.price');
  return price;
};
const unassigned = row => ordinary(row).filter(entry => entry.Role === 'unassigned')
  .sort((a, b) => a.Ordinal - b.Ordinal);

// Recruits one survivor through the camp-recruit wire kind and returns its ID; it stands at the stash anchor.
async function recruitAtMain(state, peer, config) {
  const before = await sample(state, peer, row => header(row)?.Population !== undefined, 'population before recruit');
  const result = await campAction(state, peer, 'camp-recruit', {Price: recruitPrice(config)}, 'Accepted');
  const after = await sample(state, peer, row => row.frame >= result.frame
    && world(row).People.length === world(before).People.length + 1
    && money(row) === money(before) - recruitPrice(config), 'recruit appears for its price');
  const known = new Set(world(before).People.map(entry => entry.Id));
  const recruit = world(after).People.find(entry => !known.has(entry.Id));
  assert(recruit.AtMainBuilding, 'the recruit stands at the main building');
  return recruit.Id;
}

const unemployed = 'unassigned';

// The presses of a job change in the People tab. The job list has one line for each job and one for the unemployed.
// Its minus takes the job from the selected person, its plus gives the job to the selected unemployed person, so a
// change from one job to another takes both. `row` is the line whose people the list beside must show, `line` holds
// the button, and `role` is the job after the press.
function jobSteps(from, to) {
  if (from === to) throw new Error('CAMP_JOB_SAME ' + to);
  return [...(from === unemployed ? [] : [{row: from, line: from, button: 'JobMinus_' + from, role: unemployed}]),
    ...(to === unemployed ? [] : [{row: unemployed, line: to, button: 'JobPlus_' + to, role: to}])];
}

const jobLine = id => campContent + 'Jobs/JobRows/JobLine_' + id + '/';

// Changes the job of a survivor in the open People tab: the line of its job, the survivor, then minus or plus. The
// survivor may stand anywhere. A button that is off takes no focus, so each press waits until the host allows it.
async function job(state, peer, id, role) {
  let pressed;
  for (const {row: shown, line, button, role: next} of jobSteps(person(current(peer), id).Role, role)) {
    await activate(state, peer, jobLine(shown) + 'JobRow_' + shown);
    await sample(state, peer, row => !row.campWindow?.Selected, 'the job line ' + shown + ' selects nobody');
    await activate(state, peer, campContent + 'JobPeople/PeopleRows/Survivor_' + id);
    await sample(state, peer, row => row.campWindow?.Selected === id && !row.campWindow.InFlight
      && eligibility(row, 'camp-role', id + '/' + next)?.Status === 'Accepted', id + ' can become ' + next);
    await settled(state, peer, button);
    pressed = await press(state, peer, jobLine(line) + button, 'camp-role', button + ' ' + id);
    assert.equal(pressed.status, 'Accepted', button + ' ' + id);
    await sample(state, peer, row => person(row, id)?.Role === next, id + ' is ' + next);
  }
  return pressed;
}

// Changes the job of a survivor with one wire request, from whatever job it has now, and proves its exact price.
async function assignRole(state, peer, config, id, role) {
  const before = current(peer);
  const result = await campAction(state, peer, 'camp-role', {Survivor: id, From: person(before, id).Role, Role: role,
    Price: rolePrice(config, role)}, 'Accepted');
  await sample(state, peer, row => row.frame >= result.frame && person(row, id)?.Role === role
    && money(row) === money(before) - rolePrice(config, role), id + ' is ' + role + ' for its price');
  return result;
}

const atTheFire = row => unassigned(row).find(entry => entry.AtMainBuilding && entry.Activity === 'Idle');

// Gives a job in the open camp window to the lowest unemployed survivor who waits at the fire, so that it takes its
// gear from the stash at once.
async function employ(state, peer, role) {
  await campTab(state, peer, 'People');
  const ready = await waitCamp(state, peer, row => atTheFire(row), 'an unemployed survivor waits at the fire',
    {limitMs: 30_000});
  const {Id: id} = atTheFire(ready);
  await job(state, peer, id, role);
  return id;
}

// Only a survivor with the worker job builds, repairs and clears, and only with a usable hammer in its hand.
const hammerOf = config => config.jobs.roles.find(entry => entry.roleId === config.jobs.work.workerRole)
  .requiredItems[0];

// Makes workers of the lowest unemployed survivors, wherever they stand, and waits until each holds a hammer. The
// player stands at the main building and carries the wages.
async function crew(state, peer, config, count = config.jobs.work.maximumWorkers) {
  const ids = unassigned(current(peer)).slice(0, count).map(entry => entry.Id);
  assert.equal(ids.length, count, 'enough unemployed survivors for the crew');
  for (const id of ids) await assignRole(state, peer, config, id, config.jobs.work.workerRole);
  await waitCamp(state, peer, row => ids.every(id => holds(row, id, hammerOf(config))), 'every worker holds a hammer',
    {limitMs: 60_000});
  return ids;
}

// Presses the recruit button of the open People tab once the host allows it.
async function recruitPress(state, peer) {
  await sample(state, peer, row => eligibility(row, 'camp-recruit')?.Status === 'Accepted'
    && !row.campWindow?.InFlight, 'a free place and the price of a recruit');
  await settled(state, peer, 'recruit button');
  const recruit = await press(state, peer, campContent + 'RecruitButton', 'camp-recruit', 'recruit');
  assert.equal(recruit.status, 'Accepted', 'recruit');
  return recruit;
}

const barracksId = 'left.barracks.1';
const barracksPlaces = config => tierOf(config, 'main-1').places + tierOf(config, 'barracks-1').places;

// Orders the barracks from its site panel and walks back to the fire. The player stands between the reach of the main
// building and the reach of the rally, which is 9 u from the main building while the side has no wall. Beyond the
// barracks the rally would be nearer, and E would belong to it.
async function orderBarracks(state, peer, config) {
  const x = siteX(config, barracksId);
  await standAt(state, peer, x + 800, x + 1800, 'stand at ' + barracksId);
  await openSite(state, peer, barracksId);
  const order = await siteOrder(state, peer, 'camp-build');
  assert.equal(order.charged, tierOf(config, 'barracks-1').price, 'barracks price');
  await closeSite(state, peer);
  await toMain(state, peer);
  return order;
}

// Waits until the barracks stands and gives its places. The player stands at the main building and reads the header.
const barracksStands = (state, peer, config) => waitCamp(state, peer, row => site(row, barracksId)?.State
  === 'Completed' && header(row)?.PopulationCap === barracksPlaces(config), 'the barracks gives its places',
{limitMs: 180_000});

async function buildBarracks(state, peer, config) {
  await orderBarracks(state, peer, config);
  return barracksStands(state, peer, config);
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
  sold.push(await sellFood(state, peer, frames, 'IT-28', 'max', prices['IT-28']));
  sold.push(await sellFood(state, peer, frames, 'IT-08', 'max', prices['IT-08']));
  const empty = await sample(state, peer, row => header(row)?.Foods?.length === config.food.food.length
    && header(row).Foods.every(entry => entry.Stock === 0) && row.campWindow?.Quantity === 0
    && row.campWindow.Feedback === 'camp.food.empty.selected', 'all-stock-zero view');
  await campTab(state, peer, 'Stash');
  const withdrawn = await withdraw(state, peer, 1);
  const afterWithdraw = await sample(state, peer, row => money(row) === withdrawn.carried, 'withdrawal settled');
  const stack = config.run.initialStash.find(entry => entry.item === 'IT-01').stackQuantity;
  assert.equal(withdrawn.carried - withdrawn.opening, stack);
  assert.equal(header(afterWithdraw).StashMoney, header(empty).StashMoney - stack, 'stash money moved to carried');
  // A new camp is full: every place of the main building has its survivor, so a recruit is refused without a charge.
  await campTab(state, peer, 'People');
  const price = recruitPrice(config);
  const limits = row => [header(row).Population, header(row).PopulationCap];
  const opening = await sample(state, peer, row => header(row)?.Population !== undefined
    && eligibility(row, 'camp-recruit'), 'people header');
  assert.deepEqual(limits(opening), [config.run.startingSurvivors, tierOf(config, 'main-1').places]);
  assert.equal(header(opening).Population, header(opening).PopulationCap, 'a new camp is full');
  assert.equal(eligibility(opening, 'camp-recruit').Status, 'PopulationLimit', 'the recruit button is off');
  const full = await campAction(state, peer, 'camp-recruit', {Price: price}, 'PopulationLimit');
  const fullAfter = await sample(state, peer, row => row.frame > full.frame, 'after the refused recruit');
  frames();
  assert.equal(money(fullAfter), money(opening), 'refused recruit charges nothing');
  assert.deepEqual(eventsAfter(frames.rows, opening), [], 'refused recruit commits no event');
  // A job is paid once and frees no place: people with a job live in the camp too.
  const worker = unassigned(current(peer))[0].Id;
  await job(state, peer, worker, 'worker');
  const assigned = await sample(state, peer, row => person(row, worker)?.Role === 'worker'
    && money(row) === money(fullAfter) - rolePrice(config, 'worker'), 'job committed');
  frames();
  assert.deepEqual(eventsAfter(frames.rows, fullAfter).map(event => event.Kind).sort(), ['JobAssigned', 'Payment']);
  assert.deepEqual(limits(assigned), limits(opening), 'a job frees no place');
  assert.equal(eligibility(assigned, 'camp-recruit').Status, 'PopulationLimit', 'the camp is still full');
  // A barracks gives ten more places, so the next recruit is accepted.
  const helpers = await crew(state, peer, config, config.jobs.work.maximumWorkers - 1);
  await waitCamp(state, peer, row => holds(row, worker, hammerOf(config)), 'the first worker holds a hammer too',
    {limitMs: 60_000});
  await closeCamp(state, peer);
  const housed = await buildBarracks(state, peer, config);
  assert.equal(header(housed).Population, header(opening).Population, 'a building adds no survivor');
  await openCamp(state, peer);
  await campTab(state, peer, 'People');
  const beforeRecruit = current(peer);
  const recruit = await recruitPress(state, peer);
  const recruited = await sample(state, peer, row => header(row)?.Population === header(beforeRecruit).Population + 1
    && money(row) === money(beforeRecruit) - price, 'recruit committed');
  frames();
  const recruitEvents = eventsAfter(frames.rows, beforeRecruit);
  assert.deepEqual(recruitEvents.map(event => event.Kind).sort(), ['Payment', 'Recruited']);
  const newcomer = world(recruited).People.find(entry => entry.Id === recruitEvents
    .find(event => event.Kind === 'Recruited').Subject);
  assert.equal(newcomer.Ordinal, Math.max(...world(beforeRecruit).People.map(entry => entry.Ordinal)) + 1);
  assert.equal(newcomer.Role, 'unassigned');
  assert.deepEqual(limits(recruited), [header(opening).Population + 1, barracksPlaces(config)]);
  // Leaving a job costs nothing: one JobAssigned event, no payment, and the hammer goes back to the stash.
  const beforeLeave = current(peer);
  await job(state, peer, worker, 'unassigned');
  const left = await sample(state, peer, row => person(row, worker)?.Role === 'unassigned', 'the worker left its job');
  frames();
  assert.deepEqual(eventsAfter(frames.rows, beforeLeave).map(event => event.Kind), ['JobAssigned']);
  assert.equal(money(left), money(beforeLeave), 'leaving a job is free');
  const returned = await waitCamp(state, peer, row => lacks(row, worker, hammerOf(config)),
    'the hammer goes back to the stash', {limitMs: 60_000});
  frames.stop();
  return evidence(state, 'camp.headless.sales', [peer], {first, opened: opened.campWindow, sold,
    empty: {campWindow: empty.campWindow, camp: header(empty)}, withdrawn,
    full: {status: full.runAction.status, camp: header(opening), carried: money(fullAfter)},
    job: {worker, camp: header(assigned), carried: money(assigned)}, helpers,
    housed: {frame: housed.frame, camp: header(housed), site: site(housed, barracksId)},
    recruit: {status: recruit.status, camp: header(recruited), carried: [money(beforeRecruit), money(recruited)],
      events: recruitEvents, newcomer},
    left: {carried: [money(beforeLeave), money(left)], returned: returned.frame}, steps: state.steps});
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
  // The warrior takes the best stash weapon (07-15).
  const weapon = config.jobs.equipment.meleePreference.find(id => stashCount(opening, id) > 0);
  const weapons = stashCount(opening, weapon);
  const startMoney = money(current(peer));
  // The hunters are one more than the bows of the stash, so the camp needs more places than a new one has. Three
  // opening survivors build a barracks first. The warrior's job goes to an opening survivor who waits at the fire
  // (D-25), each hunter's job to a fresh recruit who stands at the stash.
  const workers = await crew(state, peer, config);
  await buildBarracks(state, peer, config);
  const accepted = [];
  const assign = async (role, id) => {
    accepted.push({id, role, frame: (await assignRole(state, peer, config, id, role)).frame});
    return id;
  };
  const fireside = await waitCamp(state, peer, row => atTheFire(row), 'an opening survivor waits at the fire',
    {limitMs: 30_000});
  const veteran = atTheFire(fireside);
  const warrior = await assign('melee-warrior', veteran.Id);
  const hunters = [];
  for (let index = 0; index <= bows; index++) {
    hunters.push(await assign('hunter', await recruitAtMain(state, peer, config)));
  }
  const waiting = hunters.at(-1);
  const armed = hunters.slice(0, bows);
  const trip = kind => kind === 'CollectingEquipment' || kind === 'RestockingArrows';
  const hunting = await waitAll(state, peer, Object.fromEntries([
    ...armed.map(id => [id, row => holds(row, id, 'IT-07') && holds(row, id, 'IT-02')]),
    ['hunting', row => armed.some(id => person(row, id)?.Activity === 'Hunting')],
    ['waiting', row => person(row, waiting)?.Activity === 'WaitingForEquipment'],
    ['guarding', row => person(row, warrior)?.Activity === 'Guarding' && holds(row, warrior, weapon)],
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
  // Automatic gear upgrades (07-15) may hand further stash weapons to other survivors: every one that left the stash
  // is held by an ordinary survivor, the warrior's among them.
  const heldWeapons = world(current(peer)).Actors.filter(entry => !entry.Hostile)
    .flatMap(entry => entry.Equipment ?? []).filter(entry => entry.DefinitionId === weapon).length;
  assert(stashCount(equipped, weapon) < weapons, 'the warrior took a stash weapon');
  assert.equal(weapons - stashCount(equipped, weapon), heldWeapons, 'every such stash weapon is held, none created');
  const allBows = world(current(peer)).Actors.flatMap(entry => entry.Equipment ?? [])
    .filter(entry => entry.DefinitionId === 'IT-07').length;
  assert.equal(allBows, bows + 1, 'no bow was created (the armed hunters and the ranged stand-in)');
  // A job changes wherever the survivor is: the hunter away from the camp is a gatherer at once and pays once, then it
  // walks home with its bow. A request that still names the old job is refused, and so is the own job.
  // The hunter is far enough out that it is still on its way home when the two refused requests are answered.
  const isAway = (row, id) => person(row, id).Activity === 'Hunting' && Math.abs(xOf(row, id)) >= 10_000;
  const away = await waitCamp(state, peer, row => armed.some(id => isAway(row, id)), 'a hunter away',
    {limitMs: 60_000});
  const awayId = armed.find(id => isAway(away, id));
  const before = money(current(peer));
  const change = await assignRole(state, peer, config, awayId, 'gatherer');
  const stale = await campAction(state, peer, 'camp-role', {Survivor: awayId, From: 'hunter', Role: 'gatherer',
    Price: rolePrice(config, 'gatherer')}, 'JobChanged');
  const same = await campAction(state, peer, 'camp-role', {Survivor: waiting, From: 'hunter', Role: 'hunter', Price: 0},
    'NotEligible');
  assert.equal(money(await sample(state, peer, row => row.frame > same.frame, 'after refusals')),
    before - rolePrice(config, 'gatherer'), 'one accepted change is paid once and refused changes charge nothing');
  const moved = await waitAll(state, peer, {
    deposited: row => person(row, awayId)?.Role === 'gatherer' && lacks(row, awayId, 'IT-07'),
    collected: row => holds(row, waiting, 'IT-07'),
  }, 'the bow of the changed hunter arms the waiting one', {limitMs: 120_000, near: MeleeStepMs});
  assert(person(moved.deposited, awayId).AtMainBuilding, 'the changed hunter puts its bow down at the stash');
  frames();
  const spanOf = (id, from, to) => [...new Set(frames.rows.filter(row => row.frame > from && row.frame < to)
    .map(row => row.People.find(entry => entry.Id === id)).filter(entry => entry && entry.Role !== 'hunter')
    .map(entry => entry.Activity))];
  const homeward = spanOf(awayId, change.frame, moved.deposited.frame);
  assert(homeward.includes('Returning'), 'the changed hunter walks home: ' + homeward.join());
  assert(!homeward.some(kind => ['Hunting', 'Gathering', 'Foraging', 'Delivering'].includes(kind)),
    'it starts no work before its old gear is in the stash: ' + homeward.join());
  assert.equal(stashCount(await stashContents(state, peer), 'IT-07'), 0, 'the bow went to the waiting hunter');
  // Leaving a job is free, and the bow then waits in the stash, because no hunter needs one.
  const beforeLeave = current(peer);
  const leaver = armed.find(id => id !== awayId && holds(beforeLeave, id, 'IT-07'));
  assert(leaver, 'another hunter still holds its bow');
  const unassign = await assignRole(state, peer, config, leaver, 'unassigned');
  const leftAt = current(peer);
  frames();
  assert.deepEqual(eventsAfter(frames.rows.filter(row => row.frame <= leftAt.frame), beforeLeave)
    .filter(event => event.Kind === 'Payment'), [], 'leaving a job commits no payment');
  const disarmed = await waitCamp(state, peer, row => lacks(row, leaver, 'IT-07'), 'the free survivor returns its bow',
    {limitMs: 120_000});
  assert(person(disarmed, leaver).AtMainBuilding, 'the bow comes back at the stash');
  const finalStash = await stashContents(state, peer);
  assert.equal(stashCount(finalStash, 'IT-07'), 1, 'one bow is free again');
  const spent = startMoney - money(current(peer));
  assert.equal(spent, workers.length * rolePrice(config, 'worker') + tierOf(config, 'barracks-1').price
    + hunters.length * (recruitPrice(config) + rolePrice(config, 'hunter')) + rolePrice(config, 'melee-warrior')
    + rolePrice(config, 'gatherer') + rolePrice(config, 'unassigned'), 'exact charges');
  frames.stop();
  return evidence(state, 'camp.headless.roles', [peer], {first, withdrawn, workers, accepted, bows, allBows,
    waiting, warrior, veteran, guarding: person(hunting.guarding, warrior), awayId, change: change.runAction,
    stale: stale.runAction, same: same.runAction, homeward,
    moved: Object.fromEntries(Object.entries(moved).map(([name, row]) => [name, row.frame])), leaver,
    unassign: unassign.runAction, disarmed: disarmed.frame,
    finalStash: {bows: stashCount(finalStash, 'IT-07'), arrows: stashCount(finalStash, 'IT-02'),
      meat: stashCount(finalStash, 'IT-10'), weapon, weapons: stashCount(finalStash, weapon)}, spent, steps: state.steps});
}

// Recruits through the open People tab and gives the recruit its job at once over the wire, while it still stands at
// the stash. Returns its ID and the frame it appeared in.
async function hire(state, peer, config, role) {
  const before = current(peer);
  const known = new Set(world(before).People.map(entry => entry.Id));
  await recruitPress(state, peer);
  const spawned = await sample(state, peer, row => world(row).People.some(entry => !known.has(entry.Id))
    && money(row) === money(before) - recruitPrice(config), 'the recruit appears for its price');
  const {Id: id} = world(spawned).People.find(entry => !known.has(entry.Id));
  await assignRole(state, peer, config, id, role);
  return {id, spawned};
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
  const gatherer = await employ(state, peer, 'gatherer');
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
  // The gatherer rests safely inside the camp while it works and heals 2 HP/s through hits from beyond 12 u, and the
  // armor it took from the stash weakens each 22-point arrow to about 12. It is shot at the bow interval, which
  // outpaces the healing, until a decision finds it below the 60 % threshold and it eats, at the plant or on the way
  // to the stash. Tier-1 Upkeep_ArrowHurtGatherer_EatsOnlyBelowThreshold proves the exact unarmored count.
  // The bite shows for 1 s, also when it feeds the gatherer above the threshold and the work goes on at once.
  const bite = row => world(row).Actors.find(entry => entry.Id === gatherer)?.EatAt;
  const eating = row => person(row, gatherer)?.Activity === 'Eating' || Number.isFinite(bite(row));
  const exposed = row => atPlant(row) && westmost(row, gatherer);
  const interval = Math.ceil(config.combat.attacks.find(entry => entry.itemRef === 'IT-07').intervalSeconds * 1000);
  const shots = [];
  let row = current(peer);
  while (!eating(row)) {
    if (exposed(row)) {
      assert(shots.length < 16, 'the gatherer eats within sixteen shots');
      shots.push(await shoot(state, peer, gatherer));
      // In two halves, so that no bite passes between two rows.
      row = await step(state, peer, Math.ceil(interval / 2), 'bow interval');
      if (!eating(row)) row = await step(state, peer, Math.ceil(interval / 2), 'bow interval');
    } else {
      row = await waitCamp(state, peer, next => exposed(next) || eating(next), 'at a plant again or eating',
        {limitMs: 60_000});
    }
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
  // A meal is a bite, not a row with Eating: an arrow that was still in the air can wound the fed gatherer again, and it
  // then waits as Eating for its cooldown.
  const eatingStarts = [...new Set(rows.map(row => row.Actors.find(entry => entry.Id === gatherer)?.EatAt)
    .filter(Number.isFinite))];
  const spanMs = world(delivered).Elapsed - firstHit;
  const mealsMax = 1 + Math.floor(spanMs / 6000);
  const reserve = config.food.consumption.npcReserveItems;
  assert(eatingStarts.length >= 1, 'the gatherer below the threshold eats before its first delivery');
  // The last shot can leave the bow while the bite of the hit before it is not in a row yet.
  const earlier = shots.filter(shot => world(shot).Elapsed < eatingStarts[0]).length;
  assert(earlier >= 3, 'the gatherer works on through the first hits: ' + earlier);
  assert(earlier >= shots.length - 1, 'the meal follows the last hit: ' + earlier + ' of ' + shots.length + ' shots');
  assert(eatingStarts[0] <= world(delivered).Elapsed, 'the first meal comes before the delivery: ' + eatingStarts[0]);
  assert(eatingStarts.length <= mealsMax, 'meals at least 6 s apart: ' + eatingStarts.length + ' in ' + spanMs);
  assert(lost >= eatingStarts.length && lost <= mealsMax + reserve,
    'harvested food is delivered, eaten or offset by the reserve top-up: ' + lost);
  for (let index = 1; index < eatingStarts.length; index++) {
    assert(eatingStarts[index] - eatingStarts[index - 1] >= 6000, 'meals at least 6 s apart');
  }
  return evidence(state, 'camp.headless.gathering', [peer], {first, withdrawn, gatherer, harvest, deliveries,
    lost, delivered: delivered.frame, regathered: {frame: regathered.frame,
      target: person(regathered, gatherer).TargetId}, shots: shots.map(shot => shot.runAction),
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
  const hunter = await employ(state, peer, 'hunter');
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
    // A hunter briefly targets its own kill's carcass (carcass.<zone>...), which names the zone's side.
    const side = target?.replace(/^carcass\./, '');
    assert(!side || side.startsWith('right.'), 'hunts the right side only: ' + target);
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
  return evidence(state, 'camp.headless.hunting', [peer], {first, withdrawn, hunter, equipped: equipped.frame,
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
  // A new camp has no free place, and the stash lies inside the danger reach of the pair, so no worker may fetch a
  // hammer there. The player takes one out and gives it to an opening survivor, who waits west of the danger. That
  // survivor then builds the barracks, which stands just outside the danger reach too.
  const hammer = await fetchTool(state, peer, hammerOf(config));
  const builder = unassigned(current(peer))[0].Id;
  const post = xOf(current(peer), builder);
  assert(Math.abs(post - pairX) > danger, 'the opening survivors wait outside the danger reach: ' + post);
  await standAt(state, peer, post - 1000, post + 1000, 'stand at ' + builder);
  await giveTool(state, peer, builder, hammer);
  await orderBarracks(state, peer, config);
  await assignRole(state, peer, config, builder, 'worker');
  const housed = await barracksStands(state, peer, config);
  await openCamp(state, peer);
  await campTab(state, peer, 'People');
  // Two recruits appear inside the danger reach. The first becomes a warrior at once, while it still stands at the
  // stash. The second becomes a hunter, flees and later hunts.
  const {id: warrior} = await hire(state, peer, config, 'melee-warrior');
  const {id: recruit, spawned} = await hire(state, peer, config, 'hunter');
  assert(Math.abs(xOf(spawned, recruit) - pairX) <= danger, 'the recruit spawns within the danger reach');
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
  // At night a survivor without a guard job sleeps in a building: it keeps its People row and leaves the Actors.
  const home = await waitCamp(state, peer, row => world(row).Clock.Night && xOf(row, recruit) === undefined
    && person(row, recruit)?.Activity === 'Sheltering', 'the hunter sleeps inside a building', {limitMs: 120_000});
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
  const defendSteps = state.steps.filter(entry => entry.before < elapsedOf(dead)
    && defending.some(row => Math.abs(row.Elapsed - entry.before) <= 50));
  assert(defendSteps.length > 0 && defendSteps.every(entry => entry.size <= MeleeStepMs), 'melee steps at most 300 ms');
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
  assert(['main', barracksId].includes(person(home, recruit).TargetId), 'the hunter names its building');
  assert(evening.every(row => at(row, warrior)?.Activity === 'Guarding'), 'the warrior keeps guarding');
  return evidence(state, 'camp.headless.safety', [peer], {first, withdrawn, builder, housed: housed.frame, warrior,
    recruit, pairX,
    spawned: {frame: spawned.frame, x: xOf(spawned, recruit)}, fled: fled.frame, interrupted,
    defending: {frames: defending.length, from: defending[0].Elapsed, to: defending.at(-1).Elapsed,
      weapons: [...new Set(weapons.map(list => list.join('+')))]}, defendSteps: defendSteps.length,
    dead: dead.frame, guarding: guarding.frame, night: night.frame,
    home: {frame: home.frame, building: person(home, recruit).TargetId},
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
  return nestedIds(state, peer, scope, base.survivors.Views[scope].Rows);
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

// The rows plus every item up to three container levels below them, read through workspace windows of `scope`. The
// game opens at most `MaximumWindows` at once, so many containers are read in parts, each with the way that leads to it.
const MaximumWindows = 16;
async function nestedIds(state, peer, scope, top) {
  const rows = [...top];
  const paths = new Map(top.map(entry => [entry.Id, []]));
  const opened = new Set();
  const own = scope === 'own';
  for (let depth = 0; depth < 3; depth++) {
    const waiting = rows.filter(entry => entry.StorageWidth > 0 && !opened.has(entry.Id)).map(entry => entry.Id);
    if (!waiting.length) break;
    while (waiting.length) {
      const batch = new Set();
      while (waiting.length && new Set([...batch, ...paths.get(waiting[0]), waiting[0]]).size <= MaximumWindows) {
        const id = waiting.shift();
        for (const step of [...paths.get(id), id]) batch.add(step);
        opened.add(id);
      }
      const ids = [...batch];
      await inject(state, peer, {action: 'survivors-workspace', own: own ? ids : [], external: own ? [] : ids});
      const windows = await sample(state, peer, row => ids.every(id => Object.entries(row.survivors.Views)
        .some(([name, view]) => name.startsWith(scope + '.') && view.Header.ContainerId === id)), 'nested ' + scope);
      for (const [name, view] of Object.entries(windows.survivors.Views)) {
        if (!name.startsWith(scope + '.')) continue;
        for (const entry of view.Rows) {
          if (paths.has(entry.Id)) continue;
          rows.push(entry);
          paths.set(entry.Id, [...paths.get(view.Header.ContainerId) ?? [], view.Header.ContainerId]);
        }
      }
    }
  }
  await inject(state, peer, {action: 'survivors-workspace', own: [], external: []});
  return rows.map(({Id, DefinitionId, Quantity, Condition}) => ({Id, DefinitionId, Quantity, Condition}));
}

async function hauling(state) {
  const {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  const withdrawn = await withdraw(state, peer, 1);
  const owner = first.survivors.control;
  const original = await inventoryIds(state, peer, null);
  const wall = config.map.walls.find(entry => entry.id === 'left.wall.1');
  const station = (wall.x - 2) * SubunitsPerUnit;
  await walkTo(state, peer, station, row => Math.abs(xOf(row) - station) <= 500, 'walk to left.wall.1');
  await useTarget(state, peer, 'Site', wall.id);
  const panel = await sample(state, peer, row => row.campWindow?.Site === wall.id, 'site panel of ' + wall.id);
  let alive = panel;
  const shots = [];
  while (!(alive.spectator?.Visible || alive.survivors.deathEpoch > 0)) {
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
  const successor = await sample(state, peer, row => row.survivors.epoch > 0 && row.survivors.control
    && row.survivors.control !== owner, 'explicit respawn');
  const heir = successor.survivors.control;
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
  return evidence(state, 'camp.headless.hauling', [peer], {first, withdrawn, original, panel: panel.campWindow,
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
  ...config.map.portals, ...config.buildings.sites].find(entry => entry.id === id).x * SubunitsPerUnit;
const tierOf = (config, id) => [...config.structures.tiers, ...config.buildings.tiers]
  .find(entry => entry.structureId === id);
const bowDamage = config => config.combat.attacks.find(entry => entry.itemRef === 'IT-07').damage;
const orderControl = kind => siteBody + 'SiteBody/SiteColumn/Order_' + kind;
// Godot replaces the characters a node name cannot hold (the dots of site IDs) with underscores.
const nodeName = id => id.replace(/[.:@/"%]/g, '_');
const living = row => world(row).Actors.filter(entry => !entry.Hostile && !world(row).Corpses
  .some(corpse => corpse.SurvivorId === entry.Id));
// Every living non-hostile survivor (the player included) stands on the far side of `x` from the stand-ins. The arrow
// boxes of a survivor and of a structure are equally wide (0.25 u each side of the contact), so an arrow meets the
// structure at `x` first even while a builder works at it.
const allWest = x => row => living(row).every(entry => entry.X < x);
const allEast = x => row => living(row).every(entry => entry.X > x);
const eventsOf = (rows, kind, subject) => [...ledger(rows).values()].filter(entry => entry.Kind === kind
  && (subject === undefined || entry.Subject === subject));

// Walks the controlled survivor into [lo, hi] (subunits), correcting any overshoot after the key is released.
async function standAt(state, peer, lo, hi, label) {
  const inside = row => xOf(row) >= lo && xOf(row) <= hi;
  for (let attempt = 0; attempt < 4; attempt++) {
    // A paused process can step over the whole place. Then the walk ends behind it, and the next attempt comes back.
    const right = xOf(current(peer)) < lo;
    const reached = row => right ? xOf(row) >= lo : xOf(row) <= hi;
    if (!inside(current(peer))) await move(state, peer, right ? key.right : key.left, reached, label);
    const still = await sample(state, peer, row => actor(row)?.Movement === 'idle', label + ' settled');
    if (inside(still)) return still;
  }
  throw new Error('CAMP_WAIT ' + label + ' x ' + xOf(current(peer)));
}

// Opens the site panel of `id` with E. When another panel is open already, its own list of sites leads to `id`.
async function openSite(state, peer, id) {
  await sample(state, peer, row => row.campWindow?.Reach?.includes(id), id + ' in reach');
  if (!current(peer).campWindow?.Site) {
    await useTarget(state, peer, 'Site', id);
    await sample(state, peer, row => row.campWindow?.Site, 'E opens a site panel');
    assert.equal(current(peer).campWindow.Site, id, 'E opens the site that was chosen');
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

// An arrow of the stand-in is still on its way to the structure. Arrows at the stand-in fly the other way.
const arrowFlies = (row, target) => {
  const way = site(row, target).X - xOf(row, 'fixture.camp.ranged');
  return world(row).Arrows.some(entry => entry.VelocityX * way > 0);
};

// Fires up to `count` arrows at a structure (or until `stop` holds), each only once `clear` holds on a committed
// frame (no ordinary survivor between the stand-in and the target), stepping through flight and the bow interval. A
// far arrow flies longer than that, and the next shot waits for it: the structure may be gone with this hit.
async function volley(state, peer, target, count, clear, label, stop = () => false) {
  const shots = [];
  for (let index = 0; index < count && !stop(current(peer)); index++) {
    const ready = await waitCamp(state, peer, clear, label + ': nobody between the stand-in and ' + target,
      {limitMs: 30_000});
    shots.push({frame: ready.frame, Elapsed: elapsedOf(ready), health: site(ready, target)?.Health,
      status: (await strike(state, peer, target)).runAction.status});
    await step(state, peer, NearStepMs, 'arrow flight');
    const later = await step(state, peer, MeleeStepMs, 'bow interval');
    if (arrowFlies(later, target)) {
      await waitCamp(state, peer, row => !arrowFlies(row, target), label + ': the arrow lands',
        {near: MeleeStepMs, limitMs: 10_000});
    }
  }
  return shots;
}

// Places a carried or a selected item into an empty slot of the controlled survivor or of a selected survivor.
const place = (state, peer, token, entry, target, slot) => campAction(state, peer, 'place', {
  Item: {Id: entry.Id, Stamp: entry.Stamp}, Token: token, Container: null, Amount: null,
  Destination: {Kind: 'equipment', TargetId: target, Slot: slot, GridId: null, X: null, Y: null, Rotated: null},
}, 'Applied');

// Equips one stash backpack (IT-23) in the controlled survivor's backpack slot through Phase 6 place.
async function equipBackpack(state, peer) {
  if (own(current(peer))?.Rows.some(entry => entry.DefinitionId === 'IT-23')) return;
  await campAction(state, peer, 'select', stash, 'Ready');
  const open = await sample(state, peer, row => external(row)?.Header.TargetId === stash.TargetId
    && external(row).Rows.some(entry => entry.DefinitionId === 'IT-23'), 'stash backpack');
  const bag = external(open).Rows.find(entry => entry.DefinitionId === 'IT-23');
  await place(state, peer, external(open).Token, bag, open.survivors.control, 'backpack');
  await sample(state, peer, row => own(row)?.Rows.some(entry => entry.Id === bag.Id), 'backpack equipped');
}

// Takes one item of a definition from the stash into the empty left hand of the player and returns its ID.
async function fetchTool(state, peer, definition) {
  await campAction(state, peer, 'select', stash, 'Ready');
  let open = await sample(state, peer, row => external(row)?.Header.TargetId === stash.TargetId
    && external(row).Header.Page === 1, 'stash page 1');
  while (!external(open).Rows.some(entry => entry.DefinitionId === definition)) {
    const {Token, Header} = external(open);
    assert(Header.Page < Header.PageCount, 'the stash holds no ' + definition);
    await campAction(state, peer, 'browse', {Token, Page: Header.Page + 1}, 'Ready');
    open = await sample(state, peer, row => external(row)?.Header.Page === Header.Page + 1,
      'stash page ' + (Header.Page + 1));
  }
  const tool = external(open).Rows.find(entry => entry.DefinitionId === definition);
  await place(state, peer, external(open).Token, tool, open.survivors.control, 'left-hand');
  await sample(state, peer, row => holds(row, row.survivors.control, definition), definition + ' in the hand');
  return tool.Id;
}

// Gives a held item to an ordinary survivor in reach: from the hand of the player into its empty left hand.
async function giveTool(state, peer, id, tool) {
  await campAction(state, peer, 'select', {TargetKind: 'Npc', TargetId: id}, 'Ready');
  const open = await sample(state, peer, row => external(row)?.Header.TargetId === id
    && own(row)?.Rows.some(entry => entry.Id === tool), 'the belongings of ' + id);
  const held = own(open).Rows.find(entry => entry.Id === tool);
  await place(state, peer, external(open).Token, held, id, 'left-hand');
  await sample(state, peer, row => holds(row, id, held.DefinitionId), id + ' holds ' + held.DefinitionId);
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

// The repairs worker's gathered cargo reaches the stash before any work. From `fromFrame` (the receipt of its
// gatherer role) on, it gathers, and its last Gathering is followed by a Delivering (or a Depositing) before its
// first Repairing or Building (Depositing itself is not published, 07-14). The trail starts at the role: before it,
// an unassigned survivor may build the opening wall with no cargo (07-31 Run 8: the chosen worker built right.wall.1).
function depositsBeforeWork(rows, worker, fromFrame) {
  assert(Number.isSafeInteger(fromFrame), 'the worker has a gatherer role receipt');
  const whole = trail(rows.filter(row => row.frame >= fromFrame), worker);
  const firstWork = whole.findIndex(pair => /^(Repairing|Building):/.test(pair));
  const lastGather = whole.slice(0, firstWork).findLastIndex(pair => pair.startsWith('Gathering:'));
  const deposit = whole.slice(lastGather + 1, firstWork).findIndex(pair => /^(Delivering|Depositing):/.test(pair));
  return {whole, holds: firstWork > 0 && lastGather >= 0 && deposit >= 0};
}

// Building, repairing and clearing is the work of survivors with the worker job and a hammer. The hammer shows only
// while the survivor is in the open.
function onlyWorkersWork(rows) {
  for (const row of rows) {
    for (const {Id, Role, Activity} of row.People) {
      if (['Building', 'Repairing', 'Clearing'].includes(Activity)) assert.equal(Role, 'worker', Id + ' ' + Activity);
    }
  }
}

// How long the open list takes no click where something has moved, and how long after a change of the targets it takes
// no key on a focus that moved since then, by itself or with an arrow.
const SlideMs = 500;
const hasTarget = (row, id) => row.campaign.Targets.Rows.some(entry => entry.Id === id);

async function clickWorld(state, peer, point) {
  for (const pressed of [true, false]) await inject(state, peer, {action: 'click-world', ...point, pressed});
}

// The hand that is too late, in the real game: the list is open with the focus on the tower, and the survivor walks out
// of its reach. The row of the tower goes, the rows above it slide down, and the focus passes to another target. At
// once the mouse presses the place where the tower stood, and Enter follows. The game must take neither, keep the list
// open and count both. The clock of the game judges this: when a slow PC worked the presses off later than half a
// second after the move, they prove nothing, and the walk starts anew.
async function lateHand(state, peer, towerId) {
  for (let attempt = 1; attempt <= 3; attempt++) {
    await standAt(state, peer, -22_900, -22_300, 'stand between the wall and the tower for the late hand');
    const enter = await aimTarget(state, peer, 'Site', towerId);
    const aimed = current(peer);
    let place;
    await hold(state, peer, key.left, true);
    try {
      await sample(state, peer, row => {
        if (!hasTarget(row, towerId)) return true;
        place = rowPoint(row.campaign.Targets, 'Site', towerId);
        return false;
      }, 'the row of ' + towerId + ' goes');
      await clickWorld(state, peer, place);
      await tap(state, peer, enter);
    } finally {
      await hold(state, peer, key.left, false);
    }
    const end = await sample(state, peer, row => row.direction === 0, 'the late hand is over');
    const gone = native.helpers.framesAfter(peer, aimed)().find(row => !hasTarget(row, towerId));
    const wait = end.nowMilliseconds - gone.nowMilliseconds;
    const {Open: open, Refused: clicks, RefusedKeys: keys} = end.campaign.Targets;
    if (open && !end.campWindow?.Site && clicks === 1 && keys === 1) {
      return {attempt, place, wait, gone: gone.campaign.Targets, end: end.campaign.Targets};
    }
    assert(wait >= SlideMs, 'LATE_HAND_TAKEN ' + JSON.stringify({wait, place, gone: gone.campaign.Targets,
      end: end.campaign.Targets, site: end.campWindow?.Site ?? null}));
    await closeTargets(state, peer);
    await closeSite(state, peer);
  }
  throw new Error('CAMP_WAIT the PC was too slow for the late hand three times');
}

// When the rows have stood for the half second, a click opens the site of its row. Somebody can still come or go just
// before the click. The game says then that it refused it, and the click is made again.
async function clickSite(state, peer, id) {
  for (let left = 2; ; left--) {
    const stood = await sample(state, peer, ({campaign: {Targets}}) => Targets.Still && Targets.Steady,
      'the rows stand again');
    await clickWorld(state, peer, rowPoint(stood.campaign.Targets, 'Site', id));
    const seen = await sample(state, peer, row => row.campWindow?.Site || left > 0
      && row.campaign.Targets.Refused > stood.campaign.Targets.Refused, 'the click opens a site');
    if (!seen.campWindow?.Site) continue;
    assert.equal(seen.campWindow.Site, id, 'the click opens the site of its row');
    return closeSite(state, peer);
  }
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
  const workers = await crew(state, peer, config);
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
  // Two warriors: unemployed survivors take the job at the fire. The post of the right refuge is nearer than the post at
  // the wall, so the first one goes right; the second one goes to the side with fewer warriors and guards the wall.
  await closeSite(state, peer);
  await toMain(state, peer);
  await openCamp(state, peer);
  const flank = await employ(state, peer, 'melee-warrior');
  const warrior = await employ(state, peer, 'melee-warrior');
  await closeCamp(state, peer);
  const guarding = await waitCamp(state, peer, row => person(row, warrior)?.Activity === 'Guarding'
    && person(row, warrior).TargetId === wallId, 'the warrior guards ' + wallId, {limitMs: 120_000});
  // The post of a refuge is 3 u inside its edge, and a warrior stops within 3 u of its post.
  const flanked = await waitCamp(state, peer, row => person(row, flank)?.Activity === 'Guarding'
    && person(row, flank).TargetId === null && Math.abs(xOf(row, flank) - (refuge - 3000)) <= 3000
    && actor(row, flank).Movement === 'idle', 'the first warrior guards the right refuge', {limitMs: 60_000});
  // The player waits east of the wall contact and within its reach for the shots and the rebuild.
  await standAt(state, peer, wall + 1500, wall + 2500, 'stand east of ' + wallId);
  const shots = await volley(state, peer, wallId, 20, allEast(wall), 'wall shots',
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
  const late = await lateHand(state, peer, towerId);
  await clickSite(state, peer, wallId);
  await standAt(state, peer, -23_300, -22_700, 'stand between the wall and the tower again');
  // E asks which of the two. The rows go from left to right, and each one opens its own site.
  const asked = {};
  for (const id of [wallId, towerId]) {
    asked[id] = await useTarget(state, peer, 'Site', id);
    assert.deepEqual(asked[id].filter(row => row.Kind === 'Site').map(row => row.Id), [wallId, towerId],
      'the list has both sites in their order');
    const opened = await sample(state, peer, row => row.campWindow?.Site, 'the row of ' + id + ' opens a site');
    assert.equal(opened.campWindow.Site, id, 'the row opens its own site');
    if (id === wallId) await closeSite(state, peer);
  }
  const other = wallId;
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
  onlyWorkersWork(rows);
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
  const evidenceRecord = {first, withdrawn, workers, reach, build: {status: build.status, feedback: build.feedback,
    charged: build.charged}, frame: site(framed, wallId), completed: site(completed, wallId),
  border: world(bordered).CampLeft, warrior, guarding: person(guarding, warrior),
  flank: {...person(flanked, flank), X: xOf(flanked, flank)}, shots,
  destroyed: site(destroyed, wallId), fallen: {CampLeft: world(fallen).CampLeft, guard: person(fallen, warrior)},
  rebuild: {status: rebuild.status, charged: rebuild.charged, payments}, reframed: site(reframed, wallId),
  rebuilt: site(rebuilt, wallId), selector: {reach: both.campWindow.Reach, late, asked, listed: listed.campWindow,
    chosen: chosen.campWindow}, health: series};
  // Escape: the list closes, then the panel, then the in-run menu opens and closes; only its Leave ends the run.
  await tap(state, peer, key.escape);
  const unlisted = await sample(state, peer, row => row.campWindow?.Site === other && !row.campWindow.SiteList,
    'Escape closes the site list');
  await tap(state, peer, key.escape);
  const unpanelled = await sample(state, peer, row => row.ready && !row.campWindow?.Site, 'Escape closes the panel');
  await tap(state, peer, key.escape);
  const menu = await sample(state, peer, row => row.ready && row.runMenu.Page === 'Main', 'Escape opens the in-run menu');
  await tap(state, peer, key.escape);
  const resumed = await sample(state, peer, row => row.ready && !row.runMenu.Open, 'Escape closes the in-run menu');
  await endRun(state, peer);
  return evidence(state, 'camp.headless.walls', [peer], {...evidenceRecord, escape: {list: unlisted.frame,
    panel: unpanelled.frame, menu: menu.frame, resumed: resumed.frame}, steps: state.steps});
}

const mainId = 'main';

async function repairs(state) {
  const {peer, first} = await enter(state, 'solo', 'camp-works');
  const config = content(state.root);
  const [wallId, towerId, clearId] = ['right.wall.1', 'right.tower.1', 'right.clearing.1'];
  const [wall, clear] = [siteX(config, wallId), siteX(config, clearId)];
  const extent = config.map.clearings.find(entry => entry.id === clearId).extent * SubunitsPerUnit;
  const damage = bowDamage(config);
  const rate = config.structures.repair.healthPerWorkerSecond;
  const [mainTier, wallTier, towerTier] = ['main-1', 'wall-1', 'tower-1'].map(id => tierOf(config, id));
  const clearPrice = config.structures.clearingPrices[0].price;
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  await equipBackpack(state, peer);
  const withdrawn = await withdraw(state, peer, 3);
  const openingIds = ordinary(first).map(entry => entry.Id);
  // Ten arrows at the main building before any job, with every survivor west of its contact.
  const mainShots = await volley(state, peer, mainId, 10, allWest(-250), 'main shots');
  const mainDamaged = await waitCamp(state, peer, row => site(row, mainId)?.Health === mainTier.maximumHealth
    - 10 * damage, 'main damaged by ten arrows', {limitMs: 10_000});
  const workers = await crew(state, peer, config);
  // right.wall.1 from X in (+25, +28]: in its reach and out of the tower's.
  await standAt(state, peer, wall + 500, wall + 2500, 'stand east of ' + wallId);
  await openSite(state, peer, wallId);
  const build = await siteOrder(state, peer, 'camp-build');
  await closeSite(state, peer);
  await toMain(state, peer);
  const built = await waitCamp(state, peer, row => site(row, wallId)?.State === 'Completed', wallId + ' completed',
    {limitMs: 120_000});
  const wallShots = await volley(state, peer, wallId, 10, allWest(22_000), 'wall shots');
  const wallDamaged = await waitCamp(state, peer, row => site(row, wallId)?.Health === wallTier.maximumHealth
    - 10 * damage, 'wall damaged by ten arrows', {limitMs: 10_000});
  // Every opening survivor becomes a gatherer, the workers too, so nobody is left who may work on an order.
  const roles = [], roleFrames = new Map();
  for (const id of openingIds) {
    const receipt = await assignRole(state, peer, config, id, 'gatherer');
    roles.push(receipt.runAction);
    roleFrames.set(id, receipt.frame);
  }
  await openCamp(state, peer);
  const mainRepair = await mainOrder(state, peer, 'camp-repair');
  await closeCamp(state, peer);
  await standAt(state, peer, 22_600, 23_400, 'stand between ' + wallId + ' and ' + towerId);
  await openSite(state, peer, wallId);
  const wallRepair = await siteOrder(state, peer, 'camp-repair');
  await chooseSite(state, peer, towerId);
  const towerBuild = await siteOrder(state, peer, 'camp-build');
  await closeSite(state, peer);
  await standAt(state, peer, clear - extent + 1000, clear - extent + 2000, 'stand at ' + clearId);
  await openSite(state, peer, clearId);
  const clearOrder = await siteOrder(state, peer, 'camp-clear');
  await closeSite(state, peer);
  const waiting = await waitCamp(state, peer, row => [mainId, wallId, towerId].every(id => site(row, id)?.Waiting
    === 'Worker') && site(row, clearId)?.Waiting === 'Danger', 'orders wait for a worker, the clearing for danger',
  {limitMs: 10_000});
  // A gatherer on its way home with a full pack becomes the only worker, before it reaches the stash.
  await toMain(state, peer);
  const gathered = new Set();
  const note = row => {
    for (const {Id, Activity} of row.People ?? world(row).People) {
      if (Activity === 'Gathering' && row.frame >= roleFrames.get(Id)) gathered.add(Id);
    }
  };
  frames().forEach(note);
  const carrying = (row, id) => person(row, id)?.Activity === 'Delivering' && gathered.has(id)
    && Math.abs(xOf(row, id)) >= 7000;
  const loaded = await waitCamp(state, peer, row => {
    note(row);
    return openingIds.some(id => carrying(row, id));
  }, 'a gatherer brings its harvest home', {limitMs: 300_000});
  const worker = openingIds.find(id => carrying(loaded, id));
  const change = await assignRole(state, peer, config, worker, 'worker');
  await standAt(state, peer, 22_600, 23_400, 'stand at ' + wallId);
  const repairing = await waitCamp(state, peer, row => person(row, worker)?.Activity === 'Repairing'
    && person(row, worker).TargetId === wallId && site(row, wallId)?.Workers > 0, 'the worker repairs ' + wallId,
  {limitMs: 180_000});
  const midShot = await volley(state, peer, wallId, 1, allWest(wall), 'mid-repair shot');
  const beforeSecond = money(current(peer));
  const second = await campAction(state, peer, 'camp-repair', {Site: wallId, Price: wallTier.repairFee},
    'OrderInProgress');
  const afterSecond = await sample(state, peer, row => row.frame > second.frame, 'after the second repair');
  const closed = await waitCamp(state, peer, row => site(row, wallId)?.Order === null
    && site(row, wallId).Health === wallTier.maximumHealth, wallId + ' repaired', {limitMs: 120_000});
  const lateShot = await volley(state, peer, wallId, 1, allWest(wall), 'late shot');
  const late = await waitCamp(state, peer, row => site(row, wallId)?.Health === wallTier.maximumHealth - damage
    && eligibility(row, 'camp-repair', wallId), 'late damage needs a new fee', {limitMs: 10_000});
  const towered = await waitCamp(state, peer, row => site(row, towerId)?.State === 'Completed',
    towerId + ' completed', {limitMs: 180_000});
  frames();
  frames.stop();
  const rows = frames.rows;
  // Charges: one payment per accepted purchase, each at its price.
  assert.deepEqual([build.charged, mainRepair.charged, wallRepair.charged, towerBuild.charged, clearOrder.charged],
    [wallTier.price, mainTier.repairFee, wallTier.repairFee, towerTier.price, clearPrice]);
  assert.equal(money(afterSecond), beforeSecond, 'OrderInProgress charges nothing');
  const accepted = workers.length + 1 + roles.length + 4 + 1;
  assert.equal(eventsOf(rows, 'Payment').length, accepted, 'one payment per accepted purchase');
  const spent = withdrawn.carried - money(towered);
  assert.equal(spent, (workers.length + 1) * rolePrice(config, 'worker') + roles.length * rolePrice(config,
    'gatherer') + wallTier.price + mainTier.repairFee + wallTier.repairFee + towerTier.price + clearPrice,
  'exact total charges');
  // The single worker deposits and takes a hammer first, then serves main, the wall and the tower, and never the
  // clearing.
  onlyWorkersWork(rows);
  const after = rows.filter(row => row.frame >= change.frame);
  const armed = after.find(row => holds(row, worker, hammerOf(config)));
  assert(armed?.People.find(entry => entry.Id === worker).AtMainBuilding, 'the worker takes its hammer at the stash');
  const path = trail(after, worker);
  const work = path.filter(pair => /^(Repairing|Building|Clearing):/.test(pair)).map(pair => pair.split(':')[1]);
  const served = work.filter((id, index) => id !== work[index - 1]);
  assert.deepEqual(served, [mainId, wallId, towerId], 'priority order: ' + path.join(' > '));
  // Its gathered cargo reaches the stash before any work (depositsBeforeWork), judged from its gatherer role on.
  const deposited = depositsBeforeWork(rows, worker, roleFrames.get(worker));
  assert(deposited.holds, 'the worker deposits before it works: ' + deposited.whole.join(' > '));
  assert(!rows.some(row => row.People.some(entry => entry.TargetId === clearId)), 'nobody targets the clearing');
  // Repair rate: about 10 health per worker-second on the main building (one step of slack).
  const mainRows = rows.filter(row => row.Sites.find(entry => entry.Id === mainId)?.Order === 'Repair');
  const start = mainRows.find(row => row.Sites.find(entry => entry.Id === mainId).Workers > 0);
  const end = rows.find(row => row.frame > start.frame && row.Sites.find(entry => entry.Id === mainId).Order === null);
  const gain = end.Sites.find(entry => entry.Id === mainId).Health - start.Sites.find(entry => entry.Id === mainId)
    .Health;
  const seconds = (end.Elapsed - start.Elapsed) / 1000;
  assert(Math.abs(gain - rate * seconds) <= rate * 2, 'repair rate: ' + gain + ' in ' + seconds + ' s');
  // The mid-order arrow dips the wall; the repair closes at full health with no new payment.
  const during = rows.filter(row => row.frame >= repairing.frame && row.frame <= closed.frame);
  const wallHealth = during.map(row => row.Sites.find(entry => entry.Id === wallId).Health);
  assert(wallHealth.some((value, index) => index > 0 && value < wallHealth[index - 1]), 'the mid-order dip');
  assert.deepEqual(eventsAfter(rows.filter(row => row.frame <= closed.frame), repairing, 'Payment'), [],
    'no payment for damage during the order');
  assert(!rows.some(row => row.frame > closed.frame && row.People.some(entry => entry.Activity === 'Repairing'
    && entry.TargetId === wallId)), 'no repair after closure without a new purchase');
  return evidence(state, 'camp.headless.repairs', [peer], {first, withdrawn, mainShots,
    mainDamaged: site(mainDamaged, mainId), build: build.charged, built: site(built, wallId), wallShots,
    wallDamaged: site(wallDamaged, wallId), roles, charges: {main: mainRepair.charged, wall: wallRepair.charged,
      tower: towerBuild.charged, clearing: clearOrder.charged}, waiting: [mainId, wallId, towerId, clearId]
      .map(id => site(waiting, id)), workers, worker, change: change.runAction, path, served, rate: {gain, seconds},
    midShot, second: second.runAction, closed: site(closed, wallId), lateShot, late: {site: site(late, wallId),
      row: eligibility(late, 'camp-repair', wallId)}, towered: site(towered, towerId), spent, steps: state.steps});
}

async function mainTiers(state) {
  const {peer, first} = await enter(state, 'solo', 'camp-works');
  const config = content(state.root);
  const wallId = 'right.wall.1';
  const wall = siteX(config, wallId);
  const [main1, main2, main3, wall1, wall2] = ['main-1', 'main-2', 'main-3', 'wall-1', 'wall-2']
    .map(id => tierOf(config, id));
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  await equipBackpack(state, peer);
  const withdrawn = [await withdraw(state, peer, 3)];
  const workers = await crew(state, peer, config);
  await standAt(state, peer, wall + 500, wall + 2500, 'stand east of ' + wallId);
  await openSite(state, peer, wallId);
  const build = await siteOrder(state, peer, 'camp-build');
  const built = await waitCamp(state, peer, row => site(row, wallId)?.State === 'Completed', wallId + ' completed',
    {limitMs: 120_000});
  const early = await campAction(state, peer, 'camp-upgrade', {Site: wallId, Price: wall2.price}, 'TierRequired');
  const afterEarly = await sample(state, peer, row => row.frame > early.frame, 'after the early upgrade');
  assert.equal(money(afterEarly), money(built), 'TierRequired charges nothing');
  await closeSite(state, peer);
  await toMain(state, peer);
  const before = await sample(state, peer, row => header(row)?.Population !== undefined, 'people before');
  const peopleBefore = world(before).People.map(entry => entry.Id);
  await openCamp(state, peer);
  const up2 = await mainOrder(state, peer, 'camp-upgrade');
  const tier2 = await waitCamp(state, peer, row => site(row, mainId)?.Tier === 2
    && header(row)?.PopulationCap === main2.places, 'main tier 2', {limitMs: 180_000});
  await closeCamp(state, peer);
  await standAt(state, peer, wall + 500, wall + 2500, 'back at ' + wallId);
  const wallUp = await campAction(state, peer, 'camp-upgrade', {Site: wallId, Price: wall2.price}, 'Accepted');
  const wallTier2 = await waitCamp(state, peer, row => site(row, wallId)?.Tier === 2
    && site(row, wallId).Order === null, wallId + ' tier 2', {limitMs: 120_000});
  await toMain(state, peer);
  withdrawn.push(await withdraw(state, peer, 5));
  await openCamp(state, peer);
  const up3 = await mainOrder(state, peer, 'camp-upgrade');
  const tier3 = await waitCamp(state, peer, row => site(row, mainId)?.Tier === 3
    && header(row)?.PopulationCap === main3.places, 'main tier 3', {limitMs: 240_000});
  const highest = await sample(state, peer, row => eligibility(row, 'camp-upgrade', mainId)?.Status === 'HighestTier',
    'highest tier row');
  frames();
  frames.stop();
  const rows = frames.rows;
  assert.deepEqual([build.charged, up2.charged, up3.charged], [wall1.price, main2.price, main3.price]);
  // Each pending upgrade keeps the old tier, health and places until its completion.
  const spans = [[up2.result.frame, tier2.frame, main1, 1], [up3.result.frame, tier3.frame, main2, 2]];
  for (const [from, to, old, tier] of spans) {
    const pending = rows.filter(row => row.frame >= from && row.frame < to);
    assert(pending.length > 0);
    for (const row of pending) {
      const main = row.Sites.find(entry => entry.Id === mainId);
      if (main.Tier !== tier) continue;
      assert.deepEqual([main.Health, row.camp?.PopulationCap ?? old.places],
        [old.maximumHealth, old.places], 'old tier values while upgrading to ' + (tier + 1));
    }
    assert(pending.every(row => row.Sites.find(entry => entry.Id === mainId).Tier === tier),
      'the old tier holds until completion');
  }
  assert.deepEqual([site(tier2, mainId).Health, site(tier3, mainId).Health], [main2.maximumHealth,
    main3.maximumHealth]);
  assert.deepEqual([site(wallTier2, wallId).State, site(wallTier2, wallId).Health], ['Completed', wall2.maximumHealth]);
  const mainGuards = world(tier3).Guards.filter(entry => entry.StructureId === mainId);
  assert.equal(mainGuards.length, 2, 'tier 3 adds two main guard rows');
  assert(rows.filter(row => row.frame < tier3.frame).every(row => !row.Guards.some(entry => entry.StructureId
    === mainId)), 'no main guard before tier 3');
  assert.deepEqual(world(tier3).People.map(entry => entry.Id), peopleBefore, 'the upgrades add no survivor');
  assert.equal(header(tier3).Population, header(before).Population, 'the upgrades add no population');
  assert.equal(eligibility(highest, 'camp-upgrade', mainId).Price, null, 'the highest tier has no price');
  return evidence(state, 'camp.headless.main-tiers', [peer], {first, withdrawn, workers, build: build.charged,
    early: early.runAction, up2: {status: up2.status, charged: up2.charged}, tier2: {site: site(tier2, mainId),
      camp: header(tier2)}, wallUp: wallUp.runAction, wallTier2: site(wallTier2, wallId), up3: {status: up3.status,
      charged: up3.charged}, tier3: {site: site(tier3, mainId), camp: header(tier3)}, mainGuards,
    highest: eligibility(highest, 'camp-upgrade', mainId), population: [header(before).Population,
      header(tier3).Population], steps: state.steps});
}

const guardOf = (row, structure) => (row.Guards ?? world(row).Guards).find(entry => entry.StructureId === structure);

async function guards(state) {
  const {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  const towerId = 'left.tower.1';
  const tower = siteX(config, towerId);
  const tier = tierOf(config, 'tower-1');
  const frameHealth = config.structures.construction.unfinishedHealthFraction * tier.maximumHealth;
  const damage = bowDamage(config);
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  const withdrawn = await withdraw(state, peer, 1);
  const stashBefore = await stashContents(state, peer);
  const before = await sample(state, peer, row => header(row)?.Population !== undefined, 'population before');
  const peopleBefore = world(before).People.map(entry => entry.Id);
  // X in (-22, -18]: the tower is in reach and the wall site is not.
  await standAt(state, peer, tower + 500, tower + 1500, 'stand east of ' + towerId);
  await openSite(state, peer, towerId);
  const firstOrder = await siteOrder(state, peer, 'camp-build');
  assert.equal(firstOrder.charged, tier.price, 'construction price');
  const framed = await waitCamp(state, peer, row => site(row, towerId)?.State === 'Frame', 'tower frame',
    {limitMs: 10_000});
  assert.deepEqual([site(framed, towerId).Health, site(framed, towerId).Maximum], [frameHealth, tier.maximumHealth]);
  // Nobody has the worker job yet, so the paid frame stands without work. It dies to stand-in arrows while every
  // survivor stays east of its contact.
  const frameShots = await volley(state, peer, towerId, 8, allEast(tower), 'frame shots',
    row => site(row, towerId)?.State === 'Unbuilt');
  const ended = await waitCamp(state, peer, row => site(row, towerId)?.State === 'Unbuilt'
    && eligibility(row, 'camp-build', towerId)?.Status === 'Accepted', 'frame destroyed and buildable again',
  {limitMs: 10_000});
  assert.equal(frameShots.length, Math.ceil(frameHealth / damage), 'the frame takes exactly enough arrows');
  assert.equal(money(ended), withdrawn.carried - tier.price, 'no refund for the destroyed frame');
  const lost = frames().filter(row => row.frame >= framed.frame && row.frame < ended.frame)
    .map(row => row.Sites.find(entry => entry.Id === towerId)).filter(entry => entry.State === 'Frame');
  assert(lost.length > 0 && lost.every(entry => entry.Workers === 0 && entry.WorkDone === 0),
    'without a worker nobody builds the paid frame');
  // Three workers with hammers build the second frame.
  await closeSite(state, peer);
  await toMain(state, peer);
  const workers = await crew(state, peer, config);
  await standAt(state, peer, tower + 500, tower + 1500, 'back east of ' + towerId);
  await openSite(state, peer, towerId);
  const reorder = await siteOrder(state, peer, 'camp-build');
  assert.equal(reorder.charged, tier.price, 'the second construction is charged again');
  const completed = await waitCamp(state, peer, row => site(row, towerId)?.State === 'Completed', 'tower completed',
    {limitMs: 120_000});
  const targeted = await waitCamp(state, peer, row => guardOf(row, towerId)?.TargetId, 'the tower guard targets',
    {limitMs: 10_000});
  assert.equal(guardOf(targeted, towerId).TargetId, standIns[0], 'the equal-distance tie goes to the stable ID');
  const attack = await volley(state, peer, towerId, 1, allEast(tower), 'tower shot');
  const retarget = await waitCamp(state, peer, row => guardOf(row, towerId)?.TargetId === standIns[1],
    'the guard turns on the attacker', {limitMs: 10_000});
  const dead = await waitCamp(state, peer, row => standIns.every(id => world(row).Corpses
    .some(entry => entry.SurvivorId === id)), 'both stand-ins dead', {limitMs: 120_000});
  const idle = await waitCamp(state, peer, row => guardOf(row, towerId) && guardOf(row, towerId).TargetId === null,
    'the guard has no target', {limitMs: 10_000});
  // The stash is read before any hauler can bring the stand-ins' kit home (judged below), so its bows and arrows show
  // only what the guard took: nothing.
  await closeSite(state, peer);
  await toMain(state, peer);
  const stashAfter = await stashContents(state, peer);
  frames();
  frames.stop();
  const rows = frames.rows;
  const read = current(peer).frame;
  assert(!rows.some(row => row.frame <= read && row.People.some(entry => entry.Activity === 'Hauling'
    && entry.TargetId === stash.TargetId)), 'no hauled item reached the stash before it was read');
  // Each stand-in corpse, as first published, holds exactly its own equipped kit (stand-ins carry no storage).
  const corpses = Object.fromEntries(standIns.map(id => [id, rows.map(row => corpseOf(row, id)).find(Boolean)]));
  const wildlife = new Set(rows.flatMap(row => row.Wildlife.map(entry => entry.Id)));
  const targets = [];
  for (const row of rows) {
    const guard = guardOf(row, towerId);
    if (!guard) continue;
    assert(!wildlife.has(guard.TargetId), 'the guard never targets wildlife');
    assert(guard.TargetId === null || standIns.includes(guard.TargetId), 'guard target ' + guard.TargetId);
    if (targets.at(-1) !== guard.TargetId) targets.push(guard.TargetId);
  }
  assert.equal(rows.filter(row => row.frame < completed.frame).filter(row => guardOf(row, towerId)).length, 0,
    'no guard before completion');
  assert.equal(eventsOf(rows, 'OrderEnded', towerId).length, 1, 'one OrderEnded for the destroyed frame');
  assert.equal(eventsOf(rows, 'OrderCompleted', towerId).length, 1, 'one OrderCompleted');
  assert.deepEqual(corpses[standIns[0]].Equipment.map(entry => entry.DefinitionId), ['IT-04'], 'melee corpse kit');
  assert.deepEqual(corpses[standIns[1]].Equipment.map(entry => entry.DefinitionId).sort(), ['IT-02', 'IT-07'],
    'ranged corpse kit');
  const end = await sample(state, peer, row => header(row)?.Population !== undefined, 'population after');
  assert.equal(header(end).Population, header(before).Population, 'the guard adds no population');
  assert.deepEqual(world(end).People.map(entry => entry.Id), peopleBefore, 'the guard adds no survivor');
  for (const definition of ['IT-07', 'IT-02']) {
    assert.equal(stashCount(stashAfter, definition), stashCount(stashBefore, definition), 'stash ' + definition);
  }
  return evidence(state, 'camp.headless.guards', [peer], {first, withdrawn, workers, frame: site(framed, towerId),
    frameShots, ended: {site: site(ended, towerId), carried: money(ended), row: eligibility(ended, 'camp-build',
      towerId)}, reorder: {status: reorder.status, charged: reorder.charged}, completed: site(completed, towerId),
    targets, targeted: guardOf(targeted, towerId), attack, retarget: guardOf(retarget, towerId), dead: dead.frame,
    idle: guardOf(idle, towerId), corpses, population: [header(before).Population, header(end).Population],
    stash: {before: ['IT-07', 'IT-02'].map(id => stashCount(stashBefore, id)),
      after: ['IT-07', 'IT-02'].map(id => stashCount(stashAfter, id))}, steps: state.steps});
}

const completedEvent = (row, id) => world(row).CampEvents.some(entry => entry.Kind === 'OrderCompleted'
  && entry.Subject === id);
const definitions = rows => [...new Set(rows.map(entry => entry.DefinitionId))].sort();

async function clearing(state) {
  const {peer, first} = await enter(state, 'solo', 'camp-portal');
  const config = content(state.root);
  const [one, two] = ['left.clearing.1', 'left.clearing.2'];
  const [x1, x2] = [siteX(config, one), siteX(config, two)];
  const extent = config.map.clearings.find(entry => entry.id === one).extent * SubunitsPerUnit;
  const [price1, price2] = config.structures.clearingPrices.map(entry => entry.price);
  const pair = ['left.wall.2', 'left.tower.2'];
  const pairX = (siteX(config, pair[0]) + siteX(config, pair[1])) / 2;
  const wall3 = 'left.wall.3';
  const portal1 = siteX(config, 'left.portal.1');
  const portal2 = siteX(config, 'left.portal.2');
  const blockerWest = portal2 + config.map.portals.find(entry => entry.id === 'left.portal.2').blocker.rect[0]
    * SubunitsPerUnit;
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  const withdrawn = await withdraw(state, peer, 1);
  const stashBefore = await stashContents(state, peer);
  const workers = await crew(state, peer, config);
  // The second wall and tower stay behind their trees until left.clearing.1 is cleared.
  await standAt(state, peer, pairX - 500, pairX + 500, 'stand at the second site pair');
  const blocked = await sample(state, peer, row => pair.every(id => eligibility(row, 'camp-build', id)),
    'second pair rows');
  assert.deepEqual(pair.map(id => eligibility(blocked, 'camp-build', id).Status), ['TreesBlock', 'TreesBlock']);
  await standAt(state, peer, x1 + extent - 3000, x1 + extent - 2000, 'stand at ' + one);
  await openSite(state, peer, one);
  const order1 = await siteOrder(state, peer, 'camp-clear');
  assert.equal(order1.charged, price1, 'first clearing price');
  // The workers set out from where they wait at the fire (D-25).
  const waitingX = ordinary(order1.result).filter(entry => workers.includes(entry.Id) && entry.AtMainBuilding)
    .map(entry => xOf(order1.result, entry.Id));
  const fire = waitingX.length ? waitingX.reduce((total, x) => total + x, 0) / waitingX.length : 0;
  const working1 = await waitCamp(state, peer, row => site(row, one)?.Workers > 0, one + ' workers at work',
    {limitMs: 60_000});
  const dispatch1 = elapsedOf(working1) - elapsedOf(order1.result);
  const cleared1 = await waitCamp(state, peer, row => completedEvent(row, one), one + ' cleared', {limitMs: 120_000});
  await closeSite(state, peer);
  await standAt(state, peer, pairX - 500, pairX + 500, 'back at the second site pair');
  const unlocked = await sample(state, peer, row => pair.every(id => eligibility(row, 'camp-build', id)?.Status
    === 'Accepted'), 'second pair unlocked');
  await toMain(state, peer);
  const stashCleared = await stashContents(state, peer);
  assert.deepEqual(definitions(stashCleared).filter(id => !definitions(stashBefore).includes(id)), [],
    'clearing adds no item definition');
  assert.equal(stashCount(stashCleared, 'IT-27'), stashCount(stashBefore, 'IT-27'), 'clearing gives no wood');
  // Past the destroyed first portal to left.clearing.2, timed so its workers start shortly before nightfall.
  await standAt(state, peer, x2 + extent - 3000, x2 + extent - 2000, 'stand at ' + two);
  const passed = await sample(state, peer, row => xOf(row) < portal1, 'past the destroyed portal');
  const distance = x => Math.abs(x + extent - fire);
  const dispatch2 = Math.ceil(dispatch1 * distance(x2) / distance(x1));
  const nightfall = world(current(peer)).Clock.PhaseEndsAt;
  const buyAt = nightfall - 6000 - dispatch2;
  await advance(state, peer, buyAt, [nightfall - 30_000, nightfall], {reason: 'to the timed purchase'});
  await openSite(state, peer, two);
  const order2 = await siteOrder(state, peer, 'camp-clear');
  assert.equal(order2.charged, price2, 'second clearing price');
  const working2 = await waitCamp(state, peer, row => site(row, two)?.Workers > 0, two + ' workers at work',
    {limitMs: 120_000});
  const night = await waitCamp(state, peer, row => world(row).Clock.Night, 'nightfall', {limitMs: 60_000});
  const waiting = await waitCamp(state, peer, row => site(row, two)?.Waiting === 'Night', two + ' waits on night',
    {limitMs: 10_000});
  const dawn = await waitCamp(state, peer, row => !world(row).Clock.Night, 'dawn', {limitMs: 330_000});
  const cleared2 = await waitCamp(state, peer, row => completedEvent(row, two), two + ' cleared', {limitMs: 180_000});
  await closeSite(state, peer);
  const wallX = siteX(config, wall3);
  await standAt(state, peer, wallX - 1500, wallX - 500, 'stand at ' + wall3);
  const outer = await sample(state, peer, row => eligibility(row, 'camp-build', wall3), wall3 + ' row');
  assert.equal(eligibility(outer, 'camp-build', wall3).Status, 'Accepted', 'the outer wall is buildable');
  await openSite(state, peer, wall3);
  const order3 = await siteOrder(state, peer, 'camp-build');
  await closeSite(state, peer);
  // Walk and jump into the active second portal.
  await hold(state, peer, key.left, true);
  let blockedAt;
  try {
    // Blocked: the held key no longer moves the survivor for ten committed frames near the portal.
    let last = null;
    let still = 0;
    blockedAt = await sample(state, peer, row => {
      if (row.frame === last?.frame) return false;
      still = last && xOf(row) === xOf(last) ? still + 1 : 0;
      last = row;
      return still >= 10 && xOf(row) < portal2 + 10_000;
    }, 'held against the active portal', 60_000);
    await settled(state, peer, 'against the blocker');
    await tap(state, peer, key.jump);
    const landed = current(peer).frame + 60;
    await sample(state, peer, row => row.frame >= landed, 'jump over');
  } finally {
    await hold(state, peer, key.left, false);
  }
  frames();
  frames.stop();
  const rows = frames.rows;
  const minX = Math.min(...rows.map(row => row.Actors.find(entry => entry.Id === first.survivors.control)?.X)
    .filter(x => x !== undefined));
  assert(minX > blockerWest, 'the player never passes the active portal: ' + minX);
  assert(rows.some(row => row.frame > blockedAt.frame && row.Actors.find(entry => entry.Id === first.survivors.control)
    ?.Movement === 'jump'), 'the player jumped at the blocker');
  // Judgments: the first clearing, its plant and the portal.
  assert(rows.some(row => row.People.some(entry => entry.Activity === 'Clearing' && entry.TargetId === one)),
    'Clearing workers on ' + one);
  assert(rows.at(-1).Plants.some(entry => entry.Id === 'left.berry.2'), 'the clearing keeps its plant');
  const portals = world(current(peer)).Portals;
  assert.equal(typeof portals.find(entry => entry.Id === 'left.portal.1').DestroyedAt, 'number');
  assert.equal(portals.find(entry => entry.Id === 'left.portal.2').DestroyedAt, null);
  // The second clearing: started 2-10 s before nightfall, stopped by it with retained work, resumed after dawn.
  const lead = nightfall - elapsedOf(working2);
  assert(lead >= 2000 && lead <= 10_000, 'workers start 2-10 s before nightfall: ' + lead);
  const atNight = site(waiting, two);
  assert(atNight.WorkDone > 0 && atNight.WorkDone < atNight.WorkTotal, 'retained partial work at night');
  const clearers = [...new Set(rows.filter(row => row.frame >= working2.frame && row.frame < night.frame)
    .flatMap(row => row.People.filter(entry => entry.Activity === 'Clearing' && entry.TargetId === two)
      .map(entry => entry.Id)))];
  assert(clearers.length > 0);
  onlyWorkersWork(rows);
  for (const id of clearers) {
    assert(rows.some(row => row.frame >= night.frame && row.frame <= dawn.frame && ['Retreating', 'Returning']
      .includes(row.People.find(entry => entry.Id === id)?.Activity) && row.People.find(entry => entry.Id === id)
      .Reason === 'Nightfall'), id + ' retreats with Reason Nightfall');
  }
  assert(rows.some(row => row.frame >= dawn.frame && row.People.some(entry => entry.Activity === 'Clearing'
    && entry.TargetId === two)), 'work resumes after dawn');
  const after2 = rows.filter(row => row.frame >= order2.before.frame);
  assert.equal(eventsOf(after2, 'OrderAccepted', two).length, 1, 'one acceptance');
  assert.equal(eventsOf(after2, 'OrderCompleted', two).length, 1, 'one completion');
  assert.equal(eventsOf(rows.filter(row => row.frame >= order2.before.frame && row.frame <= cleared2.frame),
    'Payment').length, 1, 'one payment, no repurchase after dawn');
  assert.equal(money(cleared2), money(order2.before) - price2, 'no charge after the purchase');
  const nearSteps = state.steps.filter(entry => entry.before >= elapsedOf(order2.before) && entry.before
    <= elapsedOf(cleared2));
  assert(nearSteps.every(entry => entry.size <= NearStepMs), 'steps of at most 1 s while the order is open');
  return evidence(state, 'camp.headless.clearing', [peer], {first, withdrawn,
    blocked: pair.map(id => eligibility(blocked, 'camp-build', id)), order1: {status: order1.status,
      charged: order1.charged, feedback: order1.feedback}, dispatch1, cleared1: cleared1.frame,
    unlocked: pair.map(id => eligibility(unlocked, 'camp-build', id)), stash: {before: definitions(stashBefore),
      cleared: definitions(stashCleared)}, passed: xOf(passed), timing: {fire, nightfall, dispatch2, buyAt,
      ordered: elapsedOf(order2.result), working: elapsedOf(working2), lead}, order2: {status: order2.status,
      charged: order2.charged}, night: atNight, workers, clearers, dawn: elapsedOf(dawn), cleared2: site(cleared2, two),
    outer: eligibility(outer, 'camp-build', wall3), order3: {status: order3.status, charged: order3.charged},
    portal: {blockerWest, minX}, steps: state.steps});
}

// ---------------------------------------------------------------------------------------------------------------
// The buildings, the bell and the job list (specification 17.9; row 34 of 261223-m4l). Each case records its frames
// and hands them to a judge. The judges take compact rows and touch no game, so the self-tests feed them samples.

const sawmillId = 'right.sawmill.1';
const workshopId = 'right.workshop.1';
const club = 'IT-04', bow = 'IT-07', arrows = 'IT-02', axe = 'IT-26';
const workOf = (row, id) => (row.Works ?? world(row).Works).find(entry => entry.Id === id);
const actorIn = (row, id) => row.Actors.find(entry => entry.Id === id);
const personIn = (row, id) => row.People.find(entry => entry.Id === id);
const handsOf = (row, id) => (actorIn(row, id)?.Equipment ?? []).map(entry => entry.DefinitionId);
const free = row => ordinary(row).map(entry => entry.Id);
const waitHost = (state, peer, ms, label) => {
  const target = elapsedOf(current(peer)) + ms;
  return waitCamp(state, peer, row => elapsedOf(row) >= target, label, {limitMs: ms + 10_000});
};
const eveningOf = (row, config) => world(row).Clock.PhaseEndsAt - config.time.eveningLeadSeconds * 1000;
const recipeOf = (config, product) => config.buildings.workshop.recipes.find(entry => entry.product === product);
// The shelf counts finished recipes, so ten arrows are one.
const shelfOf = (config, row) => row.Products.reduce((total, entry) => total
  + Math.ceil(entry.Quantity / recipeOf(config, entry.DefinitionId).quantity), 0);

// Everybody inside a building is counted by that building and by no other one, and has no body in the world. Only the
// main building takes more people than it has places, because the rest of the camp sleeps there (specification 17.9).
function judgeInside(rows) {
  let most = 0;
  for (const row of rows) {
    for (const work of row.Works.filter(entry => entry.Inside !== null && entry.Inside !== undefined)) {
      const inside = row.People.filter(entry => entry.TargetId === work.Id && !actorIn(row, entry.Id)
        && ['Sheltering', 'Sawing'].includes(entry.Activity));
      assert.equal(work.Inside, inside.length, 'CAMP_INSIDE ' + work.Id + ' at ' + row.Elapsed);
      const room = work.Places ?? work.WorkerLimit;
      assert(work.Id === 'main' || work.Inside <= room,
        'CAMP_INSIDE ' + work.Id + ' holds ' + work.Inside + ' of ' + room);
      most = Math.max(most, work.Inside);
    }
  }
  return most;
}

// The camp holds as many people as its standing buildings have places. The private header and the public rows can be
// one frame apart, so only a difference that stays for three frames counts.
function judgePlaces(rows, config) {
  const places = tierOf(config, 'barracks-1').places;
  const caps = [];
  let apart = 0;
  let previous = null;
  for (const row of rows) {
    const standing = row.Sites.find(entry => entry.Id === barracksId).State === 'Completed';
    const [main, barracks] = ['main', barracksId].map(id => workOf(row, id).Places);
    assert.equal(barracks, standing ? places : 0, 'CAMP_PLACES of the barracks at ' + row.Elapsed);
    const {Population: population, PopulationCap: cap} = row.camp ?? {};
    if (population === undefined || cap === undefined || cap === null) continue;
    apart = cap === main + barracks ? 0 : apart + 1;
    assert(apart < 3, 'CAMP_PLACES the limit ' + cap + ' is not ' + main + ' + ' + barracks);
    if (caps.at(-1) !== cap) caps.push(cap);
    assert(!previous || population <= previous.population || population <= Math.max(cap, previous.cap),
      'CAMP_PLACES ' + population + ' people on ' + cap + ' places');
    previous = {population, cap};
  }
  return caps;
}

async function refusedRecruit(state, peer, config) {
  const before = current(peer);
  const result = await campAction(state, peer, 'camp-recruit', {Price: recruitPrice(config)}, 'PopulationLimit');
  const after = await sample(state, peer, row => row.frame > result.frame, 'after the refused recruit');
  assert.equal(money(after), money(before), 'a refused recruit charges nothing');
  assert.equal(world(after).People.length, world(before).People.length, 'a refused recruit adds nobody');
  return result.runAction.status;
}

async function places(state) {
  const {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  await withdraw(state, peer, 1);
  const start = config.run.startingSurvivors;
  const limits = row => [header(row).Population, header(row).PopulationCap];
  const opening = await sample(state, peer, row => header(row)?.Population !== undefined, 'opening places');
  assert.deepEqual(limits(opening), [start, tierOf(config, 'main-1').places], 'every place of a new camp is taken');
  const refusals = [await refusedRecruit(state, peer, config)];
  await crew(state, peer, config);
  await orderBarracks(state, peer, config);
  assert.notEqual(site(current(peer), barracksId).State, 'Completed', 'the barracks is still in work');
  refusals.push(await refusedRecruit(state, peer, config));
  const housed = await barracksStands(state, peer, config);
  assert.equal(header(housed).Population, start, 'a building brings nobody');
  const recruits = [];
  while (recruits.length < tierOf(config, 'barracks-1').places) {
    recruits.push(await recruitAtMain(state, peer, config));
  }
  const full = await sample(state, peer, row => header(row)?.Population === barracksPlaces(config),
    'every place taken');
  refusals.push(await refusedRecruit(state, peer, config));
  // People with a job live in the camp too, so a job frees no place.
  await assignRole(state, peer, config, recruits[0], 'worker');
  refusals.push(await refusedRecruit(state, peer, config));
  // Arrows of the stand-in break the barracks. Its places go, and its people stay.
  const x = siteX(config, barracksId);
  const people = world(current(peer)).People.map(entry => entry.Id);
  const needed = Math.ceil(tierOf(config, 'barracks-1').maximumHealth / bowDamage(config));
  const shots = await volley(state, peer, barracksId, needed + 2, allEast(x + 200), 'barracks shots',
    row => site(row, barracksId)?.State === 'Destroyed');
  const broken = await waitCamp(state, peer, row => site(row, barracksId)?.State === 'Destroyed'
    && header(row)?.PopulationCap === tierOf(config, 'main-1').places, 'the places of the barracks are gone',
  {limitMs: 10_000});
  assert.deepEqual(world(broken).People.map(entry => entry.Id), people, 'nobody leaves with the barracks');
  refusals.push(await refusedRecruit(state, peer, config));
  frames();
  frames.stop();
  const caps = judgePlaces(frames.rows, config);
  const main = tierOf(config, 'main-1').places;
  assert.deepEqual(caps, [main, barracksPlaces(config), main], 'the limit follows the standing buildings');
  return evidence(state, 'camp.headless.places', [peer], {first, opening: limits(opening), housed: limits(housed),
    recruits, full: limits(full), broken: limits(broken), shots, caps, refusals, steps: state.steps});
}

// Deep in the night every civilian sleeps in a building and nobody of them works, and every guard stands outside.
function judgeNight(rows, {civilians, guards}) {
  assert(rows.length > 0, 'CAMP_NIGHT no rows');
  for (const row of rows) {
    assert(row.Clock.Night, 'CAMP_NIGHT a row by day');
    const asleep = ['main', barracksId].reduce((total, id) => total + workOf(row, id).Inside, 0);
    assert.equal(asleep, civilians.length, 'CAMP_NIGHT the buildings hold every civilian');
    for (const id of civilians) {
      assert.equal(personIn(row, id).Activity, 'Sheltering', 'CAMP_NIGHT ' + id);
      assert(!actorIn(row, id), 'CAMP_NIGHT ' + id + ' stands outside');
    }
    for (const id of guards) {
      assert(actorIn(row, id) && personIn(row, id).Activity !== 'Sheltering', 'CAMP_NIGHT guard ' + id + ' sleeps');
    }
  }
  return Object.fromEntries(['main', barracksId].map(id => [id, workOf(rows.at(-1), id).Inside]));
}

async function nightInside(state) {
  const {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  await withdraw(state, peer, 1);
  const workers = await crew(state, peer, config);
  await buildBarracks(state, peer, config);
  // More sleepers than one building has places.
  const recruits = [];
  while (recruits.length < 9) recruits.push(await recruitAtMain(state, peer, config));
  const [guard, gatherer] = recruits;
  await assignRole(state, peer, config, guard, 'melee-warrior');
  const dusk = world(current(peer)).Clock.PhaseEndsAt;
  // A long step carries on everybody who walks, so the workers must be at the fire before the first one.
  await sample(state, peer, row => workers.every(id => person(row, id)?.Activity === 'Idle'), 'the workers are home');
  await advance(state, peer, dusk - 60_000, [dusk]);
  // The gatherer works outside the building until the night begins.
  await assignRole(state, peer, config, gatherer, 'gatherer');
  await waitCamp(state, peer, row => person(row, gatherer)?.Activity === 'Gathering', 'the gatherer works',
    {limitMs: 30_000});
  const civilians = free(current(peer)).filter(id => id !== guard);
  assert(civilians.length > tierOf(config, 'main-1').places, 'one building is too small for everybody');
  const asleep = await waitCamp(state, peer, row => world(row).Clock.Night && civilians.every(id =>
    xOf(row, id) === undefined), 'every civilian is inside', {limitMs: 180_000});
  const dawn = world(asleep).Clock.PhaseEndsAt;
  await advance(state, peer, dawn - EdgeWindowMs, [dusk, dawn], {reason: 'through the night'});
  const last = current(peer);
  const awake = await waitCamp(state, peer, row => !world(row).Clock.Night && civilians.every(id =>
    xOf(row, id) !== undefined), 'everybody comes out at dawn', {limitMs: 20_000});
  const again = await waitCamp(state, peer, row => person(row, gatherer)?.Activity === 'Gathering',
    'the gatherer works again', {limitMs: 60_000});
  frames();
  frames.stop();
  const rows = frames.rows;
  judgeInside(rows);
  const inside = judgeNight(rows.filter(row => row.frame >= asleep.frame && row.frame <= last.frame),
    {civilians, guards: [guard]});
  assert(inside[barracksId] > 0 && inside.main > 0, 'both buildings are used: ' + JSON.stringify(inside));
  const doors = [0, siteX(config, barracksId)];
  const out = rows.find(row => row.frame === awake.frame);
  for (const id of civilians) {
    assert(doors.some(x => Math.abs(actorIn(out, id).X - x) <= 7000), id + ' comes out at a building');
  }
  for (const id of ['main', barracksId]) assert.equal(workOf(out, id).Inside, 0, id + ' is empty by day');
  return evidence(state, 'camp.headless.night-inside', [peer], {first, guard, gatherer, civilians, inside,
    asleep: elapsedOf(asleep), dawn, awake: elapsedOf(awake), again: elapsedOf(again), steps: state.steps});
}

// Takes items of one definition out of the stash into the pack of the player. The player stands at the stash.
async function takeItems(state, peer, definition, count) {
  for (let index = 0; index < count; index++) {
    await campAction(state, peer, 'select', stash, 'Ready');
    let open = await sample(state, peer, row => external(row)?.Header.TargetId === stash.TargetId
      && external(row).Header.Page === 1, 'stash page 1');
    while (!external(open).Rows.some(entry => entry.DefinitionId === definition)) {
      const {Token, Header} = external(open);
      assert(Header.Page < Header.PageCount, 'the stash holds no ' + definition);
      await campAction(state, peer, 'browse', {Token, Page: Header.Page + 1}, 'Ready');
      open = await sample(state, peer, row => external(row)?.Header.Page === Header.Page + 1,
        'stash page ' + (Header.Page + 1));
    }
    const entry = external(open).Rows.find(item => item.DefinitionId === definition);
    await campAction(state, peer, 'quick', {Item: {Id: entry.Id, Stamp: entry.Stamp}, Token: external(open).Token,
      Deposit: false}, 'Applied');
    await sample(state, peer, row => external(row)?.Header.TargetId === stash.TargetId
      && !external(row).Rows.some(item => item.Id === entry.Id), definition + ' left the stash');
  }
}

// Orders a building from its site panel, on its far side from the main building, and walks back to the fire.
async function orderBuilding(state, peer, config, id, tier, [near, far]) {
  const x = siteX(config, id);
  await standAt(state, peer, x + near, x + far, 'stand at ' + id);
  await openSite(state, peer, id);
  const order = await siteOrder(state, peer, 'camp-build');
  assert.equal(order.charged, tierOf(config, tier).price, id + ' price');
  await closeSite(state, peer);
  await toMain(state, peer);
  return order;
}

const siteStands = (state, peer, id) => waitCamp(state, peer, row => site(row, id)?.State === 'Completed',
  id + ' stands', {limitMs: 180_000});

const bellReady = row => eligibility(row, 'camp-bell', 'main')?.Status === 'Accepted';

// Presses the bell of the open Main building tab.
async function ringBell(state, peer) {
  await sample(state, peer, row => bellReady(row) && !row.campWindow?.InFlight, 'the bell can ring');
  await settled(state, peer, 'bell');
  const rung = await press(state, peer, campContent + 'MainBell', 'camp-bell', 'bell');
  assert.equal(rung.status, 'Accepted', 'bell');
  return sample(state, peer, row => workOf(row, 'main')?.Alarm === true, 'the alarm is on');
}

const alarmSpan = rows => {
  const [rung, ended] = ['AlarmRung', 'AlarmEnded'].map(kind => eventsOf(rows, kind, 'main'));
  assert.deepEqual([rung.length, ended.length], [1, 1], 'CAMP_ALARM one ringing and one end');
  return {rung: rung[0].At, ended: ended[0].At};
};

// The alarm waits for the last hostile near the camp and then for the calm time.
function judgeCalm(rows, config) {
  const {rung, ended} = alarmSpan(rows);
  const alive = rows.filter(row => row.Elapsed >= rung && row.Actors.some(entry => entry.Hostile
    && !row.Corpses.some(corpse => corpse.SurvivorId === entry.Id)));
  assert(alive.length > 0, 'CAMP_ALARM no hostile lived during the alarm');
  const last = alive.at(-1).Elapsed;
  const calm = ended - last;
  const wanted = config.buildings.alarm.calmSeconds * 1000;
  assert(calm >= wanted && calm <= wanted + 4 * NearStepMs, 'CAMP_ALARM ends ' + calm + ' ms after the last hostile');
  return {rung, last, ended, calm};
}

// A calm alarm: it lasts the calm time; every civilian leaves its work and its building; a civilian takes a club when
// that is stronger than what it holds, else a bow; one with an axe takes nothing; a guard keeps its own weapons.
function judgeAlarm(rows, {civilians, guards, axes, borrowed, order}, config) {
  const {rung, ended} = alarmSpan(rows);
  const calm = config.buildings.alarm.calmSeconds * 1000;
  assert(ended - rung >= calm && ended - rung <= calm + 2 * NearStepMs, 'CAMP_ALARM lasts ' + (ended - rung) + ' ms');
  const alarm = rows.filter(row => workOf(row, 'main').Alarm === true && row.Elapsed >= rung + 1500);
  assert(alarm.length > 1, 'CAMP_ALARM no rows');
  const kept = new Map(guards.map(id => [id, handsOf(rows[0], id).sort().join()]));
  const done = row => row.Sites.find(entry => entry.Id === order)?.WorkDone;
  for (const row of alarm) {
    for (const id of civilians) {
      assert(actorIn(row, id), 'CAMP_ALARM ' + id + ' stays inside');
      assert(['Mustering', 'Eating', 'Defending'].includes(personIn(row, id).Activity),
        'CAMP_ALARM ' + id + ' goes on with ' + personIn(row, id).Activity);
    }
    for (const id of guards) {
      assert.notEqual(personIn(row, id).Activity, 'Mustering', 'CAMP_ALARM guard ' + id);
      assert.equal(handsOf(row, id).sort().join(), kept.get(id), 'CAMP_ALARM guard ' + id + ' changes its weapons');
    }
    assert.equal(done(row), done(alarm[0]), 'CAMP_ALARM the order goes on');
  }
  const held = definition => civilians.filter(id => handsOf(alarm.at(-1), id).includes(definition));
  const armed = {[club]: held(club), [bow]: held(bow)};
  assert.deepEqual([armed[club].length, armed[bow].length], [borrowed[club], borrowed[bow]],
    'CAMP_ALARM borrowed ' + JSON.stringify(armed));
  for (const id of armed[bow]) {
    assert(handsOf(alarm.at(-1), id).includes(arrows), 'CAMP_ALARM ' + id + ' has no arrows');
  }
  for (const id of axes) {
    assert(handsOf(alarm.at(-1), id).includes(axe), 'CAMP_ALARM ' + id + ' lost its axe');
    assert(![...armed[club], ...armed[bow]].includes(id), 'CAMP_ALARM ' + id + ' borrows beside an axe');
  }
  return {rung, ended, armed};
}

async function bell(state) {
  const {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  const towerId = 'left.tower.1';
  const frames = stream(state, peer, {frame: first.frame - 1}, row => ({...compact(row), sounds: row.sounds}));
  await toMain(state, peer);
  await withdraw(state, peer, 1);
  const workers = await crew(state, peer, config);
  await orderBuilding(state, peer, config, sawmillId, 'sawmill-1', [-1800, -800]);
  await siteStands(state, peer, sawmillId);
  const [lumberjack, guard] = unassigned(current(peer)).map(entry => entry.Id);
  await assignRole(state, peer, config, lumberjack, 'lumberjack');
  await assignRole(state, peer, config, guard, 'melee-warrior');
  // The tower kills the two stand-ins a while after it stands, so the first alarm begins with hostiles near the camp.
  await orderBuilding(state, peer, config, towerId, 'tower-1', [500, 1500]);
  await openCamp(state, peer);
  await campTab(state, peer, 'Main');
  await siteStands(state, peer, towerId);
  const before = current(peer);
  const firstRing = await ringBell(state, peer);
  assert(standIns.some(id => !corpseOf(firstRing, id)), 'CAMP_PRECONDITION a hostile lives when the bell rings');
  const second = await campAction(state, peer, 'camp-bell', {}, 'AlarmActive');
  assert.equal(eligibility(current(peer), 'camp-bell', 'main')?.Status, 'AlarmActive', 'the bell rings one time');
  const over = await waitCamp(state, peer, row => workOf(row, 'main').Alarm === false, 'the first alarm ends',
    {limitMs: 180_000});
  const calm = judgeCalm(frames().filter(row => row.frame > before.frame), config);
  // The camp rests: the belongings of the dead and every borrowed weapon are in the stash.
  await closeCamp(state, peer);
  const civilians = [...workers, lumberjack];
  const unarmed = row => civilians.every(id => [club, bow, arrows].every(item => !holds(row, id, item)));
  const rested = await waitCamp(state, peer, row => elapsedOf(row) >= elapsedOf(over) + 5000 && unarmed(row)
    && world(row).Corpses.every(entry => !entry.Equipment.length) && world(row).People.every(entry =>
      !['Hauling', 'Returning', 'Depositing', 'Mustering'].includes(entry.Activity))
    && xOf(row, lumberjack) === undefined, 'the camp rests', {limitMs: 240_000});
  // Two clubs are left for three workers with hammers, so one of them must take a bow.
  await equipBackpack(state, peer);
  const clubs = stashCount(await stashContents(state, peer), club);
  assert(clubs > 2, 'CAMP_PRECONDITION clubs in the stash: ' + clubs);
  await takeItems(state, peer, club, clubs - 2);
  const stashBefore = await stashContents(state, peer);
  assert.equal(stashCount(stashBefore, club), 2, 'two clubs are left');
  await orderBarracks(state, peer, config);
  await openCamp(state, peer);
  await campTab(state, peer, 'Main');
  assert.notEqual(site(current(peer), barracksId).State, 'Completed', 'CAMP_PRECONDITION the barracks is in work');
  const calmBefore = current(peer);
  await ringBell(state, peer);
  const ended = await waitCamp(state, peer, row => workOf(row, 'main').Alarm === false, 'the calm alarm ends',
    {limitMs: 60_000});
  await sample(state, peer, bellReady, 'the bell can ring again');
  await closeCamp(state, peer);
  const returned = await waitCamp(state, peer, row => unarmed(row) && workers.every(id => lacks(row, id, club)),
    'the borrowed weapons are back', {limitMs: 60_000});
  const stashAfter = await stashContents(state, peer);
  const built = await siteStands(state, peer, barracksId);
  const sawing = await waitCamp(state, peer, row => xOf(row, lumberjack) === undefined
    && person(row, lumberjack)?.Activity === 'Sawing', 'the lumberjack saws again', {limitMs: 60_000});
  frames();
  frames.stop();
  const rows = frames.rows;
  judgeInside(rows);
  onlyWorkersWork(rows);
  const alarm = judgeAlarm(rows.filter(row => row.frame >= calmBefore.frame && row.frame <= ended.frame), {civilians,
    guards: [guard], axes: [lumberjack], borrowed: {[club]: 2, [bow]: 1}, order: barracksId}, config);
  const counts = list => [club, bow, arrows].map(id => stashCount(list, id));
  assert.deepEqual(counts(stashAfter), counts(stashBefore), 'every club, bow and arrow is back in the stash');
  const heard = native.helpers.soundsStarted(rows).filter(name => name.startsWith('camp.bell:'));
  assert.equal(heard.length, 2, 'the bell sounds one time for each ringing: ' + heard.join());
  return evidence(state, 'camp.headless.bell', [peer], {first, workers, lumberjack, guard,
    refused: second.runAction, calm, rested: elapsedOf(rested), alarm, returned: elapsedOf(returned),
    stash: {before: counts(stashBefore), after: counts(stashAfter)}, built: elapsedOf(built),
    sawing: elapsedOf(sawing), heard, steps: state.steps});
}

// A day at the sawmill. Each lumberjack holds its axe before it saws. One of them saws one wood in the given time, and
// only while it is inside. In the evening the wood goes to the stash in trips.
function judgeSawmill(rows, {lumberjacks, evening}, config) {
  const {secondsPerWood, carryPerTrip} = config.buildings.sawmill;
  const mill = row => workOf(row, sawmillId);
  for (const id of lumberjacks) {
    const start = rows.findIndex(row => personIn(row, id)?.Activity === 'Sawing');
    assert(start >= 0, 'CAMP_SAWMILL ' + id + ' never saws');
    const seen = rows.slice(0, start + 1).findLast(row => actorIn(row, id));
    assert(seen && handsOf(seen, id).includes(axe), 'CAMP_SAWMILL ' + id + ' saws without an axe');
  }
  // Somebody can go in or out inside a step, so the work of a step has a least and a most value.
  let least = 0;
  let most = 0;
  let delivering = 0;
  const produced = [];
  for (let index = 1; index < rows.length; index++) {
    const [previous, row] = [rows[index - 1], rows[index]];
    const [was, now] = [mill(previous), mill(row)];
    assert(now.Workers <= now.WorkerLimit, 'CAMP_SAWMILL ' + now.Workers + ' lumberjacks on ' + now.WorkerLimit);
    assert(now.Wood <= now.WoodLimit, 'CAMP_SAWMILL store ' + now.Wood + ' of ' + now.WoodLimit);
    assert(!now.Working || !row.Clock.Night && now.Inside > 0, 'CAMP_SAWMILL works at ' + row.Elapsed);
    if (now.Wood < was.Wood) {
      assert(row.Elapsed >= evening, 'CAMP_SAWMILL wood leaves at ' + row.Elapsed + ' before the evening');
      // The wood leaves in the step in which a lumberjack begins to carry, at most one load for each that does.
      const starts = lumberjacks.filter(id => personIn(row, id)?.Activity === 'Delivering'
        && personIn(previous, id)?.Activity !== 'Delivering').length;
      assert(was.Wood - now.Wood <= carryPerTrip * starts,
        'CAMP_SAWMILL a trip of ' + (was.Wood - now.Wood) + ' for ' + starts);
    }
    if (row.Elapsed < evening) {
      const [low, high] = [was.Inside, now.Inside].sort((left, right) => left - right);
      least += low * (row.Elapsed - previous.Elapsed);
      most += high * (row.Elapsed - previous.Elapsed);
      if (now.Wood > was.Wood) produced.push([row.Elapsed, now.Wood]);
      const perWood = secondsPerWood * 1000;
      assert(now.Wood >= Math.floor(least / perWood) && now.Wood <= Math.floor(most / perWood),
        'CAMP_SAWMILL ' + now.Wood + ' wood after ' + least + ' to ' + most + ' ms of work');
    }
    if (lumberjacks.some(id => personIn(row, id)?.Activity === 'Delivering')) delivering++;
  }
  assert(produced.length > 0 && delivering > 0, 'CAMP_SAWMILL nobody carries wood home');
  const stored = Math.max(...rows.map(row => mill(row).Wood));
  const [start, end] = [rows[0], rows.at(-1)].map(row => workOf(row, workshopId).StashWood);
  assert.equal(mill(rows.at(-1)).Wood, 0, 'CAMP_SAWMILL wood is left in the store');
  assert(end - start >= stored && end - start <= stored + lumberjacks.length,
    'CAMP_SAWMILL the stash got ' + (end - start) + ' of ' + stored);
  return {stored, gain: end - start, produced, worked: [least, most]};
}

async function sawmill(state) {
  const {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  await withdraw(state, peer, 1);
  const refuse = async (id, status) => {
    const before = current(peer);
    const result = await campAction(state, peer, 'camp-role', {Survivor: id, From: person(before, id).Role,
      Role: 'lumberjack', Price: rolePrice(config, 'lumberjack')}, status);
    const after = await sample(state, peer, row => row.frame > result.frame, 'after the refused job');
    assert.equal(money(after), money(before), 'a refused job charges nothing');
    assert.equal(person(after, id).Role, person(before, id).Role, 'a refused job changes nothing');
    return result.runAction;
  };
  const refusals = [await refuse(unassigned(current(peer))[0].Id, 'JobFull')];
  const workers = await crew(state, peer, config);
  await orderBuilding(state, peer, config, sawmillId, 'sawmill-1', [-1800, -800]);
  const stands = await siteStands(state, peer, sawmillId);
  const limit = tierOf(config, 'sawmill-1').workers;
  assert.deepEqual([workOf(stands, sawmillId).WorkerLimit, workOf(stands, sawmillId).Workers], [limit, 0],
    'the new sawmill has free places');
  const axesBefore = stashCount(await stashContents(state, peer), axe);
  const lumberjacks = unassigned(current(peer)).slice(0, limit).map(entry => entry.Id);
  assert.equal(lumberjacks.length, limit, 'CAMP_PRECONDITION a survivor for each place');
  for (const id of lumberjacks) await assignRole(state, peer, config, id, 'lumberjack');
  refusals.push(await refuse(workers[0], 'JobFull'));
  const inside = await waitCamp(state, peer, row => workOf(row, sawmillId).Inside === limit
    && workOf(row, sawmillId).Working === true, 'both lumberjacks work inside', {limitMs: 60_000});
  assert.equal(axesBefore - stashCount(await stashContents(state, peer), axe), limit, 'each axe comes from the stash');
  const evening = eveningOf(inside, config);
  const dusk = world(inside).Clock.PhaseEndsAt;
  await advance(state, peer, evening - EdgeWindowMs, [evening, dusk], {reason: 'a day of sawing'});
  await waitCamp(state, peer, row => workOf(row, sawmillId).Wood === 0 && lumberjacks.every(id =>
    !['Sawing', 'Delivering'].includes(person(row, id)?.Activity)), 'the wood is in the stash', {limitMs: 60_000});
  const slept = await waitCamp(state, peer, row => world(row).Clock.Night && lumberjacks.every(id =>
    person(row, id)?.Activity === 'Sheltering' && xOf(row, id) === undefined), 'the lumberjacks sleep',
  {limitMs: 90_000});
  assert.equal(workOf(slept, sawmillId).Inside, 0, 'nobody sleeps in the sawmill');
  frames();
  frames.stop();
  judgeInside(frames.rows);
  const day = judgeSawmill(frames.rows.filter(row => row.frame >= stands.frame), {lumberjacks, evening}, config);
  return evidence(state, 'camp.headless.sawmill', [peer], {first, refusals, workers, lumberjacks,
    inside: workOf(inside, sawmillId), day, slept: elapsedOf(slept), steps: state.steps});
}

// How many products left the front of the queue between two rows. A product that the player took back left another
// place, and new orders stand at the end.
function finishedOf(was, now) {
  const same = (left, right) => left.length === right.length && left.every((entry, index) => entry === right[index]);
  if (same(now, was.slice(1))) return 1;
  if (was.some((entry, index) => index > 0 && same(now, was.toSpliced(index, 1)))) return 0;
  for (let count = 0; count < was.length; count++) {
    const left = was.slice(count);
    if (same(left, now.slice(0, left.length))) return count;
  }
  return was.length;
}

// The bench of the workshop, step by step. A finished product leaves the front of the queue, costs its wood and lies
// on the shelf. The master fetches at most one load of wood at a time. By day it carries the products only when the
// shelf is full, and it can take them in the step that finishes the last one. Nothing goes on at night, without wood,
// without a master or with a full shelf.
function judgeBench(rows, config) {
  const {woodPerTrip, queueLimit} = config.buildings.workshop;
  const {productStore, woodStore} = tierOf(config, 'workshop-1');
  const result = {finished: [], trips: 0, byDay: 0, inEvening: 0};
  for (let index = 1; index < rows.length; index++) {
    const [previous, row] = [rows[index - 1], rows[index]];
    const [was, now] = [workOf(previous, workshopId), workOf(row, workshopId)];
    const at = 'CAMP_BENCH at ' + row.Elapsed + ': ';
    const shelf = shelfOf(config, now);
    assert(now.Queue.length <= queueLimit, at + 'queue ' + now.Queue.length);
    assert(now.Wood <= woodStore, at + 'wood ' + now.Wood);
    if (now.Working) {
      assert(now.Workers > 0, at + 'works without a master');
      assert(!row.Clock.Night, at + 'works at night');
      assert(now.Queue.length > 0 && now.Wood >= recipeOf(config, now.Queue[0]).wood, at + 'works without wood');
      assert(shelf < productStore, at + 'works with a full shelf');
    }
    const made = was.Queue.slice(0, finishedOf(was.Queue, now.Queue));
    const spent = made.reduce((total, product) => total + recipeOf(config, product).wood, 0);
    const fetched = now.Wood - was.Wood + spent;
    assert(fetched >= 0 && fetched <= woodPerTrip, at + 'wood changed by ' + (now.Wood - was.Wood) + ' for ' + spent);
    if (fetched > 0) result.trips++;
    const most = shelfOf(config, was) + made.length;
    assert(most <= productStore, at + 'shelf ' + most);
    assert(shelf <= most, at + 'the shelf grows without a finished product');
    if (shelf < most) {
      const evening = previous.Clock.PhaseEndsAt - config.time.eveningLeadSeconds * 1000;
      const early = !previous.Clock.Night && row.Elapsed < evening;
      assert(!early || most === productStore, at + 'carried by day from a shelf of ' + most);
      assert(row.People.some(entry => entry.Role === 'workshop-master' && entry.Activity === 'Hauling'),
        at + 'products leave the shelf without the master');
      result[early ? 'byDay' : 'inEvening']++;
    }
    result.finished.push(...made.map(product => ({product, at: row.Elapsed})));
    if (previous.Clock.Night && row.Clock.Night) {
      assert.deepEqual([now.Progress, now.Queue], [was.Progress, was.Queue], at + 'goes on at night');
    }
  }
  return result;
}

const benchTile = (frame, name) => siteBody + 'SiteBody/SiteColumn/' + frame + '/' + name;

// Clicks one product tile of the open bench and proves the longer queue.
async function craft(state, peer, product) {
  await sample(state, peer, row => eligibility(row, 'camp-craft', product)?.Status === 'Accepted'
    && !row.campWindow?.InFlight, product + ' can be ordered');
  await settled(state, peer, 'bench');
  const before = money(current(peer));
  const pressed = await press(state, peer, benchTile('BenchProducts', 'Craft_' + product), 'camp-craft',
    'order ' + product);
  assert.equal(pressed.status, 'Accepted', 'order ' + product);
  const row = await sample(state, peer, entry => entry.frame >= pressed.result.frame
    && workOf(entry, workshopId).Queue.at(-1) === product, product + ' is in the queue');
  assert.equal(money(row), before, 'a product costs no money');
  return row;
}

// The player stands between the main building and the workshop, because the rally of the right side is behind it.
async function openBench(state, peer, config) {
  const x = siteX(config, workshopId);
  await standAt(state, peer, x - 1800, x - 800, 'stand at the workshop');
  await openSite(state, peer, workshopId);
  return settled(state, peer, 'bench');
}

async function leaveBench(state, peer) {
  await closeSite(state, peer);
  return toMain(state, peer);
}

// The five wood of a new camp are enough for the first three of them.
const firstOrders = [arrows, 'IT-25', club, axe, bow, arrows, arrows, 'IT-25'];

async function workshop(state) {
  const {peer, first} = await enter(state, 'solo', 'camp-jobs');
  const config = content(state.root);
  const {queueLimit} = config.buildings.workshop;
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  await withdraw(state, peer, 1);
  const master = ordinary(current(peer)).find(entry => entry.Role === 'workshop-master').Id;
  // The gatherers bring wood that they find, so they stop. Then only the lumberjacks bring wood, in the evening.
  for (const {Id} of ordinary(current(peer)).filter(entry => entry.Role === 'gatherer')) {
    await assignRole(state, peer, config, Id, 'unassigned');
  }
  await assignRole(state, peer, config, master, 'unassigned');
  const stashBefore = await stashContents(state, peer);
  const start = await openBench(state, peer, config);
  assert.equal(workOf(start, workshopId).Workers, 0, 'the workshop has no master');
  assert.equal(firstOrders.length, queueLimit, 'the first orders fill the queue');
  for (const product of firstOrders) await craft(state, peer, product);
  const fullQueue = await sample(state, peer, row => eligibility(row, 'camp-craft', axe)?.Status === 'QueueFull',
    'the full queue');
  assert.deepEqual(workOf(fullQueue, workshopId).Queue, firstOrders, 'the queue keeps the order of the clicks');
  const ninth = await campAction(state, peer, 'camp-craft', {Site: workshopId, Product: axe}, 'QueueFull');
  // A press on the last place takes that product back. A place that holds another product by now gives nothing back.
  await settled(state, peer, 'full queue');
  const taken = await press(state, peer, benchTile('BenchStrip', 'Queue_' + (queueLimit - 1)), 'camp-uncraft',
    'take back the last product');
  assert.equal(taken.status, 'Accepted', 'take back the last product');
  const moved = await waitCamp(state, peer, row =>
    workOf(row, workshopId).QueueMoves === workOf(fullQueue, workshopId).QueueMoves + 1, 'the queue moved');
  const wrong = await campAction(state, peer, 'camp-uncraft', {Site: workshopId, Position: 1, Product: bow,
    Moves: workOf(moved, workshopId).QueueMoves}, 'NotEligible');
  // A click that was sent before the last product left names an old queue, so it takes nothing.
  const late = await campAction(state, peer, 'camp-uncraft', {Site: workshopId, Position: 0, Product: firstOrders[0],
    Moves: workOf(fullQueue, workshopId).QueueMoves}, 'NotEligible');
  await waitHost(state, peer, 10_000, 'nobody works at the bench');
  const idle = workOf(current(peer), workshopId);
  assert.deepEqual([idle.Queue, idle.Working, idle.Progress, idle.Wood, idle.Products],
    [firstOrders.slice(0, -1), false, 0, 0, []], 'without a master nothing is made');
  await leaveBench(state, peer);
  await assignRole(state, peer, config, master, 'workshop-master');
  const three = await waitCamp(state, peer, row => shelfOf(config, workOf(row, workshopId)) === 3
    && !workOf(row, workshopId).Working, 'three products and no more wood', {limitMs: 240_000});
  const dry = workOf(three, workshopId);
  assert.deepEqual([dry.Queue[0], dry.StashWood], [axe, 0], 'the axe waits for wood');
  const [evening, dusk] = [eveningOf(three, config), world(three).Clock.PhaseEndsAt];
  await advance(state, peer, evening - EdgeWindowMs, [evening, dusk], {reason: 'the shelf waits for the evening'});
  assert.equal(shelfOf(config, workOf(current(peer), workshopId)), 3, 'a few products wait until the evening');
  await waitCamp(state, peer, row => shelfOf(config, workOf(row, workshopId)) === 0
    && person(row, master)?.Activity !== 'Hauling', 'the products are in the stash', {limitMs: 45_000});
  const stashEvening = await stashContents(state, peer);
  const grown = Object.fromEntries([arrows, 'IT-25', club].map(id => [id, stashCount(stashEvening, id)
    - stashCount(stashBefore, id)]));
  assert.deepEqual(grown, {[arrows]: 10, 'IT-25': 1, [club]: 1}, 'the stash holds the products of the day');
  // The night: nobody makes anything and the queue stays.
  const civilians = free(current(peer));
  const asleep = await waitCamp(state, peer, row => world(row).Clock.Night && civilians.every(id =>
    xOf(row, id) === undefined), 'everybody sleeps', {limitMs: 180_000});
  const dawn = world(asleep).Clock.PhaseEndsAt;
  await advance(state, peer, dawn - EdgeWindowMs, [dusk, dawn], {reason: 'through the night'});
  const morning = await waitCamp(state, peer, row => !world(row).Clock.Night, 'the second day', {limitMs: 20_000});
  // The second day has wood for more products than the shelf holds, so the master carries by day too.
  await openBench(state, peer, config);
  while (workOf(current(peer), workshopId).Queue.length < queueLimit) await craft(state, peer, arrows);
  await waitCamp(state, peer, row => workOf(row, workshopId).Queue.length <= queueLimit - 2, 'two free places',
    {limitMs: 240_000});
  for (let index = 0; index < 2; index++) await craft(state, peer, arrows);
  await closeSite(state, peer);
  await toMain(state, peer);
  const {productStore} = tierOf(config, 'workshop-1');
  const carrying = await waitCamp(state, peer, row => person(row, master)?.Activity === 'Hauling'
    && shelfOf(config, workOf(row, workshopId)) < productStore,
    'the master carries a full shelf', {limitMs: 420_000});
  assert(elapsedOf(carrying) < eveningOf(carrying, config), 'a full shelf is carried by day');
  const delivered = await waitCamp(state, peer, row => person(row, master)?.Activity !== 'Hauling',
    'the products are in the stash again', {limitMs: 30_000});
  const stashDay = await stashContents(state, peer);
  frames();
  frames.stop();
  const bench = judgeBench(frames.rows, config);
  const order = [...firstOrders.slice(0, -1), ...Array(bench.finished.length).fill(arrows)];
  assert.deepEqual(bench.finished.map(entry => entry.product), order.slice(0, bench.finished.length),
    'the products are made in the order of the queue');
  assert(bench.trips > 2, 'the master fetches wood more than two times: ' + bench.trips);
  assert.deepEqual([bench.byDay, bench.inEvening > 0], [1, true], 'one load by day and the rest in the evening');
  // Nothing is lost: what the second day made is in the stash or still on the shelf.
  const second = bench.finished.filter(entry => entry.at > elapsedOf(morning) && entry.at <= elapsedOf(delivered));
  for (const product of [axe, bow, arrows]) {
    const made = second.filter(entry => entry.product === product).length * recipeOf(config, product).quantity;
    const shelf = workOf(delivered, workshopId).Products.find(entry => entry.DefinitionId === product)?.Quantity ?? 0;
    assert.equal(stashCount(stashDay, product) - stashCount(stashEvening, product) + shelf, made,
      'the products of the second day: ' + product);
  }
  return evidence(state, 'camp.headless.workshop', [peer], {first, master, ninth: ninth.runAction,
    wrong: wrong.runAction, late: late.runAction, dry, grown, asleep: elapsedOf(asleep), morning: elapsedOf(morning),
    carrying: elapsedOf(carrying), bench, steps: state.steps});
}

// Paid work moves only while a worker with a hammer stands at it, and at most three work at one order.
function judgeWorkers(rows, config) {
  const hammer = hammerOf(config);
  const kinds = ['Building', 'Repairing', 'Clearing'];
  const crowd = {};
  for (let index = 1; index < rows.length; index++) {
    const [previous, row] = [rows[index - 1], rows[index]];
    for (const entry of row.People.filter(item => kinds.includes(item.Activity))) {
      assert.equal(entry.Role, config.jobs.work.workerRole, 'CAMP_WORKERS ' + entry.Id + ' is ' + entry.Role);
      assert(handsOf(row, entry.Id).includes(hammer), 'CAMP_WORKERS ' + entry.Id + ' works without a hammer');
    }
    for (const now of row.Sites) {
      const was = previous.Sites.find(entry => entry.Id === now.Id);
      crowd[now.Id] = Math.max(crowd[now.Id] ?? 0, now.Workers);
      assert(now.Workers <= config.jobs.work.maximumWorkers, 'CAMP_WORKERS ' + now.Workers + ' at ' + now.Id);
      const moved = now.Order && now.Order === was?.Order && (now.WorkDone > was.WorkDone
        || now.Order === 'Repair' && now.Health > was.Health);
      assert(!moved || now.Workers > 0 || was.Workers > 0, 'CAMP_WORKERS ' + now.Id + ' grows alone');
    }
  }
  return crowd;
}

async function workers(state) {
  const {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  const wallId = 'left.wall.1';
  const wall = siteX(config, wallId);
  const hammer = hammerOf(config);
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  const hammers = async () => stashCount(await stashContents(state, peer), hammer);
  await toMain(state, peer);
  await withdraw(state, peer, 1);
  const stock = [await hammers()];
  const [gatherer, builder] = unassigned(current(peer)).map(entry => entry.Id);
  await assignRole(state, peer, config, gatherer, 'gatherer');
  // West of the wall only the wall is in reach, and the tower site is not.
  const order = await orderBuilding(state, peer, config, wallId, 'wall-1', [-2500, -1500]);
  await waitHost(state, peer, 10_000, 'the paid wall waits');
  const waiting = site(current(peer), wallId);
  assert.deepEqual([waiting.State, waiting.Workers, waiting.WorkDone, waiting.Waiting], ['Frame', 0, 0, 'Worker'],
    'nobody builds without the job');
  // One worker takes a hammer from the stash and builds alone. Then it leaves the job and brings the hammer back.
  await assignRole(state, peer, config, builder, 'worker');
  await waitCamp(state, peer, row => holds(row, builder, hammer), 'the worker takes a hammer', {limitMs: 30_000});
  stock.push(await hammers());
  const built = await siteStands(state, peer, wallId);
  await assignRole(state, peer, config, builder, 'unassigned');
  await waitCamp(state, peer, row => lacks(row, builder, hammer), 'the hammer goes back', {limitMs: 60_000});
  stock.push(await hammers());
  assert.deepEqual(stock, [stock[0], stock[0] - 1, stock[0]], 'the hammer comes from the stash and goes back');
  // The same for a repair.
  const shots = await volley(state, peer, wallId, 3, allEast(wall), 'wall shots');
  const hurt = await waitCamp(state, peer, row => site(row, wallId).Health
    === tierOf(config, 'wall-1').maximumHealth - 3 * bowDamage(config), 'the wall is damaged', {limitMs: 10_000});
  await standAt(state, peer, wall - 2500, wall - 1500, 'back at ' + wallId);
  await openSite(state, peer, wallId);
  const repair = await siteOrder(state, peer, 'camp-repair');
  assert.equal(repair.charged, tierOf(config, 'wall-1').repairFee, 'repair fee');
  await closeSite(state, peer);
  await toMain(state, peer);
  await waitHost(state, peer, 10_000, 'the paid repair waits');
  assert.equal(site(current(peer), wallId).Health, site(hurt, wallId).Health, 'nobody repairs without the job');
  // Four workers and one order at a time: the fourth finds no place.
  const team = unassigned(current(peer)).slice(0, config.jobs.work.maximumWorkers + 1).map(entry => entry.Id);
  assert.equal(team.length, config.jobs.work.maximumWorkers + 1, 'CAMP_PRECONDITION one worker too many');
  for (const id of team) await assignRole(state, peer, config, id, 'worker');
  const repaired = await waitCamp(state, peer, row => site(row, wallId).Health === site(row, wallId).Maximum
    && site(row, wallId).Order === null, 'the wall is repaired', {limitMs: 120_000});
  await waitCamp(state, peer, row => team.every(id => holds(row, id, hammer) && person(row, id).AtMainBuilding),
    'the team is back', {limitMs: 60_000});
  await buildBarracks(state, peer, config);
  frames();
  frames.stop();
  const crowd = judgeWorkers(frames.rows, config);
  assert.equal(crowd[barracksId], config.jobs.work.maximumWorkers, 'three of the four workers build the barracks');
  assert.equal(Math.max(...frames.rows.filter(row => row.frame <= built.frame)
    .map(row => row.Sites.find(entry => entry.Id === wallId).Workers)), 1, 'one worker builds the wall');
  return evidence(state, 'camp.headless.workers', [peer], {first, order: order.charged, waiting, builder, stock,
    built: elapsedOf(built), shots, repair: repair.charged, repaired: elapsedOf(repaired), team, crowd,
    steps: state.steps});
}

// The trips of one gatherer: a trip starts only by day and when no plant that it may reach has food, the search lies
// outside the camp at the given distance and takes its time, and there is none at night. The host
// clock of a case moves in long steps, so the walk can end before the spot or past it. The search counts only within
// the reach of the spot, one unit less than the reach of a person (ForageSearch.Reach). The pure foraging tests compare
// the drawn distance itself.
function judgeForaging(rows, id, config) {
  const {searchSeconds, minimumUnits, maximumUnits} = config.buildings.foraging;
  const reach = config.inventory.ranges.npcUnits - 1;
  const [nearest, farthest] = [minimumUnits - reach, maximumUnits + reach].map(units => units * SubunitsPerUnit);
  const danger = config.survivors.safeEnemyDistanceUnits * SubunitsPerUnit;
  const plants = new Map(config.map.plants.map(plant => [plant.id, plant.x * SubunitsPerUnit]));
  const reachable = row => row.Plants.filter(plant => plant.Stock > 0 && !row.Actors.some(entry => entry.Hostile
    && Math.abs(entry.X - plants.get(plant.Id)) <= danger));
  const trips = [];
  let trip = null;
  for (let index = 1; index < rows.length; index++) {
    const [previous, row] = [rows[index - 1], rows[index]];
    const [was, now] = [personIn(previous, id), personIn(row, id)];
    if (now.Activity !== 'Foraging') { trip = null; continue; }
    assert(!row.Clock.Night, 'CAMP_FORAGE a search at night at ' + row.Elapsed);
    if (was.Activity !== 'Foraging') {
      assert.deepEqual(reachable(previous).map(entry => entry.Id), [], 'CAMP_FORAGE plants are left at ' + row.Elapsed);
      trip = {from: row.Elapsed, spot: null, stand: 0};
      trips.push(trip);
    }
    const x = actorIn(row, id)?.X;
    if (trip && x === actorIn(previous, id)?.X && (x < row.CampLeft || x > row.CampRight)) {
      trip.stand = trip.spot === x ? trip.stand + row.Elapsed - previous.Elapsed : row.Elapsed - previous.Elapsed;
      trip.spot = x;
      trip.beyond = x < row.CampLeft ? row.CampLeft - x : x - row.CampRight;
    }
  }
  const searched = trips.filter(entry => entry.stand >= (searchSeconds - 1) * 1000);
  assert(searched.length > 0, 'CAMP_FORAGE no whole search');
  for (const entry of searched) {
    assert(entry.beyond >= nearest && entry.beyond <= farthest,
      'CAMP_FORAGE a search ' + entry.beyond + ' outside the border');
  }
  return {trips: trips.length, searched};
}

async function foraging(state) {
  const {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  const {finds} = config.buildings.foraging;
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  await withdraw(state, peer, 1);
  const gatherer = unassigned(current(peer))[0].Id;
  await assignRole(state, peer, config, gatherer, 'gatherer');
  const activity = row => person(row, gatherer)?.Activity;
  const dusk = world(current(peer)).Clock.PhaseEndsAt;
  const left = () => dusk - elapsedOf(current(peer));
  // The gatherer empties every plant that it may reach. The first trip starts after that.
  const empty = await waitCamp(state, peer, row => activity(row) === 'Foraging', 'nothing is left to pick',
    {limitMs: 480_000});
  const counts = async () => {
    const list = await stashContents(state, peer);
    return Object.fromEntries(finds.map(entry => [entry.item, stashCount(list, entry.item)]));
  };
  // No plant has food now, so the next thing that the gatherer carries home is what a search found. A search can find
  // nothing, and then the next one follows.
  const before = await counts();
  const loaded = await waitCamp(state, peer, row => activity(row) === 'Delivering', 'a search finds something',
    {limitMs: left() - 45_000});
  await waitCamp(state, peer, row => activity(row) !== 'Delivering', 'the find is in the stash', {limitMs: 90_000});
  const after = await counts();
  const brought = finds.filter(({item}) => after[item] !== before[item])
    .map(({item, minimum, maximum}) => ({item, minimum, maximum, count: after[item] - before[item]}));
  assert.equal(brought.length, 1, 'one search brings one kind of item: ' + JSON.stringify(brought));
  assert(brought[0].count >= brought[0].minimum && brought[0].count <= brought[0].maximum,
    'the size of the find: ' + JSON.stringify(brought));
  const night = await waitCamp(state, peer, row => world(row).Clock.Night && xOf(row, gatherer) === undefined,
    'the gatherer sleeps at night', {limitMs: 630_000});
  await waitHost(state, peer, 5000, 'the night goes on');
  frames();
  frames.stop();
  const judged = judgeForaging(frames.rows, gatherer, config);
  return evidence(state, 'camp.headless.foraging', [peer], {first, gatherer, empty: elapsedOf(empty),
    loaded: elapsedOf(loaded), brought, judged, night: elapsedOf(night), steps: state.steps});
}

const roleCount = (row, role) => (row.People ?? world(row).People).filter(entry => entry.Role === role).length;

// The jobs of the two buildings have as many holders as the rows say, and never more than the places.
function judgeJobLimits(rows) {
  for (const row of rows) {
    for (const [id, role] of [[sawmillId, 'lumberjack'], [workshopId, 'workshop-master']]) {
      const work = workOf(row, id);
      assert.equal(work.Workers, roleCount(row, role), 'CAMP_JOBS ' + role + ' count');
      assert(work.Workers <= work.WorkerLimit, 'CAMP_JOBS ' + role + ' ' + work.Workers + ' of ' + work.WorkerLimit);
    }
  }
}

// One press of a plus or a minus with nobody selected moves exactly one person, and it is one of those who lose the
// least: a person who waits for a tool, else an idle one, else anybody.
function judgePick(before, after, from, to) {
  const changed = after.People.filter(entry => entry.Role !== personIn(before, entry.Id)?.Role);
  assert.equal(changed.length, 1, 'CAMP_JOBS one press moves ' + changed.length + ' people');
  const [{Id, Role}] = changed;
  const was = personIn(before, Id);
  assert.deepEqual([was.Role, Role], [from, to], 'CAMP_JOBS ' + Id);
  const cost = entry => entry.Activity === 'WaitingForEquipment' ? 1 : entry.Activity === 'Idle' ? 2 : 3;
  const least = Math.min(...before.People.filter(entry => entry.Role === from && !entry.ControllerSlot).map(cost));
  assert.equal(cost(was), least, 'CAMP_JOBS ' + Id + ' leaves ' + was.Activity);
  return Id;
}

// A guard takes the best weapons: every bat and machete is in the hands of a guard before one holds an axe.
function judgeGuardWeapons(row, guards, config) {
  const order = config.jobs.equipment.meleePreference;
  const held = guards.map(id => handsOf(row, id).filter(entry => order.includes(entry)));
  const taken = Object.fromEntries(order.map(id => [id, held.flat().filter(entry => entry === id).length]));
  for (const id of order.slice(0, order.indexOf(axe))) {
    const stock = config.run.initialStash.find(entry => entry.item === id).quantity;
    assert.equal(taken[id], stock, 'CAMP_GUARDS ' + taken[id] + ' of ' + stock + ' ' + id + ' are taken');
  }
  assert(taken[axe] > 0, 'CAMP_GUARDS nobody holds an axe');
  assert(held.every(entry => entry.length > 0), 'CAMP_GUARDS a guard without a weapon');
  return taken;
}

const tabKey = 4194306;
const personRow = id => campContent + 'JobPeople/PeopleRows/Survivor_' + id;
const focused = (state, peer, control) => inject(state, peer, {action: 'survivors-focused', control});

async function jobs(state) {
  // A new camp has no sawmill and no workshop, so their jobs are closed for that reason alone.
  let {peer, first} = await enter(state, 'solo', 'camp');
  const config = content(state.root);
  await toMain(state, peer);
  await withdraw(state, peer, 1);
  const reason = (row, id, role) => eligibility(row, 'camp-role', id + '/' + role)?.Status;
  const buildingJobs = ['lumberjack', 'workshop-master'];
  const anyone = unassigned(current(peer))[0].Id;
  const closed = await sample(state, peer, row => reason(row, anyone, 'worker') === 'Accepted', 'the open jobs');
  const without = Object.fromEntries(buildingJobs.map(role => [role, reason(closed, anyone, role)]));
  assert.deepEqual(without, {lumberjack: 'JobFull', 'workshop-master': 'JobFull'}, 'a job needs its building');
  assert.deepEqual([sawmillId, workshopId].map(id => workOf(closed, id).WorkerLimit), [0, 0], 'no building, no place');
  await campAction(state, peer, 'camp-role', {Survivor: anyone, From: 'unassigned', Role: 'workshop-master',
    Price: rolePrice(config, 'workshop-master')}, 'JobFull');
  await endRun(state, peer);

  // The full camp: 40 people, and every place of the two buildings taken.
  ({peer, first} = await enter(state, 'solo', 'camp-jobs'));
  const control = first.survivors.control;
  const frames = stream(state, peer, {frame: first.frame - 1}, compact);
  await toMain(state, peer);
  const opening = await sample(state, peer, row => header(row)?.Population !== undefined
    && eligibility(row, 'camp-recruit'), 'the full camp');
  assert.deepEqual([header(opening).Population, header(opening).PopulationCap], [40, 40], '40 people on 40 places');
  const roles = Object.fromEntries(config.jobs.roles.map(role => [role.roleId, roleCount(opening, role.roleId)]));
  assert.deepEqual(roles, {unassigned: 27, gatherer: 6, hunter: 0, 'melee-warrior': 0, 'warrior-archer': 0, worker: 4,
    lumberjack: 2, 'workshop-master': 1}, 'the jobs of the full camp, the player among the unemployed');
  const someone = unassigned(opening)[0].Id;
  const miller = ordinary(opening).find(entry => entry.Role === 'lumberjack').Id;
  const reasons = {recruit: eligibility(opening, 'camp-recruit').Status, full: reason(opening, someone, 'lumberjack'),
    master: reason(opening, someone, 'workshop-master'), poor: reason(opening, someone, 'worker'),
    own: reason(opening, someone, 'unassigned'), player: reason(opening, control, 'worker'),
    leave: reason(opening, miller, 'unassigned')};
  assert.deepEqual(reasons, {recruit: 'PopulationLimit', full: 'JobFull', master: 'JobFull',
    poor: 'InsufficientMoney', own: 'NotEligible', player: 'Controlled', leave: 'Accepted'}, 'each reason');
  await withdraw(state, peer, 1);
  await sample(state, peer, row => reason(row, someone, 'worker') === 'Accepted', 'money opens the job');
  const both = await waitCamp(state, peer, row => workOf(row, sawmillId).Inside === 2, 'both lumberjacks are inside',
    {limitMs: 60_000});
  const axesBefore = stashCount(await stashContents(state, peer), axe);
  await openCamp(state, peer);
  await campTab(state, peer, 'People');
  const change = async (line, sign, from, to) => {
    await activate(state, peer, jobLine(line) + 'JobRow_' + line);
    await sample(state, peer, row => !row.campWindow?.Selected && !row.campWindow?.InFlight, 'nobody is selected');
    await settled(state, peer, line);
    const pressed = await press(state, peer, jobLine(line) + sign + line, 'camp-role', sign + line);
    assert.equal(pressed.status, 'Accepted', sign + line);
    const count = roleCount(pressed.before, to) + 1;
    const after = await sample(state, peer, row => roleCount(row, to) === count, 'one more ' + to);
    const paid = money(pressed.before) - money(after);
    assert.equal(paid, rolePrice(config, to), sign + line + ' costs its price');
    // The person whom the press takes is the one the list names in the last frame before the request.
    frames();
    const rows = frames.rows;
    const base = rows.findLast(row => roleCount(row, to) === count - 1);
    return {id: judgePick(base, rows.find(row => row.frame === after.frame), from, to), paid, frame: after.frame};
  };
  const plus = await change('worker', 'JobPlus_', 'unassigned', 'worker');
  // Creator decision C1: the lumberjack leaves the sawmill and its axe goes back to the stash.
  const minus = await change('lumberjack', 'JobMinus_', 'lumberjack', 'unassigned');
  assert(!actor(both, minus.id), 'CAMP_PRECONDITION the lumberjack was inside the sawmill');
  const out = await waitCamp(state, peer, row => actor(row, minus.id) !== undefined
    && workOf(row, sawmillId).Inside === 1, 'the lumberjack comes out', {limitMs: 5000});
  const open = await sample(state, peer, row => reason(row, someone, 'lumberjack') === 'Accepted',
    'the free place opens the job');
  const emptied = await waitCamp(state, peer, row => lacks(row, minus.id, axe), 'the axe is given back',
    {limitMs: 60_000});
  assert(person(emptied, minus.id).AtMainBuilding, 'the axe is given back at the stash');
  // The keyboard reaches the last row of the jobs and then every person of the list beside, down to the last one.
  await activate(state, peer, jobLine(unemployed) + 'JobRow_' + unemployed);
  await sample(state, peer, row => !row.campWindow?.Selected, 'the unemployed are listed');
  const master = jobLine('workshop-master') + 'JobRow_workshop-master';
  await settled(state, peer, 'people list');
  await inject(state, peer, {action: 'focus', control: master});
  await tap(state, peer, tabKey);
  await settled(state, peer, 'focus');
  await focused(state, peer, jobLine('workshop-master') + 'JobMinus_workshop-master');
  await tap(state, peer, tabKey);
  await settled(state, peer, 'focus');
  await focused(state, peer, jobLine('controlled') + 'JobRow_controlled');
  const listed = unassigned(current(peer)).map(entry => entry.Id);
  const reached = [];
  while (reached.length < listed.length) {
    await tap(state, peer, tabKey);
    await settled(state, peer, 'focus');
    await tap(state, peer, key.enter);
    const row = await sample(state, peer, entry => entry.campWindow?.Selected
      && entry.campWindow.Selected !== reached.at(-1), 'person ' + (reached.length + 1) + ' by keyboard');
    reached.push(row.campWindow.Selected);
  }
  assert.deepEqual([...reached].sort(), [...listed].sort(), 'the keyboard reaches every unemployed person once');
  const last = reached.at(-1);
  await focused(state, peer, personRow(last));
  // With a person selected, plus takes that person and no other one.
  await sample(state, peer, row => reason(row, last, 'gatherer') === 'Accepted' && !row.campWindow?.InFlight,
    'the last person can change');
  const chosen = await press(state, peer, jobLine('gatherer') + 'JobPlus_gatherer', 'camp-role', 'job of the last');
  assert.equal(chosen.status, 'Accepted', 'job of the last');
  await sample(state, peer, row => person(row, last)?.Role === 'gatherer', 'the last person of the list is a gatherer');
  await closeCamp(state, peer);
  const axesAfter = stashCount(await stashContents(state, peer), axe);
  assert.equal(axesAfter, axesBefore + 1, 'the axe of the lumberjack is in the stash');
  // Five guards take every bat and machete, one in each hand. The sixth one takes axes.
  const best = config.jobs.equipment.meleePreference.slice(0, 2);
  const stockOf = id => config.run.initialStash.find(entry => entry.item === id).quantity;
  const stock = best.reduce((total, id) => total + stockOf(id), 0);
  const guards = unassigned(current(peer)).filter(entry => entry.AtMainBuilding).slice(0, stock / 2 + 1)
    .map(entry => entry.Id);
  for (const id of guards) await assignRole(state, peer, config, id, 'melee-warrior');
  const armed = await waitCamp(state, peer, row => guards.some(id => holds(row, id, axe)) && best.every(id =>
    guards.flatMap(entry => handsOf(world(row), entry)).filter(entry => entry === id).length === stockOf(id)),
  'a guard takes an axe', {limitMs: 90_000});
  const weapons = judgeGuardWeapons(world(armed), guards, config);
  frames();
  frames.stop();
  judgeJobLimits(frames.rows);
  judgeInside(frames.rows);
  return evidence(state, 'camp.headless.jobs', [peer], {first, without, roles, reasons, plus, minus,
    out: elapsedOf(out), open: open.frame, reached, last, axes: [axesBefore, axesAfter], guards, weapons,
    steps: state.steps});
}

// ---------------------------------------------------------------------------------------------------------------
// Group lifecycle.

async function reset(state) {
  state.interleaved = [];
  for (const pull of state.streams ?? []) pull.stop();
  const peer = state.peers.find(entry => entry.role === 'solo');
  if (peer) await endRun(state, peer);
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

// Each case starts with an empty step log and with what every case has.
const tracked = cases => native.helpers.tracked(Object.fromEntries(Object.entries(cases).map(([id, run]) => [id,
  (state, context) => {
    state.steps = [];
    return run(state, context);
  }])));

module.exports = {
  open: native.open, reset, close: state => native.close(state), budgetMs,
  endFiles: native.endFiles,
  cases: tracked({
    'camp.headless.clock': clock,
    'camp.headless.sales': sales,
    'camp.headless.roles': roles,
    'camp.headless.gathering': gathering,
    'camp.headless.hunting': hunting,
    'camp.headless.safety': safety,
    'camp.headless.hauling': hauling,
    'camp.headless.walls': walls,
    'camp.headless.repairs': repairs,
    'camp.headless.main-tiers': mainTiers,
    'camp.headless.guards': guards,
    'camp.headless.clearing': clearing,
    'camp.headless.places': places,
    'camp.headless.night-inside': nightInside,
    'camp.headless.bell': bell,
    'camp.headless.sawmill': sawmill,
    'camp.headless.workshop': workshop,
    'camp.headless.workers': workers,
    'camp.headless.foraging': foraging,
    'camp.headless.jobs': jobs,
  }),
  NearStepMs, MeleeStepMs, FarStepMs, EdgeWindowMs, caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs,
  helpers: {nextStep, advance, waitCamp, ledger, cueEntries, convergence, enter, join, campAction, withdraw, activate,
    tap, useTarget, aimTarget, closeTargets, hold, move, camp, person, site, money, campView, stream, sample, step,
    content, world, tracked, stash,
    elapsedOf, summary, toMain, openCamp, campTab, closeCamp, press, standAt, openSite, closeSite, siteOrder, volley,
    shoot, header, eligibility, foodStock, siteX, tierOf, bowDamage, allWest, arrowFlies, eventsOf, campContent,
    orderControl, rolePrice, recruitPrice, unassigned, settled, depositsBeforeWork, jobSteps, job, assignRole, employ,
    hire, crew, hammerOf, recruitPress, recruitAtMain, orderBarracks, barracksStands, buildBarracks, barracksPlaces,
    fetchTool, giveTool, onlyWorkersWork, holds, lacks, barracksId, sawmillId, workshopId, workOf, judgeInside,
    judgePlaces, judgeNight, judgeCalm, judgeAlarm, judgeSawmill, finishedOf, judgeBench, judgeWorkers,
    judgeForaging, judgeJobLimits, judgePick, judgeGuardWeapons, benchTile, craft, openBench, orderBuilding,
    siteStands, ringBell, bellReady, takeItems, compact, inventoryIds, stashIds},
};
