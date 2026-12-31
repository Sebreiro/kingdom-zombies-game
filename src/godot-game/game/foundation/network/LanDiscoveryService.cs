using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using KingdomZombies.Multiplayer.Abstractions;

namespace KingdomZombies.Foundation.Network;

/// <summary>Owns bounded reusable multicast sockets with sender-derived session endpoints.</summary>
internal sealed class LanDiscoveryService : IDiscoveryService
{
    public string Generation { get; } = Guid.NewGuid().ToString(format: "N");
    public string FailureReason { get; private set; } = "";

    /// <summary>
    /// Announces a session, or none. A new session looks for new adapters at once and then every few seconds, so a
    /// network that comes later finds it too.
    /// </summary>
    public void Advertise(SessionAdvertisement? advertisement)
    {
        if (!StringComparer.Ordinal.Equals(x: _advertisement?.SessionId, y: advertisement?.SessionId))
        {
            _nextAdvertisement = 0;
            if (advertisement is not null)
            {
                _line.Look();
            }
        }

        _advertisement = advertisement;
    }

    /// <summary>Asks for sessions again, through the network adapters that this computer has now.</summary>
    public void Refresh()
    {
        if (_disposed)
        {
            return;
        }

        _query = true;
        _line.Renew();
        FailureReason = "";
    }

    public IReadOnlyList<SessionAdvertisement> Update(long nowMilliseconds)
    {
        if (_disposed)
        {
            return [];
        }

        try
        {
            if (_line.Step(now: nowMilliseconds, repeat: _advertisement is not null))
            {
                FailureReason = "";
            }

            Speak(now: nowMilliseconds);
            Drain(now: nowMilliseconds);
        }
        catch (Exception error) when (error is SocketException or NetworkInformationException
                or InvalidOperationException or ArgumentException)
        {
            FailureReason = "lan.unavailable";
        }

        foreach (string expired in _sessions.Where(predicate: pair => nowMilliseconds - pair.Value.Seen >= 3500)
                .Select(selector: pair => pair.Key).ToArray())
        {
            _sessions.Remove(key: expired);
        }

        return _sessions.Values.Select(selector: value => value.Advertisement).ToArray();
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _line.Dispose();
            _sessions.Clear();
        }
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="LanDiscoveryService"/> class. Without arguments it uses the network
    /// of this computer.
    /// </summary>
    /// <param name="read">Reads the addresses of the network adapters.</param>
    /// <param name="open">Opens the socket.</param>
    /// <param name="run">Runs that reading beside the main thread.</param>
    internal LanDiscoveryService(Func<ImmutableArray<IPAddress>>? read = null,
            Func<IMulticastSocket>? open = null, Action<Action>? run = null)
    {
        _line = new DiscoveryLine(read: read, open: open, run: run);
    }

    /// <summary>How long a silent session keeps its address, in milliseconds. Adverts come every second.</summary>
    private const long KeptAddress = 2000;

    /// <summary>Asks for sessions. It has no version, so that hosts of every version answer.</summary>
    private static readonly byte[] _question = [.. "KZ?"u8];
    private readonly Dictionary<string, (SessionAdvertisement Advertisement, long Seen)> _sessions
            = new(comparer: StringComparer.Ordinal);
    private readonly DiscoveryLine _line;
    private readonly byte[] _receive = new byte[DiscoveryLine.MostBytes + 1];
    private SessionAdvertisement? _advertisement;
    private long _nextAdvertisement;
    private bool _query = true;
    private bool _disposed;

    /// <summary>
    /// Sends the question and the advert when it is time. The next time is set before the send, so a send that fails
    /// waits like one that works.
    /// </summary>
    private void Speak(long now)
    {
        if (!_line.Works)
        {
            return;
        }

        if (_query)
        {
            _query = false;
            _line.Send(bytes: _question);
        }

        if (_advertisement is not null && now >= _nextAdvertisement)
        {
            _nextAdvertisement = checked(now + 1000);
            _line.Send(bytes: DiscoveryCodec.Encode(advertisement: _advertisement));
        }
    }

    /// <summary>
    /// Tells whether this is a known session over a second address, as from a host with two adapters. The list keeps
    /// the address that it has while this one is heard, or its rows would be made again with each advert.
    /// </summary>
    private bool OtherWay(SessionAdvertisement advertisement, long now)
    {
        return _sessions.TryGetValue(key: advertisement.SessionId,
                value: out (SessionAdvertisement Advertisement, long Seen) known)
                && now - known.Seen <= KeptAddress
                && !StringComparer.Ordinal.Equals(x: known.Advertisement.Address, y: advertisement.Address);
    }

    private void Drain(long now)
    {
        for (int index = 0; index < 32 && _line.Receive(buffer: _receive) is { } message; index++)
        {
            if (_receive.AsSpan(start: 0, length: message.Count).SequenceEqual(other: _question))
            {
                _nextAdvertisement = 0;
            }
            else if (message.Count <= DiscoveryLine.MostBytes
                    && DiscoveryCodec.Decode(bytes: _receive.AsMemory(start: 0, length: message.Count),
                            address: message.Address) is SessionAdvertisement advertisement
                    && (_sessions.Count < 256 || _sessions.ContainsKey(key: advertisement.SessionId))
                    && !OtherWay(advertisement: advertisement, now: now))
            {
                _sessions[key: advertisement.SessionId] = (advertisement, now);
            }
        }
    }
}
