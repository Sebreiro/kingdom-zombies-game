'use strict';

// How thick a body is around each bone: round spots as [x, y, radius] from the joint of the bone. The game lets a dead
// body fall and lie on these spots, so they follow the silhouettes of figure.cjs. A radius of 0 is a sharp corner.

// The spots of one body: bone name -> [x, y, radius, x, y, radius, ...] in rig pixels.
function flesh(spec, J) {
  const s = spec.scale;
  const deep = s * spec.depth;
  const limb = s * spec.limb;
  const small = s * Math.sqrt(spec.limb);
  const head = s * spec.head;
  const belly = s * spec.belly;
  const chest = s * spec.chest;
  const spots = {
    Hips: [-1.5 * deep, 3 * s, 16.5 * deep],
    Spine: [0.5 * deep + belly / 2, 0, 14.5 * deep + belly / 2],
    Chest: [chest / 2, -2 * s, 18.5 * deep + chest / 2, -spec.hump * s / 2, -20 * s, 14.5 * deep + spec.hump * s / 2],
    Head: [-4 * head, -15 * head, 16.5 * head],
  };
  const sole = -J.ankle[1];
  const toe = J.toe[0] - J.ankle[0];
  for (const side of ['Front', 'Back']) {
    spots['Arm' + side + 'Upper'] = [0, 0, 9 * limb];
    spots['Arm' + side + 'Lower'] = [0, 0, 6.5 * limb];
    spots['Hand' + side] = [0, 0, 4 * limb, small, 10 * small, 8 * small];
    // The hooked fingers of a dead hand reach farther than a fist.
    if (spec.face !== 'human') spots['Hand' + side].push(small, 19 * small, 3.5 * small);
    spots['Leg' + side + 'Upper'] = [-limb, 4 * s, 14 * limb];
    spots['Leg' + side + 'Lower'] = [0, 0, 9 * limb, -2 * limb, 18 * s, 9 * limb];
    spots['Foot' + side] = [0, 0, 5 * limb, -7 * s, sole, 0, toe, sole, 0, toe, sole - 5 * s, 0];
  }
  return spots;
}

module.exports = {flesh};
