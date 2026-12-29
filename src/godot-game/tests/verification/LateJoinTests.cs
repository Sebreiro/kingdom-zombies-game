using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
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
        FoundationCoordinator late = room.Enter(sender: 3);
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
        FoundationCoordinator back = room.Enter(sender: 5, player: "guest2");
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
    /// Two players say hello in one update of the host. With two free survivors they get two different ones, with one
    /// free survivor one has it and the other waits. It holds for both orders and for many runs.
    /// </summary>
    [Theory]
    [InlineData(2, 3)]
    [InlineData(3, 2)]
    public void Phase09_E032_TwoJoinsInOneMoment_GetTwoSurvivors(int first, int second)
    {
        for (int run = 0; run < 50; run++)
        {
            SurvivorsPublicationTests.Room room = Meet(living: 3, senders: [first, second]);
            FoundationSession session = room.Host.Session.ShouldNotBeNull();
            session.Population.Leases.Select(selector: lease => lease.SurvivorId).ShouldBe(
                    expected: ["survivor-01", "survivor-02", "survivor-03"], ignoreOrder: true);
            new[] { first, second }.Select(selector: sender => room.Guest(sender: sender).Entry).ShouldBe(
                    expected: [EntryKind.Assigned, EntryKind.Assigned]);

            room = Meet(living: 2, senders: [first, second]);
            session = room.Host.Session.ShouldNotBeNull();
            (room.Guest(sender: first).Entry, room.Guest(sender: second).Entry).ShouldBe(
                    expected: (EntryKind.Assigned, EntryKind.Waiting));
            session.Population.Leases.Select(selector: lease => (lease.PlayerId, lease.SurvivorId)).ShouldBe(
                    expected: [("host", "survivor-01"), ("guest" + first, "survivor-02")]);
            session.Publication.Succession.Waiting.ShouldHaveSingleItem().BindingId.ShouldBe(
                    expected: room.Guest(sender: second).BindingId);
        }
    }

    /// <summary>Every free survivor can be the one, and each draw moves the saved position of the stream.</summary>
    [Fact]
    public void Draw_TwoHundredRuns_ChoosesEachFreeSurvivor()
    {
        var chosen = new HashSet<string>(comparer: StringComparer.Ordinal);
        for (int run = 0; run < 200; run++)
        {
            FoundationSession session = Run(secret: "run-" + run);
            session.Population.Candidates().Length.ShouldBe(expected: 5);
            string survivor = Come(session: session, player: "guest", kind: EntryKind.Assigned);
            _ = chosen.Add(item: survivor);
            session.Publication.Succession.DrawPosition.ShouldBeGreaterThanOrEqualTo(expected: 1);
        }

        chosen.Order(comparer: StringComparer.Ordinal).ShouldBe(
                expected: ["survivor-02", "survivor-03", "survivor-04", "survivor-05", "survivor-06"]);
    }

    /// <summary>
    /// The same run draws the same survivors for the same players, also when it was saved and loaded between two joins.
    /// </summary>
    [Fact]
    public void Draw_SameRunSavedOrNot_GivesTheSameSurvivors()
    {
        for (int run = 0; run < 20; run++)
        {
            FoundationSession one = Run(secret: "run-" + run);
            FoundationSession two = Run(secret: "run-" + run);
            string first = Come(session: one, player: "a", kind: EntryKind.Assigned);
            Come(session: two, player: "a", kind: EntryKind.Assigned).ShouldBe(expected: first);
            FoundationSession opened = RunResumeTests.Open(session: two);
            opened.Publication.Succession.DrawPosition.ShouldBe(expected: one.Publication.Succession.DrawPosition);
            one.RemoveParticipant(bindingId: "a").ShouldBeTrue();
            string second = Come(session: one, player: "b", kind: EntryKind.Assigned);
            Come(session: opened, player: "b", kind: EntryKind.Assigned).ShouldBe(expected: second);
        }
    }

    /// <summary>Nothing is drawn when only one survivor is free, or when the player gets its own one back.</summary>
    [Fact]
    public void Draw_OneFreeOrTheOwnSurvivor_LeavesThePosition()
    {
        FoundationSession session = Camp(living: 2).Host.Session.ShouldNotBeNull();
        Come(session: session, player: "only", kind: EntryKind.Assigned).ShouldBe(expected: "survivor-02");
        session.Publication.Succession.DrawPosition.ShouldBe(expected: 0);

        session = Run(secret: "own");
        string own = Come(session: session, player: "guest", kind: EntryKind.Assigned);
        long position = session.Publication.Succession.DrawPosition;
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        session.Population.Candidates().Length.ShouldBe(expected: 5);
        session.AddParticipant(bindingId: "again", playerId: "guest", actorId: "again", label: "guest").ShouldBeTrue();
        session.Population.FindLease(bindingId: "again").ShouldNotBeNull().SurvivorId.ShouldBe(expected: own);
        session.Publication.Succession.DrawPosition.ShouldBe(expected: position);
    }

    /// <summary>
    /// A join moves only its own stream. A run in which somebody came and went finds the same loot and wildlife and
    /// plans the same waves as a run that stayed alone.
    /// </summary>
    [Fact]
    public void Draw_AJoin_MovesNoOtherStream()
    {
        FoundationSession alone = Run(secret: "streams");
        FoundationSession visited = Run(secret: "streams");
        _ = Come(session: visited, player: "guest", kind: EntryKind.Assigned);
        visited.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        visited.Publication.Succession.DrawPosition.ShouldBeGreaterThan(expected: 0);
        alone.Publication.Succession.DrawPosition.ShouldBe(expected: 0);
        foreach (FoundationSession session in new[] { alone, visited })
        {
            for (int step = 0; step < 130; step++)
            {
                session.Step(elapsedMilliseconds: 10_000);
            }
        }

        RunPublication late = alone.Publication;
        (late.Camp.Clock.Day, late.Camp.Resources.WildlifeDraw > 0, late.Campaign.NextTrigger > 0).ShouldBe(
                expected: (2, true, true));
        World(session: visited).ShouldBe(expected: World(session: alone));
    }

    /// <summary>The parts of a saved run that hold the world.</summary>
    private static readonly string[] _parts = ["World", "Inventory", "Combat", "Loot", "Camp", "Campaign"];

    /// <summary>
    /// Hosts a run in which only the first survivors live. The host stands at the main building, where it can buy a
    /// recruit. The rules are those of the game, or the small ones of the tests, which are ready much sooner.
    /// </summary>
    private static SurvivorsPublicationTests.Room Camp(int living, bool small = false)
    {
        var room = new SurvivorsPublicationTests.Room(read: small ? null : SurvivorsLoadTests.Resource);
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

    /// <summary>Starts a run with the rules of the game. The same secret gives the same run.</summary>
    private static FoundationSession Run(string secret)
    {
        return FoundationSession.CreateFromResources(sessionId: "late", playerId: "host", actorId: "actor",
                secret: secret, read: SurvivorsLoadTests.Resource);
    }

    /// <summary>
    /// Lets a player in under its own name, without a link that a test gave it, and gives the survivor it got.
    /// </summary>
    private static string Come(FoundationSession session, string player, EntryKind kind)
    {
        session.AddParticipant(bindingId: player, playerId: player, actorId: player + "-actor", label: player)
                .ShouldBeTrue();
        session.MarkReady(bindingId: player).ShouldBeTrue();
        SessionEntry.Of(session: session, bindingId: player).ShouldBe(expected: kind);
        return session.Population.FindLivingControl(bindingId: player).ShouldNotBeNull().SurvivorId;
    }

    /// <summary>Hosts a run in which the first messages of all senders arrive for one update of the host.</summary>
    private static SurvivorsPublicationTests.Room Meet(int living, int[] senders)
    {
        SurvivorsPublicationTests.Room room = Camp(living: living, small: true);
        foreach (int sender in senders)
        {
            room.Knock(sender: sender).Update(elapsedMilliseconds: 0);
            room.HostPort.Raw(sender: sender, payload: room.GuestPort(sender: sender).WireSent.ShouldHaveSingleItem()
                    .Payload);
            room.GuestPort(sender: sender).WireSent.Clear();
        }

        room.Host.Update(elapsedMilliseconds: 0);
        room.Host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 1 + senders.Length);
        Pulse(room: room, senders: senders);
        return room;
    }

    /// <summary>Gives all that belongs to the world of a run, without its players.</summary>
    private static string World(FoundationSession session)
    {
        JsonObject run = JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
        return string.Join(separator: "\n", values: _parts.Select(
                selector: part => run[part].ShouldNotBeNull().ToJsonString()));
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
