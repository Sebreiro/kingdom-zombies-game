using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the typed camp configuration, its single authorities and its startup rejections.</summary>
[Trait("Tier", "1")]
public sealed class CampDefinitionsTests
{
    /// <summary>A run created from the packaged documents carries DT-02 time and the DT-01 camp fields.</summary>
    [Fact]
    public void CampDefinitions_PackagedRun_ExposeTimeAndOpening()
    {
        var session = FoundationSession.CreateFromResources(sessionId: "run", playerId: "host",
                actorId: "host-wire", secret: "run", read: ReadFixture);
        foreach (RunCampDefinitions camp in new[] { session.Definitions.Camp, RunDefinitions.Default.Camp })
        {
            camp.Time.DaylightMilliseconds.ShouldBe(expected: 600000m);
            camp.Time.NightMilliseconds.ShouldBe(expected: 300000m);
            camp.Time.DawnEvents.ShouldBe(expected: ["advance-day", "update-stage", "refill-plants",
                "introduce-wildlife", "retreat-eligible-zombies", "autosave"]);
            (camp.Opening.InitialDay, camp.Opening.InitialPhase, camp.Opening.InitialMainTier,
                    camp.Opening.InitialSiteState, camp.Opening.PopulationCap, camp.Opening.LivingWildlifeCap)
                    .ShouldBe(expected: (1, "dawn", 1, "unbuilt", 100, 24));
        }
    }

    /// <summary>The native reader list keeps the delivered six documents first, then the camp documents.</summary>
    [Fact]
    public void CampDefinitions_RequiredResources_ListCampDocumentsAfterDeliveredSix()
    {
        FoundationSession.RequiredRunResources.paths.ShouldBe(expected:
        [
            "content/config/inventory.json", "content/config/survivors.json", "content/config/items.json",
            "content/config/run.json", "content/config/combat.json", "content/config/food-wildlife.json",
            "content/config/time.json", "content/config/jobs.json", "content/config/map-sites.json",
            "content/config/structures.json", "content/config/towers.json", "content/config/buildings.json",
            "content/config/zombies.json", "content/config/zombie-loot.json",
            "content/config/zombie-progression.json", "content/config/portals-assaults.json",
            "content/config/session-save.json",
        ]);
    }

    /// <summary>
    /// A missing or invalid time document, or an invalid opening field, stops run creation. A cap of nine people is
    /// enough for the six at the start, but not for the ten places of the last main building.
    /// </summary>
    [Fact]
    public void CampDefinitions_InvalidTimeOrOpening_RejectBeforeSession()
    {
        string time = "content/config/time.json";
        string run = "content/config/run.json";
        InvalidDataException missing = Should.Throw<InvalidDataException>(actual: () =>
                FoundationSession.CreateFromResources(sessionId: "run", playerId: "host", actorId: "host-wire",
                        secret: "run", read: (candidate, limit) =>
                                StringComparer.Ordinal.Equals(x: candidate, y: time) ? null
                                        : ReadFixture(path: candidate, limit: limit)));
        missing.Message.ShouldContain(expected: "RUN_DEFINITION_INVALID " + time + ": bytes");
        RejectChange(path: time, original: "\"daylightSeconds\": 600", changed: "\"daylightSeconds\": 1800.001",
                field: "daylightSeconds");
        RejectChange(path: time, original: "\"nightSeconds\": 300", changed: "\"nightSeconds\": 0",
                field: "nightSeconds");
        RejectChange(path: time, original: "\"autosave\"]", changed: "\"advance-day\"]", field: "dawnEvents");
        RejectChange(path: time, original: "\"autosave\"]", changed: "\"save\"]", field: "dawnEvents");
        RejectChange(path: time, original: "[\"advance-day\", \"update-stage\"",
                changed: "[\"update-stage\", \"advance-day\"", field: "dawnEvents");
        RejectChange(path: time, original: "\"activeGamePauses\": false", changed: "\"activeGamePauses\": true",
                field: "activeGamePauses");
        RejectChange(path: time, original: "\"DT-02\"", changed: "\"DT-03\"", field: "header");
        RejectChange(path: run, original: "\"initialDay\": 1", changed: "\"initialDay\": 0", field: "initialDay");
        RejectChange(path: run, original: "\"initialPhase\": \"dawn\"", changed: "\"initialPhase\": \"night\"",
                field: "initialPhase");
        RejectChange(path: run, original: "\"initialSiteState\": \"unbuilt\"",
                changed: "\"initialSiteState\": \"built\"", field: "initialSiteState");
        RejectChange(path: run, original: "\"initialMainTier\": 1", changed: "\"initialMainTier\": 4",
                field: "initialMainTier");
        RejectChange(path: run, original: "\"recruitedSurvivorCap\": 100", changed: "\"recruitedSurvivorCap\": 5",
                field: "recruitedSurvivorCap");
        RejectChange(path: run, original: "\"recruitedSurvivorCap\": 100", changed: "\"recruitedSurvivorCap\": 9",
                field: "placesByMainTier", reported: "content/config/jobs.json");
    }

    /// <summary>The packaged DT-07 document yields typed recruitment, roles, equipment, work and hauling.</summary>
    [Fact]
    public void CampDefinitions_PackagedJobs_ExposeTypedValues()
    {
        RunDefinitions definitions = RunDefinitions.Default;
        JobSettings jobs = definitions.Camp.Jobs;
        jobs.MoneyItemId.ShouldBe(expected: "IT-01");
        jobs.Recruitment.Price.ShouldBe(expected: 12);
        jobs.Recruitment.PlacesByMainTier.ShouldBe(expected: [6, 8, 10]);
        jobs.Recruitment.Places(completedMainTier: 2).ShouldBe(expected: 8);
        jobs.Roles.Select(selector: role => (role.Id, role.Price)).ShouldBe(expected:
        [
            ("unassigned", 0), ("gatherer", 8), ("hunter", 15), ("melee-warrior", 15), ("warrior-archer", 15),
            ("worker", 8), ("lumberjack", 10), ("workshop-master", 12),
        ]);
        jobs.TryGetRole(id: "hunter", role: out JobRole? hunter).ShouldBeTrue();
        hunter.ShouldNotBeNull().RequiredItems.ShouldBe(expected: ["IT-07", "IT-02"]);
        jobs.TryGetRole(id: "melee-warrior", role: out JobRole? melee).ShouldBeTrue();
        melee.ShouldNotBeNull().RequiredItems.ShouldBe(expected: ["IT-03", "IT-04", "IT-05", "IT-06", "IT-26"]);
        jobs.TryGetRole(id: "warrior-archer", role: out JobRole? archer).ShouldBeTrue();
        archer.ShouldNotBeNull().RequiredItems.ShouldBe(expected: ["IT-07", "IT-02"]);
        jobs.TryGetRole(id: "worker", role: out JobRole? worker).ShouldBeTrue();
        worker.ShouldNotBeNull().RequiredItems.ShouldBe(expected: ["IT-25"]);
        jobs.TryGetRole(id: "lumberjack", role: out JobRole? lumberjack).ShouldBeTrue();
        lumberjack.ShouldNotBeNull().RequiredItems.ShouldBe(expected: ["IT-26"]);
        jobs.TryGetRole(id: "workshop-master", role: out JobRole? master).ShouldBeTrue();
        master.ShouldNotBeNull().RequiredItems.ShouldBeEmpty();
        jobs.TryGetRole(id: "farmer", role: out _).ShouldBeFalse();
        jobs.Equipment.DecisionIntervalMilliseconds.ShouldBe(expected: 20000m);
        jobs.Equipment.MeleePreference.ShouldBe(expected: ["IT-06", "IT-05", "IT-26", "IT-04", "IT-03"]);
        jobs.Equipment.BowPreference.ShouldBe(expected: ["IT-07"]);
        (jobs.Equipment.HunterArrowReserve, jobs.Equipment.ArcherArrowReserve).ShouldBe(expected: (30, 60));
        jobs.Equipment.RestockCalmMilliseconds.ShouldBe(expected: 5000m);
        jobs.Work.OverridePriority.ShouldBe(expected: ["safety-escape", "immediate-self-defense", "necessary-food",
            "essential-restocking"]);
        jobs.Work.UnassignedPriority.ShouldBe(expected: ["paid-main-repair", "paid-outer-wall-repair",
            "other-paid-repair", "paid-construction-upgrade", "paid-clearing", "corpse-hauling", "fireside-idle"]);
        (jobs.Work.MaximumWorkers, jobs.Work.WorkerRole).ShouldBe(expected: (3, "worker"));
        jobs.Hauling.ReturnKilograms.ShouldBe(expected: definitions.Locomotion.Load.Soft * 0.8m);
        jobs.Hauling.ReturnKilograms.ShouldBe(expected: 16m);
        jobs.Hauling.Priority.ShouldBe(expected: ["money", "ammunition", "usable-combat-gear", "food", "containers",
            "clothing", "broken-gear"]);
    }

    /// <summary>Each DT-07 copy of a DT-01, DT-03 or DT-06 value must equal its authority.</summary>
    [Fact]
    public void CampDefinitions_DuplicatedJobValues_RequireEquality()
    {
        string jobs = "content/config/jobs.json";
        RejectChange(path: jobs, original: "\"populationCap\": 100", changed: "\"populationCap\": 99",
                field: "recruitment.populationCap != content/config/run.json recruitedSurvivorCap");
        RejectChange(path: jobs, original: "\"initialRole\": \"unassigned\"",
                changed: "\"initialRole\": \"gatherer\"", field: "recruitment.initialRole");
        RejectChange(path: jobs, original: "\"IT-17\"", changed: "\"IT-16\"", field: "recruitment.outfitRefs");
        RejectChange(path: jobs, original: "\"softLoadKilograms\": 20", changed: "\"softLoadKilograms\": 21",
                field: "hauling.softLoadKilograms != content/config/survivors.json load.softKilograms");
        RejectChange(path: jobs, original: "\"returnKilograms\": 16", changed: "\"returnKilograms\": 15",
                field: "hauling.returnKilograms");
        RejectChange(path: jobs, original: "\"enemyClearanceUnits\": 12", changed: "\"enemyClearanceUnits\": 11",
                field: "safety.enemyClearanceUnits != content/config/survivors.json safeEnemyDistanceUnits");
        RejectChange(path: jobs, original: "\"noWallRefugeUnits\": 12", changed: "\"noWallRefugeUnits\": 13",
                field: "safety.noWallRefugeUnits");
        RejectChange(path: jobs, original: "\"restockEnemyClearanceUnits\": 12",
                changed: "\"restockEnemyClearanceUnits\": 13", field: "equipment.restockEnemyClearanceUnits");
        RejectChange(path: jobs, original: "\"emptyDelaySeconds\": 180", changed: "\"emptyDelaySeconds\": 179",
                field: "hauling.emptyDelaySeconds != content/config/inventory.json cleanup.emptyDelaySeconds");
    }

    /// <summary>Out-of-range DT-07 values and broken role or priority relationships stop run creation.</summary>
    [Fact]
    public void CampDefinitions_InvalidJobValues_Reject()
    {
        string jobs = "content/config/jobs.json";
        RejectChange(path: jobs, original: "\"price\": 12,\n    \"placesByMainTier\"",
                changed: "\"price\": 0,\n    \"placesByMainTier\"", field: "price");
        RejectChange(path: jobs, original: "\"roleId\": \"gatherer\",\n      \"price\": 8",
                changed: "\"roleId\": \"gatherer\",\n      \"price\": 0", field: "roles.gatherer.price");
        RejectChange(path: jobs, original: "\"price\": 0,", changed: "\"price\": 5,",
                field: "roles.unassigned.price");
        RejectChange(path: jobs, original: "\"price\": 0,", changed: "\"price\": -1,",
                field: "roles.unassigned.price");
        RejectChange(path: jobs, original: "\"roleId\": \"gatherer\"", changed: "\"roleId\": \"farmer\"",
                field: "roleId");
        RejectChange(path: jobs, original: "\"IT-03\",", changed: "\"IT-99\",", field: "requiredItems");
        RejectChange(path: jobs, original: "\"IT-06\",\n      \"IT-05\",",
                changed: "\"IT-07\",\n      \"IT-05\",", field: "meleePreference");
        RejectChange(path: jobs, original: "\"fireside-idle\"", changed: "\"nap\"", field: "unassignedPriority");
        RejectChange(path: jobs, original: "\"maximumWorkers\": 3", changed: "\"maximumWorkers\": 0",
                field: "maximumWorkers");
        RejectChange(path: jobs, original: "\"decisionIntervalSeconds\": 20",
                changed: "\"decisionIntervalSeconds\": 601", field: "decisionIntervalSeconds");
        RejectChange(path: jobs, original: "\"returnSoftLoadFraction\": 0.8",
                changed: "\"returnSoftLoadFraction\": 1.5", field: "returnSoftLoadFraction");
        RejectChange(path: jobs, original: "\"sameRoleCharge\": 0", changed: "\"sameRoleCharge\": 1",
                field: "sameRoleCharge");
    }

    /// <summary>Every DT-08 section is typed, and the NPC food cooldown stays apart from the player cooldown.</summary>
    [Fact]
    public void CampDefinitions_PackagedFoodAndWildlife_ExposeTypedValues()
    {
        RunDefinitions definitions = RunDefinitions.Default;
        FoodSettings food = definitions.Camp.Food;
        food.SalePrices.OrderBy(keySelector: pair => pair.Key, comparer: StringComparer.Ordinal)
                .Select(selector: pair => (pair.Key, pair.Value))
                .ShouldBe(expected: [("IT-08", 1), ("IT-09", 2), ("IT-10", 4), ("IT-28", 1)]);
        food.NpcReserveItems.ShouldBe(expected: 3);
        (food.NpcHealthThreshold, food.NpcStaminaThreshold).ShouldBe(expected: (0.6m, 0.3m));
        food.NpcCooldownMilliseconds.ShouldBe(expected: 6000m);
        definitions.Vitals.FoodCooldown.ShouldBe(expected: 2000m);
        food.Plants.Values.OrderBy(keySelector: plant => plant.Id, comparer: StringComparer.Ordinal)
                .Select(selector: plant => (plant.Id, plant.ItemId, plant.DawnStock))
                .ShouldBe(expected: [("berry", "IT-08", 8), ("fruit", "IT-09", 6)]);
        food.GatherMillisecondsPerItem.ShouldBe(expected: 3000m);
        WildlifeSettings wildlife = definitions.Camp.Wildlife;
        wildlife.Batch.Select(selector: entry => (entry.Species, entry.Count))
                .ShouldBe(expected: [("rabbit", 2), ("deer", 1)]);
        wildlife.Prey.Values.OrderBy(keySelector: prey => prey.Meat)
                .Select(selector: prey => (prey.Id, prey.Health, prey.FleeSpeedUnitsPerSecond, prey.Meat))
                .ShouldBe(expected: [("rabbit", 15m, 4m, 2), ("deer", 40m, 4.5m, 5)]);
        (wildlife.DangerDistanceSubunits, wildlife.HunterBeyondBorderSubunits).ShouldBe(expected: (8000L, 60000L));
        wildlife.MeatItemId.ShouldBe(expected: "IT-10");
    }

    /// <summary>The DT-09 camp map is typed in subunits with derived ordinals and placement relationships.</summary>
    [Fact]
    public void CampDefinitions_PackagedSites_ExposeTypedValues()
    {
        SiteMap sites = RunDefinitions.Default.Camp.Sites;
        (sites.LeftEdgeSubunits, sites.RightEdgeSubunits).ShouldBe(expected: (-320000L, 320000L));
        sites.Portals.Select(selector: portal => (portal.Id, portal.Ordinal, portal.XSubunits)).ShouldBe(expected:
        [
            ("left.portal.1", 1, -100000L), ("left.portal.2", 2, -190000L), ("left.portal.3", 3, -280000L),
            ("right.portal.1", 1, 100000L), ("right.portal.2", 2, 190000L), ("right.portal.3", 3, 280000L),
        ]);
        sites.Portals.Select(selector: portal => portal.Side).Distinct()
                .ShouldBe(expected: [MapSide.Left, MapSide.Right]);
        sites.Walls.Length.ShouldBe(expected: 8);
        sites.Towers.Length.ShouldBe(expected: 8);
        sites.Walls.Concat(second: sites.Towers).Where(predicate: site => site.ClearingId is null)
                .Select(selector: site => (site.Id, site.Ordinal, site.XSubunits)).ShouldBe(expected:
                [
                    ("left.wall.1", 1, -25000L), ("right.wall.1", 1, 25000L), ("left.tower.1", 1, -21000L),
                    ("right.tower.1", 1, 21000L),
                ]);
        sites.Walls.Single(predicate: wall => wall.Id is "left.wall.4").RequiredDestroyedPortals
                .ShouldBe(expected: ["left.portal.1", "left.portal.2"]);
        sites.Walls.All(predicate: wall => wall.BlocksZombies).ShouldBeTrue();
        sites.Towers.Any(predicate: tower => tower.BlocksZombies).ShouldBeFalse();
        sites.Clearings.Select(selector: clearing => (clearing.Id, clearing.Ordinal)).ShouldBe(expected:
        [
            ("left.clearing.1", 1), ("left.clearing.2", 2), ("left.clearing.3", 3), ("right.clearing.1", 1),
            ("right.clearing.2", 2), ("right.clearing.3", 3),
        ]);
        foreach (MapClearing clearing in sites.Clearings)
        {
            clearing.Unlocks.ShouldBe(expected: sites.Walls.Concat(second: sites.Towers).Where(predicate: site =>
                    StringComparer.Ordinal.Equals(x: site.ClearingId, y: clearing.Id))
                    .Select(selector: site => site.Id), ignoreOrder: true);
        }

        sites.Plants.Length.ShouldBe(expected: 6);
        sites.WildlifeZones.Select(selector: zone => zone.WidthSubunits).Distinct().ShouldBe(expected: [15000L]);
        sites.WildlifeZones.Length.ShouldBe(expected: 6);
    }

    /// <summary>Plant stock, wildlife batch, wildlife cap and refuge distance each have one authority.</summary>
    [Fact]
    public void CampDefinitions_DuplicatedWorldValues_RequireEquality()
    {
        string food = "content/config/food-wildlife.json";
        string map = "content/config/map-sites.json";
        RejectChange(path: food, original: "\"livingCap\": 24", changed: "\"livingCap\": 23",
                field: "wildlife.livingCap != content/config/run.json livingWildlifeCap");
        RejectChange(path: food, original: "\"dawnStock\": 8", changed: "\"dawnStock\": 9",
                field: "plants.dawnStock != content/config/food-wildlife.json plants.dawnStock", reported: map);
        RejectChange(path: food, original: "\"rabbit\": 2", changed: "\"rabbit\": 3",
                field: "wildlifeZones.batch != content/config/food-wildlife.json wildlife.batchPerZone",
                reported: map);
        RejectChange(path: map, original: "\"refugeUnits\": 12", changed: "\"refugeUnits\": 13",
                field: "boundaries.refugeUnits != content/config/survivors.json refugeDistanceUnits");
    }

    /// <summary>Out-of-range DT-08 values and broken DT-09 placement rules stop run creation.</summary>
    [Fact]
    public void CampDefinitions_InvalidWorldValues_Reject()
    {
        string food = "content/config/food-wildlife.json";
        string map = "content/config/map-sites.json";
        RejectChange(path: map, original: "\"x\": -245", changed: "\"x\": -330", field: "x");
        RejectChange(path: map, original: "\"x\": -25,", changed: "\"x\": 25,", field: "side");
        RejectChange(path: map, original: "\"id\": \"left.berry.2\"", changed: "\"id\": \"left.wall.2\"",
                field: "id.left.wall.2");
        RejectChange(path: map, original: "\"x\": -155", changed: "\"x\": -90", field: "requiresDestroyedPortals");
        RejectChange(path: map, original: "\"left.wall.3\",\n        \"left.tower.3\"",
                changed: "\"left.wall.4\",\n        \"left.tower.3\"", field: "unlocks");
        RejectChange(path: map, original: "\"center\": -130", changed: "\"center\": -100", field: "center");
        RejectChange(path: map, original: "\"kind\": \"fruit\",\n      \"x\": -16,",
                changed: "\"kind\": \"melon\",\n      \"x\": -16,", field: "kind");
        RejectChange(path: food, original: "\"salePrice\": 2", changed: "\"salePrice\": 0", field: "salePrice");
        RejectChange(path: food, original: "\"cooldownSeconds\": 6", changed: "\"cooldownSeconds\": 0",
                field: "cooldownSeconds");
        RejectChange(path: food, original: "\"meatItemRef\": \"IT-10\"", changed: "\"meatItemRef\": \"IT-09\"",
                field: "meatItemRef");
        RejectChange(path: food, original: "\"preyId\": \"deer\"", changed: "\"preyId\": \"wolf\"",
                field: "preyId.wolf");
        RejectChange(path: food, original: "\"activePortalCrossing\": false",
                changed: "\"activePortalCrossing\": true", field: "activePortalCrossing");
    }

    /// <summary>
    /// The offset of a clearing tree is a number with at most three decimals inside the clearing, and its width is
    /// one that is more than zero and at most the extent. Everything else stops run creation and names the field.
    /// </summary>
    [Theory]
    [InlineData("offset", "\"near\"")]
    [InlineData("offset", "null")]
    [InlineData("offset", "1.0005")]
    [InlineData("offset", "6.001")]
    [InlineData("offset", "-6.001")]
    [InlineData("offset", "1e30")]
    [InlineData("width", "\"wide\"")]
    [InlineData("width", "1.0005")]
    [InlineData("width", "0")]
    [InlineData("width", "-1.5")]
    [InlineData("width", "6.001")]
    public void ClearingTrees_InvalidNumbers_Reject(string field, string value)
    {
        const string Row = "\"x\": -50,\n      \"extent\": 6,\n      \"trees\": [\n        {\n"
                + "          \"offset\": [\n            {0},\n            0\n          ],\n          \"width\": {1},";
        string Tree(string offset, string width)
        {
            return Row.Replace(oldValue: "{0}", newValue: offset, comparisonType: StringComparison.Ordinal)
                    .Replace(oldValue: "{1}", newValue: width, comparisonType: StringComparison.Ordinal);
        }

        bool place = CampSafetyTests.Same(left: field, right: "offset");
        RejectChange(path: "content/config/map-sites.json", original: Tree(offset: "1", width: "1.5"),
                changed: Tree(offset: place ? value : "1", width: place ? "1.5" : value), field: ": " + field);
    }

    /// <summary>The packaged DT-10 document yields typed tiers, clearing prices and the repair rules.</summary>
    [Fact]
    public void CampDefinitions_PackagedStructures_ExposeTypedValues()
    {
        StructureSettings structures = RunDefinitions.Default.Camp.Structures;
        structures.Tiers.Select(selector: tier => tier.Id).ShouldBe(expected:
        [
            "main-1", "main-2", "main-3", "wall-1", "wall-2", "wall-3", "tower-1", "tower-2", "tower-3",
        ]);
        Row(structures: structures, kind: StructureKind.Main).ShouldBe(expected:
        [
            (600m, 0, 0m, null, 100, 50, 0), (1400m, 200, 90000m, null, 300, 150, 1),
            (3200m, 500, 150000m, null, 800, 400, 2),
        ]);
        Row(structures: structures, kind: StructureKind.Wall).ShouldBe(expected:
        [
            (250m, 20, 20000m, 20, 20, 10, 1), (900m, 60, 35000m, 80, 80, 40, 2),
            (2200m, 140, 50000m, 220, 220, 110, 3),
        ]);
        Row(structures: structures, kind: StructureKind.Tower).ShouldBe(expected:
        [
            (300m, 40, 30000m, 40, 40, 20, 1), (800m, 90, 45000m, 130, 130, 65, 2),
            (1600m, 180, 60000m, 310, 310, 155, 3),
        ]);
        structures.Tiers.Where(predicate: tier => tier.Kind is not StructureKind.Main)
                .All(predicate: tier => tier.RebuildWorkerMilliseconds == tier.WorkerMilliseconds).ShouldBeTrue();
        structures.Tier(kind: StructureKind.Wall, tier: 2).PreviousTierId.ShouldBe(
                expected: "wall-1");
        structures.ClearingPrices.Select(selector: price => (price.Ordinal, price.Price, price.WorkerMilliseconds))
                .ShouldBe(expected: [(1, 15, 30000m), (2, 25, 45000m), (3, 35, 60000m)]);
        (structures.UnfinishedHealthFraction, structures.RepairFraction, structures.MinimumRepairFee,
                structures.RepairHealthPerWorkerSecond, structures.StartingMainValuation)
                .ShouldBe(expected: (0.25m, 0.5m, 1, 10m, 100));
    }

    /// <summary>The packaged DT-11 document yields guard profiles, pixel sockets and main attachments.</summary>
    [Fact]
    public void CampDefinitions_PackagedGuards_ExposeTypedValues()
    {
        GuardSettings guards = RunDefinitions.Default.Camp.Guards;
        guards.Profiles.Select(selector: profile => (profile.Tier, profile.Archers, profile.RangeSubunits,
                profile.Damage, profile.IntervalMilliseconds)).ShouldBe(expected:
                [
                    (1, 1, 20000L, 14m, 1400m), (2, 2, 24000L, 20m, 1400m), (3, 3, 28000L, 26m, 1400m),
                ]);
        guards.Profile(tier: 2).Id.ShouldBe(expected: "tower.guard.2");
        guards.Sockets.Keys.Order(comparer: StringComparer.Ordinal)
                .ShouldBe(expected: ["tower-1", "tower-2", "tower-3"]);
        guards.Sockets["tower-1"].Select(selector: socket => (socket.Id, socket.PositionPixels.X,
                socket.PositionPixels.Y, socket.Phase, socket.Facing)).ShouldBe(expected: [("guard-0", 22, 6, 0m, 1)]);
        guards.Sockets["tower-2"].Length.ShouldBe(expected: 2);
        guards.Sockets["tower-3"].Select(selector: socket => (socket.Id, socket.PositionPixels.X, socket.Facing))
                .ShouldBe(expected: [("guard-0", 18, 1), ("guard-1", 48, -1), ("guard-2", 78, 1)]);
        guards.Sockets["tower-3"][2].ProjectileOriginPixels.ShouldBe(expected: new PixelPoint(
                x: 12, y: -11));
        (guards.MainAttachments.CompletedMainTier, guards.MainAttachments.ProfileTier).ShouldBe(expected: (3, 1));
        guards.MainAttachments.Attachments.Select(selector: attachment => (attachment.Id,
                attachment.PositionPixels.X, attachment.PositionPixels.Y)).ShouldBe(expected:
                [
                    ("guard-left", -30, 40), ("guard-right", 146, 40),
                ]);
    }

    /// <summary>The places of the main building, worker limit, attachments and sockets have one authority.</summary>
    [Fact]
    public void CampDefinitions_DuplicatedStructureValues_RequireEquality()
    {
        string structures = "content/config/structures.json";
        string towers = "content/config/towers.json";
        RejectChange(path: structures, original: "\"places\": 6", changed: "\"places\": 7",
                field: "main-1.places != content/config/jobs.json recruitment.placesByMainTier");
        RejectChange(path: structures, original: "\"maximumWorkers\": 3", changed: "\"maximumWorkers\": 4",
                field: "construction.maximumWorkers != content/config/jobs.json work.maximumWorkers");
        RejectChange(path: towers, original: "\"archersPerAttachment\": 1", changed: "\"archersPerAttachment\": 2",
                field: "mainAttachments.archersPerAttachment");
        RejectChange(path: towers, original: "\"attackProfileTier\": 1", changed: "\"attackProfileTier\": 2",
                field: "mainAttachments.attackProfileTier");
        RejectChange(path: towers, original: "\"id\": \"guard-2\"", changed: "\"id\": \"guard-9\"",
                field: "resources.sockets.tower-3 != content/config/structures.json tower-3.socketRefs");
    }

    /// <summary>Broken fee, valuation, rebuild, chain, clearing, socket and targeting rules reject.</summary>
    [Fact]
    public void CampDefinitions_InvalidStructureValues_Reject()
    {
        string structures = "content/config/structures.json";
        string towers = "content/config/towers.json";
        RejectChange(path: structures, original: "\"repairFee\": 50", changed: "\"repairFee\": 51",
                field: "main-1.repairFee");
        RejectChange(path: structures, original: "\"fullValuation\": 300", changed: "\"fullValuation\": 301",
                field: "main-2.fullValuation");
        RejectChange(path: structures, original: "\"rebuildPrice\": 80", changed: "\"rebuildPrice\": 81",
                field: "wall-2.rebuildPrice");
        RejectChange(path: structures, original: "\"requiredCompletedMainTier\": 0",
                changed: "\"requiredCompletedMainTier\": 1", field: "main-1.requiredCompletedMainTier");
        RejectChange(path: structures, original: "\"previousTier\": \"wall-1\"",
                changed: "\"previousTier\": \"tower-1\"", field: "wall-2.previousTier");
        RejectChange(path: structures, original: "\"ordinal\": 3", changed: "\"ordinal\": 4",
                field: "clearingPrices");
        RejectChange(path: structures, original: "\"unfinishedHealthFraction\": 0.25",
                changed: "\"unfinishedHealthFraction\": 1", field: "unfinishedHealthFraction");
        RejectChange(path: towers, original: "\"archers\": 2", changed: "\"archers\": 3",
                field: "tower-2.sockets != profile archers");
        RejectChange(path: towers, original: "\"wildlife\": false", changed: "\"wildlife\": true",
                field: "wildlife");
    }

    /// <summary>The six delivered documents are read first, so their diagnostics and limits are unchanged.</summary>
    [Fact]
    public void CampDefinitions_DeliveredDiagnostics_StayFirst()
    {
        string run = "content/config/run.json";
        string combat = "content/config/combat.json";
        InvalidDataException missing = Should.Throw<InvalidDataException>(actual: () => RunDefinitions.Load(
                read: (candidate, limit) => candidate is "content/config/run.json" or "content/config/towers.json"
                        or "content/config/time.json" ? null : ReadFixture(path: candidate, limit: limit)));
        missing.Message.ShouldBe(expected: "RUN_DEFINITION_INVALID " + run + ": bytes");
        string original = "\"intervalSeconds\": 1.2,";
        var upper = RunDefinitions.Load(read: ReadChanged(path: combat, original: original,
                changed: "\"intervalSeconds\": 600,"));
        upper.Combat.Weapons["IT-07"].Interval.ShouldBe(expected: 600000m);
        upper.Camp.Guards.Profiles.Length.ShouldBe(expected: 3);
        InvalidDataException outside = Should.Throw<InvalidDataException>(actual: () => RunDefinitions.Load(
                read: ReadChanged(path: combat, original: original, changed: "\"intervalSeconds\": 600.001,")));
        outside.Message.ShouldBe(expected: "RUN_DEFINITION_INVALID " + combat + ": intervalSeconds");
        RunDefinitions.MaximumDocumentBytes.ShouldBe(expected: 65536);
        RunDefinitions.MaximumDurationSeconds.ShouldBe(expected: 600);
    }

    /// <summary>Asserts that loading definitions with one text change rejects, naming the file and field.</summary>
    internal static void RejectChange(string path, string original, string changed, string field,
            string? reported = null)
    {
        InvalidDataException error = Should.Throw<InvalidDataException>(actual: () => RunDefinitions.Load(
                read: ReadChanged(path: path, original: original, changed: changed)));
        error.Message.ShouldContain(expected: "RUN_DEFINITION_INVALID " + (reported ?? path) + ": ",
                customMessage: changed);
        error.Message.ShouldContain(expected: field, customMessage: changed);
    }

    private static ImmutableArray<(decimal health, int price, decimal work, int? rebuild, int valuation, int fee,
            int required)> Row(StructureSettings structures, StructureKind kind)
    {
        return [.. structures.Tiers.Where(predicate: tier => tier.Kind == kind).Select(selector: tier =>
                (tier.MaximumHealth, tier.Price, tier.WorkerMilliseconds, tier.RebuildPrice, tier.FullValuation,
                        tier.RepairFee, tier.RequiredCompletedMainTier))];
    }

    private static Func<string, int, byte[]?> ReadChanged(string path, string original, string changed)
    {
        string source = Encoding.UTF8.GetString(bytes: ReadFixture(path: path, limit: RunDefinitions
                .MaximumDocumentBytes));
        int first = source.IndexOf(value: original, comparisonType: StringComparison.Ordinal);
        first.ShouldBeGreaterThanOrEqualTo(expected: 0, customMessage: original);
        source.IndexOf(value: original, startIndex: first + 1, comparisonType: StringComparison.Ordinal)
                .ShouldBe(expected: -1, customMessage: original);
        byte[] bytes = Encoding.UTF8.GetBytes(s: source.Replace(oldValue: original, newValue: changed,
                comparisonType: StringComparison.Ordinal));
        return (candidate, limit) => StringComparer.Ordinal.Equals(x: candidate, y: path) ? bytes
                : ReadFixture(path: candidate, limit: limit);
    }

    private static byte[] ReadFixture(string path, int limit)
    {
        using Stream stream = typeof(FoundationSession).Assembly.GetManifestResourceStream(name: path)
                ?? throw new InvalidOperationException(message: path);
        stream.Length.ShouldBeLessThanOrEqualTo(expected: limit);
        byte[] bytes = new byte[checked((int)stream.Length)];
        stream.ReadExactly(buffer: bytes);
        return bytes;
    }
}
