using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

internal sealed record LootTarget
{
    internal LootTarget(RunWorld.Anchor anchor, bool generated)
    {
        Anchor = anchor;
        Generated = generated;
    }

    internal RunWorld.Anchor Anchor { get; }
    internal bool Generated { get; }
    internal decimal? EmptySince { get; init; }
}
