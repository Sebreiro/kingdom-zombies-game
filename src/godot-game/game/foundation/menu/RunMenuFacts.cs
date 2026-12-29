using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Setup;

namespace KingdomZombies.Foundation.Menu;

/// <summary>Holds what the in-run menu shows about the run and its saves. The menu reads it once per frame.</summary>
internal sealed record RunMenuFacts
{
    /// <summary>Gets the texts of the game.</summary>
    internal required FoundationCampCopy Copy { get; init; }

    /// <summary>Gets what happens to the saves of the run.</summary>
    internal required SaveReport Save { get; init; }

    /// <summary>Gets the highest number of a save whose result the player already knows.</summary>
    internal required long Seen { get; init; }

    /// <summary>Gets the name of the run, or null for a guest.</summary>
    internal required string? Name { get; init; }

    /// <summary>Gets the addresses at which other players reach this host, or null when nobody can join here.</summary>
    internal required string? Address { get; init; }

    /// <summary>Gets the name of the active profile, or null when there is none.</summary>
    internal required string? Profile { get; init; }

    /// <summary>Gets how far the way out of the run is, where it leads and why its save failed.</summary>
    internal (ExitState state, ExitTarget target, SaveReason reason) Exit { get; init; }

    /// <summary>Gets the kind and the day of the last good save of this run, or null when it has none.</summary>
    internal string? LastSave { get; init; }
}
