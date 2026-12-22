'use strict';

// Self-tests of the campaign drivers that open no window: the steps a recipe sends, the values it expects from the
// authored files and the presenter sources, and what a failed step leaves behind.

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const inspection = require('./campaign-inspection.cjs');
const {matches} = require('../../tools/asset-pipeline/rendered-contracts.cjs');

const repository = path.resolve(__dirname, '../../../..');
const gameRoot = path.join(repository, 'src/godot-game/game');
const world = 'UIH.WORLD-ITEM-PREVIEW.';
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

function scratch(t) {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-campaign-drivers-'));
  t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
  return directory;
}

// A session that records what a driver sends. Every menu offers `menu`; its choice follows the Down taps.
function mockedSession(events, {menu = [], checkpoint} = {}) {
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
        : menu[Number(/^popup\/item_(\d+)\/text$/.exec(property)?.[1])] ?? null}))};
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

const categories = ['Characters', 'Items', 'Buildings/world', 'UI', 'Data/text', 'Audio', 'Register', 'Known issues'];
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
  const root = scratch(t);
  const files = await inspection.cases['asset-pipeline.' + world + 'empty'](
    inspectionState(root, mockedSession(events, {menu: categories})));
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
    const {steps: [{checks}]} = await inspection.recipes.get(world + 'empty')({});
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
  const state = inspectionState(scratch(t), mockedSession(events, {menu: categories,
    checkpoint: () => { throw new Error('RENDERED_NATIVE_SETTLE mocked'); }}));
  const id = 'asset-pipeline.' + world + 'empty';
  await assert.rejects(inspection.cases[id](state), /RENDERED_NATIVE_SETTLE mocked/);
  assert.deepEqual(state.currentItem, {id});
  await inspection.reset(state);
  assert.deepEqual(events.slice(-2), [['release'], ['restore', 'reset-2', 2]]);
  assert.equal(state.currentItem, null);
  const record = JSON.parse(fs.readFileSync(path.join(state.root, state.resets[0].path), 'utf8'));
  assert.deepEqual([record.id, record.completed, record.failures], [id, ['RELEASE', 'FIXTURE', 'BASELINE'], []]);
});
