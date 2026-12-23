using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the DEBUG fixtures of the campaign scenarios: the portal hit of the driver, the two start modes and the read
/// of the hidden facts, and that a release build contains none of them.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampaignFixtureTests
{
    /// <summary>Five portals are gone from the start, the first right one lives, and both stand-ins stand.</summary>
    [Fact]
    public void LastPortal_Start_KeepsOnePortal()
    {
        FoundationSession session = Start(mode: "camp-last-portal");
        RunPublication root = Root(session: session);
        foreach (CampaignPortal portal in root.Campaign.Portals)
        {
            bool lives = CampOrderTests.Same(left: portal.Id, right: Last);
            (portal.Health, portal.DestroyedAt, portal.LastDefenseAt, portal.Defenses).ShouldBe(
                    expected: (lives ? 2500 : 0, lives ? null : 0, null, 0), customMessage: portal.Id);
        }

        root.Campaign.Portals.Length.ShouldBe(expected: 6);
        root.World.SurvivorBarriers.Select(selector: barrier => barrier.Id).ShouldBe(expected: [Last]);
        root.Population.Survivors.Where(predicate: row => row.Hostile).Select(selector: row => row.Id).ShouldBe(
                expected: [RunCombatFixture.CampMelee, RunCombatFixture.CampRanged], ignoreOrder: true);
        Quiet(session: session);
        JsonElement audit = Audit(session: session);
        audit.GetProperty(propertyName: "Portals").EnumerateArray().Select(selector: row => (Text(row: row, name: "Id"),
                row.GetProperty(propertyName: "Health").GetDecimal(), row.GetProperty(propertyName: "DestroyedAt")
                        .GetRawText())).ShouldBe(expected:
                [
                    ("left.portal.1", 0, "0"), ("left.portal.2", 0, "0"), ("left.portal.3", 0, "0"),
                    (Last, 2500, "null"), ("right.portal.2", 0, "0"), ("right.portal.3", 0, "0"),
                ]);
        Count(audit: audit, name: "Waves").ShouldBe(expected: 0);
        audit.GetProperty(propertyName: "Outcome").GetProperty(propertyName: "VictoryAt").ValueKind.ShouldBe(
                expected: JsonValueKind.Null);
    }

    /// <summary>One small hit sends the defenders in its own publication. The first one comes 2,000 ms later.</summary>
    [Fact]
    public void PortalAttack_OneDamage_SendsDefendersLater()
    {
        FoundationSession session = Start(mode: "camp-last-portal");
        long revision = session.Snapshot.Revision;
        Hit(session: session, damage: 1).ShouldBe(expected: ("Accepted", false, revision + 1));
        RunPublication root = Root(session: session);
        root.Combat.PortalHits.ShouldBeEmpty();
        JsonElement audit = Audit(session: session);
        JsonElement portal = Row(audit: audit, name: "Portals", id: Last);
        portal.GetProperty(propertyName: "Health").GetDecimal().ShouldBe(expected: 2499);
        portal.GetProperty(propertyName: "LastDefenseAt").GetInt64().ShouldBe(expected: 0);
        JsonElement wave = audit.GetProperty(propertyName: "Waves").EnumerateArray().ShouldHaveSingleItem();
        Text(row: wave, name: "Id").ShouldBe(expected: "wave.defense.right.portal.1.1");
        wave.GetProperty(propertyName: "ReadyAt").GetInt64().ShouldBe(expected: 2000);
        session.Step(elapsedMilliseconds: 1999);
        Count(audit: Audit(session: session), name: "Zombies").ShouldBe(expected: 0);
        session.Step(elapsedMilliseconds: 1);
        Audit(session: session).GetProperty(propertyName: "Zombies").EnumerateArray().Select(selector: row =>
                (Text(row: row, name: "Id"), Text(row: row, name: "WaveId"))).ShouldBe(
                        expected: [("zombie-000001", "wave.defense.right.portal.1.1")]);
    }

    /// <summary>The highest damage destroys the last portal, and the same publication holds the victory.</summary>
    [Fact]
    public void PortalAttack_Lethal_WinsInTheSamePublication()
    {
        FoundationSession session = Start(mode: "camp-last-portal");
        session.Step(elapsedMilliseconds: 700);
        long revision = session.Snapshot.Revision;
        Hit(session: session, damage: 10_000).ShouldBe(expected: ("Accepted", false, revision + 1));
        RunPublication root = Root(session: session);
        root.World.SurvivorBarriers.ShouldBeEmpty();
        root.Campaign.Outcome.ShouldBe(expected: CampVictoryTests.Won(at: 700));
        root.Campaign.Waves.ShouldBeEmpty();
        JsonElement audit = Audit(session: session);
        JsonElement portal = Row(audit: audit, name: "Portals", id: Last);
        (portal.GetProperty(propertyName: "Health").GetDecimal(), portal.GetProperty(propertyName: "DestroyedAt")
                .GetInt64()).ShouldBe(expected: (0, 700));
        audit.GetProperty(propertyName: "Outcome").GetProperty(propertyName: "VictoryAt").GetInt64().ShouldBe(
                expected: 700);
    }

    /// <summary>
    /// A repeated sequence answers again and hits once, also when the first hit destroyed the portal and also after the
    /// run was saved and restored. An older sequence is stale.
    /// </summary>
    [Theory]
    [InlineData(1, "2499")]
    [InlineData(10_000, "0")]
    public void PortalAttack_SameSequence_HitsOnce(int damage, string health)
    {
        FoundationSession session = Start(mode: "camp-last-portal");
        Hit(session: session, damage: damage, sequence: 5).status.ShouldBe(expected: "Accepted");
        byte[] data = session.CaptureRunSnapshot();
        FoundationSession restored = Start(mode: "camp-last-portal");
        restored.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        foreach (FoundationSession run in new[] { session, restored })
        {
            RunPublication before = Root(session: run);
            Hit(session: run, damage: damage, sequence: 5).ShouldBe(
                    expected: ("Accepted", true, before.Snapshot.Revision));
            Hit(session: run, damage: damage, sequence: 4).ShouldBe(
                    expected: ("StaleRequest", false, before.Snapshot.Revision));
            Root(session: run).ShouldBeSameAs(expected: before);
            Row(audit: Audit(session: run), name: "Portals", id: Last).GetProperty(propertyName: "Health")
                    .GetRawText().ShouldBe(expected: health);
        }
    }

    /// <summary>
    /// The driver reads each answer of a portal hit, also a refusal, in the run action feedback. An impossible request
    /// of the older fixtures still fails.
    /// </summary>
    [Fact]
    public void PortalAttack_FromTheDriver_ShowsItsAnswer()
    {
        var room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource, fixture: "camp-siege");
        foreach ((decimal damage, string status) in new[] { (0m, "InvalidAction"), (10_000m, "Accepted"),
                (1m, "InvalidAction") })
        {
            room.Host.FixtureAction(action: Action, request: JsonSerializer.SerializeToElement(value: new
            {
                Target = Last,
                Damage = damage,
            })).ShouldBeTrue();
            (_, string kind, string answer, _) = room.Host.RunActionFeedback.ShouldNotBeNull();
            (kind, answer).ShouldBe(expected: (Action, status));
        }

        room.Host.FixtureAction(action: "fixture-structure-attack", request: JsonSerializer.SerializeToElement(
                value: new { Attacker = "nobody", Target = "main" })).ShouldBeFalse();
    }

    /// <summary>
    /// The siege camp has both first walls and the first left tower with full health, six armed warriors, all six
    /// portals and no stand-in. The host controls the first survivor. That one and the last one have no job.
    /// </summary>
    [Fact]
    public void Siege_Start_HasWallsTowerAndWarriors()
    {
        FoundationSession session = Start(mode: "camp-siege");
        RunPublication root = Root(session: session);
        root.Camp.Sites.Structures.Where(predicate: row => row.CompletedTier > 0).Select(selector: row =>
                (row.Id, row.X, row.CompletedTier, row.LastCompletedTier, row.Order is null)).ShouldBe(expected:
                [
                    ("left.tower.1", -21_000, 1, 1, true), ("left.wall.1", -25_000, 1, 1, true),
                    ("main", 0, 1, 1, true), ("right.wall.1", 25_000, 1, 1, true),
                ]);
        foreach ((string id, StructureKind kind, bool wall) in new[] { ("left.wall.1", StructureKind.Wall, true),
                ("right.wall.1", StructureKind.Wall, true), ("left.tower.1", StructureKind.Tower, false) })
        {
            decimal full = root.Definitions.Camp.Structures.Tier(kind: kind, tier: 1).MaximumHealth;
            WorldDefense body = CampOrderTests.Defense(session: session, id: id).ShouldNotBeNull();
            (body.Health, body.Maximum, body.Living, body.Completed, body.IsWall).ShouldBe(
                    expected: (full, full, true, true, wall), customMessage: id);
        }

        root.World.CampBorders.ShouldBe(expected: (-25_000, 25_000));
        root.Population.Survivors.Select(selector: row => (row.Id, row.Role, Hand(root: root, id: row.Id,
                slot: "left-hand"), Hand(root: root, id: row.Id, slot: "right-hand"))).ShouldBe(expected:
                [
                    ("survivor-01", "unassigned", "", ""), ("survivor-02", Melee, "1 IT-04", ""),
                    ("survivor-03", Melee, "1 IT-04", ""), ("survivor-04", Melee, "1 IT-04", ""),
                    ("survivor-05", Archer, "1 IT-07", "30 IT-02"), ("survivor-06", Archer, "1 IT-07", "30 IT-02"),
                    ("survivor-07", Archer, "1 IT-07", "30 IT-02"), ("survivor-08", "unassigned", "", ""),
                ]);
        root.Population.FindLease(bindingId: "local").ShouldNotBeNull().SurvivorId.ShouldBe(expected: "survivor-01");
        root.Campaign.Portals.ShouldAllBe(elementPredicate: portal => portal.DestroyedAt == null);
        Quiet(session: session);
    }

    /// <summary>The warriors share both sides evenly and walk to the posts behind the walls.</summary>
    [Fact]
    public void Siege_FirstStep_BalancesTheSides()
    {
        FoundationSession session = Start(mode: "camp-siege");
        session.Step(elapsedMilliseconds: 1);
        (string?, string?)[] sides = [.. Audit(session: session).GetProperty(propertyName: "Warriors").EnumerateArray()
                .Select(selector: row => (Text(row: row, name: "SurvivorId"), Text(row: row, name: "Side")))];
        sides.ShouldBe(expected:
        [
            ("survivor-02", "Left"), ("survivor-03", "Right"), ("survivor-04", "Left"), ("survivor-05", "Right"),
            ("survivor-06", "Left"), ("survivor-07", "Right"),
        ]);
        for (int step = 0; step < 15; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        RunPublication root = Root(session: session);
        long reach = root.Definitions.Ranges.LocalUnits * RunWorld.SubunitsPerUnit;
        foreach ((string? id, string? side) in sides)
        {
            decimal x = root.World.Origin.X + root.Population.Survivors.Single(predicate: row => CampOrderTests.Same(
                    left: row.Id, right: id)).PositionSubunitsExact;
            Math.Abs(value: x - (side is "Left" ? -22_000 : 22_000)).ShouldBeLessThanOrEqualTo(expected: reach,
                    customMessage: id);
        }
    }

    /// <summary>The stash can arm ten more warriors of each kind and pay for them and their squads.</summary>
    [Fact]
    public void Siege_Stash_ArmsTenMoreWarriors()
    {
        FoundationSession session = Start(mode: "camp-siege");
        RunInventory inventory = Root(session: session).Inventory;
        foreach ((string id, int least) in new[] { ("IT-04", 10), ("IT-07", 10), ("IT-02", 300), ("IT-01", 5000) })
        {
            RunStash.StashQuantity(inventory: inventory, definitionId: id).ShouldBeGreaterThanOrEqualTo(expected: least,
                    customMessage: id);
        }

        RunInventoryRules.IsValid(inventory: inventory, definitions: session.Definitions,
                population: session.Population).ShouldBeTrue();
    }

    /// <summary>A run with four players has the same people, items and campaign facts as the host alone.</summary>
    [Fact]
    public void Siege_OnePlayerOrFour_StartTheSame()
    {
        FoundationSession alone = Start(mode: "camp-siege");
        FoundationSession full = Start(mode: "camp-siege");
        foreach (string guest in new[] { "guest-2", "guest-3", "guest-4" })
        {
            full.AddParticipant(bindingId: guest, playerId: guest, actorId: "actor-" + guest, label: guest)
                    .ShouldBeTrue();
            full.MarkReady(bindingId: guest).ShouldBeTrue();
        }

        foreach (long duration in new long[] { 0, 1 })
        {
            alone.Step(elapsedMilliseconds: duration);
            full.Step(elapsedMilliseconds: duration);
            Audit(session: full).GetRawText().ShouldBe(expected: Audit(session: alone).GetRawText());
            full.Population.Leases.Length.ShouldBe(expected: 4);
            full.Population.Survivors.Select(selector: row => (row.Id, row.Role)).ShouldBe(
                    expected: alone.Population.Survivors.Select(selector: row => (row.Id, row.Role)));
            full.Inventory.Items.ShouldBe(expected: alone.Inventory.Items);
        }
    }

    /// <summary>Five portals that are gone from the start cause nothing: no wave, no event and no victory.</summary>
    [Fact]
    public void LastPortal_FirstSteps_StartNothing()
    {
        FoundationSession session = Start(mode: "camp-last-portal");
        foreach (long duration in new long[] { 0, 1000, 60_000 })
        {
            session.Step(elapsedMilliseconds: duration);
            Quiet(session: session);
            Audit(session: session).GetProperty(propertyName: "NextTrigger").GetInt64().ShouldBe(expected: 1);
        }
    }

    /// <summary>
    /// The stand-ins do nothing over a night and a dawn, while the real zombies beside them turn back at the same dawn.
    /// They are no zombies of a wave.
    /// </summary>
    [Fact]
    public void StandIns_NightAndDawn_StayPassive()
    {
        FoundationSession session = Start(mode: "camp");
        string before = StandIns(session: session);
        Steps(session: session, count: 3, duration: 180_000);
        Steps(session: session, count: 1, duration: 50_000);
        Steps(session: session, count: 20, duration: 1000);
        StandIns(session: session).ShouldBe(expected: before);
        Steps(session: session, count: 1, duration: 180_000);
        Steps(session: session, count: 1, duration: 90_000);
        Root(session: session).ElapsedMilliseconds.ShouldBe(expected: 880_000);
        Hit(session: session, damage: 1, portal: "right.portal.3").status.ShouldBe(expected: "Accepted");
        Steps(session: session, count: 19, duration: 1000);
        JsonElement night = Audit(session: session);
        Count(audit: night, name: "Zombies").ShouldBe(expected: 14);
        night.GetProperty(propertyName: "Zombies").EnumerateArray().ShouldAllBe(elementPredicate: row =>
                CampOrderTests.Same(left: Text(row: row, name: "Mode"), right: "Attack")
                        && CampOrderTests.Same(left: Text(row: row, name: "WaveId"),
                                right: "wave.defense.right.portal.3.1"));
        Steps(session: session, count: 1, duration: 1000);
        JsonElement dawn = Audit(session: session);
        dawn.GetProperty(propertyName: "Day").GetInt32().ShouldBe(expected: 2);
        Count(audit: dawn, name: "Zombies").ShouldBe(expected: 14);
        dawn.GetProperty(propertyName: "Zombies").EnumerateArray().ShouldAllBe(elementPredicate: row =>
                CampOrderTests.Same(left: Text(row: row, name: "Mode"), right: "Retreat"));
        Steps(session: session, count: 5, duration: 1000);
        StandIns(session: session).ShouldBe(expected: before);
        Root(session: session).Campaign.Zombies.ShouldNotContain(elementPredicate: row =>
                row.Id.StartsWith(value: "fixture.", comparisonType: StringComparison.Ordinal));
    }

    /// <summary>Both start modes can be saved at the start and with a portal hit, a wave and zombies.</summary>
    [Theory]
    [InlineData("camp-last-portal")]
    [InlineData("camp-siege")]
    public void Fixtures_RestoredSnapshot_IsTheSame(string mode)
    {
        FoundationSession session = Start(mode: mode);
        foreach (long duration in new long[] { 0, 3000 })
        {
            if (duration > 0)
            {
                Hit(session: session, damage: 7).status.ShouldBe(expected: "Accepted");
                session.Step(elapsedMilliseconds: duration);
                Count(audit: Audit(session: session), name: "Zombies").ShouldBe(expected: 1);
            }

            byte[] data = session.CaptureRunSnapshot();
            FoundationSession restored = Start(mode: mode);
            restored.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
            restored.CaptureRunSnapshot().ShouldBe(expected: data);
            Audit(session: restored).GetRawText().ShouldBe(expected: Audit(session: session).GetRawText());
        }
    }

    private const string Last = "right.portal.1";
    private const string Melee = "melee-warrior";
    private const string Archer = "warrior-archer";
    private const string Action = "fixture-portal-attack";

    private static FoundationSession Start(string mode)
    {
        return FoundationSession.CreateFromResources(sessionId: "scenario", playerId: "host", actorId: "actor",
                read: SurvivorsLoadTests.Resource, fixture: mode);
    }

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }

    private static (string status, bool replayed, long revision) Hit(FoundationSession session, decimal damage,
            long sequence = 1, string portal = Last)
    {
        return Dispatch(session: session, request: JsonSerializer.SerializeToElement(value: new
        {
            Target = portal,
            Damage = damage,
        }), sequence: sequence);
    }

    private static (string status, bool replayed, long revision) Dispatch(FoundationSession session,
            JsonElement request, long sequence)
    {
        return session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                key: (RunCombatFixture.Owner, 1, sequence), kind: Action, request: request);
    }

    /// <summary>Checks that the campaign has started nothing: no wave, no zombie, no order, no event, no end.</summary>
    private static void Quiet(FoundationSession session)
    {
        RunPublication root = Root(session: session);
        root.Campaign.Waves.ShouldBeEmpty();
        root.Campaign.Zombies.ShouldBeEmpty();
        root.Campaign.Orders.ShouldBeEmpty();
        root.Campaign.Outcome.ShouldBe(expected: CampaignOutcome.Open);
        root.Camp.Events.ShouldBeEmpty();
    }

    /// <summary>Gives quantity and kind of the item in a hand, or an empty text.</summary>
    private static string Hand(RunPublication root, string id, string slot)
    {
        InventoryItem? item = root.Inventory.Equipped(survivorId: id, slot: slot);
        return item is null ? "" : FormattableString.Invariant(formattable: $"{item.Quantity} {item.DefinitionId}");
    }

    /// <summary>Writes everything about both stand-ins: the whole row, the contact and all their items.</summary>
    private static string StandIns(FoundationSession session)
    {
        RunPublication root = Root(session: session);
        string[] ids = [RunCombatFixture.CampMelee, RunCombatFixture.CampRanged];
        return string.Join(separator: '\n', values: ids.Select(selector: id =>
        {
            RunSurvivor body = root.Population.Survivors.Single(predicate: row => CampOrderTests.Same(left: row.Id,
                    right: id));
            WorldHostile contact = root.World.Hostiles.Single(predicate: row => CampOrderTests.Same(left: row.Id,
                    right: id));
            return body + " " + contact + " " + string.Join(separator: ' ', values: root.Inventory.CarriedBy(
                    survivorId: id));
        }));
    }

    private static void Steps(FoundationSession session, int count, long duration)
    {
        for (int step = 0; step < count; step++)
        {
            session.Step(elapsedMilliseconds: duration);
        }
    }

    private static JsonElement Audit(FoundationSession session)
    {
        return session.ReadCampaignAudit().ShouldNotBeNull();
    }

    private static JsonElement Row(JsonElement audit, string name, string id)
    {
        return audit.GetProperty(propertyName: name).EnumerateArray().Single(predicate: row =>
                CampOrderTests.Same(left: Text(row: row, name: "Id"), right: id));
    }

    private static int Count(JsonElement audit, string name)
    {
        return audit.GetProperty(propertyName: name).GetArrayLength();
    }

    private static string? Text(JsonElement row, string name)
    {
        return CampOrderTests.Text(row: row, name: name);
    }
}
