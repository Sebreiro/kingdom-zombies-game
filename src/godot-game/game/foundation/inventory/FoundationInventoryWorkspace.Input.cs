using System.Linq;
using Godot;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Inventory;

internal sealed partial class FoundationInventoryWorkspace
{
    /// <summary>Gets the last left or right item press and the branch it took, for read-only observation.</summary>
    internal InventoryModelItemPress? LastPress => PanePointer.LastPress;

    internal bool Input(InputEvent input)
    {
        _gateway.RequireThread();
        if (!_model.Open)
        {
            return false;
        }

        if (input is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            return Escape();
        }

        if (input is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.R } && _model.Rotate())
        {
            PanePointer.PaintPreview(point: _root.GetViewport().GetMousePosition());
            return true;
        }
        if (input is InputEventMouseMotion motion)
        {
            PanePointer.PointerMove(point: motion.Position);
            return _model.Drag is not null || PaneBags.Moving.HasValue;
        }
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } release)
        {
            return PanePointer.PointerRelease(point: release.Position);
        }

        return false;
    }

    private bool Escape()
    {
        _gateway.RequireThread();
        if (!_model.Open)
        {
            return false;
        }

        if (_model.Drag is not null || PaneBags.Moving.HasValue)
        {
            PanePointer.CancelPreview();
        }
        else if (PanePopup.Menu is not null)
        {
            PaneMenu.RemovePopup();
        }
        else if (PaneNearby.LeaveTargetList())
        {
            return true;
        }
        else if (_model.Windows.Count > 0)
        {
            PaneBags.CloseBag(id: _model.Windows[^1].Item.Id);
        }
        else
        {
            Close();
        }

        return true;
    }

    private void Close()
    {
        _gateway.RequireThread();
        PaneExternal.CloseExternal();
        _model.Close();
        RemoveLayer();
        PaneSend.Pending = null;
        PaneSend.FeedbackText = "";
        PaneBags.ResetRequests();
        _ = _coordinator()?.RequestRunWorkspace(own: [], external: []);
    }

    private void RemoveLayer()
    {
        _gateway.RequireThread();
        _grid?.HideFocusDetails();
        PanePointer.CancelPreview();
        PaneMenu.RemovePopup();
        PaneLayout.Retire(node: _layer);
        _layer = null;
        _content = null;
        PaneSend.MessageLabel = null;
        PaneMenu.Opener = null;
        PanePointer.Targets.Clear();
        PaneBags.Panels.Clear();
    }

    private void InspectSurfaces()
    {
        _gateway.RequireThread();
        PaneTarget.InspectExternal();
        if (PaneMenu.Item is { } selected && !PaneSend.Current(item: selected))
        {
            PaneMenu.RemovePopup();
        }
        if (_model.Drag is { } drag && !PaneSend.Current(item: drag.Item))
        {
            PanePointer.CancelPreview();
            PaneSend.ReportAction(text: InventoryPaneSend.Copy(reason: "StaleItem"), nearby: drag.External);
        }

        foreach (InventoryModelWindow bag in _model.Windows.ToArray())
        {
            bool authorizedGround = bag.External && bag.Item.Location.Kind is "ground"
                    && PaneBags.WindowView(id: bag.Item.Id, external: true)?.Header.GetProperty(propertyName: "Ground")
                            .GetBoolean() == true;
            if (!authorizedGround && !PaneSend.Current(item: bag.Item, stamp: false))
            {
                PaneBags.CloseBag(id: bag.Item.Id);
            }
        }
    }

}
