// usage: node cmpbase.cjs <focus.json or whole tests.json>: BASELINE failures whose first message line differs
const fs = require('fs');
const path = require('path');
const root = path.resolve(__dirname, '../../..');
const base = JSON.parse(fs.readFileSync(path.join(root,
  '.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/261208-1vt-BASELINE.json'), 'utf8'));
const run = JSON.parse(fs.readFileSync(process.argv[2], 'utf8'));
const first = (text) => String(text ?? '').split('\n')[0].trim();
const byName = new Map(base.failures.map(item => [item.name, item]));
let same = 0, notRun = 0;
const differ = [];
for (const failure of run.failures) {
  const row = byName.get(failure.name);
  if (!row) continue;
  const expected = row.message ?? row.firstLine ?? null;
  if (expected === null || /not run/i.test(String(expected))) { notRun++; continue; }
  if (first(expected) === first(failure.message)) same++;
  else differ.push([failure.name, first(expected).slice(0, 200), first(failure.message).slice(0, 200)]);
}
console.log('same', same, 'notRun', notRun, 'differ', differ.length);
for (const d of differ) console.log(d.join('\n   '));
