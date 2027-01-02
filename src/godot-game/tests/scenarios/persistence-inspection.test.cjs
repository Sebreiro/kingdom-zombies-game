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
const survivors = require('./survivors-inspection.cjs');
const {loadCatalog, select} = require('../../tools/game-tests/catalog.cjs');
const {groupLimit, limitMarginMs, maximumBudgetMs} = require('../../tools/game-tests/scenario-group.cjs');

const repository = path.resolve(__dirname, '../../../..');
const gameRoot = path.join(repository, 'src/godot-game/game');
const texts = 'UIH.UI-TEXT-STATUS.';
const fields = 'UIH.DATA-TEXT-INSPECTOR.';
const sounds = 'UIH.AUDIO-AUDITION.';
const handoff = require('../../tools/asset-pipeline/handoff.json')['9'];
const {decode, encode} = require('../../tools/asset-pipeline/native-observer.cjs');
const actions = 'assets/audio/actions.wav', ambience = 'assets/audio/interface-ambience.wav';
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
// The source with its joined literals put together again and one space for each gap, so a line break splits nothing.
const literals = (...names) => names.map(sourceFile).join('\n').replace(/"\s*\+\s*"/g, '').replace(/\s+/g, ' ');

// A checkout in the system temporary folder: the authored files, and a prepared project whose two sound banks hold a few
// bytes, because the driver only takes them away and puts them back.
function checkout(t) {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-persistence-inspection-'));
  t.after(() => fs.rmSync(root, {recursive: true, force: true}));
  fs.mkdirSync(path.join(root, 'src/godot-game/game'), {recursive: true});
  fs.cpSync(path.join(gameRoot, 'content'), path.join(root, 'src/godot-game/game/content'), {recursive: true});
  for (const bank of [actions, ambience]) {
    fs.mkdirSync(path.dirname(path.join(root, 'prepared', bank)), {recursive: true});
    fs.writeFileSync(path.join(root, 'prepared', bank), bank);
  }
  return root;
}

const categories = ['Characters', 'Items', 'Buildings/world', 'UI', 'Data/text', 'Audio', 'Register', 'Known issues'];
const states = ['empty', 'loading', 'error', 'populated', 'partial', 'overflow', 'zero-one-many', 'long-text'];
// The routes of a sound entry in the order of its menu, and whether all its variants lie in the first bank.
function routes(resource) {
  const first = new Set(authored('content/packs/audio-actions.json').samples.map(sample => sample.id));
  return authored('content/audio/events.json').events.filter(entry => entry.category === resource)
    .flatMap(entry => entry.routes).map(route => ({...route, first: route.variants.every(id => first.has(id))}))
    .sort((a, b) => a.id < b.id ? -1 : 1);
}
const samplesOf = file => authored(file).samples.map(sample => sample.id);
// What each menu of the hub offers. The sound page lists the routes of the opened entry.
const menus = {
  '/Navigation/Category': () => categories,
  '/DataText/Body/Choices/State': () => states,
  '/DataText/Body/Choices/TextLength': () => ['English', 'Expanded replacement'],
  '/DataText/Body/Choices/Sample': () => samplesOf('content/compatibility/appearance-layout.json'),
  '/Audio/Content/Event': resource => routes(resource).map(route => route.id),
  '/Audio/Content/CurrentState': () => authored('content/fixtures/audio-states.json').states.map(state => state.id),
  '/Selectors/Canvas': () => ['1280 × 720', '1920 × 1080'],
  '/Selectors/Scale': () => ['80% UI', '100% UI', '150% UI'],
  '/Selectors/View': () => ['Fit to window', '1:1 pan'],
  '/ResourcePreview/Controls/State': () => samplesOf('content/ui/legacy-stash-targets.json')
    .filter(id => id.startsWith('target.')),
  '/InspectionControls/State': () => samplesOf('content/ui/map-spectator-warnings.json'),
};
const menuOf = (node, resource) => Object.entries(menus).find(([end]) => node.endsWith(end))?.[1](resource) ?? [];

// A session that records what a driver sends. A menu offers `menuOf` its node; its choice follows the Down taps.
// `shown` answers the values that a step reads itself, by the end of the node and the property.
function mockedSession(events, checkpoint, shown = {}) {
  const selected = new Map();
  let opened = null, downs = 0, held = false;
  const offered = node => menuOf(node, typed(events).at(-1));
  const driver = {
    async click(node, options) { events.push(['click', node, options]); opened = node; downs = 0; },
    async tap(key) {
      events.push([held ? 'chord' : 'tap', key]);
      if (key === 40) downs++;
      if (key === 13) {
        selected.set(opened, downs - 1);
        events.push(['chosen', opened, offered(opened)[downs - 1]]);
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
      // requireColumn reads sizes and positions; the control column lies left of the library.
      const vector = values => ({type: 5, values});
      const labels = new Map([...new Set(reads.map(({node}) => node))].map(node => [node, offered(node)]));
      return {values: reads.map(({node, property}) => ({value: property === 'selected' ? selected.get(node) ?? 0
        : property === 'size' ? vector(node.endsWith('/Surface') ? [697, 290] : [100, 40])
        : property === 'position' ? vector(node.endsWith('/ResourcePreview/Art') ? [280, 8] : [0, 0])
        : shown[node.split('/').at(-1) + '.' + property]
          ?? labels.get(node)[Number(/^popup\/item_(\d+)\/text$/.exec(property)?.[1])] ?? null}))};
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
  const limit = 1024 * 1024, room = limit - 20 * 1024;
  assert.equal(decode(encode('x'.repeat(room))).length, room, 'the reader of the packets takes such a text');
  assert.throws(() => decode(encode('x'.repeat(limit + 1))), /DEBUG_STRING_LIMIT/);
  for (const file of ['content/text/en.json', 'content/text/expanded.json']) {
    const {rows} = authored(file), source = fs.readFileSync(path.join(gameRoot, file), 'utf8');
    // The page writes "ID: row" with an empty line between two rows, where the file has a comma and an indentation.
    const written = Buffer.byteLength(inspection.rawValue(source, ['rows']))
      + rows.reduce((total, {id}) => total + id.length + ': \n\n'.length - ',\n    '.length, 0);
    assert(written < room, file + ' ' + written);
  }
});

// The sound rows and the mixed rows.
const stateOf = (t, session) => inspectionState(checkout(t), session);
const rowOf = (t, id) => inspection.recipes.get(id)(stateOf(t));
const files = {events: 'content/audio/events.json', states: 'content/fixtures/audio-states.json',
  packs: ['content/packs/audio-actions.json', 'content/packs/audio-interface-ambience.json']};
const soundState = id => authored(files.states).states.find(state => state.id === id).loops;
const warning = 'warning.day-night-retaliation-assault.retaliation';
const mutedLine = 'Muted · Sound muted · time 1.25s\nCritical visual warning: '
  + 'Retaliation warning — prepare camp defenses. · camp-warning';

test('SoundAndMixedRows_EachRow_SendsItsStepsInOrder', async t => {
  const category = name => ['Category', name];
  const rows = {
    'heldout.H19': [['UI-25', 'AU-01'], [category('UI'), ['Canvas', '1280 × 720'], ['Scale', '80% UI'],
      ['View', 'Fit to window'], ['Canvas', '1920 × 1080'], ['Scale', '150% UI'], ['View', '1:1 pan'], category('Audio')]],
    'heldout.H20': [['UI-15'], [category('UI'), ['State', 'target.overlap']]],
    'heldout.H22': [['TXT-02'], [category('Data/text'), ['TextLength', 'English'], ['TextLength', 'Expanded replacement'],
      ['State', 'long-text']]],
    'heldout.H23': [['UI-20'], [category('UI'), ['State', 'map.expanded'], ['State', 'spectator.follow'],
      ['State', 'map.expanded']]],
    'heldout.H24': [['DT-01', 'AU-01'], [category('Data/text'), ['TextLength', 'English'], ['TextLength', undefined],
      category('Audio')]],
    'heldout.H25': [['AU-21', 'DT-24'], [category('Audio'), ['Event', 'portal.active-spawn.open'],
      ['CurrentState', 'day-fire'], ['CurrentState', 'night-wind'], ['CurrentState', 'day-fire'], category('Data/text'),
      ...['current', 'legacy', 'current', 'legacy'].map(name => ['Sample', 'compatibility.' + name])]],
    'heldout.H26': [['AU-20'], [category('Audio'), ['Event', warning], ['CurrentState', 'quiet'],
      ['CurrentState', 'day-fire'], ['CurrentState', 'night-wind'], ['CurrentState', 'portal']]],
    [sounds + 'empty']: [['AU-NO-DATA'], [category('Audio')]],
    [sounds + 'loading']: [['AU-01'], [category('Audio')]],
    [sounds + 'error']: [['AU-01', 'AU-18'], [category('Audio'), category('Audio')]],
    [sounds + 'partial']: [['AU-16'], [category('Audio')]],
    [sounds + 'overflow']: [['AU-20'], [category('Audio'), ['Event', warning]]],
    [sounds + 'zero-one-many']: [['AU-22', 'AU-18', 'AU-NO-DATA'], Array(3).fill(category('Audio'))],
    [sounds + 'long-text']: [['AU-01'], [category('Audio')]],
  };
  assert.equal(Object.keys(rows).length, 14);
  for (const [id, [searched, entries]] of Object.entries(rows)) {
    await t.test(id, async () => {
      const events = [];
      const [record] = await inspection.cases['asset-pipeline.' + id](stateOf(t,
        mockedSession(events, undefined, {'Status.text': mutedLine})));
      assert.deepEqual(typed(events), searched);
      assert.deepEqual(chosen(events), entries);
      const {stimulus, expected} = JSON.parse(fs.readFileSync(record, 'utf8'));
      assert(stimulus.authored.length > 0);
      for (const row of stimulus.authored) assert.deepEqual(row, authoredFile(row.path));
      const plays = id.startsWith(sounds) || searched.some(resource => resource.startsWith('AU-'));
      assert.equal(stimulus.listening, plays ? 'not judged here, phase 10' : undefined);
      assert(expected.every(step => step.checks.length > 0));
      // A sound that a row starts is stopped before the row leaves the sound page.
      if (['heldout.H25', 'heldout.H26'].includes(id)) {
        const stopped = expected.findIndex(step => step.id === 'stop-all');
        assert.deepEqual(expected[stopped].checks.map(row => [row.property, row.value]),
          [['metadata/loops', ''], ['metadata/players', 0]]);
        assert(expected.slice(stopped + 1).every(step => !/play|restore|change/.test(step.id)), id);
      }
    });
  }
});

test('SoundRows_PresentCatalog_CountRoutesAndBanksFromTheFiles', async t => {
  const count = step => value(step.checks, '/Content/Event', 'item_count');
  await t.test('one, many and none', async () => {
    const {steps: [one, many, none]} = await rowOf(t, sounds + 'zero-one-many');
    assert.deepEqual([count(one), count(many)], [routes('AU-22').length, routes('AU-18').length]);
    assert.equal(count(one), 1);
    assert(count(many) > 1);
    assert.equal(value(none.checks, '/Browser/Resources', 'item_count'), 0);
    assert(none.checks.some(row => row.node.endsWith('/Current/AudioPreview') && row.match === 'absent'));
  });
  await t.test('without the second bank only the routes of the first one are offered', async () => {
    const {steps: [step], stimulus} = await rowOf(t, sounds + 'partial');
    const kept = routes('AU-16').filter(route => route.first), lost = routes('AU-16').filter(route => !route.first);
    assert(kept.length > 0 && lost.length > 0);
    assert.equal(count(step), kept.length);
    for (const [index, {id}] of kept.entries()) {
      assert.equal(value(step.checks, '/Content/Event', 'popup/item_' + index + '/text'), id);
    }
    const details = step.checks.filter(row => row.node.endsWith('/Details')).map(row => row.value);
    for (const {id} of lost) assert(details.includes('value ' + id + ' — missing or invalid sample binding'), id);
    assert.deepEqual(JSON.parse(details.at(-1)).id, kept[0].id);
    assert.equal(value(step.checks, '/Content/Play', 'disabled'), false);
    assert.deepEqual(stimulus.changed, {path: ambience, original: sha256(ambience), prepared: null});
  });
  await t.test('without the first bank its page names the file and the other page still works', async () => {
    const {steps: [failed, other], stimulus} = await rowOf(t, sounds + 'error');
    assert(routes('AU-01').every(route => route.first) && routes('AU-18').every(route => !route.first));
    assert.equal(value(failed.checks, '/Summary/Status', 'text'),
      'Error — AU-01 — Unavailable — audio data; choose Recheck resources');
    assert.equal(value(failed.checks, '/Content/Details', 'text'), actions + ', field bytes, value read — missing PCM bank');
    assert.equal(value(failed.checks, '/Preview/Failures', 'text'),
      'res://' + actions + ', field bytes, value read — missing or oversized resource');
    assert.deepEqual([failed, other].map(step => [count(step), value(step.checks, '/Content/Play', 'disabled')]),
      [[0, true], [routes('AU-18').length, false]]);
    assert.deepEqual(stimulus.changed, {path: actions, original: sha256(actions), prepared: null});
  });
  await t.test('the long page is scrolled and its last route is shown', async () => {
    const {steps: [, scrolled, last]} = await rowOf(t, sounds + 'overflow');
    assert.deepEqual(scrolled.checks.map(row => [row.property, row.value ?? row.match]),
      [['scroll_vertical', 'positive-count'], ['clip_contents', true]]);
    const {first, ...authoredRoute} = routes('AU-20').at(-1);
    assert.equal(first, false);
    assert.deepEqual(JSON.parse(last.checks[0].value), authoredRoute);
  });
  await t.test('the details are readable text with their source', async () => {
    const {steps: [{checks}]} = await rowOf(t, sounds + 'long-text');
    assert.deepEqual(['wrap_mode', 'editable', 'selecting_enabled'].map(name => value(checks, '/Content/Details', name)),
      [1, false, true]);
    const [route, source, end] = checks.slice(-3).map(row => row.value);
    assert.equal(JSON.parse(route).id, routes('AU-01')[0].id);
    assert.equal(source, '\nSource ');
    assert(end.endsWith('listening, loop seams and final mix remain04-32/33.'));
  });
});

test('SoundRows_RemovedBank_ComesBackAfterAFailedStep', async t => {
  for (const [suffix, bank] of [['error', actions], ['partial', ambience]]) {
    await t.test(suffix, async () => {
      const root = checkout(t), file = path.join(root, 'prepared', bank), original = fs.readFileSync(file);
      let removed = false;
      const state = inspectionState(root, mockedSession([], () => {
        removed = !fs.existsSync(file);
        throw new Error('RENDERED_NATIVE_SETTLE mocked');
      }));
      await assert.rejects(inspection.cases['asset-pipeline.' + sounds + suffix](state), /mocked/);
      assert(removed, 'the hub ran the step without the bank');
      assert.deepEqual(fs.readFileSync(file), original);
      await inspection.reset(state);
      assert.deepEqual(fs.readFileSync(file), original);
    });
  }
});

test('MixedRows_AuthoredFiles_GiveEveryExpectedValue', async t => {
  const soundValue = (step, name) => value(step.checks, '/Audio/Content', 'metadata/' + name);
  await t.test('H19: both ends of the supported sizes and the two sound limits', async () => {
    const {stimulus, steps: [, small, large, limits]} = await rowOf(t, 'heldout.H19');
    const {samples, supportedEndpoints} = authored('content/ui/settings-errors.json');
    assert(supportedEndpoints);
    for (const [step, line, percent] of [[small, '1280 × 720 / 80% UI · Fit to window', 80],
      [large, '1920 × 1080 / 150% UI · 1:1 inspection — pan locally', 150]]) {
      assert.equal(value(step.checks, '/Frame/Endpoint', 'text'), line);
      assert.equal(value(step.checks, '/Extent/Canvas', 'metadata/ui_percent'), percent);
      const long = value(step.checks, '/Content/Expanded', 'text');
      assert.equal(long, samples.find(sample => sample.id === 'settings.ready').expanded);
      assert(long.length > 800);
    }
    assert.match(stimulus.scope, /samples of the inspection hub\. The game has no setting for the scale/);
    const {defaults, configurableFields} = authored(files.events);
    assert.deepEqual([defaults.gameplayConcurrentLimit, defaults.repeatedEffectLimit], [24, 4]);
    for (const [name, maximum] of [['gameplayConcurrentLimit', 128], ['repeatedEffectLimit', 24]]) {
      assert.deepEqual(['value', 'min_value', 'max_value'].map(key => value(limits.checks, '/Content/' + name, key)),
        [defaults[name], 1, maximum]);
      assert.equal(configurableFields[name].maximum, maximum);
    }
    const panel = literals('AudioPanel.cs');
    assert(panel.includes('MinValue = 1, MaxValue = name is "gameplayConcurrentLimit" ? 128 : 24, Step = 1, '
      + 'Value = name is "gameplayConcurrentLimit" ? 24 : 4'));
  });
  await t.test('H20: three targets with one name stay three targets', async () => {
    const {steps: [, {checks}]} = await rowOf(t, 'heldout.H20');
    assert.deepEqual(checks.filter(row => row.node.endsWith('/Identity')).map(row => row.value),
      ['Alex · npc-alex · npc', 'Alex · corpse-alex · corpse', 'Alex · pile-alex · ground']);
    for (const id of ['npc-alex', 'corpse-alex', 'pile-alex']) {
      assert.deepEqual(checks.filter(row => row.node.endsWith('/' + id)).map(row => [row.property, row.value]),
        [['metadata/resource_id', id], ['metadata/resource_id', id]]);
    }
    assert.equal(value(checks, '/Targets/Selector', 'text'), 'Overlapping target selector · Selected corpse-alex');
    assert.equal(value(checks, '/Surface/Warning', 'text'), 'World continues. Selected corpse-alex remains distinct from '
      + 'npc-alex and pile-alex despite equal names and overlapping regions.');
  });
  await t.test('H22: the longer texts keep their IDs and placeholders', async () => {
    const {steps: [, english, expanded, long]} = await rowOf(t, 'heldout.H22');
    for (const [step, file] of [[english, 'content/text/en.json'], [expanded, 'content/text/expanded.json']]) {
      const shown = step.checks.slice(1).map(row => row.value);
      assert.deepEqual(shown.map(row => row.slice(0, row.indexOf(': '))), ['binding.interact', 'count.items']);
      for (const row of shown) {
        const entry = JSON.parse(row.slice(row.indexOf(': ') + 2));
        assert.deepEqual(entry, authored(file).rows.find(({id}) => id === entry.id));
        assert.match(entry.text, /\{(?:binding|count)\}/);
      }
    }
    assert(value(long.checks, '/Body/Detail', 'text').startsWith('Élodie · Jérôme · İpek · Zoë\n'));
  });
  await t.test('H23: four players, two buildings and one message, and the second look equals the first', async () => {
    const {stimulus, steps: [, first, follow, second]} = await rowOf(t, 'heldout.H23');
    assert.deepEqual(second.checks, first.checks);
    const marks = (step, kind, property) => step.checks.filter(row => row.node.endsWith('/' + kind)
      && row.property === property).map(row => row.value);
    for (const step of [first, follow]) {
      assert.deepEqual(marks(step, 'players', 'metadata/resource_id'), [1, 2, 3, 4].map(slot => 'player-' + slot));
      assert.deepEqual(marks(step, 'players', 'text').map(line => [line.slice(0, 2), line.split(' · Quantity ')[1]]),
        [['P1', '1'], ['P2', '2'], ['P3', '3'], ['P4', '4']]);
      assert.deepEqual(step.checks.filter(row => row.match === 'child-count').map(row => row.value), [4, 2, 1]);
      assert(step.checks.filter(row => row.childIndex !== undefined).every(row => row.childClass === 'Label'));
    }
    assert.equal(value(first.checks, '/Content/Follow', 'text'), 'Spectator following P1 · Élodie · square');
    assert.equal(value(follow.checks, '/Content/Follow', 'text'), 'Spectator following P2 · Jérôme · triangle');
    // The row names the check that shows the other order without a window.
    const cases = fs.readFileSync(path.join(repository, 'src/godot-game/tools/asset-pipeline/cases/ui-camp.cjs'), 'utf8');
    assert(stimulus.order.includes('layouts.map-warnings') && cases.includes("registerCase('layouts.map-warnings'"));
    assert(cases.includes("H23:['independent-definitions','independent-events','both']"));
  });
  await t.test('H24: a number, its unit and its range, and the numbers of a sound', async () => {
    const {stimulus, steps: [, number, media]} = await rowOf(t, 'heldout.H24');
    const field = JSON.parse(number.checks[1].value.split(' / source refs:\n')[1]);
    assert.equal(field.id, stimulus.field);
    assert.equal(field.type, 'number');
    assert(field.unit.length > 0 && Number.isFinite(field.allowed.minimum) && Number.isFinite(field.allowed.maximum));
    assert.equal(field.default, authored('content/config/run.json')[field.path.slice(1)]);
    const [route, bank, sample] = media.checks.slice(-3).map(row => JSON.parse(row.value));
    assert.equal(route.id, routes('AU-01')[0].id);
    assert.equal(sample.id, route.variants[0]);
    for (const measured of [route.gainLinear, route.cooldownMilliseconds, bank.rate, sample.frames]) {
      assert(Number.isFinite(measured));
    }
  });
  await t.test('H25: one short sound is counted once and the loops follow the state', async () => {
    const {steps} = await rowOf(t, 'heldout.H25');
    const byId = Object.fromEntries(steps.map(step => [step.id, step]));
    assert.equal(routes('AU-21').find(route => route.id === byId['play-short-sound'].checks[1].value).lifecycle.mode,
      'one-shot');
    assert.equal(soundValue(byId['play-short-sound'], 'one_shots'), 1);
    for (const [id, state] of [['restore-day-fire-1', 'day-fire'], ['restore-night-wind-2', 'night-wind'],
      ['restore-day-fire-3', 'day-fire']]) {
      assert.deepEqual(['loops', 'players', 'one_shots'].map(name => soundValue(byId[id], name)),
        [soundState(state).toSorted().join(','), 2, 1], id);
    }
    const [legacy, now] = authored('content/compatibility/appearance-layout.json').samples;
    for (const [id, sample] of [['open-dt-24', legacy], ['next-sample', now], ['first-sample-again', legacy],
      ['next-sample-again', now], ['first-sample-at-last', legacy]]) {
      const checks = byId[id].checks.filter(row => row.node.includes('/DataText/CurrentLoops/Audio/Content'));
      assert.deepEqual(checks.map(row => row.value), [sample.loops.toSorted().join(','), sample.loops.length, 0], id);
    }
    assert.notDeepEqual(legacy.loops, now.loops);
  });
  await t.test('H26: only the last state sounds and the muted warning is readable', async () => {
    const events = [];
    const [record] = await inspection.cases['asset-pipeline.heldout.H26'](stateOf(t,
      mockedSession(events, undefined, {'Status.text': mutedLine})));
    const {stimulus, expected} = JSON.parse(fs.readFileSync(record, 'utf8'));
    assert.deepEqual(stimulus.observed.map(({value: line}) => line), [mutedLine]);
    assert.equal(soundValue(expected.find(step => step.id === 'change-states-quickly'), 'loops'),
      soundState('portal').join());
    assert.equal(authored(files.states).warnings[warning], 'Retaliation warning — prepare camp defenses.');
    for (const wrong of [mutedLine.replace('Muted · Sound muted', 'Playing'), mutedLine.replace('camp defenses', 'camp')]) {
      await assert.rejects(inspection.cases['asset-pipeline.heldout.H26'](stateOf(t,
        mockedSession([], undefined, {'Status.text': wrong}))), /INSPECTION_OBSERVATION .*Status/);
    }
  });
});

test('SoundAndInterfacePages_Sources_WriteEveryExpectedSentence', () => {
  const pages = [
    [inspection.soundTexts, ['InspectionRoot.cs', 'AudioPreview.cs', 'AudioPanel.cs']],
    [inspection.libraryTexts, ['InventoryScenes.cs', 'InventoryLegacyScenes.cs', 'CampMapView.cs']],
  ];
  for (const [sentences, names] of pages) {
    const source = literals(...names);
    for (const [name, sentence] of Object.entries(sentences)) {
      // The count line and the failure line are put together from a number or a file and a sentence.
      const written = JSON.stringify(sentence).slice(1, -1).replace(/^0 results/, '')
        .replace(/^, field bytes, value read — /, '');
      assert(source.includes(written), name + ' ' + written);
    }
  }
  const source = literals('InspectionRoot.cs', 'InspectionBrowser.cs', 'SessionLayouts.cs', 'InventoryScenes.cs');
  for (const written of ['native + ", field bytes, value read — " + error.Message', '" results"',
    ': "Error — " + id + " — " + status', 'width + " × " + height + " / " + percent + "% UI · "',
    '"Fit to window" : "1:1 inspection — pan locally"', '"Selected · "']) assert(source.includes(written), written);
  assert(literals('AudioJson.cs').includes('file + ", field " + field + ", value " + value + " — " + reason'));
});

test('ObservedNodes_AllRows_AreNamedByTheHub', async t => {
  const folder = path.join(gameRoot, 'inspection');
  const source = fs.readdirSync(folder, {recursive: true, withFileTypes: true})
    .filter(entry => entry.isFile() && /\.(?:cs|tscn)$/.test(entry.name))
    .map(entry => fs.readFileSync(path.join(entry.parentPath, entry.name), 'utf8')).join('\n');
  // These names come from the authored files or from a variable of the page.
  const data = new Set(['Bindings', 'npc-alex', 'corpse-alex', 'pile-alex', 'players', 'defenses', 'Stopall',
    'gameplayConcurrentLimit', 'repeatedEffectLimit', '_v_scroll']);
  const nodes = new Set();
  for (const id of handoff) {
    const events = [];
    await inspection.cases['asset-pipeline.' + id](stateOf(t, mockedSession(events, step => {
      for (const row of step.checks) nodes.add(row.node);
    }, {'Status.text': mutedLine, 'Detail.scroll_horizontal': 8192})));
    for (const [kind, node] of events) if (kind === 'click') nodes.add(node);
  }
  for (const segment of new Set([...nodes].flatMap(node => node.split('/').slice(3)))) {
    assert(data.has(segment) || source.includes('[node name="' + segment + '"')
      || new RegExp('(?:Name = |name: |text: )"' + segment + '"').test(source), segment);
  }
});

test('Rows_Handoff9_AreTheExactTwentyNineOfTheRegister', () => {
  assert.equal(handoff.length, 29);
  assert.deepEqual([...inspection.recipes.keys()], handoff);
  assert.deepEqual(Object.keys(inspection.cases), handoff.map(id => 'asset-pipeline.' + id));
  assert.deepEqual(Object.values(Object.groupBy(handoff, id => id.slice(0, id.lastIndexOf('.')))).map(rows => rows.length),
    [7, 7, 8, 7]);
  assert.equal(inspection.close, survivors.close);
  assert.equal(inspection.reset, survivors.reset);
  const source = fs.readFileSync(path.join(__dirname, 'persistence-inspection.cjs'), 'utf8');
  assert.match(source, /processes\.timeBudget\(budgetMs\(context\.selectedCases\), controller\.signal\)/);
  assert.match(source, /assert\.deepEqual\(\[\.\.\.ordered\.keys\(\)\], handoff, 'exact persistence hand-off recipes'\);/);
});

test('Budget_BothGroups_StayBelowTheLimitOfOneSession', () => {
  const catalog = loadCatalog(repository);
  const group = name => select(catalog, {mode: 'group', value: 'persistence.inspection.' + name}).selected.map(row => row.id);
  const data = group('data'), audio = group('audio');
  assert.deepEqual([...data, ...audio].toSorted(), Object.keys(inspection.cases).toSorted(), 'both groups are the register');
  for (const [rows, count, whole] of [[data, 15, 1_620_000], [audio, 14, 2_570_000]]) {
    assert.equal(rows.length, count);
    assert.equal(inspection.budgetMs(rows), whole);
    assert(whole < maximumBudgetMs);
    assert.equal(groupLimit(inspection, rows), whole + limitMarginMs);
  }
  for (const [id, one] of [[texts + 'empty', 160_000], [fields + 'overflow', 190_000], [sounds + 'empty', 180_000],
    [sounds + 'error', 220_000], ['heldout.H19', 270_000], ['heldout.H25', 310_000]]) {
    assert.equal(inspection.budgetMs(['asset-pipeline.' + id]), one, id);
  }
  for (const id of [texts + 'long-text', sounds + 'populated', 'heldout.H14']) {
    assert.throws(() => inspection.budgetMs(['asset-pipeline.' + id]), /INSPECTION_BUDGET_CASE/);
  }
  assert.throws(() => inspection.budgetMs([]), /INSPECTION_BUDGET_SELECTION/);
});
