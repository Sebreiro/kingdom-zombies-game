'use strict';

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
 * Presses New hosted or New solo and, when the settings of the run open, Start there. before(driver) changes the
 * settings first. Returns what the last press returned. There is no second try and no fixed wait. Whether the fresh
 * run really stands is the check of the caller.
 */
async function startRun(driver, {hosted = false, before = null} = {}) {
  const button = hosted ? 'Menu/Host' : 'Menu/Start';
  const pressed = await driver.activate(button);
  const check = () => {
    const record = driver.record();
    return typeof record?.then === 'function' ? record.then(shown) : shown(record);
  };
  const found = await driver.wait(check, 'a run or its settings after ' + button);
  if (found === 'settings') {
    if (before) await before(driver);
    return driver.activate('Setup/Start');
  }
  if (before) throw new Error('RUN_START_NO_SETTINGS after ' + button);
  return pressed;
}

module.exports = {startRun};
