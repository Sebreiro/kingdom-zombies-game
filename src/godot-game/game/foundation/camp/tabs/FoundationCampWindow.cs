using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Rect = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction.Rect;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Presents the camp window in the single <see cref="FoundationInput.IWorkspace"/> slot and wraps the delivered
/// inventory workspace (B-13). It is the single requester of the private camp scope. The engine-free
/// <see cref="FoundationCampInteraction"/> decides every route, tab, closing and Escape step; this class only draws
/// the frame, the header row and the tab content, and the Stash tab is the delivered workspace in camp mode.
/// </summary>
internal sealed class FoundationCampWindow : FoundationInput.IWorkspace, IDisposable
{
    public bool CapturesWorld => _model.Open || _model.Site is not null || _inventory.CapturesWorld;

    /// <summary>
    /// Routes E, I and Escape through the model: the site panel's route first (UA-3: the main building, then a site,
    /// then the Phase 6 nearby workspace), then the window's; closed, the delivered workspace keeps its routes.
    /// </summary>
    public bool Handle(FoundationInput.WorkspaceCommand command)
    {
        _gateway.RequireThread();
        switch (_model.DecideSite(command: command, workspaceOpen: !_model.Open && _inventory.CapturesWorld))
        {
            case Model.SiteRoute.Open:
                return OpenSite();
            case Model.SiteRoute.Consume:
                return true;
            case Model.SiteRoute.Close:
                Sounds.Add(key: "ui-cancel");
                CloseSite(notice: null);
                return true;
            case Model.SiteRoute.Escape:
                StepSite();
                return true;
        }

        switch (_model.Decide(command: command, workspaceOpen: !_model.Open && _inventory.CapturesWorld,
                worldAtMainBuilding: Model.WorldAtMainBuilding(readback: _readback,
                        survivor: _coordinator()?.LocalRunControl?.survivorId)))
        {
            case Model.Route.Open:
                return Open();
            case Model.Route.Consume:
                return true;
            case Model.Route.Close:
                Sounds.Add(key: "ui-cancel");
                Close(notice: null);
                return true;
            case Model.Route.EscapeStash:
                _ = _inventory.Handle(command: command);
                CloseWhenStashClosed(user: true);
                return true;
            case Model.Route.EscapeTab:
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
        _site.Dispose();
        _art?.Dispose();
        _art = null;
    }

    internal FoundationCampWindow(Control root, MainThreadGateway gateway, Func<FoundationCoordinator?> coordinator,
            FoundationInventoryWorkspace inventory, FoundationCampCopy copy)
    {
        _root = root;
        _gateway = gateway;
        _coordinator = coordinator;
        _inventory = inventory;
        _copy = copy;
        _layout = new FoundationCampLayout(gateway: gateway, sounds: Sounds);
        _site = new FoundationSitePanel(root: root, gateway: gateway, layout: _layout, copy: copy,
                order: PlaceSiteOrder, choose: ChooseSite, toggle: ToggleSiteList, close: CloseFromSite);
        _mainTab = new CampMainTab(owner: this, gateway: gateway, coordinator: coordinator, layout: _layout,
                copy: copy, model: _model);
        _peopleTab = new CampPeopleTab(owner: this, gateway: gateway, coordinator: coordinator, layout: _layout,
                copy: copy, model: _model);
        _foodTab = new CampFoodTab(owner: this, gateway: gateway, layout: _layout, copy: copy, model: _model);
    }

    /// <summary>
    /// Gets the window's interface sound requests (AU-25, AU-26): every ButtonAt press, the mouse entry of every camp
    /// button (ButtonAt and the hand-built Food, People, tab and site order buttons), tab and row selection, sent
    /// terms, user closes and rejected outcomes.
    /// </summary>
    internal FoundationCampAudio.Requests Sounds { get; } = new();

    /// <summary>Gets the HUD Open inventory reason while the window or site panel captures input (UIC-12).</summary>
    internal string? CaptureReason => _model.CaptureId is { } id ? _copy.Text(id: id) : null;

    /// <summary>
    /// Gets the world hint reach line while every panel is closed (UA-6): the main building, otherwise the nearest
    /// site in reach by its label.
    /// </summary>
    internal string? ReachHint => _model.ReachId switch
    {
        null => null,
        Model.SiteHintCopy => SiteHint(),
        { } id => _copy.Text(id: id),
    };

    /// <summary>
    /// Gets the campWindow observation: the open site panel's feedback ID, otherwise the active tab's selection,
    /// quantity and feedback ID. The site, its list flag and the sites in reach are always recorded when set.
    /// </summary>
    internal Model.Observation Observation => _model.Site is not null
            ? _model.Snapshot(feedback: _siteView?.FeedbackId) : _model.Active switch
            {
                Model.Tab.Food => _model.Snapshot(food: _foodTab.FoodQuote.Food,
                        quantity: _foodTab.FoodQuote.Quantity, feedback: _foodTab.FoodView?.FeedbackId),
                Model.Tab.People => _model.Snapshot(selected: _peopleTab.Selected,
                        feedback: _peopleTab.PeopleView?.FeedbackId),
                Model.Tab.Main => _model.Snapshot(feedback: _mainTab.MainView?.FeedbackId),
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
    /// Takes every raw event before world input. On Stash the delivered workspace steps it, and the window closes when
    /// the workspace has closed itself; on the other tabs a fresh Escape steps the panel (E168).
    /// </summary>
    internal bool Input(InputEvent input)
    {
        _gateway.RequireThread();
        if (_model.Site is not null)
        {
            bool escape = input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape };
            if (escape)
            {
                StepSite();
            }

            return escape;
        }

        if (!_model.Open || _model.Active is Model.Tab.Stash)
        {
            bool handled = _inventory.Input(input: input);
            CloseWhenStashClosed(user: true);
            return handled;
        }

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
        bool pending = _model.Pending;
        Model.Closing closing = _model.Observe(signal: Model.Read(readback: readback, epoch: epoch), epoch: epoch,
                connected: connected);
        if (connected && _model.NeedsRequest(epoch: epoch, now: now)
                && _coordinator()?.RequestRunCamp(open: true) == true)
        {
            _model.Requested(epoch: epoch, now: now);
        }

        if (closing is Model.Closing.Silent)
        {
            Close(notice: null);
        }
        else if (closing is Model.Closing.AccessLost)
        {
            Close(notice: _copy.Text(id: Model.AccessCopy));
        }
        else
        {
            CloseWhenStashClosed();
            if (_model.Open && _model.Active is not Model.Tab.Stash && (pending != _model.Pending || _layer is null))
            {
                Project();
            }

            if (_model.Open)
            {
                Refresh();
            }
        }

        ObserveSite(epoch: epoch, connected: connected);
        UpdateNotice(now: now);
    }

    internal void Release()
    {
        _gateway.RequireThread();
        if (_model.Site is not null)
        {
            CloseSite(notice: null);
        }

        _model.Reset();
        _foodTab.FoodQuote.Reset();
        _peopleTab.Reset();
        _mainTab.Reset();
        RemoveLayer();
        RemoveNotice();
    }

    /// <summary>
    /// The single way out of the camp window (C-02; D-12: priced buttons submit directly, with no confirmation). It
    /// submits only the visible terms of an accepting tab, tracks the receipt and refreshes the surface of the tab:
    /// the site panel while it is open, otherwise the active tab.
    /// </summary>
    internal void Submit(Model.Tab tab, Model.Terms? terms)
    {
        if (terms is null || !_model.Accepts(tab: tab))
        {
            return;
        }

        Sounds.Add(key: "ui-confirm");
        (long sequence, string status)? receipt = _coordinator()?.SubmitRunAction(kind: terms.Kind,
                request: terms.Request);
        Settle(outcome: _model.Track(tab: tab, terms: terms, receipt: receipt,
                watermark: FoundationCampRoster.LastEvent(world: _readback?.World), now: _now));
        if (_model.Site is not null)
        {
            UpdateSite();
        }
        else
        {
            UpdateTab();
        }
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly FoundationInventoryWorkspace _inventory;
    private readonly FoundationCampCopy _copy;
    private readonly FoundationCampLayout _layout;
    private readonly Model _model = new();
    private readonly CampFoodTab _foodTab;
    private readonly CampPeopleTab _peopleTab;
    private readonly FoundationSitePanel _site;
    private readonly FoundationCampSites _sites = new();
    private readonly CampMainTab _mainTab;
    private FoundationCampSites.View? _siteView;
    private string? _siteLabel;
    private FoundationRunReadback? _readback;
    private long _epoch;
    private FoundationInventoryArt? _art;
    private Control? _layer;
    private Control? _panels;
    private Button? _activeTab;
    private Label? _notice;
    private long _noticeUntil;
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

    /// <summary>Closes the whole window (Stash workspace, tab layer and model), then shows any notice.</summary>
    private void Close(string? notice)
    {
        if (_model.Site is not null)
        {
            CloseSite(notice: null);
        }

        _inventory.CloseCamp();
        RemoveLayer();
        _model.Close();
        _foodTab.FoodQuote.Reset();
        _peopleTab.Reset();
        _mainTab.Reset();
        if (notice is not null)
        {
            ShowNotice(text: notice);
        }
    }

    private void CloseWhenStashClosed(bool user = false)
    {
        if (_model.Open && _model.Active is Model.Tab.Stash && !_inventory.CapturesWorld)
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
    private void SelectTab(Model.Tab tab)
    {
        Sounds.Add(key: "ui-confirm");
        Model.Tab before = _model.Active;
        (bool leave, bool enter) = _model.Select(tab: tab);
        if (before is Model.Tab.Main && _model.Active != before)
        {
            _mainTab.Reset();
        }

        if (leave)
        {
            _inventory.CloseCamp();
        }

        if (enter)
        {
            RemoveLayer();
            if (!_inventory.OpenCamp(header: DrawHeader))
            {
                Close(notice: null);
            }
        }
        else if (_model.Open && _model.Active != before)
        {
            Project();
        }
    }

    /// <summary>Steps Escape on a non-Stash tab: leave an editing field first, then close the window (E168).</summary>
    private void StepEscape()
    {
        _gateway.RequireThread();
        Model.EscapeStep step = Model.Step(drag: false, menu: false, list: false, bags: 0, editing: Editing());
        if (step is Model.EscapeStep.LeaveField)
        {
            Control? focused = _root.GetViewport().GuiGetFocusOwner();
            _foodTab.LeaveQuantity(focused: focused);
            focused?.ReleaseFocus();
            _activeTab?.GrabFocus();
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

    private void Project()
    {
        try
        {
            EnsureLayer();
            Draw();
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            Close(notice: _copy.Text(id: Model.UnavailableCopy));
        }
    }

    /// <summary>
    /// Builds the transparent full-viewport capture layer for the People, Food sales and Main building tabs, like the
    /// delivered InventoryWorkspace layer. It draws nothing over the HUD action row, which stays visible (D-21).
    /// </summary>
    private void EnsureLayer()
    {
        _gateway.RequireThread();
        if (_layer is not null)
        {
            return;
        }

        _art ??= new FoundationInventoryArt(gateway: _gateway);
        _layer = new Control
        {
            Name = "CampWindow",
            ZIndex = 50,
            MouseFilter = Control.MouseFilterEnum.Stop,
            Theme = _art.Theme,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        _root.AddChild(node: _layer);
        _layer.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        _layer.SetMeta(name: "capturing", value: true);
    }

    /// <summary>
    /// Rebuilds a non-Stash tab: the delivered workspace frame at 0.88 (D-02), then the header row, then the content
    /// frame. Focus returns to the active tab after each rebuild.
    /// </summary>
    private void Draw()
    {
        _gateway.RequireThread();
        if (_layer is null)
        {
            return;
        }

        _layout.Retire(node: _panels);
        Rect bounds = _layout.Bounds(root: _root);
        _panels = _layout.Surface(parent: _layer, name: "CampPanels", frame: bounds, opacity: 0.88f,
                theme: _art?.Theme);
        (float _, Button active) = DrawHeader(parent: _panels);
        Rect frame = Model.ContentFrame(bounds: bounds);
        var content = new Control { Name = "CampContent", MouseFilter = Control.MouseFilterEnum.Pass };
        _panels.AddChild(node: content);
        _layout.Put(control: content, frame: frame);
        DrawContent(content: content);
        active.GrabFocus();
    }

    /// <summary>
    /// Builds the header row (UA-2): the four toggle tabs in one ButtonGroup with the SelectedButton variation, then
    /// Close camp, so the default focus order is tabs, Close camp, content. Every position is measured at run time and
    /// right-aligned: Close camp 8 px from the frame edge and the last tab 8 px before it.
    /// </summary>
    private (float stripLeft, Button active) DrawHeader(Control parent)
    {
        _gateway.RequireThread();
        var group = new ButtonGroup();
        var tabs = new List<Button>();
        Button? active = null;
        foreach (Model.Tab tab in Model.Tabs)
        {
            string text = _copy.Text(id: Model.TabCopy(tab: tab));
            var button = new Button
            {
                Name = "CampTab_" + tab.ToString(),
                Text = text,
                TooltipText = text,
                ToggleMode = true,
                ButtonGroup = group,
                ThemeTypeVariation = "SelectedButton",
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
                at: new Rect(x: 0, y: Model.HeaderTop, width: 0, height: Model.HeaderSlot), action: CloseFromHeader);
        ImmutableArray<float>.Builder widths = ImmutableArray.CreateBuilder<float>(initialCapacity: tabs.Count);
        foreach (Button tab in tabs)
        {
            widths.Add(item: _layout.Width(control: tab));
        }

        Model.Header header = Model.Layout(frameWidth: parent.Size.X, closeWidth: _layout.Width(control: closeCamp),
                tabWidths: widths.MoveToImmutable());
        for (int index = 0; index < tabs.Count; index++)
        {
            _layout.Flow(left: header.TabLefts[index], top: Model.HeaderTop, height: Model.HeaderSlot,
                    controls: [tabs[index]]);
        }

        _layout.Flow(left: header.CloseLeft, top: Model.HeaderTop, height: Model.HeaderSlot, controls: [closeCamp]);
        _activeTab = active ?? throw new InvalidOperationException(message: "CAMP_ACTIVE_TAB");
        return (header.StripLeft, _activeTab);
    }

    /// <summary>
    /// Draws the active non-Stash tab's content. Before the current epoch's camp scope arrives it shows only the
    /// opening line and reuses no earlier content (UIC-04). The Food sales arm draws through
    /// <see cref="CampFoodTab"/>, the People arm through <see cref="CampPeopleTab"/> and the Main building arm
    /// through <see cref="CampMainTab"/>.
    /// </summary>
    private void DrawContent(Control content)
    {
        _gateway.RequireThread();
        _foodTab.ForgetControls();
        _peopleTab.ForgetControls();
        _mainTab.ForgetControls();
        if (_model.Pending)
        {
            Label opening = _layout.LabelAt(parent: content, text: _copy.Text(id: Model.PendingCopy),
                    at: new Rect(x: 16, y: 0, width: 1200, height: 48));
            opening.Name = "CampPending";
        }
        else if (_model.Active is Model.Tab.Food)
        {
            _foodTab.DrawFood(content: content);
        }
        else if (_model.Active is Model.Tab.People)
        {
            _peopleTab.DrawPeople(content: content);
        }
        else if (_model.Active is Model.Tab.Main)
        {
            _mainTab.DrawMain(content: content);
        }
    }

    /// <summary>An accepted sale resets the quantity, so the stock drop it causes is not shown as a clamp.</summary>
    private void Settle(Model.Outcome? outcome)
    {
        Reject(outcome: outcome);
        if (outcome is { Accepted: true, Submission.Terms.Kind: FoundationCampQuote.SellKind })
        {
            _foodTab.FoodQuote.Sold();
        }
    }

    /// <summary>
    /// Resolves a guest request from the readback feedback, then updates the active tab in place. A malformed scope
    /// closes the window with the recoverable-failure line (UIC-09).
    /// </summary>
    private void Refresh()
    {
        try
        {
            Settle(outcome: _model.Resolve(feedback: CampFeedback(), now: _now));
            if (!_model.Pending)
            {
                UpdateTab();
            }
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            Close(notice: _copy.Text(id: Model.UnavailableCopy));
        }
    }

    private void UpdateTab()
    {
        if (_model.Active is Model.Tab.Food)
        {
            _foodTab.UpdateFood();
        }
        else if (_model.Active is Model.Tab.People)
        {
            _peopleTab.UpdatePeople();
        }
        else if (_model.Active is Model.Tab.Main)
        {
            _mainTab.UpdateMain();
        }
    }

    /// <summary>Queues the AU-25 rejected sound once per Submission sequence; accepted outcomes add nothing.</summary>
    private void Reject(Model.Outcome? outcome)
    {
        if (outcome is { Accepted: false } rejected && rejected.Submission.Sequence != _sounded)
        {
            _sounded = rejected.Submission.Sequence;
            Sounds.Add(key: "rejected");
        }
    }

    private void CloseFromHeader()
    {
        Sounds.Add(key: "ui-cancel");
        Close(notice: null);
    }

    /// <summary>
    /// Applies the site panel's access rules (AC-41) from the in-reach list of the local control's camp scope: an
    /// epoch change, a disconnect, spectating or a cleared clearing closes it silently, and the open site leaving the
    /// list (an open Wall or Tower stays while within 3 u) closes it with camp.access.site and its remembered label.
    /// While it stays open, a guest request resolves and the panel updates. A malformed scope closes it with the
    /// recoverable-failure line (UIC-09).
    /// </summary>
    private void ObserveSite(long epoch, bool connected)
    {
        try
        {
            ImmutableArray<string>? sites = connected ? FoundationCampSites.InReach(readback: _readback,
                    epoch: epoch, survivor: _coordinator()?.LocalRunControl?.survivorId, open: _model.Site) : null;
            bool cleared = _model.Site is { } open && FoundationCampSites.Cleared(world: _readback?.World, site: open);
            string label = _siteLabel ?? _model.Site ?? "";
            Model.Closing closing = _model.ObserveSites(sites: sites, cleared: cleared, epoch: epoch,
                    connected: connected);
            if (closing is Model.Closing.Silent)
            {
                CloseSite(notice: null);
            }
            else if (closing is Model.Closing.AccessLost)
            {
                CloseSite(notice: _copy.Format(id: Model.SiteAccessCopy, arguments: [FoundationCampCopy.Argument
                        .Label(name: "site", value: label)]));
            }
            else if (_model.Site is not null)
            {
                Reject(outcome: _model.Resolve(feedback: CampFeedback(), now: _now));
                UpdateSite();
            }
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            if (_model.Site is not null)
            {
                CloseSite(notice: _copy.Text(id: Model.UnavailableCopy));
            }

            _ = _model.ObserveSites(sites: null, cleared: false, epoch: epoch, connected: false);
        }
    }

    /// <summary>Opens the site panel on the nearest site in reach (UA-3) with a fresh event watermark.</summary>
    private bool OpenSite()
    {
        if (!_model.ShowSite(epoch: _epoch))
        {
            return false;
        }

        _sites.Reset();
        _siteView = null;
        _siteLabel = null;
        _art ??= new FoundationInventoryArt(gateway: _gateway);
        _site.Open(theme: _art.Theme);
        UpdateSite();
        return true;
    }

    /// <summary>Closes the site panel and its model state, then shows any notice in the HUD notice slot.</summary>
    private void CloseSite(string? notice)
    {
        _site.Close();
        _model.CloseSite();
        _sites.Reset();
        _siteView = null;
        _siteLabel = null;
        if (notice is not null)
        {
            ShowNotice(text: notice);
        }
    }

    private void CloseFromSite()
    {
        Sounds.Add(key: "ui-cancel");
        CloseSite(notice: null);
    }

    /// <summary>Steps Escape on the site panel: leave the site list first, then close the panel (E168).</summary>
    private void StepSite()
    {
        if (_model.SiteStep() is Model.EscapeStep.LeaveList)
        {
            ToggleSiteList();
            return;
        }

        Sounds.Add(key: "ui-cancel");
        CloseSite(notice: null);
    }

    /// <summary>Switches the panel to another site in reach (UIC-19); a new site gets a fresh watermark.</summary>
    private void ChooseSite(string id)
    {
        _model.Dismiss(tab: Model.Tab.Main);
        _sites.Dismiss();
        if (!_model.Sites.Contains(item: id, equalityComparer: StringComparer.Ordinal))
        {
            return;
        }

        bool change = !StringComparer.Ordinal.Equals(x: _model.Site, y: id);
        _model.ChooseSite(id: id);
        if (change)
        {
            _sites.Reset();
            _siteView = null;
            _siteLabel = null;
        }

        UpdateSite();
    }

    private void ToggleSiteList()
    {
        _model.Dismiss(tab: Model.Tab.Main);
        _sites.Dismiss();
        _model.ToggleSiteList();
        UpdateSite();
    }

    /// <summary>
    /// Gets the newest priced camp command result of the coordinator (07-29 1C2-IN-01): a newer non-camp result in
    /// the same frame, such as the Stash tab's select, never supersedes the camp request in flight.
    /// </summary>
    private (long sequence, string status, bool replayed)? CampFeedback()
    {
        return _coordinator()?.CampActionFeedback is { } result ? (result.sequence, result.status, result.replayed)
                : null;
    }

    /// <summary>Submits exactly the visible priced block of the open site (D-12: no confirmation).</summary>
    private void PlaceSiteOrder(string kind)
    {
        _model.Dismiss(tab: Model.Tab.Main);
        _sites.Dismiss();
        if (_siteView is { } view)
        {
            Submit(tab: Model.Tab.Main, terms: FoundationCampSites.Order(view: view, kind: kind));
        }
    }

    /// <summary>
    /// Builds the open site's view from the latest readback and applies it to the panel, with the in-reach sites as
    /// selector choices. Without the scope, the survivor or the world, the panel shows its opening line (UIC-04).
    /// </summary>
    private void UpdateSite()
    {
        if (_model.Site is not { } site)
        {
            return;
        }

        try
        {
            _sites.Open(watermark: FoundationCampRoster.LastEvent(world: _readback?.World));
            FoundationCampSites.View? view = !_model.SitePending && _readback is { World: { } world } readback
                    && _coordinator()?.LocalRunControl?.survivorId is { } survivor ? _sites.Build(copy: _copy,
                            readback: readback, epoch: _epoch, survivor: survivor, generation: _epoch, site: site,
                            result: _model.Result(tab: Model.Tab.Main, now: _now), inFlight: _model.InFlight,
                            now: _now) : null;
            _siteView = view;
            _siteLabel = view?.Title ?? _siteLabel;
            ImmutableArray<(string Id, string Label)> choices = _readback?.World is { } labels
                    ? [.. _model.Sites.Select(selector: id => (id, FoundationCampRoster.SiteLabel(copy: _copy,
                            world: labels, siteId: id)))] : [];
            _site.Apply(view: view, choices: choices, list: _model.SiteList, pending: view is null);
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            CloseSite(notice: _copy.Text(id: Model.UnavailableCopy));
        }
    }

    /// <summary>Formats the site reach hint with the nearest in-reach site's label (UA-6).</summary>
    private string? SiteHint()
    {
        try
        {
            return _readback?.World is { } world && !_model.Sites.IsEmpty ? _copy.Format(id: Model.SiteHintCopy,
                    arguments: [FoundationCampCopy.Argument.Label(name: "site", value: FoundationCampRoster
                            .SiteLabel(copy: _copy, world: world, siteId: _model.Sites[0]))]) : null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    private void RemoveLayer()
    {
        _layout.Retire(node: _layer);
        _layer = null;
        _panels = null;
        _activeTab = null;
        _foodTab.ForgetControls();
        _peopleTab.ForgetControls();
        _mainTab.ForgetControls();
    }

    /// <summary>Shows a camp notice in the HUD notice slot (24, 76, 580, 36, z 52) for two seconds.</summary>
    private void ShowNotice(string text)
    {
        _gateway.RequireThread();
        RemoveNotice();
        _notice = _layout.LabelAt(parent: _root, text: text, at: new Rect(x: 24, y: 76, width: 580, height: 36));
        _notice.Name = "CampNotice";
        _notice.ZIndex = 52;
        _noticeUntil = _now + Model.NoticeMilliseconds;
    }

    private void UpdateNotice(long now)
    {
        if (_notice is not null && now >= _noticeUntil)
        {
            RemoveNotice();
        }
    }

    private void RemoveNotice()
    {
        _layout.Retire(node: _notice);
        _notice = null;
    }
}
