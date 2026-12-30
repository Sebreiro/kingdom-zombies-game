using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Notices;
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
        FoundationCoordinator guest = room.Enter(sender: 3);
        _ = room.Join(sender: 4);
        room.Leave(sender: 2);
        (guest.Entry, room.Host.Entry).ShouldBe(expected: (EntryKind.Assigned, null));
        string own = Own(guest: guest);
        (own is "survivor-02").ShouldBeFalse();
        Feed(session: session, survivor: own);
        string things = Things(session: session, survivor: own);
        int sender = 3;
        for (int visit = 1; visit <= 3; visit++)
        {
            room.Leave(sender: sender);
            session.Snapshot.Participants.Length.ShouldBe(expected: 2);
            string[] free = [.. session.Population.Candidates().Select(selector: survivor => survivor.Id)];
            (free[0], free.Contains(value: own, comparer: StringComparer.Ordinal)).ShouldBe(
                    expected: ("survivor-02", true));
            room.Host.Update(elapsedMilliseconds: 100);
            sender = 10 + visit;
            guest = room.Enter(sender: sender, player: "guest3");
            Own(guest: guest).ShouldBe(expected: own);
            guest.Entry.ShouldBe(expected: EntryKind.Returned);
            guest.Replica.Joined.ShouldNotBeNull().SessionName.ShouldBe(expected: "Old Mill");
            Things(session: session, survivor: own).ShouldBe(expected: things);
        }

        session.Population.Leases.Length.ShouldBe(expected: 3);
        SessionEntry.Of(session: session, bindingId: "nobody").ShouldBeNull();
    }

    /// <summary>
    /// The survivor of an absent player is free, so a new player takes it one moment before its owner is back. The
    /// owner gets another one and learns why. In the other order the owner has it. No survivor ever has two players.
    /// The new player was in the run before and had the same survivor, so it takes no other one.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Phase09_E034_SurvivorTakenByAnotherJoin_GivesADifferentOne(bool ownerFirst)
    {
        FoundationSession session = CampDefeatTests.Away();
        (string own, EntryKind? came) = Enter(session: session, player: "owner");
        came.ShouldBe(expected: EntryKind.Assigned);
        Leave(session: session, player: "owner");
        if (!ownerFirst)
        {
            SurvivorsDeathTests.Remember(session: session, player: "new", survivor: own);
        }

        (string survivor, EntryKind? kind) first = Enter(session: session, player: ownerFirst ? "owner" : "new");
        (string survivor, EntryKind? kind) second = Enter(session: session, player: ownerFirst ? "new" : "owner");
        first.ShouldBe(expected: (own, EntryKind.Returned));
        StringComparer.Ordinal.Equals(x: second.survivor, y: own).ShouldBeFalse();
        second.kind.ShouldBe(expected: ownerFirst ? EntryKind.Assigned : EntryKind.AssignedTaken);

        var room = new SurvivorsPublicationTests.Room();
        own = Own(guest: room.Enter(sender: 2, player: "owner"));
        room.Leave(sender: 2);
        if (!ownerFirst)
        {
            SurvivorsDeathTests.Remember(session: room.Host.Session.ShouldNotBeNull(), player: "new", survivor: own);
        }

        int owner = ownerFirst ? 3 : 4;
        FoundationCoordinator back = room.Knock(sender: owner, player: "owner");
        FoundationCoordinator other = room.Knock(sender: 7 - owner, player: "new");
        back.Update(elapsedMilliseconds: 0);
        other.Update(elapsedMilliseconds: 0);
        foreach (int sender in new[] { 3, 4 })
        {
            room.HostPort.Raw(sender: sender, payload: room.GuestPort(sender: sender).WireSent.ShouldHaveSingleItem()
                    .Payload);
            room.GuestPort(sender: sender).WireSent.Clear();
        }

        room.Host.Update(elapsedMilliseconds: 0);
        for (int pulse = 0; pulse < 3; pulse++)
        {
            room.Exchange(sender: owner, guest: back);
            room.Exchange(sender: 7 - owner, guest: other);
        }

        (back.Entry, other.Entry).ShouldBe(expected: ownerFirst ? (EntryKind.Returned, EntryKind.Assigned)
                : (EntryKind.AssignedTaken, EntryKind.Returned));
        Own(guest: ownerFirst ? back : other).ShouldBe(expected: own);
        StringComparer.Ordinal.Equals(x: Own(guest: ownerFirst ? other : back), y: own).ShouldBeFalse();
    }

    /// <summary>
    /// The survivor died while its player was away, or the player left after its death and before the next survivor.
    /// Both times the player gets another one and learns that the old one is dead.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Return_SurvivorIsDead_GivesAnotherOne(bool away)
    {
        FoundationSession session = CampDefeatTests.Away();
        string dead = Enter(session: session, player: "owner").survivor;
        if (away)
        {
            Leave(session: session, player: "owner");
        }

        CampDefeatTests.Slay(session: session, victims: dead);
        if (!away)
        {
            session.Population.FindLivingControl(bindingId: "owner-1").ShouldBeNull();
            Leave(session: session, player: "owner");
        }

        (string next, EntryKind? kind) = Enter(session: session, player: "owner");
        kind.ShouldBe(expected: EntryKind.AssignedDead);
        StringComparer.Ordinal.Equals(x: next, y: dead).ShouldBeFalse();
        Leave(session: session, player: "owner");
        Enter(session: session, player: "owner").ShouldBe(expected: (next, EntryKind.Returned));
    }

    /// <summary>A player who died and took over another survivor comes back to the second one.</summary>
    [Fact]
    public void Return_AfterARespawn_GivesTheLastSurvivor()
    {
        FoundationSession session = CampDefeatTests.Away();
        string dead = Enter(session: session, player: "owner").survivor;
        long epoch = session.Population.FindLease(bindingId: "owner-1").ShouldNotBeNull().Generation;
        CampDefeatTests.Slay(session: session, victims: dead);
        session.Step(elapsedMilliseconds: (long)session.Definitions.RespawnDelay);
        session.RequestRespawns(requests: [new SuccessionRequest(sessionId: "combat", bindingId: "owner-1",
                deathGeneration: epoch, sequence: 1)]).ShouldHaveSingleItem().Status.ShouldBe(
                        expected: SuccessionStatus.Assigned);
        string second = session.Population.FindLivingControl(bindingId: "owner-1").ShouldNotBeNull().SurvivorId;
        Leave(session: session, player: "owner");
        Enter(session: session, player: "owner").ShouldBe(expected: (second, EntryKind.Returned));
    }

    /// <summary>The survivor keeps its role all the time, and it works for the camp while its player is away.</summary>
    [Fact]
    public void Return_Role_StaysAndWorksInTheAbsence()
    {
        FoundationSession session = CampRolesTests.Camp();
        _ = CampRecruitTests.Fund(session: session, amount: 40);
        CampRolesTests.Change(session: session, survivor: "survivor-02", role: "hunter", price: 15, sequence: 1)
                .Item1.ShouldBe(expected: CampActionStatus.Accepted);
        SurvivorsDeathTests.Remember(session: session, player: "owner", survivor: "survivor-02");
        for (int visit = 0; visit < 2; visit++)
        {
            Enter(session: session, player: "owner").survivor.ShouldBe(expected: "survivor-02");
            Watch(session: session, change: () => session.Step(elapsedMilliseconds: 1000));
            (decimal place, object? work) held = Doing(session: session);
            Watch(session: session, change: () => session.Step(elapsedMilliseconds: 1000));
            (Role(session: session), Doing(session: session)).ShouldBe(expected: ("hunter", held));
            Leave(session: session, player: "owner");
            Role(session: session).ShouldBe(expected: "hunter");
            Watch(session: session, change: () => session.Step(elapsedMilliseconds: 1000));
            Watch(session: session, change: () => session.Step(elapsedMilliseconds: 1000));
            Role(session: session).ShouldBe(expected: "hunter");
            Doing(session: session).ShouldNotBe(expected: held, customMessage: "the survivor works by itself again");
        }
    }

    /// <summary>
    /// The run goes through the body of a save. The player who was away and the one who was there at the save both get
    /// their survivor back.
    /// </summary>
    [Fact]
    public void Return_AfterSaveAndLoad_GivesTheSameSurvivor()
    {
        FoundationSession session = CampDefeatTests.Away();
        string away = Enter(session: session, player: "away").survivor;
        string present = Enter(session: session, player: "present").survivor;
        Leave(session: session, player: "away");
        string things = Things(session: session, survivor: present);
        FoundationSession opened = RunResumeTests.Open(session: session);
        Enter(session: opened, player: "present").ShouldBe(expected: (present, EntryKind.Returned));
        Enter(session: opened, player: "away").ShouldBe(expected: (away, EntryKind.Returned));
        Things(session: opened, survivor: present).ShouldBe(expected: things);
        Enter(session: opened, player: "new").kind.ShouldBe(expected: EntryKind.Assigned);
    }

    /// <summary>Seventy players come and go. The run knows the last 64 of them, and so does its save.</summary>
    [Fact]
    public void Links_SeventyPlayers_KeepTheLast64()
    {
        FoundationSession session = CampDefeatTests.Away();
        for (int player = 1; player <= 70; player++)
        {
            Enter(session: session, player: "p" + player).kind.ShouldBe(expected: EntryKind.Assigned);
            Leave(session: session, player: "p" + player);
        }

        session.Persistence.Links.Capture().Select(selector: row => row.PlayerId).ShouldBe(
                expected: Enumerable.Range(start: 7, count: 64).Select(selector: player => "p" + player));
        JsonArray saved = JsonNode.Parse(utf8Json: SavedRunTests.Body(session: session)).ShouldNotBeNull()["run"]
                .ShouldNotBeNull()["Links"].ShouldNotBeNull().AsArray();
        saved.Count.ShouldBe(expected: 64);
        saved.ShouldAllBe(elementPredicate: row => row.ShouldNotBeNull().AsObject().Count == 2);
        FoundationSession opened = RunResumeTests.Open(session: session);
        Enter(session: opened, player: "p6").kind.ShouldBe(expected: EntryKind.Assigned);
        Leave(session: opened, player: "p6");
        Enter(session: opened, player: "p70").kind.ShouldBe(expected: EntryKind.Returned);
    }

    /// <summary>
    /// Whoever loads a run learns what it got (U-13): its own survivor, or the one of the host of the save. Nobody is
    /// "back" who gets a stranger or nobody.
    /// </summary>
    [Theory]
    [InlineData("host", false, "survivor-01", EntryKind.Returned)]
    [InlineData("known", false, "survivor-02", EntryKind.Returned)]
    [InlineData("unknown", false, "survivor-01", EntryKind.Assigned)]
    [InlineData("dead", false, "survivor-01", EntryKind.Assigned)]
    [InlineData("host", true, null, EntryKind.Assigned)]
    [InlineData("unknown", true, null, EntryKind.Assigned)]
    [InlineData("known", true, "survivor-02", EntryKind.Returned)]
    public void Load_EachProfile_LearnsWhatItGot(string profile, bool hostDead, string? survivor, EntryKind kind)
    {
        FoundationSession session = CampDefeatTests.Away();
        SurvivorsDeathTests.Remember(session: session, player: "known", survivor: "survivor-02");
        SurvivorsDeathTests.Remember(session: session, player: "dead", survivor: "survivor-03");
        _ = Enter(session: session, player: "known");
        _ = Enter(session: session, player: "dead");
        Leave(session: session, player: "known");
        CampDefeatTests.Slay(session: session, victims: hostDead ? ["survivor-03", "survivor-01"] : ["survivor-03"]);
        FoundationSession opened = RunResumeTests.Open(session: session, player: profile);
        (opened.Population.FindLivingControl(bindingId: "local")?.SurvivorId, SessionEntry.Of(session: opened,
                bindingId: "local")).ShouldBe(expected: (survivor, kind));
        if (profile is "known" && !hostDead)
        {
            Enter(session: opened, player: "host").ShouldBe(expected: ("survivor-01", EntryKind.Returned));
        }
    }

    /// <summary>The host of a loaded run learns it through its own game too.</summary>
    [Fact]
    public void Resume_Host_HasAnEntry()
    {
        FoundationSession session = CampDefeatTests.Away();
        var host = new FoundationCoordinator(playerId: "host", label: "Host");
        host.Entry.ShouldBeNull();
        host.Resume(host: false, port: 0, saved: SavedRun.FromBody(json: SavedRunTests.Body(session: session)));
        host.Entry.ShouldBe(expected: EntryKind.Returned);
        var other = new FoundationCoordinator(playerId: "other", label: "Other");
        other.Resume(host: false, port: 0, saved: SavedRun.FromBody(json: SavedRunTests.Body(session: session)));
        other.Entry.ShouldBe(expected: EntryKind.Assigned);
    }

    /// <summary>
    /// The survivor goes to the new connection in one revision. The bow is down and the bag is closed, because the new
    /// connection holds nothing yet, and a command of the old one no longer counts.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Replace_SilentPlayer_MovesTheLeaseInOneRevision(bool bag)
    {
        FoundationSession session = CampDefeatTests.Room(bag: bag);
        RunSurvivor held = SurvivorsMeleeTests.Survivor(session: session, id: "survivor-02");
        (held.BagOpen, held.Draw is not null).ShouldBe(expected: (bag, !bag));
        ControlLease old = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull();
        FoundationParticipantState before = session.Snapshot.Participants.Single(predicate: row =>
                row.BindingId is "guest");
        string things = Things(session: session, survivor: "survivor-02");
        long last = session.Population.LastControlGeneration;
        Watch(session: session, change: () => SessionEntry.Replace(session: session, oldBindingId: "guest",
                bindingId: "again", actorId: "again-actor", label: "Again").ShouldBeTrue());
        ControlLease lease = session.Population.Leases.Single(predicate: row => row.SurvivorId is "survivor-02");
        (lease.BindingId, lease.PlayerId, lease.Slot, lease.Generation).ShouldBe(
                expected: ("again", "guest-player", old.Slot, last + 1));
        RunSurvivor now = SurvivorsMeleeTests.Survivor(session: session, id: "survivor-02");
        (now.BagOpen, now.Draw).ShouldBe(expected: (false, null));
        FoundationParticipantState after = session.Snapshot.Participants.Single(predicate: row =>
                row.BindingId is "again");
        session.Snapshot.Participants.ShouldNotContain(elementPredicate: row => row.BindingId == "guest");
        (after.Slot, after.Ready, after.Label, after.Actor.ActorId, after.Actor.PositionSubunits).ShouldBe(
                expected: (before.Slot, false, "Again", "again-actor", (long)now.PositionSubunitsExact));
        (SessionEntry.Of(session: session, bindingId: "again"), SessionEntry.Of(session: session,
                bindingId: "guest")).ShouldBe(expected: (EntryKind.Returned, null));
        Things(session: session, survivor: "survivor-02").ShouldBe(expected: things);
        session.TryAcceptMotion(controller: new ItemActionController(sessionId: "combat", bindingId: "guest",
                generation: old.Generation), sequence: 100, input: new LocomotionInput()).accepted.ShouldBeFalse();
        session.MarkReady(bindingId: "again").ShouldBeTrue();
        session.TryAcceptMotion(controller: new ItemActionController(sessionId: "combat", bindingId: "again",
                generation: lease.Generation), sequence: 1, input: new LocomotionInput()).accepted.ShouldBeTrue();
        session.RemoveParticipant(bindingId: "guest").ShouldBeFalse();
    }

    /// <summary>Nothing changes without a living survivor to move, for the host, and in a run that is over.</summary>
    [Theory]
    [InlineData("nobody")]
    [InlineData("local")]
    [InlineData("dead")]
    [InlineData("used")]
    [InlineData("closed")]
    [InlineData("lost")]
    public void Replace_NothingToMove_ChangesNothing(string scene)
    {
        FoundationSession session = CampDefeatTests.Room(bag: true);
        if (scene is "closed")
        {
            session.Close();
        }
        else if (scene is "lost")
        {
            CampDefeatTests.Batter(session: session, health: 0);
        }

        RunPublication root = session.Publication;
        SessionEntry.Replace(session: session, oldBindingId: scene switch
        {
            "nobody" or "local" => scene,
            "dead" => "third",
            _ => "guest",
        }, bindingId: scene is "used" ? "third" : "again", actorId: "again-actor", label: "Again").ShouldBeFalse();
        session.Publication.ShouldBeSameAs(expected: root);
    }

    /// <summary>
    /// A player comes back while its old connection still counts. Up to 2,000 ms of silence it reads that the profile
    /// is connected, and the old player keeps everything. After 2,001 ms it has the same survivor, number and things.
    /// That falls one update after its first message was read.
    /// </summary>
    [Theory]
    [InlineData(2000)]
    [InlineData(2001)]
    public void Return_SilentConnection_IsReplacedAfterTwoSeconds(long silence)
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator old = room.Join(sender: 2);
        FoundationSession session = Walking(room: room, sender: 2, old: old);
        string binding = old.BindingId;
        string state = Held(session: session, binding: binding);
        room.Time += silence;
        FoundationCoordinator back = room.Knock(sender: 5, player: "guest2");
        room.Exchange(sender: 5, guest: back);
        Held(session: session, binding: binding).ShouldBe(expected: state);
        if (silence <= 2000)
        {
            (back.Closed, back.End.Reason).ShouldBe(expected: (true, SessionReason.Connected));
            room.Host.Update(elapsedMilliseconds: 0);
            Held(session: session, binding: binding).ShouldBe(expected: state);
            return;
        }

        (back.Closed, back.Snapshot).ShouldBe(expected: (false, null));
        long revision = session.Snapshot.Revision;
        room.Receive(sender: 5);
        session.Snapshot.Revision.ShouldBe(expected: revision + 2, customMessage: "the change and the step of time");
        CheckBack(room: room, back: back, sender: 5, survivor: "survivor-02", kind: EntryKind.Returned);
        room.Host.Link.Peers.Keys.ShouldBe(expected: [5]);
        room.Host.Events.ShouldContain(expected: "departed:" + binding + ":connection-replaced",
                comparer: StringComparer.Ordinal);
        back.Snapshot.ShouldNotBeNull().Participants.Single(predicate: row => StringComparer.Ordinal.Equals(
                x: row.BindingId, y: back.BindingId)).Slot.ShouldBe(expected: 2);
        Things(session: session, survivor: "survivor-02").ShouldContain(expected: "IT-10 2");
        session.Intents.ContainsKey(key: binding).ShouldBeFalse();
    }

    /// <summary>
    /// The computer of the host stood still for 3 s, so every guest looks silent. The first message of the newcomer
    /// arrives before a sign of life of the player who is there: in the same update, behind 64 others, or one update
    /// later. The newcomer reads that the profile is connected, and the player keeps survivor, things and movement.
    /// </summary>
    [Theory]
    [InlineData("same")]
    [InlineData("many")]
    [InlineData("later")]
    public void Return_AfterAStallOfTheHost_LeavesTheLivingPlayer(string arrival)
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator old = room.Join(sender: 2);
        FoundationSession session = Walking(room: room, sender: 2, old: old);
        string state = Held(session: session, binding: old.BindingId);
        room.Time += 3000;
        FoundationCoordinator back = room.Knock(sender: 5, player: "guest2");
        back.Update(elapsedMilliseconds: 0);
        Deliver(room: room, sender: 5);
        for (int other = 0; arrival is "many" && other < 64; other++)
        {
            room.HostPort.Enqueue(sender: 9, envelope: new FoundationEnvelope(kind: "ping", sessionId: "none"));
        }

        if (arrival is "later")
        {
            room.Host.Update(elapsedMilliseconds: 0);
        }

        old.Update(elapsedMilliseconds: 500);
        Deliver(room: room, sender: 2);
        for (int update = 0; update < 3; update++)
        {
            room.Host.Update(elapsedMilliseconds: 0);
        }

        room.Send(sender: 5, guest: back);
        back.End.Reason.ShouldBe(expected: SessionReason.Connected);
        Held(session: session, binding: old.BindingId).ShouldBe(expected: state);
    }

    /// <summary>In a full session of four the way back works too, and the other three keep their survivors.</summary>
    [Fact]
    public void Return_FullSession_ReplacesOnlyTheOwnConnection()
    {
        var room = new SurvivorsPublicationTests.Room();
        foreach (int sender in new[] { 2, 3, 4 })
        {
            _ = room.Join(sender: sender);
        }

        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        ControlLease[] others = [.. session.Population.Leases.Where(
                predicate: lease => lease.PlayerId is not "guest3")];
        others.Length.ShouldBe(expected: 3);
        room.Time += 2001;
        FoundationCoordinator back = room.Knock(sender: 5, player: "guest3");
        room.Exchange(sender: 5, guest: back);
        CheckBack(room: room, back: back, sender: 5, survivor: "survivor-03", kind: EntryKind.Returned);
        session.Population.Leases.Where(predicate: lease => lease.PlayerId is not "guest3").ShouldBe(expected: others);
        session.Population.Leases.Length.ShouldBe(expected: 4);
    }

    /// <summary>
    /// The survivor of the silent player is dead, or the old connection reaches the limit for a loss before the new one
    /// is judged. Then the rules for a player who was away hold.
    /// </summary>
    [Theory]
    [InlineData("dead", null, EntryKind.AssignedDead)]
    [InlineData("lost", "survivor-02", EntryKind.Returned)]
    public void Return_NothingToKeep_FollowsTheRulesForAnAbsence(string scene, string? survivor, EntryKind kind)
    {
        var room = new SurvivorsPublicationTests.Room();
        _ = room.Join(sender: 2);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        if (scene is "dead")
        {
            CampDefeatTests.Slay(session: session, victims: "survivor-02");
        }

        room.Time += scene is "dead" ? 2001 : 10_000;
        FoundationCoordinator back = room.Knock(sender: 5, player: "guest2");
        room.Exchange(sender: 5, guest: back);
        session.Snapshot.Participants.Length.ShouldBe(expected: scene is "dead" ? 2 : 1);
        CheckBack(room: room, back: back, sender: 5, survivor: survivor, kind: kind);
        session.Snapshot.Participants.Length.ShouldBe(expected: 2);
    }

    /// <summary>
    /// A new connection can get the number of the old one. Its player keeps the survivor too, whether its first message
    /// comes at once or later, and it reads nothing that was meant for the old connection.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Return_SameSenderOtherConnection_KeepsTheSurvivor(bool atOnce)
    {
        var room = new SurvivorsPublicationTests.Room();
        string old = room.Join(sender: 2).BindingId;
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        room.HostPort.PeerGenerations[key: 2] = "second";
        room.HostPort.Sent.Clear();
        room.HostPort.WireSent.Clear();
        room.Time += 2001;
        FoundationCoordinator back = room.Knock(sender: 2, player: "guest2");
        if (!atOnce)
        {
            room.Host.Update(elapsedMilliseconds: 20);
            session.Population.FindLivingControl(bindingId: old).ShouldNotBeNull();
        }

        room.Exchange(sender: 2, guest: back, elapsed: 20);
        room.HostPort.Sent.ShouldBeEmpty();
        CheckBack(room: room, back: back, sender: 2, survivor: "survivor-02", kind: EntryKind.Returned);
        room.HostPort.Sent[index: 0].Envelope.Kind.ShouldBe(expected: "baseline");
        room.HostPort.Sent.ShouldAllBe(elementPredicate: packet => packet.Envelope.BindingId != old
                && (packet.Envelope.Snapshot == null || packet.Envelope.Snapshot.Participants.All(
                        predicate: row => row.BindingId != old)));
    }

    /// <summary>
    /// Another player on the number of the old connection retires it as before, so the survivor is free at once for
    /// this player, who had it at an earlier visit. A player who gives up, or whose
    /// connection is gone, before the host has judged its way back changes nothing.
    /// </summary>
    [Fact]
    public void Return_GivenUpOrSomebodyElse_IsNoReturn()
    {
        foreach (bool cancelled in new[] { true, false })
        {
            var room = new SurvivorsPublicationTests.Room();
            FoundationCoordinator old = room.Join(sender: 2);
            FoundationSession session = Walking(room: room, sender: 2, old: old);
            string state = Held(session: session, binding: old.BindingId);
            room.Time += 2001;
            FoundationCoordinator back = room.Knock(sender: 5, player: "guest2");
            room.Exchange(sender: 5, guest: back);
            if (cancelled)
            {
                back.RequestClose();
                Deliver(room: room, sender: 5);
            }
            else
            {
                room.HostPort.PeerGenerations[key: 5] = "";
            }

            room.HostPort.Sent.Clear();
            for (int update = 0; update < 3; update++)
            {
                room.Host.Update(elapsedMilliseconds: 0);
            }

            Held(session: session, binding: old.BindingId).ShouldBe(expected: state);
            room.HostPort.Sent.ShouldNotContain(elementPredicate: packet => packet.Peer == 5);
        }

        var other = new SurvivorsPublicationTests.Room();
        _ = other.Join(sender: 2);
        other.HostPort.PeerGenerations[key: 2] = "second";
        SurvivorsDeathTests.Remember(session: other.Host.Session.ShouldNotBeNull(), player: "stranger",
                survivor: "survivor-02");
        FoundationCoordinator stranger = other.Knock(sender: 2, player: "stranger");
        CheckBack(room: other, back: stranger, sender: 2, survivor: "survivor-02", kind: EntryKind.Returned);
        other.Host.Session.ShouldNotBeNull().Snapshot.Participants.Length.ShouldBe(expected: 2);
    }

    /// <summary>
    /// A changed client asks for the place of a silent player and at once for one of its own. It gets one place, and
    /// the first request is forgotten.
    /// </summary>
    [Fact]
    public void Return_TwoRequestsOfOneConnection_GiveOnePlace()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator old = room.Join(sender: 2);
        room.Time += 2001;
        foreach (string player in new[] { "guest2", "other" })
        {
            room.HostPort.Enqueue(sender: 5, envelope: new FoundationEnvelope(kind: "hello", playerId: player,
                    label: "Guest", attemptId: player));
        }

        for (int update = 0; update < 3; update++)
        {
            room.Host.Update(elapsedMilliseconds: 0);
        }

        room.Host.Link.Peers[key: 5].PlayerId.ShouldBe(expected: "other");
        room.Host.Link.Peers[key: 2].BindingId.ShouldBe(expected: old.BindingId);
    }

    /// <summary>Nobody gets in with the profile of the host, however long the host does nothing.</summary>
    [Fact]
    public void Return_ProfileOfTheHost_IsAlwaysRefused()
    {
        var room = new SurvivorsPublicationTests.Room();
        room.Time += 60_000;
        FoundationCoordinator back = room.Knock(sender: 5, player: "host");
        room.Exchange(sender: 5, guest: back);
        back.End.Reason.ShouldBe(expected: SessionReason.Connected);
        room.Host.Snapshot.ShouldNotBeNull().Participants.ShouldHaveSingleItem();
    }

    /// <summary>
    /// A guest builds its world for more than two seconds before it is ready. Its signs of life count, so nobody
    /// replaces it. Without them its place is taken, and they do not make the time to join longer.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Return_GuestThatStillLoads_IsNotSilentWhileItPings(bool pings)
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator old = room.Knock(sender: 2);
        room.Exchange(sender: 2, guest: old);
        room.GuestPort(sender: 2).Sent.Last().Envelope.Kind.ShouldBe(expected: "ack");
        room.GuestPort(sender: 2).WireSent.Clear();
        room.Time += 2000;
        if (pings)
        {
            old.Update(elapsedMilliseconds: 500);
            room.GuestPort(sender: 2).Sent.Last().Envelope.Kind.ShouldBe(expected: "ping");
            Deliver(room: room, sender: 2);
            room.Host.Update(elapsedMilliseconds: 0);
        }

        room.Time += 1;
        FoundationCoordinator back = room.Knock(sender: 5, player: "guest2");
        for (int update = 0; update < 3; update++)
        {
            room.Exchange(sender: 5, guest: back);
        }

        (back.End.Reason, back.Ready).ShouldBe(expected: pings ? (SessionReason.Connected, false)
                : (SessionReason.None, true));
        if (pings)
        {
            room.Time = 29_999;
            room.Host.Update(elapsedMilliseconds: 0);
            room.Host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 2);
            room.Time = 30_000;
            room.Host.Update(elapsedMilliseconds: 0);
            room.Host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 1);
        }
    }

    /// <summary>Each entry has its sentence with the shown name of the survivor.</summary>
    [Fact]
    public void EntryText_EachKind_NamesTheSurvivor()
    {
        Enum.GetValues<EntryKind>().Select(selector: kind => EntryText.Of(copy: CampClockTests.Copy(), kind: kind,
                ordinal: 7)).ShouldBe(expected:
        [
            "You are back as Survivor 7.",
            "You now control Survivor 7.",
            "You now control Survivor 7. Your old survivor is dead.",
            "You now control Survivor 7. Another player has your old survivor.",
            "No free survivor. You are spectating.",
        ]);
    }

    /// <summary>
    /// The first control after a join or a load shows why the player has this survivor, for 4 s from the first frame
    /// with a world. A respawn later only says who it is now. A new run says nothing.
    /// </summary>
    [Fact]
    public void Notice_FirstControl_StandsFourSeconds()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        var state = new FoundationSpectator(copy: CampClockTests.Copy());
        FoundationRunReadback seen = SurvivorsUiStateTests.Readback(session: session);
        var blind = new FoundationRunReadback(roster: seen.Roster, world: null, views: seen.Views, feedback: null);
        void Look(FoundationRunReadback readback, long now, string expected, EntryKind? entry = EntryKind.AssignedDead)
        {
            state.Observe(readback: readback, binding: "local", now: now, center: -128, span: 1280, entry: entry);
            (state.CanDrive, state.TransferNotice, state.Smoothing).ShouldBe(expected: (true, expected, false));
        }

        const string Sentence = "You now control Survivor 1. Your old survivor is dead.";
        Look(readback: blind, now: 0, expected: "");
        Look(readback: blind, now: 3000, expected: "");
        Look(readback: seen, now: 5000, expected: Sentence);
        Look(readback: seen, now: 6000, expected: Sentence);
        Look(readback: blind, now: 7000, expected: Sentence);
        Look(readback: seen, now: 8999, expected: Sentence);
        Look(readback: seen, now: 9000, expected: "");
        Look(readback: seen, now: 9001, expected: "");
        state.Clear();
        Look(readback: seen, now: 9100, expected: "You are back as Survivor 1.", entry: EntryKind.Returned);
        state.Clear();
        Look(readback: seen, now: 9200, expected: "", entry: null);
    }

    /// <summary>
    /// The host of a save was dead and takes its first survivor after the load. It is not back, and the notice of a
    /// respawn never tells again how the player came in.
    /// </summary>
    [Fact]
    public void Notice_RespawnAfterAnEntry_NamesOnlyTheSurvivor()
    {
        FoundationSession session = CampDefeatTests.Away();
        var state = new FoundationSpectator(copy: CampClockTests.Copy());
        void Look(long now, EntryKind entry)
        {
            state.Observe(readback: SurvivorsUiStateTests.Readback(session: session), binding: "local", now: now,
                    center: -128, span: 1280, entry: entry);
        }

        Look(now: 0, entry: EntryKind.Returned);
        state.TransferNotice.ShouldBe(expected: "You are back as Survivor 1.");
        CampDefeatTests.Slay(session: session, victims: "survivor-01");
        Look(now: 100, entry: EntryKind.Returned);
        (state.Visible, state.TransferNotice).ShouldBe(expected: (true, ""));
        session.Step(elapsedMilliseconds: (long)session.Definitions.RespawnDelay);
        session.RequestRespawns(requests: [new SuccessionRequest(sessionId: "combat", bindingId: "local",
                deathGeneration: 1, sequence: 1)]).ShouldHaveSingleItem().Status.ShouldBe(
                        expected: SuccessionStatus.Assigned);
        Look(now: 1100, entry: EntryKind.Returned);
        string next = session.Population.FindLivingControl(bindingId: "local").ShouldNotBeNull().SurvivorId;
        state.TransferNotice.ShouldBe(expected: "You now control Survivor " + RunPopulation.Ordinal(id: next) + ".");
        Look(now: 5099, entry: EntryKind.Returned);
        state.TransferNotice.ShouldNotBeEmpty();
        Look(now: 5100, entry: EntryKind.Returned);
        state.TransferNotice.ShouldBeEmpty();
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
            ("Old Mill", "waiting"),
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
            ("Old Mill", ""), ("Old Mill", "Returned"), ("Old Mill", "Waiting"), ("", "assigned"), (" ", "assigned"),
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

    /// <summary>
    /// The first letter of a run name is longer than a message allows, or a changed save has a name of spaces. The
    /// guest gets the label of the host as the name and comes in.
    /// </summary>
    [Theory]
    [InlineData("letter")]
    [InlineData("spaces")]
    [InlineData("nothing")]
    public void SessionName_NothingOfItFits_GivesTheHostLabel(string name)
    {
        var room = new SurvivorsPublicationTests.Room();
        room.Host.Admission.SessionName = name switch
        {
            "letter" => "e" + new string(c: '\u0301', count: 80) + " camp",
            "spaces" => "   ",
            _ => "",
        };
        room.Join(sender: 2).Replica.Joined.ShouldNotBeNull().SessionName.ShouldBe(expected: "Host");
    }

    /// <summary>The label of the host is one endless letter too. Then a part of it is the name.</summary>
    [Fact]
    public void SessionName_HostLabelDoesNotFitEither_IsStillReadable()
    {
        string wide = "e" + new string(c: '\u0301', count: 90);
        var port = new FoundationHarnessConnection();
        var host = new FoundationCoordinator(playerId: "host", label: wide, connection: port);
        host.Start(host: true);
        port.Enqueue(sender: 2, envelope: new FoundationEnvelope(kind: "hello", playerId: "p2", label: "Guest"));
        host.Update(elapsedMilliseconds: 0);
        string name = port.Sent.Single(predicate: row => row.Envelope.Kind is "baseline").Envelope.SessionName;
        (JoinedState.Fits(name: name), wide.StartsWith(value: name, comparisonType: StringComparison.Ordinal))
                .ShouldBe(expected: (true, true));
    }

    /// <summary>Does one change and checks that it is one revision without a survivor of two players.</summary>
    private static void Watch(FoundationSession session, Action change)
    {
        long before = session.Snapshot.Revision;
        change();
        session.Snapshot.Revision.ShouldBe(expected: before + 1);
        session.Population.Leases.Select(selector: lease => lease.SurvivorId).ShouldBeUnique(
                comparer: StringComparer.Ordinal);
    }

    /// <summary>Lets a player in under a new binding, and gives its survivor and what the player learns.</summary>
    private static (string survivor, EntryKind? kind) Enter(FoundationSession session, string player)
    {
        int visit = 1;
        while (session.Population.IssuedBindings.Contains(item: player + "-" + visit))
        {
            visit++;
        }

        string binding = player + "-" + visit;
        Watch(session: session, change: () => session.AddParticipant(bindingId: binding, playerId: player,
                actorId: binding + "-actor", label: player).ShouldBeTrue());
        Watch(session: session, change: () => session.MarkReady(bindingId: binding).ShouldBeTrue());
        return (session.Population.FindLivingControl(bindingId: binding).ShouldNotBeNull().SurvivorId,
                SessionEntry.Of(session: session, bindingId: binding));
    }

    private static void Leave(FoundationSession session, string player)
    {
        string binding = session.Snapshot.Participants.Single(predicate: row => StringComparer.Ordinal.Equals(
                x: row.Actor.PlayerId, y: player)).BindingId;
        Watch(session: session, change: () => session.RemoveParticipant(bindingId: binding).ShouldBeTrue());
        SessionEntry.Of(session: session, bindingId: binding).ShouldBeNull();
        session.Persistence.Links.Find(player: player).ShouldNotBeNull();
    }

    private static string Role(FoundationSession session)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: "survivor-02").Role;
    }

    /// <summary>Gets where the survivor is and what it does for the camp.</summary>
    private static (decimal place, object? work) Doing(FoundationSession session)
    {
        return (SurvivorsMeleeTests.Survivor(session: session, id: "survivor-02").PositionSubunitsExact,
                CampRolesTests.Root(session: session).Camp.People.ActivityOf(survivorId: "survivor-02"));
    }

    /// <summary>Gives a guest two rations and lets it hold the key for right.</summary>
    private static FoundationSession Walking(SurvivorsPublicationTests.Room room, int sender, FoundationCoordinator old)
    {
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        Feed(session: session, survivor: Own(guest: old));
        (string survivor, long generation, _) = room.Host.ReadBoundRunControl(sender: sender).ShouldNotBeNull();
        room.Host.DispatchBoundRunAction(sender: sender, key: (survivor, generation, 1), kind: "move",
                request: JsonSerializer.SerializeToElement(value: new { Direction = 1, Sprint = false, Jump = false }))
                .status.ShouldBe(expected: "Accepted");
        return session;
    }

    /// <summary>Describes what a present player holds: its survivor, its things and its key.</summary>
    private static string Held(FoundationSession session, string binding)
    {
        ControlLease lease = session.Population.FindLivingControl(bindingId: binding).ShouldNotBeNull();
        (long generation, FoundationHeldIntent intent) = session.Intents[key: binding];
        intent.Direction.ShouldBe(expected: 1);
        return FormattableString.Invariant(formattable:
                $"{lease.SurvivorId} {lease.Generation} {generation} {intent.Sequence}\n")
                + Things(session: session, survivor: lease.SurvivorId);
    }

    /// <summary>Puts what a guest has sent into the queue of the host.</summary>
    private static void Deliver(SurvivorsPublicationTests.Room room, int sender)
    {
        room.GuestPort(sender: sender).WireSent.ForEach(action: packet => room.HostPort.Raw(sender: sender,
                payload: packet.Payload));
        room.GuestPort(sender: sender).WireSent.Clear();
    }

    /// <summary>
    /// Lets a returning player finish its way in, and checks what it got. Null is another survivor than the second.
    /// </summary>
    private static void CheckBack(SurvivorsPublicationTests.Room room, FoundationCoordinator back, int sender,
            string? survivor, EntryKind kind)
    {
        for (int pulse = 0; pulse < 3; pulse++)
        {
            room.Exchange(sender: sender, guest: back);
        }

        back.Ready.ShouldBeTrue();
        string own = Own(guest: back);
        (survivor is null && own is "survivor-02").ShouldBeFalse();
        (own, back.Entry).ShouldBe(expected: (survivor ?? own, kind));
        room.Host.Session.ShouldNotBeNull().Population.FindLivingControl(bindingId: back.BindingId).ShouldNotBeNull()
                .SurvivorId.ShouldBe(expected: own);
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
