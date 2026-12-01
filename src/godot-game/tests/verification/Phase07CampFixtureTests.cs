using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Verifies the DEBUG camp fixture family and its structure-attack trigger: the authored production camp with two
/// stationary hostile stand-ins, and one production hostile arrow per accepted trigger.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07CampFixtureTests
{
    /// <summary>The camp name starts the authored production camp with only the two kitted stand-ins added.</summary>
    [Fact]
    public void CampFixture_ResourceStart_SeedsAuthoredCampAndStandIns()
    {
        FoundationSession session = Camp(mode: "camp");
        session.FixtureMode.ShouldBe(expected: "camp");
        FoundationSession.RunPublication root = Root(session: session);
        root.Camp.Territory.Portals.Length.ShouldBe(expected: 6);
        root.Camp.Territory.Portals.All(predicate: portal => portal.Active).ShouldBeTrue();
        root.World.SurvivorBarriers.Length.ShouldBe(expected: 6);
        Structures(root: root).Select(selector: row => row.State).ShouldAllBe(
                elementPredicate: state => state == RunCampSites.SiteState.Unbuilt);
        Structures(root: root).Length.ShouldBe(expected: 16);
        RunPopulation.Survivor[] hostiles = [.. root.Population.Survivors.Where(predicate: row => row.Hostile)];
        hostiles.Select(selector: row => row.Id).ShouldBe(expected: _standIns, ignoreOrder: true);
        hostiles.Select(selector: row => row.PositionSubunitsExact).Distinct().Count().ShouldBe(expected: 1);
        foreach (RunPopulation.Survivor hostile in hostiles)
        {
            Point(root: root, id: hostile.Id).ShouldBe(expected: root.World.ActorContact(survivor: hostile));
        }

        Held(root: root, owner: RunCombatFixture.CampRanged, slot: "left-hand").ShouldBe(expected: ("IT-07", 1));
        Held(root: root, owner: RunCombatFixture.CampRanged, slot: "right-hand")
                .ShouldBe(expected: ("IT-02", root.Definitions.Items["IT-02"].MaxStack));
        Held(root: root, owner: RunCombatFixture.CampMelee, slot: "left-hand").ShouldBe(expected: ("IT-04", 1));
        root.Population.Survivors.Count(predicate: row => !row.Hostile).ShouldBe(expected: 8);
        root.Population.FindLease(bindingId: "local").ShouldNotBeNull().SurvivorId
                .ShouldBe(expected: Phase06MeleeTests.Owner);
        var ordinary = FoundationSession.CreateFromResources(sessionId: "camp", playerId: "host",
                actorId: "actor", read: Phase06LoadTests.Resource);
        root.Inventory.Items.Where(predicate: item => !StandInItem(item: item))
                .ShouldBe(expected: ordinary.Inventory.Items);
        root.Inventory.Items.Count(predicate: StandInItem).ShouldBe(expected: 3);
    }

    /// <summary>A local trigger makes the ranged stand-in fire one real arrow that damages the named defense.</summary>
    [Fact]
    public void StructureAttack_RangedStandIn_DamagesDefenseThroughProductionArrow()
    {
        FoundationSession session = Camp(mode: "camp");
        RunDefinitions definitions = session.Definitions;
        decimal health = definitions.Camp.Structures.Tier(kind: RunCampDefinitions.StructureKind.Wall, tier: 1)
                .MaximumHealth;
        AddDefense(session: session, id: TargetWall, x: Site(sites: definitions.Camp.Sites.Walls,
                side: RunCampDefinitions.Side.Left, ordinal: 1), isWall: true, health: health);
        long revision = session.Snapshot.Revision;
        Strike(session: session, attacker: RunCombatFixture.CampRanged, target: TargetWall, sequence: 1)
                .ShouldBe(expected: ("Accepted", false, revision + 1));
        RunProjectiles.Arrow arrow = Root(session: session).Combat.Arrows.ShouldHaveSingleItem();
        arrow.SourceId.ShouldBe(expected: RunCombatFixture.CampRanged);
        arrow.Hostile.ShouldBeTrue();
        Arrows(session: session).ShouldBe(expected: 1);
        Held(root: Root(session: session), owner: RunCombatFixture.CampRanged, slot: "right-hand").quantity
                .ShouldBe(expected: definitions.Items["IT-02"].MaxStack - 1);
        session.Step(elapsedMilliseconds: 1000);
        FoundationSession.RunPublication after = Root(session: session);
        RunProjectiles.Impact impact = after.Combat.Impacts.ShouldHaveSingleItem();
        impact.Kind.ShouldBe(expected: RunProjectiles.Kind.Defense);
        impact.TargetId.ShouldBe(expected: TargetWall);
        impact.ArrowId.ShouldBe(expected: arrow.Id);
        impact.Damage.ShouldBe(expected: definitions.Combat.Weapons["IT-07"].Damage);
        (health - Defense(root: after, id: TargetWall).Health).ShouldBe(expected: impact.Damage);
        Arrows(session: session).ShouldBe(expected: 0);
    }

    /// <summary>A Phase 6 fixture mode keeps the reserved Unavailable status and changes nothing.</summary>
    [Fact]
    public void StructureAttack_PhaseSixMode_ReturnsUnavailable()
    {
        FoundationSession session = RunCombatFixture.Create(mode: "bow", sessionId: "combat", playerId: "host",
                actorId: "actor", definitions: RunDefinitions.Default);
        long revision = session.Snapshot.Revision;
        int ammo = Held(root: Root(session: session), owner: RunCombatFixture.Bowman, slot: "right-hand").quantity;
        Strike(session: session, attacker: RunCombatFixture.Bowman, target: "fixture.living-wall", sequence: 1)
                .ShouldBe(expected: ("Unavailable", false, revision));
        Root(session: session).Combat.Arrows.ShouldBeEmpty();
        Held(root: Root(session: session), owner: RunCombatFixture.Bowman, slot: "right-hand").quantity
                .ShouldBe(expected: ammo);
    }

    private const string TargetWall = "fixture.camp.target-wall";

    private static readonly string[] _standIns = [RunCombatFixture.CampMelee, RunCombatFixture.CampRanged];

    private static FoundationSession Camp(string mode)
    {
        return FoundationSession.CreateFromResources(sessionId: "camp", playerId: "host", actorId: "actor",
                read: Phase06LoadTests.Resource, fixture: mode);
    }

    private static FoundationSession.RunPublication Root(FoundationSession session)
    {
        return session.UnderInventoryAuthority(action: root => root).ShouldNotBeNull();
    }

    private static void AddDefense(FoundationSession session, string id, long x, bool isWall, decimal health,
            bool living = true)
    {
        RunWorld world = Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: world.Defenses.Add(
                item: new RunWorld.Defense(id: id, contact: new RunWorld.Point(x: x, y: 0), completed: true,
                        living: living, isWall: isWall, health: health)))).ShouldBeTrue();
    }

    private static (string status, bool replayed, long revision) Strike(FoundationSession session, string attacker,
            string target, long sequence)
    {
        return Dispatch(session: session, request: JsonSerializer.SerializeToElement(
                value: new { Attacker = attacker, Target = target }), sequence: sequence);
    }

    private static (string status, bool replayed, long revision) Dispatch(FoundationSession session,
            JsonElement request, long sequence)
    {
        return session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                key: (RunCombatFixture.Owner, 1, sequence), kind: "fixture-structure-attack", request: request);
    }

    private static long Site(ImmutableArray<RunCampDefinitions.Site> sites, RunCampDefinitions.Side side,
            int ordinal)
    {
        return sites.Single(predicate: site => site.Side == side && site.Ordinal == ordinal).XSubunits;
    }

    private static ImmutableArray<RunCampSites.Row> Structures(FoundationSession.RunPublication root)
    {
        return [.. RunCampSites.Rows(root: root).Where(predicate: row =>
                row.Kind is RunCampSites.SiteKind.Wall or RunCampSites.SiteKind.Tower)];
    }

    private static RunWorld.Point Point(FoundationSession.RunPublication root, string id)
    {
        return root.World.Hostiles.Single(predicate: row => StringComparer.Ordinal.Equals(x: row.Id, y: id)).Contact;
    }

    private static RunWorld.Defense Defense(FoundationSession.RunPublication root, string id)
    {
        return root.World.Defenses.Single(predicate: row => StringComparer.Ordinal.Equals(x: row.Id, y: id));
    }

    private static (string? id, int quantity) Held(FoundationSession.RunPublication root, string owner, string slot)
    {
        RunInventory.Item? item = root.Inventory.Equipped(survivorId: owner, slot: slot);
        return (item?.DefinitionId, item?.Quantity ?? 0);
    }

    private static bool StandInItem(RunInventory.Item item)
    {
        return item.Location is RunInventory.Equipment equipment
                && _standIns.Contains(value: equipment.SurvivorId, comparer: StringComparer.Ordinal);
    }

    private static int Arrows(FoundationSession session)
    {
        return session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Arrows").GetArrayLength();
    }
}
