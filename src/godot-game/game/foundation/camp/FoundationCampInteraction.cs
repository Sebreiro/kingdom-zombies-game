using System;
using System.Collections.Immutable;
using System.Text.Json;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Owns the camp window view state: the main-building signal, the camp scope request lifetime, command routing, the
/// active tab, the closing rules, the Escape steps and the click gate. The site panel state lives in
/// <see cref="CampWindowSiteState"/>, the action request lifetime in <see cref="CampWindowRequests"/> and the fixed
/// layout rules in <see cref="CampWindowChrome"/>; this class reads them through its own members. None of it enters
/// the host root, the protocol or the snapshot (B-12); the Godot presenter only draws what this model decides.
/// </summary>
internal sealed class FoundationCampInteraction
{
    internal const string CampScope = "camp";
    internal const long RetryMilliseconds = 1000;
    internal const long NoticeMilliseconds = 2000;
    internal const string CloseCopy = "camp.close";
    internal const string PendingCopy = "camp.pending.opening";
    internal const string UnavailableCopy = "camp.error.unavailable";
    internal const string AccessCopy = "camp.access.main";
    internal const string CaptureCopy = "camp.hud.close-camp-first";
    internal const string HintCopy = "camp.hint.main";
    internal const string SiteHintCopy = "camp.hint.site";
    internal const string CountHintCopy = "target.hint";
    internal const string SiteCaptureCopy = "camp.hud.close-site-first";
    internal const string SiteAccessCopy = "camp.access.site";
    internal const string SiteCloseCopy = "camp.site.close";
    internal const string OrderPendingCopy = "camp.pending.order";

    internal FoundationCampInteraction()
    {
        SiteState = new CampWindowSiteState(owner: this);
    }

    /// <summary>Gets the shared stash target the Stash tab preselects, with the literals the drivers use.</summary>
    internal static (string kind, string id) StashTarget { get; } = ("Stash", "foundation.stash");

    internal bool Open { get; private set; }
    internal CampWindowTab Active { get; private set; }

    /// <summary>Gets whether the open window waits for the current epoch's camp scope.</summary>
    internal bool Pending { get; private set; }

    /// <summary>Gets the last main-building signal of the current control epoch, or null without one.</summary>
    internal CampWindowSignal? Current { get; private set; }

    /// <summary>Gets whether the last observation had a live session, which D-30's opening path needs.</summary>
    internal bool Connected { get; private set; }

    /// <summary>Gets the HUD Open inventory reason while the window or site panel captures input (UIC-12).</summary>
    internal string? CaptureId => Site is not null ? SiteCaptureCopy : Open ? CaptureCopy : null;

    /// <summary>
    /// Gets the world hint reach row while every panel is closed: the number of the targets when E opens their list,
    /// else the main building or the site in reach (UA-3, UA-6). A rally alone has its own prompt.
    /// </summary>
    internal string? ReachId => Open || Site is not null ? null : Current is { Targets: >= 2 } ? CountHintCopy
            : Current is { AtMainBuilding: true } ? HintCopy : !Sites.IsEmpty ? SiteHintCopy : null;

    /// <summary>Gets or sets the target that the player chose for the next Interact, or null.</summary>
    internal TargetRow? Aim { get; set; }

    /// <summary>Gets the action request lifetime: the request in flight and the last result of each tab.</summary>
    internal CampWindowRequests Requests { get; } = new();

    /// <summary>Gets the site panel state: the sites in reach, the shown site and its list and pending flags.</summary>
    internal CampWindowSiteState SiteState { get; }

    /// <summary>Gets the sites in reach for the current control epoch, nearest first (empty without it).</summary>
    internal ImmutableArray<string> Sites => SiteState.Sites;

    /// <summary>Gets the site the open site panel shows, or null while the panel is closed.</summary>
    internal string? Site => SiteState.Site;

    /// <summary>Gets whether the site panel's in-reach site list is open.</summary>
    internal bool SiteList => SiteState.SiteList;

    /// <summary>Gets whether the open site panel waits for the current epoch's camp scope (UIC-04).</summary>
    internal bool SitePending => SiteState.SitePending;

    /// <summary>Gets the one guest request still waiting for its action result (UIC-05; one per window).</summary>
    internal CampWindowSubmission? InFlight => Requests.InFlight;

    /// <summary>
    /// Reads the main-building signal from the camp scope of the given living control epoch. A missing scope, a scope
    /// of another epoch or an AtMainBuilding value that is not a JSON boolean gives no signal (fail closed: T-07-65).
    /// With the own survivor the signal also says how many targets E finds.
    /// </summary>
    internal static CampWindowSignal? Read(FoundationRunReadback? readback, long epoch, string? survivor = null)
    {
        return AtMain(readback: readback, epoch: epoch) is not { } at ? null
                : new CampWindowSignal(epoch: epoch, atMainBuilding: at)
                {
                    Targets = TargetChoice.Find(readback: readback, epoch: epoch, survivor: survivor).Length,
                };
    }

    /// <summary>Gets whether the camp scope of the control says that the player stands at the main building; null when
    /// it says nothing about it.</summary>
    internal static bool? AtMain(FoundationRunReadback? readback, long epoch)
    {
        if (epoch <= 0 || readback is null || !readback.Views.TryGetValue(key: CampScope,
                value: out FoundationRunView? view) || view.Epoch != epoch
                || view.Header.ValueKind is not JsonValueKind.Object
                || !view.Header.TryGetProperty(propertyName: "AtMainBuilding", value: out JsonElement at)
                || at.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return null;
        }

        return at.ValueKind is JsonValueKind.True;
    }

    /// <summary>
    /// Reads the survivor's own public People row AtMainBuilding (the host's main-building rule of the camp scope) so E
    /// at the main building opens the window before this epoch's first scope arrives (D-30). A missing world, row or
    /// non-boolean value gives false (fail closed), so E keeps its delegated route.
    /// </summary>
    internal static bool WorldAtMainBuilding(FoundationRunReadback? readback, string? survivor)
    {
        if (survivor is null || readback?.World is not { ValueKind: JsonValueKind.Object } world
                || !world.TryGetProperty(propertyName: "People", value: out JsonElement people)
                || people.ValueKind is not JsonValueKind.Array)
        {
            return false;
        }

        foreach (JsonElement row in people.EnumerateArray())
        {
            if (row.ValueKind is JsonValueKind.Object
                    && row.TryGetProperty(propertyName: "Id", value: out JsonElement id)
                    && id.ValueKind is JsonValueKind.String && StringComparer.Ordinal.Equals(x: id.GetString(),
                            y: survivor))
            {
                return row.TryGetProperty(propertyName: "AtMainBuilding", value: out JsonElement at)
                        && at.ValueKind is JsonValueKind.True;
            }
        }

        return false;
    }

    /// <summary>Fits a measured heading into the available width, cutting it (never below 0) when it crosses.</summary>
    internal static (float Width, bool Cut) Fit(float measured, float available)
    {
        if (!CampWindowChrome.Valid(value: measured) || !float.IsFinite(f: available))
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(measured),
                    message: "CAMP_HEADER_WIDTH: a finite, non-negative measured width is required.");
        }

        return measured <= available ? (measured, false) : (Math.Max(val1: available, val2: 0), true);
    }

    /// <summary>Gets the first applicable Escape step in the E168 order (D-03).</summary>
    internal static CampWindowEscapeStep Step(bool drag, bool menu, bool list, int bags, bool editing)
    {
        return drag ? CampWindowEscapeStep.CancelDrag : menu ? CampWindowEscapeStep.DismissMenu
                : list ? CampWindowEscapeStep.LeaveList : bags > 0 ? CampWindowEscapeStep.CloseBag
                        : editing ? CampWindowEscapeStep.LeaveField : CampWindowEscapeStep.CloseWindow;
    }

    /// <summary>
    /// Stores the current epoch's signal and returns how an open window must close (D-05). Only the camp signal, the
    /// epoch and the connection are inputs, so a status or health change alone never closes the window.
    /// </summary>
    internal CampWindowClosing Observe(CampWindowSignal? signal, long epoch, bool connected)
    {
        Connected = connected;
        Current = connected && signal is not null && signal.Epoch == epoch ? signal : null;
        if (!Open)
        {
            Pending = false;
            return CampWindowClosing.None;
        }

        if (!connected || epoch <= 0 || epoch != _epoch)
        {
            return CampWindowClosing.Silent;
        }

        Pending = Current is null;
        return Current is { AtMainBuilding: false } ? CampWindowClosing.AccessLost : CampWindowClosing.None;
    }

    /// <summary>
    /// Routes E, I and Escape. Closed, E opens the window only at the main building with the own workspace closed
    /// (D-01, UA-3): the camp scope's signal decides, and before this epoch's first scope arrives the survivor's own
    /// public People row decides (<paramref name="worldAtMainBuilding"/>), so the window opens in its opening state
    /// rather than the Phase 6 nearby workspace (D-30). That path needs a live session: while disconnected the cached
    /// row never opens the window. Every other command keeps its delivered Phase 6 route. Open, E is consumed and I
    /// closes (D-03). A chosen target decides in place of the signal: only the main building opens the window.
    /// </summary>
    internal CampWindowRoute Decide(InputWorkspaceCommand command, bool workspaceOpen,
            bool worldAtMainBuilding = false)
    {
        if (!Open)
        {
            bool atMain = Aim is { } aim ? aim.Kind is TargetKind.Camp : Current is { AtMainBuilding: true }
                    || Current is null && Connected && worldAtMainBuilding;
            return command is InputWorkspaceCommand.Interact && !workspaceOpen && atMain
                    ? CampWindowRoute.Open : CampWindowRoute.Delegate;
        }

        return command switch
        {
            InputWorkspaceCommand.Interact => CampWindowRoute.Consume,
            InputWorkspaceCommand.Inventory => CampWindowRoute.Close,
            InputWorkspaceCommand.Escape => Active is CampWindowTab.Stash ? CampWindowRoute.EscapeStash
                    : CampWindowRoute.EscapeTab,
            _ => CampWindowRoute.Delegate,
        };
    }

    /// <summary>
    /// Routes E, I and Escape for the site panel before <see cref="Decide"/> (UA-3). Open, the panel answers every
    /// command: E is consumed, I closes and Escape steps. Closed, E opens it only away from the main building, with
    /// the camp window and the own workspace closed, and a site in reach that is the only target; every
    /// other case gives None, so the window's route (main building, then the nearby workspace) keeps the rest. A chosen
    /// site opens it also at the main building and beside a rally, and another chosen target never does.
    /// </summary>
    internal CampWindowSiteRoute DecideSite(InputWorkspaceCommand command, bool workspaceOpen)
    {
        if (Site is not null)
        {
            return command switch
            {
                InputWorkspaceCommand.Inventory => CampWindowSiteRoute.Close,
                InputWorkspaceCommand.Escape => CampWindowSiteRoute.Escape,
                _ => CampWindowSiteRoute.Consume,
            };
        }

        return command is InputWorkspaceCommand.Interact && !Open && !workspaceOpen
                && !Sites.IsEmpty && (Aim is { } aim ? aim.Kind is TargetKind.Site
                        : Current is { AtMainBuilding: false, Targets: < 2 }) ? CampWindowSiteRoute.Open
                : CampWindowSiteRoute.None;
    }

    /// <summary>Gets the site panel's Escape step: leave the site list first, then close the panel (E168).</summary>
    internal CampWindowEscapeStep SiteStep()
    {
        return Step(drag: false, menu: false, list: SiteList, bags: 0, editing: false);
    }

    /// <summary>Opens the window for the epoch on Stash, every time (D-01).</summary>
    internal void Show(long epoch)
    {
        Open = true;
        Active = CampWindowTab.Stash;
        _epoch = epoch;
        Pending = Current is null || Current.Epoch != epoch;
    }

    /// <summary>Selects a tab and reports leaving or entering Stash; the active tab changes nothing (D-04).</summary>
    internal (bool LeaveStash, bool EnterStash) Select(CampWindowTab tab)
    {
        if (!Open || tab == Active)
        {
            return (false, false);
        }

        bool leave = Active is CampWindowTab.Stash;
        Active = tab;
        return (leave, tab is CampWindowTab.Stash);
    }

    internal void Close()
    {
        Open = false;
        Active = CampWindowTab.Stash;
        Pending = false;
        _epoch = 0;
        Requests.Clear();
    }

    internal void Reset()
    {
        Close();
        SiteState.CloseSite();
        SiteState.Sites = [];
        Current = null;
        _requestedEpoch = 0;
        _requestedAt = 0;
    }

    /// <summary>
    /// Gets whether the camp scope must be requested: once per living control epoch, and again at most once per
    /// 1000 ms while that epoch's scope is still absent.
    /// </summary>
    internal bool NeedsRequest(long epoch, long now)
    {
        return epoch > 0 && (epoch != _requestedEpoch
                || Current is null && now - _requestedAt >= RetryMilliseconds);
    }

    internal void Requested(long epoch, long now)
    {
        _requestedEpoch = epoch;
        _requestedAt = now;
    }

    /// <summary>
    /// Gets whether a control of the tab may submit: open, not pending, active tab only, and no request in flight
    /// (E168; UIC-05: one press submits one request). The Main building tab and the site panel are the two
    /// structure-order surfaces and never coexist, so while the panel is open it submits under
    /// <see cref="CampWindowTab.Main"/> and every other tab is refused.
    /// </summary>
    internal bool Accepts(CampWindowTab tab)
    {
        if (Site is not null)
        {
            return tab is CampWindowTab.Main && !SitePending && InFlight is null;
        }

        return Open && !Pending && tab == Active && InFlight is null;
    }

    internal CampWindowObservation Snapshot(string? selected = null, string? food = null, int? quantity = null,
            string? feedback = null)
    {
        return new CampWindowObservation(open: Open, tab: Active.ToString(), pending: Pending,
                atMainBuilding: Current?.AtMainBuilding, requestedEpoch: _requestedEpoch,
                inFlight: InFlight?.Terms.Kind, selected: selected, food: food, quantity: quantity,
                feedback: feedback, site: Site, siteList: Site is null ? null : SiteList,
                reach: Sites.IsEmpty ? null : Sites);
    }

    private long _epoch;
    private long _requestedEpoch;
    private long _requestedAt;
}
