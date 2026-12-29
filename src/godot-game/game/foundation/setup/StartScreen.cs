using System;
using Godot;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Owns the full screens that stand between the main menu and a run. At most one of them shows, and that one gets the
/// keys.
/// </summary>
internal sealed class StartScreen
{
    /// <summary><paramref name="load"/> loads a save, alone or as a host. <paramref name="back"/> leaves.</summary>
    internal StartScreen(RunTools tools, SaveService saves, Action<SaveEntry, bool> load, Action back)
    {
        tools.Gateway.RequireThread();
        _tools = tools;
        _load = new LoadScreen(tools: tools, saves: saves, load: load, back: back);
    }

    /// <summary>Gets the name of the screen that shows, or null.</summary>
    internal string? Shown => _load.Visit.Shown ? "Load" : null;

    /// <summary>Gets what names a save. The run menu calls it by the same name as the list.</summary>
    internal SaveText Text => _load.Text;

    /// <summary>Gets the visit of the Load screen.</summary>
    internal LoadVisit Visit => _load.Visit;

    /// <summary>Describes the Load screen for the frame record, or gives null while it does not show.</summary>
    internal LoadObservation? Describe()
    {
        return _load.Visit.Shown ? new LoadObservation(model: _load.Visit.Model) : null;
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
        return _load.Route(input: input);
    }

    /// <summary>Draws the present state once per frame.</summary>
    internal void Show()
    {
        _load.Show();
    }

    /// <summary>Hides every screen.</summary>
    internal void Close()
    {
        _load.Visit.Close();
        Show();
    }

    private readonly RunTools _tools;
    private readonly LoadScreen _load;
}
