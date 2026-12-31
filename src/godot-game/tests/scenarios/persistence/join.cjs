'use strict';

// Players who come late. The first one gets the only free survivor, the next two only watch, and the first of them gets
// the survivor that becomes free. Nobody changes the camp by coming, and everybody knows the same ground.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const network = require('../../../tools/lan-checks/network.cjs');
const {entryText, watchText} = require('../../../tools/lan-checks/entry-text.cjs');
const {helpers: native} = require('../survivors-headless.cjs');
const {helpers: campaign} = require('../campaign-headless.cjs');
const {helpers: peersOf} = require('../campaign-headless-lan.cjs');
const session = require('../persistence-session.cjs');
const {readSave, writeSave, savesIn} = require('../persistence-records.cjs');
const {addresses} = require('../persistence-prohibitions.cjs');
const {pieces: {judge, first, maybeEmpty}} = require('../campaign-prohibitions.cjs');
const lan = require('../persistence-guests.cjs');

const id = 'persistence.headless.lan.join';
const allowanceMs = 70_000;
const RunName = 'Late camp';
const Living = 2;
const Dusk = 600_000;
const Dawn = 900_000;
const WalkTo = -30_000;
const PixelsPerSubunit = 16 / 1000;
const elapsedOf = row => row.survivors.World.Elapsed;

const watcher = {role: 'text', entry: 'text', shown: 'text', visible: 'flag', canRespawn: 'flag', control: 'anyText',
  camera: 'number', main: 'number'};
const waits = one => {
  if (one.entry !== 'Waiting' || one.shown !== watchText) return one.role + ' came in as ' + one.entry + ': ' + one.shown;
  if (one.control) return one.role + ' controls ' + one.control;
  if (!one.visible || one.canRespawn) return one.role + (one.visible ? ' can press Respawn' : ' does not spectate');
  return Math.abs(one.camera - one.main) > 1 ? one.role + ' looks at ' + one.camera + ' and not at the main building'
    : null;
};

// What is wrong with the notices: three players joined and the first one left, and each guest read what came after it.
function told({host, guests}) {
  const [one, ...late] = guests.map(({name}) => name);
  const wanted = [one + ' joined', ...late.map(name => name + ' joined'), one + ' left'];
  if (new Set([one, ...late]).size !== 3) return 'the names of the guests are ' + [one, ...late].join();
  if (host[0] !== wanted[0] || host.at(-1) !== wanted.at(-1) || host.toSorted().join() !== wanted.toSorted().join()) {
    return 'the host read "' + host.join('", "') + '"';
  }
  return lan.agreeOn(host, guests);
}

/**
 * Null when the late players got what is free, watched the rest of the time and changed nothing in the camp, else what
 * is wrong. `counts` are the survivors and the items of the run in the saves before and after the joins.
 */
const joinedLate = judge({
  first: {entry: 'text', shown: 'text', wanted: 'text', survivor: 'text', free: 'text'}, watchers: [watcher],
  counts: {before: {}, after: {}}, clock: ['number'],
  heir: {role: 'text', due: 'text', survivor: 'text', shown: 'text', wanted: 'text'}, still: [watcher],
  loaded: {elapsed: 'number', saved: 'number', survivors: ['text'], waiting: ['text']},
  notices: {host: ['text'], guests: [{role: 'text', name: 'text', heard: maybeEmpty('text')}]},
}, ({first: one, watchers, counts, clock, heir, still, loaded, notices}) => {
  if (one.entry !== 'Assigned' || one.shown !== one.wanted) return 'guest-1 came in as ' + one.entry + ': ' + one.shown;
  if (one.survivor !== one.free) return 'guest-1 got ' + one.survivor + ' and not ' + one.free;
  if (watchers.length !== 2) return watchers.length + ' players watch';
  const wrong = first(watchers, waits);
  if (wrong) return wrong;
  const name = [...new Set([...Object.keys(counts.before), ...Object.keys(counts.after)])].sort()
    .find(entry => counts.before[entry] !== counts.after[entry]);
  if (name) return 'the run had ' + counts.before[name] + ' of ' + name + ' and has ' + counts.after[name];
  const stood = clock.findIndex((at, index) => index > 0 && at <= clock[index - 1]);
  if (stood >= 0) return 'the clock stood in join ' + stood;
  if (heir.role !== heir.due) return heir.role + ' got the free survivor and not ' + heir.due;
  if (heir.survivor !== one.survivor) return heir.role + ' got ' + heir.survivor + ' and not ' + one.survivor;
  if (heir.shown !== heir.wanted) return heir.role + ' reads "' + heir.shown + '" and not "' + heir.wanted + '"';
  if (still.length !== 1) return still.length + ' players still watch';
  if (still[0].control || !still[0].visible || still[0].canRespawn) return still[0].role + ' does not wait any more';
  if (loaded.elapsed < loaded.saved) return 'the loaded run is older than the dawn save';
  if (loaded.survivors.length !== Living || new Set(loaded.survivors).size !== Living) {
    return 'after the load the players control ' + loaded.survivors.join();
  }
  if (loaded.waiting.length !== 1) return 'after the load ' + loaded.waiting.length + ' players wait';
  return told(notices);
});

/**
 * The run of a save in which only the host and the first other survivor are left, with the clothes that they wear. A
 * camp may walk or work at the moment of the save, so its orders name survivors too. A name that stays is an error here,
 * because the game would only say that the content is wrong.
 */
function fewer(body) {
  const {run} = body;
  const own = run.Population.Leases.find(lease => lease.BindingId === 'local').SurvivorId;
  const free = run.Population.Survivors.map(({Id}) => Id).filter(entry => entry !== own).sort()[0];
  const gone = new Set(run.Population.Survivors.map(({Id}) => Id).filter(entry => entry !== own && entry !== free));
  const stays = key => entry => !gone.has(entry[key]);
  const {Activities, Intents, Reservations, JobChanges} = run.Camp.People;
  const small = {...body, run: {...run,
    Population: {...run.Population, Survivors: run.Population.Survivors.filter(stays('Id'))},
    Inventory: {...run.Inventory, Items: run.Inventory.Items.filter(({Location}) => !gone.has(Location.TargetId))},
    Camp: {...run.Camp, People: {...run.Camp.People, Activities: Activities.filter(stays('SurvivorId')),
      Intents: Intents.filter(stays('SurvivorId')), Reservations: Reservations.filter(stays('SurvivorId')),
      JobChanges: JobChanges.filter(entry => !gone.has(entry))}},
  }};
  const left = [...gone].find(entry => JSON.stringify(small).includes(JSON.stringify(entry)));
  if (left) throw new Error('SMALL_CAMP the save still names ' + left);
  return {free, body: small};
}

/** How many survivors live in a saved run, and how many pieces of each item it has. */
function countsOf({run}) {
  const counts = {survivors: run.Population.Survivors.filter(({Hostile, Health}) => !Hostile && Health > 0).length};
  for (const {DefinitionId, Quantity} of run.Inventory.Items) {
    counts[DefinitionId] = (counts[DefinitionId] ?? 0) + Quantity;
  }
  return counts;
}

const folderOf = (state, runId) => path.join(session.savesOf(state, 'host'), runId);

// A new run always has six survivors, and four players can never use them up. So the row takes the save of a short run,
// takes four of its people out and lets the game load it. The game checks this save like any other one.
async function smallCamp(state) {
  const host = await lan.host(state, RunName);
  const {runId} = await session.saveGame(state, host);
  await native.endRun(state, host);
  const folder = folderOf(state, runId);
  const {file, sequence} = savesIn(folder).at(-1);
  const {header, body} = readSave(file);
  const small = fewer(body);
  const next = sequence + 1;
  fs.writeFileSync(path.join(folder, String(next).padStart(8, '0') + '-manual.kzsave'),
    writeSave({...header, kind: 'manual', sequence: next}, small.body));
  await session.openLoad(state, host);
  const row = await session.loadRun(state, host, {hosted: true, runId, sequence: next});
  assert.equal(row.survivors.World.People.length, Living, 'the people of the small camp');
  return {host, runId, free: small.free};
}

/** Opens the LAN screen of a guest and types the address, so that only the button is left to press. */
async function ready(state, role) {
  const peer = await native.launch(state, role);
  await lan.openBrowser(state, peer);
  await native.inject(state, peer, {action: 'address', address: '127.0.0.1:' + state.port});
  return {peer, read: native.recordsAfter(peer, session.newest(peer)), heard: lan.listen(peer)};
}

const press = (state, {peer}) => lan.activate(state, peer, 'Browser/JoinAddress');

/** Waits until a player has the run and its sentence. `rows` keeps what was read, because the sentence goes away. */
async function came(state, {peer, read}, wanted, label) {
  const rows = [];
  const shown = () => rows.find(row => row.ready && row.persistence.Entry?.Text);
  await session.seen(state, peer, row => {
    rows.push(...read());
    return shown() && row.ready && row.survivors?.World && wanted(row);
  }, label);
  return shown();
}

const watches = row => row.spectator?.Visible && !row.survivors.control;

function watching(peer, shown, row = shown) {
  const {World} = row.survivors;
  return {role: peer.role, entry: row.persistence.Entry.Type, shown: shown.persistence.Entry.Text,
    visible: row.spectator.Visible, canRespawn: row.spectator.CanRespawn, control: row.survivors.control ?? '',
    camera: row.spectator.Camera, main: (World.Sites.find(entry => entry.Id === 'main').X - World.OriginX)
      * PixelsPerSubunit};
}

/** Lets players press Join address in one moment and gives what each of them reads as a spectator. */
async function watchTogether(state, roles) {
  const guests = [];
  for (const role of roles) guests.push(await ready(state, role));
  await Promise.all(guests.map(guest => press(state, guest)));
  const seen = [];
  for (const guest of guests) {
    const shown = await came(state, guest, watches, 'watches and reads why');
    seen.push(watching(guest.peer, shown, session.newest(guest.peer)));
  }
  return {peers: guests.map(({peer}) => peer), seen, guests};
}

const slotOf = (row, peer) => row.snapshot.Participants.find(entry => entry.Actor.PlayerId === peer.profile)?.Slot;

/** Waits for the autosave of a dawn and gives it. It has no address of a player. */
async function dawnSave(state, host, runId) {
  const newest = () => savesIn(folderOf(state, runId)).findLast(({kind}) => kind === 'dawn');
  await session.seen(state, host, row => row.persistence.Save.Progress === 'Done' && newest(), 'the save of the dawn');
  const save = {...newest(), runId};
  const {header, body} = readSave(save.file);
  assert.equal(addresses(JSON.stringify({header, body}), lan.knownAddresses(state.port)), null, 'no address in the save');
  assert(header.day === 2 && !header.night, 'the save has the new day');
  return {...save, elapsed: body.run.Elapsed, waiting: body.run.Succession.Waiting.length};
}

async function run(state) {
  const {host, runId, free} = await smallCamp(state);
  state.mode = null;
  state.marks = new Map(state.peers.map(peer => [peer.role, fs.statSync(path.join(peer.directory, 'frames.ndjson')).size]));
  await campaign.walk(state, host, WalkTo, 'to new ground');
  const before = await session.saveGame(state, host);

  const clock = [elapsedOf(session.newest(host))];
  const hostHears = lan.listen(host);
  const one = await ready(state, 'guest-1');
  await press(state, one);
  const shown = await came(state, one, row => row.survivors.control, 'has a survivor');
  clock.push(elapsedOf(await session.seen(state, host, row => row.snapshot.Participants.length === 2, 'a guest')));
  const firstGuest = {entry: shown.persistence.Entry.Type, shown: shown.persistence.Entry.Text,
    wanted: entryText(shown) ?? '', survivor: shown.survivors.control, free};

  const {peers: late, seen: watchers, guests} = await watchTogether(state, ['guest-2', 'guest-3']);
  const four = await session.seen(state, host, row => row.snapshot.Participants.filter(entry => entry.Ready).length === 4,
    'four players');
  clock.push(elapsedOf(four));
  const after = await session.saveGame(state, host);
  const everybody = [host, one.peer, ...late];
  const agreed = [await peersOf.converge(state, everybody, 'two players watch')];

  await campaign.fightTo(state, host, Dawn + 100, [Dusk, Dawn]);
  const dawn = await dawnSave(state, host, runId);
  assert.equal(dawn.waiting, 2, 'both watchers are in the save of the dawn');

  const due = late.toSorted((a, b) => slotOf(four, a) - slotOf(four, b))[0];
  const reads = late.map(peer => ({peer, read: native.recordsAfter(peer, session.newest(peer))}));
  await native.endRun(state, one.peer);
  const taken = await session.seen(state, host, row => row.snapshot.Participants.length === 3
    && row.survivors.World.People.every(entry => entry.ControllerSlot != null), 'the free survivor has a player');
  const left = lan.nameOf(one.peer) + ' left';
  for (const guest of guests) await lan.heardBy(state, guest.peer, guest.heard, left);
  const notices = {host: await lan.heardBy(state, host, hostHears, left), guests: [one, ...guests].map(({peer, heard}) =>
    ({role: peer.role, name: lan.nameOf(peer), heard: heard()}))};
  const heir = reads.find(({peer}) => native.actor(taken, firstGuest.survivor)?.BindingId === session.newest(peer).bindingId);
  assert(heir, 'a watcher controls ' + firstGuest.survivor);
  const control = await came(state, heir, row => row.survivors.control, 'reads about its survivor');
  const other = late.find(peer => peer !== heir.peer);
  const still = watching(other, {persistence: {Entry: {Text: watchText}}}, session.newest(other));
  agreed.push(await peersOf.converge(state, [host, ...late], 'a watcher has a survivor'));

  await native.endRun(state, host);
  for (const peer of late) {
    await session.seen(state, peer, row => row.persistence.Screen === 'Menu'
      && row.persistence.End.Reason === 'HostEnded', 'the end of the host');
  }
  const {persistence: {Load}} = await session.openLoad(state, host);
  const exit = savesIn(folderOf(state, runId)).at(-1);
  assert.deepEqual([exit.kind, Load.Selected.Sequence], ['exit', exit.sequence], 'the list begins with the exit save');
  const opened = await session.loadRun(state, host, {hosted: true, runId, sequence: dawn.sequence});
  const again = await ready(state, late[0].role);
  await press(state, again);
  const back = await came(state, again, row => row.survivors.control, 'has a survivor after the load');
  const {seen: [last]} = await watchTogether(state, [late[1].role]);
  assert.equal(waits(last), null, 'the watcher after the load');
  agreed.push(await peersOf.converge(state, [host, ...late], 'after the load'));

  const sample = {first: firstGuest, watchers, counts: {before: countsOf(before.body), after: countsOf(after.body)}, clock,
    heir: {role: heir.peer.role, due: due.role, survivor: control.survivors.control,
      shown: control.persistence.Entry.Text, wanted: entryText(control) ?? ''},
    still: [still],
    loaded: {elapsed: elapsedOf(opened), saved: dawn.elapsed,
      survivors: [opened.survivors.control, back.survivors.control], waiting: [last.role]}, notices};
  assert.equal(joinedLate(sample), null, 'the late players');
  assert(agreed.every(({explored}) => explored.length), 'the peers agree on known ground');
  const searched = await peersOf.searchRun(state, [host, one.peer, ...late]);
  return native.evidence(state, id, everybody, {...sample, agreed, searched, dawn: {sequence: dawn.sequence,
    elapsed: dawn.elapsed}, steps: campaign.allSteps(state)});
}

module.exports = {run, allowanceMs, joinedLate, fewer, countsOf};
