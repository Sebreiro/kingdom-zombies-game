namespace KingdomZombies.Foundation.Session;

/// <summary>Why a session or an attempt to join one ended.</summary>
internal enum SessionReason
{
    None,
    Full,
    Ended,
    Connected,
    Protocol,
    Release,
    Content,
    Closed,
    Gone,
    Timeout,
    Network,
    HostLost,
    HostEnded,
    Cancelled,
}
