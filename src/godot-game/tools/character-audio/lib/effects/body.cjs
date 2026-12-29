'use strict';

// The survivor's body: cloth and gear while moving, breath at every effort, hurt, death and the fall.

const {bump, blend, grit, jerks, level, lowPass, outdoors, pink, place, ring, shape, silence, strike, sweep, swing, thump, varied,
  wander, white, RATE} = require('../synth.cjs');
const {curve, smooth} = require('../math.cjs');
const {SHAPES, air, growl} = require('../throat.cjs');
const {CONTACT, slide} = require('./steps.cjs');

const BUCKLE = [[1870, 0.012, 1], [2930, 0.016, 0.8], [4350, 0.011, 0.6], [6200, 0.007, 0.4]];

// Woven cloth rubbing and folding: soft hiss with tiny crackles, both following the speed of the movement.
function cloth(rng, seconds, speed, {bright = 1, heavy = 0} = {}) {
  const folds = wander(rng, seconds, 38, 0.6);
  const slow = wander(rng, seconds, 9, 0.35);
  const amount = (time) => speed(time) * folds(time) * slow(time);
  const rub = shape(sweep(pink(rng, seconds), (time) => (1900 + 1500 * speed(time)) * bright, () => 0.55, RATE), amount);
  const crackle = grit(rng, seconds, (time) => 1500 * speed(time) * slow(time),
    {low: 1100 * bright, high: 6800 * bright, short: 0.00025, long: 0.0012, contrast: 2.5});
  const puff = shape(lowPass(pink(rng, seconds), 380, RATE), (time) => speed(time) * slow(time));
  return blend(seconds, [[level(rub, 1), 0, 0.8], [level(crackle, 1), 0, 0.4], [level(puff, 1), 0, 0.12 + heavy]]);
}

// Loose metal and leather parts that knock together a few times.
function jingle(rng, seconds, count, modes = BUCKLE) {
  const target = silence(seconds + 0.12);
  for (let index = 0; index < count; index++) {
    const tick = level(ring(bump(rng.range(0.0003, 0.0008)), varied(rng, modes, 0.16), 0.1), 1);
    place(target, tick, rng.range(0, seconds), rng.range(0.25, 1));
  }
  return target;
}

const arc = (seconds, at) => swing(seconds, at, 2);

function rustle(rng) {
  const seconds = rng.range(0.2, 0.3);
  return cloth(rng, seconds, arc(seconds, rng.range(0.3, 0.5)));
}

function turnCloth(rng) {
  const seconds = rng.range(0.3, 0.38);
  const speed = (time) => Math.max(arc(seconds * 0.62, 0.45)(time), 0.6 * arc(seconds * 0.6, 0.4)(time - seconds * 0.4));
  return cloth(rng, seconds, speed, {heavy: 0.12});
}

function gear(rng) {
  const seconds = rng.range(0.2, 0.28);
  const leather = level(
    ring(jerks(rng, seconds, () => rng.range(55, 80), {jitter: 0.4}), [[430, 0.006, 1], [760, 0.005, 0.7], [1320, 0.004, 0.4]], seconds),
    1,
  );
  const bounce = level(thump(150, 105, 0.018, 0.004), 1);
  return outdoors(rng, blend(seconds + 0.12, [
    [cloth(rng, seconds, arc(seconds, 0.35), {bright: 0.8, heavy: 0.2}), 0, 0.55], [jingle(rng, seconds * 0.7, 4), 0.01, 0.2],
    [leather, 0, 0.13], [bounce, rng.range(0.02, 0.05), 0.35],
  ]), 0.03);
}

// Breath through the nose at rest.
const calm = (inward) => (rng) => {
  const seconds = inward ? rng.range(0.85, 1.05) : rng.range(1, 1.25);
  const envelope = inward
    ? (time) => smooth(time / (seconds * 0.45)) * smooth((seconds - time) / (seconds * 0.22))
    : (time) => smooth(time / (seconds * 0.2)) * smooth((seconds - time) / (seconds * 0.7));
  return air(rng, seconds, envelope, SHAPES.nose, SHAPES.nose, {size: inward ? 0.94 : 1.12, open: 0.18, flutter: 0.12});
};

// Breath through the open mouth while running.
const running = (inward) => (rng) => {
  const seconds = inward ? rng.range(0.3, 0.38) : rng.range(0.36, 0.46);
  const envelope = inward
    ? (time) => smooth(time / (seconds * 0.5)) * smooth((seconds - time) / (seconds * 0.2))
    : (time) => smooth(time / 0.035) * smooth((seconds - time) / (seconds * 0.82));
  return inward ? air(rng, seconds, envelope, SHAPES.heh, SHAPES.sip, {size: 0.97, open: 0.22})
    : air(rng, seconds, envelope, SHAPES.huh, SHAPES.huh, {size: 1.04, open: 0.24, dark: 3000});
};

// Exhausted panting: long, uneven, with a trace of voice in the throat.
const panting = (inward) => (rng) => {
  const seconds = inward ? rng.range(0.52, 0.66) : rng.range(0.62, 0.82);
  if (inward) {
    const envelope = (time) => smooth(time / (seconds * 0.55)) * smooth((seconds - time) / (seconds * 0.16));
    const gasp = air(rng, seconds, envelope, SHAPES.huh, SHAPES.sip, {size: 0.96, open: 0.2, flutter: 0.35});
    const catches = growl(rng, seconds, {
      pitch: (time) => 150 + 40 * time / seconds, envelope: (time) => envelope(time) * smooth((time - seconds * 0.5) / 0.1),
      from: SHAPES.heh, to: SHAPES.sip, breathy: 0.9, rough: {jitter: 0.06, shimmer: 0.35},
    });
    return blend(seconds, [[gasp], [catches, 0, 0.07]]);
  }
  const envelope = (time) => smooth(time / 0.05) * smooth((seconds - time) / (seconds * 0.85));
  const sigh = air(rng, seconds, envelope, SHAPES.huh, SHAPES.huh, {size: 1.05, open: 0.22, flutter: 0.4, dark: 2400});
  const drop = rng.range(96, 112);
  const voice = growl(rng, seconds, {
    pitch: (time) => drop - 22 * time / seconds, envelope: (time) => envelope(time) * curve(
      [[0, 1], [seconds * 0.4, 0.5], [seconds * 0.7, 0]], time,
    ),
    from: SHAPES.huh, to: SHAPES.huh, size: 1.05, breathy: 0.8, rough: {jitter: 0.05, shimmer: 0.3},
  });
  return blend(seconds, [[sigh], [voice, 0, 0.16]]);
};

// A short forced breath, "hff": the throat opens under pressure and the lips close the end.
function puffed(rng, {seconds, pitch, voice, hard, dark}) {
  const envelope = (time) => smooth(time / 0.012) * (time < seconds * 0.25 ? 1 : smooth((seconds - time) / (seconds * 0.75)));
  const burst = air(rng, seconds, envelope, SHAPES.huh, SHAPES.heh, {size: 1.03, open: 0.3, flutter: 0.3, dark});
  const lips = shape(
    sweep(white(rng, seconds), () => 3900, () => 0.6, RATE),
    (time) => envelope(time) * smooth((time - seconds * 0.35) / 0.06),
  );
  const throat = growl(rng, seconds, {
    pitch: (time) => pitch * (1 - 0.28 * smooth(time / seconds)), from: SHAPES.huh, to: SHAPES.heh, size: 1.04, breathy: 0.5,
    envelope: (time) => envelope(time) * smooth((seconds * 0.8 - time) / (seconds * 0.5)), rough: {jitter: 0.04, shimmer: 0.25, sub: 0.2},
  });
  const release = level(thump(210, 130, 0.012, 0.002), 1);
  return outdoors(
    rng,
    blend(seconds + 0.02, [[burst, 0, 1], [level(lips, 1), 0, dark / 15000], [throat, 0, voice], [release, 0, hard]]),
    0.04,
  );
}

const effort = (rng) => puffed(
  rng, {seconds: rng.range(0.17, 0.25), pitch: rng.range(112, 138), voice: rng.range(0.2, 0.4), hard: 0.2, dark: 2000},
);
const leap = (rng) => puffed(
  rng,
  {seconds: rng.range(0.15, 0.21), pitch: rng.range(125, 150), voice: rng.range(0.12, 0.25), hard: 0.14, dark: 2300},
);
const hurt = (rng) => puffed(
  rng, {seconds: rng.range(0.24, 0.38), pitch: rng.range(128, 165), voice: rng.range(0.9, 1.25), hard: 0.3, dark: 1300},
);

// Getting up: the breath is held and pressed out while the legs lift, "hhnf", and let go at the end.
function heaveUp(rng) {
  const seconds = rng.range(0.36, 0.48);
  const envelope = (time) => curve([[0, 0], [0.05, 0.45], [seconds * 0.5, 1], [seconds * 0.7, 0.75], [seconds, 0]], time)
    * smooth(time / 0.03) * smooth((seconds - time) / (seconds * 0.4));
  const push = air(rng, seconds, envelope, SHAPES.nose, SHAPES.huh, {size: 1.05, open: 0.22, flutter: 0.35, dark: 2200});
  const pitch = rng.range(100, 122);
  const strain = growl(rng, seconds, {
    pitch: (time) => pitch * (1 + 0.12 * smooth(time / (seconds * 0.5)) - 0.2 * smooth((time - seconds * 0.5) / (seconds * 0.5))),
    envelope: (time) => envelope(time) * smooth((seconds * 0.8 - time) / (seconds * 0.3)), from: SHAPES.ooh, to: SHAPES.huh,
    size: 1.05, breathy: 0.7, rough: {jitter: 0.05, shimmer: 0.3, sub: 0.2},
  });
  return outdoors(rng, blend(seconds + 0.02, [
    [push], [strain, 0, 0.3], [cloth(rng, seconds, arc(seconds, 0.45), {bright: 0.8}), 0, 0.14],
  ]), 0.04);
}

// The last breath: a broken push of air that fades into a rattle.
function lastBreath(rng) {
  const seconds = rng.range(1.3, 1.6);
  const envelope = (time) => smooth(time / 0.03) * curve([[0, 1], [0.22, 0.75], [0.6, 0.42], [seconds, 0]], time);
  const sigh = air(rng, seconds, envelope, SHAPES.aah, SHAPES.huh, {size: 1.05, open: 0.22, flutter: 0.45, dark: 1700});
  const pitch = rng.range(125, 145);
  const voice = growl(rng, seconds, {
    pitch: (time) => curve([[0, pitch], [0.3, pitch * 0.8], [0.8, pitch * 0.52], [seconds, pitch * 0.4]], time), envelope,
    from: SHAPES.aah, to: SHAPES.huh, size: 1.06, breathy: 0.7, rough: {jitter: 0.06, shimmer: 0.4, sub: 0.35},
  });
  return outdoors(rng, blend(seconds, [[sigh, 0, 0.7], [voice, 0, 0.6]]), 0.05);
}

// A body going down: knees, hip and trunk, then an arm, with cloth and gear.
function fall(rng) {
  const target = silence(1.2);
  const hits = [[0.02, 0.55], [rng.range(0.16, 0.22), 1], [rng.range(0.33, 0.42), 0.5]];
  for (const [at, weight] of hits) {
    const mass = level(shape(lowPass(pink(rng, 0.35), 330 + 160 * (1 - weight), RATE), strike(0.006, 0.05 * weight + 0.015)), 1);
    place(target, mass, at, 0.75 * weight);
    place(target, level(thump(118, 62, 0.045, 0.006, 0.3), 1), at, 0.5 * weight);
    place(target, CONTACT.ground(rng, 1, 0.4), at + 0.004, 0.5 * weight);
  }
  place(target, cloth(rng, 0.6, (time) => Math.max(arc(0.35, 0.5)(time), 0.7 * arc(0.3, 0.3)(time - 0.28)), {heavy: 0.2}), 0, 0.35);
  place(target, slide(rng, 'ground', 0.28, (time) => curve([[0, 0], [0.05, 1], [0.28, 0]], time)), hits[1][0] + 0.03, 0.22);
  place(target, jingle(rng, 0.3, 4), hits[1][0], 0.09);
  return outdoors(rng, target, 0.06);
}

// A living body thrown down: the back and hip land almost at once, an arm or a heel follows, and everything on the belt
// and in the pack knocks together. Shorter than the fall of the dead, which sinks to its knees first.
function thrown(rng) {
  const target = silence(0.62);
  const hits = [[0.012, 0.4], [rng.range(0.05, 0.07), 1], [rng.range(0.16, 0.21), 0.38]];
  for (const [at, weight] of hits) {
    const mass = level(shape(lowPass(pink(rng, 0.3), 380 + 180 * (1 - weight), RATE), strike(0.005, 0.034 * weight + 0.012)), 1);
    place(target, mass, at, 0.75 * weight);
    place(target, level(thump(126, 68, 0.034, 0.005), 1), at, 0.5 * weight);
    place(target, CONTACT.ground(rng, 1, 0.4), at + 0.003, 0.4 * weight);
  }
  const back = hits[1][0];
  place(target, cloth(rng, 0.3, arc(0.3, 0.3), {heavy: 0.15}), 0, 0.3);
  place(target, jingle(rng, 0.2, 6), back + 0.004, 0.17);
  const straps = jerks(rng, 0.2, () => rng.range(60, 85), {jitter: 0.4});
  place(target, level(ring(straps, [[430, 0.006, 1], [760, 0.005, 0.7], [1320, 0.004, 0.4]], 0.25), 1), back + 0.01, 0.13);
  return outdoors(rng, target, 0.06);
}

const cues = [
  {
    id: 'cloth.move', count: 6, loudness: -27, gain: 0.35, pitch: 0.1, spread: 0.3,
    use: 'Clothes while walking or moving an arm', make: rustle,
  },
  {id: 'cloth.turn', count: 5, loudness: -25, gain: 0.5, pitch: 0.08, spread: 0.25, use: 'Clothes when the body turns', make: turnCloth},
  {
    id: 'gear.move', count: 5, loudness: -24, gain: 0.5, pitch: 0.08, spread: 0.3,
    use: 'Belt, straps and pack while running or landing', make: gear,
  },
  {
    id: 'breath.calm.in', count: 4, loudness: -30, gain: 0.3, pitch: 0.04, spread: 0.2,
    use: 'Quiet breath through the nose, in', make: calm(true),
  },
  {
    id: 'breath.calm.out', count: 4, loudness: -31, gain: 0.3, pitch: 0.04, spread: 0.2,
    use: 'Quiet breath through the nose, out', make: calm(false),
  },
  {id: 'breath.run.in', count: 5, loudness: -25, gain: 0.42, pitch: 0.04, spread: 0.2, use: 'Breath of a runner, in', make: running(true)},
  {
    id: 'breath.run.out', count: 5, loudness: -24, gain: 0.46, pitch: 0.04, spread: 0.2, use: 'Breath of a runner, out',
    make: running(false),
  },
  {
    id: 'breath.tired.in', count: 5, loudness: -23, gain: 0.6, pitch: 0.04, spread: 0.15, use: 'Exhausted panting, in',
    make: panting(true),
  },
  {
    id: 'breath.tired.out', count: 5, loudness: -22, gain: 0.65, pitch: 0.04, spread: 0.15,
    use: 'Exhausted panting, out', make: panting(false),
  },
  {
    id: 'effort.strike', count: 6, loudness: -20, gain: 0.55, pitch: 0.05, spread: 0.2,
    use: 'Forced breath with a strike or a heavy lift', make: effort,
  },
  {id: 'effort.jump', count: 4, loudness: -21, gain: 0.5, pitch: 0.05, spread: 0.2, use: 'Forced breath at a jump', make: leap},
  {
    id: 'effort.rise', count: 5, loudness: -22, gain: 0.55, pitch: 0.05, spread: 0.2,
    use: 'A survivor pushes up from the ground', make: heaveUp,
  },
  {id: 'hurt', count: 6, loudness: -16, gain: 0.8, pitch: 0.05, spread: 0.12, use: 'A survivor is hit', make: hurt},
  {
    id: 'death.breath', count: 3, loudness: -17, gain: 0.8, pitch: 0.04, spread: 0.1,
    use: 'The last breath of a survivor', make: lastBreath,
  },
  {id: 'death.fall', count: 4, loudness: -16, gain: 0.85, pitch: 0.06, spread: 0.12, use: 'A body falls to the ground', make: fall},
  {
    id: 'fall.body', count: 5, loudness: -17.5, gain: 0.8, pitch: 0.06, spread: 0.12,
    use: 'A living body with its gear is thrown to the ground', make: thrown,
  },
];

module.exports = {BUCKLE, arc, cloth, cues, jingle, puffed};
