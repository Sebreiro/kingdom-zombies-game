using System;
using System.IO;
using Godot;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;

namespace KingdomZombies.Foundation.Setup;

/// <summary>Leads this player into the run of somebody else.</summary>
internal sealed class RunJoin
{
    /// <summary>
    /// <paramref name="busy"/> tells whether a session exists, and <paramref name="take"/> gets the new one.
    /// <paramref name="show"/> covers the LAN screen with the name of what is joined.
    /// </summary>
    internal RunJoin(RunTools tools, FoundationServices services, FoundationMenu menu, Func<bool> busy,
            Action<FoundationCoordinator> take, Action<string> show)
    {
        _tools = tools;
        _services = services;
        _menu = menu;
        _busy = busy;
        _take = take;
        _show = show;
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
        Settings();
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
        if (string.IsNullOrWhiteSpace(value: address))
        {
            Correct(id: "lan.address.empty");
            return;
        }

        if (!FoundationEndpoint.TryParse(value: address.Trim(), address: out string host, port: out int port))
        {
            Correct(id: "lan.address.invalid");
            return;
        }

        if (Settings() is not { } settings)
        {
            return;
        }

        string session = _menu.RequestedSessionId;
        string? name = session.Length > 0 ? _services.Browser.Selected?.SessionName : null;
        _menu.Attempt(listed: session.Length > 0);
        try
        {
            _tools.Runtime.Enter(hosting: false, now: checked((long)Time.GetTicksMsec()));
            _tools.Input.Clear();
            FoundationCoordinator coordinator = _services.Create(connected: true,
                    nowMilliseconds: () => _tools.Runtime.NowMilliseconds, session: settings);
            _take(obj: coordinator);
            coordinator.Join(address: host, port: port, expectedSessionId: session);
            _show(obj: name ?? address.Trim());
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
    private readonly Action<string> _show;

    /// <summary>Names the fault of the address and leaves the player in its field.</summary>
    private void Correct(string id)
    {
        _tools.Gateway.RequireThread();
        Warn(text: _tools.Scene.Copy.Text(id: id));
        _tools.Root.GetNode<LineEdit>(path: "Browser/Address").GrabFocus();
    }

    private void Warn(string text)
    {
        _tools.Gateway.RequireThread();
        StartLook.Tell(line: _tools.Root.GetNode<Label>(path: "Browser/Feedback"), text: text, wrong: true,
                gateway: _tools.Gateway);
    }

    /// <summary>
    /// Reads the present limits of this computer. With a broken file it gives null, and the player reads which file and
    /// which field are wrong. No other values stand in for them.
    /// </summary>
    private SessionSettings? Settings()
    {
        _tools.Gateway.RequireThread();
        try
        {
            return RootResources.Session(gateway: _tools.Gateway);
        }
        catch (InvalidDataException error) when (DefinitionFault.Of(error: error) is { } fault)
        {
            Warn(text: FaultText.Line(fault: fault, copy: _tools.Scene.Copy));
            return null;
        }
    }
}
