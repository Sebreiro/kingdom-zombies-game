'use strict';

// What a frame record tells a player, member by member. The judges of hidden places, of silence and of equal peers all
// read a record through this file. Nothing is looked for by a list of names that somebody has to remember: each judge
// takes everything that a record holds and leaves out only what is named here with its reason. So a new member of the
// world, of the short facts or of the campaign block fails the judges until somebody decides about it here.

const leaves = names => Object.fromEntries(names.split(' ').map(name => [name, true]));
const gear = [leaves('Broken DefinitionId Slot')];

// Every member of the three public blocks of a record. `true` is one value, and a list has one description of all its
// entries. A value can also be null.
const publicMembers = {
  World: {
    ...leaves('Elapsed OriginX Ground CampLeft CampRight'),
    Clock: leaves('Day Night Stage PhaseStartedAt PhaseEndsAt'),
    Outcome: leaves('VictoryAt VictoryDay Dismissed DefeatAt DefeatDay MainDestroyed NoSurvivors'),
    Actors: [{...leaves('Id X Y Facing Hostile BindingId Movement Fatigue AimX AimY ArrowReady BagAt BagOpen DrawAt '
      + 'DrawUntil EatAt FlinchAt ReachAt Strike StrikeAt StrikeHand StrikeTurn StrikeUntil StrikeHeavy ShoveAt '
      + 'Hurt'), Equipment: gear, WindUp: leaves('Hand At LandsAt'),
      Hit: leaves('At Kind Heavy Side Effect Push Number'), Fall: leaves('At Until Side')}],
    Hostiles: [{Id: true, ...Object.fromEntries('Ids X Heights Looks Bits'.split(' ').map(name => [name, [true]])),
      Strikes: [[true]], Flinches: [[true]], Hits: [[true]], Falls: [[true]], WindUps: [[true]]}],
    Corpses: [{...leaves('Id SurvivorId X Y At Facing Hostile'), Equipment: gear}],
    Bodies: [{Id: true, ...Object.fromEntries('Ids Targets X Heights Looks Bits Died'.split(' ')
      .map(name => [name, [true]]))}],
    Defenses: [leaves('Id X Y Living Completed IsWall')],
    Loot: [{...leaves('Id X Y Kind'), Items: [true]}],
    Arrows: [leaves('Id X Y VelocityX VelocityY')],
    Spits: [leaves('Id X Y VelocityX VelocityY')],
    Impacts: [leaves('Id Type Kind TargetId At X Y VelocityX VelocityY')],
    Explored: [{Id: true, Spans: [true]}],
    Portals: [leaves('Id X Health Maximum DestroyedAt')],
    Rallies: [leaves('Id Side X Stationed Ready Needed Melee Archers Unarmed Next State Order Target Out OnTheWay')],
    Sites: [leaves('Id Kind Side X Tier State Health Maximum Order OrderTier Waiting WorkDone WorkTotal Workers')],
    Plants: [leaves('Id X Food Stock')],
    Wildlife: [leaves('Id Species X Facing')],
    People: [leaves('Id Ordinal Role Activity Reason TargetId AtMainBuilding ControllerSlot')],
    Guards: [leaves('Id StructureId TargetId')],
    CampEvents: [leaves('Id Kind Subject At')],
    Works: [{...leaves('Id Inside Places Alarm Workers WorkerLimit Working Wood WoodLimit QueueMoves Progress StashWood '
      + 'Waiting'), Queue: [true], Products: [leaves('DefinitionId Quantity')]}],
  },
  Brief: {...leaves('Elapsed Day Night People Zombies Bodies Spits Impacts'), Survivor: leaves('Id X')},
  campaign: {
    Map: {Open: true, Explored: [true], Markers: [leaves('Kind Id X')]},
    Rally: leaves('Id Action State Reason Message Price Needed Ready Stationed Melee Archers Unarmed Next Order Target '
      + 'Out OnTheWay'),
    Targets: {...leaves('Open Focus Count Still Refused Steady RefusedKeys'), Rows: [leaves('Kind Id Text Enabled')]},
    Outcome: {...leaves('Card Screen Day EarlierVictoryDay MayContinue'), Causes: [true]},
    Sky: leaves('Body X Y'),
    Portal: [leaves('Id Stage Debris Rocks')],
    Effect: leaves('Spits Splashes Bursts Stains'),
    Crowd: leaves('Animated Bodies Built Elapsed Heard Pooled Settled'),
    Wire: leaves('AgeMilliseconds Parts'),
  },
};
function blocksOf(row) {
  const {World, Brief} = row.survivors ?? {};
  return {World, Brief, campaign: row.campaign};
}

function strangeIn(value, known, place, found) {
  if (value === null || value === undefined) return;
  if (known === true) {
    if (typeof value === 'object') found.add(place);
    return;
  }
  if (Array.isArray(value) !== Array.isArray(known) || typeof value !== 'object') {
    found.add(place);
    return;
  }
  if (Array.isArray(value)) {
    for (const entry of value) strangeIn(entry, known[0], place + '[]', found);
    return;
  }
  for (const name in value) {
    if (Object.hasOwn(known, name)) strangeIn(value[name], known[name], place + '.' + name, found);
    else found.add(place + '.' + name);
  }
}

// The places of the members that nobody has decided about, such as `World.Hostiles[].Health`.
function strangeMembers(row) {
  const found = new Set();
  for (const [name, block] of Object.entries(blocksOf(row))) strangeIn(block, publicMembers[name], name, found);
  return [...found];
}

// ---------------------------------------------------------------------------------------------------------------
// Places and names.

// The place of a zombie in a public row is rounded to steps of 10 subunits. The game shows it by its exact place. So a
// zombie that has just come into the known ground can stand up to half a step before the border in the row. It is then
// taken for the nearest place that the row can mean.
const HalfStep = 5;
const contains = (spans, x) => spans.some((from, index) => index % 2 === 0 && x >= from && x <= spans[index + 1]);
function meantPlace(x, explored) {
  return [x, x - HalfStep, x + HalfStep].find(place => contains(explored, place)) ?? x;
}

const rowPlaces = rows => rows.map(({Id, X}) => ({Id: String(Id), X}));
const chunkPlaces = (chunks, explored) => chunks.flatMap(({Ids, X}) => Ids.map((Id, index) => ({Id,
  X: meantPlace(X[index] * 2 * HalfStep, explored)})));
// The two passive stand-ins of a test setup are no zombies. The setup puts them on ground that nobody has seen.
const standIn = ({Id, Hostile}) => Hostile && Id.startsWith('fixture.camp.');
const judgedPlaces = {
  Actors: rows => rowPlaces(rows.filter(row => !standIn(row))),
  Hostiles: chunkPlaces, Bodies: chunkPlaces,
  Corpses: rowPlaces, Loot: rowPlaces, Arrows: rowPlaces, Spits: rowPlaces, Impacts: rowPlaces, Portals: rowPlaces,
};
// The other members of the world, with the reason why no place of them is judged.
const openPlaces = {
  Defenses: 'the own buildings', Works: 'the work in the own buildings', Sites: 'every player knows the building places', Rallies: 'the own rally points',
  Plants: 'every player knows the plants', Wildlife: 'animals are public everywhere', Explored: 'the known ground itself',
  ...Object.fromEntries('Elapsed OriginX Ground CampLeft CampRight Clock Outcome People Guards CampEvents'.split(' ')
    .map(name => [name, 'has no place'])),
};

// Everything in a world that stands at a place which unexplored ground hides. A member without a decision has none
// here; `strangeMembers` names it.
const placesIn = (world, explored) => Object.entries(judgedPlaces).flatMap(([Member, read]) =>
  read(world[Member], explored).map(place => ({Member, ...place})));

const named = /(?:zombie|survivor)-\d+\.drop\.\d+|run\.(?:corpse|pile)\.\d+|carcass\.[\w.]+|zombie-\d+/g;
// The zombies, corpses and piles that a text names.
const namesIn = text => text.match(named) ?? [];
// Those that have a row in a world. The row of a dead zombie also gives the number of its corpse.
const shownIn = world => [...[...world.Hostiles, ...world.Bodies].flatMap(chunk => chunk.Ids),
  ...world.Bodies.flatMap(chunk => chunk.Targets).map(String), ...world.Corpses.map(({Id}) => Id),
  ...world.Loot.map(({Id}) => Id)];

// Every text in a value.
function textsOf(value) {
  if (typeof value === 'string') return value ? [value] : [];
  return value && typeof value === 'object' ? Object.values(value).flatMap(textsOf) : [];
}

// What a complete record tells about places: the undecided members, everything of the world that stands at a place, the
// zombies, corpses and piles with a row, those that the world names, and those that the rest of the record names.
//
// The host sends a guest the list of near things and the world in two messages. So the list can be newer than the world
// for a record. `early` holds the names of such a list with its revision, because their rows come with the next world.
function placesOf(row, world) {
  const explored = world.Explored.flatMap(chunk => chunk.Spans);
  const {nearby, ...views} = row.survivors.Views ?? {};
  const revision = row.snapshot.Revision;
  const ahead = nearby?.Revision > revision;
  const rest = {...row, survivors: {...row.survivors, World: null, Views: ahead ? views : row.survivors.Views}};
  const [inWorld, elsewhere] = [textsOf(world), textsOf(rest)];
  const names = texts => [...new Set(texts.flatMap(namesIn))];
  return {revision, early: ahead ? names(textsOf(nearby)).map(Id => ({Id, Revision: nearby.Revision})) : [],
    explored, map: row.campaign.Map.Explored, strange: strangeMembers(row), places: placesIn(world, explored),
    shown: shownIn(world), named: names(inWorld), heard: names(elsewhere),
    texts: ['record', ...new Set([...inWorld, ...elsewhere, ...textsOf(nearby)].filter(text => /portal/i.test(text)))]};
}

// ---------------------------------------------------------------------------------------------------------------
// Hidden facts.

// Outside the three public blocks these members have the name of a hidden one and tell only what is the player's own:
// his clock, his health, his things and the menus of his camp.
const ownTwins = [/^campClock\.(?:Day|Stage)$/, /^campWindow\.Quantity$/, /^hud\.Health$/,
  /^survivors\.Views\.camp\.Rows\[\]\.(?:Kind|TargetId)$/,
  /^survivors\.Views\.(?:external|own)(?:\.\d+)?\.Rows\[\]\.(?:Id|Quantity|Location\.(?:Kind|X|TargetId))$/,
  /^survivors\.Views\.external\.Header\.(?:Kind|TargetId)$/, /^survivors\.Views\.nearby\.(?:Header\.Count|Rows\[\]\.(?:Id|Kind))$/,
  /^survivors\.Views\.own\.Header\.SurvivorId$/, /^survivors\.Views\.status\.Header\.(?:Health|SurvivorId)$/,
  /^survivors\.Views\.status\.Header\.Hud\.(?:Left|Right)\.(?:Id|Quantity)$/,
  /^survivors\.Views\.status\.Header\.Teammates\[\]\.SurvivorId$/];

// The three public blocks. `strangeMembers` judges every member of them.
const decidedBlocks = new Set(['campaign', ...['World', 'Brief'].map(name => 'survivors.' + name)]);

// The names of all members of audit rows, which are the hidden facts of a run.
function secretNames(rows) {
  const names = new Set();
  const visit = value => {
    if (value === null || typeof value !== 'object') return;
    for (const [name, inner] of Object.entries(value)) {
      if (!Array.isArray(value)) names.add(name);
      visit(inner);
    }
  };
  rows.forEach(visit);
  return names;
}

// The place of the first member of a record that has the name of a hidden fact, or that nobody has decided about.
function secretMember(row, names) {
  const [strange] = strangeMembers(row);
  if (strange) return strange;
  const visit = (value, place) => {
    if (value === null || typeof value !== 'object') return null;
    if (Array.isArray(value)) {
      for (const entry of value) {
        const found = visit(entry, place + '[]');
        if (found) return found;
      }
      return null;
    }
    for (const name in value) {
      const at = place ? place + '.' + name : name;
      if (decidedBlocks.has(at)) continue;
      if (names.has(name) && !ownTwins.some(twin => twin.test(at))) return at;
      const found = visit(value[name], at);
      if (found) return found;
    }
    return null;
  };
  return visit(row, '');
}

// ---------------------------------------------------------------------------------------------------------------
// Silence.

// What may change in a game in which nothing happens, with the reason. Everything else that is new in a record is news
// for the player. A row of a list is named by its ID, such as `World.Sites[left.wall.1].Health`. A pattern is held
// against the place of a value and against `place=value`. It names the single members and never a whole block, because
// a warning could stand beside them.
const everChanging = [
  ['a clock or a counter of the records', /^(?:nowMilliseconds|frame|installedRevision|focusLosses)$|(?:^|\.)(?:Revision|RootTime)$/],
  ['the host time', /^(?:World|Brief)\.Elapsed$/],
  ['the input and the requests of the test itself', /^(?:runActions?|campaignContinue|direction|inputEvents|lastInput|acceptedIntents|lastAccepted\w+|aim|polledRight)\b/],
  ['the own body, which the test moves, and the view that follows it',
    /^(?:runPose|snapshot\.Participants\[[^\]]*\]\.Actor\.(?:PositionSubunits|Facing|ElapsedMilliseconds)$|spectator\.Camera$|hud\.Stamina|Brief\.Survivor\.X|Views\.status\.Header\.(?:Stamina|Hud\.(?:Rest|SprintBlock|AttackAt|AttackReady|FlinchAt)))\b/],
  ['what lies in reach of the own body, and how many targets E has there',
    /^(?:Views\.nearby|Views\.camp\.Header\.AtMainBuilding|campWindow\.(?:Reach|AtMainBuilding|Site|SiteList)|campaign\.Targets\.Count)\b/],
  ['people walk, turn, tire, eat and reach for things on their way through the day',
    /^World\.Actors\[[^\]]*\]\.(?:X|Y|Facing|Movement|Fatigue|EatAt|BagAt|BagOpen|ReachAt)$/],
  ['people come to the main building and leave it, and there they can change their role',
    /^World\.People\[[^\]]*\]\.AtMainBuilding$|^Views\.camp\.Rows\[\]\.Status=(?:Accepted|NotAtMainBuilding)$/],
  ['a warrior fetches better gear or arrows from the stash, puts them on and goes back to his post',
    /^World\.People\[[^\]]*\]\.(?:Activity=(?:CollectingEquipment|RestockingArrows|Guarding|Idle)|TargetId=foundation\.stash)$|^World\.Actors\[survivor-\d+\]\.Equipment\b|^Views\.camp\.Header\.Tools\[\]\.Stock$/],
  ['animals walk about', /^World\.Wildlife\[[^\]]*\]\.(?:X|Facing)$|^campArt\[\]=(?:left|right)\.wildlife\./],
  ['the sky moves and the drawing counts its work', /^campaign\.(?:Sky\.[XY]|Crowd|Wire)\b/],
  ['a survivor uncovers ground, and the mark of a player walks with him',
    /^(?:World\.Explored\b|campaign\.Map\.Explored\b|campaign\.Map\.Markers\[player-\d+\]\.X)/],
  ['the loudness of the sounds and how many play; `startedSince` gives the names of the new ones',
    /^sounds\.(?:Music|Ambience|Voices|Started|LoadMilliseconds|Played)\b/],
  ['the list of the other games in the network', /^discoveryRows\b/],
  ['the cues, the piece of music, the clock line and the notices are judged on their own',
    /^(?:campCues|sounds\.Piece|campClock\.(?:Text|Warning)|error|spectator\.(?:TransferNotice|FollowNotice)|campWindow\.Feedback|campaign\.Rally\.Message)\b/],
];
// People step, jump, land, turn, breathe, eat and carry things, and the two passive stand-ins of a test setup moan.
const livingSound = /^sounds\.Played\[\]=(?:(?:(?:step|turn|cloth|gear|breath|jump|land|eat|pocket|hand|equip)\.[\w.-]+|effort\.jump):survivor-\d+|zombie\.\w+:fixture\.camp\.\w+)$/;
// A zombie that comes into known ground is seen and heard there. That is no notice.
const zombieInSight = /^(?:World\.(?:Hostiles|Bodies|Spits|Impacts|Arrows)|Brief\.(?:Zombies|Bodies|Spits|Impacts))\b|^sounds\.Played\[\]=[\w.-]+:(?:zombie-\d+|run\.corpse\.\d+)$/;

const nameOf = entry => entry && typeof entry === 'object' && !Array.isArray(entry)
  ? String(entry.Id ?? entry.id ?? entry.BindingId ?? '') : '';
const changing = text => everChanging.some(([, pattern]) => pattern.test(text));

// The game goes on while the records of four players are judged, and the places are the same in all of them. So each
// place is one node: it is held against the exceptions once, and no text is built for a value that is not new.
const placeNode = place => ({place, leftOut: place !== '' && changing(place), below: new Map(), known: new Set(),
  texts: new Map()});
function nodeBelow(node, name, inList) {
  const key = inList ? '[' + name + ']' : '.' + name;
  let child = node.below.get(key);
  if (!child) {
    const at = inList ? node.place + key : node.place && node.place !== 'survivors' ? node.place + key : name;
    node.below.set(key, child = placeNode(at));
  }
  return child;
}

// Visits every value of a record that is not left out, with the node of its place.
function eachValue(node, value, visit) {
  if (node.leftOut) return;
  if (value === null || typeof value !== 'object') visit(node, String(value));
  else if (Array.isArray(value)) for (const entry of value) eachValue(nodeBelow(node, nameOf(entry), true), entry, visit);
  else for (const name in value) eachValue(nodeBelow(node, name, false), value[name], visit);
}

// The sounds of a record that started after another one. A record keeps the names of the newest sounds and counts all of
// them. So a warning that played before and plays again is found too. After a new start of the count all are new.
function startedSince(before, row) {
  const played = row.sounds?.Played ?? [];
  const count = row.sounds?.Started - before.sounds?.Started;
  return played.slice(count >= 0 ? Math.max(0, played.length - count) : 0).map(name => 'sounds.Played[]=' + name);
}

// Gives what is new in a record since `before`: every value that has not stood there and every sound that started,
// without the ever changing ones. A value that went away is no news.
function newsSince(before) {
  const root = placeNode('');
  eachValue(root, before, (node, value) => node.known.add(value));
  const newsText = (node, value) => {
    const text = node.place + '=' + value;
    return /=(?:null)?$/.test(text) || changing(text) ? null : text;
  };
  return row => {
    const news = new Set();
    eachValue(root, row, (node, value) => {
      if (node.known.has(value)) return;
      if (!node.texts.has(value)) node.texts.set(value, newsText(node, value));
      const text = node.texts.get(value);
      if (text) news.add(text);
    });
    for (const sound of startedSince(before, row)) if (!livingSound.test(sound)) news.add(sound);
    return [...news];
  };
}

module.exports = {everChanging, newsSince, zombieInSight, publicMembers, strangeMembers, judgedPlaces, openPlaces,
  placesOf, textsOf, contains, HalfStep, meantPlace, secretNames, secretMember};
