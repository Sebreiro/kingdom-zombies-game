using System;
using System.Net;

namespace KingdomZombies.Foundation.Network;

/// <summary>The one socket that finds sessions. A test puts another one in its place.</summary>
internal interface IMulticastSocket : IDisposable
{
    /// <summary>Begins to listen on an adapter.</summary>
    void Join(IPAddress adapter);

    /// <summary>Sends one message through an adapter.</summary>
    void Send(IPAddress adapter, byte[] bytes);

    /// <summary>
    /// Reads one message, or gives null when none waits. A message that is longer than the buffer has its length.
    /// </summary>
    (int Count, string Address)? Receive(byte[] buffer);
}
