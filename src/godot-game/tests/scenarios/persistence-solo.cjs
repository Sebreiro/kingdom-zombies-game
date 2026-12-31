'use strict';

// The window rows of the saves for one player. Every key and every click is a physical one in the owned window. The
// names, the judges and the pictures are in persistence-window.cjs.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const {WINDOWS_KEYS, LEAVE_STEPS} = require('../../tools/gameplay-checks/run-menu.cjs');
const run = require('./survivors-rendered.cjs');
const {helpers: native} = require('./survivors-headless.cjs');
const {helpers: base} = require('./campaign-headless.cjs');
const {helpers: solo} = require('./camp-solo.cjs');
const {helpers: fights} = require('./campaign-solo.cjs');
const campaign = require('./campaign-window.cjs');
const session = require('./persistence-session.cjs');
const {readSave, savesIn, hashes, runRow} = require('./persistence-records.cjs');
const exits = require('./persistence/exit.cjs');
const window = require('./persistence-window.cjs');

const {key} = run;
const {requireRule, reading} = base;
const {paths, whole, screenPicture, visible, found, extent, openOf, escapeStep, clockOf, clockWent, selectorRows,
  rowText, rowsOf} = window;
const {after, shot, clickedOnly, ownFacts} = campaign;
const [Tab, Up, Down, Left, Delete] = [9, 38, 40, 37, 46];

const at = state => state.peers[0];
const started = state => { [state.steps, state.earlierSteps] = [[], []]; return state.input.records.length; };
const press = (state, peer, name) => run.choose(state, peer, entry => entry.path === name);
const focused = (draw, name) => found(draw, name)?.focused === true;
const screenOf = row => row.persistence?.Screen;
const page = name => row => row.runMenu?.Open === true && row.runMenu.Page === name;
const row = peer => run.last(peer).input;
const all = (...rules) => rules.reduce((why, rule) => why ?? rule(), null);

/** Presses a key and waits for what it does. */
async function keyTo(state, peer, code, rule, label) {
  const before = run.last(peer).drawFrame;
  await run.tap(state, peer, code);
  return after(peer, rule, label, before);
}

/** Escape does the one step of the table and nothing else. */
async function escape(state, peer, label) {
  const before = openOf(row(peer));
  let later = null;
  try {
    return await keyTo(state, peer, key.escape, next => {
      later = openOf(next);
      return escapeStep({before, after: later}) === null;
    }, 'Escape ' + label);
  } catch (error) {
    requireRule('escapeStep ' + label, escapeStep({before, after: later ?? openOf(row(peer))}));
    throw error;
  }
}

/** Goes with Tab to a control. A screen has fewer than twenty places for the focus. */
async function tabTo(state, peer, name) {
  for (let count = 0; !focused(run.last(peer), name); count++) {
    if (count > 20) throw new Error('PERSISTENCE_TAB does not reach ' + name);
    const before = run.last(peer).drawFrame;
    await run.tap(state, peer, Tab);
    await run.after(peer, () => true, 'the frame after Tab', before + 1);
  }
}

/** Writes a text over what a field holds. The field has the focus already. */
async function write(state, peer, text) {
  await run.press(state, peer, key.control, true);
  try { await run.tap(state, peer, 65); }
  finally { await run.press(state, peer, key.control, false); }
  if (text) await run.send(state, peer, {action: 'text', text});
  else await run.tap(state, peer, Delete);
}

// ---------------------------------------------------------------------------------------------------------------
// The settings card with its pages, in the main menu and in a run.

/** Goes down the page Controls until `take(label, rule)` has a picture of each of its rows, then back one page. */
const MostControlPictures = 5;
async function controlRows(state, peer, take) {
  const {menu, reach, Down: down} = campaign.menuKeys(state, peer);
  const names = campaign.controlNames;
  const pictures = [];
  for (let next = 0; next < names.length;) {
    if (pictures.length === MostControlPictures) throw new Error('PERSISTENCE_CONTROLS shows no ' + names[next]);
    const picture = await take('controls-' + (pictures.length + 1), (record, draw) => page('Controls')(record)
      && campaign.wholeControlRows(draw).some(({action}) => action === names[next]) || 'no ' + names[next]);
    pictures.push(picture);
    const rows = campaign.wholeControlRows(picture.draw);
    next = names.indexOf(rows.at(-1).action) + 1;
    // The row of the focus becomes the lowest one, so the next picture begins right after this one.
    const wanted = names[Math.min(next + rows.length, names.length) - 1];
    for (let count = 0; next < names.length && menu().BindingAction !== wanted; count++) {
      if (count > names.length) throw new Error('PERSISTENCE_CONTROLS the focus never reaches ' + wanted);
      const {BindingAction} = menu();
      await reach(down, now => now.BindingAction !== BindingAction, 'Down leaves ' + BindingAction);
    }
  }
  return pictures;
}

// ---------------------------------------------------------------------------------------------------------------
// persistence.solo.screens

const shortName = 'Survivor';
const wideName = '\u5e9f\u571f'.repeat(20);
const profileName = '\u68ee\u6797\u5b88\u671b'.repeat(10);
const runName = '\u041b\u0430\u0433\u0435\u0440\u044c \u0437\u0438\u043c\u044b \u96ea';
const setupOrder = ['Name', 'StartNight', 'DayLength', 'NightLength', 'StageDays', 'NightWaves', 'RetaliationWaves',
  'Start', 'Reset', 'Back'];
const field = name => paths.setupRows + name + '/Field';
const setupOf = record => record.persistence.Setup;

/** The picture of a screen of the main menu with its three looks, whose rectangles go into the record of the row. */
async function looked(state, peer, label, layer, looks, rule = () => null) {
  const picture = await screenPicture(state, peer, 'screens-' + label, layer, (record, draw) => all(
    () => window.verdict(rule(record, draw)), () => window.threeLooks(draw)));
  looks[label] = window.looksOf(picture.draw);
  return picture;
}

async function rename(state, peer, name) {
  await press(state, peer, paths.menuName);
  await write(state, peer, name);
  await keyTo(state, peer, key.enter, record => record.profile?.DisplayName === name, 'Enter keeps the name');
}

async function nameProfile(state, peer, looks) {
  await rename(state, peer, profileName);
  await tabTo(state, peer, paths.menuSettings);
  return looked(state, peer, 'menu', 'Menu', looks, (record, draw) => found(draw, paths.menuProfiles)?.text
    .includes(profileName) || 'the name is not whole');
}

async function settingsByKeys(state, peer) {
  const {reach, to, Enter} = campaign.menuKeys(state, peer);
  const take = (label, rule) => screenPicture(state, peer, 'screens-' + label, paths.runMenu, rule);
  await tabTo(state, peer, paths.menuSettings);
  await reach(Enter, now => now.Open && now.Page === 'Settings', 'the settings of the main menu');
  const pictures = [await take('settings', page('Settings'))];
  for (const name of ['Sound', 'Picture', 'Controls']) {
    await to('Settings', name);
    await reach(Enter, now => now.Page === name, 'the page ' + name);
    if (name === 'Controls') {
      const rows = await controlRows(state, peer, take);
      requireRule('controlsShown', campaign.controlsShown(rows.map(({draw}) => draw)));
      pictures.push(...rows);
    } else pictures.push(await take(name.toLowerCase(), page(name)));
    await escape(state, peer, 'leaves the page ' + name);
  }
  await escape(state, peer, 'leaves the settings');
  await escape(state, peer, 'in the main menu does nothing');
  return pictures;
}

async function settingsByMouse(state, peer) {
  await press(state, peer, paths.menuSettings);
  await after(peer, page('Settings'), 'a click on Settings', 0);
  for (const name of ['Sound', 'Picture', 'Controls']) {
    await run.choose(state, peer, run.named(name));
    await after(peer, page(name), 'a click on ' + name, 0);
    await run.choose(state, peer, run.named('Back'));
    await after(peer, page('Settings'), 'a click on Back', 0);
  }
  await run.choose(state, peer, run.named('Back'));
  await after(peer, record => screenOf(record) === 'Menu' && !record.runMenu.Open, 'the main menu', 0);
}

// The form with the keyboard only, but for the two buttons that are for the mouse.
async function fillSettings(state, peer, looks) {
  const setup = () => setupOf(row(peer));
  await tabTo(state, peer, paths.menuStart);
  await keyTo(state, peer, key.enter, record => screenOf(record) === 'Setup' && setupOf(record).Focused === 'Start',
    'Enter opens the run settings');
  const shipped = {...setup().Values};
  // Reset is a place for the focus only while something is changed.
  const days = Number(shipped.StageDays);
  await tabTo(state, peer, field('StageDays'));
  await keyTo(state, peer, Up, record => Number(setupOf(record).Values.StageDays) === days + 1, 'Up adds one step');
  const order = [];
  for (const _ of setupOrder) {
    const {Focused} = setup();
    order.push(Focused);
    await keyTo(state, peer, Tab, record => setupOf(record).Focused !== Focused, 'Tab leaves ' + Focused);
  }
  const from = order.indexOf('Name');
  assert.deepEqual([...order.slice(from), ...order.slice(0, from)], setupOrder, 'Tab reaches every row in its order');

  await tabTo(state, peer, paths.setupName);
  await write(state, peer, runName);
  await keyTo(state, peer, key.enter, record => setupOf(record).Name === runName, 'the name of the run');
  await tabTo(state, peer, field('StageDays'));
  await keyTo(state, peer, Down, record => Number(setupOf(record).Values.StageDays) === days, 'Down takes one step');
  for (const [name, wanted] of [['Plus', days + 1], ['Minus', days]]) {
    await press(state, peer, paths.setupRows + 'StageDays/' + name);
    await after(peer, record => Number(setupOf(record).Values.StageDays) === wanted, name + ' changes one step', 0);
  }
  await tabTo(state, peer, field('DayLength'));
  await write(state, peer, '29.5');
  await keyTo(state, peer, Tab, record => setupOf(record).Values.DayLength === '29.5' && setupOf(record).CanStart,
    'half a minute stays as it was typed');
  await write(state, peer, '');
  await after(peer, record => setupOf(record).Values.NightLength === '', 'an empty field', 0);
  const wrong = await looked(state, peer, 'setup-wrong', paths.setup, looks, (record, draw) => !setupOf(record).CanStart
    && setupOf(record).Errors.length === 1 && found(draw, paths.setupStart).disabled === true || 'Start is not locked');
  await tabTo(state, peer, paths.setupReset);
  await keyTo(state, peer, key.enter, record => JSON.stringify(setupOf(record).Values) === JSON.stringify(shipped),
    'Reset brings the values back');
  assert.equal(setup().Name, runName, 'Reset leaves the name alone');
  await tabTo(state, peer, paths.setupName);
  const clean = await looked(state, peer, 'setup-clean', paths.setup, looks, record => setupOf(record).CanStart
    && !setupOf(record).Errors.length || 'the form has an error');
  await tabTo(state, peer, paths.setupStart);
  await keyTo(state, peer, key.enter, record => record.ready && screenOf(record) === 'World'
    && !!record.survivors?.World, 'the run with its settings');
  assert.equal(row(peer).persistence.RunName, runName, 'the name of the run');
  return [wrong, clean];
}

const inMenu = record => screenOf(record) === 'Menu' && !record.survivors && !record.runMenu?.Open;
const shows = (draw, layer) => whole(draw, layer) ?? true;

/** Chooses Save game with the keys and waits for the end of the save. The menu stays open. */
async function saveByMenu(state, peer) {
  const {reach, to, Enter} = campaign.menuKeys(state, peer);
  if (!row(peer).runMenu.Open) await reach(key.escape, now => now.Open && now.Page === 'Main', 'the in-run menu');
  await to('Main', 'Save');
  const {Number: number} = row(peer).persistence.Save;
  await run.tap(state, peer, Enter);
  return number;
}
const saved = (peer, number) => after(peer, record => record.persistence.Save.Number > number
  && record.persistence.Save.Progress === 'Done', 'the end of the save', 0);

/** Goes to the question before leaving and says yes. It does not wait for the end of the run. */
async function askToLeave(state, peer) {
  for (const step of LEAVE_STEPS) {
    const before = run.last(peer).drawFrame;
    await run.tap(state, peer, WINDOWS_KEYS[step.key]);
    if (step !== LEAVE_STEPS.at(-1)) await after(peer, record => step.reached(record.runMenu), step.state, before);
  }
}

const failedNotice = record => record.persistence.Notices.some(({Type}) => Type === 'SaveFailed');

/**
 * A save whose folder breaks while it runs. Only a failed save has the button Dismiss, and the in-run menu takes the
 * notice away when it closes. So the save waits before its file moves until the menu is closed.
 */
async function dismissFailure(state, peer) {
  const folder = session.savesOf(state, 'solo');
  const before = hashes(folder);
  exits.tell(peer, 'save.hold', 'whole');
  await saveByMenu(state, peer);
  await after(peer, () => exits.answered(peer), 'the save that waits before its end', 0);
  await escape(state, peer, 'closes the in-run menu over a save');
  const picture = await exits.withBrokenFolder(folder, async kept => {
    exits.release(peer);
    const failed = await shot(state, peer, 'screens-save-failed', (record, draw) => failedNotice(record)
      && !!found(draw, paths.dismiss) && shows(draw, paths.notices));
    await press(state, peer, paths.dismiss);
    await after(peer, (record, draw) => !failedNotice(record) && !found(draw, paths.dismiss),
      'Dismiss takes the notice away', 0);
    // The file that never moved stays in the folder that this row took away. No later check may count it.
    for (const name of fs.readdirSync(kept, {recursive: true}).filter(entry => entry.endsWith('.tmp'))) {
      fs.rmSync(path.join(kept, name));
    }
    return failed;
  });
  assert.deepEqual(hashes(folder), before, 'a failed save changes no file');
  return picture;
}

async function saveAndLeave(state, peer) {
  await saved(peer, await saveByMenu(state, peer));
  await escape(state, peer, 'closes the in-run menu');
  const notice = await shot(state, peer, 'screens-saved', (record, draw) => record.persistence.Notices.length > 0
    && shows(draw, paths.notices));
  const failed = await dismissFailure(state, peer);
  await saved(peer, await saveByMenu(state, peer));
  await escape(state, peer, 'closes the in-run menu again');
  exits.tell(peer, 'save.hold', 'half');
  await askToLeave(state, peer);
  await after(peer, record => page('Saving')(record) && exits.answered(peer), 'the held exit save', 0);
  const saving = await shot(state, peer, 'screens-saving', (record, draw) => page('Saving')(record)
    && shows(draw, paths.runMenu));
  await escape(state, peer, 'does nothing while the run is saved');
  exits.release(peer);
  await after(peer, inMenu, 'the main menu after the save', 0);
  return [notice, failed, saving];
}

// The newest save of the row, and four more files beside it that only the row knows.
function prepareSaves(state) {
  const folder = session.savesOf(state, 'solo');
  const [runId] = Object.keys(hashes(folder)).map(file => file.split('/')[0]);
  const own = savesIn(path.join(folder, runId)).map(({file}) => ({file, ...readSave(file)}));
  const content = own.at(-1);
  const [other, wide] = ['a'.repeat(32), 'c'.repeat(32)];
  const {savedAt} = content.header;
  const add = changes => window.addSave(folder, content, {kind: 'manual', runName: 'Second camp', runId: other,
    savedAt: savedAt - 600, sequence: 1, ...changes});
  const added = {good: add({}), damaged: add({damaged: true, sequence: 2, savedAt: savedAt - 500}),
    foreign: add({sequence: 3, savedAt: savedAt - 400, compatibility: content.header.compatibility + 1,
      release: '1.0.0'}), wide: add({runId: wide, runName: wideName, savedAt: savedAt - 900})};
  return {folder, runId, own, added};
}

const loadOf = record => record.persistence.Load;
const asks = record => (loadOf(record).Question ?? 'None') !== 'None';
const listRows = (draw, list) => rowsOf(draw, list).map(entry => rowText(draw, entry.path));

// Runs left, saves right, the newest first, and each save with its six facts.
function listShows(draw, runs, saves) {
  const [left, right] = [listRows(draw, paths.loadRuns), listRows(draw, paths.loadSaves)];
  const place = Math.max(...listBoxes(draw, paths.loadRuns).map(box => box.right));
  if (!(place < Math.min(...listBoxes(draw, paths.loadSaves).map(box => box.left)))) return 'the runs are not left';
  if (JSON.stringify(left) !== JSON.stringify(runs)) return 'the runs are ' + JSON.stringify(left);
  if (JSON.stringify(right) !== JSON.stringify(saves)) return 'the saves are ' + JSON.stringify(right);
  return right.map(window.sixFacts).find(Boolean) ?? null;
}
const listBoxes = (draw, list) => rowsOf(draw, list).map(window.boxOf);

const newestFirst = headers => [...headers].sort((one, other) => other.header.savedAt - one.header.savedAt
  || other.header.sequence - one.header.sequence);

async function openLoad(state, peer) {
  await press(state, peer, paths.menuLoad);
  return after(peer, record => screenOf(record) === 'Load' && loadOf(record).Reading === false, 'the list of the saves',
    0);
}

async function loadScreen(state, peer, prepared, looks) {
  const {added, own, folder} = prepared;
  const ownRows = newestFirst(own.map(({file, header}) => ({file, header})));
  const second = newestFirst([added.good, added.damaged, added.foreign]);
  // A run whose newest save cannot be loaded still tells its day and its number of saves.
  const runs = [runRow(ownRows[0].header, own.length), runRow(second[0].header, second.length),
    runRow(added.wide.header, 1)];
  await openLoad(state, peer);
  // The save list has the focus first, so its row would be two looks at once. Load hosted takes the focus.
  await tabTo(state, peer, paths.loadHosted);
  const pictures = [await looked(state, peer, 'load', paths.load, looks, (record, draw) => listShows(draw, runs,
    ownRows.map(({header}) => window.rowOf(header))))];
  await keyTo(state, peer, Left, record => loadOf(record).Focused === 'Runs', 'Left goes to the runs');
  await keyTo(state, peer, Down, record => loadOf(record).Selected?.RunId === second[0].header.runId,
    'Down selects the second run');
  for (const [name, entry] of [['foreign', added.foreign], ['damaged', added.damaged]]) {
    await selectByMouse(state, peer, entry.row);
    pictures.push(await screenPicture(state, peer, 'screens-load-' + name, paths.load, (record, draw) => all(
      () => listShows(draw, runs, second.map(({row: text}) => text)),
      () => found(draw, paths.loadReason)?.text ? null : 'no reason shows',
      () => [paths.loadSolo, paths.loadHosted].every(button => found(draw, button)?.disabled === true) ? null
        : 'a button to load still works')));
  }

  // The question holds all input. Keep and Escape change nothing, and Delete takes one file away.
  const before = hashes(folder);
  await keyTo(state, peer, Delete, record => asks(record), 'the question for a save');
  pictures.push(await screenPicture(state, peer, 'screens-question', paths.question, (record, draw) =>
    focused(draw, paths.keep) || 'Keep has no focus'));
  await escape(state, peer, 'keeps the save');
  await press(state, peer, paths.deleteSave);
  await after(peer, record => asks(record), 'the question again', 0);
  await press(state, peer, paths.keep);
  await after(peer, record => !asks(record), 'Keep closes the question', 0);
  assert.deepEqual(hashes(folder), before, 'Keep changes no file');
  await press(state, peer, paths.deleteSave);
  await after(peer, record => asks(record), 'the question once more', 0);
  await press(state, peer, paths.remove);
  await after(peer, record => !asks(record) && loadOf(record).Saves === second.length - 1,
    'the save is gone', 0);
  const gone = path.relative(folder, added.damaged.file).split(path.sep).join('/');
  const {[gone]: lost, ...kept} = before;
  assert(lost, 'the damaged save was there');
  assert.deepEqual(hashes(folder), kept, 'only this file is gone');
  return pictures;
}

/** Clicks the row of a save with this text. */
async function selectByMouse(state, peer, text) {
  const rowWith = draw => rowsOf(draw, paths.loadSaves).find(entry => rowText(draw, entry.path) === text);
  await run.click(state, peer, rowWith(await run.after(peer, draw => !!rowWith(draw), 'the row ' + text)));
  await after(peer, record => loadOf(record).Row === text, 'a click selects ' + text, 0);
}

async function loadAndFail(state, peer, {folder, own, runId}) {
  const last = newestFirst(own)[0].header;
  await keyTo(state, peer, Left, record => loadOf(record).Focused === 'Runs', 'Left goes to the runs again');
  await keyTo(state, peer, Up, record => loadOf(record).Selected?.RunId === runId, 'Up selects the first run');
  await selectByMouse(state, peer, window.rowOf(last));
  await press(state, peer, paths.loadSolo);
  await after(peer, record => screenOf(record) === 'Setup' && setupOf(record).Locked, 'the locked settings', 0);
  await press(state, peer, paths.setupStart);
  await after(peer, record => record.ready && screenOf(record) === 'World' && !!record.survivors?.World,
    'the loaded run', 0);
  const failed = await exits.withBrokenFolder(folder, async () => {
    await askToLeave(state, peer);
    await after(peer, page('ExitFailed'), 'the page after a failed save', 0);
    const picture = await shot(state, peer, 'screens-exit-failed', (record, draw) => page('ExitFailed')(record)
      && ['Retry', 'ReturnToPlay', 'LeaveUnsaved'].every(name => visible(draw).some(run.named(name)))
      && shows(draw, paths.runMenu));
    await run.choose(state, peer, run.named('ReturnToPlay'));
    await after(peer, record => !record.runMenu.Open && !!record.survivors, 'play goes on', 0);
    return picture;
  });
  await askToLeave(state, peer);
  await after(peer, inMenu, 'the main menu after the repaired folder', 0);
  return failed;
}

async function screensCase(state) {
  const peer = at(state), start = started(state), looks = {};
  await run.focus(state, peer);
  const pictures = [await nameProfile(state, peer, looks), ...await settingsByKeys(state, peer)];
  await settingsByMouse(state, peer);
  await press(state, peer, paths.menuStart);
  await after(peer, record => screenOf(record) === 'Setup', 'a click on New solo run', 0);
  await escape(state, peer, 'goes back to the main menu');
  pictures.push(...await fillSettings(state, peer, looks));
  pictures.push(...await saveAndLeave(state, peer));
  const prepared = prepareSaves(state);
  pictures.push(...await loadScreen(state, peer, prepared, looks));
  pictures.push(await loadAndFail(state, peer, prepared));
  return run.finish(state, 'persistence.solo.screens', [peer], start, {looks, saves: prepared.own.map(({header}) =>
    header)}, pictures);
}

// ---------------------------------------------------------------------------------------------------------------
// persistence.solo.play-on

const nothingOpen = record => openOf(record).Menu === 'none' && openOf(record).Panel === 'none' && !openOf(record).Map;
const menuPage = name => async (state, peer) => {
  const {reach, to, Enter} = campaign.menuKeys(state, peer);
  await reach(key.escape, now => now.Open && now.Page === 'Main', 'Escape opens the in-run menu');
  if (name === 'Main') return;
  await to('Main', name);
  await reach(Enter, now => now.Page === name, 'the page ' + name);
};

// The surfaces that R20 names, each with its way in. `part` is the name in R20 and `layer` the node that a click must
// not leave. `step` is what Escape changes first, as the table "Order of panels and Escape" says it. `close` ends what
// Escape cannot end. The card is the last one, because it stays.
const surfacesOfPlay = Object.freeze([
  {name: 'inventory', part: 'inventory', layer: 'InventoryWorkspace', step: {Panel: 'none'},
    open: campaign.openInventory},
  // The tab Stash is a page of the inventory. The tab People is one of the camp window alone.
  {name: 'camp', part: 'inventory', layer: 'CampWindow', step: {Panel: 'none'}, async open(state, peer) {
    await solo.openCamp(state, peer);
    await solo.selectTab(state, peer, 'People');
  }},
  {name: 'map', part: 'inventory', layer: 'CampaignMap', step: {Map: false}, open: fights.openMap},
  {name: 'menu', part: 'in-run menu', layer: paths.runMenu, step: {Menu: 'none'}, open: menuPage('Main')},
  {name: 'sound', part: 'settings pages', layer: paths.runMenu, step: {Menu: 'Main'}, open: menuPage('Sound')},
  {name: 'controls', part: 'settings pages', layer: paths.runMenu, step: {Menu: 'Main'}, open: menuPage('Controls')},
  {name: 'save', part: 'running save', layer: paths.runMenu, step: {Menu: 'none'}, async open(state, peer) {
    exits.tell(peer, 'save.hold', 'half');
    await saveByMenu(state, peer);
    await after(peer, record => record.persistence.Save.Progress === 'Saving' && exits.answered(peer),
      'the held save', 0);
  }, async close(state, peer) {
    const {Number: number} = row(peer).persistence.Save;
    exits.release(peer);
    await saved(peer, number);
  }},
  {name: 'card', part: 'victory card', layer: campaign.paths.card, step: {Menu: 'Main'}, async open(state, peer) {
    await fights.win(state, peer);
    await after(peer, record => openOf(record).Card, 'the victory card', 0);
  }},
].map(Object.freeze));

// A free place on a surface, with no text and no button under it. The panel is where its texts and buttons are. An
// area such as the picture of the map is a free place.
function placeOn(draw, layer) {
  const boxes = visible(draw).filter(entry => window.belongs(layer)(entry) && extent(entry)).map(entry => extent(entry));
  const around = {left: Math.min(...boxes.map(box => box.left)), right: Math.max(...boxes.map(box => box.right)),
    top: Math.min(...boxes.map(box => box.top)), bottom: Math.max(...boxes.map(box => box.bottom))};
  const controls = draw.controls.filter(entry => entry.interactive || entry.text);
  return solo.emptyPoint({...draw, controls}, around);
}

// One arrow of the stand-in hits the own survivor behind the open surface.
const HitTries = 3;
async function oneHit(state, peer, label) {
  const health = () => row(peer).hud?.Health ?? 0;
  const before = health();
  const mark = campaign.drawMark(peer);
  for (let arrow = 0; arrow < HitTries && health() >= before; arrow++) {
    await solo.bowReady(state, peer);
    await solo.bowRequest(state, peer, {action: 'fixture-attack', Target: 'fixture.camp.ranged',
      Survivor: reading(peer).brief.Survivor.Id}, run.last(peer));
    try { await after(peer, record => record.hud?.Health < before, 'an arrow behind ' + label, 0, 4000); }
    catch (error) { if (!/RENDERED_DEADLINE/.test(error.message)) throw error; }
  }
  await campaign.settled(peer, 10, 'the edge of the hit');
  const later = health();
  assert(later < before, 'PERSISTENCE_HIT nobody was hurt behind ' + label);
  const edges = campaign.drawsSince(peer, mark, draw => found(draw, campaign.paths.tint) ? draw.drawFrame : undefined);
  assert(edges.length, 'PERSISTENCE_HIT no red edge behind ' + label);
  return {before, later, edges: edges.length};
}

async function behindSurface(state, peer, surface) {
  await surface.open(state, peer);
  const before = clockOf(row(peer));
  await after(peer, record => record.nowMilliseconds >= before.Real + window.OpenMs, surface.name + ' stays open', 0);
  const clock = {before, after: clockOf(row(peer))};
  requireRule('clockWent ' + surface.name, clockWent(clock));
  const hit = await oneHit(state, peer, surface.name);
  const picture = await shot(state, peer, 'play-on-' + surface.name, (record, draw) => shows(draw, surface.layer));

  // The survivor stands and is rested, so only the click could change something.
  await after(peer, record => record.hud?.Stamina === 100 && run.actor(record).StrikeAt === null, 'a rested survivor', 0);
  const facts = {before: ownFacts(row(peer))};
  const open = openOf(row(peer));
  await run.click(state, peer, placeOn(run.last(peer), surface.layer));
  await campaign.settled(peer, 20, 'the end of a click on ' + surface.name);
  facts.after = ownFacts(row(peer));
  requireRule('clickedOnly ' + surface.name, clickedOnly(facts));
  assert.deepEqual(openOf(row(peer)), open, 'the click opens and closes nothing');
  await surface.close?.(state, peer);
  const first = {...openOf(row(peer)), ...surface.step};
  await escape(state, peer, 'on ' + surface.name);
  assert.deepEqual(openOf(row(peer)), first, 'the first step of Escape on ' + surface.name);
  for (let count = 0; !nothingOpen(row(peer)); count++) {
    if (count > 3) throw new Error('PERSISTENCE_ESCAPE does not leave ' + surface.name);
    await escape(state, peer, 'leaves ' + surface.name);
  }
  return {name: surface.name, clock, hit, facts, picture};
}

// A run in which one more hit cannot end the row: the survivor stands where the stand-in reaches him.
const LeastHealth = 40;
const Range = -24_000;
const GatherMs = 1500;
async function readyRun(state, peer) {
  if (row(peer).survivors) await run.menu(state, peer);
  const first = await campaign.enter(state, peer, 'camp-last-portal');
  // The others stop where the reach of the main building begins, and there they would take the arrows for a survivor
  // at its camp window. One long step carries them further in.
  await base.pass(state, peer, GatherMs, 'the others come to the fire');
  await base.gather(state, peer);
  await campaign.walk(state, peer, Range, 'the shooting range of the stand-in');
  return first.drawFrame;
}

// Two targets are in reach: E shows the list and does nothing else.
async function chooseTarget(state, peer) {
  const facts = () => ({...ownFacts(row(peer)), Panel: openOf(row(peer)).Panel});
  await campaign.walk(state, peer, 0, 'two targets in reach', {done: ({row: record}) =>
    record.campaign.Targets.Count >= 2});
  await after(peer, record => record.hud?.Stamina === 100, 'a rested survivor', 0);
  const before = facts();
  await run.openTargets(state, peer);
  const list = await shot(state, peer, 'play-on-targets', (record, draw) => all(() => selectorRows(draw),
    () => whole(draw, paths.targets)));
  const opened = facts();
  requireRule('clickedOnly targets', clickedOnly({before, after: opened}));
  assert.equal(opened.Panel, 'none', 'the list opens no panel');
  await escape(state, peer, 'closes only the list');
  const again = await run.openTargets(state, peer);
  const chosen = again.input.campaign.Targets.Rows[1];
  await run.click(state, peer, await run.control(peer, entry => entry.path === paths.targetRows + '1/Text'));
  const used = await after(peer, record => !record.campaign.Targets.Open && (openOf(record).Panel !== 'none'
    || record.runAction?.sequence > (before.Request ?? 0)), 'the second row is used', 0);
  return {rows: again.input.campaign.Targets.Rows, chosen, panel: openOf(used.input).Panel, list};
}

async function playOnCase(state) {
  const peer = at(state), start = started(state);
  await run.focus(state, peer);
  // The heading of the inventory cuts a name of 40 wide characters with an ellipsis, and the row before gives one.
  await rename(state, peer, shortName);
  const runs = [await readyRun(state, peer)];
  const behind = [];
  for (const surface of surfacesOfPlay.slice(0, -1)) {
    if (row(peer).hud.Health < LeastHealth) runs.push(await readyRun(state, peer));
    behind.push(await behindSurface(state, peer, surface));
  }
  const targets = await chooseTarget(state, peer);
  runs.push(await readyRun(state, peer));
  behind.push(await behindSurface(state, peer, surfacesOfPlay.at(-1)));
  return run.finish(state, 'persistence.solo.play-on', [peer], start, {runs, targets: {...targets, list: undefined},
    behind: behind.map(({picture, ...facts}) => facts), steps: base.allSteps(state)},
  [...behind.map(({picture}) => picture), targets.list]);
}

// ---------------------------------------------------------------------------------------------------------------
// Between the rows.

/** Goes back to the main menu from any screen before a run. A row that failed can leave each of them open. */
async function home(state, peer) {
  exits.release(peer);
  for (let count = 0; !row(peer).survivors && !inMenu(row(peer)); count++) {
    if (count > 6) throw new Error('PERSISTENCE_HOME stays on ' + screenOf(row(peer)));
    await run.focus(state, peer);
    const before = JSON.stringify(openOf(row(peer)));
    await keyTo(state, peer, key.escape, record => JSON.stringify(openOf(record)) !== before, 'Escape on the way home');
  }
}

async function reset(state) {
  for (const peer of state.peers) await home(state, peer);
  await base.resetRun(state, state.peers, campaign.windowIo);
}

async function close(state) {
  let failure = null;
  try { for (const peer of state.peers) await home(state, peer); }
  catch (error) { failure = error; }
  await base.closeCampaign(state, campaign.windowIo, run.close);
  if (failure) throw failure;
}

const sessionAllowanceMs = 120_000;
const resetAllowanceMs = 20_000;
const caseAllowanceMs = {
  'persistence.solo.screens': 360_000,
  'persistence.solo.play-on': 360_000,
};

function budgetMs(ids) {
  if (!Array.isArray(ids) || !ids.length) throw new Error('PERSISTENCE_BUDGET_SELECTION');
  return ids.reduce((total, id) => {
    if (!Object.hasOwn(caseAllowanceMs, id)) throw new Error('PERSISTENCE_BUDGET_CASE ' + id);
    return total + caseAllowanceMs[id] + resetAllowanceMs;
  }, sessionAllowanceMs);
}

module.exports = {
  open: context => run.open(context, ['solo']),
  reset,
  close,
  budgetMs,
  endFiles: run.endFiles,
  cases: native.tracked(campaign.limitedRows({
    'persistence.solo.screens': screensCase,
    'persistence.solo.play-on': playOnCase,
  }, caseAllowanceMs)),
  helpers: {...window, caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs, surfacesOfPlay, keyTo, escape, tabTo,
    press, home},
};
