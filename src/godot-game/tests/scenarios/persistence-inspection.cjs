'use strict';

// Inspection hub driver of the hand-off rows of phase 9: the text and data pages, the sound page and seven mixed checks.
// The lifecycle follows campaign-inspection.cjs; close and reset are the exports of survivors-inspection.cjs. Each recipe
// opens a kept hub resource with real input and compares what its page writes with the authored file.
// No row says how something sounds: listening belongs to phase 10.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const handoff = require('../../tools/asset-pipeline/handoff.json')['9'];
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
const textFamily = 'UIH.UI-TEXT-STATUS.';
const dataFamily = 'UIH.DATA-TEXT-INSPECTOR.';
const soundFamily = 'UIH.AUDIO-AUDITION.';
const mixedFamily = 'heldout.';

// First values, taken from the measured rows of the phases 6 to 8 with a reserve. Plan 09-23 measures the rows and sets
// each to 1.4 times its slowest pass, rounded up to 10 s, at least 60 s.
const caseAllowanceMs = {[textFamily + 'overflow']: 120_000, [dataFamily + 'overflow']: 120_000,
  [soundFamily + 'error']: 150_000, [soundFamily + 'partial']: 150_000, [soundFamily + 'zero-one-many']: 150_000,
  [mixedFamily + 'H25']: 240_000, [mixedFamily + 'H26']: 240_000};
const familyAllowanceMs = {[textFamily]: 90_000, [dataFamily]: 90_000, [soundFamily]: 110_000, [mixedFamily]: 200_000};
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
const data = current + '/DataText/Body';
const detail = data + '/Detail';
const failures = preview + '/Failures';
const soundScroll = current + '/AudioPreview/Audio';
const sound = soundScroll + '/Content';
const resource = current + '/ResourcePreview';
const libraryScroll = resource + '/Art/LibraryScroll';
const library = libraryScroll + '/Surface';
const check = (node, property, value) => ({node, property, value, match: 'equal'});
const includes = (node, property, value) => ({node, property, value, match: 'contains'});
const exists = node => ({node, property: null, match: 'present'});
const absent = node => ({node, property: null, match: 'absent'});
const text = (node, value) => check(node, 'text', value);
const positive = (node, property) => ({node, property, match: 'positive-count'});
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

// The authored files that a recipe relies on, read at the moment of the run.
function authored(root, ...files) {
  const read = files.map(file => {
    const bytes = fs.readFileSync(path.join(root, 'src/godot-game/game', file));
    return {file, bytes, source: bytes.toString('utf8')};
  });
  return {stimulus: {authored: read.map(({file, bytes}) => ({path: file, sha256: hash(bytes)}))},
    documents: read.map(({source}) => ({source, value: JSON.parse(source)}))};
}

// The text of one value as it stands in its JSON file. The pages show these original bytes and not a new formatting.
function rawValue(source, keys) {
  let at = 0;
  const space = () => { while (/\s/.test(source[at])) at++; };
  const string = () => {
    const from = at++;
    while (source[at] !== '"') at += source[at] === '\\' ? 2 : 1;
    return JSON.parse(source.slice(from, ++at));
  };
  function value(wanted) {
    space();
    const from = at, object = source[at] === '{';
    let found = null;
    if (object || source[at] === '[') {
      const end = object ? '}' : ']';
      at++;
      space();
      for (let index = 0; source[at] !== end; index++) {
        const key = object ? string() : index;
        space();
        if (object) at++;
        const inside = value(wanted?.length && wanted[0] === key ? wanted.slice(1) : null);
        found ??= inside;
        space();
        if (source[at] === ',') { at++; space(); }
      }
      at++;
    } else if (source[at] === '"') string();
    else while (at < source.length && !/[\s,\]}]/.test(source[at])) at++;
    return wanted?.length === 0 ? source.slice(from, at) : found;
  }
  const raw = value(keys);
  assert(raw !== null, 'INSPECTION_AUTHORED_VALUE ' + keys.join('/'));
  return raw;
}

// Reads a value in the step itself until it holds, and keeps it in the record of the row. Only for a value that no
// checkpoint can compare, because two looks at it must be equal there.
async function observe(seen, owner, node, property, holds) {
  let value;
  for (let look = 0; look < 20; look++) {
    value = (await owner.inspect([{node, property}])).values[0]?.value;
    if (holds(value)) {
      seen.push({node, property, value});
      return;
    }
  }
  assert.fail('INSPECTION_OBSERVATION ' + node + ' ' + property + ' observed=' + JSON.stringify(value));
}

// Every sentence that a page builds itself and a recipe compares. A self-test finds each one in the source of its page.
const dataTexts = {
  empty: 'No fields available. Choose another definition.\n0 results',
  loading: ['Loading ', '…\nPrevious candidate is not current.'],
  error: 'Missing definition TXT-unknown: content/text/en.json, field /rows/TXT-unknown. No substitute is used. '
    + 'Restore the exact definition, then choose Recheck resources.',
  partial: 'Partial data: available definitions remain usable.\nMissing definition TXT-unknown: content/text/en.json, '
    + 'field /rows/TXT-unknown.\n',
  host: 'Host balance — shared by the run\n',
  local: 'Local preferences — this player only; ',
  source: 'Source: ',
  meaning: '\nMeaning / unit / shipped default / allowed / dependencies / source refs:\n',
  binding: '\nCurrent binding example: ',
};

// DataTextPane.Project writes the first line of the page: the ID, the state and a fixed status.
const identity = (resource, state) => includes(data + '/Identity', 'text', resource + ' · ' + state + ' · ');
const openData = (resource, checks = []) => resourceStep('open-' + resource.toLowerCase(), 'Data/text', resource,
  [identity(resource, 'populated'), ...checks]);
const dataState = (resource, state, checks) => ({id: 'show-' + state, control: data + '/Choices/State',
  checks: [subject(resource), identity(resource, state), ...checks],
  async drive(driver) { await choose(driver, this.owner, data + '/Choices/State', state); }});

const packFile = 'content/packs/text-data.json';
const englishFile = 'content/text/en.json';
const expandedFile = 'content/text/expanded.json';
const preferencesFile = 'content/config/local-preferences.json';

// The fields in the order in which DataTextSource.Fields adds them to the menu, with the place of each in its file.
function dataFields(root) {
  const {bindings} = authored(root, packFile).documents[0].value;
  return bindings.filter(({path: file}) => file.includes('/schema/')).flatMap(({path: file}) =>
    authored(root, file).documents[0].value.files.flatMap((row, index) => row.fields.map((field, place) =>
      ({document: file, keys: ['files', index, 'fields', place], file: row.path, field}))));
}

// The page of a definition opens at the first field of its own file.
function openedField(root, resource) {
  const fields = dataFields(root);
  const ids = new Map();
  const index = fields.findIndex(({file}) => {
    if (!ids.has(file)) ids.set(file, authored(root, file.slice('src/godot-game/'.length)).documents[0].value.id);
    return ids.get(file) === resource;
  });
  assert(index >= 0, 'INSPECTION_DATA_FIELD ' + resource);
  return {fields, index};
}

// What DataTextSource.Current writes for one field.
const fieldText = (root, {document, keys, file}) => dataTexts.source + file + dataTexts.meaning
  + rawValue(authored(root, document).documents[0].source, keys);

// A catalog text as DataTextSource.Format fills it.
function format(root, id, count) {
  const [{value: english}, {value: preferences}] = authored(root, englishFile, preferencesFile).documents;
  const row = english.rows.find(entry => entry.id === id);
  const written = row.plural ? row.plural[count === 0 ? 'zero' : count === 1 ? 'one' : 'other'] : row.text;
  const keys = row.bindingRef && preferences.bindings.find(entry => entry.action === row.bindingRef).defaults;
  return written.replaceAll('{count}', String(count)).replaceAll('{binding}', keys ? keys.join(' / ') : '{binding}');
}

// The documentation of all fields is longer than the 1 MiB that the debugger sends for one value, so the page of this
// state cannot be compared as a text. Its last line is 2,048 letters without a break: Ctrl and End must move the view
// so far to the right that each letter has at least 4 pixels.
const overflowLetters = 2048, letterPixels = 4;
const reachEnd = seen => ({id: 'reach-the-end', control: detail, checks: [positive(detail, 'scroll_horizontal'),
  check(detail, 'wrap_mode', 0)], async drive(driver) {
  await driver.click(detail);
  await driver.hold(17);
  try { await driver.tap(35); }
  finally { await driver.release(17); }
  await observe(seen, this.owner, detail, 'scroll_horizontal', value => value >= overflowLetters * letterPixels);
}});

// The files, the steps and the values that only a step can read, of each state that the page offers.
const dataStates = {
  empty: resource => [dataState(resource, 'empty', [text(detail, dataTexts.empty)])],
  loading: resource => [dataState(resource, 'loading', [text(detail, dataTexts.loading.join(resource))])],
  error: resource => [dataState(resource, 'error', [text(detail, dataTexts.error)])],
  // The page opens in this state, so another one is shown first.
  populated: (resource, root) => [...dataStates.empty(resource), dataState(resource, 'populated', [
    check(detail, 'wrap_mode', 1), includes(detail, 'text', dataTexts.host + dataTexts.local),
    includes(detail, 'text', resource.startsWith('TXT-')
      ? dataTexts.binding + format(root, 'binding.interact', 1)
      : fieldText(root, (({fields, index}) => fields[index])(openedField(root, resource))))])],
  partial: resource => [dataState(resource, 'partial', [
    includes(detail, 'text', dataTexts.partial + dataTexts.host + dataTexts.local)])],
  overflow: (resource, root, seen) => [dataState(resource, 'overflow', [check(detail, 'wrap_mode', 0)]), reachEnd(seen)],
  'zero-one-many': (resource, root) => [dataState(resource, 'zero-one-many', [
    text(detail, [0, 1, 240].map(count => format(root, 'count.items', count)).join('\n') + '\n'
      + format(root, 'binding.interact', 1))])],
  'long-text': (resource, root) => {
    const {fixtures} = authored(root, expandedFile).documents[0].value;
    return [dataState(resource, 'long-text', [check(detail, 'wrap_mode', 1), check(detail, 'editable', false),
      check(detail, 'selecting_enabled', true), text(detail, [fixtures.accentedNames.join(' · '), fixtures.multiline,
        fixtures.longId, fixtures.glyphStatus].join('\n'))])];
  },
};

// The text family has no row for the long text: rendered-contracts.cjs has it for an earlier owner.
for (const [family, resource] of [[textFamily, 'TXT-01'], [dataFamily, 'DT-01']]) {
  for (const state of Object.keys(dataStates)) {
    if (family === textFamily && state === 'long-text') continue;
    recipes.set(family + state, async ({root}) => {
      const observed = [];
      const {stimulus} = authored(root, packFile, englishFile, expandedFile, preferencesFile);
      return {stimulus: {...stimulus, resource, observed}, steps: [openData(resource),
        ...dataStates[state](resource, root, observed)]};
    });
  }
}

// ---------------------------------------------------------------------------------------------------------------------
// The sound page.
const soundTexts = {
  noMatch: '0 results — No resources match. Clear the filter or choose another category.',
  reading: 'Reading declared packaged resources',
  loading: '0/180 obligations · Pack incomplete — Loading',
  unavailable: 'Unavailable — audio data; choose Recheck resources',
  missingBank: 'missing PCM bank',
  missingSample: 'missing or invalid sample binding',
  missingFile: ', field bytes, value read — missing or oversized resource',
  source: '\nSource ',
  end: '\nSource/headless playback and lifetime only. New27 variants Not auditioned; '
    + 'listening, loop seams and final mix remain04-32/33.',
  muted: 'Muted · Sound muted',
  warning: '\nCritical visual warning: ',
};
const eventsFile = 'content/audio/events.json';
const statesFile = 'content/fixtures/audio-states.json';
const bankPacks = ['content/packs/audio-actions.json', 'content/packs/audio-interface-ambience.json'];
const [actionsBank, ambienceBank] = ['assets/audio/actions.wav', 'assets/audio/interface-ambience.wav'];

// The routes of one sound entry in the order of its menu, each with its authored bytes and the banks of its variants.
function routesOf(root, resource) {
  const [events, ...packs] = authored(root, eventsFile, ...bankPacks).documents;
  const banks = new Map(packs.flatMap(({value}) => value.samples.map(sample => [sample.id, value.bank.path])));
  return events.value.events.flatMap((entry, index) => entry.category !== resource ? [] : entry.routes.map((route, place) =>
    ({id: route.id, route, raw: rawValue(events.source, ['events', index, 'routes', place]),
      banks: route.variants.map(variant => banks.get(variant))}))).sort((a, b) => a.id < b.id ? -1 : 1);
}

const soundOption = (id, name, label, checks) => ({id, control: sound + '/' + name, checks,
  async drive(driver) { await choose(driver, this.owner, sound + '/' + name, label, soundScroll); }});
const soundButton = (id, name, checks) => ({id, control: sound + '/' + name, checks,
  drive: driver => driver.click(sound + '/' + name, {scroll: soundScroll})});
const openSound = (resource, checks) => resourceStep('open-' + resource.toLowerCase(), 'Audio', resource,
  [exists(sound), ...checks]);
const loops = (...ids) => [check(sound, 'metadata/loops', ids.toSorted().join(',')),
  check(sound, 'metadata/players', ids.length)];
const silence = soundButton('stop-all', 'Stopall', loops());
const routeCount = (root, resource) => check(sound + '/Event', 'item_count', routesOf(root, resource).length);
const listening = 'not judged here, phase 10';

// A search that no declared resource matches leaves no page behind.
const noSound = {id: 'search-unknown-sound', control: search, checks: [check(resources, 'item_count', 0),
  text(browser + '/Count', soundTexts.noMatch), subject(''), absent(current + '/AudioPreview')],
async drive(driver) {
  await choose(driver, this.owner, category, 'Audio');
  await typeSearch(driver, 'AU-NO-DATA');
}};

// Opens a sound entry while one bank is gone from the prepared project. The page reads both banks again when it opens.
// The cleanup writes the original bytes back.
function withoutBank(state, bank, step) {
  const variant = fixture(state, bank, () => null);
  return {variant, step: {...step, async drive(driver) {
    variant.edit();
    await step.drive.call(this, driver);
  }}};
}

const soundRow = (suffix, recipe) => recipes.set(soundFamily + suffix, async state => {
  const {changed, ...rest} = recipe(state);
  const {stimulus} = authored(state.root, eventsFile, ...bankPacks);
  return {stimulus: {...stimulus, listening, ...(changed ? {changed} : {})}, ...rest};
});

soundRow('empty', () => ({steps: [noSound]}));

// InspectionRoot.Recheck writes the texts and retires the page. The status line names another file in every frame, so it
// is not compared.
soundRow('loading', () => ({steps: [
  openSound('AU-01', []),
  {id: 'recheck-shown-sound', control: toolbar + '/Recheck', checks: [text(toolbar + '/Operation', soundTexts.reading),
    check(toolbar + '/Cancel', 'disabled', false), text(summary + '/PackStatus', soundTexts.loading),
    absent(current + '/AudioPreview')],
  drive: driver => driver.click(toolbar + '/Recheck')},
]}));

// InspectionBrowser.RecordPreviewError puts the ID before the status of a page that could not open.
soundRow('error', state => {
  const {variant, step} = withoutBank(state, actionsBank, openSound('AU-01', [
    text(summary + '/Status', 'Error — AU-01 — ' + soundTexts.unavailable),
    includes(sound + '/Details', 'text', actionsBank + ', field bytes, value read — ' + soundTexts.missingBank),
    check(sound + '/Event', 'item_count', 0), check(sound + '/Play', 'disabled', true),
    includes(failures, 'text', 'res://' + actionsBank + soundTexts.missingFile)]));
  return {changed: variant.identity, cleanup: variant.restore, steps: [step,
    openSound('AU-18', [check(sound + '/Play', 'disabled', false), routeCount(state.root, 'AU-18')])]};
});

soundRow('partial', state => {
  const kept = routesOf(state.root, 'AU-16').filter(({banks}) => banks.every(bank => bank === actionsBank));
  const lost = routesOf(state.root, 'AU-16').filter(({id}) => kept.every(route => route.id !== id));
  assert(kept.length > 0 && lost.length > 0, 'INSPECTION_SOUND_BANKS AU-16');
  const {variant, step} = withoutBank(state, ambienceBank, openSound('AU-16', [
    check(sound + '/Event', 'item_count', kept.length),
    ...kept.map(({id}, index) => check(sound + '/Event', 'popup/item_' + index + '/text', id)),
    ...lost.map(({id}) => includes(sound + '/Details', 'text', 'value ' + id + ' — ' + soundTexts.missingSample)),
    includes(sound + '/Details', 'text', kept[0].raw), check(sound + '/Play', 'disabled', false)]));
  return {changed: variant.identity, cleanup: variant.restore, steps: [step]};
});

soundRow('overflow', state => {
  const last = routesOf(state.root, 'AU-20').at(-1);
  return {steps: [openSound('AU-20', [routeCount(state.root, 'AU-20')]),
    {id: 'scroll-the-page', control: soundScroll, checks: [positive(soundScroll, 'scroll_vertical'),
      check(soundScroll, 'clip_contents', true)],
    drive: driver => driver.click(soundScroll + '/_v_scroll', {scrollPage: 1})},
    soundOption('choose-last-route', 'Event', last.id, [includes(sound + '/Details', 'text', last.raw)])]};
});

soundRow('zero-one-many', state => ({steps: [...['AU-22', 'AU-18'].map(id => openSound(id, [routeCount(state.root, id)])),
  noSound]}));

soundRow('long-text', state => ({steps: [openSound('AU-01', [check(sound + '/Details', 'wrap_mode', 1),
  check(sound + '/Details', 'editable', false), check(sound + '/Details', 'selecting_enabled', true),
  includes(sound + '/Details', 'text', routesOf(state.root, 'AU-01')[0].raw),
  includes(sound + '/Details', 'text', soundTexts.source), includes(sound + '/Details', 'text', soundTexts.end)])]}));

// ---------------------------------------------------------------------------------------------------------------------
// The mixed rows. The rule of each stands in the catalog as `expected`.
const libraryTexts = {
  world: 'World continues. ',
  target: 'Overlapping target selector · Selected ',
  follow: 'Spectator following ',
  quantity: ' · Quantity ',
};

// Opens an interface sample and compares which presenter shows which authored document.
const openLibrary = (resource, controller, document, checks = []) => resourceStep('open-' + resource.toLowerCase(), 'UI',
  resource, [...[['controller', controller], ['fixture', document], ['id', resource]].map(([key, value]) =>
    ({node: library, property: 'metadata/ui_library', key, value, match: 'field'})), ...checks]);

// Three choices beside each other set one end of the supported sizes.
const settingsFile = 'content/ui/settings-errors.json';
const settings = library + '/Settings/Frame';
const canvas = settings + '/Viewport/Extent/Canvas';
const endpoint = (id, size, percent, view, line, expanded) => ({id, control: settings + '/Selectors/Scale', checks: [
  text(settings + '/Endpoint', size + ' / ' + percent + '% UI · ' + line), check(canvas, 'metadata/ui_percent', percent),
  text(canvas + '/LocalScroll/Content/Expanded', expanded),
  check(canvas + '/LocalScroll/Content/Expanded', 'autowrap_mode', 3)], async drive(driver) {
  for (const [name, label] of [['Canvas', size], ['Scale', percent + '% UI'], ['View', view]]) {
    await choose(driver, this.owner, settings + '/Selectors/' + name, label, libraryScroll);
  }
}});

recipes.set(mixedFamily + 'H19', async ({root}) => {
  const {stimulus, documents: [{value: samples}, {value: events}]} = authored(root, settingsFile, eventsFile);
  const {expanded} = samples.samples.find(sample => sample.surface === 'settings');
  const limit = name => [['value', events.defaults[name]], ['min_value', events.configurableFields[name].minimum],
    ['max_value', events.configurableFields[name].maximum]].map(([property, value]) =>
    check(sound + '/' + name, property, value));
  return {stimulus: {...stimulus, listening, resources: ['UI-25', 'AU-01'],
    scope: 'The sizes and scales are samples of the inspection hub. The game has no setting for the scale of its interface.'},
  steps: [openLibrary('UI-25', 'SessionLayouts', samples.id),
    endpoint('smallest-endpoint', '1280 × 720', 80, 'Fit to window', 'Fit to window', expanded),
    endpoint('largest-endpoint', '1920 × 1080', 150, '1:1 pan', '1:1 inspection — pan locally', expanded),
    openSound('AU-01', [...limit('gameplayConcurrentLimit'), ...limit('repeatedEffectLimit')])]};
});

const targetsFile = 'content/ui/legacy-stash-targets.json';
recipes.set(mixedFamily + 'H20', async ({root}) => {
  const {stimulus, documents: [{value: document}]} = authored(root, targetsFile);
  const sample = document.samples.find(entry => entry.id === 'target.overlap');
  assert(new Set(sample.targets.map(target => target.name)).size === 1 && sample.targets.length === 3,
    'INSPECTION_EQUAL_TARGETS');
  const targets = library + '/Inventory/Scroll/Content/Targets';
  return {stimulus: {...stimulus, resource: 'UI-15', sample: sample.id}, steps: [
    openLibrary('UI-15', 'InventoryLayouts', document.id),
    {id: 'show-equal-names', control: resource + '/Controls/State', checks: [
      text(targets + '/Selector', libraryTexts.target + sample.selected),
      ...sample.targets.flatMap(({id, name, kind}) => [check(targets + '/' + id, 'metadata/resource_id', id),
        text(targets + '/' + id + '/Identity', name + ' · ' + id + ' · ' + kind),
        check(targets + '/Regions/' + id, 'metadata/resource_id', id)]),
      text(targets + '/Regions/' + sample.selected + '/Marker', 'Selected · ' + sample.selected),
      text(library + '/Warning', libraryTexts.world + sample.warning), check(library + '/Warning', 'autowrap_mode', 3)],
    async drive(driver) {
      await requireColumn(this.owner, {library: true});
      await choose(driver, this.owner, resource + '/Controls/State', sample.id);
    }}]};
});

// The page of TXT-02 opens with the longer texts, so the English ones are shown first.
recipes.set(mixedFamily + 'H22', async ({root}) => {
  const {stimulus, documents} = authored(root, englishFile, expandedFile);
  const rows = ({source, value}) => ['binding.interact', 'count.items'].map(id => includes(detail, 'text', id + ': '
    + rawValue(source, ['rows', value.rows.findIndex(row => row.id === id)])));
  const length = (label, document) => ({id: 'show-' + label.split(' ')[0].toLowerCase(), control: data + '/Choices/TextLength',
    checks: [subject('TXT-02'), ...rows(document)],
    async drive(driver) { await choose(driver, this.owner, data + '/Choices/TextLength', label); }});
  return {stimulus: {...stimulus, resource: 'TXT-02'}, steps: [openData('TXT-02'), length('English', documents[0]),
    length('Expanded replacement', documents[1]), ...dataStates['long-text']('TXT-02', root)]};
});

// The map names each player, building and message by its ID. The markers have no fixed name, so each is read by its place.
const mapFile = 'content/ui/map-spectator-warnings.json';
const map = library + '/Map';
const mapContent = map + '/Scroll/Content';
const markers = (node, rows) => [{node, property: null, childClass: 'Label', value: rows.length, match: 'child-count'},
  ...rows.flatMap(([id, written], childIndex) => [['metadata/resource_id', id], ['text', written]]
    .map(([property, value]) => ({...check(node, property, value), childClass: 'Label', childIndex})))];
function mapChecks({definitions}, sample) {
  const named = (kind, id) => definitions[kind].find(entry => entry.id === id);
  const {number, name, shape} = named('players', sample.follow);
  return [check(map, 'metadata/resource_id', sample.id),
    ...markers(mapContent + '/players', sample.players.map(({id, x, quantity}) => {
      const player = named('players', id);
      return [id, [player.number, player.name, player.shape, 'x ' + x].join(' · ') + libraryTexts.quantity + quantity];
    })),
    ...markers(mapContent + '/defenses', sample.defenses.map(({id, x, quantity}) =>
      [id, id + ' · x ' + x + libraryTexts.quantity + quantity])),
    ...markers(library + '/Warnings/WarningScroll/Messages', sample.notifications.map(({id}) =>
      [id, named('notifications', id).text])),
    text(mapContent + '/Follow', libraryTexts.follow + [number, name, shape].join(' · '))];
}

recipes.set(mixedFamily + 'H23', async ({root}) => {
  const {stimulus, documents: [{value: document}]} = authored(root, mapFile);
  const show = (id, sampleId) => ({id, control: library + '/InspectionControls/State',
    checks: mapChecks(document, document.samples.find(sample => sample.id === sampleId)), async drive(driver) {
      await requireColumn(this.owner, {library: true});
      await choose(driver, this.owner, library + '/InspectionControls/State', sampleId, libraryScroll);
    }});
  return {stimulus: {...stimulus, resource: 'UI-20', order: 'The page accepts only its bound file, so it shows no other '
    + 'order here. The source row layouts.map-warnings (cases/ui-camp.cjs, H23) reverses the definitions and the events.'},
  steps: [openLibrary('UI-20', 'CampLayouts', document.id), show('show-map', 'map.expanded'),
    show('show-spectator', 'spectator.follow'), show('show-map-again', 'map.expanded')]};
});

// The menu of the fields has thousands of entries, more than the debugger can send in one packet, so no step may read
// it. Its left neighbour takes the focus, Tab (9) goes to it, and Space (32) opens it at the shown field.
recipes.set(mixedFamily + 'H24', async ({root}) => {
  const {fields, index} = openedField(root, 'DT-01');
  const numeric = ({field}) => field.type === 'number' && Object.hasOwn(field.allowed, 'maximum') && field.unit !== 'revision';
  const down = fields.slice(index).findIndex(numeric);
  const number = fields[index + down];
  assert(down > 0 && number.file === fields[index].file, 'INSPECTION_DATA_NUMBER DT-01');
  const [first] = routesOf(root, 'AU-01');
  const packs = authored(root, ...bankPacks).documents;
  const media = packs.flatMap(({source, value}) => value.samples.map((sample, place) => ({sample, source, place})))
    .find(({sample}) => sample.id === first.route.variants[0]);
  const {stimulus} = authored(root, packFile, number.document, eventsFile, ...bankPacks);
  return {stimulus: {...stimulus, listening, resources: ['DT-01', 'AU-01'], field: number.field.id, route: first.id,
    variant: media.sample.id}, steps: [openData('DT-01', [includes(detail, 'text', fieldText(root, fields[index]))]),
    {id: 'show-number-field', control: data + '/Choices/Field', checks: [
      subject('DT-01'), includes(detail, 'text', fieldText(root, number))], async drive(driver) {
      await choose(driver, this.owner, data + '/Choices/TextLength', 'English');
      await driver.tap(9);
      await driver.tap(32);
      for (let row = 0; row < down; row++) await driver.tap(40);
      await driver.tap(13);
    }},
    openSound('AU-01', [includes(sound + '/Details', 'text', first.raw),
      includes(sound + '/Details', 'text', rawValue(media.source, ['bank'])),
      includes(sound + '/Details', 'text', rawValue(media.source, ['samples', media.place]))])]};
});

const compatibilityFile = 'content/compatibility/appearance-layout.json';
const hiddenSound = current + '/DataText/CurrentLoops/Audio/Content';
const stateLoops = (document, id) => document.states.find(entry => entry.id === id).loops;
const countedOnce = check(sound, 'metadata/one_shots', 1);

// The page of AU-21 has a short sound beside its loop, and every page offers the four states.
recipes.set(mixedFamily + 'H25', async ({root}) => {
  const {stimulus, documents: [, {value: document}, {value: saved}]} = authored(root, eventsFile, statesFile,
    compatibilityFile);
  const short = routesOf(root, 'AU-21').find(({route}) => route.lifecycle.mode === 'one-shot').id;
  const [first, second] = saved.samples;
  const sampleLoops = ({loops: ids}) => [check(hiddenSound, 'metadata/loops', ids.toSorted().join(',')),
    check(hiddenSound, 'metadata/players', ids.length), check(hiddenSound, 'metadata/one_shots', 0)];
  const sample = (id, row) => ({id, control: data + '/Choices/Sample', checks: sampleLoops(row),
    async drive(driver) { await choose(driver, this.owner, data + '/Choices/Sample', row.id); }});
  return {stimulus: {...stimulus, listening, resources: ['AU-21', 'DT-24'], route: short}, steps: [
    openSound('AU-21', [routeCount(root, 'AU-21'), check(sound, 'metadata/one_shots', 0)]),
    soundOption('choose-short-sound', 'Event', short, [check(sound + '/Event', 'selected',
      routesOf(root, 'AU-21').findIndex(({id}) => id === short))]),
    soundButton('play-short-sound', 'Play', [countedOnce,
      {node: sound, property: 'metadata/audition', value: short, match: 'audition'}]),
    ...['day-fire', 'night-wind', 'day-fire'].map((id, index) => soundOption('restore-' + id + '-' + (index + 1),
      'CurrentState', id, [...loops(...stateLoops(document, id)), countedOnce])),
    silence,
    openData('DT-24', sampleLoops(first)), sample('next-sample', second), sample('first-sample-again', first),
    sample('next-sample-again', second), sample('first-sample-at-last', first)]};
});

// The status line of the page holds the running time, so two looks at it differ and no checkpoint can compare it. The
// step reads it itself.
recipes.set(mixedFamily + 'H26', async ({root}) => {
  const {stimulus, documents: [, {value: document}]} = authored(root, eventsFile, statesFile);
  const {id: warning} = routesOf(root, 'AU-20').find(({id}) => id.endsWith('.retaliation'));
  const last = document.states.at(-1);
  const observed = [];
  const line = soundTexts.warning + document.warnings[warning] + ' · ';
  return {stimulus: {...stimulus, listening, resource: 'AU-20', route: warning, observed}, steps: [
    openSound('AU-20', [check(sound + '/Mute', 'button_pressed', false)]),
    soundButton('switch-sound-off', 'Mute', [check(sound + '/Mute', 'button_pressed', true)]),
    soundOption('choose-warning', 'Event', warning, [includes(sound + '/Details', 'text',
      routesOf(root, 'AU-20').find(({id}) => id === warning).raw)]),
    {id: 'change-states-quickly', control: sound + '/CurrentState', checks: [...loops(...last.loops),
      check(sound + '/Status', 'visible', true), check(sound + '/Mute', 'button_pressed', true)], async drive(driver) {
      for (const {id} of document.states) await choose(driver, this.owner, sound + '/CurrentState', id, soundScroll);
      await observe(observed, this.owner, sound + '/Status', 'text', value => typeof value === 'string'
        && value.startsWith(soundTexts.muted) && value.includes(line));
    }},
    silence]};
});

// The register lists the mixed rows first.
const ordered = new Map(handoff.filter(id => recipes.has(id)).map(id => [id, recipes.get(id)]));
assert.deepEqual([...ordered.keys()], handoff, 'exact persistence hand-off recipes');
assert.equal(ordered.size, recipes.size, 'exact persistence hand-off recipes');

module.exports = {open, close, reset, budgetMs, recipes: ordered, dataTexts, soundTexts, libraryTexts, rawValue,
  endFiles: [/^inspection-cleanup\.json$/, /^terminal\.json$/],
  cases: Object.fromEntries(handoff.map(id => ['asset-pipeline.' + id, state => perform(state, id)]))};
