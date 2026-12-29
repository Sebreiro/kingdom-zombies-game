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
            (RunMenuPage.Quit, _) => "Quit the game?",
            (RunMenuPage.Saving, _) => copy.Text(id: "exit.saving.title"),
            (RunMenuPage.Leave, RunMenuRole.Solo) => "Leave this run?",
            (RunMenuPage.Leave, RunMenuRole.Host) => "End this session?",
            (RunMenuPage.Leave, RunMenuRole.Guest or RunMenuRole.WaitingGuest) => "Leave this session?",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(page)),
        };
    }

    /// <summary>
    /// Gets the line under the title. The confirmations say what is lost: a solo or hosted run ends for good, and a
    /// guest only leaves the others, if the host can still be reached.
    /// </summary>
    internal static string Note(RunMenuPage page, RunMenuRole role, RunMenuFacts facts)
    {
        string loss = role switch
        {
            RunMenuRole.Solo => "The run ends and its progress is lost.",
            RunMenuRole.Host => "The run ends for every player and its progress is lost.",
            RunMenuRole.Guest => "The others keep playing. Your survivor stays behind without you.",
            RunMenuRole.WaitingGuest => "The host cannot be reached right now. Your part in the session ends.",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(role)),
        };
        return page switch
        {
            RunMenuPage.Settings => facts.Copy.Format(id: "menu.settings.note", arguments:
                    [CampCopyArgument.Label(name: "name", value: facts.Profile ?? "")]),
            RunMenuPage.Main => "The world keeps running while this menu is open.",
            RunMenuPage.Sound => "The volumes are saved on this computer.",
            RunMenuPage.Controls => ControlCopy.Idle,
            RunMenuPage.Leave => loss,
            RunMenuPage.Quit => loss + " The game closes.",
            RunMenuPage.Saving => facts.Copy.Text(id: "exit.saving.note"),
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
            RunMenuEntry.Confirm when page is RunMenuPage.Quit => "Quit game",
            RunMenuEntry.Confirm => role switch
            {
                RunMenuRole.Solo => "Leave the run",
                RunMenuRole.Host => "End the session",
                RunMenuRole.Guest or RunMenuRole.WaitingGuest => "Leave the session",
                _ => throw new ArgumentOutOfRangeException(paramName: nameof(role)),
            },
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(entry)),
        };
    }
}
