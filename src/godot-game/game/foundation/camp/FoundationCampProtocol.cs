using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds the engine-free camp wire tables and validators: the public clock header, the eight public camp
/// collections and the private camp scope. Validation checks types and domains only, never feature semantics.
/// </summary>
internal static class FoundationCampProtocol
{
    internal static ImmutableArray<string> Collections { get; } =
            ["Sites", "Portals", "Plants", "Wildlife", "People", "Guards", "CampEvents", "Works"];
    internal static ImmutableArray<string> ClockFields { get; } = ["Day", "Night", "PhaseStartedAt", "PhaseEndsAt"];
    internal static ImmutableArray<string> SiteFields { get; } =
    [
        "Id", "Kind", "Side", "X", "Tier", "State", "Health", "Maximum", "Order", "OrderTier", "WorkDone",
        "WorkTotal", "Workers", "Waiting",
    ];
    internal static ImmutableArray<string> PortalFields { get; } = ["Id", "X", "Active"];
    internal static ImmutableArray<string> PlantFields { get; } = ["Id", "Food", "X", "Stock"];
    internal static ImmutableArray<string> WildlifeFields { get; } = ["Id", "Species", "X", "Facing"];
    internal static ImmutableArray<string> PeopleFields { get; } =
            ["Id", "Ordinal", "Role", "Activity", "TargetId", "Reason", "AtMainBuilding", "ControllerSlot"];
    internal static ImmutableArray<string> GuardFields { get; } = ["Id", "StructureId", "TargetId"];
    internal static ImmutableArray<string> EventFields { get; } = ["Id", "Kind", "At", "Subject"];
    internal static ImmutableArray<string> CampScopeFields { get; } =
    [
        "AtMainBuilding", "StashMoney", "Foods", "Tools", "Population", "PopulationCap",
    ];
    internal static ImmutableArray<string> FoodFields { get; } = ["DefinitionId", "Stock"];
    internal static ImmutableArray<string> ToolFields { get; } = ["Role", "Stock"];
    internal static ImmutableArray<string> EligibilityFields { get; } = ["Kind", "TargetId", "Price", "Status"];
    internal static ImmutableArray<string> ActionKinds { get; } =
    [
        "camp-recruit", "camp-role", "camp-sell", "camp-build", "camp-upgrade", "camp-repair", "camp-rebuild",
        "camp-clear",
        "camp-bell",
        "camp-craft",
        "camp-uncraft",
    ];
    internal static ImmutableArray<string> SiteKinds { get; } =
            ["Main", "Wall", "Tower", "Clearing", "Barracks", "Sawmill", "Workshop"];
    internal static ImmutableArray<string> Sides { get; } = ["Left", "Right", "Center"];
    internal static ImmutableArray<string> SiteStates { get; } = ["Unbuilt", "Frame", "Completed", "Destroyed"];
    internal static ImmutableArray<string> OrderKinds { get; } =
            ["Construction", "Upgrade", "Repair", "Rebuild", "Clearing"];
    internal static ImmutableArray<string> WaitingReasons { get; } = ["Worker", "Danger", "Night", "Route"];
    internal static ImmutableArray<string> Activities { get; } =
    [
        "Idle", "Returning", "Depositing", "WaitingForEquipment", "CollectingEquipment", "RestockingFood",
        "RestockingArrows", "Eating", "Gathering", "Hunting", "Delivering", "Hauling", "Building", "Repairing",
        "Clearing", "Guarding", "Fleeing", "Defending", "Retreating",
        "Sheltering",
        "Mustering",
        "Sawing",
        "Crafting",
        "Foraging",
    ];
    internal static ImmutableArray<string> Interruptions { get; } = ["Danger", "Nightfall"];
    internal static ImmutableArray<string> EventKinds { get; } =
    [
        "Dawn", "Nightfall", "Payment", "SaleProceeds", "Recruited", "JobAssigned", "OrderAccepted",
        "OrderCompleted", "OrderEnded", "InterruptedDanger", "InterruptedNightfall",
        "AlarmRung", "AlarmEnded",
    ];
    internal static ImmutableArray<string> Statuses { get; } =
    [
        "Accepted", "AccessLost", "StaleRequest", "InvalidAction", "Unavailable", "Rejected", "OutOfReach",
        "SurvivorGone", "InsufficientMoney", "PopulationLimit", "Controlled",
        "StaleQuote", "InvalidQuantity", "TierRequired", "TreesBlock", "PortalBlocks", "OrderInProgress",
        "FullHealth", "HighestTier", "Destroyed", "NotEligible",
        "JobFull",
        "AlarmActive",
        "QueueFull",
        "JobChanged",
    ];

    internal static bool IsCollection(string name)
    {
        return Collections.Contains(item: name, equalityComparer: StringComparer.Ordinal);
    }

    /// <summary>Validates the public clock header or throws an InvalidDataException with a WIRE_ code.</summary>
    internal static void ValidateClock(JsonElement clock)
    {
        FoundationProtocol.Shape(value: clock, names: Fields(names: ClockFields));
        long started = Integer(value: clock, name: "PhaseStartedAt");
        Require(valid: Integer(value: clock, name: "Day") >= 1 && started >= 0
                && (OptionalInteger(value: clock, name: "PhaseEndsAt") is not { } ends || ends >= started),
                code: "WIRE_CAMP_CLOCK");
        _ = Flag(value: clock, name: "Night");
    }

    /// <summary>Validates one public camp row of the named collection or throws an InvalidDataException.</summary>
    internal static void ValidateRow(string collection, JsonElement row)
    {
        switch (collection)
        {
            case "Sites":
                ValidateSite(row: row);
                break;
            case "Portals":
                FoundationProtocol.Shape(value: row, names: Fields(names: PortalFields));
                _ = (Id(value: row, name: "Id"), Integer(value: row, name: "X"), Flag(value: row, name: "Active"));
                break;
            case "Plants":
                FoundationProtocol.Shape(value: row, names: Fields(names: PlantFields));
                _ = (Id(value: row, name: "Id"), Id(value: row, name: "Food"), Integer(value: row, name: "X"));
                Require(valid: Integer(value: row, name: "Stock") >= 0, code: "WIRE_CAMP_PLANT");
                break;
            case "Wildlife":
                FoundationProtocol.Shape(value: row, names: Fields(names: WildlifeFields));
                _ = (Id(value: row, name: "Id"), Id(value: row, name: "Species"), Number(value: row, name: "X"));
                Require(valid: Integer(value: row, name: "Facing") is -1 or 1, code: "WIRE_CAMP_WILDLIFE");
                break;
            case "People":
                ValidatePerson(row: row);
                break;
            case "Guards":
                FoundationProtocol.Shape(value: row, names: Fields(names: GuardFields));
                _ = (Id(value: row, name: "Id"), Id(value: row, name: "StructureId"),
                        OptionalId(value: row, name: "TargetId"));
                break;
            case "Works":
                CampWorksProtocol.ValidateRow(row: row);
                break;
            case "CampEvents":
                FoundationProtocol.Shape(value: row, names: Fields(names: EventFields));
                Require(valid: Integer(value: row, name: "Id") >= 1 && Integer(value: row, name: "At") >= 0,
                        code: "WIRE_CAMP_EVENT");
                _ = (Name(value: row, name: "Kind", vocabulary: EventKinds), Id(value: row, name: "Subject"));
                break;
            default:
                throw new InvalidDataException(message: "WIRE_CAMP_COLLECTION");
        }
    }

    /// <summary>
    /// Validates one private camp scope frame: a living epoch, token 0, stash values and Tools only at the main
    /// building, all-or-none counts, and eligibility rows that are in reach and unique by kind and target.
    /// </summary>
    internal static bool ValidCampScope(FoundationRunFrame frame, JsonElement body)
    {
        FoundationProtocol.Shape(value: body, names: Fields(names: CampScopeFields));
        bool atMain = Flag(value: body, name: "AtMainBuilding");
        JsonElement money = body.GetProperty(propertyName: "StashMoney");
        JsonElement foods = body.GetProperty(propertyName: "Foods");
        if (frame.Epoch <= 0 || frame.Token != 0 || !ValidStash(atMain: atMain, money: money, foods: foods)
                || !ValidTools(atMain: atMain, tools: body.GetProperty(propertyName: "Tools"))
                || !ValidCounts(body: body))
        {
            return false;
        }

        var pairs = new HashSet<(string kind, string? target)>();
        foreach (JsonElement row in frame.Rows)
        {
            FoundationProtocol.Shape(value: row, names: Fields(names: EligibilityFields));
            string kind = Name(value: row, name: "Kind", vocabulary: ActionKinds);
            string? target = OptionalId(value: row, name: "TargetId");
            if (OptionalInteger(value: row, name: "Price") is < 0
                    || Name(value: row, name: "Status", vocabulary: Statuses) is "OutOfReach"
                    || !pairs.Add(item: (kind, target)))
            {
                return false;
            }
        }

        return true;
    }

    private const int MaximumText = 128;
    private const int MaximumTools = 32;

    private static void ValidateSite(JsonElement row)
    {
        FoundationProtocol.Shape(value: row, names: Fields(names: SiteFields));
        _ = (Id(value: row, name: "Id"), Name(value: row, name: "Kind", vocabulary: SiteKinds),
                Name(value: row, name: "Side", vocabulary: Sides), Integer(value: row, name: "X"),
                Name(value: row, name: "State", vocabulary: SiteStates),
                OptionalName(value: row, name: "Order", vocabulary: OrderKinds),
                OptionalName(value: row, name: "Waiting", vocabulary: WaitingReasons));
        Require(valid: Integer(value: row, name: "Tier") is >= 0 and <= 3
                && OptionalInteger(value: row, name: "OrderTier") is null or (>= 1 and <= 3)
                && Integer(value: row, name: "Workers") >= 0
                && OptionalNumber(value: row, name: "Health") is null or >= 0
                && OptionalNumber(value: row, name: "WorkDone") is null or >= 0
                && OptionalNumber(value: row, name: "Maximum") is null or > 0
                && OptionalNumber(value: row, name: "WorkTotal") is null or > 0, code: "WIRE_CAMP_SITE");
    }

    private static void ValidatePerson(JsonElement row)
    {
        FoundationProtocol.Shape(value: row, names: Fields(names: PeopleFields));
        _ = (Id(value: row, name: "Id"), Id(value: row, name: "Role"),
                Name(value: row, name: "Activity", vocabulary: Activities), OptionalId(value: row, name: "TargetId"),
                OptionalName(value: row, name: "Reason", vocabulary: Interruptions),
                Flag(value: row, name: "AtMainBuilding"));
        Require(valid: Integer(value: row, name: "Ordinal") >= 1
                && OptionalInteger(value: row, name: "ControllerSlot") is null or (>= 1 and <= 4),
                code: "WIRE_CAMP_PERSON");
    }

    private static bool ValidStash(bool atMain, JsonElement money, JsonElement foods)
    {
        if (!atMain)
        {
            return money.ValueKind == JsonValueKind.Null && foods.ValueKind == JsonValueKind.Null;
        }

        if (money.ValueKind != JsonValueKind.Number || !money.TryGetInt64(value: out long amount) || amount < 0
                || foods.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement food in foods.EnumerateArray())
        {
            FoundationProtocol.Shape(value: food, names: Fields(names: FoodFields));
            if (!seen.Add(item: Id(value: food, name: "DefinitionId")) || Integer(value: food, name: "Stock") < 0)
            {
                return false;
            }
        }

        return true;
    }

    private static bool ValidCounts(JsonElement body)
    {
        long?[] counts =
        [
            OptionalInteger(value: body, name: "Population"), OptionalInteger(value: body, name: "PopulationCap"),
        ];
        return counts.All(predicate: count => count is null) || counts.All(predicate: count => count is >= 0);
    }

    /// <summary>
    /// Checks the header field Tools. Away from the main building it must be null. At the main building it must be
    /// a list of at most 32 rows. Each row has a text Role that appears once and a whole Stock of 0 or more.
    /// </summary>
    private static bool ValidTools(bool atMain, JsonElement tools)
    {
        if (!atMain)
        {
            return tools.ValueKind == JsonValueKind.Null;
        }

        if (tools.ValueKind != JsonValueKind.Array || tools.GetArrayLength() > MaximumTools)
        {
            return false;
        }

        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement tool in tools.EnumerateArray())
        {
            FoundationProtocol.Shape(value: tool, names: Fields(names: ToolFields));
            if (!seen.Add(item: Id(value: tool, name: "Role")) || Integer(value: tool, name: "Stock") < 0)
            {
                return false;
            }
        }

        return true;
    }

    private static string[] Fields(ImmutableArray<string> names)
    {
        return ImmutableCollectionsMarshal.AsArray(array: names) ?? [];
    }

    private static void Require(bool valid, string code)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: code);
        }
    }

    private static string Id(JsonElement value, string name)
    {
        string text = FoundationProtocol.Text(value: value, name: name);
        Require(valid: text.Length is >= 1 and <= MaximumText, code: "WIRE_CAMP_TEXT");
        return text;
    }

    private static string? OptionalId(JsonElement value, string name)
    {
        return value.GetProperty(propertyName: name).ValueKind == JsonValueKind.Null ? null
                : Id(value: value, name: name);
    }

    private static string Name(JsonElement value, string name, ImmutableArray<string> vocabulary)
    {
        string text = FoundationProtocol.Text(value: value, name: name);
        Require(valid: vocabulary.Contains(item: text, equalityComparer: StringComparer.Ordinal),
                code: "WIRE_CAMP_NAME");
        return text;
    }

    private static string? OptionalName(JsonElement value, string name, ImmutableArray<string> vocabulary)
    {
        return value.GetProperty(propertyName: name).ValueKind == JsonValueKind.Null ? null
                : Name(value: value, name: name, vocabulary: vocabulary);
    }

    private static bool Flag(JsonElement value, string name)
    {
        JsonElement flag = value.GetProperty(propertyName: name);
        Require(valid: flag.ValueKind is JsonValueKind.True or JsonValueKind.False, code: "WIRE_CAMP_FLAG");
        return flag.GetBoolean();
    }

    private static long Integer(JsonElement value, string name)
    {
        JsonElement number = value.GetProperty(propertyName: name);
        Require(valid: number.ValueKind == JsonValueKind.Number && number.TryGetInt64(value: out _),
                code: "WIRE_CAMP_NUMBER");
        return number.GetInt64();
    }

    private static long? OptionalInteger(JsonElement value, string name)
    {
        return value.GetProperty(propertyName: name).ValueKind == JsonValueKind.Null ? null
                : Integer(value: value, name: name);
    }

    private static decimal Number(JsonElement value, string name)
    {
        JsonElement number = value.GetProperty(propertyName: name);
        Require(valid: number.ValueKind == JsonValueKind.Number && number.TryGetDecimal(value: out _),
                code: "WIRE_CAMP_NUMBER");
        return number.GetDecimal();
    }

    private static decimal? OptionalNumber(JsonElement value, string name)
    {
        return value.GetProperty(propertyName: name).ValueKind == JsonValueKind.Null ? null
                : Number(value: value, name: name);
    }
}
