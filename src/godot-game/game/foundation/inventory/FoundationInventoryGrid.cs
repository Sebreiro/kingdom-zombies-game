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
            var button = new Button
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
    private Panel? _focusedDetails;
    private Button? _focusedItem;

    private void Decorate(Button button, InventoryModelItem item, Rect2 icon, bool turned)
    {
        _gateway.RequireThread();
        string details = Details(item: item);
        button.TooltipText = details;
        button.FocusEntered += () => ShowFocusDetails(button: button, details: details);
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

    private void ShowFocusDetails(Button button, string details)
    {
        _gateway.RequireThread();
        HideFocusDetails();
        Rect2 item = button.GetGlobalRect();
        if (item.HasPoint(point: button.GetGlobalMousePosition())
                || button.FindParent(pattern: "InventoryWorkspace") is not Control layer)
        {
            return;
        }

        Vector2 viewport = layer.GetViewportRect().Size;
        const int Width = 300;
        int height = Math.Clamp(value: 22 + details.Length / 30 * 17
                + (details.Split(separator: '\n').Length - 1) * 17, min: 80, max: 300);
        float left = item.End.X + Width + 26 <= viewport.X ? item.End.X + 10 : item.Position.X - Width - 10;
        var panel = new Panel
        {
            Name = "FocusedItemDetails",
            Position = new Vector2(x: Math.Clamp(value: left, min: 24, max: viewport.X - Width - 24),
                    y: Math.Clamp(value: item.Position.Y, min: 24, max: viewport.Y - height - 24)),
            Size = new Vector2(x: Width, y: height),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = 24,
        };
        panel.AddThemeStyleboxOverride(name: "panel", stylebox: new StyleBoxFlat
        {
            BgColor = new Color(r: 0.094f, g: 0.145f, b: 0.169f),
            BorderColor = new Color(r: 0.957f, g: 0.949f, b: 0.91f),
            BorderWidthTop = 1,
            BorderWidthBottom = 1,
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
        });
        var label = new Label
        {
            Text = details,
            Position = new Vector2(x: 12, y: 8),
            Size = new Vector2(x: Width - 24, y: height - 16),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        layer.AddChild(node: panel);
        panel.AddChild(node: label);
        _focusedItem = button;
        _focusedDetails = panel;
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
