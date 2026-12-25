using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks what the panels say about a barracks, a sawmill, a workshop and the people of the main building
/// (specification 17.9): one true state, the numbers of now, what the next level gives, and why a paid order waits.
/// The bench of the workshop is in <see cref="CampBenchPanelTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampBuildingPanelTests
{
    /// <summary>
    /// The sawmill names one cause, the first of a fixed order. The first row has all of them, and each next
    /// row lacks the one that was named, so every line is seen while all later causes are true too.
    /// </summary>
    [Theory]
    [InlineData(0, 1, true, true, true, "Room", 20, Unequipped, "camp.sawmill.none")]
    [InlineData(1, 1, true, true, true, "Room", 20, Unequipped, "camp.site.controlled")]
    [InlineData(1, null, true, true, true, "Room", 20, Unequipped, "camp.sawmill.alarm")]
    [InlineData(1, null, false, true, true, "Room", 20, Unequipped, "camp.sawmill.night")]
    [InlineData(1, null, false, false, true, "Room", 20, Unequipped, "camp.sawmill.working")]
    [InlineData(1, null, false, false, false, "Room", 20, Unequipped, "camp.sawmill.no-room")]
    [InlineData(1, null, false, false, false, "Danger", 20, Unequipped, "camp.wait.danger")]
    [InlineData(1, null, false, false, false, "Route", 20, Unequipped, "camp.wait.route")]
    [InlineData(1, null, false, false, false, null, 20, Unequipped, "camp.sawmill.full")]
    [InlineData(1, null, false, false, false, null, 19, Unequipped, "camp.sawmill.no-axe")]
    [InlineData(1, null, false, false, false, null, 19, "Delivering", "camp.sawmill.away")]
    public void Sawmill_ManyCauses_NamesTheFirst(int workers, int? slot, bool alarm, bool night, bool working,
            string? waiting, int wood, string activity, string line)
    {
        JsonElement person = Fixture.Person(id: "a", ordinal: 1, role: "lumberjack", activity: activity, slot: slot);
        CampWorksRow row = Mill() with { Workers = workers, Working = working, Waiting = waiting, Wood = wood };
        View(kind: "Sawmill", world: CampPanels.World(people: [person], night: night), alarm: alarm, row: row)
                .StateLine.ShouldBe(expected: Fixture.Line(id: line));
    }

    /// <summary>
    /// The sawmill speaks of players only when they control every lumberjack, and of the axe only when a lumberjack
    /// waits for it. A hunter without a bow is no cause.
    /// </summary>
    [Fact]
    public void Sawmill_OtherPeople_AreNoCause()
    {
        JsonElement played = Fixture.Person(id: "a", ordinal: 1, role: "lumberjack", slot: 1);
        JsonElement free = Fixture.Person(id: "b", ordinal: 2, role: "lumberjack", activity: "Delivering");
        JsonElement hunter = Fixture.Person(id: "c", ordinal: 3, role: "hunter", activity: Unequipped);
        View(kind: "Sawmill", world: CampPanels.World(people: [played, free, hunter]), alarm: false,
                row: Mill() with { Workers = 2 }).StateLine.ShouldBe(expected: Fixture.Line(id: "camp.sawmill.away"));
    }

    /// <summary>
    /// A barracks says who is out and who sleeps. By day with somebody inside there is nothing to say.
    /// </summary>
    [Theory]
    [InlineData(true, true, 0, "camp.barracks.alarm")]
    [InlineData(true, false, 3, "camp.barracks.alarm")]
    [InlineData(false, true, 0, "camp.barracks.night-empty")]
    [InlineData(false, true, 3, "camp.barracks.night")]
    [InlineData(false, false, 0, "camp.barracks.day")]
    [InlineData(false, false, 3, null)]
    public void Barracks_StateFollowsTheAlarmAndTheNight(bool alarm, bool night, int inside, string? line)
    {
        CampBuildingView view = View(kind: "Barracks", world: CampPanels.World(people: [], night: night), alarm: alarm,
                row: House() with { Inside = inside });
        view.StateLine.ShouldBe(expected: line is null ? null : Fixture.Line(id: line));
        (view.Alarm, view.Night).ShouldBe(expected: (alarm, night));
    }

    /// <summary>
    /// A finished building shows its level, its numbers of now and what the next level gives. The highest level and
    /// the only level of the workshop have no next one. The main building shows its people.
    /// </summary>
    [Fact]
    public void Finished_ShowsItsNumbersAndTheNextLevel()
    {
        JsonElement world = CampPanels.World(people: []);
        CampBuildingView mill = View(kind: "Sawmill", world: world, alarm: false, row: Mill());
        mill.TierLine.ShouldBe(expected: Level(name: "Sawmill", tier: 1));
        mill.Benefits.ShouldBe(expected: ["Lumberjacks 1 / 2", "People inside 1", "Wood 12 / 20",
            "Tier 2 gives work for 4 lumberjacks and a store for 40 wood."]);
        CampBuildingView house = View(kind: "Barracks", world: world, alarm: false, row: House(), tier: 2);
        house.TierLine.ShouldBe(expected: Level(name: "Barracks", tier: 2));
        house.Benefits.ShouldBe(expected: ["Places 20", "People inside 3", "Tier 3 gives 30 places."]);
        View(kind: "Barracks", world: world, alarm: false, row: House(), tier: 3).Benefits.ShouldBe(
                expected: ["Places 20", "People inside 3"]);
        CampBuildingView shop = View(kind: "Workshop", world: world, alarm: false, row: new CampWorksRow
        {
            Id = CampPanels.Workshop,
            Kind = "Workshop",
            Workers = 1,
            WorkerLimit = 1,
            Wood = 4,
            WoodLimit = 10,
        });
        (shop.TierLine, shop.StateLine, shop.Benefits.IsEmpty).ShouldBe(expected: (null, null, true));
        CampBuildingView main = CampBuildingLines.Build(context: CampPanels.Context(world: world,
                site: CampPanels.Site(id: "main", kind: "Main"), inFlight: null, works: CampPanels.Hall(alarm: false)),
                facts: CampPanels.Facts).ShouldNotBeNull();
        (main.TierLine, main.StateLine).ShouldBe(expected: (null, null));
        main.Benefits.ShouldBe(expected: ["Places 9", "People inside 2"]);
    }

    /// <summary>
    /// Before it is built, while it is built and after it was destroyed, a building says what it is for and what it
    /// will give. A destroyed sawmill or workshop says first what was lost.
    /// </summary>
    [Theory]
    [InlineData("Barracks", "Unbuilt", 0, "about gives", "Tier 1 gives 10 places.", "")]
    [InlineData("Barracks", "Destroyed", 3, "about gives", "Tier 3 gives 30 places.", "")]
    [InlineData("Sawmill", "Unbuilt", 0, "about gives",
            "Tier 1 gives work for 2 lumberjacks", " and a store for 20 wood.")]
    [InlineData("Sawmill", "Frame", 0, "about gives",
            "Tier 1 gives work for 2 lumberjacks", " and a store for 20 wood.")]
    [InlineData("Sawmill", "Destroyed", 2, "lost about gives",
            "Tier 2 gives work for 4 lumberjacks", " and a store for 40 wood.")]
    [InlineData("Workshop", "Unbuilt", 0, "about gives",
            "It gives work for 1 workshop master", " and a queue for 8 products.")]
    [InlineData("Workshop", "Destroyed", 1, "lost about gives",
            "It gives work for 1 workshop master", " and a queue for 8 products.")]
    public void NotStanding_SaysWhatItIsFor(string kind, string state, int tier, string parts, string gives,
            string more)
    {
        CampBuildingView view = CampBuildingLines.Build(context: CampPanels.Context(
                world: CampPanels.World(people: []), site: CampPanels.Site(id: "site", kind: kind, tier: tier,
                        state: state, target: state is "Frame" ? 1 : null), inFlight: null), facts: CampPanels.Facts)
                .ShouldNotBeNull();
        view.Benefits.ShouldBe(expected: parts.Split(separator: ' ').Select(selector: part => part is "gives"
                ? gives + more : Fixture.Line(id: "camp." + kind.ToLowerInvariant() + "." + part)));
        view.StateLine.ShouldBe(expected: state is "Frame" ? Fixture.Line(id: "camp.site.frame.building") : null);
        view.TierLine.ShouldBe(expected: state is "Destroyed" && kind is not "Workshop"
                ? Level(name: kind, tier: tier) : null);
    }

    /// <summary>
    /// A number that is not known gives no line: without the facts there is no level, and without the Works row there
    /// is no state. The other sites have no such view.
    /// </summary>
    [Fact]
    public void Unknown_GivesNoLine()
    {
        JsonElement world = CampPanels.World(people: []);
        CampOrderSite site = CampPanels.Site(id: CampPanels.Sawmill, kind: "Sawmill");
        CampBuildingView view = CampBuildingLines.Build(context: CampPanels.Context(world: world, site: site,
                inFlight: null, works: Mill()), facts: null).ShouldNotBeNull();
        view.TierLine.ShouldBeNull();
        view.Benefits.Length.ShouldBe(expected: 3);
        view = CampBuildingLines.Build(context: CampPanels.Context(world: world, site: site, inFlight: null),
                facts: CampPanels.Facts).ShouldNotBeNull();
        (view.StateLine, view.Works, view.Benefits.Length).ShouldBe(expected: (null, null, 1));
        foreach ((string kind, string state) in new[]
        {
            ("Main", "Frame"), ("Main", "Destroyed"), ("Wall", "Completed"), ("Tower", "Completed"),
            ("Clearing", "Unbuilt"),
        })
        {
            CampBuildingLines.Build(context: CampPanels.Context(world: world, site: CampPanels.Site(id: "other",
                    kind: kind, state: state), inFlight: null), facts: CampPanels.Facts).ShouldBeNull(
                            customMessage: kind);
        }
    }

    /// <summary>
    /// A paid order that waits says why. The word Worker has three causes: nobody has the job, all workers wait for a
    /// hammer, or they are busy. A worker that a player controls does not count.
    /// </summary>
    [Fact]
    public void WaitingOrder_NamesItsReason()
    {
        JsonElement hammerless = Fixture.Person(id: "a", ordinal: 1, role: "worker", activity: Unequipped);
        JsonElement busy = Fixture.Person(id: "b", ordinal: 2, role: "worker", activity: "Hauling");
        JsonElement played = Fixture.Person(id: "c", ordinal: 3, role: "worker", slot: 1);
        JsonElement hunter = Fixture.Person(id: "d", ordinal: 4, role: "hunter", activity: Unequipped);
        foreach ((JsonElement[] people, string line) in new (JsonElement[], string)[]
        {
            ([], "camp.wait.worker"), ([played, hunter], "camp.wait.worker"), ([hammerless], "camp.wait.hammer"),
            ([hammerless, played], "camp.wait.hammer"), ([hammerless, busy], "camp.wait.busy"),
        })
        {
            Wait(people: people, reason: "Worker").ShouldBe(expected: Fixture.Line(id: line), customMessage: line);
        }

        foreach ((string reason, string line) in new[]
        {
            ("Danger", "camp.wait.danger"), ("Night", "camp.wait.night"), ("Route", "camp.wait.route"),
        })
        {
            Wait(people: [hammerless], reason: reason).ShouldBe(expected: Fixture.Line(id: line));
        }

        foreach (string reason in FoundationCampProtocol.WaitingReasons)
        {
            Wait(people: [hammerless], reason: reason, alarm: true).ShouldBe(
                    expected: Fixture.Line(id: "camp.wait.alarm"), customMessage: reason);
        }

        Wait(people: [], reason: null, alarm: true).ShouldBeNull();
    }

    private const string Unequipped = "WaitingForEquipment";

    private static string? Wait(IEnumerable<JsonElement> people, string? reason, bool alarm = false)
    {
        return CampWaitLines.Line(context: CampPanels.Context(world: CampPanels.World(people: people),
                site: CampPanels.Site(id: "wall", kind: "Wall", waiting: reason), inFlight: null,
                works: CampPanels.Hall(alarm: alarm)));
    }

    private static CampBuildingView View(string kind, JsonElement world, bool alarm, CampWorksRow row, int tier = 1)
    {
        return CampBuildingLines.Build(context: CampPanels.Context(world: world, site: CampPanels.Site(id: row.Id,
                kind: kind, tier: tier), inFlight: null, CampPanels.Hall(alarm: alarm), row), facts: CampPanels.Facts)
                .ShouldNotBeNull();
    }

    private static CampWorksRow Mill()
    {
        return new CampWorksRow
        {
            Id = CampPanels.Sawmill,
            Kind = "Sawmill",
            Inside = 1,
            Workers = 1,
            WorkerLimit = 2,
            Working = false,
            Wood = 12,
            WoodLimit = 20,
        };
    }

    private static CampWorksRow House()
    {
        return new CampWorksRow { Id = CampPanels.Barracks, Kind = "Barracks", Inside = 3, Places = 20 };
    }

    private static string Level(string name, int tier)
    {
        return FormattableString.Invariant(formattable: $"{name} · Tier {tier}");
    }
}
