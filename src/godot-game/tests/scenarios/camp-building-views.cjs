'use strict';

// What a player reads about the camp buildings (specification 17.9), for the cases with a game window: the texts of the
// site panels, the labels over the buildings, the sign of the alarm and the pictures. Every function takes observed
// rows or draws and touches no game, so the self-tests feed them samples. The words come from the text catalog and the
// numbers from the configuration, never from here.

const assert = require('node:assert/strict');
const run = require('./survivors-rendered.cjs');
const {helpers: camp7} = require('./camp-headless.cjs');

const {barracksId, sawmillId, workshopId, workOf, site, tierOf} = camp7;
const sitePanels = 'SitePanel/SitePanels/';
const word = kind => run.copy('camp.structure.' + kind);
const kindOf = (row, id) => site(row, id).Kind.toLowerCase();
const world = row => row.survivors.World;
const shownText = (draw, matches) => draw.controls.find(entry => entry.visible && matches(entry.path))?.text;
const panelText = (draw, name) => shownText(draw, path => path.startsWith(sitePanels) && path.endsWith('/' + name));

// ---------------------------------------------------------------------------------------------------------------
// The site panels.

// What one level of a building gives, or null for a level that does not exist.
function gives(rules, kind, tier) {
  const level = tierOf(rules, kind + '-' + tier);
  if (!level) return null;
  if (kind === 'barracks') return run.copy('camp.barracks.gives', {tier, places: level.places});
  if (kind === 'sawmill') {
    return run.copy('camp.sawmill.gives', {tier, workers: level.workers, limit: level.woodStore});
  }
  return run.copy('camp.workshop.gives', {workers: level.workers, limit: rules.buildings.workshop.queueLimit});
}

function barracksState(work, night, alarm) {
  if (alarm) return 'camp.barracks.alarm';
  if (night) return work.Inside ? 'camp.barracks.night' : 'camp.barracks.night-empty';
  return work.Inside ? 'camp.barracks.danger' : 'camp.barracks.day';
}

function sawmillState(work, night, alarm) {
  if (!work.Workers) return 'camp.sawmill.none';
  if (alarm || night) return alarm ? 'camp.sawmill.alarm' : 'camp.sawmill.night';
  return work.Working ? 'camp.sawmill.working' : 'camp.sawmill.away';
}

// The first sentence of the bench that is true. The cases never fill the shelf and never leave the wood missing for a
// master who stands at the bench, so a master who does not work is on the way.
function benchState(work, night, alarm) {
  if (!work.Workers) return 'camp.workshop.no-master';
  if (!work.Queue.length) return work.Products.length ? 'camp.workshop.ready-note' : 'camp.workshop.empty';
  if (alarm || night) return alarm ? 'camp.workshop.alarm' : 'camp.workshop.night';
  return work.Working ? 'camp.workshop.working' : 'camp.workshop.away';
}

const lines = texts => Object.fromEntries(texts.filter(Boolean).map((text, index) => ['SiteBenefit_' + index, text]));

function benchTexts(work, rules, night, alarm) {
  const count = work.Queue.length, limit = rules.buildings.workshop.queueLimit;
  const begun = count > 0 && (work.Working || work.Progress > 0);
  return {
    BenchState: run.copy(benchState(work, night, alarm)),
    BenchQueue: run.copy(count >= limit ? 'camp.workshop.queue.full' : 'camp.workshop.queue', {count, limit}),
    BenchWood: run.copy('camp.site.store', {count: work.Wood, limit: work.WoodLimit}),
    BenchStash: run.copy('camp.workshop.stash-wood', {stock: work.StashWood}),
    ...begun ? {'Queue_0/Caption': run.copy('camp.workshop.slot.percent', {percent: work.Progress})} : {},
    ...Object.fromEntries(work.Products.map(entry => ['Ready_' + entry.DefinitionId + '/Caption',
      run.copy('camp.workshop.shelf.count', {count: entry.Quantity})])),
  };
}

// The texts that the panel of a barracks, a sawmill or a workshop must show for a committed world: what the building
// is for and gives while it does not stand, and what happens in it when it does.
function panelTexts(row, rules, id) {
  const {State, Tier} = site(row, id), kind = kindOf(row, id), work = workOf(row, id);
  const night = world(row).Clock.Night === true, alarm = workOf(row, 'main').Alarm === true;
  const about = run.copy('camp.' + kind + '.about');
  if (State === 'Unbuilt') {
    const {price} = tierOf(rules, kind + '-1');
    return {...lines([about, gives(rules, kind, 1)]), 'Order_camp-build': run.copy('camp.order.build',
      {structure: word(kind), price})};
  }
  if (State === 'Frame') {
    return {SiteState: run.copy('camp.site.frame.building'), ...lines([about, gives(rules, kind, 1)])};
  }
  if (State !== 'Completed') throw new Error('CAMP_PRECONDITION panel of a building that is ' + State);
  if (kind === 'workshop') return benchTexts(work, rules, night, alarm);
  const inside = run.copy('camp.site.inside', {count: work.Inside});
  const numbers = kind === 'barracks' ? [run.copy('camp.site.places', {places: work.Places}), inside]
    : [run.copy('camp.site.lumberjacks', {workers: work.Workers, maxWorkers: work.WorkerLimit}), inside,
      run.copy('camp.site.store', {count: work.Wood, limit: work.WoodLimit})];
  return {SiteTier: run.copy('camp.site.status.building', {structure: word(kind), tier: Tier}),
    SiteState: run.copy((kind === 'barracks' ? barracksState : sawmillState)(work, night, alarm)),
    ...lines([...numbers, gives(rules, kind, Tier + 1)])};
}

// True when the open panel of `id` shows exactly the texts of the world that the draw carries. A frame shows its paid
// work too: the line ends with the worker-seconds of the level.
function panelSays(draw, rules, id) {
  const row = draw?.input;
  if (row?.campWindow?.Site !== id || panelText(draw, 'SiteTitle') !== word(kindOf(row, id))) return false;
  if (Object.entries(panelTexts(row, rules, id)).some(([name, text]) => panelText(draw, name) !== text)) return false;
  if (site(row, id).State !== 'Frame') return true;
  const total = tierOf(rules, kindOf(row, id) + '-1').workerSeconds;
  const line = run.copy('camp.work.construction', {done: 0, total});
  return (panelText(draw, 'WorkLine') ?? '').endsWith(line.slice(line.indexOf(' / ')));
}

// ---------------------------------------------------------------------------------------------------------------
// The labels over the buildings and the sign of the alarm.

const labelPath = id => 'CampCues/Inside_' + id.replace(/[.:]/g, '_') + '/Label';

// A label is centred over its building and leaves the screen with it, so only a building near the player is judged.
const LabelReach = 12_000;

// True when each building near the player with somebody inside shows how many, and no other building shows a label.
function labelsSay(draw) {
  const row = draw?.input;
  const me = run.actor(row)?.X;
  if (me === undefined) return false;
  return world(row).Works.every(work => {
    const text = shownText(draw, path => path === labelPath(work.Id));
    if (!work.Inside) return text === undefined;
    return Math.abs(site(row, work.Id).X - me) > LabelReach
      || text === run.copy('camp.site.inside', {count: work.Inside});
  });
}

// The sign of the alarm belongs to the player and not to a panel: it shows if and only if the bell rings.
const alarmSign = draw => shownText(draw, path => path === 'AlarmSign/Text') === run.copy('camp.bell.on');
const signSays = draw => alarmSign(draw) === (workOf(draw.input, 'main').Alarm === true);

// ---------------------------------------------------------------------------------------------------------------
// The pictures, by the names of the drawn parts.

const partState = part => part.startsWith('site-') ? 'Unbuilt' : part.includes('-frame') ? 'Frame'
  : /^[a-z]+-\d$/.test(part) ? 'Completed' : null;

// A new building is drawn as its place, then as a frame, then as the building, and never ahead of the world. The
// picture and the world of one row can be one frame apart.
function judgeBuilt(rows, id) {
  const trail = [];
  rows.forEach((row, index) => {
    const drawn = row.campArt.filter(entry => entry.startsWith(id + ':')).map(entry => partState(entry
      .slice(id.length + 1))).filter(Boolean);
    if (!drawn.length) return;
    assert.equal(drawn.length, 1, 'CAMP_BUILT ' + id + ' has two pictures: ' + drawn);
    const states = [rows[index - 1], row, rows[index + 1]].filter(Boolean)
      .map(entry => entry.Sites.find(place => place.Id === id).State);
    assert(states.includes(drawn[0]), 'CAMP_BUILT ' + id + ' is drawn as ' + drawn[0] + ' while it is ' + states);
    if (trail.at(-1) !== drawn[0]) trail.push(drawn[0]);
  });
  assert.deepEqual(trail, ['Unbuilt', 'Frame', 'Completed'], 'CAMP_BUILT ' + id);
  return trail;
}

// The saw moves while a lumberjack works and stands still else. A stroke that began ends, so the saw may move for one
// cycle more, and the picture and the world of one row can be one frame apart. A small part of the pictures of one
// cycle is enough: frames of the game do not hit every one.
function judgeSaw(rows, rules) {
  const cycle = rules.buildings.presentation.sawCycleMilliseconds;
  const stroke = new RegExp('^' + sawmillId.replace(/\./g, '\\.') + ':sawmill-\\d-working-(\\d+)$');
  const pictures = new Set();
  let worked = -Infinity;
  const works = row => !!row && workOf(row, sawmillId).Working === true;
  for (const [index, row] of rows.entries()) {
    if (works(row)) worked = row.Elapsed;
    const beside = works(rows[index - 1]) || works(rows[index + 1]);
    for (const entry of row.campArt) {
      const found = stroke.exec(entry);
      if (!found) continue;
      assert(beside || row.Elapsed - worked <= cycle,
        'CAMP_SAW moves at ' + row.Elapsed + ' without work since ' + worked);
      pictures.add(Number(found[1]));
    }
  }
  assert(pictures.size >= 3, 'CAMP_SAW shows ' + pictures.size + ' pictures of its movement');
  return [...pictures].sort((left, right) => left - right);
}

// A survivor goes into a building with the tool of its job in the hand: the last row that shows its body has it.
function judgeEntry(rows, id, tool) {
  const gone = rows.findIndex((row, index) => index > 0 && row.People.some(entry => entry.Id === id)
    && !row.Actors.some(entry => entry.Id === id));
  assert(gone > 0, 'CAMP_ENTRY ' + id + ' never goes in');
  const seen = rows.slice(0, gone).findLast(row => row.Actors.some(entry => entry.Id === id));
  const held = seen?.Actors.find(entry => entry.Id === id).Equipment.map(entry => entry.DefinitionId) ?? [];
  assert(held.includes(tool), 'CAMP_ENTRY ' + id + ' goes in with ' + held.join() + ' and not with ' + tool);
  return seen.frame;
}

// The people whom the camp of the mode camp-jobs holds: one on each place of its two buildings.
const fullCamp = rules => tierOf(rules, 'main-3').places + tierOf(rules, 'barracks-3').places;

module.exports = {barracksId, sawmillId, workshopId, panelText, panelTexts, panelSays, labelPath, labelsSay,
  LabelReach, alarmSign, signSays, judgeBuilt, judgeSaw, judgeEntry, fullCamp};
