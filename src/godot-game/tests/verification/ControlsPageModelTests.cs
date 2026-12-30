using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Sound;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the controls page without the engine: the way of the focus, how a field takes, keeps or loses its button,
/// and where the page leads back to.
/// </summary>
[Trait("Tier", "1")]
public sealed class ControlsPageModelTests
{
    /// <summary>The first page of a run lists the controls after the sound and the picture.</summary>
    [Fact]
    public void ControlsPage_FirstPage_ListsItAfterTheSound()
    {
        RunMenuModel.EntriesOf(page: RunMenuPage.Main).ShouldBe(expected: [RunMenuEntry.Resume, RunMenuEntry.Save,
            RunMenuEntry.Sound, RunMenuEntry.Picture, RunMenuEntry.Controls, RunMenuEntry.Leave,
            RunMenuEntry.Quit]);
    }

    /// <summary>Down walks the rows, Reset and Back and wraps; the side of the focus is kept.</summary>
    [Fact]
    public void ControlsPage_Focus_WalksRowsAndWraps()
    {
        RunMenuModel menu = Page();
        menu.Focused.ShouldBe(expected: RunMenuEntry.Binding);
        Press(menu: menu, keys: [RunMenuKey.Raise, RunMenuKey.Raise]);
        List<string> walked = [];
        foreach (int _ in Enumerable.Range(start: 0, count: ControlBindings.Actions.Length + 2))
        {
            walked.Add(item: menu.Controls.Spot.Name);
            Press(menu: menu, keys: [RunMenuKey.Next]);
        }

        walked.ShouldBe(expected: [.. ControlBindings.Actions.Select(selector: action => action + "Secondary"),
            "Reset", "Back"]);
        menu.Controls.Spot.Name.ShouldBe(expected: "MoveLeftSecondary");
        Press(menu: menu, keys: [RunMenuKey.Lower]);
        menu.Controls.Spot.Name.ShouldBe(expected: "MoveLeftPrimary");
        Press(menu: menu, keys: [RunMenuKey.Previous, RunMenuKey.Raise]);
        menu.Focused.ShouldBe(expected: RunMenuEntry.Back);
        Press(menu: menu, keys: [RunMenuKey.Next]);
        menu.Controls.Spot.Name.ShouldBe(expected: "MoveLeftPrimary");
        menu.Controls.Focus(spot: new ControlsPageSpot(entry: RunMenuEntry.Stay));
        menu.Controls.Spot.Name.ShouldBe(expected: "MoveLeftPrimary");
        menu.Controls.Focus(spot: new ControlsPageSpot(entry: RunMenuEntry.Reset));
        menu.Focused.ShouldBe(expected: RunMenuEntry.Reset);
    }

    /// <summary>
    /// Enter waits for a button. Nothing moves the focus meanwhile, a wheel, an unknown key or a button that the action
    /// cannot have changes nothing, and the next button is the field's.
    /// </summary>
    [Fact]
    public void ControlsPage_Listening_TakesTheNextButton()
    {
        RunMenuModel menu = Page();
        ControlsPageModel page = menu.Controls;
        page.Capture(code: 70);
        page.Settings.Current.ShouldBe(expected: ControlBindings.Defaults);
        Press(menu: menu, keys: [RunMenuKey.Accept]);
        page.Listening.ShouldBeTrue();
        Press(menu: menu, keys: [RunMenuKey.Next, RunMenuKey.Raise, RunMenuKey.Clear, RunMenuKey.Accept]);
        page.Focus(spot: new ControlsPageSpot(entry: RunMenuEntry.Back));
        page.Capture(code: 0);
        page.Capture(code: -4);
        page.Capture(code: ControlButton.Escape);
        page.Listening.ShouldBeTrue();
        page.Spot.Name.ShouldBe(expected: "MoveLeftPrimary");
        page.Settings.Current.ShouldBe(expected: ControlBindings.Defaults);
        page.Capture(code: 32);
        page.Listening.ShouldBeFalse();
        page.Settings.Current.Of(action: ControlAction.MoveLeft).Primary.ShouldBe(expected: 32);
        page.Settings.Current.Unset.ShouldBe(expected: [ControlAction.Jump]);
        page.Focus(spot: new ControlsPageSpot(action: ControlAction.QuickMove, field: ControlField.Primary));
        page.Listen();
        page.Capture(code: ControlButton.LeftMouse);
        page.Listening.ShouldBeTrue();
        page.Capture(code: 86);
        page.Listening.ShouldBeFalse();
        page.Settings.Current.Of(action: ControlAction.QuickMove).ShouldBe(expected: new ControlBinding(primary: 86));
    }

    /// <summary>
    /// Escape first ends the waiting without a change, then leaves the page to the entry it came from.
    /// </summary>
    [Fact]
    public void ControlsPage_Escape_CancelsThenGoesBack()
    {
        RunMenuModel menu = Page();
        Press(menu: menu, keys: [RunMenuKey.Accept, RunMenuKey.Escape]);
        menu.Controls.Listening.ShouldBeFalse();
        menu.Page.ShouldBe(expected: RunMenuPage.Controls);
        menu.Controls.Settings.Current.ShouldBe(expected: ControlBindings.Defaults);
        Press(menu: menu, keys: [RunMenuKey.Escape]);
        menu.Page.ShouldBe(expected: RunMenuPage.Main);
        menu.Focused.ShouldBe(expected: RunMenuEntry.Controls);
        Press(menu: menu, keys: [RunMenuKey.Accept, RunMenuKey.Previous, RunMenuKey.Accept]);
        menu.Page.ShouldBe(expected: RunMenuPage.Main);
        menu.Focused.ShouldBe(expected: RunMenuEntry.Controls);
        Press(menu: menu, keys: [RunMenuKey.Accept, RunMenuKey.Accept]);
        menu.Close();
        menu.Controls.Listening.ShouldBeFalse();
    }

    /// <summary>Clear empties only the focused field, and Reset restores every button of the page alone.</summary>
    [Fact]
    public void ControlsPage_ClearAndReset_ChangeTheBindings()
    {
        RunMenuModel menu = Page();
        ControlsPageModel page = menu.Controls;
        Press(menu: menu, keys: [RunMenuKey.Raise, RunMenuKey.Clear, RunMenuKey.Clear]);
        page.Settings.Current.Of(action: ControlAction.MoveLeft).ShouldBe(expected: new ControlBinding(primary: 65));
        Press(menu: menu, keys: [RunMenuKey.Previous, RunMenuKey.Previous, RunMenuKey.Clear]);
        menu.Focused.ShouldBe(expected: RunMenuEntry.Reset);
        page.Settings.Current.ShouldNotBe(expected: ControlBindings.Defaults);
        Press(menu: menu, keys: [RunMenuKey.Accept]);
        page.Settings.Current.ShouldBe(expected: ControlBindings.Defaults);
        menu.Focused.ShouldBe(expected: RunMenuEntry.Reset);
    }

    /// <summary>From the settings of the start menu Back and Escape lead back to them, and then out.</summary>
    [Fact]
    public void ControlsPage_FromTheSettings_GoesBackToThem()
    {
        RunMenuModel menu = Menu();
        foreach (RunMenuKey[] leave in new RunMenuKey[][] { [RunMenuKey.Escape], [RunMenuKey.Previous,
            RunMenuKey.Accept] })
        {
            menu.ShowSettings();
            Press(menu: menu, keys: [RunMenuKey.Next, RunMenuKey.Next, RunMenuKey.Accept]);
            menu.Page.ShouldBe(expected: RunMenuPage.Controls);
            menu.Controls.Spot.Name.ShouldBe(expected: "MoveLeftPrimary");
            Press(menu: menu, keys: [RunMenuKey.Accept, RunMenuKey.Escape]);
            menu.Open.ShouldBeTrue();
            Press(menu: menu, keys: leave);
            (menu.Page, menu.Focused).ShouldBe(expected: (RunMenuPage.Settings, RunMenuEntry.Controls));
            Press(menu: menu, keys: [RunMenuKey.Escape]);
            menu.Open.ShouldBeFalse();
        }
    }

    private static RunMenuModel Menu()
    {
        return new RunMenuModel(sound: new SoundSettings(defaults: new SoundVolumes(master: 80, effects: 80,
                ambience: 60, music: 50), apply: _ => { }));
    }

    private static RunMenuModel Page()
    {
        RunMenuModel menu = Menu();
        menu.Show(saves: true, seen: 0);
        _ = menu.Activate(entry: RunMenuEntry.Controls, now: 0);
        menu.Page.ShouldBe(expected: RunMenuPage.Controls);
        return menu;
    }

    private static void Press(RunMenuModel menu, RunMenuKey[] keys)
    {
        foreach (RunMenuKey key in keys)
        {
            menu.Press(key: key, now: 0).ShouldBe(expected: RunMenuAction.None);
        }
    }
}
