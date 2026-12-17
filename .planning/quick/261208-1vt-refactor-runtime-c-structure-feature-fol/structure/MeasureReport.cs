using System.Collections.Immutable;

namespace QuickStructure;

/// <summary>The result of `measure` for a scope.</summary>
internal sealed record MeasureReport
{
    /// <summary>Gets the scope paths; empty means the whole runtime.</summary>
    public required ImmutableArray<string> Scope { get; init; }

    /// <summary>Gets the in-scope hand-written files and their newline counts.</summary>
    public required ImmutableArray<(string Path, int Lines)> Files { get; init; }

    /// <summary>Gets the in-scope types.</summary>
    public required ImmutableArray<MeasuredType> Types { get; init; }

    /// <summary>Gets the violations, sorted by rule and name.</summary>
    public required ImmutableArray<MeasureViolation> Violations { get; init; }

    /// <summary>Gets the violation count per rule, every rule listed.</summary>
    public required ImmutableArray<(string Rule, int Count)> Totals { get; init; }
}
