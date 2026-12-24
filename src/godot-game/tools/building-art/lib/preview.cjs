'use strict';

// The pages for looking at the pictures before the game shows them. They are not game files: they use text and they
// embed the old sheets by file path. Every sheet pixel is drawn as a square of four screen pixels on a grey-green
// ground, and every picture has its key as a caption. A page is at most 1500 by 1000 pixels; pictures that do not
// fit go to a further page with a number in its name.

const fs = require('node:fs');
const path = require('node:path');
const {encode} = require('./canvas.cjs');
const {PALETTE} = require('./pieces.cjs');

const PAGE = [1500, 1000];
const SCALE = 4;
const GROUND = '#6f7a5f';
const CAPTION = 16;
const SPACE = 8;
const UNIT = 16;

// The measured neighbours of the three sites in world units (row16-ground: the pack rectangles, world/map.json and
// the factors of CampArtScale): the main building with crates and chest, the berry bushes, the level 3 towers.
const NEIGHBOURS = [
  {name: 'main building', from: -4.61, to: 4.35, tall: 3.88},
  {name: 'bush', from: -11.17, to: -8.83, tall: 1.56},
  {name: 'bush', from: 8.83, to: 11.17, tall: 1.56},
  {name: 'tower 3', from: -16, to: -15, tall: 10},
  {name: 'tower 3', from: 15, to: 16, tall: 10},
];
const FREE = [[-8.83, -4.61], [4.35, 8.83], [11.17, 15]];

const open = (width, height) => '<svg xmlns="http://www.w3.org/2000/svg" width="' + width + '" height="' + height
  + '" viewBox="0 0 ' + width + ' ' + height + '" shape-rendering="crispEdges"><rect width="' + width + '" height="'
  + height + '" fill="' + GROUND + '"/>';
const label = (x, y, text) => '<text x="' + x + '" y="' + y + '" font-family="sans-serif" font-size="12" fill="#111">'
  + text + '</text>';
const drawn = (canvas, x, y, scale) => '<g transform="translate(' + x + ' ' + y + ') scale(' + scale + ')">'
  + encode(canvas, PALETTE).join('') + '</g>';

// A picture of a page: a caption and layers [canvas, across, down] in sheet pixels inside a box of width by height.
function picture(caption, width, height, layers) {
  return {caption, width, height, layers};
}

// Lays rows of pictures out from the left top corner. A row that is too wide goes on in the next line, and a page
// that is full is followed by a new one.
function flow(name, rows) {
  const pages = new Map();
  let body = [], x = SPACE, y = SPACE, tall = 0;
  const close = () => {
    const count = pages.size;
    pages.set(name + (count === 0 ? '' : '-' + (count + 1)) + '.svg', open(...PAGE) + body.join('') + '</svg>\n');
    body = [];
    y = SPACE;
  };
  const line = () => {
    x = SPACE;
    y += tall + CAPTION + SPACE;
    tall = 0;
  };
  for (const row of rows) {
    for (const item of row) {
      const [width, height] = [item.width * SCALE, item.height * SCALE];
      if (x + width + SPACE > PAGE[0]) line();
      if (y + height + CAPTION + SPACE > PAGE[1]) close();
      body.push(label(x, y + 11, item.caption));
      for (const [canvas, across, down] of item.layers) {
        body.push(drawn(canvas, x + across * SCALE, y + CAPTION + down * SCALE, SCALE));
      }
      x += width + SPACE;
      tall = Math.max(tall, height);
    }
    line();
  }
  if (body.length > 0) close();
  return pages;
}

function plain(part) {
  return picture(part.key, part.canvas.width, part.canvas.height, [[part.canvas, 0, 0]]);
}

// The pictures of one kind: its levels as rows, the six states as columns, then the marker.
function kindPage(kind, parts) {
  const rows = [];
  for (let level = 1; parts.has(kind + '-' + level); level++) {
    const id = kind + '-' + level;
    rows.push(['', '-damage-light', '-damage-heavy', '-destroyed', '-frame', '-frame-damaged']
      .map((state) => plain(parts.get(id + state))));
  }
  rows.push([plain(parts.get('site-' + kind))]);
  return flow(kind, rows);
}

// For each sawmill level the intact picture and the heavy damage picture with each working frame drawn over it by
// the anchors, as the game does.
function workingPage(parts, tiers) {
  const rows = [];
  for (const tier of tiers.filter((row) => row.working.length > 0)) {
    for (const state of ['intact', 'damage-heavy']) {
      const base = parts.get(tier.states[state]);
      rows.push(tier.working.map((key) => {
        const over = parts.get(key);
        return picture(base.key + ' + ' + key.slice(tier.id.length + 1), base.canvas.width, base.canvas.height,
          [[base.canvas, 0, 0], [over.canvas, base.anchor[0] - over.anchor[0], base.anchor[1] - over.anchor[1]]]);
      }));
    }
  }
  return flow('working', rows);
}

// The ground from -16 u to +16 u: the widest level of each building at its site x, the neighbours as plain boxes,
// the edges of the free ground as lines and a box of 2 u for a survivor.
function lineupPage(parts, tiers, game) {
  const scale = 2.75, left = 46, ground = 700, pixel = scale * UNIT;
  const at = (units) => Math.round(left + (units + 16) * pixel);
  const body = [open(...PAGE), '<rect x="0" y="' + ground + '" width="' + PAGE[0] + '" height="4" fill="#3d3428"/>'];
  for (const neighbour of NEIGHBOURS) {
    body.push('<rect x="' + at(neighbour.from) + '" y="' + (ground - neighbour.tall * pixel) + '" width="'
      + (neighbour.to - neighbour.from) * pixel + '" height="' + neighbour.tall * pixel
      + '" fill="#8f9a86" stroke="#333" stroke-width="1"/>', label(at(neighbour.from) + 3, ground + 20, neighbour.name));
  }
  for (const edge of FREE.flat()) {
    body.push('<rect x="' + at(edge) + '" y="' + (ground - 330) + '" width="2" height="350" fill="#c22" shape-rendering="crispEdges"/>',
      label(at(edge) - 12, ground - 336, String(edge)));
  }
  const sites = JSON.parse(fs.readFileSync(path.join(game, 'content/config/buildings.json'), 'utf8')).sites;
  for (const site of sites) {
    const widest = parts.get(tiers.filter((tier) => tier.kind === site.kind).at(-1).id);
    body.push(drawn(widest.canvas, at(site.x) - widest.anchor[0] * scale, ground - widest.anchor[1] * scale, scale),
      label(at(site.x) - 40, ground + 36, widest.key + ' at ' + site.x));
    const person = site.kind === 'barracks' ? site.x + 0.9 : site.x - 0.4;
    body.push('<rect x="' + at(person - 0.4) + '" y="' + (ground - 2 * pixel + 30) + '" width="' + 0.8 * pixel
      + '" height="' + 2 * pixel + '" fill="none" stroke="#fff" stroke-width="1" transform="translate(0 -30)"/>');
  }
  body.push(label(left, 30, 'ground from -16 u to +16 u; red lines: edges of the free ground; white boxes: a survivor'
    + ' of 2 u'), '</svg>\n');
  return new Map([['lineup.svg', body.join('')]]);
}

// The new pictures beside crops of the old sheets at the same world scale: the main building and the main frame have
// 16 sheet pixels per unit like the new sheet, the walls and towers 8.
function familyPage(parts, game) {
  const scale = 3, body = [open(...PAGE)];
  const address = (name) => 'file:///' + path.join(game, 'assets/buildings', name).replace(/\\/g, '/');
  const old = (name, [x, y, width, height], across, down, factor) => {
    body.push('<svg x="' + across + '" y="' + down + '" width="' + width * factor + '" height="' + height * factor
      + '" viewBox="' + [x, y, width, height].join(' ') + '"><image href="' + address(name)
      + '" width="1024" height="512" style="image-rendering:pixelated"/></svg>');
    return across + width * factor + SPACE;
  };
  let x = old('main-tiers.png', [487, 155, 160, 88], SPACE, SPACE, scale);
  x = old('main-tiers.png', [163, 245, 160, 88], x, SPACE, scale);
  x = old('defenses.png', [191, 1, 72, 64], x, SPACE, scale * 2);
  let y = 290;
  x = SPACE;
  for (const key of ['barracks-1', 'barracks-2', 'barracks-3', 'workshop-1', 'sawmill-1', 'sawmill-2', 'sawmill-3']) {
    const part = parts.get(key);
    body.push(drawn(part.canvas, x, y + (64 - part.canvas.height) * scale, scale), label(x, y + 64 * scale + 14, key));
    x += part.canvas.width * scale + SPACE;
  }
  y = 520;
  x = old('defenses.png', [687, 82, 160, 88], SPACE, y, scale);
  x = old('main-tiers.png', [811, 155, 160, 88], x, y, scale);
  x = old('defenses.png', [526, 1, 32, 43], x, y, scale * 2);
  x = SPACE;
  y = 800;
  for (const key of ['barracks-2-frame', 'barracks-2-damage-heavy', 'barracks-2-destroyed', 'sawmill-2-frame-damaged',
    'workshop-1-damage-heavy', 'workshop-1-destroyed', 'site-sawmill']) {
    const part = parts.get(key);
    body.push(drawn(part.canvas, x, y + (60 - part.canvas.height) * scale, scale), label(x, y + 60 * scale + 14, key));
    x += part.canvas.width * scale + SPACE;
  }
  body.push('</svg>\n');
  return new Map([['family.svg', body.join('')]]);
}

// Every preview page by file name.
function pages(built, game) {
  const parts = new Map(built.parts.map((part) => [part.key, part]));
  return new Map([
    ...built.markers.flatMap((marker) => [...kindPage(marker.kind, parts)]),
    ...workingPage(parts, built.tiers), ...lineupPage(parts, built.tiers, game), ...familyPage(parts, game),
  ]);
}

module.exports = {FREE, NEIGHBOURS, pages};
