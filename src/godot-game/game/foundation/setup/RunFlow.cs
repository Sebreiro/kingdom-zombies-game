using System;
using System.Collections.Generic;
using Godot;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Multiplayer.Abstractions;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Owns the run of this player: its start, the way into the run of somebody else, each frame and the end.
/// </summary>
internal sealed class RunFlow
{
    internal RunFlow(RunTools tools, FoundationServices services, SaveService saves)
    {
        _tools = tools;
        _services = services;
        _saves = saves;
        Menu = new FoundationMenu(root: tools.Root, gateway: tools.Gateway, services: services, join: JoinAddress,
                back: ReturnToMenu, coordinator: () => _coordinator, replace: value =>
                {
                    tools.Runtime.Retire(current: ref _coordinator, closing: ref _closing);
                    _coordinator = value;
                },
                input: tools.Input);
        Home = new MenuHomePane(root: tools.Root, gateway: tools.Gateway, entries:
        [
            ("Start", () => NewRun(hosted: false)),
            ("Host", () => NewRun(hosted: true)),
            ("Join", Browse),
            ("Sound", tools.Scene.OpenSound),
            ("Controls", tools.Scene.OpenControls),
            ("Quit", () => Leave(target: ExitTarget.Quit)),
        ]);
        _stage = new RunStage(tools: tools, menu: Menu);
        _choice = new OutcomeChoice(leave: ReturnToMenu, start: NewRun);
    }

    /// <summary>Gets the present session, or null in the menus.</summary>
    internal FoundationCoordinator? Coordinator => _coordinator;

    /// <summary>Gets the run that this player owns, or null in the menus and for a guest.</summary>
    internal OpenRun? Current { get; private set; }

    /// <summary>Gets the main menu and the join screen.</summary>
    internal FoundationMenu Menu { get; }

    /// <summary>Gets the entries of the main menu.</summary>
    internal MenuHomePane Home { get; }

    /// <summary>Gets whether a chosen new run waits, so that no click and no key may reach a button.</summary>
    internal bool HoldsInput => _choice.Waits;

    /// <summary>Starts a new run with the shipped rules and the name of the profile.</summary>
    internal void NewRun(bool hosted)
    {
        _tools.Gateway.RequireThread();
        if (_coordinator is not null || !Menu.CommitName())
        {
            return;
        }

        RunDocuments documents;
        OpenRun run;
        try
        {
            PlayerProfile profile = _services.Identity.Selected
                    ?? throw new InvalidOperationException(message: _services.Identity.FailureReason);
            Dictionary<string, byte[]?> resources = RootResources.Load(gateway: _tools.Gateway);
            documents = RunDocuments.Read(read: (path, _) => resources.GetValueOrDefault(key: path));
            run = new OpenRun
            {
                RunId = Guid.NewGuid().ToString(format: "N"),
                Name = OpenRun.Fit(name: _tools.Scene.Copy.Format(id: "run-settings.name.default",
                        arguments: [CampCopyArgument.Label(name: "name", value: profile.DisplayName)])),
                Hosted = hosted,
                Settings = RunSettings.From(documents: documents),
            };
        }
        catch (Exception error)
        {
            Fail(hosted: hosted, error: error);
            return;
        }

        Begin(run: run, documents: documents);
    }

    /// <summary>
    /// Enters the session of a run. A host first closes its last one, which may wait for a silent guest and hold the
    /// port. The session reads its rules from the same files that a save of the run keeps.
    /// </summary>
    internal void Begin(OpenRun run, RunDocuments documents)
    {
        _tools.Gateway.RequireThread();
        _tools.Input.Clear();
        try
        {
            _tools.Runtime.NowMilliseconds = checked((long)Time.GetTicksMsec());
            _tools.Runtime.Feedback = "";
            _tools.Runtime.Generation = checked(_tools.Runtime.Generation + 1);
            _tools.Runtime.Hosting = run.Hosted;
            if (run.Hosted)
            {
                _closing?.Close();
                _tools.Runtime.CloseRetired();
            }

            _coordinator = _services.Create(connected: run.Hosted,
                    nowMilliseconds: () => _tools.Runtime.NowMilliseconds);
            bool observeWorld = !run.Hosted
                    && FoundationCoordinator.UseObservedWorld(generation: _tools.Runtime.Generation)
                    && DisplayServer.GetName() is "headless";
            string? fixture = null;
#if DEBUG
            fixture = FoundationAutomation.TakeFixture(host: run.Hosted);
#endif
            _coordinator.Start(host: run.Hosted, port: RootPlaces.Port(), observeWorld: observeWorld,
                    read: documents.Bytes, fixture: fixture);
#if DEBUG
            if (FoundationCoordinator.ShouldFailEntry(generation: _tools.Runtime.Generation))
            {
                throw new InvalidOperationException(message: "Scoped one-shot scene construction fixture");
            }
#endif

            _address = run.Hosted ? RunAdvert.Reachable(all: IP.GetLocalAddresses(), port: RootPlaces.Port()) : null;
            Current = run;
            _tools.Runtime.Remainder = 0;
            _stage.Show(coordinator: _coordinator);
        }
        catch (Exception error)
        {
            Fail(hosted: run.Hosted, error: error);
        }
    }

    /// <summary>Does what the player chose in the run menu. False means that it cannot be done right now.</summary>
    internal bool Act(RunMenuAction action)
    {
        _tools.Gateway.RequireThread();
        switch (action)
        {
            case RunMenuAction.SaveRun:
                return _coordinator?.Session is not { } session || Current is not { } run
                        || _saves.Save(session: session, run: run, kind: SaveKind.Manual) is not SaveAnswer.Busy;
            case RunMenuAction.LeaveRun:
                Leave(target: ExitTarget.Menu);
                return true;
            case RunMenuAction.QuitGame:
                Leave(target: ExitTarget.Quit);
                return true;
            default:
                return true;
        }
    }

    /// <summary>Gets what the run menu shows about the run in this frame.</summary>
    internal RunMenuFacts Facts()
    {
        _tools.Gateway.RequireThread();
        return new RunMenuFacts
        {
            Copy = _tools.Scene.Copy,
            Save = _saves.Report,
            Seen = _saves.Report.Number,
            Name = Current?.Name,
            Address = Current?.Hosted == true ? _address : null,
        };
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
        Current = null;
        _tools.Input.Clear();
        _tools.Diagnostics.Quitting();
        _tools.Root.GetTree().Quit();
    }

    /// <summary>Closes the present session, if there is one, and shows the main menu.</summary>
    internal void ReturnToMenu()
    {
        _tools.Gateway.RequireThread();
        _tools.Scene.Reset();
        Current = null;
        _tools.Runtime.Retire(current: ref _coordinator, closing: ref _closing);
        _services.Discovery.Advertise(advertisement: null);
        _tools.Input.Clear();
        _tools.Input.SetContext(gameplay: false);
        _tools.Runtime.Remainder = 0;
        _stage.Clear();
        Home.Show();
    }

    /// <summary>Moves the run on by the time of one frame, shows it and names a hosted one to the network.</summary>
    internal void Step(long elapsed)
    {
        _tools.Gateway.RequireThread();
        _coordinator?.Update(elapsedMilliseconds: elapsed);
        _saves.Step(session: _coordinator?.Session, run: Current);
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
        _tools.Diagnostics.Persistence = Describe();
    }

    /// <summary>Closes every session at the end of the game.</summary>
    internal void Close()
    {
        _tools.Gateway.RequireThread();
        _coordinator?.Close();
        _closing?.Close();
        _tools.Runtime.CloseRetired();
        _coordinator = null;
        Current = null;
    }

    private readonly RunTools _tools;
    private readonly FoundationServices _services;
    private readonly SaveService _saves;
    private readonly RunStage _stage;
    private readonly OutcomeChoice _choice;
    private FoundationCoordinator? _coordinator;
    private FoundationCoordinator? _closing;

    /// <summary>Where others can join the hosted run. Only the menu of the host shows it.</summary>
    private string? _address;

    /// <summary>Goes back to the main menu after a start that did not work.</summary>
    private void Fail(bool hosted, Exception error)
    {
        ReturnToMenu();
        Home.Say(text: hosted
                ? "Could not host a session. Check your network and try Host session again."
                : "Could not start the scene. Try Start again.");
        GD.Print(what: "Recoverable scene entry: " + error.Message);
    }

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
            Home.Say(text: OutcomeState.Farewell(reason: reason, defeatDay: Menu.DefeatDay,
                    copy: _tools.Scene.Copy));
        }

        _tools.Runtime.Feedback = reason;
    }

    /// <summary>Describes the shown screen and the saves of the run for the frame record.</summary>
    private PersistenceObservation Describe()
    {
        string run = Menu.DefeatDay is null ? "World" : "Defeat";
        string screen = _tools.Root.GetNode<Control>(path: "Menu").Visible ? "Menu" : run;
        screen = _tools.Root.GetNode<Control>(path: "Browser").Visible ? "Browser" : screen;
        return new PersistenceObservation(screen: screen, run: Current, save: _saves.Report);
    }

    private void Advertise()
    {
        if (_tools.Runtime.Hosting && _coordinator is { Snapshot: FoundationSnapshot snapshot } host
                && Current is { } run && _services.Identity.Selected is PlayerProfile profile)
        {
            _services.Discovery.Advertise(advertisement: RunAdvert.Of(snapshot: snapshot,
                    sessionName: run.Name, profile: profile,
                    availability: host.Admission.Availability, port: RootPlaces.Port()));
        }
    }
}
