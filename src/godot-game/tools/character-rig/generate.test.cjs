'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const {RESOURCE_DIR, outputs} = require('./generate.cjs');

const GAME = path.resolve(__dirname, '..', '..', 'game');
const BODIES = ['ch01', 'ch02', 'ch03', 'ch04', 'ch05', 'ch06', 'ch07', 'ch08'];
const NODE_TYPES = new Set(['Node2D', 'Skeleton2D', 'Bone2D', 'Polygon2D', 'AnimationPlayer', 'AnimationTree']);
const WORN = {
  headwear: ['IT-14', 'IT-18'], face: ['IT-15'], torso: ['IT-11', 'IT-13'], legs: ['IT-12'],
  armor: ['IT-19', 'IT-20'], gloves: ['IT-16'], boots: ['IT-17'], backpack: ['IT-23', 'IT-24'], belt: ['IT-21'],
};
const HELD = ['IT-02', 'IT-03', 'IT-04', 'IT-05', 'IT-06', 'IT-07', 'IT-08', 'IT-09', 'IT-10'];
const CLIPS = [
  'RESET', 'idle', 'walk', 'jog', 'run', 'jump', 'hammer', 'chop', 'carry', 'reach', 'eat', 'spit', 'sit', 'gather',
  'death', 'flinch', 'bow_hold_front', 'bow_drawn_front', 'bow_hold_back', 'bow_drawn_back',
];
const TREE_NODES = [
  'Loco', 'IdleSeek', 'Gait', 'GaitSeek', 'JumpSeek', 'Act', 'ActSeek', 'BowFront', 'BowBack', 'UpperMix', 'Full',
  'FullSeek', 'FullMix', 'Flinch',
];

const built = outputs(RESOURCE_DIR);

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
    assert.ok(rows.filter((row) => !row.slot).every((row) => !row.hidden), body + ' body layers are shown');
  }
});

test('each body has the clips and the animation tree inputs the game drives', () => {
  for (const body of BODIES) {
    const scene = built.files.get(body + '.tscn');
    for (const clip of CLIPS) assert.ok(scene.includes('&"' + clip + '"'), body + ' clip ' + clip);
    for (const front of ['none', 'punch', 'thrust', 'swing']) {
      for (const back of ['none', 'punch', 'thrust', 'swing']) {
        if (front === 'none' && back === 'none') continue;
        assert.ok(scene.includes('&"strike_' + front + '_' + back + '"'), body + ' strike ' + front + ' ' + back);
      }
    }
    for (const node of TREE_NODES) assert.ok(scene.includes('nodes/' + node + '/node = '), body + ' tree ' + node);
    assert.match(scene, /^callback_mode_process = 2$/m);
    for (const gait of ['walk', 'jog', 'run']) {
      assert.match(scene, new RegExp('^metadata/stride_' + gait + ' = [0-9.]+$', 'm'));
    }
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
