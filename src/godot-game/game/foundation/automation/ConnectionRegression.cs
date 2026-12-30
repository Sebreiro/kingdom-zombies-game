using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Multiplayer.Abstractions;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Automation;

/// <summary>
/// Joins two real connections of the engine in one process and makes one of them slow. The states of the host must go
/// on. This is the proof for U-78, because only the engine has the network library.
/// </summary>
internal static class ConnectionRegression
{
    /// <summary>
    /// Both sides answer fast at first, so the network library learns a short round trip. Then the guest reads only
    /// from time to time, as a game with slow frames does, and each receipt comes late. With the usual throttle the
    /// guest would now get one of 32 states. The slow part ends before the library measures anew.
    /// </summary>
    internal static void SlowGuest(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        using var host = new EnetConnectionService(gateway: gateway);
        using var guest = new EnetConnectionService(gateway: gateway);
        int port = FreePort();
        host.Host(port: port);
        guest.Join(address: "127.0.0.1", port: port);
        int peer = Meet(host: host, guest: guest);
        int pause = Math.Clamp(value: SlowFactor * host.RoundTrip(peer: peer), min: 100, max: LongestPauseMilliseconds);
        int last = 0;
        int missing = 0;
        ulong read = Time.GetTicksMsec();
        SendViews(host: host, peer: peer);
        for (int number = 1; number <= States; number++)
        {
            host.Send(peer: peer, payload: Numbered(number: number), reliable: false);
            OS.DelayMsec(msec: StepMilliseconds);
            _ = host.Poll(maximumPackets: MostPackets);
            if (number < States && Time.GetTicksMsec() - read < (ulong)pause)
            {
                continue;
            }

            read = Time.GetTicksMsec();
            foreach (int got in guest.Poll(maximumPackets: MostPackets).Select(selector: Number).Where(
                    predicate: got => got > 0))
            {
                missing = Math.Max(val1: missing, val2: got - last - 1);
                last = got;
            }

            SendViews(host: host, peer: peer);
        }

        missing = Math.Max(val1: missing, val2: States - last);
        if (missing > MostMissing)
        {
            throw new InvalidDataException(message: FormattableString.Invariant(
                    formattable: $"CONNECTION_STATES_HELD_BACK {missing} in a row, pause {pause} ms"));
        }
    }

    private const int States = 150;
    private const int Views = 3;
    private const int StepMilliseconds = 20;
    private const int MostPackets = 64;

    /// <summary>A receipt that takes this many times the calm round trip is late for the network library.</summary>
    private const int SlowFactor = 4;
    private const int LongestPauseMilliseconds = 400;

    /// <summary>A few states may get lost in a full buffer. The throttle would hold back 31 in a row.</summary>
    private const int MostMissing = 15;
    private const int MeetSteps = 1000;

    /// <summary>Lets both sides find each other and gives the number that the guest has at the host.</summary>
    private static int Meet(EnetConnectionService host, EnetConnectionService guest)
    {
        bool sent = false;
        for (int step = 0; step < MeetSteps; step++)
        {
            foreach (ConnectionPacket packet in host.Poll(maximumPackets: MostPackets))
            {
                return packet.Sender;
            }

            OS.DelayMsec(msec: StepMilliseconds / 2);
            _ = guest.Poll(maximumPackets: MostPackets);
            if (guest.Connected && !sent)
            {
                guest.Send(peer: 1, payload: Numbered(number: 0));
                sent = true;
            }

            OS.DelayMsec(msec: StepMilliseconds / 2);
        }

        throw new InvalidDataException(message: "CONNECTION_NOT_MET");
    }

    /// <summary>
    /// Sends reliable messages, as the host does ten times a second. They go right after the guest has read, so the
    /// receipt of each one is late.
    /// </summary>
    private static void SendViews(EnetConnectionService host, int peer)
    {
        for (int view = 0; view < Views; view++)
        {
            host.Send(peer: peer, payload: Numbered(number: 0));
        }
    }

    private static int FreePort()
    {
        using var socket = new PacketPeerUdp();
        if (socket.Bind(port: 0, bindAddress: "127.0.0.1") != Error.Ok)
        {
            throw new InvalidDataException(message: "CONNECTION_PORT");
        }

        int port = socket.GetLocalPort();
        socket.Close();
        return port;
    }

    private static byte[] Numbered(int number)
    {
        byte[] bytes = new byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(destination: bytes, value: number);
        return bytes;
    }

    private static int Number(ConnectionPacket packet)
    {
        return BinaryPrimitives.ReadInt32LittleEndian(source: packet.Payload.Span);
    }
}
