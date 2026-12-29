'use strict';

// Everything a body can wear or hold, drawn from the body's own silhouette rows so each piece fits every body.
// Worn pieces follow the limb or torso they cover; held things, tools and the crown are rigid on one bone.

const {bounds, lerp, outline, palette, shade} = require('./draw.cjs');
const {drawHand, headPlace, inflate, profile, slice} = require('./figure.cjs');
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
  cloak: palette('#7d2f2c'),
  potato: palette('#b8935a'),
};
// The small dark eyes of a potato.
const POTATO_EYE = '#4a3420';

const mid = (row) => (row[1] + row[2]) / 2;

function trunkPiece(shape, s, ease, from, to) {
  const span = shape.bottom - shape.top;
  return slice(inflate(shape.trunk, ease * s), shape.top + span * from, shape.top + span * to);
}

// The hang of a cloth: a soft shadow along the rear edge, wedge-shaped folds and worn, lighter spots. A place on the
// cloth
// is [t, u]: t runs down the piece and u from its rear edge to its front one.
function drape(painter, rows, tones, {folds: wedges = [], worn = [], shadow = 0.2}) {
  const [top, bottom] = [rows[0][0], rows.at(-1)[0]];
  const at = ([t, u]) => {
    const row = slice(rows, lerp(top, bottom, t), bottom)[0];
    return [lerp(row[1], row[2], u), row[0]];
  };
  const steps = [0.02, 0.2, 0.4, 0.6, 0.8, 0.98];
  let svg = painter.patch([...steps.map((t) => at([t, 0.03])), ...[...steps].reverse().map((t, index) =>
    at([t, index % 2 ? 0.2 : 0.15]))],
    tones.dark, {opacity: shadow, tension: 0.4});
  for (const wedge of wedges) svg += painter.patch(wedge.map(at), tones.dark, {opacity: 0.42, tension: 0.3});
  for (const spot of worn) svg += painter.patch(spot.map(at), tones.light, {opacity: 0.32});
  return svg;
}

const TRUNK_FOLDS = [
  [[0.2, 0.42], [0.31, 0.66], [0.29, 0.4]], [[0.97, 0.2], [0.8, 0.36], [0.97, 0.33]], [[0.97, 0.56], [0.76, 0.7],
    [0.86, 0.72], [0.97, 0.68]],
  [[0.62, 0.95], [0.72, 0.6], [0.7, 0.96]],
];
const SLEEVE_FOLDS = [[[0.52, 0.04], [0.66, 0.6], [0.66, 0.06]], [[0.8, 0.97], [0.86, 0.45], [0.93, 0.96]]];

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
  art.shirt += drape(painter, shirt, CLOTH.shirt, {folds: TRUNK_FOLDS, worn: [[[0.12, 0.72], [0.2, 0.92], [0.32, 0.9],
    [0.24, 0.7]]]});
  art.shirt += painter.line(shirt.slice(-1).flatMap((row) => [[row[1] + 1 * s, row[0] - 2.4 * s],
    [row[2] - 1 * s, row[0] - 2.4 * s]]),
    CLOTH.shirt.line, {width: 0.7, opacity: 0.6});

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
  art.coat += drape(painter, coat, CLOTH.coat, {folds: TRUNK_FOLDS, shadow: 0.35});

  const pelvis = trunkPiece(shape, s, 1.8, 0.67, 1);
  art.trousers = painter.shape(outline(pelvis, 0, 3.4 * s), CLOTH.trousers, {tension: 0.4});
  art.trousers += painter.line([[pelvis[0][1], pelvis[0][0] + 2 * s], [mid(pelvis[0]), pelvis[0][0] + 3.6 * s],
    [pelvis[0][2], pelvis[0][0] + 2.2 * s]], CLOTH.trousers.line, {width: 1.2});
  art.trousers += painter.line([[mid(pelvis[1]) + 6 * s, pelvis[0][0] + 4 * s],
    [mid(pelvis[1]) + 8 * s, pelvis.at(-1)[0] - 4 * s]], CLOTH.trousers.dark, {width: 0.9, opacity: 0.7});

  // A back pocket and the belt loops.
  const seat = pelvis[Math.floor(pelvis.length * 0.4)];
  art.trousers += painter.shape([[seat[1] + 4 * s, seat[0]], [seat[1] + 13 * s, seat[0] + 0.8 * s],
    [seat[1] + 12.4 * s, seat[0] + 10 * s],
    [seat[1] + 8 * s, seat[0] + 12 * s], [seat[1] + 4 * s, seat[0] + 9.4 * s]], CLOTH.trousers,
      {sharp: true, flat: true, width: 0.7});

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

function strap(painter, rows, s, tones) {
  const first = rows[0];
  const third = rows[Math.min(rows.length - 1, 3)];
  return painter.line([[mid(first) - 3 * s, first[0]], [mid(third) - 1 * s, third[0]]], tones.base, {width: 3 * s})
    + painter.line([[rows.at(-2)[1], rows.at(-2)[0]], [rows.at(-2)[2], rows.at(-2)[0]]], tones.base,
      {width: 2.4 * s});
}

// The hanging part of a cloak: a grid of points from the shoulders to the calves, wider toward the hem, and its
// drawing. The game lets a cloth simulation move these points, so the grid has nearly square cells and the drawing
// stays inside it. The mantle over the shoulders with the hood on the neck follows the trunk, and the caps lie on the
// upper arms.
const CLOAK_CELLS = [8, 16];

function cloakArt(painter, spec, J) {
  const s = spec.scale;
  const tones = CLOTH.cloak;
  const depth = s * spec.depth;
  const [columns, rows] = CLOAK_CELLS;
  const [top, hem] = [J.neck[1] + 4 * s, lerp(J.knee[1], J.ankle[1], 0.6)];
  const at = (u, t) => [J.chest[0] + lerp(lerp(-18, -36, t ** 0.85), lerp(9, 13, t), u) * depth, lerp(top, hem, t)];
  const points = [];
  for (let row = 0; row <= rows; row++) {
    for (let column = 0; column <= columns; column++) points.push(at(column / columns, row / rows));
  }
  const edge = [0.02, 0.2, 0.4, 0.6, 0.8, 0.95];
  const ragged = [0.985, 0.955, 0.98, 0.95, 0.985, 0.96, 0.98];
  const border = [...edge.map((t) => at(0.975, t)), ...ragged.map((t, index) => at(0.975 - index * 0.158, t)),
    ...[...edge].reverse().map((t) => at(0.027, t))];
  let sheet = painter.shape(border, tones, {tension: 0.3, width: 1.4});
  for (const [u, from, wide] of [[0.2, 0.12, 0.09], [0.45, 0.22, 0.08], [0.7, 0.14, 0.09]]) {
    sheet += painter.patch([at(u, from), at(u + wide, 0.6), at(u + wide * 1.1, 0.94), at(u - wide * 0.4, 0.94),
      at(u - wide * 0.2, 0.55)], tones.dark, {opacity: 0.5, tension: 0.3});
    sheet += painter.line([at(u + wide * 1.5, from + 0.12), at(u + wide * 1.8, 0.6), at(u + wide * 1.9, 0.92)],
      tones.light, {width: 1.6, opacity: 0.45});
  }
  sheet += painter.line(ragged.map((t, index) => at(0.955 - index * 0.152, t - 0.035)), CLOTH.gold.dark,
    {width: 2, opacity: 0.8});

  const shape = profile(spec, J);
  const drape = trunkPiece(shape, s, 5.2, 0.02, 0.27);
  const nape = [J.neck[0] - 8 * depth, J.neck[1] - 1 * s];
  let mantle = painter.shape([[-13, 6], [-15, -3], [-9, -9], [0, -9], [7, -4], [9, 4], [2, 9], [-7, 10]].map(([x, y]) =>
    [nape[0] + x * depth, nape[1] + y * s]), palette(shade(tones.base, -0.14)), {tension: 0.5});
  mantle += painter.shape(outline(drape, 2 * s, 4 * s), tones, {tension: 0.4, width: 1.2});
  mantle += painter.line([[drape.at(-1)[1] + 2 * s, drape.at(-1)[0] - 1 * s], [mid(drape.at(-1)), drape.at(-1)[0] + 2 * s],
    [drape.at(-1)[2] - 2 * s, drape.at(-1)[0] - 1 * s]], CLOTH.gold.dark, {width: 1.8, opacity: 0.8});
  mantle += painter.dot([drape[1][2] - 5 * s, drape[1][0] + 4 * s], 3 * s, CLOTH.gold.base,
    {stroke: CLOTH.gold.line, width: 1});
  const corners = bounds([...drape.flatMap((row) => [[row[1], row[0]], [row[2], row[0]]]), [nape[0] - 15 * depth,
    nape[1] - 10 * s]]);

  const upper = slice(inflate(shape.arm([0, 0]), 4.4 * s), shape.arm([0, 0])[0][0], lerp(J.shoulder[1], J.elbow[1], 0.48));
  let cap = painter.shape(outline(upper, 4.8 * s, 2 * s), tones, {tension: 0.4, width: 1.2});
  cap += painter.line([[upper.at(-1)[1] + 1 * s, upper.at(-1)[0] - 1.6 * s], [upper.at(-1)[2] - 1 * s,
    upper.at(-1)[0] - 1.6 * s]], CLOTH.gold.dark, {width: 1.8, opacity: 0.8});
  return {
    columns: columns + 1, points, sheet, mantle, cap,
    mantleBox: {x1: Math.floor(corners.x1 - 4), y1: Math.floor(corners.y1 - 6), x2: Math.ceil(corners.x2 + 4),
      y2: Math.ceil(corners.y2 + 8)},
  };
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

// The pack hanging in front of the body, seen a little from the front: the bag with its opening, and the flap that
// turns
// on the edge nearest the body. Both are drawn where the pack bone rests, so the bone carries them.
function packFront(painter, spec, J, large) {
  const s = spec.scale;
  const [w, h] = large ? [46, 68] : [38, 52];
  const edge = 41 - w;
  const at = ([x, y, sharp]) => [J.pack[0] + (x + edge) * s, J.pack[1] + y * s, sharp];
  const tones = large ? CLOTH.field : CLOTH.canvas;
  const lip = [[4, 4.4], [w * 0.32, 8.6], [w * 0.66, 9.4], [w - 2, 6]];
  // The mouth lies behind the hand: the turned rear edge, the dark inside and a cloth that looks out.
  let mouth = painter.shape([[3.4, 6, 1], [5, 0.6], [w * 0.4, -3], [w - 6, -1.4], [w - 1.4, 7, 1], [w * 0.6, 13],
    [w * 0.3, 12.6]]
    .map(at), tones, {tension: 0.4});
  mouth += painter.patch([[5.6, 6], [8, 1.6], [w * 0.42, -0.8], [w - 7, 0.8], [w - 3.4, 7], [w * 0.6, 12],
    [w * 0.3, 11.6]].map(at),
    '#241c15');
  mouth += painter.patch([[w * 0.2, 9], [w * 0.24, 2.4], [w * 0.4, 1], [w * 0.52, 3.6], [w * 0.5, 10]].map(at),
    '#7f8b7a');
  // The front wall with its turned upper edge, a pocket with a flap and a button, seams and folds.
  let bag = painter.shape([...lip.map(([x, y], index) => [x, y, index === 0 || index === 3 ? 1 : 0]),
    [w + 0.4, h * 0.36],
    [w, h * 0.68], [w - 3, h - 5], [w * 0.8, h], [w * 0.3, h + 0.6], [5, h - 4], [2, h * 0.7],
      [1.4, h * 0.36]].map(at), tones,
  {tension: 0.45});
  bag += painter.line(lip.map(([x, y]) => at([x + (x < w / 2 ? 1 : -1), y + 2.6])), tones.light,
    {width: 1.2, opacity: 0.65});
  bag += painter.line(lip.map(([x, y]) => at([x + (x < w / 2 ? 1 : -1), y + 5])), tones.line,
    {width: 0.7, opacity: 0.5});
  const [top, low] = [h * 0.5, h * 0.88];
  bag += painter.shape([[w * 0.2, top + 3], [w * 0.8, top + 2.4], [w * 0.83, low - 3], [w * 0.75, low],
    [w * 0.26, low + 0.4],
    [w * 0.18, low - 3]].map(at), palette(shade(tones.base, -0.08)), {tension: 0.25, width: 0.8});
  bag += painter.shape([[w * 0.17, top], [w * 0.83, top - 0.8], [w * 0.84, top + 7], [w * 0.52, top + 11],
    [w * 0.18, top + 8]]
    .map(at), tones, {tension: 0.22, width: 0.8});
  bag += painter.dot(at([w * 0.52, top + 7.4]), 1.3 * s, CLOTH.steel.base, {stroke: tones.line, width: 0.5});
  for (const fold of [[[5, h * 0.24], [8, h * 0.38], [7, h * 0.5]], [[w - 4, h * 0.22], [w - 7, h * 0.34],
    [w - 6, h * 0.44]],
    [[w * 0.42, h * 0.27], [w * 0.5, h * 0.36], [w * 0.62, h * 0.3]]]) {
    bag += painter.line(fold.map(at), tones.dark, {width: 1.1, opacity: 0.6});
  }
  if (large) {
    bag += painter.shape([[4, h - 5], [w - 2, h - 6], [w + 1.6, h + 1], [w - 2, h + 7], [4, h + 8],
      [0, h + 1.4]].map(at),
      palette('#7d6a55'), {tension: 0.45});
    for (const x of [w * 0.26, w * 0.76]) {
      bag += painter.line([[x, h - 6], [x + 0.6, h + 7.4]].map(at), '#3d3026', {width: 1.8});
    }
  }
  // The flap lies over the mouth and turns on the edge away from the body.
  const flap = painter.shape([[1, 4], [4, -2], [w * 0.4, -4.6], [w - 5, -3], [w + 1, 3.4], [w + 0.6, 12], [w - 3, 19],
    [w * 0.5, 22.6],
    [4, 19.6], [0.6, 12]].map(at), tones, {tension: 0.45})
    + painter.line([[3.4, 15.4], [w * 0.5, 19], [w - 2.6, 15]].map(at), tones.dark, {width: 0.9, opacity: 0.7})
    + painter.line([[5, 3], [w * 0.4, 0], [w - 7, 1.4]].map(at), tones.light, {width: 1.6, opacity: 0.5})
    + painter.line([[w * 0.5, 9], [w * 0.5, 27]].map(at), CLOTH.belt.base, {width: 3})
    + painter.shape([[w * 0.5 - 2.6, 18.4], [w * 0.5 + 2.6, 18.4], [w * 0.5 + 2.6, 23], [w * 0.5 - 2.6, 23]].map(at),
      CLOTH.steel,
      {sharp: true, width: 0.6});
  const box = (x1, y1, x2, y2) => {
    const [a, b] = [at([x1, y1]), at([x2, y2])];
    return {x1: Math.floor(a[0]), y1: Math.floor(a[1]), x2: Math.ceil(b[0]), y2: Math.ceil(b[1])};
  };
  return {
    mouth: {svg: mouth, box: box(-2, -7, w + 4, 18)}, bag: {svg: bag, box: box(-3, 0, w + 5, h + 12)},
    flap: {svg: flap, box: box(-3, -8, w + 5, 31)}, strap: at([4, 6]),
  };
}

function slingArt(painter) {
  return '<rect x="0" y="0" width="8" height="40" fill="' + CLOTH.belt.line
    + '"/><rect x="1.4" y="0" width="5.2" height="40"'
    + ' fill="' + CLOTH.belt.base + '"/>' + painter.line([[2.6, 0], [2.6, 40]], CLOTH.belt.light,
      {width: 0.7, opacity: 0.8});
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
  art.shirt += drape(painter, short, CLOTH.shirt, {folds: SLEEVE_FOLDS, worn: [[[0.08, 0.45], [0.1, 0.8], [0.4, 0.86],
    [0.36, 0.5]]]});
  const long = slice(inflate(rows, 2.8 * s), rows[0][0], J.wrist[1] - 1 * s);
  art.coat = painter.shape(outline(long, 3.8 * s, 0), CLOTH.coat, {tension: 0.4});
  art.coat += painter.line([[long.at(-1)[1], long.at(-1)[0] - 4 * s], [long.at(-1)[2], long.at(-1)[0] - 4 * s]],
    CLOTH.coat.line, {width: 0.9});
  art.coat += painter.line([[J.elbow[0] - 6 * s, J.elbow[1] - 3 * s], [J.elbow[0] - 1 * s, J.elbow[1] + 1 * s],
    [J.elbow[0] + 3 * s, J.elbow[1] - 2 * s]], CLOTH.coat.dark, {width: 1, opacity: 0.6});
  art.coat += drape(painter, long, CLOTH.coat, {
    folds: [[[0.3, 0.05], [0.38, 0.6], [0.38, 0.06]], [[0.47, 0.96], [0.52, 0.4], [0.56, 0.95]],
      [[0.6, 0.04], [0.68, 0.6], [0.68, 0.06]],
      [[0.84, 0.97], [0.88, 0.4], [0.92, 0.96]]], shadow: 0.35,
  });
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
  art.gloves = drawHand(painter, spec, J, [0, 0], CLOTH.gloves, 1.4);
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
  art.trousers += drape(painter, full, CLOTH.trousers, {
    folds: [[[0.06, 0.98], [0.11, 0.5], [0.13, 0.97]], [[0.13, 0.96], [0.2, 0.62], [0.19, 0.97]],
      [[0.46, 0.04], [0.5, 0.5], [0.52, 0.05]],
      [[0.53, 0.05], [0.59, 0.42], [0.58, 0.05]], [[0.66, 0.97], [0.7, 0.42], [0.73, 0.96]], [[0.7, 0.04], [0.76, 0.6],
        [0.75, 0.06]]],
    worn: [[[0.42, 0.66], [0.45, 0.93], [0.54, 0.93], [0.56, 0.68]], [[0.14, 0.5], [0.16, 0.78], [0.34, 0.78],
      [0.32, 0.52]]],
  });
  const shaft = slice(inflate(rows, 2.6 * s), lerp(J.knee[1], J.ankle[1], 0.5), J.ankle[1]);
  const k = s * Math.sqrt(spec.limb);
  const foot = (points) => points.map(([x, y, sharp]) => [J.ankle[0] + x * k, y * s, sharp]);
  art.boots = painter.shape(foot([[-8.4, -15], [6, -15], [9.6, -11.6], [15, -9], [21, -8], [26.4, -6.6], [29.2, -3.8],
    [28.6, -1.4], [27.6, 0, 1], [-8.6, 0, 1], [-10, -3.4], [-9.6, -9]]), CLOTH.boots, {tension: 0.45});
  // The toe cap, the tongue under the laces and the sole with its heel.
  art.boots += painter.patch(foot([[20.4, -7.4], [25.8, -6], [28.2, -3.6], [27.6, -2.4], [19, -2.4], [18.6, -5]]),
    CLOTH.boots.light, {opacity: 0.35});
  art.boots += painter.line(foot([[20.2, -7.6], [18.4, -5], [18.8, -2.4]]), CLOTH.boots.line, {width: 0.9});
  art.boots += painter.line(foot([[-8.6, -7], [-4, -8.6], [0, -6.4], [1, -2.6]]), CLOTH.boots.line,
    {width: 0.8, opacity: 0.7});
  art.boots += painter.patch(foot([[-9.4, -2.6, 1], [28.8, -2.6, 1], [27.8, 0, 1], [4, 0, 1], [2.6, -0.9, 1],
    [-1, -0.9, 1], [-2, 0, 1],
    [-8.8, 0, 1]]), '#1d1712', {sharp: true});
  art.boots += painter.shape(outline(shaft, 0, 0), CLOTH.boots, {tension: 0.3});
  art.boots += drape(painter, shaft, CLOTH.boots, {folds: [[[0.6, 0.04], [0.72, 0.55], [0.74, 0.05]]],
    worn: [[[0.1, 0.5], [0.12, 0.8], [0.8, 0.8], [0.7, 0.55]]]});
  for (const [x, y] of [[8, -11], [12, -9]]) {
    art.boots += painter.line(foot([[x - 1.6, y + 3], [x + 1.4, y + 0.8]]), '#8b7a66', {width: 0.8});
  }
  art.boots += painter.line([[shaft[0][1], shaft[0][0] + 2 * s], [shaft[0][2], shaft[0][0] + 2 * s]],
    CLOTH.boots.light, {width: 0.9, opacity: 0.7});
  for (const t of [0.35, 0.6, 0.85]) {
    const y = lerp(shaft[0][0], shaft.at(-1)[0], t);
    const edge = slice(shaft, y, y + 0.1)[0][2];
    art.boots += painter.line([[edge - 6.4 * s, y - 0.6 * s], [edge - 2 * s, y + 0.6 * s]], '#8b7a66',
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
  // The button on top of the cap: it sits on the crown with its own rim.
  art.cap += painter.dot(at([-3.4, -36.5]), 1.5 * k, CLOTH.cap.base, {stroke: CLOTH.cap.line, width: 0.8 * k});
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
  // Three jewels over the band, each in a dark gold setting: a red one in the middle and a blue one at each side.
  const setting = {stroke: CLOTH.gold.dark, width: 0.6 * k};
  art.crown += painter.dot(at([-2, -34.6]), 1.5 * k, '#b6323a', setting);
  art.crown += painter.dot(at([-9.6, -33.6]), 1.1 * k, '#3a7cc0', setting);
  art.crown += painter.dot(at([5.6, -33.4]), 1.1 * k, '#3a7cc0', setting);
  return art;
}

// Held things are drawn in their own frame: the origin is the grip and +x runs toward the tip. `angle` is how far
// the thing's axis sits from the hand's direction (degrees, toward the palm side).
// The round wooden shield, its middle at the grip: five planks that run across the hand, so they stand upright when the
// hand points forward. The outer side has an iron rim, a band behind an iron boss, and rivets. The far hand shows the
// inner side: two battens and the loop that the hand holds.
const SHIELD = 40;
function shield(painter, inner) {
  const reach = SHIELD - 3;
  const edges = [-reach, -22.5, -7.6, 7.4, 22.6, reach];
  let svg = '';
  for (const [index, tone] of [-0.05, 0.05, -0.02, 0.08, -0.07].entries()) {
    const across = Array.from({length: 7}, (_, step) => edges[index] + (edges[index + 1] - edges[index]) * step / 6);
    const half = across.map((x) => [x, Math.sqrt(Math.max(0, reach * reach - x * x))]);
    svg += painter.shape([...half.map(([x, y]) => [x, -y]), ...[...half].reverse()],
      palette(shade(CLOTH.wood.base, tone - (inner ? 0.14 : 0))), {sharp: true, width: 0.9});
    const x = (edges[index] + edges[index + 1]) / 2;
    const long = Math.sqrt(reach * reach - x * x) - 7;
    svg += painter.line([[x - 2, -long], [x - 1, -long * 0.2], [x - 2.4, long * 0.6]], CLOTH.darkWood.base,
      {width: 0.8, opacity: 0.55});
    svg += painter.line([[x + 3, -long * 0.5], [x + 2, long * 0.3], [x + 3, long]], CLOTH.darkWood.base,
      {width: 0.8, opacity: 0.45});
  }
  const iron = palette(shade(CLOTH.steel.base, -0.22));
  const ring = Array.from({length: 49}, (_, step) => [Math.cos(step * Math.PI / 24), Math.sin(step * Math.PI / 24)]);
  const round = (r) => ring.map(([x, y]) => [x * r, y * r]);
  const band = (y, tones) => painter.shape([[-reach + 3, y - 3.4], [reach - 3, y - 3.4], [reach - 3, y + 3.4],
    [-reach + 3, y + 3.4]], tones, {sharp: true, vertical: true, width: 0.8});
  if (inner) {
    svg += band(-17, CLOTH.darkWood) + band(17, CLOTH.darkWood);
    svg += painter.line([[-3, -17], [4, 0], [-3, 17]], CLOTH.belt.line, {width: 6})
      + painter.line([[-3, -17], [4, 0], [-3, 17]], CLOTH.belt.light, {width: 4});
  } else {
    svg += band(0, iron);
  }
  svg += painter.line(round(SHIELD - 2.4), iron.line, {width: 6.4}) + painter.line(round(SHIELD - 2.4), iron.base,
    {width: 4.6});
  svg += painter.line(ring.slice(24, 38).map(([x, y]) => [x * (SHIELD - 1.6), y * (SHIELD - 1.6)]), iron.light,
    {width: 1.2, opacity: 0.8});
  for (let step = 0; step < 8; step++) {
    const angle = (step + 0.5) * Math.PI / 4;
    svg += painter.circle((SHIELD - 2.4) * Math.cos(angle), (SHIELD - 2.4) * Math.sin(angle), 1.5, iron.light,
      {stroke: iron.line, width: 0.6});
  }
  if (inner) return svg;
  for (const x of [-26, 26]) svg += painter.circle(x, 0, 1.7, iron.light, {stroke: iron.line, width: 0.6});
  return svg + painter.circle(0, 0, 13, iron.dark, {stroke: iron.line, width: 1.2})
    + painter.circle(0, 0, 9.6, CLOTH.steel.base, {stroke: iron.line, width: 0.8})
    + painter.circle(-2.4, -2.8, 4.6, CLOTH.steel.light) + painter.circle(-3.2, -3.8, 1.8, '#eef2f5');
}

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
  items.arrow = {svg: arrowShape(painter, -BRACE, 0, ARROW), box: [-BRACE - 2, -7, -BRACE + ARROW + 4, 7], angle: 0};
  items.string = {svg: '<rect x="0" y="0" width="8" height="8" fill="#d8ceb4"/>', box: [0, 0, 8, 8], angle: 0};
  // Three potatoes close together around the grip; the one toward the tip shows in front of the closed hand.
  // They are painted last, so the art before them keeps its place.
  const spuds = [[1.5, 4.6, 6, 4.6, -0.3, 0], [9.5, 0.5, 5.4, 4.4, 0.5, -0.07], [4, -5.6, 5.6, 4, 0.15, 0.07]];
  items['IT-28'] = {svg: spuds.map((row) => potato(painter, ...row)).join(''), box: [-6, -11, 16, 11], angle: 80};
  const edge = SHIELD + 2;
  items['IT-31'] = {svg: shield(painter, false), box: [-edge, -edge, edge, edge], angle: 0};
  items.shieldback = {svg: shield(painter, true), box: [-edge, -edge, edge, edge], angle: 0};
  return items;
}

// One potato: a lumpy oval round (cx, cy) with the half axes rx and ry, turned by `tilt` radians, in the potato
// tone made lighter or darker by `tone`, with a pale streak and three small dark eyes.
function potato(painter, cx, cy, rx, ry, tilt, tone) {
  const tones = palette(shade(CLOTH.potato.base, tone));
  const at = ([x, y]) => [cx + x * rx * Math.cos(tilt) - y * ry * Math.sin(tilt),
    cy + x * rx * Math.sin(tilt) + y * ry * Math.cos(tilt)];
  const rim = [[1, 0.05], [0.72, 0.72], [0.1, 0.94], [-0.6, 0.8], [-1, 0.1], [-0.74, -0.66], [-0.05, -1],
    [0.66, -0.74]];
  let svg = painter.shape(rim.map(at), tones, {tension: 0.5, width: 0.7});
  svg += painter.line([[-0.55, -0.35], [-0.1, -0.62], [0.4, -0.5]].map(at), tones.light, {width: 0.8, opacity: 0.7});
  for (const spot of [[-0.4, 0.2], [0.3, 0.32], [0.42, -0.2]]) {
    const [x, y] = at(spot);
    svg += painter.circle(x, y, 0.65, POTATO_EYE);
  }
  return svg;
}

// The length of an arrow in rig pixels: a little longer than the draw, so its head stays in front of the bow.
const ARROW = 112;

function arrowShape(painter, x, y, length) {
  return painter.line([[x, y], [x + length - 6, y]], '#3a2c1c', {width: 4, sharp: true})
    + painter.line([[x, y], [x + length - 6, y]], '#e2cd9c', {width: 2.6, sharp: true})
    + painter.patch([[x + length - 10, y - 4], [x + length, y], [x + length - 10, y + 4]], '#8e959c',
      {sharp: true})
    + painter.patch([[x + 1, y], [x + 4, y - 5], [x + 15, y - 5], [x + 12, y]], '#b9473e', {sharp: true})
    + painter.patch([[x + 1, y], [x + 4, y + 5], [x + 15, y + 5], [x + 12, y]], '#d9d2c2', {sharp: true});
}

// The stuck arrow in the box of the flying one, so the game shows either at the same place.
function stuckArt(painter) {
  return {svg: stuckShape(painter, -BRACE, 0, ARROW), box: [-BRACE - 2, -7, -BRACE + ARROW + 4, 7]};
}

// An arrow that has struck: the head is gone in the wood, the shaft ends in a dark hole with a few splinters.
function stuckShape(painter, x, y, length) {
  const end = x + length - 15;
  return painter.patch([[end - 3, y - 4.4], [end + 2.6, y - 5.6], [end + 5, y - 0.4], [end + 2, y + 5.4],
    [end - 3.4, y + 4]], '#2a2018',
    {opacity: 0.75})
    + painter.line([[x, y], [end, y]], '#3a2c1c', {width: 4, sharp: true})
    + painter.line([[x, y], [end, y]], '#e2cd9c', {width: 2.6, sharp: true})
    + painter.line([[end - 1, y - 2.6], [end + 5.4, y - 6.2]], '#c7a875', {width: 1.3})
    + painter.line([[end - 1, y + 2.6], [end + 4.6, y + 6]], '#c7a875', {width: 1.3})
    + painter.line([[end + 1, y - 1], [end + 1.6, y + 2]], '#1d1610', {width: 1.6})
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

module.exports = {
  CLOTH, armArt, cloakArt, headArt, heldArt, legArt, packArt, packFront, place, slingArt, stuckArt, torsoArt
};
