using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Inspection;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Builds the theme of the run screens from the packaged font and the rust and blood sheet, and loads the item
/// definitions, the generated icon sheet and the survivor rig that stands as the dark figure between the equipment
/// slots.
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
        _figure = null;
    }

    internal FoundationInventoryArt(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        Theme packaged = ResourceLoader.Load<Theme>(path: "res://assets/ui/InspectionTheme.tres")
                ?? throw new InvalidDataException(message: "INVENTORY_THEME");
        Texture2D sheet = ResourceLoader.Load<Texture2D>(path: InterfaceSheet)
                ?? throw new InvalidDataException(message: "INVENTORY_INTERFACE_SHEET");
        Theme = StyleTheme.Build(gateway: gateway, font: packaged.DefaultFont, sheet: sheet);
        JsonElement definitions = Read(path: "content/config/items.json").GetProperty(propertyName: "definitions");
        _names = definitions.EnumerateArray().ToDictionary(keySelector: item =>
                item.GetProperty(propertyName: "id").GetString() ?? "", elementSelector: item =>
                        item.GetProperty(propertyName: "name").GetString() ?? "", comparer: StringComparer.Ordinal);
    }

    /// <summary>
    /// Gets the "Last camp" theme of the run screens. Only its font comes from the packaged inspection theme, which the
    /// inspection hub uses as a whole.
    /// </summary>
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

    /// <summary>
    /// Gets the icon of an item from the generated icon sheet. The sheet is drawn larger than it is shown, so a control
    /// that shows it filters with mipmaps.
    /// </summary>
    internal Texture2D Icon(string definition, string icon)
    {
        _gateway.RequireThread();
        if (_icons.TryGetValue(key: definition, value: out AtlasTexture? existing))
        {
            return existing;
        }

        _iconTable ??= Read(path: "content/animation/fits-a.json").GetProperty(propertyName: "icons");
        JsonElement row = _iconTable.Value.GetProperty(propertyName: "items").EnumerateArray().FirstOrDefault(
                predicate: item => StringComparer.Ordinal.Equals(x: item.GetProperty(propertyName: "id").GetString(),
                        y: definition));
        if (row.ValueKind is not JsonValueKind.Object || !StringComparer.Ordinal.Equals(
                x: row.GetProperty(propertyName: "key").GetString(), y: icon))
        {
            throw new InvalidDataException(message: "INVENTORY_ICON_ID " + definition + " " + icon);
        }

        AtlasTexture texture = Region(sheet: _iconTable.Value.GetProperty(propertyName: "sheet")
                .GetProperty(propertyName: "path").GetString(), layout: row.GetProperty(propertyName: "rect"));
        _icons.Add(key: definition, value: texture);
        return texture;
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

    private const string IconSheet = "res://assets/characters/rig/icons.svg";
    private const string InterfaceSheet = "res://assets/ui/camp/last-camp.svg";

    /// <summary>Width a standing figure needs, as a share of its height.</summary>
    private const float FigureAspect = 0.4f;
    /// <summary>Height a standing figure needs with a little air above and below, as a share of its height.</summary>
    private const float FigureMargin = 1.06f;

    private static readonly Color _figureTint = new(r: 0.2f, g: 0.21f, b: 0.25f, a: 0.9f);

    private readonly MainThreadGateway _gateway;
    private readonly Dictionary<string, string> _names;
    private readonly Dictionary<string, AtlasTexture> _icons = new(comparer: StringComparer.Ordinal);
    private JsonElement? _iconTable;
    private PackedScene? _figure;

    private AtlasTexture Region(string? sheet, JsonElement layout)
    {
        _gateway.RequireThread();
        if (!StringComparer.Ordinal.Equals(x: sheet, y: IconSheet))
        {
            throw new InvalidDataException(message: "INVENTORY_ICON_ATLAS");
        }

        Texture2D texture = ResourceLoader.Load<Texture2D>(path: IconSheet)
                ?? throw new InvalidDataException(message: "INVENTORY_ICON_TEXTURE");
        var rectangle = new Rect2(x: layout[0].GetSingle(), y: layout[1].GetSingle(), width: layout[2].GetSingle(),
                height: layout[3].GetSingle());
        if (rectangle.Position.X < 0 || rectangle.Position.Y < 0 || rectangle.Size.X <= 0 || rectangle.Size.Y <= 0
                || rectangle.End.X > texture.GetWidth() || rectangle.End.Y > texture.GetHeight())
        {
            throw new InvalidDataException(message: "INVENTORY_ICON_REGION");
        }

        return new AtlasTexture { Atlas = texture, Region = rectangle, FilterClip = true };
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
