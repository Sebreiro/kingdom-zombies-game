'use strict';

// Self-tests of the hub driver of phase 9 that open no window: the steps a recipe sends, the values it expects from the
// authored files and the sources of the pages, and what a failed step leaves behind.

const test = require('node:test');
const assert = require('node:assert/strict');
const crypto = require('node:crypto');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const inspection = require('./persistence-inspection.cjs');

const repository = path.resolve(__dirname, '../../../..');
const gameRoot = path.join(repository, 'src/godot-game/game');
const texts = 'UIH.UI-TEXT-STATUS.';
const sha256 = data => crypto.createHash('sha256').update(data).digest('hex');
const authored = file => JSON.parse(fs.readFileSync(path.join(gameRoot, file), 'utf8'));
const authoredFile = file => ({path: file, sha256: sha256(fs.readFileSync(path.join(gameRoot, file)))});

// The one runtime source with this file name anywhere under the hub, so a moved file changes no test.
function sourceFile(name) {
  const folder = path.join(gameRoot, 'inspection');
  const found = fs.readdirSync(folder, {recursive: true, withFileTypes: true})
    .filter(entry => entry.isFile() && entry.name === name)
    .map(entry => path.join(entry.parentPath, entry.name));
  assert.equal(found.length, 1, name + ': ' + found.join(', '));
  return fs.readFileSync(found[0], 'utf8');
}
// The source with its joined literals put together again, so a sentence that spans two lines is found whole.
const literals = (...names) => names.map(sourceFile).join('\n').replace(/"\s*\+\s*"/g, '');

// A checkout in the system temporary folder, for the records that a case writes. The authored files are read from there.
function checkout(t) {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-persistence-inspection-'));
  t.after(() => fs.rmSync(root, {recursive: true, force: true}));
  fs.mkdirSync(path.join(root, 'src/godot-game/game'), {recursive: true});
  fs.cpSync(path.join(gameRoot, 'content'), path.join(root, 'src/godot-game/game/content'), {recursive: true});
  return root;
}

const categories = ['Characters', 'Items', 'Buildings/world', 'UI', 'Data/text', 'Audio', 'Register', 'Known issues'];
const states = ['empty', 'loading', 'error', 'populated', 'partial', 'overflow', 'zero-one-many', 'long-text'];
const menuOf = node => node.endsWith('/Navigation/Category') ? categories
  : node.endsWith('/DataText/Body/Choices/State') ? states : [];

// A session that records what a driver sends. A menu offers `menuOf` its node; its choice follows the Down taps.
function mockedSession(events, checkpoint) {
  const menus = new Map();
  let opened = null, downs = 0, held = false;
  const driver = {
    async click(node, options) { events.push(['click', node, options]); opened = node; downs = 0; },
    async tap(key) {
      events.push([held ? 'chord' : 'tap', key]);
      if (key === 40) downs++;
      if (key === 13) {
        menus.set(opened, downs - 1);
        events.push(['chosen', opened, menuOf(opened)[downs - 1]]);
      }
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
const chosen = events => events.filter(([kind]) => kind === 'chosen').map(([, node, label]) =>
  [node.split('/').at(-1), label]);
const value = (checks, suffix, property) => {
  const found = checks.filter(check => check.node.endsWith(suffix) && check.property === property);
  assert.equal(found.length, 1, suffix + ' ' + property);
  return found[0].value;
};

test('EmptyTextRow_UnknownFields_SendsItsStepsAndExpectsThePageTexts', async t => {
  const events = [];
  const files = await inspection.cases['asset-pipeline.' + texts + 'empty'](
    inspectionState(checkout(t), mockedSession(events)));
  await t.test('the category, the ID and the state are chosen with real input', () => {
    assert.deepEqual(events[0], ['checkpoint', 'open-txt-01']);
    assert.deepEqual(chosen(events), [['Category', 'Data/text'], ['State', 'empty']]);
    assert.deepEqual(typed(events), ['TXT-01']);
    const [[, list, options]] = events.filter(([kind, node]) => kind === 'click' && node.endsWith('/Resources'));
    assert.match(list, /\/Controls\/Browser\/Resources$/);
    assert.deepEqual(options, {firstRow: true});
    assert.deepEqual(events.at(-1), ['restore', 'reset-1', 1]);
  });
  await t.test('the expected texts are the ones the page writes', async () => {
    const {stimulus, steps: [opened, {checks}]} = await inspection.recipes.get(texts + 'empty')({root: repository});
    assert.deepEqual(stimulus, {authored: [authoredFile('content/text/en.json')], resource: 'TXT-01'});
    assert.equal(value(opened.checks, '/Summary/ResourceId', 'text'), 'TXT-01');
    assert.equal(value(opened.checks, '/Body/Identity', 'text'), 'TXT-01 · populated · ');
    assert.equal(value(checks, '/Summary/ResourceId', 'text'), 'TXT-01');
    assert.equal(value(checks, '/Body/Identity', 'text'), 'TXT-01 · empty · ');
    const shown = value(checks, '/Body/Detail', 'text');
    assert.equal(shown, 'No fields available. Choose another definition.\n0 results');
    const source = literals('DataTextPane.cs');
    assert(source.includes(JSON.stringify(shown)), shown);
    assert(source.includes('_view.Identity.Text = _id + " · " + _view.State + " · " + _view.Status'));
    assert(sourceFile('DataTextView.cs').includes('State { get; set; } = "populated"'));
    const [, menu] = /_states = \[([^\]]+)\]/.exec(source);
    assert.deepEqual(JSON.parse('[' + menu + ']'), states, 'the order of the menu');
  });
  await t.test('the row returns its record, its pictures and the two session records', () => {
    assert.equal(files.length, 9);
    assert(fs.existsSync(files[0]), files[0]);
    assert.deepEqual(files.slice(-2), ['inspection-cleanup.json', 'inspection/terminal.json']);
  });
});

test('FailedStep_AnyRow_ReleasesInputAndRestoresTheBaseline', async t => {
  const events = [];
  const state = inspectionState(checkout(t), mockedSession(events, () => {
    throw new Error('RENDERED_NATIVE_SETTLE mocked');
  }));
  const id = 'asset-pipeline.' + texts + 'empty';
  await assert.rejects(inspection.cases[id](state), /RENDERED_NATIVE_SETTLE mocked/);
  assert.deepEqual(state.currentItem, {id});
  await inspection.reset(state);
  assert.deepEqual(events.slice(-2), [['release'], ['restore', 'reset-2', 2]]);
  assert.equal(state.currentItem, null);
  const record = JSON.parse(fs.readFileSync(path.join(state.root, state.resets[0].path), 'utf8'));
  assert.deepEqual([record.id, record.completed, record.failures], [id, ['RELEASE', 'FIXTURE', 'BASELINE'], []]);
});

// The reset names what it restores; the row must come back to the baseline that the contracts of the hub declare.
test('Baseline_AfterEveryRow_IsTheItemOfTheOtherDrivers', async t => {
  let driven;
  const events = [], session = mockedSession(events);
  session.restore = async (item, [step]) => {
    driven = step;
    events.length = 0;
    await session.checkpoint(item, step);
    return {checkpoints: [], baseline: {path: 'baseline.json'}};
  };
  await inspection.cases['asset-pipeline.' + texts + 'empty'](inspectionState(checkout(t), session));
  assert.deepEqual(chosen(events), [['Category', 'Items']]);
  assert.deepEqual(typed(events), ['IT-07', '']);
  assert.equal(value(driven.checks, '/Summary/ResourceId', 'text'), 'IT-07');
});
