'use strict';

// The blows with the whole body: the heavy blow of each hand, the kick, and the stumble of somebody who got one.
//
// The times of these clips are seconds, not fractions of an interval. A heavy blow comes in four parts: the body winds
// up, holds the wind-up, lets go, and is carried on by its own weight before it finds back into the guard. The game
// may stay in the held part for as long as the host counts the wind-up. Arm angles are world directions, as in
// strikes.cjs.

const {clamp, timeline} = require('./keys.cjs');
const {silhouette} = require('./silhouette.cjs');

// The heavy blow: the part of the clip that is the held wind-up, the moment the blow lands and the length.
const HEAVY = {held: [0.2, 0.32], contact: 0.4, length: 1.2};
// The kick: the knee is highest, the foot lands, and the length.
const KICK = {chamber: 0.07, contact: 0.14, length: 0.7};
const STAGGER = 0.75;

const [WOUND, LOOSE] = HEAVY.held;
const LAND = HEAVY.contact;

// The feet of a heavy blow. The front foot is drawn back in the wind-up and stamps down far in front just before the
// blow lands; the rear foot turns on its toes and is dragged along by the weight of the blow.
const stamp = (guard, reach, drag, heel) => [
  [0, {Bx: guard.Bx, By: 0, Bt: 0, Fx: guard.Fx, Fy: 0, Ft: 0}],
  [0.1, {By: 5, Bt: -6}], [WOUND, {Bx: guard.Bx - 9, By: 0, Bt: -22, Fx: guard.Fx, Ft: 0}],
  [LOOSE, {Bx: guard.Bx - 9, By: 0, Bt: -26, Ft: 0}], [LOOSE + 0.035, {By: 9, Bt: 10}],
  [LAND - 0.01, {Bx: guard.Bx + reach, By: 0, Bt: 0}], [LAND, {Fx: guard.Fx, Fy: 0, Ft: -heel}],
  [0.45, {Fx: guard.Fx, Fy: 1, Ft: -heel - 8}], [0.56, {Fx: guard.Fx + drag, Fy: 0, Ft: -heel * 0.7}],
  [0.76, {Fx: guard.Fx + drag, Fy: 0, Ft: -heel * 0.3, Bx: guard.Bx + reach, By: 0, Bt: 0}],
  [0.87, {Fy: 4, Ft: -14, Bt: 6}], [0.97, {Fx: guard.Fx, Fy: 0, Ft: 0, By: 0, Bt: 0}],
  [1.04, {By: 4, Bt: -6}], [1.14, {Bx: guard.Bx, By: 0, Bt: 0}],
];

function heavies(guard) {
  const g = guard;
  const end = [HEAVY.length, g];
  const settled = {hips: 3, spine: 5, chest: 4, turn: -2, twist: -3, shrug: 2, look: 3, foF: 0, foB: 0, wrF: 0, wrB: 0};
  const blows = {
    // The haymaker: the fist hangs far behind the body and comes round in one wide arc.
    right_punch: [stamp(g, 38, 20, 56), [
      [0, g],
      [WOUND, {hipsX: -17, hipsY: 14, hips: -5, spine: -5, chest: -7, twist: -15, turn: -6, shrug: 3, look: 2, shF: -66,
        elF: 40, wrF: 6, shB: 78, elB: 62}],
      [LOOSE, {hipsX: -20, hipsY: 18, hips: -6, spine: -6, chest: -10, twist: -17, turn: -7, shrug: 4, look: 2,
        shF: -80, elF: 46, wrF: 12, shB: 84, elB: 54}],
      [0.365, {shF: 8, elF: 66, foF: 0.25, twist: 0, shB: 52, elB: 88}],
      [LAND, {hipsX: 23, hipsY: 20, hips: 11, spine: 12, chest: 10, twist: 16, turn: 7, shrug: 7, look: 0, shF: 92,
        elF: 14, wrF: 0, foF: 0.06, shB: 4, elB: 104}],
      [0.44, {hipsX: 27, hipsY: 23, hips: 13, spine: 16, chest: 13, twist: 18, shF: 88, elF: 26, foF: 0.2}],
      [0.55, {hipsX: 32, hipsY: 31, hips: 18, spine: 24, chest: 17, twist: 17, turn: 7, shrug: 3, look: 14, shF: 46,
        elF: 62, foF: 0.42, shB: -40, elB: 52}],
      [0.68, {hipsX: 21, hipsY: 25, hips: 15, spine: 20, chest: 14, twist: 12, look: 10, shF: 14, elF: 70, foF: 0.2,
        shB: -30, elB: 56}],
      [0.96, {...settled, hipsX: 0, hipsY: 12, shF: 28, elF: 120, shB: 40, elB: 102}], end,
    ]],
    // The lunge: everything is drawn back behind the blade, the free hand measures the distance, then one long line.
    right_thrust: [stamp(g, 60, 9, 58), [
      [0, g],
      [WOUND, {hipsX: -17, hipsY: 25, hips: 2, spine: 4, chest: 2, twist: -14, turn: -6, shrug: 1, look: 2, shF: -58,
        elF: 104, wrF: 20, shB: 82, elB: 22, wrB: 8}],
      [LOOSE, {hipsX: -21, hipsY: 30, hips: 2, spine: 5, chest: 2, twist: -16, turn: -7, look: 2, shF: -68, elF: 106,
        wrF: 26, shB: 88, elB: 14, wrB: 8}],
      [0.365, {shF: 10, elF: 74, wrF: 0, twist: 0, shB: 50, elB: 50}],
      [LAND, {hipsX: 36, hipsY: 38, hips: 13, spine: 13, chest: 8, twist: 17, turn: 8, shrug: 4, look: -1, shF: 82,
        elF: 2, wrF: -10, shB: -30, elB: 40, wrB: 0}],
      [0.46, {hipsX: 41, hipsY: 42, hips: 15, spine: 15, chest: 10, twist: 18, shF: 84, elF: 2, wrF: -4, shB: -44,
        elB: 30}],
      [0.6, {hipsX: 40, hipsY: 42, hips: 15, spine: 16, chest: 10, twist: 17, turn: 7, shF: 80, elF: 6, wrF: -6,
        shB: -46, elB: 32}],
      [0.76, {hipsX: 17, hipsY: 26, hips: 9, spine: 11, chest: 7, twist: 5, turn: 2, look: 4, shF: 22, elF: 84, wrF: 4,
        shB: -6, elB: 66}],
      [0.98, {...settled, hipsX: -2, hipsY: 12, shF: 26, elF: 120, shB: 46, elB: 98}], end,
    ]],
    // The overhead smash: the weapon hangs down the back, the body is an arched bow, and all of it comes down.
    right_swing: [stamp(g, 36, 20, 58), [
      [0, g],
      [WOUND, {hipsX: -12, hipsY: 5, hips: -7, spine: -9, chest: -12, twist: -9, turn: -4, shrug: 9, look: -2, shF: 191,
        elF: 64, wrF: 14, shB: 132, elB: 46, wrB: 0}],
      [LOOSE, {hipsX: -15, hipsY: 7, hips: -8, spine: -11, chest: -15, twist: -11, turn: -5, shrug: 11, look: -2,
        shF: 197, elF: 67, wrF: 22, shB: 142, elB: 40}],
      [0.365, {shF: 150, elF: 46, wrF: 0, shB: 110, elB: 50}],
      [LAND, {hipsX: 19, hipsY: 21, hips: 11, spine: 14, chest: 12, twist: 12, turn: 6, shrug: 4, look: 0, shF: 84,
        elF: 8, wrF: -40, shB: 44, elB: 44}],
      [0.45, {hipsX: 25, hipsY: 36, hips: 20, spine: 25, chest: 18, twist: 14, look: 12, shF: 30, elF: 8, wrF: -34,
        shB: -20, elB: 40}],
      [0.54, {hipsX: 26, hipsY: 44, hips: 24, spine: 30, chest: 21, twist: 13, turn: 6, shrug: -1, look: 22, shF: 16,
        elF: 12, wrF: -22, shB: -52, elB: 34}],
      [0.7, {hipsX: 18, hipsY: 38, hips: 22, spine: 27, chest: 19, twist: 10, look: 16, shF: 10, elF: 24, wrF: -20,
        shB: -40, elB: 40}],
      [0.98, {...settled, hipsX: 0, hipsY: 13, shF: 24, elF: 118, shB: 38, elB: 98}], end,
    ]],
    // The overhand: the far fist is cocked behind the head and falls over the top of any guard.
    left_punch: [stamp(g, 42, 18, 44), [
      [0, g],
      [WOUND, {hipsX: -16, hipsY: 9, hips: -5, spine: -6, chest: -8, twist: 13, turn: 5, shrug: 6, look: 3, shB: 128,
        elB: 108, wrB: 8, shF: 62, elF: 84}],
      [LOOSE, {hipsX: -19, hipsY: 12, hips: -6, spine: -8, chest: -11, twist: 15, turn: 6, shrug: 8, look: 3, shB: 136,
        elB: 118, wrB: 14, shF: 68, elF: 78}],
      [0.365, {shB: 128, elB: 62, twist: 0, shF: 48, elF: 100}],
      [LAND, {hipsX: 25, hipsY: 20, hips: 12, spine: 14, chest: 10, twist: -17, turn: -7, shrug: 7, look: 0, shB: 96,
        elB: 3, wrB: -6, shF: 10, elF: 112}],
      [0.46, {hipsX: 30, hipsY: 26, hips: 16, spine: 21, chest: 14, twist: -18, look: 6, shB: 74, elB: 8, shF: -14,
        elF: 92}],
      [0.56, {hipsX: 32, hipsY: 32, hips: 19, spine: 26, chest: 17, twist: -17, turn: -7, shrug: 2, look: 14, shB: 38,
        elB: 22, shF: -38, elF: 64}],
      [0.7, {hipsX: 19, hipsY: 25, hips: 14, spine: 19, chest: 13, twist: -11, look: 9, shB: 22, elB: 58, shF: -18,
        elF: 78}],
      [0.96, {...settled, hipsX: 0, hipsY: 12, shB: 46, elB: 104, shF: 30, elF: 116}], end,
    ]],
    // The plunge: the blade stands high over the head and is driven down with the weight of the falling body.
    left_thrust: [stamp(g, 36, 20, 50), [
      [0, g],
      [WOUND, {hipsX: -11, hipsY: 3, hips: -6, spine: -7, chest: -10, twist: 8, turn: 4, shrug: 9, look: 2, shB: 164,
        elB: 50, wrB: -40, shF: 76, elF: 48}],
      [LOOSE, {hipsX: -14, hipsY: 5, hips: -7, spine: -9, chest: -13, twist: 10, turn: 5, shrug: 11, look: 2, shB: 168,
        elB: 54, wrB: -38, shF: 84, elF: 40}],
      [0.365, {shB: 140, elB: 38, wrB: -60, shF: 56, elF: 70}],
      [LAND, {hipsX: 21, hipsY: 21, hips: 12, spine: 16, chest: 12, twist: -14, turn: -6, shrug: 4, look: 0, shB: 84,
        elB: 14, wrB: -62, shF: -4, elF: 84}],
      [0.46, {hipsX: 26, hipsY: 34, hips: 19, spine: 25, chest: 17, twist: -16, look: 10, shB: 50, elB: 12, wrB: -56,
        shF: -34, elF: 58}],
      [0.62, {hipsX: 27, hipsY: 37, hips: 20, spine: 27, chest: 18, twist: -15, turn: -6, shrug: 0, look: 14, shB: 40,
        elB: 16, wrB: -48, shF: -44, elF: 50}],
      [0.78, {hipsX: 12, hipsY: 24, hips: 12, spine: 17, chest: 12, twist: -8, look: 8, shB: 30, elB: 70, wrB: -10,
        shF: -6, elF: 84}],
      [0.98, {...settled, hipsX: -1, hipsY: 12, shB: 46, elB: 102, shF: 30, elF: 116}], end,
    ]],
    // The wide smash: the weapon is cocked behind the ear, then mows round until it wraps the body.
    left_swing: [stamp(g, 40, 22, 48), [
      [0, g],
      [WOUND, {hipsX: -16, hipsY: 14, hips: -3, spine: -3, chest: -5, twist: 14, turn: 6, shrug: 6, look: 3, shB: 66,
        elB: 138, wrB: -14, foB: 0.1, shF: 74, elF: 86}],
      [LOOSE, {hipsX: -20, hipsY: 19, hips: -3, spine: -4, chest: -8, twist: 17, turn: 7, shrug: 8, look: 3, shB: 60,
        elB: 146, wrB: 0, foB: 0.1, shF: 80, elF: 82}],
      [0.365, {shB: 74, elB: 84, wrB: -30, twist: 0, shF: 48, elF: 84}],
      [LAND, {hipsX: 21, hipsY: 22, hips: 9, spine: 10, chest: 9, twist: -15, turn: -6, shrug: 4, look: 1, shB: 86,
        elB: 6, wrB: -58, foB: 0, shF: -4, elF: 70}],
      [0.46, {hipsX: 28, hipsY: 27, hips: 14, spine: 18, chest: 16, twist: -19, turn: -8, shB: 58, elB: 22, wrB: -46,
        foB: 0.2, shF: -38, elF: 48}],
      [0.57, {hipsX: 31, hipsY: 34, hips: 18, spine: 26, chest: 20, twist: -20, turn: -8, shrug: 1, look: 12, shB: 14,
        elB: 44, wrB: -44, foB: 0.35, shF: -56, elF: 38}],
      [0.72, {hipsX: 18, hipsY: 24, hips: 11, spine: 17, chest: 14, twist: -15, turn: -6, look: 7, shB: 8, elB: 66,
        wrB: -30, foB: 0.25, shF: -34, elF: 58}],
      [0.98, {...settled, hipsX: -1, hipsY: 12, shB: 46, elB: 102, shF: 28, elF: 114}], end,
    ]],
  };
  return Object.fromEntries(Object.entries(blows).map(([name, [feet, keys]]) => {
    const at = timeline([...keys, ...feet]);
    return ['heavy_' + name, (t) => ({...guard, ...at(t)})];
  }));
}

// The front kick: the near knee comes up to the chest, the hips push the sole into the target, and the foot is drawn
// back before it is set down. The body leans away from the kick and both arms keep the balance.
function kick(guard) {
  const g = guard;
  const at = timeline([
    [0, g],
    [KICK.chamber, {hipsX: -1, hipsY: 6, hips: -9, spine: 5, chest: 8, twist: -8, turn: 4, shrug: 3, look: 3, shF: 8,
      elF: 104, shB: 62, elB: 84, Fx: 24, Fy: 62, Ft: 20, Bx: g.Bx, Bt: 0}],
    [KICK.contact, {hipsX: 14, hipsY: 2, hips: -32, spine: -2, chest: 6, twist: -13, turn: 9, shrug: 5, look: 2,
      shF: -44, elF: 46, shB: 70, elB: 58, Fx: 137, Fy: 93, Ft: 78, Bt: -14}],
    [0.2, {hipsX: 17, hipsY: 4, hips: -30, spine: 2, chest: 7, twist: -13, turn: 9, shF: -50, elF: 42, shB: 74, elB: 54,
      Fx: 136, Fy: 86, Ft: 74, Bt: -16}],
    [0.31, {hipsX: 9, hipsY: 9, hips: -8, spine: 5, chest: 8, twist: -6, turn: 4, shF: -16, elF: 78, shB: 62, elB: 78,
      Fx: 36, Fy: 52, Ft: 14, Bt: -4}],
    [0.46, {hipsX: -4, hipsY: 14, hips: 4, spine: 8, chest: 6, twist: -2, turn: -1, shrug: 1, shF: 24, elF: 108,
      shB: 46, elB: 94, Fx: -26, Fy: 3, Ft: -20, Bt: 0}],
    [0.52, {Fx: g.Fx, Fy: 0, Ft: 0, hipsX: -7, hipsY: 14}], [KICK.length, g],
  ]);
  return (t) => ({...guard, ...at(t)});
}

// Two stumbles of a body that got more than it can stand. The first fifth of a second is the blow itself, so a short
// one reads as well; the rest is the fight for the balance.
function staggers(guard) {
  const g = guard;
  const over = (keys) => {
    const at = timeline([...keys, [STAGGER, g]]);
    return (t) => ({...guard, look: undefined, neck: 0, head: 0, ...at(t)});
  };
  const calm = {neck: 0, head: 0};
  return {
    // Back on the heels: the arms fly up and row, the near foot catches the weight behind, the front one follows.
    stagger_a: over([
      [0, {...g, ...calm}],
      [0.07, {hipsX: -10, hipsY: 5, hips: -6, spine: -7, chest: -13, neck: -6, head: 12, shrug: 6, twist: -6, shF: 74,
        elF: 54, shB: 96, elB: 40, Bx: g.Bx, By: 0, Bt: 16, Fx: g.Fx, Fy: 0, Ft: 0}],
      [0.15, {hipsX: -21, hipsY: 9, hips: -11, spine: -10, chest: -14, neck: 3, head: 15, twist: -9, shF: 112, elF: 26,
        shB: 138, elB: 18, Bt: 32, Fx: g.Fx - 8, Fy: 8, Ft: -12}],
      [0.24, {hipsX: -27, hipsY: 17, hips: -11, spine: -8, chest: -8, neck: 6, head: 12, twist: -2, shF: 148, elF: 24,
        shB: 92, elB: 22, Bx: g.Bx, By: 0, Bt: 40, Fx: g.Fx - 34, Fy: 0, Ft: 0}],
      [0.36, {hipsX: -29, hipsY: 25, hips: 0, spine: 6, chest: 6, neck: 3, head: -2, twist: 7, shrug: 1, shF: 60,
        elF: 40, shB: 26, elB: 34, Bx: g.Bx - 6, By: 6, Bt: 22, Fx: g.Fx - 34}],
      [0.46, {hipsX: -21, hipsY: 21, hips: 9, spine: 13, chest: 10, neck: 0, head: -10, twist: 3, shF: 18, elF: 66,
        shB: 48, elB: 56, Bx: g.Bx - 13, By: 0, Bt: 0, Fx: g.Fx - 34, Fy: 0, Ft: -10}],
      [0.56, {Fx: g.Fx - 15, Fy: 6, Ft: -14, hipsX: -10, hipsY: 14}],
      [0.65, {hipsX: -5, hipsY: 12, hips: 5, spine: 8, chest: 6, neck: 0, head: -4, twist: -1, shF: 32, elF: 98,
        shB: 52, elB: 84, Bx: g.Bx - 13, By: 2, Bt: 0, Fx: g.Fx, Fy: 0, Ft: 0}],
    ]),
    // Off one leg: the blow turns the body, the front leg flies up, and the bent near leg has to take all the weight.
    stagger_b: over([
      [0, {...g, ...calm}],
      [0.07, {hipsX: -7, hipsY: 9, hips: -3, spine: 3, chest: 6, neck: 6, head: 12, shrug: 5, twist: 12, turn: 4,
        shF: 4, elF: 60, shB: 34, elB: 60, Bx: g.Bx, By: 4, Bt: 14, Fx: g.Fx, Fy: 0, Ft: 0}],
      [0.17, {hipsX: -19, hipsY: 16, hips: -14, spine: -4, chest: 3, neck: 8, head: 13, twist: 13, turn: 6, shF: -58,
        elF: 26, shB: 104, elB: 24, Bx: 40, By: 34, Bt: 34, Fx: g.Fx + 2, Ft: 10}],
      [0.27, {hipsX: -25, hipsY: 28, hips: -10, spine: 7, chest: 10, neck: 4, head: 6, twist: 8, turn: 4, shF: -84,
        elF: 20, shB: 124, elB: 20, Bx: 45, By: 24, Bt: 26, Fx: g.Fx - 5, Fy: 0, Ft: 0}],
      [0.38, {hipsX: -14, hipsY: 34, hips: 9, spine: 18, chest: 16, neck: -3, head: -10, twist: -3, turn: 0, shrug: 0,
        shF: -26, elF: 30, shB: 62, elB: 26, Bx: 36, By: 0, Bt: 8}],
      [0.47, {hipsX: -3, hipsY: 28, hips: 13, spine: 19, chest: 14, neck: -6, head: -14, twist: -7, shF: 24, elF: 46,
        shB: 24, elB: 48, Bx: 36, By: 0, Bt: 0, Fx: g.Fx - 5, Fy: 0, Ft: -18}],
      [0.58, {hipsX: -4, hipsY: 17, hips: 7, spine: 11, chest: 8, neck: -2, head: -6, twist: -5, shF: 34, elF: 88,
        shB: 40, elB: 80, Bx: 26, By: 5, Bt: -4, Fx: g.Fx, Ft: -4}],
      [0.67, {Bx: g.Bx, By: 0, Bt: 0, Ft: 0}],
    ]),
  };
}

// The longest thing a hand swings, in pixels of a survivor, and how far it points beyond the hand, in degrees.
const BAT = {length: 94, beyond: 65};

// A smash of a body with long arms and short legs would go into the ground. The arm stops above it, and the hand turns
// up until the bat lies along the ground.
function overGround(spec, J, solver) {
  const {depth} = silhouette(spec, J, [...solver.map.values()]);
  const {scale} = solver;
  const degree = 180 / Math.PI;
  return (authored) => {
    const pose = solver.solve(authored);
    for (const [side, name] of [['F', 'Front'], ['B', 'Back']]) {
      for (let pass = 0; pass < 6; pass++) {
        const world = solver.forward(pose);
        const deep = depth(world, 'Hand' + name) + 4 * scale;
        const across = world.point('Hand' + name, [2 * scale, 12 * scale])[0] - world.get('Arm' + name + 'Upper').x;
        if (deep <= 0 || across < 10 * scale) break;
        pose['sh' + side] += deep / across * degree;
      }
      const world = solver.forward(pose);
      const over = -world.point('Hand' + name, [2 * scale, 12 * scale])[1] - 5 * scale;
      const angle = BAT.beyond - world.get('Hand' + name).a * degree;
      const flat = Math.acos(clamp(over / (BAT.length * scale), -1, 1)) * degree;
      const turned = angle - 360 * Math.round(angle / 360);
      if (Math.abs(turned) < flat) pose['wr' + side] += (turned < 0 ? -flat : flat) - turned;
    }
    return pose;
  };
}

module.exports = {HEAVY, KICK, STAGGER, heavies, overGround, kick, staggers};
