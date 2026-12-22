'use strict';

// Writes sounds as Godot binary resources (.res). The engine and the editor open them as ordinary AudioStreamWAV
// resources, an export carries them without an import step, and the QOA stream of each sound lies in one piece at a
// known place, so the game can also read and check exactly those bytes.

const NIL = 1;
const BOOL = 2;
const INTEGER = 3;
const OBJECT = 24;
const BYTES = 31;
const QOA = 3;
const ENGINE = [4, 7];
const FORMAT = 6;

const word = (value) => {
  const bytes = Buffer.alloc(4);
  bytes.writeUInt32LE(value);
  return bytes;
};
const long = (value) => {
  const bytes = Buffer.alloc(8);
  bytes.writeBigUInt64LE(BigInt(value));
  return bytes;
};
const text = (value) => Buffer.concat([word(value.length + 1), Buffer.from(value + '\0', 'latin1')]);
const integer = (value) => Buffer.concat([word(INTEGER), word(value)]);
const flag = (value) => Buffer.concat([word(BOOL), word(value ? 1 : 0)]);
const inner = (index) => Buffer.concat([word(OBJECT), word(2), word(index)]);

// A sound is {name, data, rate, channels, loop} with loop as [begin, end] or null. One sound becomes an AudioStreamWAV;
// a bank becomes a Resource whose metadata holds one AudioStreamWAV per name. Returns the file and where each stream is.
function write(sounds, bank) {
  const names = ['data', 'format', 'loop_mode', 'loop_begin', 'loop_end', 'mix_rate', 'stereo', 'script'];
  if (bank) for (const {name} of sounds) names.push('metadata/' + name);
  const objects = sounds.map(({name, data, rate, channels, loop}) => {
    const properties = [
      [0, Buffer.concat([word(BYTES), word(data.length), data, Buffer.alloc((4 - data.length % 4) % 4)])], [1, integer(QOA)],
      ...(loop ? [[2, integer(1)], [3, integer(loop[0])], [4, integer(loop[1])]] : []),
      [5, integer(rate)], [6, flag(channels === 2)], [7, word(NIL)],
    ];
    return {id: name, kind: 'AudioStreamWAV', properties};
  });
  if (bank) {
    const properties = sounds.map((_, index) => [names.length - sounds.length + index, inner(index)]);
    objects.push({id: 'bank', kind: 'Resource', properties: [[7, word(NIL)], ...properties]});
  }
  const head = [
    Buffer.from('RSRC', 'latin1'), word(0), word(0), word(ENGINE[0]), word(ENGINE[1]), word(FORMAT),
    text(objects.at(-1).kind), long(0), word(3), Buffer.alloc(8, 255), Buffer.alloc(44), word(names.length), ...names.map(text),
    word(0), word(objects.length),
  ];
  const paths = objects.map(({id}) => text('local://' + id));
  let at = [...head, ...paths].reduce((sum, part) => sum + part.length, 0) + 8 * objects.length;
  const table = [];
  const bodies = [];
  const offsets = new Map();
  objects.forEach(({id, kind, properties}, index) => {
    table.push(paths[index], long(at));
    const body = Buffer.concat([text(kind), word(properties.length), ...properties.flatMap(([key, value]) => [word(key), value])]);
    // The stream follows the kind, the property count, its key, its type and its length.
    if (index < sounds.length) offsets.set(id, at + text(kind).length + 16);
    bodies.push(body);
    at += body.length;
  });
  return {bytes: Buffer.concat([...head, ...table, ...bodies, Buffer.from('RSRC', 'latin1')]), offsets};
}

module.exports = {write};
