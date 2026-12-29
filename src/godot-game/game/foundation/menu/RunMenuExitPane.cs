using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// Draws the rows of the page for the exit save inside the card of the menu. While the save runs there is no button,
/// but the focus must stay in the menu, or a key would reach what lies below. So one control without a text holds it.
/// It decides nothing.
/// </summary>
internal sealed class RunMenuExitPane
{
    internal RunMenuExitPane(Control parent, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        Group = new VBoxContainer { Name = "SavingPage", Visible = false };
        parent.AddChild(node: Group);
        _hold = Hold();
    }

    internal VBoxContainer Group { get; }

    /// <summary>Gets the control that holds the focus while the save runs.</summary>
    internal Control Target()
    {
        _gateway.RequireThread();
        return _hold;
    }

    private readonly MainThreadGateway _gateway;
    private readonly Control _hold;

    private Control Hold()
    {
        _gateway.RequireThread();
        var hold = new Control
        {
            Name = "Hold",
            FocusMode = Control.FocusModeEnum.All,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        Group.AddChild(node: hold);
        return hold;
    }
}
