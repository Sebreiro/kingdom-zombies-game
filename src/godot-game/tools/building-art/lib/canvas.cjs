'use strict';

// A small pixel canvas for the building pictures, a number source with a fixed seed, and the encoder that turns a
// canvas into SVG path data made of whole-pixel rectangles. A pixel is one colour or empty: there is no half-clear
// pixel, no smooth edge and no curve.

// A number source (mulberry32) with a fixed seed: the same seed always gives the same pictures.
function numbers(seed) {
  let state = seed;
  const next = () => {
    state = (state + 0x6d2b79f5) | 0;
    let mixed = Math.imul(state ^ (state >>> 15), 1 | state);
    mixed = (mixed + Math.imul(mixed ^ (mixed >>> 7), 61 | mixed)) ^ mixed;
    return ((mixed ^ (mixed >>> 14)) >>> 0) / 4294967296;
  };
  return {
    next,
    // A whole number from low to high, both included.
    whole: (low, high) => low + Math.floor(next() * (high - low + 1)),
    pick: (list) => list[Math.floor(next() * list.length)],
    chance: (share) => next() < share,
  };
}

class Canvas {
  constructor(width, height) {
    this.width = width;
    this.height = height;
    this.cells = new Array(width * height).fill(null);
  }

  inside(x, y) {
    return x >= 0 && y >= 0 && x < this.width && y < this.height;
  }

  // The colour of a pixel, or null when it is empty or outside the canvas.
  get(x, y) {
    return this.inside(x, y) ? this.cells[y * this.width + x] : null;
  }

  // Sets one pixel. A null colour empties it. A pixel outside the canvas is ignored.
  set(x, y, colour) {
    if (this.inside(x, y)) this.cells[y * this.width + x] = colour;
    return this;
  }

  rect(x, y, width, height, colour) {
    for (let row = y; row < y + height; row++) {
      for (let column = x; column < x + width; column++) this.set(column, row, colour);
    }
    return this;
  }

  clear(x, y, width, height) {
    return this.rect(x, y, width, height, null);
  }

  // A line of pixels from one point to another (Bresenham), drawn with a square pen of the given size.
  line(fromX, fromY, toX, toY, colour, pen = 1) {
    const across = Math.abs(toX - fromX), down = Math.abs(toY - fromY);
    const stepX = fromX < toX ? 1 : -1, stepY = fromY < toY ? 1 : -1;
    let x = fromX, y = fromY, error = across - down;
    for (;;) {
      this.rect(x, y, pen, pen, colour);
      if (x === toX && y === toY) return this;
      const twice = 2 * error;
      if (twice > -down) { error -= down; x += stepX; }
      if (twice < across) { error += across; y += stepY; }
    }
  }

  // Fills every column from left to right (both included) between top(x) and bottom(x) (both included) with
  // paint(x, y, depth), where depth counts from 0 at the top of the column. This draws a stepped slope.
  columns(left, right, top, bottom, paint) {
    for (let x = left; x <= right; x++) {
      const first = top(x), last = bottom(x);
      for (let y = first; y <= last; y++) this.set(x, y, paint(x, y, y - first));
    }
    return this;
  }

  // Copies the filled pixels of another canvas with an offset. With `all`, empty pixels are copied too.
  copy(source, offsetX = 0, offsetY = 0, all = false) {
    for (let y = 0; y < source.height; y++) {
      for (let x = 0; x < source.width; x++) {
        const colour = source.cells[y * source.width + x];
        if (colour !== null || all) this.set(x + offsetX, y + offsetY, colour);
      }
    }
    return this;
  }

  crop(x, y, width, height) {
    const part = new Canvas(width, height);
    for (let row = 0; row < height; row++) {
      for (let column = 0; column < width; column++) part.set(column, row, this.get(x + column, y + row));
    }
    return part;
  }

  clone() {
    return this.crop(0, 0, this.width, this.height);
  }

  // Draws the outline: every filled pixel that touches an empty pixel, or the left, right or top edge of the canvas,
  // takes the outline colour. The bottom edge is the ground and counts as filled.
  rim(colour) {
    const edge = [];
    for (let y = 0; y < this.height; y++) {
      for (let x = 0; x < this.width; x++) {
        if (this.get(x, y) === null) continue;
        const open = this.get(x - 1, y) === null || this.get(x + 1, y) === null || this.get(x, y - 1) === null
          || (y + 1 < this.height && this.get(x, y + 1) === null);
        if (open) edge.push([x, y]);
      }
    }
    for (const [x, y] of edge) this.set(x, y, colour);
    return this;
  }

  filled() {
    return this.cells.filter((colour) => colour !== null).length;
  }

  equals(other) {
    return this.width === other.width && this.height === other.height
      && this.cells.every((colour, index) => colour === other.cells[index]);
  }
}

// The rectangles of one canvas by colour: equal neighbours in a row make a run, and equal runs under each other
// make one rectangle. Each entry is [x, y, width, height].
function rectangles(canvas) {
  const byColour = new Map();
  let open = new Map();
  for (let y = 0; y < canvas.height; y++) {
    const next = new Map();
    for (let x = 0; x < canvas.width;) {
      const colour = canvas.get(x, y);
      let end = x + 1;
      while (end < canvas.width && canvas.get(end, y) === colour) end++;
      if (colour !== null) {
        const key = colour + ' ' + x + ' ' + end, above = open.get(key);
        if (above) {
          above[3]++;
          next.set(key, above);
        } else {
          const made = [x, y, end - x, 1];
          if (!byColour.has(colour)) byColour.set(colour, []);
          byColour.get(colour).push(made);
          next.set(key, made);
        }
      }
      x = end;
    }
    open = next;
  }
  return byColour;
}

// The SVG path elements of one canvas, placed at an offset: one path per colour, in the order of the given colour
// list, made of the commands M, h, v and z and whole numbers only.
function encode(canvas, colours, offsetX = 0, offsetY = 0) {
  const byColour = rectangles(canvas);
  for (const colour of byColour.keys()) {
    if (!colours.includes(colour)) throw new Error('BUILDING_ART_COLOUR ' + colour + ' is not in the palette');
  }
  return colours.filter((colour) => byColour.has(colour)).map((colour) => '<path fill="' + colour + '" d="'
    + byColour.get(colour).map(([x, y, width, height]) =>
      'M' + (x + offsetX) + ' ' + (y + offsetY) + 'h' + width + 'v' + height + 'h-' + width + 'z').join('')
    + '"/>');
}

module.exports = {Canvas, encode, numbers, rectangles};
