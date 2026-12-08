'use strict';

// Proof gate of quick task 261208-1vt. Modes: --self-check [--require-baseline], --baseline [--force], --plan NN,
// --recheck NN, --focus <MTP filter options>, --surfaces, --add-drift --name RE --pattern RE --reason TEXT --plan NN.
// Every run writes only under .local/runs/quick-261208-1vt/<label>; the baseline file holds the drift list and the
// gates ledger. Pure decision functions (normalize, classify, verdict, freshness) are covered by --self-check.
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const crypto = require('node:crypto');
const {spawn, spawnSync} = require('node:child_process');

const root = path.resolve(__dirname, '../../..');
const TOOL = 'quick-261208-1vt';
const BASELINE_FILE = path.join(__dirname, '261208-1vt-BASELINE.json');
const BASE_REVISION = '13a969f0';
const FINAL_PLAN = '29';
const GIB = 2 ** 30;
const CHECKOUT_MIN = 20 * GIB;
const PROFILE_MIN = 10 * GIB;
const TEST_OPTIONS = ['--no-ansi', '--progress', 'off', '--parallel', 'none'];
const SPANS = 'docs/code/engine-generated-spans.json';
const LOGICAL_GODOT = 'src/godot-game/.godot/';
const PHYSICAL_GODOT = 'src/godot-game/game/.godot/';

const workspacePaths = () => require(path.join(root, 'src/godot-game/tools/workspace-paths.cjs'));
const dotnetLaunch = () => require(path.join(root, 'src/godot-game/tools/dotnet.cjs')).launch;
const basic = () => require(path.join(root, 'src/godot-game/tools/game-tests/basic.cjs'));

// ---------------------------------------------------------------------------------------------------------------
// Pure functions

function outsidePlanning(paths) {
  return paths.filter(item => !item.replaceAll('\\', '/').startsWith('.planning/'));
}

function parseStatusZ(text) {
  const entries = String(text).split('\0').filter(Boolean);
  const paths = [];
  for (let index = 0; index < entries.length; index++) {
    const entry = entries[index];
    const code = entry.slice(0, 2);
    paths.push(entry.slice(3));
    if (code[0] === 'R' || code[0] === 'C') paths.push(entries[++index]);
  }
  return paths;
}

function escapeRegExp(text) {
  return text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
}

function normalizeMessage(message, checkout = root) {
  let text = String(message ?? '').replace(/\r/g, '').split('\n')[0].trim();
  text = text.replaceAll('\\', '/');
  const base = checkout.replaceAll('\\', '/');
  if (base) text = text.replace(new RegExp(escapeRegExp(base), 'gi'), '<ROOT>');
  text = text.replace(/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}/gi, '<GUID>');
  text = text.replace(/(?:<ROOT>|[A-Za-z]:|\/)[^\s'"]*?\/(?:temp|tmp)\/[^\s'",;:)]*/gi, '<TEMP>');
  text = text.replace(/(?<![0-9A-Za-z])[0-9a-f]{7,}(?![0-9A-Za-z])/gi, '<HEX>');
  text = text.replace(/[0-9]+/g, '<N>');
  return text;
}

// Every non-empty line normalized like the first and joined with ' | ': drift patterns match this whole text, so an
// entry can name the hash or binding diagnostic that follows a generic first line.
function normalizeDetail(message, checkout = root) {
  return String(message ?? '').replace(/\r/g, '').split('\n').map(line => normalizeMessage(line, checkout))
    .filter(Boolean).join(' | ');
}

function detailOf(failure) {
  return failure.detail ?? (failure.message ? normalizeDetail(failure.message) : failure.normalized ?? '');
}

function methodOf(name) {
  const open = name.indexOf('(');
  return open < 0 ? name : name.slice(0, open);
}

function driftMatch(drift, name, detail) {
  return (drift ?? []).some(entry => new RegExp('^(?:' + entry.name + ')$').test(name)
    && new RegExp(entry.pattern).test(detail));
}

// failures: [{name, normalized, alone: 'passed'|'failed'|'missing'|null}]; previous: the ledger entry before the run.
function classify({failures, skipped, total, baseline, drift, previous, plan}) {
  const baseNames = new Set((baseline?.failures ?? []).map(item => item.name));
  const baseSkips = new Set(baseline?.skipped ?? []);
  const earlier = new Set(previous?.interference ?? []);
  const result = {baseline: [], drift: [], interference: [], repeated: [], new: [], newSkips: [], interferenceAll: [],
    reasons: []};
  for (const failure of failures) {
    if (baseNames.has(failure.name)) result.baseline.push(failure.name);
    else if (driftMatch(drift, failure.name, detailOf(failure))) result.drift.push(failure.name);
    else if (failure.alone === 'passed') {
      result.interferenceAll.push(failure.name);
      if (earlier.has(failure.name)) {
        result.repeated.push(failure.name);
        result.new.push(failure.name);
      } else {
        result.interference.push(failure.name);
      }
    } else {
      result.new.push(failure.name);
    }
  }
  if (baseline) result.newSkips = skipped.filter(name => !baseSkips.has(name));
  if (result.new.length > result.repeated.length) result.reasons.push('NEW_FAILURE');
  if (result.repeated.length) result.reasons.push('REPEATED_INTERFERENCE');
  if (result.newSkips.length) result.reasons.push('NEW_SKIP');
  if (baseline && total < baseline.counts.total) result.reasons.push('TEST_COUNT_DROP');
  if (String(plan) === FINAL_PLAN && result.interferenceAll.length) result.reasons.push('FINAL_INTERFERENCE');
  if (String(plan) === FINAL_PLAN && result.drift.length) result.reasons.push('FINAL_DRIFT');
  return result;
}

function verdict({pr, surfaces, testRun, classification, uncleanEnd, endCodeEqual}) {
  const reasons = [];
  if (!pr || pr.exitCode !== 0) reasons.push('PR_FAILED');
  if (!surfaces || surfaces.bad.length || surfaces.missing.length) reasons.push('SURFACES');
  if (!testRun || !testRun.ok) reasons.push('TEST_RUN');
  reasons.push(...(classification?.reasons ?? []));
  if (!uncleanEnd || uncleanEnd.length || !endCodeEqual) reasons.push('TREE_CHANGED');
  return {pass: reasons.length === 0, reasons, line: reasons.length ? 'GATE FAIL ' + reasons.join(' ') : 'GATE PASS'};
}

// run: saved gate.json (or null); statusPaths: current status paths; diffStart/diffEnd: names differing between the
// run's start/end revision and the current HEAD.
function freshness({run, statusPaths, diffStart, diffEnd}) {
  if (!run) return {fresh: false, reason: 'NO_RUN'};
  if (!run.endRevision || !run.unclean?.end) return {fresh: false, reason: 'INCOMPLETE_RUN'};
  if (run.unclean.start.length) return {fresh: false, reason: 'DIRTY_AT_START'};
  if (run.unclean.end.length) return {fresh: false, reason: 'DIRTY_AT_END'};
  if (outsidePlanning(diffStart).length) return {fresh: false, reason: 'NOT_CODE_EQUAL'};
  if (outsidePlanning(diffEnd).length) return {fresh: false, reason: 'CHANGED_DURING_RUN'};
  if (outsidePlanning(statusPaths).length) return {fresh: false, reason: 'DIRTY_TREE'};
  return {fresh: true, reason: null};
}

function validateBaseline(data) {
  const problems = [];
  const need = (condition, text) => { if (!condition) problems.push(text); };
  need(data && data.schemaVersion === 1, 'schemaVersion 1');
  need(/^[0-9a-f]{40}$/.test(data?.revision ?? ''), 'revision');
  need(data?.codeRevision?.revision === BASE_REVISION && data.codeRevision.codeEqual === true, 'codeRevision');
  need(typeof data?.createdAt === 'string' && Array.isArray(data?.command), 'createdAt and command');
  need(Number.isInteger(data?.durationMs), 'durationMs');
  const counts = data?.counts ?? {};
  need(['total', 'passed', 'failed', 'skipped'].every(key => Number.isInteger(counts[key])), 'counts');
  need(counts.total === counts.passed + counts.failed + counts.skipped, 'counts sum');
  need(Number.isInteger(data?.pr?.exitCode) && 'report' in (data?.pr ?? {}), 'pr');
  need(['ok', 'bad', 'missing'].every(key => Array.isArray(data?.surfaces?.[key])), 'surfaces');
  need(Array.isArray(data?.failures) && data.failures.every(item => typeof item.name === 'string'
    && typeof item.message === 'string'), 'failures');
  need(data?.failures?.length === counts.failed, 'failures count');
  need(Array.isArray(data?.skipped) && data.skipped.length === counts.skipped, 'skipped');
  need(Array.isArray(data?.drift) && data.drift.every(item => {
    try { new RegExp(item.name); new RegExp(item.pattern); } catch { return false; }
    return typeof item.reason === 'string' && item.reason.trim() && /^[0-9]{2}$/.test(item.plan);
  }), 'drift');
  need(Array.isArray(data?.gates) && data.gates.every(item => typeof item.plan === 'string'
    && typeof item.label === 'string' && typeof item.revision === 'string' && typeof item.verdict === 'string'
    && Array.isArray(item.interference)), 'gates');
  return problems;
}

// ---------------------------------------------------------------------------------------------------------------
// Self-check

function selfCheck(requireBaseline) {
  let count = 0;
  const failures = [];
  const expect = (name, actual, expected) => {
    count++;
    const a = JSON.stringify(actual), e = JSON.stringify(expected);
    if (a !== e) failures.push(name + ': expected ' + e + ' got ' + a);
  };
  expect('normalize', normalizeMessage('Expected 3 but got 41 in C:\\Users\\x\\AppData\\Local\\Temp\\ab1\\f.cs\nat x',
    'D:/repo'), 'Expected <N> but got <N> in <TEMP>');
  expect('normalize root and guid', normalizeMessage('D:\\repo\\src\\a.cs id 0f8fad5b-d9cb-469f-a165-70867728950e',
    'D:/repo'), '<ROOT>/src/a.cs id <GUID>');
  expect('normalize hex', normalizeMessage('hash deadbeef12 != 0123abc', 'D:/repo'), 'hash <HEX> != <HEX>');
  expect('normalize local temp', normalizeMessage('at D:/repo/.local/temp/build-12/x.cs: bad', 'D:/repo'),
    'at <TEMP>: bad');
  expect('normalize first line only', normalizeMessage('one\r\ntwo', 'D:/repo'), 'one');
  expect('status parse', parseStatusZ(' M a.cs\0R  new.cs\0old.cs\0?? .planning/x.md\0'),
    ['a.cs', 'new.cs', 'old.cs', '.planning/x.md']);
  expect('outside planning', outsidePlanning(['.planning/a', 'src/b', '.planningx/c']), ['src/b', '.planningx/c']);
  expect('method of', methodOf('A.B.C(x: "(y)")'), 'A.B.C');

  const baseline = {counts: {total: 10}, failures: [{name: 'T.Base', message: 'x'}], skipped: ['T.Skip']};
  const drift = [{name: 'T\\.Ac08\\(.*\\)', pattern: 'stage hash <HEX> mismatch', reason: 'r', plan: '01'}];
  const run = (failures, options = {}) => classify({failures, skipped: options.skipped ?? ['T.Skip'],
    total: options.total ?? 10, baseline, drift, previous: options.previous ?? null, plan: options.plan ?? '01'});
  const f = (name, alone = 'failed', normalized = 'x') => ({name, normalized, alone});
  expect('classify PASS', run([]).reasons, []);
  expect('classify BASELINE', [run([f('T.Base')]).baseline, run([f('T.Base')]).reasons], [['T.Base'], []]);
  const driftRow = f('T.Ac08(id: 1)', 'failed', 'stage hash <HEX> mismatch');
  expect('classify DRIFT', [run([driftRow]).drift, run([driftRow]).reasons], [['T.Ac08(id: 1)'], []]);
  expect('classify DRIFT needs pattern', run([f('T.Ac08(id: 1)', 'failed', 'other')]).reasons, ['NEW_FAILURE']);
  expect('detail normalization', normalizeDetail('Assert failed\r\n  at check.cjs:15\r\n\r\n  diagnostic: 1a2b3c4d5e', 'D:/repo'),
    'Assert failed | at check.cjs:<N> | diagnostic: <HEX>');
  const later = {name: 'T.Ac08(id: 2)', alone: 'failed', normalized: 'generic first line',
    message: 'generic first line\nstage hash 0123abcd mismatch'};
  expect('classify DRIFT on a later line', run([later]).drift, ['T.Ac08(id: 2)']);
  expect('classify NEW', [run([f('T.New')]).new, run([f('T.New')]).reasons], [['T.New'], ['NEW_FAILURE']]);
  expect('classify NEW missing alone', run([f('T.New', 'missing')]).reasons, ['NEW_FAILURE']);
  const interference = run([f('T.Flaky', 'passed')]);
  expect('classify INTERFERENCE', [interference.interference, interference.interferenceAll, interference.reasons],
    [['T.Flaky'], ['T.Flaky'], []]);
  const repeated = run([f('T.Flaky', 'passed')], {previous: {interference: ['T.Flaky']}});
  expect('classify REPEATED_INTERFERENCE', [repeated.new, repeated.repeated, repeated.reasons],
    [['T.Flaky'], ['T.Flaky'], ['REPEATED_INTERFERENCE']]);
  expect('classify interference other test', run([f('T.Flaky', 'passed')], {previous: {interference: ['T.X']}}).reasons,
    []);
  expect('classify NEW_SKIP', run([], {skipped: ['T.Skip', 'T.Other']}).reasons, ['NEW_SKIP']);
  expect('classify TEST_COUNT_DROP', run([], {total: 9}).reasons, ['TEST_COUNT_DROP']);
  expect('classify FINAL_INTERFERENCE', run([f('T.Flaky', 'passed')], {plan: '29'}).reasons, ['FINAL_INTERFERENCE']);
  expect('classify FINAL_DRIFT', run([driftRow], {plan: '29'}).reasons, ['FINAL_DRIFT']);
  expect('classify plan 29 PASS', run([f('T.Base')], {plan: '29'}).reasons, []);

  const ok = {pr: {exitCode: 0}, surfaces: {bad: [], missing: []}, testRun: {ok: true},
    classification: run([]), uncleanEnd: [], endCodeEqual: true};
  expect('verdict PASS', verdict(ok).line, 'GATE PASS');
  expect('verdict TREE_CHANGED dirty end', verdict({...ok, uncleanEnd: ['src/a.cs']}).line, 'GATE FAIL TREE_CHANGED');
  expect('verdict TREE_CHANGED head moved', verdict({...ok, endCodeEqual: false}).line, 'GATE FAIL TREE_CHANGED');
  expect('verdict PR and SURFACES', verdict({...ok, pr: {exitCode: 1}, surfaces: {bad: ['x'], missing: []}}).line,
    'GATE FAIL PR_FAILED SURFACES');
  expect('verdict NEW', verdict({...ok, classification: run([f('T.New')])}).line, 'GATE FAIL NEW_FAILURE');
  expect('DIRTY_TREE detection', outsidePlanning(parseStatusZ('?? src/new.cs\0?? .planning/q/x.json\0')), ['src/new.cs']);

  const saved = {endRevision: 'b', unclean: {start: [], end: []}};
  const fresh = input => freshness({run: saved, statusPaths: [], diffStart: [], diffEnd: [], ...input});
  expect('fresh clean and code-equal', fresh({}), {fresh: true, reason: null});
  expect('fresh planning-only differences', fresh({diffStart: ['.planning/x.md'], diffEnd: ['.planning/y.md'],
    statusPaths: ['.planning/z.md']}), {fresh: true, reason: null});
  expect('STALE_RUN no run', fresh({run: null}).reason, 'NO_RUN');
  expect('STALE_RUN dirty at start', fresh({run: {...saved, unclean: {start: ['src/a'], end: []}}}).reason,
    'DIRTY_AT_START');
  expect('STALE_RUN dirty at end', fresh({run: {...saved, unclean: {start: [], end: ['src/a']}}}).reason,
    'DIRTY_AT_END');
  expect('STALE_RUN incomplete', fresh({run: {unclean: {start: []}}}).reason, 'INCOMPLETE_RUN');
  expect('STALE_RUN not code-equal', fresh({diffStart: ['src/a.cs']}).reason, 'NOT_CODE_EQUAL');
  expect('STALE_RUN changed during run', fresh({diffEnd: ['src/a.cs']}).reason, 'CHANGED_DURING_RUN');
  expect('STALE_RUN dirty now', fresh({statusPaths: ['src/a.cs']}).reason, 'DIRTY_TREE');
  expect('stale gate line', staleLine({fresh: false, reason: 'NOT_CODE_EQUAL'}), 'GATE FAIL STALE_RUN NOT_CODE_EQUAL');

  const sample = {schemaVersion: 1, revision: 'a'.repeat(40), codeRevision: {revision: BASE_REVISION, codeEqual: true,
    differences: []}, createdAt: 'x', command: [], durationMs: 1, counts: {total: 3, passed: 1, failed: 1, skipped: 1},
  pr: {exitCode: 0, report: null}, surfaces: {ok: [], bad: [], missing: []}, failures: [{name: 'a', message: 'b'}],
  skipped: ['c'], drift: [], gates: []};
  expect('baseline shape sample', validateBaseline(sample), []);
  expect('baseline shape broken', validateBaseline({...sample, drift: [{name: '(', pattern: 'x', reason: 'r',
    plan: '01'}]}), ['drift']);
  if (fs.existsSync(BASELINE_FILE)) {
    expect('baseline file shape', validateBaseline(JSON.parse(fs.readFileSync(BASELINE_FILE, 'utf8'))), []);
  } else if (requireBaseline) {
    failures.push('baseline file missing: ' + BASELINE_FILE);
  }
  if (failures.length) {
    for (const failure of failures) console.error('FAIL ' + failure);
    console.log('SELF-CHECK FAIL ' + failures.length + '/' + count);
    return 1;
  }
  console.log('SELF-CHECK PASS ' + count);
  return 0;
}

function staleLine(result) {
  return 'GATE FAIL STALE_RUN ' + result.reason;
}

// ---------------------------------------------------------------------------------------------------------------
// Git, disk, files

function git(...args) {
  const result = spawnSync('git', args, {cwd: root, encoding: 'utf8', windowsHide: true, maxBuffer: 1 << 28});
  if (result.error || result.status !== 0) {
    throw new Error('git ' + args.join(' ') + ' failed: ' + (result.error?.message ?? result.stderr));
  }
  return result.stdout;
}

const head = () => git('rev-parse', 'HEAD').trim();
const statusPaths = () => parseStatusZ(git('status', '--porcelain=v1', '-z', '--untracked-files=all'));
const diffNames = (a, b) => git('diff', '--name-only', '-z', a, b).split('\0').filter(Boolean);

function disk() {
  const free = target => { const stat = fs.statfsSync(target); return Number(stat.bavail) * Number(stat.bsize); };
  const home = os.homedir();
  const drive = target => process.platform === 'win32' ? path.parse(path.resolve(target)).root.toUpperCase()
    : String(fs.statSync(target).dev);
  const same = drive(root) === drive(home);
  const checks = [{name: 'checkout', path: root, free: free(root), minimum: CHECKOUT_MIN}];
  if (!same) checks.push({name: 'profile', path: home, free: free(home), minimum: PROFILE_MIN});
  const low = checks.filter(item => item.free < item.minimum);
  return {ok: low.length === 0, sameDrive: same,
    checks: checks.map(item => ({...item, freeGiB: +(item.free / GIB).toFixed(1), minimumGiB: item.minimum / GIB}))};
}

function requireDisk(record) {
  const result = disk();
  if (record) record.disk = result;
  if (!result.ok) {
    for (const item of result.checks) console.error(item.name + ' ' + item.path + ' free ' + item.freeGiB + ' GiB, minimum '
      + item.minimumGiB + ' GiB');
    console.error('Free space as in docs/workflow/cleanup.md ("During a task"), with workspace-cleanup.cjs --apply --path.');
    console.log('DISK_LOW');
    process.exit(2);
  }
  return result;
}

function runsRoot() {
  return workspacePaths().locations(root).runs(TOOL);
}

function nextLabel(base) {
  const runs = runsRoot();
  if (!fs.existsSync(path.join(runs, base))) return base;
  for (let index = 2; ; index++) if (!fs.existsSync(path.join(runs, base + '-' + index))) return base + '-' + index;
}

function newRunFolder(label) {
  const folder = path.join(runsRoot(), label);
  fs.mkdirSync(path.dirname(folder), {recursive: true});
  fs.mkdirSync(folder);
  return folder;
}

function stamp() {
  return new Date().toISOString().replace(/[-:]/g, '').replace(/\.\d+Z$/, 'Z');
}

function writeJson(file, value) {
  fs.writeFileSync(file, JSON.stringify(value, null, 2) + '\n');
}

function readBaseline() {
  return fs.existsSync(BASELINE_FILE) ? JSON.parse(fs.readFileSync(BASELINE_FILE, 'utf8')) : null;
}

function planId(value) {
  if (!/^[0-9]{1,2}$/.test(value ?? '')) throw new Error('plan number NN required');
  return value.padStart(2, '0');
}

// ---------------------------------------------------------------------------------------------------------------
// Processes

function runProcess(executable, args, {cwd, env, folder, name}) {
  const out = path.join(folder, name + '.stdout.log');
  const err = path.join(folder, name + '.stderr.log');
  const outFd = fs.openSync(out, 'w');
  const errFd = fs.openSync(err, 'w');
  const started = Date.now();
  return new Promise(resolve => {
    const child = spawn(executable, args, {cwd, env, stdio: ['ignore', outFd, errFd], windowsHide: true});
    let spawnError;
    child.once('error', error => { spawnError = error; });
    child.once('close', (code, signal) => {
      fs.closeSync(outFd);
      fs.closeSync(errFd);
      const record = {executable, args, cwd, exitCode: code ?? -1, signal, durationMs: Date.now() - started,
        spawnError: spawnError?.message, stdout: out, stderr: err};
      writeJson(path.join(folder, name + '.json'), record);
      resolve(record);
    });
  });
}

function testEnv() {
  return workspacePaths().isolationEnv(root, {DOTNET_CLI_TELEMETRY_OPTOUT: '1', DOTNET_NOLOGO: '1', PHASE1_ROOT: root});
}

async function dotnet(args, folder, name, env) {
  const child = dotnetLaunch()(root, 'dotnet', args);
  return runProcess('dotnet', child.args, {cwd: child.cwd, env, folder, name});
}

async function runPr(folder) {
  const record = await runProcess(process.execPath, ['src/godot-game/tools/game-tests/check.cjs', '--pr'],
    {cwd: root, env: process.env, folder, name: 'pr'});
  const text = fs.readFileSync(record.stdout, 'utf8') + '\n' + fs.readFileSync(record.stderr, 'utf8');
  const matches = [...text.matchAll(/Report (\S.*summary\.json)/g)];
  return {exitCode: record.exitCode, report: matches.length ? matches.at(-1)[1].trim() : null,
    durationMs: record.durationMs, last: text.trim().split('\n').slice(-3)};
}

function surfaces() {
  const spans = JSON.parse(fs.readFileSync(path.join(root, SPANS), 'utf8'));
  const cohort = spans.producerInventories.find(item => item.id === spans.currentProducerReplay.cohort);
  if (!cohort) throw new Error('current producer replay cohort not found');
  const result = {cohort: cohort.id, ok: [], bad: [], missing: []};
  for (const surface of cohort.surfaces) {
    if (!surface.path.startsWith(LOGICAL_GODOT)) throw new Error('unexpected surface path ' + surface.path);
    const physical = path.join(root, PHYSICAL_GODOT + surface.path.slice(LOGICAL_GODOT.length));
    if (!fs.existsSync(physical)) { result.missing.push(surface.path); continue; }
    const hash = crypto.createHash('sha256').update(fs.readFileSync(physical)).digest('hex');
    (hash === surface.sha256 ? result.ok : result.bad).push(surface.path);
  }
  return result;
}

function readCtrf(file) {
  const data = JSON.parse(fs.readFileSync(file, 'utf8'));
  const tests = data.results.tests.map(test => ({name: test.name, status: test.status,
    message: [test.message, test.trace].find(value => typeof value === 'string' && value.trim()) ?? ''}));
  const failed = tests.filter(test => test.status !== 'passed' && test.status !== 'skipped');
  return {
    total: tests.length,
    passed: tests.filter(test => test.status === 'passed').length,
    passedNames: tests.filter(test => test.status === 'passed').map(test => test.name),
    skipped: tests.filter(test => test.status === 'skipped').map(test => test.name).sort(),
    failures: failed.map(test => ({name: test.name, status: test.status, message: test.message,
      normalized: normalizeMessage(test.message), detail: normalizeDetail(test.message)})).sort((a, b) => a.name.localeCompare(b.name)),
  };
}

async function testRun(folder, name, filter, env, timeout) {
  const results = path.join(folder, name);
  fs.mkdirSync(results);
  const assembly = path.join(root, basic().assemblyPath);
  const record = await dotnet([assembly, ...filter, ...TEST_OPTIONS, '--timeout', timeout, '--report-xunit-ctrf',
    '--report-xunit-ctrf-filename', 'tests.json', '--results-directory', results], folder, name, env);
  const file = path.join(results, 'tests.json');
  if (!fs.existsSync(file)) return {ok: false, exitCode: record.exitCode, durationMs: record.durationMs};
  return {ok: true, exitCode: record.exitCode, durationMs: record.durationMs, ...readCtrf(file)};
}

// Re-runs each candidate failure alone, one run per test method; records 'passed', 'failed' or 'missing' per row.
async function aloneRuns(folder, candidates, env) {
  const methods = [...new Set(candidates.map(item => methodOf(item.name)))];
  const outcome = new Map();
  for (const [index, method] of methods.entries()) {
    const run = await testRun(folder, 'alone-' + (index + 1), ['--filter-method', method], env, '2h');
    for (const item of candidates.filter(row => methodOf(row.name) === method)) {
      let status = 'missing';
      if (run.ok && run.failures.some(row => row.name === item.name)) status = 'failed';
      else if (run.ok && run.passedNames.includes(item.name)) status = 'passed';
      outcome.set(item.name, status);
    }
  }
  return outcome;
}

function candidatesOf(failures, baseline) {
  const baseNames = new Set((baseline?.failures ?? []).map(item => item.name));
  return failures.filter(item => !baseNames.has(item.name) && !driftMatch(baseline?.drift, item.name, detailOf(item)));
}

// ---------------------------------------------------------------------------------------------------------------
// Modes

async function baselineMode(force) {
  const started = Date.now();
  const unclean = outsidePlanning(statusPaths());
  const tracked = git('status', '--porcelain', '--untracked-files=no').trim();
  const differences = outsidePlanning(diffNames(BASE_REVISION, 'HEAD'));
  if (unclean.length || tracked || differences.length) {
    console.log('BASELINE_PRECONDITION unclean ' + JSON.stringify(unclean.slice(0, 10)) + ' differences from '
      + BASE_REVISION + ' ' + JSON.stringify(differences.slice(0, 10)));
    return 1;
  }
  if (fs.existsSync(BASELINE_FILE) && !force) {
    console.log('BASELINE_EXISTS ' + BASELINE_FILE + ' (use --force)');
    return 1;
  }
  const record = {};
  requireDisk(record);
  const revision = head();
  const label = nextLabel('baseline');
  const folder = newRunFolder(label);
  console.log('Run folder ' + folder);
  const pr = await runPr(folder);
  console.log('PR exit ' + pr.exitCode + ' report ' + pr.report);
  const surface = surfaces();
  console.log('SURFACES ok ' + surface.ok.length + ' bad ' + surface.bad.length + ' missing ' + surface.missing.length);
  const env = testEnv();
  const whole = await testRun(folder, 'whole', [], env, '6h');
  if (!whole.ok) {
    console.log('BASELINE_RUN_FAILED exit ' + whole.exitCode + ' (no tests.json in ' + folder + ')');
    return 1;
  }
  const endRevision = head();
  const endUnclean = outsidePlanning(statusPaths());
  const data = {
    schemaVersion: 1,
    revision,
    codeRevision: {revision: BASE_REVISION, codeEqual: true, differences: []},
    createdAt: new Date(started).toISOString(),
    command: [process.execPath, path.relative(root, __filename).replaceAll('\\', '/'), '--baseline'],
    durationMs: Date.now() - started,
    runFolder: folder,
    disk: record.disk,
    counts: {total: whole.total, passed: whole.passed, failed: whole.failures.length, skipped: whole.skipped.length},
    pr: {exitCode: pr.exitCode, report: pr.report},
    surfaces: {ok: surface.ok, bad: surface.bad, missing: surface.missing},
    failures: whole.failures.map(item => ({name: item.name, status: item.status, message: item.normalized})),
    skipped: whole.skipped,
    drift: [],
    gates: [],
  };
  writeJson(path.join(folder, 'baseline-run.json'), {...data, endRevision, endUnclean, raw: whole.failures});
  writeJson(BASELINE_FILE, data);
  console.log('BASELINE total ' + whole.total + ' passed ' + whole.passed + ' failed ' + whole.failures.length
    + ' skipped ' + whole.skipped.length + ' written ' + BASELINE_FILE);
  if (endRevision !== revision || endUnclean.length) {
    console.log('BASELINE_TREE_CHANGED ' + JSON.stringify(endUnclean.slice(0, 10)));
    return 1;
  }
  if (pr.exitCode !== 0) {
    console.log('BASELINE_PR_FAILED report ' + pr.report);
    return 1;
  }
  if (surface.bad.length || surface.missing.length) {
    console.log('BASELINE_SURFACES_FAILED');
    return 1;
  }
  return 0;
}

function report(label, classification) {
  const lists = {BASELINE: classification.baseline, DRIFT: classification.drift, INTERFERENCE:
    classification.interference, NEW: classification.new, 'NEW SKIP': classification.newSkips};
  for (const [name, list] of Object.entries(lists)) {
    console.log(name + ' ' + list.length);
    if (name !== 'BASELINE') for (const item of list) console.log('  ' + item);
  }
  console.log('Label ' + label);
}

async function planMode(plan) {
  const startUnclean = outsidePlanning(statusPaths());
  if (startUnclean.length) {
    console.log('GATE FAIL DIRTY_TREE ' + startUnclean.slice(0, 5).join(' '));
    return 1;
  }
  const baseline = readBaseline();
  if (!baseline) {
    console.log('GATE FAIL NO_BASELINE');
    return 1;
  }
  const record = {};
  requireDisk(record);
  const started = Date.now();
  const startRevision = head();
  const label = nextLabel('plan-' + plan);
  const folder = newRunFolder(label);
  console.log('Run folder ' + folder);
  const gate = {plan, label, folder, startRevision, endRevision: null, unclean: {start: startUnclean, end: null},
    startedAt: new Date(started).toISOString(), disk: record.disk, timings: {}};
  writeJson(path.join(folder, 'gate.json'), {...gate, status: 'running'});
  let mark = Date.now();
  gate.pr = await runPr(folder);
  gate.timings.prMs = Date.now() - mark;
  console.log('PR exit ' + gate.pr.exitCode + ' report ' + gate.pr.report);
  const surface = surfaces();
  gate.surfaces = surface;
  console.log('SURFACES ok ' + surface.ok.length + ' bad ' + surface.bad.length + ' missing ' + surface.missing.length);
  const env = testEnv();
  mark = Date.now();
  const whole = await testRun(folder, 'whole', [], env, '6h');
  gate.timings.wholeMs = Date.now() - mark;
  gate.testRun = {ok: whole.ok, exitCode: whole.exitCode};
  gate.totals = whole.ok ? {total: whole.total, passed: whole.passed, failed: whole.failures.length,
    skipped: whole.skipped.length} : null;
  gate.skipped = whole.skipped ?? [];
  gate.failures = whole.failures ?? [];
  mark = Date.now();
  const outcome = await aloneRuns(folder, candidatesOf(gate.failures, baseline), env);
  gate.timings.aloneMs = Date.now() - mark;
  for (const failure of gate.failures) failure.alone = outcome.get(failure.name) ?? null;
  gate.endRevision = head();
  gate.unclean.end = outsidePlanning(statusPaths());
  gate.endCodeEqual = outsidePlanning(diffNames(startRevision, gate.endRevision)).length === 0;
  const ledger = baseline.gates ?? [];
  const previous = ledger.length ? ledger.at(-1) : null;
  const classification = classify({failures: gate.failures, skipped: gate.skipped, total: whole.total ?? 0, baseline,
    drift: baseline.drift, previous, plan});
  const result = verdict({pr: gate.pr, surfaces: surface, testRun: gate.testRun, classification,
    uncleanEnd: gate.unclean.end, endCodeEqual: gate.endCodeEqual});
  gate.previousLedgerLabel = previous?.label ?? null;
  gate.classification = classification;
  gate.verdict = result.line;
  gate.durationMs = Date.now() - started;
  gate.status = 'complete';
  writeJson(path.join(folder, 'gate.json'), gate);
  const fresh = readBaseline();
  fresh.gates.push({plan, label, revision: startRevision, verdict: result.line,
    interference: classification.interferenceAll});
  writeJson(BASELINE_FILE, fresh);
  report(label, classification);
  if (gate.totals) console.log('Totals ' + JSON.stringify(gate.totals));
  console.log(result.line);
  return result.pass ? 0 : 1;
}

function newestRun(plan) {
  const runs = runsRoot();
  if (!fs.existsSync(runs)) return null;
  const pattern = new RegExp('^plan-' + plan + '(?:-([0-9]+))?$');
  const labels = fs.readdirSync(runs).filter(name => pattern.test(name))
    .sort((a, b) => Number(pattern.exec(a)[1] ?? 1) - Number(pattern.exec(b)[1] ?? 1));
  if (!labels.length) return null;
  const label = labels.at(-1);
  const file = path.join(runs, label, 'gate.json');
  return {label, file, gate: fs.existsSync(file) ? JSON.parse(fs.readFileSync(file, 'utf8')) : null};
}

async function recheckMode(plan) {
  const newest = newestRun(plan);
  const current = head();
  const run = newest?.gate && newest.gate.status === 'complete' ? newest.gate : null;
  const state = freshness({run: newest ? (run ?? {unclean: {start: []}}) : null, statusPaths: statusPaths(),
    diffStart: run ? diffNames(run.startRevision, current) : [], diffEnd: run ? diffNames(run.endRevision, current) : []});
  if (!state.fresh) {
    console.log(staleLine(state));
    return 1;
  }
  const baseline = readBaseline();
  const index = baseline.gates.findIndex(entry => entry.plan === plan && entry.label === run.label);
  const previous = index > 0 ? baseline.gates[index - 1] : index === 0 ? null : baseline.gates.at(-1) ?? null;
  const classification = classify({failures: run.failures, skipped: run.skipped, total: run.totals?.total ?? 0,
    baseline, drift: baseline.drift, previous, plan});
  const result = verdict({pr: run.pr, surfaces: run.surfaces, testRun: run.testRun, classification,
    uncleanEnd: run.unclean.end, endCodeEqual: run.endCodeEqual});
  if (index >= 0) {
    baseline.gates[index].verdict = result.line;
    baseline.gates[index].interference = classification.interferenceAll;
    baseline.gates[index].rechecked = new Date().toISOString();
    writeJson(BASELINE_FILE, baseline);
  }
  run.rechecks = [...(run.rechecks ?? []), {at: new Date().toISOString(), head: current, verdict: result.line,
    classification}];
  writeJson(newest.file, run);
  report(run.label, classification);
  console.log('Run revision ' + run.startRevision + ' HEAD ' + current);
  console.log(result.line);
  return result.pass ? 0 : 1;
}

async function focusMode(filter) {
  if (!filter.length) throw new Error('--focus needs MTP filter options');
  requireDisk(null);
  const label = 'focus-' + stamp();
  const folder = newRunFolder(nextLabel(label));
  console.log('Run folder ' + folder);
  const env = testEnv();
  const revision = head();
  const prepared = [
    await runProcess(process.execPath, ['src/godot-game/tools/verification/bootstrap.cjs', '--prepare'],
      {cwd: root, env, folder, name: 'toolchain'}),
    await dotnet(['restore', 'KingdomZombies.slnx', '--locked-mode', '--disable-parallel', '-p:NuGetAudit=false'],
      folder, 'restore', env),
  ];
  const failedStep = prepared.find(step => step.exitCode !== 0);
  if (failedStep) {
    console.log('FOCUS FAIL PREPARE ' + path.basename(failedStep.stdout));
    return 1;
  }
  basic().verifyRestoredPackages({root, env}, folder);
  const build = await dotnet(['build', 'KingdomZombies.slnx', '--no-restore', '--disable-build-servers',
    '-p:UseSharedCompilation=false', '-nodeReuse:false', '-p:NuGetAudit=false', '-p:SourceRevisionId=' + revision,
    '-v:q'], folder, 'build', env);
  if (build.exitCode !== 0) {
    const text = fs.readFileSync(build.stdout, 'utf8').split('\n').filter(line => /error/i.test(line)).slice(0, 20);
    for (const line of text) console.log(line.trim());
    console.log('FOCUS FAIL BUILD ' + build.stdout);
    return 1;
  }
  const run = await testRun(folder, 'focus', filter, env, '6h');
  if (!run.ok) {
    console.log('FOCUS FAIL TEST_RUN exit ' + run.exitCode);
    return 1;
  }
  const baseline = readBaseline();
  const outcome = await aloneRuns(folder, candidatesOf(run.failures, baseline), env);
  for (const failure of run.failures) failure.alone = outcome.get(failure.name) ?? null;
  const classification = classify({failures: run.failures, skipped: run.skipped, total: run.total, baseline,
    drift: baseline?.drift, previous: null, plan: 'focus'});
  writeJson(path.join(folder, 'focus.json'), {revision, filter, totals: {total: run.total, passed: run.passed},
    failures: run.failures, skipped: run.skipped, classification});
  report(label, classification);
  for (const failure of run.failures.filter(item => classification.new.includes(item.name))) {
    console.log('  ' + failure.name + ': ' + failure.message.split('\n')[0].slice(0, 400));
  }
  const ok = run.total > 0 && classification.new.length === 0 && classification.newSkips.length === 0;
  console.log(ok ? 'FOCUS PASS ' + run.total : 'FOCUS FAIL ' + (run.total ? 'NEW' : 'NO_TESTS') + ' ' + run.total);
  return ok ? 0 : 1;
}

function surfacesMode() {
  const result = surfaces();
  for (const item of result.bad) console.log('BAD ' + item);
  for (const item of result.missing) console.log('MISSING ' + item);
  console.log('SURFACES ok ' + result.ok.length + ' bad ' + result.bad.length + ' missing ' + result.missing.length);
  return result.bad.length || result.missing.length ? 1 : 0;
}

function addDriftMode(options) {
  const {name, pattern, reason} = options;
  const plan = planId(options.plan);
  if (!name || !pattern || !reason?.trim()) throw new Error('--add-drift needs --name, --pattern, --reason, --plan');
  new RegExp('^(?:' + name + ')$');
  new RegExp(pattern);
  const baseline = readBaseline();
  if (!baseline) throw new Error('baseline missing');
  baseline.drift.push({name, pattern, reason: reason.trim(), plan, addedAt: new Date().toISOString()});
  writeJson(BASELINE_FILE, baseline);
  console.log('DRIFT added ' + baseline.drift.length);
  return 0;
}

function options(args) {
  const result = {};
  for (let index = 0; index < args.length; index++) {
    const key = args[index];
    if (!key.startsWith('--')) throw new Error('unexpected ' + key);
    const next = args[index + 1];
    if (next !== undefined && !next.startsWith('--')) { result[key.slice(2)] = next; index++; }
    else result[key.slice(2)] = true;
  }
  return result;
}

async function main(args) {
  const mode = args[0];
  if (mode === '--self-check') return selfCheck(args.includes('--require-baseline'));
  if (mode === '--baseline') return baselineMode(args.includes('--force'));
  if (mode === '--plan') return planMode(planId(args[1]));
  if (mode === '--recheck') return recheckMode(planId(args[1]));
  if (mode === '--focus') return focusMode(args.slice(1));
  if (mode === '--surfaces') return surfacesMode();
  if (mode === '--add-drift') return addDriftMode(options(args.slice(1)));
  console.error('usage: proof-gate.cjs --self-check [--require-baseline] | --baseline [--force] | --plan NN | '
    + '--recheck NN | --focus <MTP filter options> | --surfaces | --add-drift --name RE --pattern RE --reason TEXT --plan NN');
  return 2;
}

module.exports = {normalizeMessage, normalizeDetail, parseStatusZ, outsidePlanning, classify, verdict, freshness, validateBaseline, methodOf};

if (require.main === module) {
  main(process.argv.slice(2)).then(code => { process.exitCode = code; }, error => {
    console.error(error.stack ?? error.message);
    process.exitCode = 1;
  });
}
