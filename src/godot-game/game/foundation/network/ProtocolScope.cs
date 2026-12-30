using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Network;

/// <summary>
/// Checks the body and the rows of a view part by its scope: the status, nearby, own, external and window bodies
/// and their items.
/// </summary>
internal static class ProtocolScope
{
    internal static bool ValidScopeBody(FoundationRunFrame frame)
    {
        if (frame.Body is not { } body)
        {
            return false;
        }

        switch (frame.Scope)
        {
            case "status":
                FoundationProtocol.Shape(value: body, names: ["SurvivorId", "Generation", "DeathGeneration", "Status",
                    "OpensAt", "DeathX", "DeathY", "Health", "Stamina", "MaximumHealth", "MaximumStamina", "RootTime",
                    "Teammates", "Hud"]);
                FoundationProtocol.ValidateRows(body: body, member: "Teammates",
                        fields: ["BindingId", "Slot", "SurvivorId"]);
                return frame.Rows.IsEmpty && frame.Token == 0 && frame.Parts == 1
                        && body.GetProperty(propertyName: "Generation").GetInt64() == frame.Epoch
                        && ProtocolHud.ValidHud(hud: body.GetProperty(propertyName: "Hud"), alive: frame.Epoch > 0);
            case "nearby":
                return ValidNearbyPage(frame: frame, body: body);
            case "own":
                FoundationProtocol.Shape(value: body, names: ["SurvivorId", "ContainerId", "Width", "Height", "Quick"]);
                return frame.Epoch > 0 && frame.Token == 0 && ValidOwnControls(body: body)
                        && frame.Rows.All(predicate: ValidPrivateItem);
            case "external":
                return ValidExternal(frame: frame, body: body);
            case "camp":
                return FoundationCampProtocol.ValidCampScope(frame: frame, body: body);
            default:
                FoundationProtocol.Shape(value: body, names: ["ContainerId", "Width", "Height", "Ground"]);
                bool ground = body.GetProperty(propertyName: "Ground").GetBoolean();
                return frame.Epoch > 0 && (FoundationProtocol.WindowScope(scope: frame.Scope, external: true)
                        ? frame.Token > 0 : frame.Token == 0 && !ground)
                        && body.GetProperty(propertyName: "ContainerId").GetInt64() > 0
                        && body.GetProperty(propertyName: "Width").GetInt32() is >= 1 and <= 64
                        && body.GetProperty(propertyName: "Height").GetInt32() is >= 1 and <= 64
                        && frame.Rows.All(predicate: ValidPrivateItem);
        }
    }

    /// <summary>The cells of the largest storage that a view may have, 64 by 64: no storage holds more items.</summary>
    private const int MaximumContentCount = 64 * 64;

    private static bool ValidNearbyPage(FoundationRunFrame frame, JsonElement body)
    {
        FoundationProtocol.Shape(value: body, names: ["Availability", "Page", "Count", "SelectedToken"]);
        const int Size = FoundationSession.NearbyPageSize;
        int count = body.GetProperty(propertyName: "Count").GetInt32();
        int page = body.GetProperty(propertyName: "Page").GetInt32();
        long token = body.GetProperty(propertyName: "SelectedToken").GetInt64();
        string availability = FoundationProtocol.Text(value: body, name: "Availability");
        return frame.Epoch > 0 && frame.Token == 0 && frame.Parts == 1 && page >= 1 && count >= 0 && token >= 0
                && availability is "Ready" or "NoTargets" or "AccessLost"
                && (availability is "AccessLost" || (count == 0) == (availability is "NoTargets"))
                && (token == 0 || availability is "Ready")
                && page <= (count == 0 ? 1 : 1 + (count - 1) / Size)
                && frame.Rows.Length == Math.Min(val1: Size, val2: count - (page - 1) * Size)
                && frame.Rows.All(predicate: ValidNearbyTarget);
    }

    private static bool ValidExternal(FoundationRunFrame frame, JsonElement body)
    {
        FoundationProtocol.Shape(value: body, names: ["Kind", "TargetId", "Page", "PageCount", "ItemPage", "ItemCount",
            "GearCount", "ContainerId", "Width", "Height", "Effect"]);
        string kind = FoundationProtocol.Text(value: body, name: "Kind");
        string target = FoundationProtocol.Text(value: body, name: "TargetId");
        if (frame.Epoch <= 0 || frame.Token <= 0 || kind is not ("Stash" or "Npc" or "Pile" or "Corpse")
                || target.Length is < 1 or > 128 || !ValidPageEffect(body: body)
                || !frame.Rows.All(predicate: ValidPrivateItem))
        {
            return false;
        }

        if (body.GetProperty(propertyName: "ContainerId").ValueKind == JsonValueKind.Null
                && kind is "Pile" or "Corpse")
        {
            return ValidExternalLoosePage(frame: frame, body: body, kind: kind, target: target);
        }

        return body.GetProperty(propertyName: "ItemPage").ValueKind == JsonValueKind.Null
                && body.GetProperty(propertyName: "ItemCount").ValueKind == JsonValueKind.Null
                && body.GetProperty(propertyName: "GearCount").ValueKind == JsonValueKind.Null;
    }

    private static bool ValidExternalLoosePage(FoundationRunFrame frame, JsonElement body, string kind,
            string target)
    {
        int held = body.GetProperty(propertyName: "GearCount").GetInt32();
        if (FoundationProtocol.ExternalLoosePageLength(body: body) is not { } loose || held < 0
                || held > (kind is "Corpse" ? FoundationInventoryInteraction.Slots.Length : 0))
        {
            return false;
        }

        int items = frame.Rows.Count(predicate: FoundationProtocol.IsLooseItem);
        return items <= loose && frame.Rows.Length - items <= held
                && (frame.Parts == 1 ? items == loose && frame.Rows.Length - items == held : !frame.Rows.IsEmpty)
                && frame.Rows.All(predicate: row => ExternalLooseRow(row: row, target: target));
    }

    private static bool ExternalLooseRow(JsonElement row, string target)
    {
        JsonElement location = row.GetProperty(propertyName: "Location");
        return FoundationProtocol.Text(value: location, name: "Kind") is "ground" or "corpse"
                && StringComparer.Ordinal.Equals(x: FoundationProtocol.Text(value: location, name: "TargetId"),
                        y: target);
    }

    private static bool ValidPageEffect(JsonElement body)
    {
        JsonElement effect = body.GetProperty(propertyName: "Effect");
        if (effect.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        FoundationProtocol.Shape(value: effect, names: ["Sequence", "PageNumber", "MorePages", "Mask"]);
        int page = body.GetProperty(propertyName: "Page").GetInt32();
        int first = effect.GetProperty(propertyName: "PageNumber").GetInt32();
        return FoundationProtocol.Text(value: body, name: "Kind") is "Stash" && first == page
                && effect.GetProperty(propertyName: "Sequence").GetInt64() > 0
                && effect.GetProperty(propertyName: "MorePages").GetInt32() >= 0
                && FoundationProtocol.ReadStashEffectMask(body: body, effect: effect) is not null;
    }

    private static bool ValidOwnControls(JsonElement body)
    {
        FoundationProtocol.ValidateRows(body: body, member: "Quick", fields: ["Slot", "ItemId", "Stamp"]);
        return body.GetProperty(propertyName: "Quick").EnumerateArray().All(predicate: quick =>
                quick.GetProperty(propertyName: "Slot").GetInt32() is >= 1 and <= 4
                        && quick.GetProperty(propertyName: "ItemId").GetInt64() > 0
                        && quick.GetProperty(propertyName: "Stamp").GetString() is null or { Length: 64 });
    }

    private static bool ValidNearbyTarget(JsonElement target)
    {
        FoundationProtocol.Shape(value: target, names: ["Kind", "Id"]);
        return FoundationProtocol.Text(value: target, name: "Kind") is "Stash" or "Npc" or "Pile" or "Corpse"
                && FoundationProtocol.Text(value: target, name: "Id").Length is >= 1 and <= 128;
    }

    private static bool ValidPrivateItem(JsonElement row)
    {
        FoundationProtocol.Shape(value: row, names: ["Id", "DefinitionId", "Quantity", "Condition", "StorageWidth",
            "StorageHeight", "FootprintWidth", "FootprintHeight", "CanonicalIcon", "Rotatable", "MaxStack",
            "MaximumCondition", "Legacy", "Location", "Stamp", "WeightKilograms", "EquipmentSlot", "Food",
            "ContentCount"]);
        JsonElement location = row.GetProperty(propertyName: "Location");
        string kind = FoundationProtocol.Text(value: location, name: "Kind");
        switch (kind)
        {
            case "equipment" or "corpse":
                FoundationProtocol.Shape(value: location, names: ["Kind", "TargetId", "Slot"]);
                break;
            case "ground":
                FoundationProtocol.Shape(value: location, names: ["Kind", "TargetId"]);
                break;
            case "stash" or "container":
                FoundationProtocol.Shape(value: location, names: ["Kind", "GridId", "X", "Y", "Rotated", "Width",
                    "Height"]);
                break;
            default:
                return false;
        }

        return row.GetProperty(propertyName: "Id").GetInt64() > 0
                && row.GetProperty(propertyName: "Quantity").GetInt32() is >= 1 and <= 10000
                && row.GetProperty(propertyName: "FootprintWidth").GetInt32() is >= 1 and <= 64
                && row.GetProperty(propertyName: "FootprintHeight").GetInt32() is >= 1 and <= 64
                && FoundationProtocol.Text(value: row, name: "DefinitionId").Length is >= 1 and <= 128
                && FoundationProtocol.Text(value: row, name: "Stamp").Length == 64 && ValidContentCount(row: row);
    }

    /// <summary>
    /// Checks how many items lie directly inside an item. A container tells a whole number from 0 to the cells of the
    /// largest storage; an item without storage tells null.
    /// </summary>
    private static bool ValidContentCount(JsonElement row)
    {
        JsonElement count = row.GetProperty(propertyName: "ContentCount");
        return row.GetProperty(propertyName: "StorageWidth").ValueKind is JsonValueKind.Null
                ? count.ValueKind is JsonValueKind.Null
                : count.ValueKind is JsonValueKind.Number && count.TryGetInt32(value: out int items)
                        && items is >= 0 and <= MaximumContentCount;
    }
}
