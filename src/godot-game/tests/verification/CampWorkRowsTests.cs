using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp.Cues;
using Shouldly;
using Xunit;

using static KingdomZombies.Foundation.Camp.Cues.FoundationCampCueState;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that one reading of a public world gives the work poses of a whole camp.</summary>
[Trait("Tier", "1")]
public sealed class CampWorkRowsTests
{
    /// <summary>
    /// The 40 actors of a full camp share one reading of the world, and each poses as its own row says, in whatever
    /// order they ask and also when they ask again. A person who is inside and an actor who is no person have no pose,
    /// and a second row of a person changes nothing.
    /// </summary>
    [Fact]
    public void WorkAction_SharedByTheWholeCamp_PosesEachByItsOwnRow()
    {
        string[] camp = [.. Enumerable.Range(start: 1, count: 40).Select(selector: number => $"survivor-{number:D2}")];
        object[] actors = [.. camp.Select(selector: (id, index) => Actor(id: id, x: Work(index: index).X)),
            Actor(id: "stranger", x: 0)];
        JsonElement world = World(actors: actors, people: [.. camp.Select(selector: (id, index) => Person(id: id,
                index: index)), Person(id: "inside", index: 0), Person(id: "survivor-40", index: 0)]);
        CampArtCatalog art = CampWorldCueTests.Packaged();
        var rows = new CampWorkRows(world: world);
        foreach (int index in Enumerable.Range(start: -39, count: 79).Select(selector: Math.Abs))
        {
            WorkAction(rows: rows, survivorId: camp[index], art: art).ShouldBe(expected: Work(index: index).Action,
                    customMessage: camp[index]);
            WorkAction(rows: rows, survivorId: "stranger", art: art).ShouldBeNull();
            WorkAction(rows: rows, survivorId: "inside", art: art).ShouldBeNull();
            WorkAction(rows: rows, survivorId: "", art: art).ShouldBeNull();
        }

        _works.Select(selector: work => work.Action).Distinct(comparer: StringComparer.Ordinal).Count()
                .ShouldBe(expected: 7);
    }

    /// <summary>
    /// A malformed row of a person counts for the actors that look past it, each time, and for no actor before it.
    /// </summary>
    [Fact]
    public void WorkAction_MalformedPerson_FailsOnlyBehindIt()
    {
        JsonElement world = World(actors: [Actor(id: "first", x: 0), Actor(id: "last", x: 0)], people:
        [
            Person(id: "first", index: 0), new { Id = 5 }, Person(id: "last", index: 0),
        ]);
        CampArtCatalog art = CampWorldCueTests.Packaged();
        var rows = new CampWorkRows(world: world);
        for (int time = 0; time < 2; time++)
        {
            WorkAction(rows: rows, survivorId: "first", art: art).ShouldBe(expected: "Carry");
            _ = Should.Throw<InvalidDataException>(actual: () => WorkAction(rows: rows, survivorId: "last", art: art));
        }
    }

    /// <summary>
    /// A malformed second row of the sites, the actors or the plants fails for each actor that needs these rows, each
    /// time, and for no other actor. This is what an actor gets that reads the world alone: work at a known site needs
    /// every site, everybody but a player needs every actor, and a gatherer needs the plants up to its own.
    /// </summary>
    [Theory]
    [InlineData("", "", "Carry Gather Gather none Build Chop none none none")]
    [InlineData("Sites", "{ 'Id': 5 }", "Carry Gather Gather none row row none none none")]
    [InlineData("Sites", "again", "Carry Gather Gather none row row none none none")]
    [InlineData("Sites", "7", "Carry Gather Gather none row row none none none")]
    [InlineData("Actors", "{ 'Id': 5, 'X': 0, 'Y': 0 }", "row row row row row row row none none")]
    [InlineData("Actors", "{ 'Id': 'more', 'Y': 0 }", "row row row row row row row none none")]
    [InlineData("Actors", "{ 'Id': '\\ud800', 'X': 0, 'Y': 0 }", "text text text text text text text none none")]
    [InlineData("Actors", "again", "Carry Gather Gather none Build Chop none none none")]
    [InlineData("Plants", "{ 'Id': 5 }", "Carry Gather row row Build Chop none none none")]
    [InlineData("Plants", "{ 'Id': 'left.berry.9' }", "Carry Gather Gather none Build Chop none none none")]
    [InlineData("Plants", "{ 'Id': 'left.berry.2' }", "Carry Gather row none Build Chop none none none")]
    public void WorkAction_MalformedRow_FailsForTheActorsThatNeedIt(string collection, string row, string expected)
    {
        JsonElement world = Workplace();
        if (collection.Length > 0)
        {
            string first = world.GetProperty(propertyName: collection)[0].GetRawText();
            string second = row is "again" ? first : row.Replace(oldChar: '\'', newChar: '"');
            world = JsonElement.Parse(json: world.GetRawText().Replace(oldValue: "\"" + collection + "\":[" + first,
                    newValue: "\"" + collection + "\":[" + first + "," + second));
        }

        CampArtCatalog art = CampWorldCueTests.Packaged();
        string[] outcomes = expected.Split(separator: ' ');
        outcomes.Length.ShouldBe(expected: _crew.Length);
        var shared = new CampWorkRows(world: world);
        foreach (int index in Enumerable.Range(start: 1 - _crew.Length, count: (2 * _crew.Length) - 1).Select(
                selector: Math.Abs))
        {
            string id = _crew[index].Id;
            Outcome(rows: shared, id: id, art: art).ShouldBe(expected: outcomes[index], customMessage: id);
            Outcome(rows: new CampWorkRows(world: world), id: id, art: art).ShouldBe(expected: outcomes[index],
                    customMessage: id + " alone");
        }
    }

    /// <summary>People at work that need different rows of the world.</summary>
    private static readonly (string Id, string Activity, string? Target, decimal X, int? Slot)[] _crew =
    [
        ("hauler", "Hauling", null, 0, null),
        ("first-gatherer", "Gathering", "left.berry.1", -10_000, null),
        ("second-gatherer", "Gathering", "left.berry.2", -20_000, null),
        ("lost-gatherer", "Gathering", null, 0, null),
        ("builder", "Building", "left.wall.1", -25_000, null),
        ("clearer", "Clearing", "left.clearing.1", -50_000, null),
        ("lost-builder", "Building", null, 0, null),
        ("player", "Hauling", null, 0, 2),
        ("stranger", "", null, 0, null),
    ];

    private static readonly (string Activity, string? Target, decimal X, int? Slot, string? Action)[] _works =
    [
        ("Hauling", null, 0, null, "Carry"),
        ("Building", "left.wall.1", -22_000, null, "Build"),
        ("Building", "left.wall.1", -21_999, null, null),
        ("Building", "main", 3500, null, "Build"),
        ("Repairing", "left.wall.1", -28_000, null, "Repair"),
        ("Clearing", "left.clearing.1", -44_000, null, "Chop"),
        ("Gathering", "left.berry.1", -13_000, null, "Gather"),
        ("Foraging", null, 30_001, null, "Forage"),
        ("Building", "left.wall.1", -25_000, 2, null),
        ("Building", null, -25_000, null, null),
        ("Idle", null, 0, null, null),
    ];

    private static object Actor(string id, decimal x)
    {
        return new { Id = id, X = x, Y = 0m };
    }

    /// <summary>Gets the pose, none without a pose, or the kind of the failure: a wrong row or a broken text.</summary>
    private static string Outcome(CampWorkRows rows, string id, CampArtCatalog art)
    {
        try
        {
            return WorkAction(rows: rows, survivorId: id, art: art) ?? "none";
        }
        catch (InvalidDataException)
        {
            return "row";
        }
        catch (InvalidOperationException)
        {
            return "text";
        }
    }

    /// <summary>Gets a world where each of the crew is at its work. The stranger is no person.</summary>
    private static JsonElement Workplace()
    {
        return World(actors: [.. _crew.Select(selector: row => Actor(id: row.Id, x: row.X))], people:
        [
            .. _crew.Where(predicate: row => row.Activity.Length > 0).Select(selector: row => (object)new
            {
                row.Id, row.Activity, TargetId = row.Target, ControllerSlot = row.Slot,
            }),
        ]);
    }

    /// <summary>Gets the work of the person with this place in the list of the people.</summary>
    private static (string Activity, string? Target, decimal X, int? Slot, string? Action) Work(int index)
    {
        return _works[index % _works.Length];
    }

    private static object Person(string id, int index)
    {
        (string Activity, string? Target, decimal X, int? Slot, string? Action) = Work(index: index);
        return new { Id = id, Activity, TargetId = Target, ControllerSlot = Slot };
    }

    private static JsonElement World(object[] actors, object[] people)
    {
        return JsonSerializer.SerializeToElement(value: new Dictionary<string, object>(comparer: StringComparer.Ordinal)
        {
            ["CampLeft"] = -30_000,
            ["CampRight"] = 30_000,
            ["Actors"] = actors,
            ["Sites"] = new[]
            {
                Site(id: "main", kind: "Main", side: "Center", x: 0),
                Site(id: "left.wall.1", kind: "Wall", side: "Left", x: -25_000),
                Site(id: "left.clearing.1", kind: "Clearing", side: "Left", x: -50_000),
            },
            ["Plants"] = new[]
            {
                new { Id = "left.berry.1", X = -10_000L }, new { Id = "left.berry.2", X = -20_000L },
            },
            ["People"] = people,
        });
    }

    private static object Site(string id, string kind, string side, long x)
    {
        return new
        {
            Id = id,
            Kind = kind,
            Side = side,
            X = x,
            Tier = 1,
            State = "Completed",
            Health = (double?)100,
            Maximum = (double?)100,
            Order = (string?)null,
            OrderTier = (int?)null,
            WorkDone = (double?)null,
            WorkTotal = (double?)null,
            Workers = 0,
            Waiting = (string?)null,
        };
    }
}
