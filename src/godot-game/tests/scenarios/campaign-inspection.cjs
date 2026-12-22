'use strict';

// Inspection hub driver of the campaign hand-off rows: the world and item preview states and the map samples.
// The lifecycle follows camp-inspection.cjs; close and reset are the exports of survivors-inspection.cjs. Each recipe
// opens a kept hub resource with real input and compares what its presenter writes from the authored file.

const assert = require('node:assert/strict');
const path = require('node:path');
const handoff = require('../../tools/asset-pipeline/handoff.json')['8'];
const scenarios = require('../../tools/asset-pipeline/scenarios.cjs');
const evidence = require('../../tools/asset-pipeline/evidence.cjs');
const contracts = require('../../tools/asset-pipeline/rendered-contracts.cjs');
const processes = require('../../tools/asset-pipeline/rendered-process.cjs');
const desktop = require('../../tools/gameplay-checks/rendered.cjs');
const {close, reset} = require('./survivors-inspection.cjs');

const recipes = new Map();
// close and reset read the cleanup record under this name.
const recordName = 'inspection-cleanup.json';
const worldFamily = 'UIH.WORLD-ITEM-PREVIEW.';

// The allowances of camp-inspection.cjs: 85 s for a row of up to two steps and 140 s for a longer one.
const caseAllowanceMs = {};
const familyAllowanceMs = {[worldFamily]: 85_000};
const sessionAllowanceMs = 60_000;
const resetAllowanceMs = 10_000;

function budgetMs(ids) {
  assert(Array.isArray(ids) && ids.length > 0, 'INSPECTION_BUDGET_SELECTION');
  return ids.reduce((total, id) => {
    const legacyId = id.replace(/^asset-pipeline\./, '');
    assert(handoff.includes(legacyId), 'INSPECTION_BUDGET_CASE ' + id);
    const family = Object.keys(familyAllowanceMs).find(prefix => legacyId.startsWith(prefix));
    const allowance = caseAllowanceMs[legacyId] ?? familyAllowanceMs[family];
    assert(Number.isSafeInteger(allowance), 'INSPECTION_BUDGET_CASE ' + id);
    return total + allowance + resetAllowanceMs;
  }, sessionAllowanceMs);
}

async function open(context) {
  assert.equal(process.platform + '-' + process.arch, 'win32-x64');
  assert.equal(evidence.git(context.root, ['rev-parse', 'HEAD']).trim(), context.revision);
  assert.equal(evidence.git(context.root, ['status', '--porcelain']).trim(), '');
  const options = {restoreProject: true};
  const preparation = await scenarios.prepareSource(context.root, context.revision, options);
  const build = evidence.document(context.root, preparation);
  build.sourceManaged = scenarios.validateSourceProject(context.root, build,
    evidence.identifySource(context.root, context.revision), options);
  const controller = new AbortController();
  const budget = processes.timeBudget(budgetMs(context.selectedCases), controller.signal);
  const relative = path.relative(context.root, context.directory).replaceAll(path.sep, '/');
  const session = await scenarios.inspectionSession(context.root, relative + '/inspection', 'G1-hub', build,
    {physical: desktop.ownedInput, decodePng: desktop.decodePng, dpiAwareInput: true}, budget, controller.signal);
  return {...context, relative, build, preparation, session, controller, budget, evidence: [], resets: [], launches: []};
}

async function perform(state, legacyId) {
  assert(state.session.usable, 'original inspection session unavailable');
  const item = {id: 'asset-pipeline.' + legacyId};
  state.currentItem = item;
  const checkpoints = [];
  const {steps, stimulus, cleanup} = await recipes.get(legacyId)(state);
  // Recorded until it succeeds, so reset can restore a file this case left changed.
  state.cleanup = cleanup ?? null;
  try {
    for (const step of steps) {
      state.budget();
      checkpoints.push(await state.session.checkpoint(item, {...step, owner: state.session}, state.invocation));
    }
  } finally {
    await cleanup?.();
    state.cleanup = null;
  }
  assert.deepEqual(checkpoints.map(point => point.id), steps.map(step => step.id));
  assert(checkpoints.length);
  const recovery = await restore(state, item);
  state.currentItem = null;
  const result = evidence.writeExclusive(state.root, state.relative + '/' + item.id + '.json',
    {id: item.id, revision: state.revision, stimulus, expected: steps.map(({id, checks}) => ({id, checks})),
      checkpoints, reset: recovery});
  state.evidence.push(result);
  return [result, ...checkpoints.flatMap(point => [point.input, point.draw, point.image])].map(file =>
    path.join(state.root, file.path)).concat(recordName, 'inspection/terminal.json');
}

const hub = '/root/Inspection';
const summary = hub + '/Summary';
const work = hub + '/Shell/Workspace';
const browser = work + '/Controls/Browser';
const resources = browser + '/Resources';
const search = browser + '/Search';
const category = work + '/Navigation/Category';
const preview = work + '/Preview';
const current = preview + '/Surface/Current';
const world = current + '/WorldItems';
const check = (node, property, value) => ({node, property, value, match: 'equal'});
const absent = node => ({node, property: null, match: 'absent'});
const text = (node, value) => check(node, 'text', value);
const subject = id => text(summary + '/ResourceId', id);

async function choose(driver, owner, node, label, scroll) {
  const items = await owner.inspect(Array.from({length: 128}, (_, index) =>
    ({node, property: 'popup/item_' + index + '/text'})));
  const index = items.values.findIndex(entry => entry.value === label);
  assert(index >= 0, node + ' does not offer ' + label);
  // A menu that missed key taps is opened and walked once more; a second miss fails the step.
  let selected;
  for (let attempt = 1; attempt <= 2; attempt++) {
    await driver.click(node, {scroll});
    for (let row = 0; row <= index; row++) await driver.tap(40);
    await driver.tap(13);
    selected = (await owner.inspect([{node, property: 'selected'}])).values[0]?.value;
    if (selected === index) return;
  }
  assert.fail('INSPECTION_MENU_SELECTION ' + node + ' expected=' + index + ' ' + label + ' selected='
    + JSON.stringify(selected));
}

async function typeSearch(driver, value) {
  await driver.click(search);
  await driver.hold(17);
  try { await driver.tap(65); }
  finally { await driver.release(17); }
  await driver.tap(8);
  for (const character of value) {
    const key = character === '-' ? 0xbd : character === '.' ? 0xbe : character.toUpperCase().charCodeAt(0);
    assert((key >= 48 && key <= 90) || key === 0xbd || key === 0xbe, 'INSPECTION_SEARCH_KEY ' + character);
    await driver.tap(key);
  }
}

// The Items/IT-07 authored baseline, as the other hub drivers restore it after every case.
async function restore(state, item, lifetime = 1) {
  const step = {id: 'reset-' + lifetime, control: resources, checks: contracts.baseline, async drive(driver) {
    await choose(driver, state.session, category, 'Items');
    await typeSearch(driver, 'IT-07');
    await driver.click(resources, {firstRow: true});
    await typeSearch(driver, '');
    const shown = (await state.session.inspect([{node: preview + '/Metadata', property: 'visible'}])).values[0].value;
    if (shown) await driver.click(preview + '/Actions/Details');
  }};
  return state.session.restore(item, [step], state.invocation, lifetime);
}

// InspectionRoot.Rows writes the count line and its recovery hint; InspectionBrowser.SelectionName and
// SelectionStatus write the two summary lines of an empty selection.
const unknownId = 'IT-NO-DATA';
recipes.set(worldFamily + 'empty', async () => ({
  stimulus: 'Search of the category Items for ' + unknownId + ', which no resource has',
  steps: [{id: 'search-unknown-item', control: search, checks: [
    check(resources, 'item_count', 0),
    text(browser + '/Count', '0 results — No resources match. Clear the filter or choose another category.'),
    subject(''), text(summary + '/ResourceName', 'No resource selected'),
    text(summary + '/Status', 'Unavailable — choose a matching resource'), absent(world)],
  async drive(driver) {
    await choose(driver, this.owner, category, 'Items');
    await typeSearch(driver, unknownId);
  }}],
}));

module.exports = {open, close, reset, budgetMs, recipes,
  cases: Object.fromEntries([...recipes.keys()].map(id => ['asset-pipeline.' + id, state => perform(state, id)]))};
