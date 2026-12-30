using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Setup;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the way through the run settings screen: what Start opens, the locked form of a save, and where the player is
/// after Back and after a failure.
/// </summary>
[Trait("Tier", "1")]
public sealed class SetupVisitTests : IDisposable
{
    /// <summary>Makes three saves of one run.</summary>
    public SetupVisitTests()
    {
        for (int save = 0; save < 3; save++)
        {
            _bench.Save();
            _bench.Settle();
        }

        _load = new LoadVisit(model: LoadBench.Fresh(), saves: _bench.Service, load: (entry, hosted) => _visit
                .ShouldNotBeNull().Load(entry: entry, hosted: hosted, opener: SetupOpener.Load), back: () => { });
        _visit = new SetupVisit(copy: CampClockTests.Copy(), text: LoadBench.Texts(), load: _load,
                files: () => _files, begin: Begin, home: (first, text) => _home.Add(item: (first, text)),
                log: _log.Add);
    }

    /// <summary>Deletes the saves.</summary>
    public void Dispose()
    {
        _bench.Dispose();
    }

    /// <summary>
    /// The player asks for the last save in the main menu and opens the settings of a new run before it is read. The
    /// late answer changes nothing, good or bad: the typed name stays, and no message comes.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void New_WhileASaveIsRead_KeepsTheNewForm(bool gone)
    {
        Ask();
        if (gone)
        {
            Directory.Delete(path: _bench.Folder, recursive: true);
        }

        _visit.New(hosted: true, profile: "Player 1");
        SetupModel model = _visit.Model.ShouldNotBeNull();
        model.Rename(text: "North");
        _bench.Settle();
        _visit.Model.ShouldBeSameAs(expected: model);
        (model.Form.Name, _home.Count, _log.Count).ShouldBe(expected: ("North", 0, 0));
    }

    /// <summary>
    /// Another screen of the main menu drops the answer by closing the visit. After two requests only the last one
    /// opens a form.
    /// </summary>
    [Fact]
    public void Load_AskedAgainOrLeft_OnlyTheLastAnswerCounts()
    {
        Ask();
        _load.Close();
        _bench.Settle();
        _visit.Model.ShouldBeNull();
        SaveEntry first = _bench.Store.List().Runs.Single().Saves[^1];
        _visit.Load(entry: first, hosted: true, opener: SetupOpener.Recovery);
        _visit.Load(entry: _bench.Service.Report.Last.ShouldNotBeNull(), hosted: false, opener: SetupOpener.Recovery);
        _bench.Settle();
        _visit.Model.ShouldBeNull();
        _bench.Settle();
        _visit.Model.ShouldNotBeNull().Hosted.ShouldBeFalse();
    }

    /// <summary>Start opens a run with the typed values. Nothing is written about it.</summary>
    [Fact]
    public void Start_TypedValues_AreInTheFilesOfTheRun()
    {
        _visit.New(hosted: true, profile: "Player 1");
        SetupModel model = _visit.Model.ShouldNotBeNull();
        model.Rename(text: "  North  ");
        model.Type(row: RunSetting.StartNight, text: "4");
        Start();
        (OpenRun run, RunDocuments? documents, SavedRun? saved) = _begun.ShouldHaveSingleItem();
        (run.Name, run.Hosted, run.Settings.StartNight, run.RunId.Length).ShouldBe(expected: ("North", true, 4m, 32));
        RunSettings.From(documents: documents.ShouldNotBeNull()).StartNight.ShouldBe(expected: 4);
        saved.ShouldBeNull();
        _log.ShouldBeEmpty();
    }

    /// <summary>A wrong file is written once for each press, and never by the opening of the screen.</summary>
    [Fact]
    public void Start_FileError_WritesOneLine()
    {
        _files = SetupModelTests.Files(edits: (SetupModelTests.Time, "nightSeconds", "-1"));
        _visit.New(hosted: false, profile: "Player 1");
        _log.ShouldBeEmpty();
        Start();
        _log.ShouldHaveSingleItem().ShouldStartWith(expected: "Recoverable scene entry: ");
        _log[0].ShouldContain(expected: "nightSeconds");
        SetupModel model = _visit.Model.ShouldNotBeNull();
        (model.CanStart, model.Focus, _begun.Count).ShouldBe(expected: (true, SetupFocus.Start, 0));
        _files = SetupModelTests.Files();
        Start();
        (_begun.Count, _log.Count).ShouldBe(expected: (1, 1));
    }

    /// <summary>A failed start of a new run stays on the screen with its values.</summary>
    [Fact]
    public void Start_NewRunFails_StaysOnTheScreen()
    {
        foreach ((bool hosted, string error, string text) in new[]
        {
            (true, "ENET_ERROR:CantCreate", "The session could not start. Check your network, then press Start "
                    + "again."),
            (true, "Scoped", "The world could not be opened. Press Start to try again."),
            (false, "Scoped", "The world could not be opened. Press Start to try again."),
        })
        {
            _log.Clear();
            _failure = new InvalidOperationException(message: error);
            _visit.New(hosted: hosted, profile: "Player 1");
            SetupModel model = _visit.Model.ShouldNotBeNull();
            model.Type(row: RunSetting.StageDays, text: "9");
            Start();
            _visit.Model.ShouldBeSameAs(expected: model);
            model.Side.Lines.ShouldBe(expected: [text]);
            (model.Form.Text(row: RunSetting.StageDays), model.CanStart, model.Focus).ShouldBe(expected: ("9", true,
                    SetupFocus.Start));
            _log.ShouldBe(expected: ["Recoverable scene entry: " + error]);
        }

        _home.ShouldBeEmpty();
    }

    /// <summary>D-10: a save shows its values as they are, and nothing there can be changed.</summary>
    [Fact]
    public void Locked_ShowsTheSavedValues()
    {
        _bench.Run = _bench.Run with
        {
            Settings = new RunSettings
            {
                StartNight = 4,
                DaySeconds = 90.5m,
                NightSeconds = 300,
                StageDays = 5,
                NightWavePercent = 150,
                RetaliationPercent = 40,
            },
        };
        _bench.Save();
        _bench.Settle();
        Open(row: 0, hosted: true);
        SetupModel model = _visit.Model.ShouldNotBeNull();
        (_load.Shown, model.Locked, model.Title, model.CanStart, model.Focus).ShouldBe(expected: (false, true,
                "run-settings.title.load-hosted", true, SetupFocus.Start));
        (model.Form.Name, string.Join(separator: " ", value: SetupModelTests.Texts(model: model))).ShouldBe(
                expected: ("Second summer", "4 1.51 5 5 150 40"));
        model.Rows.ShouldAllBe(elementPredicate: row => row.Range == "" && row.Changed == "" && !row.Enabled
                && !row.Lower && !row.Raise);
        (model.Side.Title, model.Side.Error).ShouldBe(expected: ("run-settings.locked.title", false));
        model.Side.Lines[0].ShouldBe(expected:
                "These values were set when the run started. They cannot be changed.");
        model.Side.Lines[1].ShouldStartWith(expected: "You are loading: Manual save");
        foreach (SetupFocus target in new[] { SetupFocus.Back, SetupFocus.Start })
        {
            model.Press(key: RunMenuKey.Forward).ShouldBeFalse();
            model.Focus.ShouldBe(expected: target);
        }

        model.Type(row: RunSetting.StartNight, text: "9");
        model.Rename(text: "Other");
        model.Step(row: RunSetting.StartNight, up: true).ShouldBeFalse();
        model.Look(target: SetupFocus.StartNight);
        (model.Form.Name, model.Rows[0].Text, model.Focus).ShouldBe(expected: ("Second summer", "4",
                SetupFocus.Start));
        Start();
        (OpenRun run, RunDocuments? documents, SavedRun? saved) = _begun.ShouldHaveSingleItem();
        (run.RunId, run.Name, run.Hosted, run.Settings.NightWavePercent, documents).ShouldBe(expected:
                (SaveStoreTests.RunId, "Second summer", true, 150m, null));
        saved.ShouldNotBeNull();
    }

    /// <summary>A save with a wrong rule file says which value is wrong and cannot start.</summary>
    [Fact]
    public void Locked_WrongStoredValue_ShowsFourParts()
    {
        string file = Directory.EnumerateFiles(path: _bench.Folder, searchPattern: "*",
                searchOption: SearchOption.AllDirectories).Order(comparer: StringComparer.Ordinal).Last();
        File.WriteAllBytes(path: file, bytes: Broken(file: File.ReadAllBytes(path: file)));
        Open(row: 0, hosted: false);
        SetupModel model = _visit.Model.ShouldNotBeNull();
        (model.Side.Title, model.CanStart, model.Focus).ShouldBe(expected: ("config.error.saved-title", false,
                SetupFocus.Back));
        model.Side.Lines[..3].ShouldBe(expected: ["File: time.json", "Field: nightSeconds", "Value: -1"]);
        model.Side.Lines.Length.ShouldBe(expected: 4);
        model.Press(key: RunMenuKey.Accept).ShouldBeTrue();
    }

    /// <summary>
    /// Back leads to the opener with the focus on the pressed button, also from the line about the last run.
    /// </summary>
    [Fact]
    public void Back_ByOpener()
    {
        _visit.New(hosted: false, profile: "Player 1");
        _visit.Back();
        _home.ShouldBe(expected: [(false, "")]);
        Open(row: 1, hosted: true);
        long? number = _load.Model.Save?.Sequence;
        _visit.Back();
        (_visit.Model, _load.Shown, _load.Model.Focus, _load.Model.Save?.Sequence).ShouldBe(expected: (null, true,
                LoadFocus.Hosted, number));
        _load.Do(action: _load.Model.Press(key: RunMenuKey.Accept));
        _bench.Settle();
        _visit.Model.ShouldNotBeNull();
        _visit.Back();
        Recover();
        _visit.Back();
        _home.ShouldBe(expected: [(false, ""), (false, "")]);
    }

    /// <summary>Both failures of a load lead to the save list with the same save, and Down goes on.</summary>
    [Fact]
    public void Start_LockedLoadFails_FocusIsOnTheSaveList()
    {
        _load.Open(now: 0);
        _bench.Settle();
        _load.Model.Click(target: LoadFocus.Saves, row: 1);
        SaveEntry entry = _load.Model.Save.ShouldNotBeNull();
        string path = Directory.EnumerateFiles(path: _bench.Folder, searchPattern: "*",
                searchOption: SearchOption.AllDirectories).Order(comparer: StringComparer.Ordinal).ElementAt(index: 1);
        byte[] good = File.ReadAllBytes(path: path);
        File.WriteAllBytes(path: path, bytes: good[..^20]);
        Press();
        _visit.Model.ShouldBeNull();
        Refused(entry: entry, reason: "The file is incomplete.");

        File.WriteAllBytes(path: path, bytes: good);
        _load.Model.Click(target: LoadFocus.Saves, row: 1);
        Press();
        _visit.Model.ShouldNotBeNull();
        _failure = new InvalidDataException(message: "RUN");
        Start();
        _visit.Model.ShouldBeNull();
        Refused(entry: entry, reason: "The content of the file is wrong.");
        _log.ShouldBe(expected: ["Recoverable scene entry: RUN"]);
        _home.ShouldBeEmpty();
    }

    /// <summary>From the line of the main menu both failures lead back there with the same text.</summary>
    [Fact]
    public void Start_LockedLoadFails_FromTheRecoveryLine()
    {
        string path = Directory.EnumerateFiles(path: _bench.Folder, searchPattern: "*",
                searchOption: SearchOption.AllDirectories).Order(comparer: StringComparer.Ordinal).Last();
        byte[] good = File.ReadAllBytes(path: path);
        File.WriteAllBytes(path: path, bytes: good[..^20]);
        Recover();
        (bool first, string text) = _home.ShouldHaveSingleItem();
        (first, text.EndsWith(value: " was not loaded: The file is incomplete.",
                comparisonType: StringComparison.Ordinal)).ShouldBe(expected: (true, true));
        File.WriteAllBytes(path: path, bytes: good);
        Recover();
        _failure = new InvalidDataException(message: "RUN");
        Start();
        (_visit.Model, _home.Count, _home[^1].first, _load.Shown).ShouldBe(expected: (null, 2, true, false));
        _home[^1].text.ShouldEndWith(expected: " was not loaded: The content of the file is wrong.");
    }

    /// <summary>A save is not at fault when the network is. The form stays, so Start can be tried again.</summary>
    [Fact]
    public void Start_LockedHostWithoutNetwork_StaysOnTheForm()
    {
        Open(row: 0, hosted: true);
        _failure = new InvalidOperationException(message: "ENET_ERROR:CantCreate");
        Start();
        SetupModel model = _visit.Model.ShouldNotBeNull();
        (model.CanStart, model.Focus, model.Side.Error, _load.Shown).ShouldBe(expected: (true, SetupFocus.Start,
                true, false));
        _failure = null;
        Start();
        _begun.Count.ShouldBe(expected: 2);
    }

    /// <summary>
    /// The profile of the player cannot be used, or the pictures of the world are missing. The save is not at fault, so
    /// no text says so. The form stays with the save, and the next press of Start opens it.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Start_LockedFailsOutsideTheSave_KeepsTheForm(bool hosted)
    {
        Open(row: 0, hosted: hosted);
        SetupModel model = _visit.Model.ShouldNotBeNull();
        foreach (Exception failure in new Exception[]
        {
            new InvalidOperationException(message: "Enter a display name to continue."),
            new InvalidDataException(message: "RUN_APPEARANCE_RESOURCE_MISSING"),
        })
        {
            _failure = failure;
            _opening = false;
            Start();
            _visit.Model.ShouldBeSameAs(expected: model);
            model.Side.Lines.ShouldBe(expected: ["The world could not be opened. Press Start to try again."]);
            (model.CanStart, model.Focus, _load.Shown).ShouldBe(expected: (true, SetupFocus.Start, false));
            _log[^1].ShouldBe(expected: "Recoverable scene entry: " + failure.Message);
        }

        _home.ShouldBeEmpty();
        _failure = null;
        Start();
        _begun[^1].saved.ShouldNotBeNull();
        _load.Model.Message.ShouldBeEmpty();
    }

    /// <summary>
    /// The session file of this computer is wrong, and a host loads a good save. The form names this file and its field
    /// (U-58) and keeps the save. Start reads the file again, so the corrected one opens the run.
    /// </summary>
    [Fact]
    public void Start_LockedHostWithAWrongSessionFile_NamesTheFile()
    {
        Open(row: 0, hosted: true);
        SetupModel model = _visit.Model.ShouldNotBeNull();
        _failure = Should.Throw<InvalidDataException>(actual: () => FoundationLanServicesTests.Limits(loss: 900,
                join: 30));
        _opening = false;
        Start();
        _visit.Model.ShouldBeSameAs(expected: model);
        (model.Side.Title, model.CanStart, model.Focus, _load.Shown).ShouldBe(expected: ("config.error.title", true,
                SetupFocus.Start, false));
        model.Side.Lines.Take(count: 3).ShouldBe(expected: ["File: session-save.json",
            "Field: session.connectionLossSeconds", "Value: 900"]);
        model.Side.Lines[^1].ShouldBe(expected: "Correct the file, then press Start again.");
        (SetupFocus? field, DefinitionFault fault) = model.Errors.ShouldHaveSingleItem();
        (field, fault.File, model.Form.Files.Error).ShouldBe(expected: (null, "session-save.json", null));
        _failure = null;
        Start();
        (_begun.Count, _begun[^1].saved is null, model.Errors.Length).ShouldBe(expected: (2, false, 0));
        _home.ShouldBeEmpty();
    }

    private readonly SaveServiceBench _bench = new();
    private readonly LoadVisit _load;
    private readonly SetupVisit _visit;
    private readonly List<(OpenRun run, RunDocuments? documents, SavedRun? saved)> _begun = [];
    private readonly List<(bool first, string text)> _home = [];
    private readonly List<string> _log = [];
    private SetupFiles _files = SetupModelTests.Files();
    private Exception? _failure;

    /// <summary>Whether the failure comes while the saved run is opened.</summary>
    private bool _opening = true;

    /// <summary>Writes a wrong length of the night into the rules of a save and makes its check sums right.</summary>
    private static byte[] Broken(byte[] file)
    {
        (JsonObject header, byte[] packed) = SaveFileTests.Parts(file: file);
        using var source = new GZipStream(stream: new MemoryStream(buffer: packed), mode: CompressionMode.Decompress);
        JsonNode body = JsonNode.Parse(utf8Json: source).ShouldNotBeNull();
        JsonNode files = body["documents"].ShouldNotBeNull();
        files[SetupModelTests.Time] = ConfigurationMutation.With(json: files[SetupModelTests.Time].ShouldNotBeNull()
                .GetValue<string>(), path: "nightSeconds", raw: "-1");
        byte[] bytes = Encoding.UTF8.GetBytes(s: body.ToJsonString());
        using var stream = new MemoryStream();
        using (var zip = new GZipStream(stream: stream, compressionLevel: CompressionLevel.Fastest, leaveOpen: true))
        {
            zip.Write(buffer: bytes);
        }

        packed = stream.ToArray();
        header["bodyLength"] = packed.Length;
        header["bodyLimit"] = bytes.Length;
        header["bodySha256"] = Convert.ToHexStringLower(inArray: SHA256.HashData(source: packed));
        return SaveFileTests.Joined(header: Encoding.UTF8.GetBytes(s: header.ToJsonString()), packed: packed);
    }

    /// <summary>Asks for the last save from the main menu. The worker has not read it yet.</summary>
    private void Ask()
    {
        _load.Close();
        _visit.Load(entry: _bench.Service.Report.Last.ShouldNotBeNull(), hosted: false, opener: SetupOpener.Recovery);
    }

    private void Begin(OpenRun run, RunDocuments? documents, SavedRun? saved)
    {
        _begun.Add(item: (run, documents, saved));
        if (_failure is not null)
        {
            _visit.Fail(error: _failure, opening: _opening);
        }
    }

    /// <summary>Presses Start and lets two frames pass.</summary>
    private void Start()
    {
        _visit.Model.ShouldNotBeNull().Click(target: SetupFocus.Start).ShouldBeFalse();
        _visit.Step();
        _visit.Step();
    }

    /// <summary>Opens the Load screen and presses a load button there.</summary>
    private void Open(int row, bool hosted)
    {
        _load.Open(now: 0);
        _bench.Settle();
        _load.Model.Click(target: LoadFocus.Saves, row: row);
        _load.Do(action: _load.Model.Click(target: hosted ? LoadFocus.Hosted : LoadFocus.Solo, row: 0));
        _bench.Settle();
    }

    private void Press()
    {
        _load.Do(action: _load.Model.Click(target: LoadFocus.Solo, row: 0));
        _bench.Settle();
    }

    private void Recover()
    {
        Ask();
        _bench.Settle();
    }

    private void Refused(SaveEntry entry, string reason)
    {
        LoadModel model = _load.Model;
        (_load.Shown, model.Focus, model.Save).ShouldBe(expected: (true, LoadFocus.Saves, entry));
        model.Message.ShouldEndWith(expected: " was not loaded: " + reason);
        model.Press(key: RunMenuKey.Next).ShouldBe(expected: LoadAction.None);
        model.Save.ShouldNotBe(expected: entry);
        model.Message.ShouldBeEmpty();
    }
}
