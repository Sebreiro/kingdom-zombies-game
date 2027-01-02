'use strict';

const assert = require('node:assert/strict');
const crypto = require('node:crypto');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const test = require('node:test');
const {
  failureDetail, discoveredTests, membersOf, verifyMembership, verifyTestResults, verifyRestoredPackages,
} = require('./basic.cjs');
const { verifyEdges } = require('./edge-check.cjs');

const spec = [
  '## Edge Coverage',
  '| Edge | Category | Requirement | Status | Verification | Resolution |',
  '| E001 | empty | R01 | resolved | explicit | Empty map produces no result. |',
  '| E002 | bound | R02 | deferred | Phase 12 | Later behavior. |',
].join('\n');
const edge = (methodName, typeName = 'FixtureTests') => ({ type: { methodName, typeName, namespace: 'Game.Tests' } });

test('the edge check counts one discovered test method and carries deferred rows forward', () => {
  const check = edge('Phase06_E001_EmptyMap');
  assert.deepEqual(verifyEdges('06', spec, [check, check]), {
    phase: 6, expected: 1, methods: { E001: 'Game.Tests.FixtureTests.Phase06_E001_EmptyMap' },
  });
});

test('the edge check rejects a missing and a duplicate tested edge', () => {
  assert.throws(() => verifyEdges('06', spec, []), /EDGE_TEST_MISSING E001/);
  assert.throws(() => verifyEdges('06', spec, [edge('Phase06_E001_One'), edge('Phase06_E001_Two')]),
    /EDGE_TEST_DUPLICATE E001/);
  assert.throws(() => verifyEdges('06', spec, [edge('Phase06_E002_Later')]), /EDGE_TEST_UNEXPECTED E002/);
});

test('test execution is reconciled against the named discovery records', () => {
  const row = { uid: 'a'.repeat(64), displayName: 'Game.Tests.Fixture.Success' };
  const discovered = discoveredTests(JSON.stringify({ schemaVersion: 1, tests: [row] }));
  const result = (name, status = 'passed', skipped = 0) => ({
    results: {
      summary: { tests: 1, passed: 1, failed: 0, pending: 0, skipped, other: 0 },
      tests: [{ name, status }],
    },
  });
  assert.doesNotThrow(() => verifyTestResults(discovered, result(row.displayName)));
  assert.throws(() => verifyTestResults(discovered, result('Game.Tests.Fixture.Different')), /TEST_RESULT_MEMBERSHIP/);
  assert.throws(() => verifyTestResults(discovered, result(row.displayName, 'skipped', 1)), /TEST_NON_PASS/);
  assert.throws(() => discoveredTests('{"schemaVersion":1,"tests":[]}'), /TEST_DISCOVERY_EMPTY/);
});

test('a test name that a console can garble is refused at discovery', () => {
  const listing = displayName => JSON.stringify({ schemaVersion: 1, tests: [{ uid: 'b'.repeat(64), displayName }] });
  assert.doesNotThrow(() => discoveredTests(listing('A.Theory(expected: "right_punch_a", seconds: 0.8)')));
  // xunit shortens an argument of more than 50 characters with three middle dots; a Windows console replaces them.
  for (const name of ['A.Theory(expected: "strike_right_\u00b7\u00b7\u00b7")', 'A.Theory(expected: "\ufffd")']) {
    assert.throws(() => discoveredTests(listing(name)), /TEST_DISCOVERY_ASCII A\.Theory/);
  }
});

test('a failed command names its failed tests before the last lines of its output', () => {
  const stack = '    at Game.Tests.Fixture.Run() in Fixture.cs:237\n'.repeat(60);
  const xunit = ['failed Game.Tests.List.Link_IsNotSeen (50ms)', '  failed to open (the file)', stack,
    'failed Game.Tests.List.Row(text: "a (b)", time: 1.5) (1m 05s 120ms)', stack, 'Test run summary: Failed!'].join('\r\n');
  assert.ok(failureDetail({ stdout: xunit }).startsWith(
    '\nFailed tests:\nGame.Tests.List.Link_IsNotSeen\nGame.Tests.List.Row(text: "a (b)", time: 1.5)\n'));
  assert.ok(failureDetail({ stdout: xunit }).endsWith(xunit.slice(-1000)));
  const node = '\u2716 a parent (0.457ms)\n  \u2716 a child (1.3ms)\n\u2714 a good one (2ms)\n\u2716 failing tests:\n';
  const again = node + stack + '\u2716 a parent (0.457ms)';
  assert.equal(failureDetail({ stdout: again, stderr: '' }),
    '\nFailed tests:\na parent\na child\n' + again.slice(-1000));
  const many = Array.from({ length: 52 }, (_, index) => 'failed Game.Tests.Row' + index + ' (1ms)').join('\n');
  assert.match(failureDetail({ stdout: many }), /\nGame\.Tests\.Row49\nand 2 more\n/);
  assert.equal(failureDetail({ stdout: 'a broken build', stderr: 'a warning' }), '\na warning\na broken build');
  assert.equal(failureDetail({}), '');
});

test('the tests of a trait are the listed tests that carry exactly that key and value', () => {
  const traits = (...pairs) => pairs.map(([key, value]) => ({ key, value }));
  const tests = [
    { displayName: 'A.One', traits: traits(['Case', 'a.one'], ['Check', 'repository']) },
    { displayName: 'A.Two', traits: traits(['Case', 'a.two'], ['Check', 'other']) },
    { displayName: 'A.Three', traits: traits(['Case', 'a.three']) },
    { displayName: 'A.Four' },
    { displayName: 'A.Five', traits: traits(['Group', 'repository'], ['Check', 'repository']) },
  ];
  assert.deepEqual(membersOf(tests, 'Check', 'repository'), ['A.One', 'A.Five']);
  assert.deepEqual(membersOf(tests, 'Check', 'missing'), []);
  assert.deepEqual(membersOf([], 'Check', 'repository'), []);
});

test('the membership of a trait needs the two listings to agree and at least the minimum of tests', () => {
  assert.doesNotThrow(() => verifyMembership(['A.Two', 'A.One'], ['A.One', 'A.Two'], 2));
  assert.doesNotThrow(() => verifyMembership(['A.One', 'A.Two', 'A.Three'], ['A.Three', 'A.Two', 'A.One'], 2));
  // One lost or mistyped Check trait leaves equal lists of one name: only the minimum notices it.
  assert.throws(() => verifyMembership(['A.One'], ['A.One'], 2), /REPOSITORY_TEST_FLOOR/);
  assert.throws(() => verifyMembership([], [], 1), /REPOSITORY_TEST_FLOOR/);
  assert.throws(() => verifyMembership(['A.One', 'A.Two'], ['A.One', 'A.Three'], 2), /REPOSITORY_TEST_MEMBERSHIP/);
  assert.throws(() => verifyMembership(['A.One', 'A.Two'], ['A.One'], 2), /REPOSITORY_TEST_MEMBERSHIP/);
  assert.throws(() => verifyMembership(['A.One'], ['A.One', 'A.Two'], 2), /REPOSITORY_TEST_MEMBERSHIP/);
});

test('the Godot package check after restore accepts the pinned bytes and rejects a changed package', t => {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-basic-packages-'));
  t.after(() => fs.rmSync(root, { recursive: true, force: true }));
  // A temporary checkout whose toolchain.json pins two small packages in a temporary NUGET_PACKAGES folder.
  const packages = path.join(root, 'packages');
  const pins = ['Godot.NET.Sdk', 'GodotSharp'].map(id => {
    const folder = path.join(packages, id.toLowerCase(), '4.7.2');
    const bytes = Buffer.from('package ' + id);
    const contentHash = crypto.createHash('sha512').update(bytes).digest('base64');
    fs.mkdirSync(folder, { recursive: true });
    fs.writeFileSync(path.join(folder, id.toLowerCase() + '.4.7.2.nupkg'), bytes);
    fs.writeFileSync(path.join(folder, '.nupkg.metadata'), JSON.stringify({ contentHash }));
    return { id, version: '4.7.2', sha256: crypto.createHash('sha256').update(bytes).digest('hex'), contentHash };
  });
  const verification = path.join(root, 'src/godot-game/tools/verification');
  fs.mkdirSync(verification, { recursive: true });
  fs.writeFileSync(path.join(verification, 'toolchain.json'), JSON.stringify({ godotPackages: pins }));
  const context = { root, env: { NUGET_PACKAGES: packages } };
  const evidence = name => {
    const folder = path.join(root, name);
    fs.mkdirSync(folder);
    return folder;
  };
  const record = name => JSON.parse(fs.readFileSync(path.join(root, name, 'godot-packages.json'), 'utf8'));

  verifyRestoredPackages(context, evidence('pinned'));
  assert.equal(record('pinned').status, 'pass');
  fs.writeFileSync(path.join(packages, 'godotsharp/4.7.2/godotsharp.4.7.2.nupkg'), 'changed bytes');
  assert.throws(() => verifyRestoredPackages(context, evidence('changed')), /godot-packages: PACKAGE_HASH GodotSharp 4\.7\.2/);
  assert.equal(record('changed').status, 'fail');
});
