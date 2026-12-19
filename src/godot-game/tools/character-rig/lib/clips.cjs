'use strict';

// The clip library of one body. Every clip is a function of time that returns an anatomical pose; the generator
// samples it at a fixed rate into keyframes. Clips are authored once and adapt to each body through its measurements,
// posture and gait numbers.

const {blank, curve, footTilt, forward, plant, point, reach, RAD} = require('./pose.cjs');

const FPS = 24;
// Where a held thing sits in the hand, in hand space of a scale-1 body, and how far behind it the bow string is
// braced and drawn.
const GRIP = [2, 12];
const BRACE = 20;
const DRAW = 74;
// Bow clips cover aim elevations from -AIM_LIMIT to AIM_LIMIT degrees across their length.
const AIM_LIMIT = 90;
const TAU = Math.PI * 2;

const GAITS = {
  walk: {
    contact: [0.03, 0.5], lean: 3, air: 0, elbow: 14, swing: 0.75,
    hip: [[0, 26], [0.15, 14], [0.3, 0], [0.45, -14], [0.58, -20], [0.7, -6], [0.82, 18], [0.92, 28]],
    knee: [[0, 4], [0.08, 14], [0.18, 12], [0.35, 5], [0.5, 10], [0.6, 36], [0.72, 62], [0.84, 40], [0.94, 8]],
    foot: [[0, 12], [0.06, 0], [0.5, 0], [0.6, -28], [0.7, -30], [0.82, -8], [0.92, 10]],
  },
  jog: {
    contact: [0.04, 0.32], lean: 9, air: 7, elbow: 80, swing: 0.9,
    hip: [[0, 30], [0.12, 16], [0.25, -2], [0.35, -22], [0.45, -26], [0.6, 0], [0.78, 38], [0.9, 40]],
    knee: [[0, 14], [0.1, 30], [0.2, 26], [0.33, 14], [0.45, 50], [0.6, 98], [0.75, 84], [0.88, 36]],
    foot: [[0, 6], [0.04, 0], [0.3, 0], [0.4, -30], [0.55, -40], [0.75, -12], [0.92, 6]],
  },
  run: {
    contact: [0.04, 0.28], lean: 15, air: 11, elbow: 92, swing: 1.1,
    hip: [[0, 38], [0.1, 22], [0.22, -4], [0.32, -30], [0.42, -34], [0.58, 4], [0.76, 50], [0.9, 52]],
    knee: [[0, 16], [0.08, 34], [0.18, 28], [0.3, 12], [0.42, 60], [0.58, 118], [0.74, 96], [0.88, 40]],
    foot: [[0, 4], [0.04, 0], [0.26, 0], [0.36, -34], [0.52, -46], [0.74, -14], [0.92, 4]],
  },
};

function library(spec, J, bones) {
  const scale = spec.scale;
  const posture = spec.posture;
  const zombie = spec.face !== 'human';

  const finish = (pose) => ({
    ...pose,
    spine: pose.spine + posture.spine,
    chest: pose.chest + posture.chest,
    neck: pose.neck + posture.neck,
    head: pose.head + posture.head,
    shF: pose.shF + posture.shoulder,
    shB: pose.shB + posture.shoulder,
    elF: pose.elF + posture.elbow,
    elB: pose.elB + posture.elbow,
  });
  const grounded = (pose, air = 0) => plant(bones, J, pose, scale, air);
  const flatFeet = (pose) => ({...pose, anF: footTilt(pose, 'F'), anB: footTilt(pose, 'B')});

  // The relaxed standing pose every other clip starts from.
  const stand = () => ({...blank(), hipF: 5, knF: 6, hipB: -5, knB: 7, shF: 4, elF: 10, shB: -3, elB: 8});

  const idle = (t) => {
    const breath = Math.sin(TAU * t / 3);
    const pose = stand();
    pose.chest = 1.2 * breath;
    pose.spine = -0.5 * breath;
    pose.head = -0.7 * breath + (zombie ? 2.5 * Math.sin(TAU * t / 1.5) : 0);
    pose.shF += 1.5 * breath;
    pose.shB -= 1.5 * breath;
    pose.elF += 2 * breath;
    pose.knF += 0.8 * breath;
    pose.knB += 0.8 * breath;
    pose.hips = zombie ? 1.5 * Math.sin(TAU * t / 3 + 1) : 0;
    return grounded(flatFeet(pose));
  };

  const gait = (name) => {
    const g = GAITS[name];
    const stride = spec.gait.stride;
    const lift = spec.gait.lift;
    const hip = curve(g.hip, true);
    const knee = curve(g.knee, true);
    const foot = curve(g.foot, true);
    const air = (phase) => g.air * Math.max(0, Math.sin(TAU * 2 * (phase - g.contact[1] - 0.02))) ** 1.5;
    return (phase) => {
      const pose = blank();
      const back = phase + 0.5;
      const limp = spec.gait.limp;
      pose.hipF = hip(phase) * stride;
      pose.knF = knee(phase) * (0.55 + 0.45 * lift);
      pose.hipB = hip(back) * stride * (1 - 0.4 * limp);
      pose.knB = knee(back) * (0.55 + 0.45 * lift) * (1 - 0.5 * limp);
      pose.hips = g.lean * 0.35 + spec.gait.sway * 0.8 * Math.sin(TAU * 2 * phase);
      pose.spine = g.lean * 0.4;
      pose.chest = g.lean * 0.25 + spec.gait.sway * 1.2 * Math.sin(TAU * 2 * phase + 0.6)
        + limp * 6 * Math.sin(TAU * phase);
      pose.head = -g.lean * 0.6 - spec.gait.sway * 0.8 * Math.sin(TAU * 2 * phase + 0.6);
      const arm = zombie ? 0.35 : 1;
      pose.shF = hip(back) * g.swing * arm;
      pose.shB = hip(phase) * g.swing * arm;
      pose.elF = g.elbow + Math.max(0, pose.shF) * 0.35;
      pose.elB = g.elbow + Math.max(0, pose.shB) * 0.35;
      pose.anF = footTilt(pose, 'F', foot(phase));
      pose.anB = footTilt(pose, 'B', foot(back) * (1 - 0.5 * limp));
      return grounded(pose, air(phase));
    };
  };

  // Rig pixels the body travels per cycle of a gait: the stance foot is still on the ground while the pelvis moves.
  const strideOf = (name) => {
    const g = GAITS[name];
    const pose = gait(name);
    const ankle = (phase) => point(forward(bones, finish(pose(phase)), scale), 'FootFront', [0, 0])[0];
    const start = g.contact[0] + (g.contact[1] - g.contact[0]) * 0.2;
    const end = g.contact[0] + (g.contact[1] - g.contact[0]) * 0.8;
    return (ankle(start) - ankle(end)) / (end - start);
  };

  const jump = (t) => {
    const u = t / 0.8;
    const tuck = curve([[0, 0], [0.12, 0.1], [0.4, 1], [0.7, 0.55], [1, 0.25]])(u);
    const pose = blank();
    pose.hipF = 8 + 52 * tuck;
    pose.knF = 10 + 70 * tuck;
    pose.hipB = -18 + 30 * tuck;
    pose.knB = 20 + 60 * tuck;
    pose.anF = -20 + 10 * tuck;
    pose.anB = -34 + 14 * tuck;
    pose.spine = 4 + 6 * tuck;
    pose.chest = 3;
    pose.head = -6;
    pose.shF = curve([[0, 60], [0.15, 120], [0.5, 80], [1, 30]])(u);
    pose.shB = curve([[0, 40], [0.15, 100], [0.5, 60], [1, 10]])(u);
    pose.elF = 50;
    pose.elB = 50;
    return grounded(pose);
  };

  // Arm keys of the strike styles: [time, shoulder, elbow, wrist]. A swung weapon sits about 65 degrees off the
  // forearm in the fist and a thrust weapon about 20, so the wrist stays near neutral in both.
  const STRIKES = {
    swing: [[0, 25, 70, -10], [0.2, 140, 80, 10], [0.32, 70, 10, -25], [0.42, 40, 5, -25], [0.7, 30, 50, -10],
      [1, 25, 70, -10]],
    thrust: [[0, 10, 80, -5], [0.18, -25, 112, -8], [0.32, 75, 8, -8], [0.45, 70, 12, -6], [0.72, 20, 70, -5],
      [1, 10, 80, -5]],
    punch: [[0, 15, 95, -5], [0.18, -20, 120, -10], [0.32, 78, 6, 0], [0.42, 70, 14, 0], [0.7, 25, 85, -5],
      [1, 15, 95, -5]],
    none: [[0, 4, 10, 0], [1, 4, 10, 0]],
  };
  const armAt = (keys, t, periodic = false) => ({
    shoulder: curve(keys.map((key) => [key[0], key[1]]), periodic)(t),
    elbow: curve(keys.map((key) => [key[0], key[2]]), periodic)(t),
    wrist: curve(keys.map((key) => [key[0], key[3]]), periodic)(t),
  });
  const setArm = (pose, side, arm) => {
    pose['sh' + side] = arm.shoulder - posture.shoulder;
    pose['el' + side] = arm.elbow - posture.elbow;
    pose['wr' + side] = arm.wrist;
  };
  const strike = (front, backStyle) => (t) => {
    const pose = stand();
    const body = curve([[0, 0], [0.2, -1], [0.32, 1], [0.45, 0.9], [0.75, 0.2], [1, 0]])(t);
    pose.spine = 5 * body;
    pose.chest = 9 * body;
    pose.head = -5 * body;
    pose.hipsX = 3 * Math.max(0, body);
    setArm(pose, 'F', armAt(STRIKES[front], t));
    setArm(pose, 'B', armAt(STRIKES[backStyle], t));
    return grounded(flatFeet(pose));
  };

  // A repeated tool blow: keys are [time, shoulder, elbow, wrist, body lean].
  const tool = (keys) => (t) => {
    const pose = stand();
    const body = curve(keys.map((key) => [key[0], key[4]]), true)(t);
    pose.spine = 8 + 5 * body;
    pose.chest = 6 + 8 * body;
    pose.head = -6 - 4 * body;
    setArm(pose, 'F', armAt(keys, t, true));
    pose.shB = 20;
    pose.elB = 40;
    return grounded(flatFeet(pose));
  };

  // Bow poses. Clip time maps the aim elevation from -AIM_LIMIT to AIM_LIMIT degrees; `draw` is 0 for the braced
  // bow and 1 at full draw. The bow arm points along the aim and the other hand holds the string at the nock.
  const bow = (side, draw) => (t) => {
    const elevation = -AIM_LIMIT + 2 * AIM_LIMIT * t;
    const other = side === 'F' ? 'B' : 'F';
    const names = {F: 'Front', B: 'Back'};
    const pose = stand();
    pose.spine = -elevation * 0.12;
    pose.chest = -elevation * 0.1 - 2;
    pose.head = -elevation * 0.35;
    let ready = finish(pose);
    const lean = ready.hips + ready.spine + ready.chest;
    pose['sh' + side] = 90 + elevation + lean - posture.shoulder;
    pose['el' + side] = 6 - posture.elbow;
    pose['wr' + side] = 0;
    pose['nock' + side] = BRACE + (DRAW - BRACE) * draw;
    ready = finish(pose);
    const world = forward(bones, ready, scale);
    const hand = 'Hand' + names[side];
    const nock = point(world, hand, [GRIP[0] * scale, (GRIP[1] - ready['nock' + side]) * scale]);
    const upper = bones.find((bone) => bone.name === 'Arm' + names[other] + 'Upper');
    const lower = bones.find((bone) => bone.name === 'Arm' + names[other] + 'Lower');
    const tip = bones.find((bone) => bone.name === 'Hand' + names[other]);
    const origin = point(world, 'Chest', upper.position);
    const palm = [GRIP[0] * scale, GRIP[1] * scale];
    const forearm = [tip.position[0] + palm[0], tip.position[1] + palm[1]];
    const [first, second] = reach(lower.position, forearm, [nock[0] - origin[0], nock[1] - origin[1]],
      world.get('Chest').a, -1);
    pose['sh' + other] = -first / RAD - posture.shoulder;
    pose['el' + other] = -second / RAD - posture.elbow;
    pose['wr' + other] = 0;
    return grounded(flatFeet(pose));
  };

  const carry = (t) => {
    const bob = Math.sin(TAU * t / 0.8);
    const pose = stand();
    pose.spine = -3;
    pose.chest = -2;
    pose.shF = 38 + bob - posture.shoulder;
    pose.elF = 78 - posture.elbow;
    pose.shB = 42 + bob - posture.shoulder;
    pose.elB = 74 - posture.elbow;
    pose.wrF = 20;
    pose.wrB = 20;
    return grounded(flatFeet(pose));
  };

  const reachOut = (t) => {
    const out = curve([[0, 0], [0.35, 1], [0.6, 1], [1, 0]])(t);
    const pose = stand();
    pose.spine = 8 * out;
    pose.chest = 8 * out;
    pose.head = -6 * out;
    pose.shF = 4 + 66 * out;
    pose.elF = 10 + 20 * out;
    pose.shB = -3 + 20 * out;
    pose.elB = 8 + 30 * out;
    return grounded(flatFeet(pose));
  };

  const eat = (t) => {
    const up = curve([[0, 0], [0.3, 1], [0.6, 1], [1, 0]])(t);
    const pose = stand();
    pose.head = 6 * up;
    pose.neck = 4 * up;
    pose.shF = 4 + 50 * up;
    pose.elF = 10 + 128 * up;
    pose.wrF = 20 * up;
    return grounded(flatFeet(pose));
  };

  const spit = (t) => {
    const rear = curve([[0, 0], [0.4, -1], [0.56, -1], [0.66, 1.2], [0.8, 0.6], [1, 0]])(t);
    const pose = stand();
    pose.spine = 6 * rear;
    pose.chest = 8 * rear;
    pose.neck = 16 * rear;
    pose.head = 12 * rear;
    pose.shF = 4 - 14 * rear;
    pose.shB = -3 - 14 * rear;
    return grounded(flatFeet(pose));
  };

  // Legs that put both feet flat on the ground at the given distances ahead of the pelvis.
  const legsTo = (pose, frontX, backX) => {
    const world = forward(bones, pose, scale);
    const hips = world.get('Hips');
    for (const [side, x] of [['Front', frontX], ['Back', backX]]) {
      const upper = bones.find((bone) => bone.name === 'Leg' + side + 'Upper');
      const lower = bones.find((bone) => bone.name === 'Leg' + side + 'Lower');
      const foot = bones.find((bone) => bone.name === 'Foot' + side);
      const origin = point(world, 'Hips', upper.position);
      const target = [hips.x + x * scale - origin[0], J.ankle[1] - origin[1]];
      const [a, b] = reach(lower.position, foot.position, target, hips.a, 1);
      const key = side === 'Front' ? 'F' : 'B';
      pose['hip' + key] = -a / RAD;
      pose['kn' + key] = b / RAD;
    }
    return flatFeet(pose);
  };

  const squat = (depth, lean, frontX, backX) => {
    const pose = blank();
    pose.hipsY = depth;
    pose.hips = lean * 0.3;
    pose.spine = lean * 0.4;
    pose.chest = lean * 0.3;
    pose.head = -lean * 0.5;
    return legsTo(pose, frontX, backX);
  };

  const sit = (t) => {
    const breath = Math.sin(TAU * t / 3);
    const pose = squat(-J.hips[1] / scale - 24 * spec.depth, 22, 58, 46);
    pose.hipsX = -6;
    pose.chest += breath;
    pose.shF = 52 + breath;
    pose.elF = 38;
    pose.shB = 48 - breath;
    pose.elB = 40;
    return pose;
  };

  const gather = (t) => {
    const down = curve([[0, 0.75], [0.3, 1], [0.6, 0.85], [1, 0.75]], true)(t);
    const pose = squat(46 * down, 62 * down, 20, -24);
    pose.shF = 70 + 16 * Math.sin(TAU * t);
    pose.elF = 24;
    pose.shB = 50 - 12 * Math.sin(TAU * t);
    pose.elB = 30;
    return pose;
  };

  const death = (t) => {
    const fall = curve([[0, 0], [0.3, 0.22], [0.62, 0.78], [0.85, 1], [1, 1]])(t);
    const settle = curve([[0, 0], [0.6, 0], [0.85, 1], [1, 1]])(t);
    const lying = -J.hips[1] / scale - 17 * spec.depth - 2;
    const pose = blank();
    pose.hips = -88 * fall;
    pose.hipsY = lying * curve([[0, 0], [0.3, 0.2], [0.62, 0.72], [0.85, 1], [1, 1]])(t);
    pose.hipsX = -34 * fall;
    pose.spine = -6 * (1 - settle) * fall;
    pose.chest = -8 * (1 - settle) * fall + 2 * settle;
    pose.neck = -posture.neck * settle;
    pose.head = 14 * (1 - settle) * fall - (posture.head + 4) * settle;
    pose.hipF = 30 * fall * (1 - settle) + 14 * settle;
    pose.knF = 56 * fall * (1 - settle) + 26 * settle;
    pose.hipB = 12 * fall * (1 - settle) - 2 * settle;
    pose.knB = 70 * fall * (1 - settle) + 6 * settle;
    pose.anF = -24 * fall;
    pose.anB = -30 * fall;
    pose.shF = 40 * fall * (1 - settle) + (8 - posture.shoulder) * settle;
    pose.elF = 30 * fall * (1 - settle) + (6 - posture.elbow) * settle;
    pose.shB = 60 * fall * (1 - settle) + (3 - posture.shoulder) * settle;
    pose.elB = 40 * fall * (1 - settle) + (4 - posture.elbow) * settle;
    return pose;
  };

  const strides = {walk: strideOf('walk'), jog: strideOf('jog'), run: strideOf('run')};
  const clips = [];
  const add = (name, length, loop, pose, extra = {}) => {
    const count = Math.max(1, Math.round(length * FPS));
    const samples = [];
    for (let index = 0; index <= count; index++) {
      const t = length * index / count;
      samples.push({t, pose: extra.raw ? pose(t) : finish(pose(t))});
    }
    clips.push({name, length, loop, samples, ...extra});
  };

  add('idle', 3, true, idle);
  for (const name of ['walk', 'jog', 'run']) add(name, 1, true, gait(name));
  add('jump', 0.8, false, jump);
  for (const front of STYLES) {
    for (const back of STYLES) {
      if (front === 'none' && back === 'none') continue;
      add('strike_' + front + '_' + back, 1, false, strike(front, back));
    }
  }
  add('hammer', 1, true, tool([[0, 60, 60, -10, 0], [0.25, 112, 92, 5, -0.6], [0.5, 58, 28, -25, 1],
    [0.75, 60, 50, -15, 0.3]]));
  add('chop', 1, true, tool([[0, 50, 60, -10, 0], [0.25, 96, 100, 10, -0.8], [0.45, 46, 22, -30, 1],
    [0.75, 50, 50, -15, 0.3]]));
  for (const [side, name] of [['F', 'front'], ['B', 'back']]) {
    add('bow_hold_' + name, 1, false, bow(side, 0), {nock: true});
    add('bow_drawn_' + name, 1, false, bow(side, 1), {nock: true});
  }
  add('carry', 0.8, true, carry);
  add('reach', 1, false, reachOut);
  add('eat', 1, false, eat);
  add('spit', 1, false, spit);
  add('sit', 3, true, sit);
  add('gather', 1, true, gather);
  add('death', 1, false, death);
  add('flinch', 0.1, false, () => ({...blank(), spine: -4, chest: -10, neck: -4, head: -12, shF: -16, shB: -18,
    elF: 12, elB: 12}), {raw: true, additive: true});
  return {clips, strides};
}

// Clips that only move the upper body; they are blended over the legs.
const STYLES = ['none', 'punch', 'thrust', 'swing'];
const STRIKE_CLIPS = STYLES.flatMap((front) => STYLES.map((back) => 'strike_' + front + '_' + back)).slice(1);
const UPPER = [...STRIKE_CLIPS, 'hammer', 'chop', 'carry', 'reach', 'eat', 'spit'];
// Clips that take the whole body.
const FULL = ['sit', 'gather', 'death'];
const LOCOMOTION = ['idle', 'walk', 'jog', 'run', 'jump'];

module.exports = {AIM_LIMIT, BRACE, DRAW, FPS, FULL, GRIP, LOCOMOTION, STYLES, UPPER, library};
