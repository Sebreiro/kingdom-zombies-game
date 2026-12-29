using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Sound;
using Json = KingdomZombies.Foundation.Camp.Audio.CampAudioJson;

namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>
/// Holds the camp AU cue table and the committed one-shot rules (AC-41, A-15): strict catalog and pack parsing,
/// canonical PCM bank checks and catalog mix decisions. It is engine-free and keeps no state; the ledger that plays
/// each committed camp event at most once is <see cref="CampAudioLedger"/>, the JSON reads are
/// <see cref="CampAudioJson"/> and the Godot player is CampAudioPlayer in the game project.
/// </summary>
internal static class FoundationCampAudio
{
    internal const string CatalogPath = "content/audio/events.json";
    internal const int MaximumDocumentBytes = 2_097_152;
    internal const int MaximumHandled = 4096;
    internal const int MaximumPlayed = 64;
    internal const int HeaderBytes = 44;

    internal static readonly ImmutableArray<string> PackPaths =
    [
        "content/packs/audio-actions.json", "content/packs/audio-interface-ambience.json",
    ];

    /// <summary>The complete camp cue table: every AU route the camp plays, keyed by a stable cue key.</summary>
    internal static readonly ImmutableArray<CampAudioCue> Cues =
    [
        new CampAudioCue(key: "day", category: "AU-20", routeId: "warning.day-night-retaliation-assault.day"),
        new CampAudioCue(key: "night", category: "AU-20", routeId: "warning.day-night-retaliation-assault.night"),
        new CampAudioCue(key: "payment", category: "AU-16", routeId: "money.payment.accepted-payment"),
        new CampAudioCue(key: "sale-proceeds", category: "AU-16", routeId: "money.payment.food-sale-proceeds"),
        new CampAudioCue(key: "recruit", category: "AU-17", routeId: "recruit.equip.recruit-appears"),
        new CampAudioCue(key: "job", category: "AU-17", routeId: "recruit.equip.job-assigned"),
        new CampAudioCue(key: "order-begin", category: "AU-14", routeId: "structure.begin-complete.accepted-begin"),
        new CampAudioCue(key: "complete-wood", category: "AU-14", routeId: "structure.begin-complete.wood-complete"),
        new CampAudioCue(key: "complete-metal", category: "AU-14", routeId: "structure.begin-complete.metal-complete"),
        new CampAudioCue(key: "work-wood", category: "AU-12", routeId: "work.build-repair.wood-build-repair"),
        new CampAudioCue(key: "work-metal", category: "AU-12", routeId: "work.build-repair.metal-build-repair"),
        new CampAudioCue(key: "tree-mark", category: "AU-13", routeId: "tree.clear.mark"),
        new CampAudioCue(key: "tree-chop", category: "AU-13", routeId: "tree.clear.chop"),
        new CampAudioCue(key: "tree-fall", category: "AU-13", routeId: "tree.clear.fall"),
        new CampAudioCue(key: "rejected", category: "AU-25", routeId: "save.error.invalid-action"),
        new CampAudioCue(key: "ui-hover", category: "AU-26", routeId: "ui.action.hover"),
        new CampAudioCue(key: "ui-confirm", category: "AU-26", routeId: "ui.action.confirm"),
        new CampAudioCue(key: "ui-cancel", category: "AU-26", routeId: "ui.action.cancel"),
    ];

    /// <summary>The cue keys of the one-route committed event kinds that <see cref="EventCue"/> binds.</summary>
    internal static readonly ImmutableArray<string> BoundKeys =
    [
        "day", "night", "payment", "sale-proceeds", "recruit", "job", "order-begin",
    ];

    /// <summary>
    /// The cue keys 07-25 triggers through the same table, ledger and player: completion material, clearing mark and
    /// fall, work progress, AU-25 rejections and AU-26 interface sounds.
    /// </summary>
    internal static readonly ImmutableArray<string> TriggerKeys =
    [
        "complete-wood", "complete-metal", "tree-mark", "tree-chop", "tree-fall", "work-wood", "work-metal",
        "rejected", "ui-hover", "ui-confirm", "ui-cancel",
    ];

    /// <summary>The interface request keys the camp window raises (AU-25 and AU-26).</summary>
    internal static readonly ImmutableArray<string> RequestKeys = ["rejected", "ui-hover", "ui-confirm", "ui-cancel"];

    /// <summary>Gets a structure tier's sound material: wood for tiers 1 and 2, metal for tier 3.</summary>
    internal static string Material(int tier)
    {
        return tier >= 3 ? "metal" : "wood";
    }

    /// <summary>
    /// Picks a route's sample under uniform-random-avoid-immediate-repeat: the variant at <paramref name="draw"/>
    /// modulo the count, or the next one when that equals <paramref name="previous"/> and there is a choice.
    /// </summary>
    internal static string Variant(CampAudioRoute route, string? previous, int draw)
    {
        int count = route.Variants.Length;
        int index = ((draw % count) + count) % count;
        return count > 1 && StringComparer.Ordinal.Equals(x: route.Variants[index], y: previous)
                ? route.Variants[(index + 1) % count] : route.Variants[index];
    }

    /// <summary>
    /// Draws the presentation-only variant choice for the <paramref name="serial"/>-th pick of a player seeded with
    /// <paramref name="seed"/>: the SplitMix64 finalizer of their combination, so successive picks spread uniformly
    /// without a System.Random stream (Core's ReplayRandom owns the only one, R-73). It never touches host state.
    /// </summary>
    internal static int Draw(int seed, long serial)
    {
        ulong mixed = unchecked(((ulong)(uint)seed << 32) ^ (ulong)serial) + 0x9E3779B97F4A7C15UL;
        mixed = unchecked((mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL);
        mixed = unchecked((mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL);
        return (int)((mixed ^ (mixed >> 31)) & int.MaxValue);
    }

    /// <summary>Binds a committed camp event kind to its one-route cue key, or returns null.</summary>
    internal static string? EventCue(string eventKind)
    {
        return eventKind switch
        {
            "Dawn" => "day",
            "Nightfall" => "night",
            "Payment" => "payment",
            "SaleProceeds" => "sale-proceeds",
            "Recruited" => "recruit",
            "JobAssigned" => "job",
            "OrderAccepted" => "order-begin",
            _ => null,
        };
    }

    internal static CampAudioCue CueOf(string key)
    {
        return Cues.Single(predicate: cue => StringComparer.Ordinal.Equals(x: cue.Key, y: key));
    }

    /// <summary>
    /// Parses the sound catalog strictly and returns every route of the camp and the campaign and the play limit.
    /// </summary>
    internal static CampAudioCatalog ParseCatalog(ReadOnlySpan<byte> catalog)
    {
        using JsonDocument document = Json.Open(bytes: catalog);
        JsonElement root = document.RootElement;
        if (!StringComparer.Ordinal.Equals(x: Json.Text(parent: root, name: "id", code: "CAMP_AUDIO_IDENTITY"),
                y: "sound-events") || Json.Integer(parent: root, name: "version", minimum: 1, maximum: 1,
                        code: "CAMP_AUDIO_IDENTITY") != 1)
        {
            throw Json.Fail(code: "CAMP_AUDIO_IDENTITY", detail: "sound-events");
        }

        JsonElement defaults = Json.Field(parent: root, name: "defaults", code: "CAMP_AUDIO_ROUTE");
        var mix = new CampAudioMix(concurrentLimit: (int)Json.Integer(parent: defaults,
                name: "gameplayConcurrentLimit", minimum: 1, maximum: 256, code: "CAMP_AUDIO_ROUTE"));
        JsonElement events = Json.Field(parent: root, name: "events", code: "CAMP_AUDIO_ROUTE");
        var routes = new Dictionary<string, CampAudioRoute>(comparer: StringComparer.Ordinal);
        foreach (CampAudioCue cue in Cues.Concat(second: CampaignSounds.Cues))
        {
            CampAudioRoute route = FindRoute(events: events, cue: cue);
            if (route.Variants.Length != 1 && (BoundKeys.Contains(value: cue.Key, comparer: StringComparer.Ordinal)
                    || CampaignSounds.Cues.Contains(item: cue)))
            {
                throw Json.Fail(code: "CAMP_AUDIO_VARIANT", detail: route.Id);
            }

            routes.Add(key: route.Id, value: route);
        }

        return new CampAudioCatalog(routes: routes.ToImmutableDictionary(keyComparer: StringComparer.Ordinal),
                mix: mix);
    }

    /// <summary>Parses one sample pack strictly and returns its bank and every sample's bank region.</summary>
    internal static CampAudioPack ParsePack(ReadOnlySpan<byte> pack)
    {
        using JsonDocument document = Json.Open(bytes: pack);
        JsonElement bankRow = Json.Field(parent: document.RootElement, name: "bank", code: "CAMP_AUDIO_BANK");
        string path = Json.Text(parent: bankRow, name: "path", code: "CAMP_AUDIO_BANK");
        if (path is not ("assets/audio/actions.wav" or "assets/audio/interface-ambience.wav")
                || Json.Integer(parent: bankRow, name: "channels", minimum: 2, maximum: 2, code: "CAMP_AUDIO_BANK") != 2
                || Json.Integer(parent: bankRow, name: "rate", minimum: 44100, maximum: 44100,
                        code: "CAMP_AUDIO_BANK") != 44100
                || Json.Integer(parent: bankRow, name: "sampleWidth", minimum: 2, maximum: 2,
                        code: "CAMP_AUDIO_BANK") != 2)
        {
            throw Json.Fail(code: "CAMP_AUDIO_BANK", detail: path);
        }

        var bank = new CampAudioBank(path: path, frames: Json.Integer(parent: bankRow, name: "frames", minimum: 1,
                maximum: int.MaxValue / 4, code: "CAMP_AUDIO_BANK"));
        var samples = new Dictionary<string, CampAudioSample>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in Json.Field(parent: document.RootElement, name: "samples", code: "CAMP_AUDIO_REGION")
                .EnumerateArray())
        {
            CampAudioSample sample = ReadSample(row: row, bank: bank);
            if (!samples.TryAdd(key: sample.Id, value: sample))
            {
                throw Json.Fail(code: "CAMP_AUDIO_REGION", detail: sample.Id);
            }
        }

        return new CampAudioPack(bank: bank, samples: [.. samples.Values]);
    }

    /// <summary>Finds the one pack sample of every bound route's single variant.</summary>
    internal static ImmutableDictionary<string, CampAudioSample> BoundSamples(CampAudioCatalog catalog,
            IEnumerable<CampAudioPack> packs)
    {
        ImmutableArray<CampAudioSample> all = [.. packs.SelectMany(selector: pack => pack.Samples)];
        var bound = new Dictionary<string, CampAudioSample>(comparer: StringComparer.Ordinal);
        foreach (string key in BoundKeys)
        {
            string variant = catalog.Routes[CueOf(key: key).RouteId].Variants[0];
            CampAudioSample[] matches = [.. all.Where(predicate: sample => StringComparer.Ordinal.Equals(x: sample.Id,
                    y: variant))];
            if (matches.Length != 1)
            {
                throw Json.Fail(code: "CAMP_AUDIO_VARIANT", detail: variant);
            }

            bound[variant] = matches[0];
        }

        return bound.ToImmutableDictionary(keyComparer: StringComparer.Ordinal);
    }

    /// <summary>Requires the canonical 44-byte RIFF/WAVE 44 100 Hz stereo PCM16 header of a whole bank file.</summary>
    internal static void ValidHeader(ReadOnlySpan<byte> header, long fileLength, CampAudioBank bank)
    {
        long data = fileLength - HeaderBytes;
        bool valid = header.Length >= HeaderBytes && data > 0 && data % 4 == 0 && data / 4 == bank.Frames
                && header[..4].SequenceEqual(other: "RIFF"u8)
                && header.Slice(start: 8, length: 8).SequenceEqual(other: "WAVEfmt "u8)
                && header.Slice(start: 36, length: 4).SequenceEqual(other: "data"u8)
                && BinaryPrimitives.ReadUInt32LittleEndian(source: header.Slice(start: 4, length: 4)) == fileLength - 8
                && BinaryPrimitives.ReadInt32LittleEndian(source: header.Slice(start: 16, length: 4)) == 16
                && BinaryPrimitives.ReadInt16LittleEndian(source: header.Slice(start: 20, length: 2)) == 1
                && BinaryPrimitives.ReadInt16LittleEndian(source: header.Slice(start: 22, length: 2)) == 2
                && BinaryPrimitives.ReadInt32LittleEndian(source: header.Slice(start: 24, length: 4)) == 44100
                && BinaryPrimitives.ReadInt32LittleEndian(source: header.Slice(start: 28, length: 4)) == 176400
                && BinaryPrimitives.ReadInt16LittleEndian(source: header.Slice(start: 32, length: 2)) == 4
                && BinaryPrimitives.ReadInt16LittleEndian(source: header.Slice(start: 34, length: 2)) == 16
                && BinaryPrimitives.ReadUInt32LittleEndian(source: header.Slice(start: 40, length: 4)) == data;
        if (!valid)
        {
            throw Json.Fail(code: "CAMP_AUDIO_HEADER", detail: bank.Path);
        }
    }

    /// <summary>Requires the region's length and lowercase SHA-256 to match the sample's pcmSha256.</summary>
    internal static void VerifyPcm(ReadOnlySpan<byte> pcm, CampAudioSample sample)
    {
        if (pcm.Length != sample.Length || !StringComparer.Ordinal.Equals(
                x: Convert.ToHexStringLower(inArray: SHA256.HashData(source: pcm)), y: sample.PcmSha256))
        {
            throw Json.Fail(code: "CAMP_AUDIO_PCM", detail: sample.Id);
        }
    }

    /// <summary>
    /// Returns the route's own gain in decibels, and -80 dB when silent. The player's volumes are not in it: the bus
    /// of the route (<see cref="CampAudioRoute.Bus"/>) and the master bus add them while the cue plays.
    /// </summary>
    internal static double VolumeDb(CampAudioRoute route)
    {
        return SoundGain.Decibels(amplitude: route.Gain);
    }

    /// <summary>
    /// Returns the play to stop under steal-oldest-lowest-priority when the incoming route's overlap or the global
    /// limit is reached: the oldest of the lowest-priority plays of that route, or of all plays. Otherwise null.
    /// </summary>
    internal static long? Victim(IReadOnlyList<(long Serial, string RouteId, int Priority)> active,
            CampAudioRoute incoming, int limit)
    {
        (long Serial, string RouteId, int Priority)[] same = [.. active.Where(predicate: play =>
                StringComparer.Ordinal.Equals(x: play.RouteId, y: incoming.Id))];
        int overlap = Math.Min(val1: incoming.MaximumOverlap, val2: PresentationSettings.Current.EffectLimit);
        IReadOnlyList<(long Serial, string RouteId, int Priority)> pool = same.Length >= overlap
                ? same : active.Count >= limit ? active : [];
        if (pool.Count == 0)
        {
            return null;
        }

        int lowest = pool.Min(selector: play => play.Priority);
        return pool.Where(predicate: play => play.Priority == lowest).Min(selector: play => play.Serial);
    }

    private static CampAudioRoute FindRoute(JsonElement events, CampAudioCue cue)
    {
        CampAudioRoute? found = null;
        foreach (JsonElement item in events.EnumerateArray())
        {
            string category = Json.Text(parent: item, name: "category", code: "CAMP_AUDIO_ROUTE");
            foreach (JsonElement row in Json.Field(parent: item, name: "routes", code: "CAMP_AUDIO_ROUTE")
                    .EnumerateArray())
            {
                if (!StringComparer.Ordinal.Equals(x: Json.Text(parent: row, name: "id", code: "CAMP_AUDIO_ROUTE"),
                        y: cue.RouteId))
                {
                    continue;
                }

                if (found is not null || !StringComparer.Ordinal.Equals(x: category, y: cue.Category))
                {
                    throw Json.Fail(code: "CAMP_AUDIO_ROUTE", detail: cue.RouteId);
                }

                found = ReadRoute(row: row, category: category);
            }
        }

        return found ?? throw Json.Fail(code: "CAMP_AUDIO_ROUTE", detail: cue.RouteId);
    }

    private static CampAudioRoute ReadRoute(JsonElement row, string category)
    {
        string id = Json.Text(parent: row, name: "id", code: "CAMP_AUDIO_ROUTE");
        ImmutableArray<string> variants = [.. Json.Field(parent: row, name: "variants", code: "CAMP_AUDIO_ROUTE")
                .EnumerateArray().Select(selector: item => item.GetString() ?? "")];
        string bus = Json.Text(parent: row, name: "bus", code: "CAMP_AUDIO_ROUTE");
        JsonElement repetition = Json.Field(parent: row, name: "repetition", code: "CAMP_AUDIO_ROUTE");
        bool valid = Json.Field(parent: row, name: "gainLinear", code: "CAMP_AUDIO_ROUTE").TryGetDouble(
                value: out double gain) && double.IsFinite(d: gain) && gain is >= 0 and <= 1
                && bus is "Effects" or "Ambience" && variants.Length > 0
                && variants.All(predicate: variant => variant.Length > 0)
                && StringComparer.Ordinal.Equals(x: Json.Text(parent: repetition, name: "overflow",
                        code: "CAMP_AUDIO_ROUTE"), y: "steal-oldest-lowest-priority");
        if (!valid)
        {
            throw Json.Fail(code: "CAMP_AUDIO_ROUTE", detail: id);
        }

        return new CampAudioRoute(id: id, category: category, variants: variants, bus: bus, gain: gain,
                priority: (int)Json.Integer(parent: row, name: "priority", minimum: 0, maximum: 100,
                        code: "CAMP_AUDIO_ROUTE"),
                cooldownMilliseconds: Json.Integer(parent: row, name: "cooldownMilliseconds", minimum: 0,
                        maximum: 60_000, code: "CAMP_AUDIO_ROUTE"),
                maximumOverlap: (int)Json.Integer(parent: repetition, name: "maximumOverlap", minimum: 1, maximum: 64,
                        code: "CAMP_AUDIO_ROUTE"),
                maximumUnits: (int)Json.Integer(parent: Json.Field(parent: row, name: "attenuation",
                        code: "CAMP_AUDIO_ROUTE"), name: "maximumDistanceUnits", minimum: 1, maximum: 1_000,
                        code: "CAMP_AUDIO_ROUTE"));
    }

    private static CampAudioSample ReadSample(JsonElement row, CampAudioBank bank)
    {
        string id = Json.Text(parent: row, name: "id", code: "CAMP_AUDIO_REGION");
        JsonElement region = Json.Field(parent: row, name: "regionFrames", code: "CAMP_AUDIO_REGION");
        string hash = Json.Text(parent: row, name: "pcmSha256", code: "CAMP_AUDIO_REGION");
        long frames = Json.Integer(parent: row, name: "frames", minimum: 1, maximum: bank.Frames,
                code: "CAMP_AUDIO_REGION");
        if (region.ValueKind != JsonValueKind.Array || region.GetArrayLength() != 2
                || !region[0].TryGetInt64(value: out long first) || !region[1].TryGetInt64(value: out long last)
                || first < 0 || last > bank.Frames || last - first != frames || hash.Length != 64
                || !hash.All(predicate: unit => unit is (>= '0' and <= '9') or (>= 'a' and <= 'f')))
        {
            throw Json.Fail(code: "CAMP_AUDIO_REGION", detail: id);
        }

        return new CampAudioSample(id: id, bankPath: bank.Path, offset: checked(HeaderBytes + (first * 4)),
                length: checked((int)((last - first) * 4)), pcmSha256: hash);
    }
}
