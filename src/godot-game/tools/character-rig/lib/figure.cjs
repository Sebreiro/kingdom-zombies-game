'use strict';

// The undressed figure: silhouettes of the limbs, torso and head as rows of [y, back, front], and the art of the
// base body (skin, undershirt, shorts, face, hair). Wearables reuse the same rows, inflated, so they fit every body.

const {bounds, dim, lerp, mix, outline, palette, shade, smoothstep} = require('./draw.cjs');

// Rows along the segment a -> b: each entry is [u, back, front] with u the fraction along the segment and the two
// widths in survivor pixels; k scales the widths.
function rowsAlong(a, b, entries, k, shift = [0, 0]) {
  return entries.map(([u, back, front]) => {
    const x = lerp(a[0], b[0], u) + shift[0];
    return [lerp(a[1], b[1], u) + shift[1], x + back * k, x + front * k];
  });
}

const THIGH = [[-0.12, -14.5, 12.5], [0.05, -15.2, 13.8], [0.3, -13.5, 13.6], [0.6, -10.5, 12.2], [0.85, -8.4, 10.6],
  [1, -7.6, 9.6]];
const SHIN = [[0.12, -9.4, 8.2], [0.32, -11.4, 6.8], [0.55, -9.6, 5.2], [0.78, -7.2, 4], [0.95, -6.2, 3.6]];
const UPPER_ARM = [[-0.1, -8.6, 6.8], [0.08, -10, 8.4], [0.4, -9.4, 8.2], [0.75, -7.8, 6.8], [1, -7, 6]];
const FOREARM = [[0.2, -6.2, 7.2], [0.5, -4.8, 6.6], [0.82, -3.4, 5.2], [1, -3, 4.6]];
const TRUNK = [[0, -9, 7], [0.06, -14, 12], [0.16, -18, 17.5], [0.28, -18.5, 19], [0.4, -17, 17.5],
  [0.53, -14.5, 15.5], [0.65, -13, 14.5], [0.75, -15, 15], [0.85, -18, 15], [0.93, -17.5, 13], [1, -14, 10]];

const bump = (t, centre, width) => Math.exp(-(((t - centre) / width) ** 2));

// Trunk widths at fraction t, interpolated between the TRUNK rows.
function trunkWidths(t) {
  for (let index = 0; index < TRUNK.length - 1; index++) {
    const a = TRUNK[index];
    const b = TRUNK[index + 1];
    if (t <= b[0]) {
      const u = smoothstep((t - a[0]) / (b[0] - a[0]));
      return [lerp(a[1], b[1], u), lerp(a[2], b[2], u)];
    }
  }
  return [TRUNK.at(-1)[1], TRUNK.at(-1)[2]];
}

// Silhouette rows of one figure in rig space. `shift` moves a far-side limb.
function profile(spec, J) {
  const s = spec.scale;
  const limb = s * spec.limb;
  const leg = (shift) => [
    ...rowsAlong(J.hip, J.knee, THIGH, limb, shift),
    ...rowsAlong(J.knee, J.ankle, SHIN, limb, shift),
  ];
  const arm = (shift) => [
    ...rowsAlong(J.shoulder, J.elbow, UPPER_ARM, limb, shift),
    ...rowsAlong(J.elbow, J.wrist, FOREARM, limb, shift),
  ];
  const top = J.neck[1] - 2 * s;
  const bottom = J.hips[1] + 17 * s;
  const trunk = [];
  for (let step = 0; step <= 20; step++) {
    const t = step / 20;
    const [back, front] = trunkWidths(t);
    const y = lerp(top, bottom, t);
    const centre = t < 0.35 ? lerp(J.neck[0], J.chest[0], t / 0.35)
      : t < 0.62 ? lerp(J.chest[0], J.spine[0], (t - 0.35) / 0.27) : lerp(J.spine[0], J.hips[0], (t - 0.62) / 0.38);
    const depth = s * spec.depth;
    trunk.push([
      y,
      centre + back * depth - s * (spec.hump * bump(t, 0.2, 0.16) + spec.belly * 0.2 * bump(t, 0.84, 0.16)),
      centre + front * depth + s * (spec.belly * bump(t, 0.62, 0.21) + spec.chest * bump(t, 0.28, 0.18)),
    ]);
  }
  const neckK = s * spec.neckThick;
  const neck = [
    [J.head[1] - 2 * s, J.head[0] - 8.5 * neckK, J.head[0] + 4.5 * neckK],
    [lerp(J.head[1], J.neck[1], 0.5), lerp(J.head[0], J.neck[0], 0.5) - 8 * neckK,
      lerp(J.head[0], J.neck[0], 0.5) + 5.5 * neckK],
    [J.neck[1] + 3 * s, J.neck[0] - 9.5 * neckK, J.neck[0] + 8 * neckK],
  ];
  return {leg, arm, trunk, neck, top, bottom};
}

// Rows grown outward by `ease` pixels (a garment over the body).
function inflate(rows, ease, easeBack = ease) {
  return rows.map(([y, back, front]) => [y, back - easeBack, front + ease]);
}

// The part of the rows between two heights, with interpolated rows at both cuts.
function slice(rows, y1, y2) {
  const at = (y) => {
    for (let index = 0; index < rows.length - 1; index++) {
      const a = rows[index];
      const b = rows[index + 1];
      if (y >= a[0] && y <= b[0]) {
        const t = b[0] === a[0] ? 0 : (y - a[0]) / (b[0] - a[0]);
        return [y, lerp(a[1], b[1], t), lerp(a[2], b[2], t)];
      }
    }
    return y < rows[0][0] ? [y, rows[0][1], rows[0][2]] : [y, rows.at(-1)[1], rows.at(-1)[2]];
  };
  const low = Math.max(y1, rows[0][0]);
  const high = Math.min(y2, rows.at(-1)[0]);
  return [at(low), ...rows.filter((row) => row[0] > low + 0.01 && row[0] < high - 0.01), at(high)];
}

function footPoints(spec, J, shift) {
  const s = spec.scale;
  const k = s * Math.sqrt(spec.limb);
  const ax = J.ankle[0] + shift[0];
  const ay = J.ankle[1] + shift[1];
  return [[ax - 6 * k, ay - 4 * s], [ax + 3.6 * k, ay - 4 * s], [ax + 8 * k, -7 * s], [ax + 17 * k, -4.8 * s],
    [ax + 25 * k, -3.6 * s], [ax + 27.6 * k, -1.6 * s], [ax + 26 * k, 0, 1], [ax - 7 * k, 0, 1],
    [ax - 9.2 * k, -3.6 * s], [ax - 8 * k, ay]];
}

// The outline of a loosely closed fist, seen from the back of the hand with the thumb in front. It hangs relaxed, grips
// a haft and lands a punch without a change of the art.
const FIST = [[-3.4, -1], [4.6, -1], [6.6, 3.6], [8, 9], [7.6, 14], [5.6, 18.2], [1, 19.6], [-3.4, 17.6], [-5.2, 12],
  [-4.6, 4.6]];
const THUMB = [[3, 2.4], [7.2, 4], [9.6, 8.4], [9.4, 13], [6.6, 15.2], [4.8, 12.4], [5, 8.6]];

function handPlace(spec, J, shift) {
  const k = spec.scale * Math.sqrt(spec.limb);
  return ([x, y, sharp]) => [J.wrist[0] + shift[0] + x * k, J.wrist[1] + shift[1] + y * k, sharp];
}

// A dead hand: the palm open, the fingers stiff, spread and hooked, with broken nails.
const PALM = [[-3.6, -1], [4.4, -1], [6.2, 4], [6.6, 9], [4, 12.4], [-2, 13], [-5.2, 9.4], [-4.8, 3]];
const CLAWS = [
  [[-3.2, 10.4], [-4.4, 16.4], [-7.4, 20.8]], [[-0.6, 11.4], [-0.4, 18.8], [-3, 23.6]], [[2.4, 11], [4.2, 18.4],
    [2.4, 23.8]],
  [[4.8, 9], [8.6, 15], [8, 20.6]], [[4.6, 3], [10, 6.4], [12.2, 12]],
];

function handPoints(spec, J, shift) {
  const human = spec.face === 'human';
  return (human ? FIST : [...PALM, ...CLAWS.map((claw) => claw[2])]).map(handPlace(spec, J, shift));
}

// The hand of a body in any material; `ease` makes it wider for a glove.
function drawHand(painter, spec, J, shift, tones, ease = 0) {
  const at = handPlace(spec, J, shift);
  const k = spec.scale * Math.sqrt(spec.limb);
  const wider = (points) => points.map(([x, y]) => [x + Math.sign(x - 1) * ease, y + (y > 9 ? ease : 0)]).map(at);
  if (spec.face === 'human') {
    return painter.shape(wider(FIST), tones, {tension: 0.45}) + drawFingers(painter, spec, J, shift, tones);
  }
  const finger = (claw) => painter.line(claw.map(at), tones.line, {width: (4.9 + ease) * k})
    + painter.line(claw.map(at), tones.base, {width: (3.3 + ease) * k})
    + painter.line([[claw[1][0] * 0.3 + claw[2][0] * 0.7, claw[1][1] * 0.3 + claw[2][1] * 0.7], claw[2]].map(at),
      '#3a3226',
      {width: 1.9 * k});
  return CLAWS.slice(0, 4).map(finger).join('') + painter.shape(wider(PALM), tones, {tension: 0.45}) + finger(CLAWS[4])
    + painter.line([[-2.4, 11.4], [-1.6, 7.4]].map(at), tones.dark, {width: 0.8, opacity: 0.7})
    + painter.line([[1.6, 11.6], [1.4, 7.2]].map(at), tones.dark, {width: 0.8, opacity: 0.7});
}

// The fingers folded into the palm and the thumb across them, over a hand of any material.
function drawFingers(painter, spec, J, shift, tones) {
  const at = handPlace(spec, J, shift);
  let svg = painter.line([[-4.6, 11.6], [-1.4, 10.2], [2.4, 10.4], [5.4, 11.6]].map(at), tones.line,
    {width: 0.8, opacity: 0.75});
  for (const [x, tip] of [[-2.2, 17.8], [0.6, 18.6], [3.4, 18]]) {
    svg += painter.line([[x, 11.6], [x + 0.3, tip]].map(at), tones.line, {width: 0.75, opacity: 0.7});
  }
  svg += painter.line([[-3, 5.4], [-0.6, 4.2]].map(at), tones.dark, {width: 0.8, opacity: 0.5});
  return svg + painter.shape(THUMB.map(at), tones, {tension: 0.45, width: 0.8});
}

// Head outline in head-local survivor pixels (origin at the head pivot, the top of the neck).
const SKULL = [[-4, -32], [4, -30.5], [9, -25.5], [11, -19.5], [11.6, -16.5, 1], [10.6, -14.3], [13, -11],
  [15.6, -8.6, 1], [12.2, -7.2, 1], [13, -5.3], [11.6, -4, 1], [12.3, -2.4], [10.8, -0.8], [11.2, 1.4], [7.5, 3.2],
  [1, 2], [-6, -0.5], [-9.5, -5], [-14, -7.5], [-18.5, -13], [-20, -20], [-17.5, -27], [-11.5, -31]];
const HAIR = [[-4, -33.5], [4.5, -32], [9.8, -26.5], [10.2, -22.5], [6, -23.5], [1, -25.5], [-3, -23], [-4, -17],
  [-6.5, -14], [-8, -9], [-11, -5.5], [-15.5, -7], [-19.6, -13], [-21.2, -20.5], [-18.5, -28], [-12, -32.5]];

function headPlace(spec, J) {
  const k = spec.scale * spec.head;
  return (point) => [J.head[0] + point[0] * k, J.head[1] + point[1] * k, point[2]];
}

// The outline of the bare head of a body.
function skullOf(spec) {
  return SKULL.map((point) => {
    if (spec.face === 'spitter' && point[1] > -9 && point[0] > 0) return [point[0] + 3, point[1] + 3.5, point[2]];
    if (spec.face === 'bloater' && point[1] > -12) return [point[0] * 1.12, point[1] * 1.1 + 1.5, point[2]];
    return point;
  });
}

function drawHead(painter, spec, J, tones) {
  const at = headPlace(spec, J);
  const skin = tones.skin;
  const k = spec.scale * spec.head;
  const zombie = spec.face !== 'human';
  const skull = skullOf(spec);
  let svg = painter.shape(skull.map(at), skin, {tension: 0.42});
  svg += painter.line([[7.5, 2.6], [2, 1.4], [-4, -1], [-8, -5]].map(at), skin.dark, {width: 1.1 * k, opacity: 0.7});
  svg += painter.patch([[2, -10], [7, -9], [9, -4], [5, -1.5], [0, -4]].map(at), skin.dark, {opacity: 0.16});
  if (zombie) {
    svg += painter.patch([[5.6, -17.6], [9.6, -18.4], [11.6, -16.2], [9.8, -13.4], [6.2, -14]].map(at),
      shade(spec.skin, -0.62), {opacity: 0.85});
    svg += painter.dot(at([9.4, -15.8]), 1.15 * k, spec.eye);
    svg += painter.patch([[8.2, -6.4], [13, -5.6], [12.2, -2.2], [8.6, -2.6]].map(at), '#3a2420');
    svg += painter.line([[9, -5.2], [12.4, -4.6]].map(at), '#d9d2b4', {width: 1.1 * k, sharp: true});
    svg += painter.line([[9.2, -3.4], [12, -3]].map(at), '#c9c2a2', {width: 0.9 * k, sharp: true});
    svg += painter.patch([[-12, -22], [-7, -25], [-4, -20], [-8, -16], [-13, -17]].map(at),
      shade(spec.skin, -0.4), {opacity: 0.5});
  } else {
    svg += painter.patch([[6.6, -16.6], [8.4, -17.8], [10.6, -17.6], [11.4, -16.3], [9.6, -15.4], [7.6, -15.6]]
      .map(at), '#f1ebe2');
    svg += painter.dot(at([9.9, -16.6]), 1.05 * k, spec.eye);
    svg += painter.line([[6.4, -17.2], [8.6, -18.3], [11.2, -17.6]].map(at), skin.line, {width: 0.7 * k});
    svg += painter.line([[5.6, -19.8], [8.4, -21], [11.6, -20]].map(at), tones.hair.base, {width: 1.5 * k});
    svg += painter.line([[11.2, -4.1], [9, -3.9], [7.4, -4.5]].map(at), '#7a473a', {width: 1 * k});
    svg += painter.line([[12.6, -7.4], [11.2, -7.9]].map(at), skin.line, {width: 0.8 * k, opacity: 0.8});
  }
  svg += painter.shape([[-6.2, -17.4], [-3.4, -18.4], [-2, -15.2], [-2.8, -11.6], [-5, -9.8], [-6.2, -12.2]]
    .map(at), palette(mix(spec.skin, '#a0624a', 0.25)), {tension: 0.5, width: 0.8});
  if (spec.face === 'human') {
    svg += painter.shape(HAIR.map(at), tones.hair, {tension: 0.45});
    svg += painter.line([[-14, -27], [-6, -30.5], [2, -29.5]].map(at), tones.hair.light, {width: 1.2 * k,
      opacity: 0.6});
  } else if (spec.face === 'zombie') {
    svg += painter.patch([[-4, -33], [3, -31.4], [5, -27.5], [-2, -27], [-8, -24], [-13, -26.5], [-11, -31.5]]
      .map(at), tones.hair.base, {opacity: 0.85});
    svg += painter.patch([[-19, -15], [-15.5, -18], [-13.5, -12], [-15, -7.5], [-18.4, -11]].map(at),
      tones.hair.base, {opacity: 0.8});
  } else if (spec.face === 'spitter') {
    svg += painter.shape([[4, 0], [14, 2], [15, 8], [9, 12.5], [2, 10], [0, 4]].map(at),
      palette(mix(spec.skin, '#b9c24a', 0.5)), {tension: 0.5});
    svg += painter.patch([[6, 3], [11, 4], [11.5, 8], [7, 9]].map(at), '#dfe58a', {opacity: 0.5});
  } else {
    svg += painter.patch([[-2, -6], [6, -4], [8, 2], [2, 3.4], [-4, 0]].map(at), mix(spec.skin, '#b9c24a', 0.5),
      {opacity: 0.6});
    svg += painter.dot(at([-9, -22]), 2.4 * k, mix(spec.skin, '#c6cf5a', 0.6), {opacity: 0.8});
    svg += painter.dot(at([-13, -13]), 1.8 * k, mix(spec.skin, '#c6cf5a', 0.6), {opacity: 0.8});
  }
  return svg;
}

// The faces a character makes, drawn over the resting one: a closed eye, the open mouth of effort and exhaustion, and
// the
// shut eyes and clenched teeth of pain.
function drawExpressions(painter, spec, J, tones) {
  const at = headPlace(spec, J);
  const {skin} = tones;
  const k = spec.scale * spec.head;
  const human = spec.face === 'human';
  const lids = (points, crease) => painter.patch([[5.4, -17], [7.4, -19], [10.8, -18.8], [12, -16.6], [10.2, -14],
    [6.2, -14]].map(at),
    human ? skin.base : shade(spec.skin, -0.3)) + painter.line(points.map(at), skin.line, {width: crease * k});
  const brow = (points) => (human ? painter.patch([[4.6, -20], [8, -22.6], [12.2, -21.4], [12, -18.2],
    [5, -18]].map(at), skin.base)
    + painter.line(points.map(at), tones.hair.base, {width: 1.7 * k}) : '');
  // The jaw drops: skin over the old mouth, then the chin and the dark of the mouth.
  const jaw = (drop) => painter.shape([[4, -1], [7.6, -6.4], [12.6, -6.6], [13.4, -5, 1], [12.2, -1],
    [11.8, 1.6 + drop], [8, 3.6 + drop],
    [3.6, 1.6 + drop * 0.4]].map(at), {...skin, line: skin.base}, {flat: true, width: 0.5})
    + painter.line([[11.9, 0.6 + drop], [11, 2.6 + drop], [7.6, 3.6 + drop], [3, 2 + drop * 0.5]].map(at), skin.line,
      {width: 0.9 * k});
  const strain = jaw(2.2) + painter.patch([[7.8, -4.8], [12.6, -5.6], [12.4, 0.6], [9.6, 1.8], [7.6, -0.8]].map(at),
    '#471f1b')
    + painter.line([[8.8, -4.5], [12.3, -4.9]].map(at), '#ece4d2', {width: 1.2 * k})
    + painter.patch([[8.6, 0], [11.6, -0.6], [11.4, 0.9], [9.6, 1.5]].map(at), '#a3524b')
    + brow([[5.4, -21], [8.4, -20.8], [11.8, -18.6]]);
  const pain = lids([[6, -16.6], [8.6, -15.4], [11.4, -16.4]], 1.2)
    + brow([[5.2, -18.8], [8.2, -19.2], [12, -18]]) + jaw(0.8)
    + painter.patch([[7.4, -4.8], [12.8, -5.4], [12.4, -1.4], [7.8, -1.2]].map(at), '#4d2420')
    + painter.patch([[8, -4.2], [12.3, -4.7], [12.1, -2], [8.2, -1.8]].map(at), '#ece4d2')
    + painter.line([[8, -3.1], [12.2, -3.3]].map(at), '#6b4a40', {width: 0.6 * k});
  return {blink: lids([[6.2, -15.4], [8.6, -14.7], [11.2, -15.6]], 1), strain, pain};
}

function drawArm(painter, spec, J, tones, far) {
  const shift = far ? J.back : [0, 0];
  const skin = far ? dim(tones.skin) : tones.skin;
  const rows = profile(spec, J).arm(shift);
  const k = spec.scale * Math.sqrt(spec.limb);
  let svg = painter.shape(outline(rows, 3 * spec.scale, 0), skin);
  svg += drawHand(painter, spec, J, shift, skin);
  const elbow = [J.elbow[0] + shift[0], J.elbow[1] + shift[1]];
  svg += painter.line([[elbow[0] - 5.4 * k, elbow[1] - 3 * k], [elbow[0] - 3.6 * k, elbow[1] + 1.4 * k]], skin.dark,
    {width: 1, opacity: 0.7});
  return svg;
}

function drawLeg(painter, spec, J, tones, far) {
  const shift = far ? J.back : [0, 0];
  const skin = far ? dim(tones.skin) : tones.skin;
  const shorts = far ? dim(tones.shorts) : tones.shorts;
  const rows = profile(spec, J).leg(shift);
  const s = spec.scale;
  let svg = painter.shape(outline(rows, 3 * s, 0), skin);
  const knee = [J.knee[0] + shift[0], J.knee[1] + shift[1]];
  const limb = s * spec.limb;
  svg += painter.line([[knee[0] + 5.4 * limb, knee[1] - 6 * s], [knee[0] + 7.6 * limb, knee[1] - 1 * s],
    [knee[0] + 5.8 * limb, knee[1] + 4.6 * s]], skin.dark, {width: 1, opacity: 0.6});
  svg += painter.shape(footPoints(spec, J, shift), skin, {tension: 0.42});
  const toe = J.ankle[0] + shift[0] + 22 * s * Math.sqrt(spec.limb);
  svg += painter.line([[toe, -3.4 * s], [toe - 0.6 * s, -0.8 * s]], skin.line, {width: 0.7, opacity: 0.7});
  svg += painter.line([[toe - 3.4 * s, -3.8 * s], [toe - 3.8 * s, -0.8 * s]], skin.line, {width: 0.6, opacity: 0.6});
  const cut = lerp(J.hip[1], J.knee[1], 0.36) + shift[1];
  const upper = slice(inflate(rows, 1.2 * s), rows[0][0], cut);
  svg += painter.shape(outline(upper, 3 * s, 0), shorts, {tension: 0.35});
  return svg;
}

function drawTorso(painter, spec, J, tones) {
  const s = spec.scale;
  const shape = profile(spec, J);
  let svg = painter.shape(outline(shape.neck, 0, 0), tones.skin, {tension: 0.3});
  svg += painter.shape(outline(shape.trunk, 2 * s, 3 * s), tones.skin);
  const span = shape.bottom - shape.top;
  const vest = slice(inflate(shape.trunk, 0.8 * s), shape.top + span * 0.08, shape.top + span * 0.74);
  svg += painter.shape(outline(vest, 0, 0), tones.underwear, {tension: 0.4});
  const mid = (row) => (row[1] + row[2]) / 2;
  const chestRow = vest[Math.floor(vest.length / 2)];
  svg += painter.line([[mid(vest[1]) + 7 * s, vest[1][0] + 4 * s], [mid(chestRow) + 9 * s, chestRow[0]],
    [mid(vest.at(-1)) + 5 * s, vest.at(-1)[0] - 6 * s]], tones.underwear.dark, {width: 1, opacity: 0.55});
  svg += painter.line([[mid(vest[1]) - 8 * s, vest[1][0] + 8 * s], [mid(chestRow) - 9 * s, chestRow[0] + 6 * s],
    [mid(vest.at(-1)) - 6 * s, vest.at(-1)[0] - 4 * s]], tones.underwear.dark, {width: 1, opacity: 0.45});
  const pelvis = slice(inflate(shape.trunk, 1.4 * s), shape.top + span * 0.69, shape.bottom);
  svg += painter.shape(outline(pelvis, 0, 3.4 * s), tones.shorts, {tension: 0.4});
  svg += painter.line([[pelvis[0][1], pelvis[0][0] + 1.6 * s], [mid(pelvis[0]), pelvis[0][0] + 3.2 * s],
    [pelvis[0][2], pelvis[0][0] + 1.8 * s]], tones.shorts.line, {width: 1.3});
  return svg;
}

// Bounding box of a drawn fragment, taken from the points that produced it plus a margin.
function boxOf(pointSets, margin = 3) {
  const box = bounds(pointSets.flat());
  return {x1: Math.floor(box.x1 - margin), y1: Math.floor(box.y1 - margin), x2: Math.ceil(box.x2 + margin),
    y2: Math.ceil(box.y2 + margin)};
}

// The boxes of the six mesh parts of a body: the area every layer of that part may draw in.
function partBoxes(spec, J) {
  const shape = profile(spec, J);
  const s = spec.scale;
  const k = spec.scale * spec.head;
  const leg = (shift) => boxOf([outline(shape.leg(shift), 3 * s, 0), footPoints(spec, J, shift)], 4);
  const arm = (shift) => boxOf([outline(shape.arm(shift), 3 * s, 0), handPoints(spec, J, shift)], 5);
  return {
    ArmBack: arm(J.back),
    LegBack: leg(J.back),
    Torso: boxOf([outline(shape.trunk, 2 * s, 4 * s), outline(shape.neck, 0, 0)], 4),
    Head: {x1: Math.floor(J.head[0] - 24 * k), y1: Math.floor(J.head[1] - 37 * k), x2: Math.ceil(J.head[0] + 20 * k),
      y2: Math.ceil(J.head[1] + 15 * k)},
    LegFront: leg([0, 0]),
    ArmFront: arm([0, 0]),
  };
}

module.exports = {
  drawArm, drawExpressions, drawHand, drawHead, drawLeg, drawTorso, footPoints, handPoints, headPlace, inflate,
  partBoxes, profile, skullOf, slice,
};
