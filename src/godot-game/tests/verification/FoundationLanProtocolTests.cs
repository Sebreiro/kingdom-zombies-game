using System;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Publishes only completely validated current detached snapshots.</summary>
[Trait("Tier", "1")]
public sealed class FoundationLanProtocolTests
{
    /// <summary>Malformed content, identities, shape and bounds cannot replace the installed publication.</summary>
    [Fact]
    public void Publish_DetachedSnapshot_ValidatesBeforePublication()
    {
        FoundationWireFrameTests.Check();
        var port = new FoundationHarnessConnection();
        var guest = new FoundationCoordinator(playerId: "guest", label: "Guest", connection: port);
        guest.Join(address: "test", port: 24680);
        guest.Update(elapsedMilliseconds: 0);
        string attempt = port.Sent.Single().Envelope.AttemptId;
        var session = new FoundationSession(sessionId: "s", playerId: "host", actorId: "a1", secret: "s");
        session.AddParticipant(bindingId: "b2", playerId: "guest", actorId: "a2", label: "Guest").ShouldBeTrue();
        var baseline = new FoundationEnvelope(kind: "baseline", sessionId: "s", playerId: "guest", actorId: "a2",
                bindingId: "b2", revision: session.Snapshot.Revision, snapshot: session.Snapshot, attemptId: attempt,
                sessionName: "Run", entry: "assigned");
        port.Enqueue(sender: 1, envelope: baseline);
        guest.Update(elapsedMilliseconds: 0);
        guest.Ready.ShouldBeFalse();
        session.MarkReady(bindingId: "b2").ShouldBeTrue();
        var state = new FoundationEnvelope(kind: "state", sessionId: "s", revision: session.Snapshot.Revision,
                snapshot: session.Snapshot, attemptId: attempt);
        port.Enqueue(sender: 1, envelope: state);
        guest.Update(elapsedMilliseconds: 0);
        guest.Ready.ShouldBeTrue();
        CheckBrokenStates(port: port, guest: guest, state: state, older: baseline);
        CheckOpaqueActors();
        CheckActorTime();
        ProofProtocol.Record(id: "core.protocol", diagnostic: "DETACHED_SHAPE_CONTENT_OWNER_REVISION_ATOMICITY");
    }

    /// <summary>
    /// Two players with another network format, release or content name the same part, also when all three differ. The
    /// guest gets no place and no world, and a second greeting gets the same answer.
    /// </summary>
    [Theory]
    [InlineData("Protocol", 1, "1.4.0", 'a')]
    [InlineData("Protocol", 1, "0.1.0", 'b')]
    [InlineData("Release", 0, "1.4.0", 'a')]
    [InlineData("Release", 0, "1.4.0", 'b')]
    [InlineData("Content", 0, "0.1.0", 'a')]
    public void Phase09_E039_EachPart_IsNamedByBothSides(string part, int step, string release, char digit)
    {
        PeerVersion mine = Version(release: "0.1.0", digit: 'b');
        PeerVersion other = Version(release: release, digit: digit) with { Protocol = mine.Protocol + step };
        var port = new FoundationHarnessConnection();
        var host = new FoundationCoordinator(playerId: "host", label: "Host", connection: port, own: mine);
        host.Start(host: true);
        int[] order = [2, 2];
        foreach (int sender in order)
        {
            port.Raw(sender: sender, payload: Hello(own: other));
            host.Update(elapsedMilliseconds: 0);
        }

        host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 1);
        host.AdmissionHistoryCount.ShouldBe(expected: 0);
        host.RejectedPackets.ShouldBe(expected: 0);
        string named = "admission-rejected:" + part.ToLowerInvariant();
        host.Events.Count(predicate: row => StringComparer.Ordinal.Equals(x: row, y: named)).ShouldBe(expected: 2);
        byte[][] answers = [.. port.WireSent.Where(predicate: row => row.Peer == 2).Select(
                selector: row => row.Payload)];
        answers.Length.ShouldBe(expected: 2);
        answers[1].ShouldBe(expected: answers[0]);
        ProtocolHead.Read(bytes: answers[0]).ShouldBe(expected: new ProtocolHead { Version = mine, Kind = "reject" });

        FoundationCoordinator guest = Joining(own: other, port: out FoundationHarnessConnection guestPort);
        guestPort.Raw(sender: 1, payload: answers[0]);
        guest.Update(elapsedMilliseconds: 0);
        guest.End.ShouldBe(expected: new SessionRefusal(reason: Enum.Parse<SessionReason>(value: part),
                hostProtocol: mine.Protocol, hostRelease: "0.1.0"));
        (guest.Closed, guest.Snapshot, guest.InstalledRevision).ShouldBe(expected: (true, null, -1));
    }

    /// <summary>A head with a wrong form is counted on both sides and changes nothing.</summary>
    [Theory]
    [InlineData("first")]
    [InlineData("order")]
    [InlineData("number")]
    [InlineData("release")]
    [InlineData("letters")]
    [InlineData("content")]
    [InlineData("kind")]
    [InlineData("cut")]
    public void Head_WrongForm_IsCountedAndChangesNothing(string fault)
    {
        string good = Encoding.UTF8.GetString(bytes: Hello(own: Version(release: "0.1.0", digit: 'b')));
        ProtocolHead.Read(bytes: Encoding.UTF8.GetBytes(s: good)).Kind.ShouldBe(expected: "hello");
        string content = Version(release: "0", digit: 'b').Content;
        string bad = fault switch
        {
            "first" => good.Replace(oldValue: "ProtocolVersion", newValue: "Protocol",
                    comparisonType: StringComparison.Ordinal),
            "order" => "{\"Release\":\"0.1.0\"," + good[1..],
            "number" => "{\"ProtocolVersion\":0" + good[good.IndexOf(value: ',')..],
            "release" => good.Replace(oldValue: "0.1.0", newValue: new string(c: '1', count: 33),
                    comparisonType: StringComparison.Ordinal),
            "letters" => good.Replace(oldValue: "0.1.0", newValue: "0.1.\u00e9",
                    comparisonType: StringComparison.Ordinal),
            "content" => good.Replace(oldValue: content, newValue: content[1..],
                    comparisonType: StringComparison.Ordinal),
            "kind" => good.Replace(oldValue: "hello", newValue: "", comparisonType: StringComparison.Ordinal),
            _ => good[..60],
        };
        byte[] bytes = Encoding.UTF8.GetBytes(s: bad);
        Should.Throw<InvalidDataException>(actual: () => ProtocolHead.Read(bytes: bytes)).Message
                .ShouldBe(expected: "WIRE_HEAD");
        var port = new FoundationHarnessConnection();
        var host = new FoundationCoordinator(playerId: "host", label: "Host", connection: port);
        host.Start(host: true);
        port.Raw(sender: 2, payload: bytes);
        host.Update(elapsedMilliseconds: 0);
        (host.RejectedPackets, host.AdmissionHistoryCount).ShouldBe(expected: (1, 0));
        port.Sent.ShouldNotContain(elementPredicate: row => row.Peer == 2);
        host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 1);

        FoundationCoordinator guest = Joining(own: PeerVersion.Unknown,
                port: out FoundationHarnessConnection guestPort);
        guestPort.Raw(sender: 1, payload: bytes);
        guest.Update(elapsedMilliseconds: 0);
        (guest.RejectedPackets, guest.Closed, guest.End.Reason).ShouldBe(expected: (1, false, SessionReason.None));
    }

    /// <summary>
    /// A stranger with another game cannot disturb a session that already runs: only his greeting gets an answer, and
    /// a guest inside leaves for no such message.
    /// </summary>
    [Fact]
    public void OtherVersion_BesideAGreeting_IsOnlyCounted()
    {
        PeerVersion other = Version(release: "9", digit: 'a');
        var port = new FoundationHarnessConnection();
        var host = new FoundationCoordinator(playerId: "host", label: "Host", connection: port);
        host.Start(host: true);
        foreach (string kind in new[] { "action", "bye", "a-kind-of-tomorrow" })
        {
            port.Raw(sender: 2, payload: ProtocolHead.Write(own: other, envelope: new FoundationEnvelope(kind: kind)));
        }

        host.Update(elapsedMilliseconds: 0);
        host.RejectedPackets.ShouldBe(expected: 3);
        port.Sent.ShouldNotContain(elementPredicate: row => row.Peer == 2);

        FoundationCoordinator guest = Joining(own: PeerVersion.Unknown,
                port: out FoundationHarnessConnection guestPort);
        var session = new FoundationSession(sessionId: "s", playerId: "host", actorId: "a1", secret: "s");
        session.AddParticipant(bindingId: "b2", playerId: "guest", actorId: "a2", label: "Guest").ShouldBeTrue();
        guestPort.Enqueue(sender: 1, envelope: new FoundationEnvelope(kind: "baseline", sessionId: "s",
                playerId: "guest", actorId: "a2", bindingId: "b2", revision: session.Snapshot.Revision,
                snapshot: session.Snapshot, attemptId: guestPort.Sent[0].Envelope.AttemptId, sessionName: "Run",
                entry: "assigned"));
        guest.Update(elapsedMilliseconds: 0);
        guestPort.Raw(sender: 1, payload: ProtocolHead.Write(own: other, envelope: new FoundationEnvelope(
                kind: "reject", reason: "closed")));
        guest.Update(elapsedMilliseconds: 0);
        (guest.RejectedPackets, guest.Closed, guest.End.Reason).ShouldBe(expected: (1, false, SessionReason.None));
    }

    /// <summary>
    /// A refusal names one of five words. Every other word, a refusal without one, a text beside it and a word in
    /// another message make it an invalid message, which a joining guest counts and does not follow.
    /// </summary>
    [Fact]
    public void Reject_CodeWord_IsOneOfFive()
    {
        (string word, SessionReason reason)[] words =
        [
            ("full", SessionReason.Full), ("ended", SessionReason.Ended), ("connected", SessionReason.Connected),
            ("closed", SessionReason.Closed), ("gone", SessionReason.Gone),
        ];
        foreach ((string word, SessionReason reason) in words)
        {
            FoundationCoordinator guest = Joining(own: PeerVersion.Unknown, port: out FoundationHarnessConnection port);
            port.Enqueue(sender: 1, envelope: new FoundationEnvelope(kind: "reject", reason: word));
            guest.Update(elapsedMilliseconds: 0);
            (guest.End, guest.Closed).ShouldBe(expected: (new SessionRefusal(reason: reason), true));
        }

        FoundationEnvelope[] wrong =
        [
            new(kind: "reject"), new(kind: "reject", reason: "Full"), new(kind: "reject", reason: "content"),
            new(kind: "reject", reason: "full", label: "C:/saves"), new(kind: "bye", reason: "full"),
        ];
        FoundationCoordinator waiting = Joining(own: PeerVersion.Unknown, port: out FoundationHarnessConnection open);
        foreach (FoundationEnvelope envelope in wrong)
        {
            open.Enqueue(sender: 1, envelope: envelope);
        }

        waiting.Update(elapsedMilliseconds: 0);
        (waiting.RejectedPackets, waiting.Closed, waiting.End.Reason).ShouldBe(
                expected: (5, false, SessionReason.None));
    }

    /// <summary>
    /// Every reason has its own text, and none names a place on a disk (N-02). The two versions show both numbers, and
    /// a join that ran out of time names the limit of this computer.
    /// </summary>
    [Fact]
    public void Reason_EveryValue_HasItsText()
    {
        SessionReason[] reasons = [.. Enum.GetValues<SessionReason>().Where(
                predicate: reason => reason is not SessionReason.None)];
        reasons.Length.ShouldBe(expected: 13);
        string[] texts = [.. reasons.Select(selector: reason => Say(refusal: new SessionRefusal(reason: reason,
                hostProtocol: 12, hostRelease: "1.4.0"), seconds: 30))];
        texts.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 13);
        texts.ShouldAllBe(elementPredicate: text => text.Length > 10 && !text.Contains(value: '/')
                && !text.Contains(value: '\\'));
        Say(refusal: SessionRefusal.None, seconds: 30).ShouldBeEmpty();
        Say(refusal: new SessionRefusal(reason: SessionReason.Protocol, hostProtocol: 12), seconds: 30).ShouldBe(
                expected: "The host has network version 12, you have " + FoundationProtocol.Version
                        + ". Use the same game build as the host.");
        Say(refusal: new SessionRefusal(reason: SessionReason.Release, hostRelease: "1.4.0"), seconds: 30).ShouldBe(
                expected: "The host has game release 1.4.0, you have 0.1.0. Use the same game build as the host.");
        var late = new SessionRefusal(reason: SessionReason.Timeout);
        Say(refusal: late, seconds: 45).ShouldBe(
                expected: "The host did not answer within 45 seconds. Check the address and try again.");
        Say(refusal: late, seconds: 1).ShouldBe(
                expected: "The host did not answer within 1 second. Check the address and try again.");
    }

    /// <summary>The longest release has its place in every part of a view, so no part grows over its limit.</summary>
    [Fact]
    public void EncodeView_LongestRelease_KeepsEveryPartInItsLimit()
    {
        PeerVersion own = Version(release: new string(c: 'r', count: PeerVersion.MaximumReleaseLength), digit: 'b');
        JsonElement row = JsonSerializer.SerializeToElement(value: new { });
        ImmutableArray<byte[]> parts = FoundationProtocol.EncodeView(rows: [.. Enumerable.Repeat(element: row,
                count: 40_000)], envelope: frame => new FoundationEnvelope(kind: "view-part", game: frame),
                template: new FoundationRunFrame(), maximumRows: 40_000, own: own);
        parts.Length.ShouldBeGreaterThan(expected: 3);
        const int Limit = FoundationProtocol.MaximumBytes - FoundationProtocol.NativeHeaderBytes;
        parts.ShouldAllBe(elementPredicate: part => part.Length <= Limit);
        parts[0].Length.ShouldBeGreaterThan(expected: Limit - 16);
        parts.ShouldAllBe(elementPredicate: part => ProtocolHead.Read(bytes: part).Version == own);
    }

    /// <summary>A roster and the guest wire accept actors at the travel limit and reject one subunit beyond.</summary>
    [Fact]
    public void Roster_TravelLimitEdges_AcceptOnlyInside()
    {
        foreach (long edge in new[] { -RunWorld.TravelLimitSubunits, RunWorld.TravelLimitSubunits })
        {
            EdgeRoster(position: edge).Participants[0].Actor.PositionSubunits.ShouldBe(expected: edge);
            long beyond = edge + Math.Sign(value: edge);
            Should.Throw<InvalidDataException>(actual: () => EdgeRoster(position: beyond))
                    .Message.ShouldBe(expected: "FOUNDATION_PARTICIPANT");
        }

        var port = new FoundationHarnessConnection();
        var guest = new FoundationCoordinator(playerId: "guest", label: "Guest", connection: port);
        guest.Join(address: "test", port: 24680);
        guest.Update(elapsedMilliseconds: 0);
        string attempt = port.Sent.Single().Envelope.AttemptId;
        var session = new FoundationSession(sessionId: "s", playerId: "host", actorId: "a1", secret: "s");
        session.AddParticipant(bindingId: "b2", playerId: "guest", actorId: "a2", label: "Guest").ShouldBeTrue();
        port.Enqueue(sender: 1, envelope: new FoundationEnvelope(kind: "baseline", sessionId: "s",
                playerId: "guest", actorId: "a2", bindingId: "b2", revision: session.Snapshot.Revision,
                snapshot: session.Snapshot, attemptId: attempt, sessionName: "Run", entry: "assigned"));
        guest.Update(elapsedMilliseconds: 0);
        session.MarkReady(bindingId: "b2").ShouldBeTrue();
        var state = new FoundationEnvelope(kind: "state", sessionId: "s", revision: session.Snapshot.Revision,
                snapshot: session.Snapshot, attemptId: attempt);
        string json = Encoding.UTF8.GetString(bytes: FoundationProtocol.Encode(envelope: state));
        string edgeJson = json.Replace(oldValue: "-8000", newValue: RunWorld.TravelLimitSubunits.ToString(
                provider: CultureInfo.InvariantCulture), comparisonType: StringComparison.Ordinal);
        port.Raw(sender: 1, payload: Encoding.UTF8.GetBytes(s: edgeJson));
        guest.Update(elapsedMilliseconds: 0);
        guest.Ready.ShouldBeTrue();
        guest.Snapshot.ShouldNotBeNull().Participants.All(predicate: participant =>
                participant.Actor.PositionSubunits == RunWorld.TravelLimitSubunits).ShouldBeTrue();
    }

    private static PeerVersion Version(string release, char digit)
    {
        return new PeerVersion
        {
            Protocol = FoundationProtocol.Version,
            Release = release,
            Content = new string(c: digit, count: PeerVersion.ContentLength),
        };
    }

    private static string Say(SessionRefusal refusal, int seconds)
    {
        return FoundationCopy.Reason(refusal: refusal, copy: CampClockTests.Copy(), own: Version(release: "0.1.0",
                digit: 'b'), joinSeconds: seconds);
    }

    private static byte[] Hello(PeerVersion own)
    {
        return FoundationProtocol.Encode(envelope: new FoundationEnvelope(kind: "hello", playerId: "guest",
                label: "Guest", attemptId: "attempt"), own: own);
    }

    private static FoundationCoordinator Joining(PeerVersion own, out FoundationHarnessConnection port)
    {
        port = new FoundationHarnessConnection();
        var guest = new FoundationCoordinator(playerId: "guest", label: "Guest", connection: port, own: own);
        guest.Join(address: "test", port: 24680);
        guest.Update(elapsedMilliseconds: 0);
        return guest;
    }

    private static void CheckActorTime()
    {
        foreach (string sessionId in new[] { "clock-session", "fresh-session" })
        {
            var clock = new FoundationScenarioClock();
            var port = new FoundationHarnessConnection();
            var guest = new FoundationCoordinator(playerId: "guest", label: "Guest", connection: port,
                    nowMilliseconds: () => clock.Now);
            guest.Join(address: "test", port: 24680);
            guest.Update(elapsedMilliseconds: 0);
            string attempt = port.Sent.Single().Envelope.AttemptId;
            long initial = sessionId is "fresh-session" ? 0 : long.MaxValue - 1;
            FoundationSnapshot baseline = TimedSnapshot(sessionId: sessionId, revision: 0, host: initial,
                    local: initial, ready: false);
            var first = new FoundationEnvelope(kind: "baseline", sessionId: sessionId,
                    playerId: "guest", actorId: "a2", bindingId: "b2", revision: 0, snapshot: baseline,
                    attemptId: attempt, sessionName: "Run", entry: "assigned");
            ImmutableArray<FoundationEnvelope> rules = DocumentPartsTests.Crafted(baseline: first);
            port.Enqueue(sender: 1, envelope: first);
            foreach (FoundationEnvelope part in rules[..^1])
            {
                port.Enqueue(sender: 1, envelope: part);
            }

            guest.Update(elapsedMilliseconds: 0);
            guest.InstalledRevision.ShouldBe(expected: 0);
            guest.Ready.ShouldBeFalse();
            port.Sent.Count(predicate: row => row.Envelope.Kind is "ack").ShouldBe(expected: 0);
            port.Enqueue(sender: 1, envelope: rules[^1]);
            guest.Update(elapsedMilliseconds: 0);
            guest.Ready.ShouldBeFalse();
            port.Sent.Count(predicate: row => row.Envelope.Kind is "ack").ShouldBe(expected: 1);
            if (initial > 0)
            {
                RejectTime(guest: guest, port: port, attempt: attempt, host: 0, local: initial);
            }

            PublishTime(guest: guest, port: port, attempt: attempt, snapshot: TimedSnapshot(sessionId: sessionId,
                    revision: 1, host: long.MaxValue, local: long.MaxValue, ready: true));
            guest.Ready.ShouldBeTrue();
            guest.Snapshot.ShouldNotBeNull().Revision.ShouldBe(expected: 1);
            RejectTime(guest: guest, port: port, attempt: attempt, host: 0, local: long.MaxValue);
            RejectTime(guest: guest, port: port, attempt: attempt, host: long.MaxValue, local: 0);
            PublishTime(guest: guest, port: port, attempt: attempt, snapshot: TimedSnapshot(sessionId: sessionId,
                    revision: 2, host: long.MaxValue, local: long.MaxValue, ready: true));
            guest.Snapshot.ShouldNotBeNull().Revision.ShouldBe(expected: 2);
            PublishTime(guest: guest, port: port, attempt: attempt, snapshot: TimedSnapshot(sessionId: sessionId,
                    revision: 3, host: 0, local: long.MaxValue, ready: true, hostActor: "replacement"));
            guest.Snapshot.ShouldNotBeNull().Participants[0].Actor.ActorId.ShouldBe(expected: "replacement");
            clock.Now = 9999;
            RejectTime(guest: guest, port: port, attempt: attempt, host: 0, local: 0);
            clock.Now = 10000;
            guest.Update(elapsedMilliseconds: 0);
            guest.End.Reason.ShouldBe(expected: SessionReason.HostLost);
            guest.Snapshot.ShouldBeNull();
        }
    }

    private static void RejectTime(FoundationCoordinator guest, FoundationHarnessConnection port, string attempt,
            long host, long local)
    {
        FoundationSnapshot before = guest.Snapshot ?? throw new InvalidOperationException(message: "BASELINE");
        long installed = guest.InstalledRevision;
        bool ready = guest.Ready;
        int replies = port.Sent.Count;
        long rejected = guest.RejectedPackets;
        PublishTime(guest: guest, port: port, attempt: attempt, snapshot: TimedSnapshot(sessionId: before.SessionId,
                revision: 100, host: host, local: local, ready: true,
                hostActor: before.Participants[0].Actor.ActorId));
        guest.Snapshot.ShouldBeSameAs(expected: before);
        guest.Snapshot.ShouldNotBeNull().Revision.ShouldBe(expected: before.Revision);
        guest.InstalledRevision.ShouldBe(expected: installed);
        guest.Ready.ShouldBe(expected: ready);
        port.Sent.Count.ShouldBe(expected: replies);
        guest.RejectedPackets.ShouldBe(expected: rejected + 1);
    }

    private static void PublishTime(FoundationCoordinator guest, FoundationHarnessConnection port, string attempt,
            FoundationSnapshot snapshot)
    {
        port.Enqueue(sender: 1, envelope: new FoundationEnvelope(kind: "state", sessionId: snapshot.SessionId,
                revision: snapshot.Revision, snapshot: snapshot, attemptId: attempt));
        guest.Update(elapsedMilliseconds: 0);
    }

    private static FoundationSnapshot TimedSnapshot(string sessionId, long revision, long host, long local,
            bool ready, string hostActor = "a1")
    {
        return new FoundationSnapshot(sessionId: sessionId, revision: revision, participants:
                [new FoundationParticipantState(bindingId: "local", label: "Host", slot: 1, ready: true,
                        actor: new FoundationActorState(sessionId: sessionId, playerId: "host", actorId: hostActor,
                                positionSubunits: 1000, facing: 1, elapsedMilliseconds: host)),
                    new FoundationParticipantState(bindingId: "b2", label: "Guest", slot: 2, ready: ready,
                            actor: new FoundationActorState(sessionId: sessionId, playerId: "guest", actorId: "a2",
                                    positionSubunits: 1000, facing: 1, elapsedMilliseconds: local))]);
    }

    private static void CheckOpaqueActors()
    {
        string[] ids = ["a", "a/../../Menu", "a:b", "a/b", "a?b", "..", "é", "e\u0301"];
        ids.Select(selector: FoundationActorNode.Name).Distinct(comparer: StringComparer.Ordinal).Count()
                .ShouldBe(expected: ids.Length);
        foreach (string id in ids)
        {
            var session = new FoundationSession(sessionId: "s", playerId: "host", actorId: "host-actor", secret: "s");
            session.AddParticipant(bindingId: "guest", playerId: "guest", actorId: id, label: "Guest").ShouldBeTrue();
            var state = new FoundationEnvelope(kind: "state", sessionId: "s", revision: session.Snapshot.Revision,
                    snapshot: session.Snapshot);
            FoundationProtocol.Decode(bytes: FoundationProtocol.Encode(envelope: state)).Snapshot.ShouldNotBeNull()
                    .Participants[1].Actor.ActorId.ShouldBe(expected: id);
            FoundationActorNode.Name(actorId: id).Skip(count: 6).All(predicate: character =>
                    character is >= '0' and <= '9' or >= 'A' and <= 'F').ShouldBeTrue();
        }
    }

    /// <summary>
    /// Each broken document comes from a state that is newer than the installed one, so only its own fault can stop it.
    /// It is refused once, with the event of its kind, and the installed roster stays. A state that the guest has
    /// already, and one of another session, are whole and are refused too. At the end the good newer state installs.
    /// </summary>
    private static void CheckBrokenStates(FoundationHarnessConnection port, FoundationCoordinator guest,
            FoundationEnvelope state, FoundationEnvelope older)
    {
        FoundationSnapshot before = guest.Snapshot.ShouldNotBeNull();
        string good = Newer(state: state, session: before.SessionId, revision: before.Revision + 1);
        foreach ((string name, string text) in InvalidDocuments(json: good))
        {
            StringComparer.Ordinal.Equals(x: text, y: good).ShouldBeFalse(customMessage: name);
            Refuse(port: port, guest: guest, text: text, told: name is "version" ? "other-version" : "invalid",
                    name: name);
        }

        foreach (FoundationEnvelope known in new[] { older, state })
        {
            Refuse(port: port, guest: guest, text: Encoding.UTF8.GetString(bytes: FoundationProtocol.Encode(
                    envelope: known)), told: null, name: known.Kind);
        }

        Refuse(port: port, guest: guest, text: Newer(state: state, session: "other", revision: before.Revision + 1),
                told: null, name: "another session");
        port.Raw(sender: 1, payload: Encoding.UTF8.GetBytes(s: good));
        guest.Update(elapsedMilliseconds: 0);
        guest.Snapshot.ShouldNotBeNull().Revision.ShouldBe(expected: before.Revision + 1);
    }

    private static string Newer(FoundationEnvelope state, string session, long revision)
    {
        var next = new FoundationSnapshot(sessionId: session, revision: revision,
                participants: state.Snapshot.ShouldNotBeNull().Participants.Select(selector: row =>
                        new FoundationParticipantState(bindingId: row.BindingId, label: row.Label, slot: row.Slot,
                                ready: row.Ready, actor: new FoundationActorState(sessionId: session,
                                        playerId: row.Actor.PlayerId, actorId: row.Actor.ActorId,
                                        positionSubunits: row.Actor.PositionSubunits, facing: row.Actor.Facing,
                                        elapsedMilliseconds: row.Actor.ElapsedMilliseconds))));
        return Encoding.UTF8.GetString(bytes: FoundationProtocol.Encode(envelope: new FoundationEnvelope(kind: "state",
                sessionId: session, revision: revision, snapshot: next, attemptId: state.AttemptId)));
    }

    /// <summary>Gives one message to the guest and expects that it is counted once and changes nothing.</summary>
    private static void Refuse(FoundationHarnessConnection port, FoundationCoordinator guest, string text,
            string? told, string name)
    {
        FoundationSnapshot? before = guest.Snapshot;
        long rejected = guest.RejectedPackets;
        int events = guest.Events.Count;
        port.Raw(sender: 1, payload: Encoding.UTF8.GetBytes(s: text));
        guest.Update(elapsedMilliseconds: 0);
        guest.Snapshot.ShouldBeSameAs(expected: before, customMessage: name);
        guest.RejectedPackets.ShouldBe(expected: rejected + 1, customMessage: name);
        string.Join(separator: ' ', values: guest.Events.Skip(count: events)).ShouldBe(
                expected: told is null ? "" : "packet-rejected:" + told, customMessage: name);
    }

    private static (string name, string text)[] InvalidDocuments(string json)
    {
        JsonNode root = JsonNode.Parse(json: json) ?? throw new InvalidOperationException(message: "JSON_ROOT");
        JsonNode duplicate = root.DeepClone();
        JsonNode roster = duplicate["Snapshot"]?["Participants"]
                ?? throw new InvalidOperationException(message: "JSON_ROSTER");
        roster[1] = roster[0]?.DeepClone();
        string duplicatePlayer = DuplicateField(json: json, field: "PlayerId");
        string duplicateActor = DuplicateField(json: json, field: "ActorId");
        JsonNode missingHost = root.DeepClone();
        (missingHost["Snapshot"]?["Participants"] as JsonArray)?.RemoveAt(index: 0);
        JsonNode outer = root.DeepClone();
        outer["Revision"] = root["Revision"].ShouldNotBeNull().GetValue<long>() + 1;
        string version = "\"ProtocolVersion\":" + FoundationProtocol.Version;
        return
        [
            ("cut", json[..^1]), ("too long", new string(c: ' ', count: 32769)),
            ("participant twice", duplicate.ToJsonString()), ("player twice", duplicatePlayer),
            ("actor twice", duplicateActor), ("no host", missingHost.ToJsonString()),
            ("content", Swap(json: json, right: "foundation.fixture.v1", wrong: "other")),
            ("no number", Swap(json: json, right: "-8000", wrong: "NaN")),
            ("right of the world", Swap(json: json, right: "-8000", wrong: Beyond(sign: 1))),
            ("left of the world", Swap(json: json, right: "-8000", wrong: Beyond(sign: -1))),
            ("version", Swap(json: json, right: version, wrong: "\"ProtocolVersion\":"
                    + (FoundationProtocol.Version - 1))),
            ("extra field", Swap(json: json, right: "\"Kind\":\"state\"", wrong: "\"Kind\":\"state\",\"extra\":0")),
            ("two sessions", root.ToJsonString().Replace(oldValue: "\"SessionId\":\"s\",\"Revision\"",
                    newValue: "\"SessionId\":\"other\",\"Revision\"", comparisonType: StringComparison.Ordinal)),
            ("two revisions", outer.ToJsonString()),
            ("deep", "{\"nested\":" + new string(c: '[', count: 20) + "0" + new string(c: ']', count: 20) + "}"),
        ];
    }

    private static string Swap(string json, string right, string wrong)
    {
        return json.Replace(oldValue: right, newValue: wrong, comparisonType: StringComparison.Ordinal);
    }

    private static FoundationSnapshot EdgeRoster(long position)
    {
        return new FoundationSnapshot(sessionId: "s", revision: 0, participants:
                [new FoundationParticipantState(bindingId: "local", label: "Host", slot: 1, ready: true,
                        actor: new FoundationActorState(sessionId: "s", playerId: "host", actorId: "a1",
                                positionSubunits: position, facing: 1, elapsedMilliseconds: 0))]);
    }

    private static string Beyond(int sign)
    {
        return (sign * (RunWorld.TravelLimitSubunits + 1)).ToString(provider: CultureInfo.InvariantCulture);
    }

    private static string DuplicateField(string json, string field)
    {
        JsonNode root = JsonNode.Parse(json: json) ?? throw new InvalidOperationException(message: "JSON_ROOT");
        JsonNode roster = root["Snapshot"]?["Participants"]
                ?? throw new InvalidOperationException(message: "JSON_ROSTER");
        JsonNode actor = roster[1]?["Actor"] ?? throw new InvalidOperationException(message: "JSON_ACTOR");
        actor[field] = roster[0]?["Actor"]?[field]?.DeepClone();
        return root.ToJsonString();
    }
}
