'use strict';

// Close combat: the air of a swing, what the blow lands on, and a weapon or armor that gives out.

const {RATE, blend, bubbles, bump, grit, jerks, level, lowPass, outdoors, pink, place, ring, rush, shape, silence, strike, sweep, swing,
  thump, varied, white} = require('../synth.cjs');
const {curve, smooth} = require('../math.cjs');
const {arc, cloth, jingle, puffed} = require('./body.cjs');

// How each weapon moves the air: seconds of the swing, the pitch at full speed, how sharp that pitch is, and the share
// of hiss. A thin blade whistles high and short, a club rolls low and long.
const WEAPONS = {
  fist: {seconds: 0.17, center: 760, quality: 0.8, hiss: 0.12, sleeve: 0.5, low: 0},
  knife: {seconds: 0.15, center: 2700, quality: 1.3, hiss: 0.3, sleeve: 0.28, low: 0},
  machete: {seconds: 0.23, center: 1700, quality: 1.5, hiss: 0.24, sleeve: 0.2, low: 0.14},
  club: {seconds: 0.29, center: 560, quality: 1.2, hiss: 0.1, sleeve: 0.2, low: 0.4},
  bat: {seconds: 0.26, center: 820, quality: 1.7, hiss: 0.12, sleeve: 0.16, low: 0.45},
};

// The right hand strikes across the body: fast, with the peak late. The left hand is slower, starts earlier from the
// far side, sounds a little lower and carries more sleeve.
function whoosh(rng, {center, quality, hiss, sleeve, low, seconds: usual}, hand) {
  const left = hand === 'left';
  const seconds = usual * (left ? 1.16 : 1) * rng.vary(0.07);
  const at = left ? rng.range(0.4, 0.48) : rng.range(0.56, 0.66);
  const speed = swing(seconds, at, left ? 1.7 : 2.2);
  const pitch = center * (left ? 0.84 : 1) * rng.vary(0.07);
  const layers = [
    [rush(rng, seconds, speed, {center: pitch, quality, hiss}), 0, 1],
    [cloth(rng, seconds * 0.8, arc(seconds * 0.8, left ? 0.35 : 0.5), {bright: left ? 0.85 : 1}), 0, sleeve * (left ? 1.4 : 1)],
  ];
  if (low > 0) layers.push([rush(rng, seconds, speed, {center: pitch * 0.33, quality: 2.4, hiss: 0, flutter: 0.2}), 0.006, low]);
  return outdoors(rng, blend(seconds + 0.02, layers), 0.03);
}

// The same weapon swung with the whole body: it needs longer to come round, moves more air further down, and the
// breath is pushed out just before it is fastest. The breath is dark and stays under the air of the weapon.
const heavy = ({seconds, center, quality, hiss, sleeve, low}) => ({
  seconds: seconds * 1.65, center: center * 0.66, quality, hiss: hiss * 0.8, sleeve: sleeve * 1.15, low: low + 0.3,
});
function heave(rng, weapon, hand) {
  const wide = heavy(WEAPONS[weapon]);
  const air = level(whoosh(rng, wide, hand), 1);
  const push = level(puffed(rng, {
    seconds: rng.range(0.2, 0.26), pitch: rng.range(98, 120), voice: rng.range(0.35, 0.55), hard: 0.12, dark: 900,
  }), 1);
  const fastest = wide.seconds * (hand === 'left' ? 0.5 : 0.6);
  return blend(Math.max(air.length / RATE, fastest + 0.24), [[air], [push, fastest - 0.06, 0.24]]);
}

// A leg thrown forward: wide trousers and little air, and no whistle.
const LEG = {seconds: 0.21, center: 430, quality: 0.8, hiss: 0.07, sleeve: 0.62, low: 0.3};

const slap = (rng, center, decay) => level(
  shape(sweep(white(rng, 0.12), () => center * rng.vary(0.02), () => 0.75, RATE), strike(0.0006, decay)), 1,
);
const meat = (rng, cutoff, decay) => level(shape(lowPass(pink(rng, decay * 8), cutoff, RATE), strike(0.002, decay)), 1);

const flesh = {
  fist: (rng) => blend(0.3, [
    [level(thump(rng.range(175, 205), 96, 0.02, 0.002), 1), 0, 0.27], [meat(rng, 1150, 0.019), 0, 0.62],
    [slap(rng, rng.range(1250, 1650), 0.0095), 0, 0.85], [cloth(rng, 0.12, arc(0.12, 0.2)), 0.004, 0.16],
  ]),
  blade: (rng) => {
    const length = rng.range(0.08, 0.11);
    const cut = shape(
      sweep(white(rng, length + 0.05), (time) => 5200 - 3300 * smooth(time / length), () => 1.1, RATE),
      strike(0.004, length * 0.38),
    );
    const wet = bubbles(rng, 0.2, (time) => 1400 * strike(0.012, 0.04)(time), {low: 500, high: 2600});
    return blend(0.34, [
      [level(cut, 1), 0, 0.6], [level(wet, 1), 0.012, 0.26], [meat(rng, 900, 0.022), 0.006, 0.6],
      [level(thump(160, 92, 0.02, 0.002), 1), 0.006, 0.26], [slap(rng, 2600, 0.004), 0.004, 0.3],
    ]);
  },
  blunt: (rng) => {
    const target = blend(0.42, [
      [level(thump(rng.range(135, 155), 70, 0.032, 0.002), 1), 0, 0.4], [meat(rng, 820, 0.03), 0, 0.8],
      [slap(rng, rng.range(950, 1250), 0.012), 0, 0.85],
    ]);
    // Bone gives way in two or three ticks.
    for (const at of [0.003, rng.range(0.008, 0.014), rng.range(0.018, 0.03)]) {
      const crack = ring(
        bump(0.0004),
        varied(rng, [[980, 0.004, 1], [1720, 0.0035, 0.9], [2750, 0.0028, 0.7], [4300, 0.002, 0.4]], 0.15), 0.05,
      );
      place(target, level(crack, 1), at, rng.range(0.25, 0.5));
    }
    return target;
  },
};

const padded = (rng) => blend(0.32, [
  [level(thump(142, 90, 0.02, 0.004), 1), 0, 0.34], [meat(rng, 560, 0.026), 0, 0.8],
  [cloth(rng, 0.18, arc(0.18, 0.14)), 0, 0.42], [slap(rng, 820, 0.008), 0, 0.24],
]);

// The sole of a boot against a clothed body: it pushes more than it strikes, so the thump is deep and nothing cracks.
const boot = (rng) => blend(0.3, [
  [level(thump(rng.range(118, 138), 66, 0.026, 0.003), 1), 0, 0.5], [meat(rng, 430, 0.026), 0, 0.85],
  [slap(rng, rng.range(560, 720), 0.009), 0, 0.3], [cloth(rng, 0.17, arc(0.17, 0.16), {bright: 0.7, heavy: 0.2}), 0.002, 0.34],
]);

// Leather, tape and boards worn as armor.
const HIDE = [
  [172, 0.014, 0.7], [268, 0.015, 0.9], [402, 0.012, 1], [633, 0.009, 0.8], [905, 0.007, 0.65], [1420, 0.005, 0.5],
  [2150, 0.003, 0.35],
];
const light = (rng) => blend(0.36, [
  [level(ring(bump(0.0011), varied(rng, HIDE, 0.08), 0.2), 1), 0, 0.85], [meat(rng, 520, 0.026), 0, 0.5],
  [slap(rng, 1900, 0.005), 0, 0.35], [jingle(rng, 0.12, 3), 0.012, 0.16], [cloth(rng, 0.16, arc(0.16, 0.2), {bright: 0.75}), 0.004, 0.16],
]);

// A sheet of steel strapped to a body: many tones that do not form a chord, cut short by what is under it.
const PLATE = [
  [284, 0.022, 0.4], [447, 0.03, 0.55], [691, 0.036, 0.65], [
    1013, 0.038, 0.75,
  ], [1466, 0.038, 0.85], [1790, 0.034, 0.7], [2087, 0.036, 0.95],
  [2741, 0.032, 1], [3190, 0.028, 0.8], [3633, 0.028, 0.95], [4790, 0.022, 0.9], [6310, 0.016, 0.7], [8120, 0.011, 0.5],
];
function plate(rng) {
  const hit = level(ring(bump(0.0004), varied(rng, PLATE, 0.07), 0.45), 1);
  const second = level(ring(bump(0.0006), varied(rng, PLATE.slice(2), 0.09), 0.3), 1);
  const scrape = shape(sweep(white(rng, 0.09), () => 4300, () => 1.6, RATE), strike(0.004, 0.02));
  return blend(0.5, [
    [hit, 0, 0.75], [second, rng.range(0.02, 0.045), 0.24], [level(scrape, 1), 0.002, 0.16], [meat(rng, 620, 0.022), 0, 0.36],
    [level(thump(155, 98, 0.018, 0.002), 1), 0, 0.24],
  ]);
}

const near = (make) => (rng) => outdoors(rng, make(rng), 0.06);

const SPLINTER = [[410, 0.009, 0.7], [760, 0.008, 0.9], [1180, 0.007, 1], [1830, 0.005, 0.9], [2790, 0.004, 0.7], [4300, 0.0025, 0.45]];
function snapWood(rng) {
  const target = silence(0.5);
  const ticks = [0.004, ...Array.from({length: 7}, () => rng.range(0.006, 0.075))];
  ticks.forEach((at, index) => {
    place(target, level(ring(bump(0.0004), varied(rng, SPLINTER, 0.16), 0.1), 1), at, index === 0 ? 0.8 : rng.range(0.12, 0.5));
  });
  const fibres = grit(rng, 0.22, (time) => 1500 * strike(0.004, 0.05)(time), {low: 900, high: 6500, short: 0.0003, long: 0.0025});
  place(target, level(fibres, 1), 0.004, 0.4);
  place(target, meat(rng, 700, 0.02), 0.003, 0.35);
  // A broken piece lands.
  place(target, level(ring(bump(0.0012), varied(rng, SPLINTER, 0.12), 0.12), 1), rng.range(0.24, 0.32), 0.16);
  return target;
}

function snapMetal(rng) {
  const blade = [[1240, 0.03, 0.6], [2210, 0.05, 0.9], [2930, 0.03, 0.6], [3470, 0.05, 1], [5120, 0.04, 0.9], [7300, 0.026, 0.6]];
  const target = silence(0.7);
  place(target, level(ring(bump(0.00025), varied(rng, PLATE, 0.1), 0.3), 1), 0.003, 0.7);
  place(target, level(ring(bump(0.00025), varied(rng, blade, 0.08), 0.5), 1), 0.006, 0.42);
  place(target, slap(rng, 3400, 0.004), 0.003, 0.5);
  place(target, level(ring(bump(0.0004), varied(rng, blade, 0.12), 0.3), 1), rng.range(0.22, 0.3), 0.15);
  place(target, level(ring(bump(0.0004), varied(rng, blade, 0.12), 0.3), 1), rng.range(0.33, 0.4), 0.09);
  return target;
}

// A wall of boards as wide as a room: every board answers low and loose, the nails work, and the wall next to the
// blow rattles after it. A swing that lands takes a few splinters.
const BOARDS = [
  [84, 0.075, 0.7], [127, 0.065, 1], [193, 0.052, 0.95], [281, 0.04, 0.8], [422, 0.03, 0.8], [655, 0.02, 0.65],
  [990, 0.013, 0.55], [1540, 0.008, 0.45], [2380, 0.005, 0.3],
];
function boards(rng) {
  const target = blend(0.62, [
    [level(ring(bump(0.0016), varied(rng, BOARDS, 0.09), 0.5), 1), 0, 0.85],
    [level(thump(rng.range(112, 128), 58, 0.05, 0.002), 1), 0, 0.5],
    [slap(rng, rng.range(1000, 1400), 0.009), 0, 0.5], [meat(rng, 600, 0.024), 0, 0.3],
  ]);
  const splinters = grit(rng, 0.12, (time) => 700 * strike(0.003, 0.025)(time), {low: 1100, high: 5200, short: 0.0003, long: 0.002});
  place(target, level(splinters, 1), 0.003, 0.14);
  let at = rng.range(0.055, 0.085);
  for (const amount of [0.24, 0.15, 0.09]) {
    place(target, level(ring(bump(0.001), varied(rng, BOARDS.slice(2), 0.14), 0.2), 1), at, amount * rng.vary(0.3));
    at += rng.range(0.035, 0.06);
  }
  return target;
}

// A wall of steel sheets on posts: a deep boom with a long uneven ring, and the edges of the sheets buzz.
const SHEETS = [
  [71, 0.13, 0.75], [112, 0.14, 0.95], [168, 0.13, 0.9], [251, 0.12, 0.8], [377, 0.11, 0.8], [529, 0.095, 0.75],
  [764, 0.08, 0.75], [1093, 0.065, 0.7], [1571, 0.05, 0.6], [2246, 0.04, 0.5], [3178, 0.028, 0.4], [4460, 0.018, 0.25],
];
function sheets(rng) {
  const boom = level(ring(bump(0.0012), varied(rng, SHEETS, 0.07), 0.85), 1);
  const target = blend(0.95, [
    [boom, 0, 0.85], [level(ring(bump(0.0006), varied(rng, PLATE.slice(0, 8), 0.1), 0.3), 1), 0, 0.22],
    [level(thump(rng.range(98, 112), 54, 0.045, 0.002), 1), 0, 0.4], [slap(rng, rng.range(1900, 2500), 0.005), 0, 0.35],
  ]);
  const buzz = jerks(rng, 0.3, (time) => 95 + 40 * smooth(time / 0.3), {jitter: 0.35, uneven: 0.9, width: 0.0006});
  const tone = rng.range(1400, 1900);
  const edge = shape(sweep(buzz, () => tone, () => 0.8, RATE), strike(0.02, 0.07));
  place(target, level(edge, 1), rng.range(0.018, 0.03), 0.13);
  return target;
}

// Cloth that tears: threads snap faster and faster.
function tear(rng) {
  const seconds = rng.range(0.28, 0.36);
  const threads = jerks(rng, seconds, (time) => 160 + 900 * smooth(time / seconds), {jitter: 0.5, uneven: 0.8, width: 0.0004});
  const rip = sweep(threads, (time) => 1700 + 1500 * time / seconds, () => 0.8, RATE);
  const hiss = shape(
    sweep(pink(rng, seconds), () => 3100, () => 0.6, RATE),
    (time) => curve([[0, 0], [0.03, 0.6], [seconds * 0.8, 1], [seconds, 0]], time),
  );
  return blend(seconds + 0.05, [
    [level(shape(rip, (time) => smooth(time / 0.02) * smooth((seconds - time) / 0.03)), 1), 0, 0.7], [level(hiss, 1), 0, 0.4],
    [cloth(rng, 0.2, arc(0.2, 0.3), {heavy: 0.2}), 0, 0.2],
  ]);
}

const GAINS = {fist: 0.6, knife: 0.62, machete: 0.7, club: 0.75, bat: 0.78};
const HEAVY_GAINS = {fist: 0.7, knife: 0.72, machete: 0.8, club: 0.84, bat: 0.86};
const LOUDNESS = {fist: -24, knife: -24, machete: -22, club: -20, bat: -20};

const swings = (make) => Object.keys(WEAPONS).flatMap((weapon) => ['right', 'left'].map((hand) => make(weapon, hand)));

const cues = swings((weapon, hand) => ({
  id: 'swing.' + weapon + '.' + hand, count: 3, loudness: LOUDNESS[weapon], gain: GAINS[weapon], pitch: 0.07, spread: 0.15,
  use: 'Air of a ' + weapon + ' strike with the ' + hand + ' hand', make: (rng) => whoosh(rng, WEAPONS[weapon], hand),
})).concat(swings((weapon, hand) => ({
  id: 'heavy.' + weapon + '.' + hand, count: 3, loudness: LOUDNESS[weapon] + 2, gain: HEAVY_GAINS[weapon], pitch: 0.06, spread: 0.12,
  use: 'Air and breath of a heavy ' + weapon + ' blow with the ' + hand + ' hand', make: (rng) => heave(rng, weapon, hand),
}))).concat([
  {
    id: 'kick.swing', count: 4, loudness: -23, gain: 0.6, pitch: 0.07, spread: 0.15, use: 'A leg swings for a shove',
    make: (rng) => whoosh(rng, LEG, 'right'),
  },
  {
    id: 'kick.hit', count: 5, loudness: -15.5, gain: 0.7, pitch: 0.07, spread: 0.12,
    use: 'The kick of a shove lands on a body', make: near(boot),
  },
  {
    id: 'hit.flesh.fist', count: 5, loudness: -15, gain: 0.75, pitch: 0.08, spread: 0.12, use: 'A fist lands on a body',
    make: near(flesh.fist),
  },
  {
    id: 'hit.flesh.blade', count: 5, loudness: -15, gain: 0.78, pitch: 0.07, spread: 0.12,
    use: 'A knife or machete cuts a body', make: near(flesh.blade),
  },
  {
    id: 'hit.flesh.blunt', count: 5, loudness: -13.5, gain: 0.85, pitch: 0.07, spread: 0.12,
    use: 'A club or bat lands on a body', make: near(flesh.blunt),
  },
  {id: 'hit.cloth', count: 4, loudness: -16, gain: 0.7, pitch: 0.08, spread: 0.12, use: 'A blow on thick clothes', make: near(padded)},
  {
    id: 'hit.armor.light', count: 5, loudness: -15, gain: 0.78, pitch: 0.06, spread: 0.12,
    use: 'A blow on improvised armor or a helmet', make: near(light),
  },
  {id: 'hit.armor.plate', count: 5, loudness: -15, gain: 0.78, pitch: 0.05, spread: 0.12, use: 'A blow on plated armor', make: near(plate)},
  {
    id: 'hit.wall.wood', count: 5, loudness: -14, gain: 0.85, pitch: 0.07, spread: 0.12,
    use: 'A blow on a wooden wall, tower or building', make: (rng) => outdoors(rng, boards(rng), 0.1),
  },
  {
    id: 'hit.wall.metal', count: 5, loudness: -14, gain: 0.8, pitch: 0.06, spread: 0.12,
    use: 'A blow on a wall or tower of steel sheets', make: (rng) => outdoors(rng, sheets(rng), 0.12),
  },
  {id: 'break.wood', count: 3, loudness: -15, gain: 0.85, pitch: 0.05, spread: 0.08, use: 'A club or bow breaks', make: near(snapWood)},
  {
    id: 'break.metal', count: 3, loudness: -15, gain: 0.8, pitch: 0.05, spread: 0.08,
    use: 'A knife, machete, bat or plate breaks', make: near(snapMetal),
  },
  {
    id: 'break.cloth', count: 3, loudness: -18, gain: 0.7, pitch: 0.06, spread: 0.1,
    use: 'Clothes, gloves or light armor tear', make: tear,
  },
]);

module.exports = {cues, meat, slap};
