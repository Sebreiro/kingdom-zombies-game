namespace QuickStructure;

/// <summary>One name that binds to the promoted type, and how it is rewritten.</summary>
internal sealed record ReferenceSite
{
    /// <summary>Gets the checkout-relative document path.</summary>
    public required string Path { get; init; }

    /// <summary>Gets the start of the replaced text (the whole qualification when the name ends one).</summary>
    public required int Start { get; init; }

    /// <summary>Gets the end of the replaced text.</summary>
    public required int End { get; init; }

    /// <summary>Gets the replacement: the new full name inside using directives, the new simple name elsewhere.</summary>
    public required string NewText { get; init; }

    /// <summary>Gets whether the name sits inside a using directive.</summary>
    public required bool InDirective { get; init; }

    /// <summary>Gets whether a container qualification was part of the replaced text.</summary>
    public required bool Qualified { get; init; }

    /// <summary>Gets whether the replacement differs from the old text.</summary>
    public required bool Effective { get; init; }

    /// <summary>Gets the namespace that encloses the name; empty for the global namespace.</summary>
    public required string Namespace { get; init; }
}
