using System;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation;

/// <summary>Maps developer protocol reasons to the approved recoverable English player copy.</summary>
internal static class FoundationCopy
{
    /// <summary>Gets what a player reads when his game and that of the host differ.</summary>
    internal static string Reason(SessionRefusal refusal, FoundationCampCopy copy, PeerVersion? own)
    {
        own ??= PeerVersion.Unknown;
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
            SessionReason.Content => copy.Text(id: "join.refused.content"),
            _ => "",
        };
    }

    internal static string Error(string reason)
    {
        if (reason.StartsWith(value: "Full", comparisonType: StringComparison.Ordinal))
        {
            return "This session is full (4/4). Choose another session or try again later.";
        }
        if (reason.StartsWith(value: "Ended", comparisonType: StringComparison.Ordinal))
        {
            return "The camp has fallen. Only the host can start a new run.";
        }
        if (reason.StartsWith(value: "Duplicate profile", comparisonType: StringComparison.Ordinal))
        {
            return "This profile is already connected. Go Back and choose or create another local profile.";
        }
        if (reason.StartsWith(value: "Incompatible", comparisonType: StringComparison.Ordinal))
        {
            return "This session uses an incompatible game version. "
                    + "Use the same game build as the host, then try again.";
        }
        if (reason.StartsWith(value: "Join timed out", comparisonType: StringComparison.Ordinal))
        {
            return "Joining timed out. Check the host address and try again.";
        }
        if (reason.StartsWith(value: "Connection lost", comparisonType: StringComparison.Ordinal))
        {
            return "Connection to the host was lost. Choose Join LAN to try again, or start a new session.";
        }
        if (reason.StartsWith(value: "The host ended", comparisonType: StringComparison.Ordinal))
        {
            return "The host ended the session.";
        }

        return reason;
    }
}
