using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;
using Model = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>Connects the normal game's inventory surfaces to current recipient-authorized state.</summary>
internal sealed partial class FoundationInventoryWorkspace : FoundationInput.IWorkspace, IDisposable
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
            OpenNearby();
        }

        _dirty = true;
        RefreshWindows();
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
        PaneMenu = new InventoryPaneMenu(owner: this, gateway: gateway, root: root, model: _model,
                layout: PaneLayout, popup: PanePopup, send: PaneSend);
    }

    /// <summary>Gets whether the workspace is the camp window's Stash tab.</summary>
    internal bool CampMode => _campHeader is not null;

    internal int VisibleSlotCount => _targets.Count(predicate: region =>
            region.Kind is "equipment" && region.Token == 0);
    internal bool FocusDetailsVisible => _grid?.FocusDetailsVisible == true;
    internal FoundationInventoryArt? Art => _art;
    internal Control? Layer => _layer;
    internal InventoryPaneLayout PaneLayout { get; }
    internal InventoryPanePopup PanePopup { get; }
    internal InventoryPaneSend PaneSend { get; }
    internal FoundationRunReadback? Readback => _readback;
    internal bool Dirty { get => _dirty; set => _dirty = value; }
    internal string OwnerId => _owner;
    internal FoundationRunView? Own => View(scope: "own");
    internal FoundationRunView? External => AuthorizedExternal();
    internal FoundationInventoryGrid? Grid => _grid;
    internal InventoryPaneMenu PaneMenu { get; }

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
        RefreshWindows();
        if (_dirty || _model.Stale(version: InventoryReadback.Version(readback: _readback)))
        {
            Project();
        }
    }

    internal void Release()
    {
        _gateway.RequireThread();
        ResetExternal();
        _model.Reset();
        RemoveLayer();
        _readback = null;
        _requestedOwn = [];
        _requestedExternal = [];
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
        RefreshWindows();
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
        CancelPreview();
        PaneMenu.RemovePopup();
        _movingBag = null;
    }

    internal FoundationRunView? WindowView(long id, bool external)
    {
        long? token = external ? External?.Token : 0;
        return _readback?.Views.FirstOrDefault(predicate: entry =>
                FoundationProtocol.WindowScope(scope: entry.Key, external: external)
                        && entry.Value.Epoch == _epoch && entry.Value.Token == token
                        && entry.Value.Header.GetProperty(propertyName: "ContainerId").GetInt64() == id).Value;
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly Model _model = new();
    private readonly List<InventoryPaneTargetRegion> _targets = [];
    private readonly Dictionary<long, Control> _bagPanels = [];
    private FoundationInventoryArt? _art;
    private FoundationInventoryGrid? _grid;
    private Control? _layer;
    private Control? _content;
    private ColorRect? _preview;
    private Label? _previewGlyph;
    private bool _previewLegal;
    private FoundationRunReadback? _readback;
    private string _owner = "";
    private long _epoch;
    private bool _dirty;
    private InventoryPanePress? _press;
    private (long id, Vector2 offset)? _movingBag;
    private ImmutableArray<long> _requestedOwn = [];
    private ImmutableArray<long> _requestedExternal = [];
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
        _targets.Clear();
        _bagPanels.Clear();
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
                at: new InventoryModelRect(x: 336, y: 464, width: (_model.External ? NearbyLeft : bounds.Width) - 352,
                        height: 46));
        Button? headwear = DrawEquipment();
        DrawStorage();
        DrawExternal();
        DrawBags();
        PaintSlots(item: _model.Drag?.Item);
        RestoreFocus(previous: focused?.ToString(), fallback: CampMode ? close : _nearbyFocus ?? headwear ?? close);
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

        _showNearbyChoices = false;
        _dirty = true;
        if (_selected == FoundationCampInteraction.StashTarget)
        {
            return;
        }

        DepartExternal(keepOpen: true);
        _selecting = FoundationCampInteraction.StashTarget;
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

    private Button? DrawEquipment()
    {
        _gateway.RequireThread();
        if (_content is null || _art is null)
        {
            return null;
        }

        PaneLayout.LabelAt(parent: _content, text: "Equipment",
                at: new InventoryModelRect(x: 16, y: 4, width: 300, height: 36), heading: true);
        var silhouette = new TextureRect
        {
            Texture = _art.Silhouette(),
            Position = new Vector2(x: 120, y: 78),
            Size = new Vector2(x: 80, y: 280),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _content.AddChild(node: silhouette);
        ImmutableArray<InventoryModelItem> equipment = Items(view: Own);
        Font font = _art.Theme.DefaultFont;
        int[] tops = [InventoryPaneLayout.EquipmentTop, InventoryPaneLayout.EquipmentTop];
        Button? first = null;
        for (int index = 0; index < Model.Slots.Length; index++)
        {
            string slot = Model.Slots[index];
            InventoryModelItem? item = equipment.FirstOrDefault(predicate: entry =>
                    StringComparer.Ordinal.Equals(x: entry.Location.Slot, y: slot));
            int column = index < 6 ? 0 : 1;
            InventoryModelRect rect = InventoryPaneLayout.EquipmentFrame(column: column, top: tops[column],
                    wrapped: font.GetStringSize(text: SlotName(slot: slot),
                            fontSize: InventoryPaneLayout.SlotFontSize).X > InventoryPaneLayout.EquipmentWidth - 8);
            tops[column] = rect.Y + rect.Height + 4;
            Button button = DrawSlot(parent: _content, slot: slot, item: item, owner: _owner,
                    kind: "equipment", token: 0, frame: rect);
            first ??= button;
        }

        DrawQuick();
        return first;
    }

    private void DrawStorage()
    {
        _gateway.RequireThread();
        if (_content is null)
        {
            return;
        }

        int width = _model.External ? 416 : PaneLayout.Bounds().Width - 348;
        const int Left = 336;
        if (CampMode)
        {
            _ = PaneLayout.BoundedHeading(parent: _content, text: "Carried storage", left: Left, top: 4,
                    limit: CampWindowChrome.CarriedLimit(stripLeft: _campStripLeft));
        }
        else
        {
            PaneLayout.LabelAt(parent: _content, text: "Carried storage",
                    at: new InventoryModelRect(x: Left, y: 4, width: width, height: 36), heading: true);
        }

        VBoxContainer content = PaneLayout.ScrollFlow(parent: _content, name: "CarriedStorage",
                at: new InventoryModelRect(x: Left, y: 50, width: width, height: 400));
        InventoryModelItem[] storage = [.. Items(view: Own).Where(predicate: item => item.StorageWidth.HasValue)];
        if (storage.Length == 0)
        {
            PaneLayout.TextLine(parent: content,
                    text: "No storage equipped.\nEquip clothing, a belt or a backpack with storage.");
        }

        foreach (InventoryModelItem item in storage)
        {
            AddStorage(parent: content, item: item, external: false, token: 0);
        }
    }

    /// <summary>
    /// Draws one equipment slot. Its title is a mouse-ignored child label, so the button itself carries the slot name:
    /// as its accessible name and ahead of the item details in its tooltip (UI-SPEC accessible names).
    /// </summary>
    private Button DrawSlot(Control parent, string slot, InventoryModelItem? item, string owner, string kind,
            long token, InventoryModelRect frame, ScrollContainer? clip = null)
    {
        _gateway.RequireThread();
        string label = SlotName(slot: slot);
        var button = new Button
        {
            Name = (token > 0 ? "nearby_" : "") + kind + "_" + slot,
            TooltipText = item is null ? label + " empty" : "",
            AccessibilityName = item is null ? label + " empty"
                    : label + " · " + (_art?.Name(item: item) ?? item.Definition),
        };
        PaneLayout.Put(control: button, frame: frame);
        parent.AddChild(node: button);
        var title = new Label
        {
            Name = "Label",
            Text = label,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        title.AddThemeFontSizeOverride(name: "font_size", fontSize: InventoryPaneLayout.SlotFontSize);
        button.AddChild(node: title);
        title.Position = new Vector2(x: 4, y: 2);
        title.Size = new Vector2(x: frame.Width - 8, y: frame.Height - InventoryPaneLayout.SlotIconRegion - 4);
        if (item is null)
        {
            var region = new Rect2(x: 4, y: frame.Height - InventoryPaneLayout.SlotIconRegion, width: frame.Width - 8,
                    height: 24);
            button.AddChild(node: new TextureRect
            {
                Name = "Icon",
                Position = region.Position,
                Size = region.Size,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
            var marker = new Label
            {
                Name = "Empty",
                Text = "Empty",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            button.AddChild(node: marker);
            marker.Position = region.Position;
            marker.Size = region.Size;
        }
        else
        {
            _grid?.Decorate(button: button, item: item, equipment: true);
            button.TooltipText = button.TooltipText.Length > 0 ? label + "\n" + button.TooltipText : label;
            button.GuiInput += input => ItemInput(button: button, item: item, external: token > 0,
                    token: token, input: input);
        }

        _targets.Add(item: new InventoryPaneTargetRegion(control: button, clip: clip, grid: null, slot: slot,
                owner: owner, kind: kind, occupied: item, token: token, quick: null));
        return button;
    }

    private void DrawQuick()
    {
        _gateway.RequireThread();
        if (_content is null)
        {
            return;
        }

        JsonElement? header = Own?.Header;
        for (int slot = 1; slot <= 4; slot++)
        {
            int number = slot;
            JsonElement reference = header is { } data ? data.GetProperty(propertyName: "Quick").EnumerateArray()
                    .FirstOrDefault(predicate: row => row.GetProperty(propertyName: "Slot").GetInt32() == number)
                    : default;
            string title = number.ToString(provider: CultureInfo.InvariantCulture);
            var button = new Button
            {
                Name = "Quick_" + title,
                Text = title,
                TooltipText = reference.ValueKind == JsonValueKind.Object
                        ? "Slot " + title + " assigned" : "Slot " + title + " empty. Drag carried food here.",
            };
            PaneLayout.Put(control: button, frame: new InventoryModelRect(x: 16 + (slot - 1) * 58, y: 464,
                    width: 52, height: 46));
            _content.AddChild(node: button);
            _targets.Add(item: new InventoryPaneTargetRegion(control: button, clip: null, grid: null, slot: null,
                    owner: "", kind: "", occupied: null, token: 0, quick: slot));
        }
    }

    private void AddStorage(VBoxContainer parent, InventoryModelItem item, bool external, long token)
    {
        _gateway.RequireThread();
        FoundationRunView? view = WindowView(id: item.Id, external: external);
        PaneLayout.TextLine(parent: parent, text: _art?.Name(item: item) ?? item.Definition);
        if (view is null)
        {
            bool requested = DesiredWindows(root: external ? External : Own, external: external)
                    .Contains(item: item.Id);
            PaneLayout.TextLine(parent: parent,
                    text: requested ? "Opening inventory…" : "Close a bag to see this inventory.");
            return;
        }

        AddBoard(parent: parent, grid: Board(view: view, container: item, token: token, ancestors: [item.Id]),
                external: external);
    }

    private void AddBoard(VBoxContainer parent, InventoryModelGrid grid, bool external,
            ImmutableArray<(int x, int y)> highlights = default)
    {
        _gateway.RequireThread();
        if (_grid is null)
        {
            return;
        }

        Control board = _grid.Add(parent: parent, grid: grid, highlights: highlights,
                itemInput: (button, item, input) => ItemInput(button: button, item: item, external: external,
                        token: grid.Token, input: input));
        _targets.Add(item: new InventoryPaneTargetRegion(control: board, clip: parent.GetParent() as ScrollContainer,
                grid: grid, slot: null, owner: "", kind: "", occupied: null, token: grid.Token, quick: null));
    }

    private void DrawBags()
    {
        _gateway.RequireThread();
        if (_layer is null)
        {
            return;
        }

        foreach (InventoryModelWindow window in _model.Windows)
        {
            DrawBag(window: window);
        }
    }

    private void DrawBag(InventoryModelWindow window)
    {
        _gateway.RequireThread();
        if (_content is null || _layer is null)
        {
            return;
        }

        InventoryModelRect frame = InventoryPaneLayout.Local(frame: window.Frame, origin: PaneLayout.Bounds());
        Control panel = PaneLayout.Surface(parent: _content, name: "Bag_" + window.Item.Id.ToString(
                provider: CultureInfo.InvariantCulture), frame: frame, opacity: 0.88f);
        panel.ZIndex = 2;
        _bagPanels[window.Item.Id] = panel;
        string title = _art?.Name(item: window.Item) ?? window.Item.Definition;
        var grip = new Button { Name = "MoveBag", Text = title, TooltipText = "Move " + title };
        PaneLayout.Put(control: grip, frame: new InventoryModelRect(x: 8, y: 4, width: frame.Width - 98, height: 38));
        panel.AddChild(node: grip);
        grip.GuiInput += input => Grip(window: window, input: input);
        Button close = PaneLayout.ButtonAt(parent: panel, name: "CloseBag_" + window.Item.Id.ToString(
                provider: CultureInfo.InvariantCulture), text: "Close bag",
                at: new InventoryModelRect(x: frame.Width - 88, y: 4, width: 82, height: 38),
                action: () => CloseBag(id: window.Item.Id));
        float closeLeft = frame.Width - 8 - Math.Max(val1: close.Size.X, val2: close.GetCombinedMinimumSize().X);
        grip.Size = new Vector2(x: closeLeft - InventoryPaneLayout.RowGap - 8, y: grip.Size.Y);
        PaneLayout.Flow(left: 8, top: 4, height: 40, controls: [grip]);
        PaneLayout.Flow(left: closeLeft, top: 4, height: 40, controls: [close]);
        ImmutableArray<long> ancestors = Ancestors(window: window);
        PaneLayout.LabelAt(parent: panel, text: (window.External ? "Nearby" : "Carried") + " / " + title + " · Depth "
                + ancestors.Length.ToString(provider: CultureInfo.InvariantCulture),
                at: new InventoryModelRect(x: 12, y: 46, width: frame.Width - 24, height: 28));
        VBoxContainer content = PaneLayout.ScrollFlow(parent: panel, name: "BagStorage",
                at: new InventoryModelRect(x: 12, y: 76, width: frame.Width - 24, height: frame.Height - 88));
        if (WindowView(id: window.Item.Id, external: window.External) is { } view)
        {
            AddBoard(parent: content, grid: Board(view: view, container: window.Item, token: view.Token,
                    ancestors: ancestors), external: window.External);
            if (view.Rows.IsEmpty)
            {
                PaneLayout.TextLine(parent: content, text: "Empty container");
            }
        }
        else
        {
            PaneLayout.TextLine(parent: content, text: "Opening inventory…");
        }
    }

    private void RefreshWindows()
    {
        if (!_model.Open || PaneSend.Pending.HasValue || _coordinator() is not { } coordinator)
        {
            return;
        }

        ImmutableArray<long> own = DesiredWindows(root: Own, external: false);
        ImmutableArray<long> external = _model.External ? DesiredWindows(root: External, external: true) : [];
        if ((!own.SequenceEqual(second: _requestedOwn) || !external.SequenceEqual(second: _requestedExternal))
                && coordinator.RequestRunWorkspace(own: own, external: external))
        {
            _requestedOwn = own;
            _requestedExternal = external;
        }
    }

    private ImmutableArray<long> DesiredWindows(FoundationRunView? root, bool external)
    {
        IEnumerable<long> equipped = Items(view: root).Where(predicate: item => item.StorageWidth.HasValue
                && item.Location.Kind is "equipment" or "corpse").Select(selector: item => item.Id);
        return _model.RequestedWindows(external: external, equipped: equipped);
    }

    private FoundationRunView? View(string scope)
    {
        return _readback?.Views.TryGetValue(key: scope, value: out FoundationRunView? view) == true
                && view.Epoch == _epoch ? view : null;
    }

    private static ImmutableArray<InventoryModelItem> Items(FoundationRunView? view)
    {
        return view is null ? [] : [.. view.Rows.Select(selector: InventoryReadback.ReadItem)];
    }

    private static InventoryModelGrid Board(FoundationRunView view, InventoryModelItem? container, long token,
            ImmutableArray<long> ancestors)
    {
        return new InventoryModelGrid(kind: container is null ? "stash" : "container",
                id: container?.Id ?? view.Header.GetProperty(propertyName: "Page").GetInt32() - 1,
                width: view.Header.GetProperty(propertyName: "Width").GetInt32(),
                height: view.Header.GetProperty(propertyName: "Height").GetInt32(), container: container,
                token: token, items: Items(view: view), ancestors: ancestors);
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

    private static string SlotName(string slot)
    {
        return slot switch
        {
            "body-armor" => "Body armor",
            "torso-clothing" => "Torso clothing",
            "left-hand" => "Left hand",
            "right-hand" => "Right hand",
            _ => char.ToUpperInvariant(c: slot[0]) + slot[1..],
        };
    }
}
