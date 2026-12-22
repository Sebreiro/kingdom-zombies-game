'use strict';

// Everything a body can wear or hold, drawn from the body's own silhouette rows so each piece fits every body.
// Worn pieces follow the limb or torso they cover; held things, tools and the crown are rigid on one bone.

const {bounds, lerp, outline, palette, shade} = require('./draw.cjs');
const {footPoints, handPoints, headPlace, inflate, profile, slice} = require('./figure.cjs');
const {BRACE, GRIP} = require('./clips.cjs');

const CLOTH = {
  shirt: palette('#a59372'),
  coat: palette('#5d4a39'),
  trousers: palette('#4d586a'),
  cap: palette('#7a3d35'),
  mask: palette('#3f4b52'),
  gloves: palette('#57422f'),
  boots: palette('#3b2f27'),
  helmet: palette('#6f7b74'),
  leather: palette('#7b6548'),
  plate: palette('#8a9199'),
  belt: palette('#4b3a2a'),
  pouch: palette('#6d5c41'),
  canvas: palette('#6f6c4c'),
  field: palette('#4e5b3d'),
  wood: palette('#8a6842'),
  darkWood: palette('#5e4630'),
  steel: palette('#aab1b8'),
  gold: palette('#d9b13b'),
};

// Points pushed away from their centre by `ease` pixels.
function swell(points, ease) {
  const box = bounds(points);
  const cx = (box.x1 + box.x2) / 2;
  const cy = (box.y1 + box.y2) / 2;
  return points.map((point) => {
    const length = Math.hypot(point[0] - cx, point[1] - cy) || 1;
    return [point[0] + (point[0] - cx) / length * ease, point[1] + (point[1] - cy) / length * ease, point[2]];
  });
}

const mid = (row) => (row[1] + row[2]) / 2;

function trunkPiece(shape, s, ease, from, to) {
  const span = shape.bottom - shape.top;
  return slice(inflate(shape.trunk, ease * s), shape.top + span * from, shape.top + span * to);
}

// Torso pieces. Each returns SVG drawn inside the torso part.
function torsoArt(painter, spec, J) {
  const s = spec.scale;
  const shape = profile(spec, J);
  const art = {};

  const shirt = trunkPiece(shape, s, 1.6, 0.03, 0.75);
  art.shirt = painter.shape(outline(shirt, 0, 0), CLOTH.shirt, {tension: 0.4});
  art.shirt += painter.line([[shirt[0][1] + 3 * s, shirt[0][0] + 1.5 * s], [mid(shirt[0]) + 1 * s, shirt[0][0] + 5 * s],
    [shirt[0][2] - 2 * s, shirt[0][0] + 1.5 * s]], CLOTH.shirt.line, {width: 1.1});
  const pocketRow = shirt[Math.floor(shirt.length * 0.35)];
  art.shirt += painter.shape([[pocketRow[2] - 13 * s, pocketRow[0]], [pocketRow[2] - 4 * s, pocketRow[0] + 0.6 * s],
    [pocketRow[2] - 4.6 * s, pocketRow[0] + 9 * s], [pocketRow[2] - 12.4 * s, pocketRow[0] + 8.4 * s]],
  CLOTH.shirt, {sharp: true, flat: true, width: 0.7});
  art.shirt += folds(painter, shirt, s, CLOTH.shirt.dark);

  const coat = trunkPiece(shape, s, 3.2, 0.0, 0.97);
  art.coat = painter.shape(outline(coat, 0, 2 * s), CLOTH.coat, {tension: 0.4});
  const lapel = coat[Math.floor(coat.length * 0.3)];
  art.coat += painter.shape([[coat[0][2] - 9 * s, coat[0][0]], [coat[0][2] + 0.5 * s, coat[0][0] + 2 * s],
    [lapel[2] - 2 * s, lapel[0]], [lapel[2] - 9 * s, lapel[0] - 6 * s]], palette(shade(CLOTH.coat.base, 0.12)),
  {tension: 0.3, width: 0.8});
  art.coat += painter.line(coat.slice(Math.floor(coat.length * 0.3)).map((row) => [row[2] - 6 * s, row[0]]),
    CLOTH.coat.line, {width: 1});
  for (const t of [0.45, 0.62, 0.8]) {
    const row = coat[Math.floor(coat.length * t)];
    art.coat += painter.circle(row[2] - 3.4 * s, row[0], 1.2 * s, CLOTH.coat.light);
  }
  const hem = coat[Math.floor(coat.length * 0.78)];
  art.coat += painter.shape([[mid(hem) - 9 * s, hem[0]], [mid(hem) + 2 * s, hem[0] + 0.6 * s],
    [mid(hem) + 1.4 * s, hem[0] + 9 * s], [mid(hem) - 9.6 * s, hem[0] + 8.4 * s]], CLOTH.coat,
  {sharp: true, flat: true, width: 0.7});
  art.coat += folds(painter, coat, s, CLOTH.coat.dark);

  const pelvis = trunkPiece(shape, s, 1.8, 0.67, 1);
  art.trousers = painter.shape(outline(pelvis, 0, 3.4 * s), CLOTH.trousers, {tension: 0.4});
  art.trousers += painter.line([[pelvis[0][1], pelvis[0][0] + 2 * s], [mid(pelvis[0]), pelvis[0][0] + 3.6 * s],
    [pelvis[0][2], pelvis[0][0] + 2.2 * s]], CLOTH.trousers.line, {width: 1.2});
  art.trousers += painter.line([[mid(pelvis[1]) + 6 * s, pelvis[0][0] + 4 * s],
    [mid(pelvis[1]) + 8 * s, pelvis.at(-1)[0] - 4 * s]], CLOTH.trousers.dark, {width: 0.9, opacity: 0.7});

  const vest = trunkPiece(shape, s, 3.6, 0.05, 0.7);
  art.improvised = painter.shape(outline(vest, 0, 0), CLOTH.leather, {tension: 0.3});
  vest.forEach((row, index) => {
    if (index % 3 !== 1 || index > vest.length - 3) return;
    const next = vest[Math.min(vest.length - 1, index + 2)];
    art.improvised += painter.shape([[row[1] + 3 * s, row[0]], [row[2] - 3 * s, row[0]], [next[2] - 3 * s, next[0]],
      [next[1] + 3 * s, next[0]]], palette(index % 2 ? '#6a5a47' : '#84735a'), {sharp: true, width: 0.8});
  });
  art.improvised += painter.line(vest.map((row) => [mid(row) + 2 * s, row[0]]), '#c9b98e', {width: 1.1,
    opacity: 0.8});
  art.improvised += strap(painter, vest, s, CLOTH.belt);

  art.plated = painter.shape(outline(vest, 0, 0), CLOTH.plate, {tension: 0.3});
  for (let index = 2; index < vest.length - 1; index += 2) {
    const row = vest[index];
    art.plated += painter.line([[row[1] + 1 * s, row[0]], [mid(row), row[0] + 1.6 * s], [row[2] - 1 * s, row[0]]],
      CLOTH.plate.line, {width: 1});
    art.plated += painter.circle(row[2] - 4 * s, row[0] - 3 * s, 0.9 * s, CLOTH.plate.light);
    art.plated += painter.circle(row[1] + 4 * s, row[0] - 3 * s, 0.9 * s, CLOTH.plate.dark);
  }
  art.plated += painter.line(vest.map((row) => [row[2] - 2.5 * s, row[0]]), CLOTH.plate.light, {width: 1.4,
    opacity: 0.7});
  art.plated += strap(painter, vest, s, CLOTH.belt);

  const band = trunkPiece(shape, s, 2.6, 0.7, 0.78);
  art.belt = painter.shape(outline(band, 0, 0), CLOTH.belt, {tension: 0.2});
  const waist = band[0];
  for (const [offset, width] of [[0.7, 11], [-0.5, 12]]) {
    const x = offset > 0 ? waist[2] - 13 * s : waist[1] + 2 * s;
    art.belt += painter.shape([[x, waist[0] + 1 * s], [x + width * s, waist[0] + 1 * s],
      [x + width * s, waist[0] + 14 * s], [x, waist[0] + 14 * s]], CLOTH.pouch, {tension: 0.18, width: 0.8});
    art.belt += painter.line([[x, waist[0] + 5.6 * s], [x + width * s, waist[0] + 5.6 * s]], CLOTH.pouch.line,
      {width: 0.8});
    art.belt += painter.circle(x + width * s / 2, waist[0] + 7.6 * s, 0.9 * s, CLOTH.steel.base);
  }
  art.belt += painter.shape([[mid(waist) + 1 * s, waist[0] + 0.6 * s], [mid(waist) + 6 * s, waist[0] + 0.6 * s],
    [mid(waist) + 6 * s, band.at(-1)[0] - 0.6 * s], [mid(waist) + 1 * s, band.at(-1)[0] - 0.6 * s]], CLOTH.steel,
  {sharp: true, width: 0.7});

  const top = trunkPiece(shape, s, 3.8, 0.02, 0.5);
  art.strap = painter.line([[top[0][1] + 6 * s, top[0][0]], [mid(top[2]) + 7 * s, top[2][0]],
    [top.at(-1)[1] + 9 * s, top.at(-1)[0] + 6 * s]], CLOTH.belt.base, {width: 4.4 * s});
  art.strap += painter.line([[top[0][1] + 6 * s, top[0][0]], [mid(top[2]) + 7 * s, top[2][0]],
    [top.at(-1)[1] + 9 * s, top.at(-1)[0] + 6 * s]], CLOTH.belt.light, {width: 1 * s, opacity: 0.6});
  return art;
}

function folds(painter, rows, s, colour) {
  const a = rows[Math.floor(rows.length * 0.5)];
  const b = rows[Math.floor(rows.length * 0.72)];
  const c = rows.at(-1);
  return painter.line([[mid(a) + 6 * s, a[0]], [mid(b) + 9 * s, b[0]], [mid(c) + 5 * s, c[0] - 3 * s]], colour,
    {width: 1, opacity: 0.55})
    + painter.line([[mid(a) - 8 * s, a[0] + 4 * s], [mid(b) - 9 * s, b[0] + 2 * s], [mid(c) - 6 * s, c[0] - 3 * s]],
      colour, {width: 1, opacity: 0.45});
}

function strap(painter, rows, s, tones) {
  const first = rows[0];
  const third = rows[Math.min(rows.length - 1, 3)];
  return painter.line([[mid(first) - 3 * s, first[0]], [mid(third) - 1 * s, third[0]]], tones.base, {width: 3 * s})
    + painter.line([[rows.at(-2)[1], rows.at(-2)[0]], [rows.at(-2)[2], rows.at(-2)[0]]], tones.base,
      {width: 2.4 * s});
}

// Backpacks hang behind the back; the box is the pack's own.
function packArt(painter, spec, J, large) {
  const s = spec.scale;
  const shape = profile(spec, J);
  const span = shape.bottom - shape.top;
  const rows = slice(shape.trunk, shape.top + span * 0.06, shape.top + span * (large ? 0.74 : 0.58));
  const depth = (large ? 30 : 20) * s;
  const tones = large ? CLOTH.field : CLOTH.canvas;
  const back = rows.map((row) => [row[1] + 5 * s, row[0]]);
  const far = rows.map((row, index) => {
    const t = index / (rows.length - 1);
    return [row[1] - depth * (0.72 + 0.28 * Math.sin(Math.PI * Math.min(1, t * 1.15))), row[0]];
  });
  const points = [...back.map((point, index) => [point[0], point[1], index === 0 || index === back.length - 1]),
    ...far.reverse()];
  let svg = painter.shape(points, tones, {tension: 0.45});
  const upper = rows[Math.floor(rows.length * 0.3)];
  const lower = rows[Math.floor(rows.length * 0.7)];
  svg += painter.line([[upper[1] - depth * 0.95, upper[0]], [upper[1] + 2 * s, upper[0] + 1 * s]], tones.line,
    {width: 1});
  svg += painter.shape([[lower[1] - depth * 0.86, lower[0] - 8 * s], [lower[1] - 4 * s, lower[0] - 8 * s],
    [lower[1] - 4 * s, lower[0] + 7 * s], [lower[1] - depth * 0.82, lower[0] + 7 * s]],
  palette(shade(tones.base, -0.08)), {tension: 0.2, width: 0.8});
  svg += painter.circle(lower[1] - depth * 0.45, lower[0] - 3 * s, 1 * s, CLOTH.steel.base);
  if (large) {
    const top = rows[0];
    svg += painter.shape([[top[1] - depth * 0.92, top[0] - 9 * s], [top[1] + 1 * s, top[0] - 9 * s],
      [top[1] + 3 * s, top[0] - 3 * s], [top[1] + 1 * s, top[0] + 2 * s], [top[1] - depth * 0.92, top[0] + 2 * s],
      [top[1] - depth * 0.98, top[0] - 3.5 * s]], palette('#7d6a55'), {tension: 0.45});
    svg += painter.line([[top[1] - depth * 0.5, top[0] - 9 * s], [top[1] - depth * 0.5, top[0] + 2 * s]], '#3d3026',
      {width: 1.4});
  }
  const box = bounds([...points, [rows[0][1] - depth, rows[0][0] - 12 * s]]);
  return {svg, box: {x1: Math.floor(box.x1 - 4), y1: Math.floor(box.y1 - 4), x2: Math.ceil(box.x2 + 4),
    y2: Math.ceil(box.y2 + 4)}};
}

// Arm pieces for the near arm; the far arm reuses the same art.
function armArt(painter, spec, J) {
  const s = spec.scale;
  const rows = profile(spec, J).arm([0, 0]);
  const art = {};
  const short = slice(inflate(rows, 1.8 * s), rows[0][0], lerp(J.shoulder[1], J.elbow[1], 0.62));
  art.shirt = painter.shape(outline(short, 3.4 * s, 0), CLOTH.shirt, {tension: 0.4});
  art.shirt += painter.line([[short.at(-1)[1], short.at(-1)[0] - 2 * s], [short.at(-1)[2], short.at(-1)[0] - 2 * s]],
    CLOTH.shirt.line, {width: 0.8, opacity: 0.7});
  const long = slice(inflate(rows, 2.8 * s), rows[0][0], J.wrist[1] - 1 * s);
  art.coat = painter.shape(outline(long, 3.8 * s, 0), CLOTH.coat, {tension: 0.4});
  art.coat += painter.line([[long.at(-1)[1], long.at(-1)[0] - 4 * s], [long.at(-1)[2], long.at(-1)[0] - 4 * s]],
    CLOTH.coat.line, {width: 0.9});
  art.coat += painter.line([[J.elbow[0] - 6 * s, J.elbow[1] - 3 * s], [J.elbow[0] - 1 * s, J.elbow[1] + 1 * s],
    [J.elbow[0] + 3 * s, J.elbow[1] - 2 * s]], CLOTH.coat.dark, {width: 1, opacity: 0.6});
  const pad = slice(inflate(rows, 4.2 * s), rows[0][0], lerp(J.shoulder[1], J.elbow[1], 0.42));
  art.plated = painter.shape(outline(pad, 4.6 * s, 0), CLOTH.plate, {tension: 0.4});
  art.plated += painter.line([[pad[1][1], lerp(pad[0][0], pad.at(-1)[0], 0.55)],
    [pad[1][2], lerp(pad[0][0], pad.at(-1)[0], 0.55)]], CLOTH.plate.line, {width: 1});
  art.plated += painter.circle(mid(pad[1]), lerp(pad[0][0], pad.at(-1)[0], 0.25), 1 * s, CLOTH.plate.light);
  const guard = slice(inflate(rows, 3.4 * s), lerp(J.elbow[1], J.wrist[1], 0.25), lerp(J.elbow[1], J.wrist[1], 0.9));
  art.improvised = painter.shape(outline(guard, 0, 0), CLOTH.leather, {tension: 0.3});
  for (const t of [0.3, 0.7]) {
    const y = lerp(guard[0][0], guard.at(-1)[0], t);
    art.improvised += painter.line([[guard[0][1], y], [guard[0][2], y]], '#c9b98e', {width: 1, opacity: 0.8});
  }
  const cuff = slice(inflate(rows, 2.4 * s), J.wrist[1] - 9 * s, J.wrist[1] + 1 * s);
  art.gloves = painter.shape(swell(handPoints(spec, J, [0, 0]), 1.5 * s), CLOTH.gloves, {tension: 0.45});
  art.gloves += painter.shape(outline(cuff, 0, 0), CLOTH.gloves, {tension: 0.3});
  art.gloves += painter.line([[cuff[0][1], cuff[0][0] + 2 * s], [cuff[0][2], cuff[0][0] + 2 * s]], CLOTH.gloves.light,
    {width: 0.9, opacity: 0.7});
  return art;
}

function legArt(painter, spec, J) {
  const s = spec.scale;
  const rows = profile(spec, J).leg([0, 0]);
  const art = {};
  const full = slice(inflate(rows, 2 * s), rows[0][0], J.ankle[1] + 1 * s);
  art.trousers = painter.shape(outline(full, 3 * s, 0), CLOTH.trousers, {tension: 0.4});
  art.trousers += painter.line([[J.knee[0] + 6 * s, J.knee[1] - 5 * s], [J.knee[0] + 8.4 * s, J.knee[1]],
    [J.knee[0] + 6 * s, J.knee[1] + 5 * s]], CLOTH.trousers.dark, {width: 1, opacity: 0.6});
  art.trousers += painter.line([[J.knee[0] - 8 * s, J.knee[1] - 2 * s], [J.knee[0] - 4 * s, J.knee[1] + 1 * s]],
    CLOTH.trousers.dark, {width: 1, opacity: 0.5});
  art.trousers += painter.line(full.slice(1, -1).map((row) => [mid(row) + 1.5 * s, row[0]]), CLOTH.trousers.dark,
    {width: 0.8, opacity: 0.35});
  const shaft = slice(inflate(rows, 2.6 * s), lerp(J.knee[1], J.ankle[1], 0.5), J.ankle[1]);
  const foot = swell(footPoints(spec, J, [0, 0]), 1.8 * s).map((point) => [point[0], Math.min(0, point[1]),
    point[2]]);
  art.boots = painter.shape(foot, CLOTH.boots, {tension: 0.42});
  art.boots += painter.shape(outline(shaft, 0, 0), CLOTH.boots, {tension: 0.3});
  const box = bounds(foot);
  art.boots += painter.line([[box.x1 + 2 * s, -1.2 * s], [box.x2 - 1 * s, -1.2 * s]], '#1d1712', {width: 2.4 * s});
  art.boots += painter.line([[shaft[0][1], shaft[0][0] + 2 * s], [shaft[0][2], shaft[0][0] + 2 * s]],
    CLOTH.boots.light, {width: 0.9, opacity: 0.7});
  for (const t of [0.35, 0.6, 0.85]) {
    const y = lerp(shaft[0][0], shaft.at(-1)[0], t);
    art.boots += painter.line([[shaft[0][2] - 5 * s, y], [shaft[0][2] - 1 * s, y + 1 * s]], '#8b7a66',
      {width: 0.8});
  }
  return art;
}

function headArt(painter, spec, J) {
  const at = headPlace(spec, J);
  const k = spec.scale * spec.head;
  const art = {};
  art.cap = painter.shape([[-21, -18.5, 1], [-20.5, -27.5], [-12.5, -34], [-3, -36], [5.5, -34], [10.8, -28.5],
    [12.4, -23, 1], [22.5, -21.4], [23, -19.4, 1], [11.6, -19.6], [-4, -19.4]].map(at), CLOTH.cap, {tension: 0.42});
  art.cap += painter.line([[-20.6, -21.5], [-4, -22.4], [12, -22.6]].map(at), CLOTH.cap.line, {width: 0.9 * k});
  art.cap += painter.circle(...at([-3.4, -36]), 1.3 * k, CLOTH.cap.dark);
  // The shell alone is the inventory icon; the worn helmet adds its chin strap.
  art.shell = painter.shape([[-23, -13.5, 1], [-23.4, -25], [-17.5, -33.5], [-7, -38], [3.4, -37.4], [11, -32.4],
    [14.6, -25], [15.6, -19, 1], [8, -19.4], [-4, -18.6], [-14, -14.4]].map(at), CLOTH.helmet, {tension: 0.42});
  art.shell += painter.line([[-23, -16.5], [-13.6, -17.4], [-4, -21.4], [8, -22.2], [15.4, -21.8]].map(at),
    CLOTH.helmet.line, {width: 1 * k});
  art.shell += painter.line([[-12, -32.5], [-3, -35], [5, -33.8]].map(at), CLOTH.helmet.light, {width: 1.4 * k,
    opacity: 0.7});
  art.helmet = art.shell + painter.line([[-3, -18.4], [1.5, -8], [5, 2.4]].map(at), CLOTH.belt.base, {width: 1.6 * k});
  art.mask = painter.shape([[14, -13.2], [17, -9], [14, -2], [12.4, 3], [7, 5.4], [0, 3.8], [-6.4, 0.4],
    [-10.4, -6.4], [-6, -10.8], [3.4, -12.6]].map(at), CLOTH.mask, {tension: 0.45});
  art.mask += painter.line([[12, -8], [5, -6], [-3, -5.4]].map(at), CLOTH.mask.dark, {width: 0.9 * k, opacity: 0.7});
  art.mask += painter.line([[11, -2], [5, 0.6], [-2, -0.4]].map(at), CLOTH.mask.dark, {width: 0.9 * k,
    opacity: 0.6});
  art.mask += painter.shape([[-9.6, -7.4], [-14.5, -9.4], [-15.4, -4], [-10.6, -3.6]].map(at), CLOTH.mask,
    {tension: 0.4, width: 0.7});
  art.crown = painter.shape([[-14.5, -29.5], [-15.5, -41], [-10.4, -36], [-6, -43.5], [-1.6, -37], [3.2, -44],
    [6.8, -36.6], [11.6, -40.4], [10.8, -28.6]].map(at), CLOTH.gold, {sharp: true, width: 0.9});
  art.crown += painter.line([[-14.6, -31.6], [-2, -32.6], [10.8, -30.8]].map(at), CLOTH.gold.dark, {width: 1.1 * k});
  art.crown += painter.circle(...at([-2, -34.6]), 1.5 * k, '#b6323a');
  art.crown += painter.circle(...at([-9.6, -33.6]), 1.1 * k, '#3a7cc0');
  art.crown += painter.circle(...at([5.6, -33.4]), 1.1 * k, '#3a7cc0');
  return art;
}

// Held things are drawn in their own frame: the origin is the grip and +x runs toward the tip. `angle` is how far
// the thing's axis sits from the hand's direction (degrees, toward the palm side).
function heldArt(painter) {
  const blade = palette('#b9c0c6');
  const items = {};
  const knife = painter.shape([[5, -2.2], [24, -2.6], [34, 0.2, 1], [22, 3.2], [5, 2.6]], blade,
    {tension: 0.3, vertical: true, width: 0.7})
    + painter.shape([[-9, -2.6], [5, -2.6], [5, 2.8], [-9, 2.8]], CLOTH.darkWood, {tension: 0.2, vertical: true})
    + painter.shape([[4, -4.4], [6.4, -4.4], [6.4, 4.6], [4, 4.6]], CLOTH.steel, {sharp: true, width: 0.6});
  items['IT-03'] = {svg: knife, box: [-11, -6, 36, 7], angle: 20};
  const club = painter.shape([[-12, -2.6], [10, -3], [40, -5.6], [62, -7.4], [70, -5.4], [71, 0.4], [69, 6],
    [61, 7.6], [40, 5.8], [10, 3.2], [-12, 2.8], [-14, 0]], CLOTH.wood, {tension: 0.4, vertical: true})
    + painter.line([[20, -1], [44, -1.6], [62, -1]], CLOTH.wood.dark, {width: 0.8, opacity: 0.6})
    + painter.line([[-8, -2.6], [-7, 2.8]], CLOTH.darkWood.base, {width: 1.4})
    + painter.line([[-3, -2.8], [-2, 3]], CLOTH.darkWood.base, {width: 1.4})
    + painter.line([[2, -3], [3, 3.2]], CLOTH.darkWood.base, {width: 1.4});
  items['IT-04'] = {svg: club, box: [-16, -10, 74, 10], angle: 65};
  const machete = painter.shape([[7, -3], [40, -4.4], [66, -5], [76, -2.4, 1], [70, 4.6], [44, 5.4], [7, 3.4]],
    blade, {tension: 0.3, vertical: true, width: 0.7})
    + painter.line([[9, 1.6], [44, 3], [68, 2.6]], '#e3e8ec', {width: 0.8, opacity: 0.8})
    + painter.shape([[-11, -3], [7, -3], [7, 3.4], [-11, 3.4], [-12.6, 0.4]], CLOTH.darkWood, {tension: 0.25,
      vertical: true})
    + painter.circle(-5, 0.2, 0.9, CLOTH.steel.base) + painter.circle(1.6, 0.2, 0.9, CLOTH.steel.base);
  items['IT-05'] = {svg: machete, box: [-15, -8, 79, 8], angle: 65};
  const bat = painter.shape([[-13, -2.4], [8, -2.4], [38, -3.6], [66, -5.4], [84, -5.6], [87.4, -2.6], [87.4, 2.8],
    [84, 5.8], [66, 5.6], [38, 3.8], [8, 2.6], [-13, 2.6], [-15.4, 0]], CLOTH.steel, {tension: 0.4, vertical: true})
    + painter.line([[40, -1.8], [84, -3]], '#e7ebee', {width: 1, opacity: 0.8})
    + painter.shape([[-13, -2.8], [6, -2.8], [6, 3], [-13, 3]], palette('#2c2f33'), {tension: 0.2, vertical: true})
    + painter.shape([[-16.4, -3.6], [-13, -3.6], [-13, 3.8], [-16.4, 3.8]], CLOTH.steel, {tension: 0.3, width: 0.6});
  items['IT-06'] = {svg: bat, box: [-19, -8, 90, 8], angle: 65};
  let arrows = '';
  for (const offset of [-4.5, 0, 4.5]) arrows += arrowShape(painter, -22, offset, 62);
  arrows += painter.line([[-2, -5], [-2, 5]], CLOTH.belt.base, {width: 2.4});
  items['IT-02'] = {svg: arrows, box: [-26, -11, 46, 11], angle: 12};
  const berries = [[0, 0, 3.4], [4.6, 2.4, 3], [1.6, 5.4, 3.2], [-3.6, 3.6, 3], [5, -3, 2.8]]
    .map(([x, y, r]) => painter.circle(x + 3, y + 2, r, '#7b2947', {stroke: '#3f1226', width: 0.6})).join('')
    + painter.line([[3, -2], [6, -7], [10, -8]], '#3f6a34', {width: 1.2});
  items['IT-08'] = {svg: berries, box: [-5, -10, 13, 12], angle: 80};
  const fruit = painter.shape([[-4, -1], [1, -6.4], [8, -6], [12, 0], [10, 7], [3, 9.6], [-3, 6]], palette('#c9862f'),
    {tension: 0.5}) + painter.line([[4, -6], [5, -10]], '#5a3d22', {width: 1.4})
    + painter.patch([[5, -10], [10.4, -12.4], [9, -8]], '#4f7f3a');
  items['IT-09'] = {svg: fruit, box: [-7, -14, 15, 12], angle: 80};
  const meat = painter.shape([[-5, -3], [4, -7], [13, -5], [17, 1], [13, 7.4], [3, 8], [-4, 4]], palette('#9a4336'),
    {tension: 0.5}) + painter.patch([[2, -3], [9, -3.6], [12, 1], [6, 3.4], [1, 1]], '#c98a7a', {opacity: 0.8})
    + painter.shape([[-11, -1.6], [-4, -1.4], [-4, 2], [-11, 2.4], [-13.6, 4], [-14.6, 0.4], [-13.4, -3]],
      palette('#e6dcc4'), {tension: 0.4, width: 0.6});
  items['IT-10'] = {svg: meat, box: [-17, -9, 20, 11], angle: 70};
  const hammer = painter.shape([[-12, -2.2], [40, -2.2], [40, 2.4], [-12, 2.4]], CLOTH.wood, {tension: 0.15,
    vertical: true}) + painter.shape([[38, -9.6], [50, -9.6], [50, 9.6], [38, 9.6]], CLOTH.steel, {tension: 0.15,
    vertical: true}) + painter.line([[40, -7], [48, -7]], '#e7ebee', {width: 0.9, opacity: 0.8});
  items.hammer = {svg: hammer, box: [-14, -12, 52, 12], angle: 65};
  const axe = painter.shape([[-14, -2.4], [56, -2.4], [56, 2.6], [-14, 2.6]], CLOTH.wood, {tension: 0.15,
    vertical: true}) + painter.shape([[42, -3.4], [56, -4.4], [58, 3], [63, 15, 1], [50, 18.6], [40, 14, 1],
    [45, 5]], CLOTH.steel, {tension: 0.3, vertical: true})
    + painter.line([[42, 14.6], [50, 17.6], [61, 14.6]], '#e7ebee', {width: 1, opacity: 0.9});
  items.axe = {svg: axe, box: [-16, -7, 66, 21], angle: 65};
  let bow = '';
  const stave = [];
  for (let step = -10; step <= 10; step++) {
    const y = step * 8.4;
    stave.push([y, -BRACE * Math.abs(step / 10) ** 1.7]);
  }
  const outer = stave.map(([y, x]) => [x + 3 - Math.abs(y) / 84 * 1.4, y]);
  const inner = stave.map(([y, x]) => [x - 3 + Math.abs(y) / 84 * 1.4, y]).reverse();
  bow += painter.shape([...outer, ...inner], CLOTH.wood, {tension: 0.4, vertical: true, width: 0.8});
  bow += painter.shape([[-3, -9], [3, -9], [3, 9], [-3, 9]], CLOTH.darkWood, {tension: 0.3, vertical: true});
  items['IT-07'] = {svg: bow, box: [-BRACE - 4, -88, 6, 88], angle: 0, bow: true};
  items.arrow = {svg: arrowShape(painter, -BRACE, 0, 80), box: [-BRACE - 2, -7, -BRACE + 84, 7], angle: 0};
  items.string = {svg: '<rect x="0" y="0" width="8" height="8" fill="#d8ceb4"/>', box: [0, 0, 8, 8], angle: 0};
  return items;
}

function arrowShape(painter, x, y, length) {
  return painter.line([[x, y], [x + length - 6, y]], '#3a2c1c', {width: 4, sharp: true})
    + painter.line([[x, y], [x + length - 6, y]], '#e2cd9c', {width: 2.6, sharp: true})
    + painter.patch([[x + length - 10, y - 4], [x + length, y], [x + length - 10, y + 4]], '#8e959c',
      {sharp: true})
    + painter.patch([[x + 1, y], [x + 4, y - 5], [x + 15, y - 5], [x + 12, y]], '#b9473e', {sharp: true})
    + painter.patch([[x + 1, y], [x + 4, y + 5], [x + 15, y + 5], [x + 12, y]], '#d9d2c2', {sharp: true});
}

// A held thing placed in a hand of the body: its SVG wrapped into rig space, its box there, and the four corners
// of the box for a one-quad mesh.
function place(item, spec, J, shift) {
  const s = spec.scale;
  const origin = [J.wrist[0] + shift[0] + GRIP[0] * s, J.wrist[1] + shift[1] + GRIP[1] * s];
  const theta = (90 - item.angle) * Math.PI / 180;
  const turn = (x, y) => [origin[0] + x * Math.cos(theta) - y * Math.sin(theta),
    origin[1] + x * Math.sin(theta) + y * Math.cos(theta)];
  const [x1, y1, x2, y2] = item.box;
  return {
    corners: [turn(x1, y1), turn(x2, y1), turn(x2, y2), turn(x1, y2)],
    local: {x1, y1, x2, y2},
    turn,
  };
}

module.exports = {CLOTH, armArt, headArt, heldArt, legArt, packArt, place, torsoArt};
