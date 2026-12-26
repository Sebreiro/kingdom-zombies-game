'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const handoff = require('../../tools/asset-pipeline/handoff.json')['6'];
const scenarios = require('../../tools/asset-pipeline/scenarios.cjs');
const evidence = require('../../tools/asset-pipeline/evidence.cjs');
// evidence.cjs has no hash export; it uses this content.cjs function internally.
const {hash} = require('../../tools/asset-pipeline/content.cjs');
const contracts = require('../../tools/asset-pipeline/rendered-contracts.cjs');
const processes = require('../../tools/asset-pipeline/rendered-process.cjs');
const desktop = require('../../tools/gameplay-checks/rendered.cjs');

const recipes = new Map();
const recordName = 'inspection-cleanup.json';

// Each allowance is about 1.4 times the slowest measured full-step run of its case (06-RENDERED-EVIDENCE, repair
// round 3d). The session allowance covers the launch, and each case adds one reset.
const caseAllowanceMs = {'heldout.H14': 320_000, 'heldout.H16': 150_000, 'heldout.H17': 230_000,
  'heldout.H18': 470_000, 'UIH.UI-COLLECTIONS.overflow': 140_000, 'UIH.UI-COLLECTIONS.zero-one-many': 120_000};
const familyAllowanceMs = {'UIH.UI-COLLECTIONS.': 85_000, 'UIH.CHARACTER-PREVIEW.': 80_000};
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

async function close(state) {
  const finished = await state.session.close();
  state.launches.push({role: finished.record.role, pid: finished.record.pid});
  evidence.validateProcess(finished.record);
  scenarios.validateProcessRuntime(state.root, state.build, finished.record);
  assert.equal(evidence.git(state.root, ['rev-parse', 'HEAD']).trim(), state.revision);
  assert.equal(evidence.git(state.root, ['status', '--porcelain']).trim(), '');
  evidence.writeExclusive(state.root, state.relative + '/' + recordName,
    {revision: state.revision, process: finished.ref, preparation: state.preparation, cases: state.evidence,
      resets: state.resets});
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
  const reset = await restore(state, item);
  state.currentItem = null;
  const result = evidence.writeExclusive(state.root, state.relative + '/' + item.id + '.json',
    {id: item.id, revision: state.revision, stimulus, expected: steps.map(({id, checks}) => ({id, checks})),
      checkpoints, reset});
  state.evidence.push(result);
  return [result, ...checkpoints.flatMap(point => [point.input, point.draw, point.image])].map(file =>
    path.join(state.root, file.path)).concat(recordName, 'inspection/terminal.json');
}

const hub = '/root/Inspection';
const summary = hub + '/Summary';
const work = hub + '/Shell/Workspace';
const toolbar = hub + '/Shell/Toolbar';
const browser = work + '/Controls/Browser';
const resources = browser + '/Resources';
const search = browser + '/Search';
const category = work + '/Navigation/Category';
const preview = work + '/Preview';
const current = preview + '/Surface/Current';
const character = current + '/Character';
const characterScroll = character + '/Controls';
const slots = characterScroll + '/Slots';
const resource = current + '/ResourcePreview';
const corpse = resource + '/Art/Corpse';
const choices = resource + '/Controls/State';
const collection = resource + '/Art/LibraryScroll/Surface';
const contents = collection + '/Inventory/Scroll/Content';
const check = (node, property, value) => ({node, property, value, match: 'equal'});
const includes = (node, property, value) => ({node, property, value, match: 'contains'});
const exists = node => ({node, property: null, match: 'present'});
const absent = node => ({node, property: null, match: 'absent'});
const text = (node, value) => check(node, 'text', value);
const subject = id => text(summary + '/ResourceId', id);
const sample = (key, value, node, property) =>
  ({node, property, key, value, match: 'field'});
const view = (key, value) => sample(key, value, resource, 'metadata/resource_view');
const appearance = (key, value) => sample(key, value, corpse, 'metadata/appearance');
const library = (key, value) => sample(key, value, collection, 'metadata/ui_library');
const oneBody = {node: corpse, property: null, childClass: 'Node2D', value: 1, match: 'child-count'};
const positive = (node, property) => ({node, property, match: 'positive-count'});
const click = (id, control, checks, scroll) => ({id, control, checks, drive: driver => driver.click(control, {scroll})});
// The rig page: its metas, the art layers of the rig and the equipment layers it shows in draw order.
const art = character + '/Rig/Art';
const rig = (key, value) => check(character, 'metadata/' + key, value);
function posed(clip, seconds) {
  assert(contracts.CLIPS.includes(clip), 'the content names no clip ' + clip);
  return [rig('clip', clip), rig('time', seconds)];
}
const layers = (...names) => [rig('layers', names.join(',')),
  ...names.map(name => check(art + '/' + name, 'visible', true))];
const hidden = name => check(art + '/' + name, 'visible', false);
const signature = id => [subject(id), rig('body', id), exists(art + '/Body_Torso')];
const simple = (stimulus, steps) => async () => ({stimulus, steps});
const option = (id, node, label, checks = [], scroll) => ({
  id, control: node, checks, async drive(driver) {
    await choose(driver, this.owner, node, label, scroll);
  },
});

// ResourceView control column (repair round 3 cause E, creator decision "Control column"): every control lies
// inside the clipped preview surface and ends left of where the art draws; a UI library starts right of it and
// stays inside.
const columnControls = ['Identity', 'State', 'Time', 'Play', 'Step'];
// IdentityKit.BodyInset: an authored body draws this far left of its origin, so a body view is measured from there.
const bodyInset = 24;

function columnFaults({surface, controls, art, libraryRect = null}) {
  const slack = 0.5;
  const inside = (rect, outer) => rect.x >= outer.x - slack && rect.y >= outer.y - slack
    && rect.x + rect.width <= outer.x + outer.width + slack
    && rect.y + rect.height <= outer.y + outer.height + slack;
  const overlaps = (one, other) => one.x < other.x + other.width && other.x < one.x + one.width
    && one.y < other.y + other.height && other.y < one.y + one.height;
  const faults = [];
  for (const [name, rect] of Object.entries(controls)) {
    if (!(rect.width > 0 && rect.height > 0) || !inside(rect, surface)) faults.push(name + ' outside surface');
    if (rect.x + rect.width > art + slack) faults.push(name + ' reaches the art at x=' + art);
    if (libraryRect && overlaps(rect, libraryRect)) faults.push(name + ' overlaps the library');
  }
  if (libraryRect && !inside(libraryRect, surface)) faults.push('library outside surface');
  return faults;
}

// The live inspector reports no global_position, so a node's origin is the sum of the local positions on its path
// below /root, as the click driver's controlBounds measures it. The art starts at the Art origin for a UI library and
// bodyInset left of the leftmost body for a view of bodies (RR3-02: a corpse draws left of its Art origin).
async function requireColumn(owner, {library: withLibrary = false, bodies = []} = {}) {
  const nodes = [preview + '/Surface', ...columnControls.map(name => resource + '/Controls/' + name)]
    .concat(withLibrary ? [resource + '/Art/LibraryScroll'] : []);
  const chain = node => node.split('/').slice(2).map((_, index, parts) =>
    '/root/' + parts.slice(0, index + 1).join('/'));
  const segments = [...new Set([...nodes, resource + '/Art', ...bodies].flatMap(chain))];
  const reads = [...nodes.map(node => ({node, property: 'size'})),
    ...segments.map(node => ({node, property: 'position'}))];
  const {values} = await owner.inspect(reads);
  const vector = index => {
    const value = values[index]?.value;
    assert(value?.type === 5 && value.values.length === 2,
      'INSPECTION_COLUMN_GEOMETRY ' + reads[index].node + ' ' + reads[index].property);
    return value.values;
  };
  const local = new Map(segments.map((node, index) => [node, vector(nodes.length + index)]));
  const origin = node => chain(node).reduce(([left, top], segment) =>
    [left + local.get(segment)[0], top + local.get(segment)[1]], [0, 0]);
  const rect = index => {
    const [[x, y], [width, height]] = [origin(nodes[index]), vector(index)];
    return {x, y, width, height};
  };
  const controls = Object.fromEntries(columnControls.map((name, index) => [name, rect(index + 1)]));
  const art = bodies.length ? Math.min(...bodies.map(node => origin(node)[0])) - bodyInset
    : origin(resource + '/Art')[0];
  const faults = columnFaults({surface: rect(0), controls, art,
    libraryRect: withLibrary ? rect(nodes.length - 1) : null});
  assert.equal(faults.length, 0, 'INSPECTION_COLUMN_LAYOUT ' + faults.join('; '));
}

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

const characterStep = (id = 'character', body = 'CH-06') => resourceStep(id, 'Characters', body, signature(body).slice(1));
const select = (id, name, label, checks = []) =>
  option(id, slots + '/' + name + '/Select', label, checks, characterScroll);
const transport = (id, name, checks) => click(id, slots + '/' + name, checks, characterScroll);
// One checkpoint after several presses of the same transport button.
const transports = (id, name, presses, checks) => ({id, control: slots + '/' + name, checks, async drive(driver) {
  for (let press = 0; press < presses; press++) await driver.click(slots + '/' + name, {scroll: characterScroll});
}});

// RigPreview.Step: a press advances the paused clip by this much and returns to the start once the clip end has
// been shown. The same rounding as the C# source.
const stepSeconds = 0.05;

function stepTimes(start, presses, length) {
  let time = start;
  for (let press = 0; press < presses; press++) {
    const next = Math.round((time + stepSeconds) * 10000) / 10000;
    time = next > length ? 0 : next;
  }
  return time;
}

// AN-03 opens the jump clip at this time (RigDefaults).
const jumpStart = 0.4;

function h16Steps(definition) {
  const walk = definition.clips.walk.seconds, jump = definition.clips.jump.seconds;
  let toEnd = 1;
  while (toEnd < 64 && stepTimes(jumpStart, toEnd, jump) !== jump) toEnd++;
  assert(walk > 2 * stepSeconds && toEnd > 1 && toEnd < 64, 'H16 clip lengths do not fit the step');
  return [
    resourceStep('authored-walk', 'Characters', 'AN-02', [rig('body', 'CH-01'), ...posed('walk', 0),
      exists(art + '/Body_Torso')]),
    transport('exact-second-frame', 'Step', posed('walk', stepTimes(0, 1, walk))),
    transport('exact-third-frame', 'Step', posed('walk', stepTimes(0, 2, walk))),
    resourceStep('start-jump', 'Characters', 'AN-03', [rig('body', 'CH-01'), ...posed('jump', jumpStart)]),
    transport('step-jump', 'Step', posed('jump', stepTimes(jumpStart, 1, jump))),
    transports('jump-clip-end', 'Step', toEnd - 1, posed('jump', jump)),
    transport('jump-loop-start', 'Step', posed('jump', 0)),
    transport('reset-authored-time', 'Reset', posed('jump', jumpStart)),
  ];
}

const locomotionFile = root => path.join(root, 'src/godot-game/game/content/animation/locomotion-melee.json');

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

function fixture(state, relative, transform) {
  const root = fs.realpathSync.native(path.resolve(state.root, state.build.sourceProject.path));
  const file = fs.realpathSync.native(path.join(root, relative));
  assert(file.startsWith(root + path.sep), 'fixture write escapes the prepared project');
  const source = fs.readFileSync(file);
  const changed = transform(source);
  return {
    identity: {path: relative, original: hash(source), prepared: changed ? hash(changed) : null},
    edit() {
      assert.deepEqual(fs.readFileSync(file), source, relative + ' already changed');
      if (changed) fs.writeFileSync(file, changed);
      else fs.unlinkSync(file);
    },
    restore() {
      fs.writeFileSync(file, source);
      assert.deepEqual(fs.readFileSync(file), source);
    },
  };
}

recipes.set('heldout.H14', async state => {
  const variant = fixture(state, 'content/fixtures/crowds.json', original => {
    const authored = JSON.parse(original);
    authored.actors.find(row => row.id === 'corpse-000').equipment = {};
    return Buffer.from(JSON.stringify(authored));
  });
  const gear = {torso: 'IT-13', headwear: 'IT-18', backpack: 'IT-24', left: 'IT-03', right: 'IT-04'};
  // The corpse is one frozen rig that shows exactly the fitted layers of the gear that remains on it.
  const inspectBody = (id, equipment, shown) => resourceStep(id, 'Characters', 'CH-13',
    [view('state', 'persistent corpse'), appearance('equipment', equipment), exists(corpse + '/Visual'),
      check(corpse + '/Visual/Rig', 'metadata/layers', shown), check(corpse + '/Visual/Rig', 'metadata/clip', 'death')]);
  const empty = inspectBody('empty-corpse', {}, '');
  const emptyDrive = empty.drive;
  empty.drive = async function (driver) {
    await typeSearch(driver, 'CH-06');
    await driver.click(resources, {firstRow: true});
    variant.edit();
    await emptyDrive.call(this, driver);
  };
  return {stimulus: variant.identity, cleanup: variant.restore, steps: [
    resourceStep('bow-preview', 'Characters', 'AN-07', [...posed('bow_hold_back', 0.5),
      ...layers('HeldBack_IT07', 'HeldBack_String', 'HeldBack_Arrow', 'HeldFront_IT02')]),
    select('actual-empty-ammo', 'left-arrow', 'Empty', [
      ...layers('HeldBack_IT07', 'HeldBack_String', 'HeldFront_IT02'), hidden('HeldBack_Arrow')]),
    select('empty-left', 'left', 'Empty', [...layers('HeldFront_IT02'), hidden('HeldBack_IT07'),
      hidden('HeldBack_String')]),
    select('empty-right', 'right', 'Empty', [rig('layers', ''), hidden('HeldFront_IT02')]),
    // The rig page has no item condition: a broken bow leaves the hands, and the fallback strike is the fist clip.
    select('broken-equipped-preview', 'Animation', 'strike_right_punch_a', [...posed('strike_right_punch_a', 0),
      rig('layers', '')]),
    // The structural guard is its own page: a fixed body with its bow arms, no rig and nothing to loot.
    resourceStep('intrinsic-guard', 'Characters', 'AN-18', [view('controller', 'GuardPreview'), absent(character),
      exists(resource + '/Art/Guard/Body'), exists(resource + '/Art/Guard/Arms'),
      sample('loot', false, resource + '/Art/Guard', 'metadata/guard')]),
    inspectBody('nonempty-corpse', gear,
      'HeldBack_IT03,IT13_ArmBack,IT24_Pack,IT13_Torso,IT24_Strap,IT18_Head,HeldFront_IT04,IT13_ArmFront'), empty,
  ]};
});

// Expectations derive from the authored track of the checkout under test, never from observations.
recipes.set('heldout.H16', async state => ({
  stimulus: 'Authored clip time, frame step and clip end boundaries',
  steps: h16Steps(JSON.parse(fs.readFileSync(locomotionFile(state.root), 'utf8'))),
}));

recipes.set('heldout.H17', simple('Current transport reset and silent persistent corpse restore', [
  characterStep('character-preview', 'CH-04'),
  select('walking', 'Animation', 'walk', posed('walk', 0)),
  select('active-melee', 'Animation', 'strike_right_punch_a', posed('strike_right_punch_a', 0)),
  transport('advance-transport', 'Step', posed('strike_right_punch_a', stepTimes(0, 1, 1))),
  transport('reset-transport', 'Reset', [rig('body', 'CH-04'), ...posed('idle', 0), rig('layers', ''),
    rig('playing', false)]),
  resourceStep('persistent-corpse', 'Characters', 'CH-13', [appearance('eventCount', 0),
    appearance('currentLoops', 0), appearance('transientVisible', false), oneBody]),
  columnOption('explicit-death', 'current death', [view('state', 'current death'), appearance('eventCount', 1)],
    {bodies: [corpse]}),
  // A silent restore neither replays nor forgets the one explicit death: AppearanceState.Restore keeps eventCount
  // (AppearanceStateTests.Restore_ReplacementGear_AppliesSilentlyAndDetachesInputs); only Reset clears it.
  option('restore-silent-corpse', choices, 'persistent corpse', [view('state', 'persistent corpse'),
    appearance('eventCount', 1), appearance('currentLoops', 0), appearance('transientVisible', false), oneBody]),
  click('step-restored-corpse', resource + '/Controls/Step', [view('time', 0.125),
    appearance('eventCount', 1), appearance('currentLoops', 0), appearance('transientVisible', false), oneBody]),
]));

recipes.set('heldout.H18', simple('Replace a body and its actual gear while a walk and a strike are stepped', [
  characterStep('walking-melee-body', 'CH-04'),
  select('held-left', 'left', 'IT-05', [...layers('HeldBack_IT05'),
    check(art + '/HeldBack_IT05', 'metadata/item', 'IT-05')]),
  select('held-right', 'right', 'IT-06', [...layers('HeldBack_IT05', 'HeldFront_IT06'),
    check(art + '/HeldFront_IT06', 'metadata/item', 'IT-06')]),
  select('start-locomotion', 'Animation', 'walk', [...posed('walk', 0), ...layers('HeldBack_IT05', 'HeldFront_IT06')]),
  // Two swung weapons strike with the clip of both hands.
  select('start-melee', 'Animation', 'strike_both_swing_swing', [...posed('strike_both_swing_swing', 0),
    ...layers('HeldBack_IT05', 'HeldFront_IT06')]),
  ...[1, 2, 3].map(index => transport('step-active-melee-' + index, 'Step',
    [...posed('strike_both_swing_swing', stepTimes(0, index, 1)), exists(art + '/Body_Torso')])),
  // A replaced body keeps the clip, the time and the held gear of the page.
  select('replace-body', 'Body', 'CH-07', [rig('body', 'CH-07'), check(character + '/Rig', 'metadata/body', 'CH-07'),
    ...posed('strike_both_swing_swing', stepTimes(0, 3, 1)), ...layers('HeldBack_IT05', 'HeldFront_IT06')]),
  select('replace-left-gear', 'left', 'IT-03', [...layers('HeldBack_IT03', 'HeldFront_IT06'),
    hidden('HeldBack_IT05'), check(art + '/HeldBack_IT03', 'metadata/item', 'IT-03')]),
  select('replace-right-gear', 'right', 'IT-04', [...layers('HeldBack_IT03', 'HeldFront_IT04'),
    hidden('HeldFront_IT06'), check(art + '/HeldFront_IT04', 'metadata/item', 'IT-04')]),
  select('clear-old-action', 'Animation', 'idle', [...posed('idle', 0), ...layers('HeldBack_IT03', 'HeldFront_IT04')]),
  // A knife in the left hand and a club in the right hand strike with a swing over a thrust.
  select('restart-new-action', 'Animation', 'strike_both_swing_thrust', [rig('body', 'CH-07'),
    ...posed('strike_both_swing_thrust', 0), ...layers('HeldBack_IT03', 'HeldFront_IT04')]),
  transport('advance-concurrent-restart', 'Step', [rig('body', 'CH-07'),
    ...posed('strike_both_swing_thrust', stepTimes(0, 1, 1)), exists(art + '/Body_Torso')]),
]));

recipes.set('UIH.CHARACTER-PREVIEW.empty', simple('Absent character identity through the native resource search', [
  characterStep(),
  {id: 'unavailable-character', control: search, checks: [absent(character),
    includes(browser + '/Count', 'text', '0 results'), includes(browser + '/Count', 'text', 'No resources match')],
    drive: driver => typeSearch(driver, 'CH-NO-DATA')},
]));

recipes.set('UIH.CHARACTER-PREVIEW.loading', simple('Recheck the declared resources from an installed character view', [
  characterStep(),
  click('current-character-loading', toolbar + '/Recheck', [
    text(toolbar + '/Operation', 'Reading declared packaged resources'),
    check(toolbar + '/Cancel', 'disabled', false), includes(summary + '/PackStatus', 'text', 'Pack incomplete — Loading'),
    absent(character)]),
]));

function malformedCharacter(state, file, transform, diagnostic) {
  const variant = fixture(state, file, transform);
  const error = resourceStep('failed-character', 'Characters', 'CH-06', [
    absent(character), includes(preview + '/Failures', 'text', file),
    includes(preview + '/Failures', 'text', diagnostic), check(toolbar + '/Recheck', 'disabled', false)]);
  const selectIt = error.drive;
  error.drive = async function (driver) {
    variant.edit();
    await selectIt.call(this, driver);
  };
  const recovered = characterStep('restored-character');
  const selectAgain = recovered.drive;
  recovered.drive = async function (driver) {
    variant.restore();
    await typeSearch(driver, 'CH-01');
    await selectAgain.call(this, driver);
  };
  return {stimulus: variant.identity, cleanup: variant.restore, steps: [error, recovered]};
}

recipes.set('UIH.CHARACTER-PREVIEW.error', async state => malformedCharacter(state,
  'content/animation/locomotion-melee.json', () => Buffer.from('{"id":"locomotion-melee","id":"locomotion-melee"}'),
  'CHARACTER_DUPLICATE_KEY'));
// CH-06 lives in the third body document; without it the page fails while the other bodies stay inspectable.
recipes.set('UIH.CHARACTER-PREVIEW.partial', async state => malformedCharacter(state,
  'content/packs/bodies-c.json', () => null, 'RIG_BODIES_MISSING c'));

recipes.set('UIH.CHARACTER-PREVIEW.overflow', simple('Scroll the bounded authored character control column', [
  characterStep(),
  {id: 'reach-overflowed-transport', control: characterScroll, checks: [positive(characterScroll, 'scroll_vertical'),
    exists(slots + '/Reset'), check(characterScroll, 'clip_contents', true)],
  drive: driver => driver.click(characterScroll + '/_v_scroll', {scrollPage: 1})},
]));

recipes.set('UIH.CHARACTER-PREVIEW.long-text', simple('Long character provenance in the original Details surface', [
  characterStep(),
  click('long-character-provenance', preview + '/Actions/Details', [subject('CH-06'),
    check(preview + '/Metadata', 'visible', true), check(preview + '/Metadata', 'wrap_mode', 1),
    includes(preview + '/Metadata', 'text', 'Explicit shared mappings: '),
    includes(preview + '/Metadata', 'text', 'CH-06')]),
]));

function collectionStep(state, suffix) {
  const file = path.join(state.root, 'src/godot-game/game/content/ui/inventory.json');
  const id = 'inventory.' + suffix;
  const {samples} = JSON.parse(fs.readFileSync(file, 'utf8'));
  const sample = samples.find(entry => entry.id === id);
  assert(sample, id);
  const declaredRows = sample.slots.map(slot => {
    const row = contents + '/Slots/' + slot.id;
    return slot.item ? exists(row + '/Item') : text(row + '/Empty', 'Empty');
  });
  const gridCount = {node: contents + '/Grids', property: null, childClass: 'VBoxContainer',
    value: sample.grids.length, match: 'child-count'};
  const checks = [library('controller', 'InventoryLayouts'), view('state', id), ...declaredRows, gridCount,
    text(contents + '/Title', sample.name + ' · ' + id),
    text(collection + '/Warning', 'World continues. ' + sample.warning),
    text(contents + '/Scope', 'Layout example — gameplay actions are not active.')];
  if (suffix === 'partial') checks.push(text(contents + '/Quick/Quick4', 'Food reference 4 · Unbound'));
  if (suffix === 'long-text') checks.push(check(collection + '/Warning', 'autowrap_mode', 3));
  return columnOption('show-' + suffix, id, checks, {library: true});
}

const openCollection = () => resourceStep('source-inventory-fixture', 'UI', 'UI-12',
  [library('controller', 'InventoryLayouts'), view('state', 'inventory.broken'), exists(contents + '/Slots')]);
for (const [scope, fixtureName] of Object.entries({empty: 'empty', loading: 'loading', error: 'error',
  populated: 'normal', partial: 'partial', overflow: 'overflow', 'long-text': 'long-text'})) {
  recipes.set('UIH.UI-COLLECTIONS.' + scope, async state => {
    const steps = [openCollection(), collectionStep(state, fixtureName)];
    if (scope === 'overflow') steps.push({
      id: 'scroll-overflowed-inventory', control: collection + '/Inventory/Scroll',
      checks: [view('state', 'inventory.overflow'), positive(collection + '/Inventory/Scroll', 'scroll_vertical')],
      drive: driver => driver.click(collection + '/Inventory/Scroll/_v_scroll', {scrollPage: 1,
        scroll: resource + '/Art/LibraryScroll'}),
    });
    return {stimulus: 'Original UI-12 authored sample ' + fixtureName, steps};
  });
}
recipes.set('UIH.UI-COLLECTIONS.zero-one-many', async state => ({
  stimulus: 'Original UI-12 inventory layout with zero, one and many source items',
  steps: [openCollection(), ...['empty', 'one', 'normal'].map(suffix => collectionStep(state, suffix))],
}));

assert.deepEqual([...recipes.keys()].sort(), [...handoff].sort(), 'exact Phase 6 asset handoff recipes');

// Reset after any outcome, in order: release held input, restore the fixture files the case changed through its
// recorded cleanup, then return the hub to the authored baseline with the original restore steps. Only a stage
// that fails blocks the remaining cases, and its error names the stage and cause. No process is relaunched.
async function reset(state) {
  const item = state.currentItem;
  if (!item) return;
  const completed = [], failures = [];
  let recovery = null;
  const stage = async (name, action) => {
    try {
      await action();
      completed.push(name);
    } catch (error) {
      failures.push('INSPECTION_RESET_' + name + ' ' + item.id + ': ' + error.message);
    }
  };
  await stage('RELEASE', () => state.session.release());
  await stage('FIXTURE', async () => {
    await state.cleanup?.();
    state.cleanup = null;
  });
  if (!failures.length) await stage('BASELINE', async () => {
    assert(state.session.usable, 'inspection hub process unavailable');
    recovery = await restore(state, item, 2);
  });
  state.resets.push(evidence.writeExclusive(state.root, state.relative + '/' + item.id + '-reset.json',
    {id: item.id, revision: state.revision, completed, failures, recovery}));
  if (failures.length) throw new Error(failures.join(' | '));
  state.currentItem = null;
}

module.exports = {open, close, reset, budgetMs, recipes, fixture, columnFaults, requireColumn, bodyInset,
  endFiles: [/^inspection-cleanup\.json$/, /^terminal\.json$/],
  cases:Object.fromEntries(handoff.map(id => ['asset-pipeline.' + id, state => perform(state, id)]))};

