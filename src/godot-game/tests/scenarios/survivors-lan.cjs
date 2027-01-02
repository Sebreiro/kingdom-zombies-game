'use strict';

const assert = require('node:assert/strict');
const path = require('node:path');
const run = require('./survivors-rendered.cjs');
const {helpers: native} = require('./survivors-headless.cjs');
const {draws, lines} = require('../../tools/lan-checks/rendered.cjs');
const {entryText, isControlText} = require('../../tools/lan-checks/entry-text.cjs');
const {named, within, key, actor, own, nearby, item, external} = run;
// Rendered LAN on the development PC runs a host and one guest; each case's four-player form is a planned Phase 11
// variant (06-CONTEXT D-49). The forms share their steps, except where `succession` says otherwise.
const pair = ['host', 'guest-1'];
const four = ['host', 'guest-1', 'guest-2', 'guest-3'];
const variant = '.four-player';

function rolesFor(selected) {
  const wide = selected.filter(id => id.endsWith(variant));
  assert(selected.length > 0 && (wide.length === 0 || wide.length === selected.length),
    'one survivors.lan group runs either the host and guest cases or their four-player variants');
  return wide.length ? four : pair;
}

// FoundationSpectator.CameraLimitPixels (07-08), in world pixels: the travel limit ±320 u (16 px per u) minus the half
// viewport the world zoom leaves (640 / WorldCamera.Zoom).
const cameraLimitPixels = 4864;
// The world pixels the 1280 px screen shows at WorldCamera.Zoom (2.5).
const cameraSpanPixels = 1280 / 2.5;
const center = (row, id) => Math.max(-cameraLimitPixels, Math.min(cameraLimitPixels,
  (actor(row, id)?.X - row.survivors.World.OriginX) * 16 / 1000));
const stableCamera = (frame, draw) => frame.input.spectator.Camera === draw.input.spectator.Camera
  && Math.abs(frame.cameraX - draw.cameraX) < 0.02;
const follows = (row, draw, id) => row.spectator?.Followed?.Survivor === id
  && Math.abs(row.spectator.Camera - center(row, id)) < 0.02
  && Math.abs(draw.cameraX - row.spectator.Camera) < 0.02;

// The survivors of a new run. Every player controls one of them, so more players bring no more people (spec 17.9).
const {startingSurvivors} = native.runConfig();

function formed(row, session, count) {
  return row.snapshot?.SessionId === session && row.snapshot.Participants.length === count
    && row.snapshot.Participants.every(entry => entry.Ready)
    && row.survivors.World.Actors.length >= startingSurvivors;
}

async function startLan(state, mode) {
  const [host, ...guests] = state.peers;
  const joined = await run.enter(state, host, mode);
  const session = joined.snapshot.SessionId;
  for (const peer of guests) await run.join(state, peer, session);
  const roster = await Promise.all(state.peers.map(peer => run.committed(peer,
    row => formed(row, session, state.peers.length) && own(row)?.Rows.length >= 3, 'bound recipient view of every role')));
  const rows = roster.map(draw => draw.input);
  run.privacy(rows, state.peers);
  const identities = rows.map(row => ({binding: row.bindingId, player: row.playerId, actor: row.survivors.control}));
  return {host, guests, session, roster, identities};
}

// Every LAN image shows a settled, unclipped view in addition to the case's own state.
const shot = (state, peer, label, predicate, minimumFrame) => run.picture(state, peer, label,
  (row, draw) => run.settledView(draw) && predicate(row, draw), minimumFrame);

async function allPictures(state, label, condition) {
  return Promise.all(state.peers.map(peer => shot(state, peer, label + '-' + peer.role,
    (row, draw) => condition(row, draw, peer))));
}

// The roster names every ready participant 'P{slot} · {label}' in slot order and marks only the receiver's own row
// with ' (You)' after its number (FoundationHud.Project, UI-SPEC player identity markers). Names must be distinct.
function rosterMatches(draw, count) {
  const ready = (draw?.snapshot?.Participants ?? []).filter(entry => entry.Ready).sort((a, b) => a.Slot - b.Slot);
  if (ready.length !== count || new Set(ready.map(entry => entry.Label)).size !== ready.length) return false;
  const rows = (draw.controls ?? []).filter(entry => /^Roster\/Player\d$/.test(entry.path) && entry.visible);
  return rows.length === ready.length && ready.every((entry, index) => rows.find(row => row.path === 'Roster/Player'
    + (index + 1))?.text === 'P' + entry.Slot + (entry.BindingId === draw.bindingId ? ' (You)' : '') + ' · '
    + entry.Label) && rows.filter(row => row.text.includes('(You)')).length === 1;
}

// Spec 3.1 defines u as about a standing survivor's body width; the world draws 1000 subunits (1 u) as 16 world
// pixels, which WorldCamera.Zoom (2.5) enlarges to 40 screen px. A drawn actor's screenX is in screen px.
const bodyWidth = 40;

// The `count` controlled bodies stand at pairwise different drawn X, at least one body width apart.
function spread(draw, count) {
  const bodies = (draw?.actors ?? []).filter(entry => entry.visible).map(entry => entry.screenX);
  return bodies.length === count
    && bodies.every((x, index) => bodies.slice(index + 1).every(other => Math.abs(x - other) >= bodyWidth));
}

// How far each visible player's name is drawn from the middle of that player's own figure, in screen px. A guest draws
// a walking figure a little behind the newest place of its actor (AppearanceTimeline), and the name goes with it. A
// player without a drawn figure has no entry, and a draw that does not tell where the name is gives NaN.
function nameGaps(draw) {
  const survivors = draw?.input?.survivors?.World?.Actors ?? [];
  return (draw?.actors ?? []).filter(entry => entry.visible).flatMap(entry => {
    const id = survivors.find(row => row.BindingId === entry.bindingId)?.Id;
    const figure = (draw.appearance ?? []).find(row => row.kind === 'Actors' && row.visible && row.id === id);
    return figure ? [Math.abs(entry.nameX - figure.screenX)] : [];
  });
}

// The names of one peer over a walk: how many draws were judged and
// the widest gap. The names were right when every gap is under a pixel in enough draws of the walk.
function namesOver(walk) {
  const gaps = walk.map(nameGaps), all = gaps.flat();
  return {draws: gaps.filter(row => row.length > 0).length, widest: all.length ? Math.max(...all) : NaN};
}
const namesKept = names => names.draws >= 10 && names.widest < 1;

// Guest n walks right by at least 1.5 n u of its own position units; the host stays.
const separation = [0, 1500, 3000, 4500];

async function population(state, id) {
  const start = state.input.records.length, count = state.peers.length;
  const {host, guests, session, roster, identities} = await startLan(state, null);
  assert(roster.every(draw => draw.input.survivors.World.Actors.length === startingSurvivors
    && draw.input.survivors.World.Actors.every(entry => !entry.Hostile)));
  const targets = roster.map((draw, index) => ({id: identities[index].actor,
    x: actor(draw.input).X + separation[index]}));
  const movement = [], names = [];
  for (const [index, mover] of guests.entries()) {
    const target = targets[index + 1];
    await run.focus(state, mover);
    const walked = new Map(state.peers.map(peer => [peer, run.last(peer).drawFrame]));
    movement.push(await run.moveUntil(state, mover, key.right, row => actor(row)?.X >= target.x,
      mover.role + ' physically walks its survivor apart'));
    names.push(...state.peers.map(peer => ({walker: mover.role, observer: peer.role,
      ...namesOver(draws(peer).filter(draw => draw.drawFrame > walked.get(peer)))})));
  }
  assert(names.every(namesKept), 'every name stays over its figure ' + JSON.stringify(names));
  const pictures = await allPictures(state, 'population', (row, draw) => formed(row, session, count)
    && targets.every(target => actor(row, target.id)?.X >= target.x)
    && actor(row, targets[0].id)?.X === actor(roster[0].input).X
    && draw.appearance.filter(entry => entry.kind === 'Actors' && entry.visible).length === startingSurvivors
    && draw.appearance.filter(entry => entry.crown).length === count
    && draw.actors.some(entry => entry.local && entry.insideCamera)
    && spread(draw, count) && rosterMatches(draw, count) && profilesBound(draw, state.peers));
  assert.equal(host, state.peers[0]);
  return run.finish(state, id, state.peers, start, {identities, targets, movement, names}, pictures);
}

// Every receiver shows each player's own profile name on that player's participant.
function profilesBound(draw, peers) {
  return peers.every(peer => draw.snapshot.Participants.find(entry => entry.Actor.PlayerId === peer.profile)?.Label
    === run.profileNames[peer.role]);
}

// Ctrl+click in frame-separated native steps: Ctrl is acknowledged, the pointer rests on the cell for a drawn frame,
// and the click is handled while Ctrl is still held for another drawn frame. Run 1's burst (Ctrl, click and release
// delivered within draws 511-513) submitted no quick request at all. `frames` (a native.framesAfter reader) is read
// at every drawn step, so the peer's committed frames stay gap-free while the input is given. Returns the draw the
// click follows.
async function withdraw(state, peer, point, frames) {
  const drawn = () => { frames(); return true; };
  await run.press(state, peer, key.control, true);
  try {
    const before = run.last(peer).drawFrame;
    await run.pointer(state, peer, point);
    const resting = await run.after(peer, drawn, 'drawn with the pointer on the contested cell', before + 1);
    await run.click(state, peer, point);
    await run.after(peer, drawn, 'drawn after the Ctrl click', resting.drawFrame + 1);
    return resting;
  } finally { await run.press(state, peer, key.control, false); }
}

// Whether no item press asked the host for something: there was none, or it met a cell of an older view or came during
// another request, and then the workspace sends nothing.
const sentNothing = press => press === 'none-since-click' || ['token', 'pending'].includes(press.Branch);

// The two ends of the losing click. The host sees the item no more, so a request is denied. But the corrected view can
// reach the loser between the draw with the pointer on the cell and the click; an empty cell sends no request, and then
// no answer can come. The game has handled the click when the release of Ctrl after it was seen, so `later` holds the
// draws after that. The item of the cell never comes back: a cell that still shows in the first of them was there for the
// click too, and then there must be a press. A press that sent a request always waits for its own receipt. Returns that
// receipt, or null for the empty cell.
async function losingEnd(state, peer, {before, frames, mark, later, cell, item: id}, label) {
  const answered = () => quick(frames(), before).length > 0;
  const shows = draw => draw.controls.some(entry => cell(entry) && entry.visible)
    || external(draw.input)?.Rows.some(entry => entry.Id === id) !== false;
  const emptied = draw => {
    const press = run.pressSince(peer, mark);
    return !shows(draw) && sentNothing(press) && (press !== 'none-since-click' || !shows(later()[0]));
  };
  await run.after(peer, draw => later().length > 0 && (answered() || emptied(draw)), label, 0, 15_000);
  return answered() ? native.receipt(state, peer, 'quick', before, label, {frames}) : null;
}

const money = row => row.survivors.Views.status.Header.Hud.Money;

// Every role but the winner shows in its final picture the carried total of its picture from before the conflict.
// Both lists hold one picture per peer, in peer order.
const othersUnchanged = (peers, winner, before, after) => peers.every((peer, index) => peer === winner
  || money(after[index].draw.input) === money(before[index].draw.input));
const quick = (frames, before) => native.receiptsAfter(frames, before)
  .filter(({entry}) => entry.kind === 'quick' && entry.replayed === false).map(({row, entry}) => ({frame: row.frame,
    ...entry}));

// With a host and one guest the host withdraws first and the guest loses; the four-player form contests two guests.
async function conflicts(state, id) {
  const start = state.input.records.length, count = state.peers.length;
  const {host, guests, session} = await startLan(state, 'field');
  const [first, second] = guests.length > 1 ? guests : [host, guests[0]];
  const openers = guests.length > 1 ? guests : state.peers;
  for (const peer of openers) {
    await run.focus(state, peer);
    await run.stash(state, peer);
  }
  const originals = await allPictures(state, 'conflict-original', (row, _, peer) => formed(row, session, count)
    && !!own(row) && (!openers.includes(peer) || external(row)?.Header.Kind === 'Stash'));
  const at = peer => originals[state.peers.indexOf(peer)];
  const source = item(at(first).draw.input, 'external', 'IT-01');
  const secondItem = item(at(second).draw.input, 'external', 'IT-01');
  assert(source && secondItem && source.Id === secondItem.Id && source.Stamp === secondItem.Stamp);
  // Each role's committed carried total: its own original money plus what its own applied withdrawal moved.
  const committed = new Map(state.peers.map((peer, index) => [peer, money(originals[index].draw.input)]));
  const occupied = within('/NearbyStorage/', 'Item_' + source.Id);
  const losingPoint = await run.control(second, occupied);

  await run.focus(state, first);
  const winnerBefore = run.last(first);
  const winnerFrames = native.framesAfter(first, winnerBefore.input);
  const winnerMark = run.pressMark(first);
  await withdraw(state, first, await run.control(first, occupied), winnerFrames);
  const winnerReceipt = await run.explainPress(first, winnerMark, native.receipt(state, first, 'quick',
    winnerBefore.input, 'one authority withdrawal', {frames: winnerFrames}));
  const winnerPress = run.pressSince(first, winnerMark);
  assert.equal(winnerReceipt.runAction.status, 'Applied', 'the first withdrawal applies');
  committed.set(first, committed.get(first) + source.Quantity);
  const winner = await run.committed(first, row => external(row)?.Rows.every(entry => entry.Id !== source.Id)
    && money(row) === committed.get(first), 'corrected source and the winner\'s committed total',
  winnerBefore.drawFrame);
  await run.focus(state, second);
  const before = run.last(second);
  const secondFrames = native.framesAfter(second, before.input);
  const loserMark = run.pressMark(second);
  const resting = await withdraw(state, second, losingPoint, secondFrames);
  // Only facts for the evidence: the cell can be gone between the resting draw and the click (losingEnd).
  const staleCell = resting.controls.some(entry => occupied(entry) && entry.visible);
  const later = native.contiguous(() => draws(second), 'drawFrame', run.last(second).drawFrame + 1);
  const denial = await run.explainPress(second, loserMark, losingEnd(state, second, {before: before.input,
    frames: secondFrames, mark: loserMark, later, cell: occupied, item: source.Id}, 'contested withdrawal denial'));
  const losingEnding = denial ? 'denied' : 'cell-gone';
  assert(!denial || ['AccessLost', 'StaleItem'].includes(denial.runAction.status),
    'the losing attempt is denied, not applied: ' + denial?.runAction.status);
  const corrected = await run.committed(second, row => secondFrames().length > 0
    && external(row)?.Rows.every(entry => entry.Id !== source.Id) && money(row) === committed.get(second),
  'contested cell corrected without duplicate', before.drawFrame);
  const laterReceipts = quick(secondFrames(), before.input);
  assert(!laterReceipts.some(entry => entry.status === 'Applied'), 'losing attempt must not apply');
  const observedStale = laterReceipts.some(entry => entry.status === 'AccessLost' || entry.status === 'StaleItem');
  const loserPress = run.pressSince(second, loserMark);
  assert(observedStale || sentNothing(loserPress), 'a sent request of the loser has no denial');

  const still = actor(corrected.input).X;
  await run.tap(state, second, key.right);
  await run.committed(second, row => row.inventoryOpen && row.campWindow?.Open === true && actor(row)?.X === still,
    'panel captures movement');
  await run.choose(state, second, named('CloseCamp'));
  await run.moveUntil(state, second, key.left, row => !nearby(row).some(entry => entry.Kind === 'Stash'),
    'ordinary guest movement leaves stash reach');
  const denied = await shot(state, second, 'conflict-revoked', row => !external(row)
    && !nearby(row).some(entry => entry.Kind === 'Stash'));
  const final = await allPictures(state, 'conflict-current', (row, _, peer) => formed(row, session, count)
    && money(row) === committed.get(peer) && (external(row)?.Rows ?? []).every(entry => entry.Id !== source.Id));
  assert(othersUnchanged(state.peers, first, originals, final), 'only the winner\'s committed total changes');
  return run.finish(state, id, state.peers, start,
    {source, winnerReceipt, winnerPress, winner, before, resting, staleCell, denial, loserPress, corrected,
      losingEnding, observedStale, laterReceipts,
      committed: state.peers.map(peer => ({role: peer.role, money: committed.get(peer)}))},
    [...originals, ...final, denied]);
}

// A follow control is clicked only from a draw that does not follow the click's target, so a click that does nothing
// cannot satisfy the picture after it.
const awaitsFollow = (draw, survivor) => draw?.input?.spectator?.Visible === true
  && draw.input.spectator.Followed?.Survivor !== survivor;

async function chooseFollow(state, host, control, survivor) {
  assert(awaitsFollow(run.last(host), survivor), control + ' clicked while the host already follows ' + survivor);
  return run.choose(state, host, named(control));
}

// With a host and one guest the host follows its only teammate by Next, which leaves and rejoins; the lost-target hold
// is judged without another teammate. Previous then follows the rejoined teammate, which leaves and rejoins once more
// before the list follows it. The four-player form clicks Next, Previous and the list in turn, choosing guest 2, and
// watches guest 3 travel during the lost-target hold.
async function succession(state, id) {
  const start = state.input.records.length, count = state.peers.length;
  const {host, guests, session, identities} = await startLan(state, 'life');
  const previous = identities[0];
  const picked = Math.min(2, count - 1), followed = guests[picked - 1];
  const frames = from => native.contiguous(() => lines(path.join(host.directory, 'frames.ndjson')), 'frame', from);
  // The host's committed draws after a known draw, so a hold is judged over every draw between it and a later one.
  const span = from => {
    const later = native.contiguous(() => draws(host), 'drawFrame', from.drawFrame + 1);
    return to => [from, ...later().filter(draw => draw.drawFrame <= to.drawFrame && draw.input?.survivors?.World)];
  };
  await run.focus(state, host);
  await run.fixture(state, host, {action: 'fixture-attack', Target: 'fixture.melee-a'});
  const death = await shot(state, host, 'succession-death', (row, draw) => row.spectator?.Visible
    && !own(row) && !row.hud && Number.isFinite(row.spectator.Camera) && !row.spectator.Followed
    && !row.spectator.CanRespawn && respawnButton(draw)?.disabled === true
    && row.survivors.World.Corpses.some(entry => entry.SurvivorId === previous.actor && draw.appearance
      .some(art => art.id === entry.Id && art.kind === 'Corpses' && art.visible && !art.crown)));
  const dying = frames(death.draw.input.frame);
  const afterDeath = span(death.draw);
  const opened = await run.committed(host, (row, draw) => dying().length > 0 && afterDeath(draw).length > 0
    && row.spectator?.CanRespawn && respawnButton(draw)?.disabled === false,
  'Respawn enabled after the one second gate', death.draw.drawFrame);
  const gate = respawnGate(dying().filter(row => row.frame <= opened.input.frame), previous.actor);
  assert(gate, 'Respawn stays disabled before one second after death and is enabled after it (AC-02)');

  const initial = actor(death.draw.input, identities[1].actor).X;
  const killing = killingBlow(death.draw.input, previous.actor, 'fixture.melee-a');
  await run.focus(state, guests[0]);
  await run.moveUntil(state, guests[0], key.right, row => actor(row)?.X > initial + 1150,
    'living teammate separates from retired camera');
  const deathHold = await run.committed(host, (row, draw) => row.spectator?.Visible
    && actor(row, identities[1].actor).X > initial + 1150 && cameraHold(afterDeath(draw),
      identities[1].actor, 1150, killing), 'death camera remains fixed while a teammate travels', death.draw.drawFrame);

  await run.focus(state, host);
  const order = eligible(deathHold.input);
  assert.deepEqual(order.map(entry => entry.SurvivorId), identities.slice(1).map(entry => entry.actor),
    'only living teammates, in slot order');
  const firstFollow = await chooseFollow(state, host, 'NextTeammate', order[0].SurvivorId);
  const next = await shot(state, host, 'succession-next', (row, draw) =>
    follows(row, draw, order[0].SurvivorId) && Math.abs(draw.cameraX - deathHold.cameraX) > 10
    && choicesMatch(row, draw), firstFollow);
  const target = identities[picked].actor;
  assert.equal(order[picked - 1].SurvivorId, target);
  async function previousTo(survivor) {
    const clicked = await chooseFollow(state, host, 'PreviousTeammate', survivor);
    return await shot(state, host, 'succession-previous', (row, draw) => follows(row, draw, survivor)
      && !row.spectator.FollowNotice && choicesMatch(row, draw), clicked);
  }
  async function chosenFrom(slot) {
    const clicked = await chooseFollow(state, host, 'Teammate_' + slot, target);
    return await shot(state, host, 'succession-chosen', (row, draw) => follows(row, draw, target)
      && row.spectator.CanRespawn && respawnButton(draw)?.disabled === false && choicesMatch(row, draw), clicked);
  }
  // After Next a lone teammate is already followed, so Previous and the list act only once it is lost and rejoins
  // (below). With three teammates each click here changes the followed teammate.
  let prior = null, chosen = null;
  if (count > 2) {
    prior = await previousTo(order.at(-1).SurvivorId);
    chosen = await chosenFrom(order[picked - 1].Slot);
  }
  const tracked = chosen ?? next;
  const targetX = actor(tracked.draw.input, target).X;
  await run.focus(state, followed);
  await run.moveUntil(state, followed, key.right, row => actor(row)?.X > targetX + 1150, 'followed teammate travels');
  const tracking = await run.committed(host, (row, draw) => follows(row, draw, target)
    && Math.abs(draw.cameraX - tracked.draw.cameraX) > 10
    && actor(row, target).Movement === 'idle', 'actual camera tracks selected teammate',
  tracked.draw.drawFrame);

  await run.menu(state, followed);
  const hold = await shot(state, host, 'succession-lost', (row, draw) => row.spectator?.Visible
    && !row.spectator.Followed && !!row.spectator.FollowNotice && stableCamera(tracking, draw)
    && !eligible(row).some(entry => entry.SurvivorId === target), tracking.drawFrame);
  const afterLoss = span(hold.draw);
  let lostHold;
  if (count > 2) {
    const other = actor(hold.draw.input, identities[3].actor).X;
    await run.focus(state, guests[2]);
    await run.moveUntil(state, guests[2], key.right, row => actor(row)?.X > other + 300, 'different teammate travels');
    lostHold = await run.committed(host, (row, draw) => row.spectator?.FollowNotice
      && actor(row, identities[3].actor)?.X > other + 300
      && cameraHold(afterLoss(draw), identities[3].actor, 300),
    'lost target camera holds across committed draws', hold.draw.drawFrame);
  } else {
    lostHold = await run.committed(host, (row, draw) => row.spectator?.FollowNotice
      && afterLoss(draw).length >= idleHoldDraws && cameraHold(afterLoss(draw), null, 0),
    'lost target camera holds across committed draws with no other teammate', hold.draw.drawFrame);
  }

  await run.join(state, followed, session);
  await run.focus(state, host);
  // The host's view once the rejoined guest is ready again: the survivors then bound to nobody are the candidates.
  let respawnFrom;
  if (count > 2) {
    respawnFrom = await run.committed(host, (row, draw) => formed(row, session, count) && row.spectator?.CanRespawn
      && stableCamera(lostHold, draw), 'every player ready before Respawn', lostHold.drawFrame);
  } else {
    // A rejoined teammate stays unfollowed until a control acts: Previous follows it, it is lost once more, and the
    // list follows it after it rejoins again. Respawn is then selected while it is followed.
    await run.committed(host, (row, draw) => formed(row, session, count) && awaitsFollow(draw, target)
      && stableCamera(lostHold, draw), 'rejoined teammate not yet followed', lostHold.drawFrame);
    prior = await previousTo(target);
    await run.menu(state, followed);
    const dropped = await run.committed(host, row => row.spectator?.Visible && !row.spectator.Followed
      && !!row.spectator.FollowNotice && !eligible(row).some(entry => entry.SurvivorId === target),
    'followed teammate lost again', prior.draw.drawFrame);
    await run.join(state, followed, session);
    await run.focus(state, host);
    const back = await run.committed(host, (row, draw) => formed(row, session, count) && awaitsFollow(draw, target)
      && eligible(row).some(entry => entry.SurvivorId === target), 'teammate rejoined again', dropped.drawFrame);
    chosen = await chosenFrom(eligible(back.input).find(entry => entry.SurvivorId === target).Slot);
    respawnFrom = await run.committed(host, (row, draw) => formed(row, session, count) && row.spectator?.CanRespawn
      && follows(row, draw, target), 'every player ready before Respawn', chosen.draw.drawFrame);
  }
  const transferring = frames(respawnFrom.input.frame + 1);
  const unbound = respawnFrom.input.survivors.World.Actors.filter(entry => !entry.Hostile && !entry.BindingId)
    .map(entry => entry.Id);
  await run.choose(state, host, named('Respawn'));
  const transfer = await shot(state, host, 'succession-transfer', (row, draw) => transferring().length > 0
    && formed(row, session, count) && row.survivors.epoch > 0 && row.survivors.control !== previous.actor
    && unbound.includes(row.survivors.control) && row.bindingId === previous.binding && row.playerId === previous.player
    && row.spectator?.TransferNotice && row.spectator.TransferNotice === entryText(row)
    && draw.controls.some(entry => named('ControlTransferred')(entry) && entry.visible
      && entry.text === row.spectator.TransferNotice), respawnFrom.drawFrame);
  const successor = transfer.draw.input.survivors.control;
  assert(!identities.slice(1).some(entry => entry.actor === successor));
  const camera = handover(transferring().filter(row => row.frame <= transfer.draw.input.frame), respawnFrom.cameraX,
    center(transfer.draw.input, successor));
  assert(camera && camera.observed === camera.expected, 'transfer camera follows the quarter-span rule: '
    + JSON.stringify(camera));
  const final = await allPictures(state, 'succession-current', (row, draw, peer) => formed(row, session, count)
    && actor(row, successor)?.BindingId === previous.binding
    && (peer === host || row.survivors.control === identities[state.peers.indexOf(peer)].actor)
    && draw.appearance.some(entry => entry.id === successor && entry.crown && entry.visible));
  return run.finish(state, id, state.peers, start,
    {identities, gate, order, successor, unbound, camera, deathHold, tracking, lostHold},
    [death, next, prior, chosen, hold, transfer, ...final]);
}

const respawnButton = draw => draw.controls.find(entry => named('SpectatorCard/Respawn')(entry) && entry.visible);

// The dead player's living teammates from its own status view, ready in the roster and in slot order.
function eligible(row) {
  const ready = new Set((row.snapshot?.Participants ?? []).filter(entry => entry.Ready).map(entry => entry.BindingId));
  return (row.survivors.Views.status?.Header.Teammates ?? []).filter(entry => ready.has(entry.BindingId)
    && entry.BindingId !== row.bindingId).sort((a, b) => a.Slot - b.Slot);
}

// The selector lists exactly the eligible teammates' slots, in slot order.
function choicesMatch(row, draw) {
  const shown = draw.controls.filter(entry => /\/Teammates\/Teammate_\d+$/.test(entry.path) && entry.visible)
    .sort((a, b) => a.y - b.y).map(entry => Number(entry.path.split('_').at(-1)));
  return JSON.stringify(shown) === JSON.stringify(eligible(row).map(entry => entry.Slot));
}

// The kick of a hit moves the picture and never the camera (specification 17.15, CameraKick). It starts when the drawn
// blow touches the body. From then the picture stands `from × (1 − age / length)²` beside its place, and before and
// after it at its place. `from` is at most `blood.cameraKick.pixels` of the screen, which are 2 px of the world at
// WorldCamera.Zoom (2.5), and the length is `blood.cameraKick.seconds`. The game counts the age in whole milliseconds
// of the machine, the `nowMilliseconds` of a frame. The blow that kills the player's own survivor is such a hit, and
// the body shows before the drawn blow touches, so the hold after a death can begin before the kick or in it.
const {cameraKick} = require('../../game/content/config/presentation.json').blood;
const kickPixels = cameraKick.pixels / 2.5;
const kickMilliseconds = cameraKick.seconds * 1000;
// SoundHands.LeadMilliseconds: the drawn blow of a person touches this long after the host counted its hit.
const strikeLeadMilliseconds = 50;
// CameraKick.FrameMilliseconds: a kick starts at most this long after the frame before the one that shows the touch.
const kickFrameMilliseconds = 50;
// How far a draw may stand from where a kick puts it. The place of the world is a 32-bit number, which is exact to
// 0.001 px at the far end of the world, and the record keeps five decimals.
const kickTolerance = 0.005;

// Whether the draws show the picture at `rest`, and beside it only as one kick of the blow moves it. The blow tells
// to which side the picture goes (`way`, -1 or 1) and the game time at which the drawn blow touches (`contact`).
// Each whole millisecond is tried as the start: the first moved draw gives the size of the kick for it, and every
// draw has to stand where that kick puts it.
function kicked(held, rest, blow) {
  const ways = held.map(draw => draw.cameraX - rest);
  const first = ways.findIndex(way => Math.abs(way) >= 0.02);
  if (first < 0) return true;
  const clock = draw => draw.input.nowMilliseconds;
  if (!held.every(draw => Number.isInteger(clock(draw)))) return false;
  const share = (draw, start) => {
    const left = 1 - (clock(draw) - start) / kickMilliseconds;
    return left > 0 && left <= 1 ? left * left : 0;
  };
  // The kick starts after the last frame whose game time is before the touch, by 1 ms at least and by one long frame
  // at most. A hold that begins later has no such frame: its kick starts at most one long frame after its first draw.
  const before = held.findLast(draw => draw.input.survivors.World.Elapsed < blow.contact);
  const latest = Math.min(clock(held[first]), clock(before ?? held[0]) + kickFrameMilliseconds);
  const earliest = Math.max(clock(held[first]) - kickMilliseconds + 1, before ? clock(before) + 1 : -Infinity);
  for (let start = latest; start >= earliest; start--) {
    const from = ways[first] / share(held[first], start);
    if (Math.abs(from) <= kickPixels + kickTolerance && Math.sign(from) === blow.way
      && held.every((draw, index) => Math.abs(ways[index] - from * share(draw, start)) < kickTolerance)) return true;
  }
  return false;
}

// The blow that killed a survivor, for the hold after it. Its kick moves the picture away from the one who struck, or
// the way that one faces when both stand at one place (FightHits.Kill), and the drawn blow touches one lead after
// the death.
function killingBlow(row, victim, striker) {
  const fallen = row.survivors.World.Corpses.find(entry => entry.SurvivorId === victim);
  const struck = actor(row, striker);
  assert(fallen && struck, 'the body and the one who struck stand in the world at the death');
  return {way: Math.sign(fallen.X - struck.X) || struck.Facing, contact: fallen.At + strikeLeadMilliseconds};
}

// D-33/D-34: a held camera keeps one pose over at least two distinct committed draws while a teammate deliberately
// moves at least `distance` subunits between the first and the last of them. A single draw or a moving camera fails.
// A null teammate judges the pose alone, for a host whose only teammate has left (host and one guest, D-49).
// The camera itself keeps its place in every draw, and the picture at rest stands where that camera is. Only the hold
// after the blow that killed the player (`blow`) may show the kick of that blow first: its still draws are those
// after the last draw that the kick moves.
function cameraHold(span, teammate, distance, blow = null) {
  const held = span.filter(draw => draw?.input?.spectator?.Visible && !draw.input.spectator.Followed);
  if (held.length !== span.length || held.length === 0) return false;
  const [first] = held, last = held.at(-1);
  if (!held.every(draw => draw.input.spectator.Camera === first.input.spectator.Camera)) return false;
  if (!(Math.abs(last.cameraX - last.input.spectator.Camera) < 0.02)) return false;
  const beside = blow ? held.findLastIndex(draw => !stableCamera(last, draw)) : -1;
  const still = held.slice(beside + 1);
  if (new Set(still.map(draw => draw.drawFrame)).size < 2) return false;
  if (!still.every(draw => stableCamera(still[0], draw))) return false;
  if (beside >= 0 && !kicked(held, last.cameraX, blow)) return false;
  if (teammate === null) return true;
  const moved = actor(held.at(-1).input, teammate)?.X - actor(first.input, teammate)?.X;
  return Math.abs(moved) >= distance;
}

// About half a second of committed draws, the hold a lost target must keep when no other teammate can travel.
const idleHoldDraws = 30;

// AC-02 over committed frames from death to the enabled button: every frame before the authoritative opening time is
// disabled, the opening is one second after the recorded death, and some frame after it is enabled.
function respawnGate(rows, survivor) {
  const dead = rows.filter(row => row.spectator?.Visible && row.survivors?.Views?.status?.Header.OpensAt != null);
  const corpse = dead[0]?.survivors.World.Corpses.find(entry => entry.SurvivorId === survivor);
  if (!corpse || !dead.length) return null;
  const opens = dead[0].survivors.Views.status.Header.OpensAt;
  const time = row => row.survivors.Views.status.Header.RootTime;
  const early = dead.filter(row => time(row) < opens);
  const late = dead.filter(row => time(row) >= opens);
  if (opens - corpse.At !== 1000 || !early.length || !late.some(row => row.spectator.CanRespawn)
    || early.some(row => row.spectator.CanRespawn)) return null;
  return {deathAt: corpse.At, opens, disabledFrames: early.length, enabledFrame: late.find(row =>
    row.spectator.CanRespawn).frame};
}

// UI-SPEC: a successor within a quarter of the camera span from the held center gets a 0.25 s smooth handover; a
// greater displacement cuts to it. The camera centers are world pixels, and the 1280 px screen shows 1280 /
// WorldCamera.Zoom (2.5) = 512 of them. Judged from the committed frames that show the transfer notice.
function handover(rows, held, target) {
  const transfer = rows.filter(row => isControlText(row.spectator?.TransferNotice));
  if (!transfer.length || !Number.isFinite(held) || !Number.isFinite(target)) return null;
  const expected = Math.abs(target - held) <= cameraSpanPixels / 4 ? 'smooth' : 'cut';
  const between = value => value > Math.min(held, target) && value < Math.max(held, target);
  const observed = transfer.some(row => row.spectator.Smoothing && between(row.spectator.Camera)) ? 'smooth'
    : !transfer[0].spectator.Smoothing && Math.abs(transfer[0].spectator.Camera - target) < 0.02 ? 'cut' : 'none';
  return {held, target, expected, observed};
}

const bodies = {population, conflicts, succession};

module.exports = {open: context => run.open(context, rolesFor(context.selectedCases ?? [])), reset: run.reset,
  close: run.close, endFiles: run.endFiles, cases: native.tracked(Object.fromEntries(['', variant].flatMap(suffix => Object.entries(bodies)
    .map(([name, body]) => ['survivors.lan.' + name + suffix, state => body(state, 'survivors.lan.' + name + suffix)])))),
  helpers: {formed, rosterMatches, spread, nameGaps, namesOver, namesKept, cameraHold, killingBlow, respawnGate, handover,
    eligible, choicesMatch, rolesFor, othersUnchanged, awaitsFollow, losingEnd}};

