namespace KingdomZombies.Core.Combat;

/// <summary>
/// The last attack that one hand made on its own: its start, the time when the hand is ready again, and the number of
/// the melee strikes that the hand made since the run was started or loaded, which chooses the blow that shows.
/// </summary>
internal sealed record HandStrike
{
    internal HandStrike(decimal at, decimal readyAt, int turn)
    {
        At = at;
        ReadyAt = readyAt;
        Turn = turn;
    }

    internal decimal At { get; }
    internal decimal ReadyAt { get; }
    internal int Turn { get; }
}
