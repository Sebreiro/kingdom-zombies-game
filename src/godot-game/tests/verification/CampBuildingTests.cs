using System;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the three buildings from the first order to the rebuild with real orders, real payments and real workers
/// (specification 17.9, Buildings). The numbers of each level are in <see cref="BuildingDefinitionsTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampBuildingTests
{
    /// <summary>
    /// A player orders the building and every level of it, and three workers do the work. Then the building is
    /// damaged and repaired to full health, falls, and is rebuilt at the level it had. The main building has level
    /// 3 the whole time. The hammers do not wear out from this work.
    /// </summary>
    [Theory]
    [InlineData(nameof(SiteKind.Barracks), "60,120,200", "300,450,600", 100)]
    [InlineData(nameof(SiteKind.Sawmill), "50,100,160", "250,375,500", 80)]
    [InlineData(nameof(SiteKind.Workshop), "80", "300", 40)]
    public void Building_WholeLife_IsOrderedByAPlayerAndDoneByWorkers(string kind, string prices, string healths,
            int repair)
    {
        FoundationSession session = Camp();
        string site = Crew(session: session, kind: Enum.Parse<SiteKind>(value: kind));
        int[] price = Numbers(text: prices);
        int[] health = Numbers(text: healths);
        for (int level = 1; level <= price.Length; level++)
        {
            Order(session: session, kind: level == 1 ? "camp-build" : "camp-upgrade", site: site,
                    price: price[level - 1]);
            CampRepairTests.Line(session: session, id: site).state.ShouldBe(
                    expected: level == 1 ? "Frame" : "Completed");
            CampOrderTests.Structure(session: session, id: site).CompletedTier.ShouldBe(expected: level - 1);
            Worked(session: session, site: site);
            State(session: session, site: site).ShouldBe(expected: (level, true, health[level - 1]));
        }

        Highest(session: session, site: site, price: price[^1]);
        Change(session: session, site: site, edit: row => row with { Health = health[^1] / 2 });
        Order(session: session, kind: "camp-repair", site: site, price: repair);
        Worked(session: session, site: site);
        State(session: session, site: site).ShouldBe(expected: (price.Length, true, health[^1]));
        Change(session: session, site: site, edit: row => row with { Living = false, Health = 0 });
        CampHuntTests.Stepped(session: session);
        State(session: session, site: site).ShouldBe(expected: (0, false, 0));
        Order(session: session, kind: "camp-rebuild", site: site, price: price[^1]);
        CampOrderTests.Structure(session: session, id: site).CompletedTier.ShouldBe(expected: 0);
        Worked(session: session, site: site);
        State(session: session, site: site).ShouldBe(expected: (price.Length, true, health[^1]));
        foreach (string id in CampOrderTests.Crew)
        {
            Hammer(session: session, id: id).Condition.ShouldBe(expected: 150, customMessage: id);
        }
    }

    /// <summary>
    /// A building is no wall: it moves no camp border and closes no way, also when it stands outside the borders as
    /// the sawmill does in a camp without walls.
    /// </summary>
    [Fact]
    public void Buildings_Standing_MoveNoBorderAndCloseNoWay()
    {
        FoundationSession session = Camp();
        RunWorld before = CampSafetyTests.Root(session: session).World;
        foreach (SiteKind kind in (SiteKind[])[SiteKind.Barracks, SiteKind.Sawmill, SiteKind.Workshop])
        {
            string site = CampCrew.Building(session: session, kind: kind);
            CampOrderTests.Defense(session: session, id: site).ShouldNotBeNull().IsWall.ShouldBeFalse(
                    customMessage: site);
        }

        RunWorld after = CampSafetyTests.Root(session: session).World;
        after.CampBorders.ShouldBe(expected: before.CampBorders);
        RunCampTerritory.Passable(world: after, fromX: -20_000, toX: 20_000).ShouldBeTrue();
        CampReservesTests.Place(session: session, survivorId: Second, x: 11_000, role: "gatherer");
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Sleep(session: session, ids: Second);
        Inside(session: session, id: Second).ShouldBe(expected: Main, customMessage: "it walked past the workshop");
    }

    /// <summary>An arrow of a zombie that hits a building takes its damage from the health of the building.</summary>
    [Fact]
    public void Building_HitByAnArrow_LosesHealth()
    {
        FoundationSession session = CampOrderTests.Plain(contactX: 5000);
        CampCrew.Building(session: session, kind: SiteKind.Barracks).ShouldBe(expected: Barracks);
        CampRepairTests.Archer(session: session, id: "archer", x: -2700);
        CampRepairTests.Fire(session: session, id: "archer", sequence: 1, at: -6700);
        session.Step(elapsedMilliseconds: 1000);
        CampRepairTests.Health(session: session, id: Barracks).ShouldBe(expected: 278);
    }

    /// <summary>
    /// Gives the camp a main building of level 3 and three workers with a hammer, and brings them and the player
    /// to the site of the building. Returns the site.
    /// </summary>
    private static string Crew(FoundationSession session, SiteKind kind)
    {
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 3);
        CampCrew.Workers(session: session);
        StructureSite site = CampBuildingSites.Seeds(buildings: session.Definitions.Camp.Buildings)
                .Single(predicate: row => row.kind == kind).site;
        foreach (string id in CampOrderTests.Crew.Add(item: Owner))
        {
            CampReservesTests.Place(session: session, survivorId: id, x: site.XSubunits - 1000);
        }

        return site.Id;
    }

    /// <summary>Gives the player exactly the price, orders the work and expects that the whole price is paid.</summary>
    private static void Order(FoundationSession session, string kind, string site, int price)
    {
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
        CampRepairTests.Purse(session: session, amount: price);
        CampRepairTests.Buy(session: session, sequence: CampSafetyTests.Root(session: session).ElapsedMilliseconds + 1,
                kind: kind, site: site, price: price).ShouldBe(expected: (CampActionStatus.Accepted, false),
                        customMessage: kind);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
    }

    /// <summary>Goes on until the workers have finished the order of the site.</summary>
    private static void Worked(FoundationSession session, string site)
    {
        CampHuntTests.Until(session: session, done: () => CampOrderTests.Structure(session: session, id: site).Order
                is null, limit: 120);
    }

    /// <summary>Expects that the building has no level after this one: there is no price and no order for it.</summary>
    private static void Highest(FoundationSession session, string site, int price)
    {
        CampActionEligibility row = CampRepairTests.Rows(session: session, kind: "camp-upgrade").Single(
                predicate: row => CampSafetyTests.Same(left: row.TargetId, right: site));
        (row.Status, row.Price).ShouldBe(expected: (CampActionStatus.HighestTier, null));
        CampRepairTests.Buy(session: session, sequence: CampSafetyTests.Root(session: session).ElapsedMilliseconds + 1,
                kind: "camp-upgrade", site: site, price: price).ShouldBe(
                        expected: (CampActionStatus.HighestTier, false));
        CampHuntTests.Stepped(session: session);
    }

    private static (int tier, bool living, decimal health) State(FoundationSession session, string site)
    {
        WorldDefense body = CampOrderTests.Defense(session: session, id: site).ShouldNotBeNull();
        return (CampOrderTests.Structure(session: session, id: site).CompletedTier, body.Living, body.Health);
    }

    private static void Change(FoundationSession session, string site, Func<WorldDefense, WorldDefense> edit)
    {
        RunWorld world = CampSafetyTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: [.. world.Defenses.Select(selector: row =>
                CampSafetyTests.Same(left: row.Id, right: site) ? edit(arg: row) : row)])).ShouldBeTrue();
    }

    private static InventoryItem Hammer(FoundationSession session, string id)
    {
        return session.Inventory.CarriedBy(survivorId: id).Single(predicate: item => CampSafetyTests.Same(
                left: item.DefinitionId, right: "IT-25"));
    }

    private static int[] Numbers(string text)
    {
        return [.. text.Split(separator: ',').Select(selector: int.Parse)];
    }
}
