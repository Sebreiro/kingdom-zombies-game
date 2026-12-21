'use strict';

// The content documents that deliver the rigs: the body packs, the item fits, the clip library and the bow.
// They name the generated scenes and sheets by hash, so the content index can prove what the game ships.

const crypto = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');
const {AIM_LIMIT, FULL, UPPER} = require('./clips.cjs');
const {CELL} = require('./icons.cjs');

const GENERATOR = 'src/godot-game/tools/character-rig/generate.cjs';
const PACKS = {
  'bodies-a': ['CH-01', 'CH-02', 'CH-03'],
  'bodies-b': ['CH-04', 'CH-05', 'CH-08'],
  'bodies-c': ['CH-06', 'CH-07'],
};
const ITEMS = [
  'IT-02', 'IT-03', 'IT-04', 'IT-05', 'IT-06', 'IT-07', 'IT-08', 'IT-09', 'IT-10', 'IT-11', 'IT-12', 'IT-13',
  'IT-14', 'IT-15', 'IT-16', 'IT-17', 'IT-18', 'IT-19', 'IT-20', 'IT-21', 'IT-23', 'IT-24',
];
const BOW_CLIPS = ['bow_hold_front', 'bow_drawn_front', 'bow_hold_back', 'bow_drawn_back'];

const sha = (text) => crypto.createHash('sha256').update(text).digest('hex');
const text = (value) => JSON.stringify(value, null, 2) + '\n';
const round = (value) => Math.round(value * 1000) / 1000;
const pending = () => ({visual: 'pending', humanApproval: null, completedObligations: []});

function bodyRow(spec, body, resourceDir) {
  const file = resourceDir + '/' + spec.file;
  return {
    id: spec.id,
    name: spec.label,
    scene: {path: 'res://' + file + '.tscn', sha256: sha(body.scene)},
    sheet: {path: 'res://' + file + '.svg', sha256: sha(body.svg)},
    heightUnits: round(-body.joints.top / 128),
    strideUnits: {
      walk: round(body.strides.walk / 128), jog: round(body.strides.jog / 128), run: round(body.strides.run / 128),
    },
    bones: body.bones.map((bone) => bone.name),
    layers: body.layers.map((layer) => ({
      name: layer.name, ...(layer.slot ? {slot: layer.slot, item: layer.item} : {}),
    })),
  };
}

function packs(built, resourceDir) {
  const files = new Map();
  for (const [id, bodies] of Object.entries(PACKS)) {
    files.set('content/packs/' + id + '.json', text({
      schemaVersion: 1,
      id,
      version: 1,
      kind: 'skeletal-rig',
      generator: GENERATOR,
      rigPixelsPerWorldUnit: 128,
      style: 'Code-drawn vector placeholder. Hand-drawn art replaces the sheet on the same skeleton and layers.',
      bodies: bodies.map((body) => {
        const entry = built.find(({spec}) => spec.id === body);
        return bodyRow(entry.spec, entry.body, resourceDir);
      }),
      acceptance: pending(),
    }));
  }
  return files;
}

function binding(game, file) {
  return {path: 'src/godot-game/' + file, sha256: sha(fs.readFileSync(path.join(game, file)))};
}

function bound(files, names) {
  return names.map((name) => ({path: 'src/godot-game/' + name, sha256: sha(files.get(name))}));
}

function fits(built, bodyFiles, sheet, resourceDir) {
  const layers = built[0].body.layers.filter((layer) => /^IT-\d\d$/.test(layer.item ?? ''));
  const items = ITEMS.map((id) => {
    const own = layers.filter((layer) => layer.item === id);
    if (own.length === 0) throw new Error('RIG_ITEM_WITHOUT_LAYER ' + id);
    const slots = [...new Set(own.map((layer) => layer.slot.replace(/-arrow$/, '')))];
    return {
      id,
      slot: slots.every((slot) => slot === 'left' || slot === 'right') ? 'hand' : slots[0],
      layers: [...new Set(own.map((layer) => layer.name))],
    };
  });
  const extra = layers.map((layer) => layer.item).filter((item) => !ITEMS.includes(item));
  if (extra.length > 0) throw new Error('RIG_LAYER_WITHOUT_ITEM ' + extra.join(' '));
  return text({
    schemaVersion: 1,
    version: 1,
    id: 'fits-a',
    kind: 'rig-layer-fits',
    generator: GENERATOR,
    rule: 'Every body carries the same layers. A worn or held item shows the layers whose slot and item name it;'
      + ' a hand item shows on the hand that holds it, and a broken item is drawn darker.',
    bodies: built.map(({spec}) => spec.id),
    slots: ['headwear', 'face', 'torso', 'legs', 'armor', 'gloves', 'boots', 'backpack', 'belt', 'left', 'right'],
    items,
    props: {tool: ['hammer', 'axe'], crown: ['crown'], nockedArrow: 'IT-02'},
    icons: {
      rule: 'One icon per item in the shape of its inventory footprint; rect is [x, y, width, height] in the sheet.',
      pixelsPerCell: CELL,
      sheet: {path: 'res://' + resourceDir + '/icons.svg', sha256: sha(sheet.svg)},
      items: sheet.icons,
    },
    bindings: bound(bodyFiles, [...bodyFiles.keys()]),
    acceptance: pending(),
  });
}

function clipRows(body, wanted) {
  const rows = {};
  for (const clip of body.clips.filter((entry) => wanted(entry.name))) {
    rows[clip.name] = {seconds: clip.length, loop: clip.loop};
  }
  return rows;
}

function locomotion(game, built, bodyFiles) {
  return text({
    schemaVersion: 1,
    id: 'locomotion-melee',
    version: 1,
    obligations: ['AN-01', 'AN-02', 'AN-03', 'AN-04', 'AN-05', 'AN-06'],
    kind: 'rig-clip-library',
    generator: GENERATOR,
    bodies: built.map(({spec}) => spec.id),
    timing: {
      unit: 'seconds',
      clock: 'explicit-elapsed-only',
      gameplayEvents: 0,
      meleeDurations: 'fractions-of-configured-accepted-interval',
      source: 'content/config/combat.json',
      contactFraction: 0.32,
      flinchSeconds: 0.25,
      gait: 'the cycle turns with the distance covered; walk, jog and run blend by speed',
    },
    clips: clipRows(built[0].body, (name) => !BOW_CLIPS.includes(name)),
    tree: {
      locomotion: {
        transition: 'Loco', inputs: ['idle', 'move', 'air'], gaitBlend: 'Gait',
        seeks: ['IdleSeek', 'GaitSeek', 'JumpSeek'],
      },
      upperBody: {transition: 'Act', inputs: [...UPPER, 'bow_front', 'bow_back'], seek: 'ActSeek', mix: 'UpperMix'},
      fullBody: {transition: 'Full', inputs: FULL, seek: 'FullSeek', mix: 'FullMix'},
      additive: {flinch: 'Flinch'},
    },
    strikeStyles: {
      'IT-03': 'thrust', 'IT-04': 'swing', 'IT-05': 'swing', 'IT-06': 'swing', empty: 'punch',
      clip: 'strike_<right hand style>_<left hand style>',
    },
    bindings: [
      binding(game, 'content/config/items.json'), binding(game, 'content/config/combat.json'),
      ...bound(bodyFiles, [...bodyFiles.keys()]),
    ],
    acceptance: pending(),
  });
}

function bow(game, built, bodyFiles) {
  const limit = round(AIM_LIMIT * Math.PI / 180);
  return text({
    schemaVersion: 1,
    id: 'bow',
    version: 1,
    obligations: ['AN-07', 'AN-08'],
    kind: 'rig-bow',
    generator: GENERATOR,
    prepareSeconds: 0.2,
    releaseFraction: 0.1,
    nockFraction: 0.5,
    releaseSound: 'AU-06',
    impactSound: 'AU-07',
    fallback: 'usable-melee-then-fists',
    recoverable: false,
    clock: 'explicit-elapsed-only',
    aimRangeRadians: [-limit, limit],
    aim: 'each bow clip covers the aim range across its length; the draw blends the hold clip into the drawn clip',
    clips: clipRows(built[0].body, (name) => BOW_CLIPS.includes(name)),
    tree: {inputs: ['bow_front', 'bow_back'], draw: ['BowFront', 'BowBack'], seek: 'ActSeek', mix: 'UpperMix'},
    hands: {left: 'bow_back', right: 'bow_front'},
    bindings: [
      binding(game, 'content/config/items.json'), binding(game, 'content/config/combat.json'),
      ...bound(bodyFiles, [...bodyFiles.keys()]),
    ],
    acceptance: pending(),
  });
}

// Every document as game-relative path -> text. Config hashes are read from the game folder.
function documents(built, sheet, resourceDir, game) {
  const bodyFiles = packs(built, resourceDir);
  const files = new Map(bodyFiles);
  files.set('content/animation/fits-a.json', fits(built, bodyFiles, sheet, resourceDir));
  files.set('content/animation/locomotion-melee.json', locomotion(game, built, bodyFiles));
  files.set('content/animation/bow.json', bow(game, built, bodyFiles));
  return files;
}

module.exports = {documents};
