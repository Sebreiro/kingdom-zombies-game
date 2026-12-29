using System;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;
using Shouldly;

namespace KingdomZombies.Verification.Tests;

/// <summary>Holds what the tests of a join at any time share: small camps, joins by the wire and a screen.</summary>
internal static class LateJoinBench
{
    /// <summary>The length of a day of <see cref="Short"/> with its night.</summary>
    internal const long ShortDay = 120_000;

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
            Hello(room: room, sender: sender);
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

    /// <summary>Brings the first message of a new guest to the host, which handles it with its next update.</summary>
    internal static void Hello(SurvivorsPublicationTests.Room room, int sender)
    {
        room.Knock(sender: sender).Update(elapsedMilliseconds: 0);
        room.HostPort.Raw(sender: sender, payload: room.GuestPort(sender: sender).WireSent.ShouldHaveSingleItem()
                .Payload);
        room.GuestPort(sender: sender).WireSent.Clear();
    }

    /// <summary>Starts a run with the rules of the game whose days take only two minutes.</summary>
    internal static FoundationSession Short()
    {
        return FoundationSession.CreateFromResources(sessionId: "short", playerId: "host", actorId: "actor",
                secret: "short", read: (path, limit) =>
                {
                    byte[] bytes = SurvivorsLoadTests.Resource(path: path, limit: limit);
                    if (path is not "content/config/time.json")
                    {
                        return bytes;
                    }

                    JsonNode root = JsonNode.Parse(utf8Json: bytes).ShouldNotBeNull();
                    root["daylightSeconds"] = 90;
                    root["nightSeconds"] = 30;
                    return Encoding.UTF8.GetBytes(s: root.ToJsonString());
                });
    }

    internal static SavedRun Saved(FoundationSession session)
    {
        return SavedRun.FromBody(json: SavedRunTests.Body(session: session));
    }

    /// <summary>The times of the dawns that a run has recorded. No two of them have one number.</summary>
    internal static long[] Dawns(FoundationSession session)
    {
        CampEvent[] rows = [.. session.Publication.Camp.Events.Where(predicate: row => row.Kind
                == CampEventKind.Dawn)];
        rows.Select(selector: row => row.Sequence).ShouldBeUnique();
        return [.. rows.Select(selector: row => row.At)];
    }

    /// <summary>Gives all that a new day changes in a hosted run.</summary>
    internal static string Day(SurvivorsPublicationTests.Room room)
    {
        JsonObject run = JsonNode.Parse(utf8Json: room.Host.Session.ShouldNotBeNull().CaptureRunSnapshot())
                .ShouldNotBeNull().AsObject();
        JsonNode camp = run["Camp"].ShouldNotBeNull();
        return string.Join(separator: "\n", values: _day.Select(selector: part => camp[part].ShouldNotBeNull()
                .ToJsonString()).Append(element: run["Campaign"].ShouldNotBeNull().ToJsonString()));
    }

    internal static void Walk(SurvivorsPublicationTests.Room room, string binding, int direction,
            long sequence)
    {
        FoundationSession session = room.Host.Session.ShouldNotBeNull();
        long generation = session.Population.FindLivingControl(bindingId: binding).ShouldNotBeNull().Generation;
        session.TryAcceptMotion(controller: new ItemActionController(sessionId: session.Snapshot.SessionId,
                bindingId: binding, generation: generation), sequence: sequence, input: new LocomotionInput(
                        left: direction < 0, right: direction > 0)).accepted.ShouldBeTrue();
    }

    /// <summary>The borders of the known ground, from left to right.</summary>
    internal static long[] Ground(FoundationSession session)
    {
        return [.. session.Publication.Campaign.Explored.SelectMany(selector: span => new[] { span.From, span.To })];
    }

    /// <summary>The borders of the known ground in the view of a player.</summary>
    internal static long[] Ground(FoundationCoordinator guest)
    {
        return [.. guest.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull().GetProperty(
                propertyName: "Explored")[0].GetProperty(propertyName: "Spans").EnumerateArray().Select(
                        selector: border => border.GetInt64())];
    }

    /// <summary>The parts of the camp that a new day changes.</summary>
    private static readonly string[] _day = ["Events", "NextEventSequence", "Clock", "Resources"];
}
