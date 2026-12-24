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

// The edges of the free ground around the three sites in world units (the self-test holds the same numbers).
const FREE = [[-8.83, -4.61], [4.35, 8.83], [11.17, 15]];
// The world pixels that the game draws for one art pixel of an old sheet, and the factors of CampArtScale.cs.
const AUTHORED = 2, HALL = 0.5, PROP = 0.35, BUSH = 0.625;
const SHEETS = {
  main: ['assets/buildings/main-tiers.png', 1024, 512], defenses: ['assets/buildings/defenses.png', 1024, 512],
  world: ['assets/world/environment.png', 2048, 1024],
};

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
function flow(name, rows, scale = SCALE) {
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
      const [width, height] = [item.width * scale, item.height * scale];
      if (x + width + SPACE > PAGE[0]) line();
      if (y + height + CAPTION + SPACE > PAGE[1]) close();
      body.push(label(x, y + 11, item.caption));
      for (const [canvas, across, down] of item.layers) {
        body.push(drawn(canvas, x + across * scale, y + CAPTION + down * scale, scale));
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
// the anchors, as the game does. A sheet pixel is three screen pixels here, so the eight frames of a pass stand in
// one row.
function workingPage(parts, tiers) {
  const rows = [];
  for (const tier of tiers.filter((row) => row.working.length > 0)) {
    for (const state of ['intact', 'damage-heavy']) {
      const base = parts.get(tier.states[state]);
      rows.push(tier.working.map((key, index) => {
        const over = parts.get(key);
        return picture((index === 0 ? base.key + ' + ' : '') + key.slice(tier.id.length + 1), base.canvas.width, base.canvas.height,
          [[base.canvas, 0, 0], [over.canvas, base.anchor[0] - over.anchor[0], base.anchor[1] - over.anchor[1]]]);
      }));
    }
  }
  return flow('working', rows, 3);
}

// The real pictures that stand on the camp ground beside the three sites, read from their packs and from
// world/map.json without the engine: the main building of level 2 with its crates, fire and chest, the towers of
// level 3, and every authored node in front of the ground (plants with their first stock layer, rally poles, the
// dressing rocks). Each entry has its sheet, its rectangle, its left top corner in world pixels (the ground is y 0),
// its scale and its z. The game draws structures at z 0 and the authored nodes at their own z, so a plant is drawn
// over a building. The dressing rocks are in the map, but the game does not draw them today: they are shown pale.
function neighbours(game) {
  const read = (name) => JSON.parse(fs.readFileSync(path.join(game, name), 'utf8'));
  const main = read('content/packs/main-buildings.json'), defenses = read('content/packs/defenses.json');
  const world = read('content/packs/world.json'), map = read('content/world/map.json');
  const rect = (pack, key) => pack.parts.find((part) => part.key === key).atlasRect;
  const list = [];
  const tier = main.tiers.find((row) => row.tier === 2), source = tier.sourceComposition;
  const centre = rect(main, tier.states.intact)[2] / 2;
  for (const [key, left, factor] of [[source.facade, source.position[0], HALL], ['boxes', source.boxes[0], PROP],
    ['fire', source.fire[0], PROP], ['chest-closed', source.chest[0], PROP]]) {
    const box = rect(main, key), scale = AUTHORED * factor;
    list.push({sheet: 'main', box, x: left + box[2] / 2 - centre - box[2] * scale / 2, y: -box[3] * scale, scale, z: 0});
  }
  for (const tower of map.towers.filter((row) => Math.abs(row.x) < 30)) {
    const box = rect(defenses, 'tower-3');
    list.push({sheet: 'defenses', box, x: tower.x * UNIT - box[2], y: -box[3] * AUTHORED, scale: AUTHORED, z: 0});
  }
  const nodes = new Map(map.native.nodes.map((node) => [node.id, node]));
  for (const node of map.native.nodes) {
    if (node.z <= 0 || ['ground', 'tree-mark', 'contact-shadow'].includes(node.part) || /stock\.[1-9]/.test(node.id)) {
      continue;
    }
    const box = rect(world, node.part), berry = node.part.startsWith('berry-');
    const base = berry ? nodes.get(node.id.replace(/\.stock\.\d+$/, '.base')) : null;
    const middle = base ? (base.position[0] + rect(world, base.part)[2] / 2) * AUTHORED : 0;
    const factor = berry ? BUSH : 1;
    list.push({
      sheet: 'world', box, x: middle + (node.position[0] * AUTHORED - middle) * factor,
      y: node.position[1] * AUTHORED * factor, scale: AUTHORED * factor, z: node.z, pale: node.part === 'rocks',
    });
  }
  return list.filter((item) => item.x + item.box[2] * item.scale > -17 * UNIT && item.x < 17 * UNIT)
    .sort((one, other) => one.z - other.z);
}

// The camp line from -16 u to +16 u at a scale: the neighbours and one level of each building at its site x, in
// the draw order of the game. `left` is the screen x of -16 u and `ground` the screen y of the ground line.
function campLine(parts, tiers, game, scale, left, ground, widest) {
  const address = (name) => 'file:///' + path.join(game, name).replace(/\\/g, '/');
  const sites = JSON.parse(fs.readFileSync(path.join(game, 'content/config/buildings.json'), 'utf8')).sites;
  const at = (pixels) => left + (pixels + 16 * UNIT) * scale;
  const body = ['<svg x="' + left + '" y="0" width="' + 32 * UNIT * scale + '" height="' + PAGE[1] + '" viewBox="'
    + [left, 0, 32 * UNIT * scale, PAGE[1]].join(' ') + '">', '<rect x="' + left + '" y="' + ground + '" width="'
    + 32 * UNIT * scale + '" height="' + 3 * scale + '" fill="#3d3428"/>'];
  const old = (item) => {
    const [file, wide, tall] = SHEETS[item.sheet], [x, y, width, height] = item.box;
    body.push('<svg x="' + at(item.x) + '" y="' + (ground + item.y * scale) + '" width="' + width * item.scale * scale
      + '" height="' + height * item.scale * scale + '" viewBox="' + [x, y, width, height].join(' ') + '"'
      + (item.pale ? ' opacity="0.45"' : '') + '><image href="' + address(file) + '" width="' + wide + '" height="'
      + tall + '" style="image-rendering:pixelated"/></svg>');
  };
  const all = neighbours(game);
  all.filter((item) => item.z <= 0).forEach(old);
  for (const site of sites) {
    const levels = tiers.filter((tier) => tier.kind === site.kind);
    const part = parts.get((widest ? levels.at(-1) : levels[0]).id);
    body.push(drawn(part.canvas, at(site.x * UNIT - part.anchor[0]), ground - part.anchor[1] * scale, scale));
  }
  all.filter((item) => item.z > 0).forEach(old);
  return body.join('') + '</svg>';
}

// The ground from -16 u to +16 u with the real neighbours, the widest level of each building, the edges of the free
// ground as lines and a box of 2 u for a survivor.
function lineupPage(parts, tiers, game) {
  const scale = 2.5, left = 110, ground = 760, pixel = scale * UNIT;
  const at = (units) => Math.round(left + (units + 16) * pixel);
  const body = [open(...PAGE), campLine(parts, tiers, game, scale, left, ground, true)];
  for (const edge of FREE.flat()) {
    body.push('<rect x="' + at(edge) + '" y="' + (ground - 200) + '" width="1" height="220" fill="#c22"/>',
      label(at(edge) - 12, ground - 206, String(edge)));
  }
  const sites = JSON.parse(fs.readFileSync(path.join(game, 'content/config/buildings.json'), 'utf8')).sites;
  for (const site of sites) {
    const widest = parts.get(tiers.filter((tier) => tier.kind === site.kind).at(-1).id);
    body.push(label(at(site.x) - 40, ground + 36, widest.key + ' at ' + site.x));
    const person = site.kind === 'barracks' ? site.x + 0.9 : site.x - 0.4;
    body.push('<rect x="' + at(person - 0.4) + '" y="' + (ground - 2 * pixel) + '" width="' + 0.8 * pixel
      + '" height="' + 2 * pixel + '" fill="none" stroke="#fff" stroke-width="1"/>');
  }
  body.push(label(left, 20, 'ground from -16 u to +16 u with the real pictures of the neighbours in the draw order of'
    + ' the game; red lines: edges of the free ground; white boxes: a survivor of 2 u; the pale rocks are in the map'
    + ' but the game does not draw them'), '</svg>\n');
  return new Map([['lineup.svg', body.join('')]]);
}

// The pictures at the size of the game, where one sheet pixel is one screen pixel: the camp line with level 1 and
// with the highest level of each building, every level beside its states, and the working frames of each sawmill.
// The same camp line follows at twice the size.
function gamePage(parts, tiers, game) {
  const body = [open(...PAGE), label(8, 14, 'game size: one sheet pixel is one screen pixel'),
    campLine(parts, tiers, game, 1, 8, 240, false), campLine(parts, tiers, game, 1, 540, 240, true)];
  let x = 8, y = 330;
  // Puts layers [canvas, across, down] of one picture at the pen and moves the pen; a full line goes on below.
  const put = (width, layers) => {
    if (x + width > PAGE[0] - 8) {
      x = 8;
      y += 70;
    }
    for (const [canvas, across, down] of layers) body.push(drawn(canvas, x + across, y - down, 1));
    x += width + 4;
  };
  for (const tier of tiers) {
    for (const key of [tier.id, tier.states['damage-light'], tier.states['damage-heavy'], tier.states.destroyed,
      tier.frame]) {
      const part = parts.get(key);
      put(part.canvas.width, [[part.canvas, 0, part.canvas.height]]);
    }
  }
  for (const marker of ['site-barracks', 'site-sawmill', 'site-workshop']) {
    const part = parts.get(marker);
    put(part.canvas.width, [[part.canvas, 0, part.canvas.height]]);
  }
  for (const tier of tiers.filter((row) => row.working.length > 0)) {
    const base = parts.get(tier.id);
    x = 8;
    y += 70;
    for (const key of tier.working) {
      const over = parts.get(key);
      put(base.canvas.width, [[base.canvas, 0, base.canvas.height],
        [over.canvas, base.anchor[0] - over.anchor[0], over.anchor[1]]]);
    }
  }
  body.push(campLine(parts, tiers, game, 2, 470, 990, true), '</svg>\n');
  return new Map([['gamesize.svg', body.join('')]]);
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
  for (const key of ['barracks-2-frame', 'barracks-1-damage-light', 'barracks-3-damage-heavy', 'barracks-2-destroyed',
    'sawmill-1-damage-light', 'sawmill-2-destroyed', 'workshop-1-damage-light', 'workshop-1-destroyed', 'site-barracks']) {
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
    ...gamePage(parts, built.tiers, game),
  ]);
}

module.exports = {FREE, neighbours, pages};
