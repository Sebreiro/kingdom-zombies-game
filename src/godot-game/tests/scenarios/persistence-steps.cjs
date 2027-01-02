'use strict';

// What a player does on the screens of the saves, with physical keys and clicks in the owned window. The rows for one
// player, the walk over all screens and the rows on the LAN use it.

const path = require('node:path');
const {WINDOWS_KEYS, LEAVE_STEPS} = require('../../tools/gameplay-checks/run-menu.cjs');
const run = require('./survivors-rendered.cjs');
const {helpers: base} = require('./campaign-headless.cjs');
const campaign = require('./campaign-window.cjs');
const session = require('./persistence-session.cjs');
const {readSave, savesIn, hashes} = require('./persistence-records.cjs');
const exits = require('./persistence/exit.cjs');
const window = require('./persistence-window.cjs');

const {key} = run;
const {requireRule} = base;
const {paths, whole, visible, found, openOf, escapeStep, rowText, rowsOf} = window;
const {after} = campaign;
const [Tab, Up, Down, Left, Delete] = [9, 38, 40, 37, 46];

/** Presses a button of a screen with the mouse. */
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

/**
 * Writes a text over what a field holds and waits until the field shows all of it, so that a click on the next button
 * cannot overtake the last letters. The field has the focus already.
 */
async function write(state, peer, text) {
  await run.press(state, peer, key.control, true);
  try { await run.tap(state, peer, 65); }
  finally { await run.press(state, peer, key.control, false); }
  if (text) await run.send(state, peer, {action: 'text', text});
  else await run.tap(state, peer, Delete);
  await after(peer, (_, draw) => visible(draw).find(entry => entry.focused)?.text === text, 'the field shows its text');
}

/** Goes down the page Controls until `take(label, rule)` has a picture of each of its rows. */
const MostControlPictures = 8;
async function controlRows(state, peer, take) {
  const {menu, reach, Down: down} = campaign.menuKeys(state, peer);
  const names = campaign.controlNames;
  const pictures = [];
  for (let next = 0; next < names.length;) {
    if (pictures.length === MostControlPictures) throw new Error('PERSISTENCE_CONTROLS shows no ' + names[next]);
    const picture = await take('controls-' + (pictures.length + 1), (record, draw) => page('Controls')(record)
      && campaign.wholeControlRows(draw).some(({action}) => action === names[next]) || 'no ' + names[next]);
    pictures.push(picture);
    next = names.indexOf(campaign.wholeControlRows(picture.draw).at(-1).action) + 1;
    // The focus goes down until the first row that no picture has yet stands on top, or until the last row. A high row
    // can push more than one row away, so the focus then goes back up to it.
    const top = () => names.indexOf(campaign.wholeControlRows(run.last(peer))[0]?.action);
    const move = async (code, label) => {
      const {BindingAction} = menu();
      await reach(code, now => now.BindingAction !== BindingAction, label + ' leaves ' + BindingAction);
      await campaign.settled(peer, 3, 'the page scrolls');
    };
    while (next < names.length && top() < next && menu().BindingAction !== names.at(-1)) await move(down, 'Down');
    while (next < names.length && top() > next && menu().BindingAction !== names[next]) await move(Up, 'Up');
  }
  return pictures;
}

const setupOf = record => record.persistence.Setup;

async function rename(state, peer, name) {
  await press(state, peer, paths.menuName);
  await write(state, peer, name);
  await keyTo(state, peer, key.enter, record => record.profile?.DisplayName === name, 'Enter keeps the name');
}

const inMenu = record => screenOf(record) === 'Menu' && !record.survivors && !record.runMenu?.Open;
const shows = (draw, layer) => whole(draw, layer) ?? true;

/** Chooses Save game with the keys. Returns the number of the save before it, for `saved`. The menu stays open. */
async function saveByMenu(state, peer) {
  const {reach, to, Enter} = campaign.menuKeys(state, peer);
  if (!row(peer).runMenu.Open) await reach(key.escape, now => now.Open && now.Page === 'Main', 'the in-run menu');
  await to('Main', 'Save');
  const {Number: number} = row(peer).persistence.Save;
  await run.tap(state, peer, Enter);
  return number;
}
const saved = (peer, number) => after(peer, record => record.persistence.Save.Number > number
  && record.persistence.Save.Progress === 'Done' && record.persistence.Save.Type === 'Manual', 'the end of the save', 0);

/** Goes to the question before leaving and says yes. It does not wait for the end of the run. */
async function askToLeave(state, peer) {
  for (const step of LEAVE_STEPS) {
    const before = run.last(peer).drawFrame;
    await run.tap(state, peer, WINDOWS_KEYS[step.key]);
    if (step !== LEAVE_STEPS.at(-1)) await after(peer, record => step.reached(record.runMenu), step.state, before);
  }
}

const loadOf = record => record.persistence.Load;
const asks = record => (loadOf(record).Question ?? 'None') !== 'None';

async function openLoad(state, peer) {
  await press(state, peer, paths.menuLoad);
  return after(peer, record => screenOf(record) === 'Load' && loadOf(record).Reading === false, 'the list of the saves',
    0);
}

/**
 * Writes four more files beside the newest save of the row: another run with a good, a damaged and a foreign save, and a
 * run with a long name.
 */
const wideName = '\u5e9f\u571f'.repeat(20);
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

/** Clicks the row of a save with this text. */
async function selectByMouse(state, peer, text) {
  const rowWith = draw => rowsOf(draw, paths.loadSaves).find(entry => rowText(draw, entry.path) === text);
  await run.click(state, peer, rowWith(await run.after(peer, draw => !!rowWith(draw), 'the row ' + text)));
  await after(peer, record => loadOf(record).Row === text, 'a click selects ' + text, 0);
}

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

module.exports = {Tab, Up, Down, Left, Delete, press, focused, screenOf, page, row, all, keyTo, escape, tabTo, write,
  controlRows, setupOf, rename, inMenu, shows, saveByMenu, saved, askToLeave, loadOf, asks, openLoad, prepareSaves,
  selectByMouse, home};
