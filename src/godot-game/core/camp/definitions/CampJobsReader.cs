using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using static KingdomZombies.Core.Content.FieldRules;
using static KingdomZombies.Core.Content.JsonFields;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// Reads DT-07 money, recruitment, roles, equipment, work and hauling. Each DT-07 copy of a DT-01, DT-03 or DT-06
/// value is checked against its authority at load and is not exposed. The work words and the price of every job
/// are checked against what the code decides by them (<see cref="JobWork"/>).
/// </summary>
internal static class CampJobsReader
{
    internal static ImmutableArray<string> RoleIds { get; } =
    [
        "unassigned", "gatherer", "hunter", "melee-warrior", "warrior-archer",
        "worker", "lumberjack", "workshop-master",
    ];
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
        EquipmentPolicy equipment = ReadEquipment(value: Field(parent: root, field: "equipment"), survivors: survivors,
                combat: combat);
        ImmutableArray<JobRole> roles = ReadRoles(rows: JsonFields.Array(parent: root, field: "roles"),
                items: items, equipment: equipment);
        ReadSafety(value: Field(parent: root, field: "safety"), survivors: survivors);
        WorkDispatch work = ReadWork(value: Field(parent: root, field: "work"));
        foreach ((int index, JobRole role) in roles.Index())
        {
            RequireDuties(row: Field(parent: root, field: "roles")[index], role: role,
                    workerRole: work.WorkerRole, initialRole: start.Role);
        }

        return new JobSettings(moneyItemId: money, recruitment: recruitment, roles: roles, equipment: equipment,
                work: work, hauling: ReadHauling(value: Field(parent: root, field: "hauling"), survivors: survivors,
                        inventory: inventory));
    }

    private static string ReadMoney(JsonElement money, ImmutableDictionary<string, ItemDefinition> items)
    {
        string item = Text(parent: money, field: "itemRef");
        Require(condition: item is "IT-01" && items.ContainsKey(key: item), field: "itemRef",
                place: Field(parent: money, field: "itemRef"), cause: FaultCause.Fixed(expected: "IT-01"));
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
        JsonElement rows = JsonFields.Array(parent: value, field: "placesByMainTier");
        Require(condition: rows.GetArrayLength() == 3, field: "placesByMainTier", place: rows,
                cause: FaultCause.Entries);
        foreach (JsonElement row in rows.EnumerateArray())
        {
            NotAbove(value: row, field: "placesByMainTier", limit: opening.PopulationCap,
                    cause: FaultCause.Relation(other: "run.json: recruitedSurvivorCap"));
        }

        ImmutableArray<int> places = [.. rows.EnumerateArray().Select(selector: row => ReadInteger(value: row,
                field: "placesByMainTier", minimum: 1, maximum: opening.PopulationCap))];
        for (int tier = 1; tier < places.Length; tier++)
        {
            Require(condition: places[tier - 1] < places[tier], field: "placesByMainTier", place: rows[tier],
                    cause: FaultCause.Relation(other: rows[tier - 1]));
        }

        RequireSame(condition: Integer(parent: value, field: "populationCap", minimum: 1, maximum: 10000)
                == opening.PopulationCap, field: "recruitment.populationCap",
                authority: "content/config/run.json recruitedSurvivorCap",
                place: Field(parent: value, field: "populationCap"));
        string role = Text(parent: value, field: "initialRole");
        RequireSame(condition: StringComparer.Ordinal.Equals(x: role, y: start.Role) && RoleIds.Contains(
                value: role, comparer: StringComparer.Ordinal), field: "recruitment.initialRole",
                authority: "content/config/run.json initialUncontrolledRole",
                place: Field(parent: value, field: "initialRole"));
        RequireSame(condition: ReadOutfit(parent: value, field: "outfitRefs").SequenceEqual(second: start.Outfit,
                comparer: StringComparer.Ordinal), field: "recruitment.outfitRefs",
                authority: "content/config/run.json startingOutfit",
                place: Field(parent: value, field: "outfitRefs"));
        _ = Integer(parent: value, field: "initialJobCharge", minimum: 0, maximum: 0);
        _ = Integer(parent: value, field: "limitFailureCharge", minimum: 0, maximum: 0);
        RequireFlag(parent: value, field: "includesControlledSurvivors", expected: true);
        RequireFlag(parent: value, field: "towerGuardsCount", expected: false);
        RequireFlag(parent: value, field: "capacityRequiresCompletedTier", expected: true);
        RequireFlag(parent: value, field: "newSupplies", expected: false);
        return new Recruitment(price: price, placesByMainTier: places);
    }

    private static void ReadAssignment(JsonElement value)
    {
        RequireFlag(parent: value, field: "remoteAssignment", expected: true);
        RequireFlag(parent: value, field: "controlledAssignment", expected: false);
        RequireText(parent: value, field: "price", expected: "destination-role");
        _ = Integer(parent: value, field: "sameRoleCharge", minimum: 0, maximum: 0);
        RequireFlag(parent: value, field: "recurringWages", expected: false);
        RequireFlag(parent: value, field: "retainAssignedRole", expected: true);
        RequireFlag(parent: value, field: "createMissingGear", expected: false);
        Require(condition: ReadOutfit(parent: value, field: "beforeDuties").SequenceEqual(
                second: ["deposit-collected-cargo", "return-obsolete-role-gear"], comparer: StringComparer.Ordinal),
                field: "beforeDuties", place: Field(parent: value, field: "beforeDuties"),
                cause: FaultCause.Entries);
        _ = Text(parent: value, field: "missingEquipment");
    }

    private static EquipmentPolicy ReadEquipment(JsonElement value, SurvivorSettings survivors,
            RunCombatDefinitions combat)
    {
        ImmutableArray<string> melee = ReadOutfit(parent: value, field: "meleePreference");
        CheckPreference(list: Field(parent: value, field: "meleePreference"), field: "meleePreference",
                combat: combat, melee: true);
        ImmutableArray<string> bow = ReadOutfit(parent: value, field: "bowPreference");
        CheckPreference(list: Field(parent: value, field: "bowPreference"), field: "bowPreference",
                combat: combat, melee: false);
        RequireSame(condition: Integer(parent: value, field: "restockEnemyClearanceUnits", minimum: 1,
                maximum: 1000) == survivors.DangerUnits, field: "equipment.restockEnemyClearanceUnits",
                authority: "content/config/survivors.json safeEnemyDistanceUnits",
                place: Field(parent: value, field: "restockEnemyClearanceUnits"));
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
        return new EquipmentPolicy(
                decisionIntervalMilliseconds: Milliseconds(root: value, name: "decisionIntervalSeconds",
                        minimum: 0.001m),
                meleePreference: melee, bowPreference: bow,
                hunterArrowReserve: Integer(parent: value, field: "hunterArrowReserve", minimum: 0, maximum: 10000),
                archerArrowReserve: Integer(parent: value, field: "archerArrowReserve", minimum: 0, maximum: 10000),
                restockCalmMilliseconds: Milliseconds(root: value, name: "restockNoHostileSeconds",
                        minimum: 0.001m));
    }

    /// <summary>Accepts at least one weapon, each once, and either only bows or none.</summary>
    private static void CheckPreference(JsonElement list, string field, RunCombatDefinitions combat, bool melee)
    {
        Require(condition: list.GetArrayLength() > 0, field: field, place: list, cause: FaultCause.Entries);
        Names(list: list, field: field, known: item => combat.Weapons.TryGetValue(key: item,
                value: out AttackDefinition? attack) && attack.Reach is not null == melee);
    }

    /// <summary>Gets the cause for the wrong items of a role: a fighter has the weapons of a preference list.</summary>
    private static FaultCause Needed(string role)
    {
        return role switch
        {
            "melee-warrior" => FaultCause.Relation(other: "equipment.meleePreference"),
            "hunter" or "warrior-archer" => FaultCause.Relation(other: "equipment.bowPreference"),
            _ => FaultCause.Entries,
        };
    }

    private static ImmutableArray<JobRole> ReadRoles(JsonElement rows,
            ImmutableDictionary<string, ItemDefinition> items, EquipmentPolicy equipment)
    {
        ImmutableArray<JobRole> roles = [.. rows.EnumerateArray().Select(selector: (row, index) => ReadRole(row: row,
                index: index, items: items))];
        foreach (string id in RoleIds)
        {
            ImmutableArray<JsonElement> same = [.. rows.EnumerateArray().Select(selector: row => Field(parent: row,
                    field: "roleId")).Where(predicate: name => name.ValueEquals(text: id))];
            Require(condition: same.Length == 1, field: "roles." + id + ".roleId",
                    place: same.LastOrDefault(defaultValue: rows),
                    cause: same.Length == 0 ? FaultCause.Entries : FaultCause.Twice);
        }

        ImmutableArray<string> ranged = [equipment.BowPreference[0], "IT-02"];
        foreach ((int index, JobRole role) in roles.Index())
        {
            Require(condition: role.Id switch
            {
                "melee-warrior" => role.RequiredItems.Order(comparer: StringComparer.Ordinal).SequenceEqual(
                        second: equipment.MeleePreference.Order(comparer: StringComparer.Ordinal),
                        comparer: StringComparer.Ordinal),
                "hunter" or "warrior-archer" => role.RequiredItems.SequenceEqual(second: ranged,
                        comparer: StringComparer.Ordinal),
                "worker" => role.RequiredItems.SequenceEqual(second: ["IT-25"], comparer: StringComparer.Ordinal),
                "lumberjack" => role.RequiredItems.SequenceEqual(second: ["IT-26"],
                        comparer: StringComparer.Ordinal),
                _ => role.RequiredItems.IsEmpty,
            }, field: "roles." + role.Id + ".requiredItems", place: Field(parent: rows[index],
                    field: "requiredItems"), cause: Needed(role: role.Id));
        }

        return roles;
    }

    /// <summary>
    /// Reads one job. Every refusal names the job and the key, like <c>roles.worker.price</c>, also when the key is
    /// missing or has a wrong type. A row without a known job id is named by its place in the list, like
    /// <c>roles[2].roleId</c>.
    /// </summary>
    private static JobRole ReadRole(JsonElement row, int index, ImmutableDictionary<string, ItemDefinition> items)
    {
        string place = "roles[" + index.ToString(provider: CultureInfo.InvariantCulture) + "].";
        string id = ReadText(value: RoleField(row: row, key: place, field: "roleId"), field: place + "roleId");
        Require(condition: RoleIds.Contains(value: id, comparer: StringComparer.Ordinal), field: place + "roleId",
                place: Field(parent: row, field: "roleId"), cause: FaultCause.Unknown);
        string key = "roles." + id + ".";
        ImmutableArray<string> required = RoleWords(row: row, key: key, field: "requiredItems");
        Names(list: Field(parent: row, field: "requiredItems"), field: key + "requiredItems",
                known: items.ContainsKey);
        ImmutableArray<string> work = RoleWords(row: row, key: key, field: "work");
        Require(condition: work.Length > 0, field: key + "work", place: Field(parent: row, field: "work"),
                cause: FaultCause.Entries);
        return new JobRole(id: id, price: ReadInteger(value: RoleField(row: row, key: key, field: "price"),
                field: key + "price", minimum: 0, maximum: 10000), requiredItems: required, work: work);
    }

    private static ImmutableArray<string> RoleWords(JsonElement row, string key, string field)
    {
        JsonElement words = RoleField(row: row, key: key, field: field);
        Require(condition: words.ValueKind is JsonValueKind.Array, field: key + field, place: words,
                cause: FaultCause.Entries);
        return [.. words.EnumerateArray().Select(selector: word => ReadText(value: word, field: key + field))];
    }

    private static JsonElement RoleField(JsonElement row, string key, string field)
    {
        Require(condition: row.ValueKind is JsonValueKind.Object, field: key + field, place: row,
                cause: FaultCause.Entries);
        return row.TryGetProperty(propertyName: field, value: out JsonElement value) ? value
                : throw FieldFault.Missing(message: key + field, parent: row, member: field,
                        cause: FaultCause.Empty);
    }

    /// <summary>
    /// Checks the work list and the price of one job against what the code does by them (table 7.1 and section
    /// 17.9 of the specification). Every word is a <see cref="JobWork"/> word and stands once. A word that decides
    /// something is held by exactly the jobs of <see cref="Holders"/>. The configured worker job and the job of a
    /// recruit also hold <see cref="JobWork.IdleHauling"/>, so both wait at the fire. Only the job of a recruit is
    /// free: every other job costs money. A refusal names the job and the key, like <c>roles.worker.work</c> and
    /// <c>roles.gatherer.price</c>.
    /// </summary>
    private static void RequireDuties(JsonElement row, JobRole role, string workerRole, string initialRole)
    {
        string key = "roles." + role.Id + ".work";
        bool initial = StringComparer.Ordinal.Equals(x: role.Id, y: initialRole);
        JsonElement work = Field(parent: row, field: "work");
        Names(list: work, field: key, known: word => JobWork.Words.Contains(item: word,
                equalityComparer: StringComparer.Ordinal));
        foreach (string word in JobWork.Words)
        {
            ImmutableArray<string> jobs = Holders(word: word, workerRole: workerRole);
            Require(condition: jobs.IsEmpty || jobs.Contains(item: role.Id, equalityComparer: StringComparer.Ordinal)
                    == role.Work.Contains(item: word, equalityComparer: StringComparer.Ordinal), field: key,
                    place: work, cause: FaultCause.Entries);
        }

        Require(condition: !initial && !StringComparer.Ordinal.Equals(x: role.Id, y: workerRole)
                || role.Work.Contains(item: JobWork.IdleHauling, equalityComparer: StringComparer.Ordinal),
                field: key, place: work, cause: FaultCause.Entries);
        Require(condition: initial ? role.Price == 0 : role.Price > 0, field: "roles." + role.Id + ".price",
                place: Field(parent: row, field: "price"), cause: initial ? FaultCause.Fixed(expected: "0")
                        : FaultCause.Whole(minimum: 1, maximum: 10000));
    }

    /// <summary>
    /// Gets the jobs that hold a work word by which the code decides; no other job may hold it. The paid work
    /// (construction, repair and clearing) belongs to the configured worker job alone, so exactly that job builds.
    /// A guard word belongs to the two guard jobs, and the word of a building to the job of that building. The
    /// answer is empty for a word that any job may hold.
    /// </summary>
    private static ImmutableArray<string> Holders(string word, string workerRole)
    {
        return word switch
        {
            JobWork.Construction or JobWork.Repair or JobWork.Clearing => [workerRole],
            JobWork.GatherFood or JobWork.Forage => ["gatherer"],
            JobWork.Hunt => ["hunter"],
            JobWork.Defend => ["melee-warrior", "warrior-archer"],
            JobWork.SawWood => ["lumberjack"],
            JobWork.Craft => ["workshop-master"],
            _ => [],
        };
    }

    private static void ReadSafety(JsonElement value, SurvivorSettings survivors)
    {
        RequireSame(condition: Integer(parent: value, field: "enemyClearanceUnits", minimum: 1, maximum: 1000)
                == survivors.DangerUnits, field: "safety.enemyClearanceUnits",
                authority: "content/config/survivors.json safeEnemyDistanceUnits",
                place: Field(parent: value, field: "enemyClearanceUnits"));
        RequireSame(condition: Integer(parent: value, field: "noWallRefugeUnits", minimum: 1, maximum: 1000)
                == survivors.RefugeUnits, field: "safety.noWallRefugeUnits",
                authority: "content/config/survivors.json refugeDistanceUnits",
                place: Field(parent: value, field: "noWallRefugeUnits"));
        Require(condition: ReadOutfit(parent: value, field: "exteriorRequirements").SequenceEqual(
                second: ExteriorRequirements, comparer: StringComparer.Ordinal), field: "exteriorRequirements",
                place: Field(parent: value, field: "exteriorRequirements"), cause: FaultCause.Entries);
        RequireFlag(parent: value, field: "exteriorNaturalHealing", expected: false);
        RequireFlag(parent: value, field: "retreatTeleport", expected: false);
        RequireFlag(parent: value, field: "retreatDeletesCargo", expected: false);
        RequireFlag(parent: value, field: "retreatInvulnerability", expected: false);
        RequireFlag(parent: value, field: "towerExpandsBorder", expected: false);
    }

    private static WorkDispatch ReadWork(JsonElement value)
    {
        ImmutableArray<string> overrides = ReadOutfit(parent: value, field: "overridePriority");
        Require(condition: overrides.SequenceEqual(second: OverridePriorities, comparer: StringComparer.Ordinal),
                field: "overridePriority", place: Field(parent: value, field: "overridePriority"),
                cause: FaultCause.Entries);
        ImmutableArray<string> unassigned = ReadOutfit(parent: value, field: "unassignedPriority");
        Require(condition: unassigned.SequenceEqual(second: UnassignedPriorities, comparer: StringComparer.Ordinal),
                field: "unassignedPriority", place: Field(parent: value, field: "unassignedPriority"),
                cause: FaultCause.Entries);
        RequireText(parent: value, field: "workerRole", expected: "worker");
        RequireText(parent: value, field: "tieBreak", expected: "nearest-reachable-eligible");
        RequireFlag(parent: value, field: "retainCompletedWork", expected: true);
        RequireFlag(parent: value, field: "retainItems", expected: true);
        RequireFlag(parent: value, field: "unavailableWorkersComplete", expected: false);
        return new WorkDispatch(overridePriority: overrides, unassignedPriority: unassigned,
                maximumWorkers: Integer(parent: value, field: "maximumWorkers", minimum: 1, maximum: 100),
                workerRole: Text(parent: value, field: "workerRole"));
    }

    private static HaulingPolicy ReadHauling(JsonElement value, SurvivorSettings survivors, InventorySettings inventory)
    {
        decimal soft = survivors.Locomotion.Load.Soft;
        RequireSame(condition: Number(parent: value, field: "softLoadKilograms", minimum: 0, maximum: 10000) == soft,
                field: "hauling.softLoadKilograms", authority: "content/config/survivors.json load.softKilograms",
                place: Field(parent: value, field: "softLoadKilograms"));
        decimal fraction = Fraction(parent: value, field: "returnSoftLoadFraction");
        decimal returnKilograms = fraction * soft;
        Require(condition: Number(parent: value, field: "returnKilograms", minimum: 0, maximum: 10000)
                == returnKilograms, field: "hauling.returnKilograms != hauling.returnSoftLoadFraction x "
                        + "content/config/survivors.json load.softKilograms",
                place: Field(parent: value, field: "returnKilograms"),
                cause: FaultCause.Relation(other: Field(parent: value, field: "returnSoftLoadFraction")));
        RequireSame(condition: Milliseconds(root: value, name: "emptyDelaySeconds", minimum: 0.001m)
                == inventory.LootEmptyDelay, field: "hauling.emptyDelaySeconds",
                authority: "content/config/inventory.json cleanup.emptyDelaySeconds",
                place: Field(parent: value, field: "emptyDelaySeconds"));
        ImmutableArray<string> priority = ReadOutfit(parent: value, field: "priority");
        Require(condition: priority.SequenceEqual(second: HaulingCategories, comparer: StringComparer.Ordinal),
                field: "priority", place: Field(parent: value, field: "priority"),
                cause: FaultCause.Entries);
        RequireFlag(parent: value, field: "retainRole", expected: true);
        RequireFlag(parent: value, field: "towerGuardsHaul", expected: false);
        RequireFlag(parent: value, field: "reserveBeforePickup", expected: true);
        RequireFlag(parent: value, field: "removeOnlyAfterPickup", expected: true);
        return new HaulingPolicy(returnKilograms: returnKilograms, priority: priority);
    }
}
