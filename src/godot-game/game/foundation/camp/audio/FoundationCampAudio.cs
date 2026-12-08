using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using KingdomZombies.Foundation.Camp.Cues;

namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>
/// Holds the camp AU cue table and the committed one-shot rules (AC-41, A-15): strict catalog and pack parsing,
/// canonical PCM bank checks, catalog mix decisions and a ledger that plays each committed camp event at most once.
/// This half is engine-free; the Godot player lives in the Player partial.
/// </summary>
internal sealed partial class FoundationCampAudio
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
    internal static readonly ImmutableArray<Cue> Cues =
    [
        new Cue(key: "day", category: "AU-20", routeId: "warning.day-night-retaliation-assault.day"),
        new Cue(key: "night", category: "AU-20", routeId: "warning.day-night-retaliation-assault.night"),
        new Cue(key: "payment", category: "AU-16", routeId: "money.payment.accepted-payment"),
        new Cue(key: "sale-proceeds", category: "AU-16", routeId: "money.payment.food-sale-proceeds"),
        new Cue(key: "recruit", category: "AU-17", routeId: "recruit.equip.recruit-appears"),
        new Cue(key: "job", category: "AU-17", routeId: "recruit.equip.job-assigned"),
        new Cue(key: "order-begin", category: "AU-14", routeId: "structure.begin-complete.accepted-begin"),
        new Cue(key: "complete-wood", category: "AU-14", routeId: "structure.begin-complete.wood-complete"),
        new Cue(key: "complete-metal", category: "AU-14", routeId: "structure.begin-complete.metal-complete"),
        new Cue(key: "work-wood", category: "AU-12", routeId: "work.build-repair.wood-build-repair"),
        new Cue(key: "work-metal", category: "AU-12", routeId: "work.build-repair.metal-build-repair"),
        new Cue(key: "tree-mark", category: "AU-13", routeId: "tree.clear.mark"),
        new Cue(key: "tree-chop", category: "AU-13", routeId: "tree.clear.chop"),
        new Cue(key: "tree-fall", category: "AU-13", routeId: "tree.clear.fall"),
        new Cue(key: "rejected", category: "AU-25", routeId: "save.error.invalid-action"),
        new Cue(key: "ui-hover", category: "AU-26", routeId: "ui.action.hover"),
        new Cue(key: "ui-confirm", category: "AU-26", routeId: "ui.action.confirm"),
        new Cue(key: "ui-cancel", category: "AU-26", routeId: "ui.action.cancel"),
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
    internal static string Variant(Route route, string? previous, int draw)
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

    internal static Cue CueOf(string key)
    {
        return Cues.Single(predicate: cue => StringComparer.Ordinal.Equals(x: cue.Key, y: key));
    }

    /// <summary>Parses the sound catalog strictly and returns every table route and the default mix.</summary>
    internal static Catalog ParseCatalog(ReadOnlySpan<byte> catalog)
    {
        using JsonDocument document = Open(bytes: catalog);
        JsonElement root = document.RootElement;
        if (!StringComparer.Ordinal.Equals(x: Text(parent: root, name: "id", code: "CAMP_AUDIO_IDENTITY"),
                y: "sound-events") || Integer(parent: root, name: "version", minimum: 1, maximum: 1,
                        code: "CAMP_AUDIO_IDENTITY") != 1)
        {
            throw Fail(code: "CAMP_AUDIO_IDENTITY", detail: "sound-events");
        }

        JsonElement defaults = Field(parent: root, name: "defaults", code: "CAMP_AUDIO_ROUTE");
        var mix = new Mix(masterPercent: Percent(parent: defaults, name: "masterPercent"),
                effectsPercent: Percent(parent: defaults, name: "effectsPercent"),
                ambiencePercent: Percent(parent: defaults, name: "ambiencePercent"),
                concurrentLimit: (int)Integer(parent: defaults, name: "gameplayConcurrentLimit", minimum: 1,
                        maximum: 256, code: "CAMP_AUDIO_ROUTE"));
        JsonElement events = Field(parent: root, name: "events", code: "CAMP_AUDIO_ROUTE");
        var routes = new Dictionary<string, Route>(comparer: StringComparer.Ordinal);
        foreach (Cue cue in Cues)
        {
            Route route = FindRoute(events: events, cue: cue);
            if (BoundKeys.Contains(value: cue.Key, comparer: StringComparer.Ordinal) && route.Variants.Length != 1)
            {
                throw Fail(code: "CAMP_AUDIO_VARIANT", detail: route.Id);
            }

            routes.Add(key: route.Id, value: route);
        }

        return new Catalog(routes: routes.ToImmutableDictionary(keyComparer: StringComparer.Ordinal), mix: mix);
    }

    /// <summary>Parses one sample pack strictly and returns its bank and every sample's bank region.</summary>
    internal static Pack ParsePack(ReadOnlySpan<byte> pack)
    {
        using JsonDocument document = Open(bytes: pack);
        JsonElement bankRow = Field(parent: document.RootElement, name: "bank", code: "CAMP_AUDIO_BANK");
        string path = Text(parent: bankRow, name: "path", code: "CAMP_AUDIO_BANK");
        if (path is not ("assets/audio/actions.wav" or "assets/audio/interface-ambience.wav")
                || Integer(parent: bankRow, name: "channels", minimum: 2, maximum: 2, code: "CAMP_AUDIO_BANK") != 2
                || Integer(parent: bankRow, name: "rate", minimum: 44100, maximum: 44100,
                        code: "CAMP_AUDIO_BANK") != 44100
                || Integer(parent: bankRow, name: "sampleWidth", minimum: 2, maximum: 2,
                        code: "CAMP_AUDIO_BANK") != 2)
        {
            throw Fail(code: "CAMP_AUDIO_BANK", detail: path);
        }

        var bank = new Bank(path: path, frames: Integer(parent: bankRow, name: "frames", minimum: 1,
                maximum: int.MaxValue / 4, code: "CAMP_AUDIO_BANK"));
        var samples = new Dictionary<string, Sample>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in Field(parent: document.RootElement, name: "samples", code: "CAMP_AUDIO_REGION")
                .EnumerateArray())
        {
            Sample sample = ReadSample(row: row, bank: bank);
            if (!samples.TryAdd(key: sample.Id, value: sample))
            {
                throw Fail(code: "CAMP_AUDIO_REGION", detail: sample.Id);
            }
        }

        return new Pack(bank: bank, samples: [.. samples.Values]);
    }

    /// <summary>Finds the one pack sample of every bound route's single variant.</summary>
    internal static ImmutableDictionary<string, Sample> BoundSamples(Catalog catalog, IEnumerable<Pack> packs)
    {
        ImmutableArray<Sample> all = [.. packs.SelectMany(selector: pack => pack.Samples)];
        var bound = new Dictionary<string, Sample>(comparer: StringComparer.Ordinal);
        foreach (string key in BoundKeys)
        {
            string variant = catalog.Routes[CueOf(key: key).RouteId].Variants[0];
            Sample[] matches = [.. all.Where(predicate: sample => StringComparer.Ordinal.Equals(x: sample.Id,
                    y: variant))];
            if (matches.Length != 1)
            {
                throw Fail(code: "CAMP_AUDIO_VARIANT", detail: variant);
            }

            bound[variant] = matches[0];
        }

        return bound.ToImmutableDictionary(keyComparer: StringComparer.Ordinal);
    }

    /// <summary>Requires the canonical 44-byte RIFF/WAVE 44 100 Hz stereo PCM16 header of a whole bank file.</summary>
    internal static void ValidHeader(ReadOnlySpan<byte> header, long fileLength, Bank bank)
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
            throw Fail(code: "CAMP_AUDIO_HEADER", detail: bank.Path);
        }
    }

    /// <summary>Requires the region's length and lowercase SHA-256 to match the sample's pcmSha256.</summary>
    internal static void VerifyPcm(ReadOnlySpan<byte> pcm, Sample sample)
    {
        if (pcm.Length != sample.Length || !StringComparer.Ordinal.Equals(
                x: Convert.ToHexStringLower(inArray: SHA256.HashData(source: pcm)), y: sample.PcmSha256))
        {
            throw Fail(code: "CAMP_AUDIO_PCM", detail: sample.Id);
        }
    }

    /// <summary>Returns the route's catalog volume in decibels at the default mix, and -80 dB when silent.</summary>
    internal static double VolumeDb(Route route, Mix mix)
    {
        double bus = StringComparer.Ordinal.Equals(x: route.Bus, y: "Ambience") ? mix.AmbiencePercent
                : mix.EffectsPercent;
        double linear = mix.MasterPercent / 100.0 * (bus / 100.0) * route.Gain;
        return linear <= 0 ? -80 : 20 * Math.Log10(d: linear);
    }

    /// <summary>
    /// Returns the play to stop under steal-oldest-lowest-priority when the incoming route's overlap or the global
    /// limit is reached: the oldest of the lowest-priority plays of that route, or of all plays. Otherwise null.
    /// </summary>
    internal static long? Victim(IReadOnlyList<(long Serial, string RouteId, int Priority)> active, Route incoming,
            int limit)
    {
        (long Serial, string RouteId, int Priority)[] same = [.. active.Where(predicate: play =>
                StringComparer.Ordinal.Equals(x: play.RouteId, y: incoming.Id))];
        IReadOnlyList<(long Serial, string RouteId, int Priority)> pool = same.Length >= incoming.MaximumOverlap
                ? same : active.Count >= limit ? active : [];
        if (pool.Count == 0)
        {
            return null;
        }

        int lowest = pool.Min(selector: play => play.Priority);
        return pool.Where(predicate: play => play.Priority == lowest).Min(selector: play => play.Serial);
    }

    private static JsonDocument Open(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length is 0 or > MaximumDocumentBytes)
        {
            throw Fail(code: "CAMP_AUDIO_SIZE", detail: bytes.Length.ToString(provider: CultureInfo.InvariantCulture));
        }

        try
        {
            return JsonDocument.Parse(utf8Json: bytes.ToArray(), options: new JsonDocumentOptions
            {
                MaxDepth = 16,
                AllowDuplicateProperties = false,
            });
        }
        catch (JsonException error)
        {
            throw new InvalidDataException(message: "CAMP_AUDIO_JSON " + error.Message, innerException: error);
        }
    }

    private static Route FindRoute(JsonElement events, Cue cue)
    {
        Route? found = null;
        foreach (JsonElement item in events.EnumerateArray())
        {
            string category = Text(parent: item, name: "category", code: "CAMP_AUDIO_ROUTE");
            foreach (JsonElement row in Field(parent: item, name: "routes", code: "CAMP_AUDIO_ROUTE").EnumerateArray())
            {
                if (!StringComparer.Ordinal.Equals(x: Text(parent: row, name: "id", code: "CAMP_AUDIO_ROUTE"),
                        y: cue.RouteId))
                {
                    continue;
                }

                if (found is not null || !StringComparer.Ordinal.Equals(x: category, y: cue.Category))
                {
                    throw Fail(code: "CAMP_AUDIO_ROUTE", detail: cue.RouteId);
                }

                found = ReadRoute(row: row, category: category);
            }
        }

        return found ?? throw Fail(code: "CAMP_AUDIO_ROUTE", detail: cue.RouteId);
    }

    private static Route ReadRoute(JsonElement row, string category)
    {
        string id = Text(parent: row, name: "id", code: "CAMP_AUDIO_ROUTE");
        ImmutableArray<string> variants = [.. Field(parent: row, name: "variants", code: "CAMP_AUDIO_ROUTE")
                .EnumerateArray().Select(selector: item => item.GetString() ?? "")];
        string bus = Text(parent: row, name: "bus", code: "CAMP_AUDIO_ROUTE");
        JsonElement repetition = Field(parent: row, name: "repetition", code: "CAMP_AUDIO_ROUTE");
        bool valid = Field(parent: row, name: "gainLinear", code: "CAMP_AUDIO_ROUTE").TryGetDouble(
                value: out double gain) && double.IsFinite(d: gain) && gain is >= 0 and <= 1
                && bus is "Effects" or "Ambience" && variants.Length > 0
                && variants.All(predicate: variant => variant.Length > 0)
                && StringComparer.Ordinal.Equals(x: Text(parent: repetition, name: "overflow",
                        code: "CAMP_AUDIO_ROUTE"), y: "steal-oldest-lowest-priority");
        if (!valid)
        {
            throw Fail(code: "CAMP_AUDIO_ROUTE", detail: id);
        }

        return new Route(id: id, category: category, variants: variants, bus: bus, gain: gain,
                priority: (int)Integer(parent: row, name: "priority", minimum: 0, maximum: 100,
                        code: "CAMP_AUDIO_ROUTE"),
                cooldownMilliseconds: Integer(parent: row, name: "cooldownMilliseconds", minimum: 0,
                        maximum: 60_000, code: "CAMP_AUDIO_ROUTE"),
                maximumOverlap: (int)Integer(parent: repetition, name: "maximumOverlap", minimum: 1, maximum: 64,
                        code: "CAMP_AUDIO_ROUTE"));
    }

    private static Sample ReadSample(JsonElement row, Bank bank)
    {
        string id = Text(parent: row, name: "id", code: "CAMP_AUDIO_REGION");
        JsonElement region = Field(parent: row, name: "regionFrames", code: "CAMP_AUDIO_REGION");
        string hash = Text(parent: row, name: "pcmSha256", code: "CAMP_AUDIO_REGION");
        long frames = Integer(parent: row, name: "frames", minimum: 1, maximum: bank.Frames, code: "CAMP_AUDIO_REGION");
        if (region.ValueKind != JsonValueKind.Array || region.GetArrayLength() != 2
                || !region[0].TryGetInt64(value: out long first) || !region[1].TryGetInt64(value: out long last)
                || first < 0 || last > bank.Frames || last - first != frames || hash.Length != 64
                || !hash.All(predicate: unit => unit is (>= '0' and <= '9') or (>= 'a' and <= 'f')))
        {
            throw Fail(code: "CAMP_AUDIO_REGION", detail: id);
        }

        return new Sample(id: id, bankPath: bank.Path, offset: checked(HeaderBytes + (first * 4)),
                length: checked((int)((last - first) * 4)), pcmSha256: hash);
    }

    private static double Percent(JsonElement parent, string name)
    {
        return Integer(parent: parent, name: name, minimum: 0, maximum: 100, code: "CAMP_AUDIO_ROUTE");
    }

    private static JsonElement Field(JsonElement parent, string name, string code)
    {
        return parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(propertyName: name,
                value: out JsonElement value) ? value : throw Fail(code: code, detail: name);
    }

    private static string Text(JsonElement parent, string name, string code)
    {
        JsonElement value = Field(parent: parent, name: name, code: code);
        return value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : throw Fail(code: code,
                detail: name);
    }

    private static long Integer(JsonElement parent, string name, long minimum, long maximum, string code)
    {
        JsonElement value = Field(parent: parent, name: name, code: code);
        return value.ValueKind == JsonValueKind.Number && value.TryGetInt64(value: out long number)
                && number >= minimum && number <= maximum ? number : throw Fail(code: code, detail: name);
    }

    private static InvalidDataException Fail(string code, string detail)
    {
        return new InvalidDataException(message: code + " " + detail);
    }

    /// <summary>
    /// Turns public CampEvents into one-shot plays. Each event is handled once, keyed by (Id, Kind, At) in a bounded
    /// FIFO, so republishing, restoring or reinstalling a world never replays it; late events (first seen
    /// <see cref="FoundationCampCueState.CueMilliseconds"/> or more after their At: the visual cue's window through
    /// <see cref="FoundationCampCueState.Fresh"/>, E155) and cooldown repeats
    /// are handled without a play, and a new session clears the ledger.
    /// </summary>
    internal sealed class Ledger
    {
        internal Ledger(ImmutableDictionary<string, Route> routes)
        {
            _routes = routes;
        }

        internal ImmutableArray<Play> Take(JsonElement world, string sessionId)
        {
            if (!StringComparer.Ordinal.Equals(x: _session, y: sessionId))
            {
                Reset();
                _session = sessionId;
            }

            if (world.ValueKind != JsonValueKind.Object
                    || !world.TryGetProperty(propertyName: "CampEvents", value: out JsonElement rows)
                    || rows.ValueKind != JsonValueKind.Array
                    || !world.TryGetProperty(propertyName: "Elapsed", value: out JsonElement now))
            {
                return [];
            }

            long elapsed = now.GetInt64();
            Dictionary<string, (string Kind, string State, int Tier)> sites = Sites(world: world);
            ImmutableArray<Play>.Builder plays = ImmutableArray.CreateBuilder<Play>();
            foreach ((long id, string kind, long at, string? subject) in rows.EnumerateArray().Select(selector: row => (
                    Id: row.GetProperty(propertyName: "Id").GetInt64(),
                    Kind: row.GetProperty(propertyName: "Kind").GetString() ?? "",
                    At: row.GetProperty(propertyName: "At").GetInt64(),
                    Subject: row.TryGetProperty(propertyName: "Subject", value: out JsonElement value)
                            && value.ValueKind is JsonValueKind.String ? value.GetString() : null))
                    .OrderBy(keySelector: row => row.Id))
            {
                if (!Handle(key: (id, kind, at)) || !FoundationCampCueState.Fresh(elapsed: elapsed, at: at))
                {
                    continue;
                }

                foreach (string key in Keys(kind: kind, subject: subject, sites: sites))
                {
                    Route route = _routes[CueOf(key: key).RouteId];
                    if (_lastPlay.TryGetValue(key: route.Id, value: out long last)
                            && at - last < route.CooldownMilliseconds)
                    {
                        continue;
                    }

                    _lastPlay[route.Id] = at;
                    plays.Add(item: new Play(eventId: id, kind: kind, at: at, cueKey: key, routeId: route.Id,
                            sampleId: route.Variants[0], priority: route.Priority));
                }
            }

            return plays.ToImmutable();
        }

        internal void Reset()
        {
            _session = null;
            _handled.Clear();
            _order.Clear();
            _lastPlay.Clear();
        }

        private readonly ImmutableDictionary<string, Route> _routes;
        private readonly HashSet<(long id, string kind, long at)> _handled = [];
        private readonly Queue<(long id, string kind, long at)> _order = new();
        private readonly Dictionary<string, long> _lastPlay = new(comparer: StringComparer.Ordinal);
        private string? _session;

        private bool Handle((long id, string kind, long at) key)
        {
            if (!_handled.Add(item: key))
            {
                return false;
            }

            _order.Enqueue(item: key);
            while (_order.Count > MaximumHandled)
            {
                _ = _handled.Remove(item: _order.Dequeue());
            }

            return true;
        }

        /// <summary>
        /// Gets the cue keys of one committed event: 07-09's bound key, plus tree-mark for an accepted clearing order
        /// (interpretation 1); a completion plays tree-fall for a clearing and the wood or metal completion of the
        /// subject's tier for a structure, and nothing for a destroyed or missing subject.
        /// </summary>
        private static ImmutableArray<string> Keys(string kind, string? subject,
                Dictionary<string, (string Kind, string State, int Tier)> sites)
        {
            bool known = sites.TryGetValue(key: subject ?? "", value: out (string Kind, string State, int Tier) site);
            if (kind is "OrderCompleted")
            {
                return !known || site.State is "Destroyed" ? [] : site.Kind is "Clearing" ? ["tree-fall"]
                        : ["complete-" + Material(tier: site.Tier)];
            }

            if (EventCue(eventKind: kind) is not { } bound)
            {
                return [];
            }

            return kind is "OrderAccepted" && site.Kind is "Clearing" ? [bound, "tree-mark"] : [bound];
        }

        /// <summary>Reads the Kind, State and Tier of every public Sites row by ID, skipping malformed rows.</summary>
        private static Dictionary<string, (string Kind, string State, int Tier)> Sites(JsonElement world)
        {
            var sites = new Dictionary<string, (string Kind, string State, int Tier)>(
                    comparer: StringComparer.Ordinal);
            if (!world.TryGetProperty(propertyName: "Sites", value: out JsonElement rows)
                    || rows.ValueKind is not JsonValueKind.Array)
            {
                return sites;
            }

            foreach (JsonElement row in rows.EnumerateArray())
            {
                if (row.ValueKind is JsonValueKind.Object
                        && row.TryGetProperty(propertyName: "Id", value: out JsonElement id)
                        && row.TryGetProperty(propertyName: "Kind", value: out JsonElement kind)
                        && row.TryGetProperty(propertyName: "State", value: out JsonElement state)
                        && row.TryGetProperty(propertyName: "Tier", value: out JsonElement tier)
                        && tier.ValueKind is JsonValueKind.Number && tier.TryGetInt32(value: out int level)
                        && id.ValueKind is JsonValueKind.String && id.GetString() is { } key)
                {
                    sites[key] = (kind.ValueKind is JsonValueKind.String ? kind.GetString() ?? "" : "",
                            state.ValueKind is JsonValueKind.String ? state.GetString() ?? "" : "", level);
                }
            }

            return sites;
        }
    }

    /// <summary>
    /// Turns committed work progress into AU-12/AU-13 work plays (interpretation 3): within 20 u of the local
    /// survivor, one play per observed increase of whole worker-seconds (repairs: whole 10-health steps), keyed by
    /// site, order kind and order tier. A first observation, a republish, a restore to the same value, a fall and a
    /// site beyond 20 u play nothing; a new session clears the baselines. It holds no randomness.
    /// </summary>
    internal sealed class Progress
    {
        internal const long RangeSubunits = 20_000;
        internal const double HealthPerStep = 10;

        internal Progress(ImmutableDictionary<string, Route> routes)
        {
            _routes = routes;
        }

        /// <summary>Takes one world's work plays; <paramref name="variant"/> picks each sample.</summary>
        internal ImmutableArray<Play> Take(JsonElement world, string sessionId, string? local,
                Func<string, int, string> variant)
        {
            if (!StringComparer.Ordinal.Equals(x: _session, y: sessionId))
            {
                _baselines.Clear();
                _session = sessionId;
            }

            if (world.ValueKind is not JsonValueKind.Object
                    || !world.TryGetProperty(propertyName: "Sites", value: out JsonElement rows)
                    || rows.ValueKind is not JsonValueKind.Array
                    || !world.TryGetProperty(propertyName: "Elapsed", value: out JsonElement now))
            {
                return [];
            }

            decimal? localX = LocalX(world: world, local: local);
            ImmutableArray<Play>.Builder plays = ImmutableArray.CreateBuilder<Play>();
            foreach (JsonElement row in rows.EnumerateArray())
            {
                if (Observe(row: row) is not { } work)
                {
                    continue;
                }

                bool increased = _baselines.TryGetValue(key: work.Key, value: out long before) && work.Units > before;
                _baselines[work.Key] = work.Units;
                if (increased && localX is { } x && Math.Abs(value: x - work.X) <= RangeSubunits)
                {
                    Route route = _routes[CueOf(key: work.Cue).RouteId];
                    plays.Add(item: new Play(eventId: 0, kind: "Work", at: now.GetInt64(), cueKey: work.Cue,
                            routeId: route.Id, sampleId: variant(arg1: route.Id, arg2: (int)work.Units),
                            priority: route.Priority));
                }
            }

            if (_baselines.Count > MaximumHandled)
            {
                _baselines.Clear();
            }

            return plays.ToImmutable();
        }

        internal void Reset()
        {
            _session = null;
            _baselines.Clear();
        }

        private readonly ImmutableDictionary<string, Route> _routes;
        private readonly Dictionary<string, long> _baselines = new(comparer: StringComparer.Ordinal);
        private string? _session;

        /// <summary>Reads one ordered Sites row's progress units, work cue and baseline key, or null.</summary>
        private static (string Key, long Units, string Cue, decimal X)? Observe(JsonElement row)
        {
            if (row.ValueKind is not JsonValueKind.Object
                    || !row.TryGetProperty(propertyName: "Order", value: out JsonElement order)
                    || order.ValueKind is not JsonValueKind.String || order.GetString() is not { } kind
                    || !row.TryGetProperty(propertyName: "Id", value: out JsonElement id)
                    || id.ValueKind is not JsonValueKind.String
                    || !row.TryGetProperty(propertyName: "X", value: out JsonElement x)
                    || x.ValueKind is not JsonValueKind.Number || !x.TryGetDecimal(value: out decimal at))
            {
                return null;
            }

            bool repair = kind is "Repair";
            if (!row.TryGetProperty(propertyName: repair ? "Health" : "WorkDone", value: out JsonElement amount))
            {
                return null;
            }

            int tier = Tier(row: row, name: repair ? "Tier" : "OrderTier") ?? Tier(row: row, name: "Tier") ?? 1;
            if (amount.ValueKind is not JsonValueKind.Number || !amount.TryGetDouble(value: out double value)
                    || !double.IsFinite(d: value))
            {
                return null;
            }

            string cue = kind is "Clearing" ? "tree-chop" : "work-" + Material(tier: tier);
            long units = (long)Math.Floor(d: repair ? value / HealthPerStep : value);
            return (id.GetString() + "|" + kind + "|" + tier.ToString(provider: CultureInfo.InvariantCulture), units,
                    cue, at);
        }

        private static int? Tier(JsonElement row, string name)
        {
            return row.TryGetProperty(propertyName: name, value: out JsonElement tier)
                    && tier.ValueKind is JsonValueKind.Number && tier.TryGetInt32(value: out int level) && level >= 1
                    ? level : null;
        }

        private static decimal? LocalX(JsonElement world, string? local)
        {
            if (local is null || !world.TryGetProperty(propertyName: "Actors", value: out JsonElement actors)
                    || actors.ValueKind is not JsonValueKind.Array)
            {
                return null;
            }

            foreach (JsonElement actor in actors.EnumerateArray())
            {
                if (actor.TryGetProperty(propertyName: "Id", value: out JsonElement id)
                        && StringComparer.Ordinal.Equals(x: id.GetString(), y: local)
                        && actor.TryGetProperty(propertyName: "X", value: out JsonElement x)
                        && x.ValueKind is JsonValueKind.Number && x.TryGetDecimal(value: out decimal at))
                {
                    return at;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Collects the interface sound requests of one frame (AU-25, AU-26): rejected is kept; ui-cancel supersedes
    /// ui-confirm and ui-hover, and ui-confirm supersedes ui-hover queued in the same frame; duplicates collapse; more
    /// than <see cref="Limit"/> pending entries drop the oldest hover first, then the oldest entry.
    /// </summary>
    internal sealed class Requests
    {
        internal const int Limit = 16;

        internal int Count => _pending.Count;

        /// <summary>Queues one interface request; any key outside <see cref="RequestKeys"/> throws.</summary>
        internal void Add(string key)
        {
            if (!RequestKeys.Contains(value: key, comparer: StringComparer.Ordinal))
            {
                throw new ArgumentOutOfRangeException(paramName: nameof(key), actualValue: key,
                        message: "CAMP_AUDIO_REQUEST");
            }

            if (_pending.Contains(value: key, comparer: StringComparer.Ordinal)
                    || (key is "ui-hover" && _pending.Any(predicate: item => item is "ui-confirm" or "ui-cancel"))
                    || (key is "ui-confirm" && _pending.Contains(value: "ui-cancel", comparer: StringComparer.Ordinal)))
            {
                return;
            }

            _ = _pending.RemoveAll(match: item => key switch
            {
                "ui-cancel" => item is "ui-confirm" or "ui-hover",
                "ui-confirm" => item is "ui-hover",
                _ => false,
            });
            _pending.Add(item: key);
            while (_pending.Count > Limit)
            {
                int hover = _pending.IndexOf(item: "ui-hover");
                _pending.RemoveAt(index: hover >= 0 ? hover : 0);
            }
        }

        /// <summary>Takes and clears the pending requests in arrival order.</summary>
        internal ImmutableArray<string> Take()
        {
            ImmutableArray<string> taken = [.. _pending];
            _pending.Clear();
            return taken;
        }

        private readonly List<string> _pending = [];
    }

    /// <summary>One camp cue: its stable key, its AU category and its catalog route.</summary>
    internal sealed record Cue
    {
        internal Cue(string key, string category, string routeId)
        {
            Key = key;
            Category = category;
            RouteId = routeId;
        }

        internal string Key { get; }
        internal string Category { get; }
        internal string RouteId { get; }
    }

    /// <summary>One catalog route with the mix values the player uses.</summary>
    internal sealed record Route
    {
        internal Route(string id, string category, ImmutableArray<string> variants, string bus, double gain,
                int priority, long cooldownMilliseconds, int maximumOverlap)
        {
            Id = id;
            Category = category;
            Variants = variants;
            Bus = bus;
            Gain = gain;
            Priority = priority;
            CooldownMilliseconds = cooldownMilliseconds;
            MaximumOverlap = maximumOverlap;
        }

        internal string Id { get; }
        internal string Category { get; }
        internal ImmutableArray<string> Variants { get; }
        internal string Bus { get; }
        internal double Gain { get; }
        internal int Priority { get; }
        internal long CooldownMilliseconds { get; }
        internal int MaximumOverlap { get; }
    }

    /// <summary>The catalog's default volumes and its global concurrent-play limit.</summary>
    internal sealed record Mix
    {
        internal Mix(double masterPercent, double effectsPercent, double ambiencePercent, int concurrentLimit)
        {
            MasterPercent = masterPercent;
            EffectsPercent = effectsPercent;
            AmbiencePercent = ambiencePercent;
            ConcurrentLimit = concurrentLimit;
        }

        internal double MasterPercent { get; }
        internal double EffectsPercent { get; }
        internal double AmbiencePercent { get; }
        internal int ConcurrentLimit { get; }
    }

    /// <summary>The parsed table routes keyed by route ID, and the default mix.</summary>
    internal sealed record Catalog
    {
        internal Catalog(ImmutableDictionary<string, Route> routes, Mix mix)
        {
            Routes = routes;
            Mix = mix;
        }

        internal ImmutableDictionary<string, Route> Routes { get; }
        internal Mix Mix { get; }
    }

    /// <summary>One packaged PCM bank file and its frame count.</summary>
    internal sealed record Bank
    {
        internal Bank(string path, long frames)
        {
            Path = path;
            Frames = frames;
        }

        internal string Path { get; }
        internal long Frames { get; }
    }

    /// <summary>One sample's byte region inside its bank and its PCM hash.</summary>
    internal sealed record Sample
    {
        internal Sample(string id, string bankPath, long offset, int length, string pcmSha256)
        {
            Id = id;
            BankPath = bankPath;
            Offset = offset;
            Length = length;
            PcmSha256 = pcmSha256;
        }

        internal string Id { get; }
        internal string BankPath { get; }
        internal long Offset { get; }
        internal int Length { get; }
        internal string PcmSha256 { get; }
    }

    /// <summary>One parsed sample pack: its bank and its samples.</summary>
    internal sealed record Pack
    {
        internal Pack(Bank bank, ImmutableArray<Sample> samples)
        {
            Bank = bank;
            Samples = samples;
        }

        internal Bank Bank { get; }
        internal ImmutableArray<Sample> Samples { get; }
    }

    /// <summary>One play the ledger allows for a committed event.</summary>
    internal sealed record Play
    {
        internal Play(long eventId, string kind, long at, string cueKey, string routeId, string sampleId, int priority)
        {
            EventId = eventId;
            Kind = kind;
            At = at;
            CueKey = cueKey;
            RouteId = routeId;
            SampleId = sampleId;
            Priority = priority;
        }

        internal long EventId { get; }
        internal string Kind { get; }
        internal long At { get; }
        internal string CueKey { get; }
        internal string RouteId { get; }
        internal string SampleId { get; }
        internal int Priority { get; }
    }
}
