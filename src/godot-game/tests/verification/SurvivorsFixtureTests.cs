using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies the explicitly selected stationary combat fixture and its production transactions.</summary>
[Trait("Tier", "1")]
public sealed class SurvivorsFixtureTests
{
    /// <summary>Adjacent equal-looking hostiles retain distinct identities and stable actual first contact.</summary>
    [Fact]
    public void Phase06_E129_FixtureHasDistinctStationaryTargets()
    {
        FoundationSession session = Start(mode: "field");
        RunSurvivor a = SurvivorsMeleeTests.Survivor(session: session, id: RunCombatFixture.First);
        RunSurvivor b = SurvivorsMeleeTests.Survivor(session: session, id: RunCombatFixture.Second);
        a.PositionSubunitsExact.ShouldBe(expected: b.PositionSubunitsExact);
        StringComparer.Ordinal.Equals(x: a.Id, y: b.Id).ShouldBeFalse();
        session.Step(elapsedMilliseconds: 200);
        SurvivorsMeleeTests.Survivor(session: session, id: a.Id).PositionSubunitsExact
                .ShouldBe(expected: a.PositionSubunitsExact);
        CombatOutcome strike = session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1);
        strike.Status.ShouldBe(expected: CombatStatus.Accepted);
        strike.Hits.Single().TargetId.ShouldBe(expected: a.Id);
        SurvivorsMeleeTests.Survivor(session: session, id: b.Id).ShouldBeSameAs(expected: b);
        session.Inventory.Equipped(survivorId: RunCombatFixture.Owner, slot: "left-hand")?.Condition
                .ShouldBe(expected: 0);
    }

    /// <summary>Concurrent replay of one fixture trigger resolves once in the normal attack fence.</summary>
    [Fact]
    public async Task Phase06_E130_FixtureDuplicateUsesTheActualAttackFence()
    {
        FoundationSession session = Start(mode: "field");
        long revision = session.Snapshot.Revision;
        Task<(string status, bool replayed, long revision)> first = Task.Run(function: () =>
                Trigger(session: session, id: RunCombatFixture.First, sequence: 1));
        Task<(string status, bool replayed, long revision)> second = Task.Run(function: () =>
                Trigger(session: session, id: RunCombatFixture.First, sequence: 1));
        (string status, bool replayed, long revision)[] results = await Task.WhenAll(first, second);
        results.All(predicate: reply => reply.status is "Accepted").ShouldBeTrue();
        results.Count(predicate: reply => reply.replayed).ShouldBe(expected: 1);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        SurvivorsMeleeTests.Survivor(session: session).Health.ShouldBeLessThan(expected: 100);
    }

    /// <summary>Absent and unknown targets cannot run a success path or add objects to an ordinary start.</summary>
    [Fact]
    public void Phase06_E131_EmptyOrUnselectedFixtureCannotRunATrigger()
    {
        FoundationSession ordinary = SurvivorsMeleeTests.Start();
        FoundationSnapshot before = ordinary.Snapshot;
        Trigger(session: ordinary, id: RunCombatFixture.First, sequence: 1).status.ShouldBe(expected: "AccessLost");
        ordinary.Snapshot.ShouldBeSameAs(expected: before);
        Should.Throw<InvalidDataException>(actual: () => Start(mode: ""));
        FoundationSession selected = Start(mode: "field");
        FoundationSnapshot current = selected.Snapshot;
        Trigger(session: selected, id: "", sequence: 1).status.ShouldBe(expected: "InvalidAction");
        selected.Snapshot.ShouldBeSameAs(expected: current);
    }

    /// <summary>Independent resets preserve actual corpses, remove only empty loot and restore the seed kit.</summary>
    [Fact]
    public void Phase06_E132_FreshFixtureLifetimesAndCleanupAreIndependent()
    {
        FoundationSession session = Start(mode: "life");
        Trigger(session: session, id: RunCombatFixture.First, sequence: 1).status.ShouldBe(expected: "Accepted");
        session.Population.FindLease(bindingId: "local").ShouldBeNull();
        session.Step(elapsedMilliseconds: 179999);
        SurvivorsDeathTests.Loot(session: session).Targets.ContainsKey(key: RunCombatFixture.Empty).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1);
        LootState loot = SurvivorsDeathTests.Loot(session: session);
        loot.Targets.ContainsKey(key: RunCombatFixture.Empty).ShouldBeFalse();
        loot.Targets.ContainsKey(key: RunCombatFixture.Remains).ShouldBeTrue();
        loot.Deaths.Count.ShouldBe(expected: 1);
        loot.Targets.ContainsKey(key: loot.Deaths.Values.Single().CorpseId).ShouldBeTrue();
        FoundationSession reset = Start(mode: "life", id: "reset");
        StringComparer.Ordinal.Equals(x: reset.Snapshot.SessionId, y: session.Snapshot.SessionId).ShouldBeFalse();
        reset.LocalWorld.elapsedMilliseconds.ShouldBe(expected: 0);
        SurvivorsDeathTests.Loot(session: reset).Deaths.ShouldBeEmpty();
        Trigger(session: reset, id: RunCombatFixture.First, sequence: 1).replayed.ShouldBeFalse();
    }

    /// <summary>Real arrows spend the proper hand before time moves them through live defense geometry.</summary>
    [Fact]
    public void Phase06_E133_BowTriggerAndWorldStepHaveDistinctOrderedEffects()
    {
        FoundationSession session = Start(mode: "bow");
        InventoryItem ammo = session.Inventory.Equipped(survivorId: RunCombatFixture.Bowman,
                slot: "right-hand").ShouldNotBeNull();
        session.CanReach(bindingId: "local", kind: WorldAccess.Stash, targetId: RunWorld.StashId).ShouldBeTrue();
        Trigger(session: session, id: RunCombatFixture.Bowman, sequence: 1).status.ShouldBe(expected: "Accepted");
        session.Inventory.Find(itemId: ammo.Id)?.Quantity.ShouldBe(expected: 2);
        JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
        world.GetProperty(propertyName: "Arrows").GetArrayLength().ShouldBe(expected: 1);
        Wall(session: session).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 200);
        Wall(session: session).ShouldBeFalse();
        session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Arrows")
                .GetArrayLength().ShouldBe(expected: 0);
    }

    /// <summary>Ordinary starts retain the exact six survivors and authored kit beside the isolated seed.</summary>
    [Fact]
    public void Fixture_NormalStartup_KeepsConfiguredKit()
    {
        FoundationSession ordinary = SurvivorsMeleeTests.Start();
        FoundationSession seeded = Start(mode: "field");
        FoundationSession next = SurvivorsMeleeTests.Start();
        ordinary.Population.Survivors.Length.ShouldBe(expected: 6);
        ordinary.Inventory.Items.ShouldBe(expected: next.Inventory.Items);
        ordinary.Inventory.StashPageCount.ShouldBe(expected: next.Inventory.StashPageCount);
        seeded.Population.Survivors.Count(predicate: survivor => survivor.Hostile).ShouldBe(expected: 3);
        seeded.Inventory.Items.Length.ShouldBeGreaterThan(expected: ordinary.Inventory.Items.Length);
        ordinary.FixtureMode.ShouldBeNull();
        next.FixtureMode.ShouldBeNull();
    }

    /// <summary>Two real lethal contacts preserve the armed body and independently expire the empty body.</summary>
    [Fact]
    public void Fixture_TwoLethalContacts_KeepSeparateCorpseOwnership()
    {
        FoundationSession session = Start(mode: "life");
        session.TryUpdateVitals(survivorId: RunCombatFixture.First, health: 1, stamina: 100).ShouldBeTrue();
        session.TryUpdateVitals(survivorId: RunCombatFixture.Second, health: 1, stamina: 100).ShouldBeTrue();
        InventoryItem bat = session.Inventory.Equipped(survivorId: RunCombatFixture.First,
                slot: "left-hand").ShouldNotBeNull();
        CombatOutcome first = session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1);
        first.Hits.Single().TargetId.ShouldBe(expected: RunCombatFixture.First);
        session.Step(elapsedMilliseconds: 1000);
        CombatOutcome second = session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 2);
        second.Hits.Single().TargetId.ShouldBe(expected: RunCombatFixture.Second);
        LootState loot = SurvivorsDeathTests.Loot(session: session);
        string full = loot.Deaths.Values.Single(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.SurvivorId, y: RunCombatFixture.First)).CorpseId;
        string empty = loot.Deaths.Values.Single(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.SurvivorId, y: RunCombatFixture.Second)).CorpseId;
        StringComparer.Ordinal.Equals(x: full, y: empty).ShouldBeFalse();
        session.Inventory.Find(itemId: bat.Id)?.Location.ShouldBeOfType<CorpseEquipment>()
                .CorpseId.ShouldBe(expected: full);
        session.Step(elapsedMilliseconds: 180000);
        loot = SurvivorsDeathTests.Loot(session: session);
        loot.Targets.ContainsKey(key: full).ShouldBeTrue();
        loot.Targets.ContainsKey(key: empty).ShouldBeFalse();
    }

    /// <summary>Near and far fixtures assign genuine candidates with their stored state intact.</summary>
    [Theory]
    [InlineData("life", -8000)]
    [InlineData("far", 30000)]
    public void Fixture_SuccessorRange_PreservesSeededSurvivor(string mode, int position)
    {
        FoundationSession session = Start(mode: mode);
        Trigger(session: session, id: RunCombatFixture.First, sequence: 1).status.ShouldBe(expected: "Accepted");
        session.Step(elapsedMilliseconds: 1000);
        RunInventory before = session.Inventory;
        var request = new SuccessionRequest(sessionId: session.Snapshot.SessionId, bindingId: "local",
                deathGeneration: 1, sequence: 2);
        SuccessionOutcome result = session.RequestRespawns(requests: [request]).Single();
        result.Status.ShouldBe(expected: SuccessionStatus.Assigned);
        ControlLease lease = session.Population.FindLease(bindingId: "local").ShouldNotBeNull();
        session.Population.ForLease(lease: lease).PositionSubunits.ShouldBe(expected: position);
        session.Inventory.ShouldBeSameAs(expected: before);
    }

    /// <summary>
    /// The shield seed arms the survivor of the player with a shield and a club and puts the bowman on the free side.
    /// One hostile holds a shield, which is up beside its enemies. The arrow of the bowman ends at that survivor.
    /// </summary>
    [Fact]
    public void Fixture_ShieldMode_SeedsBothShieldsAndABowmanWithAFreePath()
    {
        FoundationSession session = Start(mode: "shield");
        session.Step(elapsedMilliseconds: 1);
        (string owner, string slot)[] hands = [(RunCombatFixture.Owner, "left-hand"),
            (RunCombatFixture.Owner, "right-hand"), (RunCombatFixture.Second, "left-hand"),
            (RunCombatFixture.First, "left-hand")];
        hands.Select(selector: hand => session.Inventory.Equipped(survivorId: hand.owner, slot: hand.slot)
                ?.DefinitionId).ShouldBe(expected: ["IT-31", "IT-04", "IT-31", "IT-04"]);
        RunSurvivor bowman = SurvivorsMeleeTests.Survivor(session: session, id: RunCombatFixture.Bowman);
        (bowman.PositionSubunits, bowman.Facing).ShouldBe(expected: (-10000, 1));
        new[] { RunCombatFixture.Second, RunCombatFixture.First, RunCombatFixture.Owner }.Select(selector: id =>
                Guards(session: session, id: id)).ShouldBe(expected: [true, false, false]);
        Trigger(session: session, id: RunCombatFixture.Bowman, sequence: 1).status.ShouldBe(expected: "Accepted");
        session.Step(elapsedMilliseconds: 200);
        SurvivorsMeleeTests.Survivor(session: session).Health.ShouldBeLessThan(expected: 100);
    }

    private static FoundationSession Start(string mode, string id = "combat")
    {
        return RunCombatFixture.Create(mode: mode, sessionId: id, playerId: "host", actorId: "actor",
                definitions: RunDefinitions.Default);
    }

    private static (string status, bool replayed, long revision) Trigger(FoundationSession session, string id,
            long sequence)
    {
        return session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                key: (RunCombatFixture.Owner, 1, sequence), kind: "fixture-attack",
                request: JsonSerializer.SerializeToElement(value: new { Target = id }));
    }

    /// <summary>Gets whether the public row of a character says that the shield of its left hand is up.</summary>
    private static bool Guards(FoundationSession session, string id)
    {
        return session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Actors").EnumerateArray()
                .Single(predicate: row => StringComparer.Ordinal.Equals(x: row.GetProperty(propertyName: "Id")
                        .GetString(), y: id)).GetProperty(propertyName: "LeftShieldUp").GetBoolean();
    }

    private static bool Wall(FoundationSession session)
    {
        return session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Defenses").EnumerateArray()
                .Single(predicate: row => row.GetProperty(propertyName: "Id").GetString() is "fixture.living-wall")
                .GetProperty(propertyName: "Living").GetBoolean();
    }
}
