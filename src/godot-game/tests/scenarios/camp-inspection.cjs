'use strict';

// Phase 7 inspection hub driver for the six Phase 4 UI-FORMS-CONTROLS handoff rows owned by Phase 7 (D-24, A-05).
// It follows survivors-inspection.cjs: the session lifecycle is the same, close and reset are the Phase 6 exports,
// and each recipe opens the kept hub UI resource whose authored settings-errors.json sample carries the row's
// backstop, then selects that sample through the State choice and asserts its authored observations.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const handoff = require('../../tools/asset-pipeline/handoff.json')['7'];
const scenarios = require('../../tools/asset-pipeline/scenarios.cjs');
const evidence = require('../../tools/asset-pipeline/evidence.cjs');
// evidence.cjs has no hash export; it uses this content.cjs function internally.
const {hash} = require('../../tools/asset-pipeline/content.cjs');
const contracts = require('../../tools/asset-pipeline/rendered-contracts.cjs');
const processes = require('../../tools/asset-pipeline/rendered-process.cjs');
const desktop = require('../../tools/gameplay-checks/rendered.cjs');
// Generic over driver state, and they carry the Phase 6 repair history.
const {close, reset, requireColumn} = require('./survivors-inspection.cjs');

const recipes = new Map();
const recordName = 'inspection-cleanup.json';
const family = 'UIH.UI-FORMS-CONTROLS.';
const formsFile = 'src/godot-game/game/content/ui/settings-errors.json';
// IdentityKit.UiSampleMatches: UI-25 lists the settings samples and UI-27 the diagnostics samples.
const surfaceResources = {settings: 'UI-25', diagnostics: 'UI-27'};

// Each allowance is at least 1.4 times the measured duration of its Phase 6 analog in the last Phase 6 run
// (06-RENDERED-EVIDENCE.md:1165): the two-step UI-COLLECTIONS cases took up to 60 054 ms, so the two-step 85 000 ms
// allowance covers 1.4 × 60 054 ms; the three-step UI-COLLECTIONS.overflow took 98 711 ms, so the three-step
// 140 000 ms allowance covers 1.4 × 98 711 ms. Rendered runs wait for 07-31, which records the first Phase 7
// durations and recalibrates. The session allowance covers the launch, and each case adds one reset.
const caseAllowanceMs = {[family + 'overflow']: 140_000, [family + 'long-text']: 140_000};
const familyAllowanceMs = {[family]: 85_000};
const sessionAllowanceMs = 60_000;
const resetAllowanceMs = 10_000;

function budgetMs(ids) {
  assert(Array.isArray(ids) && ids.length > 0, 'INSPECTION_BUDGET_SELECTION');
  return ids.reduce((total, id) => {
    const legacyId = id.replace(/^asset-pipeline\./, '');
    assert(handoff.includes(legacyId), 'INSPECTION_BUDGET_CASE ' + id);
    const prefix = Object.keys(familyAllowanceMs).find(name => legacyId.startsWith(name));
    const allowance = caseAllowanceMs[legacyId] ?? familyAllowanceMs[prefix];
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
  // Recorded until it succeeds, so reset can restore a fixture this case left edited.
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
const resource = current + '/ResourcePreview';
const choices = resource + '/Controls/State';
const libraryScroll = resource + '/Art/LibraryScroll';
const collection = libraryScroll + '/Surface';
// SessionLayouts.ProjectSettings: the Settings panel the presenter adds to the library surface.
const localScroll = collection + '/Settings/Frame/Viewport/Extent/Canvas/LocalScroll';
const content = localScroll + '/Content';
const check = (node, property, value) => ({node, property, value, match: 'equal'});
const exists = node => ({node, property: null, match: 'present'});
const absent = node => ({node, property: null, match: 'absent'});
const positive = (node, property) => ({node, property, match: 'positive-count'});
const text =(node, value) => check(node, 'text', value);
const subject = id => text(summary + '/ResourceId', id);
const sample = (key, value, node, property) => ({node, property, key, value, match: 'field'});
const view = (key, value) => sample(key, value, resource, 'metadata/resource_view');
const library = (key, value) => sample(key, value, collection, 'metadata/ui_library');
const option = (id, node, label, checks = [], scroll) => ({
  id, control: node, checks, async drive(driver) {
    await choose(driver, this.owner, node, label, scroll);
  },
});

const columnOption = (id, label, checks, art) => {
  const step = option(id, choices, label, checks);
  return {...step, async drive(driver) {
    await requireColumn(this.owner, art);
    await step.drive.call(this, driver);
  }};
};

async function choose(driver, owner, node, label, scroll) {
  const items = await owner.inspect(Array.from({length: 128}, (_, index) =>
    ({node, property: 'popup/item_' + index + '/text'})));
  const index = items.values.findIndex(entry => entry.value === label);
  assert(index >= 0, node + ' does not offer ' + label);
  // Diagnostic run 905d4778: all 12 Down taps for UI-COLLECTIONS.loading were acknowledged, yet the menu chose the
  // row 7 taps down. A menu that missed taps is opened and walked once more; a second miss fails the step.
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
    const key = character === '-' ? 0xbd : character === ' ' ? 32 : character.toUpperCase().charCodeAt(0);
    assert((key >= 48 && key <= 90) || key === 0xbd || key === 32);
    await driver.tap(key);
  }
}

function resourceStep(id, kind, identity, checks = []) {
  return {id, control: resources, checks: [subject(identity), ...checks], async drive(driver) {
    await choose(driver, this.owner, category, kind);
    await typeSearch(driver, identity);
    await driver.click(resources, {firstRow: true});
  }};
}

// The Items/IT-07 authored baseline, as the Phase 6 driver restores it after every case.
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

// The one authored sample whose backstop is the row's state, and the hub resource that lists its surface.
function formsSample(root, backstop) {
  const bytes = fs.readFileSync(path.join(root, formsFile));
  const matches = JSON.parse(bytes.toString('utf8')).samples.filter(entry => entry.backstop === backstop);
  assert.equal(matches.length, 1, 'INSPECTION_FORMS_BACKSTOP ' + backstop);
  const [sample] = matches;
  const resource = Object.hasOwn(surfaceResources, sample.surface) ? surfaceResources[sample.surface] : null;
  assert(resource, 'INSPECTION_FORMS_SURFACE ' + sample.id);
  return {sample, resource, bytes};
}

const openForms = resourceId => resourceStep('open-forms-resource', 'UI', resourceId,
  [library('controller', 'SessionLayouts'), library('fixture', 'settings-errors'), library('id', resourceId)]);

// SessionLayouts.Diagnostics: one Label per authored diagnostic, composed exactly as the presenter writes it.
const diagnosticCount = sample => ({node: content + '/Diagnostics', property: null, childClass: 'Label',
  value: sample.diagnostics.length, match: 'child-count'});
const diagnosticLine = row => row.id + ': ' + row.file + ', field ' + row.field + ', value ' + row.value + ' — '
  + row.reason + ' · Unavailable · Pack incomplete';
const firstDiagnostic = sample => text(content + '/Diagnostics/Diagnostic0', diagnosticLine(sample.diagnostics[0]));

// The declared state of each 04-SCENARIOS procedure, derived from the authored sample at recipe time.
const declaredChecks = {
  empty: sample => [text(content + '/Bindings/Empty', 'No input actions available — 0 results.'),
    absent(content + '/Bindings/Binding1'), diagnosticCount(sample)],
  loading: () => [text(content + '/Loading', 'Loading local preferences — wait; World continues.'),
    check(content + '/Preferences/Fullscreen', 'disabled', true),
    check(content + '/Preferences/Resolution', 'disabled', true)],
  error: sample => [diagnosticCount(sample), firstDiagnostic(sample), check(content + '/Recheck', 'disabled', false),
    exists(content + '/CopyDetails'), exists(content + '/Return')],
  // Bindings child 0 is the caption, so the k-th authored binding is the row named Binding<k>.
  partial: sample => [...sample.bindings.map((binding, index) =>
    text(content + '/Bindings/Binding' + (index + 1) + '/Action', binding.action)),
  diagnosticCount(sample), firstDiagnostic(sample)],
  overflow: sample => [diagnosticCount(sample)],
  // TextServer.AutowrapMode.WordSmart is 3.
  'long-text': sample => [text(content + '/Title', sample.title), text(content + '/Expanded', sample.expanded),
    check(content + '/Expanded', 'autowrap_mode', 3)],
};

// Opening a surface resource shows its first sample (Choices.Select(0)), so choosing that sample is no transition;
// a preceding step first shows the surface's next sample (07-31 Run 1, UI-FORMS-CONTROLS.error).
function leaveFirst(root, sample) {
  const samples = JSON.parse(fs.readFileSync(path.join(root, formsFile), 'utf8')).samples
    .filter(entry => entry.surface === sample.surface);
  if (samples[0]?.id !== sample.id || samples.length < 2) return [];
  return [columnOption('show-next-sample', samples[1].id, [view('state', samples[1].id)], {library: true})];
}

function showState(suffix, sample) {
  return columnOption('show-' + suffix, sample.id, [view('state', sample.id), text(content + '/Identity', sample.id),
    text(content + '/Status', sample.status), text(content + '/World', 'World continues'),
    ...declaredChecks[suffix](sample)], {library: true});
}

// D-40 (07-31 Run 6 F57): scrolls the Settings form with the mouse wheel over the form until `target` is shown whole
// (scenarios.wheelReveal), as a player does. The wheel moves the form's LocalScroll first, then the next scroll
// container out that can still move: measured headless in repair round 10, the Settings Viewport shows no scrollbar,
// so the library scroll that holds it. The former track clicks on the form's vertical bar stopped at the library's
// horizontal end (INSPECTION_SCROLL_END, Run 6). A target the wheel brings fully down but leaves beside the library's
// view is shown by a track click on the library's own horizontal bar.
const wheelForm = (id, target, checks) => ({id, control: localScroll, checks: [positive(localScroll, 'scroll_vertical'),
  exists(target), ...checks], drive: driver => driver.wheel(target, {over: localScroll, pan: libraryScroll})});

// overflow scrolls its overflowed form to the last diagnostic; long-text proves the Phase 4 ui-kit observation
// last-control-reachable for UI-FORMS-CONTROLS/long-text with its last control, Return.
const reachSteps = {
  overflow: sample => {
    assert(sample.diagnostics.length > 0, 'INSPECTION_FORMS_OVERFLOW ' + sample.id);
    return [wheelForm('scroll-overflowed-form', content + '/Diagnostics/Diagnostic' + (sample.diagnostics.length - 1),
      [view('state', sample.id)])];
  },
  'long-text': () => [wheelForm('reach-last-control', content + '/Return', [])],
};

for (const legacyId of handoff) {
  const suffix = legacyId.slice(family.length);
  assert(Object.hasOwn(declaredChecks, suffix), 'INSPECTION_FORMS_BACKSTOP ' + suffix);
  recipes.set(legacyId, async state => {
    const {sample, resource, bytes} = formsSample(state.root, suffix);
    return {stimulus: {path: 'content/ui/settings-errors.json', sha256: hash(bytes), sample: sample.id, resource},
      steps: [openForms(resource), ...leaveFirst(state.root, sample), showState(suffix, sample),
        ...(reachSteps[suffix]?.(sample) ?? [])]};
  });
}

assert.deepEqual([...recipes.keys()], [...handoff], 'exact Phase 7 asset handoff recipes');

module.exports = {open, close, reset, budgetMs, recipes, formsSample,
  endFiles: [/^inspection-cleanup\.json$/, /^terminal\.json$/],
  cases: Object.fromEntries(handoff.map(id => ['asset-pipeline.' + id, state => perform(state, id)]))};
