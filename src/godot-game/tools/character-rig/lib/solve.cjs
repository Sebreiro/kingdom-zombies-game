'use strict';

// Turns an authored pose into the joint angles of one body. The author says where the feet stand and what the hands
// touch; the solver adds the posture of the body, keeps planted feet exactly on the ground and bends the limbs.
//
// Besides the channels of pose.cjs an authored pose may hold:
//   Fx, Fy, Ft / Bx, By, Bt   near and far foot: ankle position of the flat foot, lift, tilt (toes up is positive)
//   look                      the pitch the head keeps in the world, whatever the trunk does (down is positive)
//   air                       true: the feet are not on the ground, so a leg too short for its target just stretches
//   limp                      0 to 1: how much of the posture of the body is gone, for a body that lies
//   aim                       true: the arm angles are measured in the world instead of from the leaning chest
//   F@<spot>, B@<spot>        how far (0 to 1) a hand goes to a spot of the body, for example F@mouth
//   whF, whB                  the world direction of the hand (0 down, 90 forward), instead of the wrist angle
//   ownF, ownB                0 to 1: how much of the wrist angle stays all the same, for a hand that comes or goes
//   F@soil with soilFx, soilFy, whF (and the same for B)   the hand goes to this place over the ground: its middle
//                             forward from the feet, its lowest drawn point up from the ground line, the hand held in
//                             the world direction whF

const {handPoints} = require('./figure.cjs');
const {RAD, SIDES, ankleOf, footTilt, forward, reach, rotate} = require('./pose.cjs');

// Where a held thing sits in the hand, in hand space of a scale-1 body.
const GRIP = [2, 12];
const LONGEST = 0.9985;

function solver(spec, J, bones) {
  const scale = spec.scale;
  const leg = scale * spec.legs;
  const k = scale * spec.head;
  const posture = spec.posture;
  const map = new Map(bones.map((bone) => [bone.name, bone]));
  const rest = (name) => map.get(name).position;
  const length = (v) => Math.hypot(v[0], v[1]);
  const thigh = rest('LegFrontLower');
  const shank = rest('FootFront');
  const forearm = rest('HandFront');
  const upperArm = rest('ArmFrontLower');
  const legLength = (length(thigh) + length(shank)) * LONGEST;
  const wide = scale * spec.depth;
  // The outline of the drawn hand, measured from the wrist. A dead hand is longer than a fist.
  const hand = handPoints(spec, J, [0, 0]).map(([x, y]) => [x - J.wrist[0], y - J.wrist[1]]);

  // The spots a hand can reach for. Each gives the place of the palm in rig space.
  const spots = {
    mouth: (world) => world.point('Head', [19 * k, -1 * k]),
    chin: (world) => world.point('Head', [15 * k, 9 * k]),
    guard: (world) => world.point('Head', [25 * k, 6 * k]),
    brow: (world) => world.point('Head', [15 * k, -19 * k]),
    hair: (world) => world.point('Head', [-8 * k, -31 * k]),
    nape: (world) => world.point('Head', [-14 * k, -6 * k]),
    chest: (world) => world.point('Chest', [17 * wide, -4 * scale]),
    strap: (world) => world.point('Chest', [12 * wide, -17 * scale]),
    shield: (world, side) => world.point('Chest', [30 * wide + (side === 'B' ? 27 : 21) * scale, -11 * scale]),
    belly: (world) => world.point('Spine', [22 * wide, 2 * scale]),
    wound: (world, side) => world.point('Spine', side === 'B' ? [27 * wide + spec.belly * 0.8 * scale, 8 * scale]
      : [15 * wide + spec.belly * 0.6 * scale, 8 * scale]),
    belt: (world) => world.point('Hips', [15 * wide, -8 * scale]),
    pocket: (world) => world.point('Hips', [7 * wide, 6 * scale]),
    rear: (world) => world.point('Hips', [-15 * wide, 4 * scale]),
    behind: (world) => world.point('Chest', [-22 * wide, 14 * scale]),
    thigh: (world, side) => world.point('Leg' + SIDES[side] + 'Upper', [13 * scale * spec.limb, 0.66 * thigh[1]]),
    knee: (world, side) => world.point('Leg' + SIDES[side] + 'Lower', [10 * scale * spec.limb, -4 * scale]),
    haft: (world) => world.point('HandFront', [(GRIP[0] + 17) * scale, (GRIP[1] + 8) * scale]),
    packtop: (world) => world.point('Pack', [21 * scale, -6 * scale]),
    packin: (world) => world.point('Pack', [22 * scale, 22 * scale]),
    packlow: (world) => world.point('Pack', [16 * scale, 56 * scale]),
    packflap: (world) => world.point('Pack', [18 * scale, 14 * scale]),
  };

  const lean = (pose) => pose.hips + pose.spine + pose.chest;

  // The far foot stands a touch higher than the near one, as the far limbs are drawn.
  function plantFeet(pose, feet) {
    // Lower the pelvis when a planted foot would be out of reach, so it never floats. In the air the leg just
    // stretches.
    for (let pass = 0; pass < 2 && !pose.air; pass++) {
      const world = forward(map, pose, scale);
      let drop = 0;
      for (const [side, foot] of Object.entries(feet)) {
        const hip = world.get('Leg' + SIDES[side] + 'Upper');
        const dx = foot.ankle[0] - hip.x;
        const dy = foot.ankle[1] - hip.y;
        const limit = Math.sqrt(Math.max(0, legLength * legLength - dx * dx));
        drop = Math.max(drop, dy - limit);
      }
      if (drop > 0) pose.hipsY += drop / scale;
    }
    const world = forward(map, pose, scale);
    for (const [side, foot] of Object.entries(feet)) {
      const hip = world.get('Leg' + SIDES[side] + 'Upper');
      const [a, b] = reach(thigh, shank, [foot.ankle[0] - hip.x, foot.ankle[1] - hip.y], world.get('Hips').a, 1);
      pose['hip' + side] = -a / RAD;
      pose['kn' + side] = b / RAD;
      pose['an' + side] = footTilt(pose, side, foot.tilt);
    }
  }

  // The arm angles that bring the palm of a hand to a point.
  function reachTo(pose, world, side, target) {
    const name = SIDES[side];
    const short = 1 - (pose['fo' + side] ?? 0);
    const palm = rotate([GRIP[0] * scale, GRIP[1] * scale], -(pose['wr' + side] ?? 0) * RAD);
    const shoulder = world.get('Arm' + name + 'Upper');
    const [a, b] = reach([upperArm[0] * short, upperArm[1] * short], [forearm[0] + palm[0], forearm[1] + palm[1]],
      [target[0] - shoulder.x, target[1] - shoulder.y], world.get('Chest').a, -1);
    return [-a / RAD, -b / RAD];
  }

  // The arm angles that bring the hand to a place over the ground. The hand has its own direction in the world, so the
  // hand of every body touches the ground at the same height, however long its arms, legs and fingers are.
  function reachSoil(pose, world, side) {
    const turned = (point) => rotate(point, -pose['wh' + side] * RAD);
    const middle = turned([GRIP[0] * scale, GRIP[1] * scale])[0];
    const lowest = Math.max(...hand.map((point) => turned(point)[1]));
    const shoulder = world.get('Arm' + SIDES[side] + 'Upper');
    const ground = side === 'B' ? J.back[1] : 0;
    const wrist = [pose['soil' + side + 'x'] * leg - middle,
      ground - pose['soil' + side + 'y'] * scale - lowest];
    const short = 1 - (pose['fo' + side] ?? 0);
    const [a, b] = reach([upperArm[0] * short, upperArm[1] * short], forearm, [wrist[0] - shoulder.x,
      wrist[1] - shoulder.y], world.get('Chest').a, -1);
    return [-a / RAD, -b / RAD];
  }

  function solve(authored) {
    const pose = {...authored};
    if (pose.look !== undefined) {
      const turn = pose.look - lean(pose);
      pose.neck += turn * 0.4;
      pose.head += turn * 0.6;
    }
    const keep = 1 - (pose.limp ?? 0);
    for (const key of ['spine', 'chest', 'neck', 'head']) pose[key] += posture[key] * keep;
    for (const side of ['F', 'B']) {
      if (pose.aim) {
        pose['sh' + side] += lean(pose);
      } else {
        pose['sh' + side] += posture.shoulder * keep;
        pose['el' + side] += posture.elbow * keep;
      }
    }
    const feet = {};
    for (const side of ['F', 'B']) {
      if (pose[side + 'x'] === undefined) continue;
      const tilt = pose[side + 't'] ?? 0;
      feet[side] = {tilt, ankle: ankleOf(J, scale, pose[side + 'x'] * leg,
        (pose[side + 'y'] ?? 0) * leg - (side === 'B' ? J.back[1] : 0), tilt)};
    }
    plantFeet(pose, feet);
    for (const side of ['F', 'B']) {
      const world = forward(map, pose, scale);
      const wants = Object.keys(pose).filter((key) => key.startsWith(side + '@') && pose[key] > 0.0005);
      const free = [pose['sh' + side], pose['el' + side]];
      let total = 0;
      const mixed = [0, 0];
      for (const key of wants) {
        const spot = key.slice(2);
        const [shoulder, elbow] = spot === 'soil' ? reachSoil(pose, world, side)
          : reachTo(pose, world, side, spots[spot](world, side));
        const near = shoulder + 360 * Math.round((free[0] - shoulder) / 360);
        mixed[0] += pose[key] * near;
        mixed[1] += pose[key] * elbow;
        total += pose[key];
      }
      const over = Math.max(1, total);
      pose['sh' + side] = (mixed[0] + free[0] * Math.max(0, 1 - total)) / over;
      pose['el' + side] = Math.max(-3, (mixed[1] + free[1] * Math.max(0, 1 - total)) / over);
      if (pose['wh' + side] !== undefined) {
        const wanted = pose['wh' + side] + lean(pose) - pose['sh' + side] - pose['el' + side];
        const turn = wanted - pose['wr' + side];
        const own = pose['own' + side] ?? 0;
        pose['wr' + side] = own > 0 ? pose['wr' + side] + (turn - 360 * Math.round(turn / 360)) * (1 - own) : wanted;
      }
    }
    return pose;
  }

  return {solve, spots, reachTo, forward: (pose) => forward(map, pose, scale), map, scale, leg, lean, posture};
}

module.exports = {GRIP, solver};
