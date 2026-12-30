using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Foundation.Network;

/// <summary>
/// Checks the HUD body of a status frame: its scalars, its numbers and the held items.
/// </summary>
internal static class ProtocolHud
{
    internal static bool ValidHud(JsonElement hud, bool alive)
    {
        if (!alive)
        {
            return hud.ValueKind == JsonValueKind.Null;
        }

        FoundationProtocol.Shape(value: hud, names: ["Rest", "Weight", "Load", "Speed", "Cost", "Soft", "Severe",
            "Money", "Left", "Right", "LeftAttack", "RightAttack", "LeftShieldUp", "RightShieldUp", "Ammo",
            "AttackAt", "AttackReady", "LeftAt", "LeftReady", "RightAt", "RightReady", "FoodAt", "FoodReady",
            "FlinchAt", "SprintBlock", "Food", "HeavyHand", "HeavyLands", "ShoveAt", "ShoveReady", "StaggerUntil",
            "DownAt", "DownUntil"]);
        JsonElement slots = hud.GetProperty(propertyName: "Food");
        return ValidHudScalars(hud: hud) && ValidFight(hud: hud) && slots.ValueKind == JsonValueKind.Array
                && slots.GetArrayLength() == 4
                && ValidHudItem(item: hud.GetProperty(propertyName: "Left"))
                && ValidHudItem(item: hud.GetProperty(propertyName: "Right"))
                && ValidShield(hud: hud, flag: "LeftShieldUp", hand: "Left")
                && ValidShield(hud: hud, flag: "RightShieldUp", hand: "Right")
                && slots.EnumerateArray().All(predicate: ValidHudItem);
    }

    /// <summary>
    /// Checks the members of a fight that belong together: a heavy blow has its hand and its landing time, and a shove
    /// and a fall have their beginning and their end.
    /// </summary>
    private static bool ValidFight(JsonElement hud)
    {
        JsonElement hand = hud.GetProperty(propertyName: "HeavyHand");
        bool named = hand.ValueKind is JsonValueKind.String && hand.GetString() is "left" or "right";
        return (named || hand.ValueKind is JsonValueKind.Null)
                && Together(hud: hud, first: "HeavyHand", second: "HeavyLands")
                && Together(hud: hud, first: "ShoveAt", second: "ShoveReady")
                && Together(hud: hud, first: "DownAt", second: "DownUntil");
    }

    private static bool Together(JsonElement hud, string first, string second)
    {
        return hud.GetProperty(propertyName: first).ValueKind is JsonValueKind.Null
                == hud.GetProperty(propertyName: second).ValueKind is JsonValueKind.Null;
    }

    /// <summary>
    /// Checks the flag of a raised shield: true or false, and true only while the hand holds a thing that is not
    /// broken. A thing without a condition is none that can be held up.
    /// </summary>
    private static bool ValidShield(JsonElement hud, string flag, string hand)
    {
        JsonElement raised = hud.GetProperty(propertyName: flag);
        return raised.ValueKind is JsonValueKind.False || raised.ValueKind is JsonValueKind.True
                && hud.GetProperty(propertyName: hand) is { ValueKind: JsonValueKind.Object } item
                && item.GetProperty(propertyName: "Condition") is { ValueKind: JsonValueKind.Number } condition
                && condition.GetDecimal() > 0;
    }

    private static bool ValidHudScalars(JsonElement hud)
    {
        JsonElement ammo = hud.GetProperty(propertyName: "Ammo");
        return FoundationProtocol.Text(value: hud, name: "Rest") is "Unsafe" or "Resting" or "Recovering"
                && FoundationProtocol.Text(value: hud, name: "Load") is "Normal" or "Heavy" or "Overloaded"
                && FoundationProtocol.Text(value: hud, name: "SprintBlock") is "None" or "Overloaded"
                        or "InsufficientStamina"
                && hud.GetProperty(propertyName: "Money").GetInt64() >= 0
                && (ammo.ValueKind == JsonValueKind.Null || ammo.GetInt32() is >= 0 and <= 10000)
                && hud.GetProperty(propertyName: "LeftAttack").ValueKind is JsonValueKind.True or JsonValueKind.False
                && hud.GetProperty(propertyName: "RightAttack").ValueKind is JsonValueKind.True or JsonValueKind.False
                && ValidHudNumbers(data: hud);
    }

    private static bool ValidHudNumbers(JsonElement data)
    {
        string[] required = ["Weight", "Speed", "Cost", "Soft", "Severe"];
        string[] optional = ["AttackAt", "AttackReady", "LeftAt", "LeftReady", "RightAt", "RightReady", "FoodAt",
            "FoodReady", "FlinchAt", "HeavyLands", "ShoveAt", "ShoveReady", "StaggerUntil", "DownAt", "DownUntil"];
        return required.All(predicate: name => NonnegativeNumber(value: data.GetProperty(propertyName: name)))
                && optional.All(predicate: name => OptionalNonnegative(value: data.GetProperty(propertyName: name)));
    }

    private static bool NonnegativeNumber(JsonElement value)
    {
        return value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(value: out decimal available)
                && available >= 0;
    }

    private static bool OptionalNonnegative(JsonElement value)
    {
        return value.ValueKind == JsonValueKind.Null || NonnegativeNumber(value: value);
    }

    private static bool ValidHudItem(JsonElement item)
    {
        if (item.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        FoundationProtocol.Shape(value: item, names: ["Id", "DefinitionId", "CanonicalIcon", "Quantity", "Condition",
            "MaximumCondition"]);
        return item.GetProperty(propertyName: "Id").GetInt64() > 0
                && item.GetProperty(propertyName: "Quantity").GetInt32() is >= 1 and <= 10000
                && FoundationProtocol.Text(value: item, name: "DefinitionId").Length is >= 1 and <= 128
                && FoundationProtocol.Text(value: item, name: "CanonicalIcon").Length is >= 1 and <= 128
                && OptionalNonnegative(value: item.GetProperty(propertyName: "Condition"))
                && OptionalNonnegative(value: item.GetProperty(propertyName: "MaximumCondition"));
    }
}
