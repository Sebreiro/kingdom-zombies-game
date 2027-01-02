using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Snapshot.SnapshotHistoryValidation;
using static KingdomZombies.Core.Snapshot.SnapshotPopulationValidation;

namespace KingdomZombies.Core.Snapshot;

/// <summary>
/// Converts authoritative run state to and from detached, versioned data, and checks a restored run in a fixed
/// order. The rows are captured and restored by <see cref="SnapshotWorldRecords"/>,
/// <see cref="SnapshotPopulationRecords"/>, <see cref="SnapshotInventoryRecords"/> and
/// <see cref="SnapshotCombatRecords"/>. The population and shared checks live in
/// <see cref="SnapshotPopulationValidation"/>, the loot, combat, succession and receipt checks in
/// <see cref="SnapshotHistoryValidation"/>. Version 3 is the first one that a save on disk holds and
/// the first one with the survivor of each player; a document of any other version is refused, and none is converted
/// here.
/// </summary>
internal static class RunSnapshotCodec
{
    internal static byte[] Encode(RunSnapshotDocument document)
    {
        return JsonSerializer.SerializeToUtf8Bytes(value: document, options: _options);
    }

    /// <summary>
    /// Reads the rows of a run and checks that none is missing, that no field is unknown and that the version is the
    /// present one. It is the only reader of these rows: a save uses it too. <see cref="Decode"/> judges the values.
    /// </summary>
    internal static RunSnapshotDocument Parse(JsonElement root)
    {
        ValidateArrayEntries(element: root, kind: root.ValueKind);
        RunSnapshotDocument document = root.Deserialize<RunSnapshotDocument>(options: _options)
                ?? throw new InvalidDataException(message: "RUN_SNAPSHOT_DOCUMENT");
        if (document.Version != Version || document.Elapsed < 0)
        {
            throw new InvalidDataException(message: "RUN_SNAPSHOT_VERSION_OR_CLOCK");
        }

        return document;
    }

    internal static (RunSnapshotDocument document, RunPublication publication) Decode(
            ReadOnlySpan<byte> data, RunDefinitions definitions)
    {
        var reader = new Utf8JsonReader(jsonData: data);
        using var json = JsonDocument.ParseValue(reader: ref reader);
        if (reader.Read())
        {
            throw new InvalidDataException(message: "RUN_SNAPSHOT_DOCUMENT");
        }

        RunSnapshotDocument document = Parse(root: json.RootElement);
        return (document, Restore(document: document, definitions: definitions));
    }

    /// <summary>Makes the run of rows that <see cref="Parse"/> has read, and judges every value of them.</summary>
    internal static RunPublication Restore(RunSnapshotDocument document, RunDefinitions definitions)
    {
        RunWorld world = SnapshotWorldRecords.Restore(row: document.World);
        world.Validate();
        RunPopulation population = SnapshotPopulationRecords.Restore(row: document.Population);
        RunInventory inventory = SnapshotInventoryRecords.RestoreInventory(row: document.Inventory,
                definitions: definitions);
        if (!RunInventoryRules.IsValid(inventory: inventory, definitions: definitions, population: population))
        {
            throw new InvalidDataException(message: "RUN_SNAPSHOT_INVENTORY");
        }

        var snapshot = new FoundationSnapshot(sessionId: document.SessionId, revision: document.Revision,
                participants: document.Participants.OrderBy(keySelector: row => row.Slot)
                        .Select(selector: row => SnapshotPopulationRecords.RestoreParticipant(row: row,
                                sessionId: document.SessionId)));
        var root = new RunPublication(snapshot: snapshot, world: world,
                elapsedMilliseconds: document.Elapsed, definitions: definitions, population: population,
                inventory: inventory, combat: SnapshotCombatRecords.Restore(row: document.Combat),
                loot: SnapshotCombatRecords.Restore(row: document.Loot),
                succession: SnapshotPopulationRecords.Restore(row: document.Succession),
                camp: RunCamp.Restore(data: document.Camp),
                campaign: RestoreCampaign(document: document));
        ValidateRun(root: root, document: document);
        return root;
    }

    internal static RunSnapshotDocument Capture(RunPublication root, SnapshotIntentData[] intents,
            SnapshotFoodReceiptData[] foodReceipts, SnapshotAttackReceiptData[] attackReceipts,
            SnapshotRespawnReceiptData[] respawnReceipts, SnapshotItemReceiptData[] itemReceipts,
            SnapshotCampReceiptData[] campReceipts, SnapshotLinkData[] links)
    {
        return new RunSnapshotDocument
        {
            Version = Version,
            SessionId = root.Snapshot.SessionId,
            Revision = root.Snapshot.Revision,
            Elapsed = root.ElapsedMilliseconds,
            Participants = [.. root.Snapshot.Participants.Select(selector: SnapshotPopulationRecords.Capture)],
            World = SnapshotWorldRecords.Capture(row: root.World),
            Population = SnapshotPopulationRecords.Capture(row: root.Population),
            Inventory = SnapshotInventoryRecords.CaptureInventory(inventory: root.Inventory,
                    definitions: root.Definitions),
            Combat = SnapshotCombatRecords.Capture(row: root.Combat),
            Loot = SnapshotCombatRecords.Capture(row: root.Loot),
            Succession = SnapshotPopulationRecords.Capture(row: root.Succession),
            Intents = intents,
            FoodReceipts = foodReceipts,
            AttackReceipts = attackReceipts,
            RespawnReceipts = respawnReceipts,
            ItemReceipts = itemReceipts,
            Camp = RunCamp.Capture(camp: root.Camp),
            CampReceipts = campReceipts,
            Campaign = RunCampaign.Capture(campaign: root.Campaign),
            Links = links,
        };
    }

    private const int Version = 3;
    private static readonly JsonSerializerOptions _options = new()
    {
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private static RunCampaign RestoreCampaign(RunSnapshotDocument document)
    {
        return RunCampaign.Restore(data: document.Campaign);
    }

    /// <summary>Refuses a null in any list. The caller knows the kind of the element already.</summary>
    private static void ValidateArrayEntries(JsonElement element, JsonValueKind kind)
    {
        if (kind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                JsonElement value = property.Value;
                JsonValueKind inner = value.ValueKind;
                if (inner is JsonValueKind.Object or JsonValueKind.Array)
                {
                    ValidateArrayEntries(element: value, kind: inner);
                }
            }
        }
        else if (kind == JsonValueKind.Array)
        {
            foreach (JsonElement entry in element.EnumerateArray())
            {
                JsonValueKind inner = entry.ValueKind;
                Require(valid: inner != JsonValueKind.Null, problem: "NULL_RECORD");
                if (inner is JsonValueKind.Object or JsonValueKind.Array)
                {
                    ValidateArrayEntries(element: entry, kind: inner);
                }
            }
        }
    }

    private static void ValidateRun(RunPublication root, RunSnapshotDocument document)
    {
        ValidateCounters(document: document);
        var survivors = root.Population.Survivors
                .ToDictionary(keySelector: survivor => survivor.Id, comparer: StringComparer.Ordinal);
        ValidatePopulation(root: root, survivors: survivors, issued: document.Population.IssuedBindings);
        ValidateLoot(root: root, survivors: survivors);
        ValidateCombat(root: root, survivors: survivors);
        ValidateSuccession(root: root, document: document);
        RunCamp.Validate(root: root);
        CampaignChecks.Validate(root: root);
        ValidateReceipts(root: root, document: document, survivors: survivors);
        ValidateLinks(links: document.Links, survivors: survivors);
        Require(valid: ReferenceEquals(objA: root.Inventory, objB: RunQuickReferences.Invalidate(
                inventory: root.Inventory, definitions: root.Definitions)), problem: "QUICK_REFERENCES");
    }
}
