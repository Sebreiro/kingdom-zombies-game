'use strict';

// The one Godot locator of the Node tools. Godot is found through KZ_GODOT (the absolute path of the executable) or
// else `godot` on PATH, and accepted only when `--version` prints the pinned engine of verification/toolchain.json as
// `<engine>.stable.mono.official`, optionally followed by a dot and Godot's build id, which is not compared. The
// export templates file is the one setup download kept in the shared downloads folder. docs/workflow/setup.md says
// how to install both. Requiring this module reads no file and spawns no process.
const fs = require('node:fs');
const path = require('node:path');
const {spawnSync} = require('node:child_process');

const SETUP = 'docs/workflow/setup.md';
const GODOT_MISSING = 'GODOT_MISSING';
const GODOT_VERSION = 'GODOT_VERSION';
const GODOT_TEMPLATES_MISSING = 'GODOT_TEMPLATES_MISSING';
const VERSION_TIMEOUT_MS = 30_000;

const fail = (diagnostic, message) => {
  throw Object.assign(new Error(diagnostic + ': ' + message + '; see ' + SETUP), {diagnostic});
};

let pinned;
function engine() {
  pinned ??= JSON.parse(fs.readFileSync(path.join(__dirname, 'verification', 'toolchain.json'), 'utf8')).engine;
  return pinned;
}

// The accepted first line of `--version`: the pinned engine as an official .NET build, with or without a build id.
function versionAccepted(line, version = engine()) {
  const expected = version + '.stable.mono.official';
  return line === expected || line.startsWith(expected + '.');
}

const isFileDefault = file => {
  try { return fs.statSync(file).isFile(); } catch { return false; }
};

const runDefault = (file, args) => spawnSync(file, args,
  {encoding: 'utf8', windowsHide: true, shell: false, timeout: VERSION_TIMEOUT_MS});

// Windows Godot ships a GUI executable X.exe and a console executable X_console.exe beside it.
function pair(file, exists, windows) {
  const lower = file.toLowerCase();
  if (windows && lower.endsWith('_console.exe')) {
    const native = file.slice(0, -'_console.exe'.length) + '.exe';
    return {native: exists(native) ? native : file, console: file};
  }
  if (windows && lower.endsWith('.exe')) {
    const console = file.slice(0, -'.exe'.length) + '_console.exe';
    return {native: file, console: exists(console) ? console : file};
  }
  return {native: file, console: file};
}

// The rule of .NET Path.IsPathFullyQualified, which EngineRun.cs applies: on Windows a drive letter with a separator
// or a UNC or device path, never a root-relative `\x` or drive-relative `C:x`; elsewhere a path starting with `/`.
function fullyQualified(file, platform) {
  return platform === 'win32' ? /^(?:[A-Za-z]:[\\/]|[\\/][\\/?])/.test(file) : file.startsWith('/');
}

function candidate(env, isFile, platform) {
  const paths = platform === 'win32' ? path.win32 : path.posix;
  const configured = env.KZ_GODOT;
  if (configured) {
    if (!fullyQualified(configured, platform) || !isFile(configured)) {
      fail(GODOT_MISSING, 'KZ_GODOT must be the absolute path of an existing Godot executable: ' + configured);
    }
    return configured;
  }
  const key = Object.keys(env).find(name => platform === 'win32' ? name.toUpperCase() === 'PATH' : name === 'PATH');
  // Windows starts only a file with an executable extension, so an extensionless `godot` there is never a candidate.
  const name = platform === 'win32' ? 'godot.exe' : 'godot';
  for (const entry of String(key ? env[key] : '').split(platform === 'win32' ? ';' : ':')) {
    // One balanced pair of quotes around an entry is removed, as EngineRun.cs does.
    const folder = entry.trim().replace(/^"(.*)"$/, '$1');
    // A relative entry would name another file once a caller runs Godot from another working directory.
    if (!folder || !fullyQualified(folder, platform)) continue;
    const file = paths.join(folder, name);
    if (isFile(file)) return file;
  }
  return fail(GODOT_MISSING, 'set KZ_GODOT to the Godot executable or put godot on PATH');
}

let located;
// Returns {native, console, version}. Options inject env, exists, isFile, run and platform for tests; without them
// the result is cached for the process.
function locate(options = {}) {
  const injected = Object.keys(options).length > 0;
  if (!injected && located) return located;
  const {env = process.env, exists = fs.existsSync, isFile = isFileDefault, run = runDefault,
    platform = process.platform, version = engine()} = options;
  const file = candidate(env, isFile, platform);
  const result = pair(file, exists, platform === 'win32');
  const output = run(result.console, ['--headless', '--version']);
  if (output.error?.code === 'ETIMEDOUT') fail(GODOT_VERSION, result.console + ' did not report a version in time');
  if (output.error) fail(GODOT_MISSING, result.console + ' cannot start (' + output.error.message + ')');
  const line = String(output.stdout ?? '').trim().split(/\r?\n/)[0].trim();
  if (output.status !== 0 || !versionAccepted(line, version)) {
    fail(GODOT_VERSION, result.console + ' reports "' + line + '"; expected ' + version
      + '.stable.mono.official (the Godot ' + version + ' .NET build)');
  }
  result.version = line;
  if (!injected) located = Object.freeze(result);
  return injected ? result : located;
}

// The Godot .NET export templates file in the repository's shared downloads folder.
function exportTemplates(root, options = {}) {
  const {exists = fs.existsSync, version = engine()} = options;
  const file = require('./workspace-paths.cjs').locations(root)
    .downloads('export-templates', 'Godot_v' + version + '-stable_mono_export_templates.tpz');
  if (!exists(file)) fail(GODOT_TEMPLATES_MISSING, 'the Godot ' + version + ' .NET export templates are missing: ' + file);
  return file;
}

module.exports = {locate, exportTemplates, versionAccepted, SETUP, GODOT_MISSING, GODOT_VERSION, GODOT_TEMPLATES_MISSING};
