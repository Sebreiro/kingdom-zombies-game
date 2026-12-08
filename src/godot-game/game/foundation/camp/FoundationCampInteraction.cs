using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Session;
using Rect = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction.Rect;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Owns every piece of camp window view state: the main-building signal, the camp scope request lifetime, command
/// routing, the active tab, the closing rules, the Escape steps, the click gate and the header layout. None of it
/// enters the host root, the protocol or the snapshot (B-12); the Godot presenter only draws what this model decides.
/// </summary>
internal sealed class FoundationCampInteraction
{
    internal const string CampScope = "camp";
    internal const int HeaderTop = 4;
    internal const int HeaderSlot = 40;
    internal const int HeaderRow = 48;
    internal const int Gap = 8;
    internal const int CarriedLeft = 336;
    internal const int Clearance = 16;
    internal const long RetryMilliseconds = 1000;
    internal const long NoticeMilliseconds = 2000;
    internal const string CloseCopy = "camp.close";
    internal const string PendingCopy = "camp.pending.opening";
    internal const string UnavailableCopy = "camp.error.unavailable";
    internal const string AccessCopy = "camp.access.main";
    internal const string CaptureCopy = "camp.hud.close-camp-first";
    internal const string HintCopy = "camp.hint.main";
    internal const string SiteHintCopy = "camp.hint.site";
    internal const string SiteCaptureCopy = "camp.hud.close-site-first";
    internal const string SiteAccessCopy = "camp.access.site";
    internal const string SiteCloseCopy = "camp.site.close";
    internal const string OrderPendingCopy = "camp.pending.order";

    /// <summary>Gets the four tabs in their fixed order (D-01).</summary>
    internal static ImmutableArray<Tab> Tabs { get; } = [Tab.Stash, Tab.People, Tab.Food, Tab.Main];

    /// <summary>Gets the shared stash target the Stash tab preselects, with the literals the drivers use.</summary>
    internal static (string kind, string id) StashTarget { get; } = ("Stash", "foundation.stash");

    internal bool Open { get; private set; }
    internal Tab Active { get; private set; }

    /// <summary>Gets whether the open window waits for the current epoch's camp scope.</summary>
    internal bool Pending { get; private set; }

    /// <summary>Gets the last main-building signal of the current control epoch, or null without one.</summary>
    internal Signal? Current { get; private set; }

    /// <summary>Gets whether the last observation had a live session, which D-30's opening path needs.</summary>
    internal bool Connected { get; private set; }

    /// <summary>Gets the HUD Open inventory reason while the window or site panel captures input (UIC-12).</summary>
    internal string? CaptureId => Site is not null ? SiteCaptureCopy : Open ? CaptureCopy : null;

    /// <summary>
    /// Gets the world hint reach row while every panel is closed: the main building first, then the nearest site in
    /// reach (UA-3, UA-6).
    /// </summary>
    internal string? ReachId => Open || Site is not null ? null : Current is { AtMainBuilding: true } ? HintCopy
            : !Sites.IsEmpty ? SiteHintCopy : null;

    /// <summary>Gets the sites in reach for the current control epoch, nearest first (empty without it).</summary>
    internal ImmutableArray<string> Sites { get; private set; } = [];

    /// <summary>Gets the site the open site panel shows, or null while the panel is closed.</summary>
    internal string? Site { get; private set; }

    /// <summary>Gets whether the site panel's in-reach site list is open.</summary>
    internal bool SiteList { get; private set; }

    /// <summary>Gets whether the open site panel waits for the current epoch's camp scope (UIC-04).</summary>
    internal bool SitePending { get; private set; }

    /// <summary>Gets the one guest request still waiting for its action result (UIC-05; one per window).</summary>
    internal Submission? InFlight { get; private set; }

    internal static string TabCopy(Tab tab)
    {
        return tab switch
        {
            Tab.Stash => "camp.tab.stash",
            Tab.People => "camp.tab.people",
            Tab.Food => "camp.tab.food",
            Tab.Main => "camp.tab.main",
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(tab)),
        };
    }

    /// <summary>
    /// Reads the main-building signal from the camp scope of the given living control epoch. A missing scope, a scope
    /// of another epoch or an AtMainBuilding value that is not a JSON boolean gives no signal (fail closed: T-07-65).
    /// </summary>
    internal static Signal? Read(FoundationRunReadback? readback, long epoch)
    {
        if (epoch <= 0 || readback is null || !readback.Views.TryGetValue(key: CampScope,
                value: out FoundationRunView? view) || view.Epoch != epoch
                || view.Header.ValueKind is not JsonValueKind.Object
                || !view.Header.TryGetProperty(propertyName: "AtMainBuilding", value: out JsonElement at)
                || at.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return null;
        }

        return new Signal(epoch: epoch, atMainBuilding: at.ValueKind is JsonValueKind.True);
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

    /// <summary>Gets the camp Stash tab's bag window and item menu frame, from the header row to y 640.</summary>
    internal static Rect StashLimit(Rect bounds)
    {
        return new Rect(x: bounds.X, y: bounds.Y + HeaderRow, width: bounds.Width, height: bounds.Height - HeaderRow);
    }

    /// <summary>Gets the window-local content frame of the People, Food sales and Main building tabs.</summary>
    internal static Rect ContentFrame(Rect bounds)
    {
        return new Rect(x: 0, y: HeaderRow, width: bounds.Width, height: bounds.Height - HeaderRow);
    }

    /// <summary>
    /// Places Close camp right-aligned with an 8 px margin and the four measured tabs right-aligned 8 px before it,
    /// with 8 px gaps (UA-2). The widths are the measured real sizes; nothing is hard-coded.
    /// </summary>
    internal static Header Layout(float frameWidth, float closeWidth, ImmutableArray<float> tabWidths)
    {
        if (!Valid(value: frameWidth) || !Valid(value: closeWidth) || tabWidths.IsDefault
                || tabWidths.Length != Tabs.Length || !tabWidths.All(predicate: Valid))
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(tabWidths),
                    message: "CAMP_HEADER_WIDTH: four finite, non-negative widths are required.");
        }

        float closeLeft = frameWidth - Gap - closeWidth;
        float stripLeft = closeLeft - Gap - tabWidths.Sum() - (Tabs.Length - 1) * Gap;
        ImmutableArray<float>.Builder lefts = ImmutableArray.CreateBuilder<float>(initialCapacity: tabWidths.Length);
        float left = stripLeft;
        foreach (float width in tabWidths)
        {
            lefts.Add(item: left);
            left += width + Gap;
        }

        return new Header(closeLeft: closeLeft, stripLeft: stripLeft, tabLefts: lefts.MoveToImmutable());
    }

    /// <summary>Gets the right limit of the Carried storage heading: 16 px before the tab strip.</summary>
    internal static float CarriedLimit(float stripLeft)
    {
        return stripLeft - Clearance;
    }

    /// <summary>Fits a measured heading into the available width, cutting it (never below 0) when it crosses.</summary>
    internal static (float Width, bool Cut) Fit(float measured, float available)
    {
        if (!Valid(value: measured) || !float.IsFinite(f: available))
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(measured),
                    message: "CAMP_HEADER_WIDTH: a finite, non-negative measured width is required.");
        }

        return measured <= available ? (measured, false) : (Math.Max(val1: available, val2: 0), true);
    }

    /// <summary>Gets the first applicable Escape step in the E168 order (D-03).</summary>
    internal static EscapeStep Step(bool drag, bool menu, bool list, int bags, bool editing)
    {
        return drag ? EscapeStep.CancelDrag : menu ? EscapeStep.DismissMenu : list ? EscapeStep.LeaveList
                : bags > 0 ? EscapeStep.CloseBag : editing ? EscapeStep.LeaveField : EscapeStep.CloseWindow;
    }

    /// <summary>
    /// Stores the current epoch's signal and returns how an open window must close (D-05). Only the camp signal, the
    /// epoch and the connection are inputs, so a status or health change alone never closes the window.
    /// </summary>
    internal Closing Observe(Signal? signal, long epoch, bool connected)
    {
        Connected = connected;
        Current = connected && signal is not null && signal.Epoch == epoch ? signal : null;
        if (!Open)
        {
            Pending = false;
            return Closing.None;
        }

        if (!connected || epoch <= 0 || epoch != _epoch)
        {
            return Closing.Silent;
        }

        Pending = Current is null;
        return Current is { AtMainBuilding: false } ? Closing.AccessLost : Closing.None;
    }

    /// <summary>
    /// Routes E, I and Escape. Closed, E opens the window only at the main building with the own workspace closed
    /// (D-01, UA-3): the camp scope's signal decides, and before this epoch's first scope arrives the survivor's own
    /// public People row decides (<paramref name="worldAtMainBuilding"/>), so the window opens in its opening state
    /// rather than the Phase 6 nearby workspace (D-30). That path needs a live session: while disconnected the cached
    /// row never opens the window. Every other command keeps its delivered Phase 6 route. Open, E is consumed and I
    /// closes (D-03).
    /// </summary>
    internal Route Decide(FoundationInput.WorkspaceCommand command, bool workspaceOpen,
            bool worldAtMainBuilding = false)
    {
        if (!Open)
        {
            bool atMain = Current is { AtMainBuilding: true } || Current is null && Connected && worldAtMainBuilding;
            return command is FoundationInput.WorkspaceCommand.Interact && !workspaceOpen && atMain ? Route.Open
                    : Route.Delegate;
        }

        return command switch
        {
            FoundationInput.WorkspaceCommand.Interact => Route.Consume,
            FoundationInput.WorkspaceCommand.Inventory => Route.Close,
            FoundationInput.WorkspaceCommand.Escape => Active is Tab.Stash ? Route.EscapeStash : Route.EscapeTab,
            _ => Route.Delegate,
        };
    }

    /// <summary>
    /// Routes E, I and Escape for the site panel before <see cref="Decide"/> (UA-3). Open, the panel answers every
    /// command: E is consumed, I closes and Escape steps. Closed, E opens it only away from the main building, with
    /// the camp window and the own workspace closed and at least one site in reach; every other case gives None, so
    /// the window's route (main building, then the Phase 6 nearby workspace) keeps the rest.
    /// </summary>
    internal SiteRoute DecideSite(FoundationInput.WorkspaceCommand command, bool workspaceOpen)
    {
        if (Site is not null)
        {
            return command switch
            {
                FoundationInput.WorkspaceCommand.Inventory => SiteRoute.Close,
                FoundationInput.WorkspaceCommand.Escape => SiteRoute.Escape,
                _ => SiteRoute.Consume,
            };
        }

        return command is FoundationInput.WorkspaceCommand.Interact && !Open && !workspaceOpen
                && Current is { AtMainBuilding: false } && !Sites.IsEmpty ? SiteRoute.Open : SiteRoute.None;
    }

    /// <summary>
    /// Stores the in-reach list and returns how an open site panel must close (AC-41): another epoch, epoch 0 or a
    /// lost connection closes silently; an absent scope keeps it pending; a cleared clearing closes silently; the
    /// site leaving the list closes with access lost. Only the list, the epoch and the connection are inputs, so
    /// nonlethal damage never closes the panel.
    /// </summary>
    internal Closing ObserveSites(ImmutableArray<string>? sites, bool cleared, long epoch, bool connected)
    {
        Sites = connected && sites is { } list ? list : [];
        if (Site is null)
        {
            SitePending = false;
            return Closing.None;
        }

        if (!connected || epoch <= 0 || epoch != _siteEpoch)
        {
            return Closing.Silent;
        }

        SitePending = sites is null;
        if (SitePending)
        {
            return Closing.None;
        }

        return cleared ? Closing.Silent : Sites.Contains(item: Site, equalityComparer: StringComparer.Ordinal)
                ? Closing.None : Closing.AccessLost;
    }

    /// <summary>Opens the site panel on the nearest site in reach; false without one or with the window open.</summary>
    internal bool ShowSite(long epoch)
    {
        if (Sites.IsEmpty || Open || epoch <= 0)
        {
            return false;
        }

        Site = Sites[0];
        SiteList = false;
        SitePending = false;
        _siteEpoch = epoch;
        return true;
    }

    /// <summary>Switches the open site panel to a site in reach and closes the list (UIC-19).</summary>
    internal void ChooseSite(string id)
    {
        if (Site is null || !Sites.Contains(item: id, equalityComparer: StringComparer.Ordinal))
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(id), message: "CAMP_SITE_CHOICE: " + id);
        }

        Site = id;
        SiteList = false;
    }

    internal void ToggleSiteList()
    {
        SiteList = Site is not null && !SiteList;
    }

    /// <summary>Closes the site panel and clears its request tracker, as the window close does.</summary>
    internal void CloseSite()
    {
        Site = null;
        SiteList = false;
        SitePending = false;
        _siteEpoch = 0;
        InFlight = null;
        _results.Clear();
    }

    /// <summary>Gets the site panel's Escape step: leave the site list first, then close the panel (E168).</summary>
    internal EscapeStep SiteStep()
    {
        return Step(drag: false, menu: false, list: SiteList, bags: 0, editing: false);
    }

    /// <summary>Opens the window for the epoch on Stash, every time (D-01).</summary>
    internal void Show(long epoch)
    {
        Open = true;
        Active = Tab.Stash;
        _epoch = epoch;
        Pending = Current is null || Current.Epoch != epoch;
    }

    /// <summary>Selects a tab and reports leaving or entering Stash; the active tab changes nothing (D-04).</summary>
    internal (bool LeaveStash, bool EnterStash) Select(Tab tab)
    {
        if (!Open || tab == Active)
        {
            return (false, false);
        }

        bool leave = Active is Tab.Stash;
        Active = tab;
        return (leave, tab is Tab.Stash);
    }

    internal void Close()
    {
        Open = false;
        Active = Tab.Stash;
        Pending = false;
        _epoch = 0;
        InFlight = null;
        _results.Clear();
    }

    internal void Reset()
    {
        Close();
        CloseSite();
        Sites = [];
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
    /// <see cref="Tab.Main"/> and every other tab is refused.
    /// </summary>
    internal bool Accepts(Tab tab)
    {
        if (Site is not null)
        {
            return tab is Tab.Main && !SitePending && InFlight is null;
        }

        return Open && !Pending && tab == Active && InFlight is null;
    }

    /// <summary>
    /// Tracks one submitted request. Without a receipt nothing was sent. A guest receipt (Pending) waits in flight
    /// for its action result; any other status is the host's own result, stored and returned at once.
    /// </summary>
    internal Outcome? Track(Tab tab, Terms terms, (long sequence, string status)? receipt, long watermark, long now)
    {
        if (receipt is not { } sent)
        {
            return null;
        }

        var submission = new Submission(sequence: sent.sequence, tab: tab, terms: terms, watermark: watermark);
        if (StringComparer.Ordinal.Equals(x: sent.status, y: PendingStatus))
        {
            InFlight = submission;
            return null;
        }

        return Store(outcome: new Outcome(submission: submission, status: sent.status, at: now));
    }

    /// <summary>
    /// Resolves the request in flight from the readback feedback: its own sequence gives its outcome; a newer sequence
    /// means the result was superseded, so the request clears without a feedback line; anything else changes nothing.
    /// </summary>
    internal Outcome? Resolve((long sequence, string status, bool replayed)? feedback, long now)
    {
        if (InFlight is not { } submission || feedback is not { } result || result.sequence < submission.Sequence)
        {
            return null;
        }

        InFlight = null;
        return result.sequence == submission.Sequence
                ? Store(outcome: new Outcome(submission: submission, status: result.status, at: now)) : null;
    }

    /// <summary>
    /// Gets the tab's last result: a success until its time plus <see cref="NoticeMilliseconds"/>, a rejection until
    /// <see cref="Dismiss"/> or the window closes.
    /// </summary>
    internal Outcome? Result(Tab tab, long now)
    {
        return _results.TryGetValue(key: tab, value: out Outcome? outcome)
                && (!outcome.Accepted || now < outcome.At + NoticeMilliseconds) ? outcome : null;
    }

    /// <summary>Clears the tab's result: every interaction in that tab calls it first.</summary>
    internal void Dismiss(Tab tab)
    {
        _ = _results.Remove(key: tab);
    }

    internal Observation Snapshot(string? selected = null, string? food = null, int? quantity = null,
            string? feedback = null)
    {
        return new Observation(open: Open, tab: Active.ToString(), pending: Pending,
                atMainBuilding: Current?.AtMainBuilding, requestedEpoch: _requestedEpoch,
                inFlight: InFlight?.Terms.Kind, selected: selected, food: food, quantity: quantity,
                feedback: feedback, site: Site, siteList: Site is null ? null : SiteList,
                reach: Sites.IsEmpty ? null : Sites);
    }

    private const string PendingStatus = "Pending";
    private readonly Dictionary<Tab, Outcome> _results = [];
    private long _epoch;
    private long _requestedEpoch;
    private long _requestedAt;
    private long _siteEpoch;

    private static bool Valid(float value)
    {
        return float.IsFinite(f: value) && value >= 0;
    }

    private Outcome Store(Outcome outcome)
    {
        _results[outcome.Submission.Tab] = outcome;
        return outcome;
    }

    internal enum Tab
    {
        Stash,
        People,
        Food,
        Main,
    }

    internal enum Route
    {
        Delegate,
        Open,
        Consume,
        Close,
        EscapeStash,
        EscapeTab,
    }

    internal enum EscapeStep
    {
        CancelDrag,
        DismissMenu,
        LeaveList,
        CloseBag,
        LeaveField,
        CloseWindow,
    }

    internal enum SiteRoute
    {
        None,
        Open,
        Consume,
        Close,
        Escape,
    }

    internal enum Closing
    {
        None,
        Silent,
        AccessLost,
    }

    /// <summary>Holds the main-building signal of one control epoch.</summary>
    internal sealed record Signal
    {
        internal Signal(long epoch, bool atMainBuilding)
        {
            Epoch = epoch;
            AtMainBuilding = atMainBuilding;
        }

        internal long Epoch { get; init; }
        internal bool AtMainBuilding { get; init; }
    }

    /// <summary>Holds the measured header positions in window-local pixels.</summary>
    internal sealed record Header
    {
        internal Header(float closeLeft, float stripLeft, ImmutableArray<float> tabLefts)
        {
            CloseLeft = closeLeft;
            StripLeft = stripLeft;
            TabLefts = tabLefts;
        }

        internal float CloseLeft { get; init; }
        internal float StripLeft { get; init; }
        internal ImmutableArray<float> TabLefts { get; init; }
    }

    /// <summary>
    /// Holds the AI-readable camp window state that frames.ndjson records whole as campWindow: the in-flight request
    /// kind, the selected survivor and food IDs, the quantity, a feedback copy ID, and the open site, its list flag
    /// and the public site IDs in reach (written only when set). It never holds stash money, stock or carried money
    /// (T-07-88, T-07-120).
    /// </summary>
    internal sealed record Observation
    {
        internal Observation(bool open, string tab, bool pending, bool? atMainBuilding, long requestedEpoch,
                string? inFlight = null, string? selected = null, string? food = null, int? quantity = null,
                string? feedback = null, string? site = null, bool? siteList = null,
                ImmutableArray<string>? reach = null)
        {
            Open = open;
            Tab = tab;
            Pending = pending;
            AtMainBuilding = atMainBuilding;
            RequestedEpoch = requestedEpoch;
            InFlight = inFlight;
            Selected = selected;
            Food = food;
            Quantity = quantity;
            Feedback = feedback;
            Site = site;
            SiteList = siteList;
            Reach = reach;
        }

        [JsonInclude]
        internal bool Open { get; init; }
        [JsonInclude]
        internal string Tab { get; init; }
        [JsonInclude]
        internal bool Pending { get; init; }
        [JsonInclude]
        internal bool? AtMainBuilding { get; init; }
        [JsonInclude]
        internal long RequestedEpoch { get; init; }
        [JsonInclude]
        internal string? InFlight { get; init; }
        [JsonInclude]
        internal string? Selected { get; init; }
        [JsonInclude]
        internal string? Food { get; init; }
        [JsonInclude]
        internal int? Quantity { get; init; }
        [JsonInclude]
        internal string? Feedback { get; init; }
        [JsonInclude]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        internal string? Site { get; init; }
        [JsonInclude]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        internal bool? SiteList { get; init; }
        [JsonInclude]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        internal ImmutableArray<string>? Reach { get; init; }
    }

    /// <summary>Holds the exact visible terms of one camp purchase or sale (D-11, D-14: never revised).</summary>
    internal sealed record Terms
    {
        internal Terms(string kind, JsonElement request, string subject, long quantity, long price)
        {
            Kind = kind;
            Request = request;
            Subject = subject;
            Quantity = quantity;
            Price = price;
        }

        internal string Kind { get; init; }
        internal JsonElement Request { get; init; }
        internal string Subject { get; init; }
        internal long Quantity { get; init; }
        internal long Price { get; init; }
    }

    /// <summary>Holds one sent request: its sequence, tab, terms and the camp event watermark at submit time.</summary>
    internal sealed record Submission
    {
        internal Submission(long sequence, Tab tab, Terms terms, long watermark)
        {
            Sequence = sequence;
            Tab = tab;
            Terms = terms;
            Watermark = watermark;
        }

        internal long Sequence { get; init; }
        internal Tab Tab { get; init; }
        internal Terms Terms { get; init; }
        internal long Watermark { get; init; }
    }

    /// <summary>Holds the host status of one submission and the time it was resolved.</summary>
    internal sealed record Outcome
    {
        internal Outcome(Submission submission, string status, long at)
        {
            Submission = submission;
            Status = status;
            At = at;
        }

        internal Submission Submission { get; init; }
        internal string Status { get; init; }
        internal long At { get; init; }
        internal bool Accepted => StringComparer.Ordinal.Equals(x: Status, y: "Accepted");
    }
}
