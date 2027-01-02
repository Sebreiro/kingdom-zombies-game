using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KingdomZombies.Core.Snapshot;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Guards the numbers in old saves. The run part of a save writes an enum as its number, so a value that moves would
/// change the meaning of every old save without an error.
/// </summary>
[Trait("Tier", "1")]
public sealed class SaveEnumTests
{
    /// <summary>
    /// Every enum that a save can hold has exactly the names and numbers of the table: no new enum, no new, renamed or
    /// moved value.
    /// </summary>
    [Fact]
    public void StoredEnums_KeepNameAndNumber()
    {
        var found = new SortedDictionary<string, string>(comparer: StringComparer.Ordinal);
        Walk(type: typeof(RunSnapshotDocument), found: found, seen: []);
        string[] table = [.. _stored.Select(selector: row => row.name + ": " + string.Join(separator: ", ",
                values: row.values.Select(selector: (value, number) => value + "=" + number)))];
        string[] code = [.. found.Select(selector: row => row.Key + ": " + row.Value)];
        code.Except(second: table, comparer: StringComparer.Ordinal).ShouldBeEmpty(customMessage: Rule);
        table.Except(second: code, comparer: StringComparer.Ordinal).ShouldBeEmpty(customMessage: Rule);
    }

    private const string Rule = "An enum of the saves has changed. Saves hold its numbers. A new value goes to the "
            + "end, and this table gets the new line. No value is renamed, moved or removed. "
            + "docs/architecture/saves.md says what else a released format needs.";

    /// <summary>The stored enums by name. The first value is 0, and each one after it is 1 higher.</summary>
    private static readonly (string name, string[] values)[] _stored =
    [
        ("AssaultPhase", ["Outbound", "Returning"]),
        ("CampActionStatus", ["Accepted", "AccessLost", "StaleRequest", "InvalidAction", "Unavailable", "Rejected",
            "OutOfReach", "SurvivorGone", "InsufficientMoney", "PopulationLimit", "Controlled", "StaleQuote",
            "InvalidQuantity", "TierRequired", "TreesBlock", "PortalBlocks", "OrderInProgress", "FullHealth",
            "HighestTier", "Destroyed", "NotEligible", "JobFull", "AlarmActive", "QueueFull", "JobChanged",
            "SquadReturning", "SquadOut", "NoTarget", "NotEnoughReady"]),
        ("CampActivityKind", ["Idle", "Returning", "Depositing", "WaitingForEquipment", "CollectingEquipment",
            "RestockingFood", "RestockingArrows", "Eating", "Gathering", "Hunting", "Delivering", "Hauling",
            "Building", "Repairing", "Clearing", "Guarding", "Fleeing", "Defending", "Retreating", "Sheltering",
            "Mustering", "Sawing", "Crafting", "Foraging", "Assaulting", "AssaultReturning"]),
        ("CampEventKind", ["Dawn", "Nightfall", "Payment", "SaleProceeds", "Recruited", "JobAssigned",
            "OrderAccepted", "OrderCompleted", "OrderEnded", "InterruptedDanger", "InterruptedNightfall",
            "AlarmRung", "AlarmEnded"]),
        ("CampInterruption", ["Danger", "Nightfall"]),
        ("CombatHand", ["Left", "Right", "Both"]),
        ("CombatStatus", ["Accepted", "AccessLost", "StaleRequest", "Cooldown", "InsufficientStamina", "HandsBusy",
            "BrokenWeapon", "IncompatibleHands", "EmptyAmmo", "InvalidAim", "Rejected"]),
        ("DamageSourceKind", ["Survivor", "Structure"]),
        ("FoodStatus", ["Consumed", "AccessLost", "StaleRequest", "InvalidFood", "StaleFood", "Cooldown",
            "Rejected"]),
        ("ItemActionStatus", ["Ready", "NoTargets", "Applied", "AccessLost", "StaleRequest", "StaleItem",
            "Incompatible", "Capacity", "InvalidPage", "Rejected"]),
        ("LocomotionBlock", ["None", "Overloaded", "InsufficientStamina", "Airborne"]),
        ("ProjectileKind", ["Terrain", "Defense", "Survivor", "Wildlife", "Portal"]),
        ("ProjectileType", ["Arrow", "Spit"]),
        ("SiteKind", ["Main", "Wall", "Tower", "Clearing", "Barracks", "Sawmill", "Workshop"]),
        ("SiteOrderKind", ["Construction", "Upgrade", "Repair", "Rebuild", "Clearing"]),
        ("SiteSide", ["Left", "Right", "Center"]),
        ("SnapshotLocationKind", ["Equipment", "CorpseEquipment", "Ground", "Stash", "Container", "AnimalBody"]),
        ("SuccessionStatus", ["AccessLost", "StaleDeath", "StaleRequest", "Active", "Early", "Ready", "Waiting",
            "Assigned", "Defeated", "Rejected"]),
        ("WaveKind", ["Defense", "Retaliation", "Regular"]),
        ("WorldAccess", ["Stash", "Npc", "Corpse", "Pile"]),
        ("ZombieMode", ["Attack", "Retreat"]),
    ];

    /// <summary>
    /// Follows every public property below a type of the core and collects the enums. A field without a type of its own
    /// could hide an enum, so it is an error.
    /// </summary>
    private static void Walk(Type type, SortedDictionary<string, string> found, HashSet<Type> seen)
    {
        if (type.GetElementType() is { } element)
        {
            Walk(type: element, found: found, seen: seen);
            return;
        }

        foreach (Type argument in type.GetGenericArguments())
        {
            Walk(type: argument, found: found, seen: seen);
        }

        type.ShouldNotBe(expected: typeof(object));
        if (type.Assembly != typeof(RunSnapshotDocument).Assembly || !seen.Add(item: type))
        {
            return;
        }

        if (type.IsEnum)
        {
            found.Add(key: type.Name, value: string.Join(separator: ", ", values: type.GetFields(bindingAttr:
                    BindingFlags.Public | BindingFlags.Static).OrderBy(keySelector: Number).Select(
                            selector: field => field.Name + "=" + Number(field: field))));
            return;
        }

        foreach (PropertyInfo property in type.GetProperties(bindingAttr: BindingFlags.Public
                | BindingFlags.Instance))
        {
            Walk(type: property.PropertyType, found: found, seen: seen);
        }
    }

    private static long Number(FieldInfo field)
    {
        return Convert.ToInt64(value: field.GetRawConstantValue(), provider: null);
    }
}
