using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// The texts that stood in the code of the game: each key with sample values and the exact English. Together with
/// <see cref="PersistenceCopyTable"/> it is the approved text of Phase 9, and <see cref="PersistenceCopyTests"/>
/// compares both with the catalog.
/// </summary>
internal static class PlayerCopyTable
{
    internal static (string Id, string Expected, CampCopyArgument[] Arguments)[] Contract()
    {
        return [.. Controls(), .. ControlHints(), .. Menus(), .. RunMenus(), .. Hud(), .. Spectator(),
            .. InventoryPanes(), .. InventoryActions(), .. InventoryItems()];
    }

    private static CampCopyArgument Whole(string name, long value)
    {
        return CampCopyArgument.Integer(name: name, value: value);
    }

    private static CampCopyArgument Label(string name, string value)
    {
        return CampCopyArgument.Label(name: name, value: value);
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] Controls()
    {
        return
        [
            ("controls.action.cancel-shot", "Cancel shot", []),
            ("controls.action.food1", "Quick food 1", []),
            ("controls.action.food2", "Quick food 2", []),
            ("controls.action.food3", "Quick food 3", []),
            ("controls.action.food4", "Quick food 4", []),
            ("controls.action.heavy-blow", "Heavy blow (hold + hand)", []),
            ("controls.action.shove", "Shove", []),
            ("controls.action.interact", "Interact", []),
            ("controls.action.inventory", "Inventory", []),
            ("controls.action.jump", "Jump", []),
            ("controls.action.left-hand", "Left hand", []),
            ("controls.action.map", "Expand / close map", []),
            ("controls.action.move-left", "Move left", []),
            ("controls.action.move-right", "Move right", []),
            ("controls.action.quick-move", "Quick move (hold + click)", []),
            ("controls.action.right-hand", "Right hand", []),
            ("controls.action.rotate", "Rotate dragged item", []),
            ("controls.action.split", "Split stack (hold + drag)", []),
            ("controls.action.sprint", "Sprint", []),
            ("controls.idle", "Choose a field, then press a key or a mouse button.", []),
            ("controls.save-failed",
                "These controls could not be saved. They stay in use until you close the game.", []),
            ("controls.field",
                "Jump, first button: Q", [Label(name: "action", value: "Jump"), Label(name: "button", value: "Q")]),
            ("controls.field-second",
                "Jump, second button: Q", [Label(name: "action", value: "Jump"), Label(name: "button", value: "Q")]),
            ("controls.not-set", "not set", []),
            ("controls.unset", "Not set: Jump, Map.", [Label(name: "actions", value: "Jump, Map")]),
            ("controls.listen",
                "Press a key or a mouse button for Jump. Esc cancels.", [Label(name: "action", value: "Jump")]),
            ("controls.listen.not-left",
                "Press a key or a mouse button (not left) for Jump. Esc cancels.",
                [Label(name: "action", value: "Jump")]),
            ("controls.listen.not-left-right",
                "Press a key or a mouse button (not left or right) for Jump. Esc cancels.",
                [Label(name: "action", value: "Jump")]),
            ("controls.mouse.left", "Left mouse", []),
            ("controls.mouse.right", "Right mouse", []),
            ("controls.mouse.middle", "Middle mouse", []),
            ("controls.mouse.four", "Mouse 4", []),
            ("controls.mouse.five", "Mouse 5", []),
            ("controls.or", " or ", []),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] ControlHints()
    {
        return
        [
            ("controls.world.move", "Move: A / D.", [Label(name: "buttons", value: "A / D")]),
            ("controls.world.left", "Move left: A / D.", [Label(name: "buttons", value: "A / D")]),
            ("controls.world.right", "Move right: A / D.", [Label(name: "buttons", value: "A / D")]),
            ("controls.world.arrows", "A / D arrows", [Label(name: "buttons", value: "A / D")]),
            ("controls.world.map", "Q: Map.", [Label(name: "button", value: "Q")]),
            ("controls.world.menu", "Esc: Menu.", []),
            ("controls.hint.use", "Use", []),
            ("controls.hint.double-click", "Double click", []),
            ("controls.hint.move", "Move", []),
            ("controls.hint.click", "Q+click", [Label(name: "button", value: "Q")]),
            ("controls.hint.menu", "Menu", []),
            ("controls.hint.right-click", "Right click", []),
            ("controls.hint.split", "Split", []),
            ("controls.hint.drag", "Q+drag", [Label(name: "button", value: "Q")]),
            ("controls.hint.rotate", "Rotate", []),
            ("controls.open-inventory", "Open inventory", []),
            ("controls.press", "press Q to", [Label(name: "button", value: "Q")]),
            ("controls.interact", "interact to", []),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] Menus()
    {
        return
        [
            ("menu.profile.row",
                "Profile 3 · Nina", [Whole(name: "number", value: 3), Label(name: "name", value: "Nina")]),
            ("menu.profile.choose", "Choose a local profile", []),
            ("menu.profile.playing",
                "Playing as Nina · Profile 3", [Label(name: "name", value: "Nina"), Whole(name: "number", value: 3)]),
            ("menu.profile.default", "Player 3", [Whole(name: "number", value: 3)]),
            ("menu.profile.name-needed", "Enter a display name to continue.", []),
            ("menu.profile.load-failed",
                "Could not load this profile. Choose another profile or create a new profile.", []),
            ("menu.profile.save-failed", "Could not save this profile. Try again or choose another profile.", []),
            ("menu.join.cancelled", "Join cancelled. Choose a session or enter a host address.", []),
            ("campaign.defeat.session-over",
                "The camp fell on day 4. The session is over.", [Whole(name: "day", value: 4)]),
            ("lan.title", "LAN sessions", []),
            ("lan.available", "Available sessions", []),
            ("lan.searching", "Searching for LAN sessions…", []),
            ("lan.gone", "This session is no longer available. Refresh or enter a host address.", []),
            ("lan.none", "No LAN sessions found\nRefresh to search again, or enter a host address.", []),
            ("lan.count", "3 sessions", [Whole(name: "count", value: 3)]),
            ("lan.unavailable", "LAN discovery is unavailable. Refresh to try again, or enter a host address.", []),
            ("lan.refresh", "Refresh", []),
            ("lan.address.label", "Host address", []),
            ("lan.join-address", "Join address", []),
            ("lan.join", "Join session", []),
            ("lan.host",
                "Host: Nina · 192.168.1.20",
                [Label(name: "name", value: "Nina"), Label(name: "address", value: "192.168.1.20")]),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] RunMenus()
    {
        return
        [
            ("menu.run.title", "Menu", []),
            ("menu.run.note", "The world keeps running while this menu is open.", []),
            ("menu.run.resume", "Resume", []),
            ("menu.run.sound", "Sound", []),
            ("menu.run.controls", "Controls", []),
            ("menu.run.leave", "Leave to main menu", []),
            ("menu.run.quit", "Quit game", []),
            ("menu.run.stay", "Keep playing", []),
            ("menu.keys.main", "Up / Down: choose. Enter: select. Esc: resume.", []),
            ("menu.keys.sound", "Up / Down: choose. Left / Right: change. Esc: back.", []),
            ("menu.keys.controls", "Arrows: choose. Enter: change. Delete: clear. Esc: back.", []),
            ("menu.keys.back", "Up / Down: choose. Enter: select. Esc: back.", []),
            ("menu.keys.exit-failed", "Up / Down: choose. Enter: select. Esc: return to play.", []),
            ("menu.run.picture", "Picture", []),
            ("menu.keys.picture", "Up / Down: choose. Enter: change. Esc: back.", []),
            ("menu.picture.title", "Picture", []),
            ("menu.picture.note", "These switches belong to the profile \"Ana\".", [Label(name: "name", value: "Ana")]),
            ("menu.picture.blood-on", "Blood: On", []),
            ("menu.picture.blood-off", "Blood: Off", []),
            ("menu.picture.shock-on", "Hit pause and camera kick: On", []),
            ("menu.picture.shock-off", "Hit pause and camera kick: Off", []),
            ("menu.picture.save-failed",
                "These settings could not be saved. They stay in use until you close the game.", []),
            ("menu.sound.title", "Sound", []),
            ("menu.sound.master", "Master", []),
            ("menu.sound.effects", "Effects", []),
            ("menu.sound.ambience", "Ambience", []),
            ("menu.sound.music", "Music", []),
            ("menu.sound.mute-on", "Mute all: On", []),
            ("menu.sound.mute-off", "Mute all: Off", []),
            ("menu.controls.title", "Controls", []),
            ("menu.reset", "Reset to defaults", []),
            ("menu.back", "Back", []),
        ];
    }

    private static CampCopyArgument[] Places(int taken, int limit)
    {
        return [Whole(name: "number", value: taken), Whole(name: "limit", value: limit)];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] Hud()
    {
        return
        [
            ("hud.health", "Health", []),
            ("hud.stamina", "Stamina", []),
            ("hud.load", "Load", []),
            ("hud.health.value", "Health 12.5", [Label(name: "shown", value: "12.5")]),
            ("hud.stamina.value", "Stamina 12.5", [Label(name: "shown", value: "12.5")]),
            ("hud.money", "Money 3", [Whole(name: "number", value: 3)]),
            ("hud.weight",
                "Load 12.5 kg · Heavy", [Label(name: "shown", value: "12.5"), Label(name: "state", value: "Heavy")]),
            ("hud.load.short", "Load · Heavy", [Label(name: "state", value: "Heavy")]),
            ("hud.load.value", "12.5 kg", [Label(name: "shown", value: "12.5")]),
            ("hud.speed",
                "Move speed 85% · Stamina cost 120%",
                [Label(name: "speed", value: "85"), Label(name: "drain", value: "120")]),
            ("hud.load.normal", "Normal", []),
            ("hud.load.heavy", "Heavy", []),
            ("hud.load.overloaded", "Overloaded", []),
            ("hud.rest.unsafe", "Unsafe", []),
            ("hud.rest.resting", "Resting", []),
            ("hud.rest.recovering", "Recovering", []),
            ("hud.slot.left-hand", "Left hand", []),
            ("hud.slot.right-hand", "Right hand", []),
            ("hud.slot.ready-arrows", "Ready arrows", []),
            ("hud.slot.food", "Slot 3", [Whole(name: "number", value: 3)]),
            ("hud.slot.empty", "Ammo empty", [Label(name: "label", value: "Ammo")]),
            ("hud.slot.none", "empty", []),
            ("hud.slot.shove", "Shove", []),
            ("hud.slot.shove.button", "Shove F", [Label(name: "shown", value: "F")]),
            ("hud.slot.heavy", "Heavy", []),
            ("hud.slot.staggered", "Staggered", []),
            ("hud.slot.down", "Down", []),
            ("hud.blocked.shove.cooldown", "Shove cooling down.", []),
            ("hud.blocked.shove.stamina", "Not enough stamina to shove.", []),
            ("hud.blocked.staggered", "Staggered. Wait a moment.", []),
            ("hud.blocked.down", "Knocked down. Wait until you stand.", []),
            ("hud.slot.broken", "× Broken", []),
            ("hud.slot.condition", "Durability 12.5", [Label(name: "shown", value: "12.5")]),
            ("hud.arrows.count", "Ready arrows 3", [Whole(name: "number", value: 3)]),
            ("hud.arrows.none", "Ready arrows inactive", []),
            ("hud.blocked.attack.cooldown", "Attack cooling down.", []),
            ("hud.blocked.attack.stamina", "Not enough stamina to attack.", []),
            ("hud.blocked.attack.broken", "Weapon broken. Free that hand or change weapons.", []),
            ("hud.blocked.attack.hands", "That hand holds no weapon.", []),
            ("hud.blocked.food.cooldown", "Food cooling down.", []),
            ("hud.blocked.food.stale", "Food stack unavailable. Assign carried food.", []),
            ("hud.blocked.jump.load", "Too much weight to jump.", []),
            ("hud.blocked.jump.stamina", "Not enough stamina to jump.", []),
            ("hud.blocked.sprint.load", "Too much weight to sprint.", []),
            ("hud.blocked.sprint.stamina", "Not enough stamina to sprint.", []),
            ("hud.roster.hosting", "Hosting · 2/3 players", Places(taken: 2, limit: 3)),
            ("hud.roster.connected", "Connected · 2/2 players", Places(taken: 2, limit: 2)),
            ("hud.you", "P3 (You) · Nina", [Whole(name: "number", value: 3), Label(name: "name", value: "Nina")]),
            ("hud.player", "P3 · Nina", [Whole(name: "number", value: 3), Label(name: "name", value: "Nina")]),
            ("hud.stash.near", "Shared stash in reach.", []),
            ("hud.stash.far", "Shared stash out of reach.", []),
            ("hud.rest.enemy", "Rest is unsafe with an enemy nearby.", []),
            ("hud.rest.safe", "Safe to rest.", []),
            ("hud.rest.outside", "Rest is unsafe outside camp.", []),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] Spectator()
    {
        return
        [
            ("spectator.title", "Spectating", []),
            ("spectator.respawn", "Respawn", []),
            ("spectator.requesting", "Requesting survivor…", []),
            ("spectator.shortly", "Respawn available shortly", []),
            ("spectator.previous", "Previous teammate", []),
            ("spectator.next", "Next teammate", []),
            ("spectator.none", "No living teammates to follow", []),
            ("spectator.choose", "Choose a living teammate", []),
            ("spectator.following", "Following Nina", [Label(name: "name", value: "Nina")]),
            ("spectator.gone",
                "Nina is no longer available to follow. Choose a living teammate.",
                [Label(name: "name", value: "Nina")]),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] InventoryPanes()
    {
        return
        [
            ("inventory.title", "Inventory", []),
            ("inventory.close", "Close inventory", []),
            ("inventory.opening", "Opening inventory…", []),
            ("inventory.unavailable", "Inventory unavailable. Reopen it to try again.", []),
            ("inventory.survivor", "Survivor", []),
            ("inventory.carried.title", "Carried storage", []),
            ("inventory.carried.count", "3 storages", [Whole(name: "count", value: 3)]),
            ("inventory.carried.none", "No storage equipped.\nEquip clothing, a belt or a backpack with storage.", []),
            ("inventory.equipment.title", "Equipment", []),
            ("inventory.equipment.none", "No items equipped.", []),
            ("inventory.corpse.none", "Empty corpse", []),
            ("inventory.pile.none", "Empty loot pile", []),
            ("inventory.ground.drop", "Drop on the ground", []),
            ("inventory.nearby.title", "Nearby inventories", []),
            ("inventory.nearby.shared", "Shared", []),
            ("inventory.nearby.choose", "Choose a nearby inventory", []),
            ("inventory.nearby.change", "Nina. Choose another inventory.", [Label(name: "name", value: "Nina")]),
            ("inventory.nearby.none",
                "No nearby inventories.\nMove closer to a reachable stash, survivor or loot.", []),
            ("inventory.nearby.opening", "Opening inventories…", []),
            ("inventory.nearby.more", "3 more pages affected.", [Whole(name: "count", value: 3)]),
            ("inventory.page.previous", "Previous", []),
            ("inventory.page.next", "Next", []),
            ("inventory.page.of", "3 of 7", [Whole(name: "number", value: 3), Whole(name: "total", value: 7)]),
            ("inventory.page.total", "of 7", [Whole(name: "total", value: 7)]),
            ("inventory.page.number", "Page number", []),
            ("inventory.page.go", "Go to page", []),
            ("inventory.page.invalid", "Enter a whole page number from 1 to 7.", [Whole(name: "total", value: 7)]),
            ("inventory.page.empty", "Empty stash page", []),
            ("inventory.bag.move", "Move Nina", [Label(name: "name", value: "Nina")]),
            ("inventory.bag.close", "Close bag", []),
            ("inventory.bag.nearby",
                "Nearby / Nina · Depth 3", [Label(name: "name", value: "Nina"), Whole(name: "number", value: 3)]),
            ("inventory.bag.carried",
                "Carried / Nina · Depth 3", [Label(name: "name", value: "Nina"), Whole(name: "number", value: 3)]),
            ("inventory.bag.empty", "Empty container", []),
            ("inventory.bag.limit", "Close a bag to see this inventory.", []),
            ("inventory.bag.limit-open", "Close a bag before opening another.", []),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] InventoryActions()
    {
        return
        [
            ("inventory.menu.open", "Open", []),
            ("inventory.menu.assign", "Assign to quick slot", []),
            ("inventory.menu.consume", "Consume", []),
            ("inventory.menu.consume-one", "Consume one Nina", [Label(name: "name", value: "Nina")]),
            ("inventory.menu.quantity", "Quantity 3", [Whole(name: "number", value: 3)]),
            ("inventory.menu.drop", "Drop", []),
            ("inventory.menu.close", "Close", []),
            ("inventory.split.title", "Split stack", []),
            ("inventory.split.field", "Quantity to move", []),
            ("inventory.split.half", "Half", []),
            ("inventory.split.move", "Move quantity", []),
            ("inventory.split.cancel", "Cancel split", []),
            ("inventory.split.preview",
                "Moving 3 · Remaining 4", [Whole(name: "number", value: 3), Whole(name: "rest", value: 4)]),
            ("inventory.split.invalid", "Enter a whole number from 1 to 7.", [Whole(name: "total", value: 7)]),
            ("inventory.send.browse", "Opening stash page…", []),
            ("inventory.send.food", "Consuming food…", []),
            ("inventory.send.move", "Moving item…", []),
            ("inventory.blocked.moved", "That item moved. Choose an item from the updated inventory.", []),
            ("inventory.blocked.access", "Move closer to a reachable inventory.", []),
            ("inventory.blocked.occupied", "Unequip the current item before replacing it.", []),
            ("inventory.blocked.capacity", "No room in this storage. Make space or choose another stack.", []),
            ("inventory.blocked.page", "That stash page is unavailable. Choose a page from the updated inventory.", []),
            ("inventory.blocked.cycle", "A container cannot hold itself. Choose another container.", []),
            ("inventory.blocked.nesting", "Container nesting limit reached. Choose a shallower grid.", []),
            ("inventory.blocked.cooldown", "Food cooling down.", []),
            ("inventory.blocked.no-slot", "No free slot for this item.", []),
            ("inventory.blocked.no-destination", "Nothing to move this item to.", []),
            ("inventory.blocked.fit", "Item does not fit. Rotate it or choose another grid.", []),
            ("inventory.target.stash", "Camp stash", []),
            ("inventory.target.survivor", "Survivor", []),
            ("inventory.target.pile", "Loot pile", []),
            ("inventory.target.corpse", "Corpse", []),
            ("inventory.target.numbered",
                "Nina 3", [Label(name: "name", value: "Nina"), Whole(name: "number", value: 3)]),
            ("inventory.target.gone",
                "Nina is no longer available. Choose another nearby target.", [Label(name: "name", value: "Nina")]),
            ("inventory.target.far",
                "Nina is out of reach. Move closer to reopen.", [Label(name: "name", value: "Nina")]),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] InventoryItems()
    {
        return
        [
            ("inventory.slot.empty", "Ammo empty", [Label(name: "label", value: "Ammo")]),
            ("inventory.slot.none", "Empty", []),
            ("inventory.slot.filled",
                "Ammo · Nina", [Label(name: "label", value: "Ammo"), Label(name: "name", value: "Nina")]),
            ("inventory.slot.broken", "× Broken", []),
            ("inventory.slot.name.headwear", "Headwear", []),
            ("inventory.slot.name.face", "Face", []),
            ("inventory.slot.name.torso-clothing", "Torso clothing", []),
            ("inventory.slot.name.legs", "Legs", []),
            ("inventory.slot.name.body-armor", "Body armor", []),
            ("inventory.slot.name.gloves", "Gloves", []),
            ("inventory.slot.name.boots", "Boots", []),
            ("inventory.slot.name.backpack", "Backpack", []),
            ("inventory.slot.name.belt", "Belt", []),
            ("inventory.slot.name.cloak", "Cloak", []),
            ("inventory.slot.name.left-hand", "Left hand", []),
            ("inventory.slot.name.right-hand", "Right hand", []),
            ("inventory.quick.title", "Quick", []),
            ("inventory.quick.slot", "Slot 3", [Whole(name: "number", value: 3)]),
            ("inventory.quick.assigned", "Slot 3 assigned", [Whole(name: "number", value: 3)]),
            ("inventory.quick.empty", "Slot 3 empty. Drag carried food here.", [Whole(name: "number", value: 3)]),
            ("inventory.fact.damage", "Damage 12.5", [Label(name: "shown", value: "12.5")]),
            ("inventory.fact.stamina.strike", "Stamina 12.5 per strike", [Label(name: "shown", value: "12.5")]),
            ("inventory.fact.stamina.shot", "Stamina 12.5 per shot", [Label(name: "shown", value: "12.5")]),
            ("inventory.fact.armor", "Armor 12.5%", [Label(name: "shown", value: "12.5")]),
            ("inventory.fact.food.health", "Health +12.5", [Label(name: "shown", value: "12.5")]),
            ("inventory.fact.food.stamina", "Stamina +12.5", [Label(name: "shown", value: "12.5")]),
            ("inventory.fact.weight", "Weight 12.5 kg", [Label(name: "shown", value: "12.5")]),
            ("inventory.fact.quantity",
                "Quantity 3 / 7", [Whole(name: "number", value: 3), Whole(name: "total", value: 7)]),
            ("inventory.fact.condition", "Durability 12.5", [Label(name: "shown", value: "12.5")]),
            ("inventory.fact.storage", "Storage 12.5", [Label(name: "shown", value: "12.5")]),
            ("inventory.fact.broken", "Broken", []),
            ("inventory.fact.holds", "Holds 12.5", [Label(name: "shown", value: "12.5")]),
            ("inventory.value.nothing", "nothing", []),
            ("inventory.value.items", "3 items", [Whole(name: "count", value: 3)]),
            ("inventory.short.IT-04", "Club", []),
            ("inventory.short.IT-06", "Bat", []),
            ("inventory.short.IT-11", "Shirt", []),
            ("inventory.short.IT-15", "Mask", []),
            ("inventory.short.IT-18", "Helmet", []),
            ("inventory.short.IT-19", "Light armor", []),
            ("inventory.short.IT-20", "Plated armor", []),
            ("inventory.short.IT-21", "Belt", []),
            ("inventory.short.IT-22", "Pouch", []),
            ("inventory.short.IT-23", "Small pack", []),
            ("inventory.short.IT-24", "Field pack", []),
            ("inventory.short.IT-28", "Potato", []),
            ("inventory.short.IT-29", "Scraps", []),
        ];
    }
}
