namespace KingdomZombies.Foundation.Campaign;

/// <summary>Names what an interaction can use. The list of targets shows the kinds in this order.</summary>
internal enum TargetKind
{
    /// <summary>The main building together with its stash.</summary>
    Camp,

    /// <summary>The rally point with its current offer.</summary>
    Rally,

    /// <summary>One building place.</summary>
    Site,

    /// <summary>All people without a player, bodies and piles in reach together.</summary>
    Nearby,
}
