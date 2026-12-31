'use strict';

// Proofs of the hash chain on a small repository of its own. No file of the game is read or written.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const test = require('node:test');
const { createHash } = require('node:crypto');
const { execFileSync } = require('node:child_process');
const { layout, renewHashes, staleGuides } = require('./content-chain.cjs');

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
