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
            "content/config/time.json", "content/config/jobs.json",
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

    private static void RejectChange(string path, string original, string changed, string field)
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
        error.Message.ShouldContain(expected: "RUN_DEFINITION_INVALID " + path, customMessage: changed);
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
