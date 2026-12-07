'use strict';
// The pinned CPython and PowerShell resolve from the shared root's .local/tools. Every shared root here is a
// temporary folder named through KZ_SHARED_LOCAL; nothing reads or writes the real shared root.
const test = require('node:test'), assert = require('node:assert/strict');
const fs = require('node:fs'), path = require('node:path'), os = require('node:os');
const python = require('./python.cjs');
const {powerShell} = require('./cases/census.cjs');

const slash = value => value.replaceAll('\\', '/');
function shared(t) {
  const base = fs.realpathSync.native(fs.mkdtempSync(path.join(os.tmpdir(), 'kz-prerequisites-')));
  t.after(() => fs.rmSync(base, {recursive: true, force: true}));
  return path.join(base, 'shared');
}
function place(file, value) {
  fs.mkdirSync(path.dirname(file), {recursive: true});
  fs.writeFileSync(file, value);
  return file;
}

test('PythonPin_Default_ResolvesSharedRootTool', t => {
  const root = shared(t);
  assert.equal(python.pythonPath({KZ_SHARED_LOCAL: root}),
    slash(path.join(root, 'tools', 'python', '3.12.14', 'python', 'python.exe')));
});

test('PythonPin_Override_WinsOverSharedRoot', t => {
  const root = shared(t), chosen = path.join(root, 'elsewhere', 'python.exe');
  assert.equal(python.pythonPath({KZ_SHARED_LOCAL: root, KZ_PHASE4_PYTHON: chosen}), slash(chosen));
});

test('PythonPin_Record_NamesTheStandaloneBuild', () => {
  assert.equal(python.PIN.version, '3.12.14');
  assert.deepEqual(python.PIN.libraries, {pillow: '13.0.0'});
  assert.equal(python.PIN.executableSha256, '4796bc182e858e4440f638fe5dab250d6172745ddec84e41c6afbc192a3198f9');
  assert.equal(python.PIN.runtimeLibrarySha256, '20f90b7ce0d97e23c15385cd1731dfbdeabe3c50eb8d3c5c105f780dcc88f5a6');
  assert.equal(python.PIN.source.build, 'cpython-3.12.14+20260929-x86_64-pc-windows-msvc-install_only');
  assert.match(python.PIN.source.archiveSha256, /^[0-9a-f]{64}$/);
  assert.doesNotMatch(JSON.stringify(python.PIN), /codex-runtimes/);
});

test('PythonPin_MissingSharedTool_RefusesLaunch', t => {
  const executable = python.pythonPath({KZ_SHARED_LOCAL: shared(t)});
  assert.throws(() => python.verifyPython(executable), /^Error: PYTHON_PIN missing /);
});

test('PythonPin_MismatchedSharedTool_RefusesLaunch', t => {
  const executable = python.pythonPath({KZ_SHARED_LOCAL: shared(t)});
  place(executable, 'another interpreter');
  assert.throws(() => python.verifyPython(executable), /^Error: PYTHON_PIN executable /);
});

test('PowerShell_SharedToolPresent_UsesSharedTool', t => {
  const root = shared(t);
  const file = place(path.join(root, 'tools', 'pwsh', '7.6.9', process.platform === 'win32' ? 'pwsh.exe' : 'pwsh'), 'x');
  assert.equal(powerShell({KZ_SHARED_LOCAL: root}), file);
});

test('PowerShell_SharedToolMissing_FallsBackToPath', t => {
  const root = shared(t);
  fs.mkdirSync(path.join(root, 'tools', 'pwsh', '7.6.9'), {recursive: true});
  assert.equal(powerShell({KZ_SHARED_LOCAL: root}), 'pwsh');
});
