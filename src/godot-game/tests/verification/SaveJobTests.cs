using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Saves;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what the one worker of the save folder does with each kind of job and with a run that no save can hold.
/// </summary>
[Trait("Tier", "1")]
public sealed class SaveJobTests
{
    /// <summary>
    /// A run has two items in one cell, so no load would take its save. The save fails before anything is moved, and
    /// only the log has the code of the reader.
    /// </summary>
    [Fact]
    public void Save_ReaderRefuses_IsChanged()
    {
        using var bench = new SaveServiceBench();
        bench.Save();
        bench.Settle();
        SaveEntry last = bench.Service.Report.Last.ShouldNotBeNull();
        string[] before = bench.Bytes();
        RunPublication good = bench.Session.Publication;
        InventoryItem[] stash = [.. good.Inventory.InStash.Take(count: 2)];
        bench.Session.Publication = With(root: good, items: good.Inventory.Items.Replace(oldValue: stash[1],
                newValue: stash[1] with { Location = stash[0].Location }));
        bench.Save();
        bench.Settle();
        (bench.Service.Report.Stage, bench.Service.Report.Reason).ShouldBe(expected:
                (SaveStage.Failed, SaveReason.Changed));
        bench.Service.Report.Last.ShouldBe(expected: last);
        bench.Log.ShouldHaveSingleItem().ShouldContain(expected: "RUN_SNAPSHOT_INVENTORY");
        bench.Bytes().ShouldBe(expected: before);
        bench.Session.Publication = good;
        bench.Save();
        bench.Settle();
        bench.Service.Report.Stage.ShouldBe(expected: SaveStage.Done);
    }

    /// <summary>
    /// Every job of the folder runs alone and in the order it was asked. The answers come from the step on the main
    /// thread.
    /// </summary>
    [Fact]
    public void Jobs_Mixed_RunOneAfterTheOther()
    {
        using var bench = new SaveServiceBench();
        List<string> answers = [];
        bench.Save(ended: reason => answers.Add(item: "save " + reason));
        bench.Service.List(done: listing => answers.Add(item: "list " + listing.Runs[0].Saves.Length));
        bench.Settle();
        SaveEntry entry = bench.Service.Report.Last.ShouldNotBeNull();
        bench.Service.Load(entry: entry, done: (run, reason, fault) => answers.Add(item: "load " + reason
                + (run is null) + (fault is null)));
        bench.Service.Delete(entry: entry, done: reason => answers.Add(item: "delete " + reason));
        bench.Service.DeleteRun(runId: SaveStoreTests.RunId, done: reason => answers.Add(item: "clear " + reason));
        answers.ShouldBe(expected: ["save None"]);
        foreach (string[] expected in new string[][] { ["list 1"], ["load NoneFalseTrue"], ["delete None"],
            ["clear None"] })
        {
            bench.Work.Count.ShouldBe(expected: 1);
            answers.Clear();
            bench.Work.Dequeue()();
            answers.ShouldBeEmpty();
            bench.Step();
            answers.ShouldBe(expected: expected);
        }

        bench.Work.ShouldBeEmpty();
        bench.Names().ShouldBeEmpty();
    }

    /// <summary>
    /// A load hands over the reason and the error of a wrong rule file. A file that is gone has no such error.
    /// </summary>
    [Fact]
    public void Load_WrongRuleFileOrNoFile_NamesTheReason()
    {
        using var bench = new SaveServiceBench();
        bench.Save();
        bench.Settle();
        SaveEntry entry = bench.Service.Report.Last.ShouldNotBeNull();
        string path = Path.Combine(path1: bench.Folder, path2: SaveStoreTests.RunId, path3: bench.Names()[0]);
        List<(SavedRun? run, SaveReason reason, string? fault)> answers = [];
        void Answer(SavedRun? run, SaveReason reason, InvalidDataException? fault)
        {
            answers.Add(item: (run, reason, fault?.Message));
        }

        File.WriteAllBytes(path: path, bytes: SaveFileTests.BrokenRules());
        bench.Service.Load(entry: entry, done: Answer);
        bench.Settle();
        (answers[0].run, answers[0].reason).ShouldBe(expected: (null, SaveReason.Changed));
        answers[0].fault.ShouldNotBeNull().ShouldStartWith(expected: "RUN_DEFINITION_INVALID");
        File.Delete(path: path);
        bench.Service.Load(entry: entry, done: Answer);
        bench.Settle();
        answers[1].ShouldBe(expected: (null, SaveReason.Gone, null));
    }

    /// <summary>An old autosave cannot be removed. The new save is good, and only the log tells the fault.</summary>
    [Fact]
    public void Save_OldAutosaveStays_IsStillDone()
    {
        using var bench = new SaveServiceBench();
        foreach (long sequence in new long[] { 1, 2, 3 })
        {
            SaveListTests.Put(folder: bench.Folder, runId: SaveStoreTests.RunId, sequence: sequence,
                    kind: SaveKind.Dawn);
        }

        string folder = Path.Combine(path1: bench.Folder, path2: SaveStoreTests.RunId);
        bench.Published = _ =>
        {
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(path: folder, mode: UnixFileMode.UserRead | UnixFileMode.UserExecute);
            }
        };
        using (new FileStream(path: Path.Combine(path1: folder, path2: "00000001-dawn.kzsave"), mode: FileMode.Open,
                access: FileAccess.Read, share: FileShare.Read))
        {
            bench.Save(kind: SaveKind.Dawn);
            bench.Settle();
        }

        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path: folder, mode: UnixFileMode.UserRead | UnixFileMode.UserWrite
                    | UnixFileMode.UserExecute);
        }

        (bench.Service.Report.Stage, bench.Service.Report.Reason).ShouldBe(expected:
                (SaveStage.Done, SaveReason.None));
        bench.Log.ShouldHaveSingleItem().ShouldContain(expected: "00000001-dawn.kzsave");
        bench.Names().Length.ShouldBe(expected: 4);
    }

    /// <summary>A name is cut to 256 units and never inside a letter of two units. A save takes it.</summary>
    [Theory]
    [InlineData(256, false, 256)]
    [InlineData(257, false, 256)]
    [InlineData(255, true, 255)]
    public void Fit_LongName_CanBeSaved(int letters, bool emoji, int kept)
    {
        using var bench = new SaveServiceBench();
        string name = new string(c: 'n', count: letters) + (emoji ? "\U0001F9DF" : "");
        bench.Run = bench.Named(name: "  " + name + " ");
        bench.Run.Name.ShouldBe(expected: name[..kept]);
        bench.Save();
        bench.Settle();
        bench.Store.Read(entry: bench.Service.Report.Last.ShouldNotBeNull()).ShouldNotBeNull();
        bench.Service.Report.Last.ShouldNotBeNull().Header.ShouldNotBeNull().RunName.ShouldBe(
                expected: name[..kept]);
    }

    internal static RunPublication With(RunPublication root, ImmutableArray<InventoryItem> items)
    {
        RunInventory old = root.Inventory;
        return new RunPublication(snapshot: root.Snapshot, world: root.World,
                elapsedMilliseconds: root.ElapsedMilliseconds, definitions: root.Definitions,
                population: root.Population, inventory: new RunInventory(items: items, stashGrid: old.StashGrid,
                        stashPageCount: old.StashPageCount, nextItemId: old.NextItemId,
                        quickReferences: old.QuickReferences, savedLayout: old.SavedLayout), combat: root.Combat,
                loot: root.Loot, succession: root.Succession, camp: root.Camp, campaign: root.Campaign);
    }
}
