using System;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Multiplayer.Abstractions;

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
                CampCopyArgument.Label(name: "hostRelease", value: Known(release: refusal.HostRelease)),
                CampCopyArgument.Label(name: "release", value: own.Release),
            ]),
            SessionReason.Timeout => copy.Format(id: "join.timeout", arguments: CampCopyArgument.Integer(name: "count",
                    value: joinSeconds)),
            SessionReason.Cancelled => copy.Text(id: "menu.join.cancelled"),
            SessionReason.None => "",
            _ => copy.Text(id: TextId(reason: refusal.Reason)),
        };
    }

    /// <summary>Gets the state of a session in the list, or why nobody can join it.</summary>
    internal static string State(SessionRefusal refusal, FoundationCampCopy copy)
    {
        return refusal.Reason switch
        {
            SessionReason.Protocol => copy.Format(id: "lan.state.protocol", arguments: CampCopyArgument.Integer(
                    name: "hostVersion", value: refusal.HostProtocol)),
            SessionReason.Release => copy.Format(id: "lan.state.release", arguments: CampCopyArgument.Label(
                    name: "hostRelease", value: Known(release: refusal.HostRelease))),
            SessionReason.Content => copy.Text(id: "lan.state.content"),
            SessionReason.Full => copy.Text(id: "lan.state.full"),
            SessionReason.Ended => copy.Text(id: "lan.state.ended"),
            _ => copy.Text(id: "lan.state.open"),
        };
    }

    /// <summary>Gets how many play in a session of the list, and that its run goes on already.</summary>
    internal static string Players(SessionAdvertisement row, FoundationCampCopy copy)
    {
        return copy.Format(id: "lan.players", arguments:
        [
            CampCopyArgument.Number(name: "current", value: row.Occupied),
            CampCopyArgument.Number(name: "maximum", value: row.Limit),
        ]) + " · " + copy.Text(id: "lan.progress");
    }

    /// <summary>
    /// Gets who hosts a session of the list and where. A host of an older game can come without a name; then only the
    /// address shows.
    /// </summary>
    internal static string Host(SessionAdvertisement row, FoundationCampCopy copy)
    {
        string place = row.Port == FoundationEndpoint.DefaultPort ? row.Address
                : FormattableString.Invariant(formattable: $"{row.Address}:{row.Port}");
        return row.HostLabel.Length == 0 ? place : copy.Format(id: "lan.host", arguments:
        [
            CampCopyArgument.Label(name: "name", value: row.HostLabel),
            CampCopyArgument.Label(name: "address", value: place),
        ]);
    }

    private static string Known(string release)
    {
        return release.Length > 0 ? release : "?";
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
