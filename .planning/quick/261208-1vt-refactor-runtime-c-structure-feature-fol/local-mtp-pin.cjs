'use strict';

// TEMPORARY, never committed: re-pins phase1-baseline-mtp to the current verification csproj so a focus run can
// reach the historical replays behind VerifyProducer. Revert the json file right after the focus run.
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');

const root = path.resolve(__dirname, '../../..');
const file = path.join(root, 'docs/code/generated-callsite-adaptations.json');
const text = fs.readFileSync(file, 'utf8');
const registry = JSON.parse(text);
const inventory = registry.producerInventories.find(item => item.id === 'phase1-baseline-mtp');
const input = inventory.sourceInputs[0];
const current = crypto.createHash('sha256').update(fs.readFileSync(path.join(root, input.path))).digest('hex');
const next = inventory.sourceInputs.map(item => ({...item, sha256: item === input ? current : item.sha256}));
const nextSet = crypto.createHash('sha256').update(JSON.stringify(next)).digest('hex');
if (current === input.sha256) {
  console.log('MTP pin already current');
} else {
  const count = (pattern) => text.split(pattern).length - 1;
  if (count(input.sha256) !== 1 || count(inventory.sourceInputsSha256) !== 1) throw new Error('hash not unique');
  fs.writeFileSync(file, text.replace(input.sha256, current).replace(inventory.sourceInputsSha256, nextSet), 'utf8');
  console.log(`MTP pin temporarily ${input.sha256.slice(0, 8)} -> ${current.slice(0, 8)}`);
}
