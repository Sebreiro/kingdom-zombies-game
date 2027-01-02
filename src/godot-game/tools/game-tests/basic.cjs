'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { launch } = require('../dotnet.cjs');
const { run } = require('../lan-checks/processes.cjs');
const { verifyGodotPackages } = require('../verification/bootstrap.cjs');
const workspace = require('../workspace-paths.cjs');
const { loadCatalog } = require('./catalog.cjs');
const { verifySelectedTests } = require('./selected-tests.cjs');

const tools = 'src/godot-game/tools';
const assemblyPath = 'src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Verification.Tests.dll';
// About 3,800 tests one after another take 3 to 4 minutes, longer on a busy PC and on the Windows runner of GitHub.
const testOptions = ['--no-ansi', '--progress', 'off', '--parallel', 'none', '--timeout', '360s'];
// The node tests that basic.repository runs in every pull request: the tests of the catalog, of the runner and of the
// guard that every test has a row, the proofs of the verification runner's discovery guards, the Godot locator tests,
// which need no Godot, the tests of the five generators, which compare the committed character rigs, sounds, interface,
// building and ground sheets with a new generation, the scan that finds player texts outside the catalog, the proofs of
// the hash chain of the content and of the rules for the packaged game, the tests of what the network, survivors, camp,
// campaign and save drivers decide without a game, the tests of the hub rows of phase 9 (persistence-inspection) and of
// the judges and screen names of its window rows (persistence-window), the tests of the one start step of all drivers
// and of the private folders of every launcher, and the proofs that each of the eight prohibitions of the campaign and
// of the two of the saves finds a broken subject.
const repositoryControls = [
  ...['basic.test.cjs', 'catalog.test.cjs', 'runner.test.cjs', 'selected-tests.test.cjs']
    .map(file => tools + '/game-tests/' + file),
  tools + '/verification/check.test.cjs',
  tools + '/godot-engine.test.cjs',
  tools + '/character-rig/generate.test.cjs',
  tools + '/character-rig/forage.test.cjs',
  tools + '/character-audio/generate.test.cjs',
  tools + '/interface-art/generate.test.cjs',
  tools + '/building-art/generate.test.cjs',
  tools + '/ground-art/generate.test.cjs',
  tools + '/player-text/scan.test.cjs',
  tools + '/asset-pipeline/content-chain.test.cjs',
  tools + '/asset-pipeline/export-guards.test.cjs',
  tools + '/lan-checks/navigation.test.cjs',
  tools + '/lan-checks/timing.test.cjs',
  tools + '/lan-checks/run-start.test.cjs',
  ...['survivors-drivers', 'camp-drivers', 'campaign-drivers', 'campaign-window', 'campaign-prohibitions',
    'persistence-drivers', 'persistence-inspection', 'persistence-prohibitions',
    'persistence-window'].map(name => 'src/godot-game/tests/scenarios/' + name + '.test.cjs'),
];
const operations = ['basic.strict-build', 'basic.repository', 'basic.pure', 'basic.headless'];

function save(file, value) {
  fs.writeFileSync(file, JSON.stringify(value, null, 2) + '\n', { flag: 'wx' });
}

// The names of the failed tests in the whole output of xunit or of node. Both print the name with the time behind it,
// and node prints it a second time at the end. A row shows only the last lines of an output, and these can be the
// stack of one failure, so the names stand before them.
function failedTests(output) {
  const lines = output.matchAll(/^\s*(?:failed|\u2716) (.+) \((?:\d[\d.]*(?:ms|s|m|h) ?)+\)\r?$/gm);
  return [...new Set([...lines].map(line => line[1]))];
}

// What a failed command tells in the log: the failed tests by name, at most 50, and the last lines.
function failureDetail(record) {
  const output = [record.stderr, record.stdout].filter(Boolean).join('\n').trim();
  const names = failedTests(output);
  const more = names.length > 50 ? ['and ' + (names.length - 50) + ' more'] : [];
  return [...(names.length ? ['Failed tests:', ...names.slice(0, 50), ...more] : []), output.slice(-1000)].filter(Boolean)
    .map(line => '\n' + line).join('');
}

async function command(context, folder, name, executable, args, timeout) {
  const child = launch(context.root, executable, args);
  const started = performance.now();
  let record;
  try {
    record = await run(executable, child.args, {
      cwd: child.cwd,
      env: context.env,
      stdio: ['ignore', 'pipe', 'pipe'],
    }, timeout);
    return record;
  } catch (error) {
    record = error.record ?? { message: error.message };
    throw new Error(name + ': ' + error.message + failureDetail(record), { cause: error });
  } finally {
    save(path.join(folder, name + '.json'), {
      executable, args: child.args, cwd: child.cwd, durationMs: Math.round(performance.now() - started), ...record,
    });
  }
}

// Godot.NET.Sdk is an MSBuild project SDK, so no lock file pins it. After restore, all four Godot packages in the
// restore's NUGET_PACKAGES folder must match the toolchain.json SHA-256 and contentHash before anything builds with them.
function verifyRestoredPackages(context, folder) {
  const manifest = JSON.parse(fs.readFileSync(path.join(context.root, tools, 'verification/toolchain.json'), 'utf8'));
  const record = {
    packagesRoot: context.env.NUGET_PACKAGES, packages: manifest.godotPackages.map(item => item.id + ' ' + item.version),
  };
  try {
    verifyGodotPackages(manifest, context.env.NUGET_PACKAGES);
    record.status = 'pass';
  } catch (error) {
    Object.assign(record, { status: 'fail', diagnostic: error.diagnostic, message: error.message });
    throw new Error('godot-packages: ' + (error.diagnostic ?? 'PACKAGE_HASH') + ' ' + error.message, { cause: error });
  } finally {
    save(path.join(folder, 'godot-packages.json'), record);
  }
}

async function prepare(context, folder) {
  await command(context, folder, 'toolchain', process.execPath, [tools + '/verification/bootstrap.cjs', '--prepare'], 240_000);
  await command(context, folder, 'restore', 'dotnet', [
    'restore', 'KingdomZombies.slnx', '--locked-mode', '--disable-parallel', '-p:NuGetAudit=false',
  ], 240_000);
  verifyRestoredPackages(context, folder);
  await command(context, folder, 'build', 'dotnet', [
    'build', 'KingdomZombies.slnx', '--no-restore', '--no-incremental', '--disable-build-servers', '-p:UseSharedCompilation=false',
    '-nodeReuse:false', '-p:NuGetAudit=false', '-p:SourceRevisionId=' + context.revision, '-v:q',
  ], 240_000);
}

// The names must be ASCII: xunit shortens a theory argument of more than 50 characters with three middle dots, which a
// Windows console garbles, so the listed name would differ from the reported one.
function discoveredTests(output) {
  const { schemaVersion, tests } = JSON.parse(output);
  assert.equal(schemaVersion, 1, 'TEST_DISCOVERY_SCHEMA');
  assert.ok(Array.isArray(tests) && tests.length > 0, 'TEST_DISCOVERY_EMPTY');
  const uids = new Set();
  const names = new Set();
  for (const test of tests) {
    assert.match(test.uid, /^[0-9a-f]{64}$/, 'TEST_DISCOVERY_UID');
    assert.equal(typeof test.displayName, 'string', 'TEST_DISCOVERY_NAME');
    assert.match(test.displayName, /^[\x20-\x7e]*$/, 'TEST_DISCOVERY_ASCII ' + test.displayName);
    assert.ok(test.displayName.trim() && !uids.has(test.uid) && !names.has(test.displayName), 'TEST_DISCOVERY_DUPLICATE');
    uids.add(test.uid);
    names.add(test.displayName);
  }
  return tests;
}

// The display names of the listed tests that carry the trait key=value (class traits are listed on the methods).
function membersOf(tests, key, value) {
  return tests.filter(test => (test.traits ?? []).some(trait => trait.key === key && trait.value === value))
    .map(test => test.displayName);
}

function verifyTestResults(tests, result) {
  const { summary, tests: results } = result.results;
  assert.equal(summary.tests, tests.length, 'TEST_RESULT_COUNT');
  assert.equal(summary.passed, tests.length, 'TEST_PASS_COUNT');
  for (const key of ['failed', 'pending', 'skipped', 'other']) {
    assert.equal(summary[key], 0, 'TEST_NON_PASS ' + key);
  }
  assert.ok(Array.isArray(results) && results.every(record => record.status === 'passed'), 'TEST_RESULT_STATUS');
  assert.deepEqual(results.map(record => record.name).sort(), tests.map(record => record.displayName).sort(),
    'TEST_RESULT_MEMBERSHIP');
}

/** Requires the tests of the filtered listing to equal the tests that carry the trait, and to be at least minimum. */
function verifyMembership(listed, expected, minimum) {
  assert.deepEqual([...listed].sort(), [...expected].sort(), 'REPOSITORY_TEST_MEMBERSHIP');
  assert.ok(listed.length >= minimum, `REPOSITORY_TEST_FLOOR ${listed.length} tests, at least ${minimum} required`);
}

// membership is { trait: [key, value], minimum }. Comparing the filtered listing with the tests of the whole assembly
// that carry the trait only proves that the xunit trait filter and the node-side trait read agree: a test that lost
// the trait leaves both lists. The minimum is what notices a lost or mistyped trait. The same listing shows whether an
// active row runs each test of the assembly.
async function xunit(context, folder, filter, membership = null) {
  const assembly = path.join(context.root, assemblyPath);
  const discovery = await command(context, folder, 'discovery', 'dotnet', [
    assembly, ...filter, '--list-tests', 'json',
  ], 30_000);
  const tests = discoveredTests(discovery.stdout);
  if (membership) {
    const everything = await command(context, folder, 'discovery-all', 'dotnet', [assembly, '--list-tests', 'json'], 30_000);
    const all = JSON.parse(everything.stdout).tests;
    const expected = membersOf(all, ...membership.trait);
    verifyMembership(tests.map(test => test.displayName), expected, membership.minimum);
    verifySelectedTests(context.root, loadCatalog(context.root), all);
  }
  await command(context, folder, 'execution', 'dotnet', [
    assembly, ...filter, ...testOptions, '--report-xunit-ctrf', '--report-xunit-ctrf-filename', 'tests.json',
    '--results-directory', folder,
    // 30 s above the xunit --timeout of testOptions, so a hung session ends by xunit's own timeout and still writes
    // tests.json; at an equal limit this kill fired first and left no report (backlog 999.14).
  ], 390_000);
  verifyTestResults(tests, JSON.parse(fs.readFileSync(path.join(folder, 'tests.json'), 'utf8')));
}

function artifacts(directory, folder) {
  return fs.readdirSync(folder, { recursive: true, withFileTypes: true })
    .filter(entry => entry.isFile() && entry.name !== 'profiles.lock')
    .map(entry => path.relative(directory, path.join(entry.parentPath, entry.name)).split(path.sep).join('/'))
    // The command record retains both import streams, including the required empty stderr.
    .filter(file => !file.includes('/imported-game/') && !file.includes('/import-userdata/')
      && !file.endsWith('/game-import.stderr.log'))
    .sort();
}

async function executeBasic(context, ids) {
  assert.ok(ids.length > 0 && new Set(ids).size === ids.length && ids.every(id => operations.includes(id)),
    'BASIC_SELECTION');
  const env = workspace.isolationEnv(context.root, {
    DOTNET_CLI_TELEMETRY_OPTOUT: '1', DOTNET_NOLOGO: '1', KZ_PROOF_ROOT: context.root,
  });
  context = { ...context, env };
  const folders = new Map(ids.map(id => [id, path.join(context.directory, id)]));
  for (const folder of folders.values()) fs.mkdirSync(folder);
  const build = 'basic.strict-build';
  const preparationFolder = folders.get(build) ?? folders.values().next().value;
  const preparing = performance.now();
  let preparationError;
  try {
    await prepare(context, preparationFolder);
  } catch (error) {
    preparationError = error;
  }
  const preparationDurationMs = Math.round(performance.now() - preparing);

  const results = [];
  for (const id of ids) {
    const folder = folders.get(id);
    const started = performance.now();
    let status = 'pass';
    let message;
    if (preparationError) {
      status = folder === preparationFolder ? 'fail' : 'blocked';
      message = preparationError.message;
    } else {
      try {
        if (id === 'basic.repository') {
          await command(context, folder, 'runner-controls', process.execPath, ['--test', ...repositoryControls], 180_000);
          await xunit(context, folder, ['--filter-trait', 'Check=repository'], { trait: ['Check', 'repository'], minimum: 2 });
        } else if (id === 'basic.pure') {
          await xunit(context, folder, ['--filter-trait', 'Tier=1']);
        } else if (id === 'basic.headless') {
          await require('./headless.cjs').smoke(context, folder);
        }
      } catch (error) {
        status = 'fail';
        message = error.message;
      }
    }
    const timing = { durationMs: Math.round(performance.now() - started) };
    if (folder === preparationFolder) timing.preparationDurationMs = preparationDurationMs;
    const result = { id, status, message, ...timing };
    save(path.join(folder, 'result.json'), result);
    const evidence = artifacts(context.directory, folder);
    const launchCount = id === 'basic.headless' ? evidence.filter(file => file.endsWith('/launch.json')).length : 0;
    results.push({ ...result, launchCount, artifacts: evidence });
  }
  return {results, prepared: !preparationError};
}

module.exports = {
  executeBasic, failureDetail, discoveredTests, membersOf, verifyMembership, verifyTestResults, verifyRestoredPackages, assemblyPath,
};
