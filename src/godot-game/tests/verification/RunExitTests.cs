using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Saves;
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

    /// <summary>A second request changes nothing while the first one is on its way, whatever its target is.</summary>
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
                (bench.Exit.State, bench.Exit.Target).ShouldBe(expected: (ExitState.Saving, ExitTarget.NewRun));
                bench.Ended.Single()(obj: SaveReason.Space);
                bench.Exit.Step();
                bench.Exit.Ask(target: other, saves: saves);
                (bench.Exit.State, bench.Exit.Target, bench.Exit.Reason).ShouldBe(
                        expected: (ExitState.Failed, ExitTarget.NewRun, SaveReason.Space));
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
