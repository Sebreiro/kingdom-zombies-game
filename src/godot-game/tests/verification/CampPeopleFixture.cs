using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;
using Roster = KingdomZombies.Foundation.Camp.FoundationCampRoster;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Makes hand-made camps for the tests of the People tab: the public world, the private camp scope and the rows the
/// host would send for them, all with the member names of the wire. It holds no test. The test
/// <see cref="CampPeopleTabTests.PeopleFixture_HandMadeRows_MatchTheHost"/> compares every kind of row with a real
/// host. The base readback is shared by all tests and nobody changes it.
/// </summary>
internal static class CampPeopleFixture
{
    /// <summary>The survivor that the local player controls in the base readback, as player 1.</summary>
    internal const string Owner = "survivor-01";

    /// <summary>Gets one real solo readback; it gives the roster and the status view.</summary>
    internal static FoundationRunReadback Base => _base.Value;

    /// <summary>Gets the control epoch of the base readback.</summary>
    internal static long Epoch => Base.Views["status"].Epoch;

    /// <summary>Gets the packaged English catalog.</summary>
    internal static FoundationCampCopy English => _english.Value;

    /// <summary>Gets the price of a recruit in jobs.json.</summary>
    internal static int RecruitPrice => _jobs.Value.recruit;

    /// <summary>Gets the price of a job in jobs.json.</summary>
    internal static int Price(string role)
    {
        return _jobs.Value.jobs.Single(predicate: job => Reader.Same(left: job.role, right: role)).price;
    }

    /// <summary>Makes one public People row.</summary>
    internal static JsonElement Person(string id, long ordinal, string role = "unassigned", string activity = "Idle",
            string? target = null, int? slot = null, bool atMainBuilding = true)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Id = id,
            Ordinal = ordinal,
            Role = role,
            Activity = activity,
            TargetId = target,
            Reason = (string?)null,
            AtMainBuilding = atMainBuilding,
            ControllerSlot = slot,
        });
    }

    /// <summary>Makes one public Sites row without an order: a building that stands, or one never built.</summary>
    internal static JsonElement Site(string id, string kind, string side = "Right", long x = 0, bool standing = true)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Id = id,
            Kind = kind,
            Side = side,
            X = x,
            Tier = standing ? 1 : 0,
            State = standing ? "Completed" : "Unbuilt",
            Health = standing ? 250m : (decimal?)null,
            Maximum = standing ? 250m : (decimal?)null,
            Order = (string?)null,
            OrderTier = (int?)null,
            WorkDone = (decimal?)null,
            WorkTotal = (decimal?)null,
            Workers = 0,
            Waiting = (string?)null,
        });
    }

    /// <summary>
    /// Makes one public Works row of a building at rest, with the members of its kind set and every other one null.
    /// Its Sites row must be in the same world with the same kind, or the reader drops it. A sawmill or a workshop
    /// that does not stand has the limit 0. Nobody is inside and nothing is on the bench. The word
    /// <paramref name="waiting"/> says what stops all free people of a sawmill or a workshop.
    /// </summary>
    internal static JsonElement Works(string id, string kind, int workers = 0, int limit = 0, int places = 0,
            bool alarm = false, int stashWood = 0, string? waiting = null)
    {
        bool housing = kind is "Main" or "Barracks";
        bool jobs = kind is "Sawmill" or "Workshop";
        bool bench = kind is "Workshop";
        return JsonSerializer.SerializeToElement(value: new
        {
            Id = id,
            Inside = bench ? (int?)null : 0,
            Places = housing ? places : (int?)null,
            Alarm = kind is "Main" ? alarm : (bool?)null,
            Workers = jobs ? workers : (int?)null,
            WorkerLimit = jobs ? limit : (int?)null,
            Working = jobs ? false : (bool?)null,
            Wood = jobs ? 0 : (int?)null,
            WoodLimit = jobs ? limit * 10 : (int?)null,
            Queue = bench ? Array.Empty<string>() : null,
            QueueMoves = bench ? 0 : (int?)null,
            Products = bench ? Array.Empty<string>() : null,
            Progress = bench ? 0 : (int?)null,
            StashWood = bench ? stashWood : (int?)null,
            Waiting = jobs ? waiting : null,
        });
    }

    /// <summary>Makes a public world with every collection that the roster reads.</summary>
    internal static JsonElement World(IEnumerable<JsonElement> people, IEnumerable<JsonElement>? sites = null,
            IEnumerable<JsonElement>? works = null, IEnumerable<JsonElement>? plants = null,
            IEnumerable<JsonElement>? events = null)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            People = people,
            Sites = sites ?? [],
            Works = works ?? [],
            Plants = plants ?? [],
            CampEvents = events ?? [],
        });
    }

    /// <summary>
    /// Makes the camp-role rows that the host sends to an acting player at the main building: every survivor by id,
    /// every job in the order of jobs.json, always with the price of the job. The first check that holds gives the
    /// status: a player controls the survivor, it is the own job, the job is one of <paramref name="full"/>, the
    /// money is short.
    /// </summary>
    internal static ImmutableArray<JsonElement> HostRows(JsonElement world, long money, params string[] full)
    {
        return [.. world.GetProperty(propertyName: "People").EnumerateArray()
                .Select(selector: row => (id: Reader.Text(row: row, name: "Id"),
                        role: Reader.Text(row: row, name: "Role"), controlled: row.GetProperty(
                                propertyName: "ControllerSlot").ValueKind is not JsonValueKind.Null))
                .OrderBy(keySelector: person => person.id, comparer: StringComparer.Ordinal)
                .SelectMany(selector: person => _jobs.Value.jobs.Select(selector: job => Offer(
                        target: person.id + "/" + job.role, price: job.price, status: job switch
                        {
                            _ when person.controlled => "Controlled",
                            _ when Reader.Same(left: person.role, right: job.role) => "NotEligible",
                            _ when full.Contains(value: job.role, comparer: StringComparer.Ordinal) => "JobFull",
                            _ when job.price > money => "InsufficientMoney",
                            _ => "Accepted",
                        })))];
    }

    /// <summary>Makes one row of the camp scope; the target of a camp-role row is the survivor/job pair.</summary>
    internal static JsonElement Offer(string? target, int price, string status, string kind = "camp-role")
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Kind = kind,
            TargetId = target,
            Price = price,
            Status = status,
        });
    }

    /// <summary>Makes the camp scope header of an acting player at the main building.</summary>
    internal static JsonElement Header(long population = 6, long places = 9, JsonElement? tools = null)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            AtMainBuilding = true,
            StashMoney = 0,
            Foods = FoundationCampQuote.Foods.Select(selector: food => new { DefinitionId = food.Food, Stock = 0 }),
            Tools = tools ?? Tools(),
            Population = population,
            PopulationCap = places,
        });
    }

    /// <summary>Makes the header member Tools: one row for every job with a tool. The default stock is 4.</summary>
    internal static JsonElement Tools(params (string role, long stock)[] stocks)
    {
        return JsonSerializer.SerializeToElement(value: _jobs.Value.jobs.Where(predicate: job => job.tool)
                .Select(selector: job => new
                {
                    Role = job.role,
                    Stock = stocks.Where(predicate: item => Reader.Same(left: item.role, right: job.role))
                            .Select(selector: item => item.stock).DefaultIfEmpty(defaultValue: 4).Single(),
                }));
    }

    /// <summary>
    /// Makes the readback that the roster builds from: the base roster, the world, the status view with the carried
    /// money, and a camp scope of the base epoch. Without <paramref name="roles"/> the scope has the rows of
    /// <see cref="HostRows"/> with no full job; a null <paramref name="recruit"/> leaves the recruit row out.
    /// </summary>
    internal static FoundationRunReadback Readback(JsonElement world, long money = 100,
            IEnumerable<JsonElement>? roles = null, string? recruit = "Accepted", JsonElement? header = null)
    {
        IEnumerable<JsonElement> offers = roles ?? HostRows(world: world, money: money);
        ImmutableArray<JsonElement> rows = recruit is null ? [.. offers] : [Offer(target: null,
                price: RecruitPrice, status: recruit, kind: "camp-recruit"), .. offers];
        var camp = new FoundationRunView(revision: 1, epoch: Epoch, token: 0, header: header ?? Header(), rows: rows);
        return new FoundationRunReadback(roster: Base.Roster, world: world, views: Base.Views.SetItem(key: "status",
                value: Status(money: money)).SetItem(key: Model.CampScope, value: camp), feedback: null);
    }

    /// <summary>
    /// Builds the People view of a hand-made readback for the owner. <paramref name="changed"/> is the last accepted
    /// job change, which the tab takes from the request tracker of the window.
    /// </summary>
    internal static CampRosterView View(Roster roster, FoundationRunReadback readback, FoundationCampCopy? copy = null,
            CampWindowOutcome? result = null, CampWindowSubmission? inFlight = null, long now = 0,
            CampWindowOutcome? changed = null)
    {
        return roster.Build(copy: copy ?? English, readback: readback, epoch: Epoch, survivor: Owner, result: result,
                inFlight: inFlight, now: now, changed: changed);
    }

    /// <summary>Gets one row of the job list.</summary>
    internal static CampJobRow Row(CampRosterView view, string id)
    {
        return view.Board.Rows.Single(predicate: row => Reader.Same(left: row.Id, right: id));
    }

    /// <summary>Words a text row by the catalog: a text argument is a label, every other one a whole number.</summary>
    internal static string Line(string id, params (string name, object value)[] arguments)
    {
        CampCopyArgument[] filled = [.. arguments.Select(selector: item => item.value is string text
                ? CampCopyArgument.Label(name: item.name, value: text) : CampCopyArgument.Integer(name: item.name,
                        value: Convert.ToInt64(value: item.value,
                                provider: System.Globalization.CultureInfo.InvariantCulture)))];
        return filled.Length == 0 ? English.Text(id: id) : English.Format(id: id, arguments: filled);
    }

    /// <summary>Names a row of the job list: the unemployed, the players, or the job.</summary>
    internal static string RowName(string id)
    {
        return English.Text(id: id switch
        {
            "unassigned" => "camp.people.unemployed",
            "controlled" => "camp.people.players",
            _ => "camp.role." + id,
        });
    }

    /// <summary>Gets the shown name of a survivor by its number.</summary>
    internal static string Name(long ordinal)
    {
        return English.SurvivorName(ordinal: ordinal);
    }

    /// <summary>Gives the answer of the host to a request, made by the request tracker of the window.</summary>
    internal static CampWindowOutcome Answer(CampWindowTerms terms, string status, long now = 0)
    {
        return CampTabTests.OpenModel(epoch: Epoch, tab: CampWindowTab.People).Requests.Track(
                tab: CampWindowTab.People, terms: terms, receipt: (1, status), watermark: 0, now: now)
                .ShouldNotBeNull();
    }

    /// <summary>Gives a request of a guest that still waits for its answer, made by the same tracker.</summary>
    internal static CampWindowSubmission Sent(CampWindowTerms terms)
    {
        Model model = CampTabTests.OpenModel(epoch: Epoch, tab: CampWindowTab.People);
        model.Requests.Track(tab: CampWindowTab.People, terms: terms, receipt: (1, "Pending"), watermark: 0, now: 0)
                .ShouldBeNull();
        return model.InFlight.ShouldNotBeNull();
    }

    private static readonly Lazy<FoundationRunReadback> _base = new(valueFactory: () =>
            CampTabTests.OpenSolo().solo.ReadRunRender().ShouldNotBeNull());

    private static readonly Lazy<FoundationCampCopy> _english = new(valueFactory: CampTabTests.English);

    private static readonly Lazy<(int recruit, ImmutableArray<(string role, int price, bool tool)> jobs)> _jobs =
            new(valueFactory: Jobs);

    /// <summary>Reads the recruit price and every job with its price and whether it needs an item.</summary>
    private static (int recruit, ImmutableArray<(string role, int price, bool tool)> jobs) Jobs()
    {
        using var file = JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/config/jobs.json")));
        JsonElement root = file.RootElement;
        return (root.GetProperty(propertyName: "recruitment").GetProperty(propertyName: "price").GetInt32(),
                [.. root.GetProperty(propertyName: "roles").EnumerateArray().Select(selector: role => (
                        Reader.Text(row: role, name: "roleId"), role.GetProperty(propertyName: "price").GetInt32(),
                        role.GetProperty(propertyName: "requiredItems").GetArrayLength() > 0))]);
    }

    /// <summary>Makes the status view of the base with another amount of carried money.</summary>
    private static FoundationRunView Status(long money)
    {
        FoundationRunView real = Base.Views["status"];
        JsonNode header = JsonNode.Parse(json: real.Header.GetRawText()).ShouldNotBeNull();
        header["Hud"].ShouldNotBeNull()["Money"] = money;
        return new FoundationRunView(revision: real.Revision, epoch: real.Epoch, token: real.Token,
                header: JsonSerializer.SerializeToElement(value: header), rows: real.Rows);
    }
}
