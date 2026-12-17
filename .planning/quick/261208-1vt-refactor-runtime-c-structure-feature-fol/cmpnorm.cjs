// usage: node cmpnorm.cjs <gate.json>: BASELINE failures whose first line differs after path normalization
const fs = require('fs');
const path = require('path');
const root = path.resolve(__dirname, '../../..');
const base = JSON.parse(fs.readFileSync(path.join(root,
  '.planning/quick/261208-1vt-refactor-runtime-c-structure-feature-fol/261208-1vt-BASELINE.json'), 'utf8'));
const run = JSON.parse(fs.readFileSync(process.argv[2], 'utf8'));
const esc = s => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
const rootRe = new RegExp(esc(root) + '|' + esc(root.replace(/\\/g, '/')), 'gi');
const norm = t => String(t ?? '').split('\n')[0].trim().replace(rootRe, '<ROOT>')
  .replace(/'<ROOT>\\\.local\\temp[^']*'/g, "'<TEMP>'").replace(/[0-9a-f]{32}|[0-9a-f-]{36}/gi, '<ID>')
  .replace(/\d{8}T\d{6}Z/g, '<TS>');
const byName = new Map(base.failures.map(item => [item.name, item]));
const differ = [];
let same = 0;
for (const f of run.failures) {
  const row = byName.get(f.name);
  if (!row) continue;
  const expected = row.message ?? row.firstLine ?? null;
  if (expected === null || /not run/i.test(String(expected))) continue;
  if (norm(expected) === norm(f.message)) same++; else differ.push([f.name, norm(expected).slice(0, 220), norm(f.message).slice(0, 220)]);
}
console.log('same', same, 'differ', differ.length);
const groups = {};
for (const d of differ) { const k = d[0].replace(/\(.*$/, ''); groups[k] = (groups[k] || 0) + 1; }
console.log(groups);
for (const d of differ.slice(0, Number(process.argv[3] ?? 6))) console.log(d.join('\n   '));
