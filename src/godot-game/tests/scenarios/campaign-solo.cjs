'use strict';

// The window rows of the zombie campaign for one player, group `campaign.solo`. Every key and every click is a physical
// one in the owned window. The judges, the control names and the physical helpers are in campaign-window.cjs, the
// reading of the running game and the steps of host time come from campaign-headless.cjs.

const assert = require('node:assert/strict');
const run = require('./survivors-rendered.cjs');
const {helpers: native} = require('./survivors-headless.cjs');
const {helpers: solo} = require('./camp-solo.cjs');
const {helpers: base} = require('./campaign-headless.cjs');
const window = require('./campaign-window.cjs');

const {key} = run;
const {campaignContent, clockEdges, passTo, reading, requireRule, resetRun, closeCampaign, stream} = base;
const {paths, MapKey, windowIo, enter, shot, found, extent, visible, after, walk, foodInSlot, ownFacts, clickedOnly,
  textFits, markersOf, sideBySide, skyOf, skyRow, picturePixels} = window;

const at = state => state.peers[0];
const started = state => { state.steps = []; return state.input.records.length; };
const mapOpen = draw => draw.input.campaign?.Map?.Open === true && !!found(draw, paths.map);
const textOf = (draw, name) => found(draw, name)?.text ?? null;

// Every marker of the record must be in the picture that was taken of the same draw.
function requireMarkers(state, picture, label) {
  requireRule('markersOf ' + label, markersOf(picture.draw, picturePixels(state, picture), picture.draw.input.campaign
    .Map));
}

async function closeMap(state, peer, code) {
  const before = run.last(peer).drawFrame;
  await run.tap(state, peer, code);
  return after(peer, (row, draw) => !mapOpen(draw), 'the map closes', before);
}
async function openMap(state, peer) {
  const before = run.last(peer).drawFrame;
  await run.tap(state, peer, MapKey);
  return after(peer, (row, draw) => mapOpen(draw), 'M opens the map', before);
}

// ---------------------------------------------------------------------------------------------------------------
// campaign.solo.map

const mapTexts = [paths.mapTitle, paths.mapNote, paths.portalName, paths.playerName, paths.legend];
const SunTimes = [60_000, 300_000, 560_000];

async function mapCase(state) {
  const peer = at(state), start = started(state);
  const content = campaignContent(state.root);
  const first = await enter(state, peer, 'camp-siege');
  const sky = stream(state, peer, null, skyRow);

  const rest = await shot(state, peer, 'campaign-map-rest', (row, draw) => row.campaign.Sky.Body === 'sun'
    && textFits(draw, [paths.clock, paths.hint]), first.drawFrame);
  const clocks = [];
  const from = rest.draw.input.nowMilliseconds;
  await after(peer, (row, draw) => {
    const text = textOf(draw, paths.clock);
    if (clocks.at(-1) !== text) clocks.push(text);
    return row.nowMilliseconds >= from + 3000;
  }, 'three seconds of the clock');
  assert.deepEqual(clocks, [textOf(rest.draw, paths.clock)], 'the clock text changes from second to second');

  await foodInSlot(state, peer);
  await walk(state, peer, 77_000, 'the place in front of the right portal');
  const known = map => map.Markers.filter(({Kind}) => Kind === 'portal').map(({Id}) => Id);
  const outside = await shot(state, peer, 'campaign-map-strip',
    row => known(row.campaign.Map).join() === 'right.portal.1');
  requireMarkers(state, outside, 'strip');
  const kinds = [...new Set(outside.draw.input.campaign.Map.Markers.map(({Kind}) => Kind))].sort();
  assert.deepEqual(kinds, ['border', 'camp', 'player', 'portal', 'tower', 'wall'], 'the kinds of the markers');

  const opened = await openMap(state, peer);
  const large = await shot(state, peer, 'campaign-map-open', (row, draw) => mapOpen(draw)
    && (textFits(draw, mapTexts) ?? sideBySide(row.campaign.Map, 'left.wall.1', 'left.tower.1')), opened.drawFrame - 1);
  requireMarkers(state, large, 'open map');
  const named = visible(large.draw).filter(entry => entry.path.startsWith(paths.portalName));
  assert.equal(named.length, 1, 'only the known portal has a name');

  // The world takes no input while the map is open.
  const before = ownFacts(run.last(peer).input);
  await window.holdFor(state, peer, key.right, 500);
  await run.click(state, peer, solo.emptyPoint(run.last(peer), {left: 620, top: 64, right: 940, bottom: 110}));
  await run.tap(state, peer, key.food1);
  await run.tap(state, peer, key.interact);
  await window.settled(peer, 20, 'the end of the four inputs');
  const later = run.last(peer);
  requireRule('clickedOnly', clickedOnly({before, after: ownFacts(later.input)}));
  assert(mapOpen(later) && !later.input.inventoryOpen && !later.input.campWindow?.Open, 'only the map stays open');
  const escaped = await closeMap(state, peer, key.escape);
  assert.equal(escaped.input.runMenu.Open, false, 'Escape closes the map alone');
  await openMap(state, peer);
  const closed = await closeMap(state, peer, MapKey);
  assert.equal(closed.input.runMenu.Open, false, 'M closes the map alone');

  const suns = [];
  for (const target of SunTimes) {
    if (reading(peer).now < target) await passTo(state, peer, target, clockEdges(content, target), {});
    suns.push(await shot(state, peer, 'campaign-map-sun-' + target / 1000, row => row.campaign.Sky.Body === 'sun',
      run.last(peer).drawFrame));
  }
  const rows = sky();
  sky.stop();
  requireRule('skyOf', skyOf(rows));
  const {X, Y} = suns.at(-1).draw.input.campaign.Sky;
  assert(X > 1150 && Y > 150, 'the evening sun stands near the edge of the view, not at ' + X);

  return run.finish(state, 'campaign.solo.map', [peer], start, {first: first.drawFrame, clock: clocks,
    markers: outside.draw.input.campaign.Map.Markers, portalName: extent(named[0]), facts: {before,
      after: ownFacts(later.input)}, suns: suns.map(({draw}) => draw.input.campaign.Sky), steps: state.steps},
  [rest, outside, large, ...suns]);
}

// ---------------------------------------------------------------------------------------------------------------
// Limits: the start values of the plan until each row has its first measured pass.

const sessionAllowanceMs = 120_000;
const resetAllowanceMs = 20_000;
const caseAllowanceMs = {
  'campaign.solo.map': 240_000,
};

function budgetMs(ids) {
  if (!Array.isArray(ids) || !ids.length) throw new Error('CAMPAIGN_BUDGET_SELECTION');
  return ids.reduce((total, id) => {
    if (!Object.hasOwn(caseAllowanceMs, id)) throw new Error('CAMPAIGN_BUDGET_CASE ' + id);
    return total + caseAllowanceMs[id] + resetAllowanceMs;
  }, sessionAllowanceMs);
}

module.exports = {
  open: context => run.open(context, ['solo']),
  reset: state => resetRun(state, state.peers, windowIo),
  close: state => closeCampaign(state, windowIo, run.close),
  budgetMs,
  cases: native.tracked({
    'campaign.solo.map': mapCase,
  }),
  helpers: {...window, openMap, closeMap, requireMarkers, caseAllowanceMs, sessionAllowanceMs, resetAllowanceMs},
};
