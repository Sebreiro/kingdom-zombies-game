'use strict';

// The four gaits: walk, jog, run and walking backward. A gait is authored from the ground up. During its stance a
// foot stands still on the ground while the pelvis travels over it, so the feet cannot slide; it lands on the heel,
// rolls flat and leaves over the toe. Between two contacts the leg swings through the joint angles of a person at
// that speed. The pelvis, trunk, arms and head follow the same cycle.
//
// Phase 0 is the moment the near foot touches down and phase 0.5 the moment the far foot does, in every gait, so the
// gaits blend. Lengths are rig pixels of a survivor and scale with the legs of the body.

const {RAD, SIDES, blank, footTilt, forward, reach, sole} = require('./pose.cjs');
const {bridge, curve, lerp, mod} = require('./keys.cjs');

const TAU = Math.PI * 2;

// `from` is where the foot lands ahead of the pelvis, `duty` the share of the cycle it stays down. `roll` is the
// tilt of the planted foot; `thigh`, `knee` and `ankle` shape the swing. `low` and `high` are how far the pelvis
// hangs below its rest height, `top` the phase where it is highest.
const GAITS = {
  walk: {
    stride: 207, duty: 0.62, from: 49, low: 7.5, high: 1.6, top: 0.31,
    roll: [[0, 20], [0.075, 0], [0.38, 0], [0.5, -16], [0.62, -48], [0.7, -76]],
    thigh: [[0.72, 13], [0.82, 27], [0.91, 30]], knee: [[0.68, 55], [0.745, 60], [0.84, 40], [0.93, 11]],
    ankle: [[0.72, -9], [0.82, 0], [0.92, 1]],
    lean: [0, 1.6, 1.4], pitch: 1.1, look: 1, twist: 5, turn: 3.5,
    shoulder: [1, 20], elbow: [16, 10], wrist: [3, 6], lag: 0.055, bounce: 1.2,
  },
  jog: {
    stride: 290, duty: 0.37, from: 34, low: 12, high: 2, top: 0.435,
    roll: [[0, 9], [0.045, 0], [0.19, 0], [0.29, -20], [0.37, -50], [0.44, -80]],
    thigh: [[0.44, -17], [0.56, 6], [0.7, 33], [0.81, 41], [0.91, 38]],
    knee: [[0.46, 52], [0.58, 86], [0.66, 90], [0.78, 66], [0.9, 28]],
    ankle: [[0.46, -20], [0.62, -10], [0.8, 0], [0.92, 3]],
    lean: [0, 4, 2.5], pitch: 1.6, look: 2, twist: 6.5, turn: 4,
    shoulder: [-14, 25], elbow: [94, 14], wrist: [6, 7], lag: 0.05, bounce: 2.6,
  },
  run: {
    stride: 430, duty: 0.285, from: 35, low: 14, high: 1, top: 0.395,
    roll: [[0, 5], [0.03, 0], [0.13, 0], [0.21, -20], [0.285, -58], [0.34, -86]],
    thigh: [[0.35, -27], [0.5, 4], [0.64, 40], [0.76, 57], [0.87, 53]],
    knee: [[0.38, 55], [0.49, 98], [0.57, 112], [0.67, 104], [0.79, 68], [0.91, 28]],
    ankle: [[0.4, -24], [0.56, -14], [0.76, 0], [0.91, 4]],
    lean: [0, 7.5, 5.5], pitch: 2.2, look: 3, twist: 9, turn: 5.5,
    shoulder: [-10, 44], elbow: [92, 17], wrist: [4, 8], lag: 0.04, bounce: 3.2,
  },
  back: {
    stride: 176, duty: 0.6, from: -54, backward: true, low: 13, high: 7, top: 0.3,
    roll: [[0, -26], [0.1, 0], [0.42, 0], [0.52, 5], [0.6, 15], [0.66, 18]],
    thigh: [[0.7, 24], [0.8, 6], [0.9, -11]], knee: [[0.69, 36], [0.79, 57], [0.9, 48]],
    ankle: [[0.7, 3], [0.8, -3], [0.91, -14]],
    lean: [0, 4.6, 3.4], pitch: 1, look: 2, twist: -3, turn: -3,
    shoulder: [12, -8], elbow: [44, -5], wrist: [8, 4], lag: 0.05, bounce: 1.4,
  },
};

const LEGS = ['thigh', 'knee', 'ankle'];

function gaits(spec, J, solver) {
  const {scale, leg, map} = solver;
  const human = spec.face === 'human';
  // The far limbs are drawn a little behind the near ones.
  const far = J.back[0] / leg;
  const own = spec.gait;
  const thighBone = map.get('LegFrontLower').position;
  const shankBone = map.get('FootFront').position;

  // The numbers of one gait for this body: a shambling body takes shorter, lower steps and rolls its feet less.
  function numbers(name) {
    const g = GAITS[name];
    const size = own.stride;
    const flex = 0.5 + 0.5 * own.lift;
    return {
      ...g, stride: g.stride * size, from: g.from * size,
      low: g.low + own.crouch, high: g.high + own.crouch * 0.8,
      roll: g.roll.map(([u, tilt]) => [u, tilt * lerp(0.6, 1, own.lift)]),
      thigh: g.thigh.map(([u, value]) => [u, value * size]),
      knee: g.knee.map(([u, value]) => [u, value * flex]),
    };
  }

  // With a `hurt` near leg the body steps short on it, sinks over it and drags it behind. The distance of the cycle
  // and the phases stay near those of the gait, so the two blend.
  function gait(name, hurt = false) {
    const g = numbers(name);
    const bad = hurt ? 1 : 0;
    const roll = curve(g.roll);
    const limp = own.limp;
    // The far leg of a limping body lands late, reaches less far and drags.
    const legs = {
      F: {start: 0, duty: g.duty - 0.14 * bad, from: g.from * (1 - 0.62 * bad), flex: 1 - 0.62 * bad},
      B: {start: 0.5 + 0.05 * limp - 0.06 * bad, duty: g.duty - 0.06 * limp + 0.03 * bad,
        from: g.from * (1 - 0.45 * limp + 0.12 * bad) + far, flex: 1 - 0.45 * limp},
    };
    // How far the body gives way over the bad leg, and how it throws itself onto the good one.
    const sag = (phase) => bad * Math.max(0, Math.sin(TAU * (phase + 0.03)));
    const heave = (phase) => bad * Math.sin(TAU * (phase - 0.42));
    const bob = (phase) => lerp(g.low, g.high, 0.5 + 0.5 * Math.cos(TAU * 2 * (phase - g.top)));

    const trunk = (phase) => {
      const pose = blank();
      const twice = (late) => Math.sin(TAU * 2 * (phase - g.top - late));
      const once = (late) => Math.cos(TAU * (phase - 0.5 - late));
      pose.hipsY = bob(phase) + limp * 7 * Math.max(0, Math.sin(TAU * (phase - 0.52)));
      pose.hipsX = 0.8 * twice(0.02);
      pose.turn = -g.turn * once(0) * own.stride;
      pose.twist = g.twist * once(0.02) * (human ? 1 : 0.5);
      pose.hips = g.lean[0];
      pose.spine = g.lean[1] - g.pitch * own.sway * twice(0.03);
      pose.chest = g.lean[2] - g.pitch * own.sway * 0.8 * twice(0.07) + limp * 7 * Math.sin(TAU * (phase - 0.55));
      pose.look = g.look + g.pitch * own.sway * 0.7 * twice(0.14);
      pose.shrug = (name === 'run' ? 1.5 : 0) + 0.8 * twice(0.05);
      for (const [side, late] of [['F', 0], ['B', 0.5]]) {
        const swing = (delay) => Math.cos(TAU * (phase - 0.5 - late - delay));
        const [rest, reachOut] = g.shoulder;
        const arm = human ? 1 : own.arms;
        const loose = human ? 0 : 0.06;
        pose['sh' + side] = (human ? rest : rest * 0.3) + reachOut * arm * swing(loose);
        pose['el' + side] = (human ? g.elbow[0] : lerp(12, g.elbow[0], own.lift * 0.35))
          + g.elbow[1] * arm * swing(g.lag + loose);
        pose['wr' + side] = g.wrist[0] + g.wrist[1] * swing(g.lag * 2.2 + loose);
      }
      pose.shB += own.reach;
      pose.shF += own.reach * 0.45;
      pose.hipsY += 9 * sag(phase);
      pose.hipsX += 3 * heave(phase);
      pose.hips += 3 * sag(phase);
      pose.spine += 5 * bad + 5 * sag(phase);
      pose.chest += 4 * bad + 5 * sag(phase - 0.04);
      pose.look += 6 * sag(phase - 0.08);
      pose.shrug += 3 * sag(phase);
      pose.shF -= 7 * sag(phase);
      pose.shB += 12 * sag(phase);
      pose.elB += 14 * bad;
      pose.packY = -g.bounce * twice(0);
      pose.pack = -g.bounce * 0.8 * twice(0.06);
      return pose;
    };

    const stanceX = (u, stance) => stance.from + (g.backward ? 1 : -1) * g.stride * u;
    const planted = (phase, side, u) => {
      const pose = trunk(phase);
      pose[side + 'x'] = stanceX(u, legs[side]);
      pose[side + 't'] = roll(u);
      const solved = solver.solve(pose);
      return {
        thigh: solved['hip' + side] - solved.hips, knee: solved['kn' + side], ankle: solved['an' + side],
      };
    };
    const swings = {};
    for (const side of ['F', 'B']) {
      const {start, duty, flex} = legs[side];
      const step = 0.004;
      const leave = planted(start + duty, side, duty);
      const before = planted(start + duty - step, side, duty - step);
      const land = planted(start + 1, side, 0);
      const after = planted(start + 1 + step, side, step);
      swings[side] = Object.fromEntries(LEGS.map((joint) => {
        const inner = g[joint].map(([u, value]) => [1 - (1 - u) * (1 - duty) / (1 - g.duty),
          joint === 'ankle' ? value - (1 - flex) * 12 : value * flex]);
        return [joint, bridge([duty, leave[joint]], (leave[joint] - before[joint]) / step, inner,
          [1, land[joint]], (after[joint] - land[joint]) / step)];
      }));
    }

    // A swinging foot that would cut the ground is carried just above it.
    const clear = (pose, side) => {
      const foot = 'Foot' + SIDES[side];
      const world = forward(map, pose, scale);
      const lowest = Math.max(...sole(J, scale).map((local) => world.point(foot, local)[1]));
      const rise = lowest + 1.2 * scale;
      if (rise <= 0) return;
      const tilt = -world.get(foot).a / RAD;
      const hip = world.get('Leg' + SIDES[side] + 'Upper');
      const ankle = world.get(foot);
      const [a, b] = reach(thighBone, shankBone, [ankle.x - hip.x, ankle.y - rise - hip.y], world.get('Hips').a, 1);
      pose['hip' + side] = -a / RAD;
      pose['kn' + side] = b / RAD;
      pose['an' + side] = footTilt(pose, side, tilt);
    };

    return (time) => {
      const phase = mod(time, 1);
      const pose = trunk(phase);
      const swinging = [];
      for (const side of ['F', 'B']) {
        const u = mod(phase - legs[side].start, 1);
        if (u <= legs[side].duty + 1e-9) {
          pose[side + 'x'] = stanceX(u, legs[side]);
          pose[side + 't'] = roll(u);
        } else {
          pose['hip' + side] = swings[side].thigh(u) + pose.hips;
          pose['kn' + side] = Math.max(-3, swings[side].knee(u));
          pose['an' + side] = swings[side].ankle(u);
          swinging.push(side);
        }
      }
      const solved = solver.solve(pose);
      for (const side of swinging) clear(solved, side);
      return solved;
    };
  }

  // What the game needs to know of a gait: the distance of one cycle in rig pixels, and when each foot is down.
  function facts(name) {
    const g = numbers(name);
    const {limp} = own;
    return {
      stride: g.stride * leg,
      front: [0, g.duty],
      back: [0.5 + 0.05 * limp, mod(0.5 + 0.05 * limp + g.duty - 0.06 * limp, 1)],
    };
  }

  return {gait, facts};
}

module.exports = {GAITS, gaits};
