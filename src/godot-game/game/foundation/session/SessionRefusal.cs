namespace KingdomZombies.Foundation.Session;

/// <summary>
/// The end of a session as this player learns it. It holds the version of the host only when that is the reason, and
/// never a text: each player reads his own.
/// </summary>
internal sealed record SessionRefusal
{
    internal SessionRefusal(SessionReason reason, int hostProtocol = 0, string hostRelease = "")
    {
        Reason = reason;
        HostProtocol = hostProtocol;
        HostRelease = hostRelease;
    }

    internal static SessionRefusal None { get; } = new(reason: SessionReason.None);
    internal SessionReason Reason { get; }

    /// <summary>Gets the number of the network format of the host, or 0.</summary>
    internal int HostProtocol { get; }

    /// <summary>Gets the release of the host, or an empty text.</summary>
    internal string HostRelease { get; }

    /// <summary>Gets the name of the reason for a record, or an empty text.</summary>
    internal string Name => Reason is SessionReason.None ? "" : Reason.ToString();

    /// <summary>
    /// Gets whether the player goes to the main menu after this end. The session itself is over then. Every other
    /// reason is an answer to an attempt to join, and the player can choose again in the LAN list.
    /// </summary>
    internal bool LeadsHome => Reason is SessionReason.None or SessionReason.HostLost or SessionReason.HostEnded;

    /// <summary>Gets the code word of a reason in a refusal and in the events of a host.</summary>
    internal static string Code(SessionReason reason)
    {
        return reason switch
        {
            SessionReason.Full => "full",
            SessionReason.Ended => "ended",
            SessionReason.Connected => "connected",
            SessionReason.Protocol => "protocol",
            SessionReason.Release => "release",
            SessionReason.Content => "content",
            SessionReason.Closed => "closed",
            SessionReason.Gone => "gone",
            _ => "",
        };
    }

    /// <summary>
    /// Gets the reason that a host sent as a code word, or None for a word that no host sends. A host never says that
    /// the games differ, because its head already shows it.
    /// </summary>
    internal static SessionReason Read(string word)
    {
        return word switch
        {
            "full" => SessionReason.Full,
            "ended" => SessionReason.Ended,
            "connected" => SessionReason.Connected,
            "closed" => SessionReason.Closed,
            "gone" => SessionReason.Gone,
            _ => SessionReason.None,
        };
    }
}
