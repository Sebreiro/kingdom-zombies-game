using System;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Reads what the panels must say before a click and the wire does not send: what each level of a camp building
/// gives, the recipes of the workshop and its queue limit (specification 17.9). The host decides with its own
/// definitions; these numbers only label. A wrong document fails closed with <see cref="Code"/> and the name of the
/// member. Members that the panels do not use are ignored.
/// </summary>
internal sealed class CampBuildingFacts
{
    internal const string Path = "content/config/buildings.json";
    internal const int MaximumBytes = 65_536;
    internal const string Code = "CAMP_BUILDING_FACTS";

    /// <summary>Gets every level of the three buildings in authored order.</summary>
    internal required ImmutableArray<CampBuildingLevel> Levels { get; init; }

    /// <summary>Gets the products of the workshop in authored order.</summary>
    internal required ImmutableArray<CampBuildingRecipe> Recipes { get; init; }
    internal required int QueueLimit { get; init; }

    /// <summary>Gets the item ids that the workshop can make, for the reader of the Works rows.</summary>
    internal required FrozenSet<string> Products { get; init; }

    internal static CampBuildingFacts Parse(ReadOnlyMemory<byte> document)
    {
        try
        {
            using var json = JsonDocument.Parse(utf8Json: document);
            return Read(root: json.RootElement);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException(message: Code + " document", innerException: error);
        }
    }

    /// <summary>
    /// Gets one level of a kind, or null when the kind has no such level. Kinds compare without case.
    /// </summary>
    internal CampBuildingLevel? Level(string kind, int tier)
    {
        return Levels.FirstOrDefault(predicate: level => level.Tier == tier && Same(left: level.Kind, right: kind));
    }

    /// <summary>Gets the highest tier of a kind, or 0 for a kind without levels.</summary>
    internal int Top(string kind)
    {
        return Levels.Where(predicate: level => Same(left: level.Kind, right: kind))
                .Select(selector: level => level.Tier).DefaultIfEmpty(defaultValue: 0).Max();
    }

    internal CampBuildingRecipe? Recipe(string product)
    {
        return Recipes.FirstOrDefault(predicate: recipe => StringComparer.Ordinal.Equals(x: recipe.Product,
                y: product));
    }

    private const int HighestTier = 3;
    private const int LevelRows = 64;
    private const int RecipeRows = 32;
    private const int MaximumCount = 10_000;
    private const int MaximumQueue = 100;

    private static CampBuildingFacts Read(JsonElement root)
    {
        ImmutableArray<CampBuildingLevel> levels = [.. Rows(parent: root, name: "tiers", most: LevelRows)
                .Select(selector: Tier)];
        Require(valid: levels.DistinctBy(keySelector: level => (level.Kind.ToUpperInvariant(), level.Tier)).Count()
                == levels.Length, member: "tiers");
        JsonElement workshop = Member(parent: root, name: "workshop");
        ImmutableArray<CampBuildingRecipe> recipes = [.. Rows(parent: workshop, name: "recipes", most: RecipeRows)
                .Select(selector: Recipe)];
        var products = recipes.Select(selector: recipe => recipe.Product).ToFrozenSet(
                comparer: StringComparer.Ordinal);
        Require(valid: products.Count == recipes.Length, member: "product");
        return new CampBuildingFacts
        {
            Levels = levels,
            Recipes = recipes,
            QueueLimit = Whole(parent: workshop, name: "queueLimit", least: 1, most: MaximumQueue),
            Products = products,
        };
    }

    private static CampBuildingLevel Tier(JsonElement row)
    {
        return new CampBuildingLevel
        {
            Kind = Text(parent: row, name: "kind"),
            Tier = Whole(parent: row, name: "tier", least: 1, most: HighestTier),
            Places = Optional(parent: row, name: "places"),
            Workers = Optional(parent: row, name: "workers"),
            WoodStore = Optional(parent: row, name: "woodStore"),
            ProductStore = Optional(parent: row, name: "productStore"),
        };
    }

    private static CampBuildingRecipe Recipe(JsonElement row)
    {
        return new CampBuildingRecipe
        {
            Product = Text(parent: row, name: "product"),
            Quantity = Whole(parent: row, name: "quantity", least: 1, most: MaximumCount),
            Wood = Whole(parent: row, name: "wood", least: 0, most: MaximumCount),
        };
    }

    private static bool Same(string left, string right)
    {
        return StringComparer.OrdinalIgnoreCase.Equals(x: left, y: right);
    }

    private static JsonElement Member(JsonElement parent, string name)
    {
        JsonElement value = default;
        Require(valid: parent.ValueKind is JsonValueKind.Object
                && parent.TryGetProperty(propertyName: name, value: out value), member: name);
        return value;
    }

    private static ImmutableArray<JsonElement> Rows(JsonElement parent, string name, int most)
    {
        JsonElement rows = Member(parent: parent, name: name);
        Require(valid: rows.ValueKind is JsonValueKind.Array && rows.GetArrayLength() <= most, member: name);
        return [.. rows.EnumerateArray()];
    }

    private static string Text(JsonElement parent, string name)
    {
        JsonElement value = Member(parent: parent, name: name);
        string? text = value.ValueKind is JsonValueKind.String ? value.GetString() : null;
        Require(valid: text is { Length: > 0 }, member: name);
        return text ?? "";
    }

    private static int Whole(JsonElement parent, string name, int least, int most)
    {
        JsonElement value = Member(parent: parent, name: name);
        int number = -1;
        Require(valid: value.ValueKind is JsonValueKind.Number && value.TryGetInt32(value: out number)
                && number >= least && number <= most, member: name);
        return number;
    }

    /// <summary>
    /// Reads a whole number that only some kinds of building have; null when the member is not there.
    /// </summary>
    private static int? Optional(JsonElement parent, string name)
    {
        return parent.ValueKind is JsonValueKind.Object && parent.TryGetProperty(propertyName: name, value: out _)
                ? Whole(parent: parent, name: name, least: 0, most: MaximumCount) : null;
    }

    private static void Require(bool valid, string member)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: Code + " " + member);
        }
    }
}
