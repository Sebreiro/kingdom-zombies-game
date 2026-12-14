using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp.Cues;

namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>
/// Turns public CampEvents into one-shot plays. Each event is handled once, keyed by (Id, Kind, At) in a bounded
/// FIFO, so republishing, restoring or reinstalling a world never replays it; late events (first seen
/// <see cref="FoundationCampCueState.CueMilliseconds"/> or more after their At: the visual cue's window through
/// <see cref="FoundationCampCueState.Fresh"/>, E155) and cooldown repeats
/// are handled without a play, and a new session clears the ledger.
/// </summary>
internal sealed class CampAudioLedger
{
    internal CampAudioLedger(ImmutableDictionary<string, CampAudioRoute> routes)
    {
        _routes = routes;
    }

    internal ImmutableArray<CampAudioPlay> Take(JsonElement world, string sessionId)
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
        ImmutableArray<CampAudioPlay>.Builder plays = ImmutableArray.CreateBuilder<CampAudioPlay>();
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
                CampAudioRoute route = _routes[FoundationCampAudio.CueOf(key: key).RouteId];
                if (_lastPlay.TryGetValue(key: route.Id, value: out long last)
                        && at - last < route.CooldownMilliseconds)
                {
                    continue;
                }

                _lastPlay[route.Id] = at;
                plays.Add(item: new CampAudioPlay(eventId: id, kind: kind, at: at, cueKey: key, routeId: route.Id,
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

    private readonly ImmutableDictionary<string, CampAudioRoute> _routes;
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
        while (_order.Count > FoundationCampAudio.MaximumHandled)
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
                    : ["complete-" + FoundationCampAudio.Material(tier: site.Tier)];
        }

        if (FoundationCampAudio.EventCue(eventKind: kind) is not { } bound)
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
