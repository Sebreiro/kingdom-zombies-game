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
const fields = 'UIH.DATA-TEXT-INSPECTOR.';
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
// `shown` answers the values that a step reads itself, by the end of the node and the property.
function mockedSession(events, checkpoint, shown = {}) {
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
        : shown[node.split('/').at(-1) + '.' + property]
          ?? menuOf(node)[Number(/^popup\/item_(\d+)\/text$/.exec(property)?.[1])] ?? null}))};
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
    assert.deepEqual(stimulus, {authored: ['content/packs/text-data.json', 'content/text/en.json',
      'content/text/expanded.json', 'content/config/local-preferences.json'].map(authoredFile), resource: 'TXT-01',
    observed: []});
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

// The text and data rows. The expected values are worked out here a second time, from the authored files.
const bound = () => authored('content/packs/text-data.json').bindings;
const recipe = (id, session) => inspection.recipes.get(id)(inspectionState(repository, session));
// The checks of a step by the last part of their node, each as [property, value or kind].
const observations = step => Object.fromEntries(Object.entries(Object.groupBy(step.checks,
  entry => entry.node.split('/').at(-1))).map(([node, rows]) =>
  [node, rows.map(row => [row.property, row.match === 'positive-count' ? row.match : row.value])]));

test('DataRows_EveryDeclaredState_ShowsTheAuthoredValues', async t => {
  const authority = 'Host balance — shared by the run\nLocal preferences — this player only; ';
  const missing = 'Missing definition TXT-unknown: content/text/en.json, field /rows/TXT-unknown.';
  const {fixtures} = authored('content/text/expanded.json');
  const plural = authored('content/text/en.json').rows.find(row => row.id === 'count.items').plural;
  const counts = [plural.zero.replace('{count}', '0'), plural.one.replace('{count}', '1'),
    plural.other.replace('{count}', '240')];
  assert.deepEqual(counts, ['0 items', '1 item', '240 items']);
  const [run] = authored('content/schema/fields-foundation.json').files.filter(row =>
    row.path === 'src/godot-game/content/config/run.json');
  const wrapped = ['wrap_mode', 1];
  const populated = {'TXT-01': '\nCurrent binding example: E — interact', 'DT-01': null};
  const details = resource => ({
    empty: [[['text', 'No fields available. Choose another definition.\n0 results']]],
    loading: [[['text', 'Loading ' + resource + '…\nPrevious candidate is not current.']]],
    error: [[['text', missing + ' No substitute is used. Restore the exact definition, then choose Recheck resources.']]],
    populated: [[['text', 'No fields available. Choose another definition.\n0 results']],
      [wrapped, ['text', authority], ['text', populated[resource]]]],
    partial: [[['text', 'Partial data: available definitions remain usable.\n' + missing + '\n' + authority]]],
    overflow: [[['wrap_mode', 0]], [['scroll_horizontal', 'positive-count'], ['wrap_mode', 0]]],
    'zero-one-many': [[['text', counts.join('\n') + '\nE — interact']]],
    'long-text': [[wrapped, ['editable', false], ['selecting_enabled', true], ['text', 'Élodie · Jérôme · İpek · Zoë\n'
      + fixtures.multiline + '\n' + fixtures.longId + '\n' + fixtures.glyphStatus]]],
  });
  const rows = [...states.slice(0, 7).map(state => [texts, 'TXT-01', state]),
    ...states.map(state => [fields, 'DT-01', state])];
  assert.equal(rows.length, 15);
  for (const [family, resource, state] of rows) {
    await t.test(family + state, async () => {
      const {stimulus, steps, cleanup} = await recipe(family + state);
      assert.equal(stimulus.resource, resource);
      assert.equal(cleanup, undefined, 'no file is changed');
      const [opened, ...shown] = steps.map(observations);
      assert.deepEqual(opened, {ResourceId: [['text', resource]], Identity: [['text', resource + ' · populated · ']]});
      const expected = details(resource)[state];
      if (state === 'populated' && resource === 'DT-01') {
        const [, , [, written]] = shown[1].Detail;
        const lead = 'Source: ' + run.path + '\nMeaning / unit / shipped default / allowed / dependencies / source refs:\n';
        assert(written.startsWith(lead));
        const raw = written.slice(lead.length);
        assert.deepEqual(JSON.parse(raw), run.fields[0], 'the first field of the file with the ID DT-01');
        assert(fs.readFileSync(path.join(gameRoot, 'content/schema/fields-foundation.json'), 'utf8').includes(raw));
        assert.equal(authored('content/config/run.json').id, 'DT-01');
        expected[1][2][1] = written;
      }
      assert.deepEqual(shown.map(step => step.Detail), expected);
      const path_ = state === 'populated' ? ['empty', 'populated'] : [state];
      for (const [index, name] of path_.entries()) {
        assert.deepEqual([shown[index].ResourceId, shown[index].Identity],
          [[['text', resource]], [['text', resource + ' · ' + name + ' · ']]]);
      }
      const events = [];
      await inspection.cases['asset-pipeline.' + family + state](inspectionState(checkout(t),
        mockedSession(events, undefined, {'Detail.scroll_horizontal': 8192})));
      assert.deepEqual(chosen(events), [['Category', 'Data/text'], ...path_.map(name => ['State', name])]);
      assert.deepEqual(typed(events), [resource]);
    });
  }
});

test('OverflowRows_LongLastLine_IsReachedWithCtrlAndEnd', async t => {
  for (const id of [texts + 'overflow', fields + 'overflow']) {
    const events = [];
    const files = await inspection.cases['asset-pipeline.' + id](inspectionState(checkout(t),
      mockedSession(events, undefined, {'Detail.scroll_horizontal': 8192})));
    const reached = events.findIndex(([, step]) => step === 'reach-the-end');
    assert.match(events[reached + 1][1], /\/DataText\/Body\/Detail$/);
    assert.deepEqual(events.slice(reached + 2, reached + 5), [['hold', 17], ['chord', 35], ['release-key', 17]]);
    const {stimulus} = JSON.parse(fs.readFileSync(files[0], 'utf8'));
    assert.deepEqual(stimulus.observed.map(({property, value}) => [property, value]), [['scroll_horizontal', 8192]]);
    await assert.rejects(inspection.cases['asset-pipeline.' + id](inspectionState(checkout(t),
      mockedSession([], undefined, {'Detail.scroll_horizontal': 8191}))), /INSPECTION_OBSERVATION .*scroll_horizontal/);
  }
  const {uncompressedBytes} = authored('content/packs/text-data.json').documentation;
  assert(uncompressedBytes > 1024 * 1024, 'a shorter page can be compared as a text');
  assert(literals('DataTextPane.cs').includes('"overflow" => _source.Documentation + "\\n" + new string(c: \'x\', count: 2048)'));
});

test('DataPage_Source_WritesEveryExpectedSentence', () => {
  const source = literals('DataTextPane.cs', 'DataTextSource.cs');
  for (const [name, sentence] of Object.entries(inspection.dataTexts)) {
    for (const part of [sentence].flat()) assert(source.includes(JSON.stringify(part).slice(1, -1)), name + ' ' + part);
  }
  for (const written of ['_counts = [0, 1, 240]', '"Élodie · Jérôme · İpek · Zoë\\n"', 'WrapMode = TextEdit.LineWrappingMode.Boundary',
    '_view.State is "overflow" ? TextEdit.LineWrappingMode.None', 'Editable = false',
    'selected: (int)_fieldIndex(), changed: Field']) {
    assert(source.includes(written), written);
  }
  // Only the schema files hold fields today, and the driver reads only these.
  for (const {path: file} of bound()) {
    if (!file.includes('/schema/')) assert.equal(authored(file).fieldDocumentation, undefined, file);
  }
});

test('RawValue_AnyPlace_ReturnsTheOriginalBytes', () => {
  const source = '{ "a" : [1, {"b\\"}" : "x,]\\\\"} , -2.50 ],\n "c":{"d": true }}';
  for (const [keys, raw] of [[['a', 0], '1'], [['a', 1], '{"b\\"}" : "x,]\\\\"}'], [['a', 1, 'b"}'], '"x,]\\\\"'],
    [['a', 2], '-2.50'], [['c'], '{"d": true }'], [['c', 'd'], 'true']]) {
    assert.equal(inspection.rawValue(source, keys), raw, keys.join('/'));
  }
  assert.throws(() => inspection.rawValue(source, ['a', 3]), /INSPECTION_AUTHORED_VALUE a\/3/);
});

test('BoundFiles_PresentContent_HaveTheNotedChecksums', () => {
  // One stale checksum makes the whole page show an error, and all 15 rows would fail in the window.
  assert(bound().length > 30);
  for (const {path: file, sha256: noted} of bound()) assert.equal(authoredFile(file).sha256, noted, file);
});

test('LongTexts_OfTheTextPages_FitOnePacketOfTheDebugger', () => {
  // The debugger sends a value of at most 1 MiB, and one packet holds the text and the other properties of its control.
  // A text page that grows over the limit cannot be compared any more; a row then needs another check.
  const room = 1024 * 1024 - 64 * 1024;
  for (const file of ['content/text/en.json', 'content/text/expanded.json']) {
    const {rows} = authored(file), source = fs.readFileSync(path.join(gameRoot, file), 'utf8');
    // The page writes "ID: row" with an empty line between two rows, where the file has a comma and an indentation.
    const written = Buffer.byteLength(inspection.rawValue(source, ['rows']))
      + rows.reduce((total, {id}) => total + id.length + ': \n\n'.length - ',\n    '.length, 0);
    assert(written < room, file + ' ' + written);
  }
});
