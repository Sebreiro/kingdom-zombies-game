using System;
using System.Collections.Immutable;
using System.Globalization;
using Godot;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Renders the same cell and item controls in carried, stash and nested windows, and gives equipment slots, item rows
/// and quick slots their icon and their details. How they look is decided by <see cref="InventoryPaneTiles"/>.
/// </summary>
internal sealed class FoundationInventoryGrid
{
    internal FoundationInventoryGrid(MainThreadGateway gateway, FoundationInventoryArt art)
    {
        _gateway = gateway;
        _art = art;
        _tiles = new InventoryPaneTiles(gateway: gateway, theme: art.Theme);
        _details = new InventoryPaneDetails(gateway: gateway, theme: art.Theme);
    }

    internal bool FocusDetailsVisible => _focusedDetails is not null;

    internal Control Add(Control parent, InventoryModelGrid grid,
            ImmutableArray<(int x, int y)> highlights,
            Action<Button, InventoryModelItem, InputEvent> itemInput)
    {
        _gateway.RequireThread();
        var board = new Control
        {
            Name = "ItemCells",
            CustomMinimumSize = new Vector2(x: grid.Width * Pitch, y: grid.Height * Pitch),
            MouseFilter = Control.MouseFilterEnum.Pass,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
        };
        parent.AddChild(node: board);
        board.Draw += () => DrawCells(board: board, width: grid.Width, height: grid.Height);
        foreach (InventoryModelItem item in grid.Items)
        {
            InventoryModelRect at = item.Location.Area;
            var button = new InventoryPaneItemButton
            {
                Name = "Item_" + item.Id.ToString(provider: CultureInfo.InvariantCulture),
                Position = new Vector2(x: at.X * Pitch, y: at.Y * Pitch),
                Size = new Vector2(x: at.Width * Pitch, y: at.Height * Pitch),
            };
            board.AddChild(node: button);
            Decorate(button: button, item: item, icon: InventoryPaneTiles.CellIcon(size: button.Size),
                    turned: item.Location.Rotated);
            _tiles.PaintCell(button: button, item: item);
            button.GuiInput += value => itemInput(arg1: button, arg2: item, arg3: value);
        }

        if (!highlights.IsDefaultOrEmpty)
        {
            AddHighlights(board: board, cells: highlights);
        }

        return board;
    }

    /// <summary>
    /// Fills an equipment slot. A long item in a hand lies on its side, because the slot is wide and low. An empty slot
    /// keeps an icon without a picture.
    /// </summary>
    internal void FillSlot(Button button, InventoryModelItem? item)
    {
        _gateway.RequireThread();
        Rect2 icon = InventoryPaneTiles.SlotIcon(size: button.Size);
        if (item is null)
        {
            AddIcon(button: button, texture: null, region: icon);
        }
        else
        {
            bool turned = item.Location.Slot is "left-hand" or "right-hand"
                    && _art.Icon(item: item) is { } picture && picture.GetHeight() > picture.GetWidth();
            Decorate(button: button, item: item, icon: icon, turned: turned);
        }

        _tiles.PaintSlot(button: button, item: item);
    }

    /// <summary>Fills a row that shows one item on the ground.</summary>
    internal void FillRow(Button button, InventoryModelItem item)
    {
        _gateway.RequireThread();
        Decorate(button: button, item: item, icon: InventoryPaneTiles.RowIcon(size: button.Size), turned: false);
        _tiles.PaintRow(button: button, item: item);
    }

    /// <summary>Fills a quick slot anew, with the food that is assigned to it or with its number alone.</summary>
    internal void FillQuick(Button button, int number, HudStateItem? food)
    {
        _gateway.RequireThread();
        foreach (Node child in button.GetChildren())
        {
            button.RemoveChild(node: child);
            child.QueueFree();
        }

        if (food is not null)
        {
            AddIcon(button: button, texture: _art.Icon(definition: food.Definition, icon: food.Icon),
                    region: InventoryPaneTiles.QuickIcon(size: button.Size));
        }

        _tiles.PaintQuick(button: button, number: number, definition: food?.Definition,
                quantity: food?.Quantity ?? 0);
    }

    /// <summary>
    /// Gets the details of an item as text, the full name first and then one fact per line. The tooltip and the focus
    /// details show these lines as rows.
    /// </summary>
    internal string Details(InventoryModelItem item)
    {
        string result = _art.Name(item: item) + "\nWeight " + Exact(value: item.Weight * item.Quantity) + " kg";
        if (item.MaxStack > 1)
        {
            result += "\nQuantity " + item.Quantity.ToString(provider: CultureInfo.InvariantCulture)
                    + " / " + item.MaxStack.ToString(provider: CultureInfo.InvariantCulture);
        }
        if (item.Condition is { } condition && item.MaximumCondition is { } maximum)
        {
            result += "\nCondition " + Exact(value: condition) + " / " + Exact(value: maximum)
                    + (condition == 0 ? "\nBroken" : "");
        }
        if (item.StorageWidth is { } width && item.StorageHeight is { } height)
        {
            result += "\nStorage " + width.ToString(provider: CultureInfo.InvariantCulture) + " × "
                    + height.ToString(provider: CultureInfo.InvariantCulture);
        }

        return result;
    }

    /// <summary>
    /// Places the details beside the focused item, on the left side when there is no room on the right, and inside the
    /// area of the panels. A scroll area calls this when it has moved its items.
    /// </summary>
    internal void PlaceFocusDetails()
    {
        _gateway.RequireThread();
        if (_focusedDetails is not { } panel || _focusedItem is not { } button)
        {
            return;
        }

        const float Gap = 10;
        Rect2 item = button.GetGlobalRect();
        Vector2 size = panel.Size;
        Vector2 viewport = panel.GetViewportRect().Size;
        InventoryModelRect limit = new InventoryScreenFrames(width: (int)viewport.X, height: (int)viewport.Y,
                external: false).WindowLimit;
        float left = item.End.X + Gap + size.X <= limit.X + limit.Width ? item.End.X + Gap
                : item.Position.X - Gap - size.X;
        panel.Position = new Vector2(x: Math.Clamp(value: left, min: limit.X,
                max: Math.Max(val1: limit.X, val2: limit.X + limit.Width - size.X)),
                y: Math.Clamp(value: item.Position.Y, min: limit.Y,
                        max: Math.Max(val1: limit.Y, val2: limit.Y + limit.Height - size.Y)));
    }

    internal void HideFocusDetails()
    {
        _gateway.RequireThread();
        if (_focusedDetails is not null)
        {
            _focusedDetails.GetParent()?.RemoveChild(node: _focusedDetails);
            _focusedDetails.QueueFree();
        }

        _focusedDetails = null;
        _focusedItem = null;
    }

    private const int Pitch = InventoryScreenFrames.Pitch;

    private static readonly Color _brokenIcon = new(r: 0.5f, g: 0.5f, b: 0.5f);

    private readonly MainThreadGateway _gateway;
    private readonly FoundationInventoryArt _art;
    private readonly InventoryPaneTiles _tiles;
    private readonly InventoryPaneDetails _details;
    private Panel? _focusedDetails;
    private Button? _focusedItem;

    private void Decorate(Button button, InventoryModelItem item, Rect2 icon, bool turned)
    {
        _gateway.RequireThread();
        button.TooltipText = Details(item: item);
        if (button is InventoryPaneItemButton tile)
        {
            tile.Details = _details;
        }

        button.FocusEntered += () => ShowFocusDetails(button: button);
        button.FocusExited += () => ClearFocusDetails(button: button);
        button.MouseEntered += () => ClearFocusDetails(button: button);
        AddIcon(button: button, texture: _art.Icon(item: item), region: icon, turned: turned,
                broken: item.MaximumCondition > 0 && item.Condition <= 0);
    }

    /// <summary>Adds the picture of an item, centred in its region and turned on its side if asked.</summary>
    private void AddIcon(Button button, Texture2D? texture, Rect2 region, bool turned = false, bool broken = false)
    {
        _gateway.RequireThread();
        Vector2 size = turned ? new Vector2(x: region.Size.Y, y: region.Size.X) : region.Size;
        button.AddChild(node: new TextureRect
        {
            Name = "Icon",
            Texture = texture,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = region.GetCenter() - (size / 2),
            Size = size,
            PivotOffset = size / 2,
            RotationDegrees = turned ? 90 : 0,
            SelfModulate = broken ? _brokenIcon : Colors.White,
        });
    }

    private void ClearFocusDetails(Button button)
    {
        if (ReferenceEquals(objA: _focusedItem, objB: button))
        {
            HideFocusDetails();
        }
    }

    /// <summary>
    /// Shows the details of a focused item beside it. The mouse shows the same details as a tooltip.
    /// </summary>
    private void ShowFocusDetails(Button button)
    {
        _gateway.RequireThread();
        HideFocusDetails();
        if (button.GetGlobalRect().HasPoint(point: button.GetGlobalMousePosition())
                || button.FindParent(pattern: "InventoryWorkspace") is not Control layer)
        {
            return;
        }

        StyleBox box = _art.Theme.GetStylebox(name: "panel", themeType: "TooltipPanel");
        Control content = _details.Build(text: button.TooltipText,
                slot: (button as InventoryPaneItemButton)?.Slot ?? "");
        var panel = new Panel
        {
            Name = "FocusedItemDetails",
            Size = content.Size + box.GetMinimumSize(),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = InventoryLayers.FocusDetails,
        };
        panel.AddThemeStyleboxOverride(name: "panel", stylebox: box);
        content.Position = box.GetOffset();
        layer.AddChild(node: panel);
        panel.AddChild(node: content);
        _focusedItem = button;
        _focusedDetails = panel;
        PlaceFocusDetails();
    }

    private void AddHighlights(Control board, ImmutableArray<(int x, int y)> cells)
    {
        _gateway.RequireThread();
        var overlay = new Control { Name = "ChangedCells", MouseFilter = Control.MouseFilterEnum.Ignore };
        board.AddChild(node: overlay);
        overlay.Draw += () => DrawHighlights(overlay: overlay, cells: cells);
    }

    private void DrawHighlights(Control overlay, ImmutableArray<(int x, int y)> cells)
    {
        _gateway.RequireThread();
        foreach ((int x, int y) in cells)
        {
            overlay.DrawRect(rect: new Rect2(x: (x * Pitch) + 1, y: (y * Pitch) + 1, width: Pitch - 2,
                    height: Pitch - 2), color: StylePalette.Accent, filled: false, width: 2);
        }
    }

    /// <summary>
    /// Draws the empty cells. The last lines lie on the last pixels of the grid, so no scroll area cuts them.
    /// </summary>
    private void DrawCells(Control board, int width, int height)
    {
        _gateway.RequireThread();
        var size = new Vector2(x: width * Pitch, y: height * Pitch);
        board.DrawRect(rect: new Rect2(position: Vector2.Zero, size: size), color: StylePalette.Cell);
        for (int x = 0; x <= width; x++)
        {
            board.DrawRect(rect: new Rect2(x: Math.Min(val1: x * Pitch, val2: size.X - 1), y: 0, width: 1,
                    height: size.Y), color: StylePalette.CellLine);
        }

        for (int y = 0; y <= height; y++)
        {
            board.DrawRect(rect: new Rect2(x: 0, y: Math.Min(val1: y * Pitch, val2: size.Y - 1), width: size.X,
                    height: 1), color: StylePalette.CellLine);
        }
    }

    private static string Exact(decimal value)
    {
        return value.ToString(format: "0.############################", provider: CultureInfo.InvariantCulture);
    }
}
