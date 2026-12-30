'use strict';

// The AnimationTree of a rig, written as scene sub-resources. Every body gets the same tree; the game drives it by
// the parameter names below, so the names are a contract with the runtime (RigNames in the game code).
//
//   Loco (transition)      what the legs do: idle, move, back, air, land, skid, turn or a fidget
//   Limp                   the walk with a hurt leg over the gaits, in their phase
//   Act -> UpperMix        an arm action over the legs, upper-body bones only
//   Full -> FullMix        an action or state of the whole body; it holds the arm actions too, for a body that stands
//   PressLeft, PressRight  a hand on a wound, the joints of that arm only
//   GuardLeft, GuardRight  the raised shield of a hand over everything before it, the joints of that arm only
//   Lean, Tired, Hurt, Windup, Flinch, HitHead, HitFold, HitTurn, HitBack   additive layers on top of everything
//
// Every clip is positioned by a TimeSeek node, so the game clock decides the pose and nothing drifts. The Act and
// Full transitions sit under a seek and switch at once; the two mix amounts fade an action in and out.

const {BOW_POINTS, FIDGETS, FULL, UPPER} = require('./clips.cjs');
const {nodePath, raw, stringName, vector} = require('./tscn.cjs');

const IDLE_POINTS = [['idle_tired', -1], ['idle', 0], ['idle_ready', 1]];
const GAIT_POINTS = [['walk', 0], ['jog', 1], ['run', 2]];
const LOCO = ['idle', 'move', 'air', 'back', 'land', 'skid', 'turn', 'fidget'];
const LOCO_FADE = 0.1;
// The additive layers in their order: the node and its clip.
const ADDITIVE = [['Lean', 'lean'], ['Tired', 'tired'], ['Hurt', 'hurt'], ['Windup', 'windup'], ['Flinch', 'flinch'],
  ['HitHead', 'hit_head'], ['HitFold', 'hit_fold'], ['HitTurn', 'hit_turn'], ['HitBack', 'hit_back']];

// A hand on a wound: the node, its clip and the arm whose joints it takes.
const PRESSES = [['PressLeft', 'press_left', 'Back'], ['PressRight', 'press_right', 'Front']];

// The guard of each hand, in the same words. It lies over a hand on a wound.
const GUARDS = [['GuardLeft', 'guard_left', 'Back'], ['GuardRight', 'guard_right', 'Front']];

// The filters are the bone tracks of the upper body and, for each arm, the tracks that a raised shield takes.
function tree(scene, filters, arms) {
  const connections = [];
  const nodes = {};
  let column = 0;
  let row = 0;
  const place = (name, resource) => {
    nodes['nodes/' + name + '/node'] = resource;
    nodes['nodes/' + name + '/position'] = vector(column * 220, row * 120);
    column++;
  };
  const line = () => {
    column = 0;
    row++;
  };
  const connect = (to, port, from) => connections.push(stringName(to), port, stringName(from));
  const animation = (clip, owner = '') => scene.sub('AnimationNodeAnimation', 'play_' + owner + clip,
    {animation: stringName(clip)});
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
  const space = (id, points, owner = '') => {
    const properties = {min_space: points[0][1], max_space: points.at(-1)[1], sync: true};
    points.forEach(([clip, position], index) => {
      properties['blend_point_' + index + '/node'] = animation(clip, owner);
      properties['blend_point_' + index + '/pos'] = position;
    });
    return scene.sub('AnimationNodeBlendSpace1D', id, properties);
  };
  // A source under its own seek: Idle and IdleSeek.
  const sought = (name, resource) => {
    place(name, resource);
    place(name + 'Seek', seek(name.toLowerCase()));
    connect(name + 'Seek', 0, name);
    line();
    return name + 'Seek';
  };
  // A transition over many clips and both bows, under one seek.
  const actions = (name, clips) => {
    const inputs = [];
    for (const clip of clips) {
      place(name + '_' + clip, animation(clip, name.toLowerCase() + '_'));
      inputs.push([clip, name + '_' + clip]);
    }
    for (const side of ['front', 'back']) {
      const bow = (name === 'Full' ? 'Full' : '') + 'Bow' + side[0].toUpperCase() + side.slice(1);
      place(bow, space(name.toLowerCase() + '_bow_' + side, BOW_POINTS.map(([stage, drawn]) =>
        ['bow_' + stage + '_' + side, drawn]), name.toLowerCase() + '_'));
      inputs.push(['bow_' + side, bow]);
    }
    line();
    place(name, transition(name.toLowerCase(), inputs.map(([input]) => input), 0));
    inputs.forEach(([, node], index) => connect(name, index, node));
    place(name + 'Seek', seek(name.toLowerCase()));
    connect(name + 'Seek', 0, name);
    return name + 'Seek';
  };

  // The gaits, and the walk with a hurt leg over them in the same phase, under one seek.
  const walking = () => {
    place('Gait', space('gait', GAIT_POINTS));
    place('LimpPose', animation('limp'));
    place('Limp', scene.sub('AnimationNodeBlend2', 'limp', {}));
    connect('Limp', 0, 'Gait');
    connect('Limp', 1, 'LimpPose');
    place('GaitSeek', seek('gait'));
    connect('GaitSeek', 0, 'Limp');
    line();
    return 'GaitSeek';
  };

  const legs = {
    idle: sought('Idle', space('idle', IDLE_POINTS)),
    move: walking(),
    air: sought('Jump', animation('jump')),
    back: sought('Back', animation('back')),
    land: sought('Land', animation('land')),
    skid: sought('Skid', animation('skid')),
    turn: sought('Turn', animation('turn')),
  };
  for (const clip of FIDGETS) place('Fidget_' + clip.slice(-1), animation(clip));
  place('Fidget', transition('fidget', FIDGETS, 0));
  FIDGETS.forEach((clip, index) => connect('Fidget', index, 'Fidget_' + clip.slice(-1)));
  place('FidgetSeek', seek('fidget'));
  connect('FidgetSeek', 0, 'Fidget');
  legs.fidget = 'FidgetSeek';
  line();
  place('Loco', transition('loco', LOCO, LOCO_FADE));
  LOCO.forEach((state, index) => connect('Loco', index, legs[state]));
  line();

  const act = actions('Act', UPPER);
  place('UpperMix', scene.sub('AnimationNodeBlend2', 'upper_mix', {filter_enabled: true, filters}));
  connect('UpperMix', 0, 'Loco');
  connect('UpperMix', 1, act);
  line();
  const full = actions('Full', FULL);
  place('FullMix', scene.sub('AnimationNodeBlend2', 'full_mix', {}));
  connect('FullMix', 0, 'UpperMix');
  connect('FullMix', 1, full);
  line();

  let last = 'FullMix';
  for (const [name, clip, side] of [...PRESSES, ...GUARDS]) {
    place(name + 'Pose', animation(clip));
    place(name, scene.sub('AnimationNodeBlend2', clip, {filter_enabled: true, filters: arms[side]}));
    connect(name, 0, last);
    connect(name, 1, name + 'Pose');
    last = name;
  }
  for (const [name, clip] of ADDITIVE) {
    place(name + 'Pose', animation(clip));
    place(name, scene.sub('AnimationNodeAdd2', name.toLowerCase(), {}));
    connect(name, 0, last);
    connect(name, 1, name + 'Pose');
    last = name;
  }
  nodes['nodes/output/position'] = vector(column * 220 + 220, row * 120);
  connect('output', 0, last);
  return scene.sub('AnimationNodeBlendTree', 'tree', {
    graph_offset: vector(0, 0),
    ...nodes,
    node_connections: connections,
  });
}

// One Animation resource. Tracks: {path, keys: [[time, value]]}; what equals the engine's default is left out.
function animation(scene, clip) {
  const properties = {resource_name: clip.name, length: clip.length};
  if (clip.loop) properties.loop_mode = 1;
  clip.tracks.forEach((track, index) => {
    const prefix = 'tracks/' + index + '/';
    properties[prefix + 'type'] = 'value';
    properties[prefix + 'path'] = nodePath(track.path);
    properties[prefix + 'keys'] = {
      times: raw('PackedFloat32Array(' + track.keys.map(([time]) => short(time, 1000)).join(',') + ')'),
      values: track.keys.map(([, value]) => (Array.isArray(value)
        ? raw('Vector2(' + short(value[0], 100) + ',' + short(value[1], 100) + ')') : raw(real(value)))),
    };
  });
  return scene.sub('Animation', 'clip_' + clip.name, properties);
}

const short = (value, steps) => String(Math.round(value * steps) / steps + 0);
const real = (value) => {
  const text = short(value, 1000);
  return /[.e]/.test(text) ? text : text + '.0';
};

// Drops keys a straight line between their neighbours already describes. A key at one of the marked times stays, so
// that a pose the game times a sound by is exact.
function reduce(keys, tolerance, marks = []) {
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
    let fits = !marks.includes(keys[index - 1][0]);
    for (let inner = anchor + 1; inner < index && fits; inner++) {
      fits = distance(between(keys[anchor], keys[index], keys[inner][0]), keys[inner][1]) <= tolerance;
    }
    if (!fits) {
      anchor = index - 1;
      kept.push(keys[anchor]);
    }
  }
  kept.push(keys.at(-1));
  if (kept.length === 2 && distance(kept[0][1], kept[1][1]) <= tolerance / 10) return [kept[0]];
  return kept;
}

module.exports = {ADDITIVE, GAIT_POINTS, GUARDS, IDLE_POINTS, LOCO, LOCO_FADE, PRESSES, animation, reduce, tree};
