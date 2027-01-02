using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// The new texts of Phase 9 as its UI contract has them: each key with sample values and the exact English. The table
/// is written from the contract and never read from the catalog, so <see cref="PersistenceCopyTests"/> can compare
/// the two.
/// </summary>
internal static class PersistenceCopyTable
{
    internal static (string Id, string Expected, CampCopyArgument[] Arguments)[] Contract()
    {
        return
        [
            .. MainMenu(), .. RunSettings(), .. RunSettingsHelp(), .. ConfigurationErrors(), .. LoadScreen(),
            .. Saves(), .. RunMenu(), .. LanAndJoining(), .. Notices(), .. PlayerCopyTable.Contract(),
        ];
    }

    internal static CampCopyArgument Whole(string name, long value)
    {
        return CampCopyArgument.Integer(name: name, value: value);
    }

    internal static CampCopyArgument Real(string name, double value)
    {
        return CampCopyArgument.Number(name: name, value: value);
    }

    internal static CampCopyArgument Label(string name, string value)
    {
        return CampCopyArgument.Label(name: name, value: value);
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] MainMenu()
    {
        return
        [
            ("menu.main.title", "KingdomZombies", []),
            ("menu.main.profile", "Local profile", []),
            ("menu.main.name", "Display name", []),
            ("menu.main.new-profile", "New profile", []),
            ("menu.main.new-solo", "New solo run", []),
            ("menu.main.new-hosted", "New hosted run", []),
            ("menu.main.load", "Load game", []),
            ("menu.main.join", "Join LAN", []),
            ("menu.main.settings", "Settings", []),
            ("menu.main.quit", "Quit", []),
            ("menu.recovery.text", "\"Nina's camp\" did not end normally. Its last save is from day 4.",
                [Label(name: "run", value: "Nina's camp"), Whole(name: "day", value: 4)]),
            ("menu.recovery.load", "Load last save", []),
            ("menu.recovery.dismiss", "Dismiss", []),
            ("menu.settings.title", "Settings", []),
            ("menu.settings.note", "These settings belong to the profile \"Nina\".",
                [Label(name: "name", value: "Nina")]),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] RunSettings()
    {
        return
        [
            ("run-settings.title.new-solo", "New solo run", []),
            ("run-settings.title.new-hosted", "New hosted run", []),
            ("run-settings.title.load-solo", "Load solo", []),
            ("run-settings.title.load-hosted", "Load hosted", []),
            ("run-settings.name", "Run name", []),
            ("run-settings.name.default", "Nina's camp", [Label(name: "name", value: "Nina")]),
            ("run-settings.hosted", "Players on your LAN see this name after Start.", []),
            ("run-settings.group.start", "First attack", []),
            ("run-settings.group.day", "Day and night", []),
            ("run-settings.group.zombies", "Zombie numbers", []),
            ("run-settings.start-night", "Zombie start night", []),
            ("run-settings.day-length", "Day length", []),
            ("run-settings.night-length", "Night length", []),
            ("run-settings.stage-days", "Days between stages", []),
            ("run-settings.night-waves", "Night waves", []),
            ("run-settings.retaliation-waves", "Retaliation waves", []),
            ("run-settings.unit.minutes", "min", []),
            ("run-settings.unit.days", "days", []),
            ("run-settings.unit.percent", "%", []),
            ("run-settings.range", "0.5 to 29.5",
                [Real(name: "minimum", value: 0.5), Real(name: "maximum", value: 29.5)]),
            ("run-settings.changed", "Changed, default 100 %", [Label(name: "value", value: "100 %")]),
            ("run-settings.decrease", "−", []),
            ("run-settings.increase", "+", []),
            ("run-settings.decrease-name", "Decrease: Day length", [Label(name: "name", value: "Day length")]),
            ("run-settings.increase-name", "Increase: Day length", [Label(name: "name", value: "Day length")]),
            ("run-settings.reset", "Reset to defaults", []),
            ("run-settings.start", "Start", []),
            ("run-settings.starting", "Starting…", []),
            ("run-settings.back", "Back", []),
            ("run-settings.error.network", "The session could not start. Check your network, then press Start again.",
                []),
            ("run-settings.error.start", "The world could not be opened. Press Start to try again.", []),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] RunSettingsHelp()
    {
        return
        [
            ("run-settings.help.title", "About this value", []),
            ("run-settings.help.name",
                "The name of the run in your saves. In a hosted run it is also the session name.", []),
            ("run-settings.help.start-night",
                "The first night with a night wave. An attacked portal still sends zombies before it.", []),
            ("run-settings.help.day-length",
                "How long daylight lasts. A longer day gives more time to work before night.", []),
            ("run-settings.help.night-length", "How long each night lasts.", []),
            ("run-settings.help.steps", "Change it in steps of 0.5 minutes.", [Real(name: "step", value: 0.5)]),
            ("run-settings.help.stage-days", "After this many days the waves grow to the next stage.", []),
            ("run-settings.help.night-waves", "The size of the waves that come at night.", []),
            ("run-settings.help.retaliation-waves", "The size of the waves that come after a portal is destroyed.", []),
            ("run-settings.help.counts", "Zombies per portal, by stage: 4, 6, 8",
                [Label(name: "value", value: "4, 6, 8")]),
            ("run-settings.locked.title", "Saved values", []),
            ("run-settings.locked.note", "These values were set when the run started. They cannot be changed.", []),
            ("run-settings.locked.save", "You are loading: Autosave · Day 4",
                [Label(name: "save", value: "Autosave · Day 4")]),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] ConfigurationErrors()
    {
        return
        [
            ("config.error.title", "The run cannot start", []),
            ("config.error.saved-title", "This save cannot start", []),
            ("config.error.input-title", "Check this value", []),
            ("config.error.file", "File", []),
            ("config.error.field", "Field", []),
            ("config.error.value", "Value", []),
            ("config.error.reason", "Reason", []),
            ("config.error.no-value", "missing", []),
            ("config.error.files-note", "Correct the file, then press Start again.", []),
            ("config.reason.whole-range", "Must be a whole number from 1 to 30.",
                [Label(name: "minimum", value: "1"), Label(name: "maximum", value: "30")]),
            ("config.reason.range", "Must be a number from 0.5 to 29.5.",
                [Label(name: "minimum", value: "0.5"), Label(name: "maximum", value: "29.5")]),
            ("config.reason.step", "Must be a multiple of 0.5.", [Label(name: "step", value: "0.5")]),
            ("config.reason.empty", "A value is needed.", []),
            ("config.reason.number", "Must be a number.", []),
            ("config.reason.name-empty", "Enter a run name.", []),
            ("config.reason.name-long", "This name is too long. Use at most 40 characters.", []),
            ("config.reason.scaled", "A wave would have 180 zombies. The most is 120.",
                [Label(name: "value", value: "180"), Label(name: "maximum", value: "120")]),
            ("config.reason.missing-file", "The file is missing.", []),
            ("config.reason.empty-file", "The file is empty.", []),
            ("config.reason.format", "The file cannot be read.", []),
            ("config.reason.relation", "Does not fit the value of nightSeconds.",
                [Label(name: "field", value: "nightSeconds")]),
            ("config.reason.unknown", "This name is not known.", []),
            ("config.reason.other", "This value is not allowed.", []),
            ("config.error.line", "session-save.json, session.participantLimit: The file is empty.",
                [Label(name: "file", value: "session-save.json"),
                    Label(name: "field", value: "session.participantLimit"),
                    Label(name: "reason", value: "The file is empty.")]),
            ("config.reason.fixed", "Must be 4.", [Label(name: "expected", value: "4")]),
            ("config.reason.entries", "The entries of this list do not fit.", []),
            ("config.reason.twice", "This name is used twice.", []),
            ("config.reason.text", "Must be a text of 1 to 128 characters.", []),
            ("config.reason.retired", "This field is not used any more. Remove it.", []),
            ("config.reason.large-file", "The file is too large. The most is 65536 bytes.",
                [Label(name: "maximum", value: "65536")]),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] LoadScreen()
    {
        return
        [
            ("load.title", "Load game", []),
            ("load.runs", "Runs", []),
            ("load.saves", "Saves of \"Nina's camp\"", [Label(name: "run", value: "Nina's camp")]),
            ("load.empty", "No saved runs", []),
            ("load.empty-note", "A run appears here after its first save.", []),
            ("load.reading", "Reading saves…", []),
            ("load.unreadable", "Your saves cannot be read: The save folder cannot be written.",
                [Label(name: "reason", value: "The save folder cannot be written.")]),
            ("load.run.facts", "Day 4 · 3 saves · 2026-12-28 14:05",
                [Whole(name: "day", value: 4), Whole(name: "count", value: 3),
                    Label(name: "value", value: "2026-12-28 14:05")]),
            ("load.run.facts-unknown", "Day unknown · 3 saves · 2026-12-28 14:05",
                [Whole(name: "count", value: 3), Label(name: "value", value: "2026-12-28 14:05")]),
            ("load.run.unknown", "Unknown run", []),
            ("load.row.facts", "Nina's camp · In progress · Compatible",
                [Label(name: "run", value: "Nina's camp"), Label(name: "outcome", value: "In progress"),
                    Label(name: "status", value: "Compatible")]),
            ("load.solo", "Load solo", []),
            ("load.hosted", "Load hosted", []),
            ("load.delete-save", "Delete save", []),
            ("load.delete-run", "Delete run", []),
            ("load.back", "Back", []),
            ("load.status.ok", "Compatible", []),
            ("load.status.damaged", "Damaged", []),
            ("load.status.incompatible", "Incompatible", []),
            ("load.reason.release", "This save is from release 0.1.0. This game cannot load it.",
                [Label(name: "release", value: "0.1.0")]),
            ("load.reason.damaged", "This save is damaged: The file is incomplete.",
                [Label(name: "reason", value: "The file is incomplete.")]),
            ("load.failed", "Autosave · Day 4 was not loaded: The file no longer exists.",
                [Label(name: "save", value: "Autosave · Day 4"),
                    Label(name: "reason", value: "The file no longer exists.")]),
            ("load.delete-save.title", "Delete this save?", []),
            ("load.delete-save.text", "Autosave · Day 4 of \"Nina's camp\" is deleted for good.",
                [Label(name: "save", value: "Autosave · Day 4"), Label(name: "run", value: "Nina's camp")]),
            ("load.delete-run.title", "Delete this run?", []),
            ("load.delete-run.text", "\"Nina's camp\" and its 3 saves are deleted for good.",
                [Label(name: "run", value: "Nina's camp"), Whole(name: "count", value: 3)]),
            ("load.delete.keep", "Keep", []),
            ("load.delete.failed", "Not deleted: The file is in use or protected.",
                [Label(name: "reason", value: "The file is in use or protected.")]),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] Saves()
    {
        return
        [
            ("save.label.autosave", "Autosave · Day 4", [Whole(name: "day", value: 4)]),
            ("save.label.manual", "Manual save · Day 4", [Whole(name: "day", value: 4)]),
            ("save.label.manual-night", "Manual save · Day 4 night", [Whole(name: "day", value: 4)]),
            ("save.label.exit", "Exit save · Day 4", [Whole(name: "day", value: 4)]),
            ("save.label.exit-night", "Exit save · Day 4 night", [Whole(name: "day", value: 4)]),
            ("save.label.unknown", "Damaged save", []),
            ("save.outcome.progress", "In progress", []),
            ("save.outcome.victory", "Victory", []),
            ("save.outcome.unknown", "Result unknown", []),
            ("save.action", "Save game", []),
            ("save.busy", "Saving in progress. Try again in a moment.", []),
            ("save.done", "Saved", []),
            ("save.auto-done", "Autosaved", []),
            ("save.failed", "Not saved: The disk is full.", [Label(name: "reason", value: "The disk is full.")]),
            ("save.auto-failed", "Autosave failed: The disk is full.",
                [Label(name: "reason", value: "The disk is full.")]),
            ("save.failed-short", "Not saved", []),
            ("save.auto-failed-short", "Autosave failed", []),
            ("save.dismiss", "Dismiss", []),
            ("save.reason.space", "The disk is full.", []),
            ("save.reason.access", "The save folder cannot be written.", []),
            ("save.reason.write", "The file could not be written.", []),
            ("save.reason.read", "The file cannot be opened.", []),
            ("save.reason.cut", "The file is incomplete.", []),
            ("save.reason.empty", "The file is empty.", []),
            ("save.reason.changed", "The content of the file is wrong.", []),
            ("save.reason.unknown-content", "It needs content that this game does not have.", []),
            ("save.reason.gone", "The file no longer exists.", []),
            ("save.reason.delete", "The file is in use or protected.", []),
            ("exit.saving.title", "Saving the run…", []),
            ("exit.saving.note", "The game goes on until the save is done.", []),
            ("exit.failed.title", "The run was not saved", []),
            ("exit.failed.last", "Last good save: Autosave · Day 4", [Label(name: "save", value: "Autosave · Day 4")]),
            ("exit.failed.none", "This run has no save.", []),
            ("exit.leave-unsaved", "Leave without saving", []),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] RunMenu()
    {
        return
        [
            ("menu.run.address", "Address for manual join: 192.168.1.20:24680",
                [Label(name: "address", value: "192.168.1.20:24680")]),
            ("menu.leave.solo.title", "Leave this run?", []),
            ("menu.leave.solo.note", "The run is saved first.", []),
            ("menu.leave.host.title", "End this session?", []),
            ("menu.leave.host.note", "The run is saved first. Then the session ends for every player.", []),
            ("menu.leave.guest.title", "Leave this session?", []),
            ("menu.leave.guest.note",
                "The others keep playing. Your survivor returns to camp work with its belongings.", []),
            ("menu.leave.waiting.note", "The host does not answer right now. Your part in the session ends.", []),
            ("menu.leave.solo.confirm", "Save and leave", []),
            ("menu.leave.host.confirm", "Save and end session", []),
            ("menu.leave.guest.confirm", "Leave the session", []),
            ("menu.quit.title", "Quit the game?", []),
            ("menu.quit.confirm-save", "Save and quit", []),
            ("menu.quit.confirm", "Quit game", []),
            ("menu.sound.save-failed",
                "These volumes could not be saved. They stay in use until you close the game.", []),
            ("menu.sound.note", "The volumes belong to the profile \"Nina\".", [Label(name: "name", value: "Nina")]),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] LanAndJoining()
    {
        return
        [
            ("lan.players", "2/4 players", [Real(name: "current", value: 2), Real(name: "maximum", value: 4)]),
            ("lan.progress", "In progress", []),
            ("lan.state.open", "Can join", []),
            ("lan.state.full", "Full", []),
            ("lan.state.ended", "The camp has fallen", []),
            ("lan.state.protocol", "Incompatible: host has network version 12",
                [Whole(name: "hostVersion", value: 12)]),
            ("lan.state.release", "Incompatible: host has release 0.2.0", [Label(name: "hostRelease", value: "0.2.0")]),
            ("lan.state.content", "Incompatible: other game content", []),
            ("lan.address.empty", "Enter a host address first.", []),
            ("lan.address.invalid", "This is not a valid address. Example: 192.168.1.20", []),
            ("join.title", "Joining", []),
            ("join.connecting", "Connecting", []),
            ("join.receiving", "Receiving the world", []),
            ("join.ready", "Ready", []),
            ("join.wait", "This can take up to 3 seconds.", [Whole(name: "count", value: 3)]),
            ("join.cancel", "Cancel", []),
            ("join.refused.full", "This session is full.", []),
            ("join.refused.protocol",
                "The host has network version 12, you have 11. Use the same game build as the host.",
                [Whole(name: "hostVersion", value: 12), Whole(name: "version", value: 11)]),
            ("join.refused.release",
                "The host has game release 0.2.0, you have 0.1.0. Use the same game build as the host.",
                [Label(name: "hostRelease", value: "0.2.0"), Label(name: "release", value: "0.1.0")]),
            ("join.refused.content", "The host has different game content. Use the same game build as the host.", []),
            ("join.refused.connected",
                "This profile is still connected to the session. Try again in a few seconds, or choose another "
                        + "profile.",
                []),
            ("join.refused.ended", "The camp has fallen. Only the host can start a new run.", []),
            ("join.timeout", "The host did not answer within 3 seconds. Check the address and try again.",
                [Whole(name: "count", value: 3)]),
            ("join.closed", "This attempt has ended. Join again.", []),
            ("join.gone", "This session is no longer available. Refresh the list or enter a host address.", []),
            ("join.network", "The LAN connection is not available. Check your network and try again.", []),
            ("join.host-lost", "The connection to the host was lost.", []),
            ("join.host-ended", "The host ended the session.", []),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] Notices()
    {
        return
        [
            ("notice.joined", "Nina joined", [Label(name: "name", value: "Nina")]),
            ("notice.left", "Nina left", [Label(name: "name", value: "Nina")]),
            ("notice.lost", "Nina lost connection", [Label(name: "name", value: "Nina")]),
            ("notice.host-silent", "The host does not answer. Waiting…", []),
            ("notice.world-stopped", "The world has stopped. Load an earlier save.", []),
            ("entry.back", "You are back as Survivor 7.", [Label(name: "name", value: "Survivor 7")]),
            ("entry.control", "You now control Survivor 7.", [Label(name: "name", value: "Survivor 7")]),
            ("entry.control-dead", "You now control Survivor 7. Your old survivor is dead.",
                [Label(name: "name", value: "Survivor 7")]),
            ("entry.control-taken", "You now control Survivor 7. Another player has your old survivor.",
                [Label(name: "name", value: "Survivor 7")]),
            ("entry.spectate", "No free survivor. You are spectating.", []),
            ("spectator.waiting", "Waiting for a survivor", []),
            ("spectator.waiting-note", "You get the next free survivor.", []),
            ("target.title", "Choose what to use", []),
            ("target.camp", "Main building", []),
            ("target.nearby", "People and items nearby (3)", [Whole(name: "count", value: 3)]),
            ("target.hint", "3 things in reach (E).", [Whole(name: "count", value: 3)]),
        ];
    }
}
