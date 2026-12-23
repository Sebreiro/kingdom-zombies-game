using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the portals as targets and as barriers: who can damage one, what falls with it, and that only its own way
/// opens, for good. Every place is a world place.
/// </summary>
[Trait("Tier", "1")]
public sealed class PortalBarrierTests
{
    /// <summary>
    /// One arrow of a warrior destroys the nearest portal. Health, time, flag and barrier change in one publication,
    /// the host and a guest still read the world, and the way is open for walking.
    /// </summary>
    [Fact]
    public void PortalTracer_ArrowDestroysPortal_OpensTheWay()
    {
        FoundationSession session = CampaignRootTests.Authored();
        Hurt(session: session, portalId: Nearest, health: 10);
        Shoot(session: session, x: 95_000);
        CampOrderTests.Root(session: session).Combat.PortalHits.ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 200);
        RunPublication root = CampOrderTests.Root(session: session);
        ProjectileImpact impact = root.Combat.Impacts.ShouldHaveSingleItem();
        (impact.Kind, impact.TargetId, impact.Damage, impact.Hit, impact.SourceId).ShouldBe(
                expected: (ProjectileKind.Portal, Nearest, 10m, null, Warrior));
        impact.At.ShouldBeLessThan(expected: 200);
        CampaignPortal portal = Portal(session: session, id: Nearest);
        (portal.Health, portal.DestroyedAt).ShouldBe(expected: (0m, 200L));
        Closed(session: session).ShouldBe(expected: _all.Remove(value: Nearest));
        root.World.SurvivorBarriers.Select(selector: barrier => barrier.Id).ShouldBe(
                expected: _all.Remove(value: Nearest));
        root.Combat.PortalHits.ShouldBeEmpty();
        root.Combat.Arrows.ShouldBeEmpty();
        CheckPublicEnd(session: session);
        byte[] captured = session.CaptureRunSnapshot();
        FoundationSession restored = CampaignRootTests.Authored();
        restored.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        Walk(session: session, id: Warrior, direction: 1, milliseconds: 4000);
        At(session: session, id: Warrior).ShouldBe(expected: 107_000);
        Put(session: session, id: Warrior, x: -95_000);
        Walk(session: session, id: Warrior, direction: -1, milliseconds: 4000);
        At(session: session, id: Warrior).ShouldBe(expected: -99_000);
    }

    /// <summary>A portal with health left keeps its barrier and has no destruction time.</summary>
    [Fact]
    public void PortalHit_LivingPortal_KeepsItClosed()
    {
        FoundationSession session = CampaignRootTests.Authored();
        Shoot(session: session, x: 95_000);
        session.Step(elapsedMilliseconds: 200);
        CampaignPortal portal = Portal(session: session, id: Nearest);
        (portal.Health, portal.DestroyedAt).ShouldBe(expected: (2478m, null));
        Closed(session: session).ShouldBe(expected: _all);
        CampOrderTests.Root(session: session).World.SurvivorBarriers.Length.ShouldBe(expected: 6);
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>A saved end at a portal needs a known portal, a friendly survivor and no hit on a body.</summary>
    [Fact]
    public void PortalImpact_ChangedSave_IsRefused()
    {
        FoundationSession session = CampaignRootTests.Authored();
        CampGuardTests.Hostile(session: session, id: "hostile-a", contactX: 200_000);
        Shoot(session: session, x: 95_000);
        session.Step(elapsedMilliseconds: 200);
        byte[] baseline = session.CaptureRunSnapshot();
        CampOrderTests.RoundTrip(session: session);
        foreach (Action<JsonObject> edit in new Action<JsonObject>[]
        {
            impact => impact["TargetId"] = "right.portal.4",
            impact => impact["SourceId"] = "hostile-a",
            impact => impact["SourceId"] = "nobody",
            impact => impact["SourceKind"] = (int)DamageSourceKind.Structure,
            impact => impact["Damage"] = -1,
            impact => impact["Damage"] = 10_001,
        })
        {
            CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: root =>
                    edit(obj: CampGuardTests.Impact(root: root)), problem: "RUN_SNAPSHOT_ARROW_IMPACT");
        }
    }

    /// <summary>Sets the health of a living portal.</summary>
    internal static void Hurt(FoundationSession session, string portalId, decimal health)
    {
        CampOrderTests.Seed(session: session, edit: root => CampaignRootTests.Rows(root: root, name: "Portals")
                .Select(selector: row => row.ShouldNotBeNull().AsObject()).Single(predicate: row => CampOrderTests.Same(
                        left: row["Id"].ShouldNotBeNull().GetValue<string>(), right: portalId))["Health"] = health);
    }

    private const string Nearest = "right.portal.1";
    private const string Warrior = "survivor-02";
    private static readonly ImmutableArray<string> _all =
    [
        "left.portal.1", "left.portal.2", "left.portal.3", "right.portal.1", "right.portal.2", "right.portal.3",
    ];

    /// <summary>Reads the last arrow end as the host shows it and as a guest shows it after the wire.</summary>
    private static void CheckPublicEnd(FoundationSession session)
    {
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        FoundationProtocol.ValidateWorld(body: world).ShouldBeTrue();
        var guest = new FoundationPublicWorld();
        (FoundationSnapshot roster, JsonElement world)? received = null;
        foreach (byte[] part in FoundationPublicWorld.Encode(roster: roster, world: world))
        {
            received = guest.Offer(envelope: FoundationProtocol.Decode(bytes: part));
        }

        foreach (JsonElement view in new[] { world, received.ShouldNotBeNull().world })
        {
            EquipmentProjectionImpact end = FoundationEquipmentProjection.Read(revision: 1, world: view).Impacts
                    .ShouldHaveSingleItem();
            (end.Kind, end.Target).ShouldBe(expected: ("Portal", Nearest));
        }
    }

    private static CampaignPortal Portal(FoundationSession session, string id)
    {
        return CampOrderTests.Root(session: session).Campaign.Portals.Single(predicate: portal =>
                CampOrderTests.Same(left: portal.Id, right: id));
    }

    private static string[] Closed(FoundationSession session)
    {
        return [.. CampOrderTests.Root(session: session).Camp.Territory.Portals.Where(predicate: portal =>
                portal.Active).Select(selector: portal => portal.Id)];
    }

    private static decimal At(FoundationSession session, string id)
    {
        return CampSafetyTests.Position(session: session, id: id)
                + CampOrderTests.Root(session: session).World.Origin.X;
    }

    private static void Put(FoundationSession session, string id, decimal x)
    {
        decimal origin = CampOrderTests.Root(session: session).World.Origin.X;
        CampOrderTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root, id: id, x: x - origin));
    }

    /// <summary>Lets a warrior shoot one arrow at the middle of the nearest right portal, 1.6 u high.</summary>
    private static void Shoot(FoundationSession session, decimal x, string id = Warrior, long sequence = 1)
    {
        Put(session: session, id: id, x: x);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: id);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: id);
        RunWorld world = CampOrderTests.Root(session: session).World;
        session.AttackUncontrolled(survivorId: id, sequence: sequence, aim: new CombatAim(x: 100_000,
                y: world.Origin.Y + world.GroundContactSubunits + 1600)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
    }

    /// <summary>Lets a survivor without a player walk one way for one step.</summary>
    private static void Walk(FoundationSession session, string id, int direction, long milliseconds)
    {
        CampOrderTests.Seed(session: session, edit: root =>
        {
            JsonArray intents = CampSafetyTests.People(root: root, name: "Intents");
            _ = intents.RemoveAll(match: row => CampOrderTests.Same(left: row.ShouldNotBeNull()["SurvivorId"]
                    .ShouldNotBeNull().GetValue<string>(), right: id));
            intents.Add(item: new JsonObject { ["SurvivorId"] = id, ["Direction"] = direction });
        });
        session.Step(elapsedMilliseconds: milliseconds);
    }
}
