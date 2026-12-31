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
    internal FoundationInventoryGrid(MainThreadGateway gateway, FoundationInventoryArt art, InventoryTexts texts)
    {
        _gateway = gateway;
        _art = art;
        _texts = texts;
        _tiles = new InventoryPaneTiles(gateway: gateway, theme: art.Theme);
        _details = new InventoryPaneDetails(gateway: gateway, theme: art.Theme, texts: texts);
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
            _tiles.PaintCell(button: button, item: item, name: _texts.Short(definition: item.Definition));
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
        if (item is null || button is not InventoryPaneItemButton filled)
        {
            AddIcon(button: button, texture: null, region: icon);
        }
        else
        {
            bool turned = item.Location.Slot is "left-hand" or "right-hand"
                    && _art.Picture(definition: item.Definition) is { } picture
                    && picture.GetHeight() > picture.GetWidth();
            Decorate(button: filled, item: item, icon: icon, turned: turned);
        }

        _tiles.PaintSlot(button: button, item: item);
    }

    /// <summary>Fills a row that shows one item on the ground.</summary>
    internal void FillRow(InventoryPaneItemButton button, InventoryModelItem item)
    {
        _gateway.RequireThread();
        Decorate(button: button, item: item, icon: InventoryPaneTiles.RowIcon(size: button.Size), turned: false);
        _tiles.PaintRow(button: button, item: item, broken: _texts.Text(id: "inventory.slot.broken"));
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
            AddIcon(button: button, texture: _art.Icon(definition: food.Definition),
                    region: InventoryPaneTiles.QuickIcon(size: button.Size));
        }

        _tiles.PaintQuick(button: button, number: number, definition: food?.Definition,
                quantity: food?.Quantity ?? 0);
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
    private const string DetailsName = "FocusedItemDetails";

    private static readonly Color _brokenIcon = new(r: 0.5f, g: 0.5f, b: 0.5f);

    private readonly MainThreadGateway _gateway;
    private readonly FoundationInventoryArt _art;
    private readonly InventoryTexts _texts;
    private readonly InventoryPaneTiles _tiles;
    private readonly InventoryPaneDetails _details;
    private Panel? _focusedDetails;
    private Button? _focusedItem;

    /// <summary>
    /// Gives a button its item: the picture, and the details as rows for the pointer and the focus and as text.
    /// </summary>
    private void Decorate(InventoryPaneItemButton button, InventoryModelItem item, Rect2 icon, bool turned)
    {
        _gateway.RequireThread();
        button.Details = _details;
        button.Item = _texts.Name(definition: item.Definition);
        button.Facts = _art.Facts.Of(item: item);
        button.TooltipText = _texts.Details(name: button.Item, facts: button.Facts);
        button.FocusEntered += () => ShowFocusDetails(button: button);
        button.FocusExited += () => ClearFocusDetails(button: button);
        button.MouseEntered += () => ClearFocusDetails(button: button);
        button.TreeExiting += () => DropFocusDetails(button: button);
        AddIcon(button: button, texture: _art.Picture(definition: item.Definition), region: icon, turned: turned,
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
    /// Lets the details go when their item leaves the scene. A control gives up the focus only after this, while its
    /// parents remove their children, and the layer would refuse to remove the details then. So the details are only
    /// freed here: they leave the layer at the end of the frame, or together with it.
    /// </summary>
    private void DropFocusDetails(Button button)
    {
        _gateway.RequireThread();
        if (ReferenceEquals(objA: _focusedItem, objB: button))
        {
            _focusedDetails?.QueueFree();
            _focusedDetails = null;
            _focusedItem = null;
        }
    }

    /// <summary>
    /// Shows the details of a focused item beside it. The mouse shows the same details as a tooltip. Details that
    /// were let go in this frame and still wait for their end leave the layer first, so the new ones get the name.
    /// </summary>
    private void ShowFocusDetails(InventoryPaneItemButton button)
    {
        _gateway.RequireThread();
        HideFocusDetails();
        if (button.GetGlobalRect().HasPoint(point: button.GetGlobalMousePosition())
                || button.FindParent(pattern: "InventoryWorkspace") is not Control layer)
        {
            return;
        }

        StyleBox box = _art.Theme.GetStylebox(name: "panel", themeType: "TooltipPanel");
        Control content = _details.Build(button: button);
        var panel = new Panel
        {
            Name = DetailsName,
            Size = content.Size + box.GetMinimumSize(),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = InventoryLayers.FocusDetails,
        };
        panel.AddThemeStyleboxOverride(name: "panel", stylebox: box);
        content.Position = box.GetOffset();
        if (layer.GetNodeOrNull(path: DetailsName) is { } leaving)
        {
            layer.RemoveChild(node: leaving);
        }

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
}
