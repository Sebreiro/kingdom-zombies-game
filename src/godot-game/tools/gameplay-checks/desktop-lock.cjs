'use strict';

// The lock of the one desktop of this machine. Every checkout of the repository shares it, so a run that opens windows
// waits for no other one: it stops with DESKTOP_LOCKED. A run that was killed cannot take its lock away. So the next
// run does it, but only when it can prove that the owner is gone.

const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const {spawnSync} = require('node:child_process');
const workspace = require('../workspace-paths.cjs');
const {requireTrue} = require('./evidence.cjs');

// A process ID means something only on the system that gave it. A Linux shell on the same PC sees other processes.
const host = () => process.platform + ' ' + os.hostname();

// An owner starts before he writes his lock. Windows gives a free process ID to a new process soon, so a process that
// started this long after the lock is another one. The time covers a clock that was corrected in between.
const NewerMs = 60_000;

// How long the system may take to say when a process started, and the longest time until a run is refused with the start
// of its own process around it. Whoever waits for a refusal waits this long.
const StartQueryMs = 20_000;
const RefusalMs = StartQueryMs + 5000;

function runs(pid) {
  try { process.kill(pid, 0); return true; } catch (error) { return error.code !== 'ESRCH'; }
}

// When a process started, or null when the system does not say it. On Linux the time follows the clock of today and not
// the clock of the start, so it proves nothing there.
function startOf(pid) {
  if (process.platform !== 'win32') return null;
  const {status, stdout} = spawnSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command',
    '([DateTimeOffset](Get-Process -Id ' + pid + ' -ErrorAction Stop).StartTime).ToUnixTimeMilliseconds()'],
  {encoding: 'utf8', windowsHide: true, timeout: StartQueryMs});
  const at = Number(String(stdout ?? '').trim() || Number.NaN);
  return status === 0 && Number.isSafeInteger(at) ? at : null;
}

// Whether the owner that a lock names is surely gone. Whatever cannot be read or proven counts as a living owner.
function ownerGone(text, processes = {runs, startOf}) {
  let owner;
  try { owner = JSON.parse(text); } catch { return false; }
  if (owner?.host !== host() || !Number.isSafeInteger(owner.pid) || owner.pid <= 0) return false;
  if (!processes.runs(owner.pid)) return true;
  const [written, started] = [Date.parse(owner.at), processes.startOf(owner.pid)];
  return Number.isFinite(written) && Number.isFinite(started) && started > written + NewerMs;
}

// Takes the lock of a gone owner away. Two runs can see the same old lock at once, and the slower one must not take
// away the new lock of the faster one. So only the holder of a second file may do it, and he reads the lock again.
function removeGone(file, wanted = () => true, processes) {
  const read = () => { try { return fs.readFileSync(file, 'utf8'); } catch { return null; } };
  const seen = read();
  if (seen === null || !ownerGone(seen, processes) || !wanted(JSON.parse(seen))) return false;
  const guard = file + '.takeover';
  let descriptor;
  try { descriptor = fs.openSync(guard, 'wx'); } catch (error) {
    if (error.code === 'EEXIST') return false;
    throw error;
  }
  try {
    if (read() !== seen) return false;
    fs.unlinkSync(file);
    return true;
  } finally {
    fs.closeSync(descriptor);
    fs.unlinkSync(guard);
  }
}

function acquireLock(root, nonce, processes) {
  const file = workspace.locations(root).locks.desktop;
  workspace.assertSharedIgnored(root);
  fs.mkdirSync(path.dirname(file), {recursive: true});
  removeGone(file, undefined, processes);
  let descriptor;
  try { descriptor = fs.openSync(file, 'wx'); } catch (error) {
    if (error.code === 'EEXIST') {
      throw new Error('DESKTOP_LOCKED: another run or interrupted-run lock; inspect recorded owner before removing '
        + path.basename(file) + (fs.existsSync(file + '.takeover') ? ' and ' + path.basename(file) + '.takeover' : ''));
    }
    throw error;
  }
  fs.writeFileSync(descriptor, JSON.stringify({pid: process.pid, nonce, at: new Date().toISOString(), host: host()}));
  const ownership = fs.readFileSync(file), identity = fs.fstatSync(descriptor);
  let released = false;
  return () => {
    if (released) return;
    released = true;
    fs.closeSync(descriptor);
    requireTrue(fs.existsSync(file) && fs.readFileSync(file).equals(ownership)
      && fs.statSync(file).ino === identity.ino, 'DESKTOP_LOCK_OWNERSHIP_CHANGED');
    fs.unlinkSync(file);
  };
}

// The runner calls this after a child of its own ended without its cleanup. It takes away only the lock of this run.
function clearLock(root, nonce, processes) {
  return removeGone(workspace.locations(root).locks.desktop, owner => owner.nonce === nonce, processes);
}

module.exports = {acquireLock, clearLock, ownerGone, startOf, host, NewerMs, RefusalMs};
