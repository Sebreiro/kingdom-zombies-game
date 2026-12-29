using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Notices;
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
        _notices = new SaveNotices(ledger: tools.Scene.Notices, copy: tools.Scene.Copy);
        Menu = new FoundationMenu(root: tools.Root, gateway: tools.Gateway, services: services,
                join: () => Join?.Address(),
                back: ReturnToMenu, coordinator: () => _coordinator, replace: value =>
                {
                    tools.Runtime.Retire(current: ref _coordinator, closing: ref _closing);
                    _coordinator = value;
                },
                input: tools.Input);
        Join = new RunJoin(tools: tools, services: services, menu: Menu, busy: () => _coordinator is not null,
                take: value => _coordinator = value);
        LoadList = new LoadScreen(tools: tools, saves: saves, load: Load, back: ReturnToMenu);
        Home = new MenuHomePane(root: tools.Root, gateway: tools.Gateway, copy: tools.Scene.Copy, profile: Menu.Profile,
                entries:
        [
            ("Start", () => NewRun(hosted: false)),
            ("Host", () => NewRun(hosted: true)),
            ("Load", OpenLoad),
            ("Join", Join.Browse),
            ("Settings", tools.Scene.OpenSettings),
            ("Quit", () => Leave(target: ExitTarget.Quit)),
        ]);
        _stage = new RunStage(tools: tools, menu: Menu);
        _exit = new RunExit(save: RunExit.Through(saves: saves, session: () => _coordinator?.Session,
                run: () => Current), close: Depart, closed: () => tools.Runtime.Settled(closing: _closing)
                        && (_exit?.Target is not ExitTarget.Quit || !saves.Saving), arrive: Arrive);
    }

    /// <summary>Gets the present session, or null in the menus.</summary>
    internal FoundationCoordinator? Coordinator => _coordinator;

    /// <summary>Gets the run that this player owns, or null in the menus and for a guest.</summary>
    internal OpenRun? Current { get; private set; }

    /// <summary>Gets the main menu and the join screen.</summary>
    internal FoundationMenu Menu { get; }

    /// <summary>Gets the entries of the main menu.</summary>
    internal MenuHomePane Home { get; }

    /// <summary>Gets the way into the run of somebody else.</summary>
    internal RunJoin Join { get; }

    /// <summary>Gets the screen with the saved runs.</summary>
    internal LoadScreen LoadList { get; }

    /// <summary>Gets whether the player is on the way out, so that no click and no key may reach anything.</summary>
    internal bool HoldsInput => _exit.HoldsInput;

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

        Begin(run: run, documents: documents, saved: null);
    }

    /// <summary>
    /// Enters the session of a run. A host first closes its last one, which may wait for a silent guest and hold the
    /// port. A new run reads its rules from the same files that a save of it keeps, and a saved run brings its own, so
    /// exactly one of <paramref name="documents"/> and <paramref name="saved"/> is given. A save that cannot be opened
    /// leaves the Load screen as it is and shows the reason there.
    /// </summary>
    internal void Begin(OpenRun run, RunDocuments? documents, SavedRun? saved)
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
            if (saved is not null)
            {
                _coordinator.Resume(host: run.Hosted, port: RootPlaces.Port(), saved: saved);
            }
            else
            {
                Start(coordinator: _coordinator, hosted: run.Hosted, documents: documents
                        ?? throw new ArgumentNullException(paramName: nameof(documents)));
            }

#if DEBUG
            if (FoundationCoordinator.ShouldFailEntry(generation: _tools.Runtime.Generation))
            {
                throw new InvalidOperationException(message: "Scoped one-shot scene construction fixture");
            }
#endif

            _address = run.Hosted ? RunAdvert.Reachable(all: IP.GetLocalAddresses(), port: RootPlaces.Port()) : null;
            Current = run;
            _tools.Runtime.Remainder = 0;
            LoadList.Visit.Close();
            LoadList.Show();
            _stage.Show(coordinator: _coordinator);
        }
        catch (InvalidDataException error) when (saved is not null && LoadList.Visit.Shown)
        {
            _tools.Runtime.Retire(current: ref _coordinator, closing: ref _closing);
            LoadList.Visit.Model.Refuse(reason: SaveReason.Changed);
            GD.Print(what: "Recoverable load: " + error.Message);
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
            case RunMenuAction.RetrySave:
                _exit.Retry();
                return true;
            case RunMenuAction.StayInRun:
                _exit.Stay();
                return true;
            case RunMenuAction.LeaveUnsaved:
                _exit.LeaveUnsaved();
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
            Save = _notices.Line(report: _saves.Report),
            Seen = _notices.Seen,
            Name = Current?.Name,
            Address = Current?.Hosted == true ? _address : null,
            Profile = _services.Identity.Selected?.DisplayName,
            Exit = (_exit.State, _exit.Target, _exit.Reason),
            LastSave = _exit.State is ExitState.Failed && _saves.Report.Last is { } last
                    ? LoadList.Text.Label(entry: last) : null,
        };
    }

    /// <summary>Shows the saved runs.</summary>
    internal void OpenLoad()
    {
        _tools.Gateway.RequireThread();
        if (_coordinator is not null)
        {
            return;
        }

        _tools.Input.Clear();
        _tools.Root.GetNode<Control>(path: "Menu").Visible = false;
        LoadList.Visit.Open(now: checked((long)Time.GetTicksMsec()));
        LoadList.Show();
    }

    /// <summary>
    /// Reads a save and goes on with its run, alone or as a host. The mode is the choice of now and not that of the
    /// save. Every later save goes on with the numbers of the same run.
    /// </summary>
    internal void Load(SaveEntry entry, bool hosted)
    {
        _tools.Gateway.RequireThread();
        LoadList.Visit.Read(entry: entry, start: saved => Begin(run: new OpenRun
        {
            RunId = entry.RunId,
            Name = entry.Header?.RunName ?? "",
            Hosted = hosted,
            Settings = saved.Settings,
        }, documents: null, saved: saved));
    }

    /// <summary>
    /// Ends the run of this player. It is the only way out of a run that somebody chose, and out of the game, also
    /// from the menus. An own run is saved first, except after its defeat.
    /// </summary>
    internal void Leave(ExitTarget target)
    {
        _tools.Gateway.RequireThread();
        _exit.Ask(target: target, saves: Current is not null && _coordinator?.Session?.Ended == false);
    }

    /// <summary>Closes the present session, if there is one, and shows the main menu.</summary>
    internal void ReturnToMenu()
    {
        _tools.Gateway.RequireThread();
        bool played = _coordinator is not null;
        _tools.Scene.Reset();
        Current = null;
        LoadList.Visit.Close();
        LoadList.Show();
        _tools.Runtime.Retire(current: ref _coordinator, closing: ref _closing);
        _services.Discovery.Advertise(advertisement: null);
        _tools.Input.Clear();
        _tools.Input.SetContext(gameplay: false);
        _tools.Runtime.Remainder = 0;
        _stage.Clear();
        Home.Show(played: played);
    }

    /// <summary>
    /// Moves the run on by the time of one frame, shows it and names a hosted one to the network. The world goes on
    /// while the exit save is written. A run that was lost in this frame ends the way out before the saves drop what
    /// still waits, and a file that is complete in this frame closes the run in this frame.
    /// </summary>
    internal void Step(long elapsed)
    {
        _tools.Gateway.RequireThread();
        _coordinator?.Update(elapsedMilliseconds: elapsed);
        if (_coordinator is { Finished: true } or { Session.Ended: true })
        {
            _exit.Defeat();
        }

        _saves.Step(session: _coordinator?.Session, run: Current);
        if (Current is not null)
        {
            _notices.Follow(report: _saves.Report, ended: _saves.Ended, menu: _tools.Scene.MenuPage,
                    now: _tools.Runtime.NowMilliseconds);
        }

        _closing?.Update(elapsedMilliseconds: 0);
        _tools.Runtime.TickRetired();
        _exit.Step();
        _tools.Scene.Held = _saves.Saving;
        if (OutcomeChoice.Target(request: _tools.Scene.TakeRequest()) is { } target)
        {
            Leave(target: target);
        }

        if (_coordinator?.Finished == true)
        {
            Finish(reason: _coordinator.Error);
        }

        if (_coordinator?.Ready == true)
        {
            _stage.Show(coordinator: _coordinator);
        }

        LoadList.Show();
        Home.Refresh();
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
    private readonly SaveNotices _notices;
    private readonly RunStage _stage;
    private readonly RunExit _exit;
    private FoundationCoordinator? _coordinator;
    private FoundationCoordinator? _closing;

    /// <summary>Where others can join the hosted run. Only the menu of the host shows it.</summary>
    private string? _address;

    /// <summary>Opens a new run. A test can ask for its own one here, and never for a saved run.</summary>
    private void Start(FoundationCoordinator coordinator, bool hosted, RunDocuments documents)
    {
        bool observeWorld = !hosted
                && FoundationCoordinator.UseObservedWorld(generation: _tools.Runtime.Generation)
                && DisplayServer.GetName() is "headless";
        string? fixture = null;
#if DEBUG
        fixture = FoundationAutomation.TakeFixture(host: hosted);
#endif
        coordinator.Start(host: hosted, port: RootPlaces.Port(), observeWorld: observeWorld,
                read: documents.Bytes, fixture: fixture);
    }

    /// <summary>
    /// Closes the session on the way out, so its goodbye goes to the others. A game that ends keeps the last picture
    /// until its end, so the main menu never shows for a moment.
    /// </summary>
    private void Depart()
    {
        if (_exit.Target is not ExitTarget.Quit)
        {
            ReturnToMenu();
            return;
        }

        _tools.Input.Clear();
        Current = null;
        _tools.Runtime.Retire(current: ref _coordinator, closing: ref _closing);
        _services.Discovery.Advertise(advertisement: null);
    }

    /// <summary>
    /// Opens what the player wanted after the run. The main menu shows since the close. A new run gets the mode of the
    /// old one.
    /// </summary>
    private void Arrive(ExitTarget target)
    {
        switch (target)
        {
            case ExitTarget.Quit:
                _tools.Input.Clear();
                _tools.Diagnostics.Quitting();
                _tools.Root.GetTree().Quit();
                break;
            case ExitTarget.NewRun:
                NewRun(hosted: _tools.Runtime.Hosting);
                break;
            case ExitTarget.Load:
                OpenLoad();
                break;
        }
    }

    /// <summary>Goes back to the main menu after a start that did not work.</summary>
    private void Fail(bool hosted, Exception error)
    {
        ReturnToMenu();
        Home.Say(text: hosted
                ? "Could not host a session. Check your network and try again."
                : "Could not start the scene. Try again.");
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
        return new PersistenceObservation(screen: LoadList.Visit.Shown ? "Load" : screen, run: Current,
                save: _saves.Report, exit: _exit, notices: _tools.Scene.Notices, load: LoadList.Visit.Shown
                        ? new LoadObservation(model: LoadList.Visit.Model) : null);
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
