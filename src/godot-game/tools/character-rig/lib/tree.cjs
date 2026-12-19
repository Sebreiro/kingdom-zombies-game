'use strict';

// The AnimationTree of a rig, written as scene sub-resources. Every body gets the same tree; the game drives it by
// the parameter names below, so the names are a contract with the runtime (RigTreeNames in the game code).
//
//   Idle, Gait, Jump -> Loco (transition)                      what the legs do
//   Act (transition over the upper-body clips) -> UpperMix     an arm action over the legs, upper-body bones only
//   Full (transition over the whole-body clips) -> FullMix     sitting, gathering, dying
//   Flinch (additive)                                          a short recoil on top of everything
//
// Every clip is positioned by a TimeSeek node, so the game clock decides the pose and nothing drifts. The Act and
// Full transitions sit under a seek and switch at once; the two mix amounts fade an action in and out.

const {nodePath, raw, stringName, vector} = require('./tscn.cjs');

const GAIT_POINTS = [['walk', 0], ['jog', 1], ['run', 2]];

function tree(scene, names, filters) {
  const connections = [];
  const nodes = {};
  let column = 0;
  const place = (name, resource, row) => {
    nodes['nodes/' + name + '/node'] = resource;
    nodes['nodes/' + name + '/position'] = vector(column * 220, row * 120);
    column++;
  };
  const connect = (to, port, from) => connections.push(stringName(to), port, stringName(from));
  const animation = (clip) => scene.sub('AnimationNodeAnimation', 'play_' + clip, {animation: stringName(clip)});
  const seek = (name) => scene.sub('AnimationNodeTimeSeek', 'seek_' + name, {});
  const transition = (id, inputs, fade) => {
    const properties = {xfade_time: fade, input_count: inputs.length};
    inputs.forEach((input, index) => {
      properties['input_' + index + '/name'] = input;
      properties['input_' + index + '/auto_advance'] = false;
      properties['input_' + index + '/break_loop_at_end'] = false;
      properties['input_' + index + '/reset'] = false;
    });
    return scene.sub('AnimationNodeTransition', id, properties);
  };

  const gait = {min_space: 0, max_space: 2, sync: true};
  GAIT_POINTS.forEach(([clip, position], index) => {
    gait['blend_point_' + index + '/node'] = animation(clip);
    gait['blend_point_' + index + '/pos'] = position;
  });
  place('Idle', animation('idle'), 0);
  place('IdleSeek', seek('idle'), 0);
  connect('IdleSeek', 0, 'Idle');
  place('Gait', scene.sub('AnimationNodeBlendSpace1D', 'gait', gait), 1);
  place('GaitSeek', seek('gait'), 1);
  connect('GaitSeek', 0, 'Gait');
  place('Jump', animation('jump'), 2);
  place('JumpSeek', seek('jump'), 2);
  connect('JumpSeek', 0, 'Jump');
  place('Loco', transition('loco', ['idle', 'move', 'air'], 0.14), 1);
  connect('Loco', 0, 'IdleSeek');
  connect('Loco', 1, 'GaitSeek');
  connect('Loco', 2, 'JumpSeek');

  const acts = [];
  column = 0;
  for (const clip of names.upper) {
    place('Act_' + clip, animation(clip), 3);
    acts.push([clip, 'Act_' + clip]);
  }
  for (const side of ['front', 'back']) {
    const name = 'Bow' + side[0].toUpperCase() + side.slice(1);
    place(name + 'Hold', animation('bow_hold_' + side), 4);
    place(name + 'Drawn', animation('bow_drawn_' + side), 4);
    place(name, scene.sub('AnimationNodeBlend2', 'bow_' + side, {}), 4);
    connect(name, 0, name + 'Hold');
    connect(name, 1, name + 'Drawn');
    acts.push(['bow_' + side, name]);
  }
  place('Act', transition('act', acts.map(([input]) => input), 0), 5);
  acts.forEach(([, node], index) => connect('Act', index, node));
  place('ActSeek', seek('act'), 5);
  connect('ActSeek', 0, 'Act');
  place('UpperMix', scene.sub('AnimationNodeBlend2', 'upper_mix', {
    filter_enabled: true,
    filters,
  }), 5);
  connect('UpperMix', 0, 'Loco');
  connect('UpperMix', 1, 'ActSeek');

  column = 0;
  names.full.forEach((clip) => place('Full_' + clip, animation(clip), 6));
  place('Full', transition('full', names.full, 0), 6);
  names.full.forEach((clip, index) => connect('Full', index, 'Full_' + clip));
  place('FullSeek', seek('full'), 6);
  connect('FullSeek', 0, 'Full');
  place('FullMix', scene.sub('AnimationNodeBlend2', 'full_mix', {}), 6);
  connect('FullMix', 0, 'UpperMix');
  connect('FullMix', 1, 'FullSeek');
  place('FlinchPose', animation('flinch'), 7);
  place('Flinch', scene.sub('AnimationNodeAdd2', 'flinch', {}), 7);
  connect('Flinch', 0, 'FullMix');
  connect('Flinch', 1, 'FlinchPose');
  nodes['nodes/output/position'] = vector(column * 220 + 220, 840);
  connect('output', 0, 'Flinch');
  return scene.sub('AnimationNodeBlendTree', 'tree', {
    graph_offset: vector(0, 0),
    ...nodes,
    node_connections: connections,
  });
}

// One Animation resource. Tracks: {path, kind: 'rotation' | 'position', keys: [[time, value]]}.
function animation(scene, clip) {
  const properties = {resource_name: clip.name, length: clip.length};
  if (clip.loop) properties.loop_mode = 1;
  clip.tracks.forEach((track, index) => {
    const prefix = 'tracks/' + index + '/';
    properties[prefix + 'type'] = 'value';
    properties[prefix + 'imported'] = false;
    properties[prefix + 'enabled'] = true;
    properties[prefix + 'path'] = nodePath(track.path);
    properties[prefix + 'interp'] = 1;
    properties[prefix + 'loop_wrap'] = true;
    properties[prefix + 'keys'] = {
      times: raw('PackedFloat32Array(' + track.keys.map(([time]) => round(time)).join(', ') + ')'),
      transitions: raw('PackedFloat32Array(' + track.keys.map(() => 1).join(', ') + ')'),
      update: 0,
      values: track.keys.map(([, value]) => (Array.isArray(value) ? vector(value[0], value[1])
        : raw(real(value)))),
    };
  });
  return scene.sub('Animation', 'clip_' + clip.name, properties);
}

const round = (value) => String(Math.round(value * 10000) / 10000);
const real = (value) => {
  const text = round(value);
  if (text === '-0') return '0.0';
  return /[.e]/.test(text) ? text : text + '.0';
};

// Drops keys a straight line between their neighbours already describes.
function reduce(keys, tolerance) {
  if (keys.length <= 2) return keys;
  const distance = (a, b) => (Array.isArray(a) ? Math.hypot(a[0] - b[0], a[1] - b[1]) : Math.abs(a - b));
  const between = (a, b, time) => {
    const u = (time - a[0]) / (b[0] - a[0]);
    return Array.isArray(a[1]) ? [a[1][0] + (b[1][0] - a[1][0]) * u, a[1][1] + (b[1][1] - a[1][1]) * u]
      : a[1] + (b[1] - a[1]) * u;
  };
  const kept = [keys[0]];
  let anchor = 0;
  for (let index = 2; index < keys.length; index++) {
    let fits = true;
    for (let inner = anchor + 1; inner < index && fits; inner++) {
      fits = distance(between(keys[anchor], keys[index], keys[inner][0]), keys[inner][1]) <= tolerance;
    }
    if (!fits) {
      anchor = index - 1;
      kept.push(keys[anchor]);
    }
  }
  kept.push(keys.at(-1));
  return kept;
}

module.exports = {GAIT_POINTS, animation, reduce, tree};
