'use strict';

// What the drivers of the saves decide without a game.

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const network = require('../../tools/lan-checks/network.cjs');
const terminal = require('../../tools/lan-checks/terminal.cjs');
const {helpers: native} = require('./survivors-headless.cjs');
const {again, restart, lose, fill, savesOf} = require('./persistence-session.cjs');

// A group with one or more running roles whose processes only write down what happens to them.
function group(t, roles, {exit = {code: 0, signal: null}, output = ''} = {}) {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-persistence-drivers-'));
  t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
  const calls = [];
  const state = {directory, runRoot: directory, nonce: 'nonce', port: 4242, peers: []};
  let pid = 100;
  const fakeProcess = (context, role, port, profileRoot) => {
    const peer = {role, pid: ++pid, profile: 'profile-' + role, profileRoot, output,
      directory: path.join(context.directory, role), exit: null};
    fs.mkdirSync(peer.directory);
    fs.writeFileSync(path.join(peer.directory, 'frames.ndjson'),
      JSON.stringify({pid: peer.pid, profile: {PlayerId: peer.profile}}) + '\n');
    return peer;
  };
  const place = peer => path.relative(directory, peer.directory).split(path.sep).join('/');
  const note = (name, peer) => calls.push(name + ' ' + place(peer));
  for (const role of roles) {
    state.peers.push(fakeProcess(state, role, state.port, path.join(directory, 'profiles', role)));
  }
  t.mock.method(network, 'launch', (context, role, port, profileRoot) => {
    assert.deepEqual([context.runRoot, context.nonce, port], [directory, 'nonce', 4242]);
    const peer = fakeProcess(context, role, port, profileRoot);
    note('launch', peer);
    return peer;
  });
  t.mock.method(native, 'endRun', async (given, peer) => note('leave', peer));
  t.mock.method(network, 'stop', async peer => {
    note('quit', peer);
    peer.quitRequested = {};
    if (exit) setTimeout(() => { peer.exit = exit; }, 30);
  });
  t.mock.method(network, 'cleanup', async peer => {
    assert(peer.exit, 'a running process is not cleaned up');
    note('cleanup', peer);
  });
  return {state, calls};
}

test('SavesOf_Role_IsTheFolderInItsProfile', () => {
  const state = {directory: path.join('run', 'group')};
  assert.equal(savesOf(state, 'host'), path.join('run', 'group', 'profiles', 'host', 'saves'));
});

test('Fill_Field_SendsOneTextRequest', async t => {
  const sent = [];
  t.mock.method(network, 'input', async (peer, state, deadline, request) => { sent.push([peer, request]); });
  await fill({}, 'peer', 'Menu/Name', 'Zoë 2');
  assert.deepEqual(sent, [['peer', {action: 'text', control: 'Menu/Name', text: 'Zoë 2'}]]);
});

test('Restart_Twice_KeepsTheProfileAndNumbersTheFolders', async t => {
  const {state, calls} = group(t, ['host', 'guest-1']);
  const [first, guest] = state.peers;
  const second = await restart(state, 'host');
  const third = await restart(state, 'host');
  assert.deepEqual(calls, ['leave host', 'quit host', 'cleanup host', 'launch restart-1/host',
    'leave restart-1/host', 'quit restart-1/host', 'cleanup restart-1/host', 'launch restart-2/host']);
  assert.deepEqual(state.peers, [guest, third]);
  assert.deepEqual(state.launches, [first, second]);
  assert.equal(new Set([first, second, third].map(peer => peer.pid)).size, 3);
  assert.deepEqual([second, third].map(peer => peer.profileRoot), Array(2).fill(path.dirname(savesOf(state, 'host'))));
  assert.equal(first.profileRoot, third.profileRoot);
});

test('Restart_ProcessThatDoesNotEnd_FailsAndStaysAPeer', async t => {
  const {state, calls} = group(t, ['solo'], {exit: null});
  const [peer] = state.peers;
  await assert.rejects(restart(state, 'solo', 60), /RESTART_EXIT solo did not end within 60 ms/);
  assert.deepEqual(calls, ['leave solo', 'quit solo']);
  assert.deepEqual([state.peers, state.launches], [[peer], undefined]);
});

test('Restart_ProcessThatEndsWithAnError_Fails', async t => {
  const {state, calls} = group(t, ['solo'], {exit: {code: 3, signal: null}});
  await assert.rejects(restart(state, 'solo'), /RESTART_EXIT solo \{"code":3/);
  assert(!calls.some(call => call.startsWith('launch')));
  await assert.rejects(restart(state, 'host'), /host does not run/);
});

test('Restart_NativeErrorOfTheEndedProcess_IsNotLost', async t => {
  const {state} = group(t, ['solo'], {output: 'SCRIPT ERROR: broken'});
  await assert.rejects(restart(state, 'solo'), /solo native error SCRIPT ERROR: broken/);
});

test('Lose_KilledProcess_IsNoPeerAndCanStartAgain', async t => {
  const {state, calls} = group(t, ['host', 'guest-1']);
  const [host, guest] = state.peers;
  await assert.rejects(again(state, 'host'), /host still runs/);
  await lose(state, host, 'persistence.case', 'a crash', async (peer, caseId, reason) => {
    calls.push(['kill', peer.role, caseId, reason].join(' '));
    peer.exit = {code: null, signal: 'SIGTERM'};
  });
  assert.deepEqual(calls, ['kill host persistence.case a crash', 'cleanup host']);
  assert.deepEqual([state.peers, state.launches], [[guest], [host]]);
  const next = await again(state, 'host');
  assert.equal(calls.at(-1), 'launch restart-1/host');
  assert.deepEqual(state.peers, [guest, next]);
});

test('Lose_CaseThatNobodyNamed_IsRefused', async t => {
  const {state} = group(t, ['solo']);
  const [peer] = state.peers;
  peer.child = {exitCode: null, signalCode: null, kill() { throw new Error('killed'); }};
  peer.nonce = 'nonce';
  assert.throws(() => terminal.validate({exit: {observedAt: '2'}, streamsClosed: true, pid: 1, nonce: 'nonce',
    role: 'solo', intentionalKill: true, expectedLoss: {caseId: 'no.such.case', reason: 'x', pid: 1, nonce: 'nonce',
      declaredBefore: '1'}}), /TERMINAL_EXPECTED_LOSS/);
  await assert.rejects(lose(state, peer, 'no.such.case', ''), /EXPECTED_TERMINATION_BEFORE_EXIT/);
  assert.deepEqual(state.peers, [peer]);
});
