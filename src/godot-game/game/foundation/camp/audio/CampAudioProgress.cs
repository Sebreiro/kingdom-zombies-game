using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;

namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>
/// Turns committed work progress into AU-12/AU-13 work plays (interpretation 3): within 20 u of the local
/// survivor, one play per observed increase of whole worker-seconds (repairs: whole 10-health steps), keyed by
/// site, order kind and order tier. A first observation, a republish, a restore to the same value, a fall and a
/// site beyond 20 u play nothing; a new session clears the baselines. It holds no randomness.
/// </summary>
internal sealed class CampAudioProgress
{
    internal const long RangeSubunits = 20_000;
    internal const double HealthPerStep = 10;

    internal CampAudioProgress(ImmutableDictionary<string, CampAudioRoute> routes)
    {
        _routes = routes;
    }

    /// <summary>Takes one world's work plays; <paramref name="variant"/> picks each sample.</summary>
    internal ImmutableArray<CampAudioPlay> Take(JsonElement world, string sessionId, string? local,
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
        ImmutableArray<CampAudioPlay>.Builder plays = ImmutableArray.CreateBuilder<CampAudioPlay>();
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
                CampAudioRoute route = _routes[FoundationCampAudio.CueOf(key: work.Cue).RouteId];
                plays.Add(item: new CampAudioPlay(eventId: 0, kind: "Work", at: now.GetInt64(), cueKey: work.Cue,
                        routeId: route.Id, sampleId: variant(arg1: route.Id, arg2: (int)work.Units),
                        priority: route.Priority));
            }
        }

        if (_baselines.Count > FoundationCampAudio.MaximumHandled)
        {
            _baselines.Clear();
        }

        return plays.ToImmutable();
    }

    /// <summary>Gets the place of the own survivor in subunits, or null without a living one.</summary>
    internal static decimal? LocalX(JsonElement world, string? local)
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

    internal void Reset()
    {
        _session = null;
        _baselines.Clear();
    }

    private readonly ImmutableDictionary<string, CampAudioRoute> _routes;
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

        string cue = kind is "Clearing" ? "tree-chop" : "work-" + FoundationCampAudio.Material(tier: tier);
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
}
