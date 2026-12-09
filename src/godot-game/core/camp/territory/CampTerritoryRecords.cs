using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Camp.Territory;

/// <summary>Captures and restores the territory portals and clearings and builds their public rows.</summary>
internal static class CampTerritoryRecords
{
    internal static CampTerritoryData Capture(CampTerritoryState state)
    {
        return new CampTerritoryData
        {
            Portals = [.. state.Portals.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: item => new TerritoryPortalData
                    {
                        Id = item.Id, Side = item.Side, X = item.X, Active = item.Active,
                    })],
            Clearings = [.. state.Clearings.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: item => new TerritoryClearingData
                    {
                        Id = item.Id, Side = item.Side, X = item.X, Cleared = item.Cleared,
                        Order = item.Order is { } order ? CampSiteRecords.CaptureOrder(order: order) : null,
                    })],
        };
    }

    internal static CampTerritoryState Restore(CampTerritoryData data)
    {
        return new CampTerritoryState(
                portals: [.. data.Portals.Select(selector: row => new TerritoryPortal(id: row.Id, side: row.Side,
                        x: row.X, active: row.Active))],
                clearings: [.. data.Clearings.Select(selector: row => new TerritoryClearing(id: row.Id, side: row.Side,
                        x: row.X, cleared: row.Cleared,
                        order: row.Order is { } order ? CampSiteRecords.RestoreOrder(data: order) : null))]);
    }

    internal static ImmutableArray<PortalRow> PortalRows(FoundationSession.RunPublication root)
    {
        return [.. root.Camp.Territory.Portals.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                .Select(selector: item => new PortalRow(id: item.Id, x: item.X, active: item.Active))];
    }

    /// <summary>
    /// Builds the public clearing rows in ordinal ID order: Kind Clearing, State Completed or Unbuilt, the order
    /// fields and counted workers while ordered, and the waiting reason of an ordered clearing nobody works, which
    /// comes from the single site waiting rule <see cref="BuildDuty.Waiting"/> (D-18).
    /// </summary>
    internal static ImmutableArray<CampSiteRow> ClearingRows(FoundationSession.RunPublication root)
    {
        return [.. root.Camp.Territory.Clearings.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                .Select(selector: item => ClearingRow(clearing: item, waiting: BuildDuty.Waiting(root: root,
                        row: ClearingRow(clearing: item, waiting: null))))];
    }

    /// <summary>
    /// Builds one public clearing row with the given waiting reason.
    /// </summary>
    private static CampSiteRow ClearingRow(TerritoryClearing clearing, SiteWaiting? waiting)
    {
        return new CampSiteRow(id: clearing.Id, kind: SiteKind.Clearing, side: clearing.Side,
                x: clearing.X, tier: 0,
                state: clearing.Cleared ? SiteState.Completed : SiteState.Unbuilt,
                health: null, maximum: null, order: clearing.Order?.Kind, orderTier: clearing.Order?.TargetTier,
                workDone: clearing.Order?.WorkDone, workTotal: clearing.Order?.WorkTotal,
                workers: clearing.Order?.Contributors.Length ?? 0, waiting: waiting);
    }
}
