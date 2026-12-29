'use strict';

// The bytes and the folders of the saves for the drivers of the rows. A file has the form of core/saves/SaveContainer:
// a mark, the length of the header, the header, its check sum, the packed run. Importing this file starts no process.

const assert = require('node:assert/strict');
const crypto = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');

const mark = Buffer.from('KZSAVE01', 'latin1');
const startBytes = mark.length + 4;
const sumBytes = 32;
const fileName = /^(\d{8})-(manual|dawn|exit)\.kzsave$/;
const sum = bytes => crypto.createHash('sha256').update(bytes).digest();

/** The facts and the unpacked run of a save. A file that is not whole fails with the part that is wrong. */
function readSave(file) {
  const bytes = fs.readFileSync(file);
  assert(bytes.length > startBytes && bytes.subarray(0, mark.length).equals(mark), 'SAVE_MARK ' + path.basename(file));
  const headerEnd = startBytes + bytes.readUInt32LE(mark.length);
  const text = bytes.subarray(startBytes, headerEnd);
  assert(bytes.subarray(headerEnd, headerEnd + sumBytes).equals(sum(text)), 'SAVE_HEADER ' + path.basename(file));
  const header = JSON.parse(text.toString('utf8'));
  const packed = bytes.subarray(headerEnd + sumBytes);
  assert.equal(packed.length, header.bodyLength, 'SAVE_LENGTH ' + path.basename(file));
  assert.equal(sum(packed).toString('hex'), header.bodySha256, 'SAVE_BODY ' + path.basename(file));
  return {header, body: JSON.parse(zlib.gunzipSync(packed).toString('utf8'))};
}

/** The bytes of a save with right lengths and check sums. The other facts are those of `header`. */
function writeSave(header, body) {
  const plain = Buffer.from(JSON.stringify(body), 'utf8');
  const packed = zlib.gzipSync(plain);
  const text = Buffer.from(JSON.stringify({...header, bodyLength: packed.length, bodyLimit: plain.length,
    bodySha256: sum(packed).toString('hex')}), 'utf8');
  const length = Buffer.alloc(4);
  length.writeUInt32LE(text.length);
  return Buffer.concat([mark, length, text, sum(text), packed]);
}

// JSON text with one way to write a sign and a number. The game writes a quote inside a text as its code, and it keeps
// the zeros behind the point that a calculation left, as in 12.00.
const plainText = text => text.replace(/\\(?:u([\da-f]{4})|.)/gi,
  (whole, code) => code ? JSON.stringify(String.fromCharCode(parseInt(code, 16))).slice(1, -1) : whole)
  .replace(/(\d\.\d*?)0+(?!\d)/g, '$1').replace(/(\d)\.(?!\d)/g, '$1');

// The parts of a save. The packed run is unpacked, because two programs pack the same text differently.
function partsOf(bytes) {
  const headerEnd = startBytes + bytes.readUInt32LE(mark.length);
  const header = plainText(bytes.subarray(startBytes, headerEnd).toString('utf8'))
    .replace(/"bodyL(ength|imit)":\d+/g, '"bodyL$1":0').replace(/"bodySha256":"[\da-f]{64}"/, '"bodySha256":""');
  return {mark: bytes.subarray(0, mark.length).toString('latin1'), header,
    body: plainText(zlib.gunzipSync(bytes.subarray(headerEnd + sumBytes)).toString('utf8'))};
}

/**
 * Null when `writeSave` gives the bytes of a file of the game back, else the first part that differs. Only the packing,
 * the lengths and the sum that follow from it, and the way to write a special sign or a number may differ. `readSave`
 * has already checked the lengths and the check sums of the file. A long run can hold numbers with more digits than
 * JavaScript keeps, so this takes the save of a short one.
 */
function unlike(file) {
  const {header, body} = readSave(file);
  const [game, own] = [partsOf(fs.readFileSync(file)), partsOf(writeSave(header, body))];
  return ['mark', 'header', 'body'].find(name => game[name] !== own[name]) ?? null;
}

/** SHA-256 of each file below a folder, by its path in the folder. A folder that is not there has no file. */
function hashes(folder) {
  if (!fs.existsSync(folder)) return {};
  const files = fs.readdirSync(folder, {recursive: true, withFileTypes: true}).filter(entry => entry.isFile())
    .map(entry => path.join(entry.parentPath, entry.name));
  return Object.fromEntries(files.map(file => [path.relative(folder, file).split(path.sep).join('/'),
    sum(fs.readFileSync(file)).toString('hex')]).sort(([a], [b]) => a < b ? -1 : 1));
}

/** The saves in the folder of one run as {sequence, kind, file}, the lowest number first. */
function savesIn(folder) {
  if (!fs.existsSync(folder)) return [];
  return fs.readdirSync(folder).map(name => [name, fileName.exec(name)]).filter(([, found]) => found)
    .map(([name, [, sequence, kind]]) => ({sequence: Number(sequence), kind, file: path.join(folder, name)}))
    .sort((a, b) => a.sequence - b.sequence);
}

/** The highest number in the folder of a run, or 0. */
const highest = folder => savesIn(folder).at(-1)?.sequence ?? 0;

const dayText = ({day, night}) => 'Day ' + day + (night ? ' night' : '');
const kindText = {manual: 'Manual save', dawn: 'Autosave', exit: 'Exit save'};
const resultText = {'in-progress': 'In progress', victory: 'Victory'};
const two = number => String(number).padStart(2, '0');

/** The local time of a save as its row shows it, for example 2026-12-28 14:05. */
function timeText(seconds) {
  const at = new Date(seconds * 1000);
  return at.getFullYear() + '-' + two(at.getMonth() + 1) + '-' + two(at.getDate()) + ' ' + two(at.getHours()) + ':'
    + two(at.getMinutes());
}

/** The kind and the day of a save as its row shows them. */
const labelOf = header => kindText[header.kind] + ' · '
  + dayText(header.kind === 'dawn' ? {day: header.day} : header);

/** The row of a save on the Load screen. */
const saveRow = (header, status = 'Compatible') => [labelOf(header), timeText(header.savedAt),
  [header.runName, resultText[header.result], status].join(' · ')].join(' | ');

/** The row of a run with so many saves, by the facts of its newest save. */
const runRow = (header, count) => [header.runName, '', ['Day ' + header.day,
  count + (count === 1 ? ' save' : ' saves'), timeText(header.savedAt)].join(' · ')].join(' | ');

const keys = {left: 4194319, up: 4194320, right: 4194321, down: 4194322};

/**
 * Moves the selection of the Load screen to a save with the keys of its lists. `press(code)` presses a key and waits
 * until the game has drawn its effect, `read()` gives the newest record. A save that the lists do not have fails.
 */
async function selectSave(press, read, {runId, sequence}) {
  const list = async () => {
    const load = (await read())?.persistence?.Load;
    if (!load) throw new Error('LOAD_SELECT the Load screen does not show');
    return load;
  };
  const missing = load => new Error('LOAD_SELECT no save ' + sequence + ' of ' + runId + ', selected '
    + load.Selected?.Sequence + ' of ' + load.Selected?.RunId);
  const reached = load => load.Selected?.RunId === runId && load.Selected.Sequence === sequence;
  let load = await list();
  if (reached(load)) return load;
  for (const [side, count, found] of [
    [keys.left, load => load.Runs, load => load.Selected?.RunId === runId],
    [keys.right, load => load.Saves, reached],
  ]) {
    await press(side);
    load = await list();
    const steps = count(load);
    for (let step = 0; step < steps; step++) await press(keys.up);
    load = await list();
    for (let step = 1; step < steps && !found(load); step++) {
      await press(keys.down);
      load = await list();
    }
    if (!found(load)) throw missing(load);
  }
  return load;
}

module.exports = {readSave, writeSave, unlike, hashes, highest, savesIn, timeText, labelOf, saveRow, runRow,
  selectSave};
