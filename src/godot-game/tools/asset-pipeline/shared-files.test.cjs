'use strict';
// The narrow shared-root reader: a file reached through a link in any folder below the shared root is refused, as the
// checkout readers refuse it. The shared root is a temporary KZ_SHARED_LOCAL folder.
const test = require('node:test'), assert = require('node:assert/strict');
const fs = require('node:fs'), os = require('node:os'), path = require('node:path');
const content = require('./content.cjs');

function sharedRoot(t) {
  const base = fs.realpathSync.native(fs.mkdtempSync(path.join(os.tmpdir(), 'kz-shared-files-')));
  const previous = process.env.KZ_SHARED_LOCAL;
  process.env.KZ_SHARED_LOCAL = path.join(base, 'shared');
  t.after(() => {
    if (previous === undefined) delete process.env.KZ_SHARED_LOCAL; else process.env.KZ_SHARED_LOCAL = previous;
    fs.rmSync(base, {recursive: true, force: true});
  });
  return path.join(base, 'shared');
}

test('a shared file below a linked folder of the shared root is refused', t => {
  const shared = sharedRoot(t);
  fs.mkdirSync(path.join(shared, 'elsewhere', 'packages', 'p'), {recursive: true});
  fs.writeFileSync(path.join(shared, 'elsewhere', 'packages', 'p', 'p.nupkg'), 'package');
  fs.mkdirSync(path.join(shared, 'nuget', 'global-packages', 'q'), {recursive: true});
  fs.writeFileSync(path.join(shared, 'nuget', 'global-packages', 'q', 'q.nupkg'), 'package');
  assert.equal(content.sharedFile('packages', 'q', 'q.nupkg'), path.join(shared, 'nuget', 'global-packages', 'q', 'q.nupkg'));
  // Godot comes from godot-engine.cjs, so the shared Godot download and tool kinds are gone.
  for (const kind of ['downloads', 'tools']) assert.throws(() => content.sharedFile(kind, 'q'), /SHARED_PATH_DENIED/);
  fs.rmSync(path.join(shared, 'nuget'), {recursive: true, force: true});
  try {
    fs.symlinkSync(path.join(shared, 'elsewhere'), path.join(shared, 'nuget'), 'junction');
  } catch {
    t.skip('this OS cannot create a junction or symbolic link');
    return;
  }
  assert.throws(() => content.sharedFile('packages', 'p', 'p.nupkg'), /PATH_REPARSE/);
});
