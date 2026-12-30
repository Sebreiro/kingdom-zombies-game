'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const {RESOURCE_DIR, outputs} = require('./generate.cjs');
const {BODIES: SPECS, joints} = require('./lib/bodies.cjs');
const {AIM_LIMIT, RELEASE} = require('./lib/bow.cjs');
const {FULL, STRIKES, UPPER, facts, library} = require('./lib/clips.cjs');
const {Painter} = require('./lib/draw.cjs');
const {sole} = require('./lib/pose.cjs');
const {skeleton} = require('./lib/rig.cjs');
const {silhouette} = require('./lib/silhouette.cjs');
const {GRIP} = require('./lib/solve.cjs');
const {LOCO} = require('./lib/tree.cjs');
const {heldArt} = require('./lib/wardrobe.cjs');

const GAME = path.resolve(__dirname, '..', '..', 'game');
const BODIES = ['ch01', 'ch02', 'ch03', 'ch04', 'ch05', 'ch06', 'ch07', 'ch08'];
const NODE_TYPES = new Set(['Node2D', 'Skeleton2D', 'Bone2D', 'Polygon2D', 'AnimationPlayer', 'AnimationTree']);
const WORN = {
  headwear: ['IT-14', 'IT-18'], face: ['IT-15'], torso: ['IT-11', 'IT-13'], legs: ['IT-12'],
  armor: ['IT-19', 'IT-20'], gloves: ['IT-16'], boots: ['IT-17'], backpack: ['IT-23', 'IT-24'], belt: ['IT-21'],
  cloak: ['IT-30'],
};
const HELD = [
  'IT-02', 'IT-03', 'IT-04', 'IT-05', 'IT-06', 'IT-07', 'IT-08', 'IT-09', 'IT-10', 'IT-25', 'IT-26', 'IT-28',
  'IT-31',
];
const CLIPS = [
  'RESET', 'idle', 'idle_tired', 'idle_ready', 'fidget_a', 'fidget_b', 'fidget_c', 'walk', 'jog', 'run', 'back', 'turn',
  'skid', 'jump', 'land', 'bag_open', 'bag_search', 'bag_close', 'pocket_open', 'pocket_search', 'pocket_close',
  'hammer', 'chop', 'carry', 'reach', 'eat', 'spit', 'sit', 'gather', 'forage', 'death', 'flinch', 'tired', 'lean',
  'guard_right', 'guard_left', 'limp', 'kick', 'stagger_a', 'stagger_b', 'fall_back_a', 'fall_back_b', 'fall_back_c',
  'fall_front_a', 'fall_front_b', 'rise_back_a', 'rise_back_b', 'rise_front_a', 'rise_front_b', 'hit_head', 'hit_fold',
  'hit_turn', 'hit_back', 'hurt', 'windup', 'press_right', 'press_left',
  ...['right', 'left'].flatMap((hand) => ['punch', 'thrust', 'swing'].map((style) => 'heavy_' + hand + '_' + style)),
  ...['front', 'back'].flatMap((hand) => ['hold', 'draw_1', 'draw_2', 'draw_3', 'drawn'].map((stage) =>
    'bow_' + stage + '_' + hand)),
  ...['right', 'left'].flatMap((hand) => ['punch', 'thrust', 'swing'].flatMap((style) => ['a', 'b'].map((turn) =>
    'strike_' + hand + '_' + style + '_' + turn))),
  ...['thrust', 'swing'].flatMap((right) => ['thrust', 'swing'].map((left) => 'strike_both_' + right + '_' + left)),
];
const TREE_NODES = [
  'Idle', 'IdleSeek', 'Gait', 'GaitSeek', 'JumpSeek', 'BackSeek', 'LandSeek', 'SkidSeek', 'TurnSeek', 'Fidget',
  'FidgetSeek', 'Loco', 'Act', 'ActSeek', 'BowFront', 'BowBack', 'UpperMix', 'Full', 'FullSeek', 'FullBowFront',
  'FullBowBack', 'FullMix', 'Limp', 'PressLeft', 'PressRight', 'GuardLeft', 'GuardRight', 'Lean', 'Tired', 'Hurt',
  'Windup',
  'Flinch', 'HitHead', 'HitFold', 'HitTurn', 'HitBack',
];
const GAITS = ['walk', 'jog', 'run', 'back'];
// The drawing of a body has 8 pixels for one of the world, and the world has 16 for one u.
const RIG_PIXELS = 128;
// The content validators take a scene below one MiB, and a small later change must still fit.
const SCENE_LIMIT = 1048576 - 15 * 1024;
// The pack of the items whose only picture is their icon on the icon sheet.
const ITEM_PACK = 'content/packs/items-25-31.json';

const built = outputs(RESOURCE_DIR);
// The motion of every body as solved joint angles.
const motion = SPECS.map((spec) => {
  const J = joints(spec);
  return {id: spec.file, spec, J, ...library(spec, J, skeleton(J))};
});
const clipOf = (body, name) => body.clips.find((clip) => clip.name === name);

// The slot and item of every layer of a scene, read from the Polygon2D node blocks.
function layers(scene) {
  const rows = [];
  const blocks = scene.split('\n\n').filter((entry) => entry.startsWith('[node ') && /type="Polygon2D"/.test(entry));
  for (const block of blocks) {
    const slot = /^metadata\/slot = "([^"]+)"$/m.exec(block);
    const item = /^metadata\/item = "([^"]+)"$/m.exec(block);
    rows.push({
      name: /name="([^"]+)"/.exec(block)[1], slot: slot?.[1], item: item?.[1],
      hidden: /^visible = false$/m.test(block),
    });
  }
  return rows;
}

const multiply = (m, n) => [m[0] * n[0] + m[2] * n[1], m[1] * n[0] + m[3] * n[1], m[0] * n[2] + m[2] * n[3],
  m[1] * n[2] + m[3] * n[3], m[0] * n[4] + m[2] * n[5] + m[4], m[1] * n[4] + m[3] * n[5] + m[5]];

// The matrix of a transform attribute made of translate, rotate and scale steps.
function matrix(text) {
  let result = [1, 0, 0, 1, 0, 0];
  for (const [, name, values] of text.matchAll(/(translate|rotate|scale)\(([^)]*)\)/g)) {
    const v = values.trim().split(/[ ,]+/).map(Number);
    const angle = v[0] * Math.PI / 180;
    const step = name === 'translate' ? [1, 0, 0, 1, v[0], v[1] ?? 0]
      : name === 'rotate' ? [Math.cos(angle), Math.sin(angle), -Math.sin(angle), Math.cos(angle), 0, 0]
        : [v[0], 0, 0, v[1] ?? v[0], 0, 0];
    result = multiply(result, step);
  }
  return result;
}

// What an SVG fragment draws: the smallest box round every path point and circle with the group transforms applied,
// the number of drawing tags (marks) and the fill and stroke values. A circle without a finite centre or radius is
// not drawn and is not measured.
function drawn(fragment) {
  const stack = [[1, 0, 0, 1, 0, 0]];
  const box = {x1: Infinity, y1: Infinity, x2: -Infinity, y2: -Infinity, marks: 0, fills: new Set()};
  const put = (m, x, y) => {
    const [px, py] = [m[0] * x + m[2] * y + m[4], m[1] * x + m[3] * y + m[5]];
    [box.x1, box.y1, box.x2, box.y2] = [Math.min(box.x1, px), Math.min(box.y1, py), Math.max(box.x2, px),
      Math.max(box.y2, py)];
  };
  for (const [tag] of fragment.matchAll(/<\/g>|<g\b[^>]*>|<path\b[^>]*>|<circle\b[^>]*>|<rect\b[^>]*>/g)) {
    const top = stack.at(-1);
    if (tag === '</g>') {
      stack.pop();
      continue;
    }
    if (tag.startsWith('<g')) {
      stack.push(multiply(top, matrix(/transform="([^"]*)"/.exec(tag)?.[1] ?? '')));
      continue;
    }
    box.marks++;
    for (const key of ['fill', 'stroke']) {
      const colour = new RegExp('\\b' + key + '="([^"]*)"').exec(tag)?.[1];
      if (colour && colour !== 'none') box.fills.add(colour);
    }
    if (tag.startsWith('<path')) {
      const numbers = [.../\bd="([^"]*)"/.exec(tag)[1].matchAll(/-?\d+(?:\.\d+)?/g)].map(([n]) => Number(n));
      for (let index = 0; index + 1 < numbers.length; index += 2) put(top, numbers[index], numbers[index + 1]);
    } else if (tag.startsWith('<circle')) {
      const [cx, cy, r] = ['cx', 'cy', 'r'].map((key) => Number(new RegExp(' ' + key + '="([^"]*)"').exec(tag)?.[1]));
      if (![cx, cy, r].every(Number.isFinite)) continue;
      for (const [dx, dy] of [[-r, -r], [r, -r], [r, r], [-r, r]]) put(top, cx + dx, cy + dy);
    }
  }
  return box;
}

test('the generator is deterministic and the game holds its current output', () => {
  const again = outputs(RESOURCE_DIR);
  assert.deepEqual([...again.files], [...built.files]);
  assert.deepEqual([...again.documents], [...built.documents]);
  for (const [name, text] of built.files) {
    assert.equal(fs.readFileSync(path.join(GAME, RESOURCE_DIR, name), 'utf8'), text, 'RIG_GENERATED_STALE ' + name);
  }
  for (const [name, text] of built.documents) {
    assert.equal(fs.readFileSync(path.join(GAME, name), 'utf8'), text, 'RIG_GENERATED_STALE ' + name);
  }
});

test('every generated file follows the repository text format', () => {
  for (const [name, text] of [...built.files, ...built.documents]) {
    assert.ok(text.endsWith('\n') && !text.endsWith('\n\n'), 'final newline ' + name);
    assert.ok(!text.includes('\r') && !text.includes('\t'), 'LF and no tabs ' + name);
    assert.ok(!/[ ]\n/.test(text), 'no trailing whitespace ' + name);
  }
});

test('each body has a scene the content validators accept', () => {
  for (const body of BODIES) {
    const scene = built.files.get(body + '.tscn');
    const lines = scene.split('\n');
    assert.match(lines[0], /^\[gd_scene load_steps=\d+ format=3\]$/);
    assert.ok(Buffer.byteLength(scene) < SCENE_LIMIT, 'scene size ' + body);
    const sections = lines.filter((line) => line.startsWith('['));
    assert.ok(sections.length < 1024, 'section count ' + body);
    assert.ok(sections.every((line) => /^\[(gd_scene|ext_resource|sub_resource|node) /.test(line)), 'sections ' + body);
    const external = sections.filter((line) => line.startsWith('[ext_resource '));
    assert.equal(external.length, 1);
    assert.ok(external[0].includes('type="Texture2D"')
      && external[0].includes('path="res://' + RESOURCE_DIR + '/' + body + '.svg"'), external[0]);
    for (const line of sections.filter((entry) => entry.startsWith('[node '))) {
      assert.ok(NODE_TYPES.has(/type="([^"]+)"/.exec(line)[1]), line);
    }
    const sheet = built.files.get(body + '.svg');
    assert.ok(sheet.startsWith('<svg ') && !/<script|<image|href|<!/i.test(sheet), 'self-contained sheet ' + body);
  }
});

test('each body carries the layers of every wearable, held item, tool and the crown', () => {
  for (const body of BODIES) {
    const rows = layers(built.files.get(body + '.tscn'));
    const has = (slot, item) => rows.some((row) => row.slot === slot && row.item === item && row.hidden);
    for (const [slot, items] of Object.entries(WORN)) {
      for (const item of items) assert.ok(has(slot, item), body + ' ' + slot + ' ' + item);
    }
    for (const item of HELD) {
      assert.ok(has('left', item) && has('right', item), body + ' held ' + item);
    }
    assert.ok(has('left-arrow', 'IT-02') && has('right-arrow', 'IT-02'), body + ' nocked arrow');
    assert.ok(has('tool', 'hammer') && has('tool', 'axe') && has('crown', 'crown'), body + ' props');
    assert.ok(WORN.backpack.every((item) => has('backpack-front', item)), body + ' open packs');
    assert.ok(['blink', 'strain', 'pain'].every((item) => has('expression', item)), body + ' expressions');
    assert.ok(rows.filter((row) => !row.slot).every((row) => !row.hidden), body + ' body layers are shown');
  }
});

test('each body has the clips and the animation tree inputs the game drives', () => {
  for (const body of BODIES) {
    const scene = built.files.get(body + '.tscn');
    for (const clip of CLIPS) assert.ok(scene.includes('&"' + clip + '"'), body + ' clip ' + clip);
    for (const node of TREE_NODES) assert.ok(scene.includes('nodes/' + node + '/node = '), body + ' tree ' + node);
    assert.match(scene, /^callback_mode_process = 2$/m);
    for (const gait of GAITS) {
      assert.match(scene, new RegExp('^metadata/stride_' + gait + ' = [0-9.]+$', 'm'));
      assert.match(scene, new RegExp('^metadata/steps_' + gait + ' = PackedFloat32Array\\([0-9., ]+\\)$', 'm'));
    }
    for (const clip of CLIPS.slice(1)) assert.match(scene, new RegExp('^metadata/length_' + clip + ' = [0-9.]+$', 'm'));
    for (const input of [...LOCO, ...UPPER, ...FULL]) assert.ok(scene.includes('"' + input + '"'), body + ' ' + input);
  }
});

test('each body tells how thick it is around its bones, and its feet stand on the ground', () => {
  for (const {id, J} of motion) {
    const scene = built.files.get(id + '.tscn');
    const spots = Object.fromEntries([...scene.matchAll(
      /^metadata\/flesh_(\w+) = PackedFloat32Array\(([-0-9., ]+)\)$/gm)]
      .map(([, bone, values]) => [bone, values.split(', ').map(Number)]));
    assert.deepEqual(Object.keys(spots).sort(), ['ArmBackLower', 'ArmBackUpper', 'ArmFrontLower', 'ArmFrontUpper',
      'Chest', 'FootBack', 'FootFront', 'HandBack', 'HandFront', 'Head', 'Hips', 'LegBackLower', 'LegBackUpper',
      'LegFrontLower', 'LegFrontUpper', 'Spine'], id);
    for (const [bone, values] of Object.entries(spots)) {
      assert.ok(values.length % 3 === 0 && values.every((value, index) => index % 3 < 2 || value >= 0),
        id + ' ' + bone);
    }
    const lowest = Math.max(...spots.FootFront.filter((_, index) => index % 3 === 1));
    assert.ok(Math.abs(lowest + J.ankle[1]) < 0.01, 'the sole is on the ground ' + id);
  }
});

test('a planted foot stays where it is and no foot goes into the ground', () => {
  for (const {id, J, solver, clips, gaits} of motion) {
    const [heel, toe] = sole(J, solver.scale);
    for (const gait of GAITS) {
      const direction = gait === 'back' ? -1 : 1;
      const {stride} = gaits[gait];
      for (const [side, row, lift] of [['Front', 'front', 0], ['Back', 'back', J.back[1]]]) {
        const [down, up] = gaits[gait][row];
        const contact = (up - down + 1) % 1;
        let before;
        for (const {t, pose} of clipOf({clips}, gait).samples) {
          const world = solver.forward(pose);
          const ends = [heel, toe].map((point) => world.point('Foot' + side, point));
          assert.ok(ends.every(([, y]) => y - lift < 3), id + ' ' + gait + ' ' + side + ' under the ground at ' + t);
          const planted = (t - down + 1) % 1 <= contact;
          const lowest = ends[0][1] > ends[1][1] ? 0 : 1;
          const x = ends[lowest][0] + direction * stride * t;
          if (planted) assert.ok(ends[lowest][1] - lift > -4, id + ' ' + gait + ' ' + side + ' floats at ' + t);
          if (planted && before?.lowest === lowest) {
            assert.ok(Math.abs(x - before.x) < 3, id + ' ' + gait + ' ' + side + ' slides at ' + t);
          }
          before = planted ? {lowest, x} : undefined;
        }
      }
    }
  }
});

test('loops close, and knees and elbows bend only their own way', () => {
  for (const {id, clips} of motion) {
    for (const {name, loop, additive, samples} of clips) {
      const [first, last] = [samples[0].pose, samples.at(-1).pose];
      if (loop) {
        for (const key of Object.keys(first)) {
          if (typeof first[key] !== 'number') continue;
          assert.ok(Math.abs(first[key] - last[key]) < 0.01, id + ' ' + name + ' does not close at ' + key);
        }
      }
      // An additive layer holds differences, and the forearm of a drawing arm turns round its foreshortened elbow.
      if (additive) continue;
      for (const {t, pose} of samples) {
        for (const key of name.startsWith('bow_') ? ['knF', 'knB'] : ['knF', 'knB', 'elF', 'elB']) {
          assert.ok(pose[key] > -4 && pose[key] < 165, id + ' ' + name + ' bends ' + key + ' to ' + pose[key] + ' at '
            + t);
        }
      }
    }
  }
});

test('the two hands strike differently and a straight blow lands at the contact time', () => {
  const mirror = {shF: 'shB', elF: 'elB', shB: 'shF', elB: 'elF', twist: 'twist', spine: 'spine', hips: 'hips'};
  const rows = facts(motion[0]);
  for (const body of motion) {
    for (const style of ['punch', 'thrust', 'swing']) {
      for (const turn of ['a', 'b']) {
        const right = clipOf(body, 'strike_right_' + style + '_' + turn).samples;
        for (const other of ['a', 'b']) {
          const left = clipOf(body, 'strike_left_' + style + '_' + other).samples;
          const gap = right.reduce((sum, {pose}, index) => sum + Object.entries(mirror).reduce((total, [key, twin]) =>
            total + Math.abs(pose[key] - left[index].pose[twin]), 0), 0) / right.length;
          assert.ok(gap > 40, body.id + ' ' + style + ' ' + turn + other + ' differ by ' + gap + ' degrees');
        }
      }
      if (style === 'swing' || body.spec.face !== 'human') continue;
      for (const [hand, side] of [['right', 'Front'], ['left', 'Back']]) {
        const reach = clipOf(body, 'strike_' + hand + '_' + style + '_a').samples.map(({t, pose}) =>
          [t, body.solver.forward(pose).point('Hand' + side, [0, 0])[0]]);
        const far = Math.max(...reach.map(([, x]) => x));
        const [, landed] = reach.find(([t]) => t >= rows['contact_' + style]);
        assert.ok(far - landed < 12, body.id + ' ' + hand + ' ' + style + ' lands ' + (far - landed) + ' short');
      }
    }
  }
  assert.equal(new Set(STRIKES).size, 16);
});

test('a heavy blow is held far behind the body and lands far in front of it, and the kick meets its target', () => {
  const rows = facts(motion[0]);
  const near = (samples, time) => samples.reduce((best, entry) =>
    Math.abs(entry.t - time) < Math.abs(best.t - time) ? entry : best).pose;
  for (const body of motion) {
    const place = (pose, bone) => body.solver.forward(pose).point(bone, [0, 0]);
    for (const [hand, side] of [['right', 'Front'], ['left', 'Back']]) {
      for (const style of ['punch', 'thrust', 'swing']) {
        const {samples} = clipOf(body, 'heavy_' + hand + '_' + style);
        const name = body.id + ' ' + hand + ' ' + style;
        const [from, until] = rows.windup_heavy.map((time) => place(near(samples, time), 'Hand' + side));
        const landed = place(near(samples, rows.contact_heavy), 'Hand' + side);
        assert.ok(Math.hypot(from[0] - until[0], from[1] - until[1]) < 26 * body.spec.scale,
          name + ' holds its wind-up');
        assert.ok(landed[0] - until[0] > 75 * body.spec.scale, name + ' travels ' + (landed[0] - until[0]));
        const hips = place(near(samples, rows.contact_heavy), 'Hips')[0] - place(near(samples, rows.windup_heavy[1]),
          'Hips')[0];
        assert.ok(hips > 25, name + ' has the body behind it');
      }
    }
    const {samples} = clipOf(body, 'kick');
    const reach = samples.map(({pose}) => place(pose, 'FootFront')[0]);
    assert.ok(Math.max(...reach) - place(near(samples, rows.contact_kick), 'FootFront')[0] < 8, body.id + ' kick');
    assert.ok(Math.max(...reach) > 95 * body.spec.scale, body.id + ' kicks ' + Math.max(...reach));
  }
});

test('every fall ends in the pose its rises start from, on the ground and not in it', () => {
  const turn = (a, b) => Math.abs(a - b - 360 * Math.round((a - b) / 360));
  for (const body of motion) {
    const outline = silhouette(body.spec, body.J, skeleton(body.J));
    const lowest = (pose, names) => outline.depth(body.solver.forward(pose), ...names);
    for (const [side, falls] of [['back', 'abc'], ['front', 'ab']]) {
      const lying = clipOf(body, 'rise_' + side + '_a').samples[0].pose;
      const others = [...[...falls].map((turnOf) => clipOf(body, 'fall_' + side + '_' + turnOf).samples.at(-1).pose),
        clipOf(body, 'rise_' + side + '_b').samples[0].pose];
      for (const pose of others) {
        for (const [key, value] of Object.entries(lying)) {
          if (typeof value !== 'number' || !(key in motion[0].clips[0].samples[0].pose)) continue;
          const apart = /^(hipsX|hipsY|F|B)/.test(key) ? Math.abs(value - pose[key]) : turn(value, pose[key]);
          assert.ok(apart < 0.05, body.id + ' ' + side + ' differs at ' + key + ' by ' + apart);
        }
      }
      const trunk = lowest(lying, ['Hips', 'Spine', 'Chest']);
      assert.ok(Math.abs(trunk) < 3, body.id + ' ' + side + ' lies ' + trunk + ' from the ground');
    }
    for (const {name, samples} of body.clips.filter((clip) => /^(fall|rise)_/.test(clip.name))) {
      for (const {t, pose} of samples) {
        // Soft ground takes the toes and an elbow, and never the trunk or the head.
        for (const part of outline.parts) {
          const deep = lowest(pose, [part]);
          assert.ok(deep < (/^(Arm|Hand|Foot)/.test(part) ? 6 : 3),
            body.id + ' ' + name + ' has ' + part + ' ' + deep + ' in the ground at ' + t);
        }
      }
    }
  }
});

test('a bat in either hand stays out of the ground in every heavy blow, stumble, kick, fall and rise', () => {
  const [length, angle] = [90, 65 * Math.PI / 180];
  for (const {id, spec, solver, clips} of motion) {
    const tip = [2 + Math.sin(angle) * length, 12 + Math.cos(angle) * length].map((value) => value * spec.scale);
    for (const {name, samples} of clips) {
      if (!/^(heavy_\w+_swing|stagger_|kick|fall_|rise_)/.test(name)) continue;
      for (const {t, pose} of samples) {
        const world = solver.forward(pose);
        for (const hand of ['HandFront', 'HandBack']) {
          const deep = world.point(hand, tip)[1] + 4;
          assert.ok(deep < 7, id + ' ' + name + ' has the bat of ' + hand + ' ' + deep + ' in the ground at ' + t);
        }
      }
    }
  }
});

test('a wind-up keeps both feet of a zombie on the ground over every strike', () => {
  const rows = facts(motion[0]);
  for (const body of motion.filter(({spec}) => spec.face !== 'human')) {
    const outline = silhouette(body.spec, body.J, skeleton(body.J));
    const layer = clipOf(body, 'windup').samples[0].pose;
    for (const style of ['punch', 'thrust', 'swing']) {
      for (const strike of ['right', 'left'].flatMap((hand) => ['a', 'b'].map((turn) =>
        'strike_' + hand + '_' + style + '_' + turn))) {
        const {pose} = clipOf(body, strike).samples.reduce((best, entry) =>
          Math.abs(entry.t - rows['windup_' + style]) < Math.abs(best.t - rows['windup_' + style]) ? entry : best);
        const world = body.solver.forward(Object.fromEntries(Object.entries(pose).map(([key, value]) =>
          [key, typeof value === 'number' ? value + (layer[key] ?? 0) : value])));
        for (const foot of ['FootFront', 'FootBack']) {
          const deep = outline.depth(world, foot);
          assert.ok(Math.abs(deep) < 6, body.id + ' ' + strike + ' has ' + foot + ' ' + deep + ' from the ground');
        }
      }
    }
  }
});

test('the layers of a fight leave the feet of a body on guard where they stand', () => {
  for (const body of motion) {
    const guard = clipOf(body, 'idle_ready').samples[0].pose;
    const feet = (pose) => ['FootFront', 'FootBack'].map((bone) => body.solver.forward(pose).point(bone, [0, 0]));
    const stand = feet(guard);
    for (const name of ['hit_head', 'hit_fold', 'hit_turn', 'hit_back', 'windup']) {
      const layer = clipOf(body, name).samples[0].pose;
      const moved = feet(Object.fromEntries(Object.entries(guard).map(([key, value]) =>
        [key, typeof value === 'number' ? value + (layer[key] ?? 0) : value])));
      stand.forEach(([x, y], index) => assert.ok(Math.hypot(moved[index][0] - x, moved[index][1] - y) < 9,
        body.id + ' ' + name + ' moves a foot'));
    }
  }
});

test('the hurt leg walks in the phase and over the distance of the walk', () => {
  for (const {id, solver, clips} of motion) {
    const [walk, limp] = ['walk', 'limp'].map((name) => clipOf({clips}, name).samples);
    const height = (samples, at) => solver.forward(samples[Math.round(at * 40)].pose).point('Hips', [0, 0])[1];
    assert.ok(height(limp, 0.2) - height(walk, 0.2) > 4, id + ' sinks over the hurt leg');
    const step = (samples) => solver.forward(samples[0].pose).point('FootFront', [0, 0])[0];
    assert.ok(step(walk) - step(limp) > 8, id + ' steps short on the hurt leg');
  }
});

test('the axe of every body meets a tree at the distance that the host counts with', () => {
  const host = fs.readFileSync(path.join(GAME, '..', 'core', 'camp', 'duty', 'WorkGround.cs'), 'utf8');
  const wanted = Number(/AxeReachSubunits = (\d+);/.exec(host)[1]) / 1000;
  const at = facts(motion[0]).contact_chop;
  for (const body of motion) {
    const {axe} = heldArt(new Painter('axe'));
    const {pose} = clipOf(body, 'chop').samples.find(({t}) => t >= at);
    const world = body.solver.forward(pose);
    const theta = (90 - axe.angle) * Math.PI / 180;
    // The middle of the edge and the front of the head, from the grip along and across the haft.
    const reach = Math.max(...[[56, 0], [63, 15]].map(([x, y]) => world.point('HandFront', [
      GRIP[0] + x * Math.cos(theta) - y * Math.sin(theta), GRIP[1] + x * Math.sin(theta) + y * Math.cos(theta),
    ].map((value) => value * body.spec.scale))[0])) / RIG_PIXELS;
    assert.ok(reach >= wanted, body.id + ' reaches ' + reach.toFixed(2) + ' u');
  }
});

test('the arrow line of a drawn bow runs through the point where the host lets the arrow go', () => {
  const [{clips, solver}] = motion;
  for (const [hand, name] of [['front', 'Front'], ['back', 'Back']]) {
    for (const stage of ['hold', 'draw_2', 'drawn']) {
      const {samples} = clipOf({clips}, 'bow_' + stage + '_' + hand);
      for (let elevation = -45; elevation <= 60; elevation += 2.5) {
        // Between two keys the game turns every joint evenly.
        const place = (elevation + AIM_LIMIT) / (2 * AIM_LIMIT) * (samples.length - 1);
        const [low, high] = [samples[Math.floor(place)].pose, samples[Math.ceil(place)].pose];
        const pose = Object.fromEntries(Object.entries(low).map(([key, value]) => [key, typeof value === 'number'
          ? value + (high[key] - value) * (place % 1) : value]));
        const [x, y] = solver.forward(pose).point('Hand' + name, GRIP.map((value) => value * solver.scale));
        const angle = elevation * Math.PI / 180;
        const off = x * Math.sin(angle) + (y + RELEASE) * Math.cos(angle);
        assert.ok(Math.abs(off) < 2, stage + ' ' + hand + ' at ' + elevation + ' misses by ' + off.toFixed(1));
      }
    }
  }
});

test('a raised shield covers the front of every body from the mouth to the belly', () => {
  const edge = heldArt(new Painter('g'))['IT-31'].box[2];
  for (const body of motion) {
    const {scale, posture} = body.solver;
    for (const [hand, side] of [['right', 'Front'], ['left', 'Back']]) {
      const world = body.solver.forward(clipOf(body, 'guard_' + hand).samples[0].pose);
      const at = (bone, x, y) => world.point(bone, [(GRIP[0] + x) * scale, (GRIP[1] + y) * scale]);
      const [top, bottom] = [at('Hand' + side, edge, 0), at('Hand' + side, -edge, 0)].sort((a, b) => a[1] - b[1]);
      const chin = world.point('Head', [15 * scale * body.spec.head, 9 * scale * body.spec.head]);
      const belly = world.point('Spine', [0, 0]);
      const name = body.id + ' ' + hand;
      assert.ok(top[1] < chin[1] && bottom[1] > belly[1], name + ' leaves the front open');
      assert.ok(top[1] > chin[1] - 45 * scale, name + ' hides the head');
      const [wrist, tip] = [world.point('Hand' + side, [0, 0]), at('Hand' + side, 0, 20)];
      assert.ok(tip[0] > wrist[0] + 25 * scale, name + ' points forward');
      assert.ok(wrist[0] > world.point('Chest', [0, 0])[0], name + ' is in front of the chest');
      const joints = clipOf(body, 'guard_' + hand).samples[0].pose;
      assert.ok(joints['nock' + side[0]] > 20, name + ' turns the shield to the front ' + posture.elbow);
    }
  }
});

test('a raised shield takes the joints of its own arm and leaves the rest of the body', () => {
  for (const body of BODIES) {
    const scene = built.files.get(body + '.tscn');
    for (const [clip, side] of [['guard_left', 'Back'], ['guard_right', 'Front']]) {
      const block = scene.split('\n\n').find((entry) => entry.startsWith('[sub_resource type="AnimationNodeBlend2"')
        && entry.includes('id="' + clip + '"'));
      const paths = [...block.matchAll(/Skeleton\/[A-Za-z/]+:[a-z]+/g)].map(([path]) => path);
      assert.ok(paths.length >= 6 && paths.every((path) => path.includes('/Arm' + side + 'Upper')), body + ' ' + clip);
      assert.ok(!paths.some((path) => path.endsWith('/Arm' + side + 'Upper:position')), body + ' keeps its shoulder');
    }
  }
});

test('opening the pack brings it from the back to the front of the body', () => {
  const [opened, closed] = facts(motion[0]).bag_front;
  for (const body of motion) {
    // How far the middle of the pack lies in front of the spine, seen in the frame of the leaning chest.
    const offset = (name, time) => {
      const world = body.solver.forward(clipOf(body, name).samples.reduce((best, entry) =>
        Math.abs(entry.t - time) < Math.abs(best.t - time) ? entry : best).pose);
      const [chest, ahead, pack] = [world.point('Chest', [0, 0]), world.point('Chest', [1, 0]),
        world.point('Pack', [0, 20])];
      return (pack[0] - chest[0]) * (ahead[0] - chest[0]) + (pack[1] - chest[1]) * (ahead[1] - chest[1]);
    };
    const worn = offset('bag_open', 0);
    assert.ok(worn < -10, body.id + ' wears the pack on the back');
    assert.ok(offset('bag_open', opened) > worn + 8, body.id + ' swings the pack round');
    for (const time of [0, 0.5, 1, 1.5]) assert.ok(offset('bag_search', time) > 4, body.id + ' searches in front');
    assert.ok(offset('bag_close', closed) < offset('bag_close', 0) - 4, body.id + ' swings the pack back');
    assert.ok(Math.abs(offset('bag_close', 0.4) - worn) < 1, body.id + ' ends with the pack on the back');
  }
});

test('the documents bind every scene and sheet by the hash of its bytes', () => {
  const crypto = require('node:crypto');
  const bound = new Set();
  for (const pack of ['bodies-a', 'bodies-b', 'bodies-c']) {
    const document = JSON.parse(built.documents.get('content/packs/' + pack + '.json'));
    assert.equal(document.id, pack);
    for (const row of document.bodies) {
      for (const link of [row.scene, row.sheet]) {
        const name = path.posix.basename(link.path);
        assert.equal(link.path, 'res://' + RESOURCE_DIR + '/' + name);
        assert.equal(link.sha256, crypto.createHash('sha256').update(built.files.get(name)).digest('hex'));
        bound.add(name);
      }
    }
  }
  assert.deepEqual([...bound].sort(), BODIES.flatMap((body) => [body + '.svg', body + '.tscn']).sort());
  const fits = JSON.parse(built.documents.get('content/animation/fits-a.json'));
  assert.deepEqual(fits.items.map((item) => item.id), [...HELD, ...Object.values(WORN).flat()].sort());
});

test('every item has an icon of its footprint on the bound icon sheet', () => {
  const crypto = require('node:crypto');
  const items = JSON.parse(fs.readFileSync(path.join(GAME, 'content/config/items.json'), 'utf8')).definitions;
  const {icons} = JSON.parse(built.documents.get('content/animation/fits-a.json'));
  const sheet = built.files.get('icons.svg');
  assert.ok(sheet.startsWith('<svg ') && !/<script|<image|href|<!/i.test(sheet), 'self-contained icon sheet');
  assert.equal(icons.sheet.path, 'res://' + RESOURCE_DIR + '/icons.svg');
  assert.equal(icons.sheet.sha256, crypto.createHash('sha256').update(sheet).digest('hex'));
  assert.deepEqual(icons.items.map(({id, key}) => [id, key]),
    items.map((item) => [item.id, item.appearance.canonicalIcon]));
  const [width, height] = /^<svg [^>]*width="(\d+)" height="(\d+)"/.exec(sheet).slice(1).map(Number);
  icons.items.forEach(({id, rect: [x, y, w, h]}, index) => {
    assert.deepEqual([w, h], items[index].footprint.map((cells) => cells * icons.pixelsPerCell), id + ' footprint');
    assert.ok(x >= 0 && y >= 0 && x + w <= width && y + h <= height, id + ' inside the sheet');
    for (const other of icons.items.slice(index + 1)) {
      const [ox, oy, ow, oh] = other.rect;
      assert.ok(x + w <= ox || ox + ow <= x || y + h <= oy || oy + oh <= y, id + ' overlaps ' + other.id);
    }
  });
});

test('every icon is a real picture that stays in its rectangle and fills it', () => {
  const {icons} = JSON.parse(built.documents.get('content/animation/fits-a.json'));
  const fresh = JSON.parse(built.documents.get(ITEM_PACK)).items.map((item) => item.id);
  const lines = built.files.get('icons.svg').split('\n').slice(2, 2 + icons.items.length);
  const pictures = [];
  icons.items.forEach(({id, rect: [x, y, w, h]}, index) => {
    const lead = '<g transform="translate(' + x + ' ' + y + ')">';
    assert.ok(lines[index].startsWith(lead), id + ' is moved to its rectangle');
    const box = drawn(lines[index]);
    const over = Math.max(x - box.x1, y - box.y1, box.x2 - (x + w), box.y2 - (y + h));
    assert.ok(over <= 0, id + ' leaves its rectangle by ' + over.toFixed(1));
    assert.ok(box.marks >= 3, id + ' has ' + box.marks + ' marks');
    assert.ok(box.fills.size >= 3, id + ' has ' + box.fills.size + ' colours');
    const [wide, high] = [(box.x2 - box.x1) / w, (box.y2 - box.y1) / h];
    assert.ok(wide >= 0.45, id + ' fills ' + wide.toFixed(2) + ' of its width');
    assert.ok(high >= 0.55, id + ' fills ' + high.toFixed(2) + ' of its height');
    if (fresh.includes(id)) pictures.push(lines[index].slice(lead.length));
  });
  assert.equal(pictures.length, 7);
  assert.equal(new Set(pictures).size, pictures.length, 'the new icons differ from each other');
  for (const [tag] of pictures.join('').matchAll(/<circle\b[^>]*>/g)) {
    assert.match(tag, / r="[0-9.]+"/, 'a circle of a new icon has a radius');
  }
});

test('the held hammer, axe, potatoes and shield are real drawings that fill their hand cells', () => {
  const held = heldArt(new Painter('g'));
  for (const name of ['hammer', 'axe', 'IT-28', 'IT-31', 'shieldback']) {
    const {svg, box: [x1, y1, x2, y2]} = held[name];
    const box = drawn(svg);
    const over = Math.max(x1 - box.x1, y1 - box.y1, box.x2 - x2, box.y2 - y2);
    assert.ok(box.marks >= 3, name + ' has ' + box.marks + ' marks');
    assert.ok(box.fills.size >= 3, name + ' has ' + box.fills.size + ' colours');
    assert.ok(over <= 2, name + ' leaves its box by ' + over.toFixed(1));
    assert.ok((box.x2 - box.x1) / (x2 - x1) >= 0.6, name + ' is too narrow for its box');
    assert.ok((box.y2 - box.y1) / (y2 - y1) >= 0.6, name + ' is too low for its box');
  }
});

test('the item pack names the icon sheet, its size and the icon of each of its items', () => {
  const crypto = require('node:crypto');
  const pack = JSON.parse(built.documents.get(ITEM_PACK));
  const sheet = built.files.get('icons.svg');
  const {icons} = JSON.parse(built.documents.get('content/animation/fits-a.json'));
  const own = JSON.parse(fs.readFileSync(path.join(GAME, 'content/config/items.json'), 'utf8')).definitions
    .filter((item) => item.appearance.pack === ITEM_PACK);
  assert.deepEqual([pack.id, pack.schemaVersion, pack.version], [path.posix.basename(ITEM_PACK, '.json'), 1, 1]);
  assert.equal(pack.atlas.path, RESOURCE_DIR + '/icons.svg');
  assert.equal(pack.atlas.sha256, crypto.createHash('sha256').update(sheet).digest('hex'));
  const [width, height] = /^<svg [^>]*width="(\d+)" height="(\d+)"/.exec(sheet).slice(1).map(Number);
  assert.deepEqual([pack.atlas.width, pack.atlas.height], [width, height]);
  for (const extent of [pack.atlas.width, pack.atlas.height]) {
    assert.ok(Number.isSafeInteger(extent) && extent >= 1 && extent <= 16384, 'atlas extent ' + extent);
  }
  assert.equal(own.length, 7);
  assert.deepEqual(pack.items, own.map((item) => ({
    id: item.id, name: item.name, nameKey: item.nameKey, descriptionKey: item.descriptionKey,
    inventoryFootprint: item.footprint, canonicalIcon: item.appearance.canonicalIcon,
  })));
  assert.deepEqual(pack.parts.map(({key, item}) => [key, item]),
    own.map((item) => [item.appearance.canonicalIcon, item.id]));
  for (const {item, atlasRect} of pack.parts) {
    assert.ok(atlasRect.length === 4 && atlasRect.every(Number.isSafeInteger), item + ' whole numbers');
    assert.deepEqual(atlasRect, icons.items.find((icon) => icon.id === item).rect, item + ' icon rectangle');
    const [x, y, w, h] = atlasRect;
    assert.ok(x >= 0 && y >= 0 && w > 0 && h > 0 && x + w <= width && y + h <= height, item + ' inside the atlas');
  }
});

test('hammer and axe in a hand are the drawings of the work tools, and both strike with a swing', () => {
  const crypto = require('node:crypto');
  // One line of the node block of a layer: its mesh ('polygon') or its sheet cell ('uv').
  const line = (scene, name, key) => {
    const block = scene.split('\n\n').find((entry) => entry.startsWith('[node name="' + name + '" '));
    assert.ok(block, 'layer ' + name);
    return new RegExp('^' + key + ' = (.+)$', 'm').exec(block)[1];
  };
  for (const body of BODIES) {
    const scene = built.files.get(body + '.tscn');
    for (const [item, tool] of [['IT25', 'hammer'], ['IT26', 'axe']]) {
      assert.equal(line(scene, 'HeldFront_' + item, 'polygon'), line(scene, 'Tool_' + tool, 'polygon'),
        body + ' ' + item);
      for (const side of ['Front', 'Back']) {
        assert.equal(line(scene, 'Held' + side + '_' + item, 'uv'), line(scene, 'Tool_' + tool, 'uv'),
          body + ' ' + side + ' ' + item);
      }
    }
    const corners = line(scene, 'HeldFront_IT28', 'uv').match(/-?[0-9.]+/g).map(Number);
    const [xs, ys] = [corners.filter((_, index) => index % 2 === 0), corners.filter((_, index) => index % 2 === 1)];
    assert.ok(Math.max(...xs) - Math.min(...xs) >= 8 && Math.max(...ys) - Math.min(...ys) >= 8, body + ' potato cell');
  }
  const {strikeStyles, bindings} = JSON.parse(built.documents.get('content/animation/locomotion-melee.json'));
  assert.deepEqual([strikeStyles['IT-25'], strikeStyles['IT-26']], ['swing', 'swing']);
  for (const [index, name] of ['content/config/items.json', 'content/config/combat.json'].entries()) {
    assert.deepEqual(bindings[index], {
      path: 'src/godot-game/' + name,
      sha256: crypto.createHash('sha256').update(fs.readFileSync(path.join(GAME, name))).digest('hex'),
    });
  }
});
