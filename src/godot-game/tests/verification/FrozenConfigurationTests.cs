using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what a save keeps besides the rows of the run: the exact files that the run started with, and the survivor
/// that each player had last.
/// </summary>
[Trait("Tier", "1")]
public sealed class FrozenConfigurationTests
{
    /// <summary>
    /// The files change after the save: a shorter day and a heavier item. Both runs that are opened from the save keep
    /// the old values and are equal. A new run has the new values.
    /// </summary>
    [Fact]
    public void Phase09_E021_SameSaveTwice_AfterFileEdits_GivesTheSameValues()
    {
        Dictionary<string, byte[]> files = Files();
        var session = FoundationSession.CreateFromResources(sessionId: "frozen", playerId: "host", actorId: "actor",
                secret: "frozen", read: (path, _) => files[key: path]);
        session.Step(elapsedMilliseconds: 5000);
        decimal weight = session.Definitions.Items[key: "IT-01"].WeightKilograms;
        byte[] body = SavedRunTests.Body(session: session);
        FoundationSession first = Open(body: body);
        files[key: TimePath] = Edited(bytes: files[key: TimePath], edit: root => root["daylightSeconds"] = 120);
        files[key: ItemsPath] = Edited(bytes: files[key: ItemsPath], edit: root => root["definitions"].ShouldNotBeNull()
                .AsArray().Single(predicate: row => row.ShouldNotBeNull()["id"].ShouldNotBeNull().GetValue<string>()
                        is "IT-01").ShouldNotBeNull()["weightKilograms"] = 0.5m);
        FoundationSession second = Open(body: body);
        foreach (FoundationSession opened in new[] { first, second })
        {
            RunCampClock.Duration(definitions: opened.Definitions, night: false).ShouldBe(expected: 600_000);
            opened.Definitions.Items[key: "IT-01"].WeightKilograms.ShouldBe(expected: weight);
            opened.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
        }

        var changed = FoundationSession.CreateFromResources(sessionId: "frozen", playerId: "host",
                actorId: "actor", secret: "frozen", read: (path, _) => files[key: path]);
        RunCampClock.Duration(definitions: changed.Definitions, night: false).ShouldBe(expected: 120_000);
        changed.Definitions.Items[key: "IT-01"].WeightKilograms.ShouldBe(expected: 0.5m);
    }

    /// <summary>
    /// The game lowers the highest health and stamina after the save. The save still opens, because it brings its own
    /// limits, and everybody keeps the saved values. Only a new run has the lower limits.
    /// </summary>
    [Fact]
    public void Issue46_LimitsLoweredAfterTheSave_TheSaveStillOpens()
    {
        const string Path = "content/config/survivors.json";
        Dictionary<string, byte[]> files = Files();
        var session = FoundationSession.CreateFromResources(sessionId: "frozen", playerId: "host", actorId: "actor",
                secret: "frozen", read: (path, _) => files[key: path]);
        byte[] body = SavedRunTests.Body(session: session);
        files[key: Path] = Edited(bytes: files[key: Path], edit: root =>
        {
            root["maximumHealth"] = 50;
            root["maximumStamina"] = 50;
        });
        FoundationSession opened = Open(body: body);
        opened.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
        opened.Definitions.MaximumHealth.ShouldBe(expected: 100);
        opened.Definitions.MaximumStamina.ShouldBe(expected: 100);
        var changed = FoundationSession.CreateFromResources(sessionId: "frozen", playerId: "host",
                actorId: "actor", secret: "frozen", read: (path, _) => files[key: path]);
        changed.Definitions.MaximumHealth.ShouldBe(expected: 50);
        changed.TryRestoreRunSnapshot(data: session.CaptureRunSnapshot(), error: out string? error).ShouldBeFalse();
        error.ShouldBe(expected: "RUN_SNAPSHOT_SURVIVOR", customMessage: "the rows alone do not fit");
    }

    /// <summary>
    /// Each of the seventeen files comes back byte for byte, also from a save. Neither the array that the reader gave
    /// nor the one that the caller gets is a way into the files.
    /// </summary>
    [Fact]
    public void Documents_RawBytes_AreKeptExactly()
    {
        Dictionary<string, byte[]> files = Files();
        files.Count.ShouldBe(expected: 17);
        var given = files.ToDictionary(keySelector: file => file.Key, elementSelector: file => file.Value.ToArray(),
                comparer: StringComparer.Ordinal);
        var documents = RunDocuments.Read(read: (path, _) => given[key: path]);
        var session = FoundationSession.CreateFromResources(sessionId: "frozen", playerId: "host", actorId: "actor",
                secret: "frozen", read: (path, _) => files[key: path]);
        RunDocuments saved = SavedRun.FromBody(json: SavedRunTests.Body(session: session)).Documents;
        foreach ((string path, byte[] bytes) in files)
        {
            Array.Clear(array: given[key: path]);
            byte[] kept = documents.Bytes(path: path, limit: RunDocuments.MaximumDocumentBytes).ShouldNotBeNull();
            kept.ShouldBe(expected: bytes);
            Array.Clear(array: kept);
            documents.Bytes(path: path, limit: bytes.Length).ShouldBe(expected: bytes);
            documents.Bytes(path: path, limit: bytes.Length - 1).ShouldBeNull();
            session.Documents.Bytes(path: path, limit: bytes.Length).ShouldBe(expected: bytes);
            saved.Bytes(path: path, limit: bytes.Length).ShouldBe(expected: bytes);
        }

        documents.Bytes(path: "content/config/presentation.json", limit: int.MaxValue).ShouldBeNull();
        RunDocuments.Paths[^1].ShouldBe(expected: RunDocuments.SessionPath);
        RunDocuments.RulePaths.ShouldBe(expected: RunDocuments.Paths[..^1]);
    }

    /// <summary>
    /// A missing, empty, too large or broken file is refused with its path in the message, no matter which file it is
    /// and whether the whole set is read or one file is changed. A path that no run has is refused too.
    /// </summary>
    [Fact]
    public void Documents_WrongFile_IsRefused()
    {
        Dictionary<string, byte[]> files = Files();
        var documents = RunDocuments.Read(read: (path, _) => files[key: path]);
        ImmutableArray<byte[]?> wrong = [null, [], new byte[RunDocuments.MaximumDocumentBytes + 1], [.. "{\"id\":"u8]];
        foreach (string path in files.Keys)
        {
            foreach (byte[]? bytes in wrong)
            {
                Should.Throw<InvalidDataException>(actual: () => RunDocuments.Read(read: (name, _) =>
                        StringComparer.Ordinal.Equals(x: name, y: path) ? bytes : files[key: name]))
                        .Message.ShouldStartWith(expected: "RUN_DEFINITION_INVALID " + path + ": ");
                Should.Throw<InvalidDataException>(actual: () => documents.With(path: path, bytes: bytes))
                        .Message.ShouldStartWith(expected: "RUN_DEFINITION_INVALID " + path + ": ");
            }
        }

        const string Unknown = "content/config/presentation.json";
        Should.Throw<InvalidDataException>(actual: () => documents.With(path: Unknown, bytes: [.. "{}"u8]))
                .Message.ShouldContain(expected: Unknown);
        documents.With(path: TimePath, bytes: Edited(bytes: files[key: TimePath], edit: root =>
                root["daylightSeconds"] = 120)).Definitions.Camp.Time.DaylightMilliseconds
                .ShouldBe(expected: 120_000);
        documents.Definitions.Camp.Time.DaylightMilliseconds.ShouldBe(expected: 600_000);
    }

    /// <summary>
    /// The run remembers 64 players. The next one pushes the oldest one out, and a player who gets another survivor
    /// moves to the end. The list stays the same through a save.
    /// </summary>
    [Fact]
    public void Links_RoundTrip_KeepOrderAndLimit()
    {
        SessionLinks links = SessionLinks.Empty;
        for (int index = 1; index <= 65; index++)
        {
            links = links.With(player: "player-" + index, survivor: "survivor-02");
        }

        links.Find(player: "player-1").ShouldBeNull();
        links.Capture().Select(selector: row => row.PlayerId).ShouldBe(expected: Enumerable.Range(start: 2,
                count: 64).Select(selector: index => "player-" + index));
        links = links.With(player: "player-3", survivor: "survivor-04");
        links.Capture().Length.ShouldBe(expected: 64);
        links.Capture()[^1].PlayerId.ShouldBe(expected: "player-3");
        links.Find(player: "player-3").ShouldBe(expected: "survivor-04");
        links.Without(player: "player-3").Capture().Length.ShouldBe(expected: 63);
        FoundationSession session = SurvivorsInventoryTests.Start();
        session.Persistence.Links = links;
        FoundationSession opened = SavedRunTests.Again(session: session);
        opened.Persistence.Links.Capture().ShouldBe(expected: links.Capture());
        opened.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
    }

    /// <summary>A saved list that is too long, names a player twice or names nobody of the run is refused.</summary>
    [Fact]
    public void Links_InASave_AreChecked()
    {
        FoundationSession session = RunCombatFixture.Create(mode: "field", sessionId: "links", playerId: "host",
                actorId: "actor", definitions: RunDefinitions.Default);
        Refuse(session: session, links: [.. Enumerable.Range(start: 1, count: 65).Select(selector: index =>
                ("player-" + index, "survivor-02"))]);
        Refuse(session: session, links: [("guest", "survivor-02"), ("guest", "survivor-03")]);
        Refuse(session: session, links: [(" ", "survivor-02")]);
        Refuse(session: session, links: [("guest", "survivor-99")]);
        Refuse(session: session, links: [("guest", RunCombatFixture.First)]);
        byte[] good = WithLinks(session: session, links: [("guest", "survivor-02")]);
        session.TryRestoreRunSnapshot(data: good, error: out string? error).ShouldBeTrue(customMessage: error);
    }

    private const string TimePath = "content/config/time.json";
    private const string ItemsPath = "content/config/items.json";

    private static Dictionary<string, byte[]> Files()
    {
        return RunDocuments.Paths.ToDictionary(keySelector: path => path, elementSelector: path =>
                SurvivorsLoadTests.Resource(path: path, limit: RunDocuments.MaximumDocumentBytes),
                comparer: StringComparer.Ordinal);
    }

    private static byte[] Edited(byte[] bytes, Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(utf8Json: bytes).ShouldNotBeNull().AsObject();
        edit(obj: root);
        return Encoding.UTF8.GetBytes(s: root.ToJsonString());
    }

    private static FoundationSession Open(byte[] body)
    {
        return RunResume.Open(saved: SavedRun.FromBody(json: body), sessionId: "frozen", playerId: "host",
                actorId: "actor", label: "host");
    }

    private static void Refuse(FoundationSession session, ImmutableArray<(string Player, string Survivor)> links)
    {
        CampCoherenceTests.Rejects(session: session, data: WithLinks(session: session, links: links))
                .ShouldBe(expected: "RUN_SNAPSHOT_LINKS");
    }

    private static byte[] WithLinks(FoundationSession session,
            ImmutableArray<(string Player, string Survivor)> links)
    {
        return Edited(bytes: session.CaptureRunSnapshot(), edit: root => root["Links"] = new JsonArray(
                items: [.. links.Select(selector: link => new JsonObject
                {
                    ["PlayerId"] = link.Player, ["SurvivorId"] = link.Survivor,
                })]));
    }
}
