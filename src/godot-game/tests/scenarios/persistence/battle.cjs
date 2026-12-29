'use strict';

// Save, leave, load and go on, and a battle that goes on from its saved moment.

const assert = require('node:assert/strict');
const {helpers: native} = require('../survivors-headless.cjs');
const session = require('../persistence-session.cjs');

const allowanceMs = 60_000;
const SaveAfterMs = 3000;
const LoadedWithinMs = 1000;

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

async function run(state) {
  const id = 'persistence.headless.battle';
  const {peer} = await native.enter(state, 'solo');
  await session.seen(state, peer, row => row.survivors?.World?.Elapsed > SaveAfterMs, 'three seconds of play');
  const save = await session.saveGame(state, peer);
  assert(elapsedOf(save.done) > elapsedOf(save.before), 'the world goes on while the game saves');
  await native.endRun(state, peer);
  await session.openLoad(state, peer);
  const first = await session.load(state, peer, save);
  assert.equal(resumed({save, first}), null, 'the first record of the loaded world');
  assert.equal(await session.roleOf(state, peer), 'Solo', 'Load solo opens no network');
  return native.evidence(state, id, [peer], {first, save: {header: save.header, sequence: save.sequence}});
}

module.exports = {run, allowanceMs, resumed};
