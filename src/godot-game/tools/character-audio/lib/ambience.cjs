'use strict';

// The two outdoor beds: wind in the leaves by day, insects and far wind by night. Every part lives on the same loop as
// the music does, so a bed repeats without a seam: the wind swells in whole waves per loop, and a sound that runs past
// the end continues at the start.

const {TAU, cos, decibels, gain, random, sin, smooth} = require('./math.cjs');
const {integrated, truePeak} = require('./measure.cjs');
const {MUSIC_RATE: RATE, pan} = require('./music/instruments.cjs');
const {add, filterLoop, loop} = require('./music/room.cjs');

const PEAK = -3;

const beds = [
  {
    id: 'ambience.day', file: 'ambience-day', seconds: 40, gain: 0.7, loudness: -29,
    use: 'Day outside: soft wind in grass and leaves',
  },
  {
    id: 'ambience.night', file: 'ambience-night', seconds: 40, gain: 0.7, loudness: -30,
    use: 'Night outside: crickets near and far, and distant wind',
  },
];

// A slow movement between 0 and 1 from a few waves that fit the loop a whole number of times.
function swell(rng, count, waves) {
  const parts = waves.map((turns, index) => ({turns, phase: rng.range(0, TAU), depth: 1 / (1 + 0.45 * index)}));
  const total = parts.reduce((sum, {depth}) => sum + depth, 0);
  return (index) => {
    const value = parts.reduce((sum, {turns, phase, depth}) => sum + depth * sin(TAU * turns * index / count + phase), 0);
    return smooth(0.5 + 0.62 * value / total);
  };
}

// Noise on a loop, filtered so that its end meets its start. Both ears share a part of it.
function hiss(rng, count, bands, shared) {
  const [middle, left, right] = [0, 1, 2].map(() => Float64Array.from({length: count}, () => rng.signed()));
  const channels = [left, right].map((side) => side.map((value, index) => value * (1 - shared) + middle[index] * shared));
  for (const channel of channels) for (const [kind, frequency, q] of bands) filterLoop(channel, kind, frequency, q);
  return channels;
}

const shape = (channels, amounts) => channels.map((channel, side) => channel.map((value, index) => value * amounts[side](index)));

// The strength of the wind at each ear, 0 to 1: the two sides swell a little apart, as gusts cross the clearing.
function gusts(rng, count, waves) {
  const both = swell(rng, count, waves.slice(0, 3));
  return [0, 1].map(() => {
    const side = swell(rng, count, waves);
    return (index) => 0.65 * both(index) + 0.35 * side(index);
  });
}

// Wind that comes and goes.
function wind(rng, count, force, {corner, floor}) {
  const channels = hiss(rng, count, [['low', corner, 0.6], ['low', corner * 1.9, 0.6], ['high', 60, 0.7]], 0.45);
  return shape(channels, force.map((gust) => (index) => floor + (1 - floor) * gust(index)));
}

// Leaves answer a gust: silent in a lull, and trembling much faster than the wind that moves them.
function leaves(rng, count, force) {
  const channels = hiss(rng, count, [['high', 1500, 0.7], ['low', 5200, 0.6]], 0.25);
  const tremble = hiss(rng, count, [['low', 7, 0.7]], 0.3);
  const spread = tremble.map((channel) => Math.sqrt(channel.reduce((sum, value) => sum + value * value, 0) / count));
  return shape(channels, force.map((gust, side) => (index) => {
    const strength = gust(index);
    return (0.1 + strength * strength) * Math.max(0.15, 1 + 0.38 * tremble[side][index] / spread[side]);
  }));
}

// One field cricket: chirps of a few pulses of a nearly pure tone, sung in bouts with rests between them.
function cricket(rng, target, {pitch, chirps, pulses, place, amount, bouts}) {
  const count = target[0].length;
  const pulse = Math.round(0.013 * RATE);
  const gap = Math.round(0.023 * RATE);
  const every = count / chirps;
  const sings = swell(rng, count, bouts);
  for (let chirp = 0; chirp < chirps; chirp++) {
    const start = chirp * every + rng.normal() * every * 0.05;
    const share = smooth((sings(Math.min(count - 1, Math.max(0, start))) - 0.3) / 0.25);
    if (share < 0.02) continue;
    const signal = new Float64Array(pulses * gap);
    const tone = pitch * rng.vary(0.004);
    for (let index = 0; index < pulses; index++) {
      const strength = [0.55, 0.85, 1, 0.9][index % 4] * rng.vary(0.08);
      for (let at = 0; at < pulse; at++) {
        const window = 0.5 - 0.5 * cos(TAU * (at + 0.5) / pulse);
        signal[index * gap + at] = strength * window * sin(TAU * tone * at / RATE * (1 - 0.012 * at / pulse));
      }
    }
    add(target, pan(signal, place), start, amount * share);
  }
}

// The far field: hundreds of insects that blend into one shimmering band.
function chorus(rng, count) {
  const channels = hiss(rng, count, [['band', 4350, 9], ['band', 4500, 6]], 0.2);
  const slow = swell(rng, count, [2, 5, 9]);
  const beats = Math.round(count / RATE * 17);
  return shape(channels, [0, 0.31].map((shift) => (index) => {
    const flutter = 0.72 + 0.28 * sin(TAU * (beats * index / count + shift + 0.4 * sin(TAU * 7 * index / count)));
    return (0.55 + 0.45 * slow(index)) * flutter;
  }));
}

// Brings a part to a root mean square of 1, so that the amounts in a bed compare.
function even(channels) {
  const power = channels.reduce((sum, channel) => sum + channel.reduce((total, value) => total + value * value, 0), 0);
  const factor = 1 / Math.sqrt(power / (channels.length * channels[0].length));
  return channels.map((channel) => channel.map((value) => value * factor));
}

function day(rng, count) {
  const force = gusts(rng, count, [3, 5, 8, 13]);
  return [[wind(rng, count, force, {corner: 420, floor: 0.42}), 1], [leaves(rng, count, force), 0.36]];
}

function night(rng, count) {
  const near = loop(count);
  const singers = [
    {pitch: 4270, chirps: 86, pulses: 4, place: -0.62, amount: 1, bouts: [2, 3]},
    {pitch: 4510, chirps: 97, pulses: 3, place: 0.48, amount: 0.7, bouts: [1, 4]},
    {pitch: 4090, chirps: 74, pulses: 4, place: 0.85, amount: 0.42, bouts: [3, 5]},
    {pitch: 4640, chirps: 108, pulses: 3, place: -0.15, amount: 0.3, bouts: [2, 5]},
  ];
  for (const singer of singers) cricket(rng, near, singer);
  const force = gusts(rng, count, [2, 3, 5]);
  return [[wind(rng, count, force, {corner: 230, floor: 0.45}), 0.8], [chorus(rng, count), 0.24], [near, 0.32]];
}

function render(bed) {
  const samples = bed.seconds * RATE;
  const channels = loop(samples);
  const parts = (bed.id === 'ambience.day' ? day : night)(random(bed.id), samples);
  for (const [part, amount] of parts) add(channels, even(part), 0, amount);
  for (const channel of channels) {
    filterLoop(channel, 'high', 45, 0.7);
    const mean = channel.reduce((sum, value) => sum + value, 0) / samples;
    for (let index = 0; index < samples; index++) channel[index] -= mean;
  }
  const amount = gain(bed.loudness - integrated(channels, RATE));
  channels.forEach((channel) => channel.forEach((value, index) => { channel[index] = value * amount; }));
  const top = decibels(truePeak(channels));
  if (top > PEAK) throw new Error('AMBIENCE_PEAK ' + bed.id + ' reaches ' + top.toFixed(2) + ' dBFS');
  return {channels, samples, rate: RATE};
}

module.exports = {beds, render};
