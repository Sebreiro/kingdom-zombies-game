'use strict';

// Proofs of the hash chain on a small repository of its own. No file of the game is read or written.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const test = require('node:test');
const { createHash } = require('node:crypto');
const { execFileSync } = require('node:child_process');
const { basesOf, fieldsOf, layout, renewHashes, run, staleGuides, stalePins, unnamedOf } = require('./content-chain.cjs');

const hash = text => createHash('sha256').update(text).digest('hex');
const entry = text => ({ sha256: hash(text), bytes: Buffer.byteLength(text) });

function repository(context, files) {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-content-chain-'));
  context.after(() => fs.rmSync(root, { recursive: true, force: true }));
  const git = (...options) => execFileSync('git', options, { cwd: root, stdio: ['ignore', 'pipe', 'ignore'] });
  const write = (file, text) => {
    fs.mkdirSync(path.dirname(path.join(root, file)), { recursive: true });
    fs.writeFileSync(path.join(root, file), text);
  };
  git('init', '--quiet');
  for (const [name, value] of [['user.name', 'chain'], ['user.email', 'chain@example.invalid'], ['core.autocrlf', 'false']]) {
    git('config', name, value);
  }

  for (const [file, text] of Object.entries(files)) write(file, text);
  git('add', '.');
  git('commit', '--quiet', '--no-verify', '-m', 'base');
  return { root, write, read: file => fs.readFileSync(path.join(root, file), 'utf8') };
}

test('A changed file renews its hash and size in a pack, and the pack in the next one', context => {
  const pack = JSON.stringify({ file: 'text.txt', ...entry('old') });
  const outer = JSON.stringify({ files: [{ pack: 'pack.json', ...entry(pack) }, { other: 1, bytes: 3 }] });
  const files = { 'text.txt': 'old', 'pack.json': pack, 'outer.json': outer, '.planning/a.json': pack };
  const { root, write, read } = repository(context, { ...files, 'game/pack-index.json': pack });
  write('text.txt', 'a longer text');
  const known = {};
  assert.deepEqual(renewHashes(root, ['HEAD'], known), ['outer.json', 'pack.json']);
  assert.deepEqual(JSON.parse(read('pack.json')), { file: 'text.txt', ...entry('a longer text') });
  assert.deepEqual(JSON.parse(read('outer.json')).files, [{ pack: 'pack.json', ...entry(read('pack.json')) }, { other: 1, bytes: 3 }]);
  assert.equal(read('game/pack-index.json'), pack);
  assert.equal(read('.planning/a.json'), pack);
  assert.deepEqual(renewHashes(root, ['HEAD'], known), []);
});

test('A second run finds the hash that the first one wrote, while the change is not committed', context => {
  const { root, write, read } = repository(context, { 'text.txt': 'one', 'pack.json': JSON.stringify(entry('one')) });
  const known = {};
  for (const text of ['two', 'three']) {
    write('text.txt', text);
    assert.deepEqual(renewHashes(root, ['HEAD'], known), ['pack.json']);
    assert.deepEqual(JSON.parse(read('pack.json')), entry(text));
  }
});

test('Two changed files that had the same bytes are refused, because their hash names no single file', context => {
  const { root, write } = repository(context, { 'a.txt': 'same', 'b.txt': 'same', 'pack.json': JSON.stringify(entry('same')) });
  write('a.txt', 'first');
  write('b.txt', 'second');
  assert.throws(() => renewHashes(root, ['HEAD'], {}), /CHAIN_AMBIGUOUS/);
});

test('A changed file whose old bytes another file still has is refused, when a pack has their hash', context => {
  const files = { 'a.txt': 'same', 'b.txt': 'same', 'pack.json': JSON.stringify(entry('same')) };
  const { root, write, read } = repository(context, files);
  write('a.txt', 'first');
  assert.throws(() => renewHashes(root, ['HEAD'], {}), /CHAIN_AMBIGUOUS a\.txt b\.txt in pack\.json/);
  assert.equal(read('pack.json'), files['pack.json']);
  write('pack.json', '{}');
  assert.deepEqual(renewHashes(root, ['HEAD'], {}), [], 'no pack has the hash');
});

test('A file that changed and was put back still owns its old bytes', context => {
  const files = { 'a.txt': 'same', 'b.txt': 'same', 'pack.json': JSON.stringify(entry('same')) };
  const { root, write, read } = repository(context, files);
  const known = {};
  write('pack.json', '{}');
  write('b.txt', 'other');
  assert.deepEqual(renewHashes(root, ['HEAD'], known), []);
  write('pack.json', files['pack.json']);
  write('b.txt', 'same');
  write('a.txt', 'first');
  assert.throws(() => renewHashes(root, ['HEAD'], known), /CHAIN_AMBIGUOUS a\.txt b\.txt in pack\.json/);
  assert.equal(read('pack.json'), files['pack.json']);
});

// Runs of the whole tool in a small repository.
function runs(context, files) {
  const cases = 'src/godot-game/tools/asset-pipeline/cases/', content = 'src/godot-game/game/content/';
  const pins = 'const SOURCE_PINS={};\nmodule.exports={SECTIONS:{},WORLD_FILES:[]};\n';
  return repository(context, { ...files, 'text.txt': 'one', 'pack.json': JSON.stringify(entry('one')),
    'specs/0.1/initial-spec.md': 'x', [content + 'schema/note.txt']: 'x', [content + 'packs/delivery.json']: '{\n  "guides": []\n}\n',
    [cases + 'data-camp.cjs']: pins, [cases + 'data-campaign.cjs']: pins, [cases + 'data-foundation.cjs']: '',
    [cases + 'text-data.cjs']: 'process.exit(require("node:fs").existsSync("wrong") ? 1 : 0);\n' });
}

test('A run that ends with an error remembers the hash that it wrote', context => {
  const { root, write, read } = runs(context, {});
  write('text.txt', 'two');
  write('wrong', '');
  assert.throws(() => run(root, ['HEAD']));
  assert.deepEqual(JSON.parse(read('pack.json')), entry('two'));
  write('text.txt', 'three');
  fs.rmSync(path.join(root, 'wrong'));
  run(root, ['HEAD']);
  assert.deepEqual(JSON.parse(read('pack.json')), entry('three'));
});

test('A run that stops at an unclear hash remembers what it wrote before', context => {
  const { root, write, read } = runs(context, { 'x.txt': 'same', 'y.txt': 'same', 'z-pack.json': JSON.stringify(entry('same')) });
  write('text.txt', 'two');
  write('x.txt', 'first');
  assert.throws(() => run(root, ['HEAD']), /CHAIN_AMBIGUOUS x\.txt y\.txt in z-pack\.json/);
  assert.deepEqual(JSON.parse(read('pack.json')), entry('two'), 'written before the stop');
  write('text.txt', 'three');
  write('z-pack.json', '{}');
  run(root, ['HEAD']);
  assert.deepEqual(JSON.parse(read('pack.json')), entry('three'));
});

test('A changed section renews its pin in both data scripts, and each script has one list of pins', context => {
  const cases = 'src/godot-game/tools/asset-pipeline/cases/', spec = 'specs/0.1/initial-spec.md';
  const real = name => fs.readFileSync(path.join(__dirname, 'cases', name), 'utf8');
  const text = fs.readFileSync(path.join(__dirname, '../../../..', spec), 'utf8');
  const { root, write } = repository(context, { [spec]: text, [cases + 'data-camp.cjs']: real('data-camp.cjs'),
    [cases + 'data-campaign.cjs']: real('data-campaign.cjs') });
  assert.deepEqual(stalePins(root), []);
  for (const [id, name] of [['3.4', 'data-camp.cjs'], ['17.7', 'data-camp.cjs'], ['6.1', 'data-camp.cjs'], ['9.1', 'data-campaign.cjs']]) {
    const heading = '### ' + id + ' ';
    assert(text.includes(heading), id);
    write(spec, text.replace(heading, heading + 'New '));
    assert(stalePins(root).some(stale => stale.file === cases + name), id);
  }
  for (const name of ['data-camp.cjs', 'data-campaign.cjs']) assert.doesNotMatch(real(name), /Object\.assign\(SOURCE_PINS/);
});

test('A related field that the notes do not name is told, and only a missing purpose is accepted', () => {
  const own = 'src/godot-game/content/config/a.json', other = 'src/godot-game/content/config/b.json/x';
  const field = { path: '/x', type: 'object', allowed: 'any', meaning: 'of the page', dependencies: ['Source section 2.1', own + '/x', other] };
  const page = { path: own, fields: [field] };
  const base = named => ({ relatedOf: () => named, purposeOf: () => { throw new Error('FIELD_PURPOSE_MISSING a.json/x'); } });
  assert.deepEqual(unnamedOf(page, base([other])), []);
  assert.deepEqual(unnamedOf(page, base([])), [own + '/x has the related field ' + other + ', and the notes do not name it']);
  const documents = { camp: { SECTIONS: {}, WORLD_FILES: [] }, campaign: { SECTIONS: {} } };
  assert.equal(fieldsOf(page, { ...documents, base: base([other]) })[0].meaning, 'of the page');
  const broken = { ...base([other]), purposeOf: () => { throw new Error('NOTES_BROKEN'); } };
  assert.throws(() => fieldsOf(page, { ...documents, base: broken }), /NOTES_BROKEN/);
});

test('A wrong option is refused', () => {
  assert.deepEqual(basesOf([]), ['HEAD']);
  assert.deepEqual(basesOf(['--base', 'one,two']), ['one', 'two']);
  for (const options of [['--base'], ['--bas', 'one'], ['one'], ['--base', 'one', 'two'], ['--base', 'one,'], ['--base', '--base']]) {
    assert.throws(() => basesOf(options), /CHAIN_OPTIONS/, options.join(' '));
  }
});

test('A page keeps its layout, and another number of fields is refused in a page with one line for each field', () => {
  const page = fields => ({ id: 'fields', files: [{ path: 'a.json', fields }] });
  const [one, two, other] = ['one', 'two', 'other'].map(text => ({ path: '/' + text, allowed: { choices: [text] } }));
  const lines = fields => '{"id":"fields","files":[\n{"path":"a.json","fields":[\n' + fields.map(field => JSON.stringify(field)).join(',\n') + ']}\n]}\n';
  assert.equal(layout(lines([one, two]), page([one, two]), page([one, other])), lines([one, other]));
  const spaced = fields => JSON.stringify(page(fields), null, 2) + '\n';
  assert.equal(layout(spaced([one]), page([one]), page([two, other])), spaced([two, other]));
  assert.throws(() => layout(lines([one, two]), page([one, two]), page([one])), /CHAIN_FIELD_COUNT/);
});

test('A changed guide goes into the delivery pack with its hash and size', context => {
  const delivery = 'src/godot-game/game/content/packs/delivery.json';
  const guide = text => JSON.stringify({ guides: [{ path: 'src/godot-game/docs/README.md', text, ...entry(text) }] }, null, 2) + '\n';
  const { root, write } = repository(context, { [delivery]: guide('old'), 'src/godot-game/game/docs/README.md': 'old' });
  assert.deepEqual(staleGuides(root), []);
  write('src/godot-game/game/docs/README.md', 'The guide of now');
  const [stale] = staleGuides(root);
  assert.equal(stale.file, delivery);
  assert.deepEqual(JSON.parse(stale.text).guides[0], JSON.parse(guide('The guide of now')).guides[0]);
});
