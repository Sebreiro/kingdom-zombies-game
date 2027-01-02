using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Saves;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves which exit saves of a run stay when the player leaves it once more. An exit save goes only when the new one
/// is as far in the run or further.
/// </summary>
[Trait("Tier", "1")]
public sealed class ExitSaveTests : IDisposable
{
    /// <summary>Starts with an empty folder.</summary>
    public ExitSaveTests()
    {
        _store = new SaveStore(directory: _folder);
    }

    /// <summary>Somebody plays on and leaves each time. The run has one exit save, always the newest.</summary>
    [Fact]
    public void Leave_NormalPlay_KeepsOne()
    {
        Leave(day: 1, minutes: 5).ShouldBe(expected: ["00000001-exit.kzsave"]);
        Leave(day: 1, minutes: 5).ShouldBe(expected: ["00000002-exit.kzsave"], customMessage: "the same moment again");
        Leave(day: 1, minutes: 6).ShouldBe(expected: ["00000003-exit.kzsave"]);
        Leave(day: 2, minutes: 40).ShouldBe(expected: ["00000004-exit.kzsave"]);
    }

    /// <summary>
    /// U-65: the player leaves on day 12, loads a save of day 4 and leaves again. Both exit saves are there and load.
    /// The one of day 12 goes when the run has passed it. The clock of the computer does not count.
    /// </summary>
    [Fact]
    public void Leave_FromAnOlderSave_KeepsTheLaterOne()
    {
        SaveListTests.Put(folder: _folder, runId: SaveStoreTests.RunId, sequence: 1);
        _ = Leave(day: 12, minutes: 360);
        Leave(day: 4, minutes: 120).ShouldBe(expected: [Manual, "00000002-exit.kzsave", "00000003-exit.kzsave"]);
        RunEntry run = _store.List().Runs.ShouldHaveSingleItem();
        run.Saves.Where(predicate: save => save.Kind is SaveKind.Exit).Select(selector: save =>
                (save.Sequence, save.Loadable, save.Header?.Day)).ShouldBe(
                        expected: [(3, true, 4), (2, true, 12)], customMessage: "the newest save stands first");

        Leave(day: 8, minutes: 240).ShouldBe(expected: [Manual, "00000002-exit.kzsave", "00000004-exit.kzsave"]);
        _clock = 1_000_000_000;
        Leave(day: 12, minutes: 361).ShouldBe(expected: [Manual, "00000005-exit.kzsave"]);
    }

    /// <summary>Inside one half of a day only the time of the run tells which exit save is further.</summary>
    [Fact]
    public void Leave_SameDay_TheTimeOfTheRunDecides()
    {
        _ = Leave(day: 3, minutes: 70);
        Leave(day: 3, minutes: 69).ShouldBe(expected: ["00000001-exit.kzsave", "00000002-exit.kzsave"]);
        Leave(day: 3, minutes: 70).ShouldBe(expected: ["00000003-exit.kzsave"]);
        Leave(day: 3, minutes: 80, night: true).ShouldBe(expected: ["00000004-exit.kzsave"]);
        Leave(day: 3, minutes: 71).ShouldBe(expected: ["00000004-exit.kzsave", "00000005-exit.kzsave"]);
    }

    /// <summary>
    /// A save from before the time stood in the header is good. Its day and its night still tell how far it is, and in
    /// the same half of a day it counts as passed.
    /// </summary>
    [Fact]
    public void Leave_SaveWithoutTheTime_IsJudgedByItsDay()
    {
        (int day, bool night)[] old = [(4, false), (5, false), (5, true), (6, false)];
        foreach ((int index, (int day, bool night)) in old.Index())
        {
            Put(sequence: index + 1, edit: header =>
            {
                header["day"] = day;
                header["night"] = night;
                header.Remove(propertyName: "elapsed").ShouldBeTrue();
            });
        }

        SaveEntry[] saves = [.. _store.List().Runs.ShouldHaveSingleItem().Saves];
        saves.ShouldAllBe(elementPredicate: save => save.Loadable && save.Header != null && save.Header.Elapsed == 0);
        Leave(day: 5, minutes: 130).ShouldBe(
                expected: ["00000003-exit.kzsave", "00000004-exit.kzsave", "00000005-exit.kzsave"]);
    }

    /// <summary>
    /// A damaged exit save counts as older, whatever its header says: a cut one, a changed one, one that belongs to
    /// another place, and one without any header.
    /// </summary>
    [Fact]
    public void Leave_DamagedExitSave_CountsAsOlder()
    {
        for (int sequence = 1; sequence <= 4; sequence++)
        {
            Put(sequence: sequence, edit: header => header["day"] = 50);
        }

        byte[] file = File.ReadAllBytes(path: PathOf(sequence: 1));
        File.WriteAllBytes(path: PathOf(sequence: 1), bytes: file[..^1]);
        file = File.ReadAllBytes(path: PathOf(sequence: 2));
        file[^9] ^= 1;
        File.WriteAllBytes(path: PathOf(sequence: 2), bytes: file);
        File.Copy(sourceFileName: PathOf(sequence: 4), destFileName: PathOf(sequence: 3), overwrite: true);
        File.WriteAllText(path: PathOf(sequence: 4), contents: "KZSAVE01");
        Leave(day: 2, minutes: 40).ShouldBe(expected: ["00000005-exit.kzsave"]);
        _store.RetentionFault.ShouldBeNull();
    }

    /// <summary>
    /// An exit save of another release is no damaged one. This game cannot load it, but the other one can, so it stays
    /// while it is further.
    /// </summary>
    [Fact]
    public void Leave_ExitSaveOfAnotherRelease_StaysWhileItIsFurther()
    {
        Put(sequence: 1, edit: header =>
        {
            header["day"] = 9;
            header["compatibility"] = 2;
        });
        Leave(day: 8, minutes: 240).Length.ShouldBe(expected: 2);
        Leave(day: 10, minutes: 300).ShouldBe(expected: ["00000003-exit.kzsave"]);
    }

    /// <summary>
    /// A later release wrote a larger save than this one allows. It is not damaged, so it stays while it is further.
    /// </summary>
    [Fact]
    public void Leave_LargerExitSaveOfALaterRelease_StaysWhileItIsFurther()
    {
        Put(sequence: 1, edit: header =>
        {
            header["day"] = 9;
            header["bodyLimit"] = SaveContainer.MaximumBodyBytes + 1;
        });
        Leave(day: 8, minutes: 240).Length.ShouldBe(expected: 2);
        Leave(day: 10, minutes: 300).ShouldBe(expected: ["00000003-exit.kzsave"]);
    }

    /// <summary>
    /// The old exit save goes only after the new one has its name. When the new one fails, the old ones have the same
    /// bytes as before.
    /// </summary>
    [Fact]
    public void Leave_NewSaveFails_KeepsTheOldOnes()
    {
        _ = Leave(day: 12, minutes: 360);
        _ = Leave(day: 4, minutes: 120);
        string[] before = SaveStoreTests.Bytes(folder: _folder);
        var broken = new SaveStore(directory: _folder, publish: (_, _) => throw new IOException(message: "injected"));
        _ = Should.Throw<SaveException>(actual: () => broken.Write(header: Facts(day: 20, minutes: 600, night: false),
                run: SaveStoreTests.Run));
        SaveStoreTests.Bytes(folder: _folder).ShouldBe(expected: before);

        string[] during = [];
        var watched = new SaveStore(directory: _folder, publish: (temporary, target) =>
        {
            File.Move(sourceFileName: temporary, destFileName: target);
            during = Names();
        });
        _ = watched.Write(header: Facts(day: 20, minutes: 600, night: false), run: SaveStoreTests.Run);
        during.Length.ShouldBe(expected: 3);
        Names().ShouldBe(expected: ["00000003-exit.kzsave"]);
    }

    /// <summary>The service writes the time of the run into the header, and it is the one of the content.</summary>
    [Fact]
    public void Save_ThroughTheService_NamesTheTimeOfTheRun()
    {
        using var bench = new SaveServiceBench();
        bench.Save(kind: SaveKind.Exit).ShouldBe(expected: SaveAnswer.Started);
        bench.Settle();
        SaveHeader header = bench.Service.Report.Last.ShouldNotBeNull().Header.ShouldNotBeNull();
        JsonNode body = JsonNode.Parse(utf8Json: bench.LastBody()).ShouldNotBeNull();
        header.Elapsed.ShouldBeGreaterThan(expected: 0);
        header.Elapsed.ShouldBe(expected: body["run"].ShouldNotBeNull()["Elapsed"].ShouldNotBeNull().GetValue<long>());
    }

    /// <summary>Deletes the folder of the test.</summary>
    public void Dispose()
    {
        SaveListTests.Clear(folder: _folder);
    }

    private const string Manual = "00000001-manual.kzsave";
    private readonly string _folder = SaveStoreTests.Folder();
    private readonly SaveStore _store;
    private long _clock = 1_800_000_000;

    /// <summary>Leaves the run at this moment and gives the names of the files that are left.</summary>
    private string[] Leave(int day, int minutes, bool night = false)
    {
        _ = _store.Write(header: Facts(day: day, minutes: minutes, night: night), run: SaveStoreTests.Run);
        return Names();
    }

    private SaveHeader Facts(int day, int minutes, bool night)
    {
        return SaveStoreTests.Facts(kind: SaveKind.Exit, savedAt: _clock++) with
        {
            Day = day,
            Night = night,
            Elapsed = minutes * 60_000L,
        };
    }

    /// <summary>Puts an exit save with a changed header into the folder.</summary>
    private void Put(long sequence, Action<JsonObject> edit)
    {
        (JsonObject header, byte[] packed) = SaveFileTests.Parts(file: SaveFileTests.Named(
                runId: SaveStoreTests.RunId, sequence: sequence, kind: SaveKind.Exit, savedAt: _clock++,
                name: "Second summer"));
        edit(obj: header);
        _ = Directory.CreateDirectory(path: Path.Combine(path1: _folder, path2: SaveStoreTests.RunId));
        File.WriteAllBytes(path: PathOf(sequence: sequence), bytes: SaveFileTests.Joined(
                header: Encoding.UTF8.GetBytes(s: header.ToJsonString()), packed: packed));
    }

    private string PathOf(long sequence)
    {
        return Path.Combine(path1: _folder, path2: SaveStoreTests.RunId, path3: FormattableString.Invariant(
                formattable: $"{sequence:D8}-exit.kzsave"));
    }

    private string[] Names()
    {
        return [.. Directory.EnumerateFiles(path: Path.Combine(path1: _folder, path2: SaveStoreTests.RunId)).Select(
                selector: path => Path.GetFileName(path: path)).Order(comparer: StringComparer.Ordinal)];
    }
}
