using System;
using System.Text.Json;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Writes what the buttons of a fight ask for as requests to the host. A heavy blow is an attack of a hand with one
/// more word, and a shove has only its aim.
/// </summary>
internal static class HandRequest
{
    /// <summary>Gets the kind and the body of an aimed "attack", "heavy" or "shove".</summary>
    internal static (string kind, JsonElement body) Of(string kind, string? hand, (decimal x, decimal y) aim)
    {
        object body = kind switch
        {
            "attack" => new { AimX = aim.x, AimY = aim.y, Hand = hand },
            "heavy" => new { AimX = aim.x, AimY = aim.y, Hand = hand, Heavy = true },
            "shove" => new { AimX = aim.x, AimY = aim.y },
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(kind)),
        };
        return (kind is "shove" ? kind : "attack", JsonSerializer.SerializeToElement(value: body));
    }
}
