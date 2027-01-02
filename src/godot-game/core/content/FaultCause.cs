using System;
using System.Globalization;
using System.Text.Json;

namespace KingdomZombies.Core.Content;

/// <summary>Holds why a value is refused, with the numbers or the other field that the reason needs.</summary>
internal sealed record FaultCause
{
    internal static FaultCause Empty { get; } = new() { Reason = DefinitionReason.Empty };
    internal static FaultCause Entries { get; } = new() { Reason = DefinitionReason.Entries };

    /// <summary>
    /// Gets the cause for the few values that no better reason describes: an ID with a control character, and an ID
    /// that gets too long together with another one.
    /// </summary>
    internal static FaultCause Unnamed { get; } = new() { Reason = DefinitionReason.Other };
    internal static FaultCause Number { get; } = new() { Reason = DefinitionReason.Number };
    internal static FaultCause Retired { get; } = new() { Reason = DefinitionReason.Retired };
    internal static FaultCause Text { get; } = new() { Reason = DefinitionReason.Text };
    internal static FaultCause Twice { get; } = new() { Reason = DefinitionReason.Twice };
    internal static FaultCause Unknown { get; } = new() { Reason = DefinitionReason.Unknown };
    internal required DefinitionReason Reason { get; init; }
    internal decimal? Minimum { get; private init; }
    internal decimal? Maximum { get; private init; }
    internal decimal? Step { get; private init; }
    internal string? Other { get; private init; }

    /// <summary>Gets the other element of a relation inside one file, so that its path can be shown.</summary>
    internal JsonElement? Partner { get; private init; }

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

    /// <summary>The value must be a multiple of the step.</summary>
    internal static FaultCause Multiple(decimal step)
    {
        return new FaultCause { Reason = DefinitionReason.Step, Step = step };
    }

    /// <summary>The value does not fit another one of the same file.</summary>
    internal static FaultCause Relation(JsonElement other)
    {
        return new FaultCause { Reason = DefinitionReason.Relation, Partner = other };
    }

    /// <summary>The value does not fit one of another file, written like <c>jobs.json: army.count</c>.</summary>
    internal static FaultCause Relation(string other)
    {
        return new FaultCause { Reason = DefinitionReason.Relation, Other = other };
    }

    /// <summary>
    /// The value must equal the one that another place holds. A place in another file is written like
    /// <c>content/config/jobs.json army.count</c> in the log, and like <c>jobs.json: army.count</c> for a host.
    /// </summary>
    internal static FaultCause Same(string authority)
    {
        const string Folder = "content/config/";
        return Relation(other: authority.StartsWith(value: Folder, comparisonType: StringComparison.Ordinal)
                ? authority[Folder.Length..].Replace(oldValue: ".json ", newValue: ".json: ",
                        comparisonType: StringComparison.Ordinal) : authority);
    }

    private static FaultCause Limits(DefinitionReason reason, decimal minimum, decimal maximum)
    {
        return minimum == maximum ? Fixed(expected: minimum.ToString(format: "0.############################",
                provider: CultureInfo.InvariantCulture))
                : new FaultCause { Reason = reason, Minimum = minimum, Maximum = maximum };
    }
}
