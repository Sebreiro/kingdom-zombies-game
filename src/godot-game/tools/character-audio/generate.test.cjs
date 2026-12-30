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
  'step.metal.run': 5, 'step.metal.back': 5, 'step.grass.walk': 5, 'step.grass.run': 5, 'step.grass.back': 5,
  'step.leaves.walk': 5, 'step.leaves.run': 5, 'step.leaves.back': 5, 'step.gravel.walk': 5, 'step.gravel.run': 5,
  'step.gravel.back': 5, 'step.mud.walk': 5, 'step.mud.run': 5, 'step.mud.back': 5,
  'step.ash.walk': 5, 'step.ash.run': 5, 'step.ash.back': 5, 'jump.takeoff': 3, 'land.light': 3, 'land.heavy': 3, 'turn.scuff': 3,
  'turn.skid': 3, 'cloth.move': 3, 'cloth.turn': 3, 'gear.move': 3, 'breath.calm.in': 3, 'breath.calm.out': 3,
  'breath.run.in': 3, 'breath.run.out': 3, 'breath.tired.in': 3, 'breath.tired.out': 3, 'effort.strike': 3,
  'effort.jump': 3, hurt: 3, 'death.breath': 3, 'death.fall': 3, 'swing.fist.right': 3, 'swing.fist.left': 3,
  'swing.knife.right': 3, 'swing.knife.left': 3, 'swing.machete.right': 3, 'swing.machete.left': 3,
  'swing.club.right': 3, 'swing.club.left': 3, 'swing.bat.right': 3, 'swing.bat.left': 3, 'hit.flesh.fist': 3,
  'hit.flesh.blade': 3, 'hit.flesh.blunt': 3, 'hit.cloth': 3, 'hit.armor.light': 3, 'hit.armor.plate': 3,
  'hit.wall.wood': 3, 'hit.wall.metal': 3,
  'heavy.fist.right': 3, 'heavy.fist.left': 3, 'heavy.knife.right': 3, 'heavy.knife.left': 3, 'heavy.machete.right': 3,
  'heavy.machete.left': 3, 'heavy.club.right': 3, 'heavy.club.left': 3, 'heavy.bat.right': 3, 'heavy.bat.left': 3,
  'kick.swing': 3, 'kick.hit': 3, 'effort.rise': 3, 'fall.body': 3, 'zombie.rise': 3, 'blood.splat': 5,
  'break.wood': 3, 'break.metal': 3, 'break.cloth': 3, 'bow.draw': 3, 'bow.letdown': 3, 'bow.release.weak': 3,
  'bow.release.full': 3, 'arrow.pass': 3, 'arrow.hit.ground': 3, 'arrow.hit.wood': 3, 'arrow.hit.metal': 3,
  'arrow.hit.flesh': 3, 'bag.open': 3, 'bag.search': 3, 'bag.close': 3, 'pocket.open': 3, 'pocket.search': 3,
  'pocket.close': 3, 'hand.grab': 3, 'equip.cloth': 3, 'equip.armor': 3, 'equip.weapon': 3, 'eat.bite': 3,
  'eat.chew': 3, 'eat.swallow': 3, 'zombie.step': 3, 'zombie.moan': 3, 'zombie.attack': 3, 'zombie.claw': 3,
  'zombie.hurt': 3, 'zombie.death': 3, 'zombie.burst': 3, 'spit.gather': 3, 'spit.release': 3, 'spit.hit': 3,
  'camp.bell': 3, 'saw.stroke': 5, 'workshop.work': 3, 'forage.dig': 3,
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

// The sounds of a fight that this tool made without a listener: each is compared with the sound beside it.
const fight = (id) => {
  const cue = document.cues.find((entry) => entry.id === id);
  const each = cue.samples.map((sample) => {
    const signal = sounds.get(sample.id);
    let from = 0;
    for (let at = 0; at + 882 <= signal.length; at += 44) {
      if (stretch(signal, at / 44100, 0.02) > stretch(signal, from / 44100, 0.02)) from = at;
    }
    return {id: sample.id, seconds: signal.length / 44100, loudest: from / 44100 + 0.01, ...balance(signal, 44100)};
  });
  const mean = (field) => each.reduce((sum, one) => sum + one[field], 0) / each.length;
  // How loud the cue is in the game: its own loudness and its suggested volume.
  const loud = cues.find((entry) => entry.id === id).loudness + decibels(cue.gain);
  return {each, loud, seconds: mean('seconds'), centroid: mean('centroid')};
};

// The seconds to the loudest moment, which the fight subtracts from the drawn contact.
const LOUDEST = {
  'heavy.fist': 0.16, 'heavy.knife': 0.14, 'heavy.machete': 0.185, 'heavy.club': 0.27, 'heavy.bat': 0.235, 'kick.swing': 0.13,
  'fall.body': 0.07,
};

test('a heavy swing is longer, lower and louder than the swing of the same weapon and hand', () => {
  for (const weapon of ['fist', 'knife', 'machete', 'club', 'bat']) {
    for (const hand of ['right', 'left']) {
      const id = weapon + '.' + hand;
      const [usual, heavy] = [fight('swing.' + id), fight('heavy.' + id)];
      assert.ok(heavy.seconds > usual.seconds * 1.4, id + ' lasts ' + heavy.seconds.toFixed(3));
      assert.ok(heavy.centroid < usual.centroid * 0.9, id + ' centroid ' + heavy.centroid.toFixed(0));
      assert.ok(heavy.loud > usual.loud + 2 && heavy.loud < usual.loud + 5, id + ' level ' + heavy.loud.toFixed(1));
    }
  }
});

test('the loudest moment of the heavy swings, the kick and the thrown body lies where the fight expects it', () => {
  for (const {id} of document.cues) {
    const at = LOUDEST[id.replace(/\.(right|left)$/, '')];
    if (at === undefined) continue;
    for (const one of fight(id).each) assert.ok(Math.abs(one.loudest - at) < 0.045, one.id + ' at ' + one.loudest.toFixed(3));
  }
});

test('a kick lands dull, a thrown body falls shorter than a dead one, and blood stays far below the blow', () => {
  const [kick, cloth, thrown, dead, blood, flesh] = ['kick.hit', 'hit.cloth', 'fall.body', 'death.fall', 'blood.splat', 'hit.flesh.fist'].map(fight);
  assert.ok(Math.abs(kick.loud - cloth.loud) < 1.5 && kick.centroid < cloth.centroid * 0.7, 'kick ' + kick.centroid.toFixed(0));
  for (const one of kick.each) assert.ok(one.loudest < 0.035, one.id + ' at ' + one.loudest.toFixed(3));
  assert.ok(thrown.loud < dead.loud - 1 && thrown.seconds < dead.seconds * 0.7, 'thrown ' + thrown.seconds.toFixed(3));
  assert.ok(blood.loud < flesh.loud - 12 && blood.loud < cloth.loud - 10, 'blood ' + blood.loud.toFixed(1));
  for (const one of blood.each) assert.ok(one.seconds < 0.25 && one.centroid < 1300 && one.high < 0.01, one.id);
});

test('getting up is a breath for a person and a lower, longer snarl for a zombie, and fits the 0.6 s of getting up', () => {
  const [person, strike, zombie, lunge] = ['effort.rise', 'effort.strike', 'zombie.rise', 'zombie.attack'].map(fight);
  assert.ok(person.loud < strike.loud && person.seconds > strike.seconds * 1.5 && person.seconds < 0.6, 'person ' + person.seconds.toFixed(3));
  assert.ok(zombie.loud < lunge.loud - 2 && zombie.centroid < lunge.centroid * 0.8, 'zombie ' + zombie.centroid.toFixed(0));
  for (const one of zombie.each) assert.ok(one.seconds < 0.7, one.id + ' lasts ' + one.seconds.toFixed(3));
});

// The sounds of the camp at work. Nobody hears them before the creator does, so each one is measured here for what
// makes it the sound it is named after.
const campSounds = (id) => document.cues.find((cue) => cue.id === id).samples.map((sample) => [sample.id, sounds.get(sample.id)]);

// The level of a stretch of a sound in decibels.
const stretch = (signal, from, seconds) => {
  const start = Math.max(0, Math.round(from * 44100));
  const end = Math.min(signal.length, Math.round((from + seconds) * 44100));
  let sum = 0;
  for (let index = start; index < end; index++) sum += signal[index] * signal[index];
  return decibels(Math.sqrt(sum / Math.max(1, end - start)));
};

// The power between two frequencies in one window.
const between = (signal, start, size, low, high) => {
  const power = spectrum(signal, start, size);
  let sum = 0;
  for (let bin = Math.ceil(low * size / 44100); bin <= high * size / 44100 && bin < power.length; bin++) sum += power[bin];
  return sum;
};

// The seconds at which something is struck: the power between two frequencies jumps by `jump` decibels from one
// 23 ms window to the next but one, within `near` decibels of the loudest window, and nothing was struck in the 0.1 s
// before.
const struck = (signal, low, high, jump, near = 25) => {
  const hop = 512;
  const levels = [];
  for (let start = 0; start + hop < signal.length; start += hop) {
    levels.push(10 * Math.log10(between(signal, start, 1024, low, high) + 1e-12));
  }
  const top = Math.max(...levels);
  const found = [];
  levels.forEach((level, index) => {
    const before = Math.max(-120, ...levels.slice(Math.max(0, index - 4), Math.max(0, index - 1)));
    const fresh = found.length === 0 || index - found.at(-1) > 8;
    if (fresh && level > top - near && level - before >= jump) found.push(index);
  });
  return found.map((index) => index * hop / 44100);
};

test('the alarm bell is one bell: three blows, the tones of a cast bell, and a long ring', () => {
  const prime = 740;
  for (const [id, signal] of campSounds('camp.bell')) {
    const seconds = signal.length / 44100;
    assert.ok(seconds > 3 && seconds < 3.9, id + ' lasts ' + seconds.toFixed(2));
    const blows = struck(signal, 4500, 12000, 10);
    assert.equal(blows.length, 3, id + ' has blows at ' + blows.map((at) => at.toFixed(2)).join(' '));
    for (const gap of [blows[1] - blows[0], blows[2] - blows[1]]) assert.ok(gap > 0.25 && gap < 0.45, id + ' gap ' + gap.toFixed(2));
    // The ring after the last blow: nearly all of it lies on the hum, the prime, the minor third, the fifth and the
    // octave, and the minor third is there. That third is what tells a bell from a chime or a gong.
    const start = Math.round((blows[2] + 0.6) * 44100);
    const all = between(signal, start, 16384, 150, 8000);
    const tones = [0.5, 1, 1.2, 1.5, 2].map((tone) => between(signal, start, 16384, prime * tone * 0.985, prime * tone * 1.02) / all);
    assert.ok(tones.reduce((sum, share) => sum + share, 0) > 0.9, id + ' rings on ' + tones.map((share) => share.toFixed(3)).join(' '));
    for (const index of [0, 1, 2, 4]) assert.ok(tones[index] > 0.04, id + ' lacks tone ' + index + ': ' + tones[index].toFixed(3));
    // It rings long and dies away: a second after the last blow it is clearly there, and it keeps falling.
    const first = stretch(signal, blows[2] + 0.02, 0.1);
    const later = stretch(signal, blows[2] + 1, 0.1) - first;
    const last = stretch(signal, blows[2] + 1.8, 0.1) - first;
    assert.ok(later < -6 && later > -24, id + ' after 1 s: ' + later.toFixed(1));
    assert.ok(last < later - 4 && last > -40, id + ' after 1.8 s: ' + last.toFixed(1));
    const {centroid, low} = balance(signal, 44100);
    assert.ok(centroid > 700 && centroid < 1500 && low < 0.02, id + ' centroid ' + centroid.toFixed(0) + ' low ' + low.toFixed(3));
    // A blow is metal on metal: for a moment the high tones are there, and they do not rule, so the bell does not hurt.
    const clang = between(signal, 0, 2048, 2000, 5000) / between(signal, 0, 2048, 150, 12000);
    assert.ok(clang > 0.05 && clang < 0.16, id + ' share of the high tones in a blow: ' + clang.toFixed(3));
  }
});

test('the saw goes there and back inside one saw cycle, with a turn between, and rasps', () => {
  for (const [id, signal] of campSounds('saw.stroke')) {
    const seconds = signal.length / 44100;
    assert.ok(seconds > 0.6 && seconds < 0.77, id + ' lasts ' + seconds.toFixed(3));
    const levels = [];
    for (let at = 0; at + 0.02 <= seconds; at += 0.02) levels.push(stretch(signal, at, 0.02));
    const part = (from, to) => levels.slice(Math.round(from * levels.length), Math.round(to * levels.length));
    const there = Math.max(...part(0, 0.4));
    const turn = Math.min(...part(0.38, 0.62));
    const back = Math.max(...part(0.58, 1));
    const levelsText = id + ' there ' + there.toFixed(1) + ' turn ' + turn.toFixed(1) + ' back ' + back.toFixed(1);
    assert.ok(turn < there - 12 && turn < back - 12, levelsText);
    // The way down cuts. The way back only drags the teeth through the cut, so it is lighter, and it is still heard.
    assert.ok(there - back > 2 && there - back < 6, levelsText);
    // The saw picture is deepest at the half of its cycle of 0.8 s, so the turn lies there.
    const turned = (Math.round(0.38 * levels.length) + part(0.38, 0.62).indexOf(turn)) * 0.02 + 0.01;
    assert.ok(turned > 0.36 && turned < 0.44, id + ' turns at ' + turned.toFixed(2));
    // A stroke swells from nothing and ends in nothing, so one stroke after the other makes no click.
    assert.ok(levels[0] < there - 18 && levels.at(-1) < there - 18, id + ' edges ' + levels[0].toFixed(1) + ' ' + levels.at(-1).toFixed(1));
    const {centroid, low, high} = balance(signal, 44100);
    assert.ok(centroid > 1200 && centroid < 2400, id + ' centroid ' + centroid.toFixed(0));
    assert.ok(low < 0.25 && high < 0.15, id + ' low ' + low.toFixed(3) + ' high ' + high.toFixed(3));
    const rasp = between(signal, 0, 32768, 800, 4000) / between(signal, 0, 32768, 20, 20000);
    assert.ok(rasp > 0.4, id + ' rasp share ' + rasp.toFixed(3));
  }
});

test('the workbench has two mallet taps and a rasp stroke, each time in another order', () => {
  const orders = new Set();
  for (const [id, signal] of campSounds('workshop.work')) {
    const seconds = signal.length / 44100;
    assert.ok(seconds > 0.6 && seconds < 1, id + ' lasts ' + seconds.toFixed(3));
    const taps = struck(signal, 80, 320, 10, 12);
    assert.equal(taps.length, 2, id + ' has taps at ' + taps.map((at) => at.toFixed(2)).join(' '));
    // The stroke of the rasp is the longest stretch between or beside the taps; it is not silent.
    const gaps = [[0.02, taps[0] - 0.02], [taps[0] + 0.12, taps[1] - 0.02], [taps[1] + 0.12, seconds - 0.05]];
    const [from, to] = gaps.reduce((best, gap) => (gap[1] - gap[0] > best[1] - best[0] ? gap : best));
    orders.add(gaps.findIndex((gap) => gap[0] === from));
    assert.ok(to - from > 0.2, id + ' has no room for a stroke: ' + (to - from).toFixed(2));
    const middle = stretch(signal, (from + to) / 2 - 0.05, 0.1) - stretch(signal, 0, seconds);
    assert.ok(middle > -8, id + ' stroke level ' + middle.toFixed(1));
    const levels = [];
    for (let at = 0; at + 0.02 <= seconds; at += 0.02) levels.push(stretch(signal, at, 0.02));
    const crest = Math.max(...levels) - stretch(signal, 0, seconds);
    assert.ok(crest > 8, id + ' loudest moment over the whole: ' + crest.toFixed(1));
    const {centroid} = balance(signal, 44100);
    assert.ok(centroid > 900 && centroid < 2400, id + ' centroid ' + centroid.toFixed(0));
  }
  assert.equal(orders.size, 3, 'the three variants are three moments of the work');
});

test('the dig is soft: no knock, and crumbs fall after it', () => {
  for (const [id, signal] of campSounds('forage.dig')) {
    const seconds = signal.length / 44100;
    assert.ok(seconds > 0.45 && seconds < 0.75, id + ' lasts ' + seconds.toFixed(3));
    const levels = [];
    for (let at = 0; at + 0.02 <= seconds; at += 0.02) levels.push(stretch(signal, at, 0.02));
    // A knock puts its force into a moment; a hand in the soil spreads it.
    const crest = Math.max(...levels) - stretch(signal, 0, seconds);
    assert.ok(crest < 8, id + ' loudest moment over the whole: ' + crest.toFixed(1));
    // The hand goes into the soil, it does not hit it: the sound swells.
    assert.ok(levels[0] < Math.max(...levels) - 8, id + ' starts at ' + (levels[0] - Math.max(...levels)).toFixed(1));
    assert.ok(decibels(peak([signal])) < -9, id + ' peak ' + decibels(peak([signal])).toFixed(1));
    const tail = stretch(signal, seconds - 0.2, 0.15) - Math.max(...levels);
    assert.ok(tail < -8 && tail > -45, id + ' tail ' + tail.toFixed(1));
    const {centroid, low, high} = balance(signal, 44100);
    assert.ok(centroid > 1200 && centroid < 2800, id + ' centroid ' + centroid.toFixed(0));
    assert.ok(low > 0.04 && low < 0.45 && high < 0.1, id + ' low ' + low.toFixed(3) + ' high ' + high.toFixed(3));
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
