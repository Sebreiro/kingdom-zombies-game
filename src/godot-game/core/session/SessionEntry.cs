using System;

namespace KingdomZombies.Core.Session;

/// <summary>Tells how a player came into the run of a <see cref="FoundationSession"/>.</summary>
public static class SessionEntry
{
    /// <summary>
    /// Gets what a present player got at its entry. It is null for a player who is not there, and for the host of a new
    /// run, because it started the run and entered nothing.
    /// </summary>
    public static EntryKind? Of(FoundationSession session, string bindingId)
    {
        ArgumentNullException.ThrowIfNull(argument: session);
        return session.Roster.Entry(bindingId: bindingId);
    }

    /// <summary>
    /// Moves the living survivor of a silent player to the new connection of the same player. It happens in one
    /// revision, so the survivor is free at no moment and nobody else can get it. False means that nothing changed: the
    /// run is closed or lost, the old binding is not there, is the host or has no living survivor.
    /// </summary>
    public static bool Replace(FoundationSession session, string oldBindingId, string bindingId, string actorId,
            string label)
    {
        ArgumentNullException.ThrowIfNull(argument: session);
        return session.Roster.Replace(oldBindingId: oldBindingId, bindingId: bindingId, actorId: actorId,
                label: label);
    }
}
