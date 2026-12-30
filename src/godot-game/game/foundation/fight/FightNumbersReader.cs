using System;
using System.IO;
using System.Text.Json;
using KingdomZombies.Core;

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// Reads the numbers of the fight effects from <c>content/config/presentation.json</c>: its block <c>blood</c>, the
/// colour of the acid, and the greatest number of drops. A wrong document throws an InvalidDataException that starts
/// with PRESENTATION_BLOOD and names the wrong field.
/// </summary>
internal static class FightNumbersReader
{
    /// <summary>The path of the document inside the game.</summary>
    internal const string DocumentPath = "content/config/presentation.json";

    /// <summary>The most drops, spots, sparks or puffs that a table may keep at once.</summary>
    internal const int MostPieces = 1000;

    /// <summary>The document also holds the description of its own fields, which makes it large.</summary>
    internal static int MaximumBytes => ContentPack.DocumentLimit(path: DocumentPath);

    internal static FightNumbers Parse(ReadOnlyMemory<byte> bytes)
    {
        if (bytes.IsEmpty || bytes.Length > MaximumBytes)
        {
            throw Wrong(field: "size");
        }

        try
        {
            using var document = JsonDocument.Parse(utf8Json: bytes, options: new JsonDocumentOptions
            {
                AllowDuplicateProperties = false,
                MaxDepth = 64,
            });
            return Numbers(root: document.RootElement);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException(message: Code + " " + error.Message, innerException: error);
        }
    }

    private const string Code = "PRESENTATION_BLOOD";
    private const double LongestSeconds = 600;
    private const double FarthestUnits = 1000;
    private const double LargestPixels = 100;

    private static FightNumbers Numbers(JsonElement root)
    {
        JsonElement effects = Field(parent: root, name: "effects");
        if (Field(parent: effects, name: "dismemberment").ValueKind is not JsonValueKind.False)
        {
            throw Wrong(field: "effects.dismemberment");
        }

        JsonElement blood = Field(parent: root, name: "blood");
        double full = Number(parent: blood, name: "fullRangeUnits", lowest: 0, highest: FarthestUnits);
        JsonElement dust = Field(parent: blood, name: "dust");
        JsonElement sparks = Field(parent: blood, name: "sparks");
        return new FightNumbers
        {
            FullRange = full,
            Range = Number(parent: blood, name: "rangeUnits", lowest: full + 0.001, highest: FarthestUnits),
            Person = Colour(parent: blood, name: "personColor"),
            Zombie = Colour(parent: blood, name: "zombieColor"),
            Acid = Colour(parent: effects, name: "spitColor", parts: 4),
            Drops = Drops(row: Field(parent: blood, name: "drops"), limit: Whole(parent: effects,
                    name: "bloodParticles", lowest: 1, highest: MostPieces)),
            Spots = Spots(row: Field(parent: blood, name: "ground")),
            Mist = Puffs(row: Field(parent: blood, name: "mist"), coloured: false),
            Sparks = Sparks(row: sparks),
            Dust = Puffs(row: dust, coloured: true),
            Fibers = Sparks(row: Field(parent: blood, name: "fibers")),
            DustLimit = Limit(row: dust),
            SparkLimit = Limit(row: sparks),
            Stains = Stains(row: Field(parent: blood, name: "stains")),
            HitPause = Time(parent: blood, name: "hitPauseSeconds"),
            Kick = Kick(row: Field(parent: blood, name: "cameraKick")),
        };
    }

    private static DropNumbers Drops(JsonElement row, int limit)
    {
        double slowest = Number(parent: row, name: "slowestUnitsPerSecond", lowest: 0, highest: FarthestUnits);
        double small = Number(parent: row, name: "smallPixels", lowest: 0.05, highest: LargestPixels);
        JsonElement shares = Field(parent: row, name: "armorShares");
        return new DropNumbers
        {
            Limit = limit,
            Base = Number(parent: row, name: "base", lowest: 0, highest: MostPieces),
            PerDamage = Number(parent: row, name: "perDamage", lowest: 0, highest: MostPieces),
            ImpactMaximum = Whole(parent: row, name: "impactMaximum", lowest: 1, highest: limit),
            KillFactor = Number(parent: row, name: "killFactor", lowest: 1, highest: 100),
            Slowest = slowest,
            Fastest = Number(parent: row, name: "fastestUnitsPerSecond", lowest: slowest, highest: FarthestUnits),
            Gravity = Number(parent: row, name: "gravityUnitsPerSecondSquared", lowest: 0.1, highest: FarthestUnits),
            Small = small,
            Large = Number(parent: row, name: "largePixels", lowest: small, highest: LargestPixels),
            LargeShare = Share(parent: row, name: "largeShare"),
            ClothShare = Share(parent: shares, name: "cloth"),
            ImprovisedShare = Share(parent: shares, name: "improvised"),
            PlateShare = Share(parent: shares, name: "plate"),
            HelmetShare = Share(parent: shares, name: "helmet"),
        };
    }

    private static SpotNumbers Spots(JsonElement row)
    {
        double length = Time(parent: row, name: "seconds");
        double fade = Time(parent: row, name: "fadeSeconds");
        return new SpotNumbers
        {
            Limit = Limit(row: row),
            Length = length,
            Fade = fade <= length ? fade : throw Wrong(field: "fadeSeconds"),
            Opacity = Share(parent: row, name: "opacity"),
        };
    }

    private static PuffNumbers Puffs(JsonElement row, bool coloured)
    {
        return new PuffNumbers
        {
            Amount = Whole(parent: row, name: "amount", lowest: 0, highest: MostPieces),
            Length = Time(parent: row, name: "seconds"),
            Radius = Number(parent: row, name: "pixels", lowest: 0.05, highest: LargestPixels),
            Opacity = Share(parent: row, name: "opacity"),
            Colour = coloured ? Colour(parent: row, name: "color") : null,
        };
    }

    private static SparkNumbers Sparks(JsonElement row)
    {
        return new SparkNumbers
        {
            Amount = Whole(parent: row, name: "amount", lowest: 0, highest: MostPieces),
            Length = Time(parent: row, name: "seconds"),
            Fastest = Number(parent: row, name: "fastestUnitsPerSecond", lowest: 0.001, highest: FarthestUnits),
            Colour = Colour(parent: row, name: "color"),
        };
    }

    private static StainNumbers Stains(JsonElement row)
    {
        return new StainNumbers
        {
            BodyPerDamage = Number(parent: row, name: "bodyPerDamage", lowest: 0, highest: 1),
            WeaponPerDamage = Number(parent: row, name: "weaponPerDamage", lowest: 0, highest: 1),
            Length = Time(parent: row, name: "seconds"),
            Opacity = Share(parent: row, name: "opacity"),
        };
    }

    private static KickNumbers Kick(JsonElement row)
    {
        double full = Number(parent: row, name: "fullRangeUnits", lowest: 0, highest: FarthestUnits);
        return new KickNumbers
        {
            Pixels = Number(parent: row, name: "pixels", lowest: 0, highest: LargestPixels),
            Length = Time(parent: row, name: "seconds"),
            FullRange = full,
            Range = Number(parent: row, name: "rangeUnits", lowest: full + 0.001, highest: FarthestUnits),
        };
    }

    private static int Limit(JsonElement row)
    {
        return Whole(parent: row, name: "limit", lowest: 1, highest: MostPieces);
    }

    private static double Share(JsonElement parent, string name)
    {
        return Number(parent: parent, name: name, lowest: 0, highest: 1);
    }

    /// <summary>Reads seconds and gives milliseconds.</summary>
    private static double Time(JsonElement parent, string name)
    {
        return Number(parent: parent, name: name, lowest: 0.001, highest: LongestSeconds) * 1000;
    }

    private static FightColour Colour(JsonElement parent, string name, int parts = 3)
    {
        JsonElement row = Field(parent: parent, name: name);
        if (row.ValueKind is not JsonValueKind.Array || row.GetArrayLength() != parts)
        {
            throw Wrong(field: name);
        }

        return new FightColour
        {
            Red = Value(value: row[index: 0], name: name, lowest: 0, highest: 1),
            Green = Value(value: row[index: 1], name: name, lowest: 0, highest: 1),
            Blue = Value(value: row[index: 2], name: name, lowest: 0, highest: 1),
        };
    }

    private static int Whole(JsonElement parent, string name, int lowest, int highest)
    {
        double value = Number(parent: parent, name: name, lowest: lowest, highest: highest);
        return double.IsInteger(value: value) ? (int)value : throw Wrong(field: name);
    }

    private static double Number(JsonElement parent, string name, double lowest, double highest)
    {
        return Value(value: Field(parent: parent, name: name), name: name, lowest: lowest, highest: highest);
    }

    private static double Value(JsonElement value, string name, double lowest, double highest)
    {
        return value.ValueKind is JsonValueKind.Number && value.TryGetDouble(value: out double number)
                && number >= lowest && number <= highest ? number : throw Wrong(field: name);
    }

    private static JsonElement Field(JsonElement parent, string name)
    {
        return parent.ValueKind is JsonValueKind.Object && parent.TryGetProperty(propertyName: name,
                value: out JsonElement value) ? value : throw Wrong(field: name);
    }

    private static InvalidDataException Wrong(string field)
    {
        return new InvalidDataException(message: Code + " " + field);
    }
}
