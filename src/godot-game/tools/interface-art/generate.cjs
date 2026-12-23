#!/usr/bin/env node
'use strict';

// Generates the sheet with the rust and blood shapes of the "Last camp" interface style, and its import file. Plain
// shapes and gradients only: the shapes come from a small number generator with a fixed seed, so the same tool always
// gives the same bytes.
//
//   node generate.cjs --write            write the generated files into the game
//   node generate.cjs --check            fail if a generated file differs from the tool's output
//   node generate.cjs --out <folder>     use another folder in place of the game folder (previews, tests)

const fs = require('node:fs');
const path = require('node:path');
const {importText} = require('../character-rig/generate.cjs');

const GAME = path.resolve(__dirname, '..', '..', 'game');
const RESOURCE_DIR = 'assets/ui/camp';
const NAME = 'last-camp.svg';
const SHEET = [1024, 640];

// The regions [x, y, width, height]. StylePainter reads the same rectangles from the sheet.
const REGIONS = {
  rust: [0, 0, 640, 640],
  'blood-a': [656, 0, 176, 176],
  'blood-b': [848, 0, 176, 144],
  smear: [656, 192, 352, 96],
};

const RUST = ['#5a2f17', '#7a3f1c', '#2a1a10'];
const BLOOD = ['#5c120c', '#7a1a10'];
const BLOOD_OPACITY = 0.75;

// A number generator (mulberry32) with a fixed seed: every region has its own, so a change of one keeps the others.
function numbers(seed) {
  let state = seed;
  const next = () => {
    state = (state + 0x6d2b79f5) | 0;
    let mixed = Math.imul(state ^ (state >>> 15), 1 | state);
    mixed = (mixed + Math.imul(mixed ^ (mixed >>> 7), 61 | mixed)) ^ mixed;
    return ((mixed ^ (mixed >>> 14)) >>> 0) / 4294967296;
  };
  return {
    next, between: (low, high) => low + (high - low) * next(),
    pick: (list) => list[Math.floor(next() * list.length)],
  };
}

const round = (number) => String(Math.round(number * 10) / 10);
const clamp = (number, low, high) => Math.min(Math.max(number, low), high);

function stops(color, rows) {
  return rows.map(([offset, opacity]) => '<stop offset="' + offset + '" stop-color="' + color + '" stop-opacity="'
    + (Math.round(opacity * 1000) / 1000) + '"/>').join('');
}

// Where a rust patch sits: one in four at a corner, one in four along the lower edge, the rest anywhere.
function patchPlace(random, index, width, height) {
  if (index % 4 === 0) {
    const [right, bottom] = [index % 8 === 0, index % 16 < 8];
    return [right ? width - random.between(0, 90) : random.between(0, 90),
      bottom ? height - random.between(0, 90) : random.between(0, 90)];
  }
  const x = random.between(0, width);
  return [x, index % 2 === 0 ? height - random.between(0, 150) : random.between(0, height)];
}

// One soft ellipse. Its gradient fades to nothing at the edge of the ellipse, so the part of its box inside the region
// paints the same as the ellipse itself, cut off at the region border.
function patch(random, index, id, [x, y, width, height]) {
  const [left, top] = patchPlace(random, index, width, height);
  const [across, down] = [random.between(50, 170), random.between(10, 34)];
  const color = RUST[index % 5 % RUST.length], opacity = 0.05 + 0.3 * Math.cbrt(random.next());
  const [from, until] = [clamp(left - across, 0, width), clamp(left + across, 0, width)];
  const [over, under] = [clamp(top - down, 0, height), clamp(top + down, 0, height)];
  return {
    definition: '<radialGradient id="' + id + '" gradientUnits="userSpaceOnUse" cx="0" cy="0" r="1" gradientTransform="'
      + 'translate(' + round(x + left) + ' ' + round(y + top) + ') scale(' + round(across) + ' ' + round(down) + ')">'
      + stops(color, [[0, opacity], [0.45, opacity * 0.7], [0.8, opacity * 0.2], [1, 0]]) + '</radialGradient>',
    shape: '<rect x="' + round(x + from) + '" y="' + round(y + over) + '" width="' + round(until - from) + '" height="'
      + round(under - over) + '" fill="url(#' + id + ')"/>',
  };
}

// A thin run of rust water: strongest at its top end, gone at the lower end.
function streak(random, index, [x, y, width, height]) {
  const long = random.between(70, 260);
  const left = random.between(8, width - 8), top = random.between(0, height - long);
  return '<rect x="' + round(x + left) + '" y="' + round(y + top) + '" width="' + round(random.between(1.5, 4))
    + '" height="' + round(long) + '" fill="url(#streak-' + (index % RUST.length) + ')" opacity="'
    + round(random.between(0.3, 0.9)) + '"/>';
}

function rust(region) {
  const random = numbers(0x1a57ca3);
  const patches = Array.from({length: 60}, (_, index) => patch(random, index, 'patch-' + index, region));
  const streaks = Array.from({length: 20}, (_, index) => streak(random, index, region));
  return {
    definitions: [...patches.map((row) => row.definition), ...RUST.map((color, index) =>
      '<linearGradient id="streak-' + index + '" x1="0" y1="0" x2="0" y2="1">'
      + stops(color, [[0, 0.35], [0.3, 0.2], [1, 0]]) + '</linearGradient>')],
    shapes: [...patches.map((row) => row.shape), ...streaks],
  };
}

// A closed outline through the middles of its corner points, with the corners as curve controls. The curve stays
// inside the box of the points.
function outline(points) {
  const text = ([x, y]) => round(x) + ' ' + round(y);
  const middle = (first, second) => [(first[0] + second[0]) / 2, (first[1] + second[1]) / 2];
  const start = middle(points.at(-1), points[0]);
  return 'M' + text(start) + points.map((point, index) =>
    'Q' + text(point) + ' ' + text(middle(point, points[(index + 1) % points.length]))).join('') + 'Z';
}

// An uneven blot around a middle point. Each lobe [angle, length, breadth] pushes the edge out, and a small jitter
// makes the edge rough.
function blot(random, [left, top], [across, down], lobes, points, inside) {
  return outline(Array.from({length: points}, (_, index) => {
    const angle = Math.PI * 2 * index / points;
    const pushed = lobes.reduce((sum, [towards, length, breadth]) => {
      const turn = Math.atan2(Math.sin(angle - towards), Math.cos(angle - towards)) / breadth;
      return sum + length * Math.exp(-turn * turn);
    }, 0.42) * random.between(0.91, 1.09);
    return inside([left + Math.cos(angle) * across * pushed, top + Math.sin(angle) * down * pushed]);
  }));
}

// One splash: a rough blot with the given number of lobes, a slightly brighter heart, and a few drops thrown off it.
function splash(seed, lobes, [x, y, width, height]) {
  const random = numbers(seed);
  const inside = ([left, top]) => [clamp(left, x + 1, x + width - 1), clamp(top, y + 1, y + height - 1)];
  const middle = [x + width * 0.52, y + height * 0.5];
  const arms = Array.from({length: lobes}, (_, index) => [
    Math.PI * 2 * (index + random.between(-0.35, 0.35)) / lobes, random.between(0.08, 0.5),
    random.between(0.14, 0.42)]);
  const drops = Array.from({length: 6}, (_, index) => {
    const angle = Math.PI * 2 * (index + random.between(0, 0.8)) / 6, away = random.between(0.72, 0.9);
    const size = index < 2 ? random.between(9, 13) : random.between(2, 5);
    const place = [clamp(x + width / 2 + Math.cos(angle) * width / 2 * away, x + 14, x + width - 14),
      clamp(y + height / 2 + Math.sin(angle) * height / 2 * away, y + 14, y + height - 14)];
    if (index >= 2) {
      return '<ellipse cx="' + round(place[0]) + '" cy="' + round(place[1]) + '" rx="' + round(size) + '" ry="'
        + round(size * random.between(0.6, 1)) + '" fill="' + BLOOD[0] + '"/>';
    }
    const spikes = [[random.between(0, 3), 0.7, 0.4], [random.between(3, 6), 0.5, 0.5]];
    return '<path d="' + blot(random, place, [size, size], spikes, 14, inside) + '" fill="' + BLOOD[0] + '"/>';
  });
  const heart = arms.map(([towards, length, breadth]) => [towards, length * 0.7, breadth]);
  return [
    '<path d="' + blot(random, middle, [width * 0.5, height * 0.5], arms, 90, inside) + '" fill="' + BLOOD[0] + '"/>',
    '<path d="' + blot(random, middle, [width * 0.36, height * 0.36], heart, 60, inside) + '" fill="' + BLOOD[1]
      + '" opacity="0.45"/>',
    ...drops,
  ];
}

// A dry wipe from left to right: parallel strokes that thin out and end at different places.
function smear([x, y, width, height]) {
  const random = numbers(0x5ea7);
  const strokes = 13, gap = (height - 12) / strokes;
  return Array.from({length: strokes}, (_, index) => {
    const row = y + 6 + gap * (index + 0.5), thick = gap * random.between(0.3, 0.62);
    const edge = Math.abs(index - (strokes - 1) / 2) / strokes;
    const from = x + 4 + edge * 60 + random.between(0, 26), until = x + width - 4 - edge * 120 - random.between(0, 150);
    const third = (until - from) / 3, drift = random.between(-2, 2);
    const point = (left, top) => round(left) + ' ' + round(clamp(top, y + 1, y + height - 1));
    return '<path d="M' + point(from, row) + 'C' + point(from + 6, row - thick) + ' '
      + point(from + third, row - thick) + ' ' + point(until, row + drift) + 'C'
      + point(from + third, row + thick) + ' ' + point(from + 6, row + thick) + ' ' + point(from, row)
      + 'Z" fill="' + random.pick(BLOOD) + '" opacity="' + round(random.between(0.5, 1)) + '"/>';
  });
}

function sheet() {
  const [width, height] = SHEET;
  const patina = rust(REGIONS.rust);
  const group = (name, opacity, shapes) =>
    ['<g id="' + name + '"' + (opacity < 1 ? ' opacity="' + opacity + '"' : '') + '>', ...shapes, '</g>'];
  return [
    '<svg xmlns="http://www.w3.org/2000/svg" width="' + width + '" height="' + height + '" viewBox="0 0 ' + width + ' '
      + height + '">',
    '<defs>', ...patina.definitions, '</defs>',
    ...group('rust', 1, patina.shapes),
    ...group('blood-a', BLOOD_OPACITY, splash(0xb100d, 8, REGIONS['blood-a'])),
    ...group('blood-b', BLOOD_OPACITY, splash(0xb100e, 7, REGIONS['blood-b'])),
    ...group('smear', BLOOD_OPACITY, smear(REGIONS.smear)),
    '</svg>', '',
  ].join('\n');
}

// The generated files by name.
function outputs() {
  return new Map([[NAME, sheet()], [NAME + '.import', importText('res://' + RESOURCE_DIR + '/' + NAME)]]);
}

function main(argv) {
  const place = argv.indexOf('--out');
  if ((place < 0 && !argv.includes('--write') && !argv.includes('--check')) || (place >= 0 && !argv[place + 1])) {
    process.stderr.write('usage: node generate.cjs --write | --check | --out <folder>\n');
    return 2;
  }
  const folder = place < 0 ? path.join(GAME, RESOURCE_DIR) : path.resolve(argv[place + 1]);
  const files = [...outputs()];
  if (argv.includes('--check')) {
    const stale = files.filter(([name, text]) => {
      const target = path.join(folder, name);
      return !fs.existsSync(target) || fs.readFileSync(target, 'utf8') !== text;
    }).map(([name]) => name);
    if (stale.length > 0) {
      process.stderr.write('INTERFACE_ART_STALE ' + stale.join(' ') + '\n');
      return 1;
    }
    process.stdout.write('interface art: ' + files.length + ' files current\n');
    return 0;
  }
  fs.mkdirSync(folder, {recursive: true});
  for (const [name, text] of files) fs.writeFileSync(path.join(folder, name), text);
  process.stdout.write('interface art: wrote ' + files.length + ' files in ' + folder + '\n');
  return 0;
}

if (require.main === module) process.exitCode = main(process.argv.slice(2));

module.exports = {REGIONS, RESOURCE_DIR, SHEET, outputs};
