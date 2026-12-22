'use strict';

// Measurements of a finished sound: levels, loudness, spectrum and timing. The self-test, the previews and the
// documents use them.

const {biquad} = require('./filters.cjs');
const {TAU, cos, decibels, log10, sin} = require('./math.cjs');

function peak(channels) {
  let highest = 0;
  for (const channel of channels) for (const value of channel) highest = Math.max(highest, Math.abs(value));
  return highest;
}

// The highest value between the samples too, from four-times oversampling with a windowed sinc.
function truePeak(channels) {
  const taps = 12;
  const kernels = [1, 2, 3].map((phase) => {
    const kernel = new Float64Array(taps * 2);
    for (let tap = 0; tap < taps * 2; tap++) {
      const x = tap - taps + 1 - phase / 4;
      kernel[tap] = sin(TAU / 2 * x) / (TAU / 2 * x) * (0.5 + 0.5 * cos(TAU / 2 * x / (taps + 1)));
    }
    return kernel;
  });
  let highest = peak(channels);
  for (const channel of channels) {
    for (let index = taps; index < channel.length - taps; index++) {
      if (Math.abs(channel[index]) < highest * 0.5) continue;
      for (const kernel of kernels) {
        let sum = 0;
        for (let tap = 0; tap < taps * 2; tap++) sum += channel[index + tap - taps + 1] * kernel[tap];
        highest = Math.max(highest, Math.abs(sum));
      }
    }
  }
  return highest;
}

function rms(channels) {
  let sum = 0;
  for (const channel of channels) for (const value of channel) sum += value * value;
  return Math.sqrt(sum / (channels.length * channels[0].length));
}

// The K-weighted channels of ITU-R BS.1770: a shelf for the head and a high-pass.
function weighted(channels, rate) {
  return channels.map((channel) => {
    const copy = Float64Array.from(channel);
    biquad(copy, 'highshelf', 1682, 0.7072, rate, 4);
    return biquad(copy, 'high', 38.1, 0.5, rate);
  });
}

// The loudness of each window in LUFS.
function windows(channels, rate, seconds, step) {
  const filtered = weighted(channels, rate);
  const size = Math.max(1, Math.round(seconds * rate));
  const hop = Math.max(1, Math.round(step * rate));
  const length = filtered[0].length;
  const result = [];
  for (let start = 0; start === 0 || start + size <= length; start += hop) {
    let sum = 0;
    for (const channel of filtered) {
      for (let index = start; index < Math.min(length, start + size); index++) sum += channel[index] * channel[index];
    }
    result.push(sum / size);
  }
  return result;
}

const lufs = (power) => -0.691 + 10 * log10(Math.max(power, 1e-12));

// Integrated loudness with the absolute and the relative gate.
function integrated(channels, rate) {
  const powers = windows(channels, rate, 0.4, 0.1).filter((power) => lufs(power) > -70);
  if (powers.length === 0) return -70;
  const mean = (list) => list.reduce((sum, value) => sum + value, 0) / list.length;
  const gate = lufs(mean(powers)) - 10;
  return lufs(mean(powers.filter((power) => lufs(power) > gate)));
}

// The loudest tenth of a second: how loud a short effect feels.
const shortLoudness = (channels, rate) => lufs(Math.max(...windows(channels, rate, 0.1, 0.01)));

function transform(real, imaginary) {
  const size = real.length;
  for (let index = 1, reversed = 0; index < size; index++) {
    let bit = size >> 1;
    for (; reversed & bit; bit >>= 1) reversed ^= bit;
    reversed ^= bit;
    if (index < reversed) {
      [real[index], real[reversed]] = [real[reversed], real[index]];
      [imaginary[index], imaginary[reversed]] = [imaginary[reversed], imaginary[index]];
    }
  }
  for (let span = 2; span <= size; span *= 2) {
    const half = span / 2;
    const cosines = new Float64Array(half);
    const sines = new Float64Array(half);
    for (let index = 0; index < half; index++) {
      cosines[index] = cos(TAU * index / span);
      sines[index] = -sin(TAU * index / span);
    }
    for (let start = 0; start < size; start += span) {
      for (let index = 0; index < half; index++) {
        const a = start + index;
        const b = a + half;
        const re = real[b] * cosines[index] - imaginary[b] * sines[index];
        const im = real[b] * sines[index] + imaginary[b] * cosines[index];
        real[b] = real[a] - re;
        imaginary[b] = imaginary[a] - im;
        real[a] += re;
        imaginary[a] += im;
      }
    }
  }
}

// The power of each frequency bin of a windowed piece of the signal (bin width is rate / size).
function spectrum(signal, start, size) {
  const real = new Float64Array(size);
  const imaginary = new Float64Array(size);
  for (let index = 0; index < size; index++) {
    const value = signal[start + index];
    if (value !== undefined) real[index] = value * (0.5 - 0.5 * cos(TAU * (index + 0.5) / size));
  }
  transform(real, imaginary);
  const power = new Float64Array(size / 2);
  for (let index = 0; index < size / 2; index++) {
    power[index] = (real[index] * real[index] + imaginary[index] * imaginary[index]) / size;
  }
  return power;
}

// The mean spectrum of the whole sound.
function average(signal, size = 2048) {
  const total = new Float64Array(size / 2);
  for (let start = 0; start === 0 || start < signal.length - size / 2; start += size / 2) {
    const power = spectrum(signal, start, size);
    for (let index = 0; index < total.length; index++) total[index] += power[index];
  }
  return total;
}

// Where the spectrum balances, in hertz, and the share of energy above and below two limits.
function balance(signal, rate) {
  const power = average(signal);
  const width = rate / 2 / power.length;
  let sum = 0;
  let moment = 0;
  let low = 0;
  let high = 0;
  for (let index = 1; index < power.length; index++) {
    const frequency = (index + 0.5) * width;
    sum += power[index];
    moment += power[index] * frequency;
    if (frequency < 200) low += power[index];
    if (frequency > 6000) high += power[index];
  }
  return {centroid: moment / sum, low: low / sum, high: high / sum};
}

// Seconds from the first audible moment (one twentieth of the peak) to nine tenths of the peak.
function attack(signal, rate) {
  const top = peak([signal]);
  const start = signal.findIndex((value) => Math.abs(value) > top * 0.05);
  const full = signal.findIndex((value) => Math.abs(value) > top * 0.9);
  return (full - start) / rate;
}

function report(channels, rate) {
  const signal = channels[0];
  const {centroid, low, high} = balance(signal, rate);
  return {
    seconds: signal.length / rate, peakDb: decibels(peak(channels)), rmsDb: decibels(rms(channels)),
    loudness: shortLoudness(channels, rate), centroid, low, high, attackMs: 1000 * attack(signal, rate),
  };
}

module.exports = {
  attack, average, balance, integrated, peak, report, rms, shortLoudness, spectrum, truePeak, windows,
};
