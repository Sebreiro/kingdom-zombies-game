namespace KingdomZombies.Core.Combat;

/// <summary>
/// The last attack that one hand made on its own: its start, the time when the hand is ready again, the number of the
/// melee strikes that the hand made since the whole body attacked last, which chooses the blow that shows, and the
/// weapon that the hand used. A heavy blow counts from its start, not from its landing. A save holds it, so a loaded
/// run waits as the saved one.
/// </summary>
internal sealed record HandStrike
{
    internal HandStrike(decimal at, decimal readyAt, int turn, long? item, bool heavy = false)
    {
        At = at;
        ReadyAt = readyAt;
        Turn = turn;
        Item = item;
        Heavy = heavy;
    }

    internal decimal At { get; }
    internal decimal ReadyAt { get; }
    internal int Turn { get; }

    /// <summary>
    /// Gets the id of the weapon that struck or shot, or null for a fist. The weapon waits for this interval in the
    /// other hand too.
    /// </summary>
    internal long? Item { get; }

    /// <summary>Gets whether the attack was a heavy blow. It stays set after the landing and after a cancel.</summary>
    internal bool Heavy { get; }
}
