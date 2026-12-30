using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Snapshot;

/// <summary>
/// Saves, restores and checks the running fight of a survivor or zombie: the stagger, the fall, the wind-up of a
/// zombie and the wait of the shove. Without them a player could save and load to stand up at once or to stop every
/// blow that is in the air.
/// </summary>
internal static class SnapshotFightRecords
{
    /// <summary>Gets the saved row, or null when the body never staggered, fell, wound up or shoved.</summary>
    internal static SnapshotFightData? Capture(RunSurvivor row)
    {
        decimal? lands = row.Hostile ? row.LandsAt : null;
        return (row.StaggerUntil ?? row.DownAt ?? lands ?? row.ShoveAt) is null ? null : new SnapshotFightData
        {
            StaggerUntil = row.StaggerUntil,
            DownAt = row.DownAt,
            DownSide = row.DownSide,
            ActsAt = row.ActsAt,
            LandsAt = lands,
            ShoveAt = row.ShoveAt,
        };
    }

    internal static RunSurvivor Restore(RunSurvivor survivor, SnapshotFightData? row)
    {
        return row is null ? survivor : survivor with
        {
            StaggerUntil = row.StaggerUntil,
            DownAt = row.DownAt,
            DownSide = row.DownSide,
            ActsAt = row.ActsAt,
            LandsAt = row.LandsAt,
            ShoveAt = row.ShoveAt,
        };
    }

    /// <summary>
    /// Checks the restored values against the rules of the run. No stagger and no fall can last longer than the rules
    /// allow, so a changed save cannot hold a body for ever. A time that is over is fine: it holds nobody any more.
    /// </summary>
    internal static bool Valid(RunPublication root, RunSurvivor survivor)
    {
        ImpactDefinition rule = root.Definitions.Combat.Impact;
        long now = root.ElapsedMilliseconds;
        return survivor.StaggerUntil is not (< 0) && !(survivor.StaggerUntil > now + rule.StaggerMaximum)
                && ValidFall(survivor: survivor, rule: rule, now: now)
                && ValidBlow(root: root, survivor: survivor)
                && SnapshotPopulationValidation.ValidPast(time: survivor.ShoveAt, now: now)
                && !(survivor.Hostile && survivor.ShoveAt.HasValue);
    }

    /// <summary>A body that fell once has the time, the side and the end that follows from the time.</summary>
    private static bool ValidFall(RunSurvivor survivor, ImpactDefinition rule, long now)
    {
        return survivor.DownAt is { } fell ? SnapshotPopulationValidation.ValidPast(time: fell, now: now)
                && survivor.DownSide is -1 or 1 && survivor.ActsAt == fell + rule.Down + rule.Rise
                : survivor.ActsAt is null && survivor.DownSide == 0;
    }

    /// <summary>
    /// Only a living zombie that can act has a blow in the air. It belongs to its last strike at a named target and
    /// lands after the wind-up of its kind.
    /// </summary>
    private static bool ValidBlow(RunPublication root, RunSurvivor survivor)
    {
        return survivor.LandsAt is not { } lands || survivor is { Hostile: true, Health: > 0, StruckId: not null }
                && lands == survivor.StrikeAt + ActorProfile.WindUpOf(definitions: root.Definitions,
                        survivor: survivor)
                && RunImpact.Refusal(survivor: survivor, now: root.ElapsedMilliseconds) is null;
    }
}
