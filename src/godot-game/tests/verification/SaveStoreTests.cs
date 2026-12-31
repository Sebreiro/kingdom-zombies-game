using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Saves;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that a run comes back from its file, and that no save is lost whatever goes wrong.</summary>
[Trait("Tier", "1")]
public sealed class SaveStoreTests : IDisposable
{

    /// <summary>
    /// A run of five seconds is written as a manual save. The list shows one run with one save, and the opened run has
    /// the same bytes as the saved one.
    /// </summary>
    [Fact]
    public void Write_OneRun_ReadsBackEqual()
    {
        FoundationSession session = Started();
        var store = new SaveStore(directory: _folder);
        SaveEntry written = store.Write(header: Header(session: session), run: Pinned(session: session));
        string file = Directory.EnumerateFiles(path: _folder, searchPattern: "*",
                searchOption: SearchOption.AllDirectories).ShouldHaveSingleItem();
        file.ShouldBe(expected: Path.Combine(path1: _folder, path2: RunId, path3: "00000001-manual.kzsave"));
        Encoding.ASCII.GetString(bytes: File.ReadAllBytes(path: file)[..8]).ShouldBe(expected: "KZSAVE01");

        RunListing listing = store.List();
        listing.Reason.ShouldBe(expected: SaveReason.None);
        RunEntry run = listing.Runs.ShouldHaveSingleItem();
        run.RunId.ShouldBe(expected: RunId);
        run.Name.ShouldBe(expected: "Second summer");
        SaveEntry save = run.Saves.ShouldHaveSingleItem();
        save.ShouldBe(expected: written);
        save.Loadable.ShouldBeTrue();
        SaveHeader header = save.Header.ShouldNotBeNull();
        header.Release.ShouldBe(expected: "0.1.0");
        (header.Day, header.Night, header.Victory, header.SavedAt).ShouldBe(expected: (1, false, false,
                1_800_000_000));
        FoundationSession opened = Opened(saved: store.Read(entry: save), session: session.Snapshot.SessionId);
        opened.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
    }

    /// <summary>The opened run is a new session of the same run. Its next save stands beside the first one.</summary>
    [Fact]
    public void Write_ASecondSession_KeepsTheRunId()
    {
        FoundationSession session = Started();
        var store = new SaveStore(directory: _folder);
        SaveEntry first = store.Write(header: Header(session: session), run: Pinned(session: session));
        FoundationSession again = Opened(saved: store.Read(entry: first), session: "second-session");
        again.Snapshot.SessionId.ShouldBe(expected: "second-session");
        store.Write(header: Header(session: again), run: Pinned(session: again)).Sequence.ShouldBe(expected: 2);
        RunEntry run = store.List().Runs.ShouldHaveSingleItem();
        run.RunId.ShouldBe(expected: RunId);
        run.Saves.Select(selector: save => (save.Sequence, save.Loadable)).ShouldBe(
                expected: [(2, true), (1, true)]);
    }

    /// <summary>E-02: two manual saves of the same second are two files, and both open.</summary>
    [Fact]
    public void Phase09_E002_TwoManualSaves_BothOpen()
    {
        var store = new SaveStore(directory: _folder);
        SaveEntry[] saves = [store.Write(header: Facts(), run: Run), store.Write(header: Facts(), run: Run)];
        Names().ShouldBe(expected: ["00000001-manual.kzsave", "00000002-manual.kzsave"]);
        foreach (SaveEntry save in saves)
        {
            store.Read(entry: save).ToBody().ShouldBe(expected: Run.ToBody());
        }
    }

    /// <summary>E-04: while the fourth autosave gets its name, the first three are still there.</summary>
    [Fact]
    public void Phase09_E004_FourthAutosave_RemovesTheFirstAfterItIsWritten()
    {
        Put(kind: SaveKind.Dawn, sequences: [1, 2, 3]);
        string[] during = [];
        var store = new SaveStore(directory: _folder, publish: (temporary, target) =>
        {
            File.Move(sourceFileName: temporary, destFileName: target);
            during = Names();
        });
        store.Write(header: Facts(kind: SaveKind.Dawn), run: Run).Sequence.ShouldBe(expected: 4);
        during.Length.ShouldBe(expected: 4);
        Names().ShouldBe(expected: Dawns(2, 3, 4));
        store.RetentionFault.ShouldBeNull();
    }

    /// <summary>E-05: a run with up to three autosaves loses none, and other kinds do not count.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Phase09_E005_FewerThanThree_RemoveNone(int count)
    {
        Put(kind: SaveKind.Manual, sequences: [1, 2, 3, 4]);
        Put(kind: SaveKind.Exit, sequences: [5]);
        Put(kind: SaveKind.Dawn, sequences: [.. Numbers(first: 6, count: count - 1)]);
        string[] before = Names();
        _ = new SaveStore(directory: _folder).Write(header: Facts(kind: SaveKind.Dawn), run: Run);
        Names().ShouldBe(expected: [.. before, .. Dawns(5 + count)]);
    }

    /// <summary>E-06: the clock goes back with every save. Still the lowest number goes.</summary>
    [Fact]
    public void Phase09_E006_ClockGoesBack_TheLowestNumberGoes()
    {
        var store = new SaveStore(directory: _folder);
        for (int save = 1; save <= 5; save++)
        {
            _ = store.Write(header: Facts(kind: SaveKind.Dawn, savedAt: 1_800_000_000 - (save * 1000)), run: Run);
        }

        Names().ShouldBe(expected: Dawns(3, 4, 5));
    }

    /// <summary>The number of autosaves is the one in the files of the run. Another run is not counted.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Retention_OwnNumberOfTheRun(int kept)
    {
        string other = RunId.Replace(oldChar: '0', newChar: 'f');
        Put(kind: SaveKind.Dawn, sequences: [1, 2, 3, 4, 5, 6, 7]);
        Put(kind: SaveKind.Dawn, runId: other, sequences: [1, 2, 3, 4, 5, 6, 7]);
        JsonNode rules = JsonNode.Parse(utf8Json: Run.Documents.Bytes(path: RunDocuments.SessionPath,
                limit: RunDocuments.MaximumDocumentBytes)).ShouldNotBeNull();
        rules["saves"].ShouldNotBeNull()["autosavesPerRun"] = kept;
        var run = new SavedRun(documents: Run.Documents.With(path: RunDocuments.SessionPath,
                bytes: Encoding.UTF8.GetBytes(s: rules.ToJsonString())), settings: Run.Settings, run: Run.Run);
        _ = new SaveStore(directory: _folder).Write(header: Facts(kind: SaveKind.Dawn), run: run);
        Names().ShouldBe(expected: Dawns(sequences: Numbers(first: 9 - kept, count: kept)));
        Names(runId: other).Length.ShouldBe(expected: 7);
    }

    /// <summary>
    /// A new exit save replaces every one that is not further in the run. Saves of other kinds stay.
    /// </summary>
    [Fact]
    public void Exit_SecondSave_ReplacesTheFirst()
    {
        Put(kind: SaveKind.Manual, sequences: [1]);
        Put(kind: SaveKind.Dawn, sequences: [2]);
        Put(kind: SaveKind.Exit, sequences: [3, 4]);
        _ = new SaveStore(directory: _folder).Write(header: Facts(kind: SaveKind.Exit), run: Run);
        Names().ShouldBe(expected: ["00000001-manual.kzsave", "00000002-dawn.kzsave", "00000005-exit.kzsave"]);
    }

    /// <summary>
    /// A write fails after half of the bytes, after the last flush, at the move, and because the name is taken. Every
    /// earlier file keeps its bytes, also the damaged one, nothing new is there, and the next save works.
    /// </summary>
    [Theory]
    [InlineData("half", SaveReason.Space)]
    [InlineData("whole", SaveReason.Access)]
    [InlineData("move", SaveReason.Write)]
    [InlineData("exists", SaveReason.Write)]
    public void Write_FaultAtEachStep_KeepsEveryEarlierFile(string step, SaveReason reason)
    {
        Put(kind: SaveKind.Manual, sequences: [1]);
        Put(kind: SaveKind.Dawn, sequences: [2, 3, 4]);
        Put(kind: SaveKind.Exit, sequences: [5]);
        File.WriteAllText(path: Place(name: "00000003-dawn.kzsave"), contents: "KZSAVE01 is damaged");
        bool fail = true;
        string[] before = Bytes();
        void Hold(string point)
        {
            if (fail && StringComparer.Ordinal.Equals(x: point, y: step))
            {
                throw point is "half" ? new IOException(message: "injected", hresult: unchecked((int)0x80070070))
                        : new UnauthorizedAccessException(message: "injected");
            }

            if (fail && step is "exists" && point is "whole")
            {
                File.WriteAllText(path: Place(name: "00000006-dawn.kzsave"), contents: "somebody else");
                before = [.. Bytes().Where(predicate: row => !row.Contains(value: ".tmp",
                        comparisonType: StringComparison.Ordinal))];
                before.Length.ShouldBe(expected: 6);
            }
        }

        void Move(string temporary, string target)
        {
            throw new IOException(message: "injected");
        }

        var store = new SaveStore(directory: _folder, publish: step is "move" ? Move : null, hold: Hold);
        SaveException error = Should.Throw<SaveException>(actual: () => store.Write(header: Facts(
                kind: SaveKind.Dawn), run: Run));
        error.Reason.ShouldBe(expected: reason);
        error.InnerException.ShouldNotBeNull();
        Bytes().ShouldBe(expected: before);
        store.List().Runs.ShouldHaveSingleItem().Saves.Count(predicate: save => save.Loadable).ShouldBe(expected: 4);

        fail = false;
        SaveEntry next = new SaveStore(directory: _folder, hold: Hold).Write(header: Facts(kind: SaveKind.Dawn),
                run: Run);
        next.Loadable.ShouldBeTrue();
        Names().Count(predicate: name => name.EndsWith(value: "-dawn.kzsave",
                comparisonType: StringComparison.Ordinal)).ShouldBe(expected: 3);
    }

    /// <summary>
    /// A run has two items in one cell. It can be packed, but no load would take it. The save fails before anything
    /// older goes, although there are more old saves than are kept.
    /// </summary>
    [Theory]
    [InlineData(SaveKind.Manual)]
    [InlineData(SaveKind.Dawn)]
    [InlineData(SaveKind.Exit)]
    public void Write_ReaderRefuses_KeepsEveryEarlierFile(SaveKind kind)
    {
        Crowd();
        string[] before = Bytes();
        var broken = SavedRun.FromBody(json: SaveFileTests.Unpacked(packed: SaveFileTests.Parts(
                file: SaveFileTests.Rerun(edit: run =>
                {
                    JsonNode[] items = [.. SaveFileTests.List(parent: run, "Inventory", "Items").OfType<JsonNode>()
                            .Where(predicate: item => item["Location"].ShouldNotBeNull()["Kind"].ShouldNotBeNull()
                                    .GetValue<int>() == 3)];
                    items[1]["Location"] = items[0]["Location"].ShouldNotBeNull().DeepClone();
                })).packed));
        var store = new SaveStore(directory: _folder);
        SaveException error = Should.Throw<SaveException>(actual: () => store.Write(header: Facts(kind: kind),
                run: broken));
        error.Reason.ShouldBe(expected: SaveReason.Changed);
        SaveException read = error.InnerException.ShouldBeOfType<SaveException>();
        read.Message.ShouldBe(expected: "RUN_SNAPSHOT_INVENTORY");
        error.Message.ShouldBe(expected: read.Message);
        Bytes().ShouldBe(expected: before);
        store.RetentionFault.ShouldBeNull();

        store.Write(header: Facts(kind: kind), run: Run).Loadable.ShouldBeTrue();
        Names().Length.ShouldBe(expected: before.Length + 1 - kind switch
        {
            SaveKind.Dawn => 3,
            SaveKind.Exit => 2,
            _ => 0,
        });
    }

    /// <summary>
    /// The new file is cut or changed on the disk after its last flush. It never gets its name, so the store reads
    /// the disk and not its own memory.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Write_FileDamagedOnTheDisk_IsNotMoved(bool cut)
    {
        Crowd();
        string[] before = Bytes();
        var store = new SaveStore(directory: _folder, hold: point =>
        {
            if (point is not "whole")
            {
                return;
            }

            string temporary = Directory.EnumerateFiles(path: Place(name: ""), searchPattern: "*.tmp")
                    .ShouldHaveSingleItem();
            byte[] bytes = File.ReadAllBytes(path: temporary);
            bytes[^9] ^= 1;
            File.WriteAllBytes(path: temporary, bytes: cut ? bytes[..^1] : bytes);
        });
        SaveException error = Should.Throw<SaveException>(actual: () => store.Write(header: Facts(
                kind: SaveKind.Dawn), run: Run));
        error.Reason.ShouldBe(expected: SaveReason.Changed);
        error.InnerException.ShouldBeOfType<SaveException>().Reason.ShouldBe(expected: cut ? SaveReason.Cut
                : SaveReason.Changed);
        Bytes().ShouldBe(expected: before);
    }

    /// <summary>
    /// A save with a wrong rule file is read through the store. The caller gets the same direct inner error as from
    /// the bytes.
    /// </summary>
    [Fact]
    public void Read_BrokenRuleFile_KeepsTheInnerError()
    {
        byte[] file = SaveFileTests.BrokenRules();
        _ = Directory.CreateDirectory(path: Place(name: ""));
        File.WriteAllBytes(path: Place(name: "00000001-manual.kzsave"), bytes: file);
        var store = new SaveStore(directory: _folder);
        SaveEntry entry = store.List().Runs.ShouldHaveSingleItem().Saves.ShouldHaveSingleItem();
        SaveException expected = Should.Throw<SaveException>(actual: () => SaveContainer.Read(file: file));
        SaveException error = Should.Throw<SaveException>(actual: () => store.Read(entry: entry));
        error.Reason.ShouldBe(expected: SaveReason.Changed);
        error.Reason.ShouldBe(expected: expected.Reason);
        InvalidDataException inner = error.InnerException.ShouldBeOfType<InvalidDataException>();
        inner.Message.ShouldStartWith(expected: "RUN_DEFINITION_INVALID");
        inner.Message.ShouldBe(expected: expected.InnerException?.Message);
    }

    /// <summary>The error code of the system gives the reason: Windows codes and Linux numbers.</summary>
    [Theory]
    [InlineData(unchecked((int)0x80070070), SaveReason.Space)]
    [InlineData(unchecked((int)0x80070027), SaveReason.Space)]
    [InlineData(28, SaveReason.Space)]
    [InlineData(122, SaveReason.Space)]
    [InlineData(unchecked((int)0x80070013), SaveReason.Access)]
    [InlineData(30, SaveReason.Access)]
    [InlineData(unchecked((int)0x80070020), SaveReason.Write)]
    [InlineData(5, SaveReason.Write)]
    public void Write_ErrorCode_NamesTheReason(int code, SaveReason reason)
    {
        var cause = new IOException(message: "injected", hresult: code);
        var store = new SaveStore(directory: _folder, publish: (_, _) => throw cause);
        SaveException error = Should.Throw<SaveException>(actual: () => store.Write(header: Facts(), run: Run));
        error.Reason.ShouldBe(expected: reason);
        error.InnerException.ShouldBeSameAs(expected: cause);
        error.Message.ShouldBe(expected: "injected");
        Bytes().ShouldBeEmpty();
    }

    /// <summary>
    /// On Windows a virus scanner holds the new file for a moment, before the store reads it back or when it gets its
    /// name. The save waits and is good. Other systems move a file that somebody reads.
    /// </summary>
    [Theory]
    [InlineData("read")]
    [InlineData("move")]
    public async Task Write_FileIsHeldForAMoment_IsSaved(string step)
    {
        Task release = Task.CompletedTask;
        var store = new SaveStore(directory: _folder, hold: point =>
        {
            if (point is "whole" && OperatingSystem.IsWindows())
            {
                release = Hold(path: Directory.EnumerateFiles(path: Place(name: ""), searchPattern: "*.tmp")
                        .ShouldHaveSingleItem(), share: step is "read" ? FileShare.None : FileShare.Read);
            }
        });
        store.Write(header: Facts(), run: Run).Loadable.ShouldBeTrue();
        await release;
        Names().ShouldBe(expected: ["00000001-manual.kzsave"]);

        static async Task Hold(string path, FileShare share)
        {
            await using var held = new FileStream(path: path, mode: FileMode.Open, access: FileAccess.Read,
                    share: share);
            await Task.Delay(millisecondsDelay: 250);
        }
    }

    /// <summary>A finished file gets its name only when nobody has it, on every system.</summary>
    [Fact]
    public void Move_NameIsTaken_KeepsBothFiles()
    {
        _ = Directory.CreateDirectory(path: Place(name: ""));
        File.WriteAllText(path: Place(name: "new"), contents: "new");
        File.WriteAllText(path: Place(name: "old"), contents: "old");
        _ = Should.Throw<IOException>(actual: () => LocalFile.Move(temporary: Place(name: "new"),
                target: Place(name: "old")));
        File.ReadAllText(path: Place(name: "old")).ShouldBe(expected: "old");
        LocalFile.Move(temporary: Place(name: "new"), target: Place(name: "free"));
        File.ReadAllText(path: Place(name: "free")).ShouldBe(expected: "new");
        File.Exists(path: Place(name: "new")).ShouldBeFalse();
    }

    /// <summary>
    /// An old autosave cannot be deleted. The new save counts, and the text of the fault stays until a later save has
    /// removed everything that is too much.
    /// </summary>
    [Fact]
    public void Retention_RemovalFails_TheSaveCounts()
    {
        Put(kind: SaveKind.Dawn, sequences: [1, 2, 3]);
        string folder = Place(name: "");
        bool refuse = true;
        void Publish(string temporary, string target)
        {
            File.Move(sourceFileName: temporary, destFileName: target);
            if (!OperatingSystem.IsWindows() && refuse)
            {
                File.SetUnixFileMode(path: folder, mode: UnixFileMode.UserRead | UnixFileMode.UserExecute);
            }
        }

        var store = new SaveStore(directory: _folder, publish: Publish);
        using (new FileStream(path: Place(name: "00000001-dawn.kzsave"), mode: FileMode.Open, access: FileAccess.Read,
                share: FileShare.Read))
        {
            store.Write(header: Facts(kind: SaveKind.Dawn), run: Run).Loadable.ShouldBeTrue();
        }

        store.RetentionFault.ShouldNotBeNull().ShouldContain(expected: "00000001-dawn.kzsave");
        Names().ShouldBe(expected: Dawns(1, 2, 3, 4));
        refuse = false;
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path: folder, mode: UnixFileMode.UserRead | UnixFileMode.UserWrite
                    | UnixFileMode.UserExecute);
        }

        _ = store.Write(header: Facts(), run: Run);
        store.RetentionFault.ShouldNotBeNull();
        _ = store.Write(header: Facts(kind: SaveKind.Dawn), run: Run);
        store.RetentionFault.ShouldBeNull();
        Names().ShouldBe(expected: [.. Dawns(3, 4), "00000005-manual.kzsave", .. Dawns(6)]);
    }

    /// <summary>
    /// A damaged file and a folder with the name of a save hold their numbers. A file with the last number of all does
    /// not end the saves of the run: they go on behind the highest number that has a free one after it, and no file is
    /// written over.
    /// </summary>
    [Fact]
    public void Sequence_DamagedFile_StillCounts()
    {
        _ = Directory.CreateDirectory(path: Place(name: "00000009-manual.kzsave"));
        File.WriteAllText(path: Place(name: "00000007-dawn.kzsave"), contents: "");
        var store = new SaveStore(directory: _folder);
        store.Write(header: Facts(), run: Run).Sequence.ShouldBe(expected: 10);
        File.WriteAllText(path: Place(name: "99999999-exit.kzsave"), contents: "");
        _ = Directory.CreateDirectory(path: Place(name: "00000012-exit.kzsave"));
        string[] before = Bytes();
        long[] numbers = [.. Enumerable.Range(start: 0, count: 3).Select(selector: _ => store.Write(header: Facts(),
                run: Run).Sequence)];
        numbers.ShouldBe(expected: [13, 14, 15]);
        before.Except(second: Bytes(), comparer: StringComparer.Ordinal).ShouldBeEmpty();
        Bytes().Length.ShouldBe(expected: before.Length + 3);
    }

    /// <summary>
    /// Autosaves with the last numbers of all, put there by a person, take no place of the real ones. The new autosave
    /// always stays, and the real ones go one after the other.
    /// </summary>
    [Fact]
    public void Dawn_BelowTheLastNumbers_KeepsTheNewOnes()
    {
        var store = new SaveStore(directory: _folder);
        string[] strange = Dawns(99_999_997, 99_999_998, 99_999_999);
        _ = Directory.CreateDirectory(path: Path.GetDirectoryName(path: Place(name: strange[0])).ShouldNotBeNull());
        foreach (string name in strange)
        {
            File.WriteAllText(path: Place(name: name), contents: "");
        }

        for (int number = 1; number <= 5; number++)
        {
            store.Write(header: Facts(kind: SaveKind.Dawn), run: Run).Sequence.ShouldBe(expected: number);
            File.Exists(path: Place(name: Dawns(number)[0])).ShouldBeTrue();
        }

        Names().ShouldBe(expected: [.. Dawns(3, 4, 5), .. strange]);
        store.RetentionFault.ShouldBeNull();
    }

    /// <summary>A run ID that is no ID never becomes a path.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("..")]
    [InlineData("../../0123456789abcdef0123456789ab")]
    [InlineData("0123456789ABCDEF0123456789ABCDEF")]
    [InlineData(" 0123456789abcdef0123456789abcde")]
    public void Write_CraftedRunId_IsRefused(string runId)
    {
        var store = new SaveStore(directory: _folder);
        Should.Throw<SaveException>(actual: () => store.Write(header: Facts() with { RunId = runId }, run: Run))
                .Reason.ShouldBe(expected: SaveReason.Write);
        Directory.Exists(path: _folder).ShouldBeFalse();
    }

    /// <summary>The folder of the saves or of the run is a link. Nothing is written through it.</summary>
    [Theory]
    [InlineData("")]
    [InlineData(RunId)]
    public void Write_LinkedFolder_IsRefused(string below)
    {
        string elsewhere = Path.Combine(path1: _folder, path2: "elsewhere");
        string root = Path.Combine(path1: _folder, path2: "saves");
        _ = Directory.CreateDirectory(path: below.Length == 0 ? _folder : root);
        _ = Directory.CreateDirectory(path: elsewhere);
        SaveListTests.Link(path: Path.Combine(path1: root, path2: below), target: elsewhere);
        Should.Throw<SaveException>(actual: () => new SaveStore(directory: root).Write(header: Facts(), run: Run))
                .Reason.ShouldBe(expected: SaveReason.Access);
        Directory.EnumerateFileSystemEntries(path: elsewhere).ShouldBeEmpty();
    }

    /// <summary>Deletes the folder of the test.</summary>
    public void Dispose()
    {
        SaveListTests.Clear(folder: _folder);
    }

    /// <summary>The ID of the run of these tests.</summary>
    internal const string RunId = "0123456789abcdef0123456789abcdef";

    /// <summary>Gets the content of a good save.</summary>
    internal static SavedRun Run => _run.Value;

    /// <summary>Gives the path of a folder that only one test uses. It is not there yet.</summary>
    internal static string Folder()
    {
        return WorkspacePaths.Temp(purpose: "saves-" + Guid.NewGuid().ToString(format: "N"));
    }

    /// <summary>Takes the present moment of a session as the content of a save.</summary>
    internal static SavedRun Pinned(FoundationSession session)
    {
        return RunPin.Take(session: session).ShouldNotBeNull().Build(settings: RunSettings.From(
                documents: session.Documents));
    }

    /// <summary>Gives the facts of the present moment of a session.</summary>
    internal static SaveHeader Header(FoundationSession session)
    {
        RunPin pin = RunPin.Take(session: session).ShouldNotBeNull();
        return Facts() with { Day = pin.Day, Night = pin.Night, Elapsed = pin.Elapsed, Victory = pin.Victory };
    }

    /// <summary>Gives the facts of a save on the first day, after the five seconds of <see cref="Run"/>.</summary>
    internal static SaveHeader Facts(SaveKind kind = SaveKind.Manual, long savedAt = 1_800_000_000)
    {
        return new SaveHeader
        {
            Release = "0.1.0",
            RunId = RunId,
            RunName = "Second summer",
            Kind = kind,
            Day = 1,
            Night = false,
            Victory = false,
            SavedAt = savedAt,
            Elapsed = 5000,
        };
    }

    /// <summary>Starts an ordinary run from the shipped files and steps it for five seconds.</summary>
    internal static FoundationSession Started()
    {
        var session = FoundationSession.CreateFromResources(sessionId: "first-session", playerId: "player",
                actorId: "actor", secret: "save-store", read: SurvivorsLoadTests.Resource);
        session.Step(elapsedMilliseconds: 5000);
        return session;
    }

    /// <summary>Gives a line with path and check sum for each file below a folder.</summary>
    internal static string[] Bytes(string folder)
    {
        return Directory.Exists(path: folder) ? [.. Directory.EnumerateFiles(path: folder, searchPattern: "*",
                searchOption: SearchOption.AllDirectories).Select(selector: path => Path.GetRelativePath(
                        relativeTo: folder, path: path) + " " + Convert.ToHexString(inArray: SHA256.HashData(
                                source: File.ReadAllBytes(path: path)))).Order(comparer: StringComparer.Ordinal)]
                : [];
    }

    private static readonly Lazy<SavedRun> _run = new(valueFactory: () => SaveContainer.Read(
            file: SaveFileTests.Good));
    private readonly string _folder = Folder();

    private static FoundationSession Opened(SavedRun saved, string session)
    {
        return RunResume.Open(saved: saved, sessionId: session, playerId: "player", actorId: "actor",
                label: "player");
    }

    private static IEnumerable<long> Numbers(int first, int count)
    {
        return Enumerable.Range(start: first, count: count).Select(selector: number => (long)number);
    }

    private static string[] Dawns(params IEnumerable<long> sequences)
    {
        return [.. sequences.Select(selector: sequence => FormattableString.Invariant(
                formattable: $"{sequence:D8}-dawn.kzsave"))];
    }

    private string[] Bytes()
    {
        return Bytes(folder: _folder);
    }

    /// <summary>Puts more saves of each kind into the folder than retention keeps.</summary>
    private void Crowd()
    {
        Put(kind: SaveKind.Manual, sequences: [1, 2]);
        Put(kind: SaveKind.Dawn, sequences: [3, 4, 5, 6, 7]);
        Put(kind: SaveKind.Exit, sequences: [8, 9]);
    }

    private void Put(SaveKind kind, long[] sequences, string runId = RunId)
    {
        foreach (long sequence in sequences)
        {
            SaveListTests.Put(folder: _folder, runId: runId, sequence: sequence, kind: kind);
        }
    }

    private string Place(string name)
    {
        return Path.Combine(path1: _folder, path2: RunId, path3: name);
    }

    private string[] Names(string runId = RunId)
    {
        return [.. Directory.EnumerateFiles(path: Path.Combine(path1: _folder, path2: runId)).Select(
                selector: path => Path.GetFileName(path: path)).Order(comparer: StringComparer.Ordinal)];
    }
}
