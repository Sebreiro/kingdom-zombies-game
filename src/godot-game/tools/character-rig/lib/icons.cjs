'use strict';

// The inventory icon of every item, drawn from the same art the characters wear and hold. A held thing is the held
// drawing itself, turned upright. A worn piece uses the colours and details of the worn drawing (pocket, lapel,
// plates, pouches, bedroll) seen from the front, because the worn drawing is a side view cut for the skeleton.
// An icon has the shape of its inventory footprint, so it fills its grid cells.

const {Painter, bounds, fmt, palette, shade} = require('./draw.cjs');
const {BODIES, joints} = require('./bodies.cjs');
const {BRACE} = require('./clips.cjs');
const {headPlace} = require('./figure.cjs');
const {pack} = require('./sheet.cjs');
const {CLOTH, headArt, heldArt} = require('./wardrobe.cjs');

// Sheet pixels per inventory grid cell: twice the size of a cell on screen, so an enlarged window stays sharp.
const CELL = 64;
const MARGIN = 4;
const SHEET_WIDTH = 1024;
const LINE = 2.2;
const THREAD = '#c9b98e';

// The right half of a symmetric outline, top to bottom, closed over the vertical axis at x = 0.
function both(half) {
  return [...half, ...half.filter((point) => point[0] !== 0).reverse().map(([x, y, corner]) => [-x, y, corner])];
}

const flip = (points) => points.map(([x, y, corner]) => [-x, y, corner]);

function box(x1, y1, x2, y2) {
  return [[x1, y1], [x2, y1], [x2, y2], [x1, y2]];
}

function oval(cx, cy, rx, ry) {
  return Array.from({length: 12}, (_, index) => {
    const angle = index * Math.PI / 6;
    return [cx + rx * Math.cos(angle), cy + ry * Math.sin(angle)];
  });
}

function group(svg, dx, dy, scale = 1, turn = 0) {
  return '<g transform="translate(' + fmt(dx) + ' ' + fmt(dy) + ')' + (turn ? ' rotate(' + fmt(turn) + ')' : '')
    + (scale === 1 ? '' : ' scale(' + (Math.round(scale * 10000) / 10000) + ')') + '">' + svg + '</g>';
}

// Art inside `area` [x1, y1, x2, y2] turned by `turn` degrees, scaled and centred to fill a footprint.
function fitted(svg, area, turn, width, height) {
  const angle = turn * Math.PI / 180;
  const corners = box(...area).map(([x, y]) => [x * Math.cos(angle) - y * Math.sin(angle),
    x * Math.sin(angle) + y * Math.cos(angle)]);
  const space = bounds(corners);
  const scale = Math.min((width - 2 * MARGIN) / (space.x2 - space.x1), (height - 2 * MARGIN) / (space.y2 - space.y1));
  return group(svg, width / 2 - (space.x1 + space.x2) / 2 * scale, height / 2 - (space.y1 + space.y2) / 2 * scale,
    scale, turn);
}

function money(painter) {
  const {gold} = CLOTH;
  let svg = '';
  for (const [cx, base, count] of [[21, 54, 4], [43, 56, 6], [32, 60, 2]]) {
    for (let index = 0; index < count; index++) {
      const y = base - index * 6;
      svg += painter.shape([[cx - 15, y - 6, 1], [cx + 15, y - 6, 1], [cx + 15, y - 1], [cx, y + 3.6], [cx - 15, y - 1]],
        gold, {tension: 0.5, width: 1.6});
      svg += painter.shape(oval(cx, y - 6, 15, 4.6), gold, {width: 1.6});
    }
    svg += painter.line(oval(cx, base - (count - 1) * 6 - 6, 8.6, 2.4), gold.dark, {width: 1.4});
  }
  return svg;
}

function shirt(painter) {
  const tones = CLOTH.shirt;
  const sleeve = [[34, 14], [58, 40], [44, 58, 1], [28, 44]];
  let svg = painter.shape(sleeve, tones, {width: LINE, tension: 0.3}) + painter.shape(flip(sleeve), tones,
    {width: LINE, tension: 0.3});
  svg += painter.line([[54, 35], [40, 53]], tones.line, {width: 1.6, opacity: 0.7})
    + painter.line([[-54, 35], [-40, 53]], tones.line, {width: 1.6, opacity: 0.7});
  svg += painter.shape(both([[0, 22], [13, 8, 1], [36, 14], [37, 60], [39, 117, 1], [0, 121]]), tones,
    {width: LINE, tension: 0.35});
  svg += painter.patch(both([[0, 24], [11, 10, 1], [0, 13]]), tones.line, {tension: 0.3});
  svg += painter.shape([[-13, 8, 1], [0, 24, 1], [-9, 32, 1], [-20, 12, 1]], palette(shade(tones.base, 0.14)),
    {sharp: true, width: 1.8});
  svg += painter.shape([[13, 8, 1], [0, 24, 1], [9, 32, 1], [20, 12, 1]], palette(shade(tones.base, 0.14)),
    {sharp: true, width: 1.8});
  svg += painter.line([[0, 26], [0, 118]], tones.line, {width: 1.8});
  for (const y of [44, 64, 84, 104]) svg += painter.circle(4.6, y, 2, tones.line);
  svg += painter.shape(box(13, 44, 31, 64), tones, {sharp: true, flat: true, width: 1.8});
  svg += painter.line([[13, 49], [31, 49]], tones.line, {width: 1.4});
  svg += painter.line([[-26, 62], [-20, 84], [-25, 108]], tones.dark, {width: 2.4, opacity: 0.7});
  return group(svg, 64, 0);
}

function coat(painter) {
  const tones = CLOTH.coat;
  const light = palette(shade(tones.base, 0.16));
  const sleeve = [[30, 16], [46, 32], [56, 84], [59, 134, 1], [41, 138, 1], [36, 92], [26, 50]];
  let svg = painter.shape(sleeve, tones, {width: LINE, tension: 0.35}) + painter.shape(flip(sleeve), tones,
    {width: LINE, tension: 0.35});
  svg += painter.line([[40, 124], [58, 121]], tones.line, {width: 2}) + painter.line([[-40, 124], [-58, 121]],
    tones.line, {width: 2});
  svg += painter.shape(both([[0, 16], [16, 8, 1], [34, 16], [35, 70], [43, 180, 1], [0, 186]]), tones,
    {width: LINE, tension: 0.3});
  svg += painter.patch(both([[0, 46], [12, 10, 1], [0, 14]]), CLOTH.shirt.dark, {sharp: true});
  svg += painter.line([[4, 48], [6, 184]], tones.line, {width: 2.2});
  for (const side of [1, -1]) {
    svg += painter.shape([[side * 14, 6], [side * 27, 14], [side * 25, 38], [side * 20, 40], [side * 3, 66],
      [side * 1, 46]], light, {sharp: true, width: 2});
    svg += painter.shape([[side * 14, 122], [side * 35, 120], [side * 37, 146], [side * 15, 148]], tones,
      {sharp: true, flat: true, width: 1.8});
    svg += painter.line([[side * 14, 129], [side * 35.6, 127]], tones.line, {width: 1.8});
  }
  for (const y of [78, 98, 118, 138]) svg += painter.circle(11, y, 2.8, tones.light, {stroke: tones.line, width: 1.2});
  svg += painter.line([[-26, 70], [-22, 96], [-26, 112]], tones.dark, {width: 2.6, opacity: 0.8});
  return group(svg, 64, 0);
}

// The cloak from the front: the hood lies on the shoulders, a clasp closes it, and the sides fall open below.
function cloak(painter) {
  const tones = CLOTH.cloak;
  const inside = palette(shade(tones.base, -0.38));
  let svg = painter.shape(both([[0, 34], [22, 30], [36, 70], [40, 168, 1], [0, 172]]), inside, {width: LINE, tension: 0.3});
  for (const side of [1, -1]) {
    const half = [[2, 38], [20, 24], [38, 34], [47, 74], [54, 130], [58, 176, 1], [44, 182], [30, 176], [17, 182, 1],
      [15, 120], [9, 70]];
    svg += painter.shape(side > 0 ? half : flip(half), tones, {width: LINE, tension: 0.35});
    svg += painter.patch([[side * 30, 60], [side * 40, 120], [side * 43, 172], [side * 33, 172], [side * 31, 116]],
      tones.dark, {opacity: 0.55, tension: 0.3});
    svg += painter.line([[side * 48, 104], [side * 52, 168]], tones.light, {width: 2.6, opacity: 0.5});
    svg += painter.line([[side * 19, 170], [side * 30, 165], [side * 44, 171], [side * 56, 166]], CLOTH.gold.dark,
      {width: 3});
  }
  svg += painter.shape(both([[0, 8], [20, 12], [31, 28], [22, 46], [0, 54]]), tones, {width: LINE, tension: 0.5});
  svg += painter.patch(both([[0, 18], [13, 21], [18, 31], [11, 40], [0, 43]]), inside.dark, {tension: 0.5});
  svg += painter.dot([0, 52], 5.4, CLOTH.gold.base, {stroke: CLOTH.gold.line, width: 1.8});
  return group(svg, 64, 0);
}

function trousers(painter) {
  const tones = CLOTH.trousers;
  const leg = [[2, 34], [30, 10], [36, 40], [38, 80], [37, 120, 1], [13, 122, 1], [9, 84], [3, 50]];
  let svg = '';
  for (const side of [1, -1]) {
    svg += painter.shape(side > 0 ? leg : flip(leg), tones, {width: LINE, tension: 0.3});
    svg += painter.line([[side * 13, 114], [side * 37, 112]], tones.line, {width: 1.8});
    svg += painter.line([[side * 16, 76], [side * 23, 81], [side * 31, 76]], tones.dark, {width: 2.6});
  }
  svg += painter.shape(both([[0, 8], [28, 8, 1], [34, 30], [33, 42], [8, 50], [0, 54]]), tones, {stroke: false,
    tension: 0.3});
  svg += painter.line([[28, 9], [33.4, 26], [35.4, 40]], tones.line, {width: LINE});
  svg += painter.line([[-28, 9], [-33.4, 26], [-35.4, 40]], tones.line, {width: LINE});
  svg += painter.line([[3, 52], [0, 55], [-3, 52]], tones.line, {width: LINE});
  svg += painter.shape(box(-29, 6, 29, 17), palette(shade(tones.base, -0.16)), {sharp: true, width: LINE});
  for (const x of [-20, 20]) svg += painter.line([[x, 5], [x, 18.6]], tones.light, {width: 3.6});
  svg += painter.circle(0, 11.6, 2.8, CLOTH.steel.base);
  svg += painter.line([[0, 17], [0, 52]], tones.line, {width: 2});
  svg += painter.line([[5, 18], [6, 36], [1, 43]], tones.line, {width: 1.4, opacity: 0.8});
  for (const side of [1, -1]) {
    svg += painter.line([[side * 16, 18], [side * 21, 29], [side * 33, 31]], tones.line, {width: 2});
  }
  return group(svg, 64, 0);
}

function mask(painter) {
  const tones = CLOTH.mask;
  let svg = '';
  for (const side of [1, -1]) {
    svg += painter.line([[side * 20, 22], [side * 29, 24], [side * 28, 40], [side * 18, 42]], tones.light, {width: 3});
  }
  svg += painter.shape(both([[0, 13], [12, 16], [22, 20, 1], [21, 38], [12, 50], [0, 54]]), tones,
    {width: LINE, tension: 0.45});
  for (const [y, reach] of [[25, 19], [33, 19], [41, 15]]) {
    svg += painter.line([[-reach, y - 2], [0, y + 1], [reach, y - 2]], tones.line, {width: 1.8});
    svg += painter.line([[-reach + 1, y], [0, y + 3], [reach - 1, y]], tones.light, {width: 1.2, opacity: 0.8});
  }
  return group(svg, 32, 0);
}

function glove(painter) {
  const tones = CLOTH.gloves;
  let svg = painter.shape([[4, 30], [-3, 25], [-6, 18], [-1.6, 16], [4, 22]], tones, {width: 1.8});
  svg += painter.shape([[3, 44, 1], [3, 26], [3.4, 11], [6, 7], [9, 10], [10, 5.4], [13, 4], [15.4, 8], [17, 5.6],
    [20, 7], [20.6, 12], [23, 11.4], [25, 15], [24, 32], [22, 44, 1]], tones, {width: 1.8, tension: 0.45});
  for (const [x, top] of [[9.4, 11], [15.2, 9], [20.4, 13]]) {
    svg += painter.line([[x, top], [x, 24]], tones.line, {width: 1.3});
  }
  svg += painter.shape([[1, 43], [24, 43], [26, 55], [-1, 55]], palette(shade(tones.base, 0.12)), {sharp: true,
    width: 1.8});
  svg += painter.line([[1, 49], [24.6, 49]], tones.line, {width: 1.3});
  return svg;
}

function gloves(painter) {
  return group(glove(painter), 34.5, 4) + '<g transform="translate(28 7) scale(-1 1)">' + glove(painter) + '</g>';
}

function boot(painter) {
  const tones = CLOTH.boots;
  let svg = painter.shape([[6, 6, 1], [29, 6, 1], [29, 24], [36, 32], [51, 35], [57, 43], [56, 50, 1], [5, 50, 1],
    [4, 38], [7, 22]], palette('#4f3f33'), {width: LINE, tension: 0.4});
  svg += painter.shape(box(3, 49, 58, 56), palette('#2a211b'), {tension: 0.15, width: 1.8});
  svg += painter.shape(box(4, 3, 31, 12), palette(shade(CLOTH.gloves.base, 0.1)), {tension: 0.15, width: 1.8});
  svg += painter.line([[42, 35], [39, 42], [41, 49]], tones.line, {width: 1.8});
  for (const [x, y] of [[18, 18], [19, 26], [25, 33]]) {
    svg += painter.line([[x, y], [x + 10, y + 2]], '#b8a58c', {width: 2.4});
  }
  return svg;
}

function boots(painter) {
  return group(boot(painter), 1, 3) + group(boot(painter), 1, 66);
}

function helmet({painter, spec, J, width, height}) {
  const at = headPlace(spec, J);
  const [x1, y1] = at([-24.5, -39]);
  const [x2, y2] = at([17, -13]);
  return fitted(headArt(painter, spec, J).shell, [x1, y1, x2, y2], 0, width, height);
}

function cap({painter, spec, J, width, height}) {
  const at = headPlace(spec, J);
  const [x1, y1] = at([-21.6, -38]);
  const [x2, y2] = at([23.6, -18]);
  return fitted(headArt(painter, spec, J).cap, [x1, y1, x2, y2], 0, width, height);
}

// The front of a sleeveless vest: wide shoulders, deep armholes, straight sides.
const vest = (waist, bottom) => both([[0, 28], [15, 24], [20, 8, 1], [40, 12, 1], [38, 36], [waist, 60],
  [waist - 1, bottom, 1], [0, bottom + 5]]);

function improvised(painter) {
  const tones = CLOTH.leather;
  let svg = painter.shape(vest(52, 172), tones, {width: LINE, tension: 0.35});
  const patches = [[-46, 64, -4, 98, '#6a5a47'], [2, 58, 46, 92, '#84735a'], [-46, 104, -10, 140, '#84735a'],
    [-4, 98, 46, 130, '#5f5140'], [-46, 146, 4, 168, '#6a5a47'], [10, 136, 46, 168, '#84735a']];
  for (const [x1, y1, x2, y2, colour] of patches) {
    svg += painter.shape(box(x1, y1, x2, y2), palette(colour), {tension: 0.12, width: 1.8});
    for (let x = x1 + 8; x < x2 - 4; x += 10) {
      svg += painter.line([[x, y1 - 3], [x + 2, y1 + 4]], THREAD, {width: 1.8});
    }
  }
  for (const side of [1, -1]) {
    svg += painter.line([[side * 30, 10], [side * 31, 34]], CLOTH.belt.base, {width: 9, sharp: true});
    svg += painter.shape(box(side * 31 - 6, 28, side * 31 + 6, 38), CLOTH.steel, {sharp: true, width: 1.6});
  }
  svg += painter.shape(box(-52, 128, 52, 140), CLOTH.belt, {tension: 0.1, width: 1.8});
  svg += painter.shape(box(-8, 125, 8, 143), CLOTH.steel, {sharp: true, width: 1.8});
  svg += painter.patch(box(-4, 129, 4, 139), CLOTH.belt.base, {sharp: true});
  return group(svg, 64, 4);
}

function plated(painter) {
  const tones = CLOTH.plate;
  let svg = painter.shape(vest(58, 168), CLOTH.belt, {width: LINE, tension: 0.35});
  for (const side of [1, -1]) {
    const pad = [[36, 10], [62, 14], [80, 36], [82, 62, 1], [60, 58], [44, 40]].map(([x, y, corner]) =>
      [side * x, y, corner]);
    svg += painter.shape(pad, tones, {width: LINE, tension: 0.4});
    svg += painter.line([[side * 48, 24], [side * 64, 32], [side * 72, 52]], tones.line, {width: 2});
    svg += painter.circle(side * 70, 34, 2.6, tones.light, {stroke: tones.line, width: 1});
  }
  svg += painter.shape(both([[0, 36], [17, 32], [24, 16, 1], [38, 20], [38, 44], [50, 62], [51, 82, 1], [0, 90]]), tones,
    {width: LINE, tension: 0.35});
  for (const y of [86, 110, 134]) {
    svg += painter.shape(both([[0, y + 5], [53, y - 2, 1], [53, y + 21, 1], [0, y + 29]]), tones, {width: LINE,
      tension: 0.3});
    svg += painter.line([[-46, y + 4], [0, y + 11], [46, y + 4]], tones.light, {width: 2, opacity: 0.7});
    for (const x of [-45, 45]) svg += painter.circle(x, y + 11, 2.8, tones.light, {stroke: tones.line, width: 1});
  }
  svg += painter.line([[0, 42], [0, 86]], tones.line, {width: 2});
  for (const x of [-28, 28]) svg += painter.circle(x, 30, 2.8, tones.light, {stroke: tones.line, width: 1});
  svg += painter.line([[-30, 52], [-22, 68]], tones.light, {width: 3, opacity: 0.8});
  return group(svg, 96, 10);
}

function pocket(painter, x1, y1, x2, y2, tones, width = LINE) {
  const lid = y1 + (y2 - y1) * 0.42;
  return painter.shape(box(x1, y1, x2, y2), tones, {tension: 0.2, width})
    + painter.shape([[x1 - 1, y1], [x2 + 1, y1], [x2, lid - 2], [(x1 + x2) / 2, lid + 3], [x1, lid - 2]],
      palette(shade(tones.base, 0.12)), {tension: 0.2, width})
    + painter.circle((x1 + x2) / 2, lid - 2, 2.8, CLOTH.steel.base, {stroke: CLOTH.steel.line, width: 1});
}

function belt(painter) {
  let svg = painter.shape(box(4, 20, 124, 34), palette('#5d4834'), {tension: 0.08, width: LINE});
  svg += painter.line([[8, 23.6], [120, 23.6]], CLOTH.belt.light, {width: 1.2, opacity: 0.8});
  svg += painter.line([[8, 30.6], [120, 30.6]], CLOTH.belt.light, {width: 1.2, opacity: 0.8});
  svg += painter.shape(box(54, 15, 74, 39), CLOTH.steel, {sharp: true, width: 1.8});
  svg += painter.patch(box(59, 21, 69, 33), CLOTH.belt.line, {sharp: true});
  svg += painter.line([[63, 27], [73, 27]], CLOTH.steel.light, {width: 2.4});
  return svg + pocket(painter, 13, 17, 45, 57, CLOTH.pouch) + pocket(painter, 83, 17, 115, 57, CLOTH.pouch);
}

function pouch(painter) {
  const tones = CLOTH.pouch;
  let svg = painter.shape(box(18, 10, 46, 44), CLOTH.belt, {tension: 0.1, width: LINE});
  svg += painter.patch(box(24, 16, 40, 30), '#1f1812', {sharp: true});
  svg += painter.shape([[9, 38], [55, 38], [58, 104], [50, 117], [14, 117], [6, 104]], tones, {tension: 0.25,
    width: LINE});
  svg += painter.line([[12, 100], [32, 106], [52, 100]], tones.dark, {width: 2.4, opacity: 0.8});
  svg += painter.shape([[7, 36], [57, 36], [56, 62], [32, 82], [8, 62]], palette(shade(tones.base, 0.14)),
    {tension: 0.25, width: LINE});
  svg += painter.line([[13, 60], [32, 75], [51, 60]], THREAD, {width: 1.4, opacity: 0.8});
  return svg + painter.circle(32, 67, 4.4, CLOTH.steel.base, {stroke: CLOTH.steel.line, width: 1.4});
}

function straps(painter, x, top, bottom) {
  return painter.shape(box(x - 5, top, x + 5, bottom), CLOTH.belt, {sharp: true, width: 1.8})
    + painter.shape(box(x - 7, bottom - 16, x + 7, bottom - 4), CLOTH.steel, {sharp: true, width: 1.6})
    + painter.patch(box(x - 3, bottom - 12.6, x + 3, bottom - 7.4), CLOTH.belt.line, {sharp: true});
}

function smallPack(painter) {
  const tones = CLOTH.canvas;
  let svg = painter.line([[-13, 26], [-11, 8], [11, 8], [13, 26]], CLOTH.belt.base, {width: 6});
  for (const side of [1, -1]) {
    svg += painter.line([[side * 44, 52], [side * 57, 88], [side * 48, 150]], CLOTH.belt.base, {width: 8});
  }
  svg += painter.shape(both([[0, 18], [30, 21], [46, 42], [50, 100], [49, 168], [36, 182], [0, 184]]), tones,
    {width: LINE, tension: 0.45});
  svg += pocket(painter, -34, 112, 34, 168, palette(shade(tones.base, -0.08)));
  svg += painter.shape(both([[0, 18], [31, 21], [47, 44], [47, 78], [24, 94], [0, 97]]), palette(shade(tones.base, 0.1)),
    {width: LINE, tension: 0.45});
  svg += painter.line([[-38, 74], [-20, 86], [0, 89], [20, 86], [38, 74]], THREAD, {width: 1.6, opacity: 0.7});
  return group(svg + straps(painter, 0, 52, 110), 64, 0);
}

function fieldPack(painter) {
  const tones = CLOTH.field;
  let svg = '';
  for (const side of [1, -1]) {
    svg += painter.shape([[side * 58, 128], [side * 86, 132], [side * 88, 204], [side * 80, 214], [side * 58, 214]],
      palette(shade(tones.base, -0.1)), {tension: 0.25, width: LINE});
    svg += painter.line([[side * 60, 150], [side * 86, 151]], tones.line, {width: 2.2});
  }
  svg += painter.shape(both([[0, 46], [44, 48], [62, 72], [67, 140], [66, 226], [50, 244], [0, 246]]), tones,
    {width: LINE, tension: 0.45});
  svg += pocket(painter, -44, 158, 44, 230, palette(shade(tones.base, -0.08)));
  svg += painter.shape(both([[0, 44], [46, 47], [64, 76], [62, 112], [34, 130], [0, 134]]),
    palette(shade(tones.base, 0.1)), {width: LINE, tension: 0.45});
  svg += straps(painter, -30, 58, 152) + straps(painter, 30, 58, 152);
  const roll = palette('#7d6a55');
  svg += painter.shape(box(-74, 10, 74, 48), roll, {tension: 0.22, width: LINE, vertical: true});
  for (const side of [1, -1]) {
    svg += painter.shape(oval(side * 72, 29, 9, 18), roll, {width: LINE});
    svg += painter.line(oval(side * 72, 29, 4, 9), roll.line, {width: 1.6});
    svg += painter.line([[side * 30, 9], [side * 30, 49]], '#3d3026', {width: 7, sharp: true});
  }
  return group(svg, 96, 0);
}

// A stack of three short logs, one above the other: brown bark with darker lines, and a pale cut end with a ring.
function wood(painter) {
  const end = palette('#d6bf93');
  let svg = '';
  for (const [top, dx, tone] of [[7, 1, 0.05], [46, -1, -0.06], [85, 0.5, 0]]) {
    const bark = palette(shade(CLOTH.wood.base, tone));
    const middle = top + 18;
    let log = painter.shape([[15, top], [47.5, top, 1], [47.5, top + 36, 1], [15, top + 36], [8, top + 28],
      [6.5, middle], [8, top + 8]], bark, {tension: 0.4, vertical: true, width: LINE});
    for (const [x1, x2, y, bend] of [[12, 36, 8, 1.4], [18, 40, 17, -1.2], [11, 30, 25, 1], [22, 39, 31, -1]]) {
      log += painter.line([[x1, top + y], [(x1 + x2) / 2, top + y + bend], [x2, top + y]], CLOTH.darkWood.base,
        {width: 2, opacity: 0.85});
    }
    log += painter.shape(oval(47.5, middle, 9, 18), end, {width: LINE});
    const ring = oval(47.5, middle, 5, 10.6);
    log += painter.line([...ring, ring[0]], end.dark, {width: 1.6});
    log += painter.circle(47.5, middle, 1.8, end.line);
    svg += group(log, dx, 0);
  }
  return svg;
}

// A small heap of metal pieces: a bent grey plate behind, a nut, a short pipe, and a rust-brown shard in front.
function scraps(painter) {
  const {steel} = CLOTH;
  const dull = palette(shade(steel.base, -0.24));
  const rust = palette('#9a5230');
  let svg = painter.shape([[9, 34], [24, 9], [33, 30], [20, 52]], steel, {sharp: true, width: LINE});
  svg += painter.shape([[24, 9], [45, 7], [51, 24], [33, 30]], dull, {sharp: true, width: LINE});
  svg += painter.line([[14, 33], [23, 17]], steel.light, {width: 2, opacity: 0.8});
  svg += painter.circle(37, 14, 1.9, steel.line) + painter.circle(44, 20, 1.9, steel.line);
  const nut = Array.from({length: 6}, (_, index) => [47 + 8.5 * Math.cos(index * Math.PI / 3),
    34 + 8.5 * Math.sin(index * Math.PI / 3)]);
  svg += painter.shape(nut, steel, {sharp: true, width: 1.8});
  svg += painter.circle(47, 34, 3.4, dull.dark, {stroke: steel.line, width: 1.4});
  svg += painter.shape([[31, 44], [53, 44, 1], [53, 58, 1], [31, 58], [28, 51]], dull, {tension: 0.4, vertical: true,
    width: LINE});
  svg += painter.line([[32, 47.6], [50, 47.6]], steel.light, {width: 1.6, opacity: 0.7});
  svg += painter.shape(oval(53, 51, 4.5, 7), steel, {width: 1.8});
  svg += painter.patch(oval(53, 51, 2.5, 4.4), steel.line);
  svg += painter.shape([[6, 58], [11, 41], [22, 37], [31, 47], [35, 58]], rust, {sharp: true, width: LINE});
  svg += painter.line([[13, 55], [18, 46], [25, 50]], rust.line, {width: 1.6});
  svg += painter.circle(26, 54, 1.6, rust.light) + painter.circle(15, 44, 1.3, rust.light);
  return svg;
}

// Each held thing runs along +x from grip to tip; the turn brings its tip up. A drawing much smaller than its hand
// cell names its own area.
function held(id, turn, area) {
  return ({items, width, height}) => fitted(items[id].svg, area ?? items[id].box, turn, width, height);
}

function bow({painter, items, width, height}) {
  const item = items['IT-07'];
  const string = painter.line([[-BRACE, -83], [-BRACE, 83]], '#d8ceb4', {width: 1.8, sharp: true});
  return fitted(string + item.svg, item.box, 14, width, height);
}

const DRAWINGS = {
  'IT-01': ({painter}) => money(painter),
  'IT-02': held('IT-02', -78),
  'IT-03': held('IT-03', -78),
  'IT-04': held('IT-04', -84),
  'IT-05': held('IT-05', -84),
  'IT-06': held('IT-06', -86),
  'IT-07': bow,
  'IT-08': held('IT-08', 0, [-4, -9.4, 11.6, 11.4]),
  'IT-09': held('IT-09', 0, [-5, -13, 13, 10.4]),
  'IT-10': held('IT-10', -76, [-13, -5, 16, 6]),
  'IT-11': ({painter}) => shirt(painter),
  'IT-12': ({painter}) => trousers(painter),
  'IT-13': ({painter}) => coat(painter),
  'IT-14': cap,
  'IT-15': ({painter}) => mask(painter),
  'IT-16': ({painter}) => gloves(painter),
  'IT-17': ({painter}) => boots(painter),
  'IT-18': helmet,
  'IT-19': ({painter}) => improvised(painter),
  'IT-20': ({painter}) => plated(painter),
  'IT-21': ({painter}) => belt(painter),
  'IT-22': ({painter}) => pouch(painter),
  'IT-23': ({painter}) => smallPack(painter),
  'IT-24': ({painter}) => fieldPack(painter),
  // Hammer and axe are the drawings of the work tools. The axe stands straight, because its footprint is narrow.
  'IT-25': held('hammer', -84),
  'IT-26': held('axe', -90),
  'IT-27': ({painter}) => wood(painter),
  'IT-28': held('IT-28', 0, [-4.9, -10.1, 15, 9.8]),
  'IT-29': ({painter}) => scraps(painter),
  'IT-30': ({painter}) => cloak(painter),
  'IT-31': held('IT-31', 0),
};

// The icon sheet of the item definitions (content/config/items.json), its width and height, and each item's icon
// key and sheet rectangle [x, y, width, height]. The footprint and the key come from the definition.
function iconSheet(definitions) {
  const painter = new Painter('g');
  const [spec] = BODIES;
  const kit = {painter, spec, J: joints(spec), items: heldArt(painter)};
  const layers = definitions.map(({id, footprint}) => {
    if (!DRAWINGS[id]) throw new Error('RIG_ICON_MISSING ' + id);
    const [width, height] = footprint.map((cells) => cells * CELL);
    return {name: id, box: {x1: 0, y1: 0, x2: width, y2: height}, svg: DRAWINGS[id]({...kit, width, height})};
  });
  const sheet = pack(layers, painter.defs, SHEET_WIDTH);
  const icons = definitions.map(({id, appearance}, index) => {
    const {x, y} = sheet.cells.get(id);
    return {id, key: appearance.canonicalIcon, rect: [x, y, layers[index].box.x2, layers[index].box.y2]};
  });
  return {svg: sheet.svg, width: sheet.width, height: sheet.height, icons};
}

module.exports = {CELL, iconSheet};
