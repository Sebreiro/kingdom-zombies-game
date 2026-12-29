using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Setup;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the order, the refusal, the failure and the life of the save jobs. The worker is a list, so a test decides
/// when a job runs.
/// </summary>
[Trait("Tier", "1")]
public sealed class SaveServiceTests
{
    /// <summary>The report says that the game saves before the worker did anything.</summary>
    [Fact]
    public void Save_Manual_ShowsAtOnce()
    {
        using var bench = new SaveServiceBench();
        (bench.Service.Saving, bench.Service.Report).ShouldBe(expected: (false, new SaveReport()));
        bench.Save().ShouldBe(expected: SaveAnswer.Started);
        bench.Service.Saving.ShouldBeTrue();
        bench.Service.Report.ShouldBe(expected: new SaveReport
        {
            Kind = SaveKind.Manual,
            Stage = SaveStage.Saving,
        });
        bench.Names().ShouldBeEmpty();
        bench.Work.Count.ShouldBe(expected: 1);
    }

    /// <summary>The run goes on for five seconds while the save waits. The file holds the press.</summary>
    [Fact]
    public void Save_WhileTheRunGoesOn_HoldsTheMomentOfThePress()
    {
        using var bench = new SaveServiceBench();
        byte[] moment = bench.Moment();
        long pressed = bench.Session.LocalWorld.elapsedMilliseconds;
        bench.Save();
        bench.Session.Step(elapsedMilliseconds: 5000);
        bench.Service.Report.Stage.ShouldBe(expected: SaveStage.Saving);
        bench.Settle();
        bench.Service.Saving.ShouldBeFalse();
        SaveReport report = bench.Service.Report;
        (report.Kind, report.Stage, report.Reason, report.Number).ShouldBe(expected:
                (SaveKind.Manual, SaveStage.Done, SaveReason.None, 1));
        bench.Service.Ended.ShouldBe(expected: report);
        SaveEntry last = report.Last.ShouldNotBeNull();
        (last.RunId, last.Sequence, last.Kind, last.SavedAt, last.Loadable).ShouldBe(expected:
                (SaveStoreTests.RunId, 1, SaveKind.Manual, 1_800_000_000, true));
        SaveHeader facts = last.Header.ShouldNotBeNull();
        (facts.Release, facts.RunName, facts.Day, facts.Night, facts.Victory).ShouldBe(expected:
                ("0.1.0", "Second summer", 1, false, false));
        bench.LastBody().ShouldBe(expected: moment);
        RunResume.Open(saved: bench.Store.Read(entry: last), sessionId: "again", playerId: "player", actorId: "actor",
                label: "Player").LocalWorld.elapsedMilliseconds.ShouldBe(expected: pressed);
        bench.Session.LocalWorld.elapsedMilliseconds.ShouldBe(expected: pressed + 5000);
        bench.Step();
        (bench.Service.Ended, bench.Service.Report).ShouldBe(expected: (null, report));
    }

    /// <summary>E-03: a second press before the first save ended is refused, and nothing is written for it.</summary>
    [Fact]
    public void Phase09_E003_SaveWhileSaving_IsRefused()
    {
        using var bench = new SaveServiceBench();
        List<SaveReason?> second = [];
        bench.Save();
        bench.Save(ended: second.Add).ShouldBe(expected: SaveAnswer.Busy);
        bench.Settle();
        bench.Step();
        bench.Work.ShouldBeEmpty();
        bench.Names().ShouldBe(expected: ["00000001-manual.kzsave"]);
        second.ShouldBeEmpty();
        bench.Save().ShouldBe(expected: SaveAnswer.Started);
        bench.Settle();
        bench.Service.Report.Number.ShouldBe(expected: 2);
        bench.Names().Length.ShouldBe(expected: 2);
    }

    /// <summary>
    /// A save fails: by an error of the disk, by the right to write, or by an error that nobody expected. The reason
    /// shows, all older files stay, and the next save works.
    /// </summary>
    [Theory]
    [InlineData("disk", SaveReason.Write)]
    [InlineData("access", SaveReason.Access)]
    [InlineData("unexpected", SaveReason.Write)]
    public void Save_Fault_KeepsEveryOlderFile(string fault, SaveReason reason)
    {
        using var bench = new SaveServiceBench();
        bench.Save();
        bench.Settle();
        SaveEntry last = bench.Service.Report.Last.ShouldNotBeNull();
        string[] before = bench.Bytes();
        bench.Fail(error: fault switch
        {
            "disk" => new IOException(message: "injected"),
            "access" => new UnauthorizedAccessException(message: "injected"),
            _ => new InvalidOperationException(message: "injected"),
        });
        List<SaveReason?> ended = [];
        bench.Save(ended: ended.Add);
        bench.Settle();
        bench.Service.Saving.ShouldBeFalse();
        bench.Service.Report.ShouldBe(expected: new SaveReport
        {
            Kind = SaveKind.Manual,
            Stage = SaveStage.Failed,
            Reason = reason,
            Number = 2,
            Last = last,
        });
        ended.ShouldBe(expected: [reason]);
        bench.Log.ShouldHaveSingleItem().ShouldContain(expected: "injected");
        bench.Bytes().ShouldBe(expected: before);
        bench.Fail(error: null);
        bench.Save();
        bench.Settle();
        bench.Service.Report.Stage.ShouldBe(expected: SaveStage.Done);
        bench.Names().Length.ShouldBe(expected: 2);
    }

    /// <summary>
    /// Two dawns during a save leave one waiting moment, the newer. The replaced one is told that it has no file.
    /// </summary>
    [Fact]
    public void Dawn_TwiceDuringASave_KeepsTheNewer()
    {
        using var bench = new SaveServiceBench();
        List<string> ended = [];
        bench.Save();
        bench.Save(kind: SaveKind.Dawn, ended: reason => ended.Add(item: "first " + reason))
                .ShouldBe(expected: SaveAnswer.Waiting);
        bench.Session.Step(elapsedMilliseconds: 1000);
        byte[] newer = bench.Moment();
        bench.Save(kind: SaveKind.Dawn, ended: reason => ended.Add(item: "second " + reason))
                .ShouldBe(expected: SaveAnswer.Waiting);
        bench.Session.Step(elapsedMilliseconds: 1000);
        ended.ShouldBeEmpty();
        bench.Settle();
        (bench.Service.Report.Kind, bench.Service.Report.Stage).ShouldBe(expected: (SaveKind.Dawn, SaveStage.Saving));
        ended.ShouldBe(expected: ["first "]);
        bench.Settle();
        ended.ShouldBe(expected: ["first ", "second None"]);
        bench.LastBody().ShouldBe(expected: newer);
        bench.Service.Saving.ShouldBeFalse();
        bench.Names().ShouldBe(expected: ["00000001-manual.kzsave", "00000002-dawn.kzsave"]);
    }

    /// <summary>
    /// D-05: the first step of a new day asks for one autosave by itself, with the state after that step. The day
    /// before and the steps after it ask for none.
    /// </summary>
    [Fact]
    public void Dawn_NewDay_SavesItsMomentOnce()
    {
        using var bench = new SaveServiceBench(session: SaveServiceBench.ShortDays());
        bench.Step();
        bench.Session.Step(elapsedMilliseconds: SaveServiceBench.DayLength - 100);
        bench.Step();
        bench.Work.ShouldBeEmpty();
        bench.Session.Step(elapsedMilliseconds: 200);
        byte[] dawn = bench.Moment();
        bench.Step();
        bench.Service.Report.ShouldBe(expected: new SaveReport { Kind = SaveKind.Dawn, Stage = SaveStage.Saving });
        bench.Session.Step(elapsedMilliseconds: 5000);
        bench.Settle();
        bench.Step();
        bench.Work.ShouldBeEmpty();
        bench.Names().ShouldBe(expected: ["00000001-dawn.kzsave"]);
        bench.LastBody().ShouldBe(expected: dawn);
        bench.Service.Report.Last?.Header?.Day.ShouldBe(expected: 2);
        RunResume.Open(saved: bench.Store.Read(entry: bench.Service.Report.Last.ShouldNotBeNull()),
                sessionId: "again", playerId: "player", actorId: "actor", label: "Player")
                .LocalWorld.elapsedMilliseconds.ShouldBe(expected: SaveServiceBench.DayLength + 100);
    }

    /// <summary>
    /// A step over several dawns gives one save. A store that always fails is asked once for each dawn.
    /// </summary>
    [Fact]
    public void Dawn_SeveralInOneStepOrAFailure_AsksOnce()
    {
        using var bench = new SaveServiceBench(session: SaveServiceBench.ShortDays());
        bench.Step();
        bench.Session.Step(elapsedMilliseconds: 3 * SaveServiceBench.DayLength);
        bench.Step();
        bench.Settle();
        bench.Step();
        bench.Work.ShouldBeEmpty();
        bench.Service.Report.Last?.Header?.Day.ShouldBe(expected: 4);
        bench.Fail(error: new IOException(message: "injected"));
        for (int dawn = 1; dawn <= 2; dawn++)
        {
            bench.Session.Step(elapsedMilliseconds: SaveServiceBench.DayLength);
            bench.Step();
            bench.Settle();
            for (int frame = 0; frame < 5; frame++)
            {
                bench.Step();
            }

            bench.Work.ShouldBeEmpty();
            bench.Service.Report.Stage.ShouldBe(expected: SaveStage.Failed);
            bench.Service.Report.Number.ShouldBe(expected: 1 + dawn);
        }

        bench.Names().ShouldBe(expected: ["00000001-dawn.kzsave"]);
    }

    /// <summary>
    /// A loaded run writes no autosave before its next dawn, also when it goes on in the very next step and its day is
    /// higher than that of the run before.
    /// </summary>
    [Fact]
    public void Dawn_LoadedRun_WaitsForItsNextDawn()
    {
        using var bench = new SaveServiceBench(session: SaveServiceBench.ShortDays());
        bench.Step();
        bench.Session.Step(elapsedMilliseconds: 3 * SaveServiceBench.DayLength);
        FoundationSession loaded = RunResume.Open(saved: SaveStoreTests.Pinned(session: bench.Session),
                sessionId: "again", playerId: "player", actorId: "actor", label: "Player");
        bench.Service.Step(session: loaded, run: bench.Run);
        loaded.Step(elapsedMilliseconds: SaveServiceBench.DayLength - 1000);
        bench.Service.Step(session: loaded, run: bench.Run);
        bench.Work.ShouldBeEmpty();
        loaded.Step(elapsedMilliseconds: 1000);
        bench.Service.Step(session: loaded, run: bench.Run);
        bench.Work.Count.ShouldBe(expected: 1);
    }

    /// <summary>A guest has no run of its own, and a run without the trigger has no autosave.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Dawn_GuestOrSwitchedOff_SavesNothing(bool guest)
    {
        using var bench = new SaveServiceBench(session: SaveServiceBench.ShortDays(saves: guest));
        OpenRun? run = guest ? null : bench.Run;
        for (int dawn = 0; dawn < 2; dawn++)
        {
            bench.Service.Step(session: bench.Session, run: run);
            bench.Session.Step(elapsedMilliseconds: SaveServiceBench.DayLength);
        }

        bench.Service.Step(session: bench.Session, run: run);
        (bench.Service.Saving, bench.Service.Report).ShouldBe(expected: (false, new SaveReport()));
        bench.Work.ShouldBeEmpty();
    }

    /// <summary>An exit save waits, and its content is of the moment in which the first save ended.</summary>
    [Fact]
    public void Exit_DuringASave_TakesTheNewestMoment()
    {
        using var bench = new SaveServiceBench();
        List<SaveReason?> ended = [];
        bench.Save();
        bench.Save(kind: SaveKind.Exit, ended: ended.Add).ShouldBe(expected: SaveAnswer.Waiting);
        bench.Session.Step(elapsedMilliseconds: 1000);
        byte[] newest = bench.Moment();
        bench.Settle();
        bench.Session.Step(elapsedMilliseconds: 1000);
        (bench.Service.Report.Kind, bench.Service.Report.Stage, bench.Service.Report.Number).ShouldBe(expected:
                (SaveKind.Exit, SaveStage.Saving, 1));
        bench.Service.Ended.ShouldNotBeNull().Kind.ShouldBe(expected: SaveKind.Manual);
        ended.ShouldBeEmpty();
        bench.Settle();
        ended.ShouldBe(expected: [SaveReason.None]);
        bench.LastBody().ShouldBe(expected: newest);
        bench.Step();
        ended.Count.ShouldBe(expected: 1);
    }

    /// <summary>The exit save goes before the dawn save. When it is done, no autosave appears any more.</summary>
    [Fact]
    public void Exit_Done_DropsTheWaitingDawn()
    {
        using var bench = new SaveServiceBench();
        List<SaveReason?> dawn = [];
        bench.Save();
        bench.Save(kind: SaveKind.Dawn, ended: dawn.Add);
        bench.Save(kind: SaveKind.Exit);
        bench.Settle();
        bench.Service.Report.Kind.ShouldBe(expected: SaveKind.Exit);
        bench.Settle();
        bench.Service.Saving.ShouldBeFalse();
        (bench.Service.Report.Kind, bench.Service.Report.Stage).ShouldBe(expected: (SaveKind.Exit, SaveStage.Done));
        dawn.ShouldBe(expected: [null]);
        bench.Step();
        bench.Work.ShouldBeEmpty();
        bench.Names().ShouldBe(expected: ["00000001-manual.kzsave", "00000002-exit.kzsave"]);
    }

    /// <summary>
    /// The exit save fails, so the dawn save is written next. The reason comes in the step in which the report changes
    /// to the dawn save, and never again. An exit save that is asked again waits behind it, also when it is asked in
    /// the answer itself.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Exit_Failed_WritesTheDawnFirst(bool atOnce)
    {
        using var bench = new SaveServiceBench();
        List<SaveReason?> first = [];
        List<SaveReason?> again = [];
        void Ask()
        {
            bench.Save(kind: SaveKind.Exit, ended: again.Add).ShouldBe(expected: SaveAnswer.Waiting);
        }

        bench.Save();
        bench.Save(kind: SaveKind.Dawn);
        bench.Save(kind: SaveKind.Exit, ended: reason =>
        {
            first.Add(item: reason);
            if (atOnce)
            {
                Ask();
            }
        });
        bench.Settle();
        bench.Fail(error: new IOException(message: "injected"));
        bench.Settle();
        first.ShouldBe(expected: [SaveReason.Write]);
        (bench.Service.Report.Kind, bench.Service.Report.Stage).ShouldBe(expected: (SaveKind.Dawn, SaveStage.Saving));
        SaveReport failed = bench.Service.Ended.ShouldNotBeNull();
        (failed.Kind, failed.Stage, failed.Reason, failed.Number).ShouldBe(expected:
                (SaveKind.Exit, SaveStage.Failed, SaveReason.Write, 2));
        if (!atOnce)
        {
            Ask();
        }

        bench.Fail(error: null);
        bench.Settle();
        (bench.Service.Report.Kind, bench.Service.Report.Stage).ShouldBe(expected: (SaveKind.Exit, SaveStage.Saving));
        again.ShouldBeEmpty();
        bench.Settle();
        again.ShouldBe(expected: [SaveReason.None]);
        first.Count.ShouldBe(expected: 1);
        bench.Names().ShouldBe(expected: ["00000001-manual.kzsave", "00000002-dawn.kzsave", "00000003-exit.kzsave"]);
    }

    /// <summary>The end of a failed manual save is told for one step, although the next save already shows.</summary>
    [Fact]
    public void Ended_NextSaveStarts_StillNamesTheFirst()
    {
        using var bench = new SaveServiceBench();
        bench.Fail(error: new IOException(message: "injected"));
        bench.Save();
        bench.Save(kind: SaveKind.Dawn);
        bench.Settle();
        SaveReport ended = bench.Service.Ended.ShouldNotBeNull();
        (ended.Kind, ended.Stage, ended.Reason).ShouldBe(expected:
                (SaveKind.Manual, SaveStage.Failed, SaveReason.Write));
        (bench.Service.Report.Kind, bench.Service.Report.Stage).ShouldBe(expected: (SaveKind.Dawn, SaveStage.Saving));
        bench.Step();
        bench.Service.Ended.ShouldBeNull();
    }

    /// <summary>The run ends while its exit save waits: no file, no failure, and one answer without a reason.</summary>
    [Fact]
    public void Exit_RunEndsFirst_GivesNoFile()
    {
        using var bench = new SaveServiceBench();
        List<SaveReason?> ended = [];
        bench.Save();
        bench.Save(kind: SaveKind.Exit, ended: ended.Add);
        bench.Session.Close();
        bench.Settle();
        ended.ShouldBe(expected: [null]);
        bench.Service.Saving.ShouldBeFalse();
        (bench.Service.Report.Kind, bench.Service.Report.Stage, bench.Service.Report.Number).ShouldBe(expected:
                (SaveKind.Manual, SaveStage.Done, 1));
        bench.Step();
        ended.Count.ShouldBe(expected: 1);
        bench.Names().ShouldBe(expected: ["00000001-manual.kzsave"]);
    }

    /// <summary>D-08: a run that is closed or lost is never saved, whoever asks.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Save_ClosedOrLostRun_IsRefused(bool lost)
    {
        using var bench = new SaveServiceBench();
        FoundationSession session = lost ? CampRolesTests.Camp() : bench.Session;
        if (lost)
        {
            CampDefeatTests.Batter(session: session, health: 0);
            session.Ended.ShouldBeTrue();
        }
        else
        {
            session.Close();
        }

        List<SaveReason?> ended = [];
        foreach (SaveKind kind in Enum.GetValues<SaveKind>())
        {
            bench.Service.Save(session: session, run: bench.Run, kind: kind, ended: ended.Add)
                    .ShouldBe(expected: SaveAnswer.Refused);
        }

        bench.Service.Step(session: session, run: bench.Run);
        bench.Service.Saving.ShouldBeFalse();
        bench.Service.Report.Stage.ShouldBe(expected: SaveStage.Idle);
        ended.ShouldBeEmpty();
        bench.Work.ShouldBeEmpty();
        bench.Names().ShouldBeEmpty();
    }

    /// <summary>
    /// The player starts another run while a save of the first one runs. The new run shows nothing of it, and who asked
    /// for the save still gets its answer.
    /// </summary>
    [Fact]
    public void Step_OtherRun_ShowsNothingOfTheFirst()
    {
        using var bench = new SaveServiceBench();
        bench.Save();
        bench.Settle();
        List<SaveReason?> ended = [];
        bench.Save(ended: ended.Add);
        bench.Run = bench.Run with { RunId = "fedcba9876543210fedcba9876543210" };
        bench.Step();
        bench.Service.Report.ShouldBe(expected: new SaveReport { Number = 1 });
        bench.Settle();
        bench.Service.Report.ShouldBe(expected: new SaveReport { Number = 1 });
        (bench.Service.Ended, bench.Service.Saving).ShouldBe(expected: (null, false));
        ended.ShouldBe(expected: [SaveReason.None]);
        bench.Names().Length.ShouldBe(expected: 2);
    }

    /// <summary>
    /// A loaded run has its loaded save as the last good one, until it saves again. Another run has nothing of it, and
    /// a load that failed changes nothing.
    /// </summary>
    [Fact]
    public void Load_RunGoesOn_LoadedSaveIsTheLastGoodOne()
    {
        using var bench = new SaveServiceBench();
        bench.Save();
        bench.Settle();
        bench.Save();
        bench.Settle();
        SaveEntry newest = bench.Service.Report.Last.ShouldNotBeNull();
        SaveEntry loaded = bench.Store.List().Runs[0].Saves.Single(predicate: save => save.Sequence == 1);
        bench.Service.Step(session: null, run: null);
        bench.Service.Load(entry: loaded, done: (_, reason, _) => reason.ShouldBe(expected: SaveReason.None));
        bench.Work.Dequeue()();
        bench.Service.Load(entry: newest with { Sequence = 9 },
                done: (_, reason, _) => reason.ShouldNotBe(expected: SaveReason.None));
        bench.Service.Step(session: null, run: null);
        bench.Work.Dequeue()();
        bench.Service.Step(session: null, run: null);
        bench.Service.Report.ShouldBe(expected: new SaveReport { Number = 2 });
        bench.Step();
        bench.Service.Report.ShouldBe(expected: new SaveReport { Number = 2, Last = loaded });
        bench.Fail(error: new IOException(message: "injected"));
        bench.Save(kind: SaveKind.Exit);
        bench.Settle();
        (bench.Service.Report.Stage, bench.Service.Report.Last).ShouldBe(expected: (SaveStage.Failed, loaded));
        bench.Run = bench.Run with { RunId = "fedcba9876543210fedcba9876543210" };
        bench.Step();
        bench.Service.Report.Last.ShouldBeNull();
    }

    /// <summary>N-01: the menu of the host shows two addresses while the game saves. The file has neither.</summary>
    [Fact]
    public void Save_WhileTheHostReadsItsAddresses_KeepsThemOut()
    {
        using var bench = new SaveServiceBench();
        string[] addresses = [.. RunAdvert.Addresses(all: ["192.168.1.20", "10.0.0.5"])];
        addresses.Length.ShouldBe(expected: 2);
        bench.Run = bench.Named(name: "LAN run") with { Hosted = true };
        bench.Save();
        var facts = new RunMenuFacts
        {
            Copy = FoundationCampCopy.Parse(catalog: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                    path2: "src/godot-game/game/content/text/en.json")), catalogId: "TXT-01"),
            Save = bench.Service.Report,
            Seen = 0,
            Name = bench.Run.Name,
            Address = RunAdvert.Reachable(all: addresses, port: 47778),
            Profile = null,
        };
        string shown = RunMenuCopy.HostNote(facts: facts);
        bench.Settle();
        byte[] file = File.ReadAllBytes(path: Path.Combine(path1: bench.Folder, path2: SaveStoreTests.RunId,
                path3: bench.Names()[0]));
        (JsonObject header, byte[] packed) = SaveFileTests.Parts(file: file);
        string content = header.ToJsonString() + Encoding.UTF8.GetString(bytes: SaveFileTests.Unpacked(
                packed: packed));
        content.ShouldContain(expected: "LAN run");
        foreach (string address in addresses)
        {
            shown.ShouldContain(expected: address);
            content.Contains(value: address, comparisonType: StringComparison.Ordinal).ShouldBeFalse();
        }
    }

    /// <summary>The worker of the game writes the file. The test looks for the result with a limit.</summary>
    [Fact]
    public void Save_OwnWorker_Ends()
    {
        using var bench = new SaveServiceBench();
        var service = new SaveService(store: bench.Store, release: "0.1.0", unixSeconds: () => 1_800_000_000);
        service.Save(session: bench.Session, run: bench.Run, kind: SaveKind.Manual).ShouldBe(
                expected: SaveAnswer.Started);
        SpinWait.SpinUntil(condition: () =>
        {
            service.Step(session: bench.Session, run: bench.Run);
            return !service.Saving;
        }, timeout: TimeSpan.FromSeconds(seconds: 30)).ShouldBeTrue();
        service.Report.Stage.ShouldBe(expected: SaveStage.Done);
        bench.Names().ShouldBe(expected: ["00000001-manual.kzsave"]);
    }
}
