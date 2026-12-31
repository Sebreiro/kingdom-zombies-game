'use strict';

// Finds player texts outside the catalog, and keys without a row. README.md beside this file has the rules.
const fs = require('node:fs');
const path = require('node:path');
const { spawnSync } = require('node:child_process');

const GAME = 'src/godot-game/game/foundation/';
const CORE = 'src/godot-game/core/';
const CATALOGS = ['en', 'expanded'].map(name => 'src/godot-game/game/content/text/' + name + '.json');
const SHOWN = new Set(['Text', 'TooltipText', 'PlaceholderText', 'AccessibilityName', 'AccessibilityDescription', 'Title']);
const SHOWN_ARGUMENTS = new Set(['text', 'label', 'title', 'tooltip', 'note', 'heading']);
const TEXT_NAMES = new Set(['text', 'note', 'label', 'title', 'hint', 'heading', 'caption', 'tooltip', 'message']);
const TEXT_FILES = /(?:Copy|Labels|Facts|Notices)\.cs$/;
const WIRE_FILES = /(?:Protocol|Reader)\.cs$/;
const SCENE_NAMES = ['text', 'placeholder_text', 'tooltip_text', 'accessibility_name', 'accessibility_description', 'title'];
const READS = new Set(['StartsWith', 'EndsWith', 'Contains', 'Replace', 'Split', 'GetNode', 'GetProperty',
  'TryGetProperty', 'ValueEquals']);
// The keys of these folders name sounds and no texts.
const SOUNDS = [GAME + 'sound/', GAME + 'camp/audio/'];
const FIELDS = new Set(['propertyName', 'path', 'prefix']);
const PLACES = /^(?:res:\/\/|user:\/\/|assets\/)/;
const CODE = /^[A-Z0-9]+(?:[_-][A-Z0-9]+)*:?\s*$/;
const KEY = /^([a-z][a-z0-9-]*)\.[A-Za-z0-9.-]*$/;
const FILES = /^\S+\.(?:json|cs|tscn|tres|png|svg|ogg|txt|tmp)$/;
const ESCAPES = { n: '\n', t: '\t', r: '\r', 0: '\0' };
const CLOSING = { '(': ')', '[': ']', '{': '}' };

/** Ends each branch of a conditional block that only a debug build has, and keeps the number of lines. */
function withoutDebug(source) {
  const open = [];
  return source.split('\n').map(line => {
    const word = /^\s*#(if|elif|else|endif)\b\s*(.*)/.exec(line);
    if (!word) return open.includes(true) ? '' : line;
    if (word[1] === 'if') open.push(word[2].trim() === 'DEBUG');
    else if (word[1] === 'else') open.push(!open.pop() && false);
    else if (word[1] === 'endif') open.pop();
    return '';
  }).join('\n');
}

function unescaped(text) {
  return text.replace(/\\(?:u([0-9a-fA-F]{4})|x([0-9a-fA-F]{1,4})|(.))/gs,
    (_, four, few, one) => four || few ? String.fromCharCode(parseInt(four ?? few, 16)) : ESCAPES[one] ?? one);
}

/** Splits C# into names, signs and texts. The holes of an interpolated text follow it as signs in brackets. */
function tokens(source) {
  const list = [];
  let at = 0;
  let line = 1;
  const step = count => { for (; count > 0; count--) if (source[at++] === '\n') line++; };
  const add = (kind, value, more) => list.push({ kind, value, line, ...more });
  function text(prefix) {
    const interpolated = prefix.includes('$');
    const verbatim = prefix.includes('@');
    const start = { kind: 'text', value: '', line, shader: false };
    list.push(start);
    step(prefix.length);
    const quotes = /^"{3,}/.exec(source.slice(at, at + 9))?.[0];
    if (quotes) {
      const end = source.indexOf(quotes, at + quotes.length);
      start.value = source.slice(at + quotes.length, end);
      start.shader = /shader_type|void fragment/.test(start.value);
      step(end + quotes.length - at);
      return;
    }
    step(1);
    let raw = '';
    while (at < source.length) {
      if (source[at] === '"' && verbatim && source[at + 1] === '"') { raw += '"'; step(2); continue; }
      if (source[at] === '"') { step(1); break; }
      if (source[at] === '\\' && !verbatim) { raw += source.slice(at, at + 2); step(2); continue; }
      if (interpolated && (source[at] === '{' || source[at] === '}') && source[at + 1] === source[at]) {
        raw += source[at]; step(2); continue;
      }
      if (interpolated && source[at] === '{') { hole(); continue; }
      raw += source[at];
      step(1);
    }
    start.value = verbatim ? raw : unescaped(raw);
  }
  function hole() {
    add('sign', '(', { hole: true });
    step(1);
    read('}');
    add('sign', ')');
    step(1);
  }
  function read(end) {
    let depth = 0;
    while (at < source.length) {
      const rest = source.slice(at, at + 200);
      if (depth === 0 && end && source[at] === end) return;
      let match;
      if ((match = /^\s+/.exec(rest))) step(match[0].length);
      else if (rest.startsWith('//')) step((source.indexOf('\n', at) + 1 || source.length + 1) - 1 - at);
      else if (rest.startsWith('/*')) step(source.indexOf('*/', at) + 2 - at);
      else if ((match = /^[$@]*(?=")/.exec(rest))) text(match[0]);
      else if ((match = /^'(?:\\.[^']*|[^'])'/.exec(rest))) { add('char', match[0]); step(match[0].length); }
      else if ((match = /^@?[\p{L}_][\p{L}\p{N}_]*/u.exec(rest))) { add('name', match[0]); step(match[0].length); }
      else if ((match = /^[0-9][0-9A-Za-z_.]*/.exec(rest))) { add('number', match[0]); step(match[0].length); }
      else {
        const sign = /^(?:=>|==|!=|<=|>=|\?\?=|\?\?|\+=|&&|\|\||\?\.)/.exec(rest)?.[0] ?? source[at];
        if ('([{'.includes(sign)) depth++;
        if (')]}'.includes(sign)) depth--;
        add('sign', sign);
        step(sign.length);
      }
    }
  }
  read(null);
  const open = [];
  list.forEach((token, index) => {
    token.parent = open.at(-1) ?? -1;
    if (token.kind !== 'sign') return;
    if (Object.hasOwn(CLOSING, token.value)) open.push(index);
    else if (')]}'.includes(token.value)) {
      const from = open.pop();
      token.parent = open.at(-1) ?? -1;
      if (from !== undefined) list[from].close = index;
    }
  });
  return list;
}

const is = (token, ...values) => token !== undefined && token.kind !== 'text' && values.includes(token.value);

/** Gets the name of the method that a bracket opens the arguments of, or null for a bracket that only groups. */
function callee(list, bracket) {
  let at = bracket - 1;
  if (is(list[at], '>')) {
    let depth = 0;
    do depth += is(list[at], '>') ? 1 : is(list[at], '<') ? -1 : 0; while (depth > 0 && --at > 0);
    at--;
  }
  const name = list[at];
  if (name?.kind !== 'name' || ['return', 'is', 'or', 'and', 'not', 'when', 'in', 'switch', 'if', 'while', 'case']
    .includes(name.value)) return null;
  let front = at - 1;
  while (is(list[front], '.', '?.') && list[front - 1]?.kind === 'name') front -= 2;
  return { name: name.value, created: is(list[front], 'new'), thrown: is(list[front], 'throw'), owner: is(list[at - 1], '.') ? list[at - 2]?.value : null };
}

/** Tells whether a value is a pattern: left of an arrow, after `is` or `case`, or beside `or`. */
function pattern(list, index) {
  let first = index;
  let last = index;
  for (;;) {
    if (is(list[first - 1], 'is', 'or', 'and', 'not', 'case') || is(list[last + 1], '=>', 'or', 'and', 'when')) return true;
    const opener = list[first].parent;
    if (opener < 0 || list[opener].value === '{' && is(list[opener - 1], 'switch') || callee(list, opener)
      || !'(['.includes(list[opener].value)) return false;
    first = opener;
    last = list[opener].close;
  }
}

/** Gets the place that takes a value: an argument of a call, or a name that it is assigned to. */
function target(list, index) {
  let at = index;
  for (;;) {
    const opener = list[at].parent;
    let arrow = false;
    for (at--; at > opener; at--) {
      if (list[at].parent !== opener || ')]}'.includes(list[at].value)) continue;
      if (is(list[at], '=>')) arrow = true;
      if (is(list[at], '=', '+=', '??=')) return { kind: 'name', name: list[at - 1].value };
      if (is(list[at], ';')) return { kind: 'none' };
      if (is(list[at], ':') && list[at - 1]?.kind === 'name' && (at - 2 === opener || is(list[at - 2], ','))
        && list[opener]?.value === '(') {
        return { kind: 'argument', name: list[at - 1].value, call: callee(list, opener)?.name };
      }
      if (is(list[at], ',') && list[opener]?.value === '(' && callee(list, opener)) break;
      if (is(list[at], ',') && list[opener]?.value === '{' && !is(list[opener - 1], 'switch')) return { kind: 'none' };
    }
    if (opener < 0) return { kind: 'none' };
    const call = list[opener].value === '(' ? callee(list, opener) : null;
    if (call || list[opener].hole) return { kind: 'argument', name: null, call: call?.name };
    if (list[opener].value === '{' && !is(list[opener - 1], 'switch', ']')) return { kind: 'none' };
    if (list[opener].value === '[' && (list[opener - 1]?.kind === 'name' || is(list[opener - 1], ')', ']'))) {
      return { kind: 'none' };
    }
    at = opener;
  }
}

/** Tells whether the value is a message for the log, a name, a path or a code and never a text. */
function excepted(list, index, place) {
  const { value, shader } = list[index];
  if (shader || PLACES.test(value) || FILES.test(value) || CODE.test(value) || pattern(list, index)) return true;
  if (place.kind === 'name' ? place.name === 'Name' : place.name === 'name' || READS.has(place.call)) return true;
  for (let opener = list[index].parent; opener >= 0; opener = list[opener].parent) {
    const call = list[opener].value === '(' ? callee(list, opener) : null;
    if (call && (call.created && call.name.endsWith('Exception') || ['Fail', 'Require', '_log'].includes(call.name)
      || call.owner === 'GD' && /^(?:Print|Push)/.test(call.name) || call.thrown)) return true;
  }
  return false;
}

function keyLike(value, first) {
  const match = KEY.exec(value);
  return match !== null && first.has(match[1]) && !FILES.test(value);
}

/** The calls whose `id` is the one of a picture, an attack or an item, and never the key of a text. */
const OTHER_IDS = new Set(['Row', 'Find', 'FieldFrom']);

/**
 * Tells whether the game asks the catalog for the text with this value, so it is a key, also a wrong one. Many helpers
 * give their `id` on to the catalog, so each call counts that is not named above.
 */
const asks = place => place.kind === 'argument' && place.name === 'id' && !OTHER_IDS.has(place.call);

function rule(value, place, file) {
  if (!/\p{L}/u.test(value)) return null;
  const argument = place.kind === 'argument';
  if (file.startsWith(CORE)) return place.name === (argument ? 'label' : 'Label') ? 'position' : null;
  if (argument ? SHOWN_ARGUMENTS.has(place.name) || place.name === 'value' && place.call === 'SetText'
    : SHOWN.has(place.name)) return 'position';
  const found = value.match(/[\p{L}\p{N}'’-]*\p{L}[\p{L}\p{N}'’-]*/gu) ?? [];
  if (/\s/.test(value.trim()) && found.length > 1 && found.some(word => (word.match(/\p{Ll}/gu) ?? []).length > 1)
    || /…\s*$/.test(value) || /(?:^\p{Lu}|\s)\p{L}+\.\s*$/u.test(value)) return 'sentence';
  if (TEXT_FILES.test(file) && /\p{Ll}/u.test(value)) return 'copy';
  return !argument && /\p{Ll}/u.test(value) && TEXT_NAMES.has(place.name?.replace(/^_/, '')) ? 'word' : null;
}

/** Reads the literals of a file once: each with its place, its rule and whether it is an exception. */
function literals(source, file, first) {
  const list = tokens(withoutDebug(source));
  return list.flatMap((token, index) => {
    if (token.kind !== 'text') return [];
    const place = target(list, index);
    const row = { file, line: token.line, text: token.value, place, key: false };
    row.key = keyLike(token.value, first) && !(place.kind === 'argument' && place.name === 'field')
      || asks(place) && KEY.test(token.value);
    row.compared = is(list[index - 1], '==', '!=') || is(list[index + 1], '==', '!=');
    row.excepted = excepted(list, index, place);
    row.rule = row.key || row.excepted || row.compared ? null : rule(token.value, place, file);
    return [row];
  });
}

const texts = (source, file, first) => literals(source, file, first).filter(row => row.rule);
const keys = (source, file, first) => literals(source, file, first).filter(row => row.key);

/** Gets each single word that no rule can judge. The files of the wire name only their fields. */
function words(source, file, first) {
  return WIRE_FILES.test(file) ? [] : literals(source, file, first).filter(row => !row.rule && !row.key && !row.excepted
    && !row.compared && !(row.place.kind === 'argument' && FIELDS.has(row.place.name))
    && /^\P{L}*\p{L}{2,}\P{L}*$/u.test(row.text));
}

function sceneTexts(source, file) {
  const shown = new RegExp('^(' + SCENE_NAMES.join('|') + ') = "((?:[^"\\\\]|\\\\.)*)"', 'gms');
  return [...source.matchAll(shown)].filter(match => /\p{L}/u.test(match[2])).map(match => ({
    file, line: source.slice(0, match.index).split('\n').length, rule: 'scene', text: unescaped(match[2]),
  }));
}

/** Gets the keys that a catalog has no row for. A key that ends with a dot is the start of at least one row. */
function keyFaults(list, catalogs) {
  return list.filter(row => catalogs.some(rows => row.text.endsWith('.')
    ? ![...rows].some(id => id.startsWith(row.text)) : !rows.has(row.text)));
}

const wordOf = row => /\p{L}{2,}/u.exec(row.text)[0];
const holds = (entry, row) => (entry.place.endsWith('/') ? row.file.startsWith(entry.place) : row.file === entry.place)
  && (entry.text === undefined || entry.text === row.text);

/** Gets the words without a judgement, and the texts that still stand in a file which the list does not hold. */
function judge(places, list, allow) {
  const names = new Set(list.names);
  const counts = new Map();
  for (const row of places) {
    const id = row.file + '\n' + wordOf(row);
    counts.set(id, [...counts.get(id) ?? [], row]);
  }
  return [...counts.values()].filter(rows => {
    const [{ file }] = rows;
    const word = wordOf(rows[0]);
    const known = list.texts.find(item => item.file === file && item.word === word);
    if (!known) return !names.has(word);
    return rows.length > known.names && !allow.some(entry => holds(entry, rows[0]));
  }).map(rows => ({ ...rows[0], places: rows }));
}

function read(root) {
  const catalogs = CATALOGS.map(file => new Set(JSON.parse(fs.readFileSync(path.join(root, file), 'utf8')).rows
    .map(row => row.id)));
  const first = new Set([...catalogs[0]].map(id => id.split('.')[0]));
  const listed = spawnSync('git', ['ls-files', '--cached', '--others', '--exclude-standard', '--', GAME, CORE],
    { cwd: root, encoding: 'utf8', maxBuffer: 1 << 26 });
  if (listed.status !== 0) throw new Error('PLAYER_TEXT_FILES ' + listed.stderr);
  const files = [...new Set(listed.stdout.split('\n'))].filter(file => /\.(?:cs|tscn)$/.test(file)
    && !file.startsWith(GAME + 'automation/') && fs.existsSync(path.join(root, file))).sort();
  if (files.length < 100) throw new Error('PLAYER_TEXT_FILES ' + files.length);
  return { catalogs, first, files: files.map(file => ({ file, source: fs.readFileSync(path.join(root, file), 'utf8') })) };
}

const shown = row => row.file + ':' + row.line + ' [' + row.rule + '] ' + JSON.stringify(row.text);

function check({ root, allow }) {
  const { catalogs, first, files } = read(root);
  const all = files.flatMap(({ file, source }) => file.endsWith('.cs') ? texts(source, file, first)
    : file.startsWith(GAME) ? sceneTexts(source, file) : []);
  const named = files.filter(({ file }) => file.startsWith(GAME) && file.endsWith('.cs')
    && !SOUNDS.some(folder => file.startsWith(folder))).flatMap(({ file, source }) => keys(source, file, first));
  const open = all.filter(row => !allow.some(entry => holds(entry, row)));
  const faults = keyFaults(named, catalogs);
  const unused = allow.filter(entry => !all.some(row => holds(entry, row)));
  const lines = [...open.map(shown), ...faults.map(row => row.file + ':' + row.line + ' [key] no row for ' + row.text),
    ...unused.map(entry => 'allow.json [unused] ' + entry.place + (entry.text === undefined ? '' : ' ' + entry.text))];
  return { passed: lines.length === 0, lines, open, faults, unused, texts: open.length, allowed: all.length - open.length,
    keys: new Set(named.map(row => row.text)).size };
}

function checkWords({ root, allow, list }) {
  const { first, files } = read(root);
  const places = files.filter(({ file }) => file.startsWith(GAME) && file.endsWith('.cs'))
    .flatMap(({ file, source }) => words(source, file, first));
  return { places, words: new Set(places.map(wordOf)).size, open: judge(places, list, allow) };
}

module.exports = { texts, sceneTexts, keys, words, judge, keyFaults, check, checkWords };

if (require.main === module) {
  const root = path.resolve(__dirname, '../../../..');
  const allow = JSON.parse(fs.readFileSync(path.join(__dirname, 'allow.json'), 'utf8'));
  if (process.argv[2] === '--words' && process.argv.length === 4) {
    const list = JSON.parse(fs.readFileSync(path.resolve(process.argv[3]), 'utf8'));
    const result = checkWords({ root, allow, list });
    for (const row of result.open) {
      console.log(wordOf(row) + ' ' + row.places.map(place => place.file + ':' + place.line).join(' '));
    }
    console.log('words=' + result.words + ' open=' + new Set(result.open.map(wordOf)).size);
    process.exitCode = result.open.length === 0 ? 0 : 1;
  } else if (process.argv.length === 2) {
    const result = check({ root, allow });
    for (const line of result.lines) console.log(line);
    console.log('texts=' + result.texts + ' allowed=' + result.allowed + ' keys=' + result.keys);
    process.exitCode = result.passed ? 0 : 1;
  } else {
    console.error('Usage: scan.cjs [--words <file>]');
    process.exitCode = 2;
  }
}
