using System;
using System.Globalization;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;
using HudState = KingdomZombies.Foundation.Hud.FoundationHudState;

namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// The action group of the run HUD: the two hand tiles, the ready arrows, the four food slots, the Open inventory
/// button and the action notice, built once under the HUD panel and projected from each committed HUD state.
/// </summary>
internal sealed class HudPaneActions
{
    internal HudPaneActions(HudRunScene owner, MainThreadGateway gateway, FoundationCampCopy copy, ControlNames names,
            Action open)
    {
        _owner = owner;
        _copy = copy;
        _gateway = gateway;
        _names = names;
        _open = open;
    }

    internal void BuildActions(Control parent)
    {
        _gateway.RequireThread();
        var row = new Control { Name = "Actions", MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(node: row);
        _row = row;
        row.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.BottomWide);
        row.OffsetTop = -ViewPlaces.ActionsTop;
        row.OffsetBottom = -ViewPlaces.ActionsBottom;
        _left = AddTile(parent: row, name: "Lefthand", label: _copy.Text(id: "hud.slot.left-hand"), x: 24, width: 106);
        _right = AddTile(parent: row, name: "Righthand", label: _copy.Text(id: "hud.slot.right-hand"), x: 138,
                width: 106);
        _ammo = AddTile(parent: row, name: "Readyarrows", label: _copy.Text(id: "hud.slot.ready-arrows"), x: 252,
                width: 108);
        for (int index = 0; index < _food.Length; index++)
        {
            _food[index] = AddTile(parent: row, name: "Slot" + HudState.Number(value: index + 1),
                    label: Counted(id: "hud.slot.food", number: index + 1), x: 368 + index * 72, width: 68);
        }

        _openButton = OpenButton();
        _owner.Place(control: _openButton, at: new Rect2(x: 660, y: 0, width: 170, height: 48));
        _openFocus = _openButton.FocusMode;
        row.AddChild(node: _openButton);
        _openButton.Pressed += _open;
        _actionNotice = _owner.OpenText(parent: row, name: "ActionNotice",
                at: new Rect2(x: 842, y: 0, width: 414, height: 48));
    }

    /// <summary>Shows or hides the whole row. Open inventory gives up the focus before it disappears.</summary>
    internal void ShowRow(bool shown)
    {
        _gateway.RequireThread();
        if (!shown && _openButton?.HasFocus() == true)
        {
            _openButton.ReleaseFocus();
        }

        if (_row is not null)
        {
            _row.Visible = shown;
        }
    }

    /// <summary>
    /// Shows the hands, the arrows, the food and the notice. The tiles of the refused hands get the warning colour,
    /// see <see cref="HudState.RefusedHands"/>.
    /// </summary>
    internal void UpdateActions(HudState state, string? note, (bool left, bool right) refused, bool browsing)
    {
        _gateway.RequireThread();
        DrawTile(tile: _left, item: state.Left, shade: state.LeftShade,
                quietEmpty: state.QuietEmptyHand(left: true));
        DrawTile(tile: _right, item: state.Right, shade: state.RightShade,
                quietEmpty: state.QuietEmptyHand(left: false));
        UpdateAmmo(count: state.Ammo);
        for (int index = 0; index < _food.Length; index++)
        {
            HudStateItem? item = state.Food[index];
            DrawTile(tile: _food[index], item: item, shade: item is null ? 0 : state.FoodShade);
        }

        _owner.SetText(label: _actionNotice, value: note ?? "");
        _owner.Emphasize(label: _left?.Value, active: refused.left);
        _owner.Emphasize(label: _right?.Value, active: refused.right);
        if (_openButton is not null)
        {
            if (browsing && _openButton.HasFocus())
            {
                _openButton.ReleaseFocus();
            }

            _openButton.Disabled = browsing;
            _openButton.FocusMode = HudState.OpenFocusStop(browsing: browsing, capture: _owner.RunCapture) ? _openFocus
                    : Control.FocusModeEnum.None;
            string? reason = browsing ? _owner.RunCapture : null;
            _openButton.TooltipText = reason ?? _names.OpenInventory;
            _openButton.AccessibilityDescription = reason ?? "";
        }
    }

    private readonly HudRunScene _owner;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampCopy _copy;
    private readonly ControlNames _names;
    private readonly Action _open;
    private Control? _row;
    private Label? _actionNotice;
    private Tile? _left;
    private Tile? _right;
    private Tile? _ammo;
    private readonly Tile?[] _food = new Tile?[4];
    private Button? _openButton;
    private Control.FocusModeEnum _openFocus;

    private string Counted(string id, long number)
    {
        return _copy.Format(id: id, arguments: CampCopyArgument.Integer(name: "number", value: number));
    }

    private Tile AddTile(Control parent, string name, string label, int x, int width)
    {
        _gateway.RequireThread();
        ColorRect box = _owner.Box(parent: parent, name: name, at: new Rect2(x: x, y: 0, width: width, height: 48));
        var icon = new TextureRect
        {
            Name = "Icon",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Position = new Vector2(x: 5, y: 21),
            Size = new Vector2(x: 27, y: 24)
        };
        box.AddChild(node: icon);
        ColorRect condition = _owner.Fill(parent: box, name: "Condition", at: new Rect2(x: 34, y: 43,
                width: width - 39, height: 3), color: StylePalette.Good);
        ColorRect shade = _owner.Fill(parent: box, name: "Cooldown",
                at: new Rect2(x: 3, y: 19, width: width - 6, height: 26),
                color: StylePalette.EmptySlot with { A = 0.7f });
        Label title = _owner.Text(parent: box, name: "Title", at: new Rect2(x: 4, y: 2, width: width - 8, height: 19));
        title.ThemeTypeVariation = "QuietLabel";
        title.Text = label;
        Label value = _owner.Text(parent: box, name: "Value",
                at: new Rect2(x: 34, y: 21, width: width - 39, height: 22));
        value.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        return new Tile(box: box, icon: icon, condition: condition, shade: shade, value: value, name: title,
                title: label, width: width);
    }

    private void DrawTile(Tile? tile, HudStateItem? item, decimal shade, bool quietEmpty = false)
    {
        _gateway.RequireThread();
        if (tile is null)
        {
            return;
        }

        tile.Icon.Texture = item is null ? null : _owner.RunArt?.Icon(definition: item.Definition, icon: item.Icon);
        string name = item is null ? "" : _owner.RunArt?.Name(definition: item.Definition) ?? item.Definition;
        tile.Value.Position = item is null ? new Vector2(x: 4, y: 23) : new Vector2(x: 34, y: 21);
        tile.Value.Size = new Vector2(x: item is null ? tile.Width - 8 : tile.Width - 39, y: 22);
        tile.Value.TextOverrunBehavior = item is null ? TextServer.OverrunBehavior.NoTrimming
                : TextServer.OverrunBehavior.TrimEllipsis;
        tile.Value.Text = item is null ? quietEmpty ? "" : _copy.Text(id: "hud.slot.none")
                : item.Condition == 0 ? _copy.Text(id: "hud.slot.broken") : HudState.Number(value: item.Quantity);
        string wear = item is { Condition: { } condition, Maximum: { } maximum }
                ? "\n" + HudCopy.Shown(id: "hud.slot.condition", copy: _copy,
                        shown: HudState.Number(value: condition) + " / " + HudState.Number(value: maximum)) : "";
        tile.Box.TooltipText = item is null ? quietEmpty ? "" : _copy.Format(id: "hud.slot.empty", arguments:
                CampCopyArgument.Label(name: "label", value: tile.Title))
                : name + " · " + HudState.Number(value: item.Quantity) + Facts(definition: item.Definition) + wear;
        tile.Condition.Visible = item?.Maximum is > 0;
        if (item?.Maximum is > 0 && item.Condition is { } health)
        {
            tile.Condition.Size = new Vector2(x: (tile.Width - 39) * (float)(health / item.Maximum.Value), y: 3);
            tile.Condition.Color = InventoryPaneTiles.BandColor(band: InventoryItemLabels.Band(condition: health,
                    maximum: item.Maximum.Value));
        }

        tile.Shade.Visible = shade > 0;
        tile.Shade.Size = new Vector2(x: (tile.Width - 6) * (float)shade, y: 26);
    }

    /// <summary>
    /// Gets the number lines of an item, each after a line feed, as the inventory details show them: the damage, the
    /// stamina cost and the armor. A broken item keeps them. The tiles let the mouse through, because the world below
    /// them takes the strikes, so this text is only for readers of the control.
    /// </summary>
    private string Facts(string definition)
    {
        return _owner.RunArt is { } art
                ? string.Concat(values: art.Facts.Lines(definition: definition).Select(selector: line => "\n" + line))
                : "";
    }

    /// <summary>
    /// Shows the ready arrows. Without a bow only the box gets darker, so its name keeps the contrast of a disabled
    /// text.
    /// </summary>
    private void UpdateAmmo(int? count)
    {
        _gateway.RequireThread();
        if (_ammo is not { } tile)
        {
            return;
        }

        tile.Icon.Texture = count.HasValue ? _owner.RunArt?.Icon(definition: "IT-02", icon: "IT_02_bundle") : null;
        tile.Box.SelfModulate = count.HasValue ? Colors.White : Colors.DimGray;
        tile.Name.ThemeTypeVariation = count.HasValue ? "QuietLabel" : "DisabledLabel";
        tile.Value.Text = count?.ToString(provider: CultureInfo.InvariantCulture) ?? "";
        tile.Box.TooltipText = count is { } ready ? Counted(id: "hud.arrows.count", number: ready)
                : _copy.Text(id: "hud.arrows.none");
        tile.Condition.Visible = false;
        tile.Shade.Visible = false;
    }

    private Button OpenButton()
    {
        _gateway.RequireThread();
        return new Button
        {
            Name = "OpenInventory",
            Text = _copy.Text(id: "controls.open-inventory"),
            TooltipText = _names.OpenInventory
        };
    }

    private sealed record Tile
    {
        internal Tile(ColorRect box, TextureRect icon, ColorRect condition, ColorRect shade, Label value,
                Label name, string title, int width)
        {
            Box = box;
            Icon = icon;
            Condition = condition;
            Shade = shade;
            Value = value;
            Name = name;
            Title = title;
            Width = width;
        }

        internal ColorRect Box { get; }
        internal TextureRect Icon { get; }
        internal ColorRect Condition { get; }
        internal ColorRect Shade { get; }
        internal Label Value { get; }
        internal Label Name { get; }
        internal string Title { get; }
        internal int Width { get; }
    }
}
