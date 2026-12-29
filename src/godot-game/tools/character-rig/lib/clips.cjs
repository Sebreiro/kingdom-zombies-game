'use strict';

// The clip library of one body: every clip as sampled joint angles, the facts the game needs about them, and the lists
// that say which clips feed which input of the animation tree. The motion itself is authored in the modules below,
// once for all bodies; the solver fits it to the measurements and the posture of each body.

const {AIM_LIMIT, BRACE, DRAW, STAGES, STEPS, bowPoses} = require('./bow.cjs');
const {DIGS, FORAGE, GATHER, PACK_SWITCH, SEARCH, WORK_CONTACT, actions} = require('./actions.cjs');
const {ADDITIVE, death} = require('./falls.cjs');
const {GAITS, gaits} = require('./gaits.cjs');
const {GRIP, solver} = require('./solve.cjs');
const {IDLE, guards, stances} = require('./stances.cjs');
const {CONTACT, FOLLOW, strikes} = require('./strikes.cjs');

const HANDS = [['F', 'front'], ['B', 'back']];
const HANDED = ['punch', 'thrust', 'swing'];
const PAIRED = ['thrust', 'swing'];

const STRIKES = [
  ...['right', 'left'].flatMap((hand) => HANDED.flatMap((style) => ['a', 'b'].map((turn) =>
    'strike_' + hand + '_' + style + '_' + turn))),
  ...PAIRED.flatMap((right) => PAIRED.map((left) => 'strike_both_' + right + '_' + left)),
];
// When the left blow of a strike with both hands lands.
const SECOND_CONTACT = Math.round((FOLLOW + CONTACT.swing * (1 - FOLLOW)) * 100) / 100;
const BAG = ['bag_open', 'bag_search', 'bag_close', 'pocket_open', 'pocket_search', 'pocket_close'];
const FIDGETS = ['fidget_a', 'fidget_b', 'fidget_c'];
const BOW = HANDS.flatMap(([, hand]) => STAGES.map(([stage]) => 'bow_' + stage + '_' + hand));

// Clips an upper-body action can use over moving legs, and clips that take the whole body.
const UPPER = [...STRIKES, 'spit', 'hammer', 'chop', 'carry', 'reach', 'eat', ...BAG];
const FULL = ['sit', 'gather', 'forage', 'death', ...STRIKES, 'spit', 'hammer', 'chop', 'reach', 'eat', ...BAG];

function library(spec, J, bones) {
  const solve = solver(spec, J, bones);
  const legs = gaits(spec, J, solve);
  const stand = stances(spec);
  const act = actions(spec, J);
  const blows = strikes(spec, stand.ready);
  const clips = [];

  const add = (name, length, loop, pose, extra = {}) => {
    const count = Math.max(1, Math.round(length * (extra.fps ?? 30)));
    const samples = [];
    for (let index = 0; index <= count; index++) {
      const t = length * index / count;
      const authored = pose(loop && index === count ? 0 : t);
      samples.push({t, pose: extra.solved ? authored : solve.solve(authored)});
    }
    clips.push({name, length, loop, samples, ...extra});
  };

  add('idle', IDLE, true, stand.idle, {fps: 12});
  add('idle_tired', IDLE, true, stand.idleTired, {fps: 15});
  add('idle_ready', IDLE, true, stand.idleReady, {fps: 15});
  for (const key of ['a', 'b', 'c']) add('fidget_' + key, 3.2, false, stand.fidgets[key], {fps: 24});
  for (const name of Object.keys(GAITS)) add(name, 1, true, legs.gait(name), {fps: 40, solved: true});
  add('turn', 1, false, stand.turn, {fps: 30});
  add('skid', 0.3, false, stand.skid, {fps: 60});
  add('jump', 0.8, false, (t) => ({...stand.jump(t), air: true}), {fps: 48});
  add('land', 0.3, false, stand.land, {fps: 60});
  for (const [name, pose] of Object.entries(blows)) add('strike_' + name, 1, false, pose, {fps: 60});
  add('spit', 1, false, act.spit);
  add('bag_open', 0.55, false, act.bagOpen, {fps: 60});
  add('bag_search', SEARCH, true, act.bagSearch, {fps: 24});
  add('bag_close', 0.4, false, act.bagClose, {fps: 60});
  add('pocket_open', 0.55, false, act.pocketOpen, {fps: 40});
  add('pocket_search', SEARCH, true, act.pocketSearch, {fps: 24});
  add('pocket_close', 0.4, false, act.pocketClose, {fps: 40});
  const bow = bowPoses(spec, solve);
  for (const [side, hand] of HANDS) {
    for (const {name, pose} of bow(side)) add('bow_' + name + '_' + hand, 1, false, pose, {fps: STEPS, solved: true});
  }
  add('hammer', 1, true, act.hammer, {fps: 48});
  add('chop', 1, true, act.chop, {fps: 48});
  add('carry', 0.8, true, act.carry);
  add('reach', 1, false, act.reach);
  add('eat', 1, false, act.eat, {fps: 40});
  add('sit', 4, true, act.sit, {fps: 12});
  add('gather', GATHER, true, act.gather, {fps: 20});
  add('forage', FORAGE, true, act.forage, {fps: 40, marks: DIGS});
  add('death', 1, false, death(spec, J, solve), {fps: 48, solved: true});
  for (const [name, pose] of Object.entries(ADDITIVE)) {
    add(name, 0.1, false, () => pose, {fps: 10, solved: true, additive: true});
  }

  for (const [name, pose] of Object.entries(guards)) add(name, 0.1, false, () => pose, {fps: 10});

  const phases = Object.fromEntries(Object.keys(GAITS).map((name) => [name, legs.facts(name)]));
  return {clips, gaits: phases, solver: solve};
}

// The numbers a rig scene carries as metadata: the distance of one gait cycle in rig pixels, the phases in which each
// foot is down (near foot down and up, far foot down and up), the moments the game times effects by, and the length of
// every clip in seconds.
function facts({gaits: gaitFacts, clips}) {
  const rows = {};
  for (const [name, {stride}] of Object.entries(gaitFacts)) rows['stride_' + name] = stride;
  for (const [name, {front, back}] of Object.entries(gaitFacts)) rows['steps_' + name] = [...front, ...back];
  for (const [style, at] of Object.entries(CONTACT)) rows['contact_' + style] = at;
  rows.contact_second = SECOND_CONTACT;
  for (const [work, at] of Object.entries(WORK_CONTACT)) rows['contact_' + work] = at;
  rows.contact_forage = DIGS;
  rows.bag_front = PACK_SWITCH;
  for (const {name, length} of clips) rows['length_' + name] = length;
  return rows;
}

module.exports = {
  AIM_LIMIT, BAG, BOW, BOW_POINTS: STAGES, BRACE, CONTACT, DIGS, DRAW, FIDGETS, FULL, GAITS, GRIP, PACK_SWITCH,
    SECOND_CONTACT, STRIKES,
  UPPER, WORK_CONTACT, facts, library,
};
