'use strict';

// Development bootstrap only. These raw logs are not Phase 1 acceptance reports.
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const crypto = require('node:crypto');
const { spawn } = require('node:child_process');
const {launch}=require('../dotnet.cjs');
const workspace = require('../workspace-paths.cjs');
const root = path.resolve(__dirname, '../../../..');
const project = path.join(root, 'src/godot-game/game');
const nonce = crypto.randomUUID();
// Locations resolve on first use, so requiring this module spawns nothing.
let resolved;
const where = () => resolved ??= workspace.locations(root);
const runDirectory = () => where().runs('verification', nonce);
const manifestPath = path.join(__dirname, 'toolchain.json');
// NuGet.config globalPackagesFolder, relative to src/godot-game; in a main checkout it is the shared runner folder.
const PACKAGES_FOLDER = '../../.local/nuget/global-packages';
const timeoutMs = 60_000;
const ASSERT_MARKER = 'ENGINE_PROOF_ASSERT ';
const IDENTITY_MARKER = 'ENGINE_PROOF_IDENTITY ';
const fail = (id, message) => { const error = new Error(message); error.diagnostic = id; throw error; };
const hash = (file, algorithm = 'sha256') => crypto.createHash(algorithm).update(fs.readFileSync(file)).digest('hex');
// JSON.parse accepts repeated keys. Pins must reject them before parsing loses identity.
function parseJson(text) {
  if (Buffer.byteLength(text) > 1_048_576) fail('PINS_CONFLICT', 'Declaration exceeds 1 MiB');
  let offset = 0;
  const whitespace = () => { while (/\s/.test(text[offset] ?? '') && offset < text.length) offset++; };
  const string = () => {
    const start = offset++;
    while (offset < text.length) {
      if (text[offset++] === '"') return JSON.parse(text.slice(start, offset));
      if (text[offset - 1] === '\\') offset++;
    }
    fail('PINS_CONFLICT', 'Unterminated JSON string');
  };
  function value(depth = 0) {
    if (depth > 32) fail('PINS_CONFLICT', 'Declaration nesting exceeds 32');
    whitespace();
    if (text[offset] === '{') {
      offset++; whitespace();
      const seen = new Set();
      if (text[offset] === '}') { offset++; return; }
      for (;;) {
        whitespace();
        if (text[offset] !== '"') fail('PINS_CONFLICT', 'Expected JSON key');
        const key = string();
        if (seen.has(key)) fail('PINS_CONFLICT', `Duplicate JSON declaration ${key}`);
        seen.add(key); whitespace();
        if (text[offset++] !== ':') fail('PINS_CONFLICT', 'Expected colon');
        value(depth + 1); whitespace();
        const separator = text[offset++];
        if (separator === '}') return;
        if (separator !== ',') fail('PINS_CONFLICT', 'Expected comma');
      }
    }
    if (text[offset] === '[') {
      offset++; whitespace();
      if (text[offset] === ']') { offset++; return; }
      for (;;) {
        value(depth + 1); whitespace();
        const separator = text[offset++];
        if (separator === ']') return;
        if (separator !== ',') fail('PINS_CONFLICT', 'Expected array comma');
      }
    }
    if (text[offset] === '"') { string(); return; }
    const primitive = text.slice(offset).match(/^(?:true|false|null|-?(?:0|[1-9]\d*)(?:\.\d+)?(?:[eE][+-]?\d+)?)/);
    if (!primitive) fail('PINS_CONFLICT', 'Invalid JSON value');
    offset += primitive[0].length;
  }
  value(); whitespace();
  if (offset !== text.length) fail('PINS_CONFLICT', 'Trailing JSON content');
  return JSON.parse(text);
}
const readJson = file => parseJson(fs.readFileSync(file, 'utf8'));
const resolveLocal = relative => {
  const target = path.resolve(root, relative);
  if (!target.startsWith(root + path.sep)) fail('PATH_OUTSIDE_WORKSPACE', relative);
  return target;
};
function environment(extra = {}) {
  return workspace.isolationEnv(root, {
    NUGET_PACKAGES: where().nuget.packages,
    DOTNET_CLI_TELEMETRY_OPTOUT: '1', DOTNET_NOLOGO: '1',
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE: '1',
    KZ_PROOF_NONCE: nonce,
    ...extra,
  });
}

async function command(label, executable, args, options = {}) {
  const configured=launch(root,executable,args);
  args=configured.args;
  const started = new Date().toISOString();
  const result = await new Promise(resolve => {
    let child;
    try {
      child = spawn(executable, args, {
        cwd: configured.cwd, env: environment(options.env), windowsHide: true,
        detached: process.platform !== 'win32', shell: false,
      });
    } catch (error) {
      resolve({ executable, args, started, code: null, spawnError: error.message, stdout: '', stderr: '' });
      return;
    }
    let output = '', error = '', timedOut = false, spawnError;
    child.stdout.on('data', chunk => { output += chunk; });
    child.stderr.on('data', chunk => { error += chunk; });
    child.on('error', value => { spawnError = value.message; });
    const timer = setTimeout(() => {
      timedOut = true;
      if (process.platform === 'win32') {
        const killer = spawn('taskkill.exe', ['/pid', String(child.pid), '/T', '/F'], { windowsHide: true });
        killer.on('error', () => child.kill());
      } else {
        try { process.kill(-child.pid, 'SIGKILL'); } catch { child.kill('SIGKILL'); }
      }
    }, options.timeoutMs ?? timeoutMs);
    child.on('close', (code, signal) => {
      clearTimeout(timer);
      resolve({ executable, args, started, code, signal, timedOut, spawnError, stdout: output, stderr: error });
    });
  });
  fs.writeFileSync(path.join(runDirectory(), label + '.json'), JSON.stringify(result, null, 2));
  fs.writeFileSync(path.join(runDirectory(), label + '.log'), result.stdout + result.stderr);
  if (result.timedOut) fail('CHILD_TIMEOUT', `${label}: exceeded ${options.timeoutMs ?? timeoutMs}ms; descendants terminated`);
  if (result.spawnError) fail(label.startsWith('engine') ? 'ENGINE_MISSING' : 'TOOL_MISSING', `${label}: ${result.spawnError}`);
  if (result.code !== 0) fail(options.diagnostic ?? 'CHILD_FAILED', `${label}: exit ${result.code}; see ${runDirectory()}`);
  return result.stdout.trim();
}

function validateManifest(manifest) {
  for (const key of ['engine', 'engineFullVersion', 'sdk', 'compiler', 'language', 'framework', 'node', 'runtime', 'editorRuntime', 'coverageTool']) {
    if (typeof manifest[key] !== 'string' || manifest[key].length === 0) fail('PINS_MISSING', key);
  }
  if (!Array.isArray(manifest.godotPackages)) fail('PINS_MISSING', 'four Godot packages required');
  const seen = new Set();
  for (const item of manifest.godotPackages) {
    if (seen.has(item.id)) fail('PINS_CONFLICT', `duplicate package ${item.id}`);
    seen.add(item.id);
    if (item.version !== manifest.engine) fail('PINS_MISMATCH', `${item.id} differs from engine`);
    if (!/^[a-f0-9]{64}$/.test(item.sha256)) fail('PINS_MISSING', `${item.id} SHA-256`);
    if (!/^[A-Za-z0-9+/]{86}==$/.test(item.contentHash ?? '')) fail('PINS_MISSING', `${item.id} contentHash`);
  }
  const required = ['Godot.NET.Sdk', 'Godot.SourceGenerators', 'GodotSharp', 'GodotSharpEditor'];
  if (manifest.godotPackages.length !== 4) fail('PINS_MISSING', 'four Godot packages required');
  if (required.some(id => !seen.has(id))) fail('PINS_MISSING', 'matching SDK/bindings/generator');
  const supported = ['engine=4.7.2', 'engineFullVersion=4.7.2.stable.mono.official.ed1daf0bf', 'sdk=10.0.404', 'compiler=5.9.0-1.26529.119 (2ab2854867733112c84ac12c4273d7970ac3afdf)', 'language=14.0', 'framework=net10.0', 'node=24.22.1', 'runtime=10.0.15', 'editorRuntime=8.0.16', 'coverageTool=18.12.0'];
  for (const pair of supported) {
    const [key, value] = pair.split('=');
    if (manifest[key] !== value) fail('PINS_MISMATCH', `unsupported ${key}=${manifest[key]}; expected ${value}`);
  }
  return JSON.stringify(Object.fromEntries(required.sort().map(id => [id, manifest.godotPackages.find(item => item.id === id).version])));
}

function declarations(manifest, inputs) {
  const sdk = parseJson(inputs.global).sdk;
  if (!sdk?.version) fail('PINS_MISSING', 'global.json SDK');
  if (sdk.version !== manifest.sdk || sdk.rollForward !== 'disable' || sdk.allowPrerelease !== false) fail('PINS_MISMATCH', 'global.json exact SDK policy');
  const tool = parseJson(inputs.tools).tools?.['dotnet-coverage'];
  if (!tool?.version) fail('PINS_MISSING', 'dotnet-coverage local tool');
  if (tool.version !== manifest.coverageTool || tool.rollForward !== false) fail('PINS_MISMATCH', 'dotnet-coverage version/rollForward');
  const one = (pattern, description) => {
    const matches = [...inputs.project.matchAll(pattern)];
    if (matches.length === 0) fail('PINS_MISSING', description);
    if (matches.length !== 1) fail('PINS_CONFLICT', description);
    return matches[0][1];
  };
  if (one(/\bSdk="Godot.NET.Sdk\/([^"]+)"/g, 'Godot SDK') !== manifest.engine
      || one(/<TargetFramework>([^<]+)<\/TargetFramework>/g, 'framework') !== manifest.framework
      || one(/<LangVersion>([^<]+)<\/LangVersion>/g, 'language') !== manifest.language) fail('PINS_MISMATCH', 'project engine/framework/language');
  // NuGet ignores XML comments, so this check does too. Every <add> element counts, whatever its attribute order and
  // whether it is self-closing; key and value are read separately.
  const nuget = inputs.nuget.replace(/<!--[\s\S]*?-->/g, '');
  const attribute = (element, name) => {
    const values = [...element.matchAll(new RegExp(`\\s${name}\\s*=\\s*(?:"([^"]*)"|'([^']*)')`, 'g'))];
    return values.length === 1 ? values[0][1] ?? values[0][2] : undefined;
  };
  const adds = text => [...text.matchAll(/<add\b[^>]*>/g)].map(([element]) => ({ key: attribute(element, 'key'), value: attribute(element, 'value') }));
  // Sources are read only inside <packageSources>, so the <config> add element is never counted as a source.
  const sections = [...nuget.matchAll(/<packageSources\b[^>]*>([\s\S]*?)<\/packageSources>/g)];
  if (sections.length !== 1) fail('PINS_MISMATCH', 'NuGet.config needs exactly one packageSources element');
  // Without a leading <clear />, user- and machine-level sources (and their source mappings) are inherited.
  if (!/^\s*(?:<clear\s*\/>|<clear\s*>\s*<\/clear>)/.test(sections[0][1])) fail('PINS_MISMATCH', 'NuGet.config packageSources must start with <clear />');
  const sources = adds(sections[0][1]);
  if (new Set(sources.map(row => row.key)).size !== sources.length || new Set(sources.map(row => row.value)).size !== sources.length) fail('PINS_CONFLICT', 'NuGet sources');
  if (!Array.isArray(manifest.feeds) || manifest.feeds.length !== 1 || sources.length !== 1 || sources[0].key !== 'nuget.org' || sources[0].value !== manifest.feeds[0]) fail('PINS_MISMATCH', 'NuGet.config must declare only the official feed');
  // The editor restores with this folder; runners override it with NUGET_PACKAGES.
  const folders = adds(nuget).filter(row => row.key === 'globalPackagesFolder');
  if (folders.length !== 1 || folders[0].value !== PACKAGES_FOLDER) fail('PINS_MISMATCH', `NuGet.config globalPackagesFolder must be ${PACKAGES_FOLDER}`);
  const fallback = [...nuget.matchAll(/<fallbackPackageFolders\b[^>]*>([\s\S]*?)<\/fallbackPackageFolders>/g)];
  if (fallback.length !== 1 || !/<clear\s*\/>/.test(fallback[0][1])) fail('PINS_MISMATCH', 'NuGet.config must clear fallbackPackageFolders');
}

function pinControls(manifest) {
  const inputs = {
    global: fs.readFileSync(path.join(root, 'src/godot-game/global.json'), 'utf8'),
    tools: fs.readFileSync(path.join(root, 'src/godot-game/.config/dotnet-tools.json'), 'utf8'),
    project: fs.readFileSync(path.join(project, 'KingdomZombies.csproj'), 'utf8'),
    nuget: fs.readFileSync(path.join(root, 'src/godot-game/NuGet.config'), 'utf8'),
  };
  declarations(manifest, inputs);
  const controls = [];
  const reject = (id, diagnostic, operation) => {
    try { operation(); } catch (error) {
      if (error.diagnostic !== diagnostic) throw error;
      controls.push({ id, diagnostic, status: 'pass' }); return;
    }
    fail('PINS_CONTROL_FAILED', `${id} was accepted`);
  };
  reject('missing-sdk', 'PINS_MISSING', () => validateManifest({ ...manifest, sdk: undefined }));
  reject('duplicate-package', 'PINS_CONFLICT', () => validateManifest({ ...manifest, godotPackages: [manifest.godotPackages[0], manifest.godotPackages[0], ...manifest.godotPackages.slice(2)] }));
  reject('generator-mismatch', 'PINS_MISMATCH', () => validateManifest({ ...manifest, godotPackages: manifest.godotPackages.map(item => item.id === 'Godot.SourceGenerators' ? { ...item, version: '4.7.1' } : item) }));
  reject('compiler-mismatch', 'PINS_MISMATCH', () => validateManifest({ ...manifest, compiler: '5.0.0' }));
  reject('engine-mismatch', 'PINS_MISMATCH', () => validateManifest({ ...manifest, engineFullVersion: '4.7.1.stable' }));
  reject('duplicate-json-same', 'PINS_CONFLICT', () => parseJson('{"sdk":"10.0.404","sdk":"10.0.404"}'));
  reject('duplicate-json-conflict', 'PINS_CONFLICT', () => parseJson('{"sdk":"10.0.404","sdk":"8.0.100"}'));
  reject('missing-global-sdk', 'PINS_MISSING', () => declarations(manifest, { ...inputs, global: '{"sdk":{}}' }));
  reject('conflicting-global-sdk', 'PINS_MISMATCH', () => declarations(manifest, { ...inputs, global: inputs.global.replace('10.0.404', '8.0.100') }));
  reject('duplicate-framework', 'PINS_CONFLICT', () => declarations(manifest, { ...inputs, project: inputs.project.replace('</PropertyGroup>', '<TargetFramework>net10.0</TargetFramework></PropertyGroup>') }));
  reject('extra-nuget-source', 'PINS_MISMATCH', () => declarations(manifest, { ...inputs, nuget: inputs.nuget.replace('</packageSources>', '  <add key="extra" value="https://example.invalid/v3/index.json" />\n  </packageSources>') }));
  reject('extra-nuget-source-reversed', 'PINS_MISMATCH', () => declarations(manifest, { ...inputs, nuget: inputs.nuget.replace('</packageSources>', '  <add value="https://example.invalid/v3/index.json" key="extra" />\n  </packageSources>') }));
  reject('extra-nuget-source-element', 'PINS_MISMATCH', () => declarations(manifest, { ...inputs, nuget: inputs.nuget.replace('</packageSources>', '  <add key="extra" value="https://example.invalid/v3/index.json"></add>\n  </packageSources>') }));
  reject('missing-nuget-clear', 'PINS_MISMATCH', () => {
    const nuget = inputs.nuget.replace(/(<packageSources>\s*)<clear\s*\/>\s*/, '$1');
    if (nuget === inputs.nuget) fail('PINS_CONTROL_FAILED', 'missing-nuget-clear found no <clear /> to remove');
    declarations(manifest, { ...inputs, nuget });
  });
  reject('missing-packages-folder', 'PINS_MISMATCH', () => declarations(manifest, { ...inputs, nuget: inputs.nuget.replace(/^.*key="globalPackagesFolder".*\r?\n/m, '') }));
  // A run-local packages folder with small stand-in packages pinned by a copy of the manifest, so this probe needs no
  // prior restore: the unchanged folder must pass, one changed contentHash must not. The real restored packages are
  // checked after restore by --probe engine and the game-test runner.
  const stale = path.join(runDirectory(), 'stale-packages');
  try {
    const standIn = { ...manifest, godotPackages: manifest.godotPackages.map(pkg => {
      const id = pkg.id.toLowerCase(), folder = path.join(stale, id, pkg.version), bytes = Buffer.from(`stand-in ${pkg.id} ${pkg.version}`);
      const contentHash = crypto.createHash('sha512').update(bytes).digest('base64');
      fs.mkdirSync(folder, { recursive: true });
      fs.writeFileSync(path.join(folder, `${id}.${pkg.version}.nupkg`), bytes);
      fs.writeFileSync(path.join(folder, '.nupkg.metadata'), JSON.stringify({ version: 2, contentHash }));
      return { ...pkg, sha256: crypto.createHash('sha256').update(bytes).digest('hex'), contentHash };
    }) };
    verifyGodotPackages(standIn, stale);
    reject('stale-package-bytes', 'PACKAGE_HASH', () => {
      const sharp = standIn.godotPackages.find(item => item.id === 'GodotSharp');
      const metadata = path.join(stale, 'godotsharp', sharp.version, '.nupkg.metadata');
      const changed = JSON.parse(fs.readFileSync(metadata, 'utf8'));
      changed.contentHash = 'A'.repeat(86) + '==';
      fs.writeFileSync(metadata, JSON.stringify(changed));
      verifyGodotPackages(standIn, stale);
    });
  } finally {
    // The stand-in folder is this run's own payload; pins-controls.json below records the result.
    fs.rmSync(stale, { recursive: true, force: true });
  }
  const permutation = Object.fromEntries(Object.entries(manifest).reverse());
  permutation.godotPackages = [...manifest.godotPackages].reverse();
  if (validateManifest(permutation) !== validateManifest(manifest)) fail('PINS_CONFLICT', 'Permutation changed selection');
  declarations(permutation, { ...inputs, global: JSON.stringify({ sdk: { allowPrerelease: false, rollForward: 'disable', version: manifest.sdk } }) });
  controls.push({ id: 'equivalent-permutation', status: 'pass' });
  fs.writeFileSync(path.join(runDirectory(), 'pins-controls.json'), JSON.stringify({ nonce, controls }, null, 2));
}

// Read-only check of the restored Godot packages: each nupkg SHA-256 and its .nupkg.metadata contentHash (the value
// the lock pins; for signed packages it differs from .nupkg.sha512) must equal toolchain.json. Never deletes.
function verifyGodotPackages(manifest, packagesRoot) {
  for (const pkg of manifest.godotPackages) {
    const id = pkg.id.toLowerCase(), folder = path.join(packagesRoot, id, pkg.version);
    const nupkg = path.join(folder, `${id}.${pkg.version}.nupkg`), metadata = path.join(folder, '.nupkg.metadata');
    if (!fs.existsSync(nupkg) || hash(nupkg) !== pkg.sha256) fail('PACKAGE_HASH', `${pkg.id} ${pkg.version} nupkg SHA-256 in ${folder}`);
    let contentHash;
    try { contentHash = JSON.parse(fs.readFileSync(metadata, 'utf8')).contentHash; } catch { contentHash = undefined; }
    if (contentHash !== pkg.contentHash) fail('PACKAGE_HASH', `${pkg.id} ${pkg.version} contentHash in ${metadata}`);
  }
}

function observedIdentity(name, actual, expected) {
  if (actual !== expected) fail('PINS_MISMATCH', `${name} ${actual}; expected ${expected}`);
}

// The engine is the Godot that godot-engine.cjs located and whose version it accepted.
async function tools(manifest, godot) {
  if (process.versions.node !== manifest.node) fail('PINS_MISMATCH', `Node ${process.versions.node}; expected ${manifest.node}`);
  const sdk = await command('sdk-version', 'dotnet', ['--version']);
  observedIdentity('SDK', sdk, manifest.sdk);
  const runtimes = await command('runtimes', 'dotnet', ['--list-runtimes']);
  for (const version of [manifest.runtime, manifest.editorRuntime]) {
    if (!runtimes.includes(`Microsoft.NETCore.App ${version} [`)) fail('RUNTIME_INCOMPATIBLE', `Missing Microsoft.NETCore.App ${version}`);
  }
  const sdkList = await command('sdk-list', 'dotnet', ['--list-sdks']);
  const sdkLine = sdkList.split(/\r?\n/).find(line => line.startsWith(manifest.sdk + ' ['));
  if (!sdkLine) fail('PINS_MISMATCH', 'Selected SDK missing');
  const sdkRoot = sdkLine.slice(sdkLine.indexOf('[') + 1, -1);
  const compiler = path.join(sdkRoot, manifest.sdk, 'Roslyn/bincore/csc.dll');
  const compilerVersion = await command('compiler-version', 'dotnet', [compiler, '-version']);
  observedIdentity('Compiler', compilerVersion, manifest.compiler);
  return { sdk, dotnet: path.join(path.dirname(sdkRoot), process.platform === 'win32' ? 'dotnet.exe' : 'dotnet'), compiler, compilerSha256: hash(compiler), compilerVersion, engine: godot.console, engineVersion: godot.version, node: process.execPath, nodeSha256: hash(process.execPath), platform: process.platform, architecture: process.arch, release: os.release() };
}

async function infrastructureControls(manifest) {
  const controls = [];
  const reject = async (id, diagnostic, operation) => {
    try { await operation(); } catch (error) {
      if (error.diagnostic !== diagnostic) throw error;
      controls.push({ id, diagnostic, status: 'pass' }); return;
    }
    fail('INFRASTRUCTURE_CONTROL_FAILED', `${id} was accepted`);
  };
  await reject('missing-engine', 'ENGINE_MISSING', () => command('engine-missing-control', path.join(runDirectory(), 'nonexistent-engine'), []));
  await reject('failed-restore', 'RESTORE_FAILED', () => command('restore-failed-control', 'dotnet', ['restore', path.join(runDirectory(), 'nonexistent.csproj')], { diagnostic: 'RESTORE_FAILED' }));
  const sdkList = fs.readFileSync(path.join(runDirectory(), 'sdk-list.log'), 'utf8');
  const sdkLine = sdkList.split(/\r?\n/).find(line => line.startsWith(manifest.sdk + ' ['));
  const sdkRoot = sdkLine.slice(sdkLine.indexOf('[') + 1, -1);
  const runtimeConfig = path.join(runDirectory(), 'incompatible.runtimeconfig.json');
  fs.writeFileSync(runtimeConfig, JSON.stringify({ runtimeOptions: { tfm: 'net99.0', rollForward: 'Disable', framework: { name: 'Microsoft.NETCore.App', version: '99.0.0' } } }));
  await reject('incompatible-runtime', 'RUNTIME_INCOMPATIBLE', () => command('runtime-incompatible-control', 'dotnet', ['exec', '--runtimeconfig', runtimeConfig, path.join(sdkRoot, manifest.sdk, 'Roslyn/bincore/csc.dll'), '-version'], { diagnostic: 'RUNTIME_INCOMPATIBLE' }));
  await reject('child-timeout', 'CHILD_TIMEOUT', () => command('timeout-control', process.execPath, ['-e', 'setInterval(() => {}, 1000)'], { timeoutMs: 200 }));
  fs.writeFileSync(path.join(runDirectory(), 'infrastructure-controls.json'), JSON.stringify({ nonce, controls }, null, 2));
}

function validateEnginePackages(manifest, locked) {
  const expected = [
    ...manifest.godotPackages.filter(item => item.id !== 'Godot.NET.Sdk'),
    { id: 'Meziantou.Analyzer', version: '3.0.312' },
    { id: 'Roslynator.Analyzers', version: '5.0.1' },
    { id: 'Microsoft.CodeAnalysis.BannedApiAnalyzers', version: '5.6.0' },
  ];
  const projects = ['kingdomzombies.core', 'kingdomzombies.multiplayer.abstractions'];
  if (!locked || Object.keys(locked).length !== expected.length + projects.length
      || expected.some(item => locked[item.id]?.resolved !== item.version)
      || projects.some(id => locked[id]?.type !== 'Project' || Object.keys(locked[id]).length !== 1)) fail('RESTORE_FAILED', 'Unexpected package/project closure');
}

async function engineProbe(manifest, godot) {
  const identity = await tools(manifest, godot);
  await infrastructureControls(manifest);
  // The repository NuGet.config applies; NUGET_PACKAGES from environment() overrides its relative packages folder.
  const args = ['src/godot-game/game/KingdomZombies.csproj', '--disable-parallel', '-p:NuGetAudit=false'];
  await command('restore', 'dotnet', ['restore', ...args], { diagnostic: 'RESTORE_FAILED' });
  verifyGodotPackages(manifest, where().nuget.packages);
  const locked = readJson(path.join(project, 'packages.lock.json')).dependencies[manifest.framework];
  validateEnginePackages(manifest, locked);
  await command('restore-locked', 'dotnet', ['restore', ...args, '--locked-mode'], { diagnostic: 'RESTORE_FAILED' });
  await command('build', 'dotnet', ['build', 'src/godot-game/game/KingdomZombies.csproj', '--no-restore', '--configuration', 'Debug', '-p:NuGetAudit=false'], { diagnostic: 'COMPILER_FAILED' });
  const output = await command('engine', godot.console, ['--headless', '--path', project, '--rendering-method', 'gl_compatibility', '--scene', 'res://proofs/ProofScene.tscn'], { diagnostic: 'ENGINE_FAILED' });
  const assertions = output.split(/\r?\n/).filter(line => line.startsWith(ASSERT_MARKER)).map(line => JSON.parse(line.slice(ASSERT_MARKER.length)));
  const expected = ['construction', 'ready', 'exit'];
  if (assertions.length !== expected.length || assertions.some((value, i) => value.nonce !== nonce || value.assertion !== expected[i])) fail('ENGINE_EVIDENCE', 'Expected exactly one fresh construction/ready/exit sequence');
  const identities = output.split(/\r?\n/).filter(line => line.startsWith(IDENTITY_MARKER)).map(line => JSON.parse(line.slice(IDENTITY_MARKER.length)));
  if (identities.length !== 1 || identities[0].nonce !== nonce || identities[0].runtime !== manifest.runtime) fail('RUNTIME_INCOMPATIBLE', 'Engine runtime identity missing or incompatible');
  fs.writeFileSync(path.join(runDirectory(), 'compatibility.json'), JSON.stringify({ nonce, kind: 'raw-compatibility-only', identity, engineIdentity: identities[0], assertions, inputSha256: hash(manifestPath), scriptSha256: hash(path.join(project, 'proofs/ProofScene.cs')) }, null, 2));
  return assertions;
}

async function boundariesProbe() {
  for (const file of ['src/godot-game/core/KingdomZombies.Core.csproj', 'src/godot-game/multiplayer-abstractions/KingdomZombies.Multiplayer.Abstractions.csproj']) {
    if (!fs.existsSync(resolveLocal(file))) fail('BOUNDARIES_MISSING', file);
    await command(path.basename(file) + '-build', 'dotnet', ['build', file], { diagnostic: 'BOUNDARIES_BUILD' });
  }
}

async function main() {
  const at = where();
  workspace.assertSharedIgnored(root);
  workspace.ensure(at.cliHome, at.nuget.packages, at.nuget.http, at.nuget.scratch, at.temp(), runDirectory());
  const args = process.argv.slice(2);
  const prepareOnly = args.length === 1 && args[0] === '--prepare';
  if (!prepareOnly && (args.length !== 2 || args[0] !== '--probe' || !['engine', 'pins', 'boundaries'].includes(args[1]))) {
    fail('USAGE', 'node src/godot-game/tools/verification/bootstrap.cjs --prepare | --probe engine|pins|boundaries');
  }
  const manifest = readJson(manifestPath);
  validateManifest(manifest);
  if (args[1] === 'boundaries') await boundariesProbe();
  else {
    // Required here, not at the top: runner fixtures copy this file without the locator to use parseJson.
    const engine = require('../godot-engine.cjs').locate();
    if (prepareOnly) {
      const identity = await tools(manifest, engine);
      fs.writeFileSync(path.join(runDirectory(), 'tools.json'), JSON.stringify(identity, null, 2), { flag: 'wx' });
    } else if (args[1] === 'engine') await engineProbe(manifest, engine);
    else { pinControls(manifest); await tools(manifest, engine); }
  }
  const probe = prepareOnly ? 'prepare' : args[1];
  console.log(JSON.stringify({ nonce, probe, status: 'pass', evidenceKind: 'raw-compatibility-only', logs: path.relative(root, runDirectory()) }));
}

module.exports = { parseJson, validateManifest, declarations, observedIdentity, validateEnginePackages, verifyGodotPackages };
if (require.main === module) main().catch(error => {
  let logs = null;
  try { logs = runDirectory(); } catch {}
  const result = { nonce, status: 'fail', diagnostic: error.diagnostic ?? 'BOOTSTRAP_FAILED', message: error.message, logs: logs && path.relative(root, logs) };
  if (logs && fs.existsSync(logs)) fs.writeFileSync(path.join(logs, 'failure.json'), JSON.stringify(result, null, 2));
  console.error(JSON.stringify(result));
  process.exitCode = 1;
});
