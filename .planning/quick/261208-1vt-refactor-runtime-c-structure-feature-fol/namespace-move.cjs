'use strict';

// Namespace-move codemod of quick task 261208-1vt. CommonJS, Node built-ins only, never spawns git.
//
// Modes (run from anywhere; paths in the moves file are repository-relative):
//   --self-check                              in-memory cases for every rewrite rule
//   --plan <moves.json> --group <name>        preflight only: moves, namespaces, consumers, rewrites; fails on errors
//   --apply <moves.json> --group <name>       preflight, then rename files, set namespaces, rewrite, add usings
//   --residue <moves.json> [--group <name>]   lists old paths and old full names still in the tree; exit 1 if any
//   --usings <moves.json> --group <name>      re-runs the using maintenance of an applied group (repair, idempotent)
//
// Moves file: {"project": "core", "root": "src/godot-game/core", "rootNamespace": "KingdomZombies.Core",
// "groups": {"<name>": [{"from": "<repo path>", "to": "<repo path>"}]}}. The namespace of a file is the root namespace
// plus the PascalCase form of each folder segment below the root; segments are single lowercase words.
//
// What --apply changes, and nothing else:
//   - the moved files: path, the file-scoped namespace line, and a using of the file's own (or an enclosing) namespace
//     that the move made redundant;
//   - every `<OldNamespace>.<MovedType>` (word bounded, so `<Container>.<Nested>` forms follow) in .cs, .cjs, .json,
//     .md, .csproj, .props and .targets files outside the excluded outputs;
//   - every old path tail `<parent>/<File>` (for example `core/RunCamp.cs` inside `src/godot-game/core/RunCamp.cs`)
//     in the same files;
//   - C# files under core, game, multiplayer-abstractions and tests/verification: `using <NewNamespace>;` where the file
//     names a moved type by simple name in code or in a cref (comments and string literals ignored, interpolation
//     holes counted, member access `x.Name` ignored) and the file's namespace is not the target or nested in it;
//     `using <OldNamespace>;` removed where the file no longer names any type still declared in that namespace;
//     using blocks re-sorted in SCR0010 order when a rewrite put them out of order.
// Excluded outputs (never read for rewrites): docs/code/engine-generated-spans.json,
// docs/code/generated-callsite-adaptations.json (historical producer paths), docs/code/provenance/**, every
// required-cases.json under src/godot-game/tools, tools/code-rules/EngineGeneratedSyntax.cs, and the folders .git,
// .planning, .godot, bin, obj, .local, node_modules, .claude, .codex. Content data (game/content) is never rewritten:
// a hit there stops the run, because serialized data must not carry a CLR type name.
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '../../..');
const SCAN_EXTENSIONS = new Set(['.cs', '.cjs', '.json', '.md', '.csproj', '.props', '.targets']);
const SKIP_DIRECTORIES = new Set(['.git', '.planning', '.godot', 'bin', 'obj', '.local', 'node_modules', '.claude',
  '.codex', '.vs', '.idea', 'TestResults']);
// generated-callsite-adaptations.json holds historical producer inventories: its `producerSources` and
// `sourceInputs` name the frozen historical paths (with their hashes and base64 content), which a move must not edit.
const EXCLUDED_OUTPUTS = [
  /^docs\/code\/engine-generated-spans\.json$/,
  /^docs\/code\/generated-callsite-adaptations\.json$/,
  /^docs\/code\/provenance\//,
  /^src\/godot-game\/tools\/(?:.+\/)?required-cases\.json$/,
  /^src\/godot-game\/tools\/code-rules\/EngineGeneratedSyntax\.cs$/,
];
const DATA_ROOTS = [/^src\/godot-game\/game\/content\//];
const CSHARP_ROOTS = ['src/godot-game/core/', 'src/godot-game/game/', 'src/godot-game/multiplayer-abstractions/',
  'src/godot-game/tests/verification/'];
const RUNTIME_PROJECTS = ['src/godot-game/core', 'src/godot-game/game', 'src/godot-game/multiplayer-abstractions'];
const SEGMENT = /^[a-z]+$/;

// ---------------------------------------------------------------------------------------------------------------
// Lexing: blank comments and string contents, keep interpolation holes, collect comments for crefs.

function isIdentStart(c) {
  return c !== undefined && /[A-Za-z_]/.test(c);
}

function isIdentPart(c) {
  return c !== undefined && /[A-Za-z0-9_]/.test(c);
}

function blank(text) {
  const out = text.split('');
  const comments = [];
  const len = text.length;
  let i = 0;
  const wipe = (from, to) => {
    for (let k = from; k < to && k < len; k++) if (out[k] !== '\n' && out[k] !== '\r') out[k] = ' ';
  };
  const run = (at, ch) => {
    let k = at;
    while (text[k] === ch) k++;
    return k - at;
  };
  function code(inHole) {
    let depth = 0;
    while (i < len) {
      const c = text[i];
      const n = text[i + 1];
      if (c === '/' && n === '/') {
        const eol = text.indexOf('\n', i);
        const stop = eol < 0 ? len : eol;
        comments.push(text.slice(i, stop));
        wipe(i, stop);
        i = stop;
        continue;
      }
      if (c === '/' && n === '*') {
        const close = text.indexOf('*/', i + 2);
        const stop = close < 0 ? len : close + 2;
        comments.push(text.slice(i, stop));
        wipe(i, stop);
        i = stop;
        continue;
      }
      if (c === '\'') {
        let k = i + 1;
        while (k < len && text[k] !== '\'' && text[k] !== '\n') k += text[k] === '\\' ? 2 : 1;
        wipe(i, k + 1);
        i = k + 1;
        continue;
      }
      if (c === '"' || ((c === '$' || c === '@') && /^[$@]*"/.test(text.slice(i, i + 12)))) {
        if (isIdentPart(text[i - 1])) {
          i++;
          continue;
        }
        stringLiteral();
        continue;
      }
      if (/[0-9]/.test(c) && !isIdentPart(text[i - 1])) {
        let k = i + 1;
        while (k < len && /[0-9A-Za-z_]/.test(text[k])) k++;
        i = k;
        continue;
      }
      if (isIdentStart(c)) {
        let k = i + 1;
        while (isIdentPart(text[k])) k++;
        i = k;
        continue;
      }
      if (inHole) {
        if (c === '{' ) depth++;
        if (c === '}') {
          if (depth === 0) return;
          depth--;
        }
      }
      i++;
    }
  }
  function stringLiteral() {
    const start = i;
    let dollars = 0;
    let verbatim = false;
    while (text[i] === '$' || text[i] === '@') {
      if (text[i] === '$') dollars++;
      else verbatim = true;
      i++;
    }
    const quotes = run(i, '"');
    if (quotes >= 3) {
      const open = i + quotes;
      wipe(start, open);
      i = open;
      const closing = '"'.repeat(quotes);
      while (i < len) {
        if (text.startsWith(closing, i)) {
          wipe(i, i + quotes);
          i += quotes;
          return;
        }
        if (dollars > 0 && text[i] === '{') {
          const braces = run(i, '{');
          if (braces >= dollars) {
            wipe(i, i + braces);
            i += braces;
            code(true);
            const shut = run(i, '}');
            wipe(i, i + Math.min(shut, dollars));
            i += Math.min(shut, dollars);
            continue;
          }
          wipe(i, i + braces);
          i += braces;
          continue;
        }
        wipe(i, i + 1);
        i++;
      }
      return;
    }
    wipe(start, i + 1);
    i++;
    while (i < len) {
      const c = text[i];
      if (!verbatim && c === '\\') {
        wipe(i, i + 2);
        i += 2;
        continue;
      }
      if (c === '"') {
        if (verbatim && text[i + 1] === '"') {
          wipe(i, i + 2);
          i += 2;
          continue;
        }
        wipe(i, i + 1);
        i++;
        return;
      }
      if (dollars > 0 && c === '{') {
        if (text[i + 1] === '{') {
          wipe(i, i + 2);
          i += 2;
          continue;
        }
        wipe(i, i + 1);
        i++;
        code(true);
        wipe(i, i + 1);
        i++;
        continue;
      }
      if (dollars > 0 && c === '}' && text[i + 1] === '}') {
        wipe(i, i + 2);
        i += 2;
        continue;
      }
      if (!verbatim && c === '\n') return;
      wipe(i, i + 1);
      i++;
    }
  }
  code(false);
  return {code: out.join(''), comments};
}

// Simple-name references: identifiers in code not preceded by '.' or '::', plus the leading identifiers of cref values.
function references(text) {
  const {code, comments} = blank(text);
  const names = new Set();
  const identifier = /[A-Za-z_][A-Za-z0-9_]*/g;
  let match;
  while ((match = identifier.exec(code)) !== null) {
    if (match.index > 0 && isIdentPart(code[match.index - 1])) continue;
    if (code[match.index - 1] === '@') continue;
    let k = match.index - 1;
    while (k >= 0 && /\s/.test(code[k])) k--;
    const memberAccess = code[k] === '.' && code[k - 1] !== '.';
    if (memberAccess || (code[k] === ':' && code[k - 1] === ':')) continue;
    names.add(match[0]);
  }
  for (const comment of comments) {
    const cref = /cref\s*=\s*(?:"([^"]*)"|'([^']*)')/g;
    while ((match = cref.exec(comment)) !== null) {
      const value = (match[1] ?? match[2]).replace(/^[A-Z]:/, '');
      const first = /^\s*([A-Za-z_][A-Za-z0-9_]*)/.exec(value);
      if (first) names.add(first[1]);
    }
  }
  return names;
}

function declaredTypes(text, topLevelOnly) {
  const {code} = blank(text);
  const pattern = topLevelOnly
    ? /^(?:\[[^\]\n]*\]\s*)*(?:(?:public|internal|private|protected|sealed|static|abstract|partial|readonly|unsafe|file|new|ref)\s+)*(?:class|struct|interface|enum|record)\s+(?:(?:class|struct)\s+)?([A-Za-z_][A-Za-z0-9_]*)/gm
    : /(?<![A-Za-z0-9_])(?:class|struct|interface|enum|record)\s+(?:(?:class|struct)\s+)?([A-Za-z_][A-Za-z0-9_]*)/g;
  const names = [];
  let match;
  while ((match = pattern.exec(code)) !== null) {
    if (!['class', 'struct', 'where', 'new'].includes(match[1])) names.push(match[1]);
  }
  return names;
}

function fileNamespace(text) {
  const {code} = blank(text);
  const all = [...code.matchAll(/^[ \t]*namespace\s+([A-Za-z_][A-Za-z0-9_.]*)\s*([;{])/gm)];
  if (all.length === 0) return {name: '', fileScoped: false, count: 0};
  return {name: all[0][1], fileScoped: all[0][2] === ';', count: all.length};
}

// ---------------------------------------------------------------------------------------------------------------
// Namespaces and using directives (SCR0010 order).

function pascal(segment) {
  return segment[0].toUpperCase() + segment.slice(1);
}

function namespaceOf(projectRoot, rootNamespace, file) {
  const relative = path.posix.relative(projectRoot, path.posix.dirname(file));
  if (relative.startsWith('..')) throw new Error(`OUTSIDE_PROJECT ${file}`);
  const segments = relative === '' ? [] : relative.split('/');
  for (const segment of segments) {
    if (!SEGMENT.test(segment)) throw new Error(`INVALID_SEGMENT '${segment}' in ${file}`);
  }
  return [rootNamespace, ...segments.map(pascal)].join('.');
}

const USING_LINE = /^(global\s+)?using\s+(static\s+)?(?:([A-Za-z_][A-Za-z0-9_]*)\s*=\s*)?([^;]+?)\s*;\s*$/;

function parseUsing(line) {
  const match = USING_LINE.exec(line);
  if (!match) return null;
  return {global: Boolean(match[1]), isStatic: Boolean(match[2]), alias: match[3] ?? null,
    target: match[4].replace(/\s+/g, '')};
}

function usingGroup(directive) {
  const kind = directive.alias ? 2 : directive.isStatic ? 1 : 0;
  return directive.global ? kind : 3 + kind;
}

function systemRank(name) {
  return name === 'System' || name.startsWith('System.') ? 0 : 1;
}

function ordinalIgnoreCase(left, right) {
  const a = left.toUpperCase();
  const b = right.toUpperCase();
  return a < b ? -1 : a > b ? 1 : 0;
}

function compareUsings(left, right) {
  const byGroup = usingGroup(left) - usingGroup(right);
  if (byGroup !== 0) return byGroup;
  const leftName = left.alias ?? left.target;
  const rightName = right.alias ?? right.target;
  const bySystem = systemRank(leftName) - systemRank(rightName);
  return bySystem !== 0 ? bySystem : ordinalIgnoreCase(leftName, rightName);
}

// The compilation-unit using block: consecutive using lines before the first namespace or type declaration.
function usingBlock(lines) {
  const entries = [];
  for (let index = 0; index < lines.length; index++) {
    const line = lines[index];
    const trimmed = line.trim();
    if (trimmed === '' || trimmed.startsWith('//') || trimmed.startsWith('#')) continue;
    const directive = /^(global\s+)?using\s/.test(trimmed) ? parseUsing(trimmed) : null;
    if (!directive) break;
    entries.push({index, line, directive});
  }
  return entries;
}

function splitLines(text) {
  const eol = text.includes('\r\n') ? '\r\n' : '\n';
  const finalNewline = text.endsWith('\n');
  const body = finalNewline ? text.slice(0, -eol.length) : text;
  return {lines: body.split(eol), eol, finalNewline};
}

function joinLines({lines, eol, finalNewline}) {
  return lines.join(eol) + (finalNewline ? eol : '');
}

function hasUsing(text, namespace) {
  const {lines} = splitLines(text);
  return usingBlock(lines).some(entry => !entry.directive.isStatic && !entry.directive.alias
    && entry.directive.target === namespace);
}

function addUsing(text, namespace) {
  if (hasUsing(text, namespace)) return text;
  const split = splitLines(text);
  const {lines} = split;
  const entries = usingBlock(lines);
  const directive = {global: false, isStatic: false, alias: null, target: namespace};
  const line = `using ${namespace};`;
  if (entries.length === 0) {
    const at = lines.findIndex(item => /^\s*namespace\s/.test(item) || /^\s*\S/.test(item) && !/^\s*(\/\/|#)/.test(item));
    const index = at < 0 ? 0 : at;
    lines.splice(index, 0, line, '');
    return joinLines(split);
  }
  const after = entries.find(entry => compareUsings(directive, entry.directive) < 0);
  const index = after ? after.index : entries[entries.length - 1].index + 1;
  lines.splice(index, 0, line);
  return joinLines(split);
}

function removeUsing(text, namespace) {
  const split = splitLines(text);
  const entries = usingBlock(split.lines).filter(entry => !entry.directive.isStatic && !entry.directive.alias
    && !entry.directive.global && entry.directive.target === namespace);
  if (entries.length === 0) return text;
  for (const entry of entries.reverse()) split.lines.splice(entry.index, 1);
  const remaining = usingBlock(split.lines);
  if (remaining.length === 0) {
    while (split.lines.length > 0 && split.lines[0].trim() === '') split.lines.shift();
  }
  return joinLines(split);
}

function sortUsings(text) {
  const split = splitLines(text);
  const entries = usingBlock(split.lines);
  if (entries.length < 2) return text;
  const contiguous = entries.every((entry, index) => index === 0 || entry.index === entries[index - 1].index + 1);
  if (!contiguous) return text;
  const ordered = entries.every((entry, index) => index === 0
    || compareUsings(entries[index - 1].directive, entry.directive) <= 0);
  if (ordered) return text;
  const sorted = [...entries].sort((a, b) => compareUsings(a.directive, b.directive));
  sorted.forEach((entry, offset) => {
    split.lines[entries[0].index + offset] = entry.line;
  });
  return joinLines(split);
}

// ---------------------------------------------------------------------------------------------------------------
// Rewrites.

function escapeRegExp(text) {
  return text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
}

function fullNameRule(oldNamespace, type, newNamespace) {
  return {kind: 'full name', from: `${oldNamespace}.${type}`, to: `${newNamespace}.${type}`,
    pattern: new RegExp(`(?<![A-Za-z0-9_.])${escapeRegExp(`${oldNamespace}.${type}`)}(?![A-Za-z0-9_])`, 'g')};
}

function pathTails(from, to) {
  const base = path.posix.dirname(path.posix.dirname(from));
  return {from: path.posix.relative(base, from), to: path.posix.relative(base, to)};
}

function pathRule(from, to) {
  const tails = pathTails(from, to);
  return {kind: 'path', from: tails.from, to: tails.to,
    pattern: new RegExp(`(?<![A-Za-z0-9_.-])${escapeRegExp(tails.from)}(?![A-Za-z0-9_.-])`, 'g')};
}

function applyRules(text, rules) {
  let result = text;
  const hits = [];
  for (const rule of rules) {
    rule.pattern.lastIndex = 0;
    const count = (result.match(rule.pattern) ?? []).length;
    if (count > 0) {
      hits.push({rule, count});
      result = result.replace(rule.pattern, rule.to);
    }
  }
  return {text: result, hits};
}

function encloses(outer, inner) {
  return inner === outer || inner.startsWith(`${outer}.`);
}

// Using maintenance of one C# file after the rewrites. `targets` maps a new namespace to the moved simple names;
// `remaining` maps an old namespace to the simple names still declared in it. Only a moved file loses usings of its
// own or an enclosing namespace, and only a consumer of a moved type loses an old-namespace using it no longer needs,
// so files the move does not concern keep their bytes.
function maintainUsings(text, targets, remaining, {moved = false, rewritten = false} = {}) {
  let result = text;
  const names = references(result);
  const fileNs = fileNamespace(result).name;
  const added = [];
  const removed = [];
  const movedTypes = new Set([...targets.values()].flatMap(types => [...types]));
  const consumer = [...movedTypes].some(type => names.has(type));
  for (const [namespace, types] of targets) {
    if (fileNs && encloses(namespace, fileNs)) continue;
    if ([...types].some(type => names.has(type)) && !hasUsing(result, namespace)) {
      result = addUsing(result, namespace);
      added.push(namespace);
    }
  }
  if (moved && fileNs) {
    for (const entry of usingBlock(splitLines(result).lines)) {
      const directive = entry.directive;
      if (directive.isStatic || directive.alias || directive.global) continue;
      if (encloses(directive.target, fileNs)) {
        result = removeUsing(result, directive.target);
        removed.push(directive.target);
      }
    }
  }
  if (consumer) {
    for (const [namespace, types] of remaining) {
      if (!hasUsing(result, namespace) || (fileNs && encloses(namespace, fileNs))) continue;
      if (![...types].some(type => names.has(type))) {
        result = removeUsing(result, namespace);
        removed.push(namespace);
      }
    }
  }
  if (result !== text || rewritten) result = sortUsings(result);
  return {text: result, added, removed};
}

// ---------------------------------------------------------------------------------------------------------------
// Tree walking.

function relativeOf(file) {
  return path.relative(root, file).split(path.sep).join('/');
}

function walk(directory, files = []) {
  let entries;
  try {
    entries = fs.readdirSync(directory, {withFileTypes: true});
  } catch {
    return files;
  }
  for (const entry of entries) {
    if (entry.isDirectory()) {
      if (!SKIP_DIRECTORIES.has(entry.name)) walk(path.join(directory, entry.name), files);
    } else if (entry.isFile() && SCAN_EXTENSIONS.has(path.extname(entry.name))) {
      files.push(relativeOf(path.join(directory, entry.name)));
    }
  }
  return files;
}

function isExcludedOutput(file) {
  return EXCLUDED_OUTPUTS.some(pattern => pattern.test(file));
}

function scanFiles() {
  return walk(root).filter(file => !isExcludedOutput(file)).sort();
}

function isCSharpScope(file) {
  return file.endsWith('.cs') && CSHARP_ROOTS.some(prefix => file.startsWith(prefix));
}

function read(file) {
  return fs.readFileSync(path.join(root, file), 'utf8');
}

function write(file, text) {
  if (text.charCodeAt(0) === 0xfeff) throw new Error(`BOM ${file}`);
  fs.writeFileSync(path.join(root, file), text, 'utf8');
}

// ---------------------------------------------------------------------------------------------------------------
// Moves, preflight and names.

function loadMoves(file) {
  const config = JSON.parse(fs.readFileSync(path.resolve(file), 'utf8'));
  for (const key of ['project', 'root', 'rootNamespace', 'groups']) {
    if (!config[key]) throw new Error(`MOVES_SCHEMA missing ${key}`);
  }
  return config;
}

function selectedGroups(config, group) {
  if (group === undefined) return Object.keys(config.groups);
  if (!config.groups[group]) throw new Error(`UNKNOWN_GROUP ${group}`);
  return [group];
}

function runtimeTypeNames() {
  const names = new Set();
  for (const project of RUNTIME_PROJECTS) {
    for (const file of walk(path.join(root, project)).filter(item => item.endsWith('.cs'))) {
      for (const name of declaredTypes(read(file), false)) names.add(name);
    }
  }
  return names;
}

function godotNames() {
  const packages = process.env.NUGET_PACKAGES;
  if (!packages) return null;
  const base = path.join(packages, 'godotsharp');
  if (!fs.existsSync(base)) return null;
  for (const version of fs.readdirSync(base).sort().reverse()) {
    const lib = path.join(base, version, 'lib');
    if (!fs.existsSync(lib)) continue;
    for (const framework of fs.readdirSync(lib)) {
      const xml = path.join(lib, framework, 'GodotSharp.xml');
      if (!fs.existsSync(xml)) continue;
      const top = new Set();
      const nested = new Set();
      for (const match of fs.readFileSync(xml, 'utf8').matchAll(/name="T:Godot\.([A-Za-z0-9_.`]+)"/g)) {
        const parts = match[1].replace(/`\d+/g, '').split('.');
        const simple = parts[parts.length - 1];
        top.add(simple);
        if (parts.length > 1) nested.add(simple);
      }
      return {top, nested, source: xml};
    }
  }
  return null;
}

// Resolves every move of the selected groups: namespaces, top-level types, and preflight errors.
function resolve(config, groups, {forResidue = false} = {}) {
  const projectRoot = config.root;
  const moves = [];
  const errors = [];
  for (const group of groups) {
    for (const move of config.groups[group]) {
      const entry = {group, from: move.from, to: move.to, types: [], oldNamespace: '', newNamespace: ''};
      try {
        entry.oldNamespace = namespaceOf(projectRoot, config.rootNamespace, move.from);
        entry.newNamespace = namespaceOf(projectRoot, config.rootNamespace, move.to);
      } catch (error) {
        errors.push(error.message);
        moves.push(entry);
        continue;
      }
      if (path.posix.basename(move.from) !== path.posix.basename(move.to)) {
        errors.push(`RENAMED_FILE ${move.from} -> ${move.to}`);
      }
      const fromExists = fs.existsSync(path.join(root, move.from));
      const toExists = fs.existsSync(path.join(root, move.to));
      if (!forResidue) {
        if (!fromExists) errors.push(`MISSING_SOURCE ${move.from}`);
        if (toExists) errors.push(`TARGET_EXISTS ${move.to}`);
      }
      const source = fromExists ? move.from : toExists ? move.to : null;
      if (source) {
        const text = read(source);
        entry.types = [...new Set(declaredTypes(text, true))];
        const ns = fileNamespace(text);
        if (!forResidue) {
          if (ns.count !== 1 || !ns.fileScoped) errors.push(`NAMESPACE_SHAPE ${move.from} (need one file-scoped)`);
          else if (ns.name !== entry.oldNamespace) {
            errors.push(`NAMESPACE_MISMATCH ${move.from}: declares ${ns.name}, path gives ${entry.oldNamespace}`);
          }
        }
        if (entry.types.length === 0) errors.push(`NO_TYPES ${source}`);
      } else if (forResidue) {
        errors.push(`MISSING_BOTH ${move.from} ${move.to}`);
      }
      moves.push(entry);
    }
  }
  const byType = new Map();
  for (const move of moves) {
    for (const type of move.types) {
      const known = byType.get(type);
      if (known && known.newNamespace !== move.newNamespace) {
        errors.push(`SPLIT_TYPE ${type}: ${known.newNamespace} and ${move.newNamespace}`);
      }
      byType.set(type, move);
    }
  }
  return {moves, errors};
}

function segmentChecks(config, moves) {
  const errors = [];
  const notes = [];
  const segments = new Set();
  for (const move of moves) {
    const relative = path.posix.relative(config.root, path.posix.dirname(move.to));
    if (relative && !relative.startsWith('..')) for (const segment of relative.split('/')) segments.add(pascal(segment));
  }
  const runtime = runtimeTypeNames();
  const godot = godotNames();
  for (const segment of [...segments].sort()) {
    if (runtime.has(segment)) errors.push(`SEGMENT_IS_TYPE ${segment} (a runtime type has this name)`);
    if (godot) {
      if (godot.top.has(segment) && !godot.nested.has(segment)) {
        errors.push(`SEGMENT_IS_GODOT_TYPE ${segment}`);
      } else if (godot.nested.has(segment)) {
        notes.push(`note: ${segment} names a nested GodotSharp type (qualified only; not a clash)`);
      }
    }
  }
  if (!godot) notes.push('GodotSharp names not checked');
  else notes.push(`GodotSharp names checked against ${godot.source}`);
  return {errors, notes, segments: [...segments].sort()};
}

// ---------------------------------------------------------------------------------------------------------------
// Core of --plan and --apply.

function computeChanges(config, moves, {renamed}) {
  const rules = [];
  for (const move of moves) {
    if (move.oldNamespace !== move.newNamespace) {
      for (const type of move.types) rules.push(fullNameRule(move.oldNamespace, type, move.newNamespace));
    }
    rules.push(pathRule(move.from, move.to));
  }
  const targets = new Map();
  for (const move of moves) {
    if (move.oldNamespace === move.newNamespace) continue;
    if (!targets.has(move.newNamespace)) targets.set(move.newNamespace, new Set());
    for (const type of move.types) targets.get(move.newNamespace).add(type);
  }
  // Before the renames the moved files sit at `from` (preview); after them at `to` (apply).
  const movedAt = new Map(moves.map(move => [renamed ? move.to : move.from, move]));
  const files = scanFiles();
  const texts = new Map(files.map(file => [file, read(file)]));
  const remaining = new Map([...new Set(moves.map(move => move.oldNamespace))].map(namespace => [namespace,
    new Set()]));
  for (const file of files.filter(item => item.endsWith('.cs')
    && RUNTIME_PROJECTS.some(project => item.startsWith(`${project}/`)) && !movedAt.has(item))) {
    const ns = fileNamespace(texts.get(file)).name;
    if (remaining.has(ns)) for (const type of declaredTypes(texts.get(file), true)) remaining.get(ns).add(type);
  }
  const changes = [];
  for (const file of files) {
    const original = texts.get(file);
    const move = movedAt.get(file);
    const target = move ? move.to : file;
    let {text, hits} = applyRules(original, rules);
    const record = {file: target, hits, added: [], removed: [], namespaceLine: null};
    if (move && move.oldNamespace !== move.newNamespace) {
      const pattern = new RegExp(`^namespace ${escapeRegExp(move.oldNamespace)};`, 'm');
      const done = new RegExp(`^namespace ${escapeRegExp(move.newNamespace)};`, 'm');
      if (pattern.test(text)) {
        text = text.replace(pattern, `namespace ${move.newNamespace};`);
        record.namespaceLine = `${move.oldNamespace} -> ${move.newNamespace}`;
      } else if (!(renamed && done.test(text))) {
        throw new Error(`NAMESPACE_LINE ${file}`);
      }
    }
    if (isCSharpScope(target)) {
      const maintained = maintainUsings(text, targets, remaining, {moved: Boolean(move),
        rewritten: hits.length > 0});
      text = maintained.text;
      record.added = maintained.added;
      record.removed = maintained.removed;
    }
    if (text !== original) {
      if (hits.length > 0 && DATA_ROOTS.some(pattern => pattern.test(file))) {
        throw new Error(`CONTENT_DATA_HIT ${file}: content data names a moved type or path; stop and report`);
      }
      record.text = text;
      changes.push(record);
    }
  }
  return {changes, rules, targets, remaining};
}

function printPlan(config, groupNames, moves, checks, changes) {
  console.log(`groups: ${groupNames.join(', ')}`);
  for (const move of moves) {
    console.log(`move ${move.from} -> ${move.to}`);
    console.log(`  namespace ${move.oldNamespace} -> ${move.newNamespace}; types ${move.types.join(', ')}`);
  }
  console.log(`segments: ${checks.segments.join(', ') || '(none)'}`);
  for (const note of checks.notes) console.log(note);
  for (const change of changes) {
    const parts = [];
    if (change.namespaceLine) parts.push(`namespace ${change.namespaceLine}`);
    for (const hit of change.hits) parts.push(`${hit.rule.kind} ${hit.rule.from} -> ${hit.rule.to} x${hit.count}`);
    if (change.added.length) parts.push(`+using ${change.added.join(', ')}`);
    if (change.removed.length) parts.push(`-using ${change.removed.join(', ')}`);
    console.log(`file ${change.file}: ${parts.join('; ')}`);
  }
  const consumers = changes.filter(change => change.added.length > 0).length;
  console.log(`summary: ${moves.length} moves, ${changes.length} files change, ${consumers} gain usings`);
}

function preflight(movesFile, group) {
  const config = loadMoves(movesFile);
  const groupNames = selectedGroups(config, group);
  const {moves, errors} = resolve(config, groupNames);
  const checks = segmentChecks(config, moves);
  return {config, groupNames, moves, errors: [...errors, ...checks.errors], checks};
}

function planMode(movesFile, group) {
  const {config, groupNames, moves, errors, checks} = preflight(movesFile, group);
  if (errors.length > 0) {
    for (const error of errors) console.error(`ERROR ${error}`);
    console.error('PLAN FAIL');
    return 1;
  }
  const {changes} = computeChanges(config, moves, {renamed: false});
  printPlan(config, groupNames, moves, checks, changes);
  console.log('PLAN OK');
  return 0;
}

function applyMode(movesFile, group) {
  const {config, groupNames, moves, errors, checks} = preflight(movesFile, group);
  if (errors.length > 0) {
    for (const error of errors) console.error(`ERROR ${error}`);
    console.error('APPLY FAIL (nothing changed)');
    return 1;
  }
  const preview = computeChanges(config, moves, {renamed: false});
  for (const move of moves) {
    fs.mkdirSync(path.dirname(path.join(root, move.to)), {recursive: true});
    fs.renameSync(path.join(root, move.from), path.join(root, move.to));
  }
  const {changes} = computeChanges(config, moves, {renamed: true});
  for (const change of changes) write(change.file, change.text);
  printPlan(config, groupNames, moves, checks, changes);
  if (preview.changes.length !== changes.length) {
    console.log(`note: preview listed ${preview.changes.length} files, apply wrote ${changes.length}`);
  }
  console.log('APPLY OK');
  return 0;
}

// Re-runs the using maintenance of an applied group (files already at their targets). Idempotent: rewrites and
// namespace lines are already in place, so only missing or redundant usings change.
function usingsMode(movesFile, group) {
  const config = loadMoves(movesFile);
  const groupNames = selectedGroups(config, group);
  const {moves, errors} = resolve(config, groupNames, {forResidue: true});
  const absent = moves.filter(move => !fs.existsSync(path.join(root, move.to)) || fs.existsSync(path.join(root,
    move.from)));
  if (errors.length > 0 || absent.length > 0) {
    for (const error of errors) console.error(`ERROR ${error}`);
    for (const move of absent) console.error(`ERROR NOT_APPLIED ${move.from}`);
    return 1;
  }
  const {changes} = computeChanges(config, moves, {renamed: true});
  for (const change of changes) write(change.file, change.text);
  printPlan(config, groupNames, moves, {segments: [], notes: []}, changes);
  console.log('USINGS OK');
  return 0;
}

function residueMode(movesFile, group) {
  const config = loadMoves(movesFile);
  const groupNames = selectedGroups(config, group);
  const {moves, errors} = resolve(config, groupNames, {forResidue: true});
  if (errors.length > 0) {
    for (const error of errors) console.error(`ERROR ${error}`);
    return 1;
  }
  const rules = [];
  for (const move of moves) {
    if (move.oldNamespace !== move.newNamespace) {
      for (const type of move.types) rules.push(fullNameRule(move.oldNamespace, type, move.newNamespace));
    }
    rules.push(pathRule(move.from, move.to));
  }
  const missingTargets = moves.filter(move => !fs.existsSync(path.join(root, move.to)));
  let found = 0;
  for (const move of missingTargets) {
    console.log(`not moved: ${move.from} (target ${move.to} absent)`);
    found++;
  }
  for (const file of scanFiles()) {
    const text = read(file);
    for (const rule of rules) {
      rule.pattern.lastIndex = 0;
      let match;
      while ((match = rule.pattern.exec(text)) !== null) {
        const line = text.slice(0, match.index).split('\n').length;
        console.log(`${file}:${line}: ${rule.kind} ${rule.from}`);
        found++;
      }
    }
  }
  console.log(found === 0 ? `RESIDUE NONE (${groupNames.join(', ')})` : `RESIDUE ${found}`);
  return found === 0 ? 0 : 1;
}

// ---------------------------------------------------------------------------------------------------------------
// Self-check.

function selfCheck() {
  const failures = [];
  const check = (name, actual, expected) => {
    const a = JSON.stringify(actual);
    const e = JSON.stringify(expected);
    if (a !== e) failures.push(`${name}: expected ${e}, got ${a}`);
  };
  const throws = (name, action, pattern) => {
    try {
      action();
      failures.push(`${name}: no error`);
    } catch (error) {
      if (!pattern.test(error.message)) failures.push(`${name}: wrong error ${error.message}`);
    }
  };
  const core = 'src/godot-game/core';
  check('ns root', namespaceOf(core, 'KingdomZombies.Core', `${core}/RunCamp.cs`), 'KingdomZombies.Core');
  check('ns nested', namespaceOf(core, 'KingdomZombies.Core', `${core}/camp/duty/RunCampDuty.Build.cs`),
    'KingdomZombies.Core.Camp.Duty');
  check('ns game', namespaceOf('src/godot-game/game', 'KingdomZombies', 'src/godot-game/game/foundation/camp/X.cs'),
    'KingdomZombies.Foundation.Camp');
  throws('ns uppercase', () => namespaceOf(core, 'KingdomZombies.Core', `${core}/Camp/X.cs`), /INVALID_SEGMENT/);
  throws('ns two words', () => namespaceOf(core, 'KingdomZombies.Core', `${core}/camp-duty/X.cs`), /INVALID_SEGMENT/);
  throws('ns digit', () => namespaceOf(core, 'KingdomZombies.Core', `${core}/camp2/X.cs`), /INVALID_SEGMENT/);
  throws('ns outside', () => namespaceOf(core, 'KingdomZombies.Core', 'src/godot-game/game/X.cs'), /OUTSIDE_PROJECT/);

  const usingFile = 'using System;\nusing Godot;\nusing KingdomZombies.Core;\nusing Shouldly;\n'
    + 'using static KingdomZombies.Core.RunDefinitions;\nusing Point = KingdomZombies.Core.RunWorld.Point;\n\n'
    + 'namespace KingdomZombies.Phase1.Tests;\n';
  check('using after root before Shouldly', addUsing(usingFile, 'KingdomZombies.Core.Camp').split('\n').slice(0, 5),
    ['using System;', 'using Godot;', 'using KingdomZombies.Core;', 'using KingdomZombies.Core.Camp;', 'using Shouldly;']);
  check('using System sub first', addUsing(usingFile, 'System.Text').split('\n').slice(0, 2),
    ['using System;', 'using System.Text;']);
  check('using already present', addUsing(usingFile, 'Godot'), usingFile);
  check('using into empty file', addUsing('namespace KingdomZombies.Core.Camp;\n\ninternal sealed class A\n{\n}\n',
    'KingdomZombies.Core.World'),
    'using KingdomZombies.Core.World;\n\nnamespace KingdomZombies.Core.Camp;\n\ninternal sealed class A\n{\n}\n');
  check('using before static only', addUsing('using static X.Y;\n\nnamespace A;\n', 'KingdomZombies.Core.Camp'),
    'using KingdomZombies.Core.Camp;\nusing static X.Y;\n\nnamespace A;\n');
  check('using ignore case', addUsing('using Alpha;\nusing beta;\n\nnamespace A;\n', 'Beta.Gamma').split('\n')
    .slice(0, 3), ['using Alpha;', 'using beta;', 'using Beta.Gamma;']);
  check('using crlf', addUsing('using A;\r\n\r\nnamespace B;\r\n', 'C'), 'using A;\r\nusing C;\r\n\r\nnamespace B;\r\n');
  check('sort static after rewrite', sortUsings('using A;\nusing static K.Z;\nusing static K.B;\n\nnamespace N;\n'),
    'using A;\nusing static K.B;\nusing static K.Z;\n\nnamespace N;\n');
  check('remove using', removeUsing('using A;\nusing B;\n\nnamespace N;\n', 'A'), 'using B;\n\nnamespace N;\n');
  check('remove last using', removeUsing('using A;\n\nnamespace N;\n', 'A'), 'namespace N;\n');

  const sample = [
    '// RunA in a comment',
    '/* RunB in a block */',
    '/// <summary>See <see cref="RunC"/> and <see cref="RunD.Inner"/>.</summary>',
    'var a = "RunE";',
    'var b = @"RunF ""quoted"" RunF";',
    'var c = """',
    '    RunG raw',
    '    """;',
    'var d = $"RunH {RunI.Value} {{RunJ}}";',
    'var e = $@"RunK {RunL.Value}";',
    'var f = $$"""{RunM} {{RunN.Value}}""";',
    'var g = x.RunO + RunPActions.Value + global::RunQ.Value;',
    'var h = \'"\'; var i = RunR.Value;',
    'var j = "a\\"RunS";',
    'var k = [.. RunT.Rows, .. x.RunU]; var l = a..RunV.End;',
  ].join('\n');
  const found = [...references(sample)].filter(name => name.startsWith('Run')).sort();
  check('tokens', found, ['RunC', 'RunD', 'RunI', 'RunL', 'RunN', 'RunPActions', 'RunR', 'RunT', 'RunV']);

  const targets = new Map([['KingdomZombies.Core.Camp', new Set(['RunCamp'])]]);
  const remaining = new Map([['KingdomZombies.Core', new Set(['ContentPack'])]]);
  const consumer = 'using KingdomZombies.Core;\n\nnamespace KingdomZombies.Foundation;\n\ninternal static class A\n{\n'
    + '    private static RunCamp? _camp;\n}\n';
  check('consumer gains using, loses root', maintainUsings(consumer, targets, remaining).text,
    'using KingdomZombies.Core.Camp;\n\nnamespace KingdomZombies.Foundation;\n\ninternal static class A\n{\n'
    + '    private static RunCamp? _camp;\n}\n');
  const keeps = consumer.replace('RunCamp?', 'ContentPack?');
  check('consumer keeps root', maintainUsings(keeps, targets, remaining).text, keeps);
  const inside = 'namespace KingdomZombies.Core.Camp.Duty;\n\ninternal static class B\n{\n    private static RunCamp? _c;\n}\n';
  check('nested namespace no using', maintainUsings(inside, targets, remaining).text, inside);
  const same = inside.replace('Camp.Duty', 'Camp');
  check('same namespace no using', maintainUsings(same, targets, remaining).text, same);
  const own = 'using KingdomZombies.Core.Camp;\n\nnamespace KingdomZombies.Core.Camp;\n\ninternal static class C\n{\n}\n';
  check('own namespace using kept when not moved', maintainUsings(own, targets, remaining).text, own);
  check('own namespace using removed', maintainUsings(own, targets, remaining, {moved: true}).text,
    'namespace KingdomZombies.Core.Camp;\n\ninternal static class C\n{\n}\n');
  const stringOnly = consumer.replace('private static RunCamp? _camp;', 'private const string N = "RunCamp";');
  check('string mention no using', maintainUsings(stringOnly, targets, new Map()).added, []);
  const crefOnly = consumer.replace('private static RunCamp? _camp;', '/// <see cref="RunCamp"/>\n    private int _x;');
  check('cref mention gains using', maintainUsings(crefOnly, targets, new Map()).added, ['KingdomZombies.Core.Camp']);

  const rule = fullNameRule('KingdomZombies.Core', 'RunCamp', 'KingdomZombies.Core.Camp');
  const full = applyRules('KingdomZombies.Core.RunCamp KingdomZombies.Core.RunCamp.Inner '
    + 'KingdomZombies.Core.RunCampActions KingdomZombies.Core.Camp.RunCamp "~T:KingdomZombies.Core.RunCamp" '
    + 'X.KingdomZombies.Core.RunCamp', [rule]).text;
  check('full names', full, 'KingdomZombies.Core.Camp.RunCamp KingdomZombies.Core.Camp.RunCamp.Inner '
    + 'KingdomZombies.Core.RunCampActions KingdomZombies.Core.Camp.RunCamp "~T:KingdomZombies.Core.Camp.RunCamp" '
    + 'X.KingdomZombies.Core.RunCamp');
  const paths = applyRules('\'src/godot-game/core/RunCamp.cs\' core/RunCamp.cs ../core/RunCamp.cs '
    + 'core/RunCampActions.cs xcore/RunCamp.cs core/RunCamp.cs.uid core/camp/RunCamp.cs',
  [pathRule(`${core}/RunCamp.cs`, `${core}/camp/RunCamp.cs`)]).text;
  check('paths', paths, '\'src/godot-game/core/camp/RunCamp.cs\' core/camp/RunCamp.cs ../core/camp/RunCamp.cs '
    + 'core/RunCampActions.cs xcore/RunCamp.cs core/RunCamp.cs.uid core/camp/RunCamp.cs');
  check('excluded outputs', ['docs/code/engine-generated-spans.json', 'docs/code/generated-callsite-adaptations.json',
    'docs/code/provenance/a.json', 'src/godot-game/tools/verification/required-cases.json',
    'docs/code/visibility-exemptions.json', 'src/godot-game/tests/verification/FoundationLinkedSources.cs']
    .map(isExcludedOutput), [true, true, true, true, false, false]);
  check('game path tail', pathTails('src/godot-game/game/foundation/X.cs', 'src/godot-game/game/foundation/hud/X.cs'),
    {from: 'foundation/X.cs', to: 'foundation/hud/X.cs'});

  check('top-level types', declaredTypes('namespace N;\n\n/// <summary>x</summary>\n[Flag]\ninternal static partial '
    + 'class RunA\n{\n    private sealed record Inner(int X);\n    internal enum Kind { A }\n}\n'
    + 'public readonly record struct RunB\n{\n}\n', true), ['RunA', 'RunB']);
  check('all types', declaredTypes('class A { record struct B; enum C {} } // class D\n"class E"', false),
    ['A', 'B', 'C']);
  check('namespace', fileNamespace('// namespace X;\nusing A;\n\nnamespace KingdomZombies.Core.Camp;\n'),
    {name: 'KingdomZombies.Core.Camp', fileScoped: true, count: 1});

  if (failures.length > 0) {
    for (const failure of failures) console.error(`SELF-CHECK FAIL ${failure}`);
    return 1;
  }
  console.log('SELF-CHECK PASS');
  return 0;
}

// ---------------------------------------------------------------------------------------------------------------

function main(argv) {
  const option = name => {
    const index = argv.indexOf(name);
    return index >= 0 ? argv[index + 1] : undefined;
  };
  try {
    if (argv.includes('--self-check')) return selfCheck();
    if (argv.includes('--plan')) return planMode(option('--plan'), option('--group'));
    if (argv.includes('--apply')) return applyMode(option('--apply'), option('--group'));
    if (argv.includes('--residue')) return residueMode(option('--residue'), option('--group'));
    if (argv.includes('--usings')) return usingsMode(option('--usings'), option('--group'));
  } catch (error) {
    console.error(`ERROR ${error.message}`);
    return 1;
  }
  console.error('usage: namespace-move.cjs --self-check | --plan|--apply <moves.json> --group <name> | '
    + '--residue <moves.json> [--group <name>]');
  return 2;
}

if (require.main === module) process.exitCode = main(process.argv.slice(2));

module.exports = {blank, references, declaredTypes, fileNamespace, namespaceOf, addUsing, removeUsing, sortUsings,
  maintainUsings, fullNameRule, pathRule, applyRules};
