'use strict';

// Where each kind of ground lies on the map, in world units from the left edge to the right edge. The camp stands on
// its trodden yard, the trees of the clearings on forest floor, and every portal on a stone base in burnt earth. The
// two sides differ, so a walk to the left is not a walk to the right.

const EDGES = [-320, 320];

// Each row is [kind, right edge]. A stretch starts where the one before it ends.
const ROWS = [
  ['ash', -283], ['stone', -277], ['ash', -268], ['grass', -232], ['forest', -200], ['ash', -193], ['stone', -187],
  ['ash', -180], ['mud', -164], ['grass', -140], ['forest', -110], ['ash', -103], ['stone', -97], ['ash', -90],
  ['gravel', -78], ['grass', -62], ['forest', -38], ['grass', -14], ['yard', 14], ['grass', 34], ['gravel', 40],
  ['forest', 62], ['grass', 90], ['ash', 97], ['stone', 103], ['ash', 110], ['forest', 140], ['grass', 150],
  ['gravel', 170], ['grass', 180], ['ash', 187], ['stone', 193], ['ash', 200], ['forest', 232], ['mud', 252],
  ['grass', 268], ['ash', 277], ['stone', 283], ['ash', 320],
];

function stretches() {
  let from = EDGES[0];
  return ROWS.map(([kind, to]) => {
    const row = {from, to, kind};
    from = to;
    return row;
  });
}

module.exports = {EDGES, stretches};
