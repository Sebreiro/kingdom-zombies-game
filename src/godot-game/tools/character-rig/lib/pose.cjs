'use strict';

// Pose math of the clip generator: the anatomical pose vocabulary, its translation to bone tracks, forward
// kinematics and two-bone inverse kinematics.
//
// A pose is written the way a person describes a body (the figure faces right). Angles are degrees, lengths are rig
// pixels of a scale-1 body:
//   hipsX, hipsY   pelvis offset from rest (y positive is down)
//   hips, spine, chest, neck, head   forward lean is positive
//   shF, elF, wrF / shB, elB, wrB    near and far arm: shoulder forward, elbow flexed, wrist toward the palm
//   hipF, knF, anF / hipB, knB, anB  near and far leg: thigh forward, knee flexed, toes up
//   twist          the shoulder girdle turns: the near shoulder comes forward and the far one goes back
//   shrug          both shoulders rise
//   turn           the pelvis turns: the near hip comes forward and the far one goes back
//   foF, foB       foreshortening of an upper arm that points toward or away from the viewer (0 none, 0.6 strong)
//   packX, packY, pack, flap         the backpack bone: offset, rotation (clockwise), and its flap
//   nockF, nockB   how far the bow string is pulled behind the grip
// Godot rotations are clockwise-positive with y down, which gives the signs below.

const RAD = Math.PI / 180;

const SIGNS = {
  Hips: ['hips', 1], Spine: ['spine', 1], Chest: ['chest', 1], Neck: ['neck', 1], Head: ['head', 1],
  ArmFrontUpper: ['shF', -1], ArmFrontLower: ['elF', -1], HandFront: ['wrF', -1],
  ArmBackUpper: ['shB', -1], ArmBackLower: ['elB', -1], HandBack: ['wrB', -1],
  LegFrontUpper: ['hipF', -1], LegFrontLower: ['knF', 1], FootFront: ['anF', -1],
  LegBackUpper: ['hipB', -1], LegBackLower: ['knB', 1], FootBack: ['anB', -1],
  Pack: ['pack', 1], PackFlap: ['flap', 1],
};

const SIDES = {F: 'Front', B: 'Back'};

const KEYS = ['hipsX', 'hipsY', 'twist', 'shrug', 'turn', 'foF', 'foB', 'packX', 'packY',
  ...Object.values(SIGNS).map(([key]) => key)];

const blank = () => Object.fromEntries(KEYS.map((key) => [key, 0]));

// The moved bones of a pose: bone name -> [x, y] offset from its rest position in rig pixels. Bones that no clip
// moves are not listed.
function offsets(pose, bones, scale) {
  const at = (key) => (pose[key] ?? 0) * scale;
  const result = {
    Hips: [at('hipsX'), at('hipsY')],
    ArmFrontUpper: [at('twist'), -at('shrug')],
    ArmBackUpper: [-at('twist'), -at('shrug')],
    LegFrontUpper: [at('turn'), 0],
    LegBackUpper: [-at('turn'), 0],
    Pack: [at('packX'), at('packY')],
    NockFront: [0, -at('nockF')],
    NockBack: [0, -at('nockB')],
  };
  for (const [side, name] of Object.entries(SIDES)) {
    const lower = bones.get('Arm' + name + 'Lower').position;
    const short = pose['fo' + side] ?? 0;
    result['Elbow' + name] = [-lower[0] * short, -lower[1] * short];
    result['Arm' + name + 'Lower'] = result['Elbow' + name];
  }
  return result;
}

const rotate = (v, a) => [v[0] * Math.cos(a) - v[1] * Math.sin(a), v[0] * Math.sin(a) + v[1] * Math.cos(a)];

// World origin and accumulated angle of every bone for a pose, as a map with a `point(bone, local)` helper.
function forward(bones, pose, scale) {
  const byName = bones instanceof Map ? bones : new Map(bones.map((bone) => [bone.name, bone]));
  const moved = offsets(pose, byName, scale);
  const world = new Map();
  for (const bone of byName.values()) {
    const sign = SIGNS[bone.name];
    const angle = sign ? sign[1] * (pose[sign[0]] ?? 0) * RAD : 0;
    const shift = moved[bone.name] ?? [0, 0];
    const local = [bone.position[0] + shift[0], bone.position[1] + shift[1]];
    const parent = bone.parent ? world.get(bone.parent) : {x: 0, y: 0, a: 0};
    const offset = rotate(local, parent.a);
    world.set(bone.name, {x: parent.x + offset[0], y: parent.y + offset[1], a: parent.a + angle});
  }
  world.point = (bone, local) => point(world, bone, local);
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

// Where the ankle is when a foot stands on the ground: `x` is the ankle of the flat foot, a raised toe (tilt > 0)
// rolls the foot on its heel and a raised heel (tilt < 0) rolls it on its toe, and `lift` raises the whole foot.
function ankleOf(J, scale, x, lift, tilt) {
  const [heel, toe] = sole(J, scale);
  const pivot = tilt >= 0 ? heel : toe;
  const arm = rotate(pivot, -tilt * RAD);
  return [x + pivot[0] - arm[0], -lift - arm[1]];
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
  const distance = Math.min((l1 + l2) * 0.9995, Math.max(Math.abs(l1 - l2) + 0.5, Math.hypot(target[0], target[1])));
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

module.exports = {KEYS, RAD, SIDES, SIGNS, ankleOf, blank, footTilt, forward, normalize, offsets, point, reach, rotate,
  sole};
