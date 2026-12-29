'use strict';

// The run saves itself at each dawn and says so.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const {helpers: native} = require('../survivors-headless.cjs');
const {helpers: camp} = require('../camp-headless.cjs');
const session = require('../persistence-session.cjs');
const {readSave, savesIn} = require('../persistence-records.cjs');

const id = 'persistence.headless.saves';
const allowanceMs = 60_000;
// The days of this row in the private copy of the game: no attack before night 9, so none ends the run.
const Times = {daylightSeconds: 90, nightSeconds: 30, openingWaveFreeDays: 8, firstScheduledNight: 9};
const DayMs = (Times.daylightSeconds + Times.nightSeconds) * 1000;
const BeforeMs = 2000;

const elapsedOf = row => row.survivors.World.Elapsed;
const folderOf = (state, peer) => path.join(session.savesOf(state, peer.role),
  session.newest(peer).persistence.RunId);

// Runs with the short days and puts the old file back, because all rows of the group share the copy.
async function withShortDays(state, run) {
  const file = path.join(state.project, 'content/config/time.json');
  const before = fs.readFileSync(file);
  fs.writeFileSync(file, JSON.stringify({...JSON.parse(before), ...Times}, null, 2));
  try {
    return await run();
  } finally {
    fs.writeFileSync(file, before);
  }
}

// Steps over a dawn and waits for its autosave. Gives what the records and the file tell of it.
async function crossDawn(state, peer, dawn) {
  const at = dawn * DayMs;
  await camp.advance(state, peer, at - BeforeMs);
  const known = savesIn(folderOf(state, peer)).map(({sequence}) => sequence);
  const read = native.recordsAfter(peer, session.newest(peer));
  const rows = [];
  await camp.step(state, peer, BeforeMs, 'over the dawn of day ' + (dawn + 1));
  await session.seen(state, peer, () => {
    rows.push(...read());
    return rows.some(row => row.persistence.Notices.some(notice => notice.Kind === 'Saved'));
  }, 'the notice of the autosave of dawn ' + dawn);
  const added = savesIn(folderOf(state, peer)).filter(({sequence}) => !known.includes(sequence));
  assert.deepEqual(added.map(({kind}) => kind), ['dawn'], 'one dawn writes one autosave');
  const {header, body} = readSave(added[0].file);
  const first = rows.find(row => elapsedOf(row) >= at);
  const told = rows.flatMap(row => row.persistence.Notices).map(({Kind, Text, Place}) => [Kind, Text, Place].join(' '));
  assert.deepEqual([...new Set(told)], ['Saving Saving… Stack', 'Saved Autosaved Stack'], 'the notices of the autosave');
  assert.equal(header.day, dawn + 1, 'the day of the autosave');
  assert.equal(body.run.Elapsed, elapsedOf(first), 'the autosave has the moment of the dawn');
  return {...added[0], header, Elapsed: body.run.Elapsed, dawnFrame: first.frame};
}

async function run(state) {
  return withShortDays(state, async () => {
    const {peer, first} = await native.enter(state, 'solo');
    const dawn = await crossDawn(state, peer, 1);
    return native.evidence(state, id, [peer], {first, dawn});
  });
}

module.exports = {run, allowanceMs};
