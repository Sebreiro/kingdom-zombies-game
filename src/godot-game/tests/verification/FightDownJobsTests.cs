using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a person of the camp that is down does no work: a hunter does not shoot, a gatherer does not search and
/// the master of the workshop does not craft. Each of them works on when it stands.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightDownJobsTests
{
    /// <summary>A hunter with an animal in range shoots only when it stands.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Hunter_Down_DoesNotShoot(bool down)
    {
        FoundationSession session = CampHuntTests.Hunting();
        long bow = CampHuntTests.Hunter(session: session, survivorId: Second, x: 25_000);
        CampHuntTests.Park(session: session, keep: Second);
        _ = CampHuntTests.Animal(session: session, id: CampHuntTests.Rabbit, species: "rabbit", x: 40_000);
        decimal? condition = session.Inventory.Find(itemId: bow)?.Condition;
        Fell(session: session, down: down);
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Root(session: session).Combat.LastArrowId.ShouldBe(expected: down ? 0 : 1);
        session.Inventory.Find(itemId: bow).ShouldNotBeNull()
                .Condition.ShouldBe(expected: down ? condition : condition - 1);
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Root(session: session).Combat.LastArrowId.ShouldBeGreaterThan(expected: 0);
    }

    /// <summary>The time in which a gatherer is down does not count for its search.</summary>
    [Theory]
    [InlineData(false, 1000, 3000)]
    [InlineData(true, 0, 1000)]
    public void Gatherer_Down_DoesNotSearch(bool down, long first, long third)
    {
        FoundationSession session = Barren(x: 20_000, ids: Second);
        Searching(session: session, work: 0, draws: 7, ids: Second);
        Fell(session: session, down: down);
        CampHuntTests.Stepped(session: session);
        Trip(session: session, id: Second).ShouldNotBeNull().WorkMilliseconds.ShouldBe(expected: first);
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Stepped(session: session);
        Trip(session: session, id: Second).ShouldNotBeNull().WorkMilliseconds.ShouldBe(expected: third);
        Works(session: session).ForageDraws.ShouldBe(expected: 7);
    }

    /// <summary>The time in which the master of the workshop is down does not count for the product.</summary>
    [Theory]
    [InlineData(false, 1000, 3000)]
    [InlineData(true, 0, 1000)]
    public void BenchMaster_Down_DoesNotCraft(bool down, long first, long third)
    {
        FoundationSession session = Crafting();
        Put(session: session, wood: 20, queue: [Axe]);
        Fell(session: session, down: down);
        CampHuntTests.Stepped(session: session);
        Bench(session: session).Work.ShouldBe(expected: first);
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Stepped(session: session);
        Bench(session: session).Work.ShouldBe(expected: third);
    }

    /// <summary>Throws the worker to the ground, where it stays for 1400 ms.</summary>
    private static void Fell(FoundationSession session, bool down)
    {
        if (down)
        {
            FightDriver.Throw(session: session, id: Second);
        }
    }
}
