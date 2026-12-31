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
const work = hub + '/Shell/Workspace';
const browser = work + '/Controls/Browser';
const resources = browser + '/Resources';
const search = browser + '/Search';
const category = work + '/Navigation/Category';
const preview = work + '/Preview';
const current = preview + '/Surface/Current';
const data = current + '/DataText/Body';
const detail = data + '/Detail';
const check = (node, property, value) => ({node, property, value, match: 'equal'});
const includes = (node, property, value) => ({node, property, value, match: 'contains'});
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

module.exports = {open, close, reset, budgetMs, recipes, dataTexts, rawValue,
  endFiles: [/^inspection-cleanup\.json$/, /^terminal\.json$/],
  cases: Object.fromEntries([...recipes.keys()].map(id => ['asset-pipeline.' + id, state => perform(state, id)]))};
