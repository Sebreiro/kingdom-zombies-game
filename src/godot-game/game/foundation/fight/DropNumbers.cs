namespace KingdomZombies.Foundation.Fight;

/// <summary>The drops of blood that fly.</summary>
internal sealed record DropNumbers
{
    /// <summary>Gets how many drops fly at once in the whole world.</summary>
    internal required int Limit { get; init; }

    /// <summary>Gets how many drops the weakest blow gives.</summary>
    internal required double Base { get; init; }

    /// <summary>Gets how many more each point of lost health gives.</summary>
    internal required double PerDamage { get; init; }

    /// <summary>Gets the most drops of one impact.</summary>
    internal required int ImpactMaximum { get; init; }

    /// <summary>Gets how many times more a deadly blow gives, within the same maximum.</summary>
    internal required double KillFactor { get; init; }

    /// <summary>Gets the speed of the slowest and of the fastest drop in units in a second.</summary>
    internal required double Slowest { get; init; }
    internal required double Fastest { get; init; }

    /// <summary>Gets the gravity in units in a second squared.</summary>
    internal required double Gravity { get; init; }

    /// <summary>Gets the radius of a small and of a large drop.</summary>
    internal required double Small { get; init; }
    internal required double Large { get; init; }

    /// <summary>Gets which share of the drops is large.</summary>
    internal required double LargeShare { get; init; }

    /// <summary>Gets which share of the blood comes through clothes, improvised armour, plates and a helmet.</summary>
    internal required double ClothShare { get; init; }
    internal required double ImprovisedShare { get; init; }
    internal required double PlateShare { get; init; }
    internal required double HelmetShare { get; init; }
}
