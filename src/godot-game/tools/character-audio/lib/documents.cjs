'use strict';

// Packs the rendered sounds into the game files and writes the document that lists them.

const crypto = require('node:crypto');
const qoa = require('./qoa.cjs');
const resource = require('./resource.cjs');
const {BEATS} = require('./music/render.cjs');
const {RATE} = require('./synth.cjs');

const FOLDER = 'assets/audio/';
const BANK = FOLDER + 'character.res';
const DOCUMENT = 'content/audio/generated.json';
// Samples behind the loop end, copied from the loop start: a player that reads ahead stays inside the music.
const TAIL = 64;

const hash = (bytes) => crypto.createHash('sha256').update(bytes).digest('hex');
const whole = (signal) => Int16Array.from(signal, (value) => Math.max(-32768, Math.min(32767, Math.floor(value * 32767 + 0.5))));

// Effects: `sounds` is [{cue, variants: [{id, signal}]}] in bank order.
function bank(sounds) {
  const streams = sounds.flatMap(({variants}) => variants.map(({id, signal}) => {
    return {
      id, name: id.replaceAll('.', '_'), frames: signal.length, data: qoa.encode([whole(signal)], RATE), rate: RATE,
      channels: 1, loop: null,
    };
  }));
  const {bytes, offsets} = resource.write(streams, true);
  const entries = new Map(streams.map(({id, name, frames, data}) => {
    return [id, {id, offset: offsets.get(name), length: data.length, frames, sha256: hash(data)}];
  }));
  const cues = sounds.map(({cue, variants}) => ({
    id: cue.id, use: cue.use, gain: cue.gain, pitch: cue.pitch, spread: cue.spread, samples: variants.map(({id}) => entries.get(id)),
  }));
  return {bytes, cues};
}

// A piece of music or an outdoor bed as a file of its own and its row in the document.
function track(piece, {channels, samples, rate}) {
  const looped = channels.map((channel) => whole(channel));
  const stored = looped.map((channel) => {
    const longer = new Int16Array(samples + TAIL);
    longer.set(channel);
    longer.set(channel.subarray(0, TAIL), samples);
    return longer;
  });
  const states = qoa.fresh(channels.length);
  qoa.encode(looped.map((channel) => channel.subarray(samples - rate)), rate, states);
  const data = qoa.encode(stored, rate, states);
  const {bytes, offsets} = resource.write([{name: 'music', data, rate, channels: 2, loop: [0, samples]}], false);
  const path = FOLDER + piece.file + '.res';
  const bars = piece.barSamples ? {
    key: piece.key, beatsPerMinute: 60 * rate * BEATS / piece.barSamples, beatsPerBar: BEATS, bars: samples / piece.barSamples,
  } : {};
  return {
    path, bytes, entry: {
      id: piece.id, use: piece.use, path, bytes: bytes.length, sha256: hash(bytes), format: 'qoa', rate, channels: 2,
      offset: offsets.get('music'), length: data.length, frames: samples + TAIL, loopStart: 0, loopEnd: samples,
      gain: piece.gain, ...bars,
    },
  };
}

// One line per sample keeps the document short enough to read and to compare.
function text(document) {
  const line = (value) => JSON.stringify(value).replaceAll('":', '": ').replaceAll(',"', ', "');
  const cues = document.cues.map(({samples, ...cue}) => {
    return '    ' + line(cue).slice(0, -1) + ', "samples": [\n' + samples.map((sample) => '      ' + line(sample)).join(',\n') + '\n    ]}';
  });
  return [
    '{', '  "schemaVersion": 1,', '  "id": "generated-audio",', '  "version": 1,', '  "bank": ' + line(document.bank) + ',',
    '  "cues": [', cues.join(',\n'), '  ],',
    '  "music": [', document.music.map((entry) => '    ' + line(entry)).join(',\n'), '  ],',
    '  "ambience": [', document.ambience.map((entry) => '    ' + line(entry)).join(',\n'), '  ]', '}', '',
  ].join('\n');
}

// All game files by path. `tracks` and `beds` are [{piece, rendered}].
function files(sounds, tracks, beds) {
  const effects = bank(sounds);
  const [music, ambience] = [tracks, beds].map((list) => list.map(({piece, rendered}) => track(piece, rendered)));
  const document = {
    bank: {path: BANK, bytes: effects.bytes.length, sha256: hash(effects.bytes), format: 'qoa', rate: RATE, channels: 1},
    cues: effects.cues, music: music.map(({entry}) => entry), ambience: ambience.map(({entry}) => entry),
  };
  return new Map([
    [BANK, effects.bytes], ...[...music, ...ambience].map(({path, bytes}) => [path, bytes]),
    [DOCUMENT, Buffer.from(text(document), 'utf8')],
  ]);
}

module.exports = {BANK, DOCUMENT, bank, files, hash};
