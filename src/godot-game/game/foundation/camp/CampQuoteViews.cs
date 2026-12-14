using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Quote = KingdomZombies.Foundation.Camp.FoundationCampQuote;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Builds the visible Food quote (D-10 to D-14) for its <see cref="FoundationCampQuote"/> owner: every text, tooltip
/// and enabled flag the Food sales presenter places, the selected line and the feedback slot, from the owner's
/// selection, quantity and field state and a committed stock.
/// </summary>
internal sealed class CampQuoteViews
{
    internal CampQuoteViews(FoundationCampQuote owner)
    {
        _owner = owner;
    }

    /// <summary>Builds every text, tooltip and enabled flag the Food sales presenter places (D-10 to D-14).</summary>
    internal CampQuoteView Build(FoundationCampCopy copy, CampQuoteStock stock, CampWindowOutcome? result,
            CampWindowSubmission? inFlight, long now)
    {
        CampQuoteLine line = Selected(stock: stock);
        string name = Name(copy: copy, food: line.Food);
        bool any = line.Stock > 0;
        long proceeds = Range(compute: () => checked((long)_owner.Quantity * line.Price));
        long after = Range(compute: () => checked(stock.StashMoney + proceeds));
        bool selling = inFlight is { Terms.Kind: Quote.SellKind };
        (string? feedback, string? id) = Feedback(copy: copy, stock: stock, line: line, result: result);
        bool empty = stock.Lines.All(predicate: row => row.Stock == 0);
        return new CampQuoteView
        {
            Heading = copy.Text(id: "camp.food.heading"),
            StashMoney = copy.Format(id: "camp.food.stash-money",
                    arguments: [CampCopyArgument.Integer(name: "money", value: stock.StashMoney)]),
            Rows = [.. stock.Lines.Select(selector: row => Row(copy: copy, line: row))],
            SellHeading = copy.Format(id: "camp.food.sell-heading", arguments: [CampCopyArgument.Label(name: "food",
                    value: name)]),
            InStash = copy.Format(id: "camp.food.in-stash", arguments: [CampCopyArgument.Integer(name: "count",
                    value: line.Stock)]),
            QuantityCaption = copy.Text(id: "camp.food.quantity"),
            QuantityText = _owner.Text,
            FieldEnabled = any,
            Decrease = new CampQuoteStepper(text: copy.Text(id: "camp.food.decrease-symbol"),
                    tooltip: copy.Text(id: "camp.food.decrease"), enabled: any && _owner.Quantity > 1),
            Increase = new CampQuoteStepper(text: copy.Text(id: "camp.food.increase-symbol"),
                    tooltip: copy.Text(id: "camp.food.increase"), enabled: any && _owner.Quantity < line.Stock),
            Max = new CampQuoteStepper(text: copy.Text(id: "camp.food.max"),
                    tooltip: copy.Format(id: "camp.food.max-tooltip",
                            arguments: [CampCopyArgument.Integer(name: "count", value: line.Stock)]),
                    enabled: any && _owner.Quantity < line.Stock),
            UnitPrice = copy.Format(id: "camp.food.unit-price", arguments: [CampCopyArgument.Integer(name: "price",
                    value: line.Price)]),
            Proceeds = copy.Format(id: "camp.food.proceeds", arguments: [CampCopyArgument.Integer(name: "proceeds",
                    value: proceeds)]),
            After = copy.Format(id: "camp.food.after",
                    arguments: [CampCopyArgument.Integer(name: "result", value: after)]),
            Sell = selling ? copy.Text(id: "camp.pending.selling") : copy.Format(id: Quote.SellCopy,
                    arguments: [CampCopyArgument.Integer(name: "count", value: _owner.Quantity),
                        CampCopyArgument.Label(name: "food", value: name),
                        CampCopyArgument.Integer(name: "proceeds", value: proceeds)]),
            SellEnabled = Sellable(line: line) && inFlight is null,
            Note = copy.Text(id: "camp.food.note"),
            EmptyHeading = empty ? copy.Text(id: "camp.food.empty.heading") : null,
            EmptyBody = empty ? copy.Text(id: "camp.food.empty.body") : null,
            Feedback = feedback,
            FeedbackId = id,
        };
    }

    /// <summary>Gets the line of the selected food, or of the first sale food before a selection.</summary>
    internal CampQuoteLine Selected(CampQuoteStock stock)
    {
        return Find(stock: stock, food: _owner.Food ?? Quote.Foods[0].Food);
    }

    /// <summary>Sell is enabled exactly for a quantity from 1 to the stock, a valid field and Accepted.</summary>
    internal bool Sellable(CampQuoteLine line)
    {
        return _owner.Quantity >= 1 && _owner.Quantity <= line.Stock && !_owner.Invalid
                && StringComparer.Ordinal.Equals(x: line.Status, y: "Accepted");
    }

    private readonly FoundationCampQuote _owner;

    private static long Range(Func<long> compute)
    {
        try
        {
            return compute();
        }
        catch (OverflowException error)
        {
            throw new InvalidDataException(message: "CAMP_QUOTE_RANGE", innerException: error);
        }
    }

    private static string Name(FoundationCampCopy copy, string food)
    {
        return copy.Text(id: "item." + food + ".name");
    }

    private static CampQuoteFoodRow Row(FoundationCampCopy copy, CampQuoteLine line)
    {
        return new CampQuoteFoodRow(food: line.Food,
                icon: Quote.Foods.First(predicate: entry => StringComparer.Ordinal.Equals(
                        x: entry.Food, y: line.Food)).Icon,
                name: Name(copy: copy, food: line.Food), detail: copy.Format(
                        id: "camp.food.row", arguments: [CampCopyArgument.Integer(name: "count", value: line.Stock),
                            CampCopyArgument.Integer(name: "price", value: line.Price)]));
    }

    /// <summary>
    /// Gives the feedback slot: a sale result first (camp.food.sold, or camp.food.stale with the current stock for
    /// every rejection, UA-12), then one state line: the clamp (not repeated under a stale line, which already names
    /// the stock), the invalid quantity, the selected food at zero, or an unavailable row.
    /// </summary>
    private (string? text, string? id) Feedback(FoundationCampCopy copy, CampQuoteStock stock, CampQuoteLine line,
            CampWindowOutcome? result)
    {
        var lines = new List<(string text, string id)>();
        bool stale = false;
        if (result is { Submission.Terms: { Kind: Quote.SellKind } terms } outcome)
        {
            CampQuoteLine sold = Find(stock: stock, food: terms.Subject);
            string food = Name(copy: copy, food: sold.Food);
            stale = !outcome.Accepted;
            long proceeds = Range(compute: () => checked(terms.Quantity * terms.Price));
            lines.Add(item: outcome.Accepted
                    ? (copy.Format(id: "camp.food.sold", arguments: [CampCopyArgument.Integer(name: "count",
                            value: terms.Quantity), CampCopyArgument.Label(name: "food", value: food),
                        CampCopyArgument.Integer(name: "proceeds", value: proceeds)]), "camp.food.sold")
                    : (copy.Format(id: "camp.food.stale", arguments: [CampCopyArgument.Integer(name: "count",
                            value: sold.Stock), CampCopyArgument.Label(name: "food", value: food)]),
                            "camp.food.stale"));
        }

        if (State(copy: copy, line: line, stale: stale) is { } state)
        {
            lines.Add(item: state);
        }

        return lines.Count == 0 ? (null, null)
                : (string.Join(separator: "\n", values: lines.Select(selector: entry => entry.text)), lines[0].id);
    }

    private (string text, string id)? State(FoundationCampCopy copy, CampQuoteLine line, bool stale)
    {
        string food = Name(copy: copy, food: line.Food);
        if (line.Stock == 0)
        {
            return (copy.Format(id: "camp.food.empty.selected", arguments: [CampCopyArgument.Label(name: "food",
                    value: food)]), "camp.food.empty.selected");
        }

        if (_owner.Invalid)
        {
            return (copy.Format(id: "camp.food.invalid", arguments: [CampCopyArgument.Integer(name: "count",
                    value: line.Stock)]), "camp.food.invalid");
        }

        if (_owner.Clamped && !stale)
        {
            return (copy.Format(id: "camp.food.clamped", arguments: [CampCopyArgument.Integer(name: "count",
                    value: line.Stock)]), "camp.food.clamped");
        }

        return StringComparer.Ordinal.Equals(x: line.Status, y: "Accepted") ? null
                : (copy.Text(id: "camp.error.unavailable"), "camp.error.unavailable");
    }

    private static CampQuoteLine Find(CampQuoteStock stock, string food)
    {
        return stock.Lines.FirstOrDefault(predicate: line => StringComparer.Ordinal.Equals(x: line.Food, y: food))
                ?? throw CampQuoteReader.Fail(code: "CAMP_QUOTE_ROW", detail: food);
    }
}
