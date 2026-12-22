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
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Sound;
using Shouldly;
using Xunit;
using CampAudio = KingdomZombies.Foundation.Camp.Audio.FoundationCampAudio;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the camp AU cue table against the packaged catalog, packs and PCM banks, the fail-closed resource checks,
/// and the engine-free ledger and mix rules that play each committed camp event at most once (AC-41, A-15).
/// </summary>
[Trait("Tier", "1")]
public sealed class CampAudioTests
{
    /// <summary>Every table row resolves under its own AU category; each bound kind has one packed variant.</summary>
    [Fact]
    public void CampAudioCues_PackagedCatalog_ResolveEveryRoute()
    {
        CampAudioCatalog catalog = Catalog();
        CampAudio.Cues.Length.ShouldBe(expected: 18);
        CampAudio.Cues.Select(selector: cue => cue.Category).Distinct(comparer: StringComparer.Ordinal)
                .Order(comparer: StringComparer.Ordinal)
                .ShouldBe(expected: ["AU-12", "AU-13", "AU-14", "AU-16", "AU-17", "AU-20", "AU-25", "AU-26"]);
        foreach (CampAudioCue cue in CampAudio.Cues)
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
        foreach (string kind in Enum.GetNames<CampEventKind>())
        {
            CampAudio.EventCue(eventKind: kind)
                    .ShouldBe(expected: bound.GetValueOrDefault(key: kind), customMessage: kind);
        }

        CampAudio.BoundKeys.Order(comparer: StringComparer.Ordinal).ShouldBe(
                expected: bound.Values.Order(comparer: StringComparer.Ordinal));
        ImmutableDictionary<string, CampAudioSample> samples = CampAudio.BoundSamples(
                catalog: catalog,
                packs: Packs());
        foreach (string key in CampAudio.BoundKeys)
        {
            CampAudioRoute route = catalog.Routes[CampAudio.CueOf(key: key).RouteId];
            route.Variants.Length.ShouldBe(expected: 1, customMessage: key);
            samples.ContainsKey(key: route.Variants[0]).ShouldBeTrue(customMessage: key);
        }
    }

    /// <summary>Every bound sample's bank header and PCM region verify against the packaged files.</summary>
    [Fact]
    public void CampAudioSamples_PackagedBanks_VerifyBoundPcm()
    {
        ImmutableArray<CampAudioPack> packs = Packs();
        ImmutableDictionary<string, CampAudioSample> samples = CampAudio.BoundSamples(
                catalog: Catalog(),
                packs: packs);
        samples.Count.ShouldBe(expected: 5);
        foreach (CampAudioSample sample in samples.Values)
        {
            CampAudioBank bank = packs.Single(predicate: pack => StringComparer.Ordinal.Equals(x: pack.Bank.Path,
                    y: sample.BankPath)).Bank;
            (byte[] header, long length, byte[] pcm) = Region(sample: sample);
            CampAudio.ValidHeader(header: header, fileLength: length, bank: bank);
            CampAudio.VerifyPcm(pcm: pcm, sample: sample);
        }

        CampAudioSample warning = samples["interface.s268.full"];
        (warning.Offset, warning.Length).ShouldBe(expected: (44L + (1_977_836L * 4), 203_220 * 4));
    }

    /// <summary>Tampered catalogs, packs, headers, PCM and oversized documents fail closed with their codes.</summary>
    [Fact]
    public void CampAudioResources_TamperedInputs_RejectAtomically()
    {
        byte[] catalog = Packaged(path: CampAudio.CatalogPath);
        Reject(code: "CAMP_AUDIO_JSON", parse: () => CampAudio.ParseCatalog(catalog: Replace(bytes: catalog,
                oldValue: "\"id\": \"sound-events\",",
                newValue: "\"id\": \"sound-events\", \"id\": \"sound-events\",")));
        Reject(code: "CAMP_AUDIO_IDENTITY", parse: () => CampAudio.ParseCatalog(catalog: Replace(bytes: catalog,
                oldValue: "\"id\": \"sound-events\"", newValue: "\"id\": \"sound-eventz\"")));
        Reject(code: "CAMP_AUDIO_ROUTE", parse: () => CampAudio.ParseCatalog(catalog: Replace(bytes: catalog,
                oldValue: "\"id\": \"warning.day-night-retaliation-assault.night\"",
                newValue: "\"id\": \"warning.day-night-retaliation-assault.later\"")));
        Reject(code: "CAMP_AUDIO_ROUTE", parse: () => CampAudio.ParseCatalog(catalog: Replace(bytes: catalog,
                oldValue: "\"category\": \"AU-20\"", newValue: "\"category\": \"AU-21\"")));
        byte[] pack = Packaged(path: CampAudio.PackPaths[1]);
        Reject(code: "CAMP_AUDIO_REGION", parse: () => CampAudio.ParsePack(pack: Replace(bytes: pack,
                oldValue: "\"frames\": 3276941,", newValue: "\"frames\": 2000000,")));
        CampAudioPack parsed = CampAudio.ParsePack(pack: pack);
        CampAudioSample sample = parsed.Samples.Single(predicate: item => StringComparer.Ordinal.Equals(x: item.Id,
                y: "interface.s268.full"));
        (byte[] header, long length, byte[] pcm) = Region(sample: sample);
        byte[] wrongRate = [.. header];
        BitConverter.TryWriteBytes(destination: wrongRate.AsSpan(start: 24, length: 4), value: 48000).ShouldBeTrue();
        Reject(code: "CAMP_AUDIO_HEADER", parse: () => CampAudio.ValidHeader(header: wrongRate, fileLength: length,
                bank: parsed.Bank));
        Reject(code: "CAMP_AUDIO_HEADER", parse: () => CampAudio.ValidHeader(header: header, fileLength: length + 4,
                bank: parsed.Bank));
        byte[] flipped = [.. pcm];
        flipped[0] ^= 1;
        Reject(code: "CAMP_AUDIO_PCM", parse: () => CampAudio.VerifyPcm(pcm: flipped, sample: sample));
        byte[] oversized = new byte[CampAudio.MaximumDocumentBytes + 1];
        Reject(code: "CAMP_AUDIO_SIZE", parse: () => CampAudio.ParseCatalog(catalog: oversized));
        Reject(code: "CAMP_AUDIO_SIZE", parse: () => CampAudio.ParsePack(pack: oversized));
    }

    /// <summary>A committed Nightfall plays its AU-20 route once, never again while it stays published.</summary>
    [Fact]
    public void CampAudioLedger_RepublishedEvents_PlayOnce()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        session.Step(elapsedMilliseconds: 600_000);
        var ledger = new CampAudioLedger(routes: Catalog().Routes);
        JsonElement world = CampClockTests.World(session: session);
        CampAudioPlay play = ledger.Take(world: world, sessionId: "run").ShouldHaveSingleItem();
        (play.Kind, play.At, play.CueKey, play.RouteId, play.SampleId).ShouldBe(expected: ("Nightfall", 600_000L,
                "night", "warning.day-night-retaliation-assault.night", "interface.s268.full"));
        play.EventId.ShouldBe(expected: world.GetProperty(propertyName: "CampEvents")[0]
                .GetProperty(propertyName: "Id").GetInt64());
        ledger.Take(world: world, sessionId: "run").ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 1000);
        ledger.Take(world: CampClockTests.World(session: session), sessionId: "run").ShouldBeEmpty();
    }

    /// <summary>Restored, late, unbound and cooldown events never play; a new session clears the ledger.</summary>
    [Fact]
    public void CampAudioLedger_RestoredOrStaleEvents_NeverReplay()
    {
        ImmutableDictionary<string, CampAudioRoute> routes = Catalog().Routes;
        FoundationSession session = SurvivorsInventoryTests.Start();
        session.Step(elapsedMilliseconds: 600_000);
        var ledger = new CampAudioLedger(routes: routes);
        ledger.Take(world: CampClockTests.World(session: session), sessionId: "run").ShouldHaveSingleItem();
        FoundationSession restored = CampSeamTests.Load(data: session.CaptureRunSnapshot());
        ledger.Take(world: CampClockTests.World(session: restored), sessionId: "run").ShouldBeEmpty();
        restored.TryReplaceRunWorld(candidate: CampSeamTests.Root(session: restored).World).ShouldBeTrue();
        ledger.Take(world: CampClockTests.World(session: restored), sessionId: "run").ShouldBeEmpty();
        ledger.Take(world: CampClockTests.World(session: restored), sessionId: "other").ShouldHaveSingleItem();
        session.Step(elapsedMilliseconds: 1999);
        new CampAudioLedger(routes: routes).Take(world: CampClockTests.World(session: session), sessionId: "run")
                .ShouldHaveSingleItem();
        session.Step(elapsedMilliseconds: 1);
        var late = new CampAudioLedger(routes: routes);
        late.Take(world: CampClockTests.World(session: session), sessionId: "run").ShouldBeEmpty();
        late.Take(world: CampClockTests.World(session: session), sessionId: "run").ShouldBeEmpty();
        var crafted = new CampAudioLedger(routes: routes);
        crafted.Take(world: World(elapsed: 1000, rows: [(1, "InterruptedDanger", 1000)]), sessionId: "run")
                .ShouldBeEmpty();
        crafted.Take(world: World(elapsed: 1100, rows: [(2, "Dawn", 1000), (3, "Dawn", 1050), (4, "Dawn", 1100)]),
                sessionId: "run").Select(selector: item => item.EventId).ShouldBe(expected: [2L, 4L]);
    }

    /// <summary>The overlap and global limit steal the oldest lowest-priority play.</summary>
    [Fact]
    public void CampAudioMix_Limits_StealOldestLowestPriority()
    {
        CampAudioCatalog catalog = Catalog();
        CampAudioRoute night = catalog.Routes["warning.day-night-retaliation-assault.night"];
        CampAudioRoute payment = catalog.Routes["money.payment.accepted-payment"];
        night.MaximumOverlap.ShouldBe(expected: 4);
        catalog.Mix.ConcurrentLimit.ShouldBe(expected: 24);
        List<(long Serial, string RouteId, int Priority)> active =
                [.. Enumerable.Range(start: 1, count: 3).Select(selector: index => ((long)index + 10, night.Id, 100))];
        CampAudio.Victim(active: active, incoming: night, limit: 24).ShouldBeNull();
        active.Add(item: (7, night.Id, 100));
        CampAudio.Victim(active: active, incoming: night, limit: 24).ShouldBe(expected: 7);
        List<(long Serial, string RouteId, int Priority)> crowded = Crowd(count: 23);
        CampAudio.Victim(active: crowded, incoming: payment, limit: 24).ShouldBeNull();
        crowded.Add(item: (500, "route.late", 60));
        CampAudio.Victim(active: crowded, incoming: payment, limit: 24).ShouldBe(expected: 105);
    }

    /// <summary>
    /// A cue keeps only its own gain; its bus and the master bus add the player's volumes. At the shipped volumes the
    /// three together give the loudness of the catalog mix, so no volume is applied twice or lost.
    /// </summary>
    [Fact]
    public void CampAudioMix_ShippedVolumes_KeepTheCatalogLoudness()
    {
        CampAudioCatalog catalog = Catalog();
        var shipped = SoundVolumes.ReadDefaults(preferences: Packaged(path: SoundVolumes.DefaultsPath));
        CampAudioRoute payment = catalog.Routes["money.payment.accepted-payment"];
        CampAudio.VolumeDb(route: payment).ShouldBe(expected: 20 * Math.Log10(d: 0.85), tolerance: 1e-9);
        SoundGain.Decibels(amplitude: 0).ShouldBe(expected: SoundGain.Silent);
        foreach (CampAudioRoute route in catalog.Routes.Values)
        {
            SoundBus bus = Enum.Parse<SoundBus>(value: route.Bus, ignoreCase: false);
            double heard = CampAudio.VolumeDb(route: route) + BusDb(volumes: shipped, bus: bus)
                    + BusDb(volumes: shipped, bus: SoundBus.Master);
            double mix = 0.8 * (bus is SoundBus.Ambience ? 0.6 : 0.8) * route.Gain;
            heard.ShouldBe(expected: 20 * Math.Log10(d: mix), tolerance: 1e-9);
        }
    }

    private static double BusDb(SoundVolumes volumes, SoundBus bus)
    {
        return SoundGain.Decibels(amplitude: SoundGain.Amplitude(percent: volumes.Percent(bus: bus)));
    }

    private static List<(long Serial, string RouteId, int Priority)> Crowd(int count)
    {
        return [.. Enumerable.Range(start: 0, count: count).Select(selector: index => ((long)index + 100,
                "route." + index.ToString(provider: CultureInfo.InvariantCulture), index is 5 or 9 ? 60 : 100))];
    }

    private static CampAudioCatalog Catalog()
    {
        return CampAudio.ParseCatalog(catalog: Packaged(path: CampAudio.CatalogPath));
    }

    private static ImmutableArray<CampAudioPack> Packs()
    {
        return [.. CampAudio.PackPaths.Select(selector: path => CampAudio.ParsePack(pack: Packaged(path: path)))];
    }

    private static byte[] Packaged(string path)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game",
                path3: path));
    }

    /// <summary>Reads a bank's header and one sample region with a seek, never the whole bank.</summary>
    private static (byte[] header, long length, byte[] pcm) Region(CampAudioSample sample)
    {
        using FileStream stream = File.OpenRead(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game", path3: sample.BankPath));
        byte[] header = new byte[CampAudio.HeaderBytes];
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
