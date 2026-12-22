using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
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
                title: _owner.PaneScreen.PlayerName(), note: "Equipment");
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
                title: "Carried storage", note: InventoryPaneTarget.Count(value: storage.Length)
                        + (storage.Length == 1 ? " storage" : " storages"));
        VBoxContainer content = _layout.ScrollFlow(parent: _owner.Content, name: "CarriedStorage",
                at: frames.CarriedArea);
        if (storage.Length == 0)
        {
            _layout.TextLine(parent: content,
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
    internal Button DrawSlot(Control parent, string slot, InventoryModelItem? item, string owner, string kind,
            long token, InventoryModelRect frame, ScrollContainer? clip = null)
    {
        _gateway.RequireThread();
        string label = SlotName(slot: slot);
        var button = new Button
        {
            Name = (token > 0 ? "nearby_" : "") + kind + "_" + slot,
            TooltipText = item is null ? label + " empty" : "",
            AccessibilityName = item is null ? label + " empty"
                    : label + " · " + (_owner.Art?.Name(item: item) ?? item.Definition),
        };
        _layout.Put(control: button, frame: frame);
        parent.AddChild(node: button);
        SlotText(slot: button, name: "Label", text: label,
                at: new InventoryModelRect(x: 6, y: 3, width: frame.Width - 12, height: 14),
                color: StylePalette.TextQuiet, alignment: HorizontalAlignment.Left);
        _owner.Grid?.FillSlot(button: button, item: item);
        if (item is null)
        {
            SlotText(slot: button, name: "Empty", text: "Empty", at: frame with { X = 0, Y = 0 },
                    color: StylePalette.TextDisabled, alignment: HorizontalAlignment.Center);
        }
        else
        {
            button.TooltipText = label + "\n" + button.TooltipText;
            button.GuiInput += input => _pointer.ItemInput(button: button, item: item, external: token > 0,
                    token: token, input: input);
            if (item.MaximumCondition > 0 && item.Condition <= 0)
            {
                SlotText(slot: button, name: "Broken", text: "× Broken",
                        at: new InventoryModelRect(x: 4, y: frame.Height - 21, width: frame.Width - 8, height: 14),
                        color: StylePalette.Bad, alignment: HorizontalAlignment.Center);
            }
        }

        _pointer.Targets.Add(item: new InventoryPaneTargetRegion(control: button, clip: clip, grid: null, slot: slot,
                owner: owner, kind: kind, occupied: item, token: token, quick: null));
        return button;
    }

    internal void AddStorage(VBoxContainer parent, InventoryModelItem item, bool external, long token)
    {
        _gateway.RequireThread();
        FoundationRunView? view = _bags.WindowView(id: item.Id, external: external);
        _layout.TextLine(parent: parent, text: _owner.Art?.Name(item: item) ?? item.Definition);
        if (view is null)
        {
            bool requested = _bags.DesiredWindows(root: external ? _owner.External : _owner.Own, external: external)
                    .Contains(item: item.Id);
            _layout.TextLine(parent: parent,
                    text: requested ? "Opening inventory…" : "Close a bag to see this inventory.");
            return;
        }

        AddBoard(parent: parent, grid: Board(view: view, container: item, token: token, ancestors: [item.Id]),
                external: external);
    }

    internal void AddBoard(VBoxContainer parent, InventoryModelGrid grid, bool external,
            ImmutableArray<(int x, int y)> highlights = default)
    {
        _gateway.RequireThread();
        if (_owner.Grid is null)
        {
            return;
        }

        Control board = _owner.Grid.Add(parent: parent, grid: grid, highlights: highlights,
                itemInput: (button, item, input) => _pointer.ItemInput(button: button, item: item,
                        external: external, token: grid.Token, input: input));
        _pointer.Targets.Add(item: new InventoryPaneTargetRegion(control: board,
                clip: parent.GetParent() as ScrollContainer, grid: grid, slot: null, owner: "", kind: "",
                occupied: null, token: grid.Token, quick: null));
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

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly InventoryPaneLayout _layout;
    private readonly InventoryPanePointer _pointer;
    private readonly InventoryPaneBags _bags;
    private readonly Button?[] _quick = new Button?[4];
    private readonly HudStateItem?[] _quickFood = new HudStateItem?[4];
    private FoundationRunView? _status;

    private void DrawQuick()
    {
        _gateway.RequireThread();
        if (_owner.Content is null)
        {
            return;
        }

        Label label = _layout.Caption(parent: _owner.Content, text: "Quick", height: 0);
        label.Name = "QuickLabel";
        label.ThemeTypeVariation = "QuietLabel";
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
                TooltipText = reference.ValueKind == JsonValueKind.Object
                        ? "Slot " + title + " assigned" : "Slot " + title + " empty. Drag carried food here.",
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
    /// Adds a small text to an equipment slot. It is a label, not a drawing, because the slot is read by its labels.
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
        };
        label.AddThemeFontSizeOverride(name: "font_size", fontSize: InventoryPaneTiles.SmallText);
        label.AddThemeColorOverride(name: "font_color", color: color);
        label.AddThemeColorOverride(name: "font_outline_color", color: StylePalette.EmptySlot);
        label.AddThemeConstantOverride(name: "outline_size", constant: 3);
        slot.AddChild(node: label);
        _layout.Put(control: label, frame: at);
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
