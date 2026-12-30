using System;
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
    /// <paramref name="load"/> loads a save that the Load screen gives, alone or as a host. <paramref name="begin"/>
    /// opens a run and reports a failure to <see cref="Fail"/>. <paramref name="home"/> shows the main menu with a
    /// message, on New solo run or on the button that was used last.
    /// </summary>
    internal StartScreen(RunTools tools, SaveService saves, Action<SaveEntry, bool> load,
            Action<OpenRun, RunDocuments?, SavedRun?> begin, Action<bool, string> home)
    {
        tools.Gateway.RequireThread();
        _tools = tools;
        _load = new LoadScreen(tools: tools, saves: saves, load: load, back: () => home(arg1: false, arg2: ""));
        _visit = new SetupVisit(copy: tools.Scene.Copy, text: _load.Text, load: _load.Visit,
                files: () => RootResources.Files(gateway: tools.Gateway), begin: begin, home: home,
                log: text => GD.Print(what: text));
        _setup = new SetupScreen(tools: tools, visit: _visit);
    }

    /// <summary>Gets the name of the screen that shows, or null.</summary>
    internal string? Shown => _visit.Model is not null ? "Setup" : _load.Visit.Shown ? "Load" : null;

    /// <summary>Gets what names a save. The run menu calls it by the same name as the list.</summary>
    internal SaveText Text => _load.Text;

    /// <summary>Describes the screen that shows for the frame record. The other one is null.</summary>
    internal (LoadObservation? load, SetupReport? setup) Describe()
    {
        return (load: _load.Visit.Shown ? new LoadObservation(model: _load.Visit.Model) : null,
                setup: _visit.Model is { } model ? new SetupReport(model: model) : null);
    }

    /// <summary>Opens the settings of a new run. Its buttons take a press in the same frame.</summary>
    internal void OpenNew(bool hosted, string profile)
    {
        _tools.Gateway.RequireThread();
        _tools.Input.Clear();
        _visit.New(hosted: hosted, profile: profile);
        Show();
    }

    /// <summary>Opens the list of the saved runs over the main menu.</summary>
    internal void OpenLoad()
    {
        _tools.Gateway.RequireThread();
        _tools.Input.Clear();
        _load.Visit.Open(now: checked((long)Time.GetTicksMsec()));
        Show();
    }

    /// <summary>Reads a save and shows its values before its run opens.</summary>
    internal void Load(SaveEntry entry, bool hosted, SetupOpener opener)
    {
        _visit.Load(entry: entry, hosted: hosted, opener: opener);
    }

    /// <summary>
    /// Takes the error of a run that did not open. <paramref name="opening"/> says that it came while the saved run was
    /// opened.
    /// </summary>
    internal void Fail(Exception error, bool opening)
    {
        _visit.Fail(error: error, opening: opening);
        Show();
    }

    /// <summary>Uses a key while a screen shows. The mouse goes on to the controls.</summary>
    internal bool Route(InputEvent input)
    {
        return _setup.Route(input: input) || _load.Route(input: input);
    }

    /// <summary>Opens the run after a press of Start. It runs once per frame, before the run moves on.</summary>
    internal void Enter()
    {
        _visit.Step();
    }

    /// <summary>Draws the present state. It runs once per frame, after everything that can change it.</summary>
    internal void Draw()
    {
        Show();
    }

    /// <summary>Hides every screen.</summary>
    internal void Close()
    {
        _visit.Close();
        _load.Visit.Close();
        Show();
    }

    private readonly RunTools _tools;
    private readonly LoadScreen _load;
    private readonly SetupScreen _setup;
    private readonly SetupVisit _visit;

    /// <summary>Draws the present state. The main menu never shows behind a screen.</summary>
    private void Show()
    {
        _tools.Gateway.RequireThread();
        if (Shown is not null)
        {
            _tools.Root.GetNode<Control>(path: "Menu").Visible = false;
        }

        _setup.Show();
        _load.Show();
    }
}
