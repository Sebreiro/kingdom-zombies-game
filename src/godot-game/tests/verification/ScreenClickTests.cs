using System.Linq;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Setup;
using KingdomZombies.Foundation.Sound;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a double click counts once when its first press brought another screen, and that no other press is lost.
/// </summary>
[Trait("Tier", "1")]
public sealed class ScreenClickTests
{
    /// <summary>
    /// The ways in which one click brings another screen. The second press reaches nothing there, the next click
    /// counts, and so does every double click after it.
    /// </summary>
    [Theory]
    [InlineData("World", RunMenuPage.Leave, "Menu", null)]
    [InlineData("World", RunMenuPage.ExitFailed, "Menu", null)]
    [InlineData("World", RunMenuPage.ExitFailed, "World", null)]
    [InlineData("World", RunMenuPage.Main, "World", RunMenuPage.Leave)]
    [InlineData("World", null, "World", RunMenuPage.Leave)]
    [InlineData("Defeat", null, "Menu", null)]
    [InlineData("Defeat", null, "Setup", null)]
    [InlineData("Defeat", null, "Load", null)]
    [InlineData("Menu", null, "Setup", null)]
    [InlineData("Menu", null, "Load", null)]
    [InlineData("Menu", null, "Browser", null)]
    [InlineData("Menu", null, "Menu", RunMenuPage.Settings)]
    [InlineData("Menu", RunMenuPage.Settings, "Menu", RunMenuPage.Controls)]
    [InlineData("Menu", RunMenuPage.Sound, "Menu", RunMenuPage.Settings)]
    [InlineData("Load", null, "Setup", null)]
    [InlineData("Load", null, "Menu", null)]
    [InlineData("Setup", null, "Load", null)]
    [InlineData("Setup", null, "Menu", null)]
    [InlineData("Setup", null, "World", null)]
    [InlineData("Browser", null, "Joining", null)]
    [InlineData("Joining", null, "Browser", null)]
    public void DoubleClick_ThatBringsAnotherScreen_CountsOnce(string from, object? fromPage, string to,
            object? toPage)
    {
        var click = new ScreenClick();
        (string, RunMenuPage?, bool) old = (from, (RunMenuPage?)fromPage, false);
        (string, RunMenuPage?, bool) next = (to, (RunMenuPage?)toPage, false);
        click.IsOld(shown: old, second: false).ShouldBeFalse();
        click.IsOld(shown: next, second: true).ShouldBeTrue();
        click.IsOld(shown: next, second: false).ShouldBeFalse(customMessage: "the next click");
        click.IsOld(shown: next, second: true).ShouldBeFalse(customMessage: "a later double click");
        click.IsOld(shown: old, second: false).ShouldBeFalse(customMessage: "a single click on a new screen");
    }

    /// <summary>
    /// A click on a row of the target list opens a panel, and one on Close shows the world again. The second press
    /// neither orders a building nor strikes a blow.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DoubleClick_ThatOpensOrClosesAPanel_CountsOnce(bool opens)
    {
        var click = new ScreenClick();
        click.IsOld(shown: ("World", null, !opens), second: false).ShouldBeFalse();
        click.IsOld(shown: ("World", null, opens), second: true).ShouldBeTrue();
        click.IsOld(shown: ("World", null, opens), second: false).ShouldBeFalse(customMessage: "the next click");
        click.IsOld(shown: ("World", null, opens), second: true).ShouldBeFalse(customMessage: "a later double click");
    }

    /// <summary>
    /// A double click on one screen counts twice, however many frames lie between its presses. It opens a bag and turns
    /// a value two steps on.
    /// </summary>
    [Fact]
    public void DoubleClick_OnOneScreen_CountsTwice()
    {
        var click = new ScreenClick();
        foreach (string screen in new[] { "World", "Setup" })
        {
            click.See(shown: (screen, null, false));
            click.IsOld(shown: (screen, null, false), second: false).ShouldBeFalse();
            click.See(shown: (screen, null, false));
            click.See(shown: (screen, null, false));
            click.IsOld(shown: (screen, null, false), second: true).ShouldBeFalse(customMessage: screen);
        }
    }

    /// <summary>
    /// The exit save fails between the two presses on the button that leaves. The three choices show now, and none of
    /// them is taken, also not in the frame before their page shows. The same holds for Retry, which comes back to the
    /// same page.
    /// </summary>
    [Fact]
    public void DoubleClick_WhenTheExitSaveFails_TakesNoChoice()
    {
        var click = new ScreenClick();
        var bench = new RunExitBench();
        var menu = new RunMenuModel(sound: new SoundSettings(defaults: new SoundVolumes(master: 80, effects: 80,
                ambience: 60, music: 50), apply: _ => { }));
        menu.ShowLeave(saves: true);
        foreach (RunMenuEntry pressed in new[] { RunMenuEntry.Confirm, RunMenuEntry.Retry })
        {
            click.IsOld(shown: ("World", menu.Page, true), second: false).ShouldBeFalse();
            if (menu.Activate(entry: pressed, now: 0) is RunMenuAction.LeaveRun)
            {
                bench.Exit.Ask(target: ExitTarget.Menu, saves: true);
            }
            else
            {
                bench.Exit.Retry();
            }

            click.See(shown: ("World", menu.Page, true));
            bench.Ended.Last()(obj: SaveReason.Space);
            bench.Exit.Step();
            (bench.Exit.State, bench.Exit.HoldsInput).ShouldBe(expected: (ExitState.Failed, false));
            click.IsOld(shown: ("World", menu.Page, true), second: true).ShouldBeTrue(customMessage: "before the page");
            menu.Follow(state: bench.Exit.State, target: bench.Exit.Target).ShouldBeTrue();
            menu.Page.ShouldBe(expected: RunMenuPage.ExitFailed);
            click.IsOld(shown: ("World", menu.Page, true),
                    second: true).ShouldBeTrue(customMessage: pressed.ToString());
        }

        click.IsOld(shown: ("World", menu.Page, true), second: false).ShouldBeFalse(customMessage: "a single click");
        bench.Calls.ShouldBe(expected: ["save", "save"], customMessage: "nothing closed the run");
    }
}
