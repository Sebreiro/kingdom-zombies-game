'use strict';

// What the window rows of the saves share: the names of the controls on the screens before a run, the judges of these
// screens, and their pictures. The solo rows are in persistence-solo.cjs and the LAN rows in persistence-lan.cjs. A
// judge returns null or the first violation as text, and it refuses an empty or incomplete record.

const assert = require('node:assert/strict');
const render = require('../../tools/lan-checks/rendered.cjs');
const run = require('./survivors-rendered.cjs');
const campaign = require('./campaign-window.cjs');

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
  setup: 'Setup',
  setupName: 'Setup/Name',
  setupRows: 'Setup/Rows/List/',
  setupStart: 'Setup/Start',
  setupReset: 'Setup/Reset',
  setupBack: 'Setup/Back',
});

const scene = name => ['Foundation.tscn', 'name="' + name + '"'];
const sources = Object.freeze({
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
 * may show there, and they may cover no button. A row that a list has scrolled away is not judged.
 */
function whole(draw, layer) {
  const shown = visible(draw);
  const mine = shown.filter(belongs(layer));
  if (!mine.length) return layer + ' does not show';
  for (const entry of shown) {
    const field = lacking(entry);
    if (field) return entry.path + ' has no ' + field;
  }
  const drawn = mine.filter(entry => entry.drawn !== null);
  const cut = drawn.find(entry => entry.text && entry.clipped);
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

// ---------------------------------------------------------------------------------------------------------------
// Pictures of a screen without a run.

/** What a rule says about a draw: null for good, else the reason. True and null are good, false has no words. */
const verdict = value => value === null || value === true ? null : typeof value === 'string' ? value : 'its state';

/**
 * Takes the picture of a screen of the main menu when the screen is whole and the rule holds. The picture of the older
 * drivers needs a run. This one proves that none is open.
 */
async function screenPicture(state, peer, label, layer, rule = () => null) {
  let why = 'no draw';
  const good = draw => {
    why = draw.input.survivors ? 'a run is open' : whole(draw, layer) ?? verdict(rule(draw.input, draw));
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

module.exports = {paths, sources, sizes, whole, verdict, screenPicture, boxOf, rootOf, belongs, visible, found, extent};
