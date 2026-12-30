using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Inspection;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Builds the theme of the run screens from the packaged font and the rust and blood sheet, loads the item definitions
/// and the generated icon sheet, owns the survivor figure between the equipment slots, and builds the details text of
/// an item with the damage and the armor of the combat document.
/// <para>
/// The inspection hub builds this class for its camp window. So every loaded resource goes through
/// <see cref="HubResources.Keep"/>, which holds it while a hub is open and does nothing in the game.
/// </para>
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
        Figure.Dispose();
    }

    /// <summary>
    /// The rust and blood shapes of the "Last camp" theme. The inspection hub loads the same sheet for its own copy.
    /// </summary>
    internal const string InterfaceSheet = "res://assets/ui/camp/last-camp.svg";

    internal FoundationInventoryArt(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        _gateway = gateway;
        Theme packaged = HubResources.Keep(resource: ResourceLoader.Load<Theme>(
                path: "res://assets/ui/InspectionTheme.tres"))
                ?? throw new InvalidDataException(message: "INVENTORY_THEME");
        Texture2D sheet = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(path: InterfaceSheet))
                ?? throw new InvalidDataException(message: "INVENTORY_INTERFACE_SHEET");
        Theme = StyleTheme.Build(gateway: gateway, font: packaged.DefaultFont, sheet: sheet);
        Figure = new InventoryPaneFigure(gateway: gateway);
        JsonElement definitions = InventoryDocuments.Read(gateway: gateway, path: InventoryDocuments.Items)
                .GetProperty(propertyName: "definitions");
        _names = definitions.EnumerateArray().ToDictionary(keySelector: item =>
                item.GetProperty(propertyName: "id").GetString() ?? "", elementSelector: item =>
                        item.GetProperty(propertyName: "name").GetString() ?? "", comparer: StringComparer.Ordinal);
    }

    /// <summary>
    /// Gets the "Last camp" theme of the run screens. Only its font comes from the packaged inspection theme, which the
    /// inspection hub uses as a whole.
    /// </summary>
    internal Theme Theme { get; }

    /// <summary>Gets the builder of the survivor that wears the equipped items.</summary>
    internal InventoryPaneFigure Figure { get; }

    /// <summary>
    /// Gets the numbers of the items: the damage, the stamina cost, the armor and what a food gives. The combat and
    /// the food document are read at the first use and not when the art is created: the HUD, the camp window and the
    /// spectator panel create the art too, and they must start without these documents.
    /// </summary>
    internal InventoryItemFacts Facts => _facts ??= InventoryItemFacts.Read(combat: InventoryDocuments.Read(
            gateway: _gateway, path: InventoryDocuments.Combat), food: InventoryDocuments.Read(gateway: _gateway,
                    path: InventoryDocuments.Food));

    internal string Name(InventoryModelItem item)
    {
        return Name(definition: item.Definition);
    }

    internal string Name(string definition)
    {
        return _names.GetValueOrDefault(key: definition, defaultValue: definition);
    }

    /// <summary>
    /// Gets the details of an item as text: the full name, then one fact per line, with the damage of a weapon and the
    /// armor of a protective piece.
    /// </summary>
    internal string Details(InventoryModelItem item)
    {
        return Facts.Details(name: Name(item: item), item: item);
    }

    /// <summary>
    /// Gets the icon of an item by its id alone, or null for an id that the packaged definitions or the icon table do
    /// not know.
    /// </summary>
    internal Texture2D? Picture(string definition)
    {
        _gateway.RequireThread();
        if (_icons.TryGetValue(key: definition, value: out AtlasTexture? existing))
        {
            return existing;
        }

        return _names.ContainsKey(key: definition) && Row(definition: definition) is { } row
                && row.GetProperty(propertyName: "key").GetString() is { } key
                ? Icon(definition: definition, icon: key) : null;
    }

    /// <summary>
    /// Gets the icon of an inventory item, or null for an item the packaged definitions do not know: its tile then
    /// shows the id alone.
    /// </summary>
    internal Texture2D? Icon(InventoryModelItem item)
    {
        _gateway.RequireThread();
        return _names.ContainsKey(key: item.Definition) ? Icon(definition: item.Definition, icon: item.Icon) : null;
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

        if (Row(definition: definition) is not { } row || !StringComparer.Ordinal.Equals(
                x: row.GetProperty(propertyName: "key").GetString(), y: icon))
        {
            throw new InvalidDataException(message: "INVENTORY_ICON_ID " + definition + " " + icon);
        }

        AtlasTexture texture = Region(sheet: IconTable.GetProperty(propertyName: "sheet")
                .GetProperty(propertyName: "path").GetString(), layout: row.GetProperty(propertyName: "rect"));
        _icons.Add(key: definition, value: texture);
        return texture;
    }

    private const string IconSheet = "res://assets/characters/rig/icons.svg";

    private readonly MainThreadGateway _gateway;
    private readonly Dictionary<string, string> _names;
    private readonly Dictionary<string, AtlasTexture> _icons = new(comparer: StringComparer.Ordinal);
    private JsonElement? _iconTable;
    private InventoryItemFacts? _facts;

    private JsonElement IconTable => _iconTable ??= InventoryDocuments.Icons(gateway: _gateway);

    /// <summary>Gets the row of an item in the icon table, or null for an item without a picture.</summary>
    private JsonElement? Row(string definition)
    {
        JsonElement row = IconTable.GetProperty(propertyName: "items").EnumerateArray().FirstOrDefault(
                predicate: item => StringComparer.Ordinal.Equals(x: item.GetProperty(propertyName: "id").GetString(),
                        y: definition));
        return row.ValueKind is JsonValueKind.Object ? row : null;
    }

    private AtlasTexture Region(string? sheet, JsonElement layout)
    {
        _gateway.RequireThread();
        if (!StringComparer.Ordinal.Equals(x: sheet, y: IconSheet))
        {
            throw new InvalidDataException(message: "INVENTORY_ICON_ATLAS");
        }

        Texture2D texture = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(path: IconSheet))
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
}
