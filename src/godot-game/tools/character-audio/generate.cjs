#!/usr/bin/env node
'use strict';

// Generates the sounds of the characters, the music and the outdoor beds: one bank with every effect, one file per piece
// of music and per bed, and the content document that lists them. Everything is computed from code and seeds; no
// recording is read.
//
//   node generate.cjs --write            write the generated files into the game
//   node generate.cjs --check            fail if a generated file differs from the tool's output
//   node generate.cjs --out <folder>     write WAV files to listen to and pictures to look at into another folder

const fs = require('node:fs');
const path = require('node:path');
const {Worker} = require('node:worker_threads');
const {beds, render} = require('./lib/ambience.cjs');
const {files} = require('./lib/documents.cjs');
const {cues, variants} = require('./lib/effects/index.cjs');
const {pieces} = require('./lib/music/score.cjs');
const {sheet} = require('./lib/picture.cjs');
const {RATE} = require('./lib/synth.cjs');
const {wav} = require('./lib/wav.cjs');

const GAME = path.resolve(__dirname, '..', '..', 'game');

const effects = () => cues.map((cue) => ({cue, variants: variants(cue)}));

// The pieces, each rendered in its own thread.
const music = () => Promise.all(pieces.map((piece, index) => new Promise((resolve, reject) => {
  const worker = new Worker(path.join(__dirname, 'lib/music/worker.cjs'), {workerData: index});
  worker.once('message', (rendered) => resolve({piece, rendered}));
  worker.once('error', reject);
})));

const ambience = () => beds.map((piece) => ({piece, rendered: render(piece)}));

// One WAV and one picture per cue, with its variants one after the other, and one pair per piece and bed.
function preview(folder, sounds, tracks) {
  fs.mkdirSync(folder, {recursive: true});
  for (const {cue, variants: list} of sounds) {
    const pause = Math.round(RATE * 0.35);
    const joined = new Float64Array(list.reduce((sum, {signal}) => sum + signal.length + pause, 0));
    let at = 0;
    for (const {signal} of list) {
      joined.set(signal, at);
      at += signal.length + pause;
    }
    fs.writeFileSync(path.join(folder, cue.id + '.wav'), wav([joined], RATE));
    fs.writeFileSync(path.join(folder, cue.id + '.png'), sheet(list.map(({signal}) => ({signal, rate: RATE})), {columns: 4}));
  }
  for (const {piece, rendered} of tracks) {
    const {channels: [left, right], rate} = rendered;
    fs.writeFileSync(path.join(folder, piece.id + '.wav'), wav([left, right], rate));
    const signal = left.map((value, index) => (value + right[index]) / 2);
    fs.writeFileSync(
      path.join(folder, piece.id + '.png'),
      sheet([{signal, rate}], {columns: 1, width: 1500, wave: 110, height: 420, top: 0}),
    );
  }
  return 2 * (sounds.length + tracks.length);
}

async function main(argv) {
  const out = argv.includes('--out') ? argv[argv.indexOf('--out') + 1] : null;
  if (!out && !argv.includes('--write') && !argv.includes('--check')) {
    process.stderr.write('usage: node generate.cjs --write | --check | --out <folder>\n');
    return 2;
  }
  const tracks = await music();
  const sounds = effects();
  const outdoors = ambience();
  if (out) {
    process.stdout.write('character audio: wrote ' + preview(path.resolve(out), sounds, [...tracks, ...outdoors]) + ' files in ' + path.resolve(out) + '\n');
    return 0;
  }
  const built = files(sounds, tracks, outdoors);
  if (argv.includes('--check')) {
    const stale = [...built].filter(([name, bytes]) => {
      const target = path.join(GAME, name);
      return !fs.existsSync(target) || !fs.readFileSync(target).equals(bytes);
    }).map(([name]) => name);
    if (stale.length > 0) {
      process.stderr.write('AUDIO_GENERATED_STALE ' + stale.join(' ') + '\n');
      return 1;
    }
    process.stdout.write('character audio: ' + built.size + ' files current\n');
    return 0;
  }
  for (const [name, bytes] of built) {
    fs.mkdirSync(path.dirname(path.join(GAME, name)), {recursive: true});
    fs.writeFileSync(path.join(GAME, name), bytes);
  }
  process.stdout.write('character audio: wrote ' + built.size + ' files\n');
  return 0;
}

if (require.main === module) {
  main(process.argv.slice(2)).then((code) => { process.exitCode = code; });
}

module.exports = {GAME, ambience, effects, music};
