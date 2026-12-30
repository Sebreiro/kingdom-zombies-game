'use strict';

// Phase 7 rendered LAN scenarios (07-28): a host and one guest on the development PC, two owned 1280x720 windows on
// one loopback port (06-CONTEXT D-49). Each case has a planned `.four-player` variant run with a host and three
// guests, owned by Phase 11 (07-CONTEXT D-27, D-45: four-player testing is Phase 11), never selected in Phase 7. Only
// the focused peer moves (FoundationInput.WorldAllowed). Contested clicks are made in a fixed order (`contested`): both
// peers read their control enabled from a focused resting draw, the winner clicks and must send, and the loser clicks
// its stale point only once its own draws show the winner's commit (repair-12 review repair12R-WR-01). Cross-peer
// waits assert no delivery latency (B-14).

const assert = require('node:assert/strict');
const run = require('./survivors-rendered.cjs');
const {helpers: native} = require('./survivors-headless.cjs');
const {helpers: camp7} = require('./camp-headless.cjs');
const views = require('./camp-building-views.cjs');
const {draws} = require('../../tools/lan-checks/rendered.cjs');
const solo = require('./camp-solo.cjs');
const {shot, hintFits, panelRules, toMain, openCamp, selectTab, withdrawMoney, walkTo, openSite, escapeSite, activate,
  typeText, eventsSince, record, stopRecording, oneCuePerEvent, cuesReady, crew, mainUpgrade, selectJob, personShows,
  survivorName, campFull, peopleHeader, campContent, sitePanels, rowInView, jobLine, jobToggle, listed, jobsMatch,
  content, readPanel, craftPath, orderProduct} = solo.helpers;
const {key, actor} = run;

const pair = ['host', 'guest-1'];
const four = ['host', 'guest-1', 'guest-2', 'guest-3'];
const variant = '.four-player';

function rolesFor(selected) {
  const wide = selected.filter(id => id.endsWith(variant));
  assert(selected.length > 0 && (wide.length === 0 || wide.length === selected.length),
    'one camp.lan group runs either the host and guest cases or their four-player variants');
  return wide.length ? four : pair;
}

// Public World members that must never carry private state (07-27 privateMembers).
const privateMembers = ['Stamp', 'StashMoney', 'Foods', 'ItemId', 'Quick'];

// T-07-139: every judged frame's public World JSON holds no private member, and a frame's camp view is the one of
// its own control epoch. Returns the number of judged frames.
function campPrivacy(rows) {
  for (const frame of rows) {
    const row = frame.input ?? frame;
    const text = JSON.stringify(row.survivors?.World ?? null);
    const leaked = privateMembers.find(name => text.includes('"' + name + '"'));
    if (leaked) throw new Error('CAMP_PRIVACY ' + leaked);
    const camp = row.survivors?.Views?.camp;
    if (camp && camp.Epoch !== row.survivors.epoch) throw new Error('CAMP_PRIVACY camp');
  }
  return rows.length;
}

// The site hint a guest's world help must show (UA-6, 07-31 Run 2 F42), with every panel closed. With one target in
// reach it names this site, which is the first of the hint draw's Reach and the site E opened (`seen`, from openSite);
// its text uses the title that site's panel drew. With more it gives only the number of the same draw, and the list of E
// must have had exactly the sites of its Reach. Anything else fails with CAMP_HINT.
function guestSiteHint(hintDraw, seen) {
  const reach = hintDraw?.input?.campWindow?.Reach ?? [];
  const count = hintDraw?.input?.campaign?.Targets?.Count;
  if (!Number.isSafeInteger(count) || count < Math.max(1, reach.length)) {
    throw new Error('CAMP_HINT ' + count + ' targets with ' + reach.length + ' sites');
  }
  if (count > 1) {
    const [near, listed] = [reach, seen?.listed ?? []].map(sites => [...sites].sort().join());
    if (!near || near !== listed || !reach.includes(seen.site)) {
      throw new Error('CAMP_HINT sites ' + near + ' listed ' + listed + ' opened ' + seen?.site);
    }
    return run.reachHint(hintDraw, null);
  }
  const [nearest] = reach;
  if (!nearest || seen?.site !== nearest || seen.reach?.[0] !== nearest || typeof seen.title !== 'string'
    || !seen.title) {
    throw new Error('CAMP_HINT nearest ' + nearest + ' opened ' + seen?.site);
  }
  return run.copy('camp.hint.site', {site: seen.title});
}

// The money judgment of one contested purchase (D-12, AC-07 two-player form). `contested` has already proven the rest:
// the winner's click sent a request whose receipt is Accepted, and the loser's stale click, made from a corrected
// draw, reached no enabled control and sent nothing. Here the winner's carried money must fall by exactly the price and
// the loser's must not change; anything else fails with CAMP_CONTEST. The denial of a sent losing request (D-14) is
// judged headlessly (07-29 round-2 amendment; repair-13 review repair13R-WR-01).
function contest({winner, loser, before, after, price}) {
  const charged = role => before[role] - after[role];
  if (charged(winner) !== price) throw new Error('CAMP_CONTEST winner ' + winner + ' charged ' + charged(winner));
  if (charged(loser) !== 0) throw new Error('CAMP_CONTEST loser ' + loser + ' charged ' + charged(loser));
  return {winner, loser, price};
}

const world = row => row.survivors.World;
const header = row => camp7.header(row);
const money = row => camp7.money(row);

// The players are among the starting survivors (spec 17.9, Start): a camp has the same people for two and for four.
const {startingSurvivors} = native.runConfig();

// The full camp of camp-jobs has `people` survivors; its lumberjacks are inside the sawmill and have no body, so there
// the People rows count.
function formed(row, session, count, people = null) {
  return row.snapshot?.SessionId === session && row.snapshot.Participants.length === count
    && row.snapshot.Participants.every(entry => entry.Ready) && (people === null
      ? row.survivors.World.Actors.filter(entry => !entry.Hostile).length === startingSurvivors
      : row.survivors.World.People?.length === people);
}

// How many survivors the host can send to one order: the survivors without a player, at most the workers of one order.
const crewSize = (rules, peers) => Math.min(rules.jobs.work.maximumWorkers,
  rules.run.startingSurvivors - peers.length);

// The host enters with the fixture and each guest joins by address; every peer sees the formed session, and the
// first rows pass the Phase 6 scope isolation check and campPrivacy. `people` counts the survivors of a camp that does
// not begin with the starting survivors.
async function startCamp(state, mode, people = null) {
  const [host, ...guests] = state.peers;
  const entered = await run.enter(state, host, mode);
  const session = entered.snapshot.SessionId;
  for (const peer of guests) await run.join(state, peer, session);
  const count = people?.(camp7.content(state.root)) ?? null;
  const first = await Promise.all(state.peers.map(peer => run.committed(peer,
    row => formed(row, session, state.peers.length, count), peer.role + ' sees the formed camp session')));
  run.privacy(first.map(draw => draw.input), state.peers, count);
  campPrivacy(first);
  return {host, guests, session, first, rows: Object.fromEntries(state.peers.map((peer, index) => [peer.role,
    record(state, peer, first[index].input)]))};
}

// The public camp collections of one frame, after the privacy check every judged frame passes.
function publicRow(row) {
  campPrivacy([row]);
  const {Elapsed, Clock, Outcome, Explored, Portals, Rallies, Sites, Plants, Wildlife, People, Guards, CampEvents,
    Works} = row.survivors.World;
  return {frame: row.frame, survivors: {World: {Elapsed, Clock, Outcome, Explored, Portals, Rallies, Sites, Plants,
    Wildlife, People, Guards, CampEvents, Works}}};
}

// Waits (at least 10 000 ms, no latency bound) until every peer holds a frame at one common host Elapsed after now,
// then compares the public camp collections there (CAMP_CONVERGENCE <member> on the first difference).
async function converge(state, label, peers = state.peers) {
  const base = world(run.last(peers[0]).input).Elapsed;
  const streams = peers.map(peer => camp7.stream(state, peer, run.last(peer).input, publicRow));
  try {
    const deadline = Date.now() + 15_000;
    for (;;) {
      for (const pull of streams) pull();
      const framesByRole = Object.fromEntries(peers.map((peer, index) => [peer.role, streams[index].rows
        .filter(row => row.survivors.World.Elapsed > base)]));
      if (Object.values(framesByRole).every(rows => rows.length > 0)) {
        try { return {label, ...camp7.convergence(framesByRole)}; } catch (error) {
          if (!/CAMP_CONVERGENCE Elapsed/.test(error.message)) throw error;
        }
      }
      if (Date.now() > deadline) throw new Error('CAMP_CONVERGENCE ' + label + ' no common Elapsed');
      await new Promise(resolve => setTimeout(resolve, 40));
    }
  } finally {
    for (const pull of streams) pull.stop();
  }
}

// Turn-taking (D-49): a peer is focused before its own keys, walks or clicks.
async function turn(state, peer, action) {
  await run.focus(state, peer);
  return action();
}

// Near fixture-steps on the host until `predicate` holds on `peer`'s committed frames.
const hostSteps = (state, host, peer, predicate, label, limitMs = 300_000) => camp7.waitCamp(state, peer, predicate,
  label, {host, limitMs});

// Two contested clicks on the control at `path` (D-14), one per peer, in a fixed order (repair-12 review
// repair12R-WR-01). The input driver refuses a click on a window that is not in the foreground (D-49, 07-31 Run 3 F49
// DRIVER_MOUSE_FOCUS), so two clicks are at least one focus round trip apart, while the winner's commit reaches the
// other panel within about a frame. In 07-31 Run 4 (F54) the guest's click and the host's order reaching its panel fell
// in the same few milliseconds, and the draws cannot show which came first: a click the game never handled looked
// exactly like a late one. The order makes each outcome provable from the peers' own draws:
// 1. the loser, focused, reads its control's point from a focused resting draw that shows it enabled;
// 2. the winner, focused, clicks its control from its own focused resting draw that shows it enabled; that click must
//    send its request (the pending copy, or for a host its own newer receipt) and be Accepted (`CAMP_CONTEST`);
// 3. the loser's draws show the winner's commit (`corrected`, the control no longer enabled);
// 4. the loser, focused again, clicks its stale point, and the last draw read before that click shows no enabled
//    control there (`inert`), so the click provably reaches none; for QuietMs and QuietFrames draws after it no pending
//    copy and no newer receipt of `kind` may appear (`CAMP_CONTEST <role> stale click sent`).
// `kind` is the request kind and `pendingId` the copy its control shows while the request is in flight. Returns the
// winner's and the loser's click, each with its focused resting draw and the draw frames that decided it. The last
// argument shortens the quiet window for window-free tests only.
async function contested(state, [winner, loser], path, kind, pendingId, corrected,
  {quietFrames = QuietFrames, quietMs = QuietMs} = {}) {
  const pending = run.copy(pendingId);
  const stale = await restingDraw(state, loser, path);
  const won = await restingDraw(state, winner, path);
  const sequence = won.resting.input?.runAction?.sequence ?? 0;
  const later = native.contiguous(() => draws(winner), 'drawFrame', won.resting.drawFrame + 1);
  later();
  await run.click(state, winner, won.point);
  let decided = null;
  try {
    await run.after(winner, () => (decided = decision(later(), path, kind, pending, sequence)) !== null,
      winner.role + ' click outcome on ' + path, 0, 10_000);
  } catch (error) {
    if (!/RENDERED_DEADLINE/.test(error.message)) throw error;
  }
  if (decided?.sent !== true) {
    throw new Error('CAMP_CONTEST ' + winner.role + ' click not handled' + (decided ? ' at ' + decided.drawFrame : ''));
  }
  const receipt = await native.receipt(state, winner, kind, won.resting.input, winner.role + ' ' + kind + ' receipt',
    {ms: 15_000});
  if (receipt.runAction.status !== 'Accepted') {
    throw new Error('CAMP_CONTEST ' + winner.role + ' ' + kind + ' ' + receipt.runAction.status);
  }
  const view = await run.after(loser, draw => !enabledAt(draw, path) && corrected(draw),
    loser.role + ' view corrected after the winner commit', stale.resting.drawFrame);
  const focused = await run.focus(state, loser);
  const ready = await run.after(loser, draw => draw.focused === true && corrected(draw) && inert(draw, path, stale.point),
    loser.role + ' focused corrected draw before the stale click', focused.drawFrame - 1);
  const quiet = native.contiguous(() => draws(loser), 'drawFrame', ready.drawFrame + 1);
  quiet();
  await run.click(state, loser, stale.point);
  const start = Date.now();
  const baseline = ready.input?.runAction?.sequence ?? 0;
  const calm = await run.after(loser, () => quietSince(quiet(), path, kind, pending, baseline, loser.role)
    >= quietFrames && Date.now() - start >= quietMs, loser.role + ' quiet after the stale click', 0, quietMs + 10_000);
  return [{peer: winner, resting: won.resting, focused: won.focused.drawFrame, enabled: true, point: won.point,
    sent: true, decided: decided.drawFrame, receipt},
  {peer: loser, resting: stale.resting, focused: stale.focused.drawFrame, enabled: true, point: stale.point,
    sent: false, corrected: view.drawFrame, refocused: focused.drawFrame, clicked: ready.drawFrame,
    quiet: [ready.drawFrame + 1, calm.drawFrame], receipt: null}];
}

// A stale click is judged quiet over at least QuietFrames draws and QuietMs after it; loopback receipts arrive within
// a few frames.
const QuietFrames = 60;
const QuietMs = 1500;

// Focuses the peer and reads its resting draw: one drawn at or after its focused draw, itself focused, with the
// control at `path` visible and enabled (repair12R-WR-01: 07-31 Run 4 read draw 2069, drawn unfocused).
async function restingDraw(state, peer, path) {
  const focused = await run.focus(state, peer);
  const resting = await run.after(peer, draw => restingFor(draw, path), peer.role + ' resting draw with ' + path,
    focused.drawFrame - 1);
  return {focused, resting, point: enabledAt(resting, path)};
}

const enabledAt = (draw, path) => (draw?.controls ?? []).find(entry => entry.visible && entry.path === path
  && entry.disabled === false) ?? null;
const restingFor = (draw, path) => draw?.focused === true && !!enabledAt(draw, path);
const contains = (entry, {x, y}) => Math.abs(x - entry.x) <= entry.width / 2 && Math.abs(y - entry.y) <= entry.height / 2;

// True when a click at `point` on this draw reaches no enabled control: the control at `path` is not drawn enabled and
// no visible, enabled, interactive control (a button or a field) contains the point.
function inert(draw, path, point) {
  return !enabledAt(draw, path) && !(draw?.controls ?? []).some(entry => entry.visible && entry.interactive === true
    && entry.disabled === false && contains(entry, point));
}

// A pending copy is a label of its own, or one line of the reason line of the People tab.
const showsPending = (draw, pending) => draw.controls.some(entry => entry.visible
  && String(entry.text ?? '').split('\n').includes(pending));

// The first of a peer's draws after its resting draw that decides its click: the pending copy drawn, or a receipt of
// `kind` newer than the resting draw's `sequence` (a host's own request has no pending draw), means it sent a request;
// the control drawn no longer enabled without either means it did not. Null while the control is still enabled and
// nothing is decided.
function decision(rows, path, kind, pending, sequence) {
  for (const draw of rows) {
    const action = draw.input?.runAction;
    if (showsPending(draw, pending)) return {sent: true, drawFrame: draw.drawFrame};
    if (action?.kind === kind && (action.sequence ?? 0) > sequence) return {sent: true, drawFrame: draw.drawFrame};
    if (!enabledAt(draw, path)) return {sent: false, drawFrame: draw.drawFrame};
  }
  return null;
}

// The number of the loser's draws after its stale click, failing with CAMP_CONTEST on the first that shows the pending
// copy or a receipt of `kind` newer than `sequence` (the sequence drawn when the click was sent).
function quietSince(rows, path, kind, pending, sequence, role) {
  for (const draw of rows) {
    const action = draw.input?.runAction;
    if (showsPending(draw, pending) || (action?.kind === kind && (action.sequence ?? 0) > sequence)) {
      throw new Error('CAMP_CONTEST ' + role + ' stale click sent at ' + draw.drawFrame);
    }
  }
  return rows.length;
}

// An unsent contested sale's corrected view: the food's stock 0, Sell disabled and the selected-food empty line
// `camp.food.empty.selected` in SaleFeedback. The other foods stay in the stash, so the all-stock-zero heading
// `camp.food.empty.heading` (FoundationCampQuote: only when every stock is 0) is not drawn; 07-31 Run 4 F53 waited for
// it while guest-1 drew `No Meat in the stash.` from draw 335 on.
function soldOut(draw, food) {
  const shown = name => draw.controls.find(entry => entry.visible && entry.path === campContent + name);
  return camp7.foodStock(draw.input, food) === 0 && draw.input.campWindow?.Feedback === 'camp.food.empty.selected'
    && shown('SellButton')?.disabled === true && shown('SaleFeedback')?.text === run.copy('camp.food.empty.selected',
    {food: run.copy('item.' + food + '.name')});
}

// The AU-25 entries (save.error.invalid-action) a peer has played so far.
const invalidPlays = rows => solo.helpers.allPlays(rows).filter(entry => /save.error.invalid-action/.test(entry)).length;

// The record of a contest's two clicks kept in the case result: the peer, its focused and resting draws, whether its
// control was enabled there and the draw frames that decided it (repair12R-WR-01).
const clickRecord = ({peer, point, receipt, ...entry}) => ({role: peer.role, ...entry, resting: entry.resting.drawFrame,
  restingFocused: entry.resting.focused, receipt: receipt?.runAction?.status ?? null});

// ---------------------------------------------------------------------------------------------------------------
// Case 1: the places are the only limit on people (spec 17.9). A new camp is full for both players, the workers of the
// host give it two places, the guest and the host take one each, and the survivor of a guest who leaves keeps its
// place.

const recruitButton = campContent + 'RecruitButton';

async function purchase(state, id) {
  const start = state.input.records.length;
  state.steps = [];
  const {host, guests, first, rows} = await startCamp(state, 'camp-works');
  const rules = camp7.content(state.root);
  const price = camp7.recruitPrice(rules);
  const [buyer] = guests;
  const leaver = guests.at(-1);
  // The guest spawns away from the main building, so it walks there before its hint is judged (07-31 Run 2 F40).
  const hint = await turn(state, buyer, async () => {
    const reach = await toMain(state, buyer);
    return run.after(buyer, draw => draw.input.campWindow?.AtMainBuilding === true
      && hintFits(draw, run.reachHint(draw, run.copy('camp.hint.main'))), 'the guest hint at the main building',
    reach.drawFrame - 1);
  });
  for (const peer of [buyer, host]) await turn(state, peer, async () => {
    await openCamp(state, peer);
    await withdrawMoney(state, peer, 1);
  });

  // 1. The players are among the starting survivors, who fill the camp: neither can recruit, whatever it carries.
  const newCamp = [];
  for (const peer of [buyer, host]) {
    const opened = await turn(state, peer, () => selectTab(state, peer, 'People'));
    newCamp.push(await shot(state, peer, 'purchase-new-camp-' + peer.role, campFull, opened.drawFrame - 1));
  }
  const opening = header(newCamp[0].draw.input);
  assert.deepEqual([opening.Population, opening.PopulationCap], [rules.run.startingSurvivors,
    camp7.tierOf(rules, 'main-1').places], 'a new camp is full');

  // 2. The host pays workers and the next level of the main building. The places grow when it stands, for both.
  const {places} = camp7.tierOf(rules, 'main-2');
  const workers = await turn(state, host, () => crew(state, host, crewSize(rules, state.peers)));
  const upgrade = await turn(state, host, () => mainUpgrade(state, host, rows.host, rules, 2));

  // 3. The guest's recruit: its own carried money pays; the host's stays.
  const before = await turn(state, buyer, () => run.committed(buyer, (row, draw) => header(row)?.PopulationCap
    === places && !!enabledAt(draw, recruitButton), 'the guest can recruit after the upgrade'));
  const hostBefore = run.last(host).input;
  await activate(state, buyer, recruitButton);
  const bought = await run.committed(buyer, row => header(row)?.Population === opening.Population + 1
    && money(row) !== money(before.input), 'the guest recruit commits', before.drawFrame);
  assert.equal(money(before.input) - money(bought.input), price, 'guest carried money falls by the price');
  assert.equal(money(run.last(host).input), money(hostBefore), 'host carried money unchanged');
  // The guest can draw the replicated recruit before the host records its own frame of that commit, so the host's
  // events are read only once a host frame shows it (backlog 999.14: the rows held no event yet, actual []).
  await run.committed(host, row => header(row)?.Population === header(bought.input).Population,
    'the host draws the guest recruit');
  const events = eventsSince(rows.host(), hostBefore.frame).filter(event => ['Payment', 'Recruited']
    .includes(event.Kind));
  assert.deepEqual(events.map(event => event.Kind).sort(), ['Payment', 'Recruited'], 'one Payment, one Recruited');
  const recruit = events.find(event => event.Kind === 'Recruited').Subject;
  const convergences = [await converge(state, 'guest recruit')];

  // 4. The host lists the guest's recruit among the unemployed and takes the last free place.
  const hostRecruits = [];
  const hostPeople = await turn(state, host, async () => {
    const listed = await selectJob(state, host, 'unassigned');
    const shown = await run.committed(host, (row, draw) => !!camp7.person(row, recruit)
      && personShows(draw, recruit, survivorName(camp7.person(row, recruit))), 'the host lists the recruit',
    listed.drawFrame - 1);
    for (let count = 0; count < places; count++) {
      await cuesReady(state, host, rows.host, ['Recruited', 'Payment'], 'host recruit ' + count);
      const now = await run.committed(host, (row, draw) => !row.campWindow?.InFlight && (campFull(row, draw)
        || header(row)?.Population < header(row)?.PopulationCap && !!enabledAt(draw, recruitButton)),
      'Buy recruit is on or the camp is full');
      if (campFull(now.input, now)) break;
      await activate(state, host, recruitButton);
      const done = await run.committed(host, row => header(row)?.Population === header(now.input).Population + 1,
        'host recruit', now.drawFrame);
      hostRecruits.push(done.input.frame);
    }
    return shown;
  });
  assert.equal(hostRecruits.length, places - opening.Population - 1, 'the host takes what the guest left');
  convergences.push(await converge(state, 'host recruit'));
  const full = await Promise.all([host, buyer].map(peer => shot(state, peer, 'purchase-full-' + peer.role,
    (row, draw) => campFull(row, draw) && header(row).PopulationCap === places)));
  const recruited = eventsSince(rows.host(), first[0].input.frame, 'Recruited');
  assert.equal(recruited.length, places - opening.Population, 'one recruit for each new place');
  const cues = {host: oneCuePerEvent(rows.host(), recruited), [buyer.role]: oneCuePerEvent(rows[buyer.role](),
    recruited)};

  // 5. The leaving guest returns to the menu through the Escape order; its survivor stays as one of the unemployed and
  // keeps its place, so the camp is as full as before (UIC-14, AC-13).
  const leaverControl = run.last(leaver).input.survivors.control;
  await turn(state, leaver, () => run.menu(state, leaver));
  const stayed = await shot(state, host, 'purchase-stayed', (row, draw) => {
    const person = camp7.person(row, leaverControl);
    return campFull(row, draw) && header(row).PopulationCap === places && person?.Role === 'unassigned'
      && !person.ControllerSlot && personShows(draw, leaverControl, survivorName(person))
      && !!peopleHeader(row, draw, price);
  });
  campPrivacy([stayed.draw, ...newCamp.map(picture => picture.draw), ...full.map(picture => picture.draw)]);
  return run.finish(state, id, [host, buyer], start, {hint: hint.drawFrame, opening, workers, upgrade, recruit, events,
    hostPeople: hostPeople.drawFrame, hostRecruits, convergences, cues, leaver: leaver.role,
    stayed: header(stayed.draw.input), steps: state.steps}, [...newCamp, ...full, stayed]);
}

// ---------------------------------------------------------------------------------------------------------------
// Case 2: the live clamp and the contested Sell (D-13; D-12 and the AC-07 corrected view, the D-14 rejection is judged
// headlessly).

// True when the peer's selected food quantity equals that food's stock (and the stock is above 0).
const atMax = (row, food) => row?.campWindow?.Food === food && camp7.foodStock(row, food) > 0
  && row.campWindow.Quantity === camp7.foodStock(row, food);

// Brings the peer's quantity to the stock with Max. Max is disabled while the quantity already equals the stock
// (07-UI-SPEC: "+ and Max are disabled at the current stock"), so a peer the live clamp already set there is not
// clicked (07-31 Run 2 F41: the clamped guest's Max click waited for an enabled control until RENDERED_DEADLINE).
// Either way the peer rests on a draw at the stock whose + and Max are visible and disabled, which is judged
// (repair-6 review repair6R-WR-01).
async function selectMax(state, peer, food) {
  const before = run.last(peer);
  if (!atMax(before.input, food)) await activate(state, peer, campContent + 'QuantityMax');
  return run.after(peer, draw => atMax(draw.input, food) && stockDisabled(draw),
    peer.role + ' quantity at the stock with + and Max disabled', before.drawFrame - 1);
}

// 07-UI-SPEC: "+ and Max are disabled at the current stock".
const stockDisabled = draw => ['QuantityIncrease', 'QuantityMax'].every(name => (draw?.controls ?? []).some(entry =>
  entry.visible && entry.path === campContent + name && entry.disabled === true));

async function sales(state, id) {
  const start = state.input.records.length;
  state.steps = [];
  const {host, guests, first, rows} = await startCamp(state, 'camp');
  const rules = camp7.content(state.root);
  const prices = Object.fromEntries(rules.food.food.map(entry => [entry.itemRef, entry.salePrice]));
  const [one, other] = guests.length > 1 ? [guests[0], guests[1]] : [host, guests[0]];
  const food = 'IT-10';
  for (const peer of [other, one]) await turn(state, peer, async () => {
    await openCamp(state, peer);
    await selectTab(state, peer, 'Food');
    await activate(state, peer, campContent + 'Food_' + food);
    await run.committed(peer, row => row.campWindow?.Food === food, peer.role + ' selects meat');
  });
  const stock = camp7.foodStock(run.last(one).input, food);
  const carried = Object.fromEntries(state.peers.map(peer => [peer.role, money(run.last(peer).input)]));
  const stashBefore = header(run.last(one).input).StashMoney;
  // The draws at the stock whose + and Max are judged disabled (07-UI-SPEC), one per selectMax.
  const maxDisabled = [];
  const atStock = async peer => {
    const draw = await turn(state, peer, () => selectMax(state, peer, food));
    maxDisabled.push({peer: peer.role, drawFrame: draw.drawFrame, quantity: draw.input.campWindow.Quantity});
  };
  await atStock(other);
  assert.equal(run.last(other).input.campWindow.Quantity, stock, 'Max on the other peer');
  // The first peer sells 3; the other's quantity falls to the new stock with no input of its own (D-13).
  const clampFrom = run.last(other);
  const otherInputs = state.input.records.filter(entry => entry.pid === other.pid).length;
  await turn(state, one, async () => {
    await activate(state, one, campContent + 'QuantityField');
    await typeText(state, one, '3');
    await run.committed(one, row => row.campWindow?.Quantity === 3, 'typed 3');
    await activate(state, one, campContent + 'SellButton');
  });
  const firstSale = await run.committed(one, row => row.campWindow?.Feedback === 'camp.food.sold', 'the 3 sold');
  const clampShot = await shot(state, other, 'sales-clamp', (row, draw) => row.campWindow?.Quantity === stock - 3
    && row.campWindow.Feedback === 'camp.food.clamped' && draw.controls.some(entry => entry.visible
      && entry.path === campContent + 'QuantityField' && entry.text === String(stock - 3)) && draw.controls.some(entry =>
    entry.visible && entry.path === campContent + 'Proceeds' && entry.text === run.copy('camp.food.proceeds',
      {proceeds: (stock - 3) * prices[food]})), clampFrom.drawFrame);
  const clamped = clampShot.draw;
  assert.equal(state.input.records.filter(entry => entry.pid === other.pid).length, otherInputs,
    'the clamp needs no input on the other peer');
  const convergences = [await converge(state, 'first sale')];
  // Both bring the quantity to the stock (the clamped peer is already there). In the contest (`contested`) the first
  // peer's Sell sells the whole stock; the other peer's Sell click, read enabled before that sale, follows once its own
  // view shows the stock sold and reaches only its disabled Sell.
  for (const peer of [one, other]) await atStock(peer);
  const before = Object.fromEntries(state.peers.map(peer => [peer.role, header(run.last(peer).input)?.Foods
    ?.find(entry => entry.DefinitionId === food)?.Stock]));
  const deniedBefore = invalidPlays(rows[other.role]());
  const clicks = await contested(state, [one, other], campContent + 'SellButton', 'camp-sell',
    'camp.pending.selling', draw => soldOut(draw, food));
  const [won, lost] = clicks;
  const after = Object.fromEntries(state.peers.map(peer => [peer.role, money(run.last(peer).input)]));
  const judged = {...contest({winner: won.peer.role, loser: lost.peer.role, before: carried, after, price: 0}),
    clicks: clicks.map(clickRecord)};
  convergences.push(await converge(state, 'contested sale'));
  const proceeds = eventsSince(rows.host(), first[0].input.frame, 'SaleProceeds');
  assert.equal(proceeds.length, 2, 'the 3 and exactly one contested SaleProceeds');
  const cues = Object.fromEntries(state.peers.map(peer => [peer.role, oneCuePerEvent(rows[peer.role](), proceeds)]));
  const denied = invalidPlays(rows[other.role]()) - deniedBefore;
  assert.equal(denied, 0, 'no AU-25 entry for the stale Sell click');
  const stashAfter = header(run.last(host).input).StashMoney;
  assert.equal(stashAfter - stashBefore, stock * prices[food], 'stash money rises by the whole meat stock');
  assert.deepEqual(after, carried, 'no carried total changes');
  const pictures = await Promise.all([one, other].map(peer => shot(state, peer, 'sales-contest-' + peer.role, row =>
    camp7.foodStock(row, food) === 0)));
  return run.finish(state, id, state.peers, start, {stock, firstSale: firstSale.input.campWindow,
    clamp: clamped.input.campWindow, before, judged, proceeds, cues, denied,
    stash: [stashBefore, stashAfter], maxDisabled, convergences, steps: state.steps}, [clampShot, ...pictures]);
}

// ---------------------------------------------------------------------------------------------------------------
// Case 3: the contested left.wall.1 order and the shared work progress (D-12, D-15; the AC-07 corrected view, the
// OrderInProgress denial is judged headlessly). Only the workers of the host, each with a hammer, build the wall.

async function sites(state, id) {
  const start = state.input.records.length;
  state.steps = [];
  const {host, guests, first, rows} = await startCamp(state, 'camp-works');
  const rules = camp7.content(state.root);
  const tier = camp7.tierOf(rules, 'wall-1');
  const wall = 'left.wall.1';
  const wallX = world(first[0].input).Sites.find(entry => entry.Id === wall).X;
  const [one, other] = guests.length > 1 ? [guests[0], guests[1]] : [host, guests[0]];
  for (const peer of state.peers) await turn(state, peer, async () => {
    await openCamp(state, peer);
    await withdrawMoney(state, peer, 1);
  });
  const workers = await turn(state, host, () => crew(state, host, crewSize(rules, state.peers)));
  const hints = {};
  for (const peer of [one, other]) await turn(state, peer, async () => {
    await walkTo(state, peer, wallX, 0, row => row.campWindow?.Reach?.includes(wall));
    hints[peer.role] = await run.after(peer, draw => draw.input.campWindow?.Reach?.includes(wall)
      && draw.controls.some(entry => entry.path === 'Hint' && entry.visible), peer.role + ' site hint');
  });
  const panels = [], seen = {};
  for (const peer of [one, other]) await turn(state, peer, async () => {
    seen[peer.role] = {};
    panels.push(await openSite(state, peer, wall, seen[peer.role]));
  });
  // At left.wall.1 the guest has left.tower.1 in reach too, so the world hint gives the number of the targets, and the
  // list of E has both sites (UA-6; FoundationCampInteraction.ReachId, 07-31 Run 2 F42).
  const title = panels[0].controls.find(entry => entry.visible && entry.path.endsWith('/SiteTitle')).text;
  const guest = guests[0];
  const guestHint = guestSiteHint(hints[guest.role], seen[guest.role]);
  assert(hintFits(hints[guest.role], guestHint), 'the guest site hint within 97 px');
  const opened = await Promise.all([one, other].map(peer => shot(state, peer, 'sites-panel-' + peer.role,
    (row, draw) => row.campWindow?.Site === wall && panelRules(draw))));
  const carried = Object.fromEntries(state.peers.map(peer => [peer.role, money(run.last(peer).input)]));
  const hostMark = run.last(host).input.frame;
  const deniedBefore = invalidPlays(rows[other.role]());
  // The host orders; the guest's Build click, read enabled before that order, follows once its own panel shows the
  // order in progress (`contested`).
  const clicks = await contested(state, [one, other], sitePanels + 'SiteBody/SiteColumn/Order_camp-build',
    'camp-build', 'camp.pending.order', draw => camp7.site(draw.input, wall)?.Order === 'Construction'
      && draw.input.campWindow?.Site === wall);
  const [won, lost] = clicks;
  await Promise.all(state.peers.map(peer => run.committed(peer, row => camp7.site(row, wall)?.State === 'Frame'
    || camp7.site(row, wall)?.Order === 'Construction', peer.role + ' sees the order')));
  const after = Object.fromEntries(state.peers.map(peer => [peer.role, money(run.last(peer).input)]));
  const judged = {...contest({winner: won.peer.role, loser: lost.peer.role, before: carried, after, price: tier.price}),
    clicks: clicks.map(clickRecord)};
  const orderEvents = eventsSince(rows.host(), hostMark, 'OrderAccepted', wall);
  assert.equal(orderEvents.length, 1, 'one OrderAccepted');
  const payments = eventsSince(rows.host(), hostMark, 'Payment');
  assert.equal(payments.length, 1, 'one Payment, on the winner only');
  const denied = invalidPlays(rows[other.role]()) - deniedBefore;
  assert.equal(denied, 0, 'no AU-25 entry for the stale Build click');
  for (const peer of [one, other]) await turn(state, peer, () => escapeSite(state, peer, ['close site panel']));
  const working = await hostSteps(state, host, host, row => camp7.site(row, wall)?.Workers > 0, 'workers on the wall');
  const during = await converge(state, 'work progress');
  const work = await Promise.all([one, other].map(peer => run.committed(peer, row =>
    !!row.campWorldCues?.Visible?.includes('Work:' + wall) && Math.abs(actor(row).X - wallX) <= 20_000,
  peer.role + ' shows the work bar within 20 u')));
  const completed = await hostSteps(state, host, host, row => camp7.site(row, wall)?.State === 'Completed',
    wall + ' completed');
  const done = await Promise.all(state.peers.map(peer => run.committed(peer, row => camp7.site(row, wall)?.State
    === 'Completed' && camp7.site(row, wall).Tier === 1 && camp7.site(row, wall).Health === tier.maximumHealth,
  peer.role + ' sees tier 1 at full health')));
  for (const peer of state.peers) {
    const builders = rows[peer.role]().flatMap(row => row.People.filter(entry => entry.Activity === 'Building')
      .map(entry => entry.Id));
    assert(builders.length > 0 && builders.every(builder => workers.includes(builder)),
      peer.role + ' sees only the workers build');
  }
  const completions = state.peers.map(peer => eventsSince(rows[peer.role](), first[state.peers.indexOf(peer)].input
    .frame, 'OrderCompleted', wall).length);
  assert(completions.every(count => count === 1), 'one OrderCompleted on each peer');
  const woods = state.peers.map(peer => solo.helpers.allPlays(rows[peer.role]()).filter(entry =>
    /wood-complete/.test(entry)).length);
  assert(woods.every(count => count === 1), 'one complete-wood entry on each peer');
  const finals = await Promise.all(state.peers.map(peer => shot(state, peer, 'sites-completed-' + peer.role, row =>
    camp7.site(row, wall)?.State === 'Completed')));
  return run.finish(state, id, state.peers, start, {title, workers, seen, guestHint, judged, orderEvents,
    payments, denied, working: working.frame, during, work: work.map(draw => draw.drawFrame), completed: completed.frame,
    done: done.map(draw => draw.drawFrame), completions, woods, steps: state.steps}, [...opened, ...finals]);
}

// ---------------------------------------------------------------------------------------------------------------
// Case 4: the camp buildings for two players (spec 17.9): the same rows, panels and job list on both windows, the last
// master and the last place of the queue contested, and the bell of the guest. A stand-in lives near the camp in every
// camp mode, so the alarm does not end here; its end is a part of camp.solo.night-inside.

// Seven products in an order that differs from the order of the tiles; the eighth is contested.
const queued = ['IT-26', 'IT-07', 'IT-25', 'IT-04', 'IT-02', 'IT-26', 'IT-07'];
const contestedProduct = 'IT-02';

async function buildings(state, id) {
  const start = state.input.records.length;
  state.steps = [];
  const {host, guests, first, rows} = await startCamp(state, 'camp-jobs', views.fullCamp);
  const rules = camp7.content(state.root);
  const {sawmillId, workshopId} = views;
  const [guest] = guests;
  const [one, other] = guests.length > 1 ? [guests[0], guests[1]] : [host, guests[0]];
  const both = [one, other];
  const work = (peer, site) => camp7.workOf(run.last(peer).input, site);

  // 1. Both read the same job list. Both want to take the job from the one master; the second click comes too late.
  const minus = jobLine('workshop-master') + 'JobMinus_workshop-master';
  const lists = [];
  for (const peer of both) await turn(state, peer, async () => {
    await openCamp(state, peer);
    await selectTab(state, peer, 'People');
    lists.push(await run.after(peer, draw => header(draw.input)?.Population === views.fullCamp(rules)
      && header(draw.input).PopulationCap === views.fullCamp(rules) && jobsMatch(draw.input, draw, rules),
    peer.role + ' reads the job list'));
    await rowInView(state, peer, jobToggle('workshop-master'));
  });
  const jobClicks = await contested(state, both, minus, 'camp-role', 'camp.pending.job', draw =>
    listed(draw.input, 'workshop-master').length === 0 && jobsMatch(draw.input, draw, rules));
  const convergences = [await converge(state, 'the job of the master')];

  // 2. Both read the label and the panel of the sawmill, then the bench without a master.
  const inside = camp7.tierOf(rules, 'sawmill-1').workers;
  const sawing = row => camp7.workOf(row, sawmillId).Inside === inside;
  const panels = {};
  for (const peer of both) await turn(state, peer, async () => {
    const place = site => world(run.last(peer).input).Sites.find(entry => entry.Id === site).X;
    await walkTo(state, peer, place(sawmillId));
    const label = await run.after(peer, draw => sawing(draw.input) && views.labelsSay(draw),
      peer.role + ' sees how many are inside');
    await openSite(state, peer, sawmillId);
    const mill = await readPanel(peer, rules, sawmillId, 'for the ' + peer.role, sawing);
    await walkTo(state, peer, place(workshopId));
    await openSite(state, peer, workshopId);
    const bench = await readPanel(peer, rules, workshopId, 'for the ' + peer.role, row =>
      camp7.workOf(row, workshopId).Workers === 0);
    panels[peer.role] = {label: label.drawFrame, mill: mill.drawFrame, bench: bench.drawFrame};
  });

  // 3. One queue for both: four products of the first player, three of the other one, then the last place contested.
  const carried = Object.fromEntries(state.peers.map(peer => [peer.role, money(run.last(peer).input)]));
  for (const [peer, products] of [[one, queued.slice(0, 4)], [other, queued.slice(4)]]) await turn(state, peer,
    async () => { for (const product of products) await orderProduct(state, peer, rules, product); });
  for (const peer of both) await readPanel(peer, rules, workshopId, 'with the queue of both', row =>
    camp7.workOf(row, workshopId).Queue.join() === queued.join());
  const full = [...queued, contestedProduct];
  assert.equal(full.length, rules.buildings.workshop.queueLimit, 'the contested product takes the last place');
  const queueClicks = await contested(state, both, craftPath(contestedProduct), 'camp-craft', 'camp.pending.craft',
    draw => camp7.workOf(draw.input, workshopId).Queue.join() === full.join()
      && views.panelSays(draw, rules, workshopId)
      && views.panelText(draw, 'BenchDetail') === run.copy('camp.workshop.queue-full'));
  convergences.push(await converge(state, 'the full queue'));
  const pictures = await Promise.all(both.map(peer => shot(state, peer, 'buildings-bench-' + peer.role, (row, draw) =>
    views.panelSays(draw, rules, workshopId) && panelRules(draw))));
  const queue = both.map(peer => work(peer, workshopId).Queue);
  assert.deepEqual(queue, [full, full], 'one product took the last place');
  const after = Object.fromEntries(state.peers.map(peer => [peer.role, money(run.last(peer).input)]));
  assert.deepEqual(after, carried, 'the bench takes no money');

  // 4. The guest rings at the main building. The sign shows for both, wherever their survivors stand.
  const listener = guest === one ? other : one;
  await turn(state, listener, () => escapeSite(state, listener, ['close site panel']));
  await turn(state, guest, async () => {
    await openCamp(state, guest);
    await selectTab(state, guest, 'Main');
    await run.after(guest, draw => content(draw, 'MainBell')?.disabled === false && views.signSays(draw)
      && !views.alarmSign(draw), 'the guest can ring the bell');
    await activate(state, guest, campContent + 'MainBell');
  });
  const alarm = [listener, guest];
  const signs = await Promise.all(alarm.map(peer => run.after(peer, draw => views.alarmSign(draw)
    && views.signSays(draw), peer.role + ' sees the sign of the alarm')));
  assert.deepEqual(signs.map(draw => draw.input.campWindow?.Open === true), [false, true],
    'one player reads the sign in the HUD and one in the camp window');
  const [far, near] = signs.map(draw => actor(draw.input).X);
  assert(far - near > 1000, 'the two survivors stand apart: ' + near + ' and ' + far);
  await hostSteps(state, host, host, row => camp7.workOf(row, sawmillId).Inside === 0, 'the lumberjacks come out',
    15_000);
  convergences.push(await converge(state, 'the alarm'));
  pictures.push(...await Promise.all(alarm.map(peer => shot(state, peer, 'buildings-alarm-' + peer.role,
    (row, draw) => views.alarmSign(draw) && views.signSays(draw)))));
  const rung = both.map(peer => {
    const seen = rows[peer.role]();
    camp7.judgeInside(seen);
    return eventsSince(seen, first[state.peers.indexOf(peer)].input.frame, 'AlarmRung', 'main').length;
  });
  assert.deepEqual(rung, [1, 1], 'one AlarmRung for both');
  return run.finish(state, id, both, start, {lists: lists.map(draw => draw.drawFrame),
    jobClicks: jobClicks.map(clickRecord), panels, queue, queueClicks: queueClicks.map(clickRecord), carried,
    signs: signs.map(draw => draw.drawFrame), stands: [far, near], rung, convergences, steps: state.steps}, pictures);
}

// ---------------------------------------------------------------------------------------------------------------
// Budget: session allowance plus, per selected case, its allowance and the reset allowance.

const sessionAllowanceMs = 180_000;
const resetAllowanceMs = 30_000;
// The plan's starting values. The 07-27 rule (the slower measured headless LAN analog x 1.4 + 60 000 ms, rounded up
// to 10 000 ms; runs 278e6f8c and 93a4dd06) gives less: races 31 870 -> 110 000, orders 47 172 -> 130 000. The
// four-player variants keep 480 000 ms for Phase 11.
const caseAllowanceMs = {
  'camp.lan.purchase': 360_000,
  'camp.lan.sales': 360_000,
  'camp.lan.sites': 360_000,
  'camp.lan.buildings': 360_000,
  'camp.lan.purchase.four-player': 480_000,
  'camp.lan.sales.four-player': 480_000,
  'camp.lan.sites.four-player': 480_000,
  'camp.lan.buildings.four-player': 480_000,
};

function budgetMs(ids) {
  if (!Array.isArray(ids) || !ids.length) throw new Error('RENDERED_BUDGET_SELECTION');
  let total = sessionAllowanceMs;
  for (const id of ids) {
    if (!Object.hasOwn(caseAllowanceMs, id)) throw new Error('RENDERED_BUDGET_CASE ' + id);
    total += caseAllowanceMs[id] + resetAllowanceMs;
  }
  return total;
}

const bodies = {purchase, sales, sites, buildings};

module.exports = {open: context => run.open(context, rolesFor(context.selectedCases ?? [])), reset: run.reset,
  close: run.close, budgetMs, endFiles: run.endFiles, cases: native.tracked(Object.fromEntries(['', variant].flatMap(suffix =>
    Object.entries(bodies).map(([name, body]) => ['camp.lan.' + name + suffix, async state => {
      try { return await body(state, 'camp.lan.' + name + suffix); } finally { stopRecording(state); }
    }])))),
  helpers: {rolesFor, formed, crewSize, publicRow, startCamp, contest, contested, decision, inert, restingFor, quietSince,
    clickRecord, QuietFrames, QuietMs, soldOut, guestSiteHint, purchase, atMax, selectMax, stockDisabled, campPrivacy,
    converge, caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs}};
