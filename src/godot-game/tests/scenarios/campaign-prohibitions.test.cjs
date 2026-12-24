'use strict';

// Proves for each of the eight prohibitions of the campaign that its rule finds a broken subject and passes a good one.
// A subject is a file in campaign-prohibitions/ with the rule, the scenario it was recorded in, a note and the sample.
// The note of a broken one ends with the answer of the rule, so it is found for the one reason that it was made for.
//
// With GSD_PROHIB_SUBJECT set to a file this target has one test: whether that subject obeys its rule. The tool that
// checks the prohibitions of a plan needs that. By hand, for example in PowerShell:
//   $env:GSD_PROHIB_SUBJECT = 'src/godot-game/tests/scenarios/campaign-prohibitions/death-loot.bad.json'
//   node --test src/godot-game/tests/scenarios/campaign-prohibitions.test.cjs

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const {judge, ruleNames} = require('./campaign-prohibitions.cjs');

const folder = path.join(__dirname, 'campaign-prohibitions');
const answerMark = ' The rule answers: ';

// The place in the sample where the broken subject differs from the good one.
const changedPlace = {
  'death-loot': 'corpse.Items.2.Quantity',
  'acid-effect': 'exposed.after.1.Health',
  difficulty: 'runs.1.waves.0.Count',
  'defender-cue': 'during.1.cues.0',
  'retaliation-notice': 'during.0.notices.0',
  'living-count': 'releases.1',
  'rally-charge': 'orders.0.after.carried.solo',
  'hidden-place': 'frames.100.markers.1',
};

function readSubject(file) {
  const subject = JSON.parse(fs.readFileSync(file, 'utf8'));
  for (const member of ['rule', 'source', 'note']) {
    assert(typeof subject[member] === 'string' && subject[member].length > 0, 'the subject has no ' + member);
  }
  const answer = judge(subject);
  // A sample without all its parts proves nothing, so it is no subject at all.
  assert.doesNotMatch(answer ?? '', /^sample\b/, 'the subject is incomplete: ' + answer);
  return {subject, answer};
}

// The one test for a subject file: its name and what it does.
function subjectTest(file) {
  let read;
  try {
    read = readSubject(file);
  } catch (error) {
    return ['Subject_IsReadable', () => { throw error; }];
  }
  return ['Subject_ObeysItsRule ' + read.subject.rule, () => assert(read.answer === null, read.answer)];
}

// The deepest place that holds everything in which two samples differ.
function difference(a, b, place = []) {
  if (JSON.stringify(a) === JSON.stringify(b)) return null;
  if (a === null || b === null || typeof a !== 'object' || typeof b !== 'object') return place;
  const inner = [...new Set([...Object.keys(a), ...Object.keys(b)])].map(name => difference(a[name], b[name],
    [...place, name])).filter(found => found !== null);
  return inner.length === 1 ? inner[0] : place;
}

const chosen = process.env.GSD_PROHIB_SUBJECT;
if (chosen) test(...subjectTest(path.resolve(chosen)));
else {
  const fileOf = (rule, kind) => path.join(folder, rule + '.' + kind + '.json');

  for (const rule of ruleNames) {
    test('Prohibition_' + rule + '_GoodSubject_Passes', () => {
      const {subject, answer} = readSubject(fileOf(rule, 'good'));
      assert.deepEqual([subject.rule, answer], [rule, null]);
    });
    test('Prohibition_' + rule + '_BadSubject_IsFoundForItsReason', () => {
      const {subject, answer} = readSubject(fileOf(rule, 'bad'));
      assert.equal(subject.rule, rule);
      assert(answer, 'the rule found nothing');
      assert.equal(subject.note.split(answerMark)[1], answer);
    });
  }

  test('Prohibitions_EveryRule_HasOneBadAndOneGoodSubject', () => {
    assert.equal(ruleNames.length, 8);
    assert.deepEqual(fs.readdirSync(folder).sort(), ruleNames.flatMap(rule => [rule + '.bad.json', rule + '.good.json'])
      .sort());
    for (const rule of ruleNames) {
      const [bad, good] = ['bad', 'good'].map(kind => {
        const {note, ...sample} = readSubject(fileOf(rule, kind)).subject;
        return sample;
      });
      assert.equal(difference(good, bad).join('.'), changedPlace[rule], rule + ' has one change');
    }
  });

  test('Subject_Unreadable_IsNoProof', t => {
    const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-prohibitions-'));
    t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
    const file = path.join(directory, 'subject.json');
    const good = JSON.parse(fs.readFileSync(fileOf('rally-charge', 'good'), 'utf8'));
    const named = (text, expected) => {
      fs.writeFileSync(file, text);
      const [name, run] = subjectTest(file);
      assert.equal(name, 'Subject_IsReadable');
      assert.throws(run, expected);
    };
    named('{"rule": ', /JSON/);
    named('null', /null/);
    named(JSON.stringify({...good, rule: 'no-such-rule'}), /PROHIBITION_RULE no-such-rule/);
    named(JSON.stringify({...good, source: undefined}), /the subject has no source/);
    named(JSON.stringify({...good, orders: undefined}), /the subject is incomplete: sample\.orders is missing/);
    named(JSON.stringify({...good, orders: []}), /the subject is incomplete: sample\.orders is empty/);
    const [name, run] = subjectTest(path.join(directory, 'missing.json'));
    assert.equal(name, 'Subject_IsReadable');
    assert.throws(run, /ENOENT/);
  });

  test('Subject_Chosen_IsTheOneTest', () => {
    for (const rule of ruleNames) {
      const [[name, good], [same, bad]] = ['good', 'bad'].map(kind => subjectTest(fileOf(rule, kind)));
      assert.deepEqual([name, same], Array(2).fill('Subject_ObeysItsRule ' + rule));
      assert.doesNotThrow(good);
      const {answer} = readSubject(fileOf(rule, 'bad'));
      assert.throws(bad, {message: answer});
    }
  });
}
