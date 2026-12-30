'use strict';

// The drawn outline of a body in any pose: the points that the figure is drawn from, moved by the same bone weights as
// the skin. So a body that falls or lies touches the ground with what the player sees of it, whatever its shape is.
// The spots of flesh.cjs are the rough form of the same thing, for the physics of the game.

const {footPoints, handPoints, headPlace, profile, skullOf} = require('./figure.cjs');
const {weights} = require('./rig.cjs');
const {rotate} = require('./pose.cjs');

// The outline stands this far out of the drawn points: half a line and the thinnest piece of clothing.
const EDGE = 1;

// Each point is sorted to the bone that moves it most. The upper legs count as part of the seat.
function silhouette(spec, J, bones) {
  const skin = weights(spec, J);
  const rest = new Map();
  for (const bone of bones) {
    const from = bone.parent ? rest.get(bone.parent) : [0, 0];
    rest.set(bone.name, [from[0] + bone.position[0], from[1] + bone.position[1]]);
  }
  const shape = profile(spec, J);
  const sides = (rows) => rows.flatMap(([y, back, front]) => [[back, y], [front, y]]);
  const parts = [
    [sides(shape.trunk), skin.Torso],
    [skullOf(spec).map(headPlace(spec, J)), skin.Head],
  ];
  for (const [side, shift] of [['Front', [0, 0]], ['Back', J.back]]) {
    parts.push([[...sides(shape.arm(shift)), ...handPoints(spec, J, shift)], skin['Arm' + side]]);
    parts.push([[...sides(shape.leg(shift)), ...footPoints(spec, J, shift)], skin['Leg' + side]]);
  }
  const groups = new Map();
  for (const [points, weightAt] of parts) {
    for (const [x, y] of points) {
      const pulls = Object.entries(weightAt(x, y)).filter(([, weight]) => weight > 0.001)
        .map(([name, weight]) => [name, weight, [x - rest.get(name)[0], y - rest.get(name)[1]]]);
      const main = pulls.reduce((most, pull) => (pull[1] > most[1] ? pull : most))[0].replace('Elbow', 'Arm')
        .replace(/^(Arm(?:Front|Back))$/, '$1Upper');
      if (!groups.has(main)) groups.set(main, []);
      groups.get(main).push(pulls);
    }
  }
  const height = (world, pulls) => pulls.reduce((sum, [name, weight, local]) => {
    const frame = world.get(name);
    return sum + weight * (frame.y + rotate(local, frame.a)[1]);
  }, 0);
  // How deep the lowest point of the named parts is under the ground; below zero they hang over it.
  const depth = (world, ...names) => Math.max(...names.flatMap((name) =>
    (groups.get(name) ?? []).map((pulls) => height(world, pulls)))) + EDGE;
  return {depth, parts: [...groups.keys()]};
}

module.exports = {silhouette};
