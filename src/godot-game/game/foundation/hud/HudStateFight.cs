using System.Text.Json;

namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// What a fight does to the own survivor, out of the private status. Times are in the time of the run in milliseconds,
/// like <see cref="FoundationHudState.RunTime"/>. Nobody else gets the ends of a stagger and of the wait of a shove.
/// </summary>
internal sealed record HudStateFight
{
    /// <summary>
    /// Gets when the running stagger ends. Until then no attack begins; null while the survivor does not stagger.
    /// </summary>
    internal decimal? StaggerUntil { get; private init; }

    /// <summary>
    /// Gets when the survivor was thrown down and when it acts again; null while it is not down. Until then every
    /// action is refused.
    /// </summary>
    internal (decimal at, decimal until)? Fall { get; private init; }

    /// <summary>Gets whether the survivor staggers or is down, so that both hands have to wait.</summary>
    internal bool Held => HeldUntil.HasValue;

    /// <summary>Gets when the survivor can fight again, or null while it can.</summary>
    internal decimal? HeldUntil => Fall?.until ?? StaggerUntil;

    /// <summary>
    /// Gets when the survivor last shoved and when it can shove again, which can be over; null before its first shove.
    /// </summary>
    internal (decimal at, decimal ready)? Shove { get; private init; }

    /// <summary>Gets how much of the wait of the shove is left, from 1 to 0.</summary>
    internal decimal ShoveShade { get; private init; }

    /// <summary>
    /// Gets the hand of the heavy blow in the air, "left" or "right", and when it lands; null when none is in the air.
    /// It began with the last strike of its hand.
    /// </summary>
    internal (string hand, decimal lands)? Heavy { get; private init; }

    /// <summary>
    /// Gets how much of the wind-up of a heavy blow of the left hand is left, from 1 to 0. The shade of the hand shows
    /// the longer wait of the blow at the same time.
    /// </summary>
    internal decimal LeftWindUp { get; private init; }

    /// <summary>Gets how much of the wind-up of a heavy blow of the right hand is left, from 1 to 0.</summary>
    internal decimal RightWindUp { get; private init; }

    /// <summary>
    /// Reads the fight out of the HUD of a status, with the beginnings of the last strikes of both hands.
    /// </summary>
    internal static HudStateFight Read(JsonElement hud, long elapsed, decimal? leftAt, decimal? rightAt)
    {
        (decimal at, decimal ready)? shove = Pair(hud: hud, from: "ShoveAt", to: "ShoveReady");
        decimal? lands = FoundationHudState.Optional(value: hud, field: "HeavyLands");
        string? hand = hud.GetProperty(propertyName: "HeavyHand").GetString();
        return new HudStateFight
        {
            StaggerUntil = FoundationHudState.Optional(value: hud, field: "StaggerUntil"),
            Fall = Pair(hud: hud, from: "DownAt", to: "DownUntil"),
            Shove = shove,
            ShoveShade = FoundationHudState.Sweep(elapsed: elapsed, from: shove?.at, due: shove?.ready),
            Heavy = hand is not null && lands is { } due ? (hand, due) : null,
            LeftWindUp = hand is "left" ? FoundationHudState.Sweep(elapsed: elapsed, from: leftAt, due: lands) : 0,
            RightWindUp = hand is "right" ? FoundationHudState.Sweep(elapsed: elapsed, from: rightAt, due: lands) : 0,
        };
    }

    private static (decimal from, decimal to)? Pair(JsonElement hud, string from, string to)
    {
        return FoundationHudState.Optional(value: hud, field: from) is { } start
                && FoundationHudState.Optional(value: hud, field: to) is { } end ? (start, end) : null;
    }
}
