using System;
using System.Globalization;
using KingdomZombies.Foundation.Controls;

namespace KingdomZombies.Foundation.Menu;

/// <summary>The English text of the in-run menu, in one place for a later translation.</summary>
internal static class RunMenuCopy
{
    internal const string SaveFailed = "These volumes could not be saved. They stay in use until you close the game.";

    internal const string PictureSaveFailed =
            "These settings could not be saved. They stay in use until you close the game.";

    internal static string Title(RunMenuPage page, RunMenuRole role)
    {
        return (page, role) switch
        {
            (RunMenuPage.Main, _) => "Menu",
            (RunMenuPage.Sound, _) => "Sound",
            (RunMenuPage.Picture, _) => "Picture",
            (RunMenuPage.Controls, _) => "Controls",
            (RunMenuPage.Quit, _) => "Quit the game?",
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
    internal static string Note(RunMenuPage page, RunMenuRole role)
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
            RunMenuPage.Main => "The world keeps running while this menu is open.",
            RunMenuPage.Sound => "The volumes are saved on this computer.",
            RunMenuPage.Picture => "What a hit shows. The settings are saved on this computer.",
            RunMenuPage.Controls => ControlCopy.Idle,
            RunMenuPage.Leave => loss,
            RunMenuPage.Quit => loss + " The game closes.",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(page)),
        };
    }

    /// <summary>Gets the line at the bottom that names the keys of the page.</summary>
    internal static string Keys(RunMenuPage page)
    {
        return page switch
        {
            RunMenuPage.Main => "Up / Down: choose. Enter: select. Esc: resume.",
            RunMenuPage.Sound => "Up / Down: choose. Left / Right: change. Esc: back.",
            RunMenuPage.Controls => "Arrows: choose. Enter: change. Delete: clear. Esc: back.",
            RunMenuPage.Picture => "Up / Down: choose. Enter: change. Esc: back.",
            RunMenuPage.Leave or RunMenuPage.Quit => "Up / Down: choose. Enter: select. Esc: back.",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(page)),
        };
    }

    /// <summary>Gets the text of a button that switches something on and off.</summary>
    internal static string Switch(string text, bool on)
    {
        return text + (on ? ": On" : ": Off");
    }

    internal static string Percent(int percent)
    {
        return percent.ToString(provider: CultureInfo.InvariantCulture) + " %";
    }

    /// <summary>
    /// Gets the text of a control. The mute button names its state, because it has no other mark; the
    /// picture page adds the states of its own switches with <see cref="Switch"/>. A field of the
    /// controls page shows its own button instead, once it has one.
    /// </summary>
    internal static string Entry(RunMenuEntry entry, RunMenuPage page, RunMenuRole role, bool muted)
    {
        return entry switch
        {
            RunMenuEntry.Resume => "Resume",
            RunMenuEntry.Sound => "Sound",
            RunMenuEntry.Controls => "Controls",
            RunMenuEntry.Leave => "Leave to main menu",
            RunMenuEntry.Quit => "Quit game",
            RunMenuEntry.Master => "Master",
            RunMenuEntry.Effects => "Effects",
            RunMenuEntry.Ambience => "Ambience",
            RunMenuEntry.Music => "Music",
            RunMenuEntry.Mute => Switch(text: "Mute all", on: muted),
            RunMenuEntry.Picture => "Picture",
            RunMenuEntry.Blood => "Blood",
            RunMenuEntry.Shock => "Hit pause and camera kick",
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
