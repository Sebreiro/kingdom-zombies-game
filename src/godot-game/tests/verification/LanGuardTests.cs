using System;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Multiplayer.Abstractions;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>What a host does with guests that send strange things, or that are gone before they play.</summary>
[Trait("Tier", "1")]
public sealed class LanGuardTests
{
    /// <summary>
    /// The first greeting gives the first message and all rule files. The same greeting again gives only the first
    /// message, because everything of the first answer arrives.
    /// </summary>
    [Fact]
    public void Greeting_SentAgain_BringsNoFilesAgain()
    {
        var room = new SurvivorsPublicationTests.Room();
        room.Knock(sender: 2).Update(elapsedMilliseconds: 0);
        byte[] hello = room.GuestPort(sender: 2).WireSent.ShouldHaveSingleItem().Payload;
        room.HostPort.Raw(sender: 2, payload: hello);
        room.Host.Update(elapsedMilliseconds: 0);
        room.HostPort.Sent.Count(predicate: row => row.Envelope.Kind is "document-part").ShouldBe(
                expected: RunDocuments.RulePaths.Length);
        room.HostPort.Sent.Clear();
        room.HostPort.Raw(sender: 2, payload: hello);
        room.Host.Update(elapsedMilliseconds: 0);
        room.HostPort.Sent.Select(selector: row => row.Envelope.Kind).ShouldBe(expected: ["baseline"]);
    }

    /// <summary>
    /// A guest confirms a state that the host never sent. This confirms nothing. The newest state does.
    /// </summary>
    [Fact]
    public void Confirmation_OfAStateToCome_ConfirmsNothing()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationPeerBinding peer = room.Host.Link.Peers[key: 2];
        room.Host.Update(elapsedMilliseconds: 1000);
        long newest = room.Host.Session.ShouldNotBeNull().Snapshot.Revision;
        foreach ((long revision, int left) in new[] { (newest + 1, 3), (long.MaxValue, 3), (newest, 0) })
        {
            peer.StatesUnconfirmed = 3;
            room.HostPort.Enqueue(sender: 2, envelope: new FoundationEnvelope(kind: "ack",
                    sessionId: peer.Baseline.SessionId, playerId: peer.PlayerId, actorId: peer.ActorId,
                    bindingId: guest.BindingId, attemptId: peer.Baseline.AttemptId, revision: revision));
            room.Host.Update(elapsedMilliseconds: 0);
            peer.StatesUnconfirmed.ShouldBe(expected: left);
        }
    }

    /// <summary>The connection of a guest breaks while it loads. Its place is free at once, not after 30 s.</summary>
    [Fact]
    public void Guest_GoneWhileItLoads_FreesItsPlaceAtOnce()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Knock(sender: 2);
        guest.Update(elapsedMilliseconds: 0);
        room.Receive(sender: 2);
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        session.Snapshot.Participants.Length.ShouldBe(expected: 2);
        room.HostPort.PeerGenerations[key: 2] = "";
        room.Host.Update(elapsedMilliseconds: 0);
        session.Snapshot.Participants.Length.ShouldBe(expected: 1);
        room.Host.Link.Peers.ShouldBeEmpty();
    }

    /// <summary>
    /// The run remembers a survivor for a player. The player gets another one, because somebody else has the first, and
    /// gives up before it plays. The run still remembers the first one.
    /// </summary>
    [Fact]
    public void Join_GivenUp_KeepsTheRememberedSurvivor()
    {
        FoundationSession session = CampDefeatTests.Away();
        SurvivorsDeathTests.Remember(session: session, player: "owner", survivor: "survivor-02");
        SurvivorsDeathTests.Remember(session: session, player: "other", survivor: "survivor-02");
        foreach (string player in new[] { "other", "owner" })
        {
            Enter(session: session, player: player);
        }

        (Survivor(session: session, binding: "owner") is "survivor-02").ShouldBeFalse();
        session.RemoveParticipant(bindingId: "owner").ShouldBeTrue();
        session.Persistence.Links.Find(player: "owner").ShouldBe(expected: "survivor-02");
    }

    /// <summary>
    /// A player comes back over a new connection, and this one ends too before the world is ready there: it breaks, the
    /// player cancels, or the join takes too long. The run still knows the survivor of this player, and so does a save
    /// that is made afterwards. The run knows it from the replacement only, because the player never left before.
    /// </summary>
    [Theory]
    [InlineData("broken", false)]
    [InlineData("broken", true)]
    [InlineData("cancelled", false)]
    [InlineData("cancelled", true)]
    [InlineData("late", false)]
    [InlineData("late", true)]
    public void Return_EndsBeforeItPlays_KeepsTheSurvivor(string end, bool saved)
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        string own = Survivor(session: session, binding: room.Enter(sender: 2).BindingId);
        session.Persistence.Links.Find(player: "guest2").ShouldBeNull();
        room.Time += 2001;
        FoundationCoordinator back = room.Knock(sender: 5, player: "guest2");
        room.Exchange(sender: 5, guest: back);
        room.Receive(sender: 5);
        room.Host.Link.Peers.ShouldHaveSingleItem().Value.Ready.ShouldBeFalse();
        Survivor(session: session, binding: room.Host.Link.Peers[key: 5].BindingId).ShouldBe(expected: own);
        if (end is "broken")
        {
            room.HostPort.PeerGenerations[key: 5] = "";
        }
        else if (end is "cancelled")
        {
            back.RequestClose();
        }

        room.Receive(sender: 5, elapsed: end is "late" ? 30_000 : 0);
        session.Snapshot.Participants.ShouldHaveSingleItem().BindingId.ShouldBe(expected: "local");
        room = saved ? new SurvivorsPublicationTests.Room(saved: SavedRun.FromBody(json: SavedRunTests.Body(
                session: session))) : room;
        FoundationCoordinator again = room.Enter(sender: 7, player: "guest2");
        again.Entry.ShouldBe(expected: EntryKind.Returned);
        Survivor(session: room.Host.Session.ShouldNotBeNull(), binding: again.BindingId).ShouldBe(expected: own);
    }

    /// <summary>
    /// The host saves while a guest still loads the world. The save says the same as the run does when this guest gives
    /// up: a player who comes back over a new connection has its own survivor, and a player who got another one for
    /// this visit still has the one that the run remembered. A guest who plays has the one that it controls.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Save_WhileAGuestLoads_SaysWhatTheRunKnows(bool returning)
    {
        FoundationSession session = CampDefeatTests.Away();
        Enter(session: session, player: "other");
        session.MarkReady(bindingId: "other").ShouldBeTrue();
        string taken = Survivor(session: session, binding: "other");
        if (!returning)
        {
            SurvivorsDeathTests.Remember(session: session, player: "owner", survivor: taken);
        }

        Enter(session: session, player: "owner");
        string own = returning ? Survivor(session: session, binding: "owner") : taken;
        if (returning)
        {
            session.MarkReady(bindingId: "owner").ShouldBeTrue();
            SessionEntry.Replace(session: session, oldBindingId: "owner", bindingId: "again", actorId: "again-actor",
                    label: "Again").ShouldBeTrue();
        }

        SessionLinks saved = RunResumeTests.Open(session: session).Persistence.Links;
        session.RemoveParticipant(bindingId: returning ? "again" : "owner").ShouldBeTrue();
        SessionLinks live = session.Persistence.Links;
        (saved.Find(player: "owner"), live.Find(player: "owner")).ShouldBe(expected: (own, own));
        saved.Find(player: "other").ShouldBe(expected: taken);
    }

    /// <summary>
    /// A name with a line break would cover the rows below it on every screen. The game cleans its own name, and a
    /// host cleans the one of a changed game. A name of which nothing is left gets no place.
    /// </summary>
    [Fact]
    public void Name_WithALineBreak_StaysInItsLine()
    {
        using var discovery = new LanDiscoveryService();
        var services = new FoundationServices(identity: new FoundationIdentityReplacement(profile: new PlayerProfile(
                playerId: "p", displayName: "Known\n\tname", ordinal: 1)), discovery: discovery,
                connection: () => new FoundationHarnessConnection())
        {
            Own = PeerVersion.Unknown,
        };
        services.Create(connected: false, nowMilliseconds: () => 0).Link.Label.ShouldBe(expected: "Known  name");
        var room = new SurvivorsPublicationTests.Room();
        foreach ((int sender, string label) in new[] { (2, "Known\nname"), (3, "\u0001") })
        {
            room.HostPort.Enqueue(sender: sender, envelope: new FoundationEnvelope(kind: "hello",
                    playerId: "p" + sender, label: label));
        }

        room.Host.Update(elapsedMilliseconds: 0);
        room.Host.Snapshot.ShouldNotBeNull().Participants.Select(selector: row => row.Label).ShouldBe(
                expected: ["Host", "Known name"]);
    }

    private static void Enter(FoundationSession session, string player)
    {
        session.AddParticipant(bindingId: player, playerId: player, actorId: player + "-actor", label: player)
                .ShouldBeTrue();
    }

    private static string Survivor(FoundationSession session, string binding)
    {
        return session.Population.FindLivingControl(bindingId: binding).ShouldNotBeNull().SurvivorId;
    }
}
