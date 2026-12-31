using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Setup;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the order of the way out of a run: the save, the goodbye and the arrival, for each target and each end. The
/// tests with the real service use the order of the two steps of a frame of the game.
/// </summary>
[Trait("Tier", "1")]
public sealed class RunExitTests
{
    /// <summary>
    /// Leave saves first. The session closes only after the file is complete, and the menu shows in the same frame,
    /// although the old session still says goodbye.
    /// </summary>
    [Fact]
    public void Ask_Menu_SavesThenClosesAndArrivesInOneFrame()
    {
        var bench = new RunExitBench();
        (bench.Exit.State, bench.Exit.HoldsInput).ShouldBe(expected: (ExitState.Idle, false));
        bench.Exit.Ask(target: ExitTarget.Menu, saves: true);
        bench.Frames(count: 50);
        bench.Calls.ShouldBe(expected: ["save"]);
        (bench.Exit.State, bench.Exit.Target, bench.Exit.HoldsInput).ShouldBe(
                expected: (ExitState.Saving, ExitTarget.Menu, true));
        bench.Ended.Single()(obj: SaveReason.None);
        bench.Calls.ShouldBe(expected: ["save"], customMessage: "the receiver itself closes nothing");
        bench.Exit.Step();
        bench.Calls.ShouldBe(expected: ["save", "close", "arrive Menu"]);
        (bench.Exit.State, bench.Exit.Target, bench.Exit.HoldsInput).ShouldBe(
                expected: (ExitState.Done, ExitTarget.Menu, false));
        bench.Frames(count: 5);
        bench.Closed = true;
        bench.Frames(count: 5);
        bench.Calls.Count.ShouldBe(expected: 3);
    }

    /// <summary>
    /// A guest and a player after a defeat have nothing to save, and a run that cannot be saved has nothing left to
    /// lose. All of them leave in the frame of the request.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Ask_NothingToSave_ClosesAtOnce(bool refused)
    {
        var bench = new RunExitBench { Answer = SaveAnswer.Refused };
        bench.Exit.Ask(target: ExitTarget.Menu, saves: refused);
        string[] asked = refused ? ["save"] : [];
        bench.Calls.ShouldBe(expected: [.. asked, "close", "arrive Menu"]);
        bench.Exit.State.ShouldBe(expected: ExitState.Done);
        bench.Exit.HoldsInput.ShouldBeFalse(customMessage: "the menu itself takes input at once");
        for (int frame = 0; frame < 100; frame++)
        {
            bench.Closed = frame > 50;
            bench.Exit.Step();
        }

        bench.Calls.Count.ShouldBe(expected: asked.Length + 2);
    }

    /// <summary>
    /// A double click on Leave ends the run with its first press. The second one reaches nothing in the main menu,
    /// where Quit can lie below it. The next click counts, and so does every double click after it.
    /// </summary>
    [Fact]
    public void DoubleClick_OnTheWayToTheMenu_CountsOnce()
    {
        var bench = new RunExitBench { Answer = SaveAnswer.Refused };
        bench.Exit.IsOldClick(second: true).ShouldBeFalse(customMessage: "a run takes every click");
        bench.Exit.IsOldClick(second: false).ShouldBeFalse();
        bench.Exit.Ask(target: ExitTarget.Menu, saves: false);
        bench.Exit.IsOldClick(second: true).ShouldBeTrue();
        bench.Exit.IsOldClick(second: false).ShouldBeFalse();
        bench.Exit.IsOldClick(second: true).ShouldBeFalse();
        bench.Exit.Ask(target: ExitTarget.Menu, saves: false);
        bench.Exit.IsOldClick(second: false).ShouldBeFalse(customMessage: "a single click in the menu counts");
    }

    /// <summary>
    /// A second request changes nothing while the first one is on its way. Only the end of the game takes the place of
    /// the target while the exit save runs. It asks for no second save, and after a failure the target stays.
    /// </summary>
    [Fact]
    public void Ask_WhileOneIsOnItsWay_ChangesNothing()
    {
        foreach (ExitTarget other in Enum.GetValues<ExitTarget>())
        {
            foreach (bool saves in new[] { true, false })
            {
                var bench = new RunExitBench();
                bench.Exit.Ask(target: ExitTarget.NewRun, saves: true);
                bench.Exit.Ask(target: other, saves: saves);
                ExitTarget kept = other is ExitTarget.Quit ? other : ExitTarget.NewRun;
                (bench.Exit.State, bench.Exit.Target).ShouldBe(expected: (ExitState.Saving, kept));
                bench.Ended.Single()(obj: SaveReason.Space);
                bench.Exit.Step();
                foreach (ExitTarget late in Enum.GetValues<ExitTarget>())
                {
                    bench.Exit.Ask(target: late, saves: saves);
                }

                (bench.Exit.State, bench.Exit.Target, bench.Exit.Reason).ShouldBe(
                        expected: (ExitState.Failed, kept, SaveReason.Space));
                bench.Calls.ShouldBe(expected: ["save"]);

                var leaving = new RunExitBench();
                leaving.Exit.Ask(target: ExitTarget.NewRun, saves: false);
                leaving.Exit.Ask(target: other is ExitTarget.Quit ? ExitTarget.Load : other, saves: saves);
                (leaving.Exit.State, leaving.Exit.Target).ShouldBe(expected: (ExitState.Leaving, ExitTarget.NewRun));
                leaving.Calls.ShouldBe(expected: ["close"]);
            }
        }
    }

    /// <summary>
    /// After a defeat a new run and the Load screen wait until the old session is closed, because a host holds the port
    /// that long. The new run gets the mode of the lost one. Nothing starts in the frame of the request, and nothing
    /// starts twice. Until then no click and no key gets through, so the player cannot begin something else (U-94).
    /// </summary>
    [Theory]
    [InlineData(ExitTarget.NewRun, true)]
    [InlineData(ExitTarget.NewRun, false)]
    [InlineData(ExitTarget.Load, true)]
    [InlineData(ExitTarget.Load, false)]
    public void Ask_AfterADefeat_ArrivesOnceAndInTheSameModeAfterTheClose(object target, bool hosting)
    {
        var goal = (ExitTarget)target;
        var runtime = new FoundationRuntimeState { Hosting = hosting };
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false, read: SurvivorsLoadTests.Resource);
        (FoundationCoordinator? current, FoundationCoordinator? closing) = (solo, null);
        (int left, bool closed) = (0, false);
        List<(ExitTarget target, bool hosted)> arrived = [];
        var exit = new RunExit(save: _ => throw new InvalidOperationException(message: "a save after a defeat"),
                close: () =>
                {
                    left++;
                    runtime.Retire(current: ref current, closing: ref closing);
                }, closed: () => closed && runtime.Settled(closing: closing),
                arrive: to => arrived.Add(item: (to, runtime.Hosting)));
        for (int run = 1; run <= 2; run++)
        {
            closed = false;
            exit.HoldsInput.ShouldBeFalse();
            exit.Ask(target: goal, saves: false);
            (left, arrived.Count, exit.HoldsInput, exit.State).ShouldBe(expected: (run, run - 1, true,
                    ExitState.Leaving));
            for (int frame = 0; frame < 5; frame++)
            {
                exit.Step();
            }

            (arrived.Count, exit.HoldsInput).ShouldBe(expected: (run - 1, true));
            closed = true;
            for (int frame = 0; frame < 5; frame++)
            {
                exit.Step();
            }

            (left, arrived.Count, exit.HoldsInput, exit.State).ShouldBe(expected: (run, run, false, ExitState.Done));
        }

        arrived.ShouldBe(expected: [(goal, hosting), (goal, hosting)]);
    }

    /// <summary>
    /// A player leaves and starts a second run before the first session said goodbye to everybody. The second run gets
    /// its own save, waits for its own result, and the game ends only when both sessions are closed.
    /// </summary>
    [Fact]
    public void Ask_SecondRunBeforeTheFirstClosed_SavesAgain()
    {
        var bench = new RunExitBench();
        bench.Exit.Ask(target: ExitTarget.Menu, saves: true);
        bench.Ended[0](obj: SaveReason.None);
        bench.Exit.Step();
        bench.Exit.Ask(target: ExitTarget.Quit, saves: true);
        bench.Calls.ShouldBe(expected: ["save", "close", "arrive Menu", "save"]);
        bench.Ended[0](obj: SaveReason.None);
        bench.Exit.Step();
        bench.Exit.State.ShouldBe(expected: ExitState.Saving, customMessage: "the result of the first save is old");
        bench.Ended[1](obj: SaveReason.None);
        bench.Frames(count: 5);
        bench.Calls.ShouldBe(expected: ["save", "close", "arrive Menu", "save", "close"]);
        bench.Exit.State.ShouldBe(expected: ExitState.Leaving);
        bench.Closed = true;
        bench.Exit.Step();
        bench.Calls.Last().ShouldBe(expected: "arrive Quit");
        bench.Frames(count: 5);
        bench.Calls.Count.ShouldBe(expected: 6);
    }

    /// <summary>
    /// The exit save waits behind a save that runs. The end of the other save closes nothing. Only the complete exit
    /// file does, and a failure gives the choices with its reason.
    /// </summary>
    [Theory]
    [InlineData(SaveKind.Manual, false)]
    [InlineData(SaveKind.Dawn, false)]
    [InlineData(SaveKind.Manual, true)]
    [InlineData(SaveKind.Dawn, true)]
    public void Ask_WhileAnotherSaveRuns_WaitsForItsOwnFile(object kind, bool fails)
    {
        using var saves = new SaveServiceBench();
        var bench = new RunExitBench(saves: saves);
        saves.Save(kind: (SaveKind)kind).ShouldBe(expected: SaveAnswer.Started);
        bench.Exit.Ask(target: ExitTarget.Menu, saves: true);
        bench.Frames(count: 3);
        bench.Settle();
        saves.Service.Ended.ShouldNotBeNull().Kind.ShouldBe(expected: (SaveKind)kind);
        (saves.Service.Report.Kind, saves.Service.Report.Stage).ShouldBe(expected: (SaveKind.Exit, SaveStage.Saving));
        (bench.Exit.State, bench.ExitFiles, saves.Names().Length).ShouldBe(expected: (ExitState.Saving, 0, 1));
        bench.Calls.ShouldBe(expected: ["save"]);
        saves.Fail(error: fails ? new UnauthorizedAccessException(message: "injected") : null);
        bench.Settle();
        bench.Frames(count: 3);
        bench.ExitFiles.ShouldBe(expected: fails ? 0 : 1);
        (bench.Exit.State, bench.Exit.Reason).ShouldBe(expected: fails ? (ExitState.Failed, SaveReason.Access)
                : (ExitState.Done, SaveReason.None));
        bench.Calls.ShouldBe(expected: fails ? ["save"] : ["save", "close", "arrive Menu"]);
    }

    /// <summary>
    /// E-07: ten failures come back to the same choices, each with its own reason. Every retry is one new save, and
    /// nothing closes.
    /// </summary>
    [Fact]
    public void Phase09_E007_Retry_FailsAgainAndAgain()
    {
        var bench = new RunExitBench();
        bench.Exit.Ask(target: ExitTarget.Menu, saves: true);
        for (int failure = 1; failure <= 10; failure++)
        {
            SaveReason reason = failure % 2 == 0 ? SaveReason.Space : SaveReason.Access;
            (bench.Exit.State, bench.Exit.HoldsInput).ShouldBe(expected: (ExitState.Saving, true));
            bench.Ended.Count.ShouldBe(expected: failure);
            bench.Ended[^1](obj: reason);
            bench.Frames(count: 3);
            (bench.Exit.State, bench.Exit.Reason, bench.Exit.HoldsInput).ShouldBe(
                    expected: (ExitState.Failed, reason, false));
            bench.Exit.Retry();
        }

        bench.Calls.ShouldBe(expected: Enumerable.Repeat(element: "save", count: 11));
        bench.Ended[^1](obj: SaveReason.None);
        bench.Exit.Step();
        bench.Calls.Skip(count: 11).ShouldBe(expected: ["close", "arrive Menu"]);
        bench.Exit.Retry();
        bench.Calls.Count.ShouldBe(expected: 13);
    }

    /// <summary>
    /// E-08: the goodbye to the guests comes after a complete file or after Leave without saving, never before. Every
    /// way out goes the same way, closing the window too.
    /// </summary>
    [Theory]
    [InlineData(ExitTarget.Menu, true)]
    [InlineData(ExitTarget.Menu, false)]
    [InlineData(ExitTarget.Quit, true)]
    [InlineData(ExitTarget.Quit, false)]
    public void Phase09_E008_Guests_StayUntilTheSaveOrTheChoice(object target, bool saved)
    {
        var bench = new RunExitBench { Closed = true };
        bench.Exit.Ask(target: (ExitTarget)target, saves: true);
        bench.Frames(count: 20);
        bench.Ended[0](obj: SaveReason.Write);
        bench.Frames(count: 20);
        bench.Exit.Retry();
        bench.Frames(count: 20);
        bench.Calls.ShouldBe(expected: ["save", "save"]);
        bench.Ended[1](obj: saved ? SaveReason.None : SaveReason.Write);
        if (!saved)
        {
            bench.Frames(count: 20);
            bench.Calls.ShouldBe(expected: ["save", "save"]);
            bench.Exit.LeaveUnsaved();
        }

        bench.Exit.Step();
        bench.Calls.ShouldBe(expected: ["save", "save", "close", "arrive " + target]);
        bench.Exit.State.ShouldBe(expected: ExitState.Done);
    }

    /// <summary>Return to play closes nothing, and the next request begins anew with its own target.</summary>
    [Fact]
    public void Stay_AfterAFailure_BeginsAnew()
    {
        var bench = new RunExitBench();
        bench.Exit.Ask(target: ExitTarget.Quit, saves: true);
        bench.Exit.Stay();
        bench.Exit.LeaveUnsaved();
        bench.Exit.State.ShouldBe(expected: ExitState.Saving, customMessage: "no choice before a failure");
        bench.Ended[0](obj: SaveReason.Write);
        bench.Exit.Step();
        bench.Exit.Stay();
        bench.Frames(count: 5);
        (bench.Exit.State, bench.Exit.HoldsInput).ShouldBe(expected: (ExitState.Idle, false));
        bench.Exit.Retry();
        bench.Exit.LeaveUnsaved();
        bench.Calls.ShouldBe(expected: ["save"]);
        bench.Exit.Ask(target: ExitTarget.Menu, saves: true);
        (bench.Exit.State, bench.Exit.Target, bench.Exit.Reason).ShouldBe(
                expected: (ExitState.Saving, ExitTarget.Menu, SaveReason.None));
        bench.Ended[1](obj: SaveReason.None);
        bench.Exit.Step();
        bench.Calls.ShouldBe(expected: ["save", "save", "close", "arrive Menu"]);
    }

    /// <summary>
    /// U-15: the camp falls while the exit save runs or while the choices show. The way out ends, and no later result
    /// of that save changes anything, also when the player leaves again.
    /// </summary>
    [Fact]
    public void Defeat_InEachState_EndsOnlyWhatIsOpen()
    {
        foreach (SaveReason? result in new SaveReason?[] { SaveReason.None, SaveReason.Write, null })
        {
            var bench = new RunExitBench { Closed = true };
            bench.Exit.Ask(target: ExitTarget.Menu, saves: true);
            bench.Exit.Defeat();
            bench.Exit.State.ShouldBe(expected: ExitState.Idle);
            bench.Ended[0](obj: result);
            bench.Exit.Step();
            bench.Exit.State.ShouldBe(expected: ExitState.Idle);

            bench.Exit.Ask(target: ExitTarget.Menu, saves: true);
            bench.Exit.Defeat();
            bench.Exit.Ask(target: ExitTarget.Quit, saves: true);
            bench.Ended[1](obj: result);
            bench.Exit.Step();
            bench.Exit.State.ShouldBe(expected: ExitState.Saving);
            bench.Ended[2](obj: SaveReason.Write);
            bench.Exit.Step();
            bench.Exit.State.ShouldBe(expected: ExitState.Failed);
            bench.Exit.Defeat();
            bench.Exit.State.ShouldBe(expected: ExitState.Idle);
            bench.Calls.ShouldBe(expected: ["save", "save", "save"]);
        }

        var ended = new RunExitBench();
        ended.Exit.Ask(target: ExitTarget.Menu, saves: true);
        ended.Ended[0](obj: null);
        ended.Exit.Step();
        (ended.Exit.State, ended.Calls.Count).ShouldBe(expected: (ExitState.Idle, 1));

        var leaving = new RunExitBench();
        leaving.Exit.Ask(target: ExitTarget.NewRun, saves: false);
        leaving.Exit.Defeat();
        leaving.Exit.State.ShouldBe(expected: ExitState.Leaving);
        leaving.Closed = true;
        leaving.Exit.Step();
        leaving.Exit.Defeat();
        (leaving.Exit.State, leaving.Calls.Last()).ShouldBe(expected: (ExitState.Done, "arrive NewRun"));
    }

    /// <summary>
    /// The exit save fails while a dawn save waits. The dawn save is written next and the report tells of it, but the
    /// player sees the failure of the exit save, and the end of the dawn save changes nothing. The second try gets its
    /// own result, also when it is asked while the dawn save still runs.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Failed_WhileADawnWaits_KeepsItsOwnResult(bool retryAtOnce)
    {
        using var saves = new SaveServiceBench();
        var bench = new RunExitBench(saves: saves);
        bench.Exit.Ask(target: ExitTarget.Menu, saves: true);
        saves.Save(kind: SaveKind.Dawn).ShouldBe(expected: SaveAnswer.Waiting);
        saves.Fail(error: new IOException(message: "injected"));
        bench.Settle();
        saves.Service.Report.Kind.ShouldBe(expected: SaveKind.Dawn);
        (bench.Exit.State, bench.Exit.Reason).ShouldBe(expected: (ExitState.Failed, SaveReason.Write));
        saves.Fail(error: null);
        if (retryAtOnce)
        {
            bench.Exit.Retry();
        }

        bench.Settle();
        saves.Names().ShouldBe(expected: ["00000001-dawn.kzsave"]);
        bench.Exit.State.ShouldBe(expected: retryAtOnce ? ExitState.Saving : ExitState.Failed);
        if (!retryAtOnce)
        {
            bench.Exit.Retry();
        }

        bench.Calls.ShouldBe(expected: ["save", "save"]);
        bench.Settle();
        bench.Frames(count: 3);
        bench.Results.ShouldBe(expected: [SaveReason.Write, SaveReason.None]);
        bench.Calls.ShouldBe(expected: ["save", "save", "close", "arrive Menu"]);
        saves.Names().ShouldBe(expected: ["00000001-dawn.kzsave", "00000002-exit.kzsave"]);
    }

    /// <summary>
    /// The new exit file cannot be read back. That is a failure like every other one: nothing closes, and the exit save
    /// before it is still there with the same bytes. The next try works and takes its place.
    /// </summary>
    [Fact]
    public void Failed_FileCannotBeReadBack_KeepsTheExitSaveBefore()
    {
        using var saves = new SaveServiceBench();
        saves.Save(kind: SaveKind.Exit);
        saves.Settle();
        string[] before = saves.Bytes();
        RunPublication good = saves.Session.Publication;
        InventoryItem[] stash = [.. good.Inventory.InStash.Take(count: 2)];
        saves.Session.Publication = SaveJobTests.With(root: good, items: good.Inventory.Items.Replace(
                oldValue: stash[1], newValue: stash[1] with { Location = stash[0].Location }));
        var bench = new RunExitBench(saves: saves);
        bench.Exit.Ask(target: ExitTarget.Quit, saves: true);
        bench.Settle();
        (bench.Exit.State, bench.Exit.Reason).ShouldBe(expected: (ExitState.Failed, SaveReason.Changed));
        saves.Bytes().ShouldBe(expected: before);
        bench.Calls.ShouldBe(expected: ["save"]);
        saves.Session.Publication = good;
        bench.Exit.Retry();
        bench.Settle();
        (bench.Exit.State, bench.ExitFiles).ShouldBe(expected: (ExitState.Leaving, 1));
        saves.Names().ShouldBe(expected: ["00000002-exit.kzsave"]);
    }

    /// <summary>
    /// The camp falls while the exit save is written or waits. The file that was begun is a complete save from before
    /// the defeat, and a save that waits gives none (D-08).
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Defeat_WhileTheExitSaveRunsOrWaits_LeavesOnlyWhatWasBegun(bool waits)
    {
        using var saves = new SaveServiceBench(session: CampRolesTests.Camp());
        if (waits)
        {
            saves.Save();
        }

        var bench = new RunExitBench(saves: saves);
        bench.Exit.Ask(target: ExitTarget.Menu, saves: true);
        CampDefeatTests.Batter(session: saves.Session, health: 0);
        saves.Session.Ended.ShouldBeTrue();
        bench.Exit.Defeat();
        bench.Settle();
        bench.Frames(count: 3);
        saves.Work.ShouldBeEmpty();
        saves.Names().ShouldBe(expected: [waits ? "00000001-manual.kzsave" : "00000001-exit.kzsave"]);
        saves.Service.Report.Last.ShouldNotBeNull().Loadable.ShouldBeTrue();
        (bench.Exit.State, saves.Service.Saving).ShouldBe(expected: (ExitState.Idle, false));
        bench.Calls.ShouldBe(expected: ["save"]);
    }

    /// <summary>
    /// The window closes after a complete file and after the goodbye, and nothing takes input until the end. A second
    /// close request asks for no second save.
    /// </summary>
    [Fact]
    public void Quit_AskedTwice_SavesOnceAndHoldsTheInput()
    {
        var bench = new RunExitBench();
        bench.Exit.Ask(target: ExitTarget.Quit, saves: true);
        List<bool> held = [];
        for (int frame = 0; frame < 30; frame++)
        {
            bench.Exit.Ask(target: ExitTarget.Quit, saves: frame < 10);
            held.Add(item: bench.Exit.HoldsInput);
            if (frame == 10)
            {
                bench.Ended.Single()(obj: SaveReason.None);
            }

            bench.Closed = frame >= 20;
            bench.Exit.Step();
            bench.Calls.ShouldBe(expected: frame switch
            {
                < 10 => ["save"],
                < 20 => ["save", "close"],
                _ => ["save", "close", "arrive Quit"],
            });
            held.Add(item: bench.Exit.HoldsInput);
            if (frame == 20)
            {
                break;
            }
        }

        held.ShouldAllBe(elementPredicate: hold => hold);
        bench.Exit.State.ShouldBe(expected: ExitState.Done);
    }

    /// <summary>
    /// In the menus, on the defeat screen and for a guest the game ends without a save. A session that still says
    /// goodbye gets its time first.
    /// </summary>
    [Fact]
    public void Quit_NothingToSave_WaitsOnlyForTheGoodbye()
    {
        var bench = new RunExitBench();
        bench.Exit.Ask(target: ExitTarget.Quit, saves: false);
        (bench.Exit.State, bench.Exit.HoldsInput).ShouldBe(expected: (ExitState.Leaving, true));
        bench.Frames(count: 20);
        bench.Calls.ShouldBe(expected: ["close"]);
        bench.Closed = true;
        bench.Exit.Step();
        bench.Calls.ShouldBe(expected: ["close", "arrive Quit"]);
        bench.Exit.HoldsInput.ShouldBeTrue();
    }

    /// <summary>
    /// The one request that changes something on the way: the window closes while the session before a new run or the
    /// Load screen still closes. Nothing is left to save, so the game ends instead. The same is true while the exit
    /// save runs. While the choices show, the target stays.
    /// </summary>
    [Theory]
    [InlineData(ExitTarget.NewRun)]
    [InlineData(ExitTarget.Load)]
    public void Quit_OnTheWayToAnotherScreen_EndsTheGameInstead(object target)
    {
        var bench = new RunExitBench();
        bench.Exit.Ask(target: (ExitTarget)target, saves: false);
        bench.Exit.Ask(target: ExitTarget.Quit, saves: true);
        (bench.Exit.State, bench.Exit.Target).ShouldBe(expected: (ExitState.Leaving, ExitTarget.Quit));
        bench.Closed = true;
        bench.Frames(count: 3);
        bench.Calls.ShouldBe(expected: ["close", "arrive Quit"]);
    }

    /// <summary>
    /// The window closes while the game saves on the way to another screen. The save is the same one, and the game ends
    /// after it. When it fails, the choices show, and Leave without saving ends the game too.
    /// </summary>
    [Theory]
    [InlineData(ExitTarget.Menu, false)]
    [InlineData(ExitTarget.Menu, true)]
    [InlineData(ExitTarget.NewRun, false)]
    [InlineData(ExitTarget.Load, false)]
    public void Quit_WhileTheExitSaveRuns_EndsTheGameAfterIt(object target, bool fails)
    {
        using var subject = new RunExitRoom();
        subject.Frame(elapsed: 100);
        if (fails)
        {
            subject.Saves.Fail(error: new IOException(message: "injected"));
        }

        subject.Exit.Ask(target: (ExitTarget)target, saves: true);
        subject.Frame(elapsed: 100);
        subject.Exit.Ask(target: ExitTarget.Quit, saves: true);
        subject.Exit.Ask(target: ExitTarget.Menu, saves: true);
        (subject.Exit.State, subject.Exit.Target).ShouldBe(expected: (ExitState.Saving, ExitTarget.Quit));
        subject.Frame(elapsed: 100, works: true);
        if (fails)
        {
            (subject.Exit.State, subject.Exit.Target).ShouldBe(expected: (ExitState.Failed, ExitTarget.Quit));
            subject.Exit.LeaveUnsaved();
        }

        subject.Frame(elapsed: 100);
        subject.Arrived.ShouldBe(expected: [ExitTarget.Quit]);
        subject.Saves.Names().ShouldBe(expected: fails ? [] : ["00000001-exit.kzsave"]);
        subject.Closed.Count.ShouldBe(expected: 1);
    }

    /// <summary>
    /// Another save of the run is still being written when the player leaves without one. Only the end of the game
    /// waits for it.
    /// </summary>
    [Theory]
    [InlineData(ExitTarget.NewRun)]
    [InlineData(ExitTarget.Load)]
    [InlineData(ExitTarget.Quit)]
    public void Leave_AnotherSaveStillRuns_OnlyTheEndOfTheGameWaits(object target)
    {
        bool waits = target is ExitTarget.Quit;
        using var subject = new RunExitRoom();
        subject.Frame(elapsed: 100);
        subject.Saves.Service.Save(session: subject.Saves.Session, run: subject.Run, kind: SaveKind.Dawn)
                .ShouldBe(expected: SaveAnswer.Started);
        subject.Exit.Ask(target: (ExitTarget)target, saves: false);
        for (int frame = 0; frame < 20; frame++)
        {
            subject.Frame(elapsed: 100);
        }

        subject.Settled.ShouldBeTrue();
        subject.Arrived.Count.ShouldBe(expected: waits ? 0 : 1);
        subject.Frame(elapsed: 100, works: true);
        subject.Arrived.ShouldBe(expected: [(ExitTarget)target]);
        subject.Saves.Names().ShouldBe(expected: ["00000001-dawn.kzsave"]);
    }

    /// <summary>Without a session or without an own run nothing is asked, and the answer says so.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Through_NoRun_IsRefused(bool session)
    {
        using var saves = new SaveServiceBench();
        RunExit.Through(saves: saves.Service, session: () => session ? saves.Session : null,
                run: () => session ? null : saves.Run)(arg: _ => throw new IOException(message: "a result"))
                .ShouldBe(expected: SaveAnswer.Refused);
        (saves.Service.Saving, saves.Work.Count).ShouldBe(expected: (false, 0));
        RunExit.Through(saves: saves.Service, session: () => saves.Session, run: () => saves.Run)(arg: _ => { })
                .ShouldBe(expected: SaveAnswer.Started);
        saves.Service.Report.Kind.ShouldBe(expected: SaveKind.Exit);
    }
}
