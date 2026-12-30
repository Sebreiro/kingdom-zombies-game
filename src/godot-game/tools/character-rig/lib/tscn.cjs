'use strict';

// A writer for Godot text scenes (format 3). Values are plain JavaScript values or tagged raw text, so the output
// is deterministic and reviewable. Godot loads the result as it loads a scene saved by the editor.

const number = (value) => {
  const rounded = Math.round(value * 10000) / 10000;
  return Object.is(rounded, -0) ? '0' : String(rounded);
};
const real = (value) => {
  const text = number(value);
  return /[.e]/.test(text) ? text : text + '.0';
};

const raw = (text) => ({raw: text});
const vector = (x, y) => raw('Vector2(' + number(x) + ', ' + number(y) + ')');
const transform = (x, y) => raw('Transform2D(1, 0, 0, 1, ' + number(x) + ', ' + number(y) + ')');
const nodePath = (path) => raw('NodePath("' + path + '")');
const stringName = (name) => raw('&"' + name + '"');
const subResource = (id) => raw('SubResource("' + id + '")');
const extResource = (id) => raw('ExtResource("' + id + '")');
const floats = (values) => raw('PackedFloat32Array(' + values.map(number).join(', ') + ')');

// The same arrays written short, for the long lists of a mesh: no spaces, a hundredth of a pixel for a place and a
// thousandth for a weight. A rig scene has to stay below the size that the content checks read.
const brief = (steps) => (value) => String(Math.round(value * steps) / steps + 0);
const places = (points) => raw('PackedVector2Array(' + points.flat().map(brief(100)).join(',') + ')');
const weights = (values) => raw('PackedFloat32Array(' + values.map(brief(1000)).join(',') + ')');
const corners = (values) => raw('PackedInt32Array(' + values.join(',') + ')');

function encode(value) {
  if (value !== null && typeof value === 'object' && 'raw' in value) return value.raw;
  if (typeof value === 'boolean') return value ? 'true' : 'false';
  if (typeof value === 'number') return Number.isInteger(value) ? String(value) : real(value);
  if (typeof value === 'string') return '"' + value.replaceAll('\\', '\\\\').replaceAll('"', '\\"') + '"';
  if (Array.isArray(value)) return '[' + value.map(encode).join(', ') + ']';
  if (value !== null && typeof value === 'object') {
    const entries = Object.entries(value);
    if (entries.length === 0) return '{}';
    return '{\n' + entries.map(([key, entry]) => (key.startsWith('&') ? key : '"' + key + '"') + ': '
      + encode(entry)).join(',\n') + '\n}';
  }
  throw new Error('RIG_SCENE_VALUE ' + String(value));
}

class Scene {
  constructor() {
    this.external = [];
    this.internal = [];
    this.nodes = [];
  }

  ext(type, path) {
    const id = String(this.external.length + 1);
    this.external.push('[ext_resource type="' + type + '" path="' + path + '" id="' + id + '"]');
    return extResource(id);
  }

  sub(type, id, properties) {
    this.internal.push('[sub_resource type="' + type + '" id="' + id + '"]\n' + lines(properties));
    return subResource(id);
  }

  node(name, type, parent, properties = {}) {
    const header = parent === null ? '[node name="' + name + '" type="' + type + '"]'
      : '[node name="' + name + '" type="' + type + '" parent="' + parent + '"]';
    this.nodes.push(header + '\n' + lines(properties));
  }

  toString() {
    const steps = this.external.length + this.internal.length + 1;
    const blocks = ['[gd_scene load_steps=' + steps + ' format=3]', this.external.join('\n'), ...this.internal,
      ...this.nodes];
    return blocks.filter((block) => block.length > 0).map((block) => block.trimEnd()).join('\n\n') + '\n';
  }
}

function lines(properties) {
  return Object.entries(properties).map(([key, value]) => key + ' = ' + encode(value) + '\n').join('');
}

module.exports = {
  Scene, corners, extResource, floats, nodePath, number, places, raw, real, stringName, subResource, transform, vector,
  weights,
};
