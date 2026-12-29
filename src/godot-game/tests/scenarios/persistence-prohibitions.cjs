'use strict';

// The two rules of the saves that say what must never happen, each as one function that returns null or the first
// violation as text. N-01: a save holds no network address of a player. N-02: a guest never sees a path of the host.
// persistence-prohibitions.test.cjs proves that each one finds a broken subject and passes a good one.

const net = require('node:net');
const {pieces: {lacks, maybeEmpty, first}} = require('./campaign-prohibitions.cjs');

const fieldName = /address|endpoint|remote/i;
const fourNumbers = /(?<!\d)(?<!\d\.)\d{1,3}(?:\.\d{1,3}){3}(?!\d)(?!\.\d)/g;
const hostAndPort = /[\p{L}\p{N}][\p{L}\p{N}-]*(?:\.[\p{L}\p{N}-]+)+:\d{2,5}(?!\d)/u;

// A full stop or a colon of the sentence can follow an address, so a part is tried with and without its last sign.
function longAddress(text) {
  for (const part of text.match(/[0-9a-z:.%]+/gi) ?? []) {
    const found = [part, part.slice(0, -1)].find(entry => entry.split(':').length > 2 && net.isIPv6(entry));
    if (found) return found;
  }
  return null;
}

// The first network address in one text, or null. Loopback counts like any other one, because all test players use it.
function addressIn(text, known) {
  const short = (text.match(fourNumbers) ?? []).find(entry => entry.split('.').every(part => Number(part) <= 255));
  return short ?? longAddress(text) ?? /\blocalhost\b/i.exec(text)?.[0] ?? hostAndPort.exec(text)?.[0]
    ?? known.find(entry => text.toLowerCase().includes(entry.toLowerCase())) ?? null;
}

function addressBelow(value, place, known) {
  if (typeof value === 'string') {
    const found = addressIn(value, known);
    return found && (place || 'the save') + ' holds the address ' + found;
  }
  if (value === null || typeof value !== 'object') return null;
  return first(Object.entries(value), ([name, inner]) => {
    const at = place ? place + '.' + name : name;
    if (fieldName.test(name)) return at + ' is a field for an address';
    const found = addressIn(name, known);
    if (found) return (place || 'the save') + ' has a name with the address ' + found;
    return addressBelow(inner, at, known);
  });
}

/**
 * N-01: the first network address in an unpacked save, given as its JSON text. `known` are addresses of the players of
 * this run, for example the loopback address with the port of the host.
 */
function addresses(text, known = []) {
  const missing = lacks({save: text, known}, {save: 'text', known: maybeEmpty('text')});
  if (missing) return missing;
  let save;
  try { save = JSON.parse(text); }
  catch { return 'sample.save is no JSON'; }
  if (save === null || typeof save !== 'object') return 'sample.save is no record';
  if (!Object.keys(save).length) return 'sample.save is empty';
  return addressBelow(save, '', known);
}

const pathForms = [/user:\/\//i, /res:\/\//i, /[a-z]:[\\/]/i, /\\\\/, /\/home\//i];
const longestQuote = 80;

/** N-02: the first path of the host in a text that a guest sees. `roots` are the run and the profile folder of the host. */
function paths(text, roots) {
  const missing = lacks({text: typeof text === 'string' ? text.trim() : text, roots}, {text: 'text', roots: ['text']});
  if (missing) return missing;
  const quote = (at, length) => 'the text shows the path "'
    + text.slice(at, at + Math.min(longestQuote, Math.max(length, /^\S*/.exec(text.slice(at))[0].length))) + '"';
  const plain = entry => entry.toLowerCase().replaceAll('\\', '/');
  const folders = roots.map(root => plain(root).replace(/\/+$/, ''));
  if (folders.includes('')) return 'sample.roots has no folder';
  return first(folders, folder => {
    const at = plain(text).indexOf(folder);
    return at < 0 ? null : quote(at, folder.length);
  }) ?? first(pathForms, form => {
    const found = form.exec(text);
    return found && quote(found.index, found[0].length);
  });
}

const byName = {
  addresses: subject => addresses(subject.save === undefined ? undefined : JSON.stringify(subject.save), subject.known),
  paths: subject => paths(subject.text, subject.roots),
};

function judge(subject) {
  if (!Object.hasOwn(byName, subject?.rule)) throw new Error('PROHIBITION_RULE ' + subject?.rule);
  return byName[subject.rule](subject);
}

module.exports = {addresses, paths, judge, ruleNames: Object.keys(byName)};
