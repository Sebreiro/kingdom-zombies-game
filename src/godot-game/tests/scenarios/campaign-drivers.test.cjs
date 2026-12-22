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
const {matches} = require('../../tools/asset-pipeline/rendered-contracts.cjs');

const repository = path.resolve(__dirname, '../../../..');
const gameRoot = path.join(repository, 'src/godot-game/game');
const world = 'UIH.WORLD-ITEM-PREVIEW.';
const worldFile = 'content/fixtures/world-states.json';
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
  for (const [file, target] of [[worldFile, 'src/godot-game/game'], [atlas, 'prepared']]) {
    fs.mkdirSync(path.dirname(path.join(root, target, file)), {recursive: true});
    fs.copyFileSync(path.join(gameRoot, file), path.join(root, target, file));
  }
  return root;
}

const categories = ['Characters', 'Items', 'Buildings/world', 'UI', 'Data/text', 'Audio', 'Register', 'Known issues'];
const menuOf = node => node.endsWith('/Navigation/Category') ? categories : node.endsWith('/Choices/Zoom')
  ? ['1x', '2x', '4x', '8x'] : [];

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
      return {values: reads.map(({node, property}) => ({value: property === 'selected' ? menus.get(node) ?? 0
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
