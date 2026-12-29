using System.Globalization;

namespace KingdomZombies.Core.Content;

/// <summary>Holds why a value is refused, with the numbers or the other field that the reason needs.</summary>
internal sealed record FaultCause
{
    internal static FaultCause Empty { get; } = new() { Reason = DefinitionReason.Empty };
    internal static FaultCause Entries { get; } = new() { Reason = DefinitionReason.Entries };
    internal static FaultCause Number { get; } = new() { Reason = DefinitionReason.Number };
    internal required DefinitionReason Reason { get; init; }
    internal decimal? Minimum { get; private init; }
    internal decimal? Maximum { get; private init; }
    internal decimal? Step { get; private init; }
    internal string? Other { get; private init; }

    /// <summary>A whole number from the minimum to the maximum. With two equal limits only one value fits.</summary>
    internal static FaultCause Whole(decimal minimum, decimal maximum)
    {
        return Limits(reason: DefinitionReason.WholeRange, minimum: minimum, maximum: maximum);
    }

    /// <summary>A number from the minimum to the maximum. With two equal limits only one value fits.</summary>
    internal static FaultCause Between(decimal minimum, decimal maximum)
    {
        return Limits(reason: DefinitionReason.Range, minimum: minimum, maximum: maximum);
    }

    /// <summary>Exactly one value fits.</summary>
    internal static FaultCause Fixed(string expected)
    {
        return new FaultCause { Reason = DefinitionReason.Fixed, Other = expected };
    }

    private static FaultCause Limits(DefinitionReason reason, decimal minimum, decimal maximum)
    {
        return minimum == maximum ? Fixed(expected: minimum.ToString(format: "0.############################",
                provider: CultureInfo.InvariantCulture))
                : new FaultCause { Reason = reason, Minimum = minimum, Maximum = maximum };
    }
}
