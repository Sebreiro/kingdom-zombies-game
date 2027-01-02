using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that receiving identified intent is distinct from elapsed host simulation.</summary>
[Trait("Tier", "1")]
public sealed class FoundationLanAuthorityTests
{
    /// <summary>An owned intent is accepted without advancing simulation time or position.</summary>
    [Fact]
    public void Accept_OwnedIntent_SucceedsBeforeElapsedStep()
    {
        var session = new FoundationSession(sessionId: "s", playerId: "host", actorId: "host-actor", secret: "s");
        var command = new FoundationMovementCommand(sessionId: "s", playerId: "host",
                actorId: "host-actor", direction: 1);
        session.TryAccept(command: command, trustedBinding: "local", trustedPlayer: "host",
                trustedActor: "host-actor").ShouldBeTrue();
        session.Actor.PositionSubunits.ShouldBe(expected: -8000);
        session.Actor.ElapsedMilliseconds.ShouldBe(expected: 0);
        CheckSequencesAndReadiness();
        CheckCoordinatorRoles();
        CheckPromptPublication();
        CheckDeliveryModes();
        CheckProtocol();
        ProofProtocol.Record(id: "core.authority", diagnostic: "OWNED_INTENT_BEFORE_HOST_STEP");
    }

    /// <summary>
    /// A guest that plays asks the host to save, load, change settings or close, as a message and as an action, and
    /// sends what only a host may send, each twice. Every one is counted and nothing else happens: no answer goes out
    /// and the run stays as it was to the last byte, except for the number that every frame of the host raises. The
    /// next command of this guest for the camp works as before.
    /// </summary>
    [Fact]
    public void Phase09_E035_RepeatedSaveRequest_IsRejectedEachTime()
    {
        var room = new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Packaged);
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        string survivor = guest.LocalRunControl.ShouldNotBeNull().survivorId;
        CampRepairTests.Completed(session: host, id: RunCampSites.MainId, tier: 3);
        CampReservesTests.Place(session: host, survivorId: survivor, x: CampOrderTests.Relative(session: host, x: 0));
        int price = host.Definitions.Camp.Jobs.Recruitment.Price;
        CampRepairTests.Purse(session: host, amount: price, owner: survivor);
        room.Host.PendingPublication = true;
        room.Exchange(sender: 2, guest: guest);
        room.Exchange(sender: 2, guest: guest);
        (string run, long revision) before = Moment(session: host);
        room.Host.Update(elapsedMilliseconds: 0);
        Moment(session: host).ShouldBe(expected: (before.run, before.revision + 1), customMessage: "an idle frame");
        (string name, byte[] data)[] requests = [.. Crafted(room: room, guest: guest)];
        requests.Length.ShouldBe(expected: 16);
        foreach ((string name, byte[] data) in requests.SelectMany(selector: row => new[] { row, row }))
        {
            Answers(room: room, data: data).ShouldBe(expected: 0, customMessage: name);
        }

        Moment(session: host).ShouldBe(expected: (before.run, before.revision + 1 + (2 * requests.Length)));
        room.Host.Ready.ShouldBeTrue();
        (long sequence, _) = guest.SubmitRunAction(kind: "camp-recruit", request: JsonSerializer.SerializeToElement(
                value: new { Price = price })).ShouldNotBeNull();
        room.Exchange(sender: 2, guest: guest);
        guest.RunActionFeedback.ShouldBe(expected: (sequence, "camp-recruit", "Accepted", false));
    }

    /// <summary>
    /// A confirmation, a sign of life, a withdrawal and the confirmation of an end can come late from an honest guest.
    /// They change nothing and are no refused message.
    /// </summary>
    [Fact]
    public void LateMessages_OfAReadyGuest_AreNotCounted()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        long rejected = room.Host.RejectedPackets;
        foreach (string kind in new[] { "ack", "ping", "cancel", "end-ack" })
        {
            room.HostPort.Raw(sender: 2, payload: FoundationProtocol.Encode(envelope: Of(room: room, kind: kind)));
            room.Host.Update(elapsedMilliseconds: 0);
        }

        room.Host.RejectedPackets.ShouldBe(expected: rejected);
        guest.Ready.ShouldBeTrue();
        room.Host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 2);
    }

    /// <summary>Gives the content of a save of this moment without its revision, and the revision.</summary>
    private static (string run, long revision) Moment(FoundationSession session)
    {
        JsonNode body = JsonNode.Parse(utf8Json: SavedRunTests.Body(session: session)).ShouldNotBeNull();
        JsonObject run = body["run"].ShouldNotBeNull().AsObject();
        long revision = run["Revision"].ShouldNotBeNull().GetValue<long>();
        run.Remove(propertyName: "Revision").ShouldBeTrue();
        return (body.ToJsonString(), revision);
    }

    /// <summary>Gives a message of the guest with its own true identity.</summary>
    private static FoundationEnvelope Of(SurvivorsPublicationTests.Room room, string kind, string reason = "",
            FoundationRunFrame? game = null, bool roster = false)
    {
        FoundationEnvelope baseline = room.Host.Link.Peers[key: 2].Baseline;
        FoundationSnapshot? snapshot = roster ? room.Host.Snapshot : null;
        return new FoundationEnvelope(kind: kind, sessionId: baseline.SessionId, playerId: baseline.PlayerId,
                actorId: baseline.ActorId, bindingId: baseline.BindingId, attemptId: baseline.AttemptId,
                revision: snapshot?.Revision ?? 0, sequence: game is null ? 0 : 1000, snapshot: snapshot,
                reason: reason, game: game, sessionName: kind is "baseline" ? baseline.SessionName : "",
                entry: kind is "baseline" ? baseline.Entry : "");
    }

    private static IEnumerable<(string name, byte[] data)> Crafted(SurvivorsPublicationTests.Room room,
            FoundationCoordinator guest)
    {
        (string survivor, long generation, _) = guest.LocalRunControl.ShouldNotBeNull();
        var frame = new FoundationRunFrame { Survivor = survivor, Epoch = generation };
        foreach (string kind in new[] { "save", "load", "settings", "close" })
        {
            yield return (kind, FoundationProtocol.Encode(envelope: Of(room: room, kind: kind)));
            yield return ("action " + kind, FoundationProtocol.Encode(envelope: Of(room: room, kind: "action",
                    game: frame with { Action = kind })));
        }

        yield return ("end", FoundationProtocol.Encode(envelope: Of(room: room, kind: "end")));
        yield return ("reject", FoundationProtocol.Encode(envelope: Of(room: room, kind: "reject",
                reason: "full")));
        yield return ("state", FoundationProtocol.Encode(envelope: Of(room: room, kind: "state", roster: true)));
        yield return ("baseline", FoundationProtocol.Encode(envelope: Of(room: room, kind: "baseline",
                roster: true)));
        yield return ("action-result", FoundationProtocol.Encode(envelope: Of(room: room, kind: "action-result",
                game: frame with { Action = "move", Status = "Applied" })));
        yield return ("view-revoke", FoundationProtocol.Encode(envelope: Of(room: room, kind: "view-revoke",
                game: new FoundationRunFrame { Scope = "camp", View = 1_000_001 })));
        yield return ("view-part", Renamed(room: room, kind: "view-part"));
        yield return ("world-part", Renamed(room: room, kind: "world-part"));
    }

    /// <summary>Gives a true message of the host under the name of the guest.</summary>
    private static byte[] Renamed(SurvivorsPublicationTests.Room room, string kind)
    {
        FoundationEnvelope baseline = room.Host.Link.Peers[key: 2].Baseline;
        byte[] sent = kind is "world-part" ? World(room: room) : room.History.Last(predicate: packet =>
                StringComparer.Ordinal.Equals(x: FoundationProtocol.Decode(bytes: packet.Payload).Kind, y: kind))
                .Payload;
        JsonObject message = JsonNode.Parse(utf8Json: sent).ShouldNotBeNull().AsObject();
        message["PlayerId"] = baseline.PlayerId;
        message["ActorId"] = baseline.ActorId;
        message["BindingId"] = baseline.BindingId;
        message["AttemptId"] = baseline.AttemptId;
        byte[] bytes = Encoding.UTF8.GetBytes(s: message.ToJsonString());
        FoundationProtocol.Decode(bytes: bytes).Kind.ShouldBe(expected: kind);
        return bytes;
    }

    private static byte[] World(SurvivorsPublicationTests.Room room)
    {
        (FoundationSnapshot roster, JsonElement world) = SurvivorsPublicationTests.Session(coordinator: room.Host)
                .ReadRunPublic().ShouldNotBeNull();
        return FoundationPublicWorld.Encode(roster: roster, world: world)[0];
    }

    /// <summary>Gives how many messages the host sends after one of the guest, which it must count.</summary>
    private static int Answers(SurvivorsPublicationTests.Room room, byte[] data)
    {
        long rejected = room.Host.RejectedPackets;
        room.HostPort.WireSent.Clear();
        room.HostPort.Raw(sender: 2, payload: data);
        room.Host.Update(elapsedMilliseconds: 0);
        (room.Host.RejectedPackets - rejected).ShouldBe(expected: 1, customMessage: Encoding.UTF8.GetString(
                bytes: data.AsSpan(start: 0, length: Math.Min(val1: data.Length, val2: 200))));
        return room.HostPort.WireSent.Count;
    }

    private static void CheckSequencesAndReadiness()
    {
        var session = new FoundationSession(sessionId: "s", playerId: "host", actorId: "a1", secret: "s");
        session.AddParticipant(bindingId: "guest-binding", playerId: "guest", actorId: "a2", label: "Guest")
                .ShouldBeTrue();
        var command = new FoundationMovementCommand(sessionId: "s", playerId: "guest", actorId: "a2",
                direction: 1, bindingId: "guest-binding", sequence: 1);
        session.TryAccept(command: command, trustedBinding: "guest-binding", trustedPlayer: "guest",
                trustedActor: "a2").ShouldBeFalse();
        session.MarkReady(bindingId: "guest-binding").ShouldBeTrue();
        session.TryAccept(command: command, trustedBinding: "local", trustedPlayer: "host", trustedActor: "a1")
                .ShouldBeFalse();
        session.TryAccept(command: command, trustedBinding: "guest-binding", trustedPlayer: "guest",
                trustedActor: "a2").ShouldBeTrue();
        session.TryAccept(command: command, trustedBinding: "guest-binding", trustedPlayer: "guest",
                trustedActor: "a2").ShouldBeFalse();
        session.Step(elapsedMilliseconds: 1000);
        session.Snapshot.Participants[1].Actor.PositionSubunits.ShouldBe(expected: -5000);
        session.Actor.PositionSubunits.ShouldBe(expected: -8000);
        session.TryAccept(command: command with { Direction = 0, Sequence = 2 }, trustedBinding: "guest-binding",
                trustedPlayer: "guest", trustedActor: "a2").ShouldBeTrue();
        session.TryAccept(command: command, trustedBinding: "guest-binding", trustedPlayer: "guest",
                trustedActor: "a2").ShouldBeFalse();
        session.Step(elapsedMilliseconds: 1000);
        session.Snapshot.Participants[1].Actor.PositionSubunits.ShouldBe(expected: -5000);
    }

    private static void CheckCoordinatorRoles()
    {
        var hostPort = new FoundationTestConnection(sender: 1);
        var guestPort = new FoundationTestConnection(sender: 2);
        hostPort.Partner = guestPort;
        guestPort.Partner = hostPort;
        var host = new FoundationCoordinator(playerId: "host", label: "Host", connection: hostPort);
        var guest = new FoundationCoordinator(playerId: "guest", label: "Guest", connection: guestPort);
        host.Start(host: true);
        guest.Join(address: "test-provider", port: 24680);
        guest.Submit(direction: 1).ShouldBeFalse();
        guest.Update(elapsedMilliseconds: 0);
        host.Update(elapsedMilliseconds: 0);
        guest.Update(elapsedMilliseconds: 0);
        guest.InstalledRevision.ShouldBeGreaterThanOrEqualTo(expected: 0);
        guest.Ready.ShouldBeFalse();
        host.Update(elapsedMilliseconds: 0);
        guest.Update(elapsedMilliseconds: 0);
        guest.Ready.ShouldBeTrue();
        host.Submit(direction: -1).ShouldBeTrue();
        guest.Submit(direction: 1).ShouldBeTrue();
        host.Update(elapsedMilliseconds: 1000);
        guest.Update(elapsedMilliseconds: 0);
        RequireActor(coordinator: host).PositionSubunits.ShouldBe(expected: -11000);
        RequireActor(coordinator: guest).PositionSubunits.ShouldBe(expected: -5000);
        FoundationSnapshot state = host.Snapshot ?? throw new InvalidOperationException(message: "HOST_SNAPSHOT");
        state.Participants.Select(selector: p => p.Actor.ActorId).Distinct(comparer: StringComparer.Ordinal)
                .Count().ShouldBe(expected: 2);
        host.AcceptedIntents.ShouldBe(expected: 2);
        var solo = new FoundationCoordinator(playerId: "solo", label: "Solo");
        solo.Start(host: false);
        solo.Submit(direction: 1).ShouldBeTrue();
        solo.Update(elapsedMilliseconds: 1000);
        RequireActor(coordinator: solo).PositionSubunits.ShouldBe(expected:
                RequireActor(coordinator: guest).PositionSubunits);
        solo.Close();
        host.Close();
        guest.Close();
    }

    private static void CheckPromptPublication()
    {
        var hostPort = new FoundationTestConnection(sender: 1);
        var guestPort = new FoundationTestConnection(sender: 2);
        hostPort.Partner = guestPort;
        guestPort.Partner = hostPort;
        var host = new FoundationCoordinator(playerId: "host", label: "Host", connection: hostPort);
        var guest = new FoundationCoordinator(playerId: "guest", label: "Guest", connection: guestPort);
        host.Start(host: true);
        guest.Join(address: "test-provider", port: 24680);
        guest.Update(elapsedMilliseconds: 0);
        host.Update(elapsedMilliseconds: 0);
        guest.Update(elapsedMilliseconds: 0);
        host.Update(elapsedMilliseconds: 0);
        guest.Update(elapsedMilliseconds: 0);
        long revision = guest.Snapshot?.Revision ?? throw new InvalidOperationException(message: "READY_SNAPSHOT");
        host.Update(elapsedMilliseconds: 15);
        guest.Update(elapsedMilliseconds: 0);
        guest.Snapshot.ShouldNotBeNull().Revision.ShouldBe(expected: revision);
        host.Update(elapsedMilliseconds: 1);
        guest.Update(elapsedMilliseconds: 0);
        guest.Snapshot.ShouldNotBeNull().Revision.ShouldBeGreaterThan(expected: revision);
        foreach (bool local in new[] { true, false })
        {
            foreach (int direction in new[] { 1, -1, 0 })
            {
                CheckPromptIntent(host: host, guest: guest, local: local, direction: direction);
            }
        }

        host.Close();
        guest.Close();
    }

    private static void CheckPromptIntent(FoundationCoordinator host, FoundationCoordinator guest,
            bool local, int direction)
    {
        FoundationCoordinator origin = local ? host : guest;
        FoundationActorState before = RequireActor(coordinator: origin);
        origin.Submit(direction: direction).ShouldBeTrue();
        RequireActor(coordinator: origin).PositionSubunits.ShouldBe(expected: before.PositionSubunits);
        host.Update(elapsedMilliseconds: 1);
        guest.Update(elapsedMilliseconds: 0);
        FoundationSnapshot state = guest.Snapshot ?? throw new InvalidOperationException(message: "GUEST_SNAPSHOT");
        FoundationActorState published = state.Participants.First(predicate: participant => participant.Actor.ActorId
                .Equals(value: before.ActorId, comparisonType: StringComparison.Ordinal)).Actor;
        published.PositionSubunits.ShouldBe(expected: before.PositionSubunits + 3 * direction);
        published.ElapsedMilliseconds.ShouldBe(expected: before.ElapsedMilliseconds + 1);
        state.Revision.ShouldBeGreaterThan(expected: host.LastAcceptedRevision);
    }

    private static void CheckDeliveryModes()
    {
        var hostPort = new FoundationHarnessConnection();
        var guestPort = new FoundationHarnessConnection();
        var host = new FoundationCoordinator(playerId: "host", label: "Host", connection: hostPort);
        var guest = new FoundationCoordinator(playerId: "guest", label: "Guest", connection: guestPort);
        host.Start(host: true);
        guest.Join(address: "test-provider", port: 24680);
        guest.Update(elapsedMilliseconds: 0);
        hostPort.Enqueue(sender: 2, envelope: guestPort.Sent.Single().Envelope);
        host.Update(elapsedMilliseconds: 0);
        hostPort.Sent.Select(selector: row => row.Envelope.Kind).ShouldBe(expected: ["baseline",
            .. Enumerable.Repeat(element: "document-part", count: 16)]);
        guestPort.Enqueue(sender: 1, envelope: hostPort.Sent[index: 0].Envelope);
        DocumentPartsTests.HandOn(host: hostPort, guest: guestPort);
        guest.Update(elapsedMilliseconds: 0);
        guestPort.Sent.Skip(count: 1).Select(selector: row => row.Envelope.Kind).ShouldBe(expected: ["ack"]);
        hostPort.Enqueue(sender: 2, envelope: guestPort.Sent.Last().Envelope);
        host.Update(elapsedMilliseconds: 0);
        FoundationEnvelope ready = hostPort.Sent.Last().Envelope;
        hostPort.Sent.Last().Reliable.ShouldBeFalse();
        foreach (FoundationEnvelope part in hostPort.Sent.Where(predicate: row =>
                row.Envelope.Kind is "view-part" && row.Envelope.Game?.Scope is "status")
                .Select(selector: row => row.Envelope))
        {
            guestPort.Enqueue(sender: 1, envelope: part);
        }

        guestPort.Enqueue(sender: 1, envelope: ready);
        guest.Update(elapsedMilliseconds: 0);
        guest.Ready.ShouldBeTrue();
        host.Submit(direction: 1).ShouldBeTrue();
        host.Update(elapsedMilliseconds: 1);
        FoundationEnvelope dropped = hostPort.Sent.Last().Envelope;
        host.Update(elapsedMilliseconds: 16);
        FoundationEnvelope latest = hostPort.Sent.Last().Envelope;
        guestPort.Enqueue(sender: 1, envelope: latest);
        guest.Update(elapsedMilliseconds: 0);
        guest.Snapshot.ShouldNotBeNull().Revision.ShouldBe(expected: latest.Revision);
        guestPort.Enqueue(sender: 1, envelope: dropped);
        guest.Update(elapsedMilliseconds: 0);
        guest.Snapshot.ShouldNotBeNull().Revision.ShouldBe(expected: latest.Revision);
        guest.Submit(direction: 1).ShouldBeTrue();
        guest.RequestClose();
        host.RequestClose();
        hostPort.Sent.All(predicate: row => row.Reliable == (row.Envelope.Kind is not "state")).ShouldBeTrue();
        guestPort.Sent.All(predicate: row => row.Reliable).ShouldBeTrue();
        guestPort.Sent.Any(predicate: row => row.Envelope.Kind is "bye").ShouldBeTrue();
        hostPort.Sent.Any(predicate: row => row.Envelope.Kind is "end").ShouldBeTrue();
        host.Close();
        guest.Close();
    }

    private static void CheckProtocol()
    {
        var session = new FoundationSession(sessionId: "s", playerId: "p", actorId: "a", secret: "s");
        byte[] encoded = FoundationProtocol.Encode(envelope: new FoundationEnvelope(kind: "state", sessionId: "s",
                revision: session.Snapshot.Revision, snapshot: session.Snapshot));
        FoundationEnvelope decoded = FoundationProtocol.Decode(bytes: encoded);
        FoundationSnapshot state = decoded.Snapshot ?? throw new InvalidOperationException(message: "DECODED_SNAPSHOT");
        state.Participants[0].Actor.PositionSubunits.ShouldBe(expected: -8000);
        string json = Encoding.UTF8.GetString(bytes: encoded);
        foreach (string invalid in new[] { json.Replace(oldValue: "foundation.fixture.v1", newValue: "other",
                comparisonType: StringComparison.Ordinal), json.Replace(oldValue: "state", newValue: "unknown",
                        comparisonType: StringComparison.Ordinal), json.Replace(oldValue: "-8000", newValue: "NaN",
                                comparisonType: StringComparison.Ordinal), json[..^1] })
        {
            Should.Throw<Exception>(actual: () => FoundationProtocol.Decode(bytes: Encoding.UTF8.GetBytes(
                    s: invalid)));
        }

        Should.Throw<InvalidDataException>(actual: () => FoundationProtocol.Decode(bytes: new byte[32769]));
        session.Actor.PositionSubunits.ShouldBe(expected: -8000);
    }
    private static FoundationActorState RequireActor(FoundationCoordinator coordinator)
    {
        return coordinator.LocalActor ?? throw new InvalidOperationException(message: "ACTOR_REQUIRED");
    }
}
