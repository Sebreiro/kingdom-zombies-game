using System;
using System.Reflection;
using System.Text.Json;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that the public world is built only when somebody needs it, and is never an old one.</summary>
[Trait("Tier", "1")]
public sealed class RunPublicReadTests
{
    /// <summary>
    /// A host that played alone sends nothing. The guest that joins then gets the whole world of the host, also after
    /// another guest left and the host was alone again.
    /// </summary>
    [Fact]
    public void LateGuest_AfterALoneHost_GetsTheWholeWorld()
    {
        var room = new SurvivorsPublicationTests.Room();
        for (int sender = 2; sender < 5; sender++)
        {
            Alone(room: room, steps: 100);
            room.HostPort.WireSent.ShouldBeEmpty();
            FoundationCoordinator guest = room.Join(sender: sender);
            room.Exchange(sender: sender, guest: guest, elapsed: 16);
            FoundationRunReadback seen = guest.ReadRunRender().ShouldNotBeNull();
            (FoundationSnapshot roster, JsonElement world) = room.Host.ReadRunPublic().ShouldNotBeNull();
            seen.Roster.Revision.ShouldBe(expected: roster.Revision);
            seen.World.ShouldNotBeNull().GetRawText().ShouldBe(expected: world.GetRawText());
            guest.RequestClose();
            room.Exchange(sender: sender, guest: guest);
            room.HostPort.WireSent.Clear();
            room.Host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 1);
        }
    }

    /// <summary>
    /// A host without a guest builds no public world, neither before the first guest nor after the last one left. With
    /// a guest it builds the world of the current run.
    /// </summary>
    [Fact]
    public void PublicWorld_WithoutAGuest_IsNotBuilt()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: room.Host);
        Alone(room: room, steps: 100);
        LastBuilt(session: session).ShouldBeNull();
        FoundationCoordinator guest = room.Join(sender: 2);
        room.Exchange(sender: 2, guest: guest, elapsed: 16);
        RunPublication built = LastBuilt(session: session).ShouldNotBeNull();
        built.ShouldBeSameAs(expected: CampSafetyTests.Root(session: session));
        guest.RequestClose();
        room.Exchange(sender: 2, guest: guest);
        room.Host.Snapshot.ShouldNotBeNull().Participants.Length.ShouldBe(expected: 1);
        built = LastBuilt(session: session).ShouldNotBeNull();
        Alone(room: room, steps: 100);
        LastBuilt(session: session).ShouldBeSameAs(expected: built);
        CampSafetyTests.Root(session: session).ShouldNotBeSameAs(expected: built);
    }

    /// <summary>
    /// Everybody that reads one publication gets one reading. After a step, a change without a step and a restored
    /// run the reading is a new one of the new state, and a closed session gives none.
    /// </summary>
    [Fact]
    public void PublicWorld_ReadAgain_IsBuiltOnceForEachPublication()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        byte[] saved = session.CaptureRunSnapshot();
        JsonElement last = Read(session: session);
        foreach (Action change in new Action[]
        {
            () => session.Step(elapsedMilliseconds: 0), () => session.Step(elapsedMilliseconds: 1000),
            () => session.TryUpdateVitals(survivorId: "survivor-02", health: 50, stamina: 50).ShouldBeTrue(),
            () => session.TryRestoreRunSnapshot(data: saved, error: out string? _).ShouldBeTrue(),
        })
        {
            change();
            JsonElement next = Read(session: session);
            Equals(objA: next, objB: last).ShouldBeFalse();
            last = next;
        }

        session.Close();
        session.ReadRunPublic().ShouldBeNull();
    }

    /// <summary>Lets the host play on without a guest.</summary>
    private static void Alone(SurvivorsPublicationTests.Room room, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            room.Time += 16;
            room.Host.Update(elapsedMilliseconds: 16);
        }
    }

    /// <summary>
    /// Gets the run whose public world the session built last, or null. Nothing else shows it: a reading looks the
    /// same whether it is new or not.
    /// </summary>
    private static RunPublication? LastBuilt(FoundationSession session)
    {
        FieldInfo field = typeof(SessionAuthority).GetField(name: "_publicRoot",
                bindingAttr: BindingFlags.NonPublic | BindingFlags.Instance).ShouldNotBeNull();
        return (RunPublication?)field.GetValue(obj: session.Authority);
    }

    /// <summary>Reads twice, and compares the reading with a fresh one of the current publication.</summary>
    private static JsonElement Read(FoundationSession session)
    {
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        RunPublication root = CampSafetyTests.Root(session: session);
        roster.ShouldBeSameAs(expected: root.Snapshot);
        world.GetRawText().ShouldBe(expected: RunProjections.Public(root: root).ShouldNotBeNull().world.GetRawText());
        Equals(objA: session.ReadRunPublic().ShouldNotBeNull().world, objB: world).ShouldBeTrue();
        return world;
    }
}
