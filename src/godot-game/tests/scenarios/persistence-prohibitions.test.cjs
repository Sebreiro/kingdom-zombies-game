'use strict';

// Proves for both prohibitions of the saves that the rule finds a broken subject and passes a good one. A subject is a
// file in persistence-prohibitions/ with the rule, its source, a note and the sample. The note of a broken one ends
// with the answer of the rule, so it is found for the one reason that it was made for.
//
// With GSD_PROHIB_SUBJECT set to a file this target has one test: whether that subject obeys its rule. By hand, for
// example in PowerShell:
//   $env:GSD_PROHIB_SUBJECT = 'src/godot-game/tests/scenarios/persistence-prohibitions/addresses.bad.json'
//   node --test src/godot-game/tests/scenarios/persistence-prohibitions.test.cjs

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const {addresses, paths, judge, ruleNames} = require('./persistence-prohibitions.cjs');

const folder = path.join(__dirname, 'persistence-prohibitions');
const answerMark = ' The rule answers: ';

// The place in the sample where the broken subject differs from the good one.
const changedPlace = {addresses: 'save.body.run.links.0.name', paths: 'text'};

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
    assert.deepEqual(ruleNames, ['addresses', 'paths']);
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
    const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-persistence-prohibitions-'));
    t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
    const file = path.join(directory, 'subject.json');
    const read = rule => JSON.parse(fs.readFileSync(fileOf(rule, 'good'), 'utf8'));
    const named = (text, expected) => {
      fs.writeFileSync(file, text);
      const [name, run] = subjectTest(file);
      assert.equal(name, 'Subject_IsReadable');
      assert.throws(run, expected);
    };
    named('{"rule": ', /JSON/);
    named('null', /null/);
    named(JSON.stringify({...read('paths'), rule: 'no-such-rule'}), /PROHIBITION_RULE no-such-rule/);
    named(JSON.stringify({...read('paths'), source: undefined}), /the subject has no source/);
    named(JSON.stringify({...read('paths'), text: ''}), /the subject is incomplete: sample\.text is no text/);
    named(JSON.stringify({...read('paths'), roots: undefined}), /the subject is incomplete: sample\.roots is missing/);
    named(JSON.stringify({...read('paths'), roots: []}), /the subject is incomplete: sample\.roots is empty/);
    named(JSON.stringify({...read('addresses'), save: undefined}), /the subject is incomplete: sample\.save is missing/);
    named(JSON.stringify({...read('addresses'), save: {}}), /the subject is incomplete: sample\.save is empty/);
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

  // Each form of an address with the part that the rule must name, and a harmless text that looks like it.
  const known = ['127.0.0.1:27015', 'Player-PC'];
  for (const [form, text, found, harmless] of [
    ['FourNumbers', 'from 10.0.0.7.', '10.0.0.7', 'release 0.1.0 and 300.1.1.1 and 1.2.3.4.5'],
    ['FourNumbersAndPort', '192.168.1.20:27015', '192.168.1.20', '1.20:7'],
    ['Loopback', '127.0.0.1', '127.0.0.1', '127.0.1'],
    ['LongForm', 'at [fe80::1ff:fe23:4567:890a]', 'fe80::1ff:fe23:4567:890a', 'at 07:30:15'],
    ['LongFormWithZone', 'fe80::1%eth0', 'fe80::1%eth0', 'fe80:1'],
    ['LongFormInASentence', 'lost ::1.', '::1', 'a : b : c.'],
    ['Localhost', 'http//LOCALHOST/', 'LOCALHOST', 'localhosts and a local host'],
    ['NameAndPort', 'join kz.example.org:27015 now', 'kz.example.org:27015', 'wave:regular.4 and J.R.: 12345'],
    ['KnownText', 'seen on player-pc', 'Player-PC', 'seen on a player pc'],
  ]) {
    test('Addresses_' + form + '_IsFoundAndItsLikenessIsNot', () => {
      assert.equal(addresses(JSON.stringify({run: {links: [{name: text}]}}), known),
        'run.links.0.name holds the address ' + found);
      assert.equal(addresses(JSON.stringify({run: {[text]: 1}}), known), 'run has a name with the address ' + found);
      assert.equal(addresses(JSON.stringify({run: {links: [{name: harmless}], [harmless]: 1}}), known), null);
    });
  }

  test('Addresses_FieldForAnAddress_IsFoundWithoutAValue', () => {
    for (const name of ['address', 'lastAddress', 'EndPoint', 'remote_player']) {
      assert.equal(addresses(JSON.stringify({run: {[name]: null}})), 'run.' + name + ' is a field for an address');
    }
    assert.equal(addresses(JSON.stringify({run: {addressed: 1}})), 'run.addressed is a field for an address');
    assert.equal(addresses(JSON.stringify({run: {adress: 1, ending: 2, remove: 3}})), null);
    assert.equal(addresses(JSON.stringify({link: '127.0.0.1'})), 'link holds the address 127.0.0.1');
  });

  test('Addresses_NoSample_IsAViolation', () => {
    for (const [text, answer] of [[undefined, 'sample.save is missing'], [null, 'sample.save is missing'],
      ['', 'sample.save is no text'], [{}, 'sample.save is no text'], ['KZSAVE01', 'sample.save is no JSON'],
      ['5', 'sample.save is no record'], ['null', 'sample.save is no record'], ['{}', 'sample.save is empty'],
      ['[]', 'sample.save is empty']]) {
      assert.equal(addresses(text), answer);
    }
    assert.equal(addresses('{"run":1}', ['']), 'sample.known[0] is no text');
    assert.equal(addresses('{"run":1}', null), 'sample.known is missing');
  });

  // The rules of a run travel in each save as text, so the delivered ones must pass.
  test('Addresses_DeliveredConfiguration_Passes', () => {
    const config = path.join(__dirname, '../../game/content/config');
    const files = fs.readdirSync(config).filter(name => name.endsWith('.json'));
    assert(files.length > 10);
    for (const name of files) {
      const documents = {['content/config/' + name]: fs.readFileSync(path.join(config, name), 'utf8')};
      assert.equal(addresses(JSON.stringify({body: {documents}})), null, name);
    }
  });

  const roots = ['D:\\Games\\Kingdom Zombies\\run-1', '/srv/kz/profiles/host/'];
  for (const [form, text, found, harmless] of [
    ['Drive', 'No access to C:\\Users\\x\\a.kzsave now', 'C:\\Users\\x\\a.kzsave', 'Access: denied, 1/2'],
    ['DriveWithSlash', 'see E:/saves', 'E:/saves', 'see E: saves'],
    ['Share', 'on \\\\server\\saves', '\\\\server\\saves', 'on \\server'],
    ['Home', 'in /home/anna/saves', '/home/anna/saves', 'go home/camp'],
    ['UserData', 'in user://saves', 'user://saves', 'the user: saves'],
    ['Resource', 'from res://content/x.json', 'res://content/x.json', 'the res: x'],
    ['Root', 'in d:\\games\\kingdom zombies\\RUN-1\\saves', 'd:\\games\\kingdom zombies\\RUN-1', 'in Kingdom Zombies'],
    ['RootInTheOtherForm', 'in Games: D:/Games/Kingdom Zombies/run-1', 'D:/Games/Kingdom Zombies/run-1', 'run-1'],
    ['RootOfLinux', 'in \\srv\\kz\\profiles\\host', '\\srv\\kz\\profiles\\host', 'the profiles of the host'],
  ]) {
    test('Paths_' + form + '_IsFoundAndItsLikenessIsNot', () => {
      assert.equal(paths(text, roots), 'the text shows the path "' + found + '"');
      assert.equal(paths(harmless, roots), null);
    });
  }

  test('Paths_LongPath_IsQuotedWithEightyCharactersAtMost', () => {
    const answer = paths('in C:\\' + 'x'.repeat(300), roots);
    assert.equal(/"(.*)"$/.exec(answer)[1].length, 80);
  });

  test('Paths_NoSample_IsAViolation', () => {
    for (const [text, given, answer] of [[undefined, roots, 'sample.text is missing'], ['', roots, 'sample.text is no text'],
      [' \n', roots, 'sample.text is no text'],
      [7, roots, 'sample.text is no text'], ['fine', [], 'sample.roots is empty'], ['fine', undefined, 'sample.roots is missing'],
      ['fine', [''], 'sample.roots[0] is no text'], ['fine', ['/'], 'sample.roots has no folder']]) {
      assert.equal(paths(text, given), answer);
    }
  });
}
