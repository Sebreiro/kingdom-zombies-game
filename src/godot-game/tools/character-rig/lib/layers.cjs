'use strict';

// The layer list of one body: which sheet cells exist and which skinned meshes show them, in draw order (far side
// first). A cell is drawn once; the far arm and leg reuse the near side's cell, shifted and darkened.

const {BRACE} = require('./clips.cjs');
const {tones} = require('./bodies.cjs');
const {drawArm, drawExpressions, drawHead, drawLeg, drawTorso, partBoxes} = require('./figure.cjs');
const {drawn} = require('./draw.cjs');
const {mesh, weights} = require('./rig.cjs');
const {
  armArt, cloakArt, headArt, heldArt, legArt, packArt, packFront, place, slingArt, torsoArt
} = require('./wardrobe.cjs');

const FAR = 0.78;
const HELD = [
  'IT-02', 'IT-03', 'IT-04', 'IT-05', 'IT-06', 'IT-07', 'IT-08', 'IT-09', 'IT-10', 'IT-25', 'IT-26', 'IT-28',
  'IT-31',
];
const TOOLS = ['hammer', 'axe'];
// A held item that is drawn with the drawing of a work tool. Every other held item has a drawing of its own id.
const DRAWING = {'IT-25': 'hammer', 'IT-26': 'axe'};
// Half the width of the bow string in rig pixels: wide enough to stay a solid line at the in-game scale.
const STRING = 2;
// How far the tips of the bow follow the string, as a share of its pull.
const BEND = 0.2;
// The columns of the shield, as shares of its half width, and how far each one follows the pull of the nock bone. The
// guard pulls that bone to the wrist, which makes the shield narrow, as if it turned to the front. The boss stands out
// of the outer side, so it moves less than the middle of the inner side.
const TURNED = [-1, -0.32, 0.32, 1];
const OUTER = [0, 0.24, 0.56, 1];

// How far a drawn line may stand out of its points.
const LINE = 3;

const grow = (box, by) => ({x1: Math.floor(box.x1 - by), y1: Math.floor(box.y1 - by), x2: Math.ceil(box.x2 + by),
  y2: Math.ceil(box.y2 + by)});
const tag = (item) => item.replace('-', '');

function layersOf(painter, spec, J) {
  const s = spec.scale;
  const k = s * spec.head;
  const palette = tones(spec);
  const weightOf = weights(spec, J);
  const raw = partBoxes(spec, J);
  const boxes = {
    Arm: grow(raw.ArmFront, 4 * s),
    Leg: grow(raw.LegFront, 4 * s),
    Torso: grow(raw.Torso, 4 * s),
    Head: {x1: Math.floor(J.head[0] - 26 * k), y1: Math.floor(J.head[1] - 46 * k), x2: Math.ceil(J.head[0] + 25 * k),
      y2: Math.ceil(J.head[1] + 15 * k)},
    Face: {x1: Math.floor(J.head[0] + 1 * k), y1: Math.floor(J.head[1] - 25 * k), x2: Math.ceil(J.head[0] + 16 * k),
      y2: Math.ceil(J.head[1] + 8 * k)},
  };
  const cells = [];
  const layers = [];
  const cell = (name, box, svg) => cells.push({name, box, svg});

  // A grid mesh over a cell, moved by `offset` in rig space.
  const grid = (name, cellName, box, weightAt, options = {}) => {
    const offset = options.offset ?? [0, 0];
    const built = mesh(box, (x, y) => weightAt(x + offset[0], y + offset[1]), options.step,
      options.step ? box : grow(drawn(cells.find((entry) => entry.name === cellName).svg), LINE));
    layers.push({
      name, cell: cellName, quads: built.quads, bones: built.bones,
      vertices: built.vertices.map(([x, y]) => [x + offset[0], y + offset[1]]),
      uvs: built.vertices.map(([x, y]) => [x - box.x1, y - box.y1]),
      color: options.far ? FAR : 1, hidden: options.hidden ?? false, slot: options.slot, item: options.item,
    });
  };
  const rigid = (name, cellName, box, bone, options = {}) => grid(name, cellName, box, () => ({[bone]: 1}),
    {...options, step: [9999, 9999]});
  // A one-quad mesh for a held thing drawn in its own frame.
  const quad = (name, cellName, placed, bone, options) => {
    const local = placed.local;
    layers.push({
      name, cell: cellName, quads: [[0, 1, 2, 3]], bones: new Map([[bone, [1, 1, 1, 1]]]),
      vertices: placed.corners,
      uvs: [[0, 0], [local.x2 - local.x1, 0], [local.x2 - local.x1, local.y2 - local.y1], [0, local.y2 - local.y1]],
      color: options.far ? FAR : 1, hidden: true, slot: options.slot, item: options.item,
    });
  };

  const arms = armArt(painter, spec, J);
  const legs = legArt(painter, spec, J);
  const torso = torsoArt(painter, spec, J);
  const head = headArt(painter, spec, J);
  const held = heldArt(painter);
  // Drawn after everything else, so the art before it keeps its place on the sheet.
  const cloak = cloakArt(painter, spec, J);
  cell('Body_Arm', boxes.Arm, drawArm(painter, spec, J, palette, false));
  cell('Body_Leg', boxes.Leg, drawLeg(painter, spec, J, palette, false));
  cell('Body_Torso', boxes.Torso, drawTorso(painter, spec, J, palette));
  cell('Body_Head', boxes.Head, drawHead(painter, spec, J, palette));
  const armPieces = [['IT-11', 'torso', arms.shirt], ['IT-13', 'torso', arms.coat],
    ['IT-19', 'armor', arms.improvised], ['IT-20', 'armor', arms.plated], ['IT-16', 'gloves', arms.gloves],
    ['IT-30', 'cloak', cloak.cap]];
  const legPieces = [['IT-12', 'legs', legs.trousers], ['IT-17', 'boots', legs.boots]];
  const torsoPieces = [['IT-12', 'legs', torso.trousers], ['IT-11', 'torso', torso.shirt],
    ['IT-13', 'torso', torso.coat], ['IT-19', 'armor', torso.improvised], ['IT-20', 'armor', torso.plated],
    ['IT-21', 'belt', torso.belt]];
  const headPieces = [['IT-15', 'face', head.mask], ['IT-14', 'headwear', head.cap],
    ['IT-18', 'headwear', head.helmet]];
  for (const [item, , svg] of armPieces) cell(tag(item) + '_Arm', boxes.Arm, svg);
  for (const [item, , svg] of legPieces) cell(tag(item) + '_Leg', boxes.Leg, svg);
  for (const [item, , svg] of torsoPieces) cell(tag(item) + '_Torso', boxes.Torso, svg);
  for (const [item, , svg] of headPieces) cell(tag(item) + '_Head', boxes.Head, svg);
  const faces = drawExpressions(painter, spec, J, palette);
  for (const [name, svg] of Object.entries(faces)) cell('Face_' + name, boxes.Face, svg);
  cell('Strap', boxes.Torso, torso.strap);
  cell('Crown', boxes.Head, head.crown);
  cell('Sling', {x1: 0, y1: 0, x2: 8, y2: 40}, slingArt(painter));
  const packs = [['IT-23', packArt(painter, spec, J, false)], ['IT-24', packArt(painter, spec, J, true)]];
  for (const [item, pack] of packs) cell(tag(item) + '_Pack', pack.box, pack.svg);
  const fronts = [['IT-23', packFront(painter, spec, J, false)], ['IT-24', packFront(painter, spec, J, true)]];
  for (const [item, front] of fronts) {
    cell(tag(item) + '_Mouth', front.mouth.box, front.mouth.svg);
    cell(tag(item) + '_Front', front.bag.box, front.bag.svg);
    cell(tag(item) + '_Flap', front.flap.box, front.flap.svg);
  }
  for (const [name, item] of Object.entries(held)) {
    const [x1, y1, x2, y2] = item.box;
    cell('Held_' + tag(name), {x1, y1, x2, y2}, item.svg);
  }

  // The hanging part of the cloak as one grid that the game moves as a cloth. Without the game it hangs still from the
  // chest. The far side is the same cloth, a little behind and darker.
  const drapeBox = grow({x1: Math.min(...cloak.points.map(([x]) => x)), y1: cloak.points[0][1],
    x2: Math.max(...cloak.points.map(([x]) => x)), y2: cloak.points.at(-1)[1]}, 1);
  cell('IT30_Cloak', drapeBox, cloak.sheet);
  cell('IT30_Mantle', cloak.mantleBox, cloak.mantle);
  // Every layer has a whole-pixel place on the sheet, so the outermost points go to the next whole pixel.
  const whole = (values, from) => {
    const [least, most] = [Math.min(...values), Math.max(...values)];
    const [start, end] = [Math.floor(least - from), Math.ceil(most - from)];
    return value => start + (value - least) * (end - start) / (most - least);
  };
  const across = whole(cloak.points.map(([x]) => x), drapeBox.x1);
  const down = whole(cloak.points.map(([, y]) => y), drapeBox.y1);
  const drape = (name, shift, far) => {
    const {columns, points} = cloak;
    const quads = points.map((_, index) => index).filter((index) => index % columns < columns - 1
      && index + columns < points.length).map((index) => [index, index + 1, index + columns + 1, index + columns]);
    layers.push({
      name, cell: 'IT30_Cloak', quads, bones: new Map([['Chest', points.map(() => 1)]]),
      vertices: points.map(([x, y]) => [x + shift[0], y + shift[1]]),
      uvs: points.map(([x, y]) => [across(x), down(y)]),
      color: far ? FAR * 0.75 : 1, hidden: true, slot: 'cloak', item: 'IT-30', cloth: columns,
    });
  };

  const hand = (side, shift, far, slot) => {
    const bone = 'Hand' + side;
    for (const name of [...HELD, ...(side === 'Front' ? TOOLS : [])]) {
      if (name === 'IT-07') {
        stave(side, shift, far, slot);
        continue;
      }
      if (name === 'IT-31') {
        // The near shield covers the arm that holds it, so it is drawn after that arm.
        if (far) shield(side, shift, far, slot);
        continue;
      }
      const options = {far, slot: TOOLS.includes(name) ? 'tool' : slot, item: name};
      const art = DRAWING[name] ?? name;
      quad((TOOLS.includes(name) ? 'Tool_' : 'Held' + side + '_') + tag(name), 'Held_' + tag(art),
        place(held[art], spec, J, shift), bone, options);
    }
  };
  // The stave bends: its limbs follow the pulled string, more toward the tips.
  const flex = (y) => BEND * (Math.min(84, Math.abs(y)) / 84) ** 2;
  const stave = (side, shift, far, slot) => {
    const placed = place(held['IT-07'], spec, J, shift);
    const {x1, y1, x2, y2} = placed.local;
    const rows = Array.from({length: 13}, (_, index) => y1 + (y2 - y1) * index / 12);
    const points = rows.flatMap((y) => [[x1, y], [x2, y]]);
    const pull = points.map(([, y]) => flex(y));
    layers.push({
      name: 'Held' + side + '_IT07', cell: 'Held_IT07',
      quads: rows.slice(1).map((_, index) => [2 * index, 2 * index + 1, 2 * index + 3, 2 * index + 2]),
      bones: new Map([['Hand' + side, pull.map((value) => 1 - value)], ['Nock' + side, pull]]),
      vertices: points.map(([x, y]) => placed.turn(x, y)), uvs: points.map(([x, y]) => [x - x1, y - y1]),
      color: far ? FAR : 1, hidden: true, slot, item: 'IT-07',
    });
  };
  const shield = (side, shift, far, slot) => {
    const cellName = far ? 'shieldback' : 'IT-31';
    const placed = place(held[cellName], spec, J, shift);
    const {x1, y1, x2, y2} = placed.local;
    const points = TURNED.flatMap((column) => [[column * x2, y1], [column * x2, y2]]);
    const pull = TURNED.flatMap((column, index) => Array(2).fill(far ? (column + 1) / 2 : OUTER[index]));
    layers.push({
      name: 'Held' + side + '_IT31', cell: 'Held_' + tag(cellName),
      quads: TURNED.slice(1).map((_, index) => [2 * index, 2 * index + 2, 2 * index + 3, 2 * index + 1]),
      bones: new Map([['Hand' + side, pull.map((value) => 1 - value)], ['Nock' + side, pull]]),
      vertices: points.map(([x, y]) => placed.turn(x, y)), uvs: points.map(([x, y]) => [x - x1, y - y1]),
      color: far ? FAR : 1, hidden: true, slot, item: 'IT-31',
    });
  };
  const bowExtras = (side, shift, far, slot) => {
    const placed = place(held['IT-07'], spec, J, shift);
    const points = [[-BRACE - STRING, -84], [-BRACE + STRING, -84], [-BRACE - STRING, 0], [-BRACE + STRING, 0],
      [-BRACE - STRING, 84], [-BRACE + STRING, 84]];
    const nock = [BEND, BEND, 1, 1, BEND, BEND];
    layers.push({
      name: 'Held' + side + '_String', cell: 'Held_string', quads: [[0, 1, 3, 2], [2, 3, 5, 4]],
      bones: new Map([['Hand' + side, nock.map((value) => 1 - value)], ['Nock' + side, nock]]),
      vertices: points.map(([x, y]) => placed.turn(x, y)), uvs: points.map(() => [4, 4]),
      color: far ? FAR : 1, hidden: true, slot, item: 'IT-07',
    });
    quad('Held' + side + '_Arrow', 'Held_arrow', place(held.arrow, spec, J, shift), 'Nock' + side,
      {far, slot: slot + '-arrow', item: 'IT-02'});
  };
  // The strap that carries the pack in front of the body: from the near shoulder to the top edge of the pack.
  const sling = (item, front) => {
    const [top, bottom] = [[J.shoulder[0] - 4 * s, J.shoulder[1] - 6 * s], front.strap];
    const half = 2.6 * s;
    const points = [[top[0] - half, top[1]], [top[0] + half, top[1]], [bottom[0] - half, bottom[1]],
      [bottom[0] + half, bottom[1]]];
    layers.push({
      name: tag(item) + '_Sling', cell: 'Sling', quads: [[0, 1, 3, 2]],
      bones: new Map([['Chest', [1, 1, 0, 0]], ['Pack', [0, 0, 1, 1]]]),
      vertices: points, uvs: [[0, 0], [8, 0], [0, 40], [8, 40]], color: 1, hidden: true, slot: 'backpack-front', item,
    });
  };
  const arm = (side, shift, far) => {
    const weightAt = weightOf['Arm' + side];
    grid('Body_Arm' + side, 'Body_Arm', boxes.Arm, weightAt, {offset: shift, far});
    for (const [item, slot] of armPieces) {
      grid(tag(item) + '_Arm' + side, tag(item) + '_Arm', boxes.Arm, weightAt, {offset: shift, far, hidden: true,
        slot, item});
    }
  };
  const leg = (side, shift, far) => {
    const weightAt = weightOf['Leg' + side];
    grid('Body_Leg' + side, 'Body_Leg', boxes.Leg, weightAt, {offset: shift, far});
    for (const [item, slot] of legPieces) {
      grid(tag(item) + '_Leg' + side, tag(item) + '_Leg', boxes.Leg, weightAt, {offset: shift, far, hidden: true,
        slot, item});
    }
  };

  drape('IT30_Lining', [J.back[0] * 0.5, J.back[1]], true);
  hand('Back', J.back, true, 'left');
  bowExtras('Back', J.back, true, 'left');
  arm('Back', J.back, true);
  for (const [item, pack] of packs) {
    rigid(tag(item) + '_Pack', tag(item) + '_Pack', pack.box, 'Pack', {hidden: true, slot: 'backpack', item});
  }
  leg('Back', J.back, true);
  grid('Body_Torso', 'Body_Torso', boxes.Torso, weightOf.Torso);
  for (const [item, slot] of torsoPieces) {
    grid(tag(item) + '_Torso', tag(item) + '_Torso', boxes.Torso, weightOf.Torso, {hidden: true, slot, item});
  }
  for (const [item] of packs) {
    grid(tag(item) + '_Strap', 'Strap', boxes.Torso, weightOf.Torso, {hidden: true, slot: 'backpack', item});
  }
  rigid('Body_Head', 'Body_Head', boxes.Head, 'Head');
  for (const name of Object.keys(faces)) {
    rigid('Face_' + name, 'Face_' + name, boxes.Face, 'Head', {hidden: true, slot: 'expression', item: name});
  }
  for (const [item, slot] of headPieces) {
    rigid(tag(item) + '_Head', tag(item) + '_Head', boxes.Head, 'Head', {hidden: true, slot, item});
  }
  rigid('Crown', 'Crown', boxes.Head, 'Head', {hidden: true, slot: 'crown', item: 'crown'});
  leg('Front', [0, 0], false);
  drape('IT30_Cloak', [0, 0], false);
  grid('IT30_Mantle', 'IT30_Mantle', cloak.mantleBox, weightOf.Torso, {hidden: true, slot: 'cloak', item: 'IT-30'});
  hand('Front', [0, 0], false, 'right');
  for (const [item, front] of fronts) {
    sling(item, front);
    rigid(tag(item) + '_Mouth', tag(item) + '_Mouth', front.mouth.box, 'Pack', {hidden: true, slot: 'backpack-front',
      item});
  }
  arm('Front', [0, 0], false);
  shield('Front', [0, 0], false, 'right');
  for (const [item, front] of fronts) {
    const options = {hidden: true, slot: 'backpack-front', item};
    rigid(tag(item) + '_Front', tag(item) + '_Front', front.bag.box, 'Pack', options);
    rigid(tag(item) + '_Flap', tag(item) + '_Flap', front.flap.box, 'PackFlap', options);
  }
  bowExtras('Front', [0, 0], false, 'right');
  return {cells, layers};
}

module.exports = {HELD, TOOLS, layersOf};
