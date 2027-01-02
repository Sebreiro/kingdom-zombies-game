using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a very large save opens like a small one: the time of its checks grows with the number of its rows and
/// not with the square of it. No number of rows is refused, because a long run may really have many.
/// </summary>
[Trait("Tier", "1")]
public sealed class SaveSizeTests
{
    /// <summary>Takes the place where the measured times go.</summary>
    public SaveSizeTests(ITestOutputHelper output)
    {
        _output = output;
    }

    /// <summary>
    /// Four times as many rows need about four times as long, and never close to sixteen times. This holds on every
    /// computer, where the fixed limit of the other tests only fits a slow one. A computer that works beside the test
    /// can stretch one measurement, so the shortest of three times counts for each file. A slow round of the small file
    /// alone then hides nothing.
    /// </summary>
    [Theory]
    [InlineData("piles")]
    [InlineData("dead")]
    [InlineData("people")]
    public void Load_FourTimesTheRows_IsNoSquare(string rows)
    {
        Action<JsonNode, int> add = rows switch
        {
            "piles" => AddPiles,
            "dead" => AddDead,
            _ => AddPeople,
        };
        byte[][] files = [.. new[] { Few, 4 * Few }.AsParallel().AsOrdered().Select(selector: count =>
                SaveFileTests.Rerun(edit: run => add(arg1: run, arg2: count)))];
        _ = SaveContainer.Read(file: files[0]);
        double[] best = [double.MaxValue, double.MaxValue];
        for (int round = 0; round < 3; round++)
        {
            for (int size = 0; size < files.Length; size++)
            {
                var watch = Stopwatch.StartNew();
                _ = SaveContainer.Read(file: files[size]);
                best[size] = Math.Min(val1: best[size], val2: watch.Elapsed.TotalMilliseconds);
            }
        }

        _output.WriteLine(message: string.Create(provider: CultureInfo.InvariantCulture,
                handler: $"{rows}: {best[0]:0} ms and {best[1]:0} ms"));
        (best[1] / best[0]).ShouldBeLessThanOrEqualTo(expected: MostGrowth);
    }

    /// <summary>
    /// A camp with 100,000 piles passes every check of a load and opens. Each tenth of them has a thing in it.
    /// </summary>
    [Fact]
    public void Load_ManyPiles_Opens()
    {
        byte[] file = SaveFileTests.Rerun(edit: run => AddPiles(run: run, count: Rows));
        _output.WriteLine(message: "file of 100,000 piles: " + (file.Length / 1000) + " kB");
        Timed(name: "look at its header and check sums", work: () => SaveContainer.Check(file: file)).reason.ShouldBe(
                expected: SaveReason.None);
        SavedRun saved = Timed(name: "check of 100,000 piles", work: () => SaveContainer.Read(file: file));
        FoundationSession session = Timed(name: "opening of 100,000 piles", work: () => RunResume.Open(saved: saved,
                sessionId: "session-large", playerId: "player-large", actorId: "actor-large", label: "Large"));
        session.Publication.Loot.Targets.Count.ShouldBeGreaterThanOrEqualTo(expected: Rows);
    }

    /// <summary>
    /// 40,000 dead zombies whose corpses still have something, and an arrow in each of them, pass every check of a
    /// load. A run that kills many zombies and empties few corpses keeps all these rows.
    /// </summary>
    [Fact]
    public void Load_ManyDead_Passes()
    {
        byte[] file = SaveFileTests.Rerun(edit: run => AddDead(run: run, count: 40_000));
        SavedRun saved = Timed(name: "check of 40,000 dead", work: () => SaveContainer.Read(file: file));
        saved.Run.Loot.Deaths.Length.ShouldBe(expected: 40_000);
    }

    /// <summary>
    /// 50,000 people with a job change, a borrowed tool, and a search pass every check of a load.
    /// </summary>
    [Fact]
    public void Load_ManyPeople_Passes()
    {
        byte[] file = SaveFileTests.Rerun(edit: run => AddPeople(run: run, count: 50_000));
        SavedRun saved = Timed(name: "check of 50,000 people", work: () => SaveContainer.Read(file: file));
        saved.Run.Population.Survivors.Length.ShouldBeGreaterThan(expected: 50_000);
    }

    /// <summary>
    /// A stash that counts more pages than anybody can fill. A thing that fits no page is refused at once, and any
    /// other thing gets the first free place, or a page of its own behind the last one.
    /// </summary>
    [Fact]
    public void Stash_VeryManyPages_AreNotWalked()
    {
        FoundationSession session = SaveStoreTests.Started();
        RunInventory full = session.Publication.Inventory;
        RunInventory many = full.WithItems(items: full.Items, stashPageCount: int.MaxValue);
        ItemDefinition small = session.Publication.Definitions.Items["IT-08"];
        var large = new ItemDefinition(id: small.Id, footprint: new GridSize(width: 64, height: 64),
                maxStack: small.MaxStack, weightKilograms: small.WeightKilograms, rotatable: small.Rotatable,
                slot: null, storage: null, maximumCondition: null, appearance: small.Appearance);
        (StashCell? none, StashCell? free) = Timed(name: "two searches in 2,147,483,647 pages", work: () => (
                InventoryCellSearch.FindStashCell(inventory: many, definition: large),
                InventoryCellSearch.FindStashCell(inventory: many, definition: small)));
        none.ShouldBeNull();
        free.ShouldBe(expected: InventoryCellSearch.FindStashCell(inventory: full, definition: small));
    }

    private const int Rows = 100_000;
    private const int Few = 10_000;

    /// <summary>The middle between the growth of a line, 4, and the one of a square, 16.</summary>
    private const double MostGrowth = 8;

    /// <summary>
    /// The most milliseconds of one of these. Each takes about a tenth of it, and took far longer while the checks
    /// compared each row with each other one.
    /// </summary>
    private const long Limit = 15_000;
    private readonly ITestOutputHelper _output;

    private static void AddPiles(JsonNode run, int count)
    {
        JsonObject inventory = run["Inventory"].ShouldNotBeNull().AsObject();
        JsonArray items = SaveFileTests.List(parent: inventory, names: "Items");
        JsonNode model = items[0].ShouldNotBeNull();
        long next = inventory["NextItemId"].ShouldNotBeNull().GetValue<long>();
        for (int row = 1; row <= count; row++)
        {
            string id = "run.pile." + row;
            var anchor = new JsonObject
            {
                ["Id"] = id,
                ["Contact"] = new JsonObject { ["X"] = row, ["Y"] = 0 },
                ["Kind"] = 3,
            };
            SaveFileTests.List(parent: run, names: ["World", "Anchors"]).Add(item: anchor.DeepClone());
            SaveFileTests.List(parent: run, names: ["Loot", "Targets"]).Add(item: (JsonNode)new JsonObject
            {
                ["Anchor"] = anchor,
                ["Generated"] = true,
                ["EmptySince"] = row % 10 == 0 ? null : 0,
            });
            if (row % 10 != 0)
            {
                continue;
            }

            JsonObject item = model.DeepClone().AsObject();
            item["Id"] = next++;
            JsonObject place = item["Location"].ShouldNotBeNull().AsObject();
            (place["Kind"], place["TargetId"], place["Slot"]) = (2, id, null);
            items.Add(item: (JsonNode)item);
        }

        inventory["NextItemId"] = next;
        run["Loot"].ShouldNotBeNull()["LastTargetId"] = count;
    }

    private static void AddDead(JsonNode run, int count)
    {
        JsonObject model = SaveFileTests.List(parent: run, names: ["Population", "Survivors"])[0].ShouldNotBeNull()
                .AsObject();
        for (int row = 1; row <= count; row++)
        {
            string id = "zombie-" + row.ToString(format: "D6", provider: CultureInfo.InvariantCulture);
            JsonObject body = model.DeepClone().AsObject();
            (body["Id"], body["Role"], body["Health"], body["Hostile"]) = (id, "runner", 0, true);
            SaveFileTests.List(parent: run, names: ["Population", "Survivors"]).Add(item: (JsonNode)body);
            Add(run: run, list: ["Campaign", "Zombies"], json: $$"""
                    {"Id":"{{id}}","WaveId":"wave.regular.1.right.portal.1","SourceId":"right.portal.1","Mode":0,
                    "DestinationId":null,"TargetId":null,"Direction":0,"StopX":null}
                    """);
            string anchor = $$"""{"Id":"run.corpse.{{row}}","Contact":{"X":{{row}},"Y":0},"Kind":2}""";
            Add(run: run, list: ["World", "Anchors"], json: anchor);
            Add(run: run, list: ["Loot", "Targets"], json: $$"""
                    {"Anchor":{{anchor}},"Generated":true,"EmptySince":4000}
                    """);
            Add(run: run, list: ["Loot", "Deaths"], json: $$"""
                    {"SurvivorId":"{{id}}","CorpseId":"run.corpse.{{row}}","Contact":{"X":{{row}},"Y":0},"At":4000,
                    "Lease":null}
                    """);
            string hit = $$"""
                    {"SourceId":"survivor-01","SourceKind":0,"TargetId":"{{id}}","Raw":22,"Damage":22,"HealthBefore":1,
                    "HealthAfter":0,"At":4000}
                    """;
            Add(run: run, list: ["Combat", "FatalHits"], json: hit);
            Add(run: run, list: ["Combat", "Impacts"], json: $$"""
                    {"ArrowId":{{row}},"SourceId":"survivor-01","SourceKind":0,"Type":0,"TargetId":"{{id}}","Kind":2,
                    "At":4000,"Damage":22,"Hit":{{hit}}}
                    """);
        }

        run["Campaign"].ShouldNotBeNull()["LastZombie"] = count;
        run["Loot"].ShouldNotBeNull()["LastTargetId"] = count;
        run["Combat"].ShouldNotBeNull()["LastArrowId"] = count;
    }

    private static void AddPeople(JsonNode run, int count)
    {
        JsonObject model = SaveFileTests.List(parent: run, names: ["Population", "Survivors"])[0].ShouldNotBeNull()
                .AsObject();
        foreach (string id in Enumerable.Range(start: 1, count: count).Select(selector: row => "survivor-" + (row
                + 100_000)))
        {
            JsonObject body = model.DeepClone().AsObject();
            body["Id"] = id;
            SaveFileTests.List(parent: run, names: ["Population", "Survivors"]).Add(item: (JsonNode)body);
            SaveFileTests.List(parent: run, names: ["Camp", "People", "JobChanges"]).Add(item: (JsonNode)id);
            SaveFileTests.List(parent: run, names: ["Camp", "Works", "Borrowers"]).Add(item: (JsonNode)id);
            Add(run: run, list: ["Camp", "Works", "Trips"], json: $$"""
                    {"SurvivorId":"{{id}}","X":0,"WorkMilliseconds":0}
                    """);
        }

        run["Camp"].ShouldNotBeNull()["People"].ShouldNotBeNull()["NextRecruitOrdinal"] = 1_000_000;
    }

    private static void Add(JsonNode run, string[] list, string json)
    {
        SaveFileTests.List(parent: run, names: list).Add(item: JsonNode.Parse(json: json));
    }

    private T Timed<T>(string name, Func<T> work)
    {
        var watch = Stopwatch.StartNew();
        T result = work();
        _output.WriteLine(message: name + ": " + watch.ElapsedMilliseconds + " ms");
        watch.ElapsedMilliseconds.ShouldBeLessThan(expected: Limit, customMessage: name);
        return result;
    }
}
