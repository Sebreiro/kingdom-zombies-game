'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const {test} = require('node:test');
const {
  loadCatalog, select, validateCatalog, verificationRows, classifySources, verifyVerificationGroups
} = require('./catalog.cjs');
const {FLOORS, CONTROL} = require('../verification/check.cjs');

const root = path.resolve(__dirname, '../../../..');
const ids = rows => rows.map(row => row.id);
const rendered = catalog => catalog.cases.filter(row => row.tier === 3 && row.status === 'required');

test('the independent source and legacy definitions account for the exact required rendered cases', () => {
  const catalog = loadCatalog(root);
  const source = catalog.cases.filter(row => /^A-\d\d$/.test(row.id));
  assert.deepEqual(ids(source), Array.from({length: 47}, (_, index) => 'A-' + String(index + 1).padStart(2, '0')));
  assert.equal(rendered(catalog).filter(row => row.adapter === 'gameplay-checks').length, 9);
  // Two-player rendered.timing is planned for Phase 11 with admission (06-CONTEXT D-49, addendum of 2026-11-29).
  assert.equal(rendered(catalog).filter(row => row.adapter === 'lan-checks').length, 10);
  assert.deepEqual(ids(rendered(catalog).filter(row => row.adapter === 'asset-pipeline')),
    ['asset-pipeline.rendered.hub-navigation']);
  assert.equal(catalog.cases.filter(row => row.adapter === 'asset-pipeline' && row.tier === 3 &&
    row.owner === 11 && row.status === 'planned').length, 17);
  const solo = catalog.runGroups.find(group => group.id === 'gameplay-checks.rendered');
  assert.equal(solo.cases[0], 'gameplay-checks.rendered.menu');
  assert.equal(solo.cases.at(-1), 'gameplay-checks.rendered.quit');
});

test('PR scope has exactly four checks and tier 1 runs the one pure test command', () => {
  const catalog = loadCatalog(root);
  assert.deepEqual(ids(select(catalog, {mode: 'pr'}).selected),
    ['basic.strict-build', 'basic.repository', 'basic.pure', 'basic.headless']);
  assert.deepEqual(ids(select(catalog, {mode: 'tier', value: '1'}).selected), ['basic.pure']);
});

test('Phase 6 headless rows select twelve active ordered cases with exact roles', () => {
  const catalog = loadCatalog(root);
  const group = 'survivors.headless';
  const suffixes = ['world', 'start', 'inventory', 'combat', 'lifecycle', 'bow-draw', 'zombie-blow', 'weapon-force',
    'heavy-blow', 'shove', 'lan-fight', 'lan-privacy'];
  const {selected} = select(catalog, {mode: 'group', value: group});
  assert.deepEqual(ids(selected), suffixes.map(suffix => group + '.' + suffix));
  const driver = require('../../tests/scenarios/survivors-headless.cjs');
  assert.deepEqual(Object.keys(driver.cases), ids(selected));
  assert(selected.every(row => row.owner === 6 && row.tier === 2 && row.status === 'required'));
  assert(selected.slice(0, -2).every(row => row.roles.length === 1 && row.roles[0] === 'solo'));
  assert.deepEqual(selected.at(-2).roles, ['host', 'guest-1']);
  assert.deepEqual(selected.at(-1).roles, ['host', 'guest-1', 'guest-2', 'guest-3']);
  assert(select(catalog, {mode: 'phase-end', value: 6, changes: ['src/godot-game/core/combat/RunCombat.cs']})
    .selected.some(row => row.id === group + '.combat'));
});

test('Phase 6 rendered cases select only the saved roles and preserve aggregate ownership', () => {
  const catalog = loadCatalog(root);
  const groups = [
    ['solo', ['world', 'movement', 'inventory', 'stash', 'combat', 'life', 'fight'], ['solo']],
    ['lan', ['population', 'conflicts', 'succession'], ['host', 'guest-1']]
  ];
  for (const [name, suffixes, roles] of groups) {
    const group = 'survivors.' + name;
    const {selected} = select(catalog, {mode: 'group', value: group});
    assert.deepEqual(ids(selected), suffixes.map(suffix => group + '.' + suffix));
    const driver = require('../../tests/scenarios/survivors-' + name + '.cjs');
    const planned = catalog.cases.filter(row => row.group === group && row.status === 'planned');
    assert.deepEqual(Object.keys(driver.cases), [...ids(selected), ...ids(planned)]);
    assert(['open', 'reset', 'close'].every(method => typeof driver[method] === 'function'));
    for (const row of selected) {
      assert(row.tier === 3 && row.owner === 6 && row.needsGameWindow && row.status === 'required');
      assert.deepEqual(row.roles, roles);
    }
    const impact = select(catalog, {mode: 'phase-end', value: 6, changes: ['src/godot-game/game/content/config/run.json']});
    assert(selected.every(row => impact.selected.some(changed => changed.id === row.id)));
  }
  const stable = {'A-01': 8, 'A-04': 9, 'A-05': 6, 'A-06': 7, 'A-14': 8, 'A-22': 6, 'A-23': 6,
    'A-24': 9, 'A-25': 7, 'A-26': 8, 'A-27': 6, 'A-28': 9, 'A-31': 8, 'A-43': 9};
  for (const [id, owner] of Object.entries(stable)) {
    const matches = catalog.cases.filter(row => row.id === id);
    assert.equal(matches.length, 1, id);
    assert.equal(matches[0].owner, owner, id);
    assert.equal(matches[0].status, 'planned', id);
  }
});

test('RenderedLan_DevelopmentPc_RunsHostAndOneGuestAndLeavesFourPlayerFormsToNightly', () => {
  const catalog = loadCatalog(root);
  const lan = catalog.cases.filter(row => row.tier === 3 && (row.adapter === 'lan-checks' || row.group === 'survivors.lan'));
  const participants = row => row.roles.filter(role => role === 'host' || role.startsWith('guest'));
  for (const row of lan.filter(item => item.status === 'required')) {
    assert(participants(row).length <= 2, row.id + ' runs at most a host and one guest');
    assert(!row.runGroup.endsWith('.four-player') && !row.variant, row.id);
  }
  const four = lan.filter(row => participants(row).length === 4);
  assert.deepEqual(ids(four).sort(), ['lan-checks.rendered.admission',
    ...['moving-join', 'walkers', 'timing', 'focus', 'guest-lifecycle', 'host-end', 'host-loss']
      .map(name => 'lan-checks.rendered.' + name + '.four-player'),
    ...['population', 'conflicts', 'succession'].map(name => 'survivors.lan.' + name + '.four-player')].sort());
  for (const row of [...four, catalog.cases.find(item => item.id === 'lan-checks.rendered.browser.four-player')]) {
    assert(row.status === 'planned' && row.owner === 11 && row.runGroup.endsWith('.four-player'), row.id);
    assert(!select(catalog, {mode: 'full'}).selected.some(item => item.id === row.id), row.id);
    assert.throws(() => select(catalog, {mode: 'case', value: row.id}), /SELECTION_PLANNED/);
  }
  for (const row of four.filter(item => item.id.endsWith('.four-player'))) {
    const base = catalog.cases.find(item => item.id === row.id.replace(/\.four-player$/, ''));
    assert(base.status === (base.id === 'lan-checks.rendered.timing' ? 'planned' : 'required') && base.roles.length === 2, row.id);
    if (row.adapter === 'lan-checks') assert.equal(row.legacyId, base.legacyId + '.four-player', row.id);
  }
  // D-49 addendum of 2026-11-29: the two-player timing case is planned for Phase 11 in its two-player group, unchanged.
  const timing = catalog.cases.find(row => row.id === 'lan-checks.rendered.timing');
  assert(timing.status === 'planned' && timing.owner === 11 && timing.acceptancePhase === undefined, timing.id);
  assert(/D-49/.test(timing.rationale) && /Run 2c/.test(timing.rationale) && /250 ms/.test(timing.rationale), timing.id);
  assert.deepEqual(timing.roles, ['host', 'guest1']);
  assert.equal(timing.runGroup, 'lan-checks.G3');
  assert.equal(timing.freshProcessReason, 'The play group uses an owned host and one guest process.');
  assert(!select(catalog, {mode: 'full'}).selected.some(item => item.id === timing.id));
  assert.throws(() => select(catalog, {mode: 'case', value: timing.id}), /SELECTION_PLANNED/);
  assert.equal(catalog.cases.find(row => row.id === 'lan-checks.rendered.timing.four-player').runGroup,
    'lan-checks.G3.four-player');
  const walkers = catalog.cases.find(row => row.id === 'lan-checks.rendered.walkers');
  assert(walkers.status === 'required' && walkers.importance === 'Critical' && /walk/.test(walkers.rationale));
  const survivors = select(catalog, {mode: 'phase-end', value: 6, changes: []}).selected;
  assert(!survivors.some(row => row.status !== 'required' || row.owner === 11 && row.tier === 3));
});

test('FourPlayerVariant_LanChecksSelection_RunsItsOwnRolesHostsImagesAndScreens', () => {
  const catalog = loadCatalog(root);
  const manifest = require('../lan-checks/required-cases.json');
  const lanSelect = require('../lan-checks/check.cjs').select;
  const variants = catalog.cases.filter(row => row.adapter === 'lan-checks' && row.variant === 'four-player');
  assert.equal(variants.length, 8);
  for (const row of variants) {
    const base = manifest.cases.find(item => item.id === row.legacyId.replace(/\.four-player$/, ''));
    const [item] = lanSelect(manifest, ['--case', row.legacyId], {planned: true}).selected;
    assert.equal(item.id, row.legacyId, row.id);
    assert.equal(item.variantOf, base.id, row.id);
    assert.equal(item.fourPlayerVariant, undefined, row.id);
    assert.deepEqual(item.roles, base.fourPlayerVariant.roles ?? base.roles, row.id);
    assert.deepEqual(item.roles, row.roles, row.id);
    assert.equal(item.hosts, base.fourPlayerVariant.hosts, row.id);
    for (const key of ['imagesByRole', 'screensByRole']) {
      if (base.fourPlayerVariant[key]) assert.deepEqual(item[key], base.fourPlayerVariant[key], row.id + '/' + key);
    }
  }
  const pick = id => lanSelect(manifest, ['--case', id], {planned: true}).selected[0];
  assert.deepEqual(pick('rendered.walkers.four-player').roles, ['host', 'guest1', 'guest2', 'guest3']);
  assert.deepEqual(pick('rendered.walkers').roles, ['host', 'guest1']);
  assert.equal(pick('rendered.browser.four-player').hosts, 4);
  assert.equal(pick('rendered.browser').hosts, undefined);
  const timing = pick('rendered.timing.four-player');
  assert.deepEqual(Object.keys(timing.imagesByRole), ['host', 'guest1', 'guest2', 'guest3']);
  assert(timing.imagesByRole.host.includes('timing-guest3-start'));
  assert.deepEqual(pick('rendered.host-loss.four-player').screensByRole,
    {host: 'game', guest1: 'menu', guest2: 'menu', guest3: 'menu'});
});

test('LanOutcomes_BaseAndFourPlayerRows_MapEachResultToItsOwnRow', () => {
  const {lanOutcomes} = require('./suites.cjs');
  const rows = [{id: 'lan-checks.rendered.timing', legacyId: 'rendered.timing'},
    {id: 'lan-checks.rendered.timing.four-player', legacyId: 'rendered.timing.four-player'}];
  const results = [{id: 'rendered.timing.four-player', status: 'fail', message: 'four'},
    {id: 'rendered.timing', status: 'pass'}];
  assert.deepEqual(lanOutcomes(rows, results, 'summary.json', 3).map(row => [row.id, row.status, row.message]), [
    ['lan-checks.rendered.timing', 'pass', undefined],
    ['lan-checks.rendered.timing.four-player', 'fail', 'four']]);
  assert.throws(() => lanOutcomes(rows, results.slice(0, 1), 'summary.json', 1), /Result membership mismatch/);
  const shared = rows.map(row => ({...row, legacyId: 'rendered.timing'}));
  assert.throws(() => lanOutcomes(shared, results, 'summary.json', 3), /Result membership mismatch/);
});

test('RepairFailures_PlannedCaseInPreviousReport_IsLeftToItsOwningPhase', () => {
  const {repairFailures} = require('./check.cjs');
  const catalog = loadCatalog(root);
  const previous = {results: [{id: 'lan-checks.rendered.admission', status: 'fail'},
    {id: 'lan-checks.rendered.timing', status: 'fail'}, {id: 'lan-checks.rendered.walkers', status: 'fail'}, {id: 'lan-checks.rendered.entry', status: 'pass'},
    {id: 'survivors.lan.succession', status: 'blocked'}, {id: 'no.such.case', status: 'fail'}]};
  assert.deepEqual(ids(repairFailures(previous, catalog)),
    ['lan-checks.rendered.walkers', 'survivors.lan.succession', 'no.such.case']);
  assert.throws(() => select(catalog, {mode: 'case', value: 'no.such.case'}), /SELECTION_CASE/);
});

test('Phase 10 tracks distinct planned release procedures without replacing A-47', () => {
  const catalog = loadCatalog(root);
  const procedures = catalog.cases.filter(row => row.group === 'release.environments');
  assert.deepEqual(procedures.map(row => [row.id, row.owner, row.status, row.requirements[0], row.sourceIds[0]]), [
    ['release.physical-lan', 10, 'planned', 'REL-02', 'A-38'],
    ['release.reference-pc', 10, 'planned', 'REL-04', 'A-47'],
    ['release.endurance', 10, 'planned', 'REL-05', 'A-47']
  ]);
  assert.equal(new Set(procedures.map(row => row.runGroup)).size, 3);
  assert.equal(catalog.cases.filter(row => row.id === 'A-47').length, 1);
  assert(!select(catalog, {mode: 'full'}).selected.some(row => row.group === 'release.environments'));
});

test('headless LAN process groups declare their independent roles and keep the existing suite selectors', () => {
  const catalog = loadCatalog(root);
  const native = catalog.cases.filter(row => row.adapter === 'lan-checks' && row.tier === 2);
  assert.deepEqual(native.map(row => [row.legacyId, row.roles]), [
    ['network.tracer', ['host', 'guest']],
    ['network.four-peer', ['four-host', 'four-guest1', 'four-guest2', 'challenger1', 'challenger2']],
    ['network.lifecycle', ['life-host', 'life-guest1', 'life-guest2', 'life-replacement']],
    ['network.idle-poll', ['idle-host']],
    ['network.discovery-profile', ['discovery-host', 'profile-before-restart', 'profile-after-restart']],
    ['runner.tracer', ['host', 'guest']]
  ]);
  assert.equal(new Set(native.map(row => row.runGroup)).size, native.length);
  for (const scenario of native) {
    assert.equal(scenario.needsGameWindow, false);
    assert(scenario.freshProcessReason);
    assert(scenario.evidence.some(item => item.includes('durationMilliseconds')));
    assert.deepEqual(ids(select(catalog, {mode: 'group', value: scenario.runGroup}).selected), [scenario.id]);
    assert(select(catalog, {mode: 'group', value: scenario.group}).selected.some(row => row.id === scenario.id));
  }
});

test('full scope includes active low-priority checks without selecting planned procedures', () => {
  const catalog = loadCatalog(root);
  catalog.cases.find(row => row.id === 'lan-checks.core.authority').importance = 'Low';
  const {selected, omitted} = select(catalog, {mode: 'full'});
  assert.equal(selected.length, catalog.cases.filter(row => row.status === 'required').length);
  assert(selected.some(row => row.id === 'lan-checks.core.authority' && row.importance === 'Low'));
  assert(omitted.some(row => row.id === 'TEST-12' && row.status === 'planned'));
});

test('phase-end selection includes the unchanged smoke and pending Critical stays planned', () => {
  const {selected, omitted} = select(loadCatalog(root), {mode: 'phase-end', changes: []});
  assert(selected.some(row => row.id === 'gameplay-checks.rendered.tracer' && row.reason === 'Critical smoke'));
  assert(selected.some(row => row.id === 'lan-checks.rendered.walkers' && row.reason === 'Critical smoke'));
  assert(selected.some(row => row.id === 'asset-pipeline.world.replacement' && row.reason === 'due in this phase'));
  assert(omitted.some(row => row.id === 'A-38' && row.status === 'planned'));
  assert(omitted.some(row => row.id === 'asset-pipeline.items.wearables' && row.status === 'not-selected'));
});

test('direct changed Low and transitive affected consumer both enter phase-end scope', () => {
  const catalog = loadCatalog(root);
  const low = catalog.cases.find(row => row.id === 'asset-pipeline.items.wearables');
  low.importance = 'Low';
  const {selected} = select(catalog, {mode: 'phase-end', value: 6,
    changes: [low.inputs[0], 'src/godot-game/core/Movement.cs']});
  assert(selected.some(row => row.id === low.id && row.reason === 'declared input changed'));
  assert(selected.some(row => row.id === 'lan-checks.rendered.profiles' && row.reason.startsWith('affected by')));
});

test('changed native character sources select only their real active appearance consumers without moving owners', () => {
  const catalog = loadCatalog(root);
  const from = file => select(catalog, {mode: 'phase-end', value: 6, changes: [file]}).selected
    .filter(row => row.reason === 'declared input changed' && row.adapter === 'asset-pipeline');
  const consumers = ['animation.bow', 'animation.melee', 'animation.replacement',
    'animation.work-special', 'appearance.corpses', 'appearance.crowds'].map(id => 'asset-pipeline.' + id).sort();
  const animation = from('src/godot-game/game/foundation/rig/RigMotion.cs');
  assert.deepEqual(ids(animation).sort(), consumers);
  assert(animation.every(row => row.owner === 4 && row.status === 'required' && !row.needsGameWindow));
  // The rig generator, the scenes and sheets it writes and the hub code that shows a rig reach the same rows.
  for (const file of ['tools/character-rig/generate.cjs', 'tools/character-rig/lib/clips.cjs',
    'game/assets/characters/rig/ch01.tscn', 'game/assets/characters/rig/ch08.svg', 'game/inspection/rig/RigFigure.cs',
    'game/content/packs/bodies-b.json']) {
    assert.deepEqual(ids(from('src/godot-game/' + file)).sort(), consumers, file);
  }
  // The camp samples of the hub draw item icons by the fits document, so both layout cases read it too.
  assert.deepEqual(ids(from('src/godot-game/game/content/animation/fits-a.json')).sort(),
    [...consumers, 'asset-pipeline.layouts.camp', 'asset-pipeline.layouts.map-warnings']);
  assert.deepEqual(ids(from('src/godot-game/game/inspection/CorpsePreview.cs')).sort(),
    ['asset-pipeline.appearance.corpses', 'asset-pipeline.appearance.crowds']);
  assert.deepEqual(ids(from('src/godot-game/game/content/animation/bow.json')).sort(),
    ['asset-pipeline.animation.bow', 'asset-pipeline.animation.work-special']);
  assert.equal(select(catalog, {mode: 'group', value: 'survivors.inspection'}).selected.length, 18);
});

// World actors are instances of the generated rig scenes, so the generator and its scenes are world appearance too: a
// change to either selects what a change to the rig scenes together with the world rig code selects.
test('DesktopLock_Change_SelectsTheControlsThatTakeIt', () => {
  const catalog = loadCatalog(root);
  const chosen = file => select(catalog, {mode: 'phase-end', value: 8, changes: ['src/godot-game/tools/' + file]}).selected
    .map(row => row.id).filter(id => id.includes('.runner.'));
  const controls = ['integrity', 'processes', 'repeatability'].map(name => 'gameplay-checks.runner.' + name);
  assert.deepEqual(chosen('gameplay-checks/desktop-lock.cjs').sort(), [...controls,
    ...['integrity', 'processes', 'repeatability', 'timing', 'tracer'].map(name => 'lan-checks.runner.' + name)].sort());
  assert.deepEqual(chosen('gameplay-checks/windows-input.ps1').sort(), controls);
});

test('RigGenerator_Change_SelectsTheRigSceneAndWorldAppearanceRows', () => {
  const catalog = loadCatalog(root);
  const pick = files => ids(select(catalog, {mode: 'phase-end', value: 8,
    changes: files.map(file => 'src/godot-game/' + file)}).selected).sort();
  const world = pick(['game/assets/characters/rig/ch01.tscn', 'game/foundation/rig/RigActor.cs']);
  assert.deepEqual(pick(['tools/character-rig/generate.cjs']), world);
  assert.deepEqual(pick(['tools/character-rig/lib/tscn.cjs']), world);
  assert.deepEqual(pick(['game/assets/characters/rig/ch01.tscn']), world);
  for (const id of ['survivors.solo.combat', 'survivors.lan.succession', 'survivors.packaged', 'camp.solo.people',
    'gameplay-checks.rendered.world', 'lan-checks.rendered.walkers', 'asset-pipeline.rendered.hub-navigation',
    'asset-pipeline.animation.melee']) {
    assert(world.includes(id), id);
  }
});

// Phase 4 handoff rows activated in the kept inspection hub (07-04, D-24, A-05). This hosted --pr file never requires
// a hub driver module: the drivers load Windows desktop tooling.
const handoffRegister = require('../asset-pipeline/handoff.json');
const formsIds = handoffRegister['7'].map(id => 'asset-pipeline.' + id);

test('HandoffActivation_Owner7_RunsSixExactHubRowsInCampInspection', () => {
  const catalog = loadCatalog(root);
  const rows = catalog.cases.filter(row => row.id.includes('UI-FORMS-CONTROLS'));
  assert.equal(formsIds.length, 6);
  assert.deepEqual(ids(rows), formsIds);
  const order = new Map(require('../asset-pipeline/required-cases.json').renderedCases
    .map(item => [item.id, item.order]));
  for (const [index, row] of rows.entries()) {
    const legacyId = handoffRegister['7'][index];
    assert.equal(row.legacyId, legacyId);
    assert.deepEqual([row.owner, row.status, row.adapter], [7, 'required', 'scenario'], row.id);
    assert.deepEqual([row.group, row.runGroup, row.driver], ['camp.inspection', 'camp.inspection',
      'src/godot-game/tests/scenarios/camp-inspection.cjs'], row.id);
    assert.deepEqual([row.tier, row.needsGameWindow, row.importance], [3, true, 'High'], row.id);
    assert.equal(row.order, order.get(legacyId));
    assert.equal(row.order, 1061 + index);
    assert.equal(row.scenario, '.planning/phases/04-asset-production/04-SCENARIOS.md');
    assert.equal(row.procedure, 'src/godot-game/tools/asset-pipeline/check.cjs');
    assert.deepEqual(row.requirements, ['ASSET-04']);
    assert.deepEqual(row.roles, ['inspection-hub']);
    assert.deepEqual(row.tags, ['asset-handoff', 'inspection', 'asset-rendered']);
    assert.deepEqual(row.inputs, ['src/godot-game/tests/scenarios/survivors-inspection.cjs',
      'src/godot-game/tools/asset-pipeline/evidence.cjs', 'src/godot-game/tools/asset-pipeline/content.cjs',
      'src/godot-game/tools/gameplay-checks/rendered.cjs', 'src/godot-game/game/project.godot',
      'src/godot-game/game/KingdomZombies.csproj']);
    assert.equal(row.phaseEnd, undefined, row.id);
    assert.equal(row.sourceIds, undefined, row.id);
    assert(typeof row.freshProcessReason === 'string' && row.freshProcessReason.length > 0, row.id);
  }
  assert.deepEqual(ids(select(catalog, {mode: 'group', value: 'camp.inspection'}).selected), formsIds);
});

test('HandoffActivation_PhaseEnd_SelectsOwner7RowsAndLaterPhasesOnlyWhenAffected', () => {
  const catalog = loadCatalog(root);
  const forms = (value, changes) => select(catalog, {mode: 'phase-end', value, changes}).selected
    .filter(row => formsIds.includes(row.id));
  const reasons = rows => rows.map(row => row.reason);
  const phase7 = forms(7, []);
  assert.deepEqual(ids(phase7), formsIds);
  assert(phase7.every(row => row.reason === 'due in this phase'), reasons(phase7).join());
  assert.deepEqual(forms(8, []), []);
  for (const file of ['src/godot-game/tests/scenarios/camp-inspection.cjs',
    'src/godot-game/tests/scenarios/survivors-inspection.cjs']) {
    const rows = forms(8, [file]);
    assert.deepEqual(ids(rows), formsIds, file);
    assert(rows.every(row => row.reason === 'declared input changed'), file + ' ' + reasons(rows).join());
  }
  for (const [file, named] of [['src/godot-game/game/inspection/SessionLayouts.cs', 'inspection'],
    ['src/godot-game/game/content/ui/settings-errors.json', null],
    ['src/godot-game/tools/asset-pipeline/handoff.json', 'asset-rendered']]) {
    const rows = forms(8, [file]);
    assert.deepEqual(ids(rows), formsIds, file);
    assert(rows.every(row => row.reason.startsWith('affected by') && (!named || row.reason.includes(named))),
      file + ' ' + reasons(rows).join());
  }
  assert.deepEqual(forms(8, ['src/godot-game/core/combat/RunCombat.cs']), []);
  assert.deepEqual(ids(select(catalog, {mode: 'case', value: 'asset-pipeline.UIH.UI-FORMS-CONTROLS.error'}).selected),
    ['asset-pipeline.UIH.UI-FORMS-CONTROLS.error']);
});

const campaignIds = handoffRegister['8'].map(id => 'asset-pipeline.' + id);

test('HandoffActivation_Owner8_RunsElevenExactHubRowsInCampaignInspection', () => {
  const catalog = loadCatalog(root);
  const rows = catalog.cases.filter(row => /\.UIH\.(?:WORLD-ITEM|UI-FIXTURE)-PREVIEW\./.test(row.id));
  const populated = rows.filter(row => row.id.endsWith('.populated'));
  const active = rows.filter(row => !populated.includes(row));
  assert.equal(campaignIds.length, 11);
  assert.deepEqual(ids(active), campaignIds);
  assert.deepEqual(active.map(row => row.order), [1047, 1048, 1049, 1051, 1052, 1091, 1092, 1093, 1095, 1096, 1097]);
  const order = new Map(require('../asset-pipeline/required-cases.json').renderedCases
    .map(item => [item.id, item.order]));
  for (const [index, row] of active.entries()) {
    assert.equal(row.legacyId, handoffRegister['8'][index]);
    assert.equal(row.order, order.get(row.legacyId));
    assert.deepEqual([row.owner, row.status, row.adapter], [8, 'required', 'scenario'], row.id);
    assert.deepEqual([row.group, row.runGroup, row.driver], ['campaign.inspection', 'campaign.inspection',
      'src/godot-game/tests/scenarios/campaign-inspection.cjs'], row.id);
    assert.deepEqual([row.tier, row.needsGameWindow, row.importance], [3, true, 'High'], row.id);
    assert.equal(row.scenario, '.planning/phases/04-asset-production/04-SCENARIOS.md');
    assert.equal(row.procedure, 'src/godot-game/tools/asset-pipeline/check.cjs');
    assert.deepEqual(row.requirements, ['ASSET-04']);
    assert.deepEqual(row.roles, ['inspection-hub']);
    assert.deepEqual(row.tags, ['asset-handoff', 'inspection', 'asset-rendered']);
    assert.deepEqual(row.inputs, ['src/godot-game/tests/scenarios/survivors-inspection.cjs',
      'src/godot-game/tools/asset-pipeline/evidence.cjs', 'src/godot-game/tools/asset-pipeline/content.cjs',
      'src/godot-game/tools/gameplay-checks/rendered.cjs', 'src/godot-game/game/project.godot',
      'src/godot-game/game/KingdomZombies.csproj']);
    assert.equal(row.phaseEnd, undefined, row.id);
    assert.equal(row.sourceIds, undefined, row.id);
    assert(typeof row.freshProcessReason === 'string' && row.freshProcessReason.length > 0, row.id);
  }
  assert.deepEqual(ids(select(catalog, {mode: 'group', value: 'campaign.inspection'}).selected), campaignIds);
  assert.deepEqual(populated.map(row => [row.id, row.owner, row.status, row.adapter]),
    ['WORLD-ITEM', 'UI-FIXTURE'].map(name =>
      ['asset-pipeline.UIH.' + name + '-PREVIEW.populated', 11, 'planned', 'asset-pipeline']));
});

test('HandoffActivation_PhaseEnd_SelectsOwner8Rows', () => {
  const catalog = loadCatalog(root);
  const chosen = (value, changes) => select(catalog, {mode: 'phase-end', value, changes}).selected
    .filter(row => campaignIds.includes(row.id));
  const due = chosen(8, []);
  assert.deepEqual(ids(due), campaignIds);
  assert(due.every(row => row.reason === 'due in this phase'), due.map(row => row.reason).join());
  assert.deepEqual(chosen(9, []), []);
  const changed = chosen(9, ['src/godot-game/tests/scenarios/campaign-inspection.cjs']);
  assert.deepEqual(ids(changed), campaignIds);
  assert(changed.every(row => row.reason === 'declared input changed'), changed.map(row => row.reason).join());
});

const persistenceIds = handoffRegister['9'].map(id => 'asset-pipeline.' + id);

test('HandoffActivation_Owner9_RunsTwentyNineExactHubRowsInTwoGroups', () => {
  const catalog = loadCatalog(root);
  const active = catalog.cases.filter(row => persistenceIds.includes(row.id));
  assert.equal(persistenceIds.length, 29);
  assert.equal(active.length, 29);
  const order = new Map(require('../asset-pipeline/required-cases.json').renderedCases
    .map(item => [item.id, item.order]));
  const inData = id => id.startsWith('asset-pipeline.UIH.UI-TEXT-STATUS.')
    || id.startsWith('asset-pipeline.UIH.DATA-TEXT-INSPECTOR.');
  for (const row of active) {
    assert.equal('asset-pipeline.' + row.legacyId, row.id);
    assert.equal(row.order, order.get(row.legacyId), row.id);
    assert.deepEqual([row.owner, row.status, row.adapter], [9, 'required', 'scenario'], row.id);
    const group = inData(row.id) ? 'persistence.inspection.data' : 'persistence.inspection.audio';
    assert.deepEqual([row.group, row.runGroup, row.driver], [group, group,
      'src/godot-game/tests/scenarios/persistence-inspection.cjs'], row.id);
    assert.deepEqual([row.tier, row.needsGameWindow], [3, true], row.id);
    assert.equal(row.scenario, '.planning/phases/04-asset-production/04-SCENARIOS.md');
    assert.equal(row.procedure, 'src/godot-game/tools/asset-pipeline/check.cjs');
    assert.deepEqual(row.requirements, ['ASSET-04']);
    assert.deepEqual(row.roles, ['inspection-hub']);
    assert.deepEqual(row.tags, ['asset-handoff', 'inspection', 'asset-rendered']);
    assert.deepEqual(row.inputs, ['src/godot-game/tests/scenarios/survivors-inspection.cjs',
      'src/godot-game/tools/asset-pipeline/evidence.cjs', 'src/godot-game/tools/asset-pipeline/content.cjs',
      'src/godot-game/tools/gameplay-checks/rendered.cjs', 'src/godot-game/game/project.godot',
      'src/godot-game/game/KingdomZombies.csproj']);
    assert.equal(row.phaseEnd, undefined, row.id);
    assert.equal(row.sourceIds, undefined, row.id);
    assert(typeof row.freshProcessReason === 'string' && row.freshProcessReason.length > 0, row.id);
  }
  const chosen = value => ids(select(catalog, {mode: 'group', value}).selected).toSorted();
  assert.deepEqual(chosen('persistence.inspection.data'), persistenceIds.filter(inData).toSorted());
  assert.deepEqual(chosen('persistence.inspection.audio'), persistenceIds.filter(id => !inData(id)).toSorted());
  assert.deepEqual(['data', 'audio'].map(name => chosen('persistence.inspection.' + name).length), [15, 14]);
  // The release rows of the same owner wait for their own plan.
  const release = catalog.cases.filter(row => row.owner === 9 && row.status === 'planned');
  assert(release.length > 0 && release.every(row => !row.id.startsWith('asset-pipeline.')), ids(release).join());
});

test('HandoffActivation_PhaseEnd_SelectsOwner9Rows', () => {
  const catalog = loadCatalog(root);
  const chosen = (value, changes) => select(catalog, {mode: 'phase-end', value, changes}).selected
    .filter(row => persistenceIds.includes(row.id));
  const due = chosen(9, []);
  assert.deepEqual(ids(due).toSorted(), persistenceIds.toSorted());
  assert(due.every(row => row.reason === 'due in this phase'), due.map(row => row.reason).join());
  assert.deepEqual(chosen(10, []), []);
  const changed = chosen(10, ['src/godot-game/tests/scenarios/persistence-inspection.cjs']);
  assert.deepEqual(ids(changed).toSorted(), persistenceIds.toSorted());
  assert(changed.every(row => row.reason === 'declared input changed'), changed.map(row => row.reason).join());
});

test('HandoffActivation_OtherOwners_KeepTheirRowsAndGroups', () => {
  const catalog = loadCatalog(root);
  const byId = new Map(catalog.cases.map(row => [row.id, row]));
  const survivors = handoffRegister['6'].map(id => byId.get('asset-pipeline.' + id));
  assert.equal(survivors.length, 18);
  for (const row of survivors) {
    assert.deepEqual([row.owner, row.status, row.adapter], [6, 'required', 'scenario'], row.id);
    assert.deepEqual([row.group, row.runGroup, row.driver, row.phaseEnd], ['survivors.inspection', 'survivors.inspection',
      'src/godot-game/tests/scenarios/survivors-inspection.cjs', true], row.id);
    assert.deepEqual(row.tags, ['survivors', 'inspection', 'asset-rendered'], row.id);
    assert(!Object.hasOwn(row, 'inputs'), row.id);
  }
  // Each keeps its original native run group: G1-hub, except the owner-5 packaged H29, H30 and H32 in G2-packaged.
  const original = new Map(require('../asset-pipeline/required-cases.json').renderedCases
    .map(item => [item.id, 'asset-pipeline.' + (item.runGroup ?? item.group)]));
  const hubRows = [];
  for (const owner of ['5']) {
    for (const id of handoffRegister[owner].filter(legacyId => legacyId !== 'rendered.hub-navigation')) {
      const rows = catalog.cases.filter(row => row.id === 'asset-pipeline.' + id);
      assert.equal(rows.length, 1, id);
      assert.deepEqual([rows[0].owner, rows[0].status, rows[0].adapter, rows[0].runGroup],
        [Number(owner), 'planned', 'asset-pipeline', original.get(id)], id);
      if (rows[0].runGroup === 'asset-pipeline.G1-hub') hubRows.push(id);
    }
  }
  assert.deepEqual(handoffRegister['5'].filter(id => !hubRows.includes(id)),
    ['heldout.H29', 'heldout.H30', 'heldout.H32']);
  assert.equal(hubRows.length, handoffRegister['5'].length - 3);
  const forms = catalog.cases.filter(row => row.id.includes('UI-FORMS-CONTROLS'));
  assert.equal(forms.length, 6);
  assert.equal(new Set(ids(forms)).size, 6);
  const hub = catalog.runGroups.find(group => group.id === 'asset-pipeline.G1-hub');
  assert(hub, 'asset-pipeline.G1-hub run group');
  assert(!hub.cases.some(id => id.includes('UI-FORMS-CONTROLS')));
});

test('HandoffActivation_BrokenRow_FailsValidation', () => {
  const error = 'asset-pipeline.UIH.UI-FORMS-CONTROLS.error';
  for (const [change, message] of [
    [row => row.driver = 'src/godot-game/tests/scenarios/missing-camp.cjs', /CATALOG_SCENARIO_DRIVER/],
    [row => row.group = 'asset-pipeline.rendered', /CATALOG_DANGLING_GROUP/]
  ]) {
    const catalog = loadCatalog(root);
    change(catalog.cases.find(row => row.id === error));
    assert.throws(() => validateCatalog(catalog), message);
  }
});

test('a rule input triggers its legacy group and gameplay-only change triggers none', () => {
  const catalog = loadCatalog(root);
  assert(select(catalog, {mode: 'phase-end', changes: ['src/godot-game/tools/code-rules/DeclarationAnalyzer.cs']})
    .selected.some(row => row.id === 'verification.rules'));
  assert(!select(catalog, {mode: 'phase-end', changes: ['src/godot-game/game/foundation/FoundationRoot.cs']})
    .selected.some(row => row.adapter === 'verification'));
});

test('the verification rows run a whole group without a list of case ids', () => {
  const rows = verificationRows(root);
  assert.deepEqual(rows.map(row => row.legacyId), ['rules', 'engine', 'runner', 'pins', 'docs', 'state']);
  for (const row of rows) {
    assert.equal(row.id, 'verification.' + row.legacyId);
    assert.equal(row.legacyIds, undefined);
    assert.equal(row.deferredIds, undefined);
    assert.equal(row.status, 'required');
    assert.equal(row.tier, row.legacyId === 'engine' ? 2 : 1);
  }
  const catalog = loadCatalog(root);
  assert.deepEqual(catalog.cases.filter(row => row.adapter === 'verification').map(row => row.legacyId),
    rows.map(row => row.legacyId));
});

test('unknown impact and empty, duplicate, conflicting or malformed selections fail', () => {
  const catalog = loadCatalog(root);
  assert.throws(() => select(catalog, {mode: 'phase-end', changes: ['src/unknown/component.cs']}), /UNKNOWN_IMPACT/);
  // A deleted unmapped file selects nothing and is not unknown; a deleted mapped file still selects its consumers.
  assert.doesNotThrow(() => select(catalog, {mode: 'phase-end', changes: ['src/unknown/component.cs'], deleted: ['src/unknown/component.cs']}));
  assert(select(catalog, {mode: 'phase-end', changes: ['src/godot-game/core/Removed.cs'], deleted: ['src/godot-game/core/Removed.cs']})
    .selected.some(row => row.id === 'basic.pure'));
  assert.throws(() => select(catalog, {mode: 'phase-end', changes: [], deleted: ['src/unknown/component.cs']}), /SELECTION_DELETED/);
  assert.throws(() => select(catalog, {mode: 'case', value: 'A-47'}), /SELECTION_PLANNED/);
  assert.throws(() => select(catalog, {mode: 'case', value: 'basic.pure,basic.pure'}), /SELECTION_CASE/);
  assert.throws(() => select(catalog, {mode: 'case', value: 'basic.pure,A-47'}), /SELECTION_PLANNED/);
  assert.throws(() => select(catalog, {mode: 'full', value: '3'}), /SELECTION_CONFLICT/);
  assert.throws(() => select(catalog, {mode: 'phase-end', value: '5.0'}), /SELECTION_PHASE/);
});

test('catalog validation rejects malformed importance, duplicate order, references and missing source IDs', () => {
  for (const [change, message] of [
    [catalog => catalog.cases[0].importance = 'urgent', /CATALOG_IMPORTANCE/],
    [catalog => catalog.cases[0].order = catalog.cases[1].order, /CATALOG_RUN_ORDER/],
    [catalog => catalog.cases[0].group = 'rogue', /CATALOG_DANGLING_GROUP/],
    [catalog => catalog.cases[0].requirements = ['TEST-99'], /CATALOG_REQUIREMENT/],
    [catalog => catalog.cases[0].sourceIds = ['A-99'], /CATALOG_SOURCE_REFERENCE/],
    [catalog => catalog.cases[0].procedure = 'docs/missing.md#scope', /CATALOG_PROCEDURE/],
    [catalog => catalog.cases[0].procedure = '../reference.md#scope', /CATALOG_PROCEDURE/],
    [catalog => catalog.cases[0].procedure = 'C:/reference.md', /CATALOG_PROCEDURE/],
    [catalog => catalog.cases[0].actions = [], /CATALOG_METADATA/],
    // The only source that no row names. Without another one the rows that name it would fail first.
    [catalog => catalog.sources.delete('A-03'), /CATALOG_SOURCE_A01_A47/]
  ]) {
    const catalog = loadCatalog(root);
    change(catalog);
    assert.throws(() => validateCatalog(catalog), message);
  }
});

test('a source support rebind is distinct from a content helper behavior change', () => {
  const {supportStampOnly} = require('./catalog.cjs');
  const before = "[base+'foundation/FoundationRoot.cs',100,'" + 'a'.repeat(64) + "']\nreference(file)";
  const after = before.replace('100', '200').replace('a'.repeat(64), 'b'.repeat(64));
  assert.equal(supportStampOnly(before, after), true);
  assert.equal(supportStampOnly(before, before), false);
  assert.equal(supportStampOnly(before, after.replace('reference(file)', 'reference(other)')), false);
  assert.equal(supportStampOnly(before.replace('FoundationRoot', 'FoundationInput'),
    after.replace('FoundationRoot', 'FoundationInput')), true);
  assert.equal(supportStampOnly(before.replace('FoundationRoot', 'FoundationWorldInput'),
    after.replace('FoundationRoot', 'FoundationWorldInput')), false);
});

test('AssetCatalog_PythonPinChange_ReselectsEveryAssetSourceRow', () => {
  const catalog = loadCatalog(root);
  const sources = ids(catalog.cases.filter(row => row.tags.includes('asset-source') && row.status === 'required'));
  for (const file of ['python.cjs', 'python.json']) {
    const selected = ids(select(catalog, {mode: 'phase-end', value: 7,
      changes: ['src/godot-game/tools/asset-pipeline/' + file]}).selected);
    assert(sources.every(id => selected.includes(id)), file);
  }
  const testOnly = select(catalog, {mode: 'phase-end', value: 7,
    changes: ['src/godot-game/tools/asset-pipeline/prerequisites.test.cjs']}).selected;
  assert.deepEqual(ids(testOnly), ids(select(catalog, {mode: 'phase-end', value: 7, changes: []}).selected));
});

// A change confined to a feature folder of the split inspection code reselects the asset rows built on it
// (261208-1vt WR-01): the folder prefixes in the impact and input data cover files added by later splits.
test('AssetCatalog_InspectionFeatureFolderChange_ReselectsItsAssetRows', () => {
  const catalog = loadCatalog(root);
  const base = 'src/godot-game/game/inspection/';
  const selectedBy = file => ids(select(catalog, {mode: 'phase-end', value: 7, changes: [base + file]}).selected);
  const world = ids(catalog.cases.filter(row => row.tags.includes('asset-world') && row.status === 'required'));
  assert(world.length > 0);
  assert(world.every(id => selectedBy('world/WorldCanvas.cs').includes(id)));
  const inputRows = pattern => ids(catalog.cases.filter(row => row.status === 'required'
    && row.inputs?.includes(base + pattern)));
  for (const [file, folder] of [['rig/RigFigure.cs', 'rig/'], ['crowd/CrowdDefinitions.cs', 'crowd/']]) {
    const rows = inputRows(folder);
    assert(rows.length > 0, folder);
    assert(rows.every(id => selectedBy(file).includes(id)), file);
  }
});

// Phase 7 headless scenario rows (07-27): one driver per run group, owner 7 with phaseEnd, A-IDs only as sourceIds.
const campProcedure = '.planning/phases/07-camp-economy-and-development/07-SCENARIOS.md';
const campDrivers = {
  'camp.headless': 'src/godot-game/tests/scenarios/camp-headless.cjs',
  'camp.headless.lan': 'src/godot-game/tests/scenarios/camp-headless-lan.cjs'
};
const campRows = ['clock', 'sales', 'roles', 'gathering', 'hunting', 'safety', 'hauling', 'walls', 'repairs',
  'main-tiers', 'guards', 'clearing', 'places', 'night-inside', 'bell', 'sawmill', 'workshop', 'workers',
  'foraging', 'jobs', 'lan.races', 'lan.orders', 'lan.spectator']
  .map(suffix => 'camp.headless.' + suffix);
const camp = catalog => catalog.cases.filter(row => row.tags.includes('camp'));

test('CampCatalog_HeadlessRows_MatchDriversAndContract', () => {
  const catalog = loadCatalog(root);
  const stored = [];
  for (const [runGroup, driver] of Object.entries(campDrivers)) {
    if (!catalog.cases.some(row => row.runGroup === runGroup)) continue;
    const rows = select(catalog, {mode: 'group', value: runGroup}).selected.filter(row => row.runGroup === runGroup);
    assert.deepEqual(ids(rows), Object.keys(require(path.join(root, driver)).cases), runGroup);
    for (const row of rows) {
      assert.deepEqual([row.owner, row.status, row.adapter, row.group, row.tier, row.needsGameWindow, row.importance,
        row.phaseEnd], [7, 'required', 'scenario', 'camp.headless', 2, false, 'High', true], row.id);
      assert.deepEqual(row.tags, ['camp', 'headless'], row.id);
      assert.equal(row.procedure, campProcedure, row.id);
      assert.equal(row.driver, driver, row.id);
      assert(typeof row.rationale === 'string' && row.rationale.length > 20, row.id);
      assert(row.sourceIds.length > 0 && row.sourceIds.every(id => /^A-\d\d$/.test(id) && catalog.sources.has(id)),
        row.id);
      assert.deepEqual(row.roles, runGroup === 'camp.headless' ? ['solo'] : ['host', 'guest-1'],
        row.id);
    }
    stored.push(...ids(rows));
  }
  assert.deepEqual(stored, campRows);
  // The rendered rows (07-28) also carry the camp tag; this contract judges the headless ones.
  assert.deepEqual(ids(camp(catalog).filter(row => row.tags.includes('headless'))), campRows);
});

test('CampCatalog_Requirements_CoverAllTwentyTwo', () => {
  const catalog = loadCatalog(root);
  const owned = [...catalog.requirementOwners].filter(([, owner]) => owner === 7).map(([id]) => id).sort();
  assert.equal(owned.length, 22);
  const covered = [...new Set(camp(catalog).flatMap(row => row.requirements))].sort();
  assert.deepEqual(covered, owned);
  // The rendered rows (07-28) list contributing IDs inside the same 22-ID union.
  const renderedRows = camp(catalog).filter(row => row.tags.includes('rendered'));
  assert(renderedRows.length > 0);
  assert(renderedRows.every(row => row.requirements.every(id => owned.includes(id))), 'rendered IDs inside the union');
});

test('CampCatalog_Impact_SelectsOnlyCampRows', () => {
  const catalog = loadCatalog(root);
  for (const row of camp(catalog)) delete row.phaseEnd;
  // Every required camp row; the planned four-player variants (07-28; Phase 11, D-27 and D-45) are never selected.
  const stored = ids(camp(catalog).filter(row => row.status === 'required'));
  const planned = ids(camp(catalog).filter(row => row.status === 'planned'));
  assert(planned.every(id => id.endsWith('.four-player')), planned.join());
  const hub = ids(catalog.cases.filter(row => row.group === 'camp.inspection'));
  assert.equal(hub.length, 6);
  const pick = changes => select(catalog, {mode: 'phase-end', value: 8, changes}).selected;
  const procedure = pick([campProcedure]);
  const chosen = procedure.filter(row => row.tags.includes('camp'));
  assert.deepEqual(ids(chosen), stored);
  const omitted = select(catalog, {mode: 'phase-end', value: 8, changes: [campProcedure]}).omitted;
  assert(planned.every(id => omitted.some(row => row.id === id && row.status === 'planned')), 'variants stay planned');
  assert(chosen.every(row => row.reason === 'affected by camp'), chosen.map(row => row.reason).join());
  assert(!procedure.some(row => hub.includes(row.id)));
  assert(procedure.filter(row => row.id.startsWith('survivors.')).every(row => row.reason === 'phase baseline'));
  const core = pick(['src/godot-game/core/camp/RunCamp.cs']);
  assert(stored.every(id => core.some(row => row.id === id)));
  assert(!core.some(row => hub.includes(row.id)));
  // 07-29 1E-IN-03: each Phase 7 path selects every required Phase 7 row except the inspection hub rows, and the
  // text-data case module selects none of them (it is not a Phase 7 input).
  for (const file of ['core/camp/duty/BuildDuty.cs', 'game/foundation/camp/tabs/FoundationCampWindow.cs',
    'tests/verification/CampSeamTests.cs', 'tests/scenarios/camp-headless-lan.cjs', 'game/content/text/en.json']) {
    const chosen = ids(pick(['src/godot-game/' + file]).filter(row => row.tags.includes('camp')));
    assert.deepEqual(chosen, stored, file);
  }
  assert.deepEqual(pick(['src/godot-game/tools/asset-pipeline/cases/text-data.cjs'])
    .filter(row => row.tags.includes('camp')), []);
  assert.deepEqual(catalog.impact.camp, ['src/godot-game/core/', 'src/godot-game/game/foundation/',
    'src/godot-game/game/assets/ui/camp/', 'src/godot-game/tools/interface-art/',
    'src/godot-game/game/content/config/', 'src/godot-game/game/content/text/',
    'src/godot-game/game/content/packs/text-data.json', 'src/godot-game/tests/scenarios/',
    'src/godot-game/tools/lan-checks/', campProcedure, 'src/godot-game/tools/building-art/',
    'src/godot-game/game/assets/buildings/camp-buildings.svg',
    'src/godot-game/game/content/packs/camp-buildings.json', 'src/godot-game/tools/ground-art/',
    'src/godot-game/game/assets/world/ground.svg', 'src/godot-game/game/content/world/ground.json']);
});

// Every run screen draws the generated rust and blood sheet, so the sheet and its generator reach the inventory, the
// camp window and the solo world pictures.
test('InterfaceArt_Change_SelectsTheRunScreens', () => {
  const catalog = loadCatalog(root);
  for (const file of ['game/assets/ui/camp/last-camp.svg', 'tools/interface-art/generate.cjs']) {
    const chosen = ids(select(catalog, {mode: 'phase-end', value: 8, changes: ['src/godot-game/' + file]}).selected);
    for (const id of ['survivors.solo.inventory', 'camp.solo.window', 'gameplay-checks.rendered.world']) {
      assert(chosen.includes(id), file + ' ' + id);
    }
  }
});

// The data cases compare the configuration with the specification and the field tables, so each of these files alone
// runs them. The packs and world documents run the cases that follow a reference into them.
test('DataCases_FilesTheyCompare_SelectThem', () => {
  const catalog = loadCatalog(root);
  const chosen = file => ids(select(catalog, {mode: 'phase-end', value: 7, changes: [file]}).selected)
    .filter(id => id.startsWith('asset-pipeline.data.')).sort();
  const all = ['economy', 'foundation', 'items-combat', 'remaining', 'world', 'zombies']
    .map(id => 'asset-pipeline.data.' + id);
  const content = 'src/godot-game/game/content/';
  for (const file of ['specs/0.1/initial-spec.md', content + 'schema/fields-world.json',
    content + 'config/map-sites.json']) {
    assert.deepEqual(chosen(file), all, file);
  }
  assert(chosen(content + 'world/map.json').includes('asset-pipeline.data.world'));
  assert(chosen(content + 'packs/defenses.json').includes('asset-pipeline.data.world'));
  assert.deepEqual(chosen('src/godot-game/game/foundation/hud/HudRunScene.cs'), []);
});

// The camp world draws the generated building sheet, so the sheet, its pack and its generator reach the camp cases.
test('BuildingArt_Change_SelectsTheCampCases', () => {
  const catalog = loadCatalog(root);
  for (const file of ['game/assets/buildings/camp-buildings.svg', 'game/content/packs/camp-buildings.json',
    'tools/building-art/generate.cjs']) {
    const chosen = ids(select(catalog, {mode: 'phase-end', value: 8, changes: ['src/godot-game/' + file]}).selected);
    assert(chosen.includes('camp.solo.window'), file + ' camp.solo.window');
  }
});

// Every run screen shows the generated ground, so its sheet, its document and its generator reach the pictures of the
// world, the camp and the campaign.
test('GroundArt_Change_SelectsTheWorldPictures', () => {
  const catalog = loadCatalog(root);
  for (const file of ['game/assets/world/ground.svg', 'game/content/world/ground.json', 'tools/ground-art/generate.cjs']) {
    const chosen = ids(select(catalog, {mode: 'phase-end', value: 8, changes: ['src/godot-game/' + file]}).selected);
    for (const id of ['camp.solo.window', 'campaign.solo.portal', 'gameplay-checks.rendered.world']) {
      assert(chosen.includes(id), file + ' ' + id);
    }
  }
});

test('CampCatalog_RenderedInputs_ReselectRows', () => {
  const catalog = loadCatalog(root);
  const required = group => ids(catalog.cases.filter(row => row.group === group && row.status === 'required'));
  const pick = file => ids(select(catalog, {mode: 'phase-end', value: 8, changes: ['src/godot-game/' + file]}).selected);
  const covers = (file, groups) => {
    const chosen = pick(file);
    for (const group of groups) {
      const rows = required(group);
      assert(rows.length > 0 && rows.every(id => chosen.includes(id)), file + ' ' + group);
    }
  };
  // 07-29 1E-WR-01: the engine project, assets, packs, LAN abstractions and rendered tooling reach the rows.
  for (const file of ['game/project.godot', 'game/KingdomZombies.csproj', 'game/assets/README.md',
    'game/content/packs/delivery.json', 'game/content/packs/compatibility.json', 'game/content/pack-index.json',
    'tools/gameplay-checks/rendered.cjs']) {
    covers(file, ['camp.solo', 'camp.lan']);
  }
  covers('multiplayer-abstractions/README.md', ['camp.lan']);
  // 07-29 2R2-IN-05: the hub rows run the same engine project and compile from the same game project file.
  for (const file of ['tools/asset-pipeline/evidence.cjs', 'tools/asset-pipeline/content.cjs',
    'tools/gameplay-checks/rendered.cjs', 'game/content/packs/delivery.json', 'game/project.godot',
    'game/KingdomZombies.csproj']) {
    covers(file, ['camp.inspection']);
  }
});

test('CampCatalog_ReleaseRows_StayPlannedForRelease', () => {
  const catalog = loadCatalog(root);
  const release = ['A-06', 'A-10', 'A-11', 'A-12', 'A-13', 'A-15', 'A-18', 'A-19', 'A-20', 'A-21', 'A-25', 'A-29'];
  assert.deepEqual(ids(catalog.cases.filter(row => /^A-\d\d$/.test(row.id) && row.owner === 7)), release);
  for (const id of release) {
    const row = catalog.cases.find(entry => entry.id === id);
    assert.deepEqual([row.owner, row.status], [7, 'planned'], id);
  }
  const rows = catalog.cases.filter(row => row.id.startsWith('camp.'));
  assert(rows.length > 0 && rows.every(row => !/A-\d\d/.test(row.id)));
});

test('CampCatalog_Groups_DeclareRenderedGroups', () => {
  const {declared} = loadCatalog(root);
  for (const group of ['camp.headless', 'camp.solo', 'camp.lan']) assert(declared.groups.includes(group), group);
  for (const group of ['camp.headless', 'camp.headless.lan', 'camp.solo', 'camp.lan',
    'camp.lan.four-player']) {
    assert(declared.runGroups.includes(group), group);
  }
  // 07-28: ten solo rows, four required LAN rows and their four planned four-player variants.
  const catalog = loadCatalog(root);
  const inRun = (group, status) => catalog.cases.filter(row => row.runGroup === group && row.status === status);
  assert.equal(inRun('camp.solo', 'required').length, 10);
  assert.equal(inRun('camp.lan', 'required').length, 4);
  assert.equal(inRun('camp.lan.four-player', 'planned').length, 4);
  assert.equal(catalog.cases.filter(row => row.runGroup === 'camp.lan.four-player').length, 4);
});

// The headless rows of the campaign have the tag campaign. The tag camp belongs to the rows of the camp economy.
const campaignProcedure = '.planning/phases/08-zombie-campaign-and-outcomes/08-SCENARIOS.md';
const campaignDrivers = {
  'campaign.headless': ['src/godot-game/tests/scenarios/campaign-headless.cjs', ['solo']],
  'campaign.headless.lan': ['src/godot-game/tests/scenarios/campaign-headless-lan.cjs',
    ['host', 'guest-1', 'guest-2', 'guest-3']],
};
// The place of a row in its group and what it proves.
const campaignContract = {
  nights: [1, ['WORLD-03', 'ZOMB-03', 'ZOMB-04', 'ZOMB-08'], ['A-02']],
  sources: [2, ['ZOMB-04', 'ZOMB-06', 'ZOMB-07'], ['A-02', 'A-35']],
  defenders: [3, ['ZOMB-05', 'ZOMB-03'], ['A-34']],
  retaliation: [4, ['ZOMB-06', 'ZOMB-07'], ['A-34', 'A-35']],
  archetypes: [5, ['ZOMB-01', 'COMBAT-07'], ['A-31', 'A-32']],
  belongings: [6, ['ZOMB-02', 'COMBAT-04'], ['A-14', 'A-26', 'A-32']],
  retreat: [7, ['ZOMB-08'], ['A-02', 'A-36']],
  barriers: [8, ['WORLD-01', 'WORLD-02'], ['A-17', 'A-33']],
  assault: [9, ['ARMY-01', 'ARMY-02'], ['A-37', 'A-16']],
  returns: [10, ['ARMY-03'], ['A-37']],
  defeat: [11, ['RUN-05'], ['A-07']],
  victory: [12, ['RUN-06', 'RUN-07'], ['A-08', 'A-09']],
  exploration: [13, ['WORLD-01'], ['A-17', 'A-33']],
  'lan.start': [1, ['WORLD-01', 'ZOMB-03'], ['A-01', 'A-02']],
  'lan.waves': [2, ['ZOMB-05', 'ZOMB-06', 'ZOMB-07'], ['A-34', 'A-35']],
  'lan.orders': [3, ['ARMY-02'], ['A-37']],
  'lan.outcomes': [4, ['RUN-07'], ['A-08', 'A-09']],
  'lan.exploration': [5, ['WORLD-01'], ['A-33']],
};
const campaign = catalog => catalog.cases.filter(row => row.tags.includes('campaign'));

test('CampaignCatalog_HeadlessRows_MatchDriversAndContract', () => {
  const catalog = loadCatalog(root);
  assert(catalog.cases.some(row => row.runGroup === 'campaign.headless'));
  const owned = [...catalog.requirementOwners].filter(([, owner]) => owner === 8).map(([id]) => id);
  for (const [runGroup, [driver, roles]] of Object.entries(campaignDrivers)) {
    const rows = select(catalog, {mode: 'group', value: 'campaign.headless'}).selected
      .filter(row => row.runGroup === runGroup);
    assert.deepEqual(ids(rows), Object.keys(require(path.join(root, driver)).cases), runGroup);
    for (const row of rows) {
      assert.deepEqual([row.owner, row.status, row.adapter, row.group, row.tier, row.needsGameWindow, row.importance,
        row.phaseEnd], [8, 'required', 'scenario', 'campaign.headless', 2, false, 'High', true], row.id);
      assert.deepEqual(row.tags, ['campaign', 'headless'], row.id);
      assert.deepEqual([row.procedure, row.driver, row.roles], [campaignProcedure, driver, roles], row.id);
      assert(typeof row.rationale === 'string' && row.rationale.length > 20, row.id);
      assert(row.requirements.length > 0 && row.requirements.every(id => owned.includes(id)), row.id);
      assert(row.sourceIds.length > 0 && row.sourceIds.every(id => /^A-\d\d$/.test(id) && catalog.sources.has(id)),
        row.id);
      const page = fs.readFileSync(path.join(root, campaignProcedure), 'utf8');
      assert(page.includes('`' + row.id + '`'), row.id + ' stands on the scenario page');
    }
  }
  assert.deepEqual(ids(campaign(catalog).filter(row => row.tags.includes('headless'))).sort(),
    Object.keys(campaignContract).map(name => 'campaign.headless.' + name).sort());
  for (const [name, [order, requirements, sourceIds]] of Object.entries(campaignContract)) {
    const row = catalog.cases.find(entry => entry.id === 'campaign.headless.' + name);
    assert.deepEqual([row?.order, row?.requirements, row?.sourceIds], [order, requirements, sourceIds], name);
  }
});

// The rows of the saves. A row is planned until the plan that owns it gives its driver the case, so both states are
// right, and the required ones are always the cases of the driver.
const persistenceProcedure = '.planning/phases/09-persistence-and-complete-player-experience/09-SCENARIOS.md';
const persistenceDrivers = {
  'persistence.headless': 'src/godot-game/tests/scenarios/persistence-headless.cjs',
  'persistence.headless.lan': 'src/godot-game/tests/scenarios/persistence-headless-lan.cjs',
};
const fourPlayers = ['host', 'guest-1', 'guest-2', 'guest-3'];
// The place of a row in its group, what it proves and who plays.
const persistenceContract = {
  battle: [1, ['SAVE-01', 'SAVE-03'], ['A-41'], ['solo']],
  list: [2, ['SAVE-02', 'SAVE-04', 'SAVE-07', 'SAVE-08', 'DATA-04', 'UX-04'], ['A-44'], ['solo']],
  saves: [3, ['SAVE-01', 'SAVE-02', 'WORLD-04'], ['A-30'], ['solo']],
  exit: [4, ['SAVE-01', 'SAVE-05'], ['A-40'], ['solo', 'guest-1']],
  settings: [5, ['DATA-01', 'DATA-02', 'DATA-03', 'SAVE-06'], ['A-42'], ['solo']],
  killed: [6, ['SAVE-04'], ['A-44'], ['solo']],
  'lan.compatibility': [1, ['SESSION-01'], ['A-38'], ['host', 'guest-1', 'guest-2']],
  'lan.host': [2, ['SESSION-04', 'SAVE-01', 'WORLD-07'], ['A-28'], fourPlayers],
  'lan.return': [3, ['SESSION-05'], ['A-39'], fourPlayers],
  'lan.join': [4, ['SESSION-02', 'SESSION-03', 'WORLD-04', 'WORLD-06', 'UX-03'], ['A-38', 'A-45'], fourPlayers],
  'lan.loss': [5, ['SESSION-06', 'SAVE-01'], ['A-40'], fourPlayers],
};
test('PersistenceCatalog_HeadlessRows_MatchDriversAndContract', () => {
  const catalog = loadCatalog(root);
  const page = fs.readFileSync(path.join(root, persistenceProcedure), 'utf8');
  const rows = catalog.cases.filter(row => row.group === 'persistence.headless');
  assert.deepEqual(ids(rows).sort(), Object.keys(persistenceContract).map(name => 'persistence.headless.' + name).sort());
  for (const [name, [order, requirements, sourceIds, roles]] of Object.entries(persistenceContract)) {
    const row = rows.find(entry => entry.id === 'persistence.headless.' + name);
    const runGroup = name.startsWith('lan.') ? 'persistence.headless.lan' : 'persistence.headless';
    assert.deepEqual([row.order, row.requirements, row.sourceIds, row.roles, row.runGroup],
      [order, requirements, sourceIds, roles, runGroup], row.id);
    assert.deepEqual([row.owner, row.adapter, row.tier, row.needsGameWindow, row.importance, row.phaseEnd, row.procedure,
      row.driver], [9, 'scenario', 2, false, 'High', true, persistenceProcedure, persistenceDrivers[runGroup]], row.id);
    assert.deepEqual(row.tags, ['persistence', 'headless'], row.id);
    assert(typeof row.rationale === 'string' && row.rationale.length > 20, row.id);
    assert.equal(row.freshProcessReason?.length > 20, runGroup.endsWith('.lan'), row.id);
    assert(row.requirements.every(id => catalog.requirementOwners.get(id) === 9), row.id + ' proves phase 9');
    assert(row.sourceIds.every(id => catalog.sources.has(id)), row.id);
    assert(page.includes('`' + row.id + '`'), row.id + ' stands on the scenario page');
    assert(['planned', 'required'].includes(row.status), row.id);
    if (row.status === 'planned') {
      assert.throws(() => select(catalog, {mode: 'case', value: row.id}), {message: 'SELECTION_PLANNED ' + row.id});
    }
  }
  for (const [runGroup, driver] of Object.entries(persistenceDrivers)) {
    const required = rows.filter(row => row.runGroup === runGroup && row.status === 'required');
    assert.deepEqual(ids(required.sort((a, b) => a.order - b.order)), Object.keys(require(path.join(root, driver)).cases),
      runGroup);
  }
});

// The rows of the saves with a window: the same page, no phaseEnd, and a host with one guest on this PC.
const savesInWindows = {
  'persistence.solo': ['src/godot-game/tests/scenarios/persistence-solo.cjs', ['solo'],
    ['persistence', 'rendered', 'solo-rendered', 'inspection']],
  'persistence.lan': ['src/godot-game/tests/scenarios/persistence-lan.cjs', ['host', 'guest-1'],
    ['persistence', 'rendered', 'lan', 'solo-rendered', 'inspection']],
};
const savesInWindowsContract = {
  'solo.screens': ['persistence.solo', 1, ['UX-01', 'UX-02', 'SAVE-02'], ['A-46']],
  'solo.play-on': ['persistence.solo', 2, ['WORLD-07', 'UX-02'], ['A-24']],
  'solo.surfaces': ['persistence.solo.expanded', 1, ['UX-01', 'UX-05', 'UX-07'], ['A-46']],
  'solo.surfaces-large': ['persistence.solo.large', 1, ['UX-01', 'UX-05', 'UX-07'], ['A-46']],
  'lan.join': ['persistence.lan', 1, ['SESSION-01', 'SESSION-02', 'UX-03', 'WORLD-06'], ['A-38', 'A-45']],
  'lan.return': ['persistence.lan', 2, ['SESSION-05', 'UX-03'], ['A-39']],
  'lan.loss': ['persistence.lan', 3, ['SESSION-06', 'UX-06'], ['A-40', 'A-34']],
};
const persistence = catalog => catalog.cases.filter(row => row.tags.includes('persistence'));
const savesRendered = (catalog, status) => persistence(catalog).filter(row => Object.hasOwn(savesInWindows, row.group)
  && row.status === status);

test('PersistenceCatalog_RenderedRows_MatchDriversAndContract', () => {
  const catalog = loadCatalog(root);
  const {groupLimit} = require('./scenario-group.cjs');
  const page = fs.readFileSync(path.join(root, persistenceProcedure), 'utf8');
  assert.deepEqual(ids(savesRendered(catalog, 'required')).sort(), Object.keys(savesInWindowsContract)
    .map(name => 'persistence.' + name).sort());
  for (const [group, [file, roles, tags]] of Object.entries(savesInWindows)) {
    const driver = require(path.join(root, file));
    const rows = select(catalog, {mode: 'group', value: group}).selected;
    assert.deepEqual(ids(rows).sort(), Object.keys(driver.cases).filter(id => !id.endsWith('.four-player')).sort(), group);
    for (const row of rows) {
      assert.deepEqual([row.owner, row.status, row.adapter, row.tier, row.needsGameWindow, row.importance, row.phaseEnd,
        row.procedure, row.driver], [9, 'required', 'scenario', 3, true, 'High', undefined, persistenceProcedure, file],
      row.id);
      assert.deepEqual([row.roles, row.tags], [roles, tags], row.id);
      assert.deepEqual([row.runGroup, row.order, row.requirements, row.sourceIds],
        savesInWindowsContract[row.id.replace('persistence.', '')], row.id);
      assert(row.freshProcessReason?.length > 20 && row.rationale?.length > 20, row.id);
      assert(row.requirements.every(id => catalog.requirementOwners.get(id) === 9), row.id + ' proves phase 9');
      assert(row.sourceIds.every(id => catalog.sources.has(id)), row.id);
      assert(page.includes('### ') && page.split('\n').some(line => line.startsWith('### ')
        && line.endsWith('`' + row.id + '`')), row.id + ' has its section on the page');
    }
    for (const runGroup of new Set(rows.map(row => row.runGroup))) {
      const chosen = ids(rows.filter(row => row.runGroup === runGroup));
      assert.equal(groupLimit(driver, chosen), driver.budgetMs(chosen) + 5 * 60_000, runGroup);
    }
  }
});

test('PersistenceCatalog_FourPlayerForms_StayPlannedForPhaseEleven', () => {
  const catalog = loadCatalog(root);
  const forms = savesRendered(catalog, 'planned');
  const lan = savesRendered(catalog, 'required').filter(row => row.group === 'persistence.lan');
  assert.deepEqual(ids(forms), ids(lan).map(id => id + '.four-player'));
  for (const [index, row] of forms.entries()) {
    assert.deepEqual([row.owner, row.runGroup, row.variantOf, row.tier, row.order, row.phaseEnd], [11,
      'persistence.lan.four-player', lan[index].id, 3, lan[index].order, undefined], row.id);
    assert.deepEqual(row.roles, fourPlayers, row.id);
    for (const word of ['Phase 11', '06-CONTEXT D-49', 'U-11', 'U-22']) assert(row.rationale.includes(word), row.id);
    assert.throws(() => select(catalog, {mode: 'case', value: row.id}), {message: 'SELECTION_PLANNED ' + row.id});
    for (const query of [{mode: 'full'}, {mode: 'phase-end', value: 9, changes: ['src/godot-game/core/']}]) {
      assert(!ids(select(catalog, query).selected).includes(row.id), row.id + ' ' + query.mode);
    }
  }
});

test('PersistenceCatalog_PhaseNine_LeavesOnlyReleaseRowsPlanned', () => {
  const catalog = loadCatalog(root);
  const headless = catalog.cases.filter(row => row.group === 'persistence.headless');
  assert.deepEqual([headless.length, headless.filter(row => row.status === 'planned').length], [11, 0]);
  const open = catalog.cases.filter(row => row.owner === 9 && row.status === 'planned');
  assert.equal(open.length, 15);
  assert(open.every(row => /^A-\d\d$/.test(row.id)), ids(open).join());
});

test('PersistenceCatalog_Requirements_EachHasARow', () => {
  const catalog = loadCatalog(root);
  const owned = [...catalog.requirementOwners].filter(([, owner]) => owner === 9).map(([id]) => id).sort();
  const rows = [...persistence(catalog), ...catalog.cases.filter(row => persistenceIds.includes(row.id))]
    .filter(row => row.status === 'required');
  const proven = new Set(rows.flatMap(row => row.requirements));
  assert(owned.length > 0);
  assert.deepEqual(owned.filter(id => !proven.has(id)), []);
});

test('PersistenceCatalog_Impact_SelectsTheRowsInWindows', () => {
  const catalog = loadCatalog(root);
  for (const row of persistence(catalog)) delete row.phaseEnd;
  const stored = ids(savesRendered(catalog, 'required'));
  for (const file of [persistenceProcedure, 'src/godot-game/core/run/RunWorld.cs',
    'src/godot-game/game/foundation/setup/SetupScreen.cs', 'src/godot-game/game/content/config/session-save.json',
    'src/godot-game/game/content/text/en.json', 'src/godot-game/game/content/world/map.json',
    'src/godot-game/tests/scenarios/persistence-window.cjs', 'src/godot-game/tests/scenarios/persistence-lan.cjs',
    'src/godot-game/tools/lan-checks/network.cjs', 'src/godot-game/tools/gameplay-checks/run-menu.cjs']) {
    const chosen = ids(select(catalog, {mode: 'phase-end', value: 10, changes: [file]}).selected);
    assert.deepEqual(stored.filter(id => !chosen.includes(id)), [], file);
  }
  const other = ids(select(catalog, {mode: 'phase-end', value: 10, changes: [campProcedure]}).selected);
  assert.deepEqual(stored.filter(id => other.includes(id)), []);
});

// The table of the page names a place for each rendered check of the UI contract. A place is a window row, a picture of
// plan 09-22 or a test, and each of them must exist.
const savesChecks = [...Array.from({length: 13}, (_, index) => String(index + 1)), 'UI 25', 'UI 26', 'UI 42', 'UI 44'];
const quoted = text => [...text.matchAll(/`([^`]+)`/g)].map(([, name]) => name);
function savesTable(page, {rows, texts, sources}) {
  const [, section = ''] = page.split('### From rendered check to row');
  const lines = section.split(/\r?\n/).filter(line => /^\| (?:UI )?\d+ \|/.test(line))
    .map(line => line.split('|').slice(1, -1).map(cell => cell.trim()));
  if (lines.map(([check]) => check).join() !== savesChecks.join()) return 'the table lists ' + lines.map(([check]) => check);
  for (const [check, byRow, elsewhere, ...more] of lines) {
    if (more.length || elsewhere === undefined) return check + ' has not three cells';
    const named = quoted(byRow).filter(name => !/^entry\./.test(name)).flatMap(name => name === 'surfaces'
      ? ['solo.surfaces', 'solo.surfaces-large'] : [name]);
    if (!named.length) return check + ' has no row';
    const wrong = named.find(name => !rows.includes('persistence.' + name));
    if (wrong) return check + ' names no existing row ' + wrong;
    const text = quoted(byRow + elsewhere).find(name => /^entry\./.test(name) && !texts.includes(name));
    if (text) return check + ' names no existing text ' + text;
    const point = [...elsewhere.matchAll(/Picture (\d+)/g)].find(([, number]) => number < 1 || number > 12);
    if (point) return check + ' names no existing ' + point[0];
    const tests = quoted(elsewhere).filter(name => !/^entry\./.test(name));
    const classes = tests.filter(name => name.endsWith('Tests'));
    const missing = classes.find(name => !sources.has(name));
    if (missing) return check + ' names no existing class ' + missing;
    const method = tests.find(name => !classes.includes(name) && !classes.some(owner =>
      sources.get(owner).includes(' ' + name + '(')));
    if (method) return check + ' names no existing test ' + method;
    if (elsewhere && !/Picture \d/.test(elsewhere) && !tests.length) return check + ' names nothing for its other parts';
  }
  return null;
}

test('PersistenceChecks_EachRenderedCheck_HasARow', () => {
  const page = fs.readFileSync(path.join(root, persistenceProcedure), 'utf8');
  const folder = path.join(root, 'src/godot-game/tests/verification');
  const known = {rows: ids(savesRendered(loadCatalog(root), 'required')),
    texts: JSON.parse(fs.readFileSync(path.join(root, 'src/godot-game/game/content/text/en.json'), 'utf8')).rows
      .map(({id}) => id),
    sources: new Map(fs.readdirSync(folder).filter(name => name.endsWith('Tests.cs')).map(name => [name.slice(0, -3),
      fs.readFileSync(path.join(folder, name), 'utf8')]))};
  assert.equal(savesTable(page, known), null);
  const broken = (from, to) => {
    assert(page.includes(from), from);
    return savesTable(page.replace(from, to), known);
  };
  assert.match(savesTable('', known), /^the table lists/);
  assert.match(savesTable(page.replace(/^\| 9 \|.*\n/m, ''), known), /^the table lists/);
  assert.match(broken('| UI 44 | `lan.loss` | |', '| UI 44 | | |'), /^UI 44 has no row/);
  assert.match(broken('| UI 44 | `lan.loss` |', '| UI 44 | `lan.lost` |'), /^UI 44 names no existing row lan\.lost/);
  assert.match(broken('Picture 12: four', 'Picture 13: four'), /^12 names no existing Picture 13/);
  assert.match(broken('`SetupModelTests`', '`SetupTests`'), /^2 names no existing class SetupTests/);
  assert.match(broken('`SevenTargets_Scroll`', '`EightTargets_Scroll`'), /^9 names no existing test EightTargets_Scroll/);
  assert.match(broken('`entry.back`', '`entry.nothing`'), /^8 names no existing text entry\.nothing/);
  assert.match(broken('Picture 1: the recovery line', 'the recovery line'), /^1 names nothing for its other parts/);
  assert.equal(savesTable(page, {...known, rows: known.rows.filter(id => id !== 'persistence.solo.surfaces-large')}),
    '2 names no existing row solo.surfaces-large');
});

// The rows with a window: the same page, no phaseEnd, and one owned viewport for each run group.
const campaignRendered = {
  'campaign.solo': ['src/godot-game/tests/scenarios/campaign-solo.cjs', ['solo'], ['campaign', 'rendered',
    'solo-rendered', 'inspection']],
  'campaign.lan': ['src/godot-game/tests/scenarios/campaign-lan.cjs', ['host', 'guest-1'], ['campaign', 'rendered', 'lan',
    'solo-rendered', 'inspection']],
};
const fourPlayer = '.four-player';
const campaignRenderedContract = {
  'solo.map': [1, ['WORLD-01', 'WORLD-03'], ['A-17']],
  'solo.night': [2, ['WORLD-03', 'ZOMB-04'], ['A-02']],
  'solo.portal': [3, ['ZOMB-07'], ['A-34']],
  'solo.rally': [4, ['ARMY-02', 'ARMY-03'], ['A-37']],
  'solo.victory': [5, ['RUN-06'], ['A-08']],
  'solo.defeat': [6, ['RUN-05', 'RUN-07'], ['A-07', 'A-09']],
  'solo.expanded': [7, ['ARMY-02', 'RUN-05', 'RUN-06'], ['A-08']],
  'lan.night': [1, ['ZOMB-04'], ['A-02']],
  'lan.rally': [2, ['ARMY-02', 'ARMY-03'], ['A-37']],
  'lan.outcomes': [3, ['RUN-07'], ['A-08', 'A-09']],
};

test('CampaignCatalog_RenderedRows_MatchDriversAndContract', () => {
  const catalog = loadCatalog(root);
  const {groupLimit} = require('./scenario-group.cjs');
  const owned = [...catalog.requirementOwners].filter(([, owner]) => owner === 8).map(([id]) => id);
  const page = fs.readFileSync(path.join(root, campaignProcedure), 'utf8');
  const rendered = campaign(catalog).filter(row => row.tags.includes('rendered') && row.status === 'required');
  assert.deepEqual(ids(rendered).sort(), Object.keys(campaignRenderedContract).map(name => 'campaign.' + name).sort());
  for (const [group, [file, roles, tags]] of Object.entries(campaignRendered)) {
    const driver = require(path.join(root, file));
    const rows = select(catalog, {mode: 'group', value: group}).selected;
    assert.deepEqual(ids(rows), Object.keys(driver.cases).filter(id => !id.endsWith(fourPlayer)), group);
    for (const row of rows) {
      assert.deepEqual([row.owner, row.status, row.adapter, row.group, row.tier, row.needsGameWindow, row.importance,
        row.phaseEnd], [8, 'required', 'scenario', group, 3, true, 'High', undefined], row.id);
      assert.deepEqual(row.tags, tags, row.id);
      assert.deepEqual([row.procedure, row.driver, row.roles], [campaignProcedure, file, roles], row.id);
      assert(row.freshProcessReason?.length > 20 && row.rationale?.length > 20, row.id);
      assert(row.requirements.length > 0 && row.requirements.every(id => owned.includes(id)), row.id);
      assert(row.sourceIds.length > 0 && row.sourceIds.every(id => catalog.sources.has(id)), row.id);
      assert(page.includes('`' + row.id + '`'), row.id + ' stands on the scenario page');
      const [order, requirements, sourceIds] = campaignRenderedContract[row.id.replace('campaign.', '')];
      assert.deepEqual([row.order, row.requirements, row.sourceIds], [order, requirements, sourceIds], row.id);
    }
    for (const runGroup of new Set(rows.map(row => row.runGroup))) {
      const chosen = ids(rows.filter(row => row.runGroup === runGroup));
      assert.equal(groupLimit(driver, chosen), driver.budgetMs(chosen) + 5 * 60_000, runGroup);
    }
  }
});

const campaignLan = (catalog, status) => catalog.cases.filter(row => row.group === 'campaign.lan' && row.status === status);

test('CampaignCatalog_RenderedLan_HostAndOneGuestOnly', () => {
  const catalog = loadCatalog(root);
  const required = campaignLan(catalog, 'required');
  assert.deepEqual(ids(required), ['night', 'rally', 'outcomes'].map(name => 'campaign.lan.' + name));
  for (const row of required) {
    assert.deepEqual([row.roles, row.runGroup, row.variantOf], [['host', 'guest-1'], 'campaign.lan', undefined], row.id);
  }
  const phaseEnd = ids(select(catalog, {mode: 'phase-end', value: 8, changes: []}).selected);
  assert(ids(required).every(id => phaseEnd.includes(id)), 'the phase end runs them');
});

test('CampaignCatalog_FourPlayerVariants_StayPlannedForPhaseEleven', () => {
  const catalog = loadCatalog(root);
  const variants = campaignLan(catalog, 'planned');
  assert.deepEqual(ids(variants), ids(campaignLan(catalog, 'required')).map(id => id + fourPlayer));
  for (const row of variants) {
    assert.deepEqual([row.owner, row.runGroup, row.variantOf, row.tier, row.phaseEnd], [11, 'campaign.lan' + fourPlayer,
      row.id.slice(0, -fourPlayer.length), 3, undefined], row.id);
    assert.deepEqual(row.roles, ['host', 'guest-1', 'guest-2', 'guest-3'], row.id);
    for (const word of ['Phase 11', '06-CONTEXT D-49', 'U-11', 'U-22']) assert(row.rationale.includes(word), row.id);
    assert.throws(() => select(catalog, {mode: 'case', value: row.id}), /SELECTION_PLANNED/);
    for (const query of [{mode: 'full'}, {mode: 'phase-end', value: 8, changes: ['src/godot-game/core/']}]) {
      assert(!ids(select(catalog, query).selected).includes(row.id), row.id + ' ' + query.mode);
    }
  }
});

// The table on the scenario page gives each rendered check of the UI contract to a window row or to a test class.
const checkNames = [...Array.from({length: 13}, (_, index) => String(index + 1)), 'Backstop', 'Backstop', 'Backstop'];
function checkTable(page, rows, classes) {
  const [, section = ''] = page.split('### From rendered check to row');
  const lines = section.split(/\r?\n/).filter(line => /^\| (?:\d+ |Backstop:)/.test(line));
  const names = lines.map(line => /^\| (\d+|Backstop)/.exec(line)[1]);
  if (names.join() !== checkNames.join()) return 'the table lists the checks ' + names.join();
  for (const line of lines) {
    const [, check, places] = line.split('|').map(cell => cell.trim());
    if (/planned: \d\d-\d\d/.test(places)) return check + ' is still open';
    const named = [...places.matchAll(/`(campaign\.[a-z.-]+|[A-Z]\w+Tests)`/g)].map(([, name]) => name);
    if (!named.length && places !== 'every campaign window row') return check + ' has no row';
    const wrong = named.find(name => !rows.includes(name) && !classes.includes(name));
    if (wrong) return check + ' names no existing ' + wrong;
  }
  return null;
}

test('CampaignChecks_EachRenderedCheck_HasARow', () => {
  const page = fs.readFileSync(path.join(root, campaignProcedure), 'utf8');
  const rows = ids(campaign(loadCatalog(root)).filter(row => row.tags.includes('rendered') && row.status === 'required'));
  const classes = fs.readdirSync(path.join(root, 'src/godot-game/tests/verification'))
    .filter(name => name.endsWith('Tests.cs')).map(name => name.slice(0, -3));
  assert.equal(checkTable(page, rows, classes), null);
  assert(rows.length > 0, 'the word "every" needs rows');
  assert.match(checkTable(page.replace(/^\| 9 .*\n/m, ''), rows, classes), /lists the checks/);
  assert.match(checkTable('', rows, classes), /lists the checks/);
  assert.match(checkTable(page, rows.filter(id => id !== 'campaign.solo.portal'), classes),
    /names no existing campaign\.solo\.portal/);
  assert.match(checkTable(page, rows, classes.filter(name => name !== 'MapViewTests')), /names no existing MapViewTests/);
  assert.match(checkTable(page.replace('| `campaign.lan.night` |', '| `campaign.lan.night` (planned: 00-00) |'), rows, classes),
    /is still open/);
});

test('CampaignCatalog_Requirements_CoverAllNineteen', () => {
  const catalog = loadCatalog(root);
  const owned = [...catalog.requirementOwners].filter(([, owner]) => owner === 8).map(([id]) => id).sort();
  assert.equal(owned.length, 19);
  assert.deepEqual([...new Set(campaign(catalog).flatMap(row => row.requirements))].sort(), owned);
});

test('CampaignCatalog_Impact_SelectsCampaignRows', () => {
  const catalog = loadCatalog(root);
  for (const row of campaign(catalog)) delete row.phaseEnd;
  const stored = ids(campaign(catalog).filter(row => row.status === 'required'));
  assert(stored.length > 0);
  for (const file of [campaignProcedure, 'src/godot-game/core/campaign/RunCampaign.cs',
    'src/godot-game/game/foundation/campaign/CampaignSounds.cs', 'src/godot-game/game/content/config/zombies.json',
    'src/godot-game/game/content/text/en.json', 'src/godot-game/game/content/world/map.json',
    'src/godot-game/game/content/packs/text-data.json', 'src/godot-game/tests/scenarios/campaign-headless.cjs',
    'src/godot-game/tools/lan-checks/network.cjs', 'src/godot-game/game/assets/ui/camp/last-camp.svg',
    'src/godot-game/tools/interface-art/generate.cjs', 'src/godot-game/tools/building-art/generate.cjs',
    'src/godot-game/game/assets/buildings/camp-buildings.svg',
    'src/godot-game/game/content/packs/camp-buildings.json', 'src/godot-game/tools/ground-art/generate.cjs',
    'src/godot-game/game/assets/world/ground.svg', 'src/godot-game/game/content/world/ground.json']) {
    const chosen = select(catalog, {mode: 'phase-end', value: 9, changes: [file]}).selected
      .filter(row => row.tags.includes('campaign'));
    assert.deepEqual(ids(chosen), stored, file);
    assert(chosen.every(row => row.reason === 'declared input changed'
      || row.reason.startsWith('affected by ') && row.reason.includes('campaign')), file);
  }
  const other = select(catalog, {mode: 'phase-end', value: 9, changes: [campProcedure]}).selected;
  assert(!other.some(row => row.tags.includes('campaign')));
});

// U-11: a changed table, schema or specification runs the six checks of the data.
test('CampaignCatalog_AssetData_ConfigSchemaAndSpecificationSelectSixCases', () => {
  const catalog = loadCatalog(root);
  const six = ids(catalog.cases.filter(row => row.tags.includes('asset-data')));
  assert.deepEqual(six, ['foundation', 'items-combat', 'economy', 'world', 'zombies', 'remaining']
    .map(name => 'asset-pipeline.data.' + name));
  const pick = file => ids(select(catalog, {mode: 'phase-end', value: 9, changes: [file]}).selected);
  for (const file of ['src/godot-game/game/content/config/zombie-loot.json',
    'src/godot-game/game/content/schema/fields-foundation.json', 'specs/0.1/initial-spec.md']) {
    const chosen = pick(file);
    assert(six.every(id => chosen.includes(id)), file);
  }
  const code = pick('src/godot-game/core/campaign/RunCampaign.cs');
  assert(six.every(id => !code.includes(id)), 'code selects no data case');
});

test('CampaignCatalog_ReleaseRows_StayPlanned', () => {
  const catalog = loadCatalog(root);
  const release = ['A-01', 'A-02', 'A-07', 'A-08', 'A-09', 'A-14', 'A-16', 'A-17', 'A-26', 'A-31', 'A-32', 'A-33',
    'A-36', 'A-37'];
  assert.deepEqual(ids(catalog.cases.filter(row => /^A-\d\d$/.test(row.id) && row.owner === 8)), release);
  assert(catalog.cases.filter(row => release.includes(row.id)).every(row => row.status === 'planned'));
  assert(campaign(catalog).every(row => !/A-\d\d/.test(row.id)));
});

// Phase 7 rendered rows (07-28): owner 7, tier 3, no phaseEnd (OQ5), one driver per run group, A-IDs only as
// sourceIds, a host and one guest on the development PC (06-CONTEXT D-49).
const renderedDrivers = {
  'camp.solo': 'src/godot-game/tests/scenarios/camp-solo.cjs',
  'camp.lan': 'src/godot-game/tests/scenarios/camp-lan.cjs'
};
const campRendered = catalog => catalog.cases.filter(row => row.tags.includes('camp')
  && row.tags.includes('rendered'));

test('CampCatalog_RenderedRows_MatchDriversAndContract', () => {
  const catalog = loadCatalog(root);
  const {groupLimit} = require('./scenario-group.cjs');
  const owned = [...catalog.requirementOwners].filter(([, owner]) => owner === 7).map(([id]) => id);
  const solo = require(path.join(root, renderedDrivers['camp.solo']));
  const lan = require(path.join(root, renderedDrivers['camp.lan']));
  const soloIds = ids(select(catalog, {mode: 'group', value: 'camp.solo'}).selected);
  const lanIds = ids(select(catalog, {mode: 'group', value: 'camp.lan'}).selected);
  assert.deepEqual(soloIds, Object.keys(solo.cases));
  assert.deepEqual(lanIds, Object.keys(lan.cases).slice(0, 4));
  assert.deepEqual(Object.keys(lan.cases).slice(4), lanIds.map(id => id + '.four-player'));
  const required = campRendered(catalog).filter(row => row.status === 'required');
  assert.deepEqual(ids(required), [...soloIds, ...lanIds]);
  for (const row of required) {
    assert.deepEqual([row.owner, row.adapter, row.tier, row.needsGameWindow, row.importance],
      [7, 'scenario', 3, true, 'High'], row.id);
    assert(typeof row.freshProcessReason === 'string' && row.freshProcessReason.length > 20, row.id);
    // 07-29 1E-WR-01: the impact tags of the rows' real inputs (rendered tooling, LAN abstractions, packs and assets).
    assert.deepEqual(row.tags, ['camp', 'rendered', ...(row.group === 'camp.lan' ? ['lan'] : []), 'solo-rendered',
      'inspection'], row.id);
    assert.equal(row.phaseEnd, undefined, row.id + ' carries no phaseEnd (OQ5)');
    assert.equal(row.procedure, campProcedure, row.id);
    assert.equal(row.driver, renderedDrivers[row.runGroup], row.id);
    assert(row.sourceIds.length > 0 && row.sourceIds.every(id => /^A-\d\d$/.test(id) && catalog.sources.has(id)), row.id);
    assert(row.requirements.length > 0 && row.requirements.every(id => owned.includes(id)), row.id);
    assert(!/A-\d\d/.test(row.id), row.id);
    assert.deepEqual(row.roles, row.runGroup === 'camp.solo' ? ['solo'] : ['host', 'guest-1'], row.id);
  }
  assert.equal(groupLimit(solo, soloIds), solo.budgetMs(soloIds) + 5 * 60_000);
  assert.equal(groupLimit(lan, lanIds), lan.budgetMs(lanIds) + 5 * 60_000);
  assert(solo.budgetMs(soloIds) <= 55 * 60_000, 'the ten solo rows fit 55 minutes');
});

test('CampCatalog_RenderedLan_HostAndOneGuestOnly', () => {
  const catalog = loadCatalog(root);
  const lan = catalog.cases.filter(row => row.group === 'camp.lan');
  const required = lan.filter(row => row.status === 'required');
  const variants = lan.filter(row => row.status === 'planned');
  assert.equal(required.length, 4);
  for (const row of required) {
    assert.deepEqual(row.roles, ['host', 'guest-1'], row.id);
    assert(!row.runGroup.endsWith('.four-player') && row.variantOf === undefined && !row.id.endsWith('.four-player'),
      row.id);
  }
  assert.deepEqual(ids(variants), ids(required).map(id => id + '.four-player'));
  for (const row of variants) {
    assert.deepEqual([row.owner, row.status, row.runGroup, row.variantOf, row.tier],
      [11, 'planned', 'camp.lan.four-player', row.id.replace(/\.four-player$/, ''), 3], row.id);
    assert.deepEqual(row.roles, ['host', 'guest-1', 'guest-2', 'guest-3'], row.id);
    assert.equal(row.phaseEnd, undefined, row.id);
    assert(/D-27/.test(row.rationale) && /D-45/.test(row.rationale) && /Phase 11/.test(row.rationale)
      && /D-49/.test(row.rationale), row.id);
    assert.throws(() => select(catalog, {mode: 'case', value: row.id}), /SELECTION_PLANNED/);
    assert(!select(catalog, {mode: 'full'}).selected.some(item => item.id === row.id), row.id);
  }
  const phaseEnd = select(catalog, {mode: 'phase-end', value: 7, changes: []}).selected;
  assert(!phaseEnd.some(row => row.owner === 10 || row.owner === 11), 'the Phase 7 phase end selects no later-owner row');
});

test('CampCatalog_RenderedSelection_OwnerAndImpact', () => {
  const catalog = loadCatalog(root);
  const required = ids(campRendered(catalog).filter(row => row.status === 'required'));
  assert.equal(required.length, 14);
  const pick = (phase, changes) => select(catalog, {mode: 'phase-end', value: phase, changes}).selected
    .filter(row => required.includes(row.id));
  const due = pick(7, []);
  assert.deepEqual(ids(due), required);
  assert(due.every(row => row.reason === 'due in this phase'), due.map(row => row.reason).join());
  const affected = pick(8, ['src/godot-game/game/foundation/camp/tabs/FoundationCampWindow.cs']);
  assert.deepEqual(ids(affected), required);
  assert(affected.every(row => row.reason.startsWith('affected by camp')), affected.map(row => row.reason).join());
  // OQ5: without a phaseEnd baseline, a later phase end that touches no Phase 7 input runs none of them.
  assert.deepEqual(pick(8, []), []);
});

// Catalog inputs and impact paths name real checkout paths: a file input must exist as a file and a folder prefix
// (ending in /) as a folder, so a runtime file move that leaves a stale input fails here instead of silently
// narrowing change-impact selection.
const missingInputs = catalog => {
  const named = new Set([...catalog.cases.flatMap(row => row.inputs ?? []), ...Object.values(catalog.impact).flat()]);
  return [...named].filter(entry => {
    const stat = fs.statSync(path.join(root, entry), {throwIfNoEntry: false});
    return entry.endsWith('/') ? !stat?.isDirectory() : !/\.[A-Za-z0-9]+$/.test(entry) || !stat?.isFile();
  });
};

test('CatalogInputs_NamedPaths_ExistInTheCheckout', () => {
  const catalog = loadCatalog(root);
  assert(catalog.cases.some(row => row.inputs?.includes('src/godot-game/game/inspection/InspectionRoot.cs')));
  assert.deepEqual(missingInputs(catalog), []);
  const stale = structuredClone(catalog);
  stale.cases.find(row => row.inputs?.length).inputs.push('src/godot-game/core/MovedAway.cs');
  stale.impact.pure.push('src/godot-game/core/moved/', 'src/godot-game/game/inspection/InspectionRoot.cs/');
  assert.deepEqual(missingInputs(stale), ['src/godot-game/core/MovedAway.cs', 'src/godot-game/core/moved/',
    'src/godot-game/game/inspection/InspectionRoot.cs/']);
});

// The verification groups and their test sources (quick task 261217-sjc). A group's cases are the tests whose class
// carries its Group trait, so the files that carry the trait are inputs of the group's row. They are found by a scan,
// and the catalog rows, the runner floors and the traits must name the same groups.
const verificationTests = 'src/godot-game/tests/verification/';
const verificationGroups = ['rules', 'engine', 'runner', 'pins', 'docs', 'state'];
const verificationPicks = (catalog, files) => select(catalog, {mode: 'phase-end', value: 8,
  changes: files.map(file => verificationTests + file)}).selected.filter(row => row.adapter === 'verification');
const outsideEveryGroup = 'verification source outside every group changed';

test('VerificationSources_TraitLiterals_ClassifyGroupsAndOutsideFiles', () => {
  const group = name => '[Trait("Group", "' + name + '")]\npublic sealed class Fixture {}\n';
  const {groups, outside} = classifySources([
    {path: 't/Rules.cs', text: group('rules') + '[Fact, Trait("Case", "a.one")] void One() {}'},
    {path: 't/Both.cs', text: group('rules') + '[Trait( "Group" , "docs" )]\nclass Other {}'},
    {path: 't/Again.cs', text: group('rules') + group('rules')},
    {path: 't/Named.cs', text: '[Trait(name: "Group", value: "engine")]\nclass Named {}'},
    {path: 't/TieredGroup.cs', text: group('pins') + '[Fact, Trait("Tier", "1")] void Tiered() {}'},
    {path: 't/Pure.cs', text: '[Fact, Trait("Tier", "1")] void Pure() {}'},
    {path: 't/CaseOnly.cs', text: '[Fact, Trait("Case", "a.two"), Trait("Tier", "1")] void CaseOnly() {}'},
    {path: 't/Helper.cs', text: 'static class Helper { const string Group = "rules"; }'}
  ]);
  assert.deepEqual(Object.fromEntries(groups),
    {rules: ['t/Again.cs', 't/Both.cs', 't/Rules.cs'], docs: ['t/Both.cs'], engine: ['t/Named.cs'], pins: ['t/TieredGroup.cs']});
  // Only a test file with Tier traits and neither a Group nor a Case is outside: basic.pure runs it.
  assert.deepEqual([...outside], ['t/Pure.cs']);
});

test('VerificationCatalog_GroupSources_AreInputsOfTheirRow', () => {
  const catalog = loadCatalog(root);
  const rows = catalog.cases.filter(row => row.adapter === 'verification');
  const inputs = name => rows.find(row => row.legacyId === name).inputs;
  assert(inputs('rules').includes(verificationTests + 'EnforcementTests.cs'));
  assert(inputs('state').includes(verificationTests + 'SnapshotTests.cs'));
  assert(inputs('docs').includes(verificationTests + 'DocumentationTests.cs'));
  for (const row of rows) {
    assert(!row.inputs.some(input => input.split('/').some(segment => ['bin', 'obj', '.godot'].includes(segment))), row.id);
    assert.equal(new Set(row.inputs).size, row.inputs.length, row.id);
    // The control fixtures have no row; their file stays the hand-declared input of the runner group only.
    assert.equal(row.inputs.includes(verificationTests + 'RunnerProcessFixture.cs'), row.legacyId === 'runner', row.id);
  }
  // An independent walk of the test sources finds the same files for each group as the catalog's scan.
  const files = fs.readdirSync(path.join(root, verificationTests), {recursive: true})
    .map(file => file.split(path.sep).join('/'))
    .filter(file => file.endsWith('.cs') && !file.split('/').some(segment => ['bin', 'obj', '.godot'].includes(segment)))
    .map(file => ({path: verificationTests + file, text: fs.readFileSync(path.join(root, verificationTests, file), 'utf8')}));
  const {groups, outside} = classifySources(files);
  assert.deepEqual([...groups.keys()].sort(), [...verificationGroups, CONTROL].sort());
  for (const name of verificationGroups) {
    assert(groups.get(name).every(file => inputs(name).includes(file)), name);
    for (const other of verificationGroups.filter(candidate => candidate !== name)) {
      assert(!groups.get(name).some(file => groups.get(other).includes(file)), name + ' and ' + other + ' share a file');
    }
  }
  assert(outside.has(verificationTests + 'CampSeamTests.cs'));
  assert(!outside.has(verificationTests + 'ProofProtocol.cs'));
  assert.doesNotThrow(() => verifyVerificationGroups(rows.map(row => row.legacyId),
    Object.keys(FLOORS).filter(name => name !== CONTROL), new Map([...groups].filter(([name]) => name !== CONTROL))));
});

test('VerificationCatalog_Rows_NameTheRunnerFloorGroups', () => {
  assert.deepEqual(verificationRows(root).map(row => row.legacyId).sort(),
    Object.keys(FLOORS).filter(name => name !== CONTROL).sort());
});

test('VerificationSelection_ChangedGroupSource_SelectsItsGroupOnly', () => {
  const catalog = loadCatalog(root);
  for (const [file, group] of [['EnforcementTests.cs', 'rules'], ['SnapshotTests.cs', 'state']]) {
    const picks = verificationPicks(catalog, [file]);
    assert.deepEqual(ids(picks), ['verification.' + group], file);
    assert.equal(picks[0].reason, 'declared input changed', file);
  }
});

test('VerificationSelection_SourceOutsideEveryGroup_SelectsAllSixGroups', () => {
  const catalog = loadCatalog(root);
  // A helper without a trait and a deleted file: no group is known to be unaffected, so every group runs.
  for (const file of ['ProofProtocol.cs', 'RemovedTests.cs', 'docs/README.md']) {
    assert.equal(fs.existsSync(path.join(root, verificationTests, file)), file !== 'RemovedTests.cs', file);
    const picks = verificationPicks(catalog, [file]);
    assert.deepEqual(ids(picks), verificationGroups.map(name => 'verification.' + name), file);
    assert(picks.every(row => row.reason === outsideEveryGroup), file + ': ' + picks.map(row => row.reason).join());
  }
  // A row selected through its own input keeps that reason beside the rows the unmapped file adds.
  const mixed = verificationPicks(catalog, ['EnforcementTests.cs', 'ProofProtocol.cs']);
  assert.deepEqual(mixed.map(row => [row.legacyId, row.reason]), verificationGroups.map(name =>
    [name, name === 'rules' ? 'declared input changed' : outsideEveryGroup]));
  // The rule belongs to the phase-end selection only.
  assert(!select(catalog, {mode: 'pr', changes: [verificationTests + 'ProofProtocol.cs']}).selected
    .some(row => row.adapter === 'verification'));
});

test('VerificationSelection_TierOnlyTestOrBuildOutput_SelectsNoGroup', () => {
  const catalog = loadCatalog(root);
  // basic.pure runs a Tier-only test file at every phase end; bin and obj hold build output, not sources.
  for (const file of ['CampSeamTests.cs', 'bin/Debug/net10.0/Generated.cs', 'obj/Debug/net10.0/Generated.cs',
    'Models/obj/Generated.cs']) {
    assert.deepEqual(verificationPicks(catalog, [file]), [], file);
  }
});

test('VerificationGroups_CatalogFloorsAndSources_MustNameTheSameGroups', () => {
  const sources = (...extra) => new Map([...verificationGroups.map(name => [name, ['t/' + name + '.cs']]), ...extra]);
  assert.doesNotThrow(() => verifyVerificationGroups(verificationGroups, [...verificationGroups].reverse(), sources()));
  assert.throws(() => verifyVerificationGroups(verificationGroups, verificationGroups, sources(['rulez', ['t/Typo.cs']])),
    /CATALOG_VERIFICATION_GROUPS rulez: no catalog row, no runner floor \(Group trait in t\/Typo\.cs\)$/);
  const withoutDocs = sources();
  withoutDocs.delete('docs');
  assert.throws(() => verifyVerificationGroups(verificationGroups, verificationGroups, withoutDocs),
    /CATALOG_VERIFICATION_GROUPS docs: no test source$/);
  assert.throws(() => verifyVerificationGroups(verificationGroups.filter(name => name !== 'pins'), verificationGroups,
    sources()), /CATALOG_VERIFICATION_GROUPS pins: no catalog row \(Group trait in t\/pins\.cs\)$/);
  assert.throws(() => verifyVerificationGroups(verificationGroups, verificationGroups.filter(name => name !== 'state'),
    sources()), /CATALOG_VERIFICATION_GROUPS state: no runner floor \(Group trait in t\/state\.cs\)$/);
  // Every differing group is named in one message.
  assert.throws(() => verifyVerificationGroups([...verificationGroups, 'extra'], verificationGroups,
    sources(['rulez', ['t/Typo.cs', 't/Other.cs']])), {
    message: 'CATALOG_VERIFICATION_GROUPS extra: no runner floor, no test source; '
      + 'rulez: no catalog row, no runner floor (Group trait in t/Typo.cs, t/Other.cs)'
  });
});
