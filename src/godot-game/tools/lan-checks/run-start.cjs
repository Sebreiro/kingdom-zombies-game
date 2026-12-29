'use strict';

const os = require('node:os');
const path = require('node:path');

// The one step that starts a run. Every driver uses it, with or without a window, so a screen between the button and
// the run is handled in one place. A driver supplies three functions, each of which may be async:
//   activate(path)     presses the control with this path,
//   record()           gives the newest record of the game, or null,
//   wait(check, name)  waits until check() is truthy and returns that value; it fails with the name.

// What the record shows. The settings win, because `ready` can still come from the run before.
function shown(record) {
  if (record?.persistence?.Screen === 'Setup') return 'settings';
  return record?.ready === true ? 'run' : null;
}

/**
 * Presses New hosted or New solo and waits for what opens. Gives what it found, 'settings' or 'run', and what the press
 * returned. A driver that looks at the settings without a start uses only this.
 */
async function openStart(driver, {hosted = false} = {}) {
  const button = hosted ? 'Menu/Host' : 'Menu/Start';
  const pressed = await driver.activate(button);
  const check = () => {
    const record = driver.record();
    return typeof record?.then === 'function' ? record.then(shown) : shown(record);
  };
  return {found: await driver.wait(check, 'a run or its settings after ' + button), pressed, button};
}

/**
 * Presses New hosted or New solo and, when the settings of the run open, Start there. before(driver) changes the
 * settings first. Returns what the last press returned. There is no second try and no fixed wait. Whether the fresh
 * run really stands is the check of the caller.
 */
async function startRun(driver, {hosted = false, before = null} = {}) {
  const {found, pressed, button} = await openStart(driver, {hosted});
  if (found === 'settings') {
    if (before) await before(driver);
    return driver.activate('Setup/Start');
  }
  if (before) throw new Error('RUN_START_NO_SETTINGS after ' + button);
  return pressed;
}

// The folder below which the engine keeps the data of all its games for this user, a real player's saves among them.
function engineData() {
  const home = os.homedir();
  return process.platform === 'win32'
    ? path.join(process.env.APPDATA || path.join(home, 'AppData', 'Roaming'), 'Godot')
    : path.join(process.env.XDG_DATA_HOME || path.join(home, '.local', 'share'), 'godot');
}

function inside(folder, target) {
  const way = path.relative(folder, target);
  return way !== '..' && !way.startsWith('..' + path.sep) && !path.isAbsolute(way);
}

/**
 * The folders of one test game, as the environment that its launcher gives it: its user data and its profiles, with
 * the saves in them. No launcher names them on its own. A path that is not absolute, or that lies in the data of a
 * real player, is refused.
 */
function privateFolders(directory, profileRoot = null) {
  const userData = path.join(directory, 'userdata');
  const profiles = profileRoot ?? path.join(directory, 'profiles');
  for (const folder of [userData, profiles]) {
    if (!path.isAbsolute(folder) || inside(engineData(), folder)) throw new Error('RUN_START_FOLDER ' + folder);
  }
  return {APPDATA: userData, LOCALAPPDATA: userData, XDG_DATA_HOME: userData, XDG_CONFIG_HOME: userData,
    XDG_CACHE_HOME: userData, KZ_PROFILE_ROOT: profiles};
}

module.exports = {openStart, startRun, privateFolders};
