using System;
using System.IO;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Draws the large map in the frame of the camp window. The workspace opens and closes it; the window only follows.
/// </summary>
internal sealed class MapWindow : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        _layout.Retire(node: _surface);
        _surface = null;
        _close = null;
    }

    internal MapWindow(SurfaceContext context)
    {
        _context = context;
        _layout = new FoundationCampLayout(gateway: context.Gateway, sounds: context.Sounds);
    }

    internal MapReport Report => new() { Open = _context.Workspace.MapOpen };

    internal void Observe(CampaignViewFrame frame)
    {
        _context.Gateway.RequireThread();
        if (!frame.MapOpen)
        {
            Hide();
            return;
        }

        if (_surface?.Visible == true)
        {
            return;
        }

        (_surface ??= Build()).Visible = true;
        _close?.GrabFocus();
    }

    /// <summary>
    /// Hides the map and lets go of the focus. A visible control with the focus blocks the movement, so this runs in
    /// the moment of closing and not only with the next frame.
    /// </summary>
    internal void Hide()
    {
        _context.Gateway.RequireThread();
        if (_surface?.Visible == true)
        {
            _close?.ReleaseFocus();
            _surface.Visible = false;
        }
    }

    /// <summary>
    /// Takes a raw event before the panels. The map takes none: its keys come through the workspace, and its button
    /// gets the mouse and Enter as a normal control.
    /// </summary>
    internal bool Route(InputEvent input)
    {
        _context.Gateway.RequireThread();
        return false;
    }

    internal void Reset()
    {
        Hide();
    }

    private const int HeaderTop = 4;
    private const int HeaderHeight = 40;
    private const int HeaderMargin = 8;
    private const int TitleLeft = 16;

    private readonly SurfaceContext _context;
    private readonly FoundationCampLayout _layout;
    private Panel? _surface;
    private Button? _close;

    /// <summary>
    /// Builds the frame with its title and the Close button. The button is its own neighbour, so Tab and the arrows
    /// stay on it.
    /// </summary>
    private Panel Build()
    {
        _context.Gateway.RequireThread();
        Theme theme = ResourceLoader.Load<Theme>(path: "res://assets/ui/InspectionTheme.tres")
                ?? throw new InvalidDataException(message: "CAMPAIGN_MAP_THEME");
        InventoryModelRect frame = _layout.Bounds(root: _context.Root);
        Panel panel = _layout.Surface(parent: _context.Root, name: "CampaignMap", frame: frame, opacity: 0.88f,
                theme: theme);
        panel.Theme = theme;
        panel.ZIndex = 50;
        panel.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        string text = _context.Copy.Text(id: "campaign.map.close");
        Button close = _layout.ButtonAt(parent: panel, name: "Close", text: text, at: new InventoryModelRect(x: 0,
                y: HeaderTop, width: 0, height: HeaderHeight), action: Close);
        close.AccessibilityName = text;
        float left = frame.Width - HeaderMargin - _layout.Width(control: close);
        _layout.Flow(left: left, top: HeaderTop, height: HeaderHeight, controls: [close]);
        close.FocusNext = close.GetPath();
        close.FocusPrevious = close.GetPath();
        close.FocusNeighborLeft = close.GetPath();
        close.FocusNeighborRight = close.GetPath();
        close.FocusNeighborTop = close.GetPath();
        close.FocusNeighborBottom = close.GetPath();
        _layout.BoundedHeading(parent: panel, text: _context.Copy.Text(id: "campaign.map.title"), left: TitleLeft,
                top: HeaderTop, limit: left - HeaderMargin).Name = "Title";
        _close = close;
        return panel;
    }

    private void Close()
    {
        _context.Sounds.Add(key: "ui-cancel");
        _context.Workspace.CloseMap();
    }
}
