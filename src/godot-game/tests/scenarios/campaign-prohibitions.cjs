'use strict';

// The eight rules of the zombie campaign that say what must never happen, each as one function: it takes plain data and
// returns null or the first violation as text. The headless drivers use them on what they see in the running game.
// campaign-prohibitions.test.cjs proves for each one that it finds a broken subject and passes a good one.

const {contains, zombieInSight} = require('./campaign-records.cjs');

const arrows = 'IT-02';
const cueName = entry => entry.split(':').slice(1).join(':');

const nullable = shape => ({nullable: shape});
const maybeEmpty = shape => ({maybeEmpty: shape});
const kinds = {number: value => Number.isFinite(value), text: value => typeof value === 'string' && value.length > 0,
  flag: value => typeof value === 'boolean', anyText: value => typeof value === 'string'};

// The first thing that a sample lacks: a member, an entry of a list or a value of the right kind. So an empty log or a
// field that the game stopped writing is a violation, and never "nothing wrong found".
function lacks(value, shape, at = 'sample') {
  if (shape.nullable) return value === null ? null : lacks(value, shape.nullable, at);
  if (value === undefined || value === null) return at + ' is missing';
  if (typeof shape === 'string') return kinds[shape](value) ? null : at + ' is no ' + shape;
  if (typeof value !== 'object') return at + ' is no record';
  const entry = shape.maybeEmpty ?? (Array.isArray(shape) ? shape[0] : null);
  if (entry) {
    if (!Array.isArray(value)) return at + ' is no list';
    if (!value.length && !shape.maybeEmpty) return at + ' is empty';
    for (const [index, item] of value.entries()) {
      const missing = lacks(item, entry, at + '[' + index + ']');
      if (missing) return missing;
    }
    return null;
  }
  for (const [name, inner] of Object.entries(shape)) {
    const missing = lacks(value[name], inner, at + '.' + name);
    if (missing) return missing;
  }
  return null;
}

const judge = (shape, rule) => subject => lacks(subject, shape) ?? rule(subject) ?? null;
const first = (list, violation) => {
  for (const [index, entry] of list.entries()) {
    const found = violation(entry, index);
    if (found) return found;
  }
  return null;
};

// A spawn is seen in the first audit row after it: up to one near step and two reads of the audit later.
const SeenWithinMs = 1500;
const due = (index, windowMs, count) => Math.floor(index * windowMs / count);
const lateSpawn = (at, index, windowMs, count) => at >= due(index, windowMs, count)
  && at <= due(index, windowMs, count) + SeenWithinMs ? null
  : 'spawn ' + (index + 1) + ' of ' + count + ' came ' + at + ' ms after the start, due at '
    + due(index, windowMs, count);

const quietShape = {cues: maybeEmpty('text'), music: 'anyText', notices: maybeEmpty('text'), hud: ['text']};
const beforeShape = {Elapsed: 'number', ...quietShape};
// `threat` says that a zombie is near enough for danger music, and `news` names every other value of the record that
// has not stood in the record before the event.
const momentShape = {Elapsed: 'number', ...quietShape, threat: 'flag', news: maybeEmpty('text')};

const newTexts = (before, row, member) => row[member].filter(text => !before[member].includes(text));
// Whether the records reach over a span of host time without a gap in which something could come and go. The rows step
// at most 500 ms while they listen. Measured: 521 ms between two records.
const SilentGapMs = 700;
const covers = (rows, from, to) => {
  const times = [from, ...rows.map(row => row.Elapsed).filter(at => at > from && at < to), to];
  const gap = times.findIndex((at, index) => index > 0 && at - times[index - 1] > SilentGapMs);
  return gap < 0 ? null : 'no record between ' + times[gap - 1] + ' and ' + times[gap];
};

const danger = 'music.tension';
// The sounds of the work that goes on in the camp are no warning. Each cue has a number, so a known sound that comes
// again is new.
const workCue = cue => cueName(cue).startsWith('Work:');
// The health and the look of a portal that everybody knows.
const lookOf = portal => value => ['World.Portals[', 'campaign.Portal[', 'campaign.Map.Markers[']
  .some(list => value.startsWith(list + portal + '].'));
// The first thing in the records that a player did not hear, read or see before. `cue` and `news` name what may be new.
// Danger music is right as soon as a zombie was near the player.
const firstNews = (before, during, {cue = () => false, news}) => {
  // Danger music that plays already would hide a new one.
  if (before.music === danger) return 'danger music played before';
  let threatened = false;
  return first(during, row => {
    threatened ||= row.threat;
    const sound = newTexts(before, row, 'cues').find(entry => !workCue(entry) && !cue(entry));
    const text = [...newTexts(before, row, 'notices'), ...newTexts(before, row, 'hud')][0];
    const other = row.news.find(value => !news(value));
    return sound ? 'cue ' + sound + ' at ' + row.Elapsed
      : text ? 'text ' + text + ' at ' + row.Elapsed
        : row.music === danger && !threatened ? 'danger music at ' + row.Elapsed
          : other ? 'news ' + other + ' at ' + row.Elapsed : null;
  });
};

const spanShape = () => ['number'];

const portalName = Id => {
  const [side, , number] = Id.split('.');
  return 'Portal ' + number + ' (' + side + ')';
};
const HiddenFrames = 200;
// Nothing that a player gets tells of a place outside the ground that was explored in the moment of the record.
// `places` holds everything of the world that unexplored ground hides, and `strange` the members of the record that
// nobody has decided about (campaign-records.cjs). A zombie, a corpse or a pile that the world names has a row in the
// same world. The sounds and windows can still name one that had a row before. A list that is newer than the world
// (`early`) can name one whose row comes with the first world of its revision, and not later.
const hiddenPlace = judge({portals: [{Id: 'text', X: 'number'}],
  frames: [{role: 'text', explored: spanShape(), markers: [{Kind: 'text', Id: 'text', X: 'number'}], map: spanShape(),
    places: [{Member: 'text', Id: 'text', X: 'number'}], strange: maybeEmpty('text'), shown: maybeEmpty('text'),
    named: maybeEmpty('text'), heard: maybeEmpty('text'), texts: ['text'], revision: 'number',
    early: maybeEmpty({Id: 'text', Revision: 'number'})}]}, ({portals, frames}) => {
  if (frames.length <= HiddenFrames) return frames.length + ' records are not enough';
  if (frames.every(({explored}) => portals.every(({X}) => contains(explored, X)))) return 'every portal is known';
  const known = new Map();
  const comesAtOnce = (role, index, {Id, Revision}) => frames.slice(index + 1)
    .find(frame => frame.role === role && frame.revision >= Revision)?.shown.includes(Id);
  return first(frames, ({role, explored, markers, map, places, strange, shown, named, heard, texts, early}, index) => {
    const seenAt = x => contains(explored, x);
    const where = role + ' record ' + (index + 1);
    if (strange.length) return where + ' has the undecided member ' + strange[0];
    const marker = markers.find(entry => !seenAt(entry.X));
    if (marker) return where + ' marks ' + marker.Kind + ' ' + marker.Id + ' at ' + marker.X;
    const border = map.find(x => !seenAt(x));
    if (border !== undefined) return where + ' shows ground up to ' + border + ' on the map';
    const place = places.find(entry => !seenAt(entry.X));
    if (place) return where + ' has ' + place.Id + ' of ' + place.Member + ' at ' + place.X;
    const own = known.get(role) ?? known.set(role, new Set()).get(role);
    for (const id of shown) own.add(id);
    const hidden = named.find(id => !shown.includes(id)) ?? heard.find(id => !own.has(id))
      ?? early.find(entry => !own.has(entry.Id) && !comesAtOnce(role, index, entry))?.Id;
    if (hidden) return where + ' names ' + hidden + ', which has no row';
    const portal = portals.find(({Id, X}) => !seenAt(X) && texts.some(text => text.includes(Id)
      || text.toLowerCase().includes(portalName(Id).toLowerCase())));
    return portal ? where + ' names ' + portal.Id : null;
  });
});

const purse = () => ({carried: {}, stash: 'number'});
const sumOf = carried => Object.values(carried).reduce((sum, value) => sum + value, 0);

// Money moves only with an accepted send, only out of the hands of its payer, and only by the shown price.
const rallyCharge = judge({orders: [{kind: 'text', status: 'text', price: 'number', payer: 'text', before: purse(),
  after: purse()}]}, ({orders}) => first(orders, ({kind, status, price, payer, before, after}, index) => {
  const what = 'order ' + (index + 1) + ' (' + kind + ', ' + status + ')';
  const roles = Object.keys(before.carried);
  if (!Number.isFinite(before.carried[payer])) return what + ' has no money of ' + payer;
  if (roles.some(role => !Number.isFinite(after.carried[role]))) return what + ' lacks the money of somebody after it';
  if (after.stash !== before.stash) return what + ' took ' + (before.stash - after.stash) + ' from the stash';
  const paid = kind === 'send' && status === 'Accepted' ? price : 0;
  const wrong = roles.find(role => before.carried[role] - after.carried[role] !== (role === payer ? paid : 0));
  return wrong ? what + ' took ' + (before.carried[wrong] - after.carried[wrong]) + ' from ' + wrong + ', not '
    + (wrong === payer ? paid : 0) : null;
}) ?? (orders.some(order => order.status !== 'Accepted' && sumOf(order.before.carried) >= order.price)
  ? null : 'no refused order of somebody who had the money'));

const QuietMs = 10_000;
const portalFall = cue => cueName(cue) === 'Campaign:portal.destroy.permanent-destruction';
const rules = {
  // Between a hit and the first defender a player hears, reads and sees nothing new but the health of the portal.
  defenderCue: judge({portal: 'text', hitAt: 'number', firstSpawnAt: 'number', before: beforeShape,
    during: [momentShape]}, ({portal, hitAt, firstSpawnAt, before, during}) => {
    if (before.Elapsed > hitAt) return 'the record before the hit is from ' + before.Elapsed;
    if (firstSpawnAt <= hitAt) return 'the first defender came at ' + firstSpawnAt + ', the hit at ' + hitAt;
    return covers(during, hitAt, firstSpawnAt) ?? firstNews(before, during.filter(row => row.Elapsed < firstSpawnAt),
      {news: lookOf(portal)});
  }),

  // A retaliation is ready when it is triggered, and nothing tells of it until `until`. A survivor near the portal can
  // hear it fall, once at most. Everybody who knows the portal sees its ruin, and a zombie on known ground is seen.
  retaliationNotice: judge({portal: 'text', known: 'flag', near: 'flag', destroyedAt: 'number', until: 'number',
    waves: [{Id: 'text', TriggeredAt: 'number', ReadyAt: 'number'}], before: beforeShape, during: [momentShape]},
  ({portal, known, near, destroyedAt, until, waves, before, during}) => first(waves, wave =>
    wave.TriggeredAt !== destroyedAt
      ? wave.Id + ' was triggered at ' + wave.TriggeredAt + ', the portal fell at ' + destroyedAt
      : wave.ReadyAt === wave.TriggeredAt ? null
        : wave.Id + ' is ready ' + (wave.ReadyAt - wave.TriggeredAt) + ' ms later')
    ?? (before.Elapsed > destroyedAt ? 'the record before the destruction is from ' + before.Elapsed : null)
    ?? (until < destroyedAt + QuietMs ? 'only ' + (until - destroyedAt) + ' ms were watched' : null)
    ?? covers(during, destroyedAt, until)
    ?? firstNews(before, during, {cue: cue => near && portalFall(cue),
      news: value => zombieInSight.test(value) || known && lookOf(portal)(value)})
    ?? first(during, row => {
      const falls = newTexts(before, row, 'cues').filter(portalFall).length;
      return falls > 1 ? 'the portal was heard ' + falls + ' times' : null;
    })),

  // Living zombies neither delay a release nor disappear for it. `spawnAt` counts from the start of the release.
  livingCount: judge({releases: [{living: 'number', windowMs: 'number', count: 'number', spawnAt: ['number']}],
    kept: {before: [{Id: 'text', Items: [itemShape()]}], after: [{Id: 'text', Items: [itemShape()]}],
      died: maybeEmpty('text')}},
  ({releases, kept}) => {
    if (new Set(releases.map(release => release.living)).size < 2) return 'no two different living counts';
    if (kept.before.every(zombie => kept.died.includes(zombie.Id))) return 'no zombie was kept';
    return first(releases, release => release.spawnAt.length !== release.count
      ? release.spawnAt.length + ' of ' + release.count + ' spawns with ' + release.living + ' living zombies'
      : first(release.spawnAt, (at, index) => lateSpawn(at, index, release.windowMs, release.count)))
      ?? first(kept.before.filter(zombie => !kept.died.includes(zombie.Id)), zombie => {
        const later = kept.after.find(entry => entry.Id === zombie.Id);
        return later ? itemsChanged(zombie, later) : zombie.Id + ' is gone and did not die';
      });
  }),

  // Runs with one secret have the same waves for every number of players, and a new stage changes no living zombie.
  difficulty: judge({runs: [{players: 'number', secret: 'text', waves: [waveInputs()]}], stage: {from: 'number',
    to: 'number', before: [zombieShape()], after: [zombieShape()], damage: {}}}, ({runs, stage}) => {
    if (stage.to <= stage.from) return 'the stage went from ' + stage.from + ' to ' + stage.to;
    return unequalWaves(runs) ?? first(stage.before, zombie => {
      const later = stage.after.find(entry => entry.Id === zombie.Id);
      if (!later) return zombie.Id + ' is gone after the stage change';
      if (later.Archetype !== zombie.Archetype) return zombie.Id + ' became ' + later.Archetype;
      if (later.Maximum !== zombie.Maximum) return zombie.Id + ' has maximum health ' + later.Maximum;
      const expected = zombie.Health - (stage.damage[zombie.Id] ?? 0);
      return later.Health === expected ? itemsChanged(zombie, later)
        : zombie.Id + ' has health ' + later.Health + ', not ' + expected;
    });
  }),

  // A corpse holds what the zombie carried in its last living moment. Only its own shots used arrows up, so an empty
  // stack of arrows may be gone. Nothing is added, filled up or repaired. `wear` names the kinds of items that the last
  // blows can wear out, with the most condition that these blows take. Every other item keeps its condition.
  deathLoot: judge({living: {Id: 'text', Items: [itemShape()]}, corpse: {Id: 'text', Items: [itemShape()]},
    arrows: {start: 'number', shot: 'number'}, wear: [{Definition: 'text', Most: 'number'}]},
  ({living, corpse, arrows: {start, shot}, wear}) => {
    if (corpse.Id !== living.Id) return 'the corpse is of ' + corpse.Id + ', not of ' + living.Id;
    const left = arrowsIn(corpse.Items);
    return first(corpse.Items, item => {
      const old = living.Items.find(entry => entry.Id === item.Id);
      const what = living.Id + ' item ' + item.Id + ' ' + item.Definition;
      if (!old) return what + ' is new';
      if (old.Definition !== item.Definition) return what + ' was ' + old.Definition;
      if (item.Quantity > old.Quantity) return what + ' grew from ' + old.Quantity + ' to ' + item.Quantity;
      if (item.Quantity < old.Quantity && item.Definition !== arrows) return what + ' lost '
        + (old.Quantity - item.Quantity);
      const most = wear.find(entry => entry.Definition === item.Definition)?.Most ?? 0;
      return (item.Durability === null) !== (old.Durability === null) || item.Durability > old.Durability
        || old.Durability - item.Durability > most + Rounding
        ? what + ' has condition ' + item.Durability + ', not ' + old.Durability : null;
    }) ?? first(living.Items, item => item.Definition === arrows || corpse.Items.some(entry => entry.Id === item.Id)
      ? null : living.Id + ' item ' + item.Id + ' ' + item.Definition + ' is missing')
      ?? (new Set(corpse.Items.map(item => item.Id)).size < corpse.Items.length
        ? living.Id + ' has an item twice' : null)
      ?? (start - shot === left ? null
        : living.Id + ' has ' + left + ' arrows left after ' + shot + ' shots with ' + start);
  }),

  // The burst and the stain of a bloater change nothing. `explained` is what strikes and impacts took from a member of
  // either group. After that the exposed group kept everything, as the control group did.
  acidEffect: judge({exposed: groupShape(), control: groupShape(), explained: maybeEmpty({Id: 'text',
    Health: 'number', Wear: 'number'})}, ({exposed, control, explained}) => {
    const changed = (group, name) => first(group.before, before => {
      const after = group.after.find(entry => entry.Id === before.Id);
      const cause = explained.find(entry => entry.Id === before.Id) ?? {Health: 0, Wear: 0};
      const what = name + ' ' + before.Id;
      if (!after) return what + ' has no row after the burst';
      const lost = before.Health - after.Health;
      if (Math.abs(lost - cause.Health) > Rounding) return what + ' lost ' + lost + ' health, explained '
        + cause.Health;
      if (after.Status !== before.Status && !(after.Health <= 0 && cause.Health > 0)) return what + ' became '
        + after.Status;
      if (after.Collides !== before.Collides && after.Health > 0) return what + ' collides ' + after.Collides;
      const worn = before.Durability - after.Durability;
      if (Math.abs(worn - cause.Wear) > Rounding) return what + ' lost ' + worn + ' durability, explained '
        + cause.Wear;
      return after.Speed < before.Speed * 0.98 ? what + ' walks at ' + after.Speed + ', not at ' + before.Speed : null;
    });
    return changed(control, 'control') ?? changed(exposed, 'exposed');
  }),
  rallyCharge,
  hiddenPlace,
};

const Rounding = 0.001;

// A speed is null for everybody who did not walk far enough to measure one, and for a structure.
function groupShape() {
  const member = {Id: 'text', Health: 'number', Status: 'text', X: 'number', Speed: nullable('number'),
    Durability: 'number', Collides: 'flag'};
  return {before: [member], after: [member]};
}

const arrowsIn = items => items.filter(item => item.Definition === arrows)
  .reduce((total, item) => total + item.Quantity, 0);

function waveInputs() {
  return {Id: 'text', Count: 'number', Stage: 'number', Weights: ['number'], Quality: 'text'};
}

function zombieShape() {
  return {Id: 'text', Archetype: 'text', Maximum: 'number', Health: 'number', Items: [itemShape()]};
}

// The waves of two runs with one secret that differ, as the text of a violation.
const unequalWaves = runs => first(runs, (run, index) => {
  const other = runs.slice(0, index).find(entry => entry.secret === run.secret);
  return other && JSON.stringify(plainWaves(other)) !== JSON.stringify(plainWaves(run))
    ? run.players + ' players have other waves than ' + other.players + ' with the same secret' : null;
});
const plainWaves = run => run.waves.map(({Id, Count, Stage, Weights, Quality}) => [Id, Count, Stage, Weights, Quality])
  .sort((a, b) => a[0] < b[0] ? -1 : 1);

function itemShape() {
  return {Id: 'number', Definition: 'text', Quantity: 'number', Durability: nullable('number')};
}

// A living zombie keeps its items. A fight can wear them out and use arrows up, but nothing is added or restored.
function itemsChanged(before, after) {
  const names = zombie => zombie.Items.map(item => item.Id + ' ' + item.Definition).sort().join();
  if (names(before) !== names(after)) return before.Id + ' has other items: ' + names(before) + ' | ' + names(after);
  return first(after.Items, item => {
    const old = before.Items.find(entry => entry.Id === item.Id);
    return item.Quantity > old.Quantity || item.Durability > old.Durability
      ? before.Id + ' item ' + item.Id + ' is better than before' : null;
  });
}

// The rule of a subject by the name that its file gives.
const byName = {
  'death-loot': rules.deathLoot,
  'acid-effect': rules.acidEffect,
  difficulty: rules.difficulty,
  'defender-cue': rules.defenderCue,
  'retaliation-notice': rules.retaliationNotice,
  'living-count': rules.livingCount,
  'rally-charge': rules.rallyCharge,
  'hidden-place': rules.hiddenPlace,
};

function judgeSubject(subject) {
  if (!Object.hasOwn(byName, subject?.rule)) throw new Error('PROHIBITION_RULE ' + subject?.rule);
  return byName[subject.rule](subject);
}

module.exports = {
  rules, ruleNames: Object.keys(byName), judge: judgeSubject, unequalWaves,
  // What the judges of the drivers are built from too.
  pieces: {arrows, cueName, nullable, maybeEmpty, lacks, judge, first, SeenWithinMs, lateSpawn, covers,
    spanShape, HiddenFrames, arrowsIn, waveInputs, itemShape, Rounding},
};
