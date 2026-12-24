'use strict';

// Self-tests of the window rows of the zombie campaign that open no window: the control names against the views, the
// catalog, and each judge with good and damaged samples. The draws in campaign-window/draws.json were recorded by the
// real game without a window and cut down to what the judges read. Pictures are painted here, because a game without a
// window has none.

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const zlib = require('node:zlib');
const Module = require('node:module');
const rendered = require('./survivors-rendered.cjs');
const window = require('./campaign-window.cjs');
const driver = require('./campaign-solo.cjs');
const {loadCatalog, select} = require('../../tools/game-tests/catalog.cjs');
const {groupLimit, limitMarginMs} = require('../../tools/game-tests/scenario-group.cjs');

const repository = path.resolve(__dirname, '../../../..');
const gameRoot = path.join(repository, 'src/godot-game/game');
const soloFile = path.join(__dirname, 'campaign-solo.cjs');
const windowFile = path.join(__dirname, 'campaign-window.cjs');
const recorded = JSON.parse(fs.readFileSync(path.join(__dirname, 'campaign-window/draws.json'), 'utf8'));
const {paths, sources, uncovered, textFits, markersOf, sideBySide, skyOf, clickedOnly} = window;

// A copy of a recorded draw with one change, so each bad sample differs from a real one in one thing.
function changed(name, change) {
  const draw = structuredClone(recorded[name]);
  change(draw, wanted => {
    const entry = draw.controls.find(row => row.path === wanted);
    assert(entry, name + ' has ' + wanted);
    return entry;
  });
  return draw;
}
function move(entry, x, y) {
  entry.x += x;
  entry.y += y;
  if (entry.drawn) entry.drawn = {left: entry.drawn.left + x, right: entry.drawn.right + x, top: entry.drawn.top + y,
    bottom: entry.drawn.bottom + y};
}

// Every runtime source, once. A name that two files share is looked up in both.
const runtimeFiles = fs.readdirSync(gameRoot, {recursive: true, withFileTypes: true})
  .filter(entry => entry.isFile() && /\.(?:cs|tscn)$/.test(entry.name))
  .map(entry => path.join(entry.parentPath, entry.name)).filter(file => !/[\\/](?:\.godot|bin|obj)[\\/]/.test(file));
const sourceFile = name => {
  const files = runtimeFiles.filter(file => path.basename(file) === name);
  assert.equal(files.length, 1, name);
  return fs.readFileSync(files[0], 'utf8');
};

test('CampaignPaths_EachName_ExistsInItsViewSource', () => {
  // Also the paths that a driver writes into its code or builds while it runs.
  const written = [soloFile, windowFile].flatMap(file => [...fs.readFileSync(file, 'utf8')
    .matchAll(/'((?:MapStrip|CampaignMap|RallyPanel|RallyNotice|OutcomeCard|DefeatScreen)(?:\/[\w/]+)?)'/g)]
    .map(match => match[1]));
  const used = new Set();
  for (const name of [...Object.values(paths), ...written]) {
    const parts = name.split('/');
    for (const part of parts) {
      const place = sources[parts[0]]?.[part];
      assert(place, name + ' has no source for ' + part);
      const [file, text] = place;
      assert(sourceFile(file).includes(text), file + ' names no ' + text);
      used.add(parts[0] + '/' + part);
    }
  }
  const listed = Object.entries(sources).flatMap(([layer, parts]) => Object.keys(parts)
    .map(part => layer + '/' + part));
  assert.deepEqual(listed.filter(name => !used.has(name)), [], 'every source belongs to a path');
});

test('MapNumbers_Judge_AreThoseOfTheView', () => {
  const [strip, band] = [...sourceFile('MapSizes.cs').matchAll(/= new\(\)\s*\{([^}]*)\}/g)].map(([, body]) =>
    Object.fromEntries([...body.matchAll(/(\w+) = (\d+)/g)].map(([, name, value]) => [name, Number(value)])));
  for (const [mine, theirs] of [[window.Strip, strip], [window.Band, band]]) {
    assert.deepEqual([mine.scale, ...mine.wall, ...mine.tower], [theirs.Picture, theirs.WallWidth, theirs.WallHeight,
      theirs.TowerWidth, theirs.TowerHeight], mine.name);
  }
  const palette = sourceFile('StylePalette.cs');
  assert.match(palette, /Color Text = new\(code: "#e6dcc8"\)/);
  assert.match(palette, /Color Panel = new\(code: "#191613"\)/);
  assert.equal(window.mapX(100), 830);
});

test('Uncovered_CoveredControl_IsAViolation', async t => {
  for (const name of ['play', 'strip', 'map', 'camp']) {
    await t.test('the recorded draw ' + name, () => assert.equal(uncovered(recorded[name]), null));
  }
  assert(recorded.camp.input.campWindow.Open && !window.found(recorded.camp, paths.strip));
  const strip = recorded.play.controls.find(entry => entry.path === paths.strip);
  assert.deepEqual([strip.x, strip.y, strip.width, strip.height], [640, 708, 1232, 16]);
  const bad = {
    'the strip 8 px higher': [changed('play', (draw, at) => move(at(paths.strip), 0, -8)), /action row|covers RunHud/],
    'the strip under a full screen': [changed('camp', draw => draw.controls.push(strip)), /MapStrip shows under/],
    'no strip in play': [changed('play', draw => {
      draw.controls = draw.controls.filter(entry => entry.path !== paths.strip);
    }), /strip is missing/],
    'the map over the clock': [changed('map', (draw, at) => move(at(paths.map), 0, -70)), /CampaignMap covers RunHud/],
    'the map over the strip': [changed('map', (draw, at) => move(at(paths.map), 0, 65)), /covers/],
    'a map without its rectangle': [changed('map', draw => {
      draw.controls = draw.controls.filter(entry => entry.path !== paths.map);
    }), /without the rectangle/],
    'a draw without controls': [changed('play', draw => { draw.controls = []; }), /no controls/],
    'a draw without a HUD record': [changed('play', draw => { delete draw.input.hud; }), /no HUD record/],
  };
  for (const [name, [draw, expected]] of Object.entries(bad)) {
    await t.test(name, () => assert.match(uncovered(draw) ?? 'accepted', expected));
  }
});

test('TextFits_CutOrCrossingText_IsAViolation', async t => {
  const texts = [paths.mapTitle, paths.mapNote, paths.portalName, paths.playerName, paths.legend];
  assert.equal(textFits(recorded.map, texts), null);
  assert.equal(textFits(recorded.play, [paths.clock, paths.hint]), null);
  const bad = {
    'a clipped label': [(draw, at) => { at(paths.mapTitle).clipped = true; }, /is cut/],
    'a label that is not drawn': [(draw, at) => { at(paths.mapNote).drawn = null; }, /is cut/],
    'two crossing labels': [(draw, at) => move(at(paths.legend + 'camp'), 200, 0), /crosses/],
    'a label beside its panel': [(draw, at) => move(at(paths.mapNote), 80, 0), /leaves its panel/],
    'an empty label': [(draw, at) => { at(paths.mapNote).text = ''; }, /has no text/],
    'a missing label': [draw => {
      draw.controls = draw.controls.filter(entry => entry.path !== paths.mapNote);
    }, /does not show/],
  };
  for (const [name, [change, expected]] of Object.entries(bad)) {
    await t.test(name, () => assert.match(textFits(changed('map', change), texts) ?? 'accepted', expected));
  }
  assert.match(textFits(recorded.map, []), /no text is named/);
  assert.match(textFits({controls: []}, texts), /does not show/);
});

// A picture painted from marks, on explored ground.
function painted(marks) {
  const ink = new Map();
  for (const {dots, shape = []} of marks) {
    for (const [x, y, colour, other] of [...dots, ...shape]) if (!other) ink.set(x + ' ' + y, colour);
  }
  return {width: 1280, height: 720, at: (x, y) => ink.get(x + ' ' + y) ?? [0x59, 0x71, 0x4c]};
}
const marksOf = draw => {
  const {Map: map} = draw.input.campaign;
  return [...window.stripMarks(draw, map), ...map.Open ? window.mapMarks(draw, map) : []];
};
const shifted = ({dots, shape, ...mark}, x) => {
  const move = list => list?.map(([column, ...rest]) => [column + x, ...rest]);
  return {...mark, dots: move(dots), shape: move(shape)};
};

test('MarkersOf_EachMarker_StandsAtItsPlace', async t => {
  const {map: open, strip} = recorded;
  for (const draw of [strip, open]) {
    assert.equal(markersOf(draw, painted(marksOf(draw)), draw.input.campaign.Map), null);
    const near = painted(marksOf(draw).map(mark => shifted(mark, 1)));
    assert.equal(markersOf(draw, near, draw.input.campaign.Map), null, 'one pixel is allowed');
  }
  await t.test('the places follow 640 + 1.9 px for each unit', () => {
    const boxes = Object.fromEntries(window.stripMarks(open, open.input.campaign.Map).map(({id, box}) => [id, box]));
    assert.deepEqual(boxes['border-left'], {left: 592, top: 700, right: 594, bottom: 716});
    assert.deepEqual([boxes['right.portal.1'].left, boxes['right.portal.1'].bottom], [823, 714]);
  });
  await t.test('a missing or moved marker is found on each map', () => {
    const marks = marksOf(open);
    const fixed = open.input.campaign.Map.Markers.length;
    assert(fixed >= 8 && marks.length === 2 * fixed + 1);
    for (const [index, mark] of marks.entries()) {
      const without = painted(marks.filter((_, other) => other !== index));
      const moved = painted(marks.map((entry, other) => other === index ? shifted(entry, 4) : entry));
      const verdicts = [without, moved].map(picture => markersOf(open, picture, open.input.campaign.Map));
      // A tick lies on the cream rim of its own token when the token stands right below it.
      if (/ tick$/.test(mark.id)) continue;
      assert(verdicts.every(verdict => verdict?.includes(mark.id)), mark.id + ': ' + verdicts.join(' / '));
    }
  });
  await t.test('a tick beside its token is judged too', () => {
    const {Markers} = structuredClone(strip.input.campaign.Map);
    const own = Markers.find(({Kind}) => Kind === 'player');
    const draw = changed('strip', ({input}) => {
      input.campaign.Map.Markers = [...Markers, {...own, Id: 'player-2', X: own.X + 100}, {...own, Id: 'player-3',
        X: own.X + 200}];
    });
    const {Map: map} = draw.input.campaign;
    const marks = window.stripMarks(draw, map);
    assert.equal(markersOf(draw, painted(marks), map), null);
    const second = marks.findIndex(({id}) => id === 'player-2');
    assert.match(markersOf(draw, painted(marks.map((mark, index) => index === second ? shifted(mark, 4) : mark)), map),
      /player-2/);
    const [other] = marks.filter(({id}) => id === 'player-3');
    const recoloured = marks.map((mark, index) => index === second ? {...mark, shape: mark.shape.map(([x, y], place) =>
      [x, y, other.shape[place][2]])} : mark);
    assert.match(markersOf(draw, painted(recoloured), map), /player-2/, 'the colour of another player');
  });
  await t.test('an incomplete record is a violation', () => {
    const picture = painted(marksOf(open));
    const {Map: map} = open.input.campaign;
    const without = name => changed('map', draw => {
      draw.controls = draw.controls.filter(entry => entry.path !== name);
    });
    assert.match(markersOf(without(paths.strip), picture, map), /strip has no rectangle/);
    assert.match(markersOf(without(paths.mapPicture), picture, map), /map has no rectangle/);
    assert.match(markersOf(without(paths.playerName + '1'), picture, map), /no row for a player/);
    assert.match(markersOf(without(paths.map), picture, map), /disagree/);
    assert.match(markersOf(open, picture, {...map, Markers: []}), /no markers/);
    assert.match(markersOf(open, picture, undefined), /no markers/);
  });
});

test('SideBySide_WallAndTower_KeepAGap', () => {
  const {Map: map} = recorded.map.input.campaign;
  assert.equal(sideBySide(map, 'left.wall.1', 'left.tower.1'), null);
  const place = (id, X) => ({Markers: map.Markers.map(marker => marker.Id === id ? {...marker, X} : marker)});
  const wall = map.Markers.find(({Id}) => Id === 'left.wall.1').X;
  assert.match(sideBySide(place('left.tower.1', wall + 3500), 'left.wall.1', 'left.tower.1'), /touch on the map/);
  assert.match(sideBySide(place('left.tower.1', wall + 3000), 'left.wall.1', 'left.tower.1'), /touch on the strip/);
  assert.match(sideBySide(map, 'left.wall.1', 'left.tower.9'), /do not show/);
});

test('PixelsOf_EachPngFilter_IsRead', t => {
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-campaign-window-'));
  t.after(() => fs.rmSync(folder, {recursive: true, force: true}));
  const [width, height, channels] = [4, 5, 3];
  const value = (x, y, channel) => (x * 61 + y * 37 + channel * 90 + x * y * 11) % 256;
  const lines = [];
  for (let y = 0; y < height; y++) {
    lines.push(y);
    for (let index = 0; index < width * channels; index++) {
      const [x, channel] = [Math.floor(index / channels), index % channels];
      const [left, up, corner] = [x ? value(x - 1, y, channel) : 0, y ? value(x, y - 1, channel) : 0,
        x && y ? value(x - 1, y - 1, channel) : 0];
      const paeth = [left, up, corner].reduce((best, next) => Math.abs(left + up - corner - next)
        < Math.abs(left + up - corner - best) ? next : best);
      lines.push((value(x, y, channel) - [0, left, up, (left + up) >> 1, paeth][y] + 256) % 256);
    }
  }
  const chunk = (name, data) => {
    const bytes = Buffer.alloc(data.length + 12);
    bytes.writeUInt32BE(data.length);
    bytes.write(name, 4, 'ascii');
    data.copy(bytes, 8);
    return bytes;
  };
  const header = Buffer.from([0, 0, 0, width, 0, 0, 0, height, 8, 2, 0, 0, 0]);
  const file = path.join(folder, 'five-filters.png');
  fs.writeFileSync(file, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', header),
    chunk('IDAT', zlib.deflateSync(Buffer.from(lines))), chunk('IEND', Buffer.alloc(0))]));
  const picture = window.pixelsOf(file);
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      assert.deepEqual(picture.at(x, y), [0, 1, 2].map(channel => value(x, y, channel)), x + ' ' + y);
    }
  }
});

test('SkyOf_BodyAndWay_FollowThePhase', () => {
  const row = (Elapsed, X, change = {}) => ({Elapsed, Phase: 0, Night: false, Body: 'sun', X, ...change});
  const night = {Phase: 600_000, Night: true, Body: 'moon'};
  assert.equal(skyOf([row(60_000, 128), row(300_000, 640), row(560_000, 1194.7), row(600_000, 0, night),
    row(700_000, 426, night)]), null);
  assert.match(skyOf([row(60_000, 128), row(61_000, 120)]), /jumps from 128 to 120/);
  assert.match(skyOf([row(60_000, 128), row(61_000, 130, {Body: 'moon'})]), /the moon shows/);
  assert.match(skyOf([row(610_000, 40, {...night, Body: 'sun'})]), /the sun shows/);
  assert.match(skyOf([]), /empty/);
  assert.match(skyOf([row(60_000, undefined)]), /X is missing/);
  const {Sky} = recorded.play.input.campaign;
  assert.equal(Sky.Body, 'sun');
  assert(Number.isFinite(Sky.X) && Number.isFinite(Sky.Y));
});

test('ClickedOnly_AnyChangeOfThePlayer_IsAViolation', () => {
  const before = {X: 76_970, StrikeAt: null, DrawAt: null, Stamina: 100, Health: 100, Items: ['own {"Id":41}'],
    Request: 7};
  assert.equal(clickedOnly({before, after: {...before}}), null);
  for (const [change, expected] of [[{Stamina: 93}, /stamina went/], [{DrawAt: 9000}, /attack began/],
    [{StrikeAt: 9000}, /attack began/], [{X: 77_100}, /moved/], [{Items: []}, /item changed/],
    [{Items: ['own {"Id":41,"X":2}']}, /item changed/], [{Request: 8}, /request/]]) {
    assert.match(clickedOnly({before, after: {...before, ...change}}) ?? 'accepted', expected);
  }
  assert.match(clickedOnly({before, after: null}), /after is missing/);
  assert.match(clickedOnly({before: {...before, Stamina: null}, after: before}), /Stamina is missing/);
});

test('SettledView_CampaignSurface_IsJudged', async t => {
  // A plain entry as the draw observer writes it, on each of the five surfaces.
  const entry = layer => ({path: layer + '/Text', x: 300, y: 300, width: 80, height: 24, visible: true, text: 'text',
    clipped: false, interactive: false, bounds: null, drawn: {left: 260, top: 288, right: 340, bottom: 312}});
  for (const layer of ['MapStrip', 'CampaignMap', 'RallyPanel', 'OutcomeCard', 'DefeatScreen']) {
    await t.test(layer, () => {
      const draw = change => ({width: 1280, height: 720, controls: [{...entry(layer), ...change}], input: {}});
      assert.equal(rendered.settledView(draw({})), true);
      assert.equal(rendered.settledView(draw({clipped: true})), false, 'a clipped text');
      assert.equal(rendered.settledView(draw({interactive: true, bounds: {left: 0, top: 0, right: 320, bottom: 720}})),
        false, 'a button outside its panel');
    });
  }
});

// ---------------------------------------------------------------------------------------------------------------
// The rows.

const groupRows = () => select(loadCatalog(repository), {mode: 'group', value: 'campaign.solo'}).selected;

test('CampaignSolo_Cases_FollowCatalogOrder', () => {
  assert.deepEqual(Object.keys(driver.cases), groupRows().map(row => row.id));
  for (const name of ['open', 'reset', 'close', 'budgetMs']) assert.equal(typeof driver[name], 'function', name);
  const {caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs} = driver.helpers;
  assert.deepEqual(Object.keys(caseAllowanceMs), Object.keys(driver.cases));
  assert.deepEqual([sessionAllowanceMs, resetAllowanceMs], [120_000, 20_000]);
  for (const runGroup of new Set(groupRows().map(row => row.runGroup))) {
    const ids = groupRows().filter(row => row.runGroup === runGroup).map(row => row.id);
    assert.equal(driver.budgetMs(ids), ids.reduce((sum, id) => sum + caseAllowanceMs[id] + 20_000, 120_000));
    assert.equal(groupLimit(driver, ids), driver.budgetMs(ids) + limitMarginMs);
  }
  assert.throws(() => driver.budgetMs([]), /CAMPAIGN_BUDGET_SELECTION/);
  assert.throws(() => driver.budgetMs(['campaign.solo.unknown']), /CAMPAIGN_BUDGET_CASE/);
});

function loadWith(file, stubs) {
  const loaded = new Module(file, module);
  loaded.filename = file;
  loaded.paths = Module._nodeModulePaths(path.dirname(file));
  const original = loaded.require.bind(loaded);
  loaded.require = id => stubs[id] ?? original(id);
  loaded._compile(fs.readFileSync(file, 'utf8'), file);
  return loaded.exports;
}

test('CampaignSolo_AllCases_ReferenceDefinedHelpers', async t => {
  const code = file => fs.readFileSync(file, 'utf8').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/ .*$/gm, '');
  const exports = {run: rendered, solo: require('./camp-solo.cjs').helpers,
    base: require('./campaign-headless.cjs').helpers, window, native: require('./survivors-headless.cjs').helpers};
  for (const file of [soloFile, windowFile]) {
    await t.test(path.basename(file) + ' uses only what the modules export', () => {
      const text = code(file);
      for (const [name, members] of Object.entries(exports)) {
        const used = [...text.matchAll(new RegExp('(?<![\\w$.])' + name + '\\.(?!cjs)([A-Za-z_$][\\w$]*)', 'g'))]
          .map(match => match[1]);
        const unpacked = [...text.matchAll(new RegExp('const\\s*\\{([^}]*)\\}\\s*=\\s*' + name + ';', 'g'))]
          .flatMap(([, list]) => list.split(',').map(entry => entry.trim().split(':')[0]).filter(Boolean));
        assert.deepEqual([...used, ...unpacked].filter(entry => !(entry in members)), [], name);
      }
    });
    await t.test(path.basename(file) + ' takes pictures only through the wrapper', () => {
      assert.equal(code(file).match(/run\.picture\(/g), null);
      assert.equal((code(file).match(/solo\.shot\(/g) ?? []).length, file === windowFile ? 1 : 0);
    });
  }
  await t.test('every case stops at its first physical step', async () => {
    const stop = new Error('STUB_STEP');
    const stub = {...rendered, enter: () => Promise.reject(stop), focus: () => Promise.reject(stop)};
    const helpers = loadWith(windowFile, {'./survivors-rendered.cjs': stub});
    const cases = loadWith(soloFile, {'./survivors-rendered.cjs': stub, './campaign-window.cjs': helpers}).cases;
    const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-campaign-window-'));
    t.after(() => fs.rmSync(folder, {recursive: true, force: true}));
    for (const [id, invoke] of Object.entries(cases)) {
      const peer = {role: 'solo', directory: folder};
      await assert.rejects(invoke({root: repository, directory: folder, peers: [peer], input: {records: []}}, {}),
        error => error === stop, id);
    }
  });
});
