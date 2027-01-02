using System;
using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Words the prompt of a rally. Every number comes from the rows of the host. The text for a missing target is the same
/// for a side without portals and for an unexplored one, and no text names the shared money of the camp.
/// </summary>
internal static class RallyText
{
    /// <summary>The text ID of the message of an accepted send.</summary>
    internal const string Sent = "campaign.rally.sent";

    /// <summary>The text ID of the message of an accepted recall.</summary>
    internal const string Recalled = "campaign.rally.recalled";

    /// <summary>
    /// Builds the prompt of an offer. The line of a request on its way replaces the offer. A line that waits after a
    /// change shows its offer without the key and without a reason, and so does an offer whose parts disagree. With
    /// <paramref name="several"/> targets in reach the key opens their list, so the line does not name it either.
    /// </summary>
    internal static RallyView View(FoundationCampCopy copy, RallyOfferView offer, bool waits = false,
            string? sending = null, (string id, string text, bool refused)? message = null,
            bool several = false)
    {
        RallyRow row = offer.Row;
        bool usable = !waits && sending is null && (offer.CanSend || offer.CanRecall);
        (string id, string text)? reason = !waits && sending is null && Blocks(offer: offer) ? Reason(copy: copy,
                kind: RallyReach.SendKind, status: offer.Send, offer: offer) : null;
        return new RallyView
        {
            Title = copy.Format(id: "campaign.rally.name", arguments: [CampCopyArgument.Label(name: "side",
                    value: copy.Text(id: row.Side is "Left" ? "camp.side.left" : "camp.side.right"))]),
            Portal = row.State is RallyOfferView.Returning ? null : Portal(copy: copy, row: row),
            Counts = copy.Format(id: "campaign.rally.counts", arguments:
                    [Whole(name: "stationed", value: row.Stationed), Whole(name: "count", value: row.Ready)]),
            Squad = row.State is RallyOfferView.Returning ? null : Squad(copy: copy, row: row),
            Action = sending switch
            {
                RallyReach.SendKind => copy.Text(id: "campaign.rally.sending"),
                RallyReach.RecallKind => copy.Text(id: "campaign.rally.recalling"),
                _ => Action(copy: copy, offer: offer, keyed: usable && !several),
            },
            Reason = reason?.text,
            ReasonId = reason?.id,
            Message = message?.text,
            MessageId = message?.id,
            Refused = message?.refused == true,
            CanPress = usable,
        };
    }

    /// <summary>
    /// Gets the text of a status that blocks a command. The numbers are those of the given offer. If they do not
    /// explain the status, the answer belongs to an older offer, and the text says that the offer changed.
    /// </summary>
    internal static (string id, string text) Reason(FoundationCampCopy copy, string kind, string status,
            RallyOfferView offer)
    {
        RallyRow row = offer.Row;
        string id = status switch
        {
            "SquadReturning" => kind is RallyReach.RecallKind ? "campaign.rally.recall-late"
                    : "campaign.rally.blocked.returning",
            "SquadOut" => "campaign.rally.blocked.out",
            "NoTarget" => "campaign.rally.blocked.target",
            "NotEnoughReady" when row.Ready < row.Needed => row.Ready == 0 ? "campaign.rally.blocked.none"
                    : "campaign.rally.blocked.ready",
            "InsufficientMoney" when offer.Money < offer.Price => "camp.money.need",
            "NotEnoughReady" or "InsufficientMoney" or "StaleQuote" => "campaign.rally.blocked.changed",
            "OutOfReach" => "campaign.rally.blocked.reach",
            _ => "campaign.rally.blocked.unavailable",
        };
        return (id, id switch
        {
            "campaign.rally.blocked.none" => copy.Format(id: id, arguments:
                    [Whole(name: "needed", value: row.Needed)]),
            "campaign.rally.blocked.ready" => copy.Format(id: id, arguments:
                    [Whole(name: "count", value: row.Ready), Whole(name: "needed", value: row.Needed)]),
            "camp.money.need" => copy.Format(id: id, arguments:
                    [Whole(name: "price", value: offer.Price), Whole(name: "money", value: offer.Money)]),
            _ => copy.Text(id: id),
        });
    }

    /// <summary>Gets the message of a refused command. Only a refused send says that no money was spent.</summary>
    internal static (string id, string text) Refused(FoundationCampCopy copy, string kind, string status,
            RallyOfferView offer)
    {
        string id = kind is RallyReach.RecallKind ? "campaign.rally.recall-failed" : "campaign.rally.send-failed";
        return (id, copy.Format(id: id, arguments: [CampCopyArgument.Label(name: "reason", value: Reason(copy: copy,
                kind: kind, status: status, offer: offer).text)]));
    }

    /// <summary>
    /// Gets the message of a done command from its old offer and the shown one. A squad that was still inside the
    /// border is back at once. Then nobody is returning, and a recall has no message. A send has none when the squad
    /// was called back before the player saw it go. Neither has one when the shown offer is already about the next
    /// squad: a recall names its order, and a send the portal that the host accepted.
    /// </summary>
    internal static (string id, string text)? Done(FoundationCampCopy copy, RallyOfferView sent, RallyOfferView offer)
    {
        if (sent.Row.State is not RallyOfferView.Out)
        {
            return offer.Row.State is RallyOfferView.Returning || Elsewhere(before: sent.Row, now: offer.Row) ? null
                    : (Sent, Named(copy: copy, id: Sent, portal: sent.Row.Next ?? ""));
        }

        int away = offer.Row.State is RallyOfferView.Out ? offer.Row.Out : offer.Row.OnTheWay;
        return away == 0 || !StringComparer.Ordinal.Equals(x: sent.Row.Order, y: offer.Row.Order) ? null
                : (Recalled, copy.Format(id: Recalled, arguments: [Whole(name: "count", value: away)]));
    }

    /// <summary>
    /// Gets whether the message of a done command is no longer true in a new world: the sent squad is not out any more,
    /// or the side has the order of the recalled one no longer. The message can start before a late world shows the
    /// result. So it stays while a recalled squad is still shown out and while a sent one is not shown yet.
    /// </summary>
    internal static bool Outdated(string message, RallyRow before, RallyRow now)
    {
        bool ended = !StringComparer.Ordinal.Equals(x: before.Order, y: now.Order);
        return message switch
        {
            Sent => now.State is RallyOfferView.Returning || before.State is RallyOfferView.Out && ended
                    || Elsewhere(before: before, now: now),
            Recalled => ended,
            _ => false,
        };
    }

    /// <summary>
    /// Gets whether a side that had no squad shows one that is out to another portal than the offered one. The host
    /// accepts a send only to the offered portal, so this is a later squad.
    /// </summary>
    private static bool Elsewhere(RallyRow before, RallyRow now)
    {
        return before.State is RallyOfferView.Home && now.State is RallyOfferView.Out
                && !StringComparer.Ordinal.Equals(x: before.Next, y: now.Target);
    }

    /// <summary>
    /// Gets whether the messages of the host agree on a reason against a send. A status that the public numbers can
    /// explain must be the one that they give; any other status counts alone.
    /// </summary>
    private static bool Blocks(RallyOfferView offer)
    {
        return offer.Row.State is RallyOfferView.Home && offer.Send is not RallyOfferView.Accepted
                && (StringComparer.Ordinal.Equals(x: offer.Send, y: offer.Facts)
                        || offer.Send is not ("SquadOut" or "SquadReturning" or "NoTarget"
                                or "NotEnoughReady" or "InsufficientMoney"));
    }

    private static string Action(FoundationCampCopy copy, RallyOfferView offer, bool keyed)
    {
        return offer.Row.State switch
        {
            RallyOfferView.Out => copy.Text(id: keyed ? "campaign.rally.recall" : "campaign.rally.recall-wait"),
            RallyOfferView.Returning when offer.Row.OnTheWay == 0 => copy.Text(id: "campaign.rally.blocked.returning"),
            RallyOfferView.Returning => copy.Format(id: "campaign.rally.returning", arguments:
                    [Whole(name: "count", value: offer.Row.OnTheWay)]),
            _ => copy.Format(id: keyed ? "campaign.rally.send" : "campaign.rally.send-blocked", arguments:
                    [Whole(name: "price", value: offer.Price)]),
        };
    }

    private static string Portal(FoundationCampCopy copy, RallyRow row)
    {
        return row is { State: RallyOfferView.Out, Target: { } target }
                ? Named(copy: copy, id: "campaign.rally.target", portal: target)
                : row.Next is { } next ? Named(copy: copy, id: "campaign.rally.next", portal: next)
                        : copy.Text(id: "campaign.rally.next-none");
    }

    private static string Squad(FoundationCampCopy copy, RallyRow row)
    {
        if (row.State is RallyOfferView.Out)
        {
            return copy.Format(id: "campaign.rally.out", arguments: [Whole(name: "count", value: row.Out)]);
        }

        CampCopyArgument melee = Whole(name: "melee", value: row.Melee);
        CampCopyArgument archers = Whole(name: "count", value: row.Archers);
        return row.Unarmed > 0 ? copy.Format(id: "campaign.rally.squad-unarmed", arguments:
                [melee, archers, Whole(name: "unarmed", value: row.Unarmed)])
                : copy.Format(id: "campaign.rally.squad", arguments: [melee, archers]);
    }

    private static string Named(FoundationCampCopy copy, string id, string portal)
    {
        return copy.Format(id: id, arguments: [CampCopyArgument.Label(name: "portal",
                value: MapModel.PortalName(copy: copy, portal: portal))]);
    }

    private static CampCopyArgument Whole(string name, long value)
    {
        return CampCopyArgument.Integer(name: name, value: value);
    }
}
