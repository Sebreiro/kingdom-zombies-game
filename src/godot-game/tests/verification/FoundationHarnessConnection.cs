using System;
using System.Collections.Generic;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Multiplayer.Abstractions;

namespace KingdomZombies.Verification.Tests;

/// <summary>Queues authenticated provider packets and retains actual production wire replies.</summary>
internal sealed class FoundationHarnessConnection : IConnectionService
{
    public string Generation { get; } = Guid.NewGuid().ToString(format: "N");
    public bool Connected => _open && !Waiting;
    public string PeerGeneration(int peer)
    {
        return PeerGenerations.GetValueOrDefault(key: peer, defaultValue: Generation);
    }
    public int RoundTrip(int peer) { return RoundTrips.GetValueOrDefault(key: peer); }
    public void Host(int port) { _open = true; }
    public void Join(string address, int port) { _open = true; }

    /// <summary>Keeps every message, and reads those of the own network format.</summary>
    public void Send(int peer, ReadOnlyMemory<byte> payload, bool reliable = true)
    {
        Break(at: ProtocolHead.Read(bytes: payload.Span).Kind);
        WireSent.Add(item: (peer, payload.ToArray(), reliable));
        if (ProtocolHead.Read(bytes: payload.Span).Version.Protocol == FoundationProtocol.Version)
        {
            Sent.Add(item: (peer, FoundationProtocol.Decode(bytes: payload), reliable));
        }
    }

    public IReadOnlyList<ConnectionPacket> Poll(int maximumPackets)
    {
        Break(at: "poll");
        var result = new List<ConnectionPacket>();
        while (result.Count < maximumPackets && _incoming.TryDequeue(result: out ConnectionPacket? packet))
        {
            result.Add(item: packet);
        }

        return result;
    }

    public void Close() { _open = false; CloseCount++; }
    internal int CloseCount { get; private set; }

    /// <summary>
    /// Gets or sets whether the other side has not answered the connection yet, as a host that starts late.
    /// </summary>
    internal bool Waiting { get; set; }

    /// <summary>
    /// Gets or sets what fails each time, as a broken network does: "poll", or the sending of a message of this kind.
    /// </summary>
    internal string? Broken { get; set; }
    internal Dictionary<int, string> PeerGenerations { get; } = [];

    /// <summary>Gets how long the way to each peer and back takes. Without an entry it is not known.</summary>
    internal Dictionary<int, int> RoundTrips { get; } = [];
    internal List<(int Peer, FoundationEnvelope Envelope, bool Reliable)> Sent { get; } = [];
    internal List<(int Peer, byte[] Payload, bool Reliable)> WireSent { get; } = [];
    internal void Enqueue(int sender, FoundationEnvelope envelope, string? generation = null)
    {
        Raw(sender: sender, payload: FoundationProtocol.Encode(envelope: envelope), generation: generation);
    }

    internal void Raw(int sender, ReadOnlyMemory<byte> payload, string? generation = null)
    {
        _incoming.Enqueue(item: new ConnectionPacket(sender: sender, generation: generation ?? Generation,
                payload: payload, peerGeneration: PeerGeneration(peer: sender)));
    }

    private readonly Queue<ConnectionPacket> _incoming = new();
    private bool _open;

    private void Break(string at)
    {
        if (StringComparer.Ordinal.Equals(x: Broken, y: at))
        {
            throw new InvalidOperationException(message: "ENET_ERROR:Failed");
        }
    }
}
