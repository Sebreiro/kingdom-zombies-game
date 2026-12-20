'use strict';

// Builds one body: its layers, the packed SVG sheet and the rig scene (skeleton, skinned meshes, clips and the
// animation tree).

const {Painter} = require('./draw.cjs');
const {joints} = require('./bodies.cjs');
const {layersOf} = require('./layers.cjs');
const {heldArt} = require('./wardrobe.cjs');
const {skeleton} = require('./rig.cjs');
const {pack} = require('./sheet.cjs');
const {FULL, GRIP, UPPER, library} = require('./clips.cjs');
const {RAD, SIGNS} = require('./pose.cjs');
const {animation, reduce, tree} = require('./tree.cjs');
const {Scene, floats, ints, nodePath, raw, transform, vector, vectors} = require('./tscn.cjs');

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

// Sampled poses -> reduced key tracks.
function tracksOf(clip, bones, spec) {
  const tracks = [];
  const hips = bones.find((bone) => bone.name === 'Hips');
  tracks.push({
    path: trackPath(hips, 'position'),
    keys: reduce(clip.samples.map(({t, pose}) => [t, [
      (clip.additive ? 0 : hips.position[0]) + (pose.hipsX ?? 0) * spec.scale,
      (clip.additive ? 0 : hips.position[1]) + (pose.hipsY ?? 0) * spec.scale,
    ]]), POSITION_TOLERANCE),
  });
  for (const bone of bones) {
    const sign = SIGNS[bone.name];
    if (!sign) continue;
    tracks.push({
      path: trackPath(bone, 'rotation'),
      keys: reduce(clip.samples.map(({t, pose}) => [t, sign[1] * (pose[sign[0]] ?? 0) * RAD]), ROTATION_TOLERANCE),
    });
  }
  if (clip.nock) {
    for (const [side, key] of [['Front', 'nockF'], ['Back', 'nockB']]) {
      const nock = bones.find((bone) => bone.name === 'Nock' + side);
      tracks.push({
        path: trackPath(nock, 'position'),
        keys: reduce(clip.samples.map(({t, pose}) => [t, [
          nock.position[0], nock.position[1] - (pose[key] ?? 0) * spec.scale,
        ]]), POSITION_TOLERANCE),
      });
    }
  }
  return clip.additive ? tracks.slice(1) : tracks;
}

function resetClip(bones) {
  const tracks = [];
  for (const bone of bones) {
    if (bone.name === 'Hips' || bone.name.startsWith('Nock')) {
      tracks.push({path: trackPath(bone, 'position'), keys: [[0, bone.position]]});
    }
    if (SIGNS[bone.name]) tracks.push({path: trackPath(bone, 'rotation'), keys: [[0, 0]]});
  }
  return {name: 'RESET', length: 0.001, loop: false, tracks};
}

// Bones the arm actions own: everything above the pelvis.
function upperFilter(bones) {
  const upper = bones.filter((bone) => !/^(Hips|Leg|Foot)/.test(bone.name));
  return upper.map((bone) => trackPath(bone, bone.name.startsWith('Nock') ? 'position' : 'rotation'));
}

function build(spec, options) {
  const J = joints(spec);
  const painter = new Painter('g');
  const bones = withNocks(skeleton(J), spec);
  const {cells, layers} = layersOf(painter, spec, J);
  const sheet = pack(cells, painter.defs, options.sheetWidth ?? 1024);
  const scene = new Scene();
  const texture = scene.ext('Texture2D', options.resourceDir + '/' + spec.file + '.svg');

  const {clips, strides} = library(spec, J, bones);
  const built = [resetClip(bones), ...clips.map((clip) => ({...clip, tracks: tracksOf(clip, bones, spec)}))];
  const entries = {};
  for (const clip of built) entries['&"' + clip.name + '"'] = animation(scene, clip);
  const libraryResource = scene.sub('AnimationLibrary', 'clips', {_data: entries});
  const root = tree(scene, {upper: UPPER, full: FULL}, upperFilter(bones));

  scene.node('Rig', 'Node2D', null, {
    texture_filter: 4,
    'metadata/body': spec.id,
    'metadata/stride_walk': strides.walk,
    'metadata/stride_jog': strides.jog,
    'metadata/stride_run': strides.run,
    'metadata/height': -J.top,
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
      if (layer.bones.has(bone.name)) skin.push(bone.path, floats(layer.bones.get(bone.name)));
    }
    const properties = {};
    if (layer.hidden) properties.visible = false;
    if (layer.color !== 1) {
      properties.color = raw('Color(' + [layer.color, layer.color, layer.color, 1].join(', ') + ')');
    }
    Object.assign(properties, {
      texture,
      skeleton: nodePath('../../Skeleton'),
      polygon: vectors(layer.vertices),
      uv: vectors(layer.uvs.map(([x, y]) => [(cell.x + x) * TEXTURE_SCALE, (cell.y + y) * TEXTURE_SCALE])),
      polygons: layer.quads.map((quad) => ints(quad)),
      bones: skin,
    });
    if (layer.slot) properties['metadata/slot'] = layer.slot;
    if (layer.item) properties['metadata/item'] = layer.item;
    scene.node(layer.name, 'Polygon2D', 'Art', properties);
  }
  scene.node('Clips', 'AnimationPlayer', '.', {libraries: {'&""': libraryResource}});
  scene.node('Tree', 'AnimationTree', '.', {
    tree_root: root,
    anim_player: nodePath('../Clips'),
    callback_mode_process: 2,
  });
  return {scene: scene.toString(), svg: sheet.svg, strides, sheet, layers, bones, joints: J, clips};
}

// The flying arrow as its own small sheet: the same art the bow hand holds.
function arrow() {
  const painter = new Painter('g');
  const art = heldArt(painter).arrow;
  const [x1, y1, x2, y2] = art.box;
  return pack([{name: 'arrow', box: {x1, y1, x2, y2}, svg: art.svg}], painter.defs, x2 - x1 + 8).svg;
}

module.exports = {TEXTURE_SCALE, arrow, build};
