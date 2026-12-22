'use strict';

// The eight humanoid bodies as measurements. One survivor base and seven zombie variations share every formula, so a
// new body is a new entry here. Lengths are in rig pixels for scale 1 (a survivor is about 256 rig pixels tall);
// multipliers are relative to the survivor.

const {palette} = require('./draw.cjs');

const SURVIVOR = {
  scale: 1,
  legs: 1,
  arms: 1,
  torso: 1,
  limb: 1,
  depth: 1,
  belly: 0,
  chest: 0,
  hump: 0,
  head: 1,
  neckLength: 1,
  neckThick: 1,
  face: 'human',
  skin: '#c6946f',
  hair: '#3b2a20',
  eye: '#2a1c14',
  underwear: '#8a8d84',
  shorts: '#4b5661',
  // Rest-of-clip posture in degrees, added to every clip (forward lean is positive).
  posture: {spine: 0, chest: 0, neck: 0, head: 0, shoulder: 0, elbow: 0},
  // Gait numbers the clip generator reads.
  // stride and lift scale the steps, sway the trunk, limp the far leg (0 to 1); crouch lowers the pelvis by pixels,
  // arms scales the arm swing and reach holds the far arm out by degrees.
  gait: {stride: 1, lift: 1, sway: 1, limp: 0, crouch: 0, arms: 1, reach: 0},
};

const zombie = (overrides) => ({
  ...SURVIVOR,
  face: 'zombie',
  skin: '#8a9a78',
  hair: '#2c2a22',
  eye: '#d8d6b0',
  underwear: '#6f6a5c',
  shorts: '#4a4638',
  ...overrides,
  posture: {...SURVIVOR.posture, ...(overrides.posture ?? {})},
  gait: {...SURVIVOR.gait, ...(overrides.gait ?? {})},
});

const BODIES = [
  {...SURVIVOR, id: 'CH-01', file: 'ch01', label: 'Survivor'},
  zombie({
    id: 'CH-02', file: 'ch02', label: 'Shambler', limb: 0.92, depth: 0.95, hump: 4,
    posture: {spine: 10, chest: 9, neck: 14, head: -6, shoulder: 22, elbow: 18},
    gait: {stride: 0.84, lift: 0.36, sway: 2.2, limp: 0.55, crouch: 5, arms: 0.35, reach: 34},
  }),
  zombie({
    id: 'CH-03', file: 'ch03', label: 'Runner', skin: '#93a17c', limb: 0.84, depth: 0.86, legs: 1.05, arms: 1.04,
    posture: {spine: 14, chest: 8, neck: 4, head: -10, shoulder: 8, elbow: 30},
    gait: {stride: 1.02, lift: 1.05, sway: 1.5, limp: 0, crouch: 5, arms: 0.7, reach: 16},
  }),
  zombie({
    id: 'CH-04', file: 'ch04', label: 'Brute', skin: '#7f8f74', scale: 1.14, limb: 1.5, depth: 1.42, chest: 7,
    hump: 9, head: 0.9, neckThick: 1.5, neckLength: 0.7, arms: 1.08, legs: 0.94, belly: 5,
    posture: {spine: 8, chest: 10, neck: 10, head: -8, shoulder: 10, elbow: 22},
    gait: {stride: 0.86, lift: 0.6, sway: 1.8, limp: 0, crouch: 6, arms: 0.6, reach: 6},
  }),
  zombie({
    id: 'CH-05', file: 'ch05', label: 'Armored zombie', skin: '#84927a', limb: 1.12, depth: 1.12, chest: 2,
    posture: {spine: 5, chest: 4, neck: 8, head: -4, shoulder: 12, elbow: 14},
    gait: {stride: 0.82, lift: 0.6, sway: 1.5, limp: 0.12, crouch: 4, arms: 0.4, reach: 18},
  }),
  zombie({
    id: 'CH-06', file: 'ch06', label: 'Spitter', face: 'spitter', skin: '#9aa46e', limb: 0.86, depth: 0.9,
    neckLength: 1.5, neckThick: 1.25, hump: 6,
    posture: {spine: 12, chest: 12, neck: -4, head: -4, shoulder: 16, elbow: 26},
    gait: {stride: 0.8, lift: 0.55, sway: 1.8, limp: 0.25, crouch: 7, arms: 0.35, reach: 22},
  }),
  zombie({
    id: 'CH-07', file: 'ch07', label: 'Zombie archer', skin: '#8f9c80', limb: 0.9, depth: 0.92,
    posture: {spine: 6, chest: 5, neck: 8, head: -4, shoulder: 8, elbow: 12},
    gait: {stride: 0.86, lift: 0.65, sway: 1.5, limp: 0.15, crouch: 4, arms: 0.45, reach: 10},
  }),
  zombie({
    id: 'CH-08', file: 'ch08', label: 'Acid bloater', face: 'bloater', skin: '#93a070', limb: 1.3, depth: 1.25,
    belly: 30, chest: 6, legs: 0.9, neckThick: 1.5, neckLength: 0.6, head: 1.04,
    posture: {spine: -4, chest: 4, neck: 8, head: -2, shoulder: 14, elbow: 10},
    gait: {stride: 0.72, lift: 0.5, sway: 2.4, limp: 0, crouch: 4, arms: 0.45, reach: 12},
  }),
];

// Joint positions of the rest pose: standing upright, arms hanging, facing right. y is negative upward and the
// ground is y = 0. The far ("back") limbs sit a few pixels behind the near ones for depth.
function joints(spec) {
  const s = spec.scale;
  const ankle = [-3 * s, -10 * s];
  const knee = [1 * s, ankle[1] - 59 * s * spec.legs];
  const hip = [0, knee[1] - 61 * s * spec.legs];
  const hips = [0, hip[1] - 2 * s];
  const spine = [-1 * s, hips[1] - 26 * s * spec.torso];
  const chest = [-1 * s, spine[1] - 26 * s * spec.torso];
  const neck = [0, chest[1] - 28 * s * spec.torso];
  const head = [2 * s, neck[1] - 12 * s * spec.neckLength];
  const shoulder = [-1 * s, neck[1] + 7 * s];
  const elbow = [-2 * s, shoulder[1] + 44 * s * spec.arms];
  const wrist = [0, elbow[1] + 40 * s * spec.arms];
  const back = [-4 * s, -1 * s];
  return {
    scale: s, ankle, knee, hip, hips, spine, chest, neck, head, shoulder, elbow, wrist, back,
    // Where the backpack hangs on the back, and the hinge of its flap measured from there: the edge
    // that points away from the body when the pack hangs in front of it.
    pack: [chest[0] - 16 * s * spec.depth, neck[1] + 8 * s], flap: [39 * s, 4 * s],
    top: head[1] - 33 * s * spec.head,
    handTip: [wrist[0] + 2 * s, wrist[1] + 23 * s],
    toe: [ankle[0] + 26 * s * Math.sqrt(spec.limb), 0],
  };
}

function tones(spec) {
  return {
    skin: palette(spec.skin),
    hair: palette(spec.hair, {light: 0.18, dark: 0.4}),
    underwear: palette(spec.underwear),
    shorts: palette(spec.shorts),
  };
}

module.exports = {BODIES, joints, tones};
