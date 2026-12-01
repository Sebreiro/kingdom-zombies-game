using System;
using System.IO;
using System.Linq;
using System.Text;
using KingdomZombies.Core;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves the typed camp configuration, its single authorities and its startup rejections.</summary>
[Trait("Tier", "1")]
public sealed class Phase07CampDefinitionsTests
{
    /// <summary>A run created from the packaged documents carries DT-02 time and the DT-01 camp fields.</summary>
    [Fact]
    public void CampDefinitions_PackagedRun_ExposeTimeAndOpening()
    {
        var session = FoundationSession.CreateFromResources(sessionId: "run", playerId: "host",
                actorId: "host-wire", read: ReadFixture);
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
        ]);
    }

    /// <summary>A missing or invalid time document, or an invalid opening field, stops run creation.</summary>
    [Fact]
    public void CampDefinitions_InvalidTimeOrOpening_RejectBeforeSession()
    {
        string time = "content/config/time.json";
        string run = "content/config/run.json";
        InvalidDataException missing = Should.Throw<InvalidDataException>(actual: () =>
                FoundationSession.CreateFromResources(sessionId: "run", playerId: "host", actorId: "host-wire",
                        read: (candidate, limit) => StringComparer.Ordinal.Equals(x: candidate, y: time) ? null
                                : ReadFixture(path: candidate, limit: limit)));
        missing.Message.ShouldContain(expected: "RUN_DEFINITION_INVALID " + time + ": bytes");
        RejectChange(path: time, original: "\"daylightSeconds\": 600", changed: "\"daylightSeconds\": 600.001",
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
        RejectChange(path: run, original: "\"recruitedSurvivorCap\": 100", changed: "\"recruitedSurvivorCap\": 7",
                field: "recruitedSurvivorCap");
    }

    /// <summary>The packaged DT-07 document yields typed recruitment, roles, equipment, work and hauling.</summary>
    [Fact]
    public void CampDefinitions_PackagedJobs_ExposeTypedValues()
    {
        RunDefinitions definitions = RunDefinitions.Default;
        RunCampDefinitions.JobSettings jobs = definitions.Camp.Jobs;
        jobs.MoneyItemId.ShouldBe(expected: "IT-01");
        jobs.Recruitment.Price.ShouldBe(expected: 12);
        jobs.Recruitment.FiresideCapByMainTier.ShouldBe(expected: [8, 12, 16]);
        jobs.Recruitment.FiresideCapacity(completedMainTier: 2).ShouldBe(expected: 12);
        jobs.Roles.Select(selector: role => (role.Id, role.Price)).ShouldBe(expected:
        [
            ("unassigned", 5), ("gatherer", 8), ("hunter", 15), ("melee-warrior", 15), ("warrior-archer", 15),
        ]);
        jobs.TryGetRole(id: "hunter", role: out RunCampDefinitions.Role? hunter).ShouldBeTrue();
        hunter.ShouldNotBeNull().RequiredItems.ShouldBe(expected: ["IT-07", "IT-02"]);
        jobs.TryGetRole(id: "melee-warrior", role: out RunCampDefinitions.Role? melee).ShouldBeTrue();
        melee.ShouldNotBeNull().RequiredItems.ShouldBe(expected: ["IT-03", "IT-04", "IT-05", "IT-06"]);
        jobs.TryGetRole(id: "warrior-archer", role: out RunCampDefinitions.Role? archer).ShouldBeTrue();
        archer.ShouldNotBeNull().RequiredItems.ShouldBe(expected: ["IT-07", "IT-02"]);
        jobs.TryGetRole(id: "farmer", role: out _).ShouldBeFalse();
        jobs.Equipment.DecisionIntervalMilliseconds.ShouldBe(expected: 20000m);
        jobs.Equipment.MeleePreference.ShouldBe(expected: ["IT-06", "IT-05", "IT-04", "IT-03"]);
        jobs.Equipment.BowPreference.ShouldBe(expected: ["IT-07"]);
        (jobs.Equipment.HunterArrowReserve, jobs.Equipment.ArcherArrowReserve).ShouldBe(expected: (30, 60));
        jobs.Equipment.RestockCalmMilliseconds.ShouldBe(expected: 5000m);
        jobs.Work.OverridePriority.ShouldBe(expected: ["safety-escape", "immediate-self-defense", "necessary-food",
            "essential-restocking"]);
        jobs.Work.UnassignedPriority.ShouldBe(expected: ["paid-main-repair", "paid-outer-wall-repair",
            "other-paid-repair", "paid-construction-upgrade", "paid-clearing", "corpse-hauling", "fireside-idle"]);
        (jobs.Work.MaximumWorkers, jobs.Work.WorkerRole).ShouldBe(expected: (3, "unassigned"));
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
        RejectChange(path: jobs, original: "\"price\": 12", changed: "\"price\": 0", field: "price");
        RejectChange(path: jobs, original: "\"price\": 8", changed: "\"price\": 0", field: "price");
        RejectChange(path: jobs, original: "\"roleId\": \"gatherer\"", changed: "\"roleId\": \"farmer\"",
                field: "roleId");
        RejectChange(path: jobs, original: "\"IT-03\",", changed: "\"IT-99\",", field: "requiredItems");
        RejectChange(path: jobs, original: "\"IT-06\",", changed: "\"IT-07\",", field: "meleePreference");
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
        RunCampDefinitions.FoodSettings food = definitions.Camp.Food;
        food.SalePrices.OrderBy(keySelector: pair => pair.Key, comparer: StringComparer.Ordinal)
                .Select(selector: pair => (pair.Key, pair.Value))
                .ShouldBe(expected: [("IT-08", 1), ("IT-09", 2), ("IT-10", 4)]);
        food.NpcReserveItems.ShouldBe(expected: 3);
        (food.NpcHealthThreshold, food.NpcStaminaThreshold).ShouldBe(expected: (0.6m, 0.3m));
        food.NpcCooldownMilliseconds.ShouldBe(expected: 6000m);
        definitions.Vitals.FoodCooldown.ShouldBe(expected: 2000m);
        food.Plants.Values.OrderBy(keySelector: plant => plant.Id, comparer: StringComparer.Ordinal)
                .Select(selector: plant => (plant.Id, plant.ItemId, plant.DawnStock))
                .ShouldBe(expected: [("berry", "IT-08", 8), ("fruit", "IT-09", 6)]);
        food.GatherMillisecondsPerItem.ShouldBe(expected: 3000m);
        RunCampDefinitions.WildlifeSettings wildlife = definitions.Camp.Wildlife;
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
        RunCampDefinitions.SiteMap sites = RunDefinitions.Default.Camp.Sites;
        (sites.LeftEdgeSubunits, sites.RightEdgeSubunits).ShouldBe(expected: (-320000L, 320000L));
        sites.Portals.Select(selector: portal => (portal.Id, portal.Ordinal, portal.XSubunits)).ShouldBe(expected:
        [
            ("left.portal.1", 1, -100000L), ("left.portal.2", 2, -190000L), ("left.portal.3", 3, -280000L),
            ("right.portal.1", 1, 100000L), ("right.portal.2", 2, 190000L), ("right.portal.3", 3, 280000L),
        ]);
        sites.Portals.Select(selector: portal => portal.Side).Distinct()
                .ShouldBe(expected: [RunCampDefinitions.Side.Left, RunCampDefinitions.Side.Right]);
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
        foreach (RunCampDefinitions.Clearing clearing in sites.Clearings)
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
        RejectChange(path: food, original: "\"salePrice\": 1", changed: "\"salePrice\": 0", field: "salePrice");
        RejectChange(path: food, original: "\"cooldownSeconds\": 6", changed: "\"cooldownSeconds\": 0",
                field: "cooldownSeconds");
        RejectChange(path: food, original: "\"meatItemRef\": \"IT-10\"", changed: "\"meatItemRef\": \"IT-09\"",
                field: "meatItemRef");
        RejectChange(path: food, original: "\"activePortalCrossing\": false",
                changed: "\"activePortalCrossing\": true", field: "activePortalCrossing");
    }

    private static void RejectChange(string path, string original, string changed, string field,
            string? reported = null)
    {
        string source = Encoding.UTF8.GetString(bytes: ReadFixture(path: path, limit: RunDefinitions
                .MaximumDocumentBytes));
        int first = source.IndexOf(value: original, comparisonType: StringComparison.Ordinal);
        first.ShouldBeGreaterThanOrEqualTo(expected: 0, customMessage: original);
        source.IndexOf(value: original, startIndex: first + 1, comparisonType: StringComparison.Ordinal)
                .ShouldBe(expected: -1, customMessage: original);
        byte[] bytes = Encoding.UTF8.GetBytes(s: source.Replace(oldValue: original, newValue: changed,
                comparisonType: StringComparison.Ordinal));
        InvalidDataException error = Should.Throw<InvalidDataException>(actual: () => RunDefinitions.Load(
                read: (candidate, limit) => StringComparer.Ordinal.Equals(x: candidate, y: path) ? bytes
                        : ReadFixture(path: candidate, limit: limit)));
        error.Message.ShouldContain(expected: "RUN_DEFINITION_INVALID " + (reported ?? path) + ": ",
                customMessage: changed);
        error.Message.ShouldContain(expected: field, customMessage: changed);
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
