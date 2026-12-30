'use strict';

// The fights of the group survivors.headless: real zombies of the fight fixtures, real buttons, and what the host
// answers and publishes. The numbers come from the content files of the game.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const {lines} = require('../../tools/lan-checks/rendered.cjs');

const config = name => JSON.parse(fs.readFileSync(path.join(__dirname, '../../game/content/config', name), 'utf8'));
const kinds = ['punch', 'thrust', 'swing', 'kick', 'arrow', 'spit'];
const HitRow = {heavy: 8, right: 16, stagger: 32, down: 64};
const bat = 'weapon.bat', knife = 'weapon.knife';

// The zombies of a world, read out of the columns of its chunks (core/projections/HostileProjections.cs).
function zombies(world) {
  return world.Hostiles.flatMap(chunk => {
    const cell = (column, index) => (chunk[column] ?? []).find(([at]) => at === index);
    return chunk.Ids.map((Id, index) => {
      const strike = cell('Strikes', index), hit = cell('Hits', index), fall = cell('Falls', index);
      const windUp = cell('WindUps', index);
      return {Id, X: chunk.X[index] * 10, StrikeAt: strike?.[1] ?? null,
        Hit: hit ? {At: hit[1], Kind: kinds[hit[2] % HitRow.heavy], Heavy: !!(hit[2] & HitRow.heavy),
          Side: hit[2] & HitRow.right ? 1 : -1, Effect: hit[2] & HitRow.down ? 'down' : hit[2] & HitRow.stagger
            ? 'stagger' : 'none', Push: hit[3], Number: hit[4]} : null,
        Fall: fall ? {At: fall[1], Until: fall[2], Side: fall[3]} : null,
        WindUp: windUp ? {At: windUp[1], LandsAt: windUp[2]} : null};
    });
  });
}
const zombie = (row, id) => zombies(row.survivors.World).find(entry => entry.Id === id);
const now = row => row.survivors.World.Elapsed;

// What a hit does to a body, by the rule of force and weight.
function impact(rules, force, weight, throws = true) {
  const margin = Math.max(0, force - weight);
  const {pushUnitsPerPoint, pushMaximumUnits, knockdownMargin} = rules.impact;
  return {Effect: throws && margin >= knockdownMargin ? 'down' : margin ? 'stagger' : 'none',
    Push: Math.round(Math.min(margin * pushUnitsPerPoint, pushMaximumUnits) * 10)};
}
const blow = (rules, id) => rules.attacks.find(entry => entry.attackId === id);
const kindOf = (rules, id) => rules.archetypes.find(entry => entry.archetypeId === id);
const effectOf = ({Kind, Heavy, Side, Effect, Push}) => ({Kind, Heavy, Side, Effect, Push});
const downTime = rules => (rules.impact.downSeconds + rules.impact.riseSeconds) * 1000;

// A step of the game takes a frame, so what is due shows a little later. A slow computer still has steps below this.
const StepMs = 150;
function onTime(at, due, label) {
  assert(at >= due && at < due + StepMs, label + ': ' + at + ' for ' + due);
}

// The frames from the first one that shows a hit. A request comes between two steps of the game, so a frame before it
// can have the same time.
const from = (rows, shows) => rows.slice(rows.findIndex(shows));
// The frames in which a blow was in the air and had not landed.
const winding = (rows, read) => rows.filter(row => read(row).WindUp && now(row) < read(row).WindUp.LandsAt);

// A press of the driver missed its moment, because the computer was busy. Such a round says nothing about the game.
class Late extends Error {}

// Plays a round until it was in time, at most three times. Each new round begins with a new run, so a late one leaves
// nothing behind. Every late round is named in the output and in the evidence; the last one fails the case.
const Rounds = 3;
async function rounds(state, leave, play) {
  for (let round = 1; ; round++) {
    try {
      return await play();
    } catch (error) {
      if (!(error instanceof Late)) throw error;
      noteLate(state, round, error.message);
      if (round === Rounds) throw error;
      await leave();
    }
  }
}
function noteLate(state, round, reason) {
  console.log('LATE ROUND ' + round + ' of ' + Rounds + ' in ' + state.case + ': ' + reason);
  (state.late ??= []).push({round, reason});
}

module.exports = helpers => {
  const {key, actor, enter, join, observe, inject, hold, tap, move, look, framesAfter, receipt, evidence, current,
    endRun, wait} = helpers;
  const combat = config('combat.json'), undead = config('zombies.json');
  const shambler = kindOf(undead, 'shambler'), brute = kindOf(undead, 'brute');
  const heavy = combat.impact.heavy, shove = combat.impact.shove;
  const points = {[key.left]: {x: 520, y: 454}, [key.right]: {x: 760, y: 454}};
  const complete = rows => rows.filter(row => row.survivors?.World);
  const again = (state, play) => rounds(state, () =>
    endRun(state, state.peers.find(({role}) => role === 'solo')), play);

  // Presses the button of a hand once: the left mouse button is the right hand.
  async function strike(state, peer, side, hand) {
    for (const pressed of [true, false])
      await inject(state, peer, {action: 'click-world', ...points[side], pressed,
        button: hand === 'right' ? 'left' : 'right'});
  }

  async function strikeHeavy(state, peer, side, hand) {
    await hold(state, peer, key.ctrl, true);
    try { await strike(state, peer, side, hand); }
    finally { await hold(state, peer, key.ctrl, false); }
  }

  // Waits until a zombie shows a hit that it did not show in the row before, and gives that row.
  const struck = (state, peer, before, id, label) => observe(state, peer, row => {
    const hit = zombie(row, id)?.Hit;
    return hit && hit.At > now(before);
  }, label);

  // The hidden health of the zombies. The game adds a row to the file when something changed: at once after a loss of
  // health, and within a second after a push alone. So the caller names what the row must already know.
  async function health(state, peer, known, label) {
    const file = path.join(peer.directory, 'campaign-audit.ndjson');
    const row = await wait(state, () => {
      const last = fs.existsSync(file) ? lines(file).at(-1) : null;
      return last && known(last) ? last : null;
    }, label);
    return Object.fromEntries(row.Zombies.map(entry => [entry.Id, entry.Health]));
  }
  const stands = (audit, id, x) => audit.Zombies.some(entry => entry.Id === id && Math.abs(entry.X - x) <= 10);

  // Walks to a side until a zombie is at most this far away, and stops.
  const approach = (state, peer, side, id, distance, label) => move(state, peer, side, row =>
    Math.abs(zombie(row, id).X - actor(row).X) <= distance, label);

  const zombieBlow = state => again(state, () => bruteBlow(state));

  async function bruteBlow(state) {
    const {peer, first} = await enter(state, 'solo', 'fight-brute');
    const id = 'zombie-000001', windUp = brute.windUpSeconds * 1000;
    assert(!zombie(first, id).WindUp && !zombie(first, id).StrikeAt, 'nobody is in reach at the start');
    const missed = await stepOut(state, peer, id, windUp);

    const before = current(peer);
    const frames = framesAfter(peer, before);
    await approach(state, peer, key.right, id, undead.common.unarmedReachUnits * 1000 - 100, 'back into the reach');
    const thrown = await observe(state, peer, row => frames().length > 0 && actor(row)?.Fall,
      'the fist of the brute throws the survivor down');
    const {Fall, Hit} = actor(thrown);
    const last = winding(complete(frames()), row => zombie(row, id)).at(-1);
    onTime(Fall.At, zombie(last, id).WindUp.LandsAt, 'the blow lands after its wind-up');
    assert.equal(zombie(last, id).WindUp.LandsAt - zombie(last, id).WindUp.At, windUp);
    assert.deepEqual(effectOf(Hit), {Kind: 'punch', Heavy: false, Side: 1,
      ...impact(combat, brute.unarmedForce, combat.impact.survivorWeight)});
    assert.equal(Fall.Until - Fall.At, downTime(combat));
    assert.equal(Fall.Side, 1);
    assert(actor(last).X - actor(thrown).X > Hit.Push * 100 - 100, 'the blow pushed the survivor');
    assert(thrown.hud.Health < last.hud.Health, 'the blow took health');

    // While it is down it answers no button. The key that is still held walks on as soon as it stands.
    await look(state, peer, key.left);
    await hold(state, peer, key.left, true);
    let refused, jumped, stood;
    try {
      const sent = current(peer);
      await strike(state, peer, key.right, 'right');
      refused = await receipt(state, peer, 'attack', sent, 'the strike of a survivor that is down');
      if (now(refused) >= Fall.Until) throw new Late('STRIKE_LATE ' + now(refused) + ' for ' + Fall.Until);
      assert.equal(refused.runAction.status, 'Rejected');
      await tap(state, peer, key.jump);
      jumped = await jumpGiven(state, peer, frames, refused);
      if (now(jumped) >= Fall.Until) throw new Late('JUMP_LATE ' + now(jumped) + ' for ' + Fall.Until);
      stood = await observe(state, peer, row => !actor(row).Fall && actor(row).X < actor(thrown).X - 200,
        'the survivor stands up and walks');
    } finally {
      await hold(state, peer, key.left, false);
    }
    const lying = complete(frames()).filter(row => now(row) >= Fall.At && now(row) < Fall.Until);
    assert(lying.length > 10 && lying.at(-1).frame >= jumped.frame && jumped.frame > refused.frame,
      'the fall has its frames, those after the strike and the jump too');
    for (const row of lying) {
      assert.deepEqual(actor(row).Fall, Fall, 'the fall shows until the survivor acts again');
      assert.deepEqual([actor(row).X, actor(row).Y], [actor(thrown).X, actor(thrown).Y], 'a body that is down stays');
      assert.equal(actor(row).StrikeAt, null, 'a body that is down does not strike');
    }
    return evidence(state, 'survivors.headless.zombie-blow', [peer], {first, missed, last, thrown, refused, jumped,
      stood});
  }

  // Gives a frame in which the host has seen the jump key: two frames after the first one that got the press.
  function jumpGiven(state, peer, frames, before) {
    return wait(state, () => {
      const rows = complete(frames());
      const got = rows.find(({frame, lastInput}) => frame > before.frame && lastInput?.key === key.jump);
      return got && rows.find(row => row.frame >= got.frame + 2);
    }, 'the jump key of a survivor that is down');
  }

  // Goes into the reach of a zombie, and out of it again while the blow is in the air.
  async function stepOut(state, peer, id, windUp) {
    const frames = framesAfter(peer, current(peer));
    const inside = await move(state, peer, key.right, row => zombie(row, id).WindUp, 'the zombie winds up its blow');
    const {At, LandsAt} = zombie(inside, id).WindUp;
    assert.equal(LandsAt - At, windUp, 'the time of its kind');
    const reach = undead.common.unarmedReachUnits * 1000;
    const left = row => zombie(row, id).X - actor(row).X > reach + 200;
    await move(state, peer, key.left, left, 'the survivor steps out of the reach');
    // The driver can look late, so the frames of the game tell when the survivor was out.
    const outside = complete(frames()).find(row => row.frame > inside.frame && left(row));
    if (now(outside) >= LandsAt) throw new Late('STEP_OUT_LATE ' + now(outside) + ' for ' + LandsAt);
    const after = await observe(state, peer, row => now(row) >= LandsAt + 300, 'the blow is over');
    const rows = complete(frames());
    assert(rows.some(row => now(row) >= LandsAt && zombie(row, id).WindUp?.LandsAt === LandsAt),
      'the blow landed and was not cancelled');
    for (const row of rows) assert(!actor(row).Hit && row.hud.Health === rows[0].hud.Health, 'the blow missed');
    return {inside, outside, after};
  }

  async function weapons(state) {
    const {peer, first} = await enter(state, 'solo', 'fight-group');
    const [near, lone] = ['zombie-000001', 'zombie-000005'];
    await strike(state, peer, key.right, 'right');
    const swung = await struck(state, peer, first, near, 'the bat hits the nearest shambler');
    const pushed = impact(combat, blow(combat, bat).force, shambler.weight);
    assert.deepEqual(pushed, {Effect: 'stagger', Push: 8}, 'the numbers of a bat and a shambler');
    assert.deepEqual(effectOf(zombie(swung, near).Hit), {Kind: 'swing', Heavy: false, Side: -1, ...pushed});
    assert.equal(zombie(swung, near).X - zombie(first, near).X, pushed.Push * 100);
    assert(zombies(swung.survivors.World).every(entry => entry.Id === near || !entry.Hit), 'one swing hits one body');
    const left = await health(state, peer, row => stands(row, near, zombie(swung, near).X), 'the health after the bat');
    assert.equal(left[near], shambler.health - blow(combat, bat).damage);

    const reach = blow(combat, knife).reachUnits * 1000;
    const close = await approach(state, peer, key.left, lone, reach - 100, 'the lone shambler is in reach of the knife');
    await strike(state, peer, key.left, 'left');
    const stabbed = await struck(state, peer, close, lone, 'the knife hits the shambler');
    assert.deepEqual(effectOf(zombie(stabbed, lone).Hit), {Kind: 'thrust', Heavy: false, Side: 1, Effect: 'none', Push: 0});
    assert.equal(zombie(stabbed, lone).X, zombie(first, lone).X, 'a knife moves nobody');
    const cut = await health(state, peer, row => row.Zombies.some(entry => entry.Id === lone
      && entry.Health < shambler.health), 'the health after the knife');
    assert.equal(cut[lone], shambler.health - blow(combat, knife).damage);
    return evidence(state, 'survivors.headless.weapon-force', [peer], {first, swung, left, close, stabbed, cut});
  }

  // The stamina that the first frame with a new strike lacks. Before it the survivor was rested.
  function spent(rows, since) {
    const index = rows.findIndex(row => actor(row).StrikeAt >= since && actor(row).StrikeAt !== null);
    assert(index > 0 && rows[index - 1].hud.Stamina === 100, 'the survivor was rested');
    return {row: rows[index], cost: 100 - rows[index].hud.Stamina};
  }

  async function heavyBlow(state) {
    const {peer, first} = await enter(state, 'solo', 'fight-group');
    const id = 'zombie-000002';
    const normal = framesAfter(peer, first);
    await strike(state, peer, key.right, 'right');
    await struck(state, peer, first, 'zombie-000001', 'a normal blow');
    const usual = spent([first, ...complete(normal())], now(first)).cost;
    const rested = await observe(state, peer, row => row.hud.Stamina === 100 && actor(row).StrikeAt === null,
      'the survivor has its breath back');

    const frames = framesAfter(peer, rested);
    await strikeHeavy(state, peer, key.right, 'right');
    const landed = await struck(state, peer, rested, id, 'the heavy blow lands');
    const rows = [rested, ...complete(frames())];
    const {row: begun, cost} = spent(rows, now(rested));
    const {WindUp, StrikeHeavy, StrikeAt} = actor(begun);
    assert.deepEqual([WindUp.Hand, WindUp.At, WindUp.LandsAt - WindUp.At, StrikeHeavy],
      ['right', StrikeAt, heavy.windUpSeconds * 1000, true]);
    assert(Math.abs(cost - usual * heavy.staminaFactor) < 0.02, 'paid at once: ' + cost + ' against ' + usual);
    const before = rows.filter(row => now(row) >= WindUp.At && now(row) < WindUp.LandsAt);
    assert(before.length > 5 && before.every(row => !zombie(row, id).Hit), 'nobody is hit before the blow lands');
    const {Hit, Fall} = zombie(landed, id);
    onTime(Hit.At, WindUp.LandsAt, 'the heavy blow lands after its wind-up');
    const thrown = impact(combat, blow(combat, bat).force * heavy.forceFactor, shambler.weight);
    assert.deepEqual(thrown, {Effect: 'down', Push: 20}, 'the numbers of a heavy bat and a shambler');
    assert.deepEqual(effectOf(Hit), {Kind: 'swing', Heavy: true, Side: -1, ...thrown});
    assert.deepEqual([Fall.At, Fall.Until - Fall.At, Fall.Side], [Hit.At, downTime(combat), -1]);
    const left = await health(state, peer, row => row.Zombies.some(entry => entry.Id === id
      && entry.Health < shambler.health), 'the health after the heavy blow');
    assert.equal(left[id], shambler.health - blow(combat, bat).damage * heavy.damageFactor);
    await endRun(state, peer);
    const cancelled = await again(state, () => cancelledBlow(state));
    return evidence(state, 'survivors.headless.heavy-blow', [peer], {first, usual, rested, begun, cost, landed, left,
      cancelled});
  }

  // The club of a shambler makes the survivor stagger while its own heavy blow is in the air. The bat reaches farther
  // than the club, so a blow that was not cancelled would hit. The club pushes the survivor out of its own reach, so the
  // shambler strikes only once in a run.
  async function cancelledBlow(state) {
    const {peer} = await enter(state, 'solo', 'fight-club');
    const id = 'zombie-000001';
    let frames, start;
    await hold(state, peer, key.ctrl, true);
    try {
      await approach(state, peer, key.right, id, blow(combat, 'weapon.club').reachUnits * 1000 - 50,
        'the reach of the club');
      // Begun this late, the heavy blow lands after the one of the shambler, whose wind-up is only a little longer.
      const gap = (shambler.windUpSeconds - heavy.windUpSeconds) * 1000;
      const age = row => now(row) - zombie(row, id).WindUp?.At;
      start = await observe(state, peer, row => actor(row).Hit || age(row) >= gap + 10, 'the shambler begins a blow');
      if (actor(start).Hit || age(start) >= gap + 150)
        throw new Late('CLUB_SEEN_LATE ' + (actor(start).Hit ? 'after its landing' : age(start) + ' ms old'));
      frames = framesAfter(peer, start);
      await strike(state, peer, key.right, 'right');
    } finally {
      await hold(state, peer, key.ctrl, false);
    }
    const club = zombie(start, id).WindUp;
    const answer = await receipt(state, peer, 'attack', start, 'the answer to the heavy blow', {frames});
    if (now(answer) >= club.LandsAt) throw new Late('HEAVY_LATE ' + now(answer) + ' for ' + club.LandsAt);
    assert.equal(answer.runAction.status, 'Accepted');
    const hit = await observe(state, peer, row => actor(row).Hit?.At > now(start) || zombie(row, id).Hit,
      'the club hits the survivor');
    const rows = complete(frames());
    const winds = rows.filter(row => actor(row).WindUp);
    assert(winds.length > 0, 'the heavy blow was in the air');
    const {LandsAt} = actor(winds[0]).WindUp;
    // One long step of the game can take in the landing of both blows, and then their order proves nothing.
    const before = rows.filter(row => now(row) < club.LandsAt).at(-1), after = rows[rows.indexOf(before) + 1];
    if (now(after) >= LandsAt) throw new Late('STEP_LONG ' + now(before) + ' to ' + now(after) + ' over both landings');
    assert(actor(hit).Hit?.At < LandsAt, 'CLUB_LATE ' + actor(hit).Hit?.At + ' for ' + LandsAt);
    assert.deepEqual(effectOf(actor(hit).Hit), {Kind: 'swing', Heavy: false, Side: 1,
      ...impact(combat, blow(combat, 'weapon.club').force, combat.impact.survivorWeight)});
    const over = await observe(state, peer, row => now(row) >= LandsAt + 200, 'the time of the landing is over');
    for (const row of from(complete(frames()), entry => actor(entry).Hit?.At === actor(hit).Hit.At)) {
      assert(!actor(row).WindUp && !row.survivors.Views.status.Header.Hud.HeavyLands, 'a stagger ends the heavy blow');
      assert(!zombie(row, id).Hit, 'a cancelled blow hits nobody');
    }
    return {start, answer, begun: winds[0], hit, after: over};
  }

  async function kick(state) {
    const {peer, first} = await enter(state, 'solo', 'fight-group');
    const group = [1, 2, 3, 4].map(number => 'zombie-00000' + number);
    await look(state, peer, key.right);
    const {row: kicked, again} = await kickTwice(state, peer, group);
    const pushed = impact(combat, shove.force, shambler.weight, false);
    assert.deepEqual(pushed, {Effect: 'stagger', Push: 12}, 'the numbers of a kick and a shambler');
    const hits = group.filter(id => zombie(kicked, id).Hit);
    assert.deepEqual(hits, group.slice(0, shove.targets), 'a kick reaches three bodies');
    for (const id of hits) {
      assert.deepEqual(effectOf(zombie(kicked, id).Hit), {Kind: 'kick', Heavy: false, Side: -1, ...pushed});
      assert.equal(zombie(kicked, id).X - zombie(first, id).X, pushed.Push * 100);
    }
    const {ShoveAt, ShoveReady} = kicked.survivors.Views.status.Header.Hud;
    assert.equal(actor(kicked).ShoveAt, ShoveAt);
    assert.equal(ShoveReady - ShoveAt, shove.intervalSeconds * 1000);
    assert(kicked.hud.Stamina < first.hud.Stamina && !actor(kicked).StrikeAt, 'a kick costs breath and is no strike');
    const left = await health(state, peer, row => hits.every(id => stands(row, id, zombie(kicked, id).X)),
      'the health after the kick');
    assert(group.every(id => left[id] === shambler.health), 'a kick takes no health: ' + JSON.stringify(left));

    // The wait of the kick is its own and ends.
    const ready = await observe(state, peer, row => actor(row).ShoveAt === null, 'the wait of the kick is over');
    await tap(state, peer, key.shove);
    const second = await struck(state, peer, ready, group[3], 'the next kick reaches the fourth body');
    const broken = await interrupted(state, peer);
    return evidence(state, 'survivors.headless.shove', [peer], {first, kicked, again, left, second, broken});
  }

  // The second press comes while the first kick still waits.
  async function kickTwice(state, peer, group) {
    const before = current(peer);
    await tap(state, peer, key.shove);
    const accepted = await receipt(state, peer, 'shove', before, 'the answer to the kick');
    assert.equal(accepted.runAction.status, 'Accepted');
    const row = await struck(state, peer, before, group[0], 'the kick hits');
    await tap(state, peer, key.shove);
    const again = await receipt(state, peer, 'shove', accepted, 'the answer to a second kick');
    assert.equal(again.runAction.status, 'Cooldown');
    return {row, again};
  }

  // Kicks the lone shambler while its blow is in the air. A kick that came after the landing is tried again.
  async function interrupted(state, peer) {
    const id = 'zombie-000005';
    for (let round = 1; round <= Rounds; round++) {
      const frames = framesAfter(peer, current(peer));
      await approach(state, peer, key.left, id, undead.common.unarmedReachUnits * 1000 - 50, 'the lone shambler');
      const start = await observe(state, peer, row => frames().length > 0 && zombie(row, id).WindUp
        && now(row) - zombie(row, id).WindUp.At < 150 && actor(row).ShoveAt === null, 'the shambler begins a blow');
      const {At, LandsAt} = zombie(start, id).WindUp;
      await tap(state, peer, key.shove);
      const hit = await struck(state, peer, start, id, 'the kick hits the lone shambler');
      if (zombie(hit, id).Hit.At >= LandsAt) {
        noteLate(state, round, 'KICK_LATE ' + zombie(hit, id).Hit.At + ' for ' + LandsAt);
        continue;
      }
      const after = await observe(state, peer, row => now(row) >= LandsAt + 200, 'the time of the landing is over');
      const rows = from(complete(frames()), row => zombie(row, id).Hit?.At === zombie(hit, id).Hit.At);
      assert(rows.some(row => zombie(row, id).StrikeAt === At), 'the interval of the broken blow still runs');
      for (const row of rows) {
        assert(!(zombie(row, id).WindUp?.At === At), 'the kick breaks the blow');
        assert(!(actor(row).Hit?.At > now(start)), 'a broken blow hits nobody');
      }
      return {start, hit, after};
    }
    throw new Error('KICK_LATE every kick came after the landing');
  }

  // A guest fights with the same buttons. It and the host see the same fight.
  async function lanFight(state) {
    const {peer: host} = await enter(state, 'host', 'fight-group');
    const guest = await join(state, 'guest-1');
    const peers = [host, guest];
    const first = await observe(state, guest, row => actor(row) && zombies(row.survivors.World).length === 5,
      'the guest sees the zombies');
    const id = actor(first).Id;
    assert.notEqual(id, current(host).survivors.control);
    const frames = peers.map(peer => framesAfter(peer, current(peer)));
    const target = 'zombie-000001';
    await strikeHeavy(state, guest, key.right, 'right');
    const blowSeen = await Promise.all(peers.map(peer => struck(state, peer, first, target, 'the heavy blow of the guest')));
    const air = frames.map((read, index) => {
      const row = complete(read()).find(entry => actor(entry, id)?.WindUp);
      assert(row, peers[index].role + ' sees the wind-up of the guest');
      return row;
    });
    assert.deepEqual(actor(air[0], id).WindUp, actor(air[1], id).WindUp);
    // The private view of a guest comes on its own, a few frames after the world.
    const hud = complete(frames[1]()).map(row => row.survivors.Views.status.Header.Hud).find(row => row.HeavyHand);
    assert.deepEqual([hud?.HeavyHand, hud?.HeavyLands], ['right', actor(air[1], id).WindUp.LandsAt],
      'the own HUD of the guest');
    const [hostHit, guestHit] = blowSeen.map(row => zombie(row, target));
    assert.deepEqual([guestHit.Hit, guestHit.Fall], [hostHit.Hit, hostHit.Fall]);
    assert.deepEqual([guestHit.Hit.Heavy, guestHit.Hit.Effect], [true, 'down']);
    onTime(guestHit.Hit.At, actor(air[1], id).WindUp.LandsAt, 'the heavy blow of the guest');

    const before = current(guest), hostBefore = current(host);
    await tap(state, guest, key.shove);
    const answer = await receipt(state, guest, 'shove', before, 'the answer to the kick of the guest');
    assert.equal(answer.runAction.status, 'Accepted');
    const kicked = await Promise.all([[host, hostBefore], [guest, before]].map(([peer, row]) =>
      struck(state, peer, row, 'zombie-000002', 'the kick of the guest')));
    const read = row => ['zombie-000002', 'zombie-000003', 'zombie-000004'].map(name => zombie(row, name).Hit);
    assert.deepEqual(read(kicked[1]), read(kicked[0]));
    assert(read(kicked[1]).every(hit => hit.Kind === 'kick' && hit.Effect === 'stagger' && hit.Push === 12));
    assert.equal(actor(kicked[0], id).ShoveAt, actor(kicked[1], id).ShoveAt);
    for (const peer of [guest, host]) await endRun(state, peer);
    return evidence(state, 'survivors.headless.lan-fight', peers, {first, air, hud, blowSeen, answer, kicked});
  }

  return {
    'survivors.headless.zombie-blow': zombieBlow,
    'survivors.headless.weapon-force': weapons,
    'survivors.headless.heavy-blow': heavyBlow,
    'survivors.headless.shove': kick,
    'survivors.headless.lan-fight': lanFight,
  };
};
Object.assign(module.exports, {zombies, zombie, impact, effectOf, Late, rounds});
