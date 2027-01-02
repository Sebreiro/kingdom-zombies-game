'use strict';

// Proofs of the scan for player texts. Each rule has a sample that it must find and one that it must leave alone. The
// last test scans the tree itself.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const { texts, sceneTexts, keys, words, judge, keyFaults, check } = require('./scan.cjs');

const ROOT = path.resolve(__dirname, '../../../..');
const FILE = 'src/godot-game/game/foundation/menu/Sample.cs';
const COPY = 'src/godot-game/game/foundation/menu/SampleCopy.cs';
const CORE = 'src/godot-game/core/session/Sample.cs';
const FIRST = new Set(['menu', 'camp', 'hud']);
const found = (source, file = FILE) => texts(source, file, FIRST).map(row => row.rule + ':' + row.text);

test('position finds a text where a control shows it', () => {
  for (const name of ['Text', 'TooltipText', 'PlaceholderText', 'AccessibilityName', 'AccessibilityDescription', 'Title']) {
    assert.deepEqual(found('_line.' + name + ' = "Saved";'), ['position:Saved'], name);
  }
  assert.deepEqual(found('new Label { Name = "Line", Text = "Saved" }'), ['position:Saved']);
  assert.deepEqual(found('_line.Text = done ? "Saved" : (name ?? "Nobody") + "x";'),
    ['position:Saved', 'position:Nobody', 'position:x']);
  assert.deepEqual(found('_line.Text = state switch { "Done" => "Saved", _ => Other() };'), ['position:Saved']);
  assert.deepEqual(found('_line.Text = $"Saved {Name("x")} now";'), ['position:Saved  now']);
  for (const name of ['text', 'label', 'title', 'tooltip', 'note', 'heading']) {
    assert.deepEqual(found('Show(row: 1, ' + name + ': "Saved");'), ['position:Saved'], name);
  }
  assert.deepEqual(found('SetText(target: _line, value: "Saved");'), ['position:Saved']);
});

test('position leaves an empty text, a sign, a key and other places alone', () => {
  for (const source of ['_line.Text = "";', '_line.Text = " · ";', '_line.Text = _copy.Text(id: "menu.main.title");',
    'Send(value: "Saved");', '_line.Count = "Saved";', 'if (_line.Text == "Saved") { }']) {
    assert.deepEqual(found(source), [], source);
  }
});

test('sentence finds two words, dots at the end, and the parts of an interpolated text', () => {
  assert.deepEqual(found('Send("The camp fell");'), ['sentence:The camp fell']);
  assert.deepEqual(found('Send("Opening…");'), ['sentence:Opening…']);
  assert.deepEqual(found('Send("Gone.");'), ['sentence:Gone.']);
  assert.deepEqual(found('Send($"The camp of {name} fell");'), ['sentence:The camp of  fell']);
  assert.deepEqual(found('Send(@"The camp ""fell""");'), ['sentence:The camp "fell"']);
  assert.deepEqual(found('Send("A B"); Send("Gone"); Send("a/b/c.d"); Send("menu.main.title");'), []);
});

test('copy finds each small word in a file of texts, and no key and no code', () => {
  assert.deepEqual(found('return "Resume";', COPY), ['copy:Resume']);
  assert.deepEqual(found('return "Resume";'), []);
  assert.deepEqual(found('return "menu.main.title" + "CAMP_COPY" + "·";', COPY), []);
  for (const name of ['SampleLabels.cs', 'SampleFacts.cs', 'SampleNotices.cs']) {
    assert.deepEqual(found('return "Resume";', 'src/godot-game/game/foundation/hud/' + name), ['copy:Resume'], name);
  }
});

test('word finds one word in a place with the name of a text', () => {
  for (const name of ['text', 'note', 'label', 'title', 'hint', 'heading', 'caption', 'tooltip', 'message']) {
    assert.deepEqual(found('string ' + name + ' = "Shared";'), ['word:Shared'], name);
  }
  assert.deepEqual(found('string note = shared ? "Shared" : "Own";'), ['word:Shared', 'word:Own']);
  assert.deepEqual(found('string note = kind switch { 1 => "Shared", _ => "" };'), ['word:Shared']);
  assert.deepEqual(found('private string _note = "Shared";'), ['word:Shared']);
  assert.deepEqual(found('void Show(string note = "Shared") { }'), ['word:Shared']);
  assert.deepEqual(found('string node = "Shared"; Mark(note == "Shared");'), []);
});

test('core has only the rule for labels', () => {
  assert.deepEqual(found('New(slot: 1, label: "Player 1"); row = new() { Label = "Ghost" };', CORE),
    ['position:Player 1', 'position:Ghost']);
  assert.deepEqual(found('Send("The camp fell"); row.Text = "Saved"; New(label: playerId);', CORE), []);
});

test('the exceptions are no text', () => {
  for (const source of ['throw new ArgumentException("The camp fell");', 'Fail("The camp fell");',
    'Require(ok, "The camp fell");', 'throw new SaveException(message: Join("The camp", "fell now"));',
    'text = Load("res://a b/some text.tres");', 'text = "user://some text";', 'text = "assets/some text";',
    'text = "CAMP_COPY_TYPE";', 'text = "CAMP_COPY_TYPE: ";', 'ok = text.StartsWith("The camp fell");',
    'ok = text.EndsWith("The camp fell");', 'ok = text.Contains(value: "The camp fell");',
    'x = text.Replace("The camp fell", "The camp stands");', 'x = text.Split("The camp fell");',
    'throw fields.Refuse(field: "id", reason: "names no action");', '_log("The camp fell: " + x);',
    'ok = part.ValueEquals(text: "cloud");', 'GetNode<Label>("The camp fell");', 'row.GetProperty("The camp fell");', 'row.GetProperty(propertyName: "The camp");',
    'row.TryGetProperty(propertyName: "People here", value: out x);',
    'new Label { Name = "The camp fell" };', 'Add(name: "The camp fell");', 'x = y switch { "The camp fell" => 1 };',
    'x = y switch { ("The camp", "fell now") => 1 };', 'x = y is "The camp fell" or "The camp stands";',
    'x = y switch { "The camp fell" or "The camp stands" when ok => 1 };',
    'case "The camp fell": break;', 'const string Code = """\nshader_type canvas_item;\n""";',
    'GD.Print("The camp fell");', 'GD.PushWarning(message: "The camp fell");', '// "The camp fell"',
    '/* "The camp\nfell now" */', '#if DEBUG\nSend("The camp fell");\n#endif', '#if DEBUG\n#else\n#endif',
    'x = \'"\'; y = "Name";']) {
    assert.deepEqual(found(source), [], source);
  }
  assert.deepEqual(found('#if DEBUG\nint a;\n#else\nSend("The camp fell");\n#endif'), ['sentence:The camp fell']);
  assert.equal(texts('// one\n/* two\nthree */\nSend("The camp fell");', FILE, FIRST)[0].line, 4);
});

test('a scene has texts only in the places that show them', () => {
  const show = source => sceneTexts(source, 'a.tscn').map(row => row.line + ':' + row.text);
  for (const name of ['text', 'placeholder_text', 'tooltip_text', 'accessibility_name', 'accessibility_description', 'title']) {
    assert.deepEqual(show('[node name="Line" type="Label"]\n' + name + ' = "Saved"'), ['2:Saved'], name);
  }
  assert.deepEqual(show('text = "one\ntwo \\"x\\""'), ['1:one\ntwo "x"']);
  assert.deepEqual(show('text = ""\ntext = "·"\nautowrap = 1\nname = "Saved"\nmy_text = "Saved"'), []);
});

test('a key needs a row in both catalogs, and a prefix at least one', () => {
  const rows = [new Set(['menu.main.title', 'hud.load.heavy']), new Set(['menu.main.title', 'hud.load.heavy'])];
  const fault = source => keyFaults(keys(source, FILE, FIRST), rows).map(row => row.text);
  assert.deepEqual(fault('Text(id: "menu.main.title"); Text(id: "hud.load." + state); x = "other.thing";'), []);
  assert.deepEqual(fault('Text(id: "menu.main.titel");'), ['menu.main.titel']);
  assert.deepEqual(fault('Text(id: "meun.main.title"); Format(id: "hdu.load", values: x);'), ['meun.main.title', 'hdu.load'],
    'a wrong first part');
  assert.deepEqual(fault('Text(id: Prefix + "name"); Find(id: "meun.main.title");'), []);
  assert.deepEqual(fault('Named(id: "meun.main.title", profile: x); With(id: "hdu.load", button: y);'),
    ['meun.main.title', 'hdu.load'], 'a helper that gives its key on');
  assert.deepEqual(fault('Row(id: "spit.splash"); Find(id: "spitter.spit"); FieldFrom(id: "survivor.fists");'), [],
    'other lists have rows with an id too');
  assert.deepEqual(fault('Text(id: "hud.rest." + state);'), ['hud.rest.']);
  assert.deepEqual(fault('Open("menu.json"); Read(field: "menu.field"); Text(id: "camp." + state);'), ['camp.']);
  rows[1].delete('menu.main.title');
  assert.deepEqual(fault('Text(id: "menu.main.title");'), ['menu.main.title']);
});

test('a single word outside every rule needs a judgement', () => {
  const row = (source, file = FILE) => words(source, file, FIRST).map(item => item.text);
  assert.deepEqual(row('Show("Survivor"); Show("Left hand"); Show("menu.main.title"); Show("x");'), ['Survivor']);
  assert.deepEqual(row('Read(propertyName: "Name"); Load(path: "Name"); Find(prefix: "Name"); x == "Name"; "Name" != x;'), []);
  assert.deepEqual(row('Show("Survivor");', 'src/godot-game/game/foundation/session/SampleProtocol.cs'), []);
  assert.deepEqual(row('Show("Survivor");', 'src/godot-game/game/foundation/session/SampleReader.cs'), []);
  const places = words('Show("Survivor"); Show("Survivor"); Show("Body");', FILE, FIRST);
  const open = (list, allow = []) => judge(places, list, allow).map(item => item.text);
  assert.deepEqual(open({ names: [], texts: [] }), ['Survivor', 'Body']);
  assert.deepEqual(open({ names: ['Body', 'Survivor'], texts: [] }), []);
  assert.deepEqual(judge(words('Show(" (You)");', FILE, FIRST), { names: ['You'], texts: [] }, []), []);
  const text = names => ({ names: ['Body'], texts: [{ word: 'Survivor', file: FILE, names }] });
  assert.deepEqual(open(text(0)), ['Survivor']);
  assert.deepEqual(open(text(1)), ['Survivor']);
  assert.deepEqual(open(text(2)), []);
  assert.deepEqual(open(text(0), [{ place: 'src/godot-game/game/foundation/menu/', reason: 'x' }]), []);
  assert.deepEqual(open({ names: ['Body'], texts: [{ word: 'Survivor', file: 'other.cs', names: 0 }] }), ['Survivor']);
});

test('an entry of the list without a match is a finding', () => {
  const allow = JSON.parse(fs.readFileSync(path.join(__dirname, 'allow.json'), 'utf8'));
  const place = 'src/godot-game/game/foundation/nowhere/';
  const result = check({ root: ROOT, allow: [...allow, { place, reason: 'none' }] });
  assert.deepEqual(result.unused.map(row => row.place), [place]);
  assert.equal(result.passed, false);
});

test('no player text stands in code outside the listed places, and each key has its rows', () => {
  const allow = JSON.parse(fs.readFileSync(path.join(__dirname, 'allow.json'), 'utf8'));
  assert.deepEqual(allow, [], 'no place may have a text of its own any more');
  const result = check({ root: ROOT, allow });
  assert.deepEqual(result.lines, []);
  assert.equal(result.passed, true);
  assert.ok(result.keys > 100, String(result.keys));
});
