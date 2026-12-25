'use strict';

// Proofs of the runner's discovery guards. Every listing here is fabricated: no process starts and no assembly is read.
const assert = require('node:assert/strict');
const test = require('node:test');
const { fromListing, requireGroups, taskkill, FLOORS, CONTROL } = require('./check.cjs');

const listed = (name, ...pairs) => ({ displayName: 'T.' + name, traits: pairs.map(([key, value]) => ({ key, value })) });
const runnerCase = (id, group) => listed(id, ['Case', id], ['Group', group]);
const row = (id, group) => ({ id, group, test: 'T.' + id });
const rows = (group, count) => Array.from({ length: count }, (_, index) => row(`${group}.${index}`, group));
function failure(action) {
  try { action(); } catch (error) { return error; }
  return assert.fail('The guard accepted the input');
}

test('fromListing skips the tests that are not runner cases and rejects a listing without one', () => {
  const others = [listed('Plain'), listed('Pure', ['Tier', '1']), listed('Asset', ['AssetPipelineCase', 'content.census']),
    { displayName: 'T.NoTraits' }];
  assert.deepEqual(fromListing({ tests: [...others, runnerCase('a.one', 'rules')] }), [row('a.one', 'rules')]);
  assert.equal(failure(() => fromListing({ tests: others })).diagnostic, 'DISCOVERY_EMPTY');
  assert.equal(failure(() => fromListing({ tests: [] })).diagnostic, 'DISCOVERY_EMPTY');
  assert.equal(failure(() => fromListing({})).diagnostic, 'DISCOVERY_EMPTY');
  assert.equal(failure(() => fromListing({ tests: 'none' })).diagnostic, 'DISCOVERY_EMPTY');
});

test('fromListing rejects a Group test without a Case unless a basic check runs it', () => {
  const kept = runnerCase('a.one', 'rules');
  const lost = failure(() => fromListing({ tests: [kept, listed('Lost', ['Group', 'rules'])] }));
  assert.equal(lost.diagnostic, 'DISCOVERY_CASE');
  assert.match(lost.message, /T\.Lost/);
  // A Check or a Tier trait means basic.repository or basic.pure runs the test, so it is skipped, not rejected.
  for (const exemption of [['Check', 'repository'], ['Tier', '1']]) {
    assert.deepEqual(fromListing({ tests: [kept, listed('Basic', ['Group', 'pins'], exemption)] }), [row('a.one', 'rules')]);
  }
  // Another trait is no exemption.
  const other = failure(() => fromListing({ tests: [kept, listed('Other', ['Group', 'pins'], ['AssetPipelineCase', 'x'])] }));
  assert.equal(other.diagnostic, 'DISCOVERY_CASE');
  assert.match(other.message, /T\.Other/);
});

test('fromListing keeps the rules of a Case test and sorts the rows by group, then id', () => {
  const ungrouped = failure(() => fromListing({ tests: [listed('Alone', ['Case', 'a.one'])] }));
  assert.equal(ungrouped.diagnostic, 'DISCOVERY_GROUP');
  assert.match(ungrouped.message, /a\.one: T\.Alone/);
  // A Tier trait exempts only a test without a Case: a Case test still needs its Group.
  assert.equal(failure(() => fromListing({ tests: [listed('Tiered', ['Case', 'a.one'], ['Tier', '1'])] })).diagnostic,
    'DISCOVERY_GROUP');
  assert.equal(failure(() => fromListing({ tests: [runnerCase('a.one', 'rules'), runnerCase('a.one', 'docs')] })).diagnostic,
    'DISCOVERY_DUPLICATE');
  assert.equal(failure(() => fromListing({ tests: [listed('Twice', ['Case', 'a.one'], ['Case', 'a.two'], ['Group', 'rules'])] }))
    .diagnostic, 'DISCOVERY_CASE');
  assert.equal(failure(() => fromListing({ tests: [listed('Named', ['Case', 'a.one'], ['Group', 'Rules'])] })).diagnostic,
    'DISCOVERY_GROUP');
  const sorted = fromListing({ tests: [runnerCase('b.two', 'rules'), runnerCase('z.last', 'docs'), listed('Pure', ['Tier', '1']),
    runnerCase('a.one', 'rules'), listed('c.both', ['Case', 'c.both'], ['Group', 'docs'], ['Tier', '1'])] });
  assert.deepEqual(sorted, [row('c.both', 'docs'), row('z.last', 'docs'), row('a.one', 'rules'), row('b.two', 'rules')]);
});

test('requireGroups returns the rows when every group meets its floor and names every group below it', () => {
  const floors = { rules: 3, docs: 2, control: 1 };
  const exact = [...rows('rules', 3), ...rows('docs', 2), ...rows('control', 1)];
  assert.equal(requireGroups(exact, floors), exact);
  const more = [...exact, row('rules.more', 'rules')];
  assert.equal(requireGroups(more, floors), more);

  const one = failure(() => requireGroups([...rows('rules', 2), ...rows('docs', 2), ...rows('control', 1)], floors));
  assert.equal(one.diagnostic, 'DISCOVERY_FLOOR');
  assert.match(one.message, /rules holds 2 cases, the floor is 3/);
  assert.doesNotMatch(one.message, /docs|control/);

  const two = failure(() => requireGroups([...rows('rules', 1), ...rows('docs', 1), ...rows('control', 1)], floors));
  assert.equal(two.diagnostic, 'DISCOVERY_FLOOR');
  assert.match(two.message, /rules holds 1 cases, the floor is 3/);
  assert.match(two.message, /docs holds 1 cases, the floor is 2/);

  const control = failure(() => requireGroups([...rows('rules', 3), ...rows('docs', 2), ...rows('control', 1)],
    { ...floors, control: 2 }));
  assert.equal(control.diagnostic, 'DISCOVERY_FLOOR');
  assert.match(control.message, /control holds 1 cases, the floor is 2/);
});

test('requireGroups rejects a discovered group without a floor and a floor group without a case', () => {
  const floors = { rules: 1, docs: 1, control: 1 };
  const known = [...rows('rules', 1), ...rows('docs', 1), ...rows('control', 1)];

  const mistyped = failure(() => requireGroups([...known, row('typo.one', 'rulez')], floors));
  assert.equal(mistyped.diagnostic, 'DISCOVERY_CATALOG');
  assert.match(mistyped.message, /discovered group without a floor and a catalog row: rulez/);
  assert.doesNotMatch(mistyped.message, /without a case/);

  const absent = failure(() => requireGroups(known.filter(item => item.group !== 'docs'), floors));
  assert.equal(absent.diagnostic, 'DISCOVERY_CATALOG');
  assert.match(absent.message, /catalog group without a case: docs/);
  assert.doesNotMatch(absent.message, /without a floor/);

  // A mistyped group both adds an unknown name and empties the real one: one message names the two directions.
  const both = failure(() => requireGroups([...rows('rulez', 1), ...rows('docs', 1), ...rows('control', 1)], floors));
  assert.equal(both.diagnostic, 'DISCOVERY_CATALOG');
  assert.match(both.message, /without a floor and a catalog row: rulez/);
  assert.match(both.message, /without a case: rules/);

  // Names are compared before counts: an unknown group is never reported as a short one.
  assert.equal(failure(() => requireGroups([...known, row('typo.one', 'rulez')], { ...floors, rules: 9 })).diagnostic,
    'DISCOVERY_CATALOG');
  // An inherited property name is not a floor.
  assert.equal(failure(() => requireGroups([...known, row('typo.one', 'constructor')], floors)).diagnostic, 'DISCOVERY_CATALOG');
});

test('requireGroups uses FLOORS by default', () => {
  const full = Object.entries(FLOORS).flatMap(([group, count]) => rows(group, count));
  assert.equal(requireGroups(full), full);
  const short = failure(() => requireGroups(full.slice(1)));
  assert.equal(short.diagnostic, 'DISCOVERY_FLOOR');
  const [group, floor] = Object.entries(FLOORS)[0];
  assert.match(short.message, new RegExp(`${group} holds ${floor - 1} cases, the floor is ${floor}`));
});

test('taskkill tries again after a try that did not finish or failed, and gives up after three', () => {
  const late = { error: { code: 'ETIMEDOUT' }, status: null }, failed = { status: 1 };
  const runs = answers => {
    const calls = [];
    const done = taskkill(42, (file, args, options) => { calls.push([file, args, options.timeout]); return answers[calls.length - 1]; });
    return { done, calls };
  };
  const call = ['taskkill.exe', ['/pid', '42', '/T', '/F'], 3000];
  assert.deepEqual(runs([{ status: 0 }]), { done: true, calls: [call] });
  assert.deepEqual(runs([{ status: 128 }]), { done: true, calls: [call] }, 'the process has already ended');
  assert.deepEqual(runs([late, { status: 0 }]), { done: true, calls: [call, call] });
  assert.deepEqual(runs([late, late, late, { status: 0 }]), { done: false, calls: [call, call, call] });
  assert.deepEqual(runs([failed, { status: 0 }]), { done: true, calls: [call, call] }, 'an error code is no success');
  assert.deepEqual(runs([failed, { status: 128 }]), { done: true, calls: [call, call] }, 'the first try ended it after all');
  assert.deepEqual(runs([failed, failed, failed, { status: 0 }]), { done: false, calls: [call, call, call] });
  assert.deepEqual(runs([{ status: null }, late, failed]), { done: false, calls: [call, call, call] }, 'killed before it said a code');
});

test('FLOORS is frozen and names the six catalog groups and the control group with positive whole numbers', () => {
  assert.ok(Object.isFrozen(FLOORS));
  assert.equal(CONTROL, 'control');
  assert.deepEqual(Object.keys(FLOORS).sort(), ['control', 'docs', 'engine', 'pins', 'rules', 'runner', 'state']);
  for (const [group, floor] of Object.entries(FLOORS)) {
    assert.ok(Number.isInteger(floor) && floor > 0, `${group}: ${floor}`);
  }
});
