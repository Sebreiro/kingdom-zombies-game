using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Style;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>
/// Draws the ground, the fixed markers and the player tokens for both maps, so they cannot look different. Call a
/// method only inside the <c>Draw</c> signal of the target.
/// </summary>
internal sealed class MapPainter
{
    /// <summary>The height of a player token.</summary>
    internal const float TokenHeight = 16;

    /// <summary>The thickness of a camp border and of the other lines of the maps.</summary>
    internal const float Line = 2;

    /// <summary>
    /// Reads the shape and the colour of each player number and makes the lines around the map pictures, so a broken
    /// pack fails at the start.
    /// </summary>
    internal MapPainter(SurfaceContext context)
    {
        context.Gateway.RequireThread();
        _context = context;
        JsonElement root = context.Art.Root(pack: CampaignArt.Identities);
        JsonElement polygons = root.GetProperty(propertyName: "shapePolygons");
        _players = [.. root.GetProperty(propertyName: "players").EnumerateArray().Select(selector: player => (
                new Color(code: player.GetProperty(propertyName: "color").GetString() ?? ""),
                polygons.GetProperty(propertyName: player.GetProperty(propertyName: "shape").GetString() ?? "")
                        .EnumerateArray().Select(selector: point => new Vector2(x: point[index: 0].GetSingle(),
                                y: point[index: 1].GetSingle()) * ShapeScale).ToArray()))];
        if (_players.Length != Players)
        {
            throw new InvalidDataException(message: "CAMPAIGN_MAP_PLAYERS");
        }

        foreach (string kind in new[] { MapModel.Camp, MapModel.Portal, MapModel.Ruin })
        {
            context.Art.Outline(pack: CampaignArt.World, key: Picture(kind: kind));
        }
    }

    /// <summary>Gets or sets the bold font of the digits; a view sets it with its theme.</summary>
    internal Font? Digits { get; set; }

    /// <summary>
    /// Draws the ground and every fixed marker of the content into the area. The markers stand on one line, and the
    /// area begins at the left edge of the frame or of the strip.
    /// </summary>
    internal void Land(CanvasItem target, Rect2 area, MapContent content, MapSizes sizes)
    {
        _context.Gateway.RequireThread();
        target.DrawRect(rect: area, color: _unexplored);
        foreach ((double from, double to) in content.Spans)
        {
            float left = Mathf.Clamp(value: At(x: from), min: area.Position.X, max: area.End.X);
            float right = Mathf.Clamp(value: At(x: to), min: area.Position.X, max: area.End.X);
            target.DrawRect(rect: new Rect2(x: left, y: area.Position.Y, width: right - left, height: area.Size.Y),
                    color: _explored);
        }

        float foot = Mathf.Round(s: area.GetCenter().Y + (sizes.WallHeight / 2f));
        foreach (MapMarker marker in content.Markers)
        {
            if (marker.Kind is MapModel.Border)
            {
                target.DrawRect(rect: new Rect2(x: At(x: marker.X) - (Line / 2), y: area.Position.Y, width: Line,
                        height: area.Size.Y), color: StylePalette.Text);
            }
            else if (marker.Kind is not MapModel.Player)
            {
                Mark(target: target, kind: marker.Kind, foot: new Vector2(x: At(x: marker.X), y: foot), sizes: sizes);
            }
        }
    }

    /// <summary>
    /// Draws one fixed marker that stands on the point. The pictures are dark, so they get a line in the colour of the
    /// walls, one authored pixel thick.
    /// </summary>
    internal void Mark(CanvasItem target, string kind, Vector2 foot, MapSizes sizes)
    {
        _context.Gateway.RequireThread();
        switch (kind)
        {
            case MapModel.Wall:
                target.DrawRect(rect: new Rect2(x: foot.X - (sizes.WallWidth / 2f), y: foot.Y - sizes.WallHeight,
                        width: sizes.WallWidth, height: sizes.WallHeight), color: StylePalette.Text);
                break;
            case MapModel.Tower:
                float half = sizes.TowerWidth / 2f;
                target.DrawColoredPolygon(points: [new Vector2(x: foot.X - half, y: foot.Y),
                    new Vector2(x: foot.X, y: foot.Y - sizes.TowerHeight), new Vector2(x: foot.X + half, y: foot.Y)],
                        color: StylePalette.Text);
                break;
            default:
                Texture2D picture = _context.Art.Part(pack: CampaignArt.World, key: Picture(kind: kind));
                Texture2D outline = _context.Art.Outline(pack: CampaignArt.World, key: Picture(kind: kind));
                Vector2 size = picture.GetSize() * sizes.Picture;
                var place = new Rect2(position: (foot - new Vector2(x: size.X / 2, y: size.Y)).Round(), size: size);
                target.DrawTextureRect(texture: outline, rect: place.Grow(by: sizes.Picture), tile: false,
                        modulate: StylePalette.Text);
                target.DrawTextureRect(texture: picture, rect: place, tile: false);
                break;
        }
    }

    /// <summary>
    /// Draws the token of a player: the shape and the number on a dark plate. The own one has a bright outline.
    /// </summary>
    internal void Token(CanvasItem target, Vector2 center, int slot, bool own)
    {
        _context.Gateway.RequireThread();
        const float ShapeAcross = 6;
        const float DigitLeft = 13;
        const int DigitSize = 16;
        (Color colour, Vector2[] shape) = _players[index: slot - 1];
        var plate = new Rect2(position: (center - (new Vector2(x: (float)MapModel.TokenWidth, y: TokenHeight) / 2))
                .Round(), size: new Vector2(x: (float)MapModel.TokenWidth, y: TokenHeight));
        target.DrawRect(rect: plate, color: StylePalette.Panel);
        Vector2 middle = plate.Position + new Vector2(x: ShapeAcross + 1, y: TokenHeight / 2);
        target.DrawColoredPolygon(points: [.. shape.Select(selector: point => point + middle)], color: colour);
        if (Digits is { } font)
        {
            float line = plate.GetCenter().Y + ((font.GetAscent(fontSize: DigitSize)
                    - font.GetDescent(fontSize: DigitSize)) / 2);
            target.DrawString(font: font, pos: new Vector2(x: plate.Position.X + DigitLeft, y: Mathf.Round(s: line)),
                    text: slot.ToString(provider: CultureInfo.InvariantCulture), fontSize: DigitSize,
                    modulate: colour);
        }

        if (own)
        {
            target.DrawRect(rect: plate.Grow(by: -0.5f), color: StylePalette.Text, filled: false, width: 1);
        }
    }

    /// <summary>
    /// Draws the picture of a legend entry around the point, as large as in the band. The entry of the own player has
    /// the own token, and the one of the teammates has the token of another number.
    /// </summary>
    internal void Sample(CanvasItem target, string kind, Vector2 center, int slot)
    {
        _context.Gateway.RequireThread();
        MapSizes sizes = MapSizes.Band;
        switch (kind)
        {
            case MapModel.You:
                Token(target: target, center: center, slot: slot, own: true);
                break;
            case MapModel.Teammate:
                Token(target: target, center: center, slot: slot is 2 ? 1 : 2, own: false);
                break;
            case MapModel.Border:
                target.DrawRect(rect: new Rect2(x: center.X - (Line / 2), y: center.Y - (sizes.WallHeight / 2f),
                        width: Line, height: sizes.WallHeight), color: StylePalette.Text);
                break;
            case MapModel.Unexplored:
                var ground = new Rect2(x: center.X - sizes.TowerHeight, y: center.Y - (sizes.TowerHeight / 2f),
                        width: 2 * sizes.TowerHeight, height: sizes.TowerHeight);
                target.DrawRect(rect: ground, color: _unexplored);
                target.DrawRect(rect: ground.Grow(by: -0.5f), color: StylePalette.PanelLine, filled: false, width: 1);
                break;
            default:
                Mark(target: target, kind: kind, foot: center + new Vector2(x: 0, y: sizes.WallHeight / 2f),
                        sizes: sizes);
                break;
        }
    }

    /// <summary>Gets the colour of a player number.</summary>
    internal Color Colour(int slot)
    {
        return _players[index: slot - 1].colour;
    }

    /// <summary>Gets the X of a place in subunits inside the frame of a map.</summary>
    internal static float At(double x)
    {
        return (float)MapModel.Window(units: x / 1000);
    }

    private const int Players = 4;

    /// <summary>The packed shapes reach 4 px from their middle; a token has a shape of 12 px.</summary>
    private const float ShapeScale = 1.5f;
    private static readonly Color _unexplored = new(code: "#151c20");
    private static readonly Color _explored = new(code: "#59714c");

    private readonly SurfaceContext _context;
    private readonly ImmutableArray<(Color colour, Vector2[] shape)> _players;

    private static string Picture(string kind)
    {
        return kind switch
        {
            MapModel.Portal => "portal-map",
            MapModel.Ruin => "portal-map-ruin",
            _ => "camp-map",
        };
    }
}
