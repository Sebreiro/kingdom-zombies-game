using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Projections.CampProjections;
using static KingdomZombies.Core.Projections.ViewProjections;

namespace KingdomZombies.Core.Projections;

/// <summary>
/// Builds detached public and private values at the current host authority boundary and hands living-control
/// actions to <see cref="RunActionDispatch"/>. The camp values come from <see cref="CampProjections"/>, the actor
/// and corpse rows and the private windows from <see cref="ViewProjections"/>, the item rows from
/// <see cref="ItemProjections"/> and the living HUD from <see cref="HudProjections"/>.
/// </summary>
internal static class RunProjections
{
    internal static (string survivorId, long generation, long deathGeneration)? Control(
            RunPublication? root, (string session, string binding, string player) identity)
    {
        if (root is null || !StringComparer.Ordinal.Equals(x: root.Snapshot.SessionId, y: identity.session)
                || !root.Snapshot.Participants.Any(predicate: participant => participant.Ready
                        && StringComparer.Ordinal.Equals(x: participant.BindingId, y: identity.binding)
                        && StringComparer.Ordinal.Equals(x: participant.Actor.PlayerId, y: identity.player)))
        {
            return null;
        }

        SuccessionView? view = RunSuccession.Read(current: root, binding: identity.binding);
        return (view?.SurvivorId ?? "", view?.Generation ?? 0, view?.DeathGeneration ?? 0);
    }

    /// <summary>
    /// Builds the world that everybody may see. The campaign rows and what the explored ground hides come from
    /// <see cref="CampaignProjections"/>.
    /// </summary>
    internal static (FoundationSnapshot roster, JsonElement world)? Public(RunPublication? root)
    {
        if (root is null)
        {
            return null;
        }

        RunWorld world = root.World;
        ILookup<string, InventoryItem> worn = HostileProjections.Worn(root: root);
        ILookup<string, InventoryItem> buried = HostileProjections.Buried(root: root);
        ImmutableArray<(LootDeath death, RunSurvivor zombie)> fallen = HostileProjections.Fallen(root: root);
        var bodies = fallen.Select(selector: row => row.death.CorpseId)
                .ToHashSet(comparer: StringComparer.Ordinal);
        var data = new
        {
            Elapsed = root.ElapsedMilliseconds,
            OriginX = world.Origin.X,
            Ground = world.Origin.Y + world.GroundContactSubunits,
            CampLeft = world.CampBorders.left,
            CampRight = world.CampBorders.right,
            Clock = CampClock(root: root),
            Outcome = CampaignProjections.Outcome(root: root),
            Actors = root.Population.Survivors.Where(predicate: actor => actor.Health > 0 && actor.InsideId is null
                    && !HostileProjections.IsZombie(definitions: root.Definitions, survivor: actor))
                    .Select(selector: actor => Actor(root: root, actor: actor, gear: [.. worn[key: actor.Id]])),
            Hostiles = HostileProjections.Alive(root: root, worn: worn),
            Corpses = root.Loot.Deaths.Values.Where(predicate: death => !bodies.Contains(item: death.CorpseId)
                    && root.Loot.Targets.ContainsKey(key: death.CorpseId)).Select(selector: death =>
                            Corpse(root: root, death: death, gear: [.. buried[key: death.CorpseId]])),
            Bodies = HostileProjections.Dead(root: root, fallen: fallen, worn: buried),
            Defenses = world.Defenses.Select(selector: defense => new
            {
                defense.Id,
                defense.Contact.X,
                defense.Contact.Y,
                defense.Living,
                defense.Completed,
                defense.IsWall,
            }),
            Loot = Loot(root: root, bodies: bodies),
            Arrows = Shots(root: root, type: ProjectileType.Arrow),
            Spits = Shots(root: root, type: ProjectileType.Spit),
            Impacts = root.Combat.Marks.Where(predicate: mark => CampaignProjections.Seen(root: root, mark: mark))
                    .Select(selector: mark => Impact(root: root, mark: mark)),
            Explored = CampaignProjections.Explored(root: root),
            Portals = CampPortals(root: root),
            Rallies = CampaignProjections.Rallies(root: root),
            Sites = CampSites(root: root),
            Plants = CampPlants(root: root),
            Wildlife = CampWildlife(root: root),
            People = CampPeople(root: root),
            Guards = CampGuards(root: root),
            CampEvents = CampEvents(root: root),
            Works = CampWorksRows.Public(root: root),
        };
        return (root.Snapshot, JsonSerializer.SerializeToElement(value: data));
    }

    internal static (long revision, ImmutableArray<(string scope, long generation, long token, JsonElement header,
            ImmutableArray<JsonElement> rows)> views)? Private(FoundationSession session,
                    RunPublication? root, (string session, string binding, string player) identity,
                    long? ownGrid, long? externalGrid, bool includeItems, ImmutableArray<long> ownWindows,
                    ImmutableArray<long> externalWindows, int nearbyPage, (long token, int page) externalPage,
                    bool includeExternal, bool includeCamp = false)
    {
        if (root is null || Control(root: root, identity: identity) is not { } control)
        {
            return null;
        }

        RunSurvivor? owner = root.Population.Survivors.FirstOrDefault(predicate: actor =>
                StringComparer.Ordinal.Equals(x: actor.Id, y: control.survivorId));
        JsonElement status = StatusView(root: root, binding: identity.binding, control: control, owner: owner);
        if (control.generation == 0)
        {
            return (root.Snapshot.Revision, [("status", control.generation, 0, status, [])]);
        }

        var controller = new ItemActionController(sessionId: identity.session, bindingId: identity.binding,
                generation: control.generation);
        if (!includeItems && !includeExternal)
        {
            (ImmutableArray<ExternalAccessTarget> targets, ItemActionStatus availability,
                    long selectedToken) nearby = session.ItemActions.ReadNearby(controller: controller);
            return (root.Snapshot.Revision, WithCamp(root: root, owner: owner, generation: control.generation,
                    include: includeCamp, views: [("status", control.generation, 0, status, []),
                        NearbyView(generation: control.generation, targets: nearby.targets,
                                availability: nearby.availability, selectedToken: nearby.selectedToken,
                                page: nearbyPage)]));
        }

        ItemActionView? view = session.ItemActions.Read(controller: controller);
        if (view is null)
        {
            return null;
        }

        return (root.Snapshot.Revision, WithCamp(root: root, owner: owner, generation: control.generation,
                include: includeCamp, views: InventoryViews(root: root, view: view, generation: control.generation,
                        status: status, ownGrid: ownGrid, externalGrid: externalGrid,
                        ownWindows: ownWindows, externalWindows: externalWindows, nearbyPage: nearbyPage,
                        externalPage: externalPage, includeItems: includeItems)));
    }

    internal static (string status, bool replayed) Dispatch(FoundationSession session,
            RunPublication root, ItemActionController controller, long sequence,
            string kind, JsonElement request)
    {
        return RunActionDispatch.Dispatch(session: session, root: root, controller: controller, sequence: sequence,
                kind: kind, request: request);
    }

    /// <summary>
    /// Gets the stash, the piles and the corpses of survivors. A pile on unexplored ground has no row: it shows where
    /// a zombie died that nobody can know.
    /// </summary>
    private static ImmutableArray<JsonElement> Loot(RunPublication root, HashSet<string> bodies)
    {
        return [.. root.World.Anchors.Where(predicate: anchor => anchor.Kind == WorldAccess.Stash
                || root.Loot.Targets.TryGetValue(key: anchor.Id, value: out LootTarget? target)
                        && target.Anchor == anchor && !bodies.Contains(item: anchor.Id)
                        && !CampaignProjections.HiddenLoot(root: root, id: anchor.Id))
                .Select(selector: anchor => JsonSerializer.SerializeToElement(value: new
                {
                    anchor.Id,
                    anchor.Contact.X,
                    anchor.Contact.Y,
                    Kind = anchor.Kind.ToString(),
                }))];
    }

    /// <summary>Gets the flying arrows, or the flying spits, that everybody may see.</summary>
    private static ImmutableArray<JsonElement> Shots(RunPublication root, ProjectileType type)
    {
        return [.. root.Combat.Arrows.Where(predicate: shot => shot.Type == type
                && CampaignProjections.Seen(root: root, shot: shot))
                .Select(selector: shot => Arrow(arrow: shot, now: root.ElapsedMilliseconds))];
    }

    /// <summary>Gets one flying arrow or spit at a moment; its velocity tilts the drawn arrow along its path.</summary>
    private static JsonElement Arrow(ProjectileArrow arrow, long now)
    {
        (decimal x, decimal y) = arrow.At(now: now);
        (decimal x, decimal y) velocity = arrow.Path.VelocityAt(now: now);
        return JsonSerializer.SerializeToElement(value: new
        {
            arrow.Id,
            X = Short(value: x),
            Y = Short(value: y),
            VelocityX = Short(value: velocity.x),
            VelocityY = Short(value: velocity.y),
        });
    }

    /// <summary>Gets the end of one arrow or spit: where, how fast, when, and what it met.</summary>
    private static JsonElement Impact(RunPublication root, ProjectileMark mark)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Id = mark.ArrowId,
            X = Short(value: mark.Position.x),
            Y = Short(value: mark.Position.y),
            VelocityX = Short(value: mark.Velocity.x),
            VelocityY = Short(value: mark.Velocity.y),
            Kind = mark.Kind.ToString(),
            TargetId = CampaignProjections.Target(root: root, id: mark.TargetId),
            mark.At,
            Type = mark.Type.ToString(),
        });
    }

    // A picture needs no more than a thousandth of a subunit; the exact flight has up to 28 digits.
    private static decimal Short(decimal value)
    {
        return Math.Round(d: value, decimals: 3);
    }
}
