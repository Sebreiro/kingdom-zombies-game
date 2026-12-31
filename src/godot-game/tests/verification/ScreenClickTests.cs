using System;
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
        click.See(shown: old, now: 0);
        click.IsOld(shown: old, second: false, now: 500).ShouldBeFalse();
        click.IsOld(shown: next, second: true, now: 500).ShouldBeTrue();
        click.IsOld(shown: next, second: false, now: 500).ShouldBeFalse(customMessage: "the next click");
        click.IsOld(shown: next, second: true, now: 500).ShouldBeFalse(customMessage: "a later double click");
        click.See(shown: old, now: 600);
        click.IsOld(shown: old, second: false,
                now: 1100).ShouldBeFalse(customMessage: "a single click on a new screen");
    }

    /// <summary>
    /// After a failed exit save no press reaches a choice for half a second, whatever the system calls it: the third
    /// press of quick clicks, and a click out of impatience while the save still ran. After that a single click counts.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnyPress_JustAfterTheExitSaveFailed_TakesNoChoice(bool doubled)
    {
        var click = new ScreenClick();
        (string, RunMenuPage?, bool) failed = ("World", RunMenuPage.ExitFailed, true);
        click.IsOld(shown: ("World", RunMenuPage.Leave, true), second: false, now: 0).ShouldBeFalse();
        click.See(shown: ("World", RunMenuPage.Saving, true), now: 10);
        click.See(shown: failed, now: 1000);
        if (doubled)
        {
            click.IsOld(shown: failed, second: true, now: 1000).ShouldBeTrue(customMessage: "the second press");
        }

        click.IsOld(shown: failed, second: false, now: 1100).ShouldBeTrue(customMessage: "the third press");
        click.IsOld(shown: failed, second: true, now: 1300).ShouldBeTrue(customMessage: "the fourth press");
        click.IsOld(shown: failed, second: false, now: 1499).ShouldBeTrue(customMessage: "the last moment");
        click.IsOld(shown: failed, second: false, now: 1500).ShouldBeFalse(customMessage: "a click on a choice");
        click.IsOld(shown: failed, second: false, now: 1501).ShouldBeFalse(customMessage: "the one after it");
    }

    /// <summary>
    /// On every other screen a press that is no second one counts at once, also right after a press that reached
    /// nothing. So quick blows after a panel closed all count, and only one can be lost.
    /// </summary>
    [Fact]
    public void FirstPress_OnAnyOtherNewScreen_CountsAtOnce()
    {
        RunMenuPage?[] pages = [null, .. Enum.GetValues<RunMenuPage>().Where(
                predicate: page => page is not RunMenuPage.ExitFailed).Cast<RunMenuPage?>()];
        foreach (RunMenuPage? page in pages)
        {
            foreach (bool covered in new[] { true, false })
            {
                var click = new ScreenClick();
                click.IsOld(shown: ("Menu", RunMenuPage.ExitFailed, !covered), second: false, now: 0);
                click.IsOld(shown: ("World", page, covered), second: true, now: 1).ShouldBeTrue();
                click.IsOld(shown: ("World", page, covered), second: false,
                        now: 1).ShouldBeFalse(customMessage: page + " " + covered);
            }
        }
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
        click.IsOld(shown: ("World", null, !opens), second: false, now: 0).ShouldBeFalse();
        click.IsOld(shown: ("World", null, opens), second: true, now: 0).ShouldBeTrue();
        click.IsOld(shown: ("World", null, opens), second: false,
                now: 0).ShouldBeFalse(customMessage: "the next click");
        click.IsOld(shown: ("World", null, opens), second: true,
                now: 0).ShouldBeFalse(customMessage: "a later double click");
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
            click.See(shown: (screen, null, false), now: 0);
            click.IsOld(shown: (screen, null, false), second: false, now: 0).ShouldBeFalse();
            click.See(shown: (screen, null, false), now: 16);
            click.See(shown: (screen, null, false), now: 32);
            click.IsOld(shown: (screen, null, false), second: true, now: 48).ShouldBeFalse(customMessage: screen);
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
        long now = 0;
        foreach (RunMenuEntry pressed in new[] { RunMenuEntry.Confirm, RunMenuEntry.Retry })
        {
            now += 500;
            click.IsOld(shown: ("World", menu.Page, true), second: false, now: now).ShouldBeFalse();
            if (menu.Activate(entry: pressed, now: 0) is RunMenuAction.LeaveRun)
            {
                bench.Exit.Ask(target: ExitTarget.Menu, saves: true);
            }
            else
            {
                bench.Exit.Retry();
            }

            click.See(shown: ("World", menu.Page, true), now: now);
            bench.Ended.Last()(obj: SaveReason.Space);
            bench.Exit.Step();
            (bench.Exit.State, bench.Exit.HoldsInput).ShouldBe(expected: (ExitState.Failed, false));
            click.IsOld(shown: ("World", menu.Page, true), second: true,
                    now: now).ShouldBeTrue(customMessage: "before the page");
            menu.Follow(state: bench.Exit.State, target: bench.Exit.Target).ShouldBeTrue();
            menu.Page.ShouldBe(expected: RunMenuPage.ExitFailed);
            click.IsOld(shown: ("World", menu.Page, true), second: true,
                    now: now).ShouldBeTrue(customMessage: pressed.ToString());
            click.IsOld(shown: ("World", menu.Page, true), second: false,
                    now: now + 499).ShouldBeTrue(customMessage: "a third press after " + pressed);
        }

        click.IsOld(shown: ("World", menu.Page, true), second: false,
                now: now + 500).ShouldBeFalse(customMessage: "a single click");
        bench.Calls.ShouldBe(expected: ["save", "save"], customMessage: "nothing closed the run");
    }
}
