using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks what holds for a survivor inside a building at night, and every way out of it (specification 17.9, Night
/// shelter and Inside a building).
/// </summary>
[Trait("Tier", "1")]
public sealed class CampNightRestTests
{
    /// <summary>
    /// A zombie beside the sleepers strikes and shoots, and nobody inside is hit. A sleeper cannot strike either. A
    /// sleeper with a bow and no arrows does not change its weapon and drops nothing, although the zombie is near.
    /// </summary>
    [Fact]
    public void Sleeper_ZombieBesideIt_IsNotHitAndDoesNotFight()
    {
        FoundationSession session = Camp();
        CampReservesTests.Place(session: session, survivorId: Owner, x: 9000);
        _ = CampCrew.Give(session: session, survivorId: Second, item: "IT-07");
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Sleep(session: session, ids: _others);
        CampSafetyTests.Threat(session: session, id: "zombie", x: -1500);
        CampStructureTests.Archer(session: session, position: -500, arrows: 1);
        CombatOutcome swing = session.AttackUncontrolled(survivorId: "zombie", sequence: 1);
        (swing.Status, swing.Hits.IsDefaultOrEmpty).ShouldBe(expected: (CombatStatus.Accepted, true));
        CampRepairTests.Fire(session: session, id: "archer", sequence: 1, at: -2000);
        session.AttackUncontrolled(survivorId: Second, sequence: 1).Status.ShouldBe(expected: CombatStatus.Rejected);
        for (int step = 0; step < 5; step++)
        {
            CampHuntTests.Stepped(session: session);
        }

        foreach (string id in _others)
        {
            (Inside(session: session, id: id), SurvivorsMeleeTests.Survivor(session: session, id: id).Health)
                    .ShouldBe(expected: (Main, 100), customMessage: id);
        }

        SurvivorsMeleeTests.Survivor(session: session, id: "zombie").Health.ShouldBe(expected: 100);
        Hands(session: session, id: Second).ShouldBe(expected: ["IT-07"]);
        CampSafetyTests.Root(session: session).World.Anchors.Any(predicate: anchor => anchor.Id.StartsWith(
                value: Second, comparisonType: StringComparison.Ordinal)).ShouldBeFalse();
    }

    /// <summary>
    /// Nobody sees a survivor that is inside: it is not among the figures of the world and its things cannot be
    /// opened. The list of the people of the camp still has it.
    /// </summary>
    [Fact]
    public void Sleeper_IsNoFigureOfTheWorldButStaysInTheListOfThePeople()
    {
        FoundationSession session = Camp();
        Listed(session: session, list: "Actors").ShouldBe(expected: [Owner, .. _others]);
        Reachable(session: session).ShouldBe(expected: _others);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Listed(session: session, list: "Actors").ShouldBe(expected: [Owner]);
        Reachable(session: session).ShouldBeEmpty();
        Listed(session: session, list: "People").ShouldBe(expected: [Owner, .. _others]);
    }

    /// <summary>
    /// A hungry sleeper sleeps on and does not eat, although it has food. In the morning it is outside, where it lay
    /// down, and eats. The hunger comes three seconds before dawn, because the rest of a whole night heals it.
    /// </summary>
    [Fact]
    public void Dawn_EverybodyIsOutsideAgainAndAHungrySleeperEats()
    {
        FoundationSession session = Camp();
        _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: "IT-10", quantity: 2);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        CampSafetyTests.StepTo(session: session, elapsed: Dawn - 3000);
        CampReservesTests.Exhaust(session: session, survivorId: Second, health: 40, stamina: 100);
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Stepped(session: session);
        CampSafetyTests.StepTo(session: session, elapsed: Dawn - 1);
        foreach (string id in _others)
        {
            Inside(session: session, id: id).ShouldBe(expected: Main, customMessage: id);
        }

        Carried(session: session, id: Second, definition: "IT-10").ShouldBe(expected: 2);
        CampSafetyTests.StepTo(session: session, elapsed: Dawn);
        foreach (string id in _others)
        {
            Inside(session: session, id: id).ShouldBeNull(customMessage: id);
            CampSafetyTests.Position(session: session, id: id).ShouldBe(expected: CampSafetyTests.FireX,
                    customMessage: id);
        }

        CampHuntTests.Until(session: session, done: () => Carried(session: session, id: Second, definition: "IT-10")
                < 2, limit: 10);
    }

    /// <summary>
    /// A zombie stands at the building all night. Rest heals nobody near a hostile, so a sleeper with 40 of 100
    /// health stays hungry the whole night. It sleeps on and eats nothing of its food. The zombie is gone one second
    /// before dawn, and in the morning the survivor eats.
    /// </summary>
    [Fact]
    public void Night_ZombieAtTheBuilding_HungrySleeperEatsOnlyInTheMorning()
    {
        FoundationSession session = Camp();
        _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: "IT-10", quantity: 2);
        CampReservesTests.Place(session: session, survivorId: Owner, x: 9000);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Sleep(session: session, ids: _others);
        CampSafetyTests.Threat(session: session, id: "zombie", x: -1500);
        CampReservesTests.Exhaust(session: session, survivorId: Second, health: 40, stamina: 100);
        while (CampSafetyTests.Root(session: session).ElapsedMilliseconds < Dawn - 1000)
        {
            CampHuntTests.Stepped(session: session);
            (Inside(session: session, id: Second), Carried(session: session, id: Second, definition: "IT-10"),
                    SurvivorsMeleeTests.Survivor(session: session, id: Second).Health).ShouldBe(expected: (Main, 2,
                            40));
        }

        Leave(session: session, hostile: "zombie");
        CampSafetyTests.StepTo(session: session, elapsed: Dawn);
        Inside(session: session, id: Second).ShouldBeNull();
        CampHuntTests.Until(session: session, done: () => Carried(session: session, id: Second, definition: "IT-10")
                < 2, limit: 10);
    }

    /// <summary>A sleeper without a job takes nothing from the stash all night, although it sleeps beside it.</summary>
    [Fact]
    public void Sleeper_WithoutAJob_TakesNothingFromTheStash()
    {
        FoundationSession session = Asleep();
        RunInventory before = session.Inventory;
        for (int step = 0; step < 30; step++)
        {
            CampHuntTests.Stepped(session: session);
        }

        session.Inventory.Items.ShouldBe(expected: before.Items);
    }

    /// <summary>
    /// When the building falls, everybody inside is outside at once and unharmed, and goes to the other building.
    /// </summary>
    [Fact]
    public void Night_BarracksFalls_SleepersAreOutsideUnharmedAndGoToTheMainBuilding()
    {
        FoundationSession session = Barracked(people: 5);
        RunWorld world = CampSafetyTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: [.. world.Defenses.Select(selector: row =>
                CampSafetyTests.Same(left: row.Id, right: Barracks) ? row with { Living = false, Health = 0 }
                        : row)])).ShouldBeTrue();
        foreach (string id in _others)
        {
            Inside(session: session, id: id).ShouldBeNull(customMessage: id);
            SurvivorsMeleeTests.Survivor(session: session, id: id).Health.ShouldBe(expected: 100, customMessage: id);
        }

        Sleep(session: session, ids: _others);
        foreach (string id in _others)
        {
            Inside(session: session, id: id).ShouldBe(expected: Main, customMessage: id);
        }
    }

    /// <summary>
    /// A barracks with fewer places than sleepers keeps the first ones in the order of their ids. The others step
    /// out and go to the main building.
    /// </summary>
    [Fact]
    public void Night_BarracksHasFewerPlaces_TheLastSleepersGoToTheMainBuilding()
    {
        FoundationSession session = Barracked(people: 12, tier: 2);
        _ = CampCrew.Building(session: session, kind: SiteKind.Barracks, tier: 1);
        CampHuntTests.Stepped(session: session);
        CampShelter.Inside(population: session.Population, buildingId: Barracks).ShouldBe(expected: 10);
        Sleep(session: session, ids: ["survivor-12", "survivor-13"]);
        Inside(session: session, id: "survivor-12").ShouldBe(expected: Main);
        Inside(session: session, id: "survivor-13").ShouldBe(expected: Main);
        CampShelter.Inside(population: session.Population, buildingId: Barracks).ShouldBe(expected: 10);
    }

    /// <summary>
    /// A sleeper that gets a guard job is outside with the job change and frees its place at once. It takes a weapon
    /// from the stash and guards in the same night. A sleeper that gets another job sleeps on.
    /// </summary>
    [Fact]
    public void Night_JobChangeOfASleeper_OnlyANewGuardGetsUp()
    {
        FoundationSession session = Barracked(people: 10);
        CampReservesTests.Place(session: session, survivorId: Owner, x: CampSafetyTests.FireX);
        _ = CampRecruitTests.Fund(session: session, amount: 23);
        Free(session: session).ShouldBeFalse();
        CampRoleChangeTests.Role(session: session, sequence: 1, survivor: Second, role: "gatherer", price: 8)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampHuntTests.Stepped(session: session);
        Inside(session: session, id: Second).ShouldBe(expected: Barracks);
        Free(session: session).ShouldBeFalse();
        CampRoleChangeTests.Role(session: session, sequence: 2, survivor: Third, role: "melee-warrior", price: 15)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Inside(session: session, id: Third).ShouldBeNull();
        Free(session: session).ShouldBeTrue();
        CampRolesTests.NoUpgrades(session: session);
        CampHuntTests.Until(session: session, done: () =>
        {
            Inside(session: session, id: Third).ShouldBeNull();
            return Doing(session: session, id: Third).kind == CampActivityKind.Guarding;
        }, limit: 30);
        Hands(session: session, id: Third).ShouldNotBeEmpty();
        CampSafetyTests.Root(session: session).Camp.Clock.Night.ShouldBeTrue();
        Inside(session: session, id: Second).ShouldBe(expected: Barracks);
    }

    /// <summary>
    /// A player that takes a sleeper is outside with it at once, and its place is free. When the player leaves and
    /// somebody else has taken the place, the survivor goes to the other building.
    /// </summary>
    [Fact]
    public void Night_PlayerTakesASleeper_IsOutsideAndGoesInAgainWhenThePlayerLeaves()
    {
        FoundationSession session = Barracked(people: 10);
        CampReservesTests.Place(session: session, survivorId: Owner, x: CampSafetyTests.FireX);
        _ = SurvivorsDeathTests.Join(session: session);
        string taken = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        Inside(session: session, id: taken).ShouldBeNull();
        CampShelter.Inside(population: session.Population, buildingId: Barracks).ShouldBe(expected: 9);
        Free(session: session).ShouldBeTrue();
        _ = CampRecruitTests.Fund(session: session, amount: 12);
        CampRecruitTests.Recruit(session: session, sequence: 1).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
        CampReservesTests.Place(session: session, survivorId: "survivor-12", x: -6700);
        CampHuntTests.Stepped(session: session);
        Inside(session: session, id: "survivor-12").ShouldBe(expected: Barracks);
        Inside(session: session, id: taken).ShouldBeNull();
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        Sleep(session: session, ids: taken);
        Inside(session: session, id: taken).ShouldBe(expected: Main);
        CampShelter.Inside(population: session.Population, buildingId: Barracks).ShouldBe(expected: 10);
    }

    /// <summary>
    /// By day nobody shelters: a record of the night that is left over ends in the next step and lets nobody in.
    /// </summary>
    [Fact]
    public void Day_LeftOverShelteringRecord_EndsAndLetsNobodyIn()
    {
        FoundationSession session = Camp();
        Record(session: session, id: Second, kind: CampActivityKind.Sheltering, target: Main, stage: 1);
        Inside(session: session, id: Second).ShouldBeNull();
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Idle);
        Inside(session: session, id: Second).ShouldBeNull();
    }

    private static readonly string[] _others = [Second, Third, Fourth, Fifth, Sixth];

    /// <summary>
    /// Starts the first night with a barracks and this many people, all asleep in it. The player is 9 u to the right
    /// of the main building.
    /// </summary>
    private static FoundationSession Barracked(int people, int tier = 1)
    {
        FoundationSession session = Camp();
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: tier);
        CampCrew.Building(session: session, kind: SiteKind.Barracks, tier: tier).ShouldBe(expected: Barracks);
        CampReservesTests.Place(session: session, survivorId: Owner, x: 9000);
        foreach (string id in _others)
        {
            CampReservesTests.Place(session: session, survivorId: id, x: -6700);
        }

        CampRecruitTests.Grow(session: session, count: people - 5, role: "unassigned");
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        CampShelter.Inside(population: session.Population, buildingId: Barracks).ShouldBe(expected: people);
        return session;
    }

    /// <summary>Is true when the barracks has a place for somebody who holds none there.</summary>
    private static bool Free(FoundationSession session)
    {
        RunPublication root = CampSafetyTests.Root(session: session);
        return CampShelter.Free(population: root.Population, camp: root.Camp, world: root.World,
                definitions: root.Definitions, structure: CampOrderTests.Structure(session: session, id: Barracks),
                survivorId: Owner);
    }

    private static string[] Listed(FoundationSession session, string list)
    {
        JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
        return [.. world.GetProperty(propertyName: list).EnumerateArray().Select(selector: row => row.GetProperty(
                propertyName: "Id").GetString().ShouldNotBeNull()).Order(comparer: StringComparer.Ordinal)];
    }

    /// <summary>Lists the survivors whose things the player can open from where it stands.</summary>
    private static string[] Reachable(FoundationSession session)
    {
        RunPublication root = CampSafetyTests.Root(session: session);
        return [.. RunExternalAccess.Nearby(current: root, participant: root.Snapshot.Participants.Single())
                .Where(predicate: target => target.Kind == WorldAccess.Npc).Select(selector: target => target.Id)
                .Order(comparer: StringComparer.Ordinal)];
    }
}
