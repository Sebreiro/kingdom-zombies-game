#!/usr/bin/env node
'use strict';

// Generates the character rigs: one SVG sheet and one rig scene per humanoid body, the flying and the stuck arrow, the
// inventory icons of the items, and the content documents that deliver them (body packs, item fits, clip library, bow,
// and the item pack of the items that have no pixel atlas).
//
//   node generate.cjs --write            write the generated files into the game
//   node generate.cjs --check            fail if a generated file differs from the tool's output
//   node generate.cjs --out <folder>     write only the rig scenes and sheets into another folder (previews)

const crypto = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');
const {BODIES} = require('./lib/bodies.cjs');
const {arrow, build, TEXTURE_SCALE} = require('./lib/build.cjs');
const {documents} = require('./lib/documents.cjs');
const {iconSheet} = require('./lib/icons.cjs');

const GAME = path.resolve(__dirname, '..', '..', 'game');
const RESOURCE_DIR = 'assets/characters/rig';

const UID_CHARACTERS = 'abcdefghijklmnopqrstuvwxy012345678';

function uid(name) {
  const digest = crypto.createHash('sha256').update('kz-rig:' + name).digest();
  let text = '';
  for (let index = 0; index < 12; index++) text += UID_CHARACTERS[digest[index] % UID_CHARACTERS.length];
  return 'uid://c' + text;
}

function importText(resourcePath) {
  const hash = crypto.createHash('md5').update(resourcePath).digest('hex');
  const imported = 'res://.godot/imported/' + path.posix.basename(resourcePath) + '-' + hash + '.ctex';
  return [
    '[remap]', '', 'importer="texture"', 'type="CompressedTexture2D"', 'uid="' + uid(resourcePath) + '"',
    'path="' + imported + '"', 'metadata={', '"vram_texture": false', '}', '', '[deps]', '',
    'source_file="' + resourcePath + '"', 'dest_files=["' + imported + '"]', '', '[params]', '',
    'compress/mode=0', 'compress/high_quality=false', 'compress/lossy_quality=0.7', 'compress/uastc_level=0',
    'compress/rdo_quality_loss=0.0', 'compress/hdr_compression=1', 'compress/normal_map=0',
    'compress/channel_pack=0', 'mipmaps/generate=true', 'mipmaps/limit=-1', 'roughness/mode=0',
    'roughness/src_normal=""', 'process/channel_remap/red=0', 'process/channel_remap/green=1',
    'process/channel_remap/blue=2', 'process/channel_remap/alpha=3', 'process/fix_alpha_border=true',
    'process/premult_alpha=false', 'process/normal_map_invert_y=false', 'process/hdr_as_srgb=false',
    'process/hdr_clamp_exposure=false', 'process/size_limit=0', 'detect_3d/compress_to=1',
    'svg/scale=' + TEXTURE_SCALE.toFixed(1), 'editor/scale_with_editor_scale=false',
    'editor/convert_colors_with_editor_theme=false', '',
  ].join('\n');
}

// The rig files by name, and the content documents by game-relative path.
function outputs(resourceDir, game = GAME) {
  const files = new Map();
  const built = [];
  for (const spec of BODIES) {
    const body = build(spec, {resourceDir: 'res://' + resourceDir});
    built.push({spec, body});
    files.set(spec.file + '.svg', body.svg);
    files.set(spec.file + '.svg.import', importText('res://' + resourceDir + '/' + spec.file + '.svg'));
    files.set(spec.file + '.tscn', body.scene);
  }
  for (const [name, stuck] of [['arrow.svg', false], ['arrow-stuck.svg', true]]) {
    files.set(name, arrow(stuck));
    files.set(name + '.import', importText('res://' + resourceDir + '/' + name));
  }
  const items = JSON.parse(fs.readFileSync(path.join(game, 'content/config/items.json'), 'utf8')).definitions;
  const sheet = iconSheet(items);
  files.set('icons.svg', sheet.svg);
  files.set('icons.svg.import', importText('res://' + resourceDir + '/icons.svg'));
  return {files, documents: documents(built, sheet, resourceDir, game)};
}

function main(argv) {
  const out = argv.includes('--out') ? path.resolve(argv[argv.indexOf('--out') + 1]) : path.join(GAME, RESOURCE_DIR);
  const preview = argv.includes('--out');
  const built = outputs(RESOURCE_DIR);
  const files = new Map([...built.files].map(([name, text]) => [path.join(out, name), text]));
  if (!preview) for (const [name, text] of built.documents) files.set(path.join(GAME, name), text);
  if (argv.includes('--check')) {
    const stale = [...files].filter(([target, text]) => {
      return !fs.existsSync(target) || fs.readFileSync(target, 'utf8') !== text;
    }).map(([target]) => path.relative(GAME, target).split(path.sep).join('/'));
    if (stale.length > 0) {
      process.stderr.write('RIG_GENERATED_STALE ' + stale.join(' ') + '\n');
      return 1;
    }
    process.stdout.write('character rigs: ' + files.size + ' files current\n');
    return 0;
  }
  if (!argv.includes('--write') && !preview) {
    process.stderr.write('usage: node generate.cjs --write | --check | --out <folder>\n');
    return 2;
  }
  fs.mkdirSync(out, {recursive: true});
  for (const [target, text] of files) fs.writeFileSync(target, text);
  process.stdout.write('character rigs: wrote ' + files.size + ' files (rigs in ' + out + ')\n');
  return 0;
}

if (require.main === module) process.exitCode = main(process.argv.slice(2));

module.exports = {RESOURCE_DIR, importText, outputs};
