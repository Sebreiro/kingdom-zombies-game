#if DEBUG
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>
/// The fight fixtures: real zombies that stand on the field and strike by the production rules everybody who comes into
/// the reach of their hands. The field has no campaign, so no wave comes and no zombie walks, and the distances are
/// always the same. Every survivor has a bat in the right hand, a knife in the left one and improvised armor.
/// Every mode begins with nobody in reach of a zombie. In fight-brute a brute stands 1.5 u to the right. In fight-group
/// four shamblers stand at one place 1.15 u to the right, where a bat and a kick reach them and their bare hands do not
/// reach back, and a lone one stands 1.6 u to the left. In fight-club a shambler with a club stands 1.6 u to the right.
/// </summary>
internal static class FightFixture
{
    internal const string Brute = "fight-brute";
    internal const string Group = "fight-group";
    internal const string Club = "fight-club";

    /// <summary>The lone shambler of fight-group. Its number is above those of the group.</summary>
    internal const string Lone = "zombie-000005";

    /// <summary>Reports whether a fixture name selects a fight; names compare ordinally.</summary>
    internal static bool IsFight(string? mode)
    {
        return mode is Brute or Group or Club;
    }

    internal static FoundationSession Create(string mode, string sessionId, string playerId, string actorId,
            RunDefinitions definitions, RunDocuments? documents = null)
    {
        var session = new FoundationSession(sessionId: sessionId, playerId: playerId, actorId: actorId, secret: mode,
                world: new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default,
                        ranges: definitions.Ranges, defenses: [], blockers: [], hostiles: [], anchors: []),
                definitions: definitions, fixtureMode: mode, documents: documents);
        RunPublication root = session.Publication;
        ImmutableArray<RunSurvivor> bodies = [.. Places(mode: mode).Select(selector: (row, index) => Body(
                definitions: definitions, number: index + 1, archetype: row.archetype, away: row.away))];
        RunInventory inventory = root.Inventory;
        foreach (RunSurvivor person in root.Population.Survivors)
        {
            foreach ((string slot, string id) in _kit)
            {
                _ = RunCombatFixture.Equip(inventory: ref inventory, definitions: definitions, owner: person.Id,
                        slot: slot, id: id);
            }
        }

        if (mode is Club)
        {
            _ = RunCombatFixture.Equip(inventory: ref inventory, definitions: definitions, owner: bodies[0].Id,
                    slot: "right-hand", id: "IT-04");
        }

        RunPopulation people = root.Population;
        RunCombatFixture.Require(applied: session.Revisions.TryPublish(participants: root.Snapshot.Participants,
                world: root.World.WithHostiles(hostiles: [.. bodies.Select(selector: body => new WorldHostile(
                        id: body.Id, contact: root.World.ActorContact(survivor: body)))]),
                population: new RunPopulation(survivors: people.Survivors.AddRange(items: bodies),
                        leases: people.Leases, issuedBindings: people.IssuedBindings,
                        lastControlGeneration: people.LastControlGeneration),
                inventory: inventory, campaign: root.Campaign.WithZombies(zombies:
                        [.. bodies.Select(selector: Record)])));
        return session;
    }

    private static readonly (string slot, string id)[] _kit =
            [("right-hand", "IT-06"), ("left-hand", "IT-03"), ("body-armor", "IT-19")];

    /// <summary>
    /// Gets the kinds of the zombies in the order of their numbers, with how far each stands from the start of the
    /// survivors in subunits.
    /// </summary>
    private static IEnumerable<(string archetype, long away)> Places(string mode)
    {
        return mode switch
        {
            Brute => [("brute", 1500)],
            Group =>
            [
                ("shambler", 1150), ("shambler", 1150), ("shambler", 1150), ("shambler", 1150), ("shambler", -1600),
            ],
            Club => [("shambler", 1600)],
            _ => throw new InvalidDataException(message: "FIXTURE_MODE"),
        };
    }

    /// <summary>Makes a rested zombie with full health that looks at the survivors.</summary>
    private static RunSurvivor Body(RunDefinitions definitions, int number, string archetype, long away)
    {
        var body = new RunSurvivor(id: FormattableString.Invariant(formattable: $"zombie-{number:D6}"),
                positionSubunits: RunPopulation.StartingPosition + away, facing: away > 0 ? -1 : 1, health: 0,
                stamina: 0, role: archetype)
        {
            Hostile = true,
        };
        var profile = ActorProfile.Of(definitions: definitions, survivor: body);
        return body with { Health = profile.MaximumHealth, Stamina = profile.MaximumStamina };
    }

    private static ZombieRecord Record(RunSurvivor body)
    {
        return new ZombieRecord
        {
            Id = body.Id,
            WaveId = "fixture.fight",
            SourceId = "fixture.fight",
            Mode = ZombieMode.Attack,
            DestinationId = null,
            TargetId = null,
            Direction = 0,
            StopX = null,
        };
    }
}
#endif
