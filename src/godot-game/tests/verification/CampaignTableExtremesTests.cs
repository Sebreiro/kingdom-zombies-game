using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampaignTableRuleTests;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves for each number of the campaign tables that the lowest and the highest value the loader accepts give a run
/// that plays and whose save loads: over the dusk with new waves, and while zombies of all seven kinds are at the camp.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampaignTableExtremesTests
{
    /// <summary>Lists the tables with the part that a case takes, so no case is long.</summary>
    [Theory]
    [InlineData(Zombies, "/common/")]
    [InlineData(Zombies, "/archetypes/")]
    [InlineData(Zombies, "/targeting/")]
    [InlineData(Zombies, "/bloater/")]
    [InlineData(Portals, "/profiles/")]
    [InlineData(Portals, "/defense/")]
    [InlineData(Portals, "/retaliation/")]
    [InlineData(Portals, "/regular/")]
    [InlineData(Portals, "/rally/")]
    [InlineData(Progression, "/stages/")]
    [InlineData(Loot, "/qualities/0/")]
    [InlineData(Loot, "/guarantees/")]
    [InlineData(Loot, "/optional/")]
    [InlineData(Combat, "/attacks/6/")]
    [InlineData(Combat, "/projectiles/1/")]
    [InlineData(Combat, "/contactLimits/")]
    public void LowestAndHighestValue_PlayAndLoad(string path, string part)
    {
        string[] fields = [.. Numbers(node: Table(path: path), at: "").Where(predicate: field =>
                field.StartsWith(value: part, comparisonType: StringComparison.Ordinal) && !Row(field: field))];
        fields.ShouldNotBeEmpty();
        int played = 0;
        foreach (string field in fields)
        {
            foreach (decimal[] values in new[] { _lowest, _highest })
            {
                foreach (decimal value in values)
                {
                    if (Tables(path: path, field: field, value: value) is { } tables)
                    {
                        Play(tables: tables, name: FormattableString.Invariant(formattable: $"{field} {value}"));
                        played++;
                        break;
                    }
                }
            }
        }

        played.ShouldBeGreaterThanOrEqualTo(expected: fields.Length);
    }

    /// <summary>The run of the fight has zombies of all kinds, and they reach and strike the camp.</summary>
    [Fact]
    public void StartingRun_HasAFight()
    {
        RunPublication root = CampSeamTests.Root(session: Restored(tables: _tables.Value, data: _starts.Value.fight));
        root.Population.Survivors.Where(predicate: row => row.Hostile).Select(selector: row => row.Role)
                .Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 7);
        decimal before = root.World.Defenses.Sum(selector: row => row.Health);
        CampSeamTests.Root(session: Played(tables: _tables.Value, data: _starts.Value.fight)).World.Defenses
                .Sum(selector: row => row.Health).ShouldBeLessThan(expected: before);
    }

    private const long Dusk = 1_500_000;
    private const string Days = "/days/";
    private const string Weights = "/variantWeights/";
    private const string StageId = "/stageId";

    /// <summary>The candidates for the lowest and the highest accepted value of a field, the outermost first.</summary>
    private static readonly decimal[] _lowest = [0, 0.001m, 1, 2, 4, 9, 10, 30];

    private static readonly decimal[] _highest = [1_000_000, 10_000, 1000, 600, 100, 55, 48, 30, 25, 20, 8, 4, 1, 0];

    /// <summary>The numbers of a rally that stand in two tables.</summary>
    private static readonly Dictionary<string, string> _shared = new(comparer: StringComparer.Ordinal)
    {
        ["/rally/price"] = "/army/assaultPrice",
        ["/rally/locationInsideWallUnits"] = "/army/rallyInsideWallUnits",
        ["/rally/threatEngagementUnits"] = "/army/threatEngagementUnits",
        ["/rally/archerFiringUnits"] = "/army/archerFiringUnits",
        ["/rally/rebalanceSeconds"] = "/army/rebalanceIntervalSeconds",
    };

    private static readonly Lazy<RunDefinitions> _tables = new(valueFactory: () => Load(edits: Mixed()));

    private static readonly Lazy<(byte[] dusk, byte[] fight)> _starts = new(valueFactory: Prepare);

    /// <summary>
    /// The first stage has zombies of all kinds here, and they are strong enough to live through the night.
    /// </summary>
    private static (string path, string field, JsonNode? value)[] Mixed()
    {
        return [.. Set(path: Progression, field: "/stages/0/variantWeights", value: new JsonArray(16, 14, 14, 14, 14,
                14, 14)), .. Set(path: Progression, field: "/stages/0/regularPerPortal", value: 12),
            .. Enumerable.Range(start: 0, count: 7).SelectMany(selector: index => Set(path: Zombies,
                    field: FormattableString.Invariant(formattable: $"/archetypes/{index}/health"), value: 4000))];
    }

    /// <summary>Loads the tables with one other value, or gives null when the loader refuses it.</summary>
    private static RunDefinitions? Tables(string path, string field, decimal value)
    {
        List<(string path, string field, JsonNode? value)> edits = [.. Mixed(), (path, field, value)];
        if (path is Portals && _shared.TryGetValue(key: field, value: out string? copy))
        {
            edits.Add(item: (Jobs, copy, value));
        }

        if (field is "/regular/releaseSeconds")
        {
            edits.Add(item: (Progression, field, value));
        }

        if (path is Loot && field.StartsWith(value: "/guarantees/archer/arrows/",
                comparisonType: StringComparison.Ordinal))
        {
            string text = field[^1] is '0' ? FormattableString.Invariant(formattable: $"{value}-48")
                    : FormattableString.Invariant(formattable: $"24-{value}");
            edits.Add(item: (Zombies, "/archetypes/5/guarantee", "usable-bow-and-" + text + "-arrows"));
        }

        try
        {
            return Load(edits: [.. edits]);
        }
        catch (System.IO.InvalidDataException)
        {
            return null;
        }
    }

    private static void Play(RunDefinitions tables, string name)
    {
        foreach (byte[] start in new[] { _starts.Value.dusk, _starts.Value.fight })
        {
            FoundationSession run = Played(tables: tables, data: start);
            byte[] saved = run.CaptureRunSnapshot();
            FoundationSession copy = Restored(tables: tables, data: saved, name: name);
            copy.CaptureRunSnapshot().AsSpan().SequenceEqual(other: saved).ShouldBeTrue(customMessage: name);
            foreach (FoundationSession session in new[] { run, copy })
            {
                session.Step(elapsedMilliseconds: 16);
                session.Step(elapsedMilliseconds: 2000);
            }

            copy.CaptureRunSnapshot().AsSpan().SequenceEqual(other: run.CaptureRunSnapshot()).ShouldBeTrue(
                    customMessage: name);
        }
    }

    /// <summary>Hits a portal once and goes on for nine seconds.</summary>
    private static FoundationSession Played(RunDefinitions tables, byte[] data)
    {
        FoundationSession run = Restored(tables: tables, data: data);
        _ = run.DispatchRunAction(identity: (run.Snapshot.SessionId, "local", "host"),
                key: (SurvivorsMeleeTests.Owner, 1, 1), kind: "fixture-portal-attack",
                request: JsonSerializer.SerializeToElement(value: new { Target = "left.portal.1", Damage = 1 }));
        foreach (long step in new long[] { 16, 84, 400, 500, 1000, 1000, 1000, 1000, 2000, 2000 })
        {
            run.Step(elapsedMilliseconds: step);
        }

        return run;
    }

    private static FoundationSession Restored(RunDefinitions tables, byte[] data, string name = "start")
    {
        FoundationSession run = Siege(tables: tables);
        run.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: name + error);
        return run;
    }

    private static FoundationSession Siege(RunDefinitions tables)
    {
        return CampCombatFixture.CreateCamp(mode: "camp-siege", sessionId: "scenario", playerId: "host",
                actorId: "actor", definitions: tables);
    }

    /// <summary>Plays one run to the second before the first scheduled dusk and to the fight at the camp.</summary>
    private static (byte[] dusk, byte[] fight) Prepare()
    {
        FoundationSession run = Siege(tables: _tables.Value);
        CampRolesTests.NothingForAGuard(session: run);
        Walk(run: run, to: Dusk - 1000, step: 10_000);
        byte[] dusk = run.CaptureRunSnapshot();
        Walk(run: run, to: Dusk + 90_000, step: 1000);
        return (dusk, run.CaptureRunSnapshot());
    }

    private static void Walk(FoundationSession run, long to, long step)
    {
        for (long left = to - CampCoherenceTests.Elapsed(session: run); left > 0; left -= step)
        {
            run.Step(elapsedMilliseconds: Math.Min(val1: step, val2: left));
        }
    }

    /// <summary>Is true for a number that its row fixes: its place in the row, or a weight of a sum.</summary>
    private static bool Row(string field)
    {
        return new[] { Days, Weights, StageId }.Any(predicate: part => field.Contains(value: part,
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>Lists every number below a node, by the steps to it.</summary>
    private static IEnumerable<string> Numbers(JsonNode? node, string at)
    {
        return node switch
        {
            JsonObject part => part.SelectMany(selector: pair => Numbers(node: pair.Value, at: at + "/" + pair.Key)),
            JsonArray list => list.Index().SelectMany(selector: row => Numbers(node: row.Item, at: at + "/"
                    + row.Index.ToString(provider: CultureInfo.InvariantCulture))),
            JsonValue value when value.GetValueKind() is JsonValueKind.Number => [at],
            _ => [],
        };
    }
}
