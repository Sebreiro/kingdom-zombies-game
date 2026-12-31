using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Setup;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Closes acceptance and projections before releasing a coordinator lifetime.</summary>
[Trait("Tier", "1")]
public sealed class FoundationLanLifecycleTests
{
    /// <summary>Repeated closure cannot retain a projection or close native ownership more than once.</summary>
    [Fact]
    public void Lifetime_CleanupAndDeadline_RespectBoundaries()
    {
        var port = new FoundationHarnessConnection();
        var host = new FoundationCoordinator(playerId: "host", label: "Host", connection: port);
        host.Start(host: true);
        host.Close();
        host.Snapshot.ShouldBeNull();
        host.Close();
        port.CloseCount.ShouldBe(expected: 1);
        host.Submit(direction: 1).ShouldBeFalse();
        CheckPendingDeadlines();
        CheckReadyDeadlines();
        CheckBoundaryResponses();
        CheckReplacement();
        CheckClosedCallbacks();
        CheckEndDrain();
        CheckGuestDrain();
        CheckPendingBaselineDeadline();
        CheckCancelAndOutcome();
        ProofProtocol.Record(id: "core.lifecycle", diagnostic: "30000_10000_TRIPLETS_RESPONSE_FIRST_LIFETIME_FENCES");
    }

    /// <summary>
    /// A lost connection uses the configured response deadline. The same holds when its number belongs to a new
    /// connection that has not said anything yet: the survivor waits for its player and stands still.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("second")]
    public void Lifetime_ProviderDisconnect_PreservesExactResponseDeadline(string connection)
    {
        (FoundationCoordinator host, FoundationHarnessConnection port, FoundationEnvelope baseline,
                FoundationScenarioClock clock) = Pending();
        port.Enqueue(sender: 2, envelope: Reply(kind: "ack", baseline: baseline));
        host.Update(elapsedMilliseconds: 0);
        (string survivorId, long generation, _) = host.ReadBoundRunControl(sender: 2)
                ?? throw new InvalidOperationException(message: "GUEST_CONTROL");
        (string status, _, _) = host.DispatchBoundRunAction(sender: 2, key: (survivorId, generation, 1),
                kind: "move", request: JsonSerializer.SerializeToElement(value: new
                {
                    Direction = 1,
                    Sprint = false,
                    Jump = false,
                }));
        status.ShouldBe(expected: "Accepted");
        host.Update(elapsedMilliseconds: 100);
        long moved = host.Snapshot.ShouldNotBeNull().Participants[1].Actor.PositionSubunits;
        moved.ShouldBe(expected: -7700);
        port.PeerGenerations[2] = connection;
        clock.Now = 9999;
        host.Update(elapsedMilliseconds: 25);
        host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 2);
        host.Snapshot.ShouldNotBeNull().Participants[1].Actor.PositionSubunits.ShouldBe(expected: moved);
        clock.Now = 10000;
        host.Update(elapsedMilliseconds: 0);
        host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 1);
        host.Events.ShouldContain(elementPredicate: value => value.EndsWith(value: ":response-timeout",
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>
    /// A host leaves with one guest. The guest stays until the file is complete. Then it gets the goodbye and reads
    /// that the host ended the session, never that the connection was lost.
    /// </summary>
    [Fact]
    public void HostLeaves_AfterItsSave_TellsTheGuest()
    {
        using var subject = new RunExitRoom();
        FoundationCoordinator guest = subject.Room.Join(sender: 2);
        subject.Exit.Ask(target: ExitTarget.Quit, saves: true);
        Play(subject: subject, guest: guest, frames: 5);
        (guest.Ready, subject.Closed.Count, subject.Saves.Names().Length).ShouldBe(expected: (true, 0, 0));
        subject.Room.HostPort.Sent.Clear();
        subject.Frame(elapsed: 16, works: true);
        subject.Saves.Names().ShouldBe(expected: ["00000001-exit.kzsave"]);
        subject.Closed.Count.ShouldBe(expected: 1);
        subject.Room.HostPort.Sent.Last().Envelope.Kind.ShouldBe(expected: "end");
        subject.Room.HostPort.CloseCount.ShouldBe(expected: 0, customMessage: "the goodbye goes out first");
        subject.Arrived.ShouldBeEmpty();
        subject.Room.Send(sender: 2, guest: guest);
        guest.Finished.ShouldBeTrue();
        guest.End.Reason.ShouldBe(expected: SessionReason.HostEnded);
        subject.Room.GuestPort(sender: 2).WireSent.ForEach(action: packet => subject.Room.HostPort.Raw(sender: 2,
                payload: packet.Payload));
        subject.Frame(elapsed: 16);
        subject.Room.HostPort.CloseCount.ShouldBe(expected: 1);
        subject.Arrived.ShouldBe(expected: [ExitTarget.Quit]);
    }

    /// <summary>
    /// The exit save of a host fails and is tried again. All that time the guest plays on. No message of the host, then
    /// or after Leave without saving, says anything about a save, its folder or its reason (N-02).
    /// </summary>
    [Fact]
    public void FailedExitSave_KeepsTheGuest()
    {
        using var subject = new RunExitRoom();
        FoundationCoordinator guest = subject.Room.Join(sender: 2);
        Play(subject: subject, guest: guest, frames: 2);
        subject.Saves.Fail(error: new System.IO.IOException(message: "injected at " + subject.Saves.Folder));
        subject.Room.HostPort.Sent.Clear();
        subject.Exit.Ask(target: ExitTarget.Menu, saves: true);
        for (int attempt = 0; attempt < 3; attempt++)
        {
            long before = Clock(guest: guest);
            Play(subject: subject, guest: guest, frames: 10);
            subject.Frame(elapsed: 100, works: true);
            subject.Exit.State.ShouldBe(expected: ExitState.Failed);
            Play(subject: subject, guest: guest, frames: 10);
            guest.Ready.ShouldBeTrue();
            (Clock(guest: guest) - before).ShouldBeGreaterThanOrEqualTo(expected: 2000);
            if (attempt < 2)
            {
                subject.Exit.Retry();
            }
        }

        subject.Closed.ShouldBeEmpty();
        subject.Exit.LeaveUnsaved();
        subject.Room.Send(sender: 2, guest: guest);
        guest.End.Reason.ShouldBe(expected: SessionReason.HostEnded);
        string[] sent = [.. subject.Room.HostPort.Sent.Select(selector: packet =>
                JsonSerializer.Serialize(value: packet.Envelope))];
        sent.Length.ShouldBeGreaterThan(expected: 10);
        string[] secrets = [.. Enum.GetValues<SaveReason>().Select(selector: reason => RunExitText(reason: reason)),
            "kzsave", "injected", System.IO.Path.GetFileName(path: subject.Saves.Folder), subject.Run.RunId];
        foreach (string secret in secrets)
        {
            sent.ShouldAllBe(elementPredicate: text => !text.Contains(value: secret,
                    comparisonType: StringComparison.OrdinalIgnoreCase));
        }

        subject.Saves.Names().ShouldBeEmpty();
    }

    /// <summary>
    /// A guest closes its window. The host gets the goodbye before the connection ends, so the others read that the
    /// guest left. The game of the guest ends at most 250 ms later and saves nothing.
    /// </summary>
    [Fact]
    public void GuestQuits_SaysGoodbyeFirst()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator? current = room.Join(sender: 2);
        FoundationCoordinator? closing = null;
        var runtime = new FoundationRuntimeState();
        System.Collections.Generic.List<ExitTarget> arrived = [];
        var exit = new RunExit(save: _ => throw new InvalidOperationException(message: "a guest saves nothing"),
                close: () => runtime.Retire(current: ref current, closing: ref closing),
                closed: () => runtime.Settled(closing: closing), arrive: arrived.Add);
        exit.Ask(target: ExitTarget.Quit, saves: false);
        room.GuestPort(sender: 2).Sent.Last().Envelope.Kind.ShouldBe(expected: "bye");
        room.Receive(sender: 2);
        room.GuestPort(sender: 2).CloseCount.ShouldBe(expected: 0);
        room.Host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 1);
        room.Host.Events.Last(predicate: value => value.StartsWith(value: "departed:",
                comparisonType: StringComparison.Ordinal)).ShouldEndWith(expected: ":left");
        foreach (long wait in new long[] { 249, 1 })
        {
            arrived.ShouldBeEmpty();
            room.Time += wait;
            closing.ShouldNotBeNull().Update(elapsedMilliseconds: 0);
            exit.Step();
        }

        arrived.ShouldBe(expected: [ExitTarget.Quit]);
        room.GuestPort(sender: 2).CloseCount.ShouldBe(expected: 1);
    }

    /// <summary>
    /// A host leaves to the menu while its guest does not answer, starts a second run alone and closes the window. The
    /// second run gets its own exit save, and the game ends only when both sessions are closed.
    /// </summary>
    [Fact]
    public void SecondRun_WhileTheFirstStillCloses_IsSavedToo()
    {
        const string Second = "fedcba9876543210fedcba9876543210";
        using var subject = new RunExitRoom();
        _ = subject.Room.Join(sender: 2);
        subject.Exit.Ask(target: ExitTarget.Menu, saves: true);
        subject.Frame(elapsed: 16, works: true);
        subject.Arrived.ShouldBe(expected: [ExitTarget.Menu]);
        long left = subject.Closed.Single();
        subject.Settled.ShouldBeFalse();
        subject.StartAlone(runId: Second);
        subject.Frame(elapsed: 100);
        subject.Exit.Ask(target: ExitTarget.Quit, saves: true);
        subject.Frame(elapsed: 100);
        subject.Exit.State.ShouldBe(expected: ExitState.Saving);
        subject.Frame(elapsed: 100, works: true);
        (subject.Closed.Count, subject.Exit.State, subject.Settled).ShouldBe(expected: (2, ExitState.Leaving, false));
        subject.Saves.Store.List().Runs.Select(selector: run => (run.RunId, run.Saves.Single().Kind)).ShouldBe(
                expected: [(SaveStoreTests.RunId, SaveKind.Exit), (Second, SaveKind.Exit)], ignoreOrder: true);
        subject.Frame(elapsed: left + 1499 - subject.Room.Time);
        (subject.Settled, subject.Arrived.Count).ShouldBe(expected: (false, 1));
        subject.Frame(elapsed: 1);
        subject.Settled.ShouldBeTrue();
        subject.Arrived.ShouldBe(expected: [ExitTarget.Menu, ExitTarget.Quit]);
    }

    /// <summary>
    /// The limits of the session file replace the delivered ones on both sides. A silent side is lost at 3 s, and an
    /// attempt to join ends at 5 s, also in the memory of the host about refused attempts.
    /// </summary>
    [Fact]
    public void Limits_ShorterThanDelivered_EndAtTheirMoment()
    {
        foreach (long now in new long[] { 2999, 3000 })
        {
            (FoundationCoordinator guest, _, FoundationScenarioClock guestClock, _) = ReadyGuest();
            (guest.Lifetime.LossMilliseconds, guest.Lifetime.JoinMilliseconds) = (3000, 5000);
            guestClock.Now = now;
            guest.Update(elapsedMilliseconds: 0);
            (guest.Finished, guest.End.Reason).ShouldBe(expected: now >= 3000 ? (true, SessionReason.HostLost)
                    : (false, SessionReason.None));
            (FoundationCoordinator host, FoundationHarnessConnection port, FoundationEnvelope baseline,
                    FoundationScenarioClock clock) = Pending();
            (host.Lifetime.LossMilliseconds, host.Lifetime.JoinMilliseconds) = (3000, 5000);
            port.Enqueue(sender: 2, envelope: Reply(kind: "ack", baseline: baseline));
            host.Update(elapsedMilliseconds: 0);
            clock.Now = now;
            host.Update(elapsedMilliseconds: 0);
            host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: now >= 3000 ? 1 : 2);
        }

        foreach (long now in new long[] { 4999, 5000 })
        {
            (FoundationCoordinator host, _, _, FoundationScenarioClock clock) = Pending();
            host.Lifetime.JoinMilliseconds = 5000;
            clock.Now = now;
            host.Update(elapsedMilliseconds: 0);
            host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: now >= 5000 ? 1 : 2);
            host.Admission.Admissions[key: 2].Expired.ShouldBe(expected: now >= 5000);
        }
    }

    /// <summary>
    /// A join has three steps, in this order. After the last one the guest plays, and none of the steps comes back,
    /// also when its connection is gone.
    /// </summary>
    [Fact]
    public void Stage_NormalJoin_GoesForward()
    {
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 2);
        FoundationCoordinator guest = room.Knock(sender: 2);
        Follow(room: room, sender: 2).ShouldBe(expected: [JoinStage.Connecting, JoinStage.Receiving, JoinStage.Ready,
            JoinStage.None]);
        guest.LocalRunControl.ShouldNotBeNull().survivorId.ShouldNotBeEmpty();
        room.GuestPort(sender: 2).Close();
        guest.Update(elapsedMilliseconds: 0);
        (guest.Finished, guest.Stage, room.Host.Stage).ShouldBe(expected: (false, JoinStage.None, JoinStage.None));
    }

    /// <summary>A baseline that comes again changes nothing, also between the files of the host.</summary>
    [Fact]
    public void Stage_BaselineComesTwice_StaysReceiving()
    {
        using var room = new RulesRoom(rules: RunDocuments.Embedded);
        room.Guest.Stage.ShouldBe(expected: JoinStage.Connecting);
        room.Give(messages: room.Baseline);
        room.Guest.Stage.ShouldBe(expected: JoinStage.Receiving);
        room.Give(messages: [room.Baseline, room.Parts()[index: 0], room.Baseline]);
        (room.Guest.Stage, room.Guest.End.Reason, room.Acks()).ShouldBe(expected: (JoinStage.Receiving,
                SessionReason.None, 0));
        room.Give(messages: [.. room.Parts()[1..]]);
        (room.Guest.Stage, room.Acks()).ShouldBe(expected: (JoinStage.Ready, 1));
        room.Give(messages: room.Baseline);
        room.Guest.Stage.ShouldBe(expected: JoinStage.Ready);
    }

    /// <summary>A player for whom no survivor is free is in the run when it can watch. It never gets control.</summary>
    [Fact]
    public void Stage_WaitingGuest_EndsWithTheSpectatorView()
    {
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 2);
        _ = room.Join(sender: 2);
        FoundationCoordinator watcher = room.Knock(sender: 3);
        Follow(room: room, sender: 3).ShouldBe(expected: [JoinStage.Connecting, JoinStage.Receiving, JoinStage.Ready,
            JoinStage.None]);
        (watcher.Entry, watcher.LocalRunControl?.survivorId).ShouldBe(expected: (EntryKind.Waiting, ""));
        watcher.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull();
    }

    /// <summary>
    /// The world of the host is here before the guest may play, and then before it has a survivor. The loading screen
    /// stays in both cases, because the stage is not over.
    /// </summary>
    [Fact]
    public void Join_BeforeControl_HasNoWorld()
    {
        using var room = new RulesRoom(rules: RunDocuments.Embedded);
        room.Give(messages: [room.Baseline, .. room.Parts()]);
        room.HostPort.Sent.Clear();
        room.Admit();
        FoundationEnvelope state = room.HostPort.Sent.Select(selector: row => row.Envelope).First(predicate: sent =>
                sent.Kind is "state" && sent.Game is not null);
        FoundationSnapshot first = room.Baseline.Snapshot.ShouldNotBeNull();
        room.Give(messages: new FoundationEnvelope(kind: "state", revision: first.Revision + 1, snapshot:
                new FoundationSnapshot(sessionId: first.SessionId, revision: first.Revision + 1, participants:
                        first.Participants), sessionId: first.SessionId, game: state.Game));
        (room.Guest.Snapshot is null, room.Guest.Replica.RemoteWorld is null, room.Guest.Ready).ShouldBe(expected:
                (false, false, false));
        (room.Guest.Stage, room.Guest.ReadRunRender() is null).ShouldBe(expected: (JoinStage.Ready, true));

        room.Give(messages: state);
        (room.Guest.Ready, room.Guest.ReadRunRender()?.World is null, room.Guest.LocalRunControl is null).ShouldBe(
                expected: (true, false, true));
        room.Guest.Stage.ShouldBe(expected: JoinStage.Ready);
        room.Give(messages: [.. room.HostPort.Sent.Select(selector: row => row.Envelope).Where(predicate: sent =>
                sent.Kind is "view-part")]);
        room.Guest.LocalRunControl.ShouldNotBeNull();
        room.Guest.Stage.ShouldBe(expected: JoinStage.None);
    }

    /// <summary>The player gives up at each step. The host keeps no place for him, and he goes only once.</summary>
    [Theory]
    [InlineData("Connecting")]
    [InlineData("Receiving")]
    [InlineData("Ready")]
    public void Cancel_InEachStage_ClosesOnce(string stage)
    {
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 2);
        FoundationCoordinator? guest = room.Knock(sender: 2);
        FoundationCoordinator joining = guest;
        FoundationCoordinator? closing = null;
        Follow(room: room, sender: 2, until: Enum.Parse<JoinStage>(value: stage))[^1].ToString().ShouldBe(
                expected: stage);
        room.Host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 2);
        var runtime = new FoundationRuntimeState();
        runtime.Retire(current: ref guest, closing: ref closing);
        runtime.Retire(current: ref guest, closing: ref closing);
        (guest, joining.Stage, joining.End.Reason, runtime.End.Reason).ShouldBe(expected: (null, JoinStage.None,
                SessionReason.Cancelled, SessionReason.Cancelled));
        room.GuestPort(sender: 2).Sent.Count(predicate: row => row.Envelope.Kind is "cancel" or "bye").ShouldBe(
                expected: 1);
        room.Receive(sender: 2);
        room.Host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 1);
        room.Host.Link.Peers.ShouldBeEmpty();
        room.Time += 250;
        runtime.TickRetired(closing: closing);
        runtime.TickRetired(closing: closing);
        (room.GuestPort(sender: 2).CloseCount, runtime.TakeErrors().Length).ShouldBe(expected: (1, 0));
    }

    /// <summary>
    /// The host of a playing guest is lost. The menu gets the reason once. A later run of his own and a second join
    /// begin without it.
    /// </summary>
    [Fact]
    public void Phase09_E037_HostLost_IsToldOnce()
    {
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 2);
        FoundationCoordinator? guest = room.Join(sender: 2);
        FoundationCoordinator? closing = null;
        var runtime = new FoundationRuntimeState();
        runtime.TakeEnd(current: ref guest, closing: ref closing).ShouldBeNull();
        room.Time += 10_000;
        guest.ShouldNotBeNull().Update(elapsedMilliseconds: 0);
        SessionRefusal told = runtime.TakeEnd(current: ref guest, closing: ref closing).ShouldNotBeNull();
        (told.Reason, told.LeadsHome, guest).ShouldBe(expected: (SessionReason.HostLost, true, null));
        runtime.TakeEnd(current: ref guest, closing: ref closing).ShouldBeNull();

        runtime.Enter(hosting: false, now: room.Time);
        runtime.End.Reason.ShouldBe(expected: SessionReason.None);
        FoundationCoordinator? own = Solo(room: room);
        own.Update(elapsedMilliseconds: 16);
        runtime.TakeEnd(current: ref own, closing: ref closing).ShouldBeNull();
        runtime.Retire(current: ref own, closing: ref closing);
        (own, runtime.End.Reason).ShouldBe(expected: (null, SessionReason.None));

        runtime.Enter(hosting: false, now: room.Time);
        guest = room.Knock(sender: 2);
        guest.Update(elapsedMilliseconds: 0);
        runtime.TakeEnd(current: ref guest, closing: ref closing).ShouldBeNull();
        (guest.ShouldNotBeNull().End.Reason, runtime.End.Reason).ShouldBe(expected: (SessionReason.None,
                SessionReason.None));
    }

    /// <summary>
    /// The host goes while the guest still joins. The guest has no run to keep, so it learns it with the next update
    /// and goes to the main menu. It saw the defeat of an earlier run, and nothing of that is told now (B-06).
    /// </summary>
    [Theory]
    [InlineData("Connecting", false)]
    [InlineData("Receiving", false)]
    [InlineData("Ready", false)]
    [InlineData("Connecting", true)]
    [InlineData("Receiving", true)]
    [InlineData("Ready", true)]
    public void Phase09_E038_HostLostWhileJoining_GivesHostLoss(string stage, bool farewell)
    {
        var runtime = new FoundationRuntimeState { DefeatDay = 5 };
        runtime.Enter(hosting: false, now: 0);
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 2);
        FoundationCoordinator? guest = room.Knock(sender: 2);
        FoundationCoordinator? closing = null;
        FoundationHarnessConnection port = room.GuestPort(sender: 2);
        Follow(room: room, sender: 2, until: Enum.Parse<JoinStage>(value: stage))[^1].ToString().ShouldBe(
                expected: stage);
        guest.Ready.ShouldBeFalse();
        if (farewell)
        {
            room.HostPort.WireSent.Clear();
            room.Host.RequestClose();
            room.Send(sender: 2, guest: guest);
            port.Sent.Count(predicate: row => row.Envelope.Kind is "end-ack").ShouldBe(expected: 1);
        }
        else
        {
            port.Close();
            guest.Update(elapsedMilliseconds: 0);
        }

        SessionRefusal told = runtime.TakeEnd(current: ref guest, closing: ref closing).ShouldNotBeNull();
        (told.Reason, told.LeadsHome).ShouldBe(expected: (farewell ? SessionReason.HostEnded : SessionReason.HostLost,
                true));
        OutcomeState.Farewell(refusal: told, defeatDay: runtime.DefeatDay, copy: CampClockTests.Copy(),
                usual: "usual").ShouldBe(expected: "usual");
        if (farewell)
        {
            room.Receive(sender: 2);
            room.Host.Closed.ShouldBeTrue(customMessage: "the host got the answer to its farewell");
        }
    }

    /// <summary>
    /// A playing guest keeps its run when the host is silent or its connection is gone. It reads that the host does
    /// not answer, and only at the limit it learns that the host is lost.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Playing_TransportGone_KeepsTheRunUntilTheLimit(bool gone)
    {
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 2);
        FoundationCoordinator guest = room.Join(sender: 2);
        long last = guest.Lifetime.LastResponse;
        if (gone)
        {
            room.GuestPort(sender: 2).Close();
        }

        foreach (long silence in new long[] { 0, 2000, 2001, guest.Lifetime.LossMilliseconds - 1 })
        {
            room.Time = last + silence;
            guest.Update(elapsedMilliseconds: 0);
            (guest.Finished, guest.End.Reason, guest.Snapshot is null).ShouldBe(expected: (false, SessionReason.None,
                    false));
            guest.WaitingForHost.ShouldBe(expected: gone || silence > 2000);
        }

        room.Time++;
        guest.Update(elapsedMilliseconds: 0);
        (guest.Finished, guest.End.Reason, guest.Stage).ShouldBe(expected: (true, SessionReason.HostLost,
                JoinStage.None));
        guest.Update(elapsedMilliseconds: 0);
        room.GuestPort(sender: 2).CloseCount.ShouldBe(expected: gone ? 2 : 1);
    }

    /// <summary>
    /// Nobody answers at the address. Only the time of the join counts, also when the limit of a silent host is
    /// shorter, and the player gets back to the list.
    /// </summary>
    [Fact]
    public void Join_NobodyAnswers_IsATimeout()
    {
        (FoundationCoordinator guest, FoundationHarnessConnection port, FoundationScenarioClock clock) = Joining();
        port.Waiting = true;
        foreach (long now in new long[] { 0, 3000, 29_999 })
        {
            clock.Now = now;
            guest.Update(elapsedMilliseconds: 0);
            (guest.Finished, guest.Stage).ShouldBe(expected: (false, JoinStage.Connecting));
        }

        clock.Now = 30_000;
        guest.Update(elapsedMilliseconds: 0);
        (guest.Finished, guest.End.Reason, guest.End.LeadsHome).ShouldBe(expected: (true, SessionReason.Timeout,
                false));
        port.Sent.ShouldBeEmpty();
    }

    /// <summary>The host lets the guest in and then says nothing more. The limit of a silent host counts.</summary>
    [Fact]
    public void Join_SilentHost_IsLostAtTheLimit()
    {
        (FoundationCoordinator guest, FoundationHarnessConnection port, FoundationScenarioClock clock) = Joining();
        guest.Update(elapsedMilliseconds: 0);
        clock.Now = 1000;
        port.Enqueue(sender: 1, envelope: First(attempt: port.Sent.Single().Envelope.AttemptId));
        guest.Update(elapsedMilliseconds: 0);
        clock.Now = 3999;
        guest.Update(elapsedMilliseconds: 0);
        (guest.Finished, guest.Stage).ShouldBe(expected: (false, JoinStage.Receiving));
        clock.Now = 4000;
        guest.Update(elapsedMilliseconds: 0);
        (guest.Finished, guest.End.Reason).ShouldBe(expected: (true, SessionReason.HostLost));
    }

    /// <summary>
    /// The host starts later than the limit of a silent host. The guest greets it at once and is let in, because the
    /// silence counts from the connection on.
    /// </summary>
    [Fact]
    public void Join_HostComesUpLate_IsAccepted()
    {
        (FoundationCoordinator guest, FoundationHarnessConnection port, FoundationScenarioClock clock) = Late();
        clock.Now = 3001;
        port.Waiting = false;
        guest.Update(elapsedMilliseconds: 0);
        guest.Finished.ShouldBeFalse();
        string attempt = port.Sent.ShouldHaveSingleItem().Envelope.AttemptId;
        clock.Now = 6000;
        port.Enqueue(sender: 1, envelope: First(attempt: attempt));
        guest.Update(elapsedMilliseconds: 0);
        clock.Now = 8999;
        guest.Update(elapsedMilliseconds: 0);
        (guest.Finished, guest.Stage).ShouldBe(expected: (false, JoinStage.Receiving));
    }

    /// <summary>The host connects late and never says a word.</summary>
    [Fact]
    public void Join_ConnectedWithoutAnyMessage_IsLostOneLimitLater()
    {
        (FoundationCoordinator guest, FoundationHarnessConnection port, FoundationScenarioClock clock) = Late();
        port.Waiting = false;
        foreach (long now in new long[] { 3001, 6000 })
        {
            clock.Now = now;
            guest.Update(elapsedMilliseconds: 0);
            (guest.Finished, guest.Stage).ShouldBe(expected: (false, JoinStage.Connecting));
        }

        clock.Now = 6001;
        guest.Update(elapsedMilliseconds: 0);
        (guest.Finished, guest.End.Reason).ShouldBe(expected: (true, SessionReason.HostLost));
    }

    /// <summary>
    /// A host that sends its files without an end does not hold the guest for ever. The time of the join ends it.
    /// </summary>
    [Fact]
    public void Join_HostSendsButNeverCompletes_IsATimeout()
    {
        using var room = new RulesRoom(rules: RunDocuments.Embedded);
        room.Give(messages: room.Baseline);
        foreach (long now in new long[] { 9000, 18_000, 27_000 })
        {
            room.Clock.Now = now;
            room.Give(messages: room.Parts()[index: 0]);
            room.Guest.Stage.ShouldBe(expected: JoinStage.Receiving);
        }

        room.Clock.Now = 30_000;
        room.Guest.Update(elapsedMilliseconds: 0);
        room.Guest.End.Reason.ShouldBe(expected: SessionReason.Timeout);
    }

    /// <summary>
    /// The farewell of the host and the loss of its connection come together. The farewell is the reason. A farewell
    /// for another attempt is none.
    /// </summary>
    [Fact]
    public void End_FirstReasonStays()
    {
        (FoundationCoordinator guest, FoundationHarnessConnection port, FoundationScenarioClock _) = Joining();
        guest.Update(elapsedMilliseconds: 0);
        string attempt = port.Sent.Single().Envelope.AttemptId;
        port.Enqueue(sender: 1, envelope: End(attempt: "other"));
        guest.Update(elapsedMilliseconds: 0);
        (guest.Finished, guest.RejectedPackets).ShouldBe(expected: (false, 1));
        port.Enqueue(sender: 1, envelope: End(attempt: attempt));
        port.Close();
        guest.Update(elapsedMilliseconds: 0);
        guest.Update(elapsedMilliseconds: 0);
        (guest.Finished, guest.End.Reason).ShouldBe(expected: (true, SessionReason.HostEnded));
    }

    /// <summary>Every answer to an attempt has its own text and leads back to the list, not to the main menu.</summary>
    [Fact]
    public void Refusal_ReturnsToTheList()
    {
        SessionReason[] home = [SessionReason.None, SessionReason.HostLost, SessionReason.HostEnded];
        SessionReason[] answers = [.. Enum.GetValues<SessionReason>().Except(second: home)];
        answers.Length.ShouldBe(expected: 11);
        string[] texts = [.. answers.Select(selector: reason => FoundationCopy.Reason(refusal: new SessionRefusal(
                reason: reason, hostProtocol: 9, hostRelease: "0.2.0"), copy: CampClockTests.Copy(),
                own: PeerVersion.Unknown, joinSeconds: 30))];
        texts.ShouldAllBe(elementPredicate: text => text.Length > 0);
        texts.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: texts.Length);
        foreach (SessionReason reason in Enum.GetValues<SessionReason>())
        {
            new SessionRefusal(reason: reason).LeadsHome.ShouldBe(expected: home.Contains(value: reason));
        }
    }

    /// <summary>The same player starts a run of his own.</summary>
    private static FoundationCoordinator Solo(SurvivorsPublicationTests.Room room)
    {
        var own = new FoundationCoordinator(playerId: "guest2", label: "Guest",
                nowMilliseconds: () => room.Time);
        own.Start(host: false);
        return own;
    }

    /// <summary>
    /// A guest with a short limit for a silent host whose connection waits, one update after the press.
    /// </summary>
    private static (FoundationCoordinator, FoundationHarnessConnection, FoundationScenarioClock) Late()
    {
        (FoundationCoordinator guest, FoundationHarnessConnection port, FoundationScenarioClock clock) = Joining();
        port.Waiting = true;
        guest.Update(elapsedMilliseconds: 0);
        port.Sent.ShouldBeEmpty();
        return (guest, port, clock);
    }

    /// <summary>A guest that has just pressed the button. A host may be silent for 3 s.</summary>
    private static (FoundationCoordinator, FoundationHarnessConnection, FoundationScenarioClock) Joining()
    {
        var clock = new FoundationScenarioClock();
        var port = new FoundationHarnessConnection();
        var guest = new FoundationCoordinator(playerId: "guest", label: "Guest", connection: port,
                nowMilliseconds: () => clock.Now);
        guest.Lifetime.LossMilliseconds = 3000;
        guest.Join(address: "test", port: 24680);
        return (guest, port, clock);
    }

    /// <summary>The first message of a host that lets the guest in.</summary>
    private static FoundationEnvelope First(string attempt)
    {
        var session = new FoundationSession(sessionId: "s", playerId: "host", actorId: "a1", secret: "s");
        session.AddParticipant(bindingId: "b2", playerId: "guest", actorId: "a2", label: "Guest").ShouldBeTrue();
        return new FoundationEnvelope(kind: "baseline", sessionId: "s", revision: 1, playerId: "guest", actorId: "a2",
                bindingId: "b2", snapshot: session.Snapshot, attemptId: attempt, sessionName: "Run",
                entry: "assigned");
    }

    /// <summary>The farewell of a host to a guest whose first message is still on its way.</summary>
    private static FoundationEnvelope End(string attempt)
    {
        return new FoundationEnvelope(kind: "end", sessionId: "s", playerId: "guest", actorId: "a2", bindingId: "b2",
                attemptId: attempt);
    }

    /// <summary>
    /// Hands on every message of a join alone and gives the steps the guest showed, each change once. It stops at
    /// <paramref name="until"/>.
    /// </summary>
    private static List<JoinStage> Follow(SurvivorsPublicationTests.Room room, int sender,
            JoinStage until = JoinStage.None)
    {
        FoundationCoordinator guest = room.Guest(sender: sender);
        List<JoinStage> seen = [guest.Stage];
        guest.Update(elapsedMilliseconds: 0);
        for (int turn = 0; turn < 6; turn++)
        {
            room.Receive(sender: sender, elapsed: 16);
            (int Peer, byte[] Payload, bool Reliable)[] sent = [.. room.HostPort.WireSent.Where(predicate: packet =>
                    packet.Peer == sender)];
            room.HostPort.WireSent.Clear();
            foreach ((int _, byte[] payload, bool _) in sent)
            {
                if (seen[^1] == until)
                {
                    return seen;
                }

                room.ReceivePart(sender: sender, guest: guest, data: payload);
                if (guest.Stage != seen[^1])
                {
                    seen.Add(item: guest.Stage);
                }
            }
        }

        return seen;
    }

    /// <summary>Lets the host and its guest play for some frames of 100 ms.</summary>
    private static void Play(RunExitRoom subject, FoundationCoordinator guest, int frames)
    {
        for (int frame = 0; frame < frames; frame++)
        {
            subject.Room.GuestPort(sender: 2).WireSent.ForEach(action: packet => subject.Room.HostPort.Raw(sender: 2,
                    payload: packet.Payload));
            subject.Room.GuestPort(sender: 2).WireSent.Clear();
            subject.Frame(elapsed: 100);
            subject.Room.Send(sender: 2, guest: guest);
        }
    }

    /// <summary>Gets the time of the run that a guest sees.</summary>
    private static long Clock(FoundationCoordinator guest)
    {
        return guest.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull()
                .GetProperty(propertyName: "Elapsed").GetInt64();
    }

    /// <summary>Gets the sentence that a host reads for a reason.</summary>
    private static string RunExitText(SaveReason reason)
    {
        return CampClockTests.Copy().Text(id: RunMenuCopy.ReasonId(reason: reason));
    }

    private static void CheckPendingDeadlines()
    {
        foreach (long now in new long[] { 29999, 30000, 30001 })
        {
            var clock = new FoundationScenarioClock();
            var port = new FoundationHarnessConnection();
            var guest = new FoundationCoordinator(playerId: "guest", label: "Guest", connection: port,
                    nowMilliseconds: () => clock.Now);
            guest.Join(address: "test", port: 24680);
            clock.Now = now;
            guest.Update(elapsedMilliseconds: 0);
            guest.Finished.ShouldBe(expected: now >= 30000);
            if (guest.Finished)
            {
                guest.End.Reason.ShouldBe(expected: SessionReason.Timeout);
                guest.Snapshot.ShouldBeNull();
                port.CloseCount.ShouldBe(expected: 1);
            }

            (FoundationCoordinator host, FoundationHarnessConnection hostPort, FoundationEnvelope baseline,
                    FoundationScenarioClock hostClock) = Pending();
            hostClock.Now = now;
            host.Update(elapsedMilliseconds: 0);
            host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: now >= 30000 ? 1 : 2);
            hostPort.Sent.Any(predicate: p => p.Envelope.Kind is "baseline").ShouldBeTrue();
            baseline.Revision.ShouldBeGreaterThanOrEqualTo(expected: 0);
        }
    }

    private static void CheckReadyDeadlines()
    {
        foreach (long now in new long[] { 9999, 10000, 10001 })
        {
            (FoundationCoordinator host, FoundationHarnessConnection port, FoundationEnvelope baseline,
                    FoundationScenarioClock clock) = Pending();
            port.Enqueue(sender: 2, envelope: Reply(kind: "ack", baseline: baseline));
            host.Update(elapsedMilliseconds: 0);
            clock.Now = now;
            port.Enqueue(sender: 2, envelope: Reply(kind: "ack", baseline: baseline));
            port.Enqueue(sender: 2, envelope: Reply(kind: "intent", baseline: baseline, sequence: 100),
                    generation: "old-adapter");
            host.Update(elapsedMilliseconds: 0);
            host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: now >= 10000 ? 1 : 2);
            (FoundationCoordinator guest, FoundationHarnessConnection guestPort, FoundationScenarioClock guestClock,
                    FoundationEnvelope state) = ReadyGuest();
            guestClock.Now = now;
            guestPort.Enqueue(sender: 1, envelope: state);
            guestPort.Raw(sender: 1, payload: new byte[] { 1, 2, 3 });
            guest.Update(elapsedMilliseconds: 0);
            guest.Finished.ShouldBe(expected: now >= 10000);
            if (guest.Finished)
            {
                guest.End.Reason.ShouldBe(expected: SessionReason.HostLost);
            }
        }
    }

    private static void CheckBoundaryResponses()
    {
        (FoundationCoordinator host, FoundationHarnessConnection port, FoundationEnvelope baseline,
                FoundationScenarioClock clock) = Pending();
        clock.Now = 30000;
        port.Enqueue(sender: 2, envelope: Reply(kind: "ack", baseline: baseline));
        host.Update(elapsedMilliseconds: 0);
        host.Snapshot.ShouldNotBeNull().Participants[1].Ready.ShouldBeTrue();
        clock.Now = 40000;
        port.Enqueue(sender: 2, envelope: Reply(kind: "ping", baseline: baseline, sequence: 1));
        host.Update(elapsedMilliseconds: 0);
        host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 2);
        clock.Now = 50000;
        port.Enqueue(sender: 2, envelope: Reply(kind: "ping", baseline: baseline, sequence: 1));
        host.Update(elapsedMilliseconds: 0);
        host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 1);
        (FoundationCoordinator guest, FoundationHarnessConnection guestPort, FoundationScenarioClock guestClock,
                FoundationEnvelope state) = ReadyGuest();
        guestClock.Now = 10000;
        var next = new FoundationSnapshot(sessionId: "s", revision: 3, participants:
                state.Snapshot?.Participants ?? throw new InvalidOperationException(message: "STATE"));
        guestPort.Enqueue(sender: 1, envelope: new FoundationEnvelope(kind: "state", sessionId: "s", revision: 3,
                snapshot: next, attemptId: state.AttemptId));
        guest.Update(elapsedMilliseconds: 0);
        guest.Ready.ShouldBeTrue();
        guestClock.Now = 19999;
        guest.Update(elapsedMilliseconds: 0);
        guest.Ready.ShouldBeTrue();
        guestClock.Now = 20000;
        guest.Update(elapsedMilliseconds: 0);
        guest.Finished.ShouldBeTrue();
    }

    private static void CheckReplacement()
    {
        (FoundationCoordinator host, FoundationHarnessConnection port, FoundationEnvelope old,
                FoundationScenarioClock clock) = Pending();
        port.Enqueue(sender: 2, envelope: Reply(kind: "ack", baseline: old));
        host.Update(elapsedMilliseconds: 0);
        host.Submit(direction: 1).ShouldBeTrue();
        host.Update(elapsedMilliseconds: 100);
        long before = host.LocalActor?.PositionSubunits ?? 0;
        port.Enqueue(sender: 2, envelope: Reply(kind: "bye", baseline: old));
        host.Update(elapsedMilliseconds: 0);
        host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 1);
        host.LocalActor.ShouldNotBeNull().PositionSubunits.ShouldBe(expected: before);
        port.Sent.Clear();
        port.Enqueue(sender: 2, envelope: new FoundationEnvelope(kind: "hello", playerId: "guest", label: "Guest",
                attemptId: "replacement"));
        host.Update(elapsedMilliseconds: 0);
        FoundationEnvelope replacement = port.Sent.First(predicate: p => p.Envelope.Kind is "baseline").Envelope;
        StringComparer.Ordinal.Equals(x: replacement.BindingId, y: old.BindingId).ShouldBeFalse();
        StringComparer.Ordinal.Equals(x: replacement.ActorId, y: old.ActorId).ShouldBeFalse();
        replacement.Snapshot.ShouldNotBeNull().Participants[1].Slot.ShouldBe(expected: 2);
        foreach (string kind in new[] { "ack", "bye", "intent", "cancel" })
        {
            port.Enqueue(sender: 2, envelope: Reply(kind: kind, baseline: old, sequence: 100));
        }

        host.Update(elapsedMilliseconds: 0);
        host.Snapshot.ShouldNotBeNull().Participants[1].BindingId.ShouldBe(expected: replacement.BindingId);
        host.Snapshot.ShouldNotBeNull().Participants[1].Ready.ShouldBeFalse();
        port.Enqueue(sender: 2, envelope: Reply(kind: "ack", baseline: replacement));
        host.Update(elapsedMilliseconds: 100);
        host.LocalActor.ShouldNotBeNull().PositionSubunits.ShouldBe(expected: before + 300);
        host.Snapshot.ShouldNotBeNull().Participants[1].Actor.PositionSubunits.ShouldBe(expected: -8000);
        clock.Now.ShouldBe(expected: 0);
    }

    private static void CheckClosedCallbacks()
    {
        (FoundationCoordinator guest, FoundationHarnessConnection port, FoundationScenarioClock clock,
                FoundationEnvelope state) = ReadyGuest();
        guest.Close();
        foreach (string kind in new[] { "state", "baseline", "end", "reject" })
        {
            port.Enqueue(sender: 1, envelope: new FoundationEnvelope(kind: kind, sessionId: "s", revision: 2,
                    snapshot: state.Snapshot, attemptId: state.AttemptId, label: "old error"));
        }

        clock.Now = 30001;
        guest.Update(elapsedMilliseconds: 100);
        guest.Close();
        guest.Snapshot.ShouldBeNull();
        guest.End.Reason.ShouldBe(expected: SessionReason.None);
        port.CloseCount.ShouldBe(expected: 1);
        Should.Throw<InvalidOperationException>(actual: () => guest.Join(address: "test", port: 24680));
        var freshPort = new FoundationHarnessConnection();
        var fresh = new FoundationCoordinator(playerId: "guest", label: "Guest", connection: freshPort);
        fresh.Start(host: true);
        StringComparer.Ordinal.Equals(x: fresh.Snapshot?.SessionId, y: "s").ShouldBeFalse();
        fresh.Submit(direction: 0).ShouldBeTrue();
        fresh.Update(elapsedMilliseconds: 100);
        fresh.LocalActor.ShouldNotBeNull().PositionSubunits.ShouldBe(expected: -8000);
    }

    private static void CheckEndDrain()
    {
        (FoundationCoordinator host, FoundationHarnessConnection port, FoundationEnvelope baseline,
                FoundationScenarioClock clock) = Pending();
        host.RequestClose();
        host.Snapshot.ShouldBeNull();
        host.Submit(direction: 1).ShouldBeFalse();
        clock.Now = 1499;
        host.Update(elapsedMilliseconds: 0);
        port.CloseCount.ShouldBe(expected: 0, customMessage: "a guest in a long frame still learns why it ends");
        clock.Now = 1500;
        host.Update(elapsedMilliseconds: 0);
        port.CloseCount.ShouldBe(expected: 1);
        host.RequestClose();
        host.Close();
        port.CloseCount.ShouldBe(expected: 1);
        baseline.SessionId.ShouldNotBeEmpty();
        CheckEndedAtOnce(answer: (guests, end) => guests.Enqueue(sender: 2,
                envelope: Reply(kind: "end-ack", baseline: end)));
        CheckEndedAtOnce(answer: (guests, _) => guests.PeerGenerations[key: 2] = "");
    }

    /// <summary>A guest that confirms the end, or whose connection is gone, no longer holds the host's port.</summary>
    private static void CheckEndedAtOnce(Action<FoundationHarnessConnection, FoundationEnvelope> answer)
    {
        (FoundationCoordinator host, FoundationHarnessConnection port, FoundationEnvelope baseline, _) = Pending();
        host.RequestClose();
        host.Update(elapsedMilliseconds: 0);
        port.CloseCount.ShouldBe(expected: 0);
        answer(arg1: port, arg2: baseline);
        host.Update(elapsedMilliseconds: 0);
        port.CloseCount.ShouldBe(expected: 1);
    }

    private static void CheckGuestDrain()
    {
        (FoundationCoordinator guest, FoundationHarnessConnection port, FoundationScenarioClock clock,
                FoundationEnvelope state) = ReadyGuest();
        guest.RequestClose();
        guest.Snapshot.ShouldBeNull();
        guest.Submit(direction: 1).ShouldBeFalse();
        port.Sent.Last().Envelope.Kind.ShouldBe(expected: "bye");
        port.CloseCount.ShouldBe(expected: 0);
        clock.Now = 249;
        port.Enqueue(sender: 1, envelope: state);
        guest.Update(elapsedMilliseconds: 0);
        guest.Snapshot.ShouldBeNull();
        port.CloseCount.ShouldBe(expected: 0);
        clock.Now = 250;
        guest.Update(elapsedMilliseconds: 0);
        port.CloseCount.ShouldBe(expected: 1);
        guest.RequestClose();
        port.CloseCount.ShouldBe(expected: 1);
    }

    private static void CheckPendingBaselineDeadline()
    {
        var clock = new FoundationScenarioClock();
        var port = new FoundationHarnessConnection();
        var guest = new FoundationCoordinator(playerId: "guest", label: "Guest", connection: port,
                nowMilliseconds: () => clock.Now);
        guest.Join(address: "test", port: 24680);
        guest.Update(elapsedMilliseconds: 0);
        string attempt = port.Sent.Single().Envelope.AttemptId;
        var session = new FoundationSession(sessionId: "s", playerId: "host", actorId: "a1", secret: "s");
        session.AddParticipant(bindingId: "b2", playerId: "guest", actorId: "a2", label: "Guest").ShouldBeTrue();
        clock.Now = 29999;
        port.Enqueue(sender: 1, envelope: new FoundationEnvelope(kind: "baseline", sessionId: "s", revision: 1,
                playerId: "guest", actorId: "a2", bindingId: "b2", snapshot: session.Snapshot, attemptId: attempt,
                sessionName: "Run", entry: "assigned"));
        guest.Update(elapsedMilliseconds: 0);
        guest.Snapshot.ShouldNotBeNull();
        guest.Ready.ShouldBeFalse();
        clock.Now = 30000;
        guest.Update(elapsedMilliseconds: 0);
        guest.Finished.ShouldBeTrue();
        guest.End.Reason.ShouldBe(expected: SessionReason.Timeout);
    }

    private static void CheckCancelAndOutcome()
    {
        (FoundationCoordinator host, FoundationHarnessConnection port, FoundationEnvelope baseline,
                FoundationScenarioClock clock) = Pending();
        var cancel = new FoundationEnvelope(kind: "cancel", playerId: "guest", attemptId: baseline.AttemptId);
        port.Enqueue(sender: 2, envelope: cancel);
        port.Enqueue(sender: 2, envelope: cancel);
        host.Update(elapsedMilliseconds: 0);
        host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 1);
        port.Sent.Clear();
        port.Enqueue(sender: 2, envelope: new FoundationEnvelope(kind: "hello", playerId: "guest", label: "Guest",
                attemptId: baseline.AttemptId));
        host.Update(elapsedMilliseconds: 0);
        port.Sent.Single().Envelope.Reason.ShouldBe(expected: "closed");
        host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 1);
        clock.Now.ShouldBe(expected: 0);
    }

    private static (FoundationCoordinator, FoundationHarnessConnection, FoundationEnvelope, FoundationScenarioClock)
            Pending()
    {
        var clock = new FoundationScenarioClock();
        var port = new FoundationHarnessConnection();
        var host = new FoundationCoordinator(playerId: "host", label: "Host", connection: port,
                nowMilliseconds: () => clock.Now);
        host.Start(host: true);
        port.Enqueue(sender: 2, envelope: new FoundationEnvelope(kind: "hello", playerId: "guest", label: "Guest",
                attemptId: "attempt"));
        host.Update(elapsedMilliseconds: 0);
        return (host, port, port.Sent.First(predicate: p => p.Envelope.Kind is "baseline").Envelope, clock);
    }

    private static FoundationEnvelope Reply(string kind, FoundationEnvelope baseline, long sequence = 0)
    {
        return new FoundationEnvelope(kind: kind, sessionId: baseline.SessionId, playerId: baseline.PlayerId,
                actorId: baseline.ActorId, bindingId: baseline.BindingId, revision: baseline.Revision,
                sequence: sequence, attemptId: baseline.AttemptId);
    }

    private static (FoundationCoordinator, FoundationHarnessConnection, FoundationScenarioClock, FoundationEnvelope)
            ReadyGuest()
    {
        var clock = new FoundationScenarioClock();
        var port = new FoundationHarnessConnection();
        var guest = new FoundationCoordinator(playerId: "guest", label: "Guest", connection: port,
                nowMilliseconds: () => clock.Now);
        guest.Join(address: "test", port: 24680);
        guest.Update(elapsedMilliseconds: 0);
        string attempt = port.Sent.Single().Envelope.AttemptId;
        var session = new FoundationSession(sessionId: "s", playerId: "host", actorId: "a1", secret: "s");
        session.AddParticipant(bindingId: "b2", playerId: "guest", actorId: "a2", label: "Guest").ShouldBeTrue();
        port.Enqueue(sender: 1, envelope: new FoundationEnvelope(kind: "baseline", sessionId: "s", playerId: "guest",
                actorId: "a2", bindingId: "b2", revision: 1, snapshot: session.Snapshot, attemptId: attempt,
                sessionName: "Run", entry: "assigned"));
        guest.Update(elapsedMilliseconds: 0);
        session.MarkReady(bindingId: "b2").ShouldBeTrue();
        var state = new FoundationEnvelope(kind: "state", sessionId: "s", revision: 2,
                snapshot: session.Snapshot, attemptId: attempt);
        port.Enqueue(sender: 1, envelope: state);
        guest.Update(elapsedMilliseconds: 0);
        guest.Ready.ShouldBeTrue();
        return (guest, port, clock, state);
    }
}
