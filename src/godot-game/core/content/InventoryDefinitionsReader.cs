using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Text.Json;
using static KingdomZombies.Core.Content.JsonFields;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Reads the DT-06 inventory settings and the DT-04 item definitions of a run. Every item footprint must fit
/// the DT-06 stash grid, and every item keeps its authored slot, storage, condition and appearance rules.
/// </summary>
internal static class InventoryDefinitionsReader
{
    internal static InventorySettings ReadInventory(JsonElement root)
    {
        JsonElement stash = Field(parent: root, field: "stash");
        JsonElement nesting = Field(parent: root, field: "nesting");
        JsonElement quickSlots = Field(parent: root, field: "quickSlots");
        JsonElement ranges = Field(parent: root, field: "ranges");
        JsonElement cleanup = Field(parent: root, field: "cleanup");
        GridSize grid = ReadSize(value: Field(parent: stash, field: "pageGrid"), field: "stash.pageGrid");
        Require(condition: Text(parent: stash, field: "pageLimit") is "unlimited"
                && Flag(parent: stash, field: "tierIndependent")
                && !Flag(parent: stash, field: "remoteAccess"), field: "stash");
        Require(condition: Integer(parent: nesting, field: "rootContainerLevel", minimum: 1, maximum: 1) == 1
                && !Flag(parent: nesting, field: "cyclesAllowed"), field: "nesting");
        Require(condition: Flag(parent: quickSlots, field: "referencesOnly")
                && Flag(parent: quickSlots, field: "foodOnly")
                && Flag(parent: quickSlots, field: "invalidateWhenRemovedConsumedOrLost")
                && !Flag(parent: quickSlots, field: "substituteSimilarStack"), field: "quickSlots");
        int local = Integer(parent: ranges, field: "npcUnits", minimum: 1, maximum: 1000);
        Require(condition: local == Integer(parent: ranges, field: "corpseUnits", minimum: 1, maximum: 1000),
                field: "ranges.corpseUnits");
        Require(condition: !Flag(parent: cleanup, field: "nonemptyExpires")
                && Flag(parent: cleanup, field: "addingItemCancels")
                && !Flag(parent: cleanup, field: "cosmeticsDeleteLoot"), field: "cleanup");
        return new InventorySettings(stashGrid: grid, maximumContainerLevels: Integer(parent: nesting,
                field: "maximumLevels", minimum: 1, maximum: int.MaxValue),
                quickSlotCount: Integer(parent: quickSlots, field: "count", minimum: 4, maximum: 4),
                localUnits: local, stashUnits: Integer(parent: ranges, field: "mainBuildingUnits", minimum: 1,
                        maximum: 1000), lootEmptyDelay: Milliseconds(root: cleanup, name: "emptyDelaySeconds",
                                minimum: 0.001m));
    }

    internal static ImmutableDictionary<string, ItemDefinition> ReadItems(JsonElement root, GridSize stash)
    {
        JsonElement definitions = JsonFields.Array(parent: root, field: "definitions");
        Require(condition: definitions.GetArrayLength() == _itemSlots.Length, field: "definitions");
        Dictionary<string, JsonElement> rows = IndexById(rows: definitions, field: "id");
        ImmutableDictionary<string, ItemDefinition>.Builder items =
                ImmutableDictionary.CreateBuilder<string, ItemDefinition>(keyComparer: StringComparer.Ordinal);
        for (int index = 0; index < _itemSlots.Length; index++)
        {
            string id = FormattableString.Invariant(formattable: $"IT-{index + 1:D2}");
            if (!rows.TryGetValue(key: id, value: out JsonElement row))
            {
                throw Invalid(field: id);
            }

            try
            {
                items.Add(key: id, value: ReadItem(row: row, id: id, slot: _itemSlots[index], stash: stash));
            }
            catch (InvalidDataException error)
            {
                throw new InvalidDataException(message: id + "." + error.Message, innerException: error);
            }
        }

        return items.ToImmutable();
    }

    private static readonly ImmutableArray<string?> _itemSlots = [null, "either-logical-hand",
        "either-logical-hand", "either-logical-hand", "either-logical-hand", "either-logical-hand",
        "either-logical-hand", null, null, null, "torso-clothing", "legs", "torso-clothing", "headwear", "face",
        "gloves", "boots", "headwear", "body-armor", "body-armor", "belt", null, "backpack", "backpack",
        "either-logical-hand", "either-logical-hand", null, null, null, "cloak",
        "either-logical-hand"];

    private static ItemDefinition ReadItem(JsonElement row, string id, string? slot, GridSize stash)
    {
        GridSize footprint = ReadSize(value: Field(parent: row, field: "footprint"), field: "footprint");
        bool rotatable = Flag(parent: row, field: "rotatable");
        Require(condition: footprint.Width <= stash.Width && footprint.Height <= stash.Height
                || rotatable && footprint.Height <= stash.Width && footprint.Width <= stash.Height,
                field: "footprint");
        Require(condition: StringComparer.Ordinal.Equals(x: NullableText(parent: row, field: "slot"), y: slot),
                field: "slot");
        int maxStack = Integer(parent: row, field: "maxStack", minimum: 1, maximum: 10000);
        decimal kilograms = Number(parent: row, field: "weightKilograms", minimum: 0.000001m, maximum: 1000);
        JsonElement storageValue = Field(parent: row, field: "storage");
        GridSize? storage = storageValue.ValueKind is JsonValueKind.Null
                ? null : ReadSize(value: storageValue, field: "storage");
        decimal? maximumCondition = OptionalCondition(row: row, id: id);
        Require(condition: storage.HasValue == (id is "IT-11" or "IT-12" or "IT-13" or "IT-21" or "IT-22" or
                "IT-23" or "IT-24"), field: "storage");
        Require(condition: maxStack == 1 || slot is null && storage is null || id is "IT-02", field: "maxStack");
        return new ItemDefinition(id: id, footprint: footprint, maxStack: maxStack, weightKilograms: kilograms,
                rotatable: rotatable, slot: slot, storage: storage, maximumCondition: maximumCondition,
                appearance: ReadAppearance(row: row, id: id));
    }

    private static ItemAppearance ReadAppearance(JsonElement row, string id)
    {
        JsonElement value = Field(parent: row, field: "appearance");
        string? fitFile = NullableText(parent: value, field: "fitFile");
        string? fitItem = NullableText(parent: value, field: "fitItem");
        Require(condition: StringComparer.Ordinal.Equals(x: Text(parent: value, field: "item"), y: id)
                && (fitFile is null && fitItem is null || fitFile is not null
                        && StringComparer.Ordinal.Equals(x: fitItem, y: id)), field: "appearance");
        return new ItemAppearance(pack: Text(parent: value, field: "pack"),
                canonicalIcon: Text(parent: value, field: "canonicalIcon"), fitFile: fitFile, fitItem: fitItem);
    }

    private static decimal? OptionalCondition(JsonElement row, string id)
    {
        JsonElement condition = Field(parent: row, field: "conditionMaximum");
        if (id is "IT-03" or "IT-04" or "IT-05" or "IT-06" or "IT-07" or "IT-18" or "IT-19" or "IT-20"
                or "IT-25" or "IT-26" or "IT-31")
        {
            return Number(parent: row, field: "conditionMaximum", minimum: 1, maximum: 10000);
        }

        Require(condition: condition.ValueKind is JsonValueKind.Null, field: "conditionMaximum");
        return null;
    }

    private static GridSize ReadSize(JsonElement value, string field)
    {
        Require(condition: value.ValueKind is JsonValueKind.Array && value.GetArrayLength() == 2, field: field);
        return new GridSize(width: ReadInteger(value: value[0], field: field, minimum: 1, maximum: 64),
                height: ReadInteger(value: value[1], field: field, minimum: 1, maximum: 64));
    }
}
