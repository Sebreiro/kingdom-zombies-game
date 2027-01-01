'use strict';

// Self-tests of the window rows of the zombie campaign that open no window: the control names against the views, the
// catalog, and each judge with good and damaged samples. The draws in campaign-window/draws.json were recorded by the
// real game without a window and cut down to what the judges read. Where a text or a rule changed later, the lines were
// changed by hand with it. Pictures are painted here, because a game without a
// window has none.

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const {spawnSync} = require('node:child_process');
const zlib = require('node:zlib');
const dgram = require('node:dgram');
const Module = require('node:module');
const rendered = require('./survivors-rendered.cjs');
const window = require('./campaign-window.cjs');
const driver = require('./campaign-solo.cjs');
const lan = require('./campaign-lan.cjs');
const {loadCatalog, select} = require('../../tools/game-tests/catalog.cjs');
const {groupLimit, limitMarginMs} = require('../../tools/game-tests/scenario-group.cjs');

const repository = path.resolve(__dirname, '../../../..');
const gameRoot = path.join(repository, 'src/godot-game/game');
const soloFile = path.join(__dirname, 'campaign-solo.cjs');
const lanFile = path.join(__dirname, 'campaign-lan.cjs');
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
  const written = [soloFile, windowFile, lanFile].flatMap(file => [...fs.readFileSync(file, 'utf8')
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
  assert.match(sourceFile('HudLayers.cs'), /const int Hud = 15;/);
  assert.match(sourceFile('HudPaneCover.cs'), /const int HudLayer = HudLayers\.Hud;/);
  for (const name of ['hint', 'roster']) {
    assert(sourceFile('HudRunScene.cs').includes('\n        ' + name + '.ZIndex = HudPaneCover.HudLayer;'), name);
  }
  assert.equal(window.mapX(100), 830);
});

// The contrast of two colours after WCAG 2.
function contrast(one, other) {
  const light = colour => colour.map(part => part / 255).map(part => part <= 0.04045 ? part / 12.92
    : ((part + 0.055) / 1.055) ** 2.4).reduce((sum, part, index) => sum + part * [0.2126, 0.7152, 0.0722][index], 0);
  const [low, high] = [light(one), light(other)].sort((a, b) => a - b);
  return (high + 0.05) / (low + 0.05);
}
// A named colour of a view source.
function colourIn(file, name) {
  const code = sourceFile(file).match(new RegExp('Color ' + name + ' = new\\(code: "#(\\w{6})"'));
  assert(code, file + ' has no ' + name);
  return code[1].match(/\w\w/g).map(part => parseInt(part, 16));
}

test('MapPictures_OnTheTerrain_HaveTheContrastOfAGraphic', () => {
  const [explored, unexplored] = ['_explored', '_unexplored'].map(name => colourIn('MapPainter.cs', name));
  const text = colourIn('StylePalette.cs', 'Text');
  // The line around the pictures has the colour of the walls and towers.
  assert.match(sourceFile('MapPainter.cs').replace(/\s+/g, ' '),
    /DrawTextureRect\(texture: outline, rect: place\.Grow\(by: sizes\.Picture\), tile: false, modulate: StylePalette\.Text\)/);
  for (const ground of [explored, unexplored]) assert(contrast(text, ground) >= 3);
  for (const kind of ['camp', 'portal', 'ruin']) {
    // The most frequent colour of a picture is its dark body, which the ground alone does not set off.
    const counts = new Map();
    for (const [, , colour] of window.artOf(kind).dots) counts.set(colour.join(), (counts.get(colour.join()) ?? 0) + 1);
    const body = [...counts].sort((a, b) => b[1] - a[1])[0][0].split(',').map(Number);
    assert(contrast(body, explored) < 3, kind + ' stands out alone');
    assert(contrast(body, text) >= 3, kind);
  }
});

test('ClockWarning_Sign_HasTheColourOfItsText', () => {
  // Both labels take the warning colour, and both on the same condition. A draw record has no colours.
  const vitals = sourceFile('HudPaneVitals.cs').replace(/\s+/g, ' ');
  const conditions = ['_clock', '_clockWarning'].map(label =>
    vitals.match(new RegExp('_owner\\.Emphasize\\(label: ' + label + ', active: ([^;]+)\\);'))?.[1]);
  assert.deepEqual(conditions, Array(2).fill('clock?.Warning == true'));
  assert.match(sourceFile('HudRunScene.cs'), /AddThemeColorOverride\(name: FontColor, color: StylePalette\.WarningTint\)/);
  const [warning, text, panel] = ['WarningTint', 'Text', 'Panel'].map(name => colourIn('StylePalette.cs', name));
  assert(contrast(warning, panel) >= 4.5);
  assert.notDeepEqual(warning, text);
});

test('ReadyArrows_WithoutABow_StayReadable', () => {
  const actions = sourceFile('HudPaneActions.cs').replace(/\s+/g, ' ');
  // Only the box itself is dark. Modulate would darken its texts too.
  assert.doesNotMatch(actions, /Box\.Modulate/);
  assert.match(actions, /tile\.Box\.SelfModulate = count\.HasValue \? Colors\.White : Colors\.DimGray;/);
  assert.match(actions, /tile\.Name\.ThemeTypeVariation = count\.HasValue \? "QuietLabel" : "DisabledLabel";/);
  assert.match(sourceFile('StyleTheme.cs'), /AddLabel\(type: "DisabledLabel",[^;]*color: StylePalette\.TextDisabled\);/);
  const [panel, disabled, quiet] = ['Panel', 'TextDisabled', 'TextQuiet'].map(name => colourIn('StylePalette.cs', name));
  const alpha = Number(sourceFile('HudRunScene.cs').match(/_boxFill = StylePalette\.Panel with \{ A = (0\.\d+)f \};/)[1]);
  const dimmed = colour => colour.map(part => part * 0x69 / 0xff);
  // The world shows a little through the tile. A white sky is the worst case.
  for (const behind of [0, 255]) {
    const tile = dimmed(panel).map(part => part * alpha + behind * (1 - alpha));
    assert(contrast(disabled, tile) >= 3, 'a disabled text over ' + behind);
    assert(contrast(dimmed(quiet), tile) < 2, 'the old look over ' + behind);
  }
});

test('RallyBanner_InTheWorld_StandsBetweenTheBuildingsAndTheArchers', () => {
  // The buildings, the banner and the archers share one layer, and of two nodes on one layer the later one is in front.
  // So the banner comes after the node of the ground with the buildings and right before the node of the archers.
  const banner = sourceFile('RallyBanner.cs').replace(/\s+/g, ' ');
  assert.match(banner, /world\.GetNodeOrNull<Node2D>\(path: FoundationCampWorld\.ArchersNode\) is \{ \} archers/);
  assert.match(banner,
    /world\.AddChild\(node: _layer\); world\.MoveChild\(childNode: _layer, toIndex: archers\.GetIndex\(\)\);/);
  const layers = sourceFile('CampWorldLayer.cs');
  assert.match(layers, /const int Buildings = 4;/);
  assert.match(layers, /const int Ground = Buildings;/);
  assert.match(sourceFile('RallyFlag.cs'), /const int Layer = CampWorldLayer\.Ground;/);
  const camp = sourceFile('FoundationCampWorld.cs');
  assert.match(camp, /const string ArchersNode = "CampArchers";/);
  assert.match(camp, /_posts = new Node2D \{ Name = ArchersNode, ZIndex = 0 \};/);
});

// The recorded prompt with the work bar of a tower over its middle. The numbers of the layers are those of the game.
const layerNumber = (file, name) => Number(sourceFile(file).match(new RegExp('const int ' + name + ' = (\\d+);'))?.[1]);
const cueAtPrompt = z => changed('prompt', (draw, at) => {
  const panel = at(paths.rally);
  panel.z = layerNumber('RallyLayout.cs', 'PanelLayer');
  const box = {x: panel.x, y: panel.y, width: 80, height: 22};
  draw.controls.push({...panel, ...box, z, path: 'CampCues/Cue_Work_left_tower_1/Label', text: 'Building',
    drawn: {left: box.x - 40, right: box.x + 40, top: box.y - 11, bottom: box.y + 11}});
});

test('DrawLayers_PromptAndCues_LieBetweenTheWorldAndTheHud', () => {
  const [prompt, cues] = [layerNumber('RallyLayout.cs', 'PanelLayer'), layerNumber('CampCueStyle.cs', 'Layer')];
  const above = [layerNumber('FoundationArrowPreview.cs', 'LayerZ'), layerNumber('HudLayers.cs', 'Hud'),
    Number(sourceFile('FoundationSpectatorPanel.cs').match(/ZIndex = (\d+),/)[1]),
    layerNumber('InventoryLayers.cs', 'Workspace'), Number(sourceFile('MapWindow.cs').match(/ZIndex = (\d+);/)[1]),
    Number(sourceFile('CampNotice.cs').match(/ZIndex = (\d+);/)[1]), layerNumber('OutcomeLayout.cs', 'CardLayer'),
    layerNumber('RunMenuPanel.cs', 'LayerZ')];
  // The names over the players are the highest things of the world in their place.
  const world = Number(sourceFile('FoundationWorld.tscn').match(/z_index = (\d+)/)[1]);
  assert(world < prompt && prompt < cues, [world, prompt, cues].join(' < '));
  for (const layer of above) assert(cues < layer, cues + ' < ' + layer);
  assert.match(sourceFile('RallyPanel.cs'), /panel\.ZIndex = RallyLayout\.PanelLayer;/);
  assert.match(sourceFile('FoundationCampCues.cs'), /ZIndex = CampCueStyle\.Layer,/);
  assert.equal(uncovered(cueAtPrompt(cues)), null, 'a work bar over the prompt');
});

test('Uncovered_CoveredControl_IsAViolation', async t => {
  for (const name of ['play', 'strip', 'map', 'camp', 'lanFourMap']) {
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
    'the map over the second row of four players': [changed('lanFourMap', (draw, at) => move(at(paths.map), 0, -70)),
      /CampaignMap covers Roster\/Player/],
    'the map over the lowest row of four players': [changed('lanFourMap', (draw, at) => move(at('Roster/Player4'), 0, 16)),
      /CampaignMap covers Roster\/Player4/],
    'the victory card over the roster': [changed('lanGuestCard', (draw, at) => move(at(paths.card), 200, -120)),
      /OutcomeCard covers Roster/],
    'the map over the strip': [changed('map', (draw, at) => move(at(paths.map), 0, 65)), /covers/],
    'a map without its rectangle': [changed('map', draw => {
      draw.controls = draw.controls.filter(entry => entry.path !== paths.map);
    }), /without the rectangle/],
    'the hint behind a tree': [changed('play', (draw, at) => { at(paths.hint).z = 0; }), /^Hint lies behind the things/],
    'the player list behind a portal': [changed('lanFourMap', (draw, at) => { at('Roster/Player1').z = 3; }),
      /^Roster\/Player1 lies behind the things/],
    'the prompt with the victory card': [changed('card', draw => {
      draw.controls.push(...recorded.prompt.controls.filter(({path: name}) => name === paths.rally));
    }), /RallyPanel shows with the victory card/],
    'a work bar under the prompt': [cueAtPrompt(10), /CampCues\/Cue_Work_left_tower_1\/Label lies under the prompt/],
    'a draw without controls': [changed('play', draw => { draw.controls = []; }), /no controls/],
    'a draw without a HUD record': [changed('play', draw => { delete draw.input.hud; }), /no HUD record/],
  };
  for (const [name, [draw, expected]] of Object.entries(bad)) {
    await t.test(name, () => assert.match(uncovered(draw) ?? 'accepted', expected));
  }
});

test('TextFits_CutOrCrossingText_IsAViolation', async t => {
  const texts = [paths.mapTitle, paths.mapNote, paths.portalName, paths.ownName, paths.legend];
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
    // The picture ends at 714, and its line at 715.
    assert.deepEqual([boxes['right.portal.1'].left, boxes['right.portal.1'].bottom], [822, 715]);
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
  await t.test('a camp, portal or ruin without its line is found on each map', () => {
    for (const kind of ['camp', 'portal', 'ruin']) {
      const draw = changed('map', ({input}) => {
        for (const marker of input.campaign.Map.Markers) if (kind === 'ruin' && marker.Kind === 'portal') marker.Kind = kind;
      });
      const {Map: map} = draw.input.campaign;
      const marks = marksOf(draw);
      assert.equal(markersOf(draw, painted(marks), map), null);
      const drawn = map.Markers.filter(({Kind}) => Kind === kind).map(({Id}) => Id);
      const lined = marks.map((mark, index) => [mark, index]).filter(([{id}]) => drawn.includes(id));
      assert(lined.length >= 2, kind);
      for (const [mark, index] of lined) {
        const bare = marks.map((entry, other) => other === index ? {...mark, shape: []} : entry);
        assert(markersOf(draw, painted(bare), map)?.includes(mark.id), kind);
      }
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
    assert.match(markersOf(without(paths.ownName + '1'), picture, map), /no row for a player/);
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
  // The contract lets only a player name on the map end in an ellipsis. `uncovered` judges its width. The own line has
  // no name in it.
  const name = path => ({width: 1280, height: 720, input: {}, controls: [{...entry('CampaignMap'), path,
    clipped: true}]});
  assert.equal(rendered.settledView(name('CampaignMap/Body/Picture/Player_1')), true);
  assert.equal(rendered.settledView(name('CampaignMap/Body/Picture/Player_1/More')), false);
  assert.equal(rendered.settledView(name('CampaignMap/Body/Picture/Own_1')), false, 'the own line is cut');
  const cut = width => changed('lanFourMap', draw => {
    const label = draw.controls.find(entry => /\/Player_2$/.test(entry.path));
    Object.assign(label, {clipped: true, drawn: {...label.drawn, right: label.drawn.left + width}});
  });
  assert.equal(uncovered(cut(240)), null);
  assert.match(uncovered(cut(120)), /Player_2 is cut before 240 px/);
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
  // Beside another target E opens the list. Then the line must not name the key, and alone it must.
  const beside = (draw, Count) => {
    const copy = structuredClone(draw);
    copy.input.campaign.Targets = {Open: false, Focus: 0, Rows: [], Count};
    return copy;
  };
  const keyless = changed('prompt', draw => {
    draw.input.campaign.Rally.Reason = null;
    draw.controls = draw.controls.filter(entry => entry.path !== paths.rallyReason);
  });
  assert.deepEqual([1, 2, 3].map(count => window.takesKey(beside(keyless, count))), [false, true, true],
    'without the key: wrong with one target, right with two');
  assert.deepEqual([1, 2, 3].map(count => window.takesKey(beside(free, count))), [true, false, false],
    'with the key: right with one target, wrong with two');
  assert.deepEqual([judge(beside(keyless, 2)), judge(beside(free, 1))], [null, null]);
  assert.match(judge(beside(free, 2)), /"E: Send squad .*" does not fit the state None beside another target/);
  assert.equal(window.takesKey(beside(recorded.prompt, 2)), false, 'a blocked offer cannot be used in the list either');
  const two = changed('prompt', draw => { draw.input.campaign.Rally.Archers = 2; });
  assert.match(judge(two), /RallySquad says "Squad: 2 melee · 1 archer" and not "Squad: 2 melee · 2 archers"/);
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
  // The stones and the fading rocks of U-107. The old game had no stones and no rocks after the destruction.
  const drawn = (name, change) => window.stageLook(changed(name, draw => {
    Object.assign(draw.input.campaign.Portal[0], change);
  }), id);
  for (const [name, count] of Object.entries({portalIntact: 0, portalDamaged: 6, portalBadly: 13, portalClip: 13,
    portalRuin: 13})) {
    assert.match(drawn(name, {Debris: count ? 0 : 6}), new RegExp('stones and not ' + count + ' while'), name);
    assert.match(drawn(name, {Rocks: 0.5}), /drawn at 0\.5 and not at 0 while/, name);
  }
  const fading = (age, Rocks) => window.stageLook(changed('portalClip', draw => {
    draw.input.survivors.Brief.Elapsed = draw.input.survivors.World.Elapsed = portal(draw).DestroyedAt + age;
    draw.input.campaign.Portal[0].Rocks = Rocks;
  }), id);
  assert.deepEqual([fading(0, 1), fading(500, 0.5), fading(1000, 0)], [null, null, null]);
  assert.match(fading(500, 0), /drawn at 0 and not at 0\.5 while it looks Destroying/);
  assert.match(fading(500, undefined), /drawn at undefined/);
  const art = (name, ...entries) => window.stageLook(changed(name, draw => { draw.input.campArt = entries; }), id);
  assert.match(art('portalDamaged'), /draws "" and not "right.portal.1:active" while right.portal.1 looks Damaged/);
  assert.match(art('portalClip', id + ':common.s0.16752'), /draws "right.portal.1:common.s0.16752" and not ""/);
  assert.match(art('portalClip', id + ':active'), /draws "right.portal.1:active" and not ""/);
  assert.match(art('portalRuin'), /draws "" and not "right.portal.1:common.s0.16752"/);
  assert.match(art('portalRuin', id + ':active', id + ':common.s0.16752'), /and not "right.portal.1:common.s0.16752"/);
  assert.match(window.stageLook(changed('portalClip', draw => { delete draw.input.campArt; }), id), /no camp art/);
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

test('CrowdDrawn_ZombieWithoutAFigure_IsAViolation', () => {
  const verdict = change => window.crowdDrawn(changed('nightCrowd', change));
  assert.equal(window.crowdDrawn(recorded.nightCrowd), null);
  const inside = Object.keys(window.zombiesInView(recorded.nightCrowd));
  assert.equal(inside.length, 3, 'the sample has the least crowd');
  assert.match(verdict(draw => { draw.appearance = []; }), /has no figure$/, 'an empty night');
  assert.match(verdict(draw => { delete draw.appearance; }), /has no figure$/, 'a record without figures');
  for (const id of inside) {
    const lost = change => verdict(draw => change(draw, draw.appearance.find(figure => figure.id === id)));
    assert.equal(lost((draw, figure) => { draw.appearance.splice(draw.appearance.indexOf(figure), 1); }),
      id + ' has no figure');
    assert.equal(lost((draw, figure) => { figure.visible = false; }), id + ' has no figure');
    assert.match(lost((draw, figure) => { figure.screenX -= 31; }), new RegExp('^' + id + ' is drawn at '));
    assert.equal(lost((draw, figure) => { figure.screenY = 5000; }), 'the picture shows only 2 zombies');
    // The picture of a guest is a little older than his record.
    assert.match(lost((draw, figure) => { figure.screenX -= 29; }) ?? 'good', /^good$|shows only 2 zombies$/);
  }
  const all = change => verdict(draw => draw.appearance.forEach(change));
  assert.match(all(figure => { figure.screenX = 640; }), /is drawn at 640, not at /, 'one heap');
  assert.match(all(figure => { figure.screenX = 1280 - figure.screenX; }), /is drawn at /, 'mirrored places');
  assert.match(all(figure => { figure.screenY = 5000; }), /^the picture shows only 0 zombies$/, 'below the ground');
  assert.match(all(figure => { delete figure.screenX; }), /is drawn at undefined/);
  assert.equal(verdict(draw => { draw.cameraX += 1000; }), 'only 0 zombies are in the view');
  assert.equal(verdict(draw => { draw.input.campaign.Sky.Body = 'sun'; }), 'the moon does not shine');
});

test('SettledView_ZombieNearTheCameraWithoutAFigure_IsNotSettled', () => {
  assert.equal(rendered.settledView(recorded.nightCrowd), true);
  for (const kind of ['Hostiles', 'Bodies']) {
    // One unit covers 40 pixels of the screen, and a figure 27 u or more from its middle may be missing.
    const near = recorded.nightCrowd.appearance.filter(figure => figure.kind === kind
      && Math.abs(figure.screenX - 640) < 27 * 40).map(({id}) => id);
    assert(near.length > 3, kind);
    for (const id of near) {
      assert.equal(rendered.settledView(changed('nightCrowd', draw => {
        draw.appearance = draw.appearance.filter(figure => figure.id !== id);
      })), false, kind + ' ' + id);
    }
  }
  // Farther than 27 u nobody needs a figure.
  assert.equal(rendered.settledView(changed('nightCrowd', draw => { draw.cameraX -= 2000; draw.appearance = []; })), true);
});

test('CrowdTimes_SpanWithoutADrawnCrowd_IsRefused', () => {
  const shown = figures => spans.night.map((row, index) => ({...row, figures: figures(index)}));
  const times = rows => window.crowdTimes(rows, NightFrom, NightTo, new Set());
  assert.equal(times(shown(() => 3)).crowdPictures, spans.night.length);
  assert.throws(() => times(shown(() => 0)), /a crowd is drawn in only 0 of 130 pictures/);
  assert.throws(() => times(shown(() => 2)), /a crowd is drawn in only 0 of/, 'one figure too few');
  assert.throws(() => times(shown(index => index % 2 ? 9 : 0)), /a crowd is drawn in only 65 of/);
  assert.throws(() => times(spans.night), /a crowd is drawn in only 0 of/, 'a record without figures');
  assert.equal(window.drawRow(recorded.nightCrowd).figures, 3);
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
// What only two players show.

test('Shot_FiguresOfThePast_AreNoPicture', () => {
  const draw = Elapsed => ({input: {survivors: {Brief: {Elapsed: 5000}, World: {Elapsed: 5000}}, campaign: {Crowd:
    {Elapsed}}}});
  assert.equal(window.behind(draw(4950)), 50);
  assert(window.behind(draw(4000)) > window.PresentMs);
  assert(window.SettledMs < window.PresentMs, 'the wait leaves room for some late pictures');
  assert.equal(window.behind(draw(undefined)), Infinity, 'a record without the time of the figures');
  assert.equal(window.behind({input: {survivors: null}}), Infinity, 'a record without a run');
});

test('TokensSpread_TokensAtOnePlace_StandSideBySide', async t => {
  const real = recorded.lanGuestCard;
  const at = xs => changed('lanGuestCard', ({input}) => {
    input.campaign.Map.Markers = xs.map((X, index) => ({Kind: 'player', Id: 'player-' + (index + 1), X}));
  });
  const marks = draw => window.stripMarks(draw, draw.input.campaign.Map);
  const judge = (draw, list = marks(draw)) => window.tokensSpread(draw, painted(list), window.playersOf(draw,
    draw.input.campaign.Map));
  const token = (list, id) => list.findIndex(mark => mark.id === id);
  const place = (list, id, x) => list.map((mark, index) => index === token(list, id) ? shifted(mark, x) : mark);
  await t.test('two recorded players at one place', () => {
    const players = window.playersOf(real, real.input.campaign.Map);
    assert.equal(players.length, 2);
    const [one, two] = window.tokenPlaces(players).map(({x}) => x).sort((a, b) => a - b);
    assert.equal(two - one, 24);
    assert.equal(judge(real), null);
    assert.match(judge(real, place(marks(real), 'player-2', -24)), /no token of|stands at/, 'both at one place');
    assert.match(judge(real, place(marks(real), 'player-2', 3)), /player-2 stands at/);
    const near = at([-1000, 4000]);
    assert.equal(judge(near), null, 'two players 5 u from each other');
    assert.match(judge(near, place(marks(near), 'player-2 tick', 24)), /no tick shows the place of player-2/);
    assert.match(judge(real, marks(real).filter(({id}) => id !== 'player-1')), /no token of player-1/);
  });
  await t.test('four calculated players for the planned rows', () => {
    const four = at([-1000, -1000, -1000, -1000]);
    const xs = window.tokenPlaces(window.playersOf(four, four.input.campaign.Map)).map(({x}) => x).sort((a, b) => a - b);
    assert.deepEqual(xs.map(x => Math.round(x - xs[0])), [0, 24, 48, 72], '96 px with the width of one token');
    assert.equal(judge(four), null);
    assert.match(judge(four, place(marks(four), 'player-3', 24)), /player-3|player-4/);
    assert.equal(judge(at([-60_000, 60_000])), null, 'two players far from each other');
  });
  assert.match(judge(at([0])), /the record has 1 players/);
  assert.match(window.tokensSpread(real, painted([]), undefined), /the record has 0 players/);
  const {input: {campaign: {Map: map}}} = real;
  assert.match(window.tokensSpread(changed('lanGuestCard', draw => {
    draw.controls = draw.controls.filter(entry => entry.path !== paths.strip);
  }), painted([]), window.playersOf(real, map)), /strip has no rectangle/);
});

test('RosterFits_MissingRowOrOpenInventory_IsAViolation', () => {
  const fits = (change, count = 2) => window.rosterFits(changed('lanGuestCard', change), count);
  const row = at => at('Roster/Player2');
  assert.equal(window.rosterFits(recorded.lanGuestCard, 2), null);
  assert(window.rosterBottom(recorded.lanGuestCard) <= 88, 'three lines of 24 px');
  assert.match(fits(draw => { draw.controls = draw.controls.filter(entry => entry.path !== 'Roster/Player2'); }),
    /has no Player2/);
  assert.match(fits(() => {}, 3), /has no Player3/);
  assert.match(fits(() => {}, 1), /2 rows for 1 players/);
  assert.match(fits(draw => { draw.input.inventoryOpen = true; }), /full screen/);
  assert.match(fits((draw, at) => { row(at).clipped = true; }), /Player2 is cut/);
  assert.match(fits((draw, at) => { move(row(at), 0, -24); }), /crosses a row/);
  assert.match(fits((draw, at) => { move(row(at), -700, 60); }), /slot of the notices/);
  assert.match(fits((draw, at) => { move(row(at), -300, 100); }), /place of the prompt/);
  assert.match(fits((draw, at) => { move(row(at), 200, 0); }), /leaves the view/);
});

test('MapKept_ClosedMapOrNoLostFocus_IsAViolation', () => {
  const rows = (...states) => states.map(([Focused, Open], index) => ({Draw: index, Focused, Open}));
  const [front, away] = [[true, true], [false, true]];
  assert.equal(window.mapKept(rows(front, away, away, front)), null);
  assert.match(window.mapKept(rows(front, away, [false, false], front)), /closed at 2/);
  assert.match(window.mapKept(rows(front, front)), /no draw without the focus/);
  assert.match(window.mapKept(rows(front, away)), /begin and end/);
  assert.match(window.mapKept(rows(front, away, front, away, front)), /a second time/);
  assert(window.mapKept([]), 'no draws');
  const row = window.mapRow({...recorded.map, focused: false});
  assert.deepEqual([row.Focused, row.Open], [false, true], 'the row comes from the record');
  assert.equal(window.mapRow({...recorded.strip, focused: true}).Open, false);
});

test('RefusedInPrompt_NoWordOrLessMoney_IsAViolation', () => {
  const reason = 'campaign.rally.blocked.out';
  const [before, told] = [recorded.lanOffer, recorded.lanRefused];
  const judge = (change = () => {}) => window.refusedInPrompt([before, changed('lanRefused', change)], reason);
  assert.equal(judge(), null);
  assert.match(judge((draw, at) => { at(paths.rallyMessage).text = ''; }), /no draw says/);
  assert.match(judge(draw => { draw.input.survivors.Views.status.Header.Hud.Money -= 25; }), /the money goes from/);
  assert.match(judge((draw, at) => { at(paths.rallyMessage).height = 72; }), /two lines/);
  assert.match(judge((draw, at) => { at(paths.rallyMessage).clipped = true; }), /two lines/);
  assert.match(judge((draw, at) => { move(at(paths.rallyMessage), 0, 200); }), /leaves its panel/);
  assert.match(window.refusedInPrompt([told, told], reason), /before the key/);
  assert.match(window.refusedInPrompt([told], reason), /do not span/);
  assert.match(window.refusedInPrompt([before, told], 'campaign.rally.blocked.returning'), /no draw says/, 'another reason');
});

// The notice of RallyPanel: a label of its text width in the slot at (24, 76).
function noticeDraw(change = () => {}) {
  return changed('lanRefused', (draw, at) => {
    draw.controls = draw.controls.filter(entry => entry.path !== paths.rally && !entry.path.startsWith(paths.rally + '/'));
    const box = {left: 24, top: 76, right: 354, bottom: 112};
    draw.controls.push({...at('RunHud/Health/Value'), path: paths.rallyNotice, x: 189, y: 94, width: 330, height: 36, z: 52,
      drawn: box, text: rendered.copy('campaign.rally.recall-failed', {reason: rendered.copy('campaign.rally.blocked.reach')})});
    change(draw, wanted => draw.controls.find(entry => entry.path === wanted));
  });
}
test('RefusedInSlot_NoNoticeOrOpenPrompt_IsAViolation', () => {
  const judge = change => window.refusedInSlot(noticeDraw(change), 'campaign.rally.blocked.reach');
  assert.equal(judge(), null);
  assert.equal(noticeDraw().controls.at(-1).text, 'Squad not recalled: You are out of reach.');
  assert.match(window.refusedInSlot(recorded.lanRefused, 'campaign.rally.blocked.reach'), /prompt still shows/);
  assert.match(judge(draw => { draw.controls.pop(); }), /slot is empty/);
  assert.match(judge((draw, at) => { at(paths.rallyNotice).text = 'Squad not sent.'; }), /says "Squad not sent\."/);
  assert.match(judge((draw, at) => { at(paths.rallyNotice).clipped = true; }), /is cut/);
  assert.match(judge((draw, at) => { move(at(paths.rallyNotice), 0, 40); }), /leaves its slot/);
  assert.match(judge((draw, at) => { at(paths.rallyNotice).height = 80; }), /leaves its slot/, 'three lines');
  // The slot may lie over its neighbours in the HUD and over nothing else.
  assert.equal(uncovered(noticeDraw()), null);
  assert.match(uncovered(noticeDraw((draw, at) => { move(at(paths.rallyNotice), 0, -40); })), /RallyNotice covers RunHud\//);
  assert.match(uncovered(noticeDraw((draw, at) => { at(paths.rallyNotice).width = 1400; })), /RallyNotice covers/);
  assert.match(sourceFile('RallyPanel.cs'), /_slot = new\(x: 24, y: 76, width: 580, height: 36\)/);
  const reasons = sourceFile('RallyText.cs');
  assert(reasons.includes('"OutOfReach" => "campaign.rally.blocked.reach"'));
});

test('GuestCard_ContinueButton_IsAViolation', () => {
  const judge = change => window.guestCard(changed('lanGuestCard', change));
  assert.equal(window.guestCard(recorded.lanGuestCard), null);
  assert.match(window.guestCard(recorded.card), /has a Continue button/, 'the card of a host');
  assert.match(judge((draw, at) => { draw.controls.push({...at(paths.cardMenu), path: paths.cardContinue}); }),
    /has a Continue button/);
  const note = rendered.copy('campaign.victory.guest-note');
  assert.match(judge(draw => { draw.controls = draw.controls.filter(({text}) => text !== note); }), /no note/);
  assert.match(judge(draw => { draw.controls = draw.controls.filter(({path: name}) => name !== paths.cardMenu); }),
    /does not show/);
  assert.match(judge(draw => { draw.controls = []; }), /card does not show/);
});

test('CardBesideSpectator_Overlap_IsAViolation', () => {
  const judge = change => window.cardBesideSpectator(changed('lanWatching', change));
  const {lanWatching: real} = recorded;
  assert.deepEqual([window.cardBesideSpectator(real), uncovered(real)], [null, null], 'a dead player has no HUD');
  const parts = real.controls.filter(entry => entry.path.startsWith('SpectatorCard/'));
  const right = Math.max(...parts.map(entry => entry.x + entry.width / 2));
  const card = real.controls.find(entry => entry.path === paths.card);
  assert.match(judge((draw, at) => { move(at(paths.card), right - (card.x - card.width / 2) - 8, 200); }),
    /card covers SpectatorCard/, '8 px over it');
  assert.match(judge(draw => { draw.controls = draw.controls.filter(entry => !entry.path.startsWith('SpectatorCard/')); }),
    /spectator does not show/);
  assert.match(judge(draw => { draw.controls = []; }), /card does not show/);
});

test('CardBelowNotice_CardAtItsUsualPlace_IsAViolation', () => {
  const judge = change => window.cardBelowNotice(changed('lanTransfer', change));
  assert.equal(window.cardBelowNotice(recorded.lanTransfer), null);
  assert.match(judge((draw, at) => { move(at(paths.card), 0, -31); }), /begins at y 160 and not at y 191/);
  assert.match(judge(draw => { draw.controls = draw.controls.filter(entry => entry.path !== 'ControlTransferred'); }),
    /no transfer notice/);
  assert.match(window.cardBelowNotice(recorded.card), /no transfer notice/);
  assert.match(judge(draw => { draw.controls = []; }), /card does not show/);
});

test('SpectatorFocus_LostFocus_IsAViolation', () => {
  const {lanWatching: real} = recorded;
  assert.equal(window.spectatorChoice(real), 'SpectatorCard/NextTeammate');
  assert.equal(window.spectatorFocus(real, structuredClone(real)), null);
  const without = changed('lanWatching', (draw, at) => { delete at('SpectatorCard/NextTeammate').focused; });
  assert.match(window.spectatorFocus(real, without), /to null/);
  assert.match(window.spectatorFocus(without, real), /had the focus/);
  const other = changed('lanWatching', (draw, at) => {
    delete at('SpectatorCard/NextTeammate').focused;
    at('SpectatorCard/Respawn').focused = true;
  });
  assert.match(window.spectatorFocus(real, other), /to SpectatorCard\/Respawn/);
  const open = changed('lanWatching', (draw, at) => { draw.controls.push({...at(paths.card), path: paths.map}); });
  assert.match(window.spectatorFocus(real, open), /map still shows/);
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

// ---------------------------------------------------------------------------------------------------------------
// The rows for two players.

const lanRows = () => loadCatalog(repository).cases.filter(row => row.group === 'campaign.lan');

test('CampaignLan_CasesAndVariants_FollowCatalogOrder', () => {
  assert.deepEqual(Object.keys(lan.cases), lanRows().map(row => row.id));
  for (const name of ['open', 'reset', 'close', 'budgetMs']) assert.equal(typeof lan[name], 'function', name);
  const {caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs, rolesFor} = lan.helpers;
  assert.deepEqual(Object.keys(caseAllowanceMs), Object.keys(lan.cases));
  assert.deepEqual([sessionAllowanceMs, resetAllowanceMs], [180_000, 30_000]);
  for (const runGroup of ['campaign.lan', 'campaign.lan.four-player']) {
    const rows = lanRows().filter(row => row.runGroup === runGroup);
    const ids = rows.map(row => row.id);
    assert.equal(ids.length, 3);
    assert.deepEqual(rolesFor(ids), rows[0].roles, runGroup);
    assert.equal(lan.budgetMs(ids), 180_000 + 3 * (30_000 + (runGroup === 'campaign.lan' ? 360_000 : 480_000)));
    assert.equal(groupLimit(lan, ids), lan.budgetMs(ids) + limitMarginMs);
  }
  assert.throws(() => rolesFor(lanRows().map(row => row.id)), 'no mix of two and four windows');
  assert.throws(() => lan.budgetMs([]), /CAMPAIGN_BUDGET_SELECTION/);
  assert.throws(() => lan.budgetMs(['campaign.lan.unknown']), /CAMPAIGN_BUDGET_CASE/);
});

test('CampaignLan_AllCases_ReferenceDefinedHelpers', async t => {
  const code = fs.readFileSync(lanFile, 'utf8').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/ .*$/gm, '');
  const exports = {run: rendered, window: driver.helpers, camp: require('./camp-solo.cjs').helpers,
    base: require('./campaign-headless.cjs').helpers, lan: require('./campaign-headless-lan.cjs').helpers,
    native: require('./survivors-headless.cjs').helpers};
  await t.test('it uses only what the modules export', () => {
    for (const [name, members] of Object.entries(exports)) {
      const used = [...code.matchAll(new RegExp('(?<![\\w$.\\/-])' + name + '\\.(?!cjs)([A-Za-z_$][\\w$]*)', 'g'))]
        .map(match => match[1]);
      const unpacked = [...code.matchAll(new RegExp('const\\s*\\{([^}]*)\\}\\s*=\\s*' + name + ';', 'g'))]
        .flatMap(([, list]) => list.split(',').map(entry => entry.trim().split(':')[0]).filter(Boolean));
      assert(used.length + unpacked.length > 0, name + ' is used');
      assert.deepEqual([...used, ...unpacked].filter(entry => !(entry in members)), [], name);
    }
  });
  await t.test('it takes pictures only through the wrapper', () => {
    assert.equal(code.match(/run\.picture\(|camp\.shot\(|render\.capture/g), null);
  });
  await t.test('every row stops at its first step', async () => {
    const stop = new Error('STUB_STEP');
    const stub = {...rendered, enter: () => Promise.reject(stop), focus: () => Promise.reject(stop)};
    const helpers = {...driver.helpers, enter: () => Promise.reject(stop), drawMark: () => 0};
    const {cases} = loadWith(lanFile, {'./survivors-rendered.cjs': stub, './campaign-solo.cjs': {helpers}});
    for (const [id, invoke] of Object.entries(cases)) {
      const peers = [{role: 'host'}, {role: 'guest-1'}];
      await assert.rejects(invoke({root: repository, peers, port: 9, input: {records: []}}, {}), error => error === stop,
        id);
    }
  });
});

// A host and a guest at one rally. Both windows show an order in the next draw, but the guest sees nothing new while the
// road is held.
function contestWorld({leaks = false, hostStatus = 'Accepted', guestStatus = 'SquadOut', limit = false} = {}) {
  const world = {frame: 0, held: false, orderedAt: null, front: null, calls: [], pressed: {}};
  const shows = role => {
    if (world.orderedAt === null) return 'None';
    if (role === 'host') return 'Out';
    return !world.held && world.frame > world.orderedAt ? 'Out' : 'None';
  };
  const draw = ({role}) => ({drawFrame: world.frame, focused: world.front === role, input: {campaign: {Rally:
    {State: shows(role), Price: 25}}, survivors: {Views: {status: {Header: {Hud: {Money: 100}}}}}}});
  const until = async (peer, rule, label) => {
    for (let count = 0; count < 50; count++) {
      world.frame++;
      const now = draw(peer);
      if (rule(now.input, now)) return now;
    }
    throw new Error('RENDERED_DEADLINE ' + peer.role + ' ' + label);
  };
  const stub = {...rendered, last: draw,
    async focus(state, peer) { world.front = peer.role; world.calls.push('focus ' + peer.role); return draw(peer); },
    async useTarget(state, peer, kind, id) {
      assert.deepEqual([kind, id], ['Rally', 'left.rally'], 'the rally is chosen by its name');
      assert.equal(world.front, peer.role, 'only the window in front takes a key');
      world.calls.push('press ' + peer.role + ' at ' + shows(peer.role) + ', host ' + shows('host'));
      world.pressed[peer.role] = true;
      if (peer.role === 'host' && hostStatus === 'Accepted') world.orderedAt = world.frame;
    },
    async openTargets(state, peer) {
      assert.equal(world.front, peer.role, 'only the window in front takes a key');
      world.calls.push('list of ' + peer.role);
      world.listed = peer.role;
    },
    async takeTarget(state, peer, kind, id) {
      assert.equal(world.listed, peer.role, 'only an open list has a row');
      return stub.useTarget(state, peer, kind, id);
    }};
  const headless = require('./survivors-headless.cjs');
  const receipt = async (state, {role}) => {
    if (!world.pressed[role]) throw new Error('no press of ' + role);
    if (role === 'guest-1') assert.equal(world.held, false, 'the answer of the host waits on the road');
    return {runAction: {status: role === 'host' ? hostStatus : guestStatus}};
  };
  const {helpers} = loadWith(lanFile, {'./survivors-rendered.cjs': stub,
    './survivors-headless.cjs': {...headless, helpers: {...headless.helpers, receipt: async (...values) => {
      await new Promise(resolve => setImmediate(resolve));
      while (values[1].role === 'guest-1' && world.held) await new Promise(resolve => setImmediate(resolve));
      return receipt(...values);
    }}},
    './campaign-solo.cjs': {helpers: {...driver.helpers, after: until, present: async () => {}, drawMark: () => 0,
      takesKey: now => now.input.campaign.Rally.State !== 'Returning'}}});
  const road = {hold() { world.held = !leaks; world.calls.push('hold'); }, release() {
    if (world.held && limit) { world.held = false; throw new Error('CAMPAIGN_ROAD held for 9000 ms'); }
    world.held = false;
    world.calls.push('release');
    return 400;
  }};
  return {world, contest: () => helpers.contestedSend({}, {role: 'host'}, {role: 'guest-1'}, road)};
}

test('ContestedSend_TwoPlayers_PressInAFixedOrder', async t => {
  await t.test('the guest presses after the draws of the host show the squad, at his own old offer', async () => {
    const {world, contest} = contestWorld();
    const {won, lost} = await contest();
    assert.deepEqual(world.calls.filter(call => !call.startsWith('focus')), ['list of guest-1', 'hold', 'press host at None, host None',
      'press guest-1 at None, host Out', 'release', 'release']);
    assert.deepEqual([won.status, lost.status, won.heldMs], ['Accepted', 'SquadOut', 400]);
    assert(won.shown > won.drawFrame && lost.drawFrame > won.shown, 'the draws are in this order too');
  });
  await t.test('a guest who already sees the squad presses nothing', async () => {
    const {world, contest} = contestWorld({leaks: true});
    await assert.rejects(contest(), /CAMPAIGN_CONTEST guest-1 sees Out before camp-assault/);
    assert(!world.pressed['guest-1'] && world.calls.at(-1) === 'release');
  });
  await t.test('a refused host ends the race before the guest presses', async () => {
    const {world, contest} = contestWorld({hostStatus: 'SquadOut'});
    await assert.rejects(contest(), /CAMPAIGN_CONTEST host SquadOut/);
    assert(!world.pressed['guest-1'] && !world.held, 'the road is open again');
  });
  await t.test('a second squad fails', async () => {
    await assert.rejects(contestWorld({guestStatus: 'Accepted'}).contest(), /CAMPAIGN_CONTEST guest Accepted/);
  });
  await t.test('a road that was held too long fails', async () => {
    await assert.rejects(contestWorld({limit: true}).contest(), /CAMPAIGN_ROAD held/);
  });
});

// A guest who walks away from the rally. His window shows nothing new while the road is held. `status` is the answer of
// the host, and `stays` keeps the guest at his place.
test('RefusedAway_HeldRoad_AnswersAfterTheWay', async t => {
  const late = 'campaign-lan-rally-notice changed before its image';
  const visit = async ({status = 'OutOfReach', stays = false, blind = false, pictures = []} = {}) => {
    const world = {held: false, x: -17_500, walks: false, asked: false, calls: []};
    const sees = role => role === 'host' || !world.held;
    const draw = ({role}) => {
      if (world.walks && !stays) world.x += 100;
      const near = world.seen === undefined || sees(role) ? world.x < -17_000 : world.seen;
      if (role === 'guest-1') world.seen = near;
      const shows = near || role === 'host';
      const text = rendered.copy(world.asked && !blind ? 'campaign.rally.recalling' : 'campaign.rally.recall');
      return {drawFrame: 1, focused: true, controls: shows ? [{path: paths.rallyOffer, visible: true, text}] : [], input: {
        campaign: {Rally: shows ? {State: 'Out', Price: 0} : null}, survivors: {Views: {status: {Header: {Hud:
        {Money: 5}}}}}}};
    };
    const stub = {...rendered, last: draw, focus: async (state, peer) => draw(peer), look: async () => {},
      press: async (state, peer, code, down) => { world.walks = down; world.calls.push(down ? 'walk' : 'stand'); },
      useTarget: async (state, peer, kind) => { world.asked = true; world.calls.push('E at ' + world.x);
        assert.equal(kind, 'Rally'); }};
    const until = async (peer, rule, label) => {
      for (let count = 0; count < 50; count++) {
        const now = draw(peer);
        if (rule(now.input, now)) return now;
      }
      throw new Error('RENDERED_DEADLINE ' + label);
    };
    const [headless, real] = [require('./survivors-headless.cjs'), require('./campaign-headless.cjs')];
    const {helpers} = loadWith(lanFile, {'./survivors-rendered.cjs': stub,
      './survivors-headless.cjs': {...headless, helpers: {...headless.helpers, receipt: async () =>
        ({runAction: {status}})}},
      './campaign-headless.cjs': {...real, helpers: {...real.helpers, reading: () => ({brief: {Survivor: {Id: 'g'}},
        world: {Actors: [{Id: 'g', X: world.x}], Rallies: [{Id: 'left.rally', X: -20_000, State: 'Out'}]}})}},
      './campaign-solo.cjs': {helpers: {...driver.helpers, after: until, takesKey: now => now.controls.length > 0,
        refusedInSlot: () => null, shot: async (state, peer) => {
          world.calls.push('picture');
          const fault = pictures.shift();
          if (fault) throw new Error(fault);
          return {draw: draw(peer)};
        }}}});
    const road = {hold() { world.held = true; world.calls.push('hold'); }, release() {
      if (world.held) world.calls.push('release');
      world.held = false;
      return 700;
    }};
    try { return {world, ...await helpers.refusedAway({}, {role: 'host'}, {role: 'guest-1'}, road)}; }
    catch (error) {
      assert(!world.held && !world.walks, 'the road is open and no key is down');
      throw error;
    }
  };
  await t.test('he asks outside the reach, and the answer comes after the release', async () => {
    const {world, heldMs, status, place} = await visit();
    assert.deepEqual(world.calls.map(call => call.replace(/ at .*/, '')), ['hold', 'walk', 'stand', 'E', 'release', 'picture']);
    assert(place > -16_500 && Number(world.calls[3].slice(5)) > -16_500);
    assert.deepEqual([heldMs, status], [700, 'OutOfReach']);
  });
  await t.test('a figure that comes one draw too late costs one more picture, and no more', async () => {
    const {world, status} = await visit({pictures: [late]});
    assert.deepEqual([world.calls.filter(call => call === 'picture').length, status], [2, 'OutOfReach']);
    await assert.rejects(visit({pictures: [late, late]}), /changed before its image/);
    const [gone, second] = ['RENDERED_DEADLINE the notice', 'a second picture'];
    await assert.rejects(visit({pictures: [gone, second]}), /RENDERED_DEADLINE the notice/);
    const empty = late + ' (campaign-lan-rally-notice: the notice slot is empty)';
    await assert.rejects(visit({pictures: [empty, second]}), /the notice slot is empty/);
  });
  await t.test('a guest who does not move', () => assert.rejects(visit({stays: true}), /the guest leaves the rally/));
  await t.test('a request that does not go', () => assert.rejects(visit({blind: true}), /is on its way/));
  await t.test('an accepted recall', () => assert.rejects(visit({status: 'Accepted'}), /CAMPAIGN_CONTEST guest Accepted/));
});

// A guest that hears nothing for this time counts as cut off. The hold must end before.
test('HoldMs_IsShorterThanTheSilence', () => {
  const source = fs.readFileSync(path.join(repository, 'src/godot-game/game/foundation/session',
    'FoundationConnectionLifetime.cs'), 'utf8');
  const silent = Number(/SilentMilliseconds\s*=\s*([\d_]+)/.exec(source)[1].replaceAll('_', ''));
  assert(lan.helpers.HoldMs < silent, lan.helpers.HoldMs + ' ms against ' + silent);
});

test('OpenRoad_WhileHeld_KeepsTheOrder', async t => {
  const socket = () => new Promise((resolve, reject) => {
    const made = dgram.createSocket('udp4');
    t.after(() => made.close());
    made.once('error', reject);
    made.bind(0, '127.0.0.1', () => resolve(made));
  });
  const [host, guest] = [await socket(), await socket()];
  const [toHost, toGuest] = [[], []];
  host.on('message', (bytes, from) => { toHost.push(bytes.toString()); host.send('re ' + bytes, from.port, from.address); });
  guest.on('message', bytes => toGuest.push(bytes.toString()));
  const until = async (rule, label) => {
    for (let count = 0; count < 400; count++) {
      if (rule()) return;
      await new Promise(resolve => setTimeout(resolve, 5));
    }
    throw new Error('no ' + label);
  };
  // The time of the road is the one of the test, so a busy PC cannot end the hold.
  let time = 1000;
  const road = await lan.helpers.openRoad(host.address().port, 1500, () => time);
  t.after(() => road.close());
  const say = text => guest.send(text, road.port, '127.0.0.1');
  say('a');
  await until(() => toGuest.length === 1, 'first answer');
  road.hold();
  for (const text of ['b', 'c', 'd']) {
    say(text);
    await until(() => toHost.at(-1) === text, 'message to the host while the road is held');
  }
  await new Promise(resolve => setTimeout(resolve, 50));
  assert.deepEqual(toGuest, ['re a'], 'nothing reaches the guest');
  time += 1500;
  assert.equal(road.release(), 1500);
  await until(() => toGuest.length === 4, 'held answers');
  assert.deepEqual(toGuest, ['re a', 're b', 're c', 're d']);
  assert.equal(road.release(), 0, 'a second release does nothing');
  road.hold();
  time += 1501;
  assert.throws(() => road.release(), /CAMPAIGN_ROAD held for 1501 ms/);
});

test('NightSound_OldEarlyOrMissing_IsAViolation', () => {
  const [old, dawn, fresh] = ['71:Nightfall:warning.assault.night', '72:Dawn:warning.assault.day',
    '73:Nightfall:warning.assault.night'];
  const row = (at, ...cues) => ({at, cues: [old, dawn, ...cues]});
  const judge = (...rows) => window.nightSound(rows, [old, dawn], 1_500_000);
  assert.equal(judge(row(1_499_227), row(1_500_011, fresh)), null);
  assert.match(judge(row(1_499_227), row(1_500_011)), /no draw has a new sound/);
  assert.match(judge(row(1_499_990, fresh), row(1_500_011, fresh)), /sounds at 1499990, before 1500000/);
  assert.match(judge(row(1_500_011, '74:Dawn:warning.assault.day')), /no draw has a new sound/);
  assert.match(judge(), /no draw has a new sound/);
});

// ---------------------------------------------------------------------------------------------------------------
// What stops a row that waits for a state that never comes.

// A game in which host time goes on and nothing else happens. `shows` is what the record says in every draw.
function stuckGame(shows = {}) {
  const game = {now: 0, steps: 0, commits: 0, shows};
  const row = {campaign: {Rally: {State: 'Out', Price: 0, Next: 'left.portal.1'}, Map: {}}, survivors: {Views: {status: {Header: {Hud: {Money: 0}}}}},
    campWindow: {AtMainBuilding: true}, campWorldCues: {Visible: []}, ...shows.row};
  const world = {Actors: [], People: [], CampLeft: -25_000, Sites: [], ...shows.world,
    Rallies: [{Id: 'left.rally', State: 'Returning', Next: 'left.portal.1', X: -20_000, ...shows.rally}]};
  const draw = {drawFrame: 1, focused: true, controls: [], input: row};
  const reading = Object.assign(() => ({now: game.now, row, world}), {of: () => ({now: game.now, row, world})});
  const pass = async (state, peer, ms) => {
    if (++game.steps > 5000) throw new Error('STUB the loop never ends');
    game.now += ms;
    return row;
  };
  const real = require('./campaign-headless.cjs').helpers;
  const base = {...real, reading, pass, requireRule: () => {}, waitWorks: async () => {}, portalHit: async () => {},
    freshAudit: async () => ({Orders: [{Members: ['survivor-02']}], Zombies: [], Warriors: [], ...shows.audit})};
  const listed = {...draw, input: {...draw.input, campaign: {...draw.input.campaign, Targets: {Open: true, Focus: 0,
    Rows: [{Kind: 'Rally', Id: 'left.rally', Text: rendered.copy('campaign.rally.recall-wait'), Enabled: false}]}}}};
  const stub = {...rendered, last: () => draw, tap: async () => {}, useTarget: async () => [], openTargets: async () =>
    listed, choose: async () => {}, focus: async () => draw,
    committed: async () => draw, control: async () => ({x: 0, y: 0}), press: async () => {}, look: async () => {}};
  const camp = require('./camp-solo.cjs').helpers;
  const quiet = Object.fromEntries(Object.entries(camp).map(([name, value]) => [name,
    /^(?:openCamp|closeCamp|equipBag|topUp|selectTab|dragItem)$/.test(name) ? async () => {}
      : name === 'activate' ? async () => 1 : value]));
  const stubs = {'./campaign-headless.cjs': {...require('./campaign-headless.cjs'), helpers: base},
    './survivors-rendered.cjs': stub, './camp-solo.cjs': {helpers: quiet}};
  const own = loadWith(windowFile, stubs);
  // Every other step of a row answers at once, and of the waits only the one under test is real.
  const shot = async () => ({draw, image: {path: ''}});
  const helpers = only => ({...own, enter: async () => draw, shot, after: async () => draw, walk: async () => {},
    readyWarriors: async (state, peer, rally, count) => ({ready: count}), foodInSlot: async () => 1,
    buyWorkers: async () => {}, buildBarracks: async () => ({}), orderWork: async () => ({}), openInventory: async () => {},
    closeInventory: async () => {}, depositMoney: async () => {}, campTab: async () => {}, settled: async () => {},
    takeItem: async () => 1, buyWarriors: async () => [], textFits: () => null, promptState: () => null,
    drawMark: () => 0, drawsSince: () => [], warriorsCounted: () => null,
    passUntil: (state, peer, label, ...rest) => label === only ? own.passUntil(state, peer, label, ...rest) : 0});
  const peer = role => ({role, directory: os.tmpdir()});
  return {game, own, draw, stubs, helpers, state: {root: repository, peers: [peer('solo')], input: {records: []}}};
}

test('PassUntil_StateThatNeverComes_EndsAtItsLimit', async () => {
  const {game, own, state} = stuckGame();
  assert.equal(own.passUntil.length, 5, 'no wait without a limit');
  const wait = (done, more) => own.passUntil(state, state.peers[0], 'the thing', done, 2000, more);
  await assert.rejects(wait(() => false), /CAMPAIGN_TIME the thing after 2000 ms of host time/);
  assert.equal(game.steps, 4);
  await assert.rejects(wait(() => false, {hopeless: () => 'it is gone'}), /CAMPAIGN_HOPELESS the thing: it is gone/);
  assert.equal(game.steps, 4, 'it does not wait for what cannot come');
  const from = game.now;
  assert.equal(await wait(async () => game.now >= from + 1000), 1000);
});

test('SoloRows_WaitThatNeverEnds_FailsWithItsName', async t => {
  const ready = {Id: 'left.wall.1', Order: 'work.1'};
  const loops = {
    'the work begins': ['campaign.solo.rally', {world: {Sites: [ready]}}, 60_000],
    'a member leaves the camp': ['campaign.solo.rally', {}, 60_000],
    'the way home': ['campaign.solo.rally', {}, 120_000],
    'three zombies': ['campaign.solo.victory', {}, 60_000],
  };
  for (const [label, [id, shows, limit]] of Object.entries(loops)) {
    await t.test(label, async () => {
      const {stubs, helpers, state} = stuckGame(shows);
      const {cases} = loadWith(soloFile, {...stubs, './campaign-window.cjs': helpers(label)});
      await assert.rejects(cases[id](state, {}), new RegExp('CAMPAIGN_TIME ' + label + ' after ' + limit + ' ms'));
    });
  }
  const {stubs, helpers, state} = stuckGame({world: {Sites: [{...ready, Order: null}]}});
  const {cases} = loadWith(soloFile, {...stubs, './campaign-window.cjs': helpers('the work begins')});
  await assert.rejects(cases['campaign.solo.rally'](state, {}), /CAMPAIGN_HOPELESS the work begins: the wall is ready/);
});

test('LanRally_WaitThatNeverEnds_FailsWithItsName', async t => {
  const waits = {reason: 'campaign.rally.blocked.ready', Stationed: 9, Needed: 8};
  const run = async (label, offer) => {
    const {stubs, helpers, draw} = stuckGame();
    // The guest sends and the host recalls, so each sees the offer that he answers.
    const shown = {host: {State: 'Out', Price: 0, ...offer}, 'guest-1': {State: 'None', Price: 0}};
    const last = ({role}) => ({...draw, input: {...draw.input, campaign: {Rally: shown[role], Map: {}}}});
    const lanBase = require('./campaign-headless-lan.cjs');
    const peers = [{role: 'host'}, {role: 'guest-1'}];
    const accepted = {runAction: {status: 'Accepted'}};
    const {helpers: rows} = loadWith(lanFile, {...stubs,
      './survivors-rendered.cjs': {...stubs['./survivors-rendered.cjs'], last, focus: async (state, peer) => last(peer)},
      './campaign-solo.cjs': {helpers: {...driver.helpers,
      ...helpers(label), after: async peer => last(peer), takesKey: () => true, SquadReturnsMs: driver.helpers.SquadReturnsMs}},
    './campaign-headless-lan.cjs': {...lanBase, helpers: {...lanBase.helpers, caughtUp: async () => {},
      converge: async () => ({})}},
    './survivors-headless.cjs': {...require('./survivors-headless.cjs'), helpers: {
      ...require('./survivors-headless.cjs').helpers, receipt: async () => accepted}}});
    return rows.oneSquad({root: repository, peers, input: {records: []}, marks: new Map()}, 'id', 0,
      {host: peers[0], guests: [peers[1]], first: {drawFrame: 1}}, {hold() {}, release: () => 0});
  };
  await t.test('the way home', () => assert.rejects(run('the way home', {}), /CAMPAIGN_TIME the way home after 120000/));
  await t.test('the squad gets ready', () => assert.rejects(run('the squad gets ready',
    {Reason: waits.reason, Stationed: 9, Needed: 8}), /CAMPAIGN_TIME the squad gets ready after 120000/));
  await t.test('too few warriors', () => assert.rejects(run('the squad gets ready',
    {Reason: waits.reason, Stationed: 7, Needed: 8}), /CAMPAIGN_HOPELESS the squad gets ready: .* 7 of 8 warriors/));
  const {notCured} = lan.helpers;
  assert.equal(notCured({Reason: waits.reason, Stationed: 8, Needed: 8}), null);
  assert.equal(notCured({Reason: null}), null);
  assert.equal(notCured({Reason: 'camp.money.need', Stationed: 9, Needed: 8}), 'camp.money.need');
});

test('PhysicalLoops_StateThatNeverComes_AreBounded', async t => {
  const own = (row, more) => {
    const {stubs, state} = stuckGame({row});
    const draw = input => ({drawFrame: 1, controls: [], input});
    const stub = {...stubs['./survivors-rendered.cjs'], last: () => draw(row), ...more(draw)};
    return [loadWith(windowFile, {...stubs, './survivors-rendered.cjs': stub}), state, state.peers[0]];
  };
  await t.test('a recruit who is in no later record', async () => {
    const camp = {campWindow: {Open: true, Tab: 'People', AtMainBuilding: true}, survivors: {Views: {}}};
    const recruit = {Id: 'survivor-09', Ordinal: 9, Role: 'unassigned', AtMainBuilding: true, ControllerSlot: null};
    let clicks = 0;
    const [{buyWorkers}, ...rest] = own({...camp, survivors: {Views: {}, World: {People: []}}}, draw => ({
      committed: async (peer, rule) => {
        assert(++clicks < 50, 'STUB the loop never ends');
        const row = {...camp, survivors: {Views: {}, World: {People: [recruit]}}};
        assert(rule(row));
        return draw(row);
      }}));
    await assert.rejects(buyWorkers(...rest, 3), /CAMPAIGN_WORKERS 0 and 3 bought are not 3/);
    assert.equal(clicks, 3);
  });
  await t.test('a menu that Escape does not leave', async () => {
    const row = {runMenu: {Open: true, Page: 'Main', Focused: 'Sound', Muted: true}};
    let keys = 0;
    const [{muteSound}, state, peer] = own(row, () => ({
      tap: async (state, peer, code) => {
        assert(++keys < 50, 'STUB the loop never ends');
        row.runMenu.Page = code === 13 || keys > 1 && row.runMenu.Page === 'Main' ? 'Sound' : 'Main';
      }, after: async () => {}}));
    await assert.rejects(muteSound(state, peer, true), /CAMPAIGN_MENU Escape does not leave/);
    assert.equal(peer.muted, true, 'the next run must turn the sound on');
  });
});

// One clock for the row and all its waits. A wait takes its own time and no more, and every look at the clock takes
// `lookMs`, so the load of the PC does not decide what the row sees.
function ownClock(t, lookMs) {
  let time = 1_000_000;
  const look = () => time += lookMs;
  t.mock.method(performance, 'now', look);
  t.mock.method(Date, 'now', look);
  t.mock.method(process.hrtime, 'bigint', () => BigInt(Math.round(look() * 1_000_000)));
  t.mock.method(globalThis, 'setTimeout', (done, ms) => {
    time += ms;
    return setImmediate(done);
  });
  return () => time;
}

// The same limit for every way in which a row can wait. On the slow clock the limit can pass inside of the last wait,
// and then the row names the error of that wait.
test('LimitedRows_RowThatNeverEnds_FailsByItself', {timeout: 60_000}, async t => {
  const shared = require('../../tools/lan-checks/rendered.cjs');
  const {waitFor} = require('../../tools/lan-checks/network.cjs');
  const never = async peer => { while (true) await shared.until([peer], () => true, 'a loop'); };
  const rows = {
    'a wait with a longer limit': [peer => shared.until([peer], () => false, 'the door', 60_000), /: .*the door$/],
    'a wait of the run': [peer => waitFor([peer], Date.now() + 60_000, () => false, 'the road'), /: .*the road/],
    'a loop of short waits': [never, /: (?:RENDERED_DEADLINE )?a loop$/],
    'a row that swallows its errors': [async peer => {
      for (let count = 0; count < 3; count++) await shared.until([peer], () => false, 'late', 60_000).catch(() => {});
      await shared.until([peer], () => true, 'the next step');
    }, /: late|: the next step/],
  };
  const each = [0.5, 3].flatMap(lookMs => Object.entries(rows).map(([label, row]) => [label, row, lookMs]));
  for (const [label, [body, reason], lookMs] of each) {
    await t.test(label + ', a look at the clock takes ' + lookMs + ' ms', async context => {
      const peer = {role: 'solo', exit: null, error: null};
      const time = ownClock(context, lookMs);
      const limited = window.limitedRows({'campaign.solo.map': ({peers}) => body(peers[0])}, {'campaign.solo.map': 80});
      const from = time();
      await assert.rejects(limited['campaign.solo.map']({peers: [peer]}, {}), error => {
        assert.match(error.message, /^CAMPAIGN_ROW_LIMIT campaign\.solo\.map after 0\.08 s: /);
        assert.match(error.message, reason);
        return true;
      });
      assert(time() - from < 80 + 25 + 10 * lookMs, 'the row ended after ' + (time() - from) + ' ms');
      assert(!('budget' in peer), 'the reset has a time of its own');
    });
  }
  const limited = window.limitedRows({good: async () => 7, bad: async () => { throw new Error('OWN'); }},
    {good: 1000, bad: 1000});
  assert.equal(await limited.good({peers: [{}]}), 7);
  await assert.rejects(limited.bad({peers: [{}]}), /^Error: OWN$/);
});

test('WindowRows_EachRow_HasItsLimit', async t => {
  t.mock.method(performance, 'now', () => 5000);
  const stop = new Error('STUB_STEP');
  for (const [file, name, peers] of [[soloFile, './campaign-window.cjs', ['solo']],
    [lanFile, './campaign-solo.cjs', ['host', 'guest-1']]]) {
    const seen = [];
    const enter = (state, peer) => { seen.push(peer.budget(1e9)); return Promise.reject(stop); };
    const own = file === soloFile ? {...window, enter} : {helpers: {...driver.helpers, enter, drawMark: () => 0}};
    const {cases, helpers} = loadWith(file, {[name]: own});
    for (const [id, invoke] of Object.entries(cases)) {
      const state = {root: repository, directory: os.tmpdir(), port: 9, input: {records: []},
        peers: peers.map(role => ({role}))};
      await assert.rejects(invoke(state, {}), error => error === stop, id);
      const left = seen.pop();
      assert.equal(left, helpers.caseAllowanceMs[id], id);
    }
  }
});

test('RowLoops_HostTimeWithoutALimit_IsNotAllowed', () => {
  for (const file of [soloFile, lanFile, windowFile]) {
    const text = fs.readFileSync(file, 'utf8');
    const loops = text.match(/while \([^\n]*\) *(?:await|\{ *await) [\w.]*pass\([^\n]*/g) ?? [];
    assert.deepEqual(loops, [], path.basename(file));
  }
});

test('EnterRun_SoundLeftOff_IsTurnedOn', async () => {
  const calls = [];
  const real = require('./campaign-headless.cjs');
  const {enter} = loadWith(windowFile, {'./survivors-rendered.cjs': {...rendered, enter: async () => ({drawFrame: 1}),
    after: async () => {}, tap: async (state, peer, code) => {
      calls.push(code);
      const {runMenu} = shown.input;
      if (code === 13 && runMenu.Page === 'Sound') runMenu.Muted = false;
      else if (code === 13) Object.assign(runMenu, {Page: 'Sound', Focused: 'Mute'});
      else if (runMenu.Page === 'Sound') Object.assign(runMenu, {Page: 'Main'});
      else runMenu.Open = !runMenu.Open;
    }, last: () => shown},
  './campaign-headless.cjs': {...real, helpers: {...real.helpers, freshAudit: async () => ({}), auditRows: () => []}}});
  const shown = {drawFrame: 1, focused: true, controls: [], input: {ready: true, survivors: {},
    runMenu: {Open: false, Page: 'Main', Focused: 'Sound', Muted: true}}};
  const peer = {role: 'solo', muted: true};
  await enter({peers: [peer]}, peer, 'camp');
  assert.deepEqual([shown.input.runMenu.Muted, shown.input.runMenu.Open, peer.muted], [false, false, false]);
  const {length} = calls;
  await enter({peers: [peer]}, peer, 'camp');
  assert.equal(calls.length, length, 'a run with its sound gets no key');
});

const inputScript = () => fs.readFileSync(path.join(repository, 'src/godot-game/tools/lan-checks/windows-input.ps1'),
  'utf8').replace(/\r\n/g, '\n');

// The real function of the driver with a desktop that only writes down what it gets.
test('DropHeld_FailedRelease_FreesOnlyWhatIsHeld', {skip: process.platform !== 'win32'}, () => {
  const script = inputScript();
  const from = script.indexOf('function Drop-Held(');
  const source = script.slice(from, script.indexOf('\n}\n', from) + 3);
  const ask = (request, held) => '[LanDesktop]::Sent=@(); ' + held + '; Drop-Held (\'' + JSON.stringify(request)
    + '\' | ConvertFrom-Json); "$([LanDesktop]::Sent -join \',\') $mouseHeld $rightHeld $($held.Count)"';
  const down = '$mouseHeld=$true; $rightHeld=$true; $held=@{\'7/physical-SendInput/69\'=1}';
  const none = '$mouseHeld=$false; $rightHeld=$false; $held=@{}';
  const pointer = {pid: 7, action: 'pointer', method: 'physical-SendInput', x: 1, y: 1, pressed: false};
  const key = {pid: 7, action: 'key', method: 'physical-SendInput', key: 69, pressed: false};
  const cases = [
    [{...pointer, button: 'left'}, down, 'left up False True 1'],
    [{...pointer, button: 'right'}, down, 'right up True False 1'],
    [key, down, '69 up True True 0'],
    [{...key, key: 70}, down, ' True True 1'],
    [{...pointer, button: 'left', pressed: true}, down, ' True True 1'],
    [{...pointer, pressed: undefined}, down, ' True True 1'],
    [{pid: 7, action: 'probe'}, down, ' True True 1'],
    [{...pointer, button: 'left'}, none, ' False False 0'],
    [key, none, ' False False 0'],
  ];
  const program = ['class LanDesktop { static [string[]]$Sent=@()',
    'static [void] MouseButton([bool]$down) { [LanDesktop]::MouseButton($down,$false) }',
    'static [void] MouseButton([bool]$down,[bool]$right) { [LanDesktop]::Sent+=$(if ($right) {"right"} else {"left"})'
      + '+$(if ($down) {" down"} else {" up"}) }',
    'static [void] Key([int]$code,[bool]$down) { [LanDesktop]::Sent+="$code"+$(if ($down) {" down"} else {" up"}) } }',
    source, ...cases.map(([request, held]) => ask(request, held))].join('\n');
  const {stdout, stderr, status} = spawnSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-EncodedCommand',
    Buffer.from(program, 'utf16le').toString('base64')], {encoding: 'utf8', windowsHide: true});
  assert.equal(status, 0, stderr);
  assert.deepEqual(stdout.split(/\r?\n/).slice(0, -1), cases.map(([, , expected]) => expected));
});

// The checks of the window come first, so the release stands where every failed request ends.
test('InputDriver_EachFailedRequest_DropsWhatIsHeld', () => {
  const script = inputScript();
  const failed = script.slice(script.lastIndexOf('} catch {\n            $reason='));
  assert.match(failed, /^\} catch \{\s*\$reason=\$_\.Exception\.Message\s*if \(\$null -ne \$known\) \{ try \{ Drop-Held \$known \}/);
  const known = script.indexOf('$known=$request');
  assert(known > script.indexOf("throw 'DRIVER_REQUEST_IDENTITY'"), 'only a request of the own runner');
  assert(known < script.indexOf('$window=Get-OwnedWindow $subjectId'), 'also when the window is gone');
});

// ---------------------------------------------------------------------------------------------------------------
// Judges of one step, each with the samples that it must refuse.

test('PlaceUnderCard_NoFreeCellUnderTheCard_IsNone', async t => {
  const Arrows = 39, Bag = 47;
  const place = change => window.placeUnderCard(changed('cardBag', change), Arrows);
  const good = window.placeUnderCard(recorded.cardBag, Arrows);
  assert.equal(good.cell, 'storage 47 at 1,1');
  const card = window.extent(window.found(recorded.cardBag, paths.card));
  assert(good.point.x > card.left && good.point.x < card.right && good.point.y > card.top && good.point.y < card.bottom);
  const board = at => at('InventoryWorkspace/InventoryPanels/CarriedStorage/Rows/Storages/Storage_' + Bag + '/ItemCells');
  const none = {
    'no card': draw => { draw.controls = draw.controls.filter(({path: name}) => name !== paths.card); },
    'the card beside the storage': (draw, at) => move(at(paths.card), 0, 200),
    'a storage that is not drawn': (draw, at) => { board(at).drawn = null; },
    'a full storage': draw => { draw.input.survivors.Views['own.3'].Rows.push({Id: 900, Location: {Kind: 'container',
      GridId: Bag, X: 0, Y: 0, Width: 4, Height: 4}}); },
    'an item that is too high': draw => {
      draw.input.survivors.Views.own.Rows.find(({Id}) => Id === Arrows).FootprintHeight = 5; },
  };
  for (const [label, change] of Object.entries(none)) {
    await t.test(label, () => assert.equal(place(change), null));
  }
  assert.equal(window.placeUnderCard(recorded.cardBag, 9999), null, 'an item that nobody carries');
  assert.equal(window.cellOf(recorded.cardBag.input, Arrows), 'slot right-hand');
  assert.equal(window.cellOf(recorded.cardBag.input, 29), 'storage 47 at 0,0');
  assert.equal(window.cellOf(recorded.cardBag.input, 9999), 'nowhere');
});

test('DropKept_DragThatProvesNothing_IsAViolation', () => {
  const good = {cell: 'storage 47 at 1,1', before: 'slot right-hand', under: 'slot right-hand',
    later: 'storage 47 at 1,1'};
  const judge = change => window.dropKept({...good, ...change});
  assert.equal(judge({}), null);
  assert.match(judge({cell: undefined}), /cell/, 'no place under the card');
  assert.match(judge({under: good.cell}), /went to storage 47 at 1,1 under the card/);
  assert.match(judge({later: good.before}), /without the card the item is in slot right-hand/);
  assert.match(judge({before: good.cell, under: good.cell}), /at the place already/);
});

test('KeyIgnored_SquadOrMoneyAfterTheKey_IsAViolation', () => {
  const before = {State: 'None', Order: 'none', Money: 500, Request: 71};
  const judge = change => window.keyIgnored({before, after: {...before, ...change}});
  assert.equal(judge({}), null);
  assert.match(judge({State: 'Out'}), /State went from None to Out/);
  assert.match(judge({Order: 'assault.left.1'}), /Order went from none/);
  assert.match(judge({Money: 475}), /Money went from 500 to 475/);
  assert.match(judge({Request: 72}), /Request went from 71 to 72/, 'a request that the host refused');
  assert.match(judge({Money: undefined}), /Money/);
  const out = {...before, State: 'Out'};
  assert.match(window.keyIgnored({before: out, after: out}), /before the key/);
  // Which requests of the record count: a single thing nearby is chosen by the same key.
  const requests = runActions => window.rallyFacts({runActions, survivors: {Brief: {Elapsed: 1000}, World: {Rallies: [{Id: 'left.rally',
    State: 'None', Order: null}]}, Views: {}}}, 'left.rally').Request;
  assert.equal(requests([]), 0);
  assert.equal(requests([{sequence: 71, kind: 'camp-assault'}, {sequence: 72, kind: 'select'}]), 71);
  for (const kind of ['camp-assault', 'camp-recall']) {
    assert.equal(requests([{sequence: 71, kind: 'camp-assault'}, {sequence: 72, kind}]), 72, kind);
  }
});

test('ClipSeen_FewPicturesOrAGap_IsAViolation', () => {
  const every = step => Array.from({length: Math.floor(window.DestructionMs / step)},
    (value, index) => (index + 1) * step);
  const judge = times => window.clipSeen({times});
  assert.equal(judge(every(200)), null);
  assert.equal(judge(every(350)), null, 'a slow PC');
  assert.match(judge([]), /only 0 pictures/);
  assert.match(judge(every(200).slice(0, 19)), /only 19 pictures/);
  assert.match(judge(every(200).filter(time => time < 3000 || time > 4200)), /no picture from 2800 to 4400/);
  assert.match(judge(every(200).filter(time => time > 1200)), /no picture from 0 to 1400/);
  assert.match(judge(every(200).filter(time => time < 6000)), /no picture from 5800 to 7571/);
});

test('WordGone_OldWordOrLongWay_IsAViolation', () => {
  const judge = (backAt, shows = false) => window.wordGone({toldAt: 1000, backAt, shows});
  assert.equal(judge(5000), null);
  assert.match(judge(5000, true), /old word shows again after 4000 ms/);
  assert.match(judge(7000), /the way took 6000 ms/, 'after that time the word is gone anyway');
  assert.match(judge(1000), /the way took 0 ms/);
});

test('Supplied_TenthArcher_IsAMeleeWarrior', () => {
  const role = index => index < 3 ? 'melee-warrior' : 'warrior-archer';
  const warriors = Array.from({length: 6}, (value, index) => ({SurvivorId: 's' + index,
    Side: index % 2 ? 'Right' : 'Left'}));
  const view = {world: {People: warriors.map(({SurvivorId}, index) => ({Id: SurvivorId, Role: role(index)}))}};
  const roles = window.supplied(view, warriors, 24);
  assert.equal(roles.length, 18);
  assert.equal(roles.filter(name => name === 'warrior-archer').length, window.SiegeArchers - 3);
  const [ammunition, stacks] = [60, 18];
  const [jobs, start] = ['jobs', 'run'].map(name => fs.readFileSync(path.join(gameRoot, 'content/config',
    name + '.json'), 'utf8'));
  assert.match(jobs, new RegExp('"archerArrowReserve": ' + ammunition));
  assert.match(start, /"item": "IT-02", "quantity": 240, "stackQuantity": 30, "stacks": 8/);
  assert.match(fs.readFileSync(path.join(gameRoot, '../core/combat/CampCombatFixture.cs'), 'utf8'), /SiegeStock = 10;/);
  assert.equal(window.SiegeArchers, stacks * 30 / ammunition, 'the arrows of the siege start');
});

// ---------------------------------------------------------------------------------------------------------------
// Copies of numbers and texts of the view, and the calls of the judges.

test('PromptAndEffectNumbers_Judge_AreThoseOfTheView', () => {
  const number = (file, name) => Number(sourceFile(file).match(new RegExp('const \\w+ ' + name + ' = ([\\d_]+);'))[1]
    .replaceAll('_', ''));
  assert.deepEqual([window.SplashMs, window.BurstMs, window.RefusalMs, window.DestructionMs],
    [number('EffectLedger.cs', 'SplashMilliseconds'), number('EffectLedger.cs', 'BurstMilliseconds'),
      number('RallyPrompt.cs', 'RefusalMilliseconds'), number('PortalStage.cs', 'DestructionMilliseconds')]);
});

test('OffersOf_EachState_HasTheWordsOfTheView', () => {
  const text = sourceFile('RallyText.cs').replace(/\s+/g, ' ');
  for (const part of [
    'RallyReach.SendKind => copy.Text(id: "campaign.rally.sending")',
    'RallyReach.RecallKind => copy.Text(id: "campaign.rally.recalling")',
    'RallyOfferView.Out => copy.Text(id: keyed ? "campaign.rally.recall" : "campaign.rally.recall-wait")',
    'RallyOfferView.Returning when offer.Row.OnTheWay == 0 => copy.Text(id: "campaign.rally.blocked.returning")',
    'RallyOfferView.Returning => copy.Format(id: "campaign.rally.returning"',
    '_ => copy.Format(id: keyed ? "campaign.rally.send" : "campaign.rally.send-blocked"',
    'keyed: usable && !several',
  ]) assert(text.includes(part), part);
  const judge = draw => window.promptState(draw, draw.input.campaign.Rally);
  const draws = [recorded.lanOffer, recorded.lanRecall, recorded.lanReturning];
  assert.deepEqual(draws.map(judge), [null, null, null]);
  assert.deepEqual(draws.map(window.takesKey), [true, true, false]);
  const nobody = words => changed('lanReturning', (draw, at) => {
    draw.input.campaign.Rally.OnTheWay = 0;
    if (words) at(paths.rallyOffer).text = rendered.copy(words);
  });
  assert.equal(judge(nobody('campaign.rally.blocked.returning')), null, 'the order waits, and nobody is on his way');
  assert.match(judge(nobody()), /does not fit the state Returning/);
  for (const line of [paths.rallyPortal, paths.rallySquad]) {
    const planned = changed('lanReturning', draw => {
      draw.controls.push({...recorded.lanOffer.controls.find(entry => entry.path === line)});
    });
    assert.match(judge(planned), /says ".+" and not "null"/, 'nothing is planned while a squad comes back');
  }
  assert.match(judge(changed('lanRecall', draw => { draw.input.campaign.Rally.State = 'None'; })), /does not fit|says/);
});

// Each picture of the prompt goes through `promptFits`, so it must accept a real draw of every state.
test('PromptFits_EachState_WantsTheLinesThatShow', () => {
  const judge = draw => window.promptFits(draw, draw.input.campaign.Rally);
  const names = draw => window.promptNames(draw, draw.input.campaign.Rally);
  const {rallyName, rallyPortal, rallyCounts, rallySquad, rallyOffer} = paths;
  assert.deepEqual([recorded.lanOffer, recorded.lanRecall, recorded.lanReturning].map(judge), [null, null, null]);
  assert.deepEqual([recorded.lanOffer, recorded.lanRecall].map(names),
    Array(2).fill([rallyName, rallyPortal, rallyCounts, rallySquad, rallyOffer]));
  assert.deepEqual(names(recorded.lanReturning), [rallyName, rallyCounts, rallyOffer]);
  for (const name of names(recorded.lanReturning)) {
    assert.match(judge(changed('lanReturning', (draw, at) => { move(at(name), 2000, 0); })), new RegExp(name), name);
  }
  const blocked = {...recorded.lanOffer.input.campaign.Rally, Reason: 'campaign.rally.blocked.none'};
  assert.deepEqual(window.promptNames(recorded.lanOffer, blocked).slice(-2), [paths.rallyReason, rallyOffer]);
});

test('FlashOver_PictureInsideTheFlash_IsAViolation', () => {
  const draw = recorded.portalBadly, id = 'right.portal.1';
  const now = draw.input.survivors.Brief.Elapsed;
  const judge = age => window.flashOver(draw, id, now - age);
  assert.deepEqual([600, 1200, 1900].map(judge), [null, null, null]);
  // The first draws after a hit, 17 to 50 ms later, still show a bright portal; so does every draw up to 150 ms.
  for (const age of [0, 17, 50, window.FlashMs, 599]) assert.match(judge(age), new RegExp(' ' + age + ' ms after the hit'));
  assert.match(judge(2000), /2000 ms after the hit/, 'the defenders are there');
  assert.match(window.flashOver(draw, id, undefined), /NaN ms/, 'no draw shows the hit');
});

test('WarriorsCounted_WarriorInNoNumber_IsAViolation', () => {
  // One draw as the judge reads it: the numbers of both sides are [stationed, out, on the way].
  const drawOf = (State, left, right, warriors, shown = left) => {
    const rally = (Id, state, [Stationed, Out, OnTheWay]) => ({Id, State: state, Stationed, Out, OnTheWay});
    const People = Array.from({length: warriors}, (_, index) => ({Id: 'survivor-' + index,
      Role: index % 2 ? 'warrior-archer' : 'melee-warrior'}));
    return window.rallyCounts({input: {campaign: {Rally: rally('left.rally', State, shown)}, survivors: {Brief: {Elapsed: 1},
      World: {Rallies: [rally('left.rally', State, left), rally('right.rally', 'None', right)],
        People: [...People, {Id: 'worker', Role: 'unassigned'}]}}}});
  };
  const judge = (...draws) => window.warriorsCounted(draws);
  const home = [8, 0, 0];
  const offer = drawOf('None', [9, 0, 0], home, 17), out = drawOf('Out', [1, 8, 0], home, 17);
  const returning = drawOf('Returning', [7, 0, 2], home, 17);
  assert.equal(judge(offer, offer, out, returning, offer), null);
  // Every 20 seconds free warriors go to the emptier side, also while the squad is out.
  assert.equal(judge(offer, out, drawOf('Out', [4, 8, 0], [5, 0, 0], 17), drawOf('Returning', [4, 0, 8], [5, 0, 0], 17),
    drawOf('None', [12, 0, 0], [5, 0, 0], 17)), null);
  // A death and a recruit change the number of the living, and the counts must follow in the same draw.
  assert.equal(judge(offer, drawOf('Out', [1, 7, 0], home, 16), drawOf('Returning', [1, 0, 7], [9, 0, 0], 17)), null);
  assert.match(judge(offer, out, drawOf('Returning', [1, 0, 7], home, 17)),
    /17 warriors live, and the state Returning says 1 stationed, 0 out, 7 on the way, with 8 on the other side/);
  assert.match(judge(offer, drawOf('Out', [1, 8, 0], home, 16), returning), /16 warriors live/, 'a dead one still counts');
  // The record of 26 December: six of eight warriors were home and stood in no number.
  assert.match(judge(offer, out, drawOf('Returning', [1, 0, 2], home, 17)), /1 stationed, 0 out, 2 on the way/);
  assert.match(judge(offer, drawOf('Out', [9, 8, 0], home, 17), returning), /the state Out says 9 stationed, 8 out/);
  assert.match(judge(offer, drawOf('Returning', [7, 0, undefined], home, 17)), /undefined on the way/);
  assert.match(judge(offer, drawOf('Returning', [7, 0, 2], home, 17, [6, 0, 2])), /the prompt says Stationed 6 and the world 7/);
  assert.match(judge(offer, {...returning, Warriors: undefined}), /undefined warriors live/);
  assert.match(judge(offer, {...returning, Rallies: undefined}), /the world has no left\.rally/);
  assert.match(judge(offer, out), /no draw shows a return/);
  assert.match(judge(out, returning), /not the offer before/);
  assert.match(judge(), /not the offer before/);
  assert.equal(window.rallyCounts({input: {campaign: {Rally: null}}}), undefined, 'away from a rally nothing is shown');
});

// ---------------------------------------------------------------------------------------------------------------
// The left portal: the flash of a hit and the beam. The pictures are painted at the measured places of a real one.

const LeftPortal = 'left.portal.1';
const portalDraw = (now, DestroyedAt = null) => ({drawFrame: 1, width: 1280, height: 720, cameraX: -93 * 16, controls: [],
  input: {campaign: {Portal: [{Id: LeftPortal, Stage: DestroyedAt === null ? 'Intact' : 'Destroying', Debris: 0, Rocks: 0}]},
    campArt: [LeftPortal + ':active'], runAction: null,
    survivors: {Brief: {Elapsed: now}, World: {Elapsed: now, OriginX: 0, Actors: [], Portals: [{Id: LeftPortal, X: -100_000,
      Health: DestroyedAt === null ? 2500 : 0, Maximum: 2500, DestroyedAt}]}}}});

test('FlashSeen_DarkLateOrOtherPortal_IsAViolation', () => {
  const rocks = new Map(window.artOf('rocks').dots.map(([x, y, colour]) => [x + ' ' + y, colour]));
  const painted = (light, middle = 360) => ({width: 1280, at: (x, y) => {
    const colour = rocks.get(Math.floor((x - middle) / 5 + 24) + ' ' + Math.floor((y - 624) / 5 + 70));
    return (colour ?? [40, 60, 90]).slice(0, 3).map(value => Math.min(255, Math.round(value * (colour ? light : 1))));
  }});
  assert.equal(window.screenXOf(portalDraw(0), -100_000), 360);
  const calm = {draw: portalDraw(5000), picture: painted(1)};
  const judge = (light, age, middle) => window.flashSeen(calm, {draw: portalDraw(6000 + age), picture: painted(light,
    middle)}, LeftPortal, 6000);
  assert.equal(judge(1 + 0.6 * (1 - 40 / 150), 40), null);
  assert.equal(judge(1 + 0.6 * (1 - 110 / 150), 110), null);
  assert.match(judge(1, 40), /1\.00 times as bright and not 1\.44/, 'no flash');
  assert.match(judge(1.1, 40), /1\.10 times as bright/, 'a weak flash');
  assert.match(judge(0.8, 40), /0\.80 times as bright/);
  assert.match(judge(1.6, 111), /111 ms after the hit/);
  assert.match(judge(1.6, -20), /-20 ms after the hit/);
  assert.match(window.flashSeen({draw: portalDraw(5000), picture: {width: 1280, at: () => [0, 0, 0]}}, {draw:
    portalDraw(6040), picture: painted(1.4)}, LeftPortal, 6000), /only 0 pixels/);
  const flash = sourceFile('PortalFlash.cs');
  assert.match(flash, new RegExp('FlashMilliseconds = ' + window.FlashMs + ';'));
  assert.match(flash, /PauseMilliseconds = 500;/);
  assert.match(sourceFile('PortalView.cs'), /GlowAlpha = 0\.6f;/);
  assert.match(sourceFile('PortalStage.cs'), /\("portal-front", -24, -68, 5\)/);
  assert.match(sourceFile('WorldCamera.cs'), /GroundScreenPixels = 624;/);
});

test('BeamRight_NoBeamOrOtherSide_IsAViolation', () => {
  const [beam, ground] = [[138, 15, 92], [90, 80, 70]];
  const side = (left, right) => ({width: 1280, at: (x, y) => (x < 360 ? left : right) && y > 484 && y < 614 ? beam : ground});
  const [lit, other, none] = [side(false, true), side(true, false), side(false, false)];
  const at = (age, picture) => ({draw: portalDraw(9000 + age, 9000), picture});
  const judge = (beams, ruin = at(7600, none)) => window.beamRight(beams, ruin, LeftPortal);
  assert.equal(judge([at(1300, lit), at(2900, lit)]), null);
  assert.match(judge([]), /no picture/);
  assert.match(judge([at(1300, other)]), /goes to the left/);
  assert.match(judge([at(1300, side(true, true))]), /goes to the left/);
  assert.match(judge([at(1300, lit), at(2900, none)]), /no beam to the right of left\.portal\.1 after 2900/);
  assert.match(judge([at(1000, lit)]), /1000 ms after the destruction/);
  assert.match(judge([at(3200, lit)]), /3200 ms after the destruction/);
  assert.match(judge([at(1300, lit)], at(7600, lit)), /still there/);
  // The clip is as wide as the view between these two times, and only then.
  const pack = JSON.parse(fs.readFileSync(path.join(gameRoot, 'content/packs/effects-portals.json'), 'utf8'));
  const {keys} = pack.portalClips.find(({name}) => name === 'portal_permanent_destroy').layers[0];
  const wide = keys.map(({time, sprite}, index) => ({from: time * 1000, until: keys[index + 1]?.time * 1000,
    width: pack.parts.find(({key}) => key === sprite).atlasRect[2]})).filter(({from, width}) => from < 3500 && width > 500);
  assert.deepEqual([wide[0].from, wide.at(-1).until].map(Math.round), [window.BeamFromMs, window.BeamUntilMs]);
});

// A game at the left portal. `lateMs` is how old the first pictures are.
test('LeftPortal_LateFlash_TriesAgain', async t => {
  const visit = async lateMs => {
    const world = {now: 1000, health: 2500, destroyedAt: null, x: 0, sequence: 0, hits: [], draws: []};
    const draw = () => {
      const row = portalDraw(world.now, world.destroyedAt);
      Object.assign(row.input.survivors.World.Portals[0], {Health: world.health});
      row.input.runAction = {kind: 'fixture-portal-attack', sequence: world.sequence};
      return {...row, drawFrame: world.now};
    };
    const hit = damage => {
      world.now += 16;
      world.health -= damage;
      world.sequence++;
      world.hits.push(world.now);
      if (world.health === 0) world.destroyedAt = world.now;
      world.draws.push(draw());
    };
    const labels = [];
    const own = {...window, drawMark: () => world.draws.length, walk: async () => {}, picturePixels: () => null,
      drawsSince: (peer, mark, reduce) => world.draws.slice(mark).map(reduce).filter(row => row !== undefined),
      after: async (peer, rule) => {
        for (let count = 0; count < 2000; count++, world.now += 16) if (rule(draw().input, draw())) return draw();
        throw new Error('STUB nothing comes');
      }, stageLook: () => null, flashSeen: () => null, beamRight: () => null, shot: async (state, peer, label) => {
        labels.push(label.replace('campaign-rally-portal-', ''));
        world.now += label.endsWith('flash') ? lateMs[world.hits.length - 1] : 30;
        const row = draw();
        row.input.campaign.Portal[0].Stage = 'Intact';
        return {draw: row};
      }};
    const headless = require('./survivors-headless.cjs'), real = require('./campaign-headless.cjs');
    const {helpers: {leftPortal}} = loadWith(soloFile, {'./campaign-window.cjs': own,
      './survivors-rendered.cjs': {...rendered, last: draw},
      './survivors-headless.cjs': {...headless, helpers: {...headless.helpers, inject: async (state, peer, {Damage}) =>
        hit(Damage)}},
      './campaign-headless.cjs': {...real, helpers: {...real.helpers, reading: Object.assign(() => real.helpers.reading
        .of(draw().input), {of: real.helpers.reading.of}), portalHit: async (state, peer, target, damage) => hit(damage)}}});
    return {...await leftPortal({}, {role: 'solo'}), labels, world};
  };
  await t.test('the first picture is early enough', async () => {
    const {hits, labels, world} = await visit([40]);
    assert.deepEqual([hits.length, labels], [1, ['intact', 'flash', 'beam', 'beam-late', 'ruin']]);
    assert.equal(world.health, 0);
  });
  await t.test('a late one gets another hit after the rest', async () => {
    const {hits, world} = await visit([200, 60]);
    assert.deepEqual(hits.map(({age}) => age > window.FlashSeenMs), [true, false]);
    assert(world.hits[1] - world.hits[0] >= 600);
  });
  await t.test('three late ones fail', () => assert.rejects(visit([200, 200, 200]), /CAMPAIGN_FLASH no picture/));
});

// ---------------------------------------------------------------------------------------------------------------
// The controls page and the aim cross.

// The controls page as the game lays it out: rows of 50 px in a scroll area of `height` px from y 180 on, moved up by
// `scroll` px. A game without a window has no such draw, so this one is written from RunMenuControlsPane.
function controlsDraw(scroll = 0, height = 400, input = {}) {
  const area = {left: 316, top: 180, right: 964, bottom: 180 + height};
  const control = (name, x, y, width, tall, text) => {
    const box = {left: x - width / 2, right: x + width / 2, top: Math.max(area.top, y - tall / 2),
      bottom: Math.min(area.bottom, y + tall / 2)};
    return {path: name, x, y, width, height: tall, z: 60, layer: 40, visible: true, disabled: false, clipped: false, text,
      drawn: box.top < box.bottom ? box : null};
  };
  const controls = window.controlNames.flatMap((action, index) => {
    const row = paths.controlRows + '/' + action + 'Row/Row/', y = area.top + 25 + 50 * index - scroll;
    return [control(row + 'Name', 450, y, 270, 40, window.controlWords[action]),
      control(row + action + 'Primary', 690, y, 170, 40, action === 'Map' ? 'M' : 'Key ' + index),
      control(row + action + 'Secondary', 874, y, 170, 40, '—')];
  });
  const button = (name, y) => ({...controls[1], path: name, y, drawn: undefined, height: 48});
  const buttons = [button(paths.controlReset, 620), button(paths.controlBack, 680)];
  for (const entry of buttons) delete entry.drawn;
  return {drawFrame: 1, width: 1280, height: 720, controls: [...controls, ...buttons], input: {runMenu: {Open: true,
    Page: 'Controls', Listening: false, Bindings: Object.fromEntries(window.controlNames.map((action, index) =>
      [action, [65 + index, null]])), ...input}}};
}

test('ControlsShown_MissingCutOrEmptyRow_IsAViolation', async t => {
  const enumeration = sourceFile('ControlAction.cs').match(/enum ControlAction\s*\{([^}]*)\}/)[1];
  assert.deepEqual(window.controlNames, [...enumeration.matchAll(/^\s*(\w+),/gm)].map(match => match[1]));
  // The row of an action has its name in small letters, with a dash before each further capital.
  const texts = new Map(JSON.parse(fs.readFileSync(path.join(__dirname, '../../game/content/text/en.json'), 'utf8'))
    .rows.map(({id, text}) => [id, text]));
  assert(sourceFile('ControlCopy.cs').includes('_copy.Text(id: "controls.action." + '), 'the key of an action');
  for (const [action, words] of Object.entries(window.controlWords)) {
    assert.equal(texts.get('controls.action.' + action.replace(/(?<!^)[A-Z]/g, '-$&').toLowerCase()), words, action);
  }
  const pane = sourceFile('RunMenuControlsPane.cs');
  for (const part of ['Name = action + "Row"', 'Name = "Row"', 'Name = "Name"', 'Name = spot.Name']) {
    assert(pane.includes(part), part);
  }
  assert.match(sourceFile('ControlsPageSpot.cs'), /action\.ToString\(\) \+ Field : Entry\.ToString\(\)/);
  const whole = scroll => window.wholeControlRows(controlsDraw(scroll)).map(({action}) => action);
  assert.deepEqual([whole(0).at(-1), whole(0).length, whole(20)[0]], ['Shove', 8, 'MoveRight'],
    'a cut row does not count');
  // Nineteen rows of 50 px in a view of 400 px: three pictures show every row whole.
  const judge = (change = () => {}, draws = [controlsDraw(0), controlsDraw(400), controlsDraw(550)]) => {
    for (const draw of draws) {
      change((action, part) => draw.controls.find(entry => entry.path === paths.controlRows + '/' + action + 'Row/Row/'
        + part), draw);
    }
    return window.controlsShown(draws);
  };
  assert.equal(judge(), null);
  assert.match(judge(() => {}, [controlsDraw(0)]), /no picture has the whole row of CancelShot/);
  assert.match(judge(() => {}, [controlsDraw(0), controlsDraw(400), controlsDraw(530)]), /whole row of Map/,
    'the last row is cut');
  assert.match(judge(() => {}, []), /no draw/);
  const bad = {
    'no row of the map': [(at, draw) => { draw.controls = draw.controls.filter(({path: name}) => !name.includes('/MapRow/')); },
      /whole row of Map/],
    'the wrong words': [at => { at('Map', 'Name').text = 'Food'; }, /row of Map says "Food"/],
    'cut words': [at => { at('Rotate', 'Name').clipped = true; }, /row of Rotate says/],
    'an empty field': [at => { at('Map', 'MapPrimary').text = '—'; }, /Map shows no button/],
    'a field without text': [at => { at('Jump', 'JumpPrimary').text = ''; }, /Jump shows no button/],
    'no button in the record': [(at, draw) => { draw.input.runMenu.Bindings.Map[0] = null; }, /Map has no button/],
    'a waiting field': [(at, draw) => { draw.input.runMenu.Listening = true; }, /not a resting Controls/],
    'another page': [(at, draw) => { draw.input.runMenu.Page = 'Main'; }, /shows Main/],
    'no way back': [(at, draw) => { draw.controls.pop(); }, /ControlsPage\/Back does not show/],
  };
  for (const [name, [change, expected]] of Object.entries(bad)) {
    await t.test(name, () => assert.match(judge(change) ?? 'accepted', expected));
  }
});

// The page of a game: Down moves the focus, and the scroll area follows it by the shortest way.
test('ControlsPages_Scroll_ShowsEveryRow', async t => {
  const visit = async height => {
    let [scroll, focus, page] = [0, 0, 'Main'];
    const names = window.controlNames, labels = [];
    const draw = () => controlsDraw(scroll, height, {Page: page, Focused: page === 'Main' ? 'Controls' : 'Binding',
      BindingAction: page === 'Main' ? null : names[focus]});
    const stub = {...rendered, last: draw, pointer: async () => {}, after: async (peer, rule, label) => {
      assert(rule(draw()), label);
      return draw();
    }, tap: async (state, peer, code) => {
      if (code === 13) page = 'Controls';
      else if (code === 40) focus++;
      else page = 'Main';
      scroll = Math.min(Math.max(scroll, 50 * (focus + 1) - height), 50 * focus);
    }};
    const helpers = {...loadWith(windowFile, {'./survivors-rendered.cjs': stub}), shot: async (state, peer, label, rule) => {
      assert(rule(draw().input, draw()), label);
      labels.push(label);
      return {draw: draw()};
    }};
    const {helpers: {controlsPages}} = loadWith(soloFile, {'./survivors-rendered.cjs': stub,
      './campaign-window.cjs': helpers});
    await controlsPages({}, {role: 'solo'});
    assert.equal(page, 'Main', 'the menu is where it was');
    return labels.map(label => label.replace('campaign-victory-controls-', ''));
  };
  await t.test('eight rows fit', async () => assert.deepEqual(await visit(400), ['1', '2', '3']));
  await t.test('four and a half rows fit', async () => assert.deepEqual(await visit(225), ['1', '2', '3', '4', '5']));
  await t.test('a page that needs too many pictures fails', () => assert.rejects(visit(150), /Controls shows no/));
});

test('CrossBesideCard_NoCrossOrCrossOnTheCard_IsAViolation', () => {
  const [cream, dark, point] = [[242, 237, 217], [40, 44, 60], {x: 300.4, y: 412}];
  // The lines of a recorded picture: with the pointer at (1200, 33) they met at (1199, 32).
  const reach = step => step >= -2 && step <= 4;
  const lines = (x, y) => (column, row) => row === y && reach(column - x) || column === x && reach(row - y);
  const cross = (x, y) => ({at: (column, row) => lines(x, y)(column, row) ? cream : dark});
  const none = {at: () => dark};
  const judge = (over, beside) => window.crossBesideCard({picture: over, point}, {picture: beside, point});
  assert.equal(judge(none, cross(299, 411)), null);
  assert.equal(judge(none, cross(300, 412)), null, 'the cross of a rounded pointer');
  assert.match(judge(none, none), /no aim cross beside/);
  assert.match(judge(none, cross(320, 412)), /no aim cross beside/, 'a cross at another place');
  assert.match(judge(none, {at: () => cream}), /no aim cross beside/, 'a bright wall is no cross');
  assert.match(judge(cross(300, 412), cross(300, 412)), /drawn on the card/);
  const stroke = sourceFile('FoundationCrosshair.cs');
  assert.match(stroke, /from: new Vector2\(x: -3, y: 0\), to: new Vector2\(x: 4, y: 0\)/);
  assert.match(stroke, /from: new Vector2\(x: 0, y: -3\), to: new Vector2\(x: 0, y: 4\)/);
});

// A judge that no row calls proves nothing. The numbers are the calls in each file (and one is the definition of
// `requireMarkers` and `requireMaps`), so a removed call fails here.
test('RowFiles_EachJudge_IsCalled', async t => {
  const Call = /requireRule\('(\w+)|\b(requireMarkers|requireMaps)\(state|\bwindow\.(crowdTimes)\(/g;
  const wanted = {
    [soloFile]: {requireMarkers: 4, markersOf: 1, clickedOnly: 2, skyOf: 1, crowdTimes: 1, nightSound: 1, clipSeen: 1,
      quietDestruction: 1, keyIgnored: 1, dropKept: 1, defeatTakesInput: 1, noticeBox: 1, crossBesideCard: 1,
      controlsShown: 1, flashSeen: 1, beamRight: 1, warriorsCounted: 1},
    [lanFile]: {tokensSpread: 1, requireMaps: 4, requireMarkers: 1, mapKept: 1, crowdTimes: 1, nightSound: 1,
      refusedInPrompt: 1, refusedInSlot: 1, wordGone: 1, spectatorFocus: 1, warriorsCounted: 1},
  };
  for (const [file, expected] of Object.entries(wanted)) {
    await t.test(path.basename(file), () => {
      const count = {};
      for (const [, ...names] of fs.readFileSync(file, 'utf8').matchAll(Call)) {
        const name = names.find(Boolean);
        count[name] = (count[name] ?? 0) + 1;
      }
      assert.deepEqual(count, expected);
    });
  }
});

test('LanFinish_HiddenFactOrGuestAudit_FailsTheRow', async () => {
  const shared = require('./campaign-headless-lan.cjs');
  const real = require('./campaign-headless.cjs');
  const run = async change => {
    const asked = [];
    const {helpers: {finish}} = loadWith(lanFile, {
      './campaign-headless.cjs': {...real, helpers: {...real.helpers, freshAudit: async () => ({Secret: 'A7'}),
        auditRows: () => [], allSteps: () => ['step']}},
      './campaign-headless-lan.cjs': {...shared, helpers: {...shared.helpers, hiddenNames: () => ['name'],
        hiddenFacts: (role, input) => { asked.push(role + ' ' + input); }, noGuestAudit: () => { asked.push('audit'); },
        ...change}},
      './survivors-rendered.cjs': {...rendered, finish: async (state, id, peers, start, facts) => facts},
      './campaign-solo.cjs': {helpers: {...driver.helpers, drawsSince: (peer, mark, read) => ['a', 'b']
        .map(input => read({input}))}}});
    const facts = await finish({peers: [{role: 'host'}, {role: 'guest-1'}], marks: new Map([[{role: 'guest-1'}, 0]])},
      'id', 0, {}, []);
    return {asked, facts};
  };
  const {asked, facts} = await run({});
  assert.deepEqual(asked, ['guest-1 a', 'guest-1 b', 'audit']);
  assert.deepEqual([facts.searched, facts.steps], [{'guest-1': 2}, ['step']]);
  const leak = () => { throw new Error('LEAK'); };
  await assert.rejects(run({hiddenFacts: leak}), /LEAK/);
  await assert.rejects(run({noGuestAudit: leak}), /LEAK/);
});
