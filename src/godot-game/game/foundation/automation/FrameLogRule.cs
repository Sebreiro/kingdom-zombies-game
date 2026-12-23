using System;

namespace KingdomZombies.Foundation.Automation;

/// <summary>
/// Decides whether a frame record gets the complete world. A few people and zombies always do. In a large fight only
/// one record of 100 ms does, because the world is the largest part of a record.
/// </summary>
internal sealed class FrameLogRule
{
    /// <summary>The most living and dead people and zombies in a world that every record holds.</summary>
    internal const int MaximumBodies = 64;

    /// <summary>Decides for the next record and remembers the time of a complete one.</summary>
    /// <param name="session">The ID of the run, or null without one.</param>
    /// <param name="nowMilliseconds">The time of this computer.</param>
    /// <param name="bodies">The living and dead people and zombies in the world.</param>
    /// <param name="captureWaits">Whether a picture of this frame was asked for.</param>
    internal bool Complete(string? session, long nowMilliseconds, int bodies, bool captureWaits)
    {
        bool complete = bodies <= MaximumBodies || captureWaits || _at is not { } last || nowMilliseconds < last
                || nowMilliseconds - last >= CompleteMilliseconds
                || !StringComparer.Ordinal.Equals(x: session, y: _session);
        if (complete)
        {
            (_session, _at) = (session, nowMilliseconds);
        }

        return complete;
    }

    private const long CompleteMilliseconds = 100;

    private string? _session;
    private long? _at;
}
