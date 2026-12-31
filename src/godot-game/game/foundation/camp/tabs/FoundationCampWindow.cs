using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Godot;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Presents the camp window in the single <see cref="IInputWorkspace"/> slot and wraps the delivered
/// inventory workspace (B-13). It is the single requester of the private camp scope. The engine-free
/// <see cref="FoundationCampInteraction"/> decides every route, tab, closing and Escape step; this class only draws
/// the frame, the header row and the tab content, and the Stash tab is the delivered workspace in camp mode.
/// </summary>
internal sealed class FoundationCampWindow : IInputWorkspace, IDisposable
{
    public bool CapturesWorld => _model.Open || _model.Site is not null || _inventory.CapturesWorld;

    public TargetRow? Aim
    {
        get => _model.Aim;
        set => _model.Aim = _inventory.Aim = value;
    }

    /// <summary>
    /// Routes Interact, Inventory and Escape through the model: the site panel's route first (UA-3: the main building,
    /// then a site, then the Phase 6 nearby workspace), then the window's; closed, the delivered workspace keeps its
    /// routes.
    /// </summary>
    public bool Handle(InputWorkspaceCommand command)
    {
        _gateway.RequireThread();
        switch (_model.DecideSite(command: command, workspaceOpen: !_model.Open && _inventory.CapturesWorld))
        {
            case CampWindowSiteRoute.Open:
                return _siteFlow.OpenSite();
            case CampWindowSiteRoute.Consume:
                return true;
            case CampWindowSiteRoute.Close:
                Sounds.Add(key: "ui-cancel");
                _siteFlow.CloseSite(notice: null);
                return true;
            case CampWindowSiteRoute.Escape:
                _siteFlow.StepSite();
                return true;
        }

        switch (_model.Decide(command: command, workspaceOpen: !_model.Open && _inventory.CapturesWorld,
                worldAtMainBuilding: Model.WorldAtMainBuilding(readback: _readback,
                        survivor: _coordinator()?.LocalRunControl?.survivorId)))
        {
            case CampWindowRoute.Open:
                return Open();
            case CampWindowRoute.Consume:
                return true;
            case CampWindowRoute.Close:
                Sounds.Add(key: "ui-cancel");
                Close(notice: null);
                return true;
            case CampWindowRoute.EscapeStash:
                _ = _inventory.Handle(command: command);
                CloseWhenStashClosed(user: true);
                return true;
            case CampWindowRoute.EscapeTab:
                StepEscape();
                return true;
            default:
                return _inventory.Handle(command: command);
        }
    }

    public void Dispose()
    {
        _gateway.RequireThread();
        Release();
        _siteFlow.Dispose();
        _tabLayer.Dispose();
        _art?.Dispose();
        _art = null;
    }

    internal FoundationCampWindow(Control root, MainThreadGateway gateway, Func<FoundationCoordinator?> coordinator,
            FoundationInventoryWorkspace inventory, FoundationCampCopy copy, ControlNames names)
    {
        _root = root;
        _gateway = gateway;
        _coordinator = coordinator;
        _inventory = inventory;
        _copy = copy;
        _layout = new FoundationCampLayout(gateway: gateway, sounds: Sounds);
        _hudNotice = new CampNotice(owner: this, gateway: gateway, layout: _layout, root: root,
                names: names);
        _siteFlow = new CampSiteFlow(owner: this, root: root, gateway: gateway, coordinator: coordinator,
                layout: _layout, copy: copy, model: _model, notice: _hudNotice, hold: inventory.PaneHold);
        _tabLayer = new CampTabLayer(owner: this, root: root, gateway: gateway, coordinator: coordinator,
                layout: _layout, copy: copy, model: _model, hold: inventory.PaneHold, names: names);
    }

    /// <summary>
    /// Gets the window's interface sound requests (AU-25, AU-26): every ButtonAt press, the mouse entry of every camp
    /// button (ButtonAt and the hand-built Food, People, tab and site order buttons), tab and row selection, sent
    /// terms, user closes and rejected outcomes.
    /// </summary>
    internal CampAudioRequests Sounds { get; } = new();

    /// <summary>Gets the HUD Open inventory reason while the window or site panel captures input (UIC-12).</summary>
    internal string? CaptureReason => _model.CaptureId is { } id ? _copy.Text(id: id) : null;

    /// <summary>Gets the world hint reach line while every panel is closed (UA-6).</summary>
    internal string? ReachHint => _siteFlow.ReachHint();

    /// <summary>
    /// Gets the campWindow observation: the open site panel's feedback ID, otherwise the active tab's selection,
    /// quantity and feedback ID. The site, its list flag and the sites in reach are always recorded when set.
    /// </summary>
    internal CampWindowObservation Observation => _model.Site is not null
            ? _model.Snapshot(feedback: _siteFlow.SiteView?.FeedbackId) : _model.Active switch
            {
                CampWindowTab.Food => _model.Snapshot(food: _tabLayer.FoodTab.FoodQuote.Food,
                        quantity: _tabLayer.FoodTab.FoodQuote.Quantity,
                        feedback: _tabLayer.FoodTab.FoodView?.FeedbackId),
                CampWindowTab.People => _model.Snapshot(selected: _tabLayer.PeopleTab.Selected,
                        feedback: _tabLayer.PeopleTab.PeopleView?.FeedbackId),
                CampWindowTab.Main => _model.Snapshot(feedback: _tabLayer.MainTab.MainView?.FeedbackId),
                _ => _model.Snapshot(),
            };

    /// <summary>Gets the readback of the last observation, which the tab presenters read.</summary>
    internal FoundationRunReadback? Readback => _readback;

    /// <summary>Gets the epoch of the last observation, which the tab presenters read.</summary>
    internal long Epoch => _epoch;

    /// <summary>Gets the time of the last observation, which the tab presenters read.</summary>
    internal long Now => _now;

    /// <summary>Gets the inventory art once the tab layer or site panel loaded it, which the tabs read.</summary>
    internal FoundationInventoryArt? Art => _art;

    /// <summary>
    /// Gets the inventory art, loading it first when neither the tab layer nor the site panel has done so (the
    /// window disposes it).
    /// </summary>
    internal FoundationInventoryArt LoadedArt => _art ??= new FoundationInventoryArt(gateway: _gateway);

    /// <summary>
    /// Takes every raw event before world input. On Stash the delivered workspace steps it, and the window closes when
    /// the workspace has closed itself; on the other tabs a fresh Escape steps the panel (E168).
    /// </summary>
    internal bool Input(InputEvent input)
    {
        _gateway.RequireThread();
        if (_model.Site is not null)
        {
            _inventory.PaneHold.Notice(input: input);
            bool escape = input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape };
            if (escape)
            {
                _siteFlow.StepSite();
            }

            return escape;
        }

        if (!_model.Open || _model.Active is CampWindowTab.Stash)
        {
            bool handled = _inventory.Input(input: input);
            CloseWhenStashClosed(user: true);
            return handled;
        }

        _inventory.PaneHold.Notice(input: input);
        if (input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            StepEscape();
            return true;
        }

        return false;
    }

    /// <summary>
    /// Reads the current epoch's main-building signal, keeps the one camp scope request alive and applies the D-05
    /// closing rules: death, a new control, a disconnect or spectating close silently, and access loss closes with
    /// its notice. Nonlethal damage changes nothing here.
    /// </summary>
    internal void Observe(FoundationRunReadback? readback, long epoch, bool connected, long now)
    {
        _gateway.RequireThread();
        _now = now;
        _readback = readback;
        _epoch = epoch;
        CampWindowClosing closing = _model.Observe(signal: Model.Read(readback: readback, epoch: epoch,
                survivor: _coordinator()?.LocalRunControl?.survivorId), epoch: epoch, connected: connected);
        if (connected && _model.NeedsRequest(epoch: epoch, now: now)
                && _coordinator()?.RequestRunCamp(open: true) == true)
        {
            _model.Requested(epoch: epoch, now: now);
        }

        if (closing is CampWindowClosing.Silent)
        {
            Close(notice: null);
        }
        else if (closing is CampWindowClosing.AccessLost)
        {
            Close(notice: _copy.Text(id: Model.AccessCopy));
        }
        else
        {
            CloseWhenStashClosed();
            if (_tabLayer.Resized)
            {
                _tabLayer.RemoveLayer();
            }

            if (_model.Open && _model.Active is not CampWindowTab.Stash && _tabLayer.NeedsDraw())
            {
                _tabLayer.Project();
            }

            if (_model.Open)
            {
                _tabLayer.Refresh();
            }
        }

        _siteFlow.ObserveSite(epoch: epoch, connected: connected);
        _hudNotice.UpdateNotice(now: now);
    }

    internal void Release()
    {
        _gateway.RequireThread();
        if (_model.Site is not null)
        {
            _siteFlow.CloseSite(notice: null);
        }

        _model.Reset();
        _tabLayer.FoodTab.FoodQuote.Reset();
        _tabLayer.PeopleTab.Reset();
        _tabLayer.MainTab.Reset();
        _tabLayer.RemoveLayer();
        _hudNotice.RemoveNotice();
    }

    /// <summary>
    /// The single way out of the camp window (C-02; D-12: priced buttons submit directly, with no confirmation). It
    /// submits only the visible terms of an accepting tab, tracks the receipt and refreshes the surface of the tab:
    /// the site panel while it is open, otherwise the active tab.
    /// </summary>
    internal void Submit(CampWindowTab tab, CampWindowTerms? terms)
    {
        if (terms is null || !_model.Accepts(tab: tab))
        {
            return;
        }

        Sounds.Add(key: "ui-confirm");
        (long sequence, string status)? receipt = _coordinator()?.SubmitRunAction(kind: terms.Kind,
                request: terms.Request);
        Settle(outcome: _model.Requests.Track(tab: tab, terms: terms, receipt: receipt,
                watermark: CampRosterReader.LastEvent(world: _readback?.World), now: _now));
        if (_model.Site is not null)
        {
            _siteFlow.UpdateSite();
        }
        else
        {
            _tabLayer.UpdateTab();
        }
    }

    /// <summary>Queues the AU-25 rejected sound once per Submission sequence; accepted outcomes add nothing.</summary>
    internal void Reject(CampWindowOutcome? outcome)
    {
        if (outcome is { Accepted: false } rejected && rejected.Submission.Sequence != _sounded)
        {
            _sounded = rejected.Submission.Sequence;
            Sounds.Add(key: "rejected");
        }
    }

    /// <summary>
    /// Gets the newest priced camp command result of the coordinator (07-29 1C2-IN-01): a newer non-camp result in
    /// the same frame, such as the Stash tab's select, never supersedes the camp request in flight.
    /// </summary>
    internal (long sequence, string status, bool replayed)? CampFeedback()
    {
        return _coordinator()?.CampActionFeedback is { } result ? (result.sequence, result.status, result.replayed)
                : null;
    }

    /// <summary>Closes the whole window (Stash workspace, tab layer and model), then shows any notice.</summary>
    internal void Close(string? notice)
    {
        if (_model.Site is not null)
        {
            _siteFlow.CloseSite(notice: null);
        }

        _inventory.CloseCamp();
        _tabLayer.RemoveLayer();
        _model.Close();
        _tabLayer.FoodTab.FoodQuote.Reset();
        _tabLayer.PeopleTab.Reset();
        _tabLayer.MainTab.Reset();
        if (notice is not null)
        {
            _hudNotice.ShowNotice(text: notice);
        }
    }

    /// <summary>
    /// Builds the header in the top row (UA-2): the four toggle tabs in one ButtonGroup with the TabButton variation,
    /// then Close camp, so the default focus order is tabs, Close camp, content. Every width is measured at run time:
    /// the tabs start at the left end of the row and Close camp ends at its right end. The tab texts are capital, like
    /// the tape headings. The accessible name has the normal wording, and so has the tooltip of a tab that is cut
    /// before the meters of the HUD. Returns the active tab.
    /// </summary>
    internal Button DrawHeader(Control parent, InventoryScreenFrames frames)
    {
        _gateway.RequireThread();
        Rect row = frames.TopRow;
        var group = new ButtonGroup();
        var tabs = new List<Button>();
        Button? active = null;
        foreach (CampWindowTab tab in CampWindowChrome.Tabs)
        {
            string text = _copy.Text(id: CampWindowChrome.TabCopy(tab: tab));
            var button = new Button
            {
                Name = "CampTab_" + tab.ToString(),
                Text = text.ToUpperInvariant(),
                AccessibilityName = text,
                ToggleMode = true,
                ButtonGroup = group,
                ThemeTypeVariation = "TabButton",
                ButtonPressed = tab == _model.Active,
            };
            parent.AddChild(node: button);
            button.Pressed += () => SelectTab(tab: tab);
            _layout.Hovered(button: button);
            tabs.Add(item: button);
            active = tab == _model.Active ? button : active;
        }

        string close = _copy.Text(id: Model.CloseCopy);
        Button closeCamp = _layout.ButtonAt(parent: parent, name: "CloseCamp", text: close,
                at: row with { Width = 0 }, action: CloseFromHeader);
        RowLimit.Apply(control: closeCamp, width: frames.CloseRoom, gateway: _gateway);
        ImmutableArray<float>.Builder widths = ImmutableArray.CreateBuilder<float>(initialCapacity: tabs.Count);
        foreach (Button tab in tabs)
        {
            widths.Add(item: _layout.Width(control: tab));
        }

        CampWindowHeader header = CampWindowChrome.Layout(left: row.X, tabRight: frames.Health.X - CampWindowChrome.Gap,
                right: row.X + row.Width, closeWidth: _layout.Width(control: closeCamp),
                tabWidths: widths.MoveToImmutable());
        for (int index = 0; index < tabs.Count; index++)
        {
            if (tabs[index] is var tab && header.TabWidths[index] < _layout.Width(control: tab))
            {
                tab.TooltipText = tab.AccessibilityName;
                tab.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                tab.Size = tab.Size with { X = header.TabWidths[index] };
            }

            _layout.Flow(left: header.TabLefts[index], top: row.Y, height: row.Height, controls: [tab]);
        }

        _layout.Flow(left: header.CloseLeft, top: row.Y, height: row.Height, controls: [closeCamp]);
        _tabLayer.ActiveTabButton = active ?? throw new InvalidOperationException(message: "CAMP_ACTIVE_TAB");
        return _tabLayer.ActiveTabButton;
    }

    /// <summary>An accepted sale resets the quantity, so the stock drop it causes is not shown as a clamp.</summary>
    internal void Settle(CampWindowOutcome? outcome)
    {
        Reject(outcome: outcome);
        if (outcome is { Accepted: true, Submission.Terms.Kind: FoundationCampQuote.SellKind })
        {
            _tabLayer.FoodTab.FoodQuote.Sold();
        }
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly FoundationInventoryWorkspace _inventory;
    private readonly FoundationCampCopy _copy;
    private readonly FoundationCampLayout _layout;
    private readonly Model _model = new();
    private readonly CampSiteFlow _siteFlow;
    private readonly CampNotice _hudNotice;
    private readonly CampTabLayer _tabLayer;
    private FoundationRunReadback? _readback;
    private long _epoch;
    private FoundationInventoryArt? _art;
    private long _now;
    private long? _sounded;

    private bool Open()
    {
        _model.Show(epoch: _epoch);
        if (_inventory.OpenCamp(header: DrawHeader))
        {
            return true;
        }

        _model.Close();
        return false;
    }

    private void CloseWhenStashClosed(bool user = false)
    {
        if (_model.Open && _model.Active is CampWindowTab.Stash && !_inventory.CapturesWorld)
        {
            if (user)
            {
                Sounds.Add(key: "ui-cancel");
            }

            Close(notice: null);
        }
    }

    /// <summary>
    /// Selects a tab (D-04). Leaving Stash closes the workspace with its stash selection, drags and bag windows while
    /// keeping bag positions; entering Stash reopens it with the stash preselected and bags closed.
    /// </summary>
    private void SelectTab(CampWindowTab tab)
    {
        Sounds.Add(key: "ui-confirm");
        CampWindowTab before = _model.Active;
        (bool leave, bool enter) = _model.Select(tab: tab);
        if (before is CampWindowTab.Main && _model.Active != before)
        {
            _tabLayer.MainTab.Reset();
        }

        if (leave)
        {
            _inventory.CloseCamp();
        }

        if (enter)
        {
            _tabLayer.RemoveLayer();
            if (!_inventory.OpenCamp(header: DrawHeader))
            {
                Close(notice: null);
            }
        }
        else if (_model.Open && _model.Active != before)
        {
            _tabLayer.Project();
        }
    }

    /// <summary>Steps Escape on a non-Stash tab: leave an editing field first, then close the window (E168).</summary>
    private void StepEscape()
    {
        _gateway.RequireThread();
        CampWindowEscapeStep step = Model.Step(drag: false, menu: false, list: false, bags: 0, editing: Editing());
        if (step is CampWindowEscapeStep.LeaveField)
        {
            Control? focused = _root.GetViewport().GuiGetFocusOwner();
            _tabLayer.FoodTab.LeaveQuantity(focused: focused);
            focused?.ReleaseFocus();
            _tabLayer.ActiveTabButton?.GrabFocus();
            return;
        }

        Sounds.Add(key: "ui-cancel");
        Close(notice: null);
    }

    private bool Editing()
    {
        _gateway.RequireThread();
        return _root.GetViewport().GuiGetFocusOwner() is LineEdit edit && edit.IsEditing();
    }

    private void CloseFromHeader()
    {
        Sounds.Add(key: "ui-cancel");
        Close(notice: null);
    }
}
