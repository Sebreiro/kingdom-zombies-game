using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Foundation.Camp;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks what a guest does with a row of the public collection Works that no host sends: the check of the wire and the
/// reader of the client refuse each malformed member by its name, take every legal value, and leave out a row that does
/// not fit its building. The rows of a real host are in <see cref="CampWorksStateTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampWorksWireTests
{
    /// <summary>
    /// A row without one of the fifteen members is refused, and so is a row with one more. The client names the
    /// member that it misses.
    /// </summary>
    [Fact]
    public void Row_MissingMember_IsRefused()
    {
        CampWorksProtocol.Fields.Length.ShouldBe(expected: 15);
        foreach (string member in CampWorksProtocol.Fields)
        {
            JsonObject row = Row();
            row.Remove(propertyName: member).ShouldBeTrue();
            Checked(row: row).ShouldBe(expected: "WIRE_SHAPE", customMessage: member);
            Refused(row: row).ShouldBe(expected: "CAMP_WORKS_ROW " + member);
        }

        JsonObject more = Row();
        more["Extra"] = 1;
        Checked(row: more).ShouldBe(expected: "WIRE_SHAPE");
        Checked(row: null).ShouldBe(expected: "WIRE_OBJECT");
        Refused(row: null).ShouldBe(expected: "CAMP_WORKS_ROW Id");
    }

    /// <summary>
    /// A count must be null or a whole number from 0 to 100,000,000. Both checks refuse every other value of each of
    /// the eight counts.
    /// </summary>
    [Theory]
    [InlineData("\"1\"", "WIRE_CAMP_NUMBER")]
    [InlineData("true", "WIRE_CAMP_NUMBER")]
    [InlineData("[]", "WIRE_CAMP_NUMBER")]
    [InlineData("1.5", "WIRE_CAMP_NUMBER")]
    [InlineData("99999999999999999999", "WIRE_CAMP_NUMBER")]
    [InlineData("-1", "WIRE_CAMP_WORKS")]
    [InlineData("100000001", "WIRE_CAMP_WORKS")]
    [InlineData("4294967296", "WIRE_CAMP_WORKS")]
    public void Count_Malformed_IsRefused(string value, string code)
    {
        foreach (string member in _counts)
        {
            Both(member: member, value: value, code: code, detail: member);
        }
    }

    /// <summary>Every other member refuses a wrong type and a value out of its range by its own name.</summary>
    [Theory]
    [InlineData("Id", "null", "WIRE_CAMP_TEXT")]
    [InlineData("Id", "\"\"", "WIRE_CAMP_TEXT")]
    [InlineData("Id", "7", "WIRE_CAMP_TEXT")]
    [InlineData("Alarm", "0", "WIRE_CAMP_WORKS")]
    [InlineData("Alarm", "\"true\"", "WIRE_CAMP_WORKS")]
    [InlineData("Working", "1", "WIRE_CAMP_WORKS")]
    [InlineData("Working", "[]", "WIRE_CAMP_WORKS")]
    [InlineData("Progress", "\"5\"", "WIRE_CAMP_NUMBER")]
    [InlineData("Progress", "0.5", "WIRE_CAMP_NUMBER")]
    [InlineData("Progress", "-1", "WIRE_CAMP_WORKS")]
    [InlineData("Progress", "101", "WIRE_CAMP_WORKS")]
    [InlineData("Waiting", "\"room\"", "WIRE_CAMP_WORKS")]
    [InlineData("Waiting", "\"Night\"", "WIRE_CAMP_WORKS")]
    [InlineData("Waiting", "\"\"", "WIRE_CAMP_WORKS")]
    [InlineData("Waiting", "1", "WIRE_CAMP_WORKS")]
    [InlineData("Waiting", "false", "WIRE_CAMP_WORKS")]
    [InlineData("Queue", "{}", "WIRE_CAMP_WORKS")]
    [InlineData("Queue", "\"IT-26\"", "WIRE_CAMP_WORKS")]
    [InlineData("Queue", "[null]", "WIRE_CAMP_TEXT")]
    [InlineData("Queue", "[\"\"]", "WIRE_CAMP_TEXT")]
    [InlineData("Queue", "[\"IT-26\",7]", "WIRE_CAMP_TEXT")]
    [InlineData("Products", "{}", "WIRE_CAMP_WORKS")]
    [InlineData("Products", "0", "WIRE_CAMP_WORKS")]
    public void Member_Malformed_IsRefused(string member, string value, string code)
    {
        Both(member: member, value: value, code: code, detail: member);
    }

    /// <summary>
    /// A finished product has exactly an item id and a quantity from 1, and each item is there once. The sign @ stands
    /// for the id of the axe.
    /// </summary>
    [Theory]
    [InlineData("[null]", "WIRE_OBJECT", "DefinitionId")]
    [InlineData("[\"IT-26\"]", "WIRE_OBJECT", "DefinitionId")]
    [InlineData("[{\"Quantity\":1}]", "WIRE_SHAPE", "DefinitionId")]
    [InlineData("[{\"DefinitionId\":\"IT-26\"}]", "WIRE_SHAPE", "Quantity")]
    [InlineData("[{\"DefinitionId\":\"\",\"Quantity\":1}]", "WIRE_CAMP_TEXT", "DefinitionId")]
    [InlineData("[{\"DefinitionId\":26,\"Quantity\":1}]", "WIRE_CAMP_TEXT", "DefinitionId")]
    [InlineData("[{\"DefinitionId\":\"IT-26\",\"Quantity\":null}]", "WIRE_CAMP_NUMBER", "Quantity")]
    [InlineData("[{\"DefinitionId\":\"IT-26\",\"Quantity\":1.5}]", "WIRE_CAMP_NUMBER", "Quantity")]
    [InlineData("[{\"DefinitionId\":\"IT-26\",\"Quantity\":0}]", "WIRE_CAMP_WORKS", "Quantity")]
    [InlineData("[{\"DefinitionId\":\"IT-26\",\"Quantity\":100000001}]", "WIRE_CAMP_WORKS", "Quantity")]
    [InlineData("[{@,\"Quantity\":1},{@,\"Quantity\":2}]", "WIRE_CAMP_WORKS", "Products")]
    public void Product_Malformed_IsRefused(string value, string code, string detail)
    {
        Both(member: "Products", value: value.Replace(oldValue: "@", newValue: "\"DefinitionId\":\"IT-26\"",
                comparisonType: StringComparison.Ordinal), code: code, detail: detail);
    }

    /// <summary>
    /// The wire has two limits that protect the guest before its client reads the row: a text of 128 characters and a
    /// list of 32 entries. One more is refused, and the limit itself is legal.
    /// </summary>
    [Fact]
    public void Limits_OneMore_IsRefused()
    {
        Checked(row: Row(member: "Id", value: Text(length: 128))).ShouldBeNull();
        Checked(row: Row(member: "Id", value: Text(length: 129))).ShouldBe(expected: "WIRE_CAMP_TEXT");
        Checked(row: Row(member: "Queue", value: "[" + Text(length: 129) + "]")).ShouldBe(expected: "WIRE_CAMP_TEXT");
        Checked(row: Row(member: "Queue", value: List(count: 32, entry: _ => "\"IT-26\""))).ShouldBeNull();
        Checked(row: Row(member: "Queue", value: List(count: 33, entry: _ => "\"IT-26\"")))
                .ShouldBe(expected: "WIRE_CAMP_WORKS");
        Checked(row: Row(member: "Products", value: List(count: 32, entry: Product))).ShouldBeNull();
        Checked(row: Row(member: "Products", value: List(count: 33, entry: Product)))
                .ShouldBe(expected: "WIRE_CAMP_WORKS");
    }

    /// <summary>
    /// No legal value is refused: the lowest and the highest number, a product twice in the queue, and numbers above
    /// their limits, because more people may be inside than the building has places.
    /// </summary>
    [Fact]
    public void Row_LegalExtremes_AreTaken()
    {
        JsonObject main = Row(id: "main");
        (main["Inside"], main["Places"], main["Alarm"]) = (40, 6, true);
        CampWorksRow read = Read(world: One(kind: "Main", row: main)).ShouldHaveSingleItem();
        Checked(row: main).ShouldBeNull();
        (read.Inside, read.Places, read.Alarm).ShouldBe(expected: (40, 6, true));
        JsonObject bench = Row();
        (bench["Workers"], bench["WorkerLimit"], bench["Working"]) = (3, 0, false);
        (bench["Wood"], bench["WoodLimit"], bench["StashWood"]) = (100_000_000, 0, 100_000_000);
        bench["QueueMoves"] = CampWorksState.QueueMovesEnd - 1;
        bench["Queue"] = JsonNode.Parse(json: """["IT-26","IT-26"]""");
        bench["Products"] = JsonNode.Parse(json: """[{"DefinitionId":"IT-02","Quantity":100000000}]""");
        foreach (string waiting in (string[])["Room", "Danger", "Route"])
        {
            foreach (int progress in (int[])[0, 100])
            {
                (bench["Progress"], bench["Waiting"]) = (progress, waiting);
                Checked(row: bench).ShouldBeNull(customMessage: waiting);
                read = Read(world: One(kind: "Workshop", row: bench)).ShouldHaveSingleItem();
                (read.Progress, read.Waiting).ShouldBe(expected: (progress, waiting));
            }
        }

        (read.Workers, read.WorkerLimit, read.Wood, read.WoodLimit, read.StashWood).ShouldBe(
                expected: (3, 0, 100_000_000, 0, 100_000_000));
        read.QueueMoves.ShouldBe(expected: CampWorksState.QueueMovesEnd - 1);
        read.Queue.ShouldBe(expected: ["IT-26", "IT-26"]);
        read.Products.ShouldBe(expected: [("IT-02", 100_000_000)]);
    }

    /// <summary>
    /// The client leaves out a row that sets a member which its building does not have, and a row of a wall, a tower
    /// or a clearing. The check of the wire knows no kinds and takes them.
    /// </summary>
    [Fact]
    public void Row_ForeignMember_IsLeftOut()
    {
        foreach ((string kind, string members) in new[]
        {
            ("Main", "Inside Places Alarm"), ("Barracks", "Inside Places"),
            ("Sawmill", "Inside Workers WorkerLimit Working Wood WoodLimit Waiting"),
            ("Workshop", "Workers WorkerLimit Working Wood WoodLimit Queue QueueMoves Products Progress StashWood"
                    + " Waiting"),
            ("Wall", ""), ("Tower", ""), ("Clearing", ""),
        })
        {
            Read(world: One(kind: kind, row: Row())).Length.ShouldBe(expected: members.Length > 0 ? 1 : 0,
                    customMessage: kind);
            foreach (string member in CampWorksProtocol.Fields.Where(predicate: name => name is not "Id"))
            {
                JsonObject row = Row(member: member, value: member switch
                {
                    "Alarm" or "Working" => "false",
                    "Queue" or "Products" => "[]",
                    "Waiting" => "\"Room\"",
                    _ => "0",
                });
                Checked(row: row).ShouldBeNull(customMessage: member);
                Read(world: One(kind: kind, row: row)).Length.ShouldBe(expected: members.Split(separator: ' ')
                        .Contains(value: member, comparer: StringComparer.Ordinal) ? 1 : 0,
                        customMessage: kind + " " + member);
            }
        }
    }

    /// <summary>
    /// A row without a building and a row with an item that the client does not know are left out, and the other rows
    /// stay in their order. A caller that shows no items gets all rows with empty lists.
    /// </summary>
    [Fact]
    public void Row_UnknownBuildingOrItem_IsLeftOut()
    {
        JsonObject queue = Row(member: "Queue", value: """["IT-26","IT-99"]""", id: "b");
        JsonObject products = Row(member: "Products", value: """[{"DefinitionId":"IT-99","Quantity":1}]""", id: "c");
        JsonElement world = World(kind: "Workshop", rows: [Row(id: "d"), queue, products, Row(id: "a")]);
        Read(world: world).Select(selector: row => row.Id).ShouldBe(expected: ["d", "a"]);
        ImmutableArray<CampWorksRow> all = CampWorksReader.Read(world: world, items: null);
        all.Select(selector: row => row.Id).ShouldBe(expected: ["d", "b", "c", "a"]);
        all.ShouldAllBe(elementPredicate: row => row.Queue.IsEmpty && row.Products.IsEmpty);
        Read(world: World(kind: "Workshop", sites: ["b"], rows: [queue, Row(id: "a")])).ShouldBeEmpty();
        Read(world: World(kind: "Workshop", sites: ["a"], rows: [queue, Row(id: "a")]))
                .ShouldHaveSingleItem().Id.ShouldBe(expected: "a");
    }

    /// <summary>
    /// A world without the collection has no rows. A collection that is no list, and an id that is there twice, fail
    /// the whole reading, because nobody can tell which row is right.
    /// </summary>
    [Fact]
    public void World_Malformed_IsRefused()
    {
        Read(world: JsonSerializer.SerializeToElement(value: new { Sites = Array.Empty<string>() })).ShouldBeEmpty();
        Refused(world: JsonSerializer.SerializeToElement(value: new { Works = 1 }))
                .ShouldBe(expected: "CAMP_WORKS_ROW Works");
        Refused(world: JsonSerializer.SerializeToElement(value: new { Works = new[] { Row() }, Sites = "x" }))
                .ShouldBe(expected: "CAMP_WORKS_ROW Sites");
        Refused(world: World(kind: "Workshop", rows: [Row(id: "a"), Row(id: "a")]))
                .ShouldBe(expected: "CAMP_WORKS_ROW a");
        Refused(world: World(kind: "Workshop", sites: ["a", "a"], rows: [Row(id: "a")]))
                .ShouldBe(expected: "CAMP_WORKS_ROW a");
    }

    private const string Site = "right.workshop.1";

    private static readonly ImmutableArray<string> _counts =
            ["Inside", "Places", "Workers", "WorkerLimit", "Wood", "WoodLimit", "QueueMoves", "StashWood"];

    private static readonly ImmutableHashSet<string> _items = ImmutableHashSet.Create(
            equalityComparer: StringComparer.Ordinal, items: ["IT-02", "IT-26"]);

    /// <summary>Makes a row with all fifteen members, each null but the id, and one of them with this JSON.</summary>
    private static JsonObject Row(string? member = null, string value = "null", string id = Site)
    {
        var row = new JsonObject();
        foreach (string name in CampWorksProtocol.Fields)
        {
            row[name] = null;
        }

        row["Id"] = id;
        if (member is not null)
        {
            row[member] = JsonNode.Parse(json: value);
        }

        return row;
    }

    /// <summary>Makes a world with these rows; each has a site of the kind when no other sites are given.</summary>
    private static JsonElement World(string kind, JsonObject?[] rows, IEnumerable<string>? sites = null)
    {
        IEnumerable<string> ids = sites ?? rows.Select(selector: row => row?["Id"]).OfType<JsonValue>()
                .Select(selector: id => id.TryGetValue(value: out string? text) ? text : Site)
                .Distinct(comparer: StringComparer.Ordinal);
        return JsonSerializer.SerializeToElement(value: new
        {
            Works = rows,
            Sites = ids.Where(predicate: id => id.Length > 0).Select(selector: id => new { Id = id, Kind = kind }),
        });
    }

    private static JsonElement One(string kind, JsonObject row)
    {
        return World(kind: kind, rows: [row]);
    }

    private static ImmutableArray<CampWorksRow> Read(JsonElement world)
    {
        return CampWorksReader.Read(world: world, items: _items);
    }

    /// <summary>Expects that the wire refuses the member with the code and the client with the detail.</summary>
    private static void Both(string member, string value, string code, string detail)
    {
        JsonObject row = Row(member: member, value: value);
        Checked(row: row).ShouldBe(expected: code, customMessage: member + " " + value);
        Refused(row: row).ShouldBe(expected: "CAMP_WORKS_ROW " + detail, customMessage: member + " " + value);
    }

    /// <summary>Gives the code of the wire check, or null for a row that it takes.</summary>
    private static string? Checked(JsonObject? row)
    {
        JsonElement element = JsonSerializer.SerializeToElement(value: row);
        return Record.Exception(testCode: () => FoundationCampProtocol.ValidateRow(collection: "Works",
                row: element)) switch
        {
            null => null,
            InvalidDataException refused => refused.Message,
            { } other => other.ToString(),
        };
    }

    private static string Refused(JsonObject? row)
    {
        return Refused(world: World(kind: "Workshop", rows: [row]));
    }

    private static string Refused(JsonElement world)
    {
        return Should.Throw<InvalidDataException>(actual: () => Read(world: world)).Message;
    }

    private static string Text(int length)
    {
        return "\"" + new string(c: 'x', count: length) + "\"";
    }

    private static string List(int count, Func<int, string> entry)
    {
        return "[" + string.Join(separator: ",", values: Enumerable.Range(start: 0, count: count)
                .Select(selector: entry)) + "]";
    }

    private static string Product(int index)
    {
        return "{\"DefinitionId\":\"product-" + index.ToString(provider: System.Globalization.CultureInfo
                .InvariantCulture) + "\",\"Quantity\":1}";
    }
}
