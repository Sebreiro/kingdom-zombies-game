using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.Json;
using KingdomZombies.Foundation.Session;
using Reader = KingdomZombies.Foundation.Camp.CampOrderReader;
using Sites = KingdomZombies.Foundation.Camp.FoundationCampSites;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Reads the rows of the private camp scope that say what the bell and the bench of the workshop would answer now. The
/// host sends the row of the bell only at the main building and the rows of the bench only at a standing workshop.
/// </summary>
internal static class CampActionRows
{
    /// <summary>The ring of the bell; its row names the main building.</summary>
    internal const string BellKind = "camp-bell";

    /// <summary>A product for the queue of the workshop; one row for each recipe names the product.</summary>
    internal const string CraftKind = "camp-craft";

    /// <summary>A product out of the queue again; its one row names the workshop.</summary>
    internal const string UncraftKind = "camp-uncraft";

    /// <summary>
    /// Gets the rows of the three kinds without a price, or null when the camp scope of the epoch is missing. A row
    /// without a target and a kind and target that stand twice fail closed.
    /// </summary>
    internal static ImmutableArray<CampOrderOffer>? Read(FoundationRunReadback? readback, long epoch)
    {
        if (Sites.Scope(readback: readback, epoch: epoch) is not { } view)
        {
            return null;
        }

        var seen = new HashSet<(string, string)>();
        ImmutableArray<CampOrderOffer>.Builder rows = ImmutableArray.CreateBuilder<CampOrderOffer>();
        foreach (JsonElement row in view.Rows)
        {
            string kind = Reader.Text(row: row, name: "Kind");
            if (kind is not (BellKind or CraftKind or UncraftKind))
            {
                continue;
            }

            if (Reader.OptionalText(row: row, name: "TargetId") is not { } target || !seen.Add(item: (kind, target)))
            {
                throw Reader.Fail(code: Reader.RowCode, detail: kind);
            }

            rows.Add(item: new CampOrderOffer(kind: kind, targetId: target, price: null,
                    status: Reader.Text(row: row, name: "Status")));
        }

        return rows.ToImmutable();
    }

    /// <summary>Gets the status of the row of a kind and a target, or null without that row.</summary>
    internal static string? Status(ImmutableArray<CampOrderOffer>? rows, string kind, string? target)
    {
        foreach (CampOrderOffer row in rows ?? [])
        {
            if (Reader.Same(left: row.Kind, right: kind) && Reader.Same(left: row.TargetId, right: target))
            {
                return row.Status;
            }
        }

        return null;
    }
}
