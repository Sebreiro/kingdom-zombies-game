using System;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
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
    /// every item that the job requires in a hand, taken from the stash. A job with a bow gets no arrows here.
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
    /// gives the camp places, a sawmill and a workshop give their jobs places. For the main building use
    /// <see cref="CampRecruitTests.MainTier"/>.
    /// </summary>
    internal static string Building(FoundationSession session, SiteKind kind, int tier = 1)
    {
        StructureSite site = CampBuildingSites.Seeds(buildings: session.Definitions.Camp.Buildings)
                .First(predicate: row => row.kind == kind).site;
        decimal health = RunCampSites.TierOf(definitions: session.Definitions, kind: kind, tier: tier).MaximumHealth;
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
