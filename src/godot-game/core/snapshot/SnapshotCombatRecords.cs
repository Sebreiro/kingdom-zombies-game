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
    internal static SnapshotLootData Capture(LootState row)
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

    internal static LootState Restore(SnapshotLootData row)
    {
        return new LootState(targets: row.Targets.ToImmutableDictionary(
                keySelector: target => target.Anchor.Id, elementSelector: Restore, keyComparer: StringComparer.Ordinal),
                deaths: row.Deaths.ToImmutableDictionary(keySelector: death => death.SurvivorId,
                        elementSelector: Restore, keyComparer: StringComparer.Ordinal), lastTargetId: row.LastTargetId);
    }

    internal static SnapshotCombatData Capture(CombatState row)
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

    internal static CombatState Restore(SnapshotCombatData row)
    {
        return new CombatState(fatalHits: [.. row.FatalHits.OrderBy(keySelector: hit => hit.At)
                .ThenBy(keySelector: hit => hit.TargetId, comparer: StringComparer.Ordinal)
                .Select(selector: Restore)],
                arrows: [.. row.Arrows.OrderBy(keySelector: arrow => arrow.Id).Select(selector: Restore)],
                impacts: [.. row.Impacts.OrderBy(keySelector: impact => (impact.At, impact.ArrowId))
                        .Select(selector: Restore)], lastArrowId: row.LastArrowId);
    }

    internal static SnapshotAimData Capture(CombatAim row)
    {
        return new SnapshotAimData
        {
            X = row.X,
            Y = row.Y,
        };
    }

    internal static CombatAim Restore(SnapshotAimData row)
    {
        return new CombatAim(x: row.X, y: row.Y);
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

    private static SnapshotHitData Capture(DamageHit row)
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

    private static DamageHit Restore(SnapshotHitData row)
    {
        return new DamageHit(sourceId: row.SourceId, targetId: row.TargetId, raw: row.Raw,
                damage: row.Damage, healthBefore: row.HealthBefore, healthAfter: row.HealthAfter, at: row.At,
                sourceKind: row.SourceKind);
    }

    private static SnapshotArrowData Capture(ProjectileArrow row)
    {
        return new SnapshotArrowData
        {
            Id = row.Id,
            SourceId = row.SourceId,
            SourceKind = row.SourceKind,
            Type = row.Type,
            Hostile = row.Hostile,
            Damage = row.Damage,
            LaunchedAt = row.LaunchedAt,
            ExpiresAt = row.ExpiresAt,
            Position = Capture(row: row.Position),
            Velocity = Capture(row: row.Velocity),
            Gravity = -row.Path.Acceleration,
            Aim = Capture(row: row.Aim),
        };
    }

    private static ProjectileArrow Restore(SnapshotArrowData row)
    {
        return new ProjectileArrow(id: row.Id, sourceId: row.SourceId, hostile: row.Hostile,
                damage: row.Damage, launchedAt: row.LaunchedAt, expiresAt: row.ExpiresAt,
                position: Restore(row: row.Position), velocity: Restore(row: row.Velocity),
                aim: Restore(row: row.Aim), sourceKind: row.SourceKind, gravity: row.Gravity,
                type: row.Type);
    }

    private static SnapshotImpactData Capture(ProjectileImpact row)
    {
        return new SnapshotImpactData
        {
            ArrowId = row.ArrowId,
            SourceId = row.SourceId,
            SourceKind = row.SourceKind,
            Type = row.Type,
            TargetId = row.TargetId,
            Kind = row.Kind,
            At = row.At,
            Damage = row.Damage,
            Hit = row.Hit is { } valueHit ? Capture(row: valueHit) : null,
        };
    }

    private static ProjectileImpact Restore(SnapshotImpactData row)
    {
        return new ProjectileImpact(arrowId: row.ArrowId, targetId: row.TargetId, kind: row.Kind,
                at: row.At, damage: row.Damage, hit: row.Hit is { } valueHit ? Restore(row: valueHit) : null,
                sourceId: row.SourceId, sourceKind: row.SourceKind, type: row.Type);
    }

    private static SnapshotLootTargetData Capture(LootTarget row)
    {
        return new SnapshotLootTargetData
        {
            Anchor = SnapshotWorldRecords.Capture(row: row.Anchor),
            Generated = row.Generated,
            EmptySince = row.EmptySince,
        };
    }

    private static LootTarget Restore(SnapshotLootTargetData row)
    {
        return new LootTarget(anchor: SnapshotWorldRecords.Restore(row: row.Anchor),
                generated: row.Generated)
        {
            EmptySince = row.EmptySince,
        };
    }

    private static SnapshotDeathData Capture(LootDeath row)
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

    private static LootDeath Restore(SnapshotDeathData row)
    {
        return new LootDeath(survivorId: row.SurvivorId, corpseId: row.CorpseId,
                contact: SnapshotWorldRecords.Restore(row: row.Contact), at: row.At,
                lease: row.Lease is { } valueLease ? SnapshotPopulationRecords.Restore(row: valueLease) : null);
    }
}
