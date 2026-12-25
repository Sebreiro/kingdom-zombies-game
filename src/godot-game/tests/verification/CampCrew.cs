using System;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using Shouldly;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// The shared set-up of the camp tests for jobs with a tool and for buildings. Paid work needs a worker with a
/// hammer, and sawing needs a lumberjack with an axe. These helpers give both with one line. Each tool is a real
/// item that leaves the stash, so the item totals of a test stay right. It holds no test. The tests in
/// <see cref="CampJobsFixtureTests"/> prove it.
/// </summary>
internal static class CampCrew
{
    /// <summary>
    /// Makes the survivors workers with a hammer in the hand; without ids these are the three of
    /// <see cref="CampOrderTests.Crew"/>. It also takes the body gear out of the stash, so a worker at the stash does
    /// its work and does not stop to change clothes.
    /// </summary>
    internal static void Workers(FoundationSession session, params string[] ids)
    {
        Employ(session: session, role: session.Definitions.Camp.Jobs.Work.WorkerRole,
                ids: ids.Length == 0 ? [.. CampOrderTests.Crew] : ids);
        CampRolesTests.NoUpgrades(session: session);
    }

    /// <summary>
    /// Gives the survivors the job as if they had it for a while: no pending job change, no walk to the fire, and
    /// every item that the job requires in a hand, taken from the stash.
    /// </summary>
    internal static void Employ(FoundationSession session, string role, params string[] ids)
    {
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            foreach (string id in ids)
            {
                CampSafetyTests.Survivor(root: root, id: id)["Role"] = role;
                CampReservesTests.DropWalk(root: root, survivorId: id);
            }
        });
        session.Definitions.Camp.Jobs.TryGetRole(id: role, role: out JobRole? job).ShouldBeTrue(customMessage: role);
        foreach (string id in ids)
        {
            foreach (string item in job.ShouldNotBeNull().RequiredItems)
            {
                _ = Give(session: session, survivorId: id, item: item);
            }
        }
    }

    /// <summary>
    /// The same inside a snapshot edit, for a test that seeds a work record: the survivors get the worker job and a
    /// hammer of the stash in a free hand. A survivor that holds a hammer already keeps it. The record, the place and
    /// the walk of the survivor stay as they are.
    /// </summary>
    internal static void Hire(JsonObject root, params string[] ids)
    {
        RunDefinitions definitions = RunDefinitions.Default;
        string hammer = Hammer(definitions: definitions);
        JsonObject[] items = [.. root["Inventory"].ShouldNotBeNull()["Items"].ShouldNotBeNull().AsArray()
                .Select(selector: row => row.ShouldNotBeNull().AsObject())];
        foreach (string id in ids)
        {
            CampSafetyTests.Survivor(root: root, id: id)["Role"] = definitions.Camp.Jobs.Work.WorkerRole;
            string[] held = [.. RunCombatRefill.Hands.Where(predicate: slot => items.Any(predicate: item =>
                    Holds(item: item, survivorId: id, slot: slot)))];
            if (items.Any(predicate: item => Is(item: item, definition: hammer) && held.Any(predicate: slot =>
                    Holds(item: item, survivorId: id, slot: slot))))
            {
                continue;
            }

            JsonObject tool = items.FirstOrDefault(predicate: item => Is(item: item, definition: hammer)
                    && Kind(item: item) == (int)SnapshotLocationKind.Stash)
                    .ShouldNotBeNull(customMessage: "the stash has no " + hammer);
            tool["Location"] = new JsonObject
            {
                ["Kind"] = (int)SnapshotLocationKind.Equipment,
                ["TargetId"] = id,
                ["Slot"] = RunCombatRefill.Hands.Except(second: held, comparer: StringComparer.Ordinal).First(),
                ["GridId"] = null,
                ["X"] = null,
                ["Y"] = null,
                ["Rotated"] = null,
                ["Footprint"] = null,
            };
        }
    }

    /// <summary>Breaks the hammer that the survivor holds: its condition becomes 0 and it stays in the hand.</summary>
    internal static void Break(JsonObject root, string id)
    {
        RunDefinitions definitions = RunDefinitions.Default;
        JsonObject hammer = root["Inventory"].ShouldNotBeNull()["Items"].ShouldNotBeNull().AsArray()
                .Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: item => Is(item: item, definition: Hammer(definitions: definitions))
                        && RunCombatRefill.Hands.Any(predicate: slot => Holds(item: item, survivorId: id, slot: slot)));
        hammer["Condition"] = 0;
    }

    /// <summary>Gets the tool of the worker job.</summary>
    internal static string Hammer(RunDefinitions definitions)
    {
        JobSettings jobs = definitions.Camp.Jobs;
        jobs.TryGetRole(id: jobs.Work.WorkerRole, role: out JobRole? worker).ShouldBeTrue();
        return worker.ShouldNotBeNull().RequiredItems.Single();
    }

    /// <summary>
    /// Moves the first such item of the stash into a free hand and returns its id. A survivor that has a usable one
    /// keeps it and gets no second one.
    /// </summary>
    internal static long Give(FoundationSession session, string survivorId, string item)
    {
        if (session.Inventory.CarriedBy(survivorId: survivorId).FirstOrDefault(predicate: row =>
                Is(row: row, item: item) && RunCombatRefill.Usable(item: row)) is { } own)
        {
            return own.Id;
        }

        InventoryItem tool = session.Inventory.Items.Where(predicate: row => row.Location is StashCell
                && Is(row: row, item: item)).OrderBy(keySelector: row => row.Id).FirstOrDefault()
                .ShouldNotBeNull(customMessage: "the stash has no " + item);
        string hand = RunCombatRefill.Hands.FirstOrDefault(predicate: slot => session.Inventory.Equipped(
                survivorId: survivorId, slot: slot) is null)
                .ShouldNotBeNull(customMessage: survivorId + " has no free hand");
        session.TryEditInventory(edit: (inventory, _, _) => RunItemTransfer.Move(inventory: inventory,
                expected: inventory.PathTo(itemId: tool.Id), destination: new Equipment(survivorId: survivorId,
                        slot: hand))).ShouldBeTrue();
        return tool.Id;
    }

    /// <summary>
    /// Puts a finished building with full health on its site of buildings.json and returns the site id. A barracks
    /// gives the camp places, a sawmill and a workshop give their jobs places. The main building must have the level
    /// that this level needs, as in the game: raise it first with <see cref="CampRepairTests.Completed"/>.
    /// </summary>
    internal static string Building(FoundationSession session, SiteKind kind, int tier = 1)
    {
        StructureSite site = CampBuildingSites.Seeds(buildings: session.Definitions.Camp.Buildings)
                .First(predicate: row => row.kind == kind).site;
        StructureTier level = RunCampSites.TierOf(definitions: session.Definitions, kind: kind, tier: tier);
        RunCampPeople.CompletedMainTier(root: CampSafetyTests.Root(session: session)).ShouldBeGreaterThanOrEqualTo(
                expected: level.RequiredCompletedMainTier, customMessage: "the main building is too low");
        decimal health = level.MaximumHealth;
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            Drop(rows: CampSeamTests.Rows(root: root, section: "Sites", name: "Structures"), id: site.Id);
            Drop(rows: root["World"].ShouldNotBeNull()["Defenses"].ShouldNotBeNull().AsArray(), id: site.Id);
            CampOrderTests.Place(root: root, id: site.Id, kind: kind, x: site.XSubunits, tier: tier, last: tier);
            CampOrderTests.Body(root: root, id: site.Id, x: site.XSubunits, completed: true, wall: false,
                    health: health, maximum: health);
        });
        return site.Id;
    }

    private static int Kind(JsonObject item)
    {
        return item["Location"].ShouldNotBeNull()["Kind"].ShouldNotBeNull().GetValue<int>();
    }

    private static bool Is(JsonObject item, string definition)
    {
        return StringComparer.Ordinal.Equals(x: item["DefinitionId"].ShouldNotBeNull().GetValue<string>(),
                y: definition);
    }

    private static bool Holds(JsonObject item, string survivorId, string slot)
    {
        return Kind(item: item) == (int)SnapshotLocationKind.Equipment
                && StringComparer.Ordinal.Equals(x: item["Location"].ShouldNotBeNull()["TargetId"]?.GetValue<string>(),
                        y: survivorId)
                && StringComparer.Ordinal.Equals(x: item["Location"].ShouldNotBeNull()["Slot"]?.GetValue<string>(),
                        y: slot);
    }

    private static bool Is(InventoryItem row, string item)
    {
        return StringComparer.Ordinal.Equals(x: row.DefinitionId, y: item);
    }

    private static void Drop(JsonArray rows, string id)
    {
        if (rows.FirstOrDefault(predicate: row => StringComparer.Ordinal.Equals(x: row.ShouldNotBeNull()["Id"]
                .ShouldNotBeNull().GetValue<string>(), y: id)) is { } old)
        {
            _ = rows.Remove(item: old);
        }
    }
}
