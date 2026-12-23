using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;
using Reader = KingdomZombies.Foundation.Camp.CampOrderReader;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// What the host says about one rally to this player: the public row, the price, its answers to a send and to a recall,
/// and the carried money. The parts come in different messages, so they can disagree for a moment. Then neither command
/// can be used.
/// </summary>
internal sealed record RallyOfferView
{
    /// <summary>The state of a side without a squad order.</summary>
    internal const string Home = "None";

    /// <summary>The state of a side whose squad is on its way out or fights.</summary>
    internal const string Out = "Out";

    /// <summary>The state of a side whose squad comes back.</summary>
    internal const string Returning = "Returning";

    /// <summary>The answer of the host to a command that it would do now.</summary>
    internal const string Accepted = "Accepted";

    internal RallyRow Row { get; init; } = new();

    /// <summary>Gets the price of a squad, also while a send is blocked.</summary>
    internal int Price { get; init; }

    /// <summary>Gets the answer of the host to a send.</summary>
    internal string Send { get; init; } = "";

    /// <summary>Gets the answer of the host to a recall.</summary>
    internal string Recall { get; init; } = "";

    /// <summary>Gets the money that the player carries.</summary>
    internal long Money { get; init; }

    /// <summary>Gets what the line offers: another state or another order is another command.</summary>
    internal (string state, string? order) Form => (Row.State, Row.Order);

    /// <summary>Gets the first reason of the public numbers against a send, in the order of the host.</summary>
    internal string Facts => Row.Next is null ? "NoTarget" : Row.Ready < Row.Needed ? "NotEnoughReady"
            : Money < Price ? "InsufficientMoney" : Accepted;

    /// <summary>Gets whether the side has no squad and every message allows a send.</summary>
    internal bool CanSend => Row.State is Home && Send is Accepted && Facts is Accepted;

    /// <summary>Gets whether a squad is out and every message allows a recall.</summary>
    internal bool CanRecall => Row is { State: Out, Order: not null } && Recall is Accepted;

    /// <summary>
    /// Reads the offer of a rally from the newest world and the private views of the control. Without its row, its two
    /// answers or the carried money there is none, and a malformed view gives none.
    /// </summary>
    internal static RallyOfferView? Read(CampaignWorld world, FoundationRunReadback? readback, long epoch,
            string? survivor, string? rally)
    {
        if (survivor is null || world.Rallies.FirstOrDefault(predicate: row => Reader.Same(left: row.Id,
                right: rally)) is not { } shown || readback is null
                || !readback.Views.TryGetValue(key: FoundationCampInteraction.CampScope,
                        value: out FoundationRunView? scope) || scope.Epoch != epoch
                || !readback.Views.TryGetValue(key: "status", value: out FoundationRunView? status))
        {
            return null;
        }

        try
        {
            return FoundationHudState.Read(view: status, survivor: survivor, generation: epoch) is { } own
                    && Answer(scope: scope, kind: RallyReach.SendKind, rally: shown.Id) is { } send
                    && Answer(scope: scope, kind: RallyReach.RecallKind, rally: shown.Id) is { } recall
                    ? new RallyOfferView
                    {
                        Row = shown,
                        Price = send.price,
                        Send = send.status,
                        Recall = recall.status,
                        Money = own.Money,
                    } : null;
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Gets the command of the line with exactly the shown terms.</summary>
    internal CampWindowTerms Terms()
    {
        return Row.State is Out ? new CampWindowTerms(kind: RallyReach.RecallKind,
                request: JsonSerializer.SerializeToElement(value: new { Rally = Row.Id, Row.Order }),
                subject: Row.Id, quantity: 1, price: 0)
                : new CampWindowTerms(kind: RallyReach.SendKind, request: JsonSerializer.SerializeToElement(
                        value: new { Rally = Row.Id, Price, Target = Row.Next }), subject: Row.Id, quantity: 1,
                        price: Price);
    }

    private static (int price, string status)? Answer(FoundationRunView scope, string kind, string rally)
    {
        foreach (JsonElement row in scope.Rows)
        {
            if (Reader.Same(left: Reader.Text(row: row, name: "Kind"), right: kind)
                    && Reader.Same(left: Reader.OptionalText(row: row, name: "TargetId"), right: rally))
            {
                return (Reader.Price(value: Reader.Field(row: row, name: "Price")),
                        Reader.Text(row: row, name: "Status"));
            }
        }

        return null;
    }
}
