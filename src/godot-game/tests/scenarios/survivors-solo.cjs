'use strict';

const assert = require('node:assert/strict');
const run = require('./survivors-rendered.cjs');
const {helpers: native} = require('./survivors-headless.cjs');
const {zombie} = require('./survivors-fights.cjs');
const {draws} = require('../../tools/lan-checks/rendered.cjs');
const {named, within, title, key, actor, own, nearby, external, item} = run;

const saved = (state, name, peer, start, observations, pictures) =>
  run.finish(state, 'survivors.solo.' + name, [peer], start, observations, pictures);
const at = state => state.peers[0];
const drawn = (draw, path) => draw.controls.find(entry => entry.visible && entry.path === path);
// Spec 17.6: with the inventory open (the camp Stash tab is that same screen), the top row keeps health and stamina
// with the current numbers of the HUD state, and every control stays in its band. The numbers are whole points as in
// FoundationHudState.Points: cut down, and 1 is the least of somebody who lives.
const points = value => value <= 0 ? 0 : Math.max(1, Math.floor(value));
const told = (draw, path, value, maximum) => drawn(draw, path)?.text === points(value) + ' / ' + points(maximum);
function screenKept(row, draw) {
  if (!row.inventoryOpen) return true;
  const {MaximumHealth, MaximumStamina} = row.survivors.Views.status.Header;
  return run.vitalsKept(draw) && run.bandsKept(draw) && told(draw, 'RunHud/Health/Value', row.hud.Health, MaximumHealth)
    && told(draw, 'RunHud/Stamina/Value', row.hud.Stamina, MaximumStamina);
}
// The HUD of the world: Open inventory is shown, and health and stamina are named meters at their place in the corner.
function hudBack(draw) {
  const button = drawn(draw, 'RunHud/Actions/OpenInventory');
  return button?.clipped === false && [['Health', 26], ['Stamina', 58]].every(([name, top]) => {
    const value = drawn(draw, 'RunHud/' + name + '/Value');
    return value?.clipped === false && String(value.text).startsWith(name + ' ')
      && Math.abs(value.x - value.width / 2 - 26) <= 0.5 && Math.abs(value.y - value.height / 2 - top) <= 0.5;
  });
}
// Every solo image shows a settled, unclipped view in addition to the case's own state.
const shot = (state, peer, label, predicate, minimumFrame) => run.picture(state, peer, label,
  (row, draw) => run.settledView(draw) && screenKept(row, draw) && predicate(row, draw), minimumFrame);
const field = draw => draw.controls.find(entry => named('QuantityToMove')(entry) && entry.visible);
const contents = (row, id) => Object.entries(row.survivors.Views).find(([scope, view]) =>
  scope.startsWith('own.') && view.Header.ContainerId === id)?.[1].Rows ?? [];

async function world(state) {
  const peer = at(state), start = state.input.records.length;
  const first = await run.enter(state, peer, 'field');
  const initial = first.input;
  const camp = initial.survivors.World;
  assert(camp.CampLeft < camp.CampRight);
  const stationary = camp.Actors.filter(entry => entry.Hostile);
  assert.equal(stationary.length, 3);
  assert.equal(stationary[0].X, stationary[1].X);
  assert.notEqual(stationary[0].Id, stationary[1].Id);
  assert.deepEqual(camp.Defenses.map(({Id, Living}) => [Id, Living]),
    [['fixture.living-wall', true], ['fixture.broken-wall', false]]);
  const walked = await run.moveUntil(state, peer, key.right, row => actor(row)?.X > actor(initial).X + 500,
    'controlled native walk');
  const moved = await shot(state, peer, 'world-walked', (row, draw) => {
    const local = draw.actors.find(entry => entry.local);
    return local?.insideCamera && local.visible && actor(row)?.X > actor(initial).X + 500
      && draw.appearance.filter(entry => entry.kind === 'Actors' && entry.visible).length === camp.Actors.length
      && row.survivors.World.Actors.filter(entry => entry.Hostile)
        .every(entry => stationary.some(value => value.Id === entry.Id && value.X === entry.X));
  }, first.drawFrame);
  return saved(state, 'world', peer, start, {initial: first, walked}, [moved]);
}

async function movement(state) {
  const peer = at(state), start = state.input.records.length;
  const first = await run.enter(state, peer, 'field');
  assert.equal(first.input.hud.slots, 4);
  assert(first.input.survivors.Views.status.Header.Hud.Weight > 0);
  await run.look(state, peer, key.right);
  await run.press(state, peer, key.right, true);
  let walked, walking;
  try {
    const walkStart = await run.committed(peer, row => actor(row)?.Movement === 'walk', 'committed walk starts');
    walked = await run.committed(peer, row => !!(walking = run.motionInterval(walkStart.input, row, 'walk')),
      'walking displacement over committed time', walkStart.drawFrame);
  } finally { await run.press(state, peer, key.right, false); }
  await run.press(state, peer, key.shift, true);
  let sprinted, sprint;
  try {
    await run.press(state, peer, key.right, true);
    try {
      const sprintStart = await run.committed(peer, row => actor(row)?.Movement === 'faster',
        'committed sprint starts', walked.drawFrame);
      sprinted = await shot(state, peer, 'movement-sprint', row => {
        sprint = run.motionInterval(sprintStart.input, row, 'faster');
        return sprint?.speed > walking.speed && sprint.spent > 0;
      }, sprintStart.drawFrame);
    } finally { await run.press(state, peer, key.right, false); }
  } finally { await run.press(state, peer, key.shift, false); }
  const beforeJump = run.last(peer);
  await run.press(state, peer, key.jump, true);
  let airborne;
  try {
    airborne = await shot(state, peer, 'movement-air', row => {
      const player = actor(row);
      return player?.Movement === 'jump' && player.Y > row.survivors.World.Ground;
    }, beforeJump.drawFrame);
  } finally { await run.press(state, peer, key.jump, false); }
  await run.committed(peer, row => actor(row)?.Movement !== 'jump', 'first jump completed');
  await run.press(state, peer, key.jump, true);
  const airStart = await run.committed(peer, row => actor(row)?.Movement === 'jump', 'second jump committed');
  const airControl = await run.moveUntil(state, peer, key.left, row => actor(row)?.Movement === 'jump'
    && actor(row).X < actor(airStart.input).X, 'native aerial reversal');
  await run.press(state, peer, key.jump, false);
  const settled = await run.committed(peer, row => actor(row)?.Y === row.survivors.World.Ground, 'normal landing');
  const retreat = await backward(state, peer, walking);
  await run.tap(state, peer, key.inventory);
  const panel = await run.committed(peer, row => row.inventoryOpen, 'inventory captures controls');
  await run.tap(state, peer, key.jump);
  const blocked = await run.committed(peer, row => row.inventoryOpen && actor(row)?.Y === row.survivors.World.Ground,
    'panel keeps jump at ground', panel.drawFrame);
  await run.tap(state, peer, key.inventory);
  const closed = await run.committed(peer, row => !row.inventoryOpen, 'I closes the inventory', blocked.drawFrame);
  assert(hudBack(closed), 'the closed inventory gives back Open inventory and the health and stamina meters');
  return saved(state, 'movement', peer, start, {first, walked, walking, sprint, airControl, settled,
    back: retreat.back, turned: retreat.turned, blocked, closed}, [sprinted, airborne, retreat.picture]);
}

// The real pointer rests on the left, so D walks backward and keeps the look. Shift then turns the body into the run.
async function backward(state, peer, walking) {
  await run.look(state, peer, key.left);
  const before = run.last(peer).drawFrame;
  await run.press(state, peer, key.right, true);
  try {
    const started = await run.committed(peer, row => actor(row)?.Movement === 'back', 'committed backward walk starts',
      before);
    let back;
    const picture = await shot(state, peer, 'movement-back', (row, draw) => {
      back = run.motionInterval(started.input, row, 'back');
      return back?.elapsed >= 200 && draw.actors.find(entry => entry.local)?.facing === -1;
    }, started.drawFrame);
    run.checkBackward(walking, back);
    assert.equal(actor(picture.draw.input).Facing, -1, 'the look stays at the pointer');
    await run.press(state, peer, key.shift, true);
    try {
      const turned = await run.committed(peer, row => actor(row)?.Movement === 'faster' && actor(row).Facing === 1,
        'the run turns the body away from the pointer', picture.draw.drawFrame);
      return {picture, back, turned};
    } finally { await run.press(state, peer, key.shift, false); }
  } finally { await run.press(state, peer, key.right, false); }
}

async function inventory(state) {
  const peer = at(state), start = state.input.records.length;
  await run.enter(state, peer, 'field');
  await run.tap(state, peer, key.inventory);
  const equipped = await shot(state, peer, 'inventory-equipped', row => row.inventoryOpen
    && row.inventorySlots === 12 && !!item(row, 'own', 'IT-23'));
  const bag = item(equipped.draw.input, 'own', 'IT-23');
  await run.bagWindow(state, peer, named('equipment_backpack'), bag.Id, 'own');
  const open = await run.committed(peer, row => contents(row, bag.Id).some(entry => entry.DefinitionId === 'IT-22'),
    'current carried pouch');
  const pouch = contents(open.input, bag.Id).find(entry => entry.DefinitionId === 'IT-22');
  const inBag = name => within('/Bag_' + bag.Id + '/', name);
  await run.bagWindow(state, peer, inBag('Item_' + pouch.Id), pouch.Id, 'own');
  const nested = await shot(state, peer, 'inventory-nested', row => contents(row, pouch.Id)
    .some(entry => entry.DefinitionId === 'IT-08' && entry.Quantity === 6));
  const berries = contents(nested.draw.input, pouch.Id).find(entry => entry.DefinitionId === 'IT-08');
  const inPouch = name => within('/Bag_' + pouch.Id + '/', name);
  const seedItem = inPouch('Item_' + berries.Id);

  await run.choose(state, peer, seedItem, 'right');
  await run.choose(state, peer, title('Assign to quick slot'));
  await run.choose(state, peer, title('Slot 1'));
  const assigned = await run.committed(peer, row => own(row)?.Header.Quick.some(entry =>
    entry.Slot === 1 && entry.ItemId === berries.Id), 'physical context assignment');
  // Shift-press the stack, cross the drag start threshold onto the empty pouch cell (1, 0) and see the exact split
  // field open with Half = floor(6 / 2) while the button is still held.
  const stack = await run.control(peer, seedItem);
  const pouchBoard = await run.control(peer, inPouch('ItemCells'));
  const emptyCell = {x: pouchBoard.x - pouchBoard.width / 2 + 48, y: pouchBoard.y - pouchBoard.height / 2 + 16};
  const half = String(Math.floor(berries.Quantity / 2));
  await run.press(state, peer, key.shift, true);
  let opened;
  try {
    opened = await run.drag(state, peer, {x: stack.x, y: stack.y}, emptyCell, before => run.after(peer,
      draw => field(draw)?.text === half, 'Shift-drag opens the split field', before));
  } finally { await run.press(state, peer, key.shift, false); }
  const split = await shot(state, peer, 'inventory-split', (_, draw) => field(draw)?.text === half,
    opened.drawFrame - 1);
  await run.choose(state, peer, title('Move quantity'));
  const board = await run.control(peer, inPouch('ItemCells'));
  await run.click(state, peer, {x: board.x - board.width / 2 + 48, y: board.y - board.height / 2 + 16});
  const divided = await run.committed(peer, row => {
    const stack = contents(row, pouch.Id).filter(entry => entry.DefinitionId === berries.DefinitionId);
    return stack.length === 2 && stack.every(entry => entry.Quantity === 3)
      && stack.some(entry => entry.Id === berries.Id);
  }, 'exact integral split preserves source identity');

  // The pouch window opens above the backpack and its MoveBag grip covers the ammunition (Run 2b R2b-1: the press
  // moved the pouch window and reached no item), so close the pouch before the ammunition drag.
  await run.choose(state, peer, named('CloseBag_' + pouch.Id));
  await run.committed(peer, (_, draw) => !draw.controls.some(entry => entry.visible
    && entry.path.includes('/Bag_' + pouch.Id + '/')), 'physically closed pouch window');
  const ammo = contents(divided.input, bag.Id).find(entry => entry.DefinitionId === 'IT-02');
  const from = await run.control(peer, inBag('Item_' + ammo.Id));
  const bagBoard = await run.control(peer, inBag('ItemCells'));
  // The third row of 44 px cells (Y 2) spans 88-132 px below the board's top.
  const destination = {x: bagBoard.x - bagBoard.width / 2 + 16, y: bagBoard.y - bagBoard.height / 2 + 110};
  const preview = draw => draw.controls.find(entry => named('PlacementPreview')(entry) && entry.visible);
  // A draw without a preview keeps the wait going; it never reads the size of a missing preview.
  const shaped = wide => draw => {
    const shown = preview(draw);
    return !!shown && (wide ? shown.width > shown.height : shown.height > shown.width);
  };
  const mark = run.pressMark(peer);
  await run.explainPress(peer, mark, run.drag(state, peer, from, destination, async before => {
    const upright = await run.after(peer, shaped(false), 'upright ammunition placement preview', before);
    await run.tap(state, peer, key.rotate);
    return run.after(peer, shaped(true), 'rotated placement preview', upright.drawFrame);
  }));
  const rotated = await shot(state, peer, 'inventory-rotated', row => {
    const moved = contents(row, bag.Id).find(entry => entry.Id === ammo.Id);
    return moved?.Location.Rotated === true && moved.Location.X === 0 && moved.Location.Y === 2;
  });
  await run.choose(state, peer, named('CloseInventory'));
  await run.committed(peer, row => !row.inventoryOpen, 'native Close inventory');
  await run.tap(state, peer, key.food1);
  const food = await run.committed(peer, row => row.runAction?.status === 'Consumed'
    && row.hud.Health > 0 && !row.inventoryOpen, 'physical quick food after closing');
  await run.tap(state, peer, key.food1);
  const cooldown = await run.committed(peer, row => row.runAction?.sequence > food.input.runAction.sequence
    && /cooldown/i.test(row.runAction.status), 'visible real food cooldown');
  return saved(state, 'inventory', peer, start, {assigned, divided, food, cooldown}, [equipped, nested, split, rotated]);
}

async function stash(state) {
  const peer = at(state), start = state.input.records.length;
  const joined = await run.enter(state, peer, 'field');
  const selection = await overlappingSelection(state, peer, joined);
  await run.stash(state, peer);
  // The camp Stash tab (07-13): no Nearby inventories heading, and the preselected stash shown as the NearbyTarget
  // button on the tape row at y 80, in the upper case of the tape (D-01: E opens the camp window with the stash
  // selected, so no choose-prompt is drawn; spec 17.6).
  const first = await shot(state, peer, 'stash-first', (row, draw) => external(row)?.Header.Page === 1
    && external(row).Header.PageCount > 1 && row.nearby.kind === 'Stash' && row.campWindow?.Open === true
    && row.campWindow.Tab === 'Stash' && !draw.controls.some(entry => entry.visible && entry.text === 'Nearby inventories')
    && draw.controls.some(entry => entry.visible && entry.path.endsWith('/NearbyTarget') && /^Camp stash$/i.test(entry.text)
      && Math.abs(entry.y - entry.height / 2 - 80) <= 0.5));
  await run.choose(state, peer, named('NextStashPage'));
  const second = await shot(state, peer, 'stash-next', row => external(row)?.Header.Page === 2
    && row.nearby.page === 2, first.draw.drawFrame);
  await run.choose(state, peer, named('PreviousStashPage'));
  const back = await run.committed(peer, row => external(row)?.Header.Page === 1, 'returned to original stash page');
  const money = item(back.input, 'external', 'IT-01');
  const mark = run.pressMark(peer);
  await run.press(state, peer, key.control, true);
  try { await run.choose(state, peer, within('/NearbyStorage/', 'Item_' + money.Id)); }
  finally { await run.press(state, peer, key.control, false); }
  const committed = await run.explainPress(peer, mark, shot(state, peer, 'stash-withdrawal', row =>
    row.runAction?.status === 'Applied' && external(row)?.Rows.every(entry => entry.Id !== money.Id)
    && row.survivors.Views.status.Header.Hud.Money >= money.Quantity, back.drawFrame));
  const press = run.pressSince(peer, mark);
  await run.choose(state, peer, named('CloseCamp'));
  await run.moveUntil(state, peer, key.left, row => !nearby(row).some(entry => entry.Kind === 'Stash'),
    'walk out of the stash access range');
  const revoked = await shot(state, peer, 'stash-out-of-range', row => !external(row)
    && !nearby(row).some(entry => entry.Kind === 'Stash'));
  return saved(state, 'stash', peer, start, {back, money, press, cleared: selection.cleared, camp: true},
    [...selection.pictures, first, second, committed, revoked]);
}

async function overlappingSelection(state, peer, joined) {
  const candidates = nearby(joined.input).filter(row => row.Kind === 'Npc');
  assert(candidates.length >= 2, 'the stationary fixture exposes overlapping eligible targets');
  const [first, second] = candidates.slice(0, 2).map(row => row.Id);
  assert.equal(actor(joined.input, first).X, actor(joined.input, second).X);
  assert.equal(actor(joined.input, first).Y, actor(joined.input, second).Y);
  // E within the main building opens the camp window on Stash (07-13), whose target list opens from NearbyTarget.
  await run.committed(peer, row => row.campWindow?.AtMainBuilding === true, 'camp scope reports the main building');
  await run.useTarget(state, peer, 'Camp', 'main');
  const pictures = [];
  for (const [index, id] of [first, second].entries()) {
    await run.choose(state, peer, named('NearbyTarget'));
    await run.choose(state, peer, named('NearbyChoice_Npc_' + Buffer.from(id).toString('hex').toUpperCase()));
    pictures.push(await shot(state, peer, 'nearby-outline-' + index, (row, draw) => {
      const marks = draw.appearance.filter(art => art.kind === 'NearbySelection' && art.visible);
      return external(row)?.Header.TargetId === id && marks.length === 1 && marks[0].id === id && marks[0].outlined;
    }));
  }
  const before = await run.choose(state, peer, named('CloseCamp'));
  const cleared = await run.committed(peer, (row, draw) => !row.inventoryOpen && !row.campWindow?.Open && !external(row)
    && !draw.appearance.some(art => art.kind === 'NearbySelection'), 'dismissed target clears both visual cues', before);
  return {pictures, cleared};
}

// The stage the drawn bow of the controlled survivor shows, as RigNames calls it: "aim" at the full draw and while the
// pointer only aims, "recovery" from the shot to the end of its interval.
const bowStage = draw => draw.appearance.find(art => art.kind === 'Actors'
  && art.id === draw.input.survivors.control)?.bowStage;

async function combat(state) {
  const peer = at(state), start = state.input.records.length;
  await run.enter(state, peer, 'bow');
  const point = {x: 760, y: 454};
  await run.pointer(state, peer, point);
  const initial = await shot(state, peer, 'combat-ready', (row, draw) => actor(row)?.ArrowReady
    && item(row, 'own', 'IT-02')?.Quantity === 1 && !!row.hud && draw.crosshair);
  const bow = item(initial.draw.input, 'own', 'IT-07');
  // The real button stays down over the whole draw, and only its release spends the arrow. The fixture holds its bow
  // in the left hand, whose button is the right mouse button.
  const pressed = run.last(peer).drawFrame;
  await run.pointer(state, peer, point, 'right', true);
  let drawn, released;
  try {
    drawn = await shot(state, peer, 'combat-drawn', (row, draw) => Number.isFinite(actor(row)?.DrawUntil)
      && row.survivors.World.Elapsed >= actor(row).DrawUntil && actor(row).StrikeAt === null && actor(row).ArrowReady
      && item(row, 'own', 'IT-02')?.Quantity === 1 && draw.crosshair && bowStage(draw) === 'aim', pressed);
  } finally {
    released = run.last(peer).drawFrame;
    await run.pointer(state, peer, point, 'right', false);
  }
  const fired = await shot(state, peer, 'combat-fired', (row, draw) => row.aim && !actor(row)?.ArrowReady
    && actor(row).DrawAt === null && Number.isFinite(actor(row).StrikeAt)
    && !item(row, 'own', 'IT-02') && item(row, 'own', 'IT-07')?.Condition < bow.Condition
    && bowStage(draw) === 'recovery', released);
  await run.committed(peer, row => actor(row)?.StrikeAt === null, 'bow ready to test the empty attempt');
  await run.click(state, peer, point, 'right');
  const empty = await shot(state, peer, 'combat-empty', (row, draw) => row.runAction?.status === 'EmptyAmmo'
    && !actor(row)?.ArrowReady && item(row, 'own', 'IT-07')?.Condition === item(fired.draw.input, 'own', 'IT-07').Condition
    && actor(row).DrawAt === null && actor(row).StrikeAt === null && row.hud.Ammo === 0 && draw.crosshair && bowStage(draw) === 'aim'
    && draw.controls.some(entry => named('ActionNotice')(entry) && !entry.text));
  await run.fixture(state, peer, {action: 'fixture-attack', Target: 'fixture.bow'});
  await run.fixture(state, peer, {action: 'fixture-step', Elapsed: 500});
  const defense = await shot(state, peer, 'combat-broken-defense', row => row.survivors.World.Defenses
    .find(entry => entry.Id === 'fixture.living-wall')?.Living === false);
  return saved(state, 'combat', peer, start, {point}, [initial, drawn, fired, empty, defense]);
}

async function life(state) {
  const peer = at(state), start = state.input.records.length;
  const first = await run.enter(state, peer, 'life');
  const previous = first.input.survivors.control;
  await run.moveUntil(state, peer, key.right, row => actor(row)?.X > actor(first.input).X + 300,
    'separate the death and eligible near successor camera centers');
  await run.fixture(state, peer, {action: 'fixture-attack', Target: 'fixture.melee-a'});
  const dead = await shot(state, peer, 'life-death', (row, draw) => row.spectator?.Visible && !row.hud && !own(row)
    && row.survivors.World.Corpses.some(entry => entry.SurvivorId === previous
      && entry.Equipment.some(piece => piece.DefinitionId === 'IT-23')
      && draw.appearance.some(art => art.id === entry.Id && art.kind === 'Corpses' && art.visible && !art.crown)));
  const gate = await shot(state, peer, 'life-ready', row => row.spectator?.CanRespawn);
  const nearSpan = since(peer, gate.draw);
  await run.choose(state, peer, named('Respawn'));
  const transferred = await shot(state, peer, 'life-transfer', row => nearSpan().length > 0
    && row.survivors.control !== previous && row.survivors.epoch > 0 && row.bindingId === first.bindingId
    && !!row.spectator?.TransferNotice && !row.spectator.Smoothing);
  const near = handover(nearSpan, transferred.draw);
  const origin = dead.draw.cameraX;
  const destination = transferred.draw.cameraX;
  assert(Math.abs(origin - destination) > 2, 'near camera endpoints must differ');
  const travelled = near.filter(draw => draw.input.spectator.Smoothing
    && draw.cameraX > Math.min(origin, destination) + 0.02 && draw.cameraX < Math.max(origin, destination) - 0.02);
  assert(travelled.length >= 2 && travelled.every((draw, index) => index === 0
    || Math.abs(draw.cameraX - destination) <= Math.abs(travelled[index - 1].cameraX - destination)),
  'near handover travels through successive intermediate native draws toward the successor');
  const corpse = dead.draw.input.survivors.World.Corpses.find(entry => entry.SurvivorId === previous);
  await run.fixture(state, peer, {action: 'fixture-step', Elapsed: 180000});
  const cleanup = await shot(state, peer, 'life-cleanup', row => row.survivors.World.Corpses
    .some(entry => entry.Id === corpse.Id) && row.survivors.World.Loot.some(entry => entry.Id === 'fixture.supplies')
    && !row.survivors.World.Loot.some(entry => entry.Id === 'fixture.empty'));
  await run.menu(state, peer);
  const distant = await farHandover(state, peer);
  return saved(state, 'life', peer, start, {first, corpse, travelled, cut: distant.cut},
    [dead, gate, transferred, cleanup, distant.dead, distant.live]);
}

// Whether the figure of a zombie is drawn, and whether blood is in the picture: drops in the air or spots on the ground.
// The layer of the effects alone is no proof, because sparks and dust are in it too and it stays when it is empty.
const seen = (draw, id) => draw.appearance.some(entry => entry.id === id && entry.visible);
const bloody = draw => draw.appearance.some(entry => entry.kind === 'FightEffects' && entry.visible
  && entry.drops + entry.spots > 0);

// The fight of the fixture fight-group. Four shamblers stand at one place on the right, where the bat and the kick
// reach them, and a lone one stands on the left.
async function fight(state) {
  const peer = at(state), start = state.input.records.length;
  const [thrown, lone] = ['zombie-000001', 'zombie-000005'];
  await run.enter(state, peer, 'fight-group');
  await run.look(state, peer, key.right);
  // The cross is the aim of a bow, so a survivor with a bat shows none.
  const ready = await shot(state, peer, 'fight-ready', (row, draw) => !!row.hud && seen(draw, thrown) && seen(draw, lone));
  let raised;
  await run.press(state, peer, key.control, true);
  try {
    await run.click(state, peer, {x: 760, y: 454});
    raised = await shot(state, peer, 'fight-heavy', row => actor(row)?.WindUp?.Hand === 'right'
      && actor(row).StrikeHeavy && !zombie(row, thrown).Hit, ready.draw.drawFrame);
  } finally { await run.press(state, peer, key.control, false); }
  const down = await shot(state, peer, 'fight-down', (row, draw) => {
    const {Hit, Fall} = zombie(row, thrown);
    return Fall && Hit?.Heavy && Hit.Effect === 'down' && row.survivors.World.Elapsed - Fall.At >= 300
      && seen(draw, thrown) && bloody(draw);
  }, raised.draw.drawFrame);
  const beforeKick = run.last(peer).drawFrame;
  await run.tap(state, peer, key.shove);
  const kicked = await shot(state, peer, 'fight-shove', row => Number.isFinite(actor(row)?.ShoveAt)
    && zombie(row, 'zombie-000002').Hit?.Kind === 'kick', beforeKick);
  const winds = await loneBlow(state, peer, lone);
  return saved(state, 'fight', peer, start, {hit: zombie(down.draw.input, thrown)}, [ready, raised, down, kicked, winds]);
}

// Walks to the lone shambler and shows its arm in the air. The row of a blow stays until the next blow begins, so the
// picture waits for a later blow than the first one and is taken before that blow lands.
async function loneBlow(state, peer, id) {
  const near = await run.moveUntil(state, peer, key.left, row => zombie(row, id).WindUp, 'reach of the lone shambler');
  const first = zombie(near.input, id).WindUp.At;
  return shot(state, peer, 'fight-wind-up', (row, draw) => {
    const {WindUp} = zombie(row, id);
    return WindUp && WindUp.At > first && row.survivors.World.Elapsed < WindUp.LandsAt && seen(draw, id);
  }, near.drawFrame);
}

// Every committed draw after a known draw, collected across reads without gaps (FRAME_SPAN_GAP otherwise). The
// shared reader keeps only its latest 256 draws, so the span is read once before the Respawn click and then polled
// by the picture that ends the handover.
function since(peer, previousDraw) {
  const span = native.contiguous(() => draws(peer), 'drawFrame', previousDraw.drawFrame + 1);
  span();
  return span;
}

// The transfer draws of a gap-free span, up to the picture that ends the handover.
function handover(span, lastDraw) {
  return span().filter(draw => draw.drawFrame <= lastDraw.drawFrame
    && draw.input.survivors?.epoch === lastDraw.input.survivors.epoch
    && draw.snapshot?.SessionId === lastDraw.snapshot.SessionId && draw.input.spectator?.TransferNotice);
}

async function farHandover(state, peer) {
  const first = await run.enter(state, peer, 'far');
  await run.fixture(state, peer, {action: 'fixture-attack', Target: 'fixture.melee-a'});
  const dead = await shot(state, peer, 'life-distant-death', row => row.spectator?.CanRespawn);
  const farSpan = since(peer, dead.draw);
  await run.choose(state, peer, named('Respawn'));
  const live = await shot(state, peer, 'life-distant-cut', row => farSpan().length > 0 && row.survivors.epoch > 0
    && first.input.survivors.control !== row.survivors.control && !!row.spectator?.TransferNotice);
  const cut = handover(farSpan, live.draw);
  assert(cut.length > 0 && Math.abs(cut[0].cameraX - dead.draw.cameraX) > 300
    && cut.every(draw => !draw.input.spectator.Smoothing && Math.abs(draw.cameraX - live.draw.cameraX) < 0.02),
  'distant handover cuts on the first committed draw without an intermediate position');
  return {dead, live, cut};
}

module.exports = {open: context => run.open(context, ['solo']), reset: run.reset, close: run.close, endFiles: run.endFiles,
  helpers: {screenKept, hudBack, bloody}, cases: {
  'survivors.solo.world': world,
  'survivors.solo.movement': movement,
  'survivors.solo.inventory': inventory,
  'survivors.solo.stash': stash,
  'survivors.solo.combat': combat,
  'survivors.solo.life': life,
  'survivors.solo.fight': fight,
}};

