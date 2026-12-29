using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Content.DefinitionReader;
using static KingdomZombies.Core.Content.FieldRules;
using static KingdomZombies.Core.Content.JsonFields;

namespace KingdomZombies.Core.Content;

/// <summary>Reads detached authored settings used to create a new production run.</summary>
internal sealed class RunDefinitions
{
    internal const int MaximumDurationSeconds = 600;
    internal const decimal MinimumAttackIntervalSeconds = 0.001m;

    internal const int MaximumDocumentBytes = 65536;
    internal const int MaximumStartingStacks = 512;

    internal RunDefinitions(StartSettings start, SurvivorSettings survivors, InventorySettings inventory,
            ImmutableDictionary<string, ItemDefinition> items,
            ImmutableDictionary<string, FoodNutrition>? food = null,
            RunCombatDefinitions? combat = null, RunCampDefinitions? camp = null,
            RunCampaignDefinitions? campaign = null, SessionSettings? session = null)
    {
        SurvivorCount = start.SurvivorCount;
        PlayerLimit = start.PlayerLimit;
        InitialRole = start.Role;
        RespawnDelay = start.RespawnDelay;
        StartingOutfit = start.Outfit;
        StartingStash = start.Stash;
        MaximumHealth = survivors.MaximumHealth;
        MaximumStamina = survivors.MaximumStamina;
        Locomotion = survivors.Locomotion;
        Vitals = survivors.Vitals;
        Items = items;
        Food = food ?? Default.Food;
        Combat = combat ?? Default.Combat;
        Camp = camp ?? Default.Camp;
        Campaign = campaign ?? Default.Campaign;
        Session = session ?? Default.Session;
        StashGrid = inventory.StashGrid;
        MaximumContainerLevels = inventory.MaximumContainerLevels;
        QuickSlotCount = inventory.QuickSlotCount;
        LootEmptyDelay = inventory.LootEmptyDelay;
        Ranges = new WorldRanges(refugeUnits: survivors.RefugeUnits, dangerUnits: survivors.DangerUnits,
                localUnits: inventory.LocalUnits, stashUnits: inventory.StashUnits);
    }

    internal static ImmutableArray<string> EquipmentSlots { get; } =
    [
        "headwear", "face", "torso-clothing", "legs", "body-armor", "gloves", "boots", "backpack", "belt",
        "cloak", "left-hand", "right-hand",
    ];
    internal static ImmutableArray<string> DocumentPaths { get; } =
    [
        InventoryPath, SurvivorsPath, ItemsPath, RunPath, CombatPath, FoodPath, TimePath, JobsPath, MapSitesPath,
        StructuresPath, TowersPath, BuildingsPath, ZombiesPath, ZombieLootPath, ZombieProgressionPath, PortalsPath,
        RunDocuments.SessionPath,
    ];
    internal static RunDefinitions Default => _embedded.Value;
    internal int SurvivorCount { get; }
    internal int PlayerLimit { get; }
    internal string InitialRole { get; }
    internal decimal RespawnDelay { get; }
    internal ImmutableArray<string> StartingOutfit { get; }
    internal ImmutableArray<StartingStack> StartingStash { get; }
    internal decimal MaximumHealth { get; }
    internal decimal MaximumStamina { get; }
    internal LocomotionSettings Locomotion { get; }
    internal VitalsSettings Vitals { get; }
    internal ImmutableDictionary<string, ItemDefinition> Items { get; }
    internal ImmutableDictionary<string, FoodNutrition> Food { get; }
    internal RunCombatDefinitions Combat { get; }
    internal RunCampDefinitions Camp { get; }
    internal RunCampaignDefinitions Campaign { get; }
    internal SessionSettings Session { get; }
    internal GridSize StashGrid { get; }
    internal int MaximumContainerLevels { get; }
    internal int QuickSlotCount { get; }
    internal decimal LootEmptyDelay { get; }
    internal WorldRanges Ranges { get; }

    internal static RunDefinitions Load(Func<string, int, byte[]?> read)
    {
        ArgumentNullException.ThrowIfNull(argument: read);
        InventorySettings inventory = Read(path: InventoryPath, id: "DT-06", read: read,
                parse: InventoryDefinitionsReader.ReadInventory);
        SurvivorSettings survivors = Read(path: SurvivorsPath, id: "DT-03", read: read, parse: ReadSurvivors);
        ImmutableDictionary<string, ItemDefinition> items = Read(path: ItemsPath, id: "DT-04", read: read,
                parse: root => InventoryDefinitionsReader.ReadItems(root: root, stash: inventory.StashGrid));
        (StartSettings start, OpeningSettings opening) = Read(path: RunPath, id: "DT-01", read: read,
                parse: root => ReadRun(root: root, items: items));
        (SpitSettings spit, RunCombatDefinitions combat) = Read(path: CombatPath, id: "DT-05", read: read,
                parse: root => (SpitReader.ReadSpit(root: root),
                        CombatDefinitionsReader.ReadCombat(root: root, items: items)));
        (ImmutableDictionary<string, FoodNutrition> food, FoodSettings campFood,
                WildlifeSettings wildlife) = Read(path: FoodPath, id: "DT-08", read: read,
                        parse: root => ReadFoodAndWildlife(root: root, items: items, opening: opening));
        (TimeSettings time, (int originDay, int intervalDays, int firstNight, int waves) schedule) = Read(
                path: TimePath, id: "DT-02", read: read, parse: root => (RunCampDefinitions.ReadTime(root: root),
                        ProgressionReader.ReadSchedule(root: root)));
        (JobSettings jobs, JsonElement army) = Read(path: JobsPath, id: "DT-07", read: read,
                parse: root => (CampJobsReader.ReadJobs(root: root, opening: opening, start: start,
                        survivors: survivors, inventory: inventory, items: items, combat: combat),
                        CampaignFields.Section(parent: root, field: "army", read: section => section.Clone())));
        RunCampDefinitions camp = ReadCamp(read: read, opening: opening, time: time, jobs: jobs, food: campFood,
                wildlife: wildlife, survivors: survivors, items: items, combat: combat);
        return new RunDefinitions(start: start, survivors: survivors, inventory: inventory, items: items,
                food: food, combat: combat, camp: camp, campaign: ReadCampaign(read: read, items: items,
                        combat: combat, spit: spit, schedule: schedule, sites: camp.Sites, army: army,
                        heaviest: survivors.Locomotion.Load.MaximumCost), session: SessionSettings.Read(read: read));
    }

    /// <summary>
    /// Reads one file of the set that is built into the game. A missing file gives null, an empty one an empty array,
    /// and one above the limit an array with one byte more than the limit, so the check can name the exact reason.
    /// </summary>
    internal static byte[]? ReadEmbedded(string path, int limit)
    {
        using Stream? stream = typeof(RunDefinitions).Assembly.GetManifestResourceStream(name: path);
        if (stream is null)
        {
            return null;
        }

        if (stream.Length > limit)
        {
            return new byte[limit + 1];
        }

        byte[] bytes = new byte[checked((int)stream.Length)];
        stream.ReadExactly(buffer: bytes);
        return bytes;
    }

    private const string InventoryPath = "content/config/inventory.json";
    private const string SurvivorsPath = "content/config/survivors.json";
    private const string ItemsPath = "content/config/items.json";
    private const string RunPath = "content/config/run.json";
    private const string CombatPath = "content/config/combat.json";
    private const string FoodPath = "content/config/food-wildlife.json";
    private const string TimePath = "content/config/time.json";
    private const string JobsPath = "content/config/jobs.json";
    private const string MapSitesPath = "content/config/map-sites.json";
    private const string StructuresPath = "content/config/structures.json";
    private const string TowersPath = "content/config/towers.json";
    private const string BuildingsPath = "content/config/buildings.json";
    private const string ZombiesPath = "content/config/zombies.json";
    private const string ZombieLootPath = "content/config/zombie-loot.json";
    private const string PortalsPath = "content/config/portals-assaults.json";
    private const string ZombieProgressionPath = "content/config/zombie-progression.json";
    private static readonly Lazy<RunDefinitions> _embedded = new(valueFactory: () => Load(read: ReadEmbedded));
    private static readonly ImmutableArray<string> _outfit = ["IT-11", "IT-12", "IT-17"];

    /// <summary>Reads the sites, structures, towers and buildings, and joins the rules of the camp.</summary>
    private static RunCampDefinitions ReadCamp(Func<string, int, byte[]?> read, OpeningSettings opening,
            TimeSettings time, JobSettings jobs, FoodSettings food, WildlifeSettings wildlife,
            SurvivorSettings survivors, ImmutableDictionary<string, ItemDefinition> items,
            RunCombatDefinitions combat)
    {
        SiteMap sites = Read(path: MapSitesPath, id: "DT-09", read: read,
                parse: root => CampWorldReader.ReadSites(root: root, food: food, wildlife: wildlife,
                        survivors: survivors));
        StructureSettings structures = Read(path: StructuresPath, id: "DT-10", read: read,
                parse: root => CampStructuresReader.ReadStructures(root: root, opening: opening, jobs: jobs,
                        sites: sites));
        GuardSettings guards = Read(path: TowersPath, id: "DT-11", read: read,
                parse: root => MapIdReader.CheckArchers(root: root, guards: CampStructuresReader.ReadGuards(root: root,
                        structures: structures), sites: sites));
        BuildingSettings buildings = Read(path: BuildingsPath, id: "buildings", read: read,
                parse: root => CampBuildingsReader.ReadBuildings(root: root, items: items, combat: combat,
                        sites: sites, structures: structures));
        return new RunCampDefinitions(opening: opening, time: time, jobs: jobs, food: food,
                wildlife: wildlife, sites: sites, structures: structures, guards: guards, buildings: buildings);
    }

    private static RunCampaignDefinitions ReadCampaign(Func<string, int, byte[]?> read,
            ImmutableDictionary<string, ItemDefinition> items, RunCombatDefinitions combat, SpitSettings spit,
            (int originDay, int intervalDays, int firstNight, int waves) schedule, SiteMap sites, JsonElement army,
            decimal heaviest)
    {
        ZombieLootSettings loot = Read(path: ZombieLootPath, id: "DT-13", read: read,
                parse: root => ZombieLootReader.ReadLoot(root: root, items: items, combat: combat,
                        archetypes: ProgressionReader.ArchetypeIds));
        ZombieSettings zombies = Read(path: ZombiesPath, id: "DT-12", read: read,
                parse: root => ZombieReader.ReadZombies(root: root, items: items, combat: combat, spit: spit,
                        arrows: loot.ArcherArrows, heaviest: heaviest));
        ProgressionSettings progression = Read(path: ZombieProgressionPath, id: "DT-14", read: read,
                parse: root => ProgressionReader.ReadProgression(root: root, schedule: schedule,
                        qualities: loot.Qualities));
        (PortalSettings portals, AssaultSettings assault) = Read(path: PortalsPath, id: "DT-15", read: read,
                parse: root => PortalReader.ReadPortals(root: root, army: army, sites: sites,
                        progression: progression, arrow: combat.Arrow));
        return new RunCampaignDefinitions(progression: progression, zombies: zombies, loot: loot,
                portals: portals, assault: assault);
    }

    private static SurvivorSettings ReadSurvivors(JsonElement root)
    {
        JsonElement appearance = Field(parent: root, field: "appearance");
        Require(condition: ReadOutfit(parent: appearance, field: "outfitRefs").SequenceEqual(second: _outfit,
                comparer: StringComparer.Ordinal), field: "appearance.outfitRefs",
                place: Field(parent: appearance, field: "outfitRefs"), cause: FaultCause.Entries);
        return new SurvivorSettings(
                maximumHealth: Number(parent: root, field: "maximumHealth", minimum: 1, maximum: 10000),
                maximumStamina: Number(parent: root, field: "maximumStamina", minimum: 1, maximum: 10000),
                refugeUnits: Integer(parent: root, field: "refugeDistanceUnits", minimum: 1, maximum: 1000),
                dangerUnits: Integer(parent: root, field: "safeEnemyDistanceUnits", minimum: 1, maximum: 1000),
                locomotion: ReadLocomotion(root: root), vitals: ReadVitals(root: root));
    }

    private static LocomotionSettings ReadLocomotion(JsonElement root)
    {
        decimal walk = Number(parent: root, field: "walkSpeedUnitsPerSecond", minimum: 0.001m, maximum: 1000);
        var limit = FaultCause.Relation(other: Field(parent: root, field: "walkSpeedUnitsPerSecond"));
        NotBelow(value: Field(parent: root, field: "sprintSpeedUnitsPerSecond"),
                field: "sprintSpeedUnitsPerSecond", limit: walk, cause: limit);
        decimal sprint = Number(parent: root, field: "sprintSpeedUnitsPerSecond", minimum: walk, maximum: 1000);
        _ = Number(parent: root, field: "walkStaminaCost", minimum: 0, maximum: 0);
        NotAbove(value: Field(parent: root, field: "backwardSpeedUnitsPerSecond"),
                field: "backwardSpeedUnitsPerSecond", limit: walk, cause: limit);
        return new LocomotionSettings(walkSpeed: walk, sprintSpeed: sprint,
                backwardSpeed: Number(parent: root, field: "backwardSpeedUnitsPerSecond", minimum: 0.001m,
                        maximum: walk),
                jumpHeight: Number(parent: root, field: "jumpHeightUnits", minimum: 0.001m, maximum: 100),
                jumpDuration: Milliseconds(root: root, name: "jumpAirborneSeconds", minimum: 0.001m),
                airControl: Number(parent: root, field: "airWalkControlMultiplier", minimum: 0.001m, maximum: 1),
                sprintCost: Number(parent: root, field: "sprintStaminaPerSecond", minimum: 0.001m, maximum: 10000),
                jumpCost: Number(parent: root, field: "jumpStaminaCost", minimum: 0.001m, maximum: 10000),
                load: ReadLoad(root: root));
    }

    private static LocomotionLoadCurve ReadLoad(JsonElement root)
    {
        JsonElement load = Field(parent: root, field: "load");
        decimal soft = Number(parent: load, field: "softKilograms", minimum: 0, maximum: 10000);
        decimal severe = Number(parent: load, field: "severeKilograms", minimum: 0.001m, maximum: 10000);
        Require(condition: severe > soft, field: "load.severeKilograms",
                place: Field(parent: load, field: "severeKilograms"),
                cause: FaultCause.Relation(other: Field(parent: load, field: "softKilograms")));
        Expect(parent: load, field: "load", ("curve", "linear-between-thresholds-clamped"),
                ("severeSprintAllowed", false), ("severeJumpAllowed", false), ("walkingAlwaysAllowed", true),
                ("countNestedAndEquippedExactlyOnce", true));
        return new LocomotionLoadCurve(soft: soft, severe: severe,
                minimumSpeed: Number(parent: load, field: "minimumSpeedMultiplier", minimum: 0.001m, maximum: 1),
                maximumCost: Number(parent: load, field: "maximumActionCostMultiplier", minimum: 1, maximum: 100));
    }

    private static VitalsSettings ReadVitals(JsonElement root)
    {
        Expect(parent: Field(parent: root, field: "safeRest"), field: "safeRest", ("insideCamp", true),
                ("sprinting", false), ("jumping", false), ("attacking", false), ("ordinaryWalkingAllowed", true));
        Expect(parent: root, field: "staminaRecovery", ("staminaRecoveryDuringCombat", true),
                ("spendingRestartsRegenerationDelay", true), ("requireSufficientStamina", true));
        _ = Number(parent: root, field: "unsafeHealthRegenerationPerSecond", minimum: 0, maximum: 0);
        return new VitalsSettings(
                staminaPerSecond: Number(parent: root, field: "staminaRegenerationPerSecond", minimum: 0,
                        maximum: 10000),
                staminaDelay: Milliseconds(root: root, name: "staminaRegenerationDelaySeconds"),
                healthPerSecond: Number(parent: root, field: "safeHealthRegenerationPerSecond", minimum: 0,
                        maximum: 10000),
                restDelay: Milliseconds(root: root, name: "safeRestDelaySeconds"),
                foodCooldown: Milliseconds(root: root, name: "foodCooldownSeconds", minimum: 0.001m));
    }

    private static ImmutableDictionary<string, FoodNutrition> ReadFood(JsonElement root,
            ImmutableDictionary<string, ItemDefinition> items)
    {
        JsonElement list = JsonFields.Array(parent: root, field: "food");
        Dictionary<string, JsonElement> rows = IndexById(rows: list, field: "itemRef");
        Require(condition: rows.Count == 4, field: "food", place: list, cause: FaultCause.Entries);
        ImmutableDictionary<string, FoodNutrition>.Builder food =
                ImmutableDictionary.CreateBuilder<string, FoodNutrition>(keyComparer: StringComparer.Ordinal);
        foreach ((string id, JsonElement row) in rows)
        {
            Require(condition: items.TryGetValue(key: id, value: out ItemDefinition? item) && item.IsFood,
                    field: "food." + id, place: Field(parent: row, field: "itemRef"), cause: FaultCause.Unknown);
            food.Add(key: id, value: new FoodNutrition(
                    health: Number(parent: row, field: "health", minimum: 0, maximum: 10000),
                    stamina: Number(parent: row, field: "stamina", minimum: 0, maximum: 10000)));
        }

        return food.ToImmutable();
    }

    private static StartSettings ReadStart(JsonElement root, ImmutableDictionary<string, ItemDefinition> items)
    {
        int survivors = Integer(parent: root, field: "startingSurvivors", minimum: 6, maximum: 6);
        int players = Integer(parent: root, field: "playerLimit", minimum: 4, maximum: 4);
        string role = Text(parent: root, field: "initialUncontrolledRole");
        ImmutableArray<string> outfit = ReadOutfit(parent: root, field: "startingOutfit");
        Expect(parent: root, field: "startingOutfit", ("initialUncontrolledRole", "unassigned"));
        Require(condition: outfit.SequenceEqual(second: _outfit, comparer: StringComparer.Ordinal),
                field: "startingOutfit", place: Field(parent: root, field: "startingOutfit"),
                cause: FaultCause.Entries);
        Expect(parent: root, field: "startingPersonalSupplies", ("startingPersonalSupplies", "outfit-only"),
                ("stashPerRunNotPerPlayer", true), ("recruitsReplenishStash", false));
        JsonElement stash = JsonFields.Array(parent: root, field: "initialStash");
        Require(condition: stash.GetArrayLength() <= items.Count, field: "initialStash", place: stash,
                cause: FaultCause.Entries);
        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        ImmutableArray<StartingStack> stacks = [.. stash.EnumerateArray().Select(selector: row =>
                ReadStartingStack(row: row, items: items, seen: seen))];
        Require(condition: stacks.Sum(selector: stack => stack.Count) <= MaximumStartingStacks,
                field: "initialStash.stacks", place: stash, cause: FaultCause.Entries);
        return new StartSettings(survivorCount: survivors, playerLimit: players, role: role, outfit: outfit,
                stash: stacks, respawnDelay: ReadRespawnDelay(root: root));
    }

    private static (StartSettings start, OpeningSettings opening) ReadRun(JsonElement root,
            ImmutableDictionary<string, ItemDefinition> items)
    {
        StartSettings start = ReadStart(root: root, items: items);
        return (start, RunCampDefinitions.ReadOpening(root: root, survivorCount: start.SurvivorCount));
    }

    private static (ImmutableDictionary<string, FoodNutrition> nutrition, FoodSettings food,
            WildlifeSettings wildlife) ReadFoodAndWildlife(JsonElement root,
                    ImmutableDictionary<string, ItemDefinition> items, OpeningSettings opening)
    {
        ImmutableDictionary<string, FoodNutrition> nutrition = ReadFood(root: root, items: items);
        FoodSettings food = CampWorldReader.ReadFood(root: root, items: items);
        return (nutrition, food, CampWorldReader.ReadWildlife(root: root, food: food, opening: opening));
    }

    private static decimal ReadRespawnDelay(JsonElement root)
    {
        JsonElement rule = Field(parent: root, field: "succession");
        Expect(parent: rule, field: "succession", ("selection", "random-eligible-uncontrolled-recruit"),
                ("waitingOrder", "fifo"), ("preserveActualState", true), ("crownConsumesSlot", false),
                ("crownBecomesLoot", false));
        return Milliseconds(root: rule, name: "delaySeconds", minimum: 0.001m);
    }

    private static StartingStack ReadStartingStack(JsonElement row, ImmutableDictionary<string, ItemDefinition> items,
            HashSet<string> seen)
    {
        string id = Text(parent: row, field: "item");
        JsonElement item = Field(parent: row, field: "item");
        if (!seen.Add(item: id) || !items.TryGetValue(key: id, value: out ItemDefinition? definition))
        {
            throw FieldFault.At(message: "initialStash." + id, value: item,
                    cause: items.ContainsKey(key: id) ? FaultCause.Twice : FaultCause.Unknown);
        }

        NotAbove(value: Field(parent: row, field: "stackQuantity"), field: "stackQuantity", limit: definition.MaxStack,
                cause: FaultCause.Relation(other: "items.json: " + id + ".maxStack"));
        int quantity = Integer(parent: row, field: "stackQuantity", minimum: 1, maximum: definition.MaxStack);
        int count = Integer(parent: row, field: "stacks", minimum: 1, maximum: MaximumStartingStacks);
        var product = FaultCause.Relation(other: Field(parent: row, field: "stackQuantity"));
        NotAbove(value: Field(parent: row, field: "quantity"), field: "quantity", limit: definition.MaxStack * count,
                cause: product);
        int total = Integer(parent: row, field: "quantity", minimum: 1, maximum: definition.MaxStack * count);
        _ = Text(parent: row, field: "condition");
        Require(condition: total == quantity * count, field: "initialStash." + id,
                place: Field(parent: row, field: "quantity"), cause: product);
        Expect(parent: row, field: "initialStash." + id,
                ("condition", definition.MaximumCondition.HasValue ? "full" : "not-applicable"), ("contents", "empty"));
        return new StartingStack(itemId: id, quantity: quantity, count: count);
    }
}
