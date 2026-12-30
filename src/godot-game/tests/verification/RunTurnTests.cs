using System;
using System.Collections.Generic;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Setup;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a world whose every step fails keeps nobody in the game (U-67): the saves and the way out go on, and
/// the error still comes out. The room uses the order of a frame of the game.
/// </summary>
[Trait("Tier", "1")]
public sealed class RunTurnTests
{
    /// <summary>
    /// Each step of the world fails. The player leaves to the menu, quits in the menu of the run, or closes the window
    /// twice while a guest is there. The exit save has the last state that the world published, and the player arrives.
    /// </summary>
    [Theory]
    [InlineData("leave")]
    [InlineData("quit")]
    [InlineData("window")]
    public void Step_FailsInEachFrame_ThePlayerStillLeaves(string way)
    {
        ExitTarget target = way is "leave" ? ExitTarget.Menu : ExitTarget.Quit;
        using var subject = new RunExitRoom();
        FoundationCoordinator? guest = way is "window" ? subject.Room.Join(sender: 2) : null;
        subject.Frame(elapsed: 100);
        List<string> errors = Broken(subject: subject, frames: 3);
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: subject.Room.Host);
        byte[] last = SaveStoreTests.Pinned(session: session).ToBody();

        subject.Exit.Ask(target: target, saves: true);
        errors.AddRange(collection: Broken(subject: subject, frames: 2));
        subject.Exit.Ask(target: target, saves: true);
        subject.Exit.State.ShouldBe(expected: ExitState.Saving);
        errors.AddRange(collection: Broken(subject: subject, frames: 1, works: true));
        subject.Saves.Names().ShouldBe(expected: ["00000001-exit.kzsave"]);
        subject.Saves.Store.Read(entry: subject.Saves.Service.Report.Last.ShouldNotBeNull()).ToBody()
                .ShouldBe(expected: last);
        subject.Closed.Count.ShouldBe(expected: 1);
        for (int frame = 0; frame < 20 && subject.Arrived.Count == 0; frame++)
        {
            errors.AddRange(collection: Broken(subject: subject, frames: 1));
        }

        subject.Arrived.ShouldBe(expected: [target]);
        subject.Exit.State.ShouldBe(expected: ExitState.Done);
        if (guest is not null)
        {
            subject.Room.Send(sender: 2, guest: guest);
            guest.End.Reason.ShouldBe(expected: SessionReason.HostEnded);
        }

        errors.Count.ShouldBe(expected: 1, customMessage: "the same error is told once and not in each frame");
    }

    /// <summary>The exit save fails too. The player gets the three choices and can leave without saving.</summary>
    [Fact]
    public void Step_FailsAndTheSaveFails_TheChoicesWork()
    {
        using var subject = new RunExitRoom();
        subject.Frame(elapsed: 100);
        subject.Saves.Fail(error: new System.IO.IOException(message: "injected"));
        subject.Exit.Ask(target: ExitTarget.Menu, saves: true);
        _ = Broken(subject: subject, frames: 2, works: true, jobs: 1);
        subject.Exit.State.ShouldBe(expected: ExitState.Failed);
        subject.Exit.LeaveUnsaved();
        subject.Arrived.ShouldBe(expected: [ExitTarget.Menu]);
    }

    /// <summary>A manual save that was asked for gets its result, although the world stands still.</summary>
    [Fact]
    public void Step_Fails_AManualSaveEnds()
    {
        using var subject = new RunExitRoom();
        subject.Frame(elapsed: 100);
        _ = Broken(subject: subject, frames: 1);
        subject.Saves.Service.Save(session: SurvivorsPublicationTests.Session(coordinator: subject.Room.Host),
                run: subject.Run, kind: Core.Saves.SaveKind.Manual).ShouldBe(expected: SaveAnswer.Started);
        _ = Broken(subject: subject, frames: 1, works: true);
        (subject.Saves.Service.Saving, subject.Saves.Service.Report.Stage).ShouldBe(
                expected: (false, SaveStage.Done));
    }

    /// <summary>
    /// The error comes out of the frame in which it happened, and a frame without an error tells nothing. Another error
    /// is told too, and so is the same one in the next run.
    /// </summary>
    [Fact]
    public void Raise_EachErrorOfARun_IsToldOnce()
    {
        using var subject = new RunExitRoom();
        subject.Frame(elapsed: 100);
        Broken(subject: subject, frames: 5).ShouldBe(expected: [nameof(OverflowException)]);
        subject.Frame(elapsed: 100);
        Broken(subject: subject, frames: 5).ShouldBeEmpty();
        _ = Should.Throw<ArgumentOutOfRangeException>(actual: () => subject.Frame(elapsed: -1));
        subject.Frame(elapsed: -1);
        subject.Room.Time += 100;
        subject.Exit.Ask(target: ExitTarget.Menu, saves: false);
        subject.StartAlone(runId: "fedcba9876543210fedcba9876543210");
        subject.Frame(elapsed: 100);
        Broken(subject: subject, frames: 5).ShouldBe(expected: [nameof(OverflowException)]);
    }

    /// <summary>
    /// A run was saved 5 ms before a dawn. The first frame after its load goes over this dawn and writes its autosave,
    /// once. A run that was saved right at a dawn writes none before its next one.
    /// </summary>
    [Theory]
    [InlineData(-5, 1)]
    [InlineData(0, 0)]
    public void Step_FirstFrameAfterALoad_SavesItsDawn(int fromDawn, int saves)
    {
        using var bench = new SaveServiceBench(session: SaveServiceBench.ShortDays());
        bench.Session.Step(elapsedMilliseconds: SaveServiceBench.DayLength + fromDawn);
        var host = new FoundationCoordinator(playerId: "host", label: "Host");
        host.Resume(host: false, port: 0, saved: SaveStoreTests.Pinned(session: bench.Session));
        var turn = new RunTurn(runtime: new FoundationRuntimeState(), saves: bench.Service, exit: new RunExit(
                save: _ => SaveAnswer.Refused, close: () => { }, closed: () => true, arrive: _ => { }));
        for (int frame = 0; frame < 20; frame++)
        {
            turn.Step(coordinator: host, closing: null, run: bench.Run, elapsed: 16);
            turn.Raise();
        }

        bench.Work.Count.ShouldBe(expected: saves);
        while (bench.Work.TryDequeue(result: out Action? job))
        {
            job();
        }

        turn.Step(coordinator: host, closing: null, run: bench.Run, elapsed: 16);
        bench.Names().ShouldBe(expected: saves > 0 ? ["00000001-dawn.kzsave"] : []);
        if (saves > 0)
        {
            SaveStoreTests.RunId.ShouldBe(expected: bench.Service.Report.Last?.RunId);
            bench.Service.Report.Last?.Header?.Day.ShouldBe(expected: 2);
        }
    }

    /// <summary>
    /// Goes on by some frames whose step of the world fails, and gives the kinds of the errors that came out. With
    /// <paramref name="works"/> the worker of the saves does a job in each of the first <paramref name="jobs"/> frames.
    /// </summary>
    private static List<string> Broken(RunExitRoom subject, int frames, bool works = false, int jobs = int.MaxValue)
    {
        List<string> errors = [];
        for (int frame = 0; frame < frames; frame++)
        {
            try
            {
                subject.Frame(elapsed: 100, works: works && frame < jobs, broken: true);
            }
            catch (OverflowException error)
            {
                errors.Add(item: error.GetType().Name);
            }
        }

        return errors;
    }
}
