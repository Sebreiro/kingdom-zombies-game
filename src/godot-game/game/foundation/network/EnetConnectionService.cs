using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Godot;
using KingdomZombies.Multiplayer.Abstractions;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Network;

/// <summary>Owns one manually polled ENet peer with independent control and replaceable-state delivery.</summary>
internal sealed class EnetConnectionService : IConnectionService, IDisposable
{
    public EnetConnectionService(MainThreadGateway gateway)
    {
        _gateway = gateway;
    }

    public string Generation { get; } = Guid.NewGuid().ToString(format: "N");
    public bool Connected { get; private set; }

    public string PeerGeneration(int peer)
    {
        return _connectedPeers.GetValueOrDefault(key: peer, defaultValue: "");
    }

    public int RoundTrip(int peer)
    {
        _gateway.RequireThread();
        if (_peer is null || _closed || _transportLost || !_connectedPeers.ContainsKey(key: peer))
        {
            return 0;
        }

        using ENetPacketPeer link = _peer.GetPeer(id: peer);
        return (int)link.GetStatistic(statistic: ENetPacketPeer.PeerStatistic.RoundTripTime);
    }

    public void Host(int port)
    {
        _gateway.RequireThread();
        RequireUnused(port: port);
        _peer = new ENetMultiplayerPeer();
        _peer.PeerConnected += ConnectedPeer;
        _peer.PeerDisconnected += DisconnectedPeer;
        Check(error: _peer.CreateServer(port: port, maxClients: 16, maxChannels: 1));
        _peer.TransferMode = MultiplayerPeer.TransferModeEnum.Reliable;
        Connected = true;
    }

    public void Join(string address, int port)
    {
        _gateway.RequireThread();
        RequireUnused(port: port);
        ArgumentException.ThrowIfNullOrWhiteSpace(argument: address);
        if (!FoundationEndpoint.TryParse(value: address + ":" + port.ToString(provider: CultureInfo.InvariantCulture),
                address: out string parsed, port: out int parsedPort) || parsedPort != port)
        {
            throw new ArgumentException(message: "A numeric IPv4 host address is required.",
                    paramName: nameof(address));
        }

        _peer = new ENetMultiplayerPeer();
        _peer.PeerConnected += ConnectedPeer;
        _peer.PeerDisconnected += DisconnectedPeer;
        Check(error: _peer.CreateClient(address: parsed, port: port, channelCount: 1));
        _peer.TransferMode = MultiplayerPeer.TransferModeEnum.Reliable;
    }

    public IReadOnlyList<ConnectionPacket> Poll(int maximumPackets)
    {
        _gateway.RequireThread();
        ArgumentOutOfRangeException.ThrowIfLessThan(value: maximumPackets, other: 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value: maximumPackets, other: 64);
        var packets = new List<ConnectionPacket>();
        if (_peer is null || _closed || _transportLost)
        {
            return packets;
        }

        _peer.Poll();
        Connected = _peer.GetConnectionStatus() == MultiplayerPeer.ConnectionStatus.Connected;
        _transportLost = _peer.GetConnectionStatus() == MultiplayerPeer.ConnectionStatus.Disconnected;
        for (int index = 0; index < maximumPackets && _peer.GetAvailablePacketCount() > 0; index++)
        {
            int sender = _peer.GetPacketPeer();
            byte[] bytes = _peer.GetPacket();
            Check(error: _peer.GetPacketError());
            if (bytes.Length <= FoundationWireFrame.MaximumEncodedBytes
                    && PeerGeneration(peer: sender) is string generation
                    && generation.Length > 0)
            {
                try
                {
                    packets.Add(item: new ConnectionPacket(sender: sender, generation: Generation,
                            payload: FoundationWireFrame.Decode(frame: bytes), peerGeneration: generation));
                }
                catch (InvalidDataException) { continue; }
            }
        }

        return packets;
    }

    public void Send(int peer, ReadOnlyMemory<byte> payload, bool reliable = true)
    {
        _gateway.RequireThread();
        if (_closed || _peer is null || !Connected)
        {
            throw new InvalidOperationException(message: "TRANSPORT_NOT_CONNECTED");
        }

        if (payload.Length is < 2 or > FoundationProtocol.MaximumBytes || peer < 0)
        {
            throw new InvalidDataException(message: "TRANSPORT_PACKET");
        }

        if (peer > 1 && !_connectedPeers.ContainsKey(key: peer))
        {
            return;
        }

        _peer.TransferMode = reliable ? MultiplayerPeer.TransferModeEnum.Reliable
                : MultiplayerPeer.TransferModeEnum.UnreliableOrdered;
        _peer.SetTargetPeer(id: peer);
        Check(error: _peer.PutPacket(buffer: FoundationWireFrame.Encode(payload: payload)));
        using ENetConnection host = _peer.GetHost();
        host.Flush();
    }

    public void Close()
    {
        _gateway.RequireThread();
        if (_closed)
        {
            return;
        }

        _closed = true;
        Connected = false;
        if (_peer is not null)
        {
            _peer.PeerConnected -= ConnectedPeer;
            _peer.PeerDisconnected -= DisconnectedPeer;
        }

        _connectedPeers.Clear();
        _peer?.Close();
        _peer?.Dispose();
        _peer = null;
    }

    public void Dispose()
    {
        Close();
    }

    /// <summary>
    /// The throttle of ENet. For each receipt that takes longer than in a calm time, ENet lowers it by the last number.
    /// At zero it throws away 31 of 32 states and holds reliable messages back. Some slow frames on one side are
    /// enough, and only the next interval ends it, so a guest got no state for up to five seconds. This last number
    /// keeps the throttle open. The publisher itself sends less when the way is slow (U-78).
    /// </summary>
    private const int ThrottleInterval = 5000;
    private const int ThrottleGain = 2;
    private const int ThrottleLoss = 0;
    private readonly MainThreadGateway _gateway;
    private readonly Dictionary<long, string> _connectedPeers = [];
    private ENetMultiplayerPeer? _peer;
    private bool _closed;
    private bool _transportLost;

    private void ConnectedPeer(long peer)
    {
        if (_closed || _peer is null)
        {
            return;
        }

        _connectedPeers[key: peer] = Guid.NewGuid().ToString(format: "N");
        using ENetPacketPeer link = _peer.GetPeer(id: (int)peer);
        link.ThrottleConfigure(interval: ThrottleInterval, acceleration: ThrottleGain, deceleration: ThrottleLoss);
    }

    private void DisconnectedPeer(long peer)
    {
        _connectedPeers.Remove(key: peer);
    }

    private void RequireUnused(int port)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value: port, other: 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value: port, other: 65535);
        if (_closed || _peer is not null)
        {
            throw new InvalidOperationException(message: "TRANSPORT_ALREADY_USED");
        }
    }

    private void Check(Error error)
    {
        _gateway.RequireThread();
        if (error != Error.Ok)
        {
            throw new InvalidOperationException(message: "ENET_ERROR:" + error);
        }
    }
}
