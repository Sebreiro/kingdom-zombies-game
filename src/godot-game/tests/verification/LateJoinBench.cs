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

namespace KingdomZombies.Verification.Tests;

/// <summary>Holds what the tests of a join at any time share: small camps, joins by the wire and a screen.</summary>
internal static class LateJoinBench
{
    /// <summary>
    /// Hosts a run in which only the first survivors live. The host stands at the main building, where it can buy a
    /// recruit. The rules are those of the game, or the small ones of the tests, which are ready much sooner.
    /// </summary>
    internal static SurvivorsPublicationTests.Room Camp(int living, bool small = false)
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
    internal static string Recruit(FoundationSession session)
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
    internal static FoundationSession Run(string secret)
    {
        return FoundationSession.CreateFromResources(sessionId: "late", playerId: "host", actorId: "actor",
                secret: secret, read: SurvivorsLoadTests.Resource);
    }

    /// <summary>
    /// Lets a player in under its own name, without a link that a test gave it, and gives the survivor it got.
    /// </summary>
    internal static string Come(FoundationSession session, string player, EntryKind kind)
    {
        session.AddParticipant(bindingId: player, playerId: player, actorId: player + "-actor", label: player)
                .ShouldBeTrue();
        session.MarkReady(bindingId: player).ShouldBeTrue();
        SessionEntry.Of(session: session, bindingId: player).ShouldBe(expected: kind);
        return session.Population.FindLivingControl(bindingId: player).ShouldNotBeNull().SurvivorId;
    }

    /// <summary>Hosts a run in which the first messages of all senders arrive for one update of the host.</summary>
    internal static SurvivorsPublicationTests.Room Meet(int living, int[] senders)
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

    /// <summary>Lets messages go to and fro until each named guest has the present state.</summary>
    internal static void Pulse(SurvivorsPublicationTests.Room room, params int[] senders)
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
    internal static void Look(FoundationSpectator screen, FoundationCoordinator guest, long now)
    {
        screen.Observe(readback: guest.ReadRunRender(), binding: guest.BindingId, now: now, center: 777, span: 640,
                entry: guest.Entry);
    }
}
