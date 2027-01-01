using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Setup;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the rules of the run settings screen: its fields, errors, focus and side panel.</summary>
[Trait("Tier", "1")]
public sealed class SetupModelTests
{
    /// <summary>The screen opens with the values of the files, and Enter starts at once.</summary>
    [Fact]
    public void Setup_NewRun_StartsWithTheFileValues()
    {
        SetupModel model = New();
        Texts(model: model).ShouldBe(expected: ["2", "10", "5", "3", "100", "100"]);
        model.Rows.Select(selector: row => row.Range).ShouldBe(expected:
                ["1 to 30", "1 to 30", "2 to 30", "1 to 30", "10 to 200", "10 to 200"]);
        model.Form.Name.ShouldBe(expected: "Player 1's camp");
        (model.Focus, model.Title).ShouldBe(expected: (SetupFocus.Start, "run-settings.title.new-solo"));
        model.Press(key: RunMenuKey.Accept).ShouldBeFalse();
        (model.Starting, model.CanStart).ShouldBe(expected: (true, false));
        (model.Due(), model.Due(), model.Due(), model.Starting).ShouldBe(expected: (false, true, false, true));
        model.Press(key: RunMenuKey.Escape).ShouldBeFalse();
        model.Rename(text: "Late");
        model.Form.Name.ShouldBe(expected: "Player 1's camp");
        model.Form.Settings.ShouldBe(expected: RunSettings.From(documents: RunSettingsTests.Shipped()));
    }

    /// <summary>E-24: a name and six numbers are needed.</summary>
    [Fact]
    public void Phase09_E024_EmptyFields_DisableStart()
    {
        SetupModel model = New();
        foreach (string name in new[] { "", "   " })
        {
            model.Rename(text: name);
            (SetupFocus? field, DefinitionFault fault) = model.Errors.ShouldHaveSingleItem();
            (field, fault.File, FaultText.ReasonId(reason: fault.Reason), model.CanStart).ShouldBe(
                    expected: (SetupFocus.Name, "", "config.reason.name-empty", false));
            model.Side.Lines.ShouldBe(expected: ["Field: Run name", "Reason: Enter a run name."]);
        }

        model.Rename(text: "A");
        model.CanStart.ShouldBeTrue();
        foreach (RunSetting row in SetupForm.Rows)
        {
            string own = model.Form.Text(row: row);
            model.Type(row: row, text: "");
            (SetupFocus? field, DefinitionFault fault) = model.Errors.ShouldHaveSingleItem();
            (field, fault.Reason, model.CanStart).ShouldBe(expected: (SetupModel.Field(row: row),
                    DefinitionReason.Empty, false));
            model.Side.Lines[^1].ShouldBe(expected: "Reason: A value is needed.");
            model.Click(target: SetupFocus.Start).ShouldBeFalse();
            model.Starting.ShouldBeFalse();
            model.Type(row: row, text: own);
            model.CanStart.ShouldBeTrue();
        }

        model.Form.Touched.ShouldBeFalse();
    }

    /// <summary>A separator alone is no number, and it stays as it was typed.</summary>
    [Fact]
    public void Typing_OnlyASeparator_IsNoNumber()
    {
        SetupModel model = New();
        foreach (string text in new[] { ".", "," })
        {
            model.Type(row: RunSetting.NightLength, text: text);
            model.Form.Text(row: RunSetting.NightLength).ShouldBe(expected: text);
            (SetupFocus? field, DefinitionFault fault) = model.Errors.ShouldHaveSingleItem();
            (field, fault.Reason, fault.Value).ShouldBe(expected: (SetupFocus.NightLength, DefinitionReason.Number,
                    text));
        }
    }

    /// <summary>E-25: a name has at most 40 characters as a player counts them.</summary>
    [Fact]
    public void Phase09_E025_NameLength_CountsVisibleCharacters()
    {
        const string Family = "\U0001F468\u200D\U0001F469\u200D\U0001F467\u200D\U0001F466";
        const string Accent = "e\u0301";
        SetupModel model = New();
        foreach (string letter in new[] { "a", "\u4e2d", Accent, Family })
        {
            int most = letter.Length == Family.Length ? 256 / Family.Length : 40;
            foreach ((int count, bool good) in new[] { (1, true), (most, true), (most + 1, false) })
            {
                model.Rename(text: "  " + string.Concat(values: Enumerable.Repeat(element: letter, count: count))
                        + "  ");
                model.Errors.Select(selector: row => FaultText.ReasonId(reason: row.fault.Reason)).ShouldBe(
                        expected: good ? [] : ["config.reason.name-long"], customMessage: letter + " " + count);
            }
        }

        model.Side.Lines[^1].ShouldBe(expected: "Reason: This name is too long. Use at most 40 characters.");
    }

    /// <summary>The name of the profile is shortened until the name of the run fits.</summary>
    [Fact]
    public void Name_Default_FitsTheLimit()
    {
        New(profile: "Kim").Form.Name.ShouldBe(expected: "Kim's camp");
        string name = New(profile: new string(c: 'n', count: 40)).Form.Name;
        (SetupForm.Length(text: name), name.EndsWith(value: "n's camp", comparisonType: StringComparison.Ordinal))
                .ShouldBe(expected: (40, true));
        New(profile: new string(c: 'n', count: 40)).CanStart.ShouldBeTrue();
    }

    /// <summary>
    /// A letter can consist of many units, like a family or a letter with many accents. The first name of a run keeps
    /// both limits, so a new run never opens with an error that the player did not make.
    /// </summary>
    [Fact]
    public void Name_DefaultOfLongLetters_FitsBothLimits()
    {
        const string Family = "\U0001F468\u200D\U0001F469\u200D\U0001F467\u200D\U0001F466";
        string accents = "e" + new string(c: '\u0301', count: 300);
        foreach ((string profile, int letters) in new[]
        {
            (string.Concat(values: Enumerable.Repeat(element: Family, count: 40)), 22 + 7),
            (string.Concat(values: Enumerable.Repeat(element: Family, count: 22)), 22 + 7), (accents, 7),
            ("a" + accents, 1 + 7),
        })
        {
            SetupModel model = New(profile: profile);
            model.Errors.ShouldBeEmpty();
            (model.CanStart, SetupForm.Length(text: model.Form.Name)).ShouldBe(expected: (true, letters));
            model.Form.Name.ShouldEndWith(expected: "'s camp");
        }
    }

    /// <summary>Minutes take a point or a comma. A file value keeps the digits that no field shows.</summary>
    [Fact]
    public void Typing_Minutes_TakesPointAndComma()
    {
        SetupModel model = New();
        foreach (string text in new[] { "10,5", "10.5" })
        {
            model.Type(row: RunSetting.DayLength, text: text);
            model.Form.Text(row: RunSetting.DayLength).ShouldBe(expected: text);
            model.Form.Settings.ShouldNotBeNull().DaySeconds.ShouldBe(expected: 630);
        }

        model.Type(row: RunSetting.DayLength, text: "1a0.-5.0");
        model.Form.Text(row: RunSetting.DayLength).ShouldBe(expected: "10.50");
        model.Type(row: RunSetting.StartNight, text: "x4.");
        model.Form.Text(row: RunSetting.StartNight).ShouldBe(expected: "4");
        model.Type(row: RunSetting.DayLength, text: "10.25");
        model.Form.Text(row: RunSetting.DayLength).ShouldBe(expected: "10.25");
        model.Errors.ShouldHaveSingleItem().fault.Reason.ShouldBe(expected: DefinitionReason.Step);
        model.Side.Lines.ShouldBe(expected: ["File: time.json", "Field: Day length", "Value: 10.25",
            "Reason: Must be a multiple of 0.5."]);

        model = New(files: Files(edits: (Time, "daylightSeconds", "90.5")));
        model.Form.Text(row: RunSetting.DayLength).ShouldBe(expected: "1.51");
        model.Type(row: RunSetting.StartNight, text: "3");
        model.Form.Settings.ShouldNotBeNull().DaySeconds.ShouldBe(expected: 90.5m);
        model.Type(row: RunSetting.DayLength, text: "1.51");
        model.Form.Settings.ShouldNotBeNull().DaySeconds.ShouldBe(expected: 90.5m);
    }

    /// <summary>A step goes to the next value on the grid and never past an end.</summary>
    [Fact]
    public void Steps_OffTheGrid_GoToTheNextValue()
    {
        SetupModel model = New(files: Files(edits: (Time, "daylightSeconds", "90.5")));
        foreach ((RunSetting row, string from, bool up, string to) in new[]
        {
            (RunSetting.NightWaves, "137", true, "140"), (RunSetting.NightWaves, "137", false, "130"),
            (RunSetting.DayLength, "1.51", true, "2"), (RunSetting.DayLength, "1.51", false, "1.5"),
            (RunSetting.StartNight, "", true, "3"), (RunSetting.StartNight, "99", false, "30"),
        })
        {
            model.Type(row: row, text: from);
            model.Step(row: row, up: up).ShouldBeTrue();
            (model.Form.Text(row: row), model.Focus).ShouldBe(expected: (to, SetupModel.Field(row: row)));
        }

        model.Type(row: RunSetting.NightLength, text: "2");
        model.Type(row: RunSetting.StageDays, text: "30");
        (model.Rows[2].Lower, model.Rows[2].Raise).ShouldBe(expected: (false, true));
        (model.Rows[3].Lower, model.Rows[3].Raise).ShouldBe(expected: (true, false));
        model.Step(row: RunSetting.StageDays, up: true).ShouldBeFalse();
        model.Look(target: SetupFocus.StageDays);
        model.Press(key: RunMenuKey.Next);
        model.Form.Text(row: RunSetting.StageDays).ShouldBe(expected: "29");
        model.Press(key: RunMenuKey.Previous);
        model.Form.Text(row: RunSetting.StageDays).ShouldBe(expected: "30");
    }

    /// <summary>A held button moves at once, again after 400 ms and then every 100 ms.</summary>
    [Fact]
    public void Hold_Repeats()
    {
        SetupModel model = New();
        var hold = new SetupHold(step: (row, up) => model.Step(row: row, up: up));
        hold.Press(row: RunSetting.StartNight, up: true, now: 1000);
        foreach ((long now, string value) in new[] { (1000L, "3"), (1399L, "3"), (1400L, "4"), (1499L, "4"),
            (1500L, "5"), (1600L, "6") })
        {
            hold.Tick(now: now);
            model.Form.Text(row: RunSetting.StartNight).ShouldBe(expected: value, customMessage: "" + now);
        }

        hold.Release();
        hold.Tick(now: 9000);
        model.Form.Text(row: RunSetting.StartNight).ShouldBe(expected: "6");
    }

    /// <summary>A wrong file comes before a wrong value, the upper value before the lower one, then help.</summary>
    [Fact]
    public void Side_Priority()
    {
        SetupModel model = New();
        model.Side.Lines.ShouldBe(expected: ["The name of the run in your saves. In a hosted run it is also the "
                + "session name."]);
        model.Look(target: SetupFocus.NightWaves);
        model.Side.Lines[^1].ShouldBe(expected: "Zombies per portal, by stage: 6, 12, 24, 40, 50");
        model.Type(row: RunSetting.NightWaves, text: "200");
        model.Side.Lines[^1].ShouldBe(expected: "Zombies per portal, by stage: 12, 24, 48, 80, 100");
        model.Look(target: SetupFocus.RetaliationWaves);
        model.Side.Lines[^1].ShouldBe(expected: "Zombies per portal, by stage: 6, 10, 16, 24, 32");
        model.Look(target: SetupFocus.DayLength);
        model.Look(target: SetupFocus.Back);
        model.Side.Lines[^1].ShouldBe(expected: "Change it in steps of 0.5 minutes.");
        (model.Side.Error, model.Side.Title).ShouldBe(expected: (false, "run-settings.help.title"));
        model.Type(row: RunSetting.NightWaves, text: "201");
        model.Type(row: RunSetting.StageDays, text: "31");
        (model.Side.Title, model.Side.Lines[1]).ShouldBe(expected: ("config.error.input-title",
                "Field: Days between stages"));
        model.Rows.Select(selector: row => row.Wrong).ShouldBe(expected: [false, false, false, true, true, false]);
        model.Form.Take(files: Files(edits: (Time, "nightSeconds", "-1")));
        model.Side.Title.ShouldBe(expected: "config.error.title");
        model.Form.Take(files: Files());
        model.Type(row: RunSetting.StageDays, text: "3");
        model.Side.Lines[1].ShouldBe(expected: "Field: Night waves");
        model.Side.Lines[2].ShouldBe(expected: "Value: 201%");
    }

    /// <summary>A wrong file is named with its four parts, and Start stays on.</summary>
    [Fact]
    public void File_BrokenField_ShowsFourParts()
    {
        SetupModel model = New(files: Files(edits: (Time, "nightSeconds", "-1")));
        (model.CanStart, model.Focus, model.Side.Title, model.Side.Error).ShouldBe(expected: (true, SetupFocus.Start,
                "config.error.title", true));
        model.Side.Lines[..3].ShouldBe(expected: ["File: time.json", "Field: nightSeconds", "Value: -1"]);
        model.Side.Lines[^1].ShouldBe(expected: "Correct the file, then press Start again.");
        model = New(files: SetupFiles.Of(read: (path, limit) => Encoding.UTF8.GetBytes(s:
                path is Time ? ConfigurationMutation.Without(json: Shipped(path: path), path: "nightSeconds")
                        : Shipped(path: path))));
        model.Side.Lines[2].ShouldBe(expected: "Value: missing");
        model = New(files: SetupFiles.Of(read: (path, limit) => path is Time ? null
                : SurvivorsLoadTests.Resource(path: path, limit: limit)));
        model.Side.Lines.ShouldBe(expected: ["File: time.json", "Reason: The file is missing.",
            "Correct the file, then press Start again."]);
        Texts(model: model).ShouldBe(expected: ["", "", "", "", "100", "100"]);
    }

    /// <summary>One value that cannot be read leaves the others alone and is not an empty field.</summary>
    [Fact]
    public void File_OneRowUnreadable_OthersStay()
    {
        SetupModel model = New(files: Files(edits: (Time, "daylightSeconds", "\"long\"")));
        Texts(model: model).ShouldBe(expected: ["2", "", "5", "3", "100", "100"]);
        model.Rows.Select(selector: row => row.Enabled).ShouldBe(expected: [true, false, true, true, true, true]);
        model.Form.Faults.ShouldBeEmpty();
        model.CanStart.ShouldBeTrue();
        model.Look(target: SetupFocus.StartNight);
        model.Press(key: RunMenuKey.Forward);
        model.Focus.ShouldBe(expected: SetupFocus.NightLength);
        model = New(files: Files(edits: (RunDocuments.SessionPath, "hostSettings.startNight.maximum", "\"many\"")));
        Texts(model: model).ShouldBe(expected: ["2", "10", "5", "3", "100", "100"]);
        model.Rows.ShouldAllBe(elementPredicate: row => !row.Enabled && !row.Lower && !row.Raise);
        model.Side.Lines[0].ShouldBe(expected: "File: session-save.json");
    }

    /// <summary>What the host typed survives a new read, and a corrected row fills itself.</summary>
    [Fact]
    public void File_ReadAgain_KeepsChangedValues()
    {
        SetupModel model = New(files: Files(edits: (Time, "daylightSeconds", "\"long\"")));
        model.Type(row: RunSetting.StartNight, text: "6");
        model.Rows[0].Changed.ShouldBe(expected: "Changed, default 2");
        model.Form.Take(files: Files());
        Texts(model: model).ShouldBe(expected: ["6", "10", "5", "3", "100", "100"]);
        model.Form.Settings.ShouldNotBeNull().StartNight.ShouldBe(expected: 6);
    }

    /// <summary>A start that failed says so until something changes.</summary>
    [Fact]
    public void Start_Failed_KeepsTheValues()
    {
        foreach ((string key, string text) in new[]
        {
            ("run-settings.error.network", "The session could not start. Check your network, then press Start again."),
            ("run-settings.error.start", "The world could not be opened. Press Start to try again."),
        })
        {
            SetupModel model = New(hosted: true);
            model.Type(row: RunSetting.StartNight, text: "7");
            model.Click(target: SetupFocus.Start).ShouldBeFalse();
            model.Stop(failure: key);
            (model.CanStart, model.Focus, model.Form.Text(row: RunSetting.StartNight)).ShouldBe(expected: (true,
                    SetupFocus.Start, "7"));
            (model.Side.Title, model.Side.Error).ShouldBe(expected: ("config.error.title", true));
            model.Side.Lines.ShouldBe(expected: [text]);
            model.Side.Tells.ShouldBeTrue();
            model.Type(row: RunSetting.StartNight, text: "8");
            (model.Side.Error, model.Side.Tells).ShouldBe(expected: (false, false));
        }
    }

    /// <summary>The sentence below the four parts of a wrong value only helps, so it is no error.</summary>
    [Fact]
    public void Side_FourParts_SentenceIsNoError()
    {
        SetupSide side = New(files: Files(edits: (Time, "daylightSeconds", "\"long\""))).Side;
        (side.Error, side.Pairs.IsEmpty, side.Sentences.IsEmpty, side.Tells).ShouldBe(
                expected: (true, false, false, false));
    }

    /// <summary>Reset takes the six values back and leaves the name.</summary>
    [Fact]
    public void Reset_LeavesTheName()
    {
        SetupModel model = New();
        model.Rename(text: "North");
        model.Click(target: SetupFocus.Reset);
        (model.Form.Touched, model.Focus).ShouldBe(expected: (false, SetupFocus.Start));
        model.Type(row: RunSetting.StageDays, text: "77");
        model.CanStart.ShouldBeFalse();
        model.Click(target: SetupFocus.Reset).ShouldBeFalse();
        Texts(model: model).ShouldBe(expected: ["2", "10", "5", "3", "100", "100"]);
        (model.Form.Name, model.Focus, model.CanStart).ShouldBe(expected: ("North", SetupFocus.Start, true));
    }

    /// <summary>Tab goes around, Enter in a field goes on, and the first Escape only ends typing.</summary>
    [Fact]
    public void Focus_Order()
    {
        SetupModel model = New();
        model.Type(row: RunSetting.StartNight, text: "3");
        SetupFocus[] order = Enum.GetValues<SetupFocus>();
        model.Look(target: SetupFocus.Back);
        foreach (SetupFocus target in order)
        {
            model.Press(key: RunMenuKey.Forward).ShouldBeFalse();
            model.Focus.ShouldBe(expected: target);
        }

        foreach (SetupFocus target in order.Reverse().Skip(count: 1))
        {
            model.Press(key: RunMenuKey.Backward).ShouldBeFalse();
            model.Focus.ShouldBe(expected: target);
        }

        foreach (SetupFocus target in order.Skip(count: 1).Take(count: 7))
        {
            model.Press(key: RunMenuKey.Accept).ShouldBeFalse();
            (model.Focus, model.Starting).ShouldBe(expected: (target, false));
        }

        model.Look(target: SetupFocus.DayLength);
        model.Press(key: RunMenuKey.Escape).ShouldBeFalse();
        (model.Focus, model.Editing).ShouldBe(expected: (SetupFocus.DayLength, false));
        model.Press(key: RunMenuKey.Escape).ShouldBeTrue();
    }

    /// <summary>N-02: no line of the panel holds a place on the disk of the host.</summary>
    [Fact]
    public void Side_NoFolder()
    {
        List<SetupSide> sides = [];
        foreach (string path in RunDocuments.Paths)
        {
            foreach (byte[]? bytes in new byte[]?[] { null, [], "{"u8.ToArray(), "{}"u8.ToArray() })
            {
                sides.Add(item: New(files: SetupFiles.Of(read: (asked, limit) =>
                        StringComparer.Ordinal.Equals(x: asked, y: path) ? bytes
                                : SurvivorsLoadTests.Resource(path: asked, limit: limit))).Side);
            }
        }

        sides.ShouldAllBe(elementPredicate: side => side.Error);
        SetupModel model = New();
        foreach (RunSetting row in SetupForm.Rows)
        {
            foreach (string text in new[] { "", "0", "9999" })
            {
                model.Type(row: row, text: text);
                sides.Add(item: model.Side);
            }

            model.Click(target: SetupFocus.Reset);
            model.Look(target: SetupModel.Field(row: row));
            sides.Add(item: model.Side);
        }

        sides.SelectMany(selector: side => side.Lines).Where(predicate: line => line.Contains(value: '/')
                || line.Contains(value: '\\') || line.Contains(value: ":\\", comparisonType: StringComparison.Ordinal))
                .ShouldBeEmpty();
    }

    /// <summary>Every reason has a text, and the short line of a fault has its three parts.</summary>
    [Fact]
    public void Reason_EachValue_HasAText()
    {
        foreach (DefinitionReason reason in Enum.GetValues<DefinitionReason>())
        {
            var fault = new DefinitionFault(file: "a.json", field: "b", value: "c", reason: reason);
            SetupSide side = FaultText.Side(fault: fault, copy: CampClockTests.Copy(), title: FaultText.FileTitle);
            side.Pairs[^1].value.Length.ShouldBeGreaterThan(expected: 5);
            FaultText.Line(fault: fault, copy: CampClockTests.Copy()).ShouldContain(expected: side.Pairs[^1].value);
        }

        FaultText.Line(fault: new DefinitionFault(file: "", field: FaultText.NameField, value: "",
                reason: DefinitionReason.NameEmpty), copy: CampClockTests.Copy()).ShouldBe(
                        expected: "Run name: Enter a run name.");
    }

    internal const string Time = RunSettingsTests.TimePath;

    /// <summary>Reads the files of the game with other values, also with wrong ones.</summary>
    internal static SetupFiles Files(params (string path, string field, string raw)[] edits)
    {
        return SetupFiles.Of(read: (path, _) => Encoding.UTF8.GetBytes(s: edits.Where(predicate: edit =>
                StringComparer.Ordinal.Equals(x: edit.path, y: path)).Aggregate(seed: Shipped(path: path),
                        func: (json, edit) => ConfigurationMutation.With(json: json, path: edit.field,
                                raw: edit.raw))));
    }

    /// <summary>Gives what the six fields show.</summary>
    internal static string[] Texts(SetupModel model)
    {
        return [.. model.Rows.Select(selector: row => row.Text)];
    }

    private static string Shipped(string path)
    {
        return Encoding.UTF8.GetString(bytes: SurvivorsLoadTests.Resource(path: path,
                limit: RunDocuments.MaximumDocumentBytes));
    }

    private static SetupModel New(bool hosted = false, string profile = "Player 1", SetupFiles? files = null)
    {
        return new SetupModel(copy: CampClockTests.Copy(), hosted: hosted, form: new SetupForm(
                name: SetupForm.DefaultName(copy: CampClockTests.Copy(), profile: profile),
                files: files ?? Files()));
    }
}
