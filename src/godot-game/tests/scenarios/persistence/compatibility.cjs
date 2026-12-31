'use strict';

// A guest with other game content sees the hosted run with the reason and never gets into it. A guest with the same
// content reads the same row as open and joins from the list. Before there is a host, the empty list and a wrong
// address say what to do.

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const network = require('../../../tools/lan-checks/network.cjs');
const {helpers: native} = require('../survivors-headless.cjs');
const session = require('../persistence-session.cjs');
const lan = require('../persistence-guests.cjs');
const {pieces: {judge, first, maybeEmpty}} = require('../campaign-prohibitions.cjs');

const id = 'persistence.headless.lan.compatibility';
// The slowest pass was 51.4 s, on a busy disk: this row copies the whole project first.
const allowanceMs = 80_000;
// The longest name of a run, in letters as wide as they are high.
const RunName = '\u751f'.repeat(40);
const ContentText = 'The host has different game content. Use the same game build as the host.';
const Changed = 'guest-5';
const Protocol = 11;
const IndexFile = 'content/pack-index.json';

/**
 * Null when a guest with other content was refused in the list and by address and got nothing of the run, else what
 * is wrong. `row` is the host in its list, `screen` the LAN screen with this row chosen, `end` the end of the join by
 * address, `after` the LAN screen then, `got` the number of its records with a snapshot, a survivor or a world,
 * `hosts` the numbers of players that the host had meanwhile, and `noted` what the host wrote about it.
 */
const refused = judge({row: {State: 'text', texts: ['text']}, screen: {Feedback: 'text', CanJoin: 'flag'},
  end: {Reason: 'text', HostProtocol: 'number', HostRelease: 'text'}, after: {Feedback: 'text', Focused: 'text'},
  frames: 'number', got: 'number', hosts: ['number'], noted: maybeEmpty('text')},
({row, screen, end, after, frames, got, hosts, noted}) => {
  if (row.State !== 'Content') return 'the list says ' + row.State;
  if (!row.texts.includes('Incompatible: other game content')) return 'the row reads ' + row.texts.join(' | ');
  if (screen.CanJoin) return 'Join session works';
  if (screen.Feedback !== ContentText) return 'the chosen row says ' + screen.Feedback;
  if (end.Reason !== 'Content' || end.HostProtocol !== Protocol) {
    return 'the join ended with ' + end.Reason + ' of version ' + end.HostProtocol;
  }
  if (after.Feedback !== ContentText) return 'after the join the player reads ' + after.Feedback;
  if (after.Focused !== 'Address') return 'after the join the focus is on ' + after.Focused;
  if (!(frames > 0)) return 'no record of the guest was read';
  if (got > 0) return got + ' records of the guest have a part of the run';
  const other = hosts.find(count => count !== 1);
  if (other !== undefined) return 'the host had ' + other + ' players';
  return noted.includes('admission-rejected:content') ? null : 'the host did not note the part that differs';
});

/** Null when the five facts of the row are right, it shows whole and can be joined, else what is wrong. */
const open = judge({row: {Name: 'text', Host: 'text', Address: 'text', Players: 'number', Limit: 'number',
  State: 'anyText', texts: ['text']}, screen: {CanJoin: 'flag', Whole: 'flag'}, name: 'text', host: 'text'},
({row, screen, name, host}) => {
  if (row.State) return 'the list says ' + row.State;
  if (row.Name !== name || row.Host !== host) return 'the row names ' + row.Name + ' of ' + row.Host;
  if (row.Players !== 1 || row.Limit !== 4) return 'the row counts ' + row.Players + ' of ' + row.Limit;
  const texts = [name, null, '1/4 players · In progress', 'Can join'];
  const wrong = first(texts, (text, index) => text === null || row.texts[index] === text ? null
    : 'line ' + (index + 1) + ' reads ' + row.texts[index]);
  if (wrong) return wrong;
  const place = 'Host: ' + host + ' · ' + row.Address;
  if (!row.texts[1].startsWith(place)) return 'line 2 reads ' + row.texts[1];
  if (!screen.Whole) return 'a text of the list is cut';
  return screen.CanJoin ? null : 'Join session is off';
});

// Changes the check sum of one picture list, which counts. A rule table does not, because the host sends its own. The
// bytes stay the same, so only the identity of the game differs.
function changeContent(project) {
  const file = path.join(project, IndexFile);
  const text = fs.readFileSync(file, 'utf8');
  const index = JSON.parse(text);
  const [entry] = index.files.filter(({path: name}) => name.endsWith('/content/animation/bow.json'));
  assert(entry && text.split(entry.sha256).length === 2, 'one counted file with a check sum of its own');
  const other = (entry.sha256[0] === '0' ? '1' : '0') + entry.sha256.slice(1);
  fs.writeFileSync(file, text.replace(entry.sha256, other));
}

// Without a host: the empty list, an empty address and wrong ones. No press starts a connection.
async function wrongAddresses(state, peer) {
  const screen = await session.seen(state, peer, row => lan.browserOf(row) && !row.discoveryRows.length
    && lan.browserOf(row).Discovery.startsWith('No LAN sessions found'), 'the empty list', 20_000);
  assert.equal(lan.browserOf(screen).Discovery,
    'No LAN sessions found\nRefresh to search again, or enter a host address.', 'the text of the empty list');
  const told = [];
  for (const [address, text] of [['', 'Enter a host address first.'], ['   ', 'Enter a host address first.'],
    ['somewhere', 'This is not a valid address. Example: 192.168.1.20'],
    ['127.0.0.1:99999', 'This is not a valid address. Example: 192.168.1.20']]) {
    await lan.askAddress(state, peer, address);
    const row = await session.seen(state, peer, entry => lan.browserOf(entry)?.Feedback === text
      && lan.browserOf(entry).Focused === 'Address', 'the text for the address "' + address + '"');
    assert.deepEqual([row.ready, row.playerId ?? null, row.persistence.Screen], [false, null, 'Browser'],
      'no connection starts');
    told.push({address, text});
  }
  return told;
}

const hasRun = row => Boolean(row.snapshot || row.survivors || row.ready || (row.installedRevision ?? -1) >= 0);

async function run(state) {
  const second = network.copyProject(state, 'other-content', changeContent);
  const {peer: changed, screen: firstScreen} = await lan.extra(state, Changed, second);
  const focus = firstScreen.discoveryRows.length ? null : lan.browserOf(firstScreen).Focused;
  if (focus !== null) assert.equal(focus, 'Address', 'the focus while the list is empty');
  const told = await wrongAddresses(state, changed);

  const host = await lan.host(state, RunName);
  const fromHost = native.framesAfter(host, session.newest(host));
  const row = await lan.listed(state, changed, entry => entry.State === 'Content', 'the host with other content');
  const screen = await lan.choose(state, changed);
  await native.inject(state, changed, {action: 'focus', control: 'Browser/JoinAddress'});
  await lan.askAddress(state, changed, '127.0.0.1:' + state.port);
  const end = await session.seen(state, changed, entry => entry.persistence.End.Reason
    && lan.browserOf(entry)?.Focused === 'Address', 'the answer to the join by address');
  await session.seen(state, host, entry => (entry.events ?? []).some(note => note.startsWith('admission-rejected:')),
    'the note about the refused guest');
  const read = native.framesAfter(changed, {frame: 0})();
  const hostRows = fromHost();
  const sample = {row, screen, end: end.persistence.End, after: lan.browserOf(end), frames: read.length,
    got: read.filter(hasRun).length, hosts: [...new Set(hostRows.map(entry => entry.snapshot.Participants.length))],
    noted: [...new Set(hostRows.flatMap(entry => entry.events ?? []))].filter(entry => /rejected/.test(entry))};
  assert.equal(refused(sample), null, 'the guest with other content');

  const guest = await native.launch(state, 'guest-1');
  await lan.openBrowser(state, guest);
  const same = await lan.listed(state, guest, () => true, 'the host with the same content');
  const chosen = await lan.choose(state, guest);
  assert.equal(open({row: same, screen: chosen, name: RunName, host: 'Host'}), null, 'the guest with the same content');
  await lan.activate(state, guest, 'Browser/Footer/JoinSession');
  const ready = await native.observe(state, guest, entry => entry.ready && entry.survivors.control,
    'joined from the list');
  await session.seen(state, host, entry => entry.snapshot.Participants.length === 2, 'the second player');

  const roots = [path.join(state.directory, 'host'), path.dirname(session.savesOf(state, 'host'))];
  const texts = [changed, guest].map(peer => lan.guestTexts(peer, roots));
  assert.deepEqual(texts.map(entry => entry.fault), [null, null], 'no guest reads a path of the host');
  await lan.dismiss(state, changed);
  return native.evidence(state, id, [host, changed, guest], {told, refused: sample, open: {row: same, screen: chosen},
    ready: ready.bindingId, textLines: texts.map(entry => entry.count)});
}

module.exports = {run, allowanceMs, refused, open, changeContent};
