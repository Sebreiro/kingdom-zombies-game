namespace KingdomZombies.Foundation.Campaign;

/// <summary>One player token on the strip, in screen pixels.</summary>
internal sealed record MapToken
{
    internal int Slot { get; init; }
    internal bool Own { get; init; }

    /// <summary>Gets the middle of the token. Tokens at one place stand side by side.</summary>
    internal double Center { get; init; }

    /// <summary>Gets the true place of the player.</summary>
    internal double Tick { get; init; }
}
