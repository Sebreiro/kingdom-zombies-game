'use strict';

// Pose math of the clip generator: the anatomical pose vocabulary, its translation to bone rotations, forward
// kinematics, two-bone inverse kinematics and ground planting.
//
// A pose is written in degrees the way a person describes a body (the figure faces right):
//   hipsX, hipsY   pelvis offset from rest in rig pixels of a scale-1 body (y positive is down)
//   hips, spine, chest, neck, head   forward lean is positive
//   shF, elF, wrF / shB, elB, wrB    near and far arm: shoulder forward, elbow flexed, wrist toward the palm
//   hipF, knF, anF / hipB, knB, anB  near and far leg: thigh forward, knee flexed, toes up
// Godot rotations are clockwise-positive with y down, which gives the signs below.

const RAD = Math.PI / 180;

const SIGNS = {
  Hips: ['hips', 1], Spine: ['spine', 1], Chest: ['chest', 1], Neck: ['neck', 1], Head: ['head', 1],
  ArmFrontUpper: ['shF', -1], ArmFrontLower: ['elF', -1], HandFront: ['wrF', -1],
  ArmBackUpper: ['shB', -1], ArmBackLower: ['elB', -1], HandBack: ['wrB', -1],
  LegFrontUpper: ['hipF', -1], LegFrontLower: ['knF', 1], FootFront: ['anF', -1],
  LegBackUpper: ['hipB', -1], LegBackLower: ['knB', 1], FootBack: ['anB', -1],
};

const KEYS = ['hipsX', 'hipsY', ...Object.values(SIGNS).map(([key]) => key)];

const blank = () => Object.fromEntries(KEYS.map((key) => [key, 0]));

// Bone rotations in radians for a pose.
function rotations(pose) {
  const result = {};
  for (const [bone, [key, sign]] of Object.entries(SIGNS)) result[bone] = sign * (pose[key] ?? 0) * RAD;
  return result;
}

const rotate = (v, a) => [v[0] * Math.cos(a) - v[1] * Math.sin(a), v[0] * Math.sin(a) + v[1] * Math.cos(a)];

// World origin and accumulated angle of every bone for a pose. `scale` converts hipsX/hipsY to rig pixels.
function forward(bones, pose, scale) {
  const turn = rotations(pose);
  const world = new Map();
  for (const bone of bones) {
    const angle = turn[bone.name] ?? 0;
    if (!bone.parent) {
      world.set(bone.name, {
        x: bone.position[0] + (pose.hipsX ?? 0) * scale, y: bone.position[1] + (pose.hipsY ?? 0) * scale, a: angle,
      });
      continue;
    }
    const parent = world.get(bone.parent);
    const offset = rotate(bone.position, parent.a);
    world.set(bone.name, {x: parent.x + offset[0], y: parent.y + offset[1], a: parent.a + angle});
  }
  return world;
}

function point(world, bone, local) {
  const frame = world.get(bone);
  const offset = rotate(local, frame.a);
  return [frame.x + offset[0], frame.y + offset[1]];
}

// The two sole points (heel, toe) of a foot in the foot bone's space.
function sole(J, scale) {
  const height = -J.ankle[1];
  return [[-7 * scale, height], [J.toe[0] - J.ankle[0], height]];
}

// Moves the pelvis vertically so the lowest sole point touches the ground (y = 0), then lifts it by `air`.
function plant(bones, J, pose, scale, air = 0) {
  const world = forward(bones, pose, scale);
  let lowest = -Infinity;
  for (const foot of ['FootFront', 'FootBack']) {
    for (const local of sole(J, scale)) lowest = Math.max(lowest, point(world, foot, local)[1]);
  }
  return {...pose, hipsY: (pose.hipsY ?? 0) - lowest / scale - air};
}

// The ankle angle that gives a foot the wanted world tilt (toes up positive) for the leg angles of the pose.
function footTilt(pose, side, tilt = 0) {
  return tilt + (pose.hips ?? 0) - pose['hip' + side] + pose['kn' + side];
}

// Two-bone inverse kinematics. v1 and v2 are the rest vectors of the two segments, `target` is relative to the first
// joint, `parentAngle` is the accumulated angle of the parent bone, and `bend` picks the side the middle joint bends
// to (-1 for an elbow, 1 for a knee, in rig rotation terms). Returns the two local rotations in radians.
function reach(v1, v2, target, parentAngle, bend) {
  const l1 = Math.hypot(v1[0], v1[1]);
  const l2 = Math.hypot(v2[0], v2[1]);
  const distance = Math.min(l1 + l2 - 0.5, Math.max(Math.abs(l1 - l2) + 0.5, Math.hypot(target[0], target[1])));
  const rest = Math.atan2(v2[1], v2[0]) - Math.atan2(v1[1], v1[0]);
  const between = Math.acos(Math.min(1, Math.max(-1, (distance * distance - l1 * l1 - l2 * l2) / (2 * l1 * l2))));
  const lower = bend * between - rest;
  const tip = [v1[0] + rotate(v2, lower)[0], v1[1] + rotate(v2, lower)[1]];
  const upperWorld = Math.atan2(target[1], target[0]) - Math.atan2(tip[1], tip[0]);
  return [normalize(upperWorld - parentAngle), normalize(lower)];
}

function normalize(angle) {
  let value = angle;
  while (value > Math.PI) value -= 2 * Math.PI;
  while (value < -Math.PI) value += 2 * Math.PI;
  return value;
}

// A smooth curve through control points [x, value]. Periodic curves repeat every 1.
function curve(points, periodic = false) {
  const sorted = [...points].sort((a, b) => a[0] - b[0]);
  const count = sorted.length;
  const get = (index) => {
    if (!periodic) return sorted[Math.min(count - 1, Math.max(0, index))];
    const wrapped = ((index % count) + count) % count;
    return [sorted[wrapped][0] + Math.floor(index / count), sorted[wrapped][1]];
  };
  return (x) => {
    const t = periodic ? x - Math.floor(x) : Math.min(sorted[count - 1][0], Math.max(sorted[0][0], x));
    let index = 0;
    if (periodic) {
      index = -1;
      for (let i = 0; i < count; i++) if (sorted[i][0] <= t) index = i;
    } else {
      while (index < count - 2 && sorted[index + 1][0] <= t) index++;
    }
    const p0 = get(index - 1);
    const p1 = get(index);
    const p2 = get(index + 1);
    const p3 = get(index + 2);
    const span = p2[0] - p1[0];
    if (span <= 0) return p1[1];
    const u = (t - p1[0]) / span;
    const m1 = (p2[1] - p0[1]) / (p2[0] - p0[0]) * span;
    const m2 = (p3[1] - p1[1]) / (p3[0] - p1[0]) * span;
    const u2 = u * u;
    const u3 = u2 * u;
    return (2 * u3 - 3 * u2 + 1) * p1[1] + (u3 - 2 * u2 + u) * m1 + (-2 * u3 + 3 * u2) * p2[1] + (u3 - u2) * m2;
  };
}

module.exports = {KEYS, RAD, SIGNS, blank, curve, footTilt, forward, plant, point, reach, rotate, rotations, sole};
