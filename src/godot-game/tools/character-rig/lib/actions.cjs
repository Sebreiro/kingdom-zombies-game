'use strict';

// Everything a character does with its hands besides fighting: searching the backpack or the pockets, eating, reaching,
// carrying, working and gathering, and the clips of sitting, spitting and dying.

const {RAD, ankleOf, blank, rotate} = require('./pose.cjs');
const {timeline} = require('./keys.cjs');
const {STAND} = require('./stances.cjs');

const TAU = Math.PI * 2;

// The pack hangs in front of the belly: offset of its bone from the place on the back, in pixels.
const PACK_FRONT = {packX: 25, packY: 45, pack: 0};
// How far the flap opens, in degrees.
const FLAP = 238;

// When the pack passes the side of the body: from this second of `bag_open` the front layers show it, and from this
// second of `bag_close` the back layers again.
const PACK_SWITCH = [0.2, 0.24];

const SEARCH = 2;
const GATHER = 2;
const FORAGE = 3;

// When the blow of a work clip lands, in seconds.
const WORK_CONTACT = {hammer: 0.5, chop: 0.45};
// When the fingers of the near hand go into the ground in `forage`, in seconds: the hand is lowest then.
const DIGS = [0.5, 1.2];

function actions(spec, J) {
  const over = (keys, options) => {
    const at = timeline(keys, options);
    return (t) => ({...STAND, ...at(t)});
  };
  const loop = (t, cycles, late = 0) => Math.sin(TAU * (t * cycles - late));

  // ---- the bag ----------------------------------------------------------------------------------------------------
  // Searching: the head looks into the pack, the far hand holds it from below, the near hand digs with the elbow out.
  const looking = {
    hipsX: -4, hipsY: 5, Fx: -17, Bx: 10, hips: -2, spine: 6, chest: 9, twist: 3, look: 33, shrug: 2,
    shF: 20, elF: 80, foF: 0.4, wrF: 6, shB: 26, elB: 70, wrB: 30, ...PACK_FRONT, flap: FLAP,
    'F@packin': 1, 'F@packtop': 0, 'F@packflap': 0, 'B@packlow': 1, 'F@behind': 0, 'F@strap': 0,
  };
  const rest = {
    ...STAND, packX: 0, packY: 0, pack: 0, flap: 0, foF: 0, 'F@packin': 0, 'F@packtop': 0, 'F@packflap': 0,
      'B@packlow': 0, 'F@behind': 0, 'F@strap': 0,
  };
  const bagOpen = over([
    [0, rest],
    // The near hand goes over the shoulder strap to the pack, the shoulder drops back.
    [0.11, {twist: -9, turn: -2, hipsX: 2, spine: -2, chest: -4, look: 7, 'F@behind': 1, shB: 14, elB: 34, packX: 0,
      packY: 0}],
    [0.17, {packX: 4, packY: 12, pack: 10, 'F@behind': 1, 'F@packflap': 0, foF: 0}],
    // It swings low round the near side and lands against the belly, where the far hand catches it.
    [0.25, {packX: 22, packY: 54, pack: -16, 'F@behind': 0, 'F@packflap': 1, twist: 3, chest: 6, hipsX: -2, hipsY: 7,
      look: 18, 'B@packlow': 0.6, foF: 0.3}],
    [0.32, {packX: 31, packY: 42, pack: -9, 'B@packlow': 1, twist: 5, hipsX: -5, chest: 7}],
    // The near hand throws the flap open and goes in.
    [0.38, {packX: 24, packY: 47, pack: 4, flap: 8, 'F@packflap': 1, 'F@packtop': 0, hipsY: 5}],
    [0.44, {flap: 120, 'F@packflap': 0, 'F@packtop': 1, 'F@packin': 0, look: 28}], [0.5, {flap: FLAP + 14}],
    [0.55, looking],
  ]);
  // Digs twice, lifts something to the light for a moment, and digs on.
  const bagSearch = over([
    [0, {...looking, wrF: 6}],
    [0.2, {'F@packin': 0.45, 'F@packtop': 0.55, wrF: 22, packY: 43.8, pack: 2.5, flap: FLAP - 7, twist: 0, chest: 8,
      look: 31}],
    [0.42, {'F@packin': 1, 'F@packtop': 0, wrF: -8, packY: 46.4, pack: -2.5, flap: FLAP + 8, twist: 6, chest: 11,
      look: 35, shrug: 0}],
    [0.6, {'F@packin': 0.6, 'F@packtop': 0.4, wrF: 18, packY: 44, pack: 1, flap: FLAP - 3, twist: 3}],
    [0.8, {'F@packin': 1, 'F@packtop': 0, wrF: -4, packY: 46.6, pack: -2, flap: FLAP + 6, twist: 6, look: 34,
      shrug: 1}],
    [1.08, {'F@packin': 0, 'F@packtop': 1, wrF: 34, packY: 43.6, pack: 3, flap: FLAP - 8, twist: -2, chest: 6,
      look: 27, shrug: 4, hipsX: -5}],
    [1.4, {'F@packin': 0, 'F@packtop': 1, wrF: 46, packY: 44.4, pack: 1, flap: FLAP, twist: -1, chest: 6, look: 25,
      shrug: 3}],
    [1.7, {'F@packin': 1, 'F@packtop': 0, wrF: -6, packY: 46.4, pack: -2, flap: FLAP + 6, twist: 5, chest: 10,
      look: 34, shrug: 1, hipsX: -3.4}],
  ], {period: SEARCH});
  const bagClose = over([
    [0, looking], [0.05, {'F@packin': 0, 'F@packtop': 1, flap: FLAP - 20}],
    [0.1, {flap: 0, 'F@packtop': 0, 'F@packflap': 1, look: 24, packX: 25, packY: 46, pack: 2}],
    [0.16, {packX: 27, packY: 53, pack: -12, 'F@packflap': 1, 'B@packlow': 0.5, twist: 3, hipsY: 7, chest: 7,
      foF: 0.2}],
    [0.235, {packX: 8, packY: 24, pack: 12, 'F@packflap': 0.2, 'F@behind': 0.8, 'B@packlow': 0, twist: -10, chest: -3,
      spine: -2, hipsX: 2, look: 8, shB: 14, elB: 30, foF: 0}],
    [0.3, {packX: -4, packY: -4, pack: -5, 'F@packflap': 0, 'F@behind': 0.35, 'F@strap': 0.3, twist: -7, shrug: 4,
      hipsY: 4, look: 2}],
    [0.35, {packX: 0, packY: 2, pack: 2, 'F@behind': 0, 'F@strap': 0.2, shrug: -1}], [0.4, rest],
  ]);

  const patting = {
    hipsX: -2, hipsY: 3.4, Fx: -15, Bx: 7, spine: 4, chest: 6, look: 27, twist: -1, shF: 6, elF: 40, wrF: 6, shB: 20,
      elB: 66, wrB: 14, 'F@pocket': 1, 'F@rear': 0, 'F@belt': 0, 'B@belt': 1, 'B@chest': 0,
  };
  const empty = {...STAND, 'F@pocket': 0, 'F@rear': 0, 'F@belt': 0, 'B@belt': 0, 'B@chest': 0};
  const pocketOpen = over([
    [0, empty], [0.16, {look: 12, 'F@belt': 0.8, 'F@pocket': 0.2, 'B@belt': 0.5, elF: 50, chest: 3}],
    [0.3, {'F@belt': 0.5, 'F@pocket': 0.5, look: 24, 'B@belt': 1, chest: 6}], [0.55, patting],
  ]);
  const pocketSearch = over([
    [0, patting], [0.18, {wrF: 16}], [0.36, {wrF: 2, 'F@pocket': 1, look: 29}],
    [0.62, {'F@pocket': 0.15, 'F@rear': 0.85, twist: -8, look: 15, 'B@belt': 1, wrF: 12, hipsX: 1}],
    [0.8, {'F@pocket': 0, 'F@rear': 1, twist: -9, wrF: 26, 'B@chest': 0, 'B@belt': 1}],
    [0.98, {'F@rear': 1, wrF: 10, look: 13}],
    [1.24, {'F@rear': 0, 'F@belt': 0.6, 'F@pocket': 0.4, twist: 3, look: 25, 'B@belt': 0, 'B@chest': 1, wrB: 40,
      hipsX: -2}],
    [1.42, {'B@chest': 0.75, wrB: 26, look: 21}], [1.58, {'B@chest': 1, wrB: 42}],
    [1.8, {'F@belt': 0, 'F@pocket': 1, 'B@chest': 0.2, 'B@belt': 0.8, look: 26, twist: 0}],
  ], {period: SEARCH});
  const pocketClose = over([
    [0, patting], [0.12, {'F@pocket': 0.7, look: 16, chest: 3, 'B@belt': 0.6}],
    [0.26, {'F@pocket': 0, 'B@belt': 0, look: 1, chest: 0, shF: -7, elF: 22, shB: 1, elB: 22, wrF: 0}], [0.4, empty],
  ]);

  // ---- small acts -------------------------------------------------------------------------------------------------
  const eat = over([
    [0, {...STAND, 'F@mouth': 0, 'F@belly': 0}],
    [0.12, {'F@belly': 0.5, 'F@mouth': 0, elF: 60, look: 9, wrF: 20}],
    [0.26, {'F@belly': 0, 'F@mouth': 1, look: 8, wrF: 38, chest: 3, twist: 2, shB: 8, elB: 22}],
    [0.33, {look: -2, 'F@mouth': 0.95}], [0.4, {look: 7, 'F@mouth': 1}], [0.47, {look: -3, 'F@mouth': 0.93}],
    [0.54, {look: 6, 'F@mouth': 1, wrF: 34}], [0.66, {'F@mouth': 0.35, 'F@belly': 0.4, look: 3, wrF: 14}],
    [0.74, {look: 7}], [0.81, {look: 3, 'F@mouth': 0, 'F@belly': 0.25}], [0.88, {look: 5, 'F@belly': 0}],
    [1, {...STAND, 'F@mouth': 0, 'F@belly': 0}],
  ]);

  // Reaches down and forward for a thing, takes it and brings it to the body.
  const reach = over([
    [0, {...STAND, 'F@belt': 0}],
    [0.3, {hipsX: -5, hipsY: 21, Fx: -18, Ft: -16, Bx: 15, hips: 12, spine: 17, chest: 13, look: 24, twist: 8, turn: 3,
      shF: 86, elF: 12, wrF: -10, shB: -14, elB: 26}],
    [0.46, {hipsX: -4, hipsY: 23, Ft: -18, shF: 90, elF: 8, wrF: 14, chest: 14, look: 25, twist: 9}],
    [0.7, {hipsX: -2, hipsY: 8, Fx: -18, Ft: 0, Bx: 15, hips: 4, spine: 7, chest: 5, look: 16, twist: 1, turn: 0,
      shF: 30, elF: 88, wrF: 16, 'F@belt': 0.6, shB: 4, elB: 26}],
    [0.84, {'F@belt': 0.3, look: 6, hipsY: 3}], [1, {...STAND, 'F@belt': 0}],
  ]);

  const carry = (t) => {
    const bob = loop(t / 0.8, 1);
    return {
      ...STAND, spine: -4 + 0.6 * bob, chest: -3 - 0.6 * bob, look: 1, shrug: -1.5 + 0.6 * bob, twist: 1,
      shF: 40 + 1.4 * bob, elF: 66, wrF: 24, shB: 46 + 1.4 * bob, elB: 62, wrB: 24, hipsY: 4, hipsX: -2, aim: true,
    };
  };

  const spit = over([
    [0, {...STAND, look: undefined}],
    [0.3, {hipsX: -7, hipsY: 6, spine: -7, chest: -10, neck: -14, head: -12, shrug: 5, shF: -16, shB: -20, elF: 34,
      elB: 36}],
    [0.5, {hipsX: -8, hipsY: 7, spine: -8, chest: -11, neck: -16, head: -16, shrug: 7}],
    [0.6, {hipsX: 8, hipsY: 9, spine: 9, chest: 11, neck: 14, head: 2, shrug: 0, shF: 18, shB: 22, elF: 20, elB: 20}],
    [0.72, {hipsX: 9, hipsY: 9, spine: 9, chest: 10, neck: 15, head: 6}],
    [1, {...STAND, neck: 0, head: 0, shrug: 0}],
  ]);

  // ---- work -------------------------------------------------------------------------------------------------------
  // Hammering at chest height: the far hand steadies the work, the wrist snaps at the blow.
  const hammer = over([
    [0, {aim: true, hipsX: -2, hipsY: 6, Fx: -24, Fy: 0, Ft: 0, Bx: 14, hips: 2, spine: 7, chest: 6, look: 9, twist: 3,
      turn: 1, shrug: 1, shF: 46, elF: 62, wrF: -20, shB: 74, elB: 18, wrB: 10}],
    [0.26, {hipsX: -6, hipsY: 5, spine: 2, chest: -1, look: 11, twist: -6, turn: -2, shrug: 5, shF: 86, elF: 104,
      wrF: 20}],
    [0.36, {shF: 88, elF: 92, wrF: 16, hipsX: -5}],
    [0.5, {hipsX: 3, hipsY: 9, spine: 9, chest: 9, look: 9, twist: 7, turn: 2, shrug: 0, shF: 54, elF: 34, wrF: -30,
      shB: 73, elB: 20}],
    [0.57, {shF: 57, elF: 40, wrF: -14, hipsX: 3, shB: 75, elB: 18}], [0.72, {shF: 50, elF: 56, wrF: -22, spine: 8,
      twist: 5}],
  ], {period: 1});

  // Felling with an axe: both hands on the haft, a full turn of the trunk and a deep blow at waist height.
  const chop = over([
    [0, {aim: true, hipsX: -2, hipsY: 12, Fx: -32, Fy: 0, Ft: -6, Bx: 19, hips: 5, spine: 9, chest: 8, look: 12,
      twist: -1, turn: 1, shrug: 1, shF: 22, elF: 58, wrF: -22, shB: 40, elB: 40, 'B@haft': 1}],
    [0.24, {hipsX: -12, hipsY: 7, Ft: 0, hips: -1, spine: -2, chest: -5, look: 9, twist: -9, turn: -5, shrug: 6,
      shF: 98, elF: 96, wrF: 8, 'B@haft': 1}],
    [0.31, {hipsX: -10, shF: 104, elF: 88, wrF: 10}],
    [0.38, {shF: 84, elF: 40, wrF: -20, twist: -1}],
    [0.45, {hipsX: 7, hipsY: 20, Ft: -30, hips: 9, spine: 15, chest: 13, look: 15, twist: 1, turn: 5, shrug: -1,
      shF: 46, elF: 28, wrF: -44, 'B@haft': 1}],
    [0.53, {hipsX: 8, hipsY: 21, Ft: -30, spine: 15, chest: 13, shF: 42, elF: 30, wrF: -42}],
    [0.74, {hipsX: 3, hipsY: 16, Ft: -16, hips: 7, spine: 12, chest: 10, twist: 0, turn: 2, shF: 26, elF: 50,
      wrF: -32}],
  ], {period: 1});

  // Kneeling on the near knee, both hands working in the plants, one pulling while the other goes in.
  const gather = (t) => {
    const u = t / GATHER;
    const pull = 0.5 + 0.5 * loop(u, 2);
    const other = 1 - pull;
    return {
      ...blank(), aim: true, hipsX: -10, hipsY: 57 + 1.5 * loop(u, 2, 0.1), Fx: -64, Fy: 2.4, Ft: -74, Bx: 24, By: 0,
        Bt: 0, hips: 10, spine: 21 + 3 * loop(u, 2, 0.1), chest: 18 + 3 * loop(u, 1), look: 40 + 4 * loop(u, 1, 0.2),
      twist: 7 * loop(u, 2, 0.05), shF: 52 - 22 * pull, elF: 6 + 52 * pull, wrF: 8 + 22 * loop(u, 2, 0.15),
      shB: 60 - 24 * other, elB: 6 + 54 * other, wrB: 8 - 22 * loop(u, 2, 0.15),
    };
  };

  // Lowers the pelvis of a body that kneels on its near knee until that knee rests on the ground: the shin lies from
  // the ankle to the knee, and the pelvis stands over the knee on the thigh.
  const kneel = (pose) => {
    const long = (from, to) => Math.hypot(to[0] - from[0], to[1] - from[1]);
    const leg = spec.scale * spec.legs;
    const ankle = ankleOf(J, spec.scale, pose.Fx * leg, pose.Fy * leg, pose.Ft);
    const height = -9 * spec.scale * spec.limb;
    const knee = ankle[0] + Math.sqrt(long(J.knee, J.ankle) ** 2 - (height - ankle[1]) ** 2);
    const socket = rotate([J.hip[0] - J.hips[0], J.hip[1] - J.hips[1]], pose.hips * RAD);
    const ahead = knee - J.hips[0] - pose.hipsX * spec.scale - socket[0];
    const top = height - Math.sqrt(long(J.hip, J.knee) ** 2 - ahead ** 2) - socket[1];
    return {...pose, hipsY: (top - J.hips[1]) / spec.scale};
  };

  // Searching the ground: down on the near knee with the back bent low, the far hand on the raised knee. The near hand
  // goes into the soil ahead twice and drags it to the body, then it brings up what it holds and the head looks at it.
  // So far down a body loses a part of its own hunch (`limp`), or the head of a zombie would hang on its knee.
  const ready = {hipsX: -10, hips: 28, spine: 36, chest: 26, look: 54, twist: 7, whF: 44};
  const reaching = {hipsX: -6, hips: 34, spine: 43, chest: 31, look: 60, twist: 11, soilFy: -3, whF: 14};
  const dragged = {hipsX: -14, hips: 32, spine: 40, chest: 28, look: 64, twist: -3, soilFy: -0.8, whF: -24};
  const seen = {hipsX: -13, hips: 13, spine: 20, chest: 11, look: 34, twist: 1, soilFx: 60, soilFy: 88, whF: 108};
  const searching = over([
    [0, {...blank(), Fx: -64, Fy: 2.4, Ft: -74, Bx: 24, 'B@knee': 1, wrB: 20, 'F@soil': 1, limp: 0.6, ...ready,
      hips: 22, spine: 29, chest: 19, look: 48, twist: 3, soilFx: 66, soilFy: 44, whF: 52}],
    [0.34, {...ready, soilFx: 86, soilFy: 22}], [DIGS[0], {...reaching, soilFx: 80}],
    [0.82, {...dragged, soilFx: 46}], [1.04, {...ready, soilFx: 76, soilFy: 20}], [DIGS[1], {...reaching, soilFx: 74}],
    [1.54, {...dragged, soilFx: 40}], [2, seen], [2.25, {...seen, whF: 126, soilFy: 90, look: 32}],
    [2.5, {...seen, whF: 104, look: 35}],
  ], {period: FORAGE});
  const forage = (t) => kneel(searching(t));

  // Resting on something low: elbows on the knees, the head sinking and rising with the breath.
  const sit = (t) => {
    const breath = loop(t / 4, 1);
    const late = loop(t / 4, 1, 0.12);
    return {
      ...blank(), aim: true, hipsX: -6, hipsY: -J.hips[1] / spec.scale - 24 * spec.depth, Fx: 58, Bx: 45,
      hips: -4, spine: 23 - 1 * breath, chest: 19 - 1.8 * breath, look: 14 + 2.6 * late, shrug: 1 + 1.4 * breath,
      shF: 22, elF: 66, wrF: 8, shB: 28, elB: 64, wrB: 8,
    };
  };

  // A deep chest carries the pack farther back, so it has a longer way to the front.
  const way = (16 * spec.depth + 9) / PACK_FRONT.packX;
  const round = (clip) => (t) => {
    const pose = clip(t);
    return {...pose, packX: pose.packX * way};
  };
  return {bagOpen: round(bagOpen), bagSearch: round(bagSearch), bagClose: round(bagClose), pocketOpen, pocketSearch,
    pocketClose, eat, reach, carry, spit, hammer, chop, gather, forage, sit};
}

module.exports = {DIGS, FORAGE, GATHER, PACK_SWITCH, SEARCH, WORK_CONTACT, actions};
