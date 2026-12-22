'use strict';

// Pictures of a sound for checks by eye: the waveform above a logarithmic spectrogram, as PNG.

const zlib = require('node:zlib');
const {clamp, log, log10, exp} = require('./math.cjs');
const {spectrum} = require('./measure.cjs');

function chunk(kind, data) {
  const body = Buffer.concat([Buffer.from(kind, 'latin1'), data]);
  const result = Buffer.alloc(body.length + 8);
  result.writeUInt32BE(data.length, 0);
  body.copy(result, 4);
  result.writeUInt32BE(zlib.crc32(body), body.length + 4);
  return result;
}

function png(width, height, pixels) {
  const header = Buffer.alloc(13);
  header.writeUInt32BE(width, 0);
  header.writeUInt32BE(height, 4);
  header[8] = 8;
  header[9] = 2;
  const rows = Buffer.alloc((width * 3 + 1) * height);
  for (let y = 0; y < height; y++) pixels.copy(rows, y * (width * 3 + 1) + 1, y * width * 3, (y + 1) * width * 3);
  return Buffer.concat([
    Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', header),
    chunk('IDAT', zlib.deflateSync(rows, {level: 6})), chunk('IEND', Buffer.alloc(0)),
  ]);
}

// Dark blue through magenta and orange to white, for a level between 0 and 1.
function heat(level) {
  const stops = [[8, 8, 24], [50, 18, 96], [150, 34, 110], [232, 96, 60], [252, 190, 80], [255, 255, 235]];
  const position = clamp(level, 0, 1) * (stops.length - 1);
  const index = Math.min(stops.length - 2, Math.floor(position));
  const t = position - index;
  return stops[index].map((value, channel) => Math.round(value + (stops[index + 1][channel] - value) * t));
}

// Draws one panel per sound, side by side in rows. Each panel spans `seconds`; the spectrogram runs from 40 Hz to
// 16 kHz with grid lines at 100 Hz, 1 kHz and 10 kHz, and a tick every tenth of a second (or ten seconds for music).
function sheet(sounds, {columns = 4, width = 300, wave = 70, height = 170, seconds = null, range = 75, top: loudest = -5} = {}) {
  const rows = Math.ceil(sounds.length / columns);
  const gap = 6;
  const total = {width: columns * (width + gap), height: rows * (wave + height + gap * 2)};
  const pixels = Buffer.alloc(total.width * total.height * 3, 40);
  const put = (x, y, color) => {
    const at = (y * total.width + x) * 3;
    pixels[at] = color[0];
    pixels[at + 1] = color[1];
    pixels[at + 2] = color[2];
  };
  sounds.forEach(({signal, rate}, position) => {
    const left = (position % columns) * (width + gap);
    const top = Math.floor(position / columns) * (wave + height + gap * 2);
    const span = seconds ?? signal.length / rate;
    const perPixel = span * rate / width;
    for (let x = 0; x < width; x++) {
      let low = 0;
      let high = 0;
      for (let at = Math.floor(x * perPixel); at < (x + 1) * perPixel && at < signal.length; at++) {
        low = Math.min(low, signal[at]);
        high = Math.max(high, signal[at]);
      }
      for (let y = 0; y < wave; y++) {
        const value = 1 - 2 * y / (wave - 1);
        const inside = value <= high && value >= low;
        put(left + x, top + y, inside ? [120, 220, 160] : Math.abs(value) < 0.02 ? [60, 60, 70] : [18, 18, 26]);
      }
    }
    const size = clamp(perPixel * 4, 0, 1) && perPixel > 200 ? 4096 : 1024;
    const tick = span > 20 ? 10 : 0.1;
    for (let x = 0; x < width; x++) {
      const start = Math.floor((x + 0.5) * perPixel - size / 2);
      const power = start < signal.length ? spectrum(signal, start, size) : new Float64Array(size / 2);
      const onTick = Math.floor((x + 1) * span / width / tick) !== Math.floor(x * span / width / tick);
      for (let y = 0; y < height; y++) {
        const frequency = 40 * exp((1 - y / height) * log(400));
        const next = 40 * exp((1 - (y + 1) / height) * log(400));
        const from = Math.max(1, Math.floor(next * size / rate));
        const to = Math.max(from + 1, Math.ceil(frequency * size / rate));
        let highest = 0;
        for (let bin = from; bin < to && bin < power.length; bin++) highest = Math.max(highest, power[bin]);
        const level = 1 + (10 * log10(highest + 1e-14) - loudest) / range;
        const color = heat(level);
        const grid = [100, 1000, 10000].some((line) => line <= frequency && line > next);
        put(left + x, top + wave + gap + y, grid || (onTick && y > height - 6) ? color.map((v) => Math.min(255, v + 60)) : color);
      }
    }
  });
  return png(total.width, total.height, pixels);
}

module.exports = {png, sheet};
