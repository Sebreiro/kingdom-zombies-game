'use strict';

// Phase 7 solo rendered scenarios (07-28): one owned 1280x720 window driven by physical production input (keys,
// clicks and text through the owned SendInput driver) on the production camp screens (D-24). Only fixture-step (through
// 07-27's advance), the camp-name fixture-attack and fixture-structure-attack are injected. Every picture comes from a
// settled draw whose HUD action row is visible and uncovered (D-21, UIC-10, UIC-12). The rows run only after the
// whole-phase review (07-31); no window opens while they are written (D-19).

const assert = require('node:assert/strict');
const run = require('./phase06-rendered.cjs');
const {helpers: native} = require('./phase06-headless.cjs');
const {helpers: camp7} = require('./phase07-headless.cjs');
const {draws} = require('../../tools/lan-checks/rendered.cjs');
const {named, within, title, key, actor, own, external} = run;

// ---------------------------------------------------------------------------------------------------------------
// Screen geometry at 1280x720 (07-UI-SPEC "Screen bands", 07-13, 07-24, 07-25), as rect edges in screen pixels.

const rect = (left, top, width, height) => Object.freeze({left, top, right: left + width, bottom: top + height});
const Surface = rect(24, 112, 1232, 528);
const StashClamp = rect(24, 160, 1232, 480);
const ActionRow = rect(24, 648, 1232, 48);
const SitePanelRect = rect(808, 112, 448, 528);
const CueBox = rect(24, 136, 1232, 504);
const HintBudgetPx = 97;
// The UA-2 header row: tabs and Close camp from top 116 to at most 156, Close camp ending at 1 248, the last tab 8 px
// before it.
const Header = Object.freeze({top: 116, bottom: 156, closeRight: 1248, gap: 8});
const tabIds = ['Stash', 'People', 'Food', 'Main'];
const stashPanels = 'InventoryWorkspace/InventoryPanels/';
const campPanels = 'CampWindow/CampPanels/';
const campContent = campPanels + 'CampContent/';
const sitePanels = 'SitePanel/SitePanels/';
const panelLayers = /^(?:CampWindow|SitePanel|InventoryWorkspace|CampCues)\//;
const slack = 0.5;

// The rect edges of an observed control; FoundationDrawObserver reports its center and size.
const edges = entry => ({left: entry.x - entry.width / 2, right: entry.x + entry.width / 2,
  top: entry.y - entry.height / 2, bottom: entry.y + entry.height / 2});
const near = (a, b) => Math.abs(a - b) <= slack;
const crosses = (a, b) => Math.min(a.right, b.right) - Math.max(a.left, b.left) > slack
  && Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top) > slack;
const visible = draw => (draw?.controls ?? []).filter(entry => entry.visible);
const shownCount = (draw, pattern) => visible(draw).filter(entry => pattern.test(entry.path)).length;
const found = (draw, path) => visible(draw).find(entry => entry.path === path);

// An observed control lies inside a region within half a pixel.
function inside(entry, region) {
  const box = edges(entry);
  return box.left >= region.left - slack && box.top >= region.top - slack && box.right <= region.right + slack
    && box.bottom <= region.bottom + slack;
}

// D-21 (UA-1 rejected), UIC-10, UIC-12: a living survivor's HUD action row stays visible, unclipped and inside its band,
// and no camp window, site panel, workspace or cue control crosses it. A draw without a HUD is not judged.
function actionRowUncovered(draw) {
  if (!draw?.input?.hud) return true;
  const shown = visible(draw);
  const row = shown.filter(entry => entry.path.startsWith('RunHud/Actions/'));
  if (!row.length || row.some(entry => entry.clipped !== false || !inside(entry, ActionRow))) return false;
  return !shown.some(entry => panelLayers.test(entry.path) && crosses(edges(entry), ActionRow));
}

// UA-2: the four tabs and Close camp of either header family (the camp Stash tab inside the workspace, the other tabs
// in the camp window), at their measured positions. Null when any rule fails.
function campHeader(draw) {
  const shown = visible(draw);
  for (const family of [stashPanels, campPanels]) {
    const close = shown.find(entry => entry.path === family + 'CloseCamp');
    if (!close) continue;
    const tabs = tabIds.map(tab => shown.find(entry => entry.path === family + 'CampTab_' + tab));
    if (tabs.some(entry => !entry)) return null;
    const boxes = tabs.map(edges), shut = edges(close);
    if (!near(shut.right, Header.closeRight) || !near(boxes.at(-1).right, shut.left - Header.gap)) return null;
    if ([...boxes, shut].some(box => !near(box.top, Header.top) || box.bottom > Header.bottom + slack)) return null;
    if (boxes.some((box, index) => index > 0 && box.left < boxes[index - 1].right - slack)) return null;
    return {family, tabs: Object.fromEntries(tabIds.map((tab, index) => [tab, boxes[index]])), close: shut};
  }
  return null;
}

// Two headers are the same when every tab and Close camp rect agrees within half a pixel.
function sameHeader(a, b) {
  const same = (one, other) => ['left', 'top', 'right', 'bottom'].every(side => near(one[side], other[side]));
  return !!a && !!b && same(a.close, b.close) && tabIds.every(tab => same(a.tabs[tab], b.tabs[tab]));
}

// UA-5, UA-6: the world help shows `text` as a sentence starting one of its lines (host and solo append the delivered
// rest sentence to it on the same line; a guest gets it alone), unclipped and at most the 97 px four-line budget.
function hintFits(draw, text) {
  const hint = found(draw, 'Hint');
  return !!hint && hint.clipped === false && hint.height <= HintBudgetPx + slack
    && String(hint.text).split('\n').some(line => line === text || line.startsWith(text + ' '));
}

// A point inside `region`, on a 16 px grid, that no visible observed control covers.
function emptyPoint(draw, region) {
  const boxes = visible(draw).map(edges);
  for (let y = region.top + 8; y < region.bottom; y += 16) {
    for (let x = region.left + 8; x < region.right; x += 16) {
      if (!boxes.some(box => x >= box.left - slack && x <= box.right + slack && y >= box.top - slack
        && y <= box.bottom + slack)) return {x, y};
    }
  }
  throw new Error('CAMP_PRECONDITION empty point');
}

// The campCues plays a later frame added after an earlier one: the newest 64 plays slide, so the earlier list is
// aligned as a prefix of the later one at the smallest shift.
function playsSince(before = [], after = []) {
  for (let shift = 0; shift <= before.length; shift++) {
    const kept = before.slice(shift);
    if (kept.every((entry, index) => after[index] === entry)) return after.slice(kept.length);
  }
  return after;
}

// Only this wrapper takes pictures: a settled view (phase06-rendered settledView: no pending copy, every observed text
// unclipped, no overlapping or escaping control) whose HUD action row is uncovered, and the case's own state.
const shot = (state, peer, label, predicate, minimumFrame) => run.picture(state, peer, label,
  (row, draw) => run.settledView(draw) && (!draw.input.hud || actionRowUncovered(draw)) && predicate(row, draw),
  minimumFrame);

// ---------------------------------------------------------------------------------------------------------------
// Physical camp input, built from the shared rendered helpers.

const at = state => state.peers[0];
const started = state => { state.steps = []; return state.input.records.length; };
const mainX = row => {
  const main = camp7.site(row, 'main');
  if (!main) throw new Error('CAMP_PRECONDITION main building site');
  return main.X;
};

// How many Escape layers a draw shows (E168 order): item menu, nearby target list, bag windows, editing field, site
// list, site panel, camp window, and the own inventory opened with I.
function openLayers(draw) {
  const row = draw?.input ?? {};
  const editing = visible(draw).some(entry => entry.path.endsWith('/QuantityField') && entry.focused);
  return [shownCount(draw, /\/ItemMenu\//) > 0, shownCount(draw, /\/NearbyChoice_[^/]+$/) > 0, editing,
    shownCount(draw, /\/SiteChoices\//) > 0, shownCount(draw, /^SitePanel\//) > 0, row.campWindow?.Open === true,
    row.inventoryOpen === true && row.campWindow?.Open !== true].filter(Boolean).length
    + shownCount(draw, /\/CloseBag_[^/]+$/);
}

// Closes every open panel layer with Escape, one acknowledged layer per press, without reaching the run menu.
async function closePanels(state, peer) {
  for (let count = 0; count < 12; count++) {
    const before = run.last(peer);
    if (openLayers(before) === 0) return before;
    await run.tap(state, peer, key.escape);
    await run.after(peer, draw => openLayers(draw) < openLayers(before), 'Escape closes one panel layer',
      before.drawFrame);
  }
  throw new Error('CAMP_PRECONDITION panel layers stay open');
}

// Walks the controlled survivor towards `x` (subunits, read from the Actors row) with every panel closed first, until
// it is within `tolerance`, has passed `x`, or `until` holds.
async function walkTo(state, peer, x, tolerance = 500, until = () => false) {
  await closePanels(state, peer);
  const here = await run.committed(peer, row => !!actor(row), 'position before the walk');
  const arrived = row => until(row) || Math.abs(actor(row).X - x) <= tolerance;
  if (arrived(here.input)) return here;
  const east = x > actor(here.input).X;
  return run.moveUntil(state, peer, east ? key.right : key.left,
    row => !!actor(row) && (arrived(row) || (east ? actor(row).X >= x : actor(row).X <= x)), 'walk to ' + x);
}

async function toMain(state, peer) {
  const here = await run.committed(peer, row => !!row.phase06.World.Sites, 'camp sites before the main building');
  if (here.input.campWindow?.AtMainBuilding === true) return here;
  await walkTo(state, peer, mainX(here.input), 0, row => row.campWindow?.AtMainBuilding === true);
  return run.committed(peer, row => row.campWindow?.AtMainBuilding === true, 'main building in reach');
}

// D-01, UA-3: E at the main building opens the camp window on Stash with the stash selected.
async function openCamp(state, peer) {
  const reach = await toMain(state, peer);
  await run.tap(state, peer, key.interact);
  return run.committed(peer, row => row.campWindow?.Open === true && row.campWindow.Tab === 'Stash'
    && external(row)?.Header.Kind === 'Stash' && row.nearby?.kind === 'Stash',
  'E at the main building opens the camp window on Stash', reach.drawFrame);
}

// Records the AU-26 plays one header click added; each tab or close click plays at most one (07-25).
function uiPlays(state, before, after, control) {
  const plays = playsSince(before.input?.campCues ?? [], after.input?.campCues ?? [])
    .filter(entry => /:ui\.action\./.test(entry));
  assert(plays.length <= 1, control + ' plays at most one AU-26 entry: ' + plays.join(','));
  (state.uiPlays ??= []).push({control, plays});
  return plays;
}

const tabPath = (row, tab) => (row.campWindow?.Tab === 'Stash' ? stashPanels : campPanels) + 'CampTab_' + tab;

async function selectTab(state, peer, tab) {
  const before = run.last(peer);
  const clicked = await run.choose(state, peer, entry => entry.path === tabPath(before.input, tab));
  const done = await run.committed(peer, row => row.campWindow?.Open === true && row.campWindow.Tab === tab
    && row.campWindow.Pending === false, 'camp tab ' + tab, clicked);
  uiPlays(state, before, done, 'CampTab_' + tab);
  return done;
}

async function closeCamp(state, peer) {
  const before = run.last(peer);
  const family = before.input.campWindow?.Tab === 'Stash' ? stashPanels : campPanels;
  const clicked = await run.choose(state, peer, entry => entry.path === family + 'CloseCamp');
  const done = await run.committed(peer, row => row.campWindow?.Open !== true && !row.inventoryOpen,
    'Close camp closes the window', clicked);
  uiPlays(state, before, done, 'CloseCamp');
  return done;
}

// The shown stash page that holds a row matching `wanted`, browsing on with the delivered pager (camp-works mints its
// extra money on later pages, 07-27).
async function stashPage(state, peer, wanted, label) {
  for (let count = 0; count < 8; count++) {
    const shown = await run.committed(peer, row => external(row)?.Header.Kind === 'Stash', 'stash view ' + label);
    const view = external(shown.input);
    if (view.Rows.some(wanted)) return shown;
    if (view.Header.Page >= view.Header.PageCount) break;
    await run.choose(state, peer, named('NextStashPage'));
    await run.committed(peer, row => external(row)?.Header.Page === view.Header.Page + 1, 'next stash page',
      shown.drawFrame);
  }
  throw new Error('CAMP_PRECONDITION stash ' + label);
}

// Ctrl+click on a stash item (the phase06-solo stash pattern); resolves on `done` or a denied quick receipt.
async function quickWithdraw(state, peer, stack, done, label) {
  const before = run.last(peer);
  const sequence = before.input.runAction?.sequence ?? 0;
  const mark = run.pressMark(peer);
  await run.press(state, peer, key.control, true);
  try { await run.choose(state, peer, within('/NearbyStorage/', 'Item_' + stack.Id)); }
  finally { await run.press(state, peer, key.control, false); }
  return run.explainPress(peer, mark, run.committed(peer, row => done(row) || (row.runAction?.sequence > sequence
    && row.runAction.status !== 'Applied'), label, before.drawFrame));
}

// Equips a stash IT-23 in the empty backpack slot when the survivor carries none. The delivered item menu of a stash
// bag offers only Open and Close, so the bag is dragged onto the equipment slot.
async function equipBag(state, peer) {
  const now = await run.committed(peer, row => !!own(row), 'own inventory before the bag');
  const worn = own(now.input).Rows.find(entry => entry.DefinitionId === 'IT-23');
  if (worn) return worn;
  const page = await stashPage(state, peer, entry => entry.DefinitionId === 'IT-23', 'backpack');
  const bag = external(page.input).Rows.find(entry => entry.DefinitionId === 'IT-23');
  const from = await run.control(peer, within('/NearbyStorage/', 'Item_' + bag.Id));
  const slot = await run.control(peer, named('equipment_backpack'));
  await run.drag(state, peer, from, slot);
  await run.committed(peer, row => own(row)?.Rows.some(entry => entry.Id === bag.Id), 'stash backpack equipped',
    page.drawFrame);
  return bag;
}

// Withdraws `count` money stacks from the camp Stash tab, lowest Id first; each must raise Hud.Money by the stack's
// quantity. A withdrawal refused for want of a free carried cell equips a stash IT-23 and is repeated once.
async function withdrawMoney(state, peer, count) {
  const taken = [];
  for (let index = 0; index < count; index++) {
    for (let attempt = 0; ; attempt++) {
      const page = await stashPage(state, peer, entry => entry.DefinitionId === 'IT-01', 'money');
      const stack = external(page.input).Rows.filter(entry => entry.DefinitionId === 'IT-01')
        .sort((a, b) => a.Id - b.Id)[0];
      const carried = camp7.money(page.input);
      const done = row => camp7.money(row) === carried + stack.Quantity
        && external(row)?.Rows.every(entry => entry.Id !== stack.Id);
      const result = await quickWithdraw(state, peer, stack, done, 'carried money rose by the withdrawn stack');
      if (done(result.input)) {
        taken.push({id: stack.Id, quantity: stack.Quantity, carried: [carried, camp7.money(result.input)]});
        break;
      }
      if (attempt > 0) throw new Error('CAMP_PRECONDITION money withdrawal ' + result.input.runAction.status);
      await equipBag(state, peer);
    }
  }
  return taken;
}

// Time advances only through 07-27's advance: at most 1 000 ms per step within 5 s of each edge (Pitfall 4).
const stepTo = (state, peer, target, edges = [], options = {}) => camp7.advance(state, peer, target, edges, options);

// The committed draws of a peer after a known draw, read without gaps.
const drawsAfter = (peer, draw) => native.contiguous(() => draws(peer), 'drawFrame', draw.drawFrame + 1);
const settle = (peer, draw, count, label) => run.after(peer, later => later.drawFrame >= draw.drawFrame + count
  && !!later.input?.phase06?.World, label);
const slotQuantity = row => {
  const quick = own(row)?.Header.Quick.find(entry => entry.Slot === 1);
  const views = Object.entries(row.phase06.Views).filter(([scope]) => scope === 'own' || scope.startsWith('own.'));
  return views.flatMap(([, view]) => view.Rows).find(entry => entry.Id === quick?.ItemId)?.Quantity ?? null;
};
const openInventory = draw => found(draw, 'RunHud/Actions/OpenInventory');
const bagRect = (draw, id) => {
  const grip = found(draw, stashPanels + 'Bag_' + id + '/MoveBag')
    ?? visible(draw).find(entry => within('/Bag_' + id + '/', 'MoveBag')(entry));
  return grip ? edges(grip) : null;
};

// ---------------------------------------------------------------------------------------------------------------
// Case 1: the camp window frame, Stash tab, capture, Escape order, bags and the night warning (D-01 to D-04, D-21,
// UA-2, UA-3, UA-5, UA-6, E168, AC-41).

async function windowCase(state) {
  const peer = at(state), start = started(state);
  const first = await run.enter(state, peer, 'camp');
  const reach = await toMain(state, peer);
  const hintDraw = await run.after(peer, draw => draw.input.campWindow?.AtMainBuilding === true
    && hintFits(draw, run.copy('camp.hint.main')) && !/Shared stash/.test(found(draw, 'Hint').text),
  'main-building hint replaces the stash sentence within 97 px', reach.drawFrame - 1);
  const hint = {text: found(hintDraw, 'Hint').text, height: found(hintDraw, 'Hint').height};

  await run.tap(state, peer, key.interact);
  const opened = await run.committed(peer, (row, draw) => row.campWindow?.Open === true && row.campWindow.Tab === 'Stash'
    && external(row)?.Header.Kind === 'Stash' && row.nearby?.kind === 'Stash' && !found(draw, 'Hint')
    && found(draw, stashPanels + 'CampTab_Stash')?.focused === true,
  'E opens on Stash with the stash selected and focus on the active tab', hintDraw.drawFrame);
  const stashShot = await shot(state, peer, 'window-stash', (row, draw) => row.campWindow?.Tab === 'Stash'
    && !!campHeader(draw) && stashLayout(draw) !== null && clamped(draw), opened.drawFrame - 1);
  const stashHeader = campHeader(stashShot.draw);
  const stashLayoutRecord = stashLayout(stashShot.draw);

  // Equip a bag before the berries, so the bag window has contents to right-click.
  const bag = await equipBag(state, peer);
  const berryPage = await stashPage(state, peer, entry => entry.DefinitionId === 'IT-08', 'berries');
  const berries = external(berryPage.input).Rows.find(entry => entry.DefinitionId === 'IT-08');
  const taken = await quickWithdraw(state, peer, berries, row => (own(row)?.Rows ?? []).concat(...Object.entries(
    row.phase06.Views).filter(([scope]) => scope.startsWith('own.')).map(([, view]) => view.Rows))
    .some(entry => entry.Id === berries.Id), 'stash berries withdrawn into carried storage');
  assert.equal(taken.input.runAction?.status, 'Applied', 'the berry withdrawal applies');
  await run.choose(state, peer, within('/CarriedStorage/', 'Item_' + berries.Id), 'right');
  await run.choose(state, peer, title('Assign to quick slot'));
  await run.choose(state, peer, title('Slot 1'));
  const assigned = await run.committed(peer, row => own(row)?.Header.Quick.some(entry => entry.Slot === 1
    && entry.ItemId === berries.Id), 'berries assigned to quick slot 1');

  const bagOpen = await run.bagWindow(state, peer, named('equipment_backpack'), bag.Id, 'own');
  const inBag = Object.entries(bagOpen.input.phase06.Views).find(([scope, view]) => scope.startsWith('own.')
    && view.Header.ContainerId === bag.Id)?.[1].Rows[0];
  if (!inBag) throw new Error('CAMP_PRECONDITION item in the equipped bag');
  await run.choose(state, peer, within('/Bag_' + bag.Id + '/', 'Item_' + inBag.Id), 'right');
  const bagShot = await shot(state, peer, 'window-bag', (row, draw) => row.campWindow?.Open === true
    && shownCount(draw, /\/ItemMenu\//) > 0 && clamped(draw), assigned.drawFrame);
  const firstBagRect = bagRect(bagShot.draw, bag.Id);

  const capture = await captured(state, peer);
  const escape = await escapeCamp(state, peer);

  await openCamp(state, peer);
  const headers = {Stash: stashHeader};
  const people = await peopleOpening(state, peer);
  const peopleShot = await shot(state, peer, 'window-people', (row, draw) => row.campWindow?.Tab === 'People'
    && sameHeader(campHeader(draw), stashHeader) && clamped(draw) && !shownCount(draw, /\/(?:Bag_|ItemMenu\/|NearbyStorage\/)/),
  people.drawFrame - 1);
  headers.People = campHeader(peopleShot.draw);
  const pictures = {};
  for (const [tab, label] of [['Food', 'window-food'], ['Main', 'window-main']]) {
    const shown = await selectTab(state, peer, tab);
    pictures[tab] = await shot(state, peer, label, (row, draw) => row.campWindow?.Tab === tab
      && sameHeader(campHeader(draw), stashHeader) && clamped(draw), shown.drawFrame - 1);
    headers[tab] = campHeader(pictures[tab].draw);
  }
  const back = await selectTab(state, peer, 'Stash');
  const backStash = await run.committed(peer, (row, draw) => external(row)?.Header.Kind === 'Stash'
    && !shownCount(draw, /\/Bag_\d+\//) && sameHeader(campHeader(draw), stashHeader),
  'Stash again without a bag window until it is reopened', back.drawFrame - 1);
  const reopened = await run.bagWindow(state, peer, named('equipment_backpack'), bag.Id, 'own');
  const bags = {first: firstBagRect, reopened: bagRect(reopened, bag.Id), backStash: backStash.drawFrame};
  assert(bags.first && bags.reopened && ['left', 'top', 'right', 'bottom'].every(side => near(bags.first[side],
    bags.reopened[side])), 'the reopened bag window keeps its rect');

  const nightWarning = await warnedOpen(state, peer);
  const opening = run.last(peer);
  await run.tap(state, peer, key.inventory);
  const released = await run.after(peer, draw => draw.input.campWindow?.Open !== true
    && openInventory(draw)?.disabled === false && openInventory(draw)?.tooltip === 'Open inventory (I)',
  'I closes the camp window and Open inventory returns', opening.drawFrame);
  await run.tap(state, peer, key.food1);
  const eaten = await run.committed(peer, row => row.runAction?.status === 'Consumed'
    && row.runAction.sequence > (released.input.runAction?.sequence ?? 0), 'quick food after the window closed',
  released.drawFrame);

  return run.finish(state, 'phase07.solo.window', [peer], start, {first: first.drawFrame, hint,
    header: headers, stashLayout: stashLayoutRecord, capture, escape, bags, nightWarning,
    cues: {ui: state.uiPlays ?? [], entries: camp7.cueEntries([eaten.input])}, assigned: assigned.drawFrame,
    eaten: eaten.input.runAction, steps: state.steps},
  [stashShot, bagShot, peopleShot, pictures.Food, pictures.Main, nightWarning.picture]);
}

// The four Stash-tab layout changes (07-13): no Nearby inventories heading, Choose a nearby inventory at (824, 158),
// and the Carried storage caption at (360, 116), unclipped and ending at least 16 px before the first tab.
function stashLayout(draw) {
  const header = campHeader(draw);
  const choose = visible(draw).find(entry => entry.text === 'Choose a nearby inventory');
  const caption = visible(draw).find(entry => entry.text === 'Carried storage');
  if (!header || visible(draw).some(entry => entry.text === 'Nearby inventories') || !choose || !caption) return null;
  const [chooseBox, captionBox] = [edges(choose), edges(caption)];
  if (!near(chooseBox.left, 824) || !near(chooseBox.top, 158) || !near(captionBox.left, 360)
    || !near(captionBox.top, 116) || caption.clipped !== false
    || captionBox.right > header.tabs.Stash.left - 16 + slack) return null;
  return {choose: chooseBox, caption: captionBox};
}

// UIC-10, D-04: every camp window and workspace control inside the Surface; bag windows and item menus inside the camp
// Stash clamp.
function clamped(draw) {
  const shown = visible(draw);
  return shown.filter(entry => /^(?:CampWindow|InventoryWorkspace)\//.test(entry.path)).every(entry => inside(entry,
    Surface)) && shown.filter(entry => /\/(?:Bag_\d+|ItemMenu)\//.test(entry.path)).every(entry => inside(entry,
    StashClamp));
}

// D-03, E168: with the item menu open over the bag window, D held for 500 ms leaves the actor in place over at least
// 30 committed draws, a click on an empty Surface point strikes nothing, tap 1 eats nothing and E keeps the tab.
async function captured(state, peer) {
  const base = run.last(peer);
  const span = drawsAfter(peer, base);
  const pressedAt = Date.now();
  let held;
  await run.press(state, peer, key.right, true);
  try {
    held = await run.after(peer, () => Date.now() - pressedAt >= 500
      && span().filter(draw => draw.input?.phase06?.World).length >= 30, 'D held over 30 committed draws');
  } finally { await run.press(state, peer, key.right, false); }
  const heldDraws = span().filter(draw => draw.input?.phase06?.World && draw.drawFrame <= held.drawFrame);
  const x = actor(base.input).X;
  assert(heldDraws.length >= 30 && heldDraws.every(draw => actor(draw.input).X === x),
    'the open camp window captures movement');

  const quiet = await settle(peer, held, 10, 'drawn after the held key');
  const point = emptyPoint(quiet, Surface);
  await run.click(state, peer, point);
  const clicked = await settle(peer, quiet, 20, 'drawn after the empty Surface click');
  assert.equal(actor(clicked.input).StrikeAt, actor(quiet.input).StrikeAt, 'the click adds no strike');
  assert.equal(clicked.input.runAction?.sequence, quiet.input.runAction?.sequence, 'the click adds no runAction');

  const slot = slotQuantity(clicked.input);
  await run.tap(state, peer, key.food1);
  const tapped = await settle(peer, clicked, 20, 'drawn after tap 1');
  assert.equal(tapped.input.runAction?.sequence, clicked.input.runAction?.sequence, 'tap 1 adds no runAction');
  assert.equal(slotQuantity(tapped.input), slot, 'tap 1 leaves the quick slot quantity');

  await run.tap(state, peer, key.interact);
  const kept = await settle(peer, tapped, 20, 'drawn after E');
  assert(kept.input.campWindow?.Open === true && kept.input.campWindow.Tab === 'Stash', 'E keeps the tab');
  return {x, heldDraws: heldDraws.length, point, strikeAt: actor(clicked.input).StrikeAt,
    runAction: clicked.input.runAction?.sequence ?? null, slot};
}

// E168: three Escapes close the item menu, then the bag window, then the camp window; the run menu never shows.
async function escapeCamp(state, peer) {
  const menu = draw => visible(draw).some(entry => entry.path === 'Menu/Start');
  const steps = [];
  for (const [step, done] of [
    ['close item menu', draw => draw.input.campWindow?.Open === true && !shownCount(draw, /\/ItemMenu\//)
      && shownCount(draw, /\/CloseBag_[^/]+$/) > 0],
    ['close bag window', draw => draw.input.campWindow?.Open === true && !shownCount(draw, /\/CloseBag_[^/]+$/)],
    ['close camp window', draw => draw.input.campWindow?.Open !== true && !draw.input.inventoryOpen]]) {
    const before = run.last(peer);
    await run.tap(state, peer, key.escape);
    const after = await run.after(peer, draw => !menu(draw) && done(draw), 'Escape ' + step, before.drawFrame);
    steps.push({step, drawFrame: after.drawFrame});
  }
  const rest = await settle(peer, run.last(peer), 30, 'drawn after the third Escape');
  assert(!menu(rest) && !!rest.input.phase06?.World, 'the run menu never shows');
  return steps;
}

// UIC-04: People shows only the opening line until the current scope arrives, and its content never beside it.
async function peopleOpening(state, peer) {
  const base = run.last(peer);
  const span = drawsAfter(peer, base);
  const shown = await selectTab(state, peer, 'People');
  const pending = run.copy('camp.pending.opening');
  const people = span().filter(draw => draw.drawFrame <= shown.drawFrame && draw.input?.campWindow?.Tab === 'People');
  const content = draw => !!found(draw, campContent + 'RecruitButton');
  assert(!people.some(draw => content(draw) && (draw.input.campWindow.Pending
    || visible(draw).some(entry => entry.text === pending))), 'People content is drawn only after the opening line');
  return shown;
}

// AC-41: on People with the window open, the clock steps to PhaseEndsAt - 25 000; the night warning shows and the
// clock stays visible, unclipped and uncovered; Open inventory is disabled with the close-camp-first reason.
async function warnedOpen(state, peer) {
  const people = await selectTab(state, peer, 'People');
  const ends = people.input.phase06.World.Clock.PhaseEndsAt;
  if (!Number.isSafeInteger(ends)) throw new Error('CAMP_PRECONDITION daylight phase end');
  await stepTo(state, peer, ends - 25_000, [ends - 30_000, ends], {reason: 'night warning'});
  const blocked = run.copy('camp.hud.close-camp-first');
  const clockClear = draw => {
    const clock = found(draw, 'RunHud/ClockBackplate/Clock');
    return !!clock && clock.clipped === false
      && !visible(draw).some(entry => panelLayers.test(entry.path) && crosses(edges(entry), edges(clock)));
  };
  const picture = await shot(state, peer, 'window-night-warning', (row, draw) => row.campWindow?.Open === true
    && row.campClock?.Warning === true && clockClear(draw) && openInventory(draw)?.disabled === true
    && openInventory(draw)?.tooltip === blocked, people.drawFrame);
  return {picture, clock: picture.draw.input.campClock, phaseEndsAt: ends};
}

// ---------------------------------------------------------------------------------------------------------------
// Budget: session allowance plus, per selected case, its allowance and the reset allowance.

const sessionAllowanceMs = 120_000;
const resetAllowanceMs = 20_000;
// Each allowance is the plan's starting value. The 07-27 rule (measured headless analog x 1.4 + 60 000 ms for physical
// input, floor 120 000 ms) gives less for every case: clock 2 987 ms -> 64 182 ms (07-27 runs 3793371a, 92515557).
const caseAllowanceMs = {
  'phase07.solo.window': 240_000,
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

module.exports = {open: context => run.open(context, ['solo']), reset: run.reset, close: run.close, budgetMs,
  cases: native.tracked({
    'phase07.solo.window': windowCase,
  }),
  Surface, StashClamp, ActionRow, SitePanelRect, CueBox, HintBudgetPx,
  helpers: {shot, actionRowUncovered, campHeader, sameHeader, hintFits, inside, emptyPoint, openCamp, selectTab,
    closeCamp, withdrawMoney, walkTo, stepTo, playsSince, openLayers, closePanels, equipBag, stashPage, edges,
    caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs, Surface, StashClamp, ActionRow, SitePanelRect, CueBox,
    HintBudgetPx, sitePanels, campContent, campPanels, stashPanels}};
