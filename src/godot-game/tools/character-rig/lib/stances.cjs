'use strict';

// Standing clips: resting, exhausted and guarded idles, the small fidgets of a waiting character, and the way a body
// moves on the spot or through the air: turning round, braking, jumping and landing.

const {blank} = require('./pose.cjs');
const {timeline} = require('./keys.cjs');

const TAU = Math.PI * 2;
const IDLE = 6;

// The relaxed stance: the far foot a little ahead, knees unlocked.
const STAND = {
  ...blank(), hipsX: 0, hipsY: 0.8, Fx: -11, Fy: 0, Ft: 0, Bx: 6, By: 0, Bt: 0,
  spine: 0.5, chest: 1, look: 1, shF: 1, elF: 13, wrF: 3, shB: 5, elB: 15, wrB: 4,
};

// The guard: the far foot leads, the weight is low between the feet, the hands are up. Arms are in world angles.
const READY = {
  ...blank(), aim: true, hipsX: -5, hipsY: 9, Fx: -31, Fy: 0, Ft: 0, Bx: 13, By: 0, Bt: 0,
  hips: 3, spine: 5, chest: 4, twist: -3, turn: -2, shrug: 2, look: 3,
  shF: 36, elF: 118, wrF: 0, shB: 50, elB: 98, wrB: 0,
};

// A zombie does not guard: it stands bent over its feet with both arms reaching.
const GRASP = {
  ...READY, hipsX: -2, hipsY: 7, Fx: -22, Bx: 12, twist: 0, shrug: 0, look: undefined,
  hips: 2, spine: 3, chest: 2, shF: 58, elF: 34, wrF: -12, shB: 74, elB: 26, wrB: -16,
};

function stances(spec) {
  const human = spec.face === 'human';
  const ready = human ? READY : {...GRASP};
  const wave = (t, cycles, late = 0) => Math.sin(TAU * (t * cycles / IDLE - late));

  const idle = (t) => {
    const pose = {...STAND};
    const breath = wave(t, 2);
    const late = wave(t, 2, 0.12);
    const shift = wave(t, 1, 0.1);
    pose.hipsX = 1.8 * shift;
    pose.hipsY += 0.5 * shift * shift - 0.35 * breath;
    pose.hips = 0.7 * shift;
    pose.spine -= 0.6 * breath;
    pose.chest -= 1.5 * breath;
    pose.shrug = 0.9 + 1.1 * breath;
    pose.twist = 0.9 * wave(t, 1, 0.2);
    pose.look += 1.3 * wave(t, 1, 0.32) + 0.6 * wave(t, 2, 0.4);
    pose.shF += 1.4 * late - 1.2 * shift;
    pose.shB += -1 * late - 1.2 * shift;
    pose.elF += 1.8 * late;
    pose.elB += 1.6 * late;
    if (!human) {
      pose.look = undefined;
      pose.hipsX = 4 * wave(t, 1);
      pose.hips = 2.2 * wave(t, 1, 0.05);
      pose.chest += 2 * wave(t, 1, 0.12);
      pose.neck = 2.5 * wave(t, 2, 0.1);
      pose.head = 4 * wave(t, 1, 0.3) + 2.2 * wave(t, 3, 0.2);
      pose.shF += 4 * wave(t, 1, 0.22);
      pose.shB += 5 * wave(t, 1, 0.3) + spec.gait.reach * 0.5;
      pose.elB += spec.gait.reach * 0.4;
    }
    return pose;
  };

  // Out of breath: bent over with the hands on the thighs, the back heaving with every breath.
  const idleTired = (t) => {
    const breath = wave(t, 5);
    const late = wave(t, 5, 0.1);
    const pose = {...STAND};
    if (!human) {
      Object.assign(pose, {hipsY: 6, hips: 6, spine: 12 - 2 * breath, chest: 12 - 3 * breath, neck: 8, head: 10
        + 2 * late,
        look: undefined, shF: -8 + 2 * late, elF: 4, shB: -4 + 2 * late, elB: 6, shrug: -2 + 1.5 * breath});
      return pose;
    }
    Object.assign(pose, {
      hipsX: -13 + 0.6 * wave(t, 1), hipsY: 13 - 0.8 * breath, Fx: -21, Bx: 9,
      hips: 21, spine: 21 - 2.2 * breath, chest: 15 - 3.6 * breath, shrug: 2.5 + 2.8 * breath,
      look: 34 - 5 * late + 2 * wave(t, 1, 0.2), shF: 62, elF: 14, shB: 66, elB: 14, wrF: -28, wrB: -28,
      'F@thigh': 1, 'B@thigh': 1, twist: 1.5 * wave(t, 1),
    });
    return pose;
  };

  const idleReady = (t) => {
    const breath = wave(t, 3);
    const sway = wave(t, 2, 0.15);
    const pose = {...ready};
    pose.hipsY += 1.1 * wave(t, 6);
    pose.hipsX += 2.2 * sway;
    pose.chest -= 1.4 * breath;
    pose.shrug += 1.2 * breath;
    pose.shF += 2.5 * wave(t, 3, 0.1) + (human ? 0 : 5 * wave(t, 2, 0.1));
    pose.shB += 2.5 * wave(t, 3, 0.2) + (human ? 0 : 6 * wave(t, 2, 0.3));
    pose.elF += 2 * wave(t, 6, 0.1);
    pose.elB += 2 * wave(t, 6, 0.2);
    if (!human) pose.head += 4 * wave(t, 2, 0.4);
    return pose;
  };

  const still = STAND;
  const settle = {...STAND, 'F@brow': 0, 'F@nape': 0, 'F@belt': 0, foF: 0, wrF: 3};
  const over = (keys, options) => {
    const at = timeline(keys, options);
    return (t) => ({...still, ...at(t)});
  };

  const fidgets = human ? {
    // Looks around: a hand shades the eyes, the weight comes forward, the head searches.
    a: over([
      [0, settle], [0.4, {hipsX: 0, twist: 0, look: -3, chest: 0, 'F@brow': 0.12, shF: 26, elF: 96}],
      [0.75, {shF: 60, elF: 118}], [2.25, {shF: 60, elF: 118}], [2.5, {shF: 24, elF: 92, 'F@brow': 0.1}],
      [0.75, {'F@brow': 1, wrF: 34, hipsX: 6, hipsY: 3.4, spine: 3, chest: 4, twist: 3, look: -5, elB: 22, shB: -6}],
      [1.35, {look: 3, twist: 4, hipsX: 7, chest: 5}], [1.9, {look: -7, twist: 0, hipsX: 5, chest: 2, 'F@brow': 1,
        wrF: 34}],
      [2.25, {look: -2, chest: 2}], [2.75, {'F@brow': 0, wrF: 0, hipsX: -1.5, twist: -1, shF: -4, elF: 18, shB: 6,
        elB: 14}],
      [3.2, settle],
    ]),
    // Shifts the weight: rocks back, sets the near foot anew and scratches the back of the neck.
    b: over([
      [0, settle], [0.4, {hipsX: 5, hipsY: 3, Fx: -12, Fy: 0, Ft: 0, hips: -1.5, elF: 16}],
      [0.62, {Fy: 5, Ft: -14, shF: 22, elF: 100, 'F@nape': 0.06, foF: 0}], [0.85, {Fx: -21, Fy: 0, Ft: 0}],
      [1.15, {hipsX: -8, hipsY: 3.6, hips: 2, 'F@nape': 1, foF: 0.34, shF: 60, elF: 130, wrF: 30, look: 11, chest: 4,
        twist: 3, shB: 8, elB: 24}],
      [1.35, {wrF: 14}], [1.55, {wrF: 32}], [1.75, {wrF: 14, look: 13}],
      [1.95, {wrF: 30, 'F@nape': 1, hipsX: -8, foF: 0.34, shF: 60, elF: 130}],
      [2.3, {hipsX: -3, look: 2, chest: 1, Fx: -21, Fy: 0, Ft: 0, 'F@nape': 0.12, foF: 0, shF: 24, elF: 96}],
      [2.5, {Fy: 4, Ft: -10, 'F@nape': 0, wrF: 0, twist: 0}],
      [2.72, {Fx: -12, Fy: 0, Ft: 0, shF: -5, elF: 18}], [3.2, settle],
    ]),
    // Rolls the shoulders: up, back and down, then loosens the neck and the arms.
    c: over([
      [0, {...settle, shrug: 1}], [0.4, {shrug: 7, chest: 3, shF: 5, shB: 9, elF: 24, elB: 26, look: 5}],
      [0.75, {shrug: 7, chest: -9, spine: -4, shF: -26, shB: -18, elF: 48, elB: 46, look: -6, hipsX: 2}],
      [1.1, {shrug: -2, chest: -3, spine: 0, shF: -8, shB: -3, elF: 14, elB: 14, look: 2, hipsX: -1}],
      [1.45, {shrug: 6, chest: 2, shF: 0, shB: 5, elF: 24, elB: 26, look: 12}],
      [1.8, {shrug: 6, chest: -9, spine: -4, shF: -25, shB: -17, elF: 44, elB: 42, look: 4, hipsX: 2}],
      [2.15, {shrug: -2, chest: 1, spine: 1, shF: 4, shB: 8, elF: 8, elB: 9, look: -8, hipsX: 0}],
      [2.45, {shF: -3, elF: 17, shB: 1, elB: 20, wrF: -8, wrB: -8, look: 4}], [2.7, {shF: 4, elF: 9, wrF: 12, wrB: 12}],
      [3.2, {...settle, shrug: 1}],
    ]),
  } : {
    // Jerks the head round as if it heard something.
    a: over([
      [0, {...settle, look: undefined}], [0.5, {neck: 0, head: 0, chest: 1}],
      [0.62, {head: -18, neck: -10, chest: -4, shF: 6}],
      [1.2, {head: -15, neck: -11, chest: -3}], [1.32, {head: 9, neck: 4}], [1.42, {head: -10, neck: -6}],
      [2.0, {head: -12, neck: -5, shF: -3}], [2.7, {head: 6, neck: 3, chest: 2}],
      [3.2, {head: 0, neck: 0, chest: 1, shF: 1}],
    ]),
    // Loses its balance and catches itself with a short step.
    b: over([
      [0, {...settle, look: undefined}], [0.6, {hipsX: 9, hips: 4, chest: 6, head: 6, Bx: 4, By: 0, shF: 12, shB: 20}],
      [0.8, {By: 5, Bt: -10}], [1.0, {Bx: 22, By: 0, Bt: 0, hipsX: 14, hipsY: 7, hips: 6, chest: 10}],
      [1.5, {hipsX: 8, hipsY: 4, chest: 3, head: -4, shF: -10, shB: -4, Bx: 22, By: 0, Bt: 0}], [1.75, {By: 4, Bt: -8}],
      [2.0, {Bx: 6, By: 0, Bt: 0, hipsX: -5, hips: -3}], [2.5, {hipsX: 2, hips: 1, chest: 2, shF: 5}],
      [3.2, {hipsX: 0, hipsY: 0.8, hips: 0, chest: 1, head: 0, shF: 1, shB: 5}],
    ]),
    // Lifts its face and smells the air, the arms twitch.
    c: over([
      [0, {...settle, look: undefined}], [0.6, {head: -20, neck: -12, chest: -7, spine: -4, shrug: 3}],
      [0.8, {head: -15, shF: 9, elF: 30}], [0.95, {head: -21, shF: 0, elF: 14}], [1.15, {head: -14}],
      [1.3, {head: -20}],
      [1.5, {shB: 5, elB: 15}], [1.62, {shB: 20, elB: 40}], [1.8, {shB: 6, elB: 18, neck: -12, chest: -7}],
      [2.5, {head: 8, neck: 5, chest: 4, spine: 2, shrug: -1}], [3.2, {head: 0, neck: 0, chest: 1, spine: 0.5,
        shrug: 0}],
    ]),
  };

  // Turning round on the spot. The game mirrors the figure at half way, so both halves meet in a gathered pose with
  // the feet under the body: the first half dips and draws the near foot in, the second sets it down behind again.
  const turn = over([
    [0, {...STAND, shrug: 0}],
    [0.22, {hipsX: 3, hipsY: 7, twist: -5, look: 7, shF: 6, elF: 38, shB: 8, elB: 36, Fx: -12, Fy: 1, Ft: -20, Bx: 4,
      Bt: 0}],
    [0.5, {hipsX: 0, hipsY: 11, spine: 4, chest: 5, twist: 0, look: 8, shF: 10, elF: 64, shB: 14, elB: 62, wrF: 8,
      wrB: 8, Fx: -2, Fy: 6, Ft: -12, Bx: 2, By: 0, Bt: -14}],
    [0.72, {hipsX: -3, hipsY: 7, spine: 3, chest: 3, twist: 6, look: 3, shF: 17, elF: 34, shB: -9, elB: 30,
      Fx: -17, Fy: 0, Ft: 0, Bx: 5, Bt: 0}],
    [0.86, {hipsX: 1.5, hipsY: 3, twist: 2, shF: 6, elF: 16, shB: 0, elB: 17}],
    [1, {...STAND, shrug: 0}],
  ]);

  // Braking from speed: the front foot digs in with the heel, the body leans away from the way it came, the arms fly
  // forward; then the front leg pushes the body back.
  const skid = over([
    [0, {hipsX: -4, hipsY: 9, hips: -2, spine: 0, chest: 1, look: 4, Fx: -34, Fy: 2, Ft: -34, Bx: 34, By: 3, Bt: 16,
      shF: 26, elF: 60, shB: 22, elB: 62, twist: 2}],
    [0.07, {hipsX: -15, hipsY: 20, hips: -7, spine: -6, chest: -3, look: 5, Fx: -34, Fy: 0, Ft: -46, Bx: 41, By: 0,
      Bt: 9, shF: 52, elF: 40, shB: 64, elB: 30, wrF: -14, wrB: -14}],
    [0.15, {hipsX: -13, hipsY: 25, hips: -5, spine: -2, chest: 3, look: 7, Bx: 41, Bt: 0, shF: 60, elF: 34, shB: 72,
      elB: 26}],
    [0.22, {hipsX: -17, hipsY: 18, hips: -6, spine: -5, chest: 0, Fx: -34, Fy: 0, Ft: -30, Bx: 41, By: 0, Bt: -8,
      shF: 22, elF: 58, shB: 14, elB: 66}],
    [0.3, {hipsX: -20, hipsY: 9, hips: -5, spine: -4, chest: -2, look: 3, Fx: -40, Fy: 0, Ft: 0, Bx: 34, By: 2, Bt: -26,
      shF: -12, elF: 62, shB: 34, elB: 60, twist: -4, wrF: 0, wrB: 0}],
  ]);

  // The jump follows a body that is already rising: the feet stay on the ground while the legs unfold, the legs
  // tuck at the top and reach for the ground at the end. Fy is the height above the feet line that rises with it.
  const crouch = human ? 1 : 0.7;
  const jump = over([
    [0, {hipsX: -4, hipsY: 20 * crouch, hips: 6, spine: 8, chest: 6, look: 0, shF: -34, elF: 26, shB: -28, elB: 28,
      Fx: -12, Fy: 0, Ft: -4, Bx: 4, By: 0, Bt: -4, shrug: 0}],
    [0.035, {hipsX: -3, hipsY: 25 * crouch, hips: 6, spine: 8, chest: 7, shF: -26, shB: -20, Fy: -26, By: -26, Ft: -34,
      Bt: -34}],
    [0.085, {hipsX: 0, hipsY: -3, hips: -1, spine: -3, chest: -4, look: -7, shF: 74, elF: 42, shB: 98, elB: 34,
      Fx: -13, Fy: -22, Ft: -62, Bx: 3, By: -22, Bt: -60, shrug: 4}],
    [0.17, {hipsY: -2, hips: 1, spine: 0, chest: -1, shF: 100, elF: 56, shB: 132, elB: 42, Fx: -20, Fy: -12, Ft: -58,
      Bx: 14, By: 4, Bt: -44, shrug: 5}],
    [0.36, {hipsY: -3, hips: 5, spine: 7, chest: 5, look: 3, shF: 58, elF: 68, shB: 112, elB: 48, Fx: -12, Fy: 26,
      Ft: -42, Bx: 27, By: 38, Bt: -14, shrug: 3}],
    [0.52, {hipsY: -2, hips: 6, spine: 8, chest: 5, look: 9, shF: 28, elF: 60, shB: 94, elB: 42, Fx: -13, Fy: 21,
      Ft: -36, Bx: 23, By: 27, Bt: -10}],
    [0.69, {hipsY: 0, hips: 3, spine: 5, chest: 3, look: 12, shF: 10, elF: 50, shB: 78, elB: 34, Fx: -13, Fy: 1,
      Ft: -22, Bx: 13, By: 2, Bt: -12, shrug: 4}],
    [0.8, {hipsX: -1, hipsY: 4, hips: 3, spine: 6, chest: 4, look: 11, shF: 14, elF: 44, shB: 68, elB: 30, Fx: -14,
      Fy: 0, Ft: -13, Bx: 12, By: 0, Bt: -6, shrug: 3}],
  ]);

  const land = over([
    [0, {hipsX: -1, hipsY: 4, hips: 3, spine: 6, chest: 4, look: 11, shF: 14, elF: 44, shB: 68, elB: 30, Fx: -14, Fy: 0,
      Ft: -13, Bx: 12, By: 0, Bt: -6, shrug: 3}],
    [0.035, {hipsY: 22, Ft: 0, Bt: 0, spine: 11, shrug: 5}],
    [0.085, {hipsX: -9, hipsY: 41, hips: 14, spine: 20, chest: 13, look: 15, shF: 16, elF: 30, shB: 34, elB: 22,
      shrug: 2}],
    [0.115, {hipsX: -9, hipsY: 42, hips: 14, spine: 22, chest: 15, shF: 6, elF: 22, shB: 14, elB: 24, shrug: -2}],
    [0.2, {hipsX: -4, hipsY: 16, hips: 5, spine: 9, chest: 7, look: 4, shF: -9, elF: 26, shB: -4, elB: 28, shrug: 0}],
    [0.26, {hipsX: 0, hipsY: 3, hips: 0, spine: 1, chest: 1, look: 0, shF: 0, elF: 18, shB: 4, elB: 19}],
    [0.3, {...STAND, Bx: 12, shrug: 0}],
  ], {lag: {shF: 0.012, shB: 0.012, elF: 0.02, elB: 0.02, look: 0.012}});

  return {ready, idle, idleTired, idleReady, fidgets, turn, skid, jump, land};
}

// Holding a shield up: the hand of the shield is in front of the chest and points forward, and the shield turns to the
// front, from the mouth to the belly. The game lays the arm of this pose over whatever the rest of the body does.
const GUARD_PULL = 32;
const guards = Object.fromEntries([['F', 'right'], ['B', 'left']].map(([side, hand]) => ['guard_' + hand,
  {...blank(), ['sh' + side]: 45, ['el' + side]: 60, [side + '@shield']: 1, ['wh' + side]: 96,
    ['nock' + side]: GUARD_PULL}]));

module.exports = {IDLE, STAND, guards, stances};
