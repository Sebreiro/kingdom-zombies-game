using System;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Inventory;

internal sealed partial class FoundationInventoryWorkspace
{
    /// <summary>Gets the last left or right item press and the branch it took, for read-only observation.</summary>
    internal InventoryModelItemPress? LastPress { get; private set; }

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
            PaintPreview(point: _root.GetViewport().GetMousePosition());
            return true;
        }
        if (input is InputEventMouseMotion motion)
        {
            PointerMove(point: motion.Position);
            return _model.Drag is not null || _movingBag.HasValue;
        }
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } release)
        {
            return PointerRelease(point: release.Position);
        }

        return false;
    }

    internal void PaintPreview(Vector2 point)
    {
        _gateway.RequireThread();
        if (_model.Drag is not { ChoosingAmount: false } drag || _layer is null)
        {
            return;
        }

        (InventoryModelPlacement placement, Vector2 origin) = PlacementAt(point: point);
        if (_preview is null)
        {
            _preview = new ColorRect
            {
                Name = "PlacementPreview",
                ZIndex = 12,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            _layer.AddChild(node: _preview);
            _preview.Draw += DrawPreviewOutline;
            _previewGlyph = PaneLayout.TextLine(parent: _preview, text: "");
            _previewGlyph.AddThemeFontSizeOverride(name: "font_size", fontSize: 22);
        }
        int pitch = FoundationInventoryGrid.Pitch;
        InventoryModelRect area = placement.Area ?? new InventoryModelRect(x: 0, y: 0, width: drag.Width,
                height: drag.Height);
        _preview.Position = origin + new Vector2(x: area.X * pitch, y: area.Y * pitch);
        _preview.Size = new Vector2(x: area.Width * pitch, y: area.Height * pitch);
        _previewLegal = placement.Action is not null;
        _preview.Color = _previewLegal ? new Color(r: 0.63f, g: 0.83f, b: 0.70f, a: 0.55f)
                : new Color(r: 0.72f, g: 0.28f, b: 0.25f, a: 0.55f);
        if (_previewGlyph is not null)
        {
            _previewGlyph.Text = _previewLegal ? "✓" : "×";
        }

        _preview.QueueRedraw();
        PaintSlots(item: drag.Item);
    }

    internal void OpenBag(Button button, InventoryModelItem item, bool external)
    {
        _gateway.RequireThread();
        Rect2 source = button.GetGlobalRect();
        long? parent = item.Location.Kind is "container" ? item.Location.GridId : null;
        PaneMenu.RemovePopup();
        ImmutableArray<long> requested = DesiredWindows(root: external ? External : Own, external: external);
        if (requested.Length >= FoundationProtocol.MaximumWindowSelectors && !requested.Contains(item: item.Id))
        {
            PaneSend.ReportAction(text: "Close a bag before opening another.", nearby: external);
            return;
        }

        if (_model.OpenBag(item: item, parent: parent, external: external, source: PaneLayout.From(rect: source),
                bounds: PaneLayout.Bounds()) is not null)
        {
            _dirty = true;
            RefreshWindows();
        }
    }

    internal void CancelPreview()
    {
        _gateway.RequireThread();
        _model.Cancel();
        _movingBag = null;
        _press = null;
        _externalDestination = false;
        PaintSlots(item: null);
        PaneLayout.Retire(node: _preview);
        _preview = null;
        _previewGlyph = null;
        if (PaneMenu.Splitting)
        {
            PaneMenu.RemovePopup();
        }
    }

    private void ItemInput(Button button, InventoryModelItem item, bool external, long token, InputEvent input)
    {
        _gateway.RequireThread();
        if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } mouse)
        {
            FoundationRunView? target = External;
            var press = new InventoryModelItemPress(sequence: (LastPress?.Sequence ?? 0) + 1, item: item.Id,
                    external: external,
                    right: mouse.ButtonIndex == MouseButton.Right, ctrlFlag: mouse.CtrlPressed,
                    ctrlHeld: Godot.Input.IsKeyPressed(keycode: Key.Ctrl), shiftFlag: mouse.ShiftPressed,
                    shiftHeld: Godot.Input.IsKeyPressed(keycode: Key.Shift), drawnToken: token,
                    externalToken: target?.Token, pending: PaneSend.Pending, externalPending: _externalPending,
                    externalKind: target is null ? null : InventoryReadback.ExternalTarget(header: target.Header).kind);
            LastPress = press;
            switch (press.Branch)
            {
                case InventoryModelItemPressBranch.Pending or InventoryModelItemPressBranch.Token:
                    break;
                case InventoryModelItemPressBranch.Menu:
                    PaneMenu.ItemMenu(button: button, item: item, external: external);
                    break;
                case InventoryModelItemPressBranch.Quick:
                    PaneSend.Send(command: InventoryRequests.Quick(item: item, token: target?.Token
                            ?? throw new InvalidOperationException(message: "ITEM_PRESS_QUICK_WITHOUT_EXTERNAL"),
                            deposit: !external), nearby: true);
                    break;
                case InventoryModelItemPressBranch.Split or InventoryModelItemPressBranch.Drag
                        or InventoryModelItemPressBranch.NoExternal or InventoryModelItemPressBranch.NotStash:
                    _press = new InventoryPanePress(opener: button, item: item, external: external, token: token,
                            at: mouse.GlobalPosition, split: press.Split);
                    break;
                default:
                    throw new InvalidOperationException(message: "ITEM_PRESS_BRANCH");
            }
        }
        else if (!PaneSend.Pending.HasValue && (!external || token == External?.Token)
                && input is InputEventKey { Pressed: true, Echo: false } key
                && (key.Keycode == Key.Menu || key.ShiftPressed && key.Keycode == Key.F10))
        {
            PaneMenu.ItemMenu(button: button, item: item, external: external);
            _root.GetViewport().SetInputAsHandled();
        }
    }

    private void PointerMove(Vector2 point)
    {
        _gateway.RequireThread();
        if (_movingBag is { } bag)
        {
            MoveBag(id: bag.id, point: point - bag.offset);
            return;
        }

        if (_model.Drag is null && _press is { } press && point.DistanceTo(to: press.At) >= 4
                && _model.Begin(item: press.Item, external: press.External, token: press.Token, split: press.Split))
        {
            _grid?.HideFocusDetails();
            PaneMenu.Opener = press.Opener;
            if (_model.Drag?.ChoosingAmount == true)
            {
                PaneMenu.SplitMenu(item: press.Item);
                return;
            }
        }

        PaintPreview(point: point);
    }

    private bool PointerRelease(Vector2 point)
    {
        _gateway.RequireThread();
        _press = null;
        if (_movingBag.HasValue)
        {
            _movingBag = null;
            _dirty = true;
            return true;
        }
        if (_model.Drag is not { ChoosingAmount: false })
        {
            return false;
        }

        (InventoryModelPlacement placement, _) = PlacementAt(point: point);
        if (_model.Release(placement: placement) is { } action)
        {
            PaneSend.Send(command: action, nearby: _externalDestination || action.CarriesExternalToken);
        }
        else if (placement.Reason is not "Outside")
        {
            PaneSend.ReportAction(text: InventoryPaneSend.Copy(reason: placement.Reason), nearby: _externalDestination);
        }

        PaneLayout.Retire(node: _preview);
        _preview = null;
        _previewGlyph = null;
        _externalDestination = false;
        PaintSlots(item: null);
        return true;
    }

    private (InventoryModelPlacement placement, Vector2 origin) PlacementAt(Vector2 point)
    {
        _gateway.RequireThread();
        InventoryPaneTargetRegion? target = _targets.LastOrDefault(
                predicate: region => Hits(region: region, point: point));
        _externalDestination = target?.Token > 0;
        if (target is null || _model.Drag is not { } drag)
        {
            return (new InventoryModelPlacement(reason: "Outside"), point);
        }

        Rect2 box = target.Control.GetGlobalRect();
        if (target.Quick is { } slot)
        {
            return (new InventoryModelPlacement(reason: "Incompatible", action: drag.Item.Food && !drag.External
                    && drag.Amount is null ? InventoryRequests.Assign(item: drag.Item, slot: slot) : null),
                    box.Position);
        }
        if (target.Slot is { } equipment)
        {
            return (_model.CheckSlot(slot: equipment, owner: target.Owner, kind: target.Kind,
                    occupied: target.Occupied, token: target.Token), box.Position);
        }
        if (target.Grid is not { } grid)
        {
            return (new InventoryModelPlacement(reason: "Outside"), box.Position);
        }

        Vector2 offset = point - box.Position;
        int x = (int)(offset.X / FoundationInventoryGrid.Pitch);
        int y = (int)(offset.Y / FoundationInventoryGrid.Pitch);
        return (_model.CheckGrid(grid: grid, x: x, y: y), box.Position);
    }

    private bool Hits(InventoryPaneTargetRegion region, Vector2 point)
    {
        _gateway.RequireThread();
        return region.Control.GetGlobalRect().HasPoint(point: point)
                && (region.Clip is null || region.Clip.GetGlobalRect().HasPoint(point: point));
    }

    private void DrawPreviewOutline()
    {
        _gateway.RequireThread();
        if (_preview is not { } preview)
        {
            return;
        }

        Vector2 size = preview.Size;
        if (_previewLegal)
        {
            preview.DrawRect(rect: new Rect2(position: Vector2.Zero, size: size), color: Colors.PaleGreen,
                    filled: false, width: 3);
            return;
        }

        var right = new Vector2(x: size.X, y: 0);
        var bottom = new Vector2(x: 0, y: size.Y);
        preview.DrawDashedLine(from: Vector2.Zero, to: right, color: Colors.LightCoral, width: 3, dash: 6);
        preview.DrawDashedLine(from: right, to: size, color: Colors.LightCoral, width: 3, dash: 6);
        preview.DrawDashedLine(from: size, to: bottom, color: Colors.LightCoral, width: 3, dash: 6);
        preview.DrawDashedLine(from: bottom, to: Vector2.Zero, color: Colors.LightCoral, width: 3, dash: 6);
    }

    private void PaintSlots(InventoryModelItem? item)
    {
        _gateway.RequireThread();
        foreach (InventoryPaneTargetRegion region in _targets)
        {
            if (region.Slot is not { } slot)
            {
                continue;
            }

            region.Control.Modulate = item is not null && InventoryInputRules.Compatible(item: item, slot: slot)
                    ? region.Occupied is null ? Colors.PaleGreen : Colors.LightCoral : Colors.White;
        }
    }

    private void Grip(InventoryModelWindow window, InputEvent input)
    {
        _gateway.RequireThread();
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mouse)
        {
            _movingBag = (window.Item.Id, mouse.GlobalPosition - new Vector2(x: window.Frame.X, y: window.Frame.Y));
            if (_bagPanels.TryGetValue(key: window.Item.Id, value: out Control? panel))
            {
                panel.GetParent().MoveChild(childNode: panel, toIndex: -1);
            }
        }
    }

    private void MoveBag(long id, Vector2 point)
    {
        _gateway.RequireThread();
        InventoryModelRect bounds = PaneLayout.Bounds();
        if (_model.MoveBag(id: id, x: (int)point.X, y: (int)point.Y, bounds: bounds) is { } moved
                && _bagPanels.TryGetValue(key: id, value: out Control? panel))
        {
            PaneLayout.Put(control: panel, frame: InventoryPaneLayout.Local(frame: moved.Frame, origin: bounds));
        }
    }

    private void CloseBag(long id)
    {
        _model.CloseBag(id: id);
        _dirty = true;
        RefreshWindows();
    }

    private bool Escape()
    {
        _gateway.RequireThread();
        if (!_model.Open)
        {
            return false;
        }

        if (_model.Drag is not null || _movingBag.HasValue)
        {
            CancelPreview();
        }
        else if (PanePopup.Menu is not null)
        {
            PaneMenu.RemovePopup();
        }
        else if (LeaveTargetList())
        {
            return true;
        }
        else if (_model.Windows.Count > 0)
        {
            CloseBag(id: _model.Windows[^1].Item.Id);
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
        CloseExternal();
        _model.Close();
        RemoveLayer();
        PaneSend.Pending = null;
        PaneSend.FeedbackText = "";
        _requestedOwn = [];
        _requestedExternal = [];
        _ = _coordinator()?.RequestRunWorkspace(own: [], external: []);
    }

    private void RemoveLayer()
    {
        _gateway.RequireThread();
        _grid?.HideFocusDetails();
        CancelPreview();
        PaneMenu.RemovePopup();
        PaneLayout.Retire(node: _layer);
        _layer = null;
        _content = null;
        PaneSend.MessageLabel = null;
        PaneMenu.Opener = null;
        _targets.Clear();
        _bagPanels.Clear();
    }

    private void InspectSurfaces()
    {
        _gateway.RequireThread();
        InspectExternal();
        if (PaneMenu.Item is { } selected && !PaneSend.Current(item: selected))
        {
            PaneMenu.RemovePopup();
        }
        if (_model.Drag is { } drag && !PaneSend.Current(item: drag.Item))
        {
            CancelPreview();
            PaneSend.ReportAction(text: InventoryPaneSend.Copy(reason: "StaleItem"), nearby: drag.External);
        }

        foreach (InventoryModelWindow bag in _model.Windows.ToArray())
        {
            bool authorizedGround = bag.External && bag.Item.Location.Kind is "ground"
                    && WindowView(id: bag.Item.Id, external: true)?.Header.GetProperty(propertyName: "Ground")
                            .GetBoolean() == true;
            if (!authorizedGround && !PaneSend.Current(item: bag.Item, stamp: false))
            {
                CloseBag(id: bag.Item.Id);
            }
        }
    }

}
