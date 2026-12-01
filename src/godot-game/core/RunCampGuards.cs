using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;

namespace KingdomZombies.Core;

/// <summary>
/// Holds the structural archer slots that defend camp structures. Each completed, living tower fields the DT-11
/// archers of its completed tier at its authored sockets, and the guards slot of the camp tick fires their intrinsic
/// friendly arrows at the nearest hostile in range; guards are never survivors and spend or create no item.
/// </summary>
internal static class RunCampGuards
{
    /// <summary>
    /// Authored art pixels per world unit: the DT-09 <c>pixelsPerUnit</c>, equal to 07-08's
    /// FoundationSpectator.PixelsPerUnit divided by its AuthoredArtScale; the Tier-1 pin keeps them equal (C-07).
    /// </summary>
    internal const long AuthoredPixelsPerUnit = 8;

    /// <summary>World subunits per authored art pixel (125), used to convert DT-10 frames and DT-11 sockets.</summary>
    internal const long SubunitsPerAuthoredPixel = RunWorld.SubunitsPerUnit / AuthoredPixelsPerUnit;

    internal static State Initial()
    {
        return new State(slots: []);
    }

    /// <summary>Names the slot of one socket or attachment: the structure ID, a dot and the socket ID.</summary>
    internal static string SlotId(string structureId, string socketId)
    {
        return structureId + "." + socketId;
    }

    /// <summary>
    /// Lists the guard mounts of every structure that fields archers, in ordinal slot ID order: each socket of a
    /// tower whose same-ID Defense row is Completed and Living and whose completed tier is 1 to 3.
    /// </summary>
    internal static ImmutableArray<Mount> Mounts(RunCampSites.State sites, RunWorld world, RunDefinitions definitions)
    {
        ArgumentNullException.ThrowIfNull(argument: sites);
        ArgumentNullException.ThrowIfNull(argument: world);
        ArgumentNullException.ThrowIfNull(argument: definitions);
        var mounts = new List<Mount>();
        foreach (RunCampSites.Structure structure in sites.Structures)
        {
            if (!Standing(world: world, id: structure.Id))
            {
                continue;
            }

            if (structure.Kind == RunCampSites.SiteKind.Tower
                    && structure.CompletedTier is >= 1 and <= RunCampSites.HighestTier)
            {
                mounts.AddRange(collection: TowerMounts(structure: structure, definitions: definitions));
            }
        }

        return [.. mounts.OrderBy(keySelector: mount => mount.SlotId, comparer: StringComparer.Ordinal)];
    }

    /// <summary>
    /// Gets the release point of a mount's arrow toward a target x: the post plus the body offset, moved by the
    /// release reach toward the target (or along the socket facing when the target is level with the post), at the
    /// release height above the ground.
    /// </summary>
    internal static (decimal x, decimal y) Release(Mount mount, RunWorld world, decimal targetX)
    {
        ArgumentNullException.ThrowIfNull(argument: mount);
        ArgumentNullException.ThrowIfNull(argument: world);
        int direction = targetX == mount.PostX ? mount.Facing : Math.Sign(value: targetX - mount.PostX);
        return (mount.PostX + mount.BodyX + direction * mount.ReleaseReach,
                world.Origin.Y + world.GroundContactSubunits + mount.ReleaseY);
    }

    /// <summary>
    /// Chooses a mount's target among living hostile population survivors whose contact x lies within the profile
    /// range of the post (inclusive, exact decimal): the smallest distance, then the ordinal survivor ID. It reads
    /// only the population.
    /// </summary>
    internal static RunPopulation.Survivor? Target(Mount mount, RunPopulation population, RunWorld world)
    {
        ArgumentNullException.ThrowIfNull(argument: mount);
        ArgumentNullException.ThrowIfNull(argument: population);
        RunPopulation.Survivor? best = null;
        decimal nearest = 0;
        foreach (RunPopulation.Survivor survivor in population.Survivors)
        {
            if (!survivor.Hostile || survivor.Health <= 0)
            {
                continue;
            }

            decimal distance = Math.Abs(value: RunCombat.Contact(world: world, survivor: survivor).x - mount.PostX);
            if (distance > mount.Profile.RangeSubunits)
            {
                continue;
            }

            if (best is null || distance < nearest
                    || (distance == nearest && string.CompareOrdinal(strA: survivor.Id, strB: best.Id) < 0))
            {
                best = survivor;
                nearest = distance;
            }
        }

        return best;
    }

    /// <summary>
    /// Runs the guards slot of the camp tick: re-derives the slot set from the mounts (kept slots keep their ReadyAt
    /// and target, new slots are ready at once), then visits the slots in ordinal ID order and fires each ready slot
    /// that has a target once. An empty interval changes nothing; the population and inventory never change.
    /// </summary>
    internal static RunCamp.Bundle Advance(RunCamp.Bundle candidate, RunCamp.Interval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: candidate);
        ArgumentNullException.ThrowIfNull(argument: interval);
        State state = candidate.Camp.Guards;
        if (interval.Now <= interval.Previous)
        {
            return candidate;
        }

        ImmutableArray<Mount> mounts = Mounts(sites: candidate.Camp.Sites, world: candidate.World,
                definitions: interval.Definitions);
        if (mounts.IsEmpty && state.Slots.IsEmpty)
        {
            return candidate;
        }

        RunCombat.State combat = candidate.Combat;
        ImmutableArray<Slot>.Builder slots = ImmutableArray.CreateBuilder<Slot>(initialCapacity: mounts.Length);
        foreach (Mount mount in mounts)
        {
            Slot kept = state.Slots.FirstOrDefault(predicate: slot =>
                    StringComparer.Ordinal.Equals(x: slot.Id, y: mount.SlotId))
                    ?? new Slot(id: mount.SlotId, structureId: mount.StructureId, readyAt: interval.Now,
                            targetId: null);
            (Slot slot, combat) = Fire(slot: kept, mount: mount, candidate: candidate, combat: combat,
                    interval: interval);
            slots.Add(item: slot);
        }

        ImmutableArray<Slot> derived = slots.MoveToImmutable();
        State next = derived.SequenceEqual(second: state.Slots) ? state : new State(slots: derived);
        if (ReferenceEquals(objA: next, objB: state) && ReferenceEquals(objA: combat, objB: candidate.Combat))
        {
            return candidate;
        }

        return new RunCamp.Bundle(camp: candidate.Camp.WithGuards(guards: next), population: candidate.Population,
                inventory: candidate.Inventory, world: candidate.World, combat: combat);
    }

    internal static State Reconcile(State state, RunPopulation population, RunInventory inventory, RunWorld world)
    {
        ArgumentNullException.ThrowIfNull(argument: population);
        ArgumentNullException.ThrowIfNull(argument: inventory);
        ArgumentNullException.ThrowIfNull(argument: world);
        return state;
    }

    internal static Data Capture(State state)
    {
        return new Data
        {
            Slots = [.. state.Slots.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: row => new SlotData
                    {
                        Id = row.Id, StructureId = row.StructureId, ReadyAt = row.ReadyAt, TargetId = row.TargetId,
                    })],
        };
    }

    internal static State Restore(Data data)
    {
        return new State(slots: [.. data.Slots.Select(selector: row => new Slot(id: row.Id,
                structureId: row.StructureId, readyAt: row.ReadyAt, targetId: row.TargetId))]);
    }

    /// <summary>
    /// Validates the restored guard slots: unique valid IDs on camp structures with a non-negative ReadyAt, and
    /// (problem GUARD_SLOT_SOURCE) a target that names a hostile population survivor, alive or dead, and a ReadyAt no
    /// later than one longest DT-11 interval after the root's elapsed time.
    /// </summary>
    internal static void Validate(FoundationSession.RunPublication root, State state)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        ArgumentNullException.ThrowIfNull(argument: state);
        var ids = new HashSet<string>(comparer: StringComparer.Ordinal);
        RunCamp.Require(valid: state.Slots.All(predicate: slot => RunCamp.ValidId(id: slot.Id) && ids.Add(item: slot.Id)
                && root.Camp.Sites.Structures.Any(predicate: structure =>
                        StringComparer.Ordinal.Equals(x: structure.Id, y: slot.StructureId))
                && slot.ReadyAt >= 0 && (slot.TargetId is null || RunCamp.ValidId(id: slot.TargetId))),
                problem: "GUARD");
        decimal latest = root.ElapsedMilliseconds + root.Definitions.Camp.Guards.Profiles.Max(selector: profile =>
                profile.IntervalMilliseconds);
        RunCamp.Require(valid: state.Slots.All(predicate: slot => slot.ReadyAt <= latest
                && (slot.TargetId is null || root.Population.Survivors.Any(predicate: survivor => survivor.Hostile
                        && StringComparer.Ordinal.Equals(x: survivor.Id, y: slot.TargetId)))),
                problem: "GUARD_SLOT_SOURCE");
    }

    /// <summary>
    /// Is true when a structure source ID names a guard slot that the camp structure can host: a valid ID that splits
    /// at its last dot into a structure ID and a socket ID, where the structure is a Tower and the socket a DT-11
    /// tower socket of any tier, or the structure is Main and the socket a DT-11 main attachment. Validity depends on
    /// the structure record, which persists through destruction, so in-flight arrows and old kills stay valid after
    /// the tower falls. It never throws.
    /// </summary>
    internal static bool ValidSource(FoundationSession.RunPublication root, string sourceId)
    {
        if (root is null || sourceId is null || !RunCamp.ValidId(id: sourceId))
        {
            return false;
        }

        int dot = sourceId.LastIndexOf(value: '.');
        if (dot <= 0 || dot == sourceId.Length - 1)
        {
            return false;
        }

        string socket = sourceId[(dot + 1)..];
        RunCampDefinitions.GuardSettings guards = root.Definitions.Camp.Guards;
        return RunCampSites.Find(state: root.Camp.Sites, id: sourceId[..dot])?.Kind switch
        {
            RunCampSites.SiteKind.Tower => guards.Sockets.Values.Any(predicate: row => row.Any(predicate: item =>
                    StringComparer.Ordinal.Equals(x: item.Id, y: socket))),
            RunCampSites.SiteKind.Main => guards.MainAttachments.Attachments.Any(predicate: item =>
                    StringComparer.Ordinal.Equals(x: item.Id, y: socket)),
            _ => false,
        };
    }

    internal static ImmutableArray<GuardRow> Rows(FoundationSession.RunPublication root)
    {
        return [.. root.Camp.Guards.Slots.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                .Select(selector: row => new GuardRow(id: row.Id, structureId: row.StructureId,
                        targetId: row.TargetId))];
    }

    private static bool Standing(RunWorld world, string id)
    {
        return RunCampSites.DefenseOf(world: world, id: id) is { Completed: true, Living: true };
    }

    private static IEnumerable<Mount> TowerMounts(RunCampSites.Structure structure, RunDefinitions definitions)
    {
        RunCampDefinitions.StructureTier tier = RunCampSites.TierOf(definitions: definitions,
                kind: RunCampSites.SiteKind.Tower, tier: structure.CompletedTier);
        RunCampDefinitions.GuardSettings guards = definitions.Camp.Guards;
        (decimal x, decimal y) anchor = Anchor(tier: tier);
        RunCampDefinitions.GuardProfile profile = guards.Profile(tier: structure.CompletedTier);
        return guards.Sockets[tier.Id].Select(selector: socket => Place(
                slotId: SlotId(structureId: structure.Id, socketId: socket.Id), structureId: structure.Id,
                postX: structure.X, anchor: anchor, socket: socket, profile: profile));
    }

    /// <summary>
    /// Gets the frame anchor of a tower tier in authored pixels: the bottom-centre of its DT-10 collision rect,
    /// which stands on the structure's ground point.
    /// </summary>
    private static (decimal x, decimal y) Anchor(RunCampDefinitions.StructureTier tier)
    {
        RunCampDefinitions.PixelRect body = tier.CollisionPixels
                ?? throw new InvalidDataException(message: "RUN_CAMP_GUARD_FRAME");
        return (body.X + (decimal)body.Width / 2, body.Y + body.Height);
    }

    /// <summary>
    /// Converts one DT-11 socket measured from the frame anchor into world subunits; authored y grows downward and
    /// Core y upward, so the release height is the anchor y minus the socket y and the projectile-origin y.
    /// </summary>
    private static Mount Place(string slotId, string structureId, decimal postX, (decimal x, decimal y) anchor,
            RunCampDefinitions.Socket socket, RunCampDefinitions.GuardProfile profile)
    {
        return new Mount(slotId: slotId, structureId: structureId, postX: postX,
                bodyX: (socket.PositionPixels.X - anchor.x) * SubunitsPerAuthoredPixel,
                releaseY: (anchor.y - socket.PositionPixels.Y - socket.ProjectileOriginPixels.Y)
                        * SubunitsPerAuthoredPixel,
                releaseReach: (decimal)socket.ProjectileOriginPixels.X * SubunitsPerAuthoredPixel,
                facing: socket.Facing, profile: profile);
    }

    private static (Slot slot, RunCombat.State combat) Fire(Slot slot, Mount mount, RunCamp.Bundle candidate,
            RunCombat.State combat, RunCamp.Interval interval)
    {
        RunPopulation.Survivor? target = Target(mount: mount, population: candidate.Population,
                world: candidate.World);
        if (target is null || slot.ReadyAt > interval.Now || combat.LastArrowId == long.MaxValue)
        {
            return (Aimed(slot: slot, targetId: target?.Id), combat);
        }

        (decimal x, decimal y) contact = RunCombat.Contact(world: candidate.World, survivor: target);
        RunProjectiles.Arrow? arrow = RunProjectiles.LaunchFrom(combat: combat, definitions: interval.Definitions,
                now: interval.Now, sourceId: mount.SlotId,
                origin: Release(mount: mount, world: candidate.World, targetX: contact.x),
                aim: new RunCombat.Aim(x: (double)contact.x, y: (double)contact.y), damage: mount.Profile.Damage);
        if (arrow is null)
        {
            return (Aimed(slot: slot, targetId: target.Id), combat);
        }

        return (new Slot(id: slot.Id, structureId: slot.StructureId,
                readyAt: interval.Now + mount.Profile.IntervalMilliseconds, targetId: target.Id),
                combat.WithArrow(arrow: arrow));
    }

    private static Slot Aimed(Slot slot, string? targetId)
    {
        return StringComparer.Ordinal.Equals(x: slot.TargetId, y: targetId) ? slot
                : new Slot(id: slot.Id, structureId: slot.StructureId, readyAt: slot.ReadyAt, targetId: targetId);
    }

    internal sealed record Slot
    {
        internal Slot(string id, string structureId, decimal readyAt, string? targetId)
        {
            Id = id;
            StructureId = structureId;
            ReadyAt = readyAt;
            TargetId = targetId;
        }

        internal string Id { get; }
        internal string StructureId { get; }
        internal decimal ReadyAt { get; }
        internal string? TargetId { get; }
    }

    /// <summary>
    /// One guard post in world subunits: the post x on the ground, the body offset of the archer from the post, the
    /// release height above the ground, the release reach toward the target, the socket facing and the profile.
    /// </summary>
    internal sealed record Mount
    {
        internal Mount(string slotId, string structureId, decimal postX, decimal bodyX, decimal releaseY,
                decimal releaseReach, int facing, RunCampDefinitions.GuardProfile profile)
        {
            SlotId = slotId;
            StructureId = structureId;
            PostX = postX;
            BodyX = bodyX;
            ReleaseY = releaseY;
            ReleaseReach = releaseReach;
            Facing = facing;
            Profile = profile;
        }

        /// <summary>Gets the slot ID, the structure ID and the socket ID joined by a dot.</summary>
        internal string SlotId { get; }

        /// <summary>Gets the defended structure that hosts the slot.</summary>
        internal string StructureId { get; }

        /// <summary>Gets the world x from which range and target side are measured.</summary>
        internal decimal PostX { get; }

        /// <summary>Gets the archer's horizontal offset from the post in subunits.</summary>
        internal decimal BodyX { get; }

        /// <summary>Gets the release height above the ground in subunits.</summary>
        internal decimal ReleaseY { get; }

        /// <summary>Gets how far toward the target the arrow leaves the archer, in subunits.</summary>
        internal decimal ReleaseReach { get; }

        /// <summary>Gets the socket facing used when a target is level with the post.</summary>
        internal int Facing { get; }

        /// <summary>Gets the DT-11 range, damage and interval of the slot.</summary>
        internal RunCampDefinitions.GuardProfile Profile { get; }
    }

    internal sealed record State
    {
        internal State(ImmutableArray<Slot> slots)
        {
            Slots = slots;
        }

        internal ImmutableArray<Slot> Slots { get; }
    }

    internal sealed record GuardRow
    {
        internal GuardRow(string id, string structureId, string? targetId)
        {
            Id = id;
            StructureId = structureId;
            TargetId = targetId;
        }

        internal string Id { get; }
        internal string StructureId { get; }
        internal string? TargetId { get; }
    }

    internal sealed class Data
    {
        public required SlotData[] Slots { get; init; }
    }

    internal sealed class SlotData
    {
        public required string Id { get; init; }
        public required string StructureId { get; init; }
        public required decimal ReadyAt { get; init; }
        public required string? TargetId { get; init; }
    }
}
