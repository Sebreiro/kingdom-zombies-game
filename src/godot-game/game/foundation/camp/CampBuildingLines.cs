using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using Reader = KingdomZombies.Foundation.Camp.CampOrderReader;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Words the barracks, the sawmill, the workshop and the people of the main building for the site panel and the Main
/// building tab. Every number comes from the Works row of the host; a number that is not known gives no line.
/// </summary>
internal static class CampBuildingLines
{
    /// <summary>Gets every TXT-01 row this class formats (D-23).</summary>
    internal static ImmutableArray<string> CopyIds { get; } =
            ["camp.site.places", "camp.site.inside", "camp.site.lumberjacks", "camp.site.store"];

    /// <summary>
    /// Gets whether the kind is one of the three camp buildings. This is the one place of the client that names them.
    /// </summary>
    internal static bool Owns(string kind)
    {
        return kind is "Barracks" or "Sawmill" or "Workshop";
    }

    /// <summary>Reads the Works rows that a view of one site needs, once for each view.</summary>
    internal static ImmutableArray<CampWorksRow> Works(JsonElement world)
    {
        return CampWorksReader.Read(world: world, items: null);
    }

    /// <summary>
    /// Builds the lines of a completed main building, barracks, sawmill or workshop, or null for every other site and
    /// while the host sends no Works row for it.
    /// </summary>
    internal static CampBuildingView? Build(CampOrderContext context)
    {
        CampOrderSite site = context.Site;
        CampWorksRow? works = context.Works.FirstOrDefault(predicate: row => Reader.Same(left: row.Id,
                right: site.Id));
        if (site.Kind is not "Main" && !Owns(kind: site.Kind) || site.State is not "Completed" || works is null)
        {
            return null;
        }

        return new CampBuildingView
        {
            TierLine = null,
            StateLine = null,
            Benefits = Numbers(copy: context.Copy, works: works),
            Works = works,
            Alarm = context.Alarm,
            Night = Night(world: context.World),
        };
    }

    /// <summary>Gets whether the clock of the world says night; a world without a clock is day.</summary>
    private static bool Night(JsonElement world)
    {
        return world.TryGetProperty(propertyName: "Clock", value: out JsonElement clock)
                && clock.ValueKind is JsonValueKind.Object
                && clock.TryGetProperty(propertyName: "Night", value: out JsonElement night)
                && night.ValueKind is JsonValueKind.True;
    }

    /// <summary>
    /// Gets the number lines in their fixed order: places, lumberjacks, people inside, wood. A row holds only the
    /// numbers its kind of building has.
    /// </summary>
    private static ImmutableArray<string> Numbers(FoundationCampCopy copy, CampWorksRow works)
    {
        ImmutableArray<string>.Builder lines = ImmutableArray.CreateBuilder<string>();
        if (works.Places is { } places)
        {
            lines.Add(item: copy.Format(id: "camp.site.places",
                    arguments: [CampCopyArgument.Integer(name: "places", value: places)]));
        }

        if (works is { Kind: "Sawmill", Workers: { } workers, WorkerLimit: { } limit })
        {
            lines.Add(item: copy.Format(id: "camp.site.lumberjacks",
                    arguments: [CampCopyArgument.Integer(name: "workers", value: workers),
                        CampCopyArgument.Integer(name: "maxWorkers", value: limit)]));
        }

        if (works.Inside is { } inside)
        {
            lines.Add(item: copy.Format(id: "camp.site.inside",
                    arguments: [CampCopyArgument.Integer(name: "count", value: inside)]));
        }

        if (works is { Wood: { } wood, WoodLimit: { } store })
        {
            lines.Add(item: copy.Format(id: "camp.site.store",
                    arguments: [CampCopyArgument.Integer(name: "count", value: wood),
                        CampCopyArgument.Integer(name: "limit", value: store)]));
        }

        return lines.ToImmutable();
    }
}
