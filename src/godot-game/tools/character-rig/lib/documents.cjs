'use strict';

// The content documents that deliver the rigs: the body packs, the item fits, the clip library, the bow, and the
// item pack of the items that have no pixel atlas. They name the generated scenes and sheets by hash, so the
// content index can prove what the game ships.

const crypto = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');
const {AIM_LIMIT, BAG, BOW, BOW_POINTS, CONTACT, DIGS, DRAWN, FALLS, FIDGETS, FULL, HEAVIES, HEAVY, KICK,
  PACK_SWITCH, RISES, SECOND_CONTACT, STAGGERS, UPPER, WORK_CONTACT} = require('./clips.cjs');
const {CELL} = require('./icons.cjs');
const {ADDITIVE, GAIT_POINTS, GUARDS, IDLE_POINTS, LOCO, LOCO_FADE, PRESSES} = require('./tree.cjs');

const GENERATOR = 'src/godot-game/tools/character-rig/generate.cjs';
const PACKS = {
  'bodies-a': ['CH-01', 'CH-02', 'CH-03'],
  'bodies-b': ['CH-04', 'CH-05', 'CH-08'],
  'bodies-c': ['CH-06', 'CH-07'],
};
// The pack of the items whose only picture is their icon on the icon sheet.
const ITEM_PACK = 'items-25-31';
const ITEMS = [
  'IT-02', 'IT-03', 'IT-04', 'IT-05', 'IT-06', 'IT-07', 'IT-08', 'IT-09', 'IT-10', 'IT-11', 'IT-12', 'IT-13',
  'IT-14', 'IT-15', 'IT-16', 'IT-17', 'IT-18', 'IT-19', 'IT-20', 'IT-21', 'IT-23', 'IT-24', 'IT-25', 'IT-26', 'IT-28',
  'IT-30', 'IT-31',
];

const sha = (text) => crypto.createHash('sha256').update(text).digest('hex');
const text = (value) => JSON.stringify(value, null, 2) + '\n';
const round = (value) => Math.round(value * 1000) / 1000;
const pending = () => ({visual: 'pending', humanApproval: null, completedObligations: []});

const gaitRow = (body, value) => Object.fromEntries(Object.entries(body.gaits).map(([gait, facts]) =>
  [gait, value(facts)]));

function bodyRow(spec, body, resourceDir) {
  const file = resourceDir + '/' + spec.file;
  return {
    id: spec.id,
    name: spec.label,
    scene: {path: 'res://' + file + '.tscn', sha256: sha(body.scene)},
    sheet: {path: 'res://' + file + '.svg', sha256: sha(body.svg)},
    heightUnits: round(-body.joints.top / 128),
    strideUnits: gaitRow(body, ({stride}) => round(stride / 128)),
    stepPhases: gaitRow(body, ({front, back}) => [round(front[0]), round(back[0])]),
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
    const slots = [...new Set(own.map((layer) => layer.slot.replace(/-(arrow|front)$/, '')))];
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
    slots: ['headwear', 'face', 'torso', 'legs', 'armor', 'gloves', 'boots', 'backpack', 'belt', 'cloak', 'left',
      'right'],
    items,
    props: {
      tool: ['hammer', 'axe'], crown: ['crown'], nockedArrow: 'IT-02', expression: ['blink', 'strain', 'pain'],
      backpackFront: 'shown instead of the backpack layers while a bag clip holds the pack in front of the body',
    },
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

// The item pack: one row and one part for every item definition that names this pack, in the order of the file.
// Its atlas is the icon sheet. A vector sheet has no pixel size of its own, so the pack names width and height.
function itemPack(game, sheet, resourceDir) {
  const file = 'content/packs/' + ITEM_PACK + '.json';
  const {definitions} = JSON.parse(fs.readFileSync(path.join(game, 'content/config/items.json'), 'utf8'));
  const own = definitions.filter(({appearance}) => appearance.pack === file);
  if (own.length === 0) throw new Error('RIG_PACK_WITHOUT_ITEM ' + ITEM_PACK);
  const parts = own.map(({id, appearance}) => {
    const icon = sheet.icons.find((row) => row.id === id && row.key === appearance.canonicalIcon);
    if (!icon) throw new Error('RIG_PACK_ICON_MISSING ' + id);
    return {key: icon.key, item: id, atlasRect: icon.rect};
  });
  return text({
    schemaVersion: 1,
    id: ITEM_PACK,
    version: 1,
    kind: 'vector-item-icons',
    generator: GENERATOR,
    style: 'Code-drawn vector icons on the icon sheet of the rig generator. The two registered item packs are pixel'
      + ' atlases.',
    atlas: {path: resourceDir + '/icons.svg', width: sheet.width, height: sheet.height, sha256: sha(sheet.svg)},
    items: own.map(({id, name, nameKey, descriptionKey, footprint, appearance}) => ({
      id, name, nameKey, descriptionKey, inventoryFootprint: footprint, canonicalIcon: appearance.canonicalIcon,
    })),
    parts,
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

/** When a hit shows, in seconds after the host counted it: the pain starts, is at its height, and is over. */
const FLINCH = {from: 0.02, peak: 0.07, until: 0.3};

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
      contactFraction: {...CONTACT, second: SECOND_CONTACT},
      workContactSeconds: WORK_CONTACT,
      forageDigSeconds: DIGS,
      packFrontSeconds: {bag_open: PACK_SWITCH[0], bag_close: PACK_SWITCH[1]},
      flinchSeconds: FLINCH,
      strikeDrawnFraction: DRAWN,
      heavySeconds: {held: HEAVY.held, contact: HEAVY.contact},
      kickSeconds: {chamber: KICK.chamber, contact: KICK.contact},
      gait: 'the cycle turns with the distance covered; walk, jog and run blend by speed; phase 0: near foot down',
    },
    clips: clipRows(built[0].body, (name) => !BOW.includes(name)),
    tree: {
      locomotion: {
        transition: 'Loco', inputs: LOCO, fadeSeconds: LOCO_FADE,
        idleBlend: {node: 'Idle', points: Object.fromEntries(IDLE_POINTS)},
        gaitBlend: {node: 'Gait', points: Object.fromEntries(GAIT_POINTS)},
        limp: {clip: 'limp', mix: 'Limp', over: 'Gait'},
        fidgets: {transition: 'Fidget', inputs: FIDGETS},
        seeks: ['IdleSeek', 'GaitSeek', 'JumpSeek', 'BackSeek', 'LandSeek', 'SkidSeek', 'TurnSeek', 'FidgetSeek'],
      },
      upperBody: {transition: 'Act', inputs: [...UPPER, 'bow_front', 'bow_back'], seek: 'ActSeek', mix: 'UpperMix'},
      fullBody: {transition: 'Full', inputs: [...FULL, 'bow_front', 'bow_back'], seek: 'FullSeek', mix: 'FullMix'},
      guard: Object.fromEntries(GUARDS.map(([mix, clip]) => [clip.replace('guard_', ''), {clip, mix}])),
      press: Object.fromEntries(PRESSES.map(([mix, clip]) => [clip.replace('press_', ''), {clip, mix}])),
      additive: Object.fromEntries(ADDITIVE.map(([node, clip]) => [clip, node])),
    },
    strikeStyles: {
      'IT-03': 'thrust', 'IT-04': 'swing', 'IT-05': 'swing', 'IT-06': 'swing', 'IT-25': 'swing', 'IT-26': 'swing',
      empty: 'punch',
      clip: 'strike_<right|left>_<style>_<a|b>', both: 'strike_both_<right hand style>_<left hand style>',
      alternate: 'a and b take turns; the empty hand never joins an armed one',
    },
    fight: {
      heavy: HEAVIES, kick: 'kick', stagger: STAGGERS,
      fallBack: FALLS.filter((name) => name.startsWith('fall_back_')),
      fallFront: FALLS.filter((name) => name.startsWith('fall_front_')),
      riseBack: RISES.filter((name) => name.startsWith('rise_back_')),
      riseFront: RISES.filter((name) => name.startsWith('rise_front_')),
      rule: 'every fall ends in the pose from which every rise of the same side starts',
    },
    inventory: {clips: BAG, withBackpack: 'bag', withoutBackpack: 'pocket'},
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
    prepareSeconds: 0.75,
    releaseSeconds: 0.045,
    nockFraction: 0.42,
    releaseSound: 'AU-06',
    impactSound: 'AU-07',
    fallback: 'usable-melee-then-fists',
    recoverable: false,
    clock: 'explicit-elapsed-only',
    aimRangeRadians: [-limit, limit],
    aim: 'each bow clip covers the aim range across its length; the draw blends through the stages of the draw',
    clips: clipRows(built[0].body, (name) => BOW.includes(name)),
    tree: {
      inputs: ['bow_front', 'bow_back'], draw: ['BowFront', 'BowBack'], seek: 'ActSeek', mix: 'UpperMix',
      wholeBody: {draw: ['FullBowFront', 'FullBowBack'], seek: 'FullSeek', mix: 'FullMix'},
      stages: Object.fromEntries(BOW_POINTS),
    },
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
  files.set('content/packs/' + ITEM_PACK + '.json', itemPack(game, sheet, resourceDir));
  return files;
}

module.exports = {documents};
