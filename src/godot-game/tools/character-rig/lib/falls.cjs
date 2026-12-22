'use strict';

// Dying, and the additive layers that lie over every other clip.

const {blank, sole} = require('./pose.cjs');
const {ease, timeline} = require('./keys.cjs');
const {STAND} = require('./stances.cjs');

// The legs of the standing pose as joint angles, because a falling body no longer stands on its feet.
function death(spec, J, solver) {
  const human = spec.face === 'human';
  const start = {...solver.solve({...STAND, look: 1})};
  const posture = spec.posture;
  const size = spec.legs;
  const height = -J.hips[1] / spec.scale;
  const first = {limp: 0};
  for (const key of Object.keys(blank())) first[key] = start[key];
  for (const key of ['spine', 'chest', 'neck', 'head']) first[key] -= posture[key];
  for (const side of ['F', 'B']) {
    first['sh' + side] -= posture.shoulder;
    first['el' + side] -= posture.elbow;
  }
  const lying = height - 17 * spec.depth - 2;

  // Forward: the knees give, the body drops on them, the trunk topples and the arms and the head arrive last.
  const forward = [
    [0, first],
    [0.1, {hipsX: -3, hipsY: 9, hips: -3, spine: -5, chest: -7, neck: -5, head: -9, hipF: 14, knF: 27, anF: 13,
      hipB: 24, knB: 37, anB: 13, shF: -7, elF: 20, shB: 4, elB: 22, shrug: 3}],
    [0.3, {hipsX: -2, hipsY: 36 * size, hips: 0, spine: -1, chest: 0, neck: 2, head: 4, hipF: 42, knF: 88, anF: 14,
      hipB: 50, knB: 92, anB: 12, shF: 14, elF: 34, shB: 24, elB: 36, shrug: 5}],
    [0.46, {hipsX: 1, hipsY: height - 60 * size, hips: 9, spine: 9, chest: 9, neck: 9, head: 13, hipF: 45, knF: 123,
      anF: -32, hipB: 50, knB: 126, anB: -30, shF: 24, elF: 22, shB: 36, elB: 24, shrug: -2, limp: 0.3}],
    [0.55, {hipsX: 6, hipsY: height - 57 * size, hips: 27, spine: 16, chest: 13, neck: 5, head: 6, hipF: 49, knF: 112,
      anF: -50, hipB: 55, knB: 114, anB: -48, shF: 30, elF: 16, shB: 46, elB: 20}],
    [0.72, {hipsX: 25, hipsY: height - 31 * size, hips: 68, spine: 10, chest: 2, neck: -10, head: -14, hipF: 34,
      knF: 47, anF: -60, hipB: 40, knB: 54, anB: -58, shF: 46, elF: 26, shB: 100, elB: 40, limp: 0.8}],
    [0.81, {hipsX: 33, hipsY: lying - 1, hips: 87, spine: 1, chest: -3, neck: -12, head: -20, hipF: 9, knF: 14,
      anF: -62, hipB: 15, knB: 20, anB: -60, shF: 24, elF: 26, shB: 146, elB: 30, limp: 1}],
    [0.87, {hipsX: 34, hipsY: lying - 4, hips: 85, spine: 3, chest: -1, neck: -4, head: -4, hipF: 13, knF: 22,
      hipB: 13, knB: 16, shF: 10, elF: 18, shB: 166, elB: 20}],
    [0.94, {hipsX: 35, hipsY: lying, hips: 87, spine: 0, chest: 0, neck: 0, head: -7, hipF: 8, knF: 9, hipB: 12,
      knB: 13, shF: 5, elF: 20, shB: 164, elB: 18, shrug: 0}],
    [1, {hipsX: 35, hipsY: lying, hips: 88, spine: 0, chest: 0, neck: -2, head: -10, hipF: 7, knF: 7, anF: -62,
      hipB: 12, knB: 13, anB: -60, shF: 4, elF: 24, shB: 160, elB: 22, wrF: 14, wrB: 10, twist: 0, turn: 0, limp: 1}],
  ];

  // Backward, for a body whose belly would hold it up: it sits down hard and rolls onto its back.
  const backward = [
    [0, first],
    [0.12, {hipsX: -4, hipsY: 8, hips: -4, spine: -3, chest: -5, neck: -6, head: -10, hipF: 20, knF: 32, anF: 8,
      hipB: 28, knB: 40, anB: 8, shF: 10, shB: 20, elF: 24, elB: 26}],
    [0.36, {hipsX: -24, hipsY: 46 * size, hips: -14, spine: 6, chest: 6, neck: 8, head: 12, hipF: 58, knF: 96, anF: 8,
      hipB: 66, knB: 98, anB: 6, shF: 44, elF: 30, shB: 54, elB: 34}],
    [0.52, {hipsX: -42, hipsY: height - 34 * size, hips: -24, spine: 12, chest: 12, neck: 14, head: 20, hipF: 64,
      knF: 84, anF: 0, hipB: 72, knB: 90, anB: 0, shF: 52, elF: 24, shB: 66, elB: 26, limp: 0.5}],
    [0.72, {hipsX: -46, hipsY: lying - 3, hips: -72, spine: -2, chest: -4, neck: 10, head: 18, hipF: 36, knF: 62,
      anF: -12, hipB: 24, knB: 58, anB: -16, shF: 60, elF: 26, shB: 84, elB: 30, limp: 0.9}],
    [0.82, {hipsX: -46, hipsY: lying, hips: -88, spine: -2, chest: 0, neck: 4, head: 8, hipF: 26, knF: 48, hipB: 8,
      knB: 24, shF: 40, elF: 18, shB: 110, elB: 26, limp: 1}],
    [0.89, {hipsX: -46, hipsY: lying - 2, hips: -87, neck: -1, head: -5, hipF: 27, knF: 52, hipB: 3, knB: 12, shF: 14,
      elF: 8, shB: 146, elB: 20}],
    [1, {hipsX: -46, hipsY: lying, hips: -88, spine: 0, chest: 0, neck: 0, head: -2, hipF: 26, knF: 50, anF: -18,
      hipB: 1, knB: 5, anB: -30, shF: 5, elF: 7, shB: 158, elB: 24, shrug: 0, twist: 0, turn: 0, wrF: 0, wrB: 8,
      limp: 1}],
  ];
  const at = timeline(human || spec.belly < 12 ? forward : backward);
  return settle(spec, J, solver, (t) => solver.solve({...blank(), ...at(t)}));
}

const FALL_STEPS = 96;
// How far the pelvis of a fallen body may lie from the place where it stood, in pixels.
const LANDING = 60;

// Lays a fall on the ground. The keys give the bend of the joints; the ground gives the place of the body: at every
// moment its lowest part touches the ground, and that part does not slide while the rest turns over it. A hand never
// goes into the ground.
function settle(spec, J, solver, pose) {
  const {scale} = solver;
  const wide = scale * spec.depth;
  const limb = scale * spec.limb;
  const head = scale * spec.head;
  const [heel, toe] = sole(J, scale);
  const parts = [
    ...['Front', 'Back'].flatMap((side) => [['Foot' + side, heel, 0], ['Foot' + side, toe, 0],
      ['Leg' + side + 'Lower', [0, 0], 9 * limb]]),
    ['Hips', [0, 2 * scale], 16 * wide + spec.belly * 0.2 * scale], ['Spine', [spec.belly * 0.4 * scale, 0], 15 * wide],
    ['Chest', [0, -12 * scale], 16 * wide + spec.chest * 1.5 * scale], ['Head', [0, -13 * head], 14 * head],
  ];
  const poses = [];
  let shift = 0;
  let before;
  for (let step = 0; step <= FALL_STEPS; step++) {
    const now = pose(step / FALL_STEPS);
    now.hipsX = 0;
    let world = solver.forward(now);
    const places = parts.map(([bone, local, radius]) => {
      const [x, y] = world.point(bone, local);
      return [x, y + radius];
    });
    let lowest = 0;
    places.forEach(([, y], index) => {
      if (y > places[lowest][1]) lowest = index;
    });
    now.hipsY -= places[lowest][1] / scale;
    if (before) shift -= places[lowest][0] - before[lowest][0];
    before = places;
    now.hipsX = shift / scale;
    world = solver.forward(now);
    for (const [side, name] of [['F', 'Front'], ['B', 'Back']]) {
      const [x, y] = world.point('Hand' + name, [2 * scale, 12 * scale]);
      const floor = -7.5 * limb;
      if (y <= floor) {
        // At the end the arms lie down: the whole arm turns at the shoulder until the hand rests on the ground.
        const [ox, oy] = world.point('Arm' + name + 'Upper', [0, 0]);
        const drop = Math.max(-1, Math.min(1, (floor - oy) / Math.hypot(x - ox, y - oy)));
        const flat = x > ox ? Math.asin(drop) : Math.PI - Math.asin(drop);
        const turn = ((Math.atan2(y - oy, x - ox) - flat) * 180 / Math.PI + 540) % 360 - 180;
        now['sh' + side] += turn * ease((step / FALL_STEPS - 0.8) / 0.15);
        continue;
      }
      const [shoulder, elbow] = solver.reachTo(now, world, side, [x, floor]);
      now['sh' + side] = shoulder + 360 * Math.round((now['sh' + side] - shoulder) / 360);
      now['el' + side] = elbow;
    }
    poses.push(now);
  }
  // The feet slip a little while the knees give and again as the trunk comes down, so the body ends near the place
  // where
  // it stood.
  const slip = poses.at(-1).hipsX - Math.max(-LANDING, Math.min(LANDING, poses.at(-1).hipsX));
  poses.forEach((now, step) => {
    const t = step / FALL_STEPS;
    now.hipsX -= slip * (0.5 * ease((t - 0.1) / 0.35) + 0.5 * ease((t - 0.52) / 0.32));
  });
  return (t) => poses[Math.round(t * FALL_STEPS)];
}

// Additive layers hold only the angles they add. The game scales them, so each is one pose.
const ADDITIVE = {
  // The recoil from a hit: the head snaps back, the chest caves, the shoulders come up.
  flinch: {spine: -4, chest: -11, neck: -7, head: -13, shF: -10, shB: -14, elF: 22, elB: 24, wrF: 10, wrB: 10,
    twist: -5, shrug: 5},
  // Exhaustion over any other motion: the back rounds, the head sinks, the arms hang heavy.
  tired: {spine: 8, chest: 10, neck: 7, head: 5, shF: 7, shB: 8, elF: -5, elB: -5, shrug: -4},
  // Leaning into speed. The legs turn back by as much as the pelvis turns, so the feet stay where they are.
  lean: {hips: 3, spine: 5, chest: 4, neck: -3, head: -6, hipF: 3, hipB: 3, shF: -5, shB: -5, elF: 4, elB: 4},
};

module.exports = {ADDITIVE, death};
