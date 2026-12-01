#if DEBUG
using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Core;

/// <summary>
/// The Phase 7 camp fixture family: the authored production camp with two stationary hostile stand-ins. camp places
/// the threats on the left exterior with the right side clear; camp-breach places them inside the refuge; camp-portal
/// destroys the first left portal, keeps the left side clear and mirrors the threats on the right. All three keep
/// every authored wall and tower site unbuilt. Structures come from production construction or a test-added
/// RunWorld.Defense, and fixture-structure-attack targets any living defense through a production hostile arrow.
/// </summary>
internal static partial class RunCombatFixture
{
    /// <summary>
    /// The melee stand-in. It sorts before the ranged stand-in in ordinal order on purpose: when both stand at the
    /// same distance, a guard's attacker preference is observable over the stable-ID tie-break.
    /// </summary>
    internal const string CampMelee = "fixture.camp.melee";

    /// <summary>The bow-armed stand-in that fires structure attacks.</summary>
    internal const string CampRanged = "fixture.camp.ranged";

    /// <summary>Reports whether a fixture name selects the camp family; names compare ordinally.</summary>
    internal static bool IsCamp(string? mode)
    {
        return mode is "camp" or "camp-breach" or "camp-portal";
    }

    /// <summary>
    /// Fires one production hostile arrow from a named bow-armed stand-in at the middle of a named living defense. The
    /// fixture never edits a defense, health or the world itself: all damage comes from the production arrow.
    /// </summary>
    internal static (string status, bool replayed) TriggerStructure(FoundationSession session,
            FoundationSession.RunPublication root, RunItemActions.Controller controller, long sequence,
            JsonElement request)
    {
        if (session.FixtureMode is null || controller.BindingId is not "local" || sequence <= 0)
        {
            return ("AccessLost", false);
        }

        if (!IsCamp(mode: session.FixtureMode))
        {
            return ("Unavailable", false);
        }

        if (ReadStructureRequest(request: request) is not { } names)
        {
            return ("InvalidAction", false);
        }

        RunPopulation.Survivor? attacker = root.Population.Survivors.FirstOrDefault(predicate: survivor =>
                StringComparer.Ordinal.Equals(x: survivor.Id, y: names.attacker));
        if (attacker is not { Hostile: true, Health: > 0 })
        {
            return ("InvalidAction", false);
        }

        RunWorld.Defense? target = root.World.Defenses.Cast<RunWorld.Defense?>().FirstOrDefault(predicate: defense =>
                StringComparer.Ordinal.Equals(x: defense?.Id, y: names.target));
        if (target is not { Living: true } defended)
        {
            return ("InvalidAction", false);
        }

        RunCombat.Outcome outcome = session.AttackUncontrolled(survivorId: attacker.Id, sequence: sequence,
                aim: new RunCombat.Aim(x: defended.Contact.X, y: defended.Contact.Y + StructureAimHeight));
        return (outcome.Status.ToString(), outcome.Replayed);
    }

    // Half the 2 500-subunit contact height that RunProjections gives a defense for hostile arrows.
    private const long StructureAimHeight = 1250;

    private static FoundationSession CreateCamp(string mode, string sessionId, string playerId, string actorId,
            RunDefinitions definitions)
    {
        RunWorld world = RunWorld.Foundation;
        var configuredWorld = new RunWorld(origin: world.Origin, groundContactSubunits: world.GroundContactSubunits,
                mainBuilding: world.MainBuilding, ranges: definitions.Ranges, defenses: world.Defenses,
                blockers: world.Blockers, hostiles: world.Hostiles, anchors: world.Anchors);
        var session = new FoundationSession(sessionId: sessionId, playerId: playerId, actorId: actorId,
                world: configuredWorld, definitions: definitions, fixtureMode: mode, authoredCamp: true,
                destroyedPortals: DestroyedPortals(mode: mode, definitions: definitions));
        (long x, int facing) = CampThreat(mode: mode, definitions: definitions);
        Require(applied: session.TryAddHostile(id: CampMelee, position: x, facing: facing,
                health: definitions.MaximumHealth));
        Require(applied: session.TryAddHostile(id: CampRanged, position: x, facing: facing,
                health: definitions.MaximumHealth));
        Require(applied: session.TryEditInventory(edit: (inventory, _, _) => CampKit(inventory: inventory,
                definitions: definitions)));
        return session;
    }

    /// <summary>
    /// Places the stand-in pair from packaged content. camp and camp-portal stand 1 u inside the tier-1 guard range of
    /// the first tower on their side, beyond the 12 u danger reach of the first wall and tower sites and inside the
    /// danger reach of the first clearing. camp-breach stands half a refuge from the main building: already inside
    /// the refuge and within the 12 u danger reach of the main building and stash, while the starting survivors stand
    /// 14 u away. A content change that pushes the pair beyond the travel limit fails setup with FIXTURE_SETUP.
    /// </summary>
    private static (long x, int facing) CampThreat(string mode, RunDefinitions definitions)
    {
        if (mode is "camp-breach")
        {
            return (checked(RunWorld.Foundation.MainBuilding.X
                    + definitions.Ranges.RefugeUnits * RunWorld.SubunitsPerUnit / 2), -1);
        }

        long reach = checked(definitions.Camp.Guards.Profile(tier: 1).RangeSubunits - RunWorld.SubunitsPerUnit);
        bool right = mode is "camp-portal";
        RunCampDefinitions.Side side = right ? RunCampDefinitions.Side.Right : RunCampDefinitions.Side.Left;
        RunCampDefinitions.Site tower = definitions.Camp.Sites.Towers.Single(predicate: site =>
                site.Side == side && site.Ordinal == 1);
        return right ? (checked(tower.XSubunits + reach), -1) : (checked(tower.XSubunits - reach), 1);
    }

    /// <summary>
    /// Names the destroyed portals: camp-portal destroys the first left portal, every other camp mode none. The
    /// session constructor validates the list, derives the barriers and marks the portal inactive.
    /// </summary>
    private static ImmutableArray<string> DestroyedPortals(string mode, RunDefinitions definitions)
    {
        return mode is "camp-portal"
                ? [definitions.Camp.Sites.Portals.Single(predicate: portal =>
                        portal is { Side: RunCampDefinitions.Side.Left, Ordinal: 1 }).Id]
                : [];
    }

    private static RunInventory CampKit(RunInventory inventory, RunDefinitions definitions)
    {
        _ = Equip(inventory: ref inventory, definitions: definitions, owner: CampMelee, slot: "left-hand",
                id: "IT-04");
        _ = Equip(inventory: ref inventory, definitions: definitions, owner: CampRanged, slot: "left-hand",
                id: "IT-07");
        _ = Equip(inventory: ref inventory, definitions: definitions, owner: CampRanged, slot: "right-hand",
                id: "IT-02", quantity: definitions.Items["IT-02"].MaxStack);
        return inventory;
    }

    private static (string attacker, string target)? ReadStructureRequest(JsonElement request)
    {
        if (request.ValueKind is not JsonValueKind.Object
                || !request.TryGetProperty(propertyName: "Attacker", value: out JsonElement attacker)
                || !request.TryGetProperty(propertyName: "Target", value: out JsonElement target)
                || attacker.ValueKind is not JsonValueKind.String || target.ValueKind is not JsonValueKind.String)
        {
            return null;
        }

        return (attacker.GetString() ?? string.Empty, target.GetString() ?? string.Empty);
    }
}
#endif
