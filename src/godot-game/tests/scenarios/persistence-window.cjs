'use strict';

// What the window rows of the saves share: the names of the controls on the screens before a run, the judges of these
// screens, and their pictures. The solo rows are in persistence-solo.cjs and the LAN rows in persistence-lan.cjs. A
// judge returns null or the first violation as text, and it refuses an empty or incomplete record.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const render = require('../../tools/lan-checks/rendered.cjs');
const run = require('./survivors-rendered.cjs');
const {helpers: native} = require('./survivors-headless.cjs');
const campaign = require('./campaign-window.cjs');
const records = require('./persistence-records.cjs');
const {pieces: {judge}} = require('./campaign-prohibitions.cjs');

const {visible, found, extent} = campaign;

// ---------------------------------------------------------------------------------------------------------------
// The names of the controls. A name that ends with "/" is the beginning of several names. `sources` says for each part
// of a path which source file gives the control this name, so a renamed control fails without a window.

const paths = Object.freeze({
  menuStart: 'Menu/Start',
  menuHost: 'Menu/Host',
  menuLoad: 'Menu/Load',
  menuJoin: 'Menu/Join',
  menuSettings: 'Menu/Settings',
  menuQuit: 'Menu/Quit',
  menuProfiles: 'Menu/Profiles',
  menuName: 'Menu/Name',
  address: 'Browser/Address',
  joinAddress: 'Browser/JoinAddress',
  joinCancel: 'Joining/Cancel',
  load: 'Load',
  loadRuns: 'Load/Runs/Rows/',
  loadSaves: 'Load/Saves/Rows/',
  loadReason: 'Load/Reason',
  loadSolo: 'Load/Solo',
  loadHosted: 'Load/Hosted',
  deleteSave: 'Load/DeleteSave',
  deleteRun: 'Load/DeleteRun',
  loadBack: 'Load/Back',
  question: 'Load/Question',
  keep: 'Load/Question/Middle/Card/Lines/Answers/Keep',
  remove: 'Load/Question/Middle/Card/Lines/Answers/Delete',
  notices: 'Notices',
  dismiss: 'Notices/Dismiss',
  runMenu: 'RunMenu',
  targets: 'TargetSelector',
  targetRows: 'TargetSelector/Rows/',
  setup: 'Setup',
  setupName: 'Setup/Name',
  setupRows: 'Setup/Rows/List/',
  setupStart: 'Setup/Start',
  setupReset: 'Setup/Reset',
  setupBack: 'Setup/Back',
});

const scene = name => ['Foundation.tscn', 'name="' + name + '"'];
const focusNames = (file, names) => Object.fromEntries(names.map(name => [name, [file, name + ',']]));
const sources = Object.freeze({
  Load: {
    Load: ['LoadScreen.cs', 'Name = "Load"'],
    Rows: ['LoadListPane.cs', 'Name = "Rows"'],
    Reason: ['LoadScreen.cs', '"Reason"'],
    Question: ['LoadQuestionPane.cs', 'Name = "Question"'],
    Middle: ['LoadQuestionPane.cs', 'Name = "Middle"'],
    Card: ['LoadQuestionPane.cs', 'Name = "Card"'],
    Lines: ['LoadQuestionPane.cs', 'Name = "Lines"'],
    Answers: ['LoadQuestionPane.cs', 'Name = "Answers"'],
    ...focusNames('LoadFocus.cs', ['Runs', 'Saves', 'Solo', 'Hosted', 'DeleteSave', 'DeleteRun', 'Back', 'Keep',
      'Delete']),
  },
  Browser: {Browser: scene('Browser'), Address: scene('Address'), JoinAddress: scene('JoinAddress')},
  Joining: {Joining: ['LoadingScreen.cs', 'Name = "Joining"'], Cancel: ['LoadingScreen.cs', 'Name = "Cancel"']},
  Notices: {Notices: ['NoticePanel.cs', 'Name = "Notices"'], Dismiss: ['NoticePanel.cs', 'Name = "Dismiss"']},
  RunMenu: {RunMenu: ['RunMenuPanel.cs', 'Name = "RunMenu"']},
  TargetSelector: {TargetSelector: ['TargetPanel.cs', 'name: "TargetSelector"'],
    Rows: ['TargetPanel.cs', 'Name = "Rows"']},
  Menu: Object.fromEntries(['Menu', 'Start', 'Host', 'Load', 'Join', 'Settings', 'Quit', 'Profiles', 'Name']
    .map(name => [name, scene(name)])),
  Setup: {
    Setup: ['SetupScreen.cs', 'Name = "Setup"'],
    Name: ['SetupScreen.cs', 'Name = "Name"'],
    Rows: ['SetupScreen.cs', 'Name = "Rows"'],
    List: ['SetupScreen.cs', 'Name = "List"'],
    Start: ['SetupFocus.cs', 'Start,'],
    Reset: ['SetupFocus.cs', 'Reset,'],
    Back: ['SetupFocus.cs', 'Back,'],
  },
});

// The two sizes of the interface contract. The numbers of a draw record count in the small one at both.
const sizes = Object.freeze({small: Object.freeze([1280, 720]), large: Object.freeze([1920, 1080])});

// ---------------------------------------------------------------------------------------------------------------
// Judging one screen.

const Slack = 0.5;
const Screen = Object.freeze({left: 0, top: 0, right: 1280, bottom: 720});
const boxOf = entry => ({left: entry.x - entry.width / 2, right: entry.x + entry.width / 2,
  top: entry.y - entry.height / 2, bottom: entry.y + entry.height / 2});
const inside = (box, region) => box.left >= region.left - Slack && box.top >= region.top - Slack
  && box.right <= region.right + Slack && box.bottom <= region.bottom + Slack;
const crossing = (a, b) => Math.min(a.right, b.right) - Math.max(a.left, b.left) > Slack
  && Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top) > Slack;
const rootOf = name => name.split('/')[0];
const belongs = layer => entry => entry.path === layer || entry.path.startsWith(layer + '/');
const related = (one, other) => one.path.startsWith(other.path + '/') || other.path.startsWith(one.path + '/');
// The red edge of a hit takes no mouse, and what is under it can be read.
const seeThrough = entry => rootOf(entry.path) === 'DamageTint';

const wholeFields = {path: 'string', visible: 'boolean', x: 'number', y: 'number', width: 'number', height: 'number',
  z: 'number', layer: 'number', text: 'string', clipped: 'boolean', interactive: 'boolean'};
const lacking = entry => Object.entries(wholeFields).find(([field, type]) => typeof entry[field] !== type
  || type === 'number' && !Number.isFinite(entry[field]))?.[0]
  ?? ['drawn', 'bounds'].find(field => !Object.hasOwn(entry, field));

/**
 * Null when a screen, or a named part of one, is complete: it shows, no text of it is cut, each button and each field
 * lies inside its panel and the window, no two of them overlap, and no other screen lies over one of them. The clock
 * plate and the sign of the alarm lie above the open run menu on purpose, so they count like every other screen: they
 * may show there, and they may cover no button. A row that a list has scrolled away is not judged. The panels of the
 * camp and of the inventory cut a long title with an ellipsis, as their own contracts say. No other screen may.
 */
const olderPanels = /^(?:InventoryWorkspace|CampWindow|SitePanel|RunHud)\//;
function whole(draw, layer) {
  const shown = visible(draw);
  const mine = shown.filter(belongs(layer));
  if (!mine.length) return layer + ' does not show';
  for (const entry of shown) {
    const field = lacking(entry);
    if (field) return entry.path + ' has no ' + field;
  }
  const drawn = mine.filter(entry => entry.drawn !== null);
  if (!drawn.length) return layer + ' draws nothing';
  const cut = drawn.find(entry => entry.text && entry.clipped && !(entry.shortened === true
    && olderPanels.test(entry.path)));
  if (cut) return cut.path + ' is cut';
  const buttons = drawn.filter(entry => entry.interactive);
  for (const [index, button] of buttons.entries()) {
    const out = button.bounds !== null && !(inside(boxOf(button), button.bounds) && inside(boxOf(button), Screen));
    if (out) return button.path + ' lies outside';
    const other = buttons.slice(index + 1).find(entry => !related(entry, button)
      && crossing(extent(entry), extent(button)));
    if (other) return button.path + ' overlaps ' + other.path;
    const cover = shown.find(entry => rootOf(entry.path) !== rootOf(layer) && !seeThrough(entry) && extent(entry)
      && (entry.z > button.z || entry.z === button.z && entry.layer > button.layer)
      && crossing(extent(entry), extent(button)));
    if (cover) return cover.path + ' lies over ' + button.path;
  }
  return null;
}

// The clock of the world went on while a surface was open: `Real` counts the time of the PC and `World` the one of the
// run. A pause, another run and a sample that lacks a number fail.
const [OpenMs, PlayedMs] = [2000, 1500];
const clockShape = {Run: 'text', Real: 'number', World: 'number'};
const clockWent = judge({before: clockShape, after: clockShape}, ({before, after}) => {
  if (after.Run !== before.Run) return 'another run is open';
  if (after.Real - before.Real < OpenMs) return 'the surface was open for ' + (after.Real - before.Real) + ' ms only';
  const played = after.World - before.World;
  return played < PlayedMs ? 'the clock went on by ' + played + ' ms only' : null;
});
const clockOf = row => ({Run: row.persistence?.RunId, Real: row.nowMilliseconds, World: row.survivors?.World?.Elapsed});

// What is open in a record, as the table "Order of panels and Escape" counts it. `none` stands for nothing.
const openOf = row => ({
  Screen: row.persistence?.Screen,
  Locked: row.persistence?.Screen === 'Setup' && row.persistence.Setup?.Locked === true,
  Question: row.persistence?.Load?.Question ?? 'None',
  Defeat: row.campaign?.Outcome?.Screen === true,
  Menu: row.runMenu?.Open === true ? row.runMenu.Page : 'none',
  Targets: row.campaign?.Targets?.Open === true,
  Map: row.campaign?.Map?.Open === true,
  Panel: row.campWindow?.Site ?? (row.campWindow?.Open === true ? 'camp' : row.inventoryOpen === true ? 'inventory'
    : 'none'),
  Card: row.campaign?.Outcome?.Card === true,
});
const openShape = {Screen: 'text', Locked: 'flag', Question: 'text', Defeat: 'flag', Menu: 'text', Targets: 'flag',
  Map: 'flag', Panel: 'text', Card: 'flag'};
// Where Escape leads from each page of the card. The settings of a save lead back to the saves.
// The pages of the card go back to the page that opened them.
const startScreens = {Menu: 'Menu', Setup: 'Menu', Load: 'Menu', Browser: 'Menu', Joining: 'Browser'};
function wantedAfter(open) {
  if (open.Question !== 'None') return {...open, Question: 'None'};
  if (open.Defeat || open.Menu === 'Saving') return open;
  if (open.Menu !== 'none') {
    const first = Object.hasOwn(startScreens, open.Screen) ? 'Settings' : 'Main';
    return {...open, Menu: [first, 'ExitFailed'].includes(open.Menu) ? 'none' : first};
  }
  if (open.Targets) return {...open, Targets: false};
  if (open.Map) return {...open, Map: false};
  if (open.Panel !== 'none') return {...open, Panel: 'none'};
  if (open.Locked) return {...open, Screen: 'Load', Locked: false};
  if (Object.hasOwn(startScreens, open.Screen)) return {...open, Screen: startScreens[open.Screen]};
  return {...open, Menu: 'Main'};
}

// Escape did exactly the one step of the table, and everything else stayed as it was.
const escapeStep = judge({before: openShape, after: openShape}, ({before, after}) => {
  const wanted = wantedAfter(before);
  const wrong = Object.keys(openShape).find(name => after[name] !== wanted[name]);
  return wrong ? 'after Escape ' + wrong + ' is ' + after[wrong] + ' and not ' + wanted[wrong] : null;
});

// The six facts of a save (D-09) in its row: kind, day, time, name of the run, result and whether it can be loaded.
const factPattern = new RegExp('^(Manual save|Autosave|Exit save) · Day (\\d+)(?: night)? \\| (\\d{4}-\\d\\d-\\d\\d \\d\\d:\\d\\d) '
  + '\\| (.+) · (In progress|Victory) · (Compatible|Damaged|Incompatible)$');
function sixFacts(row) {
  if (typeof row !== 'string' || !row) return 'there is no row';
  const facts = factPattern.exec(row);
  if (!facts) return 'the row has not its six facts: ' + row;
  return facts[4].trim() ? null : 'the row names no run';
}

// The three looks of a start screen: where the focus is, its main button, and the row that is selected. The row counts
// in the lists of Load only. The rectangles are for the eyes in 09-22: this judge proves that all of them are there and
// that they are three places.
const mainButtons = {Menu: paths.menuStart, Setup: paths.setupStart, Load: paths.loadSolo};
function selectedRow(draw) {
  const text = draw.input.persistence?.Load?.Row;
  if (!text) return null;
  return rowsOf(draw, paths.loadSaves).find(entry => rowText(draw, entry.path) === text) ?? null;
}
// The rows of a list on the Load screen from the top, without what is scrolled away.
const rowsOf = (draw, list) => visible(draw).filter(entry => entry.path.startsWith(list) && extent(entry)
  && /^\d+$/.test(entry.path.slice(list.length))).sort((one, other) => one.y - other.y);
// The words of one row of a list, as the record of the Load screen writes them.
const rowText = (draw, row) => ['Top/First', 'Top/Right', 'Second'].map(name =>
  found(draw, row + '/Lines/' + name)?.text ?? '').join(' | ');
const place = entry => entry && {path: entry.path, ...boxOf(entry)};
function looksOf(draw) {
  const screen = draw?.input?.persistence?.Screen;
  const looks = {focus: visible(draw).find(entry => entry.focused), main: found(draw, mainButtons[screen]),
    ...screen === 'Load' ? {selected: selectedRow(draw)} : {}};
  return Object.fromEntries(Object.entries(looks).map(([name, entry]) => [name, place(entry) ?? null]));
}
function threeLooks(draw) {
  const looks = looksOf(draw);
  const missing = Object.keys(looks).find(name => !looks[name]);
  if (missing) return 'the screen shows no ' + missing;
  const places = Object.entries(looks).map(([name, {path}]) => [path, name]);
  const twice = places.find(([path], index) => places.slice(index + 1).some(([other]) => other === path));
  return twice ? twice[1] + ' has the place of another look' : null;
}

// The list of the targets shows the rows of the record in their order, and the own survivor stands beside it.
const [BodyWidth, BodyHeight] = [32, 96];
function selectorRows(draw) {
  const {Open, Rows} = draw?.input?.campaign?.Targets ?? {};
  if (Open !== true || !Rows?.length) return 'the record has no open list';
  const panel = found(draw, paths.targets);
  if (!panel) return 'the list does not show';
  const texts = visible(draw).filter(entry => entry.path.startsWith(paths.targetRows) && entry.text && extent(entry))
    .sort((one, other) => one.y - other.y).map(entry => entry.text);
  const wrong = Rows.findIndex((row, index) => texts[index] !== row.Text);
  if (wrong >= 0 || texts.length !== Rows.length) return 'the list shows ' + texts.join(', ');
  const own = draw.actors?.find(actor => actor.local === true);
  if (!own) return 'the draw has no own survivor';
  const body = {left: own.screenX - BodyWidth / 2, right: own.screenX + BodyWidth / 2, top: own.screenY - BodyHeight,
    bottom: own.screenY};
  return crossing(body, boxOf(panel)) ? 'the list covers the own survivor' : null;
}

/**
 * Null when a text of a layer is the text `key` of the catalog `rows`, with any words in the place of a placeholder.
 * The rows are the ones that the game reads, so another text for the same key fails.
 */
function says(draw, layer, key, rows) {
  const row = rows?.find(({id}) => id === key);
  if (!row) throw new Error('PERSISTENCE_TEXT the catalog has no ' + key);
  const words = row.text.split(/\{[A-Za-z]+\}/).map(part => part.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'));
  if (!words.some(part => /\p{L}/u.test(part))) throw new Error('PERSISTENCE_TEXT ' + key + ' has no words');
  const whole = new RegExp('^' + words.join('[^]+?') + '$', 'u');
  return visible(draw).some(entry => belongs(layer)(entry) && extent(entry) && whole.test(entry.text ?? '')) ? null
    : layer + ' does not say ' + key;
}

// ---------------------------------------------------------------------------------------------------------------
// What a player sees of a danger while a panel is open and the sound is off (UX-06, A-34).

const lowerBand = {top: 646, bottom: 718};
const clockText = 'RunHud/ClockBackplate/Clock';
const noticesOf = draw => visible(draw).filter(entry => entry.path.startsWith(paths.notices + '/') && entry.text
  && extent(entry));
const inBand = entry => { const {top, bottom} = extent(entry); return top >= lowerBand.top && bottom <= lowerBand.bottom; };
const hitShown = draw => visible(draw).some(entry => /^DamageTint(?:\/HealthPulse)?$/.test(entry.path) && extent(entry));

/**
 * Null when a draw with an open inventory shows a warning: `hit` on the own survivor, `dusk` before the night, or
 * `lost` with the name of the player who is gone. `rows` are the texts that the game reads.
 */
function warned(draw, kind, rows, name = null) {
  if (draw?.input?.inventoryOpen !== true) return 'the inventory is not open';
  if (kind === 'hit') return hitShown(draw) ? null : 'no edge of the view and no health meter shows the hit';
  if (kind === 'dusk') {
    const clock = found(draw, clockText);
    if (!clock || !extent(clock)) return 'no clock shows';
    if (says(draw, 'RunHud', 'campaign.clock.night-close', rows)) return 'the clock says ' + clock.text;
    return clock.clipped ? 'the clock is cut' : inBand(clock) ? null : 'the clock is not in the bottom row';
  }
  if (kind !== 'lost') throw new Error('PERSISTENCE_WARNING ' + kind);
  if (!name) return 'no name is given';
  const wanted = rows.find(({id}) => id === 'notice.lost').text.replace('{name}', name);
  const entry = noticesOf(draw).find(({text}) => text === wanted);
  if (!entry) return 'nobody reads "' + wanted + '"';
  return entry.clipped ? 'the notice is cut' : inBand(entry) ? null : 'the notice is not in the bottom row';
}

/**
 * Null when the draws after an event tell the player nothing that the draw before it did not show: no notice, no other
 * words of the clock and no alarm sign.
 */
function stillQuiet(before, draws) {
  if (!before || !draws?.length) return 'no draw was judged';
  const told = draw => new Set([...noticesOf(draw), ...visible(draw).filter(entry => entry.text && extent(entry)
    && (entry.path === clockText || entry.path.startsWith('AlarmSign')))].map(({text}) => text));
  const known = told(before);
  for (const draw of draws) {
    const news = [...told(draw)].find(text => !known.has(text));
    if (news) return 'the player reads "' + news + '"';
  }
  return null;
}

// ---------------------------------------------------------------------------------------------------------------
// What players on the LAN see of each other.

/**
 * Null when another player stands in the view with this name over its head. The label is in the middle over it and
 * begins with the place of the player, such as "P2".
 */
const LabelSlack = 1;
function labelled(draw, name) {
  const other = draw?.actors?.find(actor => actor.local === false && /^P\d · /.test(actor.nameText ?? '')
    && actor.nameText.slice(5) === name);
  if (!other) return 'nobody has the name ' + name;
  if (!other.visible || !other.insideCamera) return name + ' is not in the view';
  return Math.abs(other.nameX - other.screenX) <= LabelSlack ? null : 'the name is not over ' + name;
}

/** Null when the run menu shows the name of the run and, only for its host, where others can join it. */
function addressLine(draw, name, host) {
  const texts = visible(draw).filter(entry => belongs(paths.runMenu)(entry) && entry.text && extent(entry));
  if (!texts.length) return 'the run menu does not show';
  const line = texts.map(({text}) => /Address for manual join: (.*)/s.exec(text)?.[1]).find(text => text !== undefined);
  if (!host) return line === undefined ? null : 'a guest reads the address ' + line;
  if (!texts.some(({text}) => text.split('\n')[0] === name)) return 'the run menu does not name the run';
  return /^\d{1,3}(?:\.\d{1,3}){3}\b/.test(line ?? '') ? null : 'no address shows';
}

const joinSteps = ['Connecting', 'Receiving', 'Ready'];
/** What a draw of the loading screen shows. */
const joinLook = draw => ({progress: draw.input.persistence.Join.Progress, name: draw.input.persistence.Join.Name,
  texts: visible(draw).filter(entry => belongs('Joining')(entry) && extent(entry) && entry.text).map(({text}) => text),
  cancel: found(draw, paths.joinCancel)?.disabled === false, fault: whole(draw, 'Joining')});

/**
 * Null when each draw of a loading screen names the run and offers Cancel, and when the steps come in their order.
 * A step can be over between two draws, so `least` of the three are enough.
 */
const joinShown = (looks, name, least = 2) => {
  if (!looks?.length) return 'no loading screen was drawn';
  for (const {progress, texts, cancel, fault} of looks) {
    if (fault) return fault;
    if (!joinSteps.includes(progress)) return 'the step is ' + progress;
    if (!texts.some(text => text.includes(name))) return 'the loading screen does not name the run';
    if (!cancel) return 'the loading screen has no Cancel';
  }
  const seen = looks.map(({progress}) => joinSteps.indexOf(progress));
  if (seen.some((step, index) => index && step < seen[index - 1])) return 'a step comes again';
  return new Set(seen).size >= least ? null : 'only the step ' + looks[0].progress + ' shows';
};

/**
 * Null when a guest reads that its host is silent, then loses its panels, and then stands in the main menu with one
 * message that stays the same. `looks` are its draws from the loss on.
 */
function hostLost(looks, rows) {
  const {text} = rows.find(({id}) => id === 'join.host-lost');
  const told = looks?.findIndex(look => look.told) ?? -1;
  if (told < 0) return 'the guest never reads that its host is silent';
  const menu = looks.findIndex(look => look.screen === 'Menu');
  if (menu < 0) return 'the guest never comes to the main menu';
  if (menu < told) return 'the menu comes before the notice';
  if (looks.slice(menu).some(look => look.inventory)) return 'a panel is open in the main menu';
  const other = looks.slice(menu).find(look => look.screen !== 'Menu' || look.message !== text);
  if (other) return 'the main menu says "' + other.message + '"';
  return looks.slice(menu).some(look => look.told) ? 'the notice stands in the main menu too' : null;
}

// ---------------------------------------------------------------------------------------------------------------
// Players without a window.

/**
 * Starts one more player of a row without a window, so two windows are enough for a row with three players. It has a
 * folder of its own below the one of the run. `project` is another copy of the game and `port` another place. The
 * drivers without a window move it: `quietOf(state)` is the state for their functions.
 */
function quietOf(state, {project = state.project, port = state.port} = {}) {
  if (!state.quiet) {
    const directory = path.join(state.directory, 'quiet');
    fs.mkdirSync(directory);
    state.quiet = {directory, peers: [], launches: []};
  }
  const {quiet} = state;
  return {...state, directory: quiet.directory, project, port, rendered: false, windowSize: undefined,
    get peers() { return quiet.peers; }, set peers(list) { quiet.peers = list; }, launches: quiet.launches};
}
const quietPeer = (state, role, options) => native.launch(quietOf(state, options), role);

/** Ends the players without a window. Their processes stay in the count of the group. */
async function dismissQuiet(state) {
  if (!state.quiet) return;
  const ended = [...state.quiet.peers];
  try { await native.close({...quietOf(state), peers: ended, rendered: true}); }
  finally {
    (state.launches ??= []).push(...ended, ...state.quiet.launches.splice(0));
    state.quiet.peers = [];
  }
}

// ---------------------------------------------------------------------------------------------------------------
// Prepared saves.

/**
 * Writes one more save file in the form of a real one: `base` is the content of a save of the game, and `changes` go
 * into its header. `damaged` cuts the file in its middle, so its check sum no longer fits.
 */
function addSave(folder, base, {damaged = false, ...changes}) {
  const header = {...base.header, ...changes};
  const bytes = records.writeSave(header, base.body);
  const name = String(header.sequence).padStart(8, '0') + '-' + header.kind + '.kzsave';
  const file = path.join(folder, header.runId, name);
  fs.mkdirSync(path.dirname(file), {recursive: true});
  fs.writeFileSync(file, damaged ? bytes.subarray(0, Math.floor(bytes.length / 2)) : bytes, {flag: 'wx'});
  fs.utimesSync(file, header.savedAt, header.savedAt);
  return {file, header, row: records.saveRow(header, damaged ? 'Damaged' : header.compatibility
    !== base.header.compatibility ? 'Incompatible' : 'Compatible')};
}

// ---------------------------------------------------------------------------------------------------------------
// Pictures of a screen without a run.

/** What a rule says about a draw: null for good, else the reason. True and null are good, false has no words. */
const verdict = value => value === null || value === true ? null : typeof value === 'string' ? value : 'its state';

/**
 * Takes the picture of a screen when all named parts of it are whole and the rule holds. The picture of the older drivers
 * needs a run. This one is also for the screens of the main menu, and it proves whether a run is open.
 */
async function screenPicture(state, peer, label, layer, rule = () => null, running = false) {
  let why = 'no draw';
  const good = draw => {
    const open = !!draw.input.survivors;
    why = open !== running ? open ? 'a run is open' : 'no run is open'
      : [layer].flat().reduce((found, part) => found ?? whole(draw, part), null) ?? verdict(rule(draw.input, draw));
    return why === null;
  };
  try { await run.after(peer, good, label); }
  catch (error) {
    error.message += ' (' + label + ': ' + why + ')';
    throw error;
  }
  const {state: draw, image} = await render.capture(state, peer, label);
  assert.equal(draw.role, peer.role);
  assert.equal(draw.profile, peer.profile);
  run.requireSize(peer, draw);
  assert(good(draw), label + ' changed before its image: ' + why);
  assert.match(image.sha256, /^[\da-f]{64}$/);
  return {draw, image};
}

/** The texts that the game of this row reads: the file in its own copy. */
const gameTexts = state => JSON.parse(fs.readFileSync(path.join(state.project, 'content/text/en.json'), 'utf8')).rows;

const rowOf = header => records.saveRow(header);

module.exports = {rowOf, paths, sources, sizes, whole, verdict, screenPicture, boxOf, rootOf, belongs, visible, found, extent,
  clockWent, clockOf, OpenMs, escapeStep, openOf, sixFacts, threeLooks, looksOf, rowText, rowsOf, selectorRows, says, addSave,
  warned, stillQuiet, labelled, addressLine, joinLook, joinShown, hostLost, quietOf, quietPeer, dismissQuiet, gameTexts};
