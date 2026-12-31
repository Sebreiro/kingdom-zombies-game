'use strict';

// The window rows of the saves for one player. Every key and every click is a physical one in the owned window. The
// names, the judges and the pictures are in persistence-window.cjs.

const run = require('./survivors-rendered.cjs');
const {helpers: native} = require('./survivors-headless.cjs');
const {helpers: base} = require('./campaign-headless.cjs');
const campaign = require('./campaign-window.cjs');
const window = require('./persistence-window.cjs');

const {key} = run;
const {paths, screenPicture} = window;

const at = state => state.peers[0];
const started = state => state.input.records.length;
const press = (state, peer, name) => run.choose(state, peer, entry => entry.path === name);
const focused = (draw, name) => window.found(draw, name)?.focused === true;
const screenOf = row => row.persistence?.Screen;

/** Presses a key and waits for what it does. */
async function keyTo(state, peer, code, rule, label) {
  const before = run.last(peer).drawFrame;
  await run.tap(state, peer, code);
  return campaign.after(peer, rule, label, before);
}

// ---------------------------------------------------------------------------------------------------------------
// persistence.solo.screens

async function screensCase(state) {
  const peer = at(state), start = started(state);
  await run.focus(state, peer);
  await press(state, peer, paths.menuStart);
  const form = await screenPicture(state, peer, 'screens-setup', paths.setup, (row, draw) => screenOf(row) === 'Setup'
    && focused(draw, paths.setupStart));
  await keyTo(state, peer, key.escape, row => screenOf(row) === 'Menu', 'Escape goes back to the main menu');
  return run.finish(state, 'persistence.solo.screens', [peer], start, {}, [form]);
}

// ---------------------------------------------------------------------------------------------------------------
// Limits.

const sessionAllowanceMs = 120_000;
const resetAllowanceMs = 20_000;
const caseAllowanceMs = {
  'persistence.solo.screens': 360_000,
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
  reset: state => base.resetRun(state, state.peers, campaign.windowIo),
  close: state => base.closeCampaign(state, campaign.windowIo, run.close),
  budgetMs,
  endFiles: run.endFiles,
  cases: native.tracked(campaign.limitedRows({
    'persistence.solo.screens': screensCase,
  }, caseAllowanceMs)),
  helpers: {...window, caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs, keyTo, press},
};
