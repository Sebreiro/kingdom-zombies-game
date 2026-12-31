using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The bag windows of the inventory workspace: the panel drawn for each window the model holds open, the window that is
/// being moved and the windows the workspace has asked the host for.
/// </summary>
internal sealed class InventoryPaneBags
{
    internal InventoryPaneBags(FoundationInventoryWorkspace owner, MainThreadGateway gateway,
            FoundationInventoryInteraction model, InventoryPaneLayout layout, InventoryPaneSend send,
            Func<FoundationCoordinator?> coordinator)
    {
        _owner = owner;
        _gateway = gateway;
        _model = model;
        _layout = layout;
        _send = send;
        _coordinator = coordinator;
    }

    /// <summary>Gets the panel drawn for each open window, by the id of the window's item.</summary>
    internal Dictionary<long, Control> Panels => _bagPanels;

    /// <summary>Gets or sets the id and grab offset of the window being moved, or null while none is.</summary>
    internal (long id, Vector2 offset)? Moving { get => _movingBag; set => _movingBag = value; }

    /// <summary>
    /// Opens a bag window beside <paramref name="source"/>, the place of the item when its menu opened or it was
    /// pressed. The item can have a new control by now.
    /// </summary>
    internal void OpenBag(Rect2 source, InventoryModelItem item, bool external)
    {
        _gateway.RequireThread();
        long? parent = item.Location.Kind is "container" ? item.Location.GridId : null;
        _owner.PaneMenu.RemovePopup();
        ImmutableArray<long> requested = DesiredWindows(root: external ? _owner.External : _owner.Own,
                external: external);
        if (requested.Length >= FoundationProtocol.MaximumWindowSelectors && !requested.Contains(item: item.Id))
        {
            _send.ReportAction(text: _layout.Texts.Text(id: "inventory.bag.limit-open"), nearby: external);
            return;
        }

        if (_model.OpenBag(item: item, parent: parent, external: external, source: _layout.From(rect: source),
                bounds: _owner.PaneScreen.Frames.WindowLimit) is not null)
        {
            _owner.Dirty = true;
            RefreshWindows();
        }
    }

    internal void MoveBag(long id, Vector2 point)
    {
        _gateway.RequireThread();
        if (_model.MoveBag(id: id, x: (int)point.X, y: (int)point.Y,
                bounds: _owner.PaneScreen.Frames.WindowLimit) is { } moved
                && _bagPanels.TryGetValue(key: id, value: out Control? panel))
        {
            _layout.Put(control: panel, frame: moved.Frame);
        }
    }

    /// <summary>
    /// Limits the bag windows and the item menu to an area. When the area changes with the window size, every open bag
    /// window moves back inside it.
    /// </summary>
    internal void KeepInside(InventoryModelRect limit)
    {
        if (_model.Limit == limit)
        {
            return;
        }

        _model.Limit = limit;
        foreach (InventoryModelWindow window in _model.Windows.ToArray())
        {
            _ = _model.MoveBag(id: window.Item.Id, x: window.Frame.X, y: window.Frame.Y, bounds: limit);
        }
    }

    internal void CloseBag(long id)
    {
        _model.CloseBag(id: id);
        _owner.Dirty = true;
        RefreshWindows();
    }

    internal void DrawBags()
    {
        _gateway.RequireThread();
        if (_owner.Layer is null)
        {
            return;
        }

        foreach (InventoryModelWindow window in _model.Windows)
        {
            DrawBag(window: window);
        }
    }

    internal void RefreshWindows()
    {
        if (!_model.Open || _send.Pending.HasValue || _coordinator() is not { } coordinator)
        {
            return;
        }

        ImmutableArray<long> own = DesiredWindows(root: _owner.Own, external: false);
        ImmutableArray<long> external = _model.External ? DesiredWindows(root: _owner.External, external: true) : [];
        if ((!own.SequenceEqual(second: _requestedOwn) || !external.SequenceEqual(second: _requestedExternal))
                && coordinator.RequestRunWorkspace(own: own, external: external))
        {
            _requestedOwn = own;
            _requestedExternal = external;
        }
    }

    internal ImmutableArray<long> DesiredWindows(FoundationRunView? root, bool external)
    {
        IEnumerable<long> equipped = InventoryPaneStorage.Items(view: root)
                .Where(predicate: item => item.StorageWidth.HasValue && item.Location.Kind is "equipment" or "corpse")
                .Select(selector: item => item.Id);
        return _model.RequestedWindows(external: external, equipped: equipped);
    }

    internal FoundationRunView? WindowView(long id, bool external)
    {
        long? token = external ? _owner.External?.Token : 0;
        return _owner.Readback?.Views.FirstOrDefault(predicate: entry =>
                FoundationProtocol.WindowScope(scope: entry.Key, external: external)
                        && entry.Value.Epoch == _owner.Epoch && entry.Value.Token == token
                        && entry.Value.Header.GetProperty(propertyName: "ContainerId").GetInt64() == id).Value;
    }

    internal void ResetRequests()
    {
        _requestedOwn = [];
        _requestedExternal = [];
    }

    /// <summary>The row of a bag window with the grip and Close bag.</summary>
    private const int HeaderTop = 4;
    private const int HeaderHeight = 38;

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationInventoryInteraction _model;
    private readonly InventoryPaneLayout _layout;
    private readonly InventoryPaneSend _send;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly Dictionary<long, Control> _bagPanels = [];
    private (long id, Vector2 offset)? _movingBag;
    private ImmutableArray<long> _requestedOwn = [];
    private ImmutableArray<long> _requestedExternal = [];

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

    private void DrawBag(InventoryModelWindow window)
    {
        _gateway.RequireThread();
        if (_owner.Content is null || _owner.Layer is null)
        {
            return;
        }

        InventoryModelRect frame = window.Frame;
        Control panel = _layout.Surface(parent: _owner.Content, name: "Bag_" + window.Item.Id.ToString(
                provider: CultureInfo.InvariantCulture), frame: frame, opacity: 1);
        panel.ZIndex = InventoryLayers.BagWindow;
        _bagPanels[window.Item.Id] = panel;
        string title = _layout.Texts.Name(definition: window.Item.Definition);
        var grip = new Button
        {
            Name = "MoveBag",
            Text = title,
            TooltipText = _layout.Texts.Format(id: "inventory.bag.move",
                    arguments: CampCopyArgument.Label(name: "name", value: title)),
        };
        _owner.PaneScreen.TapeButton(button: grip);
        panel.AddChild(node: grip);
        grip.GuiInput += input => Grip(window: window, input: input);
        Button close = _layout.ButtonAt(parent: panel, name: "CloseBag_" + window.Item.Id.ToString(
                provider: CultureInfo.InvariantCulture), text: _layout.Texts.Text(id: "inventory.bag.close"),
                at: new InventoryModelRect(x: 0, y: HeaderTop, width: 0, height: HeaderHeight),
                action: () => CloseBag(id: window.Item.Id));
        float closeLeft = frame.Width - 8 - Math.Max(val1: close.Size.X, val2: close.GetCombinedMinimumSize().X);
        grip.Size = new Vector2(x: closeLeft - InventoryPaneLayout.RowGap - 8, y: HeaderHeight);
        _layout.Flow(left: 8, top: HeaderTop, height: HeaderHeight, controls: [grip]);
        _layout.Flow(left: closeLeft, top: HeaderTop, height: HeaderHeight, controls: [close]);
        ImmutableArray<long> ancestors = Ancestors(window: window);
        Label path = _layout.Message(parent: panel, text: _layout.Texts.Format(
                id: window.External ? "inventory.bag.nearby" : "inventory.bag.carried",
                arguments: [CampCopyArgument.Label(name: "name", value: title),
                    CampCopyArgument.Integer(name: "number", value: ancestors.Length)]),
                at: new InventoryModelRect(x: 12, y: 46, width: frame.Width - 24, height: 28));
        path.ThemeTypeVariation = "QuietLabel";
        VBoxContainer content = _layout.ScrollFlow(parent: panel, name: "BagStorage",
                at: new InventoryModelRect(x: 12, y: 76, width: frame.Width - 24, height: frame.Height - 88));
        if (WindowView(id: window.Item.Id, external: window.External) is { } view)
        {
            _owner.PaneStorage.AddBoard(parent: content, grid: InventoryPaneStorage.Board(view: view,
                    container: window.Item, token: view.Token, ancestors: ancestors), external: window.External,
                    clip: content.GetParent() as ScrollContainer);
            if (view.Rows.IsEmpty)
            {
                _layout.TextLine(parent: content, text: _layout.Texts.Text(id: "inventory.bag.empty"));
            }
        }
        else
        {
            _layout.TextLine(parent: content, text: _layout.Texts.Text(id: "inventory.opening"));
        }
    }

    private ImmutableArray<long> Ancestors(InventoryModelWindow window)
    {
        ImmutableArray<long>.Builder path = ImmutableArray.CreateBuilder<long>();
        InventoryModelWindow? current = window;
        while (current is not null && path.Count < 4)
        {
            path.Add(item: current.Item.Id);
            long? parent = current.Parent;
            current = _model.Windows.FirstOrDefault(predicate: candidate => candidate.Item.Id == parent);
            if (current is null && parent.HasValue)
            {
                path.Add(item: parent.Value);
            }
        }

        return path.ToImmutable();
    }
}
