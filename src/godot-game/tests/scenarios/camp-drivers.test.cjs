'use strict';

// Window-free self-tests of the Phase 7 inspection hub driver (07-04): exact handoff cases, fixture binding,
// declared form/control observations, presenter-source bindings, budget and reset.

const test = require('node:test');
const assert = require('node:assert/strict');
const crypto = require('node:crypto');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const inspection = require('./camp-inspection.cjs');
const survivors = require('./survivors-inspection.cjs');
const {loadCatalog, select} = require('../../tools/game-tests/catalog.cjs');

const inspectionFile = path.join(__dirname, 'camp-inspection.cjs');
const repository = path.resolve(__dirname, '../../../..');
const gameRoot = path.join(repository, 'src/godot-game/game');
const gameProject = gameRoot;

// Reads the one runtime source with this exact file name anywhere under the game project (Godot and build output
// skipped), so moving a file into a feature folder changes no assertion; an unknown or repeated name fails the test.
function sourceFile(name) {
  const found = [];
  const walk = directory => {
    for (const entry of fs.readdirSync(directory, {withFileTypes: true})) {
      if (entry.isDirectory() && !['.godot', 'bin', 'obj'].includes(entry.name)) walk(path.join(directory, entry.name));
      else if (entry.isFile() && entry.name === name) found.push(path.join(directory, entry.name));
    }
  };
  walk(gameProject);
  assert.ok(found.length > 0, 'RUNTIME_FILE_UNKNOWN ' + name);
  assert.equal(found.length, 1, 'RUNTIME_FILE_AMBIGUOUS ' + name + ': ' + found.join(', '));
  return fs.readFileSync(found[0], 'utf8');
}
const formsRelative = 'src/godot-game/game/content/ui/settings-errors.json';
const handoff = require('../../tools/asset-pipeline/handoff.json')['7'];
const family = 'UIH.UI-FORMS-CONTROLS.';
const suffixes = ['empty', 'loading', 'error', 'partial', 'overflow', 'long-text'];
const sha256 = data => crypto.createHash('sha256').update(data).digest('hex');

function scratch(t) {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-camp-drivers-'));
  t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
  return directory;
}

// A scratch checkout root holding settings-errors.json at its repository-relative path, optionally varied.
function preparedProject(t, transform) {
  const root = scratch(t);
  const file = path.join(root, formsRelative);
  fs.mkdirSync(path.dirname(file), {recursive: true});
  const source = fs.readFileSync(path.join(repository, formsRelative));
  if (transform) {
    const authored = JSON.parse(source.toString('utf8'));
    transform(authored);
    fs.writeFileSync(file, JSON.stringify(authored, null, 2));
  } else {
    fs.writeFileSync(file, source);
  }
  return {root, file};
}

// The inspection state when a forms step fails: the hub alive, no fixture edited.
function failedInspection(t, session) {
  const {root, file} = preparedProject(t);
  return {root, file, relative: 'inspection-run', revision: 'test', invocation: 'test', budget: () => 1000,
    evidence: [], resets: [], session};
}

function mockedSession(events, {checkpoint, release, restore} = {}) {
  return {usable: true, events,
    async release() { events.push('release'); await release?.(); },
    async checkpoint(item, step) {
      events.push('checkpoint ' + step.id);
      if (checkpoint) return checkpoint(item, step);
      throw new Error('RENDERED_NATIVE_SETTLE mocked');
    },
    async inspect() { throw new Error('RENDERED_NATIVE_DEADLINE mocked'); },
    async restore(item, steps, invocation, lifetime) {
      events.push('restore ' + item.id + ' ' + steps.map(step => step.id).join(',') + ' ' + lifetime);
      await restore?.();
      return {checkpoints: [], baseline: {path: 'baseline.json'}};
    }};
}

function stripped(source) {
  return source.replace(/^\s*\/\/.*$/gm, '')
    .replace(/'(?:\\.|[^'\\\n])*'|"(?:\\.|[^"\\\n])*"|`(?:\\.|[^`\\])*`/g, "''")
    .replace(/\/(?![*/])(?:\\.|[^/\\\n])+\/[gimsuy]*(?=\s*[.,);])/g, '/x/');
}

// Values read independently of the driver from the authored fixture.
const authored = JSON.parse(fs.readFileSync(path.join(repository, formsRelative), 'utf8'));
const authoredSample = suffix => {
  const matches = authored.samples.filter(entry => entry.backstop === suffix);
  assert.equal(matches.length, 1, suffix);
  return matches[0];
};
const composed = row => row.id + ': ' + row.file + ', field ' + row.field + ', value ' + row.value + ' — '
  + row.reason + ' · Unavailable · Pack incomplete';
const contentPath = '/ResourcePreview/Art/LibraryScroll/Surface/Settings/Frame/Viewport/Extent/Canvas/LocalScroll';
const find = (checks, suffix, property, match) => checks.filter(check => check.node.endsWith(contentPath + suffix)
  && (property === undefined || check.property === property) && (match === undefined || check.match === match));
const one = (checks, suffix, property, match) => {
  const found = find(checks, suffix, property, match);
  assert.equal(found.length, 1, suffix + ' ' + property + ' ' + match);
  return found[0];
};
const diagnosticCount = checks => one(checks, '/Content/Diagnostics', null, 'child-count');

test('InspectionDriver_Handoff7_ExportsExactSixCasesAndLifecycle', async t => {
  await t.test('the cases are the handoff key-7 rows in order and equal the catalog group', () => {
    const expected = handoff.map(id => 'asset-pipeline.' + id);
    assert.equal(expected.length, 6);
    assert.deepEqual(Object.keys(inspection.cases), expected);
    assert.deepEqual(select(loadCatalog(repository), {mode: 'group', value: 'camp.inspection'}).selected
      .map(row => row.id), expected);
    assert.deepEqual([...inspection.recipes.keys()], handoff);
  });
  await t.test('close and reset are the Phase 6 exports, open and budgetMs are functions', () => {
    assert.equal(inspection.close, survivors.close);
    assert.equal(inspection.reset, survivors.reset);
    assert.equal(typeof inspection.open, 'function');
    assert.equal(typeof inspection.budgetMs, 'function');
  });
  await t.test('open times its session from the selected cases in the G1-hub inspection session', () => {
    const raw = fs.readFileSync(inspectionFile, 'utf8');
    const source = stripped(raw);
    assert.match(source, /async function open\(context\)/);
    assert.match(source, /processes\.timeBudget\(budgetMs\(context\.selectedCases\), controller\.signal\)/);
    assert.match(raw, /scenarios\.inspectionSession\([^)]*'G1-hub'/);
  });
});

test('FormsRecipes_AuthoredBackstops_SelectFixtureSampleAndHubResource', async t => {
  const resources = {empty: 'UI-25', loading: 'UI-25', error: 'UI-27', partial: 'UI-25', overflow: 'UI-27',
    'long-text': 'UI-25'};
  const {root, file} = preparedProject(t);
  const bytes = fs.readFileSync(file);
  for (const suffix of suffixes) {
    await t.test(suffix + ' binds its one authored sample and hub resource', async () => {
      const selected = inspection.formsSample(root, suffix);
      assert.deepEqual(selected.sample, authoredSample(suffix));
      assert.equal(selected.sample.id, 'forms.' + suffix);
      assert.equal(selected.resource, resources[suffix]);
      assert.deepEqual(selected.bytes, bytes);
      const recipe = await inspection.recipes.get(family + suffix)({root});
      assert.deepEqual(recipe.stimulus, {path: 'content/ui/settings-errors.json', sha256: sha256(bytes),
        sample: 'forms.' + suffix, resource: resources[suffix]});
      assert.equal(recipe.cleanup, undefined, 'no recipe edits a fixture');
      assert.deepEqual(fs.readFileSync(file), bytes, 'building the recipe edits nothing');
    });
  }
});

test('FormsRecipes_DeclaredStates_ExpectAuthoredObservations', async t => {
  const recipe = async suffix => (await inspection.recipes.get(family + suffix)({root: repository})).steps;
  const resourceOf = suffix => authoredSample(suffix).surface === 'settings' ? 'UI-25' : 'UI-27';

  await t.test('every state opens its hub resource by real input and selects its sample', async () => {
    for (const suffix of suffixes) {
      const steps = await recipe(suffix);
      const third = {overflow: 'scroll-overflowed-form', 'long-text': 'reach-last-control'}[suffix];
      const leave = suffix === 'error' ? ['show-next-sample'] : [];
      assert.deepEqual(steps.map(step => step.id), ['open-forms-resource', ...leave, 'show-' + suffix,
        ...(third ? [third] : [])], suffix);
      const [opened] = steps;
      const shown = steps.find(step => step.id === 'show-' + suffix);
      assert.match(opened.control, /\/Controls\/Browser\/Resources$/);
      assert.deepEqual(opened.checks.filter(check => check.property === 'metadata/ui_library')
        .map(check => [check.key, check.value]),
      [['controller', 'SessionLayouts'], ['fixture', 'settings-errors'], ['id', resourceOf(suffix)]]);
      assert(opened.checks.some(check => check.node.endsWith('/Summary/ResourceId') && check.value === resourceOf(suffix)));
      assert(!opened.checks.some(check => check.key === 'state'), 'no default state is asserted');
      assert.match(shown.control, /\/ResourcePreview\/Controls\/State$/);
      assert(shown.checks.some(check => check.key === 'state' && check.property === 'metadata/resource_view'
        && check.value === 'forms.' + suffix));
      assert.equal(one(shown.checks, '/Content/Identity', 'text').value, 'forms.' + suffix);
      assert.equal(one(shown.checks, '/Content/Status', 'text').value, authoredSample(suffix).status);
      assert.equal(one(shown.checks, '/Content/World', 'text').value, 'World continues');
      for (const step of steps) assert.equal(typeof step.drive, 'function', suffix + ' ' + step.id);
    }
  });
  await t.test('empty shows the empty bindings message and no diagnostics', async () => {
    const {checks} = (await recipe('empty'))[1];
    assert.equal(one(checks, '/Content/Bindings/Empty', 'text').value, 'No input actions available — 0 results.');
    one(checks, '/Content/Bindings/Binding1', null, 'absent');
    assert.deepEqual([diagnosticCount(checks).childClass, diagnosticCount(checks).value], ['Label', 0]);
  });
  await t.test('loading shows the loading label and disables the preference controls', async () => {
    const {checks} = (await recipe('loading'))[1];
    assert.equal(one(checks, '/Content/Loading', 'text').value, 'Loading local preferences — wait; World continues.');
    assert.equal(one(checks, '/Content/Preferences/Fullscreen', 'disabled').value, true);
    assert.equal(one(checks, '/Content/Preferences/Resolution', 'disabled').value, true);
  });
  await t.test('error first leaves the surface default so choosing it is a transition', async () => {
    const [, left, shown] = await recipe('error');
    assert.equal(authored.samples.find(entry => entry.surface === 'diagnostics').id, 'forms.error', 'the UI-27 default');
    assert.match(left.control, /\/ResourcePreview\/Controls\/State$/);
    assert.deepEqual(left.checks.map(check => [check.key, check.value]), [['state', 'forms.overflow']]);
    assert.equal(shown.id, 'show-error');
    for (const suffix of suffixes.filter(entry => entry !== 'error')) {
      assert(!(await recipe(suffix)).some(step => step.id === 'show-next-sample'), suffix + ' is no default');
    }
  });
  await t.test('error lists every authored diagnostic with a working recheck', async () => {
    const sample = authoredSample('error');
    const {checks} = (await recipe('error'))[2];
    assert.equal(sample.diagnostics.length, 7);
    assert.deepEqual([diagnosticCount(checks).childClass, diagnosticCount(checks).value],
      ['Label', sample.diagnostics.length]);
    assert.equal(one(checks, '/Content/Diagnostics/Diagnostic0', 'text').value, composed(sample.diagnostics[0]));
    assert.equal(one(checks, '/Content/Recheck', 'disabled').value, false);
    one(checks, '/Content/CopyDetails', null, 'present');
    one(checks, '/Content/Return', null, 'present');
  });
  await t.test('partial lists each authored binding and its diagnostic', async () => {
    const sample = authoredSample('partial');
    const {checks} = (await recipe('partial'))[1];
    assert(sample.bindings.length > 0);
    sample.bindings.forEach((binding, index) =>
      assert.equal(one(checks, '/Content/Bindings/Binding' + (index + 1) + '/Action', 'text').value, binding.action));
    assert.equal(diagnosticCount(checks).value, sample.diagnostics.length);
    assert.equal(one(checks, '/Content/Diagnostics/Diagnostic0', 'text').value, composed(sample.diagnostics[0]));
  });
  // D-40 (07-31 Run 6 F57): the form is scrolled with the mouse wheel over it, not by a click on a covered bar.
  await t.test('overflow wheels the overflowed form until its last diagnostic is shown', async () => {
    const sample = authoredSample('overflow');
    const [, shown, scrolled] = await recipe('overflow');
    assert.equal(diagnosticCount(shown.checks).value, sample.diagnostics.length);
    assert(scrolled.control.endsWith(contentPath));
    one(scrolled.checks, '', 'scroll_vertical', 'positive-count');
    const last = '/Content/Diagnostics/Diagnostic' + (sample.diagnostics.length - 1);
    one(scrolled.checks, last, null, 'present');
    assert(scrolled.checks.some(check => check.key === 'state' && check.value === 'forms.overflow'));
    const wheels = [];
    await scrolled.drive({click: () => assert.fail('no click'), wheel: async (node, options) => wheels.push([node, options])});
    assert.equal(wheels.length, 1);
    assert(wheels[0][0].endsWith(contentPath + last));
    assert(wheels[0][1].over.endsWith(contentPath));
    assert.match(wheels[0][1].pan, /\/ResourcePreview\/Art\/LibraryScroll$/);
    assert(wheels[0][1].over.startsWith(wheels[0][1].pan + '/'));
  });
  await t.test('long-text keeps the accented title, wraps the expanded help and reaches the last control', async () => {
    const sample = authoredSample('long-text');
    const [, shown, reached] = await recipe('long-text');
    assert.match(sample.title, /Élodie/);
    assert.equal(one(shown.checks, '/Content/Title', 'text').value, sample.title);
    assert.equal(one(shown.checks, '/Content/Expanded', 'text').value, sample.expanded);
    assert.equal(one(shown.checks, '/Content/Expanded', 'autowrap_mode').value, 3);
    assert(reached.control.endsWith(contentPath));
    one(reached.checks, '', 'scroll_vertical', 'positive-count');
    one(reached.checks, '/Content/Return', null, 'present');
    const wheels = [];
    await reached.drive({click: () => assert.fail('no click'), wheel: async (node, options) => wheels.push([node, options])});
    assert.equal(wheels.length, 1);
    assert(wheels[0][0].endsWith(contentPath + '/Content/Return'), 'the last control is wheeled into view');
    assert(wheels[0][1].over.endsWith(contentPath));
  });
});

test('FormsRecipes_AmbiguousOrMissingBackstop_Rejected', async t => {
  const variants = [
    ['a duplicated error backstop', authored => {
      authored.samples.find(entry => entry.id === 'forms.partial').backstop = 'error';
    }, 'error', /INSPECTION_FORMS_BACKSTOP error/],
    ['a missing empty backstop', authored => {
      authored.samples.find(entry => entry.id === 'forms.empty').backstop = 'none';
    }, 'empty', /INSPECTION_FORMS_BACKSTOP empty/],
    ['an unmapped loading surface', authored => {
      authored.samples.find(entry => entry.id === 'forms.loading').surface = 'main';
    }, 'loading', /INSPECTION_FORMS_SURFACE forms\.loading/],
  ];
  for (const [name, transform, suffix, message] of variants) {
    await t.test(name + ' is rejected', async () => {
      const {root} = preparedProject(t, transform);
      assert.throws(() => inspection.formsSample(root, suffix), message);
      await assert.rejects(inspection.recipes.get(family + suffix)({root}), message);
    });
  }
});

test('FormsRecipes_PresenterSources_NameTheObservedNodes', async t => {
  const layouts = sourceFile('SessionLayouts.cs') + sourceFile('SessionPanels.cs');
  const kit = sourceFile('ResourceLibrary.cs');
  await t.test('SessionLayouts builds the observed Settings node path and names', () => {
    for (const name of ['Settings', 'Frame', 'Viewport', 'Extent', 'Canvas', 'LocalScroll', 'Content', 'Preferences',
      'Fullscreen', 'Bindings', 'Diagnostics']) {
      assert(layouts.includes('Name = "' + name + '"'), name);
    }
    for (const name of ['Identity', 'Title', 'World', 'Status', 'Loading', 'Empty', 'Expanded', 'Resolution',
      'CopyDetails', 'Recheck', 'Return']) {
      assert(layouts.includes('name: "' + name + '"'), name);
    }
    assert(layouts.includes('Name = "Binding" + bindings.GetChildCount()'));
    assert(layouts.includes('name: "Diagnostic" + diagnostics.GetChildCount()'));
    assert(layouts.includes('AutowrapMode = TextServer.AutowrapMode.WordSmart'));
  });
  await t.test('SessionLayouts authors the two literal labels and the diagnostic suffix', () => {
    assert(layouts.includes('"No input actions available — 0 results."'));
    assert(layouts.includes('"Loading local preferences — wait; World continues."'));
    assert(layouts.includes('" · Unavailable · Pack incomplete"'));
  });
  await t.test('IdentityKit maps the two surfaces to UI-25 and UI-27 and names SessionLayouts', () => {
    assert(kit.includes('"UI-25" => surface is "settings"'));
    assert(kit.includes('"UI-27" => surface is "diagnostics"'));
    assert.match(kit, /Surface\.SetMeta\(name: "ui_library"[\s\S]{0,400}_session is not null \? "SessionLayouts"/);
  });
});

test('InspectionDriver_Budget_SumsSelectedCaseAllowances', async t => {
  const {groupLimit, limitMarginMs, maximumBudgetMs} = require('../../tools/game-tests/scenario-group.cjs');
  const ids = handoff.map(id => 'asset-pipeline.' + id);
  await t.test('every handoff case has an allowance and the whole group fits under the cap', () => {
    const whole = inspection.budgetMs(ids);
    assert.equal(whole, 740_000);
    assert(whole <= maximumBudgetMs);
    assert.equal(groupLimit(inspection, ids), whole + limitMarginMs);
  });
  await t.test('each allowance is at least 1.4 times its measured Phase 6 analog', () => {
    // 06-RENDERED-EVIDENCE.md:1165: two-step UI-COLLECTIONS cases up to 60.054 s, three-step overflow 98.711 s.
    const reset = 10_000, session = 60_000;
    for (const suffix of ['empty', 'loading', 'error', 'partial']) {
      assert(inspection.budgetMs(['asset-pipeline.' + family + suffix]) - session - reset >= 1.4 * 60_054, suffix);
    }
    for (const suffix of ['overflow', 'long-text']) {
      assert(inspection.budgetMs(['asset-pipeline.' + family + suffix]) - session - reset >= 1.4 * 98_711, suffix);
    }
  });
  await t.test('a focused selection keeps a tight budget', () => {
    assert.equal(inspection.budgetMs(['asset-pipeline.' + family + 'error']), 155_000);
    assert.equal(inspection.budgetMs(['asset-pipeline.' + family + 'overflow']), 210_000);
  });
  await t.test('an unknown or empty selection is rejected', () => {
    assert.throws(() => inspection.budgetMs(['asset-pipeline.UIH.UI-COLLECTIONS.empty']), /INSPECTION_BUDGET_CASE/);
    assert.throws(() => inspection.budgetMs(['asset-pipeline.' + family + 'populated']), /INSPECTION_BUDGET_CASE/);
    assert.throws(() => inspection.budgetMs(['camp.solo.world']), /INSPECTION_BUDGET_CASE/);
    assert.throws(() => inspection.budgetMs([]), /INSPECTION_BUDGET_SELECTION/);
  });
});

test('InspectionReset_AfterFailedFormsStep_ReleasesInputAndRestoresBaseline', async t => {
  const events = [];
  const state = failedInspection(t, mockedSession(events));
  const original = fs.readFileSync(state.file);
  const id = 'asset-pipeline.' + family + 'error';
  await assert.rejects(inspection.cases[id](state), /RENDERED_NATIVE_SETTLE mocked/);
  assert.deepEqual(state.currentItem, {id});
  await inspection.reset(state);
  assert.deepEqual(events, ['checkpoint open-forms-resource', 'release', 'restore ' + id + ' reset-2 2']);
  assert.equal(state.currentItem, null);
  const record = JSON.parse(fs.readFileSync(path.join(state.root, state.resets[0].path), 'utf8'));
  assert.deepEqual([record.id, record.completed, record.failures], [id, ['RELEASE', 'FIXTURE', 'BASELINE'], []]);
  assert.deepEqual(fs.readFileSync(state.file), original, 'no forms case edits its fixture');
});

// Window-free self-tests of the Phase 7 headless drivers (07-27): catalog order, step bounds, event ledger and budget.
const headless = require('./camp-headless.cjs');

// The shared line reader keeps only the newest 256 records. An open stream reads all of them, also after a long pause.
test('Stream_ManyRecordsAtOnce_AreAllRead', () => {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-camp-drivers-'));
  try {
    const [state, peer] = [{nonce: 'n'}, {directory, pid: 7}];
    const write = (from, to) => fs.appendFileSync(path.join(directory, 'frames.ndjson'), Array.from(
      {length: to - from + 1}, (_, index) => JSON.stringify({frame: from + index, pid: 7, nonce: 'n',
        provenance: 'read-only-state-observation', survivors: (from + index) % 7 ? {World: {}} : {}}) + '\n').join(''));
    write(1, 5);
    const pull = headless.helpers.stream(state, peer, {frame: 5}, row => row.frame);
    write(6, 705);
    assert.deepEqual(pull(), Array.from({length: 700}, (_, index) => index + 6).filter(frame => frame % 7));
    write(707, 707);
    assert.throws(pull, /FRAME_SPAN_GAP frame 706 missing before 707/);
  } finally {
    fs.rmSync(directory, {recursive: true, force: true});
  }
});
const {maximumBudgetMs} = require('../../tools/game-tests/scenario-group.cjs');

const runGroupIds = group => loadCatalog(repository).cases.filter(row => row.runGroup === group)
  .sort((a, b) => a.order - b.order).map(row => row.id);

test('HeadlessDriver_Cases_FollowCatalogOrder', () => {
  const expected = runGroupIds('camp.headless');
  assert(expected.length > 0);
  assert.deepEqual(Object.keys(headless.cases), expected);
  assert.deepEqual(select(loadCatalog(repository), {mode: 'case', value: expected}).selected.map(row => row.id),
    expected);
  assert.equal(typeof headless.open, 'function');
  assert.equal(typeof headless.reset, 'function');
  assert.equal(typeof headless.close, 'function');
});

test('StepPlan_Transitions_StayWithinBounds', async t => {
  const {nextStep} = headless.helpers;
  assert.deepEqual([headless.NearStepMs, headless.MeleeStepMs, headless.FarStepMs, headless.EdgeWindowMs],
    [1000, 300, 180_000, 5000]);
  await t.test('far from every edge a step is the far bound', () => {
    assert.equal(nextStep(10_000, 905_000, [570_000, 600_000]), 180_000);
  });
  await t.test('a far step lands on edge minus window', () => {
    assert.equal(nextStep(400_000, 905_000, [570_000, 600_000]), 165_000);
    assert.equal(nextStep(564_000, 905_000, [570_000, 600_000]), 1000);
  });
  await t.test('inside the window a step is near', () => {
    for (const elapsed of [565_000, 569_999, 570_000, 575_000, 595_000, 600_000, 605_000]) {
      assert.equal(nextStep(elapsed, 905_000, [570_000, 600_000]), 1000, String(elapsed));
    }
    assert.equal(nextStep(605_001, 905_000, [570_000, 600_000]), 180_000);
  });
  await t.test('a step never passes the target', () => {
    assert.equal(nextStep(904_500, 905_000, [900_000]), 500);
    assert.equal(nextStep(100, 2000), 1900);
    assert.equal(nextStep(0, 905_000, [], {far: 1000}), 1000);
  });
  await t.test('a melee near of 300 bounds the window', () => {
    assert.equal(nextStep(599_000, 905_000, [600_000], {near: headless.MeleeStepMs}), 300);
  });
  await t.test('larger bounds and empty spans throw before any request', () => {
    assert.throws(() => nextStep(0, 10_000, [], {near: 1001}), /STEP_BOUNDS/);
    assert.throws(() => nextStep(0, 900_000, [], {far: 180_001}), /STEP_BOUNDS/);
    assert.throws(() => nextStep(5000, 5000), /STEP_BOUNDS/);
    assert.throws(() => nextStep(6000, 5000), /STEP_BOUNDS/);
  });
});

test('CampLedger_RepeatedRows_CountEachEventOnce', () => {
  const {ledger, cueEntries} = headless.helpers;
  const dawn = {Id: 1, Kind: 'Dawn', At: 0, Subject: 'dawn.1'};
  const night = {Id: 2, Kind: 'Nightfall', At: 600_000, Subject: 'night.1'};
  const frame = (events, cues = []) => ({survivors: {World: {CampEvents: events}}, campCues: cues});
  const rows = [frame([dawn]), frame([dawn]), frame([dawn, night], ['1:Dawn:day']), frame([night], ['1:Dawn:day',
    '2:Nightfall:night'])];
  assert.deepEqual([...ledger(rows).values()], [dawn, night]);
  assert.deepEqual(cueEntries(rows), ['1:Dawn:day', '2:Nightfall:night']);
  assert.throws(() => ledger([frame([dawn]), frame([{...dawn, At: 5}])]), /CAMP_EVENT_CONFLICT 1/);
});

test('HeadlessDriver_Budget_SumsSelectedCaseAllowances', () => {
  const ids = Object.keys(headless.cases);
  const allowances = headless.caseAllowanceMs;
  assert.deepEqual(Object.keys(allowances), ids);
  for (const id of ids) assert(allowances[id] >= 60_000, id);
  assert.equal(headless.budgetMs(ids), headless.sessionAllowanceMs
    + ids.reduce((total, id) => total + allowances[id] + headless.resetAllowanceMs, 0));
  assert.equal(headless.budgetMs([ids[0]]), headless.sessionAllowanceMs + allowances[ids[0]] + headless.resetAllowanceMs);
  assert(headless.budgetMs(ids) <= maximumBudgetMs);
  assert.throws(() => headless.budgetMs([]), /HEADLESS_BUDGET_SELECTION/);
  assert.throws(() => headless.budgetMs(['camp.headless.unknown']), /HEADLESS_BUDGET_CASE/);
});

test('HeadlessDriver_ArrowFlies_CountsOnlyTheArrowsOfTheStandIn', () => {
  const {arrowFlies} = headless.helpers;
  const row = (from, ...speeds) => ({survivors: {World: {Actors: [{Id: 'fixture.camp.ranged', X: from}],
    Sites: [{Id: 'left.barracks.1', X: -6700}], Arrows: speeds.map((VelocityX, Id) => ({Id, VelocityX}))}}});
  assert.equal(arrowFlies(row(-40_000), 'left.barracks.1'), false);
  assert.equal(arrowFlies(row(-40_000, -23.8), 'left.barracks.1'), false, 'an arrow at the stand-in');
  assert.equal(arrowFlies(row(-40_000, -23.8, 23.8), 'left.barracks.1'), true);
  assert.equal(arrowFlies(row(40_000, -23.8), 'left.barracks.1'), true, 'the stand-in on the other side');
});

// The two-peer headless driver (07-27 Task 4; the host and guest-1 since 07-29 K-21, D-27): catalog order,
// convergence and race judgments on fake frames.
const lan = require('./camp-headless-lan.cjs');

test('LanDriver_Cases_FollowCatalogOrder', () => {
  const expected = runGroupIds('camp.headless.lan');
  assert.deepEqual(expected, ['camp.headless.lan.races', 'camp.headless.lan.orders',
    'camp.headless.lan.spectator']);
  assert.deepEqual(Object.keys(lan.cases), expected);
  assert.deepEqual(select(loadCatalog(repository), {mode: 'group', value: 'camp.headless.lan'}).selected
    .map(row => row.id), expected);
  assert.deepEqual(Object.keys(lan.caseAllowanceMs), expected);
  assert.equal(lan.budgetMs(expected), lan.sessionAllowanceMs
    + expected.reduce((total, id) => total + lan.caseAllowanceMs[id] + lan.resetAllowanceMs, 0));
  assert(lan.budgetMs(expected) <= maximumBudgetMs);
  assert.throws(() => lan.budgetMs(['camp.headless.clock']), /HEADLESS_BUDGET_CASE/);
  assert.throws(() => lan.budgetMs([]), /HEADLESS_BUDGET_SELECTION/);
  for (const name of ['open', 'reset', 'close']) assert.equal(typeof lan[name], 'function', name);
});

// Fake frames of up to four roles (the convergence judge accepts any peer count) at three host Elapsed values;
// `change` edits one role's copy of the camp collections.
function peerFrames(change = () => {}) {
  const wall = {Id: 'right.wall.1', Kind: 'Wall', Health: 184, State: 'Completed'};
  const portal = {Id: 'left.portal.1', X: -100000, Health: 2500, Maximum: 2500, DestroyedAt: null};
  const rally = {Id: 'left.rally', Side: 'Left', Needed: 8, Next: 'left.portal.1', State: 'None'};
  const frames = {};
  for (const role of ['host', 'guest-1', 'guest-2', 'guest-3']) {
    frames[role] = [1000, 1100, 1200].map((elapsed, index) => {
      const World = {Elapsed: elapsed, Clock: {Day: 1, Night: false}, Outcome: null,
        Explored: [{Id: 'explored', Spans: [-120000, 24000]}], Portals: [{...portal}], Rallies: [{...rally}],
        Sites: [{...wall}], Plants: [], Wildlife: [], People: [{Id: 'survivor-02', Role: 'unassigned'}], Guards: [],
        Works: [{Id: 'main', Inside: 0, Places: 6}],
        CampEvents: [{Id: 7, Kind: 'Payment', At: 900, Subject: 'survivor-04'}]};
      const row = {frame: index + 1, survivors: {World}};
      change(role, row);
      return row;
    });
  }
  return frames;
}

test('Convergence_DifferentCampRows_FailClosed', () => {
  const {convergence} = headless.helpers;
  const equal = convergence(peerFrames());
  assert.equal(equal.elapsed, 1200);
  assert.deepEqual(Object.keys(equal.frames), ['host', 'guest-1', 'guest-2', 'guest-3']);
  // The common Elapsed is the newest one every role holds.
  const late = peerFrames();
  late['guest-3'].pop();
  assert.equal(convergence(late).elapsed, 1100);
  assert.throws(() => convergence(peerFrames((role, row) => {
    if (role === 'guest-2' && row.survivors.World.Elapsed === 1200) row.survivors.World.Sites[0].Health = 162;
  })), /CAMP_CONVERGENCE Sites/);
  assert.throws(() => convergence(peerFrames((role, row) => {
    if (role === 'guest-3') row.survivors.World.Works[0].Inside = 1;
  })), /CAMP_CONVERGENCE Works/);
  assert.throws(() => convergence(peerFrames((role, row) => {
    if (role === 'guest-1') row.survivors.World.CampEvents = [];
  })), /CAMP_CONVERGENCE CampEvents/);
  assert.throws(() => convergence({host: peerFrames().host, 'guest-1': [{frame: 1, survivors: {World: {
    ...peerFrames().host[0].survivors.World, Elapsed: 5}}}]}), /CAMP_CONVERGENCE Elapsed/);
});

// The job list and the camp buildings of the headless drivers (row 31 of 261223-m4l), judged without a game.
test('JobSteps_EveryChange_GoesThroughTheUnemployed', () => {
  const {jobSteps} = headless.helpers;
  assert.deepEqual(jobSteps('unassigned', 'worker'),
    [{row: 'unassigned', line: 'worker', button: 'JobPlus_worker', role: 'worker'}]);
  assert.deepEqual(jobSteps('worker', 'unassigned'),
    [{row: 'worker', line: 'worker', button: 'JobMinus_worker', role: 'unassigned'}]);
  assert.deepEqual(jobSteps('hunter', 'gatherer').map(entry => [entry.row, entry.button]),
    [['hunter', 'JobMinus_hunter'], ['unassigned', 'JobPlus_gatherer']]);
  assert.throws(() => jobSteps('hunter', 'hunter'), /CAMP_JOB_SAME hunter/);
});

test('HeadlessDrivers_JobControls_AreNodesOfTheGame', () => {
  const [list, people, tab] = ['CampJobList.cs', 'CampPersonList.cs', 'CampPeopleTab.cs'].map(sourceFile);
  for (const [source, names] of [[list, ['Jobs"', 'JobRows"', 'JobLine_"', 'JobRow_"', 'JobMinus_"', 'JobPlus_"']],
    [people, ['JobPeople"', 'PeopleRows"', 'Survivor_"']], [tab, ['RecruitButton"']]]) {
    for (const name of names) assert(source.includes('"' + name), name);
  }
  for (const file of ['camp-headless.cjs', 'camp-headless-lan.cjs', 'camp-solo.cjs', 'camp-lan.cjs']) {
    const source = fs.readFileSync(path.join(__dirname, file), 'utf8');
    assert.doesNotMatch(source,
      /RosterRows|DetailBody|Fireside(?:Limit|Full|Count)|firesideCapacity|NotAtMainBuilding/, file);
  }
});

test('HeadlessContent_CampBuildings_HaveSitePlacesAndTool', () => {
  const {content, siteX, tierOf, barracksId, barracksPlaces, hammerOf} = headless.helpers;
  const config = content(repository);
  assert.equal(siteX(config, barracksId), -6700);
  assert.equal(siteX(config, 'left.wall.1'), -25_000);
  assert.deepEqual([tierOf(config, 'barracks-1').price, tierOf(config, 'wall-1').price], [60, 20]);
  assert.equal(barracksPlaces(config), 16);
  assert.equal(tierOf(config, 'main-1').places, config.run.startingSurvivors, 'a new camp is full');
  assert.equal(hammerOf(config), 'IT-25');
});

test('OnlyWorkersWork_OtherJobAtAnOrder_FailsClosed', () => {
  const {onlyWorkersWork} = headless.helpers;
  const row = (Role, Activity) => ({People: [{Id: 'survivor-02', Role, Activity}]});
  onlyWorkersWork([row('worker', 'Building'), row('gatherer', 'Gathering'), row('unassigned', 'Hauling')]);
  for (const activity of ['Building', 'Repairing', 'Clearing']) {
    assert.throws(() => onlyWorkersWork([row('unassigned', activity)]), /survivor-02/);
  }
});

test('Lacks_SurvivorInsideABuilding_ProvesNothing', () => {
  const {holds, lacks} = headless.helpers;
  const row = Actors => ({survivors: {World: {Actors}}});
  const armed = row([{Id: 'survivor-02', Equipment: [{DefinitionId: 'IT-25'}]}]);
  assert.deepEqual([holds(armed, 'survivor-02', 'IT-25'), lacks(armed, 'survivor-02', 'IT-25')], [true, false]);
  assert.equal(lacks(row([{Id: 'survivor-02', Equipment: []}]), 'survivor-02', 'IT-25'), true);
  assert.deepEqual([holds(row([]), 'survivor-02', 'IT-25'), lacks(row([]), 'survivor-02', 'IT-25')], [false, false]);
});

// The eight cases of the buildings, the bell and the job list (row 34 of 261223-m4l), judged without a game. Each
// judge accepts one good trail and refuses that trail with one broken fact.
const campConfig = () => headless.helpers.content(repository);
const altered = (rows, change) => { const copy = structuredClone(rows); change(copy); return copy; };
const gear = (...ids) => ids.map(DefinitionId => ({DefinitionId}));
const body = (Id, X = 0, Equipment = []) => ({Id, X, Equipment, Hostile: false});
const folk = (Id, Role, Activity, TargetId = null) => ({Id, Role, Activity, TargetId, ControllerSlot: null});
const day = {Night: false, PhaseEndsAt: 600_000};

test('HeadlessDrivers_BuildingControls_AreNodesOfTheGame', () => {
  const lines = sourceFile('CampBenchLines.cs') + sourceFile('CampWorkshopPanel.cs') + sourceFile('CampBellBlock.cs')
    + sourceFile('FoundationSitePanel.cs');
  for (const name of ['BenchStrip', 'BenchProducts', 'Craft_', 'Queue_', 'MainBell', 'SiteBody', 'SiteColumn']) {
    assert(lines.includes('"' + name + '"'), name);
  }
  assert.match(headless.helpers.benchTile('BenchStrip', 'Queue_7'), /SiteBody\/SiteColumn\/BenchStrip\/Queue_7$/);
});

test('HeadlessContent_WorkBuildings_HoldWhatTheCasesNeed', () => {
  const {siteX, tierOf, sawmillId, workshopId} = headless.helpers;
  const config = campConfig();
  assert.deepEqual([siteX(config, sawmillId), siteX(config, workshopId)], [siteX(config, 'right.sawmill.1'), 6600]);
  assert.deepEqual([tierOf(config, 'sawmill-1').workers, tierOf(config, 'workshop-1').workers], [2, 1]);
  const {queueLimit, recipes, woodPerTrip} = config.buildings.workshop;
  const {productStore, woodStore} = tierOf(config, 'workshop-1');
  assert.deepEqual([queueLimit, productStore, woodStore, woodPerTrip], [8, 8, 10, 5]);
  const wood = id => recipes.find(entry => entry.product === id).wood;
  const stock = id => config.run.initialStash.find(entry => entry.item === id).quantity;
  assert.equal(wood('IT-02') + wood('IT-25') + wood('IT-04'), stock('IT-27'), 'three products use the whole wood');
  assert(config.run.startingSurvivors < 40 && stock('IT-04') > 2 && stock('IT-07') > 0, 'the bell case has weapons');
  assert.deepEqual([stock('IT-06'), stock('IT-05')], [5, 5], 'the sixth guard finds no bat and no machete');
});

test('InsideJudge_CountOfABuilding_IsTheHiddenPeople', () => {
  const {judgeInside, barracksId} = headless.helpers;
  const rows = [{Elapsed: 1, Actors: [body('survivor-04')], Works: [{Id: 'main', Places: 6, Inside: 2}],
    People: [folk('survivor-02', 'unassigned', 'Sheltering', 'main'),
      folk('survivor-03', 'worker', 'Sheltering', 'main'), folk('survivor-04', 'unassigned', 'Sheltering', 'main')]}];
  assert.equal(judgeInside(rows), 2);
  assert.throws(() => judgeInside(altered(rows, ([row]) => { row.Works[0].Inside = 3; })), /CAMP_INSIDE main at 1/);
  assert.throws(() => judgeInside(altered(rows, ([row]) => { row.Actors = []; })), /CAMP_INSIDE main at 1/);
  // Specification 17.9: when no building has a free place, the main building takes the rest above its own places. A
  // barracks never holds more people than it has places.
  assert.equal(judgeInside(altered(rows, ([row]) => { row.Works[0].Places = 1; })), 2);
  const barracks = places => altered(rows, ([row]) => {
    row.Works.push({Id: barracksId, Places: places, Inside: 2});
    row.Works[0].Inside = 0;
    for (const entry of row.People) entry.TargetId = barracksId;
  });
  assert.equal(judgeInside(barracks(2)), 2);
  assert.throws(() => judgeInside(barracks(1)), /holds 2 of 1/);
});

test('PlacesJudge_LimitFollowsTheStandingBuildings_ElseRefused', () => {
  const {judgePlaces, barracksId} = headless.helpers;
  const row = (Elapsed, State, Population, PopulationCap) => ({Elapsed, Sites: [{Id: barracksId, State}],
    Works: [{Id: 'main', Places: 6}, {Id: barracksId, Places: State === 'Completed' ? 10 : 0}],
    camp: {Population, PopulationCap}});
  const rows = [row(1, 'Frame', 6, 6), row(2, 'Completed', 6, 6), row(3, 'Completed', 6, 16),
    row(4, 'Completed', 7, 16), row(5, 'Destroyed', 7, 6)];
  assert.deepEqual(judgePlaces(rows, campConfig()), [6, 16, 6]);
  assert.throws(() => judgePlaces(altered(rows, list => { list[0].Works[1].Places = 10; }), campConfig()),
    /CAMP_PLACES of the barracks at 1/);
  assert.throws(() => judgePlaces([1, 2, 3, 4].map(at => row(at, 'Completed', 6, 6)), campConfig()),
    /limit 6 is not 6 \+ 10/);
  assert.throws(() => judgePlaces([row(1, 'Frame', 6, 6), row(2, 'Frame', 7, 6)], campConfig()), /7 people on 6/);
});

test('NightJudge_CiviliansInsideGuardsOutside_ElseRefused', () => {
  const {judgeNight, barracksId} = headless.helpers;
  const rows = [{Clock: {Night: true}, Actors: [body('survivor-04')],
    Works: [{Id: 'main', Inside: 1}, {Id: barracksId, Inside: 1}],
    People: [folk('survivor-02', 'unassigned', 'Sheltering', 'main'),
      folk('survivor-03', 'gatherer', 'Sheltering', barracksId), folk('survivor-04', 'melee-warrior', 'Guarding')]}];
  const who = {civilians: ['survivor-02', 'survivor-03'], guards: ['survivor-04']};
  assert.deepEqual(judgeNight(rows, who), {main: 1, [barracksId]: 1});
  assert.throws(() => judgeNight([], who), /no rows/);
  assert.throws(() => judgeNight(altered(rows, ([row]) => { row.Clock.Night = false; }), who), /by day/);
  assert.throws(() => judgeNight(altered(rows, ([row]) => { row.Works[0].Inside = 0; }), who), /every civilian/);
  assert.throws(() => judgeNight(altered(rows, ([row]) => { row.People[1].Activity = 'Gathering'; }), who),
    /survivor-03/);
  assert.throws(() => judgeNight(altered(rows, ([row]) => { row.Actors.push(body('survivor-02')); }), who),
    /survivor-02 stands outside/);
  assert.throws(() => judgeNight(altered(rows, ([row]) => { row.Actors = []; }), who), /guard survivor-04/);
});

const alarmRows = () => {
  const {barracksId} = headless.helpers;
  const people = ['survivor-02', 'survivor-03', 'survivor-04', 'survivor-05'];
  const row = (Elapsed, Alarm, hands, events) => ({frame: Elapsed / 1000, Elapsed, CampEvents: events, Corpses: [],
    Works: [{Id: 'main', Alarm}], Sites: [{Id: barracksId, WorkDone: 7}],
    Actors: [...people.map((id, index) => body(id, index, gear(...hands[index]))),
      body('survivor-06', 9, gear('IT-06', 'IT-05'))],
    People: [...people.map(id => folk(id, id === 'survivor-05' ? 'lumberjack' : 'worker',
      Alarm ? 'Mustering' : 'Idle')),
      folk('survivor-06', 'melee-warrior', 'Guarding')]});
  const calm = [['IT-25'], ['IT-25'], ['IT-25'], ['IT-26']];
  const armed = [['IT-25', 'IT-04'], ['IT-25', 'IT-04'], ['IT-07', 'IT-02'], ['IT-26']];
  const rung = {Id: 'e1', Kind: 'AlarmRung', At: 2000, Subject: 'main'};
  const ended = {Id: 'e2', Kind: 'AlarmEnded', At: 22_000, Subject: 'main'};
  return [row(1000, false, calm, []), row(2000, true, calm, [rung]), row(4000, true, calm, [rung]),
    row(21_000, true, armed, [rung]), row(22_000, false, armed, [rung, ended])];
};
const alarmFacts = () => ({civilians: ['survivor-02', 'survivor-03', 'survivor-04', 'survivor-05'],
  guards: ['survivor-06'], axes: ['survivor-05'], borrowed: {'IT-04': 2, 'IT-07': 1},
  order: headless.helpers.barracksId});

test('AlarmJudge_BorrowingByDamage_ElseRefused', () => {
  const {judgeAlarm} = headless.helpers;
  const judge = change => () => judgeAlarm(altered(alarmRows(), change), alarmFacts(), campConfig());
  assert.deepEqual(judge(() => {})().armed, {'IT-04': ['survivor-02', 'survivor-03'], 'IT-07': ['survivor-04']});
  const hands = (index, ...ids) => rows => { rows[3].Actors[index].Equipment = gear(...ids); };
  assert.throws(judge(hands(1, 'IT-25')), /borrowed/, 'a club stays in the stash');
  assert.throws(judge(hands(2, 'IT-25')), /borrowed/, 'nobody takes the bow');
  assert.throws(judge(hands(2, 'IT-07')), /has no arrows/);
  assert.throws(judge(hands(3, 'IT-04')), /borrowed/, 'the lumberjack takes a club');
  assert.throws(judge(rows => { hands(1, 'IT-25')(rows); hands(3, 'IT-26', 'IT-04')(rows); }), /beside an axe/);
  assert.throws(judge(hands(3)), /lost its axe/);
  assert.throws(judge(hands(4, 'IT-06')), /guard survivor-06 changes/);
  assert.throws(judge(rows => { rows[2].People[4].Activity = 'Mustering'; }), /guard survivor-06/);
  assert.throws(judge(rows => { rows[2].People[0].Activity = 'Building'; }), /goes on with Building/);
  assert.throws(judge(rows => { rows[2].Actors.splice(3, 1); }), /survivor-05 stays inside/);
  assert.throws(judge(rows => { rows[3].Sites[0].WorkDone = 8; }), /the order goes on/);
  assert.throws(judge(rows => { rows[4].CampEvents[1].At = 12_000; }), /lasts 10000 ms/);
  assert.throws(judge(rows => { rows[4].CampEvents.push({Id: 'e3', Kind: 'AlarmRung', At: 9000, Subject: 'main'}); }),
    /one ringing/);
});

test('CalmJudge_AlarmWaitsForTheLastHostile_ElseRefused', () => {
  const {judgeCalm} = headless.helpers;
  const row = (Elapsed, dead, CampEvents) => ({Elapsed, CampEvents, Actors: [{Id: 'hostile-1', Hostile: true}],
    Corpses: dead ? [{SurvivorId: 'hostile-1'}] : []});
  const events = [{Id: 'e1', Kind: 'AlarmRung', At: 1000, Subject: 'main'},
    {Id: 'e2', Kind: 'AlarmEnded', At: 31_000, Subject: 'main'}];
  const rows = [row(1000, false, events.slice(0, 1)), row(10_000, false, events.slice(0, 1)),
    row(11_000, true, events.slice(0, 1)), row(31_000, true, events)];
  assert.equal(judgeCalm(rows, campConfig()).calm, 21_000);
  assert.throws(() => judgeCalm(altered(rows, list => { list[3].CampEvents[1].At = 21_000; }), campConfig()),
    /ends 11000 ms after/);
  assert.throws(() => judgeCalm(altered(rows, list => { list[3].CampEvents[1].At = 60_000; }), campConfig()),
    /ends 50000 ms after/);
  assert.throws(() => judgeCalm(altered(rows, list => { for (const entry of list) entry.Actors = []; }),
    campConfig()), /no hostile lived/);
});

test('SawmillJudge_WoodByTimeAndEveningTrips_ElseRefused', () => {
  const {judgeSawmill, sawmillId, workshopId} = headless.helpers;
  const row = (Elapsed, Activity, Inside, Wood, StashWood, Working = Inside > 0) => ({Elapsed, Clock: day,
    Actors: Inside ? [] : [body('survivor-05', 8000, gear('IT-26'))],
    People: [folk('survivor-05', 'lumberjack', Activity, Activity === 'Sawing' ? sawmillId : null)],
    Works: [{Id: sawmillId, Workers: 1, WorkerLimit: 2, Inside, Wood, WoodLimit: 20, Working},
      {Id: workshopId, StashWood}]});
  const rows = [row(0, 'Idle', 0, 0, 5), row(1000, 'Sawing', 1, 0, 5), row(61_000, 'Sawing', 1, 1, 5),
    row(121_000, 'Sawing', 1, 2, 5), row(555_000, 'Delivering', 0, 0, 5), row(560_000, 'Idle', 0, 0, 7)];
  const facts = {lumberjacks: ['survivor-05'], evening: 130_000};
  const judge = change => () => judgeSawmill(altered(rows, change), facts, campConfig());
  assert.deepEqual([judge(() => {})().stored, judge(() => {})().gain], [2, 2]);
  assert.throws(judge(list => { list[0].Actors[0].Equipment = []; }), /saws without an axe/);
  assert.throws(judge(list => { list[2].Works[0].Wood = 0; list[3].Works[0].Wood = 0; }), /0 wood after/);
  assert.throws(judge(list => { list[2].Works[0].Wood = 2; }), /2 wood after/);
  assert.throws(judge(list => { list[3].Works[0].Wood = 0; }), /before the evening/);
  assert.throws(judge(list => { list[3].Works[0].Workers = 3; }), /3 lumberjacks on 2/);
  assert.throws(judge(list => { list[3].Works[0].Wood = 21; }), /store 21 of 20/);
  assert.throws(judge(list => { list[4].Works[0].Working = true; }), /works at 555000/);
  assert.throws(judge(list => { list[5].Works[1].StashWood = 5; }), /the stash got 0 of 2/);
  assert.throws(judge(list => { list[4].People[0].Activity = 'Idle'; }), /a trip of 2 for 0/);
  assert.throws(judge(list => {
    list[4].People[0].Activity = 'Idle';
    for (const entry of list.slice(4)) entry.Works[0].Wood = 2;
  }), /nobody carries wood home/);
  assert.throws(judge(list => { list[4].Works[0].Wood = 1; list[5].Works[0].Wood = 1; }), /left in the store/);
  assert.throws(judge(list => { for (const entry of list) entry.People[0].Activity = 'Idle'; }), /never saws/);
  // Two lumberjacks and one trip: a double load of one of them is refused, one load for each of them is not.
  const pair = second => {
    const list = altered(rows, () => {});
    list.splice(4, 0, row(540_000, 'Sawing', 2, 6, 5));
    for (const [index, entry] of list.entries()) {
      entry.People.push(folk('survivor-06', 'lumberjack', index === 5 ? second : entry.People[0].Activity));
      if (entry.Actors.length > 0) entry.Actors.push(body('survivor-06', 8000, gear('IT-26')));
    }
    list.at(-1).Works[1].StashWood = 11;
    return () => judgeSawmill(list, {...facts, lumberjacks: ['survivor-05', 'survivor-06']}, campConfig());
  };
  assert.equal(pair('Delivering')().gain, 6);
  assert.throws(pair('Sawing'), /a trip of 6 for 1/);
});

test('BenchJudge_QueueWoodAndShelf_ElseRefused', () => {
  const {judgeBench, finishedOf, workshopId} = headless.helpers;
  assert.equal(finishedOf(['a', 'b', 'c'], ['b', 'c']), 1);
  assert.equal(finishedOf(['a', 'b', 'c'], ['a', 'b']), 0, 'a product taken back is not finished');
  assert.equal(finishedOf(['a', 'b'], ['a', 'b', 'c']), 0);
  assert.equal(finishedOf(['a', 'b'], ['b', 'c']), 1);
  assert.equal(finishedOf(['a', 'b'], []), 2);
  const row = (Elapsed, Queue, Wood, Products, more = {}, Activity = 'Crafting') => ({Elapsed, Clock: day,
    People: [folk('survivor-07', 'workshop-master', Activity)],
    Works: [{Id: workshopId, Queue, Wood,
      Products: Products.map(([DefinitionId, Quantity]) => ({DefinitionId, Quantity})), Workers: 1, Working: false,
      Progress: 0, ...more}]});
  const rows = [row(0, ['IT-02', 'IT-25'], 0, []), row(5000, ['IT-02', 'IT-25'], 5, [], {Working: true}),
    row(35_000, ['IT-25'], 4, [['IT-02', 10]], {Working: true}),
    row(75_000, [], 2, [['IT-02', 10], ['IT-25', 1]]), row(556_000, [], 2, [], {}, 'Hauling')];
  const judge = change => () => judgeBench(altered(rows, change), campConfig());
  const good = judge(() => {})();
  assert.deepEqual([good.finished.map(entry => entry.product), good.trips, good.byDay, good.inEvening],
    [['IT-02', 'IT-25'], 1, 0, 1]);
  const bench = (index, change) => list => Object.assign(list[index].Works[0], change);
  assert.throws(judge(bench(1, {Wood: 6})), /wood changed by 6/);
  assert.throws(judge(bench(2, {Wood: 5})), /wood changed by -3 for 2/);
  assert.throws(judge(bench(2, {Wood: 3})), /wood changed by -2 for 1/);
  assert.throws(judge(bench(2, {Queue: ['IT-02', 'IT-25'], Wood: 5})), /the shelf grows without a finished product/);
  assert.throws(judge(bench(1, {Workers: 0})), /works without a master/);
  assert.throws(judge(list => { list[1].Clock = {Night: true, PhaseEndsAt: 900_000}; }), /works at night/);
  assert.throws(judge(bench(1, {Wood: 0})), /works without wood/);
  assert.throws(judge(list => { list[4].Elapsed = 500_000; }), /carried by day from a shelf of 2/);
  assert.throws(judge(list => { list[4].People[0].Activity = 'Idle'; }), /without the master/);
  assert.throws(judge(bench(1, {Queue: Array(9).fill('IT-02')})), /queue 9/);
  assert.throws(judge(bench(1, {Wood: 11})), /wood 11$/);
  assert.throws(() => judgeBench([row(0, ['IT-02'], 1, [['IT-02', 80]]), row(30_000, [], 0, [['IT-02', 90]])],
    campConfig()), /shelf 9$/);
  const night = {Night: true, PhaseEndsAt: 900_000};
  assert.throws(judge(list => { list[2].Clock = night; list[3].Clock = night; list[2].Works[0].Working = false; }),
    /goes on at night/);
  const full = [...Array(8)].map((_, index) => row(index * 30_000, Array(8 - index).fill('IT-02'), 8 - index,
    index ? [['IT-02', index * 10]] : []));
  full.push(row(240_000, [], 0, [['IT-02', 80]]), row(241_000, [], 0, [], {}, 'Hauling'));
  assert.deepEqual([judgeBench(full, campConfig()).byDay, judgeBench(full, campConfig()).finished.length], [1, 8]);
  assert.throws(() => judgeBench(altered(full, list => Object.assign(list[8].Works[0], {Working: true,
    Queue: ['IT-02'], Wood: 1})), campConfig()), /works with a full shelf/);
});

test('WorkersJudge_HammerAndThreeAtOneOrder_ElseRefused', () => {
  const {judgeWorkers} = headless.helpers;
  const row = (Elapsed, WorkDone, Workers, Activity = 'Building') => ({Elapsed, Actors: [body('survivor-02', 0,
    gear('IT-25'))], People: [folk('survivor-02', 'worker', Activity)],
  Sites: [{Id: 'left.wall.1', Order: 'Build', WorkDone, Workers, Health: 0}]});
  const rows = [row(0, 0, 0, 'Idle'), row(1000, 0, 1), row(2000, 1, 1)];
  const judge = change => () => judgeWorkers(altered(rows, change), campConfig());
  assert.deepEqual(judge(() => {})(), {'left.wall.1': 1});
  assert.throws(judge(list => { list[1].Actors[0].Equipment = []; }), /works without a hammer/);
  assert.throws(judge(list => { list[1].People[0].Role = 'gatherer'; }), /survivor-02 is gatherer/);
  assert.throws(judge(list => { list[2].Sites[0].Workers = 4; }), /4 at left.wall.1/);
  assert.throws(judge(list => { list[1].Sites[0].Workers = 0; list[2].Sites[0].Workers = 0; }), /grows alone/);
  assert.throws(judge(list => { for (const entry of list) Object.assign(entry.Sites[0], {Order: 'Repair', WorkDone: 0,
    Workers: 0, Health: entry.Elapsed}); }), /grows alone/);
});

test('ForagingJudge_OnlyOutsideWithNothingToPick_ElseRefused', () => {
  const {judgeForaging} = headless.helpers;
  const row = (Elapsed, Activity, X, Stock = 0) => ({Elapsed, Clock: day, CampLeft: -6000, CampRight: 6000,
    People: [folk('survivor-02', 'gatherer', Activity)], Actors: [body('survivor-02', X),
      {Id: 'hostile-1', X: -40_000, Hostile: true}],
    Plants: [{Id: 'left.berry.1', Stock}, {Id: 'left.berry.2', Stock: 8}]});
  const rows = [row(0, 'Idle', 0), row(1000, 'Foraging', 3000), row(5000, 'Foraging', 14_000),
    row(15_000, 'Foraging', 14_000), row(25_000, 'Foraging', 14_000), row(26_000, 'Delivering', 12_000)];
  const judge = change => () => judgeForaging(altered(rows, change), 'survivor-02', campConfig());
  assert.deepEqual([judge(() => {})().trips, judge(() => {})().searched[0].beyond], [1, 8000]);
  assert.throws(judge(list => { list[0].Plants[0].Stock = 1; }), /plants are left/);
  assert.throws(judge(list => { list[0].Actors.pop(); }), /plants are left/, 'no hostile guards the far plant');
  assert.throws(judge(list => { list[3].Clock = {Night: true}; }), /at night/);
  assert.throws(judge(list => { list[4].Elapsed = 20_000; list[5].Elapsed = 21_000; }), /no whole search/);
  assert.throws(judge(list => { for (const entry of list.slice(2, 5)) entry.Actors[0].X = 5000; }), /no whole search/);
  const standing = X => judge(list => { for (const entry of list.slice(2, 5)) entry.Actors[0].X = X; });
  assert.throws(standing(40_000), /34000 outside the border/);
  // The band is 4 to 14 units, and a search counts up to 2 units before the spot or past it.
  assert.equal(standing(22_000)().searched[0].beyond, 16_000);
  assert.throws(standing(22_001), /16001 outside the border/);
  assert.equal(standing(8000)().searched[0].beyond, 2000);
  assert.throws(standing(7999), /1999 outside the border/);
});

test('JobJudges_LimitsPickAndGuardWeapons_ElseRefused', () => {
  const {judgeJobLimits, judgePick, judgeGuardWeapons, sawmillId, workshopId} = headless.helpers;
  const works = (saw, craft) => [{Id: sawmillId, Workers: saw, WorkerLimit: 2}, {Id: workshopId, Workers: craft,
    WorkerLimit: 1}];
  const camp = {People: [folk('survivor-05', 'lumberjack', 'Sawing'), folk('survivor-07', 'workshop-master', 'Idle')],
    Works: works(1, 1)};
  judgeJobLimits([camp]);
  assert.throws(() => judgeJobLimits([{...camp, Works: works(2, 1)}]), /lumberjack count/);
  const three = ['survivor-05', 'survivor-06', 'survivor-08'].map(id => folk(id, 'lumberjack', 'Sawing'));
  assert.throws(() => judgeJobLimits([{People: three, Works: works(3, 0)}]), /lumberjack 3 of 2/);
  assert.throws(() => judgeJobLimits([{...camp, Works: works(1, 0)}]), /workshop-master count/);
  const masters = ['survivor-07', 'survivor-08'].map(id => folk(id, 'workshop-master', 'Idle'));
  assert.throws(() => judgeJobLimits([{People: masters, Works: works(0, 2)}]), /workshop-master 2 of 1/);
  const before = {People: [folk('survivor-02', 'unassigned', 'Hauling'), folk('survivor-03', 'unassigned', 'Idle'),
    folk('survivor-04', 'worker', 'WaitingForEquipment')]};
  const moved = (...ids) => altered(before, row => {
    for (const entry of row.People) if (ids.includes(entry.Id)) entry.Role = 'worker';
  });
  assert.equal(judgePick(before, moved('survivor-03'), 'unassigned', 'worker'), 'survivor-03');
  assert.throws(() => judgePick(before, moved('survivor-02'), 'unassigned', 'worker'), /leaves Hauling/);
  assert.throws(() => judgePick(before, moved('survivor-02', 'survivor-03'), 'unassigned', 'worker'), /moves 2 people/);
  assert.throws(() => judgePick(before, moved(), 'unassigned', 'worker'), /moves 0 people/);
  assert.throws(() => judgePick(before, moved('survivor-03'), 'unassigned', 'lumberjack'), /survivor-03/);
  const ids = [1, 2, 3, 4, 5, 6].map(index => 'survivor-0' + index);
  const guards = {Actors: ids.map((id, index) => body(id, 0,
    index < 5 ? gear('IT-06', 'IT-05') : gear('IT-26', 'IT-26')))};
  assert.deepEqual(judgeGuardWeapons(guards, ids, campConfig()), {'IT-06': 5, 'IT-05': 5, 'IT-26': 2, 'IT-04': 0,
    'IT-03': 0});
  assert.throws(() => judgeGuardWeapons(altered(guards, row => { row.Actors[0].Equipment = gear('IT-26', 'IT-05'); }),
    ids, campConfig()), /4 of 5 IT-06/);
  assert.throws(() => judgeGuardWeapons(altered(guards, row => { row.Actors[5].Equipment = gear('IT-04'); }), ids,
    campConfig()), /nobody holds an axe/);
  assert.throws(() => judgeGuardWeapons(altered(guards, row => { row.Actors.push(body('survivor-07')); }),
    [...ids, 'survivor-07'], campConfig()), /a guard without a weapon/);
});

test('Convergence_CampaignRows_ComparedLikeTheCamp', () => {
  const {convergence} = headless.helpers;
  const change = edit => peerFrames((role, row) => {
    if (role === 'guest-3' && row.survivors.World.Elapsed === 1200) edit(row.survivors.World);
  });
  const known = change(() => {});
  assert.equal(known.host.at(-1).survivors.World.Portals.length, 1);
  assert.equal(convergence(known).elapsed, 1200);
  assert.throws(() => convergence(change(world => { world.Portals = []; })), /^Error: CAMP_CONVERGENCE Portals$/);
  assert.throws(() => convergence(change(world => { world.Portals[0].DestroyedAt = 1100; })),
    /^Error: CAMP_CONVERGENCE Portals$/);
  assert.throws(() => convergence(change(world => { world.Explored[0].Spans = [-24000, 24000]; })),
    /^Error: CAMP_CONVERGENCE Explored$/);
  assert.throws(() => convergence(change(world => { world.Rallies[0].State = 'Out'; })),
    /^Error: CAMP_CONVERGENCE Rallies$/);
  assert.throws(() => convergence(change(world => { world.Outcome = {VictoryAt: 1100}; })),
    /^Error: CAMP_CONVERGENCE Outcome$/);
  // A reader that drops a collection for every role is no agreement.
  assert.throws(() => convergence(peerFrames((role, row) => { delete row.survivors.World.Portals; })),
    /^Error: CAMP_CONVERGENCE Portals$/);
  // The readers of the LAN cases keep every compared member.
  const row = known.host[0];
  row.survivors.Views = {};
  assert.deepEqual(lan.helpers.publicRow(row).survivors.World, row.survivors.World);
});

test('RaceJudge_OneWinnerOneCharge_Accepted', () => {
  const {judgeRace, concurrently} = lan.helpers;
  const race = {name: 'places', win: ['Accepted'], lose: ['PopulationLimit'], price: 12};
  const before = {'guest-1': 100, 'guest-2': 100};
  const outcomes = [{role: 'guest-1', status: 'Accepted'}, {role: 'guest-2', status: 'PopulationLimit'}];
  const judged = judgeRace(race, outcomes, before, {'guest-1': 88, 'guest-2': 100});
  assert.deepEqual([judged.winner, judged.price, judged.statuses], ['guest-1', 12,
    {'guest-1': 'Accepted', 'guest-2': 'PopulationLimit'}]);
  assert.throws(() => judgeRace(race, [{role: 'guest-1', status: 'Accepted'}, {role: 'guest-2', status: 'Accepted'}],
    before, {'guest-1': 88, 'guest-2': 88}), /CAMP_RACE places 2 winners/);
  assert.throws(() => judgeRace(race, [{role: 'guest-1', status: 'PopulationLimit'},
    {role: 'guest-2', status: 'PopulationLimit'}], before, before), /CAMP_RACE places 0 winners/);
  assert.throws(() => judgeRace(race, outcomes, before, {'guest-1': 88, 'guest-2': 88}),
    /CAMP_RACE places loser guest-2 charged 12/);
  assert.throws(() => judgeRace(race, outcomes, before, {'guest-1': 76, 'guest-2': 100}),
    /CAMP_RACE places winner guest-1 charged 24/);
  assert.throws(() => judgeRace(race, [{role: 'guest-1', status: 'Accepted'}, {role: 'guest-2',
    status: 'NotEligible'}], before, {'guest-1': 88, 'guest-2': 100}), /CAMP_RACE places loser guest-2 status/);
  const sale = {name: 'stale-sale', win: ['Accepted'], lose: ['StaleQuote'], price: 0};
  assert.equal(judgeRace(sale, [{role: 'guest-2', status: 'StaleQuote'}, {role: 'guest-3', status: 'Accepted'}],
    {'guest-2': 0, 'guest-3': 0}, {'guest-2': 0, 'guest-3': 0}).winner, 'guest-3');
  return concurrently([async () => 1, async () => 2]).then(values => assert.deepEqual(values, [1, 2]));
});

// Window-free self-tests of the Phase 7 rendered drivers (07-28): camp layers in the shared settled view, the HUD
// action row, the UA-2 header, TXT-01 copy, the hint budget, catalog order, helper references, pictures and budgets.
const Module = require('node:module');
const rendered = require('./survivors-rendered.cjs');
const solo = require('./camp-solo.cjs');
const soloFile = path.join(__dirname, 'camp-solo.cjs');
const {groupLimit, limitMarginMs} = require('../../tools/game-tests/scenario-group.cjs');

const fullScreen = {left: 0, top: 0, right: 1280, bottom: 720};
const siteBounds = {left: 808, top: 112, right: 1256, bottom: 640};
// A control placed by its rect edges, as FoundationDrawObserver reports it (center and size).
const placedAt = (pathName, text, left, top, right, bottom, extra = {}) => ({path: pathName, text,
  x: (left + right) / 2, y: (top + bottom) / 2, width: right - left, height: bottom - top, visible: true,
  disabled: false, focused: false, clipped: false, interactive: false, bounds: null, tooltip: '', ...extra});
const pressable = (pathName, text, left, top, right, bottom, bounds = fullScreen) => placedAt(pathName, text, left,
  top, right, bottom, {interactive: true, bounds});
const actionTiles = () => [placedAt('RunHud/Actions/Slot1/Value', 'Empty', 40, 656, 120, 688),
  pressable('RunHud/Actions/OpenInventory', 'Inventory', 1100, 652, 1250, 692, fullScreen)];
// The header of one family (spec 17.6): the tabs from x 24 with 8 px between them, Close camp ending at 1 256, all in
// the top row at y 16-50. The rects are those of the real screen.
const headerOf = family => [pressable(family + 'CampTab_Stash', 'STASH', 24, 16, 97, 50),
  pressable(family + 'CampTab_People', 'PEOPLE', 105, 16, 190, 50),
  pressable(family + 'CampTab_Food', 'FOOD SALES', 198, 16, 322, 50),
  pressable(family + 'CampTab_Main', 'MAIN BUILDING', 330, 16, 472, 50),
  pressable(family + 'CloseCamp', 'Close camp', 1143, 16, 1256, 50)];
// What the HUD keeps in the top row while the inventory or the camp window is open.
const vitals = () => [placedAt('RunHud/Health/Title', 'Health', 516, 16, 563, 38),
  placedAt('RunHud/Health/Value', '100 / 100', 593, 16, 660, 38),
  placedAt('RunHud/Stamina/Title', 'Stamina', 678, 16, 737, 38),
  placedAt('RunHud/Stamina/Value', '100 / 100', 769, 16, 836, 38),
  placedAt('RunHud/Load/Title', 'Load · Normal', 854, 16, 956, 38),
  placedAt('RunHud/Load/Value', '8.02 / 20 kg', 1018, 16, 1102, 38)];
const campFamily = 'CampWindow/CampPanels/';
const stashFamily = 'InventoryWorkspace/InventoryPanels/';
const campDraw = (extra = []) => ({input: {inventoryOpen: false, hud: {Health: 100}, campWindow: {Open: true,
  Tab: 'People', Pending: false}}, controls: [...vitals(), ...headerOf(campFamily),
  placedAt(campFamily + 'CampContent/Header', 'Buy recruit · 12 money', 40, 170, 400, 200), ...extra]});
// The world with no full-screen layer: the HUD action row is shown, here beside an open site panel.
const siteDraw = (extra = []) => ({input: {inventoryOpen: false, hud: {Health: 100}, campWindow: null},
  controls: [...actionTiles(), pressable('SitePanel/SitePanels/CloseSite', 'Close site', 1120, 116, 1248, 156,
    siteBounds), ...extra]});

test('RenderedSettledView_CampLayers_Judged', async t => {
  await t.test('a settled camp window, site panel and cue draw is accepted', () => {
    const draw = campDraw([pressable('SitePanel/SitePanels/CloseSite', 'Close site', 1120, 116, 1248, 156, siteBounds),
      placedAt('CampCues/Cue_Work_left_wall_1/Label', 'Wall · 62.5 / 250', 300, 400, 460, 420)]);
    assert.equal(rendered.settledView(draw), true);
  });
  const variants = [
    ['a clipped CampWindow label', draw => { draw.controls.find(entry => entry.path.endsWith('/Header')).clipped = true; }],
    ['a SitePanel button outside its reported bounds', draw => draw.controls.push(
      pressable('SitePanel/SitePanels/CloseSite', 'Close site', 760, 116, 900, 156, siteBounds))],
    ['two overlapping CampWindow/CampPanels buttons', draw => draw.controls.push(
      pressable(campFamily + 'Extra', 'Extra', 1100, 16, 1200, 50))],
    ['a clipped CampCues label', draw => draw.controls.push(placedAt('CampCues/Cue_Danger_survivor_09/Label',
      'Danger', 300, 400, 460, 420, {clipped: true}))],
    ['the camp.pending.opening text', draw => draw.controls.push(placedAt(campFamily + 'CampContent/CampPending',
      rendered.copy('camp.pending.opening'), 40, 112, 1240, 160))],
  ];
  for (const [name, spoil] of variants) {
    await t.test(name + ' is rejected and accepted once fixed', () => {
      const draw = campDraw();
      spoil(draw);
      assert.equal(rendered.settledView(draw), false, name);
      assert.equal(rendered.settledView(campDraw()), true, name + ' fixed');
    });
  }
});

test('ActionRow_CoveredOrClipped_Rejected', async t => {
  const {actionRowUncovered} = solo.helpers;
  await t.test('visible unclipped tiles inside the band with nothing over them are accepted', () => {
    assert.equal(actionRowUncovered(siteDraw()), true);
  });
  await t.test('a clipped tile or a tile outside the band is rejected', () => {
    const clipped = siteDraw();
    clipped.controls.find(entry => entry.path === 'RunHud/Actions/Slot1/Value').clipped = true;
    const outside = siteDraw();
    Object.assign(outside.controls.find(entry => entry.path === 'RunHud/Actions/Slot1/Value'), {y: 620});
    assert.equal(actionRowUncovered(clipped), false);
    assert.equal(actionRowUncovered(outside), false);
    Object.assign(clipped.controls.find(entry => entry.path === 'RunHud/Actions/Slot1/Value'), {shortened: true});
    assert.equal(actionRowUncovered(clipped), false, 'a delivered text has room');
    Object.assign(clipped.controls.find(entry => entry.path === 'RunHud/Actions/Slot1/Value'),
      {text: 'Slot — Extended inspection label: Slot'});
    assert.equal(actionRowUncovered(clipped), true, 'only a long text of the inspection may end with an ellipsis');
  });
  await t.test('a camp window, site panel, workspace or cue control over y 648-696 is rejected', () => {
    for (const layer of [campFamily + 'CampContent/Low', 'SitePanel/SitePanels/Low', stashFamily + 'Low',
      'CampCues/Cue_Work_main/Label']) {
      const covered = siteDraw([placedAt(layer, 'Low', 300, 630, 500, 650)]);
      assert.equal(actionRowUncovered(covered), false, layer);
      const touching = siteDraw([placedAt(layer, 'Low', 300, 610, 500, 648.5)]);
      assert.equal(actionRowUncovered(touching), true, layer + ' within half a pixel');
    }
  });
  await t.test('a draw without a HUD is not judged', () => {
    const dead = siteDraw([placedAt(campFamily + 'CampContent/Low', 'Low', 300, 630, 500, 700)]);
    delete dead.input.hud;
    assert.equal(actionRowUncovered(dead), true);
  });
});

test('ActionRow_DrawnExtent_JudgedNotRect', async t => {
  const {actionRowUncovered} = solo.helpers;
  const slotLabel = extra => placedAt(stashFamily + 'equipment_right-hand/Label', 'Right hand', 236, 414, 324, 649,
    extra);
  await t.test('a label rect over the band whose drawn text ends above it is accepted (D-32)', () => {
    assert.equal(actionRowUncovered(siteDraw([slotLabel({drawn: {left: 236, top: 414, right: 324, bottom: 438}})])),
      true);
  });
  await t.test('a person row clipped away by its scroll container draws nothing and is accepted', () => {
    const row = placedAt(campFamily + 'CampContent/JobPeople/PeopleRows/Survivor_survivor-07', 'Survivor 7', 300, 656,
      700, 720, {drawn: null});
    assert.equal(actionRowUncovered(siteDraw([row])), true);
  });
  await t.test('a drawn extent that still crosses y 648-696 is rejected', () => {
    assert.equal(actionRowUncovered(siteDraw([slotLabel({drawn: {left: 236, top: 630, right: 324, bottom: 660}})])),
      false);
    const clipped = placedAt(campFamily + 'CampContent/JobPeople/PeopleRows/Survivor_survivor-07', 'Survivor 7', 300,
      600, 700, 720, {drawn: {left: 300, top: 600, right: 700, bottom: 650}});
    assert.equal(actionRowUncovered(siteDraw([clipped])), false);
  });
  await t.test('a control without a drawn field is judged by its full rect', () => {
    assert.equal(actionRowUncovered(siteDraw([slotLabel()])), false);
  });
});

// Spec 17.6: the inventory and the camp window hide the action row and keep health and stamina in the top row.
test('ActionRow_UnderFullScreenLayer_HiddenAndVitalsKept', async t => {
  const {actionRowUncovered} = solo.helpers;
  const inventoryDraw = (extra = []) => ({input: {inventoryOpen: true, hud: {Health: 100}}, controls: [...vitals(),
    pressable(stashFamily + 'CloseInventory', 'Close inventory', 1117, 16, 1256, 50), ...extra]});
  const change = (draw, name, values) => {
    Object.assign(draw.controls.find(entry => entry.path === name), values);
    return draw;
  };
  for (const [layer, covered] of [['the camp window', campDraw], ['the inventory', inventoryDraw]]) {
    await t.test(layer + ' without the action row and with both vitals is accepted', () => {
      assert.equal(actionRowUncovered(covered()), true);
    });
    await t.test(layer + ' with a visible action row is rejected', () => {
      assert.equal(actionRowUncovered(covered(actionTiles())), false);
      assert.equal(actionRowUncovered(covered([actionTiles()[1]])), false, 'Open inventory alone');
    });
    await t.test(layer + ' with a missing, clipped or moved vital is rejected', () => {
      for (const name of ['RunHud/Health/Value', 'RunHud/Stamina/Value']) {
        const missing = covered();
        missing.controls = missing.controls.filter(entry => entry.path !== name);
        assert.equal(actionRowUncovered(missing), false, name + ' missing');
        assert.equal(actionRowUncovered(change(covered(), name, {visible: false})), false, name + ' hidden');
        assert.equal(actionRowUncovered(change(covered(), name, {clipped: true})), false, name + ' clipped');
        assert.equal(actionRowUncovered(change(covered(), name, {y: 40})), false, name + ' past y 50');
      }
    });
    await t.test(layer + ' with content outside its band is rejected', () => {
      assert.equal(actionRowUncovered(covered([placedAt(stashFamily + 'Bag_7/MoveBag', 'Bag', 400, 620, 600, 650)])),
        false);
    });
  }
  await t.test('the site panel keeps the old rule: vitals in the top row do not replace the action row', () => {
    const draw = siteDraw(vitals());
    assert.equal(actionRowUncovered(draw), true);
    draw.controls = draw.controls.filter(entry => !entry.path.startsWith('RunHud/Actions/'));
    assert.equal(actionRowUncovered(draw), false);
  });
});

// Spec 17.6 at 1280x720 (InventoryScreenFrames): the bands every control of the two full-screen layers stays in. The
// sample has the rects of the real Stash tab with the stash open.
test('BandsKept_FullScreenLayers_StayInTheirPanels', async t => {
  const {bandsKept} = rendered;
  const stash = name => stashFamily + name;
  const screen = (extra = []) => ({input: {inventoryOpen: true, hud: {Health: 100}, campWindow: {Open: true,
    Tab: 'Stash'}}, controls: [...vitals(), ...headerOf(stashFamily),
    placedAt('RunHud/ClockBackplate/Clock', 'Day 1 · Daylight · Stage 0', 990, 662, 1252, 686),
    placedAt(stash('EquipmentTitle'), 'Survivor', 40, 80, 152, 104),
    pressable(stash('equipment_belt'), '', 288, 318, 384, 382),
    placedAt(stash('equipment_belt/Label'), 'Belt', 294, 321, 378, 335),
    placedAt(stash('CarriedTitle'), 'Carried storage', 424, 80, 615, 104),
    placedAt(stash('CarriedStorage/Rows/Storages/Storage_2/Title/Name'), 'Trousers', 570, 114, 633, 133),
    pressable(stash('CarriedStorage/Rows/Storages/Storage_139/ItemCells/Item_147'), '', 512, 262, 600, 438),
    placedAt(stash('@Label@593'), '', 424, 590, 764, 636),
    pressable(stash('NearbyTarget'), 'CAMP STASH', 808, 80, 940, 104),
    pressable(stash('NearbyStorage/Rows/ItemCells/Item_25'), '', 804, 114, 848, 158),
    pressable(stash('NextStashPage'), 'Next', 1195, 560, 1244, 592),
    placedAt(stash('StashPageCount'), 'of 5', 945, 560, 972, 592),
    placedAt(stash('NearbyFeedback'), '', 804, 596, 1244, 638),
    placedAt(stash('QuickLabel'), 'Quick', 24, 652, 68, 702),
    ...[76, 132, 188, 244].map((left, index) => pressable(stash('Quick_' + (index + 1)), '', left, 652, left + 50,
      702)),
    placedAt(stash('KeyHints/@Label@612'), 'R', 318, 664, 342, 686),
    placedAt(stash('KeyHints/@Label@613'), 'Rotate', 348, 664, 396, 686), ...extra]});
  const moved = (name, values) => {
    const draw = screen();
    Object.assign(draw.controls.find(entry => entry.path === name), values);
    return draw;
  };
  const people = (extra = []) => ({...campDraw(extra)});
  await t.test('the correct Stash and People screens are accepted', () => {
    assert.equal(bandsKept(screen()), true);
    assert.equal(bandsKept(people()), true);
  });
  await t.test('panel content drawn down to y 650 is rejected', () => {
    assert.equal(bandsKept(screen([placedAt(stash('equipment_boots/Label'), 'Boots', 40, 600, 130, 650)])), false);
    assert.equal(bandsKept(screen([placedAt(stash('NearbyStorage/Low'), 'Low', 804, 600, 900, 650)])), false);
    assert.equal(bandsKept(screen([placedAt(stash('NearbyStorage/Low'), 'Low', 804, 600, 900, 650,
      {drawn: {left: 804, top: 600, right: 900, bottom: 644}})])), true, 'cut by its scroll area at y 644');
    assert.equal(bandsKept(screen([placedAt(stash('NearbyStorage/Low'), 'Low', 804, 660, 900, 700,
      {drawn: null})])), true, 'scrolled away');
  });
  await t.test('an equipment label drawn past x 396 is rejected', () => {
    const label = right => screen([placedAt(stash('equipment_gloves/Label'), 'Gloves', 294, 379, right, 393)]);
    assert.equal(bandsKept(label(396.5)), true, 'half a pixel');
    assert.equal(bandsKept(label(397)), false);
  });
  await t.test('a carried tile past x 780 is rejected only while a third panel is shown', () => {
    const tile = pressable(stash('CarriedStorage/Rows/Storages/Storage_9/ItemCells/Item_9'), '', 760, 114, 804, 158);
    assert.equal(bandsKept(screen([tile])), false);
    const alone = screen([tile]);
    alone.controls = alone.controls.filter(entry => !/\/(?:Nearby|Next|StashPage)[^/]*(?:\/|$)/.test(entry.path));
    assert.equal(bandsKept(alone), true, 'the carried panel is wide without a third panel');
  });
  await t.test('a stash tile, target, page control or note left of x 792 is rejected', () => {
    for (const name of ['NearbyStorage/Rows/ItemCells/Item_1', 'NearbyTarget', 'NearbyTitle', 'NearbyNote',
      'NearbyChoices/Rows/NearbyChoice_Pile_1', 'NearbyFeedback', 'NearbyEmpty', 'nearby_equipment_belt',
      'PreviousStashPage', 'GoToStashPage', 'StashPage', 'StashPageCount', 'NearbyPageCount', 'PreviousNearbyPage',
      'NextNearbyItemsPage', 'NearbyItemsPageCount']) {
      const at = left => screen([placedAt(stash(name), 'x', left, 500, left + 20, 520)]);
      assert.equal(bandsKept(at(790)), false, name);
      assert.equal(bandsKept(at(792)), true, name + ' at the panel edge');
    }
  });
  await t.test('a bag window or item menu may cover panels but not the rows above and below them', () => {
    for (const name of [stash('Bag_7/MoveBag'), 'InventoryWorkspace/ItemMenu/Options/Close',
      'InventoryWorkspace/PlacementPreview']) {
      assert.equal(bandsKept(screen([placedAt(name, 'x', 380, 68, 800, 644)])), true, name);
      assert.equal(bandsKept(screen([placedAt(name, 'x', 380, 60, 800, 100)])), false, name + ' over the top row gap');
      assert.equal(bandsKept(screen([placedAt(name, 'x', 380, 600, 800, 646)])), false, name + ' below the panels');
    }
  });
  await t.test('the item details stay inside the screen margin', () => {
    const details = bottom => screen([placedAt('InventoryWorkspace/FocusedItemDetails/Details/@Label@7', 'Food', 300,
      bottom - 40, 500, bottom)]);
    assert.equal(bandsKept(details(696)), true);
    assert.equal(bandsKept(details(698)), false);
  });
  await t.test('tab content over a quick slot, a key hint or the clock is rejected', () => {
    for (const [name, left, right] of [['a quick slot', 80, 120], ['a key hint', 350, 390], ['the clock', 1000, 1100]]) {
      assert.equal(bandsKept(people([placedAt(campFamily + 'CampContent/Row', 'Row', left, 640, right, 670)])), false,
        name);
    }
  });
  await t.test('a key hint or quick slot that crosses its neighbour or the clock is rejected', () => {
    assert.equal(bandsKept(moved(stash('KeyHints/@Label@613'), {x: 1000})), false, 'over the clock');
    assert.equal(bandsKept(moved(stash('KeyHints/@Label@613'), {x: 340})), false, 'over the hint before it');
    assert.equal(bandsKept(moved(stash('Quick_2'), {x: 110})), false, 'over quick slot 1');
    assert.equal(bandsKept(moved(stash('QuickLabel'), {y: 640})), false, 'above the bottom row');
  });
  // Spec 17.9 (the bell): the sign of the alarm stands below the key hints while a screen covers the HUD.
  await t.test('the sign of the alarm stays clear of the key hints, the quick slots and the clock', () => {
    const sign = (left, top) => screen([placedAt('AlarmSign/Warning', '!', left + 6, top, left + 18, top + 22),
      placedAt('AlarmSign/Text', 'Alarm is on', left + 22, top, left + 102, top + 22)]);
    assert.equal(bandsKept(sign(318, 690)), true, 'its place below the hints');
    assert.equal(bandsKept(sign(318, 680)), false, 'over the hints');
    assert.equal(bandsKept(sign(210, 690)), false, 'over the last quick slot');
    assert.equal(bandsKept(sign(980, 670)), false, 'over the clock');
  });
  // The sentence covered values of the camp window at its place under the hint.
  await t.test('the sentence about a new control stands in the row of the notices', () => {
    const line = (left, top, right = left + 240, more = []) => screen([placedAt('ControlTransferred',
      'You now control Survivor 5.', left, top, right, top + 24), ...more]);
    const box = left => placedAt('Notices/Box0/Text', 'Bob joined', left, 692, left + 90, 716);
    assert.equal(bandsKept(line(456, 692)), true, 'its place');
    assert.equal(bandsKept(line(456, 692, 696, [box(724)])), true, 'beside a notice');
    assert.equal(bandsKept(line(456, 692, 696, [box(600)])), false, 'over a notice');
    assert.equal(bandsKept(line(424, 141)), false, 'over the window');
    assert.equal(bandsKept(line(456, 680)), false, 'over the hints');
    assert.equal(bandsKept(line(456, 692, 1260)), false, 'past the margin');
    const play = {input: {inventoryOpen: false}, controls: [...vitals(), placedAt('ControlTransferred', 'You now', 424,
      141, 856, 183)]};
    assert.equal(bandsKept(play), true, 'under the hint in play');
  });
  await t.test('a tab or title that crosses the vitals, or a vital that crosses its title, is rejected', () => {
    assert.equal(bandsKept(moved(stash('CampTab_Main'), {x: 460})), false, 'a tab over the health meter');
    assert.equal(bandsKept(screen([placedAt(stash('ScreenTitle'), 'Inventory', 480, 21, 540, 45)])), false);
    assert.equal(bandsKept(moved(stash('CampTab_Stash'), {y: 40})), false, 'a tab below the top row');
    assert.equal(bandsKept(moved('RunHud/Load/Value', {x: 990})), false, 'the load numbers over their title');
  });
  await t.test('Close inventory ends at x 1 256', () => {
    const close = right => ({input: {inventoryOpen: true}, controls: [pressable(stash('CloseInventory'),
      'Close inventory', right - 139, 16, right, 50)]});
    assert.equal(bandsKept(close(1256)), true);
    assert.equal(bandsKept(close(1254)), false);
    assert.equal(bandsKept(close(1258)), false);
  });
});

// Quick 261222-i0x, run d075c547 (camp.solo.window): from draw 404 the pointer rested on the People tab and the engine
// showed its hover tooltip, a popup window that FoundationDrawObserver records in that window's own coordinates. Draw
// 202 had the item tooltip of InventoryPaneDetails. A tooltip is no part of the layout; the same label elsewhere is.
test('HoverTooltip_PopupWindowCoordinates_NotJudgedAsLayout', async t => {
  const {actionRowUncovered, clamped, emptyPoint, panelRules, Surface} = solo.helpers;
  const tab = campFamily + 'CampTab_People';
  const tabTip = (parent = '/@PopupPanel@671/') => placedAt(tab + parent + '@Label@670', 'People', 12, 8, 62, 27);
  const tile = stashFamily + 'Bag_47/BagStorage/Rows/ItemCells/Item_57';
  const itemTip = (parent = '/@PopupPanel@386/Details/') => placedAt(tile + parent + '@Label@391', '10 / 10', 88, 52,
    228, 75);
  const night = extra => {
    const draw = campDraw([placedAt('RunHud/ClockBackplate/Clock', 'Day 1 · Night is close · Stage 0', 990, 662, 1252, 686),
      ...extra]);
    return [rendered.bandsKept(draw), clamped(draw), actionRowUncovered(draw), rendered.settledView(draw)];
  };
  await t.test('the recorded tab and item tooltips are accepted', () => {
    assert.deepEqual(night([tabTip()]), [true, true, true, true]);
    assert.deepEqual(night([itemTip()]), [true, true, true, true]);
    assert.equal(rendered.inTooltip(tabTip()) && rendered.inTooltip(itemTip()), true);
  });
  await t.test('the same labels outside a tooltip still fail', () => {
    for (const parent of ['/', '/Panel/', '/PopupPanel/', '/@Panel@671/', '/@PopupMenu@671/', '/@PopupPanel@671/Rows/']) {
      assert.deepEqual(night([tabTip(parent)]).slice(0, 3), [false, false, false], parent);
    }
    assert.deepEqual(night([itemTip('/Details/')]).slice(0, 3), [false, false, false]);
  });
  await t.test('bag windows, the item menu, focused details and buttons in a popup are no tooltips', () => {
    for (const name of [stashFamily + 'Bag_47/MoveBag', 'InventoryWorkspace/ItemMenu/Options/@Label@670',
      'InventoryWorkspace/FocusedItemDetails/Details/@Label@670']) {
      assert.equal(rendered.inTooltip(placedAt(name, 'x', 12, 8, 62, 27)), false, name);
      assert.equal(night([placedAt(name, 'x', 12, 8, 62, 27)])[0], false, name);
    }
    const button = pressable(tab + '/@PopupPanel@671/@Label@670', 'People', 12, 8, 62, 27);
    assert.equal(night([button])[0], false, 'an interactive control');
  });
  await t.test('tooltips of the action row, the site panel and the free surface follow the same rule', () => {
    const tip = (owner, parent) => placedAt(owner + parent + '@Label@9', 'Open inventory (I)', 12, 8, 150, 27);
    const open = 'RunHud/Actions/OpenInventory', close = 'SitePanel/SitePanels/CloseSite';
    assert.equal(actionRowUncovered(siteDraw([tip(open, '/@PopupPanel@8/')])), true);
    assert.equal(actionRowUncovered(siteDraw([tip(open, '/')])), false);
    const site = parent => {
      const draw = siteDraw([tip(close, parent)]);
      Object.assign(draw.controls.find(entry => entry.path === open), {disabled: true,
        tooltip: rendered.copy('camp.hud.close-site-first')});
      return panelRules(draw);
    };
    assert.equal(site('/@PopupPanel@8/'), true);
    assert.equal(site('/'), false);
    const cover = parent => ({controls: [placedAt(tile + parent + '@Label@391', 'x', 24, 68, 100, 100)]});
    assert.deepEqual(emptyPoint(cover('/@PopupPanel@386/'), Surface), {x: 32, y: 76});
    assert.notDeepEqual(emptyPoint(cover('/'), Surface), {x: 32, y: 76});
  });
});

// 07-31 Run 1 F20: a header click plays the hover of the pointer entering it, its own route once, and the hover of
// the tab laid out under the resting pointer; anything more or different still fails.
test('UiPlays_HeaderClick_TrueSequenceOnly', () => {
  const {uiSequence} = solo.helpers;
  const plays = (...routes) => routes.map(route => '0:Interface:ui.action.' + route);
  assert.equal(uiSequence(plays('confirm', 'hover'), 'confirm'), true, 'Run 1 CampTab_Stash');
  assert.equal(uiSequence(plays('hover', 'confirm'), 'confirm'), true);
  assert.equal(uiSequence(plays('hover', 'confirm', 'hover'), 'confirm'), true);
  assert.equal(uiSequence(plays('confirm'), 'confirm'), true);
  assert.equal(uiSequence(plays('hover', 'cancel'), 'cancel'), true);
  assert.equal(uiSequence(plays(), 'confirm'), false, 'the click plays');
  assert.equal(uiSequence(plays('hover'), 'confirm'), false, 'a hover alone is no click');
  assert.equal(uiSequence(plays('confirm', 'confirm'), 'confirm'), false, 'one play per click');
  assert.equal(uiSequence(plays('confirm', 'cancel'), 'confirm'), false);
  assert.equal(uiSequence(plays('cancel'), 'confirm'), false, 'a tab confirms');
  assert.equal(uiSequence(plays('hover', 'hover', 'confirm'), 'confirm'), false);
  assert.equal(uiSequence(plays('confirm', 'hover', 'hover'), 'confirm'), false);
});

// 07-31 Run 1 F18, F19: a walk's deadline comes from its distance at the DT-03 speed plus the shared 12 s.
test('WalkDeadline_DistanceAtWalkSpeed', () => {
  const {walkDeadlineMs} = solo.helpers;
  const rules = {survivors: {walkSpeedUnitsPerSecond: 3}};
  assert.equal(walkDeadlineMs(rules, 0), 12_000);
  assert.equal(walkDeadlineMs(rules, 60_000), 32_000, '20 u at 3 u/s');
  assert.equal(walkDeadlineMs(rules, -60_000), 32_000, 'westward walks too');
  assert.equal(walkDeadlineMs(rules, 1), 12_001, 'rounded up');
  const authored = JSON.parse(fs.readFileSync(path.join(repository,
    'src/godot-game/game/content/config/survivors.json'), 'utf8'));
  assert.equal(authored.walkSpeedUnitsPerSecond, 3, 'DT-03');
});

test('CampHeader_Geometry_MatchesSpec175', async t => {
  const {campHeader, sameHeader} = solo.helpers;
  const draw = family => ({input: {}, controls: headerOf(family)});
  await t.test('both tab path families give the same left-aligned rects', () => {
    const camp = campHeader(draw(campFamily));
    const stash = campHeader(draw(stashFamily));
    assert.deepEqual([camp.family, stash.family], [campFamily, stashFamily]);
    assert.deepEqual(Object.keys(camp.tabs), ['Stash', 'People', 'Food', 'Main']);
    assert.deepEqual([camp.tabs.Stash.left, camp.tabs.Main.right, camp.close.right, camp.close.top],
      [24, 472, 1256, 16]);
    assert.equal(sameHeader(camp, stash), true);
  });
  await t.test('a moved Close camp, overlapping or loose tabs, or a low tab fail', () => {
    const spoil = change => {
      const shown = draw(campFamily);
      change(shown.controls);
      return campHeader(shown);
    };
    assert.equal(spoil(controls => Object.assign(controls[4], {x: 1197.5})), null, 'Close camp ending at 1 254');
    assert.equal(spoil(controls => Object.assign(controls[1], {x: 130})), null, 'two overlapping tabs');
    assert.equal(spoil(controls => Object.assign(controls[1], {x: 150})), null, 'a gap of 10.5 px');
    assert.equal(spoil(controls => controls.forEach((entry, index) => { if (index < 4) entry.x += 4; })), null,
      'the first tab at 28');
    assert.equal(spoil(controls => Object.assign(controls[2], {y: 37})), null, 'a tab top at 20');
    assert.equal(spoil(controls => Object.assign(controls[3], {width: 810, x: 735})), null,
      'the last tab ending 3 px before Close camp');
  });
  await t.test('sameHeader holds within half a pixel', () => {
    const base = campHeader(draw(campFamily));
    const moved = by => {
      const shown = draw(campFamily);
      shown.controls[0].x += by;
      return campHeader(shown);
    };
    assert.equal(sameHeader(base, moved(0.4)), true);
    assert.equal(sameHeader(base, moved(0.6)), false);
    assert.equal(sameHeader(base, null), false);
  });
});

// 07-31 Run 2 F33: the default Stash tab names the preselected stash on the NearbyTarget button, since spec 17.6 on the
// tape of the third panel at (808, 80) and in upper case;
// the Choose a nearby inventory label belongs to nearby-list mode only (07-UI-SPEC "Stash tab", change 4).
test('StashLayout_DefaultTab_NearbyTargetNotChoosePrompt', async t => {
  const {stashLayout} = solo.helpers;
  const stashDraw = (extra = []) => ({input: {campWindow: {Open: true, Tab: 'Stash'}}, controls: [
    ...headerOf(stashFamily), placedAt(stashFamily + 'CarriedStorage/Caption', 'Carried storage', 424, 80, 615, 104),
    ...extra]});
  const target = (text = 'CAMP STASH', left = 808, top = 80) => pressable(stashFamily + 'NearbyTarget',
    text, left, top, left + 274, top + 24);
  await t.test('the default Stash draw is accepted', () => {
    const layout = stashLayout(stashDraw([target()]));
    assert.deepEqual([layout.target.left, layout.target.top, layout.caption.left], [808, 80, 424]);
    assert.notEqual(stashLayout(stashDraw([target('Camp stash')])), null, 'the letter case is part of the style');
  });
  await t.test('a missing, moved or non-stash target fails', () => {
    assert.equal(stashLayout(stashDraw()), null);
    assert.equal(stashLayout(stashDraw([target(undefined, 808, 81)])), null, 'top 81');
    assert.equal(stashLayout(stashDraw([target(undefined, 807, 80)])), null, 'left 807');
    for (const other of ['CORPSE 1', 'SURVIVOR 2', 'LOOT PILE 1', 'STASH', 'CAMP STASH · FOUNDATION.STASH']) {
      assert.equal(stashLayout(stashDraw([target(other)])), null, other);
    }
    const clipped = target();
    clipped.clipped = true;
    assert.equal(stashLayout(stashDraw([clipped])), null, 'a clipped target');
  });
  await t.test('the nearby-list prompt or the Nearby inventories heading fails the default layout', () => {
    for (const text of ['Choose a nearby inventory', 'Nearby inventories']) {
      assert.equal(stashLayout(stashDraw([target(), placedAt(stashFamily + 'Prompt', text, 804, 114, 1244, 152)])),
        null, text);
    }
  });
  await t.test('a clipped or moved caption, or one reaching the third panel, fails', () => {
    const caption = draw => draw.controls.find(entry => entry.text === 'Carried storage');
    const clipped = stashDraw([target()]);
    caption(clipped).clipped = true;
    const wide = stashDraw([target()]);
    Object.assign(caption(wide), {x: (424 + 784) / 2, width: 784 - 424});
    const low = stashDraw([target()]);
    caption(low).y += 4;
    assert.equal(stashLayout(clipped), null);
    assert.equal(stashLayout(wide), null, 'ends at x 784, past the carried panel at 780');
    assert.equal(stashLayout(low), null, 'off the tape row');
  });
});

// 07-31 Run 2 F33 (D-32): the bands and the Stash clamp judge each control's drawn extent, not its full rect.
test('Clamped_DrawnExtent_JudgedNotRect', async t => {
  const {clamped} = solo.helpers;
  const slotLabel = drawn => placedAt(stashFamily + 'equipment_body-armor/Label', 'Body armor', 44, 438, 132, 673,
    drawn === undefined ? {} : {drawn});
  const draw = extra => ({input: {campWindow: {Open: true, Tab: 'Stash'}}, controls: [...headerOf(stashFamily),
    ...extra]});
  await t.test('a slot label whose rect leaves its panel but whose text ends by y 457 is accepted', () => {
    assert.equal(clamped(draw([slotLabel({left: 44, top: 438, right: 132, bottom: 457})])), true);
    assert.equal(clamped(draw([slotLabel(null)])), true, 'a control that draws nothing');
  });
  await t.test('a drawn extent outside the panel still fails', () => {
    assert.equal(clamped(draw([slotLabel({left: 44, top: 600, right: 132, bottom: 645})])), false, 'bottom 645');
    assert.equal(clamped(draw([slotLabel({left: 44, top: 600, right: 132, bottom: 644.5})])), true, 'half a pixel');
    assert.equal(clamped(draw([slotLabel({left: 23, top: 438, right: 132, bottom: 457})])), false, 'left 23');
  });
  await t.test('a control without a drawn field is judged by its full rect', () => {
    assert.equal(clamped(draw([slotLabel()])), false);
  });
  await t.test('bag windows and item menus are judged against the Stash clamp from y 68 to 644', () => {
    const bag = (top, drawn) => placedAt(stashFamily + 'Bag_7/MoveBag', 'Backpack', 400, top, 600, top + 30,
      drawn ? {drawn} : {});
    assert.equal(clamped(draw([bag(68)])), true);
    assert.equal(clamped(draw([bag(60)])), false, 'over the hazard line');
    assert.equal(clamped(draw([bag(60, {left: 400, top: 68, right: 600, bottom: 88})])), true, 'drawn from 68');
    const menu = placedAt(stashFamily + 'ItemMenu/Use', 'Use', 400, 620, 600, 650, {drawn: {left: 400, top: 620,
      right: 600, bottom: 650}});
    assert.equal(clamped(draw([menu])), false, 'an item menu drawn past y 644');
  });
});

test('CampCopy_CatalogRows_Formatted', async t => {
  const rows = new Map(JSON.parse(fs.readFileSync(path.join(repository, 'src/godot-game/game/content/text/en.json'),
    'utf8')).rows.map(row => [row.id, row]));
  await t.test('a plain row equals its TXT-01 text', () => {
    assert.equal(rendered.copy('camp.hint.main'), rows.get('camp.hint.main').text);
    assert.equal(rendered.copy('camp.pending.opening'), rows.get('camp.pending.opening').text);
  });
  await t.test('placeholders take their typed values as FoundationCampCopy formats them', () => {
    assert.equal(rendered.copy('camp.hint.site', {site: 'Left wall 1'}), 'Left wall 1 in reach (E).');
    assert.equal(rendered.copy('camp.site.health', {current: 62.5, maximum: 250}), 'Health 62.5 / 250');
    assert.equal(rendered.copy('camp.site.health', {current: 183.339, maximum: 0.29}), 'Health 183.33 / 0.29');
    assert.equal(rendered.copy('camp.clock.day', {day: 1, stage: 0}), 'Day 1 · Daylight · Stage 0');
    assert.equal(rendered.copy('campaign.clock.night-close', {day: 2, stage: 1}),
      'Day 2 · Night is close · Stage 1');
    assert.equal(rendered.copy('camp.food.stale', {count: 7, food: 'Meat.'}), 'Sale not completed: the stash now has '
      + '7 × Meat. No food or money moved. Check the new quote and press Sell again.');
  });
  await t.test('a plural row picks its form by count', () => {
    assert.deepEqual([0, 1, 5].map(count => rendered.copy('count.items', {count})), ['0 items', '1 item', '5 items']);
    assert.equal(rendered.copy('camp.food.invalid', {count: 10}), 'Enter a whole number from 1 to 10.');
  });
  await t.test('an unknown id, a missing or mistyped value is rejected', () => {
    assert.throws(() => rendered.copy('camp.unknown'), /CAMP_COPY camp\.unknown/);
    assert.throws(() => rendered.copy('camp.hint.site'), /CAMP_COPY camp\.hint\.site/);
    assert.throws(() => rendered.copy('camp.people.recruit', {price: -1}), /CAMP_COPY camp\.people\.recruit/);
    assert.throws(() => rendered.copy('camp.hint.main', {site: 'x'}), /CAMP_COPY camp\.hint\.main/);
  });
});

test('HintFits_FourLineBudget_Judged', async t => {
  const {hintFits, HintBudgetPx} = solo.helpers;
  const main = rendered.copy('camp.hint.main');
  const hint = (text, height, extra = {}) => ({input: {}, controls: [placedAt('Hint', text, 24, 24, 600, 24 + height,
    extra)]});
  const four = 'A/D move · Space jump · E interact · I inventory\n' + main + ' Safe to rest.';
  await t.test('the host and solo line and the guest line fit at 97 px', () => {
    assert.equal(HintBudgetPx, 97);
    assert.equal(hintFits(hint(four, 97), main), true);
    assert.equal(hintFits(hint('A/D move\nConnected\n' + main, 72), main), true);
  });
  await t.test('97.6 px, a clipped hint or an absent text fail', () => {
    assert.equal(hintFits(hint(four, 97.6), main), false);
    assert.equal(hintFits(hint(four, 72, {clipped: true}), main), false);
    assert.equal(hintFits(hint('A/D move\nShared stash in reach. Safe to rest.', 72), main), false);
    assert.equal(hintFits(hint('A/D move\nNot the ' + main, 72), main), false);
    assert.equal(hintFits({input: {}, controls: []}, main), false);
  });
});

const soloRows = ['window', 'people', 'sales', 'sites', 'repairs', 'main', 'night', 'danger', 'buildings',
  'night-inside'].map(name => 'camp.solo.' + name);

test('SoloRenderedDriver_Cases_FollowCatalogOrder', () => {
  const expected = select(loadCatalog(repository), {mode: 'group', value: 'camp.solo'}).selected.map(row => row.id);
  assert.deepEqual(expected, soloRows);
  assert.deepEqual(expected, runGroupIds('camp.solo'));
  assert.deepEqual(Object.keys(solo.cases), expected);
  for (const name of ['open', 'reset', 'close', 'budgetMs']) assert.equal(typeof solo[name], 'function', name);
  assert.equal(solo.reset, rendered.reset);
  assert.equal(solo.close, rendered.close);
});

function loadWith(file, stubs) {
  const loaded = new Module(file, module);
  loaded.filename = file;
  loaded.paths = Module._nodeModulePaths(path.dirname(file));
  const original = loaded.require.bind(loaded);
  loaded.require = id => stubs[id] ?? original(id);
  loaded._compile(fs.readFileSync(file, 'utf8'), file);
  return loaded.exports;
}

function declaredNames(source) {
  const names = new Set();
  const add = text => text.split(',').map(part => part.split(':').pop().split('=')[0].replace(/[{}[\]().]/g, '').trim())
    .filter(Boolean).forEach(name => names.add(name));
  for (const [, name] of source.matchAll(/\b(?:function\s*\*?\s*|(?:const|let|var)\s+)([A-Za-z_$][\w$]*)/g)) names.add(name);
  for (const [, list] of source.matchAll(/\b(?:const|let|var)\s*\{([^}]*)\}\s*=/g)) add(list);
  for (const [, list] of source.matchAll(/\b(?:const|let|var)\s*\[([^\]]*)\]\s*=/g)) add(list);
  for (const [, list] of source.matchAll(/\blet\s+([\w$\s,]+);/g)) add(list);
  for (const [, name] of source.matchAll(/,\s*([A-Za-z_$][\w$]*)\s*=(?![=>])/g)) names.add(name);
  for (const [, list] of source.matchAll(/function\s*[\w$]*\s*\(([^)]*)\)/g)) add(list);
  for (const [, list] of source.matchAll(/\(([^()]*)\)\s*=>/g)) add(list);
  for (const [, name] of source.matchAll(/([A-Za-z_$][\w$]*)\s*=>/g)) names.add(name);
  for (const [, name] of source.matchAll(/catch\s*\(\s*([\w$]+)\s*\)/g)) names.add(name);
  return names;
}

const keywords = new Set(['if', 'for', 'while', 'switch', 'catch', 'function', 'return', 'typeof', 'await', 'async',
  'new', 'super', 'import', 'delete', 'void', 'in', 'of', 'do', 'else', 'try', 'finally', 'throw', 'case']);
const lanRenderedFile = path.join(__dirname, 'camp-lan.cjs');
const lanRendered = () => require(lanRenderedFile);
const renderedDrivers = [soloFile, lanRenderedFile];

test('RenderedDrivers_AllCases_ReferenceDefinedHelpers', async t => {
  const exported = new Set(Object.keys(rendered));
  for (const file of renderedDrivers) {
    const name = path.basename(file);
    const source = stripped(fs.readFileSync(file, 'utf8'));
    await t.test(name + ': every free call names a declared helper', () => {
      const declared = declaredNames(source);
      const called = [...source.matchAll(/(?<![\w$.])([A-Za-z_$][\w$]*)\s*\(/g)].map(match => match[1])
        .filter(entry => !keywords.has(entry));
      assert.deepEqual([...new Set(called)].filter(entry => !declared.has(entry) && !(entry in globalThis)
        && entry !== 'require'), [], name + ' calls undefined helpers');
    });
    await t.test(name + ': every run member and destructured helper is a rendered export', () => {
      const members = [...source.matchAll(/(?<![\w$.])run\.([A-Za-z_$][\w$]*)/g)].map(match => match[1]);
      const list = source.match(/const\s*\{([^}]*)\}\s*=\s*run\s*;/)?.[1] ?? '';
      const unpacked = list.split(',').map(entry => entry.trim()).filter(Boolean);
      assert.deepEqual([...new Set([...members, ...unpacked])].filter(entry => !exported.has(entry)), []);
    });
    await t.test(name + ': every case reaches a rendered export and stops at the first wait', async () => {
      const calls = [];
      const stop = new Error('STUB_WAIT');
      const pure = new Set(['named', 'title', 'within', 'actor', 'own', 'nearby', 'external', 'item', 'motionInterval',
        'settledView', 'copy']);
      const stub = Object.fromEntries([...exported].map(entry => [entry, typeof rendered[entry] !== 'function'
        ? rendered[entry] : (...args) => {
          calls.push(entry);
          return pure.has(entry) ? rendered[entry](...args) : Promise.reject(stop);
        }]));
      const driver = loadWith(file, {'./survivors-rendered.cjs': stub});
      assert(Object.keys(driver.cases).length > 0, name);
      for (const [id, invoke] of Object.entries(driver.cases)) {
        calls.length = 0;
        const state = {peers: [{role: 'solo'}, {role: 'guest-1'}], input: {records: []}};
        await assert.rejects(invoke(state, {}), error => error === stop, id);
        assert(calls.length > 0 && calls.every(entry => exported.has(entry)), id + ' ' + calls.join(','));
      }
    });
  }
});

const operators = ['>>>=', '...', '===', '!==', '**=', '<<=', '>>=', '>>>', '&&=', '||=', '??=', '=>', '==', '!=', '<=',
  '>=', '&&', '||', '??', '?.', '++', '--', '+=', '-=', '*=', '/=', '%=', '&=', '|=', '^=', '**', '<<', '>>'];
const regexAfter = new Set(['return', 'typeof', 'case', 'in', 'of', 'delete', 'void', 'throw', 'new', 'instanceof',
  'do', 'else', 'yield', 'await']);
const closers = new Set([')', ']', '}']);

// 07-29 4R-IN-01: the JavaScript tokens of `text` (name, punct or literal, with the source index). Comments are
// dropped; a string, number or regular expression is one literal; a template literal is "(" its interpolations'
// tokens ")".
function tokenize(text) {
  let at = 0;
  const fail = code => { throw new Error(code + ' ' + at); };
  const regexAllowed = last => !last
    || (last.type === 'name' ? regexAfter.has(last.value) : last.type === 'punct' && !closers.has(last.value));
  const skipQuoted = quote => {
    for (at++; text[at] !== quote; at++) {
      if (at >= text.length || text[at] === '\n') fail('UNTERMINATED_STRING');
      if (text[at] === '\\') at++;
    }
    at++;
  };
  const skipRegex = () => {
    let inClass = false;
    for (at++; inClass || text[at] !== '/'; at++) {
      if (at >= text.length || text[at] === '\n') fail('UNTERMINATED_REGEX');
      if (text[at] === '\\') at++;
      else if (text[at] === '[') inClass = true;
      else if (text[at] === ']') inClass = false;
    }
    at++;
    while (/[a-z]/i.test(text[at] ?? '')) at++;
  };
  const template = tokens => {
    tokens.push({type: 'punct', value: '(', index: at});
    let first = true;
    for (at++; text[at] !== '`';) {
      if (at >= text.length) fail('UNTERMINATED_TEMPLATE');
      if (text[at] === '\\') {
        at += 2;
      } else if (text.startsWith('${', at)) {
        if (!first) tokens.push({type: 'punct', value: ',', index: at});
        first = false;
        at += 2;
        tokens.push(...scan(true));
      } else {
        at++;
      }
    }
    tokens.push({type: 'punct', value: ')', index: at++});
  };
  function scan(interpolation) {
    const tokens = [];
    let depth = 0;
    while (at < text.length) {
      const index = at;
      const char = text[at];
      const rest = text.slice(at, at + 4);
      if (/\s/.test(char)) {
        at++;
      } else if (rest.startsWith('//')) {
        const end = text.indexOf('\n', at);
        at = end < 0 ? text.length : end;
      } else if (rest.startsWith('/*')) {
        const end = text.indexOf('*/', at + 2);
        if (end < 0) fail('UNTERMINATED_COMMENT');
        at = end + 2;
      } else if (char === "'" || char === '"') {
        skipQuoted(char);
        tokens.push({type: 'literal', value: "''", index});
      } else if (char === '`') {
        template(tokens);
      } else if (char === '/' && regexAllowed(tokens.at(-1))) {
        skipRegex();
        tokens.push({type: 'literal', value: "''", index});
      } else if (/[A-Za-z_$]/.test(char)) {
        const name = /^[A-Za-z_$][\w$]*/.exec(text.slice(at))[0];
        at += name.length;
        tokens.push({type: 'name', value: name, index});
      } else if (/\d/.test(char) || (char === '.' && /\d/.test(text[at + 1] ?? ''))) {
        at += /^(?:0[xXbBoO][\da-fA-F_]+|\d[\d_]*\.?[\d_]*(?:[eE][+-]?\d+)?|\.\d[\d_]*(?:[eE][+-]?\d+)?)n?/
          .exec(text.slice(at))[0].length;
        tokens.push({type: 'literal', value: "''", index});
      } else if (interpolation && char === '}' && depth === 0) {
        at++;
        return tokens;
      } else {
        const value = operators.find(entry => rest.startsWith(entry)
          && !(entry === '?.' && /\d/.test(text[at + 2] ?? ''))) ?? char;
        if (value === '{') depth++;
        else if (value === '}') depth--;
        at += value.length;
        tokens.push({type: 'punct', value, index});
      }
    }
    if (interpolation) fail('UNTERMINATED_TEMPLATE');
    return tokens;
  }
  return scan(false);
}

// The tokens of the balanced call that opens at token `open` (its "("): the closing token and the top-level arguments.
function callArguments(tokens, open) {
  const parts = [];
  let depth = 0;
  let from = open + 1;
  for (let index = open; index < tokens.length; index++) {
    const {type, value} = tokens[index];
    if (type !== 'punct') continue;
    if (value === '(' || value === '[' || value === '{') {
      depth++;
    } else if (closers.has(value) && --depth === 0) {
      return {close: index, parts: [...parts, tokens.slice(from, index)]};
    } else if (value === ',' && depth === 1) {
      parts.push(tokens.slice(from, index));
      from = index + 1;
    }
  }
  throw new Error('UNBALANCED_CALL ' + open);
}

const notReads = new Set([...keywords, 'true', 'false', 'null', 'undefined', 'this', 'const', 'let', 'var',
  'instanceof', 'yield', 'class', 'extends', 'break', 'continue', 'default', 'with', 'debugger']);
const blockAfter = new Set(['=>', ')', 'else', 'try', 'finally', 'do']);

// Names read by evidence tokens: every free identifier, which includes spread operands, template interpolations,
// computed keys, shorthand properties, values, ternary branches, callees and arguments, member roots and arrow
// bodies. Property names after "." or "?.", object keys, method names, labels and literals are not reads.
function tokenReads(tokens) {
  const scopes = [];
  const reads = [];
  tokens.forEach((token, at) => {
    const previous = tokens[at - 1]?.value;
    const next = tokens[at + 1];
    const scope = scopes.at(-1);
    const statementStart = previous === undefined || previous === ';' || previous === '{' || previous === '}';
    if (token.type === 'punct') {
      if (token.value === '{') {
        scopes.push(blockAfter.has(previous) || (scope === 'block' && statementStart) ? 'block' : 'object');
      } else if (token.value === '(' || token.value === '[') {
        scopes.push(token.value);
      } else if (closers.has(token.value)) {
        scopes.pop();
      }
      return;
    }
    if (token.type !== 'name' || previous === '.' || previous === '?.') return;
    const member = scope === 'object' && (previous === '{' || previous === ',');
    if (member && next?.value === ':') return;
    if (scope === 'object' && ['{', ',', '*', 'get', 'set', 'async'].includes(previous) && next?.value === '(') return;
    if (member && ['get', 'set', 'async', 'static'].includes(token.value)
      && (next?.type === 'name' || next?.value === '[' || next?.value === '*')) return;
    if (scope === 'block' && statementStart && next?.value === ':') return;
    if (!notReads.has(token.value) && !(token.value in globalThis)) reads.push(token.value);
  });
  return reads;
}

// Names read by an evidence argument's text.
function evidenceReads(text) {
  return tokenReads(tokenize(text));
}

// 07-29 3R-IN-01: only object keys are dropped, so a value read in a ternary consequent is still checked.
test('RenderedDrivers_EvidenceReads_KeepTernaryConsequent', () => {
  const reads = evidenceReads(' {shots, kit: shots > 0 ? kits : null, steps: state.steps, [field]: value}');
  assert.deepEqual([...new Set(reads)].sort(), ['field', 'kits', 'shots', 'state', 'value']);
  assert.deepEqual(evidenceReads(' {first: a ? b : c,\n  second: d}'), ['a', 'b', 'c', 'd']);
});

// Every run.finish of a driver source, and each evidence identifier that its case or the module never declares.
// A case is the top-level function (at a line start) that holds the call; its declarations are read from its tokens
// up to the end of the call, so names declared inside template interpolations count too.
function finishEvidence(raw) {
  const topLevel = declaredNames(stripped(raw).split(/\r?\n/).filter(line => /^(?:const|let|var|function|async)\b/
    .test(line)).join('\n'));
  const tokens = tokenize(raw);
  const value = at => tokens[at]?.value;
  const code = (from, to) => tokens.slice(from, to).map(token => token.type === 'literal' ? '0' : token.value)
    .join(' ');
  const heads = tokens.flatMap((token, at) => {
    const from = value(at - 1) === 'async' ? at - 1 : at;
    const lineStart = tokens[from].index === 0 || raw[tokens[from].index - 1] === '\n';
    return token.type === 'name' && token.value === 'function' && tokens[at + 1]?.type === 'name'
      && value(at + 2) === '(' && lineStart ? [{at: from, name: value(at + 1)}] : [];
  });
  const finishes = tokens.flatMap((token, at) => token.type === 'name' && token.value === 'run' && value(at - 1) !== '.'
    && value(at - 1) !== '?.' && value(at + 1) === '.' && value(at + 2) === 'finish' && value(at + 3) === '('
    ? [at + 3] : []);
  const missing = [];
  for (const open of finishes) {
    const head = heads.filter(entry => entry.at < open).at(-1);
    const {close, parts} = callArguments(tokens, open);
    const declared = new Set([...topLevel, ...declaredNames(code(head.at, close + 1))]);
    for (const entry of parts.slice(1).flatMap(tokenReads)) {
      if (!declared.has(entry)) missing.push(head.name + ':' + entry);
    }
  }
  return {count: finishes.length, missing};
}

// 07-29 2R2-WR-01: a case's run.finish evidence that names an undeclared identifier throws a ReferenceError only
// after the whole rendered case has run, so every evidence identifier must be declared in its case or the module.
test('RenderedDrivers_FinishEvidence_NamesDeclaredValues', async t => {
  for (const file of renderedDrivers) {
    const name = path.basename(file);
    await t.test(name + ': every finish evidence identifier is declared', () => {
      const {count, missing} = finishEvidence(fs.readFileSync(file, 'utf8'));
      assert(count > 0, name + ' has no run.finish');
      assert.deepEqual(missing, [], name + ' finish evidence names undeclared values');
    });
  }
});

// 07-29 4R-IN-01: each form that reads an identifier in finish evidence is checked, so an undeclared `kits` is reported
// in every one; strings, template text, comments, property names, object keys and method names are not reads.
test('RenderedDrivers_FinishEvidence_ReadsEveryForm', async t => {
  const driver = evidence => "'use strict';\nconst run = require('./survivors-rendered.cjs');\n\n"
    + 'async function probeCase(state) {\n  const shot = 1, steps = [];\n'
    + "  return run.finish(state, 'probe', [], 0, " + evidence + ');\n}\n';
  const read = ['probeCase:kits'];
  const rows = [
    ['shorthand', '{shot, kits}', read],
    ['key value', '{count: kits}', read],
    ['computed key', '{[kits]: shot}', read],
    ['computed key value', '{[shot]: kits}', read],
    ['ternary consequent', '{kit: shot > 0 ? kits : null}', read],
    ['ternary alternate', '{kit: shot > 0 ? null : kits}', read],
    ['ternary in a sequence', '{kit: shot ? (steps, kits) : null}', read],
    ['nested object', '{outer: {inner: kits}}', read],
    ['callee', '{n: kits(shot)}', read],
    ['call argument', '{n: Math.max(shot, kits)}', read],
    ['member root', '{n: kits.length}', read],
    ['optional member root', '{n: kits?.length ?? 0}', read],
    ['element key', '{n: steps[kits]}', read],
    ['arrow expression body', '{n: steps.map(step => step + kits)}', read],
    ['arrow block body', '{n: steps.map(step => { const x = step; return x + kits; })}', read],
    ['comparison', '{ok: kits > 0}', read],
    ['typeof operand', "{ok: typeof kits === 'object'}", read],
    ['pictures element', '{shot}, [shot, kits]', read],
    ['spread in an array', '{shot}, [shot, ...kits]', read],
    ['spread in an object', '{shot, ...kits}', read],
    ['spread of a call', '{shot}, [...kits.map(x => x)]', read],
    ['spread argument', '{n: Math.max(...kits)}', read],
    ['template interpolation', '{label: `shot ${kits}`}', read],
    ['nested template', '{label: `a ${`b ${kits}`}`}', read],
    ['template brace in a string', "{label: `a ${'}' + kits}`}", read],
    ['template object', '{label: `a ${({k: kits}).k}`}', read],
    ['string', "{n: 'kits', m: \"kits\"}", []],
    ['template text', '{n: `kits ${shot} kits`}', []],
    ['block comment', '{n: shot /* kits */}', []],
    ['line comment', '{n: shot // kits\n}', []],
    ['regular expression', '{n: /kits/.test(shot)}', []],
    ['property name', '{n: shot.kits, m: shot?.kits}', []],
    ['object key', '{kits: shot, "x": shot}', []],
    ['method name', '{kits() { return shot; }}', []],
    ['arrow parameter', '{n: steps.map(kits => kits)}', []],
    ['template arrow parameter', '{n: `${steps.map(kits => kits)}`}', []]];
  for (const [form, evidence, expected] of rows) {
    await t.test(form, () => {
      const {count, missing} = finishEvidence(driver(evidence));
      assert.equal(count, 1, form);
      assert.deepEqual(missing, expected, form + ': ' + evidence);
    });
  }
});

test('RenderedPictures_UseSettledActionRowWrapper', () => {
  const source = fs.readFileSync(soloFile, 'utf8');
  const lanSource = fs.readFileSync(lanRenderedFile, 'utf8');
  assert.equal(lanSource.match(/run\.picture\(/g), null, 'the LAN driver takes pictures only through the solo shot');
  assert.equal(stripped(lanSource).match(/\bpicture\(/g), null, 'no other LAN picture call');
  assert.match(lanSource, /const \{[^}]*\bshot\b[^}]*\} = solo\.helpers;/);
  assert(lanSource.match(/\bshot\(state, /g).length >= 6, 'LAN images go through the settled wrapper');
  assert.equal(source.match(/run\.picture\(/g).length, 1, 'only the settled wrapper calls run.picture');
  assert.match(source,
    /const shot = [^;]*run\.picture\([^;]*run\.settledView\(draw\)[^;]*actionRowUncovered\(draw\)[^;]*predicate\(row, draw\)/s);
  assert.equal(stripped(source).match(/\bpicture\(/g).length, 1, 'no other picture call');
  assert(source.match(/await shot\(/g).length >= 5, 'the solo images go through the settled wrapper');
  for (const label of ['window-stash', 'window-bag', 'window-people', 'window-food', 'window-main',
    'window-night-warning']) assert(source.includes("'" + label + "'"), label);
});

test('SoloRenderedBudget_SumsSelectedCaseAllowances', async t => {
  const ids = runGroupIds('camp.solo');
  const {caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs} = solo.helpers;
  await t.test('every catalog case has an allowance of at least 120 000 ms', () => {
    assert.deepEqual(ids, soloRows);
    assert.deepEqual(Object.keys(caseAllowanceMs), ids);
    for (const id of ids) assert(caseAllowanceMs[id] >= 120_000, id);
    assert.deepEqual([sessionAllowanceMs, resetAllowanceMs], [120_000, 20_000]);
  });
  await t.test('the budget is the session plus each selected allowance and reset, under 55 minutes', () => {
    assert.equal(solo.budgetMs(ids), sessionAllowanceMs
      + ids.reduce((total, id) => total + caseAllowanceMs[id] + resetAllowanceMs, 0));
    assert(solo.budgetMs(ids) <= 55 * 60_000);
    assert.equal(solo.budgetMs(['camp.solo.window']), 380_000);
    assert.equal(groupLimit(solo, ids), solo.budgetMs(ids) + limitMarginMs);
  });
  await t.test('an unknown or empty selection is rejected', () => {
    assert.throws(() => solo.budgetMs([]), /RENDERED_BUDGET_SELECTION/);
    assert.throws(() => solo.budgetMs(['camp.solo.unknown']), /RENDERED_BUDGET_CASE/);
    assert.throws(() => solo.budgetMs(['camp.headless.clock']), /RENDERED_BUDGET_CASE/);
  });
});

test('CueSpan_WorldTime_ShownOnce', async t => {
  const {cueSpan} = solo.helpers;
  const event = {Id: 41, Kind: 'Nightfall', At: 600_000, Subject: 'survivor-09'};
  const key = 'Nightfall:survivor-09';
  const frame = (elapsed, visible, shown = ['41:Nightfall:survivor-09']) => ({survivors: {World: {Elapsed: elapsed}},
    campWorldCues: {Visible: visible ? [key] : [], Shown: shown}});
  const frames = () => [frame(599_984, false, []), frame(600_000, true), frame(600_016, true), frame(601_984, true),
    frame(602_000, false), frame(602_016, false)];
  await t.test('the frames showing the cue lie in [At, At + 2 000) of world time', () => {
    assert.deepEqual(cueSpan(frames(), 'Nightfall', 'survivor-09', event), {first: 600_000, last: 601_984});
    const draws = frames().map(input => ({input}));
    assert.deepEqual(cueSpan(draws, 'Nightfall', 'survivor-09', event), {first: 600_000, last: 601_984});
  });
  await t.test('a cue before At, at At + 2 000 or never shown fails', () => {
    const early = frames();
    early[0] = frame(599_984, true);
    const late = frames();
    late[4] = frame(602_000, true);
    for (const rows of [early, late, frames().map(row => ({...row, campWorldCues: {Visible: [], Shown: []}}))]) {
      assert.throws(() => cueSpan(rows, 'Nightfall', 'survivor-09', event), /CAMP_PRECONDITION cue span/);
    }
  });
  await t.test('an event listed twice in Shown fails', () => {
    const twice = frames();
    twice[2] = frame(600_016, true, ['41:Nightfall:survivor-09', '41:Nightfall:survivor-09']);
    assert.throws(() => cueSpan(twice, 'Nightfall', 'survivor-09', event), /CAMP_PRECONDITION cue span/);
  });
});

test('EmptyPoint_InsideSurface_AvoidsControls', async t => {
  const {emptyPoint, Surface} = solo.helpers;
  await t.test('the point lies inside the Surface and outside every visible control', () => {
    const controls = [placedAt('CampWindow/CampPanels/CampTab_Stash', 'Stash', 24, 68, 640, 400),
      placedAt('CampWindow/CampPanels/CampContent/Header', 'Header', 640, 68, 1256, 300)];
    const point = emptyPoint({controls}, Surface);
    assert(point.x >= Surface.left && point.x <= Surface.right && point.y >= Surface.top && point.y <= Surface.bottom);
    for (const entry of controls) {
      const inside = Math.abs(point.x - entry.x) <= entry.width / 2 + 0.5
        && Math.abs(point.y - entry.y) <= entry.height / 2 + 0.5;
      assert.equal(inside, false, entry.path);
    }
    // The 16 px grid starts 8 px inside the Surface: x 32, 48, ... 640 (still covered), 656.
    assert.deepEqual(point, {x: 656, y: 316});
  });
  await t.test('a hidden control does not cover a point', () => {
    const hidden = placedAt('CampWindow/CampPanels/Cover', 'Cover', 0, 0, 1280, 720, {visible: false});
    assert.deepEqual(emptyPoint({controls: [hidden]}, Surface), {x: 32, y: 76});
  });
  await t.test('a Surface covered at every grid point throws', () => {
    const cover = placedAt('CampWindow/CampPanels/Cover', 'Cover', 0, 0, 1280, 720);
    assert.throws(() => emptyPoint({controls: [cover]}, Surface), /CAMP_PRECONDITION empty point/);
  });
});

// The rendered LAN driver (07-28 Task 4): a host and one guest (06-CONTEXT D-49), planned four-player variants.
const lanBase = ['purchase', 'sales', 'sites', 'buildings'].map(name => 'camp.lan.' + name);
const lanVariants = lanBase.map(id => id + '.four-player');

test('LanRenderedDriver_CasesAndVariants_FollowCatalogOrder', () => {
  const driver = lanRendered();
  const catalog = loadCatalog(repository);
  assert.deepEqual(select(catalog, {mode: 'group', value: 'camp.lan'}).selected.map(row => row.id), lanBase);
  assert.deepEqual(runGroupIds('camp.lan'), lanBase);
  assert.deepEqual(runGroupIds('camp.lan.four-player'), lanVariants);
  assert.deepEqual(Object.keys(driver.cases), [...lanBase, ...lanVariants]);
  const {rolesFor} = driver.helpers;
  assert.deepEqual(rolesFor(lanBase), ['host', 'guest-1']);
  assert.deepEqual(rolesFor(['camp.lan.sites']), ['host', 'guest-1']);
  assert.deepEqual(rolesFor(lanVariants), ['host', 'guest-1', 'guest-2', 'guest-3']);
  assert.throws(() => rolesFor([lanBase[0], lanVariants[1]]), /four-player/);
  assert.throws(() => rolesFor([]), /four-player/);
  for (const name of ['open', 'reset', 'close', 'budgetMs']) assert.equal(typeof driver[name], 'function', name);
  assert.equal(driver.reset, rendered.reset);
  assert.equal(driver.close, rendered.close);
});

// Repair-13 review repair13R-WR-01: `contested` proves the winner's Accepted request and the loser's unsent stale
// click, so `contest` judges only the money; its outcomes are the ones a rendered contest can reach.
test('Contest_ProvenClicks_JudgesTheMoneyOnly', async t => {
  const {contest} = lanRendered().helpers;
  const base = {winner: 'host', loser: 'guest-1', price: 12, before: {host: 100, 'guest-1': 100},
    after: {host: 88, 'guest-1': 100}};
  await t.test('the winner charged once at the price and the loser uncharged pass', () => {
    assert.deepEqual(contest(base), {winner: 'host', loser: 'guest-1', price: 12});
    assert.deepEqual(contest({...base, price: 0, after: base.before}), {winner: 'host', loser: 'guest-1', price: 0},
      'a sale pays the stash, so no carried total changes');
  });
  const failures = [
    ['a charged loser', {after: {host: 88, 'guest-1': 88}}, /^CAMP_CONTEST loser guest-1 charged 12$/],
    ['a wrong price', {after: {host: 90, 'guest-1': 100}}, /^CAMP_CONTEST winner host charged 10$/],
    ['an uncharged winner', {after: {host: 100, 'guest-1': 100}}, /^CAMP_CONTEST winner host charged 0$/],
  ];
  for (const [name, change, message] of failures) {
    await t.test(name + ' is rejected', () => {
      assert.throws(() => contest({...base, ...change}), error => message.test(error.message));
    });
  }
});

// 07-31 Run 2 F42: with one site in reach the hint of the guest names it, the site that E opens. At left.wall.1 the guest
// has left.tower.1 in reach too. Then E asks, and the hint gives the number of the targets (R21).
test('GuestSiteHint_NearestSiteInReach_Named', async t => {
  const {guestSiteHint} = lanRendered().helpers;
  const {hintFits} = solo.helpers;
  const reach = ['left.tower.1'];
  const hintDraw = (text, Reach = reach, Count = Reach.length) => ({input: {campaign: {Targets: {Count}},
    campWindow: {Open: false, Reach}}, controls: [placedAt('Hint', text, 636,
    36, 926, 72)]});
  const run2 = hintDraw('Move: A / D or arrows.\nM: Map. Esc: Menu.\nTower 1 (left) in reach (E).');
  const seen = {reach, site: 'left.tower.1', title: 'Tower 1 (left)'};
  await t.test('the guest hint names the only site in reach, which E opened, and fits', () => {
    const expected = guestSiteHint(run2, seen);
    assert.equal(expected, 'Tower 1 (left) in reach (E).');
    assert.equal(hintFits(run2, expected), true);
    assert.equal(hintFits(run2, rendered.copy('camp.hint.site', {site: 'Wall 1 (left)'})), false,
      'the Run 2 expectation (the wall) fails');
  });
  await t.test('a hint of another site than the one E opened is rejected', () => {
    assert.throws(() => guestSiteHint(run2, {...seen, site: 'left.wall.1', title: 'Wall 1 (left)'}),
      /CAMP_HINT nearest left\.tower\.1 opened left\.wall\.1/);
    assert.throws(() => guestSiteHint(run2, {...seen, reach: ['left.wall.1', 'left.tower.1']}), /CAMP_HINT/,
      'another nearest site at the press');
  });
  await t.test('a missing reach, opened site or title is rejected', () => {
    assert.throws(() => guestSiteHint({input: {campWindow: {Reach: []}}, controls: []}, seen), /CAMP_HINT/);
    assert.throws(() => guestSiteHint(run2, null), /CAMP_HINT/);
    assert.throws(() => guestSiteHint(run2, {...seen, title: ''}), /CAMP_HINT/);
  });
  const both = ['left.tower.1', 'left.wall.1'];
  const two = hintDraw('Move: A / D or arrows.\nM: Map. Esc: Menu.\n2 things in reach (E).', both);
  const chosen = {reach: both, listed: ['left.wall.1', 'left.tower.1'], site: 'left.wall.1', title: 'Wall 1 (left)'};
  await t.test('beside a second target the hint gives the number of its own draw', () => {
    assert.equal(guestSiteHint(two, chosen), '2 things in reach (E).');
    assert.equal(hintFits(two, guestSiteHint(two, chosen)), true);
    const three = hintDraw('2 things in reach (E).', both, 3);
    assert.equal(hintFits(three, guestSiteHint(three, chosen)), false, 'a wrong number');
    const named = hintDraw('Tower 1 (left) in reach (E).', both);
    assert.equal(hintFits(named, guestSiteHint(named, chosen)), false, 'a hint that hides the choice');
  });
  await t.test('a list without one of the sites, or a number below them, is rejected', () => {
    assert.throws(() => guestSiteHint(two, {...chosen, listed: ['left.wall.1']}), /CAMP_HINT sites .* listed left\.wall\.1 /);
    assert.throws(() => guestSiteHint(two, {...chosen, listed: []}), /CAMP_HINT/, 'E opened no list');
    assert.throws(() => guestSiteHint(two, {...chosen, site: 'left.wall.2'}), /CAMP_HINT/);
    assert.throws(() => guestSiteHint(hintDraw('', both, 1), chosen), /CAMP_HINT 1 targets with 2 sites/);
    assert.throws(() => guestSiteHint({input: {campWindow: {Reach: both}}, controls: []}, chosen), /CAMP_HINT undefined/);
  });
});

// 07-31 Run 2 F40: the guest spawns away from the main building, so the purchase case walks it there (toMain) before
// it judges the guest's main-building hint from that walk's draw on.
test('LanPurchase_GuestWalksToMainBeforeHint', async () => {
  const calls = [], stop = new Error('stop after the hint');
  const row = {snapshot: {SessionId: 's', Participants: [{Ready: true}, {Ready: true}]}, frame: 1,
    survivors: {epoch: 1, control: {}, World: {Elapsed: 1, Actors: Array.from({length: 6}, (_, index) => ({Id: 'a'
      + index}))}, Views: {}}};
  const draw = {drawFrame: 10, input: row, controls: []};
  const stubRun = {...rendered, enter: async () => ({snapshot: row.snapshot}), join: async () => {},
    committed: async () => draw, privacy: () => {}, focus: async (state, peer) => { calls.push('focus ' + peer.role); },
    after: async (peer, predicate, label, minimum) => {
      calls.push('after ' + peer.role + ' ' + minimum);
      const main = rendered.copy('camp.hint.main');
      const reached = {input: {campWindow: {AtMainBuilding: true}}, controls: [placedAt('Hint', 'Move.\n' + main,
        636, 36, 926, 72)]};
      assert.equal(predicate(reached), true, 'the hint at the main building is accepted');
      assert.equal(predicate({...reached, input: {campWindow: {AtMainBuilding: false}}}), false);
      return reached;
    }};
  const soloStub = {...solo, helpers: {...solo.helpers, record: () => () => [],
    toMain: async (state, peer) => { calls.push('toMain ' + peer.role); return {drawFrame: 50}; },
    openCamp: async () => { throw stop; }}};
  const camp7Stub = {helpers: {...require('./camp-headless.cjs').helpers, content: () => ({}),
    recruitPrice: () => 12}};
  const driver = loadWith(lanRenderedFile, {'./survivors-rendered.cjs': stubRun, './camp-solo.cjs': soloStub,
    './camp-headless.cjs': camp7Stub});
  const state = {peers: [{role: 'host'}, {role: 'guest-1'}], input: {records: []}, root: repository};
  await assert.rejects(driver.helpers.purchase(state, 'camp.lan.purchase'), error => error === stop);
  assert.deepEqual(calls, ['focus guest-1', 'toMain guest-1', 'after guest-1 49', 'focus guest-1']);
});

// Spec 17.9: the players are among the starting survivors, so four players leave two people without a player.
test('LanCamp_StartingSurvivors_AreSixForTwoAndForFourPlayers', async t => {
  const {formed, crewSize, publicRow} = lanRendered().helpers;
  const actors = (people, hostiles) => [...Array.from({length: people}, (_, index) => ({Id: 'survivor-0' + index,
    Hostile: false})), ...Array.from({length: hostiles}, (_, index) => ({Id: 'hostile-' + index, Hostile: true}))];
  const row = (players, people, hostiles = 2) => ({snapshot: {SessionId: 's', Participants: Array.from({length:
    players}, () => ({Ready: true}))}, survivors: {World: {Actors: actors(people, hostiles)}}});
  await t.test('a session of two and of four has six people, whatever hostiles stand outside', () => {
    for (const players of [2, 4]) {
      assert.equal(formed(row(players, 6), 's', players), true);
      assert.equal(formed(row(players, 6, 0), 's', players), true);
      assert.equal(formed(row(players, 8, 0), 's', players), false, 'the old eight');
      assert.equal(formed(row(players, 5, 3), 's', players), false, 'a hostile is no survivor');
    }
    assert.equal(formed(row(2, 6), 'other', 2), false);
    assert.equal(formed(row(2, 6), 's', 4), false);
  });
  await t.test('the host sends three workers beside one guest and two beside three guests', () => {
    assert.equal(crewSize(campRules, ['host', 'guest-1']), 3);
    assert.equal(crewSize(campRules, ['host', 'guest-1', 'guest-2', 'guest-3']), 2);
  });
  await t.test('the working places of the buildings are a part of the convergence', () => {
    const {convergence} = headless.helpers;
    const world = places => ({Elapsed: 5, Clock: {}, Outcome: null, Explored: [], Portals: [], Rallies: [], Sites: [],
      Plants: [], Wildlife: [], People: [], Guards: [], CampEvents: [],
      Works: [{Id: 'right.sawmill.1', WorkerLimit: places}]});
    const seen = places => [publicRow({frame: 1, survivors: {World: world(places), Views: {}}})];
    assert.equal(convergence({host: seen(2), 'guest-1': seen(2)}).elapsed, 5);
    assert.throws(() => convergence({host: seen(2), 'guest-1': seen(4)}), /CAMP_CONVERGENCE Works/);
  });
});

// 07-31 Run 2 F37: a click on the already active tab is no transition, so selectTab judges no click there.
test('SelectTab_ActiveTab_NotClickedAgain', async t => {
  const calls = [], stop = new Error('stop after the click');
  const draw = tab => ({drawFrame: 20, drawMicroseconds: 98_571_410, input: {frame: 7, campWindow: {Open: true,
    Tab: tab, Pending: false}}});
  const state = {root: repository};
  const load = shown => loadWith(soloFile, {'./survivors-rendered.cjs': {...rendered, last: () => shown,
    // 07-31 Run 3 F47: every header click first waits out the AU-26 route cooldown after the newest draw.
    after: async (peer, predicate, label) => {
      calls.push('after ' + label);
      return {drawFrame: 21, input: {nowMilliseconds: 98_612}};
    },
    choose: async (state, peer, selector) => {
      calls.push('choose ' + ['Main', 'People'].find(tab => selector({path: 'CampWindow/CampPanels/CampTab_' + tab})));
      return 21;
    },
    committed: async (peer, predicate, label, minimum) => {
      calls.push('committed ' + label + ' ' + minimum);
      if (label.endsWith('already active')) {
        assert.equal(predicate(shown.input), true);
        return shown;
      }
      assert.equal(predicate(draw('Main').input), true);
      assert.equal(predicate(draw('People').input), false);
      throw stop;
    }}});
  await t.test('the active, settled Main tab resolves on its current draw with no click', async () => {
    calls.length = 0;
    const shown = draw('Main');
    assert.equal(await load(shown).helpers.selectTab(state, {role: 'solo'}, 'Main'), shown);
    assert.deepEqual(calls, ['committed camp tab Main already active 19']);
  });
  await t.test('another tab is clicked once and waits for its committed view', async () => {
    calls.length = 0;
    await assert.rejects(load(draw('People')).helpers.selectTab(state, {role: 'solo'}, 'Main'),
      error => error === stop);
    assert.deepEqual(calls, ['after ui.action.confirm cooldown after the newest draw', 'choose Main',
      'committed camp tab Main 21']);
  });
  await t.test('a pending or closed Main tab is clicked again', async () => {
    for (const campWindow of [{Open: true, Tab: 'Main', Pending: true}, {Open: false, Tab: 'Main', Pending: false}]) {
      calls.length = 0;
      const shown = {drawFrame: 20, drawMicroseconds: 98_571_410, input: {frame: 7, campWindow}};
      await assert.rejects(load(shown).helpers.selectTab(state, {role: 'solo'}, 'Main'), error => error === stop);
      assert.equal(calls[1], 'choose Main');
    }
  });
});

// 07-31 Run 2 F35: a span's plays start after the cue history of the row before the span, so a begin the clearing
// played before the wall order is not counted again.
test('PlaysFrom_EarlierHistory_NotCounted', async t => {
  const {allPlays, playsFrom, spanCount} = solo.helpers;
  const begin = /accepted-begin/;
  const rows = [{frame: 10, campCues: ['clear accepted-begin']},
    {frame: 20, campCues: ['clear accepted-begin', 'wall accepted-begin']},
    {frame: 30, campCues: ['clear accepted-begin', 'wall accepted-begin', 'wall work']},
    {frame: 40, campCues: ['clear accepted-begin', 'wall accepted-begin', 'wall work', 'wood-complete']}];
  await t.test('the Run 2 shape: the old span count is 2, the span count is 1', () => {
    assert.equal(allPlays(rows.slice(1)).filter(entry => begin.test(entry)).length, 2, 'the Run 2 miscount');
    assert.equal(spanCount(rows, 20, 30, begin), 1);
    assert.deepEqual(playsFrom(rows, 20, 30), ['wall accepted-begin', 'wall work']);
    assert.equal(spanCount(rows, 20, Infinity, /wood-complete/), 1);
  });
  await t.test('a span from the first row counts the whole session history', () => {
    assert.deepEqual(playsFrom(rows, 0), allPlays(rows));
    assert.equal(spanCount(rows, 10, 10, begin), 1);
  });
  await t.test('a span after every row, or a reversed span, is empty', () => {
    assert.deepEqual(playsFrom(rows, 41), []);
    assert.deepEqual(playsFrom(rows, 30, 20), []);
  });
  await t.test('a sliding 64-play history keeps only the new plays', () => {
    const old = Array.from({length: 64}, (_, index) => 'cue ' + index);
    const slid = [...old.slice(1), 'wall accepted-begin'];
    assert.deepEqual(playsFrom([{frame: 1, campCues: old}, {frame: 2, campCues: slid}], 2), ['wall accepted-begin']);
  });
});

const standRow = (meX, defenses, extra = {}) => ({campWindow: {AtMainBuilding: true},
  survivors: {control: 'me', World: {Actors: [{Id: 'me', X: meX}, {Id: 'fixture.camp.ranged', X: 6000, Hostile: true},
    {Id: 'survivor-01', X: -9000}, ...(extra.actors ?? [])], Corpses: [], Defenses: defenses}}});

// 07-31 Run 2 F39: a hostile arrow stops at the first living defense on its line, so the aimed arrows need the
// player on the stand-in's side of the main building.
test('DangerStand_DefenseBetween_Rejected', async t => {
  const {dangerStand, defenseBetween} = solo.helpers;
  const main = [{Id: 'main', X: 0, Living: true}];
  await t.test('the Run 2 stand west of the main building is rejected', () => {
    assert.equal(dangerStand(standRow(-3968, main)), false);
    assert.equal(dangerStand(standRow(-3968, [])), true, 'only the main building blocked it');
  });
  await t.test('a stand east of the main building contact band is accepted', () => {
    assert.equal(dangerStand(standRow(1000, main)), true);
  });
  await t.test('the 250-subunit contact band edges', () => {
    const row = standRow(0, main);
    assert.equal(defenseBetween(row, 6000, 250), false, 'band edge excluded');
    assert.equal(defenseBetween(row, 6000, 249), true, 'inside the band');
    assert.equal(defenseBetween(row, -6000, -249), true, 'either direction');
  });
  await t.test('a fallen defense or a defense beyond both ends does not block', () => {
    assert.equal(defenseBetween(standRow(0, [{Id: 'main', X: 0, Living: false}]), 6000, -3968), false);
    assert.equal(defenseBetween(standRow(0, [{Id: 'right.wall.1', X: 25000, Living: true}]), 6000, -3968), false);
    assert.equal(defenseBetween({survivors: {World: {}}}, 6000, -3968), false, 'no Defenses list');
  });
  await t.test('a nearer survivor or a stand away from the main building is rejected', () => {
    assert.equal(dangerStand(standRow(1000, main, {actors: [{Id: 'survivor-02', X: 5000}]})), false);
    assert.equal(dangerStand({...standRow(1000, main), campWindow: {AtMainBuilding: false}}), false);
  });
});

// 07-31 Run 2 F36: the extra repair arrow is fired only while the workers still walk to the open repair.
// repair-6 review repair6R-CR-01: the game marks assigned workers Repairing while they still walk, so only the site's
// present-worker count decides.
test('RepairWalking_OpenUnworkedRepair_Only', async t => {
  const {repairWalking} = solo.helpers;
  const walkers = ['survivor-02', 'survivor-03', 'survivor-04'].map(Id => ({Id, Activity: 'Repairing',
    TargetId: 'right.wall.1'}));
  const row = (site, people = []) => ({survivors: {World: {Sites: [{Id: 'right.wall.1', X: 20_530, ...site}],
    People: people, Actors: []}}});
  await t.test('the Run 2 shape: Order Repair, Workers 0, three Repairing survivors walking', () => {
    assert.equal(repairWalking(row({Order: 'Repair', Workers: 0}, walkers), 'right.wall.1'), true);
    assert.equal(repairWalking(row({Order: 'Repair', Workers: 0}), 'right.wall.1'), true, 'nobody assigned yet');
  });
  await t.test('present workers, no open repair or no such site', () => {
    assert.equal(repairWalking(row({Order: 'Repair', Workers: 3}, walkers), 'right.wall.1'), false, 'Run 2 frame 6409');
    assert.equal(repairWalking(row({Order: 'Repair', Workers: 1}), 'right.wall.1'), false, 'one worker on it');
    assert.equal(repairWalking(row({Order: null, Workers: 0}), 'right.wall.1'), false, 'no open repair');
    assert.equal(repairWalking(row({Order: 'Repair', Workers: 0}), 'left.wall.1'), false, 'no such site');
  });
  await t.test('the guard is judged again on the row the clear-line wait settles on', async () => {
    const calls = [];
    const load = settled => loadWith(soloFile, {
      './survivors-rendered.cjs': {...rendered, fixture: async (state, peer, request) => { calls.push(request.action); },
        last: () => ({drawFrame: 100, input: settled}),
        committed: async () => ({drawFrame: 101, input: {...settled, runAction: {status: 'Accepted'}}})},
      './camp-headless.cjs': {helpers: {...require('./camp-headless.cjs').helpers,
        waitCamp: async (state, peer, predicate, label) => {
          calls.push('wait ' + label);
          if (label.startsWith('nobody between')) return settled;
          throw new Error('stop at ' + label);
        }}}});
    const guard = {holds: shown => load(null).helpers.repairWalking(shown, 'right.wall.1'),
      label: 'the repair of right.wall.1 is already worked before the extra arrow'};
    const state = {root: repository};
    await assert.rejects(load(row({Order: 'Repair', Workers: 3, Health: 228}, walkers)).helpers.structureAttack(state,
      {role: 'solo'}, 'right.wall.1', 1, guard), /CAMP_PRECONDITION the repair of right\.wall\.1 is already worked/);
    assert.deepEqual(calls, ['wait nobody between the stand-in and right.wall.1'], 'no arrow once workers arrived');
    calls.length = 0;
    await assert.rejects(load(row({Order: 'Repair', Workers: 0, Health: 228}, walkers)).helpers.structureAttack(state,
      {role: 'solo'}, 'right.wall.1', 1, guard), /stop at arrow impact/);
    assert.deepEqual(calls, ['wait nobody between the stand-in and right.wall.1', 'fixture-structure-attack',
      'wait arrow impact on right.wall.1'], 'the arrow while the workers still walk');
  });
});

// D-36 (07-31 Run 2 F38, Pitfall 4): a step longer than 1 000 ms is issued only while every ordinary survivor rests
// at the fire, so a far step never carries a walking survivor in one direction for its whole length.
test('NightSteps_FarStepWhileSurvivorWalks_Rejected', async t => {
  const {stepAllowed, atRest, restStepTo, RestlessStepMs, NightLead} = solo.helpers;
  const person = (Id, Activity, AtMainBuilding, X, Movement, extra = {}) => ({person: {Id, Role: 'unassigned',
    Activity, AtMainBuilding, ...extra}, actor: {Id, X, Movement}});
  const rowOf = (Elapsed, entries) => ({survivors: {control: 'survivor-01', World: {Elapsed,
    People: entries.map(entry => entry.person), Actors: entries.map(entry => entry.actor)}}});
  const player = person('survivor-01', 'Idle', true, -3935, 'walk', {ControllerSlot: 1});
  const resting = [player, person('survivor-02', 'Idle', true, -3995, 'idle'),
    person('survivor-03', 'Idle', true, -3995, 'idle')];
  // Run 2 frame 7438: the hunter walks to its carcass; frame 7446 (the repro): idle at -99 000, out of hunting range.
  const walking = [player, person('survivor-02', 'Hunting', false, 32_317, 'walk'),
    person('survivor-03', 'Idle', true, -3995, 'idle')];
  const stranded = [player, person('survivor-02', 'Idle', false, -99_000, 'idle'),
    person('survivor-03', 'Idle', true, -3995, 'idle')];
  await t.test('the near step bound is 07-27 NearStepMs', () => {
    assert.equal(RestlessStepMs, require('./camp-headless.cjs').NearStepMs);
  });
  await t.test('a far step is allowed only while every ordinary survivor rests at the fire', () => {
    assert.equal(atRest(rowOf(0, resting)), true, 'the walking player is not an ordinary survivor');
    assert.equal(stepAllowed(rowOf(0, resting), 180_000), true);
    assert.throws(() => stepAllowed(rowOf(0, walking), 180_000), /STEP_BOUNDS far step 180000 while survivor-02 is Hunting/);
    assert.throws(() => stepAllowed(rowOf(0, walking), 1001), /STEP_BOUNDS far step 1001/);
    assert.throws(() => stepAllowed(rowOf(0, stranded), 180_000), /survivor-02 is Idle \(idle, at the main building false\)/);
    const resting2 = resting.map(entry => entry.person.Id === 'survivor-02'
      ? {...entry, actor: {...entry.actor, Movement: 'walk'}} : entry);
    assert.throws(() => stepAllowed(rowOf(0, resting2), 180_000), /survivor-02 is Idle \(walk/, 'Idle but walking');
    assert.equal(stepAllowed(rowOf(0, walking), 1000), true, 'a near step around activity');
  });
  const drive = (entriesAt, ends) => {
    const sizes = [];
    let elapsed = 3000;
    const driver = loadWith(soloFile, {'./camp-headless.cjs': {helpers: {...require('./camp-headless.cjs').helpers,
      sample: async () => rowOf(elapsed, entriesAt(elapsed)),
      step: async (state, peer, size) => { sizes.push(size); elapsed += size; }}}});
    return {sizes, run: (target, edges, options) => driver.helpers.restStepTo({}, {role: 'solo'}, target, edges, options),
      ends};
  };
  await t.test('before the job: far steps to NightLead before nightfall while everyone rests', async () => {
    const ends = 600_000, {sizes, run} = drive(() => resting, ends);
    await run(ends - NightLead.ms, [ends], {});
    assert.deepEqual(sizes, [180_000, 180_000, 180_000, 32_000]);
  });
  await t.test('a far step while a survivor walks is rejected before any step is issued', async () => {
    const {sizes, run} = drive(() => walking, 600_000);
    await assert.rejects(run(575_000, [600_000], {}), /STEP_BOUNDS far step/);
    assert.deepEqual(sizes, []);
  });
  await t.test('after the job: only steps of at most 1 000 ms are issued while the hunter walks', async () => {
    const {sizes, run} = drive(elapsed => elapsed < 5000 ? resting : walking, 600_000);
    await run(23_000, [24_000], {window: 60_000, far: RestlessStepMs});
    assert.equal(sizes.length, 20);
    assert(sizes.every(size => size <= RestlessStepMs));
  });
  await t.test('the job lead lies inside the hunter first trip beyond the refuge (Run 2: 7 s; 32 s extrapolated)', () => {
    assert(NightLead.min <= NightLead.ms && NightLead.ms === NightLead.max);
    assert(NightLead.min - 1000 > 15_500, 'the kill (about 15.5 s after the job) comes before the last frame');
    assert(NightLead.max < 32_000, 'nightfall before the extrapolated return inside the refuge');
  });
});

// 07-31 Run 2 F34: the bag drag waits on the workspace between its steps.
test('DragItem_WaitsForPressAndBegunDrag', async t => {
  const {dragPressed, dragShown} = solo.helpers;
  const press = (Sequence, Branch) => ({input: {survivors: {ItemPress: {Sequence, Branch}}}});
  await t.test('only a new press on the drag branch counts', () => {
    assert.equal(dragPressed(press(4, 'drag'), 3), true);
    assert.equal(dragPressed(press(3, 'drag'), 3), false, 'an earlier press');
    assert.equal(dragPressed(press(4, 'quick'), 3), false, 'another branch');
    assert.equal(dragPressed({input: {survivors: {}}}, 3), false, 'no press');
  });
  await t.test('only a visible placement preview shows a begun drag', () => {
    const preview = visible => ({controls: [{path: 'InventoryWorkspace/PlacementPreview', visible}]});
    assert.equal(dragShown(preview(true)), true);
    assert.equal(dragShown(preview(false)), false);
    assert.equal(dragShown({controls: [{path: 'InventoryWorkspace/Other', visible: true}]}), false);
  });
  await t.test('press, drag press, threshold, preview, destination, release in order', async () => {
    const calls = [];
    const stubRun = {...rendered, last: () => ({drawFrame: 30}), pressMark: () => 3,
      explainPress: async (peer, mark, waiting) => { calls.push('explain ' + mark); return waiting; },
      pointer: async (state, peer, point, button, pressed) => {
        calls.push('pointer ' + point.x + ',' + point.y + (button ? ' ' + button + ' ' + pressed : ''));
      },
      after: async (peer, predicate, label, minimum) => {
        calls.push('after ' + label + ' ' + minimum);
        if (label.includes('drag branch')) {
          assert.equal(predicate(press(4, 'drag')), true);
          assert.equal(predicate(press(4, 'quick')), false);
          return {drawFrame: 31};
        }
        if (label.includes('placement preview')) {
          assert.equal(predicate({controls: []}), false);
          return {drawFrame: 33};
        }
        return {drawFrame: 34};
      }};
    const driver = loadWith(soloFile, {'./survivors-rendered.cjs': stubRun});
    await driver.helpers.dragItem({}, {role: 'solo'}, {x: 100, y: 200}, {x: 300, y: 400});
    assert.deepEqual(calls, ['after no pending workspace request before the item press undefined',
      'pointer 100,200 left true', 'after the item press on the drag branch 30', 'explain 3',
      'pointer 108,200', 'after the placement preview of the begun drag 31', 'pointer 300,400',
      'after drawn at the drag destination 33', 'pointer 300,400 left false']);
  });
});

// 07-31 Run 2 F41: Max is disabled at the stock, so a peer the clamp set there is not clicked.
test('SelectMax_AtStock_NotClicked', async t => {
  const food = 'IT-10';
  const row = (quantity, stock, chosen = food) => ({campWindow: {Food: chosen, Quantity: quantity},
    survivors: {Views: {camp: {Header: {Foods: [{DefinitionId: food, Stock: stock}]}}}}});
  const {atMax} = lanRendered().helpers;
  await t.test('the quantity equal to the stock is at Max', () => {
    assert.equal(atMax(row(7, 7), food), true, 'the Run 2 clamped guest');
    assert.equal(atMax(row(6, 7), food), false);
    assert.equal(atMax(row(7, 7, 'IT-08'), food), false, 'another food selected');
    assert.equal(atMax(row(0, 0), food), false, 'no stock');
    assert.equal(atMax({campWindow: null}, food), false);
  });
  // repair-6 review repair6R-WR-01 (07-UI-SPEC: + and Max are disabled at the current stock).
  const controls = (increase, max) => [
    {path: 'CampWindow/CampPanels/CampContent/QuantityIncrease', visible: true, disabled: increase},
    {path: 'CampWindow/CampPanels/CampContent/QuantityMax', visible: true, disabled: max}];
  await t.test('+ and Max must both be visible and disabled', () => {
    const {stockDisabled} = lanRendered().helpers;
    assert.equal(stockDisabled({controls: controls(true, true)}), true);
    assert.equal(stockDisabled({controls: controls(true, false)}), false, 'Max enabled at the stock');
    assert.equal(stockDisabled({controls: controls(false, true)}), false, '+ enabled at the stock');
    assert.equal(stockDisabled({controls: controls(true, true).map(entry => ({...entry, visible: false}))}), false,
      'hidden controls');
    assert.equal(stockDisabled({controls: controls(true, true).slice(1)}), false, 'no + drawn');
    assert.equal(stockDisabled({}), false, 'no controls');
  });
  const select = async shown => {
    const calls = [];
    const stubRun = {...rendered, last: () => ({drawFrame: 40, input: shown}),
      after: async (peer, predicate, label, minimum) => {
        calls.push('after ' + label + ' ' + minimum);
        assert.equal(predicate({input: row(7, 7), controls: controls(true, true)}), true);
        assert.equal(predicate({input: row(7, 7), controls: controls(true, false)}), false, 'Max enabled');
        assert.equal(predicate({input: row(7, 7), controls: controls(false, true)}), false, '+ enabled');
        assert.equal(predicate({input: row(3, 7), controls: controls(true, true)}), false, 'below the stock');
        return {drawFrame: 41, input: row(7, 7)};
      }};
    const soloStub = {...solo, helpers: {...solo.helpers,
      activate: async (state, peer, target) => { calls.push('activate ' + target.split('/').pop()); }}};
    const driver = loadWith(lanRenderedFile, {'./survivors-rendered.cjs': stubRun, './camp-solo.cjs': soloStub});
    await driver.helpers.selectMax({}, {role: 'guest-1'}, food);
    return calls;
  };
  const judged = 'after guest-1 quantity at the stock with + and Max disabled 39';
  await t.test('a peer at the stock waits without a click on a draw with + and Max disabled', async () => {
    assert.deepEqual(await select(row(7, 7)), [judged]);
  });
  await t.test('a peer below the stock clicks Max once, then the same disabled rule is judged', async () => {
    assert.deepEqual(await select(row(3, 7)), ['activate QuantityMax', judged]);
  });
});

test('CampPrivacy_PrivateFields_Rejected', async t => {
  const {campPrivacy} = lanRendered().helpers;
  const row = (world, camp, epoch = 3) => ({frame: 1, survivors: {epoch, World: world, Views: camp ? {camp} : {}}});
  const world = (extra = {}) => ({Elapsed: 1, Sites: [{Id: 'left.wall.1', Health: 250}], Actors: [{Id: 'survivor-01',
    Equipment: [{Slot: 'backpack', DefinitionId: 'IT-23'}]}], ...extra});
  await t.test('a public world without private members and the frame\'s own camp view pass', () => {
    assert.equal(campPrivacy([row(world(), {Epoch: 3, Header: {StashMoney: 400, Foods: []}}), row(world(), null)]), 2);
    assert.equal(campPrivacy([{input: row(world(), {Epoch: 3, Header: {}})}]), 1);
  });
  for (const field of ['Stamp', 'StashMoney', 'Foods', 'ItemId', 'Quick']) {
    await t.test('a public ' + field + ' is rejected', () => {
      const leaked = world();
      leaked.Actors[0].Equipment[0][field] = 1;
      assert.throws(() => campPrivacy([row(leaked, null)]), new RegExp('CAMP_PRIVACY ' + field));
    });
  }
  await t.test('a camp view of another epoch is rejected', () => {
    assert.throws(() => campPrivacy([row(world(), {Epoch: 2, Header: {}})]), /CAMP_PRIVACY camp/);
  });
});

test('LanRenderedBudget_SumsSelectedCaseAllowances', async t => {
  const driver = lanRendered();
  const {caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs} = driver.helpers;
  await t.test('every case has its allowance', () => {
    assert.deepEqual(Object.keys(caseAllowanceMs), [...lanBase, ...lanVariants]);
    assert.deepEqual([sessionAllowanceMs, resetAllowanceMs], [180_000, 30_000]);
    for (const id of lanBase) assert(caseAllowanceMs[id] >= 360_000, id);
    for (const id of lanVariants) assert.equal(caseAllowanceMs[id], 480_000, id);
  });
  await t.test('each selection sums its allowances and resets under 60 minutes', () => {
    for (const ids of [lanBase, lanVariants, [lanBase[1]]]) {
      const budget = driver.budgetMs(ids);
      assert.equal(budget, sessionAllowanceMs + ids.reduce((total, id) => total + caseAllowanceMs[id]
        + resetAllowanceMs, 0));
      assert(budget <= maximumBudgetMs, ids.join());
      assert.equal(groupLimit(driver, ids), budget + limitMarginMs);
    }
  });
  await t.test('an unknown or empty selection is rejected', () => {
    assert.throws(() => driver.budgetMs([]), /RENDERED_BUDGET_SELECTION/);
    assert.throws(() => driver.budgetMs(['camp.solo.window']), /RENDERED_BUDGET_CASE/);
    assert.throws(() => driver.budgetMs(['camp.lan.unknown']), /RENDERED_BUDGET_CASE/);
  });
});

// 07-29 1E-WR-03: stopping the recorder clears a stream error, so a later case never rethrows an earlier failure.
test('CampDrivers_StopRecording_ClearsTheStreamError', () => {
  const {stopRecording} = solo.helpers;
  const state = {pulling: null, streams: [], streamError: new Error('FRAME_SPAN_GAP from an earlier case')};
  stopRecording(state);
  assert.equal(state.streamError, null);
});

// 07-31 Run 3 F45: the berries went to container 1 (own.1) and the equipped bag 43 (own.3) stayed empty, so the
// open bag window gets the berries by a drag onto its first cell before its item is right-clicked.
test('FillBag_EmptyEquippedBag_GetsTheCarriedItem', async t => {
  const {bagRows} = solo.helpers;
  const views = bagItems => ({survivors: {Views: {'own.1': {Header: {ContainerId: 1}, Rows: bagItems.length ? []
    : [{Id: 51, DefinitionId: 'IT-08', Quantity: 10}]}, 'own.3': {Header: {ContainerId: 43}, Rows: bagItems},
  own: {Header: {ContainerId: null}, Rows: [{Id: 43, DefinitionId: 'IT-23'}]}}}});
  const run3 = views([]), filled = views([{Id: 51, DefinitionId: 'IT-08', Quantity: 10}]);
  // Run 3 draw 153: the carried berries and the open bag window's cell board.
  const controls = [placedAt('InventoryWorkspace/InventoryPanels/CarriedStorage/Rows/ItemCells/Item_51', '', 360, 189,
    392, 221), placedAt('InventoryWorkspace/InventoryPanels/Bag_43/BagStorage/Rows/ItemCells', '', 348, 296, 644, 424)];
  await t.test('the Run 3 views: the bag has no row, container 1 holds the berries', () => {
    assert.deepEqual(bagRows(run3, 43), []);
    assert.deepEqual(bagRows(filled, 43).map(entry => entry.Id), [51]);
    assert.deepEqual(bagRows({survivors: {Views: {}}}, 43), [], 'no bag view');
  });
  const drive = opened => {
    const calls = [];
    const stubRun = {...rendered, last: () => ({drawFrame: 160, controls}), pressMark: () => 3,
      control: async (peer, selector) => {
        const matches = controls.filter(selector);
        assert.equal(matches.length, 1);
        return matches[0];
      },
      explainPress: async (peer, mark, waiting) => waiting,
      pointer: async (state, peer, point, button, pressed) => {
        calls.push('pointer ' + point.x + ',' + point.y + (button ? ' ' + button + ' ' + pressed : ''));
      },
      after: async (peer, predicate, label) => {
        if (label.includes('drag branch')) return {drawFrame: 161};
        return {drawFrame: 162, controls: []};
      },
      committed: async (peer, predicate, label, minimum) => {
        calls.push('committed ' + label + ' ' + minimum);
        assert.equal(predicate(run3), false, 'the Run 3 empty bag');
        assert.equal(predicate(filled), true);
        return {drawFrame: 170, input: filled};
      }};
    const driver = loadWith(soloFile, {'./survivors-rendered.cjs': stubRun});
    return {calls, fill: () => driver.helpers.fillBag({}, {role: 'solo'}, 43, 51, opened)};
  };
  await t.test('an empty bag: the berries are dragged onto its first cell, then its row is awaited', async () => {
    const {calls, fill} = drive({drawFrame: 155, input: run3});
    const shown = await fill();
    assert.deepEqual(bagRows(shown.input, 43).map(entry => entry.Id), [51]);
    assert.deepEqual(calls, ['pointer 376,205 left true', 'pointer 368,205', 'pointer 364,312',
      'pointer 364,312 left false', 'committed item 51 dragged into bag 43 155']);
  });
  await t.test('a bag with contents is not touched', async () => {
    const opened = {drawFrame: 155, input: filled};
    const {calls, fill} = drive(opened);
    assert.equal(await fill(), opened);
    assert.deepEqual(calls, []);
  });
});

// 07-31 Run 3 F46: in draw-people-header-2 the controlled row Survivor_survivor-01 lay at y 1 044 (drawn null), below
// the 720 px client; Tab focus scrolls the list until it is wholly drawn, and its drawn centre is clicked. The recorded
// draws are older than the job list of spec 17.9; their rows have the paths of today.
test('SelectRow_RowBelowTheList_ScrolledIntoViewFirst', async t => {
  const {wholeDrawn} = solo.helpers;
  const rows = campContentPath => 'CampWindow/CampPanels/CampContent/JobPeople/PeopleRows/' + campContentPath;
  const row = (id, top, drawn, focused = false) => placedAt(rows('Survivor_' + id), '', 40, top, 488, top + 64,
    {drawn, focused, interactive: true});
  const whole = top => ({left: 40, top, right: 488, bottom: top + 64});
  const tab = focused => placedAt('CampWindow/CampPanels/CampTab_People', 'People', 780, 116, 880, 156,
    {focused, interactive: true});
  const recruit = focused => placedAt('CampWindow/CampPanels/CampContent/RecruitButton', 'Recruit', 40, 168, 300,
    200, {focused, interactive: true});
  // Run 3 was recorded before spec 17.6 moved the frame. This test judges only drawn extents and focus, not the frame,
  // so the recorded rects stay. The Run 3 shape: survivor-02 wholly drawn at 316, survivor-06 cut at 624, survivor-01 at 1 012-1 076, not drawn.
  const run3 = {drawFrame: 40, controls: [tab(true), recruit(false), row('survivor-02', 316, whole(316)),
    row('survivor-06', 588, {left: 40, top: 588, right: 488, bottom: 624}), row('survivor-01', 1012, null)]};
  await t.test('only a row whose drawn extent is its whole rect counts as in view', () => {
    const [, , second, sixth, controlled] = run3.controls;
    assert.equal(wholeDrawn(second), true);
    assert.equal(wholeDrawn(sixth), false, 'cut by the list');
    assert.equal(wholeDrawn(controlled), false, 'the Run 3 controlled row');
    assert.equal(wholeDrawn(undefined), false);
  });
  const sequence = [
    {drawFrame: 41, controls: [tab(false), recruit(true), ...run3.controls.slice(2)]},
    {drawFrame: 42, controls: [tab(false), recruit(false), row('survivor-02', 316, whole(316), true),
      ...run3.controls.slice(3)]},
    {drawFrame: 43, controls: [tab(false), recruit(false), row('survivor-02', 316, whole(316)),
      row('survivor-01', 1012, null, true)]},
    {drawFrame: 44, controls: [tab(false), recruit(false), row('survivor-01', 560, whole(560), true)]}];
  // `stream`: the stub waits like run.after on the game's draw stream, taking the first draw past `minimum` that the
  // predicate accepts, instead of requiring each listed draw to be accepted.
  const drive = (first, draws, {stream = false} = {}) => {
    const calls = [];
    let index = 0;
    const stubRun = {...rendered, last: () => first,
      tap: async (state, peer, code) => { calls.push('tap ' + code); },
      press: async (state, peer, code, pressed) => { calls.push((pressed ? 'down ' : 'up ') + code); },
      after: async (peer, predicate, label, minimum) => {
        calls.push('after ' + label.split(' ').slice(0, 3).join(' ') + ' ' + minimum);
        if (stream) {
          while (index < draws.length) {
            const next = draws[index++];
            if (next.drawFrame > minimum && predicate(next)) return next;
          }
          assert.fail('RENDERED_DEADLINE no more draws for ' + label);
        }
        const next = draws[index++];
        assert(next, 'no more draws for ' + label);
        assert.equal(predicate(next), true, label);
        return next;
      },
      click: async (state, peer, point) => { calls.push('click ' + point.x + ',' + point.y); return 50; },
      committed: async (peer, predicate, label, minimum) => {
        calls.push('committed ' + label + ' ' + minimum);
        assert.equal(predicate({campWindow: {Selected: label.split(' ').at(-1)}}), true);
        assert.equal(predicate({campWindow: {Selected: 'survivor-99'}}), false);
        return {drawFrame: 51};
      }};
    const driver = loadWith(soloFile, {'./survivors-rendered.cjs': stubRun});
    return {calls, select: id => driver.helpers.selectRow({}, {role: 'solo'}, id),
      cycle: () => driver.helpers.tabCycle({}, {role: 'solo'})};
  };
  await t.test('the Run 3 controlled row is tabbed into view, then clicked at its drawn centre', async () => {
    const {calls, select} = drive(run3, sequence);
    await select('survivor-01');
    assert.deepEqual(calls, ['tap 9', 'after Tab moves the 40', 'tap 9', 'after Tab moves the 41', 'tap 9',
      'after Tab moves the 42',
      'after CampWindow/CampPanels/CampContent/JobPeople/PeopleRows/Survivor_survivor-01 focused and 42',
      'click 264,592', 'committed the people list selects survivor-01 50']);
  });
  await t.test('a wholly drawn row is clicked without any Tab', async () => {
    const {calls, select} = drive(run3, []);
    await select('survivor-02');
    assert.deepEqual(calls, ['click 264,348', 'committed the people list selects survivor-02 50']);
  });
  await t.test('without a focused camp control the scroll fails before any key', async () => {
    const unfocused = {drawFrame: 40, controls: [tab(false), ...run3.controls.slice(1)]};
    const {calls, select} = drive(unfocused, []);
    await assert.rejects(select('survivor-01'), /CAMP_PRECONDITION a focused camp control/);
    assert.deepEqual(calls, []);
  });
  // Repair-9 IN-01: the press limit is the number of focus stops in the draw, and a closed cycle fails at once.
  await t.test('the Tab limit is the count of visible interactive controls', () => {
    const {focusLimit} = solo.helpers;
    assert.equal(focusLimit(run3), 5, 'People, Recruit and three rows');
    const label = placedAt('CampWindow/CampPanels/CampContent/JobPeopleHeading', 'Ada', 520, 168, 900, 204);
    const hidden = {...row('survivor-07', 1076, null), visible: false};
    assert.equal(focusLimit({...run3, controls: [...run3.controls, label, hidden]}), 5, 'labels and hidden rows');
    const full = Array.from({length: 100}, (unused, index) => row('survivor-' + index, 300 + index * 64, null));
    assert.equal(focusLimit({controls: [tab(true), recruit(false), ...full]}), 102, 'a long list');
  });
  await t.test('a Tab that brings the focus back without the row fails', async () => {
    const back = [{drawFrame: 41, controls: [tab(false), recruit(true), ...run3.controls.slice(2)]},
      {drawFrame: 42, controls: [tab(true), recruit(false), ...run3.controls.slice(2)]}];
    const {calls, select} = drive(run3, back);
    await assert.rejects(select('survivor-01'),
      /Survivor_survivor-01 not in the Tab cycle \(focus back on CampWindow\/CampPanels\/CampTab_People\)/);
    assert.deepEqual(calls.filter(call => call === 'tap 9'), ['tap 9', 'tap 9']);
  });
  await t.test('the limit stops the walk after one press per focus stop', async () => {
    const walk = Array.from({length: 5}, (unused, index) => ({drawFrame: 41 + index,
      controls: [placedAt('Other/Stop' + index, '', 0, 0, 10, 10, {focused: true, interactive: true})]}));
    const {calls, select} = drive(run3, walk);
    await assert.rejects(select('survivor-01'), /never focused within 5 Tab presses/);
    assert.equal(calls.filter(call => call === 'tap 9').length, 5);
  });
  await t.test('a focus move that does not move the focus is not accepted', async () => {
    const {calls, select} = drive(run3, [run3]);
    await assert.rejects(select('survivor-01'), /Tab moves the camp focus/);
    assert.deepEqual(calls.slice(0, 1), ['tap 9']);
  });
  // 07-31 Run 5 F55, D-38: the walk to survivor-06 started on the last control of the window; Tab past it now wraps to
  // the first camp tab, and the HUD's disabled Open inventory is no focus stop while the window is open.
  const hud = (focused = false) => placedAt('RunHud/Actions/OpenInventory', 'Open inventory', 660, 648, 830, 696,
    {focused, disabled: true, interactive: true});
  const job = (role, focused) => placedAt('CampWindow/CampPanels/CampContent/Jobs/JobRows/JobLine_' + role
    + '/JobRow_' + role, '', 520, 400, 900, 440, {focused, interactive: true});
  const stash = focused => placedAt('CampWindow/CampPanels/CampTab_Stash', 'Stash', 597, 116, 676, 156,
    {focused, interactive: true});
  const sixth = (focused, top) => row('survivor-06', top, top < 600 ? whole(top) : null, focused);
  const run5 = (focus, top = 868) => ({drawFrame: 0, controls: [hud(), stash(focus === 'stash'),
    recruit(focus === 'recruit'), sixth(focus === 'sixth', top), job('controlled', focus === 'job')]});
  await t.test('the Tab limit leaves out the HUD controls (D-38)', () => {
    const {focusLimit} = solo.helpers;
    assert.equal(focusLimit(run5('job')), 4, 'Stash, Recruit, one row and the job; not Open inventory');
    assert.equal(focusLimit({...run3, controls: [...run3.controls, hud()]}), 5);
  });
  await t.test('Run 5: Tab past the last control wraps to the camp tabs and the walk goes on', async () => {
    const walk = [{...run5('stash'), drawFrame: 41}, {...run5('recruit'), drawFrame: 42},
      {...run5('sixth'), drawFrame: 43}, {...run5('sixth', 560), drawFrame: 44}];
    const {calls, select} = drive({...run5('job'), drawFrame: 40}, walk);
    await select('survivor-06');
    assert.deepEqual(calls.filter(call => call === 'tap 9').length, 3);
    assert.deepEqual(calls.slice(-2), ['click 264,592', 'committed the people list selects survivor-06 50']);
  });
  // Repair-16 review repair16R-WR-02: what the game draws when Tab leaves the camp window. Run 5's walk was on the last
  // job (draw 375), the Tab was input event 41, and draws 377-381 show no focused control at all, because the HUD
  // releases Open inventory's focus in the frame it takes it. The wait ends on draw 377 with CAMP_FOCUS, not the
  // deadline; a draw just after the last focused one (376) is not taken for it.
  const lostAt = (frames, first = 375) => frames.map(frame => ({...run5(frame === first + 1 ? 'job' : 'none'),
    drawFrame: frame}));
  await t.test('Run 5: a Tab that leaves no focused control fails at once (draws 377-381)', async () => {
    const {calls, select} = drive({...run5('job'), drawFrame: 375}, lostAt([376, 377, 378, 379, 380, 381]),
      {stream: true});
    await assert.rejects(select('survivor-06'), {message: 'CAMP_FOCUS Tab left the camp window (no focus owner, D-38)'
      + ' from CampWindow/CampPanels/CampContent/Jobs/JobRows/JobLine_controlled/JobRow_controlled (Tab moves the camp'
      + ' focus towards CampWindow/CampPanels/CampContent/JobPeople/PeopleRows/Survivor_survivor-06, draw 377)'});
    assert.deepEqual(calls.filter(call => call === 'tap 9'), ['tap 9']);
  });
  await t.test('a focus-less draw right after the last focused one is not taken for the Tab', async () => {
    const draws = [{...run5('none'), drawFrame: 376}, {...run5('stash'), drawFrame: 377},
      {...run5('recruit'), drawFrame: 378}, {...run5('sixth'), drawFrame: 379}, {...run5('sixth', 560), drawFrame: 380}];
    const {calls, select} = drive({...run5('job'), drawFrame: 375}, draws, {stream: true});
    await select('survivor-06');
    assert.equal(calls.filter(call => call === 'tap 9').length, 3);
  });
  await t.test('a draw with the focus on a HUD control also fails at once (defensive)', async () => {
    const {select} = drive({...run5('job'), drawFrame: 40},
      [{drawFrame: 41, controls: [hud(true), ...run5('none').controls.slice(1)]}], {stream: true});
    await assert.rejects(select('survivor-06'),
      /^Error: CAMP_FOCUS Tab left the camp window for RunHud\/Actions\/OpenInventory \(D-38\) from .*_controlled/);
  });
  // Repair-16 review repair16R-IN-02: the rendered people case also walks the whole focus cycle with Tab and back with
  // Shift+Tab, so both wraps inside the camp window get engine evidence.
  const cycleDraws = (focuses, from) => focuses.map((focus, index) => ({...run5(focus, 560), drawFrame: from + index}));
  await t.test('Tab and Shift+Tab each go once round the camp focus cycle, in reverse orders', async () => {
    const draws = cycleDraws(['job', 'stash', 'recruit', 'sixth', 'recruit', 'stash', 'job', 'sixth'], 41);
    const {calls, cycle} = drive({...run5('sixth', 560), drawFrame: 40}, draws, {stream: true});
    const sixthPath = 'CampWindow/CampPanels/CampContent/JobPeople/PeopleRows/Survivor_survivor-06';
    assert.deepEqual(await cycle(), {start: sixthPath, stops: [sixthPath,
      'CampWindow/CampPanels/CampContent/Jobs/JobRows/JobLine_controlled/JobRow_controlled',
      'CampWindow/CampPanels/CampTab_Stash',
      'CampWindow/CampPanels/CampContent/RecruitButton'], forward: 44, backward: 48});
    const presses = calls.filter(call => !call.startsWith('after'));
    assert.deepEqual(presses, [...Array(4).fill('tap 9'), ...Array(4).fill(['down 16', 'tap 9', 'up 16']).flat()]);
  });
  await t.test('a Shift+Tab that leaves no focused control fails at once', async () => {
    const draws = [...cycleDraws(['job', 'stash', 'recruit', 'sixth'], 41), ...cycleDraws(['none', 'none'], 45)];
    const {calls, cycle} = drive({...run5('sixth', 560), drawFrame: 40}, draws, {stream: true});
    await assert.rejects(cycle(), /^Error: CAMP_FOCUS Shift\+Tab left the camp window \(no focus owner, D-38\) from .*Survivor_survivor-06 \(Shift\+Tab round the camp focus cycle, draw 46\)/);
    assert.equal(calls.at(-1), 'after Shift+Tab round the 44');
  });
  await t.test('a Shift+Tab cycle out of the reverse Tab order fails', async () => {
    const draws = cycleDraws(['job', 'stash', 'recruit', 'sixth', 'job', 'stash', 'recruit', 'sixth'], 41);
    const {cycle} = drive({...run5('sixth', 560), drawFrame: 40}, draws, {stream: true});
    await assert.rejects(cycle(), /Shift\+Tab visits the camp focus stops in the reverse Tab order \(D-38\)/);
  });
  await t.test('a cycle that does not return within the camp focus stops fails', async () => {
    const draws = cycleDraws(['job', 'stash', 'recruit', 'job'], 41);
    const {cycle} = drive({...run5('sixth', 560), drawFrame: 40}, draws, {stream: true});
    await assert.rejects(cycle(), /CAMP_PRECONDITION the Tab cycle closed on .*_controlled without .*_survivor-06/);
    const {cycle: unfocused} = drive({...run5('none'), drawFrame: 40}, [], {stream: true});
    await assert.rejects(unfocused(), /CAMP_PRECONDITION a focused camp control before the Tab cycle/);
  });
});

// Spec 17.9 "People tab": a simulated People tab with the frames of CampPeopleFrames at 1280x720 (tab content at (24,
// 112)). The job list draws in (40, 224)-(840, 576), the people of the selected job row in (856, 280)-(1240, 576), both
// with rows of 52 px and 4 px between them, so six of nine job rows and five people show whole. Every draw lists the
// controls in reverse tree order, as FoundationDrawObserver records them (07-31 Run 5 draws 361 and 375); a control's
// `drawn` box is cut by its list and is null when nothing of it draws. Tab moves the focus through the header tabs,
// Close camp, Recruit, each job row with its minus and plus, and the people, leaves out every button that is off, and
// wraps inside the window (D-38). By default a list follows the focus in the same draw that shows the new focus, as
// Run 5 draws 180->181 do. With `lag: 1` the new focus is drawn at the old scroll first and the list follows one frame later,
// so the driver is proven against both timings. The walk is judged against the header of the
// first draw; `moneyBox` is the money text and right edge that every later draw shows. A click outside the 1 280 x 720
// client is refused like the owned driver's (DRIVER_MOUSE_BOUNDS, F46); a click lands on the control whose drawn box
// holds the point. A job row, a person, a minus and a plus act on the press. The stub's `after` polls the newest draw,
// then draws one more frame, up to 12 frames, and ends with RENDERED_DEADLINE.
const campContentPath = campFamily + 'CampContent/';
const campRules = headless.helpers.content(repository);
const threeEmployed = {'survivor-02': 'hunter', 'survivor-03': 'hunter', 'survivor-04': 'gatherer'};
const staffed = {'survivor-02': 'hunter', 'survivor-03': 'hunter', 'survivor-04': 'hunter', 'survivor-05': 'hunter',
  'survivor-06': 'hunter', 'survivor-07': 'hunter', 'survivor-08': 'gatherer'};
const campPeople = roles => ['survivor-01', ...Object.keys(roles)].map((id, index) => ({Id: id,
  Ordinal: Number(id.slice(-2)), Role: roles[id] ?? 'unassigned', ControllerSlot: index === 0 ? 1 : null,
  Activity: 'Idle', AtMainBuilding: true}));
// A committed row of a camp with these jobs. `limits` are the places of the sawmill and the workshop, `stock` the
// tools in the stash.
const campRow = ({roles = {}, money = 0, places = 6, limits = {}, stock = {}, selected = null} = {}) => ({
  campWindow: {Open: true, Tab: 'People', Selected: selected, InFlight: false},
  survivors: {control: 'survivor-01', World: {People: campPeople(roles),
    Sites: [{Id: 'right.sawmill.1', Kind: 'Sawmill'}, {Id: 'right.workshop.1', Kind: 'Workshop'}],
    Works: [{Id: 'right.sawmill.1', WorkerLimit: limits.sawmill ?? 0},
      {Id: 'right.workshop.1', WorkerLimit: limits.workshop ?? 0}]},
  Views: {status: {Header: {Hud: {Money: money}}}, camp: {Header: {Population: campPeople(roles).length,
    PopulationCap: places, Tools: [['hunter', 5], ['melee-warrior', 20], ['warrior-archer', 5], ['worker', 10],
      ['lumberjack', 10]].map(([Role, Stock]) => ({Role, Stock: stock[Role] ?? Stock}))},
  Rows: campPeople(roles).flatMap(entry => campRules.jobs.roles.map(role => ({Kind: 'camp-role',
    TargetId: entry.Id + '/' + role.roleId, Price: role.price, Status: 'Accepted'})))}}}});
const newCamp = Object.fromEntries([2, 3, 4, 5, 6].map(value => ['survivor-0' + value, 'unassigned']));

function peopleScene({roles = staffed, money = 154, places = 9, limits = {}, row = 'hunter', selected = null,
  focus = 'JobPeople/PeopleRows/Survivor_survivor-02', jobScroll = 0, follow = true, lag = 0, skip = null,
  moneyBox = null} = {}) {
  const {jobIds, jobRow, jobHeading} = solo.helpers;
  const ids = jobIds(campRules), step = 56;
  const jobsClip = {left: 40, top: 224, right: 840, bottom: 576};
  const peopleClip = {left: 856, top: 280, right: 1240, bottom: 576};
  const tabs = [['Stash', 24, 97], ['People', 105, 190], ['Food', 198, 322], ['Main', 330, 472]];
  const game = {frame: 360, roles: {...roles}, money, row, selected, focus: campContentPath + focus, shift: false,
    follow: 0, moneyBox: null, jobScroll, peopleScroll: 0, taps: [], clicks: [], pressed: []};
  const input = () => campRow({roles: game.roles, money: game.money, places, limits, selected: game.selected});
  const listed = () => input().survivors.World.People.filter(entry => game.row === 'controlled' ? entry.ControllerSlot
    : !entry.ControllerSlot && entry.Role === game.row).map(entry => entry.Id);
  const personPath = id => campContentPath + 'JobPeople/PeopleRows/Survivor_' + id;
  const cut = (left, top, right, bottom, clip) => {
    const box = {left: Math.max(left, clip.left), top: Math.max(top, clip.top), right: Math.min(right, clip.right),
      bottom: Math.min(bottom, clip.bottom)};
    return box.bottom > box.top && box.right > box.left ? box : null;
  };
  const clipped = (name, text, box, clip, extra = {}) => placedAt(name, text, ...box, {focused: game.focus === name,
    interactive: true, drawn: cut(...box, clip), ...extra});
  const label = (name, text, box, clip) => clipped(name, text, box, clip, {interactive: false});
  const draw = () => {
    const now = input();
    const full = {left: 0, top: 0, right: 1280, bottom: 720};
    const button = (name, text, box, extra) => clipped(name, text, box, full, extra);
    const cash = game.moneyBox ?? {text: rendered.copy('camp.people.money', {money: game.money}), right: 745};
    const tree = [button('RunHud/Actions/OpenInventory', 'Inventory', [1100, 652, 1250, 692], {disabled: true}),
      ...tabs.map(([name, left, right]) => button(campFamily + 'CampTab_' + name, name, [left, 16, right, 50])),
      button(campFamily + 'CloseCamp', 'Close camp', [1143, 16, 1256, 50]),
      button(campContentPath + 'RecruitButton', 'Buy recruit · 12 money', [40, 112, 274, 160],
        {disabled: now.survivors.World.People.length >= places || game.money < 12}),
      ...[['PopulationCount', 298, 440, rendered.copy('camp.people.population', {population: now.survivors.World
        .People.length, places})], ['UnemployedCount', 464, 576, jobHeading(now, 'unassigned')],
      ['CarriedMoney', 600, cash.right, cash.text]].map(([name, left, right, text]) => label(campContentPath + name,
        text, [left, 112, right, 160], full)),
      ...ids.flatMap((id, index) => {
        const top = jobsClip.top + index * step - game.jobScroll, shown = jobRow(now, campRules, id);
        const line = campContentPath + 'Jobs/JobRows/JobLine_' + id + '/', toggle = line + 'JobRow_' + id;
        const side = (name, left, on) => clipped(line + name + '_' + id, '', [left, top + 2, left + 48, top + 50],
          jobsClip, {disabled: !on, visible: on !== null});
        return [clipped(toggle, '', [40, top, 720, top + 52], jobsClip),
          label(toggle + '/JobTitle_' + id, shown.title, [52, top + 1, 708, top + 27], jobsClip),
          label(toggle + '/JobNote_' + id, shown.note, [52, top + 27, 708, top + 49], jobsClip),
          side('JobMinus', 728, shown.minus), side('JobPlus', 780, shown.plus)];
      }),
      label(campContentPath + 'JobPeopleHeading', jobHeading(now, game.row), [856, 224, 1240, 256], full),
      ...listed().flatMap((id, index) => {
        const top = peopleClip.top + index * step - game.peopleScroll;
        return [clipped(personPath(id), '', [856, top, 1240, top + 52], peopleClip),
          label(personPath(id) + '/Name', rendered.copy('camp.survivor.name', {ordinal: Number(id.slice(-2))}),
            [868, top + 1, 1228, top + 27], peopleClip)];
      })];
    return {drawFrame: game.frame, drawn: true, input: now, controls: tree.reverse()};
  };
  // The focus stops in tree order: what the window draws, without the HUD, the buttons that are off and `skip`.
  const stops = () => draw().controls.reverse().filter(entry => entry.interactive && entry.visible && !entry.disabled
    && !entry.path.startsWith('RunHud/') && !(skip && entry.path.endsWith(skip))).map(entry => entry.path);
  const fixedHeader = solo.helpers.headerRects(draw());
  game.moneyBox = moneyBox;
  let current = draw();
  const ensureVisible = () => {
    const line = /JobLine_([^/]+)\//.exec(game.focus)?.[1];
    const [index, size, key] = line ? [ids.indexOf(line), 352, 'jobScroll']
      : [listed().findIndex(id => personPath(id) === game.focus), 296, 'peopleScroll'];
    if (index < 0) return;
    game[key] = Math.max(Math.min(game[key], index * step), index * step + 52 - size, 0);
  };
  const advance = () => {
    game.frame += 1;
    if (game.follow === 1 && follow) ensureVisible();
    if (game.follow > 0) game.follow -= 1;
    current = draw();
  };
  const moveFocus = name => { game.focus = name; game.follow = lag + 1; };
  const press = name => {
    const [, kind, id] = /(JobRow|JobMinus|JobPlus|Survivor)_([^/]+)$/.exec(name) ?? [];
    if (kind === 'Survivor') game.selected = id;
    if (kind === 'JobRow') {
      if (game.row !== id) game.peopleScroll = 0;
      Object.assign(game, {row: id, selected: null});
    }
    if (kind !== 'JobMinus' && kind !== 'JobPlus') return;
    const from = kind === 'JobPlus' ? 'unassigned' : id, to = kind === 'JobPlus' ? id : 'unassigned';
    const taken = game.roles[game.selected] === from ? game.selected
      : Object.keys(game.roles).find(name => game.roles[name] === from);
    game.roles[taken] = to;
    game.money -= headless.helpers.rolePrice(campRules, to);
    if (game.row !== to) game.selected = null;
  };
  const click = async (state, peer, point) => {
    game.clicks.push(Math.round(point.x) + ',' + Math.round(point.y));
    if (point.x < 0 || point.y < 0 || point.x >= 1280 || point.y >= 720) {
      throw new Error('DRIVER_ACK click DRIVER_MOUSE_BOUNDS ' + Math.round(point.x) + ',' + Math.round(point.y));
    }
    const hit = current.controls.find(entry => entry.interactive && entry.visible && !entry.disabled && entry.drawn
      && point.x >= entry.drawn.left && point.x < entry.drawn.right && point.y >= entry.drawn.top
      && point.y < entry.drawn.bottom);
    if (hit) {
      game.pressed.push(hit.path.split('/').pop());
      moveFocus(hit.path);
      press(hit.path);
    }
    return current.drawFrame;
  };
  const after = async (peer, predicate, label, before = 0) => {
    for (let count = 0; count < 12; count++) {
      if (current.drawFrame > before && predicate(current)) return current;
      advance();
    }
    throw new Error('RENDERED_DEADLINE solo ' + label);
  };
  const stubRun = {...rendered, last: () => current, after, click,
    committed: (peer, predicate, label, before) => after(peer, frame => predicate(frame.input, frame), label, before),
    press: async (state, peer, code, pressed) => { if (code === 16) game.shift = pressed; },
    tap: async (state, peer, code) => {
      game.taps.push(code);
      if (code !== 9) return;
      const order = stops(), index = order.indexOf(game.focus);
      moveFocus(order[(index + (game.shift ? order.length - 1 : 1)) % order.length]);
    }};
  const {helpers} = loadWith(soloFile, {'./survivors-rendered.cjs': stubRun});
  const solitary = {role: 'solo'};
  return {game, stops, last: () => current, walk: name => helpers.listWalk({}, solitary, helpers[name], fixedHeader),
    cycle: () => helpers.tabCycle({}, solitary), jobTo: (id, role) => helpers.jobTo({}, solitary, id, role),
    pressLine: (role, side) => helpers.pressLine({}, solitary, role, side)};
}

const stopName = name => name.split('/').pop();

test('ListWalk_JobsAndPeople_FollowTheFocusInTreeOrder', async t => {
  const jobStops = ['JobRow_unassigned', 'JobRow_gatherer', 'JobMinus_gatherer', 'JobRow_hunter', 'JobMinus_hunter',
    'JobRow_melee-warrior', 'JobRow_warrior-archer', 'JobRow_worker', 'JobRow_lumberjack', 'JobRow_workshop-master',
    'JobRow_controlled'];
  const people = [2, 3, 4, 5, 6, 7].map(value => 'Survivor_survivor-0' + value);
  await t.test('the scene draws six whole job rows of nine and five whole people of six', () => {
    const draw = peopleScene().last();
    const shown = pattern => draw.controls.filter(entry => pattern.test(entry.path)).reverse();
    const whole = entries => entries.filter(solo.helpers.wholeDrawn).map(entry => stopName(entry.path));
    assert.deepEqual(whole(shown(/\/JobRow_[^/]+$/)), ['JobRow_unassigned', 'JobRow_gatherer', 'JobRow_hunter',
      'JobRow_melee-warrior', 'JobRow_warrior-archer', 'JobRow_worker']);
    assert.deepEqual(whole(shown(/\/Survivor_[^/]+$/)), people.slice(0, 5));
  });
  await t.test('the stops are taken in tree order, not draw order, without the buttons that are off', () => {
    const draw = peopleScene().last();
    const {listStops, jobList, peopleList} = solo.helpers;
    assert.deepEqual(listStops(draw, jobList).map(entry => stopName(entry.path)), jobStops);
    assert.deepEqual(listStops(draw, peopleList).map(entry => stopName(entry.path)), people);
  });
  await t.test('the job list: the first row is clicked where it draws, then Tab walks every stop', async () => {
    const scene = peopleScene();
    const result = await scene.walk('jobList');
    assert.deepEqual(scene.game.clicks, ['380,250'], 'JobRow_unassigned at its drawn centre');
    assert.equal(result.fits, false);
    assert.deepEqual(result.checked.map(stopName), jobStops);
    assert.equal(scene.game.taps.length, jobStops.length - 1, 'one Tab per remaining stop');
    assert.equal(stopName(scene.game.focus), 'JobRow_controlled', 'the walk ends on the last row');
    assert.equal(scene.game.jobScroll, 148, 'the list followed the focus to its end');
  });
  await t.test('the job list at its end: the first row is tabbed into view and clicked, then walked', async () => {
    const scene = peopleScene({focus: 'Jobs/JobRows/JobLine_controlled/JobRow_controlled', row: 'unassigned',
      jobScroll: 148});
    const result = await scene.walk('jobList');
    assert.deepEqual(result.checked.map(stopName), jobStops);
    assert.equal(scene.game.taps.length, 7 + jobStops.length - 1, 'four tabs, Close camp, Recruit, the row, the walk');
    assert.deepEqual(scene.game.clicks, ['380,250'], 'clicked once wholly drawn at the top of the list');
  });
  await t.test('the people list is walked too, and the Tab circle starts on its last person', async () => {
    const scene = peopleScene();
    const result = await scene.walk('peopleList');
    assert.deepEqual(scene.game.clicks, ['1048,306'], 'the first person at its drawn centre');
    assert.deepEqual(result.checked.map(stopName), people);
    assert.equal(scene.game.taps.length, people.length - 1);
    assert.equal(scene.game.peopleScroll, 36, 'the list followed the focus to its end');
    const circle = await scene.cycle();
    assert.equal(stopName(circle.start), 'Survivor_survivor-07');
    assert.deepEqual(circle.stops.slice(1).map(stopName), ['CampTab_Stash', 'CampTab_People', 'CampTab_Food',
      'CampTab_Main', 'CloseCamp', 'RecruitButton', ...jobStops, ...people.slice(0, -1)], 'the focus order');
    assert.equal(scene.game.taps.length, people.length - 1 + 2 * circle.stops.length);
  });
  await t.test('lists that follow the focus one frame late are walked the same way', async () => {
    for (const [name, stops] of [['jobList', jobStops], ['peopleList', people]]) {
      const scene = peopleScene({lag: 1});
      assert.deepEqual((await scene.walk(name)).checked.map(stopName), stops);
      assert.equal(scene.game.taps.length, stops.length - 1);
    }
  });
  await t.test('a Tab that misses the next stop fails at once with CAMP_FOCUS', async () => {
    const scene = peopleScene({skip: 'Survivor_survivor-04'});
    await assert.rejects(scene.walk('peopleList'),
      /^Error: CAMP_FOCUS Tab from .*_survivor-03 went to .*_survivor-05, not the next stop .*_survivor-04 of the people/);
    assert.equal(scene.game.taps.length, 2);
  });
  await t.test('a list that does not follow the focus fails on the first stop it leaves cut', async () => {
    await assert.rejects(peopleScene({follow: false}).walk('jobList'),
      /^Error: RENDERED_DEADLINE solo the job list follows the focus to .*JobRow_lumberjack$/);
    await assert.rejects(peopleScene({follow: false}).walk('peopleList'),
      /^Error: RENDERED_DEADLINE solo the people list follows the focus to .*Survivor_survivor-07$/);
  });
  await t.test('a list whose stops all draw whole fits, with no click and no key', async () => {
    const scene = peopleScene({roles: threeEmployed});
    assert.deepEqual(await scene.walk('peopleList'), {fits: true});
    assert.deepEqual([scene.game.clicks, scene.game.taps], [[], []]);
  });
});

// The physical job change of the solo cases (spec 17.9): the row, the person, then minus or plus.
test('JobTo_PressesRowPersonAndButton_TakesTheSelectedPerson', async t => {
  await t.test('plus gives the job to the selected person, not to the first one', async () => {
    const scene = peopleScene({roles: newCamp, money: 500, row: 'controlled'});
    const {before, done} = await scene.jobTo('survivor-05', 'worker');
    assert.deepEqual(scene.game.pressed, ['JobRow_unassigned', 'Survivor_survivor-05', 'JobPlus_worker']);
    assert.deepEqual(scene.game.roles, {...newCamp, 'survivor-05': 'worker'});
    const {money} = headless.helpers;
    assert.deepEqual([money(before.input), money(done.input)], [500, 492]);
  });
  await t.test('from one job to another takes minus first, then plus', async () => {
    const scene = peopleScene();
    await scene.jobTo('survivor-04', 'worker');
    assert.deepEqual(scene.game.pressed, ['JobRow_hunter', 'Survivor_survivor-04', 'JobMinus_hunter',
      'JobRow_unassigned', 'Survivor_survivor-04', 'JobPlus_worker']);
    assert.equal(scene.game.roles['survivor-04'], 'worker');
  });
  await t.test('a line below the frame is tabbed into view before its plus is clicked', async () => {
    const scene = peopleScene({roles: newCamp, money: 500, limits: {sawmill: 2}});
    await scene.jobTo('survivor-02', 'lumberjack');
    assert.equal(scene.game.roles['survivor-02'], 'lumberjack');
    assert(scene.game.taps.length > 0, 'the seventh row does not show whole at the top of the list');
    assert.equal(scene.game.clicks.at(-1), '804,550', 'JobPlus_lumberjack whole at the lower end of the list');
  });
  await t.test('a button that stays off fails the press, and nobody changes', async () => {
    const scene = peopleScene({roles: newCamp, money: 0});
    await assert.rejects(scene.jobTo('survivor-02', 'worker'), /RENDERED_DEADLINE solo JobPlus_worker is on for/);
    assert.deepEqual(scene.game.roles, newCamp);
  });
});

// Spec 17.9 "People tab": what each row of the job list says, and when its buttons are on.
test('JobRow_EveryReason_StandsInTheRow', async t => {
  const {jobRow, jobIds} = solo.helpers;
  const row = (id, camp) => jobRow(campRow(camp), campRules, id);
  await t.test('the rows are the unemployed, the seven jobs and the players', () => {
    assert.deepEqual(jobIds(campRules), ['unassigned', 'gatherer', 'hunter', 'melee-warrior', 'warrior-archer',
      'worker', 'lumberjack', 'workshop-master', 'controlled']);
  });
  await t.test('without money a job says its price and what the player carries', () => {
    assert.deepEqual(row('worker', {roles: newCamp}), {title: 'Worker · 0', minus: false, plus: false,
      note: 'This job costs 8 money; you carry 0. Withdraw money from the stash first.'});
  });
  await t.test('with money a job says its price, its tool and the tools in the stash', () => {
    const camp = {roles: newCamp, money: 15};
    assert.deepEqual(row('gatherer', camp), {title: 'Gatherer · 0', note: '8 money', minus: false, plus: true});
    assert.deepEqual(row('worker', camp), {title: 'Worker · 0', minus: false, plus: true,
      note: '8 money · Needs a usable hammer · 10 in the stash'});
    assert.deepEqual(row('hunter', {...camp, stock: {hunter: 0}}), {title: 'Hunter · 0', minus: false, plus: true,
      note: '15 money · Needs a usable bow and arrows · None in the stash: will wait'});
  });
  await t.test('the job of a building that does not stand names the building, whatever the money', () => {
    for (const money of [0, 500]) {
      assert.deepEqual(row('lumberjack', {roles: newCamp, money}), {title: 'Lumberjack · 0 / 0', minus: false,
        plus: false, note: 'No working Sawmill. Build or rebuild one first.'});
      assert.deepEqual(row('workshop-master', {roles: newCamp, money}), {title: 'Workshop master · 0 / 0', minus: false,
        plus: false, note: 'No working Workshop. Build or rebuild one first.'});
    }
  });
  await t.test('a job with a person on every place is full, and its people can leave', () => {
    const camp = {roles: {...newCamp, 'survivor-02': 'lumberjack', 'survivor-03': 'lumberjack'}, money: 500};
    assert.deepEqual(row('lumberjack', {...camp, limits: {sawmill: 2}}), {title: 'Lumberjack · 2 / 2', minus: true,
      plus: false, note: 'This job is full.'});
    assert.equal(row('lumberjack', {...camp, limits: {sawmill: 4}}).plus, true);
  });
  await t.test('with nobody unemployed plus is off, and the row still says the price', () => {
    assert.deepEqual(row('unassigned', {roles: staffed}), {title: 'Unemployed · 0', note: 'Nobody is unemployed.',
      minus: null, plus: null});
    assert.deepEqual(row('gatherer', {roles: staffed}), {title: 'Gatherer · 1', note: '8 money', minus: true,
      plus: false});
  });
  await t.test('the players have a row of their own without buttons', () => {
    assert.deepEqual(row('controlled', {roles: newCamp}), {title: 'Players · 1', minus: null, plus: null,
      note: 'Survivors that players control. Their jobs cannot be changed.'});
    assert.equal(row('unassigned', {roles: newCamp}).title, 'Unemployed · 5', 'the controlled survivor is not counted');
  });
});

test('JobsMatch_DrawnList_JudgedRowByRow', async t => {
  const {jobsMatch} = solo.helpers;
  const spoiled = change => {
    const draw = peopleScene({roles: newCamp, money: 500, row: 'unassigned'}).last();
    change(name => draw.controls.find(entry => entry.path.endsWith('/' + name)), draw);
    return jobsMatch(draw.input, draw, campRules);
  };
  await t.test('the list of the camp is accepted', () => assert.equal(spoiled(() => {}), true));
  for (const [name, change] of [
    ['another count', find => { find('JobTitle_worker').text = 'Worker · 1'; }],
    ['another second line', find => { find('JobNote_worker').text = '8 money'; }],
    ['a plus that is on for a closed job', find => { find('JobPlus_lumberjack').disabled = false; }],
    ['a plus that is off for a job that can be paid', find => { find('JobPlus_worker').disabled = true; }],
    ['a button in the row of the players', find => { find('JobMinus_controlled').visible = true; }],
    ['a missing row', (find, draw) => { draw.controls = draw.controls.filter(entry => !/JobLine_worker\//
      .test(entry.path)); }],
    ['two rows in the wrong order', find => { find('JobRow_worker').y -= 120; }],
    ['a request on its way', (find, draw) => { draw.input.campWindow.InFlight = true; }]]) {
    await t.test(name + ' is rejected', () => assert.equal(spoiled(change), false));
  }
});

// Spec 17.9 "Places": the places are the only limit on people, and the button that is off says so.
test('CampFull_EveryPlaceTaken_RecruitOffWithItsReason', () => {
  const {campFull} = solo.helpers;
  const line = 'No free place (6 / 6). Upgrade the main building, or build, rebuild or upgrade a barracks.';
  const draw = ({places = 6, disabled = true, text = line} = {}) => ({input: campRow({roles: newCamp, places}),
    controls: [pressable(campContentPath + 'RecruitButton', 'Buy recruit · 12 money', 40, 112, 274, 160),
      placedAt(campContentPath + 'RecruitReason', text, 40, 168, 1240, 216)].map((entry, index) => index ? entry
      : {...entry, disabled})});
  const judged = options => { const shown = draw(options); return campFull(shown.input, shown); };
  assert.equal(judged(), true);
  assert.equal(judged({text: 'Survivor 7: job set to Unemployed.\n' + line}), true, 'below the last answer');
  assert.equal(judged({disabled: false}), false);
  assert.equal(judged({text: 'Recruits arrive unemployed with a shirt, trousers and boots.'}), false);
  assert.equal(judged({places: 8}), false, 'two free places');
});

// The frames of both lists in the driver are the frames the game places them in.
test('PeopleLists_FramesOfTheDriver_AreThoseOfTheGame', () => {
  const source = sourceFile('CampPeopleFrames.cs');
  const value = name => Number(new RegExp('const int ' + name + ' = (\\d+);').exec(source)[1]);
  const [left, top, margin, gap, people] = ['Left', 'ListTop', 'Margin', 'ColumnGap', 'PeopleWidth'].map(value);
  const [width, height] = ['MinimumWidth', 'MinimumHeight'].map(value), origin = {x: 24, y: 112};
  const frame = (x, y, wide) => ({left: origin.x + x, top: origin.y + y, right: origin.x + x + wide,
    bottom: origin.y + height - margin});
  assert.deepEqual({...solo.helpers.jobList.frame}, frame(left, top, width - 2 * left - gap - people));
  assert.deepEqual({...solo.helpers.peopleList.frame}, frame(width - left - people, top + value('HeadingHeight')
    + value('HintHeight'), people));
});

// Repair-18 review (evidence limit on the header judge): the People header controls are sized to their texts, so the
// judge compares the layout, not the widths of controls whose text changed.
test('PeopleHeader_TextSizedControls_KeepTheirLayout', async t => {
  const box = (left, right, text, top = 112, bottom = 160) => ({left, top, right, bottom, text});
  const header = (money = box(600, 745, 'Your money 200'), people = box(298, 440, 'People 6 / 6 places'),
    unemployed = box(464, 576, 'Unemployed · 5'), recruit = box(40, 274, 'Buy recruit · 12 money')) => ({
    RecruitButton: recruit, PopulationCount: people, UnemployedCount: unemployed, CarriedMoney: money});
  const fixed = header();
  const {headerKept} = solo.helpers;
  await t.test('a changed text may change its width', () => {
    assert.equal(headerKept(header(box(600, 744, 'Your money 113')), fixed), true, 'Run 5 draw 355: 1 px narrower');
    assert.equal(headerKept(header(box(600, 723, 'Your money 0')), fixed), true, 'Run 5 draw 1 081');
    assert.equal(headerKept(header(box(600, 764, 'Your money 12345')), fixed), true, 'a wider money text');
    assert.equal(headerKept(header(box(611, 756, 'Your money 200'), box(298, 451, 'People 10 / 16 places'),
      box(475, 587, 'Unemployed · 5')), fixed), true, 'the captions after a wider one move');
    assert.equal(headerKept(fixed, fixed), true);
  });
  await t.test('a real layout shift fails', () => {
    assert.equal(headerKept(header(box(600, 744, 'Your money 200')), fixed), false, 'same text, other width');
    assert.equal(headerKept(header(box(600, 745, 'Your money 113', 116, 164)), fixed), false, 'moved down');
    assert.equal(headerKept(header(box(600, 745, 'Your money 113', 112, 148)), fixed), false, 'shorter');
    assert.equal(headerKept(header(box(610, 755, 'Your money 113')), fixed), false, 'the gap before it grew');
    assert.equal(headerKept(header(box(570, 715, 'Your money 113')), fixed), false, 'it overlaps the unemployed');
    assert.equal(headerKept(header(undefined, undefined, box(474, 586, 'Unemployed · 5')), fixed), false,
      'the unemployed moved right with every text unchanged');
    assert.equal(headerKept(header(undefined, undefined, undefined, box(48, 282, 'Buy recruit · 12 money')), fixed),
      false, 'the whole row moved right');
    assert.equal(headerKept(null, fixed), false, 'a missing header control');
    assert.equal(headerKept(header(box(600, 600, 'Your money 113')), fixed), false, 'an empty money box');
  });
  await t.test('headerRects reads each control with its text', () => {
    const rects = solo.helpers.headerRects(peopleScene({money: 200}).last());
    assert.deepEqual(rects.CarriedMoney, box(600, 745, 'Your money 200'));
    assert.deepEqual(Object.keys(rects), ['RecruitButton', 'PopulationCount', 'UnemployedCount', 'CarriedMoney']);
  });
  await t.test('peopleHeader wants the people with their places and the number of the unemployed', () => {
    const draw = peopleScene({roles: newCamp, places: 6, money: 0}).last();
    const text = name => draw.controls.find(entry => entry.path.endsWith('/' + name)).text;
    assert.deepEqual([text('PopulationCount'), text('UnemployedCount')], ['People 6 / 6 places', 'Unemployed · 5']);
    assert(solo.helpers.peopleHeader(draw.input, draw, 12));
    assert.equal(solo.helpers.peopleHeader(draw.input, draw, 13), null, 'another recruit price');
    draw.input.survivors.Views.camp.Header.PopulationCap = 8;
    assert.equal(solo.helpers.peopleHeader(draw.input, draw, 12), null, 'the drawn places are old');
  });
  await t.test('a walk passes with a money text of another width', async () => {
    const result = await peopleScene({moneyBox: {text: 'Your money 113', right: 744}}).walk('peopleList');
    assert.equal(result.checked.length, 6);
  });
  await t.test('a walk fails when an unchanged text changes its width', async () => {
    await assert.rejects(peopleScene({moneyBox: {text: 'Your money 154', right: 744}}).walk('peopleList'),
      /header layout unchanged while scrolling/);
  });
});

// Repair-17 review repair17R-WR-01, same pattern in bodyScroll: the site column's order buttons are recorded in
// reverse tree order, so the column's last entry in draw order is its first (top) order, already inside the panel.
// UIC-18's claim is about the order that ends below y 640.
test('BodyScroll_ReverseDrawOrder_FocusesTheLowestOrder', async () => {
  const column = 'SitePanel/SitePanels/SiteBody/SiteColumn/';
  const game = {frame: 10, scroll: 0, focus: column + 'Order_camp-build', follow: false, taps: 0};
  const orders = [['Order_camp-build', 300], ['Order_camp-upgrade', 680]];
  const draw = () => ({drawFrame: game.frame, drawn: true, controls: [...[...orders].reverse().map(([name, y]) =>
    placedAt(column + name, name, 824, y - game.scroll - 24, 1240, y - game.scroll + 24,
      {interactive: true, focused: game.focus === column + name})),
  placedAt(column + 'SiteStatus', 'Frame', 824, 160, 1240, 196)]});
  let current = draw();
  const stubRun = {...rendered, last: () => current,
    tap: async (state, peer, code) => {
      assert.equal(code, 9);
      game.taps += 1;
      game.focus = column + 'Order_camp-upgrade';
      game.follow = true;
    },
    after: async (peer, predicate, label) => {
      for (let count = 0; count < 4; count++) {
        game.frame += 1;
        if (game.follow) { game.scroll = 680 + 24 - 640; game.follow = false; }
        current = draw();
        if (predicate(current)) return current;
      }
      throw new Error('RENDERED_DEADLINE solo ' + label);
    }};
  const driver = loadWith(soloFile, {'./survivors-rendered.cjs': stubRun});
  assert.deepEqual(await driver.helpers.bodyScroll({}, {role: 'solo'}),
    {bodyFits: false, last: column + 'Order_camp-upgrade', presses: 1});
  assert.equal(game.taps, 1);
  assert.equal(game.scroll, 64);
});

// 07-31 Run 3 F47: the upgrade order's confirm was first drawn at frame 5654 and the People tab's frame 5656 began at
// 98 585 ms, within ui.action.confirm's 40 ms cooldown of the order's play, so Interface skipped the tab's confirm.
test('RouteSpaced_HeaderClick_WaitsTheRouteCooldown', async t => {
  const {routeCooldownMs} = solo.helpers;
  const catalog = JSON.parse(fs.readFileSync(path.join(gameRoot, 'content/audio/events.json'), 'utf8'));
  const cooldown = id => catalog.events.flatMap(entry => entry.routes ?? []).find(entry => entry.id === id)
    .cooldownMilliseconds;
  await t.test('the cooldowns are the catalog values (confirm 40 ms)', () => {
    assert.equal(routeCooldownMs(repository, 'ui.action.confirm'), 40);
    assert.equal(routeCooldownMs(repository, 'ui.action.cancel'), cooldown('ui.action.cancel'));
    assert.throws(() => routeCooldownMs(repository, 'ui.action.none'), /CAMP_PRECONDITION interface route/);
  });
  await t.test('the Run 3 tab frame is too early; a frame a cooldown after the newest draw is accepted', async () => {
    const calls = [];
    const stubRun = {...rendered, last: () => ({drawFrame: 5655, drawMicroseconds: 98_571_410}),
      after: async (peer, predicate, label) => {
        calls.push(label);
        assert.equal(predicate({input: {nowMilliseconds: 98_585}}), false, 'Run 3 frame 5656');
        assert.equal(predicate({input: {nowMilliseconds: 98_611}}), false);
        assert.equal(predicate({input: {nowMilliseconds: 98_612}}), true);
        assert.equal(predicate({}), false, 'a draw without a sample');
        return {drawFrame: 5659, input: {nowMilliseconds: 98_622}};
      }};
    const driver = loadWith(soloFile, {'./survivors-rendered.cjs': stubRun});
    assert.deepEqual(await driver.helpers.routeSpaced({root: repository}, {role: 'solo'}, 'ui.action.confirm'),
      {route: 'ui.action.confirm', cooldown: 40, since: 98_572, ready: 98_622, drawFrame: 5659});
    assert.deepEqual(calls, ['ui.action.confirm cooldown after the newest draw']);
  });
  await t.test('the spacing is recorded with the header click plays', () => {
    const state = {};
    const spacing = {route: 'ui.action.confirm', cooldown: 40, since: 1, ready: 41, drawFrame: 2};
    solo.helpers.uiPlays(state, {input: {campCues: []}}, {input: {campCues: ['0:Interface:ui.action.confirm']}},
      'CampTab_People', spacing);
    assert.deepEqual(state.uiPlays, [{control: 'CampTab_People', plays: ['0:Interface:ui.action.confirm'], spacing}]);
    assert.throws(() => solo.helpers.uiPlays(state, {input: {campCues: []}}, {input: {campCues:
      ['0:Interface:ui.action.hover']}}, 'CampTab_People'), /CampTab_People plays one AU-26 confirm/,
    'the Run 3 failure is still judged');
  });
});

// 261222-i0x window run: the last two sales were 98 ms apart, within the 100 ms cooldown of the sale cue. 261223-m4l
// row 38a: two survivors lost their jobs 98 ms apart, at 39 978 and 40 076, and only the first one had a sound.
test('CueSpaced_SecondEvent_WaitsTheCueCooldown', async t => {
  const {routeCooldownMs, cueSpaced, Route} = solo.helpers;
  const cooldown = routeCooldownMs(repository, Route.proceeds);
  const shown = Elapsed => ({survivors: {World: {Elapsed}}});
  assert.equal(cueSpaced(shown(5000), [], cooldown), true, 'the first sale does not wait');
  assert.equal(cueSpaced(shown(5098), [{At: 1000}, {At: 5000}], cooldown), false, 'the failed run');
  assert.equal(cueSpaced(shown(5000 + cooldown), [{At: 1000}, {At: 5000}], cooldown), true);
  await t.test('a judged job change waits for the sounds of the change before it', async () => {
    const clock = {...rendered, after: async (peer, predicate) => {
      let elapsed = 40_010;
      while (!predicate({input: shown(elapsed)})) elapsed += 1;
      return elapsed;
    }};
    const {helpers} = loadWith(soloFile, {'./survivors-rendered.cjs': clock});
    const over = events => helpers.cuesReady({root: repository}, {role: 'solo'},
      () => [{...shown(40_010), frame: 1, CampEvents: events}], ['JobAssigned', 'Payment'], 'a judged job change');
    const change = (Id, Kind, At) => ({Id, Kind, At});
    assert.equal(await over([change(14, 'JobAssigned', 39_978)]), 40_078, 'the failed run pressed again before');
    assert.equal(await over([change(14, 'JobAssigned', 39_978), change(15, 'Payment', 39_990)]), 40_090);
    assert.equal(await over([change(9, 'Payment', 30_000), change(16, 'FoodSold', 40_005)]), 40_010, 'no wait');
  });
});

// 08-42 window run: two jobs 79 ms apart, each with its payment, gave one cue entry per route.
test('CuesReady_SecondJob_WaitsTheJobAndPaymentCooldown', async () => {
  const cooldown = Math.max(...[solo.helpers.Route.job, solo.helpers.Route.payment]
    .map(route => solo.helpers.routeCooldownMs(repository, route)));
  const rows = [{frame: 5, CampEvents: [{Id: 9, Kind: 'JobAssigned', At: 9501}, {Id: 10, Kind: 'Payment', At: 9501}]},
    {frame: 6, CampEvents: [{Id: 11, Kind: 'SaleProceeds', At: 9590}]}];
  const waits = [];
  const stubRun = {...rendered, after: async (peer, predicate, label) => {
    const shown = Elapsed => predicate({input: {survivors: {World: {Elapsed}}}});
    waits.push({label, failedRun: shown(9580), early: shown(9500 + cooldown), ready: shown(9501 + cooldown)});
    return {drawFrame: 7};
  }};
  const {cuesReady} = loadWith(soloFile, {'./survivors-rendered.cjs': stubRun}).helpers;
  for (const kind of ['JobAssigned', 'Payment']) {
    await cuesReady({root: repository}, {role: 'solo'}, () => rows, [kind], kind);
  }
  assert.deepEqual(await cuesReady({root: repository}, {role: 'solo'}, () => rows, ['JobAssigned', 'Payment'], 'job'),
    {drawFrame: 7});
  assert.deepEqual(waits, ['JobAssigned', 'Payment', 'job'].map(label => ({label: label + ' after the cue cooldown',
    failedRun: false, early: false, ready: true})), 'an event of another route does not wait');
});

// 261219-m5e rendered run: the wait returned the frame of the death while the newest draw was still the one before
// it, so a sixth aimed request was sent and waited 12 s for a survivor who no longer lived.
test('ShootUntilFallen_NewestDrawBeforeTheDeath_StopsOnTheWaitedRow', async t => {
  const row = (Health, Visible) => ({...standRow(1000, []), hud: Health === null ? undefined : {Health},
    spectator: {Visible}, runAction: {sequence: 1, kind: 'fixture-attack', status: 'Accepted'}});
  const drive = hits => {
    const calls = [];
    let health = 34, sequence = 1, elapsed = 1000;
    const stubRun = {...rendered,
      last: () => ({drawFrame: 99, input: row(health, false)}),
      committed: async (peer, predicate, label) => {
        if (label === 'survivor before the aimed arrow') return {drawFrame: 100, input: row(health, false)};
        sequence++;
        const receipt = row(health, false);
        return {drawFrame: 101, input: {...receipt, runAction: {...receipt.runAction, sequence},
          survivors: {...receipt.survivors, World: {...receipt.survivors.World, Elapsed: elapsed}}}};
      },
      fixture: async (state, peer, request) => { calls.push(request.action); }};
    const camp7Stub = {helpers: {...require('./camp-headless.cjs').helpers,
      waitCamp: async (state, peer, predicate, label) => {
        if (label !== 'the next hit') {
          elapsed += 1200;
          return row(health, false);
        }
        for (;;) {
          const next = hits.shift();
          assert(next, 'the wait ran past the scripted rows');
          calls.push('row ' + next.hud?.Health + ' ' + next.spectator.Visible);
          if (predicate(next)) {
            health = next.hud?.Health ?? 0;
            return next;
          }
        }
      }}};
    const driver = loadWith(soloFile, {'./survivors-rendered.cjs': stubRun, './camp-headless.cjs': camp7Stub});
    return {calls, shoot: () => driver.helpers.shootUntilFallen({root: repository}, {role: 'solo'}, 'me')};
  };
  await t.test('the death row ends the loop although the newest draw shows no spectator view', async () => {
    const {calls, shoot} = drive([row(12, false), row(null, true)]);
    await shoot();
    assert.deepEqual(calls, ['fixture-attack', 'row 12 false', 'fixture-attack', 'row undefined true']);
  });
  await t.test('a hit that leaves no health waits for the spectator view instead of one more arrow', async () => {
    const {calls, shoot} = drive([row(0, false), row(null, true)]);
    await shoot();
    assert.deepEqual(calls, ['fixture-attack', 'row 0 false', 'row undefined true']);
  });
});

// 261219-m5e rendered run: the hunter carried its carcass home during the evening steps and was 21 u from the
// standing player at nightfall, outside the 15 u the camera shows on each side.
test('FollowUntil_ActorWalksOn_PlayerWalksAfterIt', async t => {
  const {FollowSubunits, FollowNearSubunits} = solo.helpers;
  const row = (Elapsed, me, hunter) => ({survivors: {control: 'me', World: {Elapsed, Actors: [{Id: 'me', X: me},
    {Id: 'hunter', X: hunter}]}}});
  const drive = rows => {
    const calls = [];
    const next = (predicate, name) => {
      const input = rows.shift();
      assert(input, name + ' ran past the scripted rows');
      assert.equal(predicate(input), true, name + ' ends on its scripted row');
      return {drawFrame: 100, input};
    };
    const stubRun = {...rendered,
      committed: async (peer, predicate) => { calls.push('wait'); return next(predicate, 'wait'); },
      moveUntil: async (state, peer, code, predicate) => {
        calls.push(code === rendered.key.right ? 'east' : code === rendered.key.left ? 'west' : 'key ' + code);
        return next(predicate, 'walk');
      }};
    const driver = loadWith(soloFile, {'./survivors-rendered.cjs': stubRun});
    return {calls, follow: until => driver.helpers.followUntil({root: repository}, {role: 'solo'}, 'hunter', until)};
  };
  await t.test('the reach keeps the actor inside the camera view', () => {
    assert(FollowNearSubunits < FollowSubunits && FollowSubunits + 3000 < 15_000);
  });
  await t.test('walks east after the actor, then west, and stops when the clock reaches the end', async () => {
    const {calls, follow} = drive([row(1000, 39_000, 39_000 + FollowSubunits + 1), row(3000, 42_000, 45_000),
      row(5000, 42_000, 42_000 - FollowSubunits - 1), row(9000, 24_000, 18_000), row(9001, 24_000, 18_000)]);
    const end = await follow(9000);
    assert.deepEqual(calls, ['wait', 'east', 'wait', 'west', 'wait']);
    assert.equal(end.input.survivors.World.Elapsed, 9001);
  });
  await t.test('an actor that left the world is not walked after', async () => {
    const gone = Elapsed => ({survivors: {control: 'me', World: {Elapsed, Actors: [{Id: 'me', X: 39_000}]}}});
    const calls = [];
    let waits = 0;
    const driver = loadWith(soloFile, {'./survivors-rendered.cjs': {...rendered,
      committed: async (peer, predicate) => {
        calls.push('wait');
        if (waits++ === 0) return {drawFrame: 100, input: row(1000, 39_000, 39_000 + FollowSubunits + 1)};
        assert.equal(predicate(gone(5000)), false, 'no actor to follow and the clock is before the end');
        return {drawFrame: 102, input: gone(9000)};
      },
      moveUntil: async (state, peer, code, predicate) => {
        calls.push('walk');
        assert.equal(predicate(row(2000, 40_000, 47_000)), false, 'the actor still walks on');
        assert.equal(predicate(gone(3000)), true, 'the walk ends when the actor is gone');
        return {drawFrame: 101, input: gone(3000)};
      }}});
    await driver.helpers.followUntil({root: repository}, {role: 'solo'}, 'hunter', 9000);
    assert.deepEqual(calls, ['wait', 'walk', 'wait']);
  });
  await t.test('an actor within reach is not followed', async () => {
    const stays = row(1000, 39_000, 39_000 + FollowSubunits);
    const calls = [];
    const driver = loadWith(soloFile, {'./survivors-rendered.cjs': {...rendered,
      committed: async (peer, predicate) => {
        calls.push('wait');
        assert.equal(predicate(stays), false, 'within reach and before the end');
        return {drawFrame: 100, input: row(9000, 39_000, 39_000 + FollowSubunits)};
      },
      moveUntil: async () => assert.fail('no walk for an actor within reach')}});
    await driver.helpers.followUntil({root: repository}, {role: 'solo'}, 'hunter', 9000);
    assert.deepEqual(calls, ['wait']);
  });
});

// 07-31 Run 3 F48: the first aimed request was Accepted at Elapsed 6 367; the second, at 7 496 (inside the 1 200 ms
// bow interval), came back Cooldown and no arrow flew.
test('AimedAttack_WithinBowInterval_WaitsAndJudgesTheStatus', async t => {
  const {bowIntervalMs} = solo.helpers;
  await t.test('the bow interval is the IT-07 attack interval', () => {
    assert.equal(bowIntervalMs(require('./camp-headless.cjs').helpers.content(repository)), 1200);
  });
  const stand = (Elapsed, runAction) => ({...standRow(1000, []), runAction, survivors: {...standRow(1000, []).survivors,
    World: {...standRow(1000, []).survivors.World, Elapsed}}});
  const drive = (statuses, seed = {aimedAt: 6367}) => {
    const calls = [];
    let elapsed = 7496, sequence = 12;
    const stubRun = {...rendered,
      committed: async (peer, predicate, label, minimum) => {
        if (label === 'survivor before the aimed arrow') {
          return {drawFrame: 100, input: stand(elapsed, {sequence, kind: 'fixture-attack', status: 'Accepted'})};
        }
        assert.equal(predicate(stand(elapsed, {sequence, kind: 'fixture-attack', status: 'Accepted'})), false,
          'the earlier receipt');
        assert.equal(predicate(stand(elapsed, {sequence: sequence + 1, kind: 'select', status: 'Ready'})), false);
        const status = statuses.shift();
        sequence++;
        calls.push('receipt ' + status + ' ' + minimum);
        return {drawFrame: 101, input: stand(elapsed, {sequence, kind: 'fixture-attack', status})};
      },
      fixture: async (state, peer, request) => { calls.push(request.action + ' ' + request.Survivor); }};
    const camp7Stub = {helpers: {...require('./camp-headless.cjs').helpers,
      waitCamp: async (state, peer, predicate, label) => {
        const after = Number(label.split(' ').at(-1));
        assert.equal(predicate(stand(after + 1199)), false, label);
        assert.equal(predicate(stand(after + 1200)), true, label);
        elapsed = after + 1200;
        calls.push('wait ' + elapsed);
        return stand(elapsed);
      }}};
    const driver = loadWith(soloFile, {'./survivors-rendered.cjs': stubRun, './camp-headless.cjs': camp7Stub});
    const state = {root: repository, ...seed};
    return {calls, state, aim: () => driver.helpers.aimedAttack(state, {role: 'solo'}, 'me')};
  };
  await t.test('the Run 3 second request first waits out the interval from the accepted first', async () => {
    const {calls, state, aim} = drive(['Accepted']);
    await aim();
    assert.deepEqual(calls, ['wait 7567', 'fixture-attack me', 'receipt Accepted 100']);
    assert.equal(state.aimedAt, 7567);
    assert.deepEqual(state.aimed.map(entry => entry.status), ['Accepted']);
  });
  // Repair-9 WR-01: after the full interval wait a Cooldown can only be a game cooldown defect; it is not retried.
  await t.test('a Cooldown receipt after the interval wait fails without a second request', async () => {
    const {calls, state, aim} = drive(['Cooldown', 'Accepted']);
    await assert.rejects(aim(), {message: 'CAMP_BOW_COOLDOWN fixture-attack refused at Elapsed 7567 after the'
      + ' accepted one at 6367 and a 1200 ms wait'});
    assert.deepEqual(calls, ['wait 7567', 'fixture-attack me', 'receipt Cooldown 100']);
    assert.equal(state.aimedAt, 6367, 'a refused request does not move the interval');
    assert.deepEqual(state.aimed.map(entry => entry.status), ['Cooldown']);
  });
  // Repair-10 IN-01: the session's first request is sent without a wait; its Cooldown names neither an earlier
  // acceptance nor a wait.
  await t.test('a Cooldown on the first request says it was the first, with no wait', async () => {
    const {calls, state, aim} = drive(['Cooldown'], {});
    const error = await aim().then(() => assert.fail('a first-request Cooldown must fail'), caught => caught);
    assert.equal(error.message, 'CAMP_BOW_COOLDOWN fixture-attack refused at Elapsed 7496 on the session\'s first'
      + ' aimed request, with no earlier acceptance and no wait');
    assert.doesNotMatch(error.message, /accepted one at|ms wait|undefined/);
    assert.deepEqual(calls, ['fixture-attack me', 'receipt Cooldown 100']);
    assert.equal(state.aimedAt, undefined, 'a refused first request records no acceptance');
    assert.deepEqual(state.aimed.map(entry => entry.status), ['Cooldown']);
  });
  await t.test('an Accepted first request is sent without a wait', async () => {
    const {calls, state, aim} = drive(['Accepted'], {});
    await aim();
    assert.deepEqual(calls, ['fixture-attack me', 'receipt Accepted 100']);
    assert.equal(state.aimedAt, 7496);
  });
  await t.test('another refusal fails', async () => {
    await assert.rejects(drive(['Blocked']).aim(), /CAMP_PRECONDITION fixture-attack Blocked/);
  });
  await t.test('the danger record requires every aimed request Accepted', () => {
    const {allAimedAccepted} = solo.helpers;
    const accepted = [{status: 'Accepted', Elapsed: 6367}, {status: 'Accepted', Elapsed: 7567}];
    assert.equal(allAimedAccepted(accepted), accepted);
    assert.throws(() => allAimedAccepted([...accepted, {status: 'Cooldown', Elapsed: 8000}]),
      /CAMP_AIMED_REFUSED .*Cooldown/);
    assert.throws(() => allAimedAccepted([]), /CAMP_AIMED_REFUSED/);
    assert.throws(() => allAimedAccepted(undefined), /CAMP_AIMED_REFUSED/);
  });
});

// Run 8a3e9e14 of 2026-12-26: the arrow accepted at Elapsed 44 783 hit at once, and the next one was asked at 45 867,
// 1 084 ms later. The bow (1 200 ms) refused it, and the driver waited 15 s for an arrow that never flew.
test('StructureAttack_WithinBowInterval_WaitsAndJudgesTheStatus', async t => {
  const target = 'right.wall.1', kind = 'fixture-structure-attack';
  const drive = ({at = 45_867, seed = {aimedAt: 44_783}, refuse = false} = {}) => {
    const calls = [];
    let bowOf, elapsed = at, health = 228, sequence = 21, status = 'Accepted', availableAt = seed.aimedAt === undefined ? 0
      : seed.aimedAt + 1200;
    const row = () => ({runAction: {sequence, kind, status}, survivors: {control: 'me', World: {Elapsed: elapsed,
      Sites: [{Id: target, X: 20_530, Health: health, State: health > 0 ? 'Completed' : 'Destroyed'}], People: [],
      Actors: [{Id: 'fixture.camp.ranged', X: 32_000, Hostile: true}]}}});
    const stubRun = {...rendered,
      last: () => ({drawFrame: 100, input: row()}),
      committed: async (peer, predicate) => {
        const draw = {drawFrame: 101, input: row()};
        assert(predicate(draw.input), 'the receipt of the new request');
        calls.push('receipt ' + status);
        return draw;
      },
      fixture: async (state, peer, request) => {
        calls.push(request.action + ' ' + (request.Target) + ' at ' + elapsed);
        sequence++;
        if (peer.previousSession !== bowOf) [bowOf, availableAt] = [peer.previousSession, 0];
        status = refuse || elapsed < availableAt ? 'Cooldown' : 'Accepted';
        if (status === 'Accepted') { availableAt = elapsed + 1200; health -= 22; }
      }};
    const camp7Stub = {helpers: {...require('./camp-headless.cjs').helpers,
      waitCamp: async (state, peer, predicate, label) => {
        for (const from = elapsed; !predicate(row()); elapsed++) {
          if (elapsed - from > 15_000) throw new Error('CAMP_WAIT ' + label);
        }
        return row();
      }}};
    const driver = loadWith(soloFile, {'./survivors-rendered.cjs': stubRun, './camp-headless.cjs': camp7Stub});
    const state = {root: repository, ...seed};
    return {calls, state, shoot: (count, peer = {role: 'solo'}) =>
      driver.helpers.structureAttack(state, peer, target, count)};
  };
  await t.test('the recorded second arrow waits out the interval from the accepted first', async () => {
    const {calls, state, shoot} = drive();
    const shots = await shoot(1);
    assert.deepEqual(calls, [kind + ' ' + target + ' at 45983', 'receipt Accepted']);
    assert.deepEqual(shots, [{before: 228, after: 206, state: 'Completed'}]);
    assert.equal(state.aimedAt, 45_983);
  });
  await t.test('each arrow of one call waits for the one before', async () => {
    const {calls, shoot} = drive({at: 1000, seed: {}});
    await shoot(3);
    assert.deepEqual(calls.filter(call => call.startsWith(kind)), [1000, 2200, 3400].map(at => kind + ' ' + target
      + ' at ' + at), 'the first arrow of a session waits for nothing');
  });
  await t.test('a refused arrow fails at once instead of a wait for its impact', async () => {
    await assert.rejects(drive({refuse: true}).shoot(1), {message: 'CAMP_BOW_COOLDOWN ' + kind + ' refused at Elapsed'
      + ' 45983 after the accepted one at 44783 and a 1200 ms wait'});
  });
  await t.test('a new session has a new stand-in, and its first arrow waits for nothing', async () => {
    const {calls, state, shoot} = drive({at: 9000, seed: {}});
    const peer = {role: 'solo', previousSession: 'first'};
    await shoot(1, peer);
    assert.equal(state.aimedAt, 9000);
    peer.previousSession = 'second';
    await shoot(1, {...peer});
    assert.equal(calls.filter(call => call.startsWith(kind)).length, 2);
    assert.match(calls.find((call, index) => index > 1 && call.startsWith(kind)), / at 9000$/);
  });
});

// The stand-in has one bow, so no window driver sends an arrow past the shared wait and the shared receipt.
test('RangedStandIn_EveryArrow_GoesThroughBowRequest', () => {
  const direct = /run\.fixture\([^;]*(?:fixture-structure-attack|fixture\.camp\.ranged|mainArrow)/;
  assert.match("await run.fixture(state, peer, {action: 'fixture-attack',\n Target: 'fixture.camp.ranged'});", direct);
  for (const name of ['camp-solo.cjs', 'camp-lan.cjs', 'campaign-solo.cjs', 'campaign-lan.cjs', 'campaign-window.cjs']) {
    assert.doesNotMatch(fs.readFileSync(path.join(__dirname, name), 'utf8'), direct, name);
  }
});

// Repair-12 review repair12R-WR-01: a simulated host and guest-1 at left.wall.1, drawn frame by frame; a click lands on
// the draw that follows its delivery. The host's order reaches the guest's panel `lag` frames after it commits;
// `hostStatus` is the receipt status of the host's sent order (only Accepted commits it). `focus` mirrors run.focus:
// the accepted draw lies at least two past the last draw once the foreground is set (repair13R-IN-02).
function contestWorld({hostDrops = false, foreignOrder = false, staleSends = false, hostStatus = 'Accepted', lag = 2}
  = {}) {
  const build = 'SitePanel/SitePanels/SiteBody/SiteColumn/Order_camp-build';
  const pending = rendered.copy('camp.pending.order');
  const world = {frame: 2060, foreground: null, ordered: null, host: 8, guest: 11, guestPending: false};
  const history = {host: [], 'guest-1': []};
  const calls = [];
  const sees = role => world.ordered !== null && (role === 'host' || world.frame >= world.ordered + lag);
  const draw = role => {
    const order = sees(role);
    const controls = order ? [placedAt('SitePanel/SitePanels/SiteBody/SiteColumn/WorkHeading', 'Paid work', 824, 310,
      1240, 334)] : [placedAt(build, 'Build Wall · 20 money', 824, 309, 1240, 357, {interactive: true})];
    if (role === 'guest-1' && world.guestPending) {
      controls.push(placedAt('SitePanel/SitePanels/SiteFeedback', pending, 824, 576, 1240, 624));
    }
    const runAction = role === 'host' ? {kind: world.host > 8 ? 'camp-build' : 'move', sequence: world.host,
      status: world.host > 8 ? hostStatus : 'Accepted'} : {kind: world.guest > 11 ? 'camp-build' : 'move',
      sequence: world.guest, status: 'Accepted'};
    return {drawFrame: world.frame, focused: world.foreground === role, controls,
      input: {runAction, order: order ? 'Construction' : null}};
  };
  const step = () => {
    world.frame += 1;
    for (const role of Object.keys(history)) history[role].push(draw(role));
  };
  step();
  const last = peer => history[peer.role].at(-1);
  const stub = {...rendered,
    async focus(state, peer) {
      calls.push('focus ' + peer.role);
      world.foreground = peer.role;
      const mark = last(peer).drawFrame;
      return stub.after(peer, frame => frame.focused, 'owned foreground', mark + 1);
    },
    async after(peer, predicate, label, before = 0) {
      if (label !== 'owned foreground') calls.push('after ' + label);
      for (let count = 0; count < 300; count++) {
        step();
        const frame = last(peer);
        if (frame.drawFrame > before && predicate(frame)) return frame;
      }
      throw new Error('RENDERED_DEADLINE ' + peer.role + ' ' + label);
    },
    async click(state, peer, point) {
      calls.push('click ' + peer.role + ' ' + point.x + ',' + point.y);
      step();
      const hit = last(peer).controls.some(entry => entry.path === build && entry.disabled === false);
      if (peer.role === 'host' && foreignOrder) world.ordered = world.frame;
      else if (peer.role === 'host' && hit && !hostDrops) {
        if (hostStatus === 'Accepted') world.ordered = world.frame;
        world.host = 9;
      }
      if (peer.role === 'guest-1' && (hit || staleSends)) {
        world.guestPending = true;
        world.guest = 12;
      }
    }};
  const receipt = async (state, peer, kind, before, label) => {
    const row = history[peer.role].findLast(frame => frame.input.runAction.kind === kind
      && frame.input.runAction.sequence > before.runAction.sequence);
    if (!row) throw new Error('SUBJECT_TIMEOUT ' + label);
    return row.input;
  };
  const headlessDriver = require('./survivors-headless.cjs');
  const driver = loadWith(lanRenderedFile, {'./survivors-rendered.cjs': stub,
    './survivors-headless.cjs': {...headlessDriver, helpers: {...headlessDriver.helpers, receipt}},
    '../../tools/lan-checks/rendered.cjs': {draws: peer => history[peer.role]}});
  const contest = () => driver.helpers.contested({}, [{role: 'host'}, {role: 'guest-1'}], build, 'camp-build',
    'camp.pending.order', frame => frame.input.order === 'Construction', {quietFrames: 5, quietMs: 0});
  return {build, world, history, calls, contest};
}

// 07-31 Run 3 F49 (each peer focused before its click) and Run 4 F54 (a late click indistinguishable from a lost one).
test('Contested_OrderedContest_EachOutcomeProvenFromTheDraws', async t => {
  await t.test('both read Build enabled, the host orders, the guest clicks only once its panel shows the order',
    async () => {
      const {build, calls, contest} = contestWorld();
      const [won, lost] = await contest();
      assert.deepEqual(calls, ['focus guest-1', 'after guest-1 resting draw with ' + build, 'focus host',
        'after host resting draw with ' + build, 'click host 1032,333', 'after host click outcome on ' + build,
        'after guest-1 view corrected after the winner commit', 'focus guest-1',
        'after guest-1 focused corrected draw before the stale click', 'click guest-1 1032,333',
        'after guest-1 quiet after the stale click']);
      assert.equal(won.sent, true);
      assert.equal(won.receipt.runAction.status, 'Accepted');
      assert.equal(won.resting.focused, true);
      assert.equal(lost.sent, false);
      assert.equal(lost.resting.focused, true);
      assert(lost.resting.drawFrame < won.decided, 'the guest read Build enabled before the host ordered');
      assert(lost.corrected > won.decided && lost.clicked >= lost.corrected && lost.clicked >= lost.refocused);
      assert(lost.quiet[1] - lost.quiet[0] + 1 >= 5);
      const record = require('./camp-lan.cjs').helpers.clickRecord(lost);
      assert.deepEqual([record.role, record.enabled, record.sent, record.restingFocused, record.receipt],
        ['guest-1', true, false, true, null]);
    });
  await t.test('a winner click the game never handled fails instead of passing as unsent', async () => {
    await assert.rejects(contestWorld({hostDrops: true}).contest(), /^Error: CAMP_CONTEST host click not handled$/);
  });
  // 07-29 1E-IN-06 (formerly `winnerIndexOf`): a contest without an accepted winner fails with CAMP_CONTEST before any
  // loser is judged.
  await t.test('a winner request that is sent but denied fails before the loser clicks', async () => {
    const {calls, contest} = contestWorld({hostStatus: 'OrderInProgress'});
    await assert.rejects(contest(), /^Error: CAMP_CONTEST host camp-build OrderInProgress$/);
    assert(!calls.some(call => call.startsWith('click guest-1')), 'the loser never clicks');
  });
  await t.test('a winner control removed by another order fails with the deciding frame', async () => {
    await assert.rejects(contestWorld({foreignOrder: true}).contest(), /^Error: CAMP_CONTEST host click not handled at/);
  });
  await t.test('a stale click that sends a request fails', async () => {
    await assert.rejects(contestWorld({staleSends: true}).contest(), /^Error: CAMP_CONTEST guest-1 stale click sent at/);
  });
  await t.test('a late order arrival only delays the stale click', async () => {
    const {contest} = contestWorld({lag: 40});
    const [won, lost] = await contest();
    assert(lost.corrected >= won.decided + 39);
  });
});

// Repair-12 review repair12R-WR-01 on the Run 4 guest-1 draws: focused true at 2068 (before its focus request), false
// at 2069-2070, true from 2071, Build enabled through 2072 and gone at 2073. The old driver read the resting draw 2069
// and judged its click unsent at 2073, a pass that a lost click would also have produced.
test('Contested_Run4GuestDraws_OldPassIsNowAFailure', async t => {
  const {restingFor, inert, decision} = require('./camp-lan.cjs').helpers;
  const build = 'SitePanel/SitePanels/SiteBody/SiteColumn/Order_camp-build';
  const pending = rendered.copy('camp.pending.order');
  const enabled = placedAt(build, 'Build Wall · 20 money', 824, 309, 1240, 357, {interactive: true});
  const move = {kind: 'move', status: 'Accepted', sequence: 11};
  const run4 = [[2068, true, true], [2069, false, true], [2070, false, true], [2071, true, true], [2072, true, true],
    [2073, true, false]].map(([drawFrame, focused, shown]) => ({drawFrame, focused, input: {runAction: move},
    controls: shown ? [enabled] : [placedAt(build.replace('Order_camp-build', 'WorkHeading'), 'Paid work', 824, 310,
      1240, 334)]}));
  await t.test('an unfocused draw is no resting draw', () => {
    assert.deepEqual(run4.filter(draw => restingFor(draw, build)).map(draw => draw.drawFrame), [2068, 2071, 2072]);
  });
  await t.test('a click read from a draw with Build enabled is not provably inert', () => {
    assert.deepEqual(run4.filter(draw => inert(draw, build, enabled)).map(draw => draw.drawFrame), [2073]);
    const button = placedAt('SitePanel/SitePanels/CloseSite', 'Close site', 824, 320, 1240, 350, {interactive: true});
    assert.equal(inert({...run4[5], controls: [...run4[5].controls, button]}, build, enabled), false,
      'another enabled button under the point');
    assert.equal(inert({...run4[5], controls: [...run4[5].controls, {...button, disabled: true}]}, build, enabled),
      true, 'a disabled one reaches nothing');
  });
  await t.test('the old unsent outcome is now a winner click not handled', () => {
    assert.deepEqual(decision(run4.slice(2), build, 'camp-build', pending, 11), {sent: false, drawFrame: 2073});
  });
  // Repair-13 review repair13R-IN-02: the accepted focused draw is at least two past the last draw on disk once the
  // driver acknowledged the foreground, so a stale focused draw flushed around the request is never taken.
  // A focus that comes ends its wait at once, so it has the normal limit and a slow PC cannot fail it. Only a focus that
  // must never come waits for its whole limit, and that one is short.
  const focusPeer = (t, limit = 12_000) => {
    const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-camp-focus-'));
    t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
    const peer = {role: 'guest-1', pid: 14040, nonce: 'nonce-1', profile: 'profile-1', directory, budget: () => limit};
    const write = ([drawFrame, focused]) => fs.appendFileSync(path.join(directory, 'draws.ndjson'), JSON.stringify({
      pid: peer.pid, nonce: peer.nonce, role: peer.role, profile: peer.profile, drawn: true, drawFrame, focused,
      controls: [], input: {}}) + '\n');
    const timers = [];
    t.after(() => timers.forEach(clearTimeout));
    // `during` is flushed before the acknowledgement, `later` after it, 20 ms apart.
    const input = (during, later) => ({async send(target, request) {
      assert.equal(request.action, 'focus');
      during.forEach(write);
      later.forEach((row, index) => timers.push(setTimeout(() => write(row), 20 * (index + 1))));
      return {focused: true};
    }});
    return {peer, write, input};
  };
  await t.test('run.focus no longer takes the focused draw drawn before its request', async t => {
    const {peer, write, input} = focusPeer(t);
    write([2068, true]);
    const focused = await rendered.focus({input: input([], [[2069, false], [2070, false], [2071, true]])}, peer);
    assert.equal(focused.drawFrame, 2071);
  });
  await t.test('stale focused draws flushed around the request fail the focus', async t => {
    const {peer, write, input} = focusPeer(t, 400);
    write([2067, true]);
    // 2068 is flushed before the acknowledgement and 2069 is the first draw after the mark (2068); both still carry
    // the focus the peer held before, and no later draw is focused.
    await assert.rejects(rendered.focus({input: input([[2068, true]], [[2069, true], [2070, false]])}, peer),
      /^Error: RENDERED_DEADLINE guest-1 owned foreground$/);
  });
  await t.test('the first focused draw two past the mark is taken', async t => {
    const {peer, write, input} = focusPeer(t);
    write([2067, true]);
    const focused = await rendered.focus({input: input([[2068, true]], [[2069, true], [2070, false], [2071, true]])},
      peer);
    assert.equal(focused.drawFrame, 2071);
  });
});

// The draws after a click decide whether it sent a request (`decision`, used by `contested` for the winner's click).
// On the Run 4 guest-1 draws (07-31 F54) Build is enabled through 2072 and gone at 2073, so a winner reading them is
// decided unsent at 2073 and fails as not handled (`Contested_Run4GuestDraws_OldPassIsNowAFailure`); which of the
// click and the order came first in Run 4 is an inference, not a proven order (07-RENDERED-EVIDENCE, repair-12).
test('Decision_DrawsAfterTheClick_DecideSent', async t => {
  const {decision} = require('./camp-lan.cjs').helpers;
  const build = 'SitePanel/SitePanels/SiteBody/SiteColumn/Order_camp-build';
  const pending = rendered.copy('camp.pending.order');
  const draw = (drawFrame, runAction, controls) => ({drawFrame, input: {runAction}, controls});
  const enabled = placedAt(build, 'Build Wall · 20 money', 832, 317, 1232, 349);
  const move = {kind: 'move', status: 'Accepted', sequence: 11};
  await t.test('the control gone with no pending copy and no newer receipt decides unsent at that draw', () => {
    const later = [draw(2070, move, [enabled]), draw(2071, move, [enabled]), draw(2072, move, [enabled]),
      draw(2073, move, [])];
    assert.deepEqual(decision(later, build, 'camp-build', pending, 11), {sent: false, drawFrame: 2073});
    assert.equal(decision(later.slice(0, 3), build, 'camp-build', pending, 11), null, 'still enabled: undecided');
  });
  await t.test('a sent guest click draws the pending copy before its receipt', () => {
    const later = [draw(2070, move, [enabled]), draw(2071, move, [{...enabled, text: pending, disabled: true}]),
      draw(2074, move, [])];
    assert.deepEqual(decision(later, build, 'camp-build', pending, 11), {sent: true, drawFrame: 2071});
    const feedback = placedAt('SitePanel/SitePanels/SiteBody/SiteColumn/Feedback', pending, 832, 360, 1232, 380);
    assert.deepEqual(decision([draw(2071, move, [feedback])], build, 'camp-build', pending, 11),
      {sent: true, drawFrame: 2071}, 'the pending copy in the panel feedback');
  });
  await t.test('the host draws its own receipt with no pending copy (Run 4 host frame 2131)', () => {
    const accepted = {kind: 'camp-build', status: 'Accepted', sequence: 9};
    assert.deepEqual(decision([draw(2131, accepted, [])], build, 'camp-build', pending, 8),
      {sent: true, drawFrame: 2131});
    assert.deepEqual(decision([draw(2131, accepted, [])], build, 'camp-build', pending, 9),
      {sent: false, drawFrame: 2131}, 'a receipt no newer than the resting draw is not this click');
    assert.deepEqual(decision([draw(2131, {...accepted, kind: 'camp-sell'}, [])], build, 'camp-build', pending, 8),
      {sent: false, drawFrame: 2131}, 'another kind is not this click');
  });
  await t.test('a control disabled or hidden after the click means no request', () => {
    assert.deepEqual(decision([draw(10, move, [{...enabled, disabled: true}])], build, 'camp-build', pending, 11),
      {sent: false, drawFrame: 10});
    assert.deepEqual(decision([draw(10, move, [{...enabled, visible: false}])], build, 'camp-build', pending, 11),
      {sent: false, drawFrame: 10});
    assert.equal(decision([], build, 'camp-build', pending, 11), null);
  });
});

// 07-31 Run 4 F51: the recruit's row `Survivor_survivor-09` drew text "" (tooltip "Survivor 9"); its name is the
// child label `@Label@963`, its activity `@Label@964`.
test('PersonShows_RowWithoutText_ReadsItsLabels', () => {
  const {personShows} = solo.helpers;
  const row = 'CampWindow/CampPanels/CampContent/JobPeople/PeopleRows/Survivor_survivor-09';
  const shown = (extra = []) => ({controls: [placedAt(row, '', 40, 359, 488, 423, {tooltip: 'Survivor 9',
    interactive: true}), placedAt(row + '/Activity', 'Waiting for equipment', 52, 396, 476, 415),
  placedAt(row + '/Name', 'Survivor 9', 52, 366, 476, 390), ...extra]});
  assert.equal(personShows(shown(), 'survivor-09', 'Survivor 9'), true, 'Run 4 draw 565');
  assert.equal(personShows(shown(), 'survivor-09', 'Survivor 1'), false, 'an exact name, not a prefix');
  assert.equal(personShows(shown(), 'survivor-10', 'Survivor 9'), false, 'another row');
  assert.equal(personShows(shown(), 'survivor-09', 'Waiting for equipment'), true, 'the activity too');
  const hidden = shown();
  hidden.controls[0] = {...hidden.controls[0], visible: false};
  assert.equal(personShows(hidden, 'survivor-09', 'Survivor 9'), false, 'the row itself must be drawn');
  const nested = {controls: [shown().controls[0], placedAt(row + '/Inner/Name', 'Survivor 9', 52, 366, 476, 390)]};
  assert.equal(personShows(nested, 'survivor-09', 'Survivor 9'), false, 'only a direct child label');
});

// 07-31 Run 4 F52: the damaged tier-3 Main tab drew `MainOrder_camp-repair` (`Repair to full health · 400 money`,
// disabled for `Need 400 carried money; you carry 0.`) and `MainOrder_camp-upgrade` (`Highest tier reached.`,
// disabled); the old predicate wanted exactly one MainOrder_ control.
test('RepairQuote_DamagedTier3_OneEnabledRepairBesideTheHighestTierBlock', () => {
  const {repairQuote} = solo.helpers;
  const main = 'CampWindow/CampPanels/CampContent/';
  const explain = rendered.copy('camp.explain.repair');
  const highest = rendered.copy('camp.blocked.highest-tier');
  const quote = ({repairDisabled = false, upgrade = highest, explained = true, extra = []} = {}) => ({controls: [
    placedAt(main + 'MainOrder_camp-repair', 'Repair to full health · 400 money', 600, 400, 1000, 440,
      {disabled: repairDisabled}),
    placedAt(main + 'MainOrder_camp-upgrade', upgrade, 600, 460, 1000, 500, {disabled: true}),
    ...(explained ? [placedAt(main + 'MainOrderNote_camp-repair', explain, 600, 440, 1000, 456)] : []), ...extra]});
  assert.equal(repairQuote(quote(), 400), true, 'the Accepted repair beside the Run 4 upgrade block');
  assert.equal(repairQuote(quote({repairDisabled: true, explained: false}), 400), false, 'Run 4 draw 1639');
  assert.equal(repairQuote(quote(), 10), false, 'another fee');
  assert.equal(repairQuote(quote({upgrade: 'Upgrade to tier 4 · 900 money'}), 400), false,
    'a disabled upgrade block with another text');
  assert.equal(repairQuote(quote({extra: [placedAt(main + 'MainOrder_camp-x', 'X · 5 money', 600, 520, 1000, 560)]}),
    400), false, 'a second enabled order');
  assert.equal(repairQuote(quote({explained: false}), 400), false, 'no repair explanation');
  // Repair-12 review repair12R-WR-02: the HighestTier block is required, once and disabled.
  const without = quote();
  without.controls = without.controls.filter(entry => !entry.path.endsWith('/MainOrder_camp-upgrade'));
  assert.equal(repairQuote(without, 400), false, 'the upgrade block missing');
  const twice = quote({extra: [placedAt(main + 'MainOrder_camp-upgrade', highest, 600, 520, 1000, 560,
    {disabled: true})]});
  assert.equal(repairQuote(twice, 400), false, 'two upgrade blocks');
  const unknown = quote();
  unknown.controls = unknown.controls.map(entry => entry.path.endsWith('/MainOrder_camp-upgrade')
    ? {...entry, disabled: undefined} : entry);
  assert.equal(repairQuote(unknown, 400), false, 'an upgrade block not drawn as disabled');
});

// Repair-12 review repair12R-IN-02: a missing repair row withdrew nothing (topUp with an undefined fee) and failed only
// at the shot deadline; the fee is now checked before any withdrawal.
test('RepairFee_MissingOrOtherPrice_FailsWithItsCode', () => {
  const {repairFee} = solo.helpers;
  const rules = {structures: {tiers: [{structureId: 'main-3', repairFee: 400}]}, buildings: {tiers: []}};
  const row = rows => ({survivors: {Views: {camp: {Header: {}, Rows: rows}}}});
  const repair = (price, target = 'main') => ({Kind: 'camp-repair', TargetId: target, Status: 'Accepted', Price: price});
  assert.equal(repairFee(row([repair(400)]), rules), 400);
  assert.throws(() => repairFee(row([]), rules), /^Error: CAMP_REPAIR_PRICE missing camp-repair main row$/);
  assert.throws(() => repairFee(row([repair(400, 'left.wall.1')]), rules), /CAMP_REPAIR_PRICE missing/);
  assert.throws(() => repairFee(row([repair(null)]), rules), /CAMP_REPAIR_PRICE missing/);
  assert.throws(() => repairFee(row([repair(10)]), rules), /CAMP_REPAIR_PRICE 10 is not the fixed fee 400/);
});

// 07-31 Run 4 F53: guest-1 (the unsent loser) drew `No Meat in the stash.` in SaleFeedback from draw 335 on; fruit and
// berries remained, so the all-stock-zero heading never appeared.
test('SoldOut_SelectedFoodEmpty_IsTheCorrectedView', () => {
  const {soldOut} = require('./camp-lan.cjs').helpers;
  const content = 'CampWindow/CampPanels/CampContent/';
  const foods = (meat) => [{DefinitionId: 'IT-10', Stock: meat}, {DefinitionId: 'IT-09', Stock: 10},
    {DefinitionId: 'IT-08', Stock: 20}, {DefinitionId: 'IT-28', Stock: 10}];
  const view = ({meat = 0, feedback = 'camp.food.empty.selected', text = 'No Meat in the stash.',
    disabled = true} = {}) => ({input: {campWindow: {Open: true, Tab: 'Food', Feedback: feedback},
    survivors: {Views: {camp: {Header: {Foods: foods(meat)}}}}},
  controls: [placedAt(content + 'SellButton', 'Sell 0 × Meat · 0 money', 900, 500, 1100, 540, {disabled}),
    placedAt(content + 'SaleFeedback', text, 840, 560, 1240, 580)]});
  const stock = require('./camp-headless.cjs').helpers.foodStock;
  assert.equal(stock(view().input, 'IT-10'), 0, 'the fixture shape reads as stock 0');
  assert.equal(soldOut(view(), 'IT-10'), true, 'Run 4 guest-1 draw 337');
  assert.equal(soldOut(view({meat: 7}), 'IT-10'), false);
  assert.equal(soldOut(view({disabled: false}), 'IT-10'), false);
  assert.equal(soldOut(view({feedback: 'camp.food.clamped'}), 'IT-10'), false);
  assert.equal(soldOut(view({text: 'No food in the shared stash.'}), 'IT-10'), false);
});

// 07-31 Run 3 F50: the guest's workspace request 6 (Ready) was taken for a denied quick withdrawal, and its bag
// press (draw 905) landed while the quick request 7 showed `Moving item…`.
test('QuickWithdraw_PendingRequest_NotDeniedAndNotPressed', async t => {
  const {quickDenied, requestPending} = solo.helpers;
  await t.test('only a later quick receipt that did not apply is a denial', () => {
    const action = runAction => ({runAction});
    assert.equal(quickDenied(action({sequence: 6, kind: 'workspace', status: 'Ready'}), 5), false, 'Run 3 draw 900');
    assert.equal(quickDenied(action({sequence: 7, kind: 'quick', status: 'Applied'}), 5), false, 'Run 3 draw 910');
    assert.equal(quickDenied(action({sequence: 7, kind: 'quick', status: 'NoSpace'}), 5), true);
    assert.equal(quickDenied(action({sequence: 5, kind: 'quick', status: 'NoSpace'}), 5), false, 'an earlier receipt');
    assert.equal(quickDenied({}, 5), false);
  });
  const feedback = (pathName, text) => placedAt('InventoryWorkspace/InventoryPanels/' + pathName, text, 840, 600,
    1240, 630);
  await t.test('the pending feedback of the Run 3 draws holds the press back', () => {
    const moving = 'Moving item…';
    assert.equal(requestPending({controls: [feedback('NearbyFeedback', moving)]}), true, 'Run 3 draws 903-909');
    assert.equal(requestPending({controls: [feedback('NearbyFeedback', 'Opening inventory…')]}), true, 'a select');
    assert.equal(requestPending({controls: [feedback('NearbyFeedback', 'Opening stash page…')]}), true, 'a browse');
    assert.equal(requestPending({controls: [feedback('@Label@412', moving)]}), true, 'the workspace feedback label');
    assert.equal(requestPending({controls: [feedback('@Label@412', 'Consuming food…')]}), true);
    assert.equal(requestPending({controls: [feedback('NearbyFeedback', '')]}), false, 'Run 3 draw 910');
    assert.equal(requestPending({controls: [feedback('CarriedStorage/Rows/@Label@685', 'Opening inventory…')]}),
      false, 'a container label, not the request feedback');
    assert.equal(requestPending({controls: [{...feedback('NearbyFeedback', moving), visible: false}]}), false);
  });
  // Repair-9 IN-02: Run 3 guest-1 draw 898's `@Label@646` (x 824-1238, the nearby column) was the nearby selector's
  // placeholder, not a request; select and browse texts never reach the workspace feedback label.
  await t.test('the nearby-selector placeholder is not a pending request', () => {
    const placeholder = placedAt('InventoryWorkspace/InventoryPanels/@Label@646', 'Opening inventory…', 824, 207,
      1238, 634);
    assert.equal(requestPending({controls: [placeholder]}), false, 'Run 3 draw 898');
    assert.equal(requestPending({controls: [{...placeholder, text: 'Opening stash page…'}]}), false);
    assert.equal(requestPending({controls: [placeholder, feedback('NearbyFeedback', 'Moving item…')]}), true);
  });
});

// 07-31 Run 3 F44: a horizontal track click took its point from the bar's full rect and skipped the clipping
// ancestors; it now stays in the part of the bar they leave visible, like the vertical branch, and a refused point
// reports the bar's geometry.
test('ClickPoint_HorizontalTrack_StaysInsideTheVisibleBar', async t => {
  const {clickPoint, pointDetail} = require('../../tools/asset-pipeline/scenarios.cjs');
  // The click point before the repair, kept here to show which calls change.
  const before = (bounds, clips, {firstRow = false, scrollPage = 0, across = false} = {}) => {
    const {origin, width, height} = bounds;
    const xOffset = across ? (scrollPage > 0 ? width - 18 : 12) : firstRow ? Math.min(width / 2, 24) : width / 2;
    const yOffset = across ? height / 2 : scrollPage ? (scrollPage > 0 ? height - 18 : 12)
      : firstRow ? Math.min(height / 2, 12) : height / 2;
    const shown = firstRow || across ? [] : clips;
    const scenarios = require('../../tools/asset-pipeline/scenarios.cjs');
    const span = scrollPage || firstRow ? null : scenarios.visibleSpan(bounds, shown);
    const columns = firstRow || across ? null : scenarios.visibleColumns(bounds, shown);
    const track = scrollPage && !across ? scenarios.visibleSpan(bounds, shown) : null;
    const x = Math.floor(columns && columns.right > columns.left ? (columns.left + columns.right) / 2
      : origin[0] + xOffset);
    const y = Math.floor(span && span.bottom > span.top ? (span.top + span.bottom) / 2
      : track ? (scrollPage > 0 ? Math.min(origin[1] + yOffset, track.bottom - 8)
        : Math.max(origin[1] + yOffset, track.top + 8)) : origin[1] + yOffset);
    return {x, y};
  };
  // The Run 3 lead: the Settings Viewport bar starts at x 840 and runs past the library frame's right edge (about
  // 1 250), where LibraryScroll clips it. The bar's own length was not recorded; 600 px stands for one past 1 280.
  const library = {origin: [839, 302], width: 411, height: 400};
  const bar = {origin: [840, 600], width: 600, height: 12};
  await t.test('the Run 3 shape: the old point leaves the client, the new one stays in the visible bar', () => {
    assert.deepEqual(before(bar, [library], {scrollPage: 1, across: true}), {x: 1422, y: 606});
    const right = clickPoint(bar, [library], {scrollPage: 1, across: true});
    assert.deepEqual(right, {x: 1242, y: 606});
    assert(right.x < library.origin[0] + library.width && right.x < 1280);
    assert.deepEqual(clickPoint(bar, [library], {scrollPage: -1, across: true}), {x: 852, y: 606});
  });
  await t.test('across the bar the point is the middle of its visible part', () => {
    const low = {origin: [839, 302], width: 411, height: 302};
    assert.deepEqual(clickPoint(bar, [low], {scrollPage: 1, across: true}), {x: 1242, y: 602});
  });
  await t.test('every other call keeps its point (the callers in hub-smoke, survivors/camp inspection)', () => {
    const shapes = [];
    for (const width of [12, 40, 405, 1200]) for (const height of [12, 48, 600]) for (const x of [-400, 0, 839, 1100]) {
      for (const y of [-200, 0, 382, 700]) shapes.push({origin: [x, y], width, height});
    }
    const clipSets = [[], [library], [library, {origin: [0, 0], width: 1280, height: 720}],
      [{origin: [949, 294], width: 600, height: 290}]];
    let compared = 0;
    for (const bounds of shapes) for (const clips of clipSets) {
      for (const options of [{}, {firstRow: true}, {scrollPage: 1}, {scrollPage: -1}]) {
        assert.deepEqual(clickPoint(bounds, clips, options), before(bounds, clips, options), JSON.stringify(
          {bounds, clips, options}));
        compared++;
      }
      // A horizontal bar its clips leave whole keeps the full-rect point.
      const whole = clips.every(clip => clip.origin[0] <= bounds.origin[0] && clip.origin[1] <= bounds.origin[1]
        && clip.origin[0] + clip.width >= bounds.origin[0] + bounds.width
        && clip.origin[1] + clip.height >= bounds.origin[1] + bounds.height);
      if (whole && bounds.width >= 32) for (const scrollPage of [1, -1]) {
        assert.deepEqual(clickPoint(bounds, clips, {scrollPage, across: true}),
          before(bounds, clips, {scrollPage, across: true}));
        compared++;
      }
    }
    assert(compared > 1000);
  });
  await t.test('a refused point reports the bar geometry and its visible part', () => {
    assert.equal(pointDetail('/root/Viewport/_h_scroll', 1422, 606, bar, [library]),
      '/root/Viewport/_h_scroll point=1422,606 rect=840,600,600,12 visible=840,600,1250,612');
  });
});

// 07-31 Run 4 F44: `HUB_SMOKE_CONTROL_OUTSIDE_CLIENT …/Settings/Frame/Viewport/_h_scroll point=1248,1022
// rect=855,1014,1248,16 visible=855,1014,1256,584`: the Viewport's whole bar lies below the library scroll's visible
// part. A nested reveal judges the inner Viewport by its own clips and reveals each bar's band through the outer one.
test('NestedReveal_InnerScroll_JudgedByItsOwnClipsAndBarBands', async t => {
  const {innerClips, edgeBand, visibleSpan, clickPoint} = require('../../tools/asset-pipeline/scenarios.cjs');
  const libraryPath = '/root/Preview/Art/LibraryScroll';
  const viewportPath = libraryPath + '/Surface/Settings/Frame/Viewport';
  const library = {ancestor: libraryPath, origin: [845, 300], width: 411, height: 284};
  const viewport = {ancestor: viewportPath, origin: [855, 300], width: 1248, height: 730};
  const local = {ancestor: viewportPath + '/Extent/Canvas/LocalScroll', origin: [871, 308], width: 1248, height: 704};
  const bar = {origin: [855, 1014], width: 1248, height: 16};
  await t.test('the Run 4 bar: no visible span through the library scroll, so it cannot be clicked there', () => {
    const span = visibleSpan(bar, [viewport, library]);
    assert(span.bottom <= span.top, JSON.stringify(span));
    assert.deepEqual(clickPoint(bar, [viewport, library], {scrollPage: 1, across: true}), {x: 1248, y: 1022});
  });
  await t.test('the inner scroll keeps only itself and its descendants', () => {
    assert.deepEqual(innerClips([local, viewport, library], viewportPath), [local, viewport]);
    assert.deepEqual(innerClips([library], viewportPath), []);
    assert.deepEqual(innerClips([{...library, ancestor: viewportPath + 'X'}], viewportPath), [],
      'a sibling whose name extends the path is not a descendant');
  });
  await t.test('a horizontal bar reveals its right band for page 1 and its left band for page -1', () => {
    assert.deepEqual(edgeBand(bar, 1, true), {origin: [855 + 1248 - 32, 1014], width: 32, height: 16});
    assert.deepEqual(edgeBand(bar, -1, true), {origin: [855, 1014], width: 32, height: 16});
    assert.deepEqual(edgeBand(bar, 0, true), bar);
    assert.deepEqual(edgeBand({...bar, width: 24}, 1, true), {...bar, width: 24});
    assert.deepEqual(edgeBand(bar, 1), bar, 'a 16 px bar has no vertical band, as before');
  });
});

// Repair-12 review repair12R-IN-01: the nested reveal sequence itself, run without a window against a simulated scene
// of the Run 4 shape. The library scroll (845, 300, 411 x 284) holds the Settings Viewport (1 248 x 730, its horizontal
// bar at y 1 014 when the library is unscrolled); the Viewport holds the form's LocalScroll, whose vertical bar is the
// target (the former camp-inspection pageForm; D-40 replaced it with the wheel, WheelReveal_Run6Scene). A track
// click pages its scroll by one view, as Godot's ScrollBar does. The nested reveal is kept for its other callers.
test('RevealNested_Run4Scene_EndsWithTheLocalBarClickable', async t => {
  const {revealNested, controlClick} = require('../../tools/asset-pipeline/scenarios.cjs');
  const library = '/root/Preview/Art/LibraryScroll';
  const viewport = library + '/Surface/Settings/Frame/Viewport';
  const local = viewport + '/Extent/Canvas/LocalScroll';
  const target = local + '/_v_scroll';
  const scene = () => {
    const at = {ox: 0, oy: 0, vx: 0, vy: 0};
    const max = {ox: 900, oy: 480, vx: 32, vy: 0};
    const rect = (x, y, width, height) => ({origin: [x, y], width, height});
    const rects = {
      [library]: () => rect(845, 300, 411, 284),
      [library + '/_v_scroll']: () => rect(1244, 300, 12, 272),
      [library + '/_h_scroll']: () => rect(845, 572, 399, 12),
      [viewport]: () => rect(855 - at.ox, 300 - at.oy, 1248, 730),
      [viewport + '/_h_scroll']: () => rect(855 - at.ox, 1014 - at.oy, 1248, 16),
      [local]: () => rect(871 - at.ox - at.vx, 308 - at.oy - at.vy, 1248, 704),
      [target]: () => rect(2107 - at.ox - at.vx, 308 - at.oy - at.vy, 12, 704),
    };
    const clipping = [local, viewport, library];
    const controlBounds = async node => {
      assert(rects[node], 'no simulated control ' + node);
      return rects[node]();
    };
    const clippingRects = async node => clipping.filter(clip => node.startsWith(clip + '/'))
      .map(clip => ({ancestor: clip, ...rects[clip]()}));
    // Godot draws a scroll container's bars above its content: the outer bars are hit first. A point a clipping
    // ancestor hides reaches nothing.
    const bars = [[library + '/_v_scroll', 'oy', false, 284], [library + '/_h_scroll', 'ox', true, 411],
      [viewport + '/_h_scroll', 'vx', true, 1248], [target, null, false, 704]];
    const inside = (x, y, {origin, width, height}) => x >= origin[0] && x < origin[0] + width && y >= origin[1]
      && y < origin[1] + height;
    const clicks = [];
    const act = async (action, x, y) => {
      assert.equal(action, 'click');
      const hit = bars.find(([node]) => inside(x, y, rects[node]()) && clipping.filter(clip => node.startsWith(clip + '/'))
        .every(clip => inside(x, y, rects[clip]())));
      assert(hit, 'the click at ' + x + ',' + y + ' reaches no visible bar');
      const [node, offset, across, view] = hit;
      const {origin, width, height} = rects[node]();
      const direction = (across ? x > origin[0] + width / 2 : y > origin[1] + height / 2) ? 1 : -1;
      clicks.push(node.slice(library.length) + (direction > 0 ? '+' : '-'));
      if (offset) at[offset] = Math.max(0, Math.min(max[offset], at[offset] + direction * view));
    };
    return {geometry: {controlBounds, clippingRects, budget: () => 1000}, act, clicks, at};
  };
  await t.test('nested: the Viewport bar band is revealed through the library first, then the target', async () => {
    const {geometry, act, clicks, at} = scene();
    await revealNested(geometry, target, [viewport, library], act, 1, false);
    assert.deepEqual(clicks, ['/_h_scroll+', '/_h_scroll+', '/_h_scroll+', '/_v_scroll+', '/_v_scroll+',
      '/Surface/Settings/Frame/Viewport/_h_scroll+']);
    assert.deepEqual(at, {ox: 900, oy: 480, vx: 32, vy: 0});
    const point = await controlClick(geometry, target, {scrollPage: 1});
    assert.deepEqual(point, {x: 1181, y: 514});
    await act('click', point.x, point.y);
    assert.equal(clicks.at(-1), '/Surface/Settings/Frame/Viewport/Extent/Canvas/LocalScroll/_v_scroll+',
      'the final track click reaches the local bar');
  });
  await t.test('the Viewport alone pages with a bar outside the client (Run 4 F44)', async () => {
    const {geometry, act} = scene();
    const run4 = 'HUB_SMOKE_CONTROL_OUTSIDE_CLIENT ' + viewport + '/_h_scroll point=1248,1022 rect=855,1014,1248,16'
      + ' visible=855,1014,1256,584';
    await assert.rejects(revealNested(geometry, target, viewport, act, 1, false), {message: run4},
      'the Run 4 F44 message');
  });
  await t.test('the library alone cannot page what the Viewport clips (Run 1)', async () => {
    const {geometry, act} = scene();
    await assert.rejects(revealNested(geometry, target, library, act, 1, false),
      /INSPECTION_SCROLL_REQUIRED .*LocalScroll\/_v_scroll clipWidth=411/);
  });
});

// 07-31 Run 5 F56: `INSPECTION_SCROLL_REQUIRED …/Settings/Frame/Viewport/_v_scroll clipWidth=417
// centerFromClipLeft=1280right,871right,462right,462right,…`. The nested reveal pages the library's horizontal bar
// (409 px, a 409 px page of an at least 1 280 px surface) to show the Viewport's vertical bar; two pages moved it,
// then 18 clicks at (1230, 580), 18 px before the bar's end, landed on its handle, which then ended about 17 px
// before the end, and Godot starts a drag there instead of a page. The simulated scene follows the Run 5 trace: the
// library (839, 300, 417 x 288) with its horizontal bar at (839, 572, 409 x 16) and its vertical bar at (1248, 300,
// 8 x 272) over a 1 280 x 730 surface, and the Viewport's vertical bar centred on the surface's right edge. Each bar
// is a Godot Range: a click on its handle pages nothing; a click on the track beyond it pages one view and clamps.
// Repair-16 review repair16R-WR-01: the scene also holds the Viewport's own vertical bar (`barWidth` wide), under the
// library's bars, which Godot draws over the library content and which take a click first; `ancestorBars` reads the
// library's shown bars as the live geometry does.
test('RevealNested_Run5Scene_PagesBeyondTheHandle', async t => {
  const {revealNested, controlClick, clickPoint, trackHandle} = require('../../tools/asset-pipeline/scenarios.cjs');
  const library = '/root/Preview/Art/LibraryScroll';
  const viewport = library + '/Surface/Settings/Frame/Viewport';
  const node = viewport + '/_v_scroll';
  const scene = ({ranged = true, targetRight = 2125, barWidth = 12} = {}) => {
    const at = {ox: 0, oy: 0, vy: 0};
    const rect = (x, y, width, height) => ({origin: [x, y], width, height});
    const viewportBar = () => rect(targetRight - barWidth - at.ox, 300 - at.oy, barWidth, 730);
    const bars = {
      [library + '/_h_scroll']: {rect: () => rect(839, 572, 409, 16), offset: 'ox', across: true, content: 1280,
        view: 409},
      [library + '/_v_scroll']: {rect: () => rect(1248, 300, 8, 272), offset: 'oy', across: false, content: 730,
        view: 272},
      [node]: {rect: viewportBar, offset: 'vy', across: false, content: 1030, view: 730}};
    const rects = {
      [library]: () => rect(839, 300, 417, 288),
      [viewport]: () => rect(855 - at.ox, 300 - at.oy, targetRight - 855, 730),
      ...Object.fromEntries(Object.entries(bars).map(([path, bar]) => [path, bar.rect]))};
    const range = path => {
      const bar = bars[path];
      assert(bar, 'no simulated bar ' + path);
      return {value: at[bar.offset], min: 0, max: bar.content, page: bar.view};
    };
    const controlBounds = async path => {
      assert(rects[path], 'no simulated control ' + path);
      return rects[path]();
    };
    const clippingRects = async path => [viewport, library].filter(clip => path.startsWith(clip + '/'))
      .map(clip => ({ancestor: clip, ...rects[clip]()}));
    const inside = (x, y, {origin, width, height}) => x >= origin[0] && x < origin[0] + width && y >= origin[1]
      && y < origin[1] + height;
    // The shown bars of the clipping ancestors: the library's two (the Viewport shows no horizontal bar here).
    const ancestorBars = async path => (await clippingRects(path)).flatMap(clip => ['_v_scroll', '_h_scroll']
      .map(bar => clip.ancestor + '/' + bar)).filter(bar => bars[bar] && bar !== path && !path.startsWith(bar + '/'))
      .map(bar => ({node: bar, ancestor: bar.slice(0, bar.lastIndexOf('/')), ...rects[bar]()}));
    const clicks = [];
    // The library's bars lie over its content and are hit first; the Viewport bar only where the library shows it.
    const act = async (action, x, y) => {
      assert.equal(action, 'click');
      const hit = Object.entries(bars).find(([path]) => inside(x, y, rects[path]())
        && (path !== node || inside(x, y, rects[library]())));
      assert(hit, 'the click at ' + x + ',' + y + ' reaches no bar');
      const [path, bar] = hit;
      const {origin, width, height} = bar.rect();
      const length = bar.across ? width : height, along = bar.across ? x - origin[0] : y - origin[1];
      const value = at[bar.offset], handle = [value / bar.content * length, (value + bar.view) / bar.content * length];
      const name = path.slice(library.length) + ' ' + x + ',' + y;
      if (along >= handle[0] && along <= handle[1]) {
        clicks.push(name + ' handle');
        return;
      }
      const direction = along > handle[1] ? 1 : -1;
      at[bar.offset] = Math.max(0, Math.min(bar.content - bar.view, value + direction * bar.view));
      clicks.push(name + (direction > 0 ? ' +' : ' -'));
    };
    const geometry = {controlBounds, clippingRects, ancestorBars, budget: () => 1000,
      ...(ranged ? {scrollRange: async path => range(path)} : {})};
    return {geometry, act, clicks, at};
  };
  const run5 = 'INSPECTION_SCROLL_REQUIRED ' + node + ' clipWidth=417 centerFromClipLeft=1280right,871right,'
    + Array(18).fill('462right').join(',');
  await t.test('without the bar range the Run 5 stall and message come back', async () => {
    const {geometry, act, clicks, at} = scene({ranged: false});
    await assert.rejects(revealNested(geometry, node, library, act, 1, false), {message: run5});
    assert.deepEqual(clicks.slice(0, 3), ['/_h_scroll 1230,580 +', '/_h_scroll 1230,580 +',
      '/_h_scroll 1230,580 handle']);
    assert.equal(clicks.filter(click => click === '/_h_scroll 1230,580 handle').length, 18);
    assert.equal(at.ox, 818);
  });
  await t.test('with it the third page clicks beyond the handle, reaches the end and reveals the bar', async () => {
    const {geometry, act, clicks, at} = scene();
    await revealNested(geometry, node, library, act, 1, false);
    assert.deepEqual(clicks, ['/_h_scroll 1230,580 +', '/_h_scroll 1230,580 +', '/_h_scroll 1240,580 +',
      '/_v_scroll 1252,554 +', '/_v_scroll 1252,554 +']);
    assert.deepEqual(at, {ox: 871, oy: 458, vy: 0});
  });
  // Repair-16 review repair16R-WR-01: at ox 871 the Viewport bar's centre lies at x 1 248, where the library's own
  // vertical bar (1 248, 300, 8 x 272) begins. The click from the clip-visible columns landed at (1 248, 554) on the
  // library bar for every Viewport bar up to 16 px wide; it is now taken from the columns the library's bars leave
  // uncovered and reaches the Viewport bar.
  await t.test('the Viewport bar click after the reveal reaches it, not the library bar, for bars 8 to 16 px', async () => {
    for (let barWidth = 8; barWidth <= 16; barWidth++) {
      const {geometry, act, clicks, at} = scene({barWidth, targetRight: 2119 + barWidth / 2});
      await revealNested(geometry, node, library, act, 1, false);
      assert.deepEqual(at, {ox: 871, oy: 458, vy: 0}, 'width ' + barWidth);
      const point = await controlClick(geometry, node, {scrollPage: 1});
      assert.deepEqual(point, {x: Math.floor(1248 - barWidth / 4), y: 554}, 'width ' + barWidth);
      await act('click', point.x, point.y);
      assert.equal(clicks.at(-1), '/Surface/Settings/Frame/Viewport/_v_scroll ' + point.x + ',554 +',
        'width ' + barWidth + ': ' + clicks.join(' | '));
      assert.equal(at.vy, 300, 'the Viewport paged to its end, width ' + barWidth);
    }
  });
  await t.test('a target whose shown part lies wholly under the library bar is paged on, not clicked', async () => {
    const {geometry, act, clicks} = scene({targetRight: 2131});
    await assert.rejects(revealNested(geometry, node, library, act, 1, false),
      /^Error: INSPECTION_SCROLL_END .*LibraryScroll\/_h_scroll no track beyond the handle: value=871 page=409 max=1280/);
    assert.deepEqual(clicks, ['/_h_scroll 1230,580 +', '/_h_scroll 1230,580 +', '/_h_scroll 1240,580 +']);
  });
  await t.test('a click with no uncovered part fails at once on the covering bar', async () => {
    const {geometry} = scene();
    const thing = library + '/Surface/Thing';
    const covered = {...geometry, controlBounds: async path => path === thing
      ? {origin: [1249, 400], width: 6, height: 20} : geometry.controlBounds(path)};
    await assert.rejects(controlClick(covered, thing), {message: 'HUB_SMOKE_CONTROL_COVERED ' + thing
      + ' point=1252,410 bar=' + library + '/_v_scroll rect=1248,300,8,272'});
  });
  await t.test('a bar at its end fails at once instead of clicking its handle', async () => {
    const {geometry, act, clicks} = scene({targetRight: 2150});
    await assert.rejects(revealNested(geometry, node, library, act, 1, false),
      /^Error: INSPECTION_SCROLL_END .*LibraryScroll\/_h_scroll no track beyond the handle: value=871 page=409 max=1280/);
    assert.equal(clicks.length, 3);
    assert(clicks.every(click => !click.endsWith('handle')), clicks.join(' | '));
  });
  await t.test('the handle estimate and the moved point, in both directions', () => {
    assert.deepEqual(trackHandle(409, {value: 818, min: 0, max: 1280, page: 409}),
      {start: 818 / 1280 * 409, end: 1227 / 1280 * 409});
    assert.equal(trackHandle(409, {value: 0, min: 0, max: 0, page: 0}), null);
    const bar = {origin: [839, 572], width: 409, height: 16};
    const handle = trackHandle(409, {value: 818, min: 0, max: 1280, page: 409});
    assert.deepEqual(clickPoint(bar, [], {scrollPage: 1, across: true, handle}), {x: 1240, y: 580});
    assert.deepEqual(clickPoint(bar, [], {scrollPage: 1, across: true}), {x: 1230, y: 580}, 'unchanged without it');
    const early = trackHandle(409, {value: 409, min: 0, max: 1280, page: 409});
    assert.deepEqual(clickPoint(bar, [], {scrollPage: 1, across: true, handle: early}), {x: 1230, y: 580},
      'a point off the handle is unchanged');
    const near = trackHandle(409, {value: 40, min: 0, max: 1280, page: 409});
    assert.deepEqual(clickPoint(bar, [], {scrollPage: -1, across: true, handle: near}), {x: 843, y: 580});
    const start = trackHandle(409, {value: 0, min: 0, max: 1280, page: 409});
    assert.equal(clickPoint(bar, [], {scrollPage: -1, across: true, handle: start}), null);
    const column = {origin: [1248, 300], width: 8, height: 272};
    const low = trackHandle(272, {value: 440, min: 0, max: 730, page: 272});
    assert.deepEqual(clickPoint(column, [], {scrollPage: 1, handle: low}), {x: 1252, y: 569});
  });
  // Repair-16 review repair16R-IN-01: a short handle that lies wholly beyond the default point (254 px down a 272 px
  // bar for page 1) was left alone, and Godot pages a click before the handle the other way. The point is now chosen
  // by the page direction: beyond the handle's end for 1, before its start for -1.
  await t.test('a short handle beyond the default point is passed by direction, not by overlap', () => {
    const column = {origin: [1248, 300], width: 8, height: 272};
    for (const max of [5000, 10000]) {
      const end = trackHandle(272, {value: max - 272, min: 0, max, page: 272});
      assert(end.start > 254 + 3, 'max ' + max + ': the handle starts past the default point');
      assert.equal(clickPoint(column, [], {scrollPage: 1, handle: end}), null,
        'max ' + max + ': at the end no track remains beyond the handle');
      const top = trackHandle(272, {value: 0, min: 0, max, page: 272});
      assert.equal(clickPoint(column, [], {scrollPage: -1, handle: top}), null,
        'max ' + max + ': at the start no track remains before the handle');
    }
    const late = trackHandle(272, {value: 9460, min: 0, max: 10000, page: 272});
    assert.deepEqual(clickPoint(column, [], {scrollPage: 1, handle: late}), {x: 1252, y: 569},
      'a short handle past the point with track after it: the point moves after the handle');
    const early = trackHandle(272, {value: 300, min: 0, max: 10000, page: 272});
    assert.deepEqual(clickPoint(column, [], {scrollPage: -1, handle: early}), {x: 1252, y: 302},
      'page -1 with a short handle before the point: the point moves before the handle');
    assert.deepEqual(clickPoint(column, [], {scrollPage: 1, handle: early}), {x: 1252, y: 554},
      'a point already beyond the handle is unchanged');
  });
});

// 07-31 Run 6 F57 (`INSPECTION_SCROLL_END …/LibraryScroll/_h_scroll no track beyond the handle: value=871 page=409
// max=1280 direction=1`, both UIH reach rows), replayed without a window in the hub geometry that repair round 10
// measured headless on the real compiled hub at 1 280 × 720 (no window; the probe and its output are kept in
// `.local/temp/phase07-review/repair-21/headless/`). Every number below is that measurement, and each also follows from
// its source:
// - `/root/Inspection` (Inspection.tscn), `…/Surface/Current` (InspectionShell.Attach), `…/ResourcePreview`
//   (IdentityKit ResourceView.Open) and `…/Art` (IdentityKit Build) are Node2D: position and scale, no size and no
//   clip_contents. Art sits at (ArtLeft 280, Gutter 8) (IdentityKit BuildUi).
// - Shell at (24, 194), 1 232 × 502 (Inspection.tscn offsets; InspectionShell.Layout: 1 280 − 48 by 720 − 218);
//   Workspace at (0, 64); Preview at (535, 0); Preview/Surface at (0, 36), 697 × 290, clipping
//   (InspectionShell.Attach sets ClipContents).
// - LibraryScroll at Art's origin, 417 × 282 (InspectionShell.Layout: the Surface size less Art's position). Its bars
//   use the default theme, 8 px: vertical (409, 0, 8 × 274; Range 0–720, page 274), horizontal (0, 274, 409 × 8;
//   0–1 280, page 409, so its end is Run 6's recorded value 871).
// - Its Surface (1 280 × 720, IdentityKit's minimum) holds the Settings panel of the same size
//   (SessionLayouts.ProjectSettings), whose Frame lies inside the theme's wood_normal margins (16, 8), 1 248 × 704.
//   The Frame stacks the Selectors row (48 px OptionButtons, SessionLayouts.Selector), the theme's 8 px VBoxContainer
//   separation, the Endpoint Label (32 px, SessionLayouts.Label) and the separation, so the Viewport starts at Frame
//   y 96, 1 248 × 608.
// - The Viewport's Extent is the 1 280 × 720 canvas at the fit zoom 608 / 720 (SessionLayouts.Endpoint), 1 080.9 × 608,
//   so the Viewport shows no scrollbar and never scrolls.
// - The Canvas is 1 280 × 720 at 100 % UI, scaled by the zoom (0.8444). Its LocalScroll lies inside the panel margins
//   (16, 8), 1 248 × 704, with a 32 px vertical bar (the theme's `quiet` scroll style, 16 + 16 margins) and no
//   horizontal bar (HorizontalScrollMode Disabled).
// - Content is 1 216 wide, with Preferences at y 240 (1 216 × 292; the master volume slider at 992, 140, 224 × 48).
//   overflow: the Diagnostics at y 1 319, Diagnostic6 at 1 026 in them, 163 px high (seven wrapped lines of the 992
//   characters: 7 × 19 px plus 6 × 5 px line spacing), then CopyDetails, Recheck and Return 56 px apart, Return at
//   2 628, 2 676 px of content. long-text: Return at 1 794, 1 842 px of content.
// A wheel notch over content moves the innermost scroll container that can still move by its page / 8 (the
// LocalScroll by 88 px, the library by 34.25 px, its offset truncated to whole pixels), as the headless probe recorded
// when it pushed wheel events at the driver's wheel point. A notch over a shown scrollbar moves that bar, and over a
// slider changes the slider and moves nothing. A track click pages its bar by one view; a click on the handle pages
// nothing. D-40: the reach rows now wheel the form; the former track-click step fails here with the Run 6 message.
const hubLibrary = '/root/Inspection/Shell/Workspace/Preview/Surface/Current/ResourcePreview/Art/LibraryScroll';
const hubViewport = hubLibrary + '/Surface/Settings/Frame/Viewport';
const hubLocal = hubViewport + '/Extent/Canvas/LocalScroll';
const hubZoom = 608 / 720;

function run6Scene({sample = 'overflow', zoom = hubZoom, start = {}, wheelWorks = true, returnWidth = 1216,
  diagnosticHeight = 163} = {}) {
  const scenarios = require('../../tools/asset-pipeline/scenarios.cjs');
  const at = {ox: 0, oy: 0, ly: 0, ...start};
  const content = hubLocal + '/Content';
  const returnAt = sample === 'overflow' ? 2465 + diagnosticHeight : 1794;
  const length = returnAt + 48;
  const bar = (position, size, offset, range, view, visible = true) => ({position, size, offset, range, view, visible});
  const node2d = position => ({node2d: true, position: () => position});
  // Relative position and size of each node; `bars` are the internal scrollbars of a scroll container.
  const tree = new Map([
    ['/root/Inspection', node2d([0, 0])],
    ['/root/Inspection/Shell', {position: () => [24, 194], size: [1232, 502]}],
    ['/root/Inspection/Shell/Workspace', {position: () => [0, 64], size: [1232, 438]}],
    ['/root/Inspection/Shell/Workspace/Preview', {position: () => [535, 0], size: [697, 438]}],
    ['/root/Inspection/Shell/Workspace/Preview/Surface', {position: () => [0, 36], size: [697, 290], clip: true}],
    ['/root/Inspection/Shell/Workspace/Preview/Surface/Current', node2d([0, 0])],
    ['/root/Inspection/Shell/Workspace/Preview/Surface/Current/ResourcePreview', node2d([0, 0])],
    ['/root/Inspection/Shell/Workspace/Preview/Surface/Current/ResourcePreview/Art', node2d([280, 8])],
    [hubLibrary, {position: () => [0, 0], size: [417, 282], clip: true, bars: {
      _v_scroll: bar([409, 0], [8, 274], 'oy', 720, 274), _h_scroll: bar([0, 274], [409, 8], 'ox', 1280, 409)}}],
    [hubLibrary + '/Surface', {position: () => [-Math.trunc(at.ox), -Math.trunc(at.oy)], size: [1280, 720]}],
    [hubLibrary + '/Surface/Settings', {position: () => [0, 0], size: [1280, 720]}],
    [hubLibrary + '/Surface/Settings/Frame', {position: () => [16, 8], size: [1248, 704]}],
    [hubViewport, {position: () => [0, 96], size: [1248, 608], clip: true, bars: {
      _v_scroll: bar([1248, 0], [32, 608], 'vy', 608, 608, false),
      _h_scroll: bar([0, 608], [1248, 16], 'vx', 1280 * zoom, 1280 * zoom, false)}}],
    [hubViewport + '/Extent', {position: () => [0, 0], size: [1280 * zoom, 720 * zoom]}],
    [hubViewport + '/Extent/Canvas', {position: () => [0, 0], size: [1280, 720], scale: [zoom, zoom]}],
    [hubLocal, {position: () => [16, 8], size: [1248, 704], clip: true, bars: {
      _v_scroll: bar([1216, 0], [32, 704], 'ly', length, 704), _h_scroll: bar([0, 704], [1216, 16], 'lx', 285, 285, false)}}],
    [content, {position: () => [0, -Math.trunc(at.ly)], size: [1216, length]}],
    [content + '/Preferences', {position: () => [0, 240], size: [1216, 292]}],
    [content + '/Preferences/master', {position: () => [992, 140], size: [224, 48], slider: true}],
    [content + '/Diagnostics', {position: () => [0, 1319], size: [1216, 1026 + diagnosticHeight]}],
    [content + '/Diagnostics/Diagnostic6', {position: () => [0, 1026], size: [1216, diagnosticHeight]}],
    [content + '/Return', {position: () => [0, returnAt], size: [returnWidth, 48]}],
  ]);
  if (sample !== 'overflow') {
    tree.delete(content + '/Diagnostics');
    tree.delete(content + '/Diagnostics/Diagnostic6');
  }
  const barOf = node => tree.get(path.posix.dirname(node))?.bars?.[path.posix.basename(node)] ?? null;
  const shownBar = node => barOf(node)?.visible === true;
  const chain = node => {
    const segments = [];
    for (let current = node; current !== '/root'; current = path.posix.dirname(current)) segments.unshift(current);
    return segments;
  };
  const specOf = segment => {
    const found = barOf(segment);
    return tree.get(segment) ?? (found && {position: () => found.position, size: found.size});
  };
  // Client rects. `scaled` applies the Canvas scale, as Godot draws; the live controlBounds sums positions only.
  const frame = (node, scaled) => {
    let origin = [0, 0], scale = [1, 1];
    for (const segment of chain(node)) {
      const spec = specOf(segment);
      assert(spec, 'no simulated node ' + segment);
      const position = spec.position();
      origin = [origin[0] + scale[0] * position[0], origin[1] + scale[1] * position[1]];
      if (scaled && spec.scale) scale = [scale[0] * spec.scale[0], scale[1] * spec.scale[1]];
    }
    const spec = specOf(node);
    assert(spec.size, 'no size on ' + node);
    return {origin, width: spec.size[0] * scale[0], height: spec.size[1] * scale[1]};
  };
  const vector = values => ({type: 5, values});
  // The properties the remote debugger sends (measured headless): a Node2D has position, rotation, scale and skew and
  // no size, clip_contents or pivot; a Control has no skew; a bar is a Control.
  const value = ({node, property}) => {
    const found = barOf(node), spec = tree.get(node);
    if (found) return {visible: found.visible, position: vector(found.position), size: vector(found.size),
      scale: vector([1, 1]), rotation: 0}[property] ?? null;
    if (!spec) return null;
    const common = {visible: true, position: vector(spec.position()), scale: vector(spec.scale ?? [1, 1]), rotation: 0,
      top_level: false, clip_children: 0};
    if (spec.node2d) return {...common, skew: 0}[property] ?? null;
    return {...common, size: vector(spec.size), clip_contents: Boolean(spec.clip), pivot_offset: vector([0, 0]),
      pivot_offset_ratio: vector([0, 0]), offset_transform_enabled: false}[property] ?? null;
  };
  const reads = {layout: 0};
  const clipping = node => chain(node).slice(0, -1).filter(segment => tree.get(segment)?.clip).reverse();
  const inside = (x, y, {origin, width, height}) => x >= origin[0] && x < origin[0] + width && y >= origin[1]
    && y < origin[1] + height;
  const shownAt = (node, x, y) => clipping(node).every(clip => inside(x, y, frame(clip, true)));
  const geometry = {
    budget: () => 1000,
    pause: async () => {},
    controlBounds: async node => frame(node, false),
    clippingRects: async node => clipping(node).map(clip => ({ancestor: clip, ...frame(clip, false)})),
    ancestorBars: async node => clipping(node).flatMap(clip => ['_v_scroll', '_h_scroll'].map(name => clip + '/' + name))
      .filter(name => shownBar(name) && name !== node && !node.startsWith(name + '/'))
      .map(name => ({node: name, ancestor: path.posix.dirname(name), ...frame(name, false)})),
    scrollRange: async node => {
      const found = barOf(node);
      assert(found, 'no simulated bar ' + node);
      return {value: at[found.offset] ?? 0, min: 0, max: found.range, page: found.view};
    },
    layout: async (node, over) => {
      reads.layout++;
      return scenarios.wheelLayout(node, over, scenarios.layoutChecks(node).map(check => ({id: 1, value: value(check)})));
    },
  };
  // Bars are drawn over their container's content: the outermost container's shown bars are hit first.
  const bars = [...tree].filter(([, spec]) => spec.bars).reverse().flatMap(([node, spec]) =>
    Object.keys(spec.bars).map(name => node + '/' + name)).filter(shownBar);
  const hitBar = (x, y) => bars.find(node => inside(x, y, frame(node, true)) && shownAt(node, x, y));
  const containers = [hubLocal, hubViewport, hubLibrary];
  const inputs = [];
  const move = (node, amount) => {
    const found = barOf(node), before = at[found.offset] ?? 0;
    at[found.offset] = Math.max(0, Math.min(found.range - found.view, before + amount));
    return Math.trunc(at[found.offset]) !== Math.trunc(before);
  };
  const act = async (action, x, y, key) => {
    if (action === 'click') {
      const hit = hitBar(x, y);
      assert(hit, 'the click at ' + x + ',' + y + ' reaches no bar');
      const found = barOf(hit), rect = frame(hit, true);
      const across = hit.endsWith('/_h_scroll');
      const extent = across ? rect.width : rect.height, along = across ? x - rect.origin[0] : y - rect.origin[1];
      const handle = [at[found.offset] / found.range * extent, (at[found.offset] + found.view) / found.range * extent];
      if (along >= handle[0] && along <= handle[1]) {
        inputs.push('click ' + hit.slice(hubLibrary.length) + ' ' + x + ',' + y + ' handle');
        return;
      }
      const direction = along > handle[1] ? 1 : -1;
      move(hit, direction * found.view);
      inputs.push('click ' + hit.slice(hubLibrary.length) + ' ' + x + ',' + y + (direction > 0 ? ' +' : ' -'));
      return;
    }
    assert(['wheel-down', 'wheel-up'].includes(action) && Number.isInteger(key) && key >= 1 && key <= 5, action);
    const sign = action === 'wheel-down' ? 1 : -1;
    const slider = [...tree].find(([node, spec]) => spec.slider && inside(x, y, frame(node, true)) && shownAt(node, x, y));
    const overBar = hitBar(x, y);
    inputs.push(action + ' ' + key + ' ' + x + ',' + y + (overBar ? ' bar' : slider ? ' slider' : ''));
    for (let notch = 0; notch < key && wheelWorks; notch++) {
      if (overBar) {
        move(overBar, sign * barOf(overBar).view / 8);
        continue;
      }
      if (slider) continue;
      // ScrollContainer.gui_input: the vertical bar when shown, else the horizontal bar when shown; a container that
      // moved nothing passes the notch on.
      for (const container of containers) {
        if (!inside(x, y, frame(container, true)) || !shownAt(container, x, y)) continue;
        const name = shownBar(container + '/_v_scroll') ? '/_v_scroll' : shownBar(container + '/_h_scroll') ? '/_h_scroll'
          : null;
        if (name && move(container + name, sign * barOf(container + name).view / 8)) break;
      }
    }
  };
  // The scene's own judge, independent of the driver code: the node's drawn rect lies whole, in height, inside every
  // clipping ancestor with that ancestor's shown bars cut off (each bar here lies at its container's right or bottom
  // edge) and inside the client, and at least 16 px of its width lies there too.
  const whole = node => {
    const target = frame(node, true);
    let top = 0, bottom = 720, left = 0, right = 1280;
    for (const clip of clipping(node)) {
      const rect = frame(clip, true);
      top = Math.max(top, rect.origin[1]);
      left = Math.max(left, rect.origin[0]);
      bottom = Math.min(bottom, rect.origin[1] + rect.height - (shownBar(clip + '/_h_scroll') ? frame(clip + '/_h_scroll',
        true).height : 0));
      right = Math.min(right, rect.origin[0] + rect.width - (shownBar(clip + '/_v_scroll') ? frame(clip + '/_v_scroll',
        true).width : 0));
    }
    return target.origin[1] >= top - 1e-9 && target.origin[1] + target.height <= bottom + 1e-9
      && Math.min(right, target.origin[0] + target.width) - Math.max(left, target.origin[0]) >= 16;
  };
  return {geometry, act, inputs, at, reads, frame, whole, value, driver: {
    async click(node, options) {
      if (options?.scroll) await scenarios.revealNested(geometry, node, options.scroll, act, options.scrollPage ?? 0,
        node.endsWith('/_h_scroll'));
      const {x, y} = await scenarios.controlClick(geometry, node, options);
      await act('click', x, y, 0);
    },
    wheel: (node, options) => scenarios.wheelReveal(geometry, node, options, act),
    tap: () => assert.fail('no key'),
  }};
}

// repair-20 review repair20R-CR-01: the hub's wheel path runs through four Node2D ancestors, which have a position and
// a scale but no size; the layout read composes them and needs a size only for the node, `over` and the clips.
test('WheelLayout_Node2DAncestors_ComposeTheirTransform', async t => {
  const scenarios = require('../../tools/asset-pipeline/scenarios.cjs');
  const vector = values => ({type: 5, values});
  // A path of plain reads: each entry is {segment properties}; bars read null unless given.
  const layoutOf = (node, over, spec) => scenarios.wheelLayout(node, over, scenarios.layoutChecks(node)
    .map(({node: segment, property}) => ({id: 1, value: spec[segment]?.[property] ?? null})));
  const near = (actual, expected, label, tolerance = 1e-9) => {
    for (const [index, value] of expected.entries()) {
      assert(Math.abs(actual[index] - value) < tolerance, label + ' ' + JSON.stringify(actual) + ' vs ' + JSON.stringify(expected));
    }
  };
  await t.test('the measured hub path: Node2D ancestors are accepted and the rects are the probe client rects', async () => {
    const scene = run6Scene();
    const node = hubLocal + '/Content/Diagnostics/Diagnostic6';
    const layout = scenarios.wheelLayout(node, hubLocal, scenarios.layoutChecks(node).map(check =>
      ({id: 1, value: scene.value(check)})));
    // The headless probe's client rects (get_global_transform_with_canvas, rounded to 0.001 px): Diagnostic6 at
    // (868.511, 2 392.978), 1 026.844 × 137.644.
    near([...layout.target.origin, layout.target.width, layout.target.height], [868.511, 2392.978, 1026.844, 137.644],
      'target', 0.0011);
    assert.deepEqual(layout.clips.map(clip => [clip.ancestor.split('/').pop(), ...[...clip.origin, clip.width, clip.height]
      .map(value => Math.round(value * 1000) / 1000)]), [
      ['LocalScroll', 868.511, 412.756, 1053.867, 594.489],
      ['Viewport', 855, 406, 1248, 608],
      ['LibraryScroll', 839, 302, 417, 282],
      ['Surface', 559, 294, 697, 290]]);
    assert.deepEqual(layout.bars.map(entry => [entry.node.split('/').slice(-2).join('/'), ...[...entry.origin, entry.width,
      entry.height].map(value => Math.round(value * 1000) / 1000)]), [
      ['LocalScroll/_v_scroll', 1895.356, 412.756, 27.022, 594.489],
      ['LibraryScroll/_v_scroll', 1248, 302, 8, 274],
      ['LibraryScroll/_h_scroll', 839, 576, 409, 8]], 'the Viewport bars are hidden and left out');
  });
  await t.test('a scaled and rotated Node2D chain composes position, scale and rotation', () => {
    const spec = {
      '/root/A': {position: vector([10, 20]), scale: vector([2, 2]), rotation: 0, skew: 0},
      '/root/A/B': {position: vector([5, 5]), size: vector([100, 50]), scale: vector([1, 1]), clip_contents: true},
      '/root/A/B/C': {position: vector([3, 4]), rotation: Math.PI / 2, scale: vector([1, 1])},
      '/root/A/B/C/D': {position: vector([1, 1]), rotation: -Math.PI / 2},
      '/root/A/B/C/D/E': {position: vector([2, 0]), size: vector([10, 10])},
    };
    const layout = layoutOf('/root/A/B/C/D/E', '/root/A/B', spec);
    near([...layout.over.origin, layout.over.width, layout.over.height], [20, 30, 200, 100], 'B: A scale 2 applied');
    // C at B + 2 × (3, 4); D at C + 2·R(90°) × (1, 1) = C + (−2, 2); E at D + 2 × (2, 0), D's basis back to 2·I.
    near([...layout.target.origin, layout.target.width, layout.target.height], [28, 40, 20, 20], 'E');
    assert.deepEqual(layout.clips.map(clip => clip.ancestor), ['/root/A/B']);
  });
  await t.test('a transform the rects cannot express fails closed with its own code', () => {
    const base = () => ({
      '/root/A': {position: vector([0, 0])},
      '/root/A/B': {position: vector([0, 0]), size: vector([100, 100]), clip_contents: true},
      '/root/A/B/E': {position: vector([1, 1]), size: vector([10, 10])},
    });
    const failing = [
      [spec => { spec['/root/A'].skew = 0.25; }, /^Error: INSPECTION_LAYOUT_TRANSFORM \/root\/A skew=0\.25$/],
      [spec => { spec['/root/A'].top_level = true; }, /^Error: INSPECTION_LAYOUT_TRANSFORM \/root\/A top_level=true$/],
      [spec => { spec['/root/A/B'].clip_children = 1; }, /^Error: INSPECTION_LAYOUT_TRANSFORM \/root\/A\/B clip_children=1$/],
      [spec => { spec['/root/A/B'].offset_transform_enabled = true; }, /^Error: INSPECTION_LAYOUT_TRANSFORM .*offset_transform/],
      [spec => Object.assign(spec['/root/A/B'], {scale: vector([0.5, 0.5]), pivot_offset: vector([5, 5])}),
        /^Error: INSPECTION_LAYOUT_TRANSFORM \/root\/A\/B pivot_offset=\[5,5\]$/],
      [spec => { spec['/root/A/B/E'].rotation = Math.PI / 2; }, /^Error: INSPECTION_LAYOUT_ROTATION \/root\/A\/B\/E$/],
      [spec => { delete spec['/root/A/B'].size; }, /^Error: INSPECTION_LAYOUT_GEOMETRY \/root\/A\/B size$/],
      [spec => { delete spec['/root/A'].position; }, /^Error: INSPECTION_LAYOUT_GEOMETRY \/root\/A$/],
      [spec => { spec['/root/A/B'].visible = false; }, /^Error: INSPECTION_LAYOUT_HIDDEN \/root\/A\/B$/],
    ];
    for (const [change, code] of failing) {
      const spec = base();
      change(spec);
      assert.throws(() => layoutOf('/root/A/B/E', '/root/A/B', spec), code);
    }
    const spec = base();
    Object.assign(spec['/root/A/B'], {pivot_offset: vector([5, 5])});
    assert.doesNotThrow(() => layoutOf('/root/A/B/E', '/root/A/B', spec), 'a pivot under an identity transform moves nothing');
  });
});

test('WheelReveal_Run6Scene_ScrollsTheFormWithTheWheel', async t => {
  const scenarios = require('../../tools/asset-pipeline/scenarios.cjs');
  const run6 = /^INSPECTION_SCROLL_END .*\/LibraryScroll\/_h_scroll no track beyond the handle: value=871 page=409 max=1280 direction=1/;
  const reach = async suffix => (await inspection.recipes.get(family + suffix)({root: repository})).steps.at(-1);
  await t.test('the scene replays Run 6: a nested track-click reveal of the form bar ends at the library end', async () => {
    const scene = run6Scene();
    await assert.rejects(scenarios.revealNested(scene.geometry, hubLocal + '/_v_scroll', [hubViewport, hubLibrary],
      scene.act, 1, false), error => run6.test(error.message));
    assert.deepEqual(scene.inputs, ['click /_h_scroll 1230,580 +', 'click /_h_scroll 1230,580 +',
      'click /_h_scroll 1240,580 +']);
    assert.equal(scene.at.ox, 871, 'the library scroll stopped at its end');
  });
  for (const [suffix, target] of [['overflow', '/Content/Diagnostics/Diagnostic6'], ['long-text', '/Content/Return']]) {
    await t.test(suffix + ': the reach step wheels the form until ' + target.split('/').pop() + ' is shown whole',
      async subtest => {
        const scene = run6Scene({sample: suffix});
        const step = await reach(suffix);
        assert(!scene.whole(hubLocal + target), 'hidden at the start');
        await step.drive.call({owner: null}, scene.driver);
        subtest.diagnostic(scene.inputs.join(' | ') + ' -> ' + JSON.stringify(scene.at));
        assert(scene.whole(hubLocal + target), scene.inputs.join(' | '));
        assert(scene.at.ly > 0, 'the form LocalScroll moved (scroll_vertical positive)');
        assert(scene.inputs.length > 0 && scene.inputs.every(input => /^wheel-down \d [0-9]+,[0-9]+$/.test(input)),
          'only wheel notches over content, none on a bar or slider: ' + scene.inputs.join(' | '));
        assert(scene.inputs.length <= 15, 'well within the action limit: ' + scene.inputs.length);
      });
  }
  await t.test('the wheel moves the LocalScroll to its end, then the library scroll, never the Viewport', async () => {
    const scene = run6Scene({sample: 'long-text'});
    await (await reach('long-text')).drive.call({owner: null}, scene.driver);
    assert.deepEqual([scene.at.ly, scene.at.vy ?? 0, scene.at.ox], [1842 - 704, 0, 0]);
    assert(scene.at.oy >= 430 && scene.at.oy <= 446, 'the library moved just far enough: ' + scene.at.oy);
    assert.equal(scene.inputs[0].split(' ')[1], '1', 'one notch first, then as many as the distance needs');
  });
  await t.test('every wheel point lies on the shown form, left of its value column', async () => {
    const scene = run6Scene();
    const points = [];
    await scenarios.wheelReveal(scene.geometry, hubLocal + '/Content/Return', {over: hubLocal, pan: hubLibrary},
      async (action, x, y, key) => {
        points.push([x, y]);
        await scene.act(action, x, y, key);
      });
    assert(points.length > 0);
    for (const [x, y] of points) {
      assert.equal(x, Math.floor(Math.max(scene.frame(hubLocal, true).origin[0], 839) + 24), 'x');
      assert(y >= 302 && y < 576, 'y ' + y);
    }
  });
  await t.test('a Canvas at another zoom is judged at its drawn size', async () => {
    const scene = run6Scene({zoom: 0.5});
    const layout = await scene.geometry.layout(hubLocal + '/Content/Return', hubLocal);
    assert.deepEqual(layout.over, {origin: [863, 410], width: 624, height: 352});
    const localBar = layout.bars.find(entry => entry.node === hubLocal + '/_v_scroll');
    assert.deepEqual([localBar.origin, localBar.width, localBar.height], [[1471, 410], 16, 352]);
    await (await reach('overflow')).drive.call({owner: null}, scene.driver);
    assert(scene.whole(hubLocal + '/Content/Diagnostics/Diagnostic6'), scene.inputs.join(' | '));
  });
  await t.test('a narrow target beside the library view is shown with the library horizontal bar', async () => {
    const scene = run6Scene({start: {ox: 871}, returnWidth: 200});
    const result = await scenarios.wheelReveal(scene.geometry, hubLocal + '/Content/Return', {over: hubLocal,
      pan: hubLibrary}, scene.act);
    assert(scene.whole(hubLocal + '/Content/Return'), scene.inputs.join(' | '));
    assert(scene.inputs.some(input => input.startsWith('click /_h_scroll') && input.endsWith(' -')),
      scene.inputs.join(' | '));
    assert(result.actions.some(entry => entry.startsWith('pan@')));
  });
  await t.test('a wheel that moves nothing fails at once with the geometry, not at the deadline', async () => {
    const scene = run6Scene({wheelWorks: false});
    await assert.rejects((await reach('overflow')).drive.call({owner: null}, scene.driver), error => {
      assert.match(error.message,
        /^INSPECTION_WHEEL_STALLED .*\/Content\/Diagnostics\/Diagnostic6 wheel-down at 892,494 moved nothing /);
      assert.match(error.message,
        / clips=LocalScroll:869,413,1054,594;Viewport:855,406,1248,608;LibraryScroll:839,302,417,282;Surface:559,294,697,290 /);
      assert.match(error.message, new RegExp(' bars=LocalScroll/_v_scroll:1895,413,27,594;LibraryScroll/_v_scroll:'
        + '1248,302,8,274;LibraryScroll/_h_scroll:839,576,409,8 '));
      return true;
    });
    assert.deepEqual(scene.inputs, ['wheel-down 1 892,494']);
    assert.equal(scene.reads.layout, 1 + 6, 'one read before the notch and six after it');
  });
  await t.test('a slider under the wheel point takes the notch and fails at once', async () => {
    // The library scrolled right, so the shown form starts at the volume slider's column (the slider at client x
    // 1 706.2 − ox), and the form scrolled so that the slider row holds the middle of the shown rows (y 494).
    const scene = run6Scene({start: {ox: 860, ly: 300}});
    await assert.rejects(scenarios.wheelReveal(scene.geometry, hubLocal + '/Content/Return', {over: hubLocal},
      scene.act), /^Error: INSPECTION_WHEEL_STALLED /);
    assert.deepEqual(scene.inputs.map(input => input.split(' ').at(-1)), ['slider']);
  });
  await t.test('a target taller than the reachable rows fails before any input', async () => {
    const scene = run6Scene();
    await assert.rejects(scenarios.wheelReveal(scene.geometry, hubLocal + '/Content/Diagnostics', {over: hubLocal},
      scene.act), /^Error: INSPECTION_WHEEL_TALL .*\/Content\/Diagnostics height 1004 reachable rows 274 shown rows 413-576 /);
    assert.deepEqual(scene.inputs, []);
  });
  await t.test('a target the form does not hold, or a pan that does not hold the form, is refused', async () => {
    const scene = run6Scene();
    await assert.rejects(scenarios.wheelReveal(scene.geometry, hubLibrary + '/Surface', {over: hubLocal}, scene.act),
      /^Error: INSPECTION_WHEEL_TARGET /);
    await assert.rejects(scenarios.wheelReveal(scene.geometry, hubLocal + '/Content/Return', {over: hubLocal,
      pan: hubLocal + '/Content'}, scene.act), /^Error: INSPECTION_WHEEL_PAN /);
    assert.deepEqual(scene.inputs, []);
  });
  await t.test('a failed reveal records the bar and clip rects it left (Run 6 recorded none)', async () => {
    const scene = run6Scene();
    const node = hubLocal + '/_v_scroll';
    const failure = await scenarios.revealNested(scene.geometry, node, [hubViewport, hubLibrary], scene.act, 1, false)
      .then(() => assert.fail('resolved'), caught => caught);
    assert(scenarios.REVEAL_FAILURE.test(failure.message), failure.message);
    const record = await scenarios.revealGeometry(scene.geometry, node);
    // controlBounds sums positions without the Canvas scale: 839 − 871 + 16 + 16 + 1 216 and 302 + 8 + 96 + 8.
    assert.deepEqual(record.rect, {origin: [1216, 414], width: 32, height: 704});
    assert.deepEqual(record.range, {value: 0, min: 0, max: 2676, page: 704});
    assert.deepEqual(record.clips.map(clip => clip.ancestor.split('/').pop()), ['LocalScroll', 'Viewport',
      'LibraryScroll', 'Surface']);
    assert.deepEqual(record.bars.map(entry => [entry.node.slice(hubLibrary.length), entry.origin, entry.width,
      entry.height, entry.range]), [
      ['/_v_scroll', [1248, 302], 8, 274, {value: 0, min: 0, max: 720, page: 274}],
      ['/_h_scroll', [839, 576], 409, 8, {value: 871, min: 0, max: 1280, page: 409}]]);
    const broken = {...scene.geometry, clippingRects: async () => {
      throw new Error('RENDERED_NATIVE_DEADLINE');
    }};
    assert.deepEqual((await scenarios.revealGeometry(broken, node)).clips, {error: 'RENDERED_NATIVE_DEADLINE'});
  });
  await t.test('the hub wheel input moves the cursor with the shared script, then sends wheel notches', () => {
    const source = fs.readFileSync(path.join(repository, 'src/godot-game/tools/asset-pipeline/scenarios.cjs'), 'utf8');
    const wrapper = source.slice(source.indexOf('const PHYSICAL_INPUT'), source.indexOf('function desktopCommand'));
    assert.match(wrapper, /\$wheel = @\{ 'wheel-down' = -120; 'wheel-up' = 120 \}\[\$env:KZ_INPUT_ACTION\]/);
    assert.match(wrapper, /-Action move -X \(\[int\]\$env:KZ_INPUT_X\) -Y \(\[int\]\$env:KZ_INPUT_Y\)/);
    assert.match(wrapper, /mouse_event\(0x0800, 0, 0, \$wheel, \[UIntPtr\]::Zero\)/);
    assert.match(wrapper, /\$notches -lt 1 -or \$notches -gt 5/);
    assert.match(wrapper, /if \(\$null -eq \$wheel\) \{\r?\n\s+& \$env:KZ_INPUT_SCRIPT -OwnedPid \(\[int\]\$env:KZ_INPUT_PID\) -Action \$env:KZ_INPUT_ACTION /,
      'every other action reaches the script unchanged');
    assert.match(source, /async wheel\(node, options\) \{\r?\n\s+e\.need\(adapter\.dpiAwareInput,'INSPECTION_WHEEL_INPUT',node\);/);
  });
});

// repair-20 review repair20R-WR-01: TALL is judged against the rows the clips can ever show together, not the rows
// shown now. At the start the form's LocalScroll shows only 163 px (412.8–576, below the Settings selector and endpoint
// rows); once the library scroll moves the form up, the library's 274 px (302–576) are reachable.
test('WheelReveal_TallTarget_JudgedAgainstTheReachableRows', async t => {
  const scenarios = require('../../tools/asset-pipeline/scenarios.cjs');
  const reach = async suffix => (await inspection.recipes.get(family + suffix)({root: repository})).steps.at(-1);
  const target = hubLocal + '/Content/Diagnostics/Diagnostic6';
  await t.test('the hub layout at the start: 163 px shown now, 274 px reachable', async () => {
    const scene = run6Scene();
    const layout = await scene.geometry.layout(target, hubLocal);
    const band = scenarios.shownBand(layout.clips, layout.bars);
    assert.deepEqual([band.top, band.bottom].map(value => Math.round(value * 1000) / 1000), [412.756, 576]);
    assert.equal(scenarios.reachableRows(layout.clips, layout.bars), 274);
  });
  for (const drawn of [170, 190, 200]) {
    await t.test('overflow with a ' + drawn + ' px last diagnostic (taller than the start rows) is shown whole',
      async subtest => {
        const scene = run6Scene({diagnosticHeight: drawn / hubZoom});
        assert(Math.abs(scene.frame(target, true).height - drawn) < 1e-9);
        await (await reach('overflow')).drive.call({owner: null}, scene.driver);
        subtest.diagnostic(scene.inputs.join(' | ') + ' -> ' + JSON.stringify(scene.at));
        assert(scene.whole(target), scene.inputs.join(' | '));
        assert(scene.at.oy > 0, 'the library scroll moved the form up');
      });
  }
  await t.test('a last diagnostic taller than the reachable rows fails with TALL before any input', async () => {
    const scene = run6Scene({diagnosticHeight: 290 / hubZoom});
    await assert.rejects((await reach('overflow')).drive.call({owner: null}, scene.driver),
      /^Error: INSPECTION_WHEEL_TALL .*\/Diagnostic6 height 290 reachable rows 274 shown rows 413-576 /);
    assert.deepEqual(scene.inputs, []);
  });
  await t.test('only a clip a shown vertical bar can move is bounded by its height alone', () => {
    const rect = (ancestor, top, height) => ({ancestor, origin: [0, top], width: 100, height});
    const clips = [rect('/root/O/I', 400, 600), rect('/root/O', 300, 280)];
    const outerBar = {node: '/root/O/_v_scroll', ancestor: '/root/O', origin: [92, 300], width: 8, height: 280};
    assert.equal(scenarios.reachableRows(clips, [outerBar]), 280, 'the inner clip moves: the outer rows bound it');
    assert.equal(scenarios.reachableRows(clips, []), 180, 'nothing moves: the rows shown now');
    const horizontal = {node: '/root/O/_h_scroll', ancestor: '/root/O', origin: [0, 572], width: 100, height: 8};
    assert.equal(scenarios.reachableRows(clips, [horizontal]), 172, 'a horizontal bar moves no rows and covers 8');
  });
});

// 07-31 Run 8 F58: the survivors.inspection hub session failed with RENDERED_NATIVE_PACKET_TOTAL (256 MiB of debugger
// traffic in one session) at its eighth case. Since repair-16 every click read its clipping ancestors three times
// (controlClick, ancestorBars, requireUnclipped), each read a scene-tree request plus one property dump per clip.
// The model below counts the native snapshots one click costs as the session's geometry makes them.
test('ControlClick_OneClick_ReadsItsClipsOnce', async t => {
  const scenarios = require('../../tools/asset-pipeline/scenarios.cjs');
  const rect = (x, y, width, height) => ({origin: [x, y], width, height});
  const scene = (coveringBar) => {
    const counts = {snapshots: 0, clippingRects: 0};
    const rects = {
      '/root/Hub/Outer': rect(100, 100, 400, 300),
      '/root/Hub/Outer/Inner': rect(120, 120, 360, 260),
      '/root/Hub/Outer/_v_scroll': rect(492, 100, 8, 300),
      '/root/Hub/Outer/Inner/Row': rect(130, 130, 200, 40),
    };
    const clipping = ['/root/Hub/Outer/Inner', '/root/Hub/Outer'];
    // As the session: controlBounds is one snapshot; clippingRects is one flag snapshot plus one controlBounds per
    // clip; ancestorBars is one visibility snapshot plus one controlBounds per shown bar, after clippingRects unless
    // the click passes its clips.
    const controlBounds = async node => {
      counts.snapshots++;
      return rects[node];
    };
    const clippingRects = async node => {
      counts.clippingRects++;
      counts.snapshots++;
      const found = [];
      for (const clip of clipping.filter(clip => node.startsWith(clip + '/'))) {
        found.push({ancestor: clip, ...await controlBounds(clip)});
      }
      return found;
    };
    const ancestorBars = async (node, clips) => {
      const shown = (clips ?? await clippingRects(node)).some(clip => clip.ancestor === '/root/Hub/Outer');
      counts.snapshots++;
      return shown && coveringBar ? [{node: '/root/Hub/Outer/_v_scroll', ancestor: '/root/Hub/Outer',
        ...await controlBounds('/root/Hub/Outer/_v_scroll')}] : [];
    };
    return {geometry: {controlBounds, clippingRects, ancestorBars, budget: () => 1000}, counts};
  };
  await t.test('a click reads its clips once: 5 snapshots for two clips and no shown bar', async () => {
    const {geometry, counts} = scene(false);
    const point = await scenarios.controlClick(geometry, '/root/Hub/Outer/Inner/Row');
    assert.deepEqual(point, {x: 230, y: 150});
    assert.equal(counts.clippingRects, 1);
    assert.equal(counts.snapshots, 5, 'the row, the flag read, two clips and the bar visibility');
  });
  await t.test('a shown ancestor bar adds its own bounds, not another clip read', async () => {
    const {geometry, counts} = scene(true);
    const point = await scenarios.controlClick(geometry, '/root/Hub/Outer/Inner/Row');
    assert.deepEqual(point, {x: 230, y: 150});
    assert.equal(counts.clippingRects, 1);
    assert.equal(counts.snapshots, 6);
  });
  await t.test('a first-row click still checks the live clips once', async () => {
    const {geometry, counts} = scene(false);
    await scenarios.controlClick(geometry, '/root/Hub/Outer/Inner/Row', {firstRow: true});
    assert.equal(counts.clippingRects, 1);
  });
  // repair25R-WR-01, repair26R-WR-01: a hub click through a scroll (driver.click(node, {scroll})) reveals first. A
  // reveal step reads the row, the scroll and the clips once, and its coveredTarget bars reuse that read. A horizontal
  // step that pages nothing hands its reads to the first vertical step. The Run 1 driver (58d9439) read no bars and
  // cost 9 + 4n snapshots for n clips: 17 here, 2 x (1 + 1 + 3) + (1 + 3 + 3), with or without a shown bar.
  // 91569c0 cost 11 + 3n + 3b for b shown bars: 17 without a bar, 20 with one; 7a9f8f8 23 and 26.
  const shownRow = async (coveringBar, reveal, click) => {
    const {geometry, counts} = scene(coveringBar);
    const node = '/root/Hub/Outer/Inner/Row';
    await scenarios.revealNested(geometry, node, '/root/Hub/Outer', async () => {
      throw new Error('the row is shown: no page');
    });
    assert.equal(counts.clippingRects, 1, 'one clip read for both reveal axes');
    assert.equal(counts.snapshots, reveal, 'the row, the scroll, the flag read, two clips and the bars, once');
    assert.deepEqual(await scenarios.controlClick(geometry, node), {x: 230, y: 150});
    assert.equal(counts.clippingRects, 2);
    assert.equal(counts.snapshots, click);
  };
  await t.test('a reveal that pages nothing and its click cost 11 snapshots, Run 1 17', async () => {
    await shownRow(false, 6, 11);
  });
  await t.test('with the scroll bar shown a reveal and its click cost 13 snapshots, Run 1 17', async () => {
    await shownRow(true, 7, 13);
  });
  await t.test('after a horizontal page the vertical step reads afresh', async () => {
    const {geometry, counts} = scene(false);
    const node = '/root/Hub/Outer/Inner/Row';
    const rects = {'/root/Hub/Outer/Inner/Row': rect(600, 130, 200, 40), '/root/Hub/Outer/_h_scroll':
      rect(100, 392, 392, 8)};
    const bounds = geometry.controlBounds;
    geometry.controlBounds = async name => rects[name] ? (counts.snapshots++, rects[name]) : bounds(name);
    const seen = [];
    const clippingRects = geometry.clippingRects;
    geometry.clippingRects = async name => {
      seen.push(name);
      return clippingRects(name);
    };
    await scenarios.revealNested(geometry, node, '/root/Hub/Outer', async (kind, x, y) => {
      assert.deepEqual([kind, x, y], ['click', 474, 396]);
      rects['/root/Hub/Outer/Inner/Row'] = rect(130, 130, 200, 40);
    });
    assert.deepEqual(seen, [node, '/root/Hub/Outer/_h_scroll', node, node],
      'the paging step, the bar click, the step after the page and a fresh vertical step');
  });
  // repair27R-WR-01, repair27R-IN-03: a reveal that pages only vertically, as the F58 rows' Select reveals under
  // Character/Controls do (Phase 6 R2a-9). The horizontal step pages nothing and hands its reads to the first vertical
  // step, which pages once; the vertical step after that page reads afresh, its bars included. A hand-off that is not
  // reset after the first vertical step would judge every later step by the pre-page read and page 20 times; bars
  // cached across steps would judge the step after the page by the bars read before it. Each page moves the row up
  // 300 pixels, so a row at y 730 takes two pages.
  const belowRow = async (top = 430, pageCount = 1) => {
    const {geometry, counts} = scene(false);
    const node = '/root/Hub/Outer/Inner/Row';
    const row = {[node]: rect(130, top, 200, 40)};
    const bounds = geometry.controlBounds;
    geometry.controlBounds = async name => row[name] ? (counts.snapshots++, row[name]) : bounds(name);
    const seen = [], barReads = [], pages = [];
    const clippingRects = geometry.clippingRects;
    geometry.clippingRects = async name => {
      seen.push(name);
      return clippingRects(name);
    };
    const ancestorBars = geometry.ancestorBars;
    geometry.ancestorBars = async (name, clips) => {
      barReads.push(name);
      return ancestorBars(name, clips);
    };
    await scenarios.revealNested(geometry, node, '/root/Hub/Outer', async (kind, x, y) => {
      pages.push([kind, x, y]);
      assert(pages.length <= pageCount, pageCount + ' pages bring the row into view: ' + JSON.stringify(pages));
      row[node] = rect(130, row[node].origin[1] - 300, 200, 40);
    });
    return {seen, barReads, pages, point: await scenarios.controlClick(geometry, node)};
  };
  await t.test('a reveal that pages only vertically reads afresh after its page', async () => {
    const node = '/root/Hub/Outer/Inner/Row';
    const {seen, pages, point} = await belowRow();
    assert.deepEqual(pages, [['click', 496, 382]], 'one track click below the handle');
    assert.deepEqual(seen, [node, '/root/Hub/Outer/_v_scroll', node, node],
      'one read for both axes before the page, the bar click, the fresh step after the page and the click');
    assert.deepEqual(point, {x: 230, y: 150});
  });
  await t.test('each reveal step reads its own bars: one before the page and one after', async () => {
    const node = '/root/Hub/Outer/Inner/Row';
    const {barReads} = await belowRow();
    assert.deepEqual(barReads, [node, '/root/Hub/Outer/_v_scroll', node, node],
      'the shared step before the page, the bar click, the step after the page and the click');
  });
  // repair28R-IN-02: the bars are read on demand. A fresh step that pages reads none: only a step that judges
  // coveredTarget reads them. Bars read in every step would add a row read at the step between the two pages. This
  // subtest checks that a vertical reveal step that pages reads no ancestor bars; the next one checks the same for
  // horizontal steps (repair30R-WR-01). Both check the order of clip and bar reads only: neither counts the snapshots
  // of a reveal that pages, so an extra read per page that changes neither order, such as a bounds read, would not
  // fail them. The snapshot figures that assume on-demand reads come from the reviewers' paging model, not from this
  // scene: see 07-RENDERED-EVIDENCE.md, repair rounds 19 and 20 (repair29R-IN-01, repair31R-IN-02).
  await t.test('a fresh step that pages reads no bars: two vertical pages', async () => {
    const node = '/root/Hub/Outer/Inner/Row', bar = '/root/Hub/Outer/_v_scroll';
    const {seen, barReads, pages, point} = await belowRow(730, 2);
    assert.deepEqual(pages, [['click', 496, 382], ['click', 496, 382]], 'two track clicks below the handle');
    assert.deepEqual(seen, [node, bar, node, bar, node, node],
      'the shared step, a bar click, the fresh step that pages, a bar click, the last step and the click');
    assert.deepEqual(barReads, [node, bar, bar, node, node],
      'the shared step, both bar clicks, the last step and the click: none in the fresh step that pages');
    assert.deepEqual(point, {x: 230, y: 150});
  });
  // repair30R-WR-01: the horizontal loop reads its bars on demand too. A row right of the view takes two horizontal
  // pages; neither paging step reads bars, and the horizontal step that pages nothing reads them once for
  // coveredTarget. Bars read in every horizontal step would add a row read before each page. For the snapshot figures
  // see the comment above (repair31R-IN-02).
  await t.test('a fresh step that pages reads no bars: two horizontal pages', async () => {
    const {geometry} = scene(false);
    const node = '/root/Hub/Outer/Inner/Row', bar = '/root/Hub/Outer/_h_scroll';
    const rects = {[node]: rect(900, 130, 200, 40), [bar]: rect(100, 392, 392, 8)};
    const bounds = geometry.controlBounds;
    geometry.controlBounds = async name => rects[name] ?? bounds(name);
    const seen = [], barReads = [], pages = [];
    const clippingRects = geometry.clippingRects;
    geometry.clippingRects = async name => {
      seen.push(name);
      return clippingRects(name);
    };
    const ancestorBars = geometry.ancestorBars;
    geometry.ancestorBars = async (name, clips) => {
      barReads.push(name);
      return ancestorBars(name, clips);
    };
    await scenarios.revealNested(geometry, node, '/root/Hub/Outer', async (kind, x, y) => {
      pages.push([kind, x, y]);
      assert(pages.length <= 2, 'two pages bring the row into view: ' + JSON.stringify(pages));
      rects[node] = rect(pages.length === 1 ? 600 : 130, 130, 200, 40);
    });
    assert.deepEqual(pages, [['click', 474, 396], ['click', 474, 396]], 'two track clicks right of the handle');
    assert.deepEqual(seen, [node, bar, node, bar, node, node],
      'the first step, a bar click, the fresh step that pages, a bar click, the step that pages nothing and the '
      + 'vertical step');
    assert.deepEqual(barReads, [bar, bar, node, node],
      'both bar clicks, the horizontal step that pages nothing and the vertical step: none in a step that pages');
  });
});

// repair25R-IN-01: the session's geometry hands the click's clips to ancestorBars. Its pre-F58 form
// `node => ancestorBars(node)` dropped them, so every click read its clips again while the click tests still passed.
test('SessionGeometry_AncestorBars_ForwardsTheClips', () => {
  const source = fs.readFileSync(path.join(repository, 'src/godot-game/tools/asset-pipeline/scenarios.cjs'), 'utf8');
  const start = source.indexOf('const geometry={');
  assert.notEqual(start, -1, 'the session geometry');
  // The object literal up to its closing brace, then its top-level entries.
  let depth = 0, end = start + 'const geometry='.length;
  do {
    depth += '([{'.includes(source[end]) ? 1 : ')]}'.includes(source[end]) ? -1 : 0;
    end++;
  } while (depth > 0);
  const literal = source.slice(start + 'const geometry='.length, end);
  const entries = [];
  let from = 1;
  depth = 0;
  for (let index = 1; index < literal.length - 1; index++) {
    depth += '([{'.includes(literal[index]) ? 1 : ')]}'.includes(literal[index]) ? -1 : 0;
    if (depth === 0 && literal[index] === ',') {
      entries.push(literal.slice(from, index).trim());
      from = index + 1;
    }
  }
  entries.push(literal.slice(from, -1).trim());
  const entry = entries.find(item => /^ancestorBars\b/.test(item));
  assert(entry, 'the session geometry has ancestorBars');
  const calls = [];
  const spy = async (...args) => {
    calls.push(args);
    return [];
  };
  const wired = new Function('ancestorBars', 'return {' + entry + '};')(spy).ancestorBars;
  const clips = [{ancestor: '/root/Hub/Outer', origin: [0, 0], width: 1, height: 1}];
  wired('/root/Hub/Outer/Row', clips);
  assert.equal(calls.length, 1);
  assert.equal(calls[0][0], '/root/Hub/Outer/Row');
  assert.equal(calls[0][1], clips, 'the clips already read reach ancestorBars: ' + entry);
});

// repair26R-IN-01: the session's own ancestorBars must build its candidate bars from the clips it is given. A body
// that read clippingRects(node) again would restore one clip read per click and per reveal step while the forwarding
// test above still passed. The test runs the session's function source with spies for the session closure.
test('SessionAncestorBars_GivenClips_DoesNotReadThemAgain', async t => {
  const source = fs.readFileSync(path.join(repository, 'src/godot-game/tools/asset-pipeline/scenarios.cjs'), 'utf8');
  const header = 'async function ancestorBars(node,clips) {';
  const start = source.indexOf(header);
  assert.notEqual(start, -1, 'the session ancestorBars');
  assert.equal(source.indexOf(header, start + 1), -1, 'one session ancestorBars');
  let depth = 0, end = start + header.length - 1;
  do {
    depth += source[end] === '{' ? 1 : source[end] === '}' ? -1 : 0;
    end++;
  } while (depth > 0);
  const body = source.slice(start, end);
  const session = () => {
    const reads = [], snapshots = [];
    const clippingRects = async node => {
      reads.push(node);
      return [{ancestor: '/root/Hub/Read', origin: [0, 0], width: 1, height: 1}];
    };
    const native = {snapshot: async (pid, checks) => {
      snapshots.push(checks.map(check => check.node));
      return {values: checks.map(() => ({value: false}))};
    }};
    const controlBounds = async () => ({origin: [0, 0], width: 1, height: 1});
    const ancestorBars = new Function('native', 'pid', 'path', 'clippingRects', 'controlBounds',
      'return ' + body + ';')(native, 1, path, clippingRects, controlBounds);
    return {ancestorBars, reads, snapshots};
  };
  await t.test('given clips, the bars come from them and nothing is read again', async () => {
    const {ancestorBars, reads, snapshots} = session();
    const given = [{ancestor: '/root/Hub/Given', origin: [0, 0], width: 1, height: 1}];
    assert.deepEqual(await ancestorBars('/root/Hub/Given/Row', given), []);
    assert.deepEqual(reads, [], 'no clippingRects read: ' + body.split('\n')[1]);
    assert.deepEqual(snapshots, [['/root/Hub/Given/_v_scroll', '/root/Hub/Given/_h_scroll']]);
  });
  await t.test('without clips it reads them once itself', async () => {
    const {ancestorBars, reads, snapshots} = session();
    await ancestorBars('/root/Hub/Read/Row');
    assert.deepEqual(reads, ['/root/Hub/Read/Row']);
    assert.deepEqual(snapshots, [['/root/Hub/Read/_v_scroll', '/root/Hub/Read/_h_scroll']]);
  });
});

// 07-31 Run 8: camp.headless.repairs failed "the worker deposits before it works" because the chosen worker had
// built the opening wall as an unassigned survivor, before its gatherer role. The deposit rule is judged from the role.
test('DepositsBeforeWork_Run8Trail_JudgesFromTheGathererRole', async t => {
  const {depositsBeforeWork} = headless.helpers;
  const worker = 'survivor-02';
  const rows = pairs => pairs.map(([activity, target], frame) => ({frame, People: [{Id: worker, Activity: activity,
    TargetId: target}]}));
  const run8 = rows([['Returning', null], ['Idle', null], ['Building', 'right.wall.1'], ['Returning', null],
    ['Idle', null], ['Gathering', 'right.berry.1'], ['Gathering', 'right.fruit.1'], ['Gathering', 'left.berry.2'],
    ['Delivering', 'foundation.stash'], ['Idle', null], ['Repairing', 'main'], ['Repairing', 'right.wall.1'],
    ['Building', 'right.tower.1'], ['Returning', null]]);
  await t.test('judged from the run start, the opening wall build fails the rule (Run 8)', () => {
    const result = depositsBeforeWork(run8, worker, 0);
    assert.equal(result.holds, false);
    assert.equal(result.whole.slice(0, 3).join(' > '), 'Returning:null > Idle:null > Building:right.wall.1');
  });
  await t.test('judged from the gatherer role receipt, Run 8 holds', () => {
    assert.equal(depositsBeforeWork(run8, worker, 4).holds, true);
  });
  await t.test('work after gathering with no delivery fails', () => {
    const trail = rows([['Idle', null], ['Gathering', 'right.berry.1'], ['Idle', null], ['Repairing', 'main']]);
    assert.equal(depositsBeforeWork(trail, worker, 0).holds, false);
  });
  await t.test('work after the role with no gathering fails', () => {
    const trail = rows([['Idle', null], ['Delivering', 'foundation.stash'], ['Repairing', 'main']]);
    assert.equal(depositsBeforeWork(trail, worker, 0).holds, false);
  });
  await t.test('a missing role receipt is refused', () => {
    assert.throws(() => depositsBeforeWork(run8, worker, undefined), /gatherer role receipt/);
  });
});

// ---------------------------------------------------------------------------------------------------------------
// The camp buildings in the window (row 34 of 261223-m4l): the judges of camp-building-views.cjs and the helpers of the
// three cases. The words are written here a second time, so a reader that takes a wrong text is found.

const views = require('./camp-building-views.cjs');

test('BuildingViews_NodeNames_AreNodesOfTheGame', () => {
  const all = [];
  const walk = directory => {
    for (const entry of fs.readdirSync(directory, {withFileTypes: true})) {
      const file = path.join(directory, entry.name);
      if (entry.isDirectory() && !['.godot', 'bin', 'obj'].includes(entry.name)) walk(file);
      else if (entry.name.endsWith('.cs')) all.push(fs.readFileSync(file, 'utf8'));
    }
  };
  walk(gameProject);
  const source = all.join('\n');
  for (const name of ['SiteTitle', 'SiteState', 'SiteTier', 'SiteBenefit_', 'WorkLine', 'BenchState', 'BenchQueue',
    'BenchWood', 'BenchStash', 'BenchDetail', 'BenchProducts', 'Queue_', 'Ready_', 'Craft_', 'Caption', 'Inside:',
    'AlarmSign', 'CampCues', 'MainBell', 'MainBellState', 'JobMinus_', 'JobPlus_', 'JobLine_', 'Order_']) {
    assert(source.includes('"' + name), name);
  }
});

const [barracks, sawmill, workshop] = [views.barracksId, views.sawmillId, views.workshopId];
const siteBodyPath = 'SitePanel/SitePanels/SiteBody/SiteColumn/';

// A camp with the player at `x`: the sites, the Works rows and what a site panel shows of them.
const campWorld = ({x = 6600, night = false, alarm = false, sites = {}, works = {}, site = null} = {}) => ({
  frame: 1, campWindow: {Open: false, Site: site}, survivors: {control: 'survivor-01', World: {Elapsed: 1000,
    Clock: {Night: night, PhaseEndsAt: 600_000}, Actors: [body('survivor-01', x)], People: [], CampEvents: [],
    Sites: [{Id: 'main', Kind: 'Main', X: 0, State: 'Completed', Tier: 1}, {Id: barracks, Kind: 'Barracks', X: -6700,
      State: 'Completed', Tier: 1, ...sites[barracks]}, {Id: sawmill, Kind: 'Sawmill', X: 13_100, State: 'Completed',
      Tier: 1, ...sites[sawmill]}, {Id: workshop, Kind: 'Workshop', X: 6600, State: 'Completed', Tier: 1,
      ...sites[workshop]}],
    Works: [{Id: 'main', Alarm: alarm, Places: 6, Inside: 0, ...works.main}, {Id: barracks, Places: 10, Inside: 0,
      ...works[barracks]}, {Id: sawmill, Workers: 0, WorkerLimit: 2, Inside: 0, Wood: 0, WoodLimit: 20,
      Working: false, ...works[sawmill]}, {Id: workshop, Workers: 0, WorkerLimit: 1, Inside: null, Wood: 0,
      WoodLimit: 10, StashWood: 5, Queue: [], QueueMoves: 0, Products: [], Progress: 0, Working: false,
      ...works[workshop]}]},
  Views: {}}});

const panelDraw = (row, title, texts) => ({drawFrame: 5, input: row, controls: Object.entries({SiteTitle: title,
  ...texts}).map(([name, text], index) => placedAt(name === 'SiteTitle' ? 'SitePanel/SitePanels/SiteTitle'
  : siteBodyPath + 'Row/' + name, text, 824, 120 + index * 20, 1240, 138 + index * 20))});

const panelSamples = [
  ['the offer of the barracks', barracks, {sites: {[barracks]: {State: 'Unbuilt', Tier: null}}}, 'Barracks',
    {SiteBenefit_0: 'People sleep inside at night. Each place lets the camp hold one more person.',
      SiteBenefit_1: 'Tier 1 gives 10 places.', 'Order_camp-build': 'Build Barracks · 60 money'}],
  ['the offer of the sawmill', sawmill, {sites: {[sawmill]: {State: 'Unbuilt', Tier: null}}}, 'Sawmill',
    {SiteBenefit_0: 'Lumberjacks with an axe saw wood here by day and carry it to the stash in the evening.',
      SiteBenefit_1: 'Tier 1 gives work for 2 lumberjacks and a store for 20 wood.',
      'Order_camp-build': 'Build Sawmill · 50 money'}],
  ['the frame of the workshop', workshop, {sites: {[workshop]: {State: 'Frame', Tier: null}}}, 'Workshop',
    {SiteState: 'Under construction. It gives nothing until it is finished.',
      SiteBenefit_0: 'The workshop master makes tools and weapons from wood. You choose what to make.',
      SiteBenefit_1: 'It gives work for 1 workshop master and a queue for 8 products.',
      WorkLine: 'Paid construction · 12.5 / 50 worker-seconds'}],
  ['the barracks at night', barracks, {night: true, works: {[barracks]: {Inside: 7}}}, 'Barracks',
    {SiteTier: 'Barracks · Tier 1', SiteState: 'Night. People sleep inside until morning.', SiteBenefit_0: 'Places 10',
      SiteBenefit_1: 'People inside 7', SiteBenefit_2: 'Tier 2 gives 20 places.'}],
  ['the barracks by day while a zombie keeps people inside', barracks, {works: {[barracks]: {Inside: 2}}}, 'Barracks',
    {SiteTier: 'Barracks · Tier 1',
      SiteState: 'The people stay inside: danger nearby. The bell calls them out to defend.',
      SiteBenefit_0: 'Places 10', SiteBenefit_1: 'People inside 2', SiteBenefit_2: 'Tier 2 gives 20 places.'}],
  ['the last level of the barracks by day', barracks, {sites: {[barracks]: {Tier: 3}},
    works: {[barracks]: {Places: 30}}}, 'Barracks', {SiteTier: 'Barracks · Tier 3',
    SiteState: 'Empty by day. People sleep here at night.', SiteBenefit_0: 'Places 30',
    SiteBenefit_1: 'People inside 0'}],
  ['the sawmill at work', sawmill, {works: {[sawmill]: {Workers: 2, Inside: 2, Wood: 3, Working: true}}}, 'Sawmill',
    {SiteTier: 'Sawmill · Tier 1', SiteState: 'Sawing wood.', SiteBenefit_0: 'Lumberjacks 2 / 2',
      SiteBenefit_1: 'People inside 2', SiteBenefit_2: 'Wood 3 / 20',
      SiteBenefit_3: 'Tier 2 gives work for 4 lumberjacks and a store for 40 wood.'}],
  ['a bench without a master', workshop, {}, 'Workshop',
    {BenchState: 'No workshop master. Give a survivor this job in the People tab.', BenchQueue: 'Queue 0 / 8',
      BenchWood: 'Wood 0 / 10', BenchStash: 'Wood in the stash 5'}],
  ['a bench at work', workshop, {works: {[workshop]: {Workers: 1, Queue: ['IT-02', 'IT-25'], Wood: 5, StashWood: 0,
    Progress: 40, Working: true}}}, 'Workshop', {BenchState: 'The workshop master is at work.',
    BenchQueue: 'Queue 2 / 8', BenchWood: 'Wood 5 / 10', BenchStash: 'Wood in the stash 0', 'Queue_0/Caption': '40 %'}],
  ['a full queue', workshop, {works: {[workshop]: {Queue: Array(8).fill('IT-02')}}}, 'Workshop',
    {BenchState: 'No workshop master. Give a survivor this job in the People tab.', BenchQueue: 'Queue 8 / 8 · Full',
      BenchWood: 'Wood 0 / 10', BenchStash: 'Wood in the stash 5'}],
  ['a finished product', workshop, {works: {[workshop]: {Workers: 1, Wood: 4, StashWood: 0,
    Products: [{DefinitionId: 'IT-02', Quantity: 10}]}}}, 'Workshop',
  {BenchState: 'Finished products go to the stash in the evening, or sooner when the store is full.',
    BenchQueue: 'Queue 0 / 8', BenchWood: 'Wood 4 / 10', BenchStash: 'Wood in the stash 0',
    'Ready_IT-02/Caption': '× 10'}],
];

test('BuildingPanels_EveryState_IsReadAsThePlayerReadsIt', async t => {
  for (const [name, id, change, title, texts] of panelSamples) {
    await t.test(name, () => {
      const row = campWorld({...change, site: id});
      const {WorkLine, ...rest} = texts;
      assert.deepEqual(views.panelTexts(row, campRules, id), rest);
      assert.equal(views.panelSays(panelDraw(row, title, texts), campRules, id), true);
      assert.equal(views.panelSays(panelDraw(row, 'Wall', texts), campRules, id), false, 'another title');
      assert.equal(views.panelSays(panelDraw({...row, campWindow: {Site: 'main'}}, title, texts), campRules, id), false,
        'the panel of another site');
      for (const wrong of Object.keys(texts)) {
        const other = panelDraw(row, title, {...texts, [wrong]: 'Something else'});
        assert.equal(views.panelSays(other, campRules, id), false, wrong + ' with other words');
        const {[wrong]: gone, ...left} = texts;
        assert.equal(views.panelSays(panelDraw(row, title, left), campRules, id), false, 'without ' + wrong);
      }
    });
  }
  await t.test('a destroyed building has no panel in these cases', () => {
    assert.throws(() => views.panelTexts(campWorld({sites: {[barracks]: {State: 'Destroyed'}}}), campRules, barracks),
      /CAMP_PRECONDITION/);
  });
});

const insideLabel = (id, text, extra = {}) => placedAt(views.labelPath(id), text, 600, 300, 700, 320, extra);

test('InsideLabels_NearThePlayer_ShowTheCount', () => {
  const row = campWorld({x: -4000, night: true, works: {main: {Inside: 6}, [barracks]: {Inside: 4}}});
  const say = controls => views.labelsSay({input: row, controls});
  const both = [insideLabel('main', 'People inside 6'), insideLabel(barracks, 'People inside 4')];
  assert.equal(views.labelPath(sawmill), 'CampCues/Inside_right_sawmill_1/Label');
  assert.equal(say(both), true);
  assert.equal(say(both.slice(0, 1)), false, 'the barracks says nothing');
  assert.equal(say([both[0], insideLabel(barracks, 'People inside 5')]), false, 'a wrong count');
  assert.equal(say([both[0], insideLabel(barracks, 'People inside 4', {visible: false})]), false, 'a hidden label');
  assert.equal(say([...both, insideLabel(sawmill, 'People inside 0')]), false, 'a label over an empty building');
  const far = campWorld({x: -13_000, works: {main: {Inside: 6}}});
  assert.equal(views.labelsSay({input: far, controls: []}), true, 'a building out of sight is not judged');
  assert.equal(views.labelsSay({input: {...far, survivors: {...far.survivors, control: 'survivor-09'}}, controls: []}),
    false, 'no survivor of the player');
});

test('AlarmSign_FollowsTheAlarm_InBothDirections', () => {
  const sign = (text = 'Alarm is on', extra = {}) => placedAt('AlarmSign/Text', text, 60, 113, 160, 135, extra);
  const say = (alarm, controls) => views.signSays({input: campWorld({alarm}), controls});
  assert.equal(say(true, [sign()]), true);
  assert.equal(say(false, []), true);
  assert.equal(say(true, []), false, 'an alarm without a sign');
  assert.equal(say(false, [sign()]), false, 'a sign without an alarm');
  assert.equal(say(true, [sign('Alarm')]), false, 'another text');
  assert.equal(say(true, [sign('Alarm is on', {visible: false})]), false, 'a hidden sign');
});

test('BuiltJudge_Picture_GoesFromThePlaceOverTheFrameToTheBuilding', () => {
  const row = (State, part) => ({Sites: [{Id: barracks, State}], campArt: ['main:main-1',
    ...part ? [barracks + ':' + part] : []]});
  const rows = [row('Unbuilt', 'site-barracks'), row('Frame', 'site-barracks'), row('Frame', 'barracks-1-frame'),
    row('Frame', null), row('Completed', 'barracks-1-frame'), row('Completed', 'barracks-1')];
  assert.deepEqual(views.judgeBuilt(rows, barracks), ['Unbuilt', 'Frame', 'Completed']);
  const noFrame = rows.filter(entry => !entry.campArt.some(art => art.endsWith('-frame')));
  assert.throws(() => views.judgeBuilt(noFrame, barracks), /CAMP_BUILT/, 'no picture of the frame');
  assert.throws(() => views.judgeBuilt([row('Unbuilt', 'barracks-1'), ...rows], barracks), /drawn as Completed/);
  assert.throws(() => views.judgeBuilt([...rows, row('Completed', 'barracks-1'), row('Completed', 'barracks-1-frame')],
    barracks), /drawn as Frame/, 'back to the frame');
  assert.throws(() => views.judgeBuilt(rows.slice(0, 5), barracks), /CAMP_BUILT/, 'the building is never drawn');
  const twice = altered(rows, all => { all[0].campArt.push(barracks + ':barracks-1'); });
  assert.throws(() => views.judgeBuilt(twice, barracks), /two pictures/);
});

test('SawJudge_MovesOnlyWhileSomebodySaws', () => {
  const row = (Elapsed, Working, frame = null) => ({Elapsed, Works: [{Id: sawmill, Working}],
    campArt: frame === null ? [] : [sawmill + ':sawmill-1-working-' + frame]});
  const rows = [row(0, false), row(100, true), row(200, true, 0), row(300, true, 1), row(400, true, 2),
    row(900, false, 7), row(1100, false)];
  assert.deepEqual(views.judgeSaw(rows, campRules), [0, 1, 2, 7]);
  assert.throws(() => views.judgeSaw([row(0, false, 3), ...rows.slice(0, 1), ...rows.slice(1)], campRules),
    /CAMP_SAW moves/, 'before the work');
  assert.throws(() => views.judgeSaw([...rows, row(3000, false, 1)], campRules), /CAMP_SAW moves/, 'long after it');
  assert.throws(() => views.judgeSaw(rows.slice(0, 4), campRules), /shows 2 pictures/, 'a saw that stands still');
});

test('EntryJudge_LumberjackGoesIn_WithItsAxe', () => {
  const inAt = {People: [{Id: 'survivor-02'}], Actors: []};
  const outside = (...items) => ({People: [{Id: 'survivor-02'}], Actors: [body('survivor-02', 0, gear(...items))]});
  assert.doesNotThrow(() => views.judgeEntry([outside(), outside('IT-26'), inAt], 'survivor-02', 'IT-26'));
  assert.throws(() => views.judgeEntry([outside('IT-26'), outside('IT-25'), inAt], 'survivor-02', 'IT-26'),
    /goes in with IT-25/);
  assert.throws(() => views.judgeEntry([outside('IT-26'), outside('IT-26')], 'survivor-02', 'IT-26'), /never goes in/);
});

test('SettledCamp_FarStep_OnlyWithoutWalksAndLoot', () => {
  const {settledCamp} = solo.helpers;
  const row = (Activity, Movement = 'idle', Equipment = []) => ({survivors: {World: {People: [folk('survivor-02',
    'worker', Activity), folk('survivor-03', 'lumberjack', 'Sawing')], Corpses: [{SurvivorId: 'x', Equipment}],
  Actors: [{...body('survivor-02'), Movement}]}}});
  assert.equal(settledCamp(row('Idle')), true);
  assert.equal(settledCamp(row('Idle', 'walk')), false, 'somebody walks');
  assert.equal(settledCamp(row('Hauling')), false, 'somebody carries');
  assert.equal(settledCamp(row('Idle', 'idle', gear('IT-04'))), false, 'a dead one has something to fetch');
});

test('SlimRows_BuildingCases_KeepWhatTheJudgesRead', () => {
  const slim = solo.helpers.slim();
  const row = campWorld({works: {[sawmill]: {Inside: 1}}});
  row.survivors.World.Actors[0].Movement = 'idle';
  const kept = slim({...row, sounds: {Started: 1, Played: ['camp.bell:main']}});
  assert.deepEqual(kept.Works, row.survivors.World.Works);
  assert.deepEqual(kept.Actors, [{Id: 'survivor-01', X: 6600, Hostile: false, Movement: 'idle', Equipment: []}]);
  assert.deepEqual(kept.sounds, {Started: 1, Played: ['camp.bell:main']});
});

test('PressLine_NobodySelected_TheListTakesAPersonItself', async () => {
  const scene = peopleScene({roles: {...newCamp, 'survivor-02': 'gatherer'}, selected: null, row: 'unassigned',
    money: 500, focus: 'Jobs/JobRows/JobLine_unassigned/JobRow_unassigned'});
  await scene.pressLine('gatherer', 'Minus');
  assert.equal(scene.game.roles['survivor-02'], 'unassigned');
  await scene.pressLine('melee-warrior', 'Plus');
  assert.equal(Object.values(scene.game.roles).filter(role => role === 'melee-warrior').length, 1);
  assert.deepEqual(scene.game.pressed, ['JobMinus_gatherer', 'JobPlus_melee-warrior']);
  await assert.rejects(scene.pressLine('gatherer', 'Minus'), /RENDERED_DEADLINE/, 'no gatherer is left');
});

test('LanPrivacy_FullCamp_CountsPeopleAndNotBodies', () => {
  const {privacy, profileNames} = require('./survivors-headless.cjs').helpers;
  const peers = [{role: 'host', pid: 1, profile: 'p1'}, {role: 'guest-1', pid: 2, profile: 'p2'}];
  const Participants = peers.map(peer => ({Ready: true, Label: profileNames[peer.role], Actor: {PlayerId:
    peer.profile}}));
  const agreement = (people, bodies) => peers.map((peer, index) => ({bindingId: 'b' + index,
    snapshot: {SessionId: 's', Participants}, survivors: {control: 'survivor-0' + (index + 1),
      World: {Actors: Array.from({length: bodies}, (_, item) => ({Id: 'a' + item})),
        People: Array.from({length: people}, (_, item) => ({Id: 'a' + item}))},
      Views: {own: {Header: {SurvivorId: 'survivor-0' + (index + 1)}, Rows: [1, 2, 3].map(item => ({Id: index * 10
        + item, Location: {TargetId: 'survivor-0' + (index + 1)}}))}}}}));
  assert.doesNotThrow(() => privacy(agreement(40, 38), peers, 40), 'two of the forty are inside');
  assert.throws(() => privacy(agreement(39, 39), peers, 40), /people of the camp/);
  assert.throws(() => privacy(agreement(40, 38), peers), /starting survivors/, 'the old count of the bodies');
  assert.doesNotThrow(() => privacy(agreement(6, 6), peers));
});

test('LanBuildings_FullCamp_CountsPeopleAndQueue', () => {
  const {formed, decision, quietSince} = lanRendered().helpers;
  assert.equal(views.fullCamp(campRules), 40);
  const row = (people, actors) => ({snapshot: {SessionId: 's', Participants: [{Ready: true}, {Ready: true}]},
    survivors: {World: {Actors: Array.from({length: actors}, (_, index) => ({Id: 'a' + index})),
      People: Array.from({length: people}, (_, index) => ({Id: 'a' + index}))}}});
  assert.equal(formed(row(40, 38), 's', 2, 40), true, 'two lumberjacks are inside');
  assert.equal(formed(row(39, 39), 's', 2, 40), false);
  assert.equal(formed(row(40, 38), 's', 2), false, 'without the count the bodies decide');
  // The pending copy of the People tab is one line of its reason line.
  const pending = rendered.copy('camp.pending.job');
  const reason = text => ({drawFrame: 7, input: {}, controls: [placedAt(campContentPath + 'RecruitReason', text, 40,
    170, 900, 200)]});
  assert.deepEqual(decision([reason('Not enough money.\n' + pending)], 'none', 'camp-role', pending, 0),
    {sent: true, drawFrame: 7});
  assert.throws(() => quietSince([reason('A\n' + pending)], 'none', 'camp-role', pending, 0, 'guest-1'),
    /CAMP_CONTEST guest-1 stale click/);
  assert.equal(quietSince([reason('Not enough money.')], 'none', 'camp-role', pending, 0, 'guest-1'), 1);
  // The queue that both players fill is one short of its limit, and every product is one that the bench makes.
  const source = fs.readFileSync(lanRenderedFile, 'utf8');
  const queued = JSON.parse(/const queued = (\[[^\]]+\]);/.exec(source)[1].replaceAll("'", '"'));
  const made = campRules.buildings.workshop.recipes.map(entry => entry.product);
  assert.equal(queued.length, campRules.buildings.workshop.queueLimit - 1);
  assert(queued.every(product => made.includes(product)));
});

// ---------------------------------------------------------------------------------------------------------------
// The list of targets: E asks when two or more things are in reach.

const {targetRow, rowPoint} = require('../../tools/gameplay-checks/target-choice.cjs');
const listRow = (Kind, Id, Text, Enabled = true) => ({Kind, Id, Text, Enabled});
const targetsOpen = (Focus = 0) => ({Open: true, Focus, Count: 4, Rows: [listRow('Rally', 'left.rally',
  'Send squad · 25 money'), listRow('Site', 'left.wall.1', 'Wall 1 (left)'), listRow('Site', 'left.tower.1',
  'Tower 1 (left)'), listRow('Nearby', 'nearby', 'People and items (8)')]});

test('TargetRow_ClosedList_NeedsNoChoice', () => {
  assert.equal(targetRow({Open: false, Focus: 0, Rows: [], Count: 1}, 'Site', 'left.tower.1'), null);
  assert.equal(targetRow({Open: false, Focus: 0, Rows: [], Count: 2}, 'Site', 'left.tower.1'), null,
    'the list that a choice has closed');
  assert.equal(targetRow(undefined, 'Camp', 'main'), null, 'a record without a run');
});

// The places are those of TargetSightTests.At_EachEdge_NamesWhatIsThere.
test('RowPoint_OpenList_GivesTheMiddleOfTheRow', () => {
  assert.deepEqual(rowPoint(targetsOpen(), 'Nearby', 'nearby'), {x: 360, y: 558}, 'the lowest row');
  assert.deepEqual(rowPoint(targetsOpen(), 'Rally', 'left.rally'), {x: 360, y: 426}, 'the first of four');
  assert.throws(() => rowPoint(targetsOpen(), 'Camp', 'main'), /TARGET_PLACE Camp main/);
  const rows = [...targetsOpen().Rows, ...targetsOpen().Rows];
  assert.throws(() => rowPoint({Rows: rows}, 'Nearby', 'nearby'), /TARGET_PLACE/, 'a list that scrolls');
  assert.throws(() => rowPoint({Rows: [listRow('Site', 'a', '1\n2\n3')]}, 'Site', 'a'), /TARGET_PLACE/, 'a higher row');
});

test('TargetRow_OpenList_GivesThePathAndTheWayDown', () => {
  const at = (focus, kind, id) => targetRow(targetsOpen(focus), kind, id);
  assert.deepEqual(at(0, 'Rally', 'left.rally'), {path: 'TargetSelector/Rows/0', down: 0});
  assert.deepEqual(at(0, 'Site', 'left.tower.1'), {path: 'TargetSelector/Rows/2', down: 2}, 'the second site');
  assert.deepEqual(at(3, 'Nearby', 'nearby'), {path: 'TargetSelector/Rows/3', down: 0});
  assert.deepEqual(at(3, 'Site', 'left.wall.1'), {path: 'TargetSelector/Rows/1', down: 2}, 'Down wraps at the end');
});

test('TargetRow_MissingOrDisabledRow_Throws', () => {
  assert.throws(() => targetRow(targetsOpen(), 'Camp', 'main'),
    /TARGET_MISSING Camp main among Rally left\.rally, Site left\.wall\.1, Site left\.tower\.1, Nearby nearby$/);
  assert.throws(() => targetRow(targetsOpen(), 'Site', 'left.rally'), /TARGET_MISSING/, 'the kind counts too');
  const blocked = targetsOpen();
  blocked.Rows[0] = listRow('Rally', 'left.rally', 'Send squad · 25 money\nYou need 25 money.', false);
  assert.throws(() => targetRow(blocked, 'Rally', 'left.rally'),
    /TARGET_DISABLED Rally left\.rally: Send squad · 25 money \/ You need 25 money\./);
  assert.equal(targetRow(blocked, 'Site', 'left.wall.1').down, 1, 'the other rows work');
});
