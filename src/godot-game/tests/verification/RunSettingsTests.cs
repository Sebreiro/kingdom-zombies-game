using System;
using System.Linq;
using System.Text;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves how the six values of the host get into the files of a run: which fields change together, which values are
/// allowed, and what a host reads about a wrong one.
/// </summary>
[Trait("Tier", "1")]
public sealed class RunSettingsTests
{
    /// <summary>The first night and the free days before it change together, and no other file changes.</summary>
    [Fact]
    public void Apply_StartNight_WritesBothFields()
    {
        RunDocuments shipped = Shipped();
        RunDocuments edited = (RunSettings.From(documents: shipped) with { StartNight = 4 }).Apply(documents: shipped);
        At(documents: edited, path: "firstScheduledNight").ShouldBe(expected: "4");
        At(documents: edited, path: "openingWaveFreeDays").ShouldBe(expected: "3");
        RunDocuments.Paths.Where(predicate: path => !Text(documents: edited, path: path).Equals(
                value: Text(documents: shipped, path: path), comparisonType: StringComparison.Ordinal)).ShouldBe(
                        expected: [TimePath]);
        RunSettings.From(documents: edited).StartNight.ShouldBe(expected: 4);
    }

    /// <summary>Without a change no byte is written again.</summary>
    [Fact]
    public void Apply_NothingChanged_ReturnsTheSameObject()
    {
        RunDocuments shipped = Shipped();
        RunSettings.From(documents: shipped).Apply(documents: shipped).ShouldBeSameAs(expected: shipped);
    }

    /// <summary>
    /// A run with these files plays through four dusks. The waves are those that the campaign itself planned.
    /// </summary>
    [Fact]
    public void FirstWave_StartNight4_IsInNight4()
    {
        RunDocuments shipped = Shipped();
        RunDocuments edited = (RunSettings.From(documents: shipped) with { StartNight = 4 }).Apply(documents: shipped);
        var session = FoundationSession.CreateFromResources(sessionId: "night-4", playerId: "player",
                actorId: "actor", secret: "night-4", read: edited.Bytes);
        for (int night = 1; night <= 4; night++)
        {
            long dusk = (night * 900_000) - 300_000;
            while (CampSeamTests.Root(session: session).ElapsedMilliseconds is var now && now < dusk)
            {
                session.Step(elapsedMilliseconds: Math.Min(val1: dusk - now, val2: 15_000));
            }

            RunPublication root = CampSeamTests.Root(session: session);
            root.Campaign.LastNightDay.ShouldBe(expected: night);
            root.Campaign.Waves.Count(predicate: wave => wave.Kind is WaveKind.Regular).ShouldBe(
                    expected: night < 4 ? 0 : 2, customMessage: "night " + night);
        }
    }

    internal const string TimePath = "content/config/time.json";

    /// <summary>Gets the files of the game.</summary>
    internal static RunDocuments Shipped()
    {
        return RunDocuments.Read(read: SurvivorsLoadTests.Resource);
    }

    private static string Text(RunDocuments documents, string path)
    {
        return Encoding.UTF8.GetString(bytes: documents.Bytes(path: path, limit: RunDocuments.MaximumDocumentBytes)
                ?? []);
    }

    /// <summary>Gets the value of one field as JSON.</summary>
    private static string? At(RunDocuments documents, string path, string file = TimePath)
    {
        return ConfigurationMutation.At(json: Text(documents: documents, path: file), path: path)?.ToJsonString();
    }
}
