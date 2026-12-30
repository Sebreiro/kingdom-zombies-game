using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Rig;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>Maps the committed public appearance into bounded authored composition values.</summary>
internal static class FoundationEquipmentProjection
{
    internal static EquipmentProjectionFrame Read(long revision, JsonElement world)
    {
        long elapsed = world.GetProperty(propertyName: "Elapsed").GetInt64();
        if (elapsed < 0)
        {
            throw new InvalidDataException(message: "RUN_APPEARANCE_ELAPSED");
        }

        ImmutableArray<EquipmentProjectionSubject> actors = [.. world.GetProperty(propertyName: "Actors")
                .EnumerateArray().Select(selector: Live),
            .. EquipmentProjectionZombies.Read(world: world, collection: "Hostiles")];
        ImmutableArray<EquipmentProjectionSubject> corpses = [.. world.GetProperty(propertyName: "Corpses")
                .EnumerateArray().Select(selector: Dead),
            .. EquipmentProjectionZombies.Read(world: world, collection: "Bodies")];
        ImmutableArray<EquipmentProjectionArrow> arrows = [.. world.GetProperty(propertyName: "Arrows").EnumerateArray()
                .Select(selector: ArrowFrom),
            .. world.GetProperty(propertyName: "Spits").EnumerateArray().Select(selector: ArrowFrom)
                    .Select(selector: spit => spit with { Type = "Spit" })];
        ImmutableArray<EquipmentProjectionImpact> impacts = [.. world.GetProperty(propertyName: "Impacts")
                .EnumerateArray().Select(selector: ImpactFrom)];
        int actorCount = actors.Select(selector: actor => actor.Id).Distinct(comparer: StringComparer.Ordinal).Count();
        int corpseCount = corpses.Select(selector: corpse => corpse.Id)
                .Distinct(comparer: StringComparer.Ordinal).Count();
        int arrowCount = arrows.Select(selector: arrow => arrow.Id).Distinct().Count();
        int impactCount = impacts.Select(selector: impact => impact.Id).Distinct().Count();
        if (actorCount != actors.Length || corpseCount != corpses.Length || arrowCount != arrows.Length
                || impactCount != impacts.Length)
        {
            throw new InvalidDataException(message: "RUN_APPEARANCE_DUPLICATE");
        }

        return new EquipmentProjectionFrame(revision: revision, elapsed: elapsed,
                origin: world.GetProperty(propertyName: "OriginX").GetInt64(),
                ground: world.GetProperty(propertyName: "Ground").GetInt64(),
                actors: actors, corpses: corpses, arrows: arrows, impacts: impacts);
    }

    internal static (double angle, int facing) BowAngle(double dx, double dy, int facing)
    {
        if (!double.IsFinite(d: dx) || !double.IsFinite(d: dy) || (dx == 0 && dy == 0))
        {
            return (0, facing);
        }

        return (Math.Atan2(y: dy, x: Math.Abs(value: dx)), dx < 0 ? -1 : dx > 0 ? 1 : facing);
    }

    internal static bool HasBow(EquipmentProjectionSubject subject)
    {
        return subject.Left.Item is "IT-07" || subject.Right.Item is "IT-07";
    }

    /// <summary>Gets whether the hands can draw: a bow that is not broken with arrows in the other hand.</summary>
    internal static bool CanDraw(EquipmentProjectionSubject subject)
    {
        return subject.ArrowReady && !(subject.Left is { Item: "IT-07", Broken: true }
                || subject.Right is { Item: "IT-07", Broken: true });
    }

    internal static JsonElement Fits(EquipmentProjectionSubject subject)
    {
        var map = subject.Layers.ToDictionary(keySelector: layer => layer.Slot,
                elementSelector: layer => layer.Item, comparer: StringComparer.Ordinal);
        return JsonSerializer.SerializeToElement(value: map);
    }

    internal static JsonElement Wear(EquipmentProjectionSubject subject)
    {
        var map = subject.Layers.ToDictionary(keySelector: layer => layer.Slot,
                elementSelector: layer => layer.Item, comparer: StringComparer.Ordinal);
        if (subject.Crowned)
        {
            map.Add(key: "crown", value: "K21");
        }

        return JsonSerializer.SerializeToElement(value: map);
    }

    /// <summary>
    /// Maps the equipped items of the own inventory to the layers of the survivor figure, in drawing order. Items in
    /// the hands have slots of their own and give no layer. An item that fits no layer is left out, not refused,
    /// because the inventory must open even then.
    /// </summary>
    internal static ImmutableArray<EquipmentProjectionLayer> Worn(IEnumerable<InventoryModelItem> equipment)
    {
        var worn = new Dictionary<string, EquipmentProjectionLayer>(comparer: StringComparer.Ordinal);
        foreach (InventoryModelItem item in equipment)
        {
            string slot = FitSlot(slot: item.Location.Slot ?? "");
            if (slot is not ("left" or "right") && Allowed(slot: slot, item: item.Definition))
            {
                _ = worn.TryAdd(key: slot, value: new EquipmentProjectionLayer(slot: slot, item: item.Definition,
                        broken: item.Condition <= 0));
            }
        }

        return [.. _fittedOrder.Where(predicate: worn.ContainsKey).Select(selector: slot => worn[slot])];
    }

    /// <summary>Reads a number that a time or a place can have.</summary>
    internal static double Finite(JsonElement data, string field)
    {
        double value = data.GetProperty(propertyName: field).GetDouble();
        if (!double.IsFinite(d: value) || Math.Abs(value: value) > (double)decimal.MaxValue)
        {
            throw new InvalidDataException(message: "RUN_APPEARANCE_NUMBER " + field);
        }

        return value;
    }

    private static readonly string[] _fittedOrder =
    [
        "headwear", "face", "torso", "legs", "armor", "gloves", "boots", "backpack", "belt", "cloak", "left",
        "right",
    ];

    private static EquipmentProjectionSubject Live(JsonElement data)
    {
        string id = Text(data: data, field: "Id");
        bool hostile = data.GetProperty(propertyName: "Hostile").GetBoolean();
        JsonElement binding = data.GetProperty(propertyName: "BindingId");
        string movement = Text(data: data, field: "Movement");
        double? aimX = Number(data: data, field: "AimX");
        double? aimY = Number(data: data, field: "AimY");
        double? drawAt = Number(data: data, field: "DrawAt");
        double? drawUntil = Number(data: data, field: "DrawUntil");
        int fatigue = data.GetProperty(propertyName: "Fatigue").GetInt32();
        double? strikeAt = Number(data: data, field: "StrikeAt");
        JsonElement hand = data.GetProperty(propertyName: "StrikeHand");
        JsonElement turn = data.GetProperty(propertyName: "StrikeTurn");
        if (binding.ValueKind is not (JsonValueKind.String or JsonValueKind.Null)
                || movement is not ("idle" or "walk" or "back" or "faster" or "jump") || aimX.HasValue != aimY.HasValue
                || drawAt.HasValue != drawUntil.HasValue || drawAt.HasValue && (drawUntil <= drawAt || !aimX.HasValue)
                || fatigue is not (0 or 50 or 60 or 70 or 80 or 90 or 100)
                || hand.ValueKind is not (JsonValueKind.String or JsonValueKind.Null)
                || hand.GetString() is not (null or "left" or "right" or "both")
                || hand.ValueKind is JsonValueKind.String && !strikeAt.HasValue
                || turn.ValueKind != (hand.ValueKind is JsonValueKind.String ? JsonValueKind.Number
                        : JsonValueKind.Null))
        {
            throw new InvalidDataException(message: "RUN_APPEARANCE_ACTOR");
        }

        ImmutableArray<EquipmentProjectionLayer> layers = Layers(data: data);
        return new EquipmentProjectionSubject(id: id, body: RigBodies.For(archetype: null, hostile: hostile),
                at: Contact(data: data), facing: Facing(data: data), layers: layers,
                crowned: binding.ValueKind is JsonValueKind.String && !hostile, hostile: hostile,
                movement: movement, strikeAt: strikeAt,
                strikeUntil: Number(data: data, field: "StrikeUntil"), aim: aimX.HasValue && aimY.HasValue
                        ? (aimX.Value, aimY.Value) : null, flinchAt: Number(data: data, field: "FlinchAt"),
                arrowReady: data.GetProperty(propertyName: "ArrowReady").GetBoolean())
        {
            Binding = binding.GetString(),
            DrawAt = drawAt,
            DrawUntil = drawUntil,
            BagAt = Number(data: data, field: "BagAt"),
            BagOpen = data.GetProperty(propertyName: "BagOpen").GetBoolean(),
            EatAt = Number(data: data, field: "EatAt"),
            ReachAt = Number(data: data, field: "ReachAt"),
            Strike = data.GetProperty(propertyName: "Strike").GetInt32(),
            StrikeHand = hand.GetString(),
            StrikeTurn = turn.ValueKind is JsonValueKind.Number ? turn.GetInt32() : null,
            LeftShieldUp = ShieldUp(data: data, layers: layers, hand: "left"),
            RightShieldUp = ShieldUp(data: data, layers: layers, hand: "right"),
            StrikeHeavy = EquipmentProjectionFights.StrikeHeavy(actor: data, hand: hand.GetString()),
            WindUp = EquipmentProjectionFights.WindUp(actor: data),
            ShoveAt = Number(data: data, field: "ShoveAt"),
            Hit = EquipmentProjectionFights.Hit(actor: data),
            Fall = EquipmentProjectionFights.Fall(actor: data),
            Hurt = EquipmentProjectionFights.Flag(data: data, name: "Hurt"),
            Stamina = 100 - fatigue,
        };
    }

    /// <summary>
    /// Reads whether the shield of a hand is up: yes or no and nothing else. A raised shield needs a thing in that
    /// hand that is not broken.
    /// </summary>
    private static bool ShieldUp(JsonElement data, ImmutableArray<EquipmentProjectionLayer> layers, string hand)
    {
        return data.GetProperty(propertyName: hand is "left" ? "LeftShieldUp" : "RightShieldUp").ValueKind switch
        {
            JsonValueKind.False => false,
            JsonValueKind.True when layers.Any(predicate: layer => !layer.Broken
                    && StringComparer.Ordinal.Equals(x: layer.Slot, y: hand)) => true,
            _ => throw new InvalidDataException(message: "RUN_APPEARANCE_ACTOR"),
        };
    }

    private static EquipmentProjectionSubject Dead(JsonElement data)
    {
        bool hostile = data.GetProperty(propertyName: "Hostile").GetBoolean();
        string survivor = Text(data: data, field: "SurvivorId");
        return new EquipmentProjectionSubject(id: Text(data: data, field: "Id"),
                body: RigBodies.For(archetype: null, hostile: hostile),
                at: Contact(data: data),
                facing: Facing(data: data), layers: Layers(data: data), crowned: false, hostile: hostile,
                movement: "idle", diedAt: Finite(data: data, field: "At"))
        {
            Survivor = survivor,
        };
    }

    private static EquipmentProjectionArrow ArrowFrom(JsonElement data)
    {
        return new EquipmentProjectionArrow(id: data.GetProperty(propertyName: "Id").GetInt64(),
                at: Contact(data: data),
                velocity: (Finite(data: data, field: "VelocityX"), Finite(data: data, field: "VelocityY")));
    }

    private static EquipmentProjectionImpact ImpactFrom(JsonElement data)
    {
        string kind = Text(data: data, field: "Kind");
        string type = Text(data: data, field: "Type");
        bool nameless = data.GetProperty(propertyName: "TargetId").ValueKind == JsonValueKind.Null;
        if (kind is not ("Terrain" or "Defense" or "Survivor" or "Shield" or "Wildlife" or "Portal")
                || type is not ("Arrow" or "Spit") || nameless && kind is not ("Survivor" or "Shield"))
        {
            throw new InvalidDataException(message: "RUN_APPEARANCE_IMPACT");
        }

        return new EquipmentProjectionImpact(id: data.GetProperty(propertyName: "Id").GetInt64(),
                at: Contact(data: data),
                velocity: (Finite(data: data, field: "VelocityX"), Finite(data: data, field: "VelocityY")),
                kind: kind, target: nameless ? "" : Text(data: data, field: "TargetId"),
                time: Finite(data: data, field: "At"))
        {
            Type = type,
        };
    }

    private static ImmutableArray<EquipmentProjectionLayer> Layers(JsonElement data)
    {
        var recognized = new Dictionary<string, EquipmentProjectionLayer>(comparer: StringComparer.Ordinal);
        foreach (JsonElement item in data.GetProperty(propertyName: "Equipment").EnumerateArray())
        {
            string slot = FitSlot(slot: Text(data: item, field: "Slot"));
            string definition = Text(data: item, field: "DefinitionId");
            if (!Allowed(slot: slot, item: definition) || !recognized.TryAdd(key: slot,
                    value: new EquipmentProjectionLayer(slot: slot, item: definition,
                            broken: item.GetProperty(propertyName: "Broken").GetBoolean())))
            {
                throw new InvalidDataException(message: "RUN_APPEARANCE_FIT " + slot + " " + definition);
            }
        }

        return [.. _fittedOrder.Where(predicate: recognized.ContainsKey)
                .Select(selector: slot => recognized[slot])];
    }

    private static bool Allowed(string slot, string item)
    {
        return slot switch
        {
            "headwear" => item is "IT-14" or "IT-18",
            "face" => item is "IT-15",
            "torso" => item is "IT-11" or "IT-13",
            "legs" => item is "IT-12",
            "armor" => item is "IT-19" or "IT-20",
            "gloves" => item is "IT-16",
            "boots" => item is "IT-17",
            "backpack" => item is "IT-23" or "IT-24",
            "belt" => item is "IT-21",
            "cloak" => item is "IT-30",
            "left" or "right" => item is "IT-02" or "IT-03" or "IT-04" or "IT-05" or "IT-06"
                    or "IT-07" or "IT-08" or "IT-09" or "IT-10" or "IT-25" or "IT-26" or "IT-28"
                    or "IT-31",
            _ => false,
        };
    }

    private static string FitSlot(string slot)
    {
        return slot switch
        {
            "torso-clothing" => "torso",
            "body-armor" => "armor",
            "left-hand" => "left",
            "right-hand" => "right",
            _ => slot,
        };
    }

    private static string Text(JsonElement data, string field)
    {
        return data.GetProperty(propertyName: field).GetString()
                ?? throw new InvalidDataException(message: "RUN_APPEARANCE_TEXT " + field);
    }

    private static double? Number(JsonElement data, string field)
    {
        JsonElement value = data.GetProperty(propertyName: field);
        return value.ValueKind == JsonValueKind.Null ? null : Finite(data: data, field: field);
    }

    private static int Facing(JsonElement data)
    {
        int facing = data.GetProperty(propertyName: "Facing").GetInt32();
        return facing is -1 or 1 ? facing : throw new InvalidDataException(message: "RUN_APPEARANCE_FACING");
    }

    private static (double x, double y) Contact(JsonElement data)
    {
        return (Finite(data: data, field: "X"), Finite(data: data, field: "Y"));
    }
}
