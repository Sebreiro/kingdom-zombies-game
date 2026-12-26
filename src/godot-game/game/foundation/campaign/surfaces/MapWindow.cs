using System;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Draws the large map in its frame, with the HUD around it. The workspace opens and closes it; the window only
/// follows. It shows the same content as the strip.
/// </summary>
internal sealed class MapWindow : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        Clear();
    }

    internal MapWindow(SurfaceContext context)
    {
        _context = context;
        _layout = new FoundationCampLayout(gateway: context.Gateway, sounds: context.Sounds);
        _painter = new MapPainter(context: context);
    }

    /// <summary>Gets what both maps show, also while the large one is closed.</summary>
    internal MapReport Report => MapModel.Report(content: _content, open: _context.Workspace.MapOpen);

    internal void Observe(CampaignViewFrame frame)
    {
        _context.Gateway.RequireThread();
        _content = MapModel.Read(frame: frame);
        if (!frame.MapOpen)
        {
            Hide();
            return;
        }

        if (_surface is not null && frame.View != _size)
        {
            if (_surface.Visible && _body is not null)
            {
                _place.Leave(scrolled: _body.Scrolled);
            }

            Clear();
        }

        _size = frame.View;
        bool opens = _surface?.Visible != true;
        _surface ??= Build();
        _body?.Show(content: _content, slot: frame.Slot);
        if (opens)
        {
            _surface.Visible = true;
            _body?.Rewind();
            _close?.GrabFocus();
        }
    }

    /// <summary>
    /// Hides the map and lets go of the focus. A visible control with the focus blocks the movement, so this runs in
    /// the moment of closing and not only with the next frame.
    /// </summary>
    internal void Hide()
    {
        _context.Gateway.RequireThread();
        _place.Forget();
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

    /// <summary>Closes the map and forgets the run.</summary>
    internal void Reset()
    {
        Hide();
        _content = new MapContent();
    }

    private const int HeaderHeight = 40;
    private const int HeaderMargin = 8;
    private const int TitleLeft = 16;

    private readonly SurfaceContext _context;
    private readonly FoundationCampLayout _layout;
    private readonly MapPainter _painter;
    private readonly MapPlace _place = new();
    private FoundationInventoryArt? _art;
    private Panel? _surface;
    private MapBody? _body;
    private Button? _close;
    private MapContent _content = new();

    /// <summary>The size of the view that the window was built for.</summary>
    private (int width, int height) _size;

    /// <summary>Takes the window away. The next look at an open map builds it again for the size of the view.</summary>
    private void Clear()
    {
        _context.Gateway.RequireThread();
        _body?.Dispose();
        _body = null;
        _layout.Retire(node: _surface);
        _surface = null;
        _close = null;
        _art?.Dispose();
        _art = null;
    }

    /// <summary>
    /// Builds the frame with its title, the Close button and the empty body, in the look of the screens inside a run.
    /// The button is its own neighbour, so Tab and the arrows stay on it.
    /// </summary>
    private Panel Build()
    {
        _context.Gateway.RequireThread();
        _art = new FoundationInventoryArt(gateway: _context.Gateway);
        Theme theme = _art.Theme;
        _painter.Digits = theme.GetFont(name: "font", themeType: "Heading");
        InventoryModelRect frame = _layout.Bounds(root: _context.Root);
        Panel panel = _layout.Surface(parent: _context.Root, name: "CampaignMap", frame: frame,
                opacity: MapLayout.Opacity, theme: theme);
        panel.Theme = theme;
        panel.ZIndex = 50;
        panel.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        string text = _context.Copy.Text(id: "campaign.map.close");
        Button close = _layout.ButtonAt(parent: panel, name: "Close", text: text, at: new InventoryModelRect(x: 0,
                y: MapLayout.HeaderTop, width: 0, height: HeaderHeight), action: Close);
        close.AccessibilityName = text;
        float left = frame.Width - HeaderMargin - _layout.Width(control: close);
        _layout.Flow(left: left, top: MapLayout.HeaderTop, height: HeaderHeight, controls: [close]);
        close.FocusNext = close.GetPath();
        close.FocusPrevious = close.GetPath();
        close.FocusNeighborLeft = close.GetPath();
        close.FocusNeighborRight = close.GetPath();
        close.FocusNeighborTop = close.GetPath();
        close.FocusNeighborBottom = close.GetPath();
        _layout.BoundedHeading(parent: panel, text: _context.Copy.Text(id: "campaign.map.title"), left: TitleLeft,
                top: MapLayout.HeaderTop, limit: left - HeaderMargin).Name = "Title";
        _body = new MapBody(context: _context, layout: _layout, painter: _painter, place: _place,
                frame: panel, left: ViewPlaces.MapLeft(frame: frame.Width));
        _close = close;
        return panel;
    }

    private void Close()
    {
        _context.Sounds.Add(key: "ui-cancel");
        _context.Workspace.CloseMap();
    }
}
