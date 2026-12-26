using System;
using System.Linq;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// Which rig a projected actor wears. Every survivor uses the survivor rig, and each zombie archetype has a rig of its
/// own, so a player sees at a glance what comes. The archetype travels with the zombie, alive and dead, so every peer
/// shows the same body.
/// </summary>
internal static class RigBodies
{
    internal const string Survivor = "CH-01";
    internal const string ArrowPath = Folder + "arrow.svg";

    internal static string[] All { get; } =
            ["CH-01", "CH-02", "CH-03", "CH-04", "CH-05", "CH-06", "CH-07", "CH-08"];

    /// <summary>
    /// Gets the body of a survivor or of a hostile. A hostile without an archetype is a stand-in of a test and wears
    /// the body of a shambler.
    /// </summary>
    internal static string For(string? archetype, bool hostile)
    {
        return !hostile ? Survivor : archetype switch
        {
            null or "shambler" => "CH-02",
            "runner" => "CH-03",
            "brute" => "CH-04",
            "armored" => "CH-05",
            "spitter" => "CH-06",
            "archer" => "CH-07",
            "bloater" => "CH-08",
            _ => throw new ArgumentException(message: "RIG_ARCHETYPE " + archetype, paramName: nameof(archetype)),
        };
    }

    internal static string ScenePath(string body)
    {
        if (!All.Contains(value: body, comparer: StringComparer.Ordinal))
        {
            throw new ArgumentException(message: "RIG_BODY " + body, paramName: nameof(body));
        }

        return Folder + body.Replace(oldValue: "-", newValue: "", comparisonType: StringComparison.Ordinal)
                .ToLowerInvariant() + ".tscn";
    }

    internal static uint Hash(string text)
    {
        uint hash = 2166136261;
        foreach (char character in text)
        {
            hash = (hash ^ character) * 16777619;
        }

        return hash;
    }

    private const string Folder = "assets/characters/rig/";
}
