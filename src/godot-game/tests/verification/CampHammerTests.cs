using System;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// The rule of the hammer for every kind of paid work: construction, upgrade, repair, rebuild and clearing. Only a
/// worker with a usable hammer in the hand works. One without it takes a hammer from the stash first. When the stash
/// has none, the order waits, keeps its price and its progress, and the site says that a worker is missing. How the
/// workers share the orders is the subject of <see cref="CampWorkerTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampHammerTests
{
    /// <summary>
    /// A worker without a hammer goes to the stash first, and nothing is worked before it holds one. Then it does the
    /// paid work, whatever the kind of the order is. The hammer is one of the stash.
    /// </summary>
    [Theory]
    [InlineData(nameof(SiteOrderKind.Construction))]
    [InlineData(nameof(SiteOrderKind.Upgrade))]
    [InlineData(nameof(SiteOrderKind.Repair))]
    [InlineData(nameof(SiteOrderKind.Rebuild))]
    [InlineData(nameof(SiteOrderKind.Clearing))]
    public void Hammer_InTheStash_IsFetchedBeforeThePaidWork(string kind)
    {
        (FoundationSession session, string site) = Ordered(kind: Enum.Parse<SiteOrderKind>(value: kind));
        decimal start = Progress(session: session, site: site);
        int hammers = Hammers(session: session);
        CampHuntTests.Stepped(session: session);
        CampSafetyTests.Activity(session: session).Kind.ShouldBe(expected: CampActivityKind.CollectingEquipment);
        for (int step = 0; !Equipped(session: session); step++)
        {
            step.ShouldBeLessThan(expected: 10, customMessage: "8 u to the stash at 3 u a second");
            Works(kind: CampSafetyTests.Activity(session: session).Kind).ShouldBeFalse(customMessage: $"step {step}");
            Untouched(session: session, site: site, start: start);
            CampHuntTests.Stepped(session: session);
        }

        Hammers(session: session).ShouldBe(expected: hammers - 1);
        CampHuntTests.Until(session: session, done: () => Progress(session: session, site: site) > start, limit: 60);
        CampActivity work = CampSafetyTests.Activity(session: session);
        (Works(kind: work.Kind), work.TargetId).ShouldBe(expected: (true, site));
        CampWorkerTests.Site(session: session, id: site).ShouldBe(expected: (kind, 1, null));
    }

    /// <summary>
    /// With no hammer in the stash the worker waits there for its tool. The paid order of every kind keeps its price
    /// and its progress, and its site says that a worker is missing. A hammer put into the stash ends the wait.
    /// </summary>
    [Theory]
    [InlineData(nameof(SiteOrderKind.Construction))]
    [InlineData(nameof(SiteOrderKind.Upgrade))]
    [InlineData(nameof(SiteOrderKind.Repair))]
    [InlineData(nameof(SiteOrderKind.Rebuild))]
    [InlineData(nameof(SiteOrderKind.Clearing))]
    public void Hammer_NotInTheStash_LetsTheOrderWait(string kind)
    {
        (FoundationSession session, string site) = Ordered(kind: Enum.Parse<SiteOrderKind>(value: kind));
        string hammer = CampCrew.Hammer(definitions: session.Definitions);
        CampRolesTests.Withdraw(session: session, definitions: [hammer]);
        decimal start = Progress(session: session, site: site);
        int paid = Order(session: session, site: site).Paid;
        for (int step = 0; step < 30; step++)
        {
            CampHuntTests.Stepped(session: session);
            CampRolesTests.ExpectWaiting(session: session, id: CampWorkerTests.Worker);
            Untouched(session: session, site: site, start: start);
        }

        RunCampSupplies.AtStash(world: CampSafetyTests.Root(session: session).World, survivor: CampSafetyTests.Find(
                root: CampSafetyTests.Root(session: session), id: CampWorkerTests.Worker)).ShouldBeTrue();
        Order(session: session, site: site).Paid.ShouldBe(expected: paid);
        CampRolesTests.Stock(session: session, definition: hammer, quantity: 1);
        CampHuntTests.Until(session: session, done: () => Progress(session: session, site: site) > start, limit: 60);
        Equipped(session: session).ShouldBeTrue();
    }

    /// <summary>
    /// A hammer that breaks in the middle of the work counts as none: the worker leaves the frame, which keeps the
    /// work done so far, takes another hammer from the stash and goes on with the same order.
    /// </summary>
    [Fact]
    public void Hammer_BrokenAtWork_IsReplacedAndTheWorkGoesOn()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampCrew.Workers(session: session, ids: CampWorkerTests.Worker);
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: CampWorkerTests.Worker, x: -25_000);
            CampWorkerTests.SeedFrame(root: root, id: CampWorkerTests.Wall);
        });
        CampHuntTests.Until(session: session, done: () => Progress(session: session, site: CampWorkerTests.Wall) >= 3,
                limit: 10);
        decimal done = Progress(session: session, site: CampWorkerTests.Wall);
        CampSafetyTests.Seed(session: session, edit: root => CampCrew.Break(root: root, id: CampWorkerTests.Worker));
        CampHuntTests.Stepped(session: session);
        CampSafetyTests.Activity(session: session).Kind.ShouldBe(expected: CampActivityKind.Returning);
        for (int step = 0; !Equipped(session: session); step++)
        {
            step.ShouldBeLessThan(expected: 20, customMessage: "25 u to the stash at 3 u a second");
            Untouched(session: session, site: CampWorkerTests.Wall, start: done);
            CampHuntTests.Stepped(session: session);
        }

        CampHuntTests.Until(session: session, done: () => Progress(session: session, site: CampWorkerTests.Wall) > done,
                limit: 60);
    }

    /// <summary>
    /// Starts an authored camp in which survivor-02 alone is a worker, without a hammer, with one paid order of the
    /// kind; returns the site of the order. The stash holds its opening hammers and no clothes to change into.
    /// </summary>
    private static (FoundationSession session, string site) Ordered(SiteOrderKind kind)
    {
        FoundationSession session = CampSafetyTests.Camp();
        string site = kind switch
        {
            SiteOrderKind.Upgrade => RunCampSites.MainId,
            SiteOrderKind.Clearing => CampWorkerTests.RightClearing,
            SiteOrderKind.Construction or SiteOrderKind.Repair or SiteOrderKind.Rebuild => CampWorkerTests.Wall,
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(kind)),
        };
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Survivor(root: root, id: CampWorkerTests.Worker)["Role"] =
                    session.Definitions.Camp.Jobs.Work.WorkerRole;
            Place(root: root, site: site, kind: kind);
        });
        CampRolesTests.NoUpgrades(session: session);
        Equipped(session: session).ShouldBeFalse();
        Order(session: session, site: site).Kind.ShouldBe(expected: kind);
        return (session, site);
    }

    private static void Place(JsonObject root, string site, SiteOrderKind kind)
    {
        switch (kind)
        {
            case SiteOrderKind.Upgrade:
                CampWorkerTests.Upgrade(root: root);
                break;
            case SiteOrderKind.Repair:
                CampWorkerTests.SeedRepair(root: root, id: site, health: 10);
                break;
            case SiteOrderKind.Clearing:
                CampSafetyTests.Clearing(root: root, id: site)["Order"] = CampWorkerTests.ClearingOrder(ordinal: 1);
                break;
            case SiteOrderKind.Rebuild:
                CampWorkerTests.SeedFrame(root: root, id: site);
                JsonObject row = CampWorkerTests.Structure(root: root, id: site);
                row["LastCompletedTier"] = 1;
                row["Order"].ShouldNotBeNull()["Kind"] = (int)kind;
                break;
            case SiteOrderKind.Construction:
            default:
                CampWorkerTests.SeedFrame(root: root, id: site);
                break;
        }
    }

    /// <summary>Checks that nobody worked: the progress did not change and the site waits for a worker.</summary>
    private static void Untouched(FoundationSession session, string site, decimal start)
    {
        Progress(session: session, site: site).ShouldBe(expected: start);
        (_, int workers, string? waiting) = CampWorkerTests.Site(session: session, id: site);
        (workers, waiting).ShouldBe(expected: (0, "Worker"));
    }

    /// <summary>Gets the health of a building under repair, and the worker-seconds done of every other order.</summary>
    private static decimal Progress(FoundationSession session, string site)
    {
        SiteOrder order = Order(session: session, site: site);
        return order.Kind == SiteOrderKind.Repair
                ? CampOrderTests.Defense(session: session, id: site).ShouldNotBeNull().Health
                : order.WorkDone;
    }

    private static SiteOrder Order(FoundationSession session, string site)
    {
        RunPublication root = CampSafetyTests.Root(session: session);
        return (RunCampTerritory.Find(state: root.Camp.Territory, id: site)?.Order
                ?? RunCampSites.Find(state: root.Camp.Sites, id: site)?.Order).ShouldNotBeNull(customMessage: site);
    }

    private static bool Works(CampActivityKind kind)
    {
        return kind is CampActivityKind.Building or CampActivityKind.Repairing or CampActivityKind.Clearing;
    }

    /// <summary>Is true when survivor-02 holds a hammer that is not broken.</summary>
    private static bool Equipped(FoundationSession session)
    {
        return RunCombatRefill.Hands.Select(selector: slot => session.Inventory.Equipped(
                survivorId: CampWorkerTests.Worker, slot: slot)).Any(predicate: item => item is not null
                        && CampSafetyTests.Same(left: item.DefinitionId,
                                right: CampCrew.Hammer(definitions: session.Definitions))
                        && RunCombatRefill.Usable(item: item));
    }

    private static int Hammers(FoundationSession session)
    {
        return CampHaulTests.Stored(session: session,
                definitionId: CampCrew.Hammer(definitions: session.Definitions));
    }
}
