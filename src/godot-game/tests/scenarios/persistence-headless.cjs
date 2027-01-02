'use strict';

// The rows of the saves for one player, without a window. Only the row exit has a guest too, for one of its steps. This
// file only puts them together: each row is a file of its own in persistence/, which exports run(state, context) and
// allowanceMs. A row is turned on with three changes: its file, its name in `active` and the removed status in the
// catalog. The saved procedures are in 09-SCENARIOS.md.

const native = require('./survivors-headless.cjs');
const campaign = require('./campaign-headless.cjs');

/** The finished rows, in the order of the catalog. The names of this driver: battle, list, saves, exit, settings, killed. */
const active = ['battle', 'list', 'saves', 'exit', 'settings', 'killed'];

/** What a driver of finished rows needs. `load` gives the file of one name. */
function build({prefix, names, sessionMs, resetMs}, load) {
  const files = Object.fromEntries(names.map(name => [prefix + name, load(name)]));
  const caseAllowanceMs = Object.fromEntries(Object.entries(files).map(([id, file]) => [id, file.allowanceMs]));
  return {
    cases: native.helpers.tracked(Object.fromEntries(Object.entries(files).map(([id, file]) => [id, file.run]))),
    caseAllowanceMs,
    budgetMs(ids) {
      if (!Array.isArray(ids) || !ids.length) throw new Error('HEADLESS_BUDGET_SELECTION');
      let total = sessionMs;
      for (const id of ids) {
        if (!Object.hasOwn(caseAllowanceMs, id)) throw new Error('HEADLESS_BUDGET_CASE ' + id);
        total += caseAllowanceMs[id] + resetMs;
      }
      return total;
    },
  };
}

const sessionAllowanceMs = 60_000;
const resetAllowanceMs = 20_000;

module.exports = {
  open: native.open, reset: campaign.reset, close: campaign.close, endFiles: native.endFiles,
  ...build({prefix: 'persistence.headless.', names: active, sessionMs: sessionAllowanceMs, resetMs: resetAllowanceMs},
    name => require('./persistence/' + name + '.cjs')),
  active, sessionAllowanceMs, resetAllowanceMs, roles: ['solo', 'guest-1'], helpers: {build},
};
