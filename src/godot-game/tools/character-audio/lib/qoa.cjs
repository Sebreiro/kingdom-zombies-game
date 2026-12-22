'use strict';

// The QOA audio codec (qoaformat.org): 3.2 bits per sample, decoded by the engine's AudioStreamWAV. A stream is a
// header and frames of 5120 samples per channel; each frame holds its own predictor state.

const SLICE = 20;
const FRAME = 5120;
const QUANTIZE = [7, 7, 7, 5, 5, 3, 3, 1, 0, 0, 2, 2, 4, 4, 6, 6, 6];
const SCALES = [1, 7, 21, 45, 84, 138, 211, 304, 421, 562, 731, 928, 1157, 1419, 1715, 2048];
const RECIPROCALS = [65536, 9363, 3121, 1457, 781, 475, 311, 216, 156, 117, 90, 71, 57, 47, 39, 32];
const DEQUANTIZE = SCALES.map((scale) => [0.75, 2.5, 4.5, 7].flatMap((step) => {
  const value = Math.floor(scale * step + 0.5);
  return [value, -value];
}));

const limit = (value) => (value < -32768 ? -32768 : value > 32767 ? 32767 : value);

const frameBytes = (samples, channels) => 8 + 16 * channels + 8 * Math.ceil(samples / SLICE) * channels;

// The predictor of each channel before the first sample. A loop hands in the states that the end of its music leaves
// behind, so its first samples are predicted as well as all others.
const fresh = (count) => Array.from({length: count}, () => {
  return {history: new Int32Array(4), weights: Int32Array.of(0, 0, -8192, 16384), scale: 0};
});

// Encodes 16-bit channels (Int16Array each) of equal length into one QOA stream; `states` moves on with the sound.
function encode(channels, rate, states = fresh(channels.length)) {
  const count = channels.length;
  const samples = channels[0].length;
  if (samples === 0 || channels.some((channel) => channel.length !== samples)) throw new Error('QOA_CHANNELS');
  let size = 8;
  for (let start = 0; start < samples; start += FRAME) size += frameBytes(Math.min(FRAME, samples - start), count);
  const bytes = Buffer.alloc(size);
  bytes.write('qoaf', 0, 'latin1');
  bytes.writeUInt32BE(samples, 4);
  let at = 8;
  const history = new Int32Array(4);
  const weights = new Int32Array(4);
  const bestHistory = new Int32Array(4);
  const bestWeights = new Int32Array(4);
  const codes = new Uint8Array(SLICE);
  const bestCodes = new Uint8Array(SLICE);
  for (let start = 0; start < samples; start += FRAME) {
    const length = Math.min(FRAME, samples - start);
    bytes[at] = count;
    bytes.writeUIntBE(rate, at + 1, 3);
    bytes.writeUInt16BE(length, at + 4);
    bytes.writeUInt16BE(frameBytes(length, count), at + 6);
    at += 8;
    for (const state of states) {
      for (let index = 0; index < 4; index++) bytes.writeInt16BE(state.history[index], at + index * 2);
      for (let index = 0; index < 4; index++) bytes.writeInt16BE(state.weights[index], at + 8 + index * 2);
      at += 16;
    }
    for (let offset = 0; offset < length; offset += SLICE) {
      const part = Math.min(SLICE, length - offset);
      for (let channel = 0; channel < count; channel++) {
        const state = states[channel];
        const source = channels[channel];
        let bestRank = Infinity;
        let bestScale = 0;
        for (let attempt = 0; attempt < 16; attempt++) {
          const scale = (attempt + state.scale) & 15;
          const reciprocal = RECIPROCALS[scale];
          const table = DEQUANTIZE[scale];
          for (let index = 0; index < 4; index++) {
            history[index] = state.history[index];
            weights[index] = state.weights[index];
          }
          let rank = 0;
          for (let index = 0; index < part && rank < bestRank; index++) {
            const sample = source[start + offset + index];
            const predicted = (history[0] * weights[0] + history[1] * weights[1] + history[2] * weights[2]
              + history[3] * weights[3]) >> 13;
            const residual = sample - predicted;
            let scaled = Math.floor((residual * reciprocal + 32768) / 65536);
            scaled += (residual > 0) - (residual < 0) - (scaled > 0) + (scaled < 0);
            const code = QUANTIZE[(scaled < -8 ? -8 : scaled > 8 ? 8 : scaled) + 8];
            const restored = table[code];
            const decoded = limit(predicted + restored);
            const error = sample - decoded;
            let penalty = Math.floor((weights[0] * weights[0] + weights[1] * weights[1] + weights[2] * weights[2]
              + weights[3] * weights[3]) / 262144) - 0x8ff;
            if (penalty < 0) penalty = 0;
            rank += error * error + penalty * penalty;
            const delta = restored >> 4;
            for (let tap = 0; tap < 4; tap++) weights[tap] += history[tap] < 0 ? -delta : delta;
            history[0] = history[1];
            history[1] = history[2];
            history[2] = history[3];
            history[3] = decoded;
            codes[index] = code;
          }
          if (rank < bestRank) {
            bestRank = rank;
            bestScale = scale;
            bestHistory.set(history);
            bestWeights.set(weights);
            bestCodes.set(codes);
          }
        }
        state.scale = bestScale;
        state.history.set(bestHistory);
        state.weights.set(bestWeights);
        let high = bestScale;
        let low = 0;
        for (let index = 0; index < 9; index++) high = high * 8 + (index < part ? bestCodes[index] : 0);
        const middle = 9 < part ? bestCodes[9] : 0;
        high = high * 2 + (middle >> 2);
        low = middle & 3;
        for (let index = 10; index < SLICE; index++) low = low * 8 + (index < part ? bestCodes[index] : 0);
        bytes.writeUInt32BE(high, at);
        bytes.writeUInt32BE(low, at + 4);
        at += 8;
      }
    }
  }
  return bytes;
}

// Decodes a QOA stream into 16-bit channels, with every size checked.
function decode(bytes) {
  if (bytes.toString('latin1', 0, 4) !== 'qoaf') throw new Error('QOA_HEADER');
  const samples = bytes.readUInt32BE(4);
  const count = bytes[8];
  const rate = bytes.readUIntBE(9, 3);
  const channels = Array.from({length: count}, () => new Int16Array(samples));
  let at = 8;
  for (let start = 0; start < samples; start += FRAME) {
    const length = Math.min(FRAME, samples - start);
    if (bytes[at] !== count || bytes.readUIntBE(at + 1, 3) !== rate || bytes.readUInt16BE(at + 4) !== length
      || bytes.readUInt16BE(at + 6) !== frameBytes(length, count)) throw new Error('QOA_FRAME ' + start);
    at += 8;
    const states = [];
    for (let channel = 0; channel < count; channel++) {
      states.push({
        history: Array.from({length: 4}, (_, index) => bytes.readInt16BE(at + index * 2)),
        weights: Array.from({length: 4}, (_, index) => bytes.readInt16BE(at + 8 + index * 2)),
      });
      at += 16;
    }
    for (let offset = 0; offset < length; offset += SLICE) {
      for (let channel = 0; channel < count; channel++) {
        const {history, weights} = states[channel];
        const high = bytes.readUInt32BE(at);
        const low = bytes.readUInt32BE(at + 4);
        at += 8;
        const table = DEQUANTIZE[high >>> 28];
        for (let index = 0; index < SLICE; index++) {
          if (offset + index >= length) break;
          // Codes of three bits from the top; the tenth lies across the two halves.
          const code = index < 9 ? (high >>> (25 - 3 * index)) & 7
            : index === 9 ? ((high & 1) << 2) | (low >>> 30) : (low >>> (57 - 3 * index)) & 7;
          const predicted = (history[0] * weights[0] + history[1] * weights[1] + history[2] * weights[2]
            + history[3] * weights[3]) >> 13;
          const restored = table[code];
          const decoded = limit(predicted + restored);
          channels[channel][start + offset + index] = decoded;
          const delta = restored >> 4;
          for (let tap = 0; tap < 4; tap++) weights[tap] += history[tap] < 0 ? -delta : delta;
          history[0] = history[1];
          history[1] = history[2];
          history[2] = history[3];
          history[3] = decoded;
        }
      }
    }
  }
  if (at !== bytes.length) throw new Error('QOA_TRAILING');
  return {channels, rate};
}

module.exports = {decode, encode, fresh};
