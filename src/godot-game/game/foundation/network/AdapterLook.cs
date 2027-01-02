using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;

namespace KingdomZombies.Foundation.Network;

/// <summary>
/// Reads the addresses of the network adapters once. Another thread does the work, and the main thread takes the answer
/// when it is there.
/// </summary>
internal sealed class AdapterLook
{
    internal AdapterLook(Func<ImmutableArray<IPAddress>> read)
    {
        _read = read;
    }

    /// <summary>Gets whether the answer is there.</summary>
    internal bool Done => Volatile.Read(location: ref _done);

    /// <summary>Gets the addresses, in the order of the computer. The caller waits until it is done.</summary>
    internal ImmutableArray<IPAddress> Adapters => _error is null ? _adapters
            : throw new InvalidOperationException(message: "DISCOVERY_ADAPTERS", innerException: _error);

    /// <summary>Gets the addresses of all adapters of this computer that work.</summary>
    internal static ImmutableArray<IPAddress> OfThisComputer()
    {
        return [.. NetworkInterface.GetAllNetworkInterfaces().Where(predicate: item =>
                item.OperationalStatus == OperationalStatus.Up).SelectMany(selector: item =>
                        item.GetIPProperties().UnicastAddresses).Select(selector: item => item.Address)
                .Where(predicate: address => address.AddressFamily == AddressFamily.InterNetwork).Distinct()];
    }

    /// <summary>Does the work.</summary>
    internal void Read()
    {
        try
        {
            _adapters = _read();
        }
        catch (Exception error) when (error is NetworkInformationException or InvalidOperationException or IOException)
        {
            _error = error;
        }

        Volatile.Write(location: ref _done, value: true);
    }

    private readonly Func<ImmutableArray<IPAddress>> _read;
    private ImmutableArray<IPAddress> _adapters = [];
    private Exception? _error;
    private bool _done;
}
