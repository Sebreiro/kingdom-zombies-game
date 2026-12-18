'use strict';

// The Godot locator with injected environment, file and process functions; no real Godot is needed.
const test = require('node:test');
const assert = require('node:assert/strict');
const godot = require('./godot-engine.cjs');

const VERSION = '4.7.2';
const OFFICIAL = '4.7.2.stable.mono.official.ed1daf0bf';

// A fake machine: files that exist, the output each executable prints and the executables that were run.
function machine({files = [], output = OFFICIAL, status = 0, platform = 'win32'} = {}) {
  const present = new Set(files), ran = [];
  return {
    ran,
    options: env => ({
      env, platform, version: VERSION,
      exists: file => present.has(file),
      isFile: file => present.has(file),
      run: (file, args) => { ran.push([file, args]); return {status, stdout: output + '\n'}; },
    }),
  };
}

const refused = (operation, diagnostic) => assert.throws(operation, error => {
  assert.equal(error.diagnostic, diagnostic);
  assert.match(error.message, /docs\/workflow\/setup\.md/);
  return true;
});

test('KZ_GODOT naming an existing absolute file resolves to it and its console sibling', () => {
  const native = 'C:\\Godot\\Godot_v4.7.2-stable_mono_win64.exe';
  const console = 'C:\\Godot\\Godot_v4.7.2-stable_mono_win64_console.exe';
  const fake = machine({files: [native, console]});
  const found = godot.locate(fake.options({KZ_GODOT: native, PATH: ''}));
  assert.deepEqual(found, {native, console, version: OFFICIAL});
  assert.deepEqual(fake.ran, [[console, ['--headless', '--version']]]);
});

test('KZ_GODOT naming the console executable finds the GUI executable beside it', () => {
  const native = 'C:\\Godot\\Godot.exe', console = 'C:\\Godot\\Godot_console.exe';
  const found = godot.locate(machine({files: [native, console]}).options({KZ_GODOT: console}));
  assert.deepEqual([found.native, found.console], [native, console]);
});

test('without a sibling both executables are the given file', () => {
  const lone = 'C:\\Godot\\Godot.exe';
  const found = godot.locate(machine({files: [lone]}).options({KZ_GODOT: lone}));
  assert.deepEqual([found.native, found.console], [lone, lone]);
  const linux = '/opt/godot/Godot_v4.7.2-stable_mono_linux.x86_64';
  const posix = godot.locate(machine({files: [linux], platform: 'linux'}).options({KZ_GODOT: linux}));
  assert.deepEqual([posix.native, posix.console], [linux, linux]);
});

test('KZ_GODOT that is relative, missing or a folder fails with GODOT_MISSING', () => {
  const fake = machine({files: ['C:\\Godot\\Godot.exe']});
  refused(() => godot.locate(fake.options({KZ_GODOT: 'Godot\\Godot.exe'})), godot.GODOT_MISSING);
  refused(() => godot.locate(fake.options({KZ_GODOT: 'C:\\Godot\\Missing.exe'})), godot.GODOT_MISSING);
  refused(() => godot.locate(fake.options({KZ_GODOT: 'C:\\Godot'})), godot.GODOT_MISSING);
  assert.deepEqual(fake.ran, []);
});

test('without KZ_GODOT the first godot on PATH resolves', () => {
  const windows = machine({files: ['D:\\b\\godot.exe', 'D:\\c\\godot.exe']});
  assert.equal(godot.locate(windows.options({Path: 'D:\\a;"D:\\b";D:\\c'})).console, 'D:\\b\\godot.exe');
  const linux = machine({files: ['/usr/local/bin/godot'], platform: 'linux'});
  assert.equal(godot.locate(linux.options({PATH: '/usr/bin:/usr/local/bin'})).native, '/usr/local/bin/godot');
});

test('Windows skips godot without an extension, which it cannot start, and finds a later godot.exe', () => {
  const fake = machine({files: ['D:\\a\\godot', 'D:\\b\\godot.exe']});
  assert.equal(godot.locate(fake.options({PATH: 'D:\\a;D:\\b'})).console, 'D:\\b\\godot.exe');
  refused(() => godot.locate(machine({files: ['D:\\a\\godot']}).options({PATH: 'D:\\a'})), godot.GODOT_MISSING);
});

test('on Windows a root-relative or drive-relative KZ_GODOT fails, as in .NET IsPathFullyQualified', () => {
  for (const file of ['\\Godot\\Godot.exe', '/Godot/Godot.exe', 'C:Godot\\Godot.exe']) {
    refused(() => godot.locate(machine({files: [file]}).options({KZ_GODOT: file})), godot.GODOT_MISSING);
  }
  for (const file of ['C:/Godot/Godot.exe', '\\\\server\\share\\Godot.exe', '\\\\?\\C:\\Godot\\Godot.exe']) {
    assert.equal(godot.locate(machine({files: [file]}).options({KZ_GODOT: file})).native, file);
  }
});

test('a PATH entry loses one balanced pair of quotes only', () => {
  const fake = machine({files: ['D:\\b\\godot.exe', 'D:\\c\\godot.exe']});
  assert.equal(godot.locate(fake.options({PATH: '"D:\\b;D:\\c'})).console, 'D:\\c\\godot.exe');
  assert.equal(godot.locate(fake.options({PATH: ' "D:\\b" ;D:\\c'})).console, 'D:\\b\\godot.exe');
});

test('a relative PATH entry is skipped', () => {
  const windows = machine({files: ['bin\\godot.exe', 'D:\\c\\godot.exe']});
  assert.equal(godot.locate(windows.options({PATH: 'bin;D:\\c'})).console, 'D:\\c\\godot.exe');
  const linux = machine({files: ['bin/godot'], platform: 'linux'});
  refused(() => godot.locate(linux.options({PATH: 'bin:./bin'})), godot.GODOT_MISSING);
});

test('nothing on PATH fails with GODOT_MISSING', () => {
  refused(() => godot.locate(machine().options({PATH: 'D:\\a;D:\\b'})), godot.GODOT_MISSING);
  refused(() => godot.locate(machine({platform: 'linux'}).options({})), godot.GODOT_MISSING);
});

test('another version, a non-.NET build or a longer word fails with GODOT_VERSION', () => {
  const file = '/opt/godot';
  for (const output of ['4.7.1.stable.mono.official.x', '4.7.2.stable.official.x', '4.7.2.stable.mono.officialX', '']) {
    refused(() => godot.locate(machine({files: [file], output, platform: 'linux'}).options({KZ_GODOT: file})),
      godot.GODOT_VERSION);
  }
  refused(() => godot.locate(machine({files: [file], status: 1, platform: 'linux'}).options({KZ_GODOT: file})),
    godot.GODOT_VERSION);
});

test('the official version without a build id passes', () => {
  const file = '/opt/godot';
  const found = godot.locate(machine({files: [file], output: '4.7.2.stable.mono.official', platform: 'linux'})
    .options({KZ_GODOT: file}));
  assert.equal(found.version, '4.7.2.stable.mono.official');
  assert.equal(godot.versionAccepted(OFFICIAL, VERSION), true);
});

test('a process that cannot start fails with GODOT_MISSING and one that hangs with GODOT_VERSION', () => {
  const file = '/opt/godot';
  const options = error => ({...machine({files: [file], platform: 'linux'}).options({KZ_GODOT: file}),
    run: () => ({error})});
  refused(() => godot.locate(options(Object.assign(new Error('spawn EACCES'), {code: 'EACCES'}))),
    godot.GODOT_MISSING);
  refused(() => godot.locate(options(Object.assign(new Error('spawnSync ETIMEDOUT'), {code: 'ETIMEDOUT'}))),
    godot.GODOT_VERSION);
});

test('missing export templates fail with GODOT_TEMPLATES_MISSING', () => {
  refused(() => godot.exportTemplates(undefined, {exists: () => false, version: VERSION}), godot.GODOT_TEMPLATES_MISSING);
  const file = godot.exportTemplates(undefined, {exists: () => true, version: VERSION});
  assert.match(file.replaceAll('\\', '/'), /\/downloads\/export-templates\/Godot_v4\.7\.2-stable_mono_export_templates\.tpz$/);
});
