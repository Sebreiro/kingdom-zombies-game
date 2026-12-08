'use strict';

// Runs a command from the checkout root with the workspace isolation environment applied.
// usage: node run.cjs <program> [args...]
const path = require('node:path');
const {spawnSync} = require('node:child_process');

const root = path.resolve(__dirname, '../../..');
const printed = spawnSync(process.execPath, [path.join(root, 'src/godot-game/tools/workspace-paths.cjs'),
  '--print-env', 'sh'], {cwd: root, encoding: 'utf8'});
const env = {...process.env};
for (const line of printed.stdout.split(/\r?\n/)) {
  const match = /^export ([A-Z_]+)='(.*)'$/.exec(line);
  if (match) env[match[1]] = match[2];
}
const [program, ...args] = process.argv.slice(2);
const result = spawnSync(program === 'node' ? process.execPath : program, args, {cwd: root, env, stdio: 'inherit',
  shell: false});
process.exitCode = result.status ?? 1;
