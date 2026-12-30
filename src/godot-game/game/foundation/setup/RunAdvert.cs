using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Multiplayer.Abstractions;

namespace KingdomZombies.Foundation.Setup;

/// <summary>Says what other players in the network read about a hosted run.</summary>
internal static class RunAdvert
{
    /// <summary>
    /// Chooses the addresses that a host tells the others, at most two: those of a home network, else the first other
    /// one. The address of this computer for itself and the one of a network without a router help nobody.
    /// </summary>
    internal static ImmutableArray<string> Addresses(IReadOnlyList<string> all)
    {
        var home = new List<string>();
        var others = new List<string>();
        foreach (string text in all)
        {
            if (!IPAddress.TryParse(ipString: text, address: out IPAddress? address)
                    || address.AddressFamily is not AddressFamily.InterNetwork
                    || address.GetAddressBytes() is [127, ..] or [169, 254, ..])
            {
                continue;
            }

            (address.GetAddressBytes() is [192, 168, ..] or [10, ..] or [172, >= 16 and <= 31, ..] ? home : others)
                    .Add(item: address.ToString());
        }

        return home.Count > 0 ? [.. home.Take(count: 2)] : [.. others.Take(count: 1)];
    }

    /// <summary>
    /// Gets what a guest types to join this host, or null when this computer has no network. The port stands behind
    /// each address only when it is not the usual one.
    /// </summary>
    internal static string? Reachable(IReadOnlyList<string> all, int port)
    {
        string suffix = port == FoundationEndpoint.DefaultPort ? "" : FormattableString.Invariant(
                formattable: $":{port}");
        string text = string.Join(separator: ", ", values: Addresses(all: all).Select(selector: address =>
                address + suffix));
        return text.Length > 0 ? text : null;
    }

    /// <summary>
    /// Gets the row of a hosted run in the session list. The address is left to the discovery. The limit is the one of
    /// the run, and not of this computer. The name is the one that a guest reads after joining. It is short enough that
    /// the message always fits, whatever a changed save or profile holds.
    /// </summary>
    internal static SessionAdvertisement Of(FoundationSnapshot snapshot, string sessionName, PlayerProfile profile,
            (string availability, int limit) places, int port, PeerVersion own)
    {
        return new SessionAdvertisement(sessionId: snapshot.SessionId,
                sessionName: JoinedState.NameOf(run: sessionName, host: profile.DisplayName),
                hostLabel: FoundationDisplay.Label(value: FoundationDisplay.Line(value: profile.DisplayName)),
                address: "", port: port,
                occupied: snapshot.Participants.Length, availability: places.availability,
                protocol: own.Protocol, content: own.Content, release: own.Release, limit: places.limit);
    }
}
