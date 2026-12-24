using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Inspection.Inventory;

/// <summary>Validates the current inventory model: definitions, icons, states, grids, slots and actions.</summary>
internal sealed class InventoryChecks
{
    internal InventoryChecks(JsonElement definitions, JsonElement icons)
    {
        _definitions = definitions;
        _icons = icons;
    }

    internal void ValidateIcons(JsonElement weapons, JsonElement clothing)
    {
        InventoryJson.Unique(rows: _definitions);
        InventoryJson.Unique(rows: _icons);
        if (_definitions.GetArrayLength() < 24 || _icons.GetArrayLength() != 24)
        {
            throw new InvalidDataException(message: "INVENTORY_ITEM_ROSTER");
        }

        foreach (JsonElement definition in _definitions.EnumerateArray().Take(count: 24))
        {
            string id = InventoryJson.Text(value: definition, key: "id");
            JsonElement icon = InventoryJson.Find(rows: _icons, id: id);
            ValidateDefinition(definition: definition);
            JsonElement pack = int.Parse(s: id.AsSpan(start: 3), provider: CultureInfo.InvariantCulture) <= 10
                    ? weapons : clothing;
            JsonElement item = InventoryJson.Find(rows: pack.GetProperty(propertyName: "items"), id: id);
            string key = InventoryJson.Text(value: item, key: "canonicalIcon");
            JsonElement part = pack.GetProperty(propertyName: "parts").EnumerateArray().Single(predicate: row =>
                    InventoryJson.Same(left: InventoryJson.Text(value: row, key: "key"), right: key));
            ValidateRegion(icon: icon, pack: pack, first: int.Parse(s: id.AsSpan(start: 3),
                    provider: CultureInfo.InvariantCulture) <= 10);
            if (!InventoryJson.Same(left: InventoryJson.Text(value: icon, key: "icon"), right: key)
                    || !InventoryJson.Same(left: InventoryJson.Text(
                            value: definition.GetProperty(propertyName: "appearance"), key: "canonicalIcon"),
                            right: key)
                    || !InventoryJson.Same(left: InventoryJson.Text(value: icon, key: "texture"),
                            right: InventoryJson.Text(value: pack.GetProperty(propertyName: "atlas"), key: "path"))
                    || !InventoryJson.Same(left: icon.GetProperty(propertyName: "atlasRect").ToString(),
                            right: part.GetProperty(propertyName: "atlasRect").ToString())
                    || !InventoryJson.Same(left: icon.GetProperty(propertyName: "maximum").ToString(),
                            right: definition.GetProperty(propertyName: "conditionMaximum").ToString()))
            {
                throw new InvalidDataException(message: "INVENTORY_CANONICAL_ICON " + id);
            }
        }
    }

    internal void ValidateState(JsonElement state)
    {
        InventoryJson.Text(value: state, key: "id");
        InventoryJson.Text(value: state, key: "name");
        InventoryJson.Text(value: state, key: "warning");
        string status = InventoryJson.Text(value: state, key: "status");
        if (!_statuses.Contains(value: status, comparer: StringComparer.Ordinal))
        {
            throw new InvalidDataException(message: "INVENTORY_STATUS");
        }

        JsonElement items = state.GetProperty(propertyName: "items");
        JsonElement grids = state.GetProperty(propertyName: "grids");
        InventoryJson.Unique(rows: items);
        InventoryJson.Unique(rows: grids);
        foreach (JsonElement item in items.EnumerateArray())
        {
            ValidateItem(item: item, grids: grids);
        }

        foreach (JsonElement grid in grids.EnumerateArray())
        {
            ValidateGrid(grid: grid, items: items);
        }

        ValidateSlots(state: state);
        ValidateOwnership(state: state);
        ValidateActions(state: state);
        ValidateHud(hud: state.GetProperty(propertyName: "hud"));
    }

    internal void ValidateItem(JsonElement item, JsonElement grids)
    {
        InventoryJson.Text(value: item, key: "label");
        JsonElement definition = InventoryJson.Find(rows: _definitions,
                id: InventoryJson.Text(value: item, key: "definition"));
        int quantity = item.GetProperty(propertyName: "quantity").GetInt32();
        JsonElement maximum = definition.GetProperty(propertyName: "conditionMaximum");
        JsonElement current = item.GetProperty(propertyName: "current");
        if (quantity < 1 || quantity > definition.GetProperty(propertyName: "maxStack").GetInt32()
                || (maximum.ValueKind == JsonValueKind.Null ? current.ValueKind != JsonValueKind.Null
                        : !current.TryGetInt32(value: out int number) || number < 0 || number > maximum.GetInt32()))
        {
            throw new InvalidDataException(message: "INVENTORY_ITEM_RANGE");
        }

        JsonElement gridId = item.GetProperty(propertyName: "grid");
        int x = item.GetProperty(propertyName: "x").GetInt32();
        int y = item.GetProperty(propertyName: "y").GetInt32();
        int[] size = ItemSize(item: item);
        if (gridId.ValueKind != JsonValueKind.Null)
        {
            JsonElement grid = InventoryJson.Find(rows: grids, id: gridId.GetString() ?? "");
            if (x < 0 || y < 0 || x + size[0] > grid.GetProperty(propertyName: "columns").GetInt32()
                    || y + size[1] > grid.GetProperty(propertyName: "rows").GetInt32())
            {
                throw new InvalidDataException(message: "INVENTORY_ITEM_BOUNDS");
            }
        }
        else if (x != 0 || y != 0)
        {
            throw new InvalidDataException(message: "INVENTORY_EQUIPPED_POSITION");
        }
    }

    internal int[] ItemSize(JsonElement item)
    {
        JsonElement definition = InventoryJson.Find(rows: _definitions,
                id: InventoryJson.Text(value: item, key: "definition"));
        JsonElement footprint = definition.GetProperty(propertyName: "footprint");
        return InventoryLayouts.Footprint(width: footprint[0].GetInt32(), height: footprint[1].GetInt32(),
                rotated: item.GetProperty(propertyName: "rotated").GetBoolean());
    }

    internal bool Fits(JsonElement state)
    {
        JsonElement drag = state.GetProperty(propertyName: "drag");
        JsonElement item = InventoryJson.Find(rows: state.GetProperty(propertyName: "items"),
                id: InventoryJson.Text(value: drag, key: "item"));
        JsonElement grid = InventoryJson.Find(rows: state.GetProperty(propertyName: "grids"),
                id: InventoryJson.Text(value: drag, key: "grid"));
        JsonElement size = InventoryJson.Find(rows: _definitions,
                id: InventoryJson.Text(value: item, key: "definition"))
                .GetProperty(propertyName: "footprint");
        int[] rotated = InventoryLayouts.Footprint(width: size[0].GetInt32(), height: size[1].GetInt32(),
                rotated: drag.GetProperty(propertyName: "rotated").GetBoolean());
        int x = drag.GetProperty(propertyName: "x").GetInt32();
        int y = drag.GetProperty(propertyName: "y").GetInt32();
        if (drag.GetProperty(propertyName: "depth").GetInt32() > 3
                || x + rotated[0] > grid.GetProperty(propertyName: "columns").GetInt32()
                || y + rotated[1] > grid.GetProperty(propertyName: "rows").GetInt32())
        {
            return false;
        }

        foreach (JsonElement other in state.GetProperty(propertyName: "items").EnumerateArray())
        {
            if (!InventoryJson.Same(left: InventoryJson.Text(value: other, key: "id"),
                    right: InventoryJson.Text(value: item, key: "id"))
                    && InventoryJson.Same(left: other.GetProperty(propertyName: "grid").ToString(),
                            right: InventoryJson.Text(value: grid, key: "id")))
            {
                int[] otherSize = ItemSize(item: other);
                int otherX = other.GetProperty(propertyName: "x").GetInt32();
                int otherY = other.GetProperty(propertyName: "y").GetInt32();
                if (x < otherX + otherSize[0] && x + rotated[0] > otherX
                        && y < otherY + otherSize[1] && y + rotated[1] > otherY)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static readonly string[] _statuses = ["normal", "empty", "broken", "unbound", "reference-lost", "full",
        "invalid-fit", "over-depth", "world-drop", "transfer-success", "transfer-failure", "loading", "error",
        "partial", "overflow", "one", "long-text"];
    private readonly JsonElement _definitions;
    private readonly JsonElement _icons;

    private static void ValidateDefinition(JsonElement definition)
    {
        JsonElement footprint = definition.GetProperty(propertyName: "footprint");
        if (footprint.GetArrayLength() != 2
                || definition.GetProperty(propertyName: "maxStack").GetInt32() is < 1 or > 1000
                || definition.GetProperty(propertyName: "weightKilograms").GetDecimal() is < 0 or > 1000)
        {
            throw new InvalidDataException(message: "INVENTORY_DEFINITION_DOMAIN");
        }

        InventoryLayouts.Footprint(width: footprint[0].GetInt32(), height: footprint[1].GetInt32(), rotated: false);
        JsonElement maximum = definition.GetProperty(propertyName: "conditionMaximum");
        if (maximum.ValueKind != JsonValueKind.Null && maximum.GetInt32() is < 1 or > 1000000)
        {
            throw new InvalidDataException(message: "INVENTORY_DEFINITION_DOMAIN");
        }
    }

    private static void ValidateRegion(JsonElement icon, JsonElement pack, bool first)
    {
        JsonElement atlas = pack.GetProperty(propertyName: "atlas");
        string path = first ? "assets/equipment/items-01-10.png" : "assets/equipment/items-11-24.png";
        int[] rect = [.. icon.GetProperty(propertyName: "atlasRect").EnumerateArray()
                .Select(selector: value => value.GetInt32())];
        if (!InventoryJson.Same(left: InventoryJson.Text(value: atlas, key: "path"), right: path) || rect.Length != 4
                || rect[0] < 0 || rect[1] < 0 || rect[2] < 1 || rect[3] < 1
                || (long)rect[0] + rect[2] > atlas.GetProperty(propertyName: "width").GetInt32()
                || (long)rect[1] + rect[3] > atlas.GetProperty(propertyName: "height").GetInt32())
        {
            throw new InvalidDataException(message: "INVENTORY_ICON_BOUNDS");
        }
    }

    private void ValidateGrid(JsonElement grid, JsonElement items)
    {
        InventoryJson.Text(value: grid, key: "title");
        int columns = grid.GetProperty(propertyName: "columns").GetInt32();
        int rows = grid.GetProperty(propertyName: "rows").GetInt32();
        int depth = grid.GetProperty(propertyName: "depth").GetInt32();
        JsonElement owner = InventoryJson.Find(rows: items, id: InventoryJson.Text(value: grid, key: "source"));
        JsonElement storage = InventoryJson.Find(rows: _definitions,
                id: InventoryJson.Text(value: owner, key: "definition"))
                .GetProperty(propertyName: "storage");
        if (columns is < 1 or > 16 || rows is < 1 or > 16 || depth is < 1 or > 3
                || storage.ValueKind == JsonValueKind.Null || columns != storage[0].GetInt32()
                || rows != storage[1].GetInt32()
                || grid.GetProperty(propertyName: "breadcrumbs").GetArrayLength() != depth)
        {
            throw new InvalidDataException(message: "INVENTORY_GRID_DOMAIN");
        }

        var occupied = new HashSet<int>();
        foreach (JsonElement item in items.EnumerateArray().Where(predicate: item => InventoryJson.Same(left:
                item.GetProperty(propertyName: "grid").ToString(), right: InventoryJson.Text(value: grid, key: "id"))))
        {
            int[] size = ItemSize(item: item);
            for (int y = 0; y < size[1]; y++)
            {
                for (int x = 0; x < size[0]; x++)
                {
                    if (!occupied.Add(item: (y + item.GetProperty(propertyName: "y").GetInt32()) * columns
                            + x + item.GetProperty(propertyName: "x").GetInt32()))
                    {
                        throw new InvalidDataException(message: "INVENTORY_ITEM_OVERLAP");
                    }
                }
            }
        }
    }

    private void ValidateSlots(JsonElement state)
    {
        JsonElement slots = state.GetProperty(propertyName: "slots");
        InventoryJson.Unique(rows: slots);
        if (!slots.EnumerateArray().Select(selector: slot => InventoryJson.Text(value: slot, key: "id"))
                .Order(comparer: StringComparer.Ordinal).SequenceEqual(second: InventoryLayouts.SlotIds()
                        .Order(comparer: StringComparer.Ordinal), comparer: StringComparer.Ordinal))
        {
            throw new InvalidDataException(message: "INVENTORY_SLOTS");
        }

        var equipped = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement slot in slots.EnumerateArray())
        {
            JsonElement reference = slot.GetProperty(propertyName: "item");
            if (reference.ValueKind == JsonValueKind.Null)
            {
                continue;
            }

            string id = reference.GetString() ?? "";
            JsonElement item = InventoryJson.Find(rows: state.GetProperty(propertyName: "items"), id: id);
            JsonElement definition = InventoryJson.Find(rows: _definitions,
                    id: InventoryJson.Text(value: item, key: "definition"));
            string required = definition.GetProperty(propertyName: "slot").ToString();
            required = required is "torso-clothing" ? "torso" : required;
            string actual = InventoryJson.Text(value: slot, key: "id");
            if (!equipped.Add(item: id) || item.GetProperty(propertyName: "grid").ValueKind != JsonValueKind.Null
                    || !(InventoryJson.Same(left: required, right: actual) || required is "either-logical-hand"
                            && actual is "left-hand" or "right-hand"))
            {
                throw new InvalidDataException(message: "INVENTORY_SLOT_ITEM");
            }
        }

        JsonElement quick = state.GetProperty(propertyName: "quick");
        if (quick.GetArrayLength() != 4 || quick.EnumerateArray().Any(predicate: reference =>
                reference.ValueKind is not (JsonValueKind.Null or JsonValueKind.String)))
        {
            throw new InvalidDataException(message: "INVENTORY_QUICK");
        }

        for (int index = 0; index < 4; index++)
        {
            JsonElement? item = InventoryLayouts.ResolveQuick(state: state, index: index);
            if (item.HasValue && (item.Value.GetProperty(propertyName: "grid").ValueKind == JsonValueKind.Null
                    || InventoryJson.Text(value: item.Value, key: "definition") is not ("IT-08" or "IT-09" or "IT-10")))
            {
                throw new InvalidDataException(message: "INVENTORY_QUICK_FOOD");
            }
        }
    }

    private static void ValidateHud(JsonElement hud)
    {
        foreach (string field in new[] { "health", "stamina" })
        {
            int value = hud.GetProperty(propertyName: field).GetInt32();
            if (value is < 0 or > 100)
            {
                throw new InvalidDataException(message: "INVENTORY_HUD_RANGE");
            }
        }

        if (hud.GetProperty(propertyName: "day").GetInt32() is < 1 or > 1000000
                || hud.GetProperty(propertyName: "hour").GetInt32() is < 0 or > 23
                || InventoryJson.Text(value: hud, key: "phase") is not ("Day" or "Night")
                || InventoryJson.Text(value: hud, key: "load") is not ("Light" or "Burdened" or "Overloaded")
                || hud.GetProperty(propertyName: "teammates").GetArrayLength() != 4)
        {
            throw new InvalidDataException(message: "INVENTORY_HUD_DOMAIN");
        }
    }

    private static void ValidateOwnership(JsonElement state)
    {
        JsonElement items = state.GetProperty(propertyName: "items");
        JsonElement grids = state.GetProperty(propertyName: "grids");
        foreach (JsonElement item in items.EnumerateArray())
        {
            if (item.GetProperty(propertyName: "grid").ValueKind == JsonValueKind.Null
                    && !state.GetProperty(propertyName: "slots").EnumerateArray().Any(predicate: slot =>
                            InventoryJson.Same(left: slot.GetProperty(propertyName: "item").ToString(),
                                    right: InventoryJson.Text(value: item, key: "id"))))
            {
                throw new InvalidDataException(message: "INVENTORY_ORPHAN_ITEM");
            }
        }

        var sources = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement grid in grids.EnumerateArray())
        {
            string source = InventoryJson.Text(value: grid, key: "source");
            JsonElement owner = InventoryJson.Find(rows: items, id: source);
            string parent = owner.GetProperty(propertyName: "grid").ToString();
            int expected = parent.Length == 0 ? 1 : InventoryJson.Find(rows: grids, id: parent)
                    .GetProperty(propertyName: "depth").GetInt32() + 1;
            if (!sources.Add(item: source)
                    || InventoryJson.Same(left: parent, right: InventoryJson.Text(value: grid, key: "id"))
                    || grid.GetProperty(propertyName: "depth").GetInt32() != expected)
            {
                throw new InvalidDataException(message: "INVENTORY_CONTAINER_PATH");
            }
        }

        string[] held = [.. state.GetProperty(propertyName: "slots").EnumerateArray().Where(predicate: slot =>
                InventoryJson.Text(value: slot, key: "id") is "left-hand" or "right-hand")
                .Select(selector: slot => slot.GetProperty(propertyName: "item").ToString())
                .Where(predicate: id => id.Length > 0)
                .Select(selector: id => InventoryJson.Text(value: InventoryJson.Find(rows: items, id: id),
                        key: "definition"))];
        if (held.Contains(value: "IT-07", comparer: StringComparer.Ordinal)
                && held.Any(predicate: id => id is not ("IT-07" or "IT-02")))
        {
            throw new InvalidDataException(message: "INVENTORY_BOW_HANDS");
        }
    }

    private static void ValidateActions(JsonElement state)
    {
        JsonElement drag = state.GetProperty(propertyName: "drag");
        if (drag.ValueKind != JsonValueKind.Null)
        {
            InventoryJson.Find(rows: state.GetProperty(propertyName: "items"),
                    id: InventoryJson.Text(value: drag, key: "item"));
            InventoryJson.Find(rows: state.GetProperty(propertyName: "grids"),
                    id: InventoryJson.Text(value: drag, key: "grid"));
            drag.GetProperty(propertyName: "rotated").GetBoolean();
            if (drag.GetProperty(propertyName: "depth").GetInt32() is < 1 or > 8
                    || drag.GetProperty(propertyName: "x").GetInt32() is < 0 or > 16
                    || drag.GetProperty(propertyName: "y").GetInt32() is < 0 or > 16)
            {
                throw new InvalidDataException(message: "INVENTORY_DRAG_DOMAIN");
            }
        }

        JsonElement split = state.GetProperty(propertyName: "split");
        if (split.ValueKind != JsonValueKind.Null)
        {
            JsonElement item = InventoryJson.Find(rows: state.GetProperty(propertyName: "items"),
                    id: InventoryJson.Text(value: split, key: "item"));
            if (split.GetProperty(propertyName: "amount").GetInt32() < 1
                    || split.GetProperty(propertyName: "amount").GetInt32()
                            >= item.GetProperty(propertyName: "quantity").GetInt32())
            {
                throw new InvalidDataException(message: "INVENTORY_SPLIT_DOMAIN");
            }
        }

        InventoryJson.Text(value: state, key: "transfer");
        InventoryJson.Text(value: state, key: "worldDrop");
    }
}
