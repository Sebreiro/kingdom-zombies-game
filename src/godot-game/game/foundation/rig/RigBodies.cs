using System;
using System.Linq;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// Which rig a projected actor wears. Every survivor uses the survivor rig; a hostile actor gets one of the seven
/// zombie rigs, chosen from its identity so it keeps the same body for the whole run on every peer.
/// </summary>
internal static class RigBodies
{
    internal const string Survivor = "CH-01";
    internal const string ArrowPath = Folder + "arrow.svg";

    internal static string[] All { get; } =
            ["CH-01", "CH-02", "CH-03", "CH-04", "CH-05", "CH-06", "CH-07", "CH-08"];

    internal static string For(string id, bool hostile)
    {
        if (!hostile)
        {
            return Survivor;
        }

        return All[1 + (int)(Hash(text: id) % (uint)(All.Length - 1))];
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
