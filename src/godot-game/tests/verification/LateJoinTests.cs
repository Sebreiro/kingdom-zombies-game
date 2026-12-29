using System;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Hud;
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
        SurvivorsPublicationTests.Room room = Camp(living: 2);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        _ = room.Join(sender: 2);
        FoundationCoordinator late = room.Join(sender: 3);
        (late.Entry, SessionEntry.Of(session: session, bindingId: late.BindingId)).ShouldBe(
                expected: (EntryKind.Waiting, EntryKind.Waiting));
        session.Population.FindLease(bindingId: late.BindingId).ShouldBeNull();
        var screen = new FoundationSpectator(copy: CampClockTests.Copy());
        Look(screen: screen, guest: late, now: 0);
        (screen.Visible, screen.CanDrive, screen.CanRespawn, screen.Status).ShouldBe(
                expected: (true, false, false, "Waiting for a survivor"));
        screen.TransferNotice.ShouldBe(expected: "No free survivor. You are spectating.");
        RunWorld world = session.Publication.World;
        screen.Camera.ShouldBe(expected: (world.MainBuilding.X - world.Origin.X) * 16 / 1000d);
        screen.BeginRequest(epoch: 0, sequence: 1).ShouldBeFalse();
        Look(screen: screen, guest: late, now: 3999);
        screen.TransferNotice.ShouldNotBeEmpty();
        Look(screen: screen, guest: late, now: 4000);
        screen.TransferNotice.ShouldBeEmpty();
        screen.Cycle(previous: false).ShouldBeTrue();
        Look(screen: screen, guest: late, now: 4001);
        screen.Camera.ShouldBe(expected: SurvivorsMeleeTests.Survivor(session: session, id: screen.Followed
                .ShouldNotBeNull().Survivor).PositionSubunits * 16 / 1000d);

        string recruit = Recruit(session: session);
        session.Population.FindLivingControl(bindingId: late.BindingId).ShouldNotBeNull().SurvivorId.ShouldBe(
                expected: recruit);
        session.Publication.Succession.Waiting.ShouldBeEmpty();
        room.Exchange(sender: 3, guest: late, elapsed: 100);
        Pulse(room: room, senders: 3);
        Look(screen: screen, guest: late, now: 5000);
        (screen.CanDrive, screen.Visible).ShouldBe(expected: (true, false));
        screen.TransferNotice.ShouldBe(expected: "You now control Survivor " + RunPopulation.Ordinal(id: recruit)
                + ".");
    }

    /// <summary>
    /// The survivor can come before the guest has its first view of the run. Then no card shows, and the sentence is
    /// the one of a new control and not the one of a spectator.
    /// </summary>
    [Fact]
    public void Join_SurvivorBeforeTheFirstView_NamesTheSurvivor()
    {
        SurvivorsPublicationTests.Room room = Camp(living: 1);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        FoundationCoordinator late = room.Knock(sender: 2);
        room.Exchange(sender: 2, guest: late);
        session.Snapshot.Participants.ShouldContain(elementPredicate: row => !row.Ready);
        string recruit = Recruit(session: session);
        session.Population.Leases.ShouldContain(elementPredicate: row => row.PlayerId == "guest2"
                && row.SurvivorId == recruit);
        Pulse(room: room, senders: 2);
        late.Entry.ShouldBe(expected: EntryKind.Waiting);
        var screen = new FoundationSpectator(copy: CampClockTests.Copy());
        Look(screen: screen, guest: late, now: 0);
        (screen.CanDrive, screen.TransferNotice).ShouldBe(expected: (true, "You now control Survivor "
                + RunPopulation.Ordinal(id: recruit) + "."));
    }

    /// <summary>A survivor that a goodbye makes free goes to the first watcher in the same revision.</summary>
    [Fact]
    public void Goodbye_TwoWatchers_TheFirstOneGetsTheSurvivor()
    {
        SurvivorsPublicationTests.Room room = Camp(living: 2);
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
        SurvivorsPublicationTests.Room room = Camp(living: 2);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        FoundationCoordinator old = room.Join(sender: 2);
        FoundationCoordinator waiting = room.Join(sender: 3);
        SuccessionWait ticket = session.Publication.Succession.Waiting.ShouldHaveSingleItem();
        ticket.ShouldBe(expected: new SuccessionWait(bindingId: waiting.BindingId, epoch: 0, slot: 3, at: ticket.At));
        InventoryItem[] things = [.. session.Inventory.CarriedBy(survivorId: "survivor-02")];
        room.Time += 2001;
        waiting.Update(elapsedMilliseconds: 500);
        Pulse(room: room, senders: 3);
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
        string recruit = Recruit(session: session);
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
        SurvivorsPublicationTests.Room room = Camp(living: 2);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        _ = room.Join(sender: 2);
        FoundationCoordinator waiting = room.Join(sender: 3);
        if (lost)
        {
            room.Time += 9999;
            waiting.Update(elapsedMilliseconds: 500);
            Pulse(room: room, senders: 3);
            room.Time += 1;
            room.Host.Update(elapsedMilliseconds: 0);
        }
        else
        {
            room.Leave(sender: 2);
        }

        session.Population.FindLivingControl(bindingId: waiting.BindingId).ShouldNotBeNull().SurvivorId.ShouldBe(
                expected: "survivor-02");
        string? recruit = free ? Recruit(session: session) : null;
        FoundationCoordinator back = room.Join(sender: 5, player: "guest2");
        back.Entry.ShouldBe(expected: free ? EntryKind.AssignedTaken : EntryKind.Waiting);
        session.Population.FindLivingControl(bindingId: back.BindingId)?.SurvivorId.ShouldBe(expected: recruit);
        session.Publication.Succession.Waiting.Length.ShouldBe(expected: free ? 0 : 1);
    }

    /// <summary>Only a taken binding, a player who is there, and a full or lost run refuse a player.</summary>
    [Fact]
    public void AddParticipant_WithoutAFreeSurvivor_RefusesOnlyWhoCannotCome()
    {
        SurvivorsPublicationTests.Room room = Camp(living: 1);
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
    /// Hosts a run with the rules of the game in which only the first survivors live. The host stands at the main
    /// building, where it can buy a recruit.
    /// </summary>
    private static SurvivorsPublicationTests.Room Camp(int living)
    {
        var room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        CampDefeatTests.Slay(session: session, victims: [.. session.Population.Ordinary().Skip(count: living).Select(
                selector: survivor => survivor.Id)]);
        session.Population.Ordinary().Length.ShouldBe(expected: living);
        RunWorld world = session.Publication.World;
        CampOrderTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root,
                id: SurvivorsMeleeTests.Owner, x: world.MainBuilding.X - world.Origin.X));
        return room;
    }

    /// <summary>The host buys a recruit at the main building. The purchase is one revision.</summary>
    private static string Recruit(FoundationSession session)
    {
        string[] before = [.. session.Population.Survivors.Select(selector: survivor => survivor.Id)];
        ControlLease host = session.Population.FindLivingControl(bindingId: "local").ShouldNotBeNull();
        _ = CampRecruitTests.Fund(session: session, amount: 12);
        long revision = session.Snapshot.Revision;
        CampRecruitTests.Recruit(session: session, sequence: 1, controller: new ItemActionController(
                sessionId: session.Snapshot.SessionId, bindingId: "local", generation: host.Generation)).ShouldBe(
                        expected: (CampActionStatus.Accepted, false));
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        return session.Population.Survivors.Select(selector: survivor => survivor.Id).Except(second: before,
                comparer: StringComparer.Ordinal).ShouldHaveSingleItem();
    }

    /// <summary>Lets messages go to and fro until each named guest has the present state.</summary>
    private static void Pulse(SurvivorsPublicationTests.Room room, params int[] senders)
    {
        for (int pulse = 0; pulse < 3; pulse++)
        {
            foreach (int sender in senders)
            {
                room.Exchange(sender: sender, guest: room.Guest(sender: sender));
            }
        }
    }

    /// <summary>Shows a guest what its game shows it, with a camera that stands somewhere else.</summary>
    private static void Look(FoundationSpectator screen, FoundationCoordinator guest, long now)
    {
        screen.Observe(readback: guest.ReadRunRender(), binding: guest.BindingId, now: now, center: 777, span: 640,
                entry: guest.Entry);
    }
}
