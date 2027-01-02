'use strict';

// Self-tests of the campaign drivers that open no window: the steps a recipe sends, the values it expects from the
// authored files and the presenter sources, and what a failed step leaves behind.

const test = require('node:test');
const assert = require('node:assert/strict');
const crypto = require('node:crypto');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const inspection = require('./campaign-inspection.cjs');
const headless = require('./campaign-headless.cjs');
const lan = require('./campaign-headless-lan.cjs');
const records = require('./campaign-records.cjs');
const survivors = require('./survivors-inspection.cjs');
const handoff = require('../../tools/asset-pipeline/handoff.json')['8'];
const {loadCatalog, select} = require('../../tools/game-tests/catalog.cjs');
const {groupLimit, limitMarginMs, maximumBudgetMs} = require('../../tools/game-tests/scenario-group.cjs');

const repository = path.resolve(__dirname, '../../../..');
const gameRoot = path.join(repository, 'src/godot-game/game');
const world = 'UIH.WORLD-ITEM-PREVIEW.';
const map = 'UIH.UI-FIXTURE-PREVIEW.';
const worldFile = 'content/fixtures/world-states.json';
const mapFile = 'content/ui/map-spectator-warnings.json';
const atlas = 'assets/equipment/items-11-24.png';
const sha256 = data => crypto.createHash('sha256').update(data).digest('hex');
const authored = file => JSON.parse(fs.readFileSync(path.join(gameRoot, file), 'utf8'));

// The one runtime source with this file name anywhere under the game project, so a moved file changes no test.
function sourceFile(name) {
  const found = fs.readdirSync(gameRoot, {recursive: true, withFileTypes: true})
    .filter(entry => entry.isFile() && entry.name === name)
    .map(entry => path.join(entry.parentPath, entry.name))
    .filter(file => !/[\\/](?:\.godot|bin|obj)[\\/]/.test(file));
  assert.equal(found.length, 1, name + ': ' + found.join(', '));
  return fs.readFileSync(found[0], 'utf8');
}

// A checkout in the system temporary folder: the authored files the recipes read, and a prepared project with the
// item atlas.
function checkout(t) {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-campaign-drivers-'));
  t.after(() => fs.rmSync(root, {recursive: true, force: true}));
  for (const [file, target] of [[worldFile, 'src/godot-game/game'], [mapFile, 'src/godot-game/game'],
    [atlas, 'prepared']]) {
    fs.mkdirSync(path.dirname(path.join(root, target, file)), {recursive: true});
    fs.copyFileSync(path.join(gameRoot, file), path.join(root, target, file));
  }
  return root;
}

const categories = ['Characters', 'Items', 'Buildings/world', 'UI', 'Data/text', 'Audio', 'Register', 'Known issues'];
const menuOf = node => node.endsWith('/Navigation/Category') ? categories : node.endsWith('/Choices/Zoom')
  ? ['1x', '2x', '4x', '8x'] : node.endsWith('/InspectionControls/State')
    ? authored(mapFile).samples.map(sample => sample.id) : [];

// A session that records what a driver sends. A menu offers `menuOf` its node; its choice follows the Down taps.
function mockedSession(events, checkpoint) {
  const menus = new Map();
  let opened = null, downs = 0, held = false;
  const driver = {
    async click(node, options) { events.push(['click', node, options]); opened = node; downs = 0; },
    async wheel(node, options) { events.push(['wheel', node, options]); },
    async tap(key) {
      events.push([held ? 'chord' : 'tap', key]);
      if (key === 40) downs++;
      if (key === 13) menus.set(opened, downs - 1);
    },
    async hold(key) { events.push(['hold', key]); held = true; },
    async release(key) { events.push(['release-key', key]); held = false; },
  };
  return {usable: true,
    async release() { events.push(['release']); },
    async checkpoint(item, step) {
      events.push(['checkpoint', step.id]);
      await step.drive(driver);
      await checkpoint?.(step);
      const file = name => ({path: item.id + '-' + step.id + name});
      return {id: step.id, input: file('.json'), draw: file('-draw.json'), image: file('.png')};
    },
    async inspect(reads) {
      // requireColumn reads sizes and positions; the control column lies left of the library.
      const vector = values => ({type: 5, values});
      return {values: reads.map(({node, property}) => ({value: property === 'selected' ? menus.get(node) ?? 0
        : property === 'size' ? vector(node.endsWith('/Surface') ? [697, 290] : [100, 40])
        : property === 'position' ? vector(node.endsWith('/ResourcePreview/Art') ? [280, 8] : [0, 0])
        : menuOf(node)[Number(/^popup\/item_(\d+)\/text$/.exec(property)?.[1])] ?? null}))};
    },
    async restore(item, steps, invocation, lifetime) {
      events.push(['restore', steps.map(step => step.id).join(), lifetime]);
      return {checkpoints: [], baseline: {path: 'baseline.json'}};
    }};
}

function inspectionState(root, session) {
  return {root, relative: 'run', revision: 'test', invocation: 'test', budget: () => 1000, evidence: [], resets: [],
    session, build: {sourceProject: {path: 'prepared'}}};
}

// The searches a case typed: every search first empties the field with Ctrl+A and Backspace (8).
const typed = events => events.reduce((searches, [kind, key]) => {
  if (kind === 'tap' && key === 8) searches.push('');
  else if (kind === 'tap' && key >= 45 && searches.length) {
    searches[searches.length - 1] += {0xbd: '-', 0xbe: '.'}[key] ?? String.fromCharCode(key);
  }
  return searches;
}, []);
const value = (checks, suffix, property) => {
  const found = checks.filter(check => check.node.endsWith(suffix) && check.property === property);
  assert.equal(found.length, 1, suffix + ' ' + property);
  return found[0].value;
};

test('EmptyRecipe_UnknownItem_SendsItsStepsAndExpectsThePresenterTexts', async t => {
  const events = [];
  const files = await inspection.cases['asset-pipeline.' + world + 'empty'](
    inspectionState(checkout(t), mockedSession(events)));
  await t.test('the category and the unknown ID are entered with real input', () => {
    assert.deepEqual(events[0], ['checkpoint', 'search-unknown-item']);
    assert.match(events[1][1], /\/Navigation\/Category$/);
    assert.deepEqual(events.slice(2, 5), [['tap', 40], ['tap', 40], ['tap', 13]], 'Items is the second category');
    assert.match(events[5][1], /\/Browser\/Search$/);
    assert.deepEqual(typed(events), ['IT-NO-DATA']);
    assert.deepEqual(events.at(-1), ['restore', 'reset-1', 1]);
  });
  await t.test('no declared resource matches the typed ID', () => {
    const declared = fs.readFileSync(path.join(gameRoot, 'content/pack-index.json'), 'utf8')
      + fs.readFileSync(path.join(gameRoot, 'content/expected-obligations.json'), 'utf8');
    assert(!declared.toUpperCase().includes('IT-NO-DATA'));
  });
  await t.test('the expected texts are the ones the presenter writes', async () => {
    const {steps: [{checks}]} = await inspection.recipes.get(world + 'empty')({root: repository});
    const [root, names] = [sourceFile('InspectionRoot.cs'), sourceFile('InspectionBrowser.cs')];
    const count = value(checks, '/Browser/Count', 'text');
    assert(count.startsWith('0 results — '));
    assert(root.includes('" results"') && root.includes('"' + count.slice('0 results'.length) + '"'), count);
    assert.equal(value(checks, '/Browser/Resources', 'item_count'), 0);
    assert.equal(value(checks, '/Summary/ResourceId', 'text'), '');
    for (const node of ['ResourceName', 'Status']) {
      assert(names.includes('"' + value(checks, '/Summary/' + node, 'text') + '"'), node);
    }
    assert(checks.some(check => check.node.endsWith('/Current/WorldItems') && check.match === 'absent'));
    assert(root.includes('Name = "WorldItems"'));
  });
  await t.test('the row returns its record, its pictures and the two session records', () => {
    assert.equal(files.length, 6);
    assert(fs.existsSync(files[0]), files[0]);
    assert.deepEqual(files.slice(-2), ['inspection-cleanup.json', 'inspection/terminal.json']);
  });
});

test('FailedStep_AnyRow_ReleasesInputAndRestoresTheBaseline', async t => {
  const events = [];
  const state = inspectionState(checkout(t), mockedSession(events, () => {
    throw new Error('RENDERED_NATIVE_SETTLE mocked');
  }));
  const id = 'asset-pipeline.' + world + 'empty';
  await assert.rejects(inspection.cases[id](state), /RENDERED_NATIVE_SETTLE mocked/);
  assert.deepEqual(state.currentItem, {id});
  await inspection.reset(state);
  assert.deepEqual(events.slice(-2), [['release'], ['restore', 'reset-2', 2]]);
  assert.equal(state.currentItem, null);
  const record = JSON.parse(fs.readFileSync(path.join(state.root, state.resets[0].path), 'utf8'));
  assert.deepEqual([record.id, record.completed, record.failures], [id, ['RELEASE', 'FIXTURE', 'BASELINE'], []]);
});

// The world rows. The expected values are read here from the authored files and the presenter sources.
const presenter = () => ['InspectionRoot.cs', 'InspectionBrowser.cs', 'WorldInspectorChrome.cs',
  'WorldInspectorViews.cs', 'WorldPreview.cs'].map(sourceFile).join('\n');
const worldRecipe = (t, suffix) => inspection.recipes.get(world + suffix)(inspectionState(checkout(t)));
const has = (checks, suffix, match) => checks.some(check => check.node.endsWith(suffix) && check.match === match);

test('WorldRecipes_DeclaredStates_ExpectAuthoredObservations', async t => {
  const declared = authored(worldFile).backstops;
  const {atlas: {path: declaredAtlas}} = authored('content/packs/items-11-24.json');
  const missing = id => 'Error — ' + id + ' — WORLD_INSPECTOR_MISSING ' + declaredAtlas
    + '; choose another resource or Recheck';
  await t.test('every row names the authored action and the hash of its file', async () => {
    for (const suffix of ['empty', 'loading', 'error', 'overflow', 'long-text']) {
      const {stimulus, steps, cleanup} = await worldRecipe(t, suffix);
      const {action, expected} = declared.find(entry => entry.id === 'WORLD-ITEM-PREVIEW.' + suffix);
      const edits = ['error', 'long-text'].includes(suffix);
      assert.deepEqual(stimulus, {path: worldFile, sha256: sha256(fs.readFileSync(path.join(gameRoot, worldFile))),
        action, expected, ...(edits ? {changed: {path: declaredAtlas, prepared: null,
          original: sha256(fs.readFileSync(path.join(gameRoot, declaredAtlas)))}} : {})}, suffix);
      assert.equal(typeof cleanup, edits ? 'function' : 'undefined', suffix);
      assert(steps.every(step => step.checks.length > 0 && typeof step.drive === 'function'), suffix);
    }
  });
  await t.test('loading replaces the shown item by the loading texts', async () => {
    const {steps: [shown, loading]} = await worldRecipe(t, 'loading');
    assert.equal(value(shown.checks, '/Summary/ResourceId', 'text'), 'IT-07');
    assert(has(shown.checks, '/Body/Art/ItemsWeaponsPreview', 'present'));
    for (const [node, expected] of [['/Toolbar/Operation', 'Reading declared packaged resources'],
      ['/Summary/PackStatus', '0/180 obligations · Pack incomplete — Loading']]) {
      assert.equal(value(loading.checks, node, 'text'), expected);
      assert(presenter().includes('"' + expected + '"'), expected);
    }
    assert.equal(value(loading.checks, '/Toolbar/Cancel', 'disabled'), false);
    assert(has(loading.checks, '/Current/WorldItems', 'absent'), 'no old preview');
    assert(!loading.checks.some(check => check.node.endsWith('/Summary/Status')), 'the changing line never settles');
  });
  await t.test('error names the removed atlas and leaves the world selectable', async () => {
    const {steps: [failed, valid]} = await worldRecipe(t, 'error');
    assert.equal(value(failed.checks, '/Summary/ResourceId', 'text'), 'IT-11');
    assert.equal(value(failed.checks, '/Summary/Status', 'text'), missing('IT-11'));
    assert.equal(value(failed.checks, '/Preview/Failures', 'text'),
      'res://' + declaredAtlas + ', field bytes, value read — missing or oversized resource');
    assert.equal(value(failed.checks, '/Preview/Failures', 'selecting_enabled'), true);
    assert.equal(value(valid.checks, '/Summary/ResourceId', 'text'), 'world.assembled');
    assert(has(valid.checks, '/Art/Content/WorldPreview', 'present'));
  });
  await t.test('overflow zooms, pans to both ends and scrolls', async () => {
    const {steps} = await worldRecipe(t, 'overflow');
    assert.deepEqual(steps.map(step => step.id), ['open-assembled-world', 'zoom-to-the-limit', 'pan-to-the-left-end',
      'pan-to-the-right-end', 'scroll-the-body']);
    assert.equal(value(steps[1].checks, '/Choices/Zoom', 'selected'), 3);
    assert.deepEqual(value(steps[1].checks, '/Art/Content', 'scale').values, [8, 8]);
    assert.deepEqual(steps.slice(2, 4).map(step => value(step.checks, '/Choices/Pan', 'value')), [-2560, 2560]);
    assert.deepEqual(steps.slice(2, 4).map(step => value(step.checks, '/Art/Content', 'position').values),
      [[20760, 280], [-20200, 280]]);
    assert(has(steps[4].checks, '/WorldItems/InspectorScroll', 'positive-count'));
    const events = [];
    await inspection.cases['asset-pipeline.' + world + 'overflow'](inspectionState(checkout(t), mockedSession(events)));
    assert.deepEqual(typed(events), ['WORLD.ASSEMBLED']);
    const pans = events.flatMap(([, node], index) => String(node).endsWith('/Choices/Pan') ? [events[index + 1]] : []);
    assert.deepEqual(pans, [['tap', 36], ['tap', 35]], 'Home and End move the clicked slider to its ends');
    assert(events.some(([kind, node, options]) => kind === 'click' && node.endsWith('/InspectorScroll/_v_scroll')
      && options.scrollPage === 1));
  });
  await t.test('long-text shows the whole diagnostic, selectable and wrapped, with collapsed details', async () => {
    const {steps: [{checks}]} = await worldRecipe(t, 'long-text');
    assert.equal(value(checks, '/Body/Identity', 'text'), 'IT-24\n' + missing('IT-24') + '\n');
    assert.deepEqual(['wrap_mode', 'editable', 'selecting_enabled'].map(name => value(checks, '/Body/Identity', name)),
      [1, false, true]);
    assert.equal(value(checks, '/Preview/Metadata', 'visible'), false);
  });
});

test('WorldRecipes_RemovedAtlas_ComesBackAfterAFailedStep', async t => {
  for (const suffix of ['error', 'long-text']) {
    await t.test(suffix, async () => {
      const root = checkout(t), file = path.join(root, 'prepared', atlas), original = fs.readFileSync(file);
      let removed = false;
      const state = inspectionState(root, mockedSession([], () => {
        removed = !fs.existsSync(file);
        throw new Error('RENDERED_NATIVE_SETTLE mocked');
      }));
      await assert.rejects(inspection.cases['asset-pipeline.' + world + suffix](state), /mocked/);
      assert(removed, 'the hub ran the step without the atlas');
      assert.deepEqual(fs.readFileSync(file), original);
      await inspection.reset(state);
      assert.deepEqual(fs.readFileSync(file), original);
    });
  }
});

test('WorldRecipes_PresenterSources_NameTheObservedNodes', async t => {
  const source = presenter(), scene = fs.readFileSync(path.join(gameRoot, 'inspection/Inspection.tscn'), 'utf8');
  const built = source + sourceFile('InspectionShell.cs');
  const scenes = ['ItemsWeaponsPreview', 'ItemsWearablesPreview'];
  const nodes = new Set();
  for (const suffix of ['empty', 'loading', 'error', 'overflow', 'long-text']) {
    const events = [];
    await inspection.cases['asset-pipeline.' + world + suffix](inspectionState(checkout(t), mockedSession(events)));
    const {steps} = await worldRecipe(t, suffix);
    for (const node of [...steps.flatMap(step => step.checks.map(check => check.node)),
      ...events.filter(([kind]) => kind === 'click').map(([, node]) => node)]) nodes.add(node);
  }
  await t.test('every segment of a compared or clicked node is a name of the hub', () => {
    for (const segment of new Set([...nodes].flatMap(node => node.split('/').slice(3)))) {
      if (segment === '_v_scroll') continue;
      const file = scenes.includes(segment) ? sourceFile(segment + '.tscn') : scene;
      assert(file.includes('[node name="' + segment + '"') || built.includes('Name = "' + segment + '"')
        || built.includes('name: "' + segment + '"'), segment);
    }
  });
  await t.test('the presenter writes the error texts and the transform the rows expect', () => {
    for (const text of ['"Error — " + id + " — " + error.Message + "; choose another resource or Recheck"',
      '"WORLD_INSPECTOR_MISSING " + file', '", field bytes, value read — " + error.Message',
      '"missing or oversized resource"', '"Populated — authored view; ', 'MinValue = -2560', 'MaxValue = 2560',
      '["1x", "2x", "4x", "8x"]', 'x: 280 - _state.Pan * _state.Zoom, y: 280)',
      'WrapMode = TextEdit.LineWrappingMode.Boundary', 'Editable = false', '"world.assembled"']) {
      assert(source.includes(text), text);
    }
  });
});

// The map rows.
const mapRecipe = (t, suffix) => inspection.recipes.get(map + suffix)(inspectionState(checkout(t)));
const mapSuffixes = ['empty', 'loading', 'error', 'partial', 'overflow', 'long-text'];

test('MapRecipes_AuthoredSamples_ExpectTheirOwnTexts', async t => {
  const {id: document, samples, backstops} = authored(mapFile);
  // Players, known portals and defences of each sample, counted by hand in the authored file.
  const markers = {empty: [0, 0, 0], loading: [0, 0, 0], error: [4, 2, 2], partial: [2, 2, 2], overflow: [4, 2, 2],
    'long-text': [4, 2, 2]};
  for (const suffix of mapSuffixes) {
    await t.test(suffix + ' opens UI-20 and shows its own sample', async () => {
      const sample = samples.find(entry => entry.id === backstops[map + suffix]);
      const {stimulus, steps, cleanup} = await mapRecipe(t, suffix);
      assert.equal(sample.id, 'fixture.' + suffix);
      assert.deepEqual(stimulus, {path: mapFile, sha256: sha256(fs.readFileSync(path.join(gameRoot, mapFile))),
        sample: sample.id, resource: 'UI-20'});
      assert.equal(cleanup, undefined);
      assert.deepEqual(steps.map(step => step.id), ['open-map-resource', 'show-' + suffix,
        ...(suffix === 'overflow' ? ['scroll-to-the-map-end'] : [])]);
      const [opened, {checks}] = steps;
      assert.equal(value(opened.checks, '/Summary/ResourceId', 'text'), 'UI-20');
      assert.deepEqual(opened.checks.filter(check => check.match === 'field').map(check => [check.key, check.value]),
        [['controller', 'CampLayouts'], ['fixture', document], ['id', 'UI-20']]);
      assert.equal(value(checks, '/Surface/Map', 'metadata/resource_id'), sample.id);
      assert.equal(value(checks, '/Content/Status', 'text'), sample.reason);
      assert.equal(value(checks, '/Content/Status', 'autowrap_mode'), 3);
      assert.equal(value(checks, '/Surface/Warnings', 'mouse_filter'), 2, 'the messages are in the preview');
      const messages = checks.find(check => check.node.endsWith('/Surface/Warnings/WarningScroll/Messages'));
      assert.deepEqual([messages.match, messages.value], ['child-count', sample.notifications.length]);
      assert.equal(value(checks, '/Content/Scope', 'text'), 'Layout example · shared explored map · world continues');
      const [from, to] = suffix === 'empty' ? [0, 0] : [-120, 120];
      assert.equal(value(checks, '/Content/Legend', 'text'), 'Shared explored ' + from + ' to ' + to
        + ' · Dark: unexplored · Portal: active/destroyed · Defense · P1–P4 number/name/shape');
      assert.deepEqual(['players', 'portals', 'defenses'].map(kind => {
        const count = checks.find(check => check.node.endsWith('/Content/' + kind));
        assert.deepEqual([count.match, count.childClass], ['child-count', 'Label']);
        return count.value;
      }), markers[suffix]);
      const alone = checks.some(check => check.value === 'No living teammate available to follow.');
      assert.equal(alone, markers[suffix][0] === 0);
    });
  }
  await t.test('the sample is chosen in the selector of the presenter and overflow wheels to the map end', async () => {
    const events = [];
    await inspection.cases['asset-pipeline.' + map + 'overflow'](inspectionState(checkout(t), mockedSession(events)));
    assert.deepEqual(typed(events), ['UI-20']);
    const chosen = events.findIndex(([, node]) => String(node).endsWith('/Surface/InspectionControls/State'));
    const taps = events.slice(chosen + 1, events.findIndex(([, id]) => id === 'scroll-to-the-map-end'));
    assert.deepEqual(taps, [...samples.slice(0, samples.findIndex(entry => entry.id === 'fixture.overflow') + 1)
      .map(() => ['tap', 40]), ['tap', 13]]);
    const [[, target, options], ...others] = events.filter(([kind]) => kind === 'wheel');
    assert.equal(others.length, 0);
    assert.match(target, /\/Surface\/Map\/Scroll\/Content\/Transfer$/);
    assert(target.startsWith(options.over + '/') && options.over.startsWith(options.pan + '/'));
    const {steps: [,, end]} = await mapRecipe(t, 'overflow');
    assert.equal(value(end.checks, '/Content/Transfer', 'text'),
      samples.find(entry => entry.id === 'fixture.overflow').succession);
    assert(has(end.checks, '/Map/Scroll', 'positive-count'));
  });
  await t.test('the presenter names the nodes and writes the texts', () => {
    const source = ['CampMapView.cs', 'CampWidgets.cs', 'ResourceView.cs', 'ResourceLibrary.cs'].map(sourceFile)
      .join('\n');
    for (const name of ['ResourcePreview', 'Art', 'LibraryScroll', 'Surface', 'InspectionControls', 'State', 'Map',
      'Scroll', 'Content', 'Scope', 'Status', 'Legend', 'Follow', 'Previous', 'Next', 'Transfer']) {
      assert(source.includes('Name = "' + name + '"') || source.includes('name: "' + name + '"'), name);
    }
    for (const text of ['new[] { "portals", "defenses", "players" }', 'new VBoxContainer { Name = key }',
      '"Layout example · shared explored map · world continues"', '"Shared explored "', '" to "',
      '" · Dark: unexplored · Portal: active/destroyed · Defense · P1–P4 number/name/shape"',
      '"No living teammate available to follow."', 'AutowrapMode = TextServer.AutowrapMode.WordSmart',
      '"UI-20" => id.StartsWith(value: "map."', '_camp is not null ? "CampLayouts"', 'SetMeta(name: "ui_library"',
      'panel.SetMeta(name: "resource_id", value: Text(value: state, key: "id"))',
      'name: "Status", text: Text(value: state, key: "reason")',
      'name: "Transfer", text: Text(value: state, key: "succession")',
      // The messages are a part of the preview, over its ordinary panel.
      'ZIndex = OrdinaryZ,', 'ZIndex = OrdinaryZ + 1,']) {
      assert(source.includes(text), text);
    }
    assert(!source.includes('CanvasLayer'), 'a layer of the window would lie over the title and buttons of the page');
  });
});

test('MapMessages_Numbers_StandApartFromTheWords', () => {
  const {definitions} = authored(mapFile);
  assert(definitions.notifications.length > 1);
  for (const {id, text} of definitions.notifications) assert.doesNotMatch(text, /[a-z]\d|\d[a-z]/i, id);
});

test('MapRecipes_AmbiguousOrMissingBackstop_Rejected', async t => {
  const id = map + 'partial';
  const varied = change => {
    const root = checkout(t), file = path.join(root, 'src/godot-game/game', mapFile);
    const document = JSON.parse(fs.readFileSync(file, 'utf8'));
    change(document);
    fs.writeFileSync(file, JSON.stringify(document));
    return inspectionState(root);
  };
  for (const [name, change] of [
    ['a missing row', document => delete document.backstops[id]],
    ['a sample that does not exist', document => { document.backstops[id] = 'fixture.none'; }],
    ['a sample of two rows', document => { document.backstops[id] = 'fixture.error'; }],
    ['a sample ID that occurs twice', document => { document.samples.at(-1).id = 'fixture.partial'; }],
  ]) {
    await t.test(name, async () => {
      await assert.rejects(inspection.recipes.get(id)(varied(change)),
        {message: 'INSPECTION_MAP_BACKSTOP ' + id});
    });
  }
  await t.test('a row that needs the sample the resource opened with first shows the next one', async () => {
    const {steps} = await inspection.recipes.get(id)(varied(document => {
      delete document.backstops[map + 'populated'];
      document.backstops[id] = 'map.minimap';
    }));
    assert.deepEqual(steps.map(step => step.id), ['open-map-resource', 'show-next-sample', 'show-partial']);
    assert.equal(value(steps[1].checks, '/Surface/Map', 'metadata/resource_id'), 'fixture.empty');
  });
});

test('CampaignInspection_Handoff8_ExportsExactElevenCasesAndLifecycle', () => {
  const expected = handoff.map(id => 'asset-pipeline.' + id);
  assert.equal(expected.length, 11);
  assert.deepEqual(Object.keys(inspection.cases), expected);
  assert.deepEqual([...inspection.recipes.keys()], handoff);
  assert.deepEqual(select(loadCatalog(repository), {mode: 'group', value: 'campaign.inspection'}).selected
    .map(row => row.id), expected);
  assert.equal(inspection.close, survivors.close);
  assert.equal(inspection.reset, survivors.reset);
  const source = fs.readFileSync(path.join(__dirname, 'campaign-inspection.cjs'), 'utf8');
  assert.match(source, /processes\.timeBudget\(budgetMs\(context\.selectedCases\), controller\.signal\)/);
  assert.match(source, /assert\.deepEqual\(\[\.\.\.recipes\.keys\(\)\], handoff, /);
});

test('CampaignInspection_Budget_SumsSelectedCaseAllowances', () => {
  const ids = handoff.map(id => 'asset-pipeline.' + id);
  const whole = inspection.budgetMs(ids);
  assert.equal(whole, 1_410_000);
  assert(whole <= maximumBudgetMs);
  assert.equal(groupLimit(inspection, ids), whole + limitMarginMs);
  assert.equal(inspection.budgetMs(['asset-pipeline.' + map + 'error']), 180_000);
  assert.equal(inspection.budgetMs(['asset-pipeline.' + world + 'empty']), 160_000);
  assert.equal(inspection.budgetMs(['asset-pipeline.' + world + 'overflow']), 210_000);
  for (const id of [world + 'populated', map + 'populated', 'UIH.UI-FORMS-CONTROLS.error']) {
    assert.throws(() => inspection.budgetMs(['asset-pipeline.' + id]), /INSPECTION_BUDGET_CASE/);
  }
  assert.throws(() => inspection.budgetMs([]), /INSPECTION_BUDGET_SELECTION/);
});

// ---------------------------------------------------------------------------------------------------------------
// The solo headless driver of the campaign.

const {reading, quietSpan, auditRows, audit, waitAudit, campaignEdges, resetRun, closeCampaign,
  walk} = headless.helpers;
const waitLimitMs = 60;

// A game process that only has a folder. `write` adds frame records, `record` audit rows.
function gamePeer(t, role = 'solo') {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-campaign-headless-'));
  t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
  const peer = {role, directory, pid: 4100, sequence: 0, output: '', exit: null, error: null};
  fs.writeFileSync(path.join(directory, 'launch.json'), JSON.stringify({role, pid: peer.pid}));
  let frame = 0;
  peer.write = (...rows) => fs.appendFileSync(path.join(directory, 'frames.ndjson'), rows.map(row =>
    JSON.stringify({pid: peer.pid, nonce: 'n', provenance: 'read-only-state-observation', frame: ++frame,
      nowMilliseconds: frame * 20, direction: 0, ready: true, ...row}) + '\n').join(''));
  peer.record = (...rows) => fs.appendFileSync(path.join(directory, 'campaign-audit.ndjson'),
    rows.map(row => JSON.stringify(row) + '\n').join(''));
  return peer;
}

const frameAt = (elapsed, complete = true, more = {}) => ({...more, survivors: {
  Brief: {Elapsed: elapsed, Survivor: {Id: 'survivor-01', X: more.x ?? 0}},
  World: complete ? {Elapsed: elapsed, Actors: []} : null}});

const auditRow = more => ({Elapsed: 0, NextTrigger: 1, Waves: [], Zombies: [], Portals: [],
  Outcome: {DefeatAt: null, MainDestroyed: false, NoSurvivors: false}, ...more});

test('CampaignReading_ShortRecords_GiveNewestTimeAndLastWorld', t => {
  const peer = gamePeer(t);
  assert.throws(() => reading(peer), /CAMPAIGN_NO_WORLD solo/);
  peer.write(frameAt(100, false));
  assert.throws(() => reading(peer), /CAMPAIGN_NO_WORLD solo/);
  peer.write(frameAt(120), frameAt(140), frameAt(160), ...[180, 200, 220, 240, 260].map(at => frameAt(at, false)));
  const view = reading(peer);
  assert.deepEqual([view.now, view.world.Elapsed, view.behind, view.row.frame], [260, 160, 100, 4]);
  assert.deepEqual([reading.of(frameAt(180, false)).now, reading.of(frameAt(180, false)).world], [180, null]);
  peer.write({ready: false, survivors: null});
  assert.throws(() => reading(peer), /CAMPAIGN_NO_WORLD solo/, 'the menu has no world, also after a run');
});

test('CampaignReading_QuietSpan_KeepsShortRecords', t => {
  const peer = gamePeer(t);
  peer.write(frameAt(100));
  const before = {frame: 1};
  const state = {};
  const pull = quietSpan(state, peer, before);
  peer.write(frameAt(120, false, {campCues: ['120:Campaign:outcome.victory'], sounds: {Piece: 'music.day'},
    campClock: {Text: 'Day 1', Warning: true}, spectator: {TransferNotice: 'You are now B', FollowNotice: ''},
    campWindow: {Feedback: null}, campaign: {Rally: {Message: 'campaign.rally.sent'}}}), frameAt(140));
  assert.deepEqual(pull(), [{Elapsed: 120, cues: ['120:Campaign:outcome.victory'], music: 'music.day',
    notices: ['You are now B', 'campaign.rally.sent'], hud: ['Day 1', 'warning']},
  {Elapsed: 140, cues: [], music: '', notices: [], hud: []}]);
  assert.equal(state.streams.size, 1, 'the shared waits keep reading the span');
  pull.stop();
  assert.equal(state.streams.size, 0);
  fs.appendFileSync(path.join(peer.directory, 'frames.ndjson'), JSON.stringify({frame: 9, ...frameAt(200)}) + '\n');
  assert.throws(() => pull(), /FRAME_SPAN_GAP/);
});

// The shared reader keeps only the newest records, so a driver that was busy for some seconds must read on in the file.
test('CampaignReading_ManyRecordsAtOnce_KeepsAll', t => {
  const peer = gamePeer(t);
  const state = {nonce: 'n'};
  peer.write(...Array.from({length: 40}, (_, index) => frameAt(index)));
  const span = quietSpan(state, peer, {frame: 30});
  const worlds = headless.helpers.stream(state, peer, {frame: 38}, row => row.frame);
  assert.equal(span().length, 10);
  peer.write(...Array.from({length: 700}, (_, index) => frameAt(40 + index, index % 2 === 0)));
  assert.equal(span().length, 710);
  assert.deepEqual([span().at(0).Elapsed, span().at(-1).Elapsed], [30, 739]);
  assert.deepEqual([worlds().length, worlds()[0], worlds().at(-1)], [352, 39, 739]);
  assert.equal(quietSpan(state, peer, null)().length, 740, 'without a record the span begins with the file');
  assert.equal(quietSpan(state, peer, {frame: 740})().length, 0);
  // Half a record waits for its rest.
  const file = path.join(peer.directory, 'frames.ndjson');
  const text = JSON.stringify({pid: peer.pid, nonce: 'n', provenance: 'read-only-state-observation', frame: 741,
    ...frameAt(800)}) + '\n';
  fs.appendFileSync(file, text.slice(0, 40));
  assert.equal(span().length, 710);
  fs.appendFileSync(file, text.slice(40));
  assert.equal(span().at(-1).Elapsed, 800);
});

// The code of a driver without comments and without the strings that a rule does not look at.
const campaignDrivers = () => fs.readdirSync(__dirname).filter(name => /^campaign-.*(?<!\.test)\.cjs$/.test(name));
const codeOf = name => fs.readFileSync(path.join(__dirname, name), 'utf8').replace(/\/\*[\s\S]*?\*\//g, '')
  .replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/ .*$/gm, '');

test('CampaignDrivers_World_OnlyInReading', () => {
  const reader = /function reading\(peer\) \{[\s\S]*?\n\}\n|reading\.of = [\s\S]*?;\n/g;
  const opens = text => /survivors\??\.\s*World\b|\bcurrent\(|\bcurrent\b[^=\n]*\} = .*helpers/.test(text);
  assert(campaignDrivers().includes('campaign-headless.cjs'));
  assert.equal(codeOf('campaign-headless.cjs').match(reader).length, 2);
  for (const name of campaignDrivers()) assert(!opens(codeOf(name).replace(reader, '')), name);
  assert(opens('const {world} = row.survivors.World;') && opens('current(peer).frame'), 'the check finds both');
});

const surfaces = {
  menu: {ready: false, survivors: null},
  'menu page': {ready: false, survivors: null, runMenu: {Open: true, Page: 'Controls'}},
  play: {ready: true, survivors: {}},
  panel: {ready: true, survivors: {}, inventoryOpen: true},
  'run menu': {ready: true, survivors: {}, runMenu: {Open: true}},
  map: {ready: true, survivors: {}, campaign: {Map: {Open: true}, Outcome: {}}},
  card: {ready: true, survivors: {}, campaign: {Map: {Open: false}, Outcome: {Card: true}}},
  screen: {ready: true, survivors: {}, campaign: {Map: {Open: false}, Outcome: {Screen: true}}},
};

// Ways out that only change the name of the shown surface, with a log of the calls.
function fakeIo(shown, rules = {}) {
  const calls = [];
  const act = (name, next) => async peer => {
    calls.push(peer.role + ' ' + name);
    shown[peer.role] = await (rules[name] ?? next)(shown[peer.role]);
  };
  return {calls, waitMs: waitLimitMs, row: peer => surfaces[shown[peer.role]], mainMenu: act('mainMenu', () => 'menu'),
    escape: act('escape', surface => surface === 'menu page' ? 'menu' : 'play'), leave: act('leave', () => 'menu'),
    shipKeys: act('shipKeys', surface => surface)};
}
const roles = names => names.map(role => ({role, exit: null, error: null}));

test('CampaignReset_EachSurface_ReachesTheMenu', async () => {
  const ways = {menu: [], 'menu page': ['escape'], play: ['leave'], panel: ['leave'], 'run menu': ['leave'], map: ['escape', 'leave'],
    card: ['leave'], screen: ['mainMenu']};
  for (const [surface, expected] of Object.entries(ways)) {
    const shown = {solo: surface};
    const io = fakeIo(shown);
    let stopped = 0;
    const pull = () => {};
    pull.stop = () => { stopped++; state.streams.delete(pull); };
    const state = {peers: roles(['solo']), streams: new Set([pull]), interleaved: [1], steps: [1]};
    await resetRun(state, state.peers, io);
    assert.deepEqual([shown.solo, io.calls], ['menu', expected.map(name => 'solo ' + name)], surface);
    assert.deepEqual([stopped, state.interleaved, state.steps], [1, [], []], surface);
  }
  const state = {peers: roles(['host', 'guest-1', 'guest-2', 'guest-3'])};
  state.peers[2].exit = {code: 0};
  const io = fakeIo(Object.fromEntries(state.peers.map(peer => [peer.role, 'play'])));
  await resetRun(state, state.peers, io);
  assert.deepEqual(io.calls, ['guest-3 leave', 'guest-1 leave', 'host leave'],
    'guests first, the ended one is skipped');
});

test('CampaignSteps_RowWithSeveralRuns_KeepsAllUntilTheNextRow', async () => {
  const {allSteps, resetRow} = headless.helpers;
  const state = {peers: roles(['solo']), streams: new Set(), steps: [{size: 1}, {size: 2}]};
  const menu = () => fakeIo({solo: 'menu'});
  await resetRun(state, state.peers, menu());
  state.steps.push({size: 3});
  await resetRun(state, state.peers, menu());
  state.steps.push({size: 4});
  assert.deepEqual([state.steps.map(({size}) => size), allSteps(state).map(({size}) => size)], [[4], [1, 2, 3, 4]]);
  await resetRow(state, menu());
  assert.deepEqual(allSteps(state), [], 'the next row begins without them');
  for (const driver of [headless, lan]) assert.match(driver.reset.toString(), /state => resetRow\(state\)/);
});

test('CampaignReset_RowThatChangedTheButtons_GivesTheShippedOnesBack', async t => {
  const {resetRow, setKeys} = headless.helpers;
  // The controls page never answers, as in a row that fails while it changes a button.
  const peer = gamePeer(t);
  const state = {peers: [peer], nonce: 'n'};
  peer.error = new Error('no answer');
  await assert.rejects(setKeys(state, peer, [['Map', 'Secondary', 1]]), /no answer/);
  peer.error = null;
  const shown = {solo: 'menu page'};
  const io = fakeIo(shown, {shipKeys: surface => {
    assert.equal(surface, 'menu', 'no page is open any more');
    state.changedKeys = null;
    return surface;
  }});
  await resetRow(state, io);
  await resetRow(state, io);
  assert.deepEqual(io.calls, ['solo escape', 'solo shipKeys'], 'once, and only after a change');
});

test('CampaignReset_DefeatWhileLeaving_UsesTheButton', async () => {
  const shown = {solo: 'play'};
  let presses = 0;
  const io = fakeIo(shown, {leave: () => { shown.solo = 'screen'; throw new Error('SUBJECT_TIMEOUT in-run menu'); },
    mainMenu: () => ++presses < 2 ? 'screen' : 'menu'});
  await resetRun({peers: roles(['solo'])}, roles(['solo']), io);
  assert.deepEqual(io.calls, ['solo leave', 'solo mainMenu', 'solo mainMenu'], 'an early press is repeated');
});

test('CampaignReset_StuckSurface_NamesIt', async () => {
  for (const [surface, action] of [['map', 'escape'], ['menu page', 'escape'], ['screen', 'mainMenu'], ['card', 'leave'], ['panel', 'leave'],
    ['run menu', 'leave'], ['play', 'leave']]) {
    const io = fakeIo({solo: surface}, {[action]: same => same});
    await assert.rejects(resetRun({peers: roles(['solo'])}, roles(['solo']), io),
      new RegExp('^Error: CAMPAIGN_RESET solo stayed in ' + surface));
    assert.equal(io.calls.length, 8, surface);
  }
  const lost = {role: 'solo', exit: null, error: null};
  const io = fakeIo({solo: 'play'}, {leave: () => { lost.exit = {code: 1}; throw new Error('CHILD_EXIT solo'); }});
  await assert.rejects(resetRun({peers: [lost]}, [lost], io), /CHILD_EXIT solo/);
});

test('CampaignClose_LastRowOnMapOrScreen_ResetsFirst', async () => {
  for (const surface of ['map', 'screen']) {
    const shown = {solo: surface};
    const seen = [];
    await closeCampaign({peers: roles(['solo'])}, fakeIo(shown), async () => { seen.push(shown.solo); });
    assert.deepEqual(seen, ['menu'], surface);
  }
  const closed = [];
  const stuck = fakeIo({solo: 'map'}, {escape: same => same});
  await assert.rejects(closeCampaign({peers: roles(['solo'])}, stuck, async () => {
    closed.push(true);
    throw new Error('second');
  }), /CAMPAIGN_RESET solo stayed in map/);
  assert.deepEqual(closed, [true], 'the game is closed also after a failed reset');
  assert.match(headless.close.toString(), /closeCampaign/);
  assert.match(headless.helpers.resetRow.toString(), /resetRun\(state/);
});

// Answers each input request of a driver and lets the survivor walk while a key is held.
function answering(t, peer, x) {
  const requests = [];
  let held = 0, elapsed = 0;
  const file = path.join(peer.directory, 'input.request');
  peer.write(frameAt(elapsed, true, {x}));
  const timer = setInterval(() => {
    if (fs.existsSync(file)) {
      const request = JSON.parse(fs.readFileSync(file, 'utf8'));
      fs.rmSync(file);
      requests.push(request);
      if (request.action === 'key') held = request.pressed ? {65: -1, 68: 1}[request.key] : 0;
      if (request.action === 'fixture-step') { elapsed += request.Elapsed; x += held * request.Elapsed * 3; }
      fs.writeFileSync(path.join(peer.directory, 'input.ack'), request.sequence + '\n');
    }
    elapsed += 50;
    x += held * 150;
    peer.write(frameAt(elapsed, true, {x, direction: held}));
  }, 2);
  t.after(() => clearInterval(timer));
  return requests;
}

test('CampaignWalk_BothSides_PointsWhereItWalks', async t => {
  for (const [x, pointer, code] of [[20_000, 1279, 68], [-20_000, 0, 65]]) {
    const peer = gamePeer(t);
    const requests = answering(t, peer, 0);
    const end = await walk({peers: [peer], nonce: 'n'}, peer, x, 'a walk');
    assert(Math.abs(end.brief.Survivor.X - x) <= 2500, 'stops near the place: ' + end.brief.Survivor.X);
    assert.deepEqual([requests[0].action, requests[0].x, requests[0].y], ['point-world', pointer, 360]);
    assert.deepEqual(requests.filter(request => request.action === 'key').map(({key, pressed}) => [key, pressed]),
      [[code, true], [code, false]]);
    assert(requests.some(request => request.action === 'fixture-step'), 'a long way goes on in steps');
    assert(requests.every(request => request.action !== 'fixture-step' || request.Elapsed <= 1000));
  }
  const peer = gamePeer(t);
  const requests = answering(t, peer, 0);
  const end = await walk({peers: [peer], nonce: 'n'}, peer, 90_000, 'half a walk',
    view => view.brief.Survivor.X >= 3000, {near: 100});
  assert(end.brief.Survivor.X < 10_000, 'done ends the walk');
  assert.deepEqual([requests.at(-1).action, requests.at(-1).pressed], ['key', false]);
});

test('CampaignAudit_TornLastLine_Ignored', t => {
  const peer = gamePeer(t);
  assert.throws(() => audit(peer), /CAMPAIGN_AUDIT_MISSING solo/);
  const file = path.join(peer.directory, 'campaign-audit.ndjson');
  peer.record({Elapsed: 1}, {Elapsed: 2});
  const torn = Buffer.from(JSON.stringify({Elapsed: 3, Name: 'Zoë'}) + '\n');
  fs.appendFileSync(file, torn.subarray(0, torn.length - 4));
  assert.deepEqual(auditRows(peer).map(row => row.Elapsed), [1, 2]);
  fs.appendFileSync(file, torn.subarray(torn.length - 4));
  assert.deepEqual(audit(peer), {Elapsed: 3, Name: 'Zoë'});
  peer.auditFrom = 3;
  assert.equal(audit(peer), null, 'the rows of an earlier run do not count');
  peer.record({Elapsed: 4});
  assert.deepEqual(auditRows(peer).map(row => row.Elapsed), [4]);
  const other = gamePeer(t);
  other.record({Elapsed: 1});
  other.pid = 7;
  assert.throws(() => audit(other), /the audit belongs to another process/);
});

test('CampaignWait_Limit_NamesWhatItWaitedFor', async t => {
  const peer = gamePeer(t);
  answering(t, peer, 0);
  peer.record(auditRow({NextTrigger: 7, Waves: [{Id: 'wave.regular.2.left.portal.1', StartedAt: 5, Released: 2}]}));
  const state = {peers: [peer], nonce: 'n'};
  await assert.rejects(waitAudit(state, peer, () => false, 'a wave that never comes', {limitMs: 1500}), error => {
    assert.match(error.message, /^CAMPAIGN_WAIT a wave that never comes after \d+ ms of host time /);
    assert.match(error.message, /"NextTrigger":7/);
    assert.match(error.message, /wave\.regular\.2\.left\.portal\.1 5 2/);
    assert.match(error.message, /"Living":0/);
    return true;
  });
  const row = await waitAudit(state, peer, entry => entry.NextTrigger === 7, 'the newest row counts');
  assert.equal(row.NextTrigger, 7);
  peer.record(auditRow({Outcome: {DefeatAt: 1234, MainDestroyed: true, NoSurvivors: false}}));
  await assert.rejects(waitAudit(state, peer, () => false, 'in a lost run'),
    /^Error: CAMPAIGN_RUN_ENDED MainDestroyed at 1234$/);
});

test('CampaignEdges_OpenWaves_AddTheirTimes', () => {
  const wave = {ReadyAt: 12_000, StartedAt: null, Inputs: {WindowMs: 10_000}};
  const portal = {LastDefenseAt: 10_000};
  const row = auditRow({Elapsed: 10_500, Waves: [wave, {...wave, ReadyAt: 3000, StartedAt: 4000}],
    Portals: [portal, {LastDefenseAt: null}]});
  assert.deepEqual(campaignEdges(row, [600_000, 12_000]), [3000, 4000, 12_000, 14_000, 20_000, 40_000, 600_000]);
  assert.deepEqual(campaignEdges(auditRow({Elapsed: 20_000})), [40_000]);
  const {campaignContent, clockEdges} = headless.helpers;
  const content = campaignContent(repository);
  assert.deepEqual(clockEdges(content, 1_000_000), [570_000, 600_000, 900_000, 1_470_000, 1_500_000, 1_800_000]);
  assert.deepEqual([content.zombies.id, content.loot.id, content.progression.id, content.portals.id, content.time.id],
    ['DT-12', 'DT-13', 'DT-14', 'DT-15', 'DT-02']);
});

test('CampaignHeadless_Cases_FollowCatalogOrder', () => {
  const catalog = loadCatalog(repository);
  for (const [runGroup, driver] of [['campaign.headless', headless], ['campaign.headless.lan', lan]]) {
    const rows = select(catalog, {mode: 'group', value: 'campaign.headless'}).selected
      .filter(row => row.runGroup === runGroup);
    assert.deepEqual(rows.map(row => row.id), Object.keys(driver.cases));
    assert.deepEqual(Object.keys(driver.caseAllowanceMs), Object.keys(driver.cases));
  }
});

// Every list and every field of a sample: the path without indexes and a copy of the sample without its content.
function damagedSamples(sample) {
  const found = [];
  const visit = (value, at, place) => {
    if (value === null || typeof value !== 'object') return;
    const change = edit => {
      const copy = structuredClone(sample);
      edit(place.reduce((inner, name) => inner[name], copy));
      return copy;
    };
    if (Array.isArray(value)) {
      found.push({at, kind: 'empty', copy: change(list => list.splice(0))});
      value.forEach((entry, index) => visit(entry, at, [...place, index]));
      return;
    }
    for (const [name, entry] of Object.entries(value)) {
      const inner = [at, name].filter(Boolean).join('.');
      found.push({at: inner, kind: 'missing', copy: change(record => { delete record[name]; })});
      visit(entry, inner, [...place, name]);
    }
  };
  visit(sample, '', []);
  return found;
}

const {rules} = headless;
const judges = {...headless.judges, ...lan.judges};

test('CampaignJudges_EachOne_HasASample', () => {
  for (const [file, table] of [['campaign-headless.cjs', headless.judges], ['campaign-headless-lan.cjs', lan.judges]]) {
    const names = [...codeOf(file).matchAll(/const (\w+) = judge\(/g)].map(([, name]) => name);
    assert(names.length > 3, file);
    for (const name of names) assert(table[name], name + ' of ' + file + ' has no sample');
  }
});

test('CampaignJudges_EmptyOrIncomplete_AreViolations', () => {
  const registered = Object.values(judges).map(entry => entry.judge);
  for (const [name, rule] of Object.entries(rules)) assert(registered.includes(rule), name + ' has no sample');
  assert(registered.length >= Object.keys(rules).length + 2);
  for (const [name, {judge, good, mayBeEmpty}] of Object.entries(judges)) {
    assert.equal(judge(good), null, name + ' accepts its good sample');
    for (const nothing of [undefined, null, {}, []]) assert(judge(nothing), name + ' refuses nothing at all');
    const damaged = damagedSamples(good);
    assert(damaged.length > 4, name);
    for (const {at, kind, copy} of damaged) {
      if (kind === 'empty' && mayBeEmpty.includes(at)) continue;
      const violation = judge(copy);
      assert(typeof violation === 'string' && violation.length > 0, name + ' accepts a sample with ' + kind + ' ' + at);
    }
    for (const at of mayBeEmpty) assert(damaged.some(entry => entry.at === at), name + ' has no list ' + at);
  }
});

// A copy of the good sample of a judge after an edit, and what the judge says about it.
const judged = (judge, edit) => {
  const sample = structuredClone(Object.values(judges).find(entry => entry.judge === judge).good);
  edit(sample);
  return judge(sample);
};
const refuses = (judge, edit, violation, message) => assert.match(judged(judge, edit) ?? '', violation, message);

test('DefenderCue_AnythingNewBeforeTheFirstSpawn_Violates', () => {
  assert.equal(rules.defenderCue(judges.defenderCue.good), null, 'danger music after the first spawn is allowed');
  const during = (index, more) => sample => Object.assign(sample.during[index], more);
  refuses(rules.defenderCue, during(2, {cues: ['2000:Portal:portal.warning']}), /^cue .*portal\.warning at 2000$/);
  refuses(rules.defenderCue, during(2, {notices: ['Work ends', 'Defenders!']}), /^text Defenders! at 2000$/);
  refuses(rules.defenderCue, during(2, {hud: ['Day 1', 'warning']}), /^text warning at 2000$/);
  refuses(rules.defenderCue, during(2, {music: 'music.tension'}), /^danger music at 2000$/);
  assert.equal(judged(rules.defenderCue, during(2, {music: 'music.tension', threat: true})), null, 'a zombie is near');
  refuses(rules.defenderCue, sample => { sample.before.music = 'music.tension'; }, /^danger music played before$/);
  refuses(rules.defenderCue, during(2, {cues: ['9:Dawn:day']}), /^cue 9:Dawn:day at 2000$/,
    'a known sound that comes again is new');
  assert.equal(judged(rules.defenderCue, during(2, {cues: ['9:Work:work.build']})), null, 'the camp works on');
  refuses(rules.defenderCue, during(2, {news: ['World.Portals[left.portal.1].Health=9']}),
    /^news World\.Portals\[left\.portal\.1\]\.Health=9 at 2000$/, 'another portal');
  refuses(rules.defenderCue, during(2, {news: ['sounds.Played[]=portal.warning:x']}), /^news sounds\.Played/);
  refuses(rules.defenderCue, during(2, {news: ['Brief.Zombies=1']}), /^news Brief\.Zombies=1 at 2000$/);
  refuses(rules.defenderCue, sample => sample.during.splice(1), /^no record between 1000 and 3000$/);
  refuses(rules.defenderCue, sample => sample.during.splice(1, 1), /^no record between 1000 and 2000$/,
    'a warning can come and go in a gap');
  refuses(rules.defenderCue, sample => { sample.before.Elapsed = 1500; }, /^the record before the hit is from 1500$/);
  refuses(rules.defenderCue, sample => { sample.firstSpawnAt = 1000; }, /^the first defender came at 1000/);
});

test('RetaliationNotice_CueNoticeOrDelay_Violates', () => {
  const sound = '1000:Campaign:portal.destroy.permanent-destruction';
  const silent = sample => sample.during.forEach(row => { row.cues = []; });
  assert.equal(judged(rules.retaliationNotice, sample => { sample.near = false; silent(sample); }), null);
  refuses(rules.retaliationNotice, sample => { sample.near = false; }, /^cue 1000:Campaign:portal\.destroy/);
  refuses(rules.retaliationNotice, sample => { sample.known = false; },
    /^news campaign\.Map\.Markers\[left\.portal\.1\]\.Kind=ruin at 1000$/, 'an unknown portal shows no ruin');
  refuses(rules.retaliationNotice, sample => sample.during[1].news.push('campClock.Wave=1'), /^news campClock\.Wave=1/);
  refuses(rules.retaliationNotice, sample => sample.during[1].cues.push('9:Dawn:day'), /^cue 9:Dawn:day at 1500$/);
  refuses(rules.retaliationNotice, sample => { sample.during[1].music = 'music.tension'; }, /^danger music at 1500$/);
  assert.equal(judged(rules.retaliationNotice, sample => { sample.during[1].threat = true;
    sample.during[9].music = 'music.tension'; }), null, 'a zombie came near before the music');
  refuses(rules.retaliationNotice, sample => sample.during[1].cues.push('1900:Campaign:retaliation.warning'),
    /^cue 1900:Campaign:retaliation\.warning/);
  refuses(rules.retaliationNotice, sample => sample.during[1].cues.push(sound.replace('1000', '1900')),
    /^the portal was heard 2 times$/);
  refuses(rules.retaliationNotice, sample => sample.during[1].notices.push('They come'), /^text They come/);
  refuses(rules.retaliationNotice, sample => sample.during[1].hud.push('Portal lost'), /^text Portal lost/);
  refuses(rules.retaliationNotice, sample => { sample.waves[0].ReadyAt = 11_000; }, /is ready 10000 ms later$/);
  refuses(rules.retaliationNotice, sample => { sample.waves[0].TriggeredAt = 900; }, /was triggered at 900/);
  refuses(rules.retaliationNotice, sample => sample.during.splice(0, 2), /^no record between 1000 and 2000$/);
  refuses(rules.retaliationNotice, sample => sample.during.splice(-2), /^no record between 10000 and 11000$/);
  refuses(rules.retaliationNotice, sample => sample.during.splice(4, 1), /^no record between 2500 and 3500$/);
  refuses(rules.retaliationNotice, sample => { sample.until = 10_000; }, /^only 9000 ms were watched$/);
});

test('LivingCount_DelayedOrMissingZombie_Violates', () => {
  refuses(rules.livingCount, sample => { sample.releases[1].spawnAt[0] = 2500; }, /^spawn 1 of 2 came 2500 ms/);
  refuses(rules.livingCount, sample => sample.releases[1].spawnAt.pop(), /^1 of 2 spawns with 4 living zombies$/);
  refuses(rules.livingCount, sample => { sample.kept.after[0].Id = 'zombie-9'; }, /^zombie-1 is gone and did not die$/);
  refuses(rules.livingCount, sample => { sample.kept.died = ['zombie-1', 'zombie-2']; }, /^no zombie was kept$/);
  refuses(rules.livingCount, sample => { sample.kept.after[0].Items[0].Id = 9; }, /^zombie-1 has other items/);
  refuses(rules.livingCount, sample => sample.kept.after[0].Items.push({Id: 5, Definition: 'IT-07', Quantity: 1,
    Durability: 1}), /^zombie-1 has other items/);
  refuses(rules.livingCount, sample => { sample.kept.after[0].Items[0].Quantity = 3; }, /is better than before$/);
  refuses(rules.livingCount, sample => { sample.releases[1].living = 0; }, /^no two different living counts$/);
});

test('ReleaseSpan_WrongCountTimeOrSource_Violates', () => {
  refuses(judges.releaseSpan.judge, sample => sample.spawns.pop(), /^wave\.a released 1 of 2$/);
  refuses(judges.releaseSpan.judge, sample => { sample.spawns[1].At = 7100; }, /came from portal at 7100$/);
  refuses(judges.releaseSpan.judge, sample => { sample.spawns[1].At = 2000; }, /due at 3000$/);
  refuses(judges.releaseSpan.judge, sample => { sample.spawns[1].At = 6000; }, /due at 3000$/);
  refuses(judges.releaseSpan.judge, sample => { sample.spawns[1].Id = 'zombie-1'; }, /one zombie twice$/);
  refuses(judges.releaseSpan.judge, sample => { sample.spawns[1].SourceId = 'other'; }, /came from other/);
  refuses(judges.releaseSpan.judge, sample => sample.spawns.push({Id: 'zombie-3', WaveId: 'wave.b', SourceId: 'portal',
    At: 5000}), /^portal released wave\.b during wave\.a$/);
});

test('WaveOrder_FirstInQueueOrNoPriorityCase_Violates', () => {
  // A plain first-in queue lets the retaliation go first, because it was ready earlier.
  refuses(judges.waveOrder.judge, waves => { waves[2].StartedAt = 90; waves[1].StartedAt = 150; },
    /^retaliation \(ready 20, started 90\) started before defense /);
  assert.equal(judged(judges.waveOrder.judge, waves => { waves[1].ReadyAt = 10; }), 'no priority case');
  assert.equal(judged(judges.waveOrder.judge, waves => { waves.pop(); }), 'no priority case');
  refuses(judges.waveOrder.judge, waves => { waves[2].StartedAt = null; }, /StartedAt is missing$/);
  refuses(judges.waveOrder.judge, waves => { waves[2].StartedAt = 130; }, /started not at 100$/);
  refuses(judges.waveOrder.judge, waves => { waves[0].Kind = 'Other'; }, /has the unknown kind Other$/);
  const second = {Id: 'b', Kind: 'Defense', SourceId: 'portal', Trigger: 5, ReadyAt: 40, StartedAt: 90, WindowMs: 10};
  refuses(judges.waveOrder.judge, waves => {
    waves[1].StartedAt = 100;
    waves[2].StartedAt = 110;
    waves.push(second);
  },
    /^b .* started before defense/, 'the lower trigger number goes first');
});

test('NightWaves_SourceCountOrTime_Violates', () => {
  const {judge} = judges.nightWaves;
  assert.equal(judged(judge, night => { night.portals[0].DestroyedAt = night.portals[1].DestroyedAt = 10;
    night.waves.shift(); }), null, 'a side without a living portal sends nothing');
  assert.equal(judged(judge, night => { night.day = 1; night.waves = []; }), null, 'the first night is quiet');
  refuses(judge, night => { night.day = 1; }, /^night 1 has wave\.regular\.2\.portal\.0$/);
  refuses(judge, night => night.waves.push({...night.waves[0], Id: 'wave.x', SourceId: 'portal.3'}),
    /^night 2 has wave\.x$/);
  refuses(judge, night => night.waves.push({...night.waves[0]}), /^night 2 has 2 waves at portal\.0$/);
  refuses(judge, night => { night.waves = []; }, /^night 2 has 0 waves at portal\.0$/);
  refuses(judge, night => { night.portals[1].DestroyedAt = null; }, /^night 2 has wave\.regular\.2\.portal\.0$/);
  refuses(judge, night => { night.waves[0].Inputs.Count = 7; }, /has Count 7, not 6$/);
  refuses(judge, night => { night.waves[1].TriggeredAt = 5100; }, /was triggered at 5100$/);
  refuses(judge, night => { night.to = 5000; }, /without night 2$/);
});

test('DawnOnce_RepeatedOrOpeningDawn_Violates', () => {
  const {judge} = judges.dawnOnce;
  refuses(judge, sample => sample.events.push({Id: 3, Kind: 'Dawn', Subject: 'dawn.3', At: 18_000}),
    /^day 3 has 2 Dawn/);
  refuses(judge, sample => sample.events.push({Id: 3, Kind: 'Dawn', Subject: 'dawn.1', At: 0}), /^dawn\.1 came at 0$/);
  refuses(judge, sample => sample.events.pop(), /^day 3 has 0 Dawn events$/);
  refuses(judge, sample => { sample.until = 20_000; }, /^seen only until 20000$/);
  assert.equal(judged(judge, sample => sample.events.push({Id: 3, Kind: 'Nightfall', Subject: 'night.1', At: 1})),
    null, 'other events are no dawn');
});

test('PlantsRefilled_FullEveningOrPoorMorning_Violates', () => {
  const {plantsRefilled} = headless;
  const stock = (row, value) => sample => { sample.rows[row].Plants[0].Stock = value; };
  refuses(plantsRefilled, stock(1, 8), /^nobody took anything before the dawn at 5000$/);
  refuses(plantsRefilled, stock(2, 5), /^left\.berry\.1 has 5 after the dawn, not 8$/);
  refuses(plantsRefilled, stock(2, 9), /^left\.berry\.1 has 9 after the dawn, not 8$/);
  refuses(plantsRefilled, ({rows}) => rows.pop(), /^no plant changed at the dawn at 5000$/);
  refuses(plantsRefilled, ({rows}) => { rows[2].Elapsed = 60_000; }, /^no plant changed at the dawn at 5000$/);
  refuses(plantsRefilled, ({rows}) => { rows[2].Plants.pop(); }, /^left\.mushroom\.1 has undefined/);
  refuses(plantsRefilled, ({rows}) => rows.splice(0, 2), /^the plants were not seen before the dawn/);
});

test('WaveWalks_StandingJumpingOrHarmless_Violates', () => {
  const {judge} = judges.waveWalks;
  const trail = edit => sample => edit(sample.zombies[0].trail);
  refuses(judge, trail(points => points.splice(1)), /^wave\.a never arrived$/);
  refuses(judge, trail(points => { points[1].X = 60_000; }),
    /^zombie-1 moved from 101000 to 60000 in 25000 ms, pushed 0$/);
  refuses(judge, trail(points => { points[0].X = 90_000; }), /^zombie-1 began at 90000$/);
  refuses(judge, trail(points => { points[0].Pushed = null; }), /^zombie-1 has no push at its beginning$/);
  refuses(judge, sample => { sample.harm[0].At = 71_000; }, /^wave\.a arrived at 50000 and harmed nobody until 70000$/);
  refuses(judge, sample => { sample.harm[0].At = 49_000; }, /harmed nobody/, 'harm before the arrival proves nothing');
  refuses(judge, sample => { sample.harm[0].By = ['zombie-9']; }, /harmed nobody/, 'the harm of another wave');
  refuses(judge, sample => { sample.zombies[0].Archetype = 'runner'; }, /has no speed for runner$/);
  assert.equal(judged(judge, sample => {
    sample.zombies[0].trail.pop();
    sample.zombies[0].trail[1].Guard = 62_000;
    sample.harm[0].At = 30_000;
  }), null, 'a defender before the wall counts too');
});

// A blow pushes a zombie farther than it walks in that time. The numbers of the first push are those of a real run: a
// club took a runner 0.8 u back in 241 ms.
test('WaveWalks_PushOfABlow_ExplainsOnlyItsOwnWay', () => {
  const {judge} = judges.waveWalks;
  const pushed = (X, Pushed, more = [], Hits = 1) => sample => {
    sample.speeds = {runner: 2.7};
    sample.spawnX = -38_300;
    sample.faceX = -28_000;
    sample.harm[0].At = 2000;
    const from = {Elapsed: 1000, X: -38_350.2, Pushed: 0, Hits: 0, Health: 45, Guard: -37_000};
    Object.assign(sample.zombies[0], {Archetype: 'runner', trail: [from, ...more,
      {...from, Elapsed: 1241, X, Pushed, Hits}]});
  };
  assert.equal(judged(judge, pushed(-39_299.5, -800)), null, 'a push and a walk');
  refuses(judge, pushed(-39_299.5, 0), /^zombie-1 moved from -38350.2 to -39299.5 in 241 ms, pushed 0$/, 'no push');
  refuses(judge, pushed(-39_299.5, 800), /in 241 ms, pushed 800$/, 'a push to the other side');
  refuses(judge, pushed(-40_000, -800), /to -40000 in 241 ms, pushed -800$/, 'far beyond the walk and the push');
  refuses(judge, pushed(-38_350.2, -1200), /pushed -1200$/, 'a push that did not move it');
  assert.equal(judged(judge, pushed(-38_350.2, 0)), null);
  // A point of the public records tells no push. It lies before or after the push of its time, and nowhere else.
  const met = X => [{Elapsed: 1100, X, Pushed: null, Hits: null, Health: 45, Guard: -37_000}];
  for (const X of [-38_300, -39_200]) assert.equal(judged(judge, pushed(-39_299.5, -800, met(X))), null, String(X));
  for (const X of [-37_500, -40_000]) refuses(judge, pushed(-39_299.5, -800, met(X)), /pushed -800 to 0$/, String(X));
  refuses(judge, pushed(-39_999, -800, met(-39_200)), /to -39999 in 241 ms, pushed -800$/, 'one push counts once');
  // Two hits can push it out and back again between the two rows. The walk until the point is 370 at most.
  for (const X of [-38_350.2 + 800, -38_350.2 - 800, -38_350.2 - 2369]) {
    assert.equal(judged(judge, pushed(-38_350.2, 0, met(X), 2)), null, String(X));
    refuses(judge, pushed(-38_350.2, 0, met(X), 1), /pushed 0$/, 'one hit does not push it out and back, ' + X);
  }
  refuses(judge, pushed(-38_350.2, 0, met(-38_350.2 - 2371), 2), /pushed -2000 to 2000$/, 'farther than one hit pushes');
  assert.equal(judged(judge, pushed(-39_150.2, -800, met(-38_350.2 + 1569), 2)), null, 'out by 1200 and back by 2000');
  refuses(judge, pushed(-39_150.2, -800, met(-38_350.2 + 1571), 2), /pushed -2000 to 1200$/);
  const early = (Pushed, Hits = 5) => sample => {
    for (const point of sample.zombies[0].trail) Object.assign(point, {X: point.X - 9000, Pushed, Hits});
  };
  assert.equal(judged(judge, early(-9000)), null, 'a push before the first row');
  refuses(judge, early(0), /^zombie-1 began at 92000$/);
  refuses(judge, early(-9000, 4), /^zombie-1 was pushed 9000 by 4 hits until 1000$/, 'too far before the first row');
  // The push is measured, so it always explains the place. Only the hits tell whether it can be true.
  assert.equal(judged(judge, pushed(-40_350.2, -2000)), null, 'the farthest push of one hit');
  refuses(judge, pushed(-68_350.2, -30_000), /^zombie-1 was pushed 30000 by 1 hits until 1241$/);
  refuses(judge, pushed(-40_351.2, -2001), /^zombie-1 was pushed 2001 by 1 hits until 1241$/);
  assert.equal(judged(judge, pushed(-42_350.2, -4000, [], 2)), null, 'two hits');
  refuses(judge, pushed(-39_299.5, -800, [], 0), /^zombie-1 was pushed 800 by 0 hits until 1241$/, 'no hit at all');
  refuses(judge, pushed(-38_350.2, 0, [], -1), /^zombie-1 was pushed 0 by -1 hits until 1241$/, 'hits do not go back');
  refuses(judge, pushed(-38_350.2, 0, [], null), /^zombie-1 has a push without its hits at 1241$/);
});

// A zombie can die before the audit tells of the blow that pushed it. Then only the public record has the number of its
// hits. The numbers are those of a real run: in one step of 511 ms the defenders passed a runner and hit it from behind.
test('WaveWalks_BlowAfterTheLastRow_CountsByItsPublicNumber', () => {
  const {judge} = judges.waveWalks;
  const met = (X, Hits, more = []) => sample => {
    sample.speeds = {runner: 2.7};
    sample.spawnX = -50_700;
    sample.faceX = -28_000;
    const last = {Elapsed: 1000, X: -50_794.5, Pushed: 0, Hits: 0, Health: 45, Guard: -49_433};
    Object.assign(sample.zombies[0], {Archetype: 'runner', trail: [last,
      {...last, Elapsed: 1545, X, Pushed: null, Hits}, ...more.map(point => ({...last, ...point}))]});
    sample.harm[0].At = 1560;
  };
  assert.equal(judged(judge, met(-47_780, 2)), null, 'the public record has its hits');
  assert.equal(judged(judge, met(-47_780, 1)), null, 'one push is enough');
  refuses(judge, met(-47_780, null), /to -47780 in 545 ms, pushed 0$/, 'no hit is known');
  refuses(judge, met(-47_780, 0), /pushed 0$/, 'no hit');
  refuses(judge, met(-47_220, 1), /to -47220 in 545 ms, pushed -2000 to 2000$/, 'farther than a walk and one push');
  // One hit moves both points after it, so it does not explain a second way between them.
  const next = (X, Hits) => met(-47_780, 1, [{Elapsed: 1561, X, Pushed: null, Hits}]);
  assert.equal(judged(judge, next(-47_750, 1)), null, 'a short walk after the push');
  assert.equal(judged(judge, next(-49_700, 2)), null, 'a second hit from the other side');
  refuses(judge, next(-49_700, 1), /from -47780 to -49700 in 16 ms, pushed 0$/, 'one hit pushes once');
  refuses(judge, next(-49_700, null), /pushed 0$/, 'a record without a hit after one with a hit');
  // An audit row behind the point knows all pushes, so the public number changes nothing.
  refuses(judge, met(-47_780, 2, [{Elapsed: 1560, X: -49_300}]), /pushed 0$/, 'the audit tells of no hit');
});

test('Difficulty_PlayersOrLivingZombies_Violates', () => {
  assert.equal(judged(rules.difficulty, sample => { sample.runs.pop(); }), null, 'one run is enough here');
  refuses(rules.difficulty, sample => { sample.runs[1].waves[0].Count = 12; }, /^4 players have other waves than 1/);
  refuses(rules.difficulty, sample => { sample.stage.after[0].Maximum = 80; }, /^zombie-1 has maximum health 80$/);
  refuses(rules.difficulty, sample => { sample.stage.after[1].Health = 65; }, /^zombie-2 has health 65, not 60$/);
  refuses(rules.difficulty, sample => { sample.stage.after[0].Archetype = 'brute'; }, /^zombie-1 became brute$/);
  refuses(rules.difficulty, sample => { sample.stage.after[0].Items[0].Id = 4; }, /^zombie-1 has other items/);
  refuses(rules.difficulty, sample => { sample.stage.after.shift(); }, /^zombie-1 is gone after the stage change$/);
  refuses(rules.difficulty, sample => { sample.stage.to = 0; }, /^the stage went from 0 to 0$/);
});

test('DeathLoot_AnythingNewMoreOrMissing_Violates', () => {
  assert.equal(rules.deathLoot(judges.deathLoot.good), null, 'the same items, two shots');
  const own = (sample, place) => sample[place].Items;
  assert.equal(judged(rules.deathLoot, sample => { own(sample, 'living')[1].Quantity = 31;
    sample.arrows.shot = 2; }), null, 'a last shot after the last look');
  assert.equal(judged(rules.deathLoot, sample => { own(sample, 'corpse')[0].Durability = 99; }), null, 'a last strike');
  refuses(rules.deathLoot, sample => { own(sample, 'corpse')[0].Durability = 98; }, /IT-01 has condition 98, not 100/,
    'more than one strike');
  refuses(rules.deathLoot, sample => { sample.wear[0].Definition = 'IT-02'; own(sample, 'corpse')[0].Durability = 99; },
    /condition 99, not 100/, 'nothing wears this item out');
  assert.equal(judged(rules.deathLoot, sample => { own(sample, 'corpse').splice(1); sample.arrows.shot = 32; }), null,
    'all arrows shot');
  refuses(rules.deathLoot, sample => own(sample, 'corpse').push({...own(sample, 'corpse')[0], Id: 9}),
    /9 IT-01 is new/);
  refuses(rules.deathLoot, sample => { own(sample, 'corpse')[0].Quantity = 3; }, /grew from 2 to 3/);
  refuses(rules.deathLoot, sample => { own(sample, 'corpse')[0].Quantity = 1; }, /lost 1/);
  refuses(rules.deathLoot, sample => { own(sample, 'corpse')[0].Durability = 101; }, /condition 101, not 100/);
  refuses(rules.deathLoot, sample => { own(sample, 'corpse')[0].Durability = null; }, /condition null/);
  refuses(rules.deathLoot, sample => own(sample, 'corpse').splice(0, 1), /1 IT-01 is missing/);
  refuses(rules.deathLoot, sample => { sample.arrows.shot = 3; }, /30 arrows left after 3 shots with 32/);
  refuses(rules.deathLoot, sample => own(sample, 'corpse').splice(1), /0 arrows left/);
  refuses(rules.deathLoot, sample => { sample.corpse.Id = 'zombie-2'; }, /the corpse is of zombie-2/);
});

test('ArrowsFall_RiseOrFreeShot_Violates', () => {
  const {arrowsFall} = headless;
  refuses(arrowsFall, sample => { sample.rows[2].Arrows = 30; }, /got arrows at 3300/);
  refuses(arrowsFall, sample => { sample.rows[1].Arrows = 30; },
    /used 0 arrows for 1 shots until 2000.*right\.wall\.1/);
  refuses(arrowsFall, sample => { sample.rows[2].Arrows = 27; }, /used 3 arrows for 2 shots/);
  refuses(arrowsFall, sample => sample.rows.splice(1), /not seen after its first shot/);
});

test('SpawnLoot_MissingPromise_Violates', () => {
  const {spawnLoot} = headless;
  const items = sample => sample.zombie.Items;
  assert.equal(judged(spawnLoot, sample => { sample.zombie.Archetype = 'runner'; items(sample).splice(2); }), null);
  refuses(spawnLoot, sample => items(sample).splice(0, 1), /no money/);
  refuses(spawnLoot, sample => items(sample).splice(1, 1), /no trousers/);
  refuses(spawnLoot, sample => { items(sample)[2].Durability = 0; }, /no usable bow/);
  refuses(spawnLoot, sample => { items(sample)[3].Quantity = 23; }, /no 24 arrows but 23/);
  refuses(spawnLoot, sample => { sample.zombie.Archetype = 'armored'; }, /no usable body armor/);
});

test('StashKept_ItemsMovedByAZombie_Violates', () => {
  const {stashKept} = headless;
  refuses(stashKept, sample => { sample.zombies[0].last[0].Id = 1; }, /holds item 1 of the stash/);
  refuses(stashKept, sample => { sample.zombies[0].last[0].Id = 7; }, /got item 7/);
  refuses(stashKept, sample => { sample.zombies[0].last[0].Quantity = 5; }, /got item 11/);
  refuses(stashKept, sample => { sample.zombies[1].first[0].Id = 2; }, /came with a zombie/);
  refuses(stashKept, sample => sample.after.push(99), /99 came into the stash from nowhere/);
  refuses(stashKept, sample => sample.after.shift(), /1 left the stash to nobody/);
  refuses(stashKept, sample => { sample.supplies = [1]; }, /3 left the stash to nobody/);
  refuses(stashKept, sample => sample.ever.push(3), /a zombie held item 3 of the stash/);
  refuses(stashKept, sample => { sample.zombies[0].last[0].Id = 3; }, /holds item 3 of the stash/);
});

test('RequireBodies_BodyThatLoadsLater_Fails', () => {
  const at = Bodies => ({campaign: {Crowd: {Bodies}}});
  assert.doesNotThrow(() => headless.helpers.requireBodies(at(8)));
  for (const row of [at(1), at(7), at(undefined), {campaign: null}, {}]) {
    assert.throws(() => headless.helpers.requireBodies(row), /^Error: CAMPAIGN_BODIES (1|7|undefined) of 8 loaded/);
  }
});

test('ContactLimits_TooManyOrNoStrikers_Violates', () => {
  const {contactLimits, shareOut} = headless;
  const strikes = sample => sample.rows[0].strikes;
  const at = (index, ...Targets) => ({Id: 'zombie-' + index, Targets});
  assert.deepEqual(shareOut(judges.contactLimits.good.rows[0].strikes).counts, {'right.wall.1': 6, 'survivor-01': 3,
    'survivor-02': 1});
  assert.deepEqual(shareOut([at(1, 'survivor-01', 'main'), at(2, 'survivor-01'), at(3, 'survivor-01'),
    at(4, 'survivor-01')]).counts, {'survivor-01': 3, main: 1}, 'the one with a choice makes room');
  refuses(contactLimits, sample => strikes(sample).push(at(20, 'right.wall.1')), /11 strikes at 1000, and zombie-20/);
  refuses(contactLimits, sample => strikes(sample).push(at(20, 'survivor-01'), at(21, 'survivor-01'),
    at(22, 'survivor-01')), /too many at survivor-01/);
  refuses(contactLimits, sample => { sample.rows[0].strikes = [1, 2, 3, 4].map(index => at(index, 'survivor-01')); },
    /too many at survivor-01/);
  refuses(contactLimits, sample => { strikes(sample)[1].Id = 'zombie-1'; }, /strikes twice/);
  const few = sample => { strikes(sample).splice(0, 5); sample.needs = 'structure'; };
  refuses(contactLimits, few, /no structure had two attackers/);
  assert.equal(judged(contactLimits, sample => { sample.needs = 'structure'; }), null);
  const nobody = /^no zombie had to wait 1000 ms at a survivor, only 0$/;
  refuses(contactLimits, sample => sample.rows[0].around['survivor-01'].pop(), nobody, 'nobody had to wait');
  refuses(contactLimits, sample => strikes(sample).splice(6, 2), nobody, 'a free place that nobody took');
  refuses(contactLimits, sample => { sample.rows[0].Until = 1999; }, /, only 999$/, 'the look ends too early');
  const parts = (sample, next, more = {}) => {
    const [row] = sample.rows;
    sample.rows = [{...row, Until: 1500}, {...structuredClone(row), Elapsed: next, Until: next + 600, ...more}];
  };
  assert.equal(judged(contactLimits, sample => parts(sample, 1600)), null, 'one wait in two rows');
  refuses(contactLimits, sample => parts(sample, 1800), /, only 600$/, 'nobody knows what happened in between');
  refuses(contactLimits, sample => parts(sample, 1600, {around: {...sample.rows[0].around,
    'survivor-01': [7, 8, 9, 10, 12].map(index => 'zombie-' + index)}}), /, only 600$/, 'another zombie waits');
  refuses(contactLimits, sample => { delete sample.rows[0].around['survivor-02']; }, /^nobody counted .* survivor-02 at/);
  refuses(contactLimits, sample => { sample.needs = 'camp'; }, /^nobody knows the need camp$/);
});

test('WarriorsHold_TripFromAnAttackedSide_Violates', () => {
  const {warriorsHold} = headless;
  const leaves = sample => sample.trips[1].Ids.push('survivor-02');
  const zombie = more => sample => {
    leaves(sample);
    for (const row of sample.rows) Object.assign(row.Zombies[0], more);
  };
  refuses(warriorsHold, leaves, /^survivor-02 walks to loot at 1500 while its side Right is attacked$/);
  refuses(warriorsHold, zombie({X: 0}), /^survivor-01 walks to loot/, 'the main building belongs to both sides');
  for (const more of [{Mode: 'Retreat'}, {X: 90_001}]) {
    refuses(warriorsHold, zombie(more), /^no side with a warrior was attacked$/, JSON.stringify(more));
  }
  refuses(warriorsHold, zombie({X: -60_000}), /^survivor-01 walks to loot at 1500 while its side Left/);
  refuses(warriorsHold, sample => { leaves(sample); sample.rows[1].Zombies[0].Id = 'zombie-2'; },
    /^no side with a warrior was attacked$/, 'the attack is not proven for the whole time');
  refuses(warriorsHold, sample => { leaves(sample); sample.rows[0].Warriors[1].Side = 'Left'; },
    /^no side with a warrior was attacked$/, 'a warrior that just changed its side');
  refuses(warriorsHold, sample => { for (const trip of sample.trips) trip.Ids = []; }, /^nobody ever walked to loot$/);
});

test('OneHitPerSpit_SecondEndOrZombieHit_Violates', () => {
  const {oneHitPerSpit} = headless;
  const [first, second] = [0, 10];
  assert.equal(judged(oneHitPerSpit, sample => sample.impacts.splice(second, 1)), null, 'spits without an impact');
  refuses(oneHitPerSpit, sample => { sample.impacts[second].Id = 'a'; }, /spit a ended twice/);
  refuses(oneHitPerSpit, sample => sample.impacts.push({...sample.impacts[first], TargetId: 'survivor-09'}),
    /spit a ended twice/, 'two victims in one moment');
  assert.equal(judged(oneHitPerSpit, sample => sample.impacts.push({...sample.impacts[first]})), null,
    'one end that stands in two records');
  refuses(oneHitPerSpit, sample => { sample.impacts[second].TargetId = 'zombie-2'; }, /ended at Terrain zombie-2/);
  refuses(oneHitPerSpit, sample => { sample.impacts[second].Kind = 'Wildlife'; }, /ended at Wildlife/);
  refuses(oneHitPerSpit, sample => { sample.impacts[second].Id = 'z'; }, /never flew/);
  refuses(oneHitPerSpit, sample => sample.impacts.splice(first, 10), /no spit hit a survivor or a defense/);
});

test('AcidEffect_AnyLossWithoutAHit_Violates', () => {
  const {acidEffect} = rules;
  const after = sample => sample.exposed.after[0];
  assert.equal(judged(acidEffect, sample => { Object.assign(after(sample), {Health: 0, Status: 'dead',
    Collides: false}); sample.explained[0].Health = 90; }), null, 'killed by a blow');
  refuses(acidEffect, sample => { after(sample).Health = 81; }, /exposed survivor-01 lost 9 health, explained 8/);
  refuses(acidEffect, sample => { after(sample).Speed = 2.8; }, /walks at 2.8, not at 3/);
  refuses(acidEffect, sample => { after(sample).Durability = 140; }, /lost 10 durability, explained 1/);
  refuses(acidEffect, sample => { after(sample).Status = 'poisoned'; }, /became poisoned/);
  refuses(acidEffect, sample => { after(sample).Collides = false; }, /collides false/);
  refuses(acidEffect, sample => { sample.exposed.after.reverse().pop(); }, /survivor-01 has no row/);
  refuses(acidEffect, sample => { sample.explained = []; }, /explained 0/);
  refuses(acidEffect, sample => { sample.control.after[0].Health = 89; }, /control survivor-02 lost 1 health/);
});

test('AcidSample_LossInTheStain_IsExplainedByHitsOnly', () => {
  const {acidSample, campaignContent} = headless.helpers;
  const content = campaignContent(repository);
  const person = (Id, Health, Durability) => ({Id, Health, Items: [itemOf(1, 'IT-04', Durability)]});
  const zombie = {Id: 'zombie-1', Archetype: 'shambler', Items: [itemOf(2, 'IT-01', null)]};
  const rows = [[0, 100, 50], [1000, 92, 49], [15_000, 92, 49]].map(([Elapsed, health, worn]) => ({Elapsed,
    People: [person('survivor-01', health, worn), person('survivor-02', 80, 60)], Zombies: [zombie]}));
  const told = {impacts: new Map(), strikes: new Map([['s', {Id: 'zombie-1', Since: -300, Lands: 900,
    Targets: ['survivor-01']}]]),
    places: rows.map(row => ({at: row.Elapsed, sites: [{Id: 'right.wall.1', Health: 250}], people: [
      {Id: 'survivor-01', X: 30_000, Movement: 'idle', StrikeAt: row.Elapsed ? 800 : null},
      {Id: 'survivor-02', X: 40_000, Movement: 'idle', StrikeAt: null}]}))};
  const burst = {Id: 'zombie-9', X: 29_000, At: 500};
  const sample = acidSample(content, rows, told, burst);
  assert.deepEqual(sample.exposed.before.map(member => member.Id), ['survivor-01', 'right.wall.1']);
  assert.deepEqual(sample.control.before.map(member => member.Id), ['survivor-02']);
  assert.deepEqual(sample.explained, [{Id: 'survivor-01', Health: 8, Wear: 1}]);
  assert.equal(rules.acidEffect(sample), null);
  // On a busy computer the game does more than one step between two records, so an audit row can have no record of its
  // own moment. The record before it then tells where everybody stood.
  told.places[0].at = -40;
  assert.deepEqual(acidSample(content, rows, told, burst), sample);
  // The first record that shows a strike can come after the audit row with its wear.
  told.places[1].at = 1040;
  assert.deepEqual(acidSample(content, rows, told, burst), sample);
  for (const row of told.places) if (row.people[0].StrikeAt) row.people[0].StrikeAt = 1020;
  assert.match(rules.acidEffect(acidSample(content, rows, told, burst)), /survivor-01 lost 1 durability, explained 0/);
  for (const row of told.places) if (row.people[0].StrikeAt) row.people[0].StrikeAt = 800;
  // A blow hurts when it lands, not when it begins, and a cancelled one never does.
  for (const Lands of [null, 0, 1001]) {
    told.strikes.get('s').Lands = Lands;
    assert.match(rules.acidEffect(acidSample(content, rows, told, burst)), /survivor-01 lost 8 health, explained 0/);
  }
  told.strikes.clear();
  assert.match(rules.acidEffect(acidSample(content, rows, told, burst)), /survivor-01 lost 8 health, explained 0/);
  // A zombie that died between two records can have struck once more, but only in its own gap and at its own victims.
  told.unseen = [{Id: 'zombie-1', From: 700, Until: 950, Targets: ['survivor-01']}];
  assert.equal(rules.acidEffect(acidSample(content, rows, told, burst)), null);
  for (const change of [{Targets: ['survivor-02']}, {From: 1000, Until: 1200}]) {
    told.unseen = [{Id: 'zombie-1', From: 700, Until: 950, Targets: ['survivor-01'], ...change}];
    assert.match(rules.acidEffect(acidSample(content, rows, told, burst)), /survivor-01 lost 8 health, explained 0/);
  }
});

const itemOf = (Id, Definition, Durability) => ({Id, Definition, Quantity: 1, Durability});

test('AcidSample_GainOfHealth_IsExplainedByRestOrOneMeal', () => {
  const {healedBy} = headless.helpers;
  const gain = (amount, more = {}) => healedBy(amount, {rest: 2, raw: 0, meals: [8, 15, 30], full: false, ...more});
  assert.deepEqual([gain(1.5), gain(16.5), gain(30)], [1.5, 16.5, 30]);
  assert.deepEqual([gain(12), gain(24), gain(40)], [2, 2, 2], 'no meal gives so much');
  assert.equal(gain(12, {raw: 5}), 12, 'a meal and a hit');
  assert.equal(gain(4, {full: true}), 4, 'the health was nearly full');
});

test('EffectCounts_CountBesideTheRows_Violates', () => {
  const {effectCounts} = headless;
  refuses(effectCounts, sample => { sample.rows[0].Spits = 2; }, /1 spits are drawn at 1000, 2 fly/);
  refuses(effectCounts, sample => { sample.rows[2].Effect.Bursts = 0; }, /0 Bursts at 3100, not 1/);
  refuses(effectCounts, sample => { sample.rows[4].Effect.Stains = 1; }, /1 Stains at 23000, not 0/);
  refuses(effectCounts, sample => sample.rows.splice(1, 1), /no Splashes were ever drawn/);
  refuses(effectCounts, sample => sample.rows.pop(), /no stain was seen to its end/);
  assert.equal(judged(effectCounts, sample => { sample.bursts = Array(5).fill(3000); for (const row of
    sample.rows.slice(2, 4)) { row.Effect.Stains = 4; } sample.rows[2].Effect.Bursts = 4; }), null, 'at most four');
});

test('SpeedOf_LoadAndTableSpeed_MeasureOnlyLightZombies', () => {
  const {speedOf, variantTraits} = headless;
  const content = headless.helpers.campaignContent(repository);
  const heaviest = content.items.definitions.reduce((a, b) => a.weightKilograms > b.weightKilograms ? a : b);
  const rowsOf = (speed, Items) => [0, 1000, 11_000, 21_000].map(Elapsed => ({Elapsed, Zombies: [{Id: 'zombie-1',
    X: 282_000 - speed * Elapsed, Items}]}));
  const light = [{Id: 1, Definition: 'IT-01', Quantity: 3, Durability: null}];
  const heavy = [{Id: 1, Definition: heaviest.id, Quantity: Math.ceil(25 / heaviest.weightKilograms),
    Durability: null}];
  assert.equal(speedOf(rowsOf(1.5, light), 'zombie-1', content).Speed, 1.5);
  assert.equal(speedOf(rowsOf(1.2, heavy), 'zombie-1', content), null, 'too heavy to measure');
  assert(speedOf(rowsOf(1.2, heavy), 'zombie-1', content, true).Kilograms > 20, 'unless asked for');
  assert.equal(speedOf(rowsOf(1.5, light).slice(0, 2), 'zombie-1', content), null, 'too short');
  refuses(variantTraits, sample => { sample.seen[0].Speed = 1.425; }, /walks at 1.425, not at 1.5/);
  refuses(variantTraits, sample => { sample.seen[0].Maximum = 60; }, /has maximum health 60/);
  refuses(variantTraits, sample => { sample.seen[0].Archetype = 'runner'; }, /shambler was never measured/);
});

test('ContactLimits_MostAttackers_CountPerKindOfTarget', () => {
  const {mostAttackers} = headless.helpers;
  const strikes = ['zombie-1', 'zombie-2', 'zombie-3'].map((Id, index) => ({Id,
    Targets: [index < 2 ? 'left.wall.1' : 'survivor-01']}));
  assert.deepEqual(mostAttackers([{Elapsed: 1, strikes}, {Elapsed: 2, strikes: []}]), {structure: 2, survivor: 1});
});

test('PlayerPost_ArchersAndArms_KeepTheirDistance', () => {
  const {postBetween, boldWay} = headless.helpers;
  const at = (...places) => ({Zombies: places.map(X => ({X, Archetype: 'brute', Items: []}))});
  assert.equal(postBetween(at()), 0);
  assert.equal(postBetween(at(-37_000)), 0, 'from here he reaches the stain before the wall');
  assert.equal(postBetween(at(20_000)), -6000, 'farther away than a bow reaches');
  assert.equal(postBetween(at(-22_000, 60_000)), 4000, 'the same on the other side');
  assert.equal(postBetween(at(30_000, -20_000)), 5000, 'the middle, if both sides are near');
  assert.equal(boldWay(at(16_000), 0, 10_000), true);
  assert.equal(boldWay(at(14_000), 0, 10_000), false, 'an arm is near');
  const archer = shots => ({Zombies: [{X: 16_000, Archetype: 'archer', Items: [itemOf(1, 'IT-07', 50),
    {...itemOf(2, 'IT-02', null), Quantity: shots}]}]});
  assert.equal(boldWay(archer(3), 0, 10_000), false, 'a bow is near');
  assert.equal(boldWay(archer(0), 0, 10_000), true, 'a bow without arrows');
});

test('SpeedsAt_SlowerInTheStain_IsMeasured', () => {
  const {speedsAt} = headless.helpers;
  const places = [];
  for (let [at, X] = [0, 0]; X <= 20_000; at += 100, X += X >= 7000 && X < 13_000 ? 150 : 300) {
    places.push({at, people: [{Id: 'survivor-01', X, Movement: 'walk'}]});
  }
  const burst = {X: 10_000, At: 0};
  const {before, after} = speedsAt({places}, 'survivor-01', burst, 0)['survivor-01'];
  assert.deepEqual([before, Math.round(after * 10) / 10], [3, 1.5]);
  assert.equal(speedsAt({places: places.slice(0, 3)}, 'survivor-01', burst, 0)['survivor-01'].after, null);
});

test('RetreatSet_OlderZombieStillAttacking_Violates', () => {
  const {retreatSet, atDawn} = headless;
  const after = sample => sample.rows[1];
  assert.deepEqual(atDawn(judges.retreatSet.good.rows, 5000).younger.map(zombie => zombie.Id), ['zombie-2']);
  refuses(retreatSet, sample => { after(sample).Zombies[0].Mode = 'Attack'; }, /zombie-1 has mode Attack after/);
  refuses(retreatSet, sample => { sample.rows[0].Zombies[0].Mode = 'Retreat'; }, /mode Retreat before the dawn/);
  refuses(retreatSet, sample => after(sample).Zombies.shift(), /no zombie lived over the dawn/);
  refuses(retreatSet, sample => { after(sample).Elapsed = 7000; }, /first row after the dawn is from 7000/);
  refuses(retreatSet, sample => sample.rows.pop(), /no rows on both sides/);
});

test('RetreatTarget_FartherOrDestroyedPortal_Violates', () => {
  const {retreatTarget} = headless;
  const goes = (X, DestinationId, destroyed = []) => sample => {
    Object.assign(sample.zombie, {X, DestinationId});
    for (const portal of sample.portals) if (destroyed.includes(portal.Id)) portal.DestroyedAt = 10;
  };
  assert.equal(judged(retreatTarget, goes(-60_000, 'right.portal.2', ['left.portal.1'])), null, 'the other side');
  assert.equal(judged(retreatTarget, goes(235_000, 'right.portal.2')), null, 'equally far');
  refuses(retreatTarget, goes(60_000, 'right.portal.3'), /goes to right.portal.3, not to right.portal.2/);
  refuses(retreatTarget, goes(60_000, 'right.portal.1'), /goes to right.portal.1, not to right.portal.2/);
  refuses(retreatTarget, goes(60_000, 'left.portal.1'), /not to right.portal.2/);
  refuses(retreatTarget, goes(60_000, 'right.portal.2', ['left.portal.1', 'right.portal.2', 'right.portal.3']),
    /no portal lives/);
});

test('ExitClean_AnythingLeft_Violates', () => {
  const {exitClean} = headless;
  refuses(exitClean, sample => sample.after.bodies.push('zombie-1'), /left a corpse/);
  refuses(exitClean, sample => sample.after.living.push('zombie-1'), /still lives/);
  refuses(exitClean, sample => sample.after.items.push(1), /item 1 of zombie-1 is still there/);
  refuses(exitClean, sample => sample.before.living.shift(), /did not live before/);
});

test('EndsOf_ExitDeathOrReturn_AreToldApart', () => {
  const {endsOf, campaignContent} = headless.helpers;
  const content = campaignContent(repository);
  const Portals = [{Id: 'left.portal.1', X: -100_000, DestroyedAt: null}];
  const zombie = {Id: 'zombie-1', Archetype: 'shambler', Mode: 'Retreat', DestinationId: 'left.portal.1',
    Items: [itemOf(7, 'IT-01', null)]};
  const other = {...zombie, Id: 'zombie-2', X: -50_000, Items: []};
  const helper = {Id: 'survivor-01', Items: [itemOf(8, 'IT-01', null)]};
  const rowsOf = (...places) => places.map((X, index) => ({Elapsed: index * 1000, Portals, People: [helper],
    Zombies: X === null ? [other] : [{...zombie, X}, other]}));
  const told = (...bodies) => ({read: () => ({bodies: new Map(bodies.map(X => ['zombie-1', {X}]))})});
  const end = (rows, ...bodies) => endsOf(content, rows, told(...bodies), [zombie])[0];
  const home = rowsOf(-98_000, -99_500, null);
  assert.deepEqual([end(home).end, end(home).through, end(home).side], ['left', 'left.portal.1', 'left']);
  assert.equal(end(rowsOf(-98_000, -99_500)).end, 'alive');
  assert.equal(end(rowsOf(-60_000, -61_500, null), -61_500).end, 'killed');
  assert.throws(() => end(home, -99_800), /left a corpse/);
  assert.throws(() => end(rowsOf(-60_000, -61_500, null)), /zombie-1 left 38500 before left.portal.1/);
  assert.throws(() => end(rowsOf(-98_500, -99_500, null, -99_500, null)), /zombie-1 came back/);
  home[2].People.push({Id: 'survivor-02', Items: [itemOf(7, 'IT-01', null)]});
  assert.throws(() => end(home), /item 7 of zombie-1 is still there/);
});

test('WentHome_NearThePortalWithoutBody_IsNoLoss', () => {
  const {wentHome, campaignContent} = headless.helpers;
  const content = campaignContent(repository);
  const home = (X, dead = [], DestroyedAt = null) => wentHome(content, {Elapsed: 0, Zombies: [{Id: 'zombie-1',
    Archetype: 'runner', X}]}, {Elapsed: 900, Zombies: [], Portals: [{Id: 'left.portal.1', X: -100_000,
    DestroyedAt}]}, dead);
  assert.deepEqual(home(-101_700), ['zombie-1']);
  assert.deepEqual(home(-90_000), [], 'too far away to be home');
  assert.deepEqual(home(-101_700, ['zombie-1']), [], 'it died');
  assert.deepEqual(home(-101_700, [], 5), [], 'a destroyed portal');
});

test('WentHome_ZombieThatVanishes_StaysInTheComparison', () => {
  const {wentHome, campaignContent} = headless.helpers;
  const content = campaignContent(repository);
  const {rules} = headless;
  const Portals = [{Id: 'left.portal.1', X: -100_000, DestroyedAt: null}];
  const sample = structuredClone(judges.difficulty.good);
  const [near, far] = [-99_800, -60_000];
  sample.stage.before.forEach((zombie, index) => { zombie.X = index ? near : far; });
  const read = (after, Elapsed = 900) => {
    const home = wentHome(content, {Elapsed: 0, Zombies: sample.stage.before}, {Elapsed, Zombies: after, Portals}, []);
    const before = sample.stage.before.filter(zombie => !home.includes(zombie.Id));
    return rules.difficulty({...sample, stage: {...sample.stage, before, after}});
  };
  assert.equal(read(sample.stage.after.filter(({Id}) => Id !== sample.stage.before[1].Id)), null, 'one went home');
  assert.match(read(sample.stage.after.slice(1)), /^zombie-1 is gone after the stage change$/);
  assert.throws(() => read(sample.stage.after.slice(1), 20_000), /^Error: CAMPAIGN_HOME_GAP 20000/);
});

test('Standing_OneZombieMoved_IsNoStandstill', () => {
  const {standing} = headless.helpers;
  const rowsOf = (first, last, Waves = [], Archetype = 'shambler') => {
    const zombies = X => [{Id: 'zombie-1', X: 43_000, Archetype, Items: []}, {Id: 'zombie-2', X, Archetype: 'shambler',
      Items: []}];
    return [{Elapsed: 1000, Waves: [], Zombies: zombies(first)}, {Elapsed: 9000, Waves, Zombies: zombies(last)}];
  };
  assert.equal(standing(rowsOf(39_000, 39_000), 16_000, 15_000).length, 2);
  assert.equal(standing(rowsOf(39_000, 39_000), 15_000, 15_000).length, 0, 'not long enough');
  assert.equal(standing(rowsOf(39_000, 38_000), 16_000, 15_000).length, 0, 'one walks');
  assert.equal(standing(rowsOf(39_000, 39_000, [{Id: 'wave-1'}]), 16_000, 15_000).length, 0, 'more will come');
  const spat = (first, last, me = 15_000) => standing(rowsOf(first, last, [], 'spitter'), 16_000, me).map(({Id}) => Id);
  assert.deepEqual(spat(61_000, 60_000), ['zombie-1'], 'the spitter does not wait for the one who walks far away');
  assert.deepEqual(spat(-61_000, -60_000), ['zombie-1'], 'nor for the other side');
  assert.deepEqual(spat(37_000, 36_000), [], 'too close to the place of the shot');
  assert.deepEqual(spat(-31_000, -30_000, -15_000), [], 'too close to the way to it');
});

test('Crossed_SomebodyComesNearTheWay_EndsTheWalk', () => {
  const {crossed} = headless.helpers;
  const row = (...places) => ({Zombies: places.map((X, index) => ({Id: 'zombie-' + index, X}))});
  // The way from -20,000 to -62,000. The first zombie strikes a tower and the second one comes from far away.
  const from = row(-84_000, -79_700);
  assert.equal(crossed(from, row(-84_000, -76_100), -20_000, -62_000), false, 'still far enough from the place');
  assert.equal(crossed(from, row(-84_000, -75_900), -20_000, -62_000), true, 'too close to the place');
  assert.equal(crossed(from, row(-75_900, -79_700), -20_000, -62_000), true, 'the one at the tower walks on');
  assert.equal(crossed(from, row(-84_000, -79_700, -10_000), -20_000, -62_000), true, 'a new one behind the player');
  assert.equal(crossed(row(-70_000), row(-70_000), -20_000, -62_000), false, 'one who stands was there before');
});

test('FlownSpits_ShotCloseBy_ShowsTheFlight', () => {
  const {flownSpits, campaignContent} = headless.helpers;
  const content = campaignContent(repository);
  const flown = (impact, fired = [['a', {Since: 1000, X: 17_910}]]) => flownSpits({spits: new Set(['4']),
    fired: new Map(fired), impacts: new Map([['x', {Id: '5', X: 15_950, At: 1250, Type: 'Spit', ...impact}]])},
  content);
  assert.deepEqual(flown({}), ['4', '5']);
  assert.deepEqual(flown({}, []), ['4'], 'nobody spat');
  assert.deepEqual(flown({At: 900}), ['4'], 'before the shot');
  assert.deepEqual(flown({X: 10_000}), ['4'], 'too far for this time');
  assert.deepEqual(flown({Type: 'Arrow'}), ['4']);
});

test('FlownSpits_SpitWithoutItsOwnShot_Violates', () => {
  const {flownSpits, campaignContent} = headless.helpers;
  const content = campaignContent(repository);
  const spit = (Id, X, At) => ['at ' + Id, {Id, X, At, Type: 'Spit', Kind: 'Defense', TargetId: 'right.wall.1'}];
  const judged = (fired, seen, ...ends) => {
    const impacts = new Map(ends);
    return headless.oneHitPerSpit({spits: flownSpits({spits: new Set(seen), fired: new Map(fired), impacts}, content),
      impacts: [...impacts.values()]});
  };
  const shot = ['a', {Since: 1000, X: 17_910}];
  assert.equal(judged([shot], [], spit('5', 15_950, 1250)), null);
  assert.match(judged([shot], [], spit('5', 15_950, 1250), spit('6', 15_950, 1250)), /^spit 6 ended and never flew$/,
    'two spits of one shot');
  assert.match(judged([shot], ['4'], spit('5', 15_950, 1250), spit('4', 15_950, 1250)), /^spit 5 ended and never flew$/,
    'the seen spit has the shot');
  assert.equal(judged([shot, ['b', {Since: 1000, X: 17_910}]], ['4'], spit('5', 15_950, 1250), spit('4', 15_950, 1250)),
    null, 'two spitters');
});

// The numbers are those of a real run: a spitter spat, hit and died between two records.
test('FlownSpits_SpitterThatDiedInTheGap_HasOneShotOfIt', t => {
  const content = headless.helpers.campaignContent(repository);
  const spitter = content.zombies.archetypes.findIndex(entry => entry.archetypeId === 'spitter');
  const judged = (At, ...ids) => {
    const peer = gamePeer(t);
    peer.record(auditRow({Zombies: []}));
    peer.write(spanRecord(400));
    const span = headless.helpers.combatSpan({nonce: 'n'}, peer, {frame: 1}, content);
    peer.write(spanRecord(599, {Spits: [{Id: 278}], Hostiles: [{Ids: ['zombie-1'], X: [-4300], Bits: [spitter << 3],
      Strikes: [[0, -2315, 685, -36_948]]}]}), spanRecord(999, {Impacts: ids.map(Id => ({Id, X: -41_989, At, Type: 'Spit',
      Kind: 'Survivor', TargetId: 'survivor-02'}))}));
    const told = span.read();
    return headless.oneHitPerSpit({spits: headless.helpers.flownSpits(told, content), impacts: [...told.impacts.values()]});
  };
  assert.equal(judged(824, 279), null);
  assert.match(judged(824, 279, 280), /^spit 280 ended and never flew$/, 'one spitter has one shot in the gap');
  assert.match(judged(650, 279), /^spit 279 ended and never flew$/, 'it could not spit again so early');
});

// The numbers are those of a real run: the spit killed its victim, so the spitter walked on while its strike still ran.
test('FlownSpits_SpitterThatWalksOn_SpatWhereItWasFirstSeen', t => {
  const content = headless.helpers.campaignContent(repository);
  const spitter = content.zombies.archetypes.findIndex(entry => entry.archetypeId === 'spitter');
  const peer = gamePeer(t);
  peer.record(auditRow({Zombies: []}));
  peer.write(spanRecord(444_522));
  const span = headless.helpers.combatSpan({nonce: 'n'}, peer, {frame: 1}, content);
  const Impacts = [{Id: 197, X: -72_475, At: 445_393.586, Type: 'Spit', Kind: 'Survivor', TargetId: 'survivor-24'}];
  peer.write(...[[445_634, -7922], [446_156, -7859], [446_696, -7794]].map(([at, x]) => spanRecord(at, {Impacts,
    Hostiles: [{Ids: ['zombie-30'], X: [x], Bits: [spitter << 3], Strikes: [[0, 444_537, 447_537, -72_225]]}]})));
  const told = span.read();
  assert.equal(headless.oneHitPerSpit({spits: headless.helpers.flownSpits(told, content),
    impacts: [...told.impacts.values()]}), null);
});

// The numbers are those of a real run: a zombie struck a survivor dead and was killed itself between two records.
// Its next blow hurt only after a wind-up of 250 ms.
test('CombatSpan_StrikerThatDiedInTheGap_CanHaveStruckOnceMore', t => {
  const content = headless.helpers.campaignContent(repository);
  const runner = content.zombies.archetypes.findIndex(entry => entry.archetypeId === 'runner');
  const unseen = (Died, {alive = false, strikes = [[0, 491_142, 491_892, null]], fell = -4207, later = []} = {}) => {
    const peer = gamePeer(t);
    peer.record(auditRow({Zombies: [{Id: 'zombie-23', TargetId: 'survivor-24', Items: []}]}));
    peer.write(spanRecord(491_800));
    const span = headless.helpers.combatSpan({nonce: 'n'}, peer, {frame: 1}, content);
    const Hostiles = [{Ids: ['zombie-23'], X: [-4207], Bits: [runner << 3], Strikes: strikes}];
    const person = ([Id, X]) => ({Id, X, Hostile: false});
    peer.write(spanRecord(491_849, {Hostiles, Actors: [['survivor-24', -41_031], ['survivor-20', -39_000],
      ['survivor-16', -30_000]].map(person)}), spanRecord(492_253, {Actors: later.map(person), ...alive ? {Hostiles}
      : {Bodies: Died === null ? [] : [{Ids: ['zombie-23'], X: [fell], Bits: [runner << 3], Died: [Died]}]}}));
    return span.read().unseen;
  };
  assert.deepEqual(unseen(492_209), [{Id: 'zombie-23', From: 492_142, Until: 492_209, Targets: ['survivor-24']}]);
  assert.deepEqual(unseen(492_142), [], 'it could not strike again so early');
  assert.deepEqual(unseen(0, {alive: true}), [], 'the next record of a living zombie shows its strike');
  const [idle] = unseen(492_209, {strikes: []});
  assert.equal(idle.From, 492_099, 'without a strike it could begin one at once');
  const [gone] = unseen(null);
  assert.deepEqual([gone.Until, gone.Targets], [492_253, ['survivor-24']], 'a zombie without a body');
  const [walker] = unseen(492_209, {fell: -4000});
  assert.deepEqual(walker.Targets.toSorted(), ['survivor-20', 'survivor-24'], 'it walked on before it died');
  const [met] = unseen(492_209, {later: [['survivor-16', -41_500]]});
  assert.deepEqual(met.Targets.toSorted(), ['survivor-16', 'survivor-24'], 'somebody came to it');
});

test('NoJump_Teleport_Violates', () => {
  const {noJump} = headless;
  refuses(noJump, sample => { sample.series[1].X = 53_000; }, /moved 3000 in 1000 ms/);
  refuses(noJump, sample => sample.series.pop(), /was seen once/);
});

test('HoldTime_FistsOrClub_CountsTheStrongestBlow', () => {
  const content = headless.helpers.campaignContent(repository);
  const hold = (health, ...items) => headless.holdTime({Archetype: 'shambler', Items: items}, [health], content);
  const near = (actual, expected) => assert(Math.abs(actual - expected) < 2000, actual + ' is not ' + expected);
  near(hold(900), 134_000);
  near(hold(2200), 328_000);
  const club = itemOf(1, 'IT-04', 80);
  assert.equal(hold(900, club), 49 * 900, 'a club breaks the wall much earlier');
  assert.equal(hold(900, {...club, Durability: 0}), hold(900), 'a broken club is no weapon');
});

test('DuskChange_NewZombieItemsOrMode_Violates', () => {
  const {duskChange} = headless;
  refuses(duskChange, sample => { sample.after.Id = 'zombie-2'; }, /became zombie-2/);
  refuses(duskChange, sample => sample.after.Items.push(itemOf(9, 'IT-01', null)), /has other items/);
  refuses(duskChange, sample => { sample.before.Mode = 'Attack'; }, /was in Attack/);
  refuses(duskChange, sample => { sample.after.Mode = 'Retreat'; }, /is in Retreat/);
  refuses(duskChange, sample => { sample.after.DestinationId = 'right.portal.1'; }, /to right.portal.1 after dusk/);
  refuses(duskChange, sample => { sample.after.Health = 64; }, /has health 64/);
  refuses(duskChange, sample => { sample.after.X = -70_000; }, /moved from/);
  refuses(duskChange, sample => { sample.portals = [-78_000]; }, /stood in a portal/);
  refuses(duskChange, sample => { sample.after.Elapsed = 4950; }, /the rows are from/);
});

test('BehindBarrier_OnePlaceBeyond_Violates', () => {
  const {behindBarrier} = headless;
  refuses(behindBarrier, ({rows}) => { rows[4].X = -99_500; }, /stood at -99500, beyond -99000/);
  refuses(behindBarrier, ({rows}) => rows.splice(1), /^nobody came to -99000 at left\.portal\.1$/);
  refuses(behindBarrier, ({rows}) => rows.splice(2, 1), /^nobody jumped at left\.portal\.1$/);
  refuses(behindBarrier, ({rows}) => { rows[2].X = -98_000; }, /^nobody jumped at/, 'a jump somewhere else');
  refuses(behindBarrier, ({rows}) => { rows[3].Movement = 'walk'; }, /^nobody ran against left\.portal\.1$/);
  refuses(behindBarrier, ({rows}) => { rows[3].X = -60_000; }, /^nobody ran against/, 'a run far away');
  refuses(behindBarrier, ({rows}) => rows.pop(), /^nobody ran against/, 'a run that ends before the portal');
  assert.equal(judged(behindBarrier, sample => {
    Object.assign(sample, {portal: 'right.portal.1', portalX: 100_000});
    for (const row of sample.rows) row.X = -row.X;
  }), null, 'the other side');
});

test('RallyCharge_RefusedStashOrTwice_Violates', () => {
  const {rallyCharge} = rules;
  refuses(rallyCharge, ({orders}) => { orders[1].after.carried.solo = 475; }, /\(send, SquadOut\) took 25 from solo/);
  refuses(rallyCharge, ({orders}) => { orders[0].after = {carried: {solo: 500}, stash: 875}; },
    /took 25 from the stash/);
  refuses(rallyCharge, ({orders}) => { orders[0].after.carried.solo = 450; }, /took 50 from solo, not 25/);
  refuses(rallyCharge, ({orders}) => { orders[0].after.carried.solo = 500; }, /took 0 from solo, not 25/);
  refuses(rallyCharge, ({orders}) => { orders[2].after.carried.solo = 525; },
    /\(recall, Accepted\) took -25 from solo/);
  refuses(rallyCharge, ({orders}) => {
    orders[0].before.carried.client = 90;
    orders[0].after.carried.client = 65;
  }, /took 25 from client, not 0/, 'another player never pays');
  refuses(rallyCharge, ({orders}) => orders.splice(1, 1), /no refused order of somebody who had the money/);
});

test('SidesBalanced_UnequalSidesAfterAMark_Violate', () => {
  const {sidesBalanced} = headless;
  const side = (Side, count, State = 'free') => Array.from({length: count}, (_, index) => ({Id: Side + State + index,
    Side, State}));
  const row = (...Warriors) => [{Elapsed: 20_100, Warriors: Warriors.flat()}];
  assert.match(sidesBalanced(row(side('Left', 9), side('Right', 6))), /^9 left and 6 right/);
  assert.equal(sidesBalanced(row(side('Left', 8), side('Right', 7))), null);
  assert.equal(sidesBalanced(row(side('Left', 7), side('Left', 8, 'squad'), side('Right', 7))), null);
  assert.equal(sidesBalanced(row(side('Left', 9, 'combat'), side('Right', 6))), null, 'fighters keep their side');
  assert.match(sidesBalanced(row(side('Left', 8, 'combat'), side('Left', 1), side('Right', 6))), /^9 left/);
});

test('SquadKept_NewMemberOrWrongCount_Violates', () => {
  const {squadKept} = headless;
  refuses(squadKept, rows => { rows[1].Members.push('c'); }, /^c joined assault.left.1 at 2000/);
  refuses(squadKept, rows => { rows[1].Shown = 2; }, /shows 2 of 1 living members/);
  refuses(squadKept, rows => { rows[0].Living.shift(); }, /shows 2 of 1 living members/);
  refuses(squadKept, rows => { rows[0].Home.push('b'); }, /shows 2 of 1 living members/, 'who is back does not count');
});

test('SquadDestroys_LossWithoutTheSquad_Violates', () => {
  const {squadDestroys} = headless;
  const away = person => { person.X = -60_000; };
  refuses(squadDestroys, ({rows}) => rows.forEach(row => away(row.People[0])), /^a loss at 2000 with no member/);
  refuses(squadDestroys, ({rows}) => { rows[1].People[1].X = -98_500; }, /^a loss at 2000 with b in reach/);
  refuses(squadDestroys, ({rows}) => { rows[1].Phase = 'Returning'; }, /turned back at 2000 before the portal fell/);
  refuses(squadDestroys, ({rows}) => rows.forEach(row => { row.Health = 20; row.Phase = 'Out'; }), /lost no health/);
  refuses(squadDestroys, ({rows}) => { rows[2].Health = 1; rows[2].Phase = 'Out'; }, /stands with 1/);
  refuses(squadDestroys, ({rows}) => { rows[2].Phase = 'Out'; }, /did not turn back/);
  refuses(squadDestroys, ({rows}) => { rows[0].Elapsed = 0; rows[1].Elapsed = 9000; away(rows[1].People[0]);
    away(rows[2].People[0]); }, /with no member in reach/, 'who was there long ago hit nothing');
});

test('ThreatsFirst_PortalFirstOrOtherHand_Violates', () => {
  const {threatsFirst} = headless;
  const hurt = (rows, index, health) => rows.slice(index).forEach(row => { row.Zombies[0].Health = health; });
  refuses(threatsFirst, ({rows}) => { rows[1].Health = 2400; rows[2].Health = 2300; },
    /at 2000, the first zombie at 2000/);
  refuses(threatsFirst, ({rows}) => { hurt(rows, 1, 65); }, /no zombie was hit by the squad/);
  refuses(threatsFirst, ({rows}) => { rows.forEach(row => { row.People[1].X = -60_500; }); }, /no zombie was hit/,
    'another warrior could have hit it');
  refuses(threatsFirst, ({rows}) => rows.forEach(row => {
    row.Zombies[0].X = -40_000;
    row.People[0].X = -39_500;
  }), /no zombie was hit/, 'the tower could have hit it');
  refuses(threatsFirst, ({rows}) => { rows[2].Health = 2500; }, /the portal lost no health/);
  assert.equal(judged(threatsFirst, ({rows}) => { rows[1].Zombies = []; rows[2].Zombies = []; }), null,
    'a zombie that dies is hit too');
});

test('ThroughDusk_LateSendOrRecall_Violates', () => {
  const {throughDusk} = headless;
  refuses(throughDusk, ({orders}) => orders.slice(0, 3).forEach(row => { row.Id = null; row.Phase = 'None'; }),
    /squad null is None at 5000/);
  refuses(throughDusk, ({orders}) => { orders[3].Phase = 'Returning'; }, /is Returning at 11000/);
  refuses(throughDusk, ({orders}) => { orders[4].Id = 'assault.left.2'; }, /at 15000/);
  refuses(throughDusk, ({orders}) => orders.splice(0, 2), /no record 5000 ms before nightfall/);
  refuses(throughDusk, ({orders}) => orders.pop(), /no record 5000 ms after nightfall/);
});

test('RallyPlace_TowerOrFallenWall_Violates', () => {
  const {rallyPlace} = headless;
  refuses(rallyPlace, ({rallies}) => { rallies[0].X = -16_000; }, /left.rally is at -16000, not at -20000/);
  refuses(rallyPlace, ({rallies}) => { rallies[0].X = -70_000; }, /not at -20000/, 'a fallen wall counts no more');
  refuses(rallyPlace, ({rallies}) => { rallies[1].X = 16_000; }, /not at 9000/, 'a tower alone moves nothing');
});

test('SquadMakeup_WrongMixOrIdleMember_Violates', () => {
  const {squadMakeup} = headless;
  refuses(squadMakeup, ({members}) => members.pop(), /^7 different members/);
  refuses(squadMakeup, ({members}) => { members[7] = members[0]; }, /^7 different members/);
  refuses(squadMakeup, ({people}) => { people[1].Reach = 16_000; }, /survivor-02 is wounded and has a weapon/);
  refuses(squadMakeup, ({people}) => { people[1].Health = 100; }, /^0 wounded members/);
  refuses(squadMakeup, ({people}) => { people[2].Health = 50; }, /^2 wounded members/);
  refuses(squadMakeup, ({people}) => { people[2].Reach = 1000; }, /survivor-03 is healthy and has no weapon/);
  refuses(squadMakeup, ({people}) => { people[4].Side = 'Left'; }, /survivor-05 belongs to the side Left/);
  refuses(squadMakeup, ({people}) => { people[1].After = 9000; }, /survivor-02 did not leave/);
  refuses(squadMakeup, ({people}) => people.pop(), /survivor-08 is unknown/);
});

test('BorderFallback_LateTowerOrOtherSide_Violates', () => {
  const {borderFallback} = headless;
  refuses(borderFallback, ({rows}) => { rows[0].Border = -rows[0].Border; }, /^the border is at \d+ at 1000/,
    'the border of the other side');
  refuses(borderFallback, ({rows}) => { rows[1].Border = -25_000; }, /the border is at -25000 at 2000/,
    'a record late');
  refuses(borderFallback, ({rows}) => { rows[1].Rally = -20_000; }, /the rally is at -20000 at 2000/);
  refuses(borderFallback, ({rows}) => { rows[2].Posts = [-22_000]; }, /a guard goes to -22000 at 4000/);
  refuses(borderFallback, ({rows}) => { rows[3].Posts = []; }, /nobody guards the last post/);
  refuses(borderFallback, ({rows}) => { rows[2].Warriors.push({Id: 'b', X: -9000}); }, /other warriors at 4000/);
  refuses(borderFallback, ({rows}) => { rows[1].Warriors[0].X = 10_000; }, /a jumped to 10000 at 2000/);
  refuses(borderFallback, ({rows}) => rows.pop(), /the walls were left.wall.1, refuge, not/);
  const tower = (Elapsed, State, more = {}) => ({Elapsed, Border: 12_000, Rally: 9000, Posts: [9000],
    Sites: [{Id: 'right.tower.1', Kind: 'Tower', Side: 'Right', X: 21_000, State}], Warriors: [{Id: 'a', X: 8000}],
    ...more});
  const alone = last => borderFallback({side: 'Right', states: ['refuge', 'refuge with a tower'],
    rows: [tower(1000, 'Frame'), tower(2000, 'Completed'), tower(4000, 'Completed', last)]});
  assert.equal(alone({}), null, 'a tower alone moves nothing');
  assert.match(alone({Border: 21_000}), /the border is at 21000/);
  assert.match(alone({Posts: [18_000]}), /a guard goes to 18000/);
});

test('EngageRange_WrongDistanceOrWalkingArcher_Violates', () => {
  const {engageRange} = headless;
  const melee = ({guards}) => guards[0].trail;
  const archer = ({guards}) => guards[1].trail;
  refuses(engageRange, sample => { melee(sample)[2].Nearest = 15_900; }, /^a answered at 15900, not at 15000/);
  refuses(engageRange, sample => { melee(sample)[1].Nearest = 14_000; }, /^a did not answer at 14000/);
  refuses(engageRange, sample => { archer(sample)[1].Nearest = 16_500; }, /^b answered at 16500, not at 16000/);
  refuses(engageRange, sample => { archer(sample)[0].Nearest = 15_000; }, /^b did not answer at 15000/);
  refuses(engageRange, sample => { archer(sample)[2].X = 9800; }, /the archer b walked from 9000 to 9800/);
  refuses(engageRange, sample => { melee(sample)[1].Activity = 'Hauling'; }, /^a was Hauling before the fight/);
  refuses(engageRange, sample => { melee(sample).pop(); }, /^answered: 0 melee warriors, 1 archers/);
  assert.equal(judged(engageRange, sample => archer(sample).push({Elapsed: 1750, X: 9000, Activity: 'Hauling',
    Nearest: null}, {Elapsed: 2000, X: 12_000, Activity: 'Hauling', Nearest: null})), null,
  'after the fight an archer may walk');
});

test('ReturnOnce_SecondReturnOrBusySide_Violates', () => {
  const {returnOnce} = headless;
  const row = (index, more) => ({rows}) => Object.assign(rows[index], more);
  refuses(returnOnce, ({rows}) => rows.splice(3, 0, {Elapsed: 2500, Order: 'one', State: 'Out', Away: 8}),
    /^one left again at 2500/);
  refuses(returnOnce, ({rows}) => rows.push({Elapsed: 9000, Order: 'one', State: 'Out', Away: 0},
    {Elapsed: 9500, Order: 'one', State: 'Returning', Away: 0}), /^one turned back again at 9500/);
  refuses(returnOnce, row(3, {Order: 'two', State: 'Out'}), /^two left while one was on its way home/);
  refuses(returnOnce, row(3, {Away: 1}), /^one ended with 1 members away/);
  refuses(returnOnce, row(5, {Order: 'two', State: 'Returning'}), /turned back: one,two,three, not one,three|two/);
  refuses(returnOnce, ({returned}) => returned.pop(), /turned back: one,three, not one$/);
});

test('EndedInside_MemberOutsideOrOpenOrder_Violates', () => {
  const {endedInside} = headless;
  const row = (index, more) => ({rows}) => Object.assign(rows[index], more);
  refuses(endedInside, row(2, {Away: 1}), /^one had 1 members away at 2000/);
  refuses(endedInside, row(2, {State: 'Returning'}), /^one was Returning at 2000/);
  refuses(endedInside, ({rows}) => rows.pop(), /^one has not ended/);
  refuses(endedInside, row(3, {Away: 1}), /^one ended with 1 members away/);
  refuses(endedInside, row(3, {Elapsed: 3090}), /^one ended at 3090, after the recall at 3000/);
  refuses(endedInside, row(3, {Order: 'two', State: 'Out'}), /^one has not ended/);
  refuses(endedInside, sample => { sample.order = 'two'; }, /^two was never seen/);
});

test('OutcomeOnce_ChangedOrDoubleEnd_Violates', () => {
  const {outcomeOnce} = headless;
  refuses(outcomeOnce, ({rows}) => { rows[2].Victory.Day = 2; }, /^Victory changed from 900, day 1, to 900, day 2/);
  refuses(outcomeOnce, ({rows}) => { rows[2].Victory.At = 1500; }, /^Victory changed from 900/, 'a second victory');
  refuses(outcomeOnce, ({rows}) => { rows[2].Defeat.At = 900; }, /^both ends came at 900/);
  refuses(outcomeOnce, ({rows}) => { rows[2].Defeat.At = 800; }, /^the victory at 900 came after the defeat at 800$/);
  refuses(outcomeOnce, ({rows}) => { rows[1].Victory.Day = null; }, /^Victory at 900 on day null/);
  refuses(outcomeOnce, ({cues}) => cues.pop(), /do not fit the end Defeat/);
  refuses(outcomeOnce, ({cues}) => cues.push('11:Campaign:outcome.victory'), /do not fit the end Victory/);
  refuses(outcomeOnce, ({rows}) => rows.splice(0, 3, {Elapsed: 5, Victory: {At: null, Day: null},
    Defeat: {At: null, Day: null}}), /do not fit the end Victory/);
});

test('Frozen_MovingWorldOrFewRecords_Violates', () => {
  const {frozen} = headless;
  const last = ({rows}) => rows.at(-1);
  refuses(frozen, sample => { last(sample).Bodies[0].X = 721; }, /^zombie-1 changed to 721/);
  refuses(frozen, sample => { last(sample).Bodies[0].Health = 64; }, /with health 64$/);
  refuses(frozen, ({facts}) => { facts[1].Health['zombie-1'] = 64; },
    /^zombie-1 has health 64 at 2000, and 65 at the defeat$/);
  refuses(frozen, ({facts}) => { facts[1].Health['zombie-2'] = 65; }, /^zombie-2 has health 65 .*undefined at the defeat$/);
  refuses(frozen, ({facts}) => { facts[1].Health = {}; }, /^zombie-1 has health undefined at 2000/);
  refuses(frozen, sample => { last(sample).Elapsed = 2007; }, /^host time went on from 2000 to 2007/);
  refuses(frozen, sample => { last(sample).Money = 6; }, /^the money went from 5 to 6/);
  refuses(frozen, sample => { last(sample).Bodies[0].Id = 'zombie-2'; }, /^somebody came or went/);
  refuses(frozen, ({rows}) => rows.pop(), /^19 records after the end/);
  refuses(frozen, sample => { sample.from = 0; }, /^host time went on from 1000/, 'the end is one record later');
});

test('OnlyDismissed_OtherChange_Violates', () => {
  const {onlyDismissed} = headless;
  refuses(onlyDismissed, ({after}) => { after.X = 3021; }, /^X changed from 3000 to 3021/);
  refuses(onlyDismissed, ({after}) => { after.Dismissed = false; }, /^the card is still open/);
  refuses(onlyDismissed, ({before}) => { before.Dismissed = true; }, /^the card was closed before/);
  refuses(onlyDismissed, ({after}) => { after.Money = 25; }, /^Money changed/);
  refuses(onlyDismissed, ({after}) => { after.VictoryAt = 1100; }, /^VictoryAt changed/);
  refuses(onlyDismissed, ({after}) => { after.Items[0].Quantity = 1; }, /^the items changed/);
  refuses(onlyDismissed, ({after}) => { after.Elapsed = 900; }, /^host time went back/);
});

test('ClearForMain_Places_FollowTheFlight', () => {
  const {clearForMain} = headless.helpers;
  const clear = (...places) => clearForMain({survivors: {Brief: {Elapsed: 1}, World: {Elapsed: 1,
    Actors: places.map((X, index) => ({Id: 'survivor-0' + (index + 1), X, Hostile: false})), People: [],
    Hostiles: []}}});
  assert.equal(clear(3000, -3000, -4000), true, 'people at the fire and behind the building are safe');
  assert.equal(clear(3000, -2400), false, 'the arrow is low before the building');
  assert.equal(clear(0), false);
  assert.equal(clear(-39_000), false, 'the arrow is low at the bow');
  assert.equal(clear(-20_000), true);
});

test('Revealed_WrongReachOrShrunkGround_Violates', () => {
  const {revealed} = headless;
  refuses(revealed, ({rows}) => { rows[1].Spans[1] = rows[2].Spans[1] = 48_000; },
    /to 48000, not from -32000 to 47000/);
  refuses(revealed, ({rows}) => { rows[2].Spans[1] = 44_000; }, /^the ground -32000 to 47000 shrank at 3000/);
  refuses(revealed, ({rows}) => { rows[0].Spans[0] = -33_000; }, /shrank at 2000/);
  refuses(revealed, ({rows}) => { rows[1].People[1].X = 24_000; }, /not from -32000 to 48000/);
  refuses(revealed, ({rows}) => { rows[1].Spans.push(60_000); }, /^an open span at 2000/);
  refuses(revealed, ({rows}) => { for (const row of rows) row.Spans.splice(1, 0, -1000, 1000); },
    /^the ground has a hole from -1000 to 1000 at 1000$/);
  refuses(revealed, ({rows}) => { rows[0].Spans.splice(1, 0, -1000, 1000); }, /from -1000 to 1000 at 1000$/,
    'a hole that somebody walks over later');
  assert.equal(judged(revealed, sample => { sample.edges[1] = 46_000; sample.rows[1].Spans[1] = 46_000;
    sample.rows[2].Spans[1] = 46_000; }), null, 'the map ends the ground');
});

test('HiddenPlace_UnknownPlace_Violates', () => {
  const {hiddenPlace} = headless.rules;
  const one = change => ({frames}) => change(frames[7]);
  refuses(hiddenPlace, one(({markers}) => markers.push({Kind: 'portal', Id: 'left.portal.3', X: -280_000})),
    /^solo record 8 marks portal left.portal.3 at -280000/);
  for (const Member of ['Portals', 'Hostiles', 'Bodies', 'Corpses', 'Loot', 'Arrows', 'Spits', 'Impacts', 'Actors']) {
    refuses(hiddenPlace, one(({places}) => places.push({Member, Id: 'other', X: 101_001})),
      new RegExp('^solo record 8 has other of ' + Member + ' at 101001$'));
  }
  refuses(hiddenPlace, one(({strange}) => strange.push('World.Traps')), /^solo record 8 has the undecided member World\.Traps/);
  refuses(hiddenPlace, one(({map}) => { map[1] = 190_000; }), /^solo record 8 shows ground up to 190000 on the map$/);
  refuses(hiddenPlace, one(({named}) => named.push('run.corpse.4')), /^solo record 8 names run\.corpse\.4, which has no row/);
  refuses(hiddenPlace, one(({heard}) => heard.push('zombie-000009')), /^solo record 8 names zombie-000009, which has no/);
  const seen = ({frames}, from, role) => {
    frames[from].shown.push('zombie-000009');
    Object.assign(frames[7], {role, heard: ['zombie-000009']});
  };
  assert.equal(judged(hiddenPlace, sample => seen(sample, 3, 'solo')), null, 'a zombie that he saw before');
  refuses(hiddenPlace, sample => seen(sample, 9, 'solo'), /names zombie-000009/, 'he sees it only later');
  refuses(hiddenPlace, sample => seen(sample, 3, 'guest-1'), /names zombie-000009/, 'another player saw it');
  const listed = (revision, from) => ({frames}) => {
    frames[7].early.push({Id: 'run.corpse.4', Revision: revision});
    frames.slice(from).forEach(({shown}) => shown.push('run.corpse.4'));
  };
  assert.equal(judged(hiddenPlace, listed(8, 8)), null, 'the row comes with the next world');
  refuses(hiddenPlace, listed(8, 9), /^solo record 8 names run\.corpse\.4, which has no row/, 'the row comes a world too late');
  refuses(hiddenPlace, listed(8, 201), /names run\.corpse\.4/, 'the row never comes');
  refuses(hiddenPlace, listed(900, 8), /names run\.corpse\.4/, 'no world of that revision comes');
  refuses(hiddenPlace, one(({texts}) => texts.push('7:Campaign:left.portal.3')), /names left.portal.3/);
  refuses(hiddenPlace, one(({texts}) => texts.push('Next: Portal 3 (left)')), /names left.portal.3/);
  refuses(hiddenPlace, one(frame => { frame.explored = [-32_000, 99_000]; }), /marks portal right.portal.1/);
  refuses(hiddenPlace, ({frames}) => frames.pop(), /^200 records are not enough/);
  refuses(hiddenPlace, ({frames}) => frames.forEach(frame => { frame.explored = [-320_000, 320_000]; }),
    /^every portal is known/);
});

test('NextRoles_NewWarriors_EvenOutEachSide', () => {
  const [melee, archer] = ['melee-warrior', 'warrior-archer'];
  const roles = [['a', 'Left', melee], ['b', 'Left', melee], ['c', 'Left', archer], ['d', 'Right', melee],
    ['e', 'Right', archer], ['f', 'Right', archer]];
  const view = {world: {People: roles.map(([Id, , Role]) => ({Id, Role}))}};
  const warriors = roles.map(([SurvivorId, Side]) => ({SurvivorId, Side}));
  assert.deepEqual(headless.helpers.nextRoles(view, warriors, 4), [archer, melee, melee, melee]);
});

test('ReachWith_HandsAndGear_GiveTheLongestReach', () => {
  const content = headless.helpers.campaignContent(repository);
  const reach = (...ids) => headless.helpers.reachWith(ids.map(DefinitionId => ({DefinitionId})), content);
  assert.deepEqual([reach(), reach('IT-04'), reach('IT-03', 'IT-06'), reach('IT-07', 'IT-02'), reach('IT-07')],
    [1000, 1400, 1600, 16_000, 1000]);
});

test('CampaignShot_Distances_AimAboveTheTarget', () => {
  const {combat} = headless.helpers.campaignContent(repository);
  const {speedUnitsPerSecond: speed, gravityUnitsPerSecondSquared: gravity} = combat.projectiles
    .find(entry => entry.projectileId === 'arrow');
  // The height of an arrow above the target, flown in small steps towards the pointer.
  const flown = (distance, pointer) => {
    const length = Math.hypot(distance, pointer - 1.6);
    let [x, y, up] = [0, 1.6, speed * (pointer - 1.6) / length];
    for (const step = 1e-4; x < distance; x += speed * distance / length * step) {
      y += up * step;
      up -= gravity * step;
    }
    return y;
  };
  let last = 0;
  for (const distance of [5, 12, 20, 30]) {
    const pointer = headless.aimHeight(distance, 0.9, combat);
    assert(Math.abs(flown(distance, pointer) - 0.9) < 0.02, distance + ' u: ' + flown(distance, pointer));
    assert(pointer > 0.9 && pointer > last, 'the pointer rises above the target');
    last = pointer;
  }
  for (const distance of [5, 12]) assert(flown(distance, 1.6) > 0.2, 'a level pointer hits a body at ' + distance);
  assert.throws(() => headless.aimHeight(80, 0.9, combat), /CAMPAIGN_SHOT 80 u is out of range/);
});

for (const [name, driver] of [['Headless', headless], ['Lan', lan]]) {
  test('Campaign' + name + '_Budget_SumsSelectedCaseAllowances', () => budgetOf(driver));
}

function budgetOf(driver) {
  const {budgetMs, caseAllowanceMs: allowances, sessionAllowanceMs, resetAllowanceMs} = driver;
  const ids = Object.keys(driver.cases);
  assert.deepEqual(Object.keys(allowances), ids);
  for (const id of ids) assert(allowances[id] >= 60_000 && allowances[id] % 10_000 === 0, id);
  const whole = ids.reduce((total, id) => total + allowances[id] + resetAllowanceMs, sessionAllowanceMs);
  assert.equal(budgetMs(ids), whole);
  assert.equal(budgetMs(ids.slice(0, 1)), sessionAllowanceMs + allowances[ids[0]] + resetAllowanceMs);
  assert(whole < maximumBudgetMs, 'the group stays below the cap of 60 minutes');
  assert.throws(() => budgetMs([]), /HEADLESS_BUDGET_SELECTION/);
  assert.throws(() => budgetMs(['campaign.headless.unknown']), /HEADLESS_BUDGET_CASE/);
  const page = fs.readFileSync(path.join(repository,
    '.planning/phases/08-zombie-campaign-and-outcomes/08-SCENARIOS.md'), 'utf8');
  for (const id of ids) {
    const row = page.split('\n').find(line => line.startsWith('| `' + id + '` |'));
    const [slowest, allowance] = row?.match(/\d+(?:\.\d+)?(?= s\b)/g)?.map(Number) ?? [];
    assert.equal(allowance * 1000, allowances[id], id + ' names its allowance');
    assert(allowances[id] >= slowest * 1000 * 1.4, id + ' has room above ' + slowest + ' s');
  }
  const sum = (whole / 1000).toLocaleString('en-US') + ' s';
  assert(page.includes('allowances, so ' + sum + '.'), 'the page names the sum ' + sum);
}

// ---------------------------------------------------------------------------------------------------------------
// The LAN driver of the campaign.

// A record of a guest with a public world, own views and the block of the campaign.
const guestRecord = change => {
  const row = {survivors: {Brief: {Elapsed: 5, Survivor: {Id: 'survivor-02', X: 0}, People: 4, Zombies: 1, Bodies: 0},
    World: {Elapsed: 5, Actors: [{Id: 'survivor-02', X: 0, Hostile: false}], Hostiles: [{Id: 'live', Ids: ['zombie-1']}],
      Portals: [{Id: 'right.portal.1', X: 100_000, Health: 2500, Maximum: 2500}], Sites: [{Id: 'main', Health: 600}]},
    Views: {own: {Rows: [{Id: 'item-1', Quantity: 1, Stamp: 3}]}}}, campaign: {Map: {Explored: [], Markers: []}}};
  change?.(row);
  return row;
};

test('LanFacts_HiddenWord_NamesRoleAndWord', () => {
  const audit = {...auditRow({Secret: 'A4711', RuntimeContract: 8, PortalHits: [], StashFunds: 0,
    Waves: [{Id: 'wave.a', ReadyAt: 1, TriggeredAt: 1, Released: 0, Inputs: {Stage: 1}}],
    Zombies: [{Id: 'zombie-1', Archetype: 'brute', Health: 65, Items: [{Definition: 'IT-01'}]}],
    Portals: [{Id: 'right.portal.1', LastDefenseAt: 5}]})};
  const names = lan.helpers.hiddenNames([audit]);
  const check = (change, secrets) => lan.helpers.hiddenFacts('guest-2', guestRecord(change), names, secrets);
  assert.doesNotThrow(() => check(undefined, ['A4711', 'wave.']));
  assert.doesNotThrow(() => check(row => { row.survivors.World = null; }));
  assert.doesNotThrow(() => lan.helpers.hiddenFacts('guest-2', {survivors: null, campaign: null}, names), 'the menu');
  const places = {World: row => row.survivors.World, 'World.Hostiles[]': row => row.survivors.World.Hostiles[0],
    Brief: row => row.survivors.Brief, 'survivors.Views.own': row => row.survivors.Views.own,
    'survivors.Views.own.Rows[]': row => row.survivors.Views.own.Rows[0], hud: row => (row.hud = {}),
    campaign: row => row.campaign, 'campaign.Map': row => row.campaign.Map};
  for (const word of ['Secret', 'Waves', 'ReadyAt', 'TriggeredAt', 'Released', 'LastDefenseAt', 'NextTrigger', 'Zombies',
    'Archetype', 'Items', 'Inputs', 'StashFunds']) {
    for (const [name, place] of Object.entries(places)) {
      if (name + '.' + word === 'Brief.Zombies') continue;
      assert.throws(() => check(row => { place(row)[word] = 1; }),
        {message: 'CAMPAIGN_LEAK guest-2 ' + name + '.' + word}, name + ' ' + word);
    }
  }
  // Here a new member needs a decision, whatever its name.
  for (const word of ['Stamp', 'StashMoney', 'Health', 'Quick', 'Plan']) {
    for (const name of ['World.Hostiles[]', 'Brief', 'campaign']) {
      assert.throws(() => check(row => { places[name](row)[word] = 1; }),
        {message: 'CAMPAIGN_LEAK guest-2 ' + name + '.' + word});
    }
  }
  assert.throws(() => check(row => { row.survivors.World = null; row.campaign.Rally = {Waves: 1}; }),
    {message: 'CAMPAIGN_LEAK guest-2 campaign.Rally.Waves'}, 'a short record is searched too');
  assert.throws(() => lan.helpers.hiddenNames([]), /^Error: CAMPAIGN_SECRETS the audit has no Secret$/);
  assert(lan.helpers.hiddenNames([auditRow({Secret: 'A1'})]).has('ReadyAt'), 'a run without a wave');
  assert.throws(() => lan.helpers.hiddenNames([{...audit, Waves: undefined}].map(row =>
    JSON.parse(JSON.stringify(row)))), /^Error: CAMPAIGN_SECRETS the audit has no Waves$/);
  assert.throws(() => check(row => { row.hud = {text: 'wave.regular.2'}; }, ['wave.']),
    {message: 'CAMPAIGN_LEAK guest-2 wave.'});
});

test('LanStart_SecondKitOrMorePeople_Rejected', () => {
  const {sameStart: {judge}} = lan.judges;
  refuses(judge, sample => { sample.four.kit['IT-01'] = 4000; }, /^4 players have 4000 of IT-01, not 2000$/);
  refuses(judge, sample => { sample.four.kit['IT-99'] = 1; }, /^4 players have 1 of IT-99, not undefined$/);
  refuses(judge, sample => { sample.four.survivors.push('survivor-05'); }, /^4 players begin with 5 survivors$/);
  refuses(judge, sample => { sample.four.controlled[3] = 'survivor-01'; }, /^4 players control /);
  refuses(judge, sample => { sample.four.main.Tier = 2; }, /^4 players have main tier 2/);
  refuses(judge, sample => { sample.four.sites[0].State = 'Completed'; }, /^4 players begin with left\.wall\.1 Completed$/);
  refuses(judge, sample => { sample.four.portals[0].Health = 2499; }, /^4 players begin with left\.portal\.1 at 2499$/);
  refuses(judge, sample => { sample.one.survivors[3] = 'survivor-09'; }, /^the survivors of both runs differ$/);
});

test('LanWaves_OtherSecretOrStrength_Rejected', () => {
  const {sameWaves: {judge}} = lan.judges;
  refuses(judge, ({runs}) => { runs[1].secret = 'A8'; }, /^the runs have two secrets$/);
  refuses(judge, ({runs}) => { runs[1].players = 1; }, /^the runs have 1 and 1 players$/);
  refuses(judge, ({runs}) => { runs[1].waves[0].Count = 8; }, /^4 players have other waves than 1 with the same secret$/);
  refuses(judge, ({runs}) => { runs[1].waves[0].Weights[0] = 70; }, /^4 players have other waves/);
});

test('LanTogether_EarlyLateOrLeftOut_Rejected', () => {
  const {together: {judge}} = lan.judges;
  const guest = rows => sample => {
    sample.peers[1].rows = rows.map(([Elapsed, Shown]) => ({Elapsed, Shown}));
  };
  refuses(judge, guest([[990, false], [1050, false]]), /^guest-1 never changes$/);
  refuses(judge, guest([[990, false], [1050, true], [1100, false]]), /^guest-1 changes back at 1100$/);
  refuses(judge, guest([[980, false], [990, true]]), /^guest-1 changes at 990, before the host at 1016$/);
  refuses(judge, guest([[990, false], [1050, false], [1100, false], [1150, true]]), /^guest-1 changes at 1150, the host/);
  refuses(judge, guest([[1050, true]]), /^guest-1 has no record before the change$/);
  // The first world with the change may be drawn one record later, and one world may pass before the change shows.
  assert.equal(judged(judge, guest([[990, false], [1050, false], [1050, true]])), null);
  assert.equal(judged(judge, guest([[990, false], [1050, false], [1100, true]])), null);
  // A lost run stands still, so the host changes without a step of time.
  assert.equal(judge({peers: ['host', 'guest-1'].map(role => ({role, rows: [{Elapsed: 500, Shown: false},
    {Elapsed: 500, Shown: true}]}))}), null);
});

test('LanTakeOver_NinthMemberOrTakenOne_Rejected', () => {
  const {takenOver: {judge}} = lan.judges;
  refuses(judge, ({rows}) => { rows[1].Members.push('survivor-12'); }, /^survivor-12 came into the squad at 1500$/);
  refuses(judge, ({rows}) => { rows[0].Members.push('survivor-04'); }, /^the order still names survivor-04 at 1000$/);
  refuses(judge, ({rows}) => { rows[1].Members.pop(); }, /^the squad is .* at 1500$/);
  refuses(judge, ({kept}) => { kept[2].After = []; }, /^sample\.kept\[2\]\.After is empty$/);
  refuses(judge, ({kept}) => kept.pop(), /^the things of survivor-05,/);
  refuses(judge, ({kept}) => { kept[2].After = ['IT-07 13']; }, /^survivor-07 had IT-07 12 and has IT-07 13$/);
  refuses(judge, sample => { sample.taken = 'survivor-01'; }, /^the squad was /);
});

test('LanRace_TwoSends_OneSquadOut', () => {
  const {judgeRace} = require('./camp-headless-lan.cjs').helpers;
  const race = {name: 'one rally', win: ['Accepted'], lose: ['SquadOut'], price: 25};
  const outcomes = [{role: 'guest-1', status: 'SquadOut'}, {role: 'guest-2', status: 'Accepted'}];
  const before = {host: 215, 'guest-1': 500, 'guest-2': 500};
  assert.equal(judgeRace(race, outcomes, before, {...before, 'guest-2': 475}).winner, 'guest-2');
  assert.throws(() => judgeRace(race, outcomes, before, {...before, 'guest-1': 475, 'guest-2': 475}),
    /CAMP_RACE one rally loser guest-1 charged 25/);
});

test('PostBehind_Shooter_KeepsOutOfItsReach', () => {
  const {postBehind} = headless.helpers;
  const zombie = (X, Archetype, Items = []) => ({X, Archetype, Items});
  const armed = quantity => [{Definition: 'IT-07', Quantity: 1}, {Definition: 'IT-02', Quantity: quantity}];
  assert.equal(postBehind({Zombies: []}), 22_000);
  assert.equal(postBehind({Zombies: [zombie(-9000, 'shambler'), zombie(39_000, 'shambler')]}), 22_000);
  assert.equal(postBehind({Zombies: [zombie(36_000, 'shambler')]}), 19_000);
  assert.equal(postBehind({Zombies: [zombie(36_000, 'shambler'), zombie(39_000, 'archer', armed(5))]}), 13_000);
  assert.equal(postBehind({Zombies: [zombie(39_000, 'archer', armed(0))]}), 22_000, 'an empty bow reaches nobody');
  assert.equal(postBehind({Zombies: [zombie(39_000, 'spitter')]}), 13_000);
  assert.equal(postBehind({Zombies: [zombie(12_000, 'archer', armed(5))]}), 4000);
});

test('PlaceRow_RoundedZombie_IsMeantInside', () => {
  const {meantPlace} = records;
  const ground = [-101_087, 101_176];
  assert.equal(meantPlace(101_170, ground), 101_170);
  assert.equal(meantPlace(101_180, ground), 101_175);
  assert.equal(meantPlace(-101_090, ground), -101_085);
  assert.equal(meantPlace(101_190, ground), 101_190, 'more than half a step outside stays outside');
  assert.equal(meantPlace(-101_100, ground), -101_100);
});

const spanRecord = (Elapsed, world = {}, more = {}) => ({provenance: 'read-only-state-observation', campaign: {Effect: {},
  Map: {}, Outcome: {}}, survivors: {Brief: {Elapsed, Zombies: 0, Survivor: {Id: 'survivor-01', X: 0}}, World: {Elapsed,
  CampLeft: -12_000, CampRight: 12_000, ...Object.fromEntries(['Actors', 'Hostiles', 'Corpses', 'Bodies', 'Defenses', 'Sites', 'Plants',
    'People', 'CampEvents', 'Spits', 'Impacts'].map(name => [name, []])), ...world}}, ...more});
const crowd = (X, Strikes = []) => [{Ids: X.map((_, index) => 'zombie-' + (index + 1)), X: X.map(x => x / 10),
  Bits: X.map(() => 0), Strikes}];

test('CombatSpan_TwoVictimsAndACrowd_AreBothTold', t => {
  const peer = gamePeer(t);
  const content = headless.helpers.campaignContent(repository);
  peer.record(auditRow({Zombies: [1, 2, 3, 4].map(index => ({Id: 'zombie-' + index, TargetId: 'survivor-01', Items: []}))}));
  peer.write(spanRecord(100));
  const span = headless.helpers.combatSpan({nonce: 'n'}, peer, {frame: 1}, content);
  const hit = TargetId => ({Id: 5, X: 0, At: 110, Type: 'Spit', Kind: 'Survivor', TargetId});
  const Strikes = [0, 1, 2].map(index => [index, 110, 900, null]);
  peer.write(spanRecord(120, {Actors: [{Id: 'survivor-01', X: 0, Hostile: false}], Impacts: [hit('survivor-01'),
    hit('survivor-02')], Hostiles: crowd([500, 600, -700, 800, 5000], Strikes)}));
  const told = span.read();
  assert.equal(told.impacts.size, 2, 'one spit in one moment at two people');
  assert.match(headless.oneHitPerSpit({spits: ['5'], impacts: [...told.impacts.values()]}), /^spit 5 ended twice/);
  assert.deepEqual(told.contacts.map(({around, strikes}) => [around['survivor-01'], strikes.length]),
    [[[1, 2, 3, 4].map(index => 'zombie-' + index), 3]]);
  assert.match(headless.contactLimits({needs: 'survivor', rows: told.contacts}), /^no zombie had to wait .* only 0$/);
});

// The public row shows a knife's blow until 400 ms after its landing, longer than its interval lasts. The numbers are
// those of a real run: the place of the second zombie was free at 68,245, and the fourth one took it.
test('CombatSpan_BlowThatOnlyStillShows_KeepsNoPlace', t => {
  const content = headless.helpers.campaignContent(repository);
  const blows = [[67_241, 68_441, 68_441], [67_745, 68_595, 68_245], [67_483, 68_683, 68_683], [68_305, 69_205, 69_205]];
  const judged = (now, change = {}) => {
    const {ready = index => blows[index][2], target = () => 'survivor-06', told = 4, more = {}} = change;
    const peer = gamePeer(t);
    const Strike = index => index < told ? {At: blows[index][0], TargetId: target(index), ReadyAt: ready(index)} : null;
    peer.record(auditRow({Zombies: blows.map((_, index) => ({Id: 'zombie-' + (index + 1), TargetId: 'survivor-06',
      Items: [], Strike: Strike(index)}))}));
    peer.write(spanRecord(67_000));
    const span = headless.helpers.combatSpan({nonce: 'n'}, peer, {frame: 1}, content);
    const [chunk] = crowd([500, -600, 700, -800, 900],
      blows.map(([since, until], index) => [index, since, until, null]));
    peer.write(spanRecord(now, {Actors: ['survivor-06', 'survivor-07'].map(Id => ({Id, X: 0, Hostile: false})),
      Hostiles: [{...chunk, WindUps: blows.map(([since], index) => [index, since, since + 450]), ...more}]}));
    const {contacts, strikes} = span.read();
    return {contacts, strikes, found: headless.contactLimits({needs: 'survivor', rows: contacts})};
  };
  const free = judged(68_312);
  assert.match(free.found, /^no zombie had to wait/);
  assert.deepEqual(free.contacts[0].strikes.map(({Id}) => Id), ['zombie-1', 'zombie-3', 'zombie-4']);
  assert.deepEqual([...free.strikes.values()].map(({Targets, Lands}) => [Targets, Lands]), blows.map(([since]) =>
    [['survivor-06'], since + 450]), 'the audit names the target');
  const many = /^4 strikes at 68312, and zombie-4 is one too many at survivor-06$/;
  assert.match(judged(68_312, {ready: index => index === 1 ? 68_313 : blows[index][2]}).found, many,
    'an interval that still runs');
  assert.match(judged(68_312, {more: {WindUps: blows.map(([since], index) => [index, since,
    index === 1 ? 68_400 : since + 450])}}).found, many, 'a blow in the air after its interval');
  const unknown = judged(68_312, {told: 0}).contacts[0].strikes;
  assert.deepEqual(unknown.map(({Targets}) => Targets.length), [2, 2, 2, 2], 'without the audit each strike counts');
  assert.match(judged(68_312, {target: index => index === 0 ? 'survivor-07' : 'survivor-06',
    ready: () => 69_000}).found, /^no zombie had to wait/, 'one of them strikes the other person');
  // The fifth one waits at the full target, but not while it staggers or lies.
  const waits = more => judged(68_312, {more}).contacts[0].around['survivor-06'].includes('zombie-5');
  assert.equal(waits({}), true);
  assert.equal(waits({Hits: [[4, 68_300, 2, 0, 1]]}), true, 'a hit that does not shake it');
  assert.equal(waits({Hits: [[4, 68_300, 2 | 32, 4, 1]]}), false, 'it staggers');
  assert.equal(waits({Hits: [[4, 67_500, 2 | 32, 4, 1]]}), true, 'the stagger is over');
  assert.equal(waits({Falls: [[4, 68_000, 69_400, 1]]}), false, 'it lies');
});

// A brute with a knife begins at 1000 and lands at 1700, but the interval of the knife ends at 1500. So its row is gone
// at the next record, whether the blow landed or was cancelled. Only the audit and the hits of the zombie tell it.
const knifeBlow = {At: 1000, TargetId: 'right.wall.1', ReadyAt: 1500, LandsAt: 1700, LandedAt: null};
const cancelledBlow = {...knifeBlow, LandsAt: null};
const landedBlow = {...cancelledBlow, LandedAt: 1700};
const bruteOf = (Elapsed, Strike, more = {}) => auditRow({Elapsed, Zombies: [{Id: 'zombie-1', Archetype: 'brute',
  TargetId: 'right.wall.1', Items: [itemOf(1, 'IT-03', 50)], Hits: 0, Strike, ...more}]});

// What the readers of a fight tell about this blow. `audits` are the audit rows that come after the first record of it,
// `air` is what this record has beside the blow, and `later` is what the next record shows, at 1750.
function blowFate(t, {audits, air = {}, later = {}, first = knifeBlow}) {
  const content = headless.helpers.campaignContent(repository);
  const wall = 'right.wall.1';
  const near = headless.helpers.boxOf(content, wall).right + 500;
  const peer = gamePeer(t);
  peer.record(bruteOf(1010, first));
  peer.write(spanRecord(900));
  const spans = ['combatSpan', 'chronicle'].map(name => headless.helpers[name]({nonce: 'n'}, peer, {frame: 1}, content));
  const world = (Health, hostile) => ({Sites: [{Id: wall, Health}], Defenses: [{Id: wall, Living: true}],
    Hostiles: hostile ? [{...crowd([near])[0], Bits: [2 << 3], ...hostile}] : []});
  peer.write(spanRecord(1400, world(250, {Strikes: [[0, 1000, 2100, null]], WindUps: [[0, 1000, 1700]], ...air})));
  spans[0].read();
  spans[1].harm();
  peer.write(spanRecord(1750, {...world(240, later.dead ? null : later), ...later.dead && {Bodies: [{Ids: ['zombie-1'],
    X: [near / 10], Bits: [2 << 3], Died: [later.dead]}]}}));
  spans[0].read();
  spans[1].harm();
  peer.record(...audits);
  const told = spans[0].read();
  const zombies = new Map(bruteOf(0, null).Zombies.map(zombie => [zombie.Id, zombie]));
  return {hurt: headless.helpers.hitsOn(content, told, zombies, wall, 1400, 1750) > 0,
    lands: told.strikes.get('zombie-1 1000').Lands, named: spans[1].harm()[0].By};
}
const landed = {hurt: true, lands: 1700, named: ['zombie-1']};
const cancelled = {hurt: false, lands: null, named: []};

test('Blow_LivingZombieWasStaggered_ExplainsNothing', t => {
  assert.deepEqual(blowFate(t, {audits: [bruteOf(1750, cancelledBlow, {Hits: 1})]}), cancelled);
  assert.deepEqual(blowFate(t, {audits: [bruteOf(1750, landedBlow)]}), landed);
  // The next blow began after the cancel. It began before the landing of the first one, so that one cannot have landed.
  const next = {...knifeBlow, At: 1690, ReadyAt: 2190, LandsAt: 2390};
  assert.deepEqual(blowFate(t, {audits: [bruteOf(1750, next, {Hits: 1})]}), cancelled);
  assert.deepEqual(blowFate(t, {audits: [bruteOf(1750, {...next, At: 1700})]}), landed);
  const shot = {Strikes: [[0, 1650, 2850, 30_000]]};
  assert.deepEqual(blowFate(t, {audits: [bruteOf(1750, null)], later: shot}), cancelled, 'a shot before the landing');
});

test('Blow_AuditIsBehind_IsToldByTheRecordsUntilThen', t => {
  assert.deepEqual(blowFate(t, {audits: []}), landed, 'the planned landing, until the audit tells more');
  assert.deepEqual(blowFate(t, {audits: [], first: null}), landed, 'a blow that no audit row knows');
  const shaken = (at, look) => ({Hits: [[0, at, look, 4, 1]]});
  assert.deepEqual(blowFate(t, {audits: [], later: shaken(1600, 2 | 32)}), cancelled, 'it staggered in the air');
  assert.deepEqual(blowFate(t, {audits: [], air: shaken(1000, 2 | 64)}), cancelled, 'it fell as the blow began');
  assert.deepEqual(blowFate(t, {audits: [], later: shaken(1600, 2)}), landed, 'a hit that did not shake it');
  for (const at of [990, 1710]) assert.deepEqual(blowFate(t, {audits: [], later: shaken(at, 2 | 32)}), landed, String(at));
  // An older audit row that comes late cannot bring a cancelled blow back.
  assert.deepEqual(blowFate(t, {audits: [bruteOf(1500, knifeBlow)], later: shaken(1600, 2 | 32)}), cancelled);
});

test('Blow_ZombieKilledInItsWindUp_ExplainsNothing', t => {
  assert.deepEqual(blowFate(t, {audits: [auditRow({Elapsed: 1750})], later: {dead: 1690}}), cancelled);
  assert.deepEqual(blowFate(t, {audits: [auditRow({Elapsed: 1750})], later: {dead: 1710}}), landed);
  assert.deepEqual(blowFate(t, {audits: [bruteOf(1600, cancelledBlow, {Hits: 1})], later: {dead: 1710}}), cancelled,
    'it staggered and died after the planned landing');
});

test('CombatSpan_StrikerThatDied_LandsOnlyBefore', t => {
  const content = headless.helpers.campaignContent(repository);
  const lands = Died => {
    const peer = gamePeer(t);
    peer.record(auditRow({Zombies: [{Id: 'zombie-1', TargetId: 'survivor-01', Items: []}]}));
    peer.write(spanRecord(100));
    const span = headless.helpers.combatSpan({nonce: 'n'}, peer, {frame: 1}, content);
    const Actors = [{Id: 'survivor-01', X: 0, Hostile: false}];
    peer.write(spanRecord(200, {Actors, Hostiles: [{...crowd([500], [[0, 150, 1350, null]])[0], WindUps: [[0, 150, 600]]}]}),
      spanRecord(700, {Actors, Bodies: [{Ids: ['zombie-1'], X: [50], Bits: [0], Died: [Died]}]}));
    return [...span.read().strikes.values()].map(({Lands}) => Lands);
  };
  assert.deepEqual(lands(550), [null], 'killed in the wind-up');
  assert.deepEqual(lands(650), [600]);
});

// Six zombies come to a player in a game that lets `limit` of them strike at once. The reader of the fight and its judge
// look at each record, as `crowdAround` does, until a zombie has waited long enough or a rule is broken.
test('CrowdAround_GameWithoutTheLimit_IsAlwaysCaught', t => {
  const content = headless.helpers.campaignContent(repository);
  const reach = content.zombies.common.unarmedReachUnits * 1000;
  const names = Array.from({length: 6}, (_, index) => 'zombie-' + (index + 1));
  const played = (seed, limit) => {
    const peer = gamePeer(t);
    peer.record(auditRow({Zombies: names.map(Id => ({Id, TargetId: 'survivor-01', Items: []}))}));
    peer.write(spanRecord(0));
    const span = headless.helpers.combatSpan({nonce: 'n'}, peer, {frame: 1}, content);
    const zombies = names.map((_, index) => ({x: (index % 2 ? -1 : 1) * (1500 + (seed * 1319 + index * 2741) % 6000),
      speed: [150, 270, 130, 150, 100, 150][(index + seed) % 6], since: -1, until: -1}));
    for (let now = 100; now < 15_000; now += 100) {
      for (const zombie of zombies) {
        const side = Math.sign(zombie.x);
        zombie.x = side * Math.max(reach - 60, Math.abs(zombie.x) - zombie.speed);
        const free = zombies.filter(({until}) => until > now).length < limit;
        if (Math.abs(zombie.x) <= reach && zombie.until <= now && free) {
          Object.assign(zombie, {since: now, until: now + 700 + 100 * seed});
        }
      }
      const Strikes = zombies.flatMap(({since, until}, index) => until > now ? [[index, since, until, null]] : []);
      peer.write(spanRecord(now, {Actors: [{Id: 'survivor-01', X: 0, Hostile: false}],
        Hostiles: crowd(zombies.map(({x}) => x), Strikes)}));
      const rows = span.read().contacts;
      const found = rows.length ? headless.contactLimits({needs: 'survivor', rows}) : 'nobody strikes';
      if (found === null || /too many/.test(found)) return found;
    }
    return 'nobody waited';
  };
  for (let seed = 0; seed < 6; seed++) {
    assert.equal(played(seed, 3), null, 'crowd ' + seed);
    for (const limit of [4, 6]) assert.match(played(seed, limit), /one too many at survivor-01/, limit + ' in ' + seed);
  }
});

// Records are up to half a second apart. The first one that shows a strike can come after the death of its victim.
test('CombatSpan_StrikeThatKilledBetweenTwoRecords_KeepsItsVictim', t => {
  const peer = gamePeer(t);
  const content = headless.helpers.campaignContent(repository);
  const wall = 'left.wall.1';
  const face = headless.helpers.boxOf(content, wall).left;
  peer.record(auditRow({Zombies: [1, 2, 3].map(index => ({Id: 'zombie-' + index, TargetId: null, Items: []}))}));
  peer.write(spanRecord(100));
  const span = headless.helpers.combatSpan({nonce: 'n'}, peer, {frame: 1}, content);
  const defense = Living => [{Id: wall, Living}];
  const corpse = (SurvivorId, X, At) => ({Id: 'run.corpse.' + SurvivorId, SurvivorId, X, At, Hostile: false});
  peer.write(spanRecord(120, {Actors: [{Id: 'survivor-02', X: 9000, Hostile: false}], Defenses: defense(true)}),
    spanRecord(500, {Defenses: defense(false), Corpses: [corpse('survivor-02', 5000, 310.4), corpse('survivor-03', 5000, 200)],
      Hostiles: crowd([5900, 5900, face - 500], [[0, 310, 900, null], [1, 320, 900, null], [2, 310, 900, null]])}));
  const told = span.read();
  assert.deepEqual([...told.strikes.values()].map(({Id, Targets}) => [Id, Targets]), [['zombie-1', ['survivor-02']],
    ['zombie-2', []], ['zombie-3', [wall]]], 'the dead one of the same moment and the wall that just fell');
  assert.deepEqual(told.contacts.filter(({strikes}) => strikes.length), [], 'nobody strikes what is gone');
});

test('FarSteps_SilentOrWrongCount_Violates', () => {
  const {farSteps} = headless;
  refuses(farSteps, ({rows}) => { rows[1].Heard = 0; }, /^0 far characters were followed at 1100, not 1 to 2$/);
  refuses(farSteps, ({rows}) => { rows[0].Heard = 1; }, /^1 far characters were followed at 1000, not 0 to 0$/);
  refuses(farSteps, ({rows}) => { rows[1].Steps = []; }, /^no zombie without a figure was heard$/);
  refuses(farSteps, ({rows}) => { rows[1].Far[0].Way = 29_000; }, /^no zombie without a figure was heard$/);
});

// The numbers of a real run: five survivors came home in one step of 1,014 ms, and the game built two figures a frame.
test('FarSteps_SeveralInViewAtOnce_WaitForTheirFigures', () => {
  const {farSteps, judges} = headless;
  const far = (...ids) => ids.map(id => ({Id: 'survivor-0' + id, Way: 29_000}));
  const rows = later => [{Elapsed: 96_685, Heard: 4, Far: far(2, 3, 4, 5, 6), Steps: []},
    ...later.map((Heard, index) => ({Elapsed: 97_699 + index * 50, Heard, Far: [], Steps: []})), ...judges.farSteps.good.rows];
  assert.equal(farSteps({rows: rows([3, 1, 0])}), null);
  assert.match(farSteps({rows: rows([5])}), /^5 far characters were followed at 97699, not 0 to 4$/);
  assert.match(farSteps({rows: rows([3, 3, 3, 1, 1])}), /^3 far characters were followed at 97799, not 0 to 2$/,
    'one keeps his steps beside his figure');
});

// `Zombies` are followed in small steps from 1000 on: each entry of `ways` is the way of a zombie in one record.
const smallSteps = (ways, Steps = () => [], size = 100) => ({rows: ways.map((way, index) => ({Elapsed: 1000 + index * size,
  Heard: Object.keys(way).length, Far: Object.entries(way).map(([Id, Way]) => ({Id, Way})), Steps: Steps(index)}))});

test('FarSteps_SilentOnTheWayIntoView_ViolatesAlsoWhenAnotherIsHeard', () => {
  const {farSteps} = headless;
  const runner = Array.from({length: 26}, (_, index) => 37_600 - index * 270);
  const both = runner.map(way => ({'zombie-000004': way, 'zombie-000002': way + 400, 'survivor-000009': way}));
  const other = () => ['zombie-000002'];
  assert.equal(farSteps(smallSteps(both, other)), 'zombie-000004 came near without a step at 2200');
  assert.equal(farSteps(smallSteps(both, index => index < 11 ? other() : ['zombie-000002', 'zombie-000004'])), null,
    'its first step came late, but not too late');
  assert.equal(farSteps(smallSteps(both.slice(0, 11), other)), null, 'killed before its step');
  assert.equal(farSteps(smallSteps(both, other, 300)), null, 'a long step of the game makes no sound');
});

// Each entry of `rows` is one audit row: the zombies with their places. The player stands at 0. `heardAt` is the last
// row before a step is heard, and `openTo` the row at which the time is over.
async function followed(rows, {heardAt = Infinity, openTo = Infinity} = {}) {
  let next = 0;
  const waits = [];
  const row = () => {
    assert(next < rows.length, 'nothing ends the watch');
    return {Zombies: Object.entries(rows[next++]).map(([Id, X]) => ({Id, X}))};
  };
  await headless.followSteps({own: 0, heard: () => next > heardAt, open: () => next < openTo,
    wait: async fits => {
      for (;;) {
        const shown = row();
        if (fits(shown)) { waits.push(next - 1); return shown; }
      }
    },
    watch: async () => row()});
  return {read: next, waits};
}

test('FollowSteps_ZombieKilledBeforeItsStep_TakesTheNext', async () => {
  const rows = [{a: 40_000, b: 48_000}, {a: 37_900, b: 45_000}, {a: 37_600, b: 44_800}, {b: 44_600}, {b: -38_100},
    {b: -37_900}, {b: -37_700}, {b: -37_500}];
  assert.deepEqual(await followed(rows, {heardAt: 6}), {read: 7, waits: [1, 5]}, 'on either side');
});

// The audit rows of a real run after the archers killed its first zombie at 45 s. They shot each later one on the right
// at about 36,000. A step on the left was heard at 75,969, after the row at 75,962.
test('FollowSteps_ArchersKillEveryZombieOnTheRight_EndsWithTheStepOnTheLeft', async () => {
  const rows = [{}, {b: 48_322}, {b: 46_787}, {b: 44_054}, {b: 42_091}, {b: 40_264}, {b: 40_105}, {b: 38_474}, {b: 38_320},
    {b: 36_652}, {b: 36_485}, {}, {}, {}, {}, {h: 48_377}, {h: 47_834}, {h: 44_854}, {a: -46_852, h: 41_597},
    {a: -43_598, h: 38_344}, {a: -40_355}, {a: -36_810, f: 48_719}, {a: -33_546, f: 46_906}, {a: -33_257, f: 46_745},
    {f: 45_097}, {f: 43_286}, {f: 42_971}, {f: 41_317}, {f: 41_158}, {c: -47_276, f: 39_518}, {c: -44_017, f: 37_708},
    {c: -43_725, f: 37_546}, {c: -40_463}, {c: -37_215}, {c: -33_975}, {}, {}];
  assert.deepEqual(await followed(rows, {heardAt: 34}), {read: 35, waits: [9, 21, 30, 33]});
});

test('FollowSteps_StepOrTimeDuringTheWait_EndsTheWait', async () => {
  const far = Array.from({length: 6}, () => ({a: 45_000}));
  assert.deepEqual(await followed(far, {heardAt: 3}), {read: 4, waits: [3]}, 'a step that no audit row shows');
  assert.deepEqual(await followed(far, {openTo: 4}), {read: 4, waits: [3]}, 'the time is over');
});

test('FollowSteps_ZombieInView_LooksForTheNext', async () => {
  const rows = [{a: 35_900, b: 48_000}, {a: 31_100, b: 47_000}, {a: 30_900, b: 46_000}, {b: 35_000}, {b: 34_900}];
  assert.deepEqual(await followed(rows, {heardAt: 4}), {read: 5, waits: [0, 3]}, 'farSteps refuses the silent one');
  assert.deepEqual(await followed(rows, {heardAt: 1}), {read: 2, waits: [0]}, 'a step ends the watch');
});

test('FollowSteps_TimeIsOver_EndsTheWatch', async () => {
  const stands = [{a: 35_000}, {a: 35_000}, {a: 35_000}, {a: 35_000}];
  assert.deepEqual(await followed(stands, {openTo: 3}), {read: 3, waits: [0]});
  assert.deepEqual(await followed(stands, {heardAt: -1}), {read: 0, waits: []}, 'already heard');
});

test('CarcassLayer_BehindAStainOrMissing_Violates', () => {
  const {carcassLayer} = headless;
  const wrong = /^carcass\.left\.wildlife\.1\.d1\.deer\.1 is not drawn in front of a stain at 1000$/;
  for (const entry of [':deer:layer-0', ':deer']) {
    refuses(carcassLayer, ({rows}) => { rows[0].Drawn = [rows[0].Lying[0] + entry]; }, wrong, entry);
  }
  refuses(carcassLayer, ({rows}) => { rows[0].Drawn = []; }, wrong);
});

test('Chronicle_WallLosesHealth_NamesWhoCouldReachIt', t => {
  const peer = gamePeer(t);
  const content = headless.helpers.campaignContent(repository);
  const wall = content.map.walls.find(site => site.id === 'right.wall.1');
  const face = headless.helpers.boxOf(content, wall.id).right;
  peer.record(auditRow());
  peer.write(spanRecord(100));
  const span = headless.helpers.chronicle({nonce: 'n'}, peer, {frame: 1}, content);
  const at = (time, Health, hostiles) => spanRecord(time, {Sites: [{Id: wall.id, Health}], Hostiles: hostiles});
  // The second one is far away, the third one landed before, the fourth one winds up, and the last one was cancelled.
  const near = face + 1000;
  const blows = [[0, 100, 300], [1, 100, 300], [2, 50, 110], [3, 400, 850], [4, 100, null]];
  const Strikes = blows.map(([index, since]) => [index, since, 1300, null]);
  const WindUps = blows.filter(([, , lands]) => lands !== null);
  const [chunk] = crowd([near, face + 30_000, near, near, near], Strikes);
  peer.write(at(120, 900, []), at(500, 890, [{...chunk, WindUps}]), at(900, 880, []), at(1000, 870, []));
  assert.deepEqual(span.harm(), [{Subject: wall.id, At: 500, By: ['zombie-1']}, {Subject: wall.id, At: 900,
    By: ['zombie-4']}, {Subject: wall.id, At: 1000, By: []}], 'only a blow that landed since the last record');
  peer.write(at(1100, 870, [{...chunk, Strikes: [[0, 1050, 2000, null]], WindUps: [[0, 1050, 1200]]}]),
    at(1300, 860, [{...chunk, Strikes: [[0, 1050, 2000, null]]}]));
  assert.deepEqual(span.harm().at(-1), {Subject: wall.id, At: 1300, By: []}, 'a blow that was cancelled in the air');
});

test('Silence_ZombieNearOrNewValue_IsMarked', t => {
  const peer = gamePeer(t);
  peer.write(spanRecord(100));
  const {before, span} = headless.helpers.silence({nonce: 'n'}, peer);
  assert.equal(before.Elapsed, 100);
  const short = spanRecord(700);
  Object.assign(short.survivors, {World: null, Brief: {...short.survivors.Brief, Zombies: 1}});
  peer.write(spanRecord(200), spanRecord(300, {Hostiles: crowd([90_000])}), spanRecord(400, {Hostiles: crowd([15_990])}),
    spanRecord(500, {}, {campClock: {Text: 'Day 1', Wave: 3}}), short);
  assert.deepEqual(span().map(({Elapsed, threat}) => [Elapsed, threat]), [[200, false], [300, false], [400, true],
    [500, false], [700, true]]);
  assert.deepEqual(span()[3].news, ['campClock.Wave=3']);
});

test('LastWear_WeaponsAndArmor_HaveTheirLimits', () => {
  const content = headless.helpers.campaignContent(repository);
  const wear = Object.fromEntries(headless.helpers.lastWear(content, 40).map(({Definition, Most}) => [Definition, Most]));
  assert.deepEqual([wear['IT-04'], wear['IT-07']], [1, 1], 'one more strike or shot');
  assert(wear['IT-18'] > 0 && wear['IT-19'] > wear['IT-18'] && wear['IT-19'] < 40, 'armor takes its share of the blows');
  assert.deepEqual(Object.keys(wear).filter(id => ['IT-01', 'IT-02', 'IT-11', 'IT-12'].includes(id)), [],
    'nothing wears out clothes, money or arrows');
});

// A complete record in which everything stands on known ground.
const placedRecord = change => {
  const World = {...Object.fromEntries(Object.entries(records.publicMembers.World)
    .filter(([, known]) => Array.isArray(known)).map(([name]) => [name, []])),
    Explored: [{Id: 'ground', Spans: [-32_000, 101_000]}], Hostiles: [{Id: 'live', Ids: ['zombie-1'], X: [9000]}],
    Bodies: [{Id: 'dead', Ids: ['zombie-2'], Targets: ['run.corpse.2'], X: [9000]}],
    Corpses: [{Id: 'run.corpse.1', X: 500}], Loot: [{Id: 'run.pile.1', X: 500, Items: ['IT-01']}]};
  const row = {snapshot: {Revision: 1}, survivors: {Brief: {Elapsed: 5}, World}, campaign: {Map: {Explored: [-32_000, 101_000], Markers: []}},
    sounds: {Played: ['zombie.step:zombie-1'], Started: 1}};
  change?.(row, World);
  return row;
};

test('RecordPlaces_EveryMemberWithAPlace_IsJudgedOrNamed', () => {
  const {World} = records.publicMembers;
  assert.deepEqual([...Object.keys(records.judgedPlaces), ...Object.keys(records.openPlaces)].sort(),
    Object.keys(World).sort(), 'every member is decided once');
  const of = change => {
    const row = placedRecord(change);
    return records.placesOf(row, headless.helpers.reading.of(row).world);
  };
  const good = of();
  assert.deepEqual([good.strange, good.named.sort(), good.heard, good.places.map(({X}) => X)], [[],
    ['run.corpse.1', 'run.corpse.2', 'run.pile.1', 'zombie-1', 'zombie-2'], ['zombie-1'], [90_000, 90_000, 500, 500]]);
  assert(good.named.every(id => good.shown.includes(id)), 'every name has a row');
  for (const name of ['Corpses', 'Loot', 'Arrows', 'Spits', 'Impacts', 'Portals', 'Actors']) {
    const {places} = of((row, world) => { world[name] = [{Id: 'x', X: 190_000}]; });
    assert(places.some(({Member, X}) => Member === name && X === 190_000), name);
  }
  assert.deepEqual(of((row, world) => { world.Traps = []; world.Hostiles[0].Health = [1]; row.campaign.Wave = 1; }).strange,
    ['World.Hostiles[].Health', 'World.Traps', 'campaign.Wave']);
  const {named, shown} = of((row, world) => { world.Guards = [{Id: 'a', TargetId: 'zombie-7'}]; });
  assert.deepEqual(named.filter(id => !shown.includes(id)), ['zombie-7'], 'a guard names a zombie that nobody sees');
  const list = Revision => of(row => {
    row.survivors.Views = {nearby: {Revision, Rows: [{Id: 'run.corpse.9'}]}, own: {Revision, Rows: [{Id: 'run.pile.8'}]}};
  });
  assert.deepEqual([list(2).early, list(2).heard], [[{Id: 'run.corpse.9', Revision: 2}], ['run.pile.8', 'zombie-1']],
    'only the list of near things may be ahead of the world');
  assert.deepEqual([list(1).early, list(1).heard], [[], ['run.corpse.9', 'run.pile.8', 'zombie-1']]);
});

test('RecordNews_NewValue_IsNamedWithItsPlace', () => {
  const {newsSince} = records;
  const news = change => newsSince(placedRecord())(placedRecord(change));
  assert.deepEqual(news(), []);
  assert.deepEqual(news(row => { row.survivors.Brief.Elapsed = 90; row.frame = 4; }), [], 'the time goes on');
  assert.deepEqual(news(row => { row.campClock = {Wave: 2}; }), ['campClock.Wave=2'], 'a member that nobody knew');
  assert.deepEqual(news(row => { row.campaign.Map.Markers.push({Kind: 'ruin', Id: 'left.portal.1', X: 1}); }),
    ['campaign.Map.Markers[left.portal.1].Kind=ruin', 'campaign.Map.Markers[left.portal.1].Id=left.portal.1',
      'campaign.Map.Markers[left.portal.1].X=1']);
  const play = (...names) => row => { row.sounds.Played.push(...names); row.sounds.Started += names.length; };
  assert.deepEqual(news(play('step.grass:survivor-01', 'land.light:survivor-02', 'effort.jump:survivor-02',
    'portal.warning:right.portal.1')), ['sounds.Played[]=portal.warning:right.portal.1'], 'people are no news');
  assert.deepEqual(news(play('effort.strike:survivor-01')), ['sounds.Played[]=effort.strike:survivor-01']);
  assert.deepEqual(news((row, world) => { world.Hostiles = []; }), [], 'what goes away is no news');
  for (const [reason] of records.everChanging) assert(reason.length > 10, 'every exception has its reason');
});

// The number of the targets of E follows the people who come near and leave. Only the number is excused: a list that
// opens, a row of it and a rally in reach are still news.
test('RecordNews_NumberOfTargets_IsOnlyWhatLiesInReach', () => {
  const base = change => placedRecord(row => {
    Object.assign(row.campaign, {Targets: {Open: false, Focus: 0, Rows: [], Count: 2}, Rally: null});
    change?.(row.campaign);
  });
  const news = change => records.newsSince(base())(base(change));
  assert.deepEqual(news(campaign => { campaign.Targets.Count = 1; }), [], 'the last person left');
  assert.deepEqual(news(campaign => { campaign.Targets.Count = 3; }), [], 'another one came');
  assert.deepEqual(news(campaign => { campaign.Targets.Open = true; }), ['campaign.Targets.Open=true']);
  assert.deepEqual(news(campaign => { campaign.Targets.Focus = 1; }), ['campaign.Targets.Focus=1']);
  assert.deepEqual(news(campaign => { campaign.Targets.CountDown = 60; }), ['campaign.Targets.CountDown=60']);
  assert.deepEqual(news(campaign => { campaign.Targets.Rows = [{Id: 'left.rally', Text: 'They come'}]; }),
    ['campaign.Targets.Rows[left.rally].Id=left.rally', 'campaign.Targets.Rows[left.rally].Text=They come']);
  assert.deepEqual(news(campaign => { campaign.Rally = {Id: 'left.rally'}; }), ['campaign.Rally.Id=left.rally']);
});

// People, animals and the own body go on in a silent game. Nothing beside their members is excused for that.
test('RecordNews_WarningBesideAnEverydayChange_IsNews', () => {
  const base = change => {
    const row = placedRecord((record, world) => {
      world.Actors = [{Id: 'survivor-02', X: 100, Facing: 1, Movement: 'idle', Hostile: false, AimX: null}];
      world.People = [{Id: 'survivor-02', Activity: 'Idle', Reason: null, AtMainBuilding: true}];
      world.Wildlife = [{Id: 'left.wildlife.1.d1.deer.1', X: -44_000, Facing: 1}];
      world.Works = [{Id: 'main', Inside: 0, Places: 6, Alarm: false}];
      Object.assign(record, {campArt: ['left.wildlife.1.d1.deer.1:standing', 'left.portal.1:active'], snapshot: {Revision: 1,
        Participants: [{BindingId: 'local', Label: 'Survivor', Actor: {PositionSubunits: 0, Facing: 1}}]}});
      record.survivors.Views = {nearby: {Header: {Count: 1}}, camp: {Revision: 1, Header: {AtMainBuilding: true,
        Tools: [{Role: 'worker', Stock: 10}]},
        Rows: [{Kind: 'camp-role', TargetId: 'survivor-02/hunter', Status: 'Accepted'}]}};
      record.sounds = {Played: ['camp.alarm:main', 'step.ground.walk:survivor-02'], Started: 40};
    });
    change?.(row, row.survivors.World, row.survivors.Views);
    return row;
  };
  const news = change => records.newsSince(base())(base(change));
  assert.deepEqual(news((row, world, views) => {
    Object.assign(world.Actors[0], {X: 900, Facing: -1, Movement: 'walk'});
    Object.assign(world.People[0], {AtMainBuilding: false, Activity: 'CollectingEquipment', TargetId: 'foundation.stash'});
    Object.assign(world.Wildlife[0], {X: -43_000, Facing: -1});
    row.campArt[0] = 'left.wildlife.1.d1.deer.1:walking';
    row.snapshot.Revision = 2;
    Object.assign(row.snapshot.Participants[0].Actor, {PositionSubunits: 50, Facing: -1});
    Object.assign(views, {nearby: {Header: {Count: 2}}});
    views.camp.Header.AtMainBuilding = false;
    views.camp.Header.Tools[0].Stock = 9;
    views.camp.Rows[0].Status = 'NotAtMainBuilding';
  }), [], 'an everyday change');
  const heard = change => assert.equal(news(change).length, 1, String(change));
  heard((row, world) => { world.People[0].Activity = 'Defending'; });
  heard((row, world) => { world.People[0].Reason = 'RetaliationComing'; });
  heard((row, world) => { world.People[0].TargetId = 'zombie-000001'; });
  heard((row, world) => { world.Actors[0].AimX = -190_000; });
  heard((row, world) => { world.Wildlife[0].Species = 'wolf'; });
  heard((row, world) => { world.Works[0].Alarm = true; });
  heard((row, world, views) => { views.camp.Header.Attack = 'from the left in 60 s'; });
  heard((row, world, views) => { views.camp.Rows[0].Status = 'Attacked'; });
  heard(row => { row.snapshot.NextAttack = {In: 60_000}; });
  heard(row => { row.snapshot.Participants[0].Label = 'They come'; });
  heard(row => row.campArt.push('camp:alarm'));
  heard(row => { row.campArt[1] = 'left.portal.1:warning'; });
  heard(row => { row.sounds.Played.push('camp.alarm:main'); row.sounds.Started++; });
});

test('LanAudit_GuestFile_Rejected', t => {
  const [host, guest] = [gamePeer(t, 'host'), gamePeer(t, 'guest-1')];
  assert.throws(() => lan.helpers.noGuestAudit([host, guest]), {message: 'CAMPAIGN_AUDIT_MISSING host'});
  host.record(auditRow());
  assert.doesNotThrow(() => lan.helpers.noGuestAudit([host, guest]));
  guest.record(auditRow());
  assert.throws(() => lan.helpers.noGuestAudit([host, guest]), {message: 'CAMPAIGN_AUDIT_LEAK guest-1'});
});

const publicSample = (Elapsed, change = {}, more = {}) => ({frame: Elapsed, Elapsed, Revision: 1, ...more,
  World: {Clock: {Stage: 0}, Outcome: null, ...Object.fromEntries(Object.keys(records.publicMembers.World)
    .filter(name => !['Clock', 'Outcome'].includes(name)).map(name => [name, []])),
  Hostiles: [{Ids: ['zombie-1'], X: [Elapsed]}], ...change}, Map: {Ground: [], Markers: [], ...more.Map}});

test('LanConverge_FirstDifference_IsNamed', () => {
  const {agreement} = lan.helpers;
  const [one, two] = [publicSample(100), publicSample(120)];
  const good = agreement({host: [one, two], 'guest-1': [two], 'guest-2': [one, two]});
  assert.deepEqual([good.Elapsed, good.zombies], [120, ['zombie-1']], 'the newest shared time');
  assert.equal(agreement({host: [one], 'guest-1': [two]}), null, 'no shared time proves nothing');
  assert.throws(() => agreement({host: [one]}), /CAMPAIGN_CONVERGE_ROLES host/);
  const differs = (change, member, more) => assert.throws(() => agreement({host: [two], 'guest-1': [two],
    'guest-2': [publicSample(120, change, more)]}), error => error.message.startsWith(
    'CAMPAIGN_CONVERGE ' + member + ' guest-2 at 120: '), member);
  differs({Clock: {Stage: 1}, Bodies: [{Ids: ['zombie-2']}]}, 'Clock');
  differs({Hostiles: [{Ids: ['zombie-1'], X: [121]}]}, 'Hostiles');
  for (const name of Object.keys(records.publicMembers.World)) differs({[name]: ['other']}, name);
  differs({}, 'Markers', {Map: {Markers: [{Id: 'left.portal.1'}]}});
  differs({}, 'Ground', {Map: {Ground: [0, 1]}});
  assert.throws(() => agreement({host: [two], 'guest-1': [publicSample(120, {Traps: []})]}),
    /^Error: CAMPAIGN_CONVERGE Traps host at 120: undefined/, 'a member that only one of them has');
  const later = publicSample(120, {Clock: {Stage: 1}}, {Revision: 2});
  assert.equal(agreement({host: [one, two], 'guest-1': [one, later]}).Elapsed, 100, 'the world changed at this time');
  differs({Spits: undefined}, 'Spits');
});

test('LanConverge_Crowd_IsNoComparison', async t => {
  const host = gamePeer(t, 'host');
  host.write({survivors: {Brief: {Elapsed: 5, People: 40, Zombies: 20, Bodies: 5}, World: {Elapsed: 5}}});
  await assert.rejects(lan.helpers.converge({}, [host], 'a crowd'), {message: 'CAMPAIGN_CONVERGE_BODIES 65'});
});

test('LanRecords_LongFile_ReadsEachLineOnceFromTheMark', t => {
  const peer = gamePeer(t, 'guest-1');
  peer.write(frameAt(1), frameAt(2));
  const mark = fs.statSync(path.join(peer.directory, 'frames.ndjson')).size;
  peer.write(...Array.from({length: 400}, (_, index) => frameAt(10 + index, true, {text: '\u00e4\u6800'.repeat(9000)})));
  const times = [...lan.helpers.recordsFrom(peer, mark)].map(row => row.survivors.Brief.Elapsed);
  assert.deepEqual(times, Array.from({length: 400}, (_, index) => 10 + index));
});

test('StruckAt_StandIn_HitsOnlyWhoStandsBeforeIt', () => {
  const {struckAt} = headless.helpers;
  for (const gap of [1, 900, 1400]) assert.equal(struckAt(gap, 1400), true, gap + ' is hit');
  for (const gap of [-40, 0, 1401]) assert.equal(struckAt(gap, 1400), false, gap + ' is missed');
});

test('CampaignDrivers_Waits_AreBoundedByState', () => {
  const timers = code => /require\([^)]*timers/.test(code)
    || /\b(?:setTimeout|setInterval|setImmediate|sleep|delay)\s*\(|\bAtomics\s*\.\s*wait/
      .test(code.replace(/'(?:[^'\\\n]|\\.)*'|"(?:[^"\\\n]|\\.)*"/g, "''"));
  assert(campaignDrivers().includes('campaign-headless.cjs'));
  for (const name of campaignDrivers()) assert(!timers(codeOf(name)), name + ' waits without a state');
  assert(timers('await new Promise(done => setTimeout(done, 50));'), 'the check finds a timer');
  assert(timers("const {scheduler} = require('node:timers/promises');"), 'the check finds the timer module');
  assert(!timers("throw new Error('setTimeout(');"), 'a text is no call');
});
