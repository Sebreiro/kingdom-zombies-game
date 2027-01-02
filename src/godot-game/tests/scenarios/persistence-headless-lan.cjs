'use strict';

// The rows of the saves for a host and its guests, without a window, on one computer and one owned loopback port. The
// rule is the one of persistence-headless.cjs: each row is a file of its own in persistence/. The saved procedures are
// in 09-SCENARIOS.md.

const {helpers: {build}, open, reset, close, endFiles} = require('./persistence-headless.cjs');

/** The finished rows, in the order of the catalog. The names of this driver: compatibility, host, return, join, loss. */
const active = ['compatibility', 'host', 'return', 'join', 'loss'];

const sessionAllowanceMs = 120_000;
const resetAllowanceMs = 40_000;

module.exports = {
  open, reset, close, endFiles,
  ...build({prefix: 'persistence.headless.lan.', names: active, sessionMs: sessionAllowanceMs,
    resetMs: resetAllowanceMs}, name => require('./persistence/' + name + '.cjs')),
  active, sessionAllowanceMs, resetAllowanceMs, roles: ['host', 'guest-1', 'guest-2', 'guest-3'],
};
