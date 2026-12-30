namespace KingdomZombies.Core.Projections;

/// <summary>
/// How a hit looks and sounds. The number of a kind travels in the short rows of the zombies, so a change of the order
/// needs a new protocol version.
/// </summary>
internal enum HitKind
{
    Punch,
    Thrust,
    Swing,
    Kick,
    Arrow,
    Spit,
}
