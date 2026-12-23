using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;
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
        var room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource, fixture: "camp");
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

    private const string Last = "right.portal.1";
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
