using System;
using System.IO;
using System.Linq;
using System.Text.Json;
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
