using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// The search for LAN sessions with network adapters that come, go and fail. No test uses an adapter of this computer.
/// </summary>
[Trait("Tier", "1")]
public sealed class DiscoveryAdaptersTests
{
    /// <summary>
    /// The game starts without the home network, and the player switches it on. After Refresh the question goes out
    /// there too. A computer that had no network at all finds one in the same way.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Refresh_NewAdapter_IsAsked(bool before)
    {
        using var net = new Net();
        net.Adapters = before ? [Cable] : [];
        net.Run(from: 0, until: 100);
        FoundationServices.Explain(failure: net.Service.FailureReason, copy: CampClockTests.Copy()).ShouldBe(
                expected: before ? ""
                        : "LAN discovery is unavailable. Refresh to try again, or enter a host address.");
        net.Adapters = [Cable, Wireless];
        net.Service.Refresh();
        net.Run(from: 100, until: 200);
        net.Heard(adapter: Wireless).ShouldBe(expected: ["question"]);
        net.Service.FailureReason.ShouldBeEmpty();
    }

    /// <summary>
    /// The network comes while a run is open. The others find the run a few seconds later, and nobody pressed anything.
    /// The adapters are read every five seconds and not in each frame.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Advertise_NewAdapter_IsUsedAfterAFewSeconds(bool before)
    {
        using var net = new Net();
        net.Adapters = before ? [Cable] : [];
        net.Service.Advertise(advertisement: FoundationLanServicesTests.Advertisement(id: "run"));
        net.Run(from: 0, until: 1000);
        net.Adapters = [Cable, Wireless];
        net.Run(from: 1000, until: 8000);
        net.Heard(adapter: Wireless).Count(predicate: kind => kind is "advert").ShouldBe(expected: 3);
        net.Service.FailureReason.ShouldBeEmpty();
        net.Reads.ShouldBe(expected: 2);
        net.Service.Advertise(advertisement: null);
        net.Run(from: 8000, until: 30_000);
        net.Reads.ShouldBe(expected: 2, customMessage: "without a run nobody looks");
    }

    /// <summary>
    /// The game was open for long before the run began. The run starts with the adapters of its start.
    /// </summary>
    [Fact]
    public void Advertise_NewRun_LooksAtOnce()
    {
        using var net = new Net();
        net.Adapters = [Cable];
        net.Run(from: 0, until: 100);
        net.Adapters = [Cable, Wireless];
        net.Service.Advertise(advertisement: FoundationLanServicesTests.Advertisement(id: "run"));
        net.Run(from: 100, until: 200);
        net.Heard(adapter: Wireless).ShouldContain(expected: "advert", comparer: StringComparer.Ordinal);
    }

    /// <summary>One adapter cannot send. The others still do, and the player reads no error.</summary>
    [Fact]
    public void Send_OneAdapterFails_TheOthersGoOn()
    {
        using var net = new Net();
        net.Adapters = [Cable, Wireless];
        net.Broken = [Cable];
        net.Service.Advertise(advertisement: FoundationLanServicesTests.Advertisement(id: "run"));
        net.Run(from: 0, until: 3000);
        net.Heard(adapter: Wireless).ShouldBe(expected: ["question", "advert", "advert", "advert"]);
        net.Service.FailureReason.ShouldBeEmpty();
    }

    /// <summary>
    /// Nothing can be sent for three seconds. The game tries once in a second and not in each frame, and it goes on by
    /// itself when the network is back.
    /// </summary>
    [Fact]
    public void Send_AllFail_WaitsForTheNextTime()
    {
        using var net = new Net();
        net.Adapters = [Cable];
        net.Run(from: 0, until: 100);
        net.Broken = [Cable];
        int before = net.Tries;
        net.Service.Advertise(advertisement: FoundationLanServicesTests.Advertisement(id: "run"));
        net.Run(from: 100, until: 3000);
        (net.Tries - before).ShouldBe(expected: 3);
        net.Service.FailureReason.ShouldNotBeEmpty();
        net.Broken = [];
        net.Run(from: 3000, until: 4100);
        net.Heard(adapter: Cable).ShouldBe(expected: ["question", "advert"]);
    }

    /// <summary>
    /// Windows needs many milliseconds to name its adapters. The frames go on meanwhile. A Refresh in this time counts,
    /// and the older answer does not.
    /// </summary>
    [Fact]
    public void Adapters_SlowAnswer_HoldsNoFrame()
    {
        using var net = new Net();
        net.Slow = true;
        net.Adapters = [Cable];
        net.Run(from: 0, until: 500);
        (net.Waiting.Count, net.Opened).ShouldBe(expected: (1, 0));
        net.Slow = false;
        net.Service.Refresh();
        net.Waiting[index: 0]();
        net.Adapters = [Wireless];
        net.Run(from: 500, until: 600);
        (net.Heard(adapter: Cable).Length, net.Heard(adapter: Wireless).Length).ShouldBe(expected: (0, 1));
    }

    /// <summary>
    /// Another program holds the port. The game tries again with Refresh, and with a run every few seconds, but not in
    /// each frame.
    /// </summary>
    [Fact]
    public void Open_Fails_IsNotTriedInEachFrame()
    {
        using var net = new Net();
        net.Adapters = [Cable];
        net.Locked = true;
        net.Run(from: 0, until: 4000);
        (net.Opened, net.Service.FailureReason.Length > 0).ShouldBe(expected: (1, true));
        net.Service.Refresh();
        net.Run(from: 4000, until: 4100);
        net.Opened.ShouldBe(expected: 2);
        net.Service.Advertise(advertisement: FoundationLanServicesTests.Advertisement(id: "run"));
        net.Run(from: 4100, until: 8000);
        net.Opened.ShouldBe(expected: 3);
        net.Locked = false;
        net.Run(from: 8000, until: 10_000);
        net.Heard(adapter: Cable).ShouldContain(expected: "advert", comparer: StringComparer.Ordinal);
        net.Service.FailureReason.ShouldBeEmpty();
    }

    /// <summary>
    /// An adapter goes and comes back. Nothing is sent to it meanwhile, and after its return the socket listens there
    /// again.
    /// </summary>
    [Fact]
    public void Adapter_GoesAndComesBack_IsUsedAgain()
    {
        using var net = new Net();
        net.Adapters = [Cable, Wireless];
        net.Service.Advertise(advertisement: FoundationLanServicesTests.Advertisement(id: "run"));
        net.Run(from: 0, until: 4900);
        net.Adapters = [Cable];
        net.Run(from: 4900, until: 9900);
        net.Current.Joined.ShouldBe(expected: [Cable]);
        net.Adapters = [Cable, Wireless];
        net.Run(from: 9900, until: 12_000);
        net.Current.Joined.ShouldBe(expected: [Cable, Wireless]);
        net.Opened.ShouldBe(expected: 2);
        net.Heard(adapter: Cable).Count(predicate: kind => kind is "advert").ShouldBe(expected: 12);
    }

    private static readonly IPAddress _cable = IPAddress.Parse(ipString: "192.0.2.1");
    private static readonly IPAddress _wireless = IPAddress.Parse(ipString: "192.0.2.2");
    private static IPAddress Cable => _cable;
    private static IPAddress Wireless => _wireless;

    /// <summary>A network of its own for one service.</summary>
    private sealed class Net : IDisposable
    {
        public void Dispose()
        {
            Service.Dispose();
        }

        internal Net()
        {
            Service = new LanDiscoveryService(read: Read, open: Open, run: Run);
        }

        internal LanDiscoveryService Service { get; }
        internal ImmutableArray<IPAddress> Adapters { get; set; } = [];
        internal ImmutableArray<IPAddress> Broken { get; set; } = [];
        internal bool Slow { get; set; }
        internal List<Action> Waiting { get; } = [];
        internal bool Locked { get; set; }
        internal int Reads { get; private set; }
        internal int Opened { get; private set; }
        internal int Tries { get; private set; }
        internal Line Current { get; private set; } = new();

        /// <summary>Does the frames of a time, one every 20 ms.</summary>
        internal void Run(long from, long until)
        {
            for (long now = from; now < until; now += 20)
            {
                _ = Service.Update(nowMilliseconds: now);
            }
        }

        internal string[] Heard(IPAddress adapter)
        {
            return [.. _sent.Where(predicate: row => row.adapter.Equals(comparand: adapter)).Select(selector: row =>
                    row.kind)];
        }

        private readonly List<(IPAddress adapter, string kind)> _sent = [];

        private ImmutableArray<IPAddress> Read()
        {
            Reads++;
            return Adapters;
        }

        private void Run(Action job)
        {
            if (Slow)
            {
                Waiting.Add(item: job);
                return;
            }

            job();
        }

        private Line Open()
        {
            Opened++;
            if (Locked)
            {
                throw new SocketException(errorCode: (int)SocketError.AddressAlreadyInUse);
            }

            Current = new Line { Sending = Send };
            return Current;
        }

        private void Send(IPAddress adapter, byte[] bytes)
        {
            Tries++;
            if (Broken.Contains(value: adapter))
            {
                throw new SocketException(errorCode: (int)SocketError.NetworkUnreachable);
            }

            _sent.Add(item: (adapter, bytes.Length == 3 ? "question" : "advert"));
        }
    }

    private sealed class Line : IMulticastSocket
    {
        public void Join(IPAddress adapter)
        {
            Joined.Add(item: adapter);
        }

        public void Send(IPAddress adapter, byte[] bytes)
        {
            Sending(arg1: adapter, arg2: bytes);
        }

        public (int Count, string Address)? Receive(byte[] buffer)
        {
            return null;
        }

        public void Dispose()
        {
            Joined.Clear();
        }

        internal List<IPAddress> Joined { get; } = [];
        internal Action<IPAddress, byte[]> Sending { get; init; } = (_, _) => { };
    }
}
