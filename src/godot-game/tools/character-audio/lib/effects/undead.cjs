'use strict';

// The zombies: dragging feet, a damaged throat, the spitter and the bloater. The voice is built from vocal folds that close
// unevenly, breath that leaks through them, a long throat and fluid in it.

const {RATE, blend, bubbles, bump, grit, level, lowPass, outdoors, pink, place, ring, saturate, shape, silence, strike,
  sweep, thump, varied, wander, white} = require('../synth.cjs');
const {TAU, curve, sin, smooth} = require('../math.cjs');
const {SHAPES, air, growl} = require('../throat.cjs');
const {arc, cloth} = require('./body.cjs');
const {CONTACT, slide} = require('./steps.cjs');
const {meat, slap} = require('./melee.cjs');

function shuffle(rng) {
  const drag = rng.range(0.22, 0.32);
  return outdoors(rng, blend(drag + 0.3, [
    [slide(rng, 'ground', drag, (time) => curve([[0, 0], [0.05, 0.7], [drag * 0.75, 1], [drag, 0]], time)), 0, 0.6],
    [CONTACT.ground(rng, 1, 0.7), drag * 0.86, 0.7], [cloth(rng, drag, arc(drag, 0.5), {bright: 0.75}), 0, 0.16],
  ]));
}

// Fluid that rattles in the airway while the breath passes.
function rattle(rng, seconds, amount) {
  const pops = bubbles(rng, seconds, (time) => 130 * amount(time), {low: 240, high: 900, cycles: 2.2, sparse: 8});
  const flap = shape(sweep(pink(rng, seconds), () => 520, () => 1.4, RATE), (time) => {
    const beat = 0.5 + 0.5 * sin(TAU * (23 * time + 0.6 * sin(TAU * 1.7 * time)));
    return amount(time) * beat * beat * beat;
  });
  return blend(seconds, [[level(pops, 1), 0, 0.6], [level(flap, 1), 0, 0.6]]);
}

// One utterance. `pitch` and `loud` are [time share, value] points over its length.
function groan(
  rng, seconds,
  {pitch, loud, from, to, size = 1.14, breathy = 0.55, wet = 0.2, sub = 0.45, jitter = 0.05, drive = 1.6, hiss = 0.34, dark = 2200},
) {
  const drift = wander(rng, seconds, 5, 0.09);
  const throb = wander(rng, seconds, 8, 0.35);
  const envelope = (time) => curve(loud, time / seconds) * throb(time);
  const voice = growl(rng, seconds, {
    pitch: (time) => curve(pitch, time / seconds) * drift(time), envelope, from, to, size, breathy,
    move: (time) => smooth(time / seconds) + 0.25 * (throb(time) - 1), rough: {jitter, shimmer: 0.35, sub, open: 0.55},
  });
  saturate(voice, drive);
  const breath = air(rng, seconds, envelope, from, to, {size, open: 0.2, flutter: 0.4, dark});
  const chest = level(lowPass(Float64Array.from(voice), 300, RATE), 1);
  return outdoors(rng, blend(seconds, [
    [voice, 0, 0.8], [breath, 0, hiss], [chest, 0, 0.2], [rattle(rng, seconds, envelope), 0, wet],
  ]), 0.06);
}

function moan(rng) {
  const low = rng.range(68, 88);
  return groan(rng, rng.range(1.25, 2), {
    pitch: [[0, low * 0.86], [0.35, low * rng.range(1.12, 1.32)], [1, low * 0.74]],
    loud: [[0, 0], [0.18, 0.7], [0.45, 1], [0.75, 0.6], [1, 0]],
    from: SHAPES.ooh, to: rng.pick([SHAPES.aah, SHAPES.huh]), breathy: rng.range(0.5, 0.7), wet: rng.range(0.12, 0.26),
  });
}

function snarl(rng) {
  const high = rng.range(118, 150);
  return groan(rng, rng.range(0.5, 0.72), {
    pitch: [[0, high * 0.8], [0.25, high * 1.25], [1, high * 0.7]], loud: [[0, 0], [0.07, 1], [0.5, 0.85], [1, 0]],
    from: SHAPES.heh, to: SHAPES.aah, size: 1.08, breathy: 0.6, wet: 0.26, sub: 0.55, jitter: 0.09, drive: 2.6, hiss: 0.8, dark: 5000,
  });
}

function grunt(rng) {
  const high = rng.range(105, 135);
  return groan(rng, rng.range(0.24, 0.36), {
    pitch: [[0, high * 1.2], [1, high * 0.68]], loud: [[0, 0], [0.06, 1], [0.4, 0.7], [1, 0]],
    from: SHAPES.aah, to: SHAPES.huh, breathy: 0.55, wet: 0.34, sub: 0.5, jitter: 0.08, drive: 2.2, hiss: 0.5, dark: 3200,
  });
}

// Getting up: lower than the lunge, strained, and full of fluid that lay in the throat.
function rouse(rng) {
  const high = rng.range(88, 112);
  return groan(rng, rng.range(0.48, 0.62), {
    pitch: [[0, high * 0.78], [0.55, high * 1.2], [1, high * 0.8]], loud: [[0, 0], [0.12, 0.6], [0.5, 1], [0.75, 0.7], [1, 0]],
    from: SHAPES.ooh, to: SHAPES.heh, size: 1.12, breathy: 0.6, wet: 0.55, sub: 0.55, jitter: 0.08, drive: 2.2, hiss: 0.55, dark: 3000,
  });
}

function dying(rng) {
  const high = rng.range(108, 128);
  const seconds = rng.range(1.5, 1.95);
  return groan(rng, seconds, {
    pitch: [[0, high], [0.12, high * 1.15], [0.5, high * 0.6], [1, high * 0.34]],
    loud: [[0, 0], [0.03, 1], [0.3, 0.75], [0.7, 0.4], [1, 0]],
    from: SHAPES.aah, to: SHAPES.ooh, breathy: 0.6, wet: 0.42, sub: 0.5, jitter: 0.07, drive: 1.9,
  });
}

// Gathering the spit: the throat scrapes and fills.
function gather(rng) {
  const seconds = rng.range(0.42, 0.55);
  const amount = (time) => curve([[0, 0], [0.12, 0.7], [seconds * 0.85, 1], [seconds, 0]], time);
  const scrape = air(rng, seconds, amount, SHAPES.heh, SHAPES.ooh, {size: 1.1, open: 0.15, flutter: 0.5, dark: 2600});
  const flap = shape(Float64Array.from(scrape), (time) => 0.3 + 0.7 * smooth(0.5 + 0.9 * sin(TAU * (27 + 14 * time / seconds) * time)));
  return blend(seconds, [[flap, 0, 0.8], [rattle(rng, seconds, amount), 0, 0.5]]);
}

function spit(rng) {
  const seconds = 0.3;
  const jet = shape(sweep(white(rng, seconds), (time) => 3600 - 4200 * time, () => 0.9, RATE), strike(0.004, 0.045));
  const drops = bubbles(rng, seconds, (time) => 1500 * strike(0.004, 0.05)(time), {low: 700, high: 3200});
  const lips = level(thump(260, 120, 0.014, 0.0015), 1);
  return outdoors(
    rng,
    blend(seconds, [[level(jet, 1), 0, 0.7], [level(drops, 1), 0.004, 0.35], [lips, 0, 0.42], [meat(rng, 1300, 0.012), 0, 0.4]]),
    0.05,
  );
}

// A handful of slime lands and runs off.
function splat(rng) {
  const wet = bubbles(rng, 0.4, (time) => 1700 * strike(0.004, 0.055)(time), {low: 420, high: 2400});
  const drops = grit(
    rng, 0.45, (time) => 150 * smooth(time / 0.08) * smooth((0.45 - time) / 0.3),
    {low: 700, high: 2600, short: 0.001, long: 0.004, sparse: 20},
  );
  return outdoors(rng, blend(0.5, [
    [meat(rng, 950, 0.026), 0, 0.75], [slap(rng, 1500, 0.012), 0, 0.55], [level(wet, 1), 0.003, 0.42], [level(drops, 1), 0.05, 0.14],
    [level(thump(160, 90, 0.02, 0.002), 1), 0, 0.26],
  ]), 0.05);
}

// A little blood lands: a soft wet pat and two or three drops. It plays with most blows, so it has no crack and no hiss.
function spatter(rng) {
  const wet = bubbles(rng, 0.12, (time) => 900 * strike(0.005, 0.022)(time), {low: 480, high: 1700, cycles: 2.4});
  const target = blend(0.2, [[meat(rng, rng.range(700, 950), 0.013), 0, 0.6], [level(wet, 1), 0.002, 0.6]]);
  for (let drop = rng.pick([2, 3]); drop > 0; drop--) {
    place(target, meat(rng, rng.range(800, 1200), 0.006), rng.range(0.035, 0.12), rng.range(0.08, 0.2));
  }
  return outdoors(rng, target, 0.04);
}

// The swollen body of a bloater gives way: a dull blow from inside, a tear, a gush, and drops that rain down around it.
function burst(rng) {
  const seconds = 1.15;
  const wall = blend(0.3, [
    [level(thump(120, 48, 0.055, 0.003), 1), 0, 0.75], [meat(rng, 520, 0.05), 0.004, 0.8], [slap(rng, 900, 0.02), 0.006, 0.6],
  ]);
  const tear = shape(sweep(pink(rng, 0.3), (time) => 1500 - 2600 * time, () => 0.8, RATE), strike(0.006, 0.06));
  const gush = bubbles(rng, 0.8, (time) => 2300 * strike(0.02, 0.14)(time), {low: 220, high: 1500, cycles: 3.4});
  const stream = shape(
    sweep(pink(rng, 0.8), (time) => 900 - 500 * smooth(time / 0.6), () => 0.9, RATE),
    (time) => smooth(time / 0.03) * strike(0.03, 0.17)(time) * (0.6 + 0.4 * sin(TAU * (19 * time + sin(TAU * 3.1 * time)))),
  );
  const rain = place(silence(seconds), grit(
    rng, 0.95, (time) => 260 * smooth((time - 0.1) / 0.12) * smooth((0.9 - time) / 0.6),
    {low: 500, high: 2400, short: 0.0015, long: 0.006, sparse: 12},
  ));
  for (let drop = 0; drop < 5; drop++) place(rain, meat(rng, rng.range(700, 1300), 0.012), rng.range(0.22, 0.75), rng.range(0.25, 0.6));
  return outdoors(rng, blend(seconds, [
    [wall, 0, 0.8], [level(tear, 1), 0.004, 0.4], [level(gush, 1), 0.012, 0.6], [level(stream, 1), 0.01, 0.42], [level(rain, 1), 0, 0.24],
  ]), 0.06);
}

// Claws and teeth on clothes and skin.
function maul(rng) {
  const target = silence(0.34);
  const rake = shape(sweep(pink(rng, 0.14), (time) => 2400 - 6000 * time, () => 0.9, RATE), strike(0.008, 0.03));
  place(target, level(rake, 1), 0, 0.5);
  place(target, meat(rng, 1000, 0.022), 0.012, 0.7);
  place(target, slap(rng, 1350, 0.009), 0.012, 0.6);
  place(target, level(thump(170, 92, 0.02, 0.002), 1), 0.012, 0.3);
  const crack = ring(bump(0.0004), varied(rng, [[1050, 0.0035, 1], [1880, 0.003, 0.8], [3000, 0.002, 0.5]], 0.15), 0.05);
  place(target, level(crack, 1), rng.range(0.02, 0.04), 0.2);
  return outdoors(rng, target, 0.05);
}

const cues = [
  {
    id: 'zombie.step', count: 6, loudness: -25, gain: 0.6, pitch: 0.1, spread: 0.25,
    use: 'A dragged step; the contact is about 0.23 s after the start', make: shuffle,
  },
  {
    id: 'zombie.moan', count: 7, loudness: -20, gain: 0.55, pitch: 0.12, spread: 0.3,
    use: 'An idle or walking zombie, every 4 to 14 s', make: moan,
  },
  {id: 'zombie.attack', count: 6, loudness: -16, gain: 0.75, pitch: 0.1, spread: 0.15, use: 'A zombie lunges', make: snarl},
  {id: 'zombie.claw', count: 5, loudness: -15, gain: 0.75, pitch: 0.08, spread: 0.12, use: 'The lunge lands on a survivor', make: maul},
  {id: 'zombie.hurt', count: 6, loudness: -17, gain: 0.7, pitch: 0.12, spread: 0.15, use: 'A zombie is hit', make: grunt},
  {
    id: 'zombie.rise', count: 5, loudness: -18.5, gain: 0.65, pitch: 0.1, spread: 0.15,
    use: 'A zombie gets up from the ground', make: rouse,
  },
  {id: 'zombie.death', count: 5, loudness: -16.5, gain: 0.75, pitch: 0.1, spread: 0.12, use: 'A zombie dies', make: dying},
  {id: 'spit.gather', count: 3, loudness: -21, gain: 0.7, pitch: 0.06, spread: 0.12, use: 'The spitter draws up its spit', make: gather},
  {id: 'spit.release', count: 4, loudness: -18, gain: 0.75, pitch: 0.06, spread: 0.12, use: 'The spit leaves the mouth', make: spit},
  {id: 'spit.hit', count: 4, loudness: -17, gain: 0.75, pitch: 0.08, spread: 0.15, use: 'The spit lands', make: splat},
  {
    id: 'zombie.burst', count: 3, loudness: -15.5, gain: 0.8, pitch: 0.06, spread: 0.1,
    use: 'The body of an acid bloater bursts at its death', make: burst,
  },
  {id: 'blood.splat', count: 6, loudness: -25, gain: 0.42, pitch: 0.12, spread: 0.3, use: 'A little blood lands', make: spatter},
];

module.exports = {cues};
