#if DEBUG
using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>
/// The camp fixture family: the authored production camp, in most modes with two stationary hostile stand-ins. camp
/// places the threats on the left exterior with the right side clear; camp-breach places them inside the refuge;
/// camp-portal destroys the first left portal, keeps the left side clear and mirrors the threats on the right.
/// camp-works is the paid-works camp: every portal stays active, the threats stand at the camp-portal station beyond
/// the right wall site and the stash holds extra money for purchases. camp-jobs is the full camp of
/// <see cref="CampJobsFixture"/> with the threats of camp. camp-last-portal is camp with only the first right portal
/// alive. These six keep every authored wall and tower site unbuilt: structures come from production construction or
/// a test-added WorldDefense. camp-siege has no stand-in; it starts with walls, a tower, armed warriors and a full
/// stash. fixture-structure-attack targets any living defense through a production hostile arrow, and
/// fixture-portal-attack hits a living portal for the local survivor.
/// </summary>
internal static class CampCombatFixture
{
    /// <summary>
    /// Fires one production hostile arrow from a named bow-armed stand-in at the middle of a named living defense. The
    /// fixture never edits a defense, health or the world itself: all damage comes from the production arrow.
    /// Access is checked before the request is read: no fixture mode, a non-local binding or a non-positive sequence
    /// is AccessLost, and a Phase 6 mode is Unavailable. The request must be an object with exactly one string
    /// Attacker and one string Target that pass RunCamp.ValidId; other members, such as the automation envelope's
    /// action, sequence and nonce, are ignored. The attacker must be a living hostile holding IT-07 in either hand and
    /// the target a living WorldDefense, both matched ordinally; anything else is InvalidAction. Validation runs
    /// before the production attack fence, so a retry after the target is destroyed reports InvalidAction and changes
    /// nothing, and no path applies damage twice. Bow and ammunition statuses are RunCombat.Prepare's own results.
    /// </summary>
    internal static (string status, bool replayed) TriggerStructure(FoundationSession session,
            RunPublication root, ItemActionController controller, long sequence,
            JsonElement request)
    {
        if (session.FixtureMode is null || controller.BindingId is not "local" || sequence <= 0)
        {
            return ("AccessLost", false);
        }

        if (!RunCombatFixture.IsCamp(mode: session.FixtureMode))
        {
            return ("Unavailable", false);
        }

        if (ReadStructureRequest(request: request) is not { } names
                || StructureAttacker(root: root, id: names.attacker) is not { } attacker
                || StructureTarget(root: root, id: names.target) is not { } target)
        {
            return ("InvalidAction", false);
        }

        CombatOutcome outcome = session.AttackUncontrolled(survivorId: attacker.Id, sequence: sequence,
                aim: new CombatAim(x: target.Contact.X, y: target.Contact.Y + StructureAimHeight));
        return (outcome.Status.ToString(), outcome.Replayed);
    }

    /// <summary>
    /// Adds one hit of the local survivor on a living portal to the combat state and publishes it. Lost health,
    /// defenders, retaliation, lost waves, returning squads and the victory come from the normal campaign rules; the
    /// fixture writes none of them. Access comes first, as in <see cref="TriggerStructure"/>: no fixture mode, a
    /// non-local binding, a non-positive sequence, a lost control or an ended run is AccessLost, and a mode without a
    /// camp is Unavailable. The request must be an object with exactly one string Target and one number Damage above 0
    /// and at most 10,000; other members are ignored. A wrong request or a portal that does not live is InvalidAction.
    /// A repeated sequence replays its answer and hits once. Its receipt has the survivor and generation 0, which no
    /// player's attack uses, so a saved run with it stays valid.
    /// </summary>
    internal static (string status, bool replayed) TriggerPortal(FoundationSession session, RunPublication root,
            ItemActionController controller, long sequence, JsonElement request)
    {
        if (session.FixtureMode is null || controller.BindingId is not "local" || sequence <= 0)
        {
            return ("AccessLost", false);
        }

        if (!RunCombatFixture.IsCamp(mode: session.FixtureMode))
        {
            return ("Unavailable", false);
        }

        if (session.Commands.CurrentControl(current: root, controller: controller) is not { } lease)
        {
            return ("AccessLost", false);
        }

        if (ReadPortalRequest(request: request) is not { } blow)
        {
            return ("InvalidAction", false);
        }

        (string id, long generation) key = (lease.SurvivorId, 0);
        if (session.AttackRequests.TryGetValue(key: key, value: out (long sequence, CombatStatus status) previous)
                && sequence <= previous.sequence)
        {
            return sequence == previous.sequence ? (previous.status.ToString(), true)
                    : (nameof(CombatStatus.StaleRequest), false);
        }

        if (!root.Campaign.Portals.Any(predicate: portal => portal.DestroyedAt is null
                && StringComparer.Ordinal.Equals(x: portal.Id, y: blow.target)))
        {
            return ("InvalidAction", false);
        }

        var hit = new PortalHit(portalId: blow.target, sourceId: lease.SurvivorId,
                sourceKind: DamageSourceKind.Survivor, damage: blow.damage, at: root.ElapsedMilliseconds);
        CombatStatus status = session.Revisions.TryPublish(participants: root.Snapshot.Participants,
                combat: root.Combat.WithPortalHit(hit: hit)) ? CombatStatus.Accepted : CombatStatus.Rejected;
        session.AttackRequests[key] = (sequence, status);
        return (status.ToString(), false);
    }

    internal static FoundationSession CreateCamp(string mode, string sessionId, string playerId, string actorId,
            RunDefinitions definitions, RunDocuments? documents = null)
    {
        RunWorld world = RunWorld.Foundation;
        var configuredWorld = new RunWorld(origin: world.Origin, groundContactSubunits: world.GroundContactSubunits,
                mainBuilding: world.MainBuilding, ranges: definitions.Ranges, defenses: world.Defenses,
                blockers: world.Blockers, hostiles: world.Hostiles, anchors: world.Anchors);
        var session = new FoundationSession(sessionId: sessionId, playerId: playerId, actorId: actorId, secret: mode,
                world: configuredWorld, definitions: definitions, fixtureMode: mode, authoredCamp: true,
                destroyedPortals: DestroyedPortals(mode: mode, definitions: definitions), documents: documents);
        if (mode is "camp-siege")
        {
            RunCombatFixture.Require(applied: session.UnderInventoryAuthority(action: root => root is not null
                    && PublishSiege(session: session, root: root)));
            return session;
        }

        (long x, int facing) = CampThreat(mode: mode, definitions: definitions);
        RunCombatFixture.Require(applied: session.TryAddHostile(id: RunCombatFixture.CampMelee, position: x,
                facing: facing, health: definitions.MaximumHealth));
        RunCombatFixture.Require(applied: session.TryAddHostile(id: RunCombatFixture.CampRanged, position: x,
                facing: facing, health: definitions.MaximumHealth));
        RunCombatFixture.Require(applied: session.TryEditInventory(edit: (inventory, _, _) => CampKit(
                inventory: inventory, definitions: definitions)));
        if (mode is "camp-works")
        {
            RunCombatFixture.Require(applied: session.TryEditInventory(edit: (inventory, _, _) => CampFunds(
                    inventory: inventory, definitions: definitions)));
        }

        if (mode is CampJobsFixture.Mode)
        {
            RunCombatFixture.Require(applied: CampJobsFixture.Fill(session: session));
        }

        return session;
    }

    // Half the 2 500-subunit defense contact box of RunProjectiles.Trace for hostile arrows.
    private const long StructureAimHeight = 1250;

    // The extra full money stacks of camp-works and camp-siege.
    private const int FundsStacks = 10;

    // The extra weapons of each kind and the extra full arrow stacks in the stash of camp-siege.
    private const int SiegeStock = 10;

    // The people of camp-siege. A usual start has fewer, so the next recruits fill the camp up.
    private const int SiegePeople = 8;

    private const decimal HeaviestBlow = 10_000;
    private const string MeleeRole = "melee-warrior";
    private const string ArcherRole = "warrior-archer";

    // The warriors of camp-siege by survivor ordinal. The first survivor stays with the host, the last one has no job.
    private static readonly ImmutableArray<(int ordinal, string role)> _siegeWarriors =
    [
        (2, MeleeRole), (3, MeleeRole), (4, MeleeRole), (5, ArcherRole), (6, ArcherRole), (7, ArcherRole),
    ];

    /// <summary>
    /// Places the stand-in pair from packaged content. camp, camp-jobs, camp-last-portal and camp-portal stand 1 u
    /// inside the tier-1 guard range of the first tower on their side, beyond the 12 u danger reach of the first wall
    /// and tower sites and inside the danger reach of the first clearing; camp-works uses the camp-portal station.
    /// camp-breach stands half a refuge from the main building: already inside the refuge and within the 12 u danger
    /// reach of the main building and stash, while the starting survivors stand 14 u away. A content change that
    /// pushes the pair beyond the travel limit fails setup with FIXTURE_SETUP.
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
        MapSide side = right ? MapSide.Right : MapSide.Left;
        StructureSite tower = definitions.Camp.Sites.Towers.Single(predicate: site =>
                site.Side == side && site.Ordinal == 1);
        return right ? (checked(tower.XSubunits + reach), -1) : (checked(tower.XSubunits - reach), 1);
    }

    /// <summary>
    /// Names the destroyed portals: camp-portal destroys the first left portal, camp-last-portal every portal except
    /// the first right one, and every other camp mode none. The session constructor validates the list, derives the
    /// barriers and marks the portals inactive.
    /// </summary>
    private static ImmutableArray<string> DestroyedPortals(string mode, RunDefinitions definitions)
    {
        return mode switch
        {
            "camp-portal" => [definitions.Camp.Sites.Portals.Single(predicate: portal =>
                    portal is { Side: MapSide.Left, Ordinal: 1 }).Id],
            "camp-last-portal" => [.. definitions.Camp.Sites.Portals.Where(predicate: portal =>
                    portal is not { Side: MapSide.Right, Ordinal: 1 }).Select(selector: portal => portal.Id)],
            _ => [],
        };
    }

    /// <summary>
    /// Arms the warriors of camp-siege with the essentials of their role and fills the stash with the money of
    /// camp-works, ten clubs, ten bows and ten full stacks of arrows beside the usual start.
    /// </summary>
    private static RunInventory? SiegeKit(RunInventory inventory, RunDefinitions definitions)
    {
        int stack = definitions.Items["IT-02"].MaxStack;
        foreach ((int ordinal, string role) in _siegeWarriors)
        {
            string owner = RunPopulation.SurvivorId(ordinal: ordinal);
            _ = RunCombatFixture.Equip(inventory: ref inventory, definitions: definitions, owner: owner,
                    slot: "left-hand", id: role is ArcherRole ? "IT-07" : "IT-04");
            if (role is ArcherRole)
            {
                _ = RunCombatFixture.Equip(inventory: ref inventory, definitions: definitions, owner: owner,
                        slot: "right-hand", id: "IT-02", quantity: stack);
            }
        }

        RunInventory? stocked = CampFunds(inventory: inventory, definitions: definitions);
        foreach ((string id, int quantity) in new[] { ("IT-04", SiegeStock), ("IT-07", SiegeStock),
                ("IT-02", checked(SiegeStock * stack)) })
        {
            stocked = stocked is null ? null : RunStash.DepositNew(inventory: stocked, definitions: definitions,
                    definitionId: id, quantity: quantity);
        }

        return stocked;
    }

    /// <summary>
    /// Publishes the first wall of both sides and the first left tower, completed at tier 1 with full health, together
    /// with the people, the roles of the warriors and the kit. The barracks stand on their last level, so the camp has
    /// places for the warriors that a test buys. The campaign gives each warrior its side in the same publication.
    /// </summary>
    private static bool PublishSiege(FoundationSession session, RunPublication root)
    {
        RunDefinitions definitions = root.Definitions;
        if (CampJobsFixture.Join(root: root, count: SiegePeople) is not { } crew
                || SiegeKit(inventory: crew.inventory, definitions: definitions) is not { } inventory)
        {
            return false;
        }

        SiteMap map = definitions.Camp.Sites;
        string[] first = [.. map.Walls.Where(predicate: site => site.Ordinal == 1).Select(selector: site => site.Id),
            map.Towers.Single(predicate: site => site is { Side: MapSide.Left, Ordinal: 1 }).Id];
        (RunCamp camp, RunWorld world) = (root.Camp.WithPeople(people: crew.people), root.World);
        foreach (CampStructure site in root.Camp.Sites.Structures.Where(predicate: site =>
                site.Kind == SiteKind.Barracks || first.Contains(value: site.Id, comparer: StringComparer.Ordinal)))
        {
            (camp, world) = CampJobsFixture.Stand(camp: camp, world: world, definitions: definitions, site: site,
                    tier: site.Kind == SiteKind.Barracks ? CampBuildingSites.HighestTier(definitions: definitions,
                            kind: site.Kind) : 1);
        }

        RunPopulation population = crew.population;
        foreach ((int ordinal, string role) in _siegeWarriors)
        {
            string id = RunPopulation.SurvivorId(ordinal: ordinal);
            RunSurvivor person = population.Survivors.Single(predicate: row => StringComparer.Ordinal.Equals(
                    x: row.Id, y: id));
            population = population.Replace(previous: person, current: person with { Role = role });
        }

        return RunInventoryRules.IsValid(inventory: inventory, definitions: definitions, population: population)
                && session.Revisions.TryPublish(participants: root.Snapshot.Participants, world: world,
                        population: population, inventory: inventory, camp: camp);
    }

    private static RunInventory CampKit(RunInventory inventory, RunDefinitions definitions)
    {
        _ = RunCombatFixture.Equip(inventory: ref inventory, definitions: definitions,
                owner: RunCombatFixture.CampMelee, slot: "left-hand", id: "IT-04");
        _ = RunCombatFixture.Equip(inventory: ref inventory, definitions: definitions,
                owner: RunCombatFixture.CampRanged, slot: "left-hand", id: "IT-07");
        _ = RunCombatFixture.Equip(inventory: ref inventory, definitions: definitions,
                owner: RunCombatFixture.CampRanged, slot: "right-hand", id: "IT-02",
                quantity: definitions.Items["IT-02"].MaxStack);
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

    private static (string target, decimal damage)? ReadPortalRequest(JsonElement request)
    {
        if (request.ValueKind is not JsonValueKind.Object)
        {
            return null;
        }

        JsonProperty[] targets = [.. request.EnumerateObject().Where(predicate: member => member.NameEquals(
                text: "Target"))];
        JsonProperty[] damages = [.. request.EnumerateObject().Where(predicate: member => member.NameEquals(
                text: "Damage"))];
        return targets is [{ Value.ValueKind: JsonValueKind.String } named] && named.Value.GetString() is { } target
                && RunCamp.ValidId(id: target) && damages is [{ Value.ValueKind: JsonValueKind.Number } counted]
                && counted.Value.TryGetDecimal(value: out decimal damage) && damage is > 0 and <= HeaviestBlow
                ? (target, damage) : null;
    }

    private static RunSurvivor? StructureAttacker(RunPublication root, string id)
    {
        RunSurvivor? attacker = root.Population.Survivors.FirstOrDefault(predicate: survivor =>
                StringComparer.Ordinal.Equals(x: survivor.Id, y: id));
        return attacker is { Hostile: true, Health: > 0 }
                && (root.Inventory.Equipped(survivorId: attacker.Id, slot: "left-hand") is { DefinitionId: "IT-07" }
                        || root.Inventory.Equipped(survivorId: attacker.Id, slot: "right-hand")
                                is { DefinitionId: "IT-07" })
                ? attacker : null;
    }

    private static WorldDefense? StructureTarget(RunPublication root, string id)
    {
        WorldDefense? target = root.World.Defenses.Cast<WorldDefense?>().FirstOrDefault(predicate: defense =>
                StringComparer.Ordinal.Equals(x: defense?.Id, y: id));
        return target is { Living: true } ? target : null;
    }
}
#endif
