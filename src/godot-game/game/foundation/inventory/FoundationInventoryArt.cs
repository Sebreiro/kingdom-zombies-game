using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Inspection;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Loads only the tracked inventory theme, item definitions, authored icon atlases and the survivor rig that
/// stands as the dark figure between the equipment slots.
/// </summary>
internal sealed class FoundationInventoryArt : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        foreach (AtlasTexture texture in _icons.Values)
        {
            texture.Dispose();
        }

        _icons.Clear();
        _figure?.Dispose();
        _figure = null;
    }

    internal FoundationInventoryArt(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        Theme = ResourceLoader.Load<Theme>(path: "res://assets/ui/InspectionTheme.tres")
                ?? throw new InvalidDataException(message: "INVENTORY_THEME");
        JsonElement definitions = Read(path: "content/config/items.json").GetProperty(propertyName: "definitions");
        _names = definitions.EnumerateArray().ToDictionary(keySelector: item =>
                item.GetProperty(propertyName: "id").GetString() ?? "", elementSelector: item =>
                        item.GetProperty(propertyName: "name").GetString() ?? "", comparer: StringComparer.Ordinal);
    }

    internal Theme Theme { get; }

    internal string Name(InventoryModelItem item)
    {
        return Name(definition: item.Definition);
    }

    internal string Name(string definition)
    {
        return _names.GetValueOrDefault(key: definition, defaultValue: definition);
    }

    internal Texture2D Icon(InventoryModelItem item)
    {
        _gateway.RequireThread();
        return Icon(definition: item.Definition, icon: item.Icon);
    }

    internal Texture2D Icon(string definition, string icon)
    {
        _gateway.RequireThread();
        if (definition.Length != 5 || !definition.StartsWith(value: "IT-", comparisonType:
                StringComparison.Ordinal) || !int.TryParse(s: definition.AsSpan(start: 3),
                        provider: CultureInfo.InvariantCulture, result: out int id) || id is < 1 or > 24)
        {
            throw new InvalidDataException(message: "INVENTORY_ICON_ID");
        }

        string group = id <= 10 ? "items-01-10" : "items-11-24";
        return Atlas(pack: group, key: icon, expected: "assets/equipment/" + group + ".png");
    }

    /// <summary>
    /// Builds the dark figure of the equipment pane: the survivor rig at rest, without its worn layers and its
    /// animation nodes, scaled to stand centred inside a frame of the given place and size.
    /// </summary>
    internal Control Silhouette(Vector2 position, Vector2 size)
    {
        _gateway.RequireThread();
        _figure ??= ResourceLoader.Load<PackedScene>(path: "res://" + RigBodies.ScenePath(body: RigBodies.Survivor))
                ?? throw new InvalidDataException(message: "INVENTORY_SILHOUETTE");
        Node2D rig = _figure.Instantiate<Node2D>();
        rig.Name = "Rig";
        foreach (Node node in rig.GetChildren().Where(predicate: child => child is AnimationMixer).Concat(
                second: rig.GetNode(path: "Art").GetChildren().Where(predicate: layer =>
                        layer is CanvasItem { Visible: false })))
        {
            node.GetParent().RemoveChild(node: node);
            node.QueueFree();
        }

        float height = rig.GetMeta(name: "height").AsSingle();
        float scale = Math.Min(val1: size.X / (height * FigureAspect), val2: size.Y / (height * FigureMargin));
        rig.Scale = new Vector2(x: scale, y: scale);
        rig.Position = new Vector2(x: size.X / 2, y: (size.Y + (height * scale)) / 2);
        rig.Modulate = _figureTint;
        var frame = new Control
        {
            Name = "Silhouette",
            Position = position,
            Size = size,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        frame.AddChild(node: rig);
        return frame;
    }

    /// <summary>Width a standing figure needs, as a share of its height.</summary>
    private const float FigureAspect = 0.4f;
    /// <summary>Height a standing figure needs with a little air above and below, as a share of its height.</summary>
    private const float FigureMargin = 1.06f;

    private static readonly Color _figureTint = new(r: 0.2f, g: 0.21f, b: 0.25f, a: 0.9f);

    private readonly MainThreadGateway _gateway;
    private readonly Dictionary<string, string> _names;
    private readonly Dictionary<string, AtlasTexture> _icons = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, JsonElement> _packs = new(comparer: StringComparer.Ordinal);
    private PackedScene? _figure;

    private AtlasTexture Atlas(string pack, string key, string expected)
    {
        _gateway.RequireThread();
        if (_icons.TryGetValue(key: key, value: out AtlasTexture? existing))
        {
            return existing;
        }

        if (!_packs.TryGetValue(key: pack, value: out JsonElement definition))
        {
            definition = Read(path: "content/packs/" + pack + ".json");
            _packs.Add(key: pack, value: definition);
        }

        JsonElement atlas = definition.GetProperty(propertyName: "atlas");
        if (!StringComparer.Ordinal.Equals(x: atlas.GetProperty(propertyName: "path").GetString(), y: expected))
        {
            throw new InvalidDataException(message: "INVENTORY_ICON_ATLAS");
        }

        JsonElement row = definition.GetProperty(propertyName: "parts").EnumerateArray().Single(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.GetProperty(propertyName: "key").GetString(), y: key));
        JsonElement layout = row.GetProperty(propertyName: "atlasRect");
        Texture2D sheet = ResourceLoader.Load<Texture2D>(path: "res://" + expected)
                ?? throw new InvalidDataException(message: "INVENTORY_ICON_TEXTURE");
        var rectangle = new Rect2(x: layout[0].GetSingle(), y: layout[1].GetSingle(), width: layout[2].GetSingle(),
                height: layout[3].GetSingle());
        if (rectangle.Position.X < 0 || rectangle.Position.Y < 0 || rectangle.Size.X <= 0 || rectangle.Size.Y <= 0
                || rectangle.End.X > sheet.GetWidth() || rectangle.End.Y > sheet.GetHeight())
        {
            throw new InvalidDataException(message: "INVENTORY_ICON_REGION");
        }

        var icon = new AtlasTexture { Atlas = sheet, Region = rectangle, FilterClip = true };
        _icons.Add(key: key, value: icon);
        return icon;
    }

    private JsonElement Read(string path)
    {
        _gateway.RequireThread();
        using var file = Godot.FileAccess.Open(path: "res://" + path,
                flags: Godot.FileAccess.ModeFlags.Read);
        ulong length = file?.GetLength() ?? 0;
        if (file is null || length is 0 or > 1048576)
        {
            throw new InvalidDataException(message: "INVENTORY_METADATA " + path);
        }

        byte[] bytes = file.GetBuffer(length: checked((long)length));
        if ((ulong)bytes.Length != length)
        {
            throw new InvalidDataException(message: "INVENTORY_METADATA_READ " + path);
        }

        return path is "content/config/items.json" ? JsonSerializer.Deserialize<JsonElement>(utf8Json: bytes)
                : DefinitionReader.Read(bytes: bytes, expectedId: Path.GetFileNameWithoutExtension(
                        path: path));
    }
}
