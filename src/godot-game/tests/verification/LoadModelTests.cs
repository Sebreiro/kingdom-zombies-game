using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Setup;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.LoadBench;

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
        LoadModel model = Model(runs: [Run(id: "b", saves: [Good(sequence: 3), Good(sequence: 1)]), Run()]);
        (model.Focus, model.Run?.RunId, model.Save?.Sequence).ShouldBe(expected: (LoadFocus.Saves, Id(id: "b"), 3L));
        model.Runs.Select(selector: row => row.Selected).ShouldBe(expected: [true, false]);
        model.Saves.Select(selector: row => row.Selected).ShouldBe(expected: [true, false]);
        model.Heading.ShouldBe(expected: "Saves of \"Second summer\"");
        Press(model: model, keys: [RunMenuKey.Accept]).ShouldBe(expected: LoadAction.None);
        model.Focus.ShouldBe(expected: LoadFocus.Solo);
        Press(model: model, keys: [RunMenuKey.Accept]).ShouldBe(expected: LoadAction.Solo);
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
        visit.Open(now: 0);
        visit.Close();
        visit.Open(now: 0);
        bench.Settle();
        visit.Model.Listed.ShouldBeFalse();
        bench.Settle();
        visit.Model.Runs.Length.ShouldBe(expected: 1);
        visit.Read(entry: save, start: opened.Add);
        visit.Close();
        bench.Settle();
        opened.ShouldBeEmpty();
        visit.Open(now: 0);
        bench.Settle();
        visit.Read(entry: save, start: opened.Add);
        bench.Settle();
        opened.Count.ShouldBe(expected: 1);
    }

    /// <summary>
    /// A large save takes a while to read. Escape and Back leave the screen in this time, every other press waits, and
    /// the run that comes later opens nothing.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Back_WhileASaveIsRead_Leaves(bool mouse)
    {
        using var bench = new SaveServiceBench();
        bench.Save();
        bench.Settle();
        List<SavedRun> opened = [];
        LoadVisit? visit = null;
        visit = new LoadVisit(model: Fresh(), saves: bench.Service, load: (entry, _) => visit?.Read(entry: entry,
                start: opened.Add), back: () => visit?.Close());
        visit.Open(now: 0);
        bench.Settle();
        visit.Do(action: visit.Model.Click(target: LoadFocus.Solo, row: 0));
        Press(model: visit.Model, keys: [RunMenuKey.Accept, RunMenuKey.Forward, RunMenuKey.Clear]).ShouldBe(
                expected: LoadAction.None);
        visit.Model.Click(target: LoadFocus.Hosted, row: 0).ShouldBe(expected: LoadAction.None);
        visit.Do(action: mouse ? visit.Model.Click(target: LoadFocus.Back, row: 0)
                : Press(model: visit.Model, keys: [RunMenuKey.Escape]));
        visit.Shown.ShouldBeFalse();
        bench.Settle();
        opened.ShouldBeEmpty();
        visit.Open(now: 0);
        bench.Settle();
        visit.Do(action: visit.Model.Click(target: LoadFocus.Solo, row: 0));
        bench.Settle();
        opened.Count.ShouldBe(expected: 1);
    }

    /// <summary>One bad save hides no other one. It has its status and its reason, and it cannot be loaded.</summary>
    [Fact]
    public void Rows_BadSaves_NameTheirStateAndCannotBeLoaded()
    {
        SaveEntry other = Bad(sequence: 1, reason: SaveReason.Release, facts: true);
        LoadModel model = Model(runs: [Run(saves: [Good(sequence: 5), Bad(sequence: 4, reason: SaveReason.Cut),
            Bad(sequence: 3, reason: SaveReason.Empty), Bad(sequence: 2, reason: SaveReason.Changed),
            other with { Header = other.Header.ShouldNotBeNull() with { Release = "1.0.0", Compatibility = 2 } }])]);
        (string status, bool bad, string message)[] expected =
        [
            ("Compatible", false, ""),
            ("Damaged", true, "This save is damaged: The file is incomplete."),
            ("Damaged", true, "This save is damaged: The file is empty."),
            ("Damaged", true, "This save is damaged: The content of the file is wrong."),
            ("Incompatible", true, "This save is from release 1.0.0. This game cannot load it."),
        ];
        model.Saves.Length.ShouldBe(expected: 5);
        for (int at = 0; at < 5; at++)
        {
            model.Click(target: LoadFocus.Saves, row: at);
            (model.Saves[at].Second.Split(separator: " · ")[^1], model.Saves[at].Bad, model.Message).ShouldBe(
                    expected: expected[at]);
            (model.Enabled(target: LoadFocus.Solo), model.Enabled(target: LoadFocus.Hosted),
                    model.Enabled(target: LoadFocus.DeleteSave)).ShouldBe(expected: (at == 0, at == 0, true));
        }

        model.Click(target: LoadFocus.Solo, row: 0).ShouldBe(expected: LoadAction.None);
        model.Click(target: LoadFocus.Hosted, row: 0).ShouldBe(expected: LoadAction.None);
        Press(model: model, keys: [RunMenuKey.Raise, RunMenuKey.Accept]).ShouldBe(expected: LoadAction.None);
        model.Focus.ShouldBe(expected: LoadFocus.Saves);
    }

    /// <summary>A load that fails says why until another row is selected. The row stays as it is.</summary>
    [Fact]
    public void Refuse_AfterALoad_KeepsTheRowAndNamesTheReason()
    {
        LoadModel model = Model(runs: [Run(saves: [Good(sequence: 2), Good(sequence: 1)])]);
        string row = model.Saves[0].Second;
        model.Click(target: LoadFocus.Hosted, row: 0).ShouldBe(expected: LoadAction.Hosted);
        model.Click(target: LoadFocus.Solo, row: 0).ShouldBe(expected: LoadAction.None);
        Press(model: model, keys: [RunMenuKey.Accept]).ShouldBe(expected: LoadAction.None);
        model.Refuse(reason: SaveReason.UnknownContent);
        const string Text = "Manual save · Day 4 was not loaded: It needs content that this game does not have.";
        (model.Message, model.Reason, model.Saves[0].Second, model.Focus).ShouldBe(expected:
                (Text, SaveReason.UnknownContent, row, LoadFocus.Saves));
        model.Click(target: LoadFocus.Saves, row: 0);
        model.Message.ShouldBe(expected: Text);
        model.Click(target: LoadFocus.Solo, row: 0).ShouldBe(expected: LoadAction.Solo);
        model.Refuse(reason: SaveReason.UnknownContent);
        model.Click(target: LoadFocus.Saves, row: 1);
        (model.Message, model.Reason).ShouldBe(expected: ("", SaveReason.None));
        model.Click(target: LoadFocus.Solo, row: 0);
        model.Refuse(reason: SaveReason.Gone);
        Numbers(model: model).ShouldBe(expected: [2, 2]);
    }

    /// <summary>What a damaged file does not show has the unknown texts. What it shows stays.</summary>
    [Fact]
    public void Rows_DamagedSaves_ShowWhatCanBeRead()
    {
        LoadModel model = Model(runs: [Run(name: null, saves: [Bad(sequence: 1, reason: SaveReason.Empty)])]);
        (model.Runs[0].First, model.Runs[0].Second).ShouldBe(expected: ("Unknown run", "Day unknown · 1 save · t1001"));
        (model.Saves[0].First, model.Saves[0].Right, model.Saves[0].Second).ShouldBe(expected:
                ("Damaged save", "t1001", "Unknown run · Result unknown · Damaged"));
        SaveEntry cut = Good(sequence: 2, day: 7, night: true, victory: true) with { Reason = SaveReason.Cut };
        model = Model(runs: [Run(saves: [cut])]);
        (model.Saves[0].First, model.Saves[0].Right, model.Saves[0].Second).ShouldBe(expected:
                ("Manual save · Day 7 night", "t1002", "Second summer · Victory · Damaged"));
    }

    /// <summary>The label names the kind, the day and the night of each kind of save.</summary>
    [Theory]
    [InlineData(0, false, "Manual save")]
    [InlineData(0, true, "Manual save, night")]
    [InlineData(1, false, "Autosave")]
    [InlineData(2, false, "Exit save")]
    [InlineData(2, true, "Exit save, night")]
    public void Label_EachKind_HasItsText(int kind, bool night, string expected)
    {
        string[] parts = expected.Split(separator: ", ");
        Texts().Label(entry: Good(sequence: 1, kind: (SaveKind)kind, day: 12, night: night)).ShouldBe(
                expected: parts[0] + " · Day 12" + (parts.Length > 1 ? " night" : ""));
    }

    /// <summary>The day and the time of a run come from its newest save that shows a day.</summary>
    [Fact]
    public void Facts_OfARun_ComeFromTheNewestReadableSave()
    {
        SaveText text = Texts();
        text.Facts(run: Run(saves: [Bad(sequence: 3, reason: SaveReason.Cut), Good(sequence: 2, day: 6),
            Good(sequence: 1)])).ShouldBe(expected: "Day 6 · 3 saves · t1002");
        text.Facts(run: Run()).ShouldBe(expected: "Day 4 · 1 save · t1001");
        text.Facts(run: Run(saves: [Bad(sequence: 3, reason: SaveReason.Cut),
            Bad(sequence: 2, reason: SaveReason.Cut)])).ShouldBe(expected: "Day unknown · 2 saves · t1003");
    }

    /// <summary>Two runs of one name are two rows. Of two saves of one second the later one stands first.</summary>
    [Fact]
    public void Rows_SameNameAndSameTime_StayApart()
    {
        Model(runs: [Run(id: "b"), Run()]).Runs.Select(selector: row => row.First).ShouldBe(expected: [Name, Name]);
        using var bench = new SaveServiceBench();
        for (int save = 0; save < 2; save++)
        {
            bench.Clock = 1_800_000_000;
            bench.Save();
            bench.Settle();
        }

        Numbers(model: Model(runs: bench.Store.List().Runs)).ShouldBe(expected: [2, 1, 2]);
    }

    /// <summary>The arrows stay inside a list and stop at its ends. Left and Right change the list.</summary>
    [Fact]
    public void Keys_Arrows_MoveInsideOneList()
    {
        LoadModel model = Model(runs: [Run(id: "b", saves: [Good(sequence: 2), Good(sequence: 1)]), Run()]);
        Press(model: model, keys: [RunMenuKey.Previous]);
        model.Save.ShouldNotBeNull().Sequence.ShouldBe(expected: 2);
        Press(model: model, keys: [RunMenuKey.Next, RunMenuKey.Next, RunMenuKey.Next]);
        (model.Save?.Sequence, model.Run?.RunId, model.Focus).ShouldBe(expected: (1L, Id(id: "b"), LoadFocus.Saves));
        Press(model: model, keys: [RunMenuKey.Lower, RunMenuKey.Next, RunMenuKey.Next]);
        (model.Run?.RunId, model.Focus).ShouldBe(expected: (Id(id: "a"), LoadFocus.Runs));
        Press(model: model, keys: [RunMenuKey.Previous, RunMenuKey.Previous]);
        (model.Run?.RunId, model.Save?.Sequence).ShouldBe(expected: (Id(id: "b"), 2L));
        Press(model: model, keys: [RunMenuKey.Accept]).ShouldBe(expected: LoadAction.None);
        model.Focus.ShouldBe(expected: LoadFocus.Saves);
        Press(model: model, keys: [RunMenuKey.Lower, RunMenuKey.Raise, RunMenuKey.Escape]).ShouldBe(
                expected: LoadAction.Back);
    }

    /// <summary>Tab visits everything that works, in one circle and in both directions.</summary>
    [Fact]
    public void Keys_Tab_VisitsWhatWorks()
    {
        LoadModel model = Model(runs: [Run(saves: [Good(sequence: 2), Bad(sequence: 1, reason: SaveReason.Cut)])]);
        Circle(model: model, key: RunMenuKey.Forward, steps: 7).ShouldBe(expected: [LoadFocus.Solo, LoadFocus.Hosted,
            LoadFocus.DeleteSave, LoadFocus.DeleteRun, LoadFocus.Back, LoadFocus.Runs, LoadFocus.Saves]);
        Press(model: model, keys: [RunMenuKey.Next]);
        Circle(model: model, key: RunMenuKey.Backward, steps: 5).ShouldBe(expected: [LoadFocus.Runs, LoadFocus.Back,
            LoadFocus.DeleteRun, LoadFocus.DeleteSave, LoadFocus.Saves]);
    }

    /// <summary>Delete asks for the list with the focus, and the first answer keeps everything.</summary>
    [Fact]
    public void Question_Keep_ChangesNothing()
    {
        LoadModel model = Model(runs: [Run(saves: [Good(sequence: 2), Good(sequence: 1)])]);
        Press(model: model, keys: [RunMenuKey.Clear]).ShouldBe(expected: LoadAction.None);
        (model.Question, model.Focus, model.Card).ShouldBe(expected: (LoadAction.DeleteSave, LoadFocus.Keep,
                ("Delete this save?", "Manual save · Day 4 of \"Second summer\" is deleted for good.")));
        model.Click(target: LoadFocus.Solo, row: 0).ShouldBe(expected: LoadAction.None);
        model.Click(target: LoadFocus.Saves, row: 1).ShouldBe(expected: LoadAction.None);
        model.Look(target: LoadFocus.Back);
        model.Save.ShouldNotBeNull().Sequence.ShouldBe(expected: 2);
        foreach (RunMenuKey key in new[] { RunMenuKey.Lower, RunMenuKey.Raise, RunMenuKey.Forward,
            RunMenuKey.Backward, RunMenuKey.Previous, RunMenuKey.Next })
        {
            Press(model: model, keys: [key]);
            model.Focus.ShouldBe(expected: LoadFocus.Delete);
            Press(model: model, keys: [key]);
            model.Focus.ShouldBe(expected: LoadFocus.Keep);
        }

        Press(model: model, keys: [RunMenuKey.Accept]).ShouldBe(expected: LoadAction.None);
        (model.Question, model.Focus).ShouldBe(expected: (null, LoadFocus.Saves));
        Press(model: model, keys: [RunMenuKey.Lower, RunMenuKey.Clear, RunMenuKey.Next]);
        model.Card.ShouldBe(expected: ("Delete this run?", "\"Second summer\" and its 2 saves are deleted for good."));
        Press(model: model, keys: [RunMenuKey.Escape]).ShouldBe(expected: LoadAction.None);
        (model.Question, model.Focus, model.Saves.Length).ShouldBe(expected: (null, LoadFocus.Runs, 2));
    }

    /// <summary>The next older save is selected after a delete, else the next newer. The last takes its run.</summary>
    [Fact]
    public void Deleted_Save_SelectsTheNextOlder()
    {
        LoadModel model = Model(runs: [Run(saves: [Good(sequence: 3), Good(sequence: 2), Good(sequence: 1)]),
            Run(id: "b")]);
        Press(model: model, keys: [RunMenuKey.Next]);
        long[][] expected = [[3, 1, 1], [3, 3], [1, 1]];
        foreach (long[] left in expected)
        {
            SaveEntry entry = model.Save.ShouldNotBeNull();
            Press(model: model, keys: [RunMenuKey.Clear, RunMenuKey.Next, RunMenuKey.Accept]).ShouldBe(
                    expected: LoadAction.DeleteSave);
            Press(model: model, keys: [RunMenuKey.Next]).ShouldBe(expected: LoadAction.None);
            model.Deleted(entry: entry, reason: SaveReason.None);
            Numbers(model: model).ShouldBe(expected: left);
            (model.Focus, model.Question, model.Message).ShouldBe(expected: (LoadFocus.Saves, null, ""));
        }

        (model.Runs.Length, model.Run?.RunId).ShouldBe(expected: (1, Id(id: "b")));
        model.Click(target: LoadFocus.DeleteRun, row: 0);
        model.Click(target: LoadFocus.Delete, row: 0).ShouldBe(expected: LoadAction.DeleteRun);
        model.Deleted(runId: Id(id: "b"), reason: SaveReason.None);
        (model.Runs.Length, model.Focus, model.Notice(now: 0)?.title).ShouldBe(expected:
                (0, LoadFocus.Back, "No saved runs"));
    }

    /// <summary>A file that is gone leaves without a reason. A file that cannot be deleted stays with one.</summary>
    [Fact]
    public void Deleted_GoneOrRefused_TellsOnlyTheFailure()
    {
        LoadModel model = Model(runs: [Run(saves: [Good(sequence: 3), Good(sequence: 2), Good(sequence: 1)])]);
        model.Deleted(entry: model.Save.ShouldNotBeNull(), reason: SaveReason.Gone);
        (Numbers(model: model)[^1], model.Message).ShouldBe(expected: (2L, ""));
        Press(model: model, keys: [RunMenuKey.Clear, RunMenuKey.Next, RunMenuKey.Accept]);
        model.Deleted(entry: model.Save.ShouldNotBeNull(), reason: SaveReason.Delete);
        (Numbers(model: model)[^1], model.Message, model.Focus).ShouldBe(expected:
                (2L, "Not deleted: The file is in use or protected.", LoadFocus.Saves));
        Press(model: model, keys: [RunMenuKey.Next]);
        model.Message.ShouldBeEmpty();
    }

    /// <summary>What a new list still holds of a run stays, in the old order and with the reason.</summary>
    [Fact]
    public void Deleted_RunOnlyInPart_KeepsTheRest()
    {
        RunEntry first = Run(saves: [Good(sequence: 3), Good(sequence: 2), Good(sequence: 1)]);
        LoadModel model = Model(runs: [Run(id: "b"), first, Run(id: "c")]);
        Press(model: model, keys: [RunMenuKey.Lower, RunMenuKey.Next, RunMenuKey.Clear, RunMenuKey.Next,
            RunMenuKey.Accept]).ShouldBe(expected: LoadAction.DeleteRun);
        model.Deleted(runId: first.RunId, reason: SaveReason.Delete);
        model.Press(key: RunMenuKey.Escape).ShouldBe(expected: LoadAction.None);
        model.Take(listing: Listing(runs: [Run(id: "c"), Run(saves: [Good(sequence: 1), Good(sequence: 2)]),
            Run(id: "b")]));
        Numbers(model: model).ShouldBe(expected: [2, 1, 2]);
        model.Runs.Select(selector: row => row.Selected).ShouldBe(expected: [false, true, false]);
        (model.Focus, model.Message).ShouldBe(expected:
                (LoadFocus.Runs, "Not deleted: The file is in use or protected."));
        Press(model: model, keys: [RunMenuKey.Previous]);
        (model.Run?.RunId, model.Message).ShouldBe(expected: (Id(id: "b"), ""));
    }

    /// <summary>A quick list shows no text of waiting, and Back works while it is read.</summary>
    [Fact]
    public void Reading_After200Milliseconds_SaysSo()
    {
        LoadModel model = Fresh();
        model.Open(now: 1000);
        model.Notice(now: 1199).ShouldBeNull();
        model.Notice(now: 1200).ShouldBe(expected: ("Reading saves…", ""));
        (model.Focus, model.Enabled(target: LoadFocus.DeleteRun)).ShouldBe(expected: (LoadFocus.Back, false));
        Press(model: model, keys: [RunMenuKey.Accept]).ShouldBe(expected: LoadAction.Back);
        model.Take(listing: Listing(runs: [Run()]));
        model.Notice(now: 5000).ShouldBeNull();
    }

    /// <summary>E-09: without saves there is one text, nothing to load or delete, and the focus is on Back.</summary>
    [Fact]
    public void Phase09_E009_NoSaves_NothingCanBeLoaded()
    {
        LoadModel model = Model(runs: []);
        model.Notice(now: 0).ShouldBe(expected: ("No saved runs", "A run appears here after its first save."));
        NothingWorks(model: model);
    }

    /// <summary>A folder that cannot be read says so and offers nothing but Back.</summary>
    [Fact]
    public void Take_UnreadableFolder_SaysSo()
    {
        LoadModel model = Fresh();
        model.Open(now: 0);
        model.Take(listing: new RunListing { Runs = [], Reason = SaveReason.Read });
        model.Notice(now: 0).ShouldBe(expected: ("Your saves cannot be read: The file cannot be opened.", ""));
        NothingWorks(model: model);
        model.Take(listing: new RunListing { Runs = [Run()], Reason = SaveReason.Read });
        (model.Notice(now: 0), model.Enabled(target: LoadFocus.Solo), model.Message).ShouldBe(expected:
                (null, true, "Your saves cannot be read: The file cannot be opened."));
    }

    /// <summary>Each reason has its fixed text in its place. No path and no text of an error is ever shown.</summary>
    [Theory]
    [InlineData("damaged", SaveReason.Read, "The file cannot be opened.")]
    [InlineData("damaged", SaveReason.Cut, "The file is incomplete.")]
    [InlineData("damaged", SaveReason.Empty, "The file is empty.")]
    [InlineData("damaged", SaveReason.Changed, "The content of the file is wrong.")]
    [InlineData("release", SaveReason.Release, "This game cannot load it.")]
    [InlineData("load", SaveReason.UnknownContent, "It needs content that this game does not have.")]
    [InlineData("load", SaveReason.Changed, "The content of the file is wrong.")]
    [InlineData("load", SaveReason.Read, "The file cannot be opened.")]
    [InlineData("delete", SaveReason.Delete, "Not deleted: The file is in use or protected.")]
    public void Message_EachReason_HasItsText(string place, SaveReason known, string expected)
    {
        LoadModel model = Model(runs: [Run(saves: [place is "damaged" or "release"
                ? Bad(sequence: 1, reason: known, facts: true) : Good(sequence: 1)])]);
        switch (place)
        {
            case "load":
                model.Refuse(reason: known);
                break;
            case "delete":
                model.Deleted(entry: model.Save.ShouldNotBeNull(), reason: known);
                break;
        }

        string start = place switch
        {
            "damaged" => "This save is damaged: ",
            "release" => "This save is from release 0.1.0. ",
            "load" => "Manual save · Day 4 was not loaded: ",
            _ => "",
        };
        model.Message.ShouldBe(expected: start + expected);
        model.Reason.ShouldBe(expected: known);
    }

    private static LoadFocus[] Circle(LoadModel model, RunMenuKey key, int steps)
    {
        return [.. Enumerable.Range(start: 0, count: steps).Select(selector: _ =>
        {
            Press(model: model, keys: [key]);
            return model.Focus;
        })];
    }

    private static void NothingWorks(LoadModel model)
    {
        LoadFocus[] actions = [LoadFocus.Solo, LoadFocus.Hosted, LoadFocus.DeleteSave, LoadFocus.DeleteRun];
        actions.Where(predicate: model.Enabled).ShouldBeEmpty();
        foreach (LoadFocus action in actions)
        {
            model.Click(target: action, row: 0).ShouldBe(expected: LoadAction.None);
        }

        Press(model: model, keys: [RunMenuKey.Lower, RunMenuKey.Raise, RunMenuKey.Forward, RunMenuKey.Clear]);
        (model.Focus, model.Question).ShouldBe(expected: (LoadFocus.Back, null));
        Press(model: model, keys: [RunMenuKey.Accept]).ShouldBe(expected: LoadAction.Back);
    }
}
