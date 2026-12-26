using System;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Style;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Owns the minimap at the bottom edge, the node <c>MapStrip</c>. It is part of the HUD: it has no text, takes no mouse
/// and no focus, and hides under a full screen (UA-1, UA-2).
/// </summary>
internal sealed class MapStrip : IDisposable
{
    public void Dispose()
    {
        _context.Gateway.RequireThread();
        _strip?.QueueFree();
        _strip = null;
        _art?.Dispose();
        _art = null;
    }

    internal MapStrip(SurfaceContext context)
    {
        _context = context;
        _painter = new MapPainter(context: context);
    }

    /// <summary>
    /// Shows the content of the newest world. Before the first one the ground is dark. The control enters the scene
    /// with the first frame, because the views are created before the scene is complete.
    /// </summary>
    internal void Observe(CampaignViewFrame frame)
    {
        _context.Gateway.RequireThread();
        MapContent content = MapModel.Read(frame: frame);
        Control strip = _strip ??= Build();
        strip.Visible = MapModel.ShowsStrip(inventory: Covers(layer: "InventoryWorkspace"),
                camp: Covers(layer: "CampWindow"), defeated: frame.World.Defeated);
        InventoryModelRect place = ViewPlaces.Strip(view: frame.View);
        strip.Position = new Vector2(x: place.X, y: place.Y);
        if (content != _content)
        {
            _content = content;
            strip.QueueRedraw();
        }
    }

    /// <summary>Hides the strip and forgets the run.</summary>
    internal void Reset()
    {
        _context.Gateway.RequireThread();
        _content = new MapContent();
        if (_strip is not null)
        {
            _strip.Visible = false;
            _strip.QueueRedraw();
        }
    }

    /// <summary>The height of the mark at the true place of a player. It lies over the tokens, above their digits.
    /// </summary>
    private const float TickHeight = 3;

    /// <summary>The place in the smallest view. The painter counts the ground and the tokens from its left edge.
    /// </summary>
    private static readonly InventoryModelRect _place = ViewPlaces.Strip(view: (ViewPlaces.Width, ViewPlaces.Height));

    private readonly SurfaceContext _context;
    private readonly MapPainter _painter;
    private Control? _strip;
    private FoundationInventoryArt? _art;
    private MapContent _content = new();

    private Control Build()
    {
        _context.Gateway.RequireThread();
        _art = new FoundationInventoryArt(gateway: _context.Gateway);
        _painter.Digits = _art.Theme.GetFont(name: "font", themeType: "Heading");
        var strip = new Control
        {
            Name = "MapStrip",
            Size = new Vector2(x: _place.Width, y: _place.Height),
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            FocusMode = Control.FocusModeEnum.None,
            ZIndex = HudPaneCover.HudLayer,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        strip.Draw += Draw;
        _context.Root.AddChild(node: strip);
        return strip;
    }

    /// <summary>Whether a full screen is open, found in the same way as the HUD finds it.</summary>
    private bool Covers(string layer)
    {
        _context.Gateway.RequireThread();
        return _context.Root.GetNodeOrNull<Control>(path: layer) is { Visible: true } open
                && !open.IsQueuedForDeletion();
    }

    private void Draw()
    {
        _context.Gateway.RequireThread();
        if (_strip is not { } strip)
        {
            return;
        }

        _painter.Land(target: strip, area: new Rect2(x: 0, y: 0, width: _place.Width, height: _place.Height),
                content: _content, sizes: MapSizes.Strip);
        ImmutableArray<MapToken> tokens = MapModel.Tokens(players: [.. _content.Markers.Where(predicate: marker =>
                marker.Kind is MapModel.Player)], left: _place.X, right: _place.X + _place.Width);
        foreach (MapToken token in tokens)
        {
            _painter.Token(target: strip, center: new Vector2(x: (float)token.Center - _place.X,
                    y: _place.Height / 2f),
                    slot: token.Slot, own: token.Own);
        }

        foreach (MapToken token in tokens)
        {
            strip.DrawRect(rect: new Rect2(x: (float)token.Tick - _place.X - (MapPainter.Line / 2), y: 0,
                    width: MapPainter.Line, height: TickHeight), color: StylePalette.Text);
        }
    }
}
