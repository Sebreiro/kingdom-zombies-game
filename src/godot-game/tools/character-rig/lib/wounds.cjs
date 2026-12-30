'use strict';

// What a blow does to a body that stays on its feet, as additive layers, and the hand on a wound.
//
// An additive layer holds only the angles it adds, and the game scales it. The poses here are written as changes of a
// whole body with its feet on the ground: on guard for the blows, at rest for a wound. The layer is the difference that
// the solver finds. So the pelvis can give way and the knees bend, and the feet still stay where they are.

const {blank} = require('./pose.cjs');
const {STAND} = require('./stances.cjs');

// Each entry names what it adds.
const LAYERS = {
  // A fist in the face: the head flies back, the chest follows it, the hands come up late.
  hit_head: {hipsX: -5, hipsY: 2, hips: -4, spine: -7, chest: -9, neck: -12, head: -22, twist: -8, shrug: 6, shF: 12,
    elF: 16, shB: 18, elB: 18},
  // A thrust in the belly: the body closes over it, the seat goes back, the arms fly forward.
  hit_fold: {hipsX: -17, hipsY: 9, hips: 13, spine: 19, chest: 14, neck: 7, head: 9, shrug: 5, shF: 30, elF: 12,
  shB: 38, elB: 10, wrF: -10, wrB: -10},
  // A swing from the side: the shoulders turn away with it, the head follows, one knee gives.
  hit_turn: {hipsX: -7, hipsY: 8, hips: -5, spine: 3, chest: 9, neck: 9, head: 17, twist: 21, turn: 6, shrug: 7,
  shF: -34, elF: 26, shB: 32, elB: 26, foF: 0.12},
  // A blow from behind: the belly and the chest shoot forward, head and arms stay behind.
  hit_back: {hipsX: 17, hipsY: 7, hips: -10, spine: -12, chest: -16, neck: -5, head: -12, shrug: 5, shF: -92, elF: 22,
    shB: -70, elB: 20},
  // Badly hurt: bent over the wound, the knees soft, the head low.
  hurt: {hipsX: -3, hipsY: 6, hips: 4, spine: 9, chest: 8, neck: 2, head: 3, shrug: 4, twist: -3},
  // Before a dead body strikes: it rears up and leans away, and the head stays on its prey. The strike under it draws
  // the arm back and has begun its step. The slow wind-up of a zombie would stand still in that step, so this layer
  // puts the far foot down again.
  windup: {hipsX: -5, hipsY: 2, By: -4.5, hips: -13, spine: -14, chest: -15, neck: 16, head: 23, shrug: 9},
};

function wounds(solver, guard) {
  const whole = (base, extra) => solver.solve(Object.fromEntries(Object.entries({...base, neck: 0, head: 0})
    .filter(([key, value]) => typeof value === 'number' && key !== 'look')
    .map(([key, value]) => [key, value + (extra[key] ?? 0)])));
  return Object.fromEntries(Object.entries(LAYERS).map(([name, extra]) => {
    const base = name === 'hurt' ? STAND : guard;
    const rest = whole(base, {});
    const hit = whole(base, extra);
    return [name, Object.fromEntries(Object.keys(blank()).map((key) => [key, (hit[key] ?? 0) - (rest[key] ?? 0)]))];
  }));
}

// A hand pressed on the side, one still pose for each hand. The game lays the arm of this pose over the rest of the
// body, as it does with a raised shield, so the hand stays on the wound while the body walks.
const presses = Object.fromEntries([['F', 'right'], ['B', 'left']].map(([side, hand]) => ['press_' + hand,
  {...blank(), ['sh' + side]: 20, ['el' + side]: 90, [side + '@wound']: 1, ['wr' + side]: 26}]));

module.exports = {presses, wounds};
