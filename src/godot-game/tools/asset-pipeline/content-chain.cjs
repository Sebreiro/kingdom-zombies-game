'use strict';

// Renews everything that follows from a changed text, configuration file, guide or section of the specification:
// the pages with the fields, the pins of the sections, the packaged guides, the text catalogs and every stored SHA-256.
// README.md of the game tools says when to run it. It commits nothing.
//
//   node src/godot-game/tools/asset-pipeline/content-chain.cjs [--base <commit>[,<commit>]]
const fs = require('node:fs');
const path = require('node:path');
const { createHash } = require('node:crypto');
const { execFileSync } = require('node:child_process');

const GAME = 'src/godot-game/';
const SCHEMA = GAME + 'game/content/schema/';
const CASES = GAME + 'tools/asset-pipeline/cases/';
const SPEC = 'specs/0.1/initial-spec.md';
const DELIVERY = GAME + 'game/content/packs/delivery.json';
const STATE = '.local/temp/content-chain.json';
const MOST_ROUNDS = 12;

const hash = bytes => createHash('sha256').update(bytes).digest('hex');
const lines = text => text.split('\n').filter(Boolean);

function git(root, ...options) {
  return execFileSync('git', options, { cwd: root, maxBuffer: 1 << 28, stdio: ['ignore', 'pipe', 'ignore'] });
}

function sectionOf(text, id) {
  const start = text.indexOf('### ' + id + ' ');
  if (start < 0) throw new Error('CHAIN_SECTION ' + id);
  return text.slice(start).split(/\n(?=###? )/)[0];
}

// Gets the data script that makes the page of a file, or null for a page that is written by hand.
function makerOf(name, camp, campaign) {
  return name in camp.SECTIONS || camp.WORLD_FILES.includes(name) ? camp : name in campaign.SECTIONS ? campaign : null;
}

// Gives each field its purpose, its allowed values and its relationships of now. The pages of the first three data
// scripts are written by hand, so only these three parts change there.
function fieldsOf(file, documents) {
  const { base, camp, campaign, spec } = documents;
  const name = path.basename(file.path, '.json');
  const maker = makerOf(name, camp, campaign);
  if (maker) return maker.fieldsFor(name, documents.config(file.path), spec).fields;
  return file.fields.map(field => {
    const related = base.relatedOf(name, field.path).filter(other => !field.dependencies.includes(other));
    const allowed = field.type === 'number' ? base.rangeOf(name, field.path, field.default)
      : field.type === 'string' ? base.textsOf(name, field.path, field.default) : field.allowed;
    let meaning = field.meaning;
    try { meaning = base.purposeOf(name, field.path); } catch (error) {
      // The page itself has the purpose. Every other error is a fault of the notes.
      if (!/FIELD_PURPOSE_MISSING/.test(error.message)) throw error;
    }
    return { ...field, meaning, allowed, dependencies: [...field.dependencies, ...related] };
  });
}

// Names the related fields of a page that is written by hand which the notes do not name. Nothing takes them away, so
// a relationship that ended in the notes stays on the page until somebody deletes it there.
function unnamedOf(file, base) {
  const name = path.basename(file.path, '.json');
  return file.fields.flatMap(field => field.dependencies.filter(other => /^src\/godot-game\/content\//.test(other)
    && !other.startsWith(file.path) && !base.relatedOf(name, field.path).includes(other))
    .map(other => file.path + field.path + ' has the related field ' + other + ', and the notes do not name it'));
}

// Writes a page in the layout that it has: two spaces, or one line for each field.
function layout(raw, before, after) {
  if (JSON.stringify(before, null, 2) + '\n' === raw) return JSON.stringify(after, null, 2) + '\n';
  let text = raw;
  for (const [index, file] of before.files.entries()) {
    const fields = after.files[index].fields;
    if (fields.length !== file.fields.length) throw new Error('CHAIN_FIELD_COUNT ' + file.path);
    for (const [row, field] of file.fields.entries()) {
      const old = JSON.stringify(field);
      if (!text.includes(old)) throw new Error('CHAIN_LAYOUT ' + file.path + field.path);
      text = text.replace(old, () => JSON.stringify(fields[row]));
    }
  }
  if (JSON.stringify(JSON.parse(text)) !== JSON.stringify(after)) throw new Error('CHAIN_LAYOUT');
  return text;
}

// Gets each page whose content is not the one of now, with its new text.
function stalePages(root, load = name => require(path.join(root, CASES, name + '.cjs'))) {
  const spec = fs.readFileSync(path.join(root, SPEC), 'utf8');
  const config = file => JSON.parse(fs.readFileSync(path.join(root, file.replace(GAME, GAME + 'game/')), 'utf8'));
  const documents = { base: load('data-foundation'), camp: load('data-camp'), campaign: load('data-campaign'), spec, config };
  const stale = [];
  for (const name of fs.readdirSync(path.join(root, SCHEMA)).filter(file => /^fields-.*\.json$/.test(file))) {
    const file = SCHEMA + name;
    const raw = fs.readFileSync(path.join(root, file), 'utf8');
    const before = JSON.parse(raw);
    const after = structuredClone(before);
    if (after.sourceSha256) after.sourceSha256 = hash(spec);
    for (const section of after.sourceSections ?? []) {
      section.text = sectionOf(spec, section.id);
      section.sha256 = hash(section.text);
    }
    for (const page of after.files) {
      page.fields = fieldsOf(page, documents);
      if (!makerOf(path.basename(page.path, '.json'), documents.camp, documents.campaign)) {
        for (const line of unnamedOf(page, documents.base)) console.log(line);
      }
    }
    let text = raw;
    if (JSON.stringify(after) !== JSON.stringify(before)) {
      if (JSON.stringify(before, null, 2) + '\n' !== raw) {
        for (const [index, section] of (before.sourceSections ?? []).entries()) {
          text = text.replace(JSON.stringify(section.text), () => JSON.stringify(after.sourceSections[index].text))
            .replace(section.sha256, after.sourceSections[index].sha256);
        }
        before.sourceSections = after.sourceSections;
      }
      text = layout(text, before, after);
    }
    if (text !== raw) stale.push({ file, text });
  }
  return stale;
}

// Gets the data scripts whose pin of a section is old.
function stalePins(root) {
  const spec = fs.readFileSync(path.join(root, SPEC), 'utf8');
  return ['data-camp', 'data-campaign'].flatMap(name => {
    const file = CASES + name + '.cjs';
    const raw = fs.readFileSync(path.join(root, file), 'utf8');
    const text = raw.replace(/const SOURCE_PINS=\{[\s\S]*?\}/, pins => pins.replace(
      /(['"])([0-9.]+)\1(\s*:\s*['"])[0-9a-f]{64}/g, (_, quote, id, middle) => quote + id + quote + middle + hash(sectionOf(spec, id))));
    return text === raw ? [] : [{ file, text }];
  });
}

// Gets the delivery pack when a guide in it is not the guide of now.
function staleGuides(root) {
  const raw = fs.readFileSync(path.join(root, DELIVERY), 'utf8');
  const pack = JSON.parse(raw);
  if (JSON.stringify(pack, null, 2) + '\n' !== raw) throw new Error('CHAIN_LAYOUT ' + DELIVERY);
  for (const guide of pack.guides) {
    guide.text = fs.readFileSync(path.join(root, guide.path.replace(GAME + 'docs/', GAME + 'game/docs/')), 'utf8');
    guide.sha256 = hash(guide.text);
    guide.bytes = Buffer.byteLength(guide.text);
  }
  const text = JSON.stringify(pack, null, 2) + '\n';
  return text === raw ? [] : [{ file: DELIVERY, text }];
}

function write(root, stale) {
  for (const { file, text } of stale) {
    fs.writeFileSync(path.join(root, file), text);
    console.log('wrote ' + file);
  }
  return stale.length;
}

// Puts the SHA-256 and the size of now in the place of every older one of a file that changed since the base commits.
// `known` holds each hash that a file had. It must live as long as the change is not committed: a second run also has
// to find what the first one wrote. The index of the packs is left out, because asset-bindings.cjs writes it.
function renewHashes(root, bases, known) {
  const tracked = new Set(lines(git(root, 'ls-files').toString()));
  const read = file => fs.readFileSync(path.join(root, file));
  const own = file => tracked.has(file) && !file.startsWith('.planning/') && fs.existsSync(path.join(root, file));
  for (const base of bases) {
    for (const file of lines(git(root, 'diff', '--name-only', '--no-renames', base).toString()).filter(own)) {
      let bytes;
      try { bytes = git(root, 'show', base + ':' + file); } catch { continue; }
      known[file] ??= [];
      if (!known[file].some(([sum]) => sum === hash(bytes))) known[file].push([hash(bytes), bytes.length]);
    }
  }

  // Another file can have the bytes that a changed one had, also one that changed too and was put back. Then the old
  // hash in a pack names either of them.
  const twinOf = (changed, old, size) => [...tracked].find(file => file !== changed && own(file) && !file.endsWith('/pack-index.json')
    && fs.statSync(path.join(root, file)).size === size && hash(read(file)) === old);
  const texts = new Map([...tracked].filter(file => /\.(json|md|cjs|cs)$/.test(file) && own(file)
    && !file.endsWith('/pack-index.json')).map(file => [file, read(file).toString('utf8')]).filter(([, text]) => /[0-9a-f]{64}/.test(text)));
  const written = new Set();
  for (let round = 0; ; round++) {
    if (round === MOST_ROUNDS) throw new Error('CHAIN_ENDLESS');
    const next = new Map();
    for (const file of Object.keys(known).filter(own)) {
      const bytes = read(file);
      const now = hash(bytes);
      for (const [old, size] of known[file].filter(([sum]) => sum !== now)) {
        if (next.has(old) && next.get(old).now !== now) throw new Error('CHAIN_AMBIGUOUS ' + file + ' ' + next.get(old).file);
        next.set(old, { file, size, now, bytes: bytes.length });
      }
      if (!known[file].some(([sum]) => sum === now)) known[file].push([now, bytes.length]);
    }

    let changed = false;
    for (const [target, text] of texts) {
      const stale = [...new Set(text.match(/[0-9a-f]{64}/g))].filter(sum => next.has(sum));
      if (stale.length === 0) continue;
      let renewed = text;
      for (const old of stale) {
        const { file, size, now, bytes } = next.get(old);
        const twin = twinOf(file, old, size);
        if (twin) throw new Error('CHAIN_AMBIGUOUS ' + file + ' ' + twin + ' in ' + target);
        renewed = renewed.replace(/\{[^{}]*\}/g, row => !row.includes(old) ? row
          : row.replace(new RegExp('("bytes"\\s*:\\s*)' + size + '\\b'), (_, key) => key + bytes)).split(old).join(now);
      }
      known[target] ??= [];
      if (!known[target].some(([sum]) => sum === hash(text))) known[target].push([hash(text), Buffer.byteLength(text)]);
      fs.writeFileSync(path.join(root, target), renewed);
      texts.set(target, renewed);
      written.add(target);
      changed = true;
    }
    if (!changed) return [...written].sort();
  }
}

function run(root, bases) {
  const commits = bases.map(base => git(root, 'rev-parse', base + '^{commit}').toString().trim());
  const file = path.join(root, STATE);
  const saved = fs.existsSync(file) ? JSON.parse(fs.readFileSync(file, 'utf8')) : {};
  const known = saved.commits?.join() === commits.join() ? saved.known : {};
  for (let round = 1; ; round++) {
    if (round > MOST_ROUNDS) throw new Error('CHAIN_ENDLESS');
    let changes = write(root, stalePins(root)) + write(root, stalePages(root)) + write(root, staleGuides(root));
    let hashes;
    // What it wrote must be known to the next run, also when this one ends with an error.
    try { hashes = renewHashes(root, commits, known); } finally {
      fs.mkdirSync(path.dirname(file), { recursive: true });
      fs.writeFileSync(file, JSON.stringify({ commits, known }));
    }
    for (const target of hashes) console.log('hashes ' + target);
    const before = git(root, 'diff').toString();
    execFileSync(process.execPath, [CASES + 'text-data.cjs', '--author'], { cwd: root, stdio: ['ignore', 'ignore', 'inherit'] });
    changes += hashes.length + (git(root, 'diff').toString() === before ? 0 : 1);
    console.log('round ' + round + ' changes ' + changes);
    if (changes === 0) return;
  }
}

// Gets the base commits of a command line. Any other option is refused, because a wrong one would end with "changes 0".
function basesOf(options) {
  if (options.length === 0) return ['HEAD'];
  const commits = options.length === 2 && options[0] === '--base' ? options[1].split(',') : [];
  if (commits.length === 0 || commits.some(commit => !/^[^-\s]\S*$/.test(commit))) {
    throw new Error('CHAIN_OPTIONS use nothing or --base <commit>[,<commit>]');
  }
  return commits;
}

module.exports = { basesOf, fieldsOf, layout, renewHashes, run, staleGuides, stalePages, stalePins, unnamedOf };
if (require.main === module) {
  const bases = basesOf(process.argv.slice(2));
  run(git(process.cwd(), 'rev-parse', '--show-toplevel').toString().trim(), bases);
  console.log('Commit the changes, then run asset-bindings.cjs --write, commit its two files alone, and run it with --check.');
}
