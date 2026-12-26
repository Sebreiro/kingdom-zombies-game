#!/usr/bin/env node
'use strict';

// Generates the pictures of the camp buildings (barracks, sawmill, workshop): one sheet with every level in every
// state, the site markers and the working frames of the sawmill, its import file, and the pack that names every part.
// Every shape is a whole-pixel rectangle at 16 sheet pixels per world unit, so the buildings are drawn with the same
// pixel size as the main building beside them. The same tool always gives the same bytes.
//
//   node generate.cjs --write              write the generated files into the game
//   node generate.cjs --check              fail if a generated file differs from the tool's output
//   node generate.cjs --out <folder>       write the files below another folder (tests)
//   node generate.cjs --preview <folder>   write the pages for looking at the pictures (not game files)

const crypto = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');
const {importText} = require('../character-rig/generate.cjs');
const {encode} = require('./lib/canvas.cjs');
const {build} = require('./lib/buildings.cjs');
const {PALETTE} = require('./lib/pieces.cjs');

const GAME = path.resolve(__dirname, '..', '..', 'game');
const PIXELS_PER_UNIT = 16;
const PACK_ID = 'camp-buildings';
const SHEET = 'assets/buildings/camp-buildings.svg';
const IMPORT = SHEET + '.import';
const PACK = 'content/packs/camp-buildings.json';
const SHEET_WIDTH = 512;
const GAP = 2;

// Places the parts in rows from the left top corner, with the gap between parts and at the sheet edge.
function arrange(parts) {
  let x = GAP, y = GAP, tall = 0;
  const placed = parts.map((part) => {
    if (x + part.canvas.width + GAP > SHEET_WIDTH) {
      x = GAP;
      y += tall + GAP;
      tall = 0;
    }
    const row = {...part, x, y};
    x += part.canvas.width + GAP;
    tall = Math.max(tall, part.canvas.height);
    return row;
  });
  return {placed, width: SHEET_WIDTH, height: y + tall + GAP};
}

function sheetText({placed, width, height}) {
  return [
    '<svg xmlns="http://www.w3.org/2000/svg" width="' + width + '" height="' + height + '" viewBox="0 0 ' + width + ' '
      + height + '" shape-rendering="crispEdges">',
    ...placed.flatMap((part) => encode(part.canvas, PALETTE, part.x, part.y)),
    '</svg>', '',
  ].join('\n');
}

function packText({tiers, markers}, {placed, width, height}, sheet) {
  return JSON.stringify({
    schemaVersion: 1,
    id: PACK_ID,
    version: 1,
    kind: 'vector-camp-buildings',
    generator: 'src/godot-game/tools/building-art/generate.cjs',
    pixelsPerUnit: PIXELS_PER_UNIT,
    atlas: {
      path: SHEET, width, height, sha256: crypto.createHash('sha256').update(sheet, 'utf8').digest('hex'),
    },
    tiers,
    markers,
    parts: placed.map((part) => ({
      key: part.key, atlasRect: [part.x, part.y, part.canvas.width, part.canvas.height], anchor: part.anchor,
    })),
  }, null, 2) + '\n';
}

// The generated files by their path below the game folder.
function outputs() {
  const built = build(), layout = arrange(built.parts), sheet = sheetText(layout);
  return new Map([
    [SHEET, sheet], [IMPORT, importText('res://' + SHEET)], [PACK, packText(built, layout, sheet)],
  ]);
}

function folderAfter(argv, flag) {
  const place = argv.indexOf(flag);
  return place >= 0 && argv[place + 1] ? path.resolve(argv[place + 1]) : null;
}

function main(argv) {
  const preview = folderAfter(argv, '--preview'), out = folderAfter(argv, '--out');
  if (preview) {
    const pages = require('./lib/preview.cjs').pages(build(), GAME);
    fs.mkdirSync(preview, {recursive: true});
    for (const [name, text] of pages) fs.writeFileSync(path.join(preview, name), text);
    process.stdout.write('building art: wrote ' + pages.size + ' preview pages in ' + preview + '\n');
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
      process.stderr.write('BUILDING_ART_STALE ' + stale.join(' ') + '\n');
      return 1;
    }
    process.stdout.write('building art: ' + files.length + ' files current\n');
    return 0;
  }
  for (const [name, text] of files) {
    fs.mkdirSync(path.dirname(path.join(folder, name)), {recursive: true});
    fs.writeFileSync(path.join(folder, name), text);
  }
  process.stdout.write('building art: wrote ' + files.length + ' files in ' + folder + '\n');
  return 0;
}

if (require.main === module) process.exitCode = main(process.argv.slice(2));

module.exports = {GAME, GAP, IMPORT, PACK, PACK_ID, PIXELS_PER_UNIT, SHEET, outputs};
