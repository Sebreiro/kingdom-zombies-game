using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Discovery;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Notices;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that a player can join at any time, also when no survivor is free, and what it then gets.</summary>
[Trait("Tier", "1")]
public sealed class LateJoinTests
{
    /// <summary>
    /// A guest joins a camp in which every survivor has a player. It watches from the main building, can follow a
    /// teammate, and reads that nobody is free. The next recruit is its survivor in the revision of the purchase.
    /// </summary>
    [Fact]
    public void Join_FullCamp_WatchesAndGetsTheNextRecruit()
    {
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 2);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        _ = room.Join(sender: 2);
        FoundationCoordinator late = room.Enter(sender: 3);
        (late.Entry, SessionEntry.Of(session: session, bindingId: late.BindingId)).ShouldBe(
                expected: (EntryKind.Waiting, EntryKind.Waiting));
        session.Population.FindLease(bindingId: late.BindingId).ShouldBeNull();
        var screen = new FoundationSpectator(copy: CampClockTests.Copy());
        LateJoinBench.Look(screen: screen, guest: late, now: 0);
        (screen.Visible, screen.CanDrive, screen.CanRespawn, screen.Status).ShouldBe(
                expected: (true, false, false, "Waiting for a survivor"));
        screen.TransferNotice.ShouldBe(expected: "No free survivor. You are spectating.");
        RunWorld world = session.Publication.World;
        screen.Camera.ShouldBe(expected: (world.MainBuilding.X - world.Origin.X) * 16 / 1000d);
        screen.BeginRequest(epoch: 0, sequence: 1).ShouldBeFalse();
        LateJoinBench.Look(screen: screen, guest: late, now: 3999);
        screen.TransferNotice.ShouldNotBeEmpty();
        LateJoinBench.Look(screen: screen, guest: late, now: 4000);
        screen.TransferNotice.ShouldBeEmpty();
        screen.Cycle(previous: false).ShouldBeTrue();
        LateJoinBench.Look(screen: screen, guest: late, now: 4001);
        screen.Camera.ShouldBe(expected: SurvivorsMeleeTests.Survivor(session: session, id: screen.Followed
                .ShouldNotBeNull().Survivor).PositionSubunits * 16 / 1000d);

        string recruit = LateJoinBench.Recruit(session: session);
        session.Population.FindLivingControl(bindingId: late.BindingId).ShouldNotBeNull().SurvivorId.ShouldBe(
                expected: recruit);
        session.Publication.Succession.Waiting.ShouldBeEmpty();
        room.Exchange(sender: 3, guest: late, elapsed: 100);
        LateJoinBench.Pulse(room: room, senders: 3);
        LateJoinBench.Look(screen: screen, guest: late, now: 5000);
        (screen.CanDrive, screen.Visible).ShouldBe(expected: (true, false));
        screen.TransferNotice.ShouldBe(expected: "You now control Survivor " + RunPopulation.Ordinal(id: recruit)
                + ".");
    }

    /// <summary>
    /// The page of an exit save opens while the sentence stands. The sentence goes at once and does not come back. A
    /// new one that comes meanwhile waits for the play, and then has its whole time.
    /// </summary>
    [Fact]
    public void Notice_PageOfAnExitSave_TakesItAway()
    {
        var notice = new EntryNotice(copy: CampClockTests.Copy());
        notice.Announce(kind: EntryKind.Waiting);
        notice.Observe(world: null, survivor: "", now: 0);
        notice.Text.ShouldNotBeEmpty();
        notice.Held = true;
        notice.Text.ShouldBeEmpty();
        notice.Held = false;
        notice.Observe(world: null, survivor: "", now: 100);
        notice.Text.ShouldBeEmpty();
        notice.Held = true;
        notice.Announce(kind: EntryKind.Waiting);
        notice.Observe(world: null, survivor: "", now: 200);
        notice.Text.ShouldBeEmpty();
        notice.Held = false;
        notice.Observe(world: null, survivor: "", now: 9000);
        notice.Text.ShouldNotBeEmpty();
        notice.Observe(world: null, survivor: "", now: 12_999);
        notice.Text.ShouldNotBeEmpty();
        notice.Observe(world: null, survivor: "", now: 13_000);
        notice.Text.ShouldBeEmpty();
    }

    /// <summary>
    /// The survivor can come before the guest has its first view of the run. Then no card shows, and the sentence is
    /// the one of a new control and not the one of a spectator.
    /// </summary>
    [Fact]
    public void Join_SurvivorBeforeTheFirstView_NamesTheSurvivor()
    {
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 1);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        FoundationCoordinator late = room.Knock(sender: 2);
        room.Exchange(sender: 2, guest: late);
        session.Snapshot.Participants.ShouldContain(elementPredicate: row => !row.Ready);
        string recruit = LateJoinBench.Recruit(session: session);
        session.Population.Leases.ShouldContain(elementPredicate: row => row.PlayerId == "guest2"
                && row.SurvivorId == recruit);
        LateJoinBench.Pulse(room: room, senders: 2);
        late.Entry.ShouldBe(expected: EntryKind.Waiting);
        var screen = new FoundationSpectator(copy: CampClockTests.Copy());
        LateJoinBench.Look(screen: screen, guest: late, now: 0);
        (screen.CanDrive, screen.TransferNotice).ShouldBe(expected: (true, "You now control Survivor "
                + RunPopulation.Ordinal(id: recruit) + "."));
    }

    /// <summary>A survivor that a goodbye makes free goes to the first watcher in the same revision.</summary>
    [Fact]
    public void Goodbye_TwoWatchers_TheFirstOneGetsTheSurvivor()
    {
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 2);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        FoundationCoordinator leaving = room.Join(sender: 2);
        FoundationCoordinator first = room.Join(sender: 3);
        FoundationCoordinator second = room.Join(sender: 4);
        SuccessionWait[] queue = [.. session.Publication.Succession.Waiting];
        queue.Select(selector: ticket => (ticket.BindingId, ticket.Epoch, ticket.Slot)).ShouldBe(
                expected: [(first.BindingId, 0L, 3), (second.BindingId, 0L, 4)]);
        long revision = session.Snapshot.Revision;
        session.RemoveParticipant(bindingId: leaving.BindingId).ShouldBeTrue();
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        session.Population.FindLivingControl(bindingId: first.BindingId).ShouldNotBeNull().SurvivorId.ShouldBe(
                expected: "survivor-02");
        session.Publication.Succession.Waiting.ShouldBe(expected: [queue[1]]);
        session.RemoveParticipant(bindingId: second.BindingId).ShouldBeTrue();
        session.Publication.Succession.Waiting.ShouldBeEmpty();
    }

    /// <summary>
    /// A player comes back over its own silent connection while another one waits. It keeps survivor, number and
    /// things, and the one who waits keeps its place and gets the next recruit.
    /// </summary>
    [Fact]
    public void SilentReturn_WithAWaitingPlayer_KeepsSurvivorAndQueue()
    {
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 2);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        FoundationCoordinator old = room.Join(sender: 2);
        FoundationCoordinator waiting = room.Join(sender: 3);
        SuccessionWait ticket = session.Publication.Succession.Waiting.ShouldHaveSingleItem();
        ticket.ShouldBe(expected: new SuccessionWait(bindingId: waiting.BindingId, epoch: 0, slot: 3, at: ticket.At));
        InventoryItem[] things = [.. session.Inventory.CarriedBy(survivorId: "survivor-02")];
        room.Time += 2001;
        waiting.Update(elapsedMilliseconds: 500);
        LateJoinBench.Pulse(room: room, senders: 3);
        FoundationCoordinator back = room.Knock(sender: 5, player: "guest2");
        for (int pulse = 0; pulse < 4; pulse++)
        {
            room.Exchange(sender: 5, guest: back);
            session.Population.FindLease(bindingId: waiting.BindingId).ShouldBeNull();
            session.Publication.Succession.Waiting.ShouldBe(expected: [ticket]);
            session.Population.Leases.Single(predicate: row => row.SurvivorId is "survivor-02").PlayerId.ShouldBe(
                    expected: "guest2");
        }

        (back.Ready, back.Entry).ShouldBe(expected: (true, EntryKind.Returned));
        ControlLease lease = session.Population.FindLivingControl(bindingId: back.BindingId).ShouldNotBeNull();
        (lease.SurvivorId, lease.Slot).ShouldBe(expected: ("survivor-02", 2));
        session.Population.FindLease(bindingId: old.BindingId).ShouldBeNull();
        session.Inventory.CarriedBy(survivorId: "survivor-02").ShouldBe(expected: things);
        string recruit = LateJoinBench.Recruit(session: session);
        session.Population.FindLivingControl(bindingId: waiting.BindingId).ShouldNotBeNull().SurvivorId.ShouldBe(
                expected: recruit);
    }

    /// <summary>
    /// A player leaves, or its connection is lost, and the one who waits gets its survivor. When the player comes back
    /// it gets another free one and reads that the old one is taken, or it waits when nobody is free.
    /// </summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public void ReturnAfterGoodbye_SurvivorGivenToTheQueue_GivesAnotherOne(bool lost, bool free)
    {
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 2);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        _ = room.Join(sender: 2);
        FoundationCoordinator waiting = room.Join(sender: 3);
        if (lost)
        {
            room.Time += 9999;
            waiting.Update(elapsedMilliseconds: 500);
            LateJoinBench.Pulse(room: room, senders: 3);
            room.Time += 1;
            room.Host.Update(elapsedMilliseconds: 0);
        }
        else
        {
            room.Leave(sender: 2);
        }

        session.Population.FindLivingControl(bindingId: waiting.BindingId).ShouldNotBeNull().SurvivorId.ShouldBe(
                expected: "survivor-02");
        string? recruit = free ? LateJoinBench.Recruit(session: session) : null;
        FoundationCoordinator back = room.Enter(sender: 5, player: "guest2");
        back.Entry.ShouldBe(expected: free ? EntryKind.AssignedTaken : EntryKind.Waiting);
        (session.Population.FindLivingControl(bindingId: back.BindingId)?.SurvivorId).ShouldBe(expected: recruit);
        session.Publication.Succession.Waiting.Length.ShouldBe(expected: free ? 0 : 1);
    }

    /// <summary>Only a taken binding, a player who is there, and a full or lost run refuse a player.</summary>
    [Fact]
    public void AddParticipant_WithoutAFreeSurvivor_RefusesOnlyWhoCannotCome()
    {
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 1);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        bool Add(string binding, string player)
        {
            return session.AddParticipant(bindingId: binding, playerId: player, actorId: binding + "-actor",
                    label: player);
        }

        Add(binding: "one", player: "first").ShouldBeTrue();
        Add(binding: "one", player: "second").ShouldBeFalse();
        Add(binding: "two", player: "first").ShouldBeFalse();
        Add(binding: "two", player: "host").ShouldBeFalse();
        Add(binding: " ", player: "second").ShouldBeFalse();
        session.HasPlace.ShouldBeTrue();
        Add(binding: "two", player: "second").ShouldBeTrue();
        Add(binding: "three", player: "third").ShouldBeTrue();
        (session.HasPlace, session.IsFull).ShouldBe(expected: (false, true));
        Add(binding: "four", player: "fourth").ShouldBeFalse();
        session.RemoveParticipant(bindingId: "one").ShouldBeTrue();
        CampDefeatTests.Batter(session: session, health: 0);
        session.HasPlace.ShouldBeFalse();
        Add(binding: "four", player: "fourth").ShouldBeFalse();
    }

    /// <summary>
    /// Two players say hello in one update of the host. With two free survivors they get two different ones, with one
    /// free survivor one has it and the other waits. It holds for both orders and for many runs.
    /// </summary>
    [Theory]
    [InlineData(2, 3)]
    [InlineData(3, 2)]
    public void Phase09_E032_TwoJoinsInOneMoment_GetTwoSurvivors(int first, int second)
    {
        ParallelEnumerable.Range(start: 0, count: 50).ForAll(action: _ =>
        {
            SurvivorsPublicationTests.Room room = LateJoinBench.Meet(living: 3, senders: [first, second]);
            FoundationSession session = room.Host.Session.ShouldNotBeNull();
            session.Population.Leases.Select(selector: lease => lease.SurvivorId).ShouldBe(
                    expected: ["survivor-01", "survivor-02", "survivor-03"], ignoreOrder: true);
            new[] { first, second }.Select(selector: sender => room.Guest(sender: sender).Entry).ShouldBe(
                    expected: [EntryKind.Assigned, EntryKind.Assigned]);

            room = LateJoinBench.Meet(living: 2, senders: [first, second]);
            session = room.Host.Session.ShouldNotBeNull();
            (room.Guest(sender: first).Entry, room.Guest(sender: second).Entry).ShouldBe(
                    expected: (EntryKind.Assigned, EntryKind.Waiting));
            session.Population.Leases.Select(selector: lease => (lease.PlayerId, lease.SurvivorId)).ShouldBe(
                    expected: [("host", "survivor-01"), ("guest" + first, "survivor-02")]);
            session.Publication.Succession.Waiting.ShouldHaveSingleItem().BindingId.ShouldBe(
                    expected: room.Guest(sender: second).BindingId);
        });
    }

    /// <summary>
    /// The card of a player who waits says so, has no Respawn and starts at its first button. After a later death the
    /// same player has the normal card.
    /// </summary>
    [Fact]
    public void SpectatorCard_WaitingAndLaterDead_HasRespawnOnlyAfterTheDeath()
    {
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 2);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        _ = room.Join(sender: 2);
        FoundationCoordinator late = room.Enter(sender: 3);
        var screen = new FoundationSpectator(copy: CampClockTests.Copy());
        LateJoinBench.Look(screen: screen, guest: late, now: 0);
        (screen.Waiting, screen.CanRespawn, screen.FirstChoice).ShouldBe(
                expected: (true, false, SpectatorChoice.Previous));
        screen.Copy.Text(id: "spectator.waiting-note").ShouldBe(expected: "You get the next free survivor.");
        string recruit = LateJoinBench.Recruit(session: session);
        room.Exchange(sender: 3, guest: late, elapsed: 100);
        LateJoinBench.Pulse(room: room, senders: 3);
        LateJoinBench.Look(screen: screen, guest: late, now: 100);
        (screen.Waiting, screen.Visible).ShouldBe(expected: (false, false));
        CampDefeatTests.Slay(session: session, victims: recruit);
        room.Exchange(sender: 3, guest: late, elapsed: (long)session.Definitions.RespawnDelay);
        LateJoinBench.Pulse(room: room, senders: 3);
        LateJoinBench.Look(screen: screen, guest: late, now: 2000);
        (screen.Visible, screen.Waiting, screen.CanRespawn, screen.FirstChoice).ShouldBe(
                expected: (true, false, true, SpectatorChoice.Next));
    }

    /// <summary>
    /// The host handles the first message of a guest in the same update that goes over the dawn. The new day is the one
    /// of a run without this guest: its events, plants, wildlife and waves are equal, and the dawn came once.
    /// </summary>
    [Fact]
    public void Phase09_E042_JoinInTheDawnStep_RepeatsNothing()
    {
        FoundationSession evening = LateJoinBench.Short();
        CampSafetyTests.StepTo(session: evening, elapsed: LateJoinBench.ShortDay - 100);
        SavedRun saved = LateJoinBench.Saved(session: evening);
        var alone = new SurvivorsPublicationTests.Room(saved: saved);
        var joined = new SurvivorsPublicationTests.Room(saved: saved);
        LateJoinBench.Hello(room: joined, sender: 2);
        foreach (SurvivorsPublicationTests.Room room in new[] { alone, joined })
        {
            room.Host.Update(elapsedMilliseconds: 200);
            FoundationSession session = room.Host.Session.ShouldNotBeNull();
            session.Publication.Camp.Clock.Day.ShouldBe(expected: 2);
            LateJoinBench.Dawns(session: session).ShouldBe(expected: [LateJoinBench.ShortDay]);
        }

        joined.Host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 2);
        LateJoinBench.Day(room: joined).ShouldBe(expected: LateJoinBench.Day(room: alone));
        LateJoinBench.Pulse(room: joined, senders: 2);
        joined.Guest(sender: 2).Ready.ShouldBeTrue();
        joined.Host.Update(elapsedMilliseconds: 1000);
        LateJoinBench.Dawns(session: joined.Host.Session.ShouldNotBeNull()).ShouldBe(
                expected: [LateJoinBench.ShortDay]);
    }

    /// <summary>
    /// A run is saved in the step of a dawn. The first run goes on, and the save is loaded and hosted. Both play the
    /// day and a night with a wave, and a guest comes into the loaded one in the update of the next dawn. The two new
    /// days are equal, and each of the two dawns came once in both runs.
    /// </summary>
    [Fact]
    public void SavedAtDawn_LoadedAndJoinedAtTheNextDawn_EqualsTheRunThatWentOn()
    {
        FoundationSession evening = LateJoinBench.Short();
        CampSafetyTests.StepTo(session: evening, elapsed: LateJoinBench.ShortDay - 100);
        var first = new SurvivorsPublicationTests.Room(saved: LateJoinBench.Saved(session: evening));
        first.Host.Update(elapsedMilliseconds: 200);
        var loaded = new SurvivorsPublicationTests.Room(saved: LateJoinBench.Saved(
                session: first.Host.Session.ShouldNotBeNull()));
        SurvivorsPublicationTests.Room[] rooms = [first, loaded];
        foreach (SurvivorsPublicationTests.Room room in rooms)
        {
            LateJoinBench.Dawns(session: room.Host.Session.ShouldNotBeNull()).ShouldBe(
                    expected: [LateJoinBench.ShortDay]);
        }

        for (long at = LateJoinBench.ShortDay + 100; at + 1000 < 2 * LateJoinBench.ShortDay; at += 1000)
        {
            first.Host.Update(elapsedMilliseconds: 1000);
            loaded.Host.Update(elapsedMilliseconds: 1000);
            LateJoinBench.Day(room: loaded).ShouldBe(expected: LateJoinBench.Day(room: first));
            LateJoinBench.Dawns(session: loaded.Host.Session.ShouldNotBeNull()).ShouldNotContain(
                    elementPredicate: dawn => dawn != LateJoinBench.ShortDay);
        }

        LateJoinBench.Hello(room: loaded, sender: 2);
        foreach (SurvivorsPublicationTests.Room room in rooms)
        {
            room.Host.Update(elapsedMilliseconds: 1000);
            FoundationSession session = room.Host.Session.ShouldNotBeNull();
            (session.Publication.ElapsedMilliseconds, session.Publication.Camp.Clock.Day,
                    session.Publication.Campaign.LastNightDay).ShouldBe(
                            expected: (2 * LateJoinBench.ShortDay + 100, 3, 2));
            LateJoinBench.Dawns(session: session).ShouldBe(expected: [2 * LateJoinBench.ShortDay]);
        }

        loaded.Host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 2);
        LateJoinBench.Day(room: loaded).ShouldBe(expected: LateJoinBench.Day(room: first));
    }

    /// <summary>
    /// The host walks out and back, and then a late guest walks over the same ground. Known ground stays as it is, and
    /// the guest has it from its first view on. The third survivor of the camp has found its place before.
    /// </summary>
    [Fact]
    public void Phase09_E043_KnownGround_KeepsTheSpans()
    {
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 3);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        room.Host.Update(elapsedMilliseconds: 30_000);
        LateJoinBench.Ground(session: session)[^2].ShouldBe(expected: -32_000);
        LateJoinBench.Walk(room: room, binding: "local", direction: -1, sequence: 1);
        room.Host.Update(elapsedMilliseconds: 20_000);
        long[] known = LateJoinBench.Ground(session: session);
        known[^2].ShouldBe(expected: -84_000);
        LateJoinBench.Walk(room: room, binding: "local", direction: 1, sequence: 2);
        room.Host.Update(elapsedMilliseconds: 20_000);
        LateJoinBench.Ground(session: session).ShouldBe(expected: known);
        LateJoinBench.Walk(room: room, binding: "local", direction: 0, sequence: 3);
        FoundationCoordinator late = room.Enter(sender: 2);
        LateJoinBench.Ground(guest: late).ShouldBe(expected: known);
        LateJoinBench.Walk(room: room, binding: late.BindingId, direction: -1, sequence: 1);
        string own = session.Population.FindLivingControl(bindingId: late.BindingId).ShouldNotBeNull().SurvivorId;
        long from = SurvivorsMeleeTests.Survivor(session: session, id: own).PositionSubunits;
        room.Host.Update(elapsedMilliseconds: 15_000);
        LateJoinBench.Pulse(room: room, senders: 2);
        SurvivorsMeleeTests.Survivor(session: session, id: own).PositionSubunits.ShouldBe(expected: from - 45_000);
        LateJoinBench.Ground(session: session).ShouldBe(expected: known);
        LateJoinBench.Ground(guest: late).ShouldBe(expected: known);
    }

    /// <summary>
    /// Two players walk away from each other at both ends of the known ground in one step. Both stretches are known to
    /// the host, to the guest and to a player who only watches.
    /// </summary>
    [Fact]
    public void Phase09_E044_TwoPlayersInOneStep_AreBothRecorded()
    {
        SurvivorsPublicationTests.Room room = LateJoinBench.Camp(living: 2);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationCoordinator watcher = room.Enter(sender: 3);
        watcher.Entry.ShouldBe(expected: EntryKind.Waiting);
        string other = session.Population.FindLivingControl(bindingId: guest.BindingId).ShouldNotBeNull().SurvivorId;
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: SurvivorsMeleeTests.Owner, x: -60_000);
            CampSafetyTests.Move(root: root, id: other, x: 60_000);
        });
        LateJoinBench.Walk(room: room, binding: "local", direction: -1, sequence: 1);
        LateJoinBench.Walk(room: room, binding: guest.BindingId, direction: 1, sequence: 1);
        LateJoinBench.Ground(session: session)[2..].ShouldBe(expected: [-32_000, 24_000]);
        room.Host.Update(elapsedMilliseconds: 1000);
        long[] known = LateJoinBench.Ground(session: session);
        known[2..].ShouldBe(expected: [-87_000, -36_000, -32_000, 24_000, 36_000, 87_000]);
        LateJoinBench.Pulse(room: room, senders: [2, 3]);
        LateJoinBench.Ground(guest: guest).ShouldBe(expected: known);
        LateJoinBench.Ground(guest: watcher).ShouldBe(expected: known);
    }

    /// <summary>
    /// In a night with a wave a player comes in who only watches. It adds no survivor and no item and explores nothing.
    /// Nothing that it gets has the name or the place of a portal, of a zombie or of the body of a zombie that nobody
    /// has seen, and nothing has a fact of the waves. The rule files are for everybody, so their packed parts are left
    /// out.
    /// </summary>
    [Fact]
    public void Watcher_JoiningAtNight_ChangesAndLearnsNothing()
    {
        FoundationSession night = LateJoinBench.Short();
        CampDefeatTests.Slay(session: night, victims: [.. night.Population.Ordinary().Skip(count: 2).Select(
                selector: survivor => survivor.Id)]);
        CampSafetyTests.StepTo(session: night, elapsed: LateJoinBench.ShortDay + 90_000);
        while (night.Publication.Campaign.Zombies.IsEmpty
                && night.LocalWorld.elapsedMilliseconds < 2 * LateJoinBench.ShortDay)
        {
            night.Step(elapsedMilliseconds: 500);
        }

        var room = new SurvivorsPublicationTests.Room(saved: LateJoinBench.Saved(session: night));
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        _ = room.Join(sender: 2);
        (RunInventory items, RunCampaign campaign, string[] people) = (session.Inventory, session.Publication.Campaign,
                [.. session.Population.Survivors.Select(selector: survivor => survivor.Id)]);
        campaign.Zombies.ShouldNotBeEmpty();
        FoundationCoordinator watcher = room.Enter(sender: 3);
        watcher.Entry.ShouldBe(expected: EntryKind.Waiting);
        session.Inventory.ShouldBeSameAs(expected: items);
        session.Publication.Campaign.ShouldBeSameAs(expected: campaign);
        session.Population.Survivors.Select(selector: survivor => survivor.Id).ShouldBe(expected: people);
        const string Body = "zombie-900001";
        HostileRowsTests.Enter(session: session, arrivals: [(HostileRowsTests.Zombie(definitions: session.Definitions,
                id: Body, role: "shambler", x: -234_567) with { Health = 0 }, [])]);
        room.Exchange(sender: 3, guest: watcher, elapsed: 500);
        LateJoinBench.Pulse(room: room, senders: 3);

        string sent = string.Join(separator: '\n', values: room.History.Where(predicate: packet => packet.Peer == 3)
                .Select(selector: packet => Encoding.UTF8.GetString(bytes: packet.Payload)).Where(predicate: text =>
                        !text.Contains(value: "\"Kind\":\"document-part\"", comparisonType: StringComparison.Ordinal))
                .Append(
                        element: watcher.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull().GetRawText()));
        sent.ShouldContain(expected: "\"Explored\"");
        string known = Encoding.UTF8.GetString(bytes: session.CaptureRunSnapshot());
        RunPublication root = session.Publication;
        TerritoryPortal[] portals = [.. root.Camp.Territory.Portals.Where(predicate: portal =>
                !ExploredGround.Contains(campaign: root.Campaign, x: portal.X))];
        portals.Length.ShouldBeGreaterThan(expected: 0);
        string[] names =
        [
            .. campaign.Zombies.Select(selector: zombie => zombie.Id), .. portals.Select(selector: portal => portal.Id),
            Body, root.Loot.Deaths[key: Body].CorpseId, campaign.Secret, .. _hidden,
        ];
        foreach (string hidden in names)
        {
            known.Contains(value: hidden, comparisonType: StringComparison.Ordinal).ShouldBeTrue(
                    customMessage: hidden);
            sent.Contains(value: hidden, comparisonType: StringComparison.OrdinalIgnoreCase).ShouldBeFalse(
                    customMessage: hidden);
        }

        foreach (long place in portals.Select(selector: portal => portal.X).Append(element: root.Loot.Targets[
                key: root.Loot.Deaths[key: Body].CorpseId].Anchor.Contact.X))
        {
            Regex.IsMatch(input: sent, pattern: FormattableString.Invariant(formattable: $@"(?<![\d-]){place}(?!\d)"),
                    options: RegexOptions.None, matchTimeout: TimeSpan.FromSeconds(value: 10)).ShouldBeFalse(
                            customMessage: place.ToString(provider: CultureInfo.InvariantCulture));
        }
    }

    /// <summary>Members of a run that no guest gets.</summary>
    private static readonly string[] _hidden = ["\"Secret\"", "\"Waves\"", "\"NextTrigger\"", "\"Warriors\""];
}
