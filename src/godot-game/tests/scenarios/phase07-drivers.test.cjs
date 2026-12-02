'use strict';

// Window-free self-tests of the Phase 7 inspection hub driver (07-04): exact handoff cases, fixture binding,
// declared form/control observations, presenter-source bindings, budget and reset.

const test = require('node:test');
const assert = require('node:assert/strict');
const crypto = require('node:crypto');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const inspection = require('./phase07-inspection.cjs');
const phase06 = require('./phase06-inspection.cjs');
const {loadCatalog, select} = require('../../tools/game-tests/catalog.cjs');

const inspectionFile = path.join(__dirname, 'phase07-inspection.cjs');
const repository = path.resolve(__dirname, '../../../..');
const gameRoot = path.join(repository, 'src/godot-game/game');
const formsRelative = 'src/godot-game/game/content/ui/settings-errors.json';
const handoff = require('../../tools/asset-pipeline/handoff.json')['7'];
const family = 'UIH.UI-FORMS-CONTROLS.';
const suffixes = ['empty', 'loading', 'error', 'partial', 'overflow', 'long-text'];
const sha256 = data => crypto.createHash('sha256').update(data).digest('hex');

function scratch(t) {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-phase07-drivers-'));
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
    assert.deepEqual(select(loadCatalog(repository), {mode: 'group', value: 'phase07.inspection'}).selected
      .map(row => row.id), expected);
    assert.deepEqual([...inspection.recipes.keys()], handoff);
  });
  await t.test('close and reset are the Phase 6 exports, open and budgetMs are functions', () => {
    assert.equal(inspection.close, phase06.close);
    assert.equal(inspection.reset, phase06.reset);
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
      assert.deepEqual(steps.map(step => step.id), ['open-forms-resource', 'show-' + suffix,
        ...(third ? [third] : [])], suffix);
      const [opened, shown] = steps;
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
  await t.test('error lists every authored diagnostic with a working recheck', async () => {
    const sample = authoredSample('error');
    const {checks} = (await recipe('error'))[1];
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
  await t.test('overflow pages the local scroll of the overflowed form', async () => {
    const sample = authoredSample('overflow');
    const [, shown, scrolled] = await recipe('overflow');
    assert.equal(diagnosticCount(shown.checks).value, sample.diagnostics.length);
    assert(scrolled.control.endsWith(contentPath));
    one(scrolled.checks, '', 'scroll_vertical', 'positive-count');
    assert(scrolled.checks.some(check => check.key === 'state' && check.value === 'forms.overflow'));
    const clicks = [];
    await scrolled.drive({click: async (node, options) => clicks.push([node, options])});
    assert.equal(clicks.length, 1);
    assert(clicks[0][0].endsWith(contentPath + '/_v_scroll'));
    assert.equal(clicks[0][1].scrollPage, 1);
    assert.match(clicks[0][1].scroll, /\/ResourcePreview\/Art\/LibraryScroll$/);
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
  const layouts = fs.readFileSync(path.join(gameRoot, 'inspection/SessionLayouts.cs'), 'utf8');
  const kit = fs.readFileSync(path.join(gameRoot, 'inspection/IdentityKit.cs'), 'utf8');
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
    assert.throws(() => inspection.budgetMs(['phase07.solo.world']), /INSPECTION_BUDGET_CASE/);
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
const headless = require('./phase07-headless.cjs');
const {maximumBudgetMs} = require('../../tools/game-tests/scenario-group.cjs');

const runGroupIds = group => loadCatalog(repository).cases.filter(row => row.runGroup === group)
  .sort((a, b) => a.order - b.order).map(row => row.id);

test('HeadlessDriver_Cases_FollowCatalogOrder', () => {
  const expected = runGroupIds('phase07.headless');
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
  const frame = (events, cues = []) => ({phase06: {World: {CampEvents: events}}, campCues: cues});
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
  assert.throws(() => headless.budgetMs(['phase07.headless.unknown']), /HEADLESS_BUDGET_CASE/);
});

// The four-peer headless driver (07-27 Task 4): catalog order, convergence and race judgments on fake frames.
const lan = require('./phase07-headless-lan.cjs');

test('LanDriver_Cases_FollowCatalogOrder', () => {
  const expected = runGroupIds('phase07.headless.lan');
  assert.deepEqual(expected, ['phase07.headless.lan.races', 'phase07.headless.lan.orders',
    'phase07.headless.lan.spectator']);
  assert.deepEqual(Object.keys(lan.cases), expected);
  assert.deepEqual(select(loadCatalog(repository), {mode: 'group', value: 'phase07.headless.lan'}).selected
    .map(row => row.id), expected);
  assert.deepEqual(Object.keys(lan.caseAllowanceMs), expected);
  assert.equal(lan.budgetMs(expected), lan.sessionAllowanceMs
    + expected.reduce((total, id) => total + lan.caseAllowanceMs[id] + lan.resetAllowanceMs, 0));
  assert(lan.budgetMs(expected) <= maximumBudgetMs);
  assert.throws(() => lan.budgetMs(['phase07.headless.clock']), /HEADLESS_BUDGET_CASE/);
  assert.throws(() => lan.budgetMs([]), /HEADLESS_BUDGET_SELECTION/);
  for (const name of ['open', 'reset', 'close']) assert.equal(typeof lan[name], 'function', name);
});

// Four peers' frames at three host Elapsed values; `change` edits one role's copy of the camp collections.
function peerFrames(change = () => {}) {
  const wall = {Id: 'right.wall.1', Kind: 'Wall', Health: 184, State: 'Completed'};
  const frames = {};
  for (const role of ['host', 'guest-1', 'guest-2', 'guest-3']) {
    frames[role] = [1000, 1100, 1200].map((elapsed, index) => {
      const World = {Elapsed: elapsed, Clock: {Day: 1, Night: false}, Sites: [{...wall}], Portals: [], Plants: [],
        Wildlife: [], People: [{Id: 'survivor-02', Role: 'unassigned'}], Guards: [],
        CampEvents: [{Id: 7, Kind: 'Payment', At: 900, Subject: 'survivor-04'}]};
      const row = {frame: index + 1, phase06: {World}};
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
    if (role === 'guest-2' && row.phase06.World.Elapsed === 1200) row.phase06.World.Sites[0].Health = 162;
  })), /CAMP_CONVERGENCE Sites/);
  assert.throws(() => convergence(peerFrames((role, row) => {
    if (role === 'guest-1') row.phase06.World.CampEvents = [];
  })), /CAMP_CONVERGENCE CampEvents/);
  assert.throws(() => convergence({host: peerFrames().host, 'guest-1': [{frame: 1, phase06: {World: {
    ...peerFrames().host[0].phase06.World, Elapsed: 5}}}]}), /CAMP_CONVERGENCE Elapsed/);
});

test('RaceJudge_OneWinnerOneCharge_Accepted', () => {
  const {judgeRace, concurrently} = lan.helpers;
  const race = {name: 'fireside', win: ['Accepted'], lose: ['FiresideFull'], price: 12};
  const before = {'guest-1': 100, 'guest-2': 100};
  const outcomes = [{role: 'guest-1', status: 'Accepted'}, {role: 'guest-2', status: 'FiresideFull'}];
  const judged = judgeRace(race, outcomes, before, {'guest-1': 88, 'guest-2': 100});
  assert.deepEqual([judged.winner, judged.price, judged.statuses], ['guest-1', 12,
    {'guest-1': 'Accepted', 'guest-2': 'FiresideFull'}]);
  assert.throws(() => judgeRace(race, [{role: 'guest-1', status: 'Accepted'}, {role: 'guest-2', status: 'Accepted'}],
    before, {'guest-1': 88, 'guest-2': 88}), /CAMP_RACE fireside 2 winners/);
  assert.throws(() => judgeRace(race, [{role: 'guest-1', status: 'FiresideFull'},
    {role: 'guest-2', status: 'FiresideFull'}], before, before), /CAMP_RACE fireside 0 winners/);
  assert.throws(() => judgeRace(race, outcomes, before, {'guest-1': 88, 'guest-2': 88}),
    /CAMP_RACE fireside loser guest-2 charged 12/);
  assert.throws(() => judgeRace(race, outcomes, before, {'guest-1': 76, 'guest-2': 100}),
    /CAMP_RACE fireside winner guest-1 charged 24/);
  assert.throws(() => judgeRace(race, [{role: 'guest-1', status: 'Accepted'}, {role: 'guest-2',
    status: 'NotEligible'}], before, {'guest-1': 88, 'guest-2': 100}), /CAMP_RACE fireside loser guest-2 status/);
  const sale = {name: 'stale-sale', win: ['Accepted'], lose: ['StaleQuote'], price: 0};
  assert.equal(judgeRace(sale, [{role: 'guest-2', status: 'StaleQuote'}, {role: 'guest-3', status: 'Accepted'}],
    {'guest-2': 0, 'guest-3': 0}, {'guest-2': 0, 'guest-3': 0}).winner, 'guest-3');
  return concurrently([async () => 1, async () => 2]).then(values => assert.deepEqual(values, [1, 2]));
});
