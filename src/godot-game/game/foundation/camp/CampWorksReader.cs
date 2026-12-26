using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Reads the public collection Works for the client: the pictures, the sounds and the panels. It joins each row to
/// its Sites row by id. A missing member, a wrong type and a number out of its range fail closed with
/// <see cref="RowCode"/> and the name of the member, so a caller hides its view instead of showing a wrong number.
/// <para>
/// A row that is well formed but does not fit is left out (threat T-m4l-05): a row without a Sites row, a row that
/// sets a member its kind of building does not have, and a row that names an item the caller does not know. No
/// number is compared with another one: Inside may be above Places and Workers above WorkerLimit.
/// </para>
/// </summary>
internal static class CampWorksReader
{
    internal const string RowCode = "CAMP_WORKS_ROW";

    /// <summary>
    /// Reads the Works rows of a public world in the order of the wire. A world without the collection gives none.
    /// </summary>
    /// <param name="world">The public world.</param>
    /// <param name="items">
    /// The item ids the caller can show, or null for a caller that shows no item: it gets every row with an empty
    /// Queue and empty Products.
    /// </param>
    internal static ImmutableArray<CampWorksRow> Read(JsonElement world, IReadOnlySet<string>? items)
    {
        ImmutableArray<JsonElement> works = Rows(world: world, name: "Works");
        if (works.IsEmpty)
        {
            return [];
        }

        Dictionary<string, string> kinds = Kinds(world: world);
        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        ImmutableArray<CampWorksRow>.Builder rows = ImmutableArray.CreateBuilder<CampWorksRow>();
        foreach (JsonElement work in works)
        {
            string id = Text(value: Field(row: work, name: "Id"), name: "Id");
            Require(valid: seen.Add(item: id), detail: id);
            CampWorksRow row = Row(work: work, id: id, kind: kinds.GetValueOrDefault(key: id, defaultValue: ""));
            if (!Fits(work: work, kind: row.Kind) || items is not null && !Known(row: row, items: items))
            {
                continue;
            }

            rows.Add(item: items is null ? row with { Queue = [], Products = [] } : row);
        }

        return rows.ToImmutable();
    }

    /// <summary>
    /// The members beside Id that a row of each kind may set. A kind that is not here has no Works row.
    /// </summary>
    private static readonly FrozenDictionary<string, ImmutableArray<string>> _members =
            new Dictionary<string, ImmutableArray<string>>(comparer: StringComparer.Ordinal)
            {
                ["Main"] = ["Inside", "Places", "Alarm"],
                ["Barracks"] = ["Inside", "Places"],
                ["Sawmill"] = ["Inside", "Workers", "WorkerLimit", "Working", "Wood", "WoodLimit", "Waiting"],
                ["Workshop"] = ["Workers", "WorkerLimit", "Working", "Wood", "WoodLimit", "Queue", "QueueMoves",
                    "Products", "Progress", "StashWood", "Waiting"],
            }.ToFrozenDictionary(comparer: StringComparer.Ordinal);

    /// <summary>Reads the kind of every Sites row by its id; an id that is there twice fails.</summary>
    private static Dictionary<string, string> Kinds(JsonElement world)
    {
        var kinds = new Dictionary<string, string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement site in Rows(world: world, name: "Sites"))
        {
            string id = Text(value: Field(row: site, name: "Id"), name: "Id");
            Require(valid: kinds.TryAdd(key: id, value: Text(value: Field(row: site, name: "Kind"), name: "Kind")),
                    detail: id);
        }

        return kinds;
    }

    /// <summary>
    /// Reads all fifteen members, whatever the kind is, so a malformed row never hides as an unfit one.
    /// </summary>
    private static CampWorksRow Row(JsonElement work, string id, string kind)
    {
        return new CampWorksRow
        {
            Id = id,
            Kind = kind,
            Inside = Count(row: work, name: "Inside"),
            Places = Count(row: work, name: "Places"),
            Alarm = Flag(row: work, name: "Alarm"),
            Workers = Count(row: work, name: "Workers"),
            WorkerLimit = Count(row: work, name: "WorkerLimit"),
            Working = Flag(row: work, name: "Working"),
            Wood = Count(row: work, name: "Wood"),
            WoodLimit = Count(row: work, name: "WoodLimit"),
            Queue = [.. List(row: work, name: "Queue").Select(selector: item => Text(value: item, name: "Queue"))],
            QueueMoves = Count(row: work, name: "QueueMoves"),
            Products = Products(row: work),
            Progress = Count(row: work, name: "Progress", maximum: 100),
            StashWood = Count(row: work, name: "StashWood"),
            Waiting = Word(row: work, name: "Waiting"),
        };
    }

    /// <summary>Reads the finished products: each item once, with a quantity from 1.</summary>
    private static ImmutableArray<(string DefinitionId, int Quantity)> Products(JsonElement row)
    {
        ImmutableArray<(string DefinitionId, int Quantity)> products = [.. List(row: row, name: "Products")
                .Select(selector: item => (Text(value: Field(row: item, name: "DefinitionId"), name: "DefinitionId"),
                        Count(row: item, name: "Quantity") ?? 0))];
        Require(valid: products.All(predicate: product => product.Quantity > 0), detail: "Quantity");
        Require(valid: products.DistinctBy(keySelector: product => product.DefinitionId,
                comparer: StringComparer.Ordinal).Count() == products.Length, detail: "Products");
        return products;
    }

    /// <summary>Is true when the row sets no member that its kind of building does not have.</summary>
    private static bool Fits(JsonElement work, string kind)
    {
        return _members.TryGetValue(key: kind, value: out ImmutableArray<string> members)
                && CampWorksProtocol.Fields.All(predicate: name => name is "Id" || members.Contains(item: name,
                        equalityComparer: StringComparer.Ordinal)
                        || work.GetProperty(propertyName: name).ValueKind is JsonValueKind.Null);
    }

    private static bool Known(CampWorksRow row, IReadOnlySet<string> items)
    {
        return row.Queue.Concat(second: row.Products.Select(selector: product => product.DefinitionId))
                .All(predicate: items.Contains);
    }

    private static ImmutableArray<JsonElement> Rows(JsonElement world, string name)
    {
        if (world.ValueKind is not JsonValueKind.Object
                || !world.TryGetProperty(propertyName: name, value: out JsonElement rows))
        {
            return [];
        }

        Require(valid: rows.ValueKind is JsonValueKind.Array, detail: name);
        return [.. rows.EnumerateArray()];
    }

    private static JsonElement Field(JsonElement row, string name)
    {
        JsonElement value = default;
        Require(valid: row.ValueKind is JsonValueKind.Object
                && row.TryGetProperty(propertyName: name, value: out value), detail: name);
        return value;
    }

    private static string Text(JsonElement value, string name)
    {
        string? text = value.ValueKind is JsonValueKind.String ? value.GetString() : null;
        Require(valid: text is { Length: > 0 }, detail: name);
        return text ?? "";
    }

    /// <summary>Reads null or a list; null gives an empty one.</summary>
    private static ImmutableArray<JsonElement> List(JsonElement row, string name)
    {
        JsonElement value = Field(row: row, name: name);
        Require(valid: value.ValueKind is JsonValueKind.Null or JsonValueKind.Array, detail: name);
        return value.ValueKind is JsonValueKind.Array ? [.. value.EnumerateArray()] : [];
    }

    /// <summary>
    /// Reads null or a whole number from 0 to the maximum: the highest count of the wire when none is given.
    /// </summary>
    private static int? Count(JsonElement row, string name, int maximum = CampWorksProtocol.MaximumCount)
    {
        JsonElement value = Field(row: row, name: name);
        if (value.ValueKind is JsonValueKind.Null)
        {
            return null;
        }

        int number = -1;
        Require(valid: value.ValueKind is JsonValueKind.Number && value.TryGetInt32(value: out number)
                && number >= 0 && number <= maximum, detail: name);
        return number;
    }

    /// <summary>Reads null or a word for what stops the master.</summary>
    private static string? Word(JsonElement row, string name)
    {
        JsonElement value = Field(row: row, name: name);
        string? word = value.ValueKind is JsonValueKind.String ? value.GetString() : null;
        Require(valid: value.ValueKind is JsonValueKind.Null || CampWorksProtocol.Waitings.Contains(item: word ?? "",
                equalityComparer: StringComparer.Ordinal), detail: name);
        return word;
    }

    /// <summary>Reads null, true or false.</summary>
    private static bool? Flag(JsonElement row, string name)
    {
        JsonElement value = Field(row: row, name: name);
        Require(valid: value.ValueKind is JsonValueKind.Null or JsonValueKind.True or JsonValueKind.False,
                detail: name);
        return value.ValueKind is JsonValueKind.Null ? null : value.GetBoolean();
    }

    private static void Require(bool valid, string detail)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: RowCode + " " + detail);
        }
    }
}
