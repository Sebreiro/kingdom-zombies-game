'use strict';

// What the window rows of the zombie campaign share: the names of the controls, the judges of a draw record and of its
// picture, and physical input. The solo rows are in campaign-solo.cjs. A judge returns null or the first violation as
// text, and it refuses an empty or incomplete record.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const run = require('./survivors-rendered.cjs');
const {helpers: solo} = require('./camp-solo.cjs');
const {helpers: base, aimHeight} = require('./campaign-headless.cjs');
const {helpers: {money, unassigned, recruitPrice, rolePrice, siteX, tierOf, barracksId}} = require('./camp-headless.cjs');
const {pieces: {judge, lacks, maybeEmpty}} = require('./campaign-prohibitions.cjs');

const {key, copy} = run;
const {edges} = solo;
const {reading, seen, pass, surfaceOf} = base;
const repository = path.resolve(__dirname, '../../../..');
const gameRoot = path.join(repository, 'src/godot-game/game');
const SubunitsPerUnit = 1000;
const MapKey = 77;

// ---------------------------------------------------------------------------------------------------------------
// The names of the controls. A name that ends with "_" or "Text" is the beginning of several names. `sources` says for
// each layer and each part of a path which source file gives the control this name, so a renamed control fails without
// a window.

const paths = Object.freeze({
  strip: 'MapStrip',
  map: 'CampaignMap',
  mapTitle: 'CampaignMap/Title',
  mapClose: 'CampaignMap/Close',
  mapPicture: 'CampaignMap/Body/Picture',
  portalName: 'CampaignMap/Body/Picture/Portal_',
  ownName: 'CampaignMap/Body/Picture/Own_',
  playerName: 'CampaignMap/Body/Picture/Player_',
  legend: 'CampaignMap/Body/Picture/Legend_',
  mapNote: 'CampaignMap/Body/Picture/Note',
  rally: 'RallyPanel',
  rallyName: 'RallyPanel/RallyName',
  rallyPortal: 'RallyPanel/RallyPortal',
  rallyCounts: 'RallyPanel/RallyCounts',
  rallySquad: 'RallyPanel/RallySquad',
  rallyMessage: 'RallyPanel/RallyMessage',
  rallyOffer: 'RallyPanel/RallyOffer',
  rallyReason: 'RallyPanel/RallyReason',
  rallyNotice: 'RallyNotice',
  card: 'OutcomeCard',
  cardTitle: 'OutcomeCard/Title',
  cardText: 'OutcomeCard/Text',
  cardContinue: 'OutcomeCard/Continue',
  cardMenu: 'OutcomeCard/MainMenu',
  defeat: 'DefeatScreen',
  defeatSurface: 'DefeatScreen/Surface',
  defeatTitle: 'DefeatScreen/Title',
  defeatText: 'DefeatScreen/Text',
  defeatNew: 'DefeatScreen/NewRun',
  defeatLoad: 'DefeatScreen/LoadSave',
  defeatMenu: 'DefeatScreen/MainMenu',
  clock: 'RunHud/ClockBackplate/Clock',
  hint: 'Hint',
  tint: 'DamageTint',
  controlRows: 'RunMenu/Center/Card/Backing/Column/ControlsPage/Scroll/Rows',
  controlReset: 'RunMenu/Center/Card/Backing/Column/ControlsPage/Reset',
  controlBack: 'RunMenu/Center/Card/Backing/Column/ControlsPage/Back',
});

const outcomeTexts = {Title: ['OutcomeRows.cs', '? "Title"'], Text: ['OutcomeRows.cs', '"Text" + _texts.Count'],
  MainMenu: ['OutcomeButton.cs', 'MainMenu,']};
const sources = Object.freeze({
  MapStrip: {MapStrip: ['MapStrip.cs', 'Name = "MapStrip"']},
  CampaignMap: {
    CampaignMap: ['MapWindow.cs', 'name: "CampaignMap"'],
    Title: ['MapWindow.cs', '.Name = "Title"'],
    Close: ['MapWindow.cs', 'name: "Close"'],
    Body: ['MapBody.cs', 'Name = "Body"'],
    Picture: ['MapBody.cs', 'Name = "Picture"'],
    Portal_: ['MapBody.cs', '"Portal_"'],
    Own_: ['MapBody.cs', '"Own_"'],
    Player_: ['MapBody.cs', '"Player_"'],
    Legend_: ['MapBody.cs', '"Legend_"'],
    Note: ['MapBody.cs', 'name: "Note"'],
  },
  RallyPanel: Object.fromEntries(['RallyPanel', 'RallyName', 'RallyPortal', 'RallyCounts', 'RallySquad', 'RallyMessage',
    'RallyOffer', 'RallyReason'].map(name => [name, ['RallyPanel.cs', 'name: "' + name + '"']])),
  RallyNotice: {RallyNotice: ['RallyPanel.cs', '.Name = "RallyNotice"']},
  OutcomeCard: {OutcomeCard: ['OutcomeCard.cs', 'name: "OutcomeCard"'], ...outcomeTexts,
    Continue: ['OutcomeButton.cs', 'Continue,']},
  DefeatScreen: {DefeatScreen: ['DefeatScreen.cs', 'name: "DefeatScreen"'], ...outcomeTexts,
    Surface: ['DefeatScreen.cs', 'name: "Surface"'], NewRun: ['OutcomeButton.cs', 'NewRun,'],
    LoadSave: ['OutcomeButton.cs', 'LoadSave,']},
  RunHud: {RunHud: ['HudRunScene.cs', '"RunHud"'], ClockBackplate: ['HudPaneVitals.cs', '"ClockBackplate"'],
    Clock: ['HudPaneVitals.cs', '"Clock"']},
  Hint: {Hint: ['Foundation.tscn', 'name="Hint"']},
  DamageTint: {DamageTint: ['HudRunScene.cs', '"DamageTint"']},
  RunMenu: {...Object.fromEntries(['RunMenu', 'Center', 'Card', 'Backing', 'Column'].map(name => [name,
    ['RunMenuPanel.cs', 'Name = "' + name + '"']])),
  ...Object.fromEntries(['ControlsPage', 'Scroll', 'Rows'].map(name => [name,
    ['RunMenuControlsPane.cs', 'Name = "' + name + '"']])),
  Reset: ['RunMenuControlsPane.cs', 'RunMenuEntry.Reset'], Back: ['RunMenuControlsPane.cs', 'RunMenuEntry.Back']},
});

// ---------------------------------------------------------------------------------------------------------------
// Reading a draw record.

const Slack = 0.5;
const Screen = Object.freeze({left: 0, top: 0, right: 1280, bottom: 720});
const visible = draw => (draw?.controls ?? []).filter(entry => entry.visible && !run.inTooltip(entry));
const found = (draw, name) => visible(draw).find(entry => entry.path === name) ?? null;
const extent = entry => Object.hasOwn(entry, 'drawn') ? entry.drawn : edges(entry);
const crossing = (a, b) => Math.min(a.right, b.right) - Math.max(a.left, b.left) > Slack
  && Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top) > Slack;
const within = (box, region) => box.left >= region.left - Slack && box.top >= region.top - Slack
  && box.right <= region.right + Slack && box.bottom <= region.bottom + Slack;
const fullScreen = row => row.inventoryOpen === true || row.campWindow?.Open === true;
const layerOf = name => name.split('/')[0];

// The controls that a list of names means. A name that is only the beginning needs at least one control.
function named(draw, names) {
  const shown = visible(draw);
  return names.map(name => ({name, entries: shown.filter(entry => /(?:_|Text)$/.test(name)
    ? entry.path.startsWith(name) && !entry.path.slice(name.length).includes('/') : entry.path === name)}));
}

const surfaces = /^(?:MapStrip|CampaignMap|RallyPanel|RallyNotice|OutcomeCard|DefeatScreen)(?:\/|$)/;
const delivered = /^(?:RunHud|Roster|ControlTransferred|SpectatorCard)\/|^(?:Hint|ControlTransferred)$/;
const closers = /\/(?:Close|CloseCamp|CloseSite|CloseInventory|CampTab_[^/]+|ScreenTitle)$/;

// No campaign surface covers what a player needs beside it: in play the HUD with its action row, and with a full screen
// the top and the bottom row. The open map may cover the world, and the victory card may cover the middle of a panel
// but no button that closes it and no tab. The prompt of a rally does not show with the card, and a cue of the camp in
// its place is drawn over it. The defeat screen covers everything, so only its own controls are judged.
const InheritedRows = 112;
const SlotNeighbours = {left: 24, top: 55, right: 628, bottom: 112};
// The layer of the ordinary HUD (HudLayers.Hud). Trees, portals and ruins stand below it.
const HudLayer = 15;
const [laneName, LaneNameWidth] = [/^CampaignMap\/Body\/Picture\/Player_\d+$/, 240];
function uncovered(draw) {
  const shown = visible(draw);
  if (!draw?.input?.hud && !draw?.input?.spectator?.Visible || !shown.length) {
    return 'the draw has no HUD record or no controls';
  }
  const mine = shown.filter(entry => surfaces.test(entry.path));
  const rootOf = name => mine.find(entry => entry.path === name);
  const name = shown.find(entry => laneName.test(entry.path) && entry.clipped !== false
    && Math.round(extent(entry) ? extent(entry).right - extent(entry).left : 0) !== LaneNameWidth);
  if (name) return name.path + ' is cut before 240 px';
  const lost = mine.find(entry => !rootOf(layerOf(entry.path)));
  if (lost) return lost.path + ' shows without the rectangle of its surface';
  if (rootOf(paths.defeat)) {
    if (rootOf(paths.strip)) return 'the strip shows under the defeat screen';
    const surface = found(draw, paths.defeatSurface);
    if (!surface || !extent(surface)) return 'the defeat screen has no surface';
    if (!within(edges(surface), Screen)) return 'the surface of the defeat screen leaves the screen';
    const out = mine.find(entry => entry.path.startsWith(paths.defeat + '/') && entry !== surface && extent(entry)
      && !within(extent(entry), edges(surface)));
    return out ? out.path + ' lies outside its surface' : null;
  }
  const full = fullScreen(draw.input);
  const under = full && [paths.strip, paths.map, paths.rally].find(rootOf);
  if (under) return under + ' shows under a full screen';
  const prompt = rootOf(paths.rally);
  if (prompt && rootOf(paths.card)) return paths.rally + ' shows with the victory card';
  const cue = prompt && shown.find(entry => layerOf(entry.path) === 'CampCues' && extent(entry)
    && crossing(extent(entry), edges(prompt)) && !drawsOver(entry, prompt));
  if (cue) return cue.path + ' lies under the prompt';
  if (!full && !rootOf(paths.strip)) return 'the strip is missing in play';
  if (!solo.actionRowUncovered(draw)) return 'the action row, the vitals or a band is covered';
  const kept = shown.filter(entry => delivered.test(entry.path) && extent(entry)
    && !(full && /^(?:Hint$|Roster\/)/.test(entry.path)));
  const behind = kept.find(entry => !(entry.z >= HudLayer));
  if (behind) return behind.path + ' lies behind the things of the world';
  for (const root of mine.filter(entry => !entry.path.includes('/'))) {
    // The contract lets the open map cover the rows of the roster that reach below y 112.
    // The notice slot belongs to the interface contract. It lies over the lines of stamina, load and speed
    // for two seconds.
    const beside = root.path === paths.rallyNotice ? kept.filter(entry => !(entry.path.startsWith('RunHud/')
      && within(extent(entry), SlotNeighbours))) : root.path !== paths.map ? kept
      : kept.filter(entry => !(/^Roster\//.test(entry.path) && extent(entry).bottom > InheritedRows));
    const others = root.path === paths.card ? [...kept, ...shown.filter(entry => closers.test(entry.path))]
      : [...beside, ...mine.filter(entry => entry !== root && !entry.path.includes('/') && entry.path !== paths.card)];
    const hit = others.find(entry => crossing(edges(root), extent(entry) ?? edges(root)));
    if (hit) return root.path + ' covers ' + hit.path;
  }
  return null;
}

// Each named text is whole, lies inside its panel and crosses no other named one.
function textFits(draw, names) {
  if (!names?.length) return 'no text is named';
  const texts = [];
  for (const {name, entries} of named(draw, names)) {
    if (!entries.length) return name + ' does not show';
    texts.push(...entries);
  }
  for (const entry of texts) {
    if (!entry.text) return entry.path + ' has no text';
    if (entry.clipped !== false || !extent(entry)) return entry.path + ' is cut';
    const layer = layerOf(entry.path);
    const panel = !surfaces.test(entry.path) ? null
      : found(draw, layer === paths.defeat ? paths.defeatSurface : layer);
    if (surfaces.test(entry.path) && !panel) return entry.path + ' has no panel';
    if (!within(extent(entry), panel ? edges(panel) : Screen)) return entry.path + ' leaves its panel';
  }
  for (const [index, entry] of texts.entries()) {
    const other = texts.slice(index + 1).find(next => crossing(extent(entry), extent(next)));
    if (other) return entry.path + ' crosses ' + other.path;
  }
  return null;
}

// ---------------------------------------------------------------------------------------------------------------
// The picture of a draw. Markers are drawn and are no controls (U-58), so they are judged by their pixels.

// The pixels of a PNG with 8 bits for each of its three or four channels.
function pixelsOf(file) {
  const bytes = fs.readFileSync(file);
  const parts = [];
  for (let at = 8; at < bytes.length; at += bytes.readUInt32BE(at) + 12) {
    if (bytes.toString('ascii', at + 4, at + 8) === 'IDAT') parts.push(bytes.subarray(at + 8, at + 8
      + bytes.readUInt32BE(at)));
  }
  const [width, height, channels] = [bytes.readUInt32BE(16), bytes.readUInt32BE(20), {2: 3, 6: 4}[bytes[25]]];
  assert(channels && bytes[24] === 8, 'CAMPAIGN_PICTURE ' + file);
  const raw = zlib.inflateSync(Buffer.concat(parts));
  const stride = width * channels;
  const pixels = Buffer.alloc(height * stride);
  for (let row = 0; row < height; row++) {
    const filter = raw[row * (stride + 1)];
    for (let index = 0; index < stride; index++) {
      const at = row * stride + index;
      const left = index >= channels ? pixels[at - channels] : 0;
      const up = row ? pixels[at - stride] : 0;
      const corner = row && index >= channels ? pixels[at - stride - channels] : 0;
      const guess = left + up - corner;
      const [a, b, c] = [left, up, corner].map(value => Math.abs(guess - value));
      const paeth = a <= b && a <= c ? left : b <= c ? up : corner;
      pixels[at] = raw[row * (stride + 1) + 1 + index] + [0, left, up, (left + up) >> 1, paeth][filter];
    }
  }
  return {width, height, at: (x, y) => [...pixels.subarray((y * width + x) * channels, (y * width + x) * channels
    + channels)]};
}
// A run without a window has no picture. Its harness puts another reader here.
const eye = {pixels: pixelsOf};

const Cream = [0xe6, 0xdc, 0xc8];
const PanelColour = [0x19, 0x16, 0x13];
const alike = (one, other) => [0, 1, 2].every(index => Math.abs(one[index] - other[index]) <= 5);

// MapSizes: a pixel of the two pictures, then width and height of a wall and of a tower.
const Strip = {name: 'the strip', scale: 1, wall: [4, 12], tower: [6, 8]};
const Band = {name: 'the map', scale: 2, wall: [4, 24], tower: [8, 16]};
const mapX = units => 640 + 1.9 * units;

// The authored pictures of the camp and of the portals, as opaque pixels from their upper left corner.
const drawnParts = {portal: 'portal-map', ruin: 'portal-map-ruin', camp: 'camp-map', rocks: 'portal-front'};
let artParts = null;
// The places around a picture that touch one of its pixels above, below, left or right (MapOutline).
function rimOf(dots) {
  const own = new Set(dots.map(([x, y]) => x + ' ' + y));
  const beside = dots.flatMap(([x, y]) => [[x, y - 1], [x - 1, y], [x + 1, y], [x, y + 1]]);
  return [...new Map(beside.map(place => [place.join(' '), place])).entries()].filter(([name]) => !own.has(name))
    .map(([, place]) => place);
}
function artOf(kind) {
  if (!artParts) {
    const pack = JSON.parse(fs.readFileSync(path.join(gameRoot, 'content/packs/world.json'), 'utf8'));
    const atlas = pixelsOf(path.join(gameRoot, pack.atlas.path.replace('res://', '')));
    artParts = Object.fromEntries(Object.entries(drawnParts).map(([name, part]) => {
      const [left, top, width, height] = pack.parts.find(entry => entry.key === part).atlasRect;
      const dots = [];
      for (let y = 0; y < height; y++) {
        for (let x = 0; x < width; x++) {
          const [red, green, blue, alpha] = atlas.at(left + x, top + y);
          if (alpha > 250) dots.push([x, y, [red, green, blue]]);
        }
      }
      return [name, {width, height, dots, rim: rimOf(dots)}];
    }));
  }
  return artParts[kind];
}

// One marker as the game paints it: the box it covers and pixels that show where it stands. An `other` pixel must not
// have the colour.
const boxOf = (left, top, width, height) => ({left, top, right: left + width, bottom: top + height});
const area = (box, colour) => {
  const dots = [];
  for (let y = box.top; y < box.bottom; y++) for (let x = box.left; x < box.right; x++) dots.push([x, y, colour]);
  return dots;
};

function fixedMark({Kind, Id, X}, sizes, top, height) {
  const x = mapX(X / SubunitsPerUnit);
  const foot = Math.round(top + height / 2 + sizes.wall[1] / 2);
  if (Kind === 'border') {
    const box = boxOf(Math.round(x) - 1, top, 2, height);
    return {id: Id, x, box, dots: area(box, Cream)};
  }
  if (Kind === 'wall') {
    const box = boxOf(Math.round(x) - 2, foot - sizes.wall[1], ...sizes.wall);
    return {id: Id, x, box, dots: area(box, Cream)};
  }
  if (Kind === 'tower') {
    const [width, tall] = sizes.tower;
    const box = boxOf(Math.round(x) - width / 2, foot - tall, width, tall);
    const inner = ([column, row]) => Math.abs(column + 0.5 - Math.round(x)) < (row + 0.5 - box.top) / tall * width / 2
      - 0.4;
    return {id: Id, x, box, dots: area(box, Cream).filter(inner)};
  }
  const art = artOf(Kind);
  // A cream line of one authored pixel goes around the picture. It is judged on its own, like the shape of a token.
  const {scale} = sizes;
  const [left, above] = [Math.round(x - art.width * scale / 2), foot - art.height * scale];
  const inked = ([column, row, colour]) => area(boxOf(left + column * scale, above + row * scale, scale, scale), colour);
  return {id: Id, x, box: boxOf(left - scale, above - scale, (art.width + 2) * scale, (art.height + 2) * scale),
    dots: art.dots.flatMap(inked), shape: art.rim.flatMap(([column, row]) => inked([column, row, Cream]))};
}

// A token is a dark plate with the shape of its player, 7 px from the left, and the own one has a cream rim.
const [TokenWidth, TokenHeight] = [24, 16];
let playerColours = null;
function colourOf(id) {
  playerColours ??= JSON.parse(fs.readFileSync(path.join(gameRoot, 'content/packs/player-identities.json'), 'utf8'))
    .players;
  return playerColours.find(player => player.id === id).color.match(/\w\w/g).map(part => parseInt(part, 16));
}
function tokenMark({id, x, own}, middle) {
  const box = boxOf(Math.round(x - TokenWidth / 2), Math.round(middle - TokenHeight / 2), TokenWidth, TokenHeight);
  const rim = ([column, row]) => column === box.left || column === box.right - 1 || row === box.top
    || row === box.bottom - 1;
  const side = (column, colour) => area(boxOf(column, box.top, 1, TokenHeight), colour);
  const beside = column => side(column, PanelColour).map(dot => [...dot, true]);
  return {id, x, box, shape: area(boxOf(box.left + 6, box.top + 7, 2, 2), colourOf(id)),
    dots: own ? area(box, Cream).filter(rim) : [...side(box.left, PanelColour), ...side(box.right - 1, PanelColour),
      ...beside(box.left - 1), ...beside(box.right)]};
}

// Where the tokens of the strip stand: side by side around the middle of their true places when they would overlap.
function tokenPlaces(players, left = 24, right = 1256) {
  const start = group => {
    const way = (group.length - 1) * TokenWidth;
    const mean = group.reduce((sum, {x}) => sum + x, 0) / group.length;
    return Math.max(left + TokenWidth / 2, Math.min(right - TokenWidth / 2 - way, mean - way / 2));
  };
  const groups = [...players].sort((a, b) => a.x - b.x).map(player => [player]);
  for (let at = 0; at + 1 < groups.length;) {
    if (start(groups[at + 1]) - start(groups[at]) < groups[at].length * TokenWidth) {
      groups.splice(at, 2, [...groups[at], ...groups[at + 1]]);
      at = 0;
    } else at++;
  }
  return groups.flatMap(group => [...group].sort((a, b) => a.id.localeCompare(b.id)).map((player, index) => ({...player,
    tick: player.x, x: start(group) + index * TokenWidth}))).sort((a, b) => a.own - b.own);
}

const playersOf = (draw, map) => {
  const own = draw.input.snapshot?.Participants.find(entry => entry.BindingId === draw.bindingId)?.Slot;
  return map.Markers.filter(marker => marker.Kind === 'player').map(({Id, X}) => ({id: Id, x: mapX(X / SubunitsPerUnit),
    own: Id === 'player-' + own}));
};

function stripMarks(draw, map) {
  const root = edges(found(draw, paths.strip));
  const top = Math.round(root.top);
  const tokens = tokenPlaces(playersOf(draw, map));
  const ticks = tokens.map(token => {
    const box = boxOf(Math.round(token.tick) - 1, top, 2, 3);
    return {id: token.id + ' tick', x: token.tick, box, dots: area(box, Cream)};
  });
  return [...map.Markers.filter(({Kind}) => Kind !== 'player').map(marker => fixedMark(marker, Strip, top, 16)),
    ...tokens.map(token => tokenMark(token, top + 8)), ...ticks];
}

// The band lies 8 px below the names of the portals and 8 px above the rows of the players (MapLayout).
function mapMarks(draw, map) {
  const picture = edges(found(draw, paths.mapPicture));
  const [[portal], own, others] = named(draw, [paths.portalName, paths.ownName, paths.playerName])
    .map(({entries}) => entries);
  const lanes = [...own, ...others];
  if (!lanes.length) return null;
  const [HeaderBottom, NamesTop, TextLine, Gap] = [46, 56, 24, 8];
  const top = portal ? edges(portal).bottom + Gap : picture.top + NamesTop + TextLine + Gap - HeaderBottom;
  const height = Math.min(...lanes.map(entry => edges(entry).top)) - Gap - top;
  const tokens = playersOf(draw, map).map(player => ({player, lane: lanes.find(({path: name}) => name
    === (player.own ? paths.ownName : paths.playerName) + player.id.slice('player-'.length))}));
  if (tokens.some(({lane}) => !lane)) return null;
  return [...map.Markers.filter(({Kind}) => Kind !== 'player').map(marker => fixedMark(marker, Band, top, height)),
    ...tokens.map(({player, lane}) => tokenMark(player, lane.y))];
}

const MarkShare = 0.8;
const covers = ({left, top, right, bottom}, x, y) => x >= left - 1 && x <= right && y >= top - 1 && y <= bottom;

// Every marker of the record stands in the picture, at most 1 px beside its place. Where two of them overlap only the
// upper one counts, and a token beside another one shows no edge there. The strip is judged in every picture and the
// large map while it is open.
function markersOf(draw, picture, map) {
  if (!map?.Markers?.length) return 'the record has no markers';
  if (!found(draw, paths.strip)) return 'the strip has no rectangle in the record';
  const open = !!found(draw, paths.map);
  if (map.Open !== open) return 'the record and the draw disagree about the open map';
  if (open && !found(draw, paths.mapPicture)) return 'the map has no rectangle in the record';
  const maps = [[Strip.name, stripMarks(draw, map)], ...open ? [[Band.name, mapMarks(draw, map)]] : []];
  for (const [name, marks] of maps) {
    if (!marks) return name + ' has no row for a player';
    for (const [index, mark] of marks.entries()) {
      const free = ([x, y, , other]) => !marks.some(({box}, place) => (place > index || other && place !== index)
        && covers(box, x, y));
      const shows = (dots, shift) => !dots.length || dots.filter(([x, y, colour, other]) =>
        alike(picture.at(x + shift, y), colour) === !other).length / dots.length >= MarkShare;
      const parts = [mark.dots, mark.shape ?? []].map(dots => dots.filter(free));
      if (![-1, 0, 1].some(shift => parts.every(dots => shows(dots, shift)))) {
        return name + ' does not show ' + mark.id + ' at ' + mark.x.toFixed(1);
      }
    }
  }
  return null;
}

// Several players on the strip: each token is looked for along the whole strip, by the colour of its player on its plate.
// Tokens that would overlap stand 24 px apart in the order of the player numbers, and a tick shows each true place.
// `players` are those of the record (`playersOf`).
function tokensSpread(draw, picture, players) {
  if (!(players?.length >= 2)) return 'the record has ' + (players?.length ?? 0) + ' players';
  const strip = found(draw, paths.strip);
  if (!strip) return 'the strip has no rectangle in the record';
  const {left, right, top} = edges(strip);
  const shows = (dots, shift) => dots.filter(([x, y, colour, other]) => other
    || alike(picture.at(x + shift, y), colour)).length / dots.length >= MarkShare;
  for (const place of tokenPlaces(players, left, right)) {
    const {box, dots, shape} = tokenMark(place, Math.round(top) + TokenHeight / 2);
    const shifts = Array.from({length: Math.floor(right - left) - TokenWidth}, (_, index) => left + index - box.left)
      .filter(shift => shows(shape, shift) && shows(dots, shift));
    if (!shifts.length) return 'the strip shows no token of ' + place.id;
    const nearest = shifts.reduce((best, shift) => Math.abs(shift) < Math.abs(best) ? shift : best);
    if (Math.abs(nearest) > 1) {
      return 'the token of ' + place.id + ' stands at ' + (place.x + nearest) + ' and not at ' + place.x;
    }
    const tick = area(boxOf(Math.round(place.tick) - 1, Math.round(top), 2, 3), Cream);
    if (![-1, 0, 1].some(shift => shows(tick, shift))) {
      return 'no tick shows the place of ' + place.id + ' at ' + place.tick.toFixed(1);
    }
  }
  return null;
}

// Whether a wall and the tower behind it stand side by side on both maps (their widths are in MapSizes).
function sideBySide(map, wall, tower) {
  const [one, other] = [wall, tower].map(id => map.Markers.find(marker => marker.Id === id));
  if (!one || !other) return 'the maps do not show ' + wall + ' and ' + tower;
  const gap = Math.abs(one.X - other.X) / SubunitsPerUnit * 1.9;
  const tight = [Strip, Band].find(sizes => gap < (sizes.wall[0] + sizes.tower[0]) / 2 + 1);
  return tight ? wall + ' and ' + tower + ' touch on ' + tight.name : null;
}

// The sun by day and the moon by night. Within one phase the body never goes back to the left.
const skyOf = judge([{Elapsed: 'number', Phase: 'number', Night: 'flag', Body: 'text', X: 'number'}], rows => {
  for (const [index, row] of rows.entries()) {
    if (row.Body !== (row.Night ? 'moon' : 'sun')) return 'the ' + row.Body + ' shows at ' + row.Elapsed;
    const before = rows[index - 1];
    if (before?.Phase === row.Phase && row.X < before.X - 0.01) {
      return 'the ' + row.Body + ' jumps from ' + before.X + ' to ' + row.X + ' at ' + row.Elapsed;
    }
  }
  return null;
});

// What `skyOf` needs of one record; a record without a world has no phase and is left out.
const skyRow = row => {
  const {now, world} = reading.of(row);
  return world ? {Elapsed: now, Phase: world.Clock.PhaseStartedAt, Night: world.Clock.Night,
    Body: row.campaign.Sky.Body, X: row.campaign.Sky.X} : undefined;
};

// ---------------------------------------------------------------------------------------------------------------
// The prompt and the portals.

const portalName = id => {
  const [side, , number] = id.split('.');
  return copy('campaign.portal.name', {number: Number(number), side: copy('camp.side.' + side)});
};
const reasonValues = (rally, money) => ({
  'campaign.rally.blocked.none': {needed: rally.Needed},
  'campaign.rally.blocked.ready': {count: rally.Ready, needed: rally.Needed},
  'camp.money.need': {price: rally.Price, money},
}[rally.Reason] ?? {});

// Whether another target is in reach beside the rally. Then E opens the list and the prompt names no key.
const several = draw => (draw.input.campaign?.Targets?.Count ?? 0) > 1;

// The offers that fit a state of the prompt. The first one can be used now, the others wait or are blocked. Only an
// offer that is alone in reach has the key in its line. Beside another target the line of a usable offer is the same as
// that of a waiting one, and the row in the list says which it is.
function offersOf(rally, listed = false) {
  if (rally.State === 'Out') {
    return [...listed ? [] : ['recall'], 'recall-wait', 'recalling'].map(id => copy('campaign.rally.' + id));
  }
  if (rally.State === 'Returning') return [rally.OnTheWay ? copy('campaign.rally.returning', {count: rally.OnTheWay})
    : copy('campaign.rally.blocked.returning')];
  const blocked = copy('campaign.rally.send-blocked', {price: rally.Price});
  return rally.Reason ? [blocked] : [...listed ? [] : [copy('campaign.rally.send', {price: rally.Price})], blocked,
    copy('campaign.rally.sending')];
}
const rallyShape = {Id: 'text', State: 'text', Stationed: 'number', Ready: 'number', Needed: 'number', Melee: 'number',
  Archers: 'number', Unarmed: 'number', Out: 'number', OnTheWay: 'number', Price: 'number'};

// The words of each line of the prompt above the offer, or null for a line that must not show: nothing is planned while
// a squad comes back.
function promptLines(draw, rally) {
  const {Id, State, Target, Next, Reason} = rally;
  return {
    [paths.rallyName]: copy('campaign.rally.name', {side: copy('camp.side.' + Id.split('.')[0])}),
    [paths.rallyPortal]: State === 'Returning' ? null
      : State === 'Out' && Target ? copy('campaign.rally.target', {portal: portalName(Target)})
      : Next ? copy('campaign.rally.next', {portal: portalName(Next)}) : copy('campaign.rally.next-none'),
    [paths.rallyCounts]: copy('campaign.rally.counts', {stationed: rally.Stationed, count: rally.Ready}),
    [paths.rallySquad]: State === 'Returning' ? null : State === 'Out' ? copy('campaign.rally.out', {count: rally.Out})
      : copy('campaign.rally.squad' + (rally.Unarmed ? '-unarmed' : ''), {melee: rally.Melee, count: rally.Archers,
        ...rally.Unarmed ? {unarmed: rally.Unarmed} : {}}),
    [paths.rallyReason]: Reason ? copy(Reason, reasonValues(rally, money(draw.input))) : null,
  };
}
// The texts of the prompt that show in its state, for `textFits`.
const promptNames = (draw, rally) => [...Object.entries(promptLines(draw, rally)).filter(([, words]) => words !== null)
  .map(([name]) => name), paths.rallyOffer];

// The lines of the prompt say what the record says, in the words of the text catalog.
function promptState(draw, rally) {
  const missing = lacks(rally, rallyShape, 'the rally');
  if (missing) return missing;
  const {State} = rally;
  if (!['None', 'Out', 'Returning'].includes(State)) return 'the state ' + State + ' is unknown';
  for (const [name, wanted] of Object.entries(promptLines(draw, rally))) {
    const shown = found(draw, name)?.text ?? null;
    if (shown !== wanted) return name + ' says "' + shown + '" and not "' + wanted + '"';
  }
  const offer = found(draw, paths.rallyOffer)?.text ?? null;
  return offersOf(rally, several(draw)).includes(offer) ? null
    : 'the offer "' + offer + '" does not fit the state ' + State + (several(draw) ? ' beside another target' : '');
}
// Every line says what the record says and fits into its place.
const promptFits = (draw, rally) => promptState(draw, rally) ?? textFits(draw, promptNames(draw, rally));
// What `warriorsCounted` needs of one draw; a draw without the prompt is left out. `Warriors` are the living warriors of
// the same world.
const warriorRoles = ['melee-warrior', 'warrior-archer'];
function rallyCounts(draw) {
  const {Rally} = draw.input.campaign ?? {};
  if (!Rally) return undefined;
  const {world} = reading.of(draw.input);
  return {Rally, Rallies: world?.Rallies,
    Warriors: world?.People?.filter(({Role}) => warriorRoles.includes(Role)).length};
}
// Every living warrior is stationed, out or on the way at one of the two rallies (U-111), and the prompt shows the
// numbers of the world. One side alone does not keep its sum: every 20 seconds free warriors go to the emptier side. So
// a death, a recruit or such a move is right when the counts follow in the same draw. The first draw is the offer before
// the squad goes, the others are those from there until the squad is home.
function warriorsCounted([before, ...draws]) {
  if (before?.Rally.State !== 'None') return 'the first draw is not the offer before the squad goes';
  if (!draws.some(({Rally}) => Rally.State === 'Returning')) return 'no draw shows a return';
  const sumOf = rally => rally.Stationed + rally.Out + rally.OnTheWay;
  for (const {Rally: shown, Rallies, Warriors} of [before, ...draws]) {
    const row = Rallies?.find(({Id}) => Id === shown.Id);
    if (!row) return 'the world has no ' + shown.Id;
    const wrong = ['State', 'Stationed', 'Out', 'OnTheWay'].find(name => shown[name] !== row[name]);
    if (wrong) return 'the prompt says ' + wrong + ' ' + shown[wrong] + ' and the world ' + row[wrong];
    const others = Rallies.filter(rally => rally !== row).reduce((sum, rally) => sum + sumOf(rally), 0);
    if (sumOf(shown) + others !== Warriors) {
      return Warriors + ' warriors live, and the state ' + shown.State + ' says ' + [shown.Stationed + ' stationed',
        shown.Out + ' out', shown.OnTheWay + ' on the way'].join(', ') + ', with ' + others + ' on the other side';
    }
  }
  return null;
}
// Whether the offer that shows can be sent with E now: at once when it is alone, else by its row in the list.
const takesKey = draw => {
  const {Rally: rally} = draw.input.campaign;
  return !!rally && !rally.Reason && rally.State !== 'Returning' && found(draw, paths.rallyOffer)?.text
    === offersOf(rally, several(draw))[0];
};

// PortalStage: from 75 percent of the health on a portal is damaged, from 40 percent on badly. A destroyed one plays
// its clip for 7,571 ms and is a ruin then. The camp layer draws the rocks and the ruin, and nothing during the clip.
// Six stones lie before a damaged portal and thirteen before a badly damaged one, during the clip and at the ruin. The
// rocks fade in the first second of the clip.
const [DestructionMs, FadeMs] = [7571, 1000];
const stones = {Intact: 0, Damaged: 6, BadlyDamaged: 13, Destroying: 13, Ruin: 13};
const PortalRuin = 'common.s0.16752';
function stageLook(draw, id) {
  const {now, world} = reading.of(draw.input);
  const portal = world?.Portals?.find(entry => entry.Id === id);
  const look = draw.input.campaign?.Portal?.find(entry => entry.Id === id);
  const shown = look?.Stage;
  if (!portal || !Number.isFinite(portal.Health) || !(portal.Maximum > 0)) return 'the record has no health of ' + id;
  if (!shown) return 'the view shows no ' + id;
  const share = portal.Health / portal.Maximum;
  const wanted = portal.DestroyedAt !== null && portal.DestroyedAt !== undefined
    ? now - portal.DestroyedAt < DestructionMs ? 'Destroying' : 'Ruin'
    : share <= 0.4 ? 'BadlyDamaged' : share <= 0.75 ? 'Damaged' : 'Intact';
  if (shown !== wanted) {
    return id + ' looks ' + shown + ' and not ' + wanted + ' at ' + (share * 100).toFixed(0) + ' percent';
  }
  if (look.Debris !== stones[wanted]) {
    return id + ' has ' + look.Debris + ' stones and not ' + stones[wanted] + ' while it looks ' + wanted;
  }
  const rocks = wanted === 'Destroying' ? Math.max(0, 1 - (now - portal.DestroyedAt) / FadeMs) : 0;
  if (!(Math.abs(look.Rocks - rocks) < 0.002)) {
    return 'the rocks of ' + id + ' are drawn at ' + look.Rocks + ' and not at ' + rocks + ' while it looks ' + wanted;
  }
  if (!Array.isArray(draw.input.campArt)) return 'the record has no camp art';
  const art = draw.input.campArt.filter(entry => entry.startsWith(id + ':')).join();
  const drawn = wanted === 'Destroying' ? '' : id + ':' + (wanted === 'Ruin' ? PortalRuin : 'active');
  return art === drawn ? null : 'the camp layer draws "' + art + '" and not "' + drawn + '" while ' + id + ' looks '
    + wanted;
}

// PortalFlash and PortalView: after a hit the rocks of a portal are up to 1.6 times as bright, and less from draw to draw
// for 150 ms. The front of the rocks begins 24 authored pixels to the left of the middle and 68 above the ground, and an
// authored pixel is 5 px wide. The same pixels before the hit tell how bright the rocks are without it.
const [FlashMs, FlashGlow, FlashSeenMs] = [150, 0.6, 110];
const [RocksX, RocksY, ArtPixels, GroundY] = [-24, -68, 5, 624];
const portalRow = (draw, id) => reading.of(draw.input).world?.Portals?.find(entry => entry.Id === id);
function rockLight(draw, picture, id) {
  const middle = screenXOf(draw, portalRow(draw, id).X);
  return artOf('rocks').dots.map(([x, y]) => {
    const [column, row] = [middle + (RocksX + x + 0.5) * ArtPixels, GroundY + (RocksY + y + 0.5) * ArtPixels]
      .map(Math.floor);
    if (column < 0 || column >= picture.width) return null;
    const [red, green, blue] = picture.at(column, row);
    return red + green + blue;
  });
}
function flashSeen(calm, hit, id, hitAt) {
  const age = reading.of(hit.draw.input).now - hitAt;
  if (!(age >= 0 && age <= FlashSeenMs)) return 'the picture is ' + age + ' ms after the hit';
  const [before, after] = [calm, hit].map(({draw, picture}) => rockLight(draw, picture, id));
  // A pixel that is nearly black says nothing about its light.
  const ratios = before.flatMap((light, index) => light > 60 && after[index] !== null ? [after[index] / light] : [])
    .sort((one, other) => one - other);
  if (ratios.length < 300) return 'only ' + ratios.length + ' pixels of the rocks are in the view';
  const [shown, wanted] = [ratios[Math.floor(ratios.length / 2)], 1 + FlashGlow * (1 - age / FlashMs)];
  return shown >= 1 + (wanted - 1) * 0.6 ? null : 'the rocks are ' + shown.toFixed(2) + ' times as bright and not '
    + wanted.toFixed(2) + ' times, ' + age + ' ms after the hit';
}

// A picture of a damaged portal without the flash of the hit that damaged it. The defenders come 2,000 ms after that hit.
const [CalmFromMs, CalmUntilMs] = [600, 1900];
function flashOver(draw, id, hitAt) {
  const age = reading.of(draw.input).now - hitAt;
  return age >= CalmFromMs && age <= CalmUntilMs ? null : id + ' is pictured ' + age + ' ms after the hit and not '
    + CalmFromMs + ' to ' + CalmUntilMs + ' ms';
}

// The beam of a falling portal goes to the right at every portal (U-56). It is as wide as the view from 1,286 ms to
// 3,143 ms of the clip. The colours are those of its pictures, and the band of rows lies inside of it.
const [BeamFromMs, BeamUntilMs] = [1286, 3143];
const BeamColours = [[52, 21, 70], [108, 20, 93], [138, 15, 92], [198, 22, 130]];
const [BeamTop, BeamBottom, BesidePortal] = [524, 609, 160];
function beamShare(picture, from, to) {
  let [all, lit] = [0, 0];
  for (let y = BeamTop; y < BeamBottom; y += 3) {
    for (let x = Math.max(0, Math.round(from)); x < Math.min(picture.width, to); x += 3) {
      const colour = picture.at(x, y);
      all++;
      if (BeamColours.some(beam => [0, 1, 2].every(index => Math.abs(beam[index] - colour[index]) <= 8))) lit++;
    }
  }
  return all ? lit / all : null;
}
function beamRight(beams, ruin, id) {
  if (!beams.length) return 'no picture of the beam';
  for (const {draw, picture, falls} of [...beams.map(beam => ({...beam, falls: true})), {...ruin, falls: false}]) {
    const portal = portalRow(draw, id);
    const [age, middle] = [reading.of(draw.input).now - portal.DestroyedAt, screenXOf(draw, portal.X)];
    if (falls !== (age >= BeamFromMs && age < BeamUntilMs)) return 'a picture is ' + age + ' ms after the destruction';
    const [left, right] = [beamShare(picture, 0, middle - BesidePortal), beamShare(picture, middle + BesidePortal,
      picture.width)];
    if (left === null || right === null) return 'one side of ' + id + ' is out of the view';
    if (left > 0.02) return 'the beam goes to the left of ' + id + ' after ' + age + ' ms';
    if (falls && right < 0.5) return 'no beam to the right of ' + id + ' after ' + age + ' ms';
    if (!falls && right > 0.02) return 'the beam is still there after ' + age + ' ms';
  }
  return null;
}

// Around the destruction `at` there is the effect of the portal and one sound of it, and nothing tells the player more:
// no notice, no banner and no warning of the HUD. The rows begin before the destruction, so what was said before it is
// known.
const quietRowShape = {Elapsed: 'number', cues: maybeEmpty('text'), notices: maybeEmpty('text'),
  hud: maybeEmpty('text'),
  stage: 'text'};
const quietDestruction = judge({at: 'number', rows: [quietRowShape]}, ({at, rows}) => {
  const [before, later] = [rows.filter(row => row.Elapsed < at), rows.filter(row => row.Elapsed > at)];
  if (!before.length || !later.length) return 'the rows do not span the destruction at ' + at;
  if (later.at(-1).Elapsed < at + DestructionMs) return 'the rows end before the clip';
  const known = new Set(before.flatMap(row => [...row.notices, ...row.hud]));
  for (const row of later) {
    const text = [...row.notices, ...row.hud].find(entry => !known.has(entry));
    if (text) return '"' + text + '" shows at ' + row.Elapsed;
  }
  const stages = later.map(row => row.stage).filter((stage, index, list) => stage !== list[index - 1]);
  if (stages.join() !== 'Destroying,Ruin') return 'the portal shows ' + stages.join();
  const sounds = new Set(later.flatMap(row => row.cues).filter(cue => !before.some(row => row.cues.includes(cue)))
    .filter(cue => /portal/.test(cue)));
  return sounds.size === 1 && /:portal\.destroy\.permanent-destruction$/.test([...sounds][0]) ? null
    : 'the sounds of the portal are ' + ([...sounds].join() || 'none');
});

// ---------------------------------------------------------------------------------------------------------------
// The night.

const NightWatchFrom = 1_503_000;
// The spitters and bloaters that reach the left or right wall in the night: `Way` is what they walk from their portal.
const arrivesAtNight = zombies => zombies.filter(({Archetype}) => ['spitter', 'bloater'].includes(Archetype))
  .map(zombie => ({...zombie, Arrival: Math.round(zombie.At + zombie.Way / zombie.Speed * 1000)}))
  .filter(zombie => zombie.Arrival >= NightWatchFrom).sort((a, b) => a.Arrival - b.Arrival);

// The sound of nightfall: a new one that no earlier night left in the list, and not before the night begins. `known` is
// the list of a moment well before nightfall, because a slow PC can need more than a second for one step.
const cueRow = draw => ({at: reading.of(draw.input).now, cues: draw.input.campCues ?? []});
function nightSound(rows, known, nightAt) {
  const heard = new Set(known);
  const sounded = rows.find(({cues}) => cues.some(cue => /\.night$/.test(cue) && !heard.has(cue)));
  if (!sounded) return 'no draw has a new sound of the night';
  return sounded.at >= nightAt ? null : 'the night sounds at ' + sounded.at + ', before ' + nightAt;
}

// The draws of a peer from a mark in their file on, one by one, because a long span does not fit into one text.
const drawMark = peer => fs.statSync(path.join(peer.directory, 'draws.ndjson')).size;
function drawsSince(peer, mark, reduce) {
  const ChunkBytes = 16 * 1024 * 1024;
  const file = path.join(peer.directory, 'draws.ndjson');
  const [descriptor, size] = [fs.openSync(file, 'r'), fs.statSync(file).size];
  const rows = [];
  let carry = Buffer.alloc(0);
  try {
    for (let at = mark; at < size;) {
      const chunk = Buffer.alloc(Math.min(ChunkBytes, size - at));
      at += fs.readSync(descriptor, chunk, 0, chunk.length, at);
      carry = Buffer.concat([carry, chunk]);
      const end = carry.lastIndexOf(10) + 1;
      for (const line of carry.toString('utf8', 0, end).split('\n')) {
        if (!line.startsWith('{') || !line.endsWith('}')) continue;
        const row = reduce(JSON.parse(line));
        if (row !== undefined) rows.push(row);
      }
      carry = carry.subarray(end);
    }
  } finally { fs.closeSync(descriptor); }
  return rows;
}

// The view of the world camera is 32 u wide, and `cameraX` counts 16 pixels for each unit.
const [PixelsPerUnit, HalfViewPixels] = [16, 256];
const fromCamera = (draw, x) => (x - (reading.of(draw.input).world?.OriginX ?? 0)) * PixelsPerUnit / SubunitsPerUnit
  - draw.cameraX;
const inView = (draw, x) => Math.abs(fromCamera(draw, x)) < HalfViewPixels;
const screenXOf = (draw, x) => draw.width / 2 * (1 + fromCamera(draw, x) / HalfViewPixels);
function zombiesInView(draw) {
  const {world} = reading.of(draw.input);
  return Object.fromEntries((world?.Hostiles ?? []).flatMap(({Ids, X}) => Ids.map((id, index) => [id, X[index] * 10]))
    .filter(([, x]) => inView(draw, x)));
}

// The zombies whose figures the picture shows. The state alone does not say that anything of them is drawn.
const LeastCrowd = 3;
const figuresOf = draw => new Map((draw.appearance ?? []).filter(({kind, visible: shows}) => kind === 'Hostiles' && shows)
  .map(({id, screenX: x, screenY: y}) => [id, {x, y}]));
const figuresShown = draw => [...figuresOf(draw).values()].filter(({x, y}) => x > 0 && x < draw.width && y > 0
  && y < draw.height).length;

// The crowd at the wall at night: at least three zombies stand in the view, each of them has a figure at the place of
// the record, and the picture shows as many figures as it must. A guest draws a little later than his record, so a
// figure can be behind, and one at the edge can be outside. In 9,000 figures of a guest in real time it was 10 pixels at
// most, and the picture of the host has none.
const LatePixels = 30;
function crowdDrawn(draw) {
  const living = Object.entries(zombiesInView(draw));
  if (living.length < LeastCrowd) return 'only ' + living.length + ' zombies are in the view';
  const figures = figuresOf(draw);
  const missing = living.find(([id]) => !figures.has(id));
  if (missing) return missing[0] + ' has no figure';
  const away = living.find(([id, x]) => !(Math.abs(figures.get(id).x - screenXOf(draw, x)) <= LatePixels));
  if (away) return away[0] + ' is drawn at ' + figures.get(away[0]).x + ', not at ' + Math.round(screenXOf(draw, away[1]));
  const shown = figuresShown(draw);
  if (shown < LeastCrowd) return 'the picture shows only ' + shown + ' zombies';
  return draw.input.campaign?.Sky?.Body === 'moon' ? null : 'the moon does not shine';
}

// Whether an effect of the acid shows in the view: the view reports it, and its place in the record lies inside. The
// lengths are those of EffectLedger, and a public body does not say that it was a bloater, so the audit names them.
const [SplashMs, BurstMs] = [240, 600];
function effectShows(draw, kind, bloaters = new Set(), stainMs = 0) {
  const {now, world} = reading.of(draw.input);
  const {Effect} = draw.input.campaign;
  if (!world || !(Effect?.[kind] > 0)) return false;
  if (kind === 'Spits') return world.Spits.some(({X}) => inView(draw, X));
  if (kind === 'Splashes') {
    return world.Impacts.some(({Type, X, At}) => Type === 'Spit' && now - At < SplashMs && inView(draw, X));
  }
  const lasts = kind === 'Bursts' ? BurstMs : stainMs;
  return world.Bodies.some(({Ids, X, Died}) => Ids.some((id, index) => bloaters.has(id) && now - Died[index] < lasts
    && inView(draw, X[index] * 10)));
}

// What the two measurements need of one draw.
const drawRow = draw => ({drawFrame: draw.drawFrame, us: Number(draw.drawMicroseconds), at: reading.of(draw.input).now,
  zombies: zombiesInView(draw), figures: figuresShown(draw), crowd: draw.input.campaign?.Crowd ?? null});

const LeastPictures = 120;
function spanOf(draws, from, to) {
  const rows = draws.filter(row => row.at >= from && row.at <= to);
  if (rows.length < LeastPictures) throw new Error('CAMPAIGN_FRAMES ' + rows.length + ' of ' + LeastPictures);
  for (const [index, row] of rows.entries()) {
    if (!Number.isFinite(row.us)) throw new Error('CAMPAIGN_FRAMES no time at ' + row.drawFrame);
    if (index && row.drawFrame !== rows[index - 1].drawFrame + 1) {
      throw new Error('CAMPAIGN_FRAMES gap before ' + row.drawFrame);
    }
  }
  return rows;
}
const pairs = (rows, skip) => rows.slice(1).map((row, index) => [rows[index], row])
  .filter(([, row]) => !skip.has(row.drawFrame));

// The span of this length between two times whose draws showed the most zombies, in steps of one second.
function busiestSpan(draws, from, to, length) {
  let best = null;
  for (let start = from; start + length <= to; start += 1000) {
    const rows = draws.filter(row => row.at >= start && row.at <= start + length);
    const zombies = rows.reduce((sum, row) => sum + Object.keys(row.zombies).length, 0) / Math.max(1, rows.length);
    if (!best || zombies > best.zombies) best = {zombies, span: [start, start + length]};
  }
  if (!best) throw new Error('CAMPAIGN_FRAMES no span of ' + length);
  return best.span;
}

// How long the pictures of a span took. It judges no speed. `skip` names draws whose time belongs to a saved picture.
function frameTimes(draws, from, to, skip = new Set()) {
  const rows = spanOf(draws, from, to);
  const times = pairs(rows, skip).map(([before, row]) => (row.us - before.us) / 1000).sort((a, b) => a - b);
  if (!times.length) throw new Error('CAMPAIGN_FRAMES every picture is skipped');
  const share = part => times[Math.min(times.length - 1, Math.floor(times.length * part))];
  const crowd = row => Object.keys(row.zombies).length;
  const most = rows.reduce((best, row) => crowd(row) > crowd(best) ? row : best);
  return {from, to, count: times.length, skipped: rows.length - 1 - times.length, medianMs: share(0.5),
    p95Ms: share(0.95), slowestMs: times.at(-1), zombies: Object.keys(most.zombies).length, figures: most.figures,
    crowd: most.crowd};
}

// The time with a crowd says something only when a crowd was drawn. In the run that set the limit every picture of the
// span showed one.
function crowdTimes(draws, from, to, skip) {
  const rows = spanOf(draws, from, to);
  const full = rows.filter(({figures}) => figures >= LeastCrowd).length;
  if (full < rows.length * 0.75) {
    throw new Error('CAMPAIGN_FRAMES a crowd is drawn in only ' + full + ' of ' + rows.length + ' pictures');
  }
  return {...frameTimes(draws, from, to, skip), crowdPictures: full};
}

// How much faster the legs of the walking zombies turn than their way needs. Below 0.2 u/s and above 14 u/s RigGait
// turns them as for 1.2 u/s. A zombie whose place stays the same for 100 ms stands. It judges no limit.
const [LegsSlowest, LegsFastest, LegsBlocked, StandsMs] = [0.2, 14, 1.2, 100];
function legPace(draws, from, to) {
  const rows = spanOf(draws, from, to);
  const speeds = new Map();
  let [walked, still] = [0, 0];
  for (const id of new Set(rows.flatMap(row => Object.keys(row.zombies)))) {
    const seen = rows.filter(row => id in row.zombies);
    let rest = [];
    let [turned, way, time] = [0, 0, 0];
    const take = steps => {
      for (const {move, seconds} of steps) {
        const speed = move / seconds;
        way += move;
        time += seconds;
        turned += speed < LegsSlowest || speed > LegsFastest ? LegsBlocked * seconds : move;
        walked++;
        if (!move) still++;
      }
    };
    for (const [index, row] of seen.entries()) {
      const before = seen[index - 1];
      if (!before || row.drawFrame !== before.drawFrame + 1) { rest = []; continue; }
      const step = {move: Math.abs(row.zombies[id] - before.zombies[id]) / SubunitsPerUnit,
        seconds: (row.us - before.us) / 1_000_000};
      if (!step.move) { rest.push(step); continue; }
      if (rest.reduce((sum, {seconds}) => sum + seconds, 0) * 1000 < StandsMs) take(rest);
      rest = [];
      take([step]);
    }
    if (!way) continue;
    const speed = (way / time).toFixed(1);
    const sum = speeds.get(speed) ?? {zombies: 0, turned: 0, way: 0};
    speeds.set(speed, {zombies: sum.zombies + 1, turned: sum.turned + turned, way: sum.way + way});
  }
  if (!speeds.size) throw new Error('CAMPAIGN_FRAMES no zombie walks in the view');
  return {from, to, picturesPerSecond: (rows.length - 1) / ((rows.at(-1).us - rows[0].us) / 1_000_000),
    withoutStep: still / walked, pace: Object.fromEntries([...speeds].sort(([a], [b]) => a - b)
      .map(([speed, sum]) => [speed, {zombies: sum.zombies, turnedByWay: sum.turned / sum.way}]))};
}

// ---------------------------------------------------------------------------------------------------------------
// Entering, pictures and leaving.

// With KZ_CAMPAIGN_FAST_FRAMES=1 the private copy of the game draws up to 240 pictures per second and does not wait for
// the screen. This serves the measurement at a high rate only.
const fastFrames = () => process.env.KZ_CAMPAIGN_FAST_FRAMES === '1';
const FastSettings = '\n[display]\n\nwindow/vsync/vsync_mode=0\n\n[application]\n\nrun/max_fps=240\n';
function prepareFrames({project, directory}) {
  if (!fastFrames()) return null;
  const file = path.resolve(project, 'project.godot');
  if (!file.startsWith(path.resolve(directory) + path.sep)) {
    throw new Error('CAMPAIGN_FAST_FRAMES outside the run ' + file);
  }
  fs.appendFileSync(file, FastSettings);
  return file;
}

// The long texts in the place of the English ones. The game reads its texts once, so the process needs them before it
// starts. Only the private copy of the run gets them.
function expandedText(english, expanded) {
  const ids = catalog => catalog.rows.map(({id}) => id);
  const [wanted, given] = [ids(english), new Set(ids(expanded))];
  const missing = wanted.find(id => !given.has(id)) ?? [...given].find(id => !wanted.includes(id));
  if (missing) throw new Error('CAMPAIGN_EXPANDED_TEXT only one file has ' + missing);
  return {...english, rows: expanded.rows};
}
const readTexts = name => JSON.parse(fs.readFileSync(path.join(gameRoot, 'content/text', name), 'utf8')
  .replace(/^\uFEFF/, ''));
const expandedRows = () => readTexts('expanded.json').rows;
function prepareExpanded({project, directory}) {
  const file = path.resolve(project, 'content/text/en.json');
  if (!file.startsWith(path.resolve(directory) + path.sep)) {
    throw new Error('CAMPAIGN_EXPANDED_TEXT outside the run ' + file);
  }
  const texts = expandedText(readTexts('en.json'), readTexts('expanded.json'));
  fs.writeFileSync(file, JSON.stringify(texts, null, 2) + '\n');
  return file;
}

// The longest rejection that the expanded catalog can put into the notice slot.
function longestRejection() {
  const text = new Map(expandedRows().map(row => [row.id, row.text]));
  const reasons = [...text.keys()].filter(id => id.startsWith('campaign.rally.blocked.') || id === 'camp.money.need');
  const filled = reasons.map(id => text.get(id).replace(/\{[a-z]+\}/gi, '25').replace(/\.$/, ''));
  const longest = filled.reduce((most, next) => next.length > most.length ? next : most);
  return text.get('campaign.rally.send-failed').replaceAll('{reason}', longest);
}

// The most room that a rejection needs in the notice slot, which starts at (24, 76), is 580 px wide and grows downward.
// The reason in the prompt has the same font and its lines are at most as wide as its label, so its characters are at
// most this wide. The notice must end above the action row.
function noticeBox(draw, text) {
  const reason = found(draw, paths.rallyReason);
  if (!reason?.text || !text || !extent(reason) || !(reason.height >= TextRow)) {
    return {violation: 'the prompt shows no reason to measure'};
  }
  const width = reason.width * Math.round(reason.height / TextRow) / reason.text.length;
  const lines = Math.ceil(width * text.length / 580);
  const bottom = 76 + 12 + lines * TextRow;
  return {characters: text.length, lines, bottom, violation: bottom > 640 ? 'the notice reaches y ' + bottom : null};
}
const TextRow = 24;

// Starts a run by the button of the menu. The audit file of the process holds older runs too, so the rows of this one
// begin behind them.
// `before` changes the settings of the run before it starts.
async function enter(state, peer, mode, before = null) {
  peer.auditFrom = 0;
  try { peer.auditFrom = base.auditRows(peer).length; }
  catch (error) { if (!/^CAMPAIGN_AUDIT_MISSING /.test(error.message)) throw error; }
  const first = await run.enter(state, peer, mode, before);
  await base.freshAudit(state, peer);
  if (peer.muted) await muteSound(state, peer, false);
  return first;
}

// The only pictures of the campaign rows: the settled view of the older driver on which no campaign surface covers
// anything. `rule` gives true or null for a good draw, and else false or a violation, which the error names. A picture
// in which only the interface counts can allow any `lagMs` of the figures.
async function shot(state, peer, label, rule, minimumFrame = 0, lagMs = PresentMs) {
  let why = null;
  if (lagMs === PresentMs) await present(peer, label + ' with figures of the present');
  try {
    return await solo.shot(state, peer, label, (row, draw) => {
      const late = behind(draw);
      const verdict = late > lagMs ? 'its figures are ' + late + ' ms behind' : uncovered(draw) ?? rule(row, draw);
      why = typeof verdict === 'string' ? verdict : verdict === false ? 'its state' : null;
      return why === null;
    }, minimumFrame);
  } catch (error) {
    if (why) error.message += ' (' + label + ': ' + why + ')';
    throw error;
  }
}

// A guest plays the states back on his own clock. When the row moves the host time in steps, his figures stay behind for
// about 1,000 pictures, so what he draws is then not what his record says. The host always draws the newest state. The
// wait asks for less than a picture allows, because the lag goes up and down by some pictures.
const [PresentMs, SettledMs, PresentLimitMs] = [600, 300, 60_000];
const behind = draw => {
  if (!draw.input.survivors?.Brief) return Infinity;
  const {now} = reading.of(draw.input);
  const shown = draw.input.campaign?.Crowd?.Elapsed;
  return Number.isFinite(now) && Number.isFinite(shown) ? now - shown : Infinity;
};
const present = (peer, label = 'figures of the present') => after(peer, (row, draw) => behind(draw) <= SettledMs, label,
  0, PresentLimitMs);

const picturePixels = (state, {image}) => eye.pixels(path.join(state.directory, image.path), image);

// The ways out of a run in a window. `resetRun` chooses between them by the surface that shows.
const windowIo = {
  row: peer => run.last(peer)?.input ?? null,
  async mainMenu(peer, state) {
    await run.focus(state, peer);
    await run.choose(state, peer, entry => entry.path === paths.defeatMenu);
  },
  async escape(peer, state) {
    await run.focus(state, peer);
    await run.tap(state, peer, key.escape);
  },
  leave: (peer, state) => run.menu(state, peer),
};

// ---------------------------------------------------------------------------------------------------------------
// Physical input.

const after = (peer, rule, label, before = run.last(peer).drawFrame, ...limit) => run.after(peer,
  draw => rule(draw.input, draw), label, before, ...limit);
const settled = (peer, count, label) => {
  const {drawFrame} = run.last(peer);
  return run.after(peer, draw => draw.drawFrame >= drawFrame + count, label);
};
const surface = peer => surfaceOf(run.last(peer)?.input);
const survivorOf = row => reading.of(row).brief.Survivor;

// Holds a key for a real time.
async function holdFor(state, peer, code, ms) {
  const from = run.last(peer).input.nowMilliseconds;
  await run.press(state, peer, code, true);
  try { await after(peer, row => row.nowMilliseconds >= from + ms, 'a key held for ' + ms + ' ms'); }
  finally { await run.press(state, peer, code, false); }
}

// Walks to a place with the key held. While the way is long the host time goes on in steps, and the last part runs in
// real time, so the survivor stops where he should. `options.done` ends the walk early.
const WalkSpeed = 3;
async function walk(state, peer, x, label, options = {}) {
  const {near = 1000, done = () => false, host = peer} = options;
  const from = reading(peer);
  const {Id, X} = from.brief.Survivor ?? {};
  if (!Id) throw new Error('CAMPAIGN_WALK ' + label + ' has no survivor');
  const direction = Math.sign(x - X);
  const place = () => {
    const now = reading(peer).brief.Survivor;
    if (now?.Id !== Id) throw new Error('CAMPAIGN_PLAYER_DIED on the way to ' + label);
    return now.X;
  };
  const arrived = () => done(reading(peer)) || direction * (place() - x) >= 0;
  if (direction === 0 || arrived()) return reading(peer);
  const limitMs = Math.abs(x - X) / WalkSpeed * 2 + 10_000;
  const code = direction < 0 ? key.left : key.right;
  await run.look(state, peer, code);
  await run.press(state, peer, code, true);
  try {
    while (!arrived()) {
      if (reading(peer).now - from.now > limitMs) throw new Error('CAMPAIGN_WALK ' + label + ' stopped at ' + place());
      const size = Math.min(near, Math.floor((Math.abs(x - place()) - SubunitsPerUnit) / WalkSpeed));
      if (size >= 100) {
        const {now} = reading.of(await pass(state, host, size, 'walk'));
        if (host !== peer) await after(peer, row => reading.of(row).now >= now, label + ' on a guest', 0);
      } else await settled(peer, 1, label);
    }
  } finally { await run.press(state, peer, code, false); }
  await seen(state, peer, row => row.direction === 0, label + ' stopped');
  return reading(peer);
}

// Each row fails by itself when its limit is over, so its reset runs and the next row starts. All waits of a row go
// through render.until or network.waitFor, and both ask the budget of the peers. The first error of the limit counts,
// also when a row goes on after a late picture. The input driver asks no budget, so a key can always be released.
// A wait reads its clock before it asks for the budget, so it can end a moment before the limit. This counts as the limit.
const LimitNearMs = 10;
function limitedRows(cases, limits) {
  return Object.fromEntries(Object.entries(cases).map(([id, body]) => [id, async (state, context) => {
    const end = performance.now() + limits[id];
    const over = label => new Error('CAMPAIGN_ROW_LIMIT ' + id + ' after ' + limits[id] / 1000 + ' s: ' + label);
    let first = null;
    const budget = (ms, label = 'a wait') => {
      const left = Math.ceil(end - performance.now());
      if (first || left <= 0) throw first ??= over(label);
      return Math.min(ms, left);
    };
    const peers = [...state.peers];
    for (const peer of peers) peer.budget = budget;
    try { return await body(state, context); }
    catch (error) { throw first ?? (performance.now() >= end - LimitNearMs ? over(error.message) : error); }
    finally { for (const peer of peers) delete peer.budget; }
  }]));
}

// Lets host time pass in steps until a state is there. Every single step ends, so without this limit a state that never
// comes would hold the desktop until the whole group is killed. `hopeless` names what no time can cure, and the row
// stops at once then.
async function passUntil(state, host, label, done, limitMs, {stepMs = 500, hopeless = () => null} = {}) {
  const from = reading(host).now;
  while (!await done()) {
    const why = hopeless();
    if (why) throw new Error('CAMPAIGN_HOPELESS ' + label + ': ' + why);
    const waited = reading(host).now - from;
    if (waited >= limitMs) throw new Error('CAMPAIGN_TIME ' + label + ' after ' + waited + ' ms of host time');
    await pass(state, host, stepMs, label);
  }
  return reading(host).now - from;
}

// Takes food out of the stash and puts it into quick slot 1, so that the key 1 has something to do.
async function foodInSlot(state, peer) {
  const Food = 'IT-08';
  await solo.openCamp(state, peer);
  const page = await solo.stashPage(state, peer, entry => entry.DefinitionId === Food, 'food');
  const stack = run.external(page.input).Rows.find(entry => entry.DefinitionId === Food);
  const carried = row => Object.entries(row.survivors.Views).filter(([scope]) => scope === 'own'
    || scope.startsWith('own.')).some(([, view]) => view.Rows.some(entry => entry.Id === stack.Id));
  await solo.quickWithdraw(state, peer, stack, carried, 'food out of the stash');
  await run.choose(state, peer, run.within('/CarriedStorage/', 'Item_' + stack.Id), 'right');
  await run.choose(state, peer, run.title('Assign to quick slot'));
  await run.choose(state, peer, run.title('Slot 1'));
  await run.committed(peer, row => run.own(row)?.Header.Quick.some(entry => entry.Slot === 1
    && entry.ItemId === stack.Id), 'food in quick slot 1');
  await solo.closeCamp(state, peer);
  return stack.Id;
}

// Opens the camp window on a tab, with at least this much carried money. The player walks to the main building first.
const {campContent, sitePanels} = solo;
async function campTab(state, peer, tab, amount = 0) {
  const row = () => run.last(peer).input;
  if (row().campWindow?.Open !== true) {
    if (row().campWindow?.AtMainBuilding !== true) {
      await walk(state, peer, survivorOf(row()).X > 0 ? 500 : -500, 'the main building',
        {done: view => view.row.campWindow?.AtMainBuilding === true});
    }
    await solo.openCamp(state, peer);
  }
  await solo.topUp(state, peer, amount, tab);
  if (row().campWindow.Tab !== tab) await solo.selectTab(state, peer, tab);
}

// One recruit by the button of the tab People. Returns his ID.
async function recruit(state, peer) {
  const known = new Set(unassigned(run.last(peer).input).map(entry => entry.Id));
  const clicked = await solo.activate(state, peer, campContent + 'RecruitButton');
  const added = row => unassigned(row).find(entry => !known.has(entry.Id) && entry.AtMainBuilding);
  return added((await run.committed(peer, row => !!added(row), 'a recruit at the fire', clicked)).input).Id;
}

// The roles of the next warriors when the stash must arm all of them. A guard goes on fetching arrows up to 60, and the
// stash of `camp-siege` holds 540, so a tenth archer could wait for his arrows for ever. A melee warrior comes instead.
const SiegeArchers = 9;
function supplied(view, warriors, count) {
  const roleOf = new Map(view.world.People.map(({Id, Role}) => [Id, Role]));
  let archers = warriors.filter(({SurvivorId}) => roleOf.get(SurvivorId) === 'warrior-archer').length;
  return base.nextRoles(view, warriors, Math.max(0, count - warriors.length))
    .map(role => role === 'warrior-archer' && ++archers > SiegeArchers ? 'melee-warrior' : role);
}

// Warriors by physical clicks in the camp window, until `count` of them have their weapons. The limit and the error
// name are those of the headless rows. A purchase takes real time, which is host time too.
const DefendersLimitMs = 180_000;
async function buyWarriors(state, peer, count, roles = null) {
  const content = base.campaignContent(state.root);
  const from = reading(peer).now;
  const audit = await base.freshAudit(state, peer);
  const missing = count - audit.Warriors.length;
  const wanted = roles ?? base.nextRoles(reading(peer), audit.Warriors, Math.max(0, missing));
  const limited = ready => {
    if (reading(peer).now - from > DefendersLimitMs) throw new Error('CAMPAIGN_DEFENDERS ' + ready + ' of ' + count);
  };
  const price = recruitPrice(content) + Math.max(0, ...wanted.map(role => rolePrice(content, role)));
  if (missing > 0) await campTab(state, peer, 'People', missing * price);
  for (let index = 0; index < missing; index++) {
    limited(audit.Warriors.length + index);
    const id = unassigned(run.last(peer).input).find(entry => entry.AtMainBuilding && entry.Activity === 'Idle')?.Id
      ?? await recruit(state, peer);
    await solo.jobTo(state, peer, id, wanted[index]);
  }
  if (missing > 0) await solo.closeCamp(state, peer);
  for (;;) {
    const names = (await base.freshAudit(state, peer)).Warriors.map(entry => entry.SurvivorId);
    const view = reading(peer);
    const ready = names.filter(id => base.armed(view, id, content));
    if (names.length >= count && ready.length === names.length) return {warriors: names, at: view.now};
    limited(ready.length);
    await pass(state, peer, 1000, 'defenders get their weapons');
  }
}

// Buys until the rally counts this many ready warriors. The survivor of a player counts for none. Limit, error name and
// numbers are those of `readySide`.
const ReadyLimitMs = 300_000;
async function readyWarriors(state, peer, rally, count) {
  const from = reading(peer).now;
  const Side = rally.startsWith('left') ? 'Left' : 'Right';
  for (;;) {
    const {Warriors, Orders} = await base.freshAudit(state, peer);
    const view = reading(peer);
    const {Ready, Stationed} = base.rallyOf(view.world, rally);
    if (Ready >= count) return {rally, ready: Ready, warriors: Warriors.length, at: view.now};
    if (view.now - from > ReadyLimitMs) throw new Error('CAMPAIGN_READY ' + Side + ' ' + Ready + ' of ' + count);
    const played = new Set(view.world.People.filter(entry => entry.ControllerSlot !== null).map(({Id}) => Id));
    const full = count + Warriors.filter(entry => entry.Side === Side && played.has(entry.SurvivorId)).length;
    const wanted = Math.max(Warriors.length, 2 * full - (Side === 'Left' ? 1 : 0));
    const target = wanted > Warriors.length ? wanted : Stationed < full && !Orders.length
      && Math.abs(Stationed - (Warriors.length - Stationed)) <= 1 ? wanted + 1 : wanted;
    if (target > Warriors.length) await buyWarriors(state, peer, target);
    else await pass(state, peer, 1000, 'the side gets ready');
  }
}

// Workers with a hammer, who do the works: survivors without a job, and recruits when there are too few of them.
async function buyWorkers(state, peer, count) {
  const content = base.campaignContent(state.root);
  await campTab(state, peer, 'People', count * (recruitPrice(content) + rolePrice(content, content.jobs.work.workerRole)));
  const known = unassigned(run.last(peer).input).length;
  for (let bought = 0; unassigned(run.last(peer).input).length < count; bought++) {
    if (bought >= count) throw new Error('CAMPAIGN_WORKERS ' + known + ' and ' + bought + ' bought are not ' + count);
    await recruit(state, peer);
  }
  const workers = await solo.crew(state, peer, count);
  await solo.closeCamp(state, peer);
  return workers;
}

// The barracks of a new camp, which has a place for its first six people only. A row that buys warriors there needs it.
async function buildBarracks(state, peer) {
  const {jobs} = base.campaignContent(state.root);
  await buyWorkers(state, peer, jobs.work.maximumWorkers);
  const work = await orderWork(state, peer, barracksId, 'camp-build', 1);
  await passUntil(state, peer, 'the barracks', () => base.siteOf(reading(peer).world, barracksId).State === 'Completed',
    BarracksMs);
  return work;
}
const BarracksMs = 90_000;

// One paid order: at the main building in the camp window, where the player also takes the money for what he orders
// next, else at the site itself.
async function orderWork(state, peer, id, kind, tier, next = 0) {
  const content = base.campaignContent(state.root);
  const {price} = tierOf(content, id.includes('.') ? id.split('.')[1] + '-' + tier : id + '-' + tier);
  if (id === 'main') await campTab(state, peer, 'Main', price + next);
  else {
    const X = siteX(content, id);
    // A rally point stands beside each first tower and, without a wall, behind the barracks. The key E asks then, and
    // the row of the site is chosen. The player stands behind a wall or a barracks and in front of a tower.
    await walk(state, peer, X + (id.includes('tower') ? 1 : -1) * Math.sign(X) * SubunitsPerUnit, id);
    await solo.openSite(state, peer, id);
  }
  const before = run.last(peer);
  const clicked = await solo.activate(state, peer, id === 'main' ? campContent + 'MainOrder_' + kind
    : sitePanels + 'SiteBody/SiteColumn/Order_' + kind);
  const done = await run.committed(peer, row => money(row) === money(before.input) - price, 'the order of ' + id,
    clicked);
  if (id === 'main') await solo.closeCamp(state, peer);
  else {
    await run.tap(state, peer, key.escape);
    await run.committed(peer, row => !row.campWindow?.Site, 'Escape closes the panel of ' + id, done.drawFrame);
  }
  return {Id: id, Kind: kind, at: reading.of(done.input).now, charged: price};
}

// One item of the open stash, into an equipment slot or, without one, into the carried storage. Returns its ID.
const slotNode = slot => run.named('equipment_' + slot);
const carriedRows = row => Object.entries(row.survivors.Views).filter(([scope]) => scope === 'own'
  || scope.startsWith('own.')).flatMap(([, view]) => view.Rows);
async function takeItem(state, peer, definition, slot = null) {
  const page = await solo.stashPage(state, peer, entry => entry.DefinitionId === definition, definition);
  const stack = run.external(page.input).Rows.find(entry => entry.DefinitionId === definition);
  if (slot) {
    await solo.dragItem(state, peer, await run.control(peer, run.within('/NearbyStorage/', 'Item_' + stack.Id)),
      await run.control(peer, slotNode(slot)));
    await run.committed(peer, row => inSlot(row, slot)?.Id === stack.Id, definition + ' in the slot ' + slot,
      page.drawFrame);
  } else {
    await solo.quickWithdraw(state, peer, stack, row => carriedRows(row).some(entry => entry.Id === stack.Id),
      definition + ' out of the stash');
  }
  return stack.Id;
}
const inSlot = (row, slot) => run.own(row)?.Rows.find(({Location}) => Location.Kind === 'equipment'
  && Location.Slot === slot) ?? null;

// Puts carried money into the stash until less than `below` is left. The player stands at the main building.
async function depositMoney(state, peer, below) {
  await solo.openCamp(state, peer);
  if (run.last(peer).input.campWindow.Tab !== 'Stash') await solo.selectTab(state, peer, 'Stash');
  while (money(run.last(peer).input) >= below) {
    const before = run.last(peer);
    const {Id, Quantity} = carriedRows(before.input).find(entry => entry.DefinitionId === 'IT-01');
    await run.press(state, peer, key.control, true);
    try { await run.choose(state, peer, run.within('/CarriedStorage/', 'Item_' + Id)); }
    finally { await run.press(state, peer, key.control, false); }
    await run.committed(peer, row => money(row) === money(before.input) - Quantity, 'the money goes into the stash',
      before.drawFrame);
  }
  await solo.closeCamp(state, peer);
}

// Empties a slot by the item menu: the item falls to the ground.
async function dropFrom(state, peer, slot) {
  const {Id} = inSlot(run.last(peer).input, slot);
  await run.choose(state, peer, slotNode(slot), 'right');
  await run.choose(state, peer, run.title('Drop'));
  await run.committed(peer, row => !inSlot(row, slot), 'the slot ' + slot + ' is empty');
  return Id;
}
async function openInventory(state, peer) {
  await run.tap(state, peer, key.inventory);
  return run.committed(peer, row => row.inventoryOpen && !!run.own(row), 'the inventory opens');
}
async function closeInventory(state, peer) {
  await run.choose(state, peer, run.named('CloseInventory'));
  return run.committed(peer, row => !row.inventoryOpen, 'the inventory closes');
}

// The place of a full shot at something `height` above the ground at `x`. The arrow follows the direction from the
// shoulder, so the pointer may lie nearer than the target: this scale keeps it inside the view up to 32 u.
const [ReleasePixel, ReleaseHeight, PointerScale] = [560, 1.6, 16];
function aimPoint(state, peer, x, height, scale = PointerScale) {
  const {combat} = base.campaignContent(state.root);
  const away = (x - reading(peer).brief.Survivor.X) / SubunitsPerUnit;
  return {x: 640 + away * scale,
    y: ReleasePixel - (aimHeight(Math.abs(away), height, combat) - ReleaseHeight) * scale};
}

// One arrow of the player: the button goes down, the bow draws to its end and the button goes up. Returns the receipt.
// The player of these runs holds the bow in the left hand, whose button is the right mouse button.
async function shoot(state, peer, x, height) {
  const point = aimPoint(state, peer, x, height);
  const mine = row => run.actor(row);
  const sequence = run.last(peer).input.runAction?.sequence ?? 0;
  await run.pointer(state, peer, point);
  await run.pointer(state, peer, point, 'right', true);
  try {
    await after(peer, row => mine(row)?.DrawUntil && reading.of(row).now >= mine(row).DrawUntil, 'the full draw');
  } finally { await run.pointer(state, peer, point, 'right', false); }
  const shot = await run.committed(peer, row => row.runAction?.kind === 'attack' && row.runAction.sequence > sequence,
    'the arrow leaves');
  assert.equal(shot.input.runAction.status, 'Accepted', 'the arrow');
  return reading.of(shot.input).now;
}

// Turns the sound off or on as a player does, on the page Sound of the in-run menu. The setting belongs to the process
// and not to the run, so `enter` turns the sound on again when a failed row could not.
async function muteSound(state, peer, wanted) {
  peer.muted = true;
  const {menu, reach, to, Enter} = menuKeys(state, peer);
  await reach(key.escape, now => now.Open && now.Page === 'Main', 'Escape opens the in-run menu');
  await to('Main', 'Sound');
  await reach(Enter, now => now.Page === 'Sound', 'the page Sound');
  if (menu().Muted !== wanted) {
    await to('Sound', 'Mute');
    await reach(Enter, now => now.Muted === wanted, 'the sound is ' + (wanted ? 'off' : 'on'));
  }
  for (let count = 0; menu().Open; count++) {
    if (count > 5) throw new Error('CAMPAIGN_MENU Escape does not leave ' + menu().Page);
    const {Page} = menu();
    await reach(key.escape, now => !now.Open || now.Page !== Page, 'Escape leaves the page ' + Page);
  }
  peer.muted = wanted;
}

// The keys of the in-run menu: `reach` presses one and waits for its effect, and `to` goes down to an entry.
function menuKeys(state, peer) {
  const menu = () => run.last(peer).input.runMenu;
  const reach = async (code, rule, label) => {
    const before = run.last(peer).drawFrame;
    await run.tap(state, peer, code);
    await after(peer, row => rule(row.runMenu), label, before);
  };
  const Enter = 13, Down = 40;
  const to = async (page, name) => {
    for (let count = 0; menu().Focused !== name; count++) {
      if (count > 12) throw new Error('CAMPAIGN_MENU ' + page + ' has no ' + name);
      const {Focused} = menu();
      await reach(Down, now => now.Focused !== Focused, 'Down leaves ' + Focused);
    }
  };
  return {menu, reach, to, Enter, Down};
}

// The rows of the controls page in their order, with the words of ControlCopy. The page scrolls, so one draw shows only
// some of them. A row counts when both of its fields are drawn from edge to edge.
const controlWords = Object.freeze({MoveLeft: 'Move left', MoveRight: 'Move right', Sprint: 'Sprint', Jump: 'Jump',
  RightHand: 'Right hand', LeftHand: 'Left hand', HeavyBlow: 'Heavy blow (hold + hand)', Shove: 'Shove',
  CancelShot: 'Cancel shot', Interact: 'Interact',
  Inventory: 'Inventory', Rotate: 'Rotate dragged item',
  QuickMove: 'Quick move (hold + click)', Split: 'Split stack (hold + drag)', Food1: 'Quick food 1',
  Food2: 'Quick food 2', Food3: 'Quick food 3', Food4: 'Quick food 4', Map: 'Expand / close map'});
const controlNames = Object.keys(controlWords);
const NoButton = /^[—…\s]*$/;
function wholeControlRows(draw) {
  const uncut = entry => !!entry && !!extent(entry) && within(edges(entry), extent(entry));
  return controlNames.flatMap(action => {
    const row = paths.controlRows + '/' + action + 'Row/Row/';
    const [name, ...fields] = ['Name', action + 'Primary', action + 'Secondary'].map(part => found(draw, row + part));
    return fields.every(uncut) ? [{action, name, first: fields[0]}] : [];
  });
}

// Together the pictures show every row of the page: its words, uncut, and the button in use, which the record of the
// menu also has. Reset and Back can be pressed in each of them.
function controlsShown(draws) {
  if (!draws.length) return 'no draw of the controls page';
  const seen = new Map();
  for (const draw of draws) {
    const {Page, Listening} = draw.input.runMenu ?? {};
    if (Page !== 'Controls' || Listening !== false) return 'the menu shows ' + Page + ' and not a resting Controls';
    const covered = reachable(draw, [paths.controlReset, paths.controlBack]);
    if (covered) return covered;
    for (const row of wholeControlRows(draw)) if (!seen.has(row.action)) seen.set(row.action, {...row, draw});
  }
  for (const action of controlNames) {
    const row = seen.get(action);
    if (!row) return 'no picture has the whole row of ' + action;
    if (row.name?.text !== controlWords[action] || row.name.clipped !== false || !extent(row.name)) {
      return 'the row of ' + action + ' says "' + row.name?.text + '" or cuts it';
    }
    if (!Number.isFinite(row.draw.input.runMenu.Bindings?.[action]?.[0])) return action + ' has no button in the record';
    if (NoButton.test(row.first.text ?? '')) return action + ' shows no button';
  }
  return null;
}

// The aim cross of FoundationCrosshair: two lines of seven pixels. In a picture they meet one pixel to the upper left of
// the pointer, and from there they reach two pixels up and left and four pixels down and right.
const CrossColour = [242, 237, 217];
function crossAt(picture, {x, y}) {
  const near = [-2, -1, 0, 1, 2];
  const line = [-2, -1, 0, 1, 2, 3, 4];
  const lit = (column, row) => alike(picture.at(column, row), CrossColour);
  const [left, top] = [Math.round(x), Math.round(y)];
  return near.some(across => near.some(down => {
    const [column, row] = [left + across, top + down];
    return line.every(step => lit(column + step, row) && lit(column, row + step))
      && ![[-2, -2], [2, -2], [-2, 2], [2, 2]].some(([one, other]) => lit(column + one, row + other));
  }));
}
// The victory card takes the pointer, so the cross is gone over it and comes back beside it.
function crossBesideCard(over, beside) {
  if (!crossAt(beside.picture, beside.point)) return 'the picture has no aim cross beside the card';
  return crossAt(over.picture, over.point) ? 'the aim cross is drawn on the card' : null;
}

// What a player owns and does in one record: his place, his fight, his stamina and every item he carries.
function ownFacts(row) {
  const own = reading.of(row).world?.Actors.find(actor => actor.Id === survivorOf(row)?.Id) ?? null;
  const items = Object.entries(row.survivors.Views).filter(([scope]) => scope === 'own' || scope.startsWith('own.'))
    .flatMap(([scope, view]) => view.Rows.map(entry => scope + ' ' + JSON.stringify(entry))).sort();
  return own && {X: own.X, StrikeAt: own.StrikeAt, DrawAt: own.DrawAt, Stamina: row.hud?.Stamina ?? null,
    Health: row.hud?.Health ?? null, Items: items, Request: row.runAction?.sequence ?? 0};
}

// Nothing of the player changed: he stands, no strike and no bow draw began, and stamina and items are the same.
const factShape = {X: 'number', Stamina: 'number', Items: maybeEmpty('text'), Request: 'number'};
const clickedOnly = judge({before: factShape, after: factShape}, ({before, after: later}) => {
  if (later.StrikeAt !== before.StrikeAt || later.DrawAt !== before.DrawAt) return 'an attack began';
  if (later.Stamina !== before.Stamina) return 'stamina went from ' + before.Stamina + ' to ' + later.Stamina;
  if (later.X !== before.X) return 'the player moved from ' + before.X + ' to ' + later.X;
  if (JSON.stringify(later.Items) !== JSON.stringify(before.Items)) return 'an item changed';
  return later.Request === before.Request ? null : 'a request was sent';
});

// A place in the carried storage that the card hides and that would take an item as it is now: the middle of the drawn
// cell for its upper left corner, with all its cells free and under the card. The place where the item is now is none.
function placeUnderCard(draw, id) {
  const card = extent(found(draw, paths.card) ?? {drawn: null});
  const item = carriedRows(draw.input).find(entry => entry.Id === id);
  if (!card || !item) return null;
  const {Width = item.FootprintWidth, Height = item.FootprintHeight, GridId, X, Y} = item.Location;
  for (const {Header, Rows} of Object.values(draw.input.survivors.Views)) {
    const grid = Header?.ContainerId;
    const board = visible(draw).find(entry => entry.path.endsWith('/CarriedStorage/Rows/Storages/Storage_' + grid
      + '/ItemCells'));
    if (!Number.isInteger(grid) || grid === id || !board || !extent(board)) continue;
    const {left, top} = edges(board);
    const pitch = board.width / Header.Width;
    for (let y = 0; y + Height <= Header.Height; y++) {
      for (let x = 0; x + Width <= Header.Width; x++) {
        const box = {left: left + x * pitch, top: top + y * pitch, right: left + (x + Width) * pitch,
          bottom: top + (y + Height) * pitch};
        const taken = Rows.some(({Id, Location: at}) => Id !== id && at.X < x + Width && x < at.X + at.Width
          && at.Y < y + Height && y < at.Y + at.Height);
        const here = grid === GridId && x === X && y === Y;
        if (taken || here || !within(box, card) || !within(box, extent(board))) continue;
        return {point: {x: box.left + pitch / 2, y: box.top + pitch / 2}, cell: cellText({GridId: grid, X: x, Y: y})};
      }
    }
  }
  return null;
}
const cellText = ({GridId, X, Y}) => 'storage ' + GridId + ' at ' + X + ',' + Y;
const cellOf = (row, id) => {
  const {Location} = carriedRows(row).find(entry => entry.Id === id) ?? {};
  return !Location ? 'nowhere' : Location.Kind === 'container' ? cellText(Location) : 'slot ' + Location.Slot;
};

// The same drag of an item, first onto the card and then without it. Only the second one moves the item, and that shows
// that the place was a right one all the time.
const dropKept = judge({cell: 'text', before: 'text', under: 'text', later: 'text'}, ({cell, before, under, later}) => {
  if (cell === before) return 'the item is at the place already';
  if (under !== before) return 'the item went to ' + under + ' under the card';
  return later === cell ? null : 'without the card the item is in ' + later + ' and not in ' + cell;
});

// The key E at a rally while a panel is open: no squad, no money, no request for a squad. In the open inventory E opens
// the things nearby, and the choice of a single one is a request too, which has nothing to do with the rally.
const RallyKinds = ['camp-assault', 'camp-recall'];
const rallyFacts = (row, rally) => {
  const {State, Order} = base.rallyOf(reading.of(row).world, rally);
  const sent = (row.runActions ?? [row.runAction]).filter(entry => RallyKinds.includes(entry?.kind));
  return {State, Order: Order ?? 'none', Money: money(row) ?? 0, Request: Math.max(0, ...sent.map(({sequence}) => sequence))};
};
const factsShape = {State: 'text', Order: 'text', Money: 'number', Request: 'number'};
const keyIgnored = judge({before: factsShape, after: factsShape}, ({before, after: later}) => {
  if (before.State !== 'None' || before.Order !== 'none') return 'a squad is out before the key';
  const other = Object.keys(factsShape).find(name => later[name] !== before[name]);
  return other ? other + ' went from ' + before[other] + ' to ' + later[other] : null;
});

// The pictures of the fall of a portal by the host time since its destruction. A slow PC makes fewer of them, but a
// person must still be able to see a jump between two pictures.
const [ClipPictures, ClipGapMs] = [20, 1000];
const clipSeen = judge({times: maybeEmpty('number')}, ({times}) => {
  if (times.length < ClipPictures) return 'only ' + times.length + ' pictures of the clip';
  const marks = [0, ...times, DestructionMs];
  const late = marks.findIndex((time, index) => index > 0 && time - marks[index - 1] > ClipGapMs);
  return late < 0 ? null : 'no picture from ' + marks[late - 1] + ' to ' + marks[late] + ' ms';
});

// What lies over what. The picture follows `z` and then the place among the children of the root, the mouse follows
// that place alone.
const drawsOver = (upper, lower) => upper.z > lower.z || upper.z === lower.z && upper.layer > lower.layer;
const middle = entry => ({x: (extent(entry).left + extent(entry).right) / 2,
  y: (extent(entry).top + extent(entry).bottom) / 2});
const holds = (entry, {x, y}) => {
  const box = extent(entry);
  return !!box && x > box.left && x < box.right && y > box.top && y < box.bottom;
};
const incomplete = entry => ['z', 'layer'].find(name => !Number.isFinite(entry[name]));

// The control that covers the middle of a button, or null. A child belongs to its button, and the damage tint takes no
// mouse.
function coveredBy(draw, button) {
  const point = middle(button);
  return visible(draw).find(entry => entry !== button && !entry.path.startsWith(button.path + '/')
    && layerOf(entry.path) !== paths.tint && layerOf(entry.path) !== layerOf(button.path) && holds(entry, point)
    && (drawsOver(entry, button) || entry.layer > button.layer)) ?? null;
}

// Every listed button can be pressed: it shows, works, lies inside the view and nothing lies over its middle.
function reachable(draw, names) {
  if (!names.length) return 'no button is asked for';
  for (const {name, entries} of named(draw, names)) {
    if (!entries.length) return name + ' does not show';
    for (const entry of entries) {
      const unknown = incomplete(entry);
      if (unknown) return entry.path + ' has no ' + unknown;
      if (entry.disabled) return entry.path + ' is disabled';
      if (!extent(entry) || !within(extent(entry), Screen)) return entry.path + ' leaves the view';
      const cover = coveredBy(draw, entry);
      if (cover) return cover.path + ' lies over ' + entry.path;
    }
  }
  return null;
}

// One surface lies over another one: they cross, and every crossing part of the lower one is drawn first. A name means
// the control and everything inside it.
function above(draw, upper, lower) {
  const parts = name => visible(draw).filter(entry => (entry.path === name || entry.path.startsWith(name + '/'))
    && extent(entry));
  const [over, under] = [parts(upper), parts(lower)];
  if (!over.length) return upper + ' does not show';
  const pairs = over.flatMap(top => under.filter(entry => crossing(extent(entry), extent(top)))
    .map(entry => [top, entry]));
  if (!pairs.length) return 'no part of ' + lower + ' lies under ' + upper;
  const unknown = pairs.flat().find(incomplete);
  if (unknown) return unknown.path + ' has no ' + incomplete(unknown);
  const wrong = pairs.find(([top, entry]) => !drawsOver(top, entry));
  return wrong ? wrong[1].path + ' is drawn over ' + wrong[0].path : null;
}

// The victory card over an open panel: it is drawn above it, its buttons take the mouse, and it leaves the tabs and the
// Close button of the panel free. The card of a guest has one button.
function cardAbove(draw, layer, buttons = [paths.cardContinue, paths.cardMenu]) {
  const verdict = above(draw, paths.card, layer) ?? reachable(draw, buttons);
  if (verdict) return verdict;
  const card = extent(found(draw, paths.card));
  const taken = visible(draw).find(entry => closers.test(entry.path) && extent(entry) && crossing(extent(entry), card));
  return taken ? 'the card covers ' + taken.path : null;
}

// While the defeat screen shows no key opens or changes anything.
const openFacts = row => ({Screen: row.campaign?.Outcome?.Screen === true, Inventory: row.inventoryOpen === true,
  Camp: row.campWindow?.Open === true, Site: row.campWindow?.Site ?? 'none', Map: row.campaign?.Map?.Open === true,
  Menu: row.runMenu?.Open === true, Money: money(row) ?? 0, Request: row.runAction?.sequence ?? 0});
const openShape = {Screen: 'flag', Inventory: 'flag', Camp: 'flag', Site: 'text', Map: 'flag',
  Menu: 'flag', Money: 'number', Request: 'number'};
const defeatTakesInput = judge({before: openShape, after: openShape}, ({before, after: later}) => {
  const open = ['Inventory', 'Camp', 'Map', 'Menu'].find(name => later[name]);
  if (open || later.Site !== 'none') return (open ?? 'Site') + ' is open';
  if (!before.Screen || !later.Screen) return 'the defeat screen does not show';
  return later.Money !== before.Money || later.Request !== before.Request ? 'a request was sent' : null;
});

// ---------------------------------------------------------------------------------------------------------------
// What only two players show.

// The list of the players at the upper right: a head line and one row for each of them. It leaves the slot of the
// notices and the place of the prompt free. Under a full screen it is transparent and the record still lists it.
const [NoticeSlot, PromptPlace] = [{left: 24, top: 76, right: 604, bottom: 172}, {left: 320, top: 140, right: 960,
  bottom: 308}];
const rosterRows = draw => visible(draw).filter(({path: name, text}) => /^Roster\/(?:Header|Player\d)$/.test(name) && text);
const rosterBottom = draw => Math.max(...rosterRows(draw).map(entry => extent(entry)?.bottom ?? Infinity));
function rosterFits(draw, count) {
  if (fullScreen(draw.input)) return 'a full screen lies over the roster';
  const rows = rosterRows(draw);
  const missing = ['Header', ...Array.from({length: count}, (_, index) => 'Player' + (index + 1))]
    .find(name => !rows.some(entry => entry.path === 'Roster/' + name));
  if (missing) return 'the roster has no ' + missing;
  if (rows.length !== count + 1) return 'the roster has ' + (rows.length - 1) + ' rows for ' + count + ' players';
  for (const [index, entry] of rows.entries()) {
    if (entry.clipped !== false || !extent(entry)) return entry.path + ' is cut';
    if (!within(extent(entry), Screen)) return entry.path + ' leaves the view';
    if (rows.slice(index + 1).some(other => crossing(extent(entry), extent(other)))) return entry.path + ' crosses a row';
    if (crossing(extent(entry), NoticeSlot)) return entry.path + ' lies in the slot of the notices';
    if (crossing(extent(entry), PromptPlace)) return entry.path + ' lies in the place of the prompt';
  }
  return null;
}

// The map of a player stays open while another window has the focus. The rows are the draws from the open map in front
// to the moment in which the window has its focus back.
const mapKept = judge([{Draw: 'number', Focused: 'flag', Open: 'flag'}], rows => {
  if (!rows[0].Focused || !rows.at(-1).Focused) return 'the draws do not begin and end with the focus';
  const lost = rows.findIndex(row => !row.Focused);
  if (lost < 0) return 'no draw without the focus';
  const shut = rows.find(row => !row.Open);
  if (shut) return 'the map is closed at ' + shut.Draw;
  const back = rows.findIndex((row, index) => index > lost && row.Focused);
  const again = rows.find((row, index) => index > back && !row.Focused);
  return again ? 'the focus goes a second time at ' + again.Draw : null;
});
const mapRow = draw => ({Draw: draw.drawFrame, Focused: draw.focused, Open: draw.input.campaign?.Map?.Open === true
  && !!found(draw, paths.map)});

// A refused Send: the prompt says why in one or two lines, and the money stays. The draws begin before the key.
function refusedInPrompt(draws, reason) {
  if (!(draws?.length >= 2)) return 'the draws do not span the key';
  const purse = money(draws[0].input);
  if (!Number.isFinite(purse)) return 'the first draw has no money';
  const wanted = copy('campaign.rally.send-failed', {reason: copy(reason)});
  if (found(draws[0], paths.rallyMessage)?.text === wanted) return 'the message shows before the key';
  const poorer = draws.find(draw => money(draw.input) !== purse);
  if (poorer) return 'the money goes from ' + purse + ' to ' + money(poorer.input);
  const told = draws.find(draw => found(draw, paths.rallyMessage)?.text === wanted);
  if (!told) return 'no draw says "' + wanted + '"';
  const {height, clipped} = found(told, paths.rallyMessage);
  if (clipped !== false || Math.round(height / TextRow) > 2) return 'the message does not fit into two lines';
  return textFits(told, [paths.rallyMessage, paths.rallyOffer]);
}

// The refusal of a player who has left the rally: the prompt is gone, and the notice slot has the whole text in one or
// two lines.
function refusedInSlot(draw, reason) {
  if (found(draw, paths.rally)) return 'the prompt still shows';
  const notice = found(draw, paths.rallyNotice);
  if (!notice) return 'the notice slot is empty';
  const wanted = copy('campaign.rally.recall-failed', {reason: copy(reason)});
  if (notice.text !== wanted) return 'the notice says "' + notice.text + '" and not "' + wanted + '"';
  if (notice.clipped !== false || !extent(notice)) return 'the notice is cut';
  const [box, TwoLines] = [edges(notice), 60];
  return within(box, {...NoticeSlot, bottom: NoticeSlot.top + TwoLines}) && box.left < NoticeSlot.left + 1
    && box.top < NoticeSlot.top + 1 ? null : 'the notice leaves its slot';
}

// The word of a refusal goes when the player leaves the rally. It would go by itself 6 s after it came (RallyPrompt), so
// a return after that time shows nothing.
const RefusalMs = 6000;
const wordGone = judge({toldAt: 'number', backAt: 'number', shows: 'flag'}, ({toldAt, backAt, shows}) => {
  const ms = backAt - toldAt;
  if (shows) return 'the old word shows again after ' + ms + ' ms';
  return ms > 0 && ms < RefusalMs ? null : 'the way took ' + ms + ' ms, and the word goes anyway after ' + RefusalMs;
});

// The card of a guest: he reads that only the host can go on, and he can only leave.
function guestCard(draw) {
  if (!found(draw, paths.card)) return 'the card does not show';
  if (found(draw, paths.cardContinue)) return 'the guest has a Continue button';
  if (!visible(draw).some(entry => entry.path.startsWith(paths.cardText)
    && entry.text === copy('campaign.victory.guest-note'))) return 'the card has no note for the guest';
  return textFits(draw, [paths.cardTitle, paths.cardText]) ?? reachable(draw, [paths.cardMenu]);
}

// The card and the card of a player who watches stand side by side.
const [SpectatorCard, TransferNotice] = ['SpectatorCard', 'ControlTransferred'];
function cardBesideSpectator(draw) {
  const card = found(draw, paths.card);
  if (!card) return 'the card does not show';
  const parts = visible(draw).filter(entry => entry.path.startsWith(SpectatorCard + '/') && extent(entry));
  if (!parts.length) return 'the card of the spectator does not show';
  const hit = parts.find(entry => crossing(edges(entry), edges(card)));
  return hit ? 'the card covers ' + hit.path : textFits(draw, [paths.cardTitle, paths.cardText]);
}

// While the notice of a new survivor shows, the card begins 8 px below it.
const [CardTop, Clearance] = [160, 8];
function cardBelowNotice(draw) {
  const [card, notice] = [found(draw, paths.card), found(draw, TransferNotice)];
  if (!card) return 'the card does not show';
  if (!notice) return 'the draw has no transfer notice';
  const wanted = Math.max(CardTop, Math.ceil(edges(notice).bottom) + Clearance);
  const {top} = edges(card);
  return Math.abs(top - wanted) <= 1 ? null : 'the card begins at y ' + top + ' and not at y ' + wanted;
}

// The map of a spectator gives the focus back to the button of his card that had it.
const spectatorChoice = draw => visible(draw).find(entry => entry.focused && entry.path.startsWith(SpectatorCard + '/'))
  ?.path ?? null;
function spectatorFocus(before, later) {
  const [had, has] = [before, later].map(spectatorChoice);
  if (!had) return 'no button of the spectator had the focus';
  if (found(later, paths.map)) return 'the map still shows';
  return has === had ? null : 'the focus went from ' + had + ' to ' + has;
}

module.exports = {
  cueRow, nightSound, behind, present, PresentMs, SettledMs, tokensSpread, playersOf, tokenPlaces, tokenMark, rosterFits,
  rosterBottom, mapKept, mapRow, refusedInPrompt, refusedInSlot, wordGone, RefusalMs, guestCard, cardBesideSpectator, cardBelowNotice,
  spectatorChoice, spectatorFocus,
  middle, above, reachable, cardAbove, openFacts, defeatTakesInput, paths, sources, eye, windowIo, MapKey,
  SubunitsPerUnit, Strip, Band, visible, found, extent, fullScreen, surface, survivorOf, pixelsOf, mapX, uncovered,
  textFits, markersOf, stripMarks, mapMarks, sideBySide, skyOf, skyRow, clickedOnly, ownFacts, placeUnderCard, cellOf,
  dropKept, rallyFacts, keyIgnored, clipSeen, DestructionMs,
  SplashMs, BurstMs, promptState, promptNames, promptFits, rallyCounts, warriorsCounted,
  takesKey, offersOf, stageLook, quietDestruction, arrivesAtNight, busiestSpan, frameTimes, crowdTimes, crowdDrawn, legPace, drawMark,
  drawsSince, drawRow, inView, zombiesInView, effectShows, fastFrames, prepareFrames, expandedText, prepareExpanded,
  longestRejection, noticeBox, enter, shot, picturePixels, after, settled, holdFor, walk, limitedRows, passUntil, foodInSlot, campTab,
  supplied, SiegeArchers, buyWarriors, readyWarriors, buyWorkers, buildBarracks, depositMoney, orderWork, takeItem, carriedRows, inSlot, dropFrom,
  slotNode, openInventory, closeInventory, aimPoint, shoot, muteSound, menuKeys, controlWords, controlNames,
  screenXOf, artOf, FlashMs, FlashSeenMs, flashSeen, flashOver, BeamFromMs, BeamUntilMs, beamRight, wholeControlRows, controlsShown, crossAt, crossBesideCard,
};
