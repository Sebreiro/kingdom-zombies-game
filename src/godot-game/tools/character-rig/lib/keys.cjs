'use strict';

// Curves of the clip generator. A timeline is a list of key poses; every channel runs through the keys that name it,
// and a later entry replaces an earlier one of the same time.
// The curves never overshoot a key: a channel eases to a stop where it turns around, passes a key at speed where it
// keeps going, and holds still between two equal keys.

// A curve through [x, value] points. A loop repeats after `period`.
function curve(points, period = 0) {
  const sorted = [...points].sort((a, b) => a[0] - b[0]);
  const count = sorted.length;
  if (count === 1) return () => sorted[0][1];
  const get = (index) => {
    if (!period) return sorted[index];
    const wrapped = ((index % count) + count) % count;
    return [sorted[wrapped][0] + Math.floor(index / count) * period, sorted[wrapped][1]];
  };
  // The slope at a key: zero where the channel turns around, else the harmonic mean of the slopes on both sides.
  const slope = (index) => {
    if (!period && (index === 0 || index === count - 1)) return 0;
    const [x0, y0] = get(index - 1);
    const [x1, y1] = get(index);
    const [x2, y2] = get(index + 1);
    const before = (y1 - y0) / (x1 - x0);
    const after = (y2 - y1) / (x2 - x1);
    if (before * after <= 0) return 0;
    const w1 = 2 * (x2 - x1) + (x1 - x0);
    const w2 = (x2 - x1) + 2 * (x1 - x0);
    return (w1 + w2) / (w1 / before + w2 / after);
  };
  return (x) => {
    const start = sorted[0][0];
    const t = period ? start + mod(x - start, period) : Math.min(sorted[count - 1][0], Math.max(start, x));
    let index = 0;
    while (index < count - (period ? 1 : 2) && sorted[index + 1][0] <= t) index++;
    const [x1, y1] = get(index);
    const [x2, y2] = get(index + 1);
    return hermite((t - x1) / (x2 - x1), y1, y2, slope(index) * (x2 - x1), slope(index + 1) * (x2 - x1));
  };
}

const mod = (x, period) => x - Math.floor(x / period) * period;

function hermite(u, a, b, m1, m2) {
  const u2 = u * u;
  const u3 = u2 * u;
  return (2 * u3 - 3 * u2 + 1) * a + (u3 - 2 * u2 + u) * m1 + (-2 * u3 + 3 * u2) * b + (u3 - u2) * m2;
}

// A curve through inner points with given values and slopes at both ends, for the swing of a leg between two contacts.
function bridge(from, slopeFrom, inner, to, slopeTo) {
  const points = [from, ...inner, to];
  const slopes = points.map((entry, index) => {
    if (index === 0) return slopeFrom;
    if (index === points.length - 1) return slopeTo;
    return (points[index + 1][1] - points[index - 1][1]) / (points[index + 1][0] - points[index - 1][0]);
  });
  return (x) => {
    let index = 0;
    while (index < points.length - 2 && points[index + 1][0] <= x) index++;
    const [x1, y1] = points[index];
    const [x2, y2] = points[index + 1];
    const span = x2 - x1;
    return hermite((x - x1) / span, y1, y2, slopes[index] * span, slopes[index + 1] * span);
  };
}

// Key poses [[time, {channel: value}], ...] -> (t) => pose. `lag` moves named channels later, which gives overlap.
function timeline(keys, {period = 0, lag = {}} = {}) {
  const channels = new Map();
  for (const [time, pose] of keys) {
    for (const [key, value] of Object.entries(pose)) {
      if (typeof value !== 'number') continue;
      if (!channels.has(key)) channels.set(key, new Map());
      channels.get(key).set(time, value);
    }
  }
  const curves = [...channels].map(([key, points]) => [key, curve([...points], period), lag[key] ?? 0]);
  return (t) => Object.fromEntries(curves.map(([key, at, late]) =>
    [key, at(period ? t - late : Math.max(0, t - late))]));
}

const clamp = (value, low = 0, high = 1) => Math.min(high, Math.max(low, value));
const ease = (value) => clamp(value) ** 2 * (3 - 2 * clamp(value));
const lerp = (a, b, t) => a + (b - a) * t;

module.exports = {bridge, clamp, curve, ease, lerp, mod, timeline};
