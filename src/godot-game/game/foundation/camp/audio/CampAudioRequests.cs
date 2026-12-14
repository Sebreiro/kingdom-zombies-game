using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>
/// Collects the interface sound requests of one frame (AU-25, AU-26): rejected is kept; ui-cancel supersedes
/// ui-confirm and ui-hover, and ui-confirm supersedes ui-hover queued in the same frame; duplicates collapse; more
/// than <see cref="Limit"/> pending entries drop the oldest hover first, then the oldest entry.
/// </summary>
internal sealed class CampAudioRequests
{
    internal const int Limit = 16;

    internal int Count => _pending.Count;

    /// <summary>
    /// Queues one interface request; any key outside <see cref="FoundationCampAudio.RequestKeys"/> throws.
    /// </summary>
    internal void Add(string key)
    {
        if (!FoundationCampAudio.RequestKeys.Contains(value: key, comparer: StringComparer.Ordinal))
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
