using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;
using Model = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>Connects the normal game's inventory surfaces to current recipient-authorized state.</summary>
internal sealed class FoundationInventoryWorkspace : FoundationInput.IWorkspace, IDisposable
{
    public bool CapturesWorld => _model.Open;

    public bool Handle(FoundationInput.WorkspaceCommand command)
    {
        _gateway.RequireThread();
        if (command is FoundationInput.WorkspaceCommand.Escape)
        {
            return Escape();
        }

        if (_epoch <= 0)
        {
            return false;
        }

        if (command is FoundationInput.WorkspaceCommand.Inventory && _model.Open)
        {
            return Escape();
        }

        _model.Show(external: command is FoundationInput.WorkspaceCommand.Interact);
        if (command is FoundationInput.WorkspaceCommand.Interact)
        {
            PaneExternal.OpenNearby();
        }

        _dirty = true;
        PaneBags.RefreshWindows();
        Project();
        return true;
    }

    public void Dispose()
    {
        _gateway.RequireThread();
        Release();
        _art?.Dispose();
        _art = null;
        _grid = null;
    }

    internal FoundationInventoryWorkspace(Control root, MainThreadGateway gateway,
            Func<FoundationCoordinator?> coordinator)
    {
        _root = root;
        _gateway = gateway;
        _coordinator = coordinator;
        PaneLayout = new InventoryPaneLayout(owner: this, gateway: gateway, root: root);
        PanePopup = new InventoryPanePopup(owner: this, gateway: gateway, root: root, model: _model,
                layout: PaneLayout);
        PaneSend = new InventoryPaneSend(owner: this, gateway: gateway, coordinator: coordinator);
        PaneBags = new InventoryPaneBags(owner: this, gateway: gateway, model: _model, layout: PaneLayout,
                send: PaneSend, coordinator: coordinator);
        PanePointer = new InventoryPanePointer(owner: this, gateway: gateway, root: root, model: _model,
                layout: PaneLayout, send: PaneSend, bags: PaneBags);
        PaneMenu = new InventoryPaneMenu(owner: this, gateway: gateway, root: root, model: _model,
                layout: PaneLayout, popup: PanePopup, send: PaneSend);
        PaneExternal = new InventoryPaneExternal(owner: this, gateway: gateway, model: _model,
                coordinator: coordinator);
        PaneTarget = new InventoryPaneTarget(owner: this, gateway: gateway, model: _model, external: PaneExternal);
        PaneNearby = new InventoryPaneNearby(owner: this, gateway: gateway, model: _model, coordinator: coordinator,
                layout: PaneLayout, popup: PanePopup, external: PaneExternal);
        PaneStash = new InventoryPaneStash(owner: this, gateway: gateway, coordinator: coordinator, layout: PaneLayout,
                send: PaneSend, pointer: PanePointer, external: PaneExternal);
        PaneStorage = new InventoryPaneStorage(owner: this, gateway: gateway, model: _model, layout: PaneLayout,
                pointer: PanePointer, bags: PaneBags);
    }

    /// <summary>Gets whether the workspace is the camp window's Stash tab.</summary>
    internal bool CampMode => _campHeader is not null;

    internal int VisibleSlotCount => PanePointer.Targets.Count(predicate: region =>
            region.Kind is "equipment" && region.Token == 0);
    internal bool FocusDetailsVisible => _grid?.FocusDetailsVisible == true;
    internal FoundationInventoryArt? Art => _art;
    internal Control? Layer => _layer;
    internal Control? Content => _content;
    internal InventoryPaneLayout PaneLayout { get; }
    internal InventoryPanePopup PanePopup { get; }
    internal InventoryPaneSend PaneSend { get; }
    internal InventoryPaneBags PaneBags { get; }
    internal InventoryPanePointer PanePointer { get; }
    internal FoundationRunReadback? Readback => _readback;
    internal bool Dirty { get => _dirty; set => _dirty = value; }
    internal string OwnerId => _owner;
    internal long Epoch => _epoch;
    internal float CampStripLeft => _campStripLeft;
    internal FoundationRunView? Own => View(scope: "own");
    internal FoundationRunView? External => PaneExternal.AuthorizedExternal();
    internal FoundationInventoryGrid? Grid => _grid;
    internal InventoryPaneMenu PaneMenu { get; }
    internal InventoryPaneExternal PaneExternal { get; }
    internal InventoryPaneTarget PaneTarget { get; }
    internal InventoryPaneNearby PaneNearby { get; }
    internal InventoryPaneStash PaneStash { get; }
    internal InventoryPaneStorage PaneStorage { get; }
    internal string ExternalKind => External is { } view
            ? InventoryReadback.ExternalTarget(header: view.Header).kind : "";

    internal int ExternalPage => External is { } view && ExternalKind is "Stash"
            ? view.Header.GetProperty(propertyName: "Page").GetInt32() : 0;

    /// <summary>Gets the last left or right item press and the branch it took, for read-only observation.</summary>
    internal InventoryModelItemPress? LastPress => PanePointer.LastPress;

    internal void Observe(FoundationRunReadback? readback, string? owner, long epoch, bool connected)
    {
        _gateway.RequireThread();
        if (!connected || epoch <= 0 || epoch != _epoch
                || !StringComparer.Ordinal.Equals(x: owner, y: _owner))
        {
            Release();
            _epoch = connected ? epoch : 0;
            _owner = owner ?? "";
        }

        _readback = connected ? readback : null;
        PanePopup.UpdateNotice();
        if (!_model.Open)
        {
            return;
        }

        PaneSend.UpdateFeedback();
        InspectSurfaces();
        PaneBags.RefreshWindows();
        if (_dirty || _model.Stale(version: InventoryReadback.Version(readback: _readback)))
        {
            Project();
        }
    }

    internal void Release()
    {
        _gateway.RequireThread();
        PaneExternal.ResetExternal();
        _model.Reset();
        RemoveLayer();
        _readback = null;
        PaneBags.ResetRequests();
        PaneSend.Pending = null;
        _epoch = 0;
        _owner = "";
        _campHeader = null;
        PanePopup.RemoveNotice();
    }

    /// <summary>
    /// Opens the workspace as the camp window's Stash tab (D-01): the external pane with the shared stash preselected,
    /// bag windows limited below the header row and the camp header drawn in place of Close inventory (UA-2).
    /// </summary>
    internal bool OpenCamp(Func<Control, (float stripLeft, Button active)> header)
    {
        _gateway.RequireThread();
        if (_epoch <= 0 || _model.Open)
        {
            return false;
        }

        _campHeader = header;
        _model.Limit = CampWindowChrome.StashLimit(bounds: PaneLayout.Bounds());
        _model.Show(external: true);
        SelectStash();
        _dirty = true;
        PaneBags.RefreshWindows();
        Project();
        return true;
    }

    /// <summary>
    /// Leaves camp mode: an open Stash tab closes through the delivered Close (stash selection closed, bag windows
    /// cleared, their positions kept), and the workspace notice is removed (D-04).
    /// </summary>
    internal void CloseCamp()
    {
        _gateway.RequireThread();
        if (CampMode && _model.Open)
        {
            Close();
        }

        _campHeader = null;
        _campStripLeft = 0;
        PanePopup.RemoveNotice();
    }

    internal void LoseFocus()
    {
        _gateway.RequireThread();
        _grid?.HideFocusDetails();
        PanePointer.CancelPreview();
        PaneMenu.RemovePopup();
        PaneBags.Moving = null;
    }

    internal bool Input(InputEvent input)
    {
        _gateway.RequireThread();
        if (!_model.Open)
        {
            return false;
        }

        if (input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            return Escape();
        }

        if (input is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.R } && _model.Rotate())
        {
            PanePointer.PaintPreview(point: _root.GetViewport().GetMousePosition());
            return true;
        }
        if (input is InputEventMouseMotion motion)
        {
            PanePointer.PointerMove(point: motion.Position);
            return _model.Drag is not null || PaneBags.Moving.HasValue;
        }
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } release)
        {
            return PanePointer.PointerRelease(point: release.Position);
        }

        return false;
    }

    internal FoundationRunView? View(string scope)
    {
        return _readback?.Views.TryGetValue(key: scope, value: out FoundationRunView? view) == true
                && view.Epoch == _epoch ? view : null;
    }

    internal void UpdateTargetMarker(Node2D world)
    {
        PaneTarget.UpdateTargetMarker(world: world);
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly Model _model = new();
    private FoundationInventoryArt? _art;
    private FoundationInventoryGrid? _grid;
    private Control? _layer;
    private Control? _content;
    private FoundationRunReadback? _readback;
    private string _owner = "";
    private long _epoch;
    private bool _dirty;
    private Func<Control, (float stripLeft, Button active)>? _campHeader;
    private float _campStripLeft;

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
            Close();
            PanePopup.ShowNotice(text: "Inventory unavailable. Reopen it to try again.");
        }
    }

    private void EnsureLayer()
    {
        _gateway.RequireThread();
        if (_layer is not null)
        {
            return;
        }

        _art ??= new FoundationInventoryArt(gateway: _gateway);
        _grid ??= new FoundationInventoryGrid(gateway: _gateway, art: _art);
        _layer = new Control
        {
            Name = "InventoryWorkspace",
            ZIndex = 50,
            MouseFilter = Control.MouseFilterEnum.Stop,
            Theme = _art.Theme,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        _root.AddChild(node: _layer);
        _layer.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        _layer.SetMeta(name: "capturing", value: true);
    }

    private void Draw()
    {
        _gateway.RequireThread();
        if (_layer is null)
        {
            return;
        }

        Control? control = _root.GetViewport().GuiGetFocusOwner();
        using NodePath? focused = _content is not null && control is not null && _content.IsAncestorOf(node: control)
                ? _content.GetPathTo(node: control) : null;
        _grid?.HideFocusDetails();
        PaneLayout.Retire(node: _content);
        PanePointer.Targets.Clear();
        PaneBags.Panels.Clear();
        InventoryModelRect bounds = PaneLayout.Bounds();
        _content = PaneLayout.Surface(parent: _layer, name: "InventoryPanels", frame: bounds, opacity: 0.88f);
        Button close;
        if (_campHeader is { } header)
        {
            (_campStripLeft, close) = header(arg: _content);
        }
        else
        {
            close = PaneLayout.ButtonAt(parent: _content, name: "CloseInventory", text: "Close inventory",
                    at: new InventoryModelRect(x: bounds.Width - 166, y: 4, width: 156, height: 40), action: Close);
            PaneLayout.Flow(
                    left: bounds.Width - 8 - Math.Max(val1: close.Size.X, val2: close.GetCombinedMinimumSize().X),
                    top: 4, height: 40, controls: [close]);
        }

        PaneSend.MessageLabel = PaneLayout.LabelAt(parent: _content, text: PaneSend.FeedbackText,
                at: new InventoryModelRect(x: 336, y: 464,
                        width: (_model.External ? InventoryPaneNearby.NearbyLeft : bounds.Width) - 352, height: 46));
        Button? headwear = PaneStorage.DrawEquipment();
        PaneStorage.DrawStorage();
        PaneNearby.DrawExternal();
        PaneBags.DrawBags();
        PanePointer.PaintSlots(item: _model.Drag?.Item);
        RestoreFocus(previous: focused?.ToString(),
                fallback: CampMode ? close : PaneExternal.NearbyFocus ?? headwear ?? close);
        _model.Projected(version: InventoryReadback.Version(readback: _readback));
        _dirty = false;
    }

    /// <summary>
    /// Selects the shared stash for the camp Stash tab through the ordinary select action. It skips the page-local
    /// nearby check on purpose: the host authorizes reach itself, and the stash may sit on another nearby page.
    /// </summary>
    private void SelectStash()
    {
        if (PaneSend.Pending.HasValue)
        {
            return;
        }

        PaneExternal.ShowNearbyChoices = false;
        _dirty = true;
        if (PaneExternal.Selected == FoundationCampInteraction.StashTarget)
        {
            return;
        }

        PaneExternal.DepartExternal(keepOpen: true);
        PaneExternal.Selecting = FoundationCampInteraction.StashTarget;
        PaneSend.Send(command: InventoryRequests.SelectTarget(target: FoundationCampInteraction.StashTarget));
    }

    private void RestoreFocus(string? previous, Button fallback)
    {
        _gateway.RequireThread();
        if (PanePopup.Menu is not null || _content is null)
        {
            return;
        }

        Control? focus = previous is null ? null : _content.GetNodeOrNull<Control>(path: previous);
        (focus ?? fallback).GrabFocus();
    }

    private bool Escape()
    {
        _gateway.RequireThread();
        if (!_model.Open)
        {
            return false;
        }

        if (_model.Drag is not null || PaneBags.Moving.HasValue)
        {
            PanePointer.CancelPreview();
        }
        else if (PanePopup.Menu is not null)
        {
            PaneMenu.RemovePopup();
        }
        else if (PaneNearby.LeaveTargetList())
        {
            return true;
        }
        else if (_model.Windows.Count > 0)
        {
            PaneBags.CloseBag(id: _model.Windows[^1].Item.Id);
        }
        else
        {
            Close();
        }

        return true;
    }

    private void Close()
    {
        _gateway.RequireThread();
        PaneExternal.CloseExternal();
        _model.Close();
        RemoveLayer();
        PaneSend.Pending = null;
        PaneSend.FeedbackText = "";
        PaneBags.ResetRequests();
        _ = _coordinator()?.RequestRunWorkspace(own: [], external: []);
    }

    private void RemoveLayer()
    {
        _gateway.RequireThread();
        _grid?.HideFocusDetails();
        PanePointer.CancelPreview();
        PaneMenu.RemovePopup();
        PaneLayout.Retire(node: _layer);
        _layer = null;
        _content = null;
        PaneSend.MessageLabel = null;
        PaneMenu.Opener = null;
        PanePointer.Targets.Clear();
        PaneBags.Panels.Clear();
    }

    private void InspectSurfaces()
    {
        _gateway.RequireThread();
        PaneTarget.InspectExternal();
        if (PaneMenu.Item is { } selected && !PaneSend.Current(item: selected))
        {
            PaneMenu.RemovePopup();
        }
        if (_model.Drag is { } drag && !PaneSend.Current(item: drag.Item))
        {
            PanePointer.CancelPreview();
            PaneSend.ReportAction(text: InventoryPaneSend.Copy(reason: "StaleItem"), nearby: drag.External);
        }

        foreach (InventoryModelWindow bag in _model.Windows.ToArray())
        {
            bool authorizedGround = bag.External && bag.Item.Location.Kind is "ground"
                    && PaneBags.WindowView(id: bag.Item.Id, external: true)?.Header.GetProperty(propertyName: "Ground")
                            .GetBoolean() == true;
            if (!authorizedGround && !PaneSend.Current(item: bag.Item, stamp: false))
            {
                PaneBags.CloseBag(id: bag.Item.Id);
            }
        }
    }
}
