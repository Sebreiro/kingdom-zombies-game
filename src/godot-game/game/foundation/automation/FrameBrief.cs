using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Foundation.Automation;

/// <summary>
/// The few facts of the public world that every frame record has, also a short one: the time of the run, the place of
/// the own survivor and how much of each kind is in the world.
/// </summary>
internal sealed record FrameBrief
{
    /// <summary>Gets the time of the run in milliseconds.</summary>
    public long Elapsed { get; private init; }

    public int Day { get; private init; }

    public bool Night { get; private init; }

    /// <summary>Gets the own survivor with its place in the public world, or null for a spectator.</summary>
    public FrameSurvivor? Survivor { get; private init; }

    /// <summary>Gets how many living and dead people are known.</summary>
    public int People { get; private init; }

    public int Zombies { get; private init; }

    /// <summary>Gets how many zombie corpses are known.</summary>
    public int Bodies { get; private init; }

    public int Spits { get; private init; }

    public int Impacts { get; private init; }

    /// <summary>Reads the facts, or gives null without a world.</summary>
    internal static FrameBrief? Of(JsonElement? world, string? local)
    {
        if (world is not { ValueKind: JsonValueKind.Object } known)
        {
            return null;
        }

        JsonElement clock = known.GetProperty(propertyName: "Clock");
        return new FrameBrief
        {
            Elapsed = known.GetProperty(propertyName: nameof(Elapsed)).GetInt64(),
            Day = clock.GetProperty(propertyName: nameof(Day)).GetInt32(),
            Night = clock.GetProperty(propertyName: nameof(Night)).GetBoolean(),
            Survivor = known.GetProperty(propertyName: "Actors").EnumerateArray().Where(predicate: actor =>
                    local is not null && actor.GetProperty(propertyName: "Id").ValueEquals(text: local))
                    .Select(selector: actor => new FrameSurvivor
                    {
                        Id = local ?? "",
                        X = actor.GetProperty(propertyName: "X").GetDecimal(),
                    }).FirstOrDefault(),
            People = Rows(name: "Actors") + Rows(name: "Corpses"),
            Zombies = HostileRows.Count(world: known, collection: "Hostiles"),
            Bodies = HostileRows.Count(world: known, collection: "Bodies"),
            Spits = Rows(name: "Spits"),
            Impacts = Rows(name: "Impacts"),
        };

        int Rows(string name)
        {
            return known.GetProperty(propertyName: name).GetArrayLength();
        }
    }
}
