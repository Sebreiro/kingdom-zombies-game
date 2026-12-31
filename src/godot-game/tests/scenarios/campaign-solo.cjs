'use strict';

// The window rows of the zombie campaign for one player, group `campaign.solo`. Every key and every click is a physical
// one in the owned window. The judges, the control names and the physical helpers are in campaign-window.cjs, the
// reading of the running game and the steps of host time come from campaign-headless.cjs.

const assert = require('node:assert/strict');
const run = require('./survivors-rendered.cjs');
const {helpers: native} = require('./survivors-headless.cjs');
const {helpers: solo} = require('./camp-solo.cjs');
const {helpers: base} = require('./campaign-headless.cjs');
const {helpers: {siteX, money}} = require('./camp-headless.cjs');
const window = require('./campaign-window.cjs');

const {key, copy} = run;
const {campaignContent, clockEdges, passTo, fightTo, reading, requireRule, requireTime, resetRun, closeCampaign, stream,
  auditRows, portalHit, siteOf, waitWorks} = base;
const {paths, MapKey, windowIo, enter, shot, found, extent, visible, after, walk, foodInSlot, ownFacts, clickedOnly,
  textFits, markersOf, sideBySide, skyOf, skyRow, picturePixels, muteSound, buyWarriors, arrivesAtNight,
  drawMark, drawsSince, drawRow, busiestSpan, frameTimes, legPace, effectShows, promptState, takesKey, stageLook,
  cardAbove, above, quietDestruction, takeItem, inSlot, dropFrom, slotNode, openInventory, closeInventory} = window;

const at = state => state.peers[0];
const started = state => { [state.steps, state.earlierSteps] = [[], []]; return state.input.records.length; };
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

const mapTexts = [paths.mapTitle, paths.mapNote, paths.portalName, paths.ownName, paths.legend];
const SunTimes = [60_000, 300_000, 560_000];

async function mapCase(state) {
  const peer = at(state), start = started(state);
  const content = campaignContent(state.root);
  const first = await enter(state, peer, 'camp-siege');
  const sky = stream(state, peer, run.last(peer).input, skyRow);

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
      after: ownFacts(later.input)}, suns: suns.map(({draw}) => draw.input.campaign.Sky), steps: base.allSteps(state)},
  [rest, outside, large, ...suns]);
}

// ---------------------------------------------------------------------------------------------------------------
// campaign.solo.night

// The defenders of a portal answer a hit at most every 30,000 ms, and real time runs too, so hits on one portal are
// 30,500 ms apart. The zombies of a wave are the same in every run: the first wave of the far left portal brings
// a bloater, the one of the second left portal a spitter. The three first hits on the left side are timed so that their
// shamblers come to the wall together, 38 to 47 s after nightfall. Before nightfall warriors go out for loot and meet a
// crowd far from the wall, once here and once there, so a crowd of the evening is never the same. At nightfall the
// first of these zombies is still 80 u away. The spare hits come only while a kind is missing.
const [NightAt, WarnAt, NightEnd] = [1_500_000, 575_000, 1_690_000];
const nightHits = [
  {at: 1_366_000, id: 'left.portal.3'},
  {at: 1_366_000, id: 'right.portal.3', spare: true},
  {at: 1_396_500, id: 'left.portal.3', spare: true},
  {at: 1_396_500, id: 'right.portal.3', spare: true},
  {at: 1_426_000, id: 'left.portal.2'},
  {at: 1_427_000, id: 'left.portal.3', spare: true},
  {at: 1_427_000, id: 'right.portal.3', spare: true},
  {at: 1_486_000, id: 'left.portal.1'},
];
const LeaveSpittersAt = 1_585_000;
// The real time in which the crowd walks through the view.
const [CrowdFrom, CrowdUntil] = [1_525_000, 1_541_000];
const HitLateMs = 3500;
// Nine more archers: nobody more would get a bow. No more warriors with clubs, because those who live through the crowd
// walk up to 75 u out and kill the spitters there, far outside the view.
// The arrows of the stash are enough for nine archers with 60 each, and the three of the start have theirs: a guard
// fetches new ones only below 30. So the bows must be bought before the first fight.
const [NightWarriors, NightArchers] = [15, 9];
// From here the view reaches 8 u beyond the wall, and a spitter in front of it cannot reach the player.
const BehindWall = 4000;
// The bows behind the wall kill the walking zombies 9 to 11 u in front of it. From behind the wall the view ends just
// there. So for the crowd the player stands in front of the wall, where the view reaches 19 u beyond it. The spitters
// come later.
const BeforeWall = -3000;
const [WallFace, SpitterReach] = [26_000, 16_000];
const nightKinds = ['spitter', 'bloater'];

// The slow zombies of the audit rows with what is needed for the time of their arrival.
function slowZombies(content, rows) {
  const speeds = Object.fromEntries(content.zombies.archetypes.map(entry => [entry.archetypeId,
    entry.walkSpeedUnitsPerSecond]));
  const living = new Set(rows.at(-1).Zombies.map(zombie => zombie.Id));
  return base.spawnsOf(rows).filter(({Id, Archetype}) => living.has(Id) && nightKinds.includes(Archetype))
    .map(({Id, Archetype, SourceId, X, At}) => ({Id, Archetype, SourceId, At, Speed: speeds[Archetype],
      Way: (Math.abs(X) - WallFace - (Archetype === 'spitter' ? SpitterReach : 0)) / window.SubunitsPerUnit}));
}

async function nightCase(state) {
  const peer = at(state), start = started(state);
  const content = campaignContent(state.root);
  const first = await enter(state, peer, 'camp-siege');
  await muteSound(state, peer, true);
  try { return await mutedNight(state, peer, start, content, first); }
  finally {
    // The setting lives in the private user folder of this process. The first error stays the one that counts.
    if (window.surface(peer) !== 'screen') await muteSound(state, peer, false).catch(() => {});
  }
}

// Nobody goes out for a zombie that shoots at a wall from 13 to 16 u, so a wall of the first tier would fall before the
// pictures. Both walls get the third tier. So does the right tower, whose archers then shoot 28 u far: the player comes
// late to that side, and it must stand until then. On the left side the crowd must come near for the pictures.
async function strongWalls(state, peer) {
  const works = [];
  const Purse = 500;
  const order = async (id, kind, tier) => {
    works.push(await window.orderWork(state, peer, id, kind, tier, Purse));
  };
  const ready = () => waitWorks(state, peer, works, WarnAt - 30_000);
  await window.buyWorkers(state, peer, 6);
  await order('right.tower.1', 'camp-build', 1);
  const upgrades = [[2, ['left.wall.1', 'right.wall.1', 'right.tower.1']],
    [3, ['right.tower.1', 'right.wall.1', 'left.wall.1']]];
  for (const [tier, sites] of upgrades) {
    await order('main', 'camp-upgrade', tier);
    await ready();
    for (const id of sites) await order(id, 'camp-upgrade', tier);
    await ready();
  }
  return works;
}

// Two warnings that need no sound: an action that the camp refuses, and the clock of the evening. The third one, the
// red edge of a hit, is in the defeat row: here the player would have to stand in front of the wall for it.
async function refusedAction(state, peer) {
  await walk(state, peer, base.rallyOf(reading(peer).world, 'left.rally').X, 'the left rally');
  return shot(state, peer, 'campaign-night-blocked', (row, draw) => !row.campaign.Rally?.Reason ? false
    : promptState(draw, row.campaign.Rally) ?? textFits(draw, [paths.rallyReason, paths.rallyOffer]),
  run.last(peer).drawFrame);
}
const PictureLate = /changed before its image|stale draw|RENDERED_DEADLINE/;
async function eveningClock(state, peer) {
  const {campClock} = run.last(peer).input;
  const close = copy('campaign.clock.night-close', {day: campClock.Day, stage: campClock.Stage});
  assert(!/\d:\d\d/.test(close), 'the warning counts nothing down');
  return shot(state, peer, 'campaign-night-warning', (row, draw) => row.campClock.Warning === true
    && textOf(draw, paths.clock) === close && textFits(draw, [paths.clock]), run.last(peer).drawFrame);
}

// Hits the portals of the second day, and more of them while one of the slow kinds would not come in the night.
async function nightWaves(state, peer, content, edges) {
  const hits = [];
  const arrivals = () => arrivesAtNight(slowZombies(content, auditRows(peer)));
  const missing = () => nightKinds.filter(kind => !arrivals().some(zombie => zombie.Archetype === kind));
  for (const {at: when, id, spare} of nightHits) {
    await fightTo(state, peer, when, edges);
    if (spare && !missing().length) continue;
    const {at: hitAt} = await portalHit(state, peer, id, 1);
    hits.push({id, at: requireTime(hitAt, when, when + HitLateMs, 'the hit on ' + id)});
  }
  if (missing().length) throw new Error('CAMPAIGN_NIGHT_KIND_MISSING ' + missing().join());
  return {hits, arrivals};
}

// Takes the pictures of the night in real time, each as soon as the view shows its subject. An effect can be over
// before its picture is taken; then the next one gets it. `saved` holds the draws whose time a picture has spoiled.
function nightWatch(state, peer, content) {
  const now = () => reading(peer).now;
  const bloaters = new Set(base.spawnsOf(auditRows(peer)).filter(({Archetype}) => Archetype === 'bloater')
    .map(({Id}) => Id));
  const stainMs = content.zombies.bloater.lifetimeSeconds * 1000;
  const effect = kind => draw => effectShows(draw, kind, bloaters, stainMs);
  const wanted = {
    crowd: draw => window.crowdDrawn(draw) === null,
    spit: effect('Spits'),
    splash: effect('Splashes'),
    burst: effect('Bursts'),
    stain: effect('Stains'),
  };
  const [pictures, saved] = [{}, new Set()];
  const open = () => Object.keys(wanted).filter(name => !pictures[name]);
  const shows = (draw, name) => reading.of(draw.input).world?.Clock.Night === true
    && reading.of(draw.input).now >= NightAt && wanted[name](draw);
  const take = async name => {
    try {
      pictures[name] = await shot(state, peer, 'campaign-night-' + name, (row, draw) => shows(draw, name));
    } catch (error) {
      if (!PictureLate.test(error.message)) throw error;
    }
    const {drawFrame} = pictures[name]?.draw ?? run.last(peer);
    for (let frame = drawFrame - 1; frame <= drawFrame + 6; frame++) saved.add(frame);
  };
  // In front of the wall the watch ends when the player is hurt. Behind it no spitter can reach him.
  const watch = async (until, names = open, safe = false) => {
    const hurt = draw => !safe && draw.input.hud?.Health < 50;
    while (now() < until && names().length && !hurt(run.last(peer))) {
      const seen = await run.after(peer, draw => reading.of(draw.input).now >= until || hurt(draw)
        || names().some(name => shows(draw, name)), 'the effects of the night', 0, until - now() + 10_000);
      const name = names().find(entry => shows(seen, entry));
      if (name) await take(name);
    }
  };
  return {pictures, saved, open, watch};
}

async function mutedNight(state, peer, start, content, first) {
  const edges = clockEdges(content, NightEnd);
  const now = () => reading(peer).now;
  const refused = await refusedAction(state, peer);
  const camped = await buyWarriors(state, peer, NightWarriors, Array(NightArchers).fill('warrior-archer'));
  const works = await strongWalls(state, peer);
  let side = 'left';
  const wall = () => siteOf(reading(peer).world, side + '.wall.1').X;
  const behind = way => walk(state, peer, wall() + (side === 'left' ? way : -way),
    way + ' behind the ' + side + ' wall');
  await behind(BeforeWall);
  await fightTo(state, peer, WarnAt, edges);
  const warned = await eveningClock(state, peer);

  // Five seconds of the evening at the wall without a zombie, for the comparison with the night.
  const mark = drawMark(peer);
  const quiet = now();
  await after(peer, row => reading.of(row).now >= quiet + 5200, 'five seconds of the evening');
  const evening = frameTimes(drawsSince(peer, mark, drawRow), quiet, quiet + 5000);
  assert.equal(evening.zombies, 0, 'no zombie stands in the evening view');
  await walk(state, peer, -4000, 'the fire');

  const {hits, arrivals} = await nightWaves(state, peer, content, edges);
  const [heardFrom, known] = [drawMark(peer), run.last(peer).input.campCues ?? []];
  await fightTo(state, peer, NightAt - 1000, edges);
  const dark = await after(peer, row => reading.of(row).now >= NightAt + 500, 'nightfall', 0);
  const cues = (dark.input.campCues ?? []).filter(cue => !known.includes(cue));
  requireRule('nightSound', window.nightSound(drawsSince(peer, heardFrom, window.cueRow), known, NightAt));
  await behind(BeforeWall);
  await fightTo(state, peer, CrowdFrom, edges);
  const {pictures, saved, open, watch} = nightWatch(state, peer, content);
  const nightMark = drawMark(peer);
  await watch(CrowdUntil);
  // The watch ends early when it has all pictures or when the player is hurt, and then he goes behind the wall.
  if (run.last(peer).input.hud?.Health < 50) await behind(BehindWall);
  await after(peer, row => reading.of(row).now >= CrowdUntil, 'the crowd at the wall', 0,
    Math.max(0, CrowdUntil - now()) + 10_000);
  if (!pictures.crowd) throw new Error('CAMPAIGN_VIEW_EMPTY ' + window.crowdDrawn(run.last(peer)));
  // The game goes on while the script reads these draws, for some seconds on a slow computer or with many pictures. The
  // zombies kill a player who stands in front of the wall for so long, so he goes behind it first.
  await behind(BehindWall);
  const nightDraws = drawsSince(peer, nightMark, drawRow);
  const span = busiestSpan(nightDraws, CrowdFrom, CrowdUntil, 10_000);
  const crowded = window.crowdTimes(nightDraws, ...span, saved);
  const legs = legPace(nightDraws, ...span);

  // A spitter of this side comes after the crowd and spits over the wall. After that there is time to go to the wall of
  // the bloater.
  await watch(LeaveSpittersAt, () => ['spit', 'splash'].filter(name => open().includes(name)));

  // Then the later arrivals that can bring a missing effect, each at its wall, those on the side of the bloater first,
  // so the player walks once. A fight on the way can make a spitter late. So when nobody else comes, the player goes
  // back to one that stands at a wall and spits.
  const brings = {spitter: ['spit', 'splash'], bloater: ['burst', 'stain']};
  const tried = new Set();
  const useful = ({Id, Archetype}) => !tried.has(Id) && brings[Archetype].some(name => open().includes(name));
  for (;;) {
    const coming = arrivals().filter(zombie => useful(zombie) && zombie.Arrival > now() + 3000);
    const sideOf = zombie => zombie?.SourceId.split('.')[0];
    const last = sideOf(coming.find(({Archetype}) => Archetype === 'bloater'));
    let next = coming.find(zombie => sideOf(zombie) === last) ?? coming[0];
    if (!next) {
      tried.clear();
      next = arrivals().find(zombie => useful(zombie) && zombie.Archetype === 'spitter');
      if (next) next.Arrival = now() + 10_000;
    }
    if (!next || next.Arrival > NightEnd - 20_000) break;
    tried.add(next.Id);
    const other = sideOf(next);
    if (other !== side) {
      side = other;
      await walk(state, peer, 0, 'the fire');
    }
    // The archers of a tower hit a bloater from 28 u on, so it dies far in front of the wall. The player goes 5 u out
    // when it comes near, and the view reaches that far. A spitter hits him there, so he waits behind the wall before,
    // and he goes back when he is hurt. The rest of the way of the bloater is in the view from there too.
    const bloater = next.Archetype === 'bloater';
    await behind(BehindWall);
    await fightTo(state, peer, next.Arrival - (bloater ? 24_000 : 8000), edges, {near: 1000, close: 500});
    const wanted = () => brings[next.Archetype].filter(name => open().includes(name));
    if (bloater && run.last(peer).input.hud?.Health >= 50) {
      await behind(-5000);
      await watch(next.Arrival + 20_000, wanted);
    }
    await behind(BehindWall);
    await watch(next.Arrival + 20_000, wanted, true);
  }
  if (open().length) throw new Error('CAMPAIGN_EFFECT_MISSING ' + open().join());
  requireTime(now(), NightAt, NightEnd, 'the end of the night row');

  const warnings = {nightWarning: warned, nightClock: pictures.crowd, blockedAction: refused};
  return run.finish(state, 'campaign.solo.night', [peer], start, {first: first.drawFrame, warriors: camped, works, hits,
    fastFrames: window.fastFrames(), cues, evening, crowded, legs, warnings: Object.fromEntries(Object.entries(warnings)
      .map(([name, {image}]) => [name, image.path])), steps: base.allSteps(state)}, [warned, refused,
    ...Object.values(pictures)]);
}

// ---------------------------------------------------------------------------------------------------------------
// campaign.solo.portal

const target = 'right.portal.1';
const [LeftHand, RightHand] = ['left-hand', 'right-hand'];
const Item = {arrows: 'IT-02', club: 'IT-04', bow: 'IT-07'};

// The stash gives the bow and the arrows into the hands and the club into the carried storage.
async function bowAndClub(state, peer) {
  await solo.openCamp(state, peer);
  await solo.equipBag(state, peer);
  await takeItem(state, peer, Item.bow, LeftHand);
  await takeItem(state, peer, Item.arrows, RightHand);
  const club = await takeItem(state, peer, Item.club);
  await solo.closeCamp(state, peer);
  return club;
}

// A club beside a bow or arrows blocks every attack, so both fall to the ground before the club goes into the hand.
async function clubInHand(state, peer, club) {
  await openInventory(state, peer);
  await dropFrom(state, peer, LeftHand);
  await dropFrom(state, peer, RightHand);
  await solo.dragItem(state, peer, await run.control(peer, run.within('/CarriedStorage/', 'Item_' + club)),
    await run.control(peer, slotNode(LeftHand)));
  await run.committed(peer, row => inSlot(row, LeftHand)?.Id === club, 'the club in the hand');
  await closeInventory(state, peer);
}

// The defenders walk to the wall and die there. Nobody is left when the player goes back to the portal.
async function untilCalm(state, peer, limitMs) {
  const from = reading(peer).now;
  for (;;) {
    const {Zombies} = await fightTo(state, peer, reading(peer).now + 1000);
    if (!Zombies.length && reading(peer).now > from + 15_000) return;
    if (reading(peer).now > from + limitMs) throw new Error('CAMPAIGN_CALM ' + Zombies.length + ' zombies live');
  }
}

// One picture for each 200 ms of real time from the lethal hit to the end of the clip.
const [ClipStepMs, ClipMs] = [200, window.DestructionMs];
async function followClip(state, peer, at) {
  const pictures = [];
  let last = 0;
  for (;;) {
    const ready = await after(peer, row => row.nowMilliseconds >= last + ClipStepMs, 'the next picture of the clip', 0);
    if (reading.of(ready.input).now >= at + ClipMs) return pictures;
    last = ready.input.nowMilliseconds;
    try {
      pictures.push(await shot(state, peer, 'campaign-portal-clip', (row, draw) => stageLook(draw, target),
        ready.drawFrame));
    } catch (error) {
      if (!/changed before its image|stale draw/.test(error.message)) throw error;
    }
  }
}

async function portalCase(state) {
  const peer = at(state), start = started(state);
  const content = campaignContent(state.root);
  const first = await enter(state, peer, 'camp');
  const club = await bowAndClub(state, peer);
  const barracks = await window.buildBarracks(state, peer);
  const warriors = await buyWarriors(state, peer, 8);
  const damageOf = attack => content.combat.attacks.find(({attackId}) => attackId === attack).damage;
  const now = () => reading(peer).now;
  const portal = () => base.portalOf(reading(peer).world, target);
  const X = siteX(content, target);
  const look = (label, stage) => shot(state, peer, 'campaign-portal-' + label, (row, draw) => stageLook(draw, target)
    ?? (row.campaign.Portal.find(({Id}) => Id === target).Stage === stage ? null : 'not yet ' + stage),
  run.last(peer).drawFrame);
  // A blow or an arrow on a portal: the health falls by its damage, and no notice appears.
  const strike = async (attack, act) => {
    const [health, quiet, from] = [portal().Health, base.quietRow(run.last(peer).input), run.last(peer).drawFrame];
    await act();
    await after(peer, () => portal().Health < health, attack + ' lands', from);
    assert.equal(portal().Health, health - damageOf(attack), attack + ' lands once');
    const answer = base.quietRow(run.last(peer).input);
    assert.deepEqual([answer.notices, answer.hud], [quiet.notices, quiet.hud], attack + ' gives no notice');
    return {attack, at: now(), before: health, after: portal().Health};
  };

  // One arrow from 20 u, then the way home with the defenders behind.
  await walk(state, peer, X - 4000, 'the place in front of the portal');
  const intact = await look('intact', 'Intact');
  const {Maximum} = portal();
  await walk(state, peer, X - 20_000, 'twenty units before the portal');
  const blows = [await strike('weapon.bow', () => window.shoot(state, peer, X, 2))];
  await walk(state, peer, 0, 'the fire');
  await clubInHand(state, peer, club);
  await untilCalm(state, peer, 150_000);

  // The face of the portal is 1 u in front of its middle and stops the player; a club reaches 1.4 u. The next defenders
  // come 2,000 ms after the blow, so the pictures of the damage and the lethal hit follow at once.
  await walk(state, peer, X - 1700, 'the reach of a club');
  const own = reading(peer).brief.Survivor.X;
  // The club is in the left hand, whose button is the right mouse button.
  blows.push(await strike('weapon.club', () => run.click(state, peer, window.aimPoint(state, peer, X, 1.6, 40),
    'right')));
  const steps = [intact];
  for (const [label, share, stage] of [['damaged', 0.75, 'Damaged'], ['badly', 0.4, 'BadlyDamaged'],
    ['last', 0.2, 'BadlyDamaged']]) {
    await portalHit(state, peer, target, portal().Health - Maximum * share);
    steps.push(await look(label, stage));
  }
  // The file of the process also holds the rows before this one, so the span begins at the newest record.
  const rows = stream(state, peer, run.last(peer).input, row => ({...base.quietRow(row),
    stage: row.campaign?.Portal?.find(({Id}) => Id === target)?.Stage ?? 'none'}));
  const watched = reading(peer).now;
  await after(peer, row => reading.of(row).now >= watched + 200, 'the portal before the lethal hit');
  const lethal = await portalHit(state, peer, target, portal().Health);
  const destroyedAt = portal().DestroyedAt;
  const clip = await followClip(state, peer, destroyedAt);
  const clipTimes = clip.map(({draw}) => reading.of(draw.input).now - destroyedAt);
  requireRule('clipSeen', window.clipSeen({times: clipTimes}));
  const ruin = await look('ruin', 'Ruin');
  requireRule('quietDestruction', quietDestruction({at: destroyedAt, rows: rows()}));
  rows.stop();
  requireMarkers(state, ruin, 'ruin');

  // The way through is open.
  await walk(state, peer, X + 6000, 'the gap');
  const beyond = await shot(state, peer, 'campaign-portal-beyond', row => window.survivorOf(row).X > X + 4000,
    run.last(peer).drawFrame);
  return run.finish(state, 'campaign.solo.portal', [peer], start, {first: first.drawFrame, barracks, warriors, blows, own,
    destroyedAt, clip: clipTimes, steps: base.allSteps(state)},
  [...steps, ...clip, ruin, beyond]);
}

// ---------------------------------------------------------------------------------------------------------------
// campaign.solo.rally

const [Rally, FirstPortal, SquadSize] = ['left.rally', 'left.portal.1', 8];
// How long the squad and the workers may take in host time.
const [WorkBeginsMs, SquadLeavesMs, SquadReturnsMs, DefendersComeMs] = [60_000, 60_000, 120_000, 60_000];
// The squad needs as long for its way home as its farthest member was outside. At 3 u a second this leaves a second for
// the picture of the return.
const RecallOutside = 3000;

async function rallyCase(state) {
  const peer = at(state), start = started(state);
  const first = await enter(state, peer, 'camp-siege');
  const {X} = base.rallyOf(reading(peer).world, Rally);
  const toRally = () => walk(state, peer, X, 'the left rally');
  const offer = () => run.last(peer).input.campaign.Rally;
  // One picture of the prompt in a state.
  const prompt = (label, rule) => shot(state, peer, 'campaign-rally-' + label, (row, draw) => {
    const {Rally: rally} = row.campaign;
    return !!rally && !!rule(rally, draw) && window.promptFits(draw, rally);
  }, run.last(peer).drawFrame);
  const blocked = (label, reason) => prompt(label, rally => rally.Reason === reason);

  // The reasons, in the order of the contract. The first picture also has an item and a site in work on the ground.
  const seven = await window.readyWarriors(state, peer, Rally, SquadSize - 1);
  assert.equal(seven.ready, SquadSize - 1, 'exactly seven are ready');
  const food = await foodInSlot(state, peer);
  await window.buyWorkers(state, peer, 2);
  const works = [await window.orderWork(state, peer, 'main', 'camp-upgrade', 2, 100)];
  await waitWorks(state, peer, works, 400_000);
  works.push(await window.orderWork(state, peer, 'left.wall.1', 'camp-upgrade', 2));
  await toRally();
  await openInventory(state, peer);
  await run.choose(state, peer, run.within('/CarriedStorage/', 'Item_' + food), 'right');
  await run.choose(state, peer, run.title('Drop'));
  await run.committed(peer, row => !window.carriedRows(row).some(({Id}) => Id === food), 'the food lies on the ground');
  await closeInventory(state, peer);
  const inWork = row => row.campWorldCues?.Visible.includes('Work:left.wall.1');
  await window.passUntil(state, peer, 'the work begins', () => inWork(run.last(peer).input), WorkBeginsMs,
    {hopeless: () => siteOf(reading(peer).world, 'left.wall.1').Order === null ? 'the wall is ready' : null});
  const reasons = {target: await prompt('no-target', (rally, draw) => rally.Reason === 'campaign.rally.blocked.target'
    && inWork(draw.input))};
  await walk(state, peer, -76_500, 'the first left portal');
  await after(peer, () => base.rallyOf(reading(peer).world, Rally).Next === FirstPortal, 'the portal is known', 0);
  await toRally();
  reasons.ready = await blocked('not-ready', 'campaign.rally.blocked.ready');
  const eight = await window.readyWarriors(state, peer, Rally, SquadSize);
  await walk(state, peer, 0, 'the main building',
    {done: () => run.last(peer).input.campWindow?.AtMainBuilding === true});
  await window.depositMoney(state, peer, offer()?.Price ?? 25);
  await toRally();
  reasons.money = await blocked('no-money', 'camp.money.need');
  await window.campTab(state, peer, 'Stash', 25);
  await solo.closeCamp(state, peer);
  await toRally();

  // The open inventory hides the prompt. The key E then opens the things nearby and sends no squad.
  const ready = await prompt('ready', (rally, draw) => takesKey(draw));
  const carried = () => money(run.last(peer).input);
  const purse = carried();
  await openInventory(state, peer);
  await after(peer, (row, draw) => !found(draw, paths.rally), 'the inventory hides the prompt', 0);
  const covered = {before: window.rallyFacts(run.last(peer).input, Rally)};
  await run.tap(state, peer, key.interact);
  await window.settled(peer, 20, 'the end of the key');
  covered.after = window.rallyFacts(run.last(peer).input, Rally);
  requireRule('keyIgnored', window.keyIgnored(covered));
  if (run.last(peer).input.inventoryOpen) await closeInventory(state, peer);
  await after(peer, (row, draw) => takesKey(draw), 'the prompt is back', 0);

  // One squad out: the offer changes to the recall and cannot be used for a second. The tower is in reach too, so E
  // opens the list each time, and within this second Enter does nothing on the row of the rally.
  const sent = drawMark(peer);
  const press = () => run.useTarget(state, peer, 'Rally', Rally);
  const rowOf = draw => draw.input.campaign.Targets.Rows.find(row => row.Kind === 'Rally' && row.Id === Rally);
  await press();
  await after(peer, () => offer()?.State === 'Out', 'the squad goes', 0);
  assert.equal(carried(), purse - ready.draw.input.campaign.Rally.Price, 'the price of the squad');
  const wait = copy('campaign.rally.recall-wait');
  const asked = run.last(peer).input.runAction?.sequence;
  const waits = await run.openTargets(state, peer);
  assert.deepEqual([rowOf(waits)?.Enabled, rowOf(waits)?.Text, waits.input.campaign.Targets.Focus], [false, wait, 0],
    'the recall waits in the first second');
  await run.tap(state, peer, key.enter);
  const usable = await after(peer, (row, draw) => rowOf(draw)?.Enabled === true, 'the recall can be used', 0);
  assert.deepEqual([offer().State, usable.input.runAction?.sequence], ['Out', asked],
    'E and Enter in the first second do nothing');
  await run.tap(state, peer, key.escape);
  await after(peer, row => !row.campaign.Targets.Open && !row.runMenu.Open, 'Escape closes only the list', 0);
  const out = await prompt('out', (rally, draw) => rally.State === 'Out' && textOf(draw, paths.rallyOffer) === wait);
  const {Orders: [order]} = await base.freshAudit(state, peer);
  const beyond = () => reading(peer).world.Actors.some(({Id, X: x}) => order.Members.includes(Id)
    && x < reading(peer).world.CampLeft - RecallOutside);
  await window.passUntil(state, peer, 'a member leaves the camp', beyond, SquadLeavesMs, {stepMs: 200});
  await after(peer, (row, draw) => takesKey(draw), 'the recall can still be used', 0);
  const recall = await prompt('recall', (rally, draw) => rally.State === 'Out' && takesKey(draw));
  await press();
  const returning = await prompt('returning', rally => rally.State === 'Returning' && rally.OnTheWay > 0);
  await window.passUntil(state, peer, 'the way home', () => base.rallyOf(reading(peer).world, Rally).State === 'None',
    SquadReturnsMs);
  requireRule('warriorsCounted', window.warriorsCounted([window.rallyCounts(ready.draw),
    ...drawsSince(peer, sent, window.rallyCounts)]));

  // Away from the rally the prompt goes, and E opens the camp window at the main building only.
  assert.notEqual(run.last(peer).input.campWindow?.Open, true, 'E opens no camp window at a rally');
  await walk(state, peer, 0, 'the main building',
    {done: () => run.last(peer).input.campWindow?.AtMainBuilding === true});
  await after(peer, (row, draw) => !found(draw, paths.rally), 'the prompt goes away', 0);
  await run.useTarget(state, peer, 'Camp', 'main');
  const camped = await shot(state, peer, 'campaign-rally-camp', row => row.campWindow?.Open === true, run.last(peer)
    .drawFrame);
  await solo.closeCamp(state, peer);
  const left = await leftPortal(state, peer);
  return run.finish(state, 'campaign.solo.rally', [peer], start, {first: first.drawFrame, seven, eight, works, covered,
    hits: left.hits, destroyedAt: left.destroyedAt,
    order, usable: usable.drawFrame, prompts: [...Object.values(reasons), ready, out, recall, returning].map(({draw}) =>
      draw.input.campaign.Rally), steps: base.allSteps(state)}, [...Object.values(reasons), ready, out, recall,
    returning, camped, ...left.pictures]);
}

// The first left portal, seen from the side of the camp: the flash of a hit, the beam and the ruin. It falls here and not
// in the row of the right one: after that one falls, this one sends zombies, and they would meet the player on his way.
// The hits and the destruction follow at once, because the defenders come 2,000 ms after the first hit.
const [FlashTries, FlashRestMs, BeamLateMs, BesideLeft] = [3, 600, 2857, 7000];
async function leftPortal(state, peer) {
  const portal = () => base.portalOf(reading(peer).world, FirstPortal);
  const look = (label, stage, minimumFrame = run.last(peer).drawFrame) => shot(state, peer, 'campaign-rally-portal-'
    + label, (row, draw) => stageLook(draw, FirstPortal)
    ?? (row.campaign.Portal.find(({Id}) => Id === FirstPortal).Stage === stage ? null : 'not yet ' + stage), minimumFrame);
  const seenIn = picture => ({draw: picture.draw, picture: picturePixels(state, picture)});
  await walk(state, peer, portal().X + BesideLeft, 'beside the first left portal');
  const calm = await look('intact', 'Intact');

  // The picture is asked for as soon as a draw shows the lost health. On a busy PC it can be too late for the flash, and
  // then the next hit gives another one. The picture that is early enough must show it.
  const hits = [];
  let flash = null;
  for (let count = 0; !flash; count++) {
    if (count === FlashTries) throw new Error('CAMPAIGN_FLASH no picture within ' + window.FlashSeenMs + ' ms: '
      + hits.map(hit => hit.age).join());
    const [{Health}, mark, sequence] = [portal(), drawMark(peer), run.last(peer).input.runAction?.sequence ?? 0];
    const [, picture] = await Promise.all([
      native.inject(state, peer, {action: 'fixture-portal-attack', Target: FirstPortal, Damage: 1}),
      after(peer, () => portal().Health < Health, 'a hit on ' + FirstPortal, 0).then(({drawFrame}) =>
        look('flash', 'Intact', drawFrame - 1))]);
    await after(peer, row => row.runAction?.kind === 'fixture-portal-attack' && row.runAction.sequence > sequence,
      'the answer to the hit', 0);
    const [hitAt] = drawsSince(peer, mark, draw => base.portalOf(reading.of(draw.input).world, FirstPortal).Health < Health
      ? reading.of(draw.input).now : undefined);
    hits.push({at: hitAt, age: reading.of(picture.draw.input).now - hitAt});
    if (hits.at(-1).age <= window.FlashSeenMs) flash = {picture, hitAt};
    else await after(peer, row => reading.of(row).now >= hitAt + FlashRestMs, 'the rest after a flash', 0);
  }
  await portalHit(state, peer, FirstPortal, portal().Health);
  const {DestroyedAt: destroyedAt} = portal();
  const age = (ms, label) => after(peer, row => reading.of(row).now >= destroyedAt + ms, label, 0);
  await age(window.BeamFromMs, 'the beam');
  const beams = [await look('beam', 'Destroying')];
  await age(BeamLateMs, 'the end of the beam');
  beams.push(await look('beam-late', 'Destroying'));
  await age(window.DestructionMs, 'the ruin');
  const ruin = await look('ruin', 'Ruin');
  // To decode a picture takes a third of a second. So every judge waits until the last timed picture is there.
  requireRule('flashSeen', window.flashSeen(seenIn(calm), seenIn(flash.picture), FirstPortal, flash.hitAt));
  requireRule('beamRight', window.beamRight(beams.map(seenIn), seenIn(ruin), FirstPortal));
  return {hits, destroyedAt, pictures: [calm, flash.picture, ...beams, ruin]};
}

// ---------------------------------------------------------------------------------------------------------------
// The two ends of a run.

const cardTexts = [paths.cardTitle, paths.cardText];
const cardOf = row => row.campaign.Outcome?.Card === true;
const lastPortal = 'right.portal.1';
const outcome = (state, peer, label, rule) => shot(state, peer, 'campaign-' + label, rule, run.last(peer).drawFrame);

// Destroys the last portal and waits for the card.
async function win(state, peer, damage = 5000) {
  const {at: wonAt} = await portalHit(state, peer, lastPortal, damage);
  await after(peer, row => cardOf(row), 'the victory card', 0);
  return wonAt;
}
async function dismiss(state, peer) {
  // The card follows the lower edge of the hint, which comes back one draw after a closed panel.
  await window.settled(peer, 5, 'the card stands still');
  const {drawFrame} = run.last(peer);
  await run.choose(state, peer, entry => entry.path === paths.cardContinue);
  return after(peer, (row, draw) => !cardOf(row) && !found(draw, paths.card), 'Continue closes the card', drawFrame);
}
async function escapeTo(state, peer, rule, label) {
  const before = run.last(peer).drawFrame;
  await run.tap(state, peer, key.escape);
  return after(peer, rule, label, before);
}

// A click on the card, a press that leaves it and the drag of the arrows onto a free place under it: none of them
// reaches the world or an item. The slot of the hand lies beside the card, so the drag can begin there, and arrows fit
// into the small part of the storage that the card covers.
async function cardTakesMouse(state, peer) {
  const card = extent(found(run.last(peer), paths.card));
  const on = solo.emptyPoint({controls: visible(run.last(peer)).filter(({path}) => path !== paths.card)}, card);
  // Both places are left of the player, so the way between them does not turn him round.
  const off = {x: card.left - 120, y: card.bottom + 60};
  const rested = () => after(peer, row => row.hud?.Stamina === 100 && run.actor(row).StrikeAt === null
    && run.actor(row).DrawAt === null, 'a rested player', 0);
  const checks = {};
  const unchanged = async (name, act) => {
    await rested();
    const before = ownFacts(run.last(peer).input);
    await act();
    await window.settled(peer, 20, 'the end of ' + name);
    checks[name] = {before, after: ownFacts(run.last(peer).input)};
    requireRule('clickedOnly ' + name, clickedOnly(checks[name]));
  };
  await run.pointer(state, peer, off);
  await after(peer, (row, draw) => draw.crosshair, 'the aim cross beside the card', 0);
  const beside = await outcome(state, peer, 'victory-pointer-beside', (row, draw) => cardOf(row) && draw.crosshair);
  await run.pointer(state, peer, on);
  await after(peer, (row, draw) => !draw.crosshair, 'the pointer over the card', 0);
  const over = await outcome(state, peer, 'victory-pointer-over', (row, draw) => cardOf(row) && !draw.crosshair);
  requireRule('crossBesideCard', window.crossBesideCard({picture: picturePixels(state, over), point: on},
    {picture: picturePixels(state, beside), point: off}));
  await unchanged('click', () => run.click(state, peer, on));
  await unchanged('press', async () => {
    await run.pointer(state, peer, on, 'left', true);
    try {
      await run.pointer(state, peer, off);
      const from = run.last(peer).input.nowMilliseconds;
      await after(peer, row => row.nowMilliseconds >= from + 500, 'half a second beside the card', 0);
    } finally { await run.pointer(state, peer, off, 'left', false); }
  });
  await openInventory(state, peer);
  const item = inSlot(run.last(peer).input, RightHand).Id;
  // The inventory draws its cells a moment after it opens.
  const drawn = await after(peer, (row, draw) => window.placeUnderCard(draw, item) !== null,
    'a free place for the item ' + item + ' under the card', 0);
  const place = window.placeUnderCard(drawn, item);
  const drop = {cell: place.cell, before: window.cellOf(run.last(peer).input, item)};
  await unchanged('drag', () => dragArrows(state, peer, place.point));
  drop.under = window.cellOf(run.last(peer).input, item);
  await closeInventory(state, peer);
  return {checks, on, item, point: place.point, drop, pictures: [over, beside]};
}
const dragArrows = async (state, peer, point) => solo.dragItem(state, peer,
  await run.control(peer, slotNode(RightHand)), point);

// The same drag after Continue, at the same point of the screen.
async function cardGivesMouseBack(state, peer, {item, point, drop}) {
  await openInventory(state, peer);
  await dragArrows(state, peer, point);
  try { await run.committed(peer, row => window.cellOf(row, item) === drop.cell, 'the arrows move without the card'); }
  catch (error) { if (!/RENDERED_DEADLINE/.test(error.message)) throw error; }
  const whole = {...drop, later: window.cellOf(run.last(peer).input, item)};
  requireRule('dropKept', window.dropKept(whole));
  await closeInventory(state, peer);
  return whole;
}

// Every panel lies under the card and keeps its tabs and its Close button. Escape closes the panel and not the card.
async function cardOverPanels(state, peer) {
  const pictures = [];
  const over = async (label, layer) => {
    pictures.push(await outcome(state, peer, 'victory-' + label, (row, draw) => cardAbove(draw, layer)));
    await escapeTo(state, peer, (row, draw) => cardOf(row) && !row.inventoryOpen && !row.campWindow?.Open
      && !row.campWindow?.Site && !mapOpen(draw) && !row.runMenu.Open, 'Escape closes ' + label + ' alone');
  };
  await openInventory(state, peer);
  const bag = inSlot(run.last(peer).input, 'backpack').Id;
  // The option Open of the item menu lies under the card. The menu has the focus, so Enter takes it.
  await run.choose(state, peer, slotNode('backpack'), 'right');
  await run.after(peer, draw => visible(draw).some(entry => run.title('Open')(entry) && entry.focused),
    'the item menu');
  await run.tap(state, peer, key.enter);
  await run.committed(peer, (row, draw) => visible(draw).some(run.within('/Bag_' + bag + '/', 'MoveBag')),
    'the bag window');
  // The window opens beside its slot, and there the card already lies over it.
  const bagWindow = 'InventoryWorkspace/InventoryPanels/Bag_' + bag;
  pictures.push(await outcome(state, peer, 'victory-bag', (row, draw) => cardAbove(draw, bagWindow)));
  await closeInventory(state, peer);
  await solo.openCamp(state, peer);
  await over('camp', 'InventoryWorkspace');
  await openMap(state, peer);
  await over('map', paths.map);
  await walk(state, peer, -24_000, 'the left wall');
  await solo.openSite(state, peer, 'left.wall.1');
  await over('site', 'SitePanel');
  return pictures;
}

async function victoryCase(state) {
  const peer = at(state), start = started(state);
  const first = await enter(state, peer, 'camp-last-portal');
  await bowAndClub(state, peer);
  const barracks = await window.buildBarracks(state, peer);
  const warriors = await buyWarriors(state, peer, 8);
  await portalHit(state, peer, lastPortal, 1);
  await window.passUntil(state, peer, 'three zombies', async () => (await base.freshAudit(state, peer)).Zombies.length
    >= 3, DefendersComeMs);
  const wonAt = await win(state, peer);
  const card = await outcome(state, peer, 'victory-card', (row, draw) => cardOf(row) ? textFits(draw, cardTexts)
    : false);

  // Play goes on beside the card.
  const before = ownFacts(run.last(peer).input);
  await walk(state, peer, before.X + 2000, 'beside the card');
  await run.tap(state, peer, key.jump);
  await after(peer, row => run.actor(row).Y > 0, 'a jump beside the card', 0);
  await after(peer, row => run.actor(row).Y === 0, 'the landing', 0);
  await window.shoot(state, peer, reading(peer).brief.Survivor.X + 20_000, 1);
  const played = ownFacts(run.last(peer).input);
  assert(played.X > before.X && played.Stamina < before.Stamina && cardOf(run.last(peer).input), 'walk, jump and shot');
  const mouse = await cardTakesMouse(state, peer);
  const panels = await cardOverPanels(state, peer);
  const menus = await menuOverCard(state, peer);

  // Continue takes the card away and nothing else. The parallax has no gap at the two ends of the map.
  const own = () => ({X: reading(peer).brief.Survivor.X, Money: money(run.last(peer).input) ?? 0,
    Now: reading(peer).now});
  const kept = own();
  await dismiss(state, peer);
  const later = own();
  assert.deepEqual([later.X, later.Money, later.Now > kept.Now], [kept.X, kept.Money, true],
    'Continue changes nothing');
  const drop = await cardGivesMouseBack(state, peer, mouse);
  const ends = [];
  for (const [label, side] of [['left', -1], ['right', 1]]) {
    await walk(state, peer, side * (MapEnd - 1500), 'the ' + label + ' end of the map');
    ends.push(await outcome(state, peer, 'victory-end-' + label, row => !cardOf(row)
      && side * window.survivorOf(row).X > MapEnd - 2500));
  }
  return run.finish(state, 'campaign.solo.victory', [peer], start, {first: first.drawFrame, barracks, warriors, wonAt,
    mouse: mouse.checks, drop, kept, later, steps: base.allSteps(state)}, [card, ...mouse.pictures, ...panels,
    ...menus, ...ends]);
}

// The in-run menu lies over the card. The card asks before it leaves, and Escape goes back to it.
async function menuOverCard(state, peer) {
  const over = page => (row, draw) => row.runMenu.Open && row.runMenu.Page === page ? above(draw, 'RunMenu', paths.card)
    : false;
  await escapeTo(state, peer, row => row.runMenu.Open, 'Escape opens the in-run menu');
  const pictures = [await outcome(state, peer, 'victory-menu', over('Main')), ...await controlsPages(state, peer)];
  await escapeTo(state, peer, row => !row.runMenu.Open && cardOf(row), 'the card is still there');
  await run.choose(state, peer, entry => entry.path === paths.cardMenu);
  await after(peer, row => row.runMenu.Open && row.runMenu.Page === 'Leave', 'the card asks first', 0);
  pictures.push(await outcome(state, peer, 'victory-leave', over('Leave')));
  await escapeTo(state, peer, row => !row.runMenu.Open && cardOf(row), 'Escape goes back to the card');
  return pictures;
}

// Every row of the controls page, from the open Main page of the in-run menu and back to it. The page scrolls with the
// focus, so each picture goes on with the first row that no picture has yet.
const MostControlPictures = 5;
async function controlsPages(state, peer) {
  const {menu, reach, to, Enter, Down} = window.menuKeys(state, peer);
  const names = window.controlNames;
  // The pointer waits beside the menu. A row that scrolls under it could take the focus.
  await run.pointer(state, peer, {x: 120, y: 400});
  await to('Main', 'Controls');
  await reach(Enter, now => now.Page === 'Controls' && now.BindingAction === names[0], 'the page Controls');
  const pictures = [];
  for (let next = 0; next < names.length;) {
    if (pictures.length === MostControlPictures) throw new Error('CAMPAIGN_MENU Controls shows no ' + names[next]);
    const picture = await outcome(state, peer, 'victory-controls-' + (pictures.length + 1), (row, draw) =>
      row.runMenu.Page === 'Controls' && window.wholeControlRows(draw).some(({action}) => action === names[next]));
    pictures.push(picture);
    const whole = window.wholeControlRows(picture.draw);
    next = names.indexOf(whole.at(-1).action) + 1;
    // The row of the focus becomes the lowest one, so the next picture begins right after this one.
    const wanted = names[Math.min(next + whole.length, names.length) - 1];
    while (next < names.length && menu().BindingAction !== wanted) {
      const {BindingAction} = menu();
      if (names.indexOf(BindingAction) >= names.indexOf(wanted)) throw new Error('CAMPAIGN_MENU focus ' + BindingAction);
      await reach(Down, now => now.BindingAction !== BindingAction, 'Down leaves ' + BindingAction);
    }
  }
  requireRule('controlsShown', window.controlsShown(pictures.map(({draw}) => draw)));
  await reach(key.escape, now => now.Open && now.Page === 'Main', 'Escape goes back to the page Main');
  return pictures;
}
const MapEnd = 320_000;

// ---------------------------------------------------------------------------------------------------------------
// The stand-in shoots at the main building until `left` arrows are missing. People who wait at -3 u do not stop them.
// So a row lets everybody arrive there in small steps first: after one big step they stand before the building.
const ArrowLimit = 30;
async function shootMain(state, peer, left = 0) {
  const main = () => siteOf(reading(peer).world, 'main');
  const damage = campaignContent(state.root).combat.attacks.find(({attackId}) => attackId === 'weapon.bow').damage;
  let arrows = 0;
  while (Math.ceil(main().Health / damage) > left) {
    if (arrows >= ArrowLimit) throw new Error('CAMPAIGN_ARROWS ' + main().Health + ' left');
    const {Health} = main();
    await shootOnce(state, peer);
    arrows++;
    await run.after(peer, () => main().Health < Health, 'an arrow at the main building', 0, 15_000);
  }
  return arrows;
}
const mainArrow = {action: 'fixture-structure-attack', Attacker: 'fixture.camp.ranged', Target: 'main'};
const freeShot = (state, peer) => run.after(peer, () => base.clearForMain(reading(peer).row),
  'nobody before the main building', 0, 30_000);

// One arrow at the main building, at the pace of the bow. The stand-in must accept it.
async function shootOnce(state, peer) {
  await solo.bowReady(state, peer);
  await freeShot(state, peer);
  await solo.bowRequest(state, peer, mainArrow, run.last(peer));
}

// The red edge of a hit, with one arrow of the stand-in. The strip can still be read under it.
async function damageTint(state, peer) {
  await walk(state, peer, -24_000, 'the shooting range of the stand-in');
  for (let arrow = 0; arrow < 3; arrow++) {
    await solo.bowReady(state, peer);
    await solo.bowRequest(state, peer, {action: 'fixture-attack', Target: 'fixture.camp.ranged',
      Survivor: reading(peer).brief.Survivor.Id}, run.last(peer));
    try {
      return await outcome(state, peer, 'defeat-tint', (row, draw) => !!found(draw, paths.tint)
        && !!found(draw, paths.strip) && row.hud.Health < 100 && textFits(draw, [paths.clock]));
    } catch (error) { if (!PictureLate.test(error.message)) throw error; }
  }
  throw new Error('CAMPAIGN_EFFECT_MISSING tint');
}

async function defeatCase(state) {
  const peer = at(state), start = started(state);
  const first = await enter(state, peer, 'camp-last-portal');
  const supplies = freshRun(reading(peer).row);
  await base.gather(state, peer);
  const tint = await damageTint(state, peer);
  await walk(state, peer, 3000, 'behind the main building');
  await win(state, peer);
  await dismiss(state, peer);
  const arrows = await shootMain(state, peer, 1);

  // The last arrow flies, and the player opens the in-run menu. The defeat closes it.
  await shootOnce(state, peer);
  await escapeTo(state, peer, row => row.runMenu.Open && !row.campaign.Outcome?.Screen,
    'the in-run menu under an arrow');
  const lost = await run.after(peer, draw => draw.input.campaign?.Outcome?.Screen === true && !!found(draw,
    paths.defeat),
    'the defeat screen', 0, 15_000);
  assert.equal(lost.input.runMenu.Open, false, 'the defeat closes the in-run menu');
  assert.equal(found(lost, paths.defeatNew).disabled, true, 'the buttons wait for half a second');
  const early = run.last(peer).input.nowMilliseconds;
  await run.click(state, peer, window.middle(found(lost, paths.defeatNew)));
  const ready = await after(peer, (row, draw) => found(draw, paths.defeatNew)?.disabled === false,
    'the buttons work after half a second', 0);
  await window.settled(peer, 10, 'the early click');
  assert.equal(run.last(peer).input.campaign.Outcome.Screen, true, 'a click in the first half second does nothing');
  const {Day, Causes, EarlierVictoryDay} = ready.input.campaign.Outcome;
  assert.deepEqual({Day, Causes, EarlierVictoryDay}, {Day: 1, Causes: ['MainDestroyed'], EarlierVictoryDay: 1});
  const buttons = [paths.defeatNew, paths.defeatMenu];
  const screen = await outcome(state, peer, 'defeat', (row, draw) => textFits(draw, [paths.defeatTitle,
    paths.defeatText])
    ?? window.reachable(draw, buttons));

  const before = window.openFacts(run.last(peer).input);
  for (const code of [key.interact, key.inventory, MapKey, key.escape, 49, 50, 51, 52]) await run.tap(state, peer,
    code);
  await window.settled(peer, 20, 'the end of the keys');
  const later = window.openFacts(run.last(peer).input);
  requireRule('defeatTakesInput', window.defeatTakesInput({before, after: later}));

  const {drawFrame} = run.last(peer);
  await run.choose(state, peer, entry => entry.path === paths.defeatNew);
  await run.choose(state, peer, run.named('Setup/Start'));
  await after(peer, (row, draw) => row.ready && !row.campaign?.Outcome?.Screen && !!row.hud
    && !!row.survivors && !!reading.of(row).world, 'the new run', drawFrame);
  const fresh = await outcome(state, peer, 'defeat-new-run', (row, draw) => !found(draw, paths.defeat)
    && textOf(draw, paths.clock) === copy('camp.clock.day', {day: 1, stage: 0}));
  assert.deepEqual(freshRun(reading(peer).row), supplies, 'the new run has what the first one had');
  return run.finish(state, 'campaign.solo.defeat', [peer], start, {first: first.drawFrame, arrows, early,
    outcome: ready.input.campaign.Outcome, facts: {before, after: later}, supplies, steps: base.allSteps(state)},
  [tint, screen, fresh]);
}

// ---------------------------------------------------------------------------------------------------------------
// campaign.solo.expanded

const expandedId = 'campaign.solo.expanded';
const BottomRow = {top: 646, bottom: 718};

async function expandedCase(state) {
  const peer = at(state), start = started(state);
  const first = await enter(state, peer, 'camp-last-portal');
  await base.gather(state, peer);
  const long = draw => /Extended inspection label/.test(textOf(draw, paths.clock) ?? '')
    || 'the texts are not the long ones';
  // The hint puts names into names, so the label of the inspection stands in it up to eight times and fills the screen.
  // In this place nothing is in reach, and the hint is more than twice as long as a real one. The prompt of a rally
  // point has its own picture below.
  await walk(state, peer, 37_000, 'the place between the wall and the trees');
  const play = await outcome(state, peer, 'expanded-play', (row, draw) => long(draw) === true
    ? textFits(draw, [paths.clock, paths.hint]) : long(draw));
  await walk(state, peer, 77_000, 'the place in front of the right portal');
  await openMap(state, peer);
  const map = await outcome(state, peer, 'expanded-map', (row, draw) => mapOpen(draw)
    && (textFits(draw, mapTexts.filter(name => name !== paths.mapNote))
      ?? window.reachable(draw, [paths.mapClose])));
  // The long texts push the note below the frame. One click on the free part of the scroll bar brings it up.
  await run.click(state, peer, {x: 1252, y: 616});
  const note = await outcome(state, peer, 'expanded-map-note', (row, draw) => mapOpen(draw)
    && (textFits(draw, [paths.mapTitle, paths.mapNote]) ?? window.reachable(draw, [paths.mapClose])));
  await closeMap(state, peer, MapKey);
  await walk(state, peer, base.rallyOf(reading(peer).world, 'right.rally').X, 'the right rally');
  const prompt = await outcome(state, peer, 'expanded-prompt', (row, draw) => row.campaign.Rally?.Reason
    !== 'campaign.rally.blocked.none' ? false : textFits(draw, window.promptNames(draw, row.campaign.Rally)));

  await win(state, peer);
  const buttons = [paths.cardContinue, paths.cardMenu];
  const card = await outcome(state, peer, 'expanded-card', (row, draw) => cardOf(row)
    ? textFits(draw, cardTexts) ?? window.reachable(draw, buttons) : false);
  await openInventory(state, peer);
  const over = await outcome(state, peer, 'expanded-inventory', (row, draw) => cardAbove(draw, 'InventoryWorkspace')
    ?? textFits(draw, [...cardTexts, paths.clock]) ?? clockInRow(draw));
  await closeInventory(state, peer);
  await dismiss(state, peer);

  await walk(state, peer, 3000, 'behind the main building');
  const arrows = await shootMain(state, peer);
  await after(peer, row => row.campaign?.Outcome?.Screen === true, 'the defeat screen', 0);
  const last = [paths.defeatNew, paths.defeatMenu];
  const defeat = await outcome(state, peer, 'expanded-defeat', (row, draw) => textFits(draw, [paths.defeatTitle,
    paths.defeatText]) ?? window.reachable(draw, last));
  const {drawFrame} = run.last(peer);
  await run.choose(state, peer, entry => entry.path === paths.defeatMenu);
  const left = await after(peer, row => window.surface(peer) === 'menu' && !row.runMenu?.Open,
    'the menu without a question',
    drawFrame);
  const notice = window.noticeBox(prompt.draw, window.longestRejection());
  requireRule('noticeBox', notice.violation);
  return run.finish(state, expandedId, [peer], start, {first: first.drawFrame, arrows, notice, left: left.drawFrame,
    steps: base.allSteps(state)}, [play, map, note, prompt, card, over, defeat]);
}
function clockInRow(draw) {
  const {top, bottom} = extent(found(draw, paths.clock));
  return top >= BottomRow.top && bottom <= BottomRow.bottom ? null : 'the clock stands at ' + top + ' to ' + bottom;
}

// What a new run begins with.
const freshRun = row => ({money: money(row) ?? 0, people: reading.of(row).world.People.length,
  main: siteOf(reading.of(row).world, 'main').Health, portals: row.campaign.Map.Markers.map(({Kind}) => Kind).join()});

// ---------------------------------------------------------------------------------------------------------------
// Limits: the start values of the plan. Each is more than 1.4 times the first measured pass of its row.

const sessionAllowanceMs = 120_000;
const resetAllowanceMs = 20_000;
const caseAllowanceMs = {
  'campaign.solo.map': 240_000,
  'campaign.solo.night': 420_000,
  'campaign.solo.portal': 240_000,
  'campaign.solo.rally': 420_000,
  'campaign.solo.victory': 240_000,
  'campaign.solo.defeat': 240_000,
  [expandedId]: 240_000,
};

function budgetMs(ids) {
  if (!Array.isArray(ids) || !ids.length) throw new Error('CAMPAIGN_BUDGET_SELECTION');
  return ids.reduce((total, id) => {
    if (!Object.hasOwn(caseAllowanceMs, id)) throw new Error('CAMPAIGN_BUDGET_CASE ' + id);
    return total + caseAllowanceMs[id] + resetAllowanceMs;
  }, sessionAllowanceMs);
}

// The long texts need their own process, so their row never shares one with the others.
function preparation(selected) {
  const long = selected.includes(expandedId);
  if (long && selected.length > 1) throw new Error('CAMPAIGN_SELECTION ' + expandedId + ' runs alone');
  return state => {
    window.prepareFrames(state);
    if (long) window.prepareExpanded(state);
  };
}

module.exports = {
  open: async context => run.open(context, ['solo'], preparation(context.selectedCases ?? [])),
  reset: state => resetRun(state, state.peers, windowIo),
  close: state => closeCampaign(state, windowIo, run.close),
  budgetMs,
  endFiles: run.endFiles,
  cases: native.tracked(window.limitedRows({
    'campaign.solo.map': mapCase,
    'campaign.solo.night': nightCase,
    'campaign.solo.portal': portalCase,
    'campaign.solo.rally': rallyCase,
    'campaign.solo.victory': victoryCase,
    'campaign.solo.defeat': defeatCase,
    [expandedId]: expandedCase,
  }, caseAllowanceMs)),
  helpers: {...window, openMap, closeMap, SquadReturnsMs, RecallOutside, requireMarkers, caseAllowanceMs,
    sessionAllowanceMs, resetAllowanceMs, preparation, shootMain, cardTexts, cardOf, win, dismiss, controlsPages, leftPortal, eveningClock, nightHits,
    nightTimes: {NightAt, WarnAt, CrowdFrom, CrowdUntil, HitLateMs, BeforeWall, BehindWall}, PictureLate},
};
