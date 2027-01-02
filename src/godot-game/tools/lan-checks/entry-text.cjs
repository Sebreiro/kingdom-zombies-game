'use strict';

// The sentences that tell a player which survivor it controls now, as a player reads them. Every driver compares with
// these, so a changed word fails in one place. Importing this file starts no process.

const sentences = {
  Returned: 'You are back as {name}.',
  Assigned: 'You now control {name}.',
  AssignedDead: 'You now control {name}. Your old survivor is dead.',
  AssignedTaken: 'You now control {name}. Another player has your old survivor.',
};

/** What a player reads who comes into a run in which no survivor is free. */
const watchText = 'No free survivor. You are spectating.';

/**
 * The shown name of a survivor: its number among the people of the camp. The short records of basic.headless have no
 * world. There the number at the end of the ID counts, which is the same one.
 */
function survivorName(row, survivor) {
  const world = row.survivors?.World;
  const number = world ? world.People.find(entry => entry.Id === survivor)?.Ordinal
    : Number(/^survivor-(\d+)$/.exec(survivor ?? '')?.[1]);
  return number > 0 ? 'Survivor ' + number : null;
}

/** The whole sentence for the survivor that a player controls in this record, or null when the record has no such one. */
function entryText(row, kind = 'Assigned') {
  const name = survivorName(row, row.survivors ? row.survivors.control : row.spectator?.survivor);
  if (!Object.hasOwn(sentences, kind)) throw new Error('ENTRY_KIND ' + kind);
  return name && sentences[kind].replace('{name}', name);
}

/** Whether a text is the sentence after a respawn, for any survivor. */
const isControlText = text => /^You now control Survivor [1-9]\d*\.$/.test(text ?? '');

module.exports = {survivorName, entryText, isControlText, watchText};
