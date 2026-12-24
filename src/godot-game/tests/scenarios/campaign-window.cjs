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
const {helpers: base} = require('./campaign-headless.cjs');
const {pieces: {judge, maybeEmpty}} = require('./campaign-prohibitions.cjs');

const {key} = run;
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
  defeatMenu: 'DefeatScreen/MainMenu',
  clock: 'RunHud/ClockBackplate/Clock',
  hint: 'Hint',
  tint: 'DamageTint',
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
    Surface: ['DefeatScreen.cs', 'name: "Surface"'], NewRun: ['OutcomeButton.cs', 'NewRun,']},
  RunHud: {RunHud: ['HudRunScene.cs', '"RunHud"'], ClockBackplate: ['HudPaneVitals.cs', '"ClockBackplate"'],
    Clock: ['HudPaneVitals.cs', '"Clock"']},
  Hint: {Hint: ['Foundation.tscn', 'name="Hint"']},
  DamageTint: {DamageTint: ['HudRunScene.cs', '"DamageTint"']},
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
// the top and the bottom row. The open map may cover the world, and the victory card may cover the middle of a panel but no
// button that closes it and no tab. The defeat screen covers everything, so only its own controls are judged.
function uncovered(draw) {
  const shown = visible(draw);
  if (!draw?.input?.hud || !shown.length) return 'the draw has no HUD record or no controls';
  const mine = shown.filter(entry => surfaces.test(entry.path));
  const rootOf = name => mine.find(entry => entry.path === name);
  const lost = mine.find(entry => !rootOf(layerOf(entry.path)));
  if (lost) return lost.path + ' shows without the rectangle of its surface';
  if (rootOf(paths.defeat)) {
    if (rootOf(paths.strip)) return 'the strip shows under the defeat screen';
    const surface = found(draw, paths.defeatSurface);
    if (!surface) return 'the defeat screen has no surface';
    const out = mine.find(entry => /^DefeatScreen\/(?!Surface)/.test(entry.path) && extent(entry)
      && !within(extent(entry), edges(surface)));
    return out ? out.path + ' lies outside its surface' : null;
  }
  const full = fullScreen(draw.input);
  const under = full && [paths.strip, paths.map, paths.rally].find(rootOf);
  if (under) return under + ' shows under a full screen';
  if (!full && !rootOf(paths.strip)) return 'the strip is missing in play';
  if (!solo.actionRowUncovered(draw)) return 'the action row, the vitals or a band is covered';
  const kept = shown.filter(entry => delivered.test(entry.path) && extent(entry)
    && !(full && /^(?:Hint$|Roster\/)/.test(entry.path)));
  for (const root of mine.filter(entry => !entry.path.includes('/'))) {
    const others = root.path === paths.card ? [...kept, ...shown.filter(entry => closers.test(entry.path))]
      : [...kept, ...mine.filter(entry => entry !== root && !entry.path.includes('/') && entry.path !== paths.card)];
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
    const panel = layer === paths.defeat ? found(draw, paths.defeatSurface) : surfaces.test(entry.path)
      ? found(draw, layer) : null;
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
const drawnParts = {portal: 'portal-map', ruin: 'portal-map-ruin', camp: 'camp-map'};
let artParts = null;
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
      return [name, {width, height, dots}];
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
  const box = boxOf(Math.round(x - art.width * sizes.scale / 2), foot - art.height * sizes.scale,
    art.width * sizes.scale, art.height * sizes.scale);
  return {id: Id, x, box, dots: art.dots.flatMap(([column, row, colour]) => area(boxOf(box.left + column * sizes.scale,
    box.top + row * sizes.scale, sizes.scale, sizes.scale), colour))};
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
  const [[portal], lanes] = named(draw, [paths.portalName, paths.playerName]).map(({entries}) => entries);
  if (!lanes.length) return null;
  const [HeaderBottom, NamesTop, TextLine, Gap] = [46, 56, 24, 8];
  const top = portal ? edges(portal).bottom + Gap : picture.top + NamesTop + TextLine + Gap - HeaderBottom;
  const height = Math.min(...lanes.map(entry => edges(entry).top)) - Gap - top;
  const tokens = playersOf(draw, map).map(player => ({player, lane: lanes.find(({path: name}) => name
    === paths.playerName + player.id.slice('player-'.length))}));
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
// Entering, pictures and leaving.

// Starts a run by the button of the menu. The audit file of the process holds older runs too, so the rows of this one
// begin behind them.
async function enter(state, peer, mode) {
  peer.auditFrom = 0;
  try { peer.auditFrom = base.auditRows(peer).length; }
  catch (error) { if (!/^CAMPAIGN_AUDIT_MISSING /.test(error.message)) throw error; }
  const first = await run.enter(state, peer, mode);
  await base.freshAudit(state, peer);
  return first;
}

// The only pictures of the campaign rows: the settled view of the older driver on which no campaign surface covers
// anything. `rule` gives true or null for a good draw, and else false or a violation, which the error names.
async function shot(state, peer, label, rule, minimumFrame = 0) {
  let why = null;
  try {
    return await solo.shot(state, peer, label, (row, draw) => {
      const verdict = uncovered(draw) ?? rule(row, draw);
      why = typeof verdict === 'string' ? verdict : verdict === false ? 'its state' : null;
      return why === null;
    }, minimumFrame);
  } catch (error) {
    if (why) error.message += ' (' + label + ': ' + why + ')';
    throw error;
  }
}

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

const after = (peer, rule, label, before = run.last(peer).drawFrame) => run.after(peer, draw => rule(draw.input, draw),
  label, before);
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
      if (size >= 100) await pass(state, host, size, 'walk');
      else await settled(peer, 1, label);
    }
  } finally { await run.press(state, peer, code, false); }
  await seen(state, peer, row => row.direction === 0, label + ' stopped');
  return reading(peer);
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

module.exports = {
  paths, sources, eye, windowIo, MapKey, Strip, Band, visible, found, extent, fullScreen, surface, survivorOf,
  pixelsOf, mapX, uncovered, textFits, markersOf, stripMarks, mapMarks, sideBySide, skyOf, skyRow, clickedOnly,
  ownFacts, enter, shot, picturePixels, after, settled, holdFor, walk, foodInSlot,
};
