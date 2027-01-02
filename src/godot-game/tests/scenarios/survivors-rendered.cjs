'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const {createHash} = require('node:crypto');
const render = require('../../tools/lan-checks/rendered.cjs');
const terminal = require('../../tools/lan-checks/terminal.cjs');
const runMenu = require('../../tools/gameplay-checks/run-menu.cjs');
const {targetRow} = require('../../tools/gameplay-checks/target-choice.cjs');
const {startRun} = require('../../tools/lan-checks/run-start.cjs');
const {helpers: native} = require('./survivors-headless.cjs');

const method = 'physical-SendInput';
const key = {...native.key, escape: 27, shift: 16, control: 17, enter: 13, rotate: 82};
const last = peer => render.draws(peer).at(-1);
const named = name => entry => entry.path === name || entry.path.endsWith('/' + name);
const title = text => entry => entry.text === text && entry.path.includes('/Options/');
const within = (parent, name) => entry => entry.path.includes(parent) && named(name)(entry);
const actor = native.actor;
const own = native.own;
const nearby = native.nearby;
const external = native.external;
const item = native.item;

// The TXT-01 rows (07-03), read once: production loads only this catalog (D-23).
let copyRows = null;
const textRows = () => copyRows ??= new Map(JSON.parse(fs.readFileSync(path.join(__dirname,
  '../../game/content/text/en.json'), 'utf8')).rows.map(row => [row.id, row]));

// FoundationCampCopy.Value: integers in invariant digits, nonnegative numbers truncated to hundredths ("0.##"), a
// countdown as m:ss rounded up to the next second, and text as given. Anything else is not a value of that type.
function copyValue(id, type, value) {
  if (type === 'text' && typeof value === 'string') return value;
  if (type === 'integer' && Number.isSafeInteger(value) && value >= 0) return String(value);
  if (type === 'nonnegative-number' && Number.isFinite(value) && value >= 0) return hundredths(value);
  if (type === 'countdown' && Number.isSafeInteger(value) && value >= 0) {
    const seconds = Math.floor(value / 1000) + (value % 1000 === 0 ? 0 : 1);
    return Math.floor(seconds / 60) + ':' + String(seconds % 60).padStart(2, '0');
  }
  throw new Error('CAMP_COPY ' + id);
}

// Truncates a nonnegative JSON number to hundredths from its own shortest decimal spelling, as
// FoundationCampCopy.Hundredths truncates the decimal it parsed: no binary rounding moves a digit up, so 0.999999999
// reads 0.99 (07-29 1E-IN-08). A JSON literal with more digits than a double keeps is still read as its double.
function hundredths(value) {
  const [mantissa, exponent = '0'] = String(value).split('e');
  const [whole, fraction = ''] = mantissa.split('.');
  let digits = whole + fraction;
  let point = whole.length + Number(exponent);
  if (point <= 0) {
    digits = '0'.repeat(1 - point) + digits;
    point = 1;
  }
  digits = digits.padEnd(point, '0');
  const integer = digits.slice(0, point).replace(/^0+(?=\d)/, '');
  const kept = digits.slice(point, point + 2).replace(/0+$/, '');
  return kept ? integer + '.' + kept : integer;
}

// The production text of a TXT-01 row as FoundationCampCopy.Format writes it: a row with plural forms picks zero for
// a count of 0, one for 1 and other otherwise; each {name} takes its typed value, and a value ending with a full stop
// absorbs the template's following full stop (FoundationCampCopy.Substitute). An unknown id, a missing or mistyped
// value, or a value for no placeholder throws CAMP_COPY <id>.
function copy(id, values = {}) {
  const row = textRows().get(id);
  if (!row) throw new Error('CAMP_COPY ' + id);
  const types = row.placeholders ?? {};
  if (Object.keys(values).some(name => !Object.hasOwn(types, name))) throw new Error('CAMP_COPY ' + id);
  const shown = Object.fromEntries(Object.entries(types).map(([name, type]) => {
    if (!Object.hasOwn(values, name)) throw new Error('CAMP_COPY ' + id);
    return [name, copyValue(id, type, values[name])];
  }));
  const count = values.count;
  const template = !row.plural ? row.text : count === 0 && row.plural.zero !== undefined ? row.plural.zero
    : count === 1 ? row.plural.one : row.plural.other;
  return template.replace(/\{([A-Za-z]+)\}(\.?)/g, (token, name, stop) => {
    if (!Object.hasOwn(shown, name)) throw new Error('CAMP_COPY ' + id);
    return shown[name] + (stop && !shown[name].endsWith('.') ? stop : '');
  });
}

// Copy the workspace shows while an authorized view is still being installed, and the camp window's opening line
// before the current epoch's camp scope arrives (UIC-04).
const pendingCopy = new Set(['Opening inventory…', 'Opening stash page…', copy('camp.pending.opening')]);
// Every observed run text (FoundationDrawObserver): the HUD, the sign of the camp alarm, workspace, spectator card,
// transfer notice, camp window, site panel, camp world cue and campaign layers, the world help and each roster row. Only
// a player name on the map may be cut, and campaign-window.cjs judges its width; the own line (Own_) has no name and
// must be whole.
const textLayers = new RegExp('^(?!CampaignMap/Body/Picture/Player_\\d+$)(?:(?:RunHud|AlarmSign|InventoryWorkspace'
  + '|SpectatorCard|ControlTransferred|CampWindow|SitePanel|CampCues|MapStrip|CampaignMap|RallyPanel|OutcomeCard'
  + '|TargetSelector|DefeatScreen|RunMenu|Load|Setup|Joining|Notices)(?:/|$)|Hint$|Roster/[^/]+$)');
// FoundationInventoryWorkspace.PointerMove starts a drag once the pointer is this far from the press.
const dragStart = 4;

// The rect edges of an observed control; FoundationDrawObserver reports its center and size.
const edges = entry => ({left: entry.x - entry.width / 2, right: entry.x + entry.width / 2,
  top: entry.y - entry.height / 2, bottom: entry.y + entry.height / 2});
const parentOf = name => name.slice(0, Math.max(0, name.lastIndexOf('/')));

// Godot draws a control at least at its themed minimum size, so hand-placed buttons can grow into each other (Run 3:
// the stash pager and the spectator Previous/Next row). Two visible interactive controls (buttons and text fields)
// of the observed run layers that share a parent overlap when their rects intersect by more than half a pixel.
function overlapping(shown) {
  const controls = shown.filter(entry => textLayers.test(entry.path) && entry.interactive === true);
  return controls.some((one, index) => controls.slice(index + 1).some(other => {
    if (parentOf(one.path) !== parentOf(other.path)) return false;
    const a = edges(one), b = edges(other);
    return Math.min(a.right, b.right) - Math.max(a.left, b.left) > 0.5
      && Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top) > 0.5;
  }));
}

// The region an interactive control must stay inside (FoundationDrawObserver.Enclosure, recorded as `bounds`): its
// nearest panel ancestor through any containers, within the screen, or the screen alone; null under a scroll
// container, which clips its rows by design. A control may not be reported without it.
const boundsReported = entry => entry.bounds === null || (typeof entry.bounds === 'object'
  && ['left', 'top', 'right', 'bottom'].every(side => Number.isFinite(entry.bounds[side])));

// Godot grows a control to its themed minimum size, so a hand-laid list can run past its panel and the screen (06-26
// GC-01: the third spectator teammate row ended at y 724, past the card at 696 and the 720 px screen). A visible
// interactive control of the observed run layers escapes when its rect leaves its reported bounds or the draw's
// screen by more than half a pixel; a control under a scroll container (bounds null) is clipped by it instead.
function escaping(shown, draw) {
  const screen = {left: 0, top: 0, right: draw?.width ?? 1280, bottom: draw?.height ?? 720};
  const outside = (rect, region) => rect.left < region.left - 0.5 || rect.top < region.top - 0.5
    || rect.right > region.right + 0.5 || rect.bottom > region.bottom + 0.5;
  return shown.some(entry => textLayers.test(entry.path) && entry.interactive === true && entry.bounds !== null
    && (outside(edges(entry), screen) || outside(edges(entry), entry.bounds)));
}

// FoundationAppearanceCrowd builds the figures near the camera over several frames, the player's own first, so for a few
// frames of a new world some characters are missing (as in Run 3 combat-ready-14 and combat-fired-15). A settled world
// view draws every world actor, corpse and zombie near the camera, living or dead, with its visible authored node. A row
// 27 u or more from the camera needs no figure: figures reach 28 u, the drawn state is up to 100 ms behind, and the view
// ends at 16 u. A row without a place counts as near. The public chunks of the zombies hold places in steps of 10.
const zombiesOf = (world, kind) => (world[kind] ?? []).flatMap(({Ids, X}) => Ids.map((Id, index) => ({Id,
  X: X[index] * 10})));
function builtAppearance(draw) {
  const world = draw?.input?.survivors?.World;
  if (!world || typeof world !== 'object') return true;
  const far = entry => Math.abs((entry.X - (world.OriginX ?? 0)) * 16 / 1000 - draw.cameraX) >= 27 * 16;
  const drawn = new Set((draw.appearance ?? []).filter(art => art.visible === true)
    .map(art => art.kind + ' ' + art.id));
  const built = (kind, rows) => rows.every(entry => far(entry) || drawn.has(kind + ' ' + entry.Id));
  return ['Actors', 'Corpses'].every(kind => built(kind, world[kind] ?? []))
    && ['Hostiles', 'Bodies'].every(kind => built(kind, zombiesOf(world, kind)));
}

// The bands of the two full-screen layers, the inventory and the camp window, at 1280x720 (spec 17.6,
// InventoryScreenFrames), as rect edges in screen pixels: the top row, the panels with their bag windows and item menu,
// the bottom row, and the three panels. The carried panel is wide while no third panel is shown.
const band = (left, top, width, height) => Object.freeze({left, top, right: left + width, bottom: top + height});
const topRow = band(24, 16, 1232, 34);
const panelArea = band(24, 68, 1232, 576);
const bottomRow = band(24, 652, 1232, 50);
const equipmentPanel = band(24, 68, 372, 576);
const carriedPanel = band(408, 68, 372, 576);
const carriedWide = band(408, 68, 848, 576);
const thirdPanel = band(792, 68, 464, 576);
const screenMargin = band(24, 24, 1232, 672);
const noticeBand = band(456, 692, 800, 24);
const workspacePanels = 'InventoryWorkspace/InventoryPanels/';
const layerName = name => name.replace(/^(?:InventoryWorkspace\/InventoryPanels|CampWindow\/CampPanels)\//, '');
const inTopRow = name => /^(?:CampTab_[^/]+|CloseCamp|CloseInventory|ScreenTitle)$/.test(layerName(name));
const inBottomRow = name => /^(?:QuickLabel|Quick_[1-4]|KeyHints|GroundField)(?:\/|$)/.test(layerName(name));
const inThirdPanel = name => name.startsWith(workspacePanels)
  && /^(?:Nearby\w*|nearby_[^/]+|(?:Previous|Next|GoTo)\w*Page|StashPage\w*)(?:\/|$)/.test(layerName(name));

// The band a control of a full-screen layer belongs to. A name that no rule knows must stay in the panel area.
function bandOf(name, third) {
  if (/^InventoryWorkspace\/FocusedItemDetails(?:\/|$)/.test(name)) return screenMargin;
  if (inTopRow(name)) return topRow;
  if (inBottomRow(name)) return bottomRow;
  if (!name.startsWith(workspacePanels)) return panelArea;
  if (inThirdPanel(name)) return thirdPanel;
  if (/^(?:Equipment(?:Title|Note)$|equipment_)/.test(layerName(name))) return equipmentPanel;
  if (/^(?:Carried(?:Title|Note|Storage)(?:\/|$)|@Label@\d+$)/.test(layerName(name))) {
    return third ? carriedPanel : carriedWide;
  }
  return panelArea;
}

// The hover tooltip of the engine: the text under the pointer in a popup window of its own, an unnamed PopupPanel below
// the hovered control, with one plain label or the rows of InventoryPaneDetails. FoundationDrawObserver reports its
// labels in the coordinates of that window, so near (0, 0) and not where they are on the screen. No rule may compare
// them with the controls of the screen. The game itself makes no unnamed PopupPanel; bag windows, the item menu and the
// details of a focused item are ordinary controls and stay judged.
const tooltipLabel = /\/@PopupPanel@\d+\/(?:Details\/)?@Label@\d+$/;
const inTooltip = entry => entry.interactive !== true && tooltipLabel.test(entry.path);

// What a control really draws (FoundationDrawObserver's `drawn`: a label's text lines, cut by every clipping ancestor),
// null when nothing of it draws; the full rect for a draw without the field.
const drawnExtent = entry => Object.hasOwn(entry, 'drawn') ? entry.drawn : edges(entry);
const insideBand = (rect, region) => rect.left >= region.left - 0.5 && rect.top >= region.top - 0.5
  && rect.right <= region.right + 0.5 && rect.bottom <= region.bottom + 0.5;
const crossing = (a, b) => Math.min(a.right, b.right) - Math.max(a.left, b.left) > 0.5
  && Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top) > 0.5;

// No two controls of one row draw over each other. A control and its own children count as one.
function apart(row) {
  return !row.some((one, index) => row.slice(index + 1).some(other => !one.path.startsWith(other.path + '/')
    && !other.path.startsWith(one.path + '/') && crossing(drawnExtent(one), drawnExtent(other))));
}

// The respawn status and the other texts of the spectator card stay clear of its buttons and of each other, and the
// transfer message with its plate stays clear of the world help above it.
function noticesKept(shown) {
  const [notice, hint] = ['ControlTransferred', 'Hint'].map(name => shown.find(entry => entry.path === name));
  const card = shown.filter(entry => entry.path.startsWith('SpectatorCard/') && !inTooltip(entry));
  return apart(card.filter(entry => drawnExtent(entry)))
    && !(notice && hint && crossing(edges(notice), edges(hint)));
}

// Spec 17.6: every control of the inventory and the camp window draws inside its own band, the controls of the top row
// and the vitals of the HUD stay apart, the quick slots, the key hints, the clock and the sign of the alarm below the
// hints stay apart, and Close inventory ends at the right margin. The sentence about a new control stands in the row of
// the notices and beside each of them, so it covers no value and no item. The screens have no panel node that
// FoundationDrawObserver can report as `bounds`, so this rule keeps their controls in their panels. A hover tooltip is
// no part of the layout (inTooltip).
function bandsKept(draw) {
  const shown = (draw?.controls ?? []).filter(entry => entry.visible && !inTooltip(entry) && drawnExtent(entry));
  const layers = shown.filter(entry => /^(?:InventoryWorkspace|CampWindow)\//.test(entry.path));
  const third = layers.some(entry => inThirdPanel(entry.path));
  if (!layers.every(entry => insideBand(drawnExtent(entry), bandOf(entry.path, third)))) return false;
  const close = layers.find(entry => entry.path === workspacePanels + 'CloseInventory');
  if (close && Math.abs(edges(close).right - topRow.right) > 0.5) return false;
  const sentence = shown.find(entry => entry.path === 'ControlTransferred');
  const notices = shown.filter(entry => /^Notices\/Box\d+\/Text$/.test(entry.path) || entry.path === 'AlarmSign/Text');
  if (layers.length && sentence && (!insideBand(edges(sentence), noticeBand)
    || notices.some(entry => crossing(edges(sentence), edges(entry))))) return false;
  const quick = entry => /\/Quick_[1-4]\//.test(entry.path);
  return apart([...layers.filter(entry => inTopRow(entry.path)),
    ...shown.filter(entry => /^RunHud\/(?:Health|Stamina|Load)\//.test(entry.path))])
    && apart([...layers.filter(entry => inBottomRow(entry.path) && !quick(entry)),
      ...shown.filter(entry => entry.path === 'RunHud/ClockBackplate/Clock' || entry.path.startsWith('AlarmSign/'))]);
}

// Spec 17.6: while a full-screen layer is open, the HUD keeps health and stamina readable in the top row.
const vitalsKept = draw => ['RunHud/Health/Value', 'RunHud/Stamina/Value'].every(name => {
  const value = (draw?.controls ?? []).find(entry => entry.visible && entry.path === name);
  return !!value && value.clipped === false && insideBand(edges(value), topRow);
});

// The panels of the camp and of the inventory, the HUD, the step buttons of the run settings and the title of the list
// of targets end a text that is too long with an ellipsis, as the decisions U-129, U-168 and U-176 allow. Only the long
// texts of expanded.json may need it: each of them has these words, and a camp tab and the target button show them in
// capitals. A delivered text that ends with an ellipsis, a text that is cut without one, and a text of any other place
// stay a fault.
const shortenedPlaces = [/^(?:InventoryWorkspace|CampWindow|SitePanel|RunHud)\//,
  /^Setup\/Rows\/List\/[^/]+\/(?:Minus|Plus)$/, /^TargetSelector\/Title$/];
const endsOnPurpose = entry => entry.shortened === true && /Extended inspection label/i.test(entry.text ?? '')
  && shortenedPlaces.some(place => place.test(entry.path));

// A picture may show only a settled view: no pending view copy, every observed run text (textLayers) unclipped and
// reporting whether it is interactive (and an interactive one its bounds), no two overlapping interactive controls of
// one parent, no interactive control outside its panel or the screen, no text of the spectator card under a button and
// no transfer message over the world help (noticesKept), a fully built authored appearance, and, while
// the inventory is open, an installed grid for every carried storage item with each of its items wholly drawn. The
// carried area scrolls when the worn storage is higher than it (spec 17.6); an item it cuts or hides is still visible to
// Godot, so its drawn extent is judged, and a case must scroll it into view before it takes the picture.
function settledView(draw) {
  const shown = (draw?.controls ?? []).filter(entry => entry.visible);
  if (shown.some(entry => pendingCopy.has(entry.text))) return false;
  if (shown.some(entry => textLayers.test(entry.path)
    && (entry.clipped !== false && !endsOnPurpose(entry) || typeof entry.interactive !== 'boolean'
      || (entry.interactive && !boundsReported(entry))))) return false;
  if (overlapping(shown) || escaping(shown, draw) || !noticesKept(shown) || !builtAppearance(draw)) return false;
  const row = draw?.input;
  if (!row?.inventoryOpen) return true;
  const views = row.survivors?.Views;
  if (!views?.own) return false;
  const grids = Object.entries(views).filter(([scope]) => scope.startsWith('own.')).map(([, view]) => view);
  return views.own.Rows.filter(entry => entry.StorageWidth > 0).every(storage => {
    const grid = grids.find(view => view.Header?.ContainerId === storage.Id);
    return !!grid && grid.Rows.every(content => shown.some(entry => entry.path.includes('/CarriedStorage/')
      && entry.path.endsWith('/Item_' + content.Id) && !!drawnExtent(entry)
      && insideBand(edges(entry), drawnExtent(entry))));
  });
}

async function open(context, roles, prepare = null, {windowSize} = {}) {
  assert.equal(process.platform, 'win32', 'saved physical procedure needs Windows');
  const state = await native.open(windowSize ? {...context, windowSize} : context, true);
  try {
    await prepare?.(state);
    for (const role of roles) await native.launch(state, role);
    await render.until(state.peers, () => state.peers.every(peer => last(peer)?.drawn), 'current native root draws');
    state.input = render.driver(state, state.peers);
    await state.input.start();
    const assemblies = '.godot/mono/temp/bin/Debug';
    state.subject = ['KingdomZombies.dll', 'KingdomZombies.Core.dll'].map(name => {
      const bundled = path.join(state.project, assemblies, name);
      const built = path.join(state.root, 'src/godot-game/game', assemblies, name);
      const digest = file => createHash('sha256').update(fs.readFileSync(file)).digest('hex');
      assert.equal(digest(bundled), digest(built), 'current imported production assembly');
      return {name, sha256: digest(bundled)};
    });
    return state;
  } catch (error) {
    try { await close(state); } catch (cleanup) { error.message += ' / ' + cleanup.message; }
    throw error;
  }
}

function after(peer, predicate, label, before = 0, milliseconds = undefined) {
  return render.until([peer], () => {
    const frame = last(peer);
    if (!frame?.drawn || frame.drawFrame <= before || !predicate(frame)) return null;
    assert.equal(frame.pid, peer.pid);
    assert.equal(frame.nonce, peer.nonce);
    assert.equal(frame.role, peer.role);
    assert.equal(frame.profile, peer.profile);
    return frame;
  }, peer.role + ' ' + label, milliseconds);
}

// The last left or right item press the peer's workspace observed (`survivors.ItemPress` in one draw): the click's
// Ctrl and Shift flags beside the held keys, the drawn and current external tokens, the pending request, the external
// kind, the free own slot an own item fits, whether it is worn already and the branch item input took. Null before any
// press. The workspace never clears it, so a later draw can still show an earlier press; only a higher `Sequence`
// proves a new one.
const itemPress = draw => draw?.input?.survivors?.ItemPress ?? null;

// The highest item press `Sequence` among the peer's retained draws, 0 before any press. Read it just before an item
// click, so the awaited press lies above it. Every run draw carries the last press, with the inventory open or closed
// (FoundationDiagnostics.ReadSurvivors), but the draw stream keeps only recent draws.
const pressMark = peer => Math.max(0, ...render.draws(peer).map(draw => itemPress(draw)?.Sequence ?? 0));

// The newest item press whose `Sequence` is above mark, from any of the peer's draws, or 'none-since-click' when no
// draw shows one, so an earlier press is never reported as the press of the awaited click.
function pressSince(peer, mark) {
  const presses = render.draws(peer).map(itemPress).filter(press => press && press.Sequence > mark);
  return presses.reduce((newest, press) => !newest || press.Sequence > newest.Sequence ? press : newest, null)
    ?? 'none-since-click';
}

// Awaits a wait that follows an item click; when it fails, its message also names the item press observed since
// mark (pressMark before the click), so a Ctrl-click that submitted nothing reports which branch the workspace took,
// or that no press reached item input.
async function explainPress(peer, mark, waiting) {
  try { return await waiting; } catch (error) {
    const press = pressSince(peer, mark);
    error.message += ' itemPress=' + (typeof press === 'string' ? press : JSON.stringify(press));
    throw error;
  }
}

function committed(peer, predicate, label, before = 0, milliseconds = undefined) {
  return after(peer, frame => frame.input.survivors?.World && predicate(frame.input, frame), label, before, milliseconds);
}

// The enabled controls a selector names. The tooltip of a hovered button can repeat its text (`title`), so tooltip
// labels are no candidates: their place is not a place on the screen (inTooltip).
const usableControls = (draw, selector) => draw.controls.filter(entry => selector(entry) && entry.visible
  && !entry.disabled && !inTooltip(entry));

// The only usable control that fits, in one draw.
function controlIn(draw, selector) {
  const matches = usableControls(draw, selector);
  assert.equal(matches.length, 1, matches.map(entry => entry.path).join(','));
  const [point] = matches;
  assert(point.width > 0 && point.height > 0, point.path);
  return point;
}

function control(peer, selector) {
  return after(peer, draw => usableControls(draw, selector).length > 0, 'visible native control')
    .then(draw => controlIn(draw, selector));
}

// The focused draw is one whose frame began after the driver acknowledged the foreground. A draw can still report the
// focus the peer held earlier (07-31 Run 4: guest-1 drew focused true at 2052-2068 while the host held the foreground,
// false at 2069-2070 and true again from 2071; repair-12 review repair12R-WR-01), and a draw flushed after the request
// but drawn before the window processed the focus change proves nothing newer (repair-13 review repair13R-IN-02). So
// the mark is the last draw on disk once the acknowledgement is in, and the accepted draw is at least two past it. The
// game writes one draw per frame with consecutive drawFrame (FoundationDrawObserver.Draw): draw mark + 1 was written
// after the mark was read, and the frame of draw mark + 2 began only after that write, so it processed the window
// events delivered by then. Returns the focused draw, so a resting draw read for a click can be bounded by it.
async function focus(state, peer) {
  const ack = await state.input.send(peer, {action: 'focus', method});
  assert.equal(ack.focused, true);
  const mark = last(peer)?.drawFrame ?? 0;
  return after(peer, frame => frame.focused, 'owned foreground', mark + 1);
}

function send(state, peer, request) {
  return state.input.send(peer, {method, ...request});
}

function press(state, peer, code, pressed) {
  return render.nativeKey(state, state.input, peer, code, pressed);
}

// The release is always delivered, so a press whose receipt failed cannot leave the key held and turn the next
// press of the same key into an echo.
async function tap(state, peer, code) {
  let failure;
  try { await press(state, peer, code, true); } catch (error) { failure = error; }
  try { await press(state, peer, code, false); } catch (error) { failure ??= error; }
  if (failure) throw failure;
}

function pointer(state, peer, point, button, pressed) {
  return send(state, peer, {action: 'pointer', x: Math.round(point.x), y: Math.round(point.y), button, pressed});
}

async function click(state, peer, point, button = 'left') {
  const before = last(peer).drawFrame;
  if (button === 'left') await send(state, peer, {action: 'click', x: Math.round(point.x), y: Math.round(point.y)});
  else {
    await pointer(state, peer, point, button, true);
    await pointer(state, peer, point, button, false);
  }
  return before;
}

async function choose(state, peer, selector, button) {
  return click(state, peer, await control(peer, selector), button);
}

const listOpen = draw => draw.input.campaign?.Targets?.Open === true;

// Uses one target with E, as a player does who knows what he wants. A native key ends with a draw that has worked it
// off, so the last draw says whether the list opened. Then the pointer clicks the row of the target. The row of a rally
// waits for a second after its offer changed. Returns the rows of the list, or none when the target was the only one in
// reach. What the target opens or sends is for the caller to await.
async function useTarget(state, peer, kind, id) {
  await tap(state, peer, key.interact);
  return listOpen(last(peer)) ? takeTarget(state, peer, kind, id) : [];
}

const rowText = path => entry => entry.path === path + '/Text';
const isTarget = (kind, id) => row => row.Kind === kind && row.Id === id;

// What stands at a point in a draw of the open list: the row there, 'list' for its title and frame, or 'world' beside
// it. The row itself is no button, so the draws name only the text in it.
function standsAt(draw, {x, y}) {
  const at = part => {
    const entry = draw.controls.find(({path: name}) => name === 'TargetSelector' + part);
    return !!entry && Math.abs(entry.x - x) < entry.width / 2 && Math.abs(entry.y - y) < entry.height / 2;
  };
  return draw.input.campaign.Targets.Rows.find((row, index) => at('/Rows/' + index + '/Text')) ?? (at('') ? 'list'
    : 'world');
}
const standsFor = (draw, point) => {
  const found = standsAt(draw, point);
  return found.Kind ? found.Kind + ' ' + found.Id : found;
};

// How long the game takes no click on a place where something has moved.
const RefusalMs = 500;

// Whether a move at the clicked point is the reason why a click did nothing. `usable` is the draw that was read before
// the click and `mark` the last draw that may not have worked it off yet. The first draw after it judges the click;
// before that the answer is null. The draws must show the move themselves, because the word of the game alone could hide
// a fault of it. Either the game says that it refused the click, and another thing stood at the point less than half a
// second before. The game works a click off before it moves rows, so the draw before the refusal decides that. Or the
// point has shown the title of the list or a row that cannot be used, for so long that the game no longer refuses a
// click there.
function clickMissed(draws, usable, mark, point) {
  const since = draws.filter(draw => draw.drawFrame > usable.drawFrame);
  const judge = since.find(draw => draw.drawFrame > mark);
  if (!judge) return null;
  if (!listOpen(judge)) return false;
  const told = since.slice(0, since.indexOf(judge) + 1).filter(listOpen);
  const refusal = told.findIndex(draw => draw.input.campaign.Targets.Refused > usable.input.campaign.Targets.Refused);
  const span = refusal < 0 ? told : told.slice(0, refusal);
  const moved = span.findLast((draw, index) => standsFor(draw, point) !== standsFor(span[index - 1] ?? usable, point));
  if (!moved) return false;
  const recent = span.at(-1).input.nowMilliseconds - moved.input.nowMilliseconds < RefusalMs;
  if (refusal >= 0) return recent;
  const met = standsAt(judge, point);
  return !recent && (met === 'list' || met.Enabled === false);
}

// Chooses a target in the open list with the mouse. The list keeps its lower edge, so a row that comes or goes moves
// the others. For half a second after that the game takes no click there, so this waits until the rows stand still.
// They can still move between the draw that was read and the click. The click then meets the frame of the list or is
// refused, and a player looks and clicks again. So does this, twice at most, and only when `clickMissed` finds the move
// in the draws around the click. The draw that judges it is two past the newest one, see focus, and no later one is
// asked. A click that the game ignores or refuses on a row that stands still is a fault, also when something moves
// later or elsewhere in the list. The number of the row and its place come from the same draw.
async function takeTarget(state, peer, kind, id) {
  const label = 'the row of ' + kind + ' ' + id;
  for (let left = 2; ; left--) {
    const usable = await after(peer, draw => {
      const {Rows, Still} = draw.input.campaign.Targets;
      const index = Rows.findIndex(isTarget(kind, id));
      return index < 0 || Rows[index].Enabled && Still
        && usableControls(draw, rowText('TargetSelector/Rows/' + index)).length > 0;
    }, label + ' can be used');
    const {path: row} = targetRow(usable.input.campaign.Targets, kind, id)
      ?? assert.fail('TARGET_LIST_CLOSED ' + kind + ' ' + id);
    const point = controlIn(usable, rowText(row));
    await click(state, peer, point);
    const mark = last(peer).drawFrame + 1;
    let missed = null;
    const seen = await after(peer, draw => !listOpen(draw)
      || left > 0 && (missed ??= clickMissed(render.draws(peer), usable, mark, point)), label + ' is taken',
    usable.drawFrame);
    if (!listOpen(seen)) return usable.input.campaign.Targets.Rows;
  }
}

// Opens the list with E where two or more targets must be in reach.
async function openTargets(state, peer) {
  await tap(state, peer, key.interact);
  const draw = last(peer);
  assert(listOpen(draw), 'TARGET_LIST_CLOSED ' + peer.role);
  return draw;
}

// The line of the world hint. With one target in reach it is the line of this target, with more only their number.
function reachHint(draw, single) {
  const count = draw.input.campaign?.Targets?.Count ?? 0;
  return count > 1 ? copy('target.hint', {count}) : single;
}

// Puts the pointer on the side a movement key leads to: a survivor walks against its look only at the backward speed.
function look(state, peer, code) {
  return render.look(state.input, peer, code);
}

async function moveUntil(state, peer, code, predicate, label, milliseconds = undefined) {
  await look(state, peer, code);
  const before = last(peer).drawFrame;
  await press(state, peer, code, true);
  try { return await committed(peer, predicate, label, before, milliseconds); }
  finally { await press(state, peer, code, false); }
}

// `before` changes the settings of the run before it starts; without settings to change it fails.
async function enter(state, peer, mode = null, before = null) {
  await focus(state, peer);
  native.seed(peer, mode);
  const pressedAt = await startRun({activate: path => choose(state, peer, named(path)), record: () => last(peer)?.input,
    wait: (check, name) => render.until([peer], check, name + ' ' + peer.role)},
  {hosted: peer.role === 'host', before});
  const current = await committed(peer, input => input.ready && input.survivors.FixtureName === mode,
    'fresh normal Start and current binding', pressedAt);
  if (peer.previousSession) assert.notEqual(current.snapshot.SessionId, peer.previousSession, 'fresh session identity');
  assert(!fs.existsSync(path.join(peer.directory, 'fixture.request')));
  peer.previousSession = current.snapshot.SessionId;
  return current;
}

async function join(state, peer, session) {
  await focus(state, peer);
  const before = await choose(state, peer, named('Menu/Join'));
  await after(peer, draw => draw.controls.some(entry => entry.path === 'Browser/Address' && entry.visible),
    'ordinary join browser', before);
  const address = '127.0.0.1:' + state.port;
  await choose(state, peer, named('Browser/Address'));
  await press(state, peer, key.control, true);
  try { await tap(state, peer, 65); }
  finally { await press(state, peer, key.control, false); }
  await send(state, peer, {action: 'text', text: address});
  await after(peer, draw => draw.controls.some(entry => entry.path === 'Browser/Address' && entry.text === address),
    'native address field received text');
  await choose(state, peer, named('Browser/JoinAddress'));
  return committed(peer, row => row.ready && row.snapshot.SessionId === session && own(row)?.Rows.length > 0,
    'current recipient admission');
}

const shown = (draw, pattern) => draw.controls.filter(entry => entry.visible && pattern.test(entry.path)).length;
const runMenuPage = draw => (draw.input.runMenu?.Open ? draw.input.runMenu.Page : null);
const menuShown = draw => draw.controls.some(entry => entry.path === 'Menu/Start' && entry.visible);
const dragging = /\/(?:PlacementPreview|QuantityToMove)$/;
const browsing = draw => draw.input.inventoryOpen === true;
const editing = draw => draw.controls.some(entry => entry.visible && entry.focused === true
  && entry.path.endsWith('/QuantityField'));
const campOpen = draw => draw.input.campWindow?.Open === true;

// D-14: Escape cancels an active drag and leaves browsing open, then closes the active inventory window, and only
// then reaches the in-run menu, which alone leaves the run. An in-run menu that is already open lies over everything
// else, so Escape steps it back first. Then comes the list of targets, which shows only without a panel. The workspace
// closes its item menu, nearby target list and bag windows, in that order, before the workspace itself. E168 (07-13, 07-18, 07-24) then leaves a focused
// Food sales quantity field, closes the site list, the site panel and the camp window (with its Stash tab workspace)
// before the own inventory window opened with I.
const escapeOrder = [
  {step: 'step back in the in-run menu', active: draw => runMenuPage(draw) !== null,
    done: (draw, before) => runMenuPage(draw) !== runMenuPage(before)},
  {step: 'close target list', active: draw => listOpen(draw), done: draw => !listOpen(draw)},
  {step: 'cancel drag or split preview', active: draw => browsing(draw) && shown(draw, dragging) > 0,
    done: draw => browsing(draw) && shown(draw, dragging) === 0},
  {step: 'close item menu', active: draw => browsing(draw) && shown(draw, /\/ItemMenu\//) > 0,
    done: draw => browsing(draw) && shown(draw, /\/ItemMenu\//) === 0},
  {step: 'leave nearby target list', active: draw => browsing(draw) && !!draw.input.survivors?.Views?.external
      && shown(draw, /\/NearbyChoice_[^/]+$/) > 0,
    done: draw => browsing(draw) && shown(draw, /\/NearbyChoice_[^/]+$/) === 0},
  {step: 'close bag window', active: draw => browsing(draw) && shown(draw, /\/CloseBag_[^/]+$/) > 0,
    done: (draw, before) => browsing(draw) && shown(draw, /\/CloseBag_[^/]+$/) < shown(before, /\/CloseBag_[^/]+$/)},
  {step: 'leave editing field', active: editing, done: draw => !editing(draw)},
  {step: 'close site list', active: draw => shown(draw, /\/SiteChoices\//) > 0,
    done: draw => shown(draw, /\/SiteChoices\//) === 0},
  {step: 'close site panel', active: draw => shown(draw, /^SitePanel\//) > 0,
    done: draw => shown(draw, /^SitePanel\//) === 0},
  {step: 'close camp window', active: campOpen, done: draw => !campOpen(draw) && !browsing(draw)},
  {step: 'close inventory window', active: browsing, done: draw => !browsing(draw)},
  {step: 'leave through the in-run menu', active: () => true, done: menuShown, leave: true},
];

// Each key must be acknowledged as a native key and then show the effect its D-14 step or in-run menu step names. A missing effect
// fails with that step; there is no silent retry. Returns the steps taken.
async function menu(state, peer) {
  await focus(state, peer);
  const steps = [];
  for (let count = 0; count < 16; count++) {
    const before = last(peer);
    if (menuShown(before)) return steps;
    const {step, done, leave} = escapeOrder.find(entry => entry.active(before));
    if (leave) await leaveRun(state, peer);
    else await tap(state, peer, key.escape);
    try { await after(peer, draw => done(draw, before), 'Escape effect ' + step, before.drawFrame); }
    catch (error) {
      throw new Error(peer.role + ' Escape acknowledged without its D-14 effect "' + step + '": ' + error.message);
    }
    steps.push(step);
  }
  throw new Error(peer.role + ' did not reach the ordinary menu through the D-14 Escape order');
}

function leaveRun(state, peer) {
  return runMenu.leaveRun({keys: runMenu.WINDOWS_KEYS, tap: code => tap(state, peer, code),
    unsaved: () => runMenu.cannotSave(last(peer)?.input),
    seen: (reached, description) => render.until([peer], () => reached(last(peer)?.input.runMenu),
      peer.role + ' ' + description)});
}

async function reset(state) {
  state.interleaved = [];
  for (const peer of [...state.peers].reverse()) await menu(state, peer);
  assert(state.peers.every(peer => !last(peer)?.input.survivors));
}

async function close(state) {
  let failure;
  try {
    await native.close(state, async peer => {
      if (!state.input) throw new Error('Owned input driver could not start');
      await menu(state, peer);
      await control(peer, named('Menu/Quit'));
      terminal.requestQuit(peer);
      await choose(state, peer, named('Menu/Quit'));
    });
  } catch (error) { failure = error; }
  finally {
    try { await state.input?.close(); } catch (error) { failure ??= error; }
    await require('../../tools/lan-checks/png-worker.cjs').close();
  }
  if (failure) throw failure;
  native.ended(state);
}

// The game counts in 1280x720 at both sizes of its window. Only the picture is larger, by the size of the window.
function requireSize(peer, draw) {
  assert.deepEqual([draw.width, draw.height], [1280, 720], 'the numbers of the draw');
  assert.deepEqual([draw.imageWidth, draw.imageHeight], [...peer.windowSize ?? [1280, 720]], 'the size of the picture');
}

async function picture(state, peer, label, predicate, minimumFrame = 0) {
  const current = await committed(peer, predicate, label, minimumFrame);
  const {state: draw, image} = await render.capture(state, peer, label);
  assert(draw.drawFrame >= current.drawFrame && draw.drawFrame > minimumFrame, label + ' stale draw');
  assert.equal(draw.role, peer.role);
  assert.equal(draw.profile, peer.profile);
  assert.equal(draw.snapshot.SessionId, current.snapshot.SessionId);
  assert.equal(draw.bindingId, current.bindingId);
  assert(draw.input.survivors.Revision >= current.input.survivors.Revision && predicate(draw.input, draw),
    label + ' changed before its image');
  requireSize(peer, draw);
  assert.match(image.sha256, /^[\da-f]{64}$/);
  return {draw, image};
}

// `finish` names the record of the physical input too, which its driver writes when it closes.
const endFiles = [...native.endFiles, render.inputRecord];
function finish(state, id, peers, start, observations, pictures) {
  const interactions = state.input.records.slice(start);
  assert(interactions.some(row => row.method === method && ['key', 'click', 'pointer', 'text'].includes(row.action)),
    id + ' has no physical input');
  for (const peer of peers) {
    assert(pictures.some(({draw}) => draw.pid === peer.pid), peer.role + ' has no current image');
    assert(interactions.some(row => row.pid === peer.pid && row.method === method
      && ['key', 'click', 'pointer', 'text'].includes(row.action)), peer.role + ' has no physical input');
  }
  const files = pictures.flatMap(({image}) => [image.path, image.statePath]);
  return native.evidence(state, id, peers, {subject: state.subject, ...observations,
    inputs: interactions, images: pictures.map(({image}) => image)}, [...files, state.input.file]);
}

// The camp Stash tab id (FoundationCampInteraction.Tab.Stash).
const stashTab = 'Stash';

// UA-3, D-01 (07-13): E within the main building always opens the camp window on Stash with the stash selected, so
// E is sent only once the camp scope reports the main building in reach.
async function stash(state, peer) {
  if (last(peer).input.survivors.Views.external?.Header.Kind === 'Stash') return last(peer);
  const reach = await committed(peer, row => row.campWindow?.AtMainBuilding === true,
    'camp scope reports the main building in reach');
  await useTarget(state, peer, 'Camp', 'main');
  return committed(peer, row => row.campWindow?.Open === true && row.campWindow.Tab === stashTab
    && external(row)?.Header.Kind === 'Stash' && row.nearby?.kind === 'Stash',
  'E at the main building opens the camp window on Stash with the stash selected', reach.drawFrame);
}

async function bagWindow(state, peer, selector, id, scope) {
  await choose(state, peer, selector, 'right');
  await choose(state, peer, title('Open'));
  return committed(peer, (row, draw) => Object.entries(row.survivors.Views)
    .some(([name, view]) => name.startsWith(scope + '.') && view.Header.ContainerId === id)
      && draw.controls.some(entry => within('/Bag_' + id + '/', 'MoveBag')(entry) && entry.visible),
    'physically opened bag window');
}

// One drawn frame separates the press, the start-threshold crossing and the destination, so the game handles the
// press before any motion. held(before) runs while the button is still down; its result is returned.
async function drag(state, peer, from, to, held = async () => null) {
  const before = last(peer).drawFrame;
  await pointer(state, peer, from, 'left', true);
  try {
    const pressed = await after(peer, () => true, 'drawn after native press', before + 1);
    await pointer(state, peer, {x: from.x + (to.x >= from.x ? 2 : -2) * dragStart, y: from.y});
    await after(peer, () => true, 'drawn after drag start threshold', pressed.drawFrame);
    await pointer(state, peer, to);
    return await held(before);
  } finally { await pointer(state, peer, to, 'left', false); }
}

module.exports = {open, close, reset, endFiles, enter, join, menu, key, last, after, committed, focus, send, press, tap,
  useTarget, takeTarget, openTargets, reachHint, pointer, look, click, choose, control, named, title, within, actor, own, nearby,
  item, external, moveUntil, picture,
  finish, stash, bagWindow, drag, requireSize, textLayers, drawnExtent, settledView, endsOnPurpose, bandsKept, vitalsKept, inTooltip, copy, itemPress, pressMark, pressSince,
  explainPress, fixture: native.inject, privacy: native.privacy, motionInterval: native.motionInterval,
  checkBackward: native.checkBackward, profileNames: native.profileNames};

