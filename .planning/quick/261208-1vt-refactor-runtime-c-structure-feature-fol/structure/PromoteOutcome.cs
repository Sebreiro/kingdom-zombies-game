using System.Collections.Immutable;

namespace QuickStructure;

/// <summary>The computed change set of a promotion, or its refusal. Computing it never touches the disk.</summary>
internal sealed record PromoteOutcome
{
    /// <summary>Gets the refusal code, or null when the change set is valid.</summary>
    public string? FailCode { get; init; }

    /// <summary>Gets the refusal detail.</summary>
    public string FailDetail { get; init; } = "";

    /// <summary>Gets the old display name (namespace, top-level type, `+Nested`).</summary>
    public string OldDisplay { get; init; } = "";

    /// <summary>Gets the old type chain without namespace, for example `RunCampDuty.Build`.</summary>
    public string OldChain { get; init; } = "";

    /// <summary>Gets the new full name.</summary>
    public string NewFullName { get; init; } = "";

    /// <summary>Gets the created file.</summary>
    public PromoteEdit? Created { get; init; }

    /// <summary>Gets the edited surviving files.</summary>
    public ImmutableArray<PromoteEdit> Edits { get; init; } = [];

    /// <summary>Gets the deleted files.</summary>
    public ImmutableArray<string> Deleted { get; init; } = [];

    /// <summary>Gets the notices, each starting with its code.</summary>
    public ImmutableArray<string> Notices { get; init; } = [];

    /// <summary>Creates a refusal.</summary>
    public static PromoteOutcome Failed(string code, string detail)
    {
        return new PromoteOutcome { FailCode = code, FailDetail = detail };
    }
}
