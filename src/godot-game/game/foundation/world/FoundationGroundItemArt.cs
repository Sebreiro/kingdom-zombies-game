using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Physics;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Finds the pictures of the items that lie on the ground. What a hand can hold looks as it does in the hand, and
/// everything else is its icon from the inventory in the size that fits to the characters.
/// </summary>
internal sealed class FoundationGroundItemArt : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        _pictures.Clear();
        _held.Free();
        _copy?.Dispose();
    }

    /// <summary>Loads all the pictures, so the first item that somebody drops does not stop the game.</summary>
    internal FoundationGroundItemArt(MainThreadGateway gateway, RigLibrary rigs)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _rigs = rigs;
        _held = rigs.Instantiate(body: Holder);
        Texture2D loaded = ResourceLoader.Load<Texture2D>(path: IconSheet)
                ?? throw new InvalidDataException(message: "RUN_GROUND_ITEM_ICONS");
        _copy = RigLibrary.Smooth(sheet: loaded);
        _icons = _copy ?? loaded;
        _pixels = RigPicture.Of(texture: _icons, gateway: gateway);
        using var document = JsonDocument.Parse(json: Godot.FileAccess.GetFileAsString(path: IconDocument));
        foreach (JsonElement row in document.RootElement.GetProperty(propertyName: "icons")
                .GetProperty(propertyName: "items").EnumerateArray())
        {
            JsonElement rect = row.GetProperty(propertyName: "rect");
            _regions.Add(key: row.GetProperty(propertyName: "id").GetString() ?? "", value: new Rect2(
                    x: rect[0].GetSingle(), y: rect[1].GetSingle(), width: rect[2].GetSingle(),
                    height: rect[3].GetSingle()));
        }
    }

    /// <summary>Gets the picture of a kind of item; none for a kind that this version does not know.</summary>
    internal GroundItemPicture? Of(string definition)
    {
        _gateway.RequireThread();
        if (!_pictures.TryGetValue(key: definition, value: out GroundItemPicture? picture))
        {
            picture = Held(definition: definition) ?? Icon(definition: definition);
            _pictures.Add(key: definition, value: picture);
        }

        return picture;
    }

    /// <summary>The body whose hand gives the pictures; every body has the same ones.</summary>
    private const string Holder = "CH-01";
    private const string IconSheet = "res://assets/characters/rig/icons.svg";
    private const string IconDocument = "res://content/animation/fits-a.json";

    /// <summary>
    /// How large one pixel of an icon is in pixels of the rig. A cell of the inventory then is a quarter of a unit.
    /// </summary>
    private const float IconScale = 0.5f;

    private readonly MainThreadGateway _gateway;
    private readonly RigLibrary _rigs;
    private readonly Dictionary<string, GroundItemPicture?> _pictures = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, Rect2> _regions = new(comparer: StringComparer.Ordinal);
    private readonly Node2D _held;
    private readonly Texture2D _icons;
    private readonly ImageTexture? _copy;
    private readonly RigPicture _pixels;

    private GroundItemPicture? Held(string definition)
    {
        _gateway.RequireThread();
        Polygon2D[] layers = [.. _held.GetNode<Node2D>(path: "Art").GetChildren().OfType<Polygon2D>().Where(
                predicate: layer => layer.HasMeta(name: "slot") && layer.GetMeta(name: "slot").AsString() is "right"
                        && StringComparer.Ordinal.Equals(x: layer.GetMeta(name: "item").AsString(), y: definition))];
        IReadOnlyDictionary<string, ImmutableArray<(double x, double y)>> outlines = _rigs.Outlines(body: Holder);
        ImmutableArray<(double x, double y)> outline = Outline.Around(points: layers.SelectMany(selector: layer =>
                outlines.GetValueOrDefault(key: layer.Name.ToString(), defaultValue: [])));
        return outline.Length < 3 ? null : Centred(sheet: layers[0].Texture, outline: outline,
                pieces: layers.Select(selector: layer => (layer.Polygon, layer.UV, layer.Polygons)));
    }

    private GroundItemPicture? Icon(string definition)
    {
        _gateway.RequireThread();
        if (!_regions.TryGetValue(key: definition, value: out Rect2 region))
        {
            return null;
        }

        Vector2[] onSheet = [region.Position, new Vector2(x: region.End.X, y: region.Position.Y), region.End,
            new Vector2(x: region.Position.X, y: region.End.Y)];
        ImmutableArray<(double x, double y)> outline = Outline.Coarse(corners: Outline.Around(points: _pixels.Edges(
                region: region).Select(selector: point => (point.x * IconScale, point.y * IconScale))),
                most: RigOutlines.Corners);
        return outline.Length < 3 ? null : Centred(sheet: _icons, outline: outline,
                pieces: [([.. onSheet.Select(selector: corner => corner * IconScale)], onSheet, [])]);
    }

    /// <summary>Moves a picture so that the middle of its outline is its zero point.</summary>
    private static GroundItemPicture Centred(Texture2D sheet, ImmutableArray<(double x, double y)> outline,
            IEnumerable<(Vector2[] corners, Vector2[] onSheet, Godot.Collections.Array faces)> pieces)
    {
        (double x, double y) middle = (outline.Average(selector: point => point.x),
                outline.Average(selector: point => point.y));
        var shift = new Vector2(x: (float)middle.x, y: (float)middle.y);
        return new GroundItemPicture
        {
            Sheet = sheet,
            Outline = [.. outline.Select(selector: point => (point.x - middle.x, point.y - middle.y))],
            Pieces = [.. pieces.Select(selector: piece => (piece.corners.Select(selector: corner => corner - shift)
                    .ToArray(), piece.onSheet, piece.faces))],
        };
    }
}
