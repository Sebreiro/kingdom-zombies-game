'use strict';

const fs = require('node:fs');
const path = require('node:path');
const {CONTROL} = require('../verification/check.cjs');

const tools = 'src/godot-game/tools/';
// The test classes that a row of the asset pipeline runs by the name of the class. A case that names the methods of its
// class accepts no other list of methods, so names is true there, and a new method must be written into the case too.
const assetClasses = {
  AppearanceStateTests: {row: 'appearance.corpses', file: 'corpses.cjs'},
  AudioPresentationTests: {row: 'audio.lifecycle', file: 'audio.cjs'},
  BuildingPresentationTests: {row: 'buildings.main-state', file: 'main-buildings.cjs', names: true},
  CampLayoutTests: {row: 'layouts.camp', file: 'ui-camp.cjs', names: true},
  ContentInspectorTests: {row: 'hub.source', file: 'hub.cjs', names: true},
  InventoryLayoutTests: {row: 'layouts.inventory', file: 'ui-inventory.cjs', names: true},
  SessionLayoutTests: {row: 'layouts.session', file: 'ui-session.cjs'},
  ThemeLayoutTests: {row: 'layouts.theme', file: 'ui-kit.cjs', names: true},
  WorldInspectorTests: {row: 'world.inspector', file: 'world.cjs'},
};

/** Gives the function that names the active row that runs a test of the listing, or null. A row runs its tests by the
 * trait Tier, Check, Group or AssetPipelineCase, by the full name of a method, or by the name of a class. The tests of
 * the verification group runner start those of the control group. */
function rowFinder(root, catalog) {
  const active = new Set(catalog.cases.filter(row => row.status === 'required').map(row => row.id));
  const read = file => fs.readFileSync(path.join(root, tools, file), 'utf8');
  const named = ['lan-checks', 'gameplay-checks'].flatMap(suite => JSON.parse(read(suite + '/required-cases.json')).cases
    .filter(item => item.test && active.has(suite + '.' + item.id))
    .map(item => ({id: suite + '.' + item.id, method: item.test.replace('*', '').split('.').slice(-2).join('.')})));
  const cases = new Map(Object.values(assetClasses).map(({file}) => [file, read('asset-pipeline/cases/' + file)]));
  return test => {
    const {typeName, methodName} = test.type;
    const asset = assetClasses[typeName];
    const rows = (test.traits ?? []).flatMap(({key, value}) => key === 'Tier' && value === '1' ? ['basic.pure']
      : key === 'Check' && value === 'repository' ? ['basic.repository']
        : key === 'Group' && test.traits.some(trait => trait.key === 'Case') ? ['verification.' + (value === CONTROL ? 'runner' : value)]
          : key === 'AssetPipelineCase' ? ['asset-pipeline.' + value] : []);
    rows.push(...named.filter(row => row.method === typeName + '.' + methodName).map(row => row.id));
    if (asset) {
      const text = cases.get(asset.file);
      if (new RegExp("'--filter-class', ?'\\*" + typeName + "'").test(text) && (!asset.names || new RegExp('\\b' + methodName + '\\b').test(text))) {
        rows.push('asset-pipeline.' + asset.row);
      }
    }
    return rows.find(id => active.has(id)) ?? null;
  };
}

/** Throws TEST_WITHOUT_ROW with the name of every listed test method that no active row of the catalog runs. */
function verifySelectedTests(root, catalog, tests) {
  const rowOf = rowFinder(root, catalog);
  const lost = new Set(tests.filter(test => !rowOf(test)).map(({type}) => type.typeName + '.' + type.methodName));
  if (lost.size) throw new Error('TEST_WITHOUT_ROW ' + [...lost].sort().join(', '));
}

module.exports = {rowFinder, verifySelectedTests, assetClasses};
