'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const {RESOURCE_DIR, outputs} = require('./generate.cjs');
const {BODIES: SPECS, joints} = require('./lib/bodies.cjs');
const {AIM_LIMIT, RELEASE} = require('./lib/bow.cjs');
const {FULL, STRIKES, UPPER, facts, library} = require('./lib/clips.cjs');
const {sole} = require('./lib/pose.cjs');
const {skeleton} = require('./lib/rig.cjs');
const {GRIP} = require('./lib/solve.cjs');
const {LOCO} = require('./lib/tree.cjs');

const GAME = path.resolve(__dirname, '..', '..', 'game');
const BODIES = ['ch01', 'ch02', 'ch03', 'ch04', 'ch05', 'ch06', 'ch07', 'ch08'];
const NODE_TYPES = new Set(['Node2D', 'Skeleton2D', 'Bone2D', 'Polygon2D', 'AnimationPlayer', 'AnimationTree']);
const WORN = {
  headwear: ['IT-14', 'IT-18'], face: ['IT-15'], torso: ['IT-11', 'IT-13'], legs: ['IT-12'],
  armor: ['IT-19', 'IT-20'], gloves: ['IT-16'], boots: ['IT-17'], backpack: ['IT-23', 'IT-24'], belt: ['IT-21'],
};
const HELD = ['IT-02', 'IT-03', 'IT-04', 'IT-05', 'IT-06', 'IT-07', 'IT-08', 'IT-09', 'IT-10'];
const CLIPS = [
  'RESET', 'idle', 'idle_tired', 'idle_ready', 'fidget_a', 'fidget_b', 'fidget_c', 'walk', 'jog', 'run', 'back', 'turn',
  'skid', 'jump', 'land', 'bag_open', 'bag_search', 'bag_close', 'pocket_open', 'pocket_search', 'pocket_close',
    'hammer',
  'chop', 'carry', 'reach', 'eat', 'spit', 'sit', 'gather', 'death', 'flinch', 'tired', 'lean',
  ...['front', 'back'].flatMap((hand) => ['hold', 'draw_1', 'draw_2', 'draw_3', 'drawn'].map((stage) =>
    'bow_' + stage + '_' + hand)),
  ...['right', 'left'].flatMap((hand) => ['punch', 'thrust', 'swing'].flatMap((style) => ['a', 'b'].map((turn) =>
    'strike_' + hand + '_' + style + '_' + turn))),
  ...['thrust', 'swing'].flatMap((right) => ['thrust', 'swing'].map((left) => 'strike_both_' + right + '_' + left)),
];
const TREE_NODES = [
  'Idle', 'IdleSeek', 'Gait', 'GaitSeek', 'JumpSeek', 'BackSeek', 'LandSeek', 'SkidSeek', 'TurnSeek', 'Fidget',
  'FidgetSeek', 'Loco', 'Act', 'ActSeek', 'BowFront', 'BowBack', 'UpperMix', 'Full', 'FullSeek', 'FullBowFront',
  'FullBowBack', 'FullMix', 'Lean', 'Tired', 'Flinch',
];
const GAITS = ['walk', 'jog', 'run', 'back'];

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
    assert.ok(Buffer.byteLength(scene) < 1048576, 'scene size ' + body);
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
