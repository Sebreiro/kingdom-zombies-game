using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using Lines = KingdomZombies.Foundation.Camp.CampOrderLines;
using Reader = KingdomZombies.Foundation.Camp.CampOrderReader;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Words the barracks, the sawmill, the workshop and the people of the main building for the site panel and the Main
/// building tab: what a building is for, what happens in it now, its numbers and what the next level gives. The
/// numbers of now come from the Works row of the host, the numbers of a level from <see cref="CampBuildingFacts"/>.
/// A number that is not known gives no line.
/// </summary>
internal static class CampBuildingLines
{
    /// <summary>Gets every TXT-01 row this class formats (D-23).</summary>
    internal static ImmutableArray<string> CopyIds { get; } =
    [
        "camp.site.places", "camp.site.inside", "camp.site.lumberjacks", "camp.site.store",
        "camp.site.status.building", "camp.site.frame.building", "camp.site.controlled", "camp.barracks.about",
        "camp.barracks.gives", "camp.barracks.day", "camp.barracks.night", "camp.barracks.night-empty",
        "camp.barracks.alarm", "camp.barracks.danger", "camp.sawmill.about", "camp.sawmill.gives",
        "camp.sawmill.working",
        "camp.sawmill.none", "camp.sawmill.night", "camp.sawmill.alarm", "camp.sawmill.full", "camp.sawmill.no-axe",
        "camp.sawmill.no-room", "camp.sawmill.away", "camp.sawmill.lost", "camp.workshop.about",
        "camp.workshop.gives", "camp.workshop.lost",
    ];

    /// <summary>
    /// Gets whether the kind is one of the three camp buildings. This is the one place of the client that names them.
    /// </summary>
    internal static bool Owns(string kind)
    {
        return kind is "Barracks" or "Sawmill" or "Workshop";
    }

    /// <summary>
    /// Reads the Works rows that a view of one site needs, once for each view. Without facts no item is known, so a
    /// workshop row comes without its queue and products.
    /// </summary>
    internal static ImmutableArray<CampWorksRow> Works(JsonElement world, CampBuildingFacts? facts)
    {
        return CampWorksReader.Read(world: world, items: facts?.Products);
    }

    /// <summary>
    /// Builds the lines of a barracks, a sawmill or a workshop in every state of its site, and of a completed main
    /// building; null for every other site. A destroyed building has no state line of its own.
    /// </summary>
    internal static CampBuildingView? Build(CampOrderContext context, CampBuildingFacts? facts)
    {
        CampOrderSite site = context.Site;
        bool owned = Owns(kind: site.Kind);
        if (!owned && site is not { Kind: "Main", State: "Completed" })
        {
            return null;
        }

        CampWorksRow? works = context.Works.FirstOrDefault(predicate: row => Reader.Same(left: row.Id,
                right: site.Id));
        bool night = Night(world: context.World);
        return new CampBuildingView
        {
            TierLine = owned ? Tier(context: context, facts: facts) : null,
            StateLine = site.State switch
            {
                "Frame" => context.Copy.Text(id: "camp.site.frame.building"),
                "Completed" when works is not null => State(context: context, works: works, night: night),
                _ => null,
            },
            Benefits = site.State is "Completed" ? Standing(context: context, facts: facts, works: works)
                    : Missing(context: context, facts: facts),
            Works = works,
            Alarm = context.Alarm,
            Night = night,
        };
    }

    /// <summary>Gets whether the clock of the world says night; a world without a clock is day.</summary>
    internal static bool Night(JsonElement world)
    {
        return world.TryGetProperty(propertyName: "Clock", value: out JsonElement clock)
                && clock.ValueKind is JsonValueKind.Object
                && clock.TryGetProperty(propertyName: "Night", value: out JsonElement night)
                && night.ValueKind is JsonValueKind.True;
    }

    /// <summary>Gets the name and the tier of a finished or destroyed building that has more than one tier.</summary>
    private static string? Tier(CampOrderContext context, CampBuildingFacts? facts)
    {
        CampOrderSite site = context.Site;
        return site.State is "Completed" or "Destroyed" && facts?.Top(kind: site.Kind) > 1
                ? context.Copy.Format(id: "camp.site.status.building", arguments: [
                    CampCopyArgument.Label(name: "structure", value: Lines.Structure(copy: context.Copy,
                            kind: site.Kind)),
                    CampCopyArgument.Integer(name: "tier", value: site.Tier)]) : null;
    }

    /// <summary>Gets what happens in a standing building now; the bench of the workshop words its own state.</summary>
    private static string? State(CampOrderContext context, CampWorksRow works, bool night)
    {
        string? id = works.Kind switch
        {
            "Barracks" => Barracks(works: works, alarm: context.Alarm, night: night),
            "Sawmill" => Sawmill(context: context, works: works, night: night),
            _ => null,
        };
        return id is null ? null : context.Copy.Text(id: id);
    }

    /// <summary>
    /// Gets the line of a barracks. By day only a hostile near the door keeps people inside (specification 17.9, Inside
    /// a building), so the line names the danger and the bell.
    /// </summary>
    private static string Barracks(CampWorksRow works, bool alarm, bool night)
    {
        if (alarm)
        {
            return "camp.barracks.alarm";
        }

        return (night, empty: works.Inside is 0) switch
        {
            (night: true, empty: true) => "camp.barracks.night-empty",
            (night: true, empty: false) => "camp.barracks.night",
            (night: false, empty: true) => "camp.barracks.day",
            (night: false, empty: false) => "camp.barracks.danger",
        };
    }

    /// <summary>
    /// Gets the first line that is true, from what the player must change to what passes by itself. The store is full
    /// is asked before the axe, because then no axe would help. What stops every lumberjack is asked before the full
    /// store, because then the wood does not go to the stash in the evening.
    /// </summary>
    private static string Sawmill(CampOrderContext context, CampWorksRow works, bool night)
    {
        if (works.Workers is 0)
        {
            return "camp.sawmill.none";
        }

        if (CampWaitLines.Controlled(world: context.World, kind: context.Site.Kind))
        {
            return "camp.site.controlled";
        }

        if (context.Alarm || night)
        {
            return context.Alarm ? "camp.sawmill.alarm" : "camp.sawmill.night";
        }

        if (works.Working is true)
        {
            return "camp.sawmill.working";
        }

        if (CampWaitLines.Stopped(waiting: works.Waiting, room: "camp.sawmill.no-room") is { } stopped)
        {
            return stopped;
        }

        if (works is { Wood: { } wood, WoodLimit: > 0 and { } limit } && wood >= limit)
        {
            return "camp.sawmill.full";
        }

        return CampWaitLines.Holders(world: context.World, job: role => Reader.Same(left: role.Site,
                right: context.Site.Kind)).Any(predicate: CampWaitLines.Unequipped)
                ? "camp.sawmill.no-axe" : "camp.sawmill.away";
    }

    /// <summary>Gets the lines of a finished building: its numbers and what the next tier gives.</summary>
    private static ImmutableArray<string> Standing(CampOrderContext context, CampBuildingFacts? facts,
            CampWorksRow? works)
    {
        string? next = Gives(copy: context.Copy, facts: facts, kind: context.Site.Kind, tier: context.Site.Tier + 1);
        ImmutableArray<string> numbers = works is null ? [] : Numbers(copy: context.Copy, works: works);
        return next is null ? numbers : numbers.Add(item: next);
    }

    /// <summary>
    /// Gets the lines of a building that does not stand: what was lost with it, what it is for, and what it gives at
    /// the tier that the player buys or has ordered.
    /// </summary>
    private static ImmutableArray<string> Missing(CampOrderContext context, CampBuildingFacts? facts)
    {
        CampOrderSite site = context.Site;
        string prefix = "camp." + site.Kind.ToLowerInvariant();
        var lines = new List<string>();
        if (site is { State: "Destroyed", Kind: "Sawmill" or "Workshop" })
        {
            lines.Add(item: context.Copy.Text(id: prefix + ".lost"));
        }

        lines.Add(item: context.Copy.Text(id: prefix + ".about"));
        int tier = (site.State is "Frame" ? site.OrderTier : null) ?? site.Tier;
        if (Gives(copy: context.Copy, facts: facts, kind: site.Kind, tier: tier < 1 ? 1 : tier) is { } gives)
        {
            lines.Add(item: gives);
        }

        return [.. lines];
    }

    /// <summary>Gets what one tier of a kind gives, or null for a tier that is not there or without facts.</summary>
    private static string? Gives(FoundationCampCopy copy, CampBuildingFacts? facts, string kind, int tier)
    {
        var level = CampCopyArgument.Integer(name: "tier", value: tier);
        return (kind, facts?.Level(kind: kind, tier: tier)) switch
        {
            ("Barracks", { Places: { } places }) => copy.Format(id: "camp.barracks.gives",
                    arguments: [level, CampCopyArgument.Integer(name: "places", value: places)]),
            ("Sawmill", { Workers: { } workers, WoodStore: { } store }) => copy.Format(id: "camp.sawmill.gives",
                    arguments: [level, CampCopyArgument.Integer(name: "workers", value: workers),
                        CampCopyArgument.Integer(name: "limit", value: store)]),
            ("Workshop", { Workers: { } workers }) when facts is not null => copy.Format(id: "camp.workshop.gives",
                    arguments: [CampCopyArgument.Integer(name: "workers", value: workers),
                        CampCopyArgument.Integer(name: "limit", value: facts.QueueLimit)]),
            _ => null,
        };
    }

    /// <summary>
    /// Gets the number lines in their fixed order: places, lumberjacks, people inside, wood. A row holds only the
    /// numbers its kind of building has. The bench of the workshop shows the wood of the workshop.
    /// </summary>
    private static ImmutableArray<string> Numbers(FoundationCampCopy copy, CampWorksRow works)
    {
        var lines = new List<string>();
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

        if (works is { Kind: "Sawmill", Wood: { } wood, WoodLimit: { } store })
        {
            lines.Add(item: copy.Format(id: "camp.site.store",
                    arguments: [CampCopyArgument.Integer(name: "count", value: wood),
                        CampCopyArgument.Integer(name: "limit", value: store)]));
        }

        return [.. lines];
    }
}
