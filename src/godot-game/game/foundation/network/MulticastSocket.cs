using System.Net;
using System.Net.Sockets;

namespace KingdomZombies.Foundation.Network;

/// <summary>Speaks to the multicast group of the game over UDP.</summary>
internal sealed class MulticastSocket : IMulticastSocket
{
    public void Join(IPAddress adapter)
    {
        _socket.SetSocketOption(optionLevel: SocketOptionLevel.IP, optionName: SocketOptionName.AddMembership,
                optionValue: new MulticastOption(group: _group, mcint: adapter));
    }

    public void Send(IPAddress adapter, byte[] bytes)
    {
        _socket.SetSocketOption(optionLevel: SocketOptionLevel.IP, optionName: SocketOptionName.MulticastInterface,
                optionValue: adapter.GetAddressBytes());
        _socket.SendTo(buffer: bytes, remoteEP: new IPEndPoint(address: _group, port: Port));
    }

    public (int Count, string Address)? Receive(byte[] buffer)
    {
        if (!_socket.Poll(microSeconds: 0, mode: SelectMode.SelectRead))
        {
            return null;
        }

        EndPoint sender = new IPEndPoint(address: IPAddress.Any, port: 0);
        try
        {
            int count = _socket.ReceiveFrom(buffer: buffer, remoteEP: ref sender);
            return (count, ((IPEndPoint)sender).Address.ToString());
        }
        catch (SocketException error) when (error.SocketErrorCode is SocketError.MessageSize)
        {
            return (buffer.Length, "");
        }
    }

    public void Dispose()
    {
        _socket.Dispose();
    }

    internal MulticastSocket()
    {
        try
        {
            _socket.ExclusiveAddressUse = false;
            _socket.SetSocketOption(optionLevel: SocketOptionLevel.Socket, optionName: SocketOptionName.ReuseAddress,
                    optionValue: true);
            _socket.Bind(localEP: new IPEndPoint(address: IPAddress.Any, port: Port));
            _socket.SetSocketOption(optionLevel: SocketOptionLevel.IP,
                    optionName: SocketOptionName.MulticastTimeToLive, optionValue: 1);
            _socket.MulticastLoopback = true;
            _socket.Blocking = false;
        }
        catch
        {
            _socket.Dispose();
            throw;
        }
    }

    private const int Port = 47777;
    private static readonly IPAddress _group = IPAddress.Parse(ipString: "239.255.77.77");
    private readonly Socket _socket = new(addressFamily: AddressFamily.InterNetwork, socketType: SocketType.Dgram,
            protocolType: ProtocolType.Udp);
}
