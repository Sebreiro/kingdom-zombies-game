'use strict';

// Phase 7 rendered LAN scenarios (07-28): a host and one guest on the development PC, two owned 1280x720 windows on
// one loopback port (06-CONTEXT D-49). Each case has a planned `.four-player` variant run with a host and three
// guests, owned by Phase 10 (07-CONTEXT D-27: four-player testing is Phase 10) and never selected in Phase 7. Only
// the focused peer moves (FoundationInput.WorldAllowed). Contested clicks are made in a fixed order (`contested`): both
// peers read their control enabled from a focused resting draw, the winner clicks and must send, and the loser clicks
// its stale point only once its own draws show the winner's commit (repair-12 review repair12R-WR-01). Cross-peer
// waits assert no delivery latency (B-14).

const assert = require('node:assert/strict');
const run = require('./phase06-rendered.cjs');
const {helpers: native} = require('./phase06-headless.cjs');
const {helpers: camp7} = require('./phase07-headless.cjs');
const {draws} = require('../../tools/lan-checks/rendered.cjs');
const solo = require('./phase07-solo.cjs');
const {shot, hintFits, panelRules, toMain, openCamp, selectTab, withdrawMoney, walkTo, openSite, escapeSite, activate,
  typeText, eventsSince, record, stopRecording, oneCuePerEvent, campContent, sitePanels} = solo.helpers;
const {key, actor} = run;

const pair = ['host', 'guest-1'];
const four = ['host', 'guest-1', 'guest-2', 'guest-3'];
const variant = '.four-player';

function rolesFor(selected) {
  const wide = selected.filter(id => id.endsWith(variant));
  assert(selected.length > 0 && (wide.length === 0 || wide.length === selected.length),
    'one phase07.lan group runs either the host and guest cases or their four-player variants');
  return wide.length ? four : pair;
}

// Public World members that must never carry private state (07-27 privateMembers).
const privateMembers = ['Stamp', 'StashMoney', 'Foods', 'ItemId', 'Quick'];

// T-07-139: every judged frame's public World JSON holds no private member, and a frame's camp view is the one of
// its own control epoch. Returns the number of judged frames.
function campPrivacy(rows) {
  for (const frame of rows) {
    const row = frame.input ?? frame;
    const text = JSON.stringify(row.phase06?.World ?? null);
    const leaked = privateMembers.find(name => text.includes('"' + name + '"'));
    if (leaked) throw new Error('CAMP_PRIVACY ' + leaked);
    const camp = row.phase06?.Views?.camp;
    if (camp && camp.Epoch !== row.phase06.epoch) throw new Error('CAMP_PRIVACY camp');
  }
  return rows.length;
}

// The site hint a guest's world help must show (UA-6, 07-31 Run 2 F42): with every panel closed it names the nearest
// site in reach, which is the first of the hint draw's Reach and the site E opened first (`seen`, from openSite); its
// text uses the title that site's panel drew. Anything else fails with CAMP_HINT.
function guestSiteHint(hintDraw, seen) {
  const nearest = hintDraw?.input?.campWindow?.Reach?.[0];
  if (!nearest || seen?.site !== nearest || seen.reach?.[0] !== nearest || typeof seen.title !== 'string'
    || !seen.title) {
    throw new Error('CAMP_HINT nearest ' + nearest + ' opened ' + seen?.site);
  }
  return run.copy('camp.hint.site', {site: seen.title});
}

// Finds the one accepted click of a contest, or fails with CAMP_CONTEST before any loser is derived (07-29
// 1E-IN-06: no accepted click once read clicks[2] and threw a TypeError with the wrong diagnosis).
function winnerIndexOf(statuses) {
  const winners = statuses.filter(status => status === 'Accepted').length;
  if (winners !== 1) throw new Error('CAMP_CONTEST ' + winners + ' winners');
  return statuses.indexOf('Accepted');
}

// The judgment of one contested purchase (D-12, D-14, AC-07 two-player form): exactly one winner
// charged once at the price, the loser uncharged; a sent losing request (its draws after the click showed it sent)
// has a denial receipt, an unsent one a corrected view. Anything else fails with CAMP_CONTEST.
function contest({winner, loser, sent, receipt, before, after, price, accepted, denials, corrected}) {
  const fail = detail => { throw new Error('CAMP_CONTEST ' + detail); };
  if (accepted.length !== 1) fail(accepted.length + ' winners');
  if (accepted[0] !== winner) fail('winner ' + accepted[0] + ' is not ' + winner);
  const charged = role => before[role] - after[role];
  if (charged(winner) !== price) fail('winner ' + winner + ' charged ' + charged(winner));
  if (charged(loser) !== 0) fail('loser ' + loser + ' charged ' + charged(loser));
  if (sent && !denials.includes(receipt)) fail('denial ' + receipt);
  if (!sent && corrected !== true) fail('uncorrected');
  return {winner, loser, price, path: sent ? 'denied' : 'corrected', receipt};
}

const world = row => row.phase06.World;
const header = row => camp7.header(row);
const money = row => camp7.money(row);

function formed(row, session, count) {
  return row.snapshot?.SessionId === session && row.snapshot.Participants.length === count
    && row.snapshot.Participants.every(entry => entry.Ready) && row.phase06.World.Actors.length >= 8;
}

// The host enters with the fixture and each guest joins by address; every peer sees the formed session, and the
// first rows pass the Phase 6 scope isolation check and campPrivacy.
async function startCamp(state, mode) {
  const [host, ...guests] = state.peers;
  const entered = await run.enter(state, host, mode);
  const session = entered.snapshot.SessionId;
  for (const peer of guests) await run.join(state, peer, session);
  const first = await Promise.all(state.peers.map(peer => run.committed(peer,
    row => formed(row, session, state.peers.length), peer.role + ' sees the formed camp session')));
  run.privacy(first.map(draw => draw.input), state.peers);
  campPrivacy(first);
  return {host, guests, session, first, rows: Object.fromEntries(state.peers.map((peer, index) => [peer.role,
    record(state, peer, first[index].input)]))};
}

// The public camp collections of one frame, after the privacy check every judged frame passes.
function publicRow(row) {
  campPrivacy([row]);
  const {Elapsed, Clock, Sites, Portals, Plants, Wildlife, People, Guards, CampEvents} = row.phase06.World;
  return {frame: row.frame, phase06: {World: {Elapsed, Clock, Sites, Portals, Plants, Wildlife, People, Guards,
    CampEvents}}};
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
        .filter(row => row.phase06.World.Elapsed > base)]));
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

// The first of a peer's draws after its resting draw that decides its click: the pending copy drawn, or a receipt of
// `kind` newer than the resting draw's `sequence` (a host's own request has no pending draw), means it sent a request;
// the control drawn no longer enabled without either means it did not. Null while the control is still enabled and
// nothing is decided.
function decision(rows, path, kind, pending, sequence) {
  for (const draw of rows) {
    const action = draw.input?.runAction;
    if (draw.controls.some(entry => entry.visible && entry.text === pending)) return {sent: true, drawFrame: draw.drawFrame};
    if (action?.kind === kind && (action.sequence ?? 0) > sequence) return {sent: true, drawFrame: draw.drawFrame};
    if (!enabledAt(draw, path)) return {sent: false, drawFrame: draw.drawFrame};
  }
  return null;
}
const clickOutcome = (rows, path, kind, pending, sequence) => decision(rows, path, kind, pending, sequence)?.sent ?? null;

// The number of the loser's draws after its stale click, failing with CAMP_CONTEST on the first that shows the pending
// copy or a receipt of `kind` newer than `sequence` (the sequence drawn when the click was sent).
function quietSince(rows, path, kind, pending, sequence, role) {
  for (const draw of rows) {
    const action = draw.input?.runAction;
    if (draw.controls.some(entry => entry.visible && entry.text === pending)
      || (action?.kind === kind && (action.sequence ?? 0) > sequence)) {
      throw new Error('CAMP_CONTEST ' + role + ' stale click sent at ' + draw.drawFrame);
    }
  }
  return rows.length;
}

// An unsent contested sale's corrected view: the food's stock 0, Sell disabled and the selected-food empty line
// `camp.food.empty.selected` in SaleFeedback. Fruit and berries stay in the stash, so the all-stock-zero heading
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
// Case 1: a guest recruit, host recruits to a full fireside, and the involuntary overflow after the guest leaves.

async function purchase(state, id) {
  const start = state.input.records.length;
  state.steps = [];
  const {host, guests, first, rows} = await startCamp(state, 'camp');
  const rules = camp7.content(state.root);
  const price = camp7.recruitPrice(rules);
  const [buyer] = guests;
  const leaver = guests.at(-1);
  // The guest spawns away from the main building, so it walks there before its hint is judged (07-31 Run 2 F40).
  const hint = await turn(state, buyer, async () => {
    const reach = await toMain(state, buyer);
    return run.after(buyer, draw => draw.input.campWindow?.AtMainBuilding === true
      && hintFits(draw, run.copy('camp.hint.main')), 'the guest hint at the main building', reach.drawFrame - 1);
  });
  for (const peer of [buyer, host]) await turn(state, peer, async () => {
    await openCamp(state, peer);
    await withdrawMoney(state, peer, 1);
  });
  const convergences = [];
  // The guest's recruit: its own carried money pays; the host's stays.
  const before = await turn(state, buyer, () => selectTab(state, buyer, 'People'));
  const hostBefore = money(run.last(host).input);
  await activate(state, buyer, campContent + 'RecruitButton');
  const bought = await run.committed(buyer, row => header(row)?.Population === header(before.input).Population + 1,
    'the guest recruit commits', before.drawFrame);
  assert.equal(money(before.input) - money(bought.input), price, 'guest carried money falls by the price');
  assert.equal(money(run.last(host).input), hostBefore, 'host carried money unchanged');
  const events = eventsSince(rows.host(), first[0].input.frame);
  assert.deepEqual(events.map(event => event.Kind).sort(), ['Payment', 'Recruited'], 'one Payment, one Recruited');
  const recruit = events.find(event => event.Kind === 'Recruited').Subject;
  convergences.push(await converge(state, 'guest recruit'));
  const hostPeople = await turn(state, host, async () => {
    await selectTab(state, host, 'People');
    return run.after(host, draw => draw.controls.some(entry => entry.visible
      && entry.path === campContent + 'Roster/RosterRows/Survivor_' + recruit)
      && header(draw.input)?.Population === header(bought.input).Population, 'the host roster shows the recruit');
  });
  // The host recruits until the fireside is full.
  const hostRecruits = [];
  for (let count = 0; count < 16; count++) {
    const now = run.last(host);
    const button = now.controls.find(entry => entry.visible && entry.path === campContent + 'RecruitButton');
    if (!button || button.disabled) break;
    if (money(now.input) < price) break;
    await activate(state, host, campContent + 'RecruitButton');
    const done = await run.committed(host, row => header(row)?.Population === header(now.input).Population + 1,
      'host recruit', now.drawFrame);
    hostRecruits.push(done.input.frame);
    convergences.push(await converge(state, 'host recruit ' + count));
  }
  const fullText = draw => run.copy('camp.people.recruit-blocked.fireside', {count: header(draw.input).Fireside,
    limit: header(draw.input).FiresideLimit});
  const full = await Promise.all(state.peers.filter(peer => peer === host || peer === buyer).map(peer =>
    shot(state, peer, 'purchase-full-' + peer.role, (row, draw) => draw.controls.some(entry => entry.visible
      && entry.path === campContent + 'RecruitButton' && entry.disabled) && draw.controls.some(entry => entry.visible
      && entry.text === fullText(draw)))));
  const recruited = eventsSince(rows.host(), first[0].input.frame, 'Recruited');
  const cues = {host: oneCuePerEvent(rows.host(), recruited), [buyer.role]: oneCuePerEvent(rows[buyer.role](),
    recruited)};
  // The leaving guest returns to the menu through the Escape order; its survivor stays, unassigned (UIC-14, AC-13).
  const leaverControl = run.last(leaver).input.phase06.control;
  const population = header(run.last(host).input).Population;
  await turn(state, leaver, () => run.menu(state, leaver));
  const overflow = await shot(state, host, 'purchase-overflow', (row, draw) => {
    const camp = header(row);
    const person = camp7.person(row, leaverControl);
    return camp && camp.Fireside === camp.FiresideLimit + 1 && camp.Population === population
      && person?.Role === 'unassigned' && !person.ControllerSlot && draw.controls.some(entry => entry.visible
      && entry.path === campContent + 'RecruitButton' && entry.disabled) && draw.controls.some(entry => entry.visible
      && entry.text === fullText(draw));
  });
  campPrivacy([overflow.draw, ...full.map(picture => picture.draw)]);
  return run.finish(state, id, [host, buyer], start, {hint: hint.drawFrame, recruit, events,
    hostPeople: hostPeople.drawFrame, hostRecruits, convergences, cues, leaver: leaver.role,
    overflow: header(overflow.draw.input), steps: state.steps}, [...full, overflow]);
}

// ---------------------------------------------------------------------------------------------------------------
// Case 2: the live clamp and the contested Sell (D-13, D-14).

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
  const statuses = clicks.map(entry => entry.receipt?.runAction?.status ?? null);
  const accepted = clicks.filter((_, index) => statuses[index] === 'Accepted').map(entry => entry.peer.role);
  const [won, lost] = clicks;
  winnerIndexOf(statuses);
  const corrected = Number.isSafeInteger(lost.corrected);
  const after = Object.fromEntries(state.peers.map(peer => [peer.role, money(run.last(peer).input)]));
  const judged = {...contest({winner: won.peer.role, loser: lost.peer.role, sent: lost.sent, receipt: statuses[1],
    before: carried, after, price: 0, accepted, denials: ['StaleQuote'], corrected}), clicks: clicks.map(clickRecord)};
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
    clamp: clamped.input.campWindow, before, statuses, judged, corrected, proceeds, cues, denied,
    stash: [stashBefore, stashAfter], maxDisabled, convergences, steps: state.steps}, [clampShot, ...pictures]);
}

// ---------------------------------------------------------------------------------------------------------------
// Case 3: the contested left.wall.1 order and the shared work progress (D-12, D-14, D-15).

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
  // With several sites in reach the world hint names the nearest one, the site E opens (UA-6; FoundationCamp-
  // Interaction.ReachId). At left.wall.1 that is left.tower.1, which comes into reach first (07-31 Run 2 F42).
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
  const statuses = clicks.map(entry => entry.receipt?.runAction?.status ?? null);
  const [won, lost] = clicks;
  winnerIndexOf(statuses);
  const corrected = Number.isSafeInteger(lost.corrected);
  await Promise.all(state.peers.map(peer => run.committed(peer, row => camp7.site(row, wall)?.State === 'Frame'
    || camp7.site(row, wall)?.Order === 'Construction', peer.role + ' sees the order')));
  const after = Object.fromEntries(state.peers.map(peer => [peer.role, money(run.last(peer).input)]));
  const judged = {...contest({winner: won.peer.role, loser: lost.peer.role, sent: lost.sent, receipt: statuses[1],
    before: carried, after, price: tier.price,
    accepted: clicks.filter((_, index) => statuses[index] === 'Accepted').map(entry => entry.peer.role),
    denials: ['OrderInProgress', 'NotEligible', 'Blocked'], corrected}), clicks: clicks.map(clickRecord)};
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
  const completions = state.peers.map(peer => eventsSince(rows[peer.role](), first[state.peers.indexOf(peer)].input
    .frame, 'OrderCompleted', wall).length);
  assert(completions.every(count => count === 1), 'one OrderCompleted on each peer');
  const woods = state.peers.map(peer => solo.helpers.allPlays(rows[peer.role]()).filter(entry =>
    /wood-complete/.test(entry)).length);
  assert(woods.every(count => count === 1), 'one complete-wood entry on each peer');
  const finals = await Promise.all(state.peers.map(peer => shot(state, peer, 'sites-completed-' + peer.role, row =>
    camp7.site(row, wall)?.State === 'Completed')));
  return run.finish(state, id, state.peers, start, {title, seen, guestHint, statuses, judged, corrected, orderEvents,
    payments, denied, working: working.frame, during, work: work.map(draw => draw.drawFrame), completed: completed.frame,
    done: done.map(draw => draw.drawFrame), completions, woods, steps: state.steps}, [...opened, ...finals]);
}

// ---------------------------------------------------------------------------------------------------------------
// Budget: session allowance plus, per selected case, its allowance and the reset allowance.

const sessionAllowanceMs = 180_000;
const resetAllowanceMs = 30_000;
// The plan's starting values. The 07-27 rule (the slower measured headless LAN analog x 1.4 + 60 000 ms, rounded up
// to 10 000 ms; runs 278e6f8c and 93a4dd06) gives less: races 31 870 -> 110 000, orders 47 172 -> 130 000. The
// four-player variants keep 480 000 ms for Phase 11.
const caseAllowanceMs = {
  'phase07.lan.purchase': 360_000,
  'phase07.lan.sales': 360_000,
  'phase07.lan.sites': 360_000,
  'phase07.lan.purchase.four-player': 480_000,
  'phase07.lan.sales.four-player': 480_000,
  'phase07.lan.sites.four-player': 480_000,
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

const bodies = {purchase, sales, sites};

module.exports = {open: context => run.open(context, rolesFor(context.selectedCases ?? [])), reset: run.reset,
  close: run.close, budgetMs, cases: native.tracked(Object.fromEntries(['', variant].flatMap(suffix =>
    Object.entries(bodies).map(([name, body]) => ['phase07.lan.' + name + suffix, async state => {
      try { return await body(state, 'phase07.lan.' + name + suffix); } finally { stopRecording(state); }
    }])))),
  helpers: {rolesFor, startCamp, contest, contested, clickOutcome, decision, inert, restingFor, quietSince,
    clickRecord, QuietFrames, QuietMs, soldOut, winnerIndexOf, guestSiteHint, purchase, atMax, selectMax, stockDisabled, campPrivacy, converge,
    caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs}};
