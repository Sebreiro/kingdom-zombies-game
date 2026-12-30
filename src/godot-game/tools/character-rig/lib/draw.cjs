'use strict';

// Drawing primitives of the character rig generator: number formatting, colour math, smooth outlines and a painter
// that collects gradient definitions next to the SVG fragments that use them. Everything is deterministic: the same
// input gives the same text, so `generate.cjs --check` can compare bytes.

const fmt = (value) => {
  const rounded = Math.round(value * 100) / 100;
  return Object.is(rounded, -0) ? '0' : String(rounded);
};

const clamp = (value, low, high) => Math.min(high, Math.max(low, value));
const lerp = (a, b, t) => a + (b - a) * t;
const smoothstep = (t) => { const x = clamp(t, 0, 1); return x * x * (3 - 2 * x); };

function parseHex(hex) {
  const value = Number.parseInt(hex.slice(1), 16);
  return [(value >> 16) & 255, (value >> 8) & 255, value & 255];
}

function toHex(rgb) {
  return '#' + rgb.map((channel) => clamp(Math.round(channel), 0, 255).toString(16).padStart(2, '0')).join('');
}

// Mixes a colour toward white (amount > 0) or black (amount < 0).
function shade(hex, amount) {
  const target = amount >= 0 ? 255 : 0;
  return toHex(parseHex(hex).map((channel) => lerp(channel, target, Math.abs(amount))));
}

function mix(hexA, hexB, t) {
  const a = parseHex(hexA);
  const b = parseHex(hexB);
  return toHex(a.map((channel, index) => lerp(channel, b[index], t)));
}

// A palette is the four tones every shaded shape uses.
function palette(base, options = {}) {
  return {
    base,
    light: shade(base, options.light ?? 0.22),
    dark: shade(base, -(options.dark ?? 0.3)),
    line: shade(base, -(options.line ?? 0.62)),
  };
}

// The far-side copy of a limb is the same art, darker.
function dim(tones, amount = 0.2) {
  return {
    base: shade(tones.base, -amount),
    light: shade(tones.light, -amount),
    dark: shade(tones.dark, -amount),
    line: shade(tones.line, -amount * 0.5),
  };
}

// Closed Catmull-Rom spline through the points as cubic Bezier segments. A point may carry a third element: a truthy
// value makes it a corner (no smoothing through it).
function smoothClosed(points, tension = 0.5) {
  const count = points.length;
  let d = 'M' + fmt(points[0][0]) + ' ' + fmt(points[0][1]);
  for (let index = 0; index < count; index++) {
    const p0 = points[(index - 1 + count) % count];
    const p1 = points[index];
    const p2 = points[(index + 1) % count];
    const p3 = points[(index + 2) % count];
    const t1 = p1[2] ? 0 : tension;
    const t2 = p2[2] ? 0 : tension;
    const c1 = [p1[0] + (p2[0] - p0[0]) * t1 / 3, p1[1] + (p2[1] - p0[1]) * t1 / 3];
    const c2 = [p2[0] - (p3[0] - p1[0]) * t2 / 3, p2[1] - (p3[1] - p1[1]) * t2 / 3];
    d += 'C' + [c1[0], c1[1], c2[0], c2[1], p2[0], p2[1]].map(fmt).join(' ');
  }
  return d + 'Z';
}

// Open Catmull-Rom spline through the points.
function smoothOpen(points, tension = 0.5) {
  const count = points.length;
  let d = 'M' + fmt(points[0][0]) + ' ' + fmt(points[0][1]);
  for (let index = 0; index < count - 1; index++) {
    const p0 = points[Math.max(0, index - 1)];
    const p1 = points[index];
    const p2 = points[index + 1];
    const p3 = points[Math.min(count - 1, index + 2)];
    const c1 = [p1[0] + (p2[0] - p0[0]) * tension / 3, p1[1] + (p2[1] - p0[1]) * tension / 3];
    const c2 = [p2[0] - (p3[0] - p1[0]) * tension / 3, p2[1] - (p3[1] - p1[1]) * tension / 3];
    d += 'C' + [c1[0], c1[1], c2[0], c2[1], p2[0], p2[1]].map(fmt).join(' ');
  }
  return d;
}

// Stations are [y, back, front] rows from top to bottom, where back is the x of the rear edge and front the x of
// the forward edge. The result walks down the front edge and up the back edge. capTop and capBottom add a centre
// point beyond the first and last row to round the ends.
function outline(stations, capTop = 0, capBottom = 0) {
  const last = stations.length - 1;
  const corner = (index) => ((index === 0 && !capTop) || (index === last && !capBottom) ? 1 : 0);
  const points = stations.map((row, index) => [row[2], row[0], corner(index)]);
  const top = stations[0];
  const bottom = stations[last];
  if (capBottom) points.push([(bottom[1] + bottom[2]) / 2, bottom[0] + capBottom]);
  for (let index = last; index >= 0; index--) points.push([stations[index][1], stations[index][0], corner(index)]);
  if (capTop) points.push([(top[1] + top[2]) / 2, top[0] - capTop]);
  return points;
}

function bounds(points) {
  const xs = points.map((point) => point[0]);
  const ys = points.map((point) => point[1]);
  return {x1: Math.min(...xs), y1: Math.min(...ys), x2: Math.max(...xs), y2: Math.max(...ys)};
}

function attributes(map) {
  return Object.entries(map).filter(([, value]) => value !== undefined && value !== null)
    .map(([key, value]) => ' ' + key + '="' + (typeof value === 'number' ? fmt(value) : value) + '"').join('');
}

// The box that drawn fragments keep to. The points that pull a curve count as well, so the box is never too small. The
// lines of a fragment may stand out of it by half their width.
function drawn(svg) {
  const points = [];
  for (const [, path] of svg.matchAll(/ d="([^"]*)"/g)) {
    const values = path.match(/-?[\d.]+/g).map(Number);
    for (let index = 0; index + 1 < values.length; index += 2) points.push([values[index], values[index + 1]]);
  }
  for (const [, x, y, r] of svg.matchAll(/<circle cx="([^"]*)" cy="([^"]*)" r="([^"]*)"/g)) {
    points.push([x - r, y - r], [Number(x) + Number(r), Number(y) + Number(r)]);
  }
  return bounds(points);
}

// Collects gradient definitions and hands out SVG fragments. One painter serves one sheet, so gradient ids are
// unique inside the file.
class Painter {
  constructor(prefix = 'g') {
    this.prefix = prefix;
    this.defs = [];
  }

  // A left-to-right gradient across [x1, x2]: dark at the back, light toward the front.
  gradient(tones, x1, x2, vertical = false) {
    const id = this.prefix + this.defs.length;
    const axis = vertical
      ? attributes({x1: 0, y1: x1, x2: 0, y2: x2})
      : attributes({x1, y1: 0, x2, y2: 0});
    this.defs.push('<linearGradient id="' + id + '" gradientUnits="userSpaceOnUse"' + axis + '>'
      + '<stop offset="0" stop-color="' + tones.dark + '"/><stop offset="0.42" stop-color="' + tones.base + '"/>'
      + '<stop offset="0.78" stop-color="' + tones.light + '"/><stop offset="1" stop-color="' + tones.base + '"/>'
      + '</linearGradient>');
    return 'url(#' + id + ')';
  }

  // A filled, outlined, shaded closed shape through the points.
  shape(points, tones, options = {}) {
    const box = bounds(points);
    const fill = options.flat ? tones.base
      : options.vertical ? this.gradient(tones, box.y1, box.y2, true) : this.gradient(tones, box.x1, box.x2);
    return '<path' + attributes({
      d: options.sharp ? polygon(points) : smoothClosed(points, options.tension ?? 0.5),
      fill,
      stroke: options.stroke === false ? undefined : tones.line,
      'stroke-width': options.stroke === false ? undefined : options.width ?? 0.9,
      'stroke-linejoin': 'round',
      opacity: options.opacity,
    }) + '/>';
  }

  // An unfilled stroke through the points (a fold, a seam, a crease).
  line(points, colour, options = {}) {
    return '<path' + attributes({
      d: options.sharp ? polyline(points) : smoothOpen(points, options.tension ?? 0.5),
      fill: 'none',
      stroke: colour,
      'stroke-width': options.width ?? 0.9,
      'stroke-linecap': 'round',
      'stroke-linejoin': 'round',
      opacity: options.opacity,
    }) + '/>';
  }

  // A flat filled shape without outline (a shadow, a highlight, a patch).
  patch(points, colour, options = {}) {
    return '<path' + attributes({
      d: options.sharp ? polygon(points) : smoothClosed(points, options.tension ?? 0.5),
      fill: colour,
      opacity: options.opacity,
    }) + '/>';
  }

  // A circle at a placed point. A placing function gives x, y and the sharp flag of a path point; only x and y
  // count here. (Spreading such a point into `circle` put the radius in the place of the fill, and nothing was drawn.)
  dot(point, r, fill, options = {}) {
    return this.circle(point[0], point[1], r, fill, options);
  }

  circle(cx, cy, r, fill, options = {}) {
    return '<circle' + attributes({
      cx, cy, r, fill, stroke: options.stroke, 'stroke-width': options.width, opacity: options.opacity,
    }) + '/>';
  }
}

function polygon(points) {
  return 'M' + points.map((point) => fmt(point[0]) + ' ' + fmt(point[1])).join('L') + 'Z';
}

function polyline(points) {
  return 'M' + points.map((point) => fmt(point[0]) + ' ' + fmt(point[1])).join('L');
}

module.exports = {
  Painter, attributes, bounds, clamp, dim, drawn, fmt, lerp, mix, outline, palette, polygon, polyline, shade,
  smoothClosed, smoothOpen, smoothstep,
};
