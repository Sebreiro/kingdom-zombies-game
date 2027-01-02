using System;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that the public world is built only when somebody needs it, and is never an old one.</summary>
[Trait("Tier", "1")]
public sealed class RunPublicReadTests
{
    /// <summary>
    /// A host that played alone sends nothing. The guest that joins then gets the whole world of the host, also after
    /// another guest left and the host was alone again.
    /// </summary>
    [Fact]
    public void LateGuest_AfterALoneHost_GetsTheWholeWorld()
    {
        var room = new SurvivorsPublicationTests.Room();
        for (int sender = 2; sender < 5; sender++)
        {
            Alone(room: room, steps: 100);
            room.HostPort.WireSent.ShouldBeEmpty();
            FoundationCoordinator guest = room.Join(sender: sender);
            room.Exchange(sender: sender, guest: guest, elapsed: 16);
            FoundationRunReadback seen = guest.ReadRunRender().ShouldNotBeNull();
            (FoundationSnapshot roster, JsonElement world) = room.Host.ReadRunPublic().ShouldNotBeNull();
            seen.Roster.Revision.ShouldBe(expected: roster.Revision);
            seen.World.ShouldNotBeNull().GetRawText().ShouldBe(expected: world.GetRawText());
            guest.RequestClose();
            room.Exchange(sender: sender, guest: guest);
            room.HostPort.WireSent.Clear();
            room.Host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 1);
        }
    }

    /// <summary>
    /// A host without a guest builds no public world, neither before the first guest nor after the last one left. With
    /// a guest it builds the world of the current run.
    /// </summary>
    [Fact]
    public void PublicWorld_WithoutAGuest_IsNotBuilt()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: room.Host);
        Alone(room: room, steps: 100);
        LastBuilt(session: session).ShouldBeNull();
        FoundationCoordinator guest = room.Join(sender: 2);
        room.Exchange(sender: 2, guest: guest, elapsed: 16);
        RunPublication built = LastBuilt(session: session).ShouldNotBeNull();
        built.ShouldBeSameAs(expected: CampSafetyTests.Root(session: session));
        guest.RequestClose();
        room.Exchange(sender: 2, guest: guest);
        room.Host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 1);
        built = LastBuilt(session: session).ShouldNotBeNull();
        Alone(room: room, steps: 100);
        LastBuilt(session: session).ShouldBeSameAs(expected: built);
        CampSafetyTests.Root(session: session).ShouldNotBeSameAs(expected: built);
    }

    /// <summary>
    /// A guest joins a camp of 40 people whose host was alone for a long time. Its first world is complete although it
    /// comes in more than one part, and it is the world of the host. Its numbers start with its own first state: no
    /// message is older, and the serials of its private views count up from 1.
    /// </summary>
    [Fact]
    public void LateGuest_InAFullCamp_StartsWithACompleteState()
    {
        SurvivorsPublicationTests.Room room = FullCamp(alone: 3000);
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationRunReadback seen = guest.ReadRunRender().ShouldNotBeNull();
        JsonElement world = seen.World.ShouldNotBeNull();
        world.GetRawText().ShouldBe(expected: room.Host.ReadRunPublic().ShouldNotBeNull().world.GetRawText());
        FoundationProtocol.ValidateWorld(body: world).ShouldBeTrue();
        world.GetProperty(propertyName: "People").GetArrayLength().ShouldBe(expected: 40);
        world.GetProperty(propertyName: "People").EnumerateArray().Single(predicate: row => row.GetProperty(
                propertyName: "ControllerSlot").ValueKind == JsonValueKind.Number && row.GetProperty(
                        propertyName: "ControllerSlot").GetInt32() == 2).GetProperty(propertyName: "Id").GetString()
                .ShouldBe(expected: guest.LocalRunControl.ShouldNotBeNull().survivorId);
        seen.Roster.Participants.Length.ShouldBe(expected: 2);

        FoundationEnvelope[] sent = [.. room.History.Select(selector: row => FoundationProtocol.Decode(
                bytes: row.Payload))];
        sent[1..17].Select(selector: row => (row.Kind, row.Revision)).ShouldBe(expected: Enumerable.Repeat(
                element: ("document-part", 0L), count: 16));
        (sent[0].Kind, sent[0].Revision).ShouldBe(expected: ("baseline", sent.Where(predicate: row =>
                row.Kind is not "document-part").Min(selector: row => row.Revision)));
        sent[0].Revision.ShouldBeGreaterThan(expected: 3000);
        sent.Count(predicate: row => row.Kind is "world-part").ShouldBeGreaterThan(expected: 1);
        sent.Where(predicate: row => row.Kind is "view-part").Select(selector: row => row.Game.ShouldNotBeNull().View)
                .Distinct().ShouldBe(expected: [1L]);
    }

    /// <summary>
    /// Two guests of one host read the one shared world. After each step both have the complete world of the host.
    /// The parts that carry it are encoded once and name no attempt, so both guests get the same bytes. Each guest gets
    /// all of them: when the parts of one guest are lost, the other one still has its own. Each has its own survivor
    /// and its own things.
    /// </summary>
    [Fact]
    public void TwoGuests_OfOneWorld_EachGetAllOfTheSameParts()
    {
        SurvivorsPublicationTests.Room room = FullCamp(alone: 100);
        FoundationCoordinator second = room.Join(sender: 2);
        FoundationCoordinator third = room.Join(sender: 3);
        room.Send(sender: 2, guest: second);
        for (int round = 0; round < 6; round++)
        {
            second.Submit(direction: round % 2 == 0 ? 1 : -1).ShouldBeTrue();
            third.Submit(direction: -1).ShouldBeTrue();
            room.Receive(sender: 2);
            room.Receive(sender: 3, elapsed: 200);
            string world = room.Host.ReadRunPublic().ShouldNotBeNull().world.GetRawText();
            Parts(room: room, sender: 3).ShouldBe(expected: Parts(room: room, sender: 2));
            bool lost = round == 3;
            if (lost)
            {
                _ = room.HostPort.WireSent.RemoveAll(match: packet => packet.Peer == 2 && Part(data: packet.Payload)
                        is not null);
            }

            room.Send(sender: 2, guest: second);
            room.Send(sender: 3, guest: third);
            StringComparer.Ordinal.Equals(x: Seen(guest: second), y: world).ShouldBe(expected: !lost);
            Seen(guest: third).ShouldBe(expected: world);
        }

        StringComparer.Ordinal.Equals(x: second.LocalRunControl.ShouldNotBeNull().survivorId,
                y: third.LocalRunControl.ShouldNotBeNull().survivorId).ShouldBeFalse();
        Items(guest: second).ShouldNotBeEmpty();
        Items(guest: third).ShouldNotBeEmpty();
        Items(guest: second).Intersect(second: Items(guest: third)).ShouldBeEmpty();
    }

    /// <summary>
    /// Everybody that reads one publication gets one reading. After a step, a change without a step and a restored
    /// run the reading is a new one of the new state, and a closed session gives none.
    /// </summary>
    [Fact]
    public void PublicWorld_ReadAgain_IsBuiltOnceForEachPublication()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        byte[] saved = session.CaptureRunSnapshot();
        JsonElement last = Read(session: session);
        foreach (Action change in new Action[]
        {
            () => session.Step(elapsedMilliseconds: 0), () => session.Step(elapsedMilliseconds: 1000),
            () => session.TryUpdateVitals(survivorId: "survivor-02", health: 50, stamina: 50).ShouldBeTrue(),
            () => session.TryRestoreRunSnapshot(data: saved, error: out string? _).ShouldBeTrue(),
        })
        {
            change();
            JsonElement next = Read(session: session);
            Equals(objA: next, objB: last).ShouldBeFalse();
            last = next;
        }

        session.Close();
        session.ReadRunPublic().ShouldBeNull();
    }

    /// <summary>Starts a host with a camp of 40 people that plays alone for these steps.</summary>
    private static SurvivorsPublicationTests.Room FullCamp(int alone)
    {
        var room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource,
                fixture: CampJobsFixture.Mode);
        Alone(room: room, steps: alone);
        return room;
    }

    /// <summary>Gets the joining attempt that a part of the public world is for, or null for another message.</summary>
    private static string? Part(byte[] data)
    {
        FoundationEnvelope envelope = FoundationProtocol.Decode(bytes: data);
        return envelope.Kind is "world-part" ? envelope.AttemptId : null;
    }

    /// <summary>
    /// Gets the bytes of the waiting parts of this guest: more than one, and none of them names an attempt.
    /// </summary>
    private static string[] Parts(SurvivorsPublicationTests.Room room, int sender)
    {
        (int Peer, byte[] Payload, bool Reliable)[] parts = [.. room.HostPort.WireSent.Where(predicate: packet =>
                packet.Peer == sender && Part(data: packet.Payload) is not null)];
        parts.Length.ShouldBeGreaterThan(expected: 1);
        parts.Select(selector: packet => Part(data: packet.Payload)).Distinct(comparer: StringComparer.Ordinal)
                .ShouldBe(expected: [""]);
        return [.. parts.Select(selector: packet => Convert.ToHexString(inArray: packet.Payload))];
    }

    private static string? Seen(FoundationCoordinator guest)
    {
        return guest.ReadRunRender().ShouldNotBeNull().World?.GetRawText();
    }

    /// <summary>Gets the ids of the things that the guest sees on its own survivor.</summary>
    private static long[] Items(FoundationCoordinator guest)
    {
        return [.. guest.ReadRunRender().ShouldNotBeNull().Views["own"].Rows.Select(selector: row => row.GetProperty(
                propertyName: "Id").GetInt64())];
    }

    /// <summary>Lets the host play on without a guest.</summary>
    private static void Alone(SurvivorsPublicationTests.Room room, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            room.Time += 16;
            room.Host.Update(elapsedMilliseconds: 16);
        }
    }

    /// <summary>
    /// Gets the run whose public world the session built last, or null. Nothing else shows it: a reading looks the
    /// same whether it is new or not.
    /// </summary>
    private static RunPublication? LastBuilt(FoundationSession session)
    {
        FieldInfo field = typeof(SessionAuthority).GetField(name: "_publicSource",
                bindingAttr: BindingFlags.NonPublic | BindingFlags.Instance).ShouldNotBeNull();
        return (RunPublication?)field.GetValue(obj: session.Authority);
    }

    /// <summary>Reads twice, and compares the reading with a fresh one of the current publication.</summary>
    private static JsonElement Read(FoundationSession session)
    {
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        RunPublication root = CampSafetyTests.Root(session: session);
        roster.ShouldBeSameAs(expected: root.Snapshot);
        world.GetRawText().ShouldBe(expected: RunProjections.Public(root: root).ShouldNotBeNull().world.GetRawText());
        Equals(objA: session.ReadRunPublic().ShouldNotBeNull().world, objB: world).ShouldBeTrue();
        return world;
    }
}
