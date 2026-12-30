'use strict';
// The keyboard path through the in-run menu. Escape opens the menu and never leaves a run, so every runner leaves a
// run with leaveRun: one place to repair when the menu changes. A runner supplies its own key delivery and, where it
// reads the game's observations, a wait that checks the runMenu state after every key.

/** The key codes of Godot's Key enumeration, for runners that deliver keys through the game's own input. */
const GODOT_KEYS = Object.freeze({escape: 4194305, tab: 4194306, enter: 4194309, left: 4194319, up: 4194320,
  right: 4194321, down: 4194322});
/** The Windows virtual key codes, for runners that deliver keys to the window. */
const WINDOWS_KEYS = Object.freeze({escape: 27, tab: 9, enter: 13, left: 37, up: 38, right: 39, down: 40});
/** The key names of the Linux window driver. */
const LINUX_KEYS = Object.freeze({escape: 'Escape', tab: 'Tab', enter: 'Enter', left: 'Left', up: 'Up', right: 'Right',
  down: 'Down'});
// Every action of the controls page has two fields, named after it.
const ACTIONS = ['MoveLeft', 'MoveRight', 'Sprint', 'Jump', 'RightHand', 'LeftHand', 'HeavyBlow', 'Shove',
  'CancelShot', 'Interact', 'Inventory', 'Rotate', 'QuickMove', 'Split', 'Food1', 'Food2', 'Food3', 'Food4', 'Map'];
/** The names of the menu's controls, which an observation reports as the focused control. */
const CONTROLS = Object.freeze(['Resume', 'Save', 'Sound', 'Picture', 'Controls', 'Leave', 'Quit', 'Master', 'Effects',
  'Ambience', 'Music', 'Mute', 'Blood', 'Shock', 'Reset', 'Back', 'Stay', 'Confirm', 'Retry', 'ReturnToPlay',
  'LeaveUnsaved', ...ACTIONS.flatMap(action => [action + 'Primary', action + 'Secondary'])]);

const shows = (page, focused) => menu => menu?.Open === true && menu.Page === page && menu.Focused === focused;

/**
 * Each key and the menu state it must reach. The confirmation starts on its harmless entry. The menu closes only after
 * the exit save of an own run.
 */
const LEAVE_STEPS = Object.freeze([
  {key: 'escape', state: 'Main/Resume', reached: shows('Main', 'Resume')},
  {key: 'up', state: 'Main/Quit', reached: shows('Main', 'Quit')},
  {key: 'up', state: 'Main/Leave', reached: shows('Main', 'Leave')},
  {key: 'enter', state: 'Leave/Stay', reached: shows('Leave', 'Stay')},
  {key: 'up', state: 'Leave/Confirm', reached: shows('Leave', 'Confirm')},
  {key: 'enter', state: 'closed', reached: menu => menu?.Open === false},
].map(step => Object.freeze(step)));

/**
 * Leaves a running session with no panel open for the main menu and returns the time of the confirming key.
 * tap(code) presses and releases one key. confirm(code), if given, delivers the last key instead, for a check that
 * holds it. seen(reached, description), if given, waits until reached(runMenu) holds.
 */
async function leaveRun({keys, tap, confirm = tap, seen = null}) {
  let confirmedAt = null;
  for (const step of LEAVE_STEPS) {
    confirmedAt = Date.now();
    await (step === LEAVE_STEPS.at(-1) ? confirm : tap)(keys[step.key]);
    await seen?.(step.reached, 'in-run menu ' + step.state);
  }
  return confirmedAt;
}

module.exports = {GODOT_KEYS, WINDOWS_KEYS, LINUX_KEYS, CONTROLS, LEAVE_STEPS, leaveRun};
