using System;
using System.IO;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Setup;
using KingdomZombies.Foundation.Sound;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Automation;

/// <summary>Builds screens of the game in the engine and looks at what their controls really show.</summary>
internal static class ScreenRegression
{
    /// <summary>
    /// Goes over every page of the menu and to every entry of it. Each button that shows has a text, and the keys
    /// stand on a control that shows.
    /// </summary>
    internal static void Menu(Control root, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        FoundationCampCopy copy = CampCopyLoader.Load(gateway: gateway);
        var controls = new ControlSettings();
        var sound = new SoundSettings(defaults: new SoundVolumes(master: 80, effects: 80, ambience: 60, music: 50),
                apply: _ => { });
        using var panel = new RunMenuPanel(root: root, gateway: gateway, focus: (_, _) => { }, use: _ => { },
                turn: (_, _) => { }, names: new ControlNames(gateway: gateway, settings: controls, copy: copy),
                focusField: (_, _) => { }, useField: _ => { }, copy: copy);
        foreach (RunMenuPage page in Enum.GetValues<RunMenuPage>())
        {
            var menu = new RunMenuModel(sound: sound, controls: controls);
            Open(menu: menu, page: page);
            Require(value: menu.Page == page, message: "MENU_PAGE_NOT_REACHED_" + page);
            int steps = page is RunMenuPage.Controls ? (Enum.GetValues<ControlAction>().Length * 2) + 2
                    : Math.Max(val1: 1, val2: menu.Entries.Length);
            for (int step = 0; step < steps; step++)
            {
                panel.Show(model: menu, role: RunMenuRole.Solo, sound: sound, facts: Facts(copy: copy), now: 0);
                Check(root: root, menu: menu, page: page);
                _ = menu.Press(key: RunMenuKey.Forward, now: 0);
            }
        }

        panel.Hide();
    }

    private static void Open(RunMenuModel menu, RunMenuPage page)
    {
        if (page is RunMenuPage.Settings)
        {
            menu.ShowSettings();
            return;
        }

        if (page is RunMenuPage.Saving or RunMenuPage.ExitFailed)
        {
            _ = menu.Follow(state: page is RunMenuPage.Saving ? ExitState.Saving : ExitState.Failed,
                    target: ExitTarget.Menu);
            return;
        }

        menu.Show(saves: true, seen: 0);
        if (page is not RunMenuPage.Main)
        {
            _ = menu.Activate(entry: Enum.Parse<RunMenuEntry>(value: page.ToString()), now: 0);
        }
    }

    private static void Check(Control root, RunMenuModel menu, RunMenuPage page)
    {
        string where = page + "_" + menu.Focused;
        Button[] shown = [.. root.GetNode(path: "RunMenu").FindChildren(pattern: "*", type: "Button", recursive: true,
                owned: false).OfType<Button>().Where(predicate: button => button.IsVisibleInTree())];
        Require(value: page is RunMenuPage.Saving || shown.Length > 1, message: "MENU_WITHOUT_BUTTONS_" + where);
        Button? silent = shown.FirstOrDefault(predicate: button => string.IsNullOrWhiteSpace(value: button.Text));
        Require(value: silent is null, message: "MENU_BUTTON_WITHOUT_TEXT_" + where + "_" + silent?.Name);
        Control? owner = root.GetViewport().GuiGetFocusOwner();
        Require(value: owner is not null && owner.IsVisibleInTree(), message: "MENU_FOCUS_OUT_OF_SIGHT_" + where);
        string expected = page switch
        {
            RunMenuPage.Controls => menu.Controls.Spot.Name,
            RunMenuPage.Saving => "Hold",
            _ => menu.Focused.ToString(),
        };
        Require(value: StringComparer.Ordinal.Equals(x: (string?)owner?.Name, y: expected),
                message: "MENU_FOCUS_ON_ANOTHER_CONTROL_" + where);
    }

    private static RunMenuFacts Facts(FoundationCampCopy copy)
    {
        return new RunMenuFacts
        {
            Copy = copy,
            Save = new SaveReport(),
            Seen = 0,
            Name = "Camp",
            Address = null,
            Profile = null,
        };
    }

    private static void Require(bool value, string message)
    {
        if (!value) { throw new InvalidDataException(message: message); }
    }
}
