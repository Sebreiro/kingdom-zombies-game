using System;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using static KingdomZombies.Core.Content.RunDefinitions;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// Reads DT-07 money, recruitment, roles, equipment, work and hauling. Each DT-07 copy of a DT-01, DT-03 or DT-06
/// value is checked against its authority at load and is not exposed.
/// </summary>
internal sealed partial class RunCampDefinitions
{
    internal static ImmutableArray<string> RoleIds { get; } =
            ["unassigned", "gatherer", "hunter", "melee-warrior", "warrior-archer"];
    internal static ImmutableArray<string> OverridePriorities { get; } =
            ["safety-escape", "immediate-self-defense", "necessary-food", "essential-restocking"];
    internal static ImmutableArray<string> UnassignedPriorities { get; } =
    [
        "paid-main-repair", "paid-outer-wall-repair", "other-paid-repair", "paid-construction-upgrade",
        "paid-clearing", "corpse-hauling", "fireside-idle",
    ];
    internal static ImmutableArray<string> HaulingCategories { get; } =
    [
        "money", "ammunition", "usable-combat-gear", "food", "containers", "clothing", "broken-gear",
    ];
    internal static ImmutableArray<string> ExteriorRequirements { get; } =
    [
        "daylight", "reachable-route", "reachable-work-location", "no-active-portal-crossing",
        "route-clear-of-zombies-at-or-within-clearance", "work-location-clear-of-zombies-at-or-within-clearance",
    ];

    internal static JobSettings ReadJobs(JsonElement root, OpeningSettings opening, StartSettings start,
            SurvivorSettings survivors, InventorySettings inventory, ImmutableDictionary<string, ItemDefinition> items,
            RunCombatDefinitions combat)
    {
        string money = ReadMoney(money: Field(parent: root, field: "money"), items: items);
        Recruitment recruitment = ReadRecruitment(value: Field(parent: root, field: "recruitment"),
                opening: opening, start: start);
        ReadAssignment(value: Field(parent: root, field: "assignment"));
        Equipment equipment = ReadEquipment(value: Field(parent: root, field: "equipment"), survivors: survivors,
                combat: combat);
        ImmutableArray<Role> roles = ReadRoles(rows: RunDefinitions.Array(parent: root, field: "roles"),
                items: items, equipment: equipment);
        ReadSafety(value: Field(parent: root, field: "safety"), survivors: survivors);
        return new JobSettings(moneyItemId: money, recruitment: recruitment, roles: roles, equipment: equipment,
                work: ReadWork(value: Field(parent: root, field: "work")),
                hauling: ReadHauling(value: Field(parent: root, field: "hauling"), survivors: survivors,
                        inventory: inventory));
    }

    private static string ReadMoney(JsonElement money, ImmutableDictionary<string, ItemDefinition> items)
    {
        string item = Text(parent: money, field: "itemRef");
        Require(condition: item is "IT-01" && items.ContainsKey(key: item), field: "itemRef");
        RequireFlag(parent: money, field: "physical", expected: true);
        RequireFlag(parent: money, field: "globalTreasury", expected: false);
        RequireText(parent: money, field: "payer", expected: "acting-player-carried-inventory");
        RequireFlag(parent: money, field: "combineAccessibleStacks", expected: true);
        RequireFlag(parent: money, field: "wholeAmount", expected: true);
        RequireText(parent: money, field: "change", expected: "original-stacks");
        RequireFlag(parent: money, field: "otherActorFunding", expected: false);
        _ = Integer(parent: money, field: "failedOrDuplicateCharge", minimum: 0, maximum: 0);
        RequireFlag(parent: money, field: "acceptedWorkCancelable", expected: false);
        RequireFlag(parent: money, field: "destructionRefund", expected: false);
        return item;
    }

    private static Recruitment ReadRecruitment(JsonElement value, OpeningSettings opening, StartSettings start)
    {
        int price = Integer(parent: value, field: "price", minimum: 1, maximum: 10000);
        JsonElement caps = RunDefinitions.Array(parent: value, field: "unassignedCapByMainTier");
        Require(condition: caps.GetArrayLength() == 3, field: "unassignedCapByMainTier");
        ImmutableArray<int> fireside = [.. caps.EnumerateArray().Select(selector: cap => ReadInteger(value: cap,
                field: "unassignedCapByMainTier", minimum: 1, maximum: opening.PopulationCap))];
        Require(condition: fireside[0] < fireside[1] && fireside[1] < fireside[2], field: "unassignedCapByMainTier");
        RequireSame(condition: Integer(parent: value, field: "populationCap", minimum: 1, maximum: 10000)
                == opening.PopulationCap, field: "recruitment.populationCap",
                authority: "content/config/run.json recruitedSurvivorCap");
        string role = Text(parent: value, field: "initialRole");
        RequireSame(condition: StringComparer.Ordinal.Equals(x: role, y: start.Role) && RoleIds.Contains(
                value: role, comparer: StringComparer.Ordinal), field: "recruitment.initialRole",
                authority: "content/config/run.json initialUncontrolledRole");
        RequireSame(condition: ReadOutfit(parent: value, field: "outfitRefs").SequenceEqual(second: start.Outfit,
                comparer: StringComparer.Ordinal), field: "recruitment.outfitRefs",
                authority: "content/config/run.json startingOutfit");
        _ = Integer(parent: value, field: "initialJobCharge", minimum: 0, maximum: 0);
        _ = Integer(parent: value, field: "limitFailureCharge", minimum: 0, maximum: 0);
        RequireFlag(parent: value, field: "includesControlledSurvivors", expected: true);
        RequireFlag(parent: value, field: "towerGuardsCount", expected: false);
        RequireFlag(parent: value, field: "capacityRequiresCompletedTier", expected: true);
        RequireFlag(parent: value, field: "voluntaryUnassignOverCap", expected: false);
        RequireFlag(parent: value, field: "newSupplies", expected: false);
        RequireFlag(parent: value, field: "unassignedAwayCounts", expected: true);
        RequireFlag(parent: value, field: "assignedWaitingCounts", expected: false);
        RequireFlag(parent: value, field: "controlledFiresideCounts", expected: false);
        return new Recruitment(price: price, firesideCapByMainTier: fireside);
    }

    private static void ReadAssignment(JsonElement value)
    {
        RequireFlag(parent: value, field: "remoteAssignment", expected: false);
        RequireFlag(parent: value, field: "controlledAssignment", expected: false);
        RequireText(parent: value, field: "price", expected: "destination-role");
        _ = Integer(parent: value, field: "sameRoleCharge", minimum: 0, maximum: 0);
        RequireFlag(parent: value, field: "recurringWages", expected: false);
        RequireFlag(parent: value, field: "retainAssignedRole", expected: true);
        RequireFlag(parent: value, field: "createMissingGear", expected: false);
        Require(condition: ReadOutfit(parent: value, field: "beforeDuties").SequenceEqual(
                second: ["deposit-collected-cargo", "return-obsolete-role-gear"], comparer: StringComparer.Ordinal),
                field: "beforeDuties");
        _ = Text(parent: value, field: "missingEquipment");
    }

    private static Equipment ReadEquipment(JsonElement value, SurvivorSettings survivors,
            RunCombatDefinitions combat)
    {
        ImmutableArray<string> melee = ReadOutfit(parent: value, field: "meleePreference");
        Require(condition: melee.Length > 0 && melee.Distinct(comparer: StringComparer.Ordinal).Count()
                == melee.Length && melee.All(predicate: item => combat.Weapons.TryGetValue(key: item,
                        value: out RunCombatDefinitions.Attack? attack) && attack.Reach is not null),
                field: "meleePreference");
        ImmutableArray<string> bow = ReadOutfit(parent: value, field: "bowPreference");
        Require(condition: bow.Length > 0 && bow.Distinct(comparer: StringComparer.Ordinal).Count() == bow.Length
                && bow.All(predicate: item => combat.Weapons.TryGetValue(key: item,
                        value: out RunCombatDefinitions.Attack? attack) && attack.Reach is null),
                field: "bowPreference");
        RequireSame(condition: Integer(parent: value, field: "restockEnemyClearanceUnits", minimum: 1,
                maximum: 1000) == survivors.DangerUnits, field: "equipment.restockEnemyClearanceUnits",
                authority: "content/config/survivors.json safeEnemyDistanceUnits");
        RequireFlag(parent: value, field: "stashVisitRequired", expected: true);
        RequireFlag(parent: value, field: "automaticBetterGear", expected: true);
        RequireFlag(parent: value, field: "outsideImmediateDanger", expected: true);
        RequireFlag(parent: value, field: "playerSelectionLocked", expected: false);
        RequireFlag(parent: value, field: "deleteGear", expected: false);
        RequireFlag(parent: value, field: "brokenGearRetained", expected: true);
        RequireFlag(parent: value, field: "playersManageOwnChanges", expected: true);
        RequireText(parent: value, field: "replacedGearDestination", expected: "stash");
        RequireFlag(parent: value, field: "fallbackStowFirst", expected: true);
        RequireFlag(parent: value, field: "reserveLimitedByCapacity", expected: true);
        return new Equipment(
                decisionIntervalMilliseconds: Milliseconds(root: value, name: "decisionIntervalSeconds",
                        minimum: 0.001m),
                meleePreference: melee, bowPreference: bow,
                hunterArrowReserve: Integer(parent: value, field: "hunterArrowReserve", minimum: 0, maximum: 10000),
                archerArrowReserve: Integer(parent: value, field: "archerArrowReserve", minimum: 0, maximum: 10000),
                restockCalmMilliseconds: Milliseconds(root: value, name: "restockNoHostileSeconds",
                        minimum: 0.001m));
    }

    private static ImmutableArray<Role> ReadRoles(JsonElement rows, ImmutableDictionary<string, ItemDefinition> items,
            Equipment equipment)
    {
        ImmutableArray<Role> roles = [.. rows.EnumerateArray().Select(selector: row => ReadRole(row: row,
                items: items))];
        Require(condition: roles.Select(selector: role => role.Id).Order(comparer: StringComparer.Ordinal)
                .SequenceEqual(second: RoleIds.Order(comparer: StringComparer.Ordinal),
                        comparer: StringComparer.Ordinal), field: "roleId");
        ImmutableArray<string> ranged = [equipment.BowPreference[0], "IT-02"];
        foreach (Role role in roles)
        {
            Require(condition: role.Id switch
            {
                "melee-warrior" => role.RequiredItems.Order(comparer: StringComparer.Ordinal).SequenceEqual(
                        second: equipment.MeleePreference.Order(comparer: StringComparer.Ordinal),
                        comparer: StringComparer.Ordinal),
                "hunter" or "warrior-archer" => role.RequiredItems.SequenceEqual(second: ranged,
                        comparer: StringComparer.Ordinal),
                _ => role.RequiredItems.IsEmpty,
            }, field: "roles." + role.Id + ".requiredItems");
        }

        return roles;
    }

    private static Role ReadRole(JsonElement row, ImmutableDictionary<string, ItemDefinition> items)
    {
        ImmutableArray<string> required = ReadOutfit(parent: row, field: "requiredItems");
        Require(condition: required.All(predicate: items.ContainsKey) && required.Distinct(
                comparer: StringComparer.Ordinal).Count() == required.Length, field: "requiredItems");
        ImmutableArray<string> work = ReadOutfit(parent: row, field: "work");
        Require(condition: work.Length > 0, field: "work");
        return new Role(id: Text(parent: row, field: "roleId"),
                price: Integer(parent: row, field: "price", minimum: 1, maximum: 10000), requiredItems: required,
                work: work);
    }

    private static void ReadSafety(JsonElement value, SurvivorSettings survivors)
    {
        RequireSame(condition: Integer(parent: value, field: "enemyClearanceUnits", minimum: 1, maximum: 1000)
                == survivors.DangerUnits, field: "safety.enemyClearanceUnits",
                authority: "content/config/survivors.json safeEnemyDistanceUnits");
        RequireSame(condition: Integer(parent: value, field: "noWallRefugeUnits", minimum: 1, maximum: 1000)
                == survivors.RefugeUnits, field: "safety.noWallRefugeUnits",
                authority: "content/config/survivors.json refugeDistanceUnits");
        Require(condition: ReadOutfit(parent: value, field: "exteriorRequirements").SequenceEqual(
                second: ExteriorRequirements, comparer: StringComparer.Ordinal), field: "exteriorRequirements");
        RequireFlag(parent: value, field: "exteriorNaturalHealing", expected: false);
        RequireFlag(parent: value, field: "retreatTeleport", expected: false);
        RequireFlag(parent: value, field: "retreatDeletesCargo", expected: false);
        RequireFlag(parent: value, field: "retreatInvulnerability", expected: false);
        RequireFlag(parent: value, field: "towerExpandsBorder", expected: false);
    }

    private static Work ReadWork(JsonElement value)
    {
        ImmutableArray<string> overrides = ReadOutfit(parent: value, field: "overridePriority");
        Require(condition: overrides.SequenceEqual(second: OverridePriorities, comparer: StringComparer.Ordinal),
                field: "overridePriority");
        ImmutableArray<string> unassigned = ReadOutfit(parent: value, field: "unassignedPriority");
        Require(condition: unassigned.SequenceEqual(second: UnassignedPriorities, comparer: StringComparer.Ordinal),
                field: "unassignedPriority");
        RequireText(parent: value, field: "workerRole", expected: "unassigned");
        RequireText(parent: value, field: "tieBreak", expected: "nearest-reachable-eligible");
        RequireFlag(parent: value, field: "retainCompletedWork", expected: true);
        RequireFlag(parent: value, field: "retainItems", expected: true);
        RequireFlag(parent: value, field: "unavailableWorkersComplete", expected: false);
        return new Work(overridePriority: overrides, unassignedPriority: unassigned,
                maximumWorkers: Integer(parent: value, field: "maximumWorkers", minimum: 1, maximum: 100),
                workerRole: Text(parent: value, field: "workerRole"));
    }

    private static Hauling ReadHauling(JsonElement value, SurvivorSettings survivors, InventorySettings inventory)
    {
        decimal soft = survivors.Locomotion.Load.Soft;
        RequireSame(condition: Number(parent: value, field: "softLoadKilograms", minimum: 0, maximum: 10000) == soft,
                field: "hauling.softLoadKilograms", authority: "content/config/survivors.json load.softKilograms");
        decimal fraction = Number(parent: value, field: "returnSoftLoadFraction", minimum: 0, maximum: 1);
        Require(condition: fraction > 0, field: "returnSoftLoadFraction");
        decimal returnKilograms = fraction * soft;
        RequireSame(condition: Number(parent: value, field: "returnKilograms", minimum: 0, maximum: 10000)
                == returnKilograms, field: "hauling.returnKilograms",
                authority: "hauling.returnSoftLoadFraction x content/config/survivors.json load.softKilograms");
        RequireSame(condition: Milliseconds(root: value, name: "emptyDelaySeconds", minimum: 0.001m)
                == inventory.LootEmptyDelay, field: "hauling.emptyDelaySeconds",
                authority: "content/config/inventory.json cleanup.emptyDelaySeconds");
        ImmutableArray<string> priority = ReadOutfit(parent: value, field: "priority");
        Require(condition: priority.SequenceEqual(second: HaulingCategories, comparer: StringComparer.Ordinal),
                field: "priority");
        RequireFlag(parent: value, field: "retainRole", expected: true);
        RequireFlag(parent: value, field: "towerGuardsHaul", expected: false);
        RequireFlag(parent: value, field: "reserveBeforePickup", expected: true);
        RequireFlag(parent: value, field: "removeOnlyAfterPickup", expected: true);
        return new Hauling(returnKilograms: returnKilograms, priority: priority);
    }

    /// <summary>The DT-07 money item, recruitment, roles, equipment policy, work dispatch and hauling.</summary>
    internal sealed record JobSettings
    {
        internal JobSettings(string moneyItemId, Recruitment recruitment, ImmutableArray<Role> roles,
                Equipment equipment, Work work, Hauling hauling)
        {
            MoneyItemId = moneyItemId;
            Recruitment = recruitment;
            Roles = roles;
            Equipment = equipment;
            Work = work;
            Hauling = hauling;
        }

        internal string MoneyItemId { get; }
        internal Recruitment Recruitment { get; }
        internal ImmutableArray<Role> Roles { get; }
        internal Equipment Equipment { get; }
        internal Work Work { get; }
        internal Hauling Hauling { get; }

        internal bool TryGetRole(string id, [NotNullWhen(returnValue: true)] out Role? role)
        {
            role = Roles.FirstOrDefault(predicate: candidate => StringComparer.Ordinal.Equals(x: candidate.Id,
                    y: id));
            return role is not null;
        }
    }

    /// <summary>The recruit price and the fireside capacity authority for each completed main tier.</summary>
    internal sealed record Recruitment
    {
        internal Recruitment(int price, ImmutableArray<int> firesideCapByMainTier)
        {
            Price = price;
            FiresideCapByMainTier = firesideCapByMainTier;
        }

        internal int Price { get; }
        internal ImmutableArray<int> FiresideCapByMainTier { get; }

        internal int FiresideCapacity(int completedMainTier)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value: completedMainTier, other: 1);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value: completedMainTier,
                    other: FiresideCapByMainTier.Length);
            return FiresideCapByMainTier[completedMainTier - 1];
        }
    }

    /// <summary>One assignable role with its price, required items and work kinds.</summary>
    internal sealed record Role
    {
        internal Role(string id, int price, ImmutableArray<string> requiredItems, ImmutableArray<string> work)
        {
            Id = id;
            Price = price;
            RequiredItems = requiredItems;
            Work = work;
        }

        internal string Id { get; }
        internal int Price { get; }
        internal ImmutableArray<string> RequiredItems { get; }
        internal ImmutableArray<string> Work { get; }
    }

    /// <summary>The automatic equipment decisions, weapon preferences and arrow reserves of recruits.</summary>
    internal sealed record Equipment
    {
        internal Equipment(decimal decisionIntervalMilliseconds, ImmutableArray<string> meleePreference,
                ImmutableArray<string> bowPreference, int hunterArrowReserve, int archerArrowReserve,
                decimal restockCalmMilliseconds)
        {
            DecisionIntervalMilliseconds = decisionIntervalMilliseconds;
            MeleePreference = meleePreference;
            BowPreference = bowPreference;
            HunterArrowReserve = hunterArrowReserve;
            ArcherArrowReserve = archerArrowReserve;
            RestockCalmMilliseconds = restockCalmMilliseconds;
        }

        internal decimal DecisionIntervalMilliseconds { get; }
        internal ImmutableArray<string> MeleePreference { get; }
        internal ImmutableArray<string> BowPreference { get; }
        internal int HunterArrowReserve { get; }
        internal int ArcherArrowReserve { get; }
        internal decimal RestockCalmMilliseconds { get; }
    }

    /// <summary>The priority orders and worker limit of paid camp work.</summary>
    internal sealed record Work
    {
        internal Work(ImmutableArray<string> overridePriority, ImmutableArray<string> unassignedPriority,
                int maximumWorkers, string workerRole)
        {
            OverridePriority = overridePriority;
            UnassignedPriority = unassignedPriority;
            MaximumWorkers = maximumWorkers;
            WorkerRole = workerRole;
        }

        internal ImmutableArray<string> OverridePriority { get; }
        internal ImmutableArray<string> UnassignedPriority { get; }
        internal int MaximumWorkers { get; }
        internal string WorkerRole { get; }
    }

    /// <summary>The hauling return load, derived from the DT-03 soft load, and the category priority.</summary>
    internal sealed record Hauling
    {
        internal Hauling(decimal returnKilograms, ImmutableArray<string> priority)
        {
            ReturnKilograms = returnKilograms;
            Priority = priority;
        }

        internal decimal ReturnKilograms { get; }
        internal ImmutableArray<string> Priority { get; }
    }
}
