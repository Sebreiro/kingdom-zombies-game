'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const {startRun} = require('./run-start.cjs');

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
