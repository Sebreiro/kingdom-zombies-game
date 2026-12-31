'use strict';

// The window rows of the saves for players on the LAN. The host and the first guest have a window each. Every key and
// every click is a physical one there. A further player of a row has no window: persistence-window.cjs starts it.

const assert = require('node:assert/strict');
const dgram = require('node:dgram');
const path = require('node:path');
const network = require('../../tools/lan-checks/network.cjs');
const {entryText} = require('../../tools/lan-checks/entry-text.cjs');
const run = require('./survivors-rendered.cjs');
const {helpers: native} = require('./survivors-headless.cjs');
const {helpers: base} = require('./campaign-headless.cjs');
const {helpers: lan} = require('./campaign-headless-lan.cjs');
const {helpers: solo} = require('./camp-solo.cjs');
const {helpers: {rolesFor}} = require('./camp-lan.cjs');
const {helpers: fights} = require('./campaign-lan.cjs');
const {helpers: portals} = require('./campaign-solo.cjs');
const campaign = require('./campaign-window.cjs');
const session = require('./persistence-session.cjs');
const guestsOf = require('./persistence-guests.cjs');
const {paths: hostPaths, addresses} = require('./persistence-prohibitions.cjs');
const {readSave, savesIn} = require('./persistence-records.cjs');
const {changeContent} = require('./persistence/compatibility.cjs');
const window = require('./persistence-window.cjs');
const steps = require('./persistence-steps.cjs');
const {silentPlace} = require('./persistence-surfaces.cjs');

const {key} = run;
const {requireRule, reading} = base;
const {paths, whole, found, visible, screenPicture, warned, stillQuiet, quietOf, quietPeer, dismissQuiet,
  labelled, addressLine, joinLook, joinShown, hostLost, says, gameTexts} = window;
const {after, shot, drawMark, drawsSince} = campaign;
const {press, screenOf, page, row, all, escape, tabTo, write, rename, inMenu, shows, saveByMenu, saved, home} = steps;

const variant = '.four-player';
const everyone = (peers, action) => Promise.all(peers.map(action));
const focusOn = async (state, peer, action) => { await run.focus(state, peer); return action(); };
const nameOf = peer => row(peer).profile.DisplayName;

/** Begins a row: its inputs count from here, and so do the draws in which a guest may read no folder of the host. */
function begin(state) {
  [state.steps, state.earlierSteps] = [[], []];
  const [host, ...guests] = state.peers;
  return {host, guests, start: state.input.records.length, marks: new Map(guests.map(peer => [peer, drawMark(peer)])),
    roots: [host.directory, path.dirname(session.savesOf(state, 'host'))]};
}

/** Searches every drawn text of every guest for a folder of the host (N-02) and writes the evidence. */
function finish(state, id, {start, marks, roots}, peers, observations, pictures) {
  const searched = {};
  for (const [guest, mark] of marks) {
    searched[guest.role] = drawsSince(guest, mark, draw => {
      const text = visible(draw).map(entry => entry.text).filter(Boolean).join('\n');
      if (text) requireRule('paths ' + guest.role, hostPaths(text, roots));
      return text ? 1 : undefined;
    }).length;
    assert(searched[guest.role] > 0, guest.role + ' has drawn texts');
  }
  return run.finish(state, id, peers, start, {...observations, searched, steps: base.allSteps(state)}, pictures);
}

/** The host opens a run and all guests with a window join by address. */
async function joined(state, mode, {host, guests}) {
  await run.focus(state, host);
  const first = await campaign.enter(state, host, mode);
  const {SessionId: sessionId} = first.input.snapshot;
  for (const guest of guests) await run.join(state, guest, sessionId);
  return {first: first.drawFrame, sessionId, identity: await lan.identities(state, state.peers)};
}

const walk = (state, peer, x, label) => focusOn(state, peer, () => campaign.walk(state, peer, x, label,
  {host: state.peers[0]}));

/**
 * The sentence about the own survivor that a guest reads after a join, whole and over the world. After Respawn the
 * record still tells how the guest came in, so `type` can differ from the `kind` of the sentence.
 */
const Sentence = 'ControlTransferred';
const entered = (state, peer, label, kind, type = kind) => shot(state, peer, label, (record, draw) => all(
  () => record.persistence.Entry?.Type === type ? null : 'the entry is ' + record.persistence.Entry?.Type,
  () => found(draw, Sentence)?.text === entryText(record, kind) ? null : 'the sentence does not show',
  () => whole(draw, Sentence)) ?? true);

// ---------------------------------------------------------------------------------------------------------------
// persistence.lan.join

const ContentText = 'The host has different game content. Use the same game build as the host.';
const RunName = '\u5e9f\u571f'.repeat(20);
const GuestName = 'Anna \u0410\u043d\u043d\u0430 \u68ee\u6797';
const joinButton = 'Browser/Footer/JoinSession';

/** A second host on this network whose game has other content. It has no window. */
async function otherHost(state) {
  const project = network.copyProject(state, 'other-content', changeContent);
  const port = await network.allocatePort();
  await native.enter(quietOf(state, {project, port}), 'host');
  return port;
}

/** Where every host tells the network about its run. MulticastSocket.cs has the same two values. */
const lanGroup = Object.freeze({address: '239.255.77.77', port: 47777});

/**
 * Repeats what the host at a port tells the network, for a place that never answers. A join on this computer is over
 * before a player can press Cancel, and this one waits. The run in the list has the same name.
 */
async function silentRun(port, open = silentPlace) {
  const place = await open('0.0.0.0');
  const ear = dgram.createSocket({type: 'udp4', reuseAddr: true});
  const faults = [];
  const close = async () => {
    try { await new Promise(resolve => ear.close(resolve)); } finally { await place.close(); }
    if (faults.length) throw new Error('SILENT_RUN ' + faults[0].message, {cause: faults[0]});
  };
  ear.on('message', bytes => {
    let told;
    try { told = JSON.parse(bytes.toString('utf8')); } catch { return; }
    if (told.port !== port) return;
    ear.send(JSON.stringify({...told, id: 'f'.repeat(32), port: place.port}), lanGroup.port, lanGroup.address);
  });
  await new Promise(resolve => {
    ear.on('error', error => {
      faults.push(error);
      resolve();
    });
    ear.bind(lanGroup.port, resolve);
  });
  try { if (!faults.length) ear.addMembership(lanGroup.address); } catch (error) { faults.push(error); }
  if (faults.length) await close();
  return {port: place.port, ear, close};
}

/** Selects the run at a port in the list with the mouse. */
async function selectRun(state, guest, port) {
  await after(guest, record => guestsOf.ownRow(record, port), 'the run at port ' + port, 0, 20_000);
  const {index} = guestsOf.ownRow(row(guest), port);
  await press(state, guest, 'Browser/Scroll/Rows/Session' + index);
  await after(guest, record => guestsOf.browserOf(record)?.Focused === 'Session' + index, 'a click on the run', 0);
}

function rowSays({Name, Host, Address, State, Players, Limit}) {
  if (State) return 'the list says ' + State;
  if (Name !== RunName || Host !== 'Host' || !Address) return 'the row names ' + Name + ' of ' + Host;
  return Players === 1 && Limit === 4 ? null : 'the row counts ' + Players + ' of ' + Limit;
}

// The run with other content says why and cannot be joined. The run of the host shows its five facts.
async function readList(state, guest, otherPort) {
  await press(state, guest, paths.menuJoin);
  await selectRun(state, guest, otherPort);
  const refused = await screenPicture(state, guest, 'join-refused', 'Browser', (record, draw) => all(
    () => guestsOf.ownRow(record, otherPort)?.State === 'Content' ? null : 'the other content is not named',
    () => guestsOf.browserOf(record).Feedback === ContentText ? null : 'the reason does not show',
    () => found(draw, joinButton)?.disabled === true ? null : 'Join session works'));
  await selectRun(state, guest, state.port);
  const free = await screenPicture(state, guest, 'join-list', 'Browser', (record, draw) => all(
    () => rowSays(guestsOf.ownRow(record, state.port)),
    () => guestsOf.browserOf(record).Whole ? null : 'a text of the list is cut',
    () => found(draw, joinButton)?.disabled === false ? null : 'Join session is off'));
  return [refused, free];
}

// The loading screen of a join that nobody answers: the name of the run, the step, and Cancel, which goes back.
async function cancelOnce(state, guest) {
  const silent = await silentRun(state.port);
  try {
    await selectRun(state, guest, silent.port);
    await press(state, guest, joinButton);
    const picture = await screenPicture(state, guest, 'join-loading', 'Joining', (record, draw) =>
      joinShown([joinLook(draw)], RunName, 1));
    await press(state, guest, paths.joinCancel);
    await after(guest, record => screenOf(record) === 'Browser', 'Cancel goes back to the list', 0);
    return picture;
  } finally { await silent.close(); }
}

/** Opens the run menu of a player with Escape, takes a picture and closes it again. */
async function menuOf(state, peer, label, rule) {
  await run.focus(state, peer);
  await escape(state, peer, 'opens the run menu');
  const picture = await shot(state, peer, label, (record, draw) => page('Main')(record)
    ? all(() => whole(draw, paths.runMenu), () => rule(draw)) : 'the run menu is not open');
  await escape(state, peer, 'closes the run menu');
  return picture;
}

// The six entries of the interface contract and Picture, which came later.
const entriesOfHost = ['Resume', 'Save', 'Sound', 'Picture', 'Controls', 'Leave', 'Quit'];
function hostEntries(draw) {
  const names = visible(draw).filter(entry => entry.interactive && window.belongs(paths.runMenu)(entry))
    .sort((one, other) => one.y - other.y).map(entry => entry.path.split('/').at(-1));
  return names.join() === entriesOfHost.join() ? null : 'the run menu offers ' + names.join();
}

async function joinCase(state, id) {
  const now = begin(state);
  const {host, guests} = now;
  const [guest, ...others] = guests;
  await run.focus(state, guest);
  await rename(state, guest, GuestName);
  const first = await campaign.enter(state, host, null, async () => {
    await tabTo(state, host, paths.setupName);
    await write(state, host, RunName);
  });
  assert.equal(row(host).persistence.RunName, RunName, 'the name of the run');
  const otherPort = await otherHost(state);
  await run.focus(state, guest);
  const pictures = await readList(state, guest, otherPort);
  // Three rows with long names do not fit into the list, so the other host goes first.
  await dismissQuiet(state);
  await after(guest, record => !guestsOf.ownRow(record, otherPort), 'the other run leaves the list', 0, 20_000);
  pictures.push(await cancelOnce(state, guest));

  // The real join. Each step can be over within a few draws, so the draws are judged and not a picture.
  await selectRun(state, guest, state.port);
  const mark = drawMark(guest);
  const {SessionId: sessionId} = row(host).snapshot;
  await press(state, guest, joinButton);
  const noticed = entered(state, guest, 'join-entry', 'Assigned');
  const told = shot(state, host, 'join-notice', (record, draw) => all(
    () => says(draw, paths.notices, 'notice.joined', gameTexts(state)),
    () => visible(draw).some(entry => window.belongs(paths.notices)(entry) && entry.text?.includes(GuestName)) ? null
      : 'the notice does not name the guest',
    () => whole(draw, paths.notices)) ?? true);
  pictures.push(...await Promise.all([noticed, told]));
  assert.equal(row(guest).snapshot.SessionId, sessionId, 'the run of the host');
  const joining = drawsSince(guest, mark, draw => screenOf(draw.input) === 'Joining' ? joinLook(draw) : undefined);
  requireRule('joinShown', joinShown(joining, RunName));
  for (const other of others) await run.join(state, other, sessionId);

  // Both stand at the fire, so the host sees the guest with its name.
  pictures.push(await shot(state, host, 'join-label', (record, draw) => labelled(draw, GuestName) ?? true));
  const ground = await lan.converge(state, state.peers, 'the ground that both maps show');
  const {Portals} = await base.freshAudit(state, host);
  assert(Portals.length > 0, 'the run has portals');
  await run.focus(state, guest);
  await portals.openMap(state, guest);
  pictures.push(await shot(state, guest, 'join-map', (record, draw) => all(
    () => record.campaign.Map.Markers.some(({Kind}) => Kind === 'portal') ? 'the map shows a portal' : null,
    () => reading.of(record).world.Portals.length ? 'the guest knows a portal' : null,
    () => found(draw, campaign.paths.map) ? null : 'the map does not show') ?? true));
  await escape(state, guest, 'closes the map');

  pictures.push(await menuOf(state, host, 'join-host-menu', draw => hostEntries(draw) ?? addressLine(draw, RunName, true)));
  pictures.push(await menuOf(state, guest, 'join-guest-menu', draw => addressLine(draw, RunName, false)));
  for (const other of others) pictures.push(await shot(state, other, 'join-other', record => record.ready === true));
  return finish(state, id, now, state.peers, {first: first.drawFrame, guest: GuestName, joining: joining.length,
    ground: ground.label, portals: Portals.length}, pictures);
}

// ---------------------------------------------------------------------------------------------------------------
// persistence.lan.return

/** Leaves the run with the run menu and joins it again by address. Gives the survivor after it and the sentence. */
async function comeBack(state, guest, sessionId, label, kind) {
  await run.menu(state, guest);
  await after(guest, inMenu, 'the main menu', 0);
  await run.join(state, guest, sessionId);
  const picture = await entered(state, guest, label, kind);
  return {survivor: row(guest).survivors.control, picture};
}

async function returnCase(state, id) {
  const now = begin(state);
  const {host, guests: [guest, ...others]} = now;
  const {first, sessionId, identity} = await joined(state, 'camp-last-portal', now);
  const {survivor: own} = identity.find(({role}) => role === guest.role);
  const same = await comeBack(state, guest, sessionId, 'return-back', 'Returned');
  assert.equal(same.survivor, own, 'the same survivor');

  await run.focus(state, host);
  await saved(host, await saveByMenu(state, host));
  await escape(state, host, 'closes the run menu');
  const {file} = savesIn(path.join(session.savesOf(state, 'host'), row(host).persistence.RunId)).at(-1);
  requireRule('addresses', addresses(JSON.stringify(readSave(file)), guestsOf.knownAddresses(state.port)));

  await base.gather(state, host);
  const watching = label => shot(state, guest, label, (record, draw) => record.spectator?.CanRespawn === true
    && !!found(draw, respawnButton) ? whole(draw, 'SpectatorCard') ?? true : 'the card does not offer Respawn');
  const deaths = [await fights.dieByClub(state, guest)];
  const cards = [await watching('return-spectator')];
  const next = await comeBack(state, guest, sessionId, 'return-control-dead', 'AssignedDead');
  assert.notEqual(next.survivor, own, 'another survivor');
  deaths.push(await fights.dieByClub(state, guest));
  cards.push(await watching('return-spectator-again'));
  await fights.respawn(state, guest);
  const alive = await entered(state, guest, 'return-respawn', 'Assigned', 'AssignedDead');
  const last = row(guest).survivors.control;
  assert(![own, next.survivor].includes(last), 'a third survivor after Respawn');
  const views = [];
  for (const peer of [host, ...others]) views.push(await shot(state, peer, 'return-end', record => record.ready));
  return finish(state, id, now, state.peers, {first, identity, deaths, survivors: [own, next.survivor, last],
    save: path.basename(file)}, [same.picture, ...cards, next.picture, alive, ...views]);
}
const respawnButton = 'SpectatorCard/Respawn';

// ---------------------------------------------------------------------------------------------------------------
// persistence.lan.loss

const lossId = 'persistence.lan.loss';
const [Range, HitTries, StillMs, Day] = [-24_000, 3, 3000, 600_000];
const {WarnAt} = portals.nightTimes;
const FirstPortal = 'left.portal.1';

// The page Sound with the keys: Left takes steps from Master volume until nothing is left of it.
const VolumeSteps = 25;
async function volumeOff(state, peer) {
  const {menu, reach, to, Enter} = campaign.menuKeys(state, peer);
  await reach(key.escape, now => now.Open && now.Page === 'Main', 'Escape opens the run menu');
  await to('Main', 'Sound');
  await reach(Enter, now => now.Page === 'Sound', 'the page Sound');
  await to('Sound', 'Master');
  for (let count = 0; menu().Master > 0; count++) {
    if (count > VolumeSteps) throw new Error('PERSISTENCE_VOLUME stays at ' + menu().Master);
    const {Master} = menu();
    await reach(steps.Left, now => now.Master < Master, 'Left takes from the volume');
  }
  await escape(state, peer, 'leaves the page Sound');
  await escape(state, peer, 'closes the run menu');
}

/** An arrow of the stand-in hits a player whose inventory is open. Gives the number of draws that showed it. */
async function warnedHit(state, peer, texts) {
  const [host] = state.peers;
  const health = () => row(peer).hud?.Health ?? 0;
  const [before, mark] = [health(), drawMark(peer)];
  for (let arrow = 0; arrow < HitTries && health() >= before; arrow++) {
    await solo.bowReady(state, host);
    await solo.bowRequest(state, host, {action: 'fixture-attack', Target: 'fixture.camp.ranged',
      Survivor: reading(peer).brief.Survivor.Id}, run.last(host));
    try { await after(peer, record => record.hud?.Health < before, 'an arrow', 0, 4000); }
    catch (error) { if (!/RENDERED_DEADLINE/.test(error.message)) throw error; }
  }
  await campaign.settled(peer, 10, 'the edge of the hit');
  assert(health() < before, 'PERSISTENCE_HIT nobody hurt ' + peer.role);
  const verdicts = drawsSince(peer, mark, draw => warned(draw, 'hit', texts) ?? 'warned');
  const seen = verdicts.filter(verdict => verdict === 'warned').length;
  if (!seen) throw new Error('PERSISTENCE_WARNING ' + peer.role + ' hit: ' + verdicts.at(-1));
  return {role: peer.role, before, later: health(), seen};
}

async function quietHit(state, peer, x, texts) {
  await walk(state, peer, Range, 'the shooting range of the stand-in');
  await volumeOff(state, peer);
  await campaign.openInventory(state, peer);
  const hit = await warnedHit(state, peer, texts);
  await campaign.closeInventory(state, peer);
  await walk(state, peer, x, 'back at the fire');
  return hit;
}

const allWarned = (state, peers, label, kind, texts, name) => everyone(peers, async peer => {
  await after(peer, (record, draw) => warned(draw, kind, texts, name) === null, 'reads ' + kind, 0, 25_000);
  return shot(state, peer, 'loss-' + label, (record, draw) => warned(draw, kind, texts, name) ?? true);
});

// The end of a host that nobody asked to go: a notice, then the closed panels, then one message in the main menu.
async function hostGone(state, host, guests, texts) {
  const marks = guests.map(drawMark);
  guests.forEach(native.silenceExpected);
  await session.lose(state, host, lossId, 'A host whose game breaks off while its guest reads its inventory');
  return everyone(guests, async (guest, index) => {
    // The guest gives up 10 s after the last word of the host, so the picture alone would have too little time.
    await after(guest, inMenu, 'the main menu after the lost host', 0, 20_000);
    const picture = await screenPicture(state, guest, 'loss-menu', 'Menu', (record, draw) => inMenu(record)
      && says(draw, 'Menu', 'join.host-lost', texts));
    const looks = drawsSince(guest, marks[index], draw => ({screen: screenOf(draw.input),
      inventory: draw.input.inventoryOpen === true, told: says(draw, paths.notices, 'notice.host-silent', texts) === null,
      message: draw.input.persistence?.Message ?? ''}));
    requireRule('hostLost', hostLost(looks, texts));
    return {picture, looks: looks.length};
  });
}

async function lossCase(state, id) {
  const now = begin(state);
  const {host, guests} = now;
  const texts = gameTexts(state);
  const {first, identity} = await joined(state, 'camp', now);
  // Two windows are enough for three players. A run for four has no free place, so there a window ends.
  const wide = guests.length > 1;
  const gone = wide ? guests.find(({role}) => role === 'guest-2') : await native.join(quietOf(state), 'guest-2');
  const goneName = wide ? nameOf(gone) : guestsOf.nameOf(gone);
  const stay = [host, ...guests.filter(peer => peer !== gone)];
  await base.gather(state, host);
  const hits = [];
  for (const [index, peer] of [host, guests[0]].entries()) {
    hits.push(await quietHit(state, peer, 1500 + index * 500, texts));
  }
  for (const peer of stay) await focusOn(state, peer, () => campaign.openInventory(state, peer));

  await fights.forward(state, WarnAt, [Day]);
  const pictures = await allWarned(state, stay, 'dusk', 'dusk', texts);

  const before = stay.map(run.last);
  const marks = stay.map(drawMark);
  // Nobody has found this portal, so only the audit of the host knows it.
  const {Health} = (await base.freshAudit(state, host)).Portals.find(portal => portal.Id === FirstPortal);
  const {at: destroyedAt} = await base.portalHit(state, host, FirstPortal, Health);
  await everyone(stay, peer => after(peer, record => reading.of(record).now >= destroyedAt + StillMs,
    'three seconds after a portal', 0));
  for (const [index, peer] of stay.entries()) {
    requireRule('stillQuiet ' + peer.role, stillQuiet(before[index], drawsSince(peer, marks[index], draw => draw)));
  }

  await session.lose(wide ? state : quietOf(state), gone, lossId, 'A guest whose game breaks off while others play');
  pictures.push(...await allWarned(state, stay, 'lost', 'lost', texts, goneName));
  const ends = await hostGone(state, host, stay.slice(1), texts);
  return finish(state, id, now, stay, {first, identity, hits, destroyedAt, lost: goneName,
    looks: ends.map(({looks}) => looks)}, [...pictures, ...ends.map(({picture}) => picture)]);
}

// ---------------------------------------------------------------------------------------------------------------
// Between the rows, and the limits.

async function reset(state) {
  await dismissQuiet(state);
  for (const peer of state.peers) await home(state, peer);
  await base.resetRun(state, state.peers, campaign.windowIo);
}

// The players without a window go first, so no window waits for one of them.
async function close(state) {
  let failure = null;
  try {
    await dismissQuiet(state);
    for (const peer of state.peers) await home(state, peer);
  } catch (error) { failure = error; }
  await base.closeCampaign(state, campaign.windowIo, run.close);
  if (failure) throw failure;
}

const [sessionAllowanceMs, resetAllowanceMs, rowMs, variantMs] = [180_000, 30_000, 360_000, 480_000];
const bodies = {join: joinCase, return: returnCase, loss: lossCase};
const caseAllowanceMs = Object.fromEntries([['', rowMs], [variant, variantMs]].flatMap(([suffix, ms]) =>
  Object.keys(bodies).map(name => ['persistence.lan.' + name + suffix, ms])));

function budgetMs(ids) {
  if (!Array.isArray(ids) || !ids.length) throw new Error('PERSISTENCE_BUDGET_SELECTION');
  return ids.reduce((total, id) => {
    if (!Object.hasOwn(caseAllowanceMs, id)) throw new Error('PERSISTENCE_BUDGET_CASE ' + id);
    return total + caseAllowanceMs[id] + resetAllowanceMs;
  }, sessionAllowanceMs);
}

module.exports = {
  open: context => run.open(context, rolesFor(context.selectedCases ?? []), campaign.prepareFrames),
  reset,
  close,
  budgetMs,
  endFiles: run.endFiles,
  cases: native.tracked(campaign.limitedRows(Object.fromEntries(Object.keys(caseAllowanceMs).map(id =>
    [id, state => bodies[id.split('.')[2]](state, id)])), caseAllowanceMs)),
  helpers: {silentRun, rolesFor, lanGroup, caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs},
};
