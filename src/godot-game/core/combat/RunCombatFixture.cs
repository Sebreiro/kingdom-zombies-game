#if DEBUG
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>
/// Builds independent stationary combat runs: the Phase 6 observation modes in this class and the Phase 7 camp family
/// in <see cref="CampCombatFixture"/>. Fixture hostiles act only on a local DEBUG trigger, through production combat
/// rules, so their results count for rule acceptance, while zombie behavior belongs to Phase 8. fixture-attack names
/// the Phase 6 hostiles in every fixture mode and the camp stand-ins only in camp modes, where the ranged stand-in may
/// aim at a named survivor. The shield mode gives the survivor of the player a shield in the left hand and a club in
/// the right, puts the bowman close on free ground and gives the second melee stand-in a shield.
/// </summary>
internal static class RunCombatFixture
{
    internal const string Owner = "survivor-01";
    internal const string First = "fixture.melee-a";
    internal const string Second = "fixture.melee-b";
    internal const string Bowman = "fixture.bow";
    internal const string Remains = "fixture.supplies";
    internal const string Empty = "fixture.empty";
    internal const int WirePiles = 420;

    /// <summary>
    /// The melee stand-in. It sorts before the ranged stand-in in ordinal order on purpose: when both stand at the
    /// same distance, a guard's attacker preference is observable over the stable-ID tie-break.
    /// </summary>
    internal const string CampMelee = "fixture.camp.melee";

    /// <summary>The bow-armed stand-in that fires structure attacks.</summary>
    internal const string CampRanged = "fixture.camp.ranged";

    internal static FoundationSession Create(string mode, string sessionId, string playerId, string actorId,
            RunDefinitions definitions)
    {
        if (IsCamp(mode: mode))
        {
            return CampCombatFixture.CreateCamp(mode: mode, sessionId: sessionId, playerId: playerId, actorId: actorId,
                    definitions: definitions);
        }

        if (mode is not ("field" or "bow" or "life" or "far" or "wire" or "shield"))
        {
            throw new InvalidDataException(message: "FIXTURE_MODE");
        }

        var session = new FoundationSession(sessionId: sessionId, playerId: playerId, actorId: actorId, secret: mode,
                world: World(ranges: definitions.Ranges, wire: mode is "wire"), definitions: definitions,
                fixtureMode: mode);
        Require(applied: session.TryAddHostile(id: First, position: -7110, facing: -1,
                health: definitions.MaximumHealth));
        Require(applied: session.TryAddHostile(id: Second, position: mode is "shield" ? ShieldBearer : -7110,
                facing: -1, health: definitions.MaximumHealth));
        Require(applied: session.TryAddHostile(id: Bowman, position: mode is "shield" ? NearBowman : 4500,
                facing: mode is "shield" ? 1 : -1, health: definitions.MaximumHealth));
        Require(applied: session.TryEditInventory(edit: (inventory, _, _) => Kit(inventory: inventory,
                definitions: definitions, mode: mode)));
        if (mode is "life" or "far")
        {
            Require(applied: session.TryUpdateVitals(survivorId: Owner, health: 1,
                    stamina: definitions.MaximumStamina));
        }
        if (mode is "far")
        {
            Require(applied: session.PlaceFixtureSuccessors(position: 30000));
        }

        return session;
    }

    internal static (string status, bool replayed) Trigger(FoundationSession session,
            RunPublication root, ItemActionController controller,
            long sequence, JsonElement request)
    {
        if (session.FixtureMode is null || controller.BindingId is not "local" || sequence <= 0)
        {
            return ("AccessLost", false);
        }

        string? name = request.GetProperty(propertyName: "Target").GetString();
        bool camp = IsCamp(mode: session.FixtureMode) && name is CampMelee or CampRanged;
        if (name is null || !camp && name is not (First or Second or Bowman))
        {
            return ("InvalidAction", false);
        }

        CombatAim? aim = name is Bowman ? Aim(root: root) : null;
        if (name is CampRanged && camp)
        {
            aim = CampAim(root: root, request: request);
            if (aim is null)
            {
                return ("InvalidAction", false);
            }
        }
        else if (camp && request.TryGetProperty(propertyName: "Survivor", value: out _))
        {
            return ("InvalidAction", false);
        }

        CombatOutcome outcome = session.AttackUncontrolled(survivorId: name, sequence: sequence, aim: aim);
        return (outcome.Status.ToString(), outcome.Replayed);
    }

    /// <summary>Reports whether a fixture name selects the camp family; names compare ordinally.</summary>
    internal static bool IsCamp(string? mode)
    {
        return mode is "camp" or "camp-breach" or "camp-portal" or "camp-works" or "camp-last-portal" or "camp-siege"
                or CampJobsFixture.Mode;
    }

    internal static void Require(bool applied)
    {
        if (!applied)
        {
            throw new InvalidDataException(message: "FIXTURE_SETUP");
        }
    }

    internal static long Equip(ref RunInventory inventory, RunDefinitions definitions, string owner, string slot,
            string id, decimal? condition = null, int quantity = 1)
    {
        return Add(inventory: ref inventory, definition: definitions.Items[id], quantity: quantity,
                condition: condition, location: new Equipment(survivorId: owner, slot: slot));
    }

    private const int WireExtraLooseItems = 4096;

    /// <summary>
    /// The place of the bowman in the shield mode: 2 u to the left of the survivor of the player, on the side without
    /// the other stand-ins, the raised terrain and the walls, so its arrow flies over free ground.
    /// </summary>
    private const int NearBowman = -10000;

    /// <summary>
    /// The place of the second melee stand-in in the shield mode, where it holds a shield: apart from the first one,
    /// 1.4 u from the survivor of the player, who is its enemy within the range of the shield.
    /// </summary>
    private const int ShieldBearer = -6600;

    private static RunWorld World(WorldRanges ranges, bool wire)
    {
        var world = new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default, ranges: ranges,
                defenses:
                [
                    new WorldDefense(id: "fixture.living-wall", contact: new WorldPoint(x: 2500, y: 0),
                            completed: true, living: true, isWall: true, health: 12),
                    new WorldDefense(id: "fixture.broken-wall", contact: new WorldPoint(x: 1000, y: 0),
                            completed: true, living: false, isWall: true),
                ],
                blockers:
                [
                    new WorldBlocker(id: "fixture.raised-terrain", minimum: new WorldPoint(x: -5550, y: 1200),
                            maximum: new WorldPoint(x: -5300, y: 3500)),
                ], hostiles: [], anchors:
                [
                    new WorldAnchor(id: RunWorld.StashId, contact: new WorldPoint(x: -6100, y: 0),
                            kind: WorldAccess.Stash),
                    new WorldAnchor(id: Remains, contact: new WorldPoint(x: -7450, y: 0),
                            kind: WorldAccess.Pile),
                    new WorldAnchor(id: Empty, contact: new WorldPoint(x: -7750, y: 0),
                            kind: WorldAccess.Pile),
                ]);
        return wire ? world.WithAnchors(anchors: world.Anchors.AddRange(items: WireTargets())) : world;
    }

    private static ImmutableArray<WorldAnchor> WireTargets()
    {
        return [.. Enumerable.Range(start: 0, count: WirePiles).Select(selector: index => new WorldAnchor(
                id: "fixture.wire-persistent-loot-" + index.ToString(provider: CultureInfo.InvariantCulture),
                contact: new WorldPoint(x: (index < 80 ? -8000 : 30000) + index, y: 0),
                kind: WorldAccess.Pile))];
    }

    private static RunInventory Kit(RunInventory inventory, RunDefinitions definitions, string mode)
    {
        bool bow = mode is "bow";
        Equip(inventory: ref inventory, definitions: definitions, owner: Owner, slot: "left-hand",
                id: mode switch { "bow" => "IT-07", "shield" => "IT-31", _ => "IT-03" },
                condition: mode is "field" ? 1 : null);
        if (mode is "bow" or "shield")
        {
            Equip(inventory: ref inventory, definitions: definitions, owner: Owner, slot: "right-hand",
                    id: bow ? "IT-02" : "IT-04");
        }

        long bag = Equip(inventory: ref inventory, definitions: definitions, owner: Owner, slot: "backpack",
                id: "IT-23");
        _ = Equip(inventory: ref inventory, definitions: definitions, owner: Owner, slot: "body-armor", id: "IT-19");
        _ = Equip(inventory: ref inventory, definitions: definitions, owner: First, slot: "left-hand", id: "IT-04");
        if (mode is "shield")
        {
            _ = Equip(inventory: ref inventory, definitions: definitions, owner: Second, slot: "left-hand",
                    id: "IT-31");
        }

        _ = Equip(inventory: ref inventory, definitions: definitions, owner: Bowman, slot: "left-hand", id: "IT-07");
        _ = Equip(inventory: ref inventory, definitions: definitions, owner: Bowman, slot: "right-hand", id: "IT-02",
                quantity: 3);
        long pouch = Store(inventory: ref inventory, definitions: definitions, id: "IT-22", grid: bag, x: 0, y: 0);
        _ = Store(inventory: ref inventory, definitions: definitions, id: "IT-08", grid: pouch, x: 0, y: 0,
                quantity: 6);
        _ = Store(inventory: ref inventory, definitions: definitions, id: "IT-02", grid: bag, x: 1, y: 0,
                quantity: 9);
        _ = Store(inventory: ref inventory, definitions: definitions, id: "IT-07", grid: bag, x: 2, y: 0);
        _ = Add(inventory: ref inventory, definition: definitions.Items["IT-01"], quantity: 17, condition: null,
                location: new Ground(pileId: Remains));
        if (mode is "wire")
        {
            long looseBag = Add(inventory: ref inventory, definition: definitions.Items["IT-23"], quantity: 1,
                    condition: null, location: new Ground(pileId: Remains));
            long loosePouch = Store(inventory: ref inventory, definitions: definitions, id: "IT-22",
                    grid: looseBag, x: 0, y: 0);
            _ = Store(inventory: ref inventory, definitions: definitions, id: "IT-08", grid: loosePouch, x: 0, y: 0);
            inventory = SeedWireLoot(inventory: inventory, definition: definitions.Items["IT-01"]);
        }

        return inventory;
    }

    private static RunInventory SeedWireLoot(RunInventory inventory, ItemDefinition definition)
    {
        IEnumerable<string> targets = Enumerable.Repeat(element: Remains, count: WireExtraLooseItems)
                .Concat(second: WireTargets().Select(selector: pile => pile.Id));
        return inventory.WithItems(items: [.. inventory.Items, .. targets.Select(selector: (target, index) =>
                new InventoryItem(id: inventory.NextItemId + index, definitionId: definition.Id,
                        quantity: 1, condition: null, location: new Ground(pileId: target),
                        storageGrid: null))], nextItemId: inventory.NextItemId + WireExtraLooseItems + WirePiles);
    }

    private static long Store(ref RunInventory inventory, RunDefinitions definitions, string id, long grid, int x,
            int y, int quantity = 1)
    {
        ItemDefinition definition = definitions.Items[id];
        return Add(inventory: ref inventory, definition: definition, quantity: quantity, condition: null,
                location: RunItemTransfer.Container(definition: definition, containerId: grid, x: x, y: y));
    }

    private static long Add(ref RunInventory inventory, ItemDefinition definition, int quantity,
            decimal? condition, InventoryLocation location)
    {
        long id = inventory.NextItemId;
        var item = new InventoryItem(id: id, definitionId: definition.Id, quantity: quantity,
                condition: condition ?? definition.MaximumCondition, location: location,
                storageGrid: definition.Storage);
        inventory = inventory.WithItems(items: inventory.Items.Add(item: item), nextItemId: id + 1);
        return id;
    }

    private static CombatAim? Aim(RunPublication root)
    {
        if (root.Population.FindLivingControl(bindingId: "local") is not { } lease)
        {
            return null;
        }

        (decimal x, decimal y) = RunCombat.Contact(world: root.World, survivor: root.Population.ForLease(lease: lease));
        return new CombatAim(x: (double)x, y: (double)y + 500);
    }

    /// <summary>
    /// Aims the camp ranged stand-in. Without a Survivor member it aims at the local survivor, as the Phase 6 bowman
    /// does. A Survivor member must be a JSON string naming, ordinally, a living non-hostile survivor, whose contact it
    /// aims at with the same offset. Anything else returns null, which the trigger reports as InvalidAction before
    /// any attack.
    /// </summary>
    private static CombatAim? CampAim(RunPublication root, JsonElement request)
    {
        if (!request.TryGetProperty(propertyName: "Survivor", value: out JsonElement member))
        {
            return Aim(root: root);
        }

        string? id = member.ValueKind is JsonValueKind.String ? member.GetString() : null;
        RunSurvivor? survivor = id is null ? null : root.Population.Survivors.FirstOrDefault(
                predicate: row => string.Equals(a: row.Id, b: id, comparisonType: StringComparison.Ordinal));
        if (survivor is not { Hostile: false, Health: > 0 })
        {
            return null;
        }

        (decimal x, decimal y) = RunCombat.Contact(world: root.World, survivor: survivor);
        return new CombatAim(x: (double)x, y: (double)y + 500);
    }
}
#endif
