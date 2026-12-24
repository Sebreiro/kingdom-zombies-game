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
const spans = JSON.parse(fs.readFileSync(path.join(__dirname, 'campaign-window/rows.json'), 'utf8'));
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
  // The contract lets only a player name on the map end in an ellipsis. `uncovered` judges its width.
  const name = path => ({width: 1280, height: 720, input: {}, controls: [{...entry('CampaignMap'), path,
    clipped: true}]});
  assert.equal(rendered.settledView(name('CampaignMap/Body/Picture/Player_1')), true);
  assert.equal(rendered.settledView(name('CampaignMap/Body/Picture/Player_1/More')), false);
  const cut = width => changed('map', draw => {
    const label = draw.controls.find(entry => /\/Player_1$/.test(entry.path));
    Object.assign(label, {clipped: true, drawn: {...label.drawn, right: label.drawn.left + width}});
  });
  assert.equal(uncovered(cut(240)), null);
  assert.match(uncovered(cut(120)), /Player_1 is cut before 240 px/);
});

// ---------------------------------------------------------------------------------------------------------------
// The prompt, the portals and the night.

test('PromptState_LineThatTheRecordDoesNotSay_IsAViolation', async t => {
  const judge = draw => window.promptState(draw, draw.input.campaign.Rally);
  assert.equal(judge(recorded.prompt), null);
  assert.equal(window.takesKey(recorded.prompt), false, 'a blocked offer takes no key');
  const bad = {
    'another portal': [(draw, at) => { at(paths.rallyPortal).text += ' x'; }, /RallyPortal says/],
    'no reason line': [(draw, at) => { at(paths.rallyReason).text = null; }, /RallyReason says "null"/],
    'an offer with the key': [(draw, at) => { at(paths.rallyOffer).text = 'E: ' + at(paths.rallyOffer).text; },
      /does not fit the state None/],
    'one more ready warrior': [draw => { draw.input.campaign.Rally.Ready++; }, /RallyCounts says/],
    'no state': [draw => { delete draw.input.campaign.Rally.State; }, /State is missing/],
    'a new state': [draw => { draw.input.campaign.Rally.State = 'Lost'; }, /Lost is unknown/],
    'an empty view': [draw => { draw.controls = []; }, /RallyName says "null"/],
  };
  for (const [label, [change, reason]] of Object.entries(bad)) {
    await t.test(label, () => assert.match(judge(changed('prompt', change)), reason));
  }
  assert.match(window.promptState(recorded.prompt, null), /the rally is missing/);
  const free = changed('prompt', (draw, at) => {
    draw.input.campaign.Rally.Reason = null;
    draw.controls = draw.controls.filter(entry => entry.path !== paths.rallyReason);
    at(paths.rallyOffer).text = 'E: ' + at(paths.rallyOffer).text;
  });
  assert.deepEqual([judge(free), window.takesKey(free)], [null, true]);
});

test('StageLook_LookThatDoesNotFitTheHealth_IsAViolation', () => {
  const id = 'right.portal.1';
  const stages = {portalIntact: 'Intact', portalDamaged: 'Damaged', portalBadly: 'BadlyDamaged',
    portalClip: 'Destroying', portalRuin: 'Ruin'};
  for (const [name, stage] of Object.entries(stages)) {
    assert.equal(recorded[name].input.campaign.Portal[0].Stage, stage);
    assert.equal(window.stageLook(recorded[name], id), null, name);
    const other = changed(name, draw => { draw.input.campaign.Portal[0].Stage = stage === 'Ruin' ? 'Intact' : 'Ruin'; });
    assert.match(window.stageLook(other, id), new RegExp('and not ' + stage), name);
  }
  const portal = draw => draw.input.survivors.World.Portals[0];
  assert.match(window.stageLook(changed('portalIntact', draw => { portal(draw).Health = null; }), id), /no health/);
  assert.match(window.stageLook(changed('portalIntact', draw => { draw.input.survivors.World = null; }), id),
    /no health/);
  assert.match(window.stageLook(changed('portalIntact', draw => { draw.input.campaign.Portal = []; }), id),
    /shows no/);
  const late = changed('portalClip', draw => {
    draw.input.survivors.Brief.Elapsed = portal(draw).DestroyedAt + 7571;
  });
  assert.match(window.stageLook(late, id), /looks Destroying and not Ruin/);
});

test('QuietDestruction_AnyWordOrSecondSound_IsAViolation', () => {
  const quiet = change => {
    const sample = structuredClone(spans.silence);
    change?.(sample.rows, sample);
    return window.quietDestruction(sample);
  };
  assert.equal(quiet(), null);
  assert.match(quiet(rows => { rows[4].notices.push('A portal fell'); }), /"A portal fell" shows/);
  assert.match(quiet(rows => { rows[4].hud.push('warning'); }), /"warning" shows/);
  assert.match(quiet(rows => { rows[4].cues.push('9:Campaign:portal.hit.other'); }), /sounds of the portal/);
  assert.match(quiet(rows => { for (const row of rows) row.cues = []; }), /sounds of the portal are none/);
  assert.match(quiet(rows => { rows.splice(8); }), /end before the clip/);
  assert.match(quiet(rows => { rows.shift(); }), /do not span/);
  assert.match(quiet(rows => { rows.at(-1).stage = 'Intact'; }), /Destroying,Ruin,Intact/);
  assert.match(quiet(rows => { rows.splice(0); }), /rows is empty/);
  assert.match(quiet(rows => { delete rows[3].notices; }), /notices is missing/);
});

test('ArrivesAtNight_HitTooEarly_IsNotListed', () => {
  // The first bloater of the right side as it was recorded, and the same one after an earlier hit.
  const bloater = {Id: 'zombie-000018', Archetype: 'bloater', SourceId: 'right.portal.3', At: 1_344_617, Speed: 1,
    Way: 255.933};
  const early = {...bloater, Id: 'early', At: 1_240_000};
  const spitter = {Id: 'zombie-000051', Archetype: 'spitter', SourceId: 'left.portal.2', At: 1_410_905, Speed: 1.2,
    Way: 149.8752};
  const runner = {...bloater, Id: 'runner', Archetype: 'runner'};
  assert.deepEqual(window.arrivesAtNight([bloater, runner, early, spitter]).map(({Id, Arrival}) => [Id, Arrival]),
    [['zombie-000051', 1_535_801], ['zombie-000018', 1_600_550]]);
  assert.deepEqual(window.arrivesAtNight([]), []);
});

test('EffectShows_EffectOutsideTheView_IsNotShown', () => {
  const bloaters = new Set(['zombie-000018']);
  const samples = {nightSpit: 'Spits', nightSplash: 'Splashes', nightBurst: 'Bursts', nightStain: 'Stains'};
  const shows = (draw, kind, known = bloaters) => window.effectShows(draw, kind, known, 20_000);
  for (const [name, kind] of Object.entries(samples)) {
    assert.equal(shows(recorded[name], kind), true, name);
    assert.equal(shows(changed(name, draw => { draw.cameraX += 1000; }), kind), false, name + ' beside the view');
    assert.equal(shows(changed(name, draw => { draw.input.campaign.Effect[kind] = 0; }), kind), false, name);
    assert.equal(shows(changed(name, draw => { draw.input.survivors.World = null; }), kind), false, name);
    if (name !== 'nightSpit') {
      assert.equal(shows(changed(name, draw => { draw.input.survivors.Brief.Elapsed += 21_000; }), kind), false,
        name + ' is over');
    }
  }
  assert.equal(shows(recorded.nightBurst, 'Bursts', new Set()), false, 'another body is no bloater');
});

const [NightFrom, NightTo] = [1_518_000, 1_521_000];
test('FrameTimes_SpanWithAGap_IsRefused', () => {
  const measured = window.frameTimes(spans.night, NightFrom, NightTo);
  assert.deepEqual([measured.count, measured.skipped, measured.zombies], [spans.night.length - 1, 0, 1]);
  assert(measured.medianMs > 10 && measured.medianMs < 25 && measured.p95Ms >= measured.medianMs);
  assert(measured.crowd.Built > 0);
  const [first] = spans.night;
  const skipped = window.frameTimes(spans.night, NightFrom, NightTo, new Set([first.drawFrame + 3]));
  assert.deepEqual([skipped.count, skipped.skipped], [spans.night.length - 2, 1]);
  const refused = (rows, reason) => assert.throws(() => window.frameTimes(rows, NightFrom, NightTo), reason);
  refused(spans.night.slice(0, 100), /CAMPAIGN_FRAMES 100 of 120/);
  refused([], /CAMPAIGN_FRAMES 0 of 120/);
  refused(spans.night.filter((row, index) => index !== 5), /gap before/);
  refused(spans.night.map((row, index) => index === 5 ? {...row, us: Number.NaN} : row), /no time at/);
  assert.throws(() => window.frameTimes(spans.night, NightFrom, NightTo,
    new Set(spans.night.map(row => row.drawFrame))), /every picture is skipped/);
});

test('LegPace_ZombieThatStepsEverySecondPicture_IsMeasured', () => {
  const real = window.legPace(spans.night, NightFrom, NightTo);
  assert.deepEqual([real.withoutStep, Object.keys(real.pace)], [0, ['1.3']]);
  assert(Math.abs(real.picturesPerSecond - 60) < 2);
  // Drawn at 120 pictures per second from 60 places: half of the pictures repeat the place, and the legs turn as for
  // 1.2 u/s there.
  const twice = Array.from({length: 240}, (_, index) => ({drawFrame: index, us: index * 1_000_000 / 120, at: index * 8,
    zombies: {a: Math.floor(index / 2) * 20}, crowd: null}));
  const fast = window.legPace(twice, 0, 2000);
  assert(Math.abs(fast.withoutStep - 0.5) < 0.01);
  assert(fast.pace['1.2'].turnedByWay > 1.4, 'the legs turn faster than the way');
  const still = twice.map(row => ({...row, zombies: {a: 5}}));
  assert.throws(() => window.legPace(still, 0, 2000), /no zombie walks/);
  assert.throws(() => window.legPace(twice.map(row => ({...row, zombies: {}})), 0, 2000), /no zombie walks/);
});

test('BusiestSpan_CrowdInTheMiddle_IsFound', () => {
  const rows = Array.from({length: 100}, (_, index) => ({at: index * 100,
    zombies: index >= 40 && index < 60 ? {a: 1, b: 2} : {}}));
  assert.deepEqual(window.busiestSpan(rows, 0, 9000, 2000), [4000, 6000]);
  assert.throws(() => window.busiestSpan(rows, 0, 1000, 2000), /no span of 2000/);
});

// ---------------------------------------------------------------------------------------------------------------
// What lies over what, and the end of a run.

test('Above_LowerPartInFront_IsAViolation', () => {
  const card = draw => window.cardAbove(draw, 'InventoryWorkspace');
  assert.equal(card(recorded.cardCamp), null);
  assert.equal(window.above(recorded.menuCard, 'RunMenu', paths.card), null);
  assert.match(window.above(recorded.menuCard, paths.card, 'RunMenu'), /is drawn over/, 'the other way round');
  const inside = entry => entry.path.startsWith('InventoryWorkspace/');
  assert.match(card(changed('cardCamp', draw => { for (const entry of draw.controls.filter(inside)) entry.z = 70; })),
    /is drawn over OutcomeCard/, 'the old layer of the item menu');
  assert.match(card(changed('cardCamp', draw => { draw.controls = draw.controls.filter(entry => !inside(entry)); })),
    /no part of InventoryWorkspace/);
  assert.match(card(changed('cardCamp', draw => { draw.controls = []; })), /OutcomeCard does not show/);
  assert.match(card(changed('cardCamp', (draw, at) => { delete at(paths.card).z; })), /OutcomeCard has no z/);
  assert.match(card(changed('cardCamp', (draw, at) => {
    const close = draw.controls.find(entry => /\/CloseCamp$/.test(entry.path));
    const box = window.extent(at(paths.card));
    const own = window.extent(close);
    move(close, box.left - own.left, box.bottom - own.bottom - 60);
  })), /the card covers|lies over/);
});

test('Reachable_HiddenButton_IsAViolation', () => {
  const buttons = [paths.cardContinue, paths.cardMenu];
  const reach = change => window.reachable(changed('card', change), buttons);
  assert.equal(window.reachable(recorded.card, buttons), null);
  assert.match(reach((draw, at) => { move(at(paths.cardMenu), 0, 500); }), /leaves the view/);
  assert.match(reach((draw, at) => { at(paths.cardMenu).disabled = true; }), /is disabled/);
  assert.match(reach(draw => { draw.controls = []; }), /does not show/);
  assert.match(reach((draw, at) => { delete at(paths.cardMenu).layer; }), /has no layer/);
  // The mouse goes by the place in the tree, so a later control takes the click also when it is drawn below.
  assert.match(reach((draw, at) => {
    draw.controls.push({...at(paths.cardMenu), path: 'SitePanel/Wide', z: 10, layer: 99});
  }), /SitePanel\/Wide lies over/);
  assert.match(window.reachable(recorded.card, []), /no button is asked for/);
});

test('DefeatScreen_PartOutsideItsSurface_IsAViolation', () => {
  const texts = [paths.defeatTitle, paths.defeatText];
  assert.deepEqual([uncovered(recorded.longDefeat), textFits(recorded.longDefeat, texts)], [null, null]);
  assert.match(uncovered(changed('longDefeat', (draw, at) => { move(at(paths.defeatMenu), 0, 90); })),
    /MainMenu lies outside its surface/);
  assert.match(uncovered(changed('longDefeat', draw => {
    draw.controls = draw.controls.filter(entry => entry.path !== paths.defeatSurface);
  })), /has no surface/);
  assert.match(textFits(changed('longDefeat', (draw, at) => { move(at(paths.defeatTitle), 400, 0); }), texts),
    /leaves its panel/);
});

test('DefeatTakesInput_OpenedPanelOrRequest_IsAViolation', () => {
  const facts = {Screen: true, Inventory: false, Camp: false, Site: 'none', Map: false, Menu: false, Money: 0,
    Request: 7};
  const judge = (change = {}) => window.defeatTakesInput({before: facts, after: {...facts, ...change}});
  assert.equal(judge(), null);
  for (const name of ['Inventory', 'Camp', 'Map', 'Menu']) assert.match(judge({[name]: true}), new RegExp(name));
  assert.match(judge({Site: 'main'}), /Site is open/);
  assert.match(judge({Screen: false}), /does not show/);
  assert.match(judge({Request: 8}), /a request was sent/);
  assert.match(judge({Money: 1}), /a request was sent/);
  assert.match(judge({Menu: undefined}), /Menu is missing/);
  assert.match(window.defeatTakesInput({before: facts, after: null}), /after is missing/);
  assert.deepEqual(Object.keys(window.openFacts({...recorded.card.input, survivors: {Views: {}}})),
    Object.keys(facts), 'the facts come from the record');
});

test('NoticeBox_LongestRejection_EndsAboveTheActionRow', () => {
  const longest = window.longestRejection();
  assert.match(longest, /^Squad not sent: .*25.*No money was spent\.$/);
  const box = window.noticeBox(recorded.longPrompt, longest);
  assert.equal(box.violation, null);
  assert(box.lines > 1 && box.characters === longest.length);
  assert.match(window.noticeBox(recorded.longPrompt, longest.repeat(4)).violation, /the notice reaches y/);
  assert.match(window.noticeBox(changed('longPrompt', draw => { draw.controls = []; }), longest).violation, /no reason/);
  assert.match(window.noticeBox(recorded.longPrompt, '').violation, /no reason/);
});

// ---------------------------------------------------------------------------------------------------------------
// What a run changes in its private copy of the game, and the ways out of a run.

function privateCopy(t) {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'kz-campaign-window-'));
  t.after(() => fs.rmSync(directory, {recursive: true, force: true}));
  const project = path.join(directory, 'game');
  fs.mkdirSync(path.join(project, 'content/text'), {recursive: true});
  fs.writeFileSync(path.join(project, 'project.godot'), 'first\n');
  return {project, directory};
}

test('PrepareFrames_BothModes_StayInTheRunFolder', t => {
  const before = process.env.KZ_CAMPAIGN_FAST_FRAMES;
  t.after(() => {
    if (before === undefined) delete process.env.KZ_CAMPAIGN_FAST_FRAMES;
    else process.env.KZ_CAMPAIGN_FAST_FRAMES = before;
  });
  const place = privateCopy(t);
  const settings = () => fs.readFileSync(path.join(place.project, 'project.godot'), 'utf8');
  delete process.env.KZ_CAMPAIGN_FAST_FRAMES;
  assert.deepEqual([window.prepareFrames(place), settings()], [null, 'first\n'], 'the normal mode changes nothing');
  process.env.KZ_CAMPAIGN_FAST_FRAMES = '1';
  assert.equal(window.prepareFrames(place), path.join(place.project, 'project.godot'));
  assert.match(settings(), /^first\n[\s\S]*vsync_mode=0[\s\S]*run\/max_fps=240/);
  assert.throws(() => window.prepareFrames({...place, project: gameRoot}), /CAMPAIGN_FAST_FRAMES outside/);
});

test('ExpandedText_MissingRow_IsRefused', t => {
  const english = {id: 'TXT-01', locale: 'en', rows: [{id: 'a', text: 'A'}, {id: 'b', text: 'B'}]};
  const long = {id: 'TXT-02', testReplacementOnly: true, rows: [{id: 'a', text: 'A long'}, {id: 'b', text: 'B long'}]};
  assert.deepEqual(window.expandedText(english, long), {id: 'TXT-01', locale: 'en', rows: long.rows});
  assert.throws(() => window.expandedText(english, {...long, rows: long.rows.slice(1)}), /only one file has a/);
  assert.throws(() => window.expandedText({...english, rows: english.rows.slice(1)}, long), /only one file has a/);

  const place = privateCopy(t);
  const file = window.prepareExpanded(place);
  assert.equal(file, path.join(place.project, 'content', 'text', 'en.json'));
  const written = JSON.parse(fs.readFileSync(file, 'utf8'));
  assert.equal(written.locale, 'en');
  assert(written.rows.every(row => row.text === undefined || row.text.includes('Extended inspection label')
    || row.plural), 'every text is a long one');
  assert.throws(() => window.prepareExpanded({...place, project: gameRoot}), /CAMPAIGN_EXPANDED_TEXT outside/);
});

test('Preparation_ExpandedRowWithOthers_IsRefused', t => {
  const {preparation} = driver.helpers;
  const place = privateCopy(t);
  const file = path.join(place.project, 'content/text/en.json');
  preparation(['campaign.solo.map', 'campaign.solo.night'])(place);
  assert.equal(fs.existsSync(file), false, 'the other rows read the English texts');
  preparation(['campaign.solo.expanded'])(place);
  assert.equal(fs.existsSync(file), true);
  assert.throws(() => preparation(['campaign.solo.map', 'campaign.solo.expanded']), /runs alone/);
});

// The older window drivers share `open`. Without the new argument it does the same steps as before.
test('RenderedOpen_Preparation_RunsBeforeTheLaunch', async t => {
  const place = privateCopy(t);
  const platform = Object.getOwnPropertyDescriptor(process, 'platform');
  Object.defineProperty(process, 'platform', {...platform, value: 'win32'});
  t.after(() => Object.defineProperty(process, 'platform', platform));
  const built = 'src/godot-game/game/.godot/mono/temp/bin/Debug';
  for (const folder of [path.join(place.directory, built), path.join(place.project, '.godot/mono/temp/bin/Debug')]) {
    fs.mkdirSync(folder, {recursive: true});
    for (const name of ['KingdomZombies.dll', 'KingdomZombies.Core.dll']) fs.writeFileSync(path.join(folder, name), name);
  }
  const open = async (...more) => {
    const calls = [];
    const headless = require('./survivors-headless.cjs');
    const shared = require('../../tools/lan-checks/rendered.cjs');
    const {open: opened} = loadWith(path.join(__dirname, 'survivors-rendered.cjs'), {
      './survivors-headless.cjs': {...headless, helpers: {...headless.helpers,
        open: async () => { calls.push('open'); return {...place, root: place.directory, peers: []}; },
        launch: async (state, role) => { calls.push('launch ' + role); }}},
      '../../tools/lan-checks/rendered.cjs': {...shared, until: async () => { calls.push('draws'); },
        driver: () => ({start: async () => { calls.push('input'); }})}});
    await opened({}, ['host', 'guest'], ...more.map(act => state => { calls.push('prepare'); return act(state); }));
    return calls;
  };
  const steps = ['launch host', 'launch guest', 'draws', 'input'];
  assert.deepEqual(await open(), ['open', ...steps]);
  let given = null;
  assert.deepEqual(await open(state => { given = state.project; }), ['open', 'prepare', ...steps]);
  assert.equal(given, place.project, 'it gets the private copy of the game');
});

// The window helpers as a stub that only changes the surface which the record shows.
function windowExits(surface) {
  const rows = {
    menu: {ready: false, survivors: null},
    play: {ready: true, survivors: {}},
    'run menu': {ready: true, survivors: {}, runMenu: {Open: true}},
    map: {ready: true, survivors: {}, campaign: {Map: {Open: true}, Outcome: {}}},
    card: {ready: true, survivors: {}, campaign: {Map: {Open: false}, Outcome: {Card: true}}},
    screen: {ready: true, survivors: {}, campaign: {Map: {Open: false}, Outcome: {Screen: true}}},
  };
  const calls = [];
  const shown = {now: surface};
  const {windowIo} = loadWith(windowFile, {'./survivors-rendered.cjs': {...rendered,
    last: () => ({input: rows[shown.now]}),
    focus: async () => { calls.push('focus'); },
    tap: async (state, peer, code) => { calls.push('key ' + code); shown.now = 'play'; },
    choose: async (state, peer, selector) => {
      assert.equal(selector({path: paths.defeatMenu}), true);
      calls.push('click');
      shown.now = 'menu';
    },
    menu: async () => { calls.push('leave'); shown.now = 'menu'; }}});
  return {calls, shown, windowIo};
}

test('WindowReset_EachSurface_ReachesTheMenu', async () => {
  const {resetRun, closeCampaign} = require('./campaign-headless.cjs').helpers;
  const ways = {card: ['leave'], map: ['focus', 'key ' + rendered.key.escape, 'leave'], 'run menu': ['leave'],
    screen: ['focus', 'click'], play: ['leave'], menu: []};
  const peers = [{role: 'solo', exit: null, error: null}];
  for (const [surface, expected] of Object.entries(ways)) {
    const exits = windowExits(surface);
    await resetRun({peers}, peers, exits.windowIo);
    assert.deepEqual([exits.shown.now, exits.calls], ['menu', expected], surface);
  }
  const last = windowExits('screen');
  const closed = [];
  await closeCampaign({peers}, last.windowIo, async () => { closed.push(last.shown.now); });
  assert.deepEqual(closed, ['menu'], 'a last row that ends on the defeat screen');
  assert.match(driver.close.toString(), /closeCampaign\(state, windowIo, run\.close\)/);
  assert.match(driver.reset.toString(), /resetRun\(state, state\.peers, windowIo\)/);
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
