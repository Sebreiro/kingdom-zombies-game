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
}
