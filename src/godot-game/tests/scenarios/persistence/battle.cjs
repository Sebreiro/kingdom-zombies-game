'use strict';

// Save, leave, load and go on, alone and as a host, and a battle that goes on from its saved moment.

const assert = require('node:assert/strict');
const path = require('node:path');
const network = require('../../../tools/lan-checks/network.cjs');
const {helpers: native} = require('../survivors-headless.cjs');
const {helpers: camp} = require('../camp-headless.cjs');
const {helpers: campaign} = require('../campaign-headless.cjs');
const session = require('../persistence-session.cjs');
const {highest, readSave, runRow, saveRow, savesIn} = require('../persistence-records.cjs');
const {addresses} = require('../persistence-prohibitions.cjs');

const id = 'persistence.headless.battle';
const allowanceMs = 100_000;
const PlayMs = 3000;
const LoadedWithinMs = 1000;
const StepMs = 100;
const Steps = 50;
const FightFromMs = 1_500_000;
const FightUntilMs = 1_800_000;
const Edges = [600_000, 900_000, 1_500_000];
const FullHealth = 100;
const StashWay = -1000;
// How near the player goes to a zombie, and the place where all people of the scene begin.
const BesideX = 800;
const HomeX = -8000;

const elapsedOf = row => row.survivors.World.Elapsed;

/**
 * Null when the first record of a loaded world is the saved moment, else the first fact that differs. The time may be
 * up to a second later, because the game goes on at once.
 */
function resumed({save, first}) {
  const saved = save?.body?.run;
  const own = saved?.Population?.Leases?.find(lease => lease.BindingId === 'local');
  const before = saved?.Population?.Survivors?.find(row => row.Id === own?.SurvivorId);
  const world = first?.survivors?.World;
  const after = world?.Actors?.find(row => row.Id === first.survivors.control);
  if (!before || !after || !Number.isFinite(saved.Elapsed) || !Number.isFinite(first.hud?.Health)) {
    return 'the save or the record has no own survivor';
  }
  const late = world.Elapsed - saved.Elapsed;
  if (first.persistence?.RunId !== save.header.runId) return 'the run is ' + first.persistence?.RunId;
  if (late < 0 || late > LoadedWithinMs) return 'the time is ' + late + ' ms from the saved one';
  if (after.Id !== before.Id) return 'the player has ' + after.Id + ' and not ' + before.Id;
  if (after.X !== before.Position) return after.Id + ' stands at ' + after.X + ' and not at ' + before.Position;
  if (first.hud.Health !== before.Health) return after.Id + ' has health ' + first.hud.Health + ', not ' + before.Health;
  return null;
}

// What may differ between a run that went on and one that was loaded: the new session, the player who entered it, the
// number of its next command and the number of its publications. A list of numbers is one place in the path.
const own = [/^run\.SessionId$/, /^run\.Revision$/, /^run\.Participants\.\d+\.(ActorId|Label)$/,
  /^run\.Population\.Leases\.\d+\.SessionId$/, /^run\.Intents\.\d+\.Sequence$/];

// The first place in which two values differ, or null.
function difference(a, b, place) {
  if (a !== null && b !== null && typeof a === 'object' && typeof b === 'object') {
    for (const name of new Set([...Object.keys(a), ...Object.keys(b)])) {
      const found = difference(a[name], b[name], place ? place + '.' + name : name);
      if (found) return found;
    }
    return null;
  }
  return Object.is(a, b) || own.some(form => form.test(place)) ? null
    : place + ' is ' + JSON.stringify(a) + ' and ' + JSON.stringify(b);
}

/**
 * Null when the run that went on and the loaded one are the same world after the same steps. `saved`, `went` and `came`
 * are unpacked saves: of the common moment, and of both runs `span` ms later. `wounded` is what the audit tells of the
 * common moment. A battle without a wounded zombie, a wounded survivor and a body proves nothing and is refused.
 */
function sameBattle({saved, went, came, wounded, span}) {
  for (const [name, body] of Object.entries({saved, went, came})) {
    const {Elapsed, World, Population, Inventory, Camp, Campaign, Loot} = body?.run ?? {};
    if (!Number.isFinite(Elapsed) || !World?.Hostiles?.length || !Population?.Survivors?.length || !Inventory
      || !Camp?.Sites || !Camp.People || !Campaign?.Waves || !Campaign.Zombies?.length || !Campaign.Outcome
      || !Loot?.Deaths) return name + ' is not a whole battle';
  }
  for (const [name, count] of [['zombies', wounded?.zombies?.length], ['people', wounded?.people?.length],
    ['bodies', saved.run.Loot.Deaths.length]]) {
    if (!(count > 0)) return 'the battle has no ' + (name === 'bodies' ? 'corpse' : 'wounded ' + name);
  }
  if (!(span > 0) || went.run.Elapsed !== saved.run.Elapsed + span) return 'the first run did not take the steps';
  if (difference(saved.run.World, went.run.World, '') === null) return 'nothing happened in the span';
  return difference(went, came, '');
}

const playOn = async (state, peer) => {
  const from = elapsedOf(session.newest(peer));
  return session.seen(state, peer, row => elapsedOf(row) >= from + PlayMs, 'three seconds of play');
};

// Loads a save by its run and its number, after its rows have told the facts of its header.
async function loadChecked(state, peer, save, hosted) {
  await session.openLoad(state, peer);
  await session.select(state, peer, save);
  const {Load} = session.newest(peer).persistence;
  const saves = savesIn(path.dirname(save.file));
  const newest = saves.map(({file}) => readSave(file).header).reduce((a, b) => b.savedAt >= a.savedAt ? b : a);
  const [Row, Run] = [saveRow(save.header), runRow(newest, saves.length)];
  assert.deepEqual({Row: Load.Row, Run: Load.Run}, {Row, Run}, 'the rows of save ' + save.sequence);
  const first = await session.loadRun(state, peer, {hosted, runId: save.runId, sequence: save.sequence});
  assert.equal(resumed({save, first}), null, 'the first record of the loaded world');
  assert.deepEqual([await session.roleOf(state, peer), await session.portTaken(state.port)],
    hosted ? ['Host', true] : ['Solo', false], 'the role and the port of the loaded run');
  return {first, Row, Run};
}

async function saveNext(state, peer) {
  const folder = path.join(session.savesOf(state, peer.role), session.newest(peer).persistence.RunId);
  const number = highest(folder) + 1;
  const save = await session.saveGame(state, peer);
  assert.deepEqual([save.sequence, save.kind], [number, 'manual'], 'the number of the next save');
  assert.equal(addresses(JSON.stringify({header: save.header, body: save.body}),
    ['127.0.0.1:' + state.port, ':' + state.port]), null, 'no address in the save');
  return save;
}

// The numbers of the commands go on after a load, so the game takes a step, a blow and an order at once.
async function commands(state, peer) {
  const {key} = native;
  const place = row => native.actor(row).X;
  const from = place(session.newest(peer));
  // The stash stands in the middle of the camp, and a run begins to the left of it, out of reach.
  await camp.move(state, peer, key.right, row => place(row) > StashWay, 'the way to the stash after the load');
  const before = session.newest(peer);
  for (const pressed of [true, false]) {
    await native.inject(state, peer, {action: 'click-world', x: 760, y: 454, pressed});
  }
  const blow = await native.receipt(state, peer, 'attack', before, 'a blow after the load');
  assert.equal(blow.runAction.status, 'Accepted', 'a blow after the load');
  const config = camp.content(state.root);
  await camp.withdraw(state, peer, 1);
  const Role = 'gatherer';
  const [{Id}] = camp.unassigned(session.newest(peer));
  const order = await camp.campAction(state, peer, 'camp-role', {Survivor: Id, From: 'unassigned', Role,
    Price: camp.rolePrice(config, Role)}, 'Accepted');
  return {from, to: place(session.newest(peer)), attack: blow.runAction.sequence, order: order.runAction.sequence};
}

async function goingOn(state) {
  const peer = await native.launch(state, 'solo');
  await network.startGame(peer, state, Date.now() + 15_000, {hosted: true});
  await session.seen(state, peer, row => row.ready && row.survivors?.World && elapsedOf(row) > PlayMs,
    'play as a host');
  const one = await saveNext(state, peer);
  assert(elapsedOf(one.done) > elapsedOf(one.before), 'the world goes on while the game saves');
  await native.endRun(state, peer);

  const alone = await loadChecked(state, peer, one, false);
  const done = await commands(state, peer);
  await playOn(state, peer);
  const two = await saveNext(state, peer);
  assert.equal(two.runId, one.runId, 'the same run');
  await native.endRun(state, peer);

  const hosted = await loadChecked(state, peer, two, true);
  await playOn(state, peer);
  const three = await saveNext(state, peer);
  await native.endRun(state, peer);

  const fresh = await session.restart(state, 'solo');
  const again = await loadChecked(state, fresh, two, false);
  await native.endRun(state, fresh);
  return {saves: [one, two, three].map(({header}) => header), done, loads: [alone, hosted, again].map(
    ({first, Row, Run}) => ({Row, Run, Elapsed: elapsedOf(first), Frame: first.frame}))};
}

// The wounded of the newest audit row, which tells the full health of a zombie.
const woundedOf = row => ({
  zombies: row.Zombies.filter(zombie => zombie.Health > 0 && zombie.Health < zombie.Maximum).map(({Id}) => Id),
  people: row.People.filter(person => person.Health > 0 && person.Health < FullHealth).map(({Id}) => Id)});

async function fifty(state, peer) {
  for (let step = 0; step < Steps; step++) await camp.step(state, peer, StepMs, 'the same step');
  return session.saveGame(state, peer);
}

/**
 * Takes the next step of the scene. The player goes to the nearest living zombie until somebody is hurt, and then home,
 * so the zombie comes to the warriors. They win unhurt, because their blows stop those of the zombies (specification
 * 17.15), so the player is the one who is struck. The time of the world stands between two steps, so a walk that waits
 * for it would not end.
 */
async function meet(state, peer, row) {
  const {X} = campaign.reading(peer).brief.Survivor;
  const [way = 0] = woundedOf(row).people.length ? [HomeX - X] : row.Zombies.filter(zombie => zombie.Health > 0)
    .map(zombie => zombie.X - X).sort((a, b) => Math.abs(a) - Math.abs(b));
  const code = Math.abs(way) <= BesideX ? null : way < 0 ? native.key.left : native.key.right;
  if (code) await camp.hold(state, peer, code, true);
  try { await camp.step(state, peer, StepMs * 5, 'until both sides have wounds'); }
  finally { if (code) await camp.hold(state, peer, code, false); }
}

async function battle(state) {
  const {peer} = await campaign.enterCampaign(state, 'solo', 'camp-siege');
  await session.holdTime(state, peer, true);
  try {
    await campaign.fightTo(state, peer, FightFromMs, Edges);
    let row = await campaign.freshAudit(state, peer);
    const ready = () => row.Waves.length && woundedOf(row).zombies.length && woundedOf(row).people.length
      && session.newest(peer).survivors.World.Bodies.length;
    while (!ready()) {
      assert(row.Elapsed < FightUntilMs, 'BATTLE_MOMENT no wounds at ' + row.Elapsed);
      await meet(state, peer, row);
      row = await campaign.freshAudit(state, peer);
    }
    const save = await session.saveGame(state, peer);
    const went = await fifty(state, peer);
    await native.endRun(state, peer);
    await session.openLoad(state, peer);
    const first = await session.loadRun(state, peer, {runId: save.runId, sequence: save.sequence});
    assert.equal(elapsedOf(first), save.body.run.Elapsed, 'the time stands after the load');
    const came = await fifty(state, peer);
    const wounded = woundedOf(row);
    assert.equal(sameBattle({saved: save.body, went: went.body, came: came.body, wounded, span: Steps * StepMs}), null,
      'both runs after the same steps');
    return {peer, first, wounded, sequence: save.sequence, Elapsed: save.body.run.Elapsed, Waves: row.Waves,
      zombies: save.body.run.World.Hostiles.length, corpses: save.body.run.Loot.Deaths.length};
  } finally {
    if (!peer.exit) await session.holdTime(state, peer, false);
  }
}

async function run(state) {
  const slice = await goingOn(state);
  const {peer, first, ...fight} = await battle(state);
  return native.evidence(state, id, [peer], {first, slice, battle: fight});
}

module.exports = {run, allowanceMs, resumed, sameBattle};
