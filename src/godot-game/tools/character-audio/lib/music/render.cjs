'use strict';

// Plays a score into a loop: every instrument on its own loop, a share of each into the hall, then the final balance.

const {decibels, gain, random} = require('../math.cjs');
const {integrated, truePeak} = require('../measure.cjs');
const {MUSIC_RATE, bowed, drum, ensemble, glass, metal, piano, pluck} = require('./instruments.cjs');
const {add, filterLoop, hall, loop} = require('./room.cjs');

const BEATS = 4;
// How much of each instrument goes into the hall, against its direct sound.
const SENDS = {piano: 0.55, pluck: 0.6, pad: 0.5, bass: 0.12, bow: 1.5, glass: 1.4, drum: 0.3, metal: 1.3, drone: 0.1};
const PEAK = -2;

function perform(piece) {
  const bars = piece.chords.length * piece.chordBars;
  const samples = bars * piece.barSamples;
  const beat = piece.barSamples / BEATS;
  const tempo = beat / MUSIC_RATE;
  const span = piece.chordBars * BEATS;
  const stems = Object.fromEntries(Object.keys(piece.mix).map((name) => [name, loop(samples)]));
  const play = (stem, sound, at, amount = 1) => add(stems[stem], sound, at * beat, amount);

  piece.chords.forEach((chord, index) => {
    const start = index * span;
    const rng = random(piece.id + '.' + index);
    // Players are never exactly together: a few milliseconds early or late.
    const human = (width) => rng.normal() * width / tempo;
    for (const [at, note, strength, beats = 1.6] of chord.piano) {
      play('piano', piano(rng, note, strength * rng.vary(0.06), beats * tempo * 1.25), start + at + human(0.011));
    }
    const seconds = span * tempo;
    chord.voices.forEach((note, voice) => {
      const swell = piece.swell[index] * rng.range(0.8, 1) * [0.85, 0.85, 0.9, 0.8][voice];
      const early = rng.range(0.6, 1.4);
      play('pad', ensemble(
        rng, note, swell, seconds + 3.4,
        {rise: rng.range(2.4, 3.4), fall: 3.6, corner: piece.padCorner, tremble: piece.tremble},
      ),
        start - early / tempo * 0.8);
    });
    play('bass', ensemble(rng, chord.bass, 0.9, seconds + 2.2, {rise: 1.8, fall: 2.6, corner: 420, slope: 1.5}), start - 0.6 / tempo);
    for (const [at, note, strength, beats = span] of chord.bow) {
      play('bow', bowed(rng, note, strength, beats * tempo + 1.3, {position: rng.range(0.15, 0.45)}), start + at - 0.35 / tempo);
    }
    if (piece.plucks.includes(index)) strum(rng, chord, start, human);
    if (piece.glassy.includes(index)) {
      const note = rng.pick(chord.voices.slice(1)) + (rng.next() < 0.5 ? 12 : 24);
      play(
        'glass', glass(rng, note, rng.range(0.6, 0.9), seconds * rng.range(0.6, 0.85), rng.range(-0.7, 0.7)),
        start + rng.range(0.5, span * 0.4),
      );
    }
    if (piece.beats) walk(rng, chord, start, index, human);
  });

  // A broken chord, thinned by chance, with the thumb a little stronger.
  function strum(rng, chord, start, human) {
    const tones = [chord.bass + (chord.bass < 40 ? 12 : 0), ...chord.voices, chord.voices[1] + 12];
    const order = rng.pick([[0, 2, 3, 4, 3, 2, 1, 3], [0, 1, 3, 4, 5, 3, 2, 1], [0, 2, 1, 3, 4, 3, 5, 2]]);
    for (let step = 0; step < span; step++) {
      if (step !== 0 && rng.next() < 0.3) continue;
      const note = tones[step === 4 ? 0 : order[step % 8]];
      const strength = (step % 4 === 0 ? 0.55 : 0.4) * rng.vary(0.18) * (1 - 0.35 * Math.abs(step / span - 0.4));
      play('pluck', pluck(rng, note, strength, {position: -0.35 + 0.09 * (step % 5), soft: 1350}), start + step + 0.5 + human(0.014));
    }
  }

  // The low pulse of the tension piece: heartbeat drum, muted low string and metal breathing at the end of a chord.
  function walk(rng, chord, start, index, human) {
    for (let bar = 0; bar < piece.chordBars; bar++) {
      const weight = 0.72 + 0.28 * ((index % 4) + bar / piece.chordBars) / 4;
      for (const [at, strength] of piece.beats) {
        play('drum', drum(rng, strength * weight * rng.vary(0.1)), start + bar * BEATS + at + human(0.006));
      }
      piece.steps.forEach((at, step) => {
        if (step > 0 && rng.next() < 0.25) return;
        const note = chord.bass + (step === 3 && bar % 2 === 1 ? 13 : 12);
        play(
          'pluck', pluck(rng, note, 0.6 * weight * rng.vary(0.15), {ring: 0.9, soft: 700, position: -0.12}),
          start + bar * BEATS + at + human(0.008),
        );
      });
    }
    play('metal', metal(rng, chord.voices[3] - 12, rng.range(0.7, 1), 9, rng.range(-0.6, 0.6)), start + span * 0.45);
    const hold = span * tempo;
    play('drone', ensemble(rng, piece.drone, 1, hold + 4, {rise: 3.8, fall: 3.8, corner: 300, slope: 1.7}), start - 1.9 / tempo);
  }

  return {bars, samples, stems, tempo};
}

function render(piece) {
  const {bars, samples, stems} = perform(piece);
  const dry = loop(samples);
  const send = loop(samples);
  for (const [name, stem] of Object.entries(stems)) {
    const amount = piece.mix[name];
    // Only the deep instruments may keep their lowest tones; everything else leaves that room free.
    if (!['bass', 'drone', 'drum'].includes(name)) stem.forEach((channel) => filterLoop(channel, 'high', 70, 0.7));
    add(dry, stem, 0, amount);
    add(send, stem, 0, amount * SENDS[name]);
  }
  send.forEach((channel) => filterLoop(channel, 'high', 160, 0.7));
  const wet = hall(send, piece.hall);
  add(dry, wet, 0, 0.55);
  for (const channel of dry) {
    filterLoop(channel, 'high', 32, 0.7);
    filterLoop(channel, 'low', 6200, 0.6);
    const mean = channel.reduce((sum, value) => sum + value, 0) / samples;
    for (let index = 0; index < samples; index++) channel[index] -= mean;
  }
  const amount = gain(piece.loudness - integrated(dry, MUSIC_RATE));
  dry.forEach((channel) => channel.forEach((value, index) => { channel[index] = value * amount; }));
  const top = decibels(truePeak(dry));
  if (top > PEAK) throw new Error('MUSIC_PEAK ' + piece.id + ' reaches ' + top.toFixed(2) + ' dBFS; lower its loudness.');
  return {bars, samples, channels: dry, rate: MUSIC_RATE, stems};
}

module.exports = {BEATS, render};
