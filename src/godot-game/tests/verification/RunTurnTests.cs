using System;
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>
    /// The world stands still. After two seconds the host reads it, for as long as it lasts: the first good step takes
    /// it away, and the next failures start their own two seconds. The host goes to the menu with the good saves still
    /// there. A step that fails once, or for less than that, tells nothing.
    /// </summary>
    [Fact]
    public void Step_FailsForTwoSeconds_IsRead()
    {
        using var subject = new RunExitRoom();
        subject.Frame(elapsed: 100);
        subject.Saves.Service.Save(session: SurvivorsPublicationTests.Session(coordinator: subject.Room.Host),
                run: subject.Run, kind: Core.Saves.SaveKind.Manual).ShouldBe(expected: SaveAnswer.Started);
        subject.Frame(elapsed: 100, works: true);
        for (int round = 0; round < 3; round++)
        {
            StandsStill(subject: subject, seconds: 1.9);
            subject.Turn.Stopped.ShouldBeFalse();
            subject.Frame(elapsed: 100);
        }

        StandsStill(subject: subject, seconds: 2.1);
        subject.Turn.Stopped.ShouldBeTrue();
        subject.Frame(elapsed: 100);
        subject.Turn.Stopped.ShouldBeFalse(customMessage: "the world goes on");
        StandsStill(subject: subject, seconds: 1.9);
        subject.Turn.Stopped.ShouldBeFalse();
        StandsStill(subject: subject, seconds: 0.2);
        subject.Turn.Stopped.ShouldBeTrue();
        subject.Exit.Ask(target: ExitTarget.Menu, saves: true);
        _ = Broken(subject: subject, frames: 1);
        _ = Broken(subject: subject, frames: 1, works: true);
        subject.Arrived.ShouldBe(expected: [ExitTarget.Menu]);
        subject.Saves.Names().ShouldBe(expected: ["00000001-manual.kzsave", "00000002-exit.kzsave"],
                ignoreOrder: true);
        subject.Frame(elapsed: 100);
        subject.Turn.Stopped.ShouldBeFalse(customMessage: "the menu has no world");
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
            bench.Service.Report.Last.ShouldNotBeNull().Header.ShouldNotBeNull().Day.ShouldBe(expected: 2);
        }
    }

    /// <summary>
    /// The session that says goodbye fails in each frame, or its farewell cannot be sent. The player arrives all the
    /// same, no later than after the time that a host waits for its guests. The error comes out once.
    /// </summary>
    [Theory]
    [InlineData("poll")]
    [InlineData("end")]
    public void Step_ClosingFailsInEachFrame_ThePlayerArrives(string part)
    {
        foreach (ExitTarget target in new[] { ExitTarget.Menu, ExitTarget.Quit, ExitTarget.Load })
        {
            using var subject = new RunExitRoom();
            _ = subject.Room.Join(sender: 2);
            _ = subject.Room.Join(sender: 3);
            subject.Frame(elapsed: 100);
            subject.Room.HostPort.Broken = part is "end" ? part : null;
            subject.Exit.Ask(target: target, saves: true);
            List<string> errors = Failing(subject: subject, frames: 1, works: true);
            subject.Closed.Count.ShouldBe(expected: 1);
            subject.Room.HostPort.Broken = part;
            errors.AddRange(collection: Failing(subject: subject, frames: 17));
            subject.Arrived.ShouldBe(expected: [target]);
            (subject.Settled, subject.Room.HostPort.CloseCount).ShouldBe(expected: (true, 1));
            errors.ShouldBe(expected: ["ENET_ERROR:Failed"], customMessage: part + " " + target);
        }
    }

    /// <summary>
    /// An old session fails in each frame while it closes. The player has left the next run too, and the one after it
    /// has a broken world. Nothing keeps him, and both errors come out.
    /// </summary>
    [Fact]
    public void Step_OldSessionFails_TheNextRunsCanBeLeft()
    {
        using var subject = new RunExitRoom();
        _ = subject.Room.Join(sender: 2);
        subject.Frame(elapsed: 100);
        subject.Exit.Ask(target: ExitTarget.Menu, saves: false);
        subject.Room.HostPort.Broken = "poll";
        List<string> errors = [];
        foreach (string run in new[] { "fedcba9876543210fedcba9876543210", "00112233445566778899aabbccddeeff" })
        {
            subject.StartAlone(runId: run);
            errors.AddRange(collection: Failing(subject: subject, frames: 1));
            errors.AddRange(collection: Failing(subject: subject, frames: 1, broken: run[0] is '0'));
            subject.Exit.Ask(target: ExitTarget.Menu, saves: true);
            errors.AddRange(collection: Failing(subject: subject, frames: 3, works: true));
        }

        subject.Arrived.Count.ShouldBe(expected: 3);
        subject.Settled.ShouldBeFalse(customMessage: "the first session still waits for its guest");
        errors.AddRange(collection: Failing(subject: subject, frames: 16));
        subject.Settled.ShouldBeTrue();
        errors.Count.ShouldBe(expected: 2, customMessage: string.Join(separator: " | ", values: errors));
        errors[0].ShouldBe(expected: "ENET_ERROR:Failed");
    }

    /// <summary>
    /// Goes on by some frames and gives the text of every error that came out of them. With <paramref name="works"/>
    /// the worker of the saves does its jobs.
    /// </summary>
    private static List<string> Failing(RunExitRoom subject, int frames, bool works = false, bool broken = false)
    {
        List<string> errors = [];
        for (int frame = 0; frame < frames; frame++)
        {
            try
            {
                subject.Frame(elapsed: 100, works: works && subject.Saves.Work.Count > 0,
                        broken: broken);
            }
            catch (AggregateException several)
            {
                errors.AddRange(collection: several.InnerExceptions.Select(selector: error => error.Message));
            }
            catch (Exception error) when (error is InvalidOperationException or OverflowException)
            {
                errors.Add(item: error.Message);
            }
        }

        return errors;
    }

    /// <summary>The clock of the game goes on by 100 ms in each frame although the step of the world fails.</summary>
    private static void StandsStill(RunExitRoom subject, double seconds)
    {
        _ = Broken(subject: subject, frames: (int)Math.Round(a: seconds * 10));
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
