using System;
using Godot;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Setup;

/// <summary>Leads this player into the run of somebody else.</summary>
internal sealed class RunJoin
{
    /// <summary>
    /// <paramref name="busy"/> tells whether a session exists, and <paramref name="take"/> gets the new one.
    /// </summary>
    internal RunJoin(RunTools tools, FoundationServices services, FoundationMenu menu, Func<bool> busy,
            Action<FoundationCoordinator> take)
    {
        _tools = tools;
        _services = services;
        _menu = menu;
        _busy = busy;
        _take = take;
    }

    /// <summary>Shows the join screen.</summary>
    internal void Browse()
    {
        _tools.Gateway.RequireThread();
        if (_busy() || !_menu.CommitName())
        {
            return;
        }

        _tools.Input.Clear();
        _tools.Root.GetNode<Control>(path: "Menu").Visible = false;
        _tools.Root.GetNode<Control>(path: "Browser").Visible = true;
        _menu.Browse();
    }

    /// <summary>Joins the chosen session or the host with the typed address.</summary>
    internal void Address()
    {
        _tools.Gateway.RequireThread();
        if (_busy())
        {
            return;
        }

        string address = _menu.RequestedAddress ?? _tools.Root.GetNode<LineEdit>(path: "Browser/Address").Text;
        if (!FoundationEndpoint.TryParse(value: address.Trim(), address: out string host, port: out int port))
        {
            _tools.Root.GetNode<Label>(path: "Browser/Feedback").Text =
                    "Enter a valid host address, then choose Join address.";
            _tools.Root.GetNode<LineEdit>(path: "Browser/Address").GrabFocus();
            return;
        }

        try
        {
            _tools.Runtime.NowMilliseconds = checked((long)Time.GetTicksMsec());
            _tools.Runtime.End = SessionRefusal.None;
            _tools.Input.Clear();
            _tools.Runtime.Hosting = false;
            FoundationCoordinator coordinator = _services.Create(connected: true,
                    nowMilliseconds: () => _tools.Runtime.NowMilliseconds);
            _take(obj: coordinator);
            coordinator.Join(address: host, port: port, expectedSessionId: _menu.RequestedSessionId);
            _tools.Root.GetNode<Label>(path: "Browser/Feedback").Text = "Connecting to " + host + "…";
            _menu.Attempt(origin: _tools.Root.GetViewport().GuiGetFocusOwner()?.GetPath().ToString()
                    .EndsWith(value: "JoinSession", comparisonType: StringComparison.Ordinal) == true
                    ? "Browser/Footer/JoinSession" : "Browser/JoinAddress");
        }
        catch (Exception error)
        {
            _menu.CancelAttempt();
            _tools.Runtime.End = new SessionRefusal(reason: SessionReason.Network);
            _menu.Recover(refusal: _tools.Runtime.End);
            GD.Print(what: "Recoverable join: " + error.Message);
        }
    }

    private readonly RunTools _tools;
    private readonly FoundationServices _services;
    private readonly FoundationMenu _menu;
    private readonly Func<bool> _busy;
    private readonly Action<FoundationCoordinator> _take;
}
