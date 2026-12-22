'use strict';

// The bow. A bow clip runs through the aim elevations from straight down to straight up, and there is one clip for
// each stage of the draw. The game blends between neighbouring stages, so the hand stays on the string all the way.
//
// The arrow lies on the line from the chin to the bow hand. The bow arm holds the grip on that line, the string hand
// travels along it to the chin, and its elbow goes from low in front of the chest to high behind the shoulder. Seen
// from the side the upper arm of the string hand points at the viewer half way, so it is drawn shorter there.
//
// The host lets every arrow go at one point, RELEASE above the feet, whatever the elevation. The archer shifts its hips
// until the arrow line runs through that point, so an arrow leaves the drawn bow along the line it lay on.

const {RAD, SIDES, blank} = require('./pose.cjs');
const {curve} = require('./keys.cjs');
const {GRIP} = require('./solve.cjs');

// How far the string stands behind the grip at rest and at full draw.
const BRACE = 20;
const DRAW = 92;
// The height of the host's release point above the feet, 1.6 u, and the furthest the hips go for it.
const RELEASE = 204.8;
const FURTHEST = 20;
// Bow clips cover aim elevations from -AIM_LIMIT to AIM_LIMIT degrees across their length.
const AIM_LIMIT = 90;
// The drawn stages: clip name and drawn share.
const STAGES = [['hold', 0], ['draw_1', 0.25], ['draw_2', 0.5], ['draw_3', 0.75], ['drawn', 1]];

// The way of the string elbow round the shoulder, in degrees above the arrow line (0 in front, 90 above, 180 behind).
const ELBOW = curve([[0, -8], [0.25, 40], [0.5, 86], [0.75, 124], [1, 154]]);
// The shortest an upper arm is drawn when it points at the viewer.
const SHORTEST = 0.42;
const STEPS = 24;

function bowPoses(spec, solver) {
  const {scale, map} = solver;
  const k = scale * spec.head;
  const add = (a, b, f = 1) => [a[0] + b[0] * f, a[1] + b[1] * f];
  const length = (v) => Math.hypot(v[0], v[1]);
  // The unit vector of a world direction: 0 down, 90 forward.
  const toward = (degrees) => [Math.sin(degrees * RAD), Math.cos(degrees * RAD)];
  const angleOf = (v) => Math.atan2(v[0], v[1]) / RAD;
  const upperArm = length(map.get('ArmFrontLower').position);
  const hand = map.get('HandFront').position;
  const palm = [GRIP[0] * scale, GRIP[1] * scale];
  const forearm = length(add(hand, palm));
  // The forearm-and-palm line is not quite parallel to the rest direction of the arm.
  const forearmRest = angleOf(add(hand, palm));
  const upperRest = angleOf(map.get('ArmFrontLower').position);

  const trunk = (elevation, drawn, side) => {
    const pose = blank();
    const up = Math.max(0, elevation);
    const down = Math.max(0, -elevation);
    const pitch = down * 0.44 - up * 0.26 - 3 * drawn;
    Object.assign(pose, {
      aim: true, hipsX: -2 + up * 0.05 - down * 0.12 - 1.5 * drawn, hipsY: 7 + down * 0.05, Fx: -29, Bx: 17,
      spine: pitch * 0.55, chest: pitch * 0.45, look: -elevation * 0.72 + 2, shrug: 1 + 2 * drawn,
    });
    const open = 4 + 8 * drawn;
    pose.twist = side === 'F' ? open : -open;
    pose.turn = pose.twist * 0.3;
    return pose;
  };

  // The trunk with the hips where the arrow line runs through the release point, and the anchor on that line.
  function stance(elevation, drawn, side) {
    const authored = trunk(elevation, drawn, side);
    const line = toward(90 + elevation);
    const base = [authored.hipsX, authored.hipsY];
    let shift = 0;
    for (let pass = 0; ; pass++) {
      const pose = solver.solve(authored);
      const anchor = solver.forward(pose).point('Head', [14 * k, 4 * k]);
      if (pass === 6) return {pose, anchor};
      // How far the release point lies below the line.
      const off = (line[0] * (-RELEASE - anchor[1]) - line[1] * (0 - anchor[0])) / scale;
      shift = Math.max(-FURTHEST, Math.min(FURTHEST, shift + off));
      [authored.hipsX, authored.hipsY] = add(base, [-line[1], line[0]], shift);
    }
  }

  // The bow arm: the grip lies on the arrow line, ahead of the anchor by the draw length or as far as the arm goes.
  function bowArm(pose, side, elevation, anchor) {
    const name = SIDES[side];
    const line = toward(90 + elevation);
    const world = solver.forward(pose);
    const shoulder = world.get('Arm' + name + 'Upper');
    let pull = DRAW * scale;
    const from = (distance) => add(add(anchor, line, distance), [shoulder.x, shoulder.y], -1);
    while (length(from(pull)) > (upperArm + forearm) * 0.992 && pull > 40 * scale) pull -= 0.5 * scale;
    const grip = add(anchor, line, pull);
    for (let pass = 0; pass < 4; pass++) {
      const [upper, lower] = solver.reachTo(pose, world, side, grip);
      pose['sh' + side] = upper;
      pose['el' + side] = lower;
      pose['wr' + side] = 90 + elevation + solver.lean(pose) - upper - lower;
    }
    return {grip, line, pull};
  }

  // The string arm: the hand holds the nock and the elbow goes from in front of the shoulder over it to behind. The
  // elbow takes the direction nearest to its way at which the forearm is as long as it is and the upper arm no longer.
  function stringArm(pose, side, elevation, drawn, nock) {
    const name = SIDES[side];
    const shoulder = solver.forward(pose).get('Arm' + name + 'Upper');
    const hold = add(nock, [shoulder.x, shoulder.y], -1);
    // The lengths an upper arm of this direction may have, so that the forearm ends at the nock.
    const spansAt = (direction) => {
      const unit = toward(90 + elevation + direction);
      const along = unit[0] * hold[0] + unit[1] * hold[1];
      const root = along * along - hold[0] ** 2 - hold[1] ** 2 + forearm * forearm;
      return root < 0 ? [] : [along + Math.sqrt(root), along - Math.sqrt(root)];
    };
    const fits = (span) => span <= upperArm && span >= upperArm * SHORTEST;
    let best = ELBOW(drawn);
    let span = upperArm * SHORTEST;
    for (let away = 0, found = false; away <= 150 && !found; away += 0.25) {
      for (const direction of [ELBOW(drawn) + away, ELBOW(drawn) - away]) {
        const length = spansAt(direction).find(fits);
        if (length === undefined || found) continue;
        [best, span, found] = [direction, length, true];
      }
    }
    const world = 90 + elevation + best;
    const elbow = add([0, 0], toward(world), span);
    const lower = add(hold, elbow, -1);
    let below = angleOf(lower) - world;
    below -= 360 * Math.round((below + 90) / 360);
    pose['fo' + side] = 1 - span / upperArm;
    pose['sh' + side] = world - upperRest + solver.lean(pose);
    pose['el' + side] = below - forearmRest + upperRest;
    pose['wr' + side] = 0;
  }

  // All stages of one hand at one elevation.
  function stages(side, elevation) {
    const other = side === 'F' ? 'B' : 'F';
    const result = [];
    for (const [, drawn] of STAGES) {
      const {pose, anchor} = stance(elevation, drawn, side);
      const {grip, line, pull} = bowArm(pose, side, elevation, anchor);
      const string = BRACE * scale + (pull - BRACE * scale) * drawn;
      pose['nock' + side] = string / scale;
      stringArm(pose, other, elevation, drawn, add(grip, line, -string));
      result.push(pose);
    }
    return result;
  }

  // A function of clip time per stage. The poses of a hand are computed once.
  function clips(side) {
    const table = Array.from({length: STEPS + 1}, (_, index) => stages(side, -AIM_LIMIT
      + 2 * AIM_LIMIT * index / STEPS));
    return STAGES.map(([name], stage) => ({name, pose: (t) => table[Math.round(t * STEPS)][stage]}));
  }

  return clips;
}

module.exports = {AIM_LIMIT, BRACE, DRAW, RELEASE, STAGES, STEPS, bowPoses};
