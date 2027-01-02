'use strict';

const assert = require('node:assert/strict');
const crypto = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');
const network = require('../../tools/lan-checks/network.cjs');
const terminal = require('../../tools/lan-checks/terminal.cjs');
const {environment} = require('../../tools/lan-checks/check.cjs');
const {lines} = require('../../tools/lan-checks/rendered.cjs');
const runStart = require('../../tools/lan-checks/run-start.cjs');
const {targetRow} = require('../../tools/gameplay-checks/target-choice.cjs');

const key = {escape: 4194305, enter: 4194309, menu: 4194370, left: 65, right: 68, down: 4194322, interact: 69,
  inventory: 73, jump: 32, food1: 49, shift: 4194325, ctrl: 4194326, shove: 70};
const stash = {TargetKind: 'Stash', TargetId: 'foundation.stash'};
const current = peer => lines(path.join(peer.directory, 'frames.ndjson')).at(-1);
const actor = (row, id = row.survivors.control) => row.survivors.World.Actors.find(entry => entry.Id === id);
const own = row => row.survivors.Views.own;
const nearby = row => row.survivors.Views.nearby?.Rows ?? [];
const external = row => row.survivors.Views.external;
const item = (row, scope, definition) => row.survivors.Views[scope]?.Rows.find(entry => entry.DefinitionId === definition);
const reference = ({Id, Stamp}) => ({Id, Stamp});
function motionInterval(first, last, movement) {
  const elapsed = last.survivors.World.Elapsed - first.survivors.World.Elapsed;
  const distance = actor(last)?.X - actor(first)?.X;
  if (actor(first)?.Movement !== movement || actor(last)?.Movement !== movement || elapsed < 48 || distance <= 0)
    return null;
  const spent = first.hud.Stamina - last.hud.Stamina;
  return {elapsed, distance, speed: distance / elapsed, spent};
}
// The survivor config sets 3 u/s for walking and 2 u/s for walking backward, and the load slows both alike.
function checkBackward(walking, back) {
  const ratio = back.speed / walking.speed;
  assert(Math.abs(ratio - 2 / 3) < 0.02, 'walking backward has two thirds of the walking speed: ' + ratio);
}
const wait = (state, test, label, ms = 15_000) => network.waitFor(state.peers.filter(peer => !peer.quitRequested),
  Date.now() + ms, test, label);
const inject = (state, peer, request) => network.input(peer, state, Date.now() + 5000, request);
const hold = (state, peer, code, pressed) => network.key(peer, state, Date.now() + 5000, code, pressed);

async function tap(state, peer, code) {
  await hold(state, peer, code, true);
  await hold(state, peer, code, false);
}

// Presses a button of the menu or of a panel. The focus, the press and the release have their own limit each.
async function activate(state, peer, control) {
  await inject(state, peer, {action: 'focus', control});
  await tap(state, peer, key.enter);
}

// The start of a run reads the content and builds the first world within one frame, so the game answers no request until
// it is over. Measured on 2026-12-30: 1.7 s on the quiet development PC and up to 5.8 s with every core busy, before the
// fights of quick task 261230-0l7 as after them. The limit is about twice the slowest one.
const StartMs = 12_000;

// Presses the button that starts a run. The key is released when the run is there, so a slow start fails with its own
// name and not as a key without an answer.
async function startRun(state, peer, control) {
  await inject(state, peer, {action: 'focus', control});
  await hold(state, peer, key.enter, true);
  const from = Date.now();
  await wait(state, () => current(peer)?.ready, 'RUN_START_SLOW ' + peer.role + ' has no run ' + StartMs + ' ms after '
    + control, StartMs);
  (state.starts ??= []).push({role: peer.role, control, milliseconds: Date.now() - from, limit: StartMs});
  await hold(state, peer, key.enter, false);
}

// Starts a run from the main menu through the start step that every driver shares. `before` changes the settings of the
// run before Start there. That last press has the limit and the record of startRun.
function startGame(state, peer, {hosted = false, before = null} = {}) {
  return runStart.startRun({
    activate: control => control === 'Setup/Start' ? startRun(state, peer, control) : activate(state, peer, control),
    record: () => current(peer), wait: (check, name) => wait(state, check, name + ' ' + peer.role)}, {hosted, before});
}

function observe(state, peer, predicate, label) {
  return wait(state, () => {
    const frame = current(peer);
    if (!frame?.survivors?.World || !predicate(frame)) return null;
    assert.equal(frame.pid, peer.pid, label);
    assert.equal(frame.nonce, state.nonce, label);
    assert.equal(frame.provenance, 'read-only-state-observation');
    return frame;
  }, label);
}

async function open(context, rendered = false) {
  const nonce = path.basename(context.directory);
  assert.match(nonce, /^[\da-f-]{36}$/);
  fs.writeFileSync(path.join(context.directory, 'observation.owner'), nonce, {flag: 'wx'});
  const state = {...context, nonce, rendered, runRoot: context.directory,
    platform: process.platform + '-' + process.arch, env: {...environment(context.root), KZ_FIXTURE_OWNER: nonce},
    peers: [], port: await network.allocatePort()};
  state.project = await network.prepareProject(state);
  return state;
}

// One key, and the first record of a frame that has worked it off. `look` waits for a record; a driver with open streams
// gives its own.
async function tapSeen(state, peer, code, look) {
  const {inputEvents} = current(peer);
  await tap(state, peer, code);
  return look(state, peer, row => row.inputEvents >= inputEvents + 2 && row.lastInput?.key === code
    && !row.lastInput.pressed, 'the game takes the key ' + code);
}

// Leads the focus of an open list to the wanted row. A row that comes or goes meanwhile changes the way, so the list is
// read again before the choice. A focus that moved just after the targets changed, by itself or with an arrow, takes no
// key for the rest of half a second, so this waits for it. Gives false when no list is open.
async function aimRow(state, peer, row, kind, id, look) {
  let seen = row;
  for (let round = 0; round < 4; round++) {
    const way = targetRow(seen.campaign?.Targets, kind, id);
    if (way === null) return false;
    if (way.down === 0 && seen.campaign.Targets.Steady) return true;
    if (way.down === 0) {
      seen = await look(state, peer, ({campaign: {Targets}}) => !Targets.Open || Targets.Steady, 'the focus stands');
      continue;
    }
    for (let count = 0; count < way.down; count++) seen = await tapSeen(state, peer, key.down, look);
  }
  throw new Error('TARGET_MOVES ' + kind + ' ' + id);
}

// Uses one target with E, as a player does who knows what he wants. Returns the rows of the list, or none when the
// target was the only one in reach. What the target opens or sends is for the caller to await. A key that does nothing is
// never given again: the focus stood on the row, so the game had to take it, or the target went just before.
async function useTarget(state, peer, kind, id, look = observe) {
  const pressed = await tapSeen(state, peer, key.interact, look);
  if (!await aimRow(state, peer, pressed, kind, id, look)) return [];
  const {RefusedKeys: before} = current(peer).campaign.Targets;
  const {Open: open, RefusedKeys: refused, Rows: rows, Focus: focus} = (await tapSeen(state, peer, key.enter, look))
    .campaign.Targets;
  assert(!open, 'TARGET_NOT_TAKEN ' + kind + ' ' + id + ': the game ' + (refused > before ? 'refused the key with the'
    + ' focus on ' + rows[focus]?.Kind + ' ' + rows[focus]?.Id : 'ignored the key'));
  return pressed.campaign.Targets.Rows;
}

// Does everything of `useTarget` but the last key, and returns this key. So two players can use one target together.
async function aimTarget(state, peer, kind, id, look = observe) {
  if (current(peer).campaign.Targets.Count < 2) return key.interact;
  const pressed = await tapSeen(state, peer, key.interact, look);
  assert(await aimRow(state, peer, pressed, kind, id, look), 'TARGET_LIST_CLOSED ' + kind + ' ' + id);
  return key.enter;
}

// Closes a list that is still open. Without one, Escape would open the in-run menu.
async function closeTargets(state, peer, look = observe) {
  if (!current(peer).campaign.Targets.Open) return;
  const closed = await tapSeen(state, peer, key.escape, look);
  assert.deepEqual([closed.campaign.Targets.Open, closed.runMenu.Open], [false, false], 'Escape closes only the list');
}

// Each role owns one distinctly named profile (UI-SPEC player identity markers). The root sits outside the role
// directory and is passed as the retained root, so a rejoin of the same role keeps the same profile.
const profileNames = {solo: 'Survivor', host: 'Host', 'guest-1': 'Guest 1', 'guest-2': 'Guest 2', 'guest-3': 'Guest 3'};

function profileRoot(state, role) {
  assert(Object.hasOwn(profileNames, role), 'unnamed survivors role ' + role);
  const root = path.join(state.directory, 'profiles', role);
  const file = path.join(root, 'profiles.json');
  if (!fs.existsSync(file)) {
    fs.mkdirSync(root, {recursive: true});
    const id = crypto.randomBytes(16).toString('hex');
    const profiles = [{id, name: profileNames[role], ordinal: 1}];
    fs.writeFileSync(file, JSON.stringify({schema: 1, selected: id, profiles}), {flag: 'wx'});
  }
  return root;
}

async function launch(state, role) {
  const previous = state.peers.find(peer => peer.role === role);
  if (previous) return previous;
  const peer = network.launch(state, role, state.port, profileRoot(state, role));
  state.peers.push(peer);
  await wait(state, () => current(peer)?.pid === peer.pid && current(peer)?.profile?.PlayerId === peer.profile,
    role + ' ordinary profile and menu');
  return peer;
}

function seed(peer, mode) {
  if (mode) fs.writeFileSync(path.join(peer.directory, 'fixture.request'), mode, {flag: 'wx'});
}

// `before` changes the settings of the run before it starts; without settings to change it fails.
async function enter(state, role, mode = null, before = null) {
  const peer = await launch(state, role);
  seed(peer, mode);
  await startGame(state, peer, {hosted: role === 'host', before});
  const first = await observe(state, peer, row => row.ready && row.survivors.FixtureName === mode,
    role + ' current initial authority');
  assert(!fs.existsSync(path.join(peer.directory, 'fixture.request')), 'owned fixture request was consumed');
  return {peer, first};
}

async function join(state, role) {
  const peer = await launch(state, role);
  await activate(state, peer, 'Menu/Join');
  await inject(state, peer, {action: 'address', address: '127.0.0.1:' + state.port});
  await activate(state, peer, 'Browser/JoinAddress');
  await observe(state, peer, row => row.ready && row.survivors.control, role + ' installed public and private state');
  return peer;
}

const panelOpen = row => row.inventoryOpen || row.campWindow?.Open || row.campWindow?.Site || row.runMenu?.Open;

// Escape closes what is open, one step per press, and never leaves the run; the in-run menu then leaves it.
async function endRun(state, peer, ms = 15_000) {
  const deadline = Date.now() + ms;
  const left = () => !current(peer)?.ready && !current(peer)?.survivors;
  for (let presses = 0; !left() && panelOpen(current(peer)); presses++) {
    assert(presses < 16, peer.role + ' keeps a panel open after ' + presses + ' Escapes');
    const {frame} = current(peer);
    await tap(state, peer, key.escape);
    await network.waitFor([peer], deadline, () => current(peer).frame > frame + 2, peer.role + ' frames after Escape');
  }
  if (left()) return;
  await network.leave(peer, state, deadline);
  await network.waitFor([peer], deadline, left, peer.role + ' ordinary main menu after leaving the run');
}

async function leaveWorkspace(peer, state, deadline) {
  await endRun(state, peer, deadline - Date.now());
  await network.stop(peer, state, deadline);
}

/**
 * The first native error of a process as text, or null. A case that makes the engine fail on purpose names each line
 * in `peer.expectedErrors` before. Each name stands for exactly one line, and a named line that never came is wrong too.
 */
function nativeError(peer) {
  const rows = peer.output.split(/\r?\n/);
  for (const line of peer.expectedErrors ?? []) {
    const at = rows.indexOf(line);
    if (at < 0) return peer.role + ' never wrote ' + line;
    rows.splice(at, 1);
  }
  const at = rows.findIndex(row => /(?:SCRIPT ERROR:|ERROR:|Unhandled exception|FATAL)/.test(row));
  return at < 0 ? null : peer.role + ' native error ' + rows.slice(at).join('\n').slice(0, 1600);
}

async function close(state, stop = leaveWorkspace) {
  const errors = [];
  for (const peer of [...state.peers].reverse()) {
    try { await stop(peer, state, Date.now() + 7000); }
    catch (error) { errors.push(error.message); }
  }
  for (const peer of state.peers) {
    try {
      await network.cleanup(peer);
      const error = nativeError(peer);
      assert(!error, error);
    } catch (error) { errors.push(error.message); }
  }
  assert.deepEqual(errors, []);
  // A rendered group writes the record in its own close, after its owned input driver has also closed.
  if (!state.rendered) ended(state);
}

// Both group kinds write the record only after every role's terminal record proves an ordinary Quit with exit 0.
function ended(state) {
  const roles = state.peers.map(peer => {
    const record = terminal.validate(JSON.parse(fs.readFileSync(path.join(peer.directory, 'terminal.json'), 'utf8')));
    assert(record.pid === peer.pid && record.role === peer.role && !record.expectedLoss,
      peer.role + ' did not complete its ordinary Quit');
    return {role: peer.role, pid: peer.pid};
  });
  fs.writeFileSync(path.join(state.directory, 'ordinary-cleanup.json'), JSON.stringify({nonce: state.nonce, roles}),
    {flag: 'wx'});
}

// The evidence that exists only after the end of the group: the record above and the last words of each process.
const endFiles = [/^ordinary-cleanup\.json$/, /^terminal\.json$/, /^console\.log$/];

function evidence(state, id, peers, observations, captures = []) {
  assert(peers.length && Object.keys(observations).length, id + ' lacks observations');
  const roles = peers.map(({role, pid, profile}) => ({role, pid, profile}));
  const file = path.join(state.directory, id + '.json');
  // Receipts of other requests seen while this case awaited its own; recorded, never accepted (see receipt()).
  const interleaved = (state.interleaved ?? []).filter(entry => entry.case === id);
  state.interleaved = [];
  fs.writeFileSync(file, JSON.stringify({id, revision: state.revision, nonce: state.nonce, rendered: state.rendered,
    roles, starts: state.starts ?? [], late: state.late ?? [], observations, interleaved, captures}, null, 2),
  {flag: 'wx'});
  return [file, path.join(state.directory, 'ordinary-cleanup.json'),
    ...peers.flatMap(peer => ['launch.json', 'frames.ndjson', 'terminal.json', 'console.log']
    .map(name => path.join(peer.directory, name))), ...captures];
}

// Each case starts with no run starts, no late rounds and no interleaved receipts, and tags the receipts it records with
// its own id, so a case that fails before writing its evidence cannot leave them in the next case's record.
function begin(state, id) {
  state.case = id;
  [state.starts, state.late] = [[], []];
  state.interleaved = [];
}

// How much a peer has written into its record file.
const framesFile = peer => path.join(peer.directory ?? '', 'frames.ndjson');
const written = peer => peer.directory && fs.existsSync(framesFile(peer)) ? fs.statSync(framesFile(peer)).size : 0;

// The first record of a peer in which it reads that its host does not answer, or null. It must lie between two places
// in the file. The record at the first place may have begun before it, so it does not count. The files are large, so
// this looks for the word and reads only the one record.
const Silence = 'HostSilent';
async function firstSilence(peer, from, to) {
  if (to <= from) return null;
  let carry = Buffer.alloc(0), begun = from === 0;
  const span = {start: Math.max(0, from - 1), end: to - 1, highWaterMark: SearchBytes};
  for await (const added of fs.createReadStream(framesFile(peer), span)) {
    let bytes = Buffer.concat([carry, added]);
    if (!begun) {
      begun = bytes.includes(10);
      bytes = bytes.subarray(begun ? bytes.indexOf(10) + 1 : bytes.length);
    }
    const end = bytes.lastIndexOf(10) + 1;
    for (let found = bytes.indexOf('"' + Silence + '"'); found >= 0 && found < end;) {
      const next = bytes.indexOf(10, found);
      const row = JSON.parse(bytes.toString('utf8', bytes.lastIndexOf(10, found) + 1, next));
      if ((row.persistence?.Notices ?? []).some(({Type}) => Type === Silence)) return row;
      found = bytes.indexOf('"' + Silence + '"', next);
    }
    carry = bytes.subarray(end);
  }
  return null;
}

// A row that stops the host or its messages on purpose says so before, for each guest that will read of it.
function silenceExpected(peer) {
  (peer.silences ??= []).push({from: written(peer), to: Infinity});
}

// The host is there for this guest again. From here on a silence fails the row as before.
function silenceOver(peer) {
  const last = peer.silences?.at(-1);
  assert(last?.to === Infinity, 'HOST_SILENT nobody expected a silence of ' + peer.role);
  last.to = written(peer);
}

// Every guest of a group: the running ones, those that ended or were killed, and those without a window.
const guestsOf = state => [...new Set([...state.peers ?? [], ...state.launches ?? [], ...state.quiet?.peers ?? [],
  ...state.quiet?.launches ?? []])].filter(({role, directory}) => /^guest/.test(role ?? '') && directory);

// A guest that reads that its host does not answer lets go of everything, and its player must press again. When nobody
// stopped the host, this is a fault of the connection. The answer names every such guest, or is empty.
function silences(state) {
  const start = new Map(guestsOf(state).map(peer => [peer, written(peer)]));
  for (const peer of start.keys()) delete peer.silences;
  return async () => {
    const found = [];
    for (const peer of guestsOf(state)) {
      let from = start.get(peer) ?? 0, row = null;
      for (const expected of [...peer.silences ?? [], {from: written(peer), to: Infinity}]) {
        row ??= await firstSilence(peer, from, expected.from);
        from = expected.to;
      }
      if (row) found.push('HOST_SILENT ' + peer.role + ' frame ' + row.frame);
    }
    return found.join(', ');
  };
}

// The scenario group runs a case through this wrapper, which starts its receipt record. A silence of the host fails the
// case, also when the case itself saw nothing of it. When the case fails for another reason, its message names both.
const tracked = cases => Object.fromEntries(Object.entries(cases).map(([id, run]) => [id, async (state, context) => {
  begin(state, id);
  const silent = silences(state);
  let result;
  try { result = await run(state, context); }
  catch (error) {
    const heard = await silent();
    if (heard) error.message = heard + ': ' + error.message;
    throw error;
  }
  const heard = await silent();
  if (heard) throw new Error(heard);
  return result;
}]));

async function reset(state) {
  state.interleaved = [];
  // A guest leaves before its host. A case that failed can leave both in their run.
  for (const role of ['guest-1', 'host', 'solo']) {
    const peer = state.peers.find(entry => entry.role === role);
    if (peer) await endRun(state, peer);
  }
}

// Collects every row of a stream numbered `from` or later across reads. The shared reader keeps only its latest 256
// rows, and diagnostics (frame) and the draw observer (drawFrame) number each row they write consecutively, so a
// number missing between `from` and the newest collected row means rows were dropped between reads. The span then
// fails closed with FRAME_SPAN_GAP instead of judging an incomplete interval.
function contiguous(read, key, from) {
  const rows = new Map();
  return () => {
    for (const row of read()) if (row[key] >= from) rows.set(row[key], row);
    const ordered = [...rows.values()].sort((a, b) => a[key] - b[key]);
    const gap = ordered.findIndex((row, index) => row[key] !== from + index);
    if (gap >= 0) {
      throw new Error('FRAME_SPAN_GAP ' + key + ' ' + (from + gap) + ' missing before ' + ordered[gap][key]);
    }
    return ordered;
  };
}

// The place in the file of a peer at which the first record after `frame` begins. The search starts at the end.
const SearchBytes = 8 * 1024 * 1024;
function placeAfter(file, frame) {
  if (!frame || !fs.existsSync(file)) return 0;
  const size = fs.statSync(file).size;
  const descriptor = fs.openSync(file, 'r');
  try {
    for (let back = SearchBytes; ; back *= 4) {
      const from = Math.max(0, size - back);
      const part = Buffer.alloc(size - from);
      const text = part.subarray(0, fs.readSync(descriptor, part, 0, part.length, from));
      let place = from ? text.indexOf(10) + 1 : 0;
      for (let end = text.indexOf(10, place), first = true; end >= 0; end = text.indexOf(10, place), first = false) {
        if (Number(/"frame":(\d+)/.exec(text.subarray(place, end).toString('utf8'))[1]) > frame) {
          if (first && from) break;
          return from + place;
        }
        place = end + 1;
      }
      if (text.indexOf(10, place) < 0) return from + place;
    }
  } finally {
    fs.closeSync(descriptor);
  }
}

// The records of a peer after `before` that came since the last call. The shared reader keeps only the newest 256
// records, and a driver that reads four large files can be away for longer. This one reads on where it stopped. A
// number that is missing in the file itself still fails.
function recordsAfter(peer, before) {
  const file = path.join(peer.directory, 'frames.ndjson');
  let next = (before?.frame ?? 0) + 1;
  let at = placeAfter(file, next - 1);
  let carry = Buffer.alloc(0);
  return () => {
    const size = fs.existsSync(file) ? fs.statSync(file).size : 0;
    if (size <= at) return [];
    const added = Buffer.alloc(size - at);
    const descriptor = fs.openSync(file, 'r');
    try {
      const read = fs.readSync(descriptor, added, 0, added.length, at);
      at += read;
      carry = Buffer.concat([carry, added.subarray(0, read)]);
    } finally {
      fs.closeSync(descriptor);
    }
    const end = carry.lastIndexOf(10) + 1;
    const rows = carry.subarray(0, end).toString('utf8').split('\n').filter(Boolean).map(line => JSON.parse(line));
    carry = carry.subarray(end);
    for (const row of rows) {
      if (row.frame !== next) throw new Error('FRAME_SPAN_GAP frame ' + next + ' missing before ' + row.frame);
      next++;
    }
    return rows;
  };
}

// Every record of a peer after `before`, collected over all calls.
function framesAfter(peer, before) {
  const read = recordsAfter(peer, before);
  const rows = [];
  return () => {
    for (const row of read()) rows.push(row);
    return [...rows];
  };
}

// A receipt belongs to a submitted request only when its kind matches, it is not a replay and its sequence follows
// the one observed before submission. When the driver knows the sequence the game allocated to the request (only a
// survivors-action request's input ack names it), only that exact sequence is the receipt. The workspace submits its own
// window, page and close requests, and their receipts can replace the requested one within a single poll (F13: place
// Applied for 45 ms, then workspace Ready), so every frame written since submission is read, without gaps, not only
// the latest. Other receipts seen while waiting, before the accepted one or replacing it, are recorded in the case
// evidence and never accepted.
// `frames` may be a framesAfter(peer, before) reader the caller has already been polling while it gave the input.
function receipt(state, peer, kind, before, label, options = {}) {
  const {ms = 15_000, submitted = null, frames = framesAfter(peer, before)} = options;
  const interleaved = state.interleaved ??= [];
  return wait(state, () => {
    const seen = receiptsAfter(frames(), before);
    const index = seen.findIndex(({entry}) => matches(entry, kind, submitted));
    for (const [position, {row, entry}] of seen.entries()) {
      if (position === index || interleaved.some(noted => noted.role === peer.role && sameReceipt(noted, entry)))
        continue;
      interleaved.push({case: state.case, role: peer.role, awaiting: kind, submitted,
        relation: index < 0 || position < index ? 'before' : 'after', frame: row.frame, ...entry});
    }
    if (index < 0) return null;
    const row = {...seen[index].row, runAction: seen[index].entry};
    assert.equal(row.pid, peer.pid, label);
    assert.equal(row.nonce, state.nonce, label);
    assert.equal(row.provenance, 'read-only-state-observation');
    return row;
  }, label, ms);
}

const matches = (entry, kind, submitted) => entry.kind === kind && entry.replayed === false
  && (submitted === null || entry.sequence === submitted);
const sameReceipt = (a, b) => a.sequence === b.sequence && a.kind === b.kind && a.status === b.status
  && a.replayed === b.replayed;

// Each distinct receipt committed after `before` (a frame record), in order, with the first frame that showed it.
function receiptsAfter(rows, before) {
  const after = {frame: before?.frame ?? 0,
    sequence: Math.max(0, ...[before?.runAction, ...before?.runActions ?? []].map(entry => entry?.sequence ?? 0))};
  const seen = [];
  for (const row of rows) {
    if (row.frame <= after.frame || !row.survivors?.World) continue;
    // Several requests can finish between two frames; `runAction` is only the newest of the last `runActions`.
    for (const entry of row.runActions ?? [row.runAction]) {
      if (entry?.sequence > after.sequence && !seen.some(noted => sameReceipt(noted.entry, entry))) seen.push({row, entry});
    }
  }
  return seen;
}

async function action(state, peer, kind, request, expected) {
  const before = current(peer);
  const submitted = await inject(state, peer, {action: 'survivors-action', kind, request});
  assert(Number.isSafeInteger(submitted) && submitted > (before.runAction?.sequence ?? 0),
    kind + ' input ack names the submitted sequence: ' + submitted);
  const result = await receipt(state, peer, kind, before, kind + ' receipt', {submitted});
  if (expected) assert.equal(result.runAction.status, expected, kind);
  return result;
}

// A pointer at the left or right border of the view, where the survivor looks when it walks with A or D.
const sides = {[key.left]: {x: 0, y: 360}, [key.right]: {x: 1279, y: 360}};
const look = (state, peer, code) => inject(state, peer, {action: 'point-world', ...sides[code]});

async function move(state, peer, code, predicate, label) {
  await look(state, peer, code);
  await hold(state, peer, code, true);
  let reached;
  try { reached = await observe(state, peer, predicate, label); }
  finally { await hold(state, peer, code, false); }
  // The stop is a request of its own, and a request given in the same frame would lose its receipt to it.
  await observe(state, peer, row => row.direction === 0, label + ' stopped');
  return reached;
}

// Every sound the characters started between consecutive frame rows, as cue:actor. The game counts the starts and keeps
// the names of the newest ones; entering a run counts from zero again.
function soundsStarted(rows) {
  const heard = [];
  let started = rows[0]?.sounds?.Started ?? 0;
  for (const {sounds} of rows.slice(1)) {
    if (!sounds) continue;
    const fresh = sounds.Started < started ? sounds.Started : sounds.Started - started;
    if (fresh > 0) heard.push(...sounds.Played.slice(-fresh));
    started = sounds.Started;
  }
  return heard;
}

// Waits until the character started a sound of every given kind after a row.
function hear(state, peer, before, source, cues, label) {
  const frames = framesAfter(peer, before);
  return observe(state, peer, () => {
    const heard = soundsStarted([before, ...frames()]);
    return cues.every(cue => heard.some(name => name.endsWith(':' + source) && cue.test(name.split(':')[0])));
  }, label);
}

// The fixture holds its bow in the left hand, whose button is the right mouse button.
const BowButton = 'right';

async function shot(state, peer) {
  for (const pressed of [true, false])
    await inject(state, peer, {action: 'click-world', x: 760, y: 454, pressed, button: BowButton});
}

async function world(state) {
  const {peer, first} = await enter(state, 'solo', 'field');
  const initial = first.survivors.World;
  const hostile = initial.Actors.filter(entry => entry.Hostile);
  assert.equal(hostile.length, 3);
  assert.equal(hostile[0].X, hostile[1].X);
  assert.notEqual(hostile[0].Id, hostile[1].Id);
  assert.deepEqual(initial.Defenses.map(row => [row.Id, row.Living]),
    [['fixture.living-wall', true], ['fixture.broken-wall', false]]);
  await hold(state, peer, key.right, true);
  let walked, walking, sprinted, sprint;
  try {
    const walkStart = await observe(state, peer, row => actor(row)?.Movement === 'walk', 'walk starts');
    walked = await observe(state, peer, row => !!(walking = motionInterval(walkStart, row, 'walk')),
      'committed walking interval');
    assert.equal(actor(walked).Facing, 1, 'without a pointer the survivor faces its travel');
    await hear(state, peer, first, first.survivors.control, [/^step\.\w+\.walk$/], 'a walking step sounds');
    await hold(state, peer, key.shift, true);
    const sprintStart = await observe(state, peer, row => actor(row)?.Movement === 'faster', 'sprint starts');
    sprinted = await observe(state, peer, row => {
      sprint = motionInterval(sprintStart, row, 'faster');
      return sprint?.speed > walking.speed && sprint.spent > 0;
    }, 'committed sprint displacement and stamina');
    await hear(state, peer, walked, first.survivors.control, [/^step\.\w+\.run$/], 'a running step sounds');
  } finally {
    await hold(state, peer, key.right, false);
    await hold(state, peer, key.shift, false);
  }
  const retreat = await backward(state, peer, walking);
  await tap(state, peer, key.jump);
  const jumped = await observe(state, peer, row => actor(row)?.Y > initial.Ground, 'native air pose');
  assert.equal(actor(jumped).Movement, 'jump');
  const danger = await observe(state, peer, ({sounds}) => sounds.Piece === 'music.tension'
    && sounds.Music['music.tension'] > 0, 'the tense music plays near a hostile');
  assert.deepEqual(jumped.survivors.World.Actors.filter(entry => entry.Hostile).map(({Id, X}) => [Id, X]),
    hostile.map(({Id, X}) => [Id, X]));
  return evidence(state, 'survivors.headless.world', [peer], {first, walked, walking, sprinted, sprint, retreat,
    jumped, danger: danger.sounds});
}

// The pointer rests on the left, so D walks backward and keeps the look. Shift then turns the body into the run.
async function backward(state, peer, walking) {
  await look(state, peer, key.left);
  await hold(state, peer, key.right, true);
  try {
    const started = await observe(state, peer, row => actor(row)?.Movement === 'back', 'backward walk starts');
    let back;
    const walked = await observe(state, peer, row => (back = motionInterval(started, row, 'back'))?.elapsed >= 200,
      'committed backward interval');
    checkBackward(walking, back);
    assert.deepEqual([started, walked].map(row => actor(row).Facing), [-1, -1], 'the look stays at the pointer');
    await hear(state, peer, started, started.survivors.control, [/^step\.\w+\.back$/], 'a backward step sounds');
    await hold(state, peer, key.shift, true);
    const turned = await observe(state, peer, row => actor(row)?.Movement === 'faster', 'sprint away from the pointer');
    assert.equal(actor(turned).Facing, 1, 'the run turns the body into its direction');
    return {started, walked, back, turned};
  } finally {
    await hold(state, peer, key.right, false);
    await hold(state, peer, key.shift, false);
  }
}

// The run configuration of the game this driver belongs to.
const runConfig = () => JSON.parse(fs.readFileSync(path.join(__dirname, '../../game/content/config/run.json'), 'utf8'));

async function start(state) {
  const {peer, first} = await enter(state, 'solo');
  const config = runConfig();
  assert.equal(first.survivors.World.Actors.length, config.startingSurvivors);
  assert(first.survivors.World.Actors.every(entry => !entry.Hostile));
  assert.equal(first.survivors.World.Actors.filter(entry => entry.BindingId).length, 1);
  assert.deepEqual(own(first).Rows.map(entry => entry.DefinitionId).sort(), [...config.startingOutfit].sort());
  const calm = await observe(state, peer, ({sounds}) => sounds.Piece === 'music.day' && sounds.Music['music.day'] > 0
    && sounds.Ambience['ambience.day'] > 0, 'the day music and the outdoor sounds play in a calm camp');
  await move(state, peer, key.right, row => nearby(row).some(target => target.Id === stash.TargetId),
    'normal stash reaches current actor');
  await action(state, peer, 'select', stash);
  const firstPage = await observe(state, peer, row => external(row)?.Header.Page === 1, 'normal stash page one');
  const pages = [external(firstPage)];
  for (let page = 2; page <= pages[0].Header.PageCount; page++) {
    await action(state, peer, 'browse', {Token: pages.at(-1).Token, Page: page});
    pages.push(external(await observe(state, peer, row => external(row)?.Header.Page === page, 'normal stash page ' + page)));
  }
  const stored = pages.flatMap(page => page.Rows);
  assert.equal(new Set(stored.map(entry => entry.Id)).size, stored.length);
  assert.equal(stored.length, config.initialStash.reduce((total, stack) => total + stack.stacks, 0));
  for (const stack of config.initialStash) {
    const stacks = stored.filter(entry => entry.DefinitionId === stack.item);
    assert.equal(stacks.length, stack.stacks, stack.item);
    assert(stacks.every(entry => entry.Quantity === stack.stackQuantity), stack.item);
  }
  return evidence(state, 'survivors.headless.start', [peer], {first, calm: calm.sounds, pages});
}

async function inventory(state) {
  const {peer, first} = await enter(state, 'solo', 'field');
  await tap(state, peer, key.inventory);
  const shown = await observe(state, peer, row => row.inventoryOpen && row.inventorySlots === 12, 'native equip view');
  const survivor = first.survivors.control;
  await hear(state, peer, first, survivor, [/^bag\.open$/], 'the worn bag sounds when it opens');
  const browsing = await jumpWhileBrowsing(state, peer);
  const bag = item(shown, 'own', 'IT-23');
  assert(bag?.StorageWidth > 0);
  const windows = own => inject(state, peer, {action: 'survivors-workspace', own, external: []});
  const clicks = await openByDoubleClick(state, peer, bag);
  const byButton = await openByButton(state, peer, bag);
  await windows([bag.Id]);
  const carried = await observe(state, peer, row => item(row, 'own.1', 'IT-22'), 'carried bag contents');
  const pouch = item(carried, 'own.1', 'IT-22');
  await windows([bag.Id, pouch.Id]);
  const nesting = await observe(state, peer, row => item(row, 'own.2', 'IT-08'), 'actual nested berries');
  const berries = item(nesting, 'own.2', 'IT-08');
  const assigned = await action(state, peer, 'assign', {Item: reference(berries), Slot: 1}, 'Applied');
  assert.equal(own(assigned).Header.Quick[0].ItemId, berries.Id);
  // Collected from the assignment on, so the food receipt is judged over every frame since it.
  const sinceAssigned = framesAfter(peer, assigned);
  await tap(state, peer, key.inventory);
  await observe(state, peer, row => sinceAssigned().length > 0 && !row.inventoryOpen, 'inventory closed');
  await tap(state, peer, key.food1);
  const consumed = await receipt(state, peer, 'food', assigned, 'native quick food receipt', {frames: sinceAssigned});
  assert.equal(consumed.runAction.status, 'Consumed');
  await hear(state, peer, assigned, survivor, [/^bag\.close$/, /^eat\.bite$/], 'closing the bag and eating sound');
  await tap(state, peer, key.food1);
  const cooldown = await receipt(state, peer, 'food', consumed, 'native cooldown receipt');
  assert.match(cooldown.runAction.status, /cooldown/i);
  await windows([bag.Id, pouch.Id]);
  const changed = await observe(state, peer, row => item(row, 'own.2', 'IT-08')?.Quantity === berries.Quantity - 1,
    'one real berry spent');
  const stale = await action(state, peer, 'assign', {Item: reference(berries), Slot: 2}, 'StaleItem');
  assert(!own(stale).Header.Quick.some(entry => entry.Slot === 2));
  return evidence(state, 'survivors.headless.inventory', [peer], {first, shown, browsing, clicks, byButton, carried, nesting,
    assigned, consumed, cooldown, changed, stale});
}

// One click on the worn backpack does nothing, and neither does a double click whose first half was elsewhere; a double
// click on it opens its window, whose contents the game then asks for first. The inventory key closes only that window.
// The points are the middle of the backpack slot and of the survivor in a view 1280 wide.
async function openByDoubleClick(state, peer, bag) {
  const press = async (point, twice) => {
    for (const pressed of [true, false])
      await inject(state, peer, {action: 'click-world', ...point, pressed, double: twice && pressed});
  };
  const isOpen = row => row.survivors.Views['own.1']?.Header.ContainerId === bag.Id;
  const click = async (twice, action, label) => {
    const before = current(peer).survivors.ItemPress?.Sequence ?? 0;
    await press({x: 336, y: 264}, twice);
    return observe(state, peer, row => row.survivors.ItemClick?.Sequence > before
      && row.survivors.ItemClick.Item === bag.Id && row.survivors.ItemClick.Action === action
      && isOpen(row) === (action === 'open'), label);
  };
  const single = await click(false, 'none', 'a single click on the backpack does nothing');
  await press({x: 210, y: 300}, false);
  const stray = await click(true, 'none', 'the first half of a double click must be on the backpack too');
  await click(false, 'none', 'the first half of a double click does nothing');
  const double = await click(true, 'open', 'a double click on the backpack opens it');
  await tap(state, peer, key.inventory);
  const closed = await observe(state, peer, row => row.inventoryOpen && !isOpen(row), 'the backpack window closed');
  return {single, stray, double, closed};
}

// The button of the HUD opens the inventory over the world. The second press of a double click on it lies on whatever
// stands there now, so it reaches no item. The next click does.
async function openByButton(state, peer, bag) {
  await tap(state, peer, key.inventory);
  await observe(state, peer, row => !row.inventoryOpen, 'the inventory closed before the button');
  const press = async (action, place, twice = false) => {
    for (const pressed of [true, false]) {
      await inject(state, peer, {action, ...place, pressed, double: twice && pressed});
    }
  };
  const backpack = {x: 336, y: 264};
  await press('click-control', {control: 'RunHud/Actions/OpenInventory'});
  const opened = await observe(state, peer, row => row.inventoryOpen && item(row, 'own', 'IT-23')?.Id === bag.Id,
    'the button opens the inventory');
  const before = opened.survivors.ItemPress?.Sequence ?? 0;
  await press('click-world', backpack, true);
  const {frame} = current(peer);
  const still = await observe(state, peer, row => row.frame > frame + 5, 'frames after the second press');
  assert.deepEqual([still.inventoryOpen, still.survivors.ItemPress?.Sequence ?? 0], [true, before],
    'the second press of a double click on the button reached the backpack');
  await press('click-world', backpack);
  const single = await observe(state, peer, row => row.survivors.ItemPress?.Sequence > before
    && row.survivors.ItemPress.Item === bag.Id, 'the next click reaches the backpack');
  return {opened, still, single};
}

// The workspace captures the jump key (D-08, D-37): every committed frame after a Space tap keeps it open and grounded.
async function jumpWhileBrowsing(state, peer) {
  const before = lines(path.join(peer.directory, 'frames.ndjson')).filter(row => row.survivors?.World).at(-1);
  assert.equal(before.inventoryOpen, true, 'JUMP_KEY_BASELINE');
  // Read at every poll, so the judged span holds every committed frame from Space to the later frame, or fails.
  const frames = framesAfter(peer, before);
  await tap(state, peer, key.jump);
  const later = await observe(state, peer, row => frames().length > 0 && row.frame > before.frame
    && row.survivors.World.Elapsed >= before.survivors.World.Elapsed + 250, 'committed frames after Space while browsing');
  const span = frames().filter(row => row.frame <= later.frame && row.survivors?.World);
  assert(span.length > 1, 'JUMP_KEY_SPAN');
  for (const row of span) {
    assert.equal(row.inventoryOpen, true, 'JUMP_KEY_CLOSED_INVENTORY');
    assert.equal(actor(row).Y, row.survivors.World.Ground, 'JUMP_KEY_LEFT_GROUND');
    assert.notEqual(actor(row).Movement, 'jump', 'JUMP_KEY_STARTED_JUMP');
  }
  return later;
}

async function combat(state) {
  const {peer, first} = await enter(state, 'solo', 'bow');
  assert.equal(item(first, 'own', 'IT-02')?.Quantity, 1);
  assert.equal(actor(first).ArrowReady, true);
  await shot(state, peer);
  const fired = await observe(state, peer, row => !actor(row).ArrowReady && !item(row, 'own', 'IT-02'), 'actual arrow spent');
  assert(item(fired, 'own', 'IT-07').Condition < item(first, 'own', 'IT-07').Condition, 'actual bow wear');
  // Collected from the spent arrow on, through the cooldown, so the empty-ammo receipt is judged over every frame.
  const sinceFired = framesAfter(peer, fired);
  await observe(state, peer, row => sinceFired().length > 0 && actor(row)?.StrikeAt === null, 'bow cooldown ended');
  await shot(state, peer);
  const empty = await receipt(state, peer, 'attack', fired, 'empty ammo receipt', {frames: sinceFired});
  assert.equal(empty.runAction.status, 'EmptyAmmo');
  assert.equal(item(empty, 'own', 'IT-07').Condition, item(fired, 'own', 'IT-07').Condition);
  await inject(state, peer, {action: 'fixture-attack', Target: 'fixture.bow'});
  await inject(state, peer, {action: 'fixture-step', Elapsed: 500});
  const wall = await observe(state, peer, row => row.survivors.World.Defenses.find(entry => entry.Id === 'fixture.living-wall')
    ?.Living === false, 'actual hostile projectile destroyed living defense');
  return evidence(state, 'survivors.headless.combat', [peer], {first, fired, empty, wall});
}

// The pointer rests far to the left at the release height of 1.6 u, so each arrow leaves level over free ground.
const level = {x: 0, y: 560};
const button = (state, peer, pressed) => inject(state, peer, {action: 'click-world', ...level, pressed,
  button: BowButton});
const drawing = row => Number.isFinite(actor(row)?.DrawAt);

async function bowDraw(state) {
  const {peer, first} = await enter(state, 'solo', 'bow');
  const rules = JSON.parse(fs.readFileSync(path.join(state.root, 'src/godot-game/game/content/config/combat.json')));
  const lowered = await letDown(state, peer);
  const quick = await launchArrow(state, peer, rules, false);
  await observe(state, peer, row => actor(row)?.StrikeAt === null, 'bow cooldown ended');
  const refilled = await refill(state, peer);
  const held = await launchArrow(state, peer, rules, true);
  assert.equal(held.share, 1, 'the held draw has the full speed');
  assert(quick.speed < held.speed * 0.95 && quick.distance < held.distance * 0.95,
    'a held draw shoots faster and farther: ' + JSON.stringify([quick, held].map(shot => [shot.speed, shot.distance])));
  return evidence(state, 'survivors.headless.bow-draw', [peer], {first, lowered, quick, refilled, held});
}

// A window that opens over a drawn bow takes the input: the string goes down and the arrow stays in the hand.
async function letDown(state, peer) {
  const before = current(peer);
  await button(state, peer, true);
  // Long enough for the creak of the string to be heard, so that letting it down sounds as well.
  const drawn = await observe(state, peer, row => drawing(row)
    && row.survivors.World.Elapsed >= actor(row).DrawAt + 200, 'the held button draws the bow');
  assert.equal(actor(drawn).Facing, -1, 'the draw turns the survivor to the aim');
  await tap(state, peer, key.escape);
  const opened = await observe(state, peer, row => row.runMenu?.Open && !drawing(row), 'the menu lets the string down');
  await button(state, peer, false);
  await tap(state, peer, key.escape);
  const closed = await observe(state, peer, row => row.runMenu?.Open === false
    && row.survivors.World.Elapsed > opened.survivors.World.Elapsed + 100, 'the released button shoots nothing');
  for (const row of [opened, closed]) {
    assert(!drawing(row) && actor(row).StrikeAt === null && actor(row).ArrowReady, 'no shot without a release');
    assert.equal(item(row, 'own', 'IT-02')?.Quantity, 1, 'the arrow stays in the hand');
    assert.deepEqual(row.survivors.World.Arrows, []);
  }
  await hear(state, peer, before, drawn.survivors.control, [/^bow\.draw$/, /^bow\.letdown$/],
    'the draw and the let-down sound');
  return {drawn, opened, closed};
}

// Shoots once, after a full draw or a quick click, and follows the arrow into the ground.
async function launchArrow(state, peer, rules, full) {
  const {duration, minimum, speed, gravity} = bowRules(rules);
  const before = current(peer);
  const elapsed = row => row.survivors.World.Elapsed;
  await button(state, peer, true);
  const drawn = full && await observe(state, peer, row => drawing(row) && elapsed(row) >= actor(row).DrawUntil,
    'the full draw');
  const frames = framesAfter(peer, before);
  await button(state, peer, false);
  const landed = await observe(state, peer, row => frames().length > 0 && row.survivors.World.Impacts
    .some(entry => entry.Kind === 'Terrain' && entry.At > elapsed(before)), 'the arrow stops in the ground');
  const mark = landed.survivors.World.Impacts.at(-1);
  const flight = frames().filter(row => row.survivors?.World?.Arrows.some(entry => entry.Id === mark.Id));
  assert(flight.length > 1, 'the flight has committed frames');
  const arrows = flight.map(row => ({at: elapsed(row),
    ...row.survivors.World.Arrows.find(entry => entry.Id === mark.Id)}));
  const [start, end] = [arrows[0], arrows.at(-1)];
  const fall = (end.VelocityY - start.VelocityY) / (end.at - start.at) * 1000;
  assert(Math.abs(fall + gravity) < 0.1, 'the arrow falls at ' + fall + ' u/s2');
  assert(arrows.every(entry => entry.VelocityX === start.VelocityX), 'the arrow keeps its speed along the ground');
  const struck = actor(flight[0]).StrikeAt;
  // A quick click can be over before a frame shows its draw, so its draw is only known to start after the press.
  const longest = Math.min(1, minimum + (1 - minimum) * (struck - (drawn ? actor(drawn).DrawAt : elapsed(before)))
    / duration);
  const share = Math.round(-start.VelocityX / speed * 1000) / 1000;
  assert(share >= minimum && share <= longest + 0.001, 'launch speed ' + share + ' of at most ' + longest);
  await hear(state, peer, before, landed.survivors.control, [full ? /^bow\.release\.full$/ : /^bow\.release\./],
    'the shot sounds');
  await hear(state, peer, before, 'arrow-' + mark.Id, [/^arrow\.hit\.ground$/], 'the arrow sounds in the ground');
  return {drawn, landed, struck, share, longest, fall, speed: -start.VelocityX, distance: start.X - mark.X, arrows};
}

function bowRules(rules) {
  const arrow = rules.projectiles.find(entry => entry.projectileId === 'arrow');
  return {duration: rules.bowDraw.fullDrawSeconds * 1000, minimum: rules.bowDraw.minimumSpeedFraction,
    speed: arrow.speedUnitsPerSecond, gravity: arrow.gravityUnitsPerSecondSquared};
}

// Puts the arrows of the worn backpack into the empty hand.
async function refill(state, peer) {
  const bag = item(current(peer), 'own', 'IT-23');
  await inject(state, peer, {action: 'survivors-workspace', own: [bag.Id], external: []});
  const open = await observe(state, peer, row => item(row, 'own.1', 'IT-02'), 'arrows in the backpack');
  await action(state, peer, 'place', {Item: reference(item(open, 'own.1', 'IT-02')), Token: null, Container: null,
    Amount: null, Destination: {Kind: 'equipment', TargetId: open.survivors.control, Slot: 'right-hand', GridId: null,
      X: null, Y: null, Rotated: null}}, 'Applied');
  return observe(state, peer, row => actor(row)?.ArrowReady, 'arrows in the hand');
}

async function lifecycle(state) {
  const {peer, first} = await enter(state, 'solo', 'life');
  await inject(state, peer, {action: 'fixture-attack', Target: 'fixture.melee-a'});
  const dead = await observe(state, peer, row => row.spectator?.Visible && row.survivors.deathEpoch > 0, 'committed lethal transition');
  assert.equal(dead.hud, null);
  const killing = dead.survivors.World.Corpses.find(body => body.SurvivorId === first.survivors.control)?.Id;
  await hear(state, peer, first, 'fixture.melee-a', [/^swing\./], 'the strike of the attacker sounds');
  await hear(state, peer, first, killing, [/^hit\./, /^death\.fall$/], 'the hit and the fall sound');
  assert(!own(dead), 'dead control cannot read private carried views');
  const corpse = dead.survivors.World.Corpses.find(body => body.SurvivorId === first.survivors.control);
  assert(corpse?.Equipment.some(entry => entry.DefinitionId === 'IT-23'));
  assert.equal(dead.spectator.CanRespawn, false);
  const ready = await observe(state, peer, row => row.spectator?.CanRespawn, 'one second host-time gate');
  await activate(state, peer, 'SpectatorCard/Respawn');
  const successor = await observe(state, peer, row => row.survivors.epoch > 0 && row.survivors.control !== first.survivors.control,
    'explicit respawn assigned a different real survivor');
  assert.equal(successor.bindingId, first.bindingId);
  assert.equal(successor.playerId, first.playerId);
  assert.deepEqual(own(successor).Rows.map(entry => entry.DefinitionId).sort(), ['IT-11', 'IT-12', 'IT-17']);
  await inject(state, peer, {action: 'fixture-step', Elapsed: 180000});
  const cleanup = await observe(state, peer, row => !row.survivors.World.Loot.some(entry => entry.Id === 'fixture.empty'),
    'empty loot expiry');
  assert(cleanup.survivors.World.Loot.some(entry => entry.Id === 'fixture.supplies'));
  assert(cleanup.survivors.World.Corpses.some(entry => entry.Id === corpse.Id));
  return evidence(state, 'survivors.headless.lifecycle', [peer], {first, dead, ready, successor, cleanup});
}

// The public World a role receives, with the Health of each camp site and of each known portal left out: every peer sees
// both, so that one member is public. Every other member of these rows and every other World collection is still scanned
// for the private field names.
function publicWorld(row) {
  const world = {...row.survivors.World};
  for (const name of ['Sites', 'Portals']) {
    if (Array.isArray(world[name])) world[name] = world[name].map(({Health, ...entry}) => entry);
  }
  return world;
}

// Every role's own view: four headless roles, or a rendered host and guest on the development PC (06-CONTEXT D-49).
// `people` counts the survivors of a camp that does not begin with the starting survivors. Some of them can be inside a
// building without a body, so there the People rows count.
function privacy(agreement, peers, people = null) {
  const count = peers.length;
  assert(count >= 2 && agreement.length === count, 'one agreement row per role');
  assert.equal(new Set(peers.map(peer => peer.pid)).size, count);
  assert.equal(new Set(agreement.map(row => row.bindingId)).size, count);
  assert.equal(new Set(agreement.map(row => row.survivors.control)).size, count);
  assert.equal(new Set(agreement.map(row => row.snapshot.SessionId)).size, 1);
  const {Actors, People} = agreement[0].survivors.World;
  if (people === null) {
    assert.equal(Actors.filter(entry => !entry.Hostile).length, runConfig().startingSurvivors,
      'the players are among the starting survivors');
  } else assert.equal(People.length, people, 'the players are among the people of the camp');
  const personal = [];
  for (const row of agreement) {
    assert.equal(row.snapshot.Participants.length, count);
    assert(row.snapshot.Participants.every(entry => entry.Ready));
    assert.deepEqual(peers.map(peer => row.snapshot.Participants.find(entry => entry.Actor.PlayerId === peer.profile)
      ?.Label), peers.map(peer => profileNames[peer.role]), 'each player publishes its own distinct profile name');
    assert.equal(own(row).Header.SurvivorId, row.survivors.control);
    assert(own(row).Rows.length >= 3 && own(row).Rows.every(entry => entry.Location.TargetId === row.survivors.control));
    personal.push(...own(row).Rows.map(entry => entry.Id));
    assert(!/"(?:Stamp|Quantity|ItemId|RootTime|Quick|Health|Stamina)"/.test(JSON.stringify(publicWorld(row))),
      'private fields absent from public publication');
  }
  assert.equal(new Set(personal).size, personal.length, 'recipient inventory instances are disjoint');
}

async function lanPrivacy(state) {
  const {peer: host} = await enter(state, 'host', 'wire');
  const peers = [host];
  for (let index = 1; index <= 3; index++) peers.push(await join(state, 'guest-' + index));
  const agreement = await wait(state, () => {
    const latest = peers.map(current);
    return latest.every(row => row?.survivors?.World?.Loot.filter(entry =>
      entry.Id.startsWith('fixture.wire-persistent-loot-')).length === 420 && own(row)?.Rows.length
      && row.snapshot?.Participants.length === 4 && row.snapshot.Participants.every(entry => entry.Ready)) && latest;
  }, 'four real recipient publications');
  privacy(agreement, peers);
  const watcher = peers[3];
  const before = agreement[3], ownRevision = own(before).Revision;
  const reachable = row => nearby(row).some(entry => entry.Kind === 'Stash' && entry.Id === stash.TargetId);
  assert(reachable(before));
  const apart = await move(state, watcher, key.left, row => nearby(row).length === 0 && actor(row).X < actor(before).X,
    'passive stash disappears on moving out of range');
  const back = await move(state, watcher, key.right, row => reachable(row) && actor(row).X > actor(apart).X,
    'passive stash appears on moving into range');
  assert([apart, back].every(row => own(row).Revision === ownRevision && !external(row)),
    'unrelated owned item rows were not republished and no target was opened');
  assert(apart.survivors.World.Elapsed > before.survivors.World.Elapsed && back.survivors.World.Elapsed > apart.survivors.World.Elapsed);
  assert(Buffer.byteLength(JSON.stringify(back.survivors.World)) > 32768, 'real public state exceeds a single packet');
  assert(Math.abs(back.snapshot.Participants.find(row => row.BindingId === back.bindingId).Actor.PositionSubunits
    - (actor(back).X - back.survivors.World.OriginX)) <= 0.5, 'current roster position travels with its world');
  const atMain = await observe(state, watcher, row => row.campWindow?.AtMainBuilding === true,
    'camp scope reports the main building in reach');
  const others = await peopleAndItems(state, watcher);
  await useTarget(state, watcher, 'Camp', 'main');
  const camp = await observe(state, watcher, row => row.campWindow?.Open && row.campWindow.Tab === 'Stash'
    && row.inventoryOpen && external(row)?.Header.TargetId === stash.TargetId && settledNearbyWorkspace(row),
  'E at the main building opens the camp window on Stash with the stash selected');
  await activate(state, watcher, 'InventoryWorkspace/InventoryPanels/CampTab_People');
  const people = await observe(state, watcher, row => row.campWindow?.Open && row.campWindow.Tab === 'People'
    && !row.inventoryOpen && !external(row), 'leaving Stash closes the workspace and its stash selection');
  await activate(state, watcher, 'CampWindow/CampPanels/CampTab_Stash');
  const selector = await observe(state, watcher, row => row.campWindow?.Open && row.campWindow.Tab === 'Stash'
    && external(row)?.Header.TargetId === stash.TargetId && settledNearbyWorkspace(row),
  'returning to Stash preselects the stash');
  await activate(state, watcher, 'InventoryWorkspace/InventoryPanels/NearbyTarget');
  await activate(state, watcher, 'InventoryWorkspace/InventoryPanels/NextNearbyPage');
  const next = await observe(state, watcher, row => row.survivors.Views.nearby?.Header.Page === 2
    && nearby(row).length > 0 && !reachable(row), 'native next page keeps the bounded authorized target list');
  assert.equal(own(next).Revision, own(selector).Revision, 'paging never replaces its unrelated inventory rows');
  assert.deepEqual(own(next).Rows, own(selector).Rows);
  const secondPageTarget = next.survivors.Views.nearby.Rows[0];
  const node = 'NearbyChoice_Pile_' + Buffer.from(secondPageTarget.Id).toString('hex').toUpperCase();
  await activate(state, watcher, 'InventoryWorkspace/InventoryPanels/NearbyChoices/Rows/' + node);
  const pile = await observe(state, watcher, row => external(row)?.Header.TargetId === secondPageTarget.Id,
    'new page offers actual authorized loot');
  await activate(state, watcher, 'InventoryWorkspace/InventoryPanels/NearbyTarget');
  await activate(state, watcher, 'InventoryWorkspace/InventoryPanels/PreviousNearbyPage');
  const returned = await observe(state, watcher, row => row.survivors.Views.nearby?.Header.Page === 1
    && reachable(row) && external(row)?.Token === external(pile).Token,
  'return to the reachable stash page preserves the previously selected loot authorization');
  const dense = await checkLooseItems(state, watcher, peers);
  await activate(state, watcher, 'InventoryWorkspace/InventoryPanels/NearbyTarget');
  await activate(state, watcher, 'InventoryWorkspace/InventoryPanels/NearbyChoices/Rows/NearbyChoice_Stash');
  const selected = await observe(state, watcher, row => external(row)?.Header.TargetId === stash.TargetId
    && row.nearby?.kind === 'Stash', 'actual native choice authorizes the approached stash');
  await tap(state, watcher, key.inventory);
  const closedCamp = await observe(state, watcher, row => !row.inventoryOpen && !external(row)
    && !row.campWindow?.Open, 'I closes the camp window and its stash selection');
  const guests = peers.slice(1, 3);
  for (const peer of guests) {
    await action(state, peer, 'select', stash, 'Ready');
    const open = await observe(state, peer, row => item(row, 'external', 'IT-23'), 'currently visible backpack');
    const bag = item(open, 'external', 'IT-23');
    await action(state, peer, 'place', {Item: reference(bag), Token: external(open).Token, Container: null,
      Amount: null, Destination: {Kind: 'equipment', TargetId: open.survivors.control, Slot: 'backpack',
        GridId: null, X: null, Y: null, Rotated: null}}, 'Applied');
    await observe(state, peer, row => item(row, 'own', 'IT-23')?.Id === bag.Id, 'guest equipped its own bag');
  }
  const views = await Promise.all(guests.map(peer => observe(state, peer, row => external(row)?.Header.Page === 1,
    'current guest stash view')));
  const contested = item(views[0], 'external', 'IT-01');
  assert(contested && external(views[1]).Rows.some(row => row.Id === contested.Id && row.Stamp === contested.Stamp));
  const receipts = await Promise.all(guests.map((peer, index) => action(state, peer, 'quick',
    {Item: reference(contested), Token: external(views[index]).Token, Deposit: false})));
  assert.deepEqual(receipts.map(row => row.runAction.status).sort(), ['AccessLost', 'Applied']);
  const corrected = await Promise.all(guests.map((peer, index) => {
    const storage = own(receipts[index]).Rows.filter(entry => entry.StorageWidth > 0).map(entry => entry.Id);
    return inject(state, peer, {action: 'survivors-workspace', own: storage, external: []})
      .then(() => observe(state, peer, row => storage.every(id => Object.entries(row.survivors.Views)
        .some(([scope, view]) => scope.startsWith('own.') && view.Header.ContainerId === id)) && external(row)?.Rows
        .every(entry => entry.Id !== contested.Id), 'corrected stash and own bag'));
  }));
  for (const [index, row] of corrected.entries()) {
    const claimed = Object.entries(row.survivors.Views).filter(([scope]) => scope.startsWith('own.'))
      .flatMap(([, view]) => view.Rows).find(entry => entry.Id === contested.Id);
    if (receipts[index].runAction.status === 'Applied') assert.equal(claimed?.Id, contested.Id);
    else assert.equal(claimed, undefined);
  }
  const guest = guests[0];
  await move(state, guest, key.left, row => !nearby(row).some(entry => entry.Id === stash.TargetId),
    'guest leaves interaction reach');
  const revoked = await observe(state, guest, row => !external(row), 'stale external scope revoked');
  const stopped = await observe(state, host, row => row.lastAcceptedIntent?.BindingId === revoked.bindingId
    && row.lastAcceptedIntent.Direction === 0, 'the host accepted the ordinary movement release');
  await observe(state, guest, row => row.runAction?.sequence >= stopped.lastAcceptedIntent.Sequence,
    'settle the movement receipt before submitting the remote selection');
  const remote = await action(state, guest, 'select', stash, 'AccessLost');
  assert(!external(remote), 'remote stash reveals no rows or token');
  return evidence(state, 'survivors.headless.lan-privacy', peers,
    {agreement, apart, back, atMain, others, camp, people, selector, next, pile, returned, dense, selected, closedCamp, views,
      receipts, corrected, revoked, remote});
}

// The row for people and items at the main building, where the stash is in reach too. It opens the list to choose from.
// The stash has no line there and is never selected, not even for one frame. Escape closes the window.
async function peopleAndItems(state, watcher) {
  const from = current(watcher);
  const rows = await useTarget(state, watcher, 'Nearby', 'nearby');
  assert.deepEqual(rows.map(row => row.Kind).filter(kind => kind !== 'Site'), ['Camp', 'Nearby'],
    'the main building is one row, and people and items are another one');
  const open = await observe(state, watcher, row => row.inventoryOpen && settledNearbyWorkspace(row),
    'the row for people and items opens the inventory');
  assert.notEqual(open.campWindow?.Open, true, 'it does not open the camp');
  const listed = nearby(open), offered = listed.filter(entry => entry.Kind !== 'Stash');
  assert.equal(offered.length, listed.length - 1, 'the host sends the stash too');
  assert.deepEqual([...new Set(offered.map(entry => entry.Kind))].sort(), ['Npc', 'Pile'], 'people and piles');
  const line = ({Kind, Id}) => 'InventoryWorkspace/InventoryPanels/NearbyChoices/Rows/NearbyChoice_' + (Kind === 'Stash'
    ? Kind : Kind + '_' + Buffer.from(Id).toString('hex').toUpperCase());
  for (const kind of ['Npc', 'Pile']) {
    await inject(state, watcher, {action: 'focus', control: line(offered.find(entry => entry.Kind === kind))});
  }
  // The game answers a request for a node only when the node is there. It looks at the request in each frame until the
  // next one takes its place, so it gets some frames for it, however slow it is.
  const asked = current(watcher).frame;
  await assert.rejects(network.input(watcher, state, Date.now() + 500, {action: 'focus', control: line({Kind: 'Stash'})}),
    /input ack/, 'the list has no line for the stash');
  await observe(state, watcher, row => row.frame > asked + 30, 'frames after the request for the line of the stash');
  assert.notEqual(Number.parseInt(fs.readFileSync(path.join(watcher.directory, 'input.ack'), 'utf8'), 10),
    watcher.sequence, 'the game found no line for the stash later either');
  await tap(state, watcher, key.escape);
  const closed = await observe(state, watcher, row => !row.inventoryOpen && row.frame > open.frame,
    'Escape closes the list with its window');
  assert.equal(closed.runMenu.Open, false, 'Escape opens no menu');
  const frames = framesAfter(watcher, from)().filter(row => row.frame <= closed.frame);
  assert(frames.length > 0 && frames.every(row => row.nearby?.kind !== 'Stash' && !row.survivors?.Views?.external),
    'no stash is selected at any moment, and nothing else');
  const chosen = frames.findLast(row => row.campaign.Targets.Open && row.survivors?.Views?.nearby);
  assert.equal(Number(/\((\d+)\)$/.exec(chosen.campaign.Targets.Rows.at(-1).Text)[1]),
    chosen.survivors.Views.nearby.Header.Count - 1, 'the number leaves out the stash');
  return {rows, offered: offered.length, frames: frames.length};
}

function settledNearbyWorkspace(row) {
  const owned = own(row);
  if (!row.inventoryOpen || !owned) return false;
  const windows = Object.entries(row.survivors.Views).filter(([scope]) => scope.startsWith('own.'));
  return owned.Rows.filter(item => item.Location.Kind === 'equipment' && item.StorageWidth > 0)
    .every(item => windows.some(([, view]) => view.Header.ContainerId === item.Id && view.Revision === owned.Revision));
}

async function checkLooseItems(state, watcher, peers) {
  const target = 'fixture.supplies';
  const path = 'InventoryWorkspace/InventoryPanels/';
  const choice = 'NearbyChoices/Rows/NearbyChoice_Pile_' + Buffer.from(target).toString('hex').toUpperCase();
  await activate(state, watcher, path + choice);
  const first = await observe(state, watcher, row => external(row)?.Header.TargetId === target
    && external(row).Header.ItemPage === 1, 'dense pile opens in the normal authorized item list');
  assert.equal(external(first).Header.ItemCount, 4098);
  assert.equal(external(first).Rows.length, 64);
  assert.equal(external(first).Rows[0].Quantity, 17);
  assert(peers.filter(peer => peer !== watcher).every(peer => !external(current(peer))),
    'no dense pile rows or token reach the other three processes');
  const bag = item(first, 'external', 'IT-23');
  assert(bag?.Id);
  const opened = await openLooseBagTree(state, watcher, path, bag);
  await activate(state, watcher, path + 'NextNearbyItemsPage');
  const second = await observe(state, watcher, row => external(row)?.Header.ItemPage === 2,
    'native next item page installs authorized original loot rows');
  for (const id of [bag.Id, opened.pouch.Id]) {
    await inject(state, watcher, {action: 'focus', control: path + 'Bag_' + id + '/MoveBag'});
  }
  assert(windowFor(second, bag.Id) && windowFor(second, opened.pouch.Id),
    'the open bag and descendant retain exact authorized scopes while their root is off-page');
  assert.equal(external(second).Token, external(first).Token);
  assert.equal(external(second).Rows.length, 64);
  assert(external(second).Rows.every((row, index, rows) => row.Id > (rows[index - 1]?.Id ?? external(first).Rows.at(-1).Id)
    && row.Location.TargetId === target && row.Quantity === 1 && row.Stamp.length === 64));
  assert.equal(own(second).Revision, own(opened.contents).Revision);
  await activate(state, watcher, path + 'PreviousNearbyItemsPage');
  const again = await observe(state, watcher, row => external(row)?.Header.ItemPage === 1,
    'native previous item page returns the same original loot');
  assert.deepEqual(external(again).Rows, external(first).Rows);
  await activate(state, watcher, path + 'NextNearbyItemsPage');
  await observe(state, watcher, row => external(row)?.Header.ItemPage === 2, 'restore off-page bag view');
  const grip = path + 'Bag_' + opened.pouch.Id + '/MoveBag';
  await inject(state, watcher, {action: 'focus', control: grip});
  const refreshed = await updateLoosePile(state, peers[0], watcher, bag.Id, opened.pouch.Id, target);
  await inject(state, watcher, {action: 'survivors-focused', control: grip});
  await action(state, watcher, 'place', {Item: reference(bag), Token: external(refreshed).Token, Container: null,
    Amount: null, Destination: {Kind: 'equipment', TargetId: first.survivors.control, Slot: 'backpack',
      GridId: null, X: null, Y: null, Rotated: null}}, 'Applied');
  const moved = await observe(state, watcher, row => item(row, 'own', 'IT-23')?.Id === bag.Id && external(row)
    && !windowFor(row, bag.Id) && !windowFor(row, opened.pouch.Id),
  'moving the off-page bag to carried equipment revokes both external windows');
  await tap(state, watcher, key.escape);
  const escaped = await observe(state, watcher, row => !row.inventoryOpen && !external(row) && !row.campWindow?.Open,
    'one Escape closes the workspace after the transferred bag and descendant have closed');
  await useTarget(state, watcher, 'Camp', 'main');
  const reopened = await observe(state, watcher, row => row.campWindow?.Open && row.campWindow.Tab === 'Stash'
    && row.inventoryOpen && external(row)?.Header.TargetId === stash.TargetId && !windowFor(row, bag.Id)
    && !windowFor(row, opened.pouch.Id) && settledNearbyWorkspace(row),
  'E reopens the camp on Stash without the transferred bag context');
  return {first, opened: opened.contents, second, again, refreshed, moved, escaped, reopened};
}

async function updateLoosePile(state, host, watcher, bagId, pouchId, target) {
  await action(state, host, 'select', {TargetKind: 'Pile', TargetId: target}, 'Ready');
  const open = await observe(state, host, row => item(row, 'external', 'IT-01'), 'host found a separate loose stack');
  await action(state, host, 'quick', {Item: reference(item(open, 'external', 'IT-01')),
    Token: external(open).Token, Deposit: false}, 'Applied');
  return observe(state, watcher, row => external(row)?.Header.ItemCount === 4097
    && windowFor(row, bagId) && windowFor(row, pouchId),
  'another controller’s ordinary withdrawal refreshes the active bag tree and page');
}

function windowFor(row, id) {
  return Object.entries(row.survivors.Views).find(([scope, view]) => scope.startsWith('external.')
    && view.Header.ContainerId === id && view.Token === external(row)?.Token)?.[1];
}

async function openLooseBagTree(state, peer, panels, bag) {
  const openBag = async control => {
    await inject(state, peer, {action: 'focus', control});
    await tap(state, peer, key.menu);
    await tap(state, peer, key.enter);
  };
  await openBag(panels + 'NearbyStorage/Rows/NearbyItem_' + bag.Id);
  const open = await observe(state, peer, row => windowFor(row, bag.Id)?.Rows.some(entry => entry.DefinitionId === 'IT-22'),
    'open the native loot bag from its committed row');
  const pouch = windowFor(open, bag.Id).Rows.find(entry => entry.DefinitionId === 'IT-22');
  await openBag(panels + 'Bag_' + bag.Id + '/BagStorage/Rows/ItemCells/Item_' + pouch.Id);
  const contents = await observe(state, peer, row => windowFor(row, pouch.Id)?.Rows.some(entry => entry.DefinitionId === 'IT-08'),
    'open the native nested pouch and observe its original berries');
  return {pouch, contents};
}

module.exports = {open, reset, close: state => close(state), endFiles, cases: tracked({
  'survivors.headless.world': world,
  'survivors.headless.start': start,
  'survivors.headless.inventory': inventory,
  'survivors.headless.combat': combat,
  'survivors.headless.lifecycle': lifecycle,
  'survivors.headless.bow-draw': bowDraw,
  ...require('./survivors-fights.cjs')({key, actor, enter, join, observe, inject, hold, tap, move, look, framesAfter,
    receipt, evidence, current, endRun, wait}),
  'survivors.headless.lan-privacy': lanPrivacy,
}), helpers: {endFiles, open, close, nativeError, ended, key, current, actor, own, nearby, external, item, wait,
  observe, activate, startRun, startGame, launch, seed, enter, join, evidence, privacy, publicWorld, inject, endRun, motionInterval, checkBackward, soundsStarted,
  useTarget, aimTarget, closeTargets,
  profileNames, runConfig, receipt, receiptsAfter, contiguous, recordsAfter, framesAfter, tracked,
  silenceExpected, silenceOver}};

