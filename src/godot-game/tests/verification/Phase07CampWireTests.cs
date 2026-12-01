using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using KingdomZombies.Core;
using KingdomZombies.Foundation;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves the camp wire contract: commands, public camp world, private camp scope and protocol 3.</summary>
[Trait("Tier", "1")]
public sealed class Phase07CampWireTests
{
    /// <summary>A guest camp command crosses the wire and returns the Core status as action feedback.</summary>
    [Fact]
    public void CampCommand_GuestBuild_ReturnsUnavailableFeedback()
    {
        var room = new Phase06PublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession host = Phase06PublicationTests.Session(coordinator: room.Host);
        FoundationSession.RunPublication before = Phase07CampSeamTests.Root(session: host);
        (long sequence, string status) = guest.SubmitRunAction(kind: "camp-build", request: Empty())
                .ShouldNotBeNull();
        status.ShouldBe(expected: "Pending");
        room.Exchange(sender: 2, guest: guest);
        guest.RunActionFeedback.ShouldBe(expected: (sequence, "camp-build", "Unavailable", false));
        FoundationSession.RunPublication after = Phase07CampSeamTests.Root(session: host);
        after.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        after.Camp.ShouldBeSameAs(expected: before.Camp);
        after.Inventory.ShouldBeSameAs(expected: before.Inventory);
    }

    /// <summary>A host-local camp command records one receipt that a repeated key replays.</summary>
    [Fact]
    public void CampCommand_HostLocalClear_ReplaysItsReceipt()
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false);
        FoundationSession session = Phase06PublicationTests.Session(coordinator: solo);
        long revision = session.Snapshot.Revision;
        (long sequence, string status) = solo.SubmitRunAction(kind: "camp-clear", request: Empty()).ShouldNotBeNull();
        status.ShouldBe(expected: "Unavailable");
        solo.RunActionFeedback.ShouldBe(expected: (sequence, "camp-clear", "Unavailable", false));
        (string survivor, long generation, long _) = solo.ReadBoundRunControl(sender: 0).ShouldNotBeNull();
        (string again, bool replayed, long after) = solo.DispatchBoundRunAction(sender: 0,
                key: (survivor, generation, sequence), kind: "camp-clear", request: Empty());
        (again, replayed).ShouldBe(expected: ("Unavailable", true));
        after.ShouldBe(expected: revision);
        session.Snapshot.Revision.ShouldBe(expected: revision);
    }

    /// <summary>Wrong epochs, unknown bindings and dead controllers lose camp access before any handler runs.</summary>
    [Fact]
    public void CampCommand_StaleOrDeadControl_ReturnsAccessLost()
    {
        FoundationSession session = Phase06MeleeTests.Start();
        long revision = session.Snapshot.Revision;
        Camp(session: session, binding: "local", epoch: 2, sequence: 1).ShouldBe(expected: "AccessLost");
        Camp(session: session, binding: "stranger", epoch: 1, sequence: 1).ShouldBe(expected: "AccessLost");
        session.Snapshot.Revision.ShouldBe(expected: revision);
        Phase06MeleeTests.Enemy(session: session, id: "camp-killer", x: -7000);
        session.TryUpdateVitals(survivorId: Phase06MeleeTests.Owner, health: 5, stamina: 100).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: "camp-killer", sequence: 1).Hits.Single().Lethal.ShouldBeTrue();
        long dead = session.Snapshot.Revision;
        Camp(session: session, binding: "local", epoch: 1, sequence: 2).ShouldBe(expected: "AccessLost");
        session.Snapshot.Revision.ShouldBe(expected: dead);
    }

    /// <summary>Every camp kind decodes as an action, an unknown kind rejects and version 2 is incompatible.</summary>
    [Fact]
    public void CampEnvelope_EachCampKind_DecodesAndUnknownKindRejects()
    {
        foreach (string kind in RunCamp.ActionKinds)
        {
            FoundationProtocol.Decode(bytes: FoundationProtocol.Encode(envelope: Action(kind: kind))).Game
                    .ShouldNotBeNull().Action.ShouldBe(expected: kind);
        }

        Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.Decode(
                bytes: FoundationProtocol.Encode(envelope: Action(kind: "camp-bogus"))));
        FoundationSession session = Phase06MeleeTests.Start();
        Camp(session: session, binding: "local", epoch: 1, sequence: 1, kind: "camp-bogus")
                .ShouldBe(expected: "InvalidAction");
        string hello = Encoding.UTF8.GetString(bytes: FoundationProtocol.Encode(envelope: new FoundationEnvelope(
                kind: "hello", playerId: "peer", label: "Guest")));
        hello.ShouldContain(expected: "\"ProtocolVersion\":3");
        byte[] old = Encoding.UTF8.GetBytes(s: hello.Replace(oldValue: "\"ProtocolVersion\":3",
                newValue: "\"ProtocolVersion\":2", comparisonType: StringComparison.Ordinal));
        Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.Decode(bytes: old)).Message
                .ShouldBe(expected: "WIRE_INCOMPATIBLE");
    }

    private static JsonElement Empty()
    {
        return JsonSerializer.SerializeToElement(value: new { });
    }

    private static string Camp(FoundationSession session, string binding, long epoch, long sequence,
            string kind = "camp-build")
    {
        return session.DispatchRunAction(identity: (session.Snapshot.SessionId, binding, "host"),
                key: (Phase06MeleeTests.Owner, epoch, sequence), kind: kind, request: Empty()).status;
    }

    private static FoundationEnvelope Action(string kind)
    {
        return new FoundationEnvelope(kind: "action", sessionId: "camp", playerId: "guest", actorId: "actor",
                bindingId: "binding", sequence: 1, attemptId: "attempt", game: new FoundationRunFrame
                {
                    Action = kind,
                    Survivor = Phase06MeleeTests.Owner,
                    Epoch = 1,
                    Body = Empty(),
                });
    }
}
