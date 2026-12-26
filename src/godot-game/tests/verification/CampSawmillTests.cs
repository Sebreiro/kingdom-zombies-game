using System;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the work in the sawmill by day: who goes inside, how much wood it makes and what stops it (specification
/// 17.9, Sawmill). The carry in the evening is in <see cref="CampSawmillCarryTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampSawmillTests
{
    /// <summary>
    /// A lumberjack gets its axe at the stash, walks to the sawmill and goes inside, on the first day and again after
    /// the night.
    /// </summary>
    [Fact]
    public void Day_LumberjackTakesAnAxeAndGoesInsideAgainAfterTheNight()
    {
        FoundationSession session = Yard();
        CampCrew.Building(session: session, kind: SiteKind.Sawmill).ShouldBe(expected: Sawmill);
        CampReservesTests.Place(session: session, survivorId: Second, x: CampSafetyTests.FireX, role: "lumberjack");
        CampHuntTests.Until(session: session, done: () => Inside(session: session, id: Second) is not null, limit: 12);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Sawing, Sawmill, 1));
        Hands(session: session, id: Second).ShouldBe(expected: [Axe]);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Sleep(session: session, ids: Second);
        Inside(session: session, id: Second).ShouldBe(expected: Main);
        CampSafetyTests.StepTo(session: session, elapsed: Dawn);
        CampHuntTests.Until(session: session, done: () => CampSafetyTests.Same(left: Inside(session: session,
                id: Second), right: Sawmill), limit: 12);
    }

    /// <summary>
    /// Without an axe nobody goes inside and no wood is made: the lumberjack waits. When the stash gets an axe, it
    /// takes it and goes to work.
    /// </summary>
    [Fact]
    public void NoAxe_LumberjackWaitsAndNoWoodIsMade()
    {
        FoundationSession session = Yard();
        CampRolesTests.Withdraw(session: session, definitions: [Axe]);
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        CampReservesTests.Place(session: session, survivorId: Second, x: 13_000, role: "lumberjack");
        for (int step = 0; step < 20; step++)
        {
            CampHuntTests.Stepped(session: session);
            Inside(session: session, id: Second).ShouldBeNull();
        }

        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.WaitingForEquipment);
        Stored(session: session).ShouldBe(expected: (0, 0));
        CampRolesTests.Stock(session: session, definition: Axe, quantity: 1);
        CampHuntTests.Until(session: session, done: () => Inside(session: session, id: Second) is not null, limit: 12);
        Stock(session: session, definition: Axe).ShouldBe(expected: 0);
    }

    /// <summary>
    /// A lumberjack whose axe is gone is outside at once and saws no moment longer. It gets another axe from the stash
    /// and goes on with the wood that was begun.
    /// </summary>
    [Fact]
    public void Inside_AxeIsGone_SawsNoMoreUntilItHasAnotherOne()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        Go(session: session, seconds: 10);
        Remove(session: session, itemId: Held(session: session, id: Second, definition: Axe).Id);
        Inside(session: session, id: Second).ShouldBeNull();
        CampHuntTests.Until(session: session, done: () =>
        {
            Stored(session: session).ShouldBe(expected: (0, 10_000));
            return Inside(session: session, id: Second) is not null;
        }, limit: 20);
        Hands(session: session, id: Second).ShouldBe(expected: [Axe]);
        CampHuntTests.Stepped(session: session);
        Stored(session: session).ShouldBe(expected: (0, 11_000));
    }

    /// <summary>The level limits the lumberjacks inside: two, four and six. One more stays outside.</summary>
    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 4)]
    [InlineData(3, 6)]
    public void Level_LimitsTheLumberjacksInside(int tier, int workers)
    {
        FoundationSession session = Yard();
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: tier);
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill, tier: tier);
        CampRecruitTests.Grow(session: session, count: 2, role: "unassigned");
        string[] crew = [.. session.Population.Ordinary().Select(selector: row => row.Id)
                .Order(comparer: StringComparer.Ordinal).Skip(count: 1).Take(count: workers + 1)];
        CampCrew.Employ(session: session, role: "lumberjack", ids: crew);
        foreach (string id in crew)
        {
            CampReservesTests.Place(session: session, survivorId: id, x: 13_000);
        }

        for (int step = 0; step < 5; step++)
        {
            CampHuntTests.Stepped(session: session);
            crew.Where(predicate: id => Inside(session: session, id: id) is not null)
                    .ShouldBe(expected: crew.Take(count: workers));
        }
    }

    /// <summary>
    /// A lumberjack that a player takes over stands outside at once, and its place inside is free for another one.
    /// </summary>
    [Fact]
    public void PlayerTakesALumberjack_ItsPlaceIsFree()
    {
        FoundationSession session = Sawing(tier: 1, ids: [Second, Third]);
        CampCrew.Employ(session: session, role: "lumberjack", ids: Fourth);
        CampReservesTests.Place(session: session, survivorId: Fourth, x: 13_000);
        Go(session: session, seconds: 2);
        Inside(session: session, id: Fourth).ShouldBeNull();
        _ = SurvivorsDeathTests.Join(session: session);
        session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId.ShouldBe(expected: Second);
        Inside(session: session, id: Second).ShouldBeNull();
        CampHuntTests.Until(session: session, done: () => Inside(session: session, id: Fourth) is not null, limit: 3);
        Inside(session: session, id: Third).ShouldBe(expected: Sawmill);
    }

    /// <summary>
    /// A lumberjack without work in a sawmill hauls loot: when it finds no place, when the store is full and when the
    /// sawmill was destroyed.
    /// </summary>
    [Theory]
    [InlineData("place")]
    [InlineData("store")]
    [InlineData("sawmill")]
    public void Outside_NothingToSaw_HaulsLoot(string missing)
    {
        FoundationSession session = missing is "place" ? Sawing(tier: 1, ids: [Third, Fourth]) : Yard();
        if (missing is "store")
        {
            _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
            Store(session: session, wood: 20);
        }
        else if (missing is "sawmill")
        {
            CampRepairTests.Destroyed(session: session, id: Sawmill, lastTier: 1);
        }

        CampCrew.Employ(session: session, role: "lumberjack", ids: Second);
        CampReservesTests.Place(session: session, survivorId: Second, x: 13_000);

        _ = CampHaulTests.Pile(session: session, pileId: "loot", x: 14_000, items: [("IT-01", 5)]);
        int money = Stock(session: session, definition: "IT-01");
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Hauling);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: "IT-01") == money + 5,
                limit: 12);
    }

    /// <summary>
    /// Each lumberjack inside makes one wood in 60 seconds of daylight, to the millisecond, so two make it in 30.
    /// </summary>
    [Theory]
    [InlineData(1, 60_000)]
    [InlineData(2, 30_000)]
    public void Wood_IsMadeInSixtySecondsOfOneLumberjack(int crew, int milliseconds)
    {
        FoundationSession session = Sawing(tier: 1, ids: [.. new[] { Second, Third }.Take(count: crew)]);
        CampHuntTests.Stepped(session: session, elapsed: milliseconds - 1);
        Stored(session: session).ShouldBe(expected: (0, 60_000 - crew));
        CampHuntTests.Stepped(session: session, elapsed: 1);
        Stored(session: session).ShouldBe(expected: (1, 0));
    }

    /// <summary>One long step and many short ones make the same wood, also with a wood that is only begun.</summary>
    [Fact]
    public void LongStep_MakesTheSameWoodAsShortSteps()
    {
        FoundationSession first = Sawing(tier: 1, ids: [Second, Third]);
        FoundationSession second = Sawing(tier: 1, ids: [Second, Third]);
        CampHuntTests.Stepped(session: first, elapsed: 100_000);
        foreach (int elapsed in (int[])[7, 29_993, 1, 30_000, 333, 39_666])
        {
            CampHuntTests.Stepped(session: second, elapsed: elapsed);
        }

        Stored(session: first).ShouldBe(expected: (3, 20_000));
        Stored(session: second).ShouldBe(expected: (3, 20_000));
    }

    /// <summary>
    /// A step that goes over nightfall gives the sawmill only its daylight: the lumberjack inside since second 1
    /// saws 599 seconds, which is nine wood and 59 seconds.
    /// </summary>
    [Fact]
    public void StepOverNightfall_CountsOnlyTheDaylight()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk + 10_000);
        Stored(session: session).ShouldBe(expected: (9, 59_000));
        CampSafetyTests.StepTo(session: session, elapsed: Dawn - 1);
        Stored(session: session).ShouldBe(expected: (9, 59_000));
    }

    /// <summary>
    /// A full store stops the saw, and the wood that was begun is lost. The lumberjacks inside wait there, and nobody
    /// carries wood by day.
    /// </summary>
    [Fact]
    public void FullStore_StopsTheSawAndTheCrewWaitsInside()
    {
        FoundationSession session = Sawing(tier: 1, ids: [Second, Third]);
        Store(session: session, wood: 19, work: 59_000);
        for (int step = 0; step < 30; step++)
        {
            CampHuntTests.Stepped(session: session);
            Stored(session: session).ShouldBe(expected: (20, 0));
            Inside(session: session, id: Second).ShouldBe(expected: Sawmill);
            Inside(session: session, id: Third).ShouldBe(expected: Sawmill);
        }

        Stock(session: session, definition: Wood).ShouldBe(expected: 5);
    }

    /// <summary>
    /// The sawmill works exactly while it is day, a lumberjack is inside and the store has room.
    /// </summary>
    [Fact]
    public void Working_NeedsTheDayACrewAndRoomInTheStore()
    {
        FoundationSession session = Yard();
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        CampHuntTests.Stepped(session: session);
        Row(session: session, id: Sawmill).Working.ShouldBe(expected: false);
        session = Sawing(tier: 1, ids: Second);
        Row(session: session, id: Sawmill).Working.ShouldBe(expected: true);
        CampSafetyTests.StepTo(session: session, elapsed: Evening - 1);
        Row(session: session, id: Sawmill).Working.ShouldBe(expected: true);
        CampHuntTests.Stepped(session: session, elapsed: 1);
        Row(session: session, id: Sawmill).Working.ShouldBe(expected: false);
        session = Sawing(tier: 1, ids: Second);
        Store(session: session, wood: 20);
        Row(session: session, id: Sawmill).Working.ShouldBe(expected: false);
    }

    /// <summary>
    /// An upgrade does not stop the saw. When a worker finishes it, the store keeps its wood and has the size of the
    /// new level.
    /// </summary>
    [Fact]
    public void Upgrade_KeepsTheStoreAndTheCrewSawsOn()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        Store(session: session, wood: 7);
        CampRepairTests.Seat(session: session, id: Sawmill, tier: 1, last: 1, order: CampOrderTests.OrderJson(
                kind: SiteOrderKind.Upgrade, tier: 2, paid: 100, total: 60, done: 50), body: CampRepairTests.Body(
                        id: Sawmill, x: 13_100, completed: true, living: true, health: 250, maximum: 250));
        CampCrew.Workers(session: session, ids: Third);
        CampReservesTests.Place(session: session, survivorId: Third, x: 13_000);
        int seconds = 0;
        CampHuntTests.Until(session: session, done: () =>
        {
            Inside(session: session, id: Second).ShouldBe(expected: Sawmill);
            Stored(session: session).ShouldBe(expected: (7, seconds * 1000));
            seconds++;
            return CampOrderTests.Structure(session: session, id: Sawmill).CompletedTier == 2;
        }, limit: 20);
        (Row(session: session, id: Sawmill).Wood, Row(session: session, id: Sawmill).WoodLimit)
                .ShouldBe(expected: (7, 40));
    }

    /// <summary>
    /// When the sawmill falls, the lumberjacks inside are outside at once, unharmed and where they went in. The wood
    /// in the store is lost.
    /// </summary>
    [Fact]
    public void SawmillFalls_CrewIsOutsideUnharmedAndTheStoreIsLost()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        Store(session: session, wood: 12, work: 5000);
        Fall(session: session, id: Sawmill);
        (Inside(session: session, id: Second), SurvivorsMeleeTests.Survivor(session: session, id: Second).Health,
                CampSafetyTests.Position(session: session, id: Second)).ShouldBe(expected: (null, 100, 13_000));
        CampHuntTests.Stepped(session: session);
        Works(session: session).Stores.ShouldBeEmpty();
        Stock(session: session, definition: Wood).ShouldBe(expected: 5);
    }

    /// <summary>
    /// A lumberjack inside is like a sleeper: a zombie beside it does not hit it, nobody sees it in the world, and it
    /// saws on.
    /// </summary>
    [Fact]
    public void Inside_ZombieBesideIt_IsNotSeenNotHitAndSawsOn()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        CampSafetyTests.Threat(session: session, id: "zombie", x: 13_500);
        CombatOutcome swing = session.AttackUncontrolled(survivorId: "zombie", sequence: 1);
        (swing.Status, swing.Hits.IsDefaultOrEmpty).ShouldBe(expected: (CombatStatus.Accepted, true));
        Go(session: session, seconds: 5);
        SurvivorsMeleeTests.Survivor(session: session, id: Second).Health.ShouldBe(expected: 100);
        Inside(session: session, id: Second).ShouldBe(expected: Sawmill);
        Stored(session: session).ShouldBe(expected: (0, 5000));
        session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Actors").EnumerateArray()
                .ShouldNotContain(elementPredicate: row => row.GetProperty(propertyName: "Id").GetString() == Second);
    }

    /// <summary>
    /// The way to the sawmill is not safe while a zombie is near it: nobody walks there, and the building says that
    /// danger is the reason. When the zombie is gone, the lumberjack goes to work.
    /// </summary>
    [Fact]
    public void WayIsNotSafe_LumberjackWaitsAndTheBuildingSaysWhy()
    {
        FoundationSession session = Yard();
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        CampCrew.Employ(session: session, role: "lumberjack", ids: Second);
        CampSafetyTests.Threat(session: session, id: "zombie", x: 24_000);
        for (int step = 0; step < 5; step++)
        {
            CampHuntTests.Stepped(session: session);
            CampSafetyTests.Position(session: session, id: Second).ShouldBe(expected: CampSafetyTests.FireX);
            Row(session: session, id: Sawmill).Waiting.ShouldBe(expected: WorksWaiting.Danger);
        }

        Leave(session: session, hostile: "zombie");
        CampHuntTests.Until(session: session, done: () => Inside(session: session, id: Second) is not null, limit: 10);
        Row(session: session, id: Sawmill).Waiting.ShouldBeNull();
    }

    /// <summary>
    /// The bell ends the work, but the wood and the work in the store stay. After the alarm the lumberjack goes inside
    /// again and goes on where it stopped.
    /// </summary>
    [Fact]
    public void AlarmEnds_LumberjackGoesOnWithTheBegunWood()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        Store(session: session, wood: 3, work: 40_000);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        Inside(session: session, id: Second).ShouldBeNull();
        (int wood, decimal begun) = Stored(session: session);
        wood.ShouldBe(expected: 3);
        begun.ShouldBeGreaterThanOrEqualTo(expected: 40_000);
        Calm(session: session);
        CampHuntTests.Until(session: session, done: () => Inside(session: session, id: Second) is not null, limit: 15);
        Stored(session: session).ShouldBe(expected: (3, begun));
        CampHuntTests.Stepped(session: session);
        Stored(session: session).ShouldBe(expected: (3, begun + 1000));
    }

    /// <summary>A lumberjack with goods brings them to the stash first and does not saw before that.</summary>
    [Fact]
    public void Goods_GoToTheStashBeforeTheSaw()
    {
        FoundationSession session = Yard();
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        CampCrew.Employ(session: session, role: "lumberjack", ids: Second);
        CampReservesTests.Place(session: session, survivorId: Second, x: 13_000);
        _ = Goods(session: session, id: Second);
        CampHuntTests.Until(session: session, done: () =>
        {
            Doing(session: session, id: Second).kind.ShouldNotBe(expected: CampActivityKind.Sawing);
            return Stock(session: session, definition: Scraps) == 7;
        }, limit: 8);
        CampHuntTests.Until(session: session, done: () => Inside(session: session, id: Second) is not null, limit: 8);
    }
}
