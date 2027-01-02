'use strict';

const assert = require('node:assert/strict');
const path = require('node:path');
const test = require('node:test');
const {loadCatalog} = require('./catalog.cjs');
const {rowFinder, verifySelectedTests, assetClasses} = require('./selected-tests.cjs');

const root = path.resolve(__dirname, '../../../..');
const catalog = loadCatalog(root);
const listed = (typeName, methodName, ...traits) => ({type: {typeName, methodName},
  ...(traits.length ? {traits: traits.map(([key, value]) => ({key, value}))} : {})});
const examples = [
  ['basic.pure', listed('A', 'One', ['Tier', '1'])],
  ['basic.repository', listed('A', 'Two', ['Group', 'docs'], ['Check', 'repository'])],
  ['verification.rules', listed('A', 'Three', ['Group', 'rules'], ['Case', 'rules.a'])],
  ['verification.runner', listed('A', 'Four', ['Group', 'control'], ['Case', 'control.a'])],
  ['asset-pipeline.content.native-permissions', listed('A', 'Five', ['AssetPipelineCase', 'content.native-permissions'])],
  ['lan-checks.adapters.profiles', listed('FoundationLanServicesTests', 'Profiles_PersistedValues_AreAtomicAndExact')],
  ['gameplay-checks.runner.integrity', listed('FoundationRunnerTests', 'Evidence_InvalidRecords_CannotPass')],
  ['asset-pipeline.appearance.corpses', listed('AppearanceStateTests', 'AnyMethod')],
  ['asset-pipeline.hub.source', listed('ContentInspectorTests', 'Load_PartialPack_PreservesBowAndCensus')],
];

test('RowFinder_EachWayToSelect_NamesTheActiveRow', () => {
  const rowOf = rowFinder(root, catalog);
  for (const [id, subject] of examples) assert.equal(rowOf(subject), id);
  verifySelectedTests(root, catalog, examples.map(([, subject]) => subject));
  for (const {row} of Object.values(assetClasses)) {
    assert.equal(catalog.cases.find(({id}) => id === 'asset-pipeline.' + row)?.status, 'required', row);
  }
});

test('VerifySelectedTests_LostMethod_IsNamed', () => {
  const lost = [listed('FoundationLanServicesTests', 'NewMethod'), listed('A', 'NoTrait'), listed('A', 'Tier2', ['Tier', '2']),
    listed('A', 'NoCase', ['Group', 'rules']), listed('A', 'NoGroup', ['Group', 'missing'], ['Case', 'missing.a']),
    // The case of this class names its methods, so a new one is lost until the case names it too.
    listed('ContentInspectorTests', 'NewMethod'),
    // A name that is a part of a longer one is another method.
    listed('ContentInspectorTests', 'Load_PartialPack')];
  for (const subject of lost) {
    assert.throws(() => verifySelectedTests(root, catalog, [examples[0][1], subject]),
      {message: 'TEST_WITHOUT_ROW ' + subject.type.typeName + '.' + subject.type.methodName});
  }
});

test('VerifySelectedTests_PlannedRow_RunsNothing', () => {
  for (const [id, subject] of examples) {
    const planned = {cases: catalog.cases.map(row => row.id === id ? {...row, status: 'planned'} : row)};
    assert.throws(() => verifySelectedTests(root, planned, [subject]), /TEST_WITHOUT_ROW/, id);
  }
});
