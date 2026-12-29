using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Multiplayer.Abstractions;

namespace KingdomZombies.Foundation.Menu;

/// <summary>Keeps selection attached to exact sessions across reorder, expiry and provider replacement.</summary>
internal sealed class FoundationBrowser
{
    internal IReadOnlyList<SessionAdvertisement> Rows { get; private set; } = [];
    internal string SelectedId { get; private set; } = "";
    internal SessionAdvertisement? Selected => Rows.FirstOrDefault(predicate: row =>
            StringComparer.Ordinal.Equals(x: row.SessionId, y: SelectedId));
    internal string Feedback { get; private set; } = "Searching for LAN sessions…";

    internal void Replace(IDiscoveryService service)
    {
        _generation = service.Generation;
        SelectedId = "";
        Rows = [];
        _vanished = false;
    }

    internal bool Publish(string generation, IReadOnlyList<SessionAdvertisement> rows, string error)
    {
        if (!StringComparer.Ordinal.Equals(x: generation, y: _generation))
        {
            return false;
        }

        Rows = rows.DistinctBy(keySelector: row => row.SessionId, comparer: StringComparer.Ordinal)
                .OrderBy(keySelector: row => row.SessionName, comparer: StringComparer.Ordinal)
                .ThenBy(keySelector: row => row.SessionId, comparer: StringComparer.Ordinal).ToArray();
        bool vanished = SelectedId.Length > 0 && Selected is null;
        if (vanished)
        {
            SelectedId = "";
            _vanished = true;
        }

        Feedback = _vanished ? "This session is no longer available. Refresh or enter a host address."
                : error.Length > 0 ? error : Rows.Count == 0
                        ? "No LAN sessions found\nRefresh to search again, or enter a host address."
                        : Rows.Count == 1 ? "1 session" : Rows.Count + " sessions";
        return true;
    }

    internal void Select(string sessionId)
    {
        _vanished = false;
        SelectedId = Rows.Any(predicate: row => StringComparer.Ordinal.Equals(x: row.SessionId, y: sessionId))
                ? sessionId : "";
    }

    internal void Refresh()
    {
        _vanished = false;
    }

    /// <summary>
    /// Gets why the player with the version <paramref name="own"/> cannot join <paramref name="row"/>, or no reason.
    /// The first part of the game that differs comes first. The host names a full and a lost run by itself; the count
    /// is only the second look, because a lost run with four players will never have a place again.
    /// </summary>
    internal static SessionRefusal Refusal(SessionAdvertisement row, PeerVersion? own)
    {
        SessionReason part = Differs(row: row, own: own);
        if (part is not SessionReason.None)
        {
            return new SessionRefusal(reason: part, hostProtocol: row.Protocol, hostRelease: row.Release);
        }

        return row.Availability switch
        {
            "Unavailable" => new SessionRefusal(reason: SessionReason.Ended),
            "Full" => new SessionRefusal(reason: SessionReason.Full),
            _ => row.Occupied >= row.Limit ? new SessionRefusal(reason: SessionReason.Full) : SessionRefusal.None,
        };
    }

    private string _generation = "";
    private bool _vanished;

    private static SessionReason Differs(SessionAdvertisement row, PeerVersion? own)
    {
        return own is null ? SessionReason.None : new PeerVersion
        {
            Protocol = row.Protocol,
            Release = row.Release,
            Content = row.Content,
        }.Differs(own: own);
    }
}
