'use strict';

// Every effect cue in the order of the bank.

const {random} = require('../math.cjs');
const {finish} = require('../synth.cjs');

const cues = ['steps', 'body', 'melee', 'bow', 'hands', 'undead', 'camp'].flatMap((name) => require('./' + name + '.cjs').cues);

// The finished variants of a cue. The name of a variant is its seed, so one sound never changes another.
const variants = (cue) => Array.from({length: cue.count}, (_, index) => {
  const id = cue.id + '.' + (index + 1);
  return {id, signal: finish(cue.make(random(id), index + 1), {loudness: cue.loudness, ...cue.finish})};
});

module.exports = {cues, variants};
