using System.Collections.Immutable;
using System.Linq;
using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Notices;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Setup;

namespace KingdomZombies.Foundation.Automation;

/// <summary>
/// The run and its saves that frames.ndjson records as persistence: the screen that shows, the ID and the name of the
/// run of this player, and what happens to its saves. It never has a path or the name of a file, and an address only in
/// the list of the other sessions.
/// </summary>
internal sealed record PersistenceObservation
{
    internal PersistenceObservation(string screen, OpenRun? run, SaveReport save, RunExit exit, NoticeLedger notices,
            (LoadObservation? load, SetupReport? setup, JoinObservation? join) open = default)
    {
        _notices = notices;
        Screen = screen;
        RunId = run?.RunId;
        RunName = run?.Name;
        Save = new SaveObservation(report: save);
        Exit = new ExitObservation(exit: exit);
        (Load, Setup) = (open.load, open.setup);
        Join = open.join ?? new JoinObservation();
    }

    /// <summary>Gets Menu, Load, Setup, Browser, Joining, World or Defeat.</summary>
    [JsonInclude]
    internal string Screen { get; init; }
    [JsonInclude]
    internal string? RunId { get; init; }
    [JsonInclude]
    internal string? RunName { get; init; }
    [JsonInclude]
    internal SaveObservation Save { get; init; }
    [JsonInclude]
    internal ExitObservation Exit { get; init; }

    /// <summary>Gets the state of the Load screen, or null while it does not show.</summary>
    [JsonInclude]
    internal LoadObservation? Load { get; init; }

    /// <summary>Gets the state of the run settings screen, or null while it does not show.</summary>
    [JsonInclude]
    internal SetupReport? Setup { get; init; }

    /// <summary>Gets how far the join of this player is.</summary>
    [JsonInclude]
    internal JoinObservation Join { get; init; }

    /// <summary>Gets why the last session or the last attempt to join one ended.</summary>
    [JsonInclude]
    internal required EndObservation End { get; init; }

    /// <summary>Gets the message of the main menu, or an empty text while none shows.</summary>
    [JsonInclude]
    internal string Message { get; init; } = "";

    /// <summary>Gets what the main menu offers about a run that did not end normally, or null.</summary>
    [JsonInclude]
    internal RecoveryObservation? Recovery { get; init; }

    /// <summary>Gets what this player got at the entry into the run, or null before the first record.</summary>
    [JsonInclude]
    internal EntryObservation? Entry { get; init; }

    /// <summary>Gets the state of the LAN screen, or null while it does not show.</summary>
    [JsonInclude]
    internal BrowserObservation? Browser { get; init; }

    /// <summary>Gets the sessions of the LAN list in their order, or none while the LAN screen does not show.</summary>
    [JsonInclude]
    internal required ImmutableArray<SessionObservation> Sessions { get; init; }

    /// <summary>Gets the rule files that count when the record is written.</summary>
    [JsonInclude]
    internal required RulesObservation Rules { get; init; }

    /// <summary>
    /// Gets the notices that stand on the screen. They are drawn after the rest of the frame, so they are read only
    /// when the record is written.
    /// </summary>
    [JsonInclude]
    internal ImmutableArray<NoticeObservation> Notices => [.. _notices.Shown.rows.Select(selector: row =>
            new NoticeObservation(row: row, place: _notices.Shown.place))];

    /// <summary>Adds what the control of this player says, which only the finished frame knows.</summary>
    internal PersistenceObservation With(FoundationCoordinator? coordinator, FoundationSpectator? spectator)
    {
        return this with
        {
            Entry = new EntryObservation(entry: coordinator?.Entry, text: spectator?.TransferNotice ?? ""),

        };
    }

    private readonly NoticeLedger _notices;
}
