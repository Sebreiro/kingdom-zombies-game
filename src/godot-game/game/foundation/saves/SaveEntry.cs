using KingdomZombies.Core.Saves;

namespace KingdomZombies.Foundation.Saves;

/// <summary>
/// Holds one file of the save folder. The run, the number and the kind come from its place, so they are known for a
/// damaged file too.
/// </summary>
internal sealed record SaveEntry
{
    /// <summary>Gets the ID of the run.</summary>
    internal required string RunId { get; init; }

    /// <summary>Gets the number of the save in its run.</summary>
    internal required long Sequence { get; init; }

    /// <summary>Gets why the save was made.</summary>
    internal required SaveKind Kind { get; init; }

    /// <summary>Gets the facts of the save, or null when the file does not show them.</summary>
    internal required SaveHeader? Header { get; init; }

    /// <summary>Gets what is wrong with the file.</summary>
    internal required SaveReason Reason { get; init; }

    /// <summary>
    /// Gets the time of the save in Unix seconds. A file without facts has the time of its last change, or 0.
    /// </summary>
    internal required long SavedAt { get; init; }

    /// <summary>Gets whether the save can be loaded.</summary>
    internal bool Loadable => Reason is SaveReason.None;
}
