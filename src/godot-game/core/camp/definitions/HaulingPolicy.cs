using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>The hauling return load, derived from the DT-03 soft load, and the category priority.</summary>
internal sealed record HaulingPolicy
{
    internal HaulingPolicy(decimal returnKilograms, ImmutableArray<string> priority)
    {
        ReturnKilograms = returnKilograms;
        Priority = priority;
    }

    internal decimal ReturnKilograms { get; }
    internal ImmutableArray<string> Priority { get; }
}
