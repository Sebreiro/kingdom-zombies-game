using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.World;

/// <summary>Describes detached ground, camp defenses and interaction geometry in signed world coordinates.</summary>
internal sealed class RunWorld
{
    // One world unit is 1,000 foundation subunits and draws at 16 runtime logical pixels; authored 8 px/u map art
    // (DT-09, world/map.json) draws at integer scale 2. The authored ground is elevation zero.
    internal const long SubunitsPerUnit = 1000;

    // The DT-09 map edges (±320 u) times SubunitsPerUnit. Every actor travel bound reads this one limit; session
    // start checks it against the packaged DT-09 edges, and FoundationSpectator keeps a Godot copy pinned by
    // Phase07WorldTests.
    internal const long TravelLimitSubunits = 320_000;
    internal const string StashId = "foundation.stash";

    internal RunWorld(WorldPoint origin, long groundContactSubunits, WorldPoint mainBuilding, WorldRanges ranges,
            IEnumerable<WorldDefense> defenses, IEnumerable<WorldBlocker> blockers, IEnumerable<WorldHostile> hostiles,
            IEnumerable<WorldAnchor> anchors, IEnumerable<WorldSurvivorBarrier>? survivorBarriers = null)
    {
        Origin = origin;
        GroundContactSubunits = groundContactSubunits;
        MainBuilding = mainBuilding;
        Settings = ranges;
        Defenses = [.. defenses];
        Blockers = [.. blockers];
        Hostiles = [.. hostiles];
        Anchors = [.. anchors];
        SurvivorBarriers = survivorBarriers is null ? [] : [.. survivorBarriers];
    }

    internal WorldPoint Origin { get; }
    internal long GroundContactSubunits { get; }
    internal WorldPoint MainBuilding { get; }
    internal WorldRanges Settings { get; }
    internal ImmutableArray<WorldDefense> Defenses { get; }
    internal ImmutableArray<WorldBlocker> Blockers { get; }
    internal ImmutableArray<WorldHostile> Hostiles { get; }
    internal ImmutableArray<WorldAnchor> Anchors { get; }
    internal ImmutableArray<WorldSurvivorBarrier> SurvivorBarriers { get; }
    internal (long left, long right) CampBorders => Borders();

    internal static WorldRanges DefaultRanges { get; } = new(refugeUnits: 12, dangerUnits: 12, localUnits: 3,
            stashUnits: 4);

    internal static RunWorld Foundation { get; } = new(origin: default, groundContactSubunits: 0,
            mainBuilding: default, ranges: DefaultRanges, defenses: [], blockers: [], hostiles: [],
            anchors: [new WorldAnchor(id: StashId, contact: default, kind: WorldAccess.Stash)]);

#if DEBUG
    internal static RunWorld Observed { get; } = new(origin: default, groundContactSubunits: 0,
            mainBuilding: default, ranges: DefaultRanges,
            defenses: [new WorldDefense(id: "observation.wall", contact: new WorldPoint(x: -6500, y: 0),
                    completed: true, living: true, isWall: true)],
            blockers: [new WorldBlocker(id: "observation.barrier", minimum: new WorldPoint(x: -6750, y: 1),
                    maximum: new WorldPoint(x: -6500, y: 3500))],
            hostiles: [new WorldHostile(id: "observation.hostile", contact: new WorldPoint(x: -18501, y: 0))],
            anchors: [new WorldAnchor(id: StashId, contact: new WorldPoint(x: -6000, y: 3000),
                    kind: WorldAccess.Stash)]);
#endif

    internal void Validate()
    {
        if (!CoordinatesValid() || !RangesValid() || !FixturesValid())
        {
            throw new InvalidDataException(message: "RUN_WORLD_GEOMETRY");
        }

        IEnumerable<string> ids = Defenses.Select(selector: defense => defense.Id)
                .Concat(second: Blockers.Select(selector: blocker => blocker.Id))
                .Concat(second: Hostiles.Select(selector: hostile => hostile.Id))
                .Concat(second: Anchors.Select(selector: anchor => anchor.Id))
                .Concat(second: SurvivorBarriers.Select(selector: barrier => barrier.Id));
        var occupied = new HashSet<string>(comparer: StringComparer.Ordinal);
        if (ids.Any(predicate: id => string.IsNullOrWhiteSpace(value: id) || id.Length > 128
                || !occupied.Add(item: id)))
        {
            throw new InvalidDataException(message: "RUN_WORLD_FIXTURE_ID");
        }
    }

    internal (bool insideCamp, bool safeDistance) Safety(WorldPoint actor)
    {
        (long left, long right) = Borders();
        return (actor.X >= left && actor.X <= right, !Hostiles.Any(predicate: hostile =>
                RunWorldGeometry.Within(first: actor, second: hostile.Contact, rangeUnits: Settings.DangerUnits)));
    }

    internal bool SafeGroundRest(decimal x)
    {
        (long left, long right) = Borders();
        if (x < left || x > right)
        {
            return false;
        }

        long ground = Origin.Y + GroundContactSubunits;
        long range = Settings.DangerUnits * SubunitsPerUnit;
        return !Hostiles.Any(predicate: hostile =>
        {
            decimal dx = x - hostile.Contact.X;
            long dy = ground - hostile.Contact.Y;
            return dx * dx + dy * dy <= range * range;
        });
    }

    internal bool Reachable(WorldPoint actor, WorldAccess kind, string id)
    {
        foreach (WorldAnchor anchor in Anchors)
        {
            if (anchor.Kind == kind && StringComparer.Ordinal.Equals(x: anchor.Id, y: id))
            {
                return Reachable(actor: actor, kind: kind, contact: anchor.Contact);
            }
        }

        return false;
    }

    internal bool Reachable(WorldPoint actor, WorldAccess kind, WorldPoint contact)
    {
        int range = kind == WorldAccess.Stash ? Settings.StashUnits : Settings.LocalUnits;
        return RunWorldGeometry.Within(first: actor, second: contact, rangeUnits: range)
                && !Blockers.Any(predicate: blocker => RunWorldGeometry.Blocks(blocker: blocker,
                        start: actor, end: contact));
    }

    internal WorldPoint ActorContact(FoundationActorState actor)
    {
        return new WorldPoint(x: Origin.X + actor.PositionSubunits,
                y: Origin.Y + GroundContactSubunits + actor.GroundSubunits);
    }

    internal WorldPoint ActorContact(RunSurvivor survivor)
    {
        return new WorldPoint(x: Origin.X + survivor.PositionSubunits,
                y: Origin.Y + GroundContactSubunits + decimal.ToInt64(d: decimal.Round(d: survivor.HeightSubunits)));
    }

    internal RunWorld WithHostiles(ImmutableArray<WorldHostile> hostiles)
    {
        return new RunWorld(origin: Origin, groundContactSubunits: GroundContactSubunits,
                mainBuilding: MainBuilding, ranges: Settings, defenses: Defenses, blockers: Blockers,
                hostiles: hostiles, anchors: Anchors, survivorBarriers: SurvivorBarriers);
    }

    internal RunWorld WithDefenses(ImmutableArray<WorldDefense> defenses)
    {
        return new RunWorld(origin: Origin, groundContactSubunits: GroundContactSubunits,
                mainBuilding: MainBuilding, ranges: Settings, defenses: defenses, blockers: Blockers,
                hostiles: Hostiles, anchors: Anchors, survivorBarriers: SurvivorBarriers);
    }

    internal RunWorld WithAnchors(ImmutableArray<WorldAnchor> anchors)
    {
        return new RunWorld(origin: Origin, groundContactSubunits: GroundContactSubunits,
                mainBuilding: MainBuilding, ranges: Settings, defenses: Defenses, blockers: Blockers,
                hostiles: Hostiles, anchors: anchors, survivorBarriers: SurvivorBarriers);
    }

    internal RunWorld WithSurvivorBarriers(ImmutableArray<WorldSurvivorBarrier> barriers)
    {
        return new RunWorld(origin: Origin, groundContactSubunits: GroundContactSubunits,
                mainBuilding: MainBuilding, ranges: Settings, defenses: Defenses, blockers: Blockers,
                hostiles: Hostiles, anchors: Anchors, survivorBarriers: barriers);
    }

    internal bool OccupiesId(string id)
    {
        return Anchors.Any(predicate: item => StringComparer.Ordinal.Equals(x: item.Id, y: id))
                || Defenses.Any(predicate: item => StringComparer.Ordinal.Equals(x: item.Id, y: id))
                || Blockers.Any(predicate: item => StringComparer.Ordinal.Equals(x: item.Id, y: id))
                || Hostiles.Any(predicate: item => StringComparer.Ordinal.Equals(x: item.Id, y: id))
                || SurvivorBarriers.Any(predicate: item => StringComparer.Ordinal.Equals(x: item.Id, y: id));
    }

    private const long CoordinateLimit = 1_000_000_000;

    private bool CoordinatesValid()
    {
        const long OriginLimit = CoordinateLimit - TravelLimitSubunits;
        return Origin.X is >= -OriginLimit and <= OriginLimit && ValidPoint(point: Origin)
                && GroundContactSubunits is >= -CoordinateLimit and <= CoordinateLimit
                && Origin.Y + GroundContactSubunits is >= -CoordinateLimit and <= CoordinateLimit
                && ValidPoint(point: MainBuilding);
    }

    private bool RangesValid()
    {
        return ValidRange(units: Settings.RefugeUnits) && ValidRange(units: Settings.DangerUnits)
                && ValidRange(units: Settings.LocalUnits) && ValidRange(units: Settings.StashUnits);
    }

    private bool FixturesValid()
    {
        return Defenses.All(predicate: ValidDefense)
                && Hostiles.All(predicate: hostile => ValidPoint(point: hostile.Contact))
                && Anchors.All(predicate: anchor => ValidPoint(point: anchor.Contact)
                        && Enum.IsDefined(value: anchor.Kind))
                && Blockers.All(predicate: blocker => ValidBox(minimum: blocker.Minimum, maximum: blocker.Maximum))
                && SurvivorBarriers.All(predicate: barrier => ValidBox(minimum: barrier.Minimum,
                        maximum: barrier.Maximum));
    }

    private static bool ValidBox(WorldPoint minimum, WorldPoint maximum)
    {
        return ValidPoint(point: minimum) && ValidPoint(point: maximum) && minimum.X <= maximum.X
                && minimum.Y <= maximum.Y;
    }

    private static bool ValidDefense(WorldDefense defense)
    {
        return ValidPoint(point: defense.Contact) && defense.Health >= 0 && (!defense.Living || defense.Health > 0)
                && (defense.Maximum is not { } maximum || maximum > 0 && defense.Health <= maximum);
    }

    private (long left, long right) Borders()
    {
        long? left = null;
        long? right = null;
        foreach (WorldDefense defense in Defenses)
        {
            if (!defense.IsWall || !defense.Completed || !defense.Living)
            {
                continue;
            }

            long x = defense.Contact.X;
            if (x < MainBuilding.X)
            {
                left = Math.Min(val1: left ?? x, val2: x);
            }
            if (x > MainBuilding.X)
            {
                right = Math.Max(val1: right ?? x, val2: x);
            }
        }

        long refuge = Settings.RefugeUnits * SubunitsPerUnit;
        return (left ?? MainBuilding.X - refuge, right ?? MainBuilding.X + refuge);
    }

    private static bool ValidRange(int units)
    {
        return units > 0 && units * SubunitsPerUnit <= CoordinateLimit;
    }

    private static bool ValidPoint(WorldPoint point)
    {
        return point.X is >= -CoordinateLimit and <= CoordinateLimit
                && point.Y is >= -CoordinateLimit and <= CoordinateLimit;
    }
}
