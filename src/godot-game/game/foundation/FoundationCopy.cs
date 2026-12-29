using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation;

/// <summary>Turns the reason of an end into the words that a player reads. No other place knows them.</summary>
internal static class FoundationCopy
{
    /// <summary>
    /// Gets the text of <paramref name="refusal"/>. It names the versions of both games, and the seconds that this
    /// computer waits for a host.
    /// </summary>
    internal static string Reason(SessionRefusal refusal, FoundationCampCopy copy, PeerVersion own, int joinSeconds)
    {
        return refusal.Reason switch
        {
            SessionReason.Protocol => copy.Format(id: "join.refused.protocol", arguments:
            [
                CampCopyArgument.Integer(name: "hostVersion", value: refusal.HostProtocol),
                CampCopyArgument.Integer(name: "version", value: own.Protocol),
            ]),
            SessionReason.Release => copy.Format(id: "join.refused.release", arguments:
            [
                CampCopyArgument.Label(name: "hostRelease", value: refusal.HostRelease),
                CampCopyArgument.Label(name: "release", value: own.Release),
            ]),
            SessionReason.Timeout => copy.Format(id: "join.timeout", arguments: CampCopyArgument.Integer(name: "count",
                    value: joinSeconds)),
            SessionReason.Cancelled => "Join cancelled. Choose a session or enter a host address.",
            SessionReason.None => "",
            _ => copy.Text(id: TextId(reason: refusal.Reason)),
        };
    }

    /// <summary>Gets the key of a text without a value in it.</summary>
    private static string TextId(SessionReason reason)
    {
        return reason switch
        {
            SessionReason.Full => "join.refused.full",
            SessionReason.Ended => "join.refused.ended",
            SessionReason.Connected => "join.refused.connected",
            SessionReason.Content => "join.refused.content",
            SessionReason.Closed => "join.closed",
            SessionReason.Gone => "join.gone",
            SessionReason.HostLost => "join.host-lost",
            SessionReason.HostEnded => "join.host-ended",
            _ => "join.network",
        };
    }
}
