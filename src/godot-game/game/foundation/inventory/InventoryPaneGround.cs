using Godot;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The field "Drop on the ground" of the inventory. It is there only while the player drags something that the survivor
/// carries, in the place of the key hints. A release anywhere else beside the grids still changes nothing.
/// </summary>
internal sealed class InventoryPaneGround
{
    internal InventoryPaneGround(FoundationInventoryWorkspace owner, MainThreadGateway gateway,
            FoundationInventoryInteraction model, InventoryPaneLayout layout)
    {
        _owner = owner;
        _gateway = gateway;
        _model = model;
        _layout = layout;
    }

    /// <summary>
    /// Gets what a release over the field does; none when the pointer is not over it or the field is not there.
    /// </summary>
    internal InventoryModelPlacement? Placement(Vector2 point)
    {
        _gateway.RequireThread();
        return _field?.GetGlobalRect().HasPoint(point: point) is true ? _model.CheckGround() : null;
    }

    /// <summary>Shows the field for the item that is dragged now, brighter while the pointer is over it.</summary>
    internal void Show(Vector2 point)
    {
        _gateway.RequireThread();
        if (_model.CheckGround() is null || _owner.Layer is not { } layer)
        {
            Hide();
            return;
        }

        if (_field is null)
        {
            _field = _layout.Caption(parent: layer, text: _layout.Texts.Text(id: "inventory.ground.drop"),
                    height: _owner.PaneScreen.Frames.GroundField.Height);
            _field.Name = "GroundField";
            _field.HorizontalAlignment = HorizontalAlignment.Center;
            _field.MouseFilter = Control.MouseFilterEnum.Ignore;
            _layout.Put(control: _field, frame: _owner.PaneScreen.Frames.GroundField);
        }

        _field.AddThemeStyleboxOverride(name: "normal", stylebox: Box(over: _field.GetGlobalRect().HasPoint(
                point: point)));
    }

    internal void Hide()
    {
        _gateway.RequireThread();
        _layout.Retire(node: _field);
        _field = null;
    }

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationInventoryInteraction _model;
    private readonly InventoryPaneLayout _layout;
    private Label? _field;

    private StyleBoxFlat Box(bool over)
    {
        _gateway.RequireThread();
        var box = new StyleBoxFlat
        {
            BgColor = over ? StylePalette.ButtonHover : StylePalette.Button,
            BorderColor = over ? StylePalette.Good : StylePalette.PanelFrame,
            AntiAliasing = false,
        };
        box.SetBorderWidthAll(width: 2);
        return box;
    }
}
