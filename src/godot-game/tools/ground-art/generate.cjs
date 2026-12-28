#!/usr/bin/env node
'use strict';

// Generates the pictures of the ground: one sheet with every kind of ground in a few variants and the pictures where
// two kinds meet, its import file, and the content document that names every picture and says which kind lies where
// on the map. Every shape is a whole-pixel rectangle at 8 sheet pixels per world unit, the scale of the trees and
// rocks. The same tool always gives the same bytes.
//
//   node generate.cjs --write              write the generated files into the game
//   node generate.cjs --check              fail if a generated file differs from the tool's output
//   node generate.cjs --out <folder>       write the files below another folder (tests)
//   node generate.cjs --preview <folder>   write PNG pictures for looking at the ground (not game files)

const crypto = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const {importText} = require('../character-rig/generate.cjs');
const {Canvas, encode} = require('../building-art/lib/canvas.cjs');
const {ABOVE, BELOW, DEEP, HEIGHT, KINDS, PALETTE, VARIANTS, WIDTH, joint, tile} = require('./lib/kinds.cjs');
const {EDGES, stretches} = require('./lib/map.cjs');

const GAME = path.resolve(__dirname, '..', '..', 'game');
const PIXELS_PER_UNIT = 8;
const SHEET = 'assets/world/ground.svg';
const IMPORT = SHEET + '.import';
const DOCUMENT = 'content/world/ground.json';
const SHEET_WIDTH = 512;
const GAP = 2;

// Every picture of the sheet: the tiles of each kind, then one joint for each pair of kinds that meet on the map.
function build() {
  const rows = stretches();
  const tiles = new Map(KINDS.map((kind) => [kind.id, Array.from({length: VARIANTS}, (unused, variant) => tile(kind, variant))]));
  const parts = KINDS.flatMap((kind) => tiles.get(kind.id).map((canvas, variant) => ({key: kind.id + '-' + variant, canvas})));
  const joints = [];
  for (let index = 1; index < rows.length; index++) {
    const [left, right] = [rows[index - 1].kind, rows[index].kind];
    if (joints.some((made) => made.left === left && made.right === right)) continue;
    const key = left + '-to-' + right;
    joints.push({left, right, key});
    parts.push({key, canvas: joint(tiles.get(left)[0], tiles.get(right)[1], 9000 + joints.length)});
  }
  return {rows, parts, joints};
}

// Places the parts in rows from the left top corner, with the gap between parts and at the sheet edge.
function arrange(parts) {
  let x = GAP, y = GAP;
  const placed = parts.map((part) => {
    if (x + part.canvas.width + GAP > SHEET_WIDTH) {
      x = GAP;
      y += HEIGHT + GAP;
    }
    const row = {...part, x, y};
    x += part.canvas.width + GAP;
    return row;
  });
  return {placed, width: SHEET_WIDTH, height: y + HEIGHT + GAP};
}

function sheetText({placed, width, height}) {
  return [
    '<svg xmlns="http://www.w3.org/2000/svg" width="' + width + '" height="' + height + '" viewBox="0 0 ' + width + ' '
      + height + '" shape-rendering="crispEdges">',
    ...placed.flatMap((part) => encode(part.canvas, PALETTE, part.x, part.y)),
    '</svg>', '',
  ].join('\n');
}

function documentText({rows, joints}, {placed, width, height}, sheet) {
  const rect = (key) => {
    const part = placed.find((row) => row.key === key);
    return [part.x, part.y, part.canvas.width, part.canvas.height];
  };
  return JSON.stringify({
    schemaVersion: 1,
    id: 'world-ground',
    version: 1,
    kind: 'vector-ground',
    generator: 'src/godot-game/tools/ground-art/generate.cjs',
    pixelsPerUnit: PIXELS_PER_UNIT,
    atlas: {
      path: SHEET, width, height, sha256: crypto.createHash('sha256').update(sheet, 'utf8').digest('hex'),
    },
    tile: {width: WIDTH, above: ABOVE, below: BELOW, joint: WIDTH / 2},
    deep: DEEP,
    edges: EDGES,
    kinds: KINDS.map((kind) => ({
      id: kind.id, step: kind.step,
      tiles: Array.from({length: VARIANTS}, (unused, variant) => rect(kind.id + '-' + variant)),
    })),
    joints: joints.map(({left, right, key}) => ({left, right, atlasRect: rect(key)})),
    stretches: rows,
  }, null, 2) + '\n';
}

// The generated files by their path below the game folder.
function outputs() {
  const built = build(), layout = arrange(built.parts), sheet = sheetText(layout);
  return new Map([
    [SHEET, sheet], [IMPORT, importText('res://' + SHEET)], [DOCUMENT, documentText(built, layout, sheet)],
  ]);
}

// A PNG of a canvas, enlarged, on the colour of the day sky. Only for looking at; no game file is a PNG of this tool.
function png(canvas, scale) {
  const width = canvas.width * scale, height = canvas.height * scale;
  const raw = Buffer.alloc((width * 3 + 1) * height);
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      const colour = canvas.get(Math.floor(x / scale), Math.floor(y / scale)) || '#8fa6ad';
      const at = y * (width * 3 + 1) + 1 + x * 3;
      raw[at] = parseInt(colour.slice(1, 3), 16);
      raw[at + 1] = parseInt(colour.slice(3, 5), 16);
      raw[at + 2] = parseInt(colour.slice(5, 7), 16);
    }
  }
  const chunk = (type, data) => {
    const body = Buffer.concat([Buffer.from(type, 'ascii'), data]), size = Buffer.alloc(4), sum = Buffer.alloc(4);
    size.writeUInt32BE(data.length);
    sum.writeUInt32BE(zlib.crc32(body) >>> 0);
    return Buffer.concat([size, body, sum]);
  };
  const header = Buffer.alloc(13);
  header.writeUInt32BE(width, 0);
  header.writeUInt32BE(height, 4);
  header.set([8, 2, 0, 0, 0], 8);
  return Buffer.concat([
    Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', header), chunk('IDAT', zlib.deflateSync(raw)),
    chunk('IEND', Buffer.alloc(0)),
  ]);
}

// The ground of a part of the map as the game lays it out: tiles from the start of each stretch, joints over the borders.
function strip(built, from, to) {
  const canvas = new Canvas((to - from) * PIXELS_PER_UNIT, HEIGHT);
  const part = (key) => built.parts.find((row) => row.key === key).canvas;
  const half = WIDTH / 4;
  for (const row of built.rows) {
    for (let x = row.from * PIXELS_PER_UNIT, index = 0; x < row.to * PIXELS_PER_UNIT; x += WIDTH, index++) {
      const source = part(row.kind + '-' + variantAt(row.from, index));
      const width = Math.min(WIDTH, row.to * PIXELS_PER_UNIT - x);
      canvas.copy(source.crop(0, 0, width, HEIGHT), x - from * PIXELS_PER_UNIT, 0, true);
    }
  }
  for (let index = 1; index < built.rows.length; index++) {
    const key = built.rows[index - 1].kind + '-to-' + built.rows[index].kind;
    canvas.copy(part(key), built.rows[index].from * PIXELS_PER_UNIT - half - from * PIXELS_PER_UNIT, 0, true);
  }
  return canvas;
}

// Which variant the tile with a number takes in the stretch that starts at a unit. The game uses the same rule.
function variantAt(start, index) {
  return (((start * 7 + index * 5 + ((index * index) >> 1)) % VARIANTS) + VARIANTS) % VARIANTS;
}

function folderAfter(argv, flag) {
  const place = argv.indexOf(flag);
  return place >= 0 && argv[place + 1] ? path.resolve(argv[place + 1]) : null;
}

function main(argv) {
  const preview = folderAfter(argv, '--preview'), out = folderAfter(argv, '--out');
  if (preview) {
    const built = build();
    fs.mkdirSync(preview, {recursive: true});
    const kinds = new Canvas(WIDTH * VARIANTS, (HEIGHT + 2) * KINDS.length);
    KINDS.forEach((kind, row) => {
      for (let variant = 0; variant < VARIANTS; variant++) {
        kinds.copy(built.parts.find((part) => part.key === kind.id + '-' + variant).canvas, variant * WIDTH, row * (HEIGHT + 2), true);
      }
    });
    fs.writeFileSync(path.join(preview, 'kinds.png'), png(kinds, 5));
    for (let from = EDGES[0]; from < EDGES[1]; from += 80) {
      fs.writeFileSync(path.join(preview, 'map-' + String(from + 320).padStart(3, '0') + '.png'), png(strip(built, from, from + 80), 2));
    }
    process.stdout.write('ground art: wrote the preview pictures in ' + preview + '\n');
    return 0;
  }
  if (!out && !argv.includes('--write') && !argv.includes('--check')) {
    process.stderr.write('usage: node generate.cjs --write | --check | --out <folder> | --preview <folder>\n');
    return 2;
  }
  const folder = out || GAME, files = [...outputs()];
  if (argv.includes('--check')) {
    const stale = files.filter(([name, text]) => {
      const target = path.join(folder, name);
      return !fs.existsSync(target) || fs.readFileSync(target, 'utf8') !== text;
    }).map(([name]) => name);
    if (stale.length > 0) {
      process.stderr.write('GROUND_ART_STALE ' + stale.join(' ') + '\n');
      return 1;
    }
    process.stdout.write('ground art: ' + files.length + ' files current\n');
    return 0;
  }
  for (const [name, text] of files) {
    fs.mkdirSync(path.dirname(path.join(folder, name)), {recursive: true});
    fs.writeFileSync(path.join(folder, name), text);
  }
  process.stdout.write('ground art: wrote ' + files.length + ' files in ' + folder + '\n');
  return 0;
}

if (require.main === module) process.exitCode = main(process.argv.slice(2));

module.exports = {DOCUMENT, GAME, GAP, IMPORT, PIXELS_PER_UNIT, SHEET, build, outputs, variantAt};
