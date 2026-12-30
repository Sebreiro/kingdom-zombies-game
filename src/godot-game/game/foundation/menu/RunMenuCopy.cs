using System;
using System.Globalization;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Menu;

/// <summary>The English text of the in-run menu, in one place for a later translation.</summary>
internal static class RunMenuCopy
{
    internal const string SaveFailed = "These volumes could not be saved. They stay in use until you close the game.";

    internal static string Title(RunMenuPage page, RunMenuRole role, FoundationCampCopy copy)
    {
        return (page, role) switch
        {
            (RunMenuPage.Main, _) => "Menu",
            (RunMenuPage.Settings, _) => copy.Text(id: "menu.settings.title"),
            (RunMenuPage.Sound, _) => "Sound",
            (RunMenuPage.Controls, _) => "Controls",
            (RunMenuPage.Quit, _) => copy.Text(id: "menu.quit.title"),
            (RunMenuPage.Saving, _) => copy.Text(id: "exit.saving.title"),
            (RunMenuPage.ExitFailed, _) => copy.Text(id: "exit.failed.title"),
            (RunMenuPage.Leave, RunMenuRole.Solo) => copy.Text(id: "menu.leave.solo.title"),
            (RunMenuPage.Leave, RunMenuRole.Host) => copy.Text(id: "menu.leave.host.title"),
            (RunMenuPage.Leave, RunMenuRole.Guest or RunMenuRole.WaitingGuest) =>
                copy.Text(id: "menu.leave.guest.title"),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(page)),
        };
    }

    /// <summary>
    /// Gets the line under the title. The confirmations say what happens: a solo or hosted run is saved first, and a
    /// guest only leaves the others, if the host can still be reached. After an exit save that failed the lines name
    /// the reason and the last good save.
    /// </summary>
    internal static string Note(RunMenuPage page, RunMenuRole role, RunMenuFacts facts)
    {
        return page switch
        {
            RunMenuPage.Settings or RunMenuPage.Sound => facts.Copy.Format(id: page is RunMenuPage.Sound
                    ? "menu.sound.note" : "menu.settings.note", arguments:
                    [CampCopyArgument.Label(name: "name", value: facts.Profile ?? "")]),
            RunMenuPage.Main => "The world keeps running while this menu is open.",
            RunMenuPage.Controls => ControlCopy.Idle,
            RunMenuPage.Leave or RunMenuPage.Quit => facts.Copy.Text(id: role switch
            {
                RunMenuRole.Solo => "menu.leave.solo.note",
                RunMenuRole.Host => "menu.leave.host.note",
                RunMenuRole.Guest => "menu.leave.guest.note",
                RunMenuRole.WaitingGuest => "menu.leave.waiting.note",
                _ => throw new ArgumentOutOfRangeException(paramName: nameof(role)),
            }),
            RunMenuPage.Saving => facts.Copy.Text(id: "exit.saving.note"),
            RunMenuPage.ExitFailed => facts.Copy.Text(id: ReasonId(reason: facts.Exit.reason)) + "\n"
                    + LastSave(facts: facts),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(page)),
        };
    }

    /// <summary>
    /// Gets the lines of a host under the title of the first page: the name of the run and where others can join it.
    /// </summary>
    internal static string HostNote(RunMenuFacts facts)
    {
        return facts.Address is not { } address ? facts.Name ?? ""
                : facts.Name + "\n" + facts.Copy.Format(id: "menu.run.address",
                        arguments: [CampCopyArgument.Label(name: "address", value: address)]);
    }

    /// <summary>
    /// Gets the line under Save game and whether it tells an error. A guest has no run of its own and gets no line.
    /// Results up to the number <paramref name="seen"/> are old, and an exit save shows elsewhere.
    /// </summary>
    internal static (string text, bool error) SaveLine(RunMenuFacts facts, long seen, bool busy)
    {
        SaveReport report = facts.Save;
        if (facts.Name is null)
        {
            return ("", false);
        }

        if (busy)
        {
            return (facts.Copy.Text(id: "save.busy"), false);
        }

        bool dawn = report.Kind is SaveKind.Dawn;
        return report.Stage switch
        {
            _ when report.Kind is SaveKind.Exit => ("", false),
            SaveStage.Saving => (facts.Copy.Text(id: "save.saving"), false),
            SaveStage.Done when report.Number > seen => (facts.Copy.Text(id: dawn ? "save.auto-done"
                    : "save.done"), false),
            SaveStage.Failed when report.Number > seen => (Failure(copy: facts.Copy, report: report), true),
            _ => ("", false),
        };
    }

    /// <summary>Gets the text of a save that failed, with its reason. The line and the notice both show it.</summary>
    internal static string Failure(FoundationCampCopy copy, SaveReport report)
    {
        return copy.Format(id: report.Kind is SaveKind.Dawn ? "save.auto-failed" : "save.failed", arguments:
                [CampCopyArgument.Label(name: "reason", value: copy.Text(id: ReasonId(reason: report.Reason)))]);
    }

    /// <summary>
    /// Gets the text of why a save failed. A new save never fails because of its release, so that reason has no text
    /// here.
    /// </summary>
    internal static string ReasonId(SaveReason reason)
    {
        return reason switch
        {
            SaveReason.Space => "save.reason.space",
            SaveReason.Access => "save.reason.access",
            SaveReason.Read => "save.reason.read",
            SaveReason.Cut => "save.reason.cut",
            SaveReason.Empty => "save.reason.empty",
            SaveReason.Changed => "save.reason.changed",
            SaveReason.UnknownContent => "save.reason.unknown-content",
            SaveReason.Gone => "save.reason.gone",
            SaveReason.Delete => "save.reason.delete",
            _ => "save.reason.write",
        };
    }

    /// <summary>Gets the line at the bottom that names the keys of the page. No key works while the run is saved.
    /// </summary>
    internal static string Keys(RunMenuPage page)
    {
        return page switch
        {
            RunMenuPage.Main => "Up / Down: choose. Enter: select. Esc: resume.",
            RunMenuPage.Sound => "Up / Down: choose. Left / Right: change. Esc: back.",
            RunMenuPage.Controls => "Arrows: choose. Enter: change. Delete: clear. Esc: back.",
            RunMenuPage.Settings or RunMenuPage.Leave or RunMenuPage.Quit =>
                "Up / Down: choose. Enter: select. Esc: back.",
            RunMenuPage.ExitFailed => "Up / Down: choose. Enter: select. Esc: return to play.",
            RunMenuPage.Saving => "",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(page)),
        };
    }

    internal static string Percent(int percent)
    {
        return percent.ToString(provider: CultureInfo.InvariantCulture) + " %";
    }

    /// <summary>
    /// Gets the text of a control. The mute button names its state, because it has no other mark. A field of the
    /// controls page shows its own button instead, once it has one.
    /// </summary>
    internal static string Entry(RunMenuEntry entry, RunMenuPage page, RunMenuRole role, bool muted,
            FoundationCampCopy copy)
    {
        return entry switch
        {
            RunMenuEntry.Resume => "Resume",
            RunMenuEntry.Save => copy.Text(id: "save.action"),
            RunMenuEntry.Sound => "Sound",
            RunMenuEntry.Controls => "Controls",
            RunMenuEntry.Leave => "Leave to main menu",
            RunMenuEntry.Quit => "Quit game",
            RunMenuEntry.Master => "Master",
            RunMenuEntry.Effects => "Effects",
            RunMenuEntry.Ambience => "Ambience",
            RunMenuEntry.Music => "Music",
            RunMenuEntry.Mute => muted ? "Mute all: On" : "Mute all: Off",
            RunMenuEntry.Binding => ControlCopy.Empty,
            RunMenuEntry.Reset => "Reset to defaults",
            RunMenuEntry.Back => "Back",
            RunMenuEntry.Stay => "Keep playing",
            RunMenuEntry.Confirm => copy.Text(id: (page, role) switch
            {
                (RunMenuPage.Quit, RunMenuRole.Solo or RunMenuRole.Host) => "menu.quit.confirm-save",
                (RunMenuPage.Quit, _) => "menu.quit.confirm",
                (_, RunMenuRole.Solo) => "menu.leave.solo.confirm",
                (_, RunMenuRole.Host) => "menu.leave.host.confirm",
                (_, RunMenuRole.Guest or RunMenuRole.WaitingGuest) => "menu.leave.guest.confirm",
                _ => throw new ArgumentOutOfRangeException(paramName: nameof(role)),
            }),
            RunMenuEntry.Retry => copy.Text(id: "save.retry"),
            RunMenuEntry.ReturnToPlay => copy.Text(id: "session.return"),
            RunMenuEntry.LeaveUnsaved => copy.Text(id: "exit.leave-unsaved"),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(entry)),
        };
    }

    /// <summary>Gets the line about the last good save of the run.</summary>
    private static string LastSave(RunMenuFacts facts)
    {
        return facts.LastSave is not { } last ? facts.Copy.Text(id: "exit.failed.none")
                : facts.Copy.Format(id: "exit.failed.last",
                        arguments: [CampCopyArgument.Label(name: "save", value: last)]);
    }
}
