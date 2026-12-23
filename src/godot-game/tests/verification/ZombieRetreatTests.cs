using System;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the zombies go home at dawn, leave the run through a living portal with everything they carry, and
/// attack again from their place at dusk or when the last portal falls. All places are world places. The origin of the
/// world is at 8,000, so a wrong coordinate shows.
/// </summary>
[Trait("Tier", "1")]
public sealed class ZombieRetreatTests
{
    /// <summary>
    /// An archer that a tower aims at, and that this tower remembers, walks home at dawn and is gone in one
    /// publication, with the money in its trousers. Its arrow still flies and still hits. The publications of the exit
    /// and of the hit can be saved.
    /// </summary>
    [Fact]
    public void Retreat_Tracer_ZombieLeavesWithItsBelongings()
    {
        FoundationSession session = Archer(at: 90_000);
        Raise(session: session, at: 82_000);
        long money = CampSaleTests.Carry(session: session, definitionId: "IT-01", quantity: 3, owner: First,
                slot: "legs").Id;
        SetClock(session: session, at: Dawn - 1000);
        session.Step(elapsedMilliseconds: 0);
        session.Step(elapsedMilliseconds: 100);
        session.Step(elapsedMilliseconds: 800);
        Root(session: session).Camp.Guards.Attackers.ShouldHaveSingleItem().SurvivorId.ShouldBe(expected: First);
        Record(session: session).Mode.ShouldBe(expected: ZombieMode.Attack);

        session.Step(elapsedMilliseconds: 100);
        Ordered(session: session).ShouldBe(expected: (ZombieMode.Retreat, Near, null, 1, 100_000));
        Standing(session: session).ShouldBe(expected: 90_000);
        session.Step(elapsedMilliseconds: 7000);
        Standing(session: session).ShouldBe(expected: 99_800);
        session.AttackUncontrolled(survivorId: First, sequence: 1, aim: new CombatAim(x: 82_000, y: 1250)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        long arrow = Combat(session: session).LastArrowId;
        RunPublication before = Root(session: session);
        before.Camp.Guards.Slots.ShouldHaveSingleItem().TargetId.ShouldBe(expected: First);
        before.Camp.Guards.Attackers.ShouldHaveSingleItem().SurvivorId.ShouldBe(expected: First);
        long[] carried = [.. before.Inventory.CarriedBy(survivorId: First).Select(selector: item => item.Id)];
        carried.ShouldContain(expected: money);
        InventoryItem[] others = [.. before.Inventory.Items.Where(predicate: item => !carried.Contains(
                value: item.Id))];

        session.Step(elapsedMilliseconds: 142);
        Standing(session: session).ShouldBeLessThan(expected: 100_000);
        session.Step(elapsedMilliseconds: 16);
        RunPublication gone = Root(session: session);
        Gone(root: gone, id: First);
        gone.Campaign.LastZombie.ShouldBe(expected: 1);
        gone.Loot.Targets.ShouldBeEmpty();
        gone.Inventory.Items.ShouldBe(expected: others);
        gone.Inventory.NextItemId.ShouldBe(expected: before.Inventory.NextItemId);
        gone.Inventory.Items.Zip(second: others).ShouldAllBe(elementPredicate: pair => ReferenceEquals(
                objA: pair.First, objB: pair.Second));
        gone.Combat.Arrows.Select(selector: row => row.Id).ShouldContain(expected: arrow);
        CampOrderTests.RoundTrip(session: session);

        decimal health = Health(session: session, id: Tower);
        for (int step = 0; step < 100 && Health(session: session, id: Tower) == health; step++)
        {
            session.Step(elapsedMilliseconds: 16);
        }

        ProjectileImpact impact = Combat(session: session).Impacts.Single(predicate: row => row.ArrowId == arrow);
        (impact.SourceId, impact.TargetId, impact.Kind).ShouldBe(expected: (First, Tower, ProjectileKind.Defense));
        Health(session: session, id: Tower).ShouldBe(expected: health - impact.Damage);
        Root(session: session).Camp.Guards.Attackers.ShouldBeEmpty();
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// An arrow hits the zombie in the step in which it arrives and does not kill it. The zombie leaves, only the
    /// picture of the arrow end stays, and this publication can be saved.
    /// </summary>
    [Fact]
    public void Exit_HitInTheSameStep_Restores()
    {
        FoundationSession session = Shambler(at: 99_990);
        Raise(session: session, at: 90_000);
        Reach(session: session, at: Dawn);
        Standing(session: session).ShouldBeLessThan(expected: 100_000);
        ProjectileArrow arrow = Combat(session: session).Arrows.ShouldHaveSingleItem();
        session.Step(elapsedMilliseconds: 1000);
        RunPublication root = Root(session: session);
        Gone(root: root, id: First);
        ProjectileMark mark = root.Combat.Marks.ShouldHaveSingleItem();
        (mark.ArrowId, mark.TargetId, mark.Kind).ShouldBe(expected: (arrow.Id, First, ProjectileKind.Survivor));
        root.Combat.Impacts.ShouldBeEmpty();
        root.Loot.Deaths.ShouldBeEmpty();
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// A saved arrow, arrow end or hit may name a zombie that is gone, but only by a number that this run gave out, and
    /// only as a hostile source. The target of a hit must still have a row.
    /// </summary>
    [Fact]
    public void Snapshot_ForgedLeaver_IsRefused()
    {
        FoundationSession session = Archer(at: 99_900);
        SpitAndAcidTests.Place(session: session, id: Person, at: 80_000);
        SpitAndAcidTests.Add(session: session, archetype: "shambler", at: 200_000).ShouldBe(expected: Second);
        Reach(session: session, at: Dawn);
        session.AttackUncontrolled(survivorId: First, sequence: 1, aim: new CombatAim(x: 80_000, y: 1000)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        FoundationSession flying = Copy(session: session);
        flying.Step(elapsedMilliseconds: 100);
        Gone(root: Root(session: flying), id: First);
        Combat(session: flying).Arrows.ShouldHaveSingleItem();
        Forge(session: flying, list: "Arrows", problem: "ARROW", edit: (row, id) => row["SourceId"] = id);
        CampSeamTests.RejectEdit(session: flying, baseline: flying.CaptureRunSnapshot(), edit: root =>
                Row(root: root, list: "Arrows")["Hostile"] = false, problem: "RUN_SNAPSHOT_ARROW");

        session.TryUpdateVitals(survivorId: Person, health: 1, stamina: 100).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        Gone(root: Root(session: session), id: First);
        CampOrderTests.RoundTrip(session: session);
        ProjectileImpact impact = Combat(session: session).Impacts.ShouldHaveSingleItem();
        impact.Hit.ShouldNotBeNull().ShouldBe(expected: Combat(session: session).FatalHits.ShouldHaveSingleItem());
        (impact.SourceId, impact.TargetId).ShouldBe(expected: (First, Person));
        Forge(session: session, list: "Impacts", problem: "ARROW_IMPACT", edit: (row, id) =>
        {
            row["SourceId"] = id;
            row["Hit"].ShouldNotBeNull()["SourceId"] = id;
        });
        Forge(session: session, list: "FatalHits", problem: "FATAL_HIT", edit: (row, id) => row["SourceId"] = id,
                clear: true);
        CampSeamTests.RejectEdit(session: session, baseline: session.CaptureRunSnapshot(), edit: root =>
        {
            JsonObject hit = Row(root: root, list: "FatalHits");
            root["Combat"].ShouldNotBeNull()["Impacts"] = new JsonArray();
            hit["TargetId"] = First;
        }, problem: "RUN_SNAPSHOT_FATAL_HIT");
        CampSeamTests.RejectEdit(session: session, baseline: session.CaptureRunSnapshot(), edit: root =>
        {
            JsonObject row = Row(root: root, list: "Impacts");
            row["Kind"] = (int)ProjectileKind.Wildlife;
            row["Hit"] = null;
        }, problem: "RUN_SNAPSHOT_ARROW_IMPACT");
        foreach (ProjectileKind kind in new[] { ProjectileKind.Defense, ProjectileKind.Terrain })
        {
            CampGuardTests.Accept(session: Copy(session: session), baseline: session.CaptureRunSnapshot(), edit: root =>
            {
                JsonObject row = Row(root: root, list: "Impacts");
                row["Kind"] = (int)kind;
                row["Damage"] = 0;
                row["Hit"] = null;
            });
        }
    }

    private const string First = SpitAndAcidTests.First;
    private const string Second = "zombie-000002";
    private const string Person = SpitAndAcidTests.Person;
    private const string Near = "right.portal.1";
    private const string Tower = "right.tower.2";

    /// <summary>The dawn of day 2.</summary>
    private const long Dawn = 900_000;

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }

    private static CombatState Combat(FoundationSession session)
    {
        return Root(session: session).Combat;
    }

    private static decimal Standing(FoundationSession session, string id = First)
    {
        return SpitAndAcidTests.Standing(session: session, id: id);
    }

    private static decimal Health(FoundationSession session, string id)
    {
        return CampOrderTests.Defense(session: session, id: id).ShouldNotBeNull().Health;
    }

    private static ZombieRecord Record(FoundationSession session, string id = First)
    {
        return Root(session: session).Campaign.Zombies.Single(predicate: row => CampOrderTests.Same(left: row.Id,
                right: id));
    }

    /// <summary>Gets everything that a record says about the way of the zombie. The stop is a world place.</summary>
    private static (ZombieMode mode, string? destination, string? target, int direction, decimal? stop) Ordered(
            FoundationSession session, string id = First)
    {
        ZombieRecord record = Record(session: session, id: id);
        return (record.Mode, record.DestinationId, record.TargetId, record.Direction, record.StopX + 8000);
    }

    /// <summary>
    /// Gives a run whose only survivor stands far away on the left side, with one zombie of the type that has a lot of
    /// health and trousers.
    /// </summary>
    private static FoundationSession Zombie(string archetype, decimal at)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: -30_000);
        session.Step(elapsedMilliseconds: 1);
        ZombieArchetypeTests.Zombie(session: session, archetype: archetype, x: SpitAndAcidTests.Local(at: at),
                health: 1000).ShouldBe(expected: First);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-12", slot: "legs", owner: First);
        return session;
    }

    /// <summary>Builds the completed tower and moves its site to the same x, so its archer stands there.</summary>
    private static void Raise(FoundationSession session, long at)
    {
        _ = SpitAndAcidTests.Raise(session: session, id: Tower, at: at);
        CampOrderTests.EditStructure(session: session, id: Tower, edit: row => row["X"] = at);
    }

    private static FoundationSession Shambler(decimal at)
    {
        return Zombie(archetype: "shambler", at: at);
    }

    /// <summary>Adds a bow and 30 arrows in the hands of an archer.</summary>
    private static FoundationSession Archer(decimal at)
    {
        FoundationSession session = Zombie(archetype: "archer", at: at);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: First);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: First, quantity: 30);
        return session;
    }

    /// <summary>
    /// Sets the time of a run, as if it had come there by play: every earlier dusk and dawn acted. At a dusk or dawn
    /// itself, that one acted too.
    /// </summary>
    private static void SetClock(FoundationSession session, long at)
    {
        long dawn = at / Dawn * Dawn;
        bool night = at >= dawn + 600_000;
        int day = (int)(at / Dawn) + 1;
        CampOrderTests.Seed(session: session, edit: root =>
        {
            root["Elapsed"] = at;
            JsonObject clock = CampSeamTests.Section(root: root, name: "Clock");
            clock["Day"] = day;
            clock["Night"] = night;
            clock["PhaseStartedAt"] = night ? dawn + 600_000 : dawn;
            clock["PhaseEndsAt"] = dawn + (night ? Dawn : 600_000);
            clock["Processed"] = new JsonArray();
            JsonObject campaign = CampaignRootTests.Section(root: root);
            campaign["LastNightDay"] = night ? day : day - 1;
            campaign["LastDawnDay"] = day;
        });
    }

    /// <summary>Lets the dawn act in a step of 1 ms that ends at it.</summary>
    private static void Reach(FoundationSession session, long at)
    {
        SetClock(session: session, at: at - 1);
        session.Step(elapsedMilliseconds: 1);
        Root(session: session).ElapsedMilliseconds.ShouldBe(expected: at);
    }

    /// <summary>Gives a second session with the same run.</summary>
    private static FoundationSession Copy(FoundationSession session)
    {
        FoundationSession copy = SpitAndAcidTests.Field(person: -30_000);
        copy.TryRestoreRunSnapshot(data: session.CaptureRunSnapshot(), error: out string? error).ShouldBeTrue(
                customMessage: error);
        return copy;
    }

    /// <summary>Asserts that nothing in the run names the zombie as somebody who is still there or who died.</summary>
    private static void Gone(RunPublication root, string id)
    {
        bool Named(string? other)
        {
            return CampOrderTests.Same(left: other, right: id);
        }

        root.Population.Survivors.Any(predicate: row => Named(other: row.Id)).ShouldBeFalse();
        root.Campaign.Zombies.Any(predicate: row => Named(other: row.Id)).ShouldBeFalse();
        root.World.Hostiles.Any(predicate: row => Named(other: row.Id)).ShouldBeFalse();
        root.Inventory.CarriedBy(survivorId: id).ShouldBeEmpty();
        root.Camp.Guards.Slots.Any(predicate: row => Named(other: row.TargetId)).ShouldBeFalse();
        root.Camp.Guards.Attackers.Any(predicate: row => Named(other: row.SurvivorId)).ShouldBeFalse();
        root.Loot.Deaths.ContainsKey(key: id).ShouldBeFalse();
        root.Combat.FatalHits.Any(predicate: row => Named(other: row.TargetId)).ShouldBeFalse();
        RegularWaveTests.Valid(root: root);
    }

    private static JsonObject Row(JsonObject root, string list)
    {
        return root["Combat"].ShouldNotBeNull()[list].ShouldNotBeNull().AsArray().ShouldHaveSingleItem()
                .ShouldNotBeNull().AsObject();
    }

    /// <summary>Tries every ID that cannot be a zombie of this run as the source of the only row of a list.</summary>
    private static void Forge(FoundationSession session, string list, string problem, Action<JsonObject, string> edit,
            bool clear = false)
    {
        foreach (string id in new[]
        {
            "zombie-7", "zombie-1", "zombie-000000", "zombie-000003", "zombie-0000001", "zombie-+00001",
            "zombie-", "zombie", "Zombie-000001", "zombie-000001 ", "survivor-77", "hostile-a",
        })
        {
            CampSeamTests.RejectEdit(session: session, baseline: session.CaptureRunSnapshot(), edit: root =>
            {
                edit(arg1: Row(root: root, list: list), arg2: id);
                if (clear)
                {
                    root["Combat"].ShouldNotBeNull()["Impacts"] = new JsonArray();
                }
            }, problem: "RUN_SNAPSHOT_" + problem);
        }
    }
}
