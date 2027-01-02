'use strict';

const assert = require('node:assert/strict');
const crypto = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');
const { runtime: expectedRuntime } = require('../verification/toolchain.json');
const { launch, waitFor, frames, activate, actor, key, input, leave, stop, cleanup,
  prepareProject, startGame } = require('../lan-checks/network.cjs');
const { entryText } = require('../lan-checks/entry-text.cjs');
const { GODOT_KEYS } = require('../gameplay-checks/run-menu.cjs');
const { addresses } = require('../../tests/scenarios/persistence-prohibitions.cjs');

function verifyOwner(row, peer, nonce) {
  assert.equal(row.nonce, nonce, 'OBSERVATION_NONCE');
  assert.equal(row.pid, peer.pid, 'OBSERVATION_PROCESS');
  assert.equal(row.provenance, 'read-only-state-observation', 'OBSERVATION_PROVENANCE');
}

function latest(peer, nonce, match) {
  const row = frames(peer).at(-1);
  if (!row) return null;
  verifyOwner(row, peer, nonce);
  return match(row) ? row : null;
}

const unsafe = 'outside:danger-near:stash-blocked';
const safe = 'inside:danger-clear:stash-reachable';
const ordinary = 'inside:danger-clear:stash-blocked';
const rightKey = 68;
const escapeKey = GODOT_KEYS.escape;
const mapKey = 77;
const deleteKey = 4194312;
const otherKey = 70;
// The saved volumes the game starts with: one invalid value, which must fall back to its shipped default alone.
const savedSound = { masterPercent: 90, effectsPercent: 40, ambiencePercent: 60, musicPercent: 'loud', muted: false };
const instructions = 'Move: A / D or Left / Right arrows.\nM: Map. Esc: Menu.';
// The player starts at x = -8. The left rally at x = -9, the barracks site at x = -6.7 and the people who stand there are
// in reach (3 u). So the key E asks which of them, and the hint gives their number. The camp of this fixture begins at
// x = -6.5. The main building is in reach from there on too, and the other three still are.
const startReach = '\n3 things in reach (E).';
const campReach = '\n4 things in reach (E).';
const fixtureInputs = {
  coordinateScale: '1000 subunits per world unit',
  origin: [0, 0], groundContact: 0, mainBuilding: [0, 0], refugeRange: 12000, dangerRange: 12000, stashRange: 4000,
  walls: [{ id: 'observation.wall', contact: [-6500, 0], completed: true, living: true }],
  blockers: [{ id: 'observation.barrier', minimum: [-6750, 1], maximum: [-6500, 3500] }],
  hostiles: [{ id: 'observation.hostile', contact: [-18501, 0] }],
  stash: { id: 'foundation.stash', contact: [-6000, 3000] },
};

function hasTransition(row, state) {
  return row.events?.some(event => event.startsWith('run-world:' + state + ':'));
}

function readySolo(row, peer) {
  const participant = row.snapshot?.Participants[0];
  return row.ready && row.nativeActors === 1 && row.playerId === peer.profile
    && row.snapshot?.Participants.length === 1 && participant?.Ready === true
    && row.bindingId === 'local' && participant.BindingId === row.bindingId
    && participant.Actor.PlayerId === peer.profile && participant.Actor.SessionId === row.snapshot.SessionId;
}

function verifyTransitions(peer, nonce, stopped) {
  const current = stopped.events.filter(event => event.startsWith('run-world:'));
  const rows = frames(peer);
  const transitions = current.map(event => {
    const [receipt, visibility, hint] = event.split('|');
    assert.equal(visibility, 'visible', 'RUN_WORLD_VISIBLE_NATIVE_HINT');
    const [, camp, danger, stash, elapsed, revision, position] = receipt.split(':');
    const frame = rows.find(row => row.snapshot?.Revision === Number(revision));
    assert.ok(frame?.ready && frame.events.includes(event), 'RUN_WORLD_POST_STEP_REVISION');
    verifyOwner(frame, peer, nonce);
    const owned = actor(frame, peer.profile);
    assert.equal(Number(position), owned.PositionSubunits, 'RUN_WORLD_CURRENT_POSITION');
    assert.equal(Number(elapsed), owned.ElapsedMilliseconds, 'RUN_WORLD_CURRENT_ELAPSED');
    return { state: [camp, danger, stash].join(':'), elapsed: Number(elapsed),
      revision: Number(revision), position: Number(position), frame: frame.frame, hint, visibility };
  });
  assert.deepEqual(transitions.map(transition => transition.state), [unsafe, safe], 'RUN_WORLD_TRANSITION_ORDER');
  const [before, after] = transitions;
  assert.equal(before.hint, instructions + startReach + ' Rest is unsafe with an enemy nearby.',
    'RUN_WORLD_UNSAFE_HINT');
  assert.equal(after.hint, instructions + campReach + ' Safe to rest.', 'RUN_WORLD_SAFE_HINT');
  assert.equal(before.position, -8000, 'RUN_WORLD_SPAWN');
  assert.ok(after.position >= -6500 && after.position > before.position, 'RUN_WORLD_MOVED_INTO_ACCESS');
  assert.ok(after.elapsed > before.elapsed && after.revision > before.revision, 'RUN_WORLD_ELAPSED_ADVANCED');
  return transitions;
}

function volumes(row) {
  const { Master, Effects, Ambience, Music, Muted } = row.runMenu;
  return { Master, Effects, Ambience, Music, Muted };
}

// The decibels each bus must have: amplitude is the percentage from 50 % up and twice its square below, 0 % is muted.
function decibels(percent) {
  const share = percent / 100;
  return percent === 0 ? null : 20 * Math.log10(share >= 0.5 ? share : 2 * share * share);
}

function verifyBuses(row, label) {
  const sound = volumes(row);
  for (const bus of ['Master', 'Effects', 'Ambience', 'Music']) {
    const expected = bus === 'Master' && sound.Muted ? null : decibels(sound[bus]);
    const actual = row.runMenu.Buses[bus];
    assert.ok(expected === null ? actual === null : Math.abs(actual - expected) < 0.01,
      label + ' ' + bus + ' bus ' + actual + ' dB, expected ' + expected);
  }
}

// The settings of a profile lie in its own folder, which has the ID that the record shows.
const settingsFile = (peer, row, name) => path.join(peer.profileRoot, row.profile.PlayerId, name);

// Settings of the start menu leads to the sound page: its volumes act at once, and Escape saves them and goes back to
// the settings and then to the button.
async function verifyStartSound(peer, subject, deadline, awaitRow, menu) {
  const tap = async name => {
    await key(peer, subject, deadline, GODOT_KEYS[name], true);
    await key(peer, subject, deadline, GODOT_KEYS[name], false);
  };
  const file = settingsFile(peer, menu, 'preferences.json');
  const before = fs.readFileSync(file, 'utf8');
  const settings = async (focused, label, after = 0) => awaitRow(row => !row.ready && row.runMenu.Page === 'Settings'
    && row.runMenu.Focused === focused && row.frame > after, label);
  await activate(peer, subject, deadline, 'Menu/Settings');
  await settings('Sound', 'the start menu opens the settings');
  await tap('enter');
  const opened = await awaitRow(row => !row.ready && row.runMenu.Page === 'Sound' && row.runMenu.Focused === 'Master',
    'the settings open the sound page');
  assert.equal(opened.runMenu.Role, null, 'START_SOUND_HAS_NO_RUN');
  assert.equal(fs.readFileSync(file, 'utf8'), before, 'START_SOUND_KEEPS_THE_FILE');
  await tap('left');
  const quieter = await awaitRow(row => row.runMenu.Page === 'Sound' && row.runMenu.Master === 85,
    'Left lowers the volume in the start menu');
  verifyBuses(quieter, 'START_SOUND_VOLUME');
  await tap('escape');
  await settings('Sound', 'Escape returns to the settings', quieter.frame);
  await tap('escape');
  const closed = await awaitRow(row => !row.ready && !row.runMenu.Open && row.frame > quieter.frame,
    'Escape returns to the start menu');
  assert.equal(closed.snapshot, null, 'START_SOUND_STARTS_NO_RUN');
  assert.equal(JSON.parse(fs.readFileSync(file, 'utf8')).sound.masterPercent, 85, 'START_SOUND_SAVED');
  // Enter with no control named reaches the focused one: the card gave the focus back to the button that opened it.
  await tap('enter');
  const again = await settings('Sound', 'the Settings button has the focus again', closed.frame);
  await tap('enter');
  await awaitRow(row => row.runMenu.Page === 'Sound' && row.frame > again.frame, 'the sound page opens again');
  await tap('right');
  await awaitRow(row => row.runMenu.Master === 90, 'Right raises the volume again');
  await tap('up');
  const page = await awaitRow(row => row.runMenu.Page === 'Sound' && row.runMenu.Focused === 'Back', 'Up reaches Back');
  await tap('enter');
  await settings('Sound', 'Back returns to the settings', page.frame);
  await tap('up');
  const last = await settings('Back', 'Up reaches Back of the settings');
  await tap('enter');
  const back = await awaitRow(row => !row.ready && !row.runMenu.Open && row.frame > last.frame,
    'Back returns to the start menu');
  return { opened, quieter, closed, back };
}

// Reads a file that the game may be replacing at this moment. Windows refuses to open it then, so a poll sees nothing yet
// and asks again.
function settled(read) {
  try {
    return read();
  } catch (error) {
    if (['EBUSY', 'EPERM', 'EACCES', 'ENOENT'].includes(error.code)) return null;
    throw error;
  }
}

// The controls page gives a field the next key or mouse button, clears it, saves every change at once and restores the
// shipped buttons. The menu's first page is open with Sound focused, and stays open with Controls focused.
async function verifyControls(peer, subject, deadline, tap, click, shown) {
  const file = settingsFile(peer, latest(peer, subject.nonce, () => true), 'controls.json');
  const saved = () => JSON.parse(fs.readFileSync(file, 'utf8')).bindings;
  // A game without a window has a square view of 1280 x 1280.
  const inWindow = ([x, y, width, height]) => x >= 0 && y >= 0 && width > 100 && height > 30 && x + width <= 1280
    && y + height <= 1280;
  const field = (action, side, label, more) => shown('Controls', 'Binding', label, row =>
    row.runMenu.BindingAction === action && row.runMenu.BindingField === side && more(row.runMenu));
  // The page Picture stands between Sound and Controls.
  await tap('down');
  await shown('Main', 'Picture', 'Down from Sound reaches Picture');
  await tap('down');
  await tap('enter');
  const opened = await field('MoveLeft', 'Primary', 'Enter on Controls shows the buttons', menu => !menu.Listening);
  assert.deepEqual(opened.runMenu.Bindings.MoveRight, [rightKey, GODOT_KEYS.right], 'SHIPPED_CONTROLS');
  assert.equal(fs.existsSync(file), false, 'CONTROLS_ARE_SAVED_ONLY_AFTER_A_CHANGE');
  await tap('down');
  await tap('right');
  await tap('enter');
  await field('MoveRight', 'Secondary', 'Enter waits for a button', menu => menu.Listening);
  const press = async code => {
    await key(peer, subject, deadline, code, true);
    await key(peer, subject, deadline, code, false);
  };
  await press(otherKey);
  const changed = await field('MoveRight', 'Secondary', 'the next key is the button', menu => !menu.Listening
    && menu.Bindings.MoveRight[1] === otherKey);
  assert.deepEqual(saved().MoveRight, [rightKey, otherKey], 'CONTROLS_FILE');
  await press(deleteKey);
  await field('MoveRight', 'Secondary', 'Delete clears the field', menu => menu.Bindings.MoveRight[1] === null);
  await tap('enter');
  await click(5, 5);
  const mouse = await field('MoveRight', 'Secondary', 'a mouse button is taken from the right hand',
    menu => !menu.Listening && menu.Bindings.MoveRight[1] === -1 && menu.Bindings.RightHand[0] === null);
  await tap('enter');
  await tap('escape');
  await field('MoveRight', 'Secondary', 'Escape only ends the waiting', menu => !menu.Listening);
  await tap('up');
  await tap('up');
  await tap('up');
  await tap('enter');
  const reset = await shown('Controls', 'Reset', 'Reset restores the shipped buttons',
    row => row.runMenu.Bindings.RightHand[0] === -1);
  assert.ok(inWindow(opened.runMenu.Area) && inWindow(reset.runMenu.Area), 'CONTROLS_PAGE_FITS_THE_WINDOW');
  assert.deepEqual(reset.runMenu.Bindings, opened.runMenu.Bindings, 'RESET_CONTROLS');
  assert.deepEqual(saved(), opened.runMenu.Bindings, 'RESET_CONTROLS_FILE');
  await tap('up');
  const scrolled = await field('Map', 'Secondary', 'the rows follow the focus', menu => inWindow(menu.Area));
  await tap('escape');
  await shown('Main', 'Controls', 'Escape returns to the first page from the controls');
  return { opened, changed, mouse, reset, scrolled };
}

// Save game writes one file of the run while the world goes on; the menu and the focus stay where they are.
async function verifySave(peer, tap, shown, elapsed) {
  await tap('down');
  const before = await shown('Main', 'Save', 'Down reaches Save game', row => row.persistence.Save.Progress === 'Idle');
  assert.equal(before.persistence.Screen, 'World', 'PERSISTENCE_SCREEN_WORLD');
  assert.match(before.persistence.RunId, /^[0-9a-f]{32}$/, 'PERSISTENCE_RUN_ID');
  assert.equal(before.persistence.RunName, before.profile.DisplayName + "'s camp", 'PERSISTENCE_RUN_NAME');
  const pressedAt = Date.now();
  await tap('enter');
  const done = await shown('Main', 'Save', 'the save is finished and the menu stays open', row =>
    row.persistence.Save.Progress === 'Done' && row.persistence.Save.Type === 'Manual'
      && row.persistence.Save.Number === before.persistence.Save.Number + 1);
  const seconds = (Date.now() - pressedAt) / 1000;
  await shown('Main', 'Save', 'the frames after the save', row => row.frame >= done.frame + 10);
  const later = frames(peer).filter(row => row.frame <= done.frame + 10).at(-1);
  assert.ok(elapsed(later) >= elapsed(before) + 200, 'SAVE_STOPS_THE_WORLD ' + (elapsed(later) - elapsed(before)));
  const folder = path.join(peer.profileRoot, 'saves');
  const files = fs.readdirSync(folder, { recursive: true, withFileTypes: true }).filter(entry => entry.isFile());
  assert.equal(files.length, 1, 'SAVE_ONE_FILE');
  assert.match(files[0].name, /-manual\.kzsave$/, 'SAVE_FILE_NAME');
  assert.equal(files[0].parentPath, path.join(folder, done.persistence.RunId), 'SAVE_FILE_PLACE');
  assert.ok(fs.statSync(path.join(files[0].parentPath, files[0].name)).size > 0, 'SAVE_FILE_EMPTY');
  assert.equal(addresses(JSON.stringify(done.persistence)), null, 'PERSISTENCE_ADDRESSES');
  return { before, done, later, seconds, worldMilliseconds: elapsed(later) - elapsed(before) };
}

// Escape opens the in-run menu over a running world; its sound page changes the buses and saves; Escape closes it.
async function verifyRunMenu(peer, subject, deadline, awaitRow) {
  const tap = async name => {
    await key(peer, subject, deadline, GODOT_KEYS[name], true);
    await key(peer, subject, deadline, GODOT_KEYS[name], false);
  };
  const click = async (x, y) => {
    await input(peer, subject, deadline, { action: 'click-world', x, y, pressed: true });
    await input(peer, subject, deadline, { action: 'click-world', x, y, pressed: false });
  };
  const shown = (page, focused, label, more = () => true) => awaitRow(row => row.ready && row.runMenu.Page === page
    && row.runMenu.Focused === focused && more(row), label);
  const position = row => actor(row, peer.profile).PositionSubunits;
  const elapsed = row => actor(row, peer.profile).ElapsedMilliseconds;

  await key(peer, subject, deadline, rightKey, true);
  const walking = await awaitRow(row => row.direction === 1 && row.polledRight, 'right held before the menu opens');
  assert.equal(walking.runMenu.Open, false, 'RUN_MENU_STARTS_CLOSED');
  const saved = () => JSON.parse(fs.readFileSync(settingsFile(peer, walking, 'preferences.json'), 'utf8'));
  await tap('escape');
  const opened = await shown('Main', 'Resume', 'Escape opens the in-run menu and stops the walk',
    row => row.direction === 0 && row.polledRight && row.lastAcceptedIntent?.Direction === 0);
  assert.equal(opened.runMenu.Role, 'Solo', 'RUN_MENU_ROLE');
  await click(200, 400);
  const running = await shown('Main', 'Resume', 'the world runs on under the menu',
    row => elapsed(row) > elapsed(opened) + 200);
  assert.equal(running.snapshot.SessionId, walking.snapshot.SessionId, 'RUN_MENU_KEEPS_THE_RUN');
  assert.equal(position(running), position(opened), 'RUN_MENU_STOPS_THE_SURVIVOR');
  assert.deepEqual([running.runAction, running.runPose?.StrikeAt ?? null], [opened.runAction, null],
    'RUN_MENU_CLICK_DOES_NOT_ATTACK');

  const save = await verifySave(peer, tap, shown, elapsed);
  await tap('down');
  await shown('Main', 'Sound', 'Down goes on to Sound');
  await tap('enter');
  const sound = await shown('Sound', 'Master', 'Enter on Sound shows the volumes');
  assert.deepEqual(volumes(sound), { Master: 90, Effects: 40, Ambience: 60, Music: 50, Muted: false }, 'SAVED_VOLUMES');
  verifyBuses(sound, 'SAVED_VOLUMES');
  await tap('up');
  await tap('up');
  await tap('enter');
  const reset = await shown('Sound', 'Reset', 'Reset restores the shipped volumes', row => row.runMenu.Master === 80);
  assert.deepEqual(volumes(reset), { Master: 80, Effects: 80, Ambience: 60, Music: 50, Muted: false },
    'SHIPPED_VOLUMES');
  verifyBuses(reset, 'SHIPPED_VOLUMES');
  await tap('up');
  await tap('up');
  const music = await shown('Sound', 'Music', 'Up reaches the music slider', row => row.runMenu.Area?.[2] > 100);
  await tap('up');
  await tap('up');
  await tap('left');
  const quieter = await shown('Sound', 'Effects', 'Left lowers only the focused volume', row => row.runMenu.Effects === 75);
  verifyBuses(quieter, 'KEYBOARD_VOLUME');
  await waitFor([peer], deadline, () => settled(saved)?.sound.effectsPercent === 75, 'the settled volume is saved');
  const [x, y, , height] = music.runMenu.Area;
  await click(x + 1, y + height / 2);
  const silent = await shown('Sound', 'Music', 'a click on the slider sets its volume', row => row.runMenu.Music === 0);
  verifyBuses(silent, 'MOUSE_VOLUME');
  await tap('down');
  await tap('enter');
  const muted = await shown('Sound', 'Mute', 'Mute all silences the master bus', row => row.runMenu.Muted);
  verifyBuses(muted, 'MUTED');
  await tap('escape');
  await shown('Main', 'Sound', 'Escape returns to the first page');
  assert.deepEqual(saved(), { schema: 1, sound: { masterPercent: 80, effectsPercent: 75, ambiencePercent: 60,
    musicPercent: 0, muted: true } }, 'PREFERENCES_FILE');
  const controls = await verifyControls(peer, subject, deadline, tap, click, shown);
  await tap('escape');
  const resumed = await awaitRow(row => row.ready && !row.runMenu.Open && row.frame > muted.frame,
    'Escape closes the menu and the run goes on');
  assert.equal(resumed.snapshot.SessionId, walking.snapshot.SessionId, 'RESUME_KEEPS_THE_RUN');
  const idle = await awaitRow(row => row.frame >= resumed.frame + 2, 'the old hold stays blocked after the menu');
  assert.ok(idle.polledRight && idle.direction === 0, 'RESUME_NEEDS_A_NEW_PRESS');
  await key(peer, subject, deadline, rightKey, false);
  return { walking, opened, running, save, sound, reset, quieter, silent, muted, controls, resumed };
}

async function verifyFreshStart(peer, subject, deadline, awaitRow, seeded) {
  await key(peer, subject, deadline, rightKey, true);
  await awaitRow(row => row.direction === 1 && row.polledRight, 'right pressed before leaving the world');
  await leave(peer, subject, deadline);
  const menu = await awaitRow(row => !row.ready && !row.snapshot && row.nativeActors === 0
    && row.direction === 0 && row.polledRight && row.lastInput?.key === GODOT_KEYS.enter,
  'main menu after leaving through the in-run menu while right remained physically pressed');
  await startGame(peer, subject, deadline);
  const started = await awaitRow(row => readySolo(row, peer) && hasTransition(row, ordinary),
    'fresh ordinary run without the owned geometry');
  assert.notEqual(started.snapshot.SessionId, seeded.snapshot.SessionId, 'RESTART_SESSION_REUSED');
  assert.notEqual(actor(started, peer.profile).ActorId, actor(seeded, peer.profile).ActorId, 'RESTART_ACTOR_REUSED');
  const checked = await awaitRow(row => row.frame >= started.frame + 2 && readySolo(row, peer),
    'fresh actor stays idle through further ticks');
  assert.ok(checked.polledRight, 'RESTART_PHYSICAL_KEY_STILL_HELD');
  assert.equal(checked.direction, 0, 'RESTART_CLEARED_HELD_INPUT');
  assert.equal(actor(checked, peer.profile).PositionSubunits, -8000, 'RESTART_FRESH_POSITION');
  const receipts = checked.events.filter(event => event.startsWith('run-world:'));
  assert.equal(receipts.length, 1, 'ORDINARY_START_SINGLE_WORLD_STATE');
  assert.equal(receipts[0].split('|').slice(1).join('|'),
    'visible|' + instructions + startReach + ' Safe to rest.', 'ORDINARY_START_HINT');
  await key(peer, subject, deadline, rightKey, false);
  return { menu, started, checked };
}

async function verifyActionInput(peer, subject, deadline, awaitRow) {
  const shift = 4194325;
  const space = 32;
  await key(peer, subject, deadline, shift, true);
  await key(peer, subject, deadline, rightKey, true);
  const sprint = await awaitRow(row => row.direction === 1 && row.runPose?.Movement === 'faster',
    'authored faster movement from ordinary Shift and D');
  await key(peer, subject, deadline, space, true);
  const jump = await awaitRow(row => row.runPose?.Movement === 'jump' && row.runPose.Height > 0,
    'ordinary Space reaches host jump and positive current height');
  await key(peer, subject, deadline, space, false);
  await key(peer, subject, deadline, rightKey, false);
  await key(peer, subject, deadline, shift, false);
  await awaitRow(row => row.runPose?.Height === 0 && row.direction === 0, 'returned to ground after release');

  // The world is drawn 2.5 times enlarged about the ground line at screen y 624 (WorldCamera.Zoom), 16 world pixels per
  // unit: screen y 554 is 70 screen px = 28 world px = 1.75 u above the ground.
  const click = pressed => input(peer, subject, deadline, {action: 'click-world', x: 640, y: 554, pressed});
  await click(true);
  const attack = await awaitRow(row => row.runPose?.StrikeAt != null && row.runAction?.status === 'Accepted',
    'ordinary left click reaches one current melee action through the world GUI surface');
  // The zoomed canvas transform is inverted in single precision, so the aim is 1 750 subunits within half a subunit.
  assert.ok(Number.isFinite(attack.aim?.x) && Math.abs(attack.aim.y - 1750) < 0.5, 'NATIVE_ATTACK_AIM_COORDINATES');
  await click(true);
  const held = await awaitRow(row => row.frame > attack.frame + 2, 'repeated button remains physically held');
  assert.equal(held.runAction?.sequence, attack.runAction.sequence, 'HELD_ATTACK_IS_NOT_RESUBMITTED');
  await click(false);
  return { sprint, jump, attack, held };
}

async function verifyInventory(peer, subject, deadline, awaitRow) {
  const inventoryKey = 73;
  await key(peer, subject, deadline, inventoryKey, true);
  const open = await awaitRow(row => row.inventoryOpen && row.inventorySlots === 12,
    'ordinary I opens twelve native equipment slots');
  assert.ok(open.hud?.Health > 0 && open.hud.Stamina > 0 && open.hud.slots === 4,
    'COMMITTED_LIVE_HUD_REMOVES_NO_OWNED_PANEL');
  await key(peer, subject, deadline, inventoryKey, false);
  await input(peer, subject, deadline,
    {action: 'focus', control: 'InventoryWorkspace/InventoryPanels/equipment_torso-clothing'});
  const details = await awaitRow(row => row.inventoryOpen && row.inventoryDetails,
    'keyboard focus shows the equipped item details');
  await key(peer, subject, deadline, rightKey, true);
  const held = await awaitRow(row => row.inventoryOpen && row.polledRight
    && actor(row, peer.profile)?.ElapsedMilliseconds > actor(open, peer.profile).ElapsedMilliseconds + 30,
  'world time continues while inventory captures held movement');
  assert.equal(held.direction, 0, 'INVENTORY_BLOCKS_MOVEMENT');
  assert.equal(actor(held, peer.profile).PositionSubunits, actor(open, peer.profile).PositionSubunits,
    'INVENTORY_PRESERVES_ACTOR_POSITION');
  await key(peer, subject, deadline, escapeKey, true);
  await key(peer, subject, deadline, escapeKey, false);
  const closed = await awaitRow(row => row.ready && !row.inventoryOpen && !row.inventoryDetails
      && row.polledRight && row.direction === 0,
    'Escape dismisses inventory and keeps the old physical hold blocked');
  await key(peer, subject, deadline, rightKey, false);
  await activate(peer, subject, deadline, 'RunHud/Actions/OpenInventory');
  const button = await awaitRow(row => row.frame > closed.frame && row.inventoryOpen && row.hud?.slots === 4,
    'native Open inventory action reaches the same committed workspace');
  await key(peer, subject, deadline, escapeKey, true);
  await key(peer, subject, deadline, escapeKey, false);
  await awaitRow(row => row.frame > button.frame && !row.inventoryOpen, 'Escape closes the HUD-opened workspace');
  return {open, details, held, closed, button};
}

// M opens the map frame over the running world. It takes every key, and each way to close it gives the keys back.
async function verifyMap(peer, subject, deadline, awaitRow) {
  const interactKey = 69;
  const inventoryKey = 73;
  // The bag needs up to 900 ms after I until its window shows (BagOpening), so a check waits longer than that.
  const bagTime = 1000;
  const tap = async code => {
    await key(peer, subject, deadline, code, true);
    await key(peer, subject, deadline, code, false);
  };
  const position = row => actor(row, peer.profile).PositionSubunits;
  const elapsed = row => actor(row, peer.profile).ElapsedMilliseconds;

  await key(peer, subject, deadline, rightKey, true);
  const walking = await awaitRow(row => row.direction === 1 && row.polledRight, 'right held before the map opens');
  assert.equal(walking.campaign.Map.Open, false, 'MAP_STARTS_CLOSED');
  await tap(mapKey);
  const opened = await awaitRow(row => row.campaign.Map.Open && row.direction === 0 && row.polledRight
    && row.lastAcceptedIntent?.Direction === 0, 'M opens the map and stops the walk');
  await tap(interactKey);
  await tap(inventoryKey);
  const pressed = await awaitRow(row => row.lastInput?.key === inventoryKey && !row.lastInput.pressed,
    'E and I under the map');
  const running = await awaitRow(row => row.campaign.Map.Open && elapsed(row) > elapsed(pressed) + bagTime,
    'the world runs on under the map');
  assert.equal(position(running), position(opened), 'MAP_STOPS_THE_SURVIVOR');
  assert.equal(running.direction, 0, 'MAP_BLOCKS_MOVEMENT');
  assert.equal(running.inventoryOpen, false, 'MAP_KEEPS_THE_INVENTORY_CLOSED');
  await tap(escapeKey);
  const closed = await awaitRow(row => row.ready && !row.campaign.Map.Open && row.frame > running.frame,
    'Escape closes only the map');
  assert.equal(closed.runMenu.Open, false, 'MAP_ESCAPE_OPENS_NO_MENU');
  const idle = await awaitRow(row => row.frame >= closed.frame + 2, 'the old hold stays blocked after the map');
  assert.ok(idle.polledRight && idle.direction === 0 && !idle.inventoryOpen, 'MAP_NEEDS_A_NEW_PRESS');
  await key(peer, subject, deadline, rightKey, false);
  await key(peer, subject, deadline, rightKey, true);
  const moving = await awaitRow(row => row.direction === 1 && position(row) > position(idle),
    'a new press moves the survivor after the map');
  await key(peer, subject, deadline, rightKey, false);
  await tap(mapKey);
  const again = await awaitRow(row => row.campaign.Map.Open && row.frame > moving.frame, 'M opens the map again');
  await activate(peer, subject, deadline, 'CampaignMap/Close');
  const button = await awaitRow(row => !row.campaign.Map.Open && row.frame > again.frame, 'Close map closes the map');
  await tap(escapeKey);
  const menu = await awaitRow(row => row.runMenu.Open && row.frame > button.frame, 'Escape opens the in-run menu');
  // The open in-run menu owns every key of a run: no panel opens under it.
  let kept = menu;
  for (const code of [interactKey, mapKey, inventoryKey]) {
    await tap(code);
    const taken = await awaitRow(row => row.lastInput?.key === code && !row.lastInput.pressed && row.frame > kept.frame,
      'the in-run menu takes the key ' + code);
    kept = await awaitRow(row => elapsed(row) > elapsed(taken) + (code === inventoryKey ? bagTime : 50),
      'the time after the key ' + code);
    assert.deepEqual([kept.inventoryOpen, kept.campWindow?.Open ?? false, kept.campWindow?.Site ?? null,
      kept.campaign.Map.Open, kept.runMenu.Open], [false, false, null, false, true], 'RUN_MENU_OWNS_THE_KEY_' + code);
  }
  await tap(escapeKey);
  const resumed = await awaitRow(row => !row.runMenu.Open && row.frame > kept.frame, 'Escape closes the in-run menu');
  return { walking, opened, running, closed, idle, moving, again, button, menu, kept, resumed };
}

// The map opens and closes with the button that the controls page gives it: first another key, then the left mouse button
// beside M. On the mouse it opens from the world alone, and Escape always closes it. The last choice stays for the
// spectator, who has no other use for a mouse button.
async function verifyMapButton(peer, subject, deadline, awaitRow) {
  const tap = async code => {
    await key(peer, subject, deadline, code, true);
    await key(peer, subject, deadline, code, false);
  };
  const click = async (x, y) => {
    await input(peer, subject, deadline, { action: 'click-world', x, y, pressed: true });
    await input(peer, subject, deadline, { action: 'click-world', x, y, pressed: false });
  };
  const mapField = (side, listening, wanted, label) => awaitRow(row => row.runMenu.Page === 'Controls'
    && row.runMenu.BindingAction === 'Map' && row.runMenu.BindingField === side && row.runMenu.Listening === listening
    && JSON.stringify(row.runMenu.Bindings.Map) === JSON.stringify(wanted), label);
  // Controls is the fifth entry of the first page, after Resume, Save, Sound and Picture. From the first field the row of the
  // map, the last one, is three steps up: Back, Reset, map.
  const toMap = async () => {
    for (const code of [escapeKey, GODOT_KEYS.down, GODOT_KEYS.down, GODOT_KEYS.down, GODOT_KEYS.down, GODOT_KEYS.enter,
      GODOT_KEYS.up, GODOT_KEYS.up, GODOT_KEYS.up]) await tap(code);
  };
  const leave = async () => {
    await tap(escapeKey);
    await tap(escapeKey);
    return awaitRow(row => row.ready && !row.runMenu.Open && row.lastInput?.key === escapeKey, 'the menu is closed');
  };
  const later = row => awaitRow(next => next.frame > row.frame + 3, 'the frames after the press');

  await toMap();
  await mapField('Primary', false, [mapKey, null], 'Up reaches the row of the map');
  await tap(GODOT_KEYS.enter);
  await mapField('Primary', true, [mapKey, null], 'the map waits for a button');
  await tap(otherKey);
  const changed = await mapField('Primary', false, [otherKey, null], 'the map has another key');
  await leave();
  await tap(mapKey);
  const old = await later(await awaitRow(row => row.lastInput?.key === mapKey && !row.lastInput.pressed, 'M is pressed'));
  assert.equal(old.campaign.Map.Open, false, 'OLD_MAP_KEY_DOES_NOTHING');
  await tap(otherKey);
  const opened = await awaitRow(row => row.campaign.Map.Open, 'the new key opens the map');
  await tap(otherKey);
  const closed = await awaitRow(row => !row.campaign.Map.Open && row.frame > opened.frame, 'the new key closes the map');

  await toMap();
  await mapField('Primary', false, [otherKey, null], 'the page keeps the new key');
  await tap(GODOT_KEYS.enter);
  await mapField('Primary', true, [otherKey, null], 'the map waits for a mouse button');
  await click(5, 5);
  const mouse = await mapField('Primary', false, [-1, null], 'the map has the left mouse button');
  assert.equal(mouse.runMenu.Bindings.RightHand[0], null, 'MAP_BUTTON_LEAVES_THE_RIGHT_HAND');
  await tap(GODOT_KEYS.right);
  await tap(GODOT_KEYS.enter);
  await mapField('Secondary', true, [-1, null], 'the second field waits');
  await tap(mapKey);
  await mapField('Secondary', false, [-1, mapKey], 'M is the second button of the map');
  const world = await leave();
  await click(640, 470);
  const clicked = await awaitRow(row => row.campaign.Map.Open && row.frame > world.frame, 'a click on the world opens the map');
  assert.equal(clicked.runAction?.sequence ?? null, world.runAction?.sequence ?? null, 'MAP_CLICK_IS_NO_ATTACK');
  await click(640, 470);
  const kept = await later(await awaitRow(row => row.frame > clicked.frame + 1, 'a click on the open map'));
  assert.equal(kept.campaign.Map.Open, true, 'WORLD_CLICK_DOES_NOTHING_UNDER_THE_MAP');
  await tap(escapeKey);
  const escaped = await later(await awaitRow(row => !row.campaign.Map.Open && row.frame > kept.frame, 'Escape closes the map'));
  assert.deepEqual([escaped.campaign.Map.Open, escaped.runMenu.Open], [false, false], 'ESCAPE_CLOSES_THE_MAP_ALONE');
  return { changed, old, opened, closed, mouse, clicked, kept, escaped };
}

async function verifyNearby(peer, subject, deadline, awaitRow) {
  const interact = 69;
  const panelPath = 'InventoryWorkspace/InventoryPanels/';
  const tap = async code => {
    await key(peer, subject, deadline, code, true);
    await key(peer, subject, deadline, code, false);
  };
  await tap(interact);
  // Several targets are in reach here, so E must show the list first. The camp stands in its first row with the focus.
  // The rows take no focus of the engine, so the key goes to the game.
  const reached = await awaitRow(row => row.ready && (row.inventoryOpen || row.campaign.Targets?.Open === true),
    'E opens the list of the targets');
  assert.ok(!reached.inventoryOpen && reached.campaign.Targets.Open, 'NEARBY_WITHOUT_LIST');
  const {Rows: rows, Focus: focus} = reached.campaign.Targets;
  assert.ok(rows?.length > 1 && rows[0].Kind === 'Camp' && focus === 0,
    'NEARBY_TARGET_ROWS ' + JSON.stringify(reached.campaign.Targets));
  await tap(GODOT_KEYS.enter);
  const open = await awaitRow(row => row.ready && row.inventoryOpen && row.inventorySlots === 12,
    'ordinary E opens reachable inventories without replacing carried equipment');
  if (open.nearby?.kind !== 'Stash') {
    await activate(peer, subject, deadline, panelPath + 'NearbyChoices/Rows/NearbyChoice_Stash');
  }
  const stash = await awaitRow(row => row.inventoryOpen && row.nearby?.kind === 'Stash' && row.nearby.page === 1,
    'native selection installs the actual authorized stash and initial page');
  assert.equal(stash.runAction?.status, 'Ready', 'NEARBY_AUTHORITY_ACCEPTED_TARGET');
  await activate(peer, subject, deadline, panelPath + 'NextStashPage');
  const next = await awaitRow(row => row.inventoryOpen && row.nearby?.page === 2,
    'native Next installs the current second stash page');
  await activate(peer, subject, deadline, panelPath + 'PreviousStashPage');
  const previous = await awaitRow(row => row.frame > next.frame && row.inventoryOpen && row.nearby?.page === 1,
    'native Previous uses the new grant and returns to the first page');
  await tap(escapeKey);
  const closed = await awaitRow(row => row.ready && !row.inventoryOpen && row.nearby?.page === 0,
    'Escape removes the authorized panel and its selected page');
  return {open, stash, next, previous, closed};
}

async function verifySuccession(peer, subject, deadline, awaitRow) {
  const original = await awaitRow(row => row.ready && row.hud?.Health > 0 && !row.inventoryOpen,
    'the live controlled survivor before the deterministic hostile hit');
  await input(peer, subject, deadline, {action: 'spectator-proof-lethal'});
  const dead = await awaitRow(row => row.ready && row.spectator?.Visible && !row.spectator.CanRespawn
      && row.spectator.Status === 'Respawn available shortly' && row.hud === null,
    'actual lethal attack closes the live HUD and opens the gated native Respawn card');
  assert.equal(dead.spectator.DeathEpoch, original.spectator.generation, 'DEATH_RETIRES_EXACT_CONTROL');
  await key(peer, subject, deadline, rightKey, true);
  const held = await awaitRow(row => row.spectator?.Visible && row.polledRight && row.direction === 0,
    'spectator movement keys are physically held without producing gameplay movement');
  await key(peer, subject, deadline, rightKey, false);
  const ready = await awaitRow(row => row.spectator?.Visible && row.spectator.CanRespawn,
    'elapsed time enables Respawn with the camera still held');
  assert.equal(ready.spectator.Camera, dead.spectator.Camera, 'DEATH_CAMERA_HELD');
  assert.equal(ready.spectator.generation, 0, 'TIME_ALONE_DOES_NOT_ASSIGN');
  await key(peer, subject, deadline, mapKey, true);
  await key(peer, subject, deadline, mapKey, false);
  const map = await awaitRow(row => row.campaign.Map.Open && row.lastInput?.pressed === false,
    'M opens the map for a spectator');
  assert.equal(map.spectator.Visible, true, 'MAP_KEEPS_THE_SPECTATOR_STATE');
  await key(peer, subject, deadline, mapKey, true);
  await key(peer, subject, deadline, mapKey, false);
  await awaitRow(row => !row.campaign.Map.Open && row.frame > map.frame && row.spectator?.CanRespawn,
    'M closes the map and Respawn is ready as before');
  await input(peer, subject, deadline, { action: 'click-world', x: 1200, y: 900, pressed: true });
  await input(peer, subject, deadline, { action: 'click-world', x: 1200, y: 900, pressed: false });
  const clicked = await awaitRow(row => row.campaign.Map.Open && row.spectator?.Visible,
    'the mouse button of the map opens it for a spectator');
  await key(peer, subject, deadline, escapeKey, true);
  await key(peer, subject, deadline, escapeKey, false);
  await awaitRow(row => !row.campaign.Map.Open && !row.runMenu.Open && row.frame > clicked.frame
    && row.spectator?.CanRespawn, 'Escape closes the map of a spectator');
  await activate(peer, subject, deadline, 'SpectatorCard/Respawn');
  const assigned = await awaitRow(row => !row.spectator?.Visible && row.hud?.Health > 0
      && row.spectator.TransferNotice && row.spectator.TransferNotice === entryText(row),
    'native Respawn commits a real successor and restores the live HUD');
  assert.equal(assigned.bindingId, original.bindingId, 'RESPAWN_PRESERVES_BINDING');
  assert.equal(actor(assigned, peer.profile).ActorId, actor(original, peer.profile).ActorId,
    'RESPAWN_PRESERVES_TRANSPORT_ACTOR');
  assert.notEqual(assigned.spectator.survivor, original.spectator.survivor, 'RESPAWN_RETURNS_DIFFERENT_SURVIVOR');
  assert.ok(assigned.spectator.generation > original.spectator.generation, 'RESPAWN_FRESH_CONTROL_GENERATION');
  return {original, dead, held, ready, map, clicked, assigned};
}

async function smoke(context, folder) {
  const nonce = crypto.randomUUID();
  const directory = path.join(folder, nonce);
  fs.mkdirSync(directory);
  fs.writeFileSync(path.join(directory, 'observation.owner'), nonce, { flag: 'wx' });
  const userdata = path.join(directory, 'userdata');
  fs.mkdirSync(userdata);
  const env = {
    ...context.env,
    KZ_RUN_WORLD_PROOF: nonce,
    APPDATA: userdata,
    LOCALAPPDATA: userdata,
    XDG_DATA_HOME: userdata,
    XDG_CONFIG_HOME: userdata,
    XDG_CACHE_HOME: userdata,
  };
  const subject = { ...context, env, directory, nonce, rendered: false, platform: process.platform + '-' + process.arch };
  subject.project = await prepareProject(subject);
  const deadline = Date.now() + 45_000;
  const profiles = path.join(directory, 'profiles');
  fs.mkdirSync(profiles);
  const shared = path.join(profiles, 'preferences.json');
  const sharedText = JSON.stringify({ schema: 1, sound: savedSound });
  fs.writeFileSync(shared, sharedText);
  const peer = launch(subject, 'solo', 0, profiles);
  let failure;
  let menu;
  let before;
  let moved;
  let stopped;
  let worldTransitions;
  let steady;
  let startSound;
  let runMenu;
  let fresh;
  let actions;
  let inventory;
  let map;
  let mapButton;
  let nearby;
  let succession;
  let terminal;
  try {
    const awaitRow = (match, description) => waitFor([peer], deadline, () => latest(peer, nonce, match), description);
    menu = await awaitRow(row => !row.ready && !row.snapshot && row.nativeActors === 0 && row.direction === 0,
      'ordinary main menu');
    assert.equal(menu.runtimeVersion, expectedRuntime, 'NATIVE_GAME_RUNTIME');
    startSound = await verifyStartSound(peer, subject, deadline, awaitRow, menu);
    await startGame(peer, subject, deadline);
    before = await awaitRow(row => readySolo(row, peer) && hasTransition(row, unsafe),
      'one owned solo actor with blocked stash and unsafe rest');
    await key(peer, subject, deadline, rightKey, true);
    const initialPosition = actor(before, peer.profile).PositionSubunits;
    moved = await awaitRow(row => row.direction === 1 && row.polledRight === true && row.inputEvents > before.inputEvents
      && actor(row, peer.profile)?.PositionSubunits > initialPosition && hasTransition(row, safe),
    'rightward production movement into stash reach and safe rest');
    assert.equal(actor(moved, peer.profile).ActorId, actor(before, peer.profile).ActorId, 'MOVED_ACTOR_ID');
    await key(peer, subject, deadline, rightKey, false);
    stopped = await awaitRow(row => row.frame > moved.frame && row.direction === 0 && row.polledRight === false
      && row.lastInput?.key === rightKey && row.lastInput.pressed === false && row.lastAcceptedIntent?.Direction === 0,
    'native release and accepted neutral movement');
    steady = await awaitRow(row => row.frame >= stopped.frame + 2 && readySolo(row, peer), 'stationary after release');
    assert.equal(actor(steady, peer.profile).PositionSubunits, actor(stopped, peer.profile).PositionSubunits,
      'RELEASE_STOPPED_MOVEMENT');
    worldTransitions = verifyTransitions(peer, nonce, stopped);
    nearby = await verifyNearby(peer, subject, deadline, awaitRow);
    runMenu = await verifyRunMenu(peer, subject, deadline, awaitRow);
    fresh = await verifyFreshStart(peer, subject, deadline, awaitRow, before);
    actions = await verifyActionInput(peer, subject, deadline, awaitRow);
    inventory = await verifyInventory(peer, subject, deadline, awaitRow);
    map = await verifyMap(peer, subject, deadline, awaitRow);
    mapButton = await verifyMapButton(peer, subject, deadline, awaitRow);
    succession = await verifySuccession(peer, subject, deadline, awaitRow);
    await stop(peer, subject, deadline);
  } catch (error) {
    failure = error;
  } finally {
    try {
      terminal = await cleanup(peer);
    } catch (error) {
      failure ??= error;
    }
  }
  if (failure) throw failure;
  assert.equal(fs.readFileSync(shared, 'utf8'), sharedText, 'SHARED_PREFERENCES_ARE_ONLY_READ');
  assert.equal(terminal.quitAck.action, 'ordinary-Quit', 'NATIVE_QUIT_ACKNOWLEDGED');
  assert.equal(terminal.quitAck.pid, peer.pid, 'NATIVE_QUIT_PROCESS');
  assert.equal(terminal.quitAck.nonce, nonce, 'NATIVE_QUIT_NONCE');
  assert.equal(terminal.exit.code, 0, 'NATIVE_QUIT_EXIT');
  assert.equal(terminal.cleanupKill, false, 'NATIVE_QUIT_WITHOUT_CLEANUP_KILL');
  assert.ok(peer.output.trim(), 'NATIVE_RUN_LOG_MISSING');
  assert.ok(!/(?:SCRIPT ERROR:|ERROR:|Unhandled exception|FATAL)/.test(peer.output), 'NATIVE_ERROR_LOG');
  fs.writeFileSync(path.join(directory, 'movement.json'), JSON.stringify({
    nonce, revision: context.revision, pid: peer.pid, runtimeVersion: menu.runtimeVersion, before, moved, stopped, steady,
    fixtureInputs, worldBefore: worldTransitions[0], worldAfter: worldTransitions[1], startSound, runMenu, fresh, actions, inventory, map, mapButton, nearby,
    succession, terminal,
    inputDriver: 'synthetic-native-ParseInputEvent',
  }, null, 2) + '\n', { flag: 'wx' });
}

module.exports = { smoke };
