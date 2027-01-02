using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The equipment and carried storage of the inventory workspace: the equipment slots around the survivor, the four
/// quick slots, the carried storage with its bag boards, and the slot and board builders that the nearby pane and the
/// bag windows share.
/// </summary>
internal sealed class InventoryPaneStorage
{
    internal InventoryPaneStorage(FoundationInventoryWorkspace owner, MainThreadGateway gateway,
            InventoryPaneLayout layout, InventoryPanePointer pointer, InventoryPaneBags bags)
    {
        _owner = owner;
        _gateway = gateway;
        _layout = layout;
        _pointer = pointer;
        _bags = bags;
    }

    internal Button? DrawEquipment()
    {
        _gateway.RequireThread();
        if (_owner.Content is null || _owner.Art is null)
        {
            return null;
        }

        InventoryScreenFrames frames = _owner.PaneScreen.Frames;
        _owner.PaneScreen.Heading(parent: _owner.Content, panel: frames.Equipment, name: "Equipment",
                title: _owner.PaneScreen.PlayerName(), note: _layout.Texts.Text(id: "inventory.equipment.title"));
        InventoryModelRect figure = frames.Figure;
        ImmutableArray<InventoryModelItem> equipment = Items(view: _owner.Own);
        _owner.Content.AddChild(node: _owner.Art.Figure.Build(position: new Vector2(x: figure.X, y: figure.Y),
                size: new Vector2(x: figure.Width, y: figure.Height),
                worn: FoundationEquipmentProjection.Worn(equipment: equipment)));
        Button? first = null;
        foreach (string slot in FoundationInventoryInteraction.Slots)
        {
            InventoryModelItem? item = equipment.FirstOrDefault(predicate: entry =>
                    StringComparer.Ordinal.Equals(x: entry.Location.Slot, y: slot));
            Button button = DrawSlot(parent: _owner.Content, slot: slot, item: item, owner: _owner.OwnerId,
                    kind: "equipment", token: 0, frame: frames.Slot(slot: slot));
            first ??= button;
        }

        DrawQuick();
        return first;
    }

    internal void DrawStorage()
    {
        _gateway.RequireThread();
        if (_owner.Content is null)
        {
            return;
        }

        InventoryScreenFrames frames = _owner.PaneScreen.Frames;
        InventoryModelItem[] storage = [.. Items(view: _owner.Own)
                .Where(predicate: item => item.StorageWidth.HasValue)];
        _owner.PaneScreen.Heading(parent: _owner.Content, panel: frames.Carried, name: "Carried",
                title: _layout.Texts.Text(id: "inventory.carried.title"), note: _layout.Texts.Format(
                        id: "inventory.carried.count",
                        arguments: CampCopyArgument.Integer(name: "count", value: storage.Length)));
        VBoxContainer content = _owner.PaneScroll.Add(parent: _owner.Content, name: "CarriedStorage",
                at: frames.CarriedArea, view: "own");
        if (storage.Length == 0)
        {
            _layout.TextLine(parent: content, text: _layout.Texts.Text(id: "inventory.carried.none"));
        }

        AddStorages(parent: content, storages: storage, external: false, token: 0);
    }

    /// <summary>
    /// Draws one equipment slot. Its title is a mouse-ignored child label, so the button itself carries the slot name:
    /// as its accessible name and ahead of the item details in its tooltip (UI-SPEC accessible names).
    /// </summary>
    internal Button DrawSlot(Control parent, string slot, InventoryModelItem? item, string owner, string kind,
            long token, InventoryModelRect frame, ScrollContainer? clip = null)
    {
        _gateway.RequireThread();
        string label = _layout.Texts.Slot(slot: slot);
        string empty = _layout.Texts.Format(id: "inventory.slot.empty",
                arguments: CampCopyArgument.Label(name: "label", value: label));
        Button button = item is null ? new Button() : new InventoryPaneItemButton { Slot = label };
        button.Name = (token > 0 ? "nearby_" : "") + kind + "_" + slot;
        button.TooltipText = item is null ? empty : "";
        button.AccessibilityName = item is null ? empty : _layout.Texts.Format(id: "inventory.slot.filled",
                arguments: [CampCopyArgument.Label(name: "label", value: label), CampCopyArgument.Label(name: "name",
                        value: _layout.Texts.Name(definition: item.Definition))]);
        _layout.Put(control: button, frame: frame);
        parent.AddChild(node: button);
        SlotText(slot: button, name: "Label", text: label,
                at: new InventoryModelRect(x: 6, y: 3, width: frame.Width - 12, height: 14),
                color: StylePalette.TextQuiet, alignment: HorizontalAlignment.Left);
        _owner.Grid?.FillSlot(button: button, item: item);
        if (item is null)
        {
            SlotText(slot: button, name: "Empty", text: _layout.Texts.Text(id: "inventory.slot.none"),
                    at: frame with { X = 0, Y = 0 }, color: StylePalette.TextDisabled,
                    alignment: HorizontalAlignment.Center);
        }
        else
        {
            button.TooltipText = label + "\n" + button.TooltipText;
            button.GuiInput += input => _pointer.ItemInput(button: button, item: item, external: token > 0,
                    token: token, input: input);
            if (item.MaximumCondition > 0 && item.Condition <= 0)
            {
                SlotText(slot: button, name: "Broken", text: _layout.Texts.Text(id: "inventory.slot.broken"),
                        at: new InventoryModelRect(x: 4, y: frame.Height - 21, width: frame.Width - 8, height: 14),
                        color: StylePalette.Bad, alignment: HorizontalAlignment.Center);
            }
        }

        _pointer.Targets.Add(item: new InventoryPaneTargetRegion(control: button, clip: clip, grid: null, slot: slot,
                owner: owner, kind: kind, occupied: item, token: token, quick: null));
        return button;
    }

    /// <summary>
    /// Adds the storages of equipped items side by side to a scroll area. A storage that does not fit into the row
    /// starts a new one.
    /// </summary>
    internal void AddStorages(VBoxContainer parent, IReadOnlyCollection<InventoryModelItem> storages, bool external,
            long token)
    {
        _gateway.RequireThread();
        if (storages.Count == 0)
        {
            return;
        }

        var flow = new HFlowContainer { Name = "Storages" };
        flow.AddThemeConstantOverride(name: "h_separation", constant: 32);
        flow.AddThemeConstantOverride(name: "v_separation", constant: 12);
        parent.AddChild(node: flow);
        foreach (InventoryModelItem item in storages)
        {
            AddStorage(parent: flow, item: item, external: external, token: token,
                    clip: parent.GetParent() as ScrollContainer);
        }
    }

    /// <summary>
    /// Adds a storage grid. A drop hits it only inside <paramref name="clip"/>, the scroll area around it, so a part
    /// that is scrolled away takes no item.
    /// </summary>
    internal Control? AddBoard(Control parent, InventoryModelGrid grid, bool external, ScrollContainer? clip,
            ImmutableArray<(int x, int y)> highlights = default)
    {
        _gateway.RequireThread();
        if (_owner.Grid is null)
        {
            return null;
        }

        Control board = _owner.Grid.Add(parent: parent, grid: grid, highlights: highlights,
                itemInput: (button, item, input) => _pointer.ItemInput(button: button, item: item,
                        external: external, token: grid.Token, input: input));
        _pointer.Targets.Add(item: new InventoryPaneTargetRegion(control: board, clip: clip, grid: grid, slot: null,
                owner: "", kind: "", occupied: null, token: grid.Token, quick: null));
        return board;
    }

    /// <summary>
    /// Shows a new count of the quick food at once. The workspace is not drawn again when only the status changes.
    /// </summary>
    internal void UpdateQuick()
    {
        _gateway.RequireThread();
        FoundationRunView? status = _owner.View(scope: "status");
        if (_owner.Content is not null && status is not null && !ReferenceEquals(objA: status, objB: _status))
        {
            FillQuick(status: status, changed: true);
        }
    }

    internal static ImmutableArray<InventoryModelItem> Items(FoundationRunView? view)
    {
        return view is null ? [] : [.. view.Rows.Select(selector: InventoryReadback.ReadItem)];
    }

    internal static InventoryModelGrid Board(FoundationRunView view, InventoryModelItem? container, long token,
            ImmutableArray<long> ancestors)
    {
        return new InventoryModelGrid(kind: container is null ? "stash" : "container",
                id: container?.Id ?? view.Header.GetProperty(propertyName: "Page").GetInt32() - 1,
                width: view.Header.GetProperty(propertyName: "Width").GetInt32(),
                height: view.Header.GetProperty(propertyName: "Height").GetInt32(), container: container,
                token: token, items: Items(view: view), ancestors: ancestors);
    }

    /// <summary>The least width of a storage block whose cells are not shown yet, for the line that says why.</summary>
    private const int MessageWidth = 160;

    /// <summary>The part of a scroll area that its bar needs.</summary>
    private const int BarRoom = 12;

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly InventoryPaneLayout _layout;
    private readonly InventoryPanePointer _pointer;
    private readonly InventoryPaneBags _bags;
    private readonly Button?[] _quick = new Button?[4];
    private readonly HudStateItem?[] _quickFood = new HudStateItem?[4];
    private FoundationRunView? _status;

    /// <summary>
    /// Adds one storage: its name and used cells, and below them its grid or the reason why it is closed.
    /// </summary>
    private void AddStorage(Container parent, InventoryModelItem item, bool external, long token, ScrollContainer? clip)
    {
        _gateway.RequireThread();
        FoundationRunView? view = _bags.WindowView(id: item.Id, external: external);
        InventoryModelGrid? grid = view is null ? null
                : Board(view: view, container: item, token: token, ancestors: [item.Id]);
        var block = new VBoxContainer
        {
            Name = "Storage_" + item.Id.ToString(provider: CultureInfo.InvariantCulture),
        };
        block.AddThemeConstantOverride(name: "separation", constant: 4);
        parent.AddChild(node: block);
        AddStorageTitle(block: block, name: _layout.Texts.Name(definition: item.Definition),
                used: grid is null ? "" : InventoryItemLabels.Used(grid: grid), room: clip?.Size.X ?? 0);
        if (grid is not null)
        {
            _ = AddBoard(parent: block, grid: grid, external: external, clip: clip);
            return;
        }

        bool requested = _bags.DesiredWindows(root: external ? _owner.External : _owner.Own, external: external)
                .Contains(item: item.Id);
        Label reason = _layout.TextLine(parent: block, text: "");
        reason.CustomMinimumSize = new Vector2(x: MessageWidth, y: 0);
        reason.Text = _layout.Texts.Text(id: requested ? "inventory.opening" : "inventory.bag.limit");
    }

    /// <summary>
    /// Adds the title row of a storage: its name at the left, the used and all cells at the right. A name that is
    /// longer than the scroll area ends with an ellipsis.
    /// </summary>
    private void AddStorageTitle(VBoxContainer block, string name, string used, float room)
    {
        _gateway.RequireThread();
        const int Height = 20;
        var row = new HBoxContainer { Name = "Title", CustomMinimumSize = new Vector2(x: 0, y: Height) };
        block.AddChild(node: row);
        Label title = _layout.Caption(parent: row, text: name, height: Height);
        title.Name = "Name";
        title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        if (used.Length > 0)
        {
            Label cells = _layout.Caption(parent: row, text: used, height: Height);
            cells.Name = "Used";
            cells.ThemeTypeVariation = "QuietLabel";
        }

        float most = room - BarRoom;
        float beside = row.GetCombinedMinimumSize().X - title.GetCombinedMinimumSize().X;
        if (room > 0 && row.GetCombinedMinimumSize().X > most)
        {
            title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            title.CustomMinimumSize = new Vector2(x: Math.Max(val1: 0, val2: most - beside), y: Height);
        }
    }

    private void DrawQuick()
    {
        _gateway.RequireThread();
        if (_owner.Content is null)
        {
            return;
        }

        Label label = _layout.Caption(parent: _owner.Content, text: _layout.Texts.Text(id: "inventory.quick.title"),
                height: 0);
        label.Name = "QuickLabel";
        label.ThemeTypeVariation = "QuietLabel";
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _layout.Put(control: label, frame: _owner.PaneScreen.Frames.QuickLabel);
        JsonElement? header = _owner.Own?.Header;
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
                AccessibilityName = title,
                TooltipText = _layout.Texts.Format(id: reference.ValueKind == JsonValueKind.Object
                        ? "inventory.quick.assigned" : "inventory.quick.empty",
                        arguments: CampCopyArgument.Integer(name: "number", value: slot)),
            };
            _layout.Put(control: button, frame: _owner.PaneScreen.Frames.QuickSlot(number: slot));
            _owner.Content.AddChild(node: button);
            _quick[slot - 1] = button;
            _pointer.Targets.Add(item: new InventoryPaneTargetRegion(control: button, clip: null, grid: null,
                    slot: null, owner: "", kind: "", occupied: null, token: 0, quick: slot));
        }

        FillQuick(status: _owner.View(scope: "status"), changed: false);
    }

    /// <summary>
    /// Fills the quick slots with the food of the live status, the same values the HUD shows, or only those whose food
    /// or count <paramref name="changed"/> since they were filled.
    /// </summary>
    private void FillQuick(FoundationRunView? status, bool changed)
    {
        _gateway.RequireThread();
        _status = status;
        ImmutableArray<HudStateItem?> food = status is null ? [] : FoundationHudState.Read(view: status,
                survivor: _owner.OwnerId, generation: _owner.Epoch)?.Food ?? [];
        for (int index = 0; index < _quick.Length; index++)
        {
            HudStateItem? item = index < food.Length ? food[index] : null;
            if (_quick[index] is { } button && (!changed || item != _quickFood[index]))
            {
                _quickFood[index] = item;
                _owner.Grid?.FillQuick(button: button, number: index + 1, food: item);
            }
        }
    }

    /// <summary>
    /// Adds a small text to an equipment slot. A text that is too long for the slot is cut. It is a label, not a
    /// drawing, because the slot is read by its labels.
    /// </summary>
    private void SlotText(Button slot, string name, string text, InventoryModelRect at, Color color,
            HorizontalAlignment alignment)
    {
        _gateway.RequireThread();
        var label = new Label
        {
            Name = name,
            Text = text,
            HorizontalAlignment = alignment,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        label.AddThemeFontSizeOverride(name: "font_size", fontSize: InventoryPaneTiles.SmallText);
        label.AddThemeColorOverride(name: "font_color", color: color);
        label.AddThemeColorOverride(name: "font_outline_color", color: StylePalette.EmptySlot);
        label.AddThemeConstantOverride(name: "outline_size", constant: 3);
        slot.AddChild(node: label);
        _layout.Put(control: label, frame: at);
    }
}
