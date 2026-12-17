using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

internal sealed record LootTarget
{
    internal LootTarget(WorldAnchor anchor, bool generated)
    {
        Anchor = anchor;
        Generated = generated;
    }

    internal WorldAnchor Anchor { get; }
    internal bool Generated { get; }
    internal decimal? EmptySince { get; init; }
}
