using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Reads what a fight does to a character out of its own row in the public world. The zombies in chunks have the same
/// values in short rows, see <see cref="HostileFights"/>.
/// </summary>
internal static class EquipmentProjectionFights
{
    internal static EquipmentProjectionHit? Hit(JsonElement actor)
    {
        if (Member(actor: actor, name: "Hit") is not { } hit)
        {
            return null;
        }

        string kind = FoundationProtocol.Text(value: hit, name: "Kind");
        string effect = FoundationProtocol.Text(value: hit, name: "Effect");
        int push = hit.GetProperty(propertyName: "Push").GetInt32();
        int number = hit.GetProperty(propertyName: "Number").GetInt32();
        Require(valid: HostileFights.Kinds.Contains(value: kind, comparer: StringComparer.Ordinal)
                && HostileFights.Effects.Contains(value: effect, comparer: StringComparer.Ordinal)
                && push >= 0 && number >= 1);
        return new EquipmentProjectionHit
        {
            At = FoundationEquipmentProjection.Finite(data: hit, field: "At"),
            Kind = kind,
            Heavy = Flag(data: hit, name: "Heavy"),
            Side = Side(data: hit),
            Effect = effect,
            Push = push,
            Number = number,
        };
    }

    internal static EquipmentProjectionFall? Fall(JsonElement actor)
    {
        if (Member(actor: actor, name: "Fall") is not { } fall)
        {
            return null;
        }

        double at = FoundationEquipmentProjection.Finite(data: fall, field: "At");
        double until = FoundationEquipmentProjection.Finite(data: fall, field: "Until");
        Require(valid: until > at);
        return new EquipmentProjectionFall { At = at, Until = until, Side = Side(data: fall) };
    }

    internal static EquipmentProjectionWindUp? WindUp(JsonElement actor)
    {
        if (Member(actor: actor, name: "WindUp") is not { } blow)
        {
            return null;
        }

        double at = FoundationEquipmentProjection.Finite(data: blow, field: "At");
        double lands = FoundationEquipmentProjection.Finite(data: blow, field: "LandsAt");
        string hand = FoundationProtocol.Text(value: blow, name: "Hand");
        Require(valid: lands >= at && hand is "left" or "right");
        return new EquipmentProjectionWindUp { At = at, LandsAt = lands, Hand = hand };
    }

    /// <summary>
    /// Reads whether the shown strike is a heavy blow. Only the strike of one hand can be one.
    /// </summary>
    internal static bool StrikeHeavy(JsonElement actor, string? hand)
    {
        bool heavy = Flag(data: actor, name: "StrikeHeavy");
        Require(valid: !heavy || hand is "left" or "right");
        return heavy;
    }

    /// <summary>Reads a member that is yes or no and nothing else.</summary>
    internal static bool Flag(JsonElement data, string name)
    {
        JsonElement value = data.GetProperty(propertyName: name);
        Require(valid: value.ValueKind is JsonValueKind.True or JsonValueKind.False);
        return value.GetBoolean();
    }

    private static JsonElement? Member(JsonElement actor, string name)
    {
        JsonElement value = actor.GetProperty(propertyName: name);
        return value.ValueKind == JsonValueKind.Null ? null : value;
    }

    private static int Side(JsonElement data)
    {
        int side = data.GetProperty(propertyName: "Side").GetInt32();
        Require(valid: side is -1 or 1);
        return side;
    }

    private static void Require(bool valid)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: "RUN_APPEARANCE_ACTOR");
        }
    }
}
