'use strict';

// The melee strikes. A clip spans the attack interval and the blow lands early, at the contact time of its style,
// because the damage counts at the start of the interval: a short wind-up out of the guard, the blow, a follow-through
// and an unhurried return to the guard. Each hand has its own two motions per style, `a` and `b`, which alternate.
//
// Arm angles are world directions (0 down, 90 forward, 180 up). A swung weapon points 65 degrees further than the
// hand and a knife 20 degrees further. The body drives the blow: the rear foot turns, the pelvis and the shoulders
// turn into it, the front foot steps, and the head stays on the target.

const {ease, timeline} = require('./keys.cjs');

// When the blow lands, as a fraction of the clip.
const CONTACT = {punch: 0.18, thrust: 0.18, swing: 0.21};
// When the arm is drawn back farthest, as a fraction of the clip. A zombie that winds up comes slowly to this moment.
const DRAWN = {punch: 0.09, thrust: 0.08, swing: 0.09};
// How much later the left hand follows in a strike with both hands.
const FOLLOW = 0.35;

// The step of the front foot into the blow and back: lifted by `rise`, set down before the contact.
const step = (reach, contact, x, rise = 5) => [
  [0, {Bx: x, By: 0, Bt: 0}], [contact * 0.42, {By: rise, Bt: 8}], [contact * 0.9, {Bx: x + reach, By: 0, Bt: 0}],
  [0.56, {Bx: x + reach, By: 0, Bt: 0}], [0.67, {By: 4, Bt: -4}], [0.78, {Bx: x, By: 0, Bt: 0}],
];
// The rear foot turns on its ball while the hips drive through.
const drive = (contact, heel, x) => [
  [0, {Fx: x, Fy: 0, Ft: 0}], [contact, {Ft: -heel}], [0.4, {Ft: -heel * 0.8}],
  [0.66, {Ft: -4}], [0.8, {Fx: x, Fy: 0, Ft: 0}],
];

// Human strikes: each entry is [step reach, heel lift, keys]. Keys name only what differs from the guard.
function boxing(guard) {
  const back = (from, keys) => [[from, keys], [1, guard]];
  const g = guard;
  return {
    right: {
      // The cross: straight from the chin, shoulder and hip turning behind the fist, the left hand covering the jaw.
      punch_a: [12, 38, [
        [0, g], [0.065, {hipsX: -9, hipsY: 11, twist: -8, turn: -5, chest: 1, shF: 8, elF: 122, shB: 54, elB: 104}],
        [0.18, {hipsX: 9, hipsY: 12, hips: 8, spine: 8, chest: 6, twist: 12, turn: 5, shrug: 5, shF: 91, elF: 2, wrF: 0,
          shB: 34, elB: 128}],
        [0.25, {hipsX: 11, hipsY: 13, hips: 8, spine: 9, chest: 7, twist: 13, turn: 5, shF: 88, elF: 5, shB: 32,
          elB: 128}],
        [0.42, {hipsX: 5, hipsY: 11, twist: 2, turn: 1, chest: 5, shF: 40, elF: 92}],
        ...back(0.66, {hipsX: -3, hipsY: 9, hips: 3, spine: 5, chest: 4, shrug: 2, shF: 32, elF: 124, shB: 48,
          elB: 102}),
      ]],
      // The hook: the elbow comes up and the bent arm swings round with the whole trunk behind it.
      punch_b: [7, 48, [
        [0, g], [0.075, {hipsX: -10, hipsY: 14, hips: 0, spine: 2, chest: 0, twist: -11, turn: -5, shF: -30, elF: 82,
          foF: 0.1, shB: 56, elB: 108}],
        [0.13, {shF: 34, elF: 88, foF: 0.35, twist: 1}],
        [0.185, {hipsX: 8, hipsY: 9, hips: 6, spine: 7, chest: 9, twist: 14, turn: 6, shrug: 6, shF: 84, elF: 50,
          foF: 0.3, wrF: 8, shB: 30, elB: 132}],
        [0.29, {hipsX: 10, hipsY: 13, hips: 7, spine: 13, chest: 14, twist: 15, turn: 5, shF: 88, elF: 104, foF: 0.5,
          shrug: 4}],
        [0.46, {hipsX: 6, hipsY: 14, spine: 10, chest: 9, twist: 7, turn: 2, shF: 52, elF: 124, foF: 0.3}],
        ...back(0.72, {hipsX: -3, hipsY: 10, hips: 3, spine: 5, chest: 4, twist: -3, turn: -2, shrug: 2, shF: 34,
          elF: 120, foF: 0, wrF: 0, shB: 50, elB: 100}),
      ]],
      // Overhead chop: over the shoulder, down across the target, spent low beside the front knee.
      swing_a: [14, 40, [
        [0, g], [0.085, {hipsX: -10, hipsY: 4, hips: -2, spine: -4, chest: -6, twist: -9, turn: -4, shrug: 6, shF: 122,
          elF: 98, wrF: 12, shB: 64, elB: 62}],
        [0.15, {shF: 118, elF: 52, wrF: 2}],
        [0.21, {hipsX: 9, hipsY: 14, hips: 7, spine: 10, chest: 8, twist: 11, turn: 5, shrug: 3, shF: 80, elF: 12,
          wrF: -36, shB: 22, elB: 70}],
        [0.29, {hipsX: 13, hipsY: 20, hips: 10, spine: 15, chest: 12, twist: 13, shF: 32, elF: 10, wrF: -34, shB: -22,
          elB: 52}],
        [0.38, {hipsX: 13, hipsY: 22, hips: 10, spine: 16, chest: 13, twist: 12, turn: 5, shF: 4, elF: 22, wrF: -28,
          shB: -34, elB: 44, shrug: 0}],
        [0.58, {hipsX: 6, hipsY: 15, hips: 6, spine: 9, chest: 7, twist: 3, turn: 1, shF: -8, elF: 78, wrF: -14,
          shB: 6, elB: 64}],
        ...back(0.82, {hipsX: -4, hipsY: 9.5, hips: 3, spine: 5, chest: 4, twist: -4, turn: -2, shrug: 2, shF: 27,
          elF: 124, wrF: 0, shB: 46, elB: 98}),
      ]],
      // Backhand: the weapon is folded over the far shoulder and whips out flat, the trunk opening behind it.
      swing_b: [10, 20, [
        [0, g], [0.09, {hipsX: -4, hipsY: 14, hips: 5, spine: 8, chest: 10, twist: 12, turn: 5, shrug: 4, shF: 70,
          elF: 138, foF: 0.4, wrF: 26, shB: 24, elB: 90}],
        [0.15, {shF: 86, elF: 88, wrF: 0, foF: 0.25, twist: 8}],
        [0.21, {hipsX: 9, hipsY: 12, hips: 3, spine: 1, chest: -1, twist: -4, turn: -1, shrug: 3, shF: 92, elF: 8,
          wrF: -44, foF: 0, shB: -14, elB: 58}],
        [0.3, {hipsX: 11, hipsY: 10, hips: 1, spine: -3, chest: -6, twist: -12, turn: -5, shF: 112, elF: 6, wrF: -26,
          foF: 0.12, shB: -34, elB: 40}],
        [0.4, {hipsX: 9, hipsY: 9, hips: 0, spine: -3, chest: -6, twist: -13, turn: -5, shF: 122, elF: 26, wrF: -8,
          foF: 0.3, shB: -28, elB: 50}],
        [0.6, {hipsX: 2, hipsY: 10, hips: 2, spine: 2, chest: 1, twist: -8, turn: -3, shF: 74, elF: 98, wrF: 0,
          foF: 0.1, shB: 20, elB: 84}],
        ...back(0.82, {hipsX: -4, hipsY: 9, hips: 3, spine: 5, chest: 4, twist: -3, turn: -2, shrug: 2, shF: 38,
          elF: 118, foF: 0, shB: 48, elB: 98}),
      ]],
      // Low thrust: chambered at the hip, driven forward and up in a deep lunge.
      thrust_a: [24, 52, [
        [0, g], [0.065, {hipsX: -8, hipsY: 17, twist: -9, turn: -5, shF: -34, elF: 98, wrF: 6, shB: 58, elB: 92}],
        [0.18, {hipsX: 17, hipsY: 25, hips: 9, spine: 9, chest: 5, twist: 12, turn: 6, shrug: 1, shF: 70, elF: 5,
          wrF: -2, shB: 40, elB: 112}],
        [0.25, {hipsX: 19, hipsY: 25, hips: 9, spine: 10, chest: 6, twist: 13, shF: 73, elF: 5, wrF: 4, shB: 38,
          elB: 112}],
        [0.42, {hipsX: 8, hipsY: 17, hips: 6, spine: 7, twist: 2, turn: 0, shF: 6, elF: 94, wrF: 4}],
        ...back(0.7, {hipsX: -4, hipsY: 10, hips: 3, spine: 5, chest: 4, twist: -4, turn: -2, shrug: 2, shF: 24,
          elF: 122, wrF: 0, shB: 50, elB: 98}),
      ]],
      // Overhead stab: the blade goes up beside the head and comes down into the target.
      thrust_b: [13, 40, [
        [0, g], [0.08, {hipsX: -7, hipsY: 3, hips: -1, spine: -3, chest: -5, twist: -8, turn: -3, shrug: 7, shF: 136,
          elF: 82, wrF: -6, shB: 60, elB: 92}],
        [0.135, {shF: 128, elF: 48, wrF: -26}],
        [0.19, {hipsX: 9, hipsY: 14, hips: 7, spine: 11, chest: 9, twist: 11, turn: 5, shrug: 3, shF: 80, elF: 16,
          wrF: -48, shB: 26, elB: 116}],
        [0.27, {hipsX: 12, hipsY: 19, hips: 9, spine: 15, chest: 12, twist: 12, shF: 56, elF: 18, wrF: -48, shB: 14,
          elB: 108}],
        [0.46, {hipsX: 5, hipsY: 14, hips: 5, spine: 9, chest: 7, twist: 3, turn: 1, shF: 40, elF: 84, wrF: -10}],
        ...back(0.72, {hipsX: -4, hipsY: 9, hips: 3, spine: 5, chest: 4, twist: -3, turn: -2, shrug: 2, shF: 38,
          elF: 118, wrF: 0, shB: 50, elB: 98}),
      ]],
    },
    left: {
      // The jab: the lead hand snaps out with a short step while the right hand stays at the chin.
      punch_a: [16, 14, [
        [0, g], [0.05, {hipsX: -6, twist: -1, shB: 42, elB: 112, shF: 36, elF: 122}],
        [0.155, {hipsX: 8, hipsY: 11, hips: 5, spine: 6, chest: 3, twist: -13, turn: -5, shrug: 4, shB: 95, elB: 1,
          wrB: 0, shF: 32, elF: 131}],
        [0.2, {hipsX: 9, hipsY: 11, twist: -13, shB: 93, elB: 3, shF: 32, elF: 131}],
        [0.34, {hipsX: 6, hipsY: 10, twist: -5, turn: -3, shB: 56, elB: 88}],
        ...back(0.56, {hipsX: 0, hipsY: 9, hips: 3, spine: 5, chest: 4, twist: -3, turn: -2, shrug: 2, shB: 48,
          elB: 102, shF: 35, elF: 122}),
      ]],
      // The uppercut: drops under the guard, then the legs drive the fist up to the chin.
      punch_b: [6, 40, [
        [0, g], [0.1, {hipsX: -3, hipsY: 25, hips: 8, spine: 11, chest: 9, twist: 5, turn: 3, shrug: 0, look: 0,
          shB: -12, elB: 86, shF: 38, elF: 124}],
        [0.155, {shB: 28, elB: 92, twist: -3}],
        [0.21, {hipsX: 9, hipsY: 2, hips: 0, spine: -2, chest: -3, twist: -13, turn: -5, shrug: 7, look: 3, shB: 68,
          elB: 88, wrB: 10, shF: 20, elF: 126}],
        [0.29, {hipsX: 9, hipsY: 0, hips: -2, spine: -5, chest: -6, twist: -14, turn: -5, shrug: 8, shB: 96, elB: 86,
          wrB: 12, shF: 14, elF: 122}],
        [0.48, {hipsX: 3, hipsY: 7, hips: 2, spine: 3, chest: 2, twist: -8, shrug: 4, shB: 66, elB: 104, wrB: 0}],
        ...back(0.74, {hipsX: -4, hipsY: 10, hips: 3, spine: 5, chest: 4, twist: -3, turn: -2, shrug: 2, shB: 48,
          elB: 100, shF: 36, elF: 118}),
      ]],
      // Forehand sweep: the weapon trails low behind the body, then cuts flat across in front of it.
      swing_a: [16, 26, [
        [0, g], [0.09, {hipsX: -9, hipsY: 14, hips: 2, spine: 1, chest: 2, twist: 12, turn: 4, shrug: 0, shB: -46,
          elB: 34, wrB: -30, shF: 44, elF: 96}],
        [0.15, {shB: 14, elB: 22, wrB: -48, twist: 2}],
        [0.21, {hipsX: 9, hipsY: 15, hips: 5, spine: 8, chest: 7, twist: -11, turn: -4, shrug: 2, shB: 74, elB: 8,
          wrB: -52, shF: 14, elF: 84}],
        [0.29, {hipsX: 12, hipsY: 14, hips: 6, spine: 10, chest: 10, twist: -15, turn: -6, shB: 96, elB: 34, wrB: -26,
          foB: 0.25, shF: -10, elF: 72}],
        [0.38, {hipsX: 11, hipsY: 14, hips: 5, spine: 10, chest: 11, twist: -15, turn: -6, shB: 82, elB: 98, wrB: 4,
          foB: 0.45, shF: -20, elF: 66}],
        [0.6, {hipsX: 3, hipsY: 12, hips: 4, spine: 7, chest: 6, twist: -8, turn: -3, shB: 60, elB: 108, wrB: 6,
          foB: 0.2, shF: 14, elF: 100}],
        ...back(0.82, {hipsX: -4, hipsY: 9, hips: 3, spine: 5, chest: 4, twist: -3, turn: -2, shrug: 2, shB: 49,
          elB: 99, wrB: 0, foB: 0, shF: 34, elF: 117}),
      ]],
      // Rising blow: from a crouch the weapon comes up from the ground past the target and over the head.
      swing_b: [12, 34, [
        [0, g], [0.095, {hipsX: -5, hipsY: 29, hips: 10, spine: 15, chest: 12, twist: 7, turn: 3, shrug: -2, look: -2,
          shB: -30, elB: 26, wrB: -40, shF: 46, elF: 96}],
        [0.15, {shB: 14, elB: 14, wrB: -46, twist: -2, hipsY: 26}],
        [0.21, {hipsX: 8, hipsY: 12, hips: 3, spine: 3, chest: 1, twist: -12, turn: -5, shrug: 4, look: 2, shB: 80,
          elB: 8, wrB: -40, shF: 8, elF: 88}],
        [0.29, {hipsX: 9, hipsY: 2, hips: -1, spine: -4, chest: -7, twist: -14, turn: -5, shrug: 8, look: -4, shB: 138,
          elB: 16, wrB: -12, shF: -22, elF: 70}],
        [0.38, {hipsX: 7, hipsY: 2, hips: -2, spine: -4, chest: -7, twist: -13, turn: -5, shrug: 8, shB: 150, elB: 48,
          wrB: 6, shF: -24, elF: 66}],
        [0.6, {hipsX: 0, hipsY: 8, hips: 1, spine: 1, chest: 0, twist: -7, turn: -3, shrug: 5, look: 2, shB: 92,
          elB: 98, wrB: 6, shF: 14, elF: 100}],
        ...back(0.82, {hipsX: -5, hipsY: 10, hips: 3, spine: 5, chest: 4, twist: -3, turn: -2, shrug: 2, shB: 50,
          elB: 100, wrB: 0, shF: 36, elF: 118}),
      ]],
      // Jab stab: a quick straight stab at chest height from the lead hand.
      thrust_a: [20, 16, [
        [0, g], [0.05, {hipsX: -7, hipsY: 11, twist: 1, shB: 24, elB: 112, wrB: -12, shF: 36, elF: 122}],
        [0.155, {hipsX: 12, hipsY: 15, hips: 6, spine: 7, chest: 3, twist: -13, turn: -5, shrug: 3, shB: 87, elB: 3,
          wrB: -17, shF: 28, elF: 128}],
        [0.21, {hipsX: 13, hipsY: 15, twist: -13, shB: 86, elB: 4, wrB: -15, shF: 28, elF: 128}],
        [0.35, {hipsX: 7, hipsY: 12, twist: -5, turn: -3, shB: 38, elB: 92, wrB: -10}],
        ...back(0.6, {hipsX: -1, hipsY: 9, hips: 3, spine: 5, chest: 4, twist: -3, turn: -2, shrug: 2, shB: 46,
          elB: 102, wrB: 0, shF: 35, elF: 119}),
      ]],
      // Backhand slash: the blade is drawn back over the near shoulder and cuts outward as the trunk opens.
      thrust_b: [12, 22, [
        [0, g], [0.085, {hipsX: -3, hipsY: 13, hips: 4, spine: 8, chest: 9, twist: -13, turn: -4, shrug: 4, shB: 76,
          elB: 136, foB: 0.45, wrB: 14, shF: 24, elF: 112}],
        [0.14, {shB: 92, elB: 82, foB: 0.25, wrB: -4, twist: -6}],
        [0.19, {hipsX: 9, hipsY: 12, hips: 3, spine: 2, chest: 0, twist: 5, turn: 1, shrug: 2, shB: 92, elB: 8, foB: 0,
          wrB: -24, shF: 4, elF: 96}],
        [0.28, {hipsX: 11, hipsY: 14, hips: 2, spine: 0, chest: -2, twist: 11, turn: 4, shB: 66, elB: 10, wrB: -38,
          foB: 0.12, shF: -16, elF: 84}],
        [0.38, {hipsX: 8, hipsY: 13, hips: 2, spine: 1, chest: 0, twist: 9, turn: 3, shB: 42, elB: 42, wrB: -20,
          foB: 0.1}],
        ...back(0.7, {hipsX: -3, hipsY: 9, hips: 3, spine: 5, chest: 4, twist: -3, turn: -2, shrug: 2, shB: 46, elB: 98,
          wrB: 0, foB: 0, shF: 34, elF: 116}),
      ]],
    },
  };
}

// What a zombie does with empty hands: it throws its weight and the arms follow like dead weight, raking downward,
// swiping sideways and snatching. The head goes in with the bite.
function clawing(guard) {
  const g = {...guard, look: undefined, neck: 0, head: 0};
  const back = (from, keys) => [[from, keys], [1, g]];
  return {
    right: {
      punch_a: [16, 22, [
        [0, g], [0.09, {hipsX: -9, hipsY: 4, spine: -5, chest: -9, twist: -8, neck: -4, head: -8, shF: 142, elF: 46,
          wrF: 24, shB: 62, elB: 40}],
        [0.18, {hipsX: 13, hipsY: 14, hips: 7, spine: 12, chest: 10, twist: 11, neck: 5, head: -6, shF: 82, elF: 18,
          wrF: 6, shB: 40, elB: 44}],
        [0.27, {hipsX: 17, hipsY: 19, hips: 9, spine: 17, chest: 14, twist: 12, neck: 8, head: -12, shF: 26, elF: 14,
          wrF: -22, shB: 26, elB: 40}],
        [0.45, {hipsX: 13, hipsY: 17, hips: 7, spine: 13, chest: 9, twist: 6, neck: 2, head: 4, shF: -10, elF: 18,
          wrF: 6, shB: 44, elB: 30}],
        ...back(0.8, {hipsX: 0, hipsY: 8, hips: 2, spine: 3, chest: 2, twist: 0, neck: 0, head: 6, shF: 50, elF: 38,
          wrF: -12}),
      ]],
      punch_b: [10, 26, [
        [0, g], [0.09, {hipsX: -6, hipsY: 10, chest: -2, twist: -12, head: -4, shF: -42, elF: 26, wrF: 14, shB: 66,
          elB: 34}],
        [0.18, {hipsX: 9, hipsY: 12, hips: 5, spine: 6, chest: 8, twist: 12, neck: 4, head: -4, shF: 78, elF: 16,
          wrF: 30, foF: 0.1, shB: 34, elB: 40}],
        [0.28, {hipsX: 12, hipsY: 15, hips: 6, spine: 10, chest: 13, twist: 15, head: 6, shF: 102, elF: 62, wrF: 34,
          foF: 0.4, shB: 6, elB: 36}],
        [0.5, {hipsX: 8, hipsY: 13, spine: 8, chest: 8, twist: 9, head: 0, shF: 66, elF: 66, wrF: 4, foF: 0.15,
          shB: 28, elB: 34}],
        ...back(0.82, {hipsX: -1, hipsY: 8, hips: 2, spine: 3, chest: 2, twist: 0, head: 4, shF: 56, elF: 38, wrF: -12,
          foF: 0, shB: 68, elB: 28}),
      ]],
    },
    left: {
      punch_a: [20, 18, [
        [0, g], [0.08, {hipsX: -8, hipsY: 9, spine: -2, chest: -3, twist: 6, head: -4, shB: 124, elB: 74, wrB: 16,
          shF: 44, elF: 60}],
        [0.18, {hipsX: 15, hipsY: 14, hips: 8, spine: 11, chest: 7, twist: -13, neck: 6, head: -12, shB: 96, elB: 4,
          wrB: -18, shF: 74, elF: 20}],
        [0.26, {hipsX: 16, hipsY: 15, shB: 92, elB: 12, wrB: 34, head: -8, shF: 78, elF: 22}],
        [0.42, {hipsX: 9, hipsY: 13, hips: 5, spine: 6, chest: 5, twist: -5, neck: 8, head: 4, shB: 56, elB: 84,
          wrB: 36, shF: 52, elF: 60}],
        ...back(0.8, {hipsX: -1, hipsY: 7, hips: 2, spine: 3, chest: 2, twist: 0, neck: 0, head: 4, shB: 70, elB: 34,
          wrB: -10, shF: 56, elF: 36}),
      ]],
      punch_b: [12, 24, [
        [0, g], [0.09, {hipsX: -4, hipsY: 20, hips: 6, spine: 12, chest: 9, twist: 8, head: -14, shB: -58, elB: 20,
          wrB: -10, shF: 40, elF: 44}],
        [0.18, {hipsX: 10, hipsY: 12, hips: 4, spine: 5, chest: 4, twist: -12, head: -8, shB: 76, elB: 26, wrB: 24,
          shF: 24, elF: 36}],
        [0.28, {hipsX: 11, hipsY: 6, hips: 1, spine: -3, chest: -5, twist: -14, neck: -4, head: -8, shB: 128, elB: 36,
          wrB: 30, shF: 4, elF: 30}],
        [0.5, {hipsX: 6, hipsY: 9, hips: 2, spine: 2, chest: 1, twist: -7, neck: 0, head: 5, shB: 98, elB: 40, wrB: 0,
          shF: 36, elF: 34}],
        ...back(0.82, {hipsX: -2, hipsY: 7, spine: 3, chest: 2, twist: 0, head: 3, shB: 76, elB: 30, wrB: -16, shF: 56,
          elF: 34}),
      ]],
    },
  };
}

function strikes(spec, guard) {
  const human = spec.face === 'human';
  const table = boxing(human ? guard : {...guard, look: 2});
  if (!human) {
    const claws = clawing(guard);
    for (const side of ['right', 'left']) Object.assign(table[side], claws[side]);
  }
  const built = {};
  for (const side of ['right', 'left']) {
    for (const [name, [reach, heel, keys]] of Object.entries(table[side])) {
      const contact = CONTACT[name.split('_')[0]];
      const at = timeline([...keys, ...step(reach, contact, guard.Bx), ...drive(contact, heel, guard.Fx)]);
      built[side + '_' + name] = (t) => ({...guard, ...at(t)});
    }
  }

  // Both hands: the right blow in the first two thirds, the left one entering as the right arm comes back. The body
  // takes the sum of both motions and every arm its own.
  const both = (right, left) => {
    const first = built['right_' + right + '_a'];
    const second = built['left_' + left + '_a'];
    const arm = (pose, side) => ['sh', 'el', 'wr', 'fo'].map((key) => [key + side, pose[key + side] ?? 0]);
    return (t) => {
      const early = first(Math.min(1, t / 0.86));
      const late = second(Math.min(1, Math.max(0, (t - FOLLOW) / (1 - FOLLOW))));
      const pose = {...early};
      const share = ease((t - FOLLOW) / 0.12);
      for (const key of Object.keys(guard)) {
        if (typeof guard[key] !== 'number') continue;
        pose[key] = early[key] + (late[key] - guard[key]) * (key === 'Bx' ? 0.5 * share : 1);
      }
      // The left arm swings against the right blow before it strikes, so the body never freezes.
      const load = Math.max(0, Math.sin(Math.PI * Math.min(1, t / FOLLOW)));
      for (const [key, value] of arm(late, 'B')) pose[key] = value;
      pose.shB -= 18 * load;
      for (const [key, value] of arm(early, 'F')) pose[key] = value;
      return pose;
    };
  };
  for (const right of ['thrust', 'swing']) {
    for (const left of ['thrust', 'swing']) built['both_' + right + '_' + left] = both(right, left);
  }
  return built;
}

module.exports = {CONTACT, DRAWN, FOLLOW, strikes};
