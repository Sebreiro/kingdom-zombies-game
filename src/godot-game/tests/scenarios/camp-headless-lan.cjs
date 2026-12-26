'use strict';

// Phase 7 two-peer headless scenarios (07-27; D-27 since 07-29): one host and one guest with distinct profiles on one
// owned loopback port, the process set reused between cases. Races, a paid repair under damage and spectator denial
// run through production authority. After each race or purchase, both peers' public camp collections are compared at
// one host elapsed time (the E164 two-participant form). Four-player forms are Phase 11's (D-27, D-45; no Phase 7 credit).
// Two local processes supply network proof only: no physical mixed-OS LAN, save or late-join claim (AC-47).

const assert = require('node:assert/strict');
const native = require('./survivors-headless.cjs');
const solo = require('./camp-headless.cjs');

const {key, current, wait, evidence, inject, receipt, endRun} = native.helpers;
const {enter, join, campAction, withdraw, activate, tap, money, sample, step, content, world, stream, convergence,
  elapsedOf, toMain, openCamp, campTab, closeCamp, press, standAt, openSite, closeSite, siteOrder, volley, shoot,
  header, eligibility, foodStock, siteX, tierOf, bowDamage, allWest, eventsOf, campContent, orderControl, rolePrice,
  recruitPrice, unassigned, person, site, settled, crew, hammerOf, holds, recruitPress, waitCamp} = solo.helpers;

const roles = ['host', 'guest-1'];
const sessionAllowanceMs = 120_000;
const resetAllowanceMs = 20_000;
// Recalibrated for a host and one guest (07-29, D-27): 1.4 x the slower of two measured LAN runs (6e1e755a, 1026ba1c),
// rounded up to 10 000 ms with a 60 000 ms floor. Row 37 of 261223-m4l measured `orders` again: 49.3 s, with the
// new worker job in it.
const caseAllowanceMs = {
  'camp.headless.lan.races': 60_000,
  'camp.headless.lan.orders': 70_000,
  'camp.headless.lan.spectator': 60_000,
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
  const {Elapsed, Clock, Outcome, Explored, Portals, Rallies, Sites, Plants, Wildlife, People, Guards, CampEvents,
    Works} = row.survivors.World;
  assert(!privateMembers.test(JSON.stringify(row.survivors.World)), 'private member in the public world');
  return {frame: row.frame, camp: row.survivors.Views.camp ? true : false, survivors: {World: {Elapsed, Clock,
    Outcome, Explored, Portals, Rallies, Sites, Plants, Wildlife, People, Guards, CampEvents, Works}}};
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

// Hosts the fixture and joins one guest; every role then has one distinct PID, binding and control.
async function session(state, mode) {
  const {peer: host, first} = await enter(state, 'host', mode);
  const peers = [host];
  for (const role of roles.slice(1)) peers.push(await join(state, role));
  const all = await wait(state, () => {
    const rows = peers.map(current);
    return rows.every(row => row?.ready && row.survivors?.control && row.snapshot?.Participants.length === roles.length
      && row.snapshot.Participants.every(entry => entry.Ready)) && rows;
  }, 'two ready peers');
  assert.equal(new Set(peers.map(peer => peer.pid)).size, roles.length, 'two distinct PIDs');
  assert.equal(new Set(all.map(row => row.bindingId)).size, roles.length, 'two distinct bindings');
  assert.equal(new Set(all.map(row => row.survivors.control)).size, roles.length, 'two distinct controls');
  const identity = peers.map((peer, index) => ({role: peer.role, pid: peer.pid, binding: all[index].bindingId,
    control: all[index].survivors.control}));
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
  const g1 = byRole['guest-1'];
  for (const peer of [host, g1]) await openCamp(state, peer);
  // Race 1 (before any job change, so no assigned survivor's food upkeep moves stash meat, D-26): guest-1 holds meat
  // at Max while the host sells three; the live clamp lowers guest-1's quantity, then both send the sale of the rest
  // over the wire together (1E-WR-02) and the stale one is refused with StaleQuote. Every racer sends the wire
  // request: a panel press races badly, because the host's local commit can disable the button of guest-1 before its
  // press is processed, which submits nothing; the panel purchases are covered by camp.headless.sales.
  const meatPrice = config.food.food.find(entry => entry.itemRef === 'IT-10').salePrice;
  await campTab(state, g1, 'Food');
  await activate(state, g1, campContent + 'Food_IT-10');
  await sample(state, g1, row => row.campWindow?.Food === 'IT-10', 'guest-1 meat selected');
  await activate(state, g1, campContent + 'QuantityMax');
  const stock = foodStock(current(g1), 'IT-10');
  const held = await sample(state, g1, row => row.campWindow?.Quantity === stock, 'guest-1 meat at Max');
  const heldSequence = held.runAction?.sequence ?? 0;
  const stashBefore = header(await sample(state, host, row => typeof header(row)?.StashMoney === 'number',
    'stash money')).StashMoney;
  await campTab(state, host, 'Food');
  await activate(state, host, campContent + 'Food_IT-10');
  const chosen = await sample(state, host, row => row.campWindow?.Food === 'IT-10' && row.campWindow.Quantity > 0,
    'host meat selected');
  let quantity = chosen.campWindow.Quantity;
  while (quantity < 3) {
    await activate(state, host, campContent + 'QuantityIncrease');
    quantity += 1;
    await sample(state, host, row => row.campWindow?.Quantity === quantity, 'host quantity ' + quantity);
  }
  const firstSale = await press(state, host, campContent + 'SellButton', 'camp-sell', 'host sells three');
  assert.equal(firstSale.status, 'Accepted');
  const clamped = await sample(state, g1, row => row.campWindow?.Quantity === stock - 3, 'the live clamp');
  assert.equal(clamped.runAction?.sequence ?? 0, heldSequence, 'guest-1 submitted nothing');
  await activate(state, host, campContent + 'QuantityMax');
  await sample(state, host, row => row.campWindow?.Quantity === stock - 3, 'host meat at Max');
  let before = carried([host, g1]);
  const rest = stock - 3;
  const sale = await concurrently([host, g1].map(peer => () => campAction(state, peer, 'camp-sell',
    {Food: 'IT-10', Quantity: rest, UnitPrice: meatPrice})));
  let after = await settle(state, [host, g1].map((peer, index) => ({peer, result: sale[index]})));
  results.push(judgeRace({name: 'stale-sale', win: ['Accepted'], lose: ['StaleQuote'], price: 0},
    [host, g1].map((peer, index) => ({role: peer.role, status: sale[index].runAction.status})), before, after));
  const loser = [host, g1][sale.findIndex(entry => entry.runAction.status !== 'Accepted')];
  const corrected = await sample(state, loser, row => foodStock(row, 'IT-10') === 0,
    'the loser sees the current stock');
  const stashAfter = header(await sample(state, host, row => foodStock(row, 'IT-10') === 0, 'stash after sales'))
    .StashMoney;
  // The stash money observes every sold unit: the host's three, then the winner's rest (07-29 2R2-IN-04).
  assert.equal(stashAfter - stashBefore, stock * meatPrice, 'stash money rises by all the sold meat');
  convergences.push(await converge(state, peers, 'stale sale'));
  // Race 2: host and guest-1 give the worker job to the same unemployed survivor.
  const accepts = (row, id) => eligibility(row, 'camp-role', id + '/worker')?.Status === 'Accepted';
  const target = await sample(state, host, row => unassigned(row).some(entry => accepts(row, entry.Id)
    && accepts(current(g1), entry.Id)), 'one survivor both can assign');
  const survivor = unassigned(target).find(entry => accepts(target, entry.Id) && accepts(current(g1), entry.Id)).Id;
  before = carried([host, g1]);
  const role = await concurrently([host, g1].map(peer => () => campAction(state, peer, 'camp-role',
    {Survivor: survivor, From: 'unassigned', Role: 'worker', Price: rolePrice(config, 'worker')})));
  after = await settle(state, [host, g1].map((peer, index) => ({peer, result: role[index]})));
  results.push(judgeRace({name: 'role', win: ['Accepted'], lose: ['JobChanged'], price: rolePrice(config,
    'worker')}, [host, g1].map((peer, index) => ({role: peer.role, status: role[index].runAction.status})),
  before, after));
  convergences.push(await converge(state, peers, 'role'));
  // A new camp is full. The host adds two workers to the one of the race, and the three upgrade the main building,
  // which gives two more places. The host then takes one, so one place is left.
  const helpers = await crew(state, host, config, config.jobs.work.maximumWorkers - 1);
  await waitCamp(state, host, row => holds(row, survivor, hammerOf(config)), 'the worker of the race holds a hammer',
    {limitMs: 60_000});
  const full = header(current(host));
  assert.equal(full.Population, full.PopulationCap, 'a new camp is full');
  const main2 = tierOf(config, 'main-2');
  await campAction(state, host, 'camp-upgrade', {Site: 'main', Price: main2.price}, 'Accepted');
  await waitCamp(state, host, row => site(row, 'main')?.Tier === 2 && header(row)?.PopulationCap === main2.places,
    'main tier 2', {limitMs: 180_000});
  const recruits = [];
  while (header(current(host)).Population < main2.places - 1) {
    const {Population} = header(current(host));
    recruits.push((await campAction(state, host, 'camp-recruit', {Price: recruitPrice(config)}, 'Accepted'))
      .runAction);
    await sample(state, host, row => header(row)?.Population === Population + 1, 'the population grows');
  }
  for (const peer of [host, g1]) {
    await sample(state, peer, row => header(row)?.PopulationCap === main2.places
      && header(row).Population === main2.places - 1, peer.role + ' sees one free place');
  }
  const filled = header(current(host));
  convergences.push(await converge(state, peers, 'one free place'));
  // Race 3: the host and guest-1 recruit for the last free place.
  before = carried([host, g1]);
  const places = await concurrently([host, g1].map(peer => () => campAction(state, peer, 'camp-recruit',
    {Price: recruitPrice(config)})));
  after = await settle(state, [host, g1].map((peer, index) => ({peer, result: places[index]})));
  results.push(judgeRace({name: 'places', win: ['Accepted'], lose: ['PopulationLimit'], price: recruitPrice(config)},
    [host, g1].map((peer, index) => ({role: peer.role, status: places[index].runAction.status})), before, after));
  convergences.push(await converge(state, peers, 'places'));
  // Race 4: host and guest-1 order right.wall.1 together, each standing at the wall with its site panel open; both
  // send the wire request (1E-WR-02: the accepted order removes the losing panel's priced button).
  for (const peer of [host, g1]) await closeCamp(state, peer);
  const wallId = 'right.wall.1';
  const wall = siteX(config, wallId);
  for (const peer of [host, g1]) {
    await standAt(state, peer, wall + 500, wall + 2500, peer.role + ' at ' + wallId);
    await openSite(state, peer, wallId);
    await settled(state, peer, peer.role + ' site panel');
  }
  before = carried([host, g1]);
  const order = await concurrently([host, g1].map(peer => () => campAction(state, peer, 'camp-build',
    {Site: wallId, Price: tierOf(config, 'wall-1').price})));
  after = await settle(state, [host, g1].map((peer, index) => ({peer, result: order[index]})));
  results.push(judgeRace({name: 'site', win: ['Accepted'], lose: ['OrderInProgress'],
    price: tierOf(config, 'wall-1').price}, [host, g1].map((peer, index) => ({role: peer.role,
    status: order[index].runAction.status})), before, after));
  convergences.push(await converge(state, peers, 'site'));
  for (const peer of [host, g1]) await closeSite(state, peer);
  frames();
  frames.stop();
  const ledgerRows = frames.rows;
  const counts = Object.fromEntries(['Recruited', 'JobAssigned', 'SaleProceeds', 'OrderAccepted']
    .map(kind => [kind, eventsOf(ledgerRows, kind).length]));
  assert.deepEqual(counts, {Recruited: recruits.length + 1, JobAssigned: helpers.length + 1, SaleProceeds: 2,
    OrderAccepted: 2}, 'one committed event per accepted request');
  return evidence(state, 'camp.headless.lan.races', peers, {identity, withdrawn, helpers, recruits, full, filled,
    results, clamp: {stock, held: held.campWindow, clamped: clamped.campWindow}, corrected: corrected.campWindow,
    stash: [stashBefore, stashAfter], counts, convergences, steps: state.steps});
}

async function orders(state) {
  const {peers, identity, byRole} = await session(state, 'camp-works');
  const host = byRole.host;
  const g1 = byRole['guest-1'];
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
  for (const peer of [host, g1]) {
    await toMain(state, peer);
    withdrawn[peer.role] = await withdraw(state, peer, 1);
  }
  // The host pays three workers, who fetch their hammers before the first order.
  const workers = await crew(state, host, config);
  const wages = workers.length * rolePrice(config, 'worker');
  const convergences = [];
  // guest-1 buys the wall; the host steps until it completes, and both peers see the same frame.
  await standAt(state, g1, wall + 500, wall + 2500, 'guest-1 at ' + wallId);
  await openSite(state, g1, wallId);
  const opening1 = money(current(g1));
  const build = await press(state, g1, orderControl('camp-build'), 'camp-build', 'guest-1 builds');
  assert.equal(build.status, 'Accepted', 'guest-1 construction');
  const notice = await sample(state, g1, row => row.frame >= build.result.frame
    && (row.campWindow?.Feedback === 'camp.success.order' || !row.campWindow?.Site), 'guest-1 order settled');
  const charged = opening1 - money(await sample(state, g1, row => row.frame > build.result.frame + 2, 'charged'));
  assert.equal(charged, tier.price, 'guest-1 pays the construction price');
  assert.equal(notice.campWindow?.Site, wallId, 'GUEST_SITE_PANEL_CLOSED: a guest\'s site panel stays open with '
    + 'camp.success.order after its accepted order (its camp scope drops the site row before the public Frame row '
    + 'arrives, 07-27 finding 4)');
  await sample(state, host, row => site(row, wallId)?.Workers > 0, 'frame work starts', 60_000);
  convergences.push(await converge(state, peers, 'frame in progress'));
  await closeSite(state, g1);
  await standAt(state, g1, 18_000, 20_000, 'guest-1 west of the wall');
  const built = await waitCamp(state, host, row => site(row, wallId)?.State === 'Completed',
    wallId + ' completed', {limitMs: 120_000});
  convergences.push(await converge(state, peers, 'wall completed'));
  const shots = await volley(state, host, wallId, 3, allWest(22_000), 'three shots');
  const damaged = await waitCamp(state, host, row => site(row, wallId)?.Health === tier.maximumHealth
    - 3 * damage, 'wall damaged', {limitMs: 10_000});
  // The host first sends camp-repair from the main building (out of reach) and pays nothing. Then the host and
  // guest-1 stand at the wall and send camp-repair together. A panel press races badly with a wire request: the
  // losing panel's priced button disappears with the accepted order, so its press submits nothing; the race uses
  // the wire request on both peers. The panel purchase is covered by guest-1's construction above; the contested
  // panel press is judged by the rendered camp.lan.sites contest (07-31).
  await sample(state, host, row => eligibility(row, 'camp-repair', wallId) === undefined
    || eligibility(row, 'camp-repair', wallId)?.Status !== 'Accepted', 'host repair out of reach');
  const purseFar = money(current(host));
  const far = await campAction(state, host, 'camp-repair', {Site: wallId, Price: tier.repairFee});
  assert.equal(far.runAction.status, 'OutOfReach', 'the host at the main building is out of reach');
  const farAfter = money(await sample(state, host, row => row.frame > far.frame + 2, 'host settled'));
  assert.equal(farAfter, purseFar, 'the out-of-reach host pays nothing');
  for (const peer of [host, g1]) await standAt(state, peer, 22_600, 23_400, peer.role + ' at ' + wallId);
  for (const peer of [host, g1]) {
    await sample(state, peer, row => eligibility(row, 'camp-repair', wallId)?.Status === 'Accepted',
      peer.role + ' repair row');
  }
  const before = carried([host, g1]);
  const repair = await concurrently([g1, host].map(peer => () => campAction(state, peer, 'camp-repair',
    {Site: wallId, Price: tier.repairFee})));
  const statuses = repair.map(entry => entry.runAction.status);
  const after = await settle(state, [{peer: g1, result: repair[0]}, {peer: host, result: repair[1]}]);
  const race = judgeRace({name: 'repair', win: ['Accepted'], lose: ['OrderInProgress'], price: tier.repairFee},
    [{role: g1.role, status: statuses[0]}, {role: host.role, status: statuses[1]}], before, after);
  convergences.push(await converge(state, peers, 'repair accepted'));
  // Three workers restore the 66 missing health in about 2 s, so the arrow is fired while the open order still
  // waits for its walking workers.
  const working = current(host);
  const mid = await volley(state, host, wallId, 1, allWest(wall), 'mid-repair shot');
  convergences.push(await converge(state, peers, 'mid-repair arrow'));
  const closed = await waitCamp(state, host, row => site(row, wallId)?.Order === null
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
  // Both peers saw the same completion Id.
  for (const peer of peers) {
    await sample(state, peer, row => world(row).CampEvents.some(entry => entry.Id === completions[0].Id),
      peer.role + ' sees the completion');
  }
  // Money: every carried purse plus the stash equals the opening total minus the accepted prices. The host reads
  // the stash money back at the main building.
  await toMain(state, host);
  const finalStash = header(await sample(state, host, row => typeof header(row)?.StashMoney === 'number',
    'final stash')).StashMoney;
  const purses = peers.reduce((total, peer) => total + money(current(peer)), 0);
  assert.equal(finalStash + purses, openingStash + openingPurses - wages - tier.price - tier.repairFee,
    'carried money plus stash money');
  return evidence(state, 'camp.headless.lan.orders', peers, {identity, withdrawn, workers, wages,
    build: {status: build.status, notice: notice.campWindow, charged}, built: site(built, wallId),
    shots, damaged: site(damaged, wallId), race,
  host: {status: far.runAction.status, purse: [purseFar, farAfter]}, mid, closed: site(closed, wallId),
  completion: completions[0], money: {openingStash, finalStash, purses}, convergences, steps: state.steps});
}

const corpseOf = (row, survivor) => world(row).Corpses.find(entry => entry.SurvivorId === survivor);
const xOf = (row, id) => world(row).Actors.find(entry => entry.Id === id)?.X;

async function spectator(state) {
  const {peers, identity, byRole} = await session(state, 'camp-breach');
  const host = byRole.host;
  const g1 = byRole['guest-1'];
  const frames = stream(state, host, current(host), row => ({frame: row.frame, CampEvents: world(row).CampEvents}));
  await toMain(state, host);
  const withdrawn = await withdraw(state, host, 1);
  // guest-1 stands nearest the pair inside the main-building reach; the host stays at X <= -2 u.
  await standAt(state, host, -4000, -2000, 'host west of the fire');
  await standAt(state, g1, 2000, 3500, 'guest-1 east of the fire');
  await openCamp(state, g1);
  const people = await campTab(state, g1, 'People');
  const victim = current(g1).survivors.control;
  const clear = row => {
    const x = xOf(row, victim);
    return x !== undefined && world(row).Actors.filter(entry => !entry.Hostile && entry.Id !== victim
      && !corpseOf(row, entry.Id)).every(entry => entry.X < x - 300);
  };
  // Every guest-1 frame from before the lethal shot (07-29 1E-IN-02), so the close is judged from the death frame.
  const g1Frames = stream(state, g1, current(g1), row => ({frame: row.frame, elapsed: elapsedOf(row),
    corpse: !!corpseOf(row, victim), open: !!row.campWindow?.Open, scope: !!row.survivors.Views.camp}));
  const shots = [];
  while (!corpseOf(current(host), victim)) {
    assert(shots.length < 10, 'guest-1 dies within ten arrows');
    await waitCamp(state, host, clear, 'nobody between the pair and guest-1', {limitMs: 30_000});
    shots.push((await shoot(state, host, victim)).runAction);
    await step(state, host, solo.NearStepMs, 'arrow flight');
    await step(state, host, solo.MeleeStepMs, 'bow interval');
  }
  const death = elapsedOf(await sample(state, host, row => corpseOf(row, victim), 'guest-1 corpse on the host'));
  // Within one host step of its death, guest-1 has no window, no camp scope and the spectator card.
  const seen = await sample(state, g1, row => corpseOf(row, victim), 'guest-1 sees its corpse');
  const closed = await sample(state, g1, row => !row.campWindow?.Open && !row.survivors.Views.camp
    && row.spectator?.Visible, 'guest-1 spectator without window or scope');
  assert(elapsedOf(closed) - elapsedOf(seen) <= solo.NearStepMs, 'closed within one host step of death');
  g1Frames();
  g1Frames.stop();
  const dying = g1Frames.rows.find(row => row.corpse);
  assert(dying, 'guest-1 streamed its death frame');
  const lingering = g1Frames.rows.filter(row => row.elapsed >= dying.elapsed + solo.NearStepMs
    && (row.open || row.scope));
  assert.deepEqual(lingering, [], 'no window or camp scope one host step after the death frame');
  // E while dead opens nothing for at least 1 000 ms of host time.
  const tapped = current(g1);
  await tap(state, g1, key.interact);
  await step(state, host, solo.NearStepMs, 'dead E');
  await step(state, host, solo.MeleeStepMs, 'dead E settles');
  const later = await sample(state, g1, row => elapsedOf(row) >= elapsedOf(tapped) + 1000, 'guest-1 1 s later');
  const deadRows = stream(state, g1, tapped, row => row);
  deadRows();
  deadRows.stop();
  assert(deadRows.rows.every(row => !row.campWindow?.Open && !row.survivors.Views.camp), 'E while dead stays closed');
  // The host recruits meanwhile: the death of guest-1 freed the only place of the full camp. Both peers converge on
  // the new People row.
  await toMain(state, host);
  await openCamp(state, host);
  await campTab(state, host, 'People');
  const before = world(current(host)).People.map(entry => entry.Id);
  const recruit = await recruitPress(state, host);
  const added = await sample(state, host, row => world(row).People.length === before.length + 1, 'the new survivor');
  const newcomer = world(added).People.find(entry => !before.includes(entry.Id)).Id;
  for (const peer of peers) {
    await sample(state, peer, row => world(row).People.some(entry => entry.Id === newcomer), peer.role + ' sees it');
  }
  const convergences = [await converge(state, peers, 'recruit while guest-1 is dead')];
  assert(current(host).survivors.Views.camp, 'the host keeps its own camp scope');
  // After Respawn, the window opens on Stash only through E at the main building.
  await sample(state, g1, row => row.spectator?.CanRespawn, 'respawn gate');
  await activate(state, g1, 'SpectatorCard/Respawn');
  const respawned = await sample(state, g1, row => row.survivors.control && row.survivors.control !== victim
    && !row.spectator?.Visible, 'guest-1 respawned');
  await toMain(state, g1);
  const ready = await sample(state, g1, row => row.campWindow?.AtMainBuilding === true, 'guest-1 at the main building');
  assert.equal(ready.campWindow.Open, false, 'the window stays closed until E');
  const reopened = await openCamp(state, g1);
  frames();
  frames.stop();
  assert.equal(eventsOf(frames.rows, 'Recruited').length, 1, 'one Recruited event');
  return evidence(state, 'camp.headless.lan.spectator', peers, {identity, withdrawn, people: people.campWindow,
    victim, shots, death, closed: {frame: closed.frame, Elapsed: elapsedOf(closed), seen: elapsedOf(seen),
      campWindow: closed.campWindow}, dead: {from: elapsedOf(tapped), to: elapsedOf(later), frames:
      deadRows.rows.length}, recruit: {status: recruit.status, newcomer}, convergences,
    respawned: respawned.survivors.control, reopened: reopened.campWindow, steps: state.steps});
}

async function reset(state) {
  state.interleaved = [];
  for (const pull of state.streams ?? []) pull.stop();
  for (const role of [...roles.slice(1), 'host']) {
    const peer = state.peers.find(entry => entry.role === role);
    if (peer) await endRun(state, peer);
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
  endFiles: native.endFiles,
  cases: solo.helpers.tracked({
    'camp.headless.lan.races': races,
    'camp.headless.lan.orders': orders,
    'camp.headless.lan.spectator': spectator,
  }),
  caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs,
  helpers: {judgeRace, concurrently, converge, publicRow},
};
