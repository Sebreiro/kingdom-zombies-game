using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Campaign.Surfaces;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The pointer of the inventory workspace: the item presses, the drag preview with its outline, the regions a drag can
/// drop on and the slot highlight that follows the dragged item.
/// </summary>
internal sealed class InventoryPanePointer
{
    internal InventoryPanePointer(FoundationInventoryWorkspace owner, MainThreadGateway gateway, Control root,
            FoundationInventoryInteraction model, InventoryPaneLayout layout, InventoryPaneSend send,
            InventoryPaneBags bags)
    {
        _owner = owner;
        _gateway = gateway;
        _root = root;
        _model = model;
        _layout = layout;
        _send = send;
        _bags = bags;
    }

    /// <summary>Gets the last left or right item press and the branch it took, for read-only observation.</summary>
    internal InventoryModelItemPress? LastPress { get; private set; }

    /// <summary>Gets the item press that waits for the pointer to move far enough to start its drag, or null.</summary>
    internal InventoryPanePress? Press => _press;

    /// <summary>Gets the regions the workspace has drawn that a drag can drop on, in drawing order.</summary>
    internal List<InventoryPaneTargetRegion> Targets => _targets;

    /// <summary>Gets or sets whether the drag target the pointer last hit lies in the nearby pane.</summary>
    internal bool ExternalDestination { get => _externalDestination; set => _externalDestination = value; }

    /// <summary>Gets where the mouse is now, as the inventory may use it. The victory card covers what is below it.
    /// </summary>
    internal Vector2 Here()
    {
        _gateway.RequireThread();
        Vector2 mouse = _root.GetViewport().GetMousePosition();
        return OutcomeCard.Allowed(covered: OutcomeCard.Covers(root: _root, point: mouse), point: mouse);
    }

    internal void PaintPreview(Vector2 point)
    {
        _gateway.RequireThread();
        if (_model.Drag is not { ChoosingAmount: false } drag || _owner.Layer is null)
        {
            return;
        }

        (InventoryModelPlacement placement, Vector2 origin) = PlacementAt(point: point);
        if (_preview is null)
        {
            _preview = PreviewRect();
            _owner.Layer.AddChild(node: _preview);
            _preview.Draw += DrawPreviewOutline;
            _previewGlyph = _layout.TextLine(parent: _preview, text: "");
            _previewGlyph.AddThemeFontSizeOverride(name: "font_size", fontSize: 22);
        }
        int pitch = InventoryScreenFrames.Pitch;
        InventoryModelRect area = placement.Area ?? new InventoryModelRect(x: 0, y: 0, width: drag.Width,
                height: drag.Height);
        _preview.Position = origin + new Vector2(x: area.X * pitch, y: area.Y * pitch);
        _preview.Size = new Vector2(x: area.Width * pitch, y: area.Height * pitch);
        _previewLegal = placement.Action is not null;
        _preview.Color = (_previewLegal ? StylePalette.Good : StylePalette.Bad) with { A = 0.45f };
        if (_previewGlyph is not null)
        {
            _previewGlyph.Text = _previewLegal ? "✓" : "×";
        }

        _preview.QueueRedraw();
        MarkSlots(point: point);
    }

    internal void CancelPreview()
    {
        _gateway.RequireThread();
        _model.Cancel();
        _bags.Moving = null;
        _press = null;
        _externalDestination = false;
        PaintSlots(item: null);
        _layout.Retire(node: _preview);
        _preview = null;
        _previewGlyph = null;
        if (_owner.PaneMenu.Splitting)
        {
            _owner.PaneMenu.RemovePopup();
        }
    }

    internal void ItemInput(Button button, InventoryModelItem item, bool external, long token, InputEvent input)
    {
        _gateway.RequireThread();
        if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } mouse)
        {
            FoundationRunView? target = _owner.External;
            var press = new InventoryModelItemPress(sequence: (LastPress?.Sequence ?? 0) + 1, item: item.Id,
                    external: external,
                    right: mouse.ButtonIndex == MouseButton.Right, ctrlFlag: mouse.CtrlPressed,
                    ctrlHeld: Godot.Input.IsKeyPressed(keycode: Key.Ctrl), shiftFlag: mouse.ShiftPressed,
                    shiftHeld: Godot.Input.IsKeyPressed(keycode: Key.Shift), drawnToken: token,
                    externalToken: target?.Token, pending: _send.Pending,
                    externalPending: _owner.PaneExternal.ExternalPending,
                    externalKind: target is null ? null : InventoryReadback.ExternalTarget(header: target.Header).kind);
            LastPress = press;
            switch (press.Branch)
            {
                case InventoryModelItemPressBranch.Pending or InventoryModelItemPressBranch.Token:
                    break;
                case InventoryModelItemPressBranch.Menu:
                    _owner.PaneMenu.ItemMenu(button: button, item: item, external: external);
                    break;
                case InventoryModelItemPressBranch.Quick:
                    _send.Send(command: InventoryRequests.Quick(item: item, token: target?.Token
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
        else if (!_send.Pending.HasValue && (!external || token == _owner.External?.Token)
                && input is InputEventKey { Pressed: true, Echo: false } key
                && (key.Keycode == Key.Menu || key.ShiftPressed && key.Keycode == Key.F10))
        {
            _owner.PaneMenu.ItemMenu(button: button, item: item, external: external);
            _root.GetViewport().SetInputAsHandled();
        }
    }

    internal void PointerMove(Vector2 point)
    {
        _gateway.RequireThread();
        if (_bags.Moving is { } bag)
        {
            _bags.MoveBag(id: bag.id, point: point - bag.offset);
            return;
        }

        if (_model.Drag is null && _press is { } press && point.DistanceTo(to: press.At) >= 4
                && _model.Begin(item: press.Item, external: press.External, token: press.Token, split: press.Split))
        {
            _owner.Grid?.HideFocusDetails();
            _owner.PaneMenu.Opener = press.Opener;
            if (_model.Drag?.ChoosingAmount == true)
            {
                _owner.PaneMenu.SplitMenu(item: press.Item);
                return;
            }
        }

        PaintPreview(point: point);
    }

    internal bool PointerRelease(Vector2 point)
    {
        _gateway.RequireThread();
        _press = null;
        if (_bags.Moving.HasValue)
        {
            _bags.Moving = null;
            _owner.Dirty = true;
            return true;
        }
        if (_model.Drag is not { ChoosingAmount: false })
        {
            return false;
        }

        (InventoryModelPlacement placement, _) = PlacementAt(point: point);
        if (_model.Release(placement: placement) is { } action)
        {
            _send.Send(command: action, nearby: _externalDestination || action.CarriesExternalToken);
        }
        else if (placement.Reason is not "Outside")
        {
            _send.ReportAction(text: InventoryPaneSend.Copy(reason: placement.Reason), nearby: _externalDestination);
        }

        _layout.Retire(node: _preview);
        _preview = null;
        _previewGlyph = null;
        _externalDestination = false;
        PaintSlots(item: null);
        return true;
    }

    /// <summary>
    /// Marks the slots that the dragged item fits, while the pointer is where the inventory may use it. Without a drag
    /// no slot is marked.
    /// </summary>
    internal void MarkSlots(Vector2 point)
    {
        PaintSlots(item: OutcomePointer.Marks(x: point.X, y: point.Y) ? _model.Drag?.Item : null);
    }

    /// <summary>
    /// Takes the marks off the slots during a drag while the victory card is under the pointer. The card can come up
    /// over a mouse that stands still, and then no event of the mouse does it.
    /// </summary>
    internal void ClearUnderCard()
    {
        Vector2 point = Here();
        if (_model.Drag is not null && !OutcomePointer.Marks(x: point.X, y: point.Y))
        {
            MarkSlots(point: point);
        }
    }

    private const float OutlineWidth = 2;

    /// <summary>
    /// The light on a slot the dragged item fits: green for a free slot, red for a taken one. Values above one make the
    /// dark slot brighter; the bone text on it stays readable.
    /// </summary>
    private static readonly Color _fits = new(r: 0.85f, g: 1.5f, b: 0.8f);
    private static readonly Color _fitsButOccupied = new(r: 1.6f, g: 0.85f, b: 0.8f);

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly Control _root;
    private readonly FoundationInventoryInteraction _model;
    private readonly InventoryPaneLayout _layout;
    private readonly InventoryPaneSend _send;
    private readonly InventoryPaneBags _bags;
    private readonly List<InventoryPaneTargetRegion> _targets = [];
    private ColorRect? _preview;
    private Label? _previewGlyph;
    private bool _previewLegal;
    private InventoryPanePress? _press;
    private bool _externalDestination;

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
                    ? region.Occupied is null ? _fits : _fitsButOccupied : Colors.White;
        }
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
        int x = (int)(offset.X / InventoryScreenFrames.Pitch);
        int y = (int)(offset.Y / InventoryScreenFrames.Pitch);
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
            preview.DrawRect(rect: new Rect2(position: Vector2.Zero, size: size).Grow(by: -OutlineWidth / 2),
                    color: StylePalette.Good, filled: false, width: OutlineWidth);
            return;
        }

        var right = new Vector2(x: size.X, y: 0);
        var bottom = new Vector2(x: 0, y: size.Y);
        foreach ((Vector2 from, Vector2 to) in ((Vector2, Vector2)[])[(Vector2.Zero, right), (right, size),
            (size, bottom), (bottom, Vector2.Zero)])
        {
            preview.DrawDashedLine(from: from, to: to, color: StylePalette.Bad, width: OutlineWidth, dash: 6);
        }
    }

    private ColorRect PreviewRect()
    {
        _gateway.RequireThread();
        return new ColorRect
        {
            Name = "PlacementPreview",
            ZIndex = InventoryLayers.PlacementPreview,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
    }
}
