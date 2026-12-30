using System;
using System.Collections.Generic;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Multiplayer.Abstractions;

namespace KingdomZombies.Foundation.Session;

/// <summary>The coordinator's end of the wire: connection, peer table, attempt, clock and event log.</summary>
internal sealed class FoundationPeerLink
{
    internal FoundationPeerLink(string label, IConnectionService? connection, Func<long> nowMilliseconds,
            PeerVersion own)
    {
        _label = label;
        _connection = connection;
        _generation = connection?.Generation ?? "solo";
        _nowMilliseconds = nowMilliseconds;
        Own = own;
    }

    internal IConnectionService? Connection => _connection;
    internal string Generation => _generation;
    internal string Label => _label;

    /// <summary>Gets the version of this player. It stands before every message.</summary>
    internal PeerVersion Own { get; }
    internal string Attempt => _attempt;
    internal Dictionary<int, FoundationPeerBinding> Peers => _peers;
    internal IReadOnlyList<string> Events => _events;
    internal long RejectedPackets { get; set; }

    internal long Now()
    {
        long now = _nowMilliseconds();
        if (now < _lastNow)
        {
            throw new InvalidOperationException(message: "MONOTONIC_CLOCK_REQUIRED");
        }

        _lastNow = now;
        return now;
    }

    /// <summary>
    /// Sends a message. It arrives for certain, except for a state and for one that the next of its kind replaces.
    /// </summary>
    internal void Send(int peer, FoundationEnvelope envelope, bool replaceable = false)
    {
        if (_connection?.Connected == true)
        {
            _connection.Send(peer: peer, payload: FoundationProtocol.Encode(envelope: envelope, own: Own),
                    reliable: !replaceable && envelope.Kind is not "state");
        }
    }

    internal void RecordEvent(string value)
    {
        if (_events.Count == 256)
        {
            _events.RemoveAt(index: 0);
        }

        _events.Add(item: value);
    }

    internal FoundationPeerBinding? CurrentReadyPeer(int sender)
    {
        return _peers.TryGetValue(key: sender, value: out FoundationPeerBinding? peer) && peer.Ready
                && Attached(sender: sender, peer: peer) ? peer : null;
    }

    /// <summary>
    /// Gets whether the connection of a guest is still the one it joined with. A new connection can get the number of
    /// an old one.
    /// </summary>
    internal bool Attached(int sender, FoundationPeerBinding peer)
    {
        return peer.ConnectionGeneration.Length > 0 && StringComparer.Ordinal.Equals(x: peer.ConnectionGeneration,
                y: _connection?.PeerGeneration(peer: sender));
    }

    internal static bool Bound(FoundationEnvelope envelope, FoundationPeerBinding peer)
    {
        return StringComparer.Ordinal.Equals(x: envelope.BindingId, y: peer.BindingId)
                && StringComparer.Ordinal.Equals(x: envelope.PlayerId, y: peer.PlayerId)
                && StringComparer.Ordinal.Equals(x: envelope.ActorId, y: peer.ActorId)
                && StringComparer.Ordinal.Equals(x: envelope.AttemptId, y: peer.Baseline.AttemptId);
    }

    private readonly IConnectionService? _connection;
    private readonly string _generation;
    private readonly string _label;
    private readonly string _attempt = Guid.NewGuid().ToString(format: "N");
    private readonly Dictionary<int, FoundationPeerBinding> _peers = [];
    private readonly List<string> _events = [];
    private readonly Func<long> _nowMilliseconds;
    private long _lastNow;
}
