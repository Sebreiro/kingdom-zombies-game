'use strict';
// The bow and the work clips of the delivered rigs: `animation.bow` and `animation.work-special`.
// Both cases reuse the document readers, the hub probe and the fault controls of animation.cjs.
const equal = require('node:util').isDeepStrictEqual;
const runner = require('../check.cjs');
const {ROOT, bytes, document, write, need} = require('../content.cjs');
const rig = require('./animation.cjs');
const {IMAGE_HELPERS} = require('../case-support.cjs');

const {BODIES, BOW_CLIPS, CONTENT, LIBRARY, BOW, LEGS, UPPER, BACK_ARM, FRONT_ARM} = rig;
const RUNTIME = 'src/godot-game/foundation/rig/';
const WORK = CONTENT + 'animation/work-special.json';

function files() {
  return [...rig.files(), 'tools/phase4/cases/bow-work.cjs', RUNTIME + 'RigBow.cs', RUNTIME + 'RigNames.cs',
    RUNTIME + 'RigMotion.cs'];
}

function fingerprint() {
  return rig.fingerprint(files());
}

/** The rig delivery plus the bow constants of the runtime source, so the document can be held to them. */
function delivery() {
  const constant = (file, name) => {
    const source = bytes(ROOT, RUNTIME + file).toString('utf8');
    const found = new RegExp('const double ' + name + ' = ([0-9.]+);').exec(source);
    need(found !== null, 'BOW_RUNTIME_SOURCE', name);
    return Number(found[1]);
  };
  return {...rig.delivery(), work: document(ROOT, WORK), runtime: {
    prepareSeconds: constant('RigBow.cs', 'WatchMilliseconds') / 1000,
    releaseSeconds: constant('RigBow.cs', 'SnapMilliseconds') / 1000,
    nockFraction: constant('RigBow.cs', 'NockFraction'), aimLimitDegrees: constant('RigNames.cs', 'AimLimitDegrees'),
  }};
}

function layerNames(scene, slot, item) {
  return scene.layers.filter(layer => layer.slot === slot && layer.item === item).map(layer => layer.name);
}

/** The bow document: timing, aim range, both hands, the nocked arrow and the five stages of the draw of every body. */
function validateBow(d) {
  const doc = d.bow;
  need(doc.id === 'bow' && doc.kind === 'rig-bow' && doc.schemaVersion === 1 && doc.version === 1
    && equal(doc.obligations, ['AN-07', 'AN-08']), 'BOW_ID');
  need(equal(doc.acceptance, rig.PENDING), 'BOW_FALSE_ACCEPTANCE');
  need(doc.prepareSeconds === 0.75 && doc.releaseSeconds === 0.045 && doc.nockFraction === 0.42
    && doc.clock === 'explicit-elapsed-only', 'BOW_TIMING');
  need(doc.prepareSeconds === d.runtime.prepareSeconds && doc.releaseSeconds === d.runtime.releaseSeconds
    && doc.nockFraction === d.runtime.nockFraction, 'BOW_RUNTIME_TIMING');
  const limit = Math.round(d.runtime.aimLimitDegrees * Math.PI / 180 * 1000) / 1000;
  need(equal(doc.aimRangeRadians, [-limit, limit]) && limit === 1.571, 'BOW_AIM_RANGE');
  const attack = d.combat.attacks.find(row => row.itemRef === 'IT-07');
  const arrow = d.combat.projectiles.find(row => row.projectileId === attack?.projectile);
  need(attack !== undefined && arrow !== undefined && doc.releaseSound === attack.releaseSound
    && doc.impactSound === attack.impactSound && doc.recoverable === arrow.recoverable && doc.recoverable === false
    && doc.fallback === 'usable-melee-then-fists', 'BOW_COMBAT');
  need(equal(Object.keys(doc.clips ?? {}).sort(), [...BOW_CLIPS].sort()), 'BOW_CLIPS');
  for (const body of BODIES) {
    const scene = d.scenes[body];
    for (const clip of BOW_CLIPS) {
      need(equal(scene.clips[clip], doc.clips[clip]) && equal(doc.clips[clip], {seconds: 1, loop: false}),
        'BOW_CLIP_SCENE', body + ' ' + clip);
    }
    need(equal(layerNames(scene, 'left', 'IT-07'), ['HeldBack_IT07', 'HeldBack_String'])
      && equal(layerNames(scene, 'right', 'IT-07'), ['HeldFront_IT07', 'HeldFront_String'])
      && equal(layerNames(scene, 'left-arrow', d.fits.props.nockedArrow), ['HeldBack_Arrow'])
      && equal(layerNames(scene, 'right-arrow', d.fits.props.nockedArrow), ['HeldFront_Arrow']), 'BOW_LAYERS', body);
  }
  need(equal(doc.hands, {left: 'bow_back', right: 'bow_front'})
    && equal(doc.tree, {inputs: ['bow_front', 'bow_back'], draw: ['BowFront', 'BowBack'], seek: 'ActSeek',
      mix: 'UpperMix', wholeBody: {draw: ['FullBowFront', 'FullBowBack'], seek: 'FullSeek', mix: 'FullMix'},
      stages: {hold: 0, draw_1: 0.25, draw_2: 0.5, draw_3: 0.75, drawn: 1}})
    && doc.tree.inputs.every(input => d.library.tree.upperBody.inputs.includes(input)), 'BOW_HANDS');
  rig.bindings(d, doc.bindings, [CONTENT + 'config/items.json', CONTENT + 'config/combat.json',
    ...Object.keys(rig.PACKS).map(pack => CONTENT + 'packs/bodies-' + pack + '.json')], 'BOW_BINDING');
}

const BOW_CONTROLS = [
  ['other-document', d => { d.bow.kind = 'pixel-bow'; }, 'BOW_ID'],
  ['false-acceptance', d => { d.bow.acceptance.humanApproval = 'yes'; }, 'BOW_FALSE_ACCEPTANCE'],
  ['slow-prepare', d => { d.bow.prepareSeconds = 1.4; }, 'BOW_TIMING'],
  ['runtime-nocks-later', d => { d.runtime.nockFraction = 0.6; }, 'BOW_RUNTIME_TIMING'],
  ['narrow-aim', d => { d.bow.aimRangeRadians = [-1, 1]; }, 'BOW_AIM_RANGE'],
  ['runtime-aim-limit', d => { d.runtime.aimLimitDegrees = 60; }, 'BOW_AIM_RANGE'],
  ['other-release-sound', d => { d.bow.releaseSound = 'AU-03'; }, 'BOW_COMBAT'],
  ['recoverable-arrow', d => { d.bow.recoverable = true; }, 'BOW_COMBAT'],
  ['missing-clip', d => { delete d.bow.clips.bow_drawn_front; }, 'BOW_CLIPS'],
  ['clip-missing-in-one-body', d => { delete d.scenes['CH-07'].clips.bow_hold_back; }, 'BOW_CLIP_SCENE'],
  ['string-missing-in-one-body', d => {
    d.scenes['CH-04'].layers.find(layer => layer.name === 'HeldBack_String').item = 'IT-06';
  }, 'BOW_LAYERS'],
  ['arrow-without-nock-slot', d => {
    d.scenes['CH-02'].layers.find(layer => layer.name === 'HeldFront_Arrow').slot = 'right';
  }, 'BOW_LAYERS'],
  ['other-ammunition', d => { d.fits.props.nockedArrow = 'IT-03'; }, 'BOW_LAYERS'],
  ['swapped-hands', d => { d.bow.hands = {left: 'bow_front', right: 'bow_back'}; }, 'BOW_HANDS'],
  ['stale-binding', d => { d.bow.bindings[0].sha256 = '0'.repeat(64); }, 'BOW_BINDING'],
];

const AIM_TIMES = [0, 0.25, 0.5, 0.75, 1];
// Each bow hand: the hub slot of the bow, the slot of the arrow stack, the hold and drawn clips, the hand measured.
const BOW_HANDS = [['left', 'right', 'bow_hold_back', 'bow_drawn_back', 'back'],
  ['right', 'left', 'bow_hold_front', 'bow_drawn_front', 'front']];

function bowFaults(d) {
  const bow = BOW.slice('src/godot-game/'.length);
  return [
    ['bow-missing', 'AN-07', BOW, null, bow + ' — BOW_MISSING ' + bow],
    ['bow-duplicate-key', 'AN-08', BOW, Buffer.from('{"id":"bow","id":"bow"}'), bow + ' — CHARACTER_DUPLICATE_KEY'],
    ['bow-other-id', 'AN-07', BOW, rig.changed(d.bow, doc => { doc.id = 'crossbow'; }),
      bow + ' — CHARACTER_DEFINITION_ID'],
    ['bow-without-clips', 'AN-08', BOW, rig.changed(d.bow, doc => { delete doc.clips; }),
      bow + ' — RIG_CLIPS_DECLARED bow'],
    ['bow-undelivered-clip', 'AN-07', BOW,
      rig.changed(d.bow, doc => { doc.clips.bow_hold_side = {seconds: 1, loop: false}; }),
      'assets/characters/rig/ch01.tscn — RIG_CLIP_UNDECLARED bow_hold_side'],
  ];
}

function bowScript(d) {
  return String.raw`
const BODIES := ${JSON.stringify(BODIES)}
const HANDS := ${JSON.stringify(BOW_HANDS)}
const TIMES := ${JSON.stringify(AIM_TIMES)}
const FAULTS := ${rig.faultScript(bowFaults(d))}

func run() -> void:
  await open("AN-08")
  snap("default AN-08")
  await open("AN-07")
  snap("default AN-07")
  # The bow in either hand: the arrow shows only with ammunition, and each clip sweeps the aim range.
  for hand in HANDS:
    press("Reset")
    for slot in ["left", "right", "left-arrow"]:
      pick(slot, "Empty")
    pick(hand[0], "IT-07")
    pick(hand[1], "IT-02")
    for clip in [hand[2], hand[3]]:
      pick("Animation", clip)
      snap("unloaded " + clip)
      pick(hand[0] + "-arrow", "IT-02")
      snap("nocked " + clip)
      for time in TIMES:
        step_to(time)
        snap("aim %s %.2f" % [clip, time], {"hands": hands(page().get_node("Rig"))})
      pick(hand[0] + "-arrow", "Empty")
  press("Reset")
  pick("Facing", "Left")
  snap("facing left")
  press("Reset")
  # Every body holds and draws the bow in either hand.
  for body in BODIES:
    pick("Body", body)
    for hand in HANDS:
      for clip in [hand[2], hand[3]]:
        pick("Animation", clip)
        step_to(0.5)
        snap("body %s %s" % [body, clip], {"hands": hands(page().get_node("Rig"))})
  await faults(FAULTS)
  # The animation tree of every body draws the bow over the walk cycle, blending the hold clip into the drawn clip.
  for body in BODIES:
    var reference := mount(body)
    var rig := mount(body)
    var note := {"walk": [clip_bones(reference, "walk", 0.1), clip_bones(reference, "walk", 0.6)]}
    for side in ["back", "front"]:
      note["hold " + side] = clip_bones(reference, "bow_hold_" + side, 0.5)
      note["drawn " + side] = clip_bones(reference, "bow_drawn_" + side, 0.5)
      var draws := [[0.0, 0.1], [1.0, 0.6], [0.5, 0.1]]
      for draw in draws:
        note["tree %s %.1f" % [side, draw[0]]] = tree_bones(rig, {"Loco": "move", "Act": "bow_" + side},
          {"Gait/blend_position": 0.0, "GaitSeek/seek_request": draw[1], "ActSeek/seek_request": 0.5,
          "BowFront/blend_position": draw[0], "BowBack/blend_position": draw[0], "UpperMix/blend_amount": 1.0})
    notes["tree " + body] = note
    reference.queue_free()
    rig.queue_free()
`;
}

function bowObservation(d, result) {
  const table = rig.defaults(d), base = table['AN-07'], row = label => rig.rowOf(result, label);
  rig.expectPage(d, row('default AN-07'), base);
  rig.expectPage(d, row('default AN-08'), table['AN-08']);
  const span = d.bow.aimRangeRadians[1] - d.bow.aimRangeRadians[0];
  for (const [hand, other, hold, drawn, key] of BOW_HANDS) {
    const held = {[hand]: 'IT-07', [other]: 'IT-02'}, nocked = {...held, [hand + '-arrow']: d.fits.props.nockedArrow};
    const aim = {};
    need(rig.worn(d, nocked).length === rig.worn(d, held).length + 1, 'BOW_NOCKED_LAYER', hand);
    for (const clip of [hold, drawn]) {
      const start = clip === base.clip ? base.time : 0;
      rig.expectPage(d, row('unloaded ' + clip), {...base, clip, time: start, layers: rig.worn(d, held)});
      rig.expectPage(d, row('nocked ' + clip), {...base, clip, time: start, layers: rig.worn(d, nocked)});
      aim[clip] = AIM_TIMES.map(time => {
        const at = row('aim ' + clip + ' ' + time.toFixed(2));
        rig.expectPage(d, at, {...base, clip, time, layers: rig.worn(d, nocked)});
        return at.hands;
      });
      const angles = aim[clip].map(hands => hands[key]);
      need(angles.every((angle, index) => index === 0 || angle < angles[index - 1] - 0.3)
        && Math.abs(angles[0] - angles[4] - span) < 0.5 && Math.abs(angles[2]) < 0.5, 'BOW_AIM_SWEEP',
      clip + ' ' + JSON.stringify(angles));
    }
    // A drawn bow points where it aims: the draw hand, the arrow and the bow hand lie on one line.
    const lines = aim[drawn].map(hands => Math.atan2(Math.sin(hands.line + (key === 'back' ? 0 : Math.PI)),
      Math.cos(hands.line + (key === 'back' ? 0 : Math.PI))));
    need(lines.every((line, index) => Math.abs(line - span * (0.5 - AIM_TIMES[index])) < 0.12), 'BOW_AIM_LINE',
      drawn + ' ' + JSON.stringify(lines));
    for (const index of AIM_TIMES.keys()) {
      need(Math.abs(aim[hold][index][key] - aim[drawn][index][key]) < 0.05
        && aim[drawn][index].apart > aim[hold][index].apart * 2, 'BOW_DRAW', hold + ' ' + index);
    }
  }
  rig.expectPage(d, row('facing left'), {...base, facing: -1});
  for (const body of BODIES) {
    for (const [, , hold, drawn] of BOW_HANDS) {
      const pair = [hold, drawn].map(clip => {
        const at = row('body ' + body + ' ' + clip);
        rig.expectPage(d, at, {...base, body, clip, time: 0.5});
        return at.hands;
      });
      need(pair[1].apart > pair[0].apart * 2, 'BOW_BODY_DRAW', body + ' ' + hold);
    }
  }
  const faults = rig.expectFaults(d, result, bowFaults(d));
  for (const body of BODIES) {
    const note = result.notes['tree ' + body];
    need(note !== undefined, 'BOW_TREE', body);
    // The draw hand is the hand that does not hold the bow.
    for (const [side, arm] of [['back', FRONT_ARM], ['front', BACK_ARM]]) {
      const hold = note['hold ' + side], drawn = note['drawn ' + side];
      const tree = draw => note['tree ' + side + ' ' + draw];
      need(!rig.near(hold, drawn, arm), 'BOW_TREE_CLIPS', body + ' ' + side);
      need(rig.near(tree('0.0'), hold, UPPER) && rig.near(tree('0.0'), note.walk[0], LEGS), 'BOW_TREE_HOLD',
        body + ' ' + side);
      need(rig.near(tree('1.0'), drawn, UPPER) && rig.near(tree('1.0'), note.walk[1], LEGS), 'BOW_TREE_DRAWN',
        body + ' ' + side);
      need(!rig.near(tree('0.5'), hold, arm) && !rig.near(tree('0.5'), drawn, arm)
        && rig.near(tree('0.5'), note.walk[0], LEGS), 'BOW_TREE_HALF_DRAW', body + ' ' + side);
    }
  }
  return {hands: BOW_HANDS.length, aimSamples: BOW_HANDS.length * 2 * AIM_TIMES.length, bodies: BODIES.length,
    treeBodies: BODIES.length, faults, rows: result.rows.length};
}

async function bowRun(context) {
  const before = fingerprint();
  write(context.directory, 'bow-inputs.json', before);
  const d = delivery();
  const negative = rig.controls(d, validateBow, BOW_CONTROLS);
  write(context.directory, 'bow-controls.json', negative);
  await rig.strictBuild(context, 'bow-strict-build');
  const result = await rig.probe(context, 'animation', bowScript(d), rig.faultFiles(bowFaults(d)));
  write(context.directory, 'animation-native.json', result);
  const observation = {...bowObservation(d, result), negativeControls: negative.length};
  observation.compiled = await rig.compiled(context, 'bow-compiled', ['--filter-class', '*RigBowTests',
    '--filter-class', '*SurvivorsBowTests'], 16);
  write(context.directory, 'animation-observation.json', observation);
  need(equal(before, fingerprint()), 'BOW_INPUT_CHANGED');
  return observation;
}

runner.registerCase('animation.bow', {
  group: 'characters', title: 'Actual walking bow aim, ammunition and fallback', importance: 'Critical',
  rationale: 'Invented ammunition or wrong logical hands breaks required combat presentation',
  needsGameWindow: false, runGroup: 'G0', order: 52, requirements: ['ASSET-02', 'ASSET-03'],
  acceptance: ['AC-04', 'AC-06', 'AC-24'],
  setup: 'Strict current build, the bow document, the runtime bow constants and the real inspection hub in an owned '
    + 'headless copy of the game project',
  actions: ['Check the bow document against the eight rig scenes, the combat configuration and the runtime constants, '
    + 'with negative controls',
  'Open AN-07 and AN-08; hold and draw the bow in either hand with and without the nocked arrow',
  'Step each bow clip across its length on the page and pose all four clips on every body',
  'Draw the bow over the walk cycle in the animation tree of every body',
  'Inject five bow document faults in the owned copy and run the compiled bow tests'],
  expected: 'The arrow layer shows only with ammunition on the hand that holds the bow; each clip sweeps the whole '
    + 'aim range; drawing pulls the hands apart on every body; the legs keep walking under the draw; every fault '
    + 'is named on the page',
  reset: 'Restore each injected fault in the owned copy and close the hub; no game window',
  evidence: ['bow-inputs.json', 'bow-controls.json', 'animation-assemblies.json', 'animation-native.json',
    'animation-observation.json', 'compiled/tests.xml', 'result.json'],
}, bowRun);

const WORK_CLIPS = {
  hammer: {seconds: 1, loop: true}, chop: {seconds: 1, loop: true}, carry: {seconds: 0.8, loop: true},
  reach: {seconds: 1, loop: false}, eat: {seconds: 1, loop: false}, spit: {seconds: 1, loop: false},
  sit: {seconds: 4, loop: true}, gather: {seconds: 2, loop: true}, forage: {seconds: 3, loop: true},
  death: {seconds: 1, loop: false},
};
const WORK_OBLIGATIONS = ['AN-10', 'AN-11', 'AN-12', 'AN-13', 'AN-14', 'AN-15', 'AN-16'];

/** The work clips of every body, the tool layers, and the kept work document held to the rig defaults. */
function validateWork(d) {
  const tree = d.library.tree ?? {}, upper = tree.upperBody?.inputs ?? [], full = tree.fullBody?.inputs ?? [];
  for (const [name, clip] of Object.entries(WORK_CLIPS)) {
    need(equal(d.library.clips[name], clip), 'WORK_CLIP', name);
    for (const body of BODIES) need(equal(d.scenes[body].clips[name], clip), 'WORK_CLIP_SCENE', body + ' ' + name);
  }
  need(['hammer', 'chop', 'carry', 'reach', 'eat', 'spit'].every(name => upper.includes(name))
    && ['sit', 'gather', 'forage', 'death'].every(name => full.includes(name) && !upper.includes(name)), 'WORK_TREE');
  need(equal(d.fits.props.tool, ['hammer', 'axe']), 'WORK_TOOLS');
  for (const body of BODIES) {
    need(d.fits.props.tool.every(tool => equal(layerNames(d.scenes[body], 'tool', tool), ['Tool_' + tool])),
      'WORK_TOOL_LAYER', body);
  }
  const table = rig.defaults(d);
  need(equal(d.work.obligations, WORK_OBLIGATIONS)
    && WORK_OBLIGATIONS.every(id => WORK_CLIPS[table[id]?.clip] !== undefined), 'WORK_OBLIGATIONS');
  for (const action of d.work.actions) {
    need(table[action.obligation]?.body === action.body, 'WORK_ACTION_BODY', action.id);
    need(action.tool === null || d.fits.props.tool.includes(action.tool), 'WORK_ACTION_TOOL', action.id);
  }
}

const WORK_CONTROLS = [
  ['carry-does-not-loop', d => { d.library.clips.carry.loop = false; }, 'WORK_CLIP'],
  ['spit-missing-in-one-body', d => { delete d.scenes['CH-06'].clips.spit; }, 'WORK_CLIP_SCENE'],
  ['sit-in-upper-body', d => { d.library.tree.upperBody.inputs.push('sit'); }, 'WORK_TREE'],
  ['eat-not-in-tree', d => {
    d.library.tree.upperBody.inputs = d.library.tree.upperBody.inputs.filter(name => name !== 'eat');
  }, 'WORK_TREE'],
  ['tool-as-inventory-item', d => { d.fits.props.tool = ['hammer', 'IT-04']; }, 'WORK_TOOLS'],
  ['axe-missing-in-one-body', d => {
    d.scenes['CH-03'].layers.find(layer => layer.name === 'Tool_axe').slot = 'right';
  }, 'WORK_TOOL_LAYER'],
  ['obligation-dropped', d => { d.work.obligations.pop(); }, 'WORK_OBLIGATIONS'],
  ['spit-on-the-survivor', d => { d.work.actions.find(action => action.id === 'Spit').body = 'CH-01'; },
    'WORK_ACTION_BODY'],
  ['unknown-tool', d => { d.work.actions.find(action => action.id === 'Chop').tool = 'saw'; }, 'WORK_ACTION_TOOL'],
];

function workFaults(d) {
  return [
    ['spitter-pack-missing', 'AN-15', CONTENT + 'packs/bodies-c.json', null,
      'content/packs/bodies-c.json — RIG_BODIES_MISSING c'],
    ['bloater-stale-scene', 'AN-16', CONTENT + 'packs/bodies-b.json',
      rig.changed(d.packs.b, doc => { doc.bodies[2].scene.sha256 = '0'.repeat(64); }),
      'assets/characters/rig/ch08.tscn — RIG_SCENE_HASH assets/characters/rig/ch08.tscn'],
    ['library-without-hammer', 'AN-12', LIBRARY, rig.changed(d.library, doc => { delete doc.clips.hammer; }),
      'assets/characters/rig/ch01.tscn — RIG_CLIP_UNDECLARED hammer'],
  ];
}

function workScript(d) {
  return String.raw`
const BODIES := ${JSON.stringify(BODIES)}
const CLIPS := ${JSON.stringify(Object.keys(WORK_CLIPS))}
const OBLIGATIONS := ${JSON.stringify(WORK_OBLIGATIONS)}
const FAULTS := ${rig.faultScript(workFaults(d))}

func run() -> void:
  for id in OBLIGATIONS:
    await open(id)
    snap("default " + id)
  # The tool is a prop of the work clip, not an inventory item: it follows the tool selector only.
  await open("AN-12")
  pick("tool", "axe")
  pick("Animation", "chop")
  snap("chop with axe")
  pick("tool", "Empty")
  snap("chop without tool")
  # Every body poses every work clip.
  await open("AN-10")
  for body in BODIES:
    pick("Body", body)
    pick("Animation", "idle")
    snap("idle " + body, {"bones": bones(page().get_node("Rig"))})
    for clip in CLIPS:
      pick("Animation", clip)
      step_to(0.5)
      snap("work %s %s" % [body, clip], {"bones": bones(page().get_node("Rig"))})
  await faults(FAULTS)
  # In the animation tree an upper body clip works over the walk cycle, a full body clip replaces it, and the walk
  # cycle returns when the work stops.
  for body in BODIES:
    var reference := mount(body)
    var rig := mount(body)
    var walk := {"Gait/blend_position": 0.0, "GaitSeek/seek_request": 0.1, "UpperMix/blend_amount": 0.0,
      "FullMix/blend_amount": 0.0}
    var note := {"walk": [clip_bones(reference, "walk", 0.1), clip_bones(reference, "walk", 0.6)],
      "hammer": clip_bones(reference, "hammer", 0.5), "sit": clip_bones(reference, "sit", 0.5)}
    var working := walk.duplicate()
    working.merge({"ActSeek/seek_request": 0.5, "UpperMix/blend_amount": 1.0}, true)
    note["working"] = tree_bones(rig, {"Loco": "move", "Act": "hammer"}, working)
    var seated := walk.duplicate()
    seated.merge({"FullSeek/seek_request": 0.5, "FullMix/blend_amount": 1.0}, true)
    note["seated"] = tree_bones(rig, {"Loco": "move", "Full": "sit"}, seated)
    var resumed := walk.duplicate()
    resumed.merge({"GaitSeek/seek_request": 0.6}, true)
    note["resumed"] = tree_bones(rig, {"Loco": "move"}, resumed)
    notes["tree " + body] = note
    reference.queue_free()
    rig.queue_free()
`;
}

function workObservation(d, result) {
  const table = rig.defaults(d), row = label => rig.rowOf(result, label);
  for (const id of WORK_OBLIGATIONS) rig.expectPage(d, row('default ' + id), table[id]);
  rig.expectPage(d, row('chop with axe'), {...table['AN-12'], clip: 'chop', time: 0, layers: ['Tool_axe']});
  rig.expectPage(d, row('chop without tool'), {...table['AN-12'], clip: 'chop', time: 0, layers: []});
  const upper = d.library.tree.upperBody.inputs, all = [...LEGS, ...UPPER];
  for (const body of BODIES) {
    const idle = row('idle ' + body);
    rig.expectPage(d, idle, {...table['AN-10'], body, clip: 'idle', time: 0});
    for (const clip of Object.keys(WORK_CLIPS)) {
      const at = row('work ' + body + ' ' + clip);
      rig.expectPage(d, at, {...table['AN-10'], body, clip, time: 0.5});
      need(!rig.near(at.bones, idle.bones, all, 0.05), 'WORK_POSE', body + ' ' + clip);
      // Sitting, gathering, foraging and dying bend the legs. Other work only shifts the weight of a standing body,
      // and the animation tree leaves the legs to locomotion when that body walks.
      need(upper.includes(clip) || !rig.near(at.bones, idle.bones, LEGS, 0.2), 'WORK_WHOLE_BODY', body + ' ' + clip);
    }
  }
  const faults = rig.expectFaults(d, result, workFaults(d));
  for (const body of BODIES) {
    const note = result.notes['tree ' + body];
    need(note !== undefined && !rig.near(note.walk[0], note.walk[1], LEGS), 'WORK_TREE_WALK', body);
    need(rig.near(note.working, note.hammer, UPPER) && rig.near(note.working, note.walk[0], LEGS),
      'WORK_TREE_UPPER', body);
    need(rig.near(note.seated, note.sit, all), 'WORK_TREE_FULL', body);
    need(rig.near(note.resumed, note.walk[1], all), 'WORK_TREE_RESUME', body);
  }
  return {pages: WORK_OBLIGATIONS.length, bodies: BODIES.length, clips: Object.keys(WORK_CLIPS).length,
    poses: BODIES.length * Object.keys(WORK_CLIPS).length, treeBodies: BODIES.length, faults,
    rows: result.rows.length};
}

// The kept work document: its effect components against the atlas pixels, its actions and the spit configuration.
const WORK_SOURCE = String.raw`import pathlib,sys,json
sys.dont_write_bytecode=True
from PIL import Image
${IMAGE_HELPERS}root=pathlib.Path(sys.argv[1])
pack=m.loads((root/'src/godot-game/game/content/animation/work-special.json').read_bytes())
atlas=Image.open(root/'src/godot-game/game/assets/characters/work-special.png').convert('RGBA')
for r in pack['components']:
 x,y,w,h=r['atlasRect']
 m.need(w>0 and h>0 and 0<=x and 0<=y and x+w<=atlas.width and y+h<=atlas.height,'WORK_COMPONENT_REGION '+r['key'])
 m.need(m.sha(atlas.crop((x,y,x+w,y+h)).tobytes())==r['rgbaSha256'] and r['rgbRetained'],'WORK_COMPONENT_PIXELS '+r['key'])
actions=['Sit','Stand','Gather','Put away','Build','Hammer','Repair','Chop','Pickup','Carry','Deliver','Stash','Equip','Eat',
 'Spit','Burst']
assert [c['id'] for c in pack['actions']]==actions
assert pack['obligations']==[f'AN-{i:02}' for i in range(10,17)]
combat=json.loads((root/'src/godot-game/game/content/config/combat.json').read_bytes())
spit=next(p for p in combat['projectiles'] if p['projectileId']=='spit')
for k,v in spit.items():assert pack['spit'][k]==v
assert pack['spit']['intervalSeconds']==next(a['intervalSeconds'] for a in combat['attacks'] if a['attackId']=='spitter.spit')
print(json.dumps({'components':len(pack['components']),'actions':len(pack['actions']),'atlasRgba':m.sha(atlas.tobytes()),
 'rgbRetained':True}))
`;

async function workRun(context) {
  const before = fingerprint();
  write(context.directory, 'work-inputs.json', before);
  const source = await runner.command(context, 'work-source', require('../python.cjs').PYTHON,
    ['-c', WORK_SOURCE, ROOT]);
  write(context.directory, 'work-source.json', JSON.parse(source.stdout));
  const d = delivery();
  const negative = rig.controls(d, validateWork, WORK_CONTROLS);
  write(context.directory, 'work-controls.json', negative);
  await rig.strictBuild(context, 'work-strict-build');
  const result = await rig.probe(context, 'animation', workScript(d), rig.faultFiles(workFaults(d)));
  write(context.directory, 'animation-native.json', result);
  const observation = {...workObservation(d, result), negativeControls: negative.length};
  observation.compiled = await rig.compiled(context, 'work-compiled', ['--filter-method',
    '*RigMotionTests.Work_ShowsTheCampAction', '--filter-method', '*RigMotionTests.Hands_EatAndReach',
    '--filter-method', '*RigMotionTests.Death_*'], 4);
  write(context.directory, 'animation-observation.json', observation);
  need(equal(before, fingerprint()), 'WORK_INPUT_CHANGED');
  return observation;
}

runner.registerCase('animation.work-special', {
  group: 'characters', title: 'Actual restrained work, food, mouth spit and cosmetic bloater actions',
  importance: 'High',
  rationale: 'Missing role/specialist actions or invented inventory/hazards misrepresent required game mechanics',
  needsGameWindow: false, runGroup: 'G0', order: 53, requirements: ['ASSET-02', 'ASSET-03'],
  acceptance: ['AC-04', 'AC-06', 'AC-24'],
  setup: 'Strict current build, the kept work document with its effect atlas, the clip library and the real '
    + 'inspection hub in an owned headless copy of the game project',
  actions: ['Check the work document against its atlas pixels and the spit configuration',
    'Check the work clips, the tool layers and the work actions against the eight rig scenes, with negative controls',
    'Open AN-10 to AN-16; swap the hammer for the axe; pose the ten work clips on every body',
    'Work over the walk cycle, sit and resume walking in the animation tree of every body',
    'Inject three faults in the owned copy and run the compiled work and death motion tests'],
  expected: 'Every body poses every work clip; work over the walk cycle leaves the legs to locomotion while '
    + 'sitting, gathering, foraging and dying move the whole body; the tool is a prop outside the '
    + 'inventory; the spitter and the bloater pages use their own bodies; every fault is named on the page',
  reset: 'Restore each injected fault in the owned copy and close the hub; no game window',
  evidence: ['work-inputs.json', 'work-source.json', 'work-controls.json', 'animation-assemblies.json',
    'animation-native.json', 'animation-observation.json', 'compiled/tests.xml', 'result.json'],
}, workRun);

module.exports = {files, fingerprint, delivery, validateBow, BOW_CONTROLS, validateWork, WORK_CONTROLS, bowRun,
  workRun};
