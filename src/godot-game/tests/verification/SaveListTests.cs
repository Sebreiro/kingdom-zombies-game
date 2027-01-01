using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Saves;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves what the list of the saves shows, and that a deletion takes only what it names.</summary>
[Trait("Tier", "1")]
public sealed class SaveListTests : IDisposable
{
    /// <summary>
    /// E-10: names in Cyrillic, in Japanese and with an emoji are listed as they were typed. Two runs with one name are
    /// two runs. A row has only a label, because a console may turn these letters into signs that break the list of the
    /// tests.
    /// </summary>
    [Theory]
    [InlineData("cyrillic")]
    [InlineData("japanese")]
    [InlineData("emoji")]
    public void Phase09_E010_SameName_TwoRuns(string letters)
    {
        string name = letters switch
        {
            "cyrillic" => "\u0417\u0438\u043C\u043E\u0432\u043A\u0430 2",
            "japanese" => "\u6620\u753B\u592A\u90CE",
            _ => "Camp \U0001F9DF\u200D\u2642\uFE0F <b>/..\\",
        };
        foreach (string runId in new[] { First, Second })
        {
            _ = Store().Write(header: SaveStoreTests.Facts() with { RunId = runId, RunName = name },
                    run: SaveStoreTests.Run);
        }

        RunEntry[] runs = [.. Store().List().Runs];
        runs.Select(selector: run => run.RunId).ShouldBe(expected: [First, Second]);
        runs.ShouldAllBe(elementPredicate: run => StringComparer.Ordinal.Equals(x: run.Name, y: name)
                && run.Saves.Length == 1 && run.Saves[0].Loadable);
        string.Concat(values: SaveStoreTests.Bytes(folder: _folder)).ShouldNotContain(expected: name);
    }

    /// <summary>
    /// E-11: the newest save is the first one, and equal times go by number. Runs go by their newest save.
    /// </summary>
    [Fact]
    public void Phase09_E011_EqualTimes_OrderByNumber()
    {
        Put(sequence: 1, savedAt: 500);
        Put(sequence: 2, savedAt: 300);
        Put(sequence: 3, savedAt: 500, kind: SaveKind.Dawn);
        Put(sequence: 4, savedAt: 400);
        Put(sequence: 1, savedAt: 600, runId: Second);
        RunEntry[] runs = [.. Store().List().Runs];
        runs.Select(selector: run => run.RunId).ShouldBe(expected: [Second, First]);
        runs[1].Saves.Select(selector: save => save.Sequence).ShouldBe(expected: [3, 1, 4, 2]);
        runs[1].Saves.Select(selector: save => save.SavedAt).ShouldBe(expected: [500, 500, 400, 300]);
        runs[1].Saves[0].Kind.ShouldBe(expected: SaveKind.Dawn);
    }

    /// <summary>
    /// E-12: the file of a listed save is gone. Deleting it is no error, also when the whole folder is gone. A load
    /// says that it is gone.
    /// </summary>
    [Fact]
    public void Phase09_E012_FileIsGone_NoError()
    {
        Put(sequence: 1);
        Put(sequence: 2);
        SaveEntry[] saves = [.. Store().List().Runs[0].Saves];
        File.Delete(path: PathOf(sequence: 2));
        Should.Throw<SaveException>(actual: () => Store().Read(entry: saves[0])).Reason.ShouldBe(
                expected: SaveReason.Gone);
        Store().Delete(entry: saves[0]).ShouldBe(expected: SaveReason.None);
        File.Exists(path: PathOf(sequence: 1)).ShouldBeTrue();
        Directory.Delete(path: _folder, recursive: true);
        Should.Throw<SaveException>(actual: () => Store().Read(entry: saves[1])).Reason.ShouldBe(
                expected: SaveReason.Gone);
        Store().Delete(entry: saves[1]).ShouldBe(expected: SaveReason.None);
        Store().DeleteRun(runId: First).ShouldBe(expected: SaveReason.None);
    }

    /// <summary>
    /// E-13: one file is damaged and one is locked by another program. Both are listed with their reason and the time
    /// of their files, and all others are listed as usual.
    /// </summary>
    [Fact]
    public void Phase09_E013_OneUnreadable_TheOthersStay()
    {
        Put(sequence: 1, savedAt: 500, name: "Older name");
        Put(sequence: 2, savedAt: 600, name: "Newer name");
        Put(sequence: 3);
        File.WriteAllText(path: PathOf(sequence: 3), contents: "KZSAVE01 but no more than that");
        Put(sequence: 4);
        Put(sequence: 1, savedAt: 550, runId: Second);
        var store = new SaveStore(directory: _folder, modified: path => path.EndsWith(value: "3-manual.kzsave",
                comparisonType: StringComparison.Ordinal) ? 700 : 100);
        using (new FileStream(path: PathOf(sequence: 4), mode: FileMode.Open, access: FileAccess.Read,
                share: FileShare.None))
        {
            RunListing listing = store.List();
            listing.Reason.ShouldBe(expected: SaveReason.None);
            listing.Runs.Length.ShouldBe(expected: 2);
            listing.Runs[0].Name.ShouldBe(expected: "Newer name");
            listing.Runs[0].Saves.Select(selector: save => (save.Sequence, save.Reason, save.SavedAt)).ShouldBe(
                    expected: [(3, SaveReason.Changed, 700), (2, SaveReason.None, 600), (1, SaveReason.None, 500),
                        (4, SaveReason.Read, 100)]);
            listing.Runs[0].Saves[0].Header.ShouldBeNull();
            Should.Throw<SaveException>(actual: () => store.Read(entry: listing.Runs[0].Saves[3])).Reason.ShouldBe(
                    expected: SaveReason.Read);
        }

        Store().List().Runs[0].Saves.Count(predicate: save => save.Loadable).ShouldBe(expected: 3);
    }

    /// <summary>
    /// E-20: a killed save left half a temporary file, and one half under its real name. The first is not listed, the
    /// second is not valid. A run with nothing but a temporary file is no run; its next save is the first one and
    /// removes the leftover.
    /// </summary>
    [Fact]
    public void Phase09_E020_LeftoverOfAKilledSave_IsNotListed()
    {
        Put(sequence: 1);
        Put(sequence: 2);
        byte[] file = File.ReadAllBytes(path: PathOf(sequence: 1));
        string leftover = "." + Guid.NewGuid().ToString(format: "N") + ".tmp";
        File.WriteAllBytes(path: PathOf(sequence: 3), bytes: file[..(file.Length / 2)]);
        File.WriteAllBytes(path: Path.ChangeExtension(path: PathOf(sequence: 4), extension: null) + leftover,
                bytes: file[..(file.Length / 2)]);
        string alone = Path.ChangeExtension(path: PathOf(sequence: 1, runId: Second), extension: null) + leftover;
        _ = Directory.CreateDirectory(path: Path.Combine(path1: _folder, path2: Second));
        File.WriteAllBytes(path: alone, bytes: file[..(file.Length / 2)]);
        string[] before = SaveStoreTests.Bytes(folder: _folder);

        RunEntry run = Store().List().Runs.ShouldHaveSingleItem();
        run.RunId.ShouldBe(expected: First);
        run.Saves.Select(selector: save => (save.Sequence, save.Reason)).ShouldBe(expected: [(3, SaveReason.Cut),
            (2, SaveReason.None), (1, SaveReason.None)], ignoreOrder: true);
        SaveStoreTests.Bytes(folder: _folder).ShouldBe(expected: before);
        Store().Write(header: SaveStoreTests.Facts() with { RunId = Second }, run: SaveStoreTests.Run).Sequence
                .ShouldBe(expected: 1);
        File.Exists(path: alone).ShouldBeFalse();
        Directory.GetFiles(path: Path.Combine(path1: _folder, path2: Second)).Length.ShouldBe(expected: 1);
    }

    /// <summary>
    /// A temporary file may belong to another game that is saving now. It stays for ten minutes. Then the next save of
    /// any run removes it, from a run with a save and from one whose first save never ended. A save and a file of
    /// somebody else stay.
    /// </summary>
    [Theory]
    [InlineData(-599, true)]
    [InlineData(599, true)]
    [InlineData(-600, false)]
    [InlineData(600, false)]
    public void Leftover_OfAnotherGame_StaysForTenMinutes(int age, bool stays)
    {
        const string Third = "00000000000000000000000000000003";
        const string Saved = "00000000000000000000000000000004";
        SaveEntry other = new SaveStore(directory: _folder).Write(header: SaveStoreTests.Facts() with { RunId = Saved },
                run: SaveStoreTests.Run);
        string leftover = "00000009-manual." + Guid.NewGuid().ToString(format: "N") + ".tmp";
        string[] left = [.. new[] { First, Second, Third, Saved }.Select(selector: run => Path.Combine(
                path1: _folder, path2: run, path3: leftover))];
        foreach (string path in left)
        {
            _ = Directory.CreateDirectory(path: Path.GetDirectoryName(path: path).ShouldNotBeNull());
            File.WriteAllText(path: path, contents: "half");
        }

        string note = Path.Combine(path1: _folder, path2: Third, path3: "note.txt");
        File.WriteAllText(path: note, contents: "mine");
        SaveHeader facts = SaveStoreTests.Facts() with { RunId = First };
        var store = new SaveStore(directory: _folder, modified: _ => facts.SavedAt + age);
        _ = store.Write(header: facts, run: SaveStoreTests.Run);
        left.ShouldAllBe(elementPredicate: path => File.Exists(path: path) == stays);
        Directory.Exists(path: Path.Combine(path1: _folder, path2: Second)).ShouldBe(expected: stays);
        File.Exists(path: note).ShouldBeTrue();
        store.List().Runs.Single(predicate: run => string.Equals(a: run.RunId, b: Saved, comparisonType:
                StringComparison.Ordinal)).Saves.ShouldHaveSingleItem().Sequence.ShouldBe(expected: other.Sequence);
    }

    /// <summary>
    /// The clock of a computer can be so wrong that a file has no time that a player could read. The list then says
    /// nothing about the time and stays usable.
    /// </summary>
    [Theory]
    [InlineData(-1, 0)]
    [InlineData(long.MinValue, 0)]
    [InlineData(253_402_300_799, 253_402_300_799)]
    [InlineData(253_402_300_800, 0)]
    public void List_DamagedSaveWithAStrangeTime_ShowsNoTime(long modified, long shown)
    {
        Put(sequence: 1);
        File.WriteAllText(path: PathOf(sequence: 1), contents: "KZSAVE01");
        new SaveStore(directory: _folder, modified: _ => modified).List().Runs.ShouldHaveSingleItem().Saves
                .ShouldHaveSingleItem().SavedAt.ShouldBe(expected: shown);
    }

    /// <summary>
    /// Folders and files whose names differ from the exact form are not seen, and nothing of them is read or deleted.
    /// </summary>
    [Fact]
    public void List_CraftedNames_AreNotSeen()
    {
        Put(sequence: 1);
        byte[] file = File.ReadAllBytes(path: PathOf(sequence: 1));
        foreach (string folder in new[] { First.Replace(oldChar: '0', newChar: 'A'), First[..31], First + "0",
            "..x", "g" + First[..31], "saves" })
        {
            _ = Directory.CreateDirectory(path: Path.Combine(path1: _folder, path2: folder));
            File.WriteAllBytes(path: Path.Combine(path1: _folder, path2: folder, path3: "00000001-manual.kzsave"),
                    bytes: file);
        }

        foreach (string name in new[] { "000000002-manual.kzsave", "0000002-manual.kzsave", "00000000-manual.kzsave",
            "00000002-quick.kzsave", "00000002-Manual.kzsave", "00000003_manual.kzsave", "00000004-manual.save",
            "00000005-manual.kzsave.bak", "+0000006-manual.kzsave", "-kzsave", ".kzsave", "00000007-.kzsave" })
        {
            File.WriteAllBytes(path: Path.Combine(path1: _folder, path2: First, path3: name), bytes: file);
        }

        _ = Directory.CreateDirectory(path: PathOf(sequence: 8));
        string[] before = SaveStoreTests.Bytes(folder: _folder);
        SaveEntry save = Store().List().Runs.ShouldHaveSingleItem().Saves.ShouldHaveSingleItem();
        save.Sequence.ShouldBe(expected: 1);
        foreach (SaveEntry crafted in new[] { save with { RunId = ".." }, save with { RunId = First + "/../" + Second },
            save with { Sequence = 0 }, save with { Sequence = -1 }, save with { Sequence = 100_000_000 },
            save with { Kind = (SaveKind)7 } })
        {
            Store().Delete(entry: crafted).ShouldBe(expected: SaveReason.Delete);
            Should.Throw<SaveException>(actual: () => Store().Read(entry: crafted)).Reason.ShouldBe(
                    expected: SaveReason.Read);
        }

        Store().DeleteRun(runId: "..x").ShouldBe(expected: SaveReason.Delete);
        SaveStoreTests.Bytes(folder: _folder).ShouldBe(expected: before);
    }

    /// <summary>A linked run folder and a linked root are not followed, neither by a list nor by a deletion.</summary>
    [Fact]
    public void List_LinkedFolders_AreNotSeen()
    {
        Put(sequence: 1);
        string elsewhere = Path.Combine(path1: _folder, path2: "elsewhere");
        _ = Directory.CreateDirectory(path: elsewhere);
        string target = Path.Combine(path1: elsewhere, path2: "00000001-manual.kzsave");
        File.WriteAllBytes(path: target, bytes: SaveFileTests.Named(runId: Second, sequence: 1,
                kind: SaveKind.Manual, savedAt: 1, name: "Elsewhere"));
        Link(path: Path.Combine(path1: _folder, path2: Second), target: elsewhere);
        File.Exists(path: PathOf(sequence: 1, runId: Second)).ShouldBeTrue();
        SaveEntry save = Store().List().Runs.ShouldHaveSingleItem().Saves.ShouldHaveSingleItem();
        Should.Throw<SaveException>(actual: () => Store().Read(entry: save with { RunId = Second })).Reason.ShouldBe(
                expected: SaveReason.Read);
        Store().Delete(entry: save with { RunId = Second }).ShouldBe(expected: SaveReason.Delete);
        Store().DeleteRun(runId: Second).ShouldBe(expected: SaveReason.Delete);
        File.Exists(path: target).ShouldBeTrue();
        string root = Path.Combine(path1: _folder, path2: "root");
        Link(path: root, target: _folder);
        RunListing listing = new SaveStore(directory: root).List();
        listing.Runs.ShouldBeEmpty();
        listing.Reason.ShouldBe(expected: SaveReason.Read);
        Should.Throw<SaveException>(actual: () => new SaveStore(directory: root).Read(entry: save));
    }

    /// <summary>
    /// A link with the name of a save is not followed. Only its number counts, because the name is taken. A link to a
    /// folder is always tried. A link to a file is tried where the system lets the user make one: Windows needs a right
    /// for it. Each link is known by its path alone. Linux removes a link to a folder like a file, so only this check
    /// keeps it there.
    /// </summary>
    [Fact]
    public void List_LinkWithTheNameOfASave_IsNotSeen()
    {
        Put(sequence: 1);
        string folder = Path.Combine(path1: _folder, path2: "elsewhere");
        _ = Directory.CreateDirectory(path: folder);
        string target = Path.Combine(path1: folder, path2: "save.kzsave");
        File.WriteAllBytes(path: target, bytes: SaveFileTests.Named(runId: First, sequence: 3,
                kind: SaveKind.Manual, savedAt: 1, name: "Elsewhere"));
        Link(path: PathOf(sequence: 2), target: folder);
        int last = LinkFile(path: PathOf(sequence: 3), target: target) ? 3 : 2;
        foreach (string place in new[] { PathOf(sequence: 2), PathOf(sequence: last) })
        {
            SaveFolder.IsLink(place: new FileInfo(fileName: place)).ShouldBeTrue();
            SaveFolder.IsLink(place: new DirectoryInfo(path: place)).ShouldBeTrue();
        }

        foreach (string place in new[] { PathOf(sequence: 1), folder, PathOf(sequence: 4) })
        {
            SaveFolder.IsLink(place: new FileInfo(fileName: place)).ShouldBeFalse();
            SaveFolder.IsLink(place: new DirectoryInfo(path: place)).ShouldBeFalse();
        }

        SaveEntry save = Store().List().Runs.ShouldHaveSingleItem().Saves.ShouldHaveSingleItem();
        save.Sequence.ShouldBe(expected: 1);
        for (int sequence = 2; sequence <= last; sequence++)
        {
            SaveEntry link = save with { Sequence = sequence };
            Store().Delete(entry: link).ShouldBe(expected: SaveReason.Delete);
            Should.Throw<SaveException>(actual: () => Store().Read(entry: link)).Reason.ShouldBe(
                    expected: SaveReason.Read);
            Path.Exists(path: PathOf(sequence: sequence)).ShouldBeTrue();
        }

        File.Exists(path: target).ShouldBeTrue();
        Store().Write(header: SaveStoreTests.Facts(), run: SaveStoreTests.Run).Sequence.ShouldBe(expected: last + 1);
    }

    /// <summary>A link whose target is gone is still a link: it is not listed, not read and not deleted.</summary>
    [Fact]
    public void List_LinkWithoutTarget_IsNotSeen()
    {
        Put(sequence: 1);
        string folder = Path.Combine(path1: _folder, path2: "elsewhere");
        _ = Directory.CreateDirectory(path: folder);
        string place = PathOf(sequence: 2);
        Link(path: place, target: folder);
        Directory.Delete(path: folder);
        SaveFolder.IsLink(place: new FileInfo(fileName: place)).ShouldBeTrue();
        SaveEntry save = Store().List().Runs.ShouldHaveSingleItem().Saves.ShouldHaveSingleItem();
        save.Sequence.ShouldBe(expected: 1);
        SaveEntry link = save with { Sequence = 2 };
        Store().Delete(entry: link).ShouldBe(expected: SaveReason.Delete);
        Should.Throw<SaveException>(actual: () => Store().Read(entry: link)).Reason.ShouldBe(expected: SaveReason.Read);
        SaveFolder.IsLink(place: new FileInfo(fileName: place)).ShouldBeTrue();
    }

    /// <summary>
    /// A good save was copied into another run or got another number or kind. It is damaged in the list and in a load,
    /// and it gives its run no name.
    /// </summary>
    [Fact]
    public void List_MovedFile_IsChanged()
    {
        Put(sequence: 1, name: "The first run");
        foreach (string target in new[] { PathOf(sequence: 1, runId: Second), PathOf(sequence: 2),
            PathOf(sequence: 3, kind: SaveKind.Exit) })
        {
            _ = Directory.CreateDirectory(path: Path.GetDirectoryName(path: target).ShouldNotBeNull());
            File.Copy(sourceFileName: PathOf(sequence: 1), destFileName: target);
        }

        RunEntry[] runs = [.. Store().List().Runs];
        SaveEntry[] moved = [.. runs.SelectMany(selector: run => run.Saves).Where(predicate: save => !save.Loadable)];
        moved.Length.ShouldBe(expected: 3);
        foreach (SaveEntry save in moved)
        {
            save.Reason.ShouldBe(expected: SaveReason.Changed);
            save.Header.ShouldNotBeNull();
            Should.Throw<SaveException>(actual: () => Store().Read(entry: save)).Reason.ShouldBe(
                    expected: SaveReason.Changed);
        }

        runs.Single(predicate: run => StringComparer.Ordinal.Equals(x: run.RunId, y: First)).Name.ShouldBe(
                expected: "The first run");
        runs.Single(predicate: run => StringComparer.Ordinal.Equals(x: run.RunId, y: Second)).Name.ShouldBeNull();
    }

    /// <summary>Before the first save there is no folder. That is an empty list and no error.</summary>
    [Fact]
    public void List_NoFolder_IsEmpty()
    {
        RunListing listing = Store().List();
        listing.Runs.ShouldBeEmpty();
        listing.Reason.ShouldBe(expected: SaveReason.None);
        Directory.Exists(path: _folder).ShouldBeFalse();
    }

    /// <summary>A file stands where the folder should be. The list is empty and says why, and a save fails.</summary>
    [Fact]
    public void List_FolderIsAFile_NamesTheReason()
    {
        _ = Directory.CreateDirectory(path: _folder);
        string file = Path.Combine(path1: _folder, path2: "saves");
        File.WriteAllText(path: file, contents: "no folder");
        var store = new SaveStore(directory: file);
        RunListing listing = store.List();
        listing.Runs.ShouldBeEmpty();
        listing.Reason.ShouldBe(expected: SaveReason.Read);
        Should.Throw<SaveException>(actual: () => store.Write(header: SaveStoreTests.Facts(),
                run: SaveStoreTests.Run)).Reason.ShouldBe(expected: SaveReason.Write);
        File.ReadAllText(path: file).ShouldBe(expected: "no folder");
    }

    /// <summary>With the last save its folder and the leftovers in it go too, and not before.</summary>
    [Fact]
    public void Delete_LastSave_RemovesTheFolder()
    {
        Put(sequence: 1);
        Put(sequence: 2);
        string leftover = Path.ChangeExtension(path: PathOf(sequence: 3), extension: null) + "."
                + Guid.NewGuid().ToString(format: "N") + ".tmp";
        File.WriteAllText(path: leftover, contents: "half");
        SaveEntry[] saves = [.. Store().List().Runs[0].Saves];
        Store().Delete(entry: saves[0]).ShouldBe(expected: SaveReason.None);
        File.Exists(path: PathOf(sequence: saves[0].Sequence)).ShouldBeFalse();
        File.Exists(path: PathOf(sequence: saves[1].Sequence)).ShouldBeTrue();
        File.Exists(path: leftover).ShouldBeTrue();
        Store().Delete(entry: saves[1]).ShouldBe(expected: SaveReason.None);
        Directory.EnumerateFileSystemEntries(path: _folder).ShouldBeEmpty();
    }

    /// <summary>A file that is not from the game stays, and with it the folder.</summary>
    [Fact]
    public void Delete_ForeignFileInTheFolder_Stays()
    {
        Put(sequence: 1);
        string[] foreign = [Path.Combine(path1: _folder, path2: First, path3: "notes.txt"),
            Path.Combine(path1: _folder, path2: First, path3: "notes.tmp")];
        foreach (string path in foreign)
        {
            File.WriteAllText(path: path, contents: "mine");
        }

        Store().Delete(entry: Store().List().Runs[0].Saves[0]).ShouldBe(expected: SaveReason.None);
        Directory.GetFiles(path: Path.Combine(path1: _folder, path2: First)).Order(
                comparer: StringComparer.Ordinal).ShouldBe(expected: foreign.Order(
                        comparer: StringComparer.Ordinal));
        Store().List().Runs.ShouldBeEmpty();
    }

    /// <summary>All saves of one run go, the damaged one too, and no save of another run.</summary>
    [Fact]
    public void DeleteRun_AllSaves()
    {
        Put(sequence: 1);
        Put(sequence: 2, kind: SaveKind.Dawn);
        Put(sequence: 3, kind: SaveKind.Exit);
        File.WriteAllText(path: PathOf(sequence: 4), contents: "");
        Put(sequence: 1, runId: Second);
        Store().DeleteRun(runId: First).ShouldBe(expected: SaveReason.None);
        Directory.Exists(path: Path.Combine(path1: _folder, path2: First)).ShouldBeFalse();
        Store().List().Runs.ShouldHaveSingleItem().RunId.ShouldBe(expected: Second);
    }

    /// <summary>
    /// A program has a save open, so Windows does not delete it. The other saves of the run go. Linux deletes a file
    /// that is open, and the store then says that it is gone.
    /// </summary>
    [Fact]
    public void Delete_FileInUse_NamesTheReason()
    {
        Put(sequence: 1);
        Put(sequence: 2);
        SaveEntry save = Store().List().Runs[0].Saves.Single(predicate: row => row.Sequence == 1);
        using (new FileStream(path: PathOf(sequence: 1), mode: FileMode.Open, access: FileAccess.Read,
                share: FileShare.Read))
        {
            if (!OperatingSystem.IsWindows())
            {
                Store().Delete(entry: save).ShouldBe(expected: SaveReason.None);
                File.Exists(path: PathOf(sequence: 1)).ShouldBeFalse();
                return;
            }

            Store().Delete(entry: save).ShouldBe(expected: SaveReason.Delete);
            Store().DeleteRun(runId: First).ShouldBe(expected: SaveReason.Delete);
            File.Exists(path: PathOf(sequence: 2)).ShouldBeFalse();
        }

        Store().Read(entry: save).ShouldNotBeNull();
        Store().DeleteRun(runId: First).ShouldBe(expected: SaveReason.None);
    }

    /// <summary>Deletes the folder of the test.</summary>
    public void Dispose()
    {
        Clear(folder: _folder);
    }

    /// <summary>Deletes a folder of a test. Links go first, because a junction stops a whole deletion.</summary>
    internal static void Clear(string folder)
    {
        if (!Directory.Exists(path: folder))
        {
            return;
        }

        string[] places = [folder, .. Directory.GetDirectories(path: folder)];
        string[] links = [.. places.SelectMany(selector: place => Directory.GetDirectories(path: place)).Where(
                predicate: place => new DirectoryInfo(path: place).LinkTarget is not null)];
        foreach (string link in links.Where(predicate: Directory.Exists))
        {
            Directory.Delete(path: link, recursive: false);
        }

        Directory.Delete(path: folder, recursive: true);
    }

    /// <summary>Puts a good save into a folder without the store.</summary>
    internal static void Put(string folder, string runId, long sequence, SaveKind kind = SaveKind.Manual,
            long savedAt = 1_800_000_000, string name = "Second summer")
    {
        string path = PathIn(folder: folder, runId: runId, sequence: sequence, kind: kind);
        _ = Directory.CreateDirectory(path: Path.GetDirectoryName(path: path).ShouldNotBeNull());
        File.WriteAllBytes(path: path, bytes: SaveFileTests.Named(runId: runId, sequence: sequence, kind: kind,
                savedAt: savedAt, name: name));
    }

    /// <summary>Makes a link to a folder. On Windows it is a junction, which needs no right of its own.</summary>
    internal static void Link(string path, string target)
    {
        if (!OperatingSystem.IsWindows())
        {
            Directory.CreateSymbolicLink(path: path, pathToTarget: target).Exists.ShouldBeTrue();
            return;
        }

        var start = new ProcessStartInfo(fileName: "cmd.exe") { CreateNoWindow = true, UseShellExecute = false };
        foreach (string argument in new[] { "/c", "mklink", "/J", Path.GetFullPath(path: path),
            Path.GetFullPath(path: target) })
        {
            start.ArgumentList.Add(item: argument);
        }

        start.RedirectStandardOutput = true;
        using Process process = Process.Start(startInfo: start).ShouldNotBeNull();
        process.WaitForExit(milliseconds: 5000).ShouldBeTrue();
        process.ExitCode.ShouldBe(expected: 0);
    }

    private const string First = SaveStoreTests.RunId;
    private const string Second = "fedcba9876543210fedcba9876543210";
    private static readonly string[] _kinds = ["manual", "dawn", "exit"];
    private readonly string _folder = SaveStoreTests.Folder();

    /// <summary>Makes a link to a file. It gives false where the system does not let the user make one.</summary>
    private static bool LinkFile(string path, string target)
    {
        try
        {
            return File.CreateSymbolicLink(path: path, pathToTarget: target).LinkTarget is not null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string PathIn(string folder, string runId, long sequence, SaveKind kind)
    {
        return Path.Combine(path1: folder, path2: runId, path3: FormattableString.Invariant(
                formattable: $"{sequence:D8}-{_kinds[(int)kind]}.kzsave"));
    }

    private SaveStore Store()
    {
        return new SaveStore(directory: _folder);
    }

    private void Put(long sequence, long savedAt = 1_800_000_000, SaveKind kind = SaveKind.Manual,
            string runId = First, string name = "Second summer")
    {
        Put(folder: _folder, runId: runId, sequence: sequence, kind: kind, savedAt: savedAt, name: name);
    }

    private string PathOf(long sequence, string runId = First, SaveKind kind = SaveKind.Manual)
    {
        return PathIn(folder: _folder, runId: runId, sequence: sequence, kind: kind);
    }
}
