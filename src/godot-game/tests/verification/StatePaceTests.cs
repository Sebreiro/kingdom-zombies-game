using System;
using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the host sends less to a guest whose way is slow, so that no queue grows, and that a guest gets the
/// newest state all the same (U-78).
/// </summary>
[Trait("Tier", "1")]
public sealed class StatePaceTests
{
    /// <summary>
    /// A quarter of the round trip lies between two states at least. Up to 64 ms a guest gets every publication. The
    /// pause has a limit, and a way that nobody has measured yet is a fast one.
    /// </summary>
    [Theory]
    [InlineData(0, 100)]
    [InlineData(30, 100)]
    [InlineData(64, 100)]
    [InlineData(68, 50)]
    [InlineData(128, 50)]
    [InlineData(400, 14)]
    [InlineData(60_000, 6)]
    public void SingleState_WaitsAQuarterOfTheRoundTrip(int roundTrip, int expected)
    {
        var room = new SurvivorsPublicationTests.Room();
        _ = room.Join(sender: 2);
        _ = room.Join(sender: 3);
        Step(room: room);
        room.HostPort.RoundTrips[key: 2] = roundTrip;
        room.HostPort.Sent.Clear();
        for (int step = 0; step < 100; step++)
        {
            Step(room: room);
            Worlds(room: room, peer: 3).Length.ShouldBe(expected: step + 1);
        }

        Worlds(room: room, peer: 2).Length.ShouldBe(expected: expected);
        room.HostPort.Sent.Clear();
        room.Receive(sender: 2, elapsed: 250);
        Worlds(room: room, peer: 2).ShouldBe(expected: [Newest(room: room)]);
    }

    /// <summary>
    /// A guest that came in goes on playing, and only its signs of life are late, because one of them got lost. It
    /// gets every state all the same. A slower pace would hold back the world of a guest that is there.
    /// </summary>
    [Fact]
    public void PlayingGuest_SignOfLifeIsLate_GetsEveryState()
    {
        var room = new SurvivorsPublicationTests.Room();
        _ = room.Join(sender: 2);
        _ = room.Join(sender: 3);
        long joined = room.Time;
        while (room.Time < joined + 1500)
        {
            Step(room: room);
        }

        room.HostPort.Sent.Clear();
        for (int step = 0; step < 100; step++)
        {
            Step(room: room, standing: true);
        }

        (room.Time - room.Host.Link.Peers[2].LastResponse).ShouldBeGreaterThan(expected: 1500);
        Worlds(room: room, peer: 2).Length.ShouldBe(expected: 100);
    }

    /// <summary>
    /// A guest confirms its first state with a reliable message, because it cannot play before. It confirms each large
    /// world with one that is not, so a lost one holds back none of its signs of life.
    /// </summary>
    [Fact]
    public void LargeWorld_GuestConfirmsIt_HoldsBackNothing()
    {
        SurvivorsPublicationTests.Room room = LargeCamp();
        FoundationHarnessConnection port = room.GuestPort(sender: 2);
        port.Sent.First(predicate: row => row.Envelope.Kind is "ack").Reliable.ShouldBeTrue();
        port.Sent.Clear();
        for (int step = 0; step < 40; step++)
        {
            Step(room: room);
        }

        bool[] confirmed = [.. port.Sent.Where(predicate: row => row.Envelope.Kind is "ack")
                .Select(selector: row => row.Reliable)];
        confirmed.Length.ShouldBeGreaterThan(expected: 5);
        confirmed.ShouldAllBe(elementPredicate: reliable => !reliable);
    }

    /// <summary>
    /// A guest that builds its world reads nothing for a while and gives no sign of life. After 750 ms it gets a state
    /// only each 250 ms, so its buffer has room for the reliable messages. With its next sign of life it gets every one
    /// again. The other guest notices nothing.
    /// </summary>
    [Fact]
    public void StandingGuest_GetsFewStates_UntilItAnswers()
    {
        var room = new SurvivorsPublicationTests.Room();
        _ = room.Join(sender: 2);
        _ = room.Join(sender: 3);
        do
        {
            Step(room: room);
        }
        while (room.Host.Link.Peers[2].LastResponse < room.Time - 16);

        long answered = room.Host.Link.Peers[2].LastResponse;
        room.HostPort.Sent.Clear();
        int sent = 0;
        long last = room.Time;
        while (room.Time < answered + 3000)
        {
            Step(room: room, standing: true);
            int now = Worlds(room: room, peer: 2).Length;
            bool due = room.Time - last >= (room.Time - answered > 750 ? 250 : 0);
            now.ShouldBe(expected: due ? sent + 1 : sent, customMessage: FormattableString.Invariant(
                    formattable: $"{room.Time - answered} ms after its last sign of life"));
            (sent, last) = (now, due ? room.Time : last);
        }

        sent.ShouldBeInRange(from: 50, to: 60);
        Worlds(room: room, peer: 3).Length.ShouldBeGreaterThan(expected: 180);
        room.Guest(sender: 2).Update(elapsedMilliseconds: 500);
        Step(room: room);
        room.HostPort.Sent.Clear();
        for (int step = 0; step < 20; step++)
        {
            Step(room: room);
        }

        Worlds(room: room, peer: 2).Length.ShouldBe(expected: 20);
    }

    /// <summary>
    /// A large world comes in parts, and the pause after it is longer by as much. No part is a reliable message, so a
    /// lost one holds back nothing behind it.
    /// </summary>
    [Fact]
    public void LargeWorld_SlowWay_WaitsForEachPart()
    {
        SurvivorsPublicationTests.Room room = LargeCamp();
        int parts = room.Host.Publisher.SharedParts;
        room.HostPort.RoundTrips[key: 2] = 64;
        for (int step = 0; step < 10 * parts; step++)
        {
            Step(room: room);
        }

        Worlds(room: room, peer: 2).Length.ShouldBe(expected: 10);
        Worlds(room: room, peer: 3).Length.ShouldBe(expected: 10 * parts);
        room.HostPort.Sent.Where(predicate: row => row.Envelope.Kind is "world-part").ShouldAllBe(
                elementPredicate: row => !row.Reliable);
    }

    /// <summary>
    /// On the way to a guest the first part of each world gets lost, and at each third time the others do. So no
    /// world is ever whole, and the guest confirms none. After 250 ms, which is after 15 publications, the last world
    /// goes out again, and the guest puts it together from both times. The other guest confirms each world and gets
    /// each one only once.
    /// </summary>
    [Fact]
    public void LargeWorld_PartsAreLost_TheSameOneComesAgain()
    {
        SurvivorsPublicationTests.Room room = LargeCamp();
        FoundationCoordinator guest = room.Guest(sender: 2);
        long before = Shown(guest: guest);
        long repeated = 0;
        for (int step = 1; step <= 17; step++)
        {
            Step(room: room, lost: part => part == 0 != (step % 3 == 0));
            repeated = step == 15 ? Newest(room: room) : repeated;
            Shown(guest: guest).ShouldBe(expected: step < 16 ? before : repeated);
        }

        Sends(room: room, peer: 3).ShouldBe(expected: [.. Enumerable.Repeat(element: 1, count: 17)]);
        Sends(room: room, peer: 2).ShouldBe(expected: [.. Enumerable.Repeat(element: 1, count: 14), 2, 1]);
    }

    /// <summary>
    /// A guest that confirms nothing still gets newer worlds: each fourth one that goes out is the newest. Confirming
    /// one ends the repeats.
    /// </summary>
    [Fact]
    public void LargeWorld_NeverConfirmed_IsNotTheLastOne()
    {
        SurvivorsPublicationTests.Room room = LargeCamp();
        for (int step = 0; step < 16 + 8; step++)
        {
            Step(room: room, lost: part => part == 0);
        }

        Sends(room: room, peer: 2).ShouldBe(expected: [.. Enumerable.Repeat(element: 1, count: 14), 2, 4, 4]);
        Step(room: room);
        room.Send(sender: 2, guest: room.Guest(sender: 2));
        room.HostPort.Sent.Clear();
        for (int step = 0; step < 10; step++)
        {
            Step(room: room);
        }

        Sends(room: room, peer: 2).ShouldBe(expected: [.. Enumerable.Repeat(element: 1, count: 10)]);
    }

    /// <summary>
    /// Goes on for one publication. The guest with the number 2 does not get the parts that are lost, and it does
    /// nothing at all while it stands. The other guest gets everything and answers.
    /// </summary>
    private static void Step(SurvivorsPublicationTests.Room room, Predicate<int>? lost = null, bool standing = false)
    {
        if (!standing)
        {
            room.Guest(sender: 2).Update(elapsedMilliseconds: 16);
            room.Receive(sender: 2);
        }

        room.Guest(sender: 3).Update(elapsedMilliseconds: 16);
        room.Receive(sender: 3, elapsed: 16);
        if (lost is not null)
        {
            _ = room.HostPort.WireSent.RemoveAll(match: packet => packet.Peer == 2 && FoundationProtocol.Decode(
                    bytes: packet.Payload) is { Kind: "world-part", Game: { } frame } && lost(obj: frame.Part));
        }

        if (!standing)
        {
            room.Send(sender: 2, guest: room.Guest(sender: 2));
        }

        room.Send(sender: 3, guest: room.Guest(sender: 3));
    }

    private static long Shown(FoundationCoordinator guest)
    {
        return guest.ReadRunRender().ShouldNotBeNull().Roster.Revision;
    }

    /// <summary>
    /// Gets how often each world went to a guest, in the order of the worlds. Each time has all parts of the world.
    /// </summary>
    private static int[] Sends(SurvivorsPublicationTests.Room room, int peer)
    {
        int parts = room.Host.Publisher.SharedParts;
        int[] sent = [.. room.HostPort.Sent.Where(predicate: row => row.Peer == peer
                && row.Envelope.Kind is "world-part").GroupBy(keySelector: row => row.Envelope.Revision).Select(
                        selector: group => group.Count())];
        sent.ShouldAllBe(elementPredicate: count => count % parts == 0);
        return [.. sent.Select(selector: count => count / parts)];
    }

    /// <summary>Gets a host with two guests in a camp whose world is too large for one message.</summary>
    private static SurvivorsPublicationTests.Room LargeCamp()
    {
        var room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource, fixture: CampJobsFixture.Mode);
        FoundationCoordinator[] guests = [room.Join(sender: 2), room.Join(sender: 3)];
        for (int round = 0; round < 2; round++)
        {
            room.Exchange(sender: 2, guest: guests[0]);
            room.Exchange(sender: 3, guest: guests[1]);
        }

        room.Host.Publisher.SharedParts.ShouldBeGreaterThan(expected: 1);
        room.HostPort.Sent.Clear();
        room.HostPort.WireSent.Clear();
        return room;
    }

    private static long Newest(SurvivorsPublicationTests.Room room)
    {
        return SurvivorsPublicationTests.Session(coordinator: room.Host).Snapshot.Revision;
    }

    /// <summary>Gets the revisions of the worlds that the host sent to a guest, each one once.</summary>
    private static long[] Worlds(SurvivorsPublicationTests.Room room, int peer)
    {
        return [.. room.HostPort.Sent.Where(predicate: row => row.Peer == peer && row.Envelope.Kind is "state" or
                "world-part").Select(selector: row => row.Envelope.Revision).Distinct()];
    }
}
