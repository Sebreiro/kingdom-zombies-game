'use strict';

const fs = require('node:fs');
const path = require('node:path');
const {randomUUID, createHash} = require('node:crypto');
const workspace = require('../workspace-paths.cjs');
const processes = require('../lan-checks/processes.cjs');
const {exact, reconcile, relative, requiredFile, writeJson} = require('./report.cjs');
const {groupLimit, loadDriver, finishedName, endFiles} = require('./scenario-group.cjs');
const {clearLock} = require('../gameplay-checks/desktop-lock.cjs');

const tools = 'src/godot-game/tools';
const limits = {
  'gameplay-checks': 70 * 60_000,
  'lan-checks': 35 * 60_000,
  // A passing content.native-permissions case alone takes about 65 minutes.
  'asset-pipeline': 150 * 60_000,
  verification: 2 * 60 * 60_000
};
// The time a gameplay-checks child spends outside its cases' own deadlines (startup, tool identity, reports).
const gameplayStartMs = 5 * 60_000;

// A child's limit covers the worst case of the deadlines its selected cases already carry, so a slow case fails on
// its own deadline before the whole child times out. For gameplay-checks that is the sum of every selected case's
// deadline plus gameplayStartMs, and never below the base limit; every other adapter keeps its base limit.
function childLimit(adapter, rows) {
  const base = limits[adapter];
  if (adapter !== 'gameplay-checks') return base;
  const gameplay = require('../gameplay-checks/check.cjs');
  const catalog = JSON.parse(fs.readFileSync(path.join(__dirname, '../gameplay-checks/required-cases.json'), 'utf8'));
  const ids = new Set(rows.flatMap(row => row.legacyIds ?? [row.legacyId]));
  const worst = catalog.cases.filter(item => ids.has(item.id))
    .reduce((sum, item) => sum + gameplay.caseDeadlineMs(item), 0);
  return Math.max(base, worst + gameplayStartMs);
}

function tasks(selected) {
  const batches = new Map();
  for (const row of selected) {
    const key = row.adapter === 'basic' ? 'basic'
      : row.adapter === 'verification' ? row.id
      : row.adapter === 'scenario' ? row.runGroup
      : row.adapter + '.' + (Number(row.tier) === 3 ? 'rendered' : 'headless');
    if (!batches.has(key)) batches.set(key, []);
    batches.get(key).push(row);
  }
  // Use the prepared game build before standalone verification runs.
  const order = ([id, rows]) => id === 'basic' ? 0 : rows[0].adapter === 'verification' ? 2 : 1;
  return [...batches].sort((left, right) => order(left) - order(right));
}

function childArgs(adapter, rows) {
  // A verification row without a repair list runs its whole group; the runner finds the cases in the test assembly.
  if (adapter === 'verification' && rows.length === 1 && !rows[0].legacyIds) {
    return [tools + '/verification/check.cjs', '--group', rows[0].legacyId];
  }
  const ids = rows.flatMap(row => row.legacyIds ?? [row.legacyId]);
  if (!ids.length || ids.some(id => !id)) throw new Error('Missing case identities for ' + adapter);
  return [tools + '/' + adapter + '/check.cjs', adapter === 'verification' ? '--cases' : '--case', ids.join(',')];
}

async function command(context, executable, args, timeout) {
  const file = 'child-' + randomUUID() + '.json';
  let record;
  try {
    record = await processes.run(executable, args, {cwd: context.root, env: process.env, onOutput: text => process.stdout.write(text)}, timeout);
  } catch (error) {
    record = error.record ?? {executable, args, error: error.message};
  }
  const log = writeJson(context.directory, file, record);
  return {record, log: relative(context.directory, log)};
}

// A file time comes from the filesystem clock, which can trail Date.now() by a clock tick. A run reads its start from
// that clock, so a report written after the start is never dated before it.
function fileClock(directory) {
  const probe = path.join(directory, 'clock-' + randomUUID());
  fs.writeFileSync(probe, '', {flag: 'wx'});
  try {
    return fs.statSync(probe).mtimeMs;
  } finally {
    fs.rmSync(probe);
  }
}

function readLegacy(context, adapter, file, started) {
  const checkout = workspace.locations(context.root).runs(adapter);
  const owned = requiredFile(checkout, path.resolve(context.root, file));
  if (fs.statSync(owned).mtimeMs < started) throw new Error('Legacy report predates shared run: ' + owned);
  const report = JSON.parse(fs.readFileSync(owned, 'utf8'));
  if (report.revision !== context.revision) throw new Error('Legacy report revision mismatch: ' + owned);
  return {report, path: relative(context.root, owned)};
}

function blocked(rows, error, artifacts = []) {
  return rows.map(row => ({id: row.id, status: 'blocked', message: error.message, artifacts}));
}

async function legacy(context, adapter, rows) {
  const args = childArgs(adapter, rows);
  if (adapter === 'asset-pipeline' && Number(rows[0].tier) === 3) args.splice(1, 2, '--hub-smoke');
  const started = fileClock(context.directory);
  const {record, log} = await command(context, process.execPath, args, childLimit(adapter, rows));
  if (!record.streamsClosed || record.timedOut || record.spawnError || record.signal) {
    return blocked(rows, new Error(record.timedOut ? 'Child process timed out' : record.spawnError ?? 'Child did not complete'), [log]);
  }
  try {
    const output = record.stdout.split(/\r?\n/);
    if (adapter === 'asset-pipeline') return assetResults(context, rows, output, record, log, started);
    const summary = output.findLast(line => line.includes('selected obligations;') || /^(PASS|FAIL) \d+\/\d+;/.test(line));
    const filename = summary?.match(/\[summary\]\((.*)\)$/)?.[1] ?? summary?.split('; ').at(-1);
    if (!filename) throw new Error('Child did not publish a summary.');
    const {report, path: reportPath} = readLegacy(context, adapter, filename, started);
    const wholeGroup = adapter === 'verification' && rows.every(row => !row.legacyIds);
    if (wholeGroup && !report.selected.length) {
      throw new Error('The verification group selected no cases: ' + report.failures.map(item => item.diagnostic).join(', '));
    }
    if (!wholeGroup) exact(rows.flatMap(row => row.legacyIds ?? [row.legacyId]), report.selected);
    const details = [...report.results, ...(adapter === 'verification' ? report.failures.filter(row => row.id !== 'inputs') : [])];
    exact(report.selected, details.map(row => row.id));
    return rows.map(row => {
      const members = details.filter(result => (wholeGroup ? report.selected : row.legacyIds ?? [row.legacyId]).includes(result.id));
      const failure = members.find(result => result.status !== 'pass');
      const independentFailure = details.some(result => result.status !== 'pass') &&
        !report.failures?.some(result => result.id === 'inputs');
      const status = failure?.status ?? (independentFailure || record.code === 0 && report.status === 'pass' ? 'pass' : 'fail');
      const launchCount = adapter === 'lan-checks' && row.tier === 2
        ? members.reduce((count, result) => count + (result.peers?.length ?? 0), 0)
        : report.launches?.length ?? Number(members.some(result => result.nativeLog));
      return {id: row.id, status, message: status === 'pass' ? undefined : failure?.message ?? failure?.diagnostic ?? 'Suite reported non-success',
        artifacts: [log], legacyReport: reportPath, members, launchCount, durationMilliseconds: members[0]?.durationMilliseconds};
    });
  } catch (error) {
    return blocked(rows, error, [log]);
  }
}

function assetResults(context, rows, output, record, log, started) {
  if (Number(rows[0].tier) === 3) {
    exact(['rendered.hub-navigation'], rows.map(row => row.legacyId));
    const stdout = record.stdout.trim();
    const first = stdout.lastIndexOf('\n{');
    const report = JSON.parse(first < 0 ? stdout : stdout.slice(first + 1));
    if (report.id !== 'rendered.hub-smoke' || report.revision !== context.revision) throw new Error('Asset smoke identity mismatch.');
    const assetRoot = workspace.locations(context.root).runs('asset-pipeline');
    const directory = path.resolve(context.root, report.directory);
    relative(assetRoot, directory);
    const verified = readLegacy(context, 'asset-pipeline', report.report, started);
    const checkpoints = verified.report.checkpoints ?? [];
    const judgments = report.judgments ?? [];
    if (record.code === 0 && report.status === 'pass') {
      exact(['P1', 'P2', 'P3', 'P4'], judgments.map(row => row.id));
      if (checkpoints.length < 8) throw new Error('Inspection category evidence missing.');
      const imageValidator = require('../lan-checks/png.cjs').validate;
      for (const judgment of judgments) {
        if (judgment.status !== 'pending-review') throw new Error('Inspection judgment evidence missing: ' + judgment.id);
        exact(judgment.expected, judgment.images.map(image => image.checkpoint));
        for (const {image} of judgment.images) {
          const file = requiredFile(directory, path.resolve(context.root, image.path));
          imageValidator(file, 1280, 720);
        }
      }
    }
    return [{id: rows[0].id, status: record.code === 0 && report.status === 'pass' ? 'pass' : 'fail',
      message: report.message, artifacts: [log], legacyReport: verified.path, launchCount: report.launched, checkpoints, judgments}];
  }
  const receipts = output.map(line => line.match(/^(?:PASS|FAIL) ([A-Za-z0-9._-]+) (.+)$/)).filter(Boolean);
  exact(rows.map(row => row.legacyId), receipts.map(match => match[1]));
  return rows.map(row => {
    const directory = receipts.find(match => match[1] === row.legacyId)[2];
    const {report, path: reportPath} = readLegacy(context, 'asset-pipeline', path.join(directory, 'result.json'), started);
    if (report.id !== row.legacyId && report.caseId !== row.legacyId) throw new Error('Asset case identity mismatch: ' + row.legacyId);
    const status = report.status === 'pass' && record.code !== 0 && receipts.every(match => match[0].startsWith('PASS '))
      ? 'fail' : report.status;
    return {id: row.id, status, message: report.message, artifacts: [log], legacyReport: reportPath,
      launchCount: report.observations?.pid ? 1 : undefined,
      durationMilliseconds: Date.parse(report.finishedAt) - Date.parse(report.startedAt)};
  });
}

async function renderedLan(context, rows) {
  const nonce = randomUUID();
  const directory = path.join(context.directory, nonce);
  fs.mkdirSync(directory);
  fs.writeFileSync(path.join(directory, 'observation.owner'), nonce, {flag: 'wx'});
  const {createIdentity, environment, select} = require('../lan-checks/check.cjs');
  const catalog = require('../lan-checks/required-cases.json');
  // The shared catalog owns the required/planned lifecycle, so its rows may name a planned Phase 11 case.
  const {selected} = select(catalog, ['--case', rows.map(row => row.legacyId).join(',')], {planned: true});
  const suite = {root: context.root, directory, nonce, ...createIdentity(context.root), buildRevision: context.revision,
    env: environment(context.root)};
  const {results, launches} = await require('../lan-checks/scenarios.cjs').run(suite, selected);
  const check = require('../lan-checks/evidence.cjs');
  exact(selected.map(row => row.id), results.map(row => row.id));
  for (const result of results.filter(row => row.status === 'pass')) {
    try {
      check.reconcile([selected.find(row => row.id === result.id)], [result], suite);
    } catch (error) {
      result.status = 'fail';
      result.message = error.message;
    }
  }
  const report = relative(context.directory, writeJson(directory, 'summary.json', {nonce, revision: context.revision, results, launches}));
  return lanOutcomes(rows, results, report, launches.length);
}

// Each shared row takes the result of its own lan-checks ID; a four-player form has an ID distinct from its base (D-49).
function lanOutcomes(rows, results, report, launchCount) {
  exact(rows.map(row => row.legacyId), results.map(row => row.id));
  return rows.map(row => {
    const result = results.find(result => result.id === row.legacyId);
    return {id: row.id, status: result.status, message: result.message, artifacts: [report], launchCount, observations: result};
  });
}

// The results of a group that ended before it could write them. A row that was finished keeps its result. A file that
// its driver declares as one that only the end of the group writes can be missing, and the message says so. A row without
// any other of its files fails, as in a complete run. All other rows are blocked. When every row was finished, the group
// failed in its cleanup, and as in a complete run this counts for the last one.
function finishedRows(rows, directory, reason, prefix, log, atEnd) {
  const file = path.join(directory, finishedName);
  const finished = fs.existsSync(file) ? JSON.parse(fs.readFileSync(file, 'utf8')) : [];
  const last = finished.length === rows.length ? finished.at(-1).id : null;
  return rows.map(row => {
    const result = finished.find(({id}) => id === row.id);
    if (!result) return blocked([row], new Error(reason), [log])[0];
    const known = (result.artifacts ?? []).map(name => path.resolve(directory, name));
    const [there, missing] = [true, false].map(exists => known.filter(name => fs.existsSync(name) === exists)
      .map(name => prefix + '/' + relative(directory, name)));
    const kept = {...result, artifacts: [...there, log]};
    if (row.id === last) return {...kept, status: 'fail', message: [result.message, reason].filter(Boolean).join('\n')};
    if (result.status !== 'pass') return kept;
    const lost = missing.filter(name => !atEnd(path.basename(name)));
    if (lost.length) return {...kept, status: 'fail', message: 'Scenario evidence missing: ' + lost.join(', ')};
    if (!there.length) return {...kept, status: 'fail', message: 'Scenario evidence missing.'};
    return {...kept, message: reason + ' after this case' + (missing.length ? ' and before it wrote '
      + missing.join(', ') : '')};
  });
}

async function scenarioGroup(context, rows) {
  const directory = path.join(context.directory, randomUUID());
  fs.mkdirSync(directory);
  const plan = writeJson(directory, 'plan.json', {context: {...context, directory}, rows});
  const driver = loadDriver(context.root, rows);
  const [limit, atEnd] = [groupLimit(driver, rows.map(row => row.id)), endFiles(driver)];
  const {record, log} = await command(context, process.execPath, [tools + '/game-tests/scenario-group.cjs', plan], limit);
  const outcome = path.join(directory, 'results.json');
  const prefix = relative(context.directory, directory);
  if (!record.streamsClosed || record.timedOut || !fs.existsSync(outcome)) {
    // The results are read first, so an error of the lock file cannot take them away.
    const kept = finishedRows(rows, directory, record.timedOut ? 'Scenario group timed out'
      : 'Scenario group did not publish results', prefix, log, atEnd);
    if (rows.some(row => row.tier === 3)) {
      try { clearLock(context.root, context.invocation); }
      catch (error) { console.error('The lock of the desktop stays: ' + error.message); }
    }
    return kept;
  }
  const results = JSON.parse(fs.readFileSync(outcome, 'utf8'));
  exact(rows.map(row => row.id), results.map(row => row.id));
  if (record.code !== 0 && results.every(row => row.status === 'pass')) {
    return blocked(rows, new Error('Scenario group exited nonzero'), [log]);
  }
  return results.map(row => ({...row, artifacts: [...(row.artifacts ?? []).map(file => prefix + '/' + file), log]}));
}

function runtimeBuildIdentity(root) {
  const directory = path.join(root, 'src/godot-game/game/.godot/mono/temp/bin/Debug');
  const families = ['KingdomZombies.dll', 'KingdomZombies.Core.dll', 'KingdomZombies.Multiplayer.Abstractions.dll',
    'KingdomZombies.deps.json', 'KingdomZombies.runtimeconfig.json'];
  if (families.some(file => !fs.existsSync(path.join(directory, file)))) return null;
  const hash = createHash('sha256');
  for (const file of families) hash.update(fs.readFileSync(path.join(directory, file)));
  return hash.digest('hex');
}

async function refreshRuntime(context, group) {
  const directory = path.join(context.directory, 'runtime-' + randomUUID());
  fs.mkdirSync(directory);
  const {results, prepared} = await require('./basic.cjs').executeBasic({...context, directory}, ['basic.strict-build']);
  const prefix = relative(context.directory, directory);
  const result = results[0];
  return {group, prepared, result: {...result, artifacts: result.artifacts.map(file => prefix + '/' + file)}};
}

// Reports carry numeric timing and launch facts. A value an adapter did not record is 0 and says so.
function measured(row) {
  const duration = [row.durationMs, row.durationMilliseconds].find(value => Number.isFinite(value) && value >= 0);
  const launches = Number.isSafeInteger(row.launchCount) && row.launchCount >= 0 ? row.launchCount : undefined;
  return {...row, durationMs: duration === undefined ? 0 : Math.round(duration), launchCount: launches ?? 0,
    ...(duration === undefined ? {timing: 'not-recorded'} : {}), ...(launches === undefined ? {launchRecord: 'not-recorded'} : {})};
}

// Shared-session groups put the whole group's process count on every case, so their count is not summed.
function groupLaunches(id, rows, results) {
  return id.endsWith('.rendered') || rows[0].adapter === 'scenario'
    ? Math.max(0, ...results.map(row => row.launchCount))
    : results.reduce((total, row) => total + row.launchCount, 0);
}

async function runGroups(context, selected) {
  const results = [];
  const groups = [];
  const batches = tasks(selected);
  let preparation, runtimeIdentity;
  const runtimeRefreshes = [];
  if (batches[0]?.[0] !== 'basic') {
    try {
      const {results: bootstrap, prepared} = await require('./basic.cjs').executeBasic(context, ['basic.strict-build']);
      preparation = {prepared, result: bootstrap[0]};
      if (prepared) runtimeIdentity = runtimeBuildIdentity(context.root);
    } catch (error) {
      preparation = {prepared: false, message: error.message};
    }
  }
  for (const [id, rows] of batches) {
    const started = Date.now();
    let groupResults;
    try {
      if (id === 'basic') {
        const execution = await require('./basic.cjs').executeBasic(context, rows.map(row => row.id));
        groupResults = execution.results;
        preparation = {prepared: execution.prepared};
        if (execution.prepared) runtimeIdentity = runtimeBuildIdentity(context.root);
      } else if (!preparation?.prepared) {
        groupResults = blocked(rows, new Error('The current-source build prerequisite failed.'));
      } else if (rows[0].adapter !== 'verification' && rows.some(row => row.tier >= 2)
          && (!runtimeIdentity || runtimeBuildIdentity(context.root) !== runtimeIdentity)) {
        const refresh = await refreshRuntime(context, id);
        runtimeRefreshes.push(refresh);
        runtimeIdentity = refresh.prepared ? runtimeBuildIdentity(context.root) : null;
        if (!runtimeIdentity) throw new Error('Runtime assembly refresh failed: ' + (refresh.result.message ?? 'missing build output'));
      }
      if (!groupResults && id === 'lan-checks.rendered') groupResults = await renderedLan(context, rows);
      else if (!groupResults && rows[0].adapter === 'scenario') groupResults = await scenarioGroup(context, rows);
      else if (!groupResults) groupResults = await legacy(context, rows[0].adapter, rows);
      reconcile(context.directory, rows, groupResults);
    } catch (error) {
      groupResults = blocked(rows, error);
    }
    groupResults = groupResults.map(measured);
    results.push(...groupResults);
    groups.push({id, ids: rows.map(row => row.id), durationMilliseconds: Date.now() - started,
      launchCount: groupLaunches(id, rows, groupResults)});
  }
  return {results, groups, preparation, runtimeRefreshes};
}

module.exports = {runGroups, tasks, measured, lanOutcomes, childLimit, limits, gameplayStartMs};
