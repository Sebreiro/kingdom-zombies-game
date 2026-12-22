using System;
using System.Text.Json;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Knows whether this process is the host. The host's own player is bound as <c>local</c> in the public world, and a
/// guest is not. Only a guest needs the timeline.
/// </summary>
internal sealed class AppearanceAuthority
{
    /// <summary>Gets whether the public states are this process's own and need no delay.</summary>
    internal bool Direct { get; private set; } = true;

    /// <summary>Finds out once for every survivor of the local player.</summary>
    internal void Judge(JsonElement world, string? local)
    {
        if (local is null || StringComparer.Ordinal.Equals(x: local, y: _judged))
        {
            return;
        }

        foreach (JsonElement actor in world.GetProperty(propertyName: "Actors").EnumerateArray())
        {
            if (StringComparer.Ordinal.Equals(x: actor.GetProperty(propertyName: "Id").GetString(), y: local)
                    && actor.GetProperty(propertyName: "BindingId").GetString() is { } binding)
            {
                _judged = local;
                Direct = binding is "local";
                return;
            }
        }
    }

    private string? _judged;
}
