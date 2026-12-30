using System;
using System.IO;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Leads through the run settings screen without the engine: who opened it, what a press of Start opens, and where the
/// player is after Back and after a failure.
/// </summary>
internal sealed class SetupVisit
{
    /// <summary>
    /// <paramref name="files"/> reads the files of a new run. <paramref name="begin"/> opens a run and reports a
    /// failure to <see cref="Fail"/>. <paramref name="home"/> shows the main menu with a message, on New solo run or on
    /// the button that was used last. <paramref name="log"/> gets the texts that no player sees.
    /// </summary>
    internal SetupVisit(FoundationCampCopy copy, SaveText text, LoadVisit load, Func<SetupFiles> files,
            Action<OpenRun, RunDocuments?, SavedRun?> begin, Action<bool, string> home, Action<string> log)
    {
        _copy = copy;
        _text = text;
        _load = load;
        _files = files;
        _begin = begin;
        _home = home;
        _log = log;
    }

    /// <summary>Gets what the screen shows, or null while it is hidden.</summary>
    internal SetupModel? Model { get; private set; }

    /// <summary>
    /// Opens the settings of a new run with the values that the files have at this moment. A save that is still being
    /// read opens nothing any more.
    /// </summary>
    internal void New(bool hosted, string profile)
    {
        _load.Close();
        _opener = SetupOpener.Menu;
        _saved = null;
        _entry = null;
        Model = new SetupModel(copy: _copy, hosted: hosted, form: new SetupForm(
                name: SetupForm.DefaultName(copy: _copy, profile: profile), files: _files()));
    }

    /// <summary>
    /// Reads a save and shows its values. A save with a wrong rule file opens too and says what is wrong. Every other
    /// failure leads to the opener.
    /// </summary>
    internal void Load(SaveEntry entry, bool hosted, SetupOpener opener)
    {
        _load.Read(entry: entry,
                start: run => Lock(entry: entry, hosted: hosted, opener: opener, saved: run,
                        files: SetupFiles.Of(saved: run)),
                fail: (reason, error) =>
                {
                    if (error is not null && DefinitionFault.Of(error: error) is not null)
                    {
                        Lock(entry: entry, hosted: hosted, opener: opener, saved: null,
                                files: SetupFiles.Of(error: error));
                    }
                    else
                    {
                        Refuse(entry: entry, opener: opener, reason: reason);
                    }
                });
    }

    /// <summary>Leaves the screen. Nothing of it is kept.</summary>
    internal void Back()
    {
        Model = null;
        if (_opener is SetupOpener.Load)
        {
            _load.Return();
        }
        else
        {
            _home(arg1: _opener is SetupOpener.Recovery, arg2: "");
        }
    }

    /// <summary>Opens the run after a press of Start. It runs once per frame.</summary>
    internal void Step()
    {
        if (Model is { } model && model.Due())
        {
            Start(model: model);
        }
    }

    /// <summary>
    /// Takes the error of a run that did not open. The values stay on the screen, and Start can try the save again.
    /// Only a save that cannot be opened leads to the opener. That is an <see cref="InvalidDataException"/> while
    /// <paramref name="opening"/> says that the saved run was being opened. No other error blames the save. A wrong
    /// file of this computer is named with its field.
    /// </summary>
    internal void Fail(Exception error, bool opening)
    {
        Report(error: error);
        if (Model is not { } model)
        {
            _home(arg1: true, arg2: _copy.Text(id: OtherFailure));
            return;
        }

        if (_entry is { } entry && opening && error is InvalidDataException)
        {
            Model = null;
            Refuse(entry: entry, opener: _opener, reason: SaveReason.Changed);
            return;
        }

        bool network = model.Hosted && (error.Message is FoundationServices.VersionMissing
                || error.Message.StartsWith(value: "ENET_ERROR:", comparisonType: StringComparison.Ordinal));
        model.Stop(failure: network ? "run-settings.error.network" : OtherFailure,
                fault: DefinitionFault.Of(error: error));
    }

    /// <summary>Hides the screen.</summary>
    internal void Close()
    {
        Model = null;
    }

    private const string OtherFailure = "run-settings.error.start";
    private readonly FoundationCampCopy _copy;
    private readonly SaveText _text;
    private readonly LoadVisit _load;
    private readonly Func<SetupFiles> _files;
    private readonly Action<OpenRun, RunDocuments?, SavedRun?> _begin;
    private readonly Action<bool, string> _home;
    private readonly Action<string> _log;
    private SetupOpener _opener;

    /// <summary>The save that is loaded, and its run. A save with a wrong rule file has no run.</summary>
    private SaveEntry? _entry;
    private SavedRun? _saved;

    private void Lock(SaveEntry entry, bool hosted, SetupOpener opener, SavedRun? saved, SetupFiles files)
    {
        _opener = opener;
        _entry = entry;
        _saved = saved;
        _load.Close();
        Model = new SetupModel(copy: _copy, hosted: hosted, form: new SetupForm(name: entry.Header?.RunName ?? "",
                files: files), save: _text.Label(entry: entry));
    }

    /// <summary>
    /// Says why a save was not loaded: on the Load screen with the save selected, or in the main menu.
    /// </summary>
    private void Refuse(SaveEntry entry, SetupOpener opener, SaveReason reason)
    {
        if (opener is SetupOpener.Load)
        {
            _load.Return();
            _load.Model.Refuse(reason: reason);
        }
        else
        {
            _home(arg1: true, arg2: _text.Failed(entry: entry, reason: reason));
        }
    }

    /// <summary>
    /// Reads the files again, writes the values of the host into them and opens the run with exactly this set. A save
    /// brings its own files. It asks no session that still closes, because the run gets its own exit save.
    /// </summary>
    private void Start(SetupModel model)
    {
        if (_entry is { } entry && _saved is { } saved)
        {
            _begin(arg1: new OpenRun
            {
                RunId = entry.RunId,
                Name = model.Form.Name,
                Hosted = model.Hosted,
                Settings = saved.Settings,
            }, arg2: null, arg3: saved);
            return;
        }

        model.Form.Take(files: _files());
        if (model.Form.Files.Documents is not { } documents || model.Form.Settings is not { } settings)
        {
            Report(error: model.Form.Files.Error ?? model.Form.Faults[0].fault.ToException());
            model.Stop(failure: null);
            return;
        }

        _begin(arg1: new OpenRun
        {
            RunId = Guid.NewGuid().ToString(format: "N"),
            Name = OpenRun.Fit(name: model.Form.Name),
            Hosted = model.Hosted,
            Settings = settings,
        }, arg2: settings.Apply(documents: documents), arg3: null);
    }

    private void Report(Exception error)
    {
        _log(obj: "Recoverable scene entry: " + error.Message);
    }
}
