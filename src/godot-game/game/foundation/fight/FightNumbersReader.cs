using System;
using System.Text.Json;
using KingdomZombies.Foundation.Hud;

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// Reads the numbers of the fight effects: the block <c>blood</c> of <c>presentation.json</c>. They belong to this
/// computer and never change a run. A missing or wrong value throws with the file and the field.
/// </summary>
internal static class FightNumbersReader
{
    /// <summary>The path of the document inside the game.</summary>
    internal const string DocumentPath = PresentationSettings.Path;

    /// <summary>The most drops, spots, sparks or puffs that a table may keep at once.</summary>
    internal const int MostPieces = 1000;

    internal static FightNumbers Read(ReadOnlySpan<byte> presentation)
    {
        var fields = new ClientFields(code: PresentationSettings.Code, path: DocumentPath);
        return fields.Read(bytes: presentation, id: "DT-17", read: root => Numbers(blood: new FightFields(
                fields: fields, row: fields.Member(parent: root, name: Block, field: Block,
                        kind: JsonValueKind.Object), place: Block)));
    }

    private const string Block = "blood";
    private const double FarthestUnits = 1000;
    private const double LargestPixels = 100;

    /// <summary>The least way from the full range to the end of it.</summary>
    private const double LeastGap = 0.001;

    private static FightNumbers Numbers(FightFields blood)
    {
        FightFields dust = blood.Part(name: "dust");
        FightFields sparks = blood.Part(name: "sparks");
        (double full, double range) = Ranges(row: blood);
        return new FightNumbers
        {
            FullRange = full,
            Range = range,
            Person = blood.Colour(name: "personColor"),
            Zombie = blood.Colour(name: "zombieColor"),
            Acid = blood.Colour(name: "acidColor"),
            Drops = Drops(row: blood.Part(name: "drops")),
            Spots = Spots(row: blood.Part(name: "ground")),
            Mist = Puffs(row: blood.Part(name: "mist"), coloured: false),
            Sparks = Sparks(row: sparks),
            Dust = Puffs(row: dust, coloured: true),
            Fibers = Sparks(row: blood.Part(name: "fibers")),
            DustLimit = Limit(row: dust),
            SparkLimit = Limit(row: sparks),
            Stains = Stains(row: blood.Part(name: "stains")),
            HitPause = blood.Time(name: "hitPauseSeconds"),
            Kick = Kick(row: blood.Part(name: "cameraKick")),
        };
    }

    /// <summary>Reads up to where something shows in full, and from where on it shows nothing.</summary>
    private static (double full, double range) Ranges(FightFields row)
    {
        double full = row.Number(name: "fullRangeUnits", lowest: 0, highest: FarthestUnits);
        double range = row.Number(name: "rangeUnits", lowest: 0.001, highest: FarthestUnits);
        return range >= full + LeastGap ? (full, range) : throw row.Refuse(name: "rangeUnits",
                reason: "must be at least 0.001 above fullRangeUnits");
    }

    private static DropNumbers Drops(FightFields row)
    {
        int limit = Limit(row: row);
        double slowest = row.Number(name: "slowestUnitsPerSecond", lowest: 0, highest: FarthestUnits);
        double small = row.Number(name: "smallPixels", lowest: 0.05, highest: LargestPixels);
        FightFields shares = row.Part(name: "armorShares");
        return new DropNumbers
        {
            Limit = limit,
            Base = row.Number(name: "base", lowest: 0, highest: MostPieces),
            PerDamage = row.Number(name: "perDamage", lowest: 0, highest: MostPieces),
            ImpactMaximum = (int)Ordered(row: row, name: "impactMaximum", value: row.Whole(name: "impactMaximum",
                    lowest: 1, highest: MostPieces), highest: limit, other: "limit"),
            KillFactor = row.Number(name: "killFactor", lowest: 1, highest: 100),
            Slowest = slowest,
            Fastest = Above(row: row, name: "fastestUnitsPerSecond", value: row.Number(
                    name: "fastestUnitsPerSecond", lowest: 0, highest: FarthestUnits), lowest: slowest,
                    other: "slowestUnitsPerSecond"),
            Gravity = row.Number(name: "gravityUnitsPerSecondSquared", lowest: 0.1, highest: FarthestUnits),
            Small = small,
            Large = Above(row: row, name: "largePixels", value: row.Number(name: "largePixels", lowest: 0.05,
                    highest: LargestPixels), lowest: small, other: "smallPixels"),
            LargeShare = row.Share(name: "largeShare"),
            ClothShare = shares.Share(name: "cloth"),
            ImprovisedShare = shares.Share(name: "improvised"),
            PlateShare = shares.Share(name: "plate"),
            HelmetShare = shares.Share(name: "helmet"),
        };
    }

    private static SpotNumbers Spots(FightFields row)
    {
        double length = row.Time(name: "seconds");
        return new SpotNumbers
        {
            Limit = Limit(row: row),
            Length = length,
            Fade = Ordered(row: row, name: "fadeSeconds", value: row.Time(name: "fadeSeconds"), highest: length,
                    other: "seconds"),
            Opacity = row.Share(name: "opacity"),
        };
    }

    private static PuffNumbers Puffs(FightFields row, bool coloured)
    {
        return new PuffNumbers
        {
            Amount = row.Whole(name: "amount", lowest: 0, highest: MostPieces),
            Length = row.Time(name: "seconds"),
            Radius = row.Number(name: "pixels", lowest: 0.05, highest: LargestPixels),
            Opacity = row.Share(name: "opacity"),
            Colour = coloured ? row.Colour(name: "color") : null,
        };
    }

    private static SparkNumbers Sparks(FightFields row)
    {
        return new SparkNumbers
        {
            Amount = row.Whole(name: "amount", lowest: 0, highest: MostPieces),
            Length = row.Time(name: "seconds"),
            Fastest = row.Number(name: "fastestUnitsPerSecond", lowest: 0.001, highest: FarthestUnits),
            Colour = row.Colour(name: "color"),
        };
    }

    private static StainNumbers Stains(FightFields row)
    {
        return new StainNumbers
        {
            BodyPerDamage = row.Share(name: "bodyPerDamage"),
            WeaponPerDamage = row.Share(name: "weaponPerDamage"),
            Length = row.Time(name: "seconds"),
            Opacity = row.Share(name: "opacity"),
        };
    }

    private static KickNumbers Kick(FightFields row)
    {
        (double full, double range) = Ranges(row: row);
        return new KickNumbers
        {
            Pixels = row.Number(name: "pixels", lowest: 0, highest: LargestPixels),
            Length = row.Time(name: "seconds"),
            FullRange = full,
            Range = range,
        };
    }

    private static int Limit(FightFields row)
    {
        return row.Whole(name: "limit", lowest: 1, highest: MostPieces);
    }

    private static double Ordered(FightFields row, string name, double value, double highest, string other)
    {
        return value <= highest ? value : throw row.Refuse(name: name, reason: "must not be above " + other);
    }

    private static double Above(FightFields row, string name, double value, double lowest, string other)
    {
        return value >= lowest ? value : throw row.Refuse(name: name, reason: "must not be below " + other);
    }
}
