using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Camp.Cues;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// What the sounds of the camp at work hear of one public world: its clock, the bell, which sawmill and which workshop
/// works, and who searches the ground. It reads the rows with the readers of the camp pictures, so a sound and its
/// picture always see the same. A camp that lacks a building or a collection gives nothing for it, and rows that are
/// broken are silent, as they are not drawn.
/// </summary>
internal sealed record SoundCampWorld
{
    /// <summary>Gets a world without a camp.</summary>
    internal static SoundCampWorld None { get; } = new();

    /// <summary>
    /// Gets the clock of the camp pictures: the run time of the newest world in milliseconds, or -1 without a world.
    /// The characters of a guest are drawn a little later than this.
    /// </summary>
    internal long Elapsed { get; init; } = -1;

    /// <summary>Gets the time of one stroke of the saw in milliseconds; 0 when it is unknown.</summary>
    internal long SawCycle { get; init; }

    /// <summary>Gets the time between two sounds of a workshop in milliseconds; 0 when it is unknown.</summary>
    internal long WorkshopGap { get; init; }

    /// <summary>Gets the main building, where the bell hangs, with its middle in subunits.</summary>
    internal (string Id, double X)? Bell { get; init; }

    /// <summary>Gets the rings of the bell that the world still shows, with the run time of each.</summary>
    internal ImmutableArray<(long Id, long At)> Alarms { get; init; } = [];

    /// <summary>Gets every sawmill, its middle in subunits and whether its saw works now.</summary>
    internal ImmutableArray<(string Id, double X, bool Works)> Sawmills { get; init; } = [];

    /// <summary>Gets every workshop, its middle in subunits and whether its master works at the bench now.</summary>
    internal ImmutableArray<(string Id, double X, bool Works)> Workshops { get; init; } = [];

    /// <summary>Gets the survivors that are out foraging, on the way or searching.</summary>
    internal ImmutableArray<string> Foragers { get; init; } = [];

    /// <summary>
    /// Reads a public world, once for each moment of its clock: every drawn frame asks, and a change between two steps
    /// of the run is heard with the next step.
    /// </summary>
    internal static SoundCampWorld Read(JsonElement world, (long saw, long workshop) times, SoundCampWorld last)
    {
        if (world.ValueKind is not JsonValueKind.Object
                || !world.TryGetProperty(propertyName: nameof(Elapsed), value: out JsonElement clock)
                || clock.ValueKind is not JsonValueKind.Number || !clock.TryGetInt64(value: out long elapsed))
        {
            return None;
        }

        if (elapsed == last.Elapsed)
        {
            return last;
        }

        ImmutableArray<CampCueSite> sites = Whole(read: () => FoundationCampCueState.Sites(world: world));
        ImmutableArray<CampWorksRow> works = Whole(read: () => CampWorksReader.Read(world: world, items: null));
        return new SoundCampWorld
        {
            Elapsed = elapsed,
            SawCycle = times.saw,
            WorkshopGap = times.workshop,
            Bell = sites.FirstOrDefault(predicate: site => site.Kind is "Main") is { } main ? (main.Id, main.X) : null,
            Alarms = Whole(read: () => Alarm(world: world)),
            Sawmills = Working(sites: sites, works: works, kind: "Sawmill"),
            Workshops = Working(sites: sites, works: works, kind: "Workshop"),
            Foragers = Whole(read: () => Forager(world: world)),
        };
    }

    /// <summary>Reads one collection, or nothing of it when a row is broken.</summary>
    private static ImmutableArray<T> Whole<T>(Func<ImmutableArray<T>> read)
    {
        try
        {
            return read();
        }
        catch (InvalidDataException)
        {
            return [];
        }
    }

    private static ImmutableArray<(long Id, long At)> Alarm(JsonElement world)
    {
        return [.. CampCueReadback.Rows(world: world, name: "CampEvents")
                .Where(predicate: row => CampCueReadback.Text(row: row, name: "Kind") is "AlarmRung")
                .Select(selector: row => (CampCueReadback.Whole(row: row, name: "Id"),
                        CampCueReadback.Whole(row: row, name: "At")))];
    }

    private static ImmutableArray<string> Forager(JsonElement world)
    {
        return [.. CampCueReadback.Rows(world: world, name: "People")
                .Where(predicate: row => CampCueReadback.Text(row: row, name: "Activity") is "Foraging")
                .Select(selector: row => CampCueReadback.Text(row: row, name: "Id"))];
    }

    /// <summary>
    /// Gets the buildings of a kind. A building works while its Works row says so and the building is complete, which
    /// is what its picture asks too.
    /// </summary>
    private static ImmutableArray<(string Id, double X, bool Works)> Working(ImmutableArray<CampCueSite> sites,
            ImmutableArray<CampWorksRow> works, string kind)
    {
        return [.. sites.Where(predicate: site => StringComparer.Ordinal.Equals(x: site.Kind, y: kind))
                .Select(selector: site => (site.Id, (double)site.X, site.State is "Completed"
                        && works.Any(predicate: row => StringComparer.Ordinal.Equals(x: row.Id, y: site.Id)
                                && row.Working is true)))];
    }
}
