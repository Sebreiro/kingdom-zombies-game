using System;
using System.Collections.Generic;
using Godot;
using KingdomZombies.Core.Snapshot;
#if DEBUG
using KingdomZombies.Foundation.Automation;
#endif
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Multiplayer.Abstractions;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Owns the run of this player: its start, the way into the run of somebody else, each frame and the end.
/// </summary>
internal sealed class RunFlow
{
    internal RunFlow(RunTools tools, FoundationServices services)
    {
        _tools = tools;
        _services = services;
        Menu = new FoundationMenu(root: tools.Root, gateway: tools.Gateway, services: services, join: JoinAddress,
                back: ReturnToMenu, coordinator: () => _coordinator, replace: value =>
                {
                    tools.Runtime.Retire(current: ref _coordinator, closing: ref _closing);
                    _coordinator = value;
                },
                input: tools.Input);
        _stage = new RunStage(tools: tools, menu: Menu);
        _choice = new OutcomeChoice(leave: ReturnToMenu, start: NewRun);
    }

    /// <summary>Gets the present session, or null in the menus.</summary>
    internal FoundationCoordinator? Coordinator => _coordinator;

    /// <summary>Gets the main menu and the join screen.</summary>
    internal FoundationMenu Menu { get; }

    /// <summary>Gets whether a chosen new run waits, so that no click and no key may reach a button.</summary>
    internal bool HoldsInput => _choice.Waits;

    /// <summary>
    /// Enters a new session. A host first closes its last one, which may wait for a silent guest and hold the port.
    /// </summary>
    internal void NewRun(bool hosted)
    {
        _tools.Gateway.RequireThread();
        if (_coordinator is not null || !Menu.CommitName())
        {
            return;
        }

        _tools.Input.Clear();
        try
        {
            _tools.Runtime.NowMilliseconds = checked((long)Time.GetTicksMsec());
            _tools.Runtime.Feedback = "";
            _tools.Runtime.Generation = checked(_tools.Runtime.Generation + 1);
            _tools.Runtime.Hosting = hosted;
            if (hosted)
            {
                _closing?.Close();
                _tools.Runtime.CloseRetired();
            }

            _coordinator = _services.Create(connected: hosted,
                    nowMilliseconds: () => _tools.Runtime.NowMilliseconds);
            bool observeWorld = !hosted
                    && FoundationCoordinator.UseObservedWorld(generation: _tools.Runtime.Generation)
                    && DisplayServer.GetName() is "headless";
            Dictionary<string, byte[]?> resources = RootResources.Load(gateway: _tools.Gateway);
            string? fixture = null;
#if DEBUG
            fixture = FoundationAutomation.TakeFixture(host: hosted);
#endif
            _coordinator.Start(host: hosted, port: RootPlaces.Port(), observeWorld: observeWorld,
                    read: (path, _) => resources.GetValueOrDefault(key: path), fixture: fixture);
#if DEBUG
            if (FoundationCoordinator.ShouldFailEntry(generation: _tools.Runtime.Generation))
            {
                throw new InvalidOperationException(message: "Scoped one-shot scene construction fixture");
            }
#endif

            _tools.Runtime.Remainder = 0;
            _stage.Show(coordinator: _coordinator);
        }
        catch (Exception error)
        {
            ReturnToMenu();
            Complain(text: hosted
                    ? "Could not host a session. Check your network and try Host session again."
                    : "Could not start the scene. Try Start again.");
            GD.Print(what: "Recoverable scene entry: " + error.Message);
        }
    }

    /// <summary>Shows the join screen.</summary>
    internal void Browse()
    {
        _tools.Gateway.RequireThread();
        if (_coordinator is not null || !Menu.CommitName())
        {
            return;
        }

        _tools.Input.Clear();
        _tools.Root.GetNode<Control>(path: "Menu").Visible = false;
        _tools.Root.GetNode<Control>(path: "Browser").Visible = true;
        Menu.Browse();
    }

    /// <summary>Joins the chosen session or the host with the typed address.</summary>
    internal void JoinAddress()
    {
        _tools.Gateway.RequireThread();
        if (_coordinator is not null)
        {
            return;
        }

        string address = Menu.RequestedAddress ?? _tools.Root.GetNode<LineEdit>(path: "Browser/Address").Text;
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
            _tools.Runtime.Feedback = "";
            _tools.Input.Clear();
            _tools.Runtime.Hosting = false;
            _coordinator = _services.Create(connected: true,
                    nowMilliseconds: () => _tools.Runtime.NowMilliseconds);
            _coordinator.Join(address: host, port: port, expectedSessionId: Menu.RequestedSessionId);
            _tools.Root.GetNode<Label>(path: "Browser/Feedback").Text = "Connecting to " + host + "…";
            Menu.Attempt(origin: _tools.Root.GetViewport().GuiGetFocusOwner()?.GetPath().ToString()
                    .EndsWith(value: "JoinSession", comparisonType: StringComparison.Ordinal) == true
                    ? "Browser/Footer/JoinSession" : "Browser/JoinAddress");
        }
        catch (Exception error)
        {
            Menu.CancelAttempt();
            Menu.Recover(message: "LAN connection is unavailable. Try again after checking your network.");
            GD.Print(what: "Recoverable join: " + error.Message);
        }
    }

    /// <summary>Ends the run of this player. It is the only way out of a run that somebody chose.</summary>
    internal void Leave(ExitTarget target)
    {
        _tools.Gateway.RequireThread();
        if (target is not ExitTarget.Quit)
        {
            ReturnToMenu();
            return;
        }

        _coordinator?.Close();
        _coordinator = null;
        _tools.Input.Clear();
        _tools.Diagnostics.Quitting();
        _tools.Root.GetTree().Quit();
    }

    /// <summary>Closes the present session, if there is one, and shows the main menu.</summary>
    internal void ReturnToMenu()
    {
        _tools.Gateway.RequireThread();
        _tools.Scene.Reset();
        _tools.Runtime.Retire(current: ref _coordinator, closing: ref _closing);
        _services.Discovery.Advertise(advertisement: null);
        _tools.Input.Clear();
        _tools.Input.SetContext(gameplay: false);
        _tools.Runtime.Remainder = 0;
        _stage.Clear();
        _tools.Root.GetNode<Control>(path: "Menu").Visible = true;
        _tools.Root.GetNode<Button>(path: "Menu/Start").Disabled = false;
        _tools.Root.GetNode<Button>(path: "Menu/Quit").Disabled = false;
        _tools.Root.GetNode<Button>(path: "Menu/Start").GrabFocus();
    }

    /// <summary>Moves the run on by the time of one frame, shows it and names a hosted one to the network.</summary>
    internal void Step(long elapsed)
    {
        _tools.Gateway.RequireThread();
        _coordinator?.Update(elapsedMilliseconds: elapsed);
        _closing?.Update(elapsedMilliseconds: 0);
        _tools.Runtime.TickRetired();
        _choice.Step(request: _tools.Scene.TakeRequest(), hosting: _tools.Runtime.Hosting,
                closed: _closing?.Closed != false, busy: _coordinator is not null
                        || _tools.Root.GetNode<Control>(path: "Browser").Visible);
        if (_coordinator?.Finished == true)
        {
            Finish(reason: _coordinator.Error);
        }

        if (_coordinator?.Ready == true)
        {
            _stage.Show(coordinator: _coordinator);
        }

        Advertise();
    }

    /// <summary>Closes every session at the end of the game.</summary>
    internal void Close()
    {
        _tools.Gateway.RequireThread();
        _coordinator?.Close();
        _closing?.Close();
        _tools.Runtime.CloseRetired();
        _coordinator = null;
    }

    private readonly RunTools _tools;
    private readonly FoundationServices _services;
    private readonly RunStage _stage;
    private readonly OutcomeChoice _choice;
    private FoundationCoordinator? _coordinator;
    private FoundationCoordinator? _closing;

    /// <summary>Goes back to the screen the player came from, with the reason of the end.</summary>
    private void Finish(string reason)
    {
        if (_tools.Root.GetNode<Control>(path: "Browser").Visible)
        {
            Menu.CancelAttempt();
            Menu.Recover(message: reason);
        }
        else
        {
            ReturnToMenu();
            Complain(text: OutcomeState.Farewell(reason: reason, defeatDay: Menu.DefeatDay,
                    copy: _tools.Scene.Copy));
        }

        _tools.Runtime.Feedback = reason;
    }

    private void Complain(string text)
    {
        _tools.Root.GetNode<Label>(path: "Menu/Error").Text = text;
        _tools.Root.GetNode<Control>(path: "Menu/Error").Visible = true;
    }

    private void Advertise()
    {
        if (_tools.Runtime.Hosting && _coordinator is { Snapshot: FoundationSnapshot snapshot } host
                && _services.Identity.Selected is PlayerProfile profile)
        {
            _services.Discovery.Advertise(advertisement: RunAdvert.Of(snapshot: snapshot,
                    sessionName: profile.DisplayName + "'s camp", profile: profile,
                    availability: host.Admission.Availability, port: RootPlaces.Port()));
        }
    }
}
