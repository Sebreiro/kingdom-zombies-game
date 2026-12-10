namespace KingdomZombies.Core.Combat;

internal sealed record CombatBowView
{
    internal CombatBowView(CombatAim aim, long bowId, int readyArrows, bool usable)
    {
        Aim = aim;
        BowId = bowId;
        ReadyArrows = readyArrows;
        Usable = usable;
    }

    internal CombatAim Aim { get; }
    internal long BowId { get; }
    internal int ReadyArrows { get; }
    internal bool Usable { get; }
}
