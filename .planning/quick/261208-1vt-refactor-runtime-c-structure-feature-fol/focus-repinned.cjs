'use strict';

// Runs proof-gate focus runs with the TEMPORARY local MTP re-pin, then restores the original json bytes.
// usage: node focus-repinned.cjs "<filter args>" ["<filter args>" ...]   (each quoted group is one focus run)
const fs = require('node:fs');
const path = require('node:path');
const {spawnSync} = require('node:child_process');

const root = path.resolve(__dirname, '../../..');
const json = path.join(root, 'docs/code/generated-callsite-adaptations.json');
const original = fs.readFileSync(json);
const run = (args) => spawnSync(process.execPath, [path.join(__dirname, 'run.cjs'), 'node', ...args],
  {cwd: root, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024});
try {
  const pin = spawnSync(process.execPath, [path.join(__dirname, 'local-mtp-pin.cjs')], {encoding: 'utf8'});
  process.stdout.write(pin.stdout + pin.stderr);
  for (const group of process.argv.slice(2)) {
    const result = run(['.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/proof-gate.cjs',
      '--focus', ...group.split(/\s+/).filter(Boolean)]);
    const lines = (result.stdout + result.stderr).split('\n');
    console.log(`=== ${group}`);
    console.log(lines.filter(line => /^(Run folder|BASELINE|DRIFT|INTERFERENCE|NEW|FOCUS|  )/.test(line))
      .map(line => line.slice(0, 600)).join('\n'));
  }
} finally {
  fs.writeFileSync(json, original);
  console.log('restored generated-callsite-adaptations.json');
}
