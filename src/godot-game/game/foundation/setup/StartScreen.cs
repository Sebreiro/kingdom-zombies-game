using System;
using Godot;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Owns the full screens that stand between the main menu and a run. At most one of them shows, and that one gets the
/// keys.
/// </summary>
internal sealed class StartScreen
{
    /// <summary>
    /// <paramref name="load"/> loads a save that the player chose, alone or as a host. <paramref name="begin"/>
    /// opens a run and reports a failure to <see cref="Fail"/>. <paramref name="home"/> shows the main menu with a
    /// message, on New solo run or on the button that was used last. <paramref name="coordinator"/> gives the present
    /// session, and <paramref name="cancel"/> ends an attempt to join one.
    /// </summary>
    internal StartScreen(RunTools tools, SaveService saves, Action<SaveEntry, bool, SetupOpener> load,
            Action<OpenRun, RunDocuments?, SavedRun?> begin, Action<bool, string> home,
            Func<FoundationCoordinator?> coordinator, Action cancel)
    {
        tools.Gateway.RequireThread();
        _tools = tools;
        Recovery = new RunRecovery(list: saves.List);
        Offer = new MenuRecoveryPane(root: tools.Root, gateway: tools.Gateway, copy: tools.Scene.Copy,
                recovery: Recovery, load: load);
        _load = new LoadScreen(tools: tools, saves: saves, load: (entry, hosted) =>
                load(arg1: entry, arg2: hosted, arg3: SetupOpener.Load), back: () => home(arg1: false, arg2: ""));
        _visit = new SetupVisit(copy: tools.Scene.Copy, text: _load.Text, load: _load.Visit,
                files: () => RootResources.Files(gateway: tools.Gateway), begin: begin, home: home,
                log: text => GD.Print(what: text));
        _setup = new SetupScreen(tools: tools, visit: _visit);
        _joining = new LoadingScreen(root: tools.Root, gateway: tools.Gateway, input: tools.Input,
                copy: tools.Scene.Copy, coordinator: coordinator, cancel: cancel);
    }

    /// <summary>Gets the name of the screen that shows, or null.</summary>
    internal string? Shown
    {
        get
        {
            if (_joining.Shown)
            {
                return "Joining";
            }

            return _visit.Model is not null ? "Setup" : _load.Visit.Shown ? "Load" : null;
        }
    }

    /// <summary>Gets what names a save. The run menu calls it by the same name as the list.</summary>
    internal SaveText Text => _load.Text;

    /// <summary>Gets the run of the chosen profile that did not end normally.</summary>
    internal RunRecovery Recovery { get; }

    /// <summary>Gets the line of the main menu about that run.</summary>
    internal MenuRecoveryPane Offer { get; }

    /// <summary>Takes a run that was lost off the record, so the main menu does not offer it later.</summary>
    internal void Lost()
    {
        Recovery.Ended();
    }

    /// <summary>
    /// Describes the screens for the frame record. The Load screen and the settings are null while they do not show.
    /// </summary>
    internal (LoadObservation? load, SetupReport? setup, JoinObservation? join) Describe()
    {
        return (load: _load.Visit.Shown ? new LoadObservation(model: _load.Visit.Model) : null,
                setup: _visit.Model is { } model ? new SetupReport(model: model) : null, join: _joining.Describe());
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

    /// <summary>
    /// Covers the LAN screen while the player joins the run or the address with this name. The screen follows the join
    /// from then on and goes with it.
    /// </summary>
    internal void OpenJoin(string name)
    {
        _joining.Open(name: name);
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
        return _joining.Route(input: input) || _setup.Route(input: input) || _load.Route(input: input);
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
    private readonly LoadingScreen _joining;

    /// <summary>Draws the present state. Neither the main menu nor the LAN screen shows behind a screen.</summary>
    private void Show()
    {
        _tools.Gateway.RequireThread();
        if (Shown is not null)
        {
            _tools.Root.GetNode<Control>(path: "Menu").Visible = false;
            _tools.Root.GetNode<Control>(path: "Browser").Visible = false;
        }

        _setup.Show();
        _load.Show();
        _joining.Show();
    }
}
