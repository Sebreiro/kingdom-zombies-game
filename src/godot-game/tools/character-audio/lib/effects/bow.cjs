'use strict';

// The bow and its arrows: draw, let-down, release, flight past the listener, and what the arrow hits.

const {RATE, blend, bubbles, bump, grit, jerks, level, outdoors, pink, place, ring, rush, shape, silence, strike, sweep, thump, varied,
  wander, white} = require('../synth.cjs');
const {TAU, cos, curve, exp, sin, smooth} = require('../math.cjs');
const {arc, cloth} = require('./body.cjs');
const {CONTACT} = require('./steps.cjs');
const {meat, slap} = require('./melee.cjs');

const LIMB = [[310, 0.011, 1], [520, 0.012, 0.9], [835, 0.009, 0.7], [1290, 0.006, 0.45], [2050, 0.004, 0.25]];

// Wood and string under growing load: tiny slips that come faster and ring higher as the bow bends.
function creak(rng, seconds, load) {
  const slips = jerks(rng, seconds, (time) => 26 + 46 * load(time), {jitter: 0.55, uneven: 0.85, width: 0.0009});
  const wood = ring(slips, varied(rng, LIMB, 0.08), seconds);
  const groan = sweep(slips, (time) => 620 + 520 * load(time), () => 7, RATE);
  const fibre = sweep(pink(rng, seconds), (time) => 1500 + 1300 * load(time), () => 1.2, RATE);
  const uneven = wander(rng, seconds, 13, 0.5);
  shape(wood, (time) => (0.35 + 0.65 * load(time)) * uneven(time));
  shape(groan, (time) => (0.3 + 0.7 * load(time)) * uneven(time));
  shape(fibre, (time) => (0.4 + 0.6 * load(time)) * uneven(time));
  return blend(seconds, [[level(wood, 1), 0, 0.7], [level(groan, 1), 0, 0.5], [level(fibre, 1), 0, 0.2]]);
}

function draw(rng) {
  const seconds = 0.86;
  const load = (time) => smooth(time / 0.75);
  const sleeve = cloth(rng, 0.6, arc(0.6, 0.4), {bright: 0.9});
  const nock = level(ring(bump(0.0006), varied(rng, [[1450, 0.005, 1], [2380, 0.004, 0.7], [3700, 0.003, 0.4]], 0.08), 0.05), 1);
  const track = blend(seconds, [[creak(rng, seconds, load), 0, 0.85], [sleeve, 0, 0.3], [nock, 0.006, 0.4]]);
  return shape(track, (time) => smooth((seconds - time) / 0.05));
}

function letDown(rng) {
  const seconds = rng.range(0.32, 0.38);
  const load = (time) => 1 - smooth(time / (seconds * 0.9));
  return blend(seconds + 0.05, [
    [shape(creak(rng, seconds, load), (time) => smooth((seconds - time) / 0.1)), 0, 0.7], [cloth(rng, 0.26, arc(0.26, 0.5)), 0.04, 0.35],
    [level(ring(bump(0.002), [[136, 0.018, 0.6], [272, 0.016, 1], [411, 0.012, 0.8], [690, 0.008, 0.5]], 0.12), 1), seconds * 0.82, 0.13],
  ]);
}

// The string snaps straight, the limbs stop hard, the arrow leaves. `power` is 0 to 1.
function release(rng, power) {
  const target = silence(0.62);
  const tone = rng.range(98, 112) * (0.86 + 0.2 * power);
  const string = ring(bump(0.0009), [
    [tone, 0.045, 0.7], [tone * 2.02, 0.04, 1], [tone * 3.05, 0.03, 0.8], [
      tone * 4.11, 0.024, 0.55,
    ], [tone * 6.2, 0.016, 0.4], [tone * 9.4, 0.01, 0.25],
  ], 0.32);
  // The string buzzes against the limb while it settles.
  shape(string, (time) => 1 + 0.35 * cos(TAU * 46 * time) * exp(-time / 0.05));
  const limbs = ring(
    bump(0.0007),
    varied(rng, [[205, 0.018, 0.8], [392, 0.018, 1], [668, 0.013, 0.8], [1080, 0.009, 0.6], [1760, 0.006, 0.4]], 0.05),
    0.16,
  );
  place(target, level(string, 1), 0.004, 0.55);
  place(target, level(limbs, 1), 0.004, 0.7);
  place(target, slap(rng, 2300, 0.0045), 0.004, 0.32 + 0.12 * power);
  place(target, meat(rng, 900, 0.013), 0.004, 0.26);
  const seconds = 0.2 + 0.2 * power;
  const flight = rush(rng, seconds, (time) => curve([[0, 0.55], [0.015, 1], [seconds * 0.4, 0.6], [seconds, 0]], time),
    {center: 1900 + 1500 * power, quality: 1.2, hiss: 0.3, steep: 1.7});
  place(target, flight, 0.007, 0.09 + 0.12 * power);
  return outdoors(rng, target, 0.05);
}

// An arrow that passes close by: the pitch drops as it goes, the feathers flutter.
function flyBy(rng) {
  const seconds = rng.range(0.36, 0.46);
  const pass = seconds * rng.range(0.42, 0.5);
  const near = (time) => 1 / (1 + ((time - pass) / 0.045) * ((time - pass) / 0.045));
  const drop = (time) => 1.16 - 0.32 * smooth((time - pass + 0.05) / 0.1);
  const flutter = rng.range(95, 130);
  const air = sweep(white(rng, seconds), (time) => 3000 * drop(time), () => 2.2, RATE);
  const shaft = sweep(pink(rng, seconds), (time) => 1150 * drop(time), () => 1.6, RATE);
  const envelope = (time) => near(time) * smooth(time / 0.03) * smooth((seconds - time) / 0.08);
  shape(air, (time) => envelope(time) * (0.72 + 0.28 * sin(TAU * flutter * time)));
  shape(shaft, (time) => envelope(time) * (0.6 + 0.4 * sin(TAU * flutter * time + 1)));
  return blend(seconds, [[level(air, 1), 0, 0.8], [level(shaft, 1), 0, 0.5]]);
}

// The shaft keeps shaking after the head has stopped.
function quiver(rng, frequency, decay, amount) {
  const seconds = decay * 5;
  const shaft = ring(
    bump(0.0012),
    varied(rng, [[frequency, decay, 1], [frequency * 2.7, decay * 0.6, 0.7], [frequency * 5.3, decay * 0.35, 0.45]], 0.04),
    seconds,
  );
  return [level(shape(shaft, (time) => 0.65 + 0.35 * cos(TAU * 31 * time)), 1), 0.003, amount];
}

// The short knock of an arrowhead in a plank.
const PLANK = [[310, 0.011, 0.5], [590, 0.012, 0.9], [940, 0.01, 1], [1480, 0.007, 0.8], [2350, 0.005, 0.55], [3600, 0.003, 0.35]];

const land = {
  ground: (rng) => outdoors(rng, blend(0.42, [
    [CONTACT.ground(rng, 1, 0), 0, 0.75], [level(thump(190, 104, 0.016, 0.0015), 1), 0, 0.26], [slap(rng, 1500, 0.006), 0, 0.5],
    quiver(rng, rng.range(112, 134), 0.032, 0.12),
  ]), 0.05),
  wood: (rng) => outdoors(rng, blend(0.5, [
    [level(ring(bump(0.0006), varied(rng, PLANK, 0.12), 0.12), 1), 0, 0.8], [CONTACT.wood(rng, 1.1, 0), 0, 0.4],
    [slap(rng, 2900, 0.0035), 0, 0.45], [meat(rng, 1250, 0.01), 0, 0.3],
    [
      level(grit(rng, 0.06, (time) => 2200 * strike(0.001, 0.014)(time), {low: 1500, high: 6500, short: 0.0003, long: 0.0016}), 1),
      0.001, 0.2,
    ],
    quiver(rng, rng.range(150, 185), 0.036, 0.15),
  ]), 0.06),
  metal: (rng) => {
    const plate = [
      [930, 0.02, 0.5], [1710, 0.036, 0.7], [2140, 0.026, 0.5], [2660, 0.044, 0.9], [3310, 0.03, 0.6], [3980, 0.04, 1],
      [5640, 0.03, 0.8], [7900, 0.018, 0.5],
    ];
    const target = silence(0.62);
    place(target, level(ring(bump(0.00022), varied(rng, plate, 0.08), 0.4), 1), 0.002, 0.75);
    place(target, slap(rng, 4300, 0.0025), 0.002, 0.3);
    // The shaft clatters away.
    const shaft = [[520, 0.012, 0.8], [910, 0.011, 1], [1480, 0.008, 0.8], [2300, 0.005, 0.5]];
    for (const at of [rng.range(0.1, 0.14), rng.range(0.2, 0.25), rng.range(0.29, 0.34)]) {
      place(target, level(ring(bump(0.0007), varied(rng, shaft, 0.1), 0.1), 1), at, 0.3 * exp(-at / 0.2) * rng.range(0.7, 1.3));
    }
    return outdoors(rng, target, 0.06);
  },
  flesh: (rng) => outdoors(rng, blend(0.36, [
    [level(thump(190, 104, 0.017, 0.0015), 1), 0, 0.3], [meat(rng, 1050, 0.018), 0, 0.7], [slap(rng, 1750, 0.007), 0, 0.7],
    [level(bubbles(rng, 0.14, (time) => 1200 * strike(0.006, 0.03)(time), {low: 550, high: 2400}), 1), 0.006, 0.22],
    quiver(rng, rng.range(100, 118), 0.022, 0.09),
  ]), 0.05),
};

const cues = [
  {
    id: 'bow.draw', count: 4, loudness: -25, gain: 0.4, pitch: 0.05, spread: 0.12,
    use: 'The bow is drawn; 0.8 s to full draw, may be cut at any moment', make: draw,
  },
  {
    id: 'bow.letdown', count: 3, loudness: -26, gain: 0.35, pitch: 0.05, spread: 0.12,
    use: 'The string is let down without a shot', make: letDown,
  },
  {
    id: 'bow.release.weak', count: 4, loudness: -20, gain: 0.5, pitch: 0.05, spread: 0.12,
    use: 'A shot below half draw', make: (rng) => release(rng, 0.25),
  },
  {
    id: 'bow.release.full', count: 5, loudness: -17, gain: 0.62, pitch: 0.05, spread: 0.12,
    use: 'A shot at half draw or more', make: (rng) => release(rng, 1),
  },
  {
    id: 'arrow.pass', count: 4, loudness: -21, gain: 0.45, pitch: 0.08, spread: 0.2,
    use: 'An arrow flies past; it is nearest in the middle', make: flyBy,
  },
  {
    id: 'arrow.hit.ground', count: 5, loudness: -20, gain: 0.5, pitch: 0.07, spread: 0.15,
    use: 'An arrow sticks in the ground', make: land.ground,
  },
  {id: 'arrow.hit.wood', count: 5, loudness: -18, gain: 0.55, pitch: 0.06, spread: 0.15, use: 'An arrow sticks in wood', make: land.wood},
  {
    id: 'arrow.hit.metal', count: 5, loudness: -19, gain: 0.5, pitch: 0.06, spread: 0.15,
    use: 'An arrow strikes metal or stone and drops', make: land.metal,
  },
  {id: 'arrow.hit.flesh', count: 5, loudness: -17, gain: 0.58, pitch: 0.07, spread: 0.12, use: 'An arrow hits a body', make: land.flesh},
];

module.exports = {cues};
