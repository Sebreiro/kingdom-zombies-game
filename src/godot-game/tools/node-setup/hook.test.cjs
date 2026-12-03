'use strict';
// The agent hook launcher (hook.sh), the Codex Node lookup (node-path.ps1 and .codex/hooks/gsd-check-update.cmd), and
// the guard on the tracked hook commands. Every shared root here is a temporary KZ_SHARED_LOCAL folder or a temporary
// repository under the system temp folder; nothing touches the real shared root. Drive, UNC and home-folder fixtures
// are built from fragments so this file holds no machine-path text.
const test = require('node:test'), assert = require('node:assert/strict');
const fs = require('node:fs'), path = require('node:path'), os = require('node:os');
const {spawnSync} = require('node:child_process');

const ROOT = path.resolve(__dirname, '../../../..');
const LAUNCHER = path.join(__dirname, 'hook.sh');
const NODE_PATH = path.join(__dirname, 'node-path.ps1');
const MANIFEST = path.join(ROOT, 'src/godot-game/tools/verification/toolchain.json');
const pins = JSON.parse(fs.readFileSync(MANIFEST, 'utf8'));
const WINDOWS = process.platform === 'win32';
// The launcher picks the folder from uname: Git Bash on Windows, Linux elsewhere.
const NATIVE = WINDOWS ? {dir: `node-v${pins.node}-win-x64`, exe: 'node.exe'} : {dir: `node-v${pins.node}-linux-x64/bin`, exe: 'node'};
const LAUNCHER_FORM = 'sh "$CLAUDE_PROJECT_DIR"/src/godot-game/tools/node-setup/hook.sh "$CLAUDE_PROJECT_DIR"/.claude/hooks/';
const SESSION_FORM = 'sh "$CLAUDE_PROJECT_DIR"/src/godot-game/tools/node-setup/session-path.sh';
const HINT = /^hook\.sh: no Node for \S+; install the shared Node: sh src\/godot-game\/tools\/node-setup\/setup\.sh \(docs\/workflow\/setup\.md\)$/;

// The PATH of this process without every folder that holds node or node.exe, and the environment without PATH.
const PATH_VALUE = process.env[Object.keys(process.env).find(key => key.toLowerCase() === 'path')] ?? '';
const holdsNode = dir => ['node', 'node.exe'].some(name => {
  try { return fs.statSync(path.join(dir, name)).isFile(); } catch { return false; }
});
const NODE_FREE = PATH_VALUE.split(path.delimiter).filter(dir => dir && !holdsNode(dir)).join(path.delimiter);
const BASE_ENV = Object.fromEntries(Object.entries(process.env)
  .filter(([key]) => !['path', 'kz_shared_local', 'gsd_node_path'].includes(key.toLowerCase())));

function scratch(t, label = 'kz-hook-') {
  const base = fs.realpathSync.native(fs.mkdtempSync(path.join(os.tmpdir(), label)));
  t.after(() => fs.rmSync(base, {recursive: true, force: true}));
  return base;
}
// One copy of this test's own Node in a fake shared root, made on first use and reused; other places hard-link it.
const fake = {};
function sharedNode() {
  if (!fake.base) {
    fake.base = fs.realpathSync.native(fs.mkdtempSync(path.join(os.tmpdir(), 'kz-hook-node-')));
    fake.root = path.join(fake.base, 'shared');
    fake.exe = placeNode(path.join(fake.root, 'tools', 'node', ...NATIVE.dir.split('/')), process.execPath);
  }
  return fake;
}
test.after(() => { if (fake.base) fs.rmSync(fake.base, {recursive: true, force: true}); });
function placeNode(dir, source = sharedNode().exe) {
  fs.mkdirSync(dir, {recursive: true});
  const target = path.join(dir, NATIVE.exe);
  if (source === process.execPath) fs.copyFileSync(source, target);
  else try { fs.linkSync(source, target); } catch { fs.copyFileSync(source, target); }
  fs.chmodSync(target, 0o755);
  return target;
}
const samePath = (actual, expected) => {
  const real = file => fs.realpathSync.native(file);
  return WINDOWS ? real(actual).toLowerCase() === real(expected).toLowerCase() : real(actual) === real(expected);
};

function launch(launcher, args, {env = {}, input = '', cwd = ROOT, pathValue = NODE_FREE} = {}) {
  const result = spawnSync('sh', [launcher, ...args], {cwd, input, encoding: 'utf8', windowsHide: true,
    env: {...BASE_ENV, PATH: pathValue, KZ_SHARED_LOCAL: '', ...env}});
  assert.equal(result.error, undefined, 'sh must start');
  return {exit: result.status, stdout: result.stdout, stderr: result.stderr};
}
const stderrLines = result => result.stderr.split(/\r?\n/).filter(Boolean);
// Fails open but visibly: exit 1 (Claude Code shows the stderr line and does not block; only exit 2 blocks), nothing
// on stdout, exactly one stderr line.
function assertHint(result, pattern, label) {
  assert.equal(result.exit, 1, label + ': ' + result.stderr);
  assert.equal(result.stdout, '', label);
  assert.equal(stderrLines(result).length, 1, label + ': ' + result.stderr);
  assert.match(stderrLines(result)[0], pattern, label);
}

// A .js probe that reports its Node, arguments and stdin, then exits 3.
function probeJs(base) {
  const file = path.join(base, 'probe.js');
  fs.writeFileSync(file, "let s='';process.stdin.on('data',c=>s+=c);process.stdin.on('end',()=>{"
    + 'process.stdout.write(JSON.stringify({exec:process.execPath,argv:process.argv.slice(2),stdin:s}));process.exit(3);});\n');
  return file;
}
function git(cwd, ...args) {
  const result = spawnSync('git', ['-c', 'user.name=t', '-c', 'user.email=t@example.invalid', '-c', 'commit.gpgsign=false',
    ...args], {cwd, encoding: 'utf8', windowsHide: true});
  assert.equal(result.status, 0, args.join(' ') + ': ' + result.stderr);
  return result.stdout.trim();
}
// A temporary repository carrying the tracked toolchain.json and node-setup scripts at their tracked locations.
function repository(base) {
  const root = path.join(base, 'main');
  fs.mkdirSync(path.join(root, 'src/godot-game/tools/verification'), {recursive: true});
  fs.mkdirSync(path.join(root, 'src/godot-game/tools/node-setup'), {recursive: true});
  fs.copyFileSync(MANIFEST, path.join(root, 'src/godot-game/tools/verification/toolchain.json'));
  for (const name of ['hook.sh', 'node-path.ps1', 'shared-root.sh', 'shared-root.ps1'])
    fs.copyFileSync(path.join(__dirname, name), path.join(root, 'src/godot-game/tools/node-setup', name));
  fs.writeFileSync(path.join(root, '.gitignore'), '/.local/\n');
  git(root, 'init', '-q', '-b', 'main');
  git(root, 'add', '.');
  git(root, 'commit', '-q', '-m', 'base');
  return root;
}

test('hook.sh runs a .js hook on the shared Node with stdin, arguments and the exit status passed through', t => {
  const base = scratch(t), shared = sharedNode(), probe = probeJs(base);
  // Claude Code passes the project folder with backslashes on Windows, followed by the forward-slash suffix.
  const launcher = WINDOWS ? ROOT.split('/').join('\\') + '/src/godot-game/tools/node-setup/hook.sh' : LAUNCHER;
  const result = launch(launcher, [probe, 'one', 'two words'], {input: '{"tool":"x"}', env: {KZ_SHARED_LOCAL: shared.root}});
  assert.equal(result.exit, 3, result.stderr);
  const report = JSON.parse(result.stdout);
  assert.ok(samePath(report.exec, shared.exe), report.exec);
  assert.deepEqual(report.argv, ['one', 'two words']);
  assert.equal(report.stdin, '{"tool":"x"}');
});

test('hook.sh runs a .sh hook with the shared Node first on PATH and passes its exit status through', t => {
  const base = scratch(t), shared = sharedNode(), probe = path.join(base, 'probe.sh');
  fs.writeFileSync(probe, '#!/bin/sh\ninput=$(cat)\nprintf \'%s|%s|%s\' "$(command -v node)" "$*" "$input"\nexit 4\n');
  const result = launch(LAUNCHER, [probe, 'a', 'b'], {input: 'in', env: {KZ_SHARED_LOCAL: shared.root}});
  assert.equal(result.exit, 4, result.stderr);
  const [node, args, input] = result.stdout.split('|');
  assert.match(node, new RegExp(`/tools/node/${NATIVE.dir}/node(\\.exe)?$`));
  assert.equal(args, 'a b');
  assert.equal(input, 'in');
});

test('hook.sh without any Node, or with a refused KZ_SHARED_LOCAL, exits 1 with one hint naming setup.sh', t => {
  const base = scratch(t), probe = probeJs(base), empty = path.join(base, 'empty');
  fs.mkdirSync(empty);
  assertHint(launch(LAUNCHER, [probe], {env: {KZ_SHARED_LOCAL: empty}}), HINT, 'empty shared root');
  assertHint(launch(LAUNCHER, [probe], {env: {KZ_SHARED_LOCAL: 'relative/shared'}}), HINT, 'relative override');
  // A Node inside the checkout is refused, not used.
  const main = repository(base), inside = path.join(main, 'src', 'nodes');
  placeNode(path.join(inside, 'tools', 'node', ...NATIVE.dir.split('/')));
  assertHint(launch(path.join(main, 'src/godot-game/tools/node-setup/hook.sh'), [probe], {env: {KZ_SHARED_LOCAL: inside}}),
    HINT, 'override inside the checkout');
});

test('hook.sh falls back to an absolute node on PATH when the shared Node is missing', t => {
  const base = scratch(t), probe = probeJs(base), empty = path.join(base, 'empty'), folder = path.join(base, 'path-node');
  fs.mkdirSync(empty);
  const exe = placeNode(folder);
  const result = launch(LAUNCHER, [probe], {env: {KZ_SHARED_LOCAL: empty}, pathValue: folder + path.delimiter + NODE_FREE});
  assert.equal(result.exit, 3, result.stderr);
  assert.ok(samePath(JSON.parse(result.stdout).exec, exe));
});

test('hook.sh in a linked worktree resolves the Node in the main checkout .local', t => {
  const base = scratch(t), probe = probeJs(base), main = repository(base), linked = path.join(base, 'linked');
  git(main, 'worktree', 'add', '-q', '-b', 'task', linked);
  const launcher = path.join(linked, 'src/godot-game/tools/node-setup/hook.sh');
  assertHint(launch(launcher, [probe], {cwd: base}), HINT, 'no shared Node yet');
  const exe = placeNode(path.join(main, '.local', 'tools', 'node', ...NATIVE.dir.split('/')));
  const result = launch(launcher, [probe], {cwd: base});
  assert.equal(result.exit, 3, result.stderr);
  assert.ok(samePath(JSON.parse(result.stdout).exec, exe));
  assert.equal(fs.existsSync(path.join(linked, '.local')), false, 'the launcher writes nothing');
});

test('hook.sh exits 1 with one stderr line for a missing hook, no hook or an unsupported extension', t => {
  const base = scratch(t), shared = sharedNode(), text = path.join(base, 'hook.txt');
  fs.writeFileSync(text, 'x');
  const env = {KZ_SHARED_LOCAL: shared.root};
  assertHint(launch(LAUNCHER, [path.join(base, 'missing.js')], {env}), /^hook\.sh: no hook file /, 'missing');
  assertHint(launch(LAUNCHER, [], {env}), /^hook\.sh: no hook file /, 'no argument');
  assertHint(launch(LAUNCHER, [text], {env}), /^hook\.sh: unsupported hook type hook\.txt/, 'extension');
});

test('node-path.ps1 prints the shared node.exe, and gsd-check-update.cmd runs its script on it',
  {skip: !WINDOWS && 'Windows PowerShell and cmd'}, t => {
    const base = scratch(t), shared = sharedNode(), empty = path.join(base, 'empty');
    fs.mkdirSync(empty);
    const lookup = value => spawnSync('powershell.exe', ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', NODE_PATH],
      {cwd: base, encoding: 'utf8', windowsHide: true, env: {...BASE_ENV, PATH: NODE_FREE, KZ_SHARED_LOCAL: value}});
    let result = lookup(shared.root);
    assert.equal(result.status, 0, result.stderr);
    assert.ok(samePath(result.stdout.trim(), shared.exe), result.stdout);
    for (const value of [empty, 'relative/shared', path.join(ROOT, 'src')]) {
      result = lookup(value);
      assert.equal(result.status, 0, value);
      assert.equal(result.stdout.trim(), '', value);
    }

    // A copy of the Codex hook in a tree that holds node-setup and toolchain.json at their tracked places.
    const tree = path.join(base, 'tree'), hooks = path.join(tree, '.codex', 'hooks');
    const setup = path.join(tree, 'src/godot-game/tools/node-setup'), verification = path.join(tree, 'src/godot-game/tools/verification');
    for (const dir of [hooks, setup, verification]) fs.mkdirSync(dir, {recursive: true});
    fs.copyFileSync(path.join(ROOT, '.codex/hooks/gsd-check-update.cmd'), path.join(hooks, 'gsd-check-update.cmd'));
    fs.copyFileSync(probeJs(base), path.join(hooks, 'gsd-check-update.js'));
    for (const name of ['node-path.ps1', 'shared-root.ps1']) fs.copyFileSync(path.join(__dirname, name), path.join(setup, name));
    fs.copyFileSync(MANIFEST, path.join(verification, 'toolchain.json'));
    const run = (value, extra = {}) => spawnSync('cmd.exe', ['/d', '/c', path.join(hooks, 'gsd-check-update.cmd'), 'arg'],
      {cwd: base, input: '{"hook":"SessionStart"}', encoding: 'utf8', windowsHide: true,
        env: {...BASE_ENV, PATH: NODE_FREE, KZ_SHARED_LOCAL: value, ...extra}});
    result = run(shared.root);
    assert.equal(result.status, 3, result.stderr);
    const report = JSON.parse(result.stdout);
    assert.ok(samePath(report.exec, shared.exe), report.exec);
    assert.deepEqual(report.argv, ['arg']);
    assert.equal(report.stdin, '{"hook":"SessionStart"}');
    // An explicit GSD_NODE_PATH that names a file comes before the shared Node; one that names a folder is ignored.
    const explicit = placeNode(path.join(base, 'explicit-node'));
    result = run(shared.root, {GSD_NODE_PATH: explicit});
    assert.equal(result.status, 3, result.stderr);
    assert.ok(samePath(JSON.parse(result.stdout).exec, explicit), result.stdout);
    result = run(shared.root, {GSD_NODE_PATH: path.dirname(explicit)});
    assert.equal(result.status, 3, result.stderr);
    assert.ok(samePath(JSON.parse(result.stdout).exec, shared.exe), result.stdout);
    result = run(empty);
    assert.equal(result.status, 0, result.stderr);
    assert.equal(result.stdout, '');
    assert.equal(stderrLines(result).length, 1, result.stderr);
    assert.match(result.stderr, /src\\godot-game\\tools\\node-setup\\setup\.ps1/);
  });

// The guard: a GSD update or reinstall that bakes a machine path or bypasses the launcher fails here, naming each
// command. See docs/workflow/setup.md for how to restore the launcher form.
const drive = rest => 'C' + ':' + rest;
const userFolder = (folder, rest) => '/' + folder + rest;
const MACHINE_PATHS = [
  [/(^|[^A-Za-z0-9])[A-Za-z]:[\\/]/, 'drive-qualified path'],
  [/(^|[\s"'=(])(\\\\|\/\/)[^\s\\/"']+[\\/]/, 'UNC path'],
  [/[\\/](Users|home)[\\/]/i, 'user or home folder'],
  [/%USERPROFILE%|%HOMEPATH%|\$HOME\b|\$\{HOME\}|(^|[\s"'=])~[\\/]/i, 'user or home folder'],
  [/codex-runtimes/, 'baked agent runtime'],
  [/(^|[\s"'=(])(?:[A-Za-z]:)?[\\/][^\s"']*[\\/]node(?:\.exe)?(?=$|[\s"')])/i, 'absolute node executable'],
];
const machinePath = text => MACHINE_PATHS.filter(([pattern]) => pattern.test(text)).map(([, name]) => name);
function commands(file) {
  const hooks = JSON.parse(fs.readFileSync(path.join(ROOT, file), 'utf8')).hooks ?? {};
  return Object.entries(hooks).flatMap(([event, groups]) => groups.flatMap(group => (group.hooks ?? []).flatMap(hook =>
    ['command', 'commandWindows'].filter(key => key in hook).map(key => ({where: `${file} ${event} ${key}`, text: hook[key]})))));
}

test('the guard recognizes machine paths built the way an installer bakes them', () => {
  const baked = [
    `"$(for n in "${drive(userFolder('Users', '/u/.cache/codex-runtimes/node/bin/node.exe'))}" /usr/bin/node; do :; done)"`,
    `"${drive('/Work/repo/.codex/hooks/gsd-check-update.cmd')}"`,
    ['', '', 'host', 'share', 'node.exe'].join('\\'),
    userFolder('home', '/u/.nvm/versions/node/bin/node x.js'),
    '"%USERPROFILE%\\node.exe" x.js',
  ];
  for (const text of baked) assert.notDeepEqual(machinePath(text), [], text);
  for (const text of [LAUNCHER_FORM + 'gsd-read-guard.js', SESSION_FORM,
    'sh -c \'top=$(git rev-parse --show-toplevel 2>/dev/null) || exit 0; exec sh "$top/src/godot-game/tools/node-setup/hook.sh" x\'',
    'FOR /F "delims=" %%N IN (\'where $PATH:node.exe 2^>NUL\') DO SET "GSD_NODE=%%N"'])
    assert.deepEqual(machinePath(text), [], text);
});

test('every tracked hook command runs through the launcher and holds no machine path', () => {
  const problems = [];
  const local = commands('.claude/settings.local.json');
  assert.ok(local.length > 0, '.claude/settings.local.json has hook commands');
  for (const {where, text} of local) {
    const file = text.startsWith(LAUNCHER_FORM) ? text.slice(LAUNCHER_FORM.length) : null;
    if (!file || !/^[A-Za-z0-9._-]+$/.test(file) || !fs.existsSync(path.join(ROOT, '.claude/hooks', file)))
      problems.push(`${where}: not the launcher form for an existing .claude/hooks file: ${text}`);
  }
  const session = commands('.claude/settings.json');
  if (session.length !== 1 || session[0].text !== SESSION_FORM)
    problems.push('.claude/settings.json: holds only the session-path command: ' + JSON.stringify(session.map(entry => entry.text)));
  for (const {where, text} of commands('.codex/hooks.json')) {
    for (const kind of machinePath(text)) problems.push(`${where}: ${kind}: ${text}`);
    if (!/\.(codex|claude)\/hooks\//.test(text) || text.includes('node-setup/hook.sh')) continue;
    const cmd = /\.codex\/hooks\/([A-Za-z0-9._-]+\.cmd)/.exec(text)?.[1];
    const file = cmd && path.join(ROOT, '.codex/hooks', cmd);
    if (!file || !fs.existsSync(file) || !fs.readFileSync(file, 'utf8').includes('node-path.ps1'))
      problems.push(`${where}: runs a hook script without node-setup/hook.sh or a .cmd that uses node-path.ps1: ${text}`);
  }
  for (const name of fs.readdirSync(path.join(ROOT, '.codex/hooks')).filter(entry => entry.endsWith('.cmd'))) {
    const text = fs.readFileSync(path.join(ROOT, '.codex/hooks', name), 'utf8');
    for (const kind of machinePath(text)) problems.push(`.codex/hooks/${name}: ${kind}`);
    if (!text.includes('node-path.ps1')) problems.push(`.codex/hooks/${name}: does not resolve Node with node-path.ps1`);
  }
  assert.deepEqual(problems, []);
});
