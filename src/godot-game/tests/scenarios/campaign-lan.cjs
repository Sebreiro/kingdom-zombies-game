'use strict';

// The window rows of the zombie campaign for a host and one guest, group `campaign.lan`: two owned windows of
// 1280 x 720 on one loopback port. Each row has a planned `.four-player` variant with three guests for the test of the
// whole game with four players; it is never selected before. Only the window in front takes input, so a player gets the
// focus before each of his actions, and no step needs it in both windows at once. The host moves the time without the
// focus. The judges and the physical helpers are in campaign-window.cjs. No row states how fast a message arrives.

const assert = require('node:assert/strict');
const dgram = require('node:dgram');
const run = require('./survivors-rendered.cjs');
const {helpers: native} = require('./survivors-headless.cjs');
const {helpers: camp} = require('./camp-solo.cjs');
const {helpers: {rolesFor}} = require('./camp-lan.cjs');
const {helpers: {siteX, money}} = require('./camp-headless.cjs');
const {helpers: base} = require('./campaign-headless.cjs');
const {helpers: lan} = require('./campaign-headless-lan.cjs');
const {helpers: window} = require('./campaign-solo.cjs');

const {key} = run;
const {reading, requireRule, requireTime, resetRun, closeCampaign, fightTo, pass, portalHit} = base;
const {paths, windowIo, shot, found, extent, after, picturePixels, playersOf, drawMark, drawsSince, drawRow, takesKey,
  textFits, cardOf} = window;

const variant = '.four-player';
const newest = peer => run.last(peer).drawFrame;

// The focus first, then the input of this player.
async function turn(state, peer, action) {
  await run.focus(state, peer);
  return action();
}
const walk = (state, peer, x, label, options = {}) => turn(state, peer, () => window.walk(state, peer, x, label,
  {...options, host: state.peers[0]}));
const everyone = (state, action) => Promise.all(state.peers.map(action));

// One picture of each player, with the same rule for all. Taking a picture needs no focus.
const allShots = (state, label, rule) => everyone(state, peer => shot(state, peer, label,
  (row, draw) => rule(row, draw, peer), newest(peer)));

// The host opens a run and the guests join by address. From here on every draw of a guest is searched at the end.
async function session(state, mode) {
  const [host, ...guests] = state.peers;
  [state.steps, state.earlierSteps] = [[], []];
  state.marks = new Map(guests.map(peer => [peer, drawMark(peer)]));
  const first = await window.enter(state, host, mode);
  for (const guest of guests) await run.join(state, guest, first.input.snapshot.SessionId);
  return {host, guests, first, identity: await lan.identities(state, state.peers)};
}

// Looks for hidden facts in every draw of every guest and writes the evidence.
async function finish(state, id, start, observations, pictures) {
  const {Secret} = await base.freshAudit(state, state.peers[0]);
  const names = lan.hiddenNames(base.auditRows(state.peers[0]));
  const searched = {};
  for (const [guest, mark] of state.marks) {
    searched[guest.role] = drawsSince(guest, mark, draw => {
      lan.hiddenFacts(guest.role, draw.input, names, [Secret, 'wave.']);
      return 1;
    }).length;
    assert(searched[guest.role] > 0, guest.role + ' has draws');
  }
  lan.noGuestAudit(state.peers);
  return run.finish(state, id, state.peers, start, {...observations, searched,
    steps: base.allSteps(state)}, pictures);
}

// ---------------------------------------------------------------------------------------------------------------
// campaign.lan.night

const {NightAt, WarnAt, CrowdFrom, CrowdUntil, HitLateMs, BeforeWall, BehindWall} = window.nightTimes;
const [Warriors, Beyond, ChunkMs, SettleMs] = [24, 77_000, 30_000, 20_000];
const requireTokens = (state, {draw}, picture) => requireRule('tokensSpread', window.tokensSpread(draw, picture,
  playersOf(draw, draw.input.campaign.Map)));

// The tokens and every marker of a picture, on the strip and on the open map.
function requireMaps(state, pictures, label) {
  for (const picture of pictures) {
    window.requireMarkers(state, picture, label);
    requireTokens(state, picture, picturePixels(state, picture));
  }
}

// Host time in short parts. Every player must be read all the time, or one of them has minutes to read at once.
async function forward(state, target, edges) {
  const [host] = state.peers;
  while (reading(host).now < target) {
    await fightTo(state, host, Math.min(target, reading(host).now + ChunkMs), edges);
    await lan.caughtUp(state, state.peers);
    state.peers.forEach(run.last);
  }
}

// Host time in steps, and the last part in real time, so that the figures of the guests are there in time.
async function approach(state, target, edges) {
  await forward(state, target - SettleMs, edges);
  await everyone(state, peer => after(peer, row => reading.of(row).now >= target, 'the way to ' + target, 0,
    SettleMs + 20_000));
  await everyone(state, peer => window.present(peer));
}

// The largest crowd in the view of one player. The picture can come late once, then the next draw gives it.
async function crowdPicture(state, peer, until) {
  const crowd = draw => window.crowdDrawn(draw) === null;
  const saved = new Set();
  let picture = null;
  while (!picture && reading.of(run.last(peer).input).now < until) {
    await run.after(peer, draw => crowd(draw) || reading.of(draw.input).now >= until, 'the crowd at the wall', 0,
      until - CrowdFrom + 10_000);
    try { picture = await shot(state, peer, 'campaign-lan-night-crowd', (row, draw) => crowd(draw)); }
    catch (error) { if (!window.PictureLate.test(error.message)) throw error; }
    const {drawFrame} = picture?.draw ?? run.last(peer);
    for (let frame = drawFrame - 1; frame <= drawFrame + 6; frame++) saved.add(frame);
  }
  if (!picture) throw new Error('CAMPAIGN_VIEW_EMPTY ' + peer.role + ' ' + window.crowdDrawn(run.last(peer)));
  return {picture, saved};
}

// What all players see at one host time inside a span: the same public world and the moon at the same place.
const MoonPixels = 1;
function sameNight(state, marks, [from, to]) {
  const rows = Object.fromEntries(state.peers.map(peer => [peer.role, drawsSince(peer, marks.get(peer), draw => {
    const {now} = reading.of(draw.input);
    const row = now >= from && now <= to ? lan.publicRow(draw.input) : undefined;
    return row && {...row, Sky: draw.input.campaign.Sky};
  })]));
  const same = lan.agreement(rows);
  if (!same) throw new Error('CAMPAIGN_CONVERGE no common time of the night');
  const moons = Object.values(rows).map(list => list.find(row => row.Elapsed === same.Elapsed).Sky);
  const {X} = moons[0];
  assert(moons.every(sky => sky.Body === 'moon' && Math.abs(sky.X - X) <= MoonPixels), 'one moon on all screens: '
    + JSON.stringify(moons));
  assert(same.zombies.length >= 3, 'the zombies at the wall');
  return {...same, moons: moons.map(sky => sky.X)};
}

async function night(state, id) {
  const start = state.input.records.length;
  const {host, guests: [guest], first, identity} = await session(state, 'camp-siege');
  const {peers} = state;
  const content = base.campaignContent(state.root);
  const edges = base.clockEdges(content, CrowdUntil);
  const now = () => reading(host).now;
  const count = peers.length;

  // At one place the tokens stand side by side, and away from each other each one stands at its true place.
  for (const [index, peer] of peers.entries()) await walk(state, peer, -2000 - index * 100, 'the meeting place');
  const together = await allShots(state, 'campaign-lan-together', (row, draw) => window.rosterFits(draw, count));
  requireMaps(state, together, 'together');
  const roster = Object.fromEntries(together.map(({draw}, index) => [peers[index].role, window.rosterBottom(draw)]));
  const wall = side => siteX(content, side + '.wall.1');
  await walk(state, host, wall('left') + 2000, 'the left wall');
  await walk(state, guest, wall('right') - 2000, 'the right wall');
  const apart = await allShots(state, 'campaign-lan-apart', (row, draw) => window.rosterFits(draw, count));
  requireMaps(state, apart, 'apart');

  // The map of the host stays open while the guest plays, and shows what the guest finds.
  await turn(state, host, () => window.openMap(state, host));
  const mark = drawMark(host);
  await after(host, (row, draw) => draw.focused && !!found(draw, paths.map), 'the map in front');
  await walk(state, guest, Beyond, 'the first right portal');
  const portal = row => row.campaign.Map.Markers.some(({Kind}) => Kind === 'portal');
  const known = await allShots(state, 'campaign-lan-map', (row, draw, peer) => portal(row)
    && !!found(draw, paths.map) === (peer === host) && draw.focused === (peer === guest));
  requireMaps(state, known, 'portal');
  await run.focus(state, host);
  const kept = drawsSince(host, mark, window.mapRow);
  requireRule('mapKept', window.mapKept(kept));
  await window.closeMap(state, host, window.MapKey);
  await walk(state, guest, 2000, 'the camp');

  const camped = await turn(state, host, async () => window.buyWarriors(state, host, Warriors,
    window.supplied(reading(host), (await base.freshAudit(state, host)).Warriors, Warriors)));
  await lan.caughtUp(state, peers);
  const atWall = async (way, label) => {
    for (const [index, peer] of peers.entries()) await walk(state, peer, wall('left') + way + index * 300, label);
  };
  await atWall(BeforeWall, 'the place before the wall');
  await approach(state, WarnAt, edges);
  const warned = await everyone(state, peer => window.eveningClock(state, peer));

  // Five seconds of the evening without a zombie, for the comparison with the night.
  const quietMarks = new Map(peers.map(peer => [peer, drawMark(peer)]));
  const quiet = now();
  await everyone(state, peer => after(peer, row => reading.of(row).now >= quiet + 5400, 'five seconds of the evening', 0,
    20_000));
  const evening = Object.fromEntries(peers.map(peer => [peer.role, window.frameTimes(drawsSince(peer,
    quietMarks.get(peer), drawRow), quiet + 200, quiet + 5200)]));
  assert(Object.values(evening).every(({zombies}) => zombies === 0), 'no zombie stands in the evening view');
  for (const peer of peers) await walk(state, peer, -4000, 'the fire');

  // The hits of the solo night that bring the crowd. Two players need 16 s for the way to the wall, so they go there
  // before the last hit. The first runners are there already, so they wait behind it until the night begins.
  const hits = [];
  const planned = window.nightHits.filter(({spare}) => !spare);
  for (const {at: when, id: target} of planned) {
    if (when === planned.at(-1).at) await atWall(BehindWall, 'the place behind the wall');
    await forward(state, when, edges);
    const {at} = await portalHit(state, host, target, 1);
    hits.push({id: target, at: requireTime(at, when, when + HitLateMs, 'the hit on ' + target)});
  }
  const heard = new Map(peers.map(peer => [peer, {mark: drawMark(peer), known: run.last(peer).input.campCues ?? []}]));
  await forward(state, NightAt - 1000, edges);
  const cues = Object.fromEntries(await everyone(state, async peer => {
    const dark = await after(peer, row => reading.of(row).now >= NightAt + 500, 'nightfall', 0);
    const {mark: from, known: old} = heard.get(peer);
    requireRule('nightSound ' + peer.role, window.nightSound(drawsSince(peer, from, window.cueRow), old, NightAt));
    return [peer.role, (dark.input.campCues ?? []).filter(cue => !old.includes(cue))];
  }));
  await atWall(BeforeWall, 'the place before the wall');
  await approach(state, CrowdFrom, edges);

  // The crowd comes to the wall in real time, in both windows at once.
  const marks = new Map(peers.map(peer => [peer, drawMark(peer)]));
  const crowds = await everyone(state, peer => crowdPicture(state, peer, CrowdUntil));
  await everyone(state, peer => after(peer, row => reading.of(row).now >= CrowdUntil, 'the end of the crowd', 0,
    CrowdUntil - CrowdFrom + 20_000));
  const draws = new Map(peers.map(peer => [peer, drawsSince(peer, marks.get(peer), drawRow)]));
  const span = window.busiestSpan(draws.get(host), CrowdFrom, CrowdUntil, 10_000);
  const crowded = Object.fromEntries(peers.map((peer, index) => [peer.role, window.crowdTimes(draws.get(peer), ...span,
    crowds[index].saved)]));
  const same = sameNight(state, marks, span);
  return finish(state, id, start, {first: first.drawFrame, identity, roster, kept: kept.length, camped, evening, hits, cues,
    span, crowded, same}, [...together, ...apart, ...known, ...warned, ...crowds.map(({picture}) => picture)]);
}

// ---------------------------------------------------------------------------------------------------------------
// campaign.lan.rally

// The road between a guest and the host. While it is held, everything of the guest arrives and nothing of the host
// does, so the guest looks at an old offer for as long as the row needs it. Without this only the speed of the network
// could decide whether a guest presses at an old offer. The host has the state of the run, so his offer is never old. A
// guest that hears nothing for 2 s counts as cut off, and then E does nothing. So the hold is shorter than that.
const HoldMs = 1900;
async function openRoad(port, limitMs = HoldMs, clock = Date.now) {
  const front = dgram.createSocket('udp4');
  const guests = new Map();
  const waiting = [];
  let heldAt = null;
  const release = () => {
    const ms = heldAt === null ? 0 : clock() - heldAt;
    heldAt = null;
    for (const send of waiting.splice(0)) send();
    if (ms > limitMs) throw new Error('CAMPAIGN_ROAD held for ' + ms + ' ms');
    return ms;
  };
  front.on('message', (bytes, from) => {
    const name = from.address + ':' + from.port;
    let back = guests.get(name);
    if (!back) {
      back = dgram.createSocket('udp4');
      guests.set(name, back);
      back.on('error', () => {});
      back.on('message', answer => {
        const send = () => front.send(answer, from.port, from.address);
        if (heldAt === null) send();
        else waiting.push(send);
      });
    }
    back.send(bytes, port, '127.0.0.1');
  });
  await new Promise((resolve, reject) => {
    front.once('error', reject);
    front.bind(0, '127.0.0.1', resolve);
  });
  front.on('error', () => {});
  return {port: front.address().port, hold: () => { heldAt ??= clock(); }, release,
    close: () => [front, ...guests.values()].forEach(socket => socket.close())};
}

const [Rally, FirstPortal, SquadSize, SendKind, RecallKind] = ['left.rally', 'left.portal.1', 8, 'camp-assault',
  'camp-recall'];
const [SquadOut, OutOfReach] = ['campaign.rally.blocked.out', 'campaign.rally.blocked.reach'];
const offer = peer => run.last(peer).input.campaign.Rally;
const purse = peer => money(run.last(peer).input) ?? 0;

// Only warriors who are still on their way or without their weapons get ready with time. Fewer warriors than a squad
// needs, no money and no target stay as they are.
const SquadReadyMs = 120_000;
function notCured(rally) {
  if (!rally?.Reason) return null;
  const short = ['campaign.rally.blocked.ready', 'campaign.rally.blocked.none'].includes(rally.Reason);
  if (short && rally.Stationed >= rally.Needed) return null;
  return rally.Reason + (short ? ' with ' + rally.Stationed + ' of ' + rally.Needed + ' warriors' : '');
}

// E at the rally, by a player whose own focused draw shows an offer that he can use. The tower beside the rally is in
// reach too, so the row of the rally is chosen. The offer must be the one that the case means, or no key is sent.
// Returns the answer of the host. With `opened` the list of targets shows already, and only its row is chosen.
const offered = {[SendKind]: 'None', [RecallKind]: 'Out'};
async function pressOffer(state, peer, kind, opened = false) {
  await run.focus(state, peer);
  const usable = await after(peer, (row, draw) => draw.focused && (opened || takesKey(draw)),
    'an offer that takes the key', 0);
  const before = {offer: usable.input.campaign.Rally, purse: purse(peer), drawFrame: usable.drawFrame};
  if (before.offer?.State !== offered[kind]) {
    throw new Error('CAMPAIGN_CONTEST ' + peer.role + ' sees ' + before.offer?.State + ' before ' + kind);
  }
  await (opened ? run.takeTarget : run.useTarget)(state, peer, 'Rally', Rally);
  return {...before, role: peer.role, answer: native.receipt(state, peer, kind, usable.input, peer.role + ' ' + kind)};
}

// Two players and one squad, in a fixed order. Both see an offer to send. The host presses and wins. The guest presses
// after the draws of the host show the squad, while his own window still shows the old offer. His list opens before the
// road is held, because the hold must be short. A window in the back keeps its list.
async function contestedSend(state, host, guest, road) {
  await window.present(guest);
  await turn(state, guest, async () => {
    await after(guest, (row, draw) => draw.focused && takesKey(draw), 'the offer of the guest', 0);
    await run.openTargets(state, guest);
  });
  const mark = drawMark(guest);
  await after(guest, () => offer(guest)?.State === 'None', 'the last offer before the race');
  let won, lost;
  road.hold();
  try {
    won = await pressOffer(state, host, SendKind);
    won.status = (await won.answer).runAction.status;
    if (won.status !== 'Accepted') throw new Error('CAMPAIGN_CONTEST host ' + won.status);
    won.shown = (await after(host, () => offer(host)?.State === 'Out', 'the squad of the host', 0)).drawFrame;
    lost = await pressOffer(state, guest, SendKind, true);
  } finally {
    won && (won.heldMs = road.release());
    road.release();
  }
  lost.status = (await lost.answer).runAction.status;
  if (lost.status !== 'SquadOut') throw new Error('CAMPAIGN_CONTEST guest ' + lost.status);
  for (const side of [won, lost]) delete side.answer;
  return {won, lost, mark};
}

// A recall whose answer comes when the player has left the rally. While the road is held the guest walks out of the
// reach of the rally, but his window still shows the offer at his old place. The host refuses his E, and this answer
// comes after the states that show him away. So the prompt goes first and the refusal has only the notice slot.
const OutsideReach = 3500;
async function refusedAway(state, host, guest, road) {
  const {Id} = reading(guest).brief.Survivor;
  const {X} = base.rallyOf(reading(host).world, Rally);
  const place = () => reading(host).world.Actors.find(actor => actor.Id === Id).X;
  await turn(state, guest, () => after(guest, (row, draw) => draw.focused && takesKey(draw)
    && offer(guest).State === 'Out', 'the recall of the guest', 0));
  await run.look(state, guest, key.right);
  let asked, heldMs;
  road.hold();
  try {
    await run.press(state, guest, key.right, true);
    try { await after(host, () => place() > X + OutsideReach, 'the guest leaves the rally', 0, 3000); }
    finally { await run.press(state, guest, key.right, false); }
    asked = await pressOffer(state, guest, RecallKind);
    // The answer is judged below. Until then its failure must not end the process.
    asked.answer.catch(() => {});
    await after(guest, (row, draw) => found(draw, paths.rallyOffer)?.text === run.copy('campaign.rally.recalling'),
      'the request of the guest is on its way', 0);
  } finally { heldMs = road.release(); }
  // The figures of the guest are late after the held messages. Only the notice counts here, and it shows for two seconds.
  // All held messages come at once, so a warrior far from the camera can get his figure one draw too late for the
  // picture. The notice still shows then, and the same picture is taken once more. A fault of the notice adds its reason
  // to the message, and then there is no second picture.
  const notice = () => shot(state, guest, 'campaign-lan-rally-notice', (row, draw) =>
    window.refusedInSlot(draw, OutOfReach), asked.drawFrame, Infinity);
  const picture = await notice().catch(error => {
    if (!/changed before its image$/.test(error.message)) throw error;
    return notice();
  });
  const {status} = (await asked.answer).runAction;
  if (status !== 'OutOfReach') throw new Error('CAMPAIGN_CONTEST guest ' + status);
  requireRule('refusedInSlot', window.refusedInSlot(picture.draw, OutOfReach));
  assert.equal(offer(host)?.State ?? base.rallyOf(reading(host).world, Rally).State, 'Out', 'the squad stays out');
  return {picture, heldMs, status, place: place()};
}

const promptOf = rule => (row, draw, peer) => {
  const {Rally: rally} = row.campaign;
  return !!rally && !!rule(rally, draw, peer) && window.promptFits(draw, rally);
};

async function rally(state, id) {
  const start = state.input.records.length;
  const {port} = state;
  const road = await openRoad(port);
  try {
    // The guests join over the road.
    state.port = road.port;
    let opened;
    try { opened = await session(state, 'camp-siege'); }
    finally { state.port = port; }
    return await oneSquad(state, id, start, opened, road);
  } finally { road.close(); }
}

async function oneSquad(state, id, start, {host, guests: [guest], first, identity}, road) {
  const {peers} = state;
  const {X} = base.rallyOf(reading(host).world, Rally);
  const toRally = peer => walk(state, peer, X + (peer === host ? 0 : 500), 'the left rally');
  const ready = label => allShots(state, 'campaign-lan-rally-' + label, (row, draw, peer) => [host, guest].includes(peer)
    ? promptOf((shown, now) => takesKey(now))(row, draw, peer) : null);
  const price = () => offer(host).Price;

  // The guest takes money and finds the portal, the host makes a squad ready.
  const PurseMoney = 100;
  const takeMoney = async peer => {
    await walk(state, peer, 0, 'the main building', {done: () => run.last(peer).input.campWindow?.AtMainBuilding === true});
    await turn(state, peer, async () => {
      await window.campTab(state, peer, 'Stash', PurseMoney);
      await camp.closeCamp(state, peer);
    });
  };
  await takeMoney(guest);
  await walk(state, guest, -76_500, 'the first left portal');
  await after(host, () => base.rallyOf(reading(host).world, Rally).Next === FirstPortal, 'the portal is known', 0);
  await toRally(guest);
  const squad = await turn(state, host, () => window.readyWarriors(state, host, Rally, SquadSize));
  await lan.caughtUp(state, peers);
  await takeMoney(host);
  await toRally(host);
  const offers = await ready('ready');
  const marks = new Map([host, guest].map(peer => [peer, drawMark(peer)]));

  // The guest pays, and both prompts show his squad.
  const before = {guest: purse(guest), host: purse(host)};
  const sent = await pressOffer(state, guest, SendKind);
  assert.equal((await sent.answer).runAction.status, 'Accepted', 'the squad of the guest');
  delete sent.answer;
  const both = (label, rule) => allShots(state, 'campaign-lan-rally-' + label, (row, draw, peer) =>
    [host, guest].includes(peer) ? promptOf(rule)(row, draw, peer) : null);
  const out = await both('out', shown => shown.State === 'Out');
  assert.deepEqual([purse(guest), purse(host)], [before.guest - sent.offer.Price, before.host], 'only the guest pays');

  // A recall while everybody is still inside the border ends the order at once, so one member must be outside.
  const {Orders: [order]} = await base.freshAudit(state, host);
  const beyond = () => reading(host).world.Actors.some(({Id, X: x}) => order.Members.includes(Id)
    && x < reading(host).world.CampLeft - window.RecallOutside);
  // In real time: after a step the figures of the guest would come late, and the way home is short.
  await after(host, beyond, 'a member leaves the camp', 0, 60_000);
  await lan.caughtUp(state, peers);
  const recalled = await pressOffer(state, host, RecallKind);
  assert.equal((await recalled.answer).runAction.status, 'Accepted', 'the host calls the squad of the guest back');
  delete recalled.answer;
  const returning = await both('returning', shown => shown.State === 'Returning' && shown.OnTheWay > 0);
  const same = await lan.converge(state, peers, 'one squad on its way');
  assert.deepEqual([purse(guest), purse(host)], [before.guest - sent.offer.Price, before.host], 'a recall is free');
  await window.passUntil(state, host, 'the way home', () => base.rallyOf(reading(host).world, Rally).State === 'None',
    window.SquadReturnsMs);
  for (const [peer, from] of marks) {
    requireRule('warriorsCounted ' + peer.role, window.warriorsCounted([window.rallyCounts(offers[0].draw),
      ...drawsSince(peer, from, window.rallyCounts)]));
  }
  await window.passUntil(state, host, 'the squad gets ready', () => offer(host) && !offer(host).Reason, SquadReadyMs,
    {hopeless: () => notCured(offer(host))});
  await lan.caughtUp(state, peers);

  // Both see the offer, the host is first, and the guest reads why his squad does not go.
  const {won, lost, mark} = await contestedSend(state, host, guest, road);
  // The held messages leave the figures of the guest behind for longer than the word shows. Only the prompt counts here.
  const refused = await shot(state, guest, 'campaign-lan-rally-refused', (row, draw) => promptOf(shown =>
    shown.State === 'Out' && !!found(draw, paths.rallyMessage))(row, draw), 0, Infinity);

  // Away from the rally and back again: the state of now, and no word of the old key. This must be over before the word
  // would go by itself, so the way is as short as it can be, and the draws of the refusal are judged after it.
  await walk(state, guest, X + 6000, 'away from the rally', {done: () => !found(run.last(guest), paths.rally)});
  await after(guest, (row, draw) => !found(draw, paths.rally), 'the prompt goes away', 0);
  await walk(state, guest, X + 500, 'back to the rally', {done: () => !!found(run.last(guest), paths.rally)});
  const again = await after(guest, (row, draw) => !!found(draw, paths.rally), 'the prompt comes back', 0);
  const told = drawsSince(guest, mark, draw => draw.drawFrame <= refused.draw.drawFrame ? draw : undefined);
  requireRule('refusedInPrompt', window.refusedInPrompt(told, SquadOut));
  const word = {toldAt: told.find(draw => found(draw, paths.rallyMessage)).input.nowMilliseconds,
    backAt: again.input.nowMilliseconds, shows: !!found(again, paths.rallyMessage)};
  requireRule('wordGone', window.wordGone(word));
  assert.deepEqual([purse(guest), purse(host)], [before.guest - sent.offer.Price, before.host - won.offer.Price],
    'only the winner pays');
  const back = await shot(state, guest, 'campaign-lan-rally-back', (row, draw) => promptOf(shown => shown.State === 'Out'
    && !found(draw, paths.rallyMessage))(row, draw), newest(guest), Infinity);
  const purses = [purse(guest), purse(host)];
  const {picture: notice, ...away} = await refusedAway(state, host, guest, road);
  assert.deepEqual([purse(guest), purse(host)], purses, 'a refused recall is free');
  const pictures = [...offers, ...out, ...returning, refused, back, notice];
  return finish(state, id, start, {first: first.drawFrame, identity, squad, sent, order, recalled, returning:
    returning.map(({draw}) => draw.input.campaign.Rally), same, won, lost, price: price(),
  word, away}, pictures);
}

// ---------------------------------------------------------------------------------------------------------------
// campaign.lan.outcomes

const [Melee, MeleeReach, MostBlows, CardTop] = ['fixture.camp.melee', 900, 12, 160];
const screenOf = row => row.campaign?.Outcome?.Screen === true;
const cardTop = draw => { const card = found(draw, paths.card); return card && card.y - card.height / 2; };

// The survivor of a player goes to the stand-in with the club and dies there. Each blow pushes him 0.4 u away
// (specification 17.15), so he comes back when the club does not reach him any more.
async function dieByClub(state, peer) {
  const [host] = state.peers;
  const {Id} = reading(peer).brief.Survivor;
  const club = base.campaignContent(state.root).combat.attacks.find(({attackId}) => attackId === 'weapon.club');
  const placeOf = id => reading(host).world.Actors.find(actor => actor.Id === id).X;
  const gap = () => placeOf(Id) - placeOf(Melee);
  const near = () => gap() > 0 && gap() <= club.reachUnits * 1000;
  await walk(state, peer, placeOf(Melee) + MeleeReach, 'the stand-in with the club');
  const living = () => reading(host).world.People.some(person => person.Id === Id);
  let blows = 0;
  while (living()) {
    if (blows === MostBlows) throw new Error('CAMPAIGN_PLAYER_LIVES ' + peer.role + ' after ' + blows + ' blows');
    if (!near()) await walk(state, peer, placeOf(Melee) + MeleeReach, 'back to the stand-in');
    await run.fixture(state, host, {action: 'fixture-attack', Target: Melee});
    blows++;
    await pass(state, host, club.intervalSeconds * 1000, 'a blow');
  }
  await pass(state, host, 1000, 'the wait before the respawn');
  await run.after(peer, draw => draw.input.spectator?.CanRespawn === true, 'a dead player who watches');
  return {Id, blows};
}
async function respawn(state, peer) {
  const {drawFrame} = await run.focus(state, peer);
  await run.choose(state, peer, run.named('SpectatorCard/Respawn'));
  return drawFrame;
}

async function outcomes(state, id) {
  const start = state.input.records.length;
  const {host, guests, first, identity} = await session(state, 'camp-last-portal');
  const [guest] = guests;
  const {peers} = state;
  await base.gather(state, host);
  // Players who stand close together have their names above each other, so the upper ones reach the card.
  for (const [index, peer] of peers.entries()) await walk(state, peer, -1000 - index * 100, 'the meeting place');

  const cards = lan.watchAll(state, peers, cardOf);
  const wonAt = await window.win(state, host);
  const shown = await cards.read();
  const buttons = [paths.cardContinue, paths.cardMenu];
  const victory = await allShots(state, 'campaign-lan-victory', (row, draw, peer) => peer !== host ? window.guestCard(draw)
    : textFits(draw, window.cardTexts) ?? window.reachable(draw, buttons));
  const days = peers.map(peer => run.last(peer).input.campaign.Outcome.Day);
  assert.deepEqual(days, peers.map(() => 1), 'the same day on all cards');

  // A guest uses the camp window under his card, dies, and comes back with the card still there.
  const camped = await turn(state, guest, async () => {
    await camp.openCamp(state, guest);
    const over = await shot(state, guest, 'campaign-lan-camp', (row, draw) => window.cardAbove(draw,
      'InventoryWorkspace', [paths.cardMenu]));
    await camp.selectTab(state, guest, 'People');
    await camp.closeCamp(state, guest);
    return over;
  });
  const deaths = {[guest.role]: await dieByClub(state, guest)};
  const watching = [await shot(state, guest, 'campaign-lan-watching', (row, draw) => window.cardBesideSpectator(draw))];
  await respawn(state, guest);
  const transfer = await shot(state, guest, 'campaign-lan-transfer', (row, draw) => cardOf(row)
    ? window.cardBelowNotice(draw) : false);
  const settled = await after(guest, (row, draw) => cardOf(row) && !found(draw, 'ControlTransferred')
    && Math.abs(cardTop(draw) - CardTop) <= 1, 'the card back at its place', 0);

  // The host dies too. As a watching player he opens and closes the map and goes on for everybody.
  deaths.host = await dieByClub(state, host);
  await run.focus(state, host);
  const beside = await shot(state, host, 'campaign-lan-watching', (row, draw) => window.cardBesideSpectator(draw)
    ?? window.reachable(draw, buttons));
  watching.push(beside);
  const chosen = await after(host, (row, draw) => window.spectatorChoice(draw) !== null, 'a chosen button', 0);
  await window.openMap(state, host);
  const mapped = await shot(state, host, 'campaign-lan-watching-map', (row, draw) => !!found(draw, paths.map)
    || 'the map does not show');
  const closedMap = await window.closeMap(state, host, window.MapKey);
  const kept = await after(host, (row, draw) => window.spectatorChoice(draw) !== null && draw.drawFrame
    > closedMap.drawFrame, 'a chosen button after the map', 0);
  requireRule('spectatorFocus', window.spectatorFocus(chosen, kept));
  const closing = lan.watchAll(state, peers, row => !cardOf(row));
  await window.dismiss(state, host);
  const closed = await closing.read();

  // The stand-in destroys the main building, and both lose at the same moment.
  await respawn(state, host);
  await after(host, row => !row.spectator?.Visible && !!row.hud, 'the next survivor of the host', 0);
  for (const [index, peer] of peers.entries()) await walk(state, peer, 3000 + index * 500, 'behind the main building');
  const {Outcome: running} = await base.freshAudit(state, host);
  if (running.DefeatAt !== null) throw new Error('CAMPAIGN_RUN_ENDED before the last part');
  const screens = lan.watchAll(state, peers, screenOf);
  const arrows = await window.shootMain(state, host);
  const lost = await screens.read();
  const choices = peer => peer === host ? [paths.defeatNew, paths.defeatLoad, paths.defeatMenu] : [paths.defeatMenu];
  const defeat = await allShots(state, 'campaign-lan-defeat', (row, draw, peer) => {
    if (!screenOf(row)) return false;
    const forbidden = peer === host ? null : [paths.defeatNew, paths.defeatLoad].find(name => found(draw, name));
    if (forbidden) return 'the guest has the button ' + forbidden;
    return textFits(draw, [paths.defeatTitle, paths.defeatText]) ?? window.reachable(draw, choices(peer));
  });
  const facts = defeat.map(({draw}) => { const {Day, Causes, EarlierVictoryDay} = draw.input.campaign.Outcome;
    return {Day, Causes, EarlierVictoryDay}; });
  assert.deepEqual(facts, peers.map(() => ({Day: 1, Causes: ['MainDestroyed'], EarlierVictoryDay: 1})),
    'one end on all screens');

  // Main menu of a guest asks nothing and takes only him away.
  const gone = await turn(state, guest, async () => {
    const {drawFrame} = run.last(guest);
    await run.choose(state, guest, entry => entry.path === paths.defeatMenu);
    return after(guest, row => window.surface(guest) === 'menu' && !row.runMenu?.Open, 'the menu without a question',
      drawFrame);
  });
  await after(host, row => row.snapshot?.Participants.filter(entry => entry.Ready).length === peers.length - 1,
    'the host without the guest', 0);
  const stays = await after(host, (row, draw) => screenOf(row) && !!found(draw, paths.defeat), 'the screen of the host');
  return finish(state, id, start, {first: first.drawFrame, identity, wonAt, shown, days, deaths, settled:
    settled.drawFrame, focus: window.spectatorChoice(kept), closed, arrows, lost, facts, gone: gone.drawFrame, stays:
    stays.drawFrame}, [...victory, camped, ...watching, transfer, mapped, ...defeat]);
}

// ---------------------------------------------------------------------------------------------------------------
// Limits: the start values of the plan. Each is more than 1.4 times the first measured pass of its row.

const [sessionAllowanceMs, resetAllowanceMs, rowMs, variantMs] = [180_000, 30_000, 360_000, 480_000];
const bodies = {night, rally, outcomes};
const caseAllowanceMs = Object.fromEntries([['', rowMs], [variant, variantMs]].flatMap(([suffix, ms]) =>
  Object.keys(bodies).map(name => ['campaign.lan.' + name + suffix, ms])));

function budgetMs(ids) {
  if (!Array.isArray(ids) || !ids.length) throw new Error('CAMPAIGN_BUDGET_SELECTION');
  return ids.reduce((total, id) => {
    if (!Object.hasOwn(caseAllowanceMs, id)) throw new Error('CAMPAIGN_BUDGET_CASE ' + id);
    return total + caseAllowanceMs[id] + resetAllowanceMs;
  }, sessionAllowanceMs);
}

module.exports = {
  open: context => run.open(context, rolesFor(context.selectedCases ?? []), window.prepareFrames),
  reset: state => resetRun(state, state.peers, windowIo),
  close: state => closeCampaign(state, windowIo, run.close),
  budgetMs,
  endFiles: run.endFiles,
  cases: native.tracked(window.limitedRows(Object.fromEntries(['', variant].flatMap(suffix => Object.entries(bodies)
    .map(([name, body]) => ['campaign.lan.' + name + suffix, state => body(state, 'campaign.lan.' + name + suffix)]))),
  caseAllowanceMs)),
  helpers: {rolesFor, notCured, oneSquad, finish, session, contestedSend, refusedAway, pressOffer, openRoad, sameNight, HoldMs,
    dieByClub, respawn, forward, caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs},
};
