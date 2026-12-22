using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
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
            Actors = root.Population.Survivors.Where(predicate: actor => actor.Health > 0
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
            Loot = world.Anchors.Where(predicate: anchor => anchor.Kind == WorldAccess.Stash
                    || root.Loot.Targets.TryGetValue(key: anchor.Id, value: out LootTarget? target)
                            && target.Anchor == anchor && !bodies.Contains(item: anchor.Id))
                    .Select(selector: anchor => new
                    {
                        anchor.Id,
                        anchor.Contact.X,
                        anchor.Contact.Y,
                        Kind = anchor.Kind.ToString(),
                    }),
            Arrows = root.Combat.Arrows.Select(selector: arrow =>
            {
                (decimal x, decimal y) = arrow.At(now: root.ElapsedMilliseconds);
                return new { arrow.Id, X = x, Y = y, VelocityX = arrow.Velocity.x, VelocityY = arrow.Velocity.y };
            }),
            Sites = CampSites(root: root),
            Portals = CampPortals(root: root),
            Plants = CampPlants(root: root),
            Wildlife = CampWildlife(root: root),
            People = CampPeople(root: root),
            Guards = CampGuards(root: root),
            CampEvents = CampEvents(root: root),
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
}
