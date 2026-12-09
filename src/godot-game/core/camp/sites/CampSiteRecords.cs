using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Sites;

/// <summary>Captures and restores the structure records and builds the public site rows.</summary>
internal static class CampSiteRecords
{
    internal static CampSitesData Capture(CampSitesState state)
    {
        return new CampSitesData
        {
            Structures = [.. state.Structures.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: item => new CampStructureData
                    {
                        Id = item.Id, Kind = item.Kind, Side = item.Side, X = item.X,
                        CompletedTier = item.CompletedTier, LastCompletedTier = item.LastCompletedTier,
                        Order = item.Order is { } order ? CaptureOrder(order: order) : null,
                    })],
        };
    }

    internal static CampSitesState Restore(CampSitesData data)
    {
        return new CampSitesState(structures: [.. data.Structures.Select(selector: row => new CampStructure(id: row.Id,
                kind: row.Kind, side: row.Side, x: row.X, completedTier: row.CompletedTier,
                lastCompletedTier: row.LastCompletedTier,
                order: row.Order is { } order ? RestoreOrder(data: order) : null))]);
    }

    internal static SiteOrderData CaptureOrder(SiteOrder order)
    {
        return new SiteOrderData
        {
            Kind = order.Kind,
            TargetTier = order.TargetTier,
            Paid = order.Paid,
            WorkTotal = order.WorkTotal,
            WorkDone = order.WorkDone,
            Contributors = [.. order.Contributors],
            AcceptedAt = order.AcceptedAt,
        };
    }

    internal static SiteOrder RestoreOrder(SiteOrderData data)
    {
        return new SiteOrder(kind: data.Kind, targetTier: data.TargetTier, paid: data.Paid, workTotal: data.WorkTotal,
                workDone: data.WorkDone, contributors: [.. data.Contributors], acceptedAt: data.AcceptedAt);
    }

    /// <summary>
    /// Builds the public structure rows in ordinal ID order; a destroyed row reports its last completed tier (the tier
    /// a rebuild restores and the tier of the ruin art) and every other row its completed tier.
    /// </summary>
    internal static ImmutableArray<CampSiteRow> Rows(FoundationSession.RunPublication root)
    {
        return [.. root.Camp.Sites.Structures.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                .Select(selector: structure =>
                {
                    RunWorld.Defense? defense = root.World.Defenses.Cast<RunWorld.Defense?>().FirstOrDefault(
                            predicate: item => StringComparer.Ordinal.Equals(x: item?.Id, y: structure.Id));
                    SiteState state = defense switch
                    {
                        null => SiteState.Unbuilt,
                        { Living: false } => SiteState.Destroyed,
                        { Completed: true } => SiteState.Completed,
                        _ => SiteState.Frame,
                    };
                    int tier = state == SiteState.Destroyed ? structure.LastCompletedTier : structure.CompletedTier;
                    return OrderRow(id: structure.Id, kind: structure.Kind, side: structure.Side, x: structure.X,
                            tier: tier, state: state, health: defense?.Health,
                            order: structure.Order, maximum: defense?.Maximum);
                })];
    }

    /// <summary>Builds one public site row; Workers counts the order's latest contributors.</summary>
    internal static CampSiteRow OrderRow(string id, SiteKind kind, SiteSide side, long x, int tier, SiteState state,
            decimal? health, SiteOrder? order, decimal? maximum = null)
    {
        return new CampSiteRow(id: id, kind: kind, side: side, x: x, tier: tier, state: state, health: health,
                maximum: maximum, order: order?.Kind, orderTier: order?.TargetTier, workDone: order?.WorkDone,
                workTotal: order?.WorkTotal, workers: order?.Contributors.Length ?? 0, waiting: null);
    }
}
