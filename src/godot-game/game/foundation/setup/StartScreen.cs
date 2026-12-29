using System;
using System.IO;
using Godot;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Owns the full screens that stand between the main menu and a run. At most one of them shows, and that one gets the
/// keys.
/// </summary>
internal sealed class StartScreen
{
    /// <summary>
    /// <paramref name="load"/> loads a save, alone or as a host. <paramref name="back"/> leaves,
    /// <paramref name="begin"/> opens a run, and <paramref name="fail"/> takes the mode and the error of a run that
    /// could not open.
    /// </summary>
    internal StartScreen(RunTools tools, SaveService saves, Action<SaveEntry, bool> load, Action back,
            Action<OpenRun, RunDocuments?, SavedRun?> begin, Action<bool, Exception> fail)
    {
        tools.Gateway.RequireThread();
        _tools = tools;
        _begin = begin;
        _fail = fail;
        _setup = new SetupScreen(tools: tools, back: back);
        _load = new LoadScreen(tools: tools, saves: saves, load: load, back: back);
    }

    /// <summary>Gets the name of the screen that shows, or null.</summary>
    internal string? Shown => _setup.Model is not null ? "Setup" : _load.Visit.Shown ? "Load" : null;

    /// <summary>Gets what names a save. The run menu calls it by the same name as the list.</summary>
    internal SaveText Text => _load.Text;

    /// <summary>Gets the visit of the Load screen.</summary>
    internal LoadVisit Visit => _load.Visit;

    /// <summary>Describes the screen that shows for the frame record. The other one is null.</summary>
    internal (LoadObservation? load, SetupReport? setup) Describe()
    {
        return (load: _load.Visit.Shown ? new LoadObservation(model: _load.Visit.Model) : null,
                setup: _setup.Model is { } model ? new SetupReport(model: model) : null);
    }

    /// <summary>
    /// Opens the settings of a new run. Its buttons take a press in the same frame. The values come from the files of
    /// this moment.
    /// </summary>
    internal void OpenNew(bool hosted, string profile)
    {
        _tools.Gateway.RequireThread();
        try
        {
            _setup.Model = new SetupModel(copy: _tools.Scene.Copy, hosted: hosted, profile: profile,
                    documents: RootResources.Documents(gateway: _tools.Gateway));
        }
        catch (InvalidDataException error)
        {
            _fail(arg1: hosted, arg2: error);
            return;
        }

        _tools.Input.Clear();
        _tools.Root.GetNode<Control>(path: "Menu").Visible = false;
        Show();
    }

    /// <summary>Opens the list of the saved runs over the main menu.</summary>
    internal void OpenLoad()
    {
        _tools.Gateway.RequireThread();
        _tools.Input.Clear();
        _tools.Root.GetNode<Control>(path: "Menu").Visible = false;
        _load.Visit.Open(now: checked((long)Time.GetTicksMsec()));
        Show();
    }

    /// <summary>Uses a key while a screen shows. The mouse goes on to the controls.</summary>
    internal bool Route(InputEvent input)
    {
        return _setup.Route(input: input) || _load.Route(input: input);
    }

    /// <summary>Opens the run after a press of Start, and draws the present state. It runs once per frame.</summary>
    internal void Step()
    {
        _tools.Gateway.RequireThread();
        if (_setup.Model is { } model && model.Due())
        {
            Start(model: model);
        }

        Show();
    }

    /// <summary>Draws the present state.</summary>
    internal void Show()
    {
        _setup.Show();
        _load.Show();
    }

    /// <summary>Hides every screen.</summary>
    internal void Close()
    {
        _setup.Model = null;
        _load.Visit.Close();
        Show();
    }

    private readonly RunTools _tools;
    private readonly LoadScreen _load;
    private readonly SetupScreen _setup;
    private readonly Action<OpenRun, RunDocuments?, SavedRun?> _begin;
    private readonly Action<bool, Exception> _fail;

    /// <summary>
    /// Reads the files again, writes the values of the host into them and opens the run with exactly this set. It asks
    /// no session that still closes, because the run gets its own exit save.
    /// </summary>
    private void Start(SetupModel model)
    {
        _tools.Gateway.RequireThread();
        try
        {
            RunDocuments documents = RootResources.Documents(gateway: _tools.Gateway);
            RunSettings settings = model.Form.Settings
                    ?? throw new InvalidOperationException(message: "RUN_SETTING_NUMBER");
            _begin(arg1: new OpenRun
            {
                RunId = Guid.NewGuid().ToString(format: "N"),
                Name = OpenRun.Fit(name: model.Form.Name),
                Hosted = model.Hosted,
                Settings = settings,
            }, arg2: settings.Apply(documents: documents), arg3: null);
        }
        catch (InvalidDataException error)
        {
            _fail(arg1: model.Hosted, arg2: error);
        }
    }
}
