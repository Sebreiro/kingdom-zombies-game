'use strict';

// Inspection hub driver of the hand-off rows of phase 9: the text and data pages, the sound page and seven mixed checks.
// The lifecycle follows campaign-inspection.cjs; close and reset are the exports of survivors-inspection.cjs. Each recipe
// opens a kept hub resource with real input and compares what its page writes with the authored file.
// No row says how something sounds: listening belongs to phase 10.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const handoff = require('../../tools/asset-pipeline/handoff.json')['9'];
const scenarios = require('../../tools/asset-pipeline/scenarios.cjs');
const evidence = require('../../tools/asset-pipeline/evidence.cjs');
// evidence.cjs has no hash export; it uses this content.cjs function internally.
const {hash} = require('../../tools/asset-pipeline/content.cjs');
const contracts = require('../../tools/asset-pipeline/rendered-contracts.cjs');
const processes = require('../../tools/asset-pipeline/rendered-process.cjs');
const desktop = require('../../tools/gameplay-checks/rendered.cjs');
const {close, reset, fixture, requireColumn} = require('./survivors-inspection.cjs');

const recipes = new Map();
// close and reset read the cleanup record under this name.
const recordName = 'inspection-cleanup.json';
const textFamily = 'UIH.UI-TEXT-STATUS.';
const dataFamily = 'UIH.DATA-TEXT-INSPECTOR.';
const soundFamily = 'UIH.AUDIO-AUDITION.';
const mixedFamily = 'heldout.';

// First values, taken from the measured rows of the phases 6 to 8 with a reserve. Plan 09-23 measures the rows and sets
// each to 1.4 times its slowest pass, rounded up to 10 s, at least 60 s.
const caseAllowanceMs = {[textFamily + 'overflow']: 120_000, [dataFamily + 'overflow']: 120_000,
  [soundFamily + 'error']: 150_000, [soundFamily + 'partial']: 150_000, [soundFamily + 'zero-one-many']: 150_000,
  [mixedFamily + 'H25']: 240_000, [mixedFamily + 'H26']: 240_000};
const familyAllowanceMs = {[textFamily]: 90_000, [dataFamily]: 90_000, [soundFamily]: 110_000, [mixedFamily]: 200_000};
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
const data = current + '/DataText/Body';
const detail = data + '/Detail';
const check = (node, property, value) => ({node, property, value, match: 'equal'});
const includes = (node, property, value) => ({node, property, value, match: 'contains'});
const text = (node, value) => check(node, 'text', value);
const positive = (node, property) => ({node, property, match: 'positive-count'});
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

function resourceStep(id, kind, identity, checks = []) {
  return {id, control: resources, checks: [subject(identity), ...checks], async drive(driver) {
    await choose(driver, this.owner, category, kind);
    await typeSearch(driver, identity);
    await driver.click(resources, {firstRow: true});
  }};
}

// The authored files that a recipe relies on, read at the moment of the run.
function authored(root, ...files) {
  const read = files.map(file => {
    const bytes = fs.readFileSync(path.join(root, 'src/godot-game/game', file));
    return {file, bytes, source: bytes.toString('utf8')};
  });
  return {stimulus: {authored: read.map(({file, bytes}) => ({path: file, sha256: hash(bytes)}))},
    documents: read.map(({source}) => ({source, value: JSON.parse(source)}))};
}

// Every text of a page that a recipe compares comes from here, so a self-test can find each one in the page's source.
const dataTexts = {
  empty: 'No fields available. Choose another definition.\n0 results',
};
const openedState = 'populated';

// DataTextPane.Project writes the first line of the page: the ID, the state and a fixed status.
const identity = (resource, state) => includes(data + '/Identity', 'text', resource + ' · ' + state + ' · ');
const openData = (resource, checks = []) => resourceStep('open-' + resource.toLowerCase(), 'Data/text', resource,
  [identity(resource, openedState), ...checks]);
const dataState = (id, resource, state, checks) => ({id, control: data + '/Choices/State',
  checks: [subject(resource), identity(resource, state), ...checks],
  async drive(driver) { await choose(driver, this.owner, data + '/Choices/State', state); }});

recipes.set(textFamily + 'empty', async state => ({
  stimulus: {...authored(state.root, 'content/text/en.json').stimulus, resource: 'TXT-01'},
  steps: [openData('TXT-01'), dataState('show-empty', 'TXT-01', 'empty', [text(detail, dataTexts.empty)])],
}));

module.exports = {open, close, reset, budgetMs, recipes, dataTexts,
  endFiles: [/^inspection-cleanup\.json$/, /^terminal\.json$/],
  cases: Object.fromEntries([...recipes.keys()].map(id => ['asset-pipeline.' + id, state => perform(state, id)]))};
