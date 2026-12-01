using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;
using Model = KingdomZombies.Foundation.FoundationCampInteraction;
using Rect = KingdomZombies.Foundation.FoundationInventoryInteraction.Rect;

namespace KingdomZombies.Foundation;

/// <summary>
/// Presents the camp window in the single <see cref="FoundationInput.IWorkspace"/> slot and wraps the delivered
/// inventory workspace (B-13). It is the single requester of the private camp scope. The engine-free
/// <see cref="FoundationCampInteraction"/> decides every route, tab, closing and Escape step; this class only draws
/// the frame, the header row and the tab content, and the Stash tab is the delivered workspace in camp mode.
/// </summary>
internal sealed partial class FoundationCampWindow : FoundationInput.IWorkspace, IDisposable
{
    public bool CapturesWorld => _model.Open || _inventory.CapturesWorld;

    /// <summary>Routes E, I and Escape through the model; closed, the delivered workspace keeps its routes.</summary>
    public bool Handle(FoundationInput.WorkspaceCommand command)
    {
        _gateway.RequireThread();
        switch (_model.Decide(command: command, workspaceOpen: !_model.Open && _inventory.CapturesWorld))
        {
            case Model.Route.Open:
                return Open();
            case Model.Route.Consume:
                return true;
            case Model.Route.Close:
                Close(notice: null);
                return true;
            case Model.Route.EscapeStash:
                _ = _inventory.Handle(command: command);
                CloseWhenStashClosed();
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
        _layout = new FoundationCampLayout(gateway: gateway);
    }

    /// <summary>Gets the HUD Open inventory reason while the window captures input (UIC-12).</summary>
    internal string? CaptureReason => _model.CaptureId is { } id ? _copy.Text(id: id) : null;

    /// <summary>Gets the world hint reach line while the window is closed at the main building (UA-6).</summary>
    internal string? ReachHint => _model.ReachId is { } id ? _copy.Text(id: id) : null;

    /// <summary>Gets the campWindow observation with the active tab's selection, quantity and feedback ID.</summary>
    internal Model.Observation Observation => _model.Active switch
    {
        Model.Tab.Food => _model.Snapshot(food: _quote.Food, quantity: _quote.Quantity,
                feedback: _foodView?.FeedbackId),
        Model.Tab.People => _model.Snapshot(selected: _roster.Selected, feedback: _peopleView?.FeedbackId),
        _ => _model.Snapshot(),
    };

    /// <summary>
    /// Takes every raw event before world input. On Stash the delivered workspace steps it, and the window closes when
    /// the workspace has closed itself; on the other tabs a fresh Escape steps the panel (E168).
    /// </summary>
    internal bool Input(InputEvent input)
    {
        _gateway.RequireThread();
        if (!_model.Open || _model.Active is Model.Tab.Stash)
        {
            bool handled = _inventory.Input(input: input);
            CloseWhenStashClosed();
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

        UpdateNotice(now: now);
    }

    internal void Release()
    {
        _gateway.RequireThread();
        _model.Reset();
        _quote.Reset();
        _roster.Reset();
        RemoveLayer();
        RemoveNotice();
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly FoundationInventoryWorkspace _inventory;
    private readonly FoundationCampCopy _copy;
    private readonly FoundationCampLayout _layout;
    private readonly Model _model = new();
    private readonly FoundationCampQuote _quote = new();
    private readonly FoundationCampRoster _roster = new();
    private FoundationRunReadback? _readback;
    private long _epoch;
    private FoundationInventoryArt? _art;
    private Control? _layer;
    private Control? _panels;
    private Button? _activeTab;
    private Label? _notice;
    private long _noticeUntil;
    private long _now;

    private bool Open()
    {
        _model.Show(epoch: _model.Current?.Epoch ?? 0);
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
        _inventory.CloseCamp();
        RemoveLayer();
        _model.Close();
        _quote.Reset();
        _roster.Reset();
        if (notice is not null)
        {
            ShowNotice(text: notice);
        }
    }

    private void CloseWhenStashClosed()
    {
        if (_model.Open && _model.Active is Model.Tab.Stash && !_inventory.CapturesWorld)
        {
            Close(notice: null);
        }
    }

    /// <summary>
    /// Selects a tab (D-04). Leaving Stash closes the workspace with its stash selection, drags and bag windows while
    /// keeping bag positions; entering Stash reopens it with the stash preselected and bags closed.
    /// </summary>
    private void SelectTab(Model.Tab tab)
    {
        Model.Tab before = _model.Active;
        (bool leave, bool enter) = _model.Select(tab: tab);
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
            if (_food is { } food && ReferenceEquals(objA: focused, objB: food.Field))
            {
                _quote.Restore();
                food.Field.Text = _quote.Text;
                UpdateFood();
            }

            focused?.ReleaseFocus();
            _activeTab?.GrabFocus();
            return;
        }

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
                Name = "CampTab_" + tab.ToString(), Text = text, TooltipText = text, ToggleMode = true,
                ButtonGroup = group, ThemeTypeVariation = "SelectedButton", ButtonPressed = tab == _model.Active,
            };
            parent.AddChild(node: button);
            button.Pressed += () => SelectTab(tab: tab);
            tabs.Add(item: button);
            active = tab == _model.Active ? button : active;
        }

        string close = _copy.Text(id: Model.CloseCopy);
        Button closeCamp = _layout.ButtonAt(parent: parent, name: "CloseCamp", text: close,
                at: new Rect(x: 0, y: Model.HeaderTop, width: 0, height: Model.HeaderSlot), action: CloseFromHeader);
        var widths = ImmutableArray.CreateBuilder<float>(initialCapacity: tabs.Count);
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
    /// opening line and reuses no earlier content (UIC-04). The People and Food sales arms draw through their partial
    /// files; the Main building content belongs to 07-24.
    /// </summary>
    private void DrawContent(Control content)
    {
        _gateway.RequireThread();
        _food = null;
        _people = null;
        if (_model.Pending)
        {
            Label opening = _layout.LabelAt(parent: content, text: _copy.Text(id: Model.PendingCopy),
                    at: new Rect(x: 16, y: 0, width: 1200, height: 48));
            opening.Name = "CampPending";
        }
        else if (_model.Active is Model.Tab.Food)
        {
            DrawFood(content: content);
        }
        else if (_model.Active is Model.Tab.People)
        {
            DrawPeople(content: content);
        }
    }

    /// <summary>
    /// The single way out of the camp window (C-02; D-12: priced buttons submit directly, with no confirmation). It
    /// submits only the visible terms of an accepting tab, tracks the receipt and refreshes the tab.
    /// </summary>
    private void Submit(Model.Tab tab, Model.Terms? terms)
    {
        if (terms is null || !_model.Accepts(tab: tab))
        {
            return;
        }

        (long sequence, string status)? receipt = _coordinator()?.SubmitRunAction(kind: terms.Kind,
                request: terms.Request);
        Settle(outcome: _model.Track(tab: tab, terms: terms, receipt: receipt,
                watermark: FoundationCampRoster.LastEvent(world: _readback?.World), now: _now));
        UpdateTab();
    }

    /// <summary>An accepted sale resets the quantity, so the stock drop it causes is not shown as a clamp.</summary>
    private void Settle(Model.Outcome? outcome)
    {
        if (outcome is { Accepted: true, Submission.Terms.Kind: FoundationCampQuote.SellKind })
        {
            _quote.Sold();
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
            Settle(outcome: _model.Resolve(feedback: _readback?.Feedback, now: _now));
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
            UpdateFood();
        }
        else if (_model.Active is Model.Tab.People)
        {
            UpdatePeople();
        }
    }

    private void CloseFromHeader()
    {
        Close(notice: null);
    }

    private void RemoveLayer()
    {
        _layout.Retire(node: _layer);
        _layer = null;
        _panels = null;
        _activeTab = null;
        _food = null;
        _people = null;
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
