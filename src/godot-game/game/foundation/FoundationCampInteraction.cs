using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Rect = KingdomZombies.Foundation.FoundationInventoryInteraction.Rect;

namespace KingdomZombies.Foundation;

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

    /// <summary>Gets the HUD Open inventory reason row while the window captures input (UIC-12).</summary>
    internal string? CaptureId => Open ? CaptureCopy : null;

    /// <summary>Gets the world hint reach row while the window is closed at the main building (UA-6).</summary>
    internal string? ReachId => !Open && Current is { AtMainBuilding: true } ? HintCopy : null;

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
        var lefts = ImmutableArray.CreateBuilder<float>(initialCapacity: tabWidths.Length);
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
    /// (D-01, UA-3); every other command keeps its delivered Phase 6 route. Open, E is consumed and I closes (D-03).
    /// </summary>
    internal Route Decide(FoundationInput.WorkspaceCommand command, bool workspaceOpen)
    {
        if (!Open)
        {
            return command is FoundationInput.WorkspaceCommand.Interact && !workspaceOpen
                    && Current is { AtMainBuilding: true } ? Route.Open : Route.Delegate;
        }

        return command switch
        {
            FoundationInput.WorkspaceCommand.Interact => Route.Consume,
            FoundationInput.WorkspaceCommand.Inventory => Route.Close,
            FoundationInput.WorkspaceCommand.Escape => Active is Tab.Stash ? Route.EscapeStash : Route.EscapeTab,
            _ => Route.Delegate,
        };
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
    /// (E168; UIC-05: one press submits one request).
    /// </summary>
    internal bool Accepts(Tab tab)
    {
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
                feedback: feedback);
    }

    private const string PendingStatus = "Pending";
    private readonly Dictionary<Tab, Outcome> _results = [];
    private long _epoch;
    private long _requestedEpoch;
    private long _requestedAt;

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
    /// kind, the selected survivor and food IDs, the quantity and a feedback copy ID. It never holds stash money,
    /// stock or carried money (T-07-88).
    /// </summary>
    internal sealed record Observation
    {
        internal Observation(bool open, string tab, bool pending, bool? atMainBuilding, long requestedEpoch,
                string? inFlight = null, string? selected = null, string? food = null, int? quantity = null,
                string? feedback = null)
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
