#if DEBUG
using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>
/// The Phase 7 camp fixture family: the authored production camp with two stationary hostile stand-ins. camp places
/// the threats on the left exterior with the right side clear; camp-breach places them inside the refuge; camp-portal
/// destroys the first left portal, keeps the left side clear and mirrors the threats on the right. camp-works is the
/// paid-works camp: every portal stays active, the threats stand at the camp-portal station beyond the right wall
/// site and the stash holds extra money for purchases. All four keep every authored wall and tower site unbuilt.
/// Structures come from production construction or a test-added RunWorld.Defense, and fixture-structure-attack
/// targets any living defense through a production hostile arrow.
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
        return mode is "camp" or "camp-breach" or "camp-portal" or "camp-works";
    }

    /// <summary>
    /// Fires one production hostile arrow from a named bow-armed stand-in at the middle of a named living defense. The
    /// fixture never edits a defense, health or the world itself: all damage comes from the production arrow.
    /// Access is checked before the request is read: no fixture mode, a non-local binding or a non-positive sequence
    /// is AccessLost, and a Phase 6 mode is Unavailable. The request must be an object with exactly one string
    /// Attacker and one string Target that pass RunCamp.ValidId; other members, such as the automation envelope's
    /// action, sequence and nonce, are ignored. The attacker must be a living hostile holding IT-07 in either hand and
    /// the target a living RunWorld.Defense, both matched ordinally; anything else is InvalidAction. Validation runs
    /// before the production attack fence, so a retry after the target is destroyed reports InvalidAction and changes
    /// nothing, and no path applies damage twice. Bow and ammunition statuses are RunCombat.Prepare's own results.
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

        if (ReadStructureRequest(request: request) is not { } names
                || StructureAttacker(root: root, id: names.attacker) is not { } attacker
                || StructureTarget(root: root, id: names.target) is not { } target)
        {
            return ("InvalidAction", false);
        }

        RunCombat.Outcome outcome = session.AttackUncontrolled(survivorId: attacker.Id, sequence: sequence,
                aim: new RunCombat.Aim(x: target.Contact.X, y: target.Contact.Y + StructureAimHeight));
        return (outcome.Status.ToString(), outcome.Replayed);
    }

    // Half the 2 500-subunit defense contact box of RunProjectiles.Trace for hostile arrows.
    private const long StructureAimHeight = 1250;

    // The extra full money stacks of camp-works.
    private const int FundsStacks = 10;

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
        if (mode is "camp-works")
        {
            Require(applied: session.TryEditInventory(edit: (inventory, _, _) => CampFunds(inventory: inventory,
                    definitions: definitions)));
        }

        return session;
    }

    /// <summary>
    /// Places the stand-in pair from packaged content. camp and camp-portal stand 1 u inside the tier-1 guard range of
    /// the first tower on their side, beyond the 12 u danger reach of the first wall and tower sites and inside the
    /// danger reach of the first clearing; camp-works uses the camp-portal station. camp-breach stands half a refuge
    /// from the main building: already inside the refuge and within the 12 u danger reach of the main building and
    /// stash, while the starting survivors stand 14 u away. A content change that pushes the pair beyond the travel
    /// limit fails setup with FIXTURE_SETUP.
    /// </summary>
    private static (long x, int facing) CampThreat(string mode, RunDefinitions definitions)
    {
        if (mode is "camp-breach")
        {
            return (checked(RunWorld.Foundation.MainBuilding.X
                    + definitions.Ranges.RefugeUnits * RunWorld.SubunitsPerUnit / 2), -1);
        }

        long reach = checked(definitions.Camp.Guards.Profile(tier: 1).RangeSubunits - RunWorld.SubunitsPerUnit);
        bool right = mode is "camp-portal" or "camp-works";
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

    /// <summary>
    /// Mints the paid-works camp's extra money: FundsStacks full IT-01 stacks through the production stash minting
    /// helper, so the stash grows by free cells and new pages exactly as sale proceeds do. With every portal active
    /// and the stand-ins beyond the right wall site, their arrows reach main, right.wall.1 and right.tower.1 while the
    /// workers stay outside the 12 u danger reach, and right.clearing.1 lies inside it.
    /// </summary>
    private static RunInventory? CampFunds(RunInventory inventory, RunDefinitions definitions)
    {
        return RunStash.DepositNew(inventory: inventory, definitions: definitions, definitionId: "IT-01",
                quantity: checked(FundsStacks * definitions.Items["IT-01"].MaxStack));
    }

    private static (string attacker, string target)? ReadStructureRequest(JsonElement request)
    {
        if (request.ValueKind is not JsonValueKind.Object)
        {
            return null;
        }

        string? attacker = null;
        string? target = null;
        int attackers = 0;
        int targets = 0;
        foreach (JsonProperty member in request.EnumerateObject())
        {
            if (member.NameEquals(text: "Attacker"))
            {
                attackers++;
                attacker = member.Value.ValueKind is JsonValueKind.String ? member.Value.GetString() : null;
            }
            else if (member.NameEquals(text: "Target"))
            {
                targets++;
                target = member.Value.ValueKind is JsonValueKind.String ? member.Value.GetString() : null;
            }
        }

        return attackers == 1 && targets == 1 && attacker is not null && target is not null
                && RunCamp.ValidId(id: attacker) && RunCamp.ValidId(id: target) ? (attacker, target) : null;
    }

    private static RunPopulation.Survivor? StructureAttacker(FoundationSession.RunPublication root, string id)
    {
        RunPopulation.Survivor? attacker = root.Population.Survivors.FirstOrDefault(predicate: survivor =>
                StringComparer.Ordinal.Equals(x: survivor.Id, y: id));
        return attacker is { Hostile: true, Health: > 0 }
                && (root.Inventory.Equipped(survivorId: attacker.Id, slot: "left-hand") is { DefinitionId: "IT-07" }
                        || root.Inventory.Equipped(survivorId: attacker.Id, slot: "right-hand")
                                is { DefinitionId: "IT-07" })
                ? attacker : null;
    }

    private static RunWorld.Defense? StructureTarget(FoundationSession.RunPublication root, string id)
    {
        RunWorld.Defense? target = root.World.Defenses.Cast<RunWorld.Defense?>().FirstOrDefault(predicate: defense =>
                StringComparer.Ordinal.Equals(x: defense?.Id, y: id));
        return target is { Living: true } ? target : null;
    }
}
#endif
