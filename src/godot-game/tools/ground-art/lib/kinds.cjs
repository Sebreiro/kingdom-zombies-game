'use strict';

// The kinds of ground. Each one is a strip of pixel art at 8 sheet pixels per world unit, the scale of the trees and
// rocks of the world: a few rows above the ground line for what stands on the ground, the surface the feet touch, and
// the earth below it down to one shared dark colour. Every pixel is one colour of the palette or empty.

const {Canvas, numbers} = require('../../building-art/lib/canvas.cjs');

const WIDTH = 64;
const ABOVE = 6;
const BELOW = 32;
const HEIGHT = ABOVE + BELOW;
const VARIANTS = 3;

// The colour that every kind ends in at its lower edge. The world fills the rest below the pictures with it.
const DEEP = '#211a17';

const PALETTE = [
  DEEP,
  // Meadow.
  '#7c9a3e', '#63822f', '#4e6b2a', '#4a4023', '#6e4b30', '#7d5839', '#5c3e28', '#553827', '#623f2b', '#48301f',
  '#3f2b1f', '#34241a', '#8d897c', '#6f6b60', '#9a7448', '#e8d86a', '#d9d2c4',
  // Camp yard.
  '#a38a5e', '#b39a6c', '#8c7650', '#77603f', '#6b5638', '#5d4a33', '#46382a', '#d2bb6e',
  // Forest floor.
  '#b06a2a', '#c9922f', '#8a4f22', '#6e5a2a', '#587030', '#4a3a24', '#3d2d21', '#4a3728', '#33261d', '#2b201a',
  '#7a5a3a', '#5a4028', '#e0d6c0', '#b0452c',
  // Gravel.
  '#8f8b80', '#b3aea0', '#6d695f', '#4c4840', '#6a5c48', '#544736', '#40362b',
  // Mud.
  '#5a4634', '#8b7a66', '#5f7884', '#86a0aa', '#4a392b', '#40342c', '#4b4f55', '#5a5f66', '#34363b', '#6d7c3c',
  // Ash.
  '#55505a', '#6a6570', '#3a3638', '#2f2b2e', '#1c191c', '#7b46a8', '#a56bd0', '#262224', '#cfc6b0', '#6b5f4a',
  // Stone.
  '#77777c', '#9a9aa0', '#3c3c42', '#5c5c62', '#5f5f66', '#48484e', '#333338',
];

const GROUND = ABOVE;

// A row offset for every column that changes slowly and is the same at both ends, so a layer border has no step
// where two pictures meet.
function wobble(random, reach = 1) {
  const offsets = new Array(WIDTH).fill(0);
  let value = 0;
  for (let x = 4; x < WIDTH - 4;) {
    const run = random.whole(4, 9);
    value = Math.max(-reach, Math.min(reach, value + random.whole(-1, 1)));
    for (let step = 0; step < run && x < WIDTH - 4; step++, x++) offsets[x] = value;
  }
  return offsets;
}

// Fills the earth below the surface in layers. Each layer is {to, base, specks: [[colour, share], ...]}; `to` is its
// last depth, counted from the ground line.
function layers(canvas, random, rows) {
  const edges = rows.map((layer) => (layer.to < 3 || layer.to >= BELOW - 1 ? new Array(WIDTH).fill(0) : wobble(random)));
  for (let x = 0; x < WIDTH; x++) {
    for (let depth = 0; depth < BELOW; depth++) {
      const layer = rows.find((row, index) => depth <= row.to + edges[index][x]) || rows[rows.length - 1];
      let colour = layer.base;
      for (const [speck, share] of layer.specks || []) {
        if (random.chance(share)) colour = speck;
      }
      canvas.set(x, GROUND + depth, colour);
    }
  }
}

// The lower rows go over to the shared dark colour in a pattern of single pixels.
function sink(canvas) {
  for (let x = 0; x < WIDTH; x++) {
    for (let up = 0; up < 6; up++) {
      const y = HEIGHT - 1 - up;
      const dark = up < 2 || (up < 4 && (x + y) % 2 === 0) || (up < 6 && x % 2 === 0 && y % 2 === 0 && (x + y) % 4 === 0);
      if (dark) canvas.set(x, y, DEEP);
    }
  }
}

// A stone in the earth: a small lump with a light upper side.
function lump(canvas, random, x, depth, light, dark) {
  const width = random.whole(2, 4), height = random.whole(1, 2) + (width > 3 ? 1 : 0);
  for (let row = 0; row < height; row++) {
    const inset = row === 0 || row === height - 1 ? (width > 2 ? 1 : 0) : 0;
    for (let column = inset; column < width - (row === 0 ? inset : 0); column++) {
      if (x + column < 1 || x + column > WIDTH - 2) continue;
      canvas.set(x + column, GROUND + depth + row, row === 0 ? light : dark);
    }
  }
}

function lumps(canvas, random, count, from, to, light, dark) {
  for (let index = 0; index < count; index++) {
    lump(canvas, random, random.whole(2, WIDTH - 7), random.whole(from, to), light, dark);
  }
}

// A root or a crack that wanders down from a depth.
function strand(canvas, random, x, from, length, colour, pen = 1, drift = 0.5) {
  let column = x;
  for (let depth = from; depth < from + length && depth < BELOW - 3; depth++) {
    if (column >= 1 && column + pen <= WIDTH - 1) canvas.rect(column, GROUND + depth, pen, 1, colour);
    if (random.chance(drift)) column += random.pick([-1, 1]);
  }
}

// One pixel column above the ground line, such as a blade or a stalk.
function stalk(canvas, x, height, colour, head = null) {
  for (let row = 1; row <= height; row++) canvas.set(x, GROUND - row, row === height && head ? head : colour);
}

function grass(canvas, random) {
  layers(canvas, random, [
    {to: 0, base: '#7c9a3e', specks: [['#63822f', 0.35]]},
    {to: 1, base: '#63822f', specks: [['#4e6b2a', 0.4]]},
    {to: 2, base: '#4a4023', specks: [['#4e6b2a', 0.25], ['#5c3e28', 0.2]]},
    {to: 11, base: '#6e4b30', specks: [['#7d5839', 0.1], ['#5c3e28', 0.12]]},
    {to: 21, base: '#553827', specks: [['#623f2b', 0.1], ['#48301f', 0.12]]},
    {to: BELOW - 1, base: '#3f2b1f', specks: [['#34241a', 0.14]]},
  ]);
  for (let index = 0; index < 5; index++) strand(canvas, random, random.whole(3, WIDTH - 4), 2, random.whole(3, 7), '#9a7448');
  lumps(canvas, random, 4, 5, 24, '#8d897c', '#6f6b60');
  for (let x = 0; x < WIDTH; x++) {
    if (random.chance(0.55)) stalk(canvas, x, 1, random.pick(['#7c9a3e', '#63822f']));
  }
  for (let index = 0; index < 7; index++) {
    const x = random.whole(2, WIDTH - 4), tall = random.whole(2, 3);
    stalk(canvas, x, tall, '#63822f', '#7c9a3e');
    stalk(canvas, x + 1, tall - 1, '#4e6b2a', '#63822f');
    if (random.chance(0.5)) stalk(canvas, x - 1, tall - 1, '#63822f');
  }
  for (let index = 0; index < 2; index++) {
    const x = random.whole(3, WIDTH - 4);
    stalk(canvas, x, 3, '#4e6b2a', random.pick(['#e8d86a', '#d9d2c4']));
  }
}

function yard(canvas, random) {
  layers(canvas, random, [
    {to: 0, base: '#a38a5e', specks: [['#b39a6c', 0.25], ['#8c7650', 0.15]]},
    {to: 1, base: '#8c7650', specks: [['#77603f', 0.3]]},
    {to: 9, base: '#77603f', specks: [['#6b5638', 0.16]]},
    {to: 20, base: '#5d4a33', specks: [['#6b5638', 0.08], ['#46382a', 0.1]]},
    {to: BELOW - 1, base: '#46382a', specks: [['#3f2b1f', 0.12]]},
  ]);
  // Trodden streaks: short level lines.
  for (let index = 0; index < 9; index++) {
    const x = random.whole(1, WIDTH - 9), depth = random.whole(3, 18);
    canvas.rect(x, GROUND + depth, random.whole(3, 7), 1, depth < 10 ? '#6b5638' : '#46382a');
  }
  // Footprints: two darker dents in the surface.
  for (let index = 0; index < 3; index++) {
    const x = random.whole(2, WIDTH - 8);
    canvas.rect(x, GROUND, 2, 1, '#8c7650').rect(x + 4, GROUND, 2, 1, '#8c7650');
  }
  lumps(canvas, random, 3, 6, 24, '#8d897c', '#6f6b60');
  for (let index = 0; index < 6; index++) {
    const x = random.whole(1, WIDTH - 4);
    canvas.rect(x, GROUND - 1, random.whole(1, 2), 1, '#d2bb6e');
  }
  for (let index = 0; index < 2; index++) canvas.set(random.whole(1, WIDTH - 2), GROUND - 1, '#6f6b60');
}

function forest(canvas, random) {
  const leaves = ['#b06a2a', '#c9922f', '#8a4f22', '#6e5a2a'];
  layers(canvas, random, [
    {to: 0, base: '#6e5a2a', specks: [['#b06a2a', 0.3], ['#8a4f22', 0.25], ['#c9922f', 0.12], ['#587030', 0.14]]},
    {to: 1, base: '#4a3a24', specks: [['#8a4f22', 0.2], ['#587030', 0.08]]},
    {to: 11, base: '#3d2d21', specks: [['#4a3728', 0.14]]},
    {to: 23, base: '#33261d', specks: [['#3d2d21', 0.1]]},
    {to: BELOW - 1, base: '#2b201a', specks: [['#33261d', 0.1]]},
  ]);
  for (let index = 0; index < 3; index++) {
    strand(canvas, random, random.whole(4, WIDTH - 6), 1, random.whole(9, 16), '#7a5a3a', 2, 0.7);
  }
  for (let index = 0; index < 4; index++) strand(canvas, random, random.whole(3, WIDTH - 4), 2, random.whole(4, 9), '#5a4028');
  lumps(canvas, random, 2, 8, 24, '#6f6b60', '#4c4840');
  for (let x = 0; x < WIDTH; x++) {
    if (random.chance(0.4)) canvas.set(x, GROUND - 1, random.pick(leaves));
  }
  for (let index = 0; index < 4; index++) {
    const x = random.whole(2, WIDTH - 6);
    canvas.rect(x, GROUND - 2, random.whole(2, 3), 1, random.pick(leaves));
  }
  for (let index = 0; index < 2; index++) {
    const x = random.whole(2, WIDTH - 8);
    canvas.line(x, GROUND - 1, x + random.whole(3, 5), GROUND - 2, '#5a4028');
  }
  if (random.chance(0.34)) {
    const x = random.whole(4, WIDTH - 6);
    canvas.set(x, GROUND - 1, '#e0d6c0').set(x, GROUND - 2, '#e0d6c0').rect(x - 1, GROUND - 3, 3, 1, '#b0452c');
  }
  for (let index = 0; index < 3; index++) canvas.rect(random.whole(1, WIDTH - 5), GROUND, random.whole(2, 4), 1, '#587030');
}

function gravel(canvas, random) {
  layers(canvas, random, [
    {to: 5, base: '#4c4840', specks: []},
    {to: 14, base: '#6a5c48', specks: [['#544736', 0.14]]},
    {to: 23, base: '#544736', specks: [['#40362b', 0.12]]},
    {to: BELOW - 1, base: '#40362b', specks: [['#34241a', 0.1]]},
  ]);
  // Pebbles, packed side by side in rows.
  for (let depth = 0; depth < 6; depth += 2) {
    for (let x = random.whole(-2, 0); x < WIDTH;) {
      const width = random.whole(2, 4), shade = random.pick(['#8f8b80', '#8f8b80', '#b3aea0', '#6d695f']);
      for (let column = Math.max(0, x); column < Math.min(WIDTH, x + width); column++) {
        canvas.set(column, GROUND + depth, shade === '#6d695f' ? '#8f8b80' : shade === '#8f8b80' ? '#b3aea0' : shade);
        canvas.set(column, GROUND + depth + 1, shade === '#b3aea0' ? '#8f8b80' : '#6d695f');
      }
      x += width + (random.chance(0.6) ? 1 : 0);
    }
  }
  lumps(canvas, random, 9, 7, 26, '#8f8b80', '#6d695f');
  for (let index = 0; index < 6; index++) {
    const x = random.whole(1, WIDTH - 5), width = random.whole(2, 3);
    canvas.rect(x, GROUND - 1, width, 1, random.pick(['#8f8b80', '#6d695f']));
    if (width > 2 && random.chance(0.5)) canvas.set(x + 1, GROUND - 2, '#b3aea0');
  }
}

function mud(canvas, random) {
  layers(canvas, random, [
    {to: 0, base: '#5a4634', specks: [['#4a392b', 0.2]]},
    {to: 3, base: '#4a392b', specks: [['#5a4634', 0.12]]},
    {to: 13, base: '#40342c', specks: [['#4b4f55', 0.1], ['#4a392b', 0.1]]},
    {to: 25, base: '#4b4f55', specks: [['#5a5f66', 0.1], ['#40342c', 0.08]]},
    {to: BELOW - 1, base: '#34363b', specks: [['#4b4f55', 0.08]]},
  ]);
  // Wet shine and puddles on the surface.
  for (let index = 0; index < 5; index++) canvas.rect(random.whole(1, WIDTH - 5), GROUND, random.whole(2, 4), 1, '#8b7a66');
  for (let index = 0; index < 2; index++) {
    const x = random.whole(3, WIDTH - 12), width = random.whole(5, 9);
    canvas.rect(x, GROUND, width, 1, '#5f7884').rect(x + 1, GROUND + 1, width - 2, 1, '#5f7884');
    canvas.rect(x + 1, GROUND, random.whole(1, 2), 1, '#86a0aa');
  }
  for (let index = 0; index < 5; index++) {
    const x = random.whole(1, WIDTH - 4);
    canvas.rect(x, GROUND - 1, random.whole(2, 3), 1, random.pick(['#5a4634', '#4a392b']));
  }
  for (let index = 0; index < 4; index++) {
    const x = random.whole(2, WIDTH - 4), tall = random.whole(3, 5);
    stalk(canvas, x, tall, '#6d7c3c', '#5a4028');
    if (random.chance(0.6)) stalk(canvas, x + 1, tall - 2, '#6d7c3c');
  }
  lumps(canvas, random, 2, 10, 24, '#5a5f66', '#34363b');
}

function ash(canvas, random) {
  layers(canvas, random, [
    {to: 0, base: '#55505a', specks: [['#6a6570', 0.22], ['#3a3638', 0.2]]},
    {to: 1, base: '#3a3638', specks: [['#55505a', 0.15]]},
    {to: 12, base: '#2f2b2e', specks: [['#3a3638', 0.1], ['#262224', 0.1]]},
    {to: BELOW - 1, base: '#262224', specks: [['#2f2b2e', 0.08], ['#1c191c', 0.08]]},
  ]);
  for (let index = 0; index < 5; index++) {
    const x = random.whole(3, WIDTH - 4), length = random.whole(4, 11);
    strand(canvas, random, x, 0, length, '#1c191c', 1, 0.6);
    if (random.chance(0.6)) canvas.set(x, GROUND + random.whole(1, Math.max(1, length - 2)), random.pick(['#7b46a8', '#7b46a8', '#a56bd0']));
  }
  // Bones in the burnt earth.
  for (let index = 0; index < 3; index++) {
    const x = random.whole(2, WIDTH - 7), depth = random.whole(4, 22);
    canvas.rect(x, GROUND + depth, random.whole(3, 4), 1, '#cfc6b0');
    if (random.chance(0.5)) canvas.set(x, GROUND + depth - 1, '#cfc6b0');
  }
  for (let index = 0; index < 5; index++) stalk(canvas, random.whole(1, WIDTH - 2), random.whole(1, 3), '#6b5f4a');
  for (let index = 0; index < 4; index++) {
    const x = random.whole(1, WIDTH - 5);
    canvas.rect(x, GROUND - 1, random.whole(2, 4), 1, random.pick(['#55505a', '#3a3638']));
  }
  if (random.chance(0.6)) {
    const x = random.whole(4, WIDTH - 8);
    canvas.rect(x, GROUND - 1, 3, 1, '#cfc6b0').set(x + 3, GROUND - 2, '#cfc6b0');
  }
}

function stone(canvas, random) {
  layers(canvas, random, [
    {to: 7, base: '#77777c', specks: [['#5c5c62', 0.06]]},
    {to: 19, base: '#5f5f66', specks: [['#48484e', 0.08]]},
    {to: BELOW - 1, base: '#48484e', specks: [['#333338', 0.1]]},
  ]);
  // Two courses of slabs; the lower one is set off by half a slab.
  for (const [top, height, shift, face, shade] of [[0, 8, 0, '#77777c', '#5c5c62'], [8, 12, 8, '#5f5f66', '#48484e']]) {
    canvas.rect(0, GROUND + top, WIDTH, height, face);
    canvas.rect(0, GROUND + top + height - 1, WIDTH, 1, '#3c3c42');
    canvas.rect(0, GROUND + top + height - 2, WIDTH, 1, shade);
    for (let x = shift; x < WIDTH; x += 16) canvas.rect(x, GROUND + top, 1, height, '#3c3c42');
    for (let index = 0; index < 10; index++) {
      canvas.set(random.whole(1, WIDTH - 2), GROUND + top + random.whole(2, height - 3), shade);
    }
  }
  canvas.rect(0, GROUND, WIDTH, 1, '#9a9aa0');
  for (let x = 0; x < WIDTH; x += 16) canvas.set(x, GROUND, '#5c5c62');
  for (let index = 0; index < 4; index++) strand(canvas, random, random.whole(3, WIDTH - 4), 20, random.whole(3, 7), '#333338');
  for (let index = 0; index < 3; index++) canvas.set(random.whole(1, WIDTH - 2), GROUND - 1, random.pick(['#77777c', '#5c5c62']));
}

// The kinds in the order of the sheet. `step` is the surface name of the step sounds.
const KINDS = [
  {id: 'yard', step: 'ground', seed: 11, draw: yard},
  {id: 'grass', step: 'grass', seed: 23, draw: grass},
  {id: 'forest', step: 'leaves', seed: 37, draw: forest},
  {id: 'gravel', step: 'gravel', seed: 41, draw: gravel},
  {id: 'mud', step: 'mud', seed: 53, draw: mud},
  {id: 'ash', step: 'ash', seed: 67, draw: ash},
  {id: 'stone', step: 'stone', seed: 79, draw: stone},
];

function tile(kind, variant) {
  const canvas = new Canvas(WIDTH, HEIGHT);
  kind.draw(canvas, numbers(kind.seed * 1000 + variant));
  sink(canvas);
  return canvas;
}

// The picture where one kind goes over into the next: half as wide as a tile. Each pixel comes from the left or the
// right kind; the border between them is ragged, and deeper rows mix further.
function joint(left, right, seed) {
  const width = WIDTH / 2, canvas = new Canvas(width, HEIGHT), random = numbers(seed);
  for (let y = 0; y < HEIGHT; y++) {
    const reach = y < GROUND ? 0 : y < GROUND + 2 ? 3 : 7;
    for (let x = 0; x < width; x++) {
      const fromRight = x + random.whole(-reach, reach) >= width / 2;
      canvas.set(x, y, fromRight ? right.get(x + width, y) : left.get(x, y));
    }
  }
  return canvas;
}

module.exports = {ABOVE, BELOW, DEEP, HEIGHT, KINDS, PALETTE, VARIANTS, WIDTH, joint, tile};
