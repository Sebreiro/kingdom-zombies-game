using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Population;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the rows of the job list on hand-made camps (specification 17.9, People tab): the fixed rows, the order of
/// the people, the reason of every closed job, the activity texts, and the job table against jobs.json. The camps
/// stand on the guard test in <see cref="CampPeopleTabTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampPeopleRowsTests
{
    /// <summary>
    /// The list has one fixed order: the unemployed, every job of jobs.json, the players. It follows no count and a
    /// row with nobody stays. The first and the last row have no buttons and never a price. A survivor that a player
    /// controls stands only in the row of the players, with the name of its job and its player.
    /// </summary>
    [Fact]
    public void PeopleRows_FixedOrder_ListEveryJobAndPlayers()
    {
        var roster = new Roster();
        FoundationRunReadback mixed = Fixture.Readback(world: Fixture.World(people:
        [
            Fixture.Person(id: "survivor-01", ordinal: 1, role: "gatherer", slot: 2),
            Fixture.Person(id: "survivor-02", ordinal: 2), Fixture.Person(id: "survivor-03", ordinal: 3),
            Fixture.Person(id: "survivor-04", ordinal: 4, role: "hunter", activity: "Hunting"),
        ]));
        CampRosterView view = Fixture.View(roster: roster, readback: mixed);
        Counted(view: view, counts: [2, 0, 1, 0, 0, 0, 0, 0, 1]);
        Plain(row: Fixture.Row(view: view, id: "unassigned"), note: "camp.people.unemployed-note");
        Plain(row: Fixture.Row(view: view, id: "controlled"), note: "camp.people.players-note");
        view.Board.Rows.Where(predicate: row => row.Buttons).Select(selector: row => row.Id).ShouldBe(
                expected: Roster.Roles.Select(selector: role => role.Id).Skip(count: 1));
        Listed(view: view, row: "unassigned", ids: ["survivor-02", "survivor-03"]);
        roster.SelectRow(id: "controlled");
        CampRosterView players = Fixture.View(roster: roster, readback: mixed);
        Listed(view: players, row: "controlled", ids: ["survivor-01"]);
        players.Board.People.Single().Activity.ShouldBe(expected: Fixture.Line(id: "camp.people.person-controlled",
                arguments: [("role", Fixture.RowName(id: "gatherer")), ("slot", 2)]));
        roster.SelectRow(id: "gatherer");
        CampRosterView nobody = Fixture.View(roster: roster, readback: mixed);
        Listed(view: nobody, row: "gatherer", ids: []);
        CampJobBoard board = nobody.Board;
        board.Empty.ShouldBe(expected: Fixture.Line(id: "camp.people.job-blocked.controlled", arguments: ("slot", 2)));
        roster.SelectRow(id: "worker");
        board = Fixture.View(roster: roster, readback: mixed).Board;
        board.Empty.ShouldBe(expected: Fixture.Line(id: "camp.people.list-empty"));
        CampRosterView busy = Fixture.View(roster: new Roster(), readback: Fixture.Readback(world: Fixture.World(
                people: [.. Enumerable.Range(start: 2, count: 6).Select(selector: ordinal => Fixture.Person(
                        id: RunPopulation.SurvivorId(ordinal: ordinal), ordinal: ordinal,
                        role: ordinal < 7 ? "lumberjack" : "workshop-master"))])));
        Counted(view: busy, counts: [0, 0, 0, 0, 0, 0, 5, 1, 0]);
        Plain(row: Fixture.Row(view: busy, id: "unassigned"), note: "camp.people.plus-blocked.nobody");
        Plain(row: Fixture.Row(view: busy, id: "controlled"), note: "camp.people.players-note");
    }

    /// <summary>
    /// UA-8 and R19-4: 100 survivors stand by the number in their name whatever order the world has, so Survivor 2
    /// is before Survivor 10; two equal names stand by id and get a suffix. A selected person stays selected by id
    /// and is the pick. One who left is forgotten, and the pick is the first of the list again.
    /// </summary>
    [Fact]
    public void PeopleRoster_Order_NameThenStableId()
    {
        JsonElement[] people = [.. Enumerable.Range(start: 1, count: 100).Select(selector: ordinal => Fixture.Person(
                id: RunPopulation.SurvivorId(ordinal: ordinal), ordinal: ordinal))];
        string[] expected = [.. people.Select(selector: row => Reader.Text(row: row, name: "Id"))];
        var roster = new Roster();
        roster.Select(id: "survivor-05");
        foreach (JsonElement[] input in new[] { people, [.. Enumerable.Reverse(source: people)],
            Shuffled(rows: people) })
        {
            CampRosterView view = Fixture.View(roster: roster, readback: Fixture.Readback(world: Fixture.World(
                    people: input)));
            view.Board.People.Select(selector: person => person.Id).ShouldBe(expected: expected);
            view.Board.People.Where(predicate: person => person.Selected).Select(selector: person => person.Id)
                    .ShouldBe(expected: ["survivor-05"]);
            view.Board.People[^1].Label.ShouldBe(expected: Fixture.Name(ordinal: 100));
            Fixture.Row(view: view, id: "gatherer").Plus.ShouldBe(expected: "survivor-05");
        }

        CampRosterView gone = Fixture.View(roster: roster, readback: Fixture.Readback(world: Fixture.World(
                people: people.Where(predicate: (_, index) => index != 4))));
        roster.Selected.ShouldBeNull();
        gone.Board.People.ShouldAllBe(elementPredicate: person => !person.Selected);
        Fixture.Row(view: gone, id: "gatherer").Plus.ShouldBe(expected: "survivor-01");
        JsonElement[] twins = [Fixture.Person(id: "survivor-b", ordinal: 7), Fixture.Person(id: "survivor-a",
                ordinal: 7)];
        foreach (JsonElement[] input in new[] { twins, [.. Enumerable.Reverse(source: twins)] })
        {
            Fixture.View(roster: new Roster(), readback: Fixture.Readback(world: Fixture.World(people: input)))
                    .Board.People.Select(selector: person => (person.Id, person.Label)).ShouldBe(expected:
                    [
                        ("survivor-a", Twin(suffix: 1)), ("survivor-b", Twin(suffix: 2)),
                    ]);
        }
    }

    /// <summary>
    /// The host's status closes a job and the row says why, in its second line and on the dead plus: the job is
    /// full, the building that the line names does not stand, or the money is short. A job that nothing closes keeps
    /// its price line. A survivor that waits for a tool says so in the list.
    /// </summary>
    [Fact]
    public void PeopleRows_HostStatus_ExplainsEachJob()
    {
        JsonElement[] people =
        [
            Fixture.Person(id: "survivor-02", ordinal: 2, role: "lumberjack"),
            Fixture.Person(id: "survivor-03", ordinal: 3, role: "lumberjack"),
            Fixture.Person(id: "survivor-05", ordinal: 5, role: "hunter", activity: "WaitingForEquipment"),
            Fixture.Person(id: "survivor-06", ordinal: 6),
        ];
        JsonElement[] sites =
        [
            Fixture.Site(id: "sawmill.1", kind: "Sawmill"),
            Fixture.Site(id: "workshop.1", kind: "Workshop", standing: false),
        ];
        JsonElement[] works =
        [
            Fixture.Works(id: "sawmill.1", kind: "Sawmill", workers: 2, limit: 2),
            Fixture.Works(id: "workshop.1", kind: "Workshop"),
        ];
        JsonElement world = Fixture.World(people: people, sites: sites, works: works);
        var roster = new Roster();
        roster.SelectRow(id: "hunter");
        CampRosterView view = Fixture.View(roster: roster, readback: Fixture.Readback(world: world, money: 9,
                roles: Fixture.HostRows(world: world, money: 9, full: ["lumberjack", "workshop-master"])));
        Dead(view: view, row: "lumberjack", id: "camp.people.plus-blocked.full",
                text: Fixture.Line(id: "camp.people.plus-blocked.full"));
        Dead(view: view, row: "workshop-master", id: "camp.people.plus-blocked.building",
                text: Fixture.Line(id: "camp.people.plus-blocked.building", arguments: ("structure",
                        Fixture.Line(id: "camp.structure.workshop"))));
        foreach (string dear in new[] { "hunter", "melee-warrior", "warrior-archer" })
        {
            Dead(view: view, row: dear, id: "camp.people.plus-blocked.money", text: Fixture.Line(
                    id: "camp.people.plus-blocked.money", arguments: [("price", 15), ("money", 9)]));
        }

        CampJobRow gatherer = Fixture.Row(view: view, id: "gatherer");
        (gatherer.PlusEnabled, gatherer.Plus, gatherer.Note).ShouldBe(expected: (true, "survivor-06",
                Fixture.Line(id: "camp.people.job-note", arguments: ("price", 8))));
        view.Board.People.Single().Activity.ShouldBe(expected: Fixture.Line(id: "camp.activity.waiting-equipment"));
        Unquoted();
    }

    /// <summary>
    /// Every activity of the wire reads as its catalog row (UA-10): the table here names the ones without a target,
    /// and a new activity fails by its name. Gathering names the food, building and repairing the site, guarding the
    /// post. A person inside sleeps at night and hides from a danger by day; one in the sawmill hides at night. A
    /// building of which the camp has one reads as its plain word (R19-5), a site of an unknown kind as a building.
    /// Goods for the stash have their own line, and defending during the alarm reads as the alarm. A target that cannot
    /// be found fails closed.
    /// </summary>
    [Fact]
    public void PeopleActivity_Kinds_UseCatalogText()
    {
        JsonElement calm = Places(alarm: false);
        string[] targeted = ["Gathering", "Building", "Repairing", "Guarding"];
        foreach (string kind in FoundationCampProtocol.Activities.Except(second: targeted,
                comparer: StringComparer.Ordinal))
        {
            _activities.ShouldContainKey(key: kind);
            Activity(world: calm, kind: kind).ShouldBe(expected: Fixture.Line(id: _activities[kind]),
                    customMessage: kind);
        }

        (string kind, string? target, string row, string argument, string value)[] targets =
        [
            ("Gathering", "left.berry.1", "gathering", "food", Fixture.Line(id: "item.IT-08.name")),
            ("Gathering", "left.potato.1", "gathering", "food", Fixture.Line(id: "item.IT-28.name")),
            ("Gathering", "IT-10", "gathering", "food", Fixture.Line(id: "item.IT-10.name")),
            ("Building", "right.wall.2", "building", "site", Numbered(structure: "wall", number: 2, side: "right")),
            ("Repairing", "left.wall.1", "repairing", "site", Numbered(structure: "wall", number: 1, side: "left")),
            ("Building", "sawmill.a", "building", "site", Numbered(structure: "sawmill", number: 2, side: "right")),
            ("Building", "sawmill.b", "building", "site", Numbered(structure: "sawmill", number: 1, side: "right")),
            ("Building", "barracks.1", "building", "site", Fixture.Line(id: "camp.structure.barracks")),
            ("Building", "workshop.1", "building", "site", Fixture.Line(id: "camp.structure.workshop")),
            ("Repairing", "main", "repairing", "site", Fixture.Line(id: "camp.structure.main")),
            ("Building", "greenhouse.1", "building", "site", Fixture.Line(id: "camp.cue.building")),
            ("Guarding", null, "guarding", "post", Fixture.Line(id: "camp.guard.refuge")),
            ("Guarding", "main", "guarding", "post", Fixture.Line(id: "camp.guard.refuge")),
            ("Guarding", "right.wall.1", "guarding", "post", Numbered(structure: "wall", number: 1, side: "right")),
        ];
        foreach ((string kind, string? target, string row, string argument, string value) in targets)
        {
            Activity(world: calm, kind: kind, target: target).ShouldBe(expected: Fixture.Line(
                    id: "camp.activity." + row, arguments: (argument, value)), customMessage: kind + " " + target);
        }

        Carried(world: calm);
        Activity(world: Places(alarm: true), kind: "Defending").ShouldBe(expected: Fixture.Line(
                id: "camp.activity.alarm"));
        JsonObject night = JsonObject.Create(element: calm).ShouldNotBeNull();
        night["Clock"] = new JsonObject { ["Night"] = true };
        JsonElement dark = JsonSerializer.SerializeToElement(value: night);
        Activity(world: dark, kind: "Sheltering").ShouldBe(expected: Fixture.Line(id: "camp.activity.sleeping"));
        Activity(world: dark, kind: "Sawing").ShouldBe(expected: Fixture.Line(id: "camp.activity.staying-inside"));
        (string kind, string? target)[] unresolvable =
        [
            ("Gathering", "nowhere"), ("Gathering", null), ("Building", null), ("Repairing", "gone.site"),
            ("Guarding", "gone.site"), ("Repairing", "odd.wall"),
        ];
        foreach ((string kind, string? target) in unresolvable)
        {
            Should.Throw<InvalidDataException>(actual: () => Activity(world: calm, kind: kind, target: target))
                    .Message.ShouldStartWith(expected: "CAMP_ROSTER_TARGET", customMessage: kind + " " + target);
        }
    }

    /// <summary>
    /// The job table of the client has the jobs of jobs.json in their order. The word of its tool follows the item
    /// list of the job; its building, the line for its goods and the activity that brings them follow the work list.
    /// Every text row of the tab formats in both catalogs.
    /// </summary>
    [Fact]
    public void CampRoles_PackagedJobs_MatchRequirementTable()
    {
        using var jobs = JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/config/jobs.json")));
        JsonElement[] roles = [.. jobs.RootElement.GetProperty(propertyName: "roles").EnumerateArray()];
        Roster.Roles.Select(selector: role => role.Id).ShouldBe(expected: roles.Select(selector: role =>
                Reader.Text(row: role, name: "roleId")));
        foreach ((CampRosterRole role, JsonElement config) in Roster.Roles.Zip(second: roles))
        {
            string tool = Tool(items: Strings(row: config, name: "requiredItems"));
            string[] work = Strings(row: config, name: "work");
            bool saws = work.Contains(value: "saw-wood", comparer: StringComparer.Ordinal);
            bool crafts = work.Contains(value: "craft", comparer: StringComparer.Ordinal);
            (role.Item, role.Site, role.Carry, role.CarryActivity).ShouldBe(expected: (
                    tool is "none" ? null : "camp.people.requirement-item." + tool,
                    saws ? "Sawmill" : crafts ? "Workshop" : null, saws ? "camp.activity.carrying-wood" : null,
                    saws ? "Delivering" : null), customMessage: role.Id);
        }

        CampTabTests.Resolves(ids: Roster.CopyIds);
    }

    /// <summary>The catalog row of every activity that needs no target.</summary>
    private static readonly Dictionary<string, string> _activities = new(comparer: StringComparer.Ordinal)
    {
        ["Idle"] = "camp.activity.idle",
        ["Returning"] = "camp.activity.returning",
        ["Depositing"] = "camp.activity.depositing",
        ["WaitingForEquipment"] = "camp.activity.waiting-equipment",
        ["CollectingEquipment"] = "camp.activity.collecting-equipment",
        ["RestockingFood"] = "camp.activity.restocking-food",
        ["RestockingArrows"] = "camp.activity.restocking-arrows",
        ["Eating"] = "camp.activity.eating",
        ["Hunting"] = "camp.activity.hunting",
        ["Delivering"] = "camp.activity.delivering",
        ["Hauling"] = "camp.activity.hauling",
        ["Clearing"] = "camp.activity.clearing",
        ["Fleeing"] = "camp.activity.fleeing",
        ["Defending"] = "camp.activity.defending",
        ["Retreating"] = "camp.activity.retreating",
        ["Sheltering"] = "camp.activity.staying-inside",
        ["Mustering"] = "camp.activity.alarm",
        ["Sawing"] = "camp.activity.sawing",
        ["Crafting"] = "camp.activity.crafting",
        ["Foraging"] = "camp.activity.foraging",
        ["Assaulting"] = "camp.activity.assaulting",
        ["AssaultReturning"] = "camp.activity.assault-returning",
    };

    /// <summary>Checks the ids of the nine rows and the title of each with its count.</summary>
    private static void Counted(CampRosterView view, int[] counts)
    {
        string[] ids = ["unassigned", "gatherer", "hunter", "melee-warrior", "warrior-archer", "worker", "lumberjack",
            "workshop-master", "controlled"];
        view.Board.Rows.Select(selector: row => (row.Id, row.Count, row.Limit, row.Title)).ShouldBe(expected:
                ids.Zip(second: counts).Select(selector: pair => (pair.First, pair.Second, (int?)null,
                        Title(row: pair.First, count: pair.Second))));
    }

    /// <summary>Checks a row without buttons: no hint, no pick, no price, and its own sentence.</summary>
    private static void Plain(CampJobRow row, string note)
    {
        (row.Buttons, row.PlusEnabled, row.MinusEnabled, row.PlusHint, row.MinusHint, row.Plus, row.Minus)
                .ShouldBe(expected: (false, false, false, null, null, null, null), customMessage: row.Id);
        (row.Terms, row.NoteId, row.Note).ShouldBe(expected: (null, note, Fixture.Line(id: note)),
                customMessage: row.Id);
    }

    /// <summary>Checks the selected row, the heading of the people and their ids; an empty list says why.</summary>
    private static void Listed(CampRosterView view, string row, string[] ids)
    {
        (view.Board.Selected, view.Board.Heading, view.Board.Empty is null).ShouldBe(expected: (row,
                Title(row: row, count: ids.Length), ids.Length > 0));
        view.Board.Rows.Where(predicate: item => item.Selected).Select(selector: item => item.Id)
                .ShouldBe(expected: [row]);
        view.Board.People.Select(selector: person => person.Id).ShouldBe(expected: ids);
    }

    private static string Title(string row, int count)
    {
        return Fixture.Line(id: "camp.people.job-count", arguments: [("role", Fixture.RowName(id: row)),
            ("count", count)]);
    }

    /// <summary>Checks a dead plus whose reason also takes the second line of the row.</summary>
    private static void Dead(CampRosterView view, string row, string id, string text)
    {
        CampJobRow line = Fixture.Row(view: view, id: row);
        (line.PlusEnabled, line.PlusHint, line.Note, line.NoteId).ShouldBe(expected: (false, text, text, id),
                customMessage: row);
        Roster.Job(view: view, row: row, plus: true).ShouldBeNull(customMessage: row);
    }

    /// <summary>
    /// A camp with one holder of every job and one survivor without a job. Before the first camp-role row comes,
    /// both buttons of every job say that the camp opens and there is no price. When the host names a status that
    /// the client has no words for, both say that the camp is unavailable and the price line stays (U-15).
    /// </summary>
    private static void Unquoted()
    {
        JsonElement world = Fixture.World(people: [Fixture.Person(id: "survivor-20", ordinal: 20),
            .. Roster.Roles.Skip(count: 1).Select(selector: (role, index) => Fixture.Person(
                    id: RunPopulation.SurvivorId(ordinal: index + 2), ordinal: index + 2, role: role.Id))]);
        JsonElement[] unknown = [.. Fixture.HostRows(world: world, money: 100).Select(selector: row => Fixture.Offer(
                target: Reader.Text(row: row, name: "TargetId"),
                price: row.GetProperty(propertyName: "Price").GetInt32(), status: "Rejected"))];
        foreach ((JsonElement[] roles, string id) in new[]
        {
            (Array.Empty<JsonElement>(), "camp.pending.opening"), (unknown, "camp.error.unavailable"),
        })
        {
            CampRosterView view = Fixture.View(roster: new Roster(), readback: Fixture.Readback(world: world,
                    roles: roles));
            string reason = Fixture.Line(id: id);
            foreach (CampJobRow row in view.Board.Rows.Where(predicate: row => row.Buttons))
            {
                (row.PlusEnabled, row.PlusHint, row.MinusEnabled, row.MinusHint).ShouldBe(expected: (false, reason,
                        false, reason), customMessage: row.Id);
                (row.Terms is null, row.Note).ShouldBe(expected: (roles.Length == 0, row.Terms ?? reason),
                        customMessage: row.Id);
                Roster.Job(view: view, row: row.Id, plus: true).ShouldBeNull(customMessage: row.Id);
                Roster.Job(view: view, row: row.Id, plus: false).ShouldBeNull(customMessage: row.Id);
            }
        }
    }

    /// <summary>
    /// Goods on the way to the stash: wood of a lumberjack, food of a hunter, and loot of anybody whose target is the
    /// stash. Another target of a hauler is the walk to the loot.
    /// </summary>
    private static void Carried(JsonElement world)
    {
        foreach ((string job, string kind, string? target, string row) in new[]
        {
            ("lumberjack", "Delivering", null, "camp.activity.carrying-wood"),
            ("hunter", "Delivering", null, "camp.activity.delivering"),
            ("unassigned", "Hauling", "foundation.stash", "camp.activity.delivering"),
            ("lumberjack", "Hauling", "foundation.stash", "camp.activity.delivering"),
            ("unassigned", "Hauling", "loot.1", "camp.activity.hauling"),
        })
        {
            Activity(world: world, kind: kind, target: target, job: job).ShouldBe(expected: Fixture.Line(id: row),
                    customMessage: job + " " + kind + " " + target);
        }
    }

    private static string Activity(JsonElement world, string kind, string? target = null, string job = "unassigned")
    {
        return CampRosterWording.Activity(copy: Fixture.English, person: new CampRosterPerson(id: "survivor-02",
                ordinal: 2, role: job, activity: kind, targetId: target, reason: null, atMainBuilding: true,
                controllerSlot: null), world: world, works: CampWorksReader.Read(world: world, items: null));
    }

    /// <summary>
    /// Makes the world of the activity test: one building of a kind and two sawmills, walls on both sides, a wall
    /// without a side, a site of a kind that the client does not know, and two plants.
    /// </summary>
    private static JsonElement Places(bool alarm)
    {
        return Fixture.World(people: [], sites:
        [
            Fixture.Site(id: "main", kind: "Main", side: "Center"),
            Fixture.Site(id: "right.wall.2", kind: "Wall", x: 40), Fixture.Site(id: "right.wall.1", kind: "Wall",
                    x: 20), Fixture.Site(id: "left.wall.1", kind: "Wall", side: "Left", x: -10),
            Fixture.Site(id: "odd.wall", kind: "Wall", side: "Center", x: 5),
            Fixture.Site(id: "barracks.1", kind: "Barracks", side: "Left", x: -30),
            Fixture.Site(id: "sawmill.a", kind: "Sawmill", x: 60), Fixture.Site(id: "sawmill.b", kind: "Sawmill",
                    x: 50), Fixture.Site(id: "workshop.1", kind: "Workshop", x: 30),
            Fixture.Site(id: "greenhouse.1", kind: "Greenhouse", x: 70),
        ], works: [Fixture.Works(id: "main", kind: "Main", places: 6, alarm: alarm)], plants:
        [
            JsonSerializer.SerializeToElement(value: new { Id = "left.berry.1", Food = "IT-08", X = -5, Stock = 3 }),
            JsonSerializer.SerializeToElement(value: new { Id = "left.potato.1", Food = "IT-28", X = -9, Stock = 2 }),
        ]);
    }

    private static string Numbered(string structure, int number, string side)
    {
        return Fixture.Line(id: "camp.site.name", arguments: [("structure", Fixture.Line(
                id: "camp.structure." + structure)), ("number", number), ("side", Fixture.Line(
                        id: "camp.side." + side))]);
    }

    /// <summary>Words the label of the survivor 7 when another survivor has the same name.</summary>
    private static string Twin(int suffix)
    {
        return Fixture.Line(id: "camp.people.name-suffix", arguments: [("name", Fixture.Name(ordinal: 7)),
            ("suffix", suffix)]);
    }

    private static JsonElement[] Shuffled(JsonElement[] rows)
    {
        var random = new Random(Seed: 7018);
        return [.. rows.OrderBy(keySelector: _ => random.Next())];
    }

    /// <summary>
    /// Names the tool words of a job by its items: a bow, a hammer, the axe when it is the only item, or any
    /// one-handed melee weapon. Another list of items has no words and fails.
    /// </summary>
    private static string Tool(string[] items)
    {
        string[] melee = ["IT-03", "IT-04", "IT-05", "IT-06", "IT-26"];
        return items switch
        {
            [] => "none",
            ["IT-07", "IT-02"] => "bow",
            ["IT-25"] => "hammer",
            ["IT-26"] => "axe",
            _ when items.All(predicate: item => melee.Contains(value: item, comparer: StringComparer.Ordinal))
                    => "melee",
            _ => string.Join(separator: "+", value: items),
        };
    }

    private static string[] Strings(JsonElement row, string name)
    {
        return [.. row.GetProperty(propertyName: name).EnumerateArray().Select(selector: item =>
                item.GetString().ShouldNotBeNull())];
    }
}
