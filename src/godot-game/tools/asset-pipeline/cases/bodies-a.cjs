'use strict';
// `bodies.a-fit`: every worn and held item has its layers on every body. The fits document is checked against the
// eight rig scenes, and the real inspection hub wears each item on each body.
const equal = require('node:util').isDeepStrictEqual;
const runner = require('../check.cjs');
const {ROOT, bytes, hash, write, need} = require('../content.cjs');
const rig = require('./animation.cjs');

const {BODIES, CONTENT, ICONS} = rig;
const SLOTS = ['headwear', 'face', 'torso', 'legs', 'armor', 'gloves', 'boots', 'backpack', 'belt', 'cloak', 'left',
  'right'];
const WORN_SLOTS = SLOTS.filter(slot => slot !== 'left' && slot !== 'right');
// Items that are never worn or held: money, the pouch that only lives inside other storage, wood and metal scraps.
const UNFITTED = ['IT-01', 'IT-22', 'IT-27', 'IT-29'];
const CONFIG_SLOTS = {'either-logical-hand': 'hand', 'torso-clothing': 'torso', 'body-armor': 'armor'};
const PROPS = {tool: ['hammer', 'axe'], crown: ['crown'], nockedArrow: 'IT-02', expression: ['blink', 'strain', 'pain'],
  backpackFront: 'shown instead of the backpack layers while a bag clip holds the pack in front of the body'};
// The slot of an open pack in front of the body, which the bag clips show instead of the pack on the back.
const PACK_FRONT = 'backpack-front';
const HAND_SLOTS = ['left', 'right', 'left-arrow', 'right-arrow'];

function files() {
  return [...rig.files(), 'tools/phase4/cases/bodies-a.cjs'];
}

/** The isolated child environment; kept here because other cases take it from this module. */
function isolated() {
  return rig.isolated();
}

function position(scene, name) {
  return scene.layers.findIndex(layer => layer.name === name);
}

/** The fits document: every fitted item names the layers that every body really carries for it. */
function validateFits(d) {
  const doc = d.fits;
  need(doc.id === 'fits-a' && doc.kind === 'rig-layer-fits' && doc.schemaVersion === 1 && doc.version === 1, 'FIT_ID');
  need(equal(doc.acceptance, rig.PENDING), 'FIT_FALSE_ACCEPTANCE');
  need(equal(doc.bodies, BODIES), 'FIT_BODIES');
  need(equal(doc.slots, SLOTS), 'FIT_SLOTS');
  need(equal(doc.props, PROPS), 'FIT_PROPS');
  const configured = d.items.definitions.filter(item => !UNFITTED.includes(item.id));
  need(equal((doc.items ?? []).map(item => item.id), configured.map(item => item.id)), 'FIT_ITEM_ROSTER');
  for (const item of doc.items) {
    const config = configured.find(row => row.id === item.id);
    need(config.slot === null ? item.slot === 'hand' : item.slot === (CONFIG_SLOTS[config.slot] ?? config.slot),
      'FIT_ITEM_SLOT', item.id);
    need(item.slot === 'hand' || WORN_SLOTS.includes(item.slot), 'FIT_ITEM_SLOT', item.id);
    for (const body of BODIES) {
      const layers = d.scenes[body].layers.filter(layer => layer.item === item.id);
      need(layers.length > 0 && equal(layers.map(layer => layer.name), item.layers), 'FIT_ITEM_LAYERS',
        item.id + ' ' + body);
      need(layers.every(layer => layer.hidden && layer.skinned && layer.textured), 'FIT_LAYER_SKIN',
        item.id + ' ' + body);
      const slots = [...new Set(layers.map(layer => layer.slot))];
      need(item.slot === 'hand' ? slots.includes('left') && slots.includes('right')
        && slots.every(slot => HAND_SLOTS.includes(slot))
        : equal(slots, item.slot === 'backpack' ? ['backpack', PACK_FRONT] : [item.slot]), 'FIT_LAYER_SLOT',
      item.id + ' ' + body);
    }
  }
  validateIcons(d);
  const fitted = new Set(doc.items.flatMap(item => item.layers));
  for (const body of BODIES) {
    const scene = d.scenes[body];
    for (const layer of scene.layers.filter(row => row.slot !== undefined)) {
      const prop = layer.slot === 'tool' ? doc.props.tool.includes(layer.item) && layer.name === 'Tool_' + layer.item
        : layer.slot === 'expression' ? doc.props.expression.includes(layer.item) && layer.name === 'Face_' + layer.item
          : layer.slot === 'crown' && doc.props.crown.includes(layer.item) && layer.name === 'Crown';
      need(fitted.has(layer.name) || prop, 'FIT_UNDECLARED_LAYER', body + ' ' + layer.name);
    }
    need(doc.props.tool.every(tool => position(scene, 'Tool_' + tool) >= 0) && position(scene, 'Crown') >= 0
      && doc.props.expression.every(face => position(scene, 'Face_' + face) >= 0),
      'FIT_PROP_LAYER', body);
    // A logical hand never changes side: the left hand item is drawn behind the body, the right one in front.
    const torso = position(scene, 'Body_Torso');
    need(scene.layers.every((layer, index) => !['left', 'left-arrow'].includes(layer.slot) || index < torso)
      && scene.layers.every((layer, index) => !['right', 'right-arrow'].includes(layer.slot) || index > torso),
    'FIT_HAND_SIDES', body);
    // Armor is its own layer above the torso clothing, so taking the armor off shows the selected coat again.
    for (const part of ['ArmBack', 'Torso', 'ArmFront']) {
      const clothing = scene.layers.filter(layer => layer.slot === 'torso' && layer.name.endsWith('_' + part));
      const armor = scene.layers.filter(layer => layer.slot === 'armor' && layer.name.endsWith('_' + part));
      need(clothing.length > 0 && armor.length > 0 && Math.max(...clothing.map(layer => position(scene, layer.name)))
        < Math.min(...armor.map(layer => position(scene, layer.name))), 'FIT_COAT_UNDER_ARMOR', body + ' ' + part);
    }
  }
  rig.bindings(d, doc.bindings, Object.keys(rig.PACKS).map(pack => CONTENT + 'packs/bodies-' + pack + '.json'),
    'FIT_BINDING');
}

/** The icon table: every configured item has its own rectangle, in the shape of its footprint, on the bound sheet. */
function validateIcons(d) {
  const {icons} = d.fits;
  need(icons?.sheet?.path === 'res://assets/characters/rig/icons.svg', 'FIT_ICON_SHEET');
  const sheet = bytes(ROOT, ICONS);
  need(icons.sheet.sha256 === hash(sheet), 'FIT_ICON_SHEET_HASH');
  const size = /^<svg [^>]*\bwidth="(\d+)" height="(\d+)"/.exec(sheet.toString('utf8')).slice(1).map(Number);
  const configured = d.items.definitions;
  need(equal(icons.items.map(icon => [icon.id, icon.key]),
    configured.map(item => [item.id, item.appearance.canonicalIcon])), 'FIT_ICON_ROSTER');
  icons.items.forEach(({id, rect: [x, y, width, height]}, index) => {
    need(equal([width, height], configured[index].footprint.map(cells => cells * icons.pixelsPerCell)),
      'FIT_ICON_FOOTPRINT', id);
    need(x >= 0 && y >= 0 && x + width <= size[0] && y + height <= size[1], 'FIT_ICON_REGION', id);
  });
}

function sceneLayer(d, body, name) {
  return d.scenes[body].layers.find(layer => layer.name === name);
}

const FIT_CONTROLS = [
  ['other-document', d => { d.fits.kind = 'pixel-anchors'; }, 'FIT_ID'],
  ['false-acceptance', d => { d.fits.acceptance.visual = 'approved'; }, 'FIT_FALSE_ACCEPTANCE'],
  ['missing-body', d => { d.fits.bodies.pop(); }, 'FIT_BODIES'],
  ['slot-renamed', d => { d.fits.slots[0] = 'hat'; }, 'FIT_SLOTS'],
  ['crown-as-item', d => { d.fits.props.crown = ['IT-14']; }, 'FIT_PROPS'],
  ['missing-item', d => { d.fits.items.pop(); }, 'FIT_ITEM_ROSTER'],
  ['unconfigured-item', d => { d.fits.items.push({id: 'IT-99', slot: 'belt', layers: ['IT99_Torso']}); },
    'FIT_ITEM_ROSTER'],
  ['armor-in-clothing-slot', d => { d.fits.items.find(item => item.id === 'IT-19').slot = 'torso'; }, 'FIT_ITEM_SLOT'],
  ['icon-sheet-changed', d => { d.fits.icons.sheet.sha256 = '0'.repeat(64); }, 'FIT_ICON_SHEET_HASH'],
  ['icon-missing', d => { d.fits.icons.items.pop(); }, 'FIT_ICON_ROSTER'],
  ['icon-of-another-shape', d => { d.fits.icons.items[2].rect[3] = 64; }, 'FIT_ICON_FOOTPRINT'],
  ['icon-off-the-sheet', d => { d.fits.icons.items[0].rect[0] = 1000; }, 'FIT_ICON_REGION'],
  ['empty-fit', d => { d.fits.items[0].layers = []; }, 'FIT_ITEM_LAYERS'],
  ['layer-missing-on-one-body', d => { sceneLayer(d, 'CH-05', 'IT13_Torso').item = 'IT-11'; }, 'FIT_ITEM_LAYERS'],
  ['layer-not-declared', d => { d.fits.items.find(item => item.id === 'IT-23').layers.pop(); }, 'FIT_ITEM_LAYERS'],
  ['item-shown-by-default', d => { sceneLayer(d, 'CH-02', 'IT17_LegBack').hidden = false; }, 'FIT_LAYER_SKIN'],
  ['unskinned-layer', d => { sceneLayer(d, 'CH-08', 'IT20_Torso').skinned = false; }, 'FIT_LAYER_SKIN'],
  ['hand-item-on-one-hand', d => { sceneLayer(d, 'CH-03', 'HeldFront_IT05').slot = 'left'; }, 'FIT_LAYER_SLOT'],
  ['worn-item-in-two-slots', d => { sceneLayer(d, 'CH-06', 'IT16_ArmFront').slot = 'armor'; }, 'FIT_LAYER_SLOT'],
  ['open-pack-on-the-back', d => {
    for (const layer of d.scenes['CH-01'].layers) if (layer.slot === PACK_FRONT) layer.slot = 'backpack';
  }, 'FIT_LAYER_SLOT'],
  ['face-missing-on-one-body', d => { sceneLayer(d, 'CH-02', 'Face_pain').item = 'smile'; }, 'FIT_UNDECLARED_LAYER'],
  ['unfitted-scene-layer', d => { sceneLayer(d, 'CH-07', 'Tool_axe').item = 'saw'; }, 'FIT_UNDECLARED_LAYER'],
  ['hands-on-the-wrong-side', d => {
    sceneLayer(d, 'CH-04', 'HeldBack_IT08').slot = 'right';
    sceneLayer(d, 'CH-04', 'HeldFront_IT08').slot = 'left';
  }, 'FIT_HAND_SIDES'],
  ['armor-under-coat', d => {
    const layers = d.scenes['CH-01'].layers, coat = position(d.scenes['CH-01'], 'IT13_Torso');
    const armor = position(d.scenes['CH-01'], 'IT19_Torso');
    [layers[coat], layers[armor]] = [layers[armor], layers[coat]];
  }, 'FIT_COAT_UNDER_ARMOR'],
  ['stale-binding', d => { d.fits.bindings[2].sha256 = '0'.repeat(64); }, 'FIT_BINDING'],
];

/** Every selector choice of the hub that wears or holds one fitted item: [slot, item]. */
function choices(d) {
  return d.fits.items.flatMap(item => item.slot === 'hand' ? [['left', item.id], ['right', item.id]]
    : [[item.slot, item.id]]);
}

const OUTFIT = {headwear: 'IT-18', face: 'IT-15', torso: 'IT-13', legs: 'IT-12', armor: 'IT-20', gloves: 'IT-16',
  boots: 'IT-17', backpack: 'IT-24', belt: 'IT-21', left: 'IT-04', right: 'IT-03', crown: 'crown'};

function fitFaults(d) {
  const scene = 'src/godot-game/assets/characters/rig/ch02.tscn', packA = CONTENT + 'packs/bodies-a.json';
  return [
    ['scene-changed-after-binding', 'CH-02', scene, Buffer.concat([bytes(ROOT, scene), Buffer.from('\n')]),
      'assets/characters/rig/ch02.tscn — RIG_SCENE_HASH assets/characters/rig/ch02.tscn'],
    ['body-without-scene', 'CH-03', packA, rig.changed(d.packs.a, doc => { delete doc.bodies[2].scene; }),
      'content/packs/bodies-a.json — RIG_BODY_UNDECLARED CH-03'],
    ['pack-other-id', 'CH-05', CONTENT + 'packs/bodies-b.json', rig.changed(d.packs.b, doc => { doc.id = 'bodies-x'; }),
      'content/packs/bodies-b.json — CHARACTER_DEFINITION_ID'],
  ];
}

function fitScript(d) {
  return String.raw`
const BODIES := ${JSON.stringify(BODIES)}
const CHOICES := ${JSON.stringify(choices(d))}
const OUTFIT := ${JSON.stringify(OUTFIT)}
const FAULTS := ${rig.faultScript(fitFaults(d))}

func run() -> void:
  # Each body wears and holds each fitted item alone, on its own page.
  for body in BODIES:
    await open(body)
    snap("default " + body, {"slots": page().get_node("Controls/Slots").get_child_count()})
    for choice in CHOICES:
      pick(choice[0], choice[1])
      snap("fit %s %s %s" % [body, choice[0], choice[1]])
      pick(choice[0], "Empty")
    snap("cleared " + body)
  # The selected coat stays under the armor and shows again when the armor is taken off.
  await open("CH-01")
  pick("torso", "IT-13")
  snap("coat")
  pick("armor", "IT-20")
  snap("coat under armor")
  pick("armor", "IT-19")
  snap("armor replaced")
  pick("armor", "Empty")
  snap("coat restored")
  pick("torso", "IT-11")
  snap("shirt replaces coat")
  press("Reset")
  # Each logical hand keeps its item through facing, body and time changes.
  pick("left", "IT-04")
  pick("right", "IT-03")
  snap("hands")
  pick("Facing", "Left")
  snap("hands facing left")
  pick("Body", "CH-05")
  snap("hands on another body")
  pick("Animation", "walk")
  step_to(0.5)
  snap("hands walking")
  pick("left", "IT-03")
  pick("right", "IT-04")
  snap("hands exchanged")
  press("Reset")
  pick("Body", "CH-01")
  # A whole outfit with the crown shows every selected layer at once and Reset takes all of it off.
  for slot in OUTFIT:
    pick(slot, OUTFIT[slot])
  snap("outfit")
  pick("Body", "CH-08")
  snap("outfit on another body")
  press("Reset")
  snap("outfit reset")
  await faults(FAULTS)
`;
}

function fitObservation(d, result) {
  const table = rig.defaults(d), row = label => rig.rowOf(result, label);
  let fits = 0;
  for (const body of BODIES) {
    const first = row('default ' + body);
    rig.expectPage(d, first, table[body]);
    // The page offers one selector per fitted slot and prop, next to the three transport buttons.
    need(equal(Object.keys(first.selected).sort(), ['Body', 'Animation', 'Facing', ...SLOTS, 'left-arrow',
      'right-arrow', 'tool', 'crown', 'expression', PACK_FRONT].sort()) && first.slots === Object.keys(first.selected).length + 3,
    'FIT_PAGE_SLOTS', body);
    for (const [slot, item] of choices(d)) {
      const fitted = d.fits.items.find(entry => entry.id === item);
      const layers = rig.worn(d, {[slot]: item});
      // The hub must show exactly the layers the fits document names for this item on this side.
      const declared = fitted.layers.filter(name => fitted.slot === 'hand'
        ? name.startsWith(slot === 'left' ? 'HeldBack_' : 'HeldFront_') && !name.endsWith('_Arrow')
        : sceneLayer(d, body, name).slot === slot);
      need(equal(layers, declared) && layers.length > 0, 'FIT_DECLARED_LAYERS', item + ' ' + slot);
      rig.expectPage(d, row('fit ' + body + ' ' + slot + ' ' + item), {...table[body], layers});
      fits++;
    }
    rig.expectPage(d, row('cleared ' + body), table[body]);
  }
  const base = table['CH-01'], page = (label, selections, more = {}) =>
    rig.expectPage(d, row(label), {...base, ...more, layers: rig.worn(d, selections)});
  page('coat', {torso: 'IT-13'});
  page('coat under armor', {torso: 'IT-13', armor: 'IT-20'});
  page('armor replaced', {torso: 'IT-13', armor: 'IT-19'});
  page('coat restored', {torso: 'IT-13'});
  page('shirt replaces coat', {torso: 'IT-11'});
  const hands = {left: 'IT-04', right: 'IT-03'};
  need(equal(rig.worn(d, hands), ['HeldBack_IT04', 'HeldFront_IT03']), 'FIT_LOGICAL_HANDS');
  page('hands', hands);
  page('hands facing left', hands, {facing: -1});
  page('hands on another body', hands, {facing: -1, body: 'CH-05'});
  page('hands walking', hands, {facing: -1, body: 'CH-05', clip: 'walk', time: 0.5});
  page('hands exchanged', {left: 'IT-03', right: 'IT-04'}, {facing: -1, body: 'CH-05', clip: 'walk', time: 0.5});
  need(rig.worn(d, OUTFIT).length === Object.entries(OUTFIT).reduce((count, [slot, item]) =>
    count + rig.worn(d, {[slot]: item}).length, 0), 'FIT_OUTFIT_LAYERS');
  page('outfit', OUTFIT);
  page('outfit on another body', OUTFIT, {body: 'CH-08'});
  page('outfit reset', {}, {body: 'CH-08'});
  const faults = rig.expectFaults(d, result, fitFaults(d));
  return {bodies: BODIES.length, choicesPerBody: choices(d).length, fits, outfitLayers: rig.worn(d, OUTFIT).length,
    faults, rows: result.rows.length};
}

async function fit(context) {
  const before = rig.fingerprint(files());
  write(context.directory, 'inputs.json', before);
  const d = rig.delivery();
  const negative = [...rig.controls(d, rig.validateBodies, rig.BODY_CONTROLS),
    ...rig.controls(d, validateFits, FIT_CONTROLS)];
  write(context.directory, 'fit-controls.json', negative);
  await rig.strictBuild(context, 'character-strict-build');
  const result = await rig.probe(context, 'character', fitScript(d), rig.faultFiles(fitFaults(d)));
  write(context.directory, 'character-native.json', result);
  const observation = {...fitObservation(d, result), negativeControls: negative.length};
  observation.compiled = await rig.compiled(context, 'character-compiled',
    ['--filter-class', '*SurvivorsAppearanceTests'], 5);
  write(context.directory, 'fit-observation.json', observation);
  need(equal(before, rig.fingerprint(files())), 'CHARACTER_INPUT_CHANGED');
  return observation;
}

runner.registerCase('bodies.a-fit', {
  group: 'characters', title: 'Actual character gear fitting, selected coat restoration and logical hands',
  importance: 'Critical', rationale: 'Incorrect replacement loses selected equipment and character identity',
  needsGameWindow: false, runGroup: 'G0', order: 27, requirements: ['ASSET-01', 'ASSET-02', 'ASSET-03'],
  acceptance: ['AC-05', 'AC-18', 'AC-19'],
  setup: 'Strict current build, the fits document, the body documents, the eight rig scenes and the real inspection '
    + 'hub in an owned headless copy of the game project',
  actions: ['Check the body documents and the fits document against the eight rig scenes, with negative controls',
    'Open CH-01 to CH-08 and wear or hold each fitted item alone on each body',
    'Put armor over a coat, replace and remove the armor, then replace the coat',
    'Hold a club and a knife through facing, body and animation changes, exchange the hands, then wear a whole '
    + 'outfit with the crown',
    'Inject three body faults in the owned copy and run the compiled appearance tests'],
  expected: 'Each item shows exactly its declared layers on every body, skinned to that body; the coat returns when '
    + 'the armor is removed; each logical hand keeps its own item; every fault is named on the page',
  reset: 'Reset the page, restore each injected fault in the owned copy and close the hub; no game window',
  evidence: ['inputs.json', 'fit-controls.json', 'character-assemblies.json', 'character-native.json',
    'fit-observation.json', 'character-strict-build.command.json', 'character-native-run.command.json',
    'character-compiled.command.json', 'compiled/tests.xml', 'result.json'],
}, fit);

module.exports = {isolated, files, validateFits, FIT_CONTROLS, choices, fit};
