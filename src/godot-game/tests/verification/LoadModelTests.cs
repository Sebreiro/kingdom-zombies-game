using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Setup;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the rules of the Load screen: its rows, its selection, its focus, its question and its texts.
/// </summary>
[Trait("Tier", "1")]
public sealed class LoadModelTests
{
    /// <summary>The newest save of the newest run is selected, and Enter twice loads it alone.</summary>
    [Fact]
    public void Take_Saves_SelectsTheNewestOne()
    {
        LoadModel model = Model(runs: [Run(id: "b", saves: [Good(sequence: 3), Good(sequence: 1)]), Run(id: "a")]);
        (model.Focus, model.Run?.RunId, model.Save?.Sequence).ShouldBe(expected: (LoadFocus.Saves, Id(id: "b"), 3L));
        model.Runs.Select(selector: row => row.Selected).ShouldBe(expected: [true, false]);
        model.Saves.Select(selector: row => row.Selected).ShouldBe(expected: [true, false]);
        model.Look(target: LoadFocus.Solo);
        model.Press(key: RunMenuKey.Accept).ShouldBe(expected: LoadAction.Solo);
    }

    /// <summary>A list and a run that come after the player left change nothing.</summary>
    [Fact]
    public void Answers_AfterTheVisit_AreDropped()
    {
        using var bench = new SaveServiceBench();
        bench.Save();
        bench.Settle();
        SaveEntry save = bench.Service.Report.Last.ShouldNotBeNull();
        List<SavedRun> opened = [];
        var visit = new LoadVisit(model: Fresh(), saves: bench.Service, load: (_, _) => { }, back: () => { });
        visit.Open();
        visit.Close();
        visit.Open();
        bench.Settle();
        visit.Model.Listed.ShouldBeFalse();
        bench.Settle();
        visit.Model.Runs.Length.ShouldBe(expected: 1);
        visit.Read(entry: save, start: opened.Add);
        visit.Close();
        bench.Settle();
        opened.ShouldBeEmpty();
        visit.Open();
        bench.Settle();
        visit.Read(entry: save, start: opened.Add);
        bench.Settle();
        opened.Count.ShouldBe(expected: 1);
    }

    /// <summary>Gives the 32 digits of a run from one letter.</summary>
    internal static string Id(string id)
    {
        return id.PadRight(totalWidth: 32, paddingChar: '0');
    }

    internal static SaveEntry Good(long sequence, long? savedAt = null, SaveKind kind = SaveKind.Manual)
    {
        return new SaveEntry
        {
            RunId = Id(id: "a"),
            Sequence = sequence,
            Kind = kind,
            Header = new SaveHeader
            {
                Release = "0.1.0",
                RunId = Id(id: "a"),
                RunName = "Second summer",
                Kind = kind,
                Day = 4,
                Night = false,
                Victory = false,
                SavedAt = savedAt ?? 1000 + sequence,
                Sequence = sequence,
                Format = 1,
                Compatibility = 1,
            },
            Reason = SaveReason.None,
            SavedAt = savedAt ?? 1000 + sequence,
        };
    }

    internal static RunEntry Run(string id = "a", string? name = "Second summer", params SaveEntry[] saves)
    {
        return new RunEntry
        {
            RunId = Id(id: id),
            Name = name,
            Saves = [.. (saves.Length > 0 ? saves : [Good(sequence: 1)]).Select(selector: save => save with
            {
                RunId = Id(id: id),
            })],
        };
    }

    internal static LoadModel Fresh()
    {
        return new LoadModel(copy: CampClockTests.Copy(), text: new SaveText(copy: CampClockTests.Copy(),
                time: seconds => "t" + seconds.ToString(provider: CultureInfo.InvariantCulture)));
    }

    /// <summary>Gives a model that has just got this list.</summary>
    internal static LoadModel Model(params ImmutableArray<RunEntry> runs)
    {
        LoadModel model = Fresh();
        model.Open();
        model.Take(listing: new RunListing { Runs = runs, Reason = SaveReason.None });
        return model;
    }
}
