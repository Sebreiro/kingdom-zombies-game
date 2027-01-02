'use strict';
// E uses the only target in reach. With two or more it opens a list, and a driver chooses the row of the target that it
// wants, by kind and ID and never by its place. The rows take no focus of the engine: a driver with a window clicks the
// row, one without a window presses Down until the row has the focus and then Enter.

const rowsPath = 'TargetSelector/Rows/';

/**
 * Finds a target in the open list. `targets` is campaign.Targets of a record. Returns the node of the row and how often
 * Down leads to it from the focused row, or null when no list is open, because E has done the work already. A target
 * that is not in the list and a row that cannot be used are errors.
 */
function targetRow(targets, kind, id) {
  if (targets?.Open !== true) return null;
  const {Rows: rows, Focus: focus} = targets;
  const index = rows.findIndex(row => row.Kind === kind && row.Id === id);
  if (index < 0) {
    throw new Error('TARGET_MISSING ' + kind + ' ' + id + ' among '
      + rows.map(row => row.Kind + ' ' + row.Id).join(', '));
  }
  if (!rows[index].Enabled) {
    throw new Error('TARGET_DISABLED ' + kind + ' ' + id + ': ' + rows[index].Text.replaceAll('\n', ' / '));
  }
  return {path: rowsPath + index, down: (index - focus + rows.length) % rows.length};
}

// TargetLayout of the game: the middle of the list on the left of the figure, its lower edge, the frame below the rows,
// and the height of a row with one or two lines.
const [listX, listBottom, listPadding, rowHeight] = [360, 596, 16, 44];

/**
 * Gets the middle of a row in the open list, for a driver without a window: its records name the rows but not their
 * places. It holds for a survivor in the middle of a view of 1280x720 and for at most five rows of up to two lines.
 */
function rowPoint({Rows: rows}, kind, id) {
  const index = rows.findIndex(row => row.Kind === kind && row.Id === id);
  if (index < 0 || rows.length > 5 || rows.some(row => row.Text.split('\n').length > 2)) {
    throw new Error('TARGET_PLACE ' + kind + ' ' + id + ' among ' + JSON.stringify(rows));
  }
  return {x: listX, y: listBottom - listPadding - rowHeight * (rows.length - index - 0.5)};
}

module.exports = {targetRow, rowPoint};
