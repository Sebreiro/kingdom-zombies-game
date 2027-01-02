using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace KingdomZombies.Foundation.Network;

/// <summary>
/// Holds the socket of the discovery and the network adapters that it uses. The adapters can change while the game
/// runs, so they are read again. Reading them can take many milliseconds, so it never happens in a frame.
/// </summary>
internal sealed class DiscoveryLine : IDisposable
{
    public void Dispose()
    {
        Close();
    }

    /// <summary>The longest message of the discovery.</summary>
    internal const int MostBytes = 4096;

    /// <summary>How long an announced session waits until it looks for new adapters again.</summary>
    internal const int LookMilliseconds = 5000;

    internal DiscoveryLine(Func<ImmutableArray<IPAddress>>? read = null, Func<IMulticastSocket>? open = null,
            Action<Action>? run = null)
    {
        _read = read ?? AdapterLook.OfThisComputer;
        _run = run ?? (job => _ = Task.Run(action: job));
        _open = open ?? (() => new MulticastSocket());
    }

    /// <summary>Gets whether at least one adapter is in use.</summary>
    internal bool Works => _joined.Count > 0;

    /// <summary>Asks for a look at the adapters in the next frame.</summary>
    internal void Look()
    {
        _asked = true;
    }

    /// <summary>Gives everything up and begins again with the adapters of this moment.</summary>
    internal void Renew()
    {
        Close();
        _reading = null;
        _asked = true;
    }

    /// <summary>
    /// Goes on with the adapters: begins to read them when it is time, and takes what was read. True means that the
    /// socket works with the adapters of this moment. A failure comes out once and not in each frame.
    /// </summary>
    internal bool Step(long now, bool repeat)
    {
        if (_reading is null && (_asked || (repeat && now >= _nextLook)))
        {
            _asked = false;
            _nextLook = checked(now + LookMilliseconds);
            _reading = new AdapterLook(read: _read);
            _run(obj: _reading.Read);
        }

        if (_reading is not { Done: true } done)
        {
            return false;
        }

        _reading = null;
        Take(adapters: done.Adapters);
        return true;
    }

    /// <summary>
    /// Sends a message through every adapter. One that fails, because its cable is out for example, stops no other.
    /// Only when all fail does the caller learn it.
    /// </summary>
    internal void Send(byte[] bytes)
    {
        if (_socket is null || bytes.Length > MostBytes)
        {
            return;
        }

        int sent = 0;
        SocketException? last = null;
        foreach (IPAddress adapter in _joined)
        {
            try
            {
                _socket.Send(adapter: adapter, bytes: bytes);
                sent++;
            }
            catch (SocketException error)
            {
                last = error;
            }
        }

        if (sent == 0 && last is not null)
        {
            throw new InvalidOperationException(message: "DISCOVERY_NOT_SENT", innerException: last);
        }
    }

    internal (int Count, string Address)? Receive(byte[] buffer)
    {
        return _socket?.Receive(buffer: buffer);
    }

    private readonly Func<ImmutableArray<IPAddress>> _read;
    private readonly Action<Action> _run;
    private readonly Func<IMulticastSocket> _open;
    private readonly List<IPAddress> _joined = [];
    private IMulticastSocket? _socket;
    private AdapterLook? _reading;
    private long _nextLook;
    private bool _asked = true;

    /// <summary>
    /// Uses the adapters that were read. When one of the old ones is gone, all begin again with a new socket, because
    /// an adapter that comes back does not listen any longer. One that could not join is tried again at each look.
    /// </summary>
    private void Take(ImmutableArray<IPAddress> adapters)
    {
        if (_joined.Except(second: adapters).Any())
        {
            Close();
        }

        _socket ??= _open();
        foreach (IPAddress adapter in adapters.Except(second: _joined).ToArray())
        {
            try
            {
                _socket.Join(adapter: adapter);
                _joined.Add(item: adapter);
            }
            catch (SocketException)
            {
            }
        }

        if (_joined.Count == 0)
        {
            throw new InvalidOperationException(message: "DISCOVERY_NO_INTERFACE");
        }
    }

    private void Close()
    {
        _socket?.Dispose();
        _socket = null;
        _joined.Clear();
    }
}
