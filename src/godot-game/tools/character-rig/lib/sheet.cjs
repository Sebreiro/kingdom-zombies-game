'use strict';

// Packs drawn layers into one SVG sheet. Every layer keeps its own rectangular cell, clipped, with a gap around it so
// neighbouring art never bleeds in when the texture is filtered.

const {fmt} = require('./draw.cjs');

const GAP = 4;

// layers: [{name, box: {x1, y1, x2, y2}, svg}] in rig space. Returns the sheet text and each layer's cell origin:
// the sheet position of the layer's box corner (x1, y1).
function pack(layers, defs, width = 512) {
  const order = layers.map((layer, index) => ({layer, index, w: layer.box.x2 - layer.box.x1,
    h: layer.box.y2 - layer.box.y1}));
  order.sort((a, b) => b.h - a.h || b.w - a.w || a.index - b.index);
  let x = GAP;
  let y = GAP;
  let shelf = 0;
  const cells = new Map();
  for (const entry of order) {
    if (entry.w + 2 * GAP > width) throw new Error('RIG_SHEET_WIDTH ' + entry.layer.name);
    if (x + entry.w + GAP > width) {
      x = GAP;
      y += shelf + GAP;
      shelf = 0;
    }
    cells.set(entry.layer.name, {x, y});
    x += entry.w + GAP;
    shelf = Math.max(shelf, entry.h);
  }
  const height = Math.ceil((y + shelf + GAP) / 4) * 4;
  let clips = '';
  let body = '';
  layers.forEach((layer, index) => {
    const cell = cells.get(layer.name);
    const box = layer.box;
    clips += '<clipPath id="c' + index + '"><rect x="' + fmt(box.x1) + '" y="' + fmt(box.y1) + '" width="'
      + fmt(box.x2 - box.x1) + '" height="' + fmt(box.y2 - box.y1) + '"/></clipPath>';
    body += '<g transform="translate(' + fmt(cell.x - box.x1) + ' ' + fmt(cell.y - box.y1) + ')">'
      + '<g clip-path="url(#c' + index + ')">' + layer.svg + '</g></g>\n';
  });
  const svg = '<svg xmlns="http://www.w3.org/2000/svg" width="' + width + '" height="' + height + '" viewBox="0 0 '
    + width + ' ' + height + '">\n<defs>' + defs.join('') + clips + '</defs>\n' + body + '</svg>\n';
  return {svg, cells, width, height};
}

module.exports = {pack};
