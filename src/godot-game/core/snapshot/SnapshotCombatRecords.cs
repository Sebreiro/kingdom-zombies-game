using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Combat;

namespace KingdomZombies.Core.Snapshot;

/// <summary>
/// Captures and restores the loot and combat rows of a run snapshot: the loot state with its targets and deaths,
/// the combat state with its fatal hits, arrows, aims, vectors and impacts.
/// </summary>
internal static class SnapshotCombatRecords
{
    internal static SnapshotLootData Capture(RunDeathAndLoot.State row)
    {
        return new SnapshotLootData
        {
            Targets = [.. row.Targets.Values.OrderBy(keySelector: target => target.Anchor.Id,
                    comparer: StringComparer.Ordinal).Select(selector: Capture)],
            Deaths = [.. row.Deaths.Values.OrderBy(keySelector: death => death.SurvivorId,
                    comparer: StringComparer.Ordinal).Select(selector: Capture)],
            LastTargetId = row.LastTargetId,
        };
    }

    internal static RunDeathAndLoot.State Restore(SnapshotLootData row)
    {
        return new RunDeathAndLoot.State(targets: row.Targets.ToImmutableDictionary(
                keySelector: target => target.Anchor.Id, elementSelector: Restore, keyComparer: StringComparer.Ordinal),
                deaths: row.Deaths.ToImmutableDictionary(keySelector: death => death.SurvivorId,
                        elementSelector: Restore, keyComparer: StringComparer.Ordinal), lastTargetId: row.LastTargetId);
    }

    internal static SnapshotCombatData Capture(RunCombat.State row)
    {
        return new SnapshotCombatData
        {
            FatalHits = [.. row.FatalHits.OrderBy(keySelector: hit => hit.At).ThenBy(
                    keySelector: hit => hit.TargetId, comparer: StringComparer.Ordinal).Select(selector: Capture)],
            Arrows = [.. row.Arrows.OrderBy(keySelector: item => item.Id)
                    .Select(selector: Capture)],
            Impacts = [.. row.Impacts.OrderBy(keySelector: impact => (impact.At, impact.ArrowId))
                    .Select(selector: Capture)],
            LastArrowId = row.LastArrowId,
        };
    }

    internal static RunCombat.State Restore(SnapshotCombatData row)
    {
        return new RunCombat.State(fatalHits: [.. row.FatalHits.OrderBy(keySelector: hit => hit.At)
                .ThenBy(keySelector: hit => hit.TargetId, comparer: StringComparer.Ordinal)
                .Select(selector: Restore)],
                arrows: [.. row.Arrows.OrderBy(keySelector: arrow => arrow.Id).Select(selector: Restore)],
                impacts: [.. row.Impacts.OrderBy(keySelector: impact => (impact.At, impact.ArrowId))
                        .Select(selector: Restore)], lastArrowId: row.LastArrowId);
    }

    internal static SnapshotAimData Capture(RunCombat.Aim row)
    {
        return new SnapshotAimData
        {
            X = row.X,
            Y = row.Y,
        };
    }

    internal static RunCombat.Aim Restore(SnapshotAimData row)
    {
        return new RunCombat.Aim(x: row.X, y: row.Y);
    }

    private static SnapshotVectorData Capture((decimal x, decimal y) row)
    {
        return new SnapshotVectorData
        {
            X = row.x,
            Y = row.y,
        };
    }

    private static (decimal x, decimal y) Restore(SnapshotVectorData row)
    {
        return (row.X, row.Y);
    }

    private static SnapshotHitData Capture(RunDamage.Hit row)
    {
        return new SnapshotHitData
        {
            SourceId = row.SourceId,
            SourceKind = row.SourceKind,
            TargetId = row.TargetId,
            Raw = row.Raw,
            Damage = row.Damage,
            HealthBefore = row.HealthBefore,
            HealthAfter = row.HealthAfter,
            At = row.At,
        };
    }

    private static RunDamage.Hit Restore(SnapshotHitData row)
    {
        return new RunDamage.Hit(sourceId: row.SourceId, targetId: row.TargetId, raw: row.Raw,
                damage: row.Damage, healthBefore: row.HealthBefore, healthAfter: row.HealthAfter, at: row.At,
                sourceKind: row.SourceKind);
    }

    private static SnapshotArrowData Capture(RunProjectiles.Arrow row)
    {
        return new SnapshotArrowData
        {
            Id = row.Id,
            SourceId = row.SourceId,
            SourceKind = row.SourceKind,
            Hostile = row.Hostile,
            Damage = row.Damage,
            LaunchedAt = row.LaunchedAt,
            ExpiresAt = row.ExpiresAt,
            Position = Capture(row: row.Position),
            Velocity = Capture(row: row.Velocity),
            Aim = Capture(row: row.Aim),
        };
    }

    private static RunProjectiles.Arrow Restore(SnapshotArrowData row)
    {
        return new RunProjectiles.Arrow(id: row.Id, sourceId: row.SourceId, hostile: row.Hostile,
                damage: row.Damage, launchedAt: row.LaunchedAt, expiresAt: row.ExpiresAt,
                position: Restore(row: row.Position), velocity: Restore(row: row.Velocity),
                aim: Restore(row: row.Aim), sourceKind: row.SourceKind);
    }

    private static SnapshotImpactData Capture(RunProjectiles.Impact row)
    {
        return new SnapshotImpactData
        {
            ArrowId = row.ArrowId,
            SourceId = row.SourceId,
            SourceKind = row.SourceKind,
            TargetId = row.TargetId,
            Kind = row.Kind,
            At = row.At,
            Damage = row.Damage,
            Hit = row.Hit is { } valueHit ? Capture(row: valueHit) : null,
        };
    }

    private static RunProjectiles.Impact Restore(SnapshotImpactData row)
    {
        return new RunProjectiles.Impact(arrowId: row.ArrowId, targetId: row.TargetId, kind: row.Kind,
                at: row.At, damage: row.Damage, hit: row.Hit is { } valueHit ? Restore(row: valueHit) : null,
                sourceId: row.SourceId, sourceKind: row.SourceKind);
    }

    private static SnapshotLootTargetData Capture(RunDeathAndLoot.Target row)
    {
        return new SnapshotLootTargetData
        {
            Anchor = SnapshotWorldRecords.Capture(row: row.Anchor),
            Generated = row.Generated,
            EmptySince = row.EmptySince,
        };
    }

    private static RunDeathAndLoot.Target Restore(SnapshotLootTargetData row)
    {
        return new RunDeathAndLoot.Target(anchor: SnapshotWorldRecords.Restore(row: row.Anchor),
                generated: row.Generated)
        {
            EmptySince = row.EmptySince,
        };
    }

    private static SnapshotDeathData Capture(RunDeathAndLoot.Death row)
    {
        return new SnapshotDeathData
        {
            SurvivorId = row.SurvivorId,
            CorpseId = row.CorpseId,
            Contact = SnapshotWorldRecords.Capture(row: row.Contact),
            At = row.At,
            Lease = row.Lease is { } valueLease ? SnapshotPopulationRecords.Capture(row: valueLease) : null,
        };
    }

    private static RunDeathAndLoot.Death Restore(SnapshotDeathData row)
    {
        return new RunDeathAndLoot.Death(survivorId: row.SurvivorId, corpseId: row.CorpseId,
                contact: SnapshotWorldRecords.Restore(row: row.Contact), at: row.At,
                lease: row.Lease is { } valueLease ? SnapshotPopulationRecords.Restore(row: valueLease) : null);
    }
}
