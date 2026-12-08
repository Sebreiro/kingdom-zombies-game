using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using Audio = KingdomZombies.Foundation.FoundationCampAudio;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves the camp AU cue table against the packaged catalog, packs and PCM banks, the fail-closed resource checks,
/// and the engine-free ledger and mix rules that play each committed camp event at most once (AC-41, A-15).
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07CampAudioTests
{
    /// <summary>Every table row resolves under its own AU category; each bound kind has one packed variant.</summary>
    [Fact]
    public void CampAudioCues_PackagedCatalog_ResolveEveryRoute()
    {
        Audio.Catalog catalog = Catalog();
        Audio.Cues.Length.ShouldBe(expected: 18);
        Audio.Cues.Select(selector: cue => cue.Category).Distinct(comparer: StringComparer.Ordinal)
                .Order(comparer: StringComparer.Ordinal)
                .ShouldBe(expected: ["AU-12", "AU-13", "AU-14", "AU-16", "AU-17", "AU-20", "AU-25", "AU-26"]);
        foreach (Audio.Cue cue in Audio.Cues)
        {
            catalog.Routes[cue.RouteId].Category.ShouldBe(expected: cue.Category, customMessage: cue.Key);
        }

        var bound = new Dictionary<string, string>(comparer: StringComparer.Ordinal)
        {
            ["Dawn"] = "day",
            ["Nightfall"] = "night",
            ["Payment"] = "payment",
            ["SaleProceeds"] = "sale-proceeds",
            ["Recruited"] = "recruit",
            ["JobAssigned"] = "job",
            ["OrderAccepted"] = "order-begin",
        };
        foreach (string kind in Enum.GetNames<RunCamp.EventKind>())
        {
            Audio.EventCue(eventKind: kind).ShouldBe(expected: bound.GetValueOrDefault(key: kind), customMessage: kind);
        }

        Audio.BoundKeys.Order(comparer: StringComparer.Ordinal).ShouldBe(
                expected: bound.Values.Order(comparer: StringComparer.Ordinal));
        ImmutableDictionary<string, Audio.Sample> samples = Audio.BoundSamples(catalog: catalog, packs: Packs());
        foreach (string key in Audio.BoundKeys)
        {
            Audio.Route route = catalog.Routes[Audio.CueOf(key: key).RouteId];
            route.Variants.Length.ShouldBe(expected: 1, customMessage: key);
            samples.ContainsKey(key: route.Variants[0]).ShouldBeTrue(customMessage: key);
        }
    }

    /// <summary>Every bound sample's bank header and PCM region verify against the packaged files.</summary>
    [Fact]
    public void CampAudioSamples_PackagedBanks_VerifyBoundPcm()
    {
        ImmutableArray<Audio.Pack> packs = Packs();
        ImmutableDictionary<string, Audio.Sample> samples = Audio.BoundSamples(catalog: Catalog(), packs: packs);
        samples.Count.ShouldBe(expected: 5);
        foreach (Audio.Sample sample in samples.Values)
        {
            Audio.Bank bank = packs.Single(predicate: pack => StringComparer.Ordinal.Equals(x: pack.Bank.Path,
                    y: sample.BankPath)).Bank;
            (byte[] header, long length, byte[] pcm) = Region(sample: sample);
            Audio.ValidHeader(header: header, fileLength: length, bank: bank);
            Audio.VerifyPcm(pcm: pcm, sample: sample);
        }

        Audio.Sample warning = samples["interface.s268.full"];
        (warning.Offset, warning.Length).ShouldBe(expected: (44L + (1_977_836L * 4), 203_220 * 4));
    }

    /// <summary>Tampered catalogs, packs, headers, PCM and oversized documents fail closed with their codes.</summary>
    [Fact]
    public void CampAudioResources_TamperedInputs_RejectAtomically()
    {
        byte[] catalog = Packaged(path: Audio.CatalogPath);
        Reject(code: "CAMP_AUDIO_JSON", parse: () => Audio.ParseCatalog(catalog: Replace(bytes: catalog,
                oldValue: "\"id\": \"sound-events\",",
                newValue: "\"id\": \"sound-events\", \"id\": \"sound-events\",")));
        Reject(code: "CAMP_AUDIO_IDENTITY", parse: () => Audio.ParseCatalog(catalog: Replace(bytes: catalog,
                oldValue: "\"id\": \"sound-events\"", newValue: "\"id\": \"sound-eventz\"")));
        Reject(code: "CAMP_AUDIO_ROUTE", parse: () => Audio.ParseCatalog(catalog: Replace(bytes: catalog,
                oldValue: "\"id\": \"warning.day-night-retaliation-assault.night\"",
                newValue: "\"id\": \"warning.day-night-retaliation-assault.later\"")));
        Reject(code: "CAMP_AUDIO_ROUTE", parse: () => Audio.ParseCatalog(catalog: Replace(bytes: catalog,
                oldValue: "\"category\": \"AU-20\"", newValue: "\"category\": \"AU-21\"")));
        byte[] pack = Packaged(path: Audio.PackPaths[1]);
        Reject(code: "CAMP_AUDIO_REGION", parse: () => Audio.ParsePack(pack: Replace(bytes: pack,
                oldValue: "\"frames\": 3276941,", newValue: "\"frames\": 2000000,")));
        Audio.Pack parsed = Audio.ParsePack(pack: pack);
        Audio.Sample sample = parsed.Samples.Single(predicate: item => StringComparer.Ordinal.Equals(x: item.Id,
                y: "interface.s268.full"));
        (byte[] header, long length, byte[] pcm) = Region(sample: sample);
        byte[] wrongRate = [.. header];
        BitConverter.TryWriteBytes(destination: wrongRate.AsSpan(start: 24, length: 4), value: 48000).ShouldBeTrue();
        Reject(code: "CAMP_AUDIO_HEADER", parse: () => Audio.ValidHeader(header: wrongRate, fileLength: length,
                bank: parsed.Bank));
        Reject(code: "CAMP_AUDIO_HEADER", parse: () => Audio.ValidHeader(header: header, fileLength: length + 4,
                bank: parsed.Bank));
        byte[] flipped = [.. pcm];
        flipped[0] ^= 1;
        Reject(code: "CAMP_AUDIO_PCM", parse: () => Audio.VerifyPcm(pcm: flipped, sample: sample));
        byte[] oversized = new byte[Audio.MaximumDocumentBytes + 1];
        Reject(code: "CAMP_AUDIO_SIZE", parse: () => Audio.ParseCatalog(catalog: oversized));
        Reject(code: "CAMP_AUDIO_SIZE", parse: () => Audio.ParsePack(pack: oversized));
    }

    /// <summary>A committed Nightfall plays its AU-20 route once, never again while it stays published.</summary>
    [Fact]
    public void CampAudioLedger_RepublishedEvents_PlayOnce()
    {
        FoundationSession session = Phase06InventoryTests.Start();
        session.Step(elapsedMilliseconds: 600_000);
        var ledger = new Audio.Ledger(routes: Catalog().Routes);
        JsonElement world = Phase07ClockTests.World(session: session);
        Audio.Play play = ledger.Take(world: world, sessionId: "run").ShouldHaveSingleItem();
        (play.Kind, play.At, play.CueKey, play.RouteId, play.SampleId).ShouldBe(expected: ("Nightfall", 600_000L,
                "night", "warning.day-night-retaliation-assault.night", "interface.s268.full"));
        play.EventId.ShouldBe(expected: world.GetProperty(propertyName: "CampEvents")[0]
                .GetProperty(propertyName: "Id").GetInt64());
        ledger.Take(world: world, sessionId: "run").ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 1000);
        ledger.Take(world: Phase07ClockTests.World(session: session), sessionId: "run").ShouldBeEmpty();
    }

    /// <summary>Restored, late, unbound and cooldown events never play; a new session clears the ledger.</summary>
    [Fact]
    public void CampAudioLedger_RestoredOrStaleEvents_NeverReplay()
    {
        ImmutableDictionary<string, Audio.Route> routes = Catalog().Routes;
        FoundationSession session = Phase06InventoryTests.Start();
        session.Step(elapsedMilliseconds: 600_000);
        var ledger = new Audio.Ledger(routes: routes);
        ledger.Take(world: Phase07ClockTests.World(session: session), sessionId: "run").ShouldHaveSingleItem();
        FoundationSession restored = Phase07CampSeamTests.Load(data: session.CaptureRunSnapshot());
        ledger.Take(world: Phase07ClockTests.World(session: restored), sessionId: "run").ShouldBeEmpty();
        restored.TryReplaceRunWorld(candidate: Phase07CampSeamTests.Root(session: restored).World).ShouldBeTrue();
        ledger.Take(world: Phase07ClockTests.World(session: restored), sessionId: "run").ShouldBeEmpty();
        ledger.Take(world: Phase07ClockTests.World(session: restored), sessionId: "other").ShouldHaveSingleItem();
        session.Step(elapsedMilliseconds: 1999);
        new Audio.Ledger(routes: routes).Take(world: Phase07ClockTests.World(session: session), sessionId: "run")
                .ShouldHaveSingleItem();
        session.Step(elapsedMilliseconds: 1);
        var late = new Audio.Ledger(routes: routes);
        late.Take(world: Phase07ClockTests.World(session: session), sessionId: "run").ShouldBeEmpty();
        late.Take(world: Phase07ClockTests.World(session: session), sessionId: "run").ShouldBeEmpty();
        var crafted = new Audio.Ledger(routes: routes);
        crafted.Take(world: World(elapsed: 1000, rows: [(1, "InterruptedDanger", 1000)]), sessionId: "run")
                .ShouldBeEmpty();
        crafted.Take(world: World(elapsed: 1100, rows: [(2, "Dawn", 1000), (3, "Dawn", 1050), (4, "Dawn", 1100)]),
                sessionId: "run").Select(selector: item => item.EventId).ShouldBe(expected: [2L, 4L]);
    }

    /// <summary>The overlap and global limit steal the oldest lowest-priority play; volume follows the mix.</summary>
    [Fact]
    public void CampAudioMix_Limits_StealOldestLowestPriority()
    {
        Audio.Catalog catalog = Catalog();
        Audio.Route night = catalog.Routes["warning.day-night-retaliation-assault.night"];
        Audio.Route payment = catalog.Routes["money.payment.accepted-payment"];
        night.MaximumOverlap.ShouldBe(expected: 4);
        catalog.Mix.ConcurrentLimit.ShouldBe(expected: 24);
        List<(long Serial, string RouteId, int Priority)> active =
                [.. Enumerable.Range(start: 1, count: 3).Select(selector: index => ((long)index + 10, night.Id, 100))];
        Audio.Victim(active: active, incoming: night, limit: 24).ShouldBeNull();
        active.Add(item: (7, night.Id, 100));
        Audio.Victim(active: active, incoming: night, limit: 24).ShouldBe(expected: 7);
        List<(long Serial, string RouteId, int Priority)> crowded = Crowd(count: 23);
        Audio.Victim(active: crowded, incoming: payment, limit: 24).ShouldBeNull();
        crowded.Add(item: (500, "route.late", 60));
        Audio.Victim(active: crowded, incoming: payment, limit: 24).ShouldBe(expected: 105);
        Audio.VolumeDb(route: payment, mix: catalog.Mix).ShouldBe(expected: 20 * Math.Log10(d: 0.8 * 0.8 * 0.85),
                tolerance: 1e-9);
        Audio.VolumeDb(route: payment, mix: new Audio.Mix(masterPercent: 0, effectsPercent: 80,
                ambiencePercent: 60, concurrentLimit: 24)).ShouldBe(expected: -80);
    }

    private static List<(long Serial, string RouteId, int Priority)> Crowd(int count)
    {
        return [.. Enumerable.Range(start: 0, count: count).Select(selector: index => ((long)index + 100,
                "route." + index.ToString(provider: CultureInfo.InvariantCulture), index is 5 or 9 ? 60 : 100))];
    }

    private static Audio.Catalog Catalog()
    {
        return Audio.ParseCatalog(catalog: Packaged(path: Audio.CatalogPath));
    }

    private static ImmutableArray<Audio.Pack> Packs()
    {
        return [.. Audio.PackPaths.Select(selector: path => Audio.ParsePack(pack: Packaged(path: path)))];
    }

    private static byte[] Packaged(string path)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game",
                path3: path));
    }

    /// <summary>Reads a bank's header and one sample region with a seek, never the whole bank.</summary>
    private static (byte[] header, long length, byte[] pcm) Region(Audio.Sample sample)
    {
        using FileStream stream = File.OpenRead(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game", path3: sample.BankPath));
        byte[] header = new byte[Audio.HeaderBytes];
        stream.ReadExactly(buffer: header);
        _ = stream.Seek(offset: sample.Offset, origin: SeekOrigin.Begin);
        byte[] pcm = new byte[sample.Length];
        stream.ReadExactly(buffer: pcm);
        return (header, stream.Length, pcm);
    }

    private static byte[] Replace(byte[] bytes, string oldValue, string newValue)
    {
        string text = Encoding.UTF8.GetString(bytes: bytes);
        text.Contains(value: oldValue, comparisonType: StringComparison.Ordinal).ShouldBeTrue(customMessage: oldValue);
        return Encoding.UTF8.GetBytes(s: text.Replace(oldValue: oldValue, newValue: newValue,
                comparisonType: StringComparison.Ordinal));
    }

    private static void Reject(string code, Action parse)
    {
        Should.Throw<InvalidDataException>(actual: parse).Message.ShouldStartWith(expected: code + " ");
    }

    private static JsonElement World(long elapsed, (long id, string kind, long at)[] rows)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Elapsed = elapsed,
            CampEvents = rows.Select(selector: row => new { Id = row.id, Kind = row.kind, At = row.at, Subject = "x" }),
        });
    }
}
