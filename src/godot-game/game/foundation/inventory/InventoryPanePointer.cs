using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Campaign.Surfaces;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The pointer of the inventory workspace: the item presses and clicks, the drag preview with its outline, the regions
/// a drag can drop on and the slot highlight that follows the dragged item.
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
        _ground = new InventoryPaneGround(owner: owner, gateway: gateway, model: model, layout: layout);
    }

    /// <summary>Gets the last left or right item press and the branch it took, for read-only observation.</summary>
    internal InventoryModelItemPress? LastPress { get; private set; }

    /// <summary>Gets the last left click on an item and what it did, for read-only observation.</summary>
    internal InventoryModelItemClick? LastClick { get; private set; }

    /// <summary>
    /// Gets the item press that waits for the pointer to move far enough to start its drag, or for the release that
    /// makes it a click, or null.
    /// </summary>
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

    /// <summary>
    /// Uses the rotate button and every motion and release of the mouse for a drag, a click or a moved bag window. What
    /// the victory card covers counts as outside the inventory.
    /// </summary>
    internal bool Route(InputEvent input)
    {
        _gateway.RequireThread();
        Vector2 pointer = input is InputEventMouse mouse ? mouse.Position : _root.GetViewport().GetMousePosition();
        (bool hold, bool outside) = OutcomePointer.Decide(covered: OutcomeCard.Covers(root: _root, point: pointer),
                release: input is InputEventMouseButton, bag: _bags.Moving.HasValue);
        pointer = OutcomeCard.Allowed(covered: outside, point: pointer);
        if (ControlInput.Pressed(input: input) is { } button
                && _owner.Controls.Current.Of(action: ControlAction.Rotate).Has(code: button) && _model.Rotate())
        {
            PaintPreview(point: pointer);
            MarkSlots(point: pointer);
            return true;
        }
        if (input is InputEventMouseMotion)
        {
            if (!hold)
            {
                PointerMove(point: pointer);
            }
            if (outside)
            {
                MarkSlots(point: pointer);
            }

            return _model.Drag is not null || _bags.Moving.HasValue;
        }
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
        {
            return PointerRelease(point: pointer);
        }

        return false;
    }

    /// <summary>
    /// Forgets the item press before a new left click, wherever that click lands. Only an item press after it can be
    /// the first half of a double click: the click can also close a bag window that covered another item.
    /// </summary>
    internal void StartClick()
    {
        _gateway.RequireThread();
        _firstPress = null;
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
        _ground.Show(point: point);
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
        _ground.Hide();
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
            InventoryModelItemPress press = ReadPress(item: item, external: external, token: token, mouse: mouse);
            LastPress = press;
            _firstPress = press;
            Act(press: press, button: button, item: item, at: mouse.GlobalPosition);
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

        if (_model.Drag is null && _press is { } press && point.DistanceTo(to: press.At) >= DragStart
                && _model.Begin(item: press.Item, external: press.External, token: press.Token, split: press.Split))
        {
            _press = press with { Dragged = true };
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
        InventoryPanePress? press = _press;
        _press = null;
        if (_bags.Moving.HasValue)
        {
            _bags.Moving = null;
            _owner.Dirty = true;
            return true;
        }
        if (_model.Drag is not { ChoosingAmount: false })
        {
            if (_model.Drag is null && press is not null && Clicked(press: press, point: point))
            {
                Click(press: press);
            }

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

        _ground.Hide();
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
    /// <summary>The distance the pointer moves from an item press before the press becomes a drag.</summary>
    private const float DragStart = 4;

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
    private readonly InventoryPaneGround _ground;
    private readonly List<InventoryPaneTargetRegion> _targets = [];
    private ColorRect? _preview;
    private Label? _previewGlyph;
    private bool _previewLegal;
    private InventoryPanePress? _press;
    private InventoryModelItemPress? _firstPress;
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

    /// <summary>Reads an item press with everything its branch depends on.</summary>
    private InventoryModelItemPress ReadPress(InventoryModelItem item, bool external, long token,
            InputEventMouseButton mouse)
    {
        _gateway.RequireThread();
        ControlBinding move = _owner.Controls.Current.Of(action: ControlAction.QuickMove);
        ControlBinding split = _owner.Controls.Current.Of(action: ControlAction.Split);
        FoundationRunView? target = _owner.External;
        string? slot = external ? null : InventoryInputRules.FreeSlot(item: item, free: _targets.Where(
                predicate: region => region.Kind is "equipment" && region.Token == 0 && region.Occupied is null)
                .Select(selector: region => region.Slot).OfType<string>());
        return new InventoryModelItemPress(sequence: (LastPress?.Sequence ?? 0) + 1, item: item.Id,
                external: external,
                right: mouse.ButtonIndex == MouseButton.Right,
                ctrlFlag: ControlInput.Flagged(binding: move, mouse: mouse),
                ctrlHeld: ControlInput.Held(binding: move),
                shiftFlag: ControlInput.Flagged(binding: split, mouse: mouse),
                shiftHeld: ControlInput.Held(binding: split), drawnToken: token,
                externalToken: target?.Token, pending: _send.Pending,
                externalPending: _owner.PaneExternal.ExternalPending,
                externalKind: target is null ? null : InventoryReadback.ExternalTarget(header: target.Header).kind,
                freeSlot: slot, equipped: !external && InventoryInputRules.Equipped(item: item),
                doubled: InventoryInputRules.Doubled(flagged: mouse.DoubleClick, item: item.Id, previous: _firstPress,
                        click: LastClick));
    }

    /// <summary>Does what the branch of an item press names.</summary>
    private void Act(InventoryModelItemPress press, Button button, InventoryModelItem item, Vector2 at)
    {
        _gateway.RequireThread();
        switch (press.Branch)
        {
            case InventoryModelItemPressBranch.Pending or InventoryModelItemPressBranch.Token:
                break;
            case InventoryModelItemPressBranch.Menu:
                _owner.PaneMenu.ItemMenu(button: button, item: item, external: press.External);
                break;
            case InventoryModelItemPressBranch.Quick:
                _send.Send(command: InventoryRequests.Quick(item: item, token: press.ExternalToken
                        ?? throw new InvalidOperationException(message: "ITEM_PRESS_QUICK_WITHOUT_EXTERNAL"),
                        deposit: !press.External), nearby: true);
                break;
            case InventoryModelItemPressBranch.Pile:
                FoundationRunView pile = _owner.External
                        ?? throw new InvalidOperationException(message: "ITEM_PRESS_PILE_WITHOUT_EXTERNAL");
                _send.Send(command: InventoryRequests.Drop(item: item, pile: InventoryReadback.ExternalTarget(
                        header: pile.Header).id), nearby: true);
                break;
            case InventoryModelItemPressBranch.Equip:
                _send.Send(command: InventoryRequests.Equip(item: item, slot: press.FreeSlot
                        ?? throw new InvalidOperationException(message: "ITEM_PRESS_EQUIP_WITHOUT_SLOT"),
                        owner: _owner.OwnerId));
                break;
            case InventoryModelItemPressBranch.Split or InventoryModelItemPressBranch.Drag
                    or InventoryModelItemPressBranch.NoMove:
                _press = new InventoryPanePress(opener: button, item: item, source: press, at: at);
                break;
            default:
                throw new InvalidOperationException(message: "ITEM_PRESS_BRANCH");
        }
    }

    /// <summary>
    /// Gets whether a release completes a click: no drag has started, and the release is near the press and over the
    /// pressed control, or over the place of that control when a redraw has replaced it.
    /// </summary>
    private bool Clicked(InventoryPanePress press, Vector2 point)
    {
        _gateway.RequireThread();
        Rect2 area = GodotObject.IsInstanceValid(instance: press.Opener) && press.Opener.IsInsideTree()
                ? press.Opener.GetGlobalRect() : press.Area;
        return !press.Dragged && point.DistanceTo(to: press.At) < DragStart && area.HasPoint(point: point);
    }

    /// <summary>
    /// Does what a completed left click on an item does. A pending request, a stale drawn external token or an item
    /// that is no longer current holds it back.
    /// </summary>
    private void Click(InventoryPanePress press)
    {
        _gateway.RequireThread();
        bool ready = !_send.Pending.HasValue && (!press.External || press.Token == _owner.External?.Token)
                && _send.Current(item: press.Item);
        InventoryModelItemClickAction action = ready ? InventoryInputRules.Click(item: press.Item,
                external: press.External, branch: press.Source.Branch, doubled: press.Source.Doubled)
                : InventoryModelItemClickAction.None;
        LastClick = new InventoryModelItemClick(sequence: press.Source.Sequence, item: press.Item.Id, action: action);
        switch (action)
        {
            case InventoryModelItemClickAction.None:
                break;
            case InventoryModelItemClickAction.Open:
                _bags.OpenBag(source: press.Area, item: press.Item, external: press.External);
                break;
            case InventoryModelItemClickAction.Consume:
                _owner.PaneMenu.Consume(item: press.Item);
                break;
            case InventoryModelItemClickAction.NoMove:
                _send.ReportAction(text: InventoryPaneSend.Copy(reason: InventoryInputRules.NoMoveReason(
                        item: press.Item)), nearby: false);
                break;
            default:
                throw new InvalidOperationException(message: "ITEM_CLICK_ACTION");
        }
    }

    private (InventoryModelPlacement placement, Vector2 origin) PlacementAt(Vector2 point)
    {
        _gateway.RequireThread();
        if (_ground.Placement(point: point) is { } ground)
        {
            _externalDestination = false;
            return (ground, point);
        }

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
