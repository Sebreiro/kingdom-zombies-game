using System;
using System.Linq;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Snapshot;

/// <summary>
/// Captures and restores the world rows of a run snapshot: points, ranges, the world with its defenses, blockers
/// and hostiles, and anchors.
/// </summary>
internal static class SnapshotWorldRecords
{
    internal static SnapshotPointData Capture(WorldPoint row)
    {
        return new SnapshotPointData
        {
            X = row.X,
            Y = row.Y,
        };
    }

    internal static WorldPoint Restore(SnapshotPointData row)
    {
        return new WorldPoint(x: row.X, y: row.Y);
    }

    internal static SnapshotWorldData Capture(RunWorld row)
    {
        return new SnapshotWorldData
        {
            Origin = Capture(row: row.Origin),
            Ground = row.GroundContactSubunits,
            MainBuilding = Capture(row: row.MainBuilding),
            Ranges = Capture(row: row.Settings),
            Defenses = [.. row.Defenses.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: Capture)],
            Blockers = [.. row.Blockers.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: Capture)],
            Hostiles = [.. row.Hostiles.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: Capture)],
            Anchors = [.. row.Anchors.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: Capture)],
        };
    }

    internal static RunWorld Restore(SnapshotWorldData row)
    {
        return new RunWorld(origin: Restore(row: row.Origin), groundContactSubunits: row.Ground,
                mainBuilding: Restore(row: row.MainBuilding), ranges: Restore(row: row.Ranges),
                defenses: [.. row.Defenses.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                        .Select(selector: Restore)],
                blockers: [.. row.Blockers.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                        .Select(selector: Restore)],
                hostiles: [.. row.Hostiles.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                        .Select(selector: Restore)],
                anchors: [.. row.Anchors.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                        .Select(selector: Restore)]);
    }

    internal static SnapshotAnchorData Capture(WorldAnchor row)
    {
        return new SnapshotAnchorData
        {
            Id = row.Id,
            Contact = Capture(row: row.Contact),
            Kind = row.Kind,
        };
    }

    internal static WorldAnchor Restore(SnapshotAnchorData row)
    {
        return new WorldAnchor(id: row.Id, contact: Restore(row: row.Contact), kind: row.Kind);
    }

    private static SnapshotRangesData Capture(WorldRanges row)
    {
        return new SnapshotRangesData
        {
            RefugeUnits = row.RefugeUnits,
            DangerUnits = row.DangerUnits,
            LocalUnits = row.LocalUnits,
            StashUnits = row.StashUnits,
        };
    }

    private static WorldRanges Restore(SnapshotRangesData row)
    {
        return new WorldRanges(refugeUnits: row.RefugeUnits, dangerUnits: row.DangerUnits,
                localUnits: row.LocalUnits, stashUnits: row.StashUnits);
    }

    private static SnapshotDefenseData Capture(WorldDefense row)
    {
        return new SnapshotDefenseData
        {
            Id = row.Id,
            Contact = Capture(row: row.Contact),
            Completed = row.Completed,
            Living = row.Living,
            IsWall = row.IsWall,
            Health = row.Health,
            Maximum = row.Maximum,
        };
    }

    private static WorldDefense Restore(SnapshotDefenseData row)
    {
        return new WorldDefense(id: row.Id, contact: Restore(row: row.Contact), completed: row.Completed,
                living: row.Living, isWall: row.IsWall, health: row.Health, maximum: row.Maximum);
    }

    private static SnapshotBlockerData Capture(WorldBlocker row)
    {
        return new SnapshotBlockerData
        {
            Id = row.Id,
            Minimum = Capture(row: row.Minimum),
            Maximum = Capture(row: row.Maximum),
        };
    }

    private static WorldBlocker Restore(SnapshotBlockerData row)
    {
        return new WorldBlocker(id: row.Id, minimum: Restore(row: row.Minimum),
                maximum: Restore(row: row.Maximum));
    }

    private static SnapshotHostileData Capture(WorldHostile row)
    {
        return new SnapshotHostileData
        {
            Id = row.Id,
            Contact = Capture(row: row.Contact),
        };
    }

    private static WorldHostile Restore(SnapshotHostileData row)
    {
        return new WorldHostile(id: row.Id, contact: Restore(row: row.Contact));
    }
}
