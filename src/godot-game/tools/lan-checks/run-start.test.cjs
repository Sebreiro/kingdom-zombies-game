'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const {openStart, startRun, privateFolders} = require('./run-start.cjs');

const settings = {ready: false, persistence: {Screen: 'Setup'}};
const run = {ready: true};

// A driver that writes down what startRun does with it. It shows one record after another, the last one for ever.
function recorded(records, {limit = 5, later = false} = {}) {
  const steps = [];
  const queue = [...records];
  const next = () => (queue.length > 1 ? queue.shift() : queue[0]);
  return {
    steps,
    async activate(path) {
      steps.push('press ' + path);
      return 'result of ' + path;
    },
    record: later ? async () => next() : next,
    async wait(check, name) {
      steps.push('wait ' + name);
      for (let reads = 0; reads < limit; reads++) {
        const result = await check();
        if (result) return result;
      }
      throw new Error('TIMEOUT ' + name);
    },
  };
}
const presses = driver => driver.steps.filter(step => step.startsWith('press '));

test('StartRun_SoloAndHosted_PressTheRightButton', async () => {
  for (const [hosted, button] of [[false, 'Menu/Start'], [true, 'Menu/Host']]) {
    const driver = recorded([run]);
    await startRun(driver, {hosted});
    assert.deepEqual(driver.steps, ['press ' + button, 'wait a run or its settings after ' + button]);
  }
  const plain = recorded([run]);
  await startRun(plain);
  assert.deepEqual(presses(plain), ['press Menu/Start']);
});

test('StartRun_RunWithoutSettings_GetsOnePress', async () => {
  const driver = recorded([null, {ready: false}, {ready: false, persistence: {Screen: 'Menu'}}, run]);
  await startRun(driver);
  assert.deepEqual(presses(driver), ['press Menu/Start']);
});

test('StartRun_Settings_GetTwoPressesWithBeforeBetween', async () => {
  const driver = recorded([null, settings]);
  await startRun(driver, {
    hosted: true,
    async before(given) {
      assert.equal(given, driver);
      await null;
      driver.steps.push('before');
    },
  });
  assert.deepEqual(driver.steps, ['press Menu/Host', 'wait a run or its settings after Menu/Host', 'before',
    'press Setup/Start']);
  const plain = recorded([settings], {later: true});
  await startRun(plain);
  assert.deepEqual(presses(plain), ['press Menu/Start', 'press Setup/Start']);
});

test('StartRun_SettingsWhileReady_SettingsWin', async () => {
  const driver = recorded([{...settings, ready: true}]);
  await startRun(driver);
  assert.deepEqual(presses(driver), ['press Menu/Start', 'press Setup/Start']);
});

test('StartRun_BeforeWithoutSettings_Throws', async () => {
  const driver = recorded([run]);
  await assert.rejects(startRun(driver, {before: () => driver.steps.push('before')}),
    /^Error: RUN_START_NO_SETTINGS after Menu\/Start$/);
  assert.deepEqual(presses(driver), ['press Menu/Start']);
  assert(!driver.steps.includes('before'));
});

test('StartRun_FailedWait_IsNotCaughtAndNothingFollows', async () => {
  const driver = recorded([{ready: false}]);
  await assert.rejects(startRun(driver, {hosted: true}),
    {message: 'TIMEOUT a run or its settings after Menu/Host'});
  assert.deepEqual(presses(driver), ['press Menu/Host']);
});

test('StartRun_Result_IsTheOneOfTheLastPress', async () => {
  assert.equal(await startRun(recorded([run])), 'result of Menu/Start');
  assert.equal(await startRun(recorded([settings])), 'result of Setup/Start');
});

test('OpenStart_Settings_AreShownWithoutAStart', async () => {
  for (const [record, found] of [[settings, 'settings'], [run, 'run']]) {
    const driver = recorded([record]);
    assert.deepEqual(await openStart(driver, {hosted: true}), {found, pressed: 'result of Menu/Host',
      button: 'Menu/Host'});
    assert.deepEqual(presses(driver), ['press Menu/Host']);
  }
});

const names = ['APPDATA', 'LOCALAPPDATA', 'XDG_DATA_HOME', 'XDG_CONFIG_HOME', 'XDG_CACHE_HOME', 'KZ_PROFILE_ROOT'];

test('PrivateFolders_OwnFolder_HoldsAllSixNames', () => {
  const directory = path.join(os.tmpdir(), 'kz-private');
  const own = privateFolders(directory);
  assert.deepEqual(Object.keys(own), names);
  assert.deepEqual([...new Set(names.slice(0, 5).map(name => own[name]))], [path.join(directory, 'userdata')]);
  assert.equal(own.KZ_PROFILE_ROOT, path.join(directory, 'profiles'));
  const kept = path.join(os.tmpdir(), 'kz-kept');
  assert.deepEqual(privateFolders(directory, kept), {...own, KZ_PROFILE_ROOT: kept});
});

test('PrivateFolders_FolderOfARealPlayer_IsRefused', t => {
  const windows = process.platform === 'win32';
  const name = windows ? 'APPDATA' : 'XDG_DATA_HOME';
  const present = process.env[name];
  const give = value => {
    if (value === undefined) delete process.env[name];
    else process.env[name] = value;
  };
  t.after(() => give(present));
  const free = path.join(os.tmpdir(), 'kz-private');
  const data = path.join(os.tmpdir(), 'kz-data');
  const engine = windows ? 'Godot' : 'godot';
  const home = windows ? path.join(os.homedir(), 'AppData', 'Roaming') : path.join(os.homedir(), '.local', 'share');
  for (const [value, folder] of [[data, path.join(data, engine)], [undefined, path.join(home, engine)]]) {
    give(value);
    for (const real of [folder, path.join(folder, 'app_userdata', 'KingdomZombies')]) {
      assert.throws(() => privateFolders(real), /^Error: RUN_START_FOLDER /, real);
      assert.throws(() => privateFolders(free, real), /^Error: RUN_START_FOLDER /, real);
    }
    assert.doesNotThrow(() => privateFolders(folder + '-other'));
  }
  give(data);
  if (windows) assert.throws(() => privateFolders(path.join(data, 'GODOT', 'x').toUpperCase()), /RUN_START_FOLDER/);
  assert.throws(() => privateFolders('own'), /^Error: RUN_START_FOLDER /);
  assert.throws(() => privateFolders(free, path.join('own', 'profiles')), /^Error: RUN_START_FOLDER /);
});

// Every file that starts the game, with its kind. A new one belongs here after somebody looked where its folders are.
const tools = 'src/godot-game/tools/';
const launchers = {
  [tools + 'lan-checks/network.cjs']: 'debug',
  [tools + 'gameplay-checks/rendered.cjs']: 'debug',
  [tools + 'asset-pipeline/export.cjs']: 'release',
  // It starts the package only through `portable` of export.cjs, and names the executable for its receipt.
  [tools + 'asset-pipeline/cases/export-portability.cjs']: 'no launch',
  'src/godot-game/tests/scenarios/survivors-packaged.cjs': 'release',
  // It opens the inspection scene, which has no profile and no saves.
  [tools + 'asset-pipeline/scenarios.cjs']: 'hub',
  // It reads the project folder of an import command, to give it the import policy, and starts imports and scripts.
  [tools + 'asset-pipeline/check.cjs']: 'no launch',
  // Its own option `--path` names a folder to delete.
  [tools + 'workspace-cleanup.cjs']: 'no launch',
};
const root = path.resolve(__dirname, '../../../..');

// A line that starts the game itself, and not the editor, a script, a named scene or an export.
const starts = line => /KingdomZombies\.exe/.test(line)
  || (/(['"])--path\1/.test(line) && !/--(?:editor|script|scene|export-(?:debug|release|pack))\b/.test(line));

function gameLaunchers() {
  return ['src/godot-game/tools', 'src/godot-game/tests/scenarios'].flatMap(folder =>
    fs.readdirSync(path.join(root, folder), {recursive: true}).map(name => folder + '/' + String(name).replaceAll('\\', '/')))
    .filter(file => file.endsWith('.cjs') && !file.endsWith('.test.cjs'))
    .filter(file => fs.readFileSync(path.join(root, file), 'utf8').split('\n').some(starts));
}

test('RunStart_EveryLauncher_HasPrivateFolders', () => {
  const found = gameLaunchers();
  assert.deepEqual(found.filter(file => !Object.hasOwn(launchers, file)), [], 'a new file starts the game');
  assert.deepEqual(Object.keys(launchers).filter(file => !found.includes(file)), [], 'a listed file starts no game');
  for (const [file, kind] of Object.entries(launchers)) {
    const text = fs.readFileSync(path.join(root, file), 'utf8');
    if (kind === 'debug') {
      assert(text.includes('privateFolders('), file + ' takes its folders from privateFolders');
      assert(!text.includes('KZ_PROFILE_ROOT'), file + ' names a folder of its own');
    } else if (kind === 'release') {
      assert(text.includes('cleanEnvironment('), file + ' takes its folders from cleanEnvironment');
    } else {
      assert(['hub', 'no launch'].includes(kind), file + ' has the kind ' + kind);
      assert(!text.includes('KZ_PROFILE_ROOT'), file + ' needs no profile');
    }
  }
});
