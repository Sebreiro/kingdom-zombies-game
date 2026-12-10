using System.Collections.Immutable;

namespace QuickStructure;

/// <summary>One measured type: all hand-written parts summed.</summary>
internal sealed record MeasuredType
{
    /// <summary>Gets the display name: namespace, top-level name, then `+Nested` per level.</summary>
    public required string Type { get; init; }

    /// <summary>Gets the kind keyword (class, struct, record, record struct, interface, enum, delegate).</summary>
    public required string Kind { get; init; }

    /// <summary>Gets the declared accessibility keyword text.</summary>
    public required string Accessibility { get; init; }

    /// <summary>Gets whether any part carries `partial`.</summary>
    public required bool Partial { get; init; }

    /// <summary>Gets whether the type is nested.</summary>
    public required bool Nested { get; init; }

    /// <summary>Gets the type lines summed over the parts.</summary>
    public required int Lines { get; init; }

    /// <summary>Gets the counted methods (0 for interfaces, enums and delegates).</summary>
    public required int Methods { get; init; }

    /// <summary>Gets the counted fields (0 for enums, interfaces and delegates).</summary>
    public required int Fields { get; init; }

    /// <summary>Gets the paths of the parts, one entry per part, sorted.</summary>
    public required ImmutableArray<string> Parts { get; init; }
}
