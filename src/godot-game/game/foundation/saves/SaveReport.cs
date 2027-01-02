using KingdomZombies.Core.Saves;

namespace KingdomZombies.Foundation.Saves;

/// <summary>Holds what happens to the saves of the present run.</summary>
internal sealed record SaveReport
{
    /// <summary>Gets why the save was asked for, or null when nothing was saved yet.</summary>
    internal SaveKind? Kind { get; init; }

    /// <summary>Gets how far the save is.</summary>
    internal SaveStage Stage { get; init; }

    /// <summary>Gets why the save failed, or none.</summary>
    internal SaveReason Reason { get; init; }

    /// <summary>Gets how many saves ended so far. It never falls, also not with a new run.</summary>
    internal long Number { get; init; }

    /// <summary>Gets the last good save of this run, or null.</summary>
    internal SaveEntry? Last { get; init; }
}
