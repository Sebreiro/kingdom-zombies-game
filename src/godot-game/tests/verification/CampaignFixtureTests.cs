using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Session;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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
    /// A host without a living survivor gets the answer of a lost control to each hit that shows its refusal, so the
    /// request of a driver ends. The other fixture actions still fail.
    /// </summary>
    [Fact]
    public void Hits_HostWithoutASurvivor_AnswerAccessLost()
    {
        var room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource, fixture: "camp-siege");
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        CampDefeatTests.Slay(session: session, victims: [room.Host.LocalRunControl.ShouldNotBeNull().survivorId]);
        room.Host.LocalRunControl.ShouldNotBeNull().generation.ShouldBe(expected: 0);
        RunPublication before = Root(session: session);
        long sequence = room.Host.Requests.Sequence;
        foreach (string action in new[] { Action, "fixture-structure-attack" })
        {
            room.Host.FixtureAction(action: action, request: JsonSerializer.SerializeToElement(value: new
            {
                Target = Last,
                Damage = 1m,
            })).ShouldBeTrue(customMessage: action);
            room.Host.RunActionFeedback.ShouldBe(expected: (++sequence, action, "AccessLost", false));
        }

        room.Host.FixtureAction(action: "fixture-attack", request: JsonSerializer.SerializeToElement(value: new
        {
            Target = Last,
        })).ShouldBeFalse();
        Root(session: session).ShouldBeSameAs(expected: before);
    }

    /// <summary>
    /// The siege camp has both first walls, the first left tower and the last barracks with full health, eight people
    /// with six armed warriors on 36 places, all six portals and no stand-in. The host controls the first survivor.
    /// That one and the last one have no job.
    /// </summary>
    [Fact]
    public void Siege_Start_HasWallsTowerAndWarriors()
    {
        FoundationSession session = Start(mode: "camp-siege");
        RunPublication root = Root(session: session);
        root.Camp.Sites.Structures.Where(predicate: row => row.CompletedTier > 0).Select(selector: row =>
                (row.Id, row.X, row.CompletedTier, row.LastCompletedTier, row.Order is null)).ShouldBe(expected:
                [
                    ("left.barracks.1", -6_700, 3, 3, true), ("left.tower.1", -21_000, 1, 1, true),
                    ("left.wall.1", -25_000, 1, 1, true), ("main", 0, 1, 1, true),
                    ("right.wall.1", 25_000, 1, 1, true),
                ]);
        foreach ((string id, SiteKind kind, int tier, bool wall) in new[]
        {
            ("left.wall.1", SiteKind.Wall, 1, true), ("right.wall.1", SiteKind.Wall, 1, true),
            ("left.tower.1", SiteKind.Tower, 1, false), ("left.barracks.1", SiteKind.Barracks, 3, false),
        })
        {
            decimal full = RunCampSites.TierOf(definitions: root.Definitions, kind: kind, tier: tier).MaximumHealth;
            WorldDefense body = CampOrderTests.Defense(session: session, id: id).ShouldNotBeNull();
            (body.Health, body.Maximum, body.Living, body.Completed, body.IsWall).ShouldBe(
                    expected: (full, full, true, true, wall), customMessage: id);
        }

        CampBuildingSites.Places(root: root).ShouldBe(expected: 36);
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

    /// <summary>
    /// The warriors share both sides evenly and walk to the posts behind the walls. The stash has nothing for them, so
    /// nobody leaves its post again.
    /// </summary>
    [Fact]
    public void Siege_FirstStep_BalancesTheSides()
    {
        FoundationSession session = Start(mode: "camp-siege");
        CampRolesTests.NothingForAGuard(session: session);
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

    /// <summary>
    /// The stash has ten more clubs, bows, full arrow stacks and full money stacks than a usual start. It can arm ten
    /// more warriors of each kind and pay for them and for squads.
    /// </summary>
    [Fact]
    public void Siege_Stash_ArmsTenMoreWarriors()
    {
        FoundationSession session = Start(mode: "camp-siege");
        RunInventory inventory = Root(session: session).Inventory;
        RunInventory usual = Root(session: Start(mode: "camp")).Inventory;
        foreach ((string id, int more) in new[] { ("IT-04", 10), ("IT-07", 10), ("IT-02", 300), ("IT-01", 5000) })
        {
            RunStash.StashQuantity(inventory: inventory, definitionId: id).ShouldBe(expected: more
                    + RunStash.StashQuantity(inventory: usual, definitionId: id), customMessage: id);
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
        ImmutableArray<object> before = StandIns(session: session);
        before.Length.ShouldBeGreaterThan(expected: 5);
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

    /// <summary>
    /// Each wrong request has its answer and changes nothing, neither the run nor its receipts. The same sequence is
    /// free afterwards.
    /// </summary>
    [Theory]
    [InlineData("ordinary", Good, "AccessLost")]
    [InlineData("ordinary", "[]", "AccessLost")]
    [InlineData("guest", Good, "AccessLost")]
    [InlineData("zero", Good, "AccessLost")]
    [InlineData("negative", Good, "AccessLost")]
    [InlineData("life", Good, "Unavailable")]
    [InlineData("life", "[]", "Unavailable")]
    [InlineData("camp", "{}", "InvalidAction")]
    [InlineData("camp", "[]", "InvalidAction")]
    [InlineData("camp", """{"Damage":1}""", "InvalidAction")]
    [InlineData("camp", """{"Target":"@","Target":"@","Damage":1}""", "InvalidAction")]
    [InlineData("camp", """{"Target":7,"Damage":1}""", "InvalidAction")]
    [InlineData("camp", """{"Target":null,"Damage":1}""", "InvalidAction")]
    [InlineData("camp", """{"target":"@","Damage":1}""", "InvalidAction")]
    [InlineData("camp", """{"Target":"@"}""", "InvalidAction")]
    [InlineData("camp", """{"Target":"@","Damage":1,"Damage":1}""", "InvalidAction")]
    [InlineData("camp", """{"Target":"@","Damage":"1"}""", "InvalidAction")]
    [InlineData("camp", """{"Target":"@","Damage":0}""", "InvalidAction")]
    [InlineData("camp", """{"Target":"@","Damage":-1}""", "InvalidAction")]
    [InlineData("camp", """{"Target":"@","Damage":10001}""", "InvalidAction")]
    [InlineData("camp", """{"Target":"@","Damage":10000.5}""", "InvalidAction")]
    [InlineData("camp", """{"Target":"@","Damage":1e40}""", "InvalidAction")]
    [InlineData("camp", """{"Target":"right.portal.4","Damage":1}""", "InvalidAction")]
    [InlineData("camp", """{"Target":"main","Damage":1}""", "InvalidAction")]
    [InlineData("camp", """{"Target":"right.portal.2","Damage":1}""", "InvalidAction")]
    public void PortalAttack_Refused_ChangesNothing(string who, string text, string answer)
    {
        FoundationSession session = Start(mode: who switch
        {
            "ordinary" => null,
            "life" => "life",
            _ => "camp-last-portal",
        });
        (string binding, string survivor) = ("local", RunCombatFixture.Owner);
        if (who is "guest")
        {
            SurvivorsDeathTests.Remember(session: session, player: "guest-2", survivor: "survivor-02");
            session.AddParticipant(bindingId: "guest-2", playerId: "guest-2", actorId: "actor-2", label: "Guest")
                    .ShouldBeTrue();
            session.MarkReady(bindingId: "guest-2").ShouldBeTrue();
            (binding, survivor) = ("guest-2", "survivor-02");
        }

        using var document = JsonDocument.Parse(json: text.Replace(oldValue: "@", newValue: Last,
                comparisonType: StringComparison.Ordinal));
        RunPublication before = Root(session: session);
        byte[] saved = session.CaptureRunSnapshot();
        if (who is "zero" or "negative")
        {
            CampCombatFixture.TriggerPortal(session: session, root: before, controller: SurvivorsMeleeTests.Control(),
                    sequence: who is "zero" ? 0 : -1, request: document.RootElement).ShouldBe(
                            expected: (answer, false));
        }
        else
        {
            long epoch = before.Population.FindLease(bindingId: binding).ShouldNotBeNull().Generation;
            session.DispatchRunAction(identity: (session.Snapshot.SessionId, binding, who is "guest" ? "guest-2"
                    : "host"), key: (survivor, epoch, 1), kind: Action, request: document.RootElement).ShouldBe(
                            expected: (answer, false, before.Snapshot.Revision));
        }

        Root(session: session).ShouldBeSameAs(expected: before);
        session.CaptureRunSnapshot().ShouldBe(expected: saved);
        if (who is not ("ordinary" or "life"))
        {
            Hit(session: session, damage: 1).ShouldBe(expected: ("Accepted", false, before.Snapshot.Revision + 1));
        }
    }

    /// <summary>The damage may be any decimal up to the limit. Other members of the request do not count.</summary>
    [Fact]
    public void PortalAttack_SmallPartOfDamage_IsExact()
    {
        FoundationSession session = Start(mode: "camp");
        using var document = JsonDocument.Parse(json: """
                {"action":"fixture-portal-attack","sequence":9,"Target":"right.portal.1","Damage":0.25,"nonce":"n"}
                """);
        Dispatch(session: session, request: document.RootElement, sequence: 1).status.ShouldBe(expected: "Accepted");
        PortalDefenseTests.Portal(root: Root(session: session), id: Last).Health.ShouldBe(expected: 2499.75m);
    }

    /// <summary>A lost run takes no hit any more.</summary>
    [Fact]
    public void PortalAttack_EndedRun_IsRefused()
    {
        FoundationSession session = Start(mode: "camp-last-portal");
        CampDefeatTests.Batter(session: session, health: 0);
        RunPublication lost = Root(session: session);
        lost.Campaign.Ended.ShouldBeTrue();
        Hit(session: session, damage: 10_000).ShouldBe(expected: ("AccessLost", false, lost.Snapshot.Revision));
        CampCombatFixture.TriggerPortal(session: session, root: lost, controller: SurvivorsMeleeTests.Control(),
                sequence: 2, request: JsonSerializer.SerializeToElement(value: new { Target = Last, Damage = 1 }))
                .ShouldBe(expected: ("AccessLost", false));
        Root(session: session).ShouldBeSameAs(expected: lost);
        Audit(session: session).GetProperty(propertyName: "Outcome").GetProperty(propertyName: "MainDestroyed")
                .GetBoolean().ShouldBeTrue();
    }

    /// <summary>
    /// A run can end between the last look of the driver and its next arrow. The driver then reads the refusal like
    /// any answer.
    /// </summary>
    [Fact]
    public void StructureAttack_EndedRun_ShowsItsAnswer()
    {
        var room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource, fixture: "camp-last-portal");
        CampDefeatTests.Batter(session: room.Host.Session.ShouldNotBeNull(), health: 0);
        room.Host.FixtureAction(action: "fixture-structure-attack", request: JsonSerializer.SerializeToElement(
                value: new { Attacker = "fixture.camp.ranged", Target = "main" })).ShouldBeTrue();
        (_, _, string answer, _) = room.Host.RunActionFeedback.ShouldNotBeNull();
        answer.ShouldBe(expected: "AccessLost");
    }

    /// <summary>Two reads give the same text and keep the run as it is. A closed session gives nothing.</summary>
    [Fact]
    public void Audit_Read_ChangesNothing()
    {
        FoundationSession session = Start(mode: "camp-siege");
        Hit(session: session, damage: 1).status.ShouldBe(expected: "Accepted");
        session.Step(elapsedMilliseconds: 4000);
        RunPublication before = Root(session: session);
        byte[] saved = session.CaptureRunSnapshot();
        string first = Audit(session: session).GetRawText();
        Audit(session: session).GetRawText().ShouldBe(expected: first);
        Root(session: session).ShouldBeSameAs(expected: before);
        session.CaptureRunSnapshot().ShouldBe(expected: saved);
        session.Close();
        session.ReadCampaignAudit().ShouldBeNull();
    }

    /// <summary>
    /// A run with one wave, one zombie and one order gives each value of the state under the names that the drivers
    /// read.
    /// </summary>
    [Fact]
    public void Audit_EachMember_MatchesTheState()
    {
        FoundationSession session = BeforeDawn();
        RunPublication root = Root(session: session);
        JsonElement audit = Audit(session: session);
        Names(row: audit).ShouldBe(expected: "Elapsed Day Secret RuntimeContract NextTrigger LastZombie LastOrder"
                + " LastMark Waves Zombies People StashFunds Portals PortalHits Explored Warriors Orders Outcome");
        (audit.GetProperty(propertyName: "Elapsed").GetInt64(), audit.GetProperty(propertyName: "Day").GetInt32(),
                Text(row: audit, name: "Secret"), Text(row: audit, name: "RuntimeContract"),
                audit.GetProperty(propertyName: "NextTrigger").GetInt64(), audit.GetProperty(propertyName: "LastZombie")
                        .GetInt64(), audit.GetProperty(propertyName: "LastOrder").GetInt64(),
                audit.GetProperty(propertyName: "LastMark").GetInt64()).ShouldBe(expected: (898_500, 1,
                        root.Campaign.Secret, root.Campaign.RuntimeContract, 2, 1, 1, 44));
        Json(audit: audit, name: "Waves").ShouldBe(expected: """
                [{"Id":"wave.defense.right.portal.1.1","Kind":"Defense","SourceId":"right.portal.1","Trigger":1,
                "TriggeredAt":896500,"ReadyAt":898500,"StartedAt":898500,"Released":1,"Inputs":{"Stage":0,"Count":6,
                "WindowMs":10000,"Weights":[75,20,0,0,0,5,0],"Quality":"Q0"}}]
                """.ReplaceLineEndings(replacementText: ""));
        Json(audit: audit, name: "Orders").ShouldBe(expected: """
                [{"Id":"assault.left.1","Side":"Left","PortalId":"left.portal.1","Phase":"Outbound",
                "Members":["survivor-02","survivor-04"],"Payer":"survivor-01","StartedAt":890000}]
                """.ReplaceLineEndings(replacementText: ""));
        Json(audit: audit, name: "Explored").ShouldBe(expected: """[{"From":-32000,"To":124000}]""");
        Json(audit: audit, name: "Warriors").ShouldStartWith(expected: """
                [{"SurvivorId":"survivor-02","Side":"Left"},{"SurvivorId":"survivor-03","Side":"Right"},
                """);
        Json(audit: audit, name: "PortalHits").ShouldBe(expected: "[]");
        Json(audit: audit, name: "Outcome").ShouldBe(expected: """
                {"VictoryAt":null,"VictoryDay":null,"Dismissed":false,"DefeatAt":null,"DefeatDay":null,
                "MainDestroyed":false,"NoSurvivors":false}
                """.ReplaceLineEndings(replacementText: ""));
        audit.GetProperty(propertyName: "Portals").EnumerateArray().Select(selector: row => row.GetRawText()).ShouldBe(
                expected:
                [
                    Whole(id: "left.portal.1", x: -100_000, health: 2500),
                    Whole(id: "left.portal.2", x: -190_000, health: 5000),
                    Whole(id: "left.portal.3", x: -280_000, health: 8000),
                    PortalRow(id: Last, x: 100_000, health: 2499, maximum: 2500, defense: "896500", defenses: 1),
                    Whole(id: "right.portal.2", x: 190_000, health: 5000),
                    Whole(id: "right.portal.3", x: 280_000, health: 8000),
                ]);
        CheckZombie(root: root, row: audit.GetProperty(propertyName: "Zombies").EnumerateArray()
                .ShouldHaveSingleItem());
        CheckPeople(root: root, rows: audit.GetProperty(propertyName: "People"));
        audit.GetProperty(propertyName: "StashFunds").GetInt32().ShouldBe(expected: 7000);
    }

    /// <summary>At dawn a zombie turns back. Its row is gone when it has left, and that is no death.</summary>
    [Fact]
    public void Audit_ZombieThatLeft_HasNoRow()
    {
        FoundationSession session = BeforeDawn();
        session.Step(elapsedMilliseconds: 1500);
        JsonElement turned = Row(audit: Audit(session: session), name: "Zombies", id: "zombie-000001");
        (Text(row: turned, name: "Mode"), Text(row: turned, name: "DestinationId")).ShouldBe(
                expected: ("Retreat", Last));
        Steps(session: session, count: 5, duration: 1000);
        JsonElement morning = Audit(session: session);
        morning.GetProperty(propertyName: "Day").GetInt32().ShouldBe(expected: 2);
        morning.GetProperty(propertyName: "LastZombie").GetInt64().ShouldBeGreaterThan(expected: 1);
        Json(audit: morning, name: "Zombies").ShouldNotContain(expected: "zombie-000001");
        Root(session: session).Loot.Deaths.ShouldBeEmpty();
    }

    /// <summary>A dead zombie keeps its record while its corpse lies there. The audit does not name it.</summary>
    [Fact]
    public void Audit_DeadZombie_HasNoRow()
    {
        FoundationSession session = BeforeDawn();
        const string Id = "zombie-000001";
        decimal place = Root(session: session).Population.Survivors.Single(predicate: row => CampOrderTests.Same(
                left: row.Id, right: Id)).PositionSubunitsExact;
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: "survivor-03", x: place - 500);
            CampSafetyTests.Survivor(root: root, id: "survivor-03")["Facing"] = 1;
        });
        session.TryUpdateVitals(survivorId: Id, health: 1, stamina: 100).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: "survivor-03", sequence: 1).Hits.ShouldHaveSingleItem().Lethal
                .ShouldBeTrue();
        Root(session: session).Campaign.Zombies.ShouldHaveSingleItem().Id.ShouldBe(expected: Id);
        Count(audit: Audit(session: session), name: "Zombies").ShouldBe(expected: 0);
    }

    /// <summary>
    /// An arrow that meets a portal is listed in this publication only, with its source and the damage that the portal
    /// lost: the last 5 health. A blow by hand is not listed.
    /// </summary>
    [Fact]
    public void Audit_PortalArrow_IsListedInItsPublication()
    {
        FoundationSession session = CampVictoryTests.Ready();
        CampVictoryTests.Shoot(session: session);
        Json(audit: Audit(session: session), name: "PortalHits").ShouldBe(expected: "[]");
        session.Step(elapsedMilliseconds: 200);
        JsonElement hit = Audit(session: session).GetProperty(propertyName: "PortalHits").EnumerateArray()
                .ShouldHaveSingleItem();
        Names(row: hit).ShouldBe(expected: "SourceId TargetId At Damage");
        (Text(row: hit, name: "SourceId"), Text(row: hit, name: "TargetId"), hit.GetProperty(propertyName: "Damage")
                .GetDecimal()).ShouldBe(expected: ("survivor-02", Last, 5));
        hit.GetProperty(propertyName: "At").GetDecimal().ShouldBeInRange(from: 1, to: 200);
        session.Step(elapsedMilliseconds: 1);
        Json(audit: Audit(session: session), name: "PortalHits").ShouldBe(expected: "[]");

        FoundationSession blow = CampVictoryTests.Ready();
        CampVictoryTests.Destroy(session: blow);
        Json(audit: Audit(session: blow), name: "PortalHits").ShouldBe(expected: "[]");
    }

    /// <summary>
    /// The host has every hidden fact in its audit. No packet to a guest and none of its views has one of them, also
    /// not after the host used the fixture on portals that nobody has seen.
    /// </summary>
    [Fact]
    public void Audit_Facts_NeverReachAGuest()
    {
        var room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource, fixture: "camp-siege");
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession host = room.Host.Session.ShouldNotBeNull();
        foreach (string portal in new[] { "left.portal.2", "right.portal.3" })
        {
            room.Host.FixtureAction(action: Action, request: JsonSerializer.SerializeToElement(value: new
            {
                Target = portal,
                Damage = portal is "left.portal.2" ? 10_000 : 1,
            })).ShouldBeTrue();
            room.Host.RunActionFeedback.ShouldNotBeNull().status.ShouldBe(expected: "Accepted");
        }

        for (int pulse = 0; pulse < 8; pulse++)
        {
            guest.Update(elapsedMilliseconds: 500);
            room.Exchange(sender: 2, guest: guest, elapsed: 500);
        }

        FoundationRunReadback view = guest.ReadRunRender().ShouldNotBeNull();
        string sent = string.Join(separator: '\n', values: room.History.Select(selector: packet =>
                Encoding.UTF8.GetString(bytes: packet.Payload)).Concat(second: view.Views.Values.SelectMany(
                        selector: part => part.Rows.Append(element: part.Header)).Select(selector: row =>
                                row.GetRawText())).Append(element: view.World.ShouldNotBeNull().GetRawText()));
        sent.ShouldContain(expected: "\"Rallies\"");
        string known = Audit(session: host).GetRawText();
        foreach (string secret in new[] { "\"Secret\"", "\"Waves\"", "\"NextTrigger\"", "\"Warriors\"",
                "zombie-000001", "wave.", "left.portal.1", "left.portal.2", "left.portal.3", "right.portal.1",
                "right.portal.2", "right.portal.3" })
        {
            known.Contains(value: secret, comparisonType: StringComparison.Ordinal).ShouldBeTrue(customMessage: secret);
            sent.Contains(value: secret, comparisonType: StringComparison.OrdinalIgnoreCase).ShouldBeFalse(
                    customMessage: secret);
        }
    }

    /// <summary>A guest can really send the hit. The host reads the packet, refuses it and changes nothing.</summary>
    [Fact]
    public void PortalAttack_FromGuest_TravelsAndIsRefused()
    {
        var room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource, fixture: "camp");
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession host = room.Host.Session.ShouldNotBeNull();
        string before = Json(audit: Audit(session: host), name: "Portals");
        using var request = JsonDocument.Parse(json: Good.Replace(oldValue: "@", newValue: Last,
                comparisonType: StringComparison.Ordinal));
        guest.FixtureAction(action: Action, request: request.RootElement).ShouldBeTrue();
        guest.RunActionFeedback.ShouldBeNull();
        room.Exchange(sender: 2, guest: guest);
        (_, string kind, string status, bool replayed) = guest.RunActionFeedback.ShouldNotBeNull();
        (kind, status, replayed).ShouldBe(expected: (Action, "AccessLost", false));
        guest.FixtureAction(action: "fixture-step", request: request.RootElement).ShouldBeFalse();
        Json(audit: Audit(session: host), name: "Portals").ShouldBe(expected: before);
    }

    /// <summary>The driver moves the time of a run that no fixture started, for example of a loaded one.</summary>
    [Fact]
    public void FixtureStep_RunWithoutAFixture_MovesTheHostTime()
    {
        var room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        room.Host.FixtureName.ShouldBeNull();
        long before = Root(session: session).ElapsedMilliseconds;
        StepByDriver(host: room.Host, elapsed: 1000).ShouldBeTrue();
        Root(session: session).ElapsedMilliseconds.ShouldBe(expected: before + 1000);
    }

    /// <summary>One step takes at least 1 ms and at most three minutes, also in a run without a fixture.</summary>
    [Fact]
    public void FixtureStep_Limits_AreKept()
    {
        var room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        long before = Root(session: session).ElapsedMilliseconds;
        foreach (long refused in new[] { 0L, 180_001L })
        {
            StepByDriver(host: room.Host, elapsed: refused).ShouldBeFalse(customMessage: refused.ToString(
                    provider: CultureInfo.InvariantCulture));
            Root(session: session).ElapsedMilliseconds.ShouldBe(expected: before);
        }

        StepByDriver(host: room.Host, elapsed: 180_000).ShouldBeTrue();
        Root(session: session).ElapsedMilliseconds.ShouldBe(expected: before + 180_000);
    }

    /// <summary>
    /// The hits of the fixtures stay closed in a run without one, although the same run takes a step. They change
    /// nothing and answer nothing.
    /// </summary>
    [Fact]
    public void FixtureHits_RunWithoutAFixture_AreRefused()
    {
        var room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        StepByDriver(host: room.Host, elapsed: 1000).ShouldBeTrue();
        RunPublication before = Root(session: session);
        long sequence = room.Host.Requests.Sequence;
        foreach (string action in new[] { "fixture-attack", "fixture-structure-attack", Action })
        {
            room.Host.FixtureAction(action: action, request: JsonSerializer.SerializeToElement(value: new
            {
                Attacker = "nobody",
                Target = Last,
                Damage = 1m,
            })).ShouldBeFalse(customMessage: action);
        }

        room.Host.Requests.Sequence.ShouldBe(expected: sequence);
        room.Host.RunActionFeedback.ShouldBeNull();
        Root(session: session).ShouldBeSameAs(expected: before);
    }

    /// <summary>
    /// A release build has no DEBUG symbol. Without it no token of the core and of the game names a fixture or the
    /// audit. With it the same search finds each name, so the search can fail. Comments and disabled code are no
    /// tokens, and the files that the project leaves out do not count.
    /// </summary>
    [Fact]
    public void ReleaseBuild_HasNoFixtureAndNoAudit()
    {
        Named(debug: false).ShouldBeEmpty();
        Named(debug: true).ShouldBe(expected: _testOnly, ignoreOrder: true);
    }

    /// <summary>
    /// The project leaves six files out of a release build. No other code of such a build names them, or it does
    /// not compile. Only the files that have one of the names in their text are parsed, as in the test before.
    /// </summary>
    [Fact]
    public void ReleaseBuild_NamesNoFileThatIsLeftOut()
    {
        string[] names = _leftOut;
        string project = File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/KingdomZombies.csproj"));
        names.ShouldAllBe(elementPredicate: name => project.Contains(
                value: "foundation/automation/" + name + ".cs", comparisonType: StringComparison.Ordinal));
        string[] texts = [.. RuntimeSources.Files(project: "game", folder: "").Where(predicate: file => !names.Contains(
                value: Path.GetFileNameWithoutExtension(path: file))).Select(selector: file => File.ReadAllText(
                        path: Path.Combine(path1: ProofProtocol.Root, path2: file))).Where(predicate: text =>
                                names.Any(predicate: text.Contains))];
        Tokens(texts: texts, debug: false).Intersect(second: names, comparer: StringComparer.Ordinal).ShouldBeEmpty();
        Tokens(texts: texts, debug: true).Contains(item: names[0]).ShouldBeTrue();
    }

    private const string Last = "right.portal.1";
    private const string Melee = "melee-warrior";
    private const string Archer = "warrior-archer";
    private const string Action = "fixture-portal-attack";
    private const string Good = """{"Target":"@","Damage":1}""";

    /// <summary>The files that the project leaves out of a release build.</summary>
    private static readonly string[] _leftOut = ["FoundationAutomation", "FoundationNativeRegression",
        "ConnectionRegression", "JoinRegression", "LookRegression", "ScreenRegression"];

    /// <summary>Everything that a release build must not contain. A new test-only name joins this list.</summary>
    private static readonly string[] _testOnly =
    [
        "ReadCampaignAudit", "CampaignAudit", "fixture-portal-attack", "camp-last-portal", "camp-siege",
        "RunCombatFixture", "CampCombatFixture", "FightFixture", "CampaignAuditFile", "campaign-continue",
        "ContinueAfterVictory", "DeliverCampaign", "WriteAudit", "StashFunds", "ClickControl", "click-control",
        "SaveHold", "save.hold", "KZ_PROFILE_ROOT",
    ];

    private static bool StepByDriver(FoundationCoordinator host, long elapsed)
    {
        return host.FixtureAction(action: "fixture-step", request: JsonSerializer.SerializeToElement(value: new
        {
            Elapsed = elapsed,
        }));
    }

    private static FoundationSession Start(string? mode)
    {
        return FoundationSession.CreateFromResources(sessionId: "scenario", playerId: "host", actorId: "actor",
                secret: "scenario", read: SurvivorsLoadTests.Resource, fixture: mode);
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

    /// <summary>Gives a siege 1,500 ms before the dawn, with an order, an explored part and one defender.</summary>
    private static FoundationSession BeforeDawn()
    {
        FoundationSession session = Start(mode: "camp-siege");
        ZombieRetreatTests.SetClock(session: session, at: 896_500);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            JsonObject campaign = CampaignRootTests.Section(root: root);
            campaign["LastOrder"] = 1;
            campaign["LastMark"] = 44;
            campaign["Explored"] = JsonNode.Parse(json: """[{"From":-32000,"To":124000}]""");
            campaign["Orders"] = JsonNode.Parse(json: """
                    [{"Id":"assault.left.1","Side":0,"PortalId":"left.portal.1","Phase":0,
                    "Members":["survivor-02","survivor-04"],"Payer":"survivor-01","StartedAt":890000}]
                    """);
        });
        Hit(session: session, damage: 1).status.ShouldBe(expected: "Accepted");
        session.Step(elapsedMilliseconds: 2000);
        return session;
    }

    /// <summary>
    /// Lists the test-only names that are left in the code of a build with or without DEBUG. It parses only the files
    /// that have one of the names in their text, because no other file can have it as a token.
    /// </summary>
    private static string[] Named(bool debug)
    {
        string[] texts = [.. RuntimeSources.Files(project: "core", folder: "").Concat(second: RuntimeSources.Files(
                project: "game", folder: "")).Where(predicate: file => debug || !_leftOut.Contains(
                        value: Path.GetFileNameWithoutExtension(path: file), comparer: StringComparer.Ordinal)).Select(
                                selector: file => File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                                        path2: file))).Where(predicate: text => _testOnly.Any(
                                                predicate: text.Contains))];
        HashSet<string> tokens = Tokens(texts: texts, debug: debug);
        return [.. _testOnly.Where(predicate: tokens.Contains)];
    }

    private static HashSet<string> Tokens(string[] texts, bool debug)
    {
        CSharpParseOptions options = CSharpParseOptions.Default.WithPreprocessorSymbols(
                preprocessorSymbols: debug ? ImmutableArray.Create(item: "DEBUG") : []);
        return texts.SelectMany(selector: text => CSharpSyntaxTree.ParseText(text: text, options: options)
                .GetRoot().DescendantTokens()).Select(selector: token => token.ValueText)
                .ToHashSet(comparer: StringComparer.Ordinal);
    }

    /// <summary>Compares the row of the only zombie with its record, its body and its items.</summary>
    private static void CheckZombie(RunPublication root, JsonElement row)
    {
        ZombieRecord record = root.Campaign.Zombies.ShouldHaveSingleItem();
        RunSurvivor body = root.Population.Survivors.Single(predicate: survivor => CampOrderTests.Same(
                left: survivor.Id, right: record.Id));
        Names(row: row).ShouldBe(expected: "Id Archetype WaveId SourceId Mode DestinationId TargetId X Pushed Hits"
                + " Strike Health Maximum Items");
        (Text(row: row, name: "Id"), Text(row: row, name: "Archetype"), Text(row: row, name: "WaveId"),
                Text(row: row, name: "SourceId"), Text(row: row, name: "Mode"), Text(row: row, name: "TargetId"))
                .ShouldBe(expected: ("zombie-000001", body.Role, "wave.defense.right.portal.1.1", Last, "Attack",
                        record.TargetId));
        row.GetProperty(propertyName: "DestinationId").ValueKind.ShouldBe(expected: JsonValueKind.Null);
        row.GetProperty(propertyName: "Strike").ValueKind.ShouldBe(expected: JsonValueKind.Null);
        row.GetProperty(propertyName: "Pushed").GetDecimal().ShouldBe(expected: body.PushedSubunits);
        row.GetProperty(propertyName: "Hits").GetInt32().ShouldBe(expected: body.Hits);
        decimal full = root.Definitions.Campaign.Zombies.Archetypes[key: body.Role].Health;
        (row.GetProperty(propertyName: "X").GetDecimal(), row.GetProperty(propertyName: "Health").GetDecimal(),
                row.GetProperty(propertyName: "Maximum").GetDecimal()).ShouldBe(expected: (root.World.Origin.X
                        + body.PositionSubunitsExact, body.Health, full));
        root.Inventory.CarriedBy(survivorId: body.Id).ShouldContain(elementPredicate: item =>
                item.Location is ContainerCell);
        CheckItems(root: root, row: row, id: body.Id);
    }

    /// <summary>The living people are listed with their health and gear, and no zombie is among them.</summary>
    private static void CheckPeople(RunPublication root, JsonElement rows)
    {
        RunSurvivor[] people = [.. root.Population.Survivors.Where(predicate: row => !row.Hostile && row.Health > 0)];
        rows.EnumerateArray().Select(selector: row => (Names(row: row), Text(row: row, name: "Id"),
                row.GetProperty(propertyName: "Health").GetDecimal())).ShouldBe(expected: people.Select(
                        selector: person => ("Id Health Items", (string?)person.Id, person.Health)));
        foreach (JsonElement row in rows.EnumerateArray())
        {
            CheckItems(root: root, row: row, id: Text(row: row, name: "Id").ShouldNotBeNull());
        }
    }

    private static void CheckItems(RunPublication root, JsonElement row, string id)
    {
        InventoryItem[] carried = [.. root.Inventory.CarriedBy(survivorId: id)];
        carried.ShouldNotBeEmpty();
        row.GetProperty(propertyName: "Items").EnumerateArray().Select(selector: item => (Names(row: item),
                item.GetProperty(propertyName: "Id").GetInt64(), Text(row: item, name: "Definition"),
                item.GetProperty(propertyName: "Quantity").GetInt32(), item.GetProperty(propertyName: "Durability")
                        .GetRawText())).ShouldBe(expected: carried.Select(selector: item => (
                                "Id Definition Quantity Durability", item.Id, (string?)item.DefinitionId, item.Quantity,
                                JsonSerializer.Serialize(value: item.Condition))));
    }

    private static string Whole(string id, long x, int health)
    {
        return PortalRow(id: id, x: x, health: health, maximum: health, defense: "null", defenses: 0);
    }

    private static string PortalRow(string id, long x, int health, int maximum, string defense, int defenses)
    {
        return FormattableString.Invariant(formattable: $$"""
                {"Id":"{{id}}","X":{{x}},"Health":{{health}},"Maximum":{{maximum}},"DestroyedAt":null,
                "LastDefenseAt":{{defense}},"Defenses":{{defenses}}}
                """).ReplaceLineEndings(replacementText: "");
    }

    private static string Names(JsonElement row)
    {
        return string.Join(separator: ' ', values: row.EnumerateObject().Select(selector: member => member.Name));
    }

    private static string Json(JsonElement audit, string name)
    {
        return audit.GetProperty(propertyName: name).GetRawText();
    }

    /// <summary>Gives quantity and kind of the item in a hand, or an empty text.</summary>
    private static string Hand(RunPublication root, string id, string slot)
    {
        InventoryItem? item = root.Inventory.Equipped(survivorId: id, slot: slot);
        return item is null ? "" : FormattableString.Invariant(formattable: $"{item.Quantity} {item.DefinitionId}");
    }

    /// <summary>
    /// Gets everything about both stand-ins: the whole row, the contact and all their items. The rows are compared as
    /// values, because the text of a record shows only its public members and these have none.
    /// </summary>
    private static ImmutableArray<object> StandIns(FoundationSession session)
    {
        RunPublication root = Root(session: session);
        string[] ids = [RunCombatFixture.CampMelee, RunCombatFixture.CampRanged];
        return
        [
            .. ids.SelectMany(selector: id => new object[]
            {
                root.Population.Survivors.Single(predicate: row => CampOrderTests.Same(left: row.Id, right: id)),
                root.World.Hostiles.Single(predicate: row => CampOrderTests.Same(left: row.Id, right: id)).Contact,
            }.Concat(second: root.Inventory.CarriedBy(survivorId: id))),
        ];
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
