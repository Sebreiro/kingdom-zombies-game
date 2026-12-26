using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks when a gatherer goes out to search the ground and where it searches (specification 17.9, Foraging). The
/// search itself and its finds are in <see cref="CampForageSearchTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampForagingTests
{
    /// <summary>
    /// Without a berry or fruit the gatherer searches outside the nearer border, at the drawn distance from it. In the
    /// middle of the camp it takes the left one. One trip uses one draw.
    /// </summary>
    [Theory]
    [InlineData(3000, 1)]
    [InlineData(-3000, -1)]
    [InlineData(0, -1)]
    public void Trip_GoesOutsideTheNearerBorder(int x, int side)
    {
        FoundationSession session = Barren(x: x, ids: Second);
        long distance = Distance(session: session, counter: 0);
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Foraging);
        Trip(session: session, id: Second).ShouldNotBeNull().X.ShouldBe(expected: side * (Border + distance));
        Works(session: session).ForageDraws.ShouldBe(expected: 1);
    }

    /// <summary>
    /// With a zombie near the first spot the gatherer goes to the other border, at the same distance. That is still
    /// one draw.
    /// </summary>
    [Fact]
    public void Trip_NearerSpotIsNotSafe_GoesToTheOtherBorder()
    {
        FoundationSession session = Barren(x: 3000, ids: Second);
        long spot = Border + Distance(session: session, counter: 0);
        CampSafetyTests.Threat(session: session, id: "right", x: spot + 5000);
        CampHuntTests.Stepped(session: session);
        Trip(session: session, id: Second).ShouldNotBeNull().X.ShouldBe(expected: -spot);
        Works(session: session).ForageDraws.ShouldBe(expected: 1);
    }

    /// <summary>With a zombie near both spots nobody goes out, and no draw is used.</summary>
    [Fact]
    public void Trip_BothSpotsAreNotSafe_NobodyGoesOut()
    {
        FoundationSession session = Barren(x: 3000, ids: Second);
        long spot = Border + Distance(session: session, counter: 0);
        CampSafetyTests.Threat(session: session, id: "right", x: spot + 5000);
        CampSafetyTests.Threat(session: session, id: "left", x: -spot - 5000);
        for (int step = 0; step < 5; step++)
        {
            CampHuntTests.Stepped(session: session);
            NoTrip(session: session, id: Second);
        }

        Works(session: session).ForageDraws.ShouldBe(expected: 0);
    }

    /// <summary>
    /// A portal stands before the drawn spot: then the gatherer searches at the least distance. With the portal before
    /// that place too, it goes to the other border. In the real camp every portal is farther away, so the test puts
    /// one there.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Trip_PortalBeforeTheSpot_IsShorterOrOnTheOtherSide(bool room)
    {
        const long Least = 4000;
        FoundationSession session = Barren(x: 3000, ids: Second);
        long distance = Distance(session: session, counter: 0);
        distance.ShouldBeGreaterThan(expected: Least);
        long portal = Border + (room ? distance : Least) - 1;
        CampPolicyContext context = CampHuntTests.Context(session: session);
        CampBundle bundle = context.Candidate;
        var barrier = new WorldSurvivorBarrier(id: "near.portal", minimum: new WorldPoint(x: portal, y: -6000),
                maximum: new WorldPoint(x: portal + 2000, y: 64_000));
        CampPolicyOutcome? outcome = ForageDuty.Decide(context: context with
        {
            Candidate = new CampBundle(camp: bundle.Camp, population: bundle.Population, inventory: bundle.Inventory,
                    world: bundle.World.WithSurvivorBarriers(barriers: [barrier]), combat: bundle.Combat),
        }, survivor: SurvivorsMeleeTests.Survivor(session: session, id: Second), activity:
                CampReservesTests.Activity(session: session, survivorId: Second));
        CampWorksState works = outcome.ShouldNotBeNull().Candidate.Camp.Works;
        works.Trips.Single().X.ShouldBe(expected: room ? Border + Least : -Border - distance);
        works.ForageDraws.ShouldBe(expected: 1);
    }

    /// <summary>
    /// A trip starts only when the daylight is enough for the way to the spot, the search of 20 seconds, the way back
    /// to the border and one second more. One millisecond less, and nobody goes out. A load above the soft limit makes
    /// both ways longer, and the heaviest find makes the way back still longer.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Trip_NeedsDaylightForBothWaysAndTheSearch(bool loaded)
    {
        FoundationSession session = Late(loaded: loaded, spare: 0);
        CampHuntTests.Stepped(session: session, elapsed: 1);
        Trip(session: session, id: Second).ShouldNotBeNull();
        session = Late(loaded: loaded, spare: -1);
        CampHuntTests.Stepped(session: session, elapsed: 1);
        NoTrip(session: session, id: Second);
    }

    /// <summary>
    /// The search is at the drawn place and not as soon as the reach allows: in short steps the gatherer stops less
    /// than one step before the spot, so it is 4 to 14 u outside the border.
    /// </summary>
    [Fact]
    public void Search_IsAtTheDrawnSpot()
    {
        FoundationSession session = Barren(x: 9000, ids: Second);
        long spot = Border + Distance(session: session, counter: 0);
        for (int step = 0; Doing(session: session, id: Second).stage == 0; step++)
        {
            step.ShouldBeLessThan(expected: 100);
            CampHuntTests.Stepped(session: session, elapsed: 100);
        }

        CampSafetyTests.Position(session: session, id: Second).ShouldBeInRange(from: spot - 300, to: spot);
        CampHuntTests.Stepped(session: session, elapsed: 100);
        CampSafetyTests.Position(session: session, id: Second).ShouldBeInRange(from: spot - 300, to: spot);
        Trip(session: session, id: Second).ShouldNotBeNull().WorkMilliseconds.ShouldBe(expected: 100);
    }

    /// <summary>A gatherer without any pocket could bring nothing home, so it makes no trip and uses no draw.</summary>
    [Fact]
    public void Trip_NoRoomForAnyFind_NobodyGoesOut()
    {
        FoundationSession session = Barren(x: 3000);
        string bare = Bare(session: session, role: "gatherer");
        CampReservesTests.Place(session: session, survivorId: bare, x: 3000);
        for (int step = 0; step < 5; step++)
        {
            CampHuntTests.Stepped(session: session);
            NoTrip(session: session, id: bare);
        }

        Works(session: session).ForageDraws.ShouldBe(expected: 0);
    }

    /// <summary>A gatherer whose pockets are full of loot empties them at the stash before it goes out.</summary>
    [Fact]
    public void Trip_FullPockets_AreEmptiedFirst()
    {
        FoundationSession session = Barren(x: 7000, ids: Second);
        _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: Scraps, quantity: 60);
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Hauling, RunWorld.StashId,
                RoomWalk.Stage));
        CampHuntTests.Until(session: session, done: () => Trip(session: session, id: Second) is not null, limit: 6);
        Stock(session: session, definition: Scraps).ShouldBe(expected: 5 + 60);
    }

    /// <summary>
    /// A gatherer that can search leaves the loot to the others. When the daylight is too short for a trip, it hauls.
    /// </summary>
    [Theory]
    [InlineData(1000, false)]
    [InlineData(Dusk - 20_000, true)]
    public void Loot_IsForAGathererThatCannotSearch(long now, bool hauls)
    {
        FoundationSession session = Barren(x: 3000);
        CampSafetyTests.StepTo(session: session, elapsed: now - 1);
        CampReservesTests.Place(session: session, survivorId: Second, x: 3000, role: "gatherer");
        _ = CampHaulTests.Pile(session: session, pileId: "loot", x: 7000, items: [("IT-01", 5)]);
        CampHuntTests.Stepped(session: session, elapsed: 1);
        Doing(session: session, id: Second).kind.ShouldBe(expected: hauls ? CampActivityKind.Hauling
                : CampActivityKind.Foraging);
    }

    /// <summary>By day a gatherer that is outside with nothing to do walks home to the stash.</summary>
    [Fact]
    public void Outside_NothingToDo_WalksHome()
    {
        FoundationSession session = Barren(x: 0);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk - 20_000);
        CampReservesTests.Place(session: session, survivorId: Second, x: 20_000, role: "gatherer");
        CampHuntTests.Until(session: session, done: () => CampSafetyTests.Position(session: session, id: Second)
                <= 3000, limit: 8);
        CampSafetyTests.Root(session: session).Camp.Clock.Night.ShouldBeFalse();
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Idle);
    }

    /// <summary>The border of a camp without walls, in thousandths of a unit from the middle.</summary>
    private const long Border = 12_000;

    private static long Distance(FoundationSession session, long counter)
    {
        return ForageRandom.Distance(settings: Foraging(session: session), seed: Works(session: session).ForageSeed,
                counter: counter);
    }

    private static void NoTrip(FoundationSession session, string id)
    {
        Trip(session: session, id: id).ShouldBeNull();
        Doing(session: session, id: id).kind.ShouldNotBe(expected: CampActivityKind.Foraging);
    }

    /// <summary>
    /// A gatherer on the right border one millisecond before its last chance to go out, with this much time to spare.
    /// The loaded one carries more than 20 kg: an armor, two bats and wood.
    /// </summary>
    private static FoundationSession Late(bool loaded, long spare)
    {
        FoundationSession session = Barren(x: 0);
        if (loaded)
        {
            _ = CampReservesTests.Wear(session: session, survivorId: Second, slot: "body-armor",
                    definitionId: "IT-20");
            _ = CampReservesTests.Wear(session: session, survivorId: Second, slot: "left-hand",
                    definitionId: "IT-06");
            _ = CampReservesTests.Wear(session: session, survivorId: Second, slot: "right-hand",
                    definitionId: "IT-06");
            _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: Wood, quantity: 10);
        }

        decimal load = CampHaulTests.Load(session: session, survivorId: Second);
        (load > 20).ShouldBe(expected: loaded);
        const decimal HeaviestFind = 1;
        decimal distance = Distance(session: session, counter: 0);
        decimal ways = Way(session: session, distance: distance, load: load) + Way(session: session,
                distance: distance, load: load + HeaviestFind);
        long last = Dusk - 21_000 - (long)decimal.Ceiling(d: ways);
        CampSafetyTests.StepTo(session: session, elapsed: last - spare - 1);
        CampReservesTests.Place(session: session, survivorId: Second, x: Border, role: "gatherer");
        return session;
    }

    /// <summary>Gives the time of a walk of 3 u per second, which a heavy load makes longer.</summary>
    private static decimal Way(FoundationSession session, decimal distance, decimal load)
    {
        return distance / (3 * RunLocomotion.Speed(curve: session.Definitions.Locomotion.Load, weight: load));
    }
}
