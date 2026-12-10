'use strict';

// Structure tool of quick task 261208-1vt. CommonJS, Node built-ins only, never spawns git.
//
// Modes (run from anywhere; paths are checkout-relative with `/`):
//   self-check [--rebuild]
//       in-memory measure cases M1-M10 and promote cases P1-P8; prints SELF-CHECK PASS <n> or SELF-CHECK FAIL
//   measure [--scope <file or folder>]... [--list] [--json <file>] [--no-fail] [--rebuild]
//       counts the hand-written C# of core, game and multiplayer-abstractions per the master plan's counting
//       definition (500 file lines, 500 type lines, 20 methods, 15 fields, partial and nested rules)
//   promote --type <full name of a nested type> --name <NewName> [--folder <folder>] [--dry-run] [--json <file>]
//       moves a nested type to its own top-level file and rewrites every reference in core, game,
//       multiplayer-abstractions and tests/verification by symbol identity; all-or-nothing
// Exit codes: 0 clean or applied; 1 violations, refusal or self-check failure; 2 usage or infrastructure (STRUCTURE_*).
//
// The C# sources live in ./structure/*.cs. They are compiled offline into the ignored folder
// .local/temp/261208-1vt/structure against the Microsoft.CodeAnalysis.CSharp version pinned in
// src/godot-game/Directory.Packages.props, referenced by HintPath from the already restored package folder. The
// generated project has no PackageReference and its NuGet.config clears every package source, so nothing is ever
// downloaded. No project, props, targets, editorconfig or NuGet file is written into this quick folder, because the
// repository's graph and architecture checks discover such files anywhere in the checkout.
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const {spawnSync} = require('node:child_process');

const root = path.resolve(__dirname, '../../..');
const SOURCES = path.join(__dirname, 'structure');
const OUT = path.join(root, '.local/temp/261208-1vt/structure');
const PACKAGES_PROPS = 'src/godot-game/Directory.Packages.props';
const GAME_PROJECT = 'src/godot-game/game/KingdomZombies.csproj';
const RUNTIME_PROJECTS = [
  'src/godot-game/multiplayer-abstractions/KingdomZombies.Multiplayer.Abstractions.csproj',
  'src/godot-game/core/KingdomZombies.Core.csproj',
  GAME_PROJECT,
];
const TESTS_PROJECT = 'src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj';
const SKIPPED_SEGMENTS = new Set(['bin', 'obj', '.godot']);
const MODES = new Set(['self-check', 'measure', 'promote']);

class StructureError extends Error {
  constructor(code, detail) {
    super(`STRUCTURE_${code} ${detail}`);
    this.code = code;
  }
}

function toolEnv() {
  const workspace = require(path.join(root, 'src/godot-game/tools/workspace-paths.cjs'));
  return workspace.isolationEnv(root, {DOTNET_CLI_TELEMETRY_OPTOUT: '1', DOTNET_NOLOGO: '1'});
}

function dotnet(args, env, options = {}) {
  const {launch} = require(path.join(root, 'src/godot-game/tools/dotnet.cjs'));
  const child = launch(root, 'dotnet', args);
  return spawnSync('dotnet', child.args, {cwd: child.cwd, env, encoding: 'utf8', maxBuffer: 256 * 1024 * 1024,
    shell: false, ...options});
}

function pinnedRoslynVersion() {
  const text = fs.readFileSync(path.join(root, PACKAGES_PROPS), 'utf8');
  const match = /<PackageVersion\s+Include="Microsoft\.CodeAnalysis\.CSharp"\s+Version="\[?([^\]"]+)\]?"/.exec(text);
  if (!match) throw new StructureError('ROSLYN_VERSION', PACKAGES_PROPS);
  return match[1];
}

function godotSharpPath(env) {
  const text = fs.readFileSync(path.join(root, GAME_PROJECT), 'utf8');
  const match = /Sdk="Godot\.NET\.Sdk\/([^"]+)"/.exec(text);
  if (!match) throw new StructureError('GODOTSHARP_VERSION', GAME_PROJECT);
  const file = path.join(env.NUGET_PACKAGES, 'godotsharp', match[1], 'lib', 'net8.0', 'GodotSharp.dll');
  if (!fs.existsSync(file)) throw new StructureError('GODOTSHARP_MISSING', file);
  return file;
}

function escapeXml(text) {
  return text.replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;');
}

function projectText(env) {
  const version = pinnedRoslynVersion();
  const packages = env.NUGET_PACKAGES;
  const common = path.join(packages, 'microsoft.codeanalysis.common', version, 'lib', 'net9.0', 'Microsoft.CodeAnalysis.dll');
  const csharp = path.join(packages, 'microsoft.codeanalysis.csharp', version, 'lib', 'net9.0',
    'Microsoft.CodeAnalysis.CSharp.dll');
  for (const file of [common, csharp]) {
    if (!fs.existsSync(file)) throw new StructureError('ROSLYN_MISSING', file);
  }
  return [
    '<Project Sdk="Microsoft.NET.Sdk">',
    '  <PropertyGroup>',
    '    <TargetFramework>net10.0</TargetFramework>',
    '    <LangVersion>14.0</LangVersion>',
    '    <Nullable>enable</Nullable>',
    '    <ImplicitUsings>disable</ImplicitUsings>',
    '    <OutputType>Exe</OutputType>',
    '    <UseAppHost>false</UseAppHost>',
    '    <AssemblyName>Structure</AssemblyName>',
    '    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>',
    '    <EnableNETAnalyzers>false</EnableNETAnalyzers>',
    '    <EnforceCodeStyleInBuild>false</EnforceCodeStyleInBuild>',
    '    <GenerateDocumentationFile>false</GenerateDocumentationFile>',
    '    <TreatWarningsAsErrors>false</TreatWarningsAsErrors>',
    '    <NuGetAudit>false</NuGetAudit>',
    '  </PropertyGroup>',
    '  <ItemGroup>',
    `    <Compile Include="${escapeXml(path.join(SOURCES, '*.cs'))}" />`,
    '    <Reference Include="Microsoft.CodeAnalysis">',
    `      <HintPath>${escapeXml(common)}</HintPath>`,
    '    </Reference>',
    '    <Reference Include="Microsoft.CodeAnalysis.CSharp">',
    `      <HintPath>${escapeXml(csharp)}</HintPath>`,
    '    </Reference>',
    '  </ItemGroup>',
    '</Project>',
    '',
  ].join('\n');
}

const NUGET_CONFIG = [
  '<?xml version="1.0" encoding="utf-8"?>',
  '<configuration>',
  '  <packageSources>',
  '    <clear />',
  '  </packageSources>',
  '</configuration>',
  '',
].join('\n');

function writeIfChanged(file, text) {
  if (fs.existsSync(file) && fs.readFileSync(file, 'utf8') === text) return;
  fs.writeFileSync(file, text, 'utf8');
}

function sourceFiles() {
  return fs.readdirSync(SOURCES).filter(name => name.endsWith('.cs')).sort();
}

function stampOf(project) {
  const hash = crypto.createHash('sha256').update(project);
  for (const name of sourceFiles()) {
    hash.update('\0' + name + '\0');
    hash.update(fs.readFileSync(path.join(SOURCES, name)));
  }
  return hash.digest('hex');
}

function ensureBuilt(env, rebuild) {
  fs.mkdirSync(OUT, {recursive: true});
  const project = projectText(env);
  const csproj = path.join(OUT, 'Structure.csproj');
  writeIfChanged(csproj, project);
  writeIfChanged(path.join(OUT, 'Directory.Build.props'), '<Project />\n');
  writeIfChanged(path.join(OUT, 'Directory.Build.targets'), '<Project />\n');
  writeIfChanged(path.join(OUT, 'global.json'), fs.readFileSync(path.join(root, 'src/godot-game/global.json'), 'utf8'));
  writeIfChanged(path.join(OUT, 'NuGet.config'), NUGET_CONFIG);
  const dll = path.join(OUT, 'bin', 'Structure.dll');
  const stampFile = path.join(OUT, 'stamp.txt');
  const stamp = stampOf(project);
  const current = fs.existsSync(stampFile) ? fs.readFileSync(stampFile, 'utf8').trim() : '';
  if (!rebuild && fs.existsSync(dll) && current === stamp) return dll;
  const result = dotnet(['build', csproj, '-c', 'Release', '-o', path.join(OUT, 'bin'), '-nologo', '-v:q',
    '-nodeReuse:false', '--disable-build-servers'], env);
  if (result.status !== 0) {
    process.stderr.write(result.stdout + result.stderr);
    throw new StructureError('BUILD_FAILED', csproj);
  }
  const warnings = (result.stdout + result.stderr).split('\n').filter(line => /warning [A-Z]+\d+/.test(line));
  if (warnings.length) process.stderr.write(warnings.join('\n') + '\n');
  fs.writeFileSync(stampFile, stamp + '\n', 'utf8');
  return dll;
}

function relative(file) {
  return path.relative(root, file).replaceAll('\\', '/');
}

function evaluate(env, project) {
  const result = dotnet(['msbuild', path.join(root, project), '-nologo', '-nodeReuse:false', '-p:Configuration=Debug',
    '-getItem:Compile', '-getItem:InternalsVisibleTo', '-getProperty:DefineConstants', '-getProperty:LangVersion',
    '-getProperty:AssemblyName', '-getProperty:RootNamespace'], env);
  if (result.status !== 0) {
    process.stderr.write(result.stdout + result.stderr);
    throw new StructureError('EVALUATION_FAILED', project);
  }
  const data = JSON.parse(result.stdout);
  const properties = data.Properties ?? {};
  const items = data.Items ?? {};
  const compile = (items.Compile ?? []).map(item => relative(item.FullPath))
    .filter(file => !file.split('/').some(segment => SKIPPED_SEGMENTS.has(segment)));
  return {
    name: properties.AssemblyName,
    project,
    folder: path.posix.dirname(project),
    rootNamespace: properties.RootNamespace,
    runtime: RUNTIME_PROJECTS.includes(project),
    defines: String(properties.DefineConstants ?? '').split(';').map(item => item.trim()).filter(Boolean),
    langVersion: properties.LangVersion ?? '',
    internalsVisibleTo: (items.InternalsVisibleTo ?? []).map(item => item.Identity),
    compile: [...new Set(compile)].sort(),
  };
}

function writeProjects(env, withTests) {
  const projects = [...RUNTIME_PROJECTS, ...(withTests ? [TESTS_PROJECT] : [])].map(item => evaluate(env, item));
  const file = path.join(OUT, 'projects.json');
  fs.writeFileSync(file, JSON.stringify({root, projects}, null, 2) + '\n', 'utf8');
  return file;
}

function main(argv) {
  const [mode, ...rest] = argv;
  if (!MODES.has(mode)) {
    process.stderr.write('usage: node structure.cjs self-check|measure|promote [options] (see the header)\n');
    return 2;
  }
  const rebuild = rest.includes('--rebuild');
  const forwarded = rest.filter(item => item !== '--rebuild')
    .map((item, index, all) => index > 0 && all[index - 1] === '--json' ? path.resolve(process.cwd(), item) : item);
  const env = toolEnv();
  const dll = ensureBuilt(env, rebuild);
  const args = [dll, mode, '--root', root];
  if (mode !== 'self-check') {
    args.push('--projects', writeProjects(env, mode === 'promote'), '--godot-sharp', godotSharpPath(env));
  }
  const run = dotnet([...args, ...forwarded], env, {stdio: 'inherit', encoding: undefined});
  if (run.error) throw new StructureError('RUN_FAILED', run.error.message);
  return run.status ?? 2;
}

try {
  process.exitCode = main(process.argv.slice(2));
} catch (error) {
  process.stderr.write((error instanceof StructureError ? error.message : 'STRUCTURE_ERROR ' + error.stack) + '\n');
  process.exitCode = 2;
}
