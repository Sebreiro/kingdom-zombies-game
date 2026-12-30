using System;
using System.Globalization;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Menu;

/// <summary>The text of the in-run menu from the catalog.</summary>
internal sealed class RunMenuCopy
{
    internal RunMenuCopy(FoundationCampCopy copy, ControlCopy controls)
    {
        _copy = copy;
        Controls = controls;
    }

    /// <summary>Gets the texts of the controls page.</summary>
    internal ControlCopy Controls { get; }

    internal string Title(RunMenuPage page, RunMenuRole role)
    {
        return _copy.Text(id: (page, role) switch
        {
            (RunMenuPage.Main, _) => "menu.run.title",
            (RunMenuPage.Settings, _) => "menu.settings.title",
            (RunMenuPage.Sound, _) => "menu.sound.title",
            (RunMenuPage.Picture, _) => "menu.picture.title",
            (RunMenuPage.Controls, _) => "menu.controls.title",
            (RunMenuPage.Quit, _) => "menu.quit.title",
            (RunMenuPage.Saving, _) => "exit.saving.title",
            (RunMenuPage.ExitFailed, _) => "exit.failed.title",
            (RunMenuPage.Leave, RunMenuRole.Solo) => "menu.leave.solo.title",
            (RunMenuPage.Leave, RunMenuRole.Host) => "menu.leave.host.title",
            (RunMenuPage.Leave, RunMenuRole.Guest or RunMenuRole.WaitingGuest) => "menu.leave.guest.title",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(page)),
        });
    }

    /// <summary>
    /// Gets the line under the title. The confirmations say what happens: a solo or hosted run is saved first, and a
    /// guest only leaves the others, if the host can still be reached. After an exit save that failed the lines name
    /// the reason and the last good save.
    /// </summary>
    internal string Note(RunMenuPage page, RunMenuRole role, RunMenuFacts facts)
    {
        return page switch
        {
            RunMenuPage.Settings or RunMenuPage.Sound or RunMenuPage.Picture => facts.Copy.Format(id: page switch
            {
                RunMenuPage.Sound => "menu.sound.note",
                RunMenuPage.Picture => "menu.picture.note",
                _ => "menu.settings.note",
            }, arguments: [CampCopyArgument.Label(name: "name", value: facts.Profile ?? "")]),
            RunMenuPage.Main => _copy.Text(id: "menu.run.note"),
            RunMenuPage.Controls => _copy.Text(id: "controls.idle"),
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
    internal string Keys(RunMenuPage page)
    {
        return page switch
        {
            RunMenuPage.Main => _copy.Text(id: "menu.keys.main"),
            RunMenuPage.Sound => _copy.Text(id: "menu.keys.sound"),
            RunMenuPage.Picture => _copy.Text(id: "menu.keys.picture"),
            RunMenuPage.Controls => _copy.Text(id: "menu.keys.controls"),
            RunMenuPage.Settings or RunMenuPage.Leave or RunMenuPage.Quit =>
                _copy.Text(id: "menu.keys.back"),
            RunMenuPage.ExitFailed => _copy.Text(id: "menu.keys.exit-failed"),
            RunMenuPage.Saving => "",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(page)),
        };
    }

    internal static string Percent(int percent)
    {
        return percent.ToString(provider: CultureInfo.InvariantCulture) + " %";
    }

    /// <summary>
    /// Gets the text of a control. A button that switches something names its state, because it has no other mark. A
    /// field of the controls page shows its own button instead, once it has one.
    /// </summary>
    internal string Entry(RunMenuEntry entry, RunMenuPage page, RunMenuRole role, bool on)
    {
        return entry is RunMenuEntry.Binding ? ControlCopy.Empty : _copy.Text(id: entry switch
        {
            RunMenuEntry.Resume => "menu.run.resume",
            RunMenuEntry.Save => "save.action",
            RunMenuEntry.Sound => "menu.run.sound",
            RunMenuEntry.Picture => "menu.run.picture",
            RunMenuEntry.Controls => "menu.run.controls",
            RunMenuEntry.Leave => "menu.run.leave",
            RunMenuEntry.Quit => "menu.run.quit",
            RunMenuEntry.Master => "menu.sound.master",
            RunMenuEntry.Effects => "menu.sound.effects",
            RunMenuEntry.Ambience => "menu.sound.ambience",
            RunMenuEntry.Music => "menu.sound.music",
            RunMenuEntry.Mute => on ? "menu.sound.mute-on" : "menu.sound.mute-off",
            RunMenuEntry.Blood => on ? "menu.picture.blood-on" : "menu.picture.blood-off",
            RunMenuEntry.Shock => on ? "menu.picture.shock-on" : "menu.picture.shock-off",
            RunMenuEntry.Reset => "menu.reset",
            RunMenuEntry.Back => "menu.back",
            RunMenuEntry.Stay => "menu.run.stay",
            RunMenuEntry.Confirm => (page, role) switch
            {
                (RunMenuPage.Quit, RunMenuRole.Solo or RunMenuRole.Host) => "menu.quit.confirm-save",
                (RunMenuPage.Quit, _) => "menu.quit.confirm",
                (_, RunMenuRole.Solo) => "menu.leave.solo.confirm",
                (_, RunMenuRole.Host) => "menu.leave.host.confirm",
                (_, RunMenuRole.Guest or RunMenuRole.WaitingGuest) => "menu.leave.guest.confirm",
                _ => throw new ArgumentOutOfRangeException(paramName: nameof(role)),
            },
            RunMenuEntry.Retry => "save.retry",
            RunMenuEntry.ReturnToPlay => "session.return",
            RunMenuEntry.LeaveUnsaved => "exit.leave-unsaved",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(entry)),
        });
    }

    private readonly FoundationCampCopy _copy;

    /// <summary>Gets the line about the last good save of the run.</summary>
    private static string LastSave(RunMenuFacts facts)
    {
        return facts.LastSave is not { } last ? facts.Copy.Text(id: "exit.failed.none")
                : facts.Copy.Format(id: "exit.failed.last",
                        arguments: [CampCopyArgument.Label(name: "save", value: last)]);
    }
}
