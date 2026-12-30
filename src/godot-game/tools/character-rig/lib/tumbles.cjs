'use strict';

// Thrown down and up again. Three falls end on the back and two on the face; every fall of a side ends in exactly the
// pose from which both ways up of that side start, so the game can put any two of them together.
//
// A pose names the bend of the trunk, where the feet and the hands are, and how high the pelvis is. The ground does
// the rest: nothing of the trunk goes into it, and as far as `rest` says the trunk lies on it. So a thin runner and
// the round bloater both lie on the ground and do not hover over it. Besides the channels of solve.cjs a pose holds:
//   Fx, Bx  the place of the ankle itself, once the toes point far down: a foot that lies does not stand on them
//   up      how high the pelvis is over the ground, in pixels of a survivor
//   rest    0 to 1: the trunk lies on the ground as far as this
//   nod     0 to 1: the head sinks to the ground as far as this
// Arm angles are measured from the chest, because the chest turns over. All times are seconds.

const {ankleOf, blank} = require('./pose.cjs');
const {clamp, timeline} = require('./keys.cjs');
const {silhouette} = require('./silhouette.cjs');

const FALL = 0.8;
const RISE = 0.6;
const DEGREE = 180 / Math.PI;
// What a hand may hold, as [length, how far it points beyond the hand, how far its tip may go into the ground]: a bat
// or another swung weapon, and a knife, which may stick in the soil a little.
const HELD = [[92, 65, 0], [38, 20, 5]];
// How far the trunk may tip and the head may bend to find the ground, in degrees.
const TIP = 16;
const NOD = 38;
// How a body lies over a belly as big as that of the bloater, in degrees: the pelvis sinks behind it, the back is
// round, and the chest comes down in front of it.
const DRAPE = {hips: -13, spine: 8, chest: 18, neck: 14, head: -24};
const BIG = 30;
// How near the ground counts as on it, in pixels of a survivor, and how short an arm may be drawn that props the body.
const TOUCH = 1;
const PROPPED = 0.6;

// Flat on the back: the near knee stands up, the far leg is stretched, one arm lies at the side, one over the head.
const BACK = {
  hipsX: -52, up: 18, rest: 1, nod: 1, limp: 1, hips: -88, spine: 0, chest: 0, neck: 0, head: 0, twist: 0, turn: 0,
  shrug: 0, Fx: 26, Fy: 0, Ft: 6, Bx: 62, By: 0, Bt: 62, 'F@soil': 1, soilFx: -66, soilFy: 0, whF: 36, shF: 14,
  elF: 14, foF: 0, 'B@soil': 1, soilBx: -204, soilBy: 0, whB: -138, shB: 152, elB: 22,
};

// Flat on the face: the near hand lies beside the shoulder, the far arm is stretched out past the head.
const FACE = {
  hipsX: 40, up: 20, rest: 1, nod: 1, limp: 1, hips: 89, spine: 0, chest: 0, neck: -6, head: -16, twist: 0, turn: 0,
  shrug: 0, Fx: -84, Fy: 0, Ft: -138, Bx: -78, By: 0, Bt: -128, 'F@soil': 1, soilFx: 166, soilFy: 0, whF: 36, shF: 120,
  elF: 60, foF: 0.5, 'B@soil': 1, soilBx: 196, soilBy: 0, whB: 36, shB: 150, elB: 20,
};

function tumbles(spec, J, solver, guard) {
  const human = spec.face === 'human';
  const height = -J.hips[1] / spec.scale;
  const arms = human ? {shF: 48, elF: 118, shB: 62, elB: 98} : {shF: 44, elF: 18, shB: 60, elB: 12};
  // On guard, in the words of this module.
  const standing = {
    hipsX: guard.hipsX, up: height / spec.legs - guard.hipsY, rest: 0, nod: 0, limp: 0, hips: guard.hips,
    spine: guard.spine, chest: guard.chest, neck: -4, head: -5, twist: guard.twist, turn: guard.turn,
    shrug: guard.shrug, Fx: guard.Fx, Fy: 0, Ft: 0, Bx: guard.Bx, By: 0, Bt: 0, 'F@soil': 0, 'B@soil': 0, foF: 0,
    wrF: 0, ...arms,
  };
  const free = {'F@soil': 0, 'B@soil': 0};
  const put = grounded(spec, J, solver, height);
  const clip = (keys) => {
    const at = timeline(keys);
    const length = keys.at(-1)[0];
    return smooth((t) => put({...blank(), air: true, ...at(t)}), length, length === RISE, put.clear);
  };

  return {
    // Straight back: the chest is hit, the heels stay, and the body goes over them like a felled tree.
    fall_back_a: clip([
      [0, {...standing, soilFx: BACK.soilFx, soilBx: BACK.soilBx, soilFy: 0, soilBy: 0, whF: 70, whB: -60}],
      [0.08, {hipsX: -12, up: 122, hips: -9, spine: -7, chest: -13, neck: 5, head: 8, shrug: 5, shF: 70, elF: 44,
        shB: 88, elB: 36, Fx: -20, Bx: 18, Ft: 4, Bt: 24}],
      [0.2, {hipsX: -34, up: 98, hips: -34, spine: -4, chest: -8, neck: 12, head: 16, shF: 96, elF: 18, shB: 124,
        elB: 14, Fx: 2, Fy: 0, Ft: 26, Bx: 34, By: 6, Bt: 44, limp: 0.3, ...free}],
      [0.31, {hipsX: -50, up: 54, hips: -64, spine: 2, chest: 0, neck: 16, head: 20, shF: 74, elF: 16, shB: 132,
        elB: 16, Fx: 28, Fy: 14, Ft: 46, Bx: 58, By: 26, Bt: 66, rest: 0, limp: 0.8, ...free}],
      [0.39, {hipsX: -54, up: 20, hips: -86, spine: 2, chest: 2, neck: 8, head: 10, rest: 1, nod: 0, shF: 42, elF: 12,
        shB: 140, elB: 20, Fx: 34, Fy: 30, Ft: 52, Bx: 62, By: 44, Bt: 82, limp: 1, shrug: 2, ...free}],
      [0.46, {hipsX: -54, rest: 0.75, up: 24, hips: -86, neck: -2, head: -4, nod: 1, Fx: 33, Fy: 26, Bx: 63, By: 34,
        shF: 22, shB: 150, 'F@soil': 0.9, 'B@soil': 0.9}],
      [0.54, {rest: 1, up: 20, hips: -87, neck: 3, head: 4, nod: 0.7, Fx: 28, Fy: 0, Ft: 10, By: 3, Bt: 66,
        'F@soil': 1, 'B@soil': 1}],
      [0.62, {By: 5, Fx: 27, Ft: 6, neck: 0, head: 0, nod: 1}], [0.72, BACK], [FALL, BACK],
    ]),
    // Over one shoulder: the blow turns the body, it goes down over the near hip, and the legs fly over it.
    fall_back_b: clip([
      [0, {...standing, soilFx: -60, soilBx: BACK.soilBx, soilFy: 0, soilBy: 0, whF: 40, whB: -60}],
      [0.08, {hipsX: -8, up: 112, hips: 0, spine: 4, chest: 6, neck: 8, head: 10, twist: 14, turn: 6, shrug: 4,
        shF: -14, elF: 40, shB: 66, elB: 50, Fx: -24, Ft: 0, Bx: 16, By: 4, Bt: 16}],
      [0.2, {hipsX: -30, up: 70, hips: -20, spine: 8, chest: 10, neck: 8, head: 8, twist: 17, turn: 7, shF: 6, elF: 52,
        shB: 92, elB: 26, Fx: -4, Fy: 0, Ft: 8, Bx: 52, By: 34, Bt: 34, limp: 0.4, rest: 0, ...free}],
      [0.31, {hipsX: -44, up: 24, hips: -56, spine: 10, chest: 12, neck: 14, head: 18, rest: 0.6, twist: 12, turn: 5,
        shF: -8, elF: 26, shB: 104, elB: 24, Fx: 20, Fy: 46, Ft: 50, Bx: 34, By: 92, Bt: 88, limp: 0.9, 'F@soil': 0.8,
        'B@soil': 0}],
      [0.41, {hipsX: -56, up: 28, hips: -98, spine: 12, chest: 10, neck: 16, head: 20, rest: 0.8, nod: 0, twist: 4,
        turn: 2, shB: 128, elB: 24, Fx: -34, Fy: 104, Ft: 116, Bx: -46, By: 128, Bt: 132, limp: 1, 'F@soil': 1}],
      [0.5, {hipsX: -56, up: 22, hips: -94, spine: 4, chest: 2, neck: 4, head: 4, rest: 1, nod: 0.8, twist: 0, turn: 0,
        shB: 148, Fx: 6, Fy: 72, Ft: 84, Bx: 34, By: 90, Bt: 98, 'B@soil': 0.8}],
      [0.6, {hipsX: -53, hips: -87, spine: 0, chest: 0, neck: 4, head: 5, nod: 0.6, Fx: 28, Fy: 0, Ft: 12, Bx: 63,
        By: 2, Bt: 66, 'B@soil': 1}],
      [0.66, {Fy: 3, By: 5, neck: 0, head: 0, nod: 1}], [0.74, BACK], [FALL, BACK],
    ]),
    // Down on the seat: the legs shoot forward, the body sits there for a moment and then tips over.
    fall_back_c: clip([
      [0, {...standing, soilFx: -92, soilBx: -100, soilFy: 0, soilBy: 0, whF: 0, whB: 0}],
      [0.09, {hipsX: -14, up: 104, hips: 6, spine: 10, chest: 12, neck: 2, head: -6, shrug: 3, shF: 54, elF: 50,
        shB: 72, elB: 44, Fx: -12, Fy: 0, Ft: 14, Bx: 24, By: 5, Bt: 26}],
      [0.2, {hipsX: -36, up: 58, hips: -4, spine: 14, chest: 14, neck: 0, head: -4, shF: 66, elF: 22, shB: 88, elB: 20,
        Fx: 22, Fy: 5, Ft: 32, Bx: 48, By: 14, Bt: 44, limp: 0.4, rest: 0, ...free}],
      [0.29, {hipsX: -50, up: 20, hips: -14, spine: 18, chest: 18, neck: 12, head: 16, rest: 1, shrug: -2, shF: 34,
        elF: 26, shB: 60, elB: 28, Fx: 38, Fy: 14, Ft: 50, Bx: 62, By: 22, Bt: 66, limp: 0.6, ...free}],
      [0.37, {hipsX: -52, up: 24, rest: 0.85, hips: -22, spine: 8, chest: 4, neck: 0, head: -4, shrug: 6, shF: -16,
        elF: 18, shB: 6, elB: 20, Fx: 32, Fy: 0, Ft: 24, Bx: 63, By: 3, Bt: 64}],
      [0.47, {hipsX: -53, up: 20, rest: 1, hips: -48, spine: 6, chest: 4, neck: 10, head: 12, nod: 0, shF: 34, elF: 20,
        shB: 74, elB: 20, Fx: 31, Fy: 4, Ft: 18, Bx: 64, By: 10, Bt: 70, limp: 0.9}],
      [0.57, {hipsX: -54, hips: -86, spine: 2, chest: 2, neck: 8, head: 8, shF: 40, elF: 14, shB: 128, elB: 20, Fx: 30,
        Fy: 18, Ft: 24, Bx: 64, By: 24, Bt: 80, limp: 1, nod: 0, soilFx: BACK.soilFx, soilBx: BACK.soilBx,
        whF: BACK.whF, whB: BACK.whB, 'F@soil': 0.2, 'B@soil': 0.2}],
      [0.65, {hips: -88, spine: 0, chest: 0, neck: -1, head: -2, nod: 1, 'F@soil': 1, 'B@soil': 1, Fy: 2, By: 3}],
      [0.75, BACK], [FALL, BACK],
    ]),

    // Hands and knees first, then the arms give way.
    fall_front_a: clip([
      [0, {...standing, soilFx: 92, soilBx: 100, soilFy: 0, soilBy: 0, whF: 20, whB: 30}],
      [0.08, {hipsX: 6, up: 116, hips: 2, spine: -8, chest: -12, neck: -8, head: -12, shrug: 3, shF: 4, elF: 40,
        shB: 18, elB: 36, Fx: -34, Ft: -24, Bx: 12, Bt: 0}],
      [0.2, {hipsX: 9, up: 86, hips: 24, spine: 6, chest: 4, neck: -8, head: -12, shF: 92, elF: 24, shB: 108, elB: 20,
        Fx: -46, Fy: 0, Ft: -58, Bx: -12, By: 5, Bt: -44, limp: 0.3, ...free}],
      [0.3, {hipsX: 6, up: 66, hips: 58, spine: 4, chest: 2, neck: -14, head: -18, shF: 92, elF: 14, shB: 104, elB: 12,
        Fx: -58, Fy: 0, Ft: -112, Bx: -50, By: 0, Bt: -108, limp: 0.6, 'F@soil': 0.7, 'B@soil': 0.7}],
      [0.38, {hipsX: 12, up: 62, hips: 76, spine: 3, chest: 4, neck: -2, head: 2, 'F@soil': 1, 'B@soil': 1, soilFx: 98,
        soilBx: 110, Fx: -58, Bx: -48, Ft: -126, Bt: -122, shF: 88, shB: 96}],
      [0.47, {hipsX: 20, up: 54, hips: 80, spine: 2, chest: 2, neck: -10, head: -14, soilFx: 104, soilBx: 124, rest: 0,
        foF: 0}],
      [0.58, {hipsX: 34, up: 24, hips: 90, spine: 0, chest: -2, neck: -12, head: -22, rest: 0.8, nod: 0.3, limp: 1,
        soilFx: 132, soilBx: 172, whF: 34, whB: 50, Fx: -74, Ft: -134, Bx: -66, Bt: -126}],
      [0.66, {Fx: -84, Bx: -77, hipsX: 38, up: 22, hips: 87, neck: -4, head: -10, rest: 1, nod: 1, soilFx: 156,
        soilBx: 191}],
      [0.74, FACE], [FALL, FACE],
    ]),
    // Flat: the blow in the back bends the body like a bow, and it hits the ground with everything at once.
    fall_front_b: clip([
      [0, {...standing, soilFx: FACE.soilFx, soilBx: FACE.soilBx, soilFy: 0, soilBy: 0, whF: 60, whB: 70}],
      [0.08, {hipsX: 10, up: 122, hips: 8, spine: -12, chest: -16, neck: -8, head: -14, shrug: 4, shF: -30, elF: 44,
        wrF: 24, shB: -8, elB: 32, Fx: -36, Ft: -20, Bx: 8, Bt: -10}],
      [0.2, {hipsX: 30, up: 104, hips: 36, spine: -8, chest: -14, neck: -10, head: -16, shF: -30, elF: 44, wrF: 30,
        shB: 30, elB: 22, Fx: -55, Fy: 0, Ft: -46, Bx: -38, By: 8, Bt: -48, limp: 0.3, ...free}],
      [0.31, {hipsX: 42, up: 58, hips: 68, spine: -6, chest: -10, neck: -12, head: -20, shF: 44, elF: 40, shB: 104,
        elB: 26, Fx: -74, Fy: 4, Ft: -84, Bx: -62, By: 20, Bt: -96, limp: 0.7, rest: 0, foF: 0, wrF: 0, ...free}],
      [0.39, {hipsX: 42, up: 22, hips: 90, spine: -2, chest: -3, neck: -10, head: -22, rest: 1, nod: 0, shF: 96,
        elF: 78, shB: 140, elB: 24, Fx: -74, Fy: 28, Ft: -150, Bx: -56, By: 48, Bt: -168, limp: 1, foF: 0.35,
        soilFx: 158, 'F@soil': 1, 'B@soil': 0.8}],
      [0.46, {hipsX: 41, up: 26, rest: 0.75, hips: 87, neck: 0, head: -6, nod: 0.9, Fx: -62, Fy: 34, Ft: -160, Bx: -44,
        By: 56, Bt: -182, 'F@soil': 1, 'B@soil': 1}],
      [0.56, {hipsX: 40, up: 20, rest: 1, hips: 89, neck: -8, head: -18, nod: 0.7, Fx: -81, Fy: 4, Ft: -140, Bx: -72,
        By: 12, Bt: -138}],
      [0.64, {Fx: -84, Bx: -78, By: 0, Fy: 0, nod: 1}], [0.72, FACE], [FALL, FACE],
    ]),

    // From the back over the near hand: the knees come in, the hand pushes the body up from the side, and the feet
    // take it over.
    rise_back_a: clip([
      [0, BACK],
      [0.09, {hipsX: -50, up: 20, rest: 1, nod: 0, limp: 0.8, hips: -72, spine: 10, chest: 12, neck: 14, head: 14,
        twist: 6, Fx: 4, Fy: 4, Ft: 14, Bx: 26, By: 26, Bt: 30, soilFx: -100, whF: 40, foF: 0.5, 'F@soil': 1,
        'B@soil': 0, shB: 120, elB: 30}],
      [0.2, {hipsX: -42, up: 26, rest: 0.5, limp: 0.5, hips: -26, spine: 14, chest: 14, neck: 8, head: 4, twist: -8,
        Fx: -8, Fy: 0, Ft: 0, Bx: 14, By: 6, Bt: 6, soilFx: -86, whF: 34, foF: 0.2, 'F@soil': 1, shB: 86, elB: 26}],
      [0.31, {hipsX: -26, up: 52, rest: 0, limp: 0.3, hips: 20, spine: 18, chest: 14, neck: -8, head: -14, twist: -9,
        Fx: -20, Fy: 0, Ft: -10, Bx: 14, By: 0, Bt: 0, soilFx: -58, whF: 30, foF: 0, 'F@soil': 0.9, shF: -10, elF: 14,
        shB: 78, elB: 36, soilBx: 30, whB: 30}],
      [0.42, {hipsX: -10, up: 88, hips: 22, spine: 18, chest: 13, neck: -10, head: -16, twist: 0, Fx: -27, Ft: -8,
        'F@soil': 0, shF: 10, elF: 42, shB: 48, elB: 48, limp: 0.1}],
      [0.52, {hipsX: -6, up: 110, hips: 8, spine: 9, chest: 6, neck: -5, head: -7, Fx: guard.Fx, Ft: 0, limp: 0}],
      [RISE, standing],
    ]),
    // Sits up straight, gets one knee under the body, and stands up over it with the hand on the thigh.
    rise_back_b: clip([
      [0, BACK],
      [0.1, {hipsX: -50, up: 20, rest: 1, nod: 0, limp: 0.8, hips: -52, spine: 14, chest: 14, neck: 16, head: 14,
        Fx: 14, Fy: 0, Ft: 0, Bx: 52, By: 2, Bt: 40, 'F@soil': 0, 'B@soil': 0, shF: 54, elF: 16, shB: 98, elB: 18}],
      [0.2, {hipsX: -40, up: 24, rest: 0.8, limp: 0.4, hips: 2, spine: 18, chest: 14, neck: 0, head: -6, Fx: 8, Fy: 0,
        Ft: 0, Bx: 8, By: 6, Bt: -10, shF: 60, elF: 24, shB: 70, elB: 24, 'F@thigh': 0}],
      [0.25, {up: 50, Bx: -22, By: 5, Bt: -40}],
      [0.31, {hipsX: -16, up: 64, rest: 0, hips: 16, spine: 12, chest: 8, neck: -6, head: -10, Fx: 14, Fy: 0, Ft: 0,
        Bx: -48, By: 0, Bt: -70, limp: 0.1, shF: 40, elF: 38, shB: 20, elB: 40, 'F@thigh': 1}],
      [0.4, {hipsX: -7, up: 78, hips: 19, spine: 15, chest: 9, neck: -8, head: -12, Fx: 14, Bx: -40, By: 0, Bt: -52,
        'F@thigh': 1, shB: 14, elB: 46}],
      [0.5, {hipsX: -2, up: 108, hips: 10, spine: 10, chest: 6, 'F@thigh': 0, Bx: -8, By: 7, Bt: -14, Fx: 6, Fy: 0,
        shF: 36, elF: 60, shB: 40, elB: 60}],
      [0.56, {Bx: guard.Bx, By: 0, Bt: 0, Fx: -16, Fy: 5, Ft: -8}],
      [RISE, {...standing, 'F@thigh': 0}],
    ]),
    // From the face over the knees: both hands push the chest up, the hips go back over the knees, a foot steps in.
    rise_front_a: clip([
      [0, FACE],
      [0.1, {hipsX: 32, up: 30, rest: 0.3, nod: 0, limp: 0.6, hips: 74, spine: -8, chest: -8, neck: -14, head: -16,
        soilFx: 122, soilBx: 134, whF: 30, whB: 36, foF: 0.2, Fx: -76, Ft: -130, Bx: -68, Bt: -128, shF: 90, shB: 96}],
      [0.21, {hipsX: 6, up: 64, rest: 0, limp: 0.4, hips: 64, spine: 8, chest: 6, neck: -14, head: -16, soilFx: 92,
        soilBx: 100, whF: 30, whB: 34, foF: 0, Fx: -58, Fy: 0, Ft: -120, Bx: -52, By: 0, Bt: -118, 'F@soil': 1,
        'B@soil': 1}],
      [0.32, {hipsX: -2, up: 66, hips: 26, spine: 16, chest: 12, neck: -10, head: -12, 'F@soil': 0, 'B@soil': 0,
        shF: 44, elF: 30, shB: 56, elB: 34, Fx: -56, Fy: 0, Ft: -92, Bx: 8, By: 9, Bt: 4, limp: 0.2, shrug: 3}],
      [0.41, {hipsX: 2, up: 80, hips: 17, spine: 16, chest: 10, Bx: 20, By: 0, Bt: 0, Fx: -48, Ft: -58, 'B@thigh': 0,
        shF: 16, elF: 48, shB: 46, elB: 46}],
      [0.52, {hipsX: -1, up: 109, hips: 8, spine: 9, chest: 6, neck: -5, head: -7, limp: 0, Fx: -34, Fy: 3, Ft: -14}],
      [RISE, standing],
    ]),
    // From the face over the side: the near leg is drawn up, the hips rise first, and the back unrolls at the end.
    rise_front_b: clip([
      [0, FACE],
      [0.1, {hipsX: 32, up: 30, rest: 0.6, nod: 0, limp: 0.8, hips: 84, spine: 4, chest: -8, neck: -10, head: -6,
        twist: 10, turn: 5, soilFx: 128, soilBx: 158, whF: 40, whB: 50, foF: 0.3, Fx: -26, Fy: 7, Ft: -74, Bx: -76,
        By: 0, Bt: -126}],
      [0.21, {hipsX: 10, up: 60, rest: 0, limp: 0.6, hips: 82, spine: 14, chest: 8, neck: 2, head: 2, twist: 12,
        turn: 5,
        soilFx: 88, soilBx: 96, whF: 34, whB: 36, foF: 0, Fx: -14, Fy: 0, Ft: -14, Bx: -50, By: 0, Bt: -92, 'F@soil': 1,
        'B@soil': 1}],
      [0.32, {hipsX: -8, up: 88, limp: 0.5, hips: 66, spine: 26, chest: 18, neck: 10, head: 6, twist: 6, soilFx: 52,
        soilBx: 56, whF: 30, whB: 32, Fx: -20, Ft: 0, Bx: -4, By: 7, Bt: -20, 'F@soil': 0.85, 'B@soil': 0.6, shF: 60,
        elF: 10, shB: 66, elB: 14}],
      [0.43, {hipsX: -8, up: 106, limp: 0.3, hips: 34, spine: 25, chest: 18, neck: 10, head: 10, twist: 0, turn: 0,
        Fx: -29, Bx: guard.Bx, By: 0, Bt: 0, 'F@soil': 0, 'B@soil': 0, shF: 38, elF: 22, shB: 46, elB: 26}],
      [0.52, {hipsX: -6, up: 116, limp: 0, hips: 10, spine: 11, chest: 9, neck: -1, head: 0, Fx: guard.Fx}],
      [RISE, standing],
    ]),
  };
}

// Puts a pose on the ground: raises the body where it would cut into it, lets it sink where it should lie, tips a
// trunk that rests on its belly until the chest comes down, bends the neck, and keeps the hands out of the ground.
function grounded(spec, J, solver, height) {
  const {scale, leg} = solver;
  const {depth} = silhouette(spec, J, [...solver.map.values()]);
  const belly = clamp((spec.belly - 5) / (BIG - 5));
  const trunk = (world) => depth(world, 'Hips', 'Spine', 'Chest');
  const legs = ['LegFrontUpper', 'LegFrontLower', 'LegBackUpper', 'LegBackLower'];

  // Lifts a head and the arms that the smoothing pushed into the ground out of it again. An arm turns at the shoulder
  // until the elbow is free, and then at the elbow until the hand is.
  const clear = (pose) => {
    for (let pass = 0; pass < 6; pass++) {
      const world = solver.forward(pose);
      const deep = depth(world, 'Head');
      const across = world.point('Head', [-4 * scale, -15 * scale])[0] - world.get('Neck').x;
      if (deep <= 0 || Math.abs(across) < 8 * scale) break;
      const turn = clamp(deep / across, -0.2, 0.2) * DEGREE;
      pose.neck -= turn * 0.7;
      pose.head -= turn * 0.3;
    }
    for (const [side, name] of [['F', 'Front'], ['B', 'Back']]) {
      for (const [joint, bone, end, parts] of [
        ['sh', 'Arm' + name + 'Upper', ['Arm' + name + 'Lower', [0, 0]],
          ['Arm' + name + 'Upper', 'Arm' + name + 'Lower']],
        ['el', 'Arm' + name + 'Lower', ['Hand' + name, [2 * scale, 12 * scale]], ['Hand' + name]],
      ]) {
        for (let pass = 0; pass < 8; pass++) {
          const world = solver.forward(pose);
          const deep = depth(world, ...parts);
          const across = world.point(...end)[0] - world.get(bone).x;
          if (deep <= 0 || Math.abs(across) < 4 * scale) break;
          const turn = clamp(deep / across, -0.2, 0.2) * DEGREE;
          pose[joint + side] += turn;
          // The forearm keeps its direction when the elbow is lifted.
          if (joint === 'sh') pose['el' + side] -= turn;
        }
      }
    }
    return pose;
  };

  const put = (authored) => {
    const pose = {...authored};
    pose.hipsY = height - pose.up * spec.legs;
    const rest = pose.rest ?? 0;
    const nod = pose.nod ?? 0;
    for (const key of ['up', 'rest', 'nod']) delete pose[key];
    for (const side of ['F', 'B']) pose['own' + side] = 1 - clamp(pose[side + '@soil'] ?? 0);
    const down = pose.hips < 0 ? -1 : 1;
    // Only a trunk that is nearly level tips and lets its head sink.
    const level = clamp((Math.abs(pose.hips) - 55) / 25);
    const weight = level * clamp(rest * 2 - 1);
    if (down > 0) for (const [key, turn] of Object.entries(DRAPE)) pose[key] += turn * belly * weight;
    for (const side of ['F', 'B']) {
      const tilt = pose[side + 't'];
      const lies = clamp((-tilt - 50) / 50);
      if (lies > 0) pose[side + 'x'] -= lies * ankleOf(J, scale, 0, 0, tilt)[0] / leg;
    }
    let tipped = 0;
    let hangs;
    let solved;
    for (let pass = 0; pass < 6; pass++) {
      solved = solver.solve(pose);
      const world = solver.forward(solved);
      const sunk = trunk(world);
      const knees = depth(world, ...legs);
      hangs ??= Math.min(0, sunk) * (1 - rest);
      const lift = Math.max(sunk - (rest > 0 ? hangs : Math.min(0, sunk)), knees);
      pose.hipsY -= lift / scale;
      // The chest of a body that lies on its belly comes down too.
      const gap = -depth(world, 'Chest') + Math.max(0, sunk);
      const span = Math.hypot(world.get('Neck').x - world.get('Hips').x, world.get('Neck').y - world.get('Hips').y);
      const tip = clamp(gap / span * DEGREE * 0.8, 0, TIP * weight * (1 - belly) - tipped);
      if (tip > 0.05) {
        tipped += tip;
        pose.hips += down * tip;
      }
    }
    // An elbow that the ground stops goes out to the side, and then pushes the hand away.
    for (let pass = 0; pass < 24; pass++) {
      const world = solver.forward(solved);
      const low = [['F', 'Front'], ['B', 'Back']].filter(([side, name]) => pose[side + '@soil'] > 0
        && depth(world, 'Arm' + name + 'Upper', 'Arm' + name + 'Lower') > TOUCH * scale);
      if (low.length === 0) break;
      for (const [side, name] of low) {
        if (pose['fo' + side] < PROPPED) {
          pose['fo' + side] = Math.min(PROPPED, pose['fo' + side] + 0.08);
          continue;
        }
        const away = Math.sign(pose['soil' + side + 'x'] * leg - world.get('Arm' + name + 'Upper').x);
        pose['soil' + side + 'x'] += away * 3 * pose[side + '@soil'];
      }
      solved = solver.solve(pose);
    }
    // The head: out of the ground always, on the ground as far as it nods.
    for (let pass = 0; pass < 4; pass++) {
      const world = solver.forward(solved);
      const deep = depth(world, 'Head');
      const want = deep > 0 ? deep : deep * nod * level;
      if (Math.abs(want) < 0.2) break;
      const neck = world.get('Neck');
      const middle = world.point('Head', [-4 * scale, -15 * scale]);
      const turn = -down * clamp(want / Math.hypot(middle[0] - neck.x, middle[1] - neck.y), -NOD / DEGREE,
        NOD / DEGREE) * DEGREE;
      pose.neck += turn * 0.7;
      pose.head += turn * 0.3;
      solved = solver.solve(pose);
    }
    // A hand that swings freely stops at the ground.
    for (const side of ['F', 'B']) {
      const name = side === 'F' ? 'Front' : 'Back';
      if ((pose[side + '@soil'] ?? 0) >= 0.999) continue;
      const world = solver.forward(solved);
      if (depth(world, 'Hand' + name) <= 0) continue;
      const frame = world.get('Hand' + name);
      const [x] = world.point('Hand' + name, [2 * scale, 12 * scale]);
      Object.assign(pose, {['own' + side]: 0, [side + '@soil']: 1, ['soil' + side + 'x']: x / leg,
      ['soil' + side + 'y']: 0,
        ['wh' + side]: -frame.a * DEGREE});
      solved = solver.solve(pose);
    }
    // What a hand holds does not go into the ground either: the hand turns up until it lies flat.
    for (const side of ['F', 'B']) {
      const name = side === 'F' ? 'Front' : 'Back';
      const world = solver.forward(solved);
      const over = -world.point('Hand' + name, [2 * scale, 12 * scale])[1];
      const now = -world.get('Hand' + name).a * DEGREE;
      const free = 180 * Math.round(now / 360) * 2;
      const angle = now - free;
      const flat = HELD.map(([size, beyond, sticks]) =>
        [Math.acos(clamp(over / scale + sticks, 0, size) / size) * DEGREE, beyond]);
      const ahead = Math.max(...flat.map(([least, beyond]) => least - beyond));
      const behind = Math.min(...flat.map(([least, beyond]) => -least - beyond));
      if (angle >= ahead || angle <= behind) continue;
      const turn = (ahead - angle < angle - behind ? ahead : behind) - angle;
      if ((pose[side + '@soil'] ?? 0) < 0.999) {
        solved['wr' + side] += turn;
        continue;
      }
      pose['wh' + side] = now + turn;
      solved = {...solved, ...arm(solver.solve(pose), side)};
    }
    return solved;
  };
  return Object.assign(put, {clear});
}

const STEPS_PER_SECOND = 100;
// How long the arms, the neck and the head take to follow the ground, in steps to either side.
const FOLLOW = 4;
const LOOSE = ['shF', 'elF', 'wrF', 'foF', 'shB', 'elB', 'wrB', 'foB', 'neck', 'head'];

// Runs through a clip and takes the jerks out of the parts that the ground pushes about. Every angle goes the short way
// from one moment to the next: away from the guard in a fall, and into the guard at the end of a rise. The first and
// the last pose are not mixed with others.
function smooth(pose, length, rising, clear) {
  const count = Math.round(length * STEPS_PER_SECOND);
  const poses = Array.from({length: count + 1}, (_, step) => pose(step / STEPS_PER_SECOND));
  const order = rising ? [...poses.keys()].reverse() : [...poses.keys()];
  order.slice(1).forEach((step, index) => {
    for (const key of ANGLES) {
      poses[step][key] -= 360 * Math.round((poses[step][key] - poses[order[index]][key]) / 360);
    }
  });
  const result = poses.map((now, step) => {
    const reach = Math.min(FOLLOW, step, count - step);
    const next = {...now};
    for (const key of LOOSE) {
      let sum = 0;
      let weight = 0;
      for (let off = -reach; off <= reach; off++) {
        const share = reach + 1 - Math.abs(off);
        sum += poses[step + off][key] * share;
        weight += share;
      }
      next[key] = sum / weight;
    }
    return clear(next);
  });
  return (t) => result[Math.round(t * STEPS_PER_SECOND)];
}

const ANGLES = [...LOOSE, 'hipF', 'knF', 'anF', 'hipB', 'knB', 'anB'];

const arm = (pose, side) => Object.fromEntries(['sh', 'el', 'wr'].map((key) => [key + side, pose[key + side]]));

module.exports = {FALL, RISE, tumbles};
