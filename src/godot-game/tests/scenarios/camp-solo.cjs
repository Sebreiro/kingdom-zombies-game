'use strict';

// Phase 7 solo rendered scenarios (07-28): one owned 1280x720 window driven by physical production input (keys,
// clicks and text through the owned SendInput driver) on the production camp screens (D-24). Only fixture-step (through
// 07-27's advance), the camp-name fixture-attack and fixture-structure-attack are injected. Every picture comes from a
// settled draw whose HUD action row is visible and uncovered (D-21, UIC-10, UIC-12). The rows run only after the
// whole-phase review (07-31); no window opens while they are written (D-19).

const assert = require('node:assert/strict');
const fs = require('node:fs');
const nodePath = require('node:path');
const run = require('./survivors-rendered.cjs');
const {helpers: native} = require('./survivors-headless.cjs');
const {helpers: camp7} = require('./camp-headless.cjs');
const {draws} = require('../../tools/lan-checks/rendered.cjs');
const {named, within, title, key, actor, own, external} = run;

// ---------------------------------------------------------------------------------------------------------------
// Screen geometry at 1280x720 (07-UI-SPEC "Screen bands", 07-13, 07-24, 07-25; spec 17.6 for the inventory and the camp
// window), as rect edges in screen pixels. Surface is the panel area; bag windows and item menus stay in it too.

const rect = (left, top, width, height) => Object.freeze({left, top, right: left + width, bottom: top + height});
const Surface = rect(24, 68, 1232, 576);
const StashClamp = rect(24, 68, 1232, 576);
const ActionRow = rect(24, 648, 1232, 48);
const SitePanelRect = rect(808, 112, 448, 528);
const CueBox = rect(24, 136, 1232, 504);
const HintBudgetPx = 97;
// The header in the top row: the tabs from x 24 with 8 px between them, Close camp ending at 1 256 and at least 8 px
// after the last tab, all from top 16 to at most 50.
const Header = Object.freeze({top: 16, bottom: 50, left: 24, closeRight: 1256, gap: 8});
// The camp tab content, where the People roster scrolls.
const CampContentRect = rect(24, 112, 1232, 480);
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
// The visible controls of the screen. A hover tooltip is a popup window with coordinates of its own (run.inTooltip).
const visible = draw => (draw?.controls ?? []).filter(entry => entry.visible && !run.inTooltip(entry));
const shownCount = (draw, pattern) => visible(draw).filter(entry => pattern.test(entry.path)).length;
const found = (draw, path) => visible(draw).find(entry => entry.path === path);

// An observed control lies inside a region within half a pixel.
function inside(entry, region) {
  const box = edges(entry);
  return box.left >= region.left - slack && box.top >= region.top - slack && box.right <= region.right + slack
    && box.bottom <= region.bottom + slack;
}

// The extent a control can draw (D-32): FoundationDrawObserver's `drawn` box (a Label's text lines, cut by every
// clipping ancestor such as the roster ScrollContainer), null when nothing of it draws; the full rect for a draw that
// predates the field.
const drawnBox = entry => Object.hasOwn(entry, 'drawn') ? entry.drawn : edges(entry);

// D-21 (UA-1 rejected), UIC-10, UIC-12: a living survivor's HUD action row stays visible, unclipped and inside its band,
// and no site panel or cue control draws over it (D-32: its drawn extent, not its rect). Spec 17.6: the inventory and the
// camp window are full screens that hide the row; under them no part of it may show, health and stamina stay in the top
// row, and every control stays in its band. A draw without a HUD is not judged.
function actionRowUncovered(draw) {
  if (!draw?.input?.hud) return true;
  const shown = visible(draw);
  if (draw.input.inventoryOpen || draw.input.campWindow?.Open) {
    return !shown.some(entry => entry.path.startsWith('RunHud/Actions/')) && run.vitalsKept(draw) && run.bandsKept(draw);
  }
  const row = shown.filter(entry => entry.path.startsWith('RunHud/Actions/'));
  if (!row.length || row.some(entry => entry.clipped !== false || !inside(entry, ActionRow))) return false;
  return !shown.some(entry => panelLayers.test(entry.path) && drawnBox(entry) && crosses(drawnBox(entry), ActionRow));
}

// UA-2, spec 17.6: the four tabs and Close camp of either header family (the camp Stash tab inside the workspace, the
// other tabs in the camp window), at their measured positions. Null when any rule fails.
function campHeader(draw) {
  const shown = visible(draw);
  for (const family of [stashPanels, campPanels]) {
    const close = shown.find(entry => entry.path === family + 'CloseCamp');
    if (!close) continue;
    const tabs = tabIds.map(tab => shown.find(entry => entry.path === family + 'CampTab_' + tab));
    if (tabs.some(entry => !entry)) return null;
    const boxes = tabs.map(edges), shut = edges(close);
    if (!near(boxes[0].left, Header.left) || !near(shut.right, Header.closeRight)
      || shut.left < boxes.at(-1).right + Header.gap - slack) return null;
    if ([...boxes, shut].some(box => !near(box.top, Header.top) || box.bottom > Header.bottom + slack)) return null;
    if (boxes.some((box, index) => index > 0 && !near(box.left, boxes[index - 1].right + Header.gap))) return null;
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

// Only this wrapper takes pictures: a settled view (survivors-rendered settledView: no pending copy, every observed text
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

// Closes every open panel layer with Escape, one acknowledged layer per press, without opening the in-run menu.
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

// The deadline of a walk over `distance` subunits: the time it takes at the DT-03 walk speed (subunits divided by
// units per second give milliseconds) plus the shared 12 s render deadline for the key press, the start and the last
// drawn frames. Run 1 (40c5afc3) measured 3 000 subunits per second, the DT-03 speed, on its long walks.
const walkDeadlineMs = (rules, distance) => Math.ceil(Math.abs(distance) / rules.survivors.walkSpeedUnitsPerSecond)
  + 12_000;

// Walks the controlled survivor towards `x` (subunits, read from the Actors row) with every panel closed first, until
// it is within `tolerance`, has passed `x`, or `until` holds.
async function walkTo(state, peer, x, tolerance = 500, until = () => false) {
  await closePanels(state, peer);
  const here = await run.committed(peer, row => !!actor(row), 'position before the walk');
  const arrived = row => until(row) || Math.abs(actor(row).X - x) <= tolerance;
  if (arrived(here.input)) return here;
  const east = x > actor(here.input).X;
  return run.moveUntil(state, peer, east ? key.right : key.left,
    row => !!actor(row) && (arrived(row) || (east ? actor(row).X >= x : actor(row).X <= x)), 'walk to ' + x,
    walkDeadlineMs(rulesOf(state), x - actor(here.input).X));
}

async function toMain(state, peer) {
  const here = await run.committed(peer, row => !!row.survivors.World.Sites, 'camp sites before the main building');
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

// Whether the AU-26 plays of one header click are its true sequence: the hover of the pointer entering the clicked
// button in an earlier frame, the click's own `route` exactly once (a same-frame hover or confirm is superseded,
// AU-26), and the hover of the button a tab switch lays out under the resting pointer (07-29 1C1-IN-01).
const uiSequence = (plays, route) => new RegExp('^(?:hover,)?' + route + '(?:,hover)?$')
  .test(plays.map(entry => entry.replace(/^.*:ui\.action\./, '')).join(','));

// Records the AU-26 plays one header click added: a tab confirms and Close camp cancels, once each (07-25), with the
// cooldown spacing that preceded the click (routeSpaced).
function uiPlays(state, before, after, control, spacing = null) {
  const plays = playsSince(before.input?.campCues ?? [], after.input?.campCues ?? [])
    .filter(entry => /:ui\.action\./.test(entry));
  const route = control === 'CloseCamp' ? 'cancel' : 'confirm';
  assert(uiSequence(plays, route), control + ' plays one AU-26 ' + route + ' between hovers: ' + plays.join(','));
  (state.uiPlays ??= []).push({control, plays, spacing});
  return plays;
}

// The route cooldown of an AU-26 interface route (content/audio/events.json `cooldownMilliseconds`).
function routeCooldownMs(root, route) {
  const file = nodePath.join(root, 'src/godot-game/game/content/audio/events.json');
  const catalog = JSON.parse(fs.readFileSync(file, 'utf8'));
  const routes = catalog.events.flatMap(entry => entry.routes ?? []).filter(entry => entry.id === route);
  if (routes.length !== 1 || !Number.isSafeInteger(routes[0].cooldownMilliseconds)) {
    throw new Error('CAMP_PRECONDITION interface route ' + route);
  }
  return routes[0].cooldownMilliseconds;
}

// 07-31 Run 3 F47: FoundationCampAudio.Player Interface skips a request of a route within that route's cooldown
// after its last play (ui.action.confirm: 40 ms), and the People tab click followed the upgrade order's confirm by
// about 48 ms of draw time, so its confirm was skipped. A route's plays happen in a frame's process before that
// frame is drawn, so every play so far precedes the newest draw (`drawMicroseconds`). Waiting for a draw whose frame
// started (`input.nowMilliseconds`, the same engine clock) a full cooldown after it puts the click's play, made in a
// later frame, past the cooldown. Returns the spacing record.
async function routeSpaced(state, peer, route) {
  const since = Math.ceil(run.last(peer).drawMicroseconds / 1000);
  const cooldown = routeCooldownMs(state.root, route);
  const ready = await run.after(peer, draw => draw.input?.nowMilliseconds >= since + cooldown,
    route + ' cooldown after the newest draw');
  return {route, cooldown, since, ready: ready.input.nowMilliseconds, drawFrame: ready.drawFrame};
}

const tabPath = (row, tab) => (row.campWindow?.Tab === 'Stash' ? stashPanels : campPanels) + 'CampTab_' + tab;

// Selects `tab` with one click and judges the click's AU-26 plays. A tab that is already active and settled is not
// clicked again: that click is no transition, so its committed view is the current one and its confirm play lands
// after it (07-31 Run 2 F37: mainUpgrade re-selected the Main tab the case had just opened).
async function selectTab(state, peer, tab) {
  const before = run.last(peer);
  const shown = row => row.campWindow?.Open === true && row.campWindow.Tab === tab && row.campWindow.Pending === false;
  if (shown(before.input)) {
    return run.committed(peer, shown, 'camp tab ' + tab + ' already active', before.drawFrame - 1);
  }
  const spacing = await routeSpaced(state, peer, 'ui.action.confirm');
  const clicked = await run.choose(state, peer, entry => entry.path === tabPath(before.input, tab));
  const done = await run.committed(peer, shown, 'camp tab ' + tab, clicked);
  uiPlays(state, before, done, 'CampTab_' + tab, spacing);
  return done;
}

async function closeCamp(state, peer) {
  const before = run.last(peer);
  const family = before.input.campWindow?.Tab === 'Stash' ? stashPanels : campPanels;
  const spacing = await routeSpaced(state, peer, 'ui.action.cancel');
  const clicked = await run.choose(state, peer, entry => entry.path === family + 'CloseCamp');
  const done = await run.committed(peer, row => row.campWindow?.Open !== true && !row.inventoryOpen,
    'Close camp closes the window', clicked);
  uiPlays(state, before, done, 'CloseCamp', spacing);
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

// Ctrl+click on a stash item (the survivors-solo stash pattern); resolves on `done` or a denied quick receipt.
// 07-31 Run 3 F50: the guest's own `workspace` request 6 (Ready) arrived after the snapshot and was taken for a
// denied withdrawal, so the driver equipped a bag while the quick request 7 was still pending. Only a receipt of kind
// quick decides a denial.
const quickDenied = (row, sequence) => row.runAction?.kind === 'quick' && row.runAction.sequence > sequence
  && row.runAction.status !== 'Applied';
async function quickWithdraw(state, peer, stack, done, label) {
  const before = run.last(peer);
  const sequence = before.input.runAction?.sequence ?? 0;
  const mark = run.pressMark(peer);
  await run.press(state, peer, key.control, true);
  try { await run.choose(state, peer, within('/NearbyStorage/', 'Item_' + stack.Id)); }
  finally { await run.press(state, peer, key.control, false); }
  return run.explainPress(peer, mark, run.committed(peer, row => done(row) || quickDenied(row, sequence), label,
    before.drawFrame));
}

// Equips a stash IT-23 in the empty backpack slot when the survivor carries none. The delivered item menu of a stash
// bag offers only Open and Close, so the bag is dragged onto the equipment slot.
// True once the peer's workspace has observed a new item press (Sequence above mark) that took the drag branch.
const dragPressed = (draw, mark) => {
  const press = run.itemPress(draw);
  return !!press && press.Sequence > mark && press.Branch === 'drag';
};
// The feedback texts of a pending workspace request (FoundationInventoryWorkspace.Input Send), by the label
// ReportAction writes them to. A select or browse request is always nearby, so its text goes only to NearbyFeedback;
// any request may be nearby, so NearbyFeedback takes all four. The workspace feedback label (`_message`, an unnamed
// direct InventoryPanels label) takes only the texts of a request that is not nearby.
const nearbyPendingFeedback = new Set(['Opening inventory\u2026', 'Opening stash page\u2026', 'Consuming food\u2026',
  'Moving item\u2026']);
const workspacePendingFeedback = new Set(['Consuming food\u2026', 'Moving item\u2026']);
// True while the workspace shows one of its requests as pending: ReportAction writes a pending text to the
// workspace feedback label (NearbyFeedback for a nearby request) when a request is Pending, and CompleteAction
// replaces it once that request's receipt arrives (UpdateFeedback). Item input files every press made meanwhile on
// the pending branch. Repair-9 IN-02: the nearby selector's placeholder (External.DrawNearbySelector) is another
// unnamed direct InventoryPanels label; it shows the select text while no nearby target is selected and is not a
// request, so an unnamed label counts only with a text ReportAction can write there.
const requestPending = draw => visible(draw).some(entry =>
  entry.path === 'InventoryWorkspace/InventoryPanels/NearbyFeedback' ? nearbyPendingFeedback.has(entry.text)
    : /^InventoryWorkspace\/InventoryPanels\/@Label@\d+$/.test(entry.path) && workspacePendingFeedback.has(entry.text));
// True when the draw shows the workspace's placement preview, which it paints on every pointer move of a begun drag.
const dragShown = draw => draw.controls.some(entry => entry.path === 'InventoryWorkspace/PlacementPreview'
  && entry.visible);

// An item drag that waits on the workspace's own state between its steps: the press is observed on the drag branch
// before any motion, the threshold move is held until the placement preview proves the drag began, and the
// destination is drawn before the release. 07-31 Run 2 F34: the shared drag moved 29 ms after the press, before the
// press reached item input; the press then took the drag branch but no drag began and the release did nothing (cause
// not proven; this removes the race).
// 07-31 Run 3 F50: a guest's press landed while its quick request 7 was still pending, so item input filed it on the
// pending branch and started no drag. The press is therefore sent only on a draw without a pending request.
async function dragItem(state, peer, from, to) {
  await run.after(peer, draw => !requestPending(draw), 'no pending workspace request before the item press');
  const mark = run.pressMark(peer);
  const before = run.last(peer).drawFrame;
  await run.pointer(state, peer, from, 'left', true);
  try {
    const pressed = await run.explainPress(peer, mark, run.after(peer, draw => dragPressed(draw, mark),
      'the item press on the drag branch', before));
    await run.pointer(state, peer, {x: from.x + (to.x >= from.x ? 8 : -8), y: from.y});
    const begun = await run.after(peer, dragShown, 'the placement preview of the begun drag', pressed.drawFrame);
    await run.pointer(state, peer, to);
    await run.after(peer, () => true, 'drawn at the drag destination', begun.drawFrame);
  } finally { await run.pointer(state, peer, to, 'left', false); }
}

async function equipBag(state, peer) {
  const now = await run.committed(peer, row => !!own(row), 'own inventory before the bag');
  const worn = own(now.input).Rows.find(entry => entry.DefinitionId === 'IT-23');
  if (worn) return worn;
  const page = await stashPage(state, peer, entry => entry.DefinitionId === 'IT-23', 'backpack');
  const bag = external(page.input).Rows.find(entry => entry.DefinitionId === 'IT-23');
  const from = await run.control(peer, within('/NearbyStorage/', 'Item_' + bag.Id));
  const slot = await run.control(peer, named('equipment_backpack'));
  await dragItem(state, peer, from, slot);
  await run.committed(peer, row => own(row)?.Rows.some(entry => entry.Id === bag.Id), 'stash backpack equipped',
    page.drawFrame);
  return bag;
}

// The rows of the own view whose container is the bag `id`, empty when that view is absent.
const bagRows = (row, id) => Object.entries(row?.survivors?.Views ?? {}).find(([scope, view]) => scope.startsWith('own.')
  && view.Header.ContainerId === id)?.[1].Rows ?? [];

// 07-31 Run 3 F45: a quick withdrawal fills the first carried container with room (container 1 in Run 3), not the
// bag equipped just before it, so the bag window opened empty. An empty open bag gets the carried item `itemId` by a
// drag onto its first cell; a bag with contents is left as it is. Returns the draw that shows the bag's rows.
async function fillBag(state, peer, bagId, itemId, opened) {
  if (bagRows(opened.input, bagId).length) return opened;
  const from = await run.control(peer, within('/CarriedStorage/', 'Item_' + itemId));
  const board = await run.control(peer, within('/Bag_' + bagId + '/', 'ItemCells'));
  await dragItem(state, peer, from, {x: board.x - board.width / 2 + 16, y: board.y - board.height / 2 + 16});
  return run.committed(peer, row => bagRows(row, bagId).some(entry => entry.Id === itemId),
    'item ' + itemId + ' dragged into bag ' + bagId, opened.drawFrame);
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

// D-36 (07-31 Run 2 F38, Pitfall 4): one fixture-step integrates a survivor's walk once, in one direction, for the
// whole step, so a 180 s step carried the walking hunter to the world edge and then out of its hunting range. A step
// longer than 07-27's near step (1 000 ms) is therefore issued only while every ordinary survivor rests: Idle, at the
// main building and not walking. Throws STEP_BOUNDS, before any request, for a longer step while one does not.
const RestlessStepMs = 1000;
const rests = (row, entry) => entry.Activity === 'Idle' && entry.AtMainBuilding === true
  && actor(row, entry.Id)?.Movement === 'idle';
const atRest = row => ordinary(row).every(entry => rests(row, entry));
function stepAllowed(row, size) {
  if (size <= RestlessStepMs) return true;
  const busy = ordinary(row).find(entry => !rests(row, entry));
  if (busy) {
    throw new Error('STEP_BOUNDS far step ' + size + ' while ' + busy.Id + ' is ' + busy.Activity + ' ('
      + (actor(row, busy.Id)?.Movement ?? 'no actor') + ', at the main building ' + busy.AtMainBuilding + ')');
  }
  return true;
}

// stepTo with D-36 judged before every step on the newest committed frame: far steps only while everyone rests.
async function restStepTo(state, peer, target, edges = [], options = {}) {
  for (;;) {
    const row = await camp7.sample(state, peer, () => true, 'rest step base');
    const elapsed = camp7.elapsedOf(row);
    if (elapsed >= target) return row;
    const size = camp7.nextStep(elapsed, target, edges, options);
    stepAllowed(row, size);
    await camp7.step(state, peer, size, options.reason ?? (size > RestlessStepMs ? 'far at rest' : 'near'));
  }
}

// The committed draws of a peer after a known draw, read without gaps.
const drawsAfter = (peer, draw) => native.contiguous(() => draws(peer), 'drawFrame', draw.drawFrame + 1);
const settle = (peer, draw, count, label) => run.after(peer, later => later.drawFrame >= draw.drawFrame + count
  && !!later.input?.survivors?.World, label);
const slotQuantity = row => {
  const quick = own(row)?.Header.Quick.find(entry => entry.Slot === 1);
  const views = Object.entries(row.survivors.Views).filter(([scope]) => scope === 'own' || scope.startsWith('own.'));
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

  // The bag is equipped before the berries; the berries reach it by a drag once its window is open (fillBag).
  const bag = await equipBag(state, peer);
  const berryPage = await stashPage(state, peer, entry => entry.DefinitionId === 'IT-08', 'berries');
  const berries = external(berryPage.input).Rows.find(entry => entry.DefinitionId === 'IT-08');
  const taken = await quickWithdraw(state, peer, berries, row => (own(row)?.Rows ?? []).concat(...Object.entries(
    row.survivors.Views).filter(([scope]) => scope.startsWith('own.')).map(([, view]) => view.Rows))
    .some(entry => entry.Id === berries.Id), 'stash berries withdrawn into carried storage');
  assert.equal(taken.input.runAction?.status, 'Applied', 'the berry withdrawal applies');
  await run.choose(state, peer, within('/CarriedStorage/', 'Item_' + berries.Id), 'right');
  await run.choose(state, peer, title('Assign to quick slot'));
  await run.choose(state, peer, title('Slot 1'));
  const assigned = await run.committed(peer, row => own(row)?.Header.Quick.some(entry => entry.Slot === 1
    && entry.ItemId === berries.Id), 'berries assigned to quick slot 1');

  const bagOpen = await run.bagWindow(state, peer, named('equipment_backpack'), bag.Id, 'own');
  const filled = await fillBag(state, peer, bag.Id, berries.Id, bagOpen);
  const inBag = bagRows(filled.input, bag.Id)[0];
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

  return run.finish(state, 'camp.solo.window', [peer], start, {first: first.drawFrame, hint,
    header: headers, stashLayout: stashLayoutRecord, capture, escape, bags, nightWarning,
    cues: {ui: state.uiPlays ?? [], entries: camp7.cueEntries([eaten.input])}, assigned: assigned.drawFrame,
    eaten: eaten.input.runAction, steps: state.steps},
  [stashShot, bagShot, peopleShot, pictures.Food, pictures.Main, nightWarning.picture]);
}

// The Stash-tab layout changes of the default (not nearby-list) mode (07-13, 07-UI-SPEC "Stash tab"): no Nearby
// inventories heading, the NearbyTarget button naming the preselected stash on the tape of the third panel at (808, 80),
// and the Carried storage caption on the tape of its own panel at (424, 80), both unclipped (spec 17.6). The tape shows
// upper case, so the letter case of the target is not judged. The Choose a nearby
// inventory label is drawn only in nearby-list mode (07-31 Run 2 F33).
function stashLayout(draw) {
  const header = campHeader(draw);
  const target = found(draw, stashPanels + 'NearbyTarget');
  const caption = visible(draw).find(entry => entry.text === 'Carried storage');
  if (!header || visible(draw).some(entry => entry.text === 'Nearby inventories'
    || entry.text === 'Choose a nearby inventory') || !target || !/^Camp stash$/i.test(String(target.text)) || !caption) {
    return null;
  }
  const [targetBox, captionBox] = [edges(target), edges(caption)];
  if (!near(targetBox.left, 808) || !near(targetBox.top, 80) || target.clipped !== false || !near(captionBox.left, 424)
    || !near(captionBox.top, 80) || caption.clipped !== false || captionBox.right > 780 + slack) return null;
  return {target: targetBox, caption: captionBox};
}

// The drawn extent of an observed control lies inside a region within half a pixel (D-32); a control that draws
// nothing is inside every region.
function drawnInside(entry, region) {
  const box = drawnBox(entry);
  return !box || box.left >= region.left - slack && box.top >= region.top - slack
    && box.right <= region.right + slack && box.bottom <= region.bottom + slack;
}

// UIC-10, D-04, spec 17.6: every camp window and workspace control draws inside its band (bandsKept); bag windows and
// item menus inside the camp Stash clamp. Judged on the drawn extent, not the full rect (D-32, 07-31 Run 2 F33: the
// equipment labels' rects reached y 673 while their text ended by y 457).
function clamped(draw) {
  return run.bandsKept(draw) && visible(draw).filter(entry => /\/(?:Bag_\d+|ItemMenu)\//.test(entry.path))
    .every(entry => drawnInside(entry, StashClamp));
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
      && span().filter(draw => draw.input?.survivors?.World).length >= 30, 'D held over 30 committed draws');
  } finally { await run.press(state, peer, key.right, false); }
  const heldDraws = span().filter(draw => draw.input?.survivors?.World && draw.drawFrame <= held.drawFrame);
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

// E168: three Escapes close the item menu, then the bag window, then the camp window; the in-run menu never opens.
async function escapeCamp(state, peer) {
  const menu = draw => draw.input.runMenu?.Open === true || visible(draw).some(entry => entry.path === 'Menu/Start');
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
  assert(!menu(rest) && !!rest.input.survivors?.World, 'the in-run menu never opens');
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

// AC-41: on People with the window open, the clock steps to PhaseEndsAt - 25 000; the night warning shows with its
// text and the clock stays visible, unclipped and uncovered; Open inventory is hidden with the rest of the action row
// (spec 17.6).
async function warnedOpen(state, peer) {
  const people = await selectTab(state, peer, 'People');
  const ends = people.input.survivors.World.Clock.PhaseEndsAt;
  if (!Number.isSafeInteger(ends)) throw new Error('CAMP_PRECONDITION daylight phase end');
  await stepTo(state, peer, ends - 25_000, [ends - 30_000, ends], {reason: 'night warning'});
  const clockClear = (row, draw) => {
    const clock = found(draw, 'RunHud/ClockBackplate/Clock');
    return !!clock && clock.clipped === false
      && clock.text === run.copy('campaign.clock.night-close', {day: row.campClock.Day, stage: row.campClock.Stage})
      && !visible(draw).some(entry => panelLayers.test(entry.path) && crosses(edges(entry), edges(clock)));
  };
  const picture = await shot(state, peer, 'window-night-warning', (row, draw) => row.campWindow?.Open === true
    && row.campClock?.Warning === true && clockClear(row, draw) && !openInventory(draw), people.drawFrame);
  return {picture, clock: picture.draw.input.campClock, phaseEndsAt: ends};
}

// ---------------------------------------------------------------------------------------------------------------
// Committed frame records, world-cue spans, events and sounds (07-27 readers over the rendered peer's frames).

// One compact record per committed frame. Collections that rarely change keep the previous object when equal, so a
// long rendered span stays small.
function slim() {
  const previous = {};
  const same = (name, value) => {
    const text = JSON.stringify(value ?? null);
    if (previous[name]?.text === text) return previous[name].value;
    previous[name] = {text, value};
    return value;
  };
  return row => {
    const shown = row.survivors.World;
    return {frame: row.frame, Elapsed: shown.Elapsed, Clock: same('clock', shown.Clock),
      CampEvents: same('events', shown.CampEvents ?? []), campCues: same('cues', row.campCues ?? []),
      campWorldCues: same('world', row.campWorldCues ?? null), campArt: same('art', row.campArt ?? []),
      campWindow: same('window', row.campWindow ?? null), money: camp7.money(row), x: actor(row)?.X ?? null,
      Sites: same('sites', shown.Sites ?? []), People: same('people', shown.People ?? []),
      Guards: same('guards', shown.Guards ?? []), Outcome: same('outcome', shown.Outcome ?? null),
      Explored: same('explored', shown.Explored ?? []), Portals: same('portals', shown.Portals ?? []),
      Rallies: same('rallies', shown.Rallies ?? []), Loot: same('loot', (shown.Loot ?? []).map(({Id, X}) => ({Id, X}))),
      CampLeft: shown.CampLeft, CampRight: shown.CampRight, hud: row.hud ? {Health: row.hud.Health} : null,
      spectator: row.spectator?.Visible === true};
  };
}

// Records every committed frame of the peer after `from` (a frames row) while the case runs. A timer pulls the open
// streams while the driver waits on draws, so the shared reader's 256-row window never drops a frame unread.
function record(state, peer, from) {
  const pull = camp7.stream(state, peer, from, slim());
  state.pulling ??= setInterval(() => {
    for (const stream of [...(state.streams ?? [])]) {
      try { stream(); } catch (error) { state.streamError ??= error; }
    }
  }, 40);
  return () => {
    pull();
    if (state.streamError) throw state.streamError;
    return pull.rows;
  };
}

// Stops the recorder: the puller, every stream and its error, so a later case of the group never rethrows a stream
// failure of an earlier case under its own identity (07-29 1E-WR-03).
function stopRecording(state) {
  if (state.pulling) clearInterval(state.pulling);
  state.pulling = null;
  state.streamError = null;
  for (const stream of [...(state.streams ?? [])]) stream.stop();
}

const recorded = cases => Object.fromEntries(Object.entries(cases).map(([id, body]) => [id, async (state, context) => {
  try { return await body(state, context); } finally { stopRecording(state); }
}]));

const elapsedOf = frame => (frame.input ?? frame).survivors?.World?.Elapsed ?? (frame.input ?? frame).Elapsed;

// D-17, UIC-11, E155: the World Elapsed span of the frames whose campWorldCues show `<kind>:<subject>`. Every such
// frame lies in [At, At + 2 000) of world time, at least one frame shows it, and Shown never lists the event twice.
function cueSpan(frames, kind, subject, event) {
  const key = kind + ':' + subject;
  const rows = frames.map(frame => frame.input ?? frame);
  const showing = rows.filter(row => row.campWorldCues?.Visible?.includes(key));
  const entry = event.Id + ':' + kind + ':' + subject;
  if (!showing.length || showing.some(row => elapsedOf(row) < event.At || elapsedOf(row) >= event.At + 2000)
    || rows.some(row => (row.campWorldCues?.Shown ?? []).filter(item => item === entry).length > 1)) {
    throw new Error('CAMP_PRECONDITION cue span ' + key);
  }
  return {first: elapsedOf(showing[0]), last: elapsedOf(showing.at(-1))};
}

// The CampEvents first committed after the record frame `before` (Ids only grow).
function eventsSince(rows, before, kind, subject) {
  const floor = Math.max(0, ...rows.filter(row => row.frame <= before).flatMap(row => row.CampEvents).map(e => e.Id));
  return [...camp7.ledger(rows.filter(row => row.frame > before)).values()].filter(event => event.Id > floor
    && (!kind || event.Kind === kind) && (subject === undefined || event.Subject === subject));
}

// Every campCues play across consecutive records, repeats included (trigger plays carry EventId 0). `previous` is the
// cue history already shown before the first record; a session's history starts empty.
function allPlays(rows, previous = []) {
  const plays = [];
  for (const row of rows) {
    if (row.campCues !== previous) plays.push(...playsSince(previous, row.campCues));
    previous = row.campCues;
  }
  return plays;
}

// AU route IDs bound by 07-09 and 07-25.
const Route = Object.freeze({payment: 'money.payment.accepted-payment', proceeds: 'money.payment.food-sale-proceeds',
  recruit: 'recruit.equip.recruit-appears', job: 'recruit.equip.job-assigned',
  begin: 'structure.begin-complete.accepted-begin', day: 'warning.day-night-retaliation-assault.day',
  night: 'warning.day-night-retaliation-assault.night', denied: 'save.error.invalid-action'});
const eventRoute = {Payment: Route.payment, SaleProceeds: Route.proceeds, Recruited: Route.recruit,
  JobAssigned: Route.job, OrderAccepted: Route.begin, Dawn: Route.day, Nightfall: Route.night};

// One AU-16, AU-17, AU-14 or AU-20 entry per committed event (A-15: entries only, no listening claim).
function oneCuePerEvent(rows, events) {
  const entries = camp7.cueEntries(rows);
  for (const event of events) {
    const matched = entries.filter(entry => entry === event.Id + ':' + event.Kind + ':' + eventRoute[event.Kind]);
    assert.equal(matched.length, 1, 'one cue entry for ' + event.Kind + ' ' + event.Id + ': ' + entries.join(','));
  }
  return events.map(event => event.Id + ':' + event.Kind + ':' + eventRoute[event.Kind]);
}

const playCount = (rows, pattern) => allPlays(rows).filter(entry => pattern.test(entry)).length;

// The plays first shown in the records from frame `from` to `to` of one case record (whose first record starts its
// session). The record before `from` is the baseline, so the cue history it already holds is not counted again: the
// 64-entry campCues window still holds earlier plays of the session (07-31 Run 2 F35: the clearing's accepted-begin
// was counted as the wall's).
function playsFrom(rows, from, to = Infinity) {
  const index = rows.findIndex(row => row.frame >= from);
  if (index < 0) return [];
  return allPlays(rows.slice(index).filter(row => row.frame <= to), index > 0 ? rows[index - 1].campCues : []);
}
const spanCount = (rows, from, to, pattern) => playsFrom(rows, from, to).filter(entry => pattern.test(entry)).length;

// ---------------------------------------------------------------------------------------------------------------
// Camp readers and production controls of the People, Food sales, Main building and site panels.

const rulesOf = state => camp7.content(state.root);
const world = row => row.survivors.World;
const header = row => camp7.header(row);
const nodeName = id => id.replace(/[.:@/"%]/g, '_');
const content = (draw, name) => found(draw, campContent + name);
const siteControl = (draw, name) => visible(draw).find(entry => entry.path.startsWith(sitePanels)
  && entry.path.endsWith('/' + name));
const living = row => world(row).Actors.filter(entry => !entry.Hostile && !world(row).Corpses
  .some(corpse => corpse.SurvivorId === entry.Id));
const ordinary = row => world(row).People.filter(entry => !entry.ControllerSlot);
const unassigned = row => ordinary(row).filter(entry => entry.Role === 'unassigned')
  .sort((a, b) => a.Ordinal - b.Ordinal);
const survivorName = person => run.copy('camp.survivor.name', {ordinal: person.Ordinal});
const subunits = value => value * 1000;
const siteX = (row, id) => {
  const found = camp7.site(row, id);
  if (!found) throw new Error('CAMP_PRECONDITION site ' + id);
  return found.X;
};

// Waits on committed frames by near fixture-steps (Pitfall 4) until `predicate` holds.
const nearUntil = (state, peer, predicate, label, limitMs = 120_000) => camp7.waitCamp(state, peer, predicate, label,
  {limitMs});

// Clicks one exact production control path and waits for the next committed draw after it.
async function activate(state, peer, path) {
  return run.choose(state, peer, entry => entry.path === path);
}

// Ctrl+A then text into the focused field (the owned driver's text action, as survivors-rendered join does).
async function typeText(state, peer, text) {
  await run.press(state, peer, key.control, true);
  try { await run.tap(state, peer, 65); }
  finally { await run.press(state, peer, key.control, false); }
  await run.send(state, peer, {action: 'text', text});
}

// Opens the camp Stash tab, withdraws money until carried money reaches `amount`, and returns to `tab`.
async function topUp(state, peer, amount, tab) {
  if (camp7.money(run.last(peer).input) >= amount) return [];
  if (run.last(peer).input.campWindow?.Open !== true) await openCamp(state, peer);
  if (run.last(peer).input.campWindow.Tab !== 'Stash') await selectTab(state, peer, 'Stash');
  const taken = [];
  while (camp7.money(run.last(peer).input) < amount) taken.push(...await withdrawMoney(state, peer, 1));
  if (tab && tab !== 'Stash') await selectTab(state, peer, tab);
  return taken;
}

// The number of stash items of a definition over every stash page (Stash tab open).
async function stashCount(state, peer, definition) {
  let shown = await run.committed(peer, row => external(row)?.Header.Kind === 'Stash', 'stash view');
  while (external(shown.input).Header.Page > 1) {
    await run.choose(state, peer, named('PreviousStashPage'));
    shown = await run.committed(peer, row => external(row)?.Header.Page === external(shown.input).Header.Page - 1,
      'previous stash page', shown.drawFrame);
  }
  let total = 0;
  const definitions = new Set();
  for (;;) {
    const view = external(shown.input);
    for (const entry of view.Rows) definitions.add(entry.DefinitionId);
    total += view.Rows.filter(entry => entry.DefinitionId === definition).length;
    if (view.Header.Page >= view.Header.PageCount) return {total, definitions: [...definitions].sort()};
    await run.choose(state, peer, named('NextStashPage'));
    shown = await run.committed(peer, row => external(row)?.Header.Page === view.Header.Page + 1, 'next stash page',
      shown.drawFrame);
  }
}

// True when the whole rect of an observed control draws (D-32): its drawn box, cut by every clipping ancestor such as
// the roster ScrollContainer, is its full rect within half a pixel.
function wholeDrawn(entry) {
  const box = entry && drawnBox(entry), rect = entry && edges(entry);
  return !!box && ['left', 'top', 'right', 'bottom'].every(side => near(box[side], rect[side]));
}

// Brings the roster row `target` wholly into the drawn roster before it is clicked. The roster is a ScrollContainer
// that follows focus (FoundationCampWindow.People, UIC-17), so Tab moves the focus on, one acknowledged move per
// press, until the row holds it and is wholly drawn. Returns the draw that shows it.
// The number of presses is bounded by the draw itself (repair-9 IN-01): Tab visits each focus stop once per cycle,
// and every focus stop the observer records is a visible interactive control (a BaseButton or LineEdit,
// FoundationDrawObserver.Interactive), roster rows scrolled out of view included. `rosterTabLimit` counts them in
// the draw before the first press: the header tabs, Close camp, Recruit, every roster row (up to the DT-07
// populationCap of 100) and the job buttons. A press that returns the focus to a control it already held has closed
// the cycle without the row and fails at once.
// 07-31 Run 5 F55, D-38: Tab past the last job button wraps to the first camp tab. The HUD's disabled Open inventory
// is not a focus stop while the camp window is open, so it is not counted, and a press that takes the focus out of
// the camp window fails at once with CAMP_FOCUS (tabMove; before D-38 the walk ran out its deadline).
const hudControl = path => path.startsWith('RunHud/');
const rosterTabLimit = draw => visible(draw).filter(entry => entry.interactive && !hudControl(entry.path)).length;
const focusOf = draw => visible(draw).find(entry => entry.focused)?.path;

// One Tab press (Shift+Tab when `backward`) from the focus that `before` draws. Returns the first later draw whose
// focus is on another visible control. A Tab that leaves the camp window shows no focused control at all, since the
// HUD releases Open inventory's focus in the frame it takes it (07-31 Run 5 draws 377-381, repair-16 review
// repair16R-WR-02). So a draw at least two frames past `before` with no focused visible control, like a draw with the
// focus on a HUD control, ends the wait and fails at once with CAMP_FOCUS (D-38). The draw just after `before` is not
// taken for it: it may predate the press.
async function tabMove(state, peer, before, label, backward = false) {
  const focused = focusOf(before);
  if (backward) {
    await run.press(state, peer, key.shift, true);
    try { await run.tap(state, peer, 9); } finally { await run.press(state, peer, key.shift, false); }
  } else await run.tap(state, peer, 9);
  const draw = await run.after(peer, later => {
    const now = focusOf(later);
    return now ? now !== focused : later.drawFrame > before.drawFrame + 1;
  }, label, before.drawFrame);
  const next = focusOf(draw);
  const press = backward ? 'Shift+Tab' : 'Tab';
  const where = ' from ' + focused + ' (' + label + ', draw ' + draw.drawFrame + ')';
  if (!next) throw new Error('CAMP_FOCUS ' + press + ' left the camp window (no focus owner, D-38)' + where);
  if (hudControl(next)) throw new Error('CAMP_FOCUS ' + press + ' left the camp window for ' + next + ' (D-38)' + where);
  return draw;
}

async function rowInView(state, peer, target) {
  let draw = run.last(peer);
  if (wholeDrawn(found(draw, target))) return draw;
  const limit = rosterTabLimit(draw);
  const held = new Set();
  for (let count = 0; count < limit; count++) {
    const before = draw;
    const focused = focusOf(before);
    if (!focused) throw new Error('CAMP_PRECONDITION a focused camp control before the roster scroll to ' + target);
    held.add(focused);
    draw = await tabMove(state, peer, before, 'Tab moves the camp focus towards ' + target);
    if (found(draw, target)?.focused) {
      return run.after(peer, later => found(later, target)?.focused === true && wholeDrawn(found(later, target)),
        target + ' focused and wholly drawn', draw.drawFrame - 1);
    }
    const next = focusOf(draw);
    if (held.has(next)) {
      throw new Error('CAMP_PRECONDITION roster row ' + target + ' not in the Tab cycle (focus back on ' + next + ')');
    }
  }
  throw new Error('CAMP_PRECONDITION roster row ' + target + ' never focused within ' + limit + ' Tab presses');
}

// D-38 in the engine, both directions (repair-16 review repair16R-IN-02): from the focused camp control, Tab once
// round the whole focus cycle back to it, then Shift+Tab once round it the other way. Each cycle passes the window's
// last and first focus stops, so it closes only if Tab and Shift+Tab both wrap inside the camp window; the backward
// cycle must visit the stops in the reverse order. A press that leaves the window fails at once (tabMove), and a cycle
// that does not close within the draw's camp focus stops (rosterTabLimit) fails with CAMP_PRECONDITION.
async function tabCycle(state, peer) {
  const first = run.last(peer);
  const start = focusOf(first);
  if (!start || hudControl(start)) throw new Error('CAMP_PRECONDITION a focused camp control before the Tab cycle');
  const limit = rosterTabLimit(first);
  const walk = async (backward, from) => {
    const visited = [start];
    let draw = from;
    for (let count = 0; count < limit; count++) {
      draw = await tabMove(state, peer, draw, (backward ? 'Shift+Tab' : 'Tab') + ' round the camp focus cycle',
        backward);
      const next = focusOf(draw);
      if (next === start) return {visited, draw};
      if (visited.includes(next)) {
        throw new Error('CAMP_PRECONDITION the ' + (backward ? 'Shift+Tab' : 'Tab') + ' cycle closed on ' + next
          + ' without ' + start);
      }
      visited.push(next);
    }
    throw new Error('CAMP_PRECONDITION the ' + (backward ? 'Shift+Tab' : 'Tab') + ' cycle did not return to ' + start
      + ' within ' + limit + ' presses');
  };
  const forward = await walk(false, first);
  const backward = await walk(true, forward.draw);
  assert.deepEqual(backward.visited.slice(1), forward.visited.slice(1).reverse(),
    'Shift+Tab visits the camp focus stops in the reverse Tab order (D-38)');
  return {start, stops: forward.visited, forward: forward.draw.drawFrame, backward: backward.draw.drawFrame};
}

// 07-31 Run 3 F46: the controlled survivor's row, listed last, lay at y 1 044 below the 720 px client, and its click
// was refused (DRIVER_MOUSE_BOUNDS). The row is first brought wholly into the drawn roster, then clicked at the
// centre of its drawn extent (D-32).
async function selectRow(state, peer, id) {
  const rowPath = campContent + 'Roster/RosterRows/Survivor_' + id;
  const shown = found(await rowInView(state, peer, rowPath), rowPath);
  const box = drawnBox(shown);
  const clicked = await run.click(state, peer, {x: (box.left + box.right) / 2, y: (box.top + box.bottom) / 2});
  return run.committed(peer, row => row.campWindow?.Selected === id, 'roster selects ' + id, clicked);
}

// Opens the site panel of `siteId` with E (and the selector when E opens the other site), as 07-24 delivers it. When
// `seen` is given, it receives the in-reach list at the press and the site and drawn title of the panel E opened
// first (the nearest site, which the world hint names: 07-31 Run 2 F42).
async function openSite(state, peer, siteId, seen = null) {
  const reach = await run.committed(peer, row => row.campWindow?.Reach?.includes(siteId) && !row.campWindow.Site,
    siteId + ' in reach');
  await run.tap(state, peer, key.interact);
  let open = await run.committed(peer, row => !!row.campWindow?.Site, 'E opens a site panel', reach.drawFrame);
  if (seen) {
    const first = open.input.campWindow.Site;
    const titled = await run.after(peer, draw => draw.input.campWindow?.Site === first
      && !!siteControl(draw, 'SiteTitle') && draw.input.campWindow.Pending !== true, 'site panel E opened drawn',
    open.drawFrame - 1);
    Object.assign(seen, {reach: [...reach.input.campWindow.Reach], site: first,
      title: siteControl(titled, 'SiteTitle').text});
  }
  if (open.input.campWindow.Site !== siteId) {
    await siteList(state, peer, true);
    await activate(state, peer, sitePanels + 'SiteChoices/Rows/SiteChoice_' + nodeName(siteId));
    open = await run.committed(peer, row => row.campWindow?.Site === siteId && !row.campWindow.SiteList,
      'site panel of ' + siteId, open.drawFrame);
  }
  return run.after(peer, draw => draw.input.campWindow?.Site === siteId && !!siteControl(draw, 'SiteTitle')
    && draw.input.campWindow.Pending !== true, 'site panel of ' + siteId + ' drawn', open.drawFrame - 1);
}

async function siteList(state, peer, open) {
  const before = run.last(peer);
  await activate(state, peer, sitePanels + 'SiteSelector');
  return run.after(peer, draw => draw.input.campWindow?.SiteList === open
    && (!open || shownCount(draw, /\/SiteChoices\/Rows\/SiteChoice_/) > 0), 'site list ' + open, before.drawFrame);
}

// One priced order click on the open site panel or Main building tab; returns the charge and the feedback.
async function order(state, peer, path, label) {
  const before = run.last(peer);
  const carried = camp7.money(before.input);
  const clicked = await activate(state, peer, path);
  const done = await run.committed(peer, row => !row.campWindow?.InFlight && camp7.money(row) !== carried
    || /^camp\.(?:error|blocked)/.test(row.campWindow?.Feedback ?? ''), label + ' settled', clicked);
  return {before, done, charged: carried - camp7.money(done.input), feedback: done.input.campWindow?.Feedback};
}

// The panel rules of every open site panel draw (UA-4, D-21, UIC-12): every control inside (808, 112)-(1256, 640),
// none left of 808, and Open inventory disabled with the close-site-first reason.
function panelRules(draw) {
  const panel = visible(draw).filter(entry => entry.path.startsWith('SitePanel/'));
  const open = openInventory(draw);
  return panel.length > 0 && panel.every(entry => inside(entry, SitePanelRect)) && !!open && open.disabled === true
    && open.tooltip === run.copy('camp.hud.close-site-first');
}

// The ranged stand-in shoots only when no ordinary survivor stands between it and the target's contact.
function clearShot(row, targetX) {
  const ranged = actor(row, 'fixture.camp.ranged');
  if (!ranged) return false;
  const [low, high] = [Math.min(ranged.X, targetX), Math.max(ranged.X, targetX)];
  return !living(row).some(entry => !entry.Id.startsWith('fixture.') && entry.X > low && entry.X < high);
}

// A hostile arrow stops at the first living defense on its line (RunProjectiles: a contact band of 250 subunits each
// side of the defense's X), so a survivor behind the main building, a wall or a tower cannot be hit. True when such a
// defense lies strictly between the two X positions (07-31 Run 2 F39: the aimed arrow struck the main building at X 0
// between the stand-in at 6 000 and the player at -3 917).
function defenseBetween(row, fromX, toX) {
  const [low, high] = [Math.min(fromX, toX), Math.max(fromX, toX)];
  return (row?.survivors?.World?.Defenses ?? []).some(entry => entry.Living && entry.X + 250 > low
    && entry.X - 250 < high);
}

// The stand-in's bow interval (combat.json IT-07 intervalSeconds) in milliseconds.
const bowIntervalMs = rules => Math.round(rules.combat.attacks.find(entry => entry.itemRef === 'IT-07')
  .intervalSeconds * 1000);

// The Elapsed of the last accepted arrow of the ranged stand-in in this session. A new session has a new stand-in.
const lastArrowAt = (state, peer) => state.aimedIn === peer.previousSession ? state.aimedAt : undefined;

// Waits, by near steps, until the bow interval has passed since the last accepted arrow of the ranged stand-in. The
// first arrow of a session waits for nothing. Every arrow of the stand-in goes through this wait and `bowRequest`,
// at a survivor as well as at a structure, because it has one bow.
// 07-31 Run 3 F48: the second request came 1 129 ms of world time after the accepted first (bow interval 1 200 ms)
// and was refused with Cooldown, so no arrow flew. 08-42 (run 8a3e9e14): the same with two arrows at a wall, 1 084 ms.
// The wait needs no margin: the game refuses while `Elapsed < AttackAvailableAt` and accepting sets
// `AttackAvailableAt = Elapsed + interval` (RunCombat.CoolingDown, Pay), Elapsed is a whole, never-decreasing
// millisecond count, and the receipt's row already holds the accepted attack, so `state.aimedAt` is not earlier than
// the acceptance and the next request is decided at an Elapsed of at least `aimedAt + interval`.
async function bowReady(state, peer) {
  const interval = bowIntervalMs(rulesOf(state)), previous = lastArrowAt(state, peer);
  if (previous === undefined) return;
  await nearUntil(state, peer, row => world(row).Elapsed >= previous + interval,
    'the stand-in bow interval after Elapsed ' + previous, interval + 5000);
}

// Sends one arrow request after `bowReady`; `before` is the draw it is sent on. Its receipt must be Accepted.
// A Cooldown after the wait is a game cooldown defect and fails as CAMP_BOW_COOLDOWN (repair-9 WR-01); no request is
// retried. The freshly placed stand-in has no AttackAvailableAt, so a Cooldown on it is a defect too, and its message
// says it was the first request rather than naming an acceptance and a wait that did not happen (repair-10 IN-01).
async function bowRequest(state, peer, request, before) {
  const kind = request.action, previous = lastArrowAt(state, peer);
  const sequence = before.input.runAction?.sequence ?? 0;
  await run.fixture(state, peer, request);
  const receipt = await run.committed(peer, row => row.runAction?.kind === kind && row.runAction.sequence > sequence,
    kind + ' receipt', before.drawFrame);
  const status = receipt.input.runAction.status;
  const elapsed = world(receipt.input).Elapsed;
  (state.aimed ??= []).push({target: request.Survivor ?? request.Target, status, Elapsed: elapsed,
    frame: receipt.input.frame});
  if (status === 'Cooldown') {
    throw new Error('CAMP_BOW_COOLDOWN ' + kind + ' refused at Elapsed ' + elapsed + (previous === undefined
      ? ' on the session\'s first aimed request, with no earlier acceptance and no wait'
      : ' after the accepted one at ' + previous + ' and a ' + bowIntervalMs(rulesOf(state)) + ' ms wait'));
  }
  if (status !== 'Accepted') throw new Error('CAMP_PRECONDITION ' + kind + ' ' + status);
  Object.assign(state, {aimedAt: elapsed, aimedIn: peer.previousSession});
}

// Production arrows from the ranged stand-in at a structure (fixture-structure-attack), each judged by the
// structure's health falling by the bow damage (or its destruction). Each waits up to 30 s of near steps for a clear
// line, then raises CAMP_PRECONDITION instead of firing.
// `guard` ({holds(row), label}), when given, is judged again on the row the clear-line wait settles on, right before
// each arrow: that wait steps time, so a precondition true before it can lapse during it.
async function structureAttack(state, peer, target, count, guard) {
  const rules = rulesOf(state);
  const damage = camp7.bowDamage(rules);
  const shots = [];
  for (let index = 0; index < count; index++) {
    let before;
    await bowReady(state, peer);
    try {
      before = await nearUntil(state, peer, row => !!camp7.site(row, target) && clearShot(row, siteX(row, target)),
        'nobody between the stand-in and ' + target, 30_000);
    } catch (error) {
      throw new Error('CAMP_PRECONDITION survivor between the stand-in and ' + target + ': ' + error.message);
    }
    if (guard && !guard.holds(before)) throw new Error('CAMP_PRECONDITION ' + guard.label);
    const health = camp7.site(before, target).Health;
    await bowRequest(state, peer, {action: 'fixture-structure-attack', Attacker: 'fixture.camp.ranged', Target: target},
      run.last(peer));
    const hit = await nearUntil(state, peer, row => camp7.site(row, target)?.Health <= health - damage
      || camp7.site(row, target)?.State === 'Destroyed', 'arrow impact on ' + target, 15_000);
    shots.push({before: health, after: camp7.site(hit, target).Health, state: camp7.site(hit, target).State});
  }
  return shots;
}

// One aimed production arrow from the ranged stand-in at a named survivor (the camp-name fixture-attack, 07-27),
// fired only when that survivor is the ordinary survivor nearest the stand-in and no living defense stands between.
// Its spacing and its receipt are those of every arrow of the stand-in (`bowReady`, `bowRequest`).
async function aimedAttack(state, peer, survivorId) {
  await bowReady(state, peer);
  const before = await run.committed(peer, row => !!actor(row, survivorId), 'survivor before the aimed arrow');
  const ranged = actor(before.input, 'fixture.camp.ranged');
  const distance = entry => Math.abs(entry.X - ranged.X);
  const nearest = ranged && living(before.input).filter(entry => !entry.Id.startsWith('fixture.'))
    .sort((a, b) => distance(a) - distance(b))[0];
  if (!ranged || nearest?.Id !== survivorId) throw new Error('CAMP_PRECONDITION nearest survivor ' + survivorId);
  if (defenseBetween(before.input, ranged.X, actor(before.input, survivorId).X)) {
    throw new Error('CAMP_PRECONDITION a living defense between the stand-in and ' + survivorId);
  }
  await bowRequest(state, peer, {action: 'fixture-attack', Target: 'fixture.camp.ranged', Survivor: survivorId}, before);
  return before;
}

// Every aimed request of the danger session was Accepted (repair-9 WR-01): a refusal recorded in `aimed` fails.
function allAimedAccepted(aimed) {
  const refused = (aimed ?? []).filter(entry => entry.status !== 'Accepted');
  if (!aimed?.length || refused.length) {
    throw new Error('CAMP_AIMED_REFUSED aimed requests not all Accepted: ' + JSON.stringify(refused));
  }
  return aimed;
}

// Aimed arrows at the controlled survivor until it falls, twelve at most. The loop ends on the row its own wait
// returned. The newest draw (`run.last`) can still be the one before the death, because the wait reads the frame
// records and a frame's draw record follows it. In the 261219-m5e rendered run one more aimed request was sent after
// the death and waited for a survivor who no longer lived. A hit that leaves no health is not a next hit: the wait
// goes on to the spectator view.
async function shootUntilFallen(state, peer, survivorId) {
  let fallen = run.last(peer).input.spectator?.Visible === true;
  for (let count = 0; count < 12 && !fallen; count++) {
    const shotAt = await aimedAttack(state, peer, survivorId);
    const struck = await nearUntil(state, peer, row => row.spectator?.Visible === true
      || (row.hud?.Health > 0 && row.hud.Health < shotAt.input.hud.Health), 'the next hit', 15_000);
    fallen = struck.spectator?.Visible === true;
  }
}

// ---------------------------------------------------------------------------------------------------------------
// Case 2: People (D-06 to D-09, D-22, UIC-01, UIC-13, UIC-17).

const groupKeys = ['unassigned', 'gatherer', 'hunter', 'melee-warrior', 'warrior-archer', 'controlled'];
const groupCopy = key => key === 'unassigned' ? 'camp.role.unassigned' : 'camp.people.group.' + key;
const roleIds = ['unassigned', 'gatherer', 'hunter', 'melee-warrior', 'warrior-archer'];

// D-09: the fixed People header equals the camp scope header and the carried money.
function peopleHeader(row, draw, price) {
  const camp = header(row);
  if (!camp) return null;
  const texts = {RecruitButton: run.copy('camp.people.recruit', {price}),
    FiresideCount: run.copy('camp.people.fireside', {count: camp.Fireside, limit: camp.FiresideLimit}),
    PopulationCount: run.copy('camp.people.population', {population: camp.Population, cap: camp.PopulationCap}),
    CarriedMoney: run.copy('camp.people.money', {money: camp7.money(row)})};
  const shown = Object.fromEntries(Object.keys(texts).map(name => [name, content(draw, name)]));
  if (Object.entries(texts).some(([name, text]) => shown[name]?.text !== text || shown[name].clipped !== false)) {
    return null;
  }
  return headerRects(draw);
}

// The People header controls in flow order. ApplyHeader lays them out left to right with FoundationCampLayout.Flow,
// each at the minimum width of its text.
const headerNames = ['RecruitButton', 'FiresideCount', 'PopulationCount', 'CarriedMoney'];

// The rects and texts of the People header controls, whatever their texts.
function headerRects(draw) {
  const shown = headerNames.map(name => content(draw, name));
  return shown.some(entry => !entry) ? null
    : Object.fromEntries(headerNames.map((name, index) => [name, {...edges(shown[index]), text: shown[index].text}]));
}

// D-09, UIC-17: the People header keeps its layout while recruits join and the roster scrolls. Repair-18 review
// (evidence limit): the header controls are sized to their texts, so a money, fireside or population change alone
// changes widths. In 07-31 Run 5, CarriedMoney drew 576-721 for "Your money 200" but 576-720 for 113 and 576-699 for
// 0, and draw 1 135's "Fireside 7 / 12" moved the two captions after it 11 px right. The layout is kept when every
// control keeps its top and bottom, the first keeps its left, each later one starts the same gap after the previous one
// ends as in `fixed` (so the controls keep their order and never overlap), and a control whose text is unchanged
// keeps its width. Only a control whose text changed may change its width.
function headerKept(now, fixed) {
  return !!now && !!fixed && headerNames.every((name, index) => {
    const box = now[name], was = fixed[name];
    if (!box || !was || !near(box.top, was.top) || !near(box.bottom, was.bottom) || box.right <= box.left) return false;
    if (box.text === was.text && !near(box.right - box.left, was.right - was.left)) return false;
    if (index === 0) return near(box.left, was.left);
    const before = now[headerNames[index - 1]], wasBefore = fixed[headerNames[index - 1]];
    return near(box.left - before.right, was.left - wasBefore.right);
  });
}

// UA-8: the six group headings in order, each counting its People rows; the controlled survivor only in its group.
function groupsMatch(row, draw) {
  const headings = groupKeys.map(name => content(draw, 'Roster/RosterRows/Group_' + name));
  if (headings.some(entry => !entry) || headings.some((entry, index) => index > 0 && entry.y <= headings[index - 1].y)) {
    return false;
  }
  const people = world(row).People;
  const count = name => name === 'controlled' ? people.filter(entry => entry.ControllerSlot).length
    : people.filter(entry => !entry.ControllerSlot && entry.Role === name).length;
  const controlled = people.filter(entry => entry.ControllerSlot).map(entry => content(draw,
    'Roster/RosterRows/Survivor_' + entry.Id));
  return groupKeys.every((name, index) => headings[index].text === run.copy('camp.people.group-heading',
    {group: run.copy(groupCopy(name)), count: count(name)})) && controlled.every(entry => entry && entry.y > headings[5].y);
}

// A roster row is a Button with no text of its own: its name and activity are two child labels (07-31 Run 4 F51:
// `Survivor_survivor-09` drew text "" and tooltip "Survivor 9", its `@Label@963` "Survivor 9"). True when the row of
// `id` is drawn with a direct child label that reads exactly `name` ("Survivor 1" is not "Survivor 10").
function rosterNamed(draw, id, name) {
  const rowPath = campContent + 'Roster/RosterRows/Survivor_' + id;
  return !!found(draw, rowPath) && visible(draw).some(entry => nodePath.posix.dirname(entry.path) === rowPath
    && entry.text === name);
}

const jobButtons = draw => roleIds.map(role => content(draw, 'Detail/DetailBody/Job_' + role));

async function peopleCase(state) {
  const peer = at(state), start = started(state);
  const first = await run.enter(state, peer, 'camp-works');
  const rules = rulesOf(state);
  const rows = record(state, peer, first.input);
  const price = camp7.recruitPrice(rules);
  await openCamp(state, peer);
  await equipBag(state, peer);
  const withdrawn = await withdrawMoney(state, peer, 2);
  const bows = await stashCount(state, peer, 'IT-07');
  const opened = await selectTab(state, peer, 'People');
  const headerShot = await shot(state, peer, 'people-header', (row, draw) => !!peopleHeader(row, draw, price)
    && groupsMatch(row, draw), opened.drawFrame - 1);
  const fixedHeader = peopleHeader(headerShot.draw.input, headerShot.draw, price);

  // The controlled survivor: every job visible with its price, disabled with the controlled reason (D-08, UIC-13).
  const controlled = headerShot.draw.input.survivors.control;
  const slot = camp7.person(headerShot.draw.input, controlled).ControllerSlot;
  await selectRow(state, peer, controlled);
  const blockedControlled = await run.after(peer, draw => jobButtons(draw).every(entry => entry?.disabled === true
    && entry.clipped === false) && content(draw, 'Detail/DetailBody/JobReason')?.text
    === run.copy('camp.people.job-blocked.controlled', {slot}), 'controlled survivor jobs disabled with the reason');
  const jobPrices = Object.fromEntries(roleIds.map(role => [role, camp7.rolePrice(rules, role)]));
  assert(jobButtons(blockedControlled).every((entry, index) => entry.text.includes(String(jobPrices[roleIds[index]]))
    || entry.text.includes(run.copy('camp.role.' + roleIds[index]))), 'every job shows its price or current job');

  // Recruits until the fireside is full (D-06, D-07, D-22).
  const recruits = [];
  const recruitPictures = [];
  for (let count = 0; count < 16; count++) {
    const before = run.last(peer);
    const button = content(before, 'RecruitButton');
    if (!button || button.disabled) break;
    if (camp7.money(before.input) < price) {
      await topUp(state, peer, price, 'People');
      continue;
    }
    const population = header(before.input).Population;
    await activate(state, peer, campContent + 'RecruitButton');
    const done = await run.committed(peer, row => header(row)?.Population === population + 1, 'recruit committed',
      before.drawFrame);
    const events = eventsSince(rows(), before.input.frame);
    assert.deepEqual(events.map(event => event.Kind).sort(), ['Payment', 'Recruited'], 'one Payment, one Recruited');
    assert.equal(camp7.money(before.input) - camp7.money(done.input), price, 'carried money falls by the price');
    const recruited = events.find(event => event.Kind === 'Recruited');
    const newcomer = camp7.person(done.input, recruited.Subject);
    assert.equal(newcomer.Role, 'unassigned');
    const listed = draw => rosterNamed(draw, newcomer.Id, survivorName(newcomer));
    recruitPictures.push(await shot(state, peer, 'people-recruit-' + recruits.length + '-highlight', (row, draw) =>
      listed(draw) && world(row).Elapsed < recruited.At + 2000, done.drawFrame - 1));
    recruitPictures.push(await shot(state, peer, 'people-recruit-' + recruits.length + '-settled', (row, draw) =>
      listed(draw) && world(row).Elapsed >= recruited.At + 2000));
    recruits.push({id: newcomer.Id, name: survivorName(newcomer), events});
    assert(headerKept(headerRects(run.last(peer)), fixedHeader), 'the header keeps its layout');
  }
  const full = await run.after(peer, draw => content(draw, 'RecruitButton')?.disabled === true
    && content(draw, 'RecruitReason')?.text === run.copy('camp.people.recruit-blocked.fireside',
      {count: header(draw.input).Fireside, limit: header(draw.input).FiresideLimit}), 'fireside full blocks recruits');
  assert.equal(eventsSince(rows(), full.input.frame, 'Payment').length, 0, 'no Payment while the fireside is full');
  const grouped = await run.after(peer, draw => groupsMatch(draw.input, draw), 'six groups with their counts');

  // One hunter more than the stash has bows and a gatherer, in ordinal order, each at the main building (D-25) and charged once.
  const crew = bows.total + 2;
  const workers = unassigned(grouped.input).slice(0, crew);
  if (workers.length < crew) throw new Error('CAMP_PRECONDITION ' + crew + ' unassigned survivors');
  const jobs = [];
  for (const [index, worker] of workers.entries()) {
    const role = index <= bows.total ? 'hunter' : 'gatherer';
    await nearUntil(state, peer, row => camp7.person(row, worker.Id)?.AtMainBuilding === true
      && camp7.eligibility(row, 'camp-role', worker.Id + '/' + role)?.Status === 'Accepted', worker.Id + ' at the fire');
    await topUp(state, peer, jobPrices[role], 'People');
    await selectRow(state, peer, worker.Id);
    await cuesReady(state, peer, rows, ['JobAssigned', 'Payment'], worker.Id + ' job');
    const before = run.last(peer);
    await activate(state, peer, campContent + 'Detail/DetailBody/Job_' + role);
    const done = await run.committed(peer, row => camp7.person(row, worker.Id)?.Role === role, worker.Id + ' is a '
      + role, before.drawFrame);
    const events = eventsSince(rows(), before.input.frame);
    assert.deepEqual(events.map(event => event.Kind).sort(), ['JobAssigned', 'Payment'], 'one JobAssigned, one Payment');
    assert.equal(camp7.money(before.input) - camp7.money(done.input), jobPrices[role], role + ' price charged once');
    jobs.push({id: worker.Id, role, events});
  }
  const hunters = jobs.filter(entry => entry.role === 'hunter').map(entry => entry.id);
  const startBows = world(first.input).Actors.flatMap(entry => entry.Equipment ?? [])
    .filter(entry => entry.DefinitionId === 'IT-07').length;
  const waiting = await nearUntil(state, peer, row => hunters.some(id => camp7.person(row, id)?.Activity
    === 'WaitingForEquipment'), 'one hunter waits for equipment', 180_000);
  const waiter = hunters.find(id => camp7.person(waiting, id).Activity === 'WaitingForEquipment');
  const allBows = row => world(row).Actors.flatMap(entry => entry.Equipment ?? [])
    .filter(entry => entry.DefinitionId === 'IT-07').length;
  assert.equal(bows.total, rules.run.initialStash.find(entry => entry.item === 'IT-07').quantity, 'the starting bows');
  assert(allBows(waiting) <= startBows + bows.total, 'no bow is created');
  await selectRow(state, peer, waiter);
  const waitText = run.copy('camp.people.waiting-detail', {requirement: run.copy('camp.people.requirement-item.bow')});
  const waitingDraw = await run.after(peer, draw => visible(draw).some(entry => entry.text === waitText),
    'the waiting hunter shows its bow requirement');

  // An away hunter: jobs disabled with the away reason, enabled without reselection once it is back (D-08).
  const away = await nearUntil(state, peer, row => hunters.some(id => id !== waiter
    && camp7.person(row, id)?.AtMainBuilding === false), 'a hunter away', 180_000);
  const awayId = hunters.find(id => id !== waiter && camp7.person(away, id).AtMainBuilding === false);
  await selectRow(state, peer, awayId);
  const awayReason = run.copy('camp.people.job-blocked.away', {name: survivorName(camp7.person(away, awayId))});
  const blockedAway = await run.after(peer, draw => draw.input.campWindow?.Selected === awayId
    && content(draw, 'Detail/DetailBody/JobReason')?.text === awayReason
    && jobButtons(draw).every(entry => entry?.disabled === true), 'away hunter jobs disabled');
  const back = await nearUntil(state, peer, row => camp7.person(row, awayId)?.AtMainBuilding === true
    && row.campWindow?.Selected === awayId, awayId + ' returns', 300_000);
  const enabled = await run.after(peer, draw => draw.input.campWindow?.Selected === awayId
    && content(draw, 'Detail/DetailBody/Job_gatherer')?.disabled === false, 'jobs enabled without reselection',
  blockedAway.drawFrame);

  // Charges and sounds: every Payment, Recruited and JobAssigned event has one AU-16 or AU-17 entry.
  const committed = eventsSince(rows(), first.input.frame).filter(event => ['Payment', 'Recruited', 'JobAssigned']
    .includes(event.Kind));
  const cues = oneCuePerEvent(rows(), committed);
  const roster = await rosterScroll(state, peer, fixedHeader);
  const final = await shot(state, peer, 'people-roles', (row, draw) => groupsMatch(row, draw));
  // D-38: Tab and Shift+Tab both wrap inside the camp window (repair-16 review repair16R-IN-02).
  const tabs = await tabCycle(state, peer);
  return run.finish(state, 'camp.solo.people', [peer], start, {withdrawn, bows, header: fixedHeader, controlled,
    slot, recruits, full: full.drawFrame, jobs, waiter, waiting: waitingDraw.drawFrame, awayId,
    away: blockedAway.drawFrame, back: back.frame, enabled: enabled.drawFrame, cues, roster, tabs, steps: state.steps},
  [headerShot, ...recruitPictures, final]);
}

// The survivor rows of the drawn roster in tree order. FoundationDrawObserver walks the tree with a Stack, so its draw
// record lists siblings in reverse tree order (07-31 Run 5 draw 361: Survivor_survivor-01 at y 1 068 first,
// Survivor_survivor-08 at y 304 last; repair-17 review repair17R-WR-01). RosterRows is a VBoxContainer, which lays its
// children out top to bottom in tree order, so the rows are ordered by their rect tops instead of their draw position.
const rosterRow = /\/Roster\/RosterRows\/Survivor_[^/]+$/;
const rosterOrder = draw => visible(draw).filter(entry => rosterRow.test(entry.path))
  .sort((a, b) => edges(a).top - edges(b).top);

// UIC-17: when a roster row is not wholly drawn, Tab walks the roster from its first row to its last. Each press moves
// the focus to the next row in tree order, the roster scrolls until that row is wholly drawn within the tab content at
// y 112-592 (spec 17.6), and the header keeps its layout (headerKept) and the detail its left; a
// roster whose rows are all wholly drawn fits.
// Repair-17 review repair17R-WR-01: the walk starts on the first row in tree order (rosterOrder), brought into view
// and clicked at its drawn centre through selectRow (F46: never the centre of a rect that does not draw), and presses
// Tab once per remaining row. It therefore ends on the last row and never runs on to the job buttons. A press that
// puts the focus anywhere but the next row fails at once with CAMP_FOCUS, and a roster that does not follow the focus
// ends the wait with RENDERED_DEADLINE naming the row. The walk ends with the focus on the last row, where tabCycle
// starts.
async function rosterScroll(state, peer, fixedHeader) {
  const rows = rosterOrder(run.last(peer));
  if (rows.every(wholeDrawn)) return {fits: true};
  const settled = (path, label, from) => run.after(peer, later => found(later, path)?.focused === true
    && wholeDrawn(found(later, path)), label, from);
  const first = rows[0].path;
  const selected = await selectRow(state, peer, first.split('/Survivor_').pop());
  let current = await settled(first, 'the first roster row ' + first + ' focused and wholly drawn',
    selected.drawFrame - 1);
  const name = content(current, 'Detail/DetailBody/DetailName');
  if (!name) throw new Error('CAMP_PRECONDITION the detail of ' + first + ' before the roster walk');
  const detail = edges(name);
  const judge = (shown, path) => {
    const box = edges(found(shown, path));
    assert(box.top >= CampContentRect.top - slack && box.bottom <= CampContentRect.bottom + slack,
      'focused row inside the roster: ' + path);
    assert(headerKept(headerRects(shown), fixedHeader), 'header layout unchanged while scrolling');
    const now = content(shown, 'Detail/DetailBody/DetailName');
    assert(!now || near(edges(now).left, detail.left), 'detail rect unchanged while scrolling');
  };
  judge(current, first);
  const checked = [first];
  for (const row of rows.slice(1)) {
    const from = focusOf(current);
    const moved = await tabMove(state, peer, current, 'Tab moves roster focus to ' + row.path);
    const next = focusOf(moved);
    if (next !== row.path) {
      throw new Error('CAMP_FOCUS Tab from ' + from + ' went to ' + next + ', not the next roster row ' + row.path
        + ' (UIC-17, draw ' + moved.drawFrame + ')');
    }
    current = await settled(row.path, 'the roster follows the focus to ' + row.path, moved.drawFrame - 1);
    judge(current, row.path);
    checked.push(row.path);
  }
  return {fits: false, checked, last: current.drawFrame};
}

// ---------------------------------------------------------------------------------------------------------------
// Case 3: Food sales (D-10, D-11, UIC-02, UIC-08, UIC-20).

// The quote agrees with the camp scope: stock, quantity in the field and the model, unit price, total and the
// resulting stash money.
function quoteMatches(row, draw, food, prices) {
  const camp = header(row);
  const stock = camp7.foodStock(row, food);
  const quantity = row.campWindow?.Quantity;
  if (!camp || row.campWindow?.Food !== food || !Number.isSafeInteger(quantity) || stock === undefined) return false;
  const field = content(draw, 'QuantityField');
  return field?.text === String(quantity) && content(draw, 'InStash')?.text === run.copy('camp.food.in-stash',
    {count: stock}) && content(draw, 'UnitPrice')?.text === run.copy('camp.food.unit-price', {price: prices[food]})
    && content(draw, 'Proceeds')?.text === run.copy('camp.food.proceeds', {proceeds: quantity * prices[food]})
    && content(draw, 'StashAfter')?.text === run.copy('camp.food.after', {result: camp.StashMoney
      + quantity * prices[food]});
}

async function quantityStep(state, peer, control, expected, food, prices) {
  const before = run.last(peer);
  await activate(state, peer, campContent + control);
  return run.after(peer, draw => draw.input.campWindow?.Quantity === expected
    && quoteMatches(draw.input, draw, food, prices), control + ' to ' + expected, before.drawFrame);
}

// CampAudioLedger leaves out a repeat of a route within that route's cooldown of game time. Two sales 98 ms apart gave
// one cue entry (261222-i0x window run), and so did two jobs 79 ms apart. A sale and a job therefore wait until the
// cooldown has passed since every earlier event of their routes. The next one is committed no earlier than the game
// time already shown.
const cueSpaced = (row, events, cooldown) => events.every(event => elapsedOf(row) - event.At >= cooldown);

// Waits until a new event of each of `kinds` gets its own cue entry. `rows` returns the record so far.
async function cuesReady(state, peer, rows, kinds, label) {
  const earlier = kinds.flatMap(kind => eventsSince(rows(), 0, kind));
  const cooldown = Math.max(...kinds.map(kind => routeCooldownMs(state.root, eventRoute[kind])));
  return run.after(peer, draw => cueSpaced(draw.input, earlier, cooldown), label + ' after the cue cooldown');
}

async function sell(state, peer, rows, food, prices) {
  const earlier = eventsSince(rows(), 0, 'SaleProceeds'), cooldown = routeCooldownMs(state.root, Route.proceeds);
  const quoted = await run.after(peer, draw => quoteMatches(draw.input, draw, food, prices)
    && content(draw, 'SellButton')?.disabled === false && cueSpaced(draw.input, earlier, cooldown), food + ' quoted');
  const quantity = quoted.input.campWindow.Quantity;
  const stock = camp7.foodStock(quoted.input, food);
  await activate(state, peer, campContent + 'SellButton');
  const sold = await run.committed(peer, row => row.campWindow?.Feedback === 'camp.food.sold'
    && camp7.foodStock(row, food) === stock - quantity, food + ' sold', quoted.drawFrame);
  assert.equal(header(sold.input).StashMoney, header(quoted.input).StashMoney + quantity * prices[food], 'proceeds');
  assert.equal(camp7.money(sold.input), camp7.money(quoted.input), 'carried money unchanged (ECON-02)');
  const proceeds = eventsSince(rows(), quoted.input.frame, 'SaleProceeds');
  assert.equal(proceeds.length, 1, 'one SaleProceeds');
  return {food, quantity, stock: [stock, stock - quantity], stashMoney: [header(quoted.input).StashMoney,
    header(sold.input).StashMoney], proceeds, cues: oneCuePerEvent(rows(), proceeds)};
}

async function salesCase(state) {
  const peer = at(state), start = started(state);
  const first = await run.enter(state, peer, 'camp');
  const rules = rulesOf(state);
  const prices = Object.fromEntries(rules.food.food.map(entry => [entry.itemRef, entry.salePrice]));
  const rows = record(state, peer, first.input);
  await openCamp(state, peer);
  await selectTab(state, peer, 'Food');
  await activate(state, peer, campContent + 'Food_IT-08');
  const chosen = await run.after(peer, draw => quoteMatches(draw.input, draw, 'IT-08', prices),
    'IT-08 selected and quoted');
  const one = chosen.input.campWindow.Quantity;
  // The lowest boundary: a quantity of 1 enables Sell (UIC-20).
  const lowest = await shot(state, peer, 'sales-quote', (row, draw) => quoteMatches(row, draw, 'IT-08', prices)
    && (row.campWindow.Quantity !== 1 || content(draw, 'SellButton')?.disabled === false), chosen.drawFrame - 1);
  const steps = [await quantityStep(state, peer, 'QuantityIncrease', one + 1, 'IT-08', prices),
    await quantityStep(state, peer, 'QuantityIncrease', one + 2, 'IT-08', prices),
    await quantityStep(state, peer, 'QuantityDecrease', one + 1, 'IT-08', prices)].map(draw => draw.drawFrame);

  // Typed digits stay in QuantityField and add no runAction (D-10).
  await activate(state, peer, campContent + 'QuantityField');
  const typedFrom = run.last(peer);
  await typeText(state, peer, '3');
  const typed = await run.after(peer, draw => draw.input.campWindow?.Quantity === 3
    && content(draw, 'QuantityField')?.focused === true && quoteMatches(draw.input, draw, 'IT-08', prices),
  'typed 3 stays in the field', typedFrom.drawFrame);
  assert.equal(typed.input.runAction?.sequence, typedFrom.input.runAction?.sequence, 'typing adds no runAction');

  // Invalid entries show the range and disable Sell; Escape restores the last valid value (UIC-08).
  const stock = camp7.foodStock(typed.input, 'IT-08');
  const invalidText = run.copy('camp.food.invalid', {count: stock});
  const invalid = [];
  for (const text of ['0', String(stock + 1)]) {
    const before = run.last(peer);
    await typeText(state, peer, text);
    invalid.push((await run.after(peer, draw => content(draw, 'QuantityField')?.text === text
      && visible(draw).some(entry => entry.text === invalidText) && content(draw, 'SellButton')?.disabled === true,
    'invalid ' + text, before.drawFrame)).drawFrame);
  }
  const escapeFrom = run.last(peer);
  await run.tap(state, peer, key.escape);
  const restored = await run.after(peer, draw => content(draw, 'QuantityField')?.text === '3'
    && content(draw, 'QuantityField').focused === false && draw.input.campWindow?.Open === true,
  'Escape restores the last valid quantity and releases focus', escapeFrom.drawFrame);

  // Max reaches the stock boundary with Sell enabled, then each sale (UIC-20, ECON-02).
  await quantityStep(state, peer, 'QuantityMax', stock, 'IT-08', prices);
  const sales = [await sell(state, peer, rows, 'IT-08', prices)];
  const pictures = [lowest];
  pictures.push(await shot(state, peer, 'sales-sold', row => row.campWindow?.Feedback === 'camp.food.sold'));
  for (const food of ['IT-09', 'IT-10', 'IT-08']) {
    const before = run.last(peer);
    await activate(state, peer, campContent + 'Food_' + food);
    const chosenFood = await run.committed(peer, row => row.campWindow?.Food === food, food + ' selected',
      before.drawFrame);
    const left = camp7.foodStock(chosenFood.input, food);
    if (left > 0) {
      await quantityStep(state, peer, 'QuantityMax', left, food, prices);
      sales.push(await sell(state, peer, rows, food, prices));
    }
  }
  const empty = await shot(state, peer, 'sales-empty', (row, draw) => header(row)?.Foods?.length > 0
    && header(row).Foods.every(entry => entry.Stock === 0)
    && content(draw, 'FoodEmptyHeading')?.text === run.copy('camp.food.empty.heading')
    && content(draw, 'FoodEmptyBody')?.text === run.copy('camp.food.empty.body')
    && ['SellButton', 'QuantityDecrease', 'QuantityIncrease', 'QuantityMax'].every(name => !content(draw, name)
      || content(draw, name).disabled === true));
  pictures.push(empty);
  return run.finish(state, 'camp.solo.sales', [peer], start, {prices, quantities: steps, typed: typed.drawFrame,
    invalid, restored: restored.drawFrame, sales, empty: {camp: header(empty.draw.input),
      window: empty.draw.input.campWindow}, boundary: {one, sellAtOne: lowest.draw.input.campWindow.Quantity === 1},
    steps: state.steps}, pictures);
}

// ---------------------------------------------------------------------------------------------------------------
// Case 4: site panels, selector, clearing and construction (D-12, D-15, D-18, UA-4, UA-6, UIC-03, UIC-16, UIC-19).

const cueVisible = (row, key) => !!row.campWorldCues?.Visible?.includes(key);
const workRange = 20_000;

// A repair shows as the site's Work cue (UA-13 keys every work bar `Work:<site>`) whose drawn label is the repair line,
// not as a cue kind of its own.
const repairCue = (row, draw, site) => cueVisible(row, 'Work:' + site) && visible(draw).some(entry => entry.path
  .endsWith('CampCues/Cue_Work_' + site.replace(/[:.]/g, '_') + '/Label') && entry.text === run.copy('camp.cue.repair'));

// Walks until `until` holds on the committed row (reach lists), closing panels first.
const walkUntil = (state, peer, x, until) => walkTo(state, peer, x, 0, until);

async function sitesCase(state) {
  const peer = at(state), start = started(state);
  const first = await run.enter(state, peer, 'camp-works');
  const rules = rulesOf(state);
  const rows = record(state, peer, first.input);
  const [tower, wall, wall2, clearing] = ['left.tower.1', 'left.wall.1', 'left.wall.2', 'left.clearing.1'];
  const tier = camp7.tierOf(rules, 'wall-1');
  const frameHealth = rules.structures.construction.unfinishedHealthFraction * tier.maximumHealth;
  const clearPrice = rules.structures.clearingPrices[0].price;
  await openCamp(state, peer);
  const withdrawn = await withdrawMoney(state, peer, 2);
  const stashBefore = await stashCount(state, peer, 'IT-01');
  await run.tap(state, peer, key.inventory);
  await run.committed(peer, row => row.campWindow?.Open !== true, 'I closes the camp window');

  // 1. Only the tower in reach: the site hint, the panel and Escape.
  const onlyTower = row => JSON.stringify(row.campWindow?.Reach ?? []) === JSON.stringify([tower]);
  await walkUntil(state, peer, siteX(first.input, tower), onlyTower);
  const hintDraw = await run.after(peer, draw => onlyTower(draw.input) && !!found(draw, 'Hint'), 'site hint shown');
  const towerPanel = await openSite(state, peer, tower);
  const towerTitle = siteControl(towerPanel, 'SiteTitle').text;
  assert(hintFits(hintDraw, run.copy('camp.hint.site', {site: towerTitle})), 'site hint within 97 px');
  const panelShot = await shot(state, peer, 'sites-panel', (row, draw) => row.campWindow?.Site === tower
    && panelRules(draw), towerPanel.drawFrame - 1);
  await escapeSite(state, peer, ['close site panel']);

  // 2. Both left.tower.1 and left.wall.1 in reach: the selector lists exactly the two and a choice changes the title.
  const both = row => [tower, wall].every(id => row.campWindow?.Reach?.includes(id));
  await walkUntil(state, peer, siteX(first.input, wall), both);
  const reachBoth = run.last(peer).input.campWindow.Reach;
  assert.deepEqual([...reachBoth].sort(), [wall, tower].sort(), 'exactly the two sites in reach');
  // E opens the nearest site; the choice is left.wall.1, or left.tower.1 when E already opened the wall (07-27
  // deviation 6), so the choice always changes the title.
  const pressed = run.last(peer);
  await run.tap(state, peer, key.interact);
  const opened = await run.after(peer, draw => !!draw.input.campWindow?.Site && !!siteControl(draw, 'SiteTitle'),
    'E opens the nearest site', pressed.drawFrame);
  const other = opened.input.campWindow.Site === wall ? tower : wall;
  const listed = await siteList(state, peer, true);
  const choices = visible(listed).filter(entry => /\/SiteChoices\/Rows\/SiteChoice_[^/]+$/.test(entry.path));
  assert.deepEqual(choices.map(entry => entry.path.split('SiteChoice_')[1]).sort(), [nodeName(tower), nodeName(wall)]
    .sort(), 'the selector lists exactly the two sites');
  await activate(state, peer, sitePanels + 'SiteChoices/Rows/SiteChoice_' + nodeName(other));
  const chosen = await run.after(peer, draw => draw.input.campWindow?.Site === other
    && siteControl(draw, 'SiteTitle')?.text !== siteControl(opened, 'SiteTitle')?.text, 'the choice changes the title',
  listed.drawFrame);
  await siteList(state, peer, true);
  const selector = await escapeSite(state, peer, ['close site list', 'close site panel']);

  // 3. left.wall.2 is blocked by trees before the clearing (BUILD-01).
  await walkUntil(state, peer, siteX(first.input, wall2), row => row.campWindow?.Reach?.includes(wall2));
  const blocked = await openSite(state, peer, wall2);
  const treesNote = run.copy('camp.blocked.trees');
  const blockedDraw = await run.after(peer, draw => siteControl(draw, 'Order_camp-build')?.disabled === true
    && visible(draw).some(entry => entry.path.startsWith('SitePanel/') && entry.text === treesNote),
  'the build is blocked by trees', blocked.drawFrame - 1);
  await escapeSite(state, peer, ['close site panel']);

  // 4. The clearing: one Payment of 15, Clearing workers, campArt marked to cleared, no new stash definition.
  await walkUntil(state, peer, siteX(first.input, clearing), row => row.campWindow?.Reach?.includes(clearing));
  await openSite(state, peer, clearing);
  const clear = await order(state, peer, sitePanels + 'SiteBody/SiteColumn/Order_camp-clear', 'clearing order');
  assert.equal(clear.charged, clearPrice, 'clearing price');
  await escapeSite(state, peer, ['close site panel']);
  const standing = actor(run.last(peer).input).X;
  const cleared = await nearUntil(state, peer, row => camp7.site(row, clearing)?.State === 'Completed',
    clearing + ' cleared', 300_000);
  assert(Math.abs(actor(cleared).X - standing) <= 1000, 'the player stayed within 20 u of the clearing');
  const stumps = await nearUntil(state, peer, row => (row.campArt ?? []).includes(clearing + ':cleared-stump'),
    'the cleared stumps are drawn', 30_000);
  const clearRows = rows().filter(row => row.frame >= clear.before.input.frame && row.frame <= stumps.frame);
  assert(clearRows.some(row => row.campArt.includes(clearing + ':marked-paid')
    || row.campArt.includes(clearing + ':chopping')), 'campArt moves from marked to cleared');
  assert(clearRows.some(row => row.People.some(entry => entry.Activity === 'Clearing' && entry.TargetId === clearing)),
    'Clearing workers');
  assert(world(cleared).Plants.some(entry => entry.Id === 'left.berry.2'), 'left.berry.2 is still listed');
  assert.equal(eventsSince(rows(), clear.before.input.frame, 'Payment').length >= 1, true, 'the clearing payment');
  const clearSpan = pattern => spanCount(rows(), clear.before.input.frame, stumps.frame, pattern);
  const tree = {mark: clearSpan(/tree\.clear\.mark/), chop: clearSpan(/tree\.clear\.chop/),
    fall: clearSpan(/tree\.clear\.fall/)};
  assert(tree.mark === 1 && tree.chop > 0 && tree.fall === 1, 'AU-13 mark once, chop, fall once: '
    + JSON.stringify(tree));

  // 5. left.wall.2 is now enabled and priced.
  await walkUntil(state, peer, siteX(first.input, wall2), row => row.campWindow?.Reach?.includes(wall2));
  const unblocked = await openSite(state, peer, wall2);
  const freed = await run.after(peer, draw => siteControl(draw, 'Order_camp-build')?.disabled === false
    && siteControl(draw, 'Order_camp-build').text.includes(String(camp7.tierOf(rules, 'wall-1').price)),
  'the build is enabled and priced after the clearing', unblocked.drawFrame - 1);
  await escapeSite(state, peer, ['close site panel']);

  // 6. left.wall.1: one Payment of 20, the frame without benefits, waiting and work cues within 20 u only.
  const wallX = siteX(first.input, wall);
  await walkUntil(state, peer, wallX, row => row.campWindow?.Reach?.includes(wall)
    && !row.campWindow.Reach.includes(tower));
  await openSite(state, peer, wall);
  const build = await order(state, peer, sitePanels + 'SiteBody/SiteColumn/Order_camp-build', 'wall order');
  assert.equal(build.charged, tier.price, 'construction price');
  assert.equal(build.feedback, 'camp.success.order');
  const framed = await shot(state, peer, 'sites-frame', (row, draw) => camp7.site(row, wall)?.State === 'Frame'
    && visible(draw).some(entry => entry.path.startsWith('SitePanel/') && entry.text === run.copy('camp.site.frame'))
    && panelRules(draw), build.done.drawFrame - 1);
  assert.deepEqual([camp7.site(framed.draw.input, wall).Health, camp7.site(framed.draw.input, wall).Maximum],
    [frameHealth, tier.maximumHealth], 'Frame 62.5 / 250');
  const bodyFits = await bodyScroll(state, peer);
  await escapeSite(state, peer, ['close site panel']);
  await walkTo(state, peer, wallX + workRange + 2000, 0);
  const far = await settle(peer, run.last(peer), 20, 'drawn more than 20 u east');
  assert(!['Work', 'Waiting'].some(kind => cueVisible(far.input, kind + ':' + wall)), 'no cue beyond 20 u');
  await walkTo(state, peer, wallX + 4000, 1000);
  const completed = await nearUntil(state, peer, row => camp7.site(row, wall)?.State === 'Completed', wall
    + ' completed', 300_000);
  const wallRows = rows().filter(row => row.frame >= build.before.input.frame && row.frame <= completed.frame);
  for (const row of wallRows) {
    const shown = camp7.site({survivors: {World: {Sites: row.Sites}}}, wall);
    const close = Math.abs(row.x - wallX) <= workRange;
    if (cueVisible(row, 'Waiting:' + wall)) assert(close && shown?.Workers === 0, 'Waiting only at 0 workers within 20 u');
    if (cueVisible(row, 'Work:' + wall)) assert(close && shown?.Workers > 0, 'Work only with workers within 20 u');
  }
  assert(wallRows.some(row => cueVisible(row, 'Work:' + wall)), 'the work bar showed');
  const done = await nearUntil(state, peer, row => world(row).CampLeft === wallX, 'border at the wall', 10_000);
  assert.deepEqual([camp7.site(done, wall).Tier, camp7.site(done, wall).Health], [1, tier.maximumHealth]);
  assert.equal(eventsSince(rows(), build.before.input.frame, 'OrderCompleted', wall).length, 1, 'one OrderCompleted');
  const completedShot = await shot(state, peer, 'sites-completed', row => camp7.site(row, wall)?.State === 'Completed'
    && (row.campArt ?? []).includes(wall + ':wall-1'));
  const wallSpan = (to, pattern) => spanCount(rows(), build.before.input.frame, to, pattern);
  const begin = wallSpan(completed.frame, /structure\.begin-complete\.accepted-begin/);
  const complete = wallSpan(Infinity, /wood-complete/);
  const work = wallSpan(completed.frame, /work\.build-repair\.wood-build-repair/);
  assert(begin === 1 && complete === 1 && work > 0, 'AU-14 begin and complete-wood once, AU-12 work plays');
  const stashAfter = await (async () => { await openCamp(state, peer); return stashCount(state, peer, 'IT-01'); })();
  assert.deepEqual(stashAfter.definitions.filter(id => !stashBefore.definitions.includes(id)), [],
    'the clearing adds no stash definition');
  return run.finish(state, 'camp.solo.sites', [peer], start, {withdrawn, towerTitle, reach: reachBoth,
    selector, blocked: blockedDraw.drawFrame, clear: {charged: clear.charged, tree}, unblocked: freed.drawFrame,
    build: {charged: build.charged, feedback: build.feedback}, frame: camp7.site(framed.draw.input, wall), bodyFits,
    completed: camp7.site(done, wall), campLeft: world(done).CampLeft, cues: {begin, complete, work},
    chosen: chosen.drawFrame, steps: state.steps}, [panelShot, framed, completedShot]);
}

// E168, UIC-19: each Escape closes the named layer (site list, then site panel) and never opens the in-run menu.
async function escapeSite(state, peer, steps) {
  const taken = [];
  for (const step of steps) {
    const before = run.last(peer);
    await run.tap(state, peer, key.escape);
    const done = step === 'close site list'
      ? draw => !shownCount(draw, /\/SiteChoices\//) && shownCount(draw, /^SitePanel\//) > 0
      : draw => !shownCount(draw, /^SitePanel\//) && !draw.input.campWindow?.Site;
    const after = await run.after(peer, draw => done(draw) && !draw.input.runMenu?.Open && !found(draw, 'Menu/Start'), 'Escape ' + step,
      before.drawFrame);
    taken.push({step, drawFrame: after.drawFrame});
  }
  return taken;
}

// UIC-18 (07-24 hand-off adjusted): a SiteColumn control ending below y 640 is brought into y 112-640 by Tab focus
// on the panel's order buttons; a body that fits at 1280x720 with TXT-01 text records bodyFits.
// Repair-17 review repair17R-WR-01, same pattern: the draw record lists siblings in reverse tree order, so the last
// entry in draw order is the column's first order button, which already draws inside the panel. The last order is the
// lowest one: SiteColumn is a VBoxContainer that lays its children out top to bottom in tree order.
async function bodyScroll(state, peer) {
  const draw = run.last(peer);
  const column = visible(draw).filter(entry => entry.path.includes('/SiteBody/SiteColumn/'));
  if (!column.some(entry => edges(entry).bottom > SitePanelRect.bottom)) return {bodyFits: true};
  const lastOrder = column.filter(entry => /\/Order_[^/]+$/.test(entry.path))
    .sort((a, b) => edges(a).top - edges(b).top).at(-1);
  if (!lastOrder) throw new Error('CAMP_PRECONDITION the site body overflows without an order button');
  for (let count = 0; count < 16; count++) {
    const before = run.last(peer);
    const shown = found(before, lastOrder.path);
    if (shown && edges(shown).top >= SitePanelRect.top - slack && edges(shown).bottom <= SitePanelRect.bottom + slack
      && shown.focused) return {bodyFits: false, last: lastOrder.path, presses: count};
    await run.tap(state, peer, 9);
    await run.after(peer, later => later.drawFrame > before.drawFrame + 1, 'Tab moves the site panel focus');
  }
  throw new Error('CAMP_PRECONDITION site body scroll ' + lastOrder.path);
}

// ---------------------------------------------------------------------------------------------------------------
// Case 5: paid repair under damage, ruin and rebuild, and the tower archer (D-16, UIC-15, AC-40, BUILD-03 to 07).

// True while the site's repair order is open but nobody works it yet (the workers still walk there). The site's
// present-worker count alone decides it: the game sets a worker's Activity to Repairing on the site as soon as it is
// assigned, while it still walks (07-31 Run 2 frames 6390-6408: Workers 0 with three Repairing survivors walking;
// repair-6 review repair6R-CR-01).
const repairWalking = (row, siteId) => camp7.site(row, siteId)?.Order === 'Repair'
  && !(camp7.site(row, siteId).Workers > 0);

async function repairsCase(state) {
  const peer = at(state), start = started(state);
  const first = await run.enter(state, peer, 'camp-works');
  const rules = rulesOf(state);
  const rows = record(state, peer, first.input);
  const [wall, tower] = ['right.wall.1', 'right.tower.1'];
  const tier = camp7.tierOf(rules, 'wall-1');
  const frameHealth = rules.structures.construction.unfinishedHealthFraction * tier.maximumHealth;
  const damage = camp7.bowDamage(rules);
  const refuge = subunits(rules.survivors.refugeDistanceUnits);
  await openCamp(state, peer);
  const withdrawn = await withdrawMoney(state, peer, 2);
  await run.tap(state, peer, key.inventory);
  const wallX = siteX(first.input, wall);

  // 1. Build right.wall.1.
  await walkUntil(state, peer, wallX, row => row.campWindow?.Reach?.includes(wall) && !row.campWindow.Reach
    .includes(tower));
  await openSite(state, peer, wall);
  const build = await order(state, peer, sitePanels + 'SiteBody/SiteColumn/Order_camp-build', 'wall order');
  await escapeSite(state, peer, ['close site panel']);
  await nearUntil(state, peer, row => camp7.site(row, wall)?.State === 'Completed', wall + ' completed', 300_000);

  // 2. Three arrows with every ordinary survivor (and the player) west of +22 u.
  const west = row => ordinary(row).every(entry => (actor(row, entry.Id)?.X ?? 0) < 22_000);
  await walkTo(state, peer, wallX - 3000, 1000);
  await nearUntil(state, peer, west, 'every ordinary survivor west of +22 u', 60_000);
  const shots = await structureAttack(state, peer, wall, 3);

  // 3. The fixed-fee repair quote, one Payment, a dip from the extra arrow and closure at full health.
  await walkUntil(state, peer, wallX, row => row.campWindow?.Reach?.includes(wall));
  const quote = await openSite(state, peer, wall);
  const fee = camp7.eligibility(quote.input, 'camp-repair', wall)?.Price;
  const quoteDraw = await run.after(peer, draw => {
    const priced = visible(draw).filter(entry => /\/Order_[^/]+$/.test(entry.path) && entry.disabled === false);
    return priced.length === 1 && priced[0].path.endsWith('/Order_camp-repair') && priced[0].text.includes(String(fee))
      && visible(draw).some(entry => entry.text === run.copy('camp.explain.repair'));
  }, 'the repair quote: one fixed fee and no other priced control', quote.drawFrame - 1);
  assert.equal(fee, tier.repairFee, 'fee 10, the scope Price');
  const repair = await order(state, peer, sitePanels + 'SiteBody/SiteColumn/Order_camp-repair', 'repair order');
  assert.equal(repair.charged, fee, 'one Payment of the fee');
  // The extra arrow lands while the workers still walk to the open repair: a repair restores about 30 health a
  // second, so an arrow fired once they work can land after the closure (07-31 Run 2 F36: the dip read 220.6, the
  // repair closed at 250 before the impact and 228 never reached the expected 198.6).
  const unworked = {holds: row => repairWalking(row, wall),
    label: 'the repair of ' + wall + ' is already worked before the extra arrow'};
  if (!unworked.holds(run.last(peer).input)) throw new Error('CAMP_PRECONDITION ' + unworked.label);
  const dip = await structureAttack(state, peer, wall, 1, unworked);
  const working = await nearUntil(state, peer, row => camp7.site(row, wall)?.Workers > 0
    && world(row).People.some(entry => entry.Activity === 'Repairing' && entry.TargetId === wall), 'Repairing workers');
  const repairShot = await shot(state, peer, 'repairs-progress', (row, draw) => {
    const shown = camp7.site(row, wall);
    return shown?.Order === 'Repair' && siteControl(draw, 'WorkLine')?.text === run.copy('camp.work.repair',
      {current: shown.Health, maximum: shown.Maximum}) && repairCue(row, draw, wall);
  });
  assert(camp7.site(working, wall).Workers > 0, 'workers on the repair');
  await escapeSite(state, peer, ['close site panel']);
  const closed = await nearUntil(state, peer, row => !camp7.site(row, wall)?.Order
    && camp7.site(row, wall).Health === tier.maximumHealth, 'repair closed at full health', 180_000);
  const repairRows = rows().filter(row => row.frame >= repair.before.input.frame && row.frame <= closed.frame);
  const health = repairRows.map(row => row.Sites.find(entry => entry.Id === wall)?.Health);
  const fall = health.findIndex((value, index) => index > 0 && value < health[index - 1]);
  assert(fall > 0 && health.slice(fall).some((value, index, list) => index > 0 && value > list[index - 1]),
    'the extra arrow lowers health and later frames raise it');
  assert.equal(eventsSince(rows(), repair.done.input.frame, 'Payment').length, 0, 'no second Payment');
  assert.equal(eventsSince(rows(), repair.before.input.frame, 'OrderCompleted', wall).length, 1, 'one OrderCompleted');

  // 4. Destroyed: the ruin, the border back at the refuge, and the rebuild at its price.
  const arrows = Math.ceil(tier.maximumHealth / damage);
  const ruin = [];
  for (let index = 0; index < arrows && camp7.site(run.last(peer).input, wall)?.State !== 'Destroyed'; index++) {
    ruin.push(...await structureAttack(state, peer, wall, 1));
  }
  const destroyed = await nearUntil(state, peer, row => camp7.site(row, wall)?.State === 'Destroyed'
    && world(row).CampRight === refuge, 'the wall is destroyed and the border falls back', 15_000);
  const ruinShot = await shot(state, peer, 'repairs-ruin', row => (row.campArt ?? []).includes(wall + ':wall-1-ruin'));
  await openSite(state, peer, wall);
  const rebuildPrice = camp7.eligibility(run.last(peer).input, 'camp-rebuild', wall)?.Price;
  const rebuild = await order(state, peer, sitePanels + 'SiteBody/SiteColumn/Order_camp-rebuild', 'rebuild order');
  assert.equal(rebuild.charged, rebuildPrice, 'one rebuild Payment at its price');
  await escapeSite(state, peer, ['close site panel']);
  const reframed = await nearUntil(state, peer, row => camp7.site(row, wall)?.State === 'Frame', 'rebuild frame');
  assert.equal(camp7.site(reframed, wall).Health, frameHealth, 'Frame 62.5');
  const rebuilt = await nearUntil(state, peer, row => camp7.site(row, wall)?.State === 'Completed'
    && camp7.site(row, wall).Health === tier.maximumHealth, 'rebuilt at 250', 300_000);

  // 5. The tower archer targets stand-ins, never wildlife.
  await walkUntil(state, peer, siteX(first.input, tower), row => row.campWindow?.Reach?.includes(tower));
  await openSite(state, peer, tower);
  const towerBuild = await order(state, peer, sitePanels + 'SiteBody/SiteColumn/Order_camp-build', 'tower order');
  await escapeSite(state, peer, ['close site panel']);
  const guarded = await nearUntil(state, peer, row => world(row).Guards.some(entry => entry.StructureId === tower
    && entry.TargetId), 'a tower guard has a target', 300_000);
  const guard = world(guarded).Guards.find(entry => entry.StructureId === tower && entry.TargetId);
  assert(guard.TargetId.startsWith('fixture.camp.'), 'the archer targets a stand-in');
  assert(!rows().some(row => row.Guards.some(entry => entry.StructureId === tower && entry.TargetId
    && !entry.TargetId.startsWith('fixture.camp.'))), 'never a Wildlife Id');
  const archer = await shot(state, peer, 'repairs-tower', row => (row.campArt ?? []).some(entry => entry
    .startsWith(guard.Id + ':')));
  return run.finish(state, 'camp.solo.repairs', [peer], start, {withdrawn, build: build.charged, shots, fee,
    quote: quoteDraw.drawFrame, repair: repair.charged, dip, closed: camp7.site(closed, wall), ruin,
    destroyed: {site: camp7.site(destroyed, wall), campRight: world(destroyed).CampRight}, rebuild: rebuild.charged,
    rebuildPrice, rebuilt: camp7.site(rebuilt, wall), tower: towerBuild.charged, guard, steps: state.steps},
  [repairShot, ruinShot, archer]);
}

// ---------------------------------------------------------------------------------------------------------------
// Case 6: Main building tiers and the truthful empty state (D-12, UIC-03, UIC-16, BUILD-04, BUILD-05, BUILD-08,
// B-15 rendered re-verification).

async function mainUpgrade(state, peer, rows, rules, target) {
  await selectTab(state, peer, 'Main');
  const old = camp7.tierOf(rules, 'main-' + (target - 1));
  const next = camp7.tierOf(rules, 'main-' + target);
  const quoted = await run.after(peer, draw => content(draw, 'MainOrder_camp-upgrade')?.disabled === false
    && content(draw, 'MainOrder_camp-upgrade').text.includes(String(next.price))
    && content(draw, 'MainWorkLine')?.text === run.copy('camp.work.none'), 'upgrade block with its price');
  const bought = await order(state, peer, campContent + 'MainOrder_camp-upgrade', 'main upgrade ' + target);
  assert.equal(bought.charged, next.price, 'upgrade price');
  const progress = await run.after(peer, draw => camp7.site(draw.input, 'main')?.Order === 'Upgrade'
    && /^Paid upgrade/.test(content(draw, 'MainWorkLine')?.text ?? '') && camp7.site(draw.input, 'main').Tier
    === target - 1, 'the order line and progress', bought.done.drawFrame - 1);
  await selectTab(state, peer, 'People');
  const during = await run.after(peer, draw => content(draw, 'FiresideCount')?.text === run.copy('camp.people.fireside',
    {count: header(draw.input).Fireside, limit: old.firesideCapacity}), 'old fireside limit during the upgrade');
  const done = await nearUntil(state, peer, row => camp7.site(row, 'main')?.Tier === target
    && header(row)?.FiresideLimit === next.firesideCapacity, 'main tier ' + target, 400_000);
  const after = await run.after(peer, draw => content(draw, 'FiresideCount')?.text === run.copy('camp.people.fireside',
    {count: header(draw.input).Fireside, limit: next.firesideCapacity}), 'new fireside limit after completion');
  const span = rows().filter(row => row.frame >= bought.done.input.frame && row.frame < done.frame);
  assert(span.every(row => row.Sites.find(entry => entry.Id === 'main')?.Tier === target - 1
    && row.Sites.find(entry => entry.Id === 'main').Health <= old.maximumHealth), 'old tier and health hold');
  assert.equal(camp7.site(done, 'main').Health, next.maximumHealth, 'completion restores full health');
  return {quoted: quoted.drawFrame, charged: bought.charged, progress: progress.drawFrame, during: during.drawFrame,
    tier: target, health: camp7.site(done, 'main').Health, limit: header(done).FiresideLimit, after: after.drawFrame,
    from: bought.before.input.frame, to: done.frame};
}

// The damaged tier-3 Main tab's quote: one enabled order block, the repair at the fixed fee with its explanation.
// The upgrade block stays, disabled and unpriced, as `Highest tier reached.` (07-24: a tier-3 camp-upgrade row has a
// null Price and HighestTier). 07-31 Run 4 F52 counted that block as a second priced order. The HighestTier block is
// required, exactly once and disabled (repair-12 review repair12R-WR-02: an empty list of other blocks passed).
function repairQuote(draw, fee) {
  const orders = visible(draw).filter(entry => /\/MainOrder_[^/]+$/.test(entry.path));
  const priced = orders.filter(entry => entry.disabled === false);
  const others = orders.filter(entry => entry.disabled !== false);
  return priced.length === 1 && priced[0].path.endsWith('/MainOrder_camp-repair')
    && priced[0].text.includes(String(fee)) && others.length === 1
    && others[0].path.endsWith('/MainOrder_camp-upgrade') && others[0].disabled === true
    && others[0].text === run.copy('camp.blocked.highest-tier')
    && visible(draw).some(entry => entry.text === run.copy('camp.explain.repair'));
}

// The damaged tier-3 main's repair fee: its camp-repair eligibility row's Price, which must be the fixed main-3 fee.
// A missing row or another Price fails at once with CAMP_REPAIR_PRICE, before any withdrawal (repair-12 review
// repair12R-IN-02: an undefined fee withdrew nothing and surfaced only as RENDERED_DEADLINE solo main-repair).
function repairFee(row, rules) {
  const fee = camp7.eligibility(row, 'camp-repair', 'main')?.Price;
  const fixed = camp7.tierOf(rules, 'main-3').repairFee;
  if (fee === undefined || fee === null) throw new Error('CAMP_REPAIR_PRICE missing camp-repair main row');
  if (fee !== fixed) throw new Error('CAMP_REPAIR_PRICE ' + fee + ' is not the fixed fee ' + fixed);
  return fee;
}

async function mainCase(state) {
  const peer = at(state), start = started(state);
  const first = await run.enter(state, peer, 'camp-works');
  const rules = rulesOf(state);
  const rows = record(state, peer, first.input);
  await openCamp(state, peer);
  await equipBag(state, peer);
  const withdrawn = [await withdrawMoney(state, peer, 2)];
  const peopleBefore = world(run.last(peer).input).People.map(entry => entry.Id);
  const populationBefore = header(run.last(peer).input)?.Population;
  const status = await selectTab(state, peer, 'Main');
  const statusShot = await shot(state, peer, 'main-status', (row, draw) => !!content(draw, 'MainTier')
    && !!content(draw, 'MainHealth') && content(draw, 'MainWorkLine')?.text === run.copy('camp.work.none'),
  status.drawFrame - 1);
  const second = await mainUpgrade(state, peer, rows, rules, 2);
  await selectTab(state, peer, 'Stash');
  withdrawn.push(await withdrawMoney(state, peer, 5));
  const third = await mainUpgrade(state, peer, rows, rules, 3);
  const completes = playsFrom(rows(), second.from).filter(entry => /-complete$/.test(entry));
  assert.deepEqual(completes.map(entry => entry.split('.').at(-1)), ['wood-complete', 'metal-complete'],
    'complete-wood, then complete-metal, once each');
  const tier3 = run.last(peer).input;
  const guards = world(tier3).Guards.filter(entry => entry.StructureId === 'main');
  assert.equal(guards.length, 2, 'two main Guards rows');
  assert.deepEqual(world(tier3).People.map(entry => entry.Id), peopleBefore, 'People Ids unchanged');
  assert.equal(header(tier3).Population, populationBefore, 'Population unchanged');
  await selectTab(state, peer, 'Main');
  const empty = await shot(state, peer, 'main-tier3', (row, draw) => camp7.site(row, 'main')?.Tier === 3
    && content(draw, 'MainOrdersEmpty')?.text === run.copy('camp.orders.none')
    && !visible(draw).some(entry => /\/MainOrder_[^/]+$/.test(entry.path))
    && guards.every(guard => (row.campArt ?? []).some(entry => entry.startsWith(guard.Id + ':'))));
  await closeCamp(state, peer);
  const contact = siteX(tier3, 'main');
  const west = row => ordinary(row).every(entry => (actor(row, entry.Id)?.X ?? 0) < contact - 250);
  await nearUntil(state, peer, west, 'every ordinary survivor west of the main contact', 120_000);
  const hit = await structureAttack(state, peer, 'main', 1);
  await openCamp(state, peer);
  await selectTab(state, peer, 'Main');
  const fee = repairFee(run.last(peer).input, rules);
  // 07-31 Run 4 F52: the upgrades spent the carried money, so the repair block read `Need 400 carried money; you
  // carry 0.` (disabled, no explanation). The fee is carried first, so the quote is the Accepted one.
  withdrawn.push(await topUp(state, peer, fee, 'Main'));
  const repairBlock = await shot(state, peer, 'main-repair', (row, draw) => repairQuote(draw, fee));
  return run.finish(state, 'camp.solo.main', [peer], start, {withdrawn, second, third, completes, guards,
    people: peopleBefore.length, population: populationBefore, hit, fee, steps: state.steps},
  [statusShot, empty, repairBlock]);
}

// ---------------------------------------------------------------------------------------------------------------
// Case 7: nightfall interruption, AU-20 and the produced world art (D-17, UIC-11, E155 rendered, NPC-06).

// D-36: the hunter job commits between `min` and `ms` before nightfall. In Run 2 (job at Elapsed 2 892) the hunter
// left the refuge distance about 7 s after its job (frames, Elapsed 10 012) and made its kill about 15.5 s after it
// (Elapsed 18 452). Its return inside the refuge distance about 32 s after the job is extrapolated from the 3 u/s walk
// to the carcass and back, not observed in Run 2 (a far step carried it away first). Nightfall 20-25 s after the job
// therefore finds it outside with the carcass already shown.
const NightLead = Object.freeze({ms: 25_000, min: 20_000, max: 25_000});

// The world is drawn 2.5 times enlarged (WorldCamera.Zoom), so the 1280 px screen shows 32 u: 16 u each side of the
// controlled survivor the camera follows. A world position counts as in camera view within 15 u of that survivor, one
// unit (40 screen px) inside the screen edge.
const ViewSubunits = 15_000;

// The reach of following: the player starts after an actor that is more than FollowSubunits away and stops within
// FollowNearSubunits of it, so the actor stays well inside the 15 u of ViewSubunits. One wait or walk lasts at most
// the night lead and a margin of real time.
const FollowSubunits = 6000;
const FollowNearSubunits = 3000;
const FollowDeadlineMs = NightLead.max + 15_000;

// Keeps the actor `id` in the picture until the world clock reaches `until`: the player walks after it in real time,
// with no time step. A step moves the actor up to 3 u while the player stands, and the 261219-m5e rendered run lost
// the hunter that way: it carried its carcass 21 u from the player during the evening steps.
async function followUntil(state, peer, id, until) {
  const gap = row => (actor(row, id)?.X ?? actor(row).X) - actor(row).X;
  const over = row => world(row).Elapsed >= until;
  for (;;) {
    const here = await run.committed(peer, row => !!actor(row) && (over(row) || Math.abs(gap(row)) > FollowSubunits),
      'the followed ' + id + ' walks on or the wait ends', 0, FollowDeadlineMs);
    if (over(here.input)) return here;
    const east = gap(here.input) > 0;
    await run.moveUntil(state, peer, east ? key.right : key.left, row => !!actor(row) && (over(row)
      || (east ? gap(row) <= FollowNearSubunits : gap(row) >= -FollowNearSubunits)), 'follow ' + id, FollowDeadlineMs);
  }
}

async function nightCase(state) {
  const peer = at(state), start = started(state);
  const first = await run.enter(state, peer, 'camp');
  const rules = rulesOf(state);
  const rows = record(state, peer, first.input);
  const refuge = subunits(rules.survivors.refugeDistanceUnits);
  await openCamp(state, peer);
  await withdrawMoney(state, peer, 1);
  await selectTab(state, peer, 'People');
  const ready = await nearUntil(state, peer, row => unassigned(row).some(entry => entry.AtMainBuilding),
    'an unassigned survivor at the fire', 60_000);
  const hunter = unassigned(ready).find(entry => entry.AtMainBuilding).Id;
  await selectRow(state, peer, hunter);
  // D-36: the far steps into the evening come before the job, while every ordinary survivor rests at the fire; from
  // the job on, time moves by real time and steps of at most 1 000 ms. The job commits NightLead.ms before nightfall,
  // inside the hunter's first trip beyond the refuge distance (Run 2: out about 7 s after its job; back inside about
  // 32 s after it, extrapolated, not observed).
  const rest = await nearUntil(state, peer, atRest, 'every ordinary survivor rests at the fire', 60_000);
  const ends = world(rest).Clock.PhaseEndsAt;
  if (world(rest).Clock.Night || !Number.isSafeInteger(ends) || ends - world(rest).Elapsed <= NightLead.ms) {
    throw new Error('CAMP_PRECONDITION daylight longer than ' + NightLead.ms + ' ms before the hunter job');
  }
  await restStepTo(state, peer, ends - NightLead.ms, [ends], {reason: 'into the evening at rest'});
  await activate(state, peer, campContent + 'Detail/DetailBody/Job_hunter');
  const assigned = await run.committed(peer, row => camp7.person(row, hunter)?.Role === 'hunter', 'the hunter job');
  const lead = ends - world(assigned.input).Elapsed;
  if (lead < NightLead.min || lead > NightLead.max) {
    throw new Error('CAMP_PRECONDITION the hunter job ' + lead + ' ms before nightfall, outside ' + NightLead.min
      + '..' + NightLead.max);
  }
  await run.tap(state, peer, key.inventory);
  const mainX = siteX(first.input, 'main');
  await walkTo(state, peer, mainX + 40_000, 1000);
  const inView = (row, x) => Math.abs(x - actor(row).X) <= ViewSubunits;
  const untilEdge = () => ends - 1000 - world(run.last(peer).input).Elapsed;
  const kill = await nearUntil(state, peer, row => world(row).Loot.some(entry => entry.Id.startsWith('carcass.')
    && inView(row, entry.X)), 'a carcass in camera view before nightfall', Math.max(0, untilEdge()));
  const carcass = world(kill).Loot.find(entry => entry.Id.startsWith('carcass.')).Id;
  const carcassShot = await shot(state, peer, 'night-carcass', row => (row.campArt ?? []).some(entry =>
    entry.startsWith(carcass + ':')));
  // The hunter fetches the carcass and carries it home while the evening passes. The player walks after it in real
  // time, with no step, until 1 000 ms before nightfall (Pitfall 4, D-36).
  await followUntil(state, peer, hunter, ends - 1000);
  const edge = await run.committed(peer, () => true, 'the last frame before nightfall');
  const hunterX = actor(edge.input, hunter)?.X;
  if (world(edge.input).Clock.Night || world(edge.input).Elapsed >= ends) {
    throw new Error('CAMP_PRECONDITION the last frame before nightfall is already night');
  }
  if (!(Math.abs(hunterX - mainX) > refuge && inView(edge.input, hunterX))) {
    throw new Error('CAMP_PRECONDITION exterior hunter at nightfall');
  }
  // No time step until 3 000 ms after nightfall: real time carries the cue frames, and the cue picture is taken
  // inside its 2 s window.
  const cueShot = await shot(state, peer, 'night-cue', (row, draw) => {
    const labels = visible(draw).filter(entry => entry.path.startsWith('CampCues/'));
    const person = camp7.person(row, hunter);
    return cueVisible(row, 'Nightfall:' + hunter) && labels.length > 0 && labels.every(entry => inside(entry, CueBox)
      && !crosses(edges(entry), ActionRow)) && person?.Activity === 'Retreating' && person.Reason === 'Nightfall';
  }, edge.drawFrame);
  const night = await run.committed(peer, row => world(row).Clock.Night && world(row).Elapsed >= ends + 3000,
    'three seconds of real night time', edge.drawFrame);
  const evening = rows().filter(row => row.frame >= edge.input.frame && row.frame <= night.input.frame);
  const nightfall = eventsSince(rows(), edge.input.frame, 'Nightfall');
  assert.equal(nightfall.length, 1, 'one Nightfall event');
  const nightCues = oneCuePerEvent(rows(), nightfall);
  const interrupted = eventsSince(rows(), edge.input.frame, 'InterruptedNightfall', hunter);
  assert.equal(interrupted.length, 1, 'one InterruptedNightfall for the hunter');
  const span = cueSpan(evening, 'Nightfall', hunter, interrupted[0]);
  const shown = evening.at(-1).campWorldCues?.Shown ?? [];
  assert.equal(shown.length - (rows().find(row => row.frame === edge.input.frame)?.campWorldCues?.Shown ?? []).length,
    1, 'Shown gains exactly one entry');
  const dawn = rows().filter(row => row.frame < edge.input.frame).flatMap(row => row.CampEvents)
    .filter(event => event.Kind === 'Dawn');
  assert.equal(dawn.length, 0, 'the opening dawn commits no Dawn event (07-27 deviation 1)');
  assert.equal(playCount(rows().filter(row => row.frame < edge.input.frame), /warning\.day-night-retaliation-assault/),
    0, 'no AU-20 entry before the first nightfall');
  assert(rows().some(row => row.campArt.some(entry => /:stock-\d+$/.test(entry))), 'plant layers drawn');
  const animals = world(first.input).Wildlife.filter(entry => entry.X > mainX).map(entry => entry.Id);
  assert(rows().some(row => row.campArt.some(entry => animals.some(id => entry.startsWith(id + ':')))),
    'right-zone animals drawn');
  // Nobody has seen the portal yet, so the public world has no row for it: its place comes from the map of the build.
  const portalX = subunits(rules.map.portals.find(entry => entry.id === 'right.portal.1')?.x);
  if (!Number.isFinite(portalX)) throw new Error('CAMP_PRECONDITION right.portal.1');
  const known = row => world(row).Portals.some(entry => entry.Id === 'right.portal.1');
  assert.equal(known(run.last(peer).input), false, 'an unknown portal has no row');
  // East until the portal is in camera view, a few units inside the screen edge.
  await walkTo(state, peer, portalX, ViewSubunits - 3000);
  const portal = await shot(state, peer, 'night-portal', row => known(row)
    && (row.campArt ?? []).includes('right.portal.1:active'));
  const damaged = await damagedAtNight(state, peer);
  return run.finish(state, 'camp.solo.night', [peer], start, {hunter, carcass, ends, lead, hunterX, nightfall,
    nightCues, interrupted, span, dawn: dawn.length, steps: state.steps}, [carcassShot, cueShot, portal, damaged]);
}

// The same portal badly damaged, in the dark: its loop and its stones, after the flash of the hit. The row ends with this
// picture, before the defenders that the hit calls come 2,000 ms later.
async function damagedAtNight(state, peer) {
  // campaign-window.cjs needs this file, so it is loaded here and not at the start.
  const {stageLook, flashOver, drawMark, drawsSince} = require('./campaign-window.cjs');
  const id = 'right.portal.1';
  const portalOf = row => world(row).Portals.find(entry => entry.Id === id);
  const {Health, Maximum} = portalOf(run.last(peer).input);
  const mark = drawMark(peer);
  await run.fixture(state, peer, {action: 'fixture-portal-attack', Target: id, Damage: Health - Math.floor(Maximum * 0.35)});
  await run.committed(peer, row => portalOf(row).Health < Health, 'the hit on ' + id);
  const [hitAt] = drawsSince(peer, mark, draw => portalOf(draw.input).Health < Health
    ? draw.input.survivors.Brief.Elapsed : undefined);
  return shot(state, peer, 'night-portal-damaged', (row, draw) => world(row).Clock.Night
    && flashOver(draw, id, hitAt) === null && stageLook(draw, id) === null
    && row.campaign.Portal.find(entry => entry.Id === id).Stage === 'BadlyDamaged');
}

// ---------------------------------------------------------------------------------------------------------------
// Case 8: the Danger cue, damage under an open window, death and respawn (D-05, D-17, AC-41).

// The danger case's stand for the aimed arrows: at the main building, nearer the ranged stand-in than every other
// ordinary survivor, and with no living defense between the stand-in and the player.
function dangerStand(row) {
  const ranged = actor(row, 'fixture.camp.ranged');
  const me = actor(row);
  if (!ranged || !me || row.campWindow?.AtMainBuilding !== true) return false;
  const others = living(row).filter(entry => !entry.Id.startsWith('fixture.') && entry.Id !== row.survivors.control);
  return others.every(entry => Math.abs(entry.X - ranged.X) > Math.abs(me.X - ranged.X))
    && !defenseBetween(row, ranged.X, me.X);
}

async function dangerCase(state) {
  const peer = at(state), start = started(state);
  const first = await run.enter(state, peer, 'camp-breach');
  state.aimed = [];
  const rules = rulesOf(state);
  const rows = record(state, peer, first.input);
  const damage = camp7.bowDamage(rules);
  await openCamp(state, peer);
  await withdrawMoney(state, peer, 1);
  await selectTab(state, peer, 'People');
  const before = run.last(peer);
  await activate(state, peer, campContent + 'RecruitButton');
  const recruited = await run.committed(peer, row => header(row)?.Population === header(before.input).Population + 1,
    'recruit committed', before.drawFrame);
  const events = eventsSince(rows(), before.input.frame);
  assert.deepEqual(events.filter(event => ['Payment', 'Recruited'].includes(event.Kind)).map(event => event.Kind)
    .sort(), ['Payment', 'Recruited']);
  const recruit = events.find(event => event.Kind === 'Recruited').Subject;
  // No time step for 3 000 ms: real time carries the Danger cue frames, and its picture is taken inside the 2 s
  // window with the camp window open (image note).
  const cueShot = await shot(state, peer, 'danger-cue', (row, draw) => row.campWindow?.Open === true
    && cueVisible(row, 'Danger:' + recruit) && visible(draw).filter(entry => entry.path.startsWith('CampCues/'))
    .every(entry => inside(entry, CueBox) && !crosses(edges(entry), ActionRow)), recruited.drawFrame);
  const interrupted = eventsSince(rows(), before.input.frame, 'InterruptedDanger', recruit);
  assert.equal(interrupted.length, 1, 'one InterruptedDanger');
  const later = await run.committed(peer, row => world(row).Elapsed >= interrupted[0].At + 3000,
    'three seconds of real time after the danger', cueShot.draw.drawFrame);
  const dangerRows = rows().filter(row => row.frame >= before.input.frame && row.frame <= later.input.frame);
  assert(dangerRows.some(row => row.People.some(entry => entry.Id === recruit && entry.Activity === 'Fleeing'
    && entry.Reason === 'Danger')), 'the recruit flees with Reason Danger');
  const span = cueSpan(dangerRows, 'Danger', recruit, interrupted[0]);

  // Stand nearest the pair while still at the main building, on the pair's side of it (no living defense between,
  // 07-31 Run 2 F39), reopen People, then the aimed arrows.
  const pairX = actor(first.input, 'fixture.camp.ranged').X;
  const nearest = row => dangerStand(row);
  await walkTo(state, peer, pairX, 0, nearest);
  if (!nearest(run.last(peer).input)) throw new Error('CAMP_PRECONDITION nearest survivor at the main building');
  await openCamp(state, peer);
  await selectTab(state, peer, 'People');
  const controlled = run.last(peer).input.survivors.control;
  const aimed = await aimedAttack(state, peer, controlled);
  const hurt = await nearUntil(state, peer, row => row.hud?.Health <= aimed.input.hud.Health - damage, 'the first hit',
    15_000);
  const damageShot = await shot(state, peer, 'danger-damage', (row, draw) => row.campWindow?.Open === true
    && visible(draw).some(entry => entry.path === 'DamageTint' || entry.path.endsWith('/DamageTint')));
  assert.equal(hurt.campWindow?.Open, true, 'nonlethal damage keeps the window open');
  await shootUntilFallen(state, peer, controlled);
  const dead = await run.committed(peer, row => row.spectator?.Visible === true, 'the spectator view');
  const deadFrom = dead.input.frame;
  await run.tap(state, peer, key.interact);
  await run.tap(state, peer, key.inventory);
  const held = await run.committed(peer, row => world(row).Elapsed >= world(dead.input).Elapsed + 1000,
    'one second of host time while dead', dead.drawFrame);
  const deadDraws = drawsAfter(peer, dead)().filter(draw => draw.drawFrame <= held.drawFrame);
  assert(rows().filter(row => row.frame >= deadFrom && row.frame <= held.input.frame).every(row => row.spectator
    && row.campWindow?.Open !== true), 'every spectator frame has the window closed');
  assert(deadDraws.every(draw => !visible(draw).some(entry => /^(?:CampWindow|InventoryWorkspace)\//.test(entry.path))
    && visible(draw).some(entry => entry.path.startsWith('SpectatorCard/'))), 'no camp view while dead (AC-41)');
  const spectatorShot = await shot(state, peer, 'danger-spectator', row => row.spectator?.Visible === true
    && row.campWindow?.Open !== true);
  await run.committed(peer, row => row.spectator?.CanRespawn === true, 'the respawn gate opens');
  await run.choose(state, peer, named('Respawn'));
  await run.committed(peer, row => !row.spectator?.Visible && !!row.hud, 'respawned');
  const reopened = await openCamp(state, peer);
  return run.finish(state, 'camp.solo.danger', [peer], start, {recruit, events, interrupted, span,
    hurt: {before: aimed.input.hud.Health, after: hurt.hud?.Health}, dead: deadFrom, held: held.drawFrame,
    reopened: reopened.input.campWindow, aimed: allAimedAccepted(state.aimed), steps: state.steps},
  [cueShot, damageShot, spectatorShot]);
}

// ---------------------------------------------------------------------------------------------------------------
// Budget: session allowance plus, per selected case, its allowance and the reset allowance.

const sessionAllowanceMs = 120_000;
const resetAllowanceMs = 20_000;
// Each allowance is the plan's starting value. The 07-27 rule (the slower measured headless analog x 1.4 + 60 000 ms
// for physical input, rounded up to 10 000 ms, floor 120 000 ms; runs 3793371a and 92515557) gives less for every
// case: clock 2 987 -> 70 000; roles 2 562 -> 70 000; sales 5 805 -> 70 000; walls 26 840 + clearing 140 491 ->
// 300 000; repairs 60 678 -> 150 000; main-tiers 37 845 -> 120 000; hunting 10 193 -> 80 000; safety 5 668 -> 70 000.
// 07-31 raises each to at least 1.4 x its first measured rendered duration.
const caseAllowanceMs = {
  'camp.solo.window': 240_000,
  'camp.solo.people': 360_000,
  'camp.solo.sales': 180_000,
  'camp.solo.sites': 420_000,
  'camp.solo.repairs': 420_000,
  'camp.solo.main': 420_000,
  'camp.solo.night': 300_000,
  'camp.solo.danger': 240_000,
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
  endFiles: run.endFiles,
  cases: native.tracked(recorded({
    'camp.solo.window': windowCase,
    'camp.solo.people': peopleCase,
    'camp.solo.sales': salesCase,
    'camp.solo.sites': sitesCase,
    'camp.solo.repairs': repairsCase,
    'camp.solo.main': mainCase,
    'camp.solo.night': nightCase,
    'camp.solo.danger': dangerCase,
  })),
  Surface, StashClamp, ActionRow, SitePanelRect, CueBox, HintBudgetPx,
  helpers: {shot, actionRowUncovered, campHeader, sameHeader, stashLayout, clamped, hintFits, inside, emptyPoint,
    toMain, openCamp, selectTab, defenseBetween, dangerStand, repairWalking, dragPressed, dragShown, dragItem,
    requestPending, quickDenied, quickWithdraw, bagRows, fillBag, wholeDrawn, rowInView, routeCooldownMs, routeSpaced,
    cueSpaced, cuesReady, bowIntervalMs, uiPlays, allAimedAccepted, rosterTabLimit, rosterNamed, repairQuote, repairFee,
    tabMove, tabCycle, closeCamp, withdrawMoney, walkTo, walkDeadlineMs, uiSequence, openSite, structureAttack,
    aimedAttack, cueSpan, bowReady, bowRequest, shootUntilFallen, followUntil, FollowSubunits, FollowNearSubunits,
    stepTo, restStepTo, stepAllowed, atRest, RestlessStepMs, NightLead, playsSince, playsFrom, spanCount, openLayers,
    closePanels, equipBag, stashPage, stashCount, edges, record, stopRecording, eventsSince, oneCuePerEvent, allPlays,
    selectRow, rosterOrder, rosterScroll, bodyScroll, headerRects, headerKept, activate, typeText, topUp, escapeSite, panelRules, Route,
    caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs, Surface, StashClamp, ActionRow, SitePanelRect, CueBox,
    HintBudgetPx, sitePanels, campContent, campPanels, stashPanels}};
