using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Camp.Cues;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// The sounds of the campaign that the packaged catalog plays, each once and only while it is fresh. A portal is heard
/// falling only within the range of its route from the own survivor; everybody hears the victory and the defeat. The
/// first world of a session is history, so it plays nothing. No other row has a sound here: defenders and a retaliation
/// come without a warning.
/// </summary>
internal sealed class CampaignSounds
{
    internal CampaignSounds(ImmutableDictionary<string, CampAudioRoute> routes)
    {
        _routes = routes;
    }

    /// <summary>Gets the complete cue table of the campaign, keyed by a stable cue key.</summary>
    internal static ImmutableArray<CampAudioCue> Cues { get; } =
    [
        new CampAudioCue(key: Destroyed, category: "AU-22", routeId: "portal.destroy.permanent-destruction"),
        new CampAudioCue(key: Victory, category: "AU-23", routeId: "outcome.victory"),
        new CampAudioCue(key: Defeat, category: "AU-23", routeId: "outcome.defeat"),
    ];

    /// <summary>Takes the sounds of a public world.</summary>
    /// <param name="world">The newest public world.</param>
    /// <param name="sessionId">The session of the world; another one starts again.</param>
    /// <param name="local">The living survivor of this computer; null for a spectator.</param>
    internal ImmutableArray<CampAudioPlay> Take(JsonElement world, string sessionId, string? local)
    {
        if (world.ValueKind is not JsonValueKind.Object
                || !world.TryGetProperty(propertyName: "Elapsed", value: out JsonElement now))
        {
            return [];
        }

        bool first = !StringComparer.Ordinal.Equals(x: _session, y: sessionId);
        if (first)
        {
            Reset();
            _session = sessionId;
        }

        long elapsed = now.GetInt64();
        ImmutableArray<CampAudioPlay>.Builder plays = ImmutableArray.CreateBuilder<CampAudioPlay>();
        foreach ((string key, string subject, long at, bool audible) in Destructions(world: world, local: local)
                .Concat(second: Ends(world: world)))
        {
            if (Handle(entry: (key, subject, at)) && !first && audible
                    && FoundationCampCueState.Fresh(elapsed: elapsed, at: at) && Play(key: key, at: at) is { } play)
            {
                plays.Add(item: play);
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

    private const string Destroyed = "portal-destroyed";
    private const string Victory = "victory";
    private const string Defeat = "defeat";
    private const double SubunitsPerUnit = 1_000;

    private readonly ImmutableDictionary<string, CampAudioRoute> _routes;
    private readonly HashSet<(string key, string subject, long at)> _handled = [];
    private readonly Queue<(string key, string subject, long at)> _order = new();
    private readonly Dictionary<string, long> _lastPlay = new(comparer: StringComparer.Ordinal);
    private string? _session;

    private static CampAudioCue CueOf(string key)
    {
        return Cues.Single(predicate: cue => StringComparer.Ordinal.Equals(x: cue.Key, y: key));
    }

    /// <summary>Gets every known portal that fell, and whether the own survivor is near enough to hear it.</summary>
    private IEnumerable<(string key, string subject, long at, bool audible)> Destructions(JsonElement world,
            string? local)
    {
        if (!world.TryGetProperty(propertyName: "Portals", value: out JsonElement rows)
                || rows.ValueKind is not JsonValueKind.Array)
        {
            yield break;
        }

        double? place = (double?)CampAudioProgress.LocalX(world: world, local: local);
        double range = _routes[CueOf(key: Destroyed).RouteId].MaximumUnits * SubunitsPerUnit;
        foreach (JsonElement row in rows.EnumerateArray())
        {
            if (row.GetProperty(propertyName: "DestroyedAt") is { ValueKind: JsonValueKind.Number } at)
            {
                yield return (Destroyed, row.GetProperty(propertyName: "Id").GetString() ?? "", at.GetInt64(),
                        place is { } x && Math.Abs(value: row.GetProperty(propertyName: "X").GetDouble() - x)
                                <= range);
            }
        }
    }

    /// <summary>
    /// Gets the victory and the defeat of the run. Each belongs to its picture, so a victory whose card does not show,
    /// because it is closed or a defeat came with it, is not heard.
    /// </summary>
    private static IEnumerable<(string key, string subject, long at, bool audible)> Ends(JsonElement world)
    {
        if (!world.TryGetProperty(propertyName: "Outcome", value: out JsonElement outcome)
                || outcome.ValueKind is not JsonValueKind.Object)
        {
            yield break;
        }

        JsonElement defeat = outcome.GetProperty(propertyName: "DefeatAt");
        if (outcome.GetProperty(propertyName: "VictoryAt") is { ValueKind: JsonValueKind.Number } victory)
        {
            yield return (Victory, "", victory.GetInt64(), defeat.ValueKind is not JsonValueKind.Number
                    && !outcome.GetProperty(propertyName: "Dismissed").GetBoolean());
        }

        if (defeat.ValueKind is JsonValueKind.Number)
        {
            yield return (Defeat, "", defeat.GetInt64(), true);
        }
    }

    private bool Handle((string key, string subject, long at) entry)
    {
        if (!_handled.Add(item: entry))
        {
            return false;
        }

        _order.Enqueue(item: entry);
        while (_order.Count > FoundationCampAudio.MaximumHandled)
        {
            _ = _handled.Remove(item: _order.Dequeue());
        }

        return true;
    }

    /// <summary>Gets the play of a cue, or null within the cooldown of its route.</summary>
    private CampAudioPlay? Play(string key, long at)
    {
        CampAudioRoute route = _routes[CueOf(key: key).RouteId];
        if (_lastPlay.TryGetValue(key: route.Id, value: out long last) && at - last < route.CooldownMilliseconds)
        {
            return null;
        }

        _lastPlay[route.Id] = at;
        return new CampAudioPlay(eventId: at, kind: "Campaign", at: at, cueKey: key, routeId: route.Id,
                sampleId: route.Variants[0], priority: route.Priority);
    }
}
