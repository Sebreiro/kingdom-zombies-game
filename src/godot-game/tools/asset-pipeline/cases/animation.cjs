'use strict';
// The delivered skeletal rigs, proven for the character cases. Three kinds of proof are shared from here:
//   - the generated documents checked against the generated rig scenes, each with negative controls;
//   - the real inspection hub, driven by a script in an owned copy of the game project, whose rig page is recorded
//     after each action and after each injected fault;
//   - the compiled rig tests.
// bow-work.cjs, bodies-a.cjs and corpses.cjs build their cases from the same readers, hub probe and controls.
const fs = require('node:fs'), path = require('node:path'), equal = require('node:util').isDeepStrictEqual;
const runner = require('../check.cjs');
const {ROOT, inside, bytes, document, write, hash, need} = require('../content.cjs');

const CONTENT = 'src/godot-game/content/', RIG = 'src/godot-game/assets/characters/rig/';
const LIBRARY = CONTENT + 'animation/locomotion-melee.json', BOW = CONTENT + 'animation/bow.json';
const FITS = CONTENT + 'animation/fits-a.json';
const BODIES = Array.from({length: 8}, (_, index) => 'CH-0' + (index + 1));
const PACKS = {a: ['CH-01', 'CH-02', 'CH-03'], b: ['CH-04', 'CH-05', 'CH-08'], c: ['CH-06', 'CH-07']};
const BOW_CLIPS = ['front', 'back'].flatMap(hand => ['hold', 'draw_1', 'draw_2', 'draw_3', 'drawn']
  .map(stage => 'bow_' + stage + '_' + hand));
// Every hand has two blows of each style that take turns; weapons in both hands strike one after the other.
const STRIKES = [
  ...['right', 'left'].flatMap(hand => ['punch', 'thrust', 'swing'].flatMap(style => ['a', 'b'].map(turn =>
    'strike_' + hand + '_' + style + '_' + turn))),
  ...['thrust', 'swing'].flatMap(right => ['thrust', 'swing'].map(left => 'strike_both_' + right + '_' + left)),
];
const HEAVIES = ['right', 'left'].flatMap(hand => ['punch', 'thrust', 'swing'].map(style =>
  'heavy_' + hand + '_' + style));
const STAGGERS = ['stagger_a', 'stagger_b'];
const FALLS = ['fall_back_a', 'fall_back_b', 'fall_back_c', 'fall_front_a', 'fall_front_b'];
const RISES = ['rise_back_a', 'rise_back_b', 'rise_front_a', 'rise_front_b'];
const GAITS = ['walk', 'jog', 'run', 'back'];
const BAG = ['bag', 'pocket'].flatMap(place => ['open', 'search', 'close'].map(act => place + '_' + act));
const ARM_WORK = ['spit', 'hammer', 'chop', 'reach', 'eat', ...BAG];
const BOW_INPUTS = ['bow_front', 'bow_back'];
const CONTACT = {punch: 0.18, thrust: 0.18, swing: 0.21, second: 0.49};
// When a hit shows after the host counted it. RigFightTests checks that the game shows it at these times.
const FLINCH = {from: 0.02, peak: 0.07, until: 0.3};
// The parts of the heavy blow and of the kick in seconds, and when a strike has its arm drawn back.
const FIGHT = {strikeDrawnFraction: {punch: 0.09, thrust: 0.08, swing: 0.09},
  heavySeconds: {held: [0.2, 0.32], contact: 0.4}, kickSeconds: {chamber: 0.07, contact: 0.14}};
const PENDING = {visual: 'pending', humanApproval: null, completedObligations: []};
const ICONS = RIG + 'icons.svg';
const LEGS = ['HipsY', 'Hips', 'LegBackUpper', 'LegBackLower', 'FootBack', 'LegFrontUpper', 'LegFrontLower',
  'FootFront'];
const BACK_ARM = ['ArmBackUpper', 'ArmBackLower', 'HandBack'];
const FRONT_ARM = ['ArmFrontUpper', 'ArmFrontLower', 'HandFront'];
const UPPER = ['Spine', 'Chest', 'Neck', 'Head', 'Pack', 'PackFlap', ...BACK_ARM, ...FRONT_ARM];

const INPUTS = ['src/godot-game/inspection/InspectionRoot.cs', 'src/godot-game/inspection/Inspection.tscn',
  'src/godot-game/inspection/RigPreview.cs', 'tools/phase4/cases/animation.cjs',
  ...['a', 'b', 'c'].map(pack => CONTENT + 'packs/bodies-' + pack + '.json'), FITS,
  ...BODIES.flatMap(body => ['tscn', 'svg'].map(kind => RIG + sceneName(body) + '.' + kind)), RIG + 'arrow.svg',
  ICONS,
  ...['items-01-10', 'items-11-24'].flatMap(pack => [CONTENT + 'packs/' + pack + '.json',
    'src/godot-game/assets/equipment/' + pack + '.png']),
  CONTENT + 'config/items.json', CONTENT + 'config/combat.json', 'src/godot-game/tools/verification/toolchain.json'];

/** The files the character cases read. case-support.cjs also folds them into the state inputs of kept cases. */
function files() {
  return [...INPUTS, BOW, CONTENT + 'animation/work-special.json', 'src/godot-game/assets/characters/work-special.png',
    CONTENT + 'packs/common.json', 'src/godot-game/assets/common/donor-kit.png', LIBRARY];
}

function fingerprint(list = files()) {
  return list.map(file => ({file, sha256: hash(bytes(ROOT, file))}));
}

function sceneName(body) {
  return 'ch' + body.slice(3);
}

function isolated() {
  return require('../case-support.cjs').isolated();
}

/** Reads what one generated rig scene delivers: its body, clips, bones and layers. */
function sceneFacts(text) {
  const clips = {};
  for (const block of text.split(/\r?\n(?=\[sub_resource type="Animation" )/).slice(1)) {
    const tracks = block.indexOf('\ntracks/'), head = block.slice(0, tracks < 0 ? 400 : tracks);
    const name = /^resource_name = "([^"]+)"/m.exec(head)?.[1];
    const seconds = Number(/^length = ([0-9.]+)/m.exec(head)?.[1]);
    need(name !== undefined && Number.isFinite(seconds), 'RIG_SCENE_CLIP', head.slice(0, 80));
    clips[name] = {seconds, loop: /^loop_mode = 1/m.test(head)};
  }
  const nodes = text.split(/\r?\n(?=\[node )/).slice(1).map(block => ({
    name: /^\[node name="([^"]+)"/.exec(block)[1], type: /^\[node [^\]]*type="([^"]+)"/.exec(block)?.[1],
    parent: /^\[node [^\]]*parent="([^"]+)"/.exec(block)?.[1], block,
  }));
  const meta = (block, key) => new RegExp('^metadata/' + key + ' = "?([^"\\r\\n]+)"?', 'm').exec(block)?.[1];
  const root = nodes.find(node => node.parent === undefined);
  need(root !== undefined, 'RIG_SCENE_ROOT');
  return {
    body: meta(root.block, 'body'),
    strides: Object.fromEntries(GAITS.map(gait => [gait, Number(meta(root.block, 'stride_' + gait))])),
    height: Number(meta(root.block, 'height')),
    clips,
    bones: nodes.filter(node => node.type === 'Bone2D').map(node => node.name),
    layers: nodes.filter(node => node.type === 'Polygon2D' && node.parent === 'Art').map(node => ({
      name: node.name, slot: meta(node.block, 'slot'), item: meta(node.block, 'item'),
      hidden: /^visible = false/m.test(node.block), textured: /^texture = ExtResource\(/m.test(node.block),
      skinned: /^skeleton = NodePath\("\.\.\/\.\.\/Skeleton"\)/m.test(node.block) && /^bones = \["/m.test(node.block),
    })),
    nodes: nodes.filter(node => node.parent === '.').map(node => node.name + ':' + node.type),
  };
}

/** Everything the rig documents deliver, loaded once; the validators and their negative controls work on a copy. */
function delivery() {
  const scenes = {}, hashes = {};
  for (const body of BODIES) {
    const scene = bytes(ROOT, RIG + sceneName(body) + '.tscn'), resource = 'res://assets/characters/rig/';
    scenes[body] = sceneFacts(scene.toString('utf8'));
    hashes[resource + sceneName(body) + '.tscn'] = hash(scene);
    hashes[resource + sceneName(body) + '.svg'] = hash(bytes(ROOT, RIG + sceneName(body) + '.svg'));
  }
  const bound = [CONTENT + 'config/items.json', CONTENT + 'config/combat.json',
    ...Object.keys(PACKS).map(pack => CONTENT + 'packs/bodies-' + pack + '.json')];
  for (const file of bound) hashes[file] = hash(bytes(ROOT, file));
  return {
    scenes, hashes,
    packs: Object.fromEntries(Object.keys(PACKS).map(pack =>
      [pack, document(ROOT, CONTENT + 'packs/bodies-' + pack + '.json')])),
    library: document(ROOT, LIBRARY), bow: document(ROOT, BOW), fits: document(ROOT, FITS),
    items: document(ROOT, CONTENT + 'config/items.json'), combat: document(ROOT, CONTENT + 'config/combat.json'),
  };
}

/** The layers a rig shows, in draw order, for hub selections such as {left: 'IT-03', tool: 'hammer'}. */
function worn(d, selections) {
  return d.scenes['CH-01'].layers.filter(layer => layer.slot !== undefined && selections[layer.slot] === layer.item)
    .map(layer => layer.name);
}

function bindings(d, rows, expected, code) {
  need(Array.isArray(rows) && equal(rows.map(row => row.path), expected), code, 'paths');
  for (const row of rows) need(row.sha256 === d.hashes[row.path], code, row.path);
}

/** The body documents name the generated scenes by hash and repeat their bones and layers. */
function validateBodies(d) {
  const units = value => value / 128, close = (left, right) => Math.abs(left - right) <= 0.0011;
  for (const [pack, ids] of Object.entries(PACKS)) {
    const doc = d.packs[pack];
    need(doc.id === 'bodies-' + pack && doc.kind === 'skeletal-rig' && doc.schemaVersion === 1 && doc.version === 1
      && doc.rigPixelsPerWorldUnit === 128, 'RIG_PACK_ID', pack);
    need(equal(doc.acceptance, PENDING), 'RIG_PACK_FALSE_ACCEPTANCE', pack);
    need(Array.isArray(doc.bodies) && equal(doc.bodies.map(body => body.id), ids), 'RIG_PACK_BODIES', pack);
    for (const body of doc.bodies) {
      const scene = d.scenes[body.id], file = 'res://assets/characters/rig/' + sceneName(body.id);
      need(body.scene?.path === file + '.tscn' && body.sheet?.path === file + '.svg', 'RIG_PACK_SCENE_PATH', body.id);
      need(body.scene.sha256 === d.hashes[file + '.tscn'], 'RIG_PACK_SCENE_HASH', body.id);
      need(body.sheet.sha256 === d.hashes[file + '.svg'], 'RIG_PACK_SHEET_HASH', body.id);
      need(scene.body === body.id && equal(scene.nodes, ['Skeleton:Skeleton2D', 'Art:Node2D', 'Clips:AnimationPlayer',
        'Tree:AnimationTree']), 'RIG_PACK_SCENE_BODY', body.id);
      need(equal(body.bones, scene.bones) && scene.bones.length === 23, 'RIG_PACK_BONES', body.id);
      need(equal(body.layers, scene.layers.map(layer => layer.slot === undefined ? {name: layer.name}
        : {name: layer.name, slot: layer.slot, item: layer.item})), 'RIG_PACK_LAYERS', body.id);
      need(GAITS.every(gait => close(body.strideUnits?.[gait], units(scene.strides[gait])))
        && close(body.heightUnits, units(scene.height)), 'RIG_PACK_MEASURES', body.id);
    }
  }
  const first = d.scenes['CH-01'], shape = scene => scene.layers.map(layer => [layer.name, layer.slot, layer.item]);
  for (const body of BODIES) {
    need(equal(d.scenes[body].bones, first.bones) && equal(shape(d.scenes[body]), shape(first)), 'RIG_SAME_RIG', body);
    need(d.scenes[body].layers.every(layer => layer.skinned && layer.textured
      && layer.hidden === (layer.slot !== undefined)), 'RIG_LAYER_SKIN', body);
  }
}

const BODY_CONTROLS = [
  ['pack-kind', d => { d.packs.a.kind = 'pixel-atlas'; }, 'RIG_PACK_ID'],
  ['false-acceptance', d => { d.packs.b.acceptance.visual = 'approved'; }, 'RIG_PACK_FALSE_ACCEPTANCE'],
  ['missing-body', d => { d.packs.c.bodies.pop(); }, 'RIG_PACK_BODIES'],
  ['scene-outside-rig-folder', d => { d.packs.a.bodies[0].scene.path = 'res://assets/other/ch01.tscn'; },
    'RIG_PACK_SCENE_PATH'],
  ['stale-scene-hash', d => { d.packs.a.bodies[1].scene.sha256 = '0'.repeat(64); }, 'RIG_PACK_SCENE_HASH'],
  ['stale-sheet-hash', d => { d.packs.b.bodies[0].sheet.sha256 = '0'.repeat(64); }, 'RIG_PACK_SHEET_HASH'],
  ['scene-of-another-body', d => { d.scenes['CH-03'].body = 'CH-02'; }, 'RIG_PACK_SCENE_BODY'],
  ['missing-bone', d => { d.scenes['CH-05'].bones.pop(); }, 'RIG_PACK_BONES'],
  ['undeclared-layer', d => { d.packs.c.bodies[0].layers.pop(); }, 'RIG_PACK_LAYERS'],
  ['wrong-stride', d => { d.packs.a.bodies[0].strideUnits.walk += 0.5; }, 'RIG_PACK_MEASURES'],
  ['body-with-other-layers', d => {
    d.scenes['CH-04'].layers[3].item = 'IT-99';
    d.packs.b.bodies[0].layers[3].item = 'IT-99';
  }, 'RIG_SAME_RIG'],
  ['unskinned-layer', d => { d.scenes['CH-07'].layers[20].skinned = false; }, 'RIG_LAYER_SKIN'],
  ['item-shown-by-default', d => { d.scenes['CH-08'].layers[0].hidden = false; }, 'RIG_LAYER_SKIN'],
];

/** The melee clips that take turns for what the two hands hold; mirrors RigStrike for unbroken items. */
function strikeClips(d, right, left) {
  const styles = d.library.strikeStyles, front = styles[right], back = styles[left];
  const turns = (hand, style) => ['a', 'b'].map(turn => 'strike_' + hand + '_' + style + '_' + turn);
  if (front !== undefined && back !== undefined) return ['strike_both_' + front + '_' + back];
  if (front !== undefined) return turns('right', front);
  if (back !== undefined) return turns('left', back);
  // Without a weapon the free hands punch; a hand that holds something else keeps it.
  return [...(right === 'Empty' || left !== 'Empty' ? turns('right', styles.empty) : []),
    ...(left === 'Empty' ? turns('left', styles.empty) : [])];
}

/** The melee weapons of the combat configuration: every attack that needs an item and fires no projectile. */
function meleeWeapons(d) {
  return d.combat.attacks.filter(attack => attack.itemRef !== null && attack.projectile === null)
    .map(attack => attack.itemRef);
}

/** What one hand can hold in the strike checks: nothing, each melee weapon, and the bow as a non-melee item. */
function handItems(d) {
  return ['Empty', ...meleeWeapons(d), 'IT-07'];
}

/** The clip library: locomotion and melee clips of every body and the strike table of both hands. */
function validateLibrary(d) {
  const doc = d.library, clips = doc.clips ?? {};
  need(doc.id === 'locomotion-melee' && doc.kind === 'rig-clip-library' && doc.schemaVersion === 1 && doc.version === 1
    && equal(doc.obligations, ['AN-01', 'AN-02', 'AN-03', 'AN-04', 'AN-05', 'AN-06']) && equal(doc.bodies, BODIES),
  'ANIMATION_LIBRARY_ID');
  need(equal(doc.acceptance, PENDING), 'ANIMATION_FALSE_ACCEPTANCE');
  const timing = doc.timing ?? {};
  need(timing.unit === 'seconds' && timing.clock === 'explicit-elapsed-only' && timing.gameplayEvents === 0
    && timing.source === 'content/config/combat.json' && equal(timing.contactFraction, CONTACT)
    && equal(timing.flinchSeconds, FLINCH)
    && Object.entries(FIGHT).every(([key, value]) => equal(timing[key], value)), 'ANIMATION_TIMING');
  for (const body of BODIES) {
    const scene = d.scenes[body].clips, declared = new Set([...Object.keys(clips), ...BOW_CLIPS, 'RESET']);
    for (const [name, clip] of Object.entries(clips)) {
      need(equal(scene[name], clip), 'ANIMATION_CLIP_SCENE', body + ' ' + name);
    }
    for (const name of Object.keys(scene)) need(declared.has(name), 'ANIMATION_CLIP_UNDECLARED', body + ' ' + name);
  }
  const once = (seconds, ...names) => names.every(name => equal(clips[name], {seconds, loop: false}));
  const loops = (seconds, ...names) => names.every(name => equal(clips[name], {seconds, loop: true}));
  need(loops(6, 'idle', 'idle_tired', 'idle_ready') && loops(1, ...GAITS)
    && once(3.2, 'fidget_a', 'fidget_b', 'fidget_c') && once(1, 'turn', 'death') && once(0.3, 'skid', 'land')
    && once(0.8, 'jump') && once(0.1, 'flinch', 'tired', 'lean'), 'ANIMATION_LOCOMOTION');
  need(loops(1, 'limp') && once(1.2, ...HEAVIES) && once(0.7, 'kick') && once(0.75, ...STAGGERS) && once(0.8, ...FALLS)
    && once(0.6, ...RISES) && once(0.1, 'hit_head', 'hit_fold', 'hit_turn', 'hit_back', 'hurt', 'windup', 'press_left',
    'press_right'), 'ANIMATION_FIGHT');
  need(equal(doc.inventory, {clips: BAG, withBackpack: 'bag', withoutBackpack: 'pocket'})
    && once(0.55, 'bag_open', 'pocket_open') && loops(2, 'bag_search', 'pocket_search')
    && once(0.4, 'bag_close', 'pocket_close'), 'ANIMATION_INVENTORY');
  const weapons = meleeWeapons(d), styles = doc.strikeStyles ?? {};
  need(equal(Object.keys(styles).sort(), [...weapons, 'alternate', 'both', 'clip', 'empty'].sort())
    && styles.empty === 'punch' && styles.clip === 'strike_<right|left>_<style>_<a|b>'
    && styles.both === 'strike_both_<right hand style>_<left hand style>'
    && weapons.every(item => ['thrust', 'swing'].includes(styles[item])), 'ANIMATION_STRIKE_STYLES');
  for (const right of handItems(d)) {
    for (const left of handItems(d)) {
      need(once(1, ...strikeClips(d, right, left)), 'ANIMATION_HAND_COMBINATION', right + ' ' + left);
    }
  }
  need(equal(Object.keys(clips).filter(name => name.startsWith('strike_')).sort(), [...STRIKES].sort())
    && once(1, ...STRIKES), 'ANIMATION_STRIKE_TABLE');
  validateTree(doc.tree ?? {});
  bindings(d, doc.bindings, [CONTENT + 'config/items.json', CONTENT + 'config/combat.json',
    ...Object.keys(PACKS).map(pack => CONTENT + 'packs/bodies-' + pack + '.json')], 'ANIMATION_BINDING');
}

/** The animation tree inputs: the states of the legs, the actions of the arms and of the whole body, the layers. */
function validateTree(tree) {
  const legs = {
    transition: 'Loco', inputs: ['idle', 'move', 'air', 'back', 'land', 'skid', 'turn', 'fidget'], fadeSeconds: 0.1,
    idleBlend: {node: 'Idle', points: {idle_tired: -1, idle: 0, idle_ready: 1}},
    gaitBlend: {node: 'Gait', points: {walk: 0, jog: 1, run: 2}}, limp: {clip: 'limp', mix: 'Limp', over: 'Gait'},
    fidgets: {transition: 'Fidget', inputs: ['fidget_a', 'fidget_b', 'fidget_c']},
    seeks: ['Idle', 'Gait', 'Jump', 'Back', 'Land', 'Skid', 'Turn', 'Fidget'].map(state => state + 'Seek'),
  };
  // A body that stands strikes and works with all of it, so both transitions know those clips. Carrying is only for
  // the arms; sitting, gathering, foraging, dying, kicking, falling and rising are only for the whole body.
  const same = (inputs, expected) => Array.isArray(inputs) && equal([...inputs].sort(), [...expected].sort());
  const {inputs: arms, ...upper} = tree.upperBody ?? {}, {inputs: whole, ...full} = tree.fullBody ?? {};
  need(equal(tree.locomotion, legs) && equal(upper, {transition: 'Act', seek: 'ActSeek', mix: 'UpperMix'})
    && equal(full, {transition: 'Full', seek: 'FullSeek', mix: 'FullMix'})
    && same(arms, [...STRIKES, ...ARM_WORK, ...HEAVIES, ...STAGGERS, 'carry', ...BOW_INPUTS])
    && same(whole, [...STRIKES, ...ARM_WORK, 'sit', 'gather', 'forage', 'death', ...HEAVIES, ...STAGGERS, 'kick',
      ...FALLS, ...RISES, ...BOW_INPUTS])
    && equal(tree.press, {left: {clip: 'press_left', mix: 'PressLeft'}, right: {clip: 'press_right',
      mix: 'PressRight'}})
    && equal(tree.additive, {lean: 'Lean', tired: 'Tired', hurt: 'Hurt', windup: 'Windup', flinch: 'Flinch',
      hit_head: 'HitHead', hit_fold: 'HitFold', hit_turn: 'HitTurn', hit_back: 'HitBack'}), 'ANIMATION_TREE');
}

function withoutClip(d, name) {
  delete d.library.clips[name];
  for (const body of BODIES) delete d.scenes[body].clips[name];
}

const LIBRARY_CONTROLS = [
  ['other-document', d => { d.library.kind = 'pixel-clips'; }, 'ANIMATION_LIBRARY_ID'],
  ['missing-body', d => { d.library.bodies.pop(); }, 'ANIMATION_LIBRARY_ID'],
  ['false-acceptance', d => { d.library.acceptance.completedObligations.push('AN-04'); }, 'ANIMATION_FALSE_ACCEPTANCE'],
  ['gameplay-event', d => { d.library.timing.gameplayEvents = 1; }, 'ANIMATION_TIMING'],
  ['late-contact', d => { d.library.timing.contactFraction.punch = 0.5; }, 'ANIMATION_TIMING'],
  ['clip-missing-in-one-body', d => { delete d.scenes['CH-03'].clips.walk; }, 'ANIMATION_CLIP_SCENE'],
  ['clip-length-differs', d => { d.library.clips.jog.seconds = 2; }, 'ANIMATION_CLIP_SCENE'],
  ['undeclared-scene-clip', d => { d.scenes['CH-06'].clips.dance = {seconds: 1, loop: true}; },
    'ANIMATION_CLIP_UNDECLARED'],
  ['idle-does-not-loop', d => {
    d.library.clips.idle.loop = false;
    for (const body of BODIES) d.scenes[body].clips.idle.loop = false;
  }, 'ANIMATION_LOCOMOTION'],
  ['weapon-without-style', d => { delete d.library.strikeStyles['IT-05']; }, 'ANIMATION_STRIKE_STYLES'],
  ['unknown-style', d => { d.library.strikeStyles['IT-06'] = 'slam'; }, 'ANIMATION_STRIKE_STYLES'],
  ['no-way-up', d => withoutClip(d, 'rise_front_b'), 'ANIMATION_FIGHT'],
  ['late-heavy-blow', d => { d.library.timing.heavySeconds.contact = 0.5; }, 'ANIMATION_TIMING'],
  ['no-backward-walk', d => withoutClip(d, 'back'), 'ANIMATION_LOCOMOTION'],
  ['pack-cannot-close', d => withoutClip(d, 'bag_close'), 'ANIMATION_INVENTORY'],
  ['club-and-knife-without-clip', d => withoutClip(d, 'strike_both_swing_thrust'), 'ANIMATION_HAND_COMBINATION'],
  ['fists-without-clip', d => withoutClip(d, 'strike_left_punch_b'), 'ANIMATION_HAND_COMBINATION'],
  ['undescribed-strike', d => { d.library.clips.strike_kick = {seconds: 1, loop: false};
    for (const body of BODIES) d.scenes[body].clips.strike_kick = {seconds: 1, loop: false}; },
  'ANIMATION_STRIKE_TABLE'],
  ['tree-without-strike', d => { d.library.tree.upperBody.inputs.shift(); }, 'ANIMATION_TREE'],
  ['tree-without-turn', d => { d.library.tree.locomotion.inputs.splice(6, 1); }, 'ANIMATION_TREE'],
  ['stale-binding', d => { d.library.bindings[1].sha256 = '0'.repeat(64); }, 'ANIMATION_BINDING'],
  ['missing-binding', d => { d.library.bindings.pop(); }, 'ANIMATION_BINDING'],
];

/** Runs every negative control on a copy of the delivery; each must fail with its named diagnostic. */
function controls(d, validate, rows) {
  validate(d);
  return rows.map(([id, mutate, code]) => {
    const copy = structuredClone(d);
    mutate(copy);
    let message;
    try { validate(copy); } catch (error) { message = error.message; }
    need(message !== undefined && message.startsWith(code + ' '), 'RIG_NEGATIVE_CONTROL', id + ': ' + message);
    return {id, diagnostic: message.trim()};
  });
}

// The hub driver. Each case appends its constants and its own `run()`.
const HUB_DRIVER = String.raw`extends SceneTree
# Drives the real inspection hub in an owned copy of the game project. It records what the rig page shows after each
# action; the case that started it asserts on the recorded rows.
const CURRENT := "Shell/Workspace/Preview/Surface/Current"
const FAILURES := "Shell/Workspace/Preview/Failures"
const BROWSER := "Shell/Workspace/Controls/Browser/"
var hub: Node
var rows: Array = []
var notes: Dictionary = {}
var originals: Dictionary = {}

func _initialize() -> void:
  call_deferred("main")

func main() -> void:
  root.size = Vector2i(1280, 720)
  hub = load("res://inspection/Inspection.tscn").instantiate()
  root.add_child(hub)
  await loaded()
  var script_path: String = hub.get_script().resource_path
  await run()
  for target in originals.keys():
    restore(target)
  hub.queue_free()
  await process_frame
  var digest := HashingContext.new()
  digest.start(HashingContext.HASH_SHA256)
  digest.update(FileAccess.get_file_as_bytes("res://.godot/mono/temp/bin/Debug/KingdomZombies.dll"))
  var nonce := OS.get_environment("RIG_PROOF_NONCE")
  var file := FileAccess.open("res://native-results.json", FileAccess.WRITE)
  file.store_string(JSON.stringify({"pid": OS.get_process_id(), "nonce": nonce, "script": script_path,
    "assemblySha256": digest.finish().hex_encode(), "rows": rows, "notes": notes}))
  file.close()
  print("RIG_PROBE_COMPLETE " + nonce)
  quit()

func loaded() -> void:
  for i in 900:
    await process_frame
    if hub.get_node("Shell/Toolbar/Cancel").disabled:
      return

func choose(control: OptionButton, value: String) -> bool:
  for i in control.item_count:
    if control.get_item_text(i) == value:
      control.select(i)
      control.item_selected.emit(i)
      return true
  return false

func open(id: String) -> bool:
  var category: OptionButton = hub.get_node("Shell/Workspace/Navigation/Category")
  if category.selected < 0 or category.get_item_text(category.selected) != "Characters":
    choose(category, "Characters")
  var list: ItemList = hub.get_node(BROWSER + "Resources")
  for i in list.item_count:
    if list.get_item_text(i).begins_with(id + " · "):
      list.select(i)
      list.item_selected.emit(i)
      await process_frame
      return true
  return false

func page() -> Node:
  return hub.get_node_or_null(CURRENT + "/Character")

func pick(row: String, value: String) -> bool:
  return choose(page().get_node("Controls/Slots/" + row + "/Select"), value)

func press(button: String) -> void:
  page().get_node("Controls/Slots/" + button).pressed.emit()

# Steps the paused preview until it shows the given time of the clip.
func step_to(seconds: float) -> void:
  for i in 80:
    if absf(page().get_meta("time") - seconds) < 0.0001:
      return
    press("Step")

func search(query: String) -> void:
  var field: LineEdit = hub.get_node(BROWSER + "Search")
  field.text = query
  field.text_changed.emit(query)
  await process_frame

func shown(rig: Node) -> Array:
  var names: Array = []
  for layer in rig.get_node("Art").get_children():
    if layer is Polygon2D and layer.has_meta("slot") and layer.visible:
      names.append(str(layer.name))
  return names

# The shown equipment layers that can really draw: textured, with a mesh, and skinned to the skeleton of this rig.
func drawable(rig: Node) -> Array:
  var names: Array = []
  for layer in rig.get_node("Art").get_children():
    if layer is Polygon2D and layer.has_meta("slot") and layer.visible and layer.texture != null \
        and layer.polygon.size() >= 3 and layer.get_node_or_null(layer.skeleton) == rig.get_node("Skeleton"):
      names.append(str(layer.name))
  return names

# The highest drawn point of the figure on the page. Every point of a layer follows its bones by their weights.
func top(rig: Node2D, held: bool) -> float:
  var skeleton: Skeleton2D = rig.get_node("Skeleton")
  var out := INF
  for layer in rig.get_node("Art").get_children():
    if not layer is Polygon2D or not (layer.visible or held and str(layer.name).begins_with("Held")):
      continue
    for index in layer.polygon.size():
      var height := 0.0
      var sum := 0.0
      for bone in layer.get_bone_count():
        var weight: float = layer.get_bone_weights(bone)[index]
        if weight > 0:
          var node: Bone2D = skeleton.get_node(layer.get_bone_path(bone))
          height += weight * (node.global_transform * node.get_skeleton_rest().affine_inverse()
            * layer.polygon[index]).y
          sum += weight
      if sum > 0:
        out = minf(out, height / sum)
  return snappedf(out - rig.get_parent().global_position.y, 0.1)

func bones(rig: Node) -> Dictionary:
  var out := {"HipsY": snappedf(rig.get_node("Skeleton/Hips").position.y, 0.01)}
  for bone in rig.get_node("Skeleton").find_children("*", "Bone2D", true, false):
    out[str(bone.name)] = snappedf(bone.rotation, 0.0001)
  return out

# Where the two hands are, seen from the chest: the direction of each hand, the distance between them and the
# direction from the front hand to the back hand.
func hands(rig: Node) -> Dictionary:
  var skeleton: Node = rig.get_node("Skeleton")
  var chest: Vector2 = skeleton.find_child("Chest", true, false).global_position
  var back: Vector2 = skeleton.find_child("HandBack", true, false).global_position - chest
  var front: Vector2 = skeleton.find_child("HandFront", true, false).global_position - chest
  return {"back": snappedf(back.angle(), 0.001), "front": snappedf(front.angle(), 0.001),
    "apart": snappedf(back.distance_to(front), 0.1), "line": snappedf((back - front).angle(), 0.001)}

func selections() -> Dictionary:
  var out := {}
  for row in page().get_node("Controls/Slots").get_children():
    var select := row.get_node_or_null("Select") as OptionButton
    if select != null:
      out[str(row.name)] = select.get_item_text(select.selected) if select.selected >= 0 else ""
  return out

func options(row: String) -> Array:
  var select: OptionButton = page().get_node("Controls/Slots/" + row + "/Select")
  var out: Array = []
  for i in select.item_count:
    out.append(select.get_item_text(i))
  return out

func snap(label: String, extra: Dictionary = {}) -> void:
  var character := page()
  var failures: String = hub.get_node(FAILURES).text
  var row := {"label": label, "open": character != null, "status": hub.get_node("Summary/Status").text,
    "failures": failures.substr(maxi(0, failures.length() - 600)), "failuresVisible": hub.get_node(FAILURES).visible,
    "pages": hub.get_node(CURRENT).get_child_count(), "recheck": not hub.get_node("Shell/Toolbar/Recheck").disabled}
  if character != null:
    var rig: Node2D = character.get_node("Rig")
    for key in ["obligation", "body", "clip", "time", "layers", "playing", "error"]:
      row[key] = character.get_meta(key) if character.has_meta(key) else null
    row["line"] = character.get_node("Status").text
    row["rig"] = {"body": rig.get_meta("body"), "clip": rig.get_meta("clip"), "time": rig.get_meta("time"),
      "layers": rig.get_meta("layers"), "facing": signf(rig.scale.x), "shown": shown(rig), "drawable": drawable(rig), "top": top(rig, false)}
    var line: Label = character.get_node("Status")
    var column: Control = character.get_node("Controls")
    row["layout"] = {"line": line.get_rect().end.y, "width": line.get_theme_font("font").get_string_size(line.text,
      HORIZONTAL_ALIGNMENT_LEFT, -1, line.get_theme_font_size("font_size")).x, "room": line.size.x,
      "column": column.position.y}
    row["selected"] = selections()
    row["stepDisabled"] = character.get_node("Controls/Slots/Step").disabled
    row["play"] = character.get_node("Controls/Slots/Play").text
  row.merge(extra)
  rows.append(row)

func inject(target: String, fault: String) -> void:
  var file := "res://" + target
  if not originals.has(target):
    originals[target] = FileAccess.get_file_as_bytes(file)
  if fault == "":
    DirAccess.remove_absolute(ProjectSettings.globalize_path(file))
    return
  var out := FileAccess.open(file, FileAccess.WRITE)
  out.store_buffer(FileAccess.get_file_as_bytes("res://faults/" + fault))
  out.close()

func restore(target: String) -> void:
  var out := FileAccess.open("res://" + target, FileAccess.WRITE)
  out.store_buffer(originals[target])
  out.close()
  originals.erase(target)

# Each fault is [label, obligation, file, replacement under faults/ or "" to delete the file].
func faults(list: Array) -> void:
  for item in list:
    inject(item[2], item[3])
    await open(item[1])
    snap("fault " + item[0])
    restore(item[2])
    await open(item[1])
    snap("restored " + item[0])

func mount(body: String) -> Node2D:
  var rig: Node2D = load("res://assets/characters/rig/ch" + body.substr(3) + ".tscn").instantiate()
  root.add_child(rig)
  return rig

# Poses a clip from the rest pose, as the page does: a clip leaves the bones that it does not move alone.
func clip_bones(rig: Node, clip: String, seconds: float) -> Dictionary:
  var player: AnimationPlayer = rig.get_node("Clips")
  player.play("RESET")
  player.seek(0.0, true)
  player.play(clip)
  player.seek(seconds, true)
  player.pause()
  return bones(rig)

# Applies animation tree parameters the way the game does and returns the settled pose. The first advance lets the
# cross-fades of the transitions finish; the values are then applied again without moving time.
func tree_bones(rig: Node, requests: Dictionary, values: Dictionary) -> Dictionary:
  var tree: AnimationTree = rig.get_node("Tree")
  tree.active = true
  for key in requests:
    tree.set("parameters/" + key + "/transition_request", requests[key])
  for turn in 3:
    for key in values:
      tree.set("parameters/" + key, values[key])
    tree.advance(0.5 if turn == 0 else 0.0)
  return bones(rig)
`;

const GAME_ITEMS = ['project.godot', 'foundation', 'inspection', 'content', 'assets', '.godot/mono/temp/bin/Debug'];

function clean(record) {
  return record.stderr.trim() === '' && !/ERROR:|SCRIPT ERROR:|WARNING:|FATAL|leaked/i.test(record.stdout);
}

/**
 * Runs a hub script in an owned copy of the game project and returns what it recorded. `faults` are replacement
 * files the script may copy over a content file of the copy; the tracked files are never touched.
 */
async function probe(context, name, script, faults = {}) {
  const project = inside(context.directory, name + '-project'), game = path.join(ROOT, 'src/godot-game/game');
  fs.mkdirSync(project);
  for (const item of GAME_ITEMS) fs.cpSync(path.join(game, item), path.join(project, item), {recursive: true});
  for (const [file, value] of Object.entries(faults)) write(project, 'faults/' + file, Buffer.from(value));
  write(project, 'probe.gd', Buffer.from(HUB_DRIVER + script));
  const debug = path.join(game, '.godot/mono/temp/bin/Debug');
  const closure = fs.readdirSync(debug).filter(file => fs.statSync(path.join(debug, file)).isFile())
    .map(file => ({file, sha256: hash(fs.readFileSync(path.join(debug, file)))}));
  write(context.directory, name + '-assemblies.json', closure);
  const executable = require('../case-support.cjs').nativeEngine();
  const env = {...isolated(), ...runner.environment(context.directory), RIG_PROOF_NONCE: context.nonce};
  const imported = await runner.command(context, name + '-native-import', executable,
    ['--headless', '--path', project, '--editor', '--import', '--quit'], {env});
  need(clean(imported), 'RIG_IMPORT_CLEAN', name);
  const child = await runner.command(context, name + '-native-run', executable,
    ['--headless', '--path', project, '--script', 'res://probe.gd', '--quit-after', '20000'], {env});
  need(clean(child) && child.stdout.includes('RIG_PROBE_COMPLETE ' + context.nonce), 'RIG_PROBE_MARKER', name);
  const result = document(project, 'native-results.json');
  need(result.pid === child.pid && result.nonce === context.nonce
    && result.script === 'res://inspection/InspectionRoot.cs', 'RIG_PROBE_IDENTITY', name);
  need(result.assemblySha256 === closure.find(row => row.file === 'KingdomZombies.dll').sha256, 'RIG_PROBE_ASSEMBLY',
    name);
  return result;
}

async function strictBuild(context, name) {
  const build = await runner.command(context, name, 'dotnet', ['build',
    inside(ROOT, 'src/godot-game/KingdomZombies.slnx'), '--no-restore', '--disable-build-servers',
    '-p:UseSharedCompilation=false', '-nodeReuse:false', '-p:NuGetAudit=false', '-v:q'], {env: isolated()});
  need(/0 Warning\(s\)[\s\S]*0 Error\(s\)/.test(build.stdout), 'RIG_CLEAN_BUILD', name);
}

/** Runs compiled tests by filter and requires at least `minimum` of them, all passing. */
async function compiled(context, name, filter, minimum) {
  const directory = inside(context.directory, 'compiled');
  fs.mkdirSync(directory, {recursive: true});
  const assembly = inside(ROOT, 'src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Verification.Tests.dll');
  await runner.command(context, name, 'dotnet', [assembly, ...filter, '--report-xunit-junit',
    '--report-xunit-junit-filename', 'tests.xml', '--results-directory', directory, '--no-ansi', '--progress', 'off',
    '--parallel', 'none', '--timeout', '45s'], {env: isolated()});
  const report = fs.readFileSync(path.join(directory, 'tests.xml'), 'utf8');
  const cases = [...report.matchAll(/<testcase\b/g)].length;
  const bad = [...report.matchAll(/<(failure|error|skipped)\b/g)].length;
  need(cases >= minimum && bad === 0, 'RIG_COMPILED_TESTS', name + ' ' + JSON.stringify({cases, bad, minimum}));
  return {name, cases};
}

/** The rig page defaults of each obligation: body, clip, seconds into the clip and the equipment layers shown. */
function defaults(d) {
  const bow = {left: 'IT-07', right: 'IT-02', 'left-arrow': 'IT-02'};
  const table = {
    'AN-01': ['CH-01', 'idle', 0], 'AN-02': ['CH-01', 'walk', 0], 'AN-03': ['CH-01', 'jump', 0.4],
    'AN-04': ['CH-01', 'strike_right_punch_a', CONTACT.punch],
    'AN-05': ['CH-01', 'strike_left_thrust_a', CONTACT.thrust, {left: 'IT-03'}],
    'AN-06': ['CH-01', 'strike_both_swing_thrust', CONTACT.swing, {left: 'IT-03', right: 'IT-04'}],
    'AN-07': ['CH-01', 'bow_hold_back', 0.5, bow], 'AN-08': ['CH-01', 'bow_drawn_back', 0.5, bow],
    'AN-10': ['CH-01', 'sit', 0], 'AN-11': ['CH-01', 'gather', 0], 'AN-12': ['CH-01', 'hammer', 0, {tool: 'hammer'}],
    'AN-13': ['CH-01', 'reach', 0.5], 'AN-14': ['CH-01', 'eat', 0.5], 'AN-15': ['CH-06', 'spit', 0.5],
    'AN-16': ['CH-08', 'death', 0.5],
  };
  for (const body of BODIES) table[body] = [body, 'idle', 0];
  return Object.fromEntries(Object.entries(table).map(([id, [body, clip, time, selections = {}]]) =>
    [id, {obligation: id, body, clip, time, layers: worn(d, selections)}]));
}

function clipSeconds(d, clip) {
  return (d.library.clips[clip] ?? d.bow.clips[clip]).seconds;
}

/**
 * Requires one recorded rig page row to show the expected state. The page metas, the rig metas, the layers that are
 * actually visible in the scene, the selectors and the status line must agree with each other and the expectation.
 */
function expectPage(d, row, expected) {
  const fail = detail => need(false, 'RIG_PAGE', row.label + ': ' + detail + ' '
    + JSON.stringify({...row, failures: undefined, selected: undefined}));
  if (!row.open || row.pages !== 1) fail('not open');
  const layers = expected.layers.join(','), facing = expected.facing ?? 1, playing = expected.playing ?? false;
  if (row.obligation !== expected.obligation) fail('obligation');
  if (row.body !== expected.body || row.rig.body !== expected.body || row.selected.Body !== expected.body) fail('body');
  if (row.clip !== expected.clip || row.rig.clip !== expected.clip || row.selected.Animation !== expected.clip) {
    fail('clip');
  }
  if (Math.abs(row.time - expected.time) > 1e-6 || row.rig.time !== row.time) fail('time');
  if (row.layers !== layers || row.rig.layers !== layers || row.rig.shown.join(',') !== layers
    || row.rig.drawable.join(',') !== layers) fail('layers');
  if (row.rig.facing !== facing || row.selected.Facing !== (facing === 1 ? 'Right' : 'Left')) fail('facing');
  if (row.playing !== playing || row.stepDisabled !== playing
    || row.play !== (playing ? 'Pause preview' : 'Play preview')) fail('transport');
  const line = [expected.obligation, expected.body, expected.clip, row.time.toFixed(3) + ' s of '
    + clipSeconds(d, expected.clip).toFixed(3) + ' s'].join(' · ');
  if (row.line !== line) fail('status line');
  if (row.layout.width > row.layout.room || row.layout.line > row.layout.column) fail('status line covers controls');
  if (row.rig.top < row.layout.line) fail('figure above the page');
  if ((row.error ?? null) !== (expected.error ?? null)) fail('error');
}

/** Requires a recorded fault row: no rig page, and the named diagnostic of the selected obligation is visible. */
function expectFault(row, obligation, diagnostic) {
  need(row.open === false && row.pages === 0 && row.failuresVisible === true && row.recheck === true
    && row.failures.includes(obligation + ': ' + diagnostic)
    && row.status === 'Error — ' + obligation + '; choose Recheck resources', 'RIG_FAULT',
  row.label + ' expected ' + diagnostic + ' got ' + JSON.stringify({...row, failures: row.failures.slice(-240)}));
}

function near(left, right, names, tolerance = 0.002) {
  return names.every(name => Math.abs(left[name] - right[name]) <= tolerance);
}

function rowOf(result, label) {
  const found = result.rows.filter(row => row.label === label);
  need(found.length === 1, 'RIG_PROBE_ROW', label + ' ' + found.length);
  return found[0];
}

const DUPLICATE_KEY = Buffer.from('{"id":"locomotion-melee","id":"locomotion-melee"}');

/** A content document with one change, as the bytes of an injected fault. */
function changed(value, mutate) {
  const copy = structuredClone(value);
  mutate(copy);
  return Buffer.from(JSON.stringify(copy, null, 2) + '\n');
}

// A fault is [label, obligation, content file, replacement bytes or null to delete the file, expected diagnostic].
function faultFiles(list) {
  return Object.fromEntries(list.filter(fault => fault[3] !== null).map(fault => [fault[0] + '.bin', fault[3]]));
}

function faultScript(list) {
  return JSON.stringify(list.map(([label, obligation, file, replacement]) =>
    [label, obligation, file.slice('src/godot-game/'.length), replacement === null ? '' : label + '.bin']));
}

function expectFaults(d, result, list) {
  for (const [label, obligation, , , diagnostic] of list) {
    expectFault(rowOf(result, 'fault ' + label), obligation, diagnostic);
    expectPage(d, rowOf(result, 'restored ' + label), defaults(d)[obligation]);
  }
  return list.map(([label, obligation, file, , diagnostic]) => ({label, obligation, file, diagnostic}));
}

function meleeFaults(d) {
  const library = LIBRARY.slice('src/godot-game/'.length);
  return [
    ['library-duplicate-key', 'AN-06', LIBRARY, DUPLICATE_KEY, library + ' — CHARACTER_DUPLICATE_KEY'],
    ['library-missing', 'AN-04', LIBRARY, null, library + ' — ANIMATION_MISSING ' + library],
    ['library-other-id', 'AN-05', LIBRARY, changed(d.library, doc => { doc.id = 'other'; }),
      library + ' — CHARACTER_DEFINITION_ID'],
    ['library-without-clips', 'AN-01', LIBRARY, changed(d.library, doc => { delete doc.clips; }),
      library + ' — RIG_CLIPS_DECLARED locomotion-melee'],
    ['library-undelivered-clip', 'AN-06', LIBRARY,
      changed(d.library, doc => { doc.clips.strike_kick = {seconds: 1, loop: false}; }),
      'assets/characters/rig/ch01.tscn — RIG_CLIP_UNDECLARED strike_kick'],
  ];
}

/** Every pair of hand items with each of its blows: [right, left, clip]. */
function combinations(d) {
  return handItems(d).flatMap(right => handItems(d).flatMap(left => strikeClips(d, right, left)
    .map(clip => [right, left, clip])));
}

function meleeScript(d) {
  const combos = combinations(d);
  return String.raw`
const BODIES := ${JSON.stringify(BODIES)}
const COMBOS := ${JSON.stringify(combos)}
const FAULTS := ${faultScript(meleeFaults(d))}

func run() -> void:
  for id in ["AN-01", "AN-02", "AN-03", "AN-04", "AN-05", "AN-06"]:
    await open(id)
    snap("default " + id, {"animations": options("Animation"), "bodies": options("Body")})
  # Every body delivers every clip; the page keeps the clip, the time and the weapons through the swap.
  for body in BODIES:
    pick("Body", body)
    var player: AnimationPlayer = page().get_node("Rig/Clips")
    var clips := {}
    for clip in player.get_animation_list():
      var animation := player.get_animation(clip)
      clips[clip] = {"seconds": snappedf(animation.length, 0.0001),
        "loop": animation.loop_mode == Animation.LOOP_LINEAR}
    snap("body " + body, {"clips": clips})
  # The page has room for the highest blow, leap and shot of every body with each weapon in its hands.
  for body in BODIES:
    pick("Body", body)
    var reach := {}
    for clip in ["strike_left_swing_b", "strike_right_swing_b", "jump", "bow_hold_back"]:
      pick("Animation", clip)
      var rig: Node2D = page().get_node("Rig")
      var highest := INF
      for index in 12:
        highest = minf(highest, top(rig, true))
        press("Step")
      reach[clip] = highest
    snap("reach " + body, {"reach": reach})
  pick("Body", "CH-01")
  press("Reset")
  # Every hand combination poses its own strike clip with each item in its logical hand.
  for combo in COMBOS:
    press("Reset")
    pick("right", combo[0])
    pick("left", combo[1])
    pick("Animation", combo[2])
    var rest := bones(page().get_node("Rig"))
    for i in 10:
      press("Step")
    snap(" ".join(["hands"] + combo), {"rest": rest, "windup": bones(page().get_node("Rig"))})
  pick("Facing", "Left")
  snap("facing left")
  press("Reset")
  snap("reset")
  await faults(FAULTS)
  # The animation tree of every body keeps the legs on the walk cycle while the arms strike.
  for body in BODIES:
    var reference := mount(body)
    var rig := mount(body)
    var strike := clip_bones(reference, "strike_both_swing_thrust", 0.21)
    var note := {"strike": strike, "walk": [], "mixed": [], "plain": []}
    for phase in [0.1, 0.6]:
      note["walk"].append(clip_bones(reference, "walk", phase))
      note["plain"].append(tree_bones(rig, {"Loco": "move"}, {"Gait/blend_position": 0.0,
        "GaitSeek/seek_request": phase, "UpperMix/blend_amount": 0.0}))
      note["mixed"].append(tree_bones(rig, {"Loco": "move", "Act": "strike_both_swing_thrust"},
        {"Gait/blend_position": 0.0, "GaitSeek/seek_request": phase, "ActSeek/seek_request": 0.21,
        "UpperMix/blend_amount": 1.0}))
    notes["tree " + body] = note
    reference.queue_free()
    rig.queue_free()
`;
}

function meleeObservation(d, result) {
  const table = defaults(d), animations = [...Object.keys(d.library.clips), ...BOW_CLIPS].sort();
  for (const id of d.library.obligations) {
    const row = rowOf(result, 'default ' + id);
    expectPage(d, row, table[id]);
    need(equal(row.animations, animations) && equal(row.bodies, BODIES), 'RIG_PAGE_CHOICES', id);
  }
  const declared = {...d.library.clips, ...d.bow.clips, RESET: {seconds: 0.001, loop: false}};
  for (const body of BODIES) {
    const row = rowOf(result, 'body ' + body);
    expectPage(d, row, {...table['AN-06'], body});
    need(equal(Object.keys(row.clips).sort(), Object.keys(declared).sort())
      && Object.entries(row.clips).every(([name, clip]) => equal(clip, declared[name])), 'RIG_BODY_CLIPS', body);
    const {reach, layout} = rowOf(result, 'reach ' + body);
    need(Object.values(reach).every(highest => highest >= layout.line), 'RIG_PAGE_REACH', body + ' '
      + JSON.stringify(reach));
  }
  const moved = (row, names) => names.some(name => Math.abs(row.windup[name] - row.rest[name]) > 0.05);
  let last;
  const base = table['AN-06'];
  for (const [right, left, clip] of combinations(d)) {
    const row = rowOf(result, ['hands', right, left, clip].join(' ')), [, hand] = clip.split('_');
    const selections = {...(left === 'Empty' ? {} : {left}), ...(right === 'Empty' ? {} : {right})};
    last = {...base, clip, time: (clip === base.clip ? base.time : 0) + 0.5, layers: worn(d, selections)};
    expectPage(d, row, last);
    need(hand === 'left' || moved(row, FRONT_ARM), 'RIG_STRIKE_FRONT_ARM', row.label);
    need(hand === 'right' || moved(row, BACK_ARM), 'RIG_STRIKE_BACK_ARM', row.label);
  }
  expectPage(d, rowOf(result, 'facing left'), {...last, facing: -1});
  expectPage(d, rowOf(result, 'reset'), table['AN-06']);
  const faults = expectFaults(d, result, meleeFaults(d));
  for (const body of BODIES) {
    const note = result.notes['tree ' + body];
    need(note !== undefined && !near(note.walk[0], note.walk[1], LEGS), 'RIG_TREE_WALK', body);
    for (const index of [0, 1]) {
      need(near(note.plain[index], note.walk[index], [...LEGS, ...UPPER]), 'RIG_TREE_PLAIN_WALK', body + ' ' + index);
      need(near(note.mixed[index], note.walk[index], LEGS), 'RIG_TREE_STRIDE_UNDER_STRIKE', body + ' ' + index);
      need(near(note.mixed[index], note.strike, UPPER), 'RIG_TREE_STRIKE_OVER_STRIDE', body + ' ' + index);
    }
    need(!near(note.strike, note.walk[0], UPPER), 'RIG_TREE_STRIKE_POSE', body);
  }
  return {pages: d.library.obligations.length, bodies: BODIES.length, clipsPerBody: Object.keys(declared).length,
    handCombinations: handItems(d).length ** 2, blows: combinations(d).length,
    treeBodies: BODIES.length, faults, rows: result.rows.length};
}

async function melee(context) {
  const before = fingerprint();
  write(context.directory, 'animation-inputs.json', before);
  const d = delivery();
  const negative = [...controls(d, validateBodies, BODY_CONTROLS), ...controls(d, validateLibrary, LIBRARY_CONTROLS)];
  write(context.directory, 'animation-controls.json', negative);
  await strictBuild(context, 'animation-strict-build');
  const result = await probe(context, 'animation', meleeScript(d), faultFiles(meleeFaults(d)));
  write(context.directory, 'animation-native.json', result);
  const observation = {...meleeObservation(d, result), negativeControls: negative.length};
  observation.compiled = await compiled(context, 'animation-compiled', ['--filter-class', '*RigMotionTests',
    '--filter-class', '*RigLegsTests', '--filter-class', '*RigFightTests'], 40);
  write(context.directory, 'animation-observation.json', observation);
  need(equal(before, fingerprint()), 'ANIMATION_INPUT_CHANGED');
  return observation;
}

function replacementFaults(d) {
  const library = LIBRARY.slice('src/godot-game/'.length), scene = 'assets/characters/rig/ch06.tscn';
  const pack = 'content/packs/bodies-c.json', file = CONTENT + 'packs/bodies-c.json';
  return [
    ['pack-missing', 'CH-06', file, null, pack + ' — RIG_BODIES_MISSING c'],
    ['pack-stale-scene-hash', 'CH-06', file,
      changed(d.packs.c, doc => { doc.bodies[0].scene.sha256 = '0'.repeat(64); }),
      scene + ' — RIG_SCENE_HASH ' + scene],
    ['pack-scene-outside-folder', 'CH-07', file,
      changed(d.packs.c, doc => { doc.bodies[1].scene.path = 'res://assets/common/ch07.tscn'; }),
      pack + ' — RIG_SCENE_PATH CH-07'],
    ['pack-scene-absent', 'CH-07', file,
      changed(d.packs.c, doc => { doc.bodies[1].scene.path = 'res://assets/characters/rig/ch09.tscn'; }),
      'assets/characters/rig/ch09.tscn — RIG_SCENE_MISSING assets/characters/rig/ch09.tscn'],
    ['pack-body-undeclared', 'CH-06', file, changed(d.packs.c, doc => { doc.bodies.shift(); }),
      pack + ' — RIG_BODY_UNDECLARED CH-06'],
    ['library-duplicate-key', 'AN-08', LIBRARY, DUPLICATE_KEY, library + ' — CHARACTER_DUPLICATE_KEY'],
  ];
}

function replacementScript(d) {
  return String.raw`
const FAULTS := ${faultScript(replacementFaults(d))}

func run() -> void:
  await open("AN-08")
  snap("default")
  # Empty arrow hand, the replacement stack and the fallback after the bow leaves the hand.
  pick("left-arrow", "Empty")
  snap("empty arrow hand")
  pick("right", "Empty")
  snap("no arrow stack")
  pick("right", "IT-02")
  pick("left-arrow", "IT-02")
  snap("replacement stack", {"arrowLocked": page().get_node("Controls/Slots/left-arrow/Select").disabled})
  # Taking the bow out of the hand hides the nocked arrow and locks its selector, which keeps its choice.
  pick("left", "Empty")
  snap("bow removed", {"arrowLocked": page().get_node("Controls/Slots/left-arrow/Select").disabled})
  pick("right", "IT-03")
  pick("Animation", "strike_right_thrust_a")
  snap("fallback melee")
  pick("right", "Empty")
  pick("Animation", "strike_right_punch_a")
  snap("fallback fists")
  press("Reset")
  snap("reset")
  # Replacing the body, the facing and the time keeps everything else that is selected.
  pick("Body", "CH-07")
  snap("body replaced")
  pick("Facing", "Left")
  snap("facing replaced")
  press("Step")
  snap("stepped")
  press("Play")
  for i in 4:
    await process_frame
  snap("playing")
  press("Play")
  snap("paused")
  for i in 4:
    await process_frame
  snap("still paused")
  press("Reset")
  snap("reset keeps body")
  await open("AN-04")
  snap("other page")
  await open("AN-08")
  snap("reopened")
  # A body that cannot load leaves the current body on the page and names the cause.
  inject("content/packs/bodies-c.json", "")
  pick("Body", "CH-06")
  snap("failed body swap")
  restore("content/packs/bodies-c.json")
  pick("Body", "CH-06")
  snap("body swap after restore")
  # No match, a definition error, loading and recovery through Recheck.
  await search("no-such-character")
  snap("empty", {"metadata": hub.get_node("Shell/Workspace/Preview/Metadata").text,
    "rows": hub.get_node(BROWSER + "Resources").item_count})
  await search("")
  await open("AN-08")
  snap("populated")
  inject("content/animation/locomotion-melee.json", "library-duplicate-key.bin")
  await open("AN-08")
  snap("error")
  restore("content/animation/locomotion-melee.json")
  hub.get_node("Shell/Toolbar/Recheck").pressed.emit()
  snap("loading", {"cancel": not hub.get_node("Shell/Toolbar/Cancel").disabled})
  await loaded()
  await process_frame
  snap("rechecked")
  await faults(FAULTS)
`;
}

function replacementObservation(d, result) {
  const table = defaults(d), base = table['AN-08'], row = label => rowOf(result, label);
  expectPage(d, row('default'), base);
  expectPage(d, row('empty arrow hand'), {...base, layers: worn(d, {left: 'IT-07', right: 'IT-02'})});
  expectPage(d, row('no arrow stack'), {...base, layers: worn(d, {left: 'IT-07'})});
  expectPage(d, row('replacement stack'), base);
  expectPage(d, row('bow removed'), {...base, layers: worn(d, {right: 'IT-02'})});
  need(row('replacement stack').arrowLocked === false && row('bow removed').arrowLocked === true
    && row('bow removed').selected['left-arrow'] === 'IT-02', 'RIG_PAGE_NOCK',
    JSON.stringify(row('bow removed').selected));
  expectPage(d, row('fallback melee'),
    {...base, clip: 'strike_right_thrust_a', time: 0, layers: worn(d, {right: 'IT-03'})});
  expectPage(d, row('fallback fists'), {...base, clip: 'strike_right_punch_a', time: 0, layers: []});
  expectPage(d, row('reset'), base);
  const replaced = {...base, body: 'CH-07'}, turned = {...replaced, facing: -1};
  expectPage(d, row('body replaced'), replaced);
  expectPage(d, row('facing replaced'), turned);
  expectPage(d, row('stepped'), {...turned, time: 0.55});
  const playing = row('playing'), paused = row('paused');
  expectPage(d, playing, {...turned, time: playing.time, playing: true});
  need(playing.time !== 0.55 && playing.time >= 0 && playing.time < 1, 'RIG_TRANSPORT_PLAY', String(playing.time));
  expectPage(d, paused, {...turned, time: paused.time});
  expectPage(d, row('still paused'), {...turned, time: paused.time});
  expectPage(d, row('reset keeps body'), replaced);
  expectPage(d, row('other page'), table['AN-04']);
  expectPage(d, row('reopened'), base);
  const failure = 'CH-06: RIG_BODIES_MISSING c';
  expectPage(d, row('failed body swap'), {...base, error: failure});
  expectPage(d, row('body swap after restore'), {...base, body: 'CH-06'});
  const empty = row('empty');
  need(empty.open === false && empty.pages === 0 && empty.rows === 0
    && empty.status === 'Unavailable — choose a matching resource'
    && empty.metadata.includes('No validated definition'), 'RIG_STATE_EMPTY', JSON.stringify(empty));
  expectPage(d, row('populated'), base);
  expectFault(row('error'), 'AN-08', 'content/animation/locomotion-melee.json — CHARACTER_DUPLICATE_KEY');
  const loading = row('loading'), rechecked = row('rechecked');
  need(loading.status.startsWith('Loading ') && loading.cancel === true, 'RIG_STATE_LOADING', JSON.stringify(loading));
  expectPage(d, rechecked, base);
  need(!rechecked.failures.includes('CHARACTER_DUPLICATE_KEY'), 'RIG_STATE_RECOVERED', rechecked.failures.slice(-240));
  const faults = expectFaults(d, result, replacementFaults(d));
  return {states: ['empty', 'populated', 'error', 'loading', 'rechecked'], faults, rows: result.rows.length};
}

async function replacement(context) {
  const before = fingerprint();
  write(context.directory, 'animation-inputs.json', before);
  const d = delivery();
  const negative = controls(d, validateBodies, BODY_CONTROLS);
  write(context.directory, 'animation-controls.json', negative);
  await strictBuild(context, 'animation-strict-build');
  const result = await probe(context, 'animation', replacementScript(d), faultFiles(replacementFaults(d)));
  write(context.directory, 'animation-native.json', result);
  const observation = {...replacementObservation(d, result), negativeControls: negative.length};
  observation.compiled = await compiled(context, 'animation-compiled', ['--filter-method',
    '*RigFightTests.Strike_ChoosesTheHand', '--filter-method', '*RigBowTests.*'], 10);
  write(context.directory, 'animation-observation.json', observation);
  need(equal(before, fingerprint()), 'ANIMATION_INPUT_CHANGED');
  return observation;
}

const EVIDENCE = ['animation-inputs.json', 'animation-controls.json', 'animation-assemblies.json',
  'animation-native.json', 'animation-observation.json', 'animation-strict-build.command.json',
  'animation-native-run.command.json', 'compiled/tests.xml', 'result.json'];

runner.registerCase('animation.melee', {
  group: 'characters', title: 'Concurrent authored lower locomotion and upper weighted melee', importance: 'Critical',
  rationale: 'Stopping stride or misidentifying equipment breaks required concurrent presentation',
  needsGameWindow: false, runGroup: 'G0', order: 50, requirements: ['ASSET-02', 'ASSET-03'],
  acceptance: ['AC-04', 'AC-06', 'AC-19'],
  setup: 'Strict current build, the generated rig scenes and documents, and the real inspection hub in an owned '
    + 'headless copy of the game project',
  actions: ['Check the body documents and the clip library against the eight rig scenes, with negative controls',
    'Open AN-01 to AN-06 in the hub, swap all eight bodies and pose every hand combination of the melee weapons',
    'Blend a strike over the walk cycle in the animation tree of every body',
    'Inject five clip library faults in the owned copy and run the compiled rig motion tests'],
  expected: 'Every body delivers every declared clip; each hand combination poses its own strike clip with each '
    + 'weapon in its logical hand; the legs keep the walk cycle under the strike; every fault is named on the page',
  reset: 'Restore each injected fault in the owned copy and close the hub; no game window, sound or real input',
  evidence: EVIDENCE,
}, melee);
runner.registerCase('animation.replacement', {
  group: 'characters', title: 'Independent current character replacement and visible definition errors',
  importance: 'Critical',
  rationale: 'Obsolete selections or invisible required-resource failures break live inspection integrity',
  needsGameWindow: false, runGroup: 'G0', order: 51, requirements: ['ASSET-02', 'ASSET-03'],
  acceptance: ['AC-04', 'AC-06', 'AC-16', 'AC-19'],
  setup: 'Strict current build and the real inspection hub in an owned headless copy of the game project',
  actions: ['Open AN-08; empty the arrow hand, remove and replace the arrow stack, then fall back to a knife and to '
    + 'fists', 'Replace the body, the facing and the time; play, pause, reset and reopen the page',
  'Swap to a body whose document is missing, then restore it',
  'Search for no match, duplicate a library key, recheck, and inject five body document faults'],
  expected: 'Only the selected layers stay on the rig after each replacement; a failed body swap keeps the current '
    + 'body and names the cause; each definition fault closes the page with its named diagnostic and the page '
    + 'reopens after the file is restored',
  reset: 'Restore each injected fault in the owned copy and close the hub; no game window',
  evidence: EVIDENCE,
}, replacement);

module.exports = {
  INPUTS, files, fingerprint, BODIES, PACKS, BOW_CLIPS, PENDING, LEGS, UPPER, BACK_ARM, FRONT_ARM, CONTENT, ICONS, LIBRARY,
  BOW, FITS, HUB_DRIVER, sceneFacts, delivery, worn, bindings, validateBodies, BODY_CONTROLS, validateLibrary,
  LIBRARY_CONTROLS, controls, probe, strictBuild, compiled, defaults, expectPage, expectFault, expectFaults,
  faultFiles, faultScript, changed, near, rowOf, strikeClips, meleeWeapons, handItems, isolated,
};
