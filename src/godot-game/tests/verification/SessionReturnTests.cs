using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves which survivor a player gets that comes back to a run, and that the player learns why.</summary>
[Trait("Tier", "1")]
public sealed class SessionReturnTests
{
    /// <summary>
    /// A guest leaves and comes back three times over the wire. Each time it has the same survivor with the same
    /// things. A survivor with a lower ID is free all that time, so the first free one would be a wrong one.
    /// </summary>
    [Fact]
    public void Phase09_E033_ThreeReturns_KeepSurvivorAndBelongings()
    {
        var room = new SurvivorsPublicationTests.Room();
        room.Host.Admission.SessionName = "Old Mill";
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        _ = room.Join(sender: 2);
        FoundationCoordinator guest = room.Join(sender: 3);
        _ = room.Join(sender: 4);
        room.Leave(sender: 2);
        (guest.Entry, room.Host.Entry).ShouldBe(expected: (EntryKind.Assigned, null));
        string own = Own(guest: guest);
        own.ShouldBe(expected: "survivor-03");
        Feed(session: session, survivor: own);
        string things = Things(session: session, survivor: own);
        int sender = 3;
        for (int visit = 1; visit <= 3; visit++)
        {
            room.Leave(sender: sender);
            session.Snapshot.Participants.Length.ShouldBe(expected: 2);
            session.Population.Candidates().Select(selector: survivor => survivor.Id).Take(count: 2).ShouldBe(
                    expected: ["survivor-02", own]);
            room.Host.Update(elapsedMilliseconds: 100);
            sender = 10 + visit;
            guest = room.Join(sender: sender, player: "guest3");
            Own(guest: guest).ShouldBe(expected: own);
            guest.Entry.ShouldBe(expected: EntryKind.Returned);
            guest.Replica.Joined.ShouldNotBeNull().SessionName.ShouldBe(expected: "Old Mill");
            Things(session: session, survivor: own).ShouldBe(expected: things);
        }

        session.Population.Leases.Length.ShouldBe(expected: 3);
        SessionEntry.Of(session: session, bindingId: "nobody").ShouldBeNull();
    }

    /// <summary>
    /// A first message with an unknown word for the entry, or with a name of the run that is empty or too long, is an
    /// invalid message. So is another kind of message with one of the two.
    /// </summary>
    [Fact]
    public void Baseline_WrongNameOrEntry_IsInvalid()
    {
        var room = new SurvivorsPublicationTests.Room();
        _ = room.Join(sender: 2);
        FoundationEnvelope baseline = room.Host.Link.Peers[key: 2].Baseline;
        const string Four = "\U0001F9DF";
        foreach ((string name, string entry) in new[]
        {
            ("Old Mill", "returned"), ("Old Mill", "assigned"), ("Old Mill", "dead"), ("Old Mill", "taken"),
            (Repeat(text: Four, count: 40), "assigned"),
        })
        {
            FoundationEnvelope read = FoundationProtocol.Decode(bytes: With(message: baseline, name: name,
                    entry: entry));
            (read.SessionName, read.Entry).ShouldBe(expected: (name, entry));
        }

        const string Wide = "e\u0301\u0302";
        foreach ((string name, string entry) in new[]
        {
            ("Old Mill", ""), ("Old Mill", "Returned"), ("Old Mill", "waiting"), ("", "assigned"), (" ", "assigned"),
            (Repeat(text: Wide, count: 32) + "a", "assigned"), (Repeat(text: "a", count: 41), "assigned"),
        })
        {
            Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.Decode(bytes: With(message: baseline,
                    name: name, entry: entry))).Message.ShouldBe(expected: "WIRE_VALUE");
        }

        var ping = new FoundationEnvelope(kind: "ping", sessionId: baseline.SessionId);
        _ = FoundationProtocol.Decode(bytes: With(message: ping, name: "", entry: ""));
        foreach ((string name, string entry) in new[] { ("Old Mill", ""), ("", "returned") })
        {
            Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.Decode(bytes: With(message: ping,
                    name: name, entry: entry))).Message.ShouldBe(expected: "WIRE_VALUE");
        }
    }

    /// <summary>A name that a save or a player made longer than a message allows is cut between two letters.</summary>
    [Fact]
    public void SessionName_TooLong_IsCutBetweenLetters()
    {
        const string Wide = "e\u0301\u0302";
        JoinedState.Shorten(name: " Old Mill ").ShouldBe(expected: "Old Mill");
        JoinedState.Shorten(name: Repeat(text: Wide, count: 40)).ShouldBe(expected: Repeat(text: Wide, count: 32));
        JoinedState.Shorten(name: Repeat(text: "a", count: 256)).ShouldBe(expected: Repeat(text: "a", count: 40));
        var room = new SurvivorsPublicationTests.Room();
        room.Host.Admission.SessionName = Repeat(text: "a", count: 256);
        room.Join(sender: 2).Replica.Joined.ShouldNotBeNull().SessionName.Length.ShouldBe(expected: 40);
    }

    private static string Repeat(string text, int count)
    {
        return string.Concat(values: Enumerable.Repeat(element: text, count: count));
    }

    private static byte[] With(FoundationEnvelope message, string name, string entry)
    {
        JsonObject json = JsonNode.Parse(utf8Json: FoundationProtocol.Encode(envelope: message)).ShouldNotBeNull()
                .AsObject();
        json["SessionName"] = name;
        json["Entry"] = entry;
        return Encoding.UTF8.GetBytes(s: json.ToJsonString());
    }

    /// <summary>Gets the survivor that a guest controls, as the guest itself knows it.</summary>
    private static string Own(FoundationCoordinator guest)
    {
        return guest.LocalRunControl.ShouldNotBeNull().survivorId;
    }

    /// <summary>Puts two rations into the pocket of a survivor, so that it has more than its outfit.</summary>
    private static void Feed(FoundationSession session, string survivor)
    {
        InventoryItem pocket = session.Inventory.Equipped(survivorId: survivor, slot: "legs").ShouldNotBeNull();
        long id = session.Inventory.NextItemId;
        var food = new InventoryItem(id: id, definitionId: "IT-10", quantity: 2, condition: null,
                location: RunItemTransfer.Container(definition: session.Definitions.Items["IT-10"],
                        containerId: pocket.Id, x: 0, y: 0), storageGrid: null);
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(
                items: inventory.Items.Add(item: food), nextItemId: id + 1)).ShouldBeTrue();
    }

    /// <summary>Lists the things of a survivor with number, kind, quantity and place.</summary>
    private static string Things(FoundationSession session, string survivor)
    {
        return string.Join(separator: "\n", values: session.Inventory.CarriedBy(survivorId: survivor).Select(
                selector: item => FormattableString.Invariant(formattable:
                        $"{item.Id} {item.DefinitionId} {item.Quantity} {item.Location}")));
    }
}
