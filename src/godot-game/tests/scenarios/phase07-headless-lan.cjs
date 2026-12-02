'use strict';

// Phase 7 four-peer headless scenarios (07-27): one host and three guests with distinct profiles on one owned loopback
// port, the process set reused between cases. Races, a paid repair under damage and spectator denial run through
// production authority. After each race or purchase, the four peers' public camp collections are compared at one host
// elapsed time (the E164 multi-peer form). Four local processes supply network proof only: no physical mixed-OS LAN,
// save or late-join claim (AC-47).

const assert = require('node:assert/strict');
const native = require('./phase06-headless.cjs');
const solo = require('./phase07-headless.cjs');

const {key, current, wait, evidence, inject, receipt} = native.helpers;
const {enter, join, campAction, withdraw, activate, tap, money, sample, step, content, world, stream, convergence,
  elapsedOf, toMain, openCamp, campTab, closeCamp, press, standAt, openSite, closeSite, siteOrder, volley, shoot,
  header, eligibility, foodStock, siteX, tierOf, bowDamage, allWest, eventsOf, campContent, orderControl, rolePrice,
  recruitPrice, unassigned, person, site, settled} = solo.helpers;

const roles = ['host', 'guest-1', 'guest-2', 'guest-3'];
const sessionAllowanceMs = 120_000;
const resetAllowanceMs = 20_000;
// Recalibrated after 07-27 finding 4: 1.4 x the slower of two measured LAN runs (278e6f8c, 93a4dd06), rounded up to
// 10 000 ms with a 60 000 ms floor.
const caseAllowanceMs = {
  'phase07.headless.lan.races': 60_000,
  'phase07.headless.lan.orders': 70_000,
  'phase07.headless.lan.spectator': 60_000,
};

// Public World members that must never carry private state.
const privateMembers = /"(?:Stamp|StashMoney|Foods|ItemId|Quick)"/;

// One race: exactly one outcome in race.win, every other in race.lose, and carried money changing only on the
// winner, by exactly race.price. Anything else fails with CAMP_RACE <race>.
function judgeRace(race, outcomes, before, after) {
  const fail = detail => { throw new Error('CAMP_RACE ' + race.name + ' ' + detail); };
  const won = outcomes.filter(entry => race.win.includes(entry.status));
  if (won.length !== 1) fail(won.length + ' winners ' + JSON.stringify(outcomes));
  for (const entry of outcomes) {
    const change = after[entry.role] - before[entry.role];
    if (entry === won[0]) {
      if (change !== -race.price) fail('winner ' + entry.role + ' charged ' + -change + ' not ' + race.price);
    } else {
      if (!race.lose.includes(entry.status)) fail('loser ' + entry.role + ' status ' + entry.status);
      if (change !== 0) fail('loser ' + entry.role + ' charged ' + -change);
    }
  }
  return {race: race.name, winner: won[0].role, price: race.price,
    statuses: Object.fromEntries(outcomes.map(entry => [entry.role, entry.status])),
    carried: Object.fromEntries(outcomes.map(entry => [entry.role, [before[entry.role], after[entry.role]]]))};
}

// Runs per-role submissions together; each returns its own receipt record.
const concurrently = fns => Promise.all(fns.map(fn => fn()));

// The public camp collections of one frame, after the privacy check every judged frame passes.
function publicRow(row) {
  const {Elapsed, Clock, Sites, Portals, Plants, Wildlife, People, Guards, CampEvents} = row.phase06.World;
  assert(!privateMembers.test(JSON.stringify(row.phase06.World)), 'private member in the public world');
  return {frame: row.frame, camp: row.phase06.Views.camp ? true : false, phase06: {World: {Elapsed, Clock, Sites,
    Portals, Plants, Wildlife, People, Guards, CampEvents}}};
}

// Waits until every peer holds a frame at one common host Elapsed after now, then compares the public camp
// collections there (convergence throws CAMP_CONVERGENCE <member> on the first difference).
async function converge(state, peers, label) {
  const base = elapsedOf(current(peers[0]));
  const streams = peers.map(peer => stream(state, peer, current(peer), publicRow));
  try {
    let result = null;
    await wait(state, () => {
      for (const pull of streams) pull();
      const framesByRole = Object.fromEntries(peers.map((peer, index) => [peer.role, streams[index].rows
        .filter(row => elapsedOf(row) > base)]));
      if (Object.values(framesByRole).some(rows => !rows.length)) return null;
      try {
        result = convergence(framesByRole);
        return true;
      } catch (error) {
        if (/CAMP_CONVERGENCE Elapsed/.test(error.message)) return null;
        throw error;
      }
    }, 'convergence ' + label, 15_000);
    return {label, ...result};
  } finally {
    for (const pull of streams) pull.stop();
  }
}

// Hosts the fixture and joins three guests; every role then has one distinct PID, binding and control.
async function session(state, mode) {
  const {peer: host, first} = await enter(state, 'host', mode);
  const peers = [host];
  for (const role of roles.slice(1)) peers.push(await join(state, role));
  const all = await wait(state, () => {
    const rows = peers.map(current);
    return rows.every(row => row?.ready && row.phase06?.control && row.snapshot?.Participants.length === 4
      && row.snapshot.Participants.every(entry => entry.Ready)) && rows;
  }, 'four ready peers');
  assert.equal(new Set(peers.map(peer => peer.pid)).size, 4, 'four distinct PIDs');
  assert.equal(new Set(all.map(row => row.bindingId)).size, 4, 'four distinct bindings');
  assert.equal(new Set(all.map(row => row.phase06.control)).size, 4, 'four distinct controls');
  const identity = peers.map((peer, index) => ({role: peer.role, pid: peer.pid, binding: all[index].bindingId,
    control: all[index].phase06.control}));
  return {peers, first, identity, byRole: Object.fromEntries(peers.map(peer => [peer.role, peer]))};
}

const carried = peers => Object.fromEntries(peers.map(peer => [peer.role, money(current(peer))]));

// Waits for every listed peer's carried money to settle after its receipt frame.
async function settle(state, entries) {
  const after = {};
  for (const {peer, result} of entries) {
    after[peer.role] = money(await sample(state, peer, row => row.frame > result.frame + 2, peer.role + ' settled'));
  }
  return after;
}

async function races(state) {
  const {peers, identity, byRole} = await session(state, 'camp-works');
  const host = byRole.host;
  const config = content(state.root);
  const frames = stream(state, host, current(host), row => ({frame: row.frame, CampEvents: world(row).CampEvents}));
  const withdrawn = {};
  for (const peer of peers) {
    await toMain(state, peer);
    withdrawn[peer.role] = await withdraw(state, peer, 1);
  }
  const results = [];
  const convergences = [await converge(state, peers, 'after withdrawals')];
  // The host fills the fireside to one place below its limit.
  const recruits = [];
  for (let index = 0; index < 8; index++) {
    const camp = header(current(host));
    if (camp.Fireside >= camp.FiresideLimit - 1) break;
    recruits.push((await campAction(state, host, 'camp-recruit', {Price: recruitPrice(config)}, 'Accepted'))
      .runAction);
    await sample(state, host, row => header(row).Fireside === camp.Fireside + 1, 'fireside grows');
  }
  const filled = header(current(host));
  // Race 1: guest-1 and guest-2 press Recruit for the last fireside place.
  const [g1, g2, g3] = ['guest-1', 'guest-2', 'guest-3'].map(role => byRole[role]);
  for (const peer of [g1, g2]) {
    await openCamp(state, peer);
    await campTab(state, peer, 'People');
  }
  let before = carried([g1, g2]);
  const fireside = await concurrently([g1, g2].map(peer => () => press(state, peer, campContent + 'RecruitButton',
    'camp-recruit', peer.role + ' recruit')));
  let after = await settle(state, [g1, g2].map((peer, index) => ({peer, result: fireside[index].result})));
  results.push(judgeRace({name: 'fireside', win: ['Accepted'], lose: ['FiresideFull'], price: recruitPrice(config)},
    [g1, g2].map((peer, index) => ({role: peer.role, status: fireside[index].status})), before, after));
  convergences.push(await converge(state, peers, 'fireside'));
  // Race 2 (before any role change, so no assigned survivor's food upkeep moves stash meat, D-26): guest-3 holds meat
  // at Max while guest-2 sells three; the live clamp lowers guest-3's quantity, then both sell the rest together and
  // the stale one is refused.
  await toMain(state, g3);
  const meatPrice = config.food.food.find(entry => entry.itemRef === 'IT-10').salePrice;
  await openCamp(state, g3);
  await campTab(state, g3, 'Food');
  await activate(state, g3, campContent + 'Food_IT-10');
  await sample(state, g3, row => row.campWindow?.Food === 'IT-10', 'guest-3 meat selected');
  await activate(state, g3, campContent + 'QuantityMax');
  const stock = foodStock(current(g3), 'IT-10');
  const held = await sample(state, g3, row => row.campWindow?.Quantity === stock, 'guest-3 meat at Max');
  const heldSequence = held.runAction?.sequence ?? 0;
  const stashBefore = header(await sample(state, g2, row => typeof header(row)?.StashMoney === 'number', 'stash money'))
    .StashMoney;
  await campTab(state, g2, 'Food');
  await activate(state, g2, campContent + 'Food_IT-10');
  const chosen = await sample(state, g2, row => row.campWindow?.Food === 'IT-10' && row.campWindow.Quantity > 0,
    'guest-2 meat selected');
  let quantity = chosen.campWindow.Quantity;
  while (quantity < 3) {
    await activate(state, g2, campContent + 'QuantityIncrease');
    quantity += 1;
    await sample(state, g2, row => row.campWindow?.Quantity === quantity, 'guest-2 quantity ' + quantity);
  }
  const firstSale = await press(state, g2, campContent + 'SellButton', 'camp-sell', 'guest-2 sells three');
  assert.equal(firstSale.status, 'Accepted');
  const clamped = await sample(state, g3, row => row.campWindow?.Quantity === stock - 3, 'the live clamp');
  assert.equal(clamped.runAction?.sequence ?? 0, heldSequence, 'guest-3 submitted nothing');
  await activate(state, g2, campContent + 'QuantityMax');
  await sample(state, g2, row => row.campWindow?.Quantity === stock - 3, 'guest-2 meat at Max');
  before = carried([g2, g3]);
  const sale = await concurrently([g2, g3].map(peer => () => press(state, peer, campContent + 'SellButton',
    'camp-sell', peer.role + ' sells the rest')));
  after = await settle(state, [g2, g3].map((peer, index) => ({peer, result: sale[index].result})));
  results.push(judgeRace({name: 'stale-sale', win: ['Accepted'], lose: ['StaleQuote'], price: 0},
    [g2, g3].map((peer, index) => ({role: peer.role, status: sale[index].status})), before, after));
  const loser = [g2, g3][sale.findIndex(entry => entry.status !== 'Accepted')];
  const corrected = await sample(state, loser, row => row.campWindow?.Feedback === 'camp.food.stale'
    && foodStock(row, 'IT-10') === 0, 'the loser sees the stale copy and the current stock');
  const stashAfter = header(await sample(state, g2, row => foodStock(row, 'IT-10') === 0, 'stash after sales'))
    .StashMoney;
  const rest = sale.find(entry => entry.status === 'Accepted').before.campWindow.Quantity;
  assert.equal(quantity + rest, stock, 'all meat sold');
  assert.equal(stashAfter - stashBefore, (quantity + rest) * meatPrice, 'stash money rises by the sold meat');
  convergences.push(await converge(state, peers, 'stale sale'));
  // Race 3: host and guest-3 assign the same survivor at the main building.
  const target = await sample(state, host, row => unassigned(row).some(entry => entry.AtMainBuilding
    && !entry.ControllerSlot && eligibility(row, 'camp-role', entry.Id + '/gatherer')?.Status === 'Accepted'
    && eligibility(current(g3), 'camp-role', entry.Id + '/gatherer')?.Status === 'Accepted'),
  'one survivor both can assign');
  const survivor = unassigned(target).find(entry => entry.AtMainBuilding && !entry.ControllerSlot
    && eligibility(current(g3), 'camp-role', entry.Id + '/gatherer')?.Status === 'Accepted').Id;
  before = carried([host, g3]);
  const role = await concurrently([host, g3].map(peer => () => campAction(state, peer, 'camp-role',
    {Survivor: survivor, Role: 'gatherer', Price: rolePrice(config, 'gatherer')})));
  after = await settle(state, [host, g3].map((peer, index) => ({peer, result: role[index]})));
  results.push(judgeRace({name: 'role', win: ['Accepted'], lose: ['NotEligible'], price: rolePrice(config,
    'gatherer')}, [host, g3].map((peer, index) => ({role: peer.role, status: role[index].runAction.status})),
  before, after));
  convergences.push(await converge(state, peers, 'role'));
  // Race 4: host and guest-1 order right.wall.1 together from its site panel.
  for (const peer of [g1, g2, g3]) await closeCamp(state, peer);
  const wallId = 'right.wall.1';
  const wall = siteX(config, wallId);
  for (const peer of [host, g1]) {
    await standAt(state, peer, wall + 500, wall + 2500, peer.role + ' at ' + wallId);
    await openSite(state, peer, wallId);
    await settled(state, peer, peer.role + ' site panel');
  }
  before = carried([host, g1]);
  const order = await concurrently([host, g1].map(peer => () => press(state, peer, orderControl('camp-build'),
    'camp-build', peer.role + ' orders ' + wallId)));
  after = await settle(state, [host, g1].map((peer, index) => ({peer, result: order[index].result})));
  results.push(judgeRace({name: 'site', win: ['Accepted'], lose: ['OrderInProgress'],
    price: tierOf(config, 'wall-1').price}, [host, g1].map((peer, index) => ({role: peer.role,
    status: order[index].status})), before, after));
  convergences.push(await converge(state, peers, 'site'));
  for (const peer of [host, g1]) await closeSite(state, peer);
  frames();
  frames.stop();
  const ledgerRows = frames.rows;
  const counts = Object.fromEntries(['Recruited', 'JobAssigned', 'SaleProceeds', 'OrderAccepted']
    .map(kind => [kind, eventsOf(ledgerRows, kind).length]));
  assert.deepEqual(counts, {Recruited: recruits.length + 1, JobAssigned: 1, SaleProceeds: 2, OrderAccepted: 1},
    'one committed event per accepted request');
  return evidence(state, 'phase07.headless.lan.races', peers, {identity, withdrawn, recruits, filled, results,
    clamp: {stock, held: held.campWindow, clamped: clamped.campWindow}, corrected: corrected.campWindow,
    stash: [stashBefore, stashAfter], counts, convergences, steps: state.steps});
}

async function orders(state) {
  const {peers, identity, byRole} = await session(state, 'camp-works');
  const host = byRole.host;
  const [g1, g2, g3] = ['guest-1', 'guest-2', 'guest-3'].map(role => byRole[role]);
  const config = content(state.root);
  const wallId = 'right.wall.1';
  const wall = siteX(config, wallId);
  const tier = tierOf(config, 'wall-1');
  const damage = bowDamage(config);
  const frames = stream(state, host, current(host), row => ({frame: row.frame, Elapsed: world(row).Elapsed,
    CampEvents: world(row).CampEvents, Sites: world(row).Sites}));
  const openingPurses = peers.reduce((total, peer) => total + money(current(peer)), 0);
  await toMain(state, host);
  const openingStash = header(await sample(state, host, row => typeof header(row)?.StashMoney === 'number',
    'host at the main building')).StashMoney;
  const withdrawn = {};
  for (const peer of [g1, g2, g3]) {
    await toMain(state, peer);
    withdrawn[peer.role] = await withdraw(state, peer, 1);
  }
  const convergences = [];
  // guest-3 buys the wall; the host steps until it completes, and every peer sees the same frame.
  await standAt(state, g3, wall + 500, wall + 2500, 'guest-3 at ' + wallId);
  await openSite(state, g3, wallId);
  const opening3 = money(current(g3));
  const build = await press(state, g3, orderControl('camp-build'), 'camp-build', 'guest-3 builds');
  assert.equal(build.status, 'Accepted', 'guest-3 construction');
  const notice = await sample(state, g3, row => row.frame >= build.result.frame
    && (row.campWindow?.Feedback === 'camp.success.order' || !row.campWindow?.Site), 'guest-3 order settled');
  const charged = opening3 - money(await sample(state, g3, row => row.frame > build.result.frame + 2, 'charged'));
  assert.equal(charged, tier.price, 'guest-3 pays the construction price');
  assert.equal(notice.campWindow?.Site, wallId, 'GUEST_SITE_PANEL_CLOSED: a guest\'s site panel stays open with '
    + 'camp.success.order after its accepted order (its camp scope drops the site row before the public Frame row '
    + 'arrives, 07-27 finding 4)');
  await sample(state, host, row => site(row, wallId)?.Workers > 0, 'frame work starts', 60_000);
  convergences.push(await converge(state, peers, 'frame in progress'));
  await closeSite(state, g3);
  await standAt(state, g3, 18_000, 20_000, 'guest-3 west of the wall');
  const built = await solo.helpers.waitCamp(state, host, row => site(row, wallId)?.State === 'Completed',
    wallId + ' completed', {limitMs: 120_000});
  convergences.push(await converge(state, peers, 'wall completed'));
  const shots = await volley(state, host, wallId, 3, allWest(22_000), 'three shots');
  const damaged = await solo.helpers.waitCamp(state, host, row => site(row, wallId)?.Health === tier.maximumHealth
    - 3 * damage, 'wall damaged', {limitMs: 10_000});
  // guest-2 and guest-1 send camp-repair together and the host sends it from the main building (out of reach). A
  // panel press races badly with a wire request: the losing panel's priced button disappears with the accepted
  // order, so its press submits nothing; the race uses the wire request on both guests (the panel purchase is
  // covered by guest-3's construction above and the site race of the races row).
  for (const peer of [g1, g2]) await standAt(state, peer, 22_600, 23_400, peer.role + ' at ' + wallId);
  await sample(state, g2, row => eligibility(row, 'camp-repair', wallId)?.Status === 'Accepted', 'guest-2 repair row');
  await sample(state, g1, row => eligibility(row, 'camp-repair', wallId)?.Status === 'Accepted', 'guest-1 repair row');
  const before = carried([host, g1, g2]);
  const repair = await concurrently([g2, g1, host].map(peer => () => campAction(state, peer, 'camp-repair',
    {Site: wallId, Price: tier.repairFee})));
  const statuses = repair.map(entry => entry.runAction.status);
  const after = await settle(state, [{peer: g2, result: repair[0]}, {peer: g1, result: repair[1]},
    {peer: host, result: repair[2]}]);
  const race = judgeRace({name: 'repair', win: ['Accepted'], lose: ['OrderInProgress'], price: tier.repairFee},
    [{role: g2.role, status: statuses[0]}, {role: g1.role, status: statuses[1]}], before, after);
  assert.equal(statuses[2], 'OutOfReach', 'the host at the main building is out of reach');
  assert.equal(after.host, before.host, 'the out-of-reach host pays nothing');
  convergences.push(await converge(state, peers, 'repair accepted'));
  await closeSite(state, g2);
  // Three workers restore the 66 missing health in about 2 s, so the arrow is fired while the open order still
  // waits for its walking workers.
  const working = current(host);
  const mid = await volley(state, host, wallId, 1, allWest(wall - 250), 'mid-repair shot');
  convergences.push(await converge(state, peers, 'mid-repair arrow'));
  const closed = await solo.helpers.waitCamp(state, host, row => site(row, wallId)?.Order === null
    && site(row, wallId).Health === tier.maximumHealth, 'repair closed', {limitMs: 120_000});
  convergences.push(await converge(state, peers, 'repair closed'));
  frames();
  frames.stop();
  const rows = frames.rows;
  const series = rows.map(row => row.Sites.find(entry => entry.Id === wallId)).filter(entry => entry?.Order
    === 'Repair').map(entry => entry.Health);
  assert(series.some((value, index) => index > 0 && value < series[index - 1]), 'the mid-repair dip');
  const completions = eventsOf(rows.filter(row => row.frame >= working.frame), 'OrderCompleted', wallId);
  assert.equal(completions.length, 1, 'one OrderCompleted for the repair');
  // Every peer saw the same completion Id.
  for (const peer of peers) {
    await sample(state, peer, row => world(row).CampEvents.some(entry => entry.Id === completions[0].Id),
      peer.role + ' sees the completion');
  }
  // Money: every carried purse plus the stash equals the opening total minus the accepted prices.
  const finalStash = header(await sample(state, host, row => typeof header(row)?.StashMoney === 'number',
    'final stash')).StashMoney;
  const purses = peers.reduce((total, peer) => total + money(current(peer)), 0);
  assert.equal(finalStash + purses, openingStash + openingPurses - tier.price - tier.repairFee,
    'carried money plus stash money');
  return evidence(state, 'phase07.headless.lan.orders', peers, {identity, withdrawn, build: {status: build.status,
    notice: notice.campWindow,
    charged}, built: site(built, wallId), shots, damaged: site(damaged, wallId), race,
    host: statuses[2], mid, closed: site(closed, wallId), completion: completions[0], money: {openingStash,
      finalStash, purses}, convergences, steps: state.steps});
}

const corpseOf = (row, survivor) => world(row).Corpses.find(entry => entry.SurvivorId === survivor);
const xOf = (row, id) => world(row).Actors.find(entry => entry.Id === id)?.X;

async function spectator(state) {
  const {peers, identity, byRole} = await session(state, 'camp-breach');
  const host = byRole.host;
  const [g1, g2, g3] = ['guest-1', 'guest-2', 'guest-3'].map(role => byRole[role]);
  const config = content(state.root);
  const frames = stream(state, host, current(host), row => ({frame: row.frame, CampEvents: world(row).CampEvents}));
  await toMain(state, g2);
  const withdrawn = await withdraw(state, g2, 1);
  // guest-1 stands nearest the pair inside the main-building reach; every other player stays at X <= -2 u.
  for (const peer of [host, g3]) await standAt(state, peer, -4000, -2000, peer.role + ' west of the fire');
  await standAt(state, g1, 2000, 3500, 'guest-1 east of the fire');
  await openCamp(state, g1);
  const people = await campTab(state, g1, 'People');
  const victim = current(g1).phase06.control;
  const clear = row => {
    const x = xOf(row, victim);
    return x !== undefined && world(row).Actors.filter(entry => !entry.Hostile && entry.Id !== victim
      && !corpseOf(row, entry.Id)).every(entry => entry.X < x - 300);
  };
  const shots = [];
  while (!corpseOf(current(host), victim)) {
    assert(shots.length < 10, 'guest-1 dies within ten arrows');
    await solo.helpers.waitCamp(state, host, clear, 'nobody between the pair and guest-1', {limitMs: 30_000});
    shots.push((await shoot(state, host, victim)).runAction);
    await step(state, host, solo.NearStepMs, 'arrow flight');
    await step(state, host, solo.MeleeStepMs, 'bow interval');
  }
  const death = elapsedOf(await sample(state, host, row => corpseOf(row, victim), 'guest-1 corpse on the host'));
  // Within one host step of its death, guest-1 has no window, no camp scope and the spectator card.
  const seen = await sample(state, g1, row => corpseOf(row, victim), 'guest-1 sees its corpse');
  const closed = await sample(state, g1, row => !row.campWindow?.Open && !row.phase06.Views.camp
    && row.spectator?.Visible, 'guest-1 spectator without window or scope');
  assert(elapsedOf(closed) - elapsedOf(seen) <= solo.NearStepMs, 'closed within one host step of death');
  // E while dead opens nothing for at least 1 000 ms of host time.
  const tapped = current(g1);
  await tap(state, g1, key.interact);
  await step(state, host, solo.NearStepMs, 'dead E');
  await step(state, host, solo.MeleeStepMs, 'dead E settles');
  const later = await sample(state, g1, row => elapsedOf(row) >= elapsedOf(tapped) + 1000, 'guest-1 1 s later');
  const deadRows = stream(state, g1, tapped, row => row);
  deadRows();
  deadRows.stop();
  assert(deadRows.rows.every(row => !row.campWindow?.Open && !row.phase06.Views.camp), 'E while dead stays closed');
  // guest-2 recruits meanwhile, and every peer converges on the new People row.
  await openCamp(state, g2);
  await campTab(state, g2, 'People');
  const before = world(current(host)).People.map(entry => entry.Id);
  const recruit = await press(state, g2, campContent + 'RecruitButton', 'camp-recruit', 'guest-2 recruit');
  assert.equal(recruit.status, 'Accepted');
  const added = await sample(state, host, row => world(row).People.length === before.length + 1, 'the new survivor');
  const newcomer = world(added).People.find(entry => !before.includes(entry.Id)).Id;
  for (const peer of peers) {
    await sample(state, peer, row => world(row).People.some(entry => entry.Id === newcomer), peer.role + ' sees it');
  }
  const convergences = [await converge(state, peers, 'recruit while guest-1 is dead')];
  for (const peer of [host, g2, g3]) {
    assert(current(peer).phase06.Views.camp, peer.role + ' keeps its own camp scope');
  }
  // After Respawn, the window opens on Stash only through E at the main building.
  await sample(state, g1, row => row.spectator?.CanRespawn, 'respawn gate');
  await activate(state, g1, 'SpectatorCard/Respawn');
  const respawned = await sample(state, g1, row => row.phase06.control && row.phase06.control !== victim
    && !row.spectator?.Visible, 'guest-1 respawned');
  await toMain(state, g1);
  const ready = await sample(state, g1, row => row.campWindow?.AtMainBuilding === true, 'guest-1 at the main building');
  assert.equal(ready.campWindow.Open, false, 'the window stays closed until E');
  const reopened = await openCamp(state, g1);
  frames();
  frames.stop();
  assert.equal(eventsOf(frames.rows, 'Recruited').length, 1, 'one Recruited event');
  return evidence(state, 'phase07.headless.lan.spectator', peers, {identity, withdrawn, people: people.campWindow,
    victim, shots, death, closed: {frame: closed.frame, Elapsed: elapsedOf(closed), seen: elapsedOf(seen),
      campWindow: closed.campWindow}, dead: {from: elapsedOf(tapped), to: elapsedOf(later), frames:
      deadRows.rows.length}, recruit: {status: recruit.status, newcomer}, convergences,
    respawned: respawned.phase06.control, reopened: reopened.campWindow, steps: state.steps});
}

async function reset(state) {
  state.interleaved = [];
  for (const pull of state.streams ?? []) pull.stop();
  for (const role of [...roles.slice(1), 'host']) {
    const peer = state.peers.find(entry => entry.role === role);
    if (!peer) continue;
    for (let attempt = 0; ; attempt++) {
      const row = current(peer);
      if (!row?.ready && !row?.phase06) break;
      if (attempt >= 4) throw new Error('CAMP_RESET ' + role + ' did not return to the ordinary menu');
      await tap(state, peer, key.escape);
      try {
        await wait(state, () => !current(peer)?.ready && !current(peer)?.phase06, role + ' ordinary reset', 2000);
      } catch (error) {
        if (!/SUBJECT_TIMEOUT/.test(error.message)) throw error;
      }
    }
  }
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

module.exports = {
  open: native.open, reset, close: state => native.close(state), budgetMs,
  cases: solo.helpers.tracked({
    'phase07.headless.lan.races': races,
    'phase07.headless.lan.orders': orders,
    'phase07.headless.lan.spectator': spectator,
  }),
  caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs,
  helpers: {judgeRace, concurrently, converge, publicRow},
};
