using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;

namespace KingdomZombies.Verification.Tests;

/// <summary>Shows a fight as the pictures of the host and of a guest read it.</summary>
internal static class FightSight
{
    /// <summary>
    /// Gets a character as the own screen of the host reads it, after proving that a guest reads the same fight out of
    /// the encoded parts of the world.
    /// </summary>
    internal static EquipmentProjectionSubject Seen(FoundationSession session, string id)
    {
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        FoundationProtocol.ValidateWorld(body: world).ShouldBeTrue();
        var assembler = new FoundationPublicWorld();
        (FoundationSnapshot roster, JsonElement world)? received = null;
        foreach (byte[] part in FoundationPublicWorld.Encode(roster: roster, world: world))
        {
            received = assembler.Offer(envelope: FoundationProtocol.Decode(bytes: part));
        }

        EquipmentProjectionSubject host = Find(world: world, id: id);
        EquipmentProjectionSubject guest = Find(world: received.ShouldNotBeNull().world, id: id);
        foreach (EquipmentProjectionSubject copy in new[] { guest, host.Moved(at: (1, 2)) })
        {
            (copy.Hit, copy.Fall, copy.WindUp, copy.ShoveAt, copy.StrikeHeavy, copy.Hurt).ShouldBe(
                    expected: (host.Hit, host.Fall, host.WindUp, host.ShoveAt, host.StrikeHeavy, host.Hurt));
        }

        return host;
    }

    internal static EquipmentProjectionSubject Find(JsonElement world, string id)
    {
        return FoundationEquipmentProjection.Read(revision: 1, world: world).Actors.Single(predicate: actor =>
                StringComparer.Ordinal.Equals(x: actor.Id, y: id));
    }

    /// <summary>Gets the HUD of the player of a run on one computer.</summary>
    internal static FoundationHudState Hud(FoundationSession session)
    {
        (long revision, long generation, JsonElement header) = Status(session: session);
        return FoundationHudState.Read(view: new FoundationRunView(revision: revision, epoch: generation, token: 0,
                header: header, rows: []), survivor: SurvivorsMeleeTests.Owner, generation: generation)
                .ShouldNotBeNull();
    }

    /// <summary>Gets the private status that the host makes for its own player.</summary>
    internal static (long revision, long generation, JsonElement header) Status(FoundationSession session)
    {
        (long revision, ImmutableArray<(string scope, long generation, long token, JsonElement header,
                ImmutableArray<JsonElement> rows)> views) = session.ReadRunViews(identity:
                        (session.Snapshot.SessionId, "local", "host"))
                        ?? throw new InvalidOperationException(message: "CURRENT_RUN_VIEW");
        (_, long generation, _, JsonElement header, _) = views.Single(predicate: row => row.scope is "status");
        return (revision, generation, header);
    }
}
