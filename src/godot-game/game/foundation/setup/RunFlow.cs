using System;

using Godot;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Automation;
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
                back: () => ReturnToMenu(), coordinator: () => _coordinator, replace: value =>
                {
                    tools.Runtime.Retire(current: ref _coordinator, closing: ref _closing);
                    _coordinator = value;
                },
                input: tools.Input, copy: tools.Scene.Copy);
        Join = new RunJoin(tools: tools, services: services, menu: Menu, busy: () => _coordinator is not null,
                take: value => _coordinator = value, show: name => Screens?.OpenJoin(name: name));
        Screens = new StartScreen(tools: tools, saves: saves, begin: Begin,
                load: Load,
                home: (first, text) =>
                {
                    ReturnToMenu();
                    if (first)
                    {
                        Home?.Show(played: true);
                        Home?.Say(text: text, wrong: true);
                    }
                }, coordinator: () => _coordinator, cancel: Menu.Cancel);
        Home = new MenuHomePane(root: tools.Root, gateway: tools.Gateway, copy: tools.Scene.Copy, profile: Menu.Profile,
                screens: Screens, entries:
        [
            ("Start", () => NewRun(hosted: false)),
            ("Host", () => NewRun(hosted: true)),
            ("Load", OpenLoad),
            ("Join", Join.Browse),
            ("Settings", tools.Scene.OpenSettings),
            ("Quit", () => Leave(target: ExitTarget.Quit)),
        ]);
        _stage = new RunStage(tools: tools);
        _exit = new RunExit(save: RunExit.Through(saves: saves, session: () => _coordinator?.Session,
                run: () => Current), close: Depart, closed: () => RunExit.Ended(
                        settled: tools.Runtime.Settled(closing: _closing), target: _exit?.Target,
                        saving: saves.Saving), arrive: Arrive);
        _turn = new RunTurn(runtime: tools.Runtime, saves: saves, exit: _exit, lost: Screens.Lost);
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

    /// <summary>Gets the full screens before a run.</summary>
    internal StartScreen Screens { get; }

    /// <summary>Gets whether the player is on the way out, so that no click and no key may reach anything.</summary>
    internal bool HoldsInput => _exit.HoldsInput;

    /// <summary>Gets whether a press of the mouse still belongs to a screen that is gone.</summary>
    internal bool IsOldClick(bool second)
    {
        return _click.IsOld(shown: Shown, second: second, now: _tools.Runtime.NowMilliseconds);
    }

    /// <summary>Opens the settings of a new run. Start there begins it.</summary>
    internal void NewRun(bool hosted)
    {
        _tools.Gateway.RequireThread();
        if (_coordinator is null && Menu.CommitName() && _services.Identity.Selected is { } profile)
        {
            Screens.OpenNew(hosted: hosted, profile: profile.DisplayName);
        }
    }

    /// <summary>
    /// Enters the session of a run. A host first closes its last one, which may wait for a silent guest and hold the
    /// port. A new run reads its rules from the same files that a save of it keeps, and a saved run brings its own, so
    /// exactly one of <paramref name="documents"/> and <paramref name="saved"/> is given. The screen that asked for the
    /// run stays until the run shows, and it takes the error of a run that cannot open.
    /// </summary>
    internal void Begin(OpenRun run, RunDocuments? documents, SavedRun? saved)
    {
        _tools.Gateway.RequireThread();
        _tools.Input.Clear();
        bool opening = false;
        try
        {
            _tools.Runtime.Enter(hosting: run.Hosted, now: checked((long)Time.GetTicksMsec()));
            _tools.Runtime.Generation = checked(_tools.Runtime.Generation + 1);
            if (run.Hosted)
            {
                _tools.Runtime.CloseRetired(closing: _closing);
            }

            _coordinator = _services.Create(connected: run.Hosted,
                    nowMilliseconds: () => _tools.Runtime.NowMilliseconds,
                    session: run.Hosted ? RootResources.Session(gateway: _tools.Gateway) : null);
            _coordinator.Admission.SessionName = run.Name;
            if (saved is not null)
            {
                opening = true;
                _coordinator.Resume(host: run.Hosted, port: RootPlaces.Port(), saved: saved);
                opening = false;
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
            _stage.Show(coordinator: _coordinator);
            Screens.Close();
            Screens.Recovery.Opened(run: run);
        }
        catch (Exception error)
        {
            Clear();
            Screens.Fail(error: error, opening: opening);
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
                    ? Screens.Text.Label(entry: last) : null,
        };
    }

    /// <summary>Shows the saved runs. Like every way into a run it needs a good profile name.</summary>
    internal void OpenLoad()
    {
        _tools.Gateway.RequireThread();
        if (_coordinator is null && Menu.CommitName())
        {
            Screens.OpenLoad();
        }
    }

    /// <summary>
    /// Reads a save and shows its values. Start there goes on with its run, alone or as a host. The mode is the choice
    /// of now and not that of the save. Every later save goes on with the numbers of the same run. A failure and Back
    /// lead to <paramref name="opener"/>. The Load screen has asked for the profile name when it opened.
    /// </summary>
    internal void Load(SaveEntry entry, bool hosted, SetupOpener opener)
    {
        _tools.Gateway.RequireThread();
        if (opener is SetupOpener.Load || Menu.CommitName())
        {
            Screens.Load(entry: entry, hosted: hosted, opener: opener);
        }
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

    /// <summary>
    /// Closes the present session, if there is one, and shows the main menu, once with the reason of an end that this
    /// player did not choose.
    /// </summary>
    internal void ReturnToMenu(SessionReason reason = SessionReason.None)
    {
        _tools.Gateway.RequireThread();
        bool played = _coordinator is not null || reason is not SessionReason.None;
        Clear();
        Screens.Close();
        Screens.Recovery.Refresh();
        Home.Show(played: played);
        if (reason is not SessionReason.None)
        {
            var refusal = new SessionRefusal(reason: reason);
            Home.Say(text: OutcomeState.Farewell(refusal: refusal, defeatDay: _tools.Runtime.DefeatDay,
                    copy: _tools.Scene.Copy, usual: _services.Explain(refusal: refusal, copy: _tools.Scene.Copy)),
                    wrong: OutcomeState.Breaks(refusal: refusal, defeatDay: _tools.Runtime.DefeatDay));
        }
    }

    /// <summary>
    /// Uses the settings of the chosen profile, before the first sound too, moves the run on by the time of one frame,
    /// shows it and names a hosted one to the network. A run that opens in this frame takes its first step in it,
    /// because before that step no ground is known. A game that ends opens no run any more. An error of the
    /// world or of a session that closes comes out of this call at its end, after the saves and the way out had their
    /// turn.
    /// </summary>
    internal void Step(long elapsed)
    {
        _tools.Gateway.RequireThread();
        string profiles = RootPlaces.ProfileDirectory();
        string? folder = LocalProfileService.Folder(directory: profiles,
                playerId: _services.Identity.Selected?.PlayerId ?? "");
        if (Screens.Recovery.Select(folder: folder))
        {
            _tools.Scene.Settings.Restore(directory: folder ?? profiles);
        }

        if (!_exit.HoldsInput)
        {
            Screens.Enter();
        }

        _turn.Step(coordinator: _coordinator, closing: _closing, run: Current, elapsed: elapsed, saved: () =>
        {
            if (Current is not null)
            {
                _notices.Follow(report: _saves.Report, ended: _saves.Ended, menu: _tools.Scene.MenuPage,
                        now: _tools.Runtime.NowMilliseconds);
            }
        });
        _tools.Scene.Held = _saves.Saving;
        if (OutcomeChoice.Target(request: _tools.Scene.TakeRequest()) is { } target)
        {
            Leave(target: target);
        }

        if (_tools.Runtime.TakeEnd(current: ref _coordinator, closing: ref _closing) is { } end)
        {
            Finish(refusal: end);
        }

        if (_coordinator is { Ready: true, Stage: JoinStage.None })
        {
            _stage.Show(coordinator: _coordinator);
            SessionNotices.Step(coordinator: _coordinator, ledger: _tools.Scene.Notices, copy: _tools.Scene.Copy,
                    now: _tools.Runtime.NowMilliseconds, lost: _tools.Runtime.DefeatDay is not null,
                    stopped: _turn.Stopped);
        }

        Screens.Draw();
        Home.Refresh();
        _click.See(shown: Shown, now: _tools.Runtime.NowMilliseconds);
        Advertise();
        _tools.Diagnostics.Persistence ??= Describe;
        _turn.Raise();
    }

    /// <summary>Closes every session at the end of the game.</summary>
    internal void Close()
    {
        _tools.Gateway.RequireThread();
        _tools.Runtime.CloseRetired(closing: _coordinator);
        _tools.Runtime.CloseRetired(closing: _closing);
        _coordinator = null;
        Current = null;
        Screens.Recovery.Dispose();
        _turn.Raise();
    }

    private readonly RunTools _tools;
    private readonly FoundationServices _services;
    private readonly SaveService _saves;
    private readonly SaveNotices _notices;
    private readonly RunStage _stage;
    private readonly RunExit _exit;
    private readonly RunTurn _turn;
    private readonly ScreenClick _click = new();
    private FoundationCoordinator? _coordinator;
    private FoundationCoordinator? _closing;

    /// <summary>Where others can join the hosted run. Only the menu of the host shows it.</summary>
    private string? _address;

    /// <summary>
    /// Gets the screen that shows now, the page of the menu or of the settings over it, or no page, and whether
    /// something covers the world.
    /// </summary>
    private (string screen, RunMenuPage? page, bool covered) Shown
    {
        get
        {
            _tools.Gateway.RequireThread();
            string run = _tools.Runtime.DefeatDay is null ? "World" : "Defeat";
            string screen = _tools.Root.GetNode<Control>(path: "Menu").Visible ? "Menu" : run;
            screen = _tools.Root.GetNode<Control>(path: "Browser").Visible ? "Browser" : screen;
            return (Screens.Shown ?? screen, _tools.Scene.MenuPage, _tools.Scene.Workspace.CapturesWorld);
        }
    }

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
        Screens.Recovery.Ended();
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

    /// <summary>Closes the present session, if there is one, and takes everything of it off the screen.</summary>
    private void Clear()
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
    }

    /// <summary>
    /// Leaves a session that ended by itself. A lost or closed host leads to the main menu, and every answer to an
    /// attempt to join leads back to the LAN screen. Both tell the reason.
    /// </summary>
    private void Finish(SessionRefusal refusal)
    {
        if (refusal.LeadsHome)
        {
            ReturnToMenu(reason: refusal.Reason);
        }
        else
        {
            Menu.CancelAttempt();
            Menu.Recover(refusal: refusal);
        }
    }

    /// <summary>Describes the shown screen and the saves of the run for the frame record.</summary>
    private PersistenceObservation Describe()
    {
        BrowserObservation? browser = Menu.Describe();
        return new PersistenceObservation(screen: Shown.screen, run: Current,
                save: _saves.Report, exit: _exit, notices: _tools.Scene.Notices, open: Screens.Describe())
        {
            End = new EndObservation(refusal: _tools.Runtime.End),
            Message = Home.Message,
            Browser = browser,
            Recovery = RecoveryObservation.Of(offer: Screens.Recovery.Offer),
            Rules = new RulesObservation(rules: RootResources.Rules, facts: () => RootResources.Facts),
            Sessions = browser is null ? [] : SessionObservation.Of(services: _services),
        };
    }

    private void Advertise()
    {
        if (_tools.Runtime.Hosting && _coordinator is { Snapshot: FoundationSnapshot snapshot } host
                && host.Session is { } session && Current is { } run && _services.Own is { } own
                && _services.Identity.Selected is PlayerProfile profile)
        {
            _services.Discovery.Advertise(advertisement: RunAdvert.Of(snapshot: snapshot,
                    sessionName: run.Name, profile: profile,
                    places: (host.Admission.Availability, session.Documents.Session.ParticipantLimit),
                    port: RootPlaces.Port(), own: own));
        }
    }
}
