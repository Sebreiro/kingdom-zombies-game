namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// What the tile of a hand or of the shove shows about the fight, from the strongest reason to the weakest: the
/// survivor is down, it staggers, a heavy blow winds up, the action waits, or the action is ready.
/// </summary>
internal sealed record HudStateTile
{
    /// <summary>The key of the word on every tile of a fight while the survivor lies or gets up.</summary>
    internal const string Down = "hud.slot.down";

    /// <summary>The key of the word on every tile of a fight while the survivor staggers.</summary>
    internal const string Staggered = "hud.slot.staggered";

    /// <summary>The key of the word on the tile of a hand whose heavy blow winds up.</summary>
    internal const string Heavy = "hud.slot.heavy";

    /// <summary>
    /// Makes the tile of an action from the fight, what is left of the wait of the action and what is left of the
    /// wind-up of its heavy blow.
    /// </summary>
    internal HudStateTile(HudStateFight fight, decimal wait, decimal windUp = 0)
    {
        Word = fight.Fall.HasValue ? Down : fight.Held ? Staggered : windUp > 0 ? Heavy : null;
        Shade = fight.Held ? 1 : windUp > 0 ? 0 : wait;
        Charge = !fight.Held && windUp > 0 ? 1 - windUp : null;
    }

    /// <summary>
    /// Gets the key of the word that says why the action waits, or null when the tile shows its item or button.
    /// </summary>
    internal string? Word { get; }

    /// <summary>Gets how much of the tile is shaded, from 1 to 0.</summary>
    internal decimal Shade { get; }

    /// <summary>Gets how far the heavy blow of the hand has wound up, from 0 to 1; null while none does.</summary>
    internal decimal? Charge { get; }
}
