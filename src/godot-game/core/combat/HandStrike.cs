namespace KingdomZombies.Core.Combat;

/// <summary>
/// The last attack that one hand made on its own: its start, the time when the hand is ready again, the number of the
/// melee strikes that the hand made since the whole body attacked last, which chooses the blow that shows, and the
/// weapon that the hand used. A save holds it, so a loaded run waits as the saved one.
/// </summary>
internal sealed record HandStrike
{
    internal HandStrike(decimal at, decimal readyAt, int turn, long? item)
    {
        At = at;
        ReadyAt = readyAt;
        Turn = turn;
        Item = item;
    }

    internal decimal At { get; }
    internal decimal ReadyAt { get; }
    internal int Turn { get; }

    /// <summary>
    /// Gets the id of the weapon that struck or shot, or null for a fist. The weapon waits for this interval in the
    /// other hand too.
    /// </summary>
    internal long? Item { get; }
}
