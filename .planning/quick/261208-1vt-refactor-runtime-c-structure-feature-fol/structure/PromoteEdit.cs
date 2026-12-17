namespace QuickStructure;

/// <summary>One written document of a promotion: its new text and what changed in it.</summary>
internal sealed record PromoteEdit
{
    /// <summary>Gets the checkout-relative path.</summary>
    public required string Path { get; init; }

    /// <summary>Gets the new text.</summary>
    public required string Text { get; init; }

    /// <summary>Gets the rewritten references (no-op rewrites not counted).</summary>
    public required int References { get; init; }

    /// <summary>
    /// Gets, for an edited file, the rewritten references whose container qualification was replaced (for example
    /// `RunCampDuty.Build.Act` to `BuildDuty.Act`); for the created file, the container qualifications inserted.
    /// </summary>
    public required int Qualified { get; init; }

    /// <summary>Gets the using directives added.</summary>
    public required int UsingsAdded { get; init; }

    /// <summary>Gets the using directives removed because the compiler reports them unnecessary (CS8019).</summary>
    public required int UsingsRemoved { get; init; }
}
