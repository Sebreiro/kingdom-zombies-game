using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Automation;

/// <summary>
/// The run and its saves that frames.ndjson records as persistence: the screen that shows, the ID and the name of the
/// run of this player, and what happens to its saves. It never has a path, an address or the name of a file.
/// </summary>
internal sealed record PersistenceObservation
{
    internal PersistenceObservation(string screen, OpenRun? run, SaveReport save, LoadObservation? load = null)
    {
        Screen = screen;
        RunId = run?.RunId;
        RunName = run?.Name;
        Save = new SaveObservation(report: save);
        Load = load;
    }

    /// <summary>Gets Menu, Load, Browser, World or Defeat.</summary>
    [JsonInclude]
    internal string Screen { get; init; }
    [JsonInclude]
    internal string? RunId { get; init; }
    [JsonInclude]
    internal string? RunName { get; init; }
    [JsonInclude]
    internal SaveObservation Save { get; init; }

    /// <summary>Gets the state of the Load screen, or null while it does not show.</summary>
    [JsonInclude]
    internal LoadObservation? Load { get; init; }
}
