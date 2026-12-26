using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks a saved run that only disagrees with a changed buildings.json (specification 11.2): it is taken as it is,
/// nothing of it is lost, and the next step brings it into line with the new numbers.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampWorksHealingTests
{
    /// <summary>A store with more wood than it holds now keeps it. The saw waits, and its crew stays inside.</summary>
    [Fact]
    public void Sawmill_SmallerStore_KeepsTheWoodAndTheSawWaits()
    {
        FoundationSession saved = Sawing(tier: 1, ids: [Second, Third]);
        Store(session: saved, wood: 18, work: 30_000);
        FoundationSession session = Changed(saved: saved, (SmallSawmill, "\"workers\": 2,\n      \"woodStore\": 10"));
        Stored(session: session).ShouldBe(expected: (18, 30_000));
        for (int step = 0; step < 5; step++)
        {
            CampHuntTests.Stepped(session: session);
            Stored(session: session).ShouldBe(expected: (18, 0));
            Inside(session: session, id: Second).ShouldBe(expected: Sawmill);
            (Row(session: session, id: Sawmill).Working, Row(session: session, id: Sawmill).WoodLimit)
                    .ShouldBe(expected: (false, 10));
        }
    }

    /// <summary>
    /// Work of 59 seconds is worth one wood when a wood takes only 10 seconds now, and never more than one.
    /// </summary>
    [Fact]
    public void Sawmill_ShorterTime_GivesOneWoodForTheOldWork()
    {
        FoundationSession saved = Sawing(tier: 1, ids: Second);
        Store(session: saved, wood: 0, work: 59_000);
        FoundationSession session = Changed(saved: saved, ("\"secondsPerWood\": 60", "\"secondsPerWood\": 10"));
        CampHuntTests.Stepped(session: session);
        Stored(session: session).ShouldBe(expected: (1, 1000));
    }

    /// <summary>
    /// A queue above its new limit keeps all products, and they are made. A click gets QueueFull until the queue is
    /// below the limit.
    /// </summary>
    [Fact]
    public void Bench_LowerQueueLimit_KeepsTheQueue()
    {
        FoundationSession saved = Crafting();
        CampReservesTests.Place(session: saved, survivorId: Owner, x: 6000);
        Put(session: saved, wood: 10, queue: [Arrows, Arrows, Arrows, Arrows]);
        FoundationSession session = Changed(saved: saved, ("\"queueLimit\": 8", "\"queueLimit\": 2"));
        Bench(session: session).Queue.Length.ShouldBe(expected: 4);
        Craft(session: session, sequence: 1, product: Axe).status.ShouldBe(expected: CampActionStatus.QueueFull);
        CampHuntTests.Until(session: session, done: () => Finished(session: session).Length == 2, limit: 65);
        Bench(session: session).Queue.Length.ShouldBe(expected: 2);
        Craft(session: session, sequence: 2, product: Axe).status.ShouldBe(expected: CampActionStatus.QueueFull);
        CampHuntTests.Until(session: session, done: () => Finished(session: session).Length == 3, limit: 35);
        Craft(session: session, sequence: 3, product: Axe).status.ShouldBe(expected: CampActionStatus.Accepted);
        Bench(session: session).Queue.ShouldBe(expected: [Arrows, Axe]);
    }

    /// <summary>
    /// Wood on the bench above its new store stays. The master fetches no more and works on with it.
    /// </summary>
    [Fact]
    public void Bench_SmallerWoodStore_KeepsTheWood()
    {
        FoundationSession saved = Crafting();
        Put(session: saved, wood: 9, queue: [Axe, Axe], work: 10_000);
        FoundationSession session = Changed(saved: saved, ("\"woodStore\": 10,", "\"woodStore\": 4,"));
        Go(session: session, seconds: 5);
        (Bench(session: session).Wood, Bench(session: session).Work).ShouldBe(expected: (9, 15_000));
        (Row(session: session, id: Workshop).WoodLimit, Stock(session: session, definition: Wood))
                .ShouldBe(expected: (4, 5));
    }

    /// <summary>
    /// Finished products above the new product store stay. The work waits, and the master carries them to the stash at
    /// once, also in the morning. Then it works.
    /// </summary>
    [Fact]
    public void Bench_SmallerProductStore_IsCarriedAwayAtOnce()
    {
        FoundationSession saved = Crafting();
        Put(session: saved, wood: 5, queue: [Axe], work: 0, products: [(Arrows, 10), (Arrows, 10), (Arrows, 10)]);
        int stock = Stock(session: saved, definition: Arrows);
        FoundationSession session = Changed(saved: saved, ("\"productStore\": 8", "\"productStore\": 2"));
        Finished(session: session).Length.ShouldBe(expected: 3);
        CampHuntTests.Stepped(session: session);
        Bench(session: session).Work.ShouldBe(expected: 0);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Arrows) == stock + 30,
                limit: 30);
        CampHuntTests.Until(session: session, done: () => Bench(session: session).Work > 0, limit: 10);
    }

    /// <summary>
    /// Work above the time of a recipe that is shorter now finishes the product with the next daylight. The work above
    /// it is not given to the next product.
    /// </summary>
    [Fact]
    public void Bench_ShorterRecipe_FinishesOneProduct()
    {
        FoundationSession saved = Crafting();
        Put(session: saved, wood: 6, queue: [Axe, Axe], work: 45_000);
        FoundationSession session = Changed(saved: saved, Recipe(product: Axe, quantity: 1, wood: 3, from: 60,
                to: (1, 3, 30)));
        Row(session: session, id: Workshop).Progress.ShouldBe(expected: 100);
        CampHuntTests.Stepped(session: session);
        Finished(session: session).ShouldBe(expected: [(Axe, 1)]);
        (Bench(session: session).Wood, Bench(session: session).Work).ShouldBe(expected: (3, 1000));
    }

    /// <summary>
    /// Arrows that are finished keep their number when the recipe gives another number now. New ones get the new one.
    /// </summary>
    [Fact]
    public void Bench_OtherQuantity_ChangesOnlyNewProducts()
    {
        FoundationSession saved = Crafting();
        Put(session: saved, wood: 1, queue: [Arrows], work: 29_000, products: [(Arrows, 10)]);
        FoundationSession session = Changed(saved: saved, Recipe(product: Arrows, quantity: 10, wood: 1, from: 30,
                to: (20, 1, 30)));
        CampHuntTests.Stepped(session: session);
        Finished(session: session).ShouldBe(expected: [(Arrows, 10), (Arrows, 20)]);
    }

    /// <summary>
    /// The wood is used up when the product is finished, so the new cost counts for a product in work. The master
    /// fetches the missing part, and the work that was done stays.
    /// </summary>
    [Fact]
    public void Bench_OtherWood_TheNewCostCounts()
    {
        FoundationSession saved = Crafting();
        Put(session: saved, wood: 3, queue: [Axe], work: 59_000);
        FoundationSession session = Changed(saved: saved, Recipe(product: Axe, quantity: 1, wood: 3, from: 60,
                to: (1, 5, 60)));
        CampHuntTests.Stepped(session: session);
        Finished(session: session).ShouldBeEmpty();
        Bench(session: session).Work.ShouldBe(expected: 59_000);
        CampHuntTests.Until(session: session, done: () => Finished(session: session).Length == 1, limit: 15);
        (Bench(session: session).Wood, Stock(session: session, definition: Wood)).ShouldBe(expected: (3, 0));
    }

    /// <summary>
    /// When a barracks has fewer places, the first sleepers in the order of their ids stay. The others stand outside
    /// unharmed and sleep in the main building.
    /// </summary>
    [Fact]
    public void Inside_FewerPlaces_TheOthersFindAnotherBed()
    {
        FoundationSession saved = Camp();
        CampCrew.Building(session: saved, kind: SiteKind.Barracks).ShouldBe(expected: Barracks);
        string[] sleepers = [Second, Third, Fourth, Fifth];
        foreach (string id in sleepers)
        {
            CampReservesTests.Place(session: saved, survivorId: id, x: -7000);
        }

        CampSafetyTests.StepTo(session: saved, elapsed: Dusk);
        CampHuntTests.Until(session: saved, done: () => sleepers.All(predicate: id => CampSafetyTests.Same(
                left: Inside(session: saved, id: id), right: Barracks)), limit: 10);
        FoundationSession session = Changed(saved: saved, ("\"places\": 10", "\"places\": 2"));
        decimal health = SurvivorsMeleeTests.Survivor(session: session, id: Fifth).Health;
        CampHuntTests.Stepped(session: session, elapsed: 100);
        sleepers.Select(selector: id => Inside(session: session, id: id)).ShouldBe(
                expected: [Barracks, Barracks, null, null]);
        SurvivorsMeleeTests.Survivor(session: session, id: Fifth).Health.ShouldBeGreaterThanOrEqualTo(
                expected: health);
        Sleep(session: session, ids: sleepers);
        sleepers.Select(selector: id => Inside(session: session, id: id)).ShouldBe(
                expected: [Barracks, Barracks, Main, Main]);
    }

    /// <summary>
    /// When a sawmill has fewer workers, the first one stays inside. The other one keeps its job and stands outside.
    /// With more workers one more goes inside.
    /// </summary>
    [Fact]
    public void Inside_OtherCrew_FollowsTheNewLimit()
    {
        FoundationSession saved = Sawing(tier: 1, ids: [Second, Third]);
        FoundationSession session = Changed(saved: saved, (SmallSawmill, "\"workers\": 1,\n      \"woodStore\": 20"));
        CampHuntTests.Stepped(session: session);
        (Inside(session: session, id: Second), Inside(session: session, id: Third)).ShouldBe(
                expected: (Sawmill, null));
        SurvivorsMeleeTests.Survivor(session: session, id: Third).Role.ShouldBe(expected: "lumberjack");
        CampCrew.Employ(session: saved, role: "lumberjack", ids: Fourth);
        CampReservesTests.Place(session: saved, survivorId: Fourth, x: 13_000);
        CampHuntTests.Stepped(session: saved);
        Inside(session: saved, id: Fourth).ShouldBeNull();
        session = Changed(saved: saved, (SmallSawmill, "\"workers\": 3,\n      \"woodStore\": 20"));
        CampHuntTests.Until(session: session, done: () => Inside(session: session, id: Fourth) is not null, limit: 3);
        Inside(session: session, id: Third).ShouldBe(expected: Sawmill);
    }

    /// <summary>
    /// A saved lumberjack that stands outside but may go in is taken as it is. The next step lets it in, and it saws.
    /// </summary>
    [Fact]
    public void Inside_OutsideAtTheDoor_GoesInAtTheNextStep()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        CampSafetyTests.Seed(session: session, edit: root => CampSafetyTests.Survivor(root: root, id: Second)[
                "InsideId"] = null);
        Inside(session: session, id: Second).ShouldBeNull();
        decimal begun = Stored(session: session).work;
        CampHuntTests.Stepped(session: session);
        Inside(session: session, id: Second).ShouldBe(expected: Sawmill);
        CampHuntTests.Stepped(session: session);
        Stored(session: session).work.ShouldBeGreaterThan(expected: begun);
    }

    /// <summary>
    /// A lumberjack that is inside but not in the shorter reach of today is outside at the next step. It walks closer
    /// and goes in again.
    /// </summary>
    [Fact]
    public void Inside_ShorterReach_WalksCloserAndGoesInAgain()
    {
        FoundationSession saved = Yard();
        _ = CampCrew.Building(session: saved, kind: SiteKind.Sawmill);
        CampCrew.Employ(session: saved, role: "lumberjack", ids: Second);
        CampReservesTests.Place(session: saved, survivorId: Second, x: 15_500);
        CampHuntTests.Stepped(session: saved, elapsed: 100);
        Inside(session: saved, id: Second).ShouldBe(expected: Sawmill);
        FoundationSession session = Changed(saved: saved, ("\"x\": 13.1,\n      \"interactionRadius\": 3",
                "\"x\": 13.1,\n      \"interactionRadius\": 1"));
        CampHuntTests.Stepped(session: session, elapsed: 100);
        Inside(session: session, id: Second).ShouldBeNull();
        CampHuntTests.Until(session: session, done: () => Inside(session: session, id: Second) is not null, limit: 5);
        CampSafetyTests.Position(session: session, id: Second).ShouldBeInRange(from: 12_100, to: 14_100);
    }

    /// <summary>
    /// A search with more time than it needs now ends at the next daylight step. A spot outside the new distances
    /// stays, and the gatherer searches there on.
    /// </summary>
    [Fact]
    public void Foraging_OtherNumbers_KeepTheSearch()
    {
        FoundationSession saved = Barren(x: 24_000, ids: Second);
        Searching(session: saved, work: 15_000, draws: 7, ids: Second);
        FoundationSession session = Changed(saved: saved, ("\"searchSeconds\": 20", "\"searchSeconds\": 10"));
        Trip(session: session, id: Second).ShouldNotBeNull().WorkMilliseconds.ShouldBe(expected: 15_000);
        CampHuntTests.Stepped(session: session, elapsed: 100);
        Works(session: session).ForageDraws.ShouldBe(expected: 8);
        session = Changed(saved: saved, ("\"maximumUnits\": 14", "\"maximumUnits\": 5"));
        CampHuntTests.Stepped(session: session);
        ForageFact(session: session).ShouldBe(expected: (24_000, 16_000, 7));
    }

    /// <summary>The workers and the store of a sawmill of level 1 in buildings.json.</summary>
    private const string SmallSawmill = "\"workers\": 2,\n      \"woodStore\": 20";

    /// <summary>
    /// Restores the run into a new session whose buildings.json has these replacements. The document that comes back
    /// must be the saved one: a restore changes nothing.
    /// </summary>
    private static FoundationSession Changed(FoundationSession saved, params (string old, string now)[] edits)
    {
        byte[] captured = saved.CaptureRunSnapshot();
        var definitions = RunDefinitions.Load(read: CampCoherenceTests.Reconfigured(edits: [.. edits.Select(
                selector: edit => ("content/config/buildings.json", edit.old, edit.now))]));
        var session = new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor",
                secret: "combat", world: CampOrderTests.Shifted(contactX: RunPopulation.StartingPosition),
                definitions: definitions, authoredCamp: true);
        session.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        session.CaptureRunSnapshot().ShouldBe(expected: captured);
        return session;
    }

    /// <summary>Gives the replacement of one recipe: its number of items, its wood and its seconds.</summary>
    private static (string old, string now) Recipe(string product, int quantity, int wood, int from,
            (int quantity, int wood, int seconds) to)
    {
        return (Text(product: product, quantity: quantity, wood: wood, seconds: from), Text(product: product,
                quantity: to.quantity, wood: to.wood, seconds: to.seconds));
    }

    private static string Text(string product, int quantity, int wood, int seconds)
    {
        return System.FormattableString.Invariant(formattable: $$"""
                "product": "{{product}}",
                        "quantity": {{quantity}},
                        "wood": {{wood}},
                        "seconds": {{seconds}}
                """).ReplaceLineEndings(replacementText: "\n");
    }

    private static (long x, decimal work, long draws) ForageFact(FoundationSession session)
    {
        ForageTrip trip = Trip(session: session, id: Second).ShouldNotBeNull();
        return (trip.X, trip.WorkMilliseconds, Works(session: session).ForageDraws);
    }
}
