'use strict';

const fs = require('node:fs');
const path = require('node:path');
const {exact, relative, requiredFile, writeJson} = require('./report.cjs');

const rootPath = 'src/godot-game/tests/scenarios/';
const driverPath = /^src\/godot-game\/tests\/scenarios\/(?:[\w.-]+\/)*[\w.-]+\.cjs$/;

// A group whose driver declares no budget keeps the default subprocess limit. A declared budget covers the selected
// cases. The margin adds source preparation, launch and owned cleanup outside it. No budget may exceed the cap.
const defaultLimitMs = 20 * 60_000;
const limitMarginMs = 5 * 60_000;
const maximumBudgetMs = 60 * 60_000;

function loadDriver(root, rows) {
  const entry = rows[0]?.driver;
  if (!driverPath.test(entry) || rows.some(row => row.driver !== entry)) throw new Error('Invalid scenario driver path.');
  return require(requiredFile(path.join(root, rootPath), path.resolve(root, entry)));
}

function groupLimit(driver, ids) {
  if (driver.budgetMs === undefined) return defaultLimitMs;
  if (typeof driver.budgetMs !== 'function') throw new Error('Invalid scenario driver budget declaration.');
  const budget = driver.budgetMs(ids);
  if (!Number.isSafeInteger(budget) || budget <= 0 || budget > maximumBudgetMs) {
    throw new Error('Invalid scenario driver budget: ' + budget);
  }
  return budget + limitMarginMs;
}

// Every launched game process is one record in the driver state's peers or launches. A relaunch is a new record.
function launchedProcesses(state) {
  const records = new Set([...(state?.peers ?? []), ...(state?.launches ?? [])]);
  return [...records].filter(record => Number.isSafeInteger(record?.pid) && record.pid > 0).length;
}

// The rows that are finished, after each row anew. When the group is killed, the runner keeps their results. A rename
// replaces the file at once, so it is never half written. The file is only a help for a killed group, so an error, for
// example because another program reads it at this moment, does not end the group. The next row writes it again.
const finishedName = 'finished.json';
function writeFinished(directory, results) {
  const file = path.join(directory, finishedName);
  try {
    fs.writeFileSync(file + '.part', JSON.stringify(results, null, 2) + '\n');
    fs.renameSync(file + '.part', file);
  } catch (error) {
    console.error('The finished rows are not saved: ' + error.message);
  }
}

// The names of the evidence that only the end of the group writes. The driver declares them.
function endFiles(driver) {
  const names = driver.endFiles ?? [];
  if (!Array.isArray(names) || !names.every(name => name instanceof RegExp)) {
    throw new Error('Invalid scenario driver end files.');
  }
  return name => names.some(pattern => pattern.test(name));
}

const elapsed = started => Math.max(0, Math.round(performance.now() - started));

// `finished` gets the results so far after each row, before the reset that can go wrong.
async function runScenarios(context, rows, driver, finished = () => {}) {
  exact(rows.map(row => row.id), Object.keys(driver.cases ?? {}).filter(id => rows.some(row => row.id === id)));
  const ordered = [...rows].sort((a, b) => a.order - b.order);
  const results = [];
  // Drivers use open's later parameters for their own options, so the selection travels in the context.
  const state = await driver.open({...context, selectedCases: ordered.map(row => row.id)});
  let blocked;
  try {
    for (const row of ordered) {
      if (blocked) {
        results.push({id: row.id, status: 'blocked', message: blocked, durationMs: 0});
        finished(results);
        continue;
      }
      const started = performance.now();
      try {
        const evidence = await driver.cases[row.id](state, context);
        results.push({id: row.id, status: 'pass', artifacts: evidence, durationMs: elapsed(started)});
      } catch (error) {
        results.push({id: row.id, status: 'fail', message: error.message, durationMs: elapsed(started)});
      }
      finished(results);
      if (row !== ordered.at(-1)) {
        try {
          await driver.reset(state, context);
        } catch (error) {
          blocked = 'Scenario reset failed: ' + error.message;
        }
      }
    }
  } finally {
    try {
      await driver.close(state, context);
    } catch (error) {
      const final = results.at(-1);
      const cleanup = 'Owned scenario cleanup failed: ' + error.message;
      final.status = 'fail';
      final.message = final.message ? final.message + '\n' + cleanup : cleanup;
    }
    const launchCount = launchedProcesses(state);
    for (const result of results) result.launchCount = launchCount;
  }
  return results;
}

async function main(planFile) {
  const {context, rows} = JSON.parse(fs.readFileSync(planFile, 'utf8'));
  const driver = loadDriver(context.root, rows);
  const unlock = rows.some(row => row.tier === 3)
    ? require('../gameplay-checks/check.cjs').acquireLock(context.root, context.invocation) : () => {};
  let results;
  try {
    results = await runScenarios(context, rows, driver, done => writeFinished(context.directory, done));
  } finally {
    unlock();
  }
  // Recheck every evidence file against the physical group root before serving it.
  for (const result of results.filter(row => row.status === 'pass')) {
    try {
      if (!Array.isArray(result.artifacts) || !result.artifacts.length) throw new Error('Scenario evidence missing.');
      result.artifacts = result.artifacts.map(file =>
        relative(context.directory, requiredFile(context.directory, path.resolve(context.directory, file))));
    } catch (error) {
      result.status = 'fail';
      result.message = error.message;
    }
  }
  writeJson(context.directory, 'results.json', results);
  if (results.some(row => row.status !== 'pass')) process.exitCode = 1;
}

module.exports = {runScenarios, launchedProcesses, driverPath, loadDriver, groupLimit, defaultLimitMs, limitMarginMs,
  maximumBudgetMs, finishedName, writeFinished, endFiles};
if (require.main === module) {
  main(process.argv[2]).catch(error => {
    console.error(error.message);
    process.exitCode = 1;
  });
}
