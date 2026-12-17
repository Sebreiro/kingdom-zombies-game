using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Inspection.Inventory;

/// <summary>Validates the legacy and stash samples: saved layouts, current destinations and targets.</summary>
internal sealed class InventoryLegacyChecks
{
    internal InventoryLegacyChecks(InventoryChecks checks, JsonElement data, JsonElement definitions)
    {
        _checks = checks;
        _data = data;
        _definitions = definitions;
    }

    internal void ValidateLegacyData()
    {
        if (!InventoryJson.Same(left: InventoryJson.Text(value: _data, key: "id"), right: "legacy-stash-target-layouts")
                || _data.GetProperty(propertyName: "version").GetInt32() != 1)
        {
            throw new InvalidDataException(message: "LEGACY_DATA_ID");
        }

        JsonElement samples = _data.GetProperty(propertyName: "samples");
        InventoryJson.Unique(rows: samples);
        if (samples.GetArrayLength() is < 1 or > 64)
        {
            throw new InvalidDataException(message: "LEGACY_SAMPLE_COUNT");
        }

        foreach (JsonElement state in samples.EnumerateArray())
        {
            ValidateLegacyState(state: state);
        }
    }

    internal void ValidateLegacyState(JsonElement state)
    {
        InventoryJson.Text(value: state, key: "id");
        InventoryJson.Text(value: state, key: "name");
        InventoryJson.Text(value: state, key: "warning");
        InventoryJson.Text(value: state, key: "status");
        string kind = InventoryJson.Text(value: state, key: "kind");
        if (kind is not ("legacy" or "stash" or "target"))
        {
            throw new InvalidDataException(message: "LEGACY_KIND");
        }

        _checks.ValidateState(state: state.GetProperty(propertyName: "character"));
        ValidateHistoric(grid: InventoryLayouts.SavedLayout(sample: state), missing: kind is "legacy"
                && InventoryJson.Same(left: InventoryJson.Text(value: state, key: "status"),
                        right: "missing-definition"));
        ValidateCurrentGrid(grid: state.GetProperty(propertyName: "currentDestination"));
        InventoryJson.Text(value: state, key: "guidance");
        InventoryJson.Text(value: state, key: "extraction");
        foreach (JsonElement badge in state.GetProperty(propertyName: "badges").EnumerateArray())
        {
            if (badge.GetString() is not ("Old geometry" or "Incompatible slot" or "Over stack limit"
                    or "Over depth limit" or "Missing definition" or "Current rules adopted"))
            {
                throw new InvalidDataException(message: "LEGACY_BADGE");
            }
        }

        ValidateStash(stash: state.GetProperty(propertyName: "stash"));
        ValidateTargets(state: state);
    }

    private readonly InventoryChecks _checks;
    private readonly JsonElement _data;
    private readonly JsonElement _definitions;

    private void ValidateHistoric(JsonElement grid, bool missing)
    {
        InventoryJson.Text(value: grid, key: "id");
        InventoryJson.Text(value: grid, key: "title");
        InventoryJson.Text(value: grid, key: "slot");
        int columns = grid.GetProperty(propertyName: "columns").GetInt32();
        int rows = grid.GetProperty(propertyName: "rows").GetInt32();
        int depth = grid.GetProperty(propertyName: "depth").GetInt32();
        if (columns is < 1 or > 16 || rows is < 1 or > 16 || depth is < 1 or > 16)
        {
            throw new InvalidDataException(message: "LEGACY_GRID_DOMAIN");
        }

        JsonElement items = grid.GetProperty(propertyName: "items");
        InventoryJson.Unique(rows: items);
        foreach (JsonElement item in items.EnumerateArray())
        {
            InventoryJson.Text(value: item, key: "label");
            string definition = InventoryJson.Text(value: item, key: "definition");
            if (!missing || !InventoryJson.Same(left: definition, right: "IT-99"))
            {
                InventoryJson.Find(rows: _definitions, id: definition);
            }

            JsonElement footprint = item.GetProperty(propertyName: "savedFootprint");
            if (footprint.GetArrayLength() != 2 || item.GetProperty(propertyName: "quantity").GetInt32()
                    is < 1 or > 1000000)
            {
                throw new InvalidDataException(message: "LEGACY_ITEM_DOMAIN");
            }

            int[] size = InventoryLayouts.Footprint(width: footprint[0].GetInt32(), height: footprint[1].GetInt32(),
                    rotated: item.GetProperty(propertyName: "rotated").GetBoolean());
            int x = item.GetProperty(propertyName: "x").GetInt32();
            int y = item.GetProperty(propertyName: "y").GetInt32();
            if (x < 0 || y < 0 || x + size[0] > columns || y + size[1] > rows)
            {
                throw new InvalidDataException(message: "LEGACY_ITEM_BOUNDS");
            }
        }
    }

    private void ValidateCurrentGrid(JsonElement grid)
    {
        ValidateHistoric(grid: grid, missing: false);
        JsonElement grids = InventoryLayouts.Read(
                bytes: JsonSerializer.SerializeToUtf8Bytes(value: (JsonElement[])[grid]));
        var occupied = new HashSet<int>();
        foreach (JsonElement item in grid.GetProperty(propertyName: "items").EnumerateArray())
        {
            _checks.ValidateItem(item: item, grids: grids);
            int[] size = _checks.ItemSize(item: item);
            for (int y = 0; y < size[1]; y++)
            {
                for (int x = 0; x < size[0]; x++)
                {
                    int cell = (item.GetProperty(propertyName: "y").GetInt32() + y) * 16
                            + item.GetProperty(propertyName: "x").GetInt32() + x;
                    if (!occupied.Add(item: cell))
                    {
                        throw new InvalidDataException(message: "LEGACY_CURRENT_OVERLAP");
                    }
                }
            }
        }
    }

    private void ValidateStash(JsonElement stash)
    {
        InventoryJson.Text(value: stash, key: "context");
        InventoryJson.Text(value: stash, key: "nameFilter");
        InventoryJson.Text(value: stash, key: "typeFilter");
        InventoryJson.Text(value: stash, key: "feedback");
        int page = stash.GetProperty(propertyName: "page").GetInt32();
        if (page < 1 || !stash.GetProperty(propertyName: "unlimited").GetBoolean()
                || !stash.GetProperty(propertyName: "nextCreatesPage").GetBoolean())
        {
            throw new InvalidDataException(message: "LEGACY_STASH_PAGES");
        }

        JsonElement pages = stash.GetProperty(propertyName: "pages");
        InventoryJson.Unique(rows: pages);
        if (pages.GetArrayLength() is < 1 or > 8)
        {
            throw new InvalidDataException(message: "LEGACY_STASH_PAGES");
        }

        foreach (JsonElement grid in pages.EnumerateArray())
        {
            ValidateCurrentGrid(grid: grid);
        }
    }

    private void ValidateTargets(JsonElement state)
    {
        JsonElement targets = state.GetProperty(propertyName: "targets");
        InventoryJson.Unique(rows: targets);
        if (targets.GetArrayLength() > 8)
        {
            throw new InvalidDataException(message: "LEGACY_TARGET_COUNT");
        }

        string selected = InventoryJson.Text(value: state, key: "selected");
        foreach (string id in InventoryLayouts.TargetIds(sample: state))
        {
            JsonElement target = InventoryJson.Find(rows: targets, id: id);
            InventoryJson.Text(value: target, key: "name");
            InventoryJson.Text(value: target, key: "feedback");
            if (target.GetProperty(propertyName: "permitted").ValueKind
                    is not (JsonValueKind.True or JsonValueKind.False))
            {
                throw new InvalidDataException(message: "LEGACY_TARGET_PERMISSION");
            }

            string kind = InventoryJson.Text(value: target, key: "kind");
            if (kind is not ("npc" or "corpse" or "ground"))
            {
                throw new InvalidDataException(message: "LEGACY_TARGET_KIND");
            }

            _checks.ValidateState(state: target.GetProperty(propertyName: "gear"));
            ValidateCurrentGrid(grid: target.GetProperty(propertyName: "contents"));
            foreach (JsonElement value in target.GetProperty(propertyName: "region").EnumerateArray())
            {
                if (!value.TryGetInt32(value: out int number) || number is < 0 or > 2000)
                {
                    throw new InvalidDataException(message: "LEGACY_TARGET_REGION");
                }
            }

            if (target.GetProperty(propertyName: "region").GetArrayLength() != 4
                    || target.GetProperty(propertyName: "region")[2].GetInt32() < 1
                    || target.GetProperty(propertyName: "region")[3].GetInt32() < 1)
            {
                throw new InvalidDataException(message: "LEGACY_TARGET_REGION");
            }
        }

        if (targets.GetArrayLength() > 0)
        {
            InventoryJson.Find(rows: targets, id: selected);
        }
    }
}
