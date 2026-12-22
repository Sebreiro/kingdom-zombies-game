'use strict';

// Checks the committed sounds: they are the output of this tool, they are clean, and the document describes them. The
// music takes long to render, so its files are measured here and compared with a new rendering by `generate.cjs --check`.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const {GAME, ambience, effects} = require('./generate.cjs');
const {beds} = require('./lib/ambience.cjs');
const {BANK, DOCUMENT, bank, files, hash} = require('./lib/documents.cjs');
const {cues} = require('./lib/effects/index.cjs');
const {decibels, random} = require('./lib/math.cjs');
const {balance, integrated, peak, shortLoudness, spectrum, truePeak} = require('./lib/measure.cjs');
const {pieces} = require('./lib/music/score.cjs');
const qoa = require('./lib/qoa.cjs');

// What the characters need: the cue and the least number of variants.
const NEEDED = {
  'step.ground.walk': 5, 'step.ground.run': 5, 'step.ground.back': 5, 'step.wood.walk': 5, 'step.wood.run': 5,
  'step.wood.back': 5, 'step.stone.walk': 5, 'step.stone.run': 5, 'step.stone.back': 5, 'step.metal.walk': 5,
  'step.metal.run': 5, 'step.metal.back': 5, 'jump.takeoff': 3, 'land.light': 3, 'land.heavy': 3, 'turn.scuff': 3,
  'turn.skid': 3, 'cloth.move': 3, 'cloth.turn': 3, 'gear.move': 3, 'breath.calm.in': 3, 'breath.calm.out': 3,
  'breath.run.in': 3, 'breath.run.out': 3, 'breath.tired.in': 3, 'breath.tired.out': 3, 'effort.strike': 3,
  'effort.jump': 3, hurt: 3, 'death.breath': 3, 'death.fall': 3, 'swing.fist.right': 3, 'swing.fist.left': 3,
  'swing.knife.right': 3, 'swing.knife.left': 3, 'swing.machete.right': 3, 'swing.machete.left': 3,
  'swing.club.right': 3, 'swing.club.left': 3, 'swing.bat.right': 3, 'swing.bat.left': 3, 'hit.flesh.fist': 3,
  'hit.flesh.blade': 3, 'hit.flesh.blunt': 3, 'hit.cloth': 3, 'hit.armor.light': 3, 'hit.armor.plate': 3,
  'hit.wall.wood': 3, 'hit.wall.metal': 3,
  'break.wood': 3, 'break.metal': 3, 'break.cloth': 3, 'bow.draw': 3, 'bow.letdown': 3, 'bow.release.weak': 3,
  'bow.release.full': 3, 'arrow.pass': 3, 'arrow.hit.ground': 3, 'arrow.hit.wood': 3, 'arrow.hit.metal': 3,
  'arrow.hit.flesh': 3, 'bag.open': 3, 'bag.search': 3, 'bag.close': 3, 'pocket.open': 3, 'pocket.search': 3,
  'pocket.close': 3, 'hand.grab': 3, 'equip.cloth': 3, 'equip.armor': 3, 'equip.weapon': 3, 'eat.bite': 3,
  'eat.chew': 3, 'eat.swallow': 3, 'zombie.step': 3, 'zombie.moan': 3, 'zombie.attack': 3, 'zombie.claw': 3,
  'zombie.hurt': 3, 'zombie.death': 3, 'zombie.burst': 3, 'spit.gather': 3, 'spit.release': 3, 'spit.hit': 3,
};

const document = JSON.parse(fs.readFileSync(path.join(GAME, DOCUMENT), 'utf8'));
const read = ({path: name}) => fs.readFileSync(path.join(GAME, name));
const samples = document.cues.flatMap((cue) => cue.samples);
const real = (channel) => Float64Array.from(channel, (value) => value / 32768);
const stream = (bytes, {offset, length}) => qoa.decode(bytes.subarray(offset, offset + length));

const stored = read(document.bank);
const sounds = new Map(samples.map((sample) => [sample.id, real(stream(stored, sample).channels[0])]));
const loops = (entries, list) => entries.map((entry, index) => {
  const {channels, rate} = stream(read(entry), entry);
  return {entry, piece: list[index], rate, channels: channels.map(real)};
});
const tracks = loops(document.music, pieces);
const outdoors = loops(document.ambience, beds);

test('the effects in the game are the output of this tool', () => {
  const built = bank(effects());
  assert.deepEqual(document.cues, built.cues, 'AUDIO_GENERATED_STALE ' + DOCUMENT);
  assert.ok(stored.equals(built.bytes), 'AUDIO_GENERATED_STALE ' + BANK);
});

test('the outdoor beds in the game are the output of this tool', () => {
  const built = files([], [], ambience());
  for (const entry of document.ambience) {
    assert.ok(read(entry).equals(built.get(entry.path)), 'AUDIO_GENERATED_STALE ' + entry.path);
  }
});

test('the document describes the files', () => {
  assert.equal(document.id, 'generated-audio');
  for (const entry of [document.bank, ...document.music, ...document.ambience]) {
    const bytes = read(entry);
    assert.equal(bytes.length, entry.bytes, entry.path);
    assert.equal(hash(bytes), entry.sha256, 'AUDIO_GENERATED_STALE ' + entry.path);
    assert.equal(bytes.toString('latin1', 0, 4), 'RSRC', entry.path);
  }
  const named = [...samples, ...document.cues, ...document.music, ...document.ambience];
  assert.equal(new Set(named.map(({id}) => id)).size, named.length);
  let end = 0;
  for (const {id, offset, length, frames, sha256} of samples) {
    assert.ok(offset > end, 'order ' + id);
    end = offset + length;
    assert.equal(hash(stored.subarray(offset, end)), sha256, id);
    assert.equal(sounds.get(id).length, frames, id);
  }
  for (const {entry, piece, rate, channels} of [...tracks, ...outdoors]) {
    assert.equal(entry.id, piece.id);
    assert.equal(rate, entry.rate);
    assert.equal(channels.length, entry.channels);
    assert.equal(channels[0].length, entry.frames);
  }
  for (const {entry, rate, piece} of outdoors) assert.equal(entry.loopEnd - entry.loopStart, piece.seconds * rate);
  for (const {entry, piece} of tracks) {
    assert.equal(entry.loopEnd - entry.loopStart, piece.chords.length * piece.chordBars * piece.barSamples);
  }
  for (const {id, use, gain, pitch, spread} of document.cues) {
    assert.ok(use.length > 5 && gain > 0 && gain <= 1 && pitch >= 0 && pitch <= 0.2 && spread >= 0 && spread <= 0.4, id);
  }
});

test('every action of a character has its sound with enough variants', () => {
  const found = new Map(document.cues.map((cue) => [cue.id, cue.samples.length]));
  assert.deepEqual([...found.keys()].sort(), Object.keys(NEEDED).sort());
  for (const [id, least] of Object.entries(NEEDED)) assert.ok(found.get(id) >= least, id + ' has ' + found.get(id));
});

test('effects start and end in silence, do not clip and keep one loudness inside a cue', () => {
  for (const cue of cues) {
    for (let variant = 1; variant <= cue.count; variant++) {
      const id = cue.id + '.' + variant;
      const signal = sounds.get(id);
      const mean = signal.reduce((sum, value) => sum + value, 0) / signal.length;
      assert.ok(decibels(peak([signal])) < -1.5, 'peak ' + id);
      // The codec leaves noise 45 dB below full scale beside a hard attack.
      assert.ok(Math.abs(signal[0]) < 0.006 && Math.abs(signal.at(-1)) < 0.002, 'edge ' + id);
      assert.ok(Math.abs(mean) < 0.002, 'offset ' + id + ' ' + mean);
      assert.ok(Math.abs(shortLoudness([signal], 44100) - cue.loudness) < 0.4, 'loudness ' + id);
    }
  }
});

test('the variants of a cue differ', () => {
  const same = (left, right) => {
    const length = Math.min(left.length, right.length);
    let cross = 0;
    let first = 0;
    let second = 0;
    for (let index = 0; index < length; index++) {
      cross += left[index] * right[index];
      first += left[index] * left[index];
      second += right[index] * right[index];
    }
    return Math.abs(cross) / Math.sqrt(first * second);
  };
  for (const {samples: list} of document.cues) {
    for (let index = 1; index < list.length; index++) {
      const alike = same(sounds.get(list[index - 1].id), sounds.get(list[index].id));
      assert.ok(alike < 0.93, list[index].id + ' is like the one before: ' + alike.toFixed(3));
    }
  }
});

test('the music is quiet, soft and level', () => {
  for (const {entry, piece, rate, channels} of tracks) {
    const loudness = integrated(channels, rate);
    assert.ok(Math.abs(loudness - piece.loudness) < 0.3 && loudness > -23 && loudness < -20, entry.id + ' ' + loudness);
    assert.ok(decibels(truePeak(channels)) < -1.5, 'true peak ' + entry.id);
    assert.ok(balance(channels[0], rate).high < 0.001, 'sharp tones ' + entry.id);
    for (const channel of channels) {
      assert.ok(Math.abs(channel.reduce((sum, value) => sum + value, 0) / channel.length) < 0.0005, 'offset ' + entry.id);
    }
  }
});

test('the outdoor beds are quieter than the music and never fall silent', () => {
  for (const {entry, piece, rate, channels} of outdoors) {
    const loudness = integrated(channels, rate);
    assert.ok(Math.abs(loudness - piece.loudness) < 0.3 && loudness < -26, entry.id + ' ' + loudness);
    assert.ok(decibels(truePeak(channels)) < -9, 'true peak ' + entry.id);
    for (let start = 0; start + 2 * rate <= entry.loopEnd; start += 2 * rate) {
      const part = integrated(channels.map((channel) => channel.subarray(start, start + 2 * rate)), rate);
      assert.ok(part > loudness - 9 && part < loudness + 5, entry.id + ' at ' + start / rate + ' s: ' + part.toFixed(1));
    }
    for (const channel of channels) {
      assert.ok(Math.abs(channel.reduce((sum, value) => sum + value, 0) / channel.length) < 0.0005, 'offset ' + entry.id);
    }
  }
});

test('insects sing by night and not by day', () => {
  const [day, night] = outdoors.map(({rate, channels: [left]}) => {
    const size = 65536;
    const power = spectrum(left, rate, size);
    const band = (low, high) => {
      const from = Math.round(low * size / rate);
      const part = power.subarray(from, Math.round(high * size / rate));
      return part.reduce((sum, value) => sum + value, 0) / part.length;
    };
    return band(4000, 4800) / band(2000, 2800);
  });
  assert.ok(night > 20 && day < 2, 'night ' + night.toFixed(1) + ' day ' + day.toFixed(1));
});

test('the music and the outdoor beds repeat without a seam', () => {
  for (const {entry, channels} of [...tracks, ...outdoors]) {
    for (const channel of channels) {
      const at = (index) => channel[(index + entry.loopEnd) % entry.loopEnd];
      const bend = (index) => Math.abs(at(index + 1) - 2 * at(index) + at(index - 1));
      let usual = 0;
      for (let index = 1; index < entry.loopEnd - 1; index++) usual = Math.max(usual, bend(index));
      for (let index = -3; index <= 3; index++) assert.ok(bend(index) < usual * 0.6, 'seam ' + entry.id + ' ' + index);
      for (let index = entry.loopEnd; index < entry.frames; index++) {
        // The codec keeps the noise of a bed less exactly than a tone.
        const limit = document.music.includes(entry) ? 0.004 : 0.01;
        assert.ok(Math.abs(channel[index] - channel[index - entry.loopEnd]) < limit, 'tail ' + entry.id);
      }
    }
  }
});

test('the music plays the chords of the score, and its voices move in small steps', () => {
  const size = 16384;
  for (const {entry, piece, rate, channels: [left, right]} of tracks) {
    const span = piece.barSamples * piece.chordBars;
    const mono = left.map((value, index) => (value + right[index]) / 2);
    piece.chords.forEach((chord, index) => {
      const written = new Set([chord.bass, ...chord.voices, ...[...chord.piano, ...chord.bow].map(([, note]) => note)].map((note) => note % 12));
      let inside = 0;
      let all = 0;
      for (const share of [0.15, 0.35, 0.55, 0.75]) {
        const power = spectrum(mono, Math.floor((index + share) * span), size);
        for (let bin = 70; bin < 1300; bin++) {
          const note = 69 + 12 * Math.log2(bin * rate / size / 440);
          if (Math.abs(note - Math.round(note)) > 0.35) continue;
          all += power[bin];
          if (written.has(Math.round(note) % 12)) inside += power[bin];
        }
      }
      assert.ok(inside / all > 0.8, entry.id + ' chord ' + (index + 1) + ' ' + chord.name + ' ' + (inside / all).toFixed(2));
      const next = piece.chords[(index + 1) % piece.chords.length];
      chord.voices.forEach((note, voice) => {
        assert.ok(Math.abs(next.voices[voice] - note) <= 5, entry.id + ' voice leading after chord ' + (index + 1));
      });
    });
  }
});

test('the codec keeps a sound and reads what it writes', () => {
  const rng = random('codec');
  const channels = [0, 1].map(() => {
    let value = 0;
    return Int16Array.from({length: 12345}, () => {
      value = value * 0.97 + rng.signed() * 900;
      return Math.round(value);
    });
  });
  const {channels: decoded, rate} = qoa.decode(qoa.encode(channels, 24000));
  assert.equal(rate, 24000);
  channels.forEach((channel, index) => {
    let error = 0;
    let power = 0;
    channel.forEach((value, at) => {
      error += (value - decoded[index][at]) * (value - decoded[index][at]);
      power += value * value;
    });
    assert.ok(error / power < 0.01, 'channel ' + index);
  });
});

test('the sound code uses only arithmetic that every machine computes alike', () => {
  const list = (folder) => fs.readdirSync(folder, {withFileTypes: true}).flatMap((entry) => {
    const target = path.join(folder, entry.name);
    return entry.isDirectory() ? list(target) : [target];
  });
  for (const file of list(path.join(__dirname, 'lib'))) {
    const code = fs.readFileSync(file, 'utf8').replace(/\/\/.*$/gm, '');
    const found = code.match(/Math\.(?!abs|ceil|floor|max|min|round|sign|sqrt|trunc|imul)\w+|\*\*|Date\.|process\./);
    assert.equal(found, null, path.basename(file));
  }
});
