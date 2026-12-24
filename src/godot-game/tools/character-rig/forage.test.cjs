'use strict';

// The clip `forage`: a survivor digs in the ground with the near hand. The game times the dig sound by it.

const assert = require('node:assert/strict');
const test = require('node:test');
const {RESOURCE_DIR, outputs} = require('./generate.cjs');
const {BODIES, joints} = require('./lib/bodies.cjs');
const {DIGS, facts, library} = require('./lib/clips.cjs');
const {handPoints} = require('./lib/figure.cjs');
const {sole} = require('./lib/pose.cjs');
const {skeleton} = require('./lib/rig.cjs');
const {GRIP} = require('./lib/solve.cjs');

const scenes = outputs(RESOURCE_DIR).files;
// The motion of every body as solved joint angles.
const motion = BODIES.map((spec) => {
  const J = joints(spec);
  return {id: spec.file, spec, J, ...library(spec, J, skeleton(J))};
});
const clipOf = (body, name) => body.clips.find((clip) => clip.name === name);

// The lowest drawn point of the near hand of a pose, up from the ground line, and the place of its palm.
function nearHand({spec, J, solver}, pose) {
  const world = solver.forward(pose);
  const points = handPoints(spec, J, [0, 0]).map(([x, y]) =>
    world.point('HandFront', [x - J.wrist[0], y - J.wrist[1]]));
  return {height: -Math.max(...points.map(([, y]) => y)), x: world.point('HandFront', GRIP.map((value) =>
    value * solver.scale))[0]};
}

test('a forager digs in the ground on every body: the hand is lowest at each dig and drags the soil', () => {
  assert.deepEqual(facts(motion[0]).contact_forage, DIGS);
  assert.equal(facts(motion[0]).length_forage, 3);
  for (const body of motion) {
    const {id, solver} = body;
    const {scale} = solver;
    // The scene drops keys that a line describes well enough, but never the ones of the digs.
    const clip = scenes.get(id + '.tscn').split('\n\n').find((block) => block.includes('resource_name = "forage"'));
    const times = clip.match(/PackedFloat32Array\([^)]*\)/g).map((list) => list.match(/[0-9.]+(?=[,)])/g).map(Number));
    assert.ok(times.every((list) => DIGS.every((dig) => list.includes(dig))), id + ' has a key at each dig');
    const {samples} = clipOf(body, 'forage');
    const hands = samples.map(({t, pose}) => ({t, ...nearHand(body, pose)}));
    const lowest = Math.min(...hands.map(({height}) => height));
    assert.ok(lowest > -4 * scale, id + ' puts the hand ' + -lowest + ' into the ground');
    for (const dig of DIGS) {
      const at = hands.findIndex(({t}) => Math.abs(t - dig) < 1e-9);
      assert.ok(at > 0, id + ' has a sample at the dig');
      assert.ok(Math.abs(hands[at].height - lowest) < 0.01 && lowest < 0, id + ' is not lowest at ' + dig);
      // The hand comes from above and is in the air a tenth of a second before the dig.
      const early = hands.find(({t}) => t > dig - 0.101);
      assert.ok(early.height > 8 * scale, id + ' has no way down to the dig at ' + dig + ': ' + early.height);
      // Then it stays in the ground and comes nearer for the quarter of a second in which the sound pulls.
      const pull = hands.filter(({t}) => t >= dig && t <= dig + 0.251);
      assert.ok(pull.every(({height}) => height < 0), id + ' lifts the hand too early after ' + dig);
      assert.ok(pull[0].x - pull.at(-1).x > 20 * scale, id + ' does not drag at ' + dig);
    }
    // After the digs the hand comes up in front of the trunk, under the eyes, and the head looks at it.
    const seen = samples.find(({t}) => t >= 2.25).pose;
    const world = solver.forward(seen);
    const [hand, head] = [nearHand(body, seen), world.point('Head', [0, 0])];
    assert.ok(hand.height > 80 * scale && -head[1] > hand.height, id + ' lifts the hand to ' + hand.height);
    assert.ok(hand.x > world.point('Chest', [0, 0])[0] + 20 * scale, id + ' holds the hand in the trunk');
  }
});

test('a forager kneels on the ground: feet and knee stay, the head stays clear and no joint jumps', () => {
  const joint = ['hips', 'spine', 'chest', 'neck', 'head', 'shF', 'elF', 'wrF', 'shB', 'elB', 'wrB', 'hipF', 'knF',
    'anF', 'hipB', 'knB', 'anB'];
  for (const body of motion) {
    const {id, spec, J, solver} = body;
    const {samples} = clipOf(body, 'forage');
    const places = samples.map(({pose}) => {
      const world = solver.forward(pose);
      return {knee: world.point('LegFrontLower', [0, 0]), head: world.point('Head', [0, 0]),
        feet: ['Front', 'Back'].flatMap((side) => sole(J, solver.scale).map((point) =>
          world.point('Foot' + side, point)))};
    });
    const knee = 9 * solver.scale * spec.limb;
    places.forEach(({knee: [, y], head, feet}, index) => {
      const {t} = samples[index];
      feet.forEach(([x, footY], point) => {
        const [startX, startY] = places[0].feet[point];
        assert.ok(Math.hypot(x - startX, footY - startY) < 0.5, id + ' moves a foot at ' + t);
      });
      assert.ok(Math.abs(-y - knee) < solver.scale, id + ' has the knee at ' + -y + ' at ' + t);
      assert.ok(-head[1] > 45 * solver.scale, id + ' has the head at ' + -head[1] + ' at ' + t);
    });
    // A quarter turn in a tenth of a second would show as a jump.
    for (let index = 1; index < samples.length; index++) {
      const [before, now] = [samples[index - 1], samples[index]];
      for (const key of joint) {
        const speed = Math.abs(now.pose[key] - before.pose[key]) / (now.t - before.t);
        assert.ok(speed < 450, id + ' turns ' + key + ' at ' + speed.toFixed(0) + ' degrees a second at ' + now.t);
      }
    }
  }
});
