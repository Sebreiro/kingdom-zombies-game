using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Words the list of targets. A row has a name, an offer or a number and nothing else: no key, no path and no fact that
/// this player does not see anyway.
/// </summary>
internal static class TargetText
{
    /// <summary>The text ID of the heading.</summary>
    internal const string Title = "target.title";

    /// <summary>
    /// Builds the rows of the given targets. The rally shows its present offer, and below it why it cannot be used. A
    /// malformed world gives no rows.
    /// </summary>
    internal static ImmutableArray<TargetRow> Rows(FoundationCampCopy copy, JsonElement? world,
            ImmutableArray<(TargetKind kind, string id, int count)> found, RallyView? offer)
    {
        try
        {
            return [.. found.Select(selector: target => new TargetRow
            {
                Kind = target.kind,
                Id = target.id,
                Text = target.kind switch
                {
                    TargetKind.Camp => copy.Text(id: "target.camp"),
                    TargetKind.Rally => Offer(copy: copy, offer: offer),
                    TargetKind.Site when world is { } known => CampRosterWording.SiteLabel(copy: copy, world: known,
                            siteId: target.id),
                    _ => copy.Format(id: "target.nearby", arguments: [CampCopyArgument.Integer(name: "count",
                            value: target.count)]),
                },
                Enabled = target.kind is not TargetKind.Rally || offer?.CanPress == true,
            })];
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            return [];
        }
    }

    /// <summary>Gets the line of the world hint for this many targets. It names the shipped key.</summary>
    internal static string Hint(FoundationCampCopy copy, int count)
    {
        return copy.Format(id: FoundationCampInteraction.CountHintCopy, arguments: [CampCopyArgument.Integer(
                name: "count", value: count)]);
    }

    /// <summary>Gets the delivered text for a target that has just gone.</summary>
    internal static string Lost(FoundationCampCopy copy, TargetRow row)
    {
        return row.Kind switch
        {
            TargetKind.Camp => copy.Text(id: FoundationCampInteraction.AccessCopy),
            TargetKind.Rally => copy.Text(id: "campaign.rally.blocked.reach"),
            _ => copy.Format(id: FoundationCampInteraction.SiteAccessCopy, arguments: [CampCopyArgument.Label(
                    name: "site", value: row.Text)]),
        };
    }

    private static string Offer(FoundationCampCopy copy, RallyView? offer)
    {
        return offer is null ? copy.Text(id: "campaign.rally.blocked.unavailable")
                : offer.Reason is { } reason ? offer.Action + "\n" + reason : offer.Action;
    }
}
