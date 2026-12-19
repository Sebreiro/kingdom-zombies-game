#!/usr/bin/env node
'use strict';

// Generates the character rigs: one SVG sheet and one rig scene per humanoid body, and the flying arrow.
//
//   node generate.cjs --write            write the generated files into the game
//   node generate.cjs --check            fail if a generated file differs from the tool's output
//   node generate.cjs --out <folder>     write into another folder (previews)

const crypto = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');
const {BODIES} = require('./lib/bodies.cjs');
const {arrow, build, TEXTURE_SCALE} = require('./lib/build.cjs');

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

function outputs(resourceDir) {
  const files = new Map();
  for (const spec of BODIES) {
    const body = build(spec, {resourceDir: 'res://' + resourceDir});
    files.set(spec.file + '.svg', body.svg);
    files.set(spec.file + '.svg.import', importText('res://' + resourceDir + '/' + spec.file + '.svg'));
    files.set(spec.file + '.tscn', body.scene);
  }
  files.set('arrow.svg', arrow());
  files.set('arrow.svg.import', importText('res://' + resourceDir + '/arrow.svg'));
  return files;
}

function main(argv) {
  const out = argv.includes('--out') ? path.resolve(argv[argv.indexOf('--out') + 1]) : path.join(GAME, RESOURCE_DIR);
  const files = outputs(RESOURCE_DIR);
  if (argv.includes('--check')) {
    const stale = [...files].filter(([name, text]) => {
      const target = path.join(out, name);
      return !fs.existsSync(target) || fs.readFileSync(target, 'utf8') !== text;
    }).map(([name]) => name);
    if (stale.length > 0) {
      process.stderr.write('RIG_GENERATED_STALE ' + stale.join(' ') + '\n');
      return 1;
    }
    process.stdout.write('character rigs: ' + files.size + ' files current\n');
    return 0;
  }
  if (!argv.includes('--write') && !argv.includes('--out')) {
    process.stderr.write('usage: node generate.cjs --write | --check | --out <folder>\n');
    return 2;
  }
  fs.mkdirSync(out, {recursive: true});
  for (const [name, text] of files) fs.writeFileSync(path.join(out, name), text);
  process.stdout.write('character rigs: wrote ' + files.size + ' files to ' + out + '\n');
  return 0;
}

if (require.main === module) process.exitCode = main(process.argv.slice(2));

module.exports = {RESOURCE_DIR, importText, outputs};
