using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks one search of the ground: its time, its draw, what becomes of the find and what ends the search
/// (specification 17.9, Foraging).
/// </summary>
[Trait("Tier", "1")]
public sealed class CampForageSearchTests
{
    /// <summary>A search takes 20 seconds, to the millisecond, and then uses one draw.</summary>
    [Fact]
    public void Search_TakesTwentySeconds()
    {
        FoundationSession session = Barren(x: Spot, ids: Second);
        Searching(session: session, work: 0, draws: 7, ids: Second);
        CampHuntTests.Stepped(session: session, elapsed: 19_999);
        (Trip(session: session, id: Second).ShouldNotBeNull().WorkMilliseconds, Works(session: session).ForageDraws)
                .ShouldBe(expected: (19_999, 7));
        CampHuntTests.Stepped(session: session, elapsed: 1);
        Trip(session: session, id: Second).ShouldBeNull();
        Works(session: session).ForageDraws.ShouldBe(expected: 8);
    }

    /// <summary>
    /// The find of the draw comes into the pack, and the gatherer brings it to the stash before it searches again.
    /// </summary>
    [Fact]
    public void Find_ComesToTheStash()
    {
        FoundationSession session = Barren(x: Spot, ids: Second);
        Searching(session: session, work: 19_000, draws: First(session: session, wanted: find => find is (Scraps, _)),
                ids: Second);
        CampHuntTests.Stepped(session: session);
        Carried(session: session, id: Second, definition: Scraps).ShouldBe(expected: 1);
        CampHuntTests.Until(session: session, done: () =>
        {
            Trip(session: session, id: Second).ShouldBeNull();
            return Stock(session: session, definition: Scraps) == 5 + 1;
        }, limit: 10);
        Carried(session: session, id: Second, definition: Scraps).ShouldBe(expected: 0);
    }

    /// <summary>
    /// After a search without a find the gatherer does not go home. It starts the next trip from where it stands, with
    /// the next draw.
    /// </summary>
    [Fact]
    public void EmptySearch_StartsTheNextTripFromTheSpot()
    {
        FoundationSession session = Barren(x: Spot, ids: Second);
        long empty = First(session: session, wanted: find => find is null);
        Searching(session: session, work: 19_000, draws: empty, ids: Second);
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Until(session: session, done: () => Trip(session: session, id: Second) is not null, limit: 2);
        CampSafetyTests.Position(session: session, id: Second).ShouldBeGreaterThan(expected: 12_000);
        Trip(session: session, id: Second).ShouldNotBeNull().X.ShouldBe(expected: 12_000 + ForageRandom.Distance(
                settings: Foraging(session: session), seed: Works(session: session).ForageSeed, counter: empty + 1));
    }

    /// <summary>A find that does not fit into the pack is lost, but its draw is used.</summary>
    [Fact]
    public void Find_WithoutRoom_IsLost()
    {
        FoundationSession session = Barren(x: 0);
        string bare = Bare(session: session, role: "gatherer");
        CampReservesTests.Place(session: session, survivorId: bare, x: Spot);
        long draws = First(session: session, wanted: find => find is not null);
        Searching(session: session, work: 19_000, draws: draws, ids: bare);
        int items = CampEquipmentTests.Totals(inventory: session.Inventory).Values.Sum();
        CampHuntTests.Stepped(session: session);
        session.Inventory.CarriedBy(survivorId: bare).ShouldBeEmpty();
        CampEquipmentTests.Totals(inventory: session.Inventory).Values.Sum().ShouldBe(expected: items);
        Works(session: session).ForageDraws.ShouldBe(expected: draws + 1);
    }

    /// <summary>Two gatherers never share a draw: their spots differ, and so do their finds.</summary>
    [Fact]
    public void TwoGatherers_UseTwoDraws()
    {
        FoundationSession session = Barren(x: 3000, ids: [Second, Third]);
        ForageSettings settings = Foraging(session: session);
        int seed = Works(session: session).ForageSeed;
        CampHuntTests.Stepped(session: session);
        ((string[])[Second, Third]).Select(selector: id => Trip(session: session, id: id)?.X).ShouldBe(
                expected: [12_000 + ForageRandom.Distance(settings: settings, seed: seed, counter: 0),
                    12_000 + ForageRandom.Distance(settings: settings, seed: seed, counter: 1)]);
        Works(session: session).ForageDraws.ShouldBe(expected: 2);
        session = Barren(x: Spot, ids: [Second, Third]);
        long draws = Counter(matches: counter => Find(session: session, counter: counter) is (Scraps, _)
                && Find(session: session, counter: counter + 1) is (Wood, _));
        Searching(session: session, work: 19_000, draws: draws, ids: [Second, Third]);
        CampHuntTests.Stepped(session: session);
        Carried(session: session, id: Second, definition: Scraps).ShouldBe(expected: 1);
        Carried(session: session, id: Third, definition: Wood).ShouldBe(expected: 1);
        Works(session: session).ForageDraws.ShouldBe(expected: draws + 2);
    }

    /// <summary>
    /// A run that is loaded in the middle of a search goes on exactly like the run that was saved: the same find at
    /// the same moment, and then the same next trip.
    /// </summary>
    [Fact]
    public void Restore_InTheMiddleOfASearch_FindsTheSame()
    {
        FoundationSession saved = Barren(x: Spot, ids: Second);
        Searching(session: saved, work: 10_000, draws: First(session: saved, wanted: find => find is (Arrows, _)),
                ids: Second);
        Go(session: saved, seconds: 3);
        FoundationSession loaded = Yard();
        loaded.TryRestoreRunSnapshot(data: saved.CaptureRunSnapshot(), error: out string? error).ShouldBeTrue(
                customMessage: error);
        Trip(session: loaded, id: Second).ShouldNotBeNull().WorkMilliseconds.ShouldBe(expected: 13_000);
        bool found = false;
        for (int step = 0; step < 30; step++)
        {
            CampHuntTests.Stepped(session: saved);
            CampHuntTests.Stepped(session: loaded);
            State(session: loaded).ShouldBe(expected: State(session: saved));
            found |= Carried(session: loaded, id: Second, definition: Arrows) > 0;
        }

        found.ShouldBeTrue();
        Trip(session: loaded, id: Second).ShouldNotBeNull();
    }

    /// <summary>
    /// Danger, nightfall, the bell, another job, a player and a meal end a search. The time is lost and nothing is
    /// found, also when the gatherer goes on with another search.
    /// </summary>
    [Theory]
    [InlineData("danger")]
    [InlineData("nightfall")]
    [InlineData("bell")]
    [InlineData("job")]
    [InlineData("player")]
    [InlineData("meal")]
    public void Interrupted_LosesTheTime(string cause)
    {
        FoundationSession session = Barren(x: 0);
        CampSafetyTests.StepTo(session: session, elapsed: cause is "nightfall" ? Dusk - 1000 : 10_000);
        CampReservesTests.Place(session: session, survivorId: Second, x: Spot, role: "gatherer");
        if (cause is "meal")
        {
            _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: "IT-08", quantity: 1);
            CampReservesTests.Exhaust(session: session, survivorId: Second, health: 50, stamina: 100);
        }

        int items = CampEquipmentTests.Totals(inventory: session.Inventory).Values.Sum();
        Searching(session: session, work: 15_000, draws: First(session: session, wanted: find => find is not null),
                ids: Second);
        Interrupt(session: session, cause: cause);
        for (int step = 0; step < 6; step++)
        {
            CampHuntTests.Stepped(session: session);
        }

        (Trip(session: session, id: Second)?.WorkMilliseconds ?? 0).ShouldBeLessThan(expected: 5000);
        CampEquipmentTests.Totals(inventory: session.Inventory).Values.Sum().ShouldBe(expected: cause is "meal"
                ? items - 1 : items);
    }

    /// <summary>
    /// The drawn distances are 4 to 14 u, and over many trips they reach nearly both ends.
    /// </summary>
    [Fact]
    public void Distance_IsFourToFourteenUnits()
    {
        ForageSettings settings = Foraging(session: Yard());
        long[] distances = [.. Enumerable.Range(start: 0, count: 3000).Select(selector: counter =>
                ForageRandom.Distance(settings: settings, seed: 11, counter: counter))];
        distances.Min().ShouldBeInRange(from: 4000, to: 4100);
        distances.Max().ShouldBeInRange(from: 13_900, to: 14_000);
    }

    /// <summary>
    /// The finds come by their weights: of 19 searches 7 find nothing, 4 potatoes, 2 arrows, 3 scraps and 3 wood. Every
    /// amount from the least to the most comes up, and no other one.
    /// </summary>
    [Fact]
    public void Find_FollowsTheWeights()
    {
        ForageSettings settings = Foraging(session: Yard());
        (string itemId, int quantity)?[] draws = [.. Enumerable.Range(start: 0, count: 19_000).Select(
                selector: counter => ForageRandom.Find(settings: settings, seed: 11, counter: counter))];
        foreach ((string? item, int weight, int[] amounts) in ((string?, int, int[])[])[(null, 7, [0]),
            ("IT-28", 4, [1, 2]), (Arrows, 2, [1, 2, 3]), (Scraps, 3, [1]), (Wood, 3, [1])])
        {
            int[] found = [.. draws.Where(predicate: draw => string.Equals(a: draw?.itemId, b: item,
                    comparisonType: StringComparison.Ordinal)).Select(selector: draw => draw?.quantity ?? 0)];
            found.Length.ShouldBeInRange(from: weight * 800, to: weight * 1200, customMessage: item);
            ((int[])[.. found.Distinct().Order()]).ShouldBe(expected: amounts, customMessage: item);
        }
    }

    /// <summary>
    /// The same run gives the same draws, and another run gives others. After its last value the counter starts again,
    /// so a run never comes to an end.
    /// </summary>
    [Fact]
    public void Draws_AreFixedByTheRunAndNeverEnd()
    {
        ForageSettings settings = Foraging(session: Yard());
        int run = ForageRandom.Seed(sessionKey: "run-1");
        ForageRandom.Seed(sessionKey: "run-1").ShouldBe(expected: run);
        Series(settings: settings, seed: run).ShouldBe(expected: Series(settings: settings, seed: run));
        Series(settings: settings, seed: ForageRandom.Seed(sessionKey: "run-2")).ShouldNotBe(
                expected: Series(settings: settings, seed: run));
        FoundationSession session = Barren(x: Spot, ids: Second);
        Searching(session: session, work: 19_000, draws: ForageRandom.LastCounter, ids: Second);
        CampHuntTests.Stepped(session: session);
        Works(session: session).ForageDraws.ShouldBe(expected: 0);
    }

    /// <summary>A spot 8 u outside the right border.</summary>
    private const long Spot = 20_000;

    private static void Interrupt(FoundationSession session, string cause)
    {
        switch (cause)
        {
            case "danger":
                CampSafetyTests.Threat(session: session, id: "zombie", x: Spot + 9000);
                break;
            case "bell":
                Alarm(session: session);
                break;
            case "job":
                CampRoleChangeTests.Role(session: session, sequence: 1, survivor: Second, role: "unassigned", price: 0)
                        .ShouldBe(expected: (CampActionStatus.Accepted, false));
                break;
            case "player":
                _ = SurvivorsDeathTests.Join(session: session);
                break;
        }
    }

    private static (string itemId, int quantity)? Find(FoundationSession session, long counter)
    {
        return ForageRandom.Find(settings: Foraging(session: session), seed: Works(session: session).ForageSeed,
                counter: counter);
    }

    /// <summary>Gets the first value of the draw counter whose search has the wanted find.</summary>
    private static long First(FoundationSession session, Predicate<(string itemId, int quantity)?> wanted)
    {
        return Counter(matches: counter => wanted(obj: Find(session: session, counter: counter)));
    }

    private static long Counter(Predicate<long> matches)
    {
        long counter = 0;
        while (!matches(obj: counter))
        {
            counter++;
            counter.ShouldBeLessThan(expected: 10_000);
        }

        return counter;
    }

    private static List<(long distance, (string itemId, int quantity)? find)> Series(ForageSettings settings, int seed)
    {
        return [.. Enumerable.Range(start: 0, count: 20).Select(selector: counter => (ForageRandom.Distance(
                settings: settings, seed: seed, counter: counter), ForageRandom.Find(settings: settings, seed: seed,
                        counter: counter)))];
    }

    /// <summary>Reads what a player could see of the forager and of its finds.</summary>
    private static (decimal x, CampActivityKind kind, ForageTrip? trip, long draws, int arrows, int stock) State(
            FoundationSession session)
    {
        return (CampSafetyTests.Position(session: session, id: Second), Doing(session: session, id: Second).kind,
                Trip(session: session, id: Second), Works(session: session).ForageDraws, Carried(session: session,
                        id: Second, definition: Arrows), Stock(session: session, definition: Arrows));
    }
}
