'use strict';

// The cases come from the built test assembly (traits Case on the method, Group on the class), never from a second list.
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const crypto = require('node:crypto');
const { spawn, spawnSync } = require('node:child_process');
const { parseJson } = require('./bootstrap.cjs');
const {launch}=require('../dotnet.cjs');
const workspace = require('../workspace-paths.cjs');
const PROJECT = 'src/godot-game/tests/verification/KingdomZombies.Verification.Tests.csproj';
const ASSEMBLY = 'src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Verification.Tests.dll';
// The repository inputs whose bytes must not change while a case runs.
const INPUTS = Object.freeze(['src', 'docs', 'specs', 'AGENTS.md',
  '.planning/phases/01-code-rules-and-documentation/01-SPEC.md', '.planning/phases/01-code-rules-and-documentation/01-CONTEXT.md',
  '.editorconfig', '.planning/config.json', '.planning/PROJECT.md', '.planning/REQUIREMENTS.md', '.planning/ROADMAP.md',
  '.planning/STATE.md', '.planning/research/SUMMARY.md', 'README.md']);
// Explicit isolated fixtures live in this group; --all never selects it.
const CONTROL = 'control';
// The fewest cases each group may hold. Lower a number only in the change that removes cases; raise it when cases are
// added. The keys are also the only group names the runner accepts.
const FLOORS = Object.freeze({ rules: 369, engine: 13, runner: 32, pins: 25, docs: 40, state: 44, [CONTROL]: 4 });
// A case that compiles a whole project twice needs about 90 seconds on an idle computer.
const CASE_ARGUMENT = '150s', CASE_OUTER_MS = 152_000;
const digest = data => crypto.createHash('sha256').update(data).digest('hex');
const fileHash = file => digest(fs.readFileSync(file));
function reject(diagnostic, message) { throw Object.assign(new Error(message), { diagnostic }); }
function read(file) {
  let text;
  try { text = new TextDecoder('utf-8', { fatal: true }).decode(fs.readFileSync(file)); }
  catch (error) { reject('JSON_INVALID', `${file}: ${error.message}`); }
  return parseJson(text);
}
function inside(root, relative) {
  if (typeof relative !== 'string' || !relative || path.isAbsolute(relative)) reject('PATH_ESCAPE', String(relative));
  const target = path.resolve(root, relative);
  if (!target.startsWith(root + path.sep)) reject('PATH_ESCAPE', relative);
  let ancestor = target;
  while (!fs.existsSync(ancestor)) ancestor = path.dirname(ancestor);
  const realRoot = fs.realpathSync(root), real = fs.realpathSync(ancestor);
  if (real !== realRoot && !real.startsWith(realRoot + path.sep)) reject('PATH_ESCAPE', relative);
  return target;
}
function snapshot(root, config) {
  const rows = [];
  function visit(relative) {
    const target = inside(root, relative);
    if (!fs.existsSync(target)) reject('INPUT_MISSING', relative);
    const stat = fs.lstatSync(target);
    if (stat.isSymbolicLink()) reject('INPUT_SYMLINK', relative);
    if (stat.isDirectory()) {
      for (const name of fs.readdirSync(target).sort()) {
        if (['bin', 'obj', '.godot'].includes(name)) continue;
        visit(relative + '/' + name);
      }
    } else rows.push({ path: relative.replaceAll('\\', '/'), sha256: fileHash(target) });
  }
  for (const input of config.inputs) visit(input);
  rows.sort((a, b) => a.path.localeCompare(b.path, 'en'));
  if (!rows.length || new Set(rows.map(row => row.path)).size !== rows.length) reject('INPUT_DUPLICATE', 'Empty or overlapping input scope');
  return { sha256: digest(JSON.stringify(rows)), files: rows };
}
/** Turns the command line into the selection options; throws USAGE for anything but one selector or --list.
 * --timeout-ms and --inputs are for the runner's own fixtures, which set KZ_PROOF_MUTATION; otherwise they throw USAGE. */
function parse(args) {
  const options = { mode: null, value: null, list: false, timeoutMs: null, inputs: null };
  const seen = new Set();
  for (let i = 0; i < args.length; i++) {
    const arg = args[i];
    if (arg === '--list') {
      if (options.list) reject('USAGE', 'Option --list given twice');
      options.list = true;
      continue;
    }
    if (!['--all', '--group', '--case', '--cases', '--timeout-ms', '--inputs'].includes(arg)) reject('USAGE', `Unknown option ${arg}`);
    if ((arg === '--timeout-ms' || arg === '--inputs') && process.env.KZ_PROOF_MUTATION === undefined) {
      reject('USAGE', `Option ${arg} is reserved for the runner's own test fixtures`);
    }
    if (seen.has(arg)) reject('USAGE', `Option ${arg} given twice`);
    seen.add(arg);
    let value = null;
    if (arg !== '--all') {
      value = args[++i];
      if (!value || value.startsWith('--')) reject('USAGE', `Missing value for ${arg}`);
    }
    if (arg === '--timeout-ms') {
      if (!/^[1-9][0-9]{0,5}$/.test(value) || Number(value) > 600_000) reject('USAGE', 'Timeout must be an integer from 1 to 600000');
      options.timeoutMs = Number(value);
    } else if (arg === '--inputs') {
      options.inputs = value.split(',');
    } else {
      if (options.mode) reject('USAGE', `Conflicting selectors ${options.mode} and ${arg}`);
      options.mode = arg;
      options.value = value;
    }
  }
  if (!options.mode && !options.list) reject('USAGE', 'Use --all, --group name, --case exact-id, --cases exact-id[,exact-id] or --list');
  if (options.mode === '--cases') {
    const ids = options.value.split(',');
    if (new Set(ids).size !== ids.length) reject('USAGE', 'Repeated id in --cases');
  }
  return options;
}
/** Turns the parsed output of an unfiltered `--list-tests json` into rows { id, group, test } sorted by group, then id.
 * A test with neither a Case nor a Group trait is not a runner case and is skipped. So is a test of a Group class
 * without a Case that carries a Check or a Tier trait, because a basic check runs it; without one it is rejected. */
function fromListing(listing) {
  const tests = listing?.tests;
  if (!Array.isArray(tests) || !tests.length) reject('DISCOVERY_EMPTY', 'The assembly lists no tests');
  const ids = new Set(), rows = [];
  for (const test of tests) {
    const values = key => (Array.isArray(test.traits) ? test.traits : []).filter(trait => trait.key === key).map(trait => trait.value);
    const cases = values('Case'), groups = values('Group');
    if (!cases.length) {
      if (groups.length && !values('Check').length && !values('Tier').length) reject('DISCOVERY_CASE', String(test.displayName));
      continue;
    }
    const [id, ...moreIds] = cases, [group, ...moreGroups] = groups;
    if (typeof id !== 'string' || moreIds.length || !/^[A-Za-z0-9][A-Za-z0-9._-]+$/.test(id)) reject('DISCOVERY_CASE', String(test.displayName));
    if (typeof group !== 'string' || moreGroups.length || !/^[a-z][a-z0-9-]*$/.test(group)) reject('DISCOVERY_GROUP', `${id}: ${test.displayName}`);
    if (ids.has(id)) reject('DISCOVERY_DUPLICATE', id);
    ids.add(id);
    rows.push({ id, group, test: String(test.displayName) });
  }
  if (!rows.length) reject('DISCOVERY_EMPTY', 'The assembly lists no tests with a Case trait');
  return rows.sort((a, b) => a.group.localeCompare(b.group, 'en') || a.id.localeCompare(b.id, 'en'));
}
/** Returns the rows when their groups are exactly the keys of floors (otherwise DISCOVERY_CATALOG) and every group holds
 * at least its floor of cases (otherwise DISCOVERY_FLOOR). Each message names every failing group. */
function requireGroups(rows, floors = FLOORS) {
  const counts = new Map();
  for (const row of rows) counts.set(row.group, (counts.get(row.group) ?? 0) + 1);
  const names = Object.keys(floors);
  const unknown = [...counts.keys()].filter(group => !names.includes(group)).sort();
  const absent = names.filter(group => !counts.has(group)).sort();
  if (unknown.length || absent.length) reject('DISCOVERY_CATALOG', [
    unknown.length ? `discovered group without a floor and a catalog row: ${unknown.join(', ')}` : null,
    absent.length ? `catalog group without a case: ${absent.join(', ')}` : null].filter(Boolean).join('; '));
  const short = names.filter(group => counts.get(group) < floors[group]);
  if (short.length) reject('DISCOVERY_FLOOR', short.map(group => `${group} holds ${counts.get(group)} cases, the floor is ${floors[group]}`).join('; '));
  return rows;
}
function environment(root) {
  return { ...workspace.isolationEnv(root),
    DOTNET_CLI_TELEMETRY_OPTOUT: '1', TESTINGPLATFORM_TELEMETRY_OPTOUT: '1', DOTNET_NOLOGO: '1', DOTNET_SKIP_FIRST_TIME_EXPERIENCE: '1',
    KZ_PROOF_ROOT: root, KZ_PROOF_NODE: process.execPath };
}
/** Asks the built test assembly for its cases and applies the discovery guards; the listing reflects the last build. */
function discover(root) {
  const assembly = inside(root, ASSEMBLY);
  if (!fs.existsSync(assembly)) reject('TOOL_MISSING', ASSEMBLY);
  // One unfiltered listing serves both the cases and the Group-without-Case rule: the runner contract fixtures bound a
  // whole run (RunnerProcessFixture.Finish), so discovery starts no second process.
  const configured = launch(root, 'dotnet', [assembly, '--list-tests', 'json', '--no-ansi']);
  const run = spawnSync('dotnet', configured.args, { cwd: configured.cwd, env: environment(root), windowsHide: true, shell: false,
    encoding: 'utf8', maxBuffer: 1 << 28, timeout: 60_000 });
  if (run.error || run.status !== 0) reject('DISCOVERY_FAILED', `listing exit ${run.status}: ${run.error?.message ?? String(run.stdout).slice(-300)}`);
  const first = run.stdout.indexOf('{'), last = run.stdout.lastIndexOf('}');
  if (first < 0 || last < first) reject('DISCOVERY_FAILED', 'The listing holds no JSON object');
  let listing;
  try { listing = JSON.parse(run.stdout.slice(first, last + 1)); } catch (error) { reject('DISCOVERY_FAILED', error.message); }
  return requireGroups(fromListing(listing));
}
/** Chooses the rows an options object names; control rows are reachable only by their group or their id. */
function select(cases, options) {
  const { mode, value } = options;
  if (!mode) return cases;
  if (mode === '--all') {
    const rows = cases.filter(row => row.group !== CONTROL);
    if (!rows.length) reject('SELECTION_EMPTY', 'No cases to run');
    return rows;
  }
  if (mode === '--group') {
    const rows = cases.filter(row => row.group === value);
    if (!rows.length) reject('SELECTION_UNKNOWN', value);
    return rows;
  }
  const wanted = mode === '--cases' ? value.split(',') : [value];
  const rows = wanted.map(id => cases.find(row => row.id === id));
  if (rows.some(row => !row)) reject('SELECTION_UNKNOWN', value);
  return rows;
}
function evidence(root, name) {
  const file = inside(root, name);
  if (!fs.existsSync(file) || !fs.statSync(file).isFile() || fs.statSync(file).size === 0) reject('EVIDENCE_MISSING', name);
  return { path: name, sha256: fileHash(file) };
}
function reconcile(selected, results, context) {
  const seen = new Set(), expected = new Map(selected.map(row => [row.id, row]));
  for (const row of results) {
    if (seen.has(row.id)) reject('RESULT_DUPLICATE', row.id);
    seen.add(row.id);
    if (!expected.has(row.id)) reject('RESULT_UNKNOWN', row.id);
  }
  for (const item of selected) if (!seen.has(item.id)) reject('RESULT_MISSING', item.id);
  const accepted = [];
  for (const row of results) {
    if (row.status !== 'pass') reject('RESULT_NOT_PASS', row.id + ': ' + row.status);
    for (const [key, diagnostic] of [['nonce', 'NONCE_MISMATCH'], ['input', 'INPUT_MISMATCH'], ['tool', 'TOOL_MISMATCH'], ['platform', 'PLATFORM_MISMATCH']]) {
      if (!context[key] || row[key] !== context[key]) reject(diagnostic, row.id);
    }
    if (!row.location || !row.diagnostic || !Array.isArray(row.prerequisites) || ['build', 'discovery', 'execution'].some(p => !row.prerequisites.includes(p))) reject('SUBJECT_EVIDENCE', row.id);
    if (!Array.isArray(row.evidence) || !row.evidence.length) reject('EVIDENCE_MISSING', row.id);
    const logs = row.evidence.map(name => evidence(context.directory, name));
    accepted.push({ id: row.id, status: 'pass', diagnostic: row.diagnostic, location: row.location, evidence: logs });
  }
  return accepted.sort((a, b) => a.id.localeCompare(b.id, 'en'));
}
/** Ends a Windows process with all its descendants. True only when taskkill ran and says 0 (ended) or 128 (no such
 * process: it has already ended). On a loaded machine one taskkill can miss its 3 seconds and end nothing, and one that
 * ran can fail while the process lives, so it gets three tries. False when none of them worked. */
function taskkill(pid, run = spawnSync) {
  for (let attempt = 0; attempt < 3; attempt++) {
    const { error, status } = run('taskkill.exe', ['/pid', String(pid), '/T', '/F'], { windowsHide: true, timeout: 3000 });
    if (!error && (status === 0 || status === 128)) return true;
  }
  return false;
}
function killTree(child) {
  if (!child?.pid) return;
  // Without its descendants is worse than with them, but a child that lives on would block the runner for ever.
  if (process.platform === 'win32') { if (!taskkill(child.pid)) child.kill(); }
  else { try { process.kill(-child.pid, 'SIGKILL'); } catch {} }
}
async function command(executable, args, context, label, timeoutMs = 60_000, extra = {}) {
  const log = path.join(context.directory, label + '.process.log'), fd = fs.openSync(log, 'wx');
  let child, timer, timedOut = false, spawnError;
  const started = new Date().toISOString();
  const result = await new Promise(resolve => {
    const configured=launch(context.root,executable,args);
    args=configured.args;
    child = spawn(executable, args, { cwd: configured.cwd, env: { ...environment(context.root), ...extra }, windowsHide: true,
      detached: process.platform !== 'win32', stdio: ['ignore', fd, fd], shell: false });
    context.children.add(child);
    child.once('error', error => { spawnError = error.code; });
    timer = setTimeout(() => { timedOut = true; killTree(child); }, timeoutMs);
    child.once('close', (code, signal) => resolve({ executable, args, pid: child.pid, code, signal, timedOut, timeoutMs, spawnError, started, ended: new Date().toISOString() }));
  });
  clearTimeout(timer); context.children.delete(child); fs.closeSync(fd);
  fs.writeFileSync(path.join(context.directory, label + '.command.json'), JSON.stringify(result, null, 2));
  context.commands.push({ ...result, log: path.basename(log), logSha256: fileHash(log) });
  if (spawnError) reject('TOOL_MISSING', label + ': ' + spawnError);
  if (timedOut) reject('CHILD_TIMEOUT', label);
  return { ...result, output: fs.readFileSync(log, 'utf8') };
}
function verifyReport(report, items) {
  const tests = report.results?.tests;
  if (!Array.isArray(tests) || !tests.length) reject('DISCOVERY_EMPTY', 'No executed test records');
  const seen = new Set();
  for (const test of tests) {
    const id = test.labels?.Case;
    if (seen.has(id)) reject('DISCOVERY_DUPLICATE', String(id));
    seen.add(id);
    const item = items.find(row => row.id === id);
    if (!item || test.name !== item.test) reject('DISCOVERY_WRONG', String(id));
    if (test.status === 'skipped') reject('TEST_SKIPPED', id);
    if (test.status !== 'passed') reject('TEST_FAILED', id + ': ' + test.message);
  }
  if (items.some(item => !seen.has(item.id))) reject('DISCOVERY_MISSING', items.filter(item => !seen.has(item.id)).map(item => item.id).join(', '));
  const s = report.results.summary;
  if (s.tests !== items.length || s.passed !== items.length || s.failed || s.skipped || s.pending || s.other
      || report.results.extra?.suites?.some(suite => suite.errors?.length)) reject('REPORT_INCONSISTENT', 'Counts/errors disagree');
  if (report.results.tool?.version?.split('+')[0] !== '4.0.2') reject('TOOL_MISMATCH', 'xUnit identity');
}
async function main(root, args) {
  root = fs.realpathSync(root);
  const options = parse(args);
  if (options.list) { console.log(JSON.stringify(select(discover(root), options), null, 2)); return; }
  const config = { inputs: options.inputs ?? [...INPUTS] };
  const nonce = crypto.randomUUID(), where = workspace.locations(root);
  workspace.assertSharedIgnored(root);
  const lock = where.locks.check;
  fs.mkdirSync(path.dirname(lock), { recursive: true });
  let lockFd;
  try { lockFd = fs.openSync(lock, 'wx'); } catch (error) {
    if (error.code === 'EEXIST') reject('CHECK_LOCKED', 'Another check owns .local/locks/check.lock; interrupted locks require inspection');
    throw error;
  }
  fs.writeFileSync(lockFd, JSON.stringify({ nonce, pid: process.pid, started: new Date().toISOString() }));
  const directory = where.runs('verification', nonce);
  workspace.ensure(directory, where.temp(), where.cliHome, where.nuget.http, where.nuget.scratch);
  const context = { root, directory, nonce, children: new Set(), commands: [], platform: `${process.platform}-${process.arch}-${os.release()}` };
  const failures = [], accepted = [];
  let before, selected = [];
  const interrupted = () => {
    for (const child of context.children) killTree(child);
    fs.writeFileSync(path.join(directory, 'interrupted.json'), JSON.stringify({ nonce, status: 'interrupted' }));
    fs.closeSync(lockFd); fs.unlinkSync(lock); process.exit(130);
  };
  process.once('SIGINT', interrupted); process.once('SIGTERM', interrupted);
  try {
    before = snapshot(root, config); context.input = before.sha256;
    fs.writeFileSync(path.join(directory, 'inputs.json'), JSON.stringify(before, null, 2));
    let sdk, csc, compiler, assembly;
    try {
      const pins = read(path.join(root, 'src/godot-game/tools/verification/toolchain.json'));
      if (process.versions.node !== pins.node) reject('TOOL_MISMATCH', 'Node version');
      sdk = await command('dotnet', ['--version'], context, 'sdk');
      if (sdk.code !== 0 || sdk.output.trim() !== pins.sdk) reject('TOOL_MISMATCH', 'SDK identity');
      const sdks = await command('dotnet', ['--list-sdks'], context, 'sdk-list');
      const sdkLine = sdks.output.split(/\r?\n/).find(line => line.startsWith(pins.sdk + ' ['));
      if (!sdkLine) reject('TOOL_MISMATCH', 'SDK location');
      compiler = path.join(sdkLine.slice(sdkLine.indexOf('[') + 1, -1), pins.sdk, 'Roslyn/bincore/csc.dll');
      csc = await command('dotnet', [compiler, '-version'], context, 'compiler');
      if (csc.code !== 0 || csc.output.trim() !== pins.compiler) reject('TOOL_MISMATCH', 'Compiler identity');
      const hasProject = fs.existsSync(path.join(root, PROJECT));
      if (hasProject) {
        const restore = await command('dotnet', ['restore', PROJECT, '--locked-mode', '--disable-parallel', '-p:NuGetAudit=false'], context, 'restore');
        if (restore.code !== 0) reject('RESTORE_FAILED', 'Exact locked restore');
        const build = await command('dotnet', ['build', PROJECT, '--no-restore', '-p:NuGetAudit=false'], context, 'build');
        if (build.code !== 0) reject('BUILD_FAILED', 'C# proof project');
      }
      const discovered = discover(root);
      fs.writeFileSync(path.join(directory, 'discovery.json'), JSON.stringify(discovered, null, 2));
      selected = select(discovered, options);
      assembly = inside(root, ASSEMBLY);
      context.tool = digest(JSON.stringify({ node: process.versions.node, nodeHash: fileHash(process.execPath), sdk: sdk.output.trim(), compiler: csc.output.trim(), compilerHash: fileHash(compiler), assembly: fileHash(assembly), lock: hasProject ? fileHash(path.join(root, 'src/godot-game/tests/verification/packages.lock.json')) : null }));
    } catch (error) { failures.push({ id: 'selection', status: 'fail', diagnostic: error.diagnostic ?? 'INFRASTRUCTURE_FAILED', message: error.message }); }
    for (const item of selected) {
      const caseDir = path.join(directory, item.id); fs.mkdirSync(caseDir);
      try {
        console.log(`Checking ${item.id}`);
        const childContext = { ...context, directory: caseDir };
        const result = await command('dotnet', [assembly, '--filter-trait', `Case=${item.id}`, '--report-xunit-ctrf', '--report-xunit-ctrf-filename', 'tests.json', '--results-directory', caseDir,
          '--no-ansi', '--progress', 'off', '--parallel', 'none', '--explicit', 'on', '--timeout', CASE_ARGUMENT], childContext, 'test', options.timeoutMs ?? CASE_OUTER_MS,
        { KZ_PROOF_NONCE: nonce, KZ_PROOF_INPUT: context.input, KZ_PROOF_TOOL: context.tool, KZ_PROOF_PLATFORM: context.platform, KZ_PROOF_RESULT_DIRECTORY: caseDir });
        const reportFile = path.join(caseDir, 'tests.json');
        if (!fs.existsSync(reportFile)) reject('REPORT_MISSING', item.id + ': child exit ' + result.code);
        verifyReport(read(reportFile), [item]);
        if (result.code !== 0) reject('CHILD_FAILED', item.id + ': exit ' + result.code);
        const results = fs.readdirSync(caseDir).filter(name => name.endsWith('.proof.json')).map(name => read(path.join(caseDir, name)));
        accepted.push(...reconcile([item], results, { ...context, directory: caseDir }).map(row => ({ ...row, report: { path: item.id + '/tests.json', sha256: fileHash(reportFile) } })));
      } catch (error) { failures.push({ id: item.id, status: 'fail', diagnostic: error.diagnostic ?? 'CHECK_ERROR', message: error.message, log: `${item.id}/test.process.log` }); }
    }
    if (snapshot(root, config).sha256 !== before.sha256) failures.push({ id: 'inputs', status: 'fail', diagnostic: 'SOURCE_CHANGED', message: 'Approved source/documents changed during verification' });
  } catch (error) { failures.push({ id: 'inputs', status: 'fail', diagnostic: error.diagnostic ?? 'INPUT_ERROR', message: error.message }); }
  finally {
    for (const child of context.children) killTree(child);
    process.removeListener('SIGINT', interrupted); process.removeListener('SIGTERM', interrupted);
    // Keep the lock through atomic publication; a competing invocation cannot race it.
  }
  const status = failures.length || !selected.length || accepted.length !== selected.length ? 'fail' : 'pass';
  const summary = { schemaVersion: 1, nonce, status, selected: selected.map(row => row.id), input: context.input, tool: context.tool, platform: context.platform,
    revision: spawnSync('git', ['rev-parse', 'HEAD'], { cwd: root, encoding: 'utf8', windowsHide: true }).stdout?.trim() || 'fixture-without-git',
    results: accepted, failures, commands: context.commands };
  const temporary = path.join(directory, 'summary.json.tmp');
  fs.writeFileSync(temporary, JSON.stringify(summary, null, 2));
  fs.renameSync(temporary, path.join(directory, 'summary.json'));
  fs.closeSync(lockFd); fs.unlinkSync(lock);
  for (const failure of failures) console.error(`${failure.status.toUpperCase()} ${failure.id}: ${failure.diagnostic}${failure.message ? ' — ' + failure.message : ''}${failure.log ? ' [log](' + path.relative(root, path.join(directory, failure.log)).replaceAll('\\', '/') + ')' : ''}`);
  console.log(`${status.toUpperCase()} ${accepted.length}/${selected.length} selected obligations; [summary](${path.relative(root, path.join(directory, 'summary.json')).replaceAll('\\', '/')})`);
  if (status !== 'pass') process.exitCode = 1;
}
module.exports = { reconcile, parse, select, fromListing, requireGroups, discover, snapshot, verifyReport, inside, command, taskkill, killTree, main,
  INPUTS, FLOORS, CONTROL };
if (require.main === module) main(path.resolve(__dirname, '../../../..'), process.argv.slice(2)).catch(error => {
  console.error(`${error.diagnostic ?? 'CHECK_ERROR'}: ${error.message}`); process.exitCode = 1;
});
