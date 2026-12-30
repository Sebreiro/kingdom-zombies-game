'use strict';

// Builds one body: its layers, the packed SVG sheet and the rig scene (skeleton, skinned meshes, clips and the
// animation tree).

const {Painter} = require('./draw.cjs');
const {joints} = require('./bodies.cjs');
const {layersOf} = require('./layers.cjs');
const {heldArt, stuckArt} = require('./wardrobe.cjs');
const {skeleton} = require('./rig.cjs');
const {flesh} = require('./flesh.cjs');
const {pack} = require('./sheet.cjs');
const {GRIP, facts, library} = require('./clips.cjs');
const {RAD, SIGNS, offsets} = require('./pose.cjs');
const {animation, reduce, tree} = require('./tree.cjs');
const {Scene, corners, floats, nodePath, places, raw, transform, vector, weights} = require('./tscn.cjs');

// The sheet is rasterized at this fraction of rig pixels.
const TEXTURE_SCALE = 1;
const ROTATION_TOLERANCE = 0.003;
const POSITION_TOLERANCE = 0.2;

// The nock bones carry the bow string and the arrow of a bow held in that hand.
function withNocks(bones, spec) {
  const result = [...bones];
  for (const side of ['Front', 'Back']) {
    const hand = bones.find((bone) => bone.name === 'Hand' + side);
    result.splice(result.indexOf(hand) + 1, 0, {
      name: 'Nock' + side, parent: hand.name, position: [GRIP[0] * spec.scale, GRIP[1] * spec.scale], length: 6,
      angle: -90, path: hand.path + '/Nock' + side,
    });
  }
  return result;
}

function trackPath(bone, property) {
  return 'Skeleton/' + bone.path + ':' + property;
}

// Sampled poses -> reduced key tracks. A bone the clip never moves gets no track: the animation tree then leaves it at
// rest, as the RESET clip has it.
function tracksOf(clip, bones, spec) {
  const byName = new Map(bones.map((bone) => [bone.name, bone]));
  const moved = clip.samples.map(({t, pose}) => [t, offsets(pose, byName, spec.scale)]);
  const [turned, shifted] = clip.tolerance ?? [ROTATION_TOLERANCE, POSITION_TOLERANCE];
  const tracks = [];
  for (const bone of bones) {
    const shifts = moved.map(([t, shift]) => [t, shift[bone.name] ?? [0, 0]]);
    if (shifts.some(([, [x, y]]) => Math.hypot(x, y) > POSITION_TOLERANCE)) {
      tracks.push({
        path: trackPath(bone, 'position'),
        keys: reduce(shifts.map(([t, [x, y]]) => [t, [bone.position[0] + x, bone.position[1] + y]]),
          shifted, clip.marks),
      });
    }
    const sign = SIGNS[bone.name];
    if (!sign) continue;
    const turns = clip.samples.map(({t, pose}) => [t, sign[1] * (pose[sign[0]] ?? 0) * RAD]);
    if (turns.some(([, turn]) => Math.abs(turn) > ROTATION_TOLERANCE)) {
      tracks.push({path: trackPath(bone, 'rotation'), keys: reduce(turns, turned, clip.marks)});
    }
  }
  return tracks;
}

function resetClip(bones) {
  const moved = offsets({}, new Map(bones.map((bone) => [bone.name, bone])), 1);
  const tracks = [];
  for (const bone of bones) {
    if (moved[bone.name]) tracks.push({path: trackPath(bone, 'position'), keys: [[0, bone.position]]});
    if (SIGNS[bone.name]) tracks.push({path: trackPath(bone, 'rotation'), keys: [[0, 0]]});
  }
  return {name: 'RESET', length: 0.001, loop: false, tracks};
}

// Bones the arm actions own: everything above the pelvis.
function upperFilter(bones) {
  return resetClip(bones).tracks.map((track) => track.path).filter((path) => path.startsWith('Skeleton/Hips/Spine'));
}

// The joints of one arm that a hand on a wound takes. The place of the shoulder stays with the body.
function armFilter(bones, side) {
  const shoulder = trackPath(bones.find((bone) => bone.name === 'Arm' + side + 'Upper'), 'position');
  return upperFilter(bones).filter((path) => path.includes('/Arm' + side + 'Upper') && path !== shoulder);
}

function build(spec, options) {
  const J = joints(spec);
  const painter = new Painter('g');
  const bones = withNocks(skeleton(J), spec);
  const {cells, layers} = layersOf(painter, spec, J);
  const sheet = pack(cells, painter.defs, options.sheetWidth ?? 1024);
  const scene = new Scene();
  const texture = scene.ext('Texture2D', options.resourceDir + '/' + spec.file + '.svg');

  const {clips, gaits} = library(spec, J, bones);
  const built = [resetClip(bones), ...clips.map((clip) => ({...clip, tracks: tracksOf(clip, bones, spec)}))];
  const entries = {};
  for (const clip of built) entries['&"' + clip.name + '"'] = animation(scene, clip);
  const libraryResource = scene.sub('AnimationLibrary', 'clips', {_data: entries});
  const root = tree(scene, upperFilter(bones), {Front: armFilter(bones, 'Front'), Back: armFilter(bones, 'Back')});

  scene.node('Rig', 'Node2D', null, {
    texture_filter: 4,
    'metadata/body': spec.id,
    'metadata/height': -J.top,
    ...Object.fromEntries(Object.entries(facts({gaits, clips})).map(([key, value]) => ['metadata/' + key,
      Array.isArray(value) ? floats(value) : value])),
    ...Object.fromEntries(Object.entries(flesh(spec, J)).map(([bone, spots]) => ['metadata/flesh_' + bone,
      floats(spots)])),
  });
  scene.node('Skeleton', 'Skeleton2D', '.', {});
  for (const bone of bones) {
    const parent = bone.parent ? 'Skeleton/' + bones.find((entry) => entry.name === bone.parent).path : 'Skeleton';
    scene.node(bone.name, 'Bone2D', parent, {
      position: vector(bone.position[0], bone.position[1]),
      rest: transform(bone.position[0], bone.position[1]),
      auto_calculate_length_and_angle: false,
      length: bone.length,
      bone_angle: bone.angle,
    });
  }
  scene.node('Art', 'Node2D', '.', {});
  for (const layer of layers) {
    const cell = sheet.cells.get(layer.cell);
    const skin = [];
    for (const bone of bones) {
      if (layer.bones.has(bone.name)) skin.push(bone.path, weights(layer.bones.get(bone.name)));
    }
    const properties = {};
    if (layer.hidden) properties.visible = false;
    if (layer.color !== 1) {
      properties.color = raw('Color(' + [layer.color, layer.color, layer.color, 1].join(', ') + ')');
    }
    Object.assign(properties, {
      texture,
      skeleton: nodePath('../../Skeleton'),
      polygon: places(layer.vertices),
      uv: places(layer.uvs.map(([x, y]) => [(cell.x + x) * TEXTURE_SCALE, (cell.y + y) * TEXTURE_SCALE])),
      polygons: raw('[' + layer.quads.map((quad) => corners(quad).raw).join(',') + ']'),
      bones: skin,
    });
    if (layer.slot) properties['metadata/slot'] = layer.slot;
    if (layer.item) properties['metadata/item'] = layer.item;
    if (layer.cloth) properties['metadata/cloth'] = layer.cloth;
    scene.node(layer.name, 'Polygon2D', 'Art', properties);
  }
  scene.node('Clips', 'AnimationPlayer', '.', {libraries: {'&""': libraryResource}});
  scene.node('Tree', 'AnimationTree', '.', {
    tree_root: root,
    anim_player: nodePath('../Clips'),
    callback_mode_process: 2,
  });
  return {scene: scene.toString(), svg: sheet.svg, gaits, sheet, layers, bones, joints: J, clips};
}

// The flying arrow, or the arrow that stuck in something, as its own small sheet: the same art the bow hand holds.
function arrow(stuck = false) {
  const painter = new Painter('g');
  const art = stuck ? stuckArt(painter) : heldArt(painter).arrow;
  const [x1, y1, x2, y2] = art.box;
  return pack([{name: 'arrow', box: {x1, y1, x2, y2}, svg: art.svg}], painter.defs, x2 - x1 + 8).svg;
}

module.exports = {TEXTURE_SCALE, arrow, build};
