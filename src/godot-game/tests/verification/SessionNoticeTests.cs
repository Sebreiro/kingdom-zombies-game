using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves who reads that a player joined, left or lost its connection, and when nobody does.</summary>
[Trait("Tier", "1")]
public sealed class SessionNoticeTests
{
    /// <summary>
    /// A guest says goodbye. The host and the other guest read its name, once and for 4 s. The one who left reads
    /// nothing.
    /// </summary>
    [Fact]
    public void Leave_OfOneGuest_IsReadByTheOthers()
    {
        var room = new NoticeRoom();
        _ = room.Enter(sender: 2, name: "Ann");
        _ = room.Enter(sender: 3, name: "Bob");
        room.Pass();
        room.Leave(sender: 2);
        room.Read().ShouldBe(expected: ["Ann left"]);
        room.Read(peer: 3).ShouldBe(expected: ["Ann left"]);
        room.Read(peer: 2).ShouldBeEmpty();
        room.Room.Time += 3999;
        room.Read(peer: 3).ShouldBe(expected: ["Ann left"]);
        room.Room.Time += 1;
        room.Read(peer: 3).ShouldBeEmpty();
        room.Read().ShouldBeEmpty();
    }

    /// <summary>
    /// The world of the host stands still. The host reads it in one row until the world goes on, and nobody reads it
    /// after a defeat. A guest has no world and no save of this run, so a guest whose own steps fail does not read it.
    /// </summary>
    [Fact]
    public void Stop_OfTheWorld_IsReadWhileItLasts()
    {
        var room = new NoticeRoom();
        _ = room.Enter(sender: 2, name: "Ann");
        room.Pass();
        room.Stopped = true;
        room.Read(peer: 2).ShouldBeEmpty();
        room.Read().ShouldBe(expected: ["The world has stopped. Load an earlier save."]);
        room.Room.Time += 60_000;
        room.Read().ShouldBe(expected: ["The world has stopped. Load an earlier save."]);
        room.Lost = true;
        room.Read().ShouldBeEmpty();
        room.Lost = false;
        room.Stopped = false;
        room.Read().ShouldBeEmpty();
    }

    /// <summary>
    /// A player is ready after a join, so everybody else reads it. The newcomer reads nothing about itself and nothing
    /// that was before it. A second confirmation tells nothing.
    /// </summary>
    [Fact]
    public void Join_OfEachGuest_IsReadByTheOthers()
    {
        var room = new NoticeRoom();
        FoundationCoordinator first = room.Enter(sender: 2, name: "Ann");
        room.Read().ShouldBe(expected: ["Ann joined"]);
        room.Read(peer: 2).ShouldBeEmpty();
        FoundationEnvelope baseline = room.Host.Link.Peers[key: 2].Baseline;
        room.Room.HostPort.Enqueue(sender: 2, envelope: new FoundationEnvelope(kind: "ack",
                sessionId: baseline.SessionId, playerId: first.PlayerId, actorId: baseline.ActorId,
                bindingId: baseline.BindingId, revision: baseline.Revision, attemptId: baseline.AttemptId));
        _ = room.Enter(sender: 3, name: "Bob");
        room.Leave(sender: 3);
        _ = room.Enter(sender: 4, name: "Cat");
        room.Read().ShouldBe(expected: ["Ann joined", "Bob joined", "Cat joined"]);
        room.Read(peer: 2).ShouldBe(expected: ["Bob joined", "Cat joined", "Bob left"]);
        room.Read(peer: 4).ShouldBeEmpty();
        Told(room: room, sender: 2).ShouldBe(expected: ["2 joined Bob", "3 left Bob", "4 joined Cat"]);
        Told(room: room, sender: 4).ShouldBeEmpty();
    }

    /// <summary>A player who only watches has joined like every other one.</summary>
    [Fact]
    public void Join_OfAWatcher_IsReadToo()
    {
        var room = new NoticeRoom();
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        CampDefeatTests.Slay(session: session, victims: [.. session.Population.Candidates().Select(selector: survivor =>
                survivor.Id)]);
        FoundationCoordinator guest = room.Enter(sender: 2, name: "Ann");
        session.Population.FindLivingControl(bindingId: guest.BindingId).ShouldBeNull();
        room.Read().ShouldBe(expected: ["Ann joined"]);
    }

    /// <summary>
    /// A player gives its attempt up, or needs too long, before it was ready. Nobody ever saw it, so nobody reads
    /// about it.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Attempt_ThatEndsBeforeItIsReady_IsReadByNobody(bool cancelled)
    {
        var room = new NoticeRoom();
        _ = room.Enter(sender: 2, name: "Ann");
        room.Pass();
        FoundationCoordinator guest = room.Knock(sender: 3, name: "Bob");
        guest.Update(elapsedMilliseconds: 0);
        room.Room.Receive(sender: 3);
        room.Host.Link.Peers.ContainsKey(key: 3).ShouldBeTrue();
        room.Silence(sender: 3);
        if (cancelled)
        {
            room.Room.Leave(sender: 3);
        }

        room.Host.Lifetime.JoinMilliseconds = 5000;
        for (int second = 0; second < 5; second++)
        {
            room.Room.Time += 1000;
            room.Pulse();
        }

        room.Host.Link.Peers.ContainsKey(key: 3).ShouldBeFalse();
        (room.Read().Length, room.Read(peer: 2).Length).ShouldBe(expected: (0, 0));
        Told(room: room, sender: 2).ShouldBeEmpty();
    }

    /// <summary>A silent player is lost at the limit of the session file and not one millisecond before.</summary>
    [Fact]
    public void Loss_AtTheLimit_IsReadByTheOthers()
    {
        var room = new NoticeRoom();
        room.Host.Lifetime.LossMilliseconds = 3000;
        _ = room.Enter(sender: 2, name: "Ann");
        _ = room.Enter(sender: 3, name: "Bob");
        room.Pass();
        room.Silence(sender: 2);
        foreach (long time in new long[] { 1500, 1499 })
        {
            room.Room.Time += time;
            room.Pulse();
        }

        (room.Read().Length, room.Read(peer: 3).Length).ShouldBe(expected: (0, 0));
        room.Room.Time += 1;
        room.Pulse();
        room.Read().ShouldBe(expected: ["Ann lost connection"]);
        room.Read(peer: 3).ShouldBe(expected: ["Ann lost connection"]);
    }

    /// <summary>
    /// A player whose old connection is silent comes back. The others read that the connection was lost and that the
    /// player joined, in this order. The name is the one with which it comes back.
    /// </summary>
    [Fact]
    public void Return_OverASilentConnection_IsLostAndThenJoined()
    {
        var room = new NoticeRoom();
        _ = room.Enter(sender: 2, name: "Ann");
        _ = room.Enter(sender: 3, name: "Bob");
        room.Pass();
        room.Silence(sender: 2);
        room.Room.Time += 2001;
        room.Pulse();
        FoundationCoordinator back = room.Enter(sender: 5, name: "Anna", player: "Ann");
        room.Read().ShouldBe(expected: ["Anna lost connection", "Anna joined"]);
        room.Read(peer: 3).ShouldBe(expected: ["Anna lost connection", "Anna joined"]);
        room.Read(peer: 5).ShouldBeEmpty();
        Told(room: room, sender: 3).ShouldBe(expected: ["3 lost Anna", "4 joined Anna"]);
        back.Entry.ShouldBe(expected: EntryKind.Returned);
    }

    /// <summary>While the host closes nobody is told anything, also when a guest says goodbye in that moment.</summary>
    [Fact]
    public void Close_OfTheHost_TellsNothing()
    {
        var room = new NoticeRoom();
        FoundationCoordinator first = room.Enter(sender: 2, name: "Ann");
        FoundationCoordinator second = room.Enter(sender: 3, name: "Bob");
        room.Pass();
        int[] before = [Told(room: room, sender: 2).Length, Told(room: room, sender: 3).Length];
        first.RequestClose();
        room.Host.RequestClose();
        room.Room.Receive(sender: 2);
        room.Room.Send(sender: 3, guest: second);
        second.End.Reason.ShouldBe(expected: SessionReason.HostEnded);
        new[] { Told(room: room, sender: 2).Length, Told(room: room, sender: 3).Length }.ShouldBe(expected: before);
        (room.Read().Length, room.Read(peer: 2).Length, room.Read(peer: 3).Length).ShouldBe(expected: (0, 0, 0));
    }

    /// <summary>
    /// After a lost run the host tells nobody who goes. What was still on its way shows neither on the defeat screen
    /// nor after it.
    /// </summary>
    [Fact]
    public void LostRun_WhatHappensAfterIt_IsNeverRead()
    {
        var room = new NoticeRoom(saved: LateJoinBench.Saved(session: CampDefeatTests.Away()));
        FoundationCoordinator first = room.Enter(sender: 2, name: "Ann");
        _ = room.Enter(sender: 3, name: "Bob");
        room.Pass();
        room.Room.GuestPort(sender: 2).Enqueue(sender: 1, envelope: Notice(guest: first, number: 90, name: "Dan"));
        room.Lost = true;
        room.Pulse();
        (room.Read().Length, room.Read(peer: 2).Length).ShouldBe(expected: (0, 0));
        room.Lost = false;
        room.Read(peer: 2).ShouldBeEmpty();
        int told = Told(room: room, sender: 2).Length;
        CampDefeatTests.Batter(session: room.Host.Session.ShouldNotBeNull(), health: 0);
        room.Pulse(times: 2, elapsed: 16);
        room.Host.Session.ShouldNotBeNull().Ended.ShouldBeTrue();
        room.Leave(sender: 3);
        Told(room: room, sender: 2).Length.ShouldBe(expected: told);
        room.Read().ShouldBeEmpty();
    }

    /// <summary>
    /// Only the exact form of a notice is a message. 256 letters fit, also when each of them has two units.
    /// </summary>
    [Fact]
    public void Message_AnyOtherForm_IsInvalid()
    {
        foreach (string word in new[] { "joined", "left", "lost" })
        {
            Decoded(body: new { Number = 1L, Event = word, Name = "Ann" }).ShouldBeTrue();
        }

        Decoded(body: new { Number = 7L, Event = "left", Name = Long(count: 256) }).ShouldBeTrue();
        object[] wrong =
        [
            new { Number = 0L, Event = "left", Name = "Ann" },
            new { Number = -1L, Event = "left", Name = "Ann" },
            new { Number = 1.5, Event = "left", Name = "Ann" },
            new { Number = "1", Event = "left", Name = "Ann" },
            new { Number = 1L, Event = "gone", Name = "Ann" },
            new { Number = 1L, Event = "Left", Name = "Ann" },
            new { Number = 1L, Event = "", Name = "Ann" },
            new { Number = 1L, Event = "left", Name = "" },
            new { Number = 1L, Event = "left", Name = Long(count: 257) },
            new { Number = 1L, Event = "left", Name = (string?)null },
            new { Number = 1L, Event = "left", Name = "Ann", Slot = 2 },
            new { Number = 1L, Event = "left" },
            new { },
        ];
        foreach (object body in wrong)
        {
            Decoded(body: body).ShouldBeFalse(customMessage: body.ToString());
        }

        FoundationRunFrame good = Frame(body: new { Number = 1L, Event = "left", Name = "Ann" });
        foreach (FoundationRunFrame frame in new[] { good with { Body = null }, good with { Epoch = 1 },
            good with { Scope = "own" }, good with { Action = "move" }, good with { Rows = [good.Body ?? default] } })
        {
            Decoded(frame: frame).ShouldBeFalse(customMessage: frame.ToString());
        }
    }

    /// <summary>
    /// A notice whose number is not above the last one is counted and shown no second time. The same holds for one that
    /// names another connection.
    /// </summary>
    [Fact]
    public void Message_SameNumberOrOtherGuest_IsCountedAndDropped()
    {
        var room = new NoticeRoom();
        FoundationCoordinator guest = room.Enter(sender: 2, name: "Ann");
        long rejected = guest.RejectedPackets;
        FoundationEnvelope notice = Notice(guest: guest, number: 5, name: "Bob");
        room.Room.GuestPort(sender: 2).Enqueue(sender: 1, envelope: notice);
        room.Room.GuestPort(sender: 2).Enqueue(sender: 1, envelope: notice);
        room.Room.GuestPort(sender: 2).Enqueue(sender: 1, envelope: Notice(guest: guest, number: 4, name: "Cat"));
        room.Room.GuestPort(sender: 2).Enqueue(sender: 1, envelope: Notice(guest: guest, number: 6, name: "Dan",
                binding: "other"));
        guest.Update(elapsedMilliseconds: 0);
        room.Read(peer: 2).ShouldBe(expected: ["Bob left"]);
        guest.RejectedPackets.ShouldBe(expected: rejected + 3);
        room.Read(peer: 2).ShouldBe(expected: ["Bob left"]);
        room.Room.GuestPort(sender: 2).Enqueue(sender: 1, envelope: Notice(guest: guest, number: 6, name: "Dan"));
        guest.Update(elapsedMilliseconds: 0);
        room.Read(peer: 2).ShouldBe(expected: ["Bob left", "Dan left"]);
    }

    /// <summary>A guest cannot tell the host or the others anything about a player.</summary>
    [Fact]
    public void Message_FromAGuest_IsCountedAsHostOnly()
    {
        var room = new NoticeRoom();
        FoundationCoordinator guest = room.Enter(sender: 2, name: "Ann");
        room.Pass();
        long rejected = room.Host.RejectedPackets;
        room.Room.HostPort.Enqueue(sender: 2, envelope: Notice(guest: guest, number: 100, name: "Bob"));
        room.Host.Update(elapsedMilliseconds: 0);
        room.Host.RejectedPackets.ShouldBe(expected: rejected + 1);
        room.Host.Events[^1].ShouldBe(expected: "packet-rejected:host-only");
        room.Read().ShouldBeEmpty();
    }

    /// <summary>
    /// A name is plain text. Marks for bold letters stay letters, and a line feed cannot make a second line. The label
    /// that shows it knows no markup.
    /// </summary>
    [Fact]
    public void Name_WithMarksAndLineFeed_StaysPlainText()
    {
        var room = new NoticeRoom();
        _ = room.Enter(sender: 2, name: "[b]A\nn\u200Fn");
        _ = room.Enter(sender: 3, name: "Bob");
        room.Pass();
        room.Leave(sender: 2);
        foreach (int peer in new[] { 1, 3 })
        {
            room.Read(peer: peer).ShouldBe(expected: ["[b]A n\u200Fn left"]);
        }
    }

    /// <summary>Gets every notice that the host sent to a guest: its number, what happened and the name.</summary>
    private static string[] Told(NoticeRoom room, int sender)
    {
        return [.. room.Room.HostPort.Sent.Where(predicate: packet => packet.Peer == sender
                && packet.Envelope.Kind is "notice").Select(selector: packet =>
                        packet.Envelope.Game.ShouldNotBeNull().Body.ShouldNotBeNull()).Select(selector: body =>
                                body.GetProperty(propertyName: "Number") + " " + body.GetProperty(
                                        propertyName: "Event") + " " + body.GetProperty(propertyName: "Name"))];
    }

    private static FoundationEnvelope Notice(FoundationCoordinator guest, long number, string name,
            string? binding = null)
    {
        return new FoundationEnvelope(kind: "notice", sessionId: guest.Snapshot.ShouldNotBeNull().SessionId,
                playerId: guest.PlayerId, actorId: guest.Replica.LocalActorId, bindingId: binding ?? guest.BindingId,
                attemptId: guest.Link.Attempt, game: Frame(body: new { Number = number, Event = "left", Name = name }));
    }

    private static string Long(int count)
    {
        return string.Concat(values: Enumerable.Repeat(element: "\U0001F9D1", count: count));
    }

    private static FoundationRunFrame Frame(object body)
    {
        return new FoundationRunFrame { Body = JsonSerializer.SerializeToElement(value: body) };
    }

    private static bool Decoded(object body)
    {
        return Decoded(frame: Frame(body: body));
    }

    /// <summary>Gets whether the reader of the network takes a notice with this frame.</summary>
    private static bool Decoded(FoundationRunFrame frame)
    {
        byte[] bytes = FoundationProtocol.Encode(envelope: new FoundationEnvelope(kind: "notice", sessionId: "s",
                playerId: "p", actorId: "a", bindingId: "b", attemptId: "t", game: frame));
        try
        {
            return FoundationProtocol.Decode(bytes: bytes).Kind is "notice";
        }
        catch (Exception error) when (error is InvalidDataException or JsonException
                or InvalidOperationException or FormatException)
        {
            return false;
        }
    }
}
