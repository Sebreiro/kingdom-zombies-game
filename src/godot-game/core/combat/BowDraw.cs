namespace KingdomZombies.Core.Combat;

/// <summary>
/// A running bow draw. The start can lie ahead while the bow arm still recovers from the last shot; the string does
/// not move before it.
/// </summary>
internal sealed record BowDraw
{
    internal BowDraw(decimal startedAt, CombatAim aim)
    {
        StartedAt = startedAt;
        Aim = aim;
    }

    internal decimal StartedAt { get; }
    internal CombatAim Aim { get; }
}
