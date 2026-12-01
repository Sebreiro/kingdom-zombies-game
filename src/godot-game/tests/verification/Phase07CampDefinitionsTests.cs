using System;
using System.IO;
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
            "content/config/time.json",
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
