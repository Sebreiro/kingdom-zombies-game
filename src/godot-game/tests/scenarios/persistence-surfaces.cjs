'use strict';

// The walk over every surface of section 13.1 of the specification, in one process and in one order. Both rows of the
// walk use this table, so the two sizes cannot differ. A view is one picture: its layers are whole, its texts are the
// ones of the catalog that the game reads, and its buttons can be reached.

const dgram = require('node:dgram');
const run = require('./survivors-rendered.cjs');
const {helpers: base} = require('./campaign-headless.cjs');
const {helpers: solo} = require('./camp-solo.cjs');
const {helpers: fights} = require('./campaign-solo.cjs');
const {helpers: lan} = require('./campaign-lan.cjs');
const campaign = require('./campaign-window.cjs');
const exits = require('./persistence/exit.cjs');
const session = require('./persistence-session.cjs');
const window = require('./persistence-window.cjs');
const steps = require('./persistence-steps.cjs');

const {key} = run;
const {reading} = base;
const {paths, screenPicture, visible, found, extent, says} = window;
const {after} = campaign;
const {Delete, press, screenOf, page, row, keyTo, escape, tabTo, write, controlRows, setupOf, inMenu, saveByMenu, saved,
  loadOf, asks, openLoad, prepareSaves, selectByMouse} = steps;

const back = label => (state, peer) => escape(state, peer, label);
const menuPage = (from, name) => async (state, peer) => {
  const {reach, to, Enter} = campaign.menuKeys(state, peer);
  await to(from, name);
  await reach(Enter, now => now.Page === name, 'the page ' + name);
};
const setupOpen = (record, locked) => screenOf(record) === 'Setup' && setupOf(record).Locked === locked;

/** A place of this computer that never answers a player who joins. */
async function silentPlace(address = '127.0.0.1') {
  const socket = dgram.createSocket('udp4');
  const faults = [];
  await new Promise(resolve => {
    socket.on('error', error => {
      faults.push(error);
      resolve();
    });
    socket.bind(0, address, resolve);
  });
  const close = async () => {
    await new Promise(resolve => socket.close(resolve));
    if (faults.length) throw new Error('SILENT_PLACE ' + faults[0].message, {cause: faults[0]});
  };
  if (faults.length) await close();
  const {port} = socket.address();
  return {port, address: '127.0.0.1:' + port, socket, close};
}

/** A run with all that the views need. The others wait beside the main building, out of the way of the arrows. */
async function enterRun(state, peer) {
  await campaign.enter(state, peer, 'camp-last-portal');
  await base.gather(state, peer);
}

const views = [
  {surface: 'Main menu', name: 'menu', layer: 'Menu', open: async () => {}, buttons: ['Start', 'Host', 'Load', 'Join',
    'Settings', 'Quit', 'Profiles', 'Name', 'NewProfile'], texts: [
      'menu.main.title', 'menu.main.profile', 'menu.main.name', 'menu.main.new-solo', 'menu.main.new-hosted',
      'menu.main.load', 'menu.main.join', 'menu.main.settings', 'menu.main.quit', 'menu.main.new-profile'
    ]},
  {surface: 'Main menu', name: 'settings', layer: paths.runMenu, async open(state, peer) {
    await press(state, peer, paths.menuSettings);
    await after(peer, page('Settings'), 'the settings', 0);
  }, buttons: ['Sound', 'Picture', 'Controls', 'Back'], texts: [
      'menu.settings.title', 'menu.settings.note', 'menu.run.sound', 'menu.run.picture', 'menu.run.controls',
      'menu.back', 'menu.keys.back'
    ]},
  {surface: 'Main menu', name: 'sound', layer: paths.runMenu, open: menuPage('Settings', 'Sound'),
    buttons: ['Mute', 'Reset', 'Back'], texts: [
      'menu.sound.title', 'menu.sound.note', 'menu.sound.master', 'menu.sound.effects', 'menu.sound.ambience',
      'menu.sound.music', 'menu.sound.mute-off', 'menu.reset', 'menu.back', 'menu.keys.sound'
    ], close: back('leaves the page Sound')},
  {surface: 'Main menu', name: 'picture', layer: paths.runMenu, open: menuPage('Settings', 'Picture'),
    buttons: ['Blood', 'Shock', 'Back'], texts: [
      'menu.picture.title', 'menu.picture.note', 'menu.picture.blood-on', 'menu.picture.shock-on', 'menu.back',
      'menu.keys.picture'
    ], close: back('leaves the page Picture')},
  {surface: 'Main menu', name: 'controls', layer: paths.runMenu, open: menuPage('Settings', 'Controls'), buttons: [],
    texts: [
      'menu.controls.title', 'controls.idle', 'menu.reset', 'menu.keys.controls'
    ], look: controlRows, async close(state, peer) {
      await escape(state, peer, 'leaves the page Controls');
      await escape(state, peer, 'leaves the settings');
    }},
  {surface: 'Save/load', name: 'load-empty', layer: paths.load, open: openLoad, buttons: ['Back'], texts: [
      'load.title', 'load.runs', 'load.empty', 'load.empty-note', 'load.solo', 'load.hosted', 'load.delete-save',
      'load.delete-run', 'load.back'
    ],
    close: back('leaves the empty Load screen')},
  {surface: 'LAN list', name: 'lan-empty', layer: 'Browser', async open(state, peer) {
    await press(state, peer, paths.menuJoin);
    await after(peer, record => screenOf(record) === 'Browser', 'the LAN list', 0);
  }, buttons: ['Refresh', 'Address', 'JoinAddress', 'Back'], texts: [
      'lan.title', 'lan.available', 'lan.none', 'lan.address.label', 'lan.join-address', 'lan.join', 'lan.refresh',
      'menu.profile.playing', 'menu.back'
    ]},
  {surface: 'LAN list', name: 'joining', layer: 'Joining', async open(state, peer, walk) {
    walk.place = await silentPlace();
    await press(state, peer, paths.address);
    await write(state, peer, walk.place.address);
    await press(state, peer, paths.joinAddress);
    await after(peer, record => screenOf(record) === 'Joining', 'the loading screen', 0);
  }, buttons: ['Cancel'], texts: [
      'join.title', 'join.connecting', 'join.wait', 'join.cancel'
    ], async close(state, peer, walk) {
    await press(state, peer, paths.joinCancel);
    await after(peer, record => screenOf(record) === 'Browser', 'Cancel goes back to the list', 0);
    await walk.place.close();
    delete walk.place;
    await escape(state, peer, 'leaves the LAN list');
  }},
  {surface: 'Run settings and hosting', name: 'setup-solo', layer: paths.setup, async open(state, peer) {
    await press(state, peer, paths.menuStart);
    await after(peer, record => setupOpen(record, false), 'the settings of a solo run', 0);
  }, buttons: ['Name', 'Start', 'Back'], texts: [
      'run-settings.title.new-solo', 'run-settings.name', 'run-settings.group.start', 'run-settings.start-night',
      'run-settings.group.day', 'run-settings.day-length', 'run-settings.unit.minutes', 'run-settings.range',
      'run-settings.help.title', 'run-settings.help.name', 'run-settings.start', 'run-settings.reset',
      'run-settings.back'
    ], close: back('leaves the settings of a solo run')},
  {surface: 'Run settings and hosting', name: 'setup-wrong', layer: paths.setup, async open(state, peer) {
    await press(state, peer, paths.menuHost);
    await after(peer, record => setupOpen(record, false), 'the settings of a hosted run', 0);
    await tabTo(state, peer, paths.setupRows + 'NightLength/Field');
    await write(state, peer, '');
    await after(peer, record => setupOf(record).CanStart === false, 'an empty field locks Start', 0);
  }, buttons: ['Name', 'Reset', 'Back'], texts: [
      'run-settings.title.new-hosted', 'run-settings.hosted', 'config.error.input-title', 'config.error.file',
      'config.error.field', 'run-settings.night-length', 'run-settings.start'
    ], async close(state, peer) {
    await tabTo(state, peer, paths.setupReset);
    await escape(state, peer, 'leaves the settings of a hosted run');
  }},

  // A run starts at a rally point. With the long texts its prompt needs the place of the hint.
  {surface: 'HUD', name: 'play', layer: ['RunHud', campaign.paths.hint], running: true, async open(state, peer, walk) {
    await enterRun(state, peer, walk);
    await campaign.walk(state, peer, -3000, 'away from the rally point');
  }, buttons: [], texts: [
      'camp.clock.day', 'hud.health.value', 'hud.stamina.value', 'hud.rest.resting', 'hud.money', 'hud.weight',
      'hud.speed', 'hud.slot.left-hand', 'hud.slot.right-hand', 'hud.slot.none', 'controls.open-inventory'
    ]},
  {surface: 'Target selector', name: 'targets', layer: paths.targets, running: true, async open(state, peer) {
    await campaign.walk(state, peer, -6700, 'the barracks');
    await after(peer, record => record.campaign.Targets.Count >= 2, 'two targets in reach', 0);
    await run.openTargets(state, peer);
  }, rule: (record, draw) => window.selectorRows(draw), buttons: [], texts: [
      'target.title', 'camp.structure.barracks'
    ], close: back('closes the targets')},
  {surface: 'Main-building people menu', name: 'people', layer: 'CampWindow', running: true,
    open: (state, peer) => campaign.campTab(state, peer, 'People'), buttons: ['CloseCamp'], texts: [
      'camp.tab.people', 'camp.people.recruit', 'camp.people.population', 'camp.people.money',
      'camp.people.unemployed-note', 'camp.close'
    ]},
  {surface: 'Food-sale menu', name: 'food', layer: 'CampWindow', running: true,
    open: (state, peer) => solo.selectTab(state, peer, 'Food'), buttons: ['CloseCamp'], texts: [
      'camp.tab.food', 'camp.food.heading', 'camp.food.stash-money', 'camp.food.sell-heading', 'camp.food.in-stash',
      'camp.food.unit-price', 'camp.food.proceeds', 'camp.food.after', 'camp.food.note'
    ]},
  {surface: 'Shared stash', name: 'stash', layer: 'InventoryWorkspace', running: true,
    open: (state, peer) => solo.selectTab(state, peer, 'Stash'), buttons: ['CloseCamp'], texts: [
      'inventory.nearby.shared', 'inventory.carried.count', 'inventory.equipment.title', 'inventory.quick.title',
      'camp.close'
    ],
    close: back('leaves the camp window')},
  {surface: 'Inventory', name: 'inventory', layer: 'InventoryWorkspace', running: true, open: campaign.openInventory,
    buttons: ['CloseInventory'], texts: [
      'inventory.title', 'inventory.carried.count', 'inventory.equipment.title', 'inventory.quick.title',
      'inventory.slot.name.cloak', 'inventory.close'
    ], close: back('leaves the inventory')},
  {surface: 'Construction site / structure', name: 'site-built', layer: 'SitePanel', running: true,
    async open(state, peer) {
      await campaign.walk(state, peer, -6700, 'the barracks');
      await solo.openSite(state, peer, 'left.barracks.1');
    }, buttons: [], texts: [
      'camp.barracks.about', 'camp.barracks.gives', 'camp.orders.heading', 'camp.order.build', 'camp.site.close'
    ], close: back('leaves the panel of the barracks')},
  {surface: 'Construction site / structure', name: 'site-empty', layer: 'SitePanel', running: true,
    async open(state, peer) {
      await campaign.walk(state, peer, -21_000, 'the empty site of a tower');
      await solo.openSite(state, peer, 'left.tower.1');
    }, buttons: [], texts: [
      'camp.work.heading', 'camp.work.none', 'camp.orders.heading', 'camp.order.build', 'camp.site.close'
    ], close: back('leaves the panel of the tower')},
  {surface: 'Spectator', name: 'spectator', layer: 'SpectatorCard', running: true, async open(state, peer) {
    // The arrows are for the main building at the end of the walk, so the own survivor dies by the club.
    await lan.dieByClub(state, peer);
  }, buttons: ['Respawn'], texts: [
      'spectator.title', 'spectator.respawn', 'spectator.previous', 'spectator.next', 'spectator.none'
    ], async close(state, peer) {
    await run.choose(state, peer, run.named('Respawn'));
    await after(peer, record => !record.spectator?.Visible && !!record.hud, 'the next survivor', 0);
  }},
  {surface: 'Nearby NPC / corpse / loot pile', name: 'corpse', layer: 'InventoryWorkspace', running: true,
    async open(state, peer) {
      const {X} = row(peer).survivors.World.Corpses.find(entry => !entry.Id.startsWith('fixture.'));
      await campaign.walk(state, peer, X, 'the own corpse');
      await run.useTarget(state, peer, 'Nearby', 'nearby');
      await after(peer, record => record.inventoryOpen && record.nearby?.kind === 'Corpse', 'the corpse is open', 0);
    }, buttons: ['CloseInventory'], texts: [
      'inventory.nearby.title', 'inventory.carried.count', 'inventory.equipment.title', 'inventory.close'
    ], close: back('leaves the corpse')},
  {surface: 'Rally point', name: 'rally', layer: campaign.paths.rally, running: true, async open(state, peer) {
    await campaign.walk(state, peer, base.rallyOf(reading(peer).world, 'right.rally').X, 'the right rally');
  }, buttons: [], texts: [
      'campaign.rally.name', 'campaign.rally.next-none', 'campaign.rally.counts', 'campaign.rally.squad',
      'campaign.rally.send-blocked', 'campaign.rally.blocked.target'
    ]},
  {surface: 'Minimap', name: 'strip', layer: campaign.paths.strip, running: true, open: async () => {}, buttons: [],
    texts: []},
  {surface: 'Minimap', name: 'map', layer: campaign.paths.map, running: true, open: fights.openMap,
    buttons: ['Close'], texts: [
      'campaign.map.title', 'campaign.map.close', 'campaign.map.you', 'campaign.map.legend.you',
      'campaign.map.legend.camp', 'campaign.map.legend.portal', 'campaign.map.legend.unexplored'
    ]},
  {surface: 'Minimap', name: 'map-note', layer: campaign.paths.map, running: true, async open(state, peer) {
    await run.click(state, peer, {x: 1252, y: 616});
  }, buttons: ['Close'], texts: [
      'campaign.map.title', 'campaign.map.note', 'campaign.map.close'
    ], close: back('leaves the map')},
  {surface: 'In-run menu', name: 'run-menu', layer: paths.runMenu, running: true, async open(state, peer) {
    await keyTo(state, peer, key.escape, page('Main'), 'Escape opens the in-run menu');
  }, buttons: ['Resume', 'Save', 'Sound', 'Picture'], texts: [
      'menu.run.title', 'menu.run.note', 'menu.run.resume', 'save.action', 'menu.run.sound', 'menu.run.picture',
      'menu.keys.main'
    ]},
  // The long texts make the buttons two lines high, so the list scrolls. The focus brings the lower buttons into view.
  {surface: 'In-run menu', name: 'run-menu-end', layer: paths.runMenu, running: true, async open(state, peer) {
    await campaign.menuKeys(state, peer).to('Main', 'Quit');
    await campaign.settled(peer, 3, 'the menu scrolls');
  }, buttons: ['Controls', 'Leave', 'Quit'], texts: [
      'menu.run.title', 'menu.run.note', 'menu.run.controls', 'menu.run.leave', 'menu.run.quit', 'menu.keys.main'
    ]},
  {surface: 'HUD', name: 'save-notice', layer: paths.notices, running: true, async open(state, peer) {
    await saved(peer, await saveByMenu(state, peer));
    await escape(state, peer, 'closes the in-run menu');
  }, rule: record => record.persistence.Notices.length > 0, buttons: [], texts: [
      'save.done'
    ]},
  {surface: 'In-run menu', name: 'leave', layer: paths.runMenu, running: true, async open(state, peer) {
    await keyTo(state, peer, key.escape, page('Main'), 'Escape opens the in-run menu again');
    await menuPage('Main', 'Leave')(state, peer);
  }, buttons: ['Stay', 'Confirm'], texts: [
      'menu.leave.solo.title', 'menu.leave.solo.note', 'menu.run.stay', 'menu.leave.solo.confirm', 'menu.keys.back'
    ]},
  {surface: 'In-run menu', name: 'exit-failed', layer: paths.runMenu, running: true, look: exitFailed,
    open: async () => {}, buttons: ['Retry', 'ReturnToPlay', 'LeaveUnsaved'], texts: [
      'exit.failed.title', 'save.retry', 'session.return', 'exit.leave-unsaved', 'menu.keys.exit-failed'
    ]},
  {surface: 'Victory / defeat', name: 'victory', layer: campaign.paths.card, running: true,
    open: (state, peer) => fights.win(state, peer), buttons: ['Continue', 'MainMenu'], texts: [
      'campaign.victory.title', 'campaign.victory.day', 'outcome.victory', 'outcome.continue', 'outcome.main-menu'
    ]},
  {surface: 'Victory / defeat', name: 'victory-inventory', layer: campaign.paths.card, behind: 'InventoryWorkspace',
    running: true, open: campaign.openInventory, buttons: ['Continue', 'MainMenu', 'CloseInventory'], texts: [
      'campaign.victory.title', 'campaign.victory.day', 'outcome.victory', 'outcome.continue', 'outcome.main-menu'
    ],
    async close(state, peer) {
      await escape(state, peer, 'leaves the inventory under the card');
      await fights.dismiss(state, peer);
    }},
  {surface: 'Victory / defeat', name: 'defeat', layer: campaign.paths.defeat, running: true, async open(state, peer) {
    await campaign.walk(state, peer, 3000, 'behind the main building');
    await fights.shootMain(state, peer);
    await after(peer, record => record.campaign?.Outcome?.Screen === true, 'the defeat screen', 0);
  }, buttons: ['NewRun', 'LoadSave', 'MainMenu'], texts: [
      'campaign.defeat.title', 'campaign.defeat.day', 'campaign.defeat.main', 'campaign.defeat.earlier-victory',
      'campaign.defeat.next', 'outcome.new', 'outcome.load', 'outcome.main-menu'
    ]},

  {surface: 'Save/load', name: 'load', layer: paths.load, async open(state, peer, walk) {
    walk.prepared = prepareSaves(state);
    await press(state, peer, campaign.paths.defeatLoad);
    await after(peer, record => screenOf(record) === 'Load' && loadOf(record).Reading === false, 'the saves', 0);
  }, buttons: ['Solo', 'Hosted', 'DeleteSave', 'DeleteRun', 'Back'], texts: [
      'load.title', 'load.runs', 'load.saves', 'load.run.facts', 'save.label.manual', 'load.solo', 'load.hosted',
      'load.delete-save', 'load.delete-run', 'load.back'
    ]},
  ...[['foreign', 'release'], ['damaged', 'damaged']].map(([name, reason]) => ({surface: 'Save/load',
    name: 'load-' + name, layer: paths.load, async open(state, peer, {prepared}) {
      if (loadOf(row(peer)).Selected?.RunId !== prepared.added[name].header.runId) {
        await keyTo(state, peer, steps.Left, record => loadOf(record).Focused === 'Runs', 'Left goes to the runs');
        await keyTo(state, peer, steps.Down, record => loadOf(record).Selected?.RunId
          === prepared.added[name].header.runId, 'Down selects the second run');
      }
      const {sequence} = prepared.added[name].header;
      await selectSequence(state, peer, sequence);
    }, buttons: ['DeleteSave', 'DeleteRun', 'Back'], texts: ['load.title', 'load.saves', 'load.reason.' + reason,
      'load.delete-save', 'load.delete-run', 'load.back']})),
  {surface: 'Save/load', name: 'question', layer: paths.question, async open(state, peer) {
    await keyTo(state, peer, Delete, asks, 'the question for a save');
  }, buttons: ['Keep', 'Delete'], texts: [
      'load.delete-save.title', 'load.delete-save.text', 'load.delete.keep', 'load.delete-save'
    ], close: back('keeps the save')},
  {surface: 'Run settings and hosting', name: 'setup-locked', layer: paths.setup, async open(state, peer, {prepared}) {
    await selectSequence(state, peer, prepared.added.good.header.sequence);
    await press(state, peer, paths.loadHosted);
    await after(peer, record => setupOpen(record, true), 'the locked settings', 0);
  }, buttons: ['Start', 'Back'], texts: [
      'run-settings.title.load-hosted', 'run-settings.locked.title', 'run-settings.locked.note',
      'run-settings.locked.save', 'run-settings.start', 'run-settings.back'
    ], async close(state, peer) {
    await escape(state, peer, 'goes back to the saves');
    await escape(state, peer, 'leaves the saves');
  }},
];

/** Goes down or up the list of the saves until the save with this number is selected. */
async function selectSequence(state, peer, sequence) {
  const selected = () => loadOf(row(peer)).Selected?.Sequence;
  if (loadOf(row(peer)).Focused !== 'Saves') {
    await keyTo(state, peer, 39, record => loadOf(record).Focused === 'Saves', 'Right goes to the saves');
  }
  for (let count = 0; selected() !== sequence; count++) {
    if (count > 9) throw new Error('PERSISTENCE_SAVE no save ' + sequence);
    const before = selected();
    await keyTo(state, peer, before > sequence ? steps.Down : steps.Up,
      record => loadOf(record).Selected?.Sequence !== before, 'another save');
  }
}

/** Says yes to the question before leaving while the save folder is broken, and returns to play. */
async function exitFailed(state, peer, take) {
  const {reach, Enter} = campaign.menuKeys(state, peer);
  return exits.withBrokenFolder(session.savesOf(state, 'solo'), async () => {
    await reach(steps.Up, now => now.Focused === 'Confirm', 'the button that leaves');
    await reach(Enter, now => now.Page === 'ExitFailed', 'the page after a failed save');
    const isOpen = exits.mouseWaits();
    const picture = await take('exit-failed', page('ExitFailed'));
    await after(peer, isOpen, 'the choices take the mouse', 0);
    await run.choose(state, peer, run.named('ReturnToPlay'));
    await after(peer, record => !record.runMenu.Open && !!record.survivors, 'play goes on', 0);
    return [picture];
  });
}

/** The layers of a view. What lies behind a card is partly covered by it, so only its buttons count. */
const layersOf = view => [view.layer, view.behind ?? []].flat();
const buttonOf = (draw, view, name) => layersOf(view).flatMap(layer => visible(draw).filter(entry =>
  entry.interactive && window.belongs(layer)(entry) && run.named(name)(entry)));

/** The fields that a player fills in. Every other named control needs a text. */
const fields = ['Name', 'Address'];

/** A list that scrolls draws only a part of the button at its edge. One pixel may be missing. */
const drawnWhole = button => {
  const {left, right, top, bottom} = extent(button);
  return right - left >= button.width - 1 && bottom - top >= button.height - 1;
};

/** Null when each text of a view shows and each of its buttons has a text, is drawn whole and can be pressed. */
function viewFault(draw, view, rows) {
  const layers = [view.layer].flat();
  const silent = view.texts.find(id => !layers.some(layer => says(draw, layer, id, rows) === null));
  if (silent) return view.name + ' does not say ' + silent;
  for (const name of view.buttons) {
    const [button, ...others] = buttonOf(draw, view, name);
    if (!button || others.length) return view.name + ' has ' + (others.length + !!button) + ' buttons ' + name;
    if (!fields.includes(name) && !button.text?.trim()) return button.path + ' has no text';
    const fault = campaign.reachable(draw, [button.path]);
    if (fault) return fault;
    if (!drawnWhole(button)) return button.path + ' is not drawn whole';
  }
  return null;
}

/** Takes one picture of a view. */
const takeOf = (state, peer, view, rows) => (label, rule = view.rule ?? (() => null)) => screenPicture(state, peer,
  'surfaces-' + label, view.layer, (record, draw) => window.verdict(rule(record, draw)) ?? viewFault(draw, view, rows),
  view.running === true);

/**
 * Goes over all views in their order. `take` makes the function that takes the pictures of a view. The walk leaves the
 * game in the main menu.
 */
async function walkSurfaces(state, peer, rows, take = takeOf) {
  const walk = {};
  const pictures = [];
  try {
    for (const view of views) {
      try {
        await view.open(state, peer, walk);
        const look = take(state, peer, view, rows);
        pictures.push(...view.look ? await view.look(state, peer, look) : [await look(view.name)]);
        await view.close?.(state, peer, walk);
      } catch (error) {
        error.message = view.surface + ', ' + view.name + ': ' + error.message;
        throw error;
      }
    }
  } finally { await walk.place?.close(); }
  await after(peer, inMenu, 'the main menu after the walk', 0);
  return pictures;
}

module.exports = {silentPlace, views, viewFault, walkSurfaces, takeOf};
