using System.Collections.Immutable;

namespace QuickStructure;

/// <summary>One rule violation of `measure`.</summary>
internal sealed record MeasureViolation
{
    /// <summary>Gets the rule: SIZE_FILE_LINES, SIZE_TYPE_LINES, SIZE_METHODS, SIZE_FIELDS, PARTIAL or NESTED.</summary>
    public required string Rule { get; init; }

    /// <summary>Gets the type display name, or null for a file violation.</summary>
    public required string? Type { get; init; }

    /// <summary>Gets the file, or the first part of the type.</summary>
    public required string Path { get; init; }

    /// <summary>Gets every part path of the type, or the file.</summary>
    public required ImmutableArray<string> Paths { get; init; }

    /// <summary>Gets the count; parts for PARTIAL; the accessibility keyword text for NESTED.</summary>
    public required object Value { get; init; }

    /// <summary>Gets the limit: 500, 20 or 15; `godot-only` for PARTIAL; `private` for NESTED.</summary>
    public required object Limit { get; init; }
}
