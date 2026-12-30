'use strict';

// Skeleton, bone weights and meshes of one body. The skeleton is the same tree for every body; only rest positions
// differ. Every rest rotation is zero, so a clip stores joint angles and fits every body.

const {smoothstep} = require('./draw.cjs');

const sub = (a, b) => [a[0] - b[0], a[1] - b[1]];
const add = (a, b) => [a[0] + b[0], a[1] + b[1]];

// The bone tree in depth-first order: name, parent, rest position relative to the parent, and the direction and
// length the editor draws the bone with.
function skeleton(J) {
  const s = J.scale;
  const backShoulder = add(J.shoulder, J.back);
  const backHip = add(J.hip, J.back);
  const bones = [];
  const bone = (name, parent, position, origin, tip) => {
    const direction = sub(tip, origin);
    bones.push({
      name, parent, position,
      length: Math.max(4, Math.hypot(direction[0], direction[1])),
      angle: Math.atan2(direction[1], direction[0]) * 180 / Math.PI,
    });
  };
  bone('Hips', null, J.hips, J.hips, J.spine);
  bone('Spine', 'Hips', sub(J.spine, J.hips), J.spine, J.chest);
  bone('Chest', 'Spine', sub(J.chest, J.spine), J.chest, J.neck);
  bone('Neck', 'Chest', sub(J.neck, J.chest), J.neck, J.head);
  bone('Head', 'Neck', sub(J.head, J.neck), J.head, [J.head[0], J.top]);
  // The backpack hangs from its top edge, and the flap of the pack in front turns on the edge nearest the body.
  bone('Pack', 'Chest', sub(J.pack, J.chest), J.pack, add(J.pack, [0, 40 * s]));
  bone('PackFlap', 'Pack', J.flap, [0, 0], [30 * s, 0]);
  for (const [side, shoulder] of [['Back', backShoulder], ['Front', J.shoulder]]) {
    const shift = sub(shoulder, J.shoulder);
    bone('Arm' + side + 'Upper', 'Chest', sub(shoulder, J.chest), shoulder, add(J.elbow, shift));
    bone('Arm' + side + 'Lower', 'Arm' + side + 'Upper', sub(J.elbow, J.shoulder), J.elbow, J.wrist);
    bone('Hand' + side, 'Arm' + side + 'Lower', sub(J.wrist, J.elbow), J.wrist, J.handTip);
    // A helper at the elbow: moving it with the forearm toward the shoulder shortens the upper arm.
    bone('Elbow' + side, 'Arm' + side + 'Upper', sub(J.elbow, J.shoulder), J.elbow, add(J.elbow, [0, 6 * s]));
  }
  for (const [side, hip] of [['Back', backHip], ['Front', J.hip]]) {
    bone('Leg' + side + 'Upper', 'Hips', sub(hip, J.hips), hip, J.knee);
    bone('Leg' + side + 'Lower', 'Leg' + side + 'Upper', sub(J.knee, J.hip), J.knee, J.ankle);
    bone('Foot' + side, 'Leg' + side + 'Lower', sub(J.ankle, J.knee), J.ankle, [J.toe[0], J.ankle[1] + 6 * s]);
  }
  const paths = new Map();
  for (const entry of bones) {
    entry.path = entry.parent ? paths.get(entry.parent) + '/' + entry.name : entry.name;
    paths.set(entry.name, entry.path);
  }
  return bones;
}

// 0 above the band around `centre`, 1 below it, smooth across 2 * radius.
const below = (y, centre, radius) => smoothstep((y - (centre - radius)) / (2 * radius));

// Weight functions per mesh part: rest position -> {bone name: weight}. Weights of one vertex sum to 1.
function weights(spec, J) {
  const s = spec.scale;
  const limbWeights = (side, kind, shiftY) => (x, y) => {
    const upper = kind === 'Arm' ? J.elbow[1] : J.knee[1];
    const end = kind === 'Arm' ? J.wrist[1] + 2 * s : J.ankle[1] - 4 * s;
    const lower = below(y, upper + shiftY, (kind === 'Arm' ? 8 : 10) * s);
    const tip = below(y, end + shiftY, 4 * s);
    if (kind === 'Leg') {
      return {['Leg' + side + 'Upper']: 1 - lower, ['Leg' + side + 'Lower']: lower * (1 - tip),
        ['Foot' + side]: lower * tip};
    }
    // The upper arm is shared along its length with the helper at the elbow, which stands still unless the arm is
    // drawn shorter.
    const along = Math.min(1, Math.max(0, (y - shiftY - J.shoulder[1]) / (J.elbow[1] - J.shoulder[1])));
    return {
      ['Arm' + side + 'Upper']: (1 - lower) * (1 - along), ['Elbow' + side]: (1 - lower) * along,
      ['Arm' + side + 'Lower']: lower * (1 - tip), ['Hand' + side]: lower * tip,
    };
  };
  const torso = (x, y) => {
    const hips = below(y, J.spine[1], 10 * s);
    const spine = below(y, J.chest[1], 10 * s);
    const chest = below(y, J.neck[1] - 1 * s, 5 * s);
    return {Hips: hips, Spine: (1 - hips) * spine, Chest: (1 - spine) * chest, Neck: 1 - chest};
  };
  const rigid = (name) => () => ({[name]: 1});
  return {
    ArmBack: limbWeights('Back', 'Arm', J.back[1]),
    LegBack: limbWeights('Back', 'Leg', J.back[1]),
    Torso: torso,
    Head: rigid('Head'),
    LegFront: limbWeights('Front', 'Leg', 0),
    ArmFront: limbWeights('Front', 'Arm', 0),
    HandBack: rigid('HandBack'),
    HandFront: rigid('HandFront'),
    Chest: rigid('Chest'),
    Pack: rigid('Pack'),
    Hips: rigid('Hips'),
  };
}

// A grid mesh over a box in rig space. Returns vertices, quads and per-bone weight arrays, with the weight function
// evaluated at every vertex. Cells are at most `step` pixels. With `only` the mesh has just the cells that touch this
// smaller box: they are the same cells, so a piece of clothing bends exactly as the body under it.
function mesh(box, weightAt, step = [14, 9], only = box) {
  const columns = Math.max(1, Math.ceil((box.x2 - box.x1) / step[0]));
  const rows = Math.max(1, Math.ceil((box.y2 - box.y1) / step[1]));
  const x = (column) => box.x1 + (box.x2 - box.x1) * column / columns;
  const y = (row) => box.y1 + (box.y2 - box.y1) * row / rows;
  // The first and the last line of the grid that a range needs.
  const span = (at, count, from, until) => {
    const lines = Array.from({length: count + 1}, (_, index) => index);
    return [Math.max(0, lines.findLast((index) => at(index) <= from) ?? 0),
      lines.find((index) => at(index) >= until) ?? count];
  };
  const [left, right] = span(x, columns, only.x1, only.x2);
  const [top, bottom] = span(y, rows, only.y1, only.y2);
  const wide = right - left + 1;
  const vertices = [];
  for (let row = top; row <= bottom; row++) {
    for (let column = left; column <= right; column++) vertices.push([x(column), y(row)]);
  }
  const quads = [];
  for (let row = 0; row < bottom - top; row++) {
    for (let column = 0; column < right - left; column++) {
      const a = row * wide + column;
      quads.push([a, a + 1, a + wide + 1, a + wide]);
    }
  }
  const bones = new Map();
  vertices.forEach((vertex, index) => {
    for (const [name, weight] of Object.entries(weightAt(vertex[0], vertex[1]))) {
      if (weight <= 0.0005) continue;
      if (!bones.has(name)) bones.set(name, new Array(vertices.length).fill(0));
      bones.get(name)[index] = weight;
    }
  });
  return {vertices, quads, bones};
}

module.exports = {mesh, skeleton, weights};
