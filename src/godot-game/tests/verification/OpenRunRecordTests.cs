using System;
using System.Collections.Generic;
using System.IO;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Setup;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the record of an open run with real files: who leaves it behind, who deletes it, and when the main menu
/// offers the last save. A killed game is one whose handle closes without any other step.
/// </summary>
[Trait("Tier", "1")]
public sealed class OpenRunRecordTests : IDisposable
{
    /// <summary>Lets go of every record and deletes the folder.</summary>
    public void Dispose()
    {
        foreach (IDisposable held in _held)
        {
            held.Dispose();
        }

        if (Directory.Exists(path: _root))
        {
            Directory.Delete(path: _root, recursive: true);
        }
    }

    /// <summary>
    /// The end of a process closes its files and does nothing else. The record tells the run and its mode.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Record_Kill_LeavesIt(bool hosted)
    {
        OpenRunRecord record = Record();
        record.Left().ShouldBeNull();
        record.Open(run: Run(hosted: hosted));
        (record.Held, record.Left()).ShouldBe(expected: (true, null));
        record.Dispose();
        Record().Left().ShouldBe(expected: (_id, hosted));
        File.ReadAllText(path: Stored).ShouldBe(expected: "{\"schema\":1,\"runId\":\"" + _id + "\",\"hosted\":"
                + (hosted ? "true" : "false") + "}");
    }

    /// <summary>
    /// A second copy of the game with the same profile sees a record in use. It says nothing and takes nothing.
    /// </summary>
    [Fact]
    public void Record_SecondCopy_SaysNothing()
    {
        OpenRunRecord first = Record();
        first.Open(run: Run());
        OpenRunRecord second = Record();
        second.Left().ShouldBeNull();
        second.Open(run: Run(id: "b"));
        second.Held.ShouldBeFalse();
        second.Close();
        File.Exists(path: Stored).ShouldBeTrue();
        first.Dispose();
        Record().Left().ShouldBe(expected: (_id, false));
    }

    /// <summary>A file with any other form says nothing.</summary>
    [Fact]
    public void Record_Broken_SaysNothing()
    {
        string good = "{\"schema\":1,\"runId\":\"" + _id + "\",\"hosted\":true}";
        Write(text: good);
        Record().Left().ShouldBe(expected: (_id, true));
        string[] texts =
        [
            "", good[..^5], "null", "[]", "7", "{}",
            good.Replace(oldValue: "schema\":1", newValue: "schema\":2"),
            good.Replace(oldValue: _id, newValue: _id[..^1]),
            good.Replace(oldValue: _id, newValue: _id.ToUpperInvariant()),
            good.Replace(oldValue: _id, newValue: "../" + _id[3..]),
            good.Replace(oldValue: _id, newValue: "\\ud800" + _id[1..]),
            good.Replace(oldValue: "\"" + _id + "\"", newValue: "3"),
            good.Replace(oldValue: "true", newValue: "1"),
            good + new string(c: ' ', count: OpenRunRecord.MaximumBytes),
            new(c: 'a', count: 5_000_000),
        ];
        foreach (string broken in texts)
        {
            Write(text: broken);
            Record().Left().ShouldBeNull(customMessage: broken[..Math.Min(val1: broken.Length, val2: 80)]);
        }
    }

    /// <summary>A disk that refuses gives no record, and the run goes on.</summary>
    [Fact]
    public void Record_DiskRefuses_RunGoesOn()
    {
        _ = Directory.CreateDirectory(path: Stored);
        OpenRunRecord record = Record();
        record.Open(run: Run());
        (record.Held, record.Left()).ShouldBe(expected: (false, null));
        record.Close();
        Directory.Delete(path: Stored);
        File.WriteAllText(path: Path.Combine(path1: _root, path2: "file"), contents: "");
        var nowhere = new OpenRunRecord(directory: Path.Combine(path1: _root, path2: "file"));
        nowhere.Open(run: Run());
        nowhere.Close();
        (nowhere.Held, nowhere.Left()).ShouldBe(expected: (false, null));
    }

    /// <summary>
    /// A full disk lets the game make the file and refuses its bytes. A stream with a buffer tries them again at its
    /// end and fails a second time. The run goes on without a record, and the next one can have one.
    /// </summary>
    [Fact]
    public void Record_DiskIsFull_RunGoesOn()
    {
        var full = new OpenRunRecord(directory: _root, create: path => new FullStream(path: path));
        full.Open(run: Run());
        (full.Held, full.Left()).ShouldBe(expected: (false, null));
        OpenRunRecord record = Record();
        record.Open(run: Run());
        record.Held.ShouldBeTrue();
    }

    /// <summary>
    /// Every way out that the player chose, and a defeat, leaves no record. The record is gone after the exit save and
    /// not before it. The button of the window asks for the same target as Quit, so these two cases take one way here.
    /// Nothing in this test closes a window.
    /// </summary>
    [Theory]
    [InlineData("leave")]
    [InlineData("quit")]
    [InlineData("window")]
    [InlineData("unsaved")]
    [InlineData("defeat")]
    [InlineData("defeat, then a new run")]
    [InlineData("defeat, then the list")]
    public void Ends_AreAllOrderly(string way)
    {
        using var room = new RunExitRoom { Recovery = Recovery() };
        room.Recovery.Opened(run: room.Run);
        room.Frame(elapsed: 100);
        if (way.StartsWith(value: "defeat", comparisonType: StringComparison.Ordinal))
        {
            CampDefeatTests.Batter(session: SurvivorsPublicationTests.Session(coordinator: room.Room.Host), health: 0);
            room.Frame(elapsed: 100);
            File.Exists(path: Stored).ShouldBeFalse(customMessage: "a lost run has nothing to go on with");
            ExitTarget target = way.EndsWith(value: "run", comparisonType: StringComparison.Ordinal)
                    ? ExitTarget.NewRun : ExitTarget.Load;
            room.Exit.Ask(target: way is "defeat" ? ExitTarget.Menu : target, saves: false);
        }
        else
        {
            room.Saves.Fail(error: way is "unsaved" ? new IOException(message: "injected") : null);
            room.Exit.Ask(target: way is "leave" or "unsaved" ? ExitTarget.Menu : ExitTarget.Quit, saves: true);
            Record().Left().ShouldBeNull(customMessage: "the game still holds it");
            File.Exists(path: Stored).ShouldBeTrue();
            room.Frame(elapsed: 100, works: true);
            if (way is "unsaved")
            {
                File.Exists(path: Stored).ShouldBeTrue();
                room.Exit.LeaveUnsaved();
            }
        }

        for (int frame = 0; frame < 5; frame++)
        {
            room.Frame(elapsed: 100);
        }

        room.Arrived.Count.ShouldBe(expected: 1);
        File.Exists(path: Stored).ShouldBeFalse();
        room.Recovery.Refresh();
        (_asked.Count, room.Recovery.Offer).ShouldBe(expected: (0, null));
    }

    /// <summary>
    /// A guest has no session of its own, so nothing that happens to it opens or ends a record. A start that failed
    /// never gets as far as the record, and the older line is still there.
    /// </summary>
    [Fact]
    public void Ends_GuestOrFailedStart_TouchNoRecord()
    {
        int lost = 0;
        using var room = new RunExitRoom();
        FoundationCoordinator guest = room.Room.Join(sender: 2);
        CampDefeatTests.Batter(session: SurvivorsPublicationTests.Session(coordinator: room.Room.Host), health: 0);
        room.Frame(elapsed: 100);
        room.Room.Send(sender: 2, guest: guest);
        var turn = new RunTurn(runtime: room.Runtime, saves: room.Saves.Service, exit: room.Exit, lost: () => lost++);
        turn.Step(coordinator: guest, closing: null, run: null, elapsed: 100);
        lost.ShouldBe(expected: 0);
        turn.Step(coordinator: room.Room.Host, closing: null, run: room.Run, elapsed: 100);
        lost.ShouldBe(expected: 1);
        Directory.Exists(path: _root).ShouldBeFalse();

        Killed();
        RunRecovery recovery = Recovery();
        Answer(runs: Saved());
        recovery.Refresh();
        Answer(runs: Saved());
        recovery.Offer.ShouldNotBeNull();
    }

    /// <summary>
    /// A game that dies while the exit save is written, or while the player reads why it failed, did not end normally.
    /// </summary>
    [Theory]
    [InlineData("while it saves")]
    [InlineData("after a failure")]
    [InlineData("never")]
    public void Ends_KillDuringTheExitSave_KeepsTheRecord(string killed)
    {
        Action<SaveReason?>? receiver = null;
        int closes = 0;
        RunRecovery recovery = Recovery();
        recovery.Opened(run: Run());
        var exit = new RunExit(save: ended =>
        {
            receiver = ended;
            return SaveAnswer.Started;
        }, close: () =>
        {
            closes++;
            recovery.Ended();
        }, closed: () => true, arrive: _ => { });
        exit.Ask(target: ExitTarget.Menu, saves: true);
        exit.Step();
        exit.State.ShouldBe(expected: ExitState.Saving);
        if (killed is "while it saves")
        {
            KilledNow(recovery: recovery).ShouldBe(expected: (_id, false));
            return;
        }

        receiver.ShouldNotBeNull()(obj: SaveReason.Space);
        exit.Step();
        exit.State.ShouldBe(expected: ExitState.Failed);
        if (killed is "after a failure")
        {
            KilledNow(recovery: recovery).ShouldBe(expected: (_id, false));
            return;
        }

        exit.Retry();
        receiver(obj: SaveReason.None);
        closes.ShouldBe(expected: 0);
        exit.Step();
        (exit.State, closes, File.Exists(path: Stored)).ShouldBe(expected: (ExitState.Done, 1, false));
    }

    /// <summary>
    /// The main menu shows at once after a Leave, so a second run can begin while the first session still says goodbye.
    /// Only the end of the second run deletes its record.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Ends_SecondRunWhileTheFirstCloses_KeepsItsOwn(bool killed)
    {
        const string Second = "fedcba9876543210fedcba9876543210";
        using var room = new RunExitRoom { Recovery = Recovery() };
        room.Recovery.Opened(run: room.Run);
        _ = room.Room.Join(sender: 2);
        room.Frame(elapsed: 100);
        room.Exit.Ask(target: ExitTarget.Menu, saves: false);
        room.Settled.ShouldBeFalse();
        File.Exists(path: Stored).ShouldBeFalse();
        room.StartAlone(runId: Second);
        room.Recovery.Opened(run: room.Run);
        for (int frame = 0; frame < 20; frame++)
        {
            room.Frame(elapsed: 100);
        }

        room.Settled.ShouldBeTrue();
        if (killed)
        {
            KilledNow(recovery: room.Recovery).ShouldBe(expected: (Second, false));
            return;
        }

        File.Exists(path: Stored).ShouldBeTrue();
        room.Exit.Ask(target: ExitTarget.Menu, saves: false);
        File.Exists(path: Stored).ShouldBeFalse();
    }

    /// <summary>A Quit in the main menu goes the same way out and has no run to end, so the line shows again.</summary>
    [Fact]
    public void Ends_QuitFromTheMainMenu_KeepsTheLine()
    {
        Killed();
        RunRecovery recovery = Recovery();
        Answer(runs: Saved());
        recovery.Ended();
        recovery.Dispose();
        Record().Left().ShouldBe(expected: (_id, true));
    }

    /// <summary>
    /// A session of the own run that is gone although nobody ended the run counts as an end that was not normal. The
    /// line shows at once.
    /// </summary>
    [Fact]
    public void Ends_NobodyEndedTheRun_IsOffered()
    {
        RunRecovery recovery = Recovery();
        recovery.Opened(run: Run());
        recovery.Refresh();
        Answer(runs: Saved());
        recovery.Offer.ShouldNotBeNull().Hosted.ShouldBeFalse();
    }

    /// <summary>A run that was never saved leaves nothing: no line, no error and no record.</summary>
    [Fact]
    public void Phase09_E036_RunWithoutASave_ShowsNothing()
    {
        using var saves = new SaveServiceBench();
        Killed();
        var recovery = new RunRecovery(list: saves.Service.List);
        _held.Add(item: recovery);
        recovery.Select(folder: _root).ShouldBeTrue();
        saves.Settle();
        (recovery.Offer, File.Exists(path: Stored), saves.Log.Count).ShouldBe(expected: (null, false, 0));
    }

    /// <summary>The first save that can be loaded counts, whatever its kind is, in the mode of the record.</summary>
    [Fact]
    public void Offer_NewestLoadableSave()
    {
        Killed();
        RunRecovery recovery = Recovery();
        recovery.Offer.ShouldBeNull();
        SaveEntry dawn = LoadBench.Good(sequence: 2, kind: SaveKind.Dawn, day: 7);
        Answer(runs: [LoadBench.Run(id: "b"), LoadBench.Run(saves:
            [LoadBench.Bad(sequence: 3, reason: SaveReason.Cut, facts: true), dawn, LoadBench.Good(sequence: 1)])]);
        recovery.Offer.ShouldBe(expected: new RecoveryOffer
        {
            Run = LoadBench.Name,
            Day = 7,
            Entry = dawn,
            Hosted = true,
        });
    }

    /// <summary>A folder that cannot be read shows nothing now. The record waits for the next start.</summary>
    [Fact]
    public void Offer_FolderCannotBeRead_KeepsTheRecord()
    {
        Killed();
        RunRecovery recovery = Recovery();
        _asked.Dequeue()(obj: new RunListing { Runs = [], Reason = SaveReason.Read });
        recovery.Offer.ShouldBeNull();
        Record().Left().ShouldBe(expected: (_id, true));
        recovery.Refresh();
        Answer(runs: Saved());
        recovery.Offer.ShouldNotBeNull();
    }

    /// <summary>Each of the four ways takes the line away, and it does not come back.</summary>
    [Theory]
    [InlineData("start of this run")]
    [InlineData("another run")]
    [InlineData("dismiss")]
    [InlineData("last good save deleted")]
    public void Offer_GoesAway(string way)
    {
        Killed();
        RunRecovery recovery = Recovery();
        Answer(runs: Saved());
        recovery.Offer.ShouldNotBeNull();
        switch (way)
        {
            case "dismiss":
                recovery.Dismiss();
                File.Exists(path: Stored).ShouldBeFalse();
                break;
            case "last good save deleted":
                recovery.Refresh();
                Answer(runs: [LoadBench.Run(saves: [LoadBench.Bad(sequence: 3, reason: SaveReason.Cut)])]);
                break;
            default:
                recovery.Opened(run: Run(id: way is "another run" ? "b" : "a"));
                recovery.Ended();
                break;
        }

        recovery.Offer.ShouldBeNull();
        recovery.Refresh();
        Answer(runs: [LoadBench.Run(id: "b")]);
        (recovery.Offer, File.Exists(path: Stored)).ShouldBe(expected: (null, false));
    }

    /// <summary>
    /// Back from the locked form and a load that failed both lead to the main menu. The line is there all the time,
    /// also while the list is read again.
    /// </summary>
    [Fact]
    public void Offer_BackOrFailedLoad_KeepsIt()
    {
        Killed();
        RunRecovery recovery = Recovery();
        Answer(runs: Saved());
        for (int visit = 0; visit < 2; visit++)
        {
            recovery.Refresh();
            recovery.Offer.ShouldNotBeNull();
            Answer(runs: Saved());
            recovery.Offer.ShouldNotBeNull();
        }

        Record().Left().ShouldBe(expected: (_id, true));
    }

    /// <summary>The line belongs to the profile whose folder has the record. A late answer for another one is dropped.
    /// </summary>
    [Fact]
    public void Offer_OtherProfile()
    {
        Killed();
        RunRecovery recovery = Recovery();
        string other = Path.Combine(path1: _root, path2: "other");
        recovery.Select(folder: other).ShouldBeTrue();
        Answer(runs: Saved());
        recovery.Offer.ShouldBeNull();
        recovery.Select(folder: _root).ShouldBeTrue();
        Answer(runs: Saved());
        recovery.Offer.ShouldNotBeNull();
        recovery.Select(folder: other).ShouldBeTrue();
        (recovery.Offer, _asked.Count).ShouldBe(expected: (null, 0));
        Record().Left().ShouldBe(expected: (_id, true));
        recovery.Select(folder: null).ShouldBeTrue();
        recovery.Opened(run: Run());
        recovery.Ended();
        recovery.Dismiss();
        Record().Left().ShouldBe(expected: (_id, true));
    }

    /// <summary>An answer that comes after a start or after a second look changes nothing any more.</summary>
    [Fact]
    public void Offer_LateAnswer_IsDropped()
    {
        Killed();
        RunRecovery recovery = Recovery();
        recovery.Refresh();
        _asked.Dequeue()(obj: new RunListing { Runs = [], Reason = SaveReason.None });
        File.Exists(path: Stored).ShouldBeTrue();
        recovery.Opened(run: Run(id: "b"));
        Answer(runs: []);
        recovery.Select(folder: Path.Combine(path1: _root, path2: "other")).ShouldBeFalse();
        recovery.Offer.ShouldBeNull();
        KilledNow(recovery: recovery).ShouldBe(expected: (LoadBench.Id(id: "b"), false));
    }

    private static readonly string _id = LoadBench.Id(id: "a");
    private readonly string _root = Path.Combine(path1: WorkspacePaths.Temp(purpose: "open-run"),
            path2: Guid.NewGuid().ToString(format: "N"));
    private readonly List<IDisposable> _held = [];

    /// <summary>The lists that were asked for and are not answered yet.</summary>
    private readonly Queue<Action<RunListing>> _asked = [];
    private string Stored => Path.Combine(path1: _root, path2: OpenRunRecord.FileName);

    private static OpenRun Run(string id = "a", bool hosted = false)
    {
        return new OpenRun
        {
            RunId = LoadBench.Id(id: id),
            Name = LoadBench.Name,
            Hosted = hosted,
            Settings = Core.Content.RunSettings.From(documents: SaveStoreTests.Run.Documents),
        };
    }

    private static RunEntry[] Saved()
    {
        return [LoadBench.Run(saves: [LoadBench.Good(sequence: 1)])];
    }

    /// <summary>Gives the record as another game sees it.</summary>
    private OpenRunRecord Record()
    {
        var record = new OpenRunRecord(directory: _root);
        _held.Add(item: record);
        return record;
    }

    /// <summary>Leaves the record of a hosted run, as a killed game does.</summary>
    private void Killed()
    {
        OpenRunRecord record = Record();
        record.Open(run: Run(hosted: true));
        record.Dispose();
    }

    /// <summary>Lets the game die now and tells what the next one finds.</summary>
    private (string runId, bool hosted)? KilledNow(RunRecovery recovery)
    {
        recovery.Dispose();
        return Record().Left();
    }

    private void Write(string text)
    {
        _ = Directory.CreateDirectory(path: _root);
        File.WriteAllText(path: Stored, contents: text);
    }

    private RunRecovery Recovery()
    {
        var recovery = new RunRecovery(list: _asked.Enqueue);
        _held.Add(item: recovery);
        recovery.Select(folder: _root).ShouldBeTrue();
        return recovery;
    }

    private void Answer(params RunEntry[] runs)
    {
        while (_asked.TryDequeue(result: out Action<RunListing>? done))
        {
            done(obj: new RunListing { Runs = [.. runs], Reason = SaveReason.None });
        }
    }

    /// <summary>A file on a full disk: what it holds back can be written neither now nor when it is closed.</summary>
    private sealed class FullStream : FileStream
    {
        public override void Flush()
        {
            throw new IOException(message: "injected", hresult: unchecked((int)0x80070070));
        }

        public override void Flush(bool flushToDisk)
        {
            Flush();
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            buffer.IsEmpty.ShouldBeFalse();
        }

        internal FullStream(string path) : base(path: path, mode: FileMode.Create, access: FileAccess.Write,
                share: FileShare.None)
        {
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing: disposing);
            if (disposing)
            {
                Flush();
            }
        }
    }
}
