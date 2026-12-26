'use strict';

// Inspection hub driver of the campaign hand-off rows: the world and item preview states and the map samples.
// The lifecycle follows camp-inspection.cjs; close and reset are the exports of survivors-inspection.cjs. Each recipe
// opens a kept hub resource with real input and compares what its presenter writes from the authored file.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const handoff = require('../../tools/asset-pipeline/handoff.json')['8'];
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
const worldFamily = 'UIH.WORLD-ITEM-PREVIEW.';
const mapFamily = 'UIH.UI-FIXTURE-PREVIEW.';

// At least 1.4 times the first measured pass: 45 to 61 s for a short world row, 62 to 76 s for a short map row, and
// 74 to 92 s for a longer one. The error row of the world family has two steps but types two IDs, one of them
// 15 characters long, so it sends as many inputs as a longer row.
const caseAllowanceMs = {[worldFamily + 'error']: 140_000, [worldFamily + 'overflow']: 140_000,
  [mapFamily + 'overflow']: 140_000};
const familyAllowanceMs = {[worldFamily]: 90_000, [mapFamily]: 110_000};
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
const toolbar = hub + '/Shell/Toolbar';
const work = hub + '/Shell/Workspace';
const browser = work + '/Controls/Browser';
const resources = browser + '/Resources';
const search = browser + '/Search';
const category = work + '/Navigation/Category';
const preview = work + '/Preview';
const current = preview + '/Surface/Current';
const failures = preview + '/Failures';
const world = current + '/WorldItems';
const inspectorScroll = world + '/InspectorScroll';
const inspectorBody = inspectorScroll + '/Body';
const worldChoices = inspectorBody + '/Choices';
const worldArt = inspectorBody + '/Art';
const check = (node, property, value) => ({node, property, value, match: 'equal'});
const includes = (node, property, value) => ({node, property, value, match: 'contains'});
const exists = node => ({node, property: null, match: 'present'});
const absent = node => ({node, property: null, match: 'absent'});
const text = (node, value) => check(node, 'text', value);
const positive = (node, property) => ({node, property, match: 'positive-count'});
// A Vector2 as the remote debugger sends it.
const vector = (x, y) => ({type: 5, values: [x, y]});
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

// The authored state of a world row: what to do and what the preview must show.
const worldFile = 'content/fixtures/world-states.json';
function worldState(root, suffix) {
  const bytes = fs.readFileSync(path.join(root, 'src/godot-game/game', worldFile));
  const matches = JSON.parse(bytes.toString('utf8')).backstops
    .filter(entry => 'UIH.' + entry.id === worldFamily + suffix);
  assert.equal(matches.length, 1, 'INSPECTION_WORLD_BACKSTOP ' + worldFamily + suffix);
  return {path: worldFile, sha256: hash(bytes), action: matches[0].action, expected: matches[0].expected};
}

const worldRow = (suffix, recipe) => recipes.set(worldFamily + suffix, async state => {
  const {changed, ...steps} = recipe(state);
  return {stimulus: {...worldState(state.root, suffix), ...(changed ? {changed} : {})}, ...steps};
});

// InspectionRoot.Rows writes the count line and its recovery hint; InspectionBrowser.SelectionName and
// SelectionStatus write the two summary lines of an empty selection.
worldRow('empty', () => ({steps: [{id: 'search-unknown-item', control: search, checks: [
  check(resources, 'item_count', 0),
  text(browser + '/Count', '0 results — No resources match. Clear the filter or choose another category.'),
  subject(''), text(summary + '/ResourceName', 'No resource selected'),
  text(summary + '/Status', 'Unavailable — choose a matching resource'), absent(world)],
async drive(driver) {
  await choose(driver, this.owner, category, 'Items');
  await typeSearch(driver, 'IT-NO-DATA');
}}]}));

// InspectionRoot.Recheck writes the three texts and retires the preview. The status line names another file in every
// frame, so it never settles and is not compared. The search text makes choosing the baseline item a transition.
worldRow('loading', () => ({steps: [
  resourceStep('show-item', 'Items', 'IT-07', [text(search, 'it-07'), exists(worldArt + '/ItemsWeaponsPreview')]),
  {id: 'recheck-shown-item', control: toolbar + '/Recheck', checks: [
    text(toolbar + '/Operation', 'Reading declared packaged resources'), check(toolbar + '/Cancel', 'disabled', false),
    text(summary + '/PackStatus', '0/180 obligations · Pack incomplete — Loading'), absent(world)],
  drive: driver => driver.click(toolbar + '/Recheck')},
]}));

// The atlas of the items 11 to 24. The hub reads it from disk when one of them is selected.
const atlas = 'assets/equipment/items-11-24.png';

// WorldInspectorViews.SelectInspector writes the error, with the code and path of WorldInspectorChrome.InspectorBytes.
const missingAtlas = id => 'Error — ' + id + ' — WORLD_INSPECTOR_MISSING ' + atlas
  + '; choose another resource or Recheck';

// Selects an item whose atlas is gone from the prepared project. The cleanup writes the original bytes back.
function withoutAtlas(state, id, item, checks) {
  const variant = fixture(state, atlas, () => null);
  const step = resourceStep(id, 'Items', item, checks);
  return {variant, step: {...step, async drive(driver) {
    variant.edit();
    await step.drive.call(this, driver);
  }}};
}

// WorldInspectorViews.SelectInspector writes this status after the view is built.
const openWorld = id => resourceStep(id, 'Buildings/world', 'world.assembled', [
  includes(inspectorBody + '/Identity', 'text', 'world.assembled\nPopulated — authored view'),
  exists(worldArt + '/Content/WorldPreview')]);

// InspectionRoot.Read writes the line of the failure list. The world loads while the atlas is still missing.
worldRow('error', state => {
  const {variant, step} = withoutAtlas(state, 'select-item-without-atlas', 'IT-11', [
    text(summary + '/Status', missingAtlas('IT-11')),
    includes(inspectorBody + '/Identity', 'text', missingAtlas('IT-11')),
    includes(failures, 'text', 'res://' + atlas + ', field bytes, value read — missing or oversized resource'),
    check(failures, 'visible', true), check(failures, 'selecting_enabled', true),
    absent(worldArt + '/ItemsWeaponsPreview'), absent(worldArt + '/ItemsWearablesPreview')]);
  return {changed: variant.identity, cleanup: variant.restore, steps: [step, openWorld('select-valid-world')]};
});

// WorldInspectorChrome.AttachInspector sets the range of Pan, and TransformInspectorArt places the art. A click gives
// the slider the focus and sets it to its middle; Home (36) and End (35) then move it to its two ends.
const zoom = 8, panEnd = 2560;
const panStep = (id, key, pan) => ({id, control: worldChoices + '/Pan', checks: [
  check(worldChoices + '/Pan', 'value', pan),
  check(worldArt + '/Content', 'position', vector(280 - pan * zoom, 280))],
async drive(driver) {
  await driver.click(worldChoices + '/Pan', {scroll: inspectorScroll});
  await driver.tap(key);
}});
worldRow('overflow', () => ({steps: [
  openWorld('open-assembled-world'),
  {id: 'zoom-to-the-limit', control: worldChoices + '/Zoom', checks: [check(worldChoices + '/Zoom', 'selected', 3),
    check(worldArt + '/Content', 'scale', vector(zoom, zoom))],
  async drive(driver) { await choose(driver, this.owner, worldChoices + '/Zoom', zoom + 'x', inspectorScroll); }},
  panStep('pan-to-the-left-end', 36, -panEnd),
  panStep('pan-to-the-right-end', 35, panEnd),
  {id: 'scroll-the-body', control: inspectorScroll, checks: [positive(inspectorScroll, 'scroll_vertical'),
    check(inspectorScroll, 'clip_contents', true)],
  drive: driver => driver.click(inspectorScroll + '/_v_scroll', {scrollPage: 1})},
]}));

// The authored action is a diagnostic longer than one row. WorldInspectorChrome.ShowInspector writes the identity, and
// AttachInspector makes it read-only and wrapped (TextEdit.LineWrappingMode.Boundary is 1).
worldRow('long-text', state => {
  const {variant, step} = withoutAtlas(state, 'show-long-diagnostic', 'IT-24', [
    includes(inspectorBody + '/Identity', 'text', 'IT-24\n' + missingAtlas('IT-24') + '\n'),
    check(inspectorBody + '/Identity', 'wrap_mode', 1), check(inspectorBody + '/Identity', 'editable', false),
    check(inspectorBody + '/Identity', 'selecting_enabled', true), check(preview + '/Metadata', 'visible', false)]);
  return {changed: variant.identity, cleanup: variant.restore, steps: [step]};
});

// The map samples. They are authored pictures of the hub: some still name a warning the game no longer has, and they
// prove nothing about the game. UI-20 opens with the first `map.` sample (ResourceLibrary.UiSampleMatches); only the
// presenter's own selector lists the others (CampMapView.MapControls).
const mapFile = 'content/ui/map-spectator-warnings.json';
const mapResource = 'UI-20';
const libraryScroll = current + '/ResourcePreview/Art/LibraryScroll';
const library = libraryScroll + '/Surface';
const mapSelector = library + '/InspectionControls/State';
const mapPanel = library + '/Map';
const mapScroll = mapPanel + '/Scroll';
const mapContent = mapScroll + '/Content';
const mapMessages = library + '/Warnings';
const openedLibrary = (key, value) =>
  ({node: library, property: 'metadata/ui_library', key, value, match: 'field'});
const labels = (node, count) => ({node, property: null, childClass: 'Label', value: count, match: 'child-count'});

// The one authored sample of a row.
function mapSample(root, legacyId) {
  const bytes = fs.readFileSync(path.join(root, 'src/godot-game/game', mapFile));
  const {id, samples, backstops} = JSON.parse(bytes.toString('utf8'));
  const wanted = Object.hasOwn(backstops, legacyId) ? backstops[legacyId] : null;
  const matches = samples.filter(entry => entry.id === wanted);
  const rows = Object.values(backstops).filter(entry => entry === wanted);
  assert(matches.length === 1 && rows.length === 1, 'INSPECTION_MAP_BACKSTOP ' + legacyId);
  return {sample: matches[0], samples, document: id, bytes};
}

const mapOption = (id, sample, checks) => ({id, control: mapSelector,
  checks: [check(mapPanel, 'metadata/resource_id', sample.id), ...checks], async drive(driver) {
    await requireColumn(this.owner, {library: true});
    await choose(driver, this.owner, mapSelector, sample.id, libraryScroll);
  }});

// Choosing the sample that the resource opened with changes nothing, so such a row first shows the next one.
function leaveFirst(samples, sample) {
  if (samples.find(entry => entry.id.startsWith('map.')).id !== sample.id) return [];
  return [mapOption('show-next-sample', samples[(samples.indexOf(sample) + 1) % samples.length], [])];
}

// CampMapView writes the texts: MapView the scope and the reason, MapTerrain the legend, MapMarkers one label for each
// known portal, each defence and each player, and Spectator the follow line. Label.autowrap_mode 3 is WordSmart.
// Only a control has a mouse filter (2 is Ignore): the messages belong to the preview and do not lie over the hub.
const mapChecks = sample => [
  text(mapContent + '/Scope', 'Layout example · shared explored map · world continues'),
  text(mapContent + '/Status', sample.reason), check(mapContent + '/Status', 'autowrap_mode', 3),
  text(mapContent + '/Legend', 'Shared explored ' + sample.exploredFrom + ' to ' + sample.exploredTo
    + ' · Dark: unexplored · Portal: active/destroyed · Defense · P1–P4 number/name/shape'),
  check(mapMessages, 'mouse_filter', 2), labels(mapMessages + '/WarningScroll/Messages', sample.notifications.length),
  labels(mapContent + '/players', sample.players.length),
  labels(mapContent + '/portals', sample.portals.filter(portal => portal.known).length),
  labels(mapContent + '/defenses', sample.defenses.length),
  ...(sample.players.length ? [] : [text(mapContent + '/Follow', 'No living teammate available to follow.'),
    check(mapContent + '/Previous', 'disabled', true), check(mapContent + '/Next', 'disabled', true)]),
];

// The wheel over the map moves its own scroll container first and then the library around it, down to the last line of
// the map, which Spectator writes.
const mapEnd = sample => ({id: 'scroll-to-the-map-end', control: mapScroll, checks: [
  positive(mapScroll, 'scroll_vertical'), text(mapContent + '/Transfer', sample.succession)],
drive: driver => driver.wheel(mapContent + '/Transfer', {over: mapScroll, pan: libraryScroll})});

for (const suffix of ['empty', 'loading', 'error', 'partial', 'overflow', 'long-text']) {
  recipes.set(mapFamily + suffix, async state => {
    const {sample, samples, document, bytes} = mapSample(state.root, mapFamily + suffix);
    return {stimulus: {path: mapFile, sha256: hash(bytes), sample: sample.id, resource: mapResource}, steps: [
      resourceStep('open-map-resource', 'UI', mapResource, [openedLibrary('controller', 'CampLayouts'),
        openedLibrary('fixture', document), openedLibrary('id', mapResource)]),
      ...leaveFirst(samples, sample), mapOption('show-' + suffix, sample, mapChecks(sample)),
      ...(suffix === 'overflow' ? [mapEnd(sample)] : [])]};
  });
}

assert.deepEqual([...recipes.keys()], handoff, 'exact campaign hand-off recipes');

module.exports = {open, close, reset, budgetMs, recipes, mapSample,
  endFiles: [/^inspection-cleanup\.json$/, /^terminal\.json$/],
  cases: Object.fromEntries(handoff.map(id => ['asset-pipeline.' + id, state => perform(state, id)]))};
